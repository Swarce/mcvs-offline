// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent (reflection on Gameloft.Engine, Linux /proc): compiled into the embedded DLL and the net8 tests.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Threading;

namespace McvsOffline.Embedded.Diagnostics
{
    /// <summary>
    /// Tells "the game thread is blocked" from "it is suspended" and says where it sits (device test 1, RUN 1: after the
    /// LocalAnubis datacenter request the next game-thread continuation never ran, with no Fatal and no ANR).
    /// <para>
    /// Once a second it posts one tiny work item to <c>GameApplication.Instance.Context</c> (the GameSynchronizationContext
    /// the game thread drains every frame in UpdateWorlds; at most one outstanding, so a blocked thread never accumulates
    /// ours) and reads the private <c>totalTime</c> (advanced every frame) and <c>suspendUpdateInBackground</c>. When no work
    /// item ran for 5, 15, 60 and 180 s it logs a snapshot: the lag, how long the frame clock has not moved, the server's last
    /// request, the game thread's kernel state, wchan and syscall (futex = a lock, ppoll/connect/recvfrom = network on the game
    /// thread, R = busy), the busiest threads since the previous snapshot, every thread in state D, and at 15 s the Java
    /// stacks of the game thread and the UI thread (a JNI call stuck in Java shows up there). With the 15 s and the 180 s
    /// snapshot it starts the optional thread dump (Android: <see cref="ThreadDump"/>, managed and native stacks) on a thread of
    /// its own, so a dump that blocks never stops the watchdog.
    /// </para>
    /// Reflection only (no reference to Gameloft.Engine); everything that runs on the game thread is a few field writes and one
    /// gettid() in a try/catch (a heartbeat that ever runs on another thread is reported once: the "it would have run in a
    /// pumping wait" reasoning of device test 2 relies on the beat running on the game thread). Off when GameApplication cannot
    /// be found (tests, other builds).
    /// <para>
    /// A lease (<see cref="PauseFor"/>, design §8.5) tells it that the game loop is paused on purpose: while the settings page
    /// is shown in the in-game browser the main activity is paused and the game thread runs no frame, which is not a stall.
    /// </para>
    /// <para>
    /// Hitches (build 30, <see cref="HitchMs"/>; the owner's S22 log had 1 to 5 s game-thread blocks on the results screen and at
    /// the match start, all under the first 5 s report): measured on the frame clock, not on the beat (a beat posted once a
    /// second saw a 0.9 s block only when it happened to be posted in its first 0.2 s). The loop then wakes every
    /// <see cref="HitchPollMs"/> ms and reads <c>totalTime</c>; when it has not moved for <see cref="HitchMs"/> (and the game is
    /// neither suspended nor <c>Interrupted</c>, i.e. in the background), one "HITCH:" notice with the same snapshot as a stall
    /// (no Java stacks), taken then, while the game thread is still blocked, and for the first <see cref="HitchDumps"/> the
    /// <see cref="HitchDump"/>; when the clock moves again, "hitch over" with about how long it stood (within one poll).
    /// Until <see cref="HitchArmed"/> says so (the host: the first match), hitches are only counted: the loading blocks of a
    /// start would otherwise use up the snapshots and dumps before the match screens the probe is there for.
    /// </para>
    /// <para>
    /// Frame times (build 33, issue #21): every poll while the probe is on also reads the game's last frame time (the private
    /// <c>time</c>, the dt UpdateWorlds added to <c>totalTime</c>) when the clock moved, a sample of about one frame per poll at no cost
    /// on the game thread, and counts it in a histogram (over 10.0, 13.3, 20.0 and 40.0 ms: 1.2 times the frame time of 120, 90, 60
    /// and 30 FPS, so that a steady 120 FPS, whose dt jitters around 8.3 ms, is not counted as late). The engine may clamp or
    /// smooth that dt (not checked). The histogram restarts at every change of the match period (<see cref="MatchPeriod"/>, build
    /// 34: a match begins when its GS World is created and ends when the player leaves it) with one "frames:" line for the period
    /// that ended, so the last match of a start gets its line when it ends.
    /// </para>
    /// <para>
    /// Thread name (build 34): the game thread has no managed name (Mono leaves the native thread it attached unnamed); its
    /// native name (<c>/proc/self/task/&lt;tid&gt;/comm</c>, e.g. "Thread-31") is read once, on this thread, after the first beat,
    /// and used for the status line and <see cref="GameThreadName"/>. Windows has no such name here: nothing changes on PC.
    /// </para>
    /// <para>
    /// Device state (build 34, Android only: <see cref="Device"/> is null on PC): this thread is the only reader of the device's
    /// thermal status and CPU frequencies (<see cref="DeviceMonitor"/>, bound to it at its start): every
    /// <see cref="DeviceMonitor.SampleIntervalMs"/>, fresh at each HITCH or STALL snapshot (a "device:" line in it), and at each change of
    /// the match period (a "device:" part in the "frames:" line: thermal at the start and the end of the period, the highest, the CPU
    /// frequencies' mean and lowest). The status line shows the cached reading.
    /// </para>
    /// </summary>
    public sealed class GameThreadWatchdog
    {
        private static readonly int[] DefaultReportAtMs = { 5000, 15000, 60000, 180000 };

        private readonly Func<string> serverState;
        private readonly Action<string> report;
        private readonly Func<string, string> javaStacks;
        private readonly Action<int, string> threadDump;
        private readonly int intervalMs;
        private readonly int[] ReportAtMs;
        private int lastBeat = Environment.TickCount;
        private int beatOutstanding;
        private volatile int gameTid;
        private volatile int otherBeatTid;
        private bool otherBeatReported;
        private volatile string gameThreadName;
        private int stallReports;
        private int beats;
        private volatile bool stopped;
        private IThreadSnapshot threads;
        private PropertyInfo instanceProperty;
        private PropertyInfo contextProperty;
        private FieldInfo suspendField;
        private FieldInfo totalTimeField;
        private SendOrPostCallback beatCallback;
        private readonly object pauseGate = new object();
        private int pausedUntil;               // Environment.TickCount at which the lease ends (under pauseGate)
        private bool pauseActive;              // a lease was granted and not ended (under pauseGate)
        private string pauseReason;            // under pauseGate
        private bool pauseReported;            // watchdog thread only
        private PropertyInfo interruptedProperty;
        private int lastPost;                  // watchdog thread only
        private bool hitchOpen;                // watchdog thread only
        private int hitchSince;                // watchdog thread only: when the open hitch's frame clock last moved (seen by a poll)
        private bool hitchReported;            // watchdog thread only: the open hitch came after arming
        private bool armed;                    // watchdog thread only
        private int hitches;
        private int armedHitches;
        private int longestHitchMs;
        private int earlyLines;                // watchdog thread only
        private volatile int earlyLinesDropped;   // build 40: early hitches past EarlyHitchLines (their lines not written), written by the watchdog thread
        private int managedHitchDumps;         // watchdog thread only
        private int lastManagedHitchDump;      // watchdog thread only: Environment.TickCount of the last one
        private string hitchDumped;            // watchdog thread only: what the open hitch got ("dumped: a native thread dump", ...)
        private FieldInfo timeField;
        private static volatile int gameManagedThreadId;
        private static volatile string gameThreadNameShared;

        // Frame-time samples (build 33): written by the watchdog thread only; Describe reads them unlocked (a status line).
        // Build 33 review: 1.2 times each frame budget (120, 90, 60, 30 FPS). At the budget itself a steady 120 FPS counted about half
        // its frames as late (dt jitters around 8.33 ms).
        private static readonly double[] FrameLimitsMs = { 1.2 * 1000.0 / 120, 1.2 * 1000.0 / 90, 1.2 * 1000.0 / 60, 1.2 * 1000.0 / 30 };
        private static readonly string[] FrameLimitNames = { "10.0", "13.3", "20.0", "40.0" };
        private readonly FrameStats periodFrames = new FrameStats();   // the current match period's histogram (watchdog thread)
        private readonly FrameStats windowFrames = new FrameStats();   // build 39: since the last status line (under frameWindowGate)
        private readonly object frameWindowGate = new object();
        private int frameMatch = -1;                     // MatchPeriod of the current histogram (-1: not read yet)
        private int frameHitchBase;                      // hitches when the current histogram started
        private int windowHitchBase;                     // hitches when the status window started (under frameWindowGate)
        private int windowPausedMs;                      // paused time in the status window (under frameWindowGate)
        // Build 41 (the tester's build-40 report, 6.2: the status line said "paused: no frame samples" while the frames line named the
        // page): the reasons of the pauses counted in the status window, kept apart from the frame histogram's (under frameWindowGate).
        private string windowPauseReason;
        private double capLimitMs;                       // build 39: 1.2 times the FPS cap's frame time (0: not known), watchdog thread
        private string capText;                          // "fps cap 120" (null: not known), watchdog thread
        private int capReadAt;                           // when the cap was last read (Environment.TickCount)
        private bool capRead;
        private long lastGateMark = -1;                  // build 39: GateWaitMark at the previous sample's poll
        private int frameLines;
        private int pauses;
        private bool inBackground;             // watchdog thread only: the last poll saw the game in the background
        private bool wentToBackground;         // watchdog thread only: the poll saw the game go to the background (not the page's pause)
        private int backgroundSince;           // watchdog thread only: when it did (Environment.TickCount)
        private bool leaseBackground;          // watchdog thread only (build 38): a poll during the page's lease saw the game in the background
        private int leaseBackgroundSince;      // watchdog thread only: when that poll first saw it (Environment.TickCount)
        private int leaseBackgroundMs;         // watchdog thread only: background time during the lease that already ended (back before it ended)
        private int leaseBackgrounds;          // watchdog thread only: times the game went to the background during the lease
        private int leaseBackgroundBeforeMs = -1;  // watchdog thread only (build 40): the background the lease began in started this long before it (-1: none)
        private bool afterLease;               // watchdog thread only (build 38 review): the lease ended less than LeaseGraceMs ago
        // Watchdog thread only (build 40 review): a background still set when a lease ended behind the open in-game browser, or the one
        // carried into the lease and still set: its line waits for the grace (pendingSince: its start; pendingBeforeMs: how long before
        // the lease it began, -1: during it).
        private bool pendingBackground;
        private int pendingSince, pendingBeforeMs = -1;
        private int leaseEndedAt;              // watchdog thread only: when (Environment.TickCount)
        private int pauseGrantedAt;            // under pauseGate (build 39): Environment.TickCount of the last PauseFor grant
        private int leasePeriod = -1;          // watchdog thread only (build 39): the match period when the pause began
        private double leaseTotal;             // watchdog thread only: totalTime at the last paused poll
        private bool leaseRunning;             // watchdog thread only: the browser closed and the frame clock moving since leaseRunningSince
        private int leaseRunningSince;         // watchdog thread only
        private int earlyLeaseEnds;            // build 39: page pauses ended early
        private int lastPausedPoll;            // watchdog thread only: the previous paused poll (Environment.TickCount)
        private int framePausedMs;             // watchdog thread only: paused time in the current frame histogram
        private string framePauseReason;       // watchdog thread only: the reason of the last pause counted there

        /// <summary>
        /// The loop's period while <see cref="HitchMs"/> is on (at most the beat interval): a block of <see cref="HitchMs"/> plus
        /// one poll is always seen while it lasts (the clock is read once per poll, so the stall it sees starts up to one poll late).
        /// </summary>
        public const int HitchPollMs = 100;

        /// <summary>What EmbeddedHost sets <see cref="HitchMs"/> to: a frame clock that stood this long is a hitch.</summary>
        public const int DefaultHitchMs = 700;

        /// <summary>
        /// A frame clock (<c>totalTime</c>) that has not moved for at least this long is a hitch (0, the default: no hitch notices).
        /// Set before <see cref="Start"/>.
        /// </summary>
        public int HitchMs { get; set; }

        /// <summary>At most this many "HITCH:" snapshots per process after arming (later hitches are counted and get the "hitch over" line).</summary>
        public int HitchSnapshots { get; set; } = 8;

        /// <summary>The first this many hitches after arming also start <see cref="HitchDump"/> (or the thread dump when that is null).</summary>
        public int HitchDumps { get; set; } = 2;

        /// <summary>
        /// Polled by the watchdog thread until it returns true (null: armed from the start). Before that a hitch is only counted
        /// (no notice, snapshot or dump); then one "hitch probe armed" line with the count. Must not block. Set before <see cref="Start"/>.
        /// </summary>
        public Func<bool> HitchArmed { get; set; }

        /// <summary>
        /// Build 38 review: whether the in-game browser (the settings page) is open. Android pauses the game's activity while the
        /// browser covers it, so the game's <c>Interrupted</c> flag is true for the whole page and for a moment after it closes;
        /// while this returns true the background flags are not tracked under the page's lease. Null or a throw: false. Read by the
        /// watchdog thread only during a lease and at its end. Set before <see cref="Start"/>.
        /// </summary>
        public Func<bool> BrowserOpen { get; set; }

        /// <summary>
        /// Build 38 review: after the page's lease ends, a background flag that is still set is a background only once it has lasted
        /// this long (the game's activity resumes a moment after the browser closes; a save-now ends the lease before that).
        /// </summary>
        public int LeaseGraceMs { get; set; } = DefaultLeaseGraceMs;

        /// <summary>The default of <see cref="LeaseGraceMs"/>.</summary>
        public const int DefaultLeaseGraceMs = 3000;

        /// <summary>
        /// Build 39 (the tester's build-38 log: the page's 45 s lease outlived the page and hid a whole bot spawn and the first 31 s
        /// of a match): the reason of the settings page's lease (the host: <c>AdminHost.PageLeaseReason</c>). With
        /// <see cref="EndPageLeaseEarly"/>, a lease with exactly this reason ends as soon as the game is clearly running again: a
        /// match period begins (its GS World was created), or the in-game browser is closed (<see cref="BrowserOpen"/> false) and the
        /// frame clock has moved at every poll for <see cref="LeaseGraceMs"/>. A lease with another reason (the share target's) is
        /// never ended early. Null: none is. Set before <see cref="Start"/>.
        /// </summary>
        public string PageLeaseReason { get; set; }

        /// <summary>
        /// Build 39: whether the page's lease may end early (see <see cref="PageLeaseReason"/>). The host sets it on Android only: on
        /// Windows the page is in the player's own browser, the game keeps running and every request of the page renews the lease, so
        /// ending it early would only pause and resume the watchdog again and again (PC unchanged). Set before <see cref="Start"/>.
        /// </summary>
        public bool EndPageLeaseEarly { get; set; }

        /// <summary>
        /// Build 39 review: whether the watchdog's last poll saw the game in the background or paused (the page, the in-game browser);
        /// false before its first poll. Read from other threads (the status loop's cadence); a poll late at most.
        /// </summary>
        public bool InBackgroundOrPaused { get { return Volatile.Read(ref inBackground); } }

        /// <summary>Build 39: how many page leases ended early (<see cref="PageLeaseReason"/>).</summary>
        public int EarlyLeaseEnds { get { return Interlocked.CompareExchange(ref earlyLeaseEnds, 0, 0); } }

        /// <summary>
        /// (game thread tid, its comm): the dump a hitch starts, on a thread of its own (null: the stall's thread dump). The host
        /// passes a lighter one than the stall's: no Mono managed dump (it suspends every managed thread and so lengthens the
        /// player's hitch) and no file, logged at INFO (a hitch is not a problem). Set before <see cref="Start"/>.
        /// </summary>
        public Action<int, string> HitchDump { get; set; }

        /// <summary>
        /// Build 32: the first this many hitches after arming start <see cref="HitchManagedDump"/> instead of <see cref="HitchDump"/>
        /// (0, the default: never), at most one every <see cref="HitchManagedDumpSpacingMs"/>. Set before <see cref="Start"/>.
        /// </summary>
        public int HitchManagedDumps { get; set; }

        /// <summary>A hitch within this long of the last managed hitch dump gets <see cref="HitchDump"/> instead.</summary>
        public int HitchManagedDumpSpacingMs { get; set; } = 5000;

        /// <summary>(game thread tid, its comm): the dump with Mono's managed stacks a hitch starts (see <see cref="HitchManagedDumps"/>).</summary>
        public Action<int, string> HitchManagedDump { get; set; }

        /// <summary>
        /// Build 32: before arming, the first this many hitches get one "hitch before the probe was armed" line when they end
        /// (no snapshot, no dump), so the boot's hitches have times too (0, the default: only counted). Set before <see cref="Start"/>.
        /// </summary>
        public int EarlyHitchLines { get; set; }

        /// <summary>Hitches seen so far (before and after arming).</summary>
        public int Hitches { get { return hitches; } }

        /// <summary>
        /// Build 34: the current match period (the host: <see cref="MatchClock.Period"/>; 0 before the first match, 2k-1 during
        /// match k, 2k after it). When it changes, the frame-time histogram of the period before gets its "frames:" line and starts
        /// again. Null: one histogram for the whole start (no lines). Polled by the watchdog thread; must not block. Set before
        /// <see cref="Start"/>. (Build 33 counted the GS lobbyconfigs requests: two per automatch.)
        /// </summary>
        public Func<int> MatchPeriod { get; set; }

        /// <summary>
        /// Build 34: when the game thread has no managed name, read its native name once (<see cref="IThreadSnapshot.Name"/>, on
        /// this thread; /proc on Android and Linux; null on Windows, so nothing on PC). Default true. Set before <see cref="Start"/>.
        /// </summary>
        public bool NativeThreadName { get; set; } = true;

        /// <summary>
        /// Build 34: the device's thermal status and CPU frequencies (Android; null on PC and by default: no device lines). Read on this
        /// watchdog's thread only (bound at <see cref="Start"/>'s thread start). Its <see cref="DeviceMonitor.Note"/> lines go to
        /// <see cref="Notice"/> when it has none. Set before <see cref="Start"/>.
        /// </summary>
        public DeviceMonitor Device { get; set; }

        /// <summary>
        /// Build 38: what the game thread is known to be doing (the host: <c>GameDataHooks.SpawnContext</c>, inside a bot spawn room),
        /// written as a "context:" line under the server line of a STALL or HITCH report; null or a null answer: no line. Any thread.
        /// </summary>
        public Func<string> Context { get; set; }

        /// <summary>
        /// Build 39 (the device report's item 9: run 1 spent two of its three dumps on the same spawn stall, and a managed dump suspends
        /// every managed thread, which lengthens the hitch it records): true while the game thread is inside a room's bot spawn (the
        /// host: <c>GameDataHooks.SpawnRoomActive</c>). Only the first hitch inside one per start gets a dump; later ones say so and
        /// leave the dump budget to other hitches. Null or a throw: false. Any thread. Set before <see cref="Start"/>.
        /// </summary>
        public Func<bool> HitchInSpawnRoom { get; set; }

        /// <summary>Build 39: at most this many dumps per start for hitches inside a bot spawn room (see <see cref="HitchInSpawnRoom"/>).</summary>
        public const int SpawnRoomDumpsPerStart = 1;

        private int spawnRoomDumps;            // watchdog thread only
        private int armedDumpSkips;            // watchdog thread only: armed hitches that took no dump slot (a repeated spawn room)

        /// <summary>At most this many "frames:" lines per process (one per match).</summary>
        public int FrameLineLimit { get; set; } = 200;

        /// <summary>
        /// Build 35: called on this watchdog's thread at the start of each pause of the game loop, with why: "the game went to the
        /// background" (<c>Interrupted</c> or <c>suspendUpdateInBackground</c> became true: Android's onPause, a minimized PC window) or
        /// "paused: &lt;the lease's reason&gt;" (<see cref="PauseFor"/>: the MCVS Encore page). Once per pause: again only after the game
        /// came back. The host writes a status line there, so the last minutes of a session are counted even when the app is closed
        /// from the background. Must not block for long (it delays this thread's next poll). Null: nothing. Set before
        /// <see cref="Start"/>.
        /// </summary>
        public Action<string> Paused { get; set; }

        /// <summary>Build 35: pauses seen so far (<see cref="Paused"/> calls, made or not).</summary>
        public int Pauses { get { return Interlocked.CompareExchange(ref pauses, 0, 0); } }

        /// <summary>
        /// Build 33: the managed thread id of the thread that ran the first heartbeat (the game thread), 0 until one ran. For the step
        /// gate's counters, which tell the game thread's waits from the pool's. Process-wide (the last watchdog that saw a first beat).
        /// </summary>
        public static int GameManagedThreadId { get { return gameManagedThreadId; } }

        /// <summary>
        /// Build 34: the game thread's name: its managed name, else its native name (read once by the watchdog thread; never on the
        /// game thread), null until known. For the "json normalize" lines.
        /// </summary>
        public static string GameThreadName { get { return gameThreadNameShared; } }

        /// <summary>One rendering of a thread name in every line: "'Thread-31'", or "(no name)" when there is none.</summary>
        public static string ThreadLabel(string name)
        {
            return string.IsNullOrEmpty(name) ? "(no name)" : "'" + name + "'";
        }

        /// <summary>Frame-time samples in the current histogram (tests).</summary>
        public int FrameSamples { get { return periodFrames.Samples; } }

        /// <summary>
        /// Build 39: the FPS cap the frame lines name (the host: the game's <c>MaxFramerate</c> value on its FPS list; 0 for no limit,
        /// a negative value or a throw when it cannot be read). Read by this thread at most every 5 s. Null: no cap in the lines (the
        /// late share uses the fixed limits only). Set before <see cref="Start"/>.
        /// </summary>
        public Func<int> FpsCap { get; set; }

        /// <summary>
        /// Build 39 (the device report's item 7: judge a stepGateMode auto A/B per frame): a counter that goes up with every physics gate
        /// wait of 1 ms or more on the game thread (the host: <c>GameHooks.GameThreadLongWaits</c>). Each frame sample is put with the
        /// polls that saw it go up since the previous sample or with those that did not (a 100 ms poll, not an exact frame), and
        /// the lines say how many of each were late against the cap. Null: no such part. Must not block. Set before <see cref="Start"/>.
        /// </summary>
        public Func<long> GateWaitMark { get; set; }

        /// <param name="serverState">e.g. the boot trace's Describe().</param>
        /// <param name="report">Where snapshots go (logcat + bootstrap.log).</param>
        /// <param name="javaStacks">Java stacks of the threads whose name matches (Android); may be null.</param>
        /// <param name="intervalMs">Heartbeat period (tests use a short one).</param>
        /// <param name="reportAtMs">Stall durations that produce a snapshot (default 5, 15, 60, 180 s; Java stacks at the second).</param>
        /// <param name="threadDump">(game thread tid, its comm): dumps the stacks; called on a new thread after the second and
        /// the fourth snapshot. May be null.</param>
        public GameThreadWatchdog(Func<string> serverState, Action<string> report, Func<string, string> javaStacks, int intervalMs = 1000,
                                  int[] reportAtMs = null, Action<int, string> threadDump = null)
        {
            this.threadDump = threadDump;
            this.serverState = serverState;
            this.report = report ?? (s => { });
            this.javaStacks = javaStacks;
            this.intervalMs = intervalMs < 20 ? 20 : intervalMs;
            ReportAtMs = reportAtMs != null && reportAtMs.Length > 0 ? reportAtMs : DefaultReportAtMs;
        }

        /// <summary>
        /// Where the stall snapshot reads the threads of this process (docs/design/pc-port.md §5.2): null (the default) is
        /// <see cref="ProcThreadSnapshot"/> over /proc (Android, the tests); the PC host passes its <c>WindowsThreads</c>. Set
        /// before <see cref="Start"/>.
        /// </summary>
        public IThreadSnapshot Threads
        {
            get { return threads; }
            set { threads = value; }
        }

        /// <summary>
        /// Routine lines that are not problems (the game thread's tid, a lease's "paused: ..." and "resumed"): EmbeddedHost logs them
        /// at INFO, because WARN lines are the settings page's "recent problems" and every page open would add two. Null: they go
        /// to the report callback with the rest. Set before <see cref="Start"/>.
        /// </summary>
        public Action<string> Notice { get; set; }

        public int GameTid { get { return gameTid; } }

        public int Beats { get { return beats; } }

        public void Start()
        {
            if (threads == null) threads = new ProcThreadSnapshot(threadDump != null ? (Func<Func<string>, string>)(read => ThreadDump.WithDumpable(read)) : null);
            beatCallback = Beat;
            var thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Name = "mcvs-watchdog";
            thread.Start();
        }

        public void Stop()
        {
            stopped = true;
        }

        /// <summary>A short status for crash reports. Build 38: an open hitch is counted and says "1 in progress" (its length is not in "longest" yet).</summary>
        public string Describe()
        {
            return Describe(false);
        }

        /// <summary>
        /// Build 38: with <paramref name="statusLine"/> (the status lines, periodic and at a pause), the device's readings since the
        /// previous status line follow the frames part (<see cref="DeviceMonitor.TakeWindow"/>; it starts a new window).
        /// </summary>
        public string Describe(bool statusLine)
        {
            string window = null;
            if (statusLine)
            {
                DeviceMonitor device = Device;
                if (device != null) window = device.TakeWindow();
            }
            string reason;
            string paused = IsPaused(out reason) ? ", paused: " + reason : "";
            int beforeArmed = hitches - armedHitches;
            string hitchText = HitchMs > 0
                ? ", " + hitches.ToString(CultureInfo.InvariantCulture) + (hitches == 1 ? " hitch of " : " hitches of ") + HitchMs.ToString(CultureInfo.InvariantCulture) +
                  " ms or more (" + (hitchOpen ? "1 in progress, its length not counted yet; " : "") +
                  (beforeArmed > 0 ? beforeArmed.ToString(CultureInfo.InvariantCulture) + " before the probe was armed" +
                                     (earlyLinesDropped > 0 ? " (" + McvsOffline.Embedded.LogWords.Count(earlyLinesDropped, "line") + " of them not written: at most " +
                                                             EarlyHitchLines.ToString(CultureInfo.InvariantCulture) + " per start)" : "") + "; " : "") +
                  "longest " + longestHitchMs.ToString(CultureInfo.InvariantCulture) + " ms)"
                : "";
            string frames = statusLine ? TakeFrameWindow()
                : periodFrames.Samples > 0 ? "; frames " + (frameMatch <= 0 ? "so far" : MatchClock.IsMatch(frameMatch) ? "in " + MatchClock.Name(frameMatch)
                                                    : MatchClock.Name(frameMatch)) + ": " + DescribeFrames() : "";
            int early = EarlyLeaseEnds;
            string earlyText = early > 0 ? ", the page's pause ended early " + Times(early) + " (the game ran again)" : "";
            return "game thread tid " + gameTid.ToString(CultureInfo.InvariantCulture) + " " + ThreadLabel(gameThreadName) +
                   ", last work item " + (Environment.TickCount - lastBeat).ToString(CultureInfo.InvariantCulture) + " ms ago, " +
                   beats.ToString(CultureInfo.InvariantCulture) + " beats" + hitchText + paused + earlyText + frames + (window == null ? "" : "; " + window);
        }

        /// <summary>Treat the game thread as paused (not stalled) until now + ms; the latest call wins; 0 ends it. Thread-safe.</summary>
        public void PauseFor(int ms, string reason)
        {
            lock (pauseGate)
            {
                if (ms <= 0)
                {
                    pauseActive = false;
                    return;
                }
                pausedUntil = Environment.TickCount + ms;
                pauseGrantedAt = Environment.TickCount;
                pauseActive = true;
                pauseReason = string.IsNullOrEmpty(reason) ? "paused" : reason;
            }
        }

        /// <summary>
        /// Build 39: ends the running lease only when its reason is still <paramref name="reason"/> (a share lease granted meanwhile
        /// stays); <paramref name="sinceGrantMs"/>: how long ago it was last granted or renewed. Thread-safe.
        /// </summary>
        private bool EndPauseIf(string reason, out int sinceGrantMs)
        {
            lock (pauseGate)
            {
                sinceGrantMs = unchecked(Environment.TickCount - pauseGrantedAt);
                if (!pauseActive || !string.Equals(pauseReason, reason, StringComparison.Ordinal)) return false;
                pauseActive = false;
                return true;
            }
        }

        /// <summary>True while a lease of <see cref="PauseFor"/> runs.</summary>
        public bool IsPaused(out string reason)
        {
            lock (pauseGate)
            {
                reason = pauseReason;
                if (pauseActive && pausedUntil - Environment.TickCount <= 0) pauseActive = false;   // expired (wrap-safe)
                return pauseActive;
            }
        }

        /// <summary>Resolves the Gameloft.Engine members; false (and one line) when the game is not there.</summary>
        public bool Bind(Type gameApplication)
        {
            try
            {
                if (gameApplication == null) return false;
                instanceProperty = gameApplication.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                contextProperty = gameApplication.GetProperty("Context", BindingFlags.Public | BindingFlags.Instance);
                suspendField = gameApplication.GetField("suspendUpdateInBackground", BindingFlags.NonPublic | BindingFlags.Instance);
                totalTimeField = gameApplication.GetField("totalTime", BindingFlags.NonPublic | BindingFlags.Instance);
                interruptedProperty = gameApplication.GetProperty("Interrupted", BindingFlags.Public | BindingFlags.Instance);
                timeField = gameApplication.GetField("time", BindingFlags.NonPublic | BindingFlags.Instance);
                if (timeField != null && timeField.FieldType != typeof(double)) timeField = null;
                return instanceProperty != null && contextProperty != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void Run()
        {
            DeviceMonitor device = Device;
            if (device != null)
            {
                // Build 34: this thread is the device's only reader (never the game thread).
                device.BindReaderThread();
                if (device.Note == null) device.Note = Note;
                // Build 35: the CPU the game thread last ran on (its /proc stat), read with the device.
                if (device.GameThreadTid == null) device.GameThreadTid = () => gameTid;
            }
            // Build 35: a CPU baseline for the busiest threads, so the first snapshot of a start has a list (it was always empty).
            Baseline();
            try
            {
                if (instanceProperty == null)
                {
                    Type app = LoadedTypes.EngineType("Gameloft.Engine.GameApplication");
                    if (!Bind(app))
                    {
                        report("[watchdog] Gameloft.Engine.GameApplication not found: game-thread watchdog off");
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                report("[watchdog] reflection failed, watchdog off: " + ex.Message);
                return;
            }

            double lastTotal = -1;
            int lastTotalChange = Environment.TickCount;
            int hitchFrom = lastTotalChange;   // the hitch probe's: the clock last moved, or the game was last paused or in the background
            bool announced = false;
            bool hitchProbe = HitchMs > 0 && totalTimeField != null;
            if (HitchMs > 0 && !hitchProbe) report("[watchdog] GameApplication.totalTime not found: no hitch probe");
            int tick = hitchProbe ? Math.Min(intervalMs, HitchPollMs) : intervalMs;
            lastPost = Environment.TickCount - intervalMs;
            while (!stopped)
            {
                try
                {
                    Thread.Sleep(tick);
                    if (device != null) device.Sample(Environment.TickCount, false);   // cached: reads every DeviceMonitor.SampleIntervalMs
                    object app = instanceProperty.GetValue(null, null);
                    if (app == null)
                    {
                        lastBeat = Environment.TickCount;   // not created yet: nothing to watch
                        continue;
                    }
                    if (Environment.TickCount - lastPost >= intervalMs - tick / 2 && Interlocked.CompareExchange(ref beatOutstanding, 1, 0) == 0)
                    {
                        var context = contextProperty.GetValue(app, null) as SynchronizationContext;
                        lastPost = Environment.TickCount;
                        if (context != null) context.Post(beatCallback, null);
                        else beatOutstanding = 0;
                    }
                    if (!announced && gameTid != 0)
                    {
                        announced = true;
                        Note("[watchdog] game thread is tid " + gameTid.ToString(CultureInfo.InvariantCulture) + " " + NameGameThread());
                    }
                    if (!otherBeatReported && otherBeatTid != 0)
                    {
                        otherBeatReported = true;
                        report("[watchdog] a heartbeat ran on tid " + otherBeatTid.ToString(CultureInfo.InvariantCulture) + ", not on the game thread " +
                               gameTid.ToString(CultureInfo.InvariantCulture) + ": another thread drains GameApplication.Context too");
                    }

                    // The settings page (§8.5): the game loop is paused on purpose; behave as in the background.
                    string pauseText;
                    string resumedText = null;
                    if (IsPaused(out pauseText))
                    {
                        int pausedNow = Environment.TickCount;
                        if (!pauseReported)
                        {
                            pauseReported = true;
                            leaseBackground = false;
                            leaseBackgroundMs = 0;
                            leaseBackgrounds = 0;
                            leaseBackgroundBeforeMs = -1;
                            if (pendingBackground)
                            {
                                // Build 40 review: a background whose line waited for the grace, and a new pause began first: carried on.
                                pendingBackground = false;
                                leaseBackground = true;
                                leaseBackgroundSince = pendingSince;
                                leaseBackgrounds = 1;
                                leaseBackgroundBeforeMs = Math.Max(0, unchecked(pausedNow - pendingSince));
                            }
                            else if (wentToBackground)
                            {
                                // Build 40 (the tester's build-39 report, 6.2: "background for 0.1 s … back before the pause ended" and
                                // "back from the background after 25.1 s" in the same millisecond): a background that began before this
                                // pause is carried into the lease's own count, from its real start, and ends with the lease's one line.
                                wentToBackground = false;
                                leaseBackground = true;
                                leaseBackgroundSince = backgroundSince;
                                leaseBackgrounds = 1;
                                leaseBackgroundBeforeMs = Math.Max(0, unchecked(pausedNow - backgroundSince));
                            }
                            afterLease = false;
                            leasePeriod = ReadPeriod();
                            leaseTotal = ReadTotal(app);
                            leaseRunning = false;
                            Note("[watchdog] paused: " + pauseText);
                            OnPaused("paused: " + pauseText);
                        }
                        else
                        {
                            // Build 39: the paused time of the current frame histogram (its "frames:" line says so).
                            int slice = unchecked(pausedNow - lastPausedPoll);
                            framePausedMs += slice;
                            framePauseReason = pauseText;
                            lock (frameWindowGate)
                            {
                                windowPausedMs += slice;
                                windowPauseReason = AddReason(windowPauseReason, pauseText);
                            }
                        }
                        lastPausedPoll = pausedNow;
                        // Build 39: the period goes on while paused (a match that begins under a lease is its own period).
                        if (hitchProbe) SampleFrame(app, false);
                        resumedText = EndPageLeaseEarly ? EarlyLeaseEnd(app, pauseText, pausedNow) : null;
                        if (resumedText == null)
                        {
                            // Build 38 (the build-37 report's blind spot): the game can go to the background while the page is open; seen
                            // here, so the end of the lease can still say so and the return gets its "back from the background" line.
                            // Review fix: not while the in-game browser is open (it pauses the game's activity itself).
                            if (!IsBrowserOpen()) TrackLeaseBackground(app, Environment.TickCount);
                            lastBeat = Environment.TickCount;
                            hitchFrom = lastBeat;   // the frame clock stands while paused: not a hitch, then or after
                            stallReports = 0;
                            hitchOpen = false;
                            inBackground = true;    // build 35: the page pauses the activity too; one call for both
                            continue;
                        }
                    }
                    if (pauseReported)
                    {
                        pauseReported = false;
                        lastBeat = Environment.TickCount;   // the lease ended: the next stall is measured from here
                        if (resumedText != null)
                        {
                            // Build 39: the frame clock already runs; a hitch is measured from now (not from the lease's start).
                            hitchFrom = lastBeat;
                            lastTotal = ReadTotal(app);
                            lastTotalChange = lastBeat;
                        }
                        Note(resumedText ?? "[watchdog] resumed");
                        EndLeaseBackground(app, Environment.TickCount);
                    }

                    double total = totalTimeField == null ? -2 : (double)totalTimeField.GetValue(app);
                    int now = Environment.TickCount;
                    bool moved = total != lastTotal;
                    if (moved)
                    {
                        lastTotal = total;
                        lastTotalChange = now;
                        hitchFrom = now;
                    }
                    bool suspended;
                    // Android: in the background the native loop stops calling UpdateWorlds and only Interrupted says so.
                    bool background = ReadBackground(app, out suspended);
                    // Build 38 review: just after the page's lease, a background flag still set waits for LeaseGraceMs (the game's
                    // activity resumes a moment after the in-game browser closes); after that it is a background since the lease ended.
                    bool sinceLease = false;
                    if (afterLease)
                    {
                        if (!background)
                        {
                            afterLease = false;
                            if (pendingBackground)
                            {
                                // Build 40 review: back within the grace; when exactly is not known (the browser was open, or the
                                // activity resumed just after the pause): one line, with the upper bound.
                                pendingBackground = false;
                                Note("[watchdog] the game was in the background from " +
                                     (pendingBeforeMs >= 0 ? Seconds(pendingBeforeMs) + " s before the page's pause began" : "during the page's pause") +
                                     " until at most " + Seconds(unchecked(now - leaseEndedAt)) + " s after it ended (at most " + Seconds(unchecked(now - pendingSince)) +
                                     " s; the in-game browser was open or the game's activity resumed after the pause, so its return was not seen)");
                            }
                        }
                        else if (unchecked(now - leaseEndedAt) >= LeaseGraceMs)
                        {
                            afterLease = false;
                            sinceLease = !inBackground;
                        }
                    }
                    if (background != inBackground && !afterLease)
                    {
                        // Build 35: one call per pause (the host's status line), at the poll that first sees it.
                        inBackground = background;
                        if (background)
                        {
                            wentToBackground = true;
                            backgroundSince = sinceLease ? leaseEndedAt : now;
                            if (sinceLease && pendingBackground)
                            {
                                // Build 40 review: the background whose line waited for the grace is still there: one line from its
                                // real start, then "back from the background after N s" at the return.
                                pendingBackground = false;
                                backgroundSince = pendingSince;
                                Note("[watchdog] the game went to the background " +
                                     (pendingBeforeMs >= 0 ? Seconds(pendingBeforeMs) + " s before the page's pause began" : "during the page's pause") +
                                     " (" + Seconds(unchecked(now - pendingSince)) + " s ago) and is still there " + Seconds(unchecked(now - leaseEndedAt)) +
                                     " s after the pause ended");
                            }
                            else if (sinceLease)
                            {
                                Note("[watchdog] the game is still in the background " +
                                     (unchecked(now - leaseEndedAt) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) +
                                     " s after the page's pause ended (it went there while the page was open, or its activity did not resume)");
                            }
                            OnPaused("the game went to the background");
                        }
                        else if (wentToBackground)
                        {
                            // Build 37: the return, with how long the game was away (no stall is measured in the background).
                            wentToBackground = false;
                            Note("[watchdog] back from the background after " +
                                 (unchecked(now - backgroundSince) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s");
                        }
                    }
                    if (hitchProbe)
                    {
                        if (background) hitchFrom = now;
                        CheckHitch(now, moved, background, hitchFrom);
                        SampleFrame(app, moved && !background);
                    }
                    // Build 38 review: in the background the stall clock restarts at every poll (it did only once the lag passed the
                    // first threshold), so a game that has just come back is not measured from up to one threshold before its return.
                    if (background) lastBeat = Environment.TickCount;
                    int lag = Environment.TickCount - lastBeat;
                    if (lag < ReportAtMs[0])
                    {
                        if (stallReports > 0) report("[watchdog] the game thread runs again (after " + stallReports.ToString(CultureInfo.InvariantCulture) + " stall reports)");
                        stallReports = 0;
                        continue;
                    }
                    if (background)
                    {
                        // In the background the game does not update: not a stall. Build 37: Android sets only Interrupted
                        // (suspendUpdateInBackground stays false), so the test is "background", not "suspended" (the owner's build-36
                        // log had a false 5 s STALL while the game was in the background).
                        lastBeat = Environment.TickCount;
                        continue;
                    }
                    if (stallReports >= ReportAtMs.Length || lag < ReportAtMs[stallReports]) continue;
                    stallReports++;
                    report(Snapshot(lag, Environment.TickCount - lastTotalChange, suspended, stallReports == 2));
                    if (stallReports == 2 || stallReports == 4) StartThreadDump();
                }
                catch (Exception ex)
                {
                    report("[watchdog] " + ex.GetType().Name + ": " + ex.Message);
                    try { Thread.Sleep(10000); } catch (Exception) { }
                }
            }
        }

        /// <summary>
        /// The hitch probe (watchdog thread, every poll): a frame clock that has stood for <see cref="HitchMs"/> opens a hitch (the
        /// snapshot now, while the game thread is still blocked, and the dump for the first ones); the clock moving again (or
        /// the game going to the background) closes it.
        /// </summary>
        private void CheckHitch(int now, bool moved, bool background, int clockMovedAt)
        {
            if (!armed) Arm();
            if (hitchOpen)
            {
                if (moved || background) CloseHitch(now, background);
                return;
            }
            int standing = now - clockMovedAt;
            if (moved || background || standing < HitchMs) return;
            hitchOpen = true;
            hitchSince = clockMovedAt;
            Interlocked.Increment(ref hitches);
            hitchReported = armed;
            if (!armed) return;
            int n = Interlocked.Increment(ref armedHitches);
            if (n <= HitchSnapshots)
                Note(Snapshot(standing, standing, false, false, "HITCH: the game thread has not finished a frame for "));
            // Build 33 review: only the first hitches of a start get a dump, managed and native counted together (the spacing
            // alone let a later hitch take a managed dump that an earlier, closer hitch had left for it).
            bool inRoom = InSpawnRoom();
            bool anyDump = HitchDumps > 0 || HitchManagedDumps > 0;
            if (inRoom && anyDump && spawnRoomDumps >= SpawnRoomDumpsPerStart)
            {
                // Build 39: the same spawn stall again; it takes no dump slot, so the budget stays for other hitches.
                armedDumpSkips++;
                hitchDumped = "not dumped (at most " + SpawnRoomDumpsPerStart.ToString(CultureInfo.InvariantCulture) +
                              " dump per start for a hitch inside a bot spawn room, and this start has had it)";
                return;
            }
            int slot = n - armedDumpSkips;   // build 39: the dump budget counts the hitches that could take a dump
            if (HitchManagedDump != null && slot <= HitchManagedDumps && managedHitchDumps < HitchManagedDumps &&
                (managedHitchDumps == 0 || unchecked(now - lastManagedHitchDump) >= HitchManagedDumpSpacingMs))
            {
                managedHitchDumps++;
                lastManagedHitchDump = now;
                if (inRoom) spawnRoomDumps++;
                Note("[watchdog] hitch " + n.ToString(CultureInfo.InvariantCulture) + ": a managed thread dump (" +
                     managedHitchDumps.ToString(CultureInfo.InvariantCulture) + " of at most " + HitchManagedDumps.ToString(CultureInfo.InvariantCulture) +
                     " per start), off the game thread");
                hitchDumped = StartThreadDump(HitchManagedDump) ? "dumped: a managed thread dump" : "not dumped (no game thread tid yet)";
            }
            else if (slot <= HitchDumps)
            {
                Action<int, string> dump = HitchDump ?? threadDump;
                if (inRoom && dump != null) spawnRoomDumps++;
                hitchDumped = dump == null ? "not dumped (no thread dump on this platform or with these settings)"
                    : StartThreadDump(dump) ? "dumped: a native thread dump" : "not dumped (no game thread tid yet)";
            }
            else
            {
                int most = HitchDumps > HitchManagedDumps ? HitchDumps : HitchManagedDumps;
                hitchDumped = most <= 0 ? "not dumped (hitch dumps are off)"
                    : "not dumped (only the first " + most.ToString(CultureInfo.InvariantCulture) + " of a start)";
            }
        }

        /// <summary>Build 39: <see cref="HitchInSpawnRoom"/>, false when it is null or throws.</summary>
        private bool InSpawnRoom()
        {
            try
            {
                Func<bool> room = HitchInSpawnRoom;
                return room != null && room();
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Once <see cref="HitchArmed"/> is true: one line with the hitches counted before.</summary>
        private void Arm()
        {
            Func<bool> gate = HitchArmed;
            if (gate != null)
            {
                try
                {
                    if (!gate()) return;
                }
                catch (Exception)
                {
                    return;
                }
            }
            armed = true;
            // Build 35: the first HITCH snapshot after arming lists the threads busy since now, not an empty list.
            Baseline();
            if (gate == null) return;
            int early = hitches;
            Note("[watchdog] hitch probe armed: " + early.ToString(CultureInfo.InvariantCulture) + (early == 1 ? " hitch" : " hitches") + " of " +
                 HitchMs.ToString(CultureInfo.InvariantCulture) + " ms or more before (longest " + longestHitchMs.ToString(CultureInfo.InvariantCulture) +
                 " ms); from now on each one gets a snapshot");
        }

        /// <summary>The open hitch ended: "hitch over" with about how long the frame clock stood (when it got a notice).</summary>
        private void CloseHitch(int now, bool background)
        {
            hitchOpen = false;
            int stood = now - hitchSince;
            if (stood > longestHitchMs) longestHitchMs = stood;
            if (!hitchReported)
            {
                if (earlyLines >= EarlyHitchLines)
                {
                    if (EarlyHitchLines > 0) earlyLinesDropped++;   // build 40 (report 6.4): on the status line (0: the lines are off, no limit)
                    return;
                }
                earlyLines++;
                Note("[watchdog] hitch before the probe was armed: " + (background ? "the game went to the background after " : "the frame clock stood about ") +
                     stood.ToString(CultureInfo.InvariantCulture) + " ms, until now (early hitch " + hitches.ToString(CultureInfo.InvariantCulture) +
                     "; no snapshot)");
                return;
            }
            Note("[watchdog] hitch over: " + (background ? "the game went to the background after " : "the game thread finished a frame again after about ") +
                 stood.ToString(CultureInfo.InvariantCulture) + " ms (hitch " + armedHitches.ToString(CultureInfo.InvariantCulture) + " of this start); " +
                 (hitchDumped ?? "not dumped"));
            hitchDumped = null;
        }

        private void Note(string line)
        {
            Action<string> notice = Notice;
            if (notice != null) notice(line);
            else report(line);
        }

        /// <summary>
        /// Build 39 (watchdog thread, every paused poll with <see cref="EndPageLeaseEarly"/>): the page's lease ends when the game is
        /// clearly running again: a match period began since the pause began, or the in-game browser is closed and the frame clock
        /// moved at every poll for <see cref="LeaseGraceMs"/> (a frozen clock, the game in the background or the browser open keep the
        /// pause). Review fix: the match rule too waits while the browser is open and the frame clock stands (a match that begins
        /// behind the browser). Only a lease whose reason is <see cref="PageLeaseReason"/>. The one "resumed" line, or null (still paused).
        /// </summary>
        private string EarlyLeaseEnd(object app, string pauseText, int now)
        {
            string page = PageLeaseReason;
            if (page == null || !string.Equals(pauseText, page, StringComparison.Ordinal)) return null;
            string why = null;
            int period = ReadPeriod();
            double total = ReadTotal(app);
            bool moved = totalTimeField != null && total != leaseTotal;
            leaseTotal = total;
            bool open = IsBrowserOpen();
            // Review fix: a match that begins behind the open in-game browser (its activity paused: no frames) keeps the pause; the
            // browser closed, or frames running (a browser flag left set would not stop it), end it.
            if (period > leasePeriod && MatchClock.IsMatch(period) && (!open || moved))
            {
                why = MatchClock.Name(period) + " began (its GS World was created)";
            }
            else
            {
                if (!moved || open)
                {
                    leaseRunning = false;
                }
                else if (!leaseRunning)
                {
                    leaseRunning = true;
                    leaseRunningSince = now;
                }
                else if (unchecked(now - leaseRunningSince) >= LeaseGraceMs)
                {
                    why = "the in-game browser is closed and the game has run frames for " +
                          (unchecked(now - leaseRunningSince) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s";
                }
            }
            if (why == null) return null;
            int sinceGrant;
            if (!EndPauseIf(page, out sinceGrant)) return null;
            Interlocked.Increment(ref earlyLeaseEnds);
            leaseRunning = false;
            // Build 41 (the tester's build-40 report, 6.3: "the page's last request was 6.9 s ago" 3.0 s after the page's report): the
            // time is since the last lease grant, and the report the page sends while it hides does not renew the lease (build 38).
            return "[watchdog] resumed: the page's pause ended early, " + why + "; the page's last lease renewal was " +
                   (sinceGrant / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) +
                   " s ago (its requests renew it, the report it sends while it hides does not; its lease would have run " +
                   (NotNegative(PageLeaseRemaining(sinceGrant)) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s more)";
        }

        /// <summary>The lease length the last grant gave, minus the time since it (the lease was <see cref="PauseFor"/>'s ms).</summary>
        private int PageLeaseRemaining(int sinceGrantMs)
        {
            lock (pauseGate) return unchecked(pausedUntil - pauseGrantedAt) - sinceGrantMs;
        }

        /// <summary>The match period (<see cref="MatchPeriod"/>), or -1 when there is none or it failed.</summary>
        private int ReadPeriod()
        {
            try
            {
                Func<int> match = MatchPeriod;
                return match == null ? -1 : match();
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>The game's <c>totalTime</c>, or -2 when it cannot be read.</summary>
        private double ReadTotal(object app)
        {
            try
            {
                return totalTimeField == null ? -2 : (double)totalTimeField.GetValue(app);
            }
            catch (Exception)
            {
                return -2;
            }
        }

        private static int NotNegative(int value)
        {
            return value < 0 ? 0 : value;
        }

        private static string Times(int n)
        {
            return n.ToString(CultureInfo.InvariantCulture) + (n == 1 ? " time" : " times");
        }

        /// <summary>Build 38 review: <see cref="BrowserOpen"/>, false when it is null or throws.</summary>
        private bool IsBrowserOpen()
        {
            try
            {
                Func<bool> open = BrowserOpen;
                return open != null && open();
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>The game's own background flags: <c>suspendUpdateInBackground</c> (PC) or <c>Interrupted</c> (Android).</summary>
        private bool ReadBackground(object app, out bool suspended)
        {
            suspended = suspendField != null && (bool)suspendField.GetValue(app);
            return suspended || (interruptedProperty != null && (bool)interruptedProperty.GetValue(app, null));
        }

        /// <summary>
        /// Build 38: during the page's lease, the background flags are still read (the lease used to hide them: <c>inBackground</c> is
        /// set for the lease, so a background that began under it and lasted past it was never a transition, and neither
        /// "back from the background" nor the background's status line was ever written). Watchdog thread only.
        /// </summary>
        private void TrackLeaseBackground(object app, int now)
        {
            bool suspended;
            bool background;
            try
            {
                background = ReadBackground(app, out suspended);
            }
            catch (Exception)
            {
                return;
            }
            if (background && !leaseBackground)
            {
                leaseBackground = true;
                leaseBackgroundSince = now;
                leaseBackgrounds++;
            }
            else if (!background && leaseBackground)
            {
                leaseBackground = false;
                leaseBackgroundMs += unchecked(now - leaseBackgroundSince);
            }
        }

        /// <summary>
        /// Build 38: the lease ended. Still in the background: it counts as a background from the time the lease first saw it (one
        /// line now, "back from the background after N s" at the return). Back before the lease ended: one line with the time.
        /// Watchdog thread only.
        /// </summary>
        private void EndLeaseBackground(object app, int now)
        {
            bool browserOpen = IsBrowserOpen();
            if (!browserOpen) TrackLeaseBackground(app, now);
            pendingBackground = false;
            if (leaseBackground && (browserOpen || (leaseBackgroundBeforeMs >= 0 && leaseBackgrounds == 1)))
            {
                // Build 40 review: behind the open in-game browser the flag is the browser's own pause, and a carried background still
                // set may be the activity resuming a moment after the pause: the line waits for LeaseGraceMs (the build-38 grace), then
                // says "still there" (from the background's real start) or "back … at most N s after it ended".
                pendingBackground = true;
                pendingSince = leaseBackgroundSince;
                pendingBeforeMs = leaseBackgrounds == 1 ? leaseBackgroundBeforeMs : -1;
                leaseBackground = false;
                wentToBackground = false;
            }
            else if (leaseBackground)
            {
                inBackground = true;
                wentToBackground = true;
                backgroundSince = leaseBackgroundSince;
                if (leaseBackgroundBeforeMs >= 0 && leaseBackgrounds == 1)
                {
                    Note("[watchdog] the game went to the background " + Seconds(leaseBackgroundBeforeMs) + " s before the page's pause began (" +
                         Seconds(unchecked(now - leaseBackgroundSince)) + " s ago) and is still there now that the pause ended");
                }
                else
                {
                    Note("[watchdog] the game went to the background during the page's pause " + Seconds(unchecked(now - leaseBackgroundSince)) +
                         " s ago and is still there now that the pause ended" + BeforePart());
                }
            }
            else if (leaseBackgrounds > 0)
            {
                if (leaseBackgroundBeforeMs >= 0)
                {
                    // Build 40: one line for a background that began before the pause and ended during it (with any later ones).
                    Note("[watchdog] the game was in the background for " + Seconds(leaseBackgroundMs) + " s, from " + Seconds(leaseBackgroundBeforeMs) +
                         " s before the page's pause began (" + leaseBackgrounds.ToString(CultureInfo.InvariantCulture) +
                         (leaseBackgrounds == 1 ? " time" : " times") + "; back before the pause ended)");
                }
                else
                {
                    Note("[watchdog] the game was in the background for " + Seconds(leaseBackgroundMs) +
                         " s during the page's pause (" + leaseBackgrounds.ToString(CultureInfo.InvariantCulture) +
                         (leaseBackgrounds == 1 ? " time" : " times") + "; back before the pause ended)");
                }
            }
            if (!leaseBackground && !wentToBackground)
            {
                // Build 38 review: the lease set inBackground for its whole length; the next polls judge the background flags again,
                // after LeaseGraceMs if they are still set (Android: the game's activity resumes a moment after the browser closes).
                inBackground = false;
                afterLease = true;
                leaseEndedAt = now;
            }
            leaseBackground = false;
            leaseBackgroundMs = 0;
            leaseBackgrounds = 0;
            leaseBackgroundBeforeMs = -1;
        }

        /// <summary>Build 40: " (the first of 2 backgrounds began 12.3 s before the pause)" when the lease began in a background, or "".</summary>
        private string BeforePart()
        {
            return leaseBackgroundBeforeMs < 0 ? "" : " (the first of " + leaseBackgrounds.ToString(CultureInfo.InvariantCulture) +
                   " backgrounds began " + Seconds(leaseBackgroundBeforeMs) + " s before the pause)";
        }

        private static string Seconds(int ms)
        {
            return (ms / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>Build 35: a pause began (<see cref="Paused"/>). Never throws.</summary>
        private void OnPaused(string why)
        {
            Interlocked.Increment(ref pauses);
            try
            {
                Action<string> paused = Paused;
                if (paused != null) paused(why);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 35: reads every thread's CPU time once without a line (<see cref="IThreadSnapshot.Busiest"/> with 0 lines), so the next
        /// snapshot's busiest threads are the ones busy since now. At the watchdog's start and when the hitch probe is armed. Never throws.
        /// </summary>
        private void Baseline()
        {
            try
            {
                Snapshotter().Busiest(gameTid, 0);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>The thread dump runs on its own thread: it may block (a runtime lock held by the stalled thread).</summary>
        private void StartThreadDump()
        {
            StartThreadDump(threadDump);
        }

        /// <summary>Starts <paramref name="dump"/> on a thread of its own; false when there is none or no game thread tid yet.</summary>
        private bool StartThreadDump(Action<int, string> dump)
        {
            int tid = gameTid;
            if (dump == null || tid == 0) return false;
            string comm = ThreadName(tid);
            var thread = new Thread(() =>
            {
                try
                {
                    dump(tid, comm);
                }
                catch (Exception ex)
                {
                    report("[watchdog] thread dump failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            });
            thread.IsBackground = true;
            thread.Name = "mcvs-threaddump";
            thread.Start();
            return true;
        }

        /// <summary>
        /// Build 33 (watchdog thread, every poll of the hitch probe): one frame-time sample when the frame clock moved since the last
        /// poll (the game's last dt, read by reflection here, nothing on the game thread), and the per-match histogram's line when
        /// <see cref="MatchPeriod"/> went up.
        /// </summary>
        private void SampleFrame(object app, bool sample)
        {
            Func<int> match = MatchPeriod;
            if (match != null)
            {
                int current;
                try
                {
                    current = match();
                }
                catch (Exception)
                {
                    current = frameMatch;
                }
                // Periods only go up; a lower value (none expected: one reader) is ignored like a failed read.
                if (current > frameMatch)
                {
                    // Build 34: the device's part of the period that ended (thermal at its start and end, the highest, the CPU MHz).
                    DeviceMonitor device = Device;
                    string devicePart = device == null ? null : device.EndPeriod(Environment.TickCount, frameMatch < 0);
                    if (frameMatch >= 0 && (periodFrames.Samples > 0 || framePausedMs > 0) && frameLines < FrameLineLimit)
                    {
                        frameLines++;
                        Note("[watchdog] frames: " + MatchClock.Span(frameMatch) + ": " + DescribeFrames() + PausedPart(framePausedMs, framePauseReason) +
                             (devicePart == null ? "" : "; " + devicePart) + "; the next histogram starts now");
                    }
                    ResetFrames();
                    frameMatch = current;
                    ReadCap(Environment.TickCount, true);
                }
            }
            if (!sample || timeField == null) return;
            double dtMs = (double)timeField.GetValue(app) * 1000.0;
            if (dtMs <= 0 || double.IsNaN(dtMs) || double.IsInfinity(dtMs)) return;
            ReadCap(Environment.TickCount, false);
            // Build 39: whether a game-thread gate wait of 1 ms or more came since the previous sample's poll.
            int wait = -1;
            Func<long> mark = GateWaitMark;
            if (mark != null)
            {
                try
                {
                    long m = mark();
                    wait = lastGateMark < 0 ? -1 : m != lastGateMark ? 1 : 0;
                    lastGateMark = m;
                }
                catch (Exception)
                {
                    wait = -1;
                }
            }
            periodFrames.Add(dtMs, capLimitMs, wait);
            lock (frameWindowGate) windowFrames.Add(dtMs, capLimitMs, wait);
        }

        private void ResetFrames()
        {
            periodFrames.Clear();
            frameHitchBase = hitches;
            framePausedMs = 0;
            framePauseReason = null;
        }

        /// <summary>
        /// Build 39: the FPS cap (<see cref="FpsCap"/>), read on this thread at a period change and at most every 5 s: "fps cap 120" and
        /// its late limit (1.2 times its frame time), "no fps cap", or nothing known.
        /// </summary>
        private void ReadCap(int now, bool force)
        {
            Func<int> cap = FpsCap;
            if (cap == null || (!force && capRead && unchecked(now - capReadAt) < 5000)) return;
            capRead = true;
            capReadAt = now;
            int fps;
            try
            {
                fps = cap();
            }
            catch (Exception)
            {
                fps = -1;
            }
            if (fps > 0)
            {
                capText = "fps cap " + fps.ToString(CultureInfo.InvariantCulture);
                capLimitMs = 1.2 * 1000.0 / fps;
            }
            else if (fps == 0)
            {
                capText = "no fps cap";
                capLimitMs = 0;
            }
            else if (capText == null)
            {
                capLimitMs = 0;
            }
        }

        /// <summary>
        /// Build 39 (the device report's item 3: the page's lease covered the first 31 s of a match and its line did not say so):
        /// "; the watchdog was paused for 31.2 s of it (MCVS Encore page open: no frame samples, hitches or stalls then)", or "".
        /// </summary>
        private static string PausedPart(int pausedMs, string reason)
        {
            if (pausedMs < 100) return "";
            return "; the watchdog was paused for " + (pausedMs / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s of it (" +
                   (string.IsNullOrEmpty(reason) ? "paused" : reason) + ": no frame samples, hitches or stalls then)";
        }

        /// <summary>
        /// Build 39 (the device report's 5.2 item 8: the status line's frames part counted from the match start while its CPU part covered the
        /// time since the last status line): the frames since the previous status line, then a new window. Status lines only.
        /// </summary>
        private string TakeFrameWindow()
        {
            FrameStats copy;
            int hitchBase, paused;
            string reason;
            lock (frameWindowGate)
            {
                copy = windowFrames.Copy();
                windowFrames.Clear();
                hitchBase = windowHitchBase;
                windowHitchBase = hitches;
                paused = windowPausedMs;
                windowPausedMs = 0;
                reason = windowPauseReason;
                windowPauseReason = null;
            }
            string where = frameMatch <= 0 ? "" : MatchClock.IsMatch(frameMatch) ? " (now in " + MatchClock.Name(frameMatch) + ")" : " (now " + MatchClock.Name(frameMatch) + ")";
            if (copy.Samples <= 0) return paused >= 100 ? "; frames since the last status line" + where + ": none sampled" + PausedPart(paused, reason) : "";
            return "; frames since the last status line" + where + ": " + copy.Describe(hitches - hitchBase, HitchMs, capText) + PausedPart(paused, reason);
        }

        /// <summary>
        /// Build 41: the window's pause reasons, each once in the order seen ("MCVS Encore page open", then "…; another reason"), at most
        /// three, then "and others".
        /// </summary>
        internal static string AddReason(string reasons, string reason)
        {
            if (string.IsNullOrEmpty(reason)) return reasons;
            if (string.IsNullOrEmpty(reasons)) return reason;
            foreach (string r in reasons.Split(new[] { "; " }, StringSplitOptions.None))
            {
                if (string.Equals(r, reason, StringComparison.Ordinal) || r == "and others") return reasons;
            }
            return reasons.Split(new[] { "; " }, StringSplitOptions.None).Length >= 3 ? reasons + "; and others" : reasons + "; " + reason;
        }

        /// <summary>"412 frame-time samples (...): mean 9.1 ms, longest 52.0 ms; over 10.0 ms 4.4% (18), ...; 1 hitch of 700 ms or more".</summary>
        internal string DescribeFrames()
        {
            return periodFrames.Describe(hitches - frameHitchBase, HitchMs, capText);
        }

        /// <summary>
        /// One frame-time histogram (build 33; build 39: a class, for the match period's line and the status window, with the late share
        /// against the FPS cap and the gate-wait split of item 7).
        /// </summary>
        internal sealed class FrameStats
        {
            public int Samples;
            public double SumMs;
            public double MaxMs;
            public readonly int[] Over = new int[4];   // samples over FrameLimitsMs[i]
            public int CapSamples, CapLate;            // samples with a known cap, and those over 1.2 times its frame time
            public int WaitSamples, WaitLate;          // cap-known samples after a poll with a game-thread gate wait of 1 ms or more, late vs the cap
            public int NoWaitSamples, NoWaitLate;      // cap-known samples after a poll without one
            // Build 40 (the tester's build-39 report, 6.1: the split mixed the cap with the 13.3 ms fallback): the same split for the
            // samples taken while the cap was not known, judged against 13.3 ms; printed only when no sample knew the cap.
            public int FbWaitSamples, FbWaitLate, FbNoWaitSamples, FbNoWaitLate;

            public void Add(double dtMs, double capLimitMs, int wait)
            {
                Samples++;
                SumMs += dtMs;
                if (dtMs > MaxMs) MaxMs = dtMs;
                for (int i = 0; i < FrameLimitsMs.Length; i++)
                {
                    if (dtMs > FrameLimitsMs[i]) Over[i]++;
                }
                // Late against the cap; without a known cap against 13.3 ms (1.2 times 90 FPS).
                bool late = dtMs > (capLimitMs > 0 ? capLimitMs : FrameLimitsMs[1]);
                if (capLimitMs > 0)
                {
                    CapSamples++;
                    if (late) CapLate++;
                }
                if (capLimitMs > 0)
                {
                    if (wait == 1)
                    {
                        WaitSamples++;
                        if (late) WaitLate++;
                    }
                    else if (wait == 0)
                    {
                        NoWaitSamples++;
                        if (late) NoWaitLate++;
                    }
                }
                else if (wait == 1)
                {
                    FbWaitSamples++;
                    if (late) FbWaitLate++;
                }
                else if (wait == 0)
                {
                    FbNoWaitSamples++;
                    if (late) FbNoWaitLate++;
                }
            }

            public void Clear()
            {
                Samples = CapSamples = CapLate = WaitSamples = WaitLate = NoWaitSamples = NoWaitLate = 0;
                FbWaitSamples = FbWaitLate = FbNoWaitSamples = FbNoWaitLate = 0;
                SumMs = MaxMs = 0;
                for (int i = 0; i < Over.Length; i++) Over[i] = 0;
            }

            public FrameStats Copy()
            {
                var c = new FrameStats
                {
                    Samples = Samples, SumMs = SumMs, MaxMs = MaxMs, CapSamples = CapSamples, CapLate = CapLate,
                    WaitSamples = WaitSamples, WaitLate = WaitLate, NoWaitSamples = NoWaitSamples, NoWaitLate = NoWaitLate,
                    FbWaitSamples = FbWaitSamples, FbWaitLate = FbWaitLate, FbNoWaitSamples = FbNoWaitSamples, FbNoWaitLate = FbNoWaitLate,
                };
                Array.Copy(Over, c.Over, Over.Length);
                return c;
            }

            public string Describe(int hitchCount, int hitchMs, string capText)
            {
                int n = Samples;
                if (n <= 0) return "no frame-time samples";
                var sb = new StringBuilder();
                sb.Append(n.ToString(CultureInfo.InvariantCulture)).Append(" frame-time samples (the game's last frame, one per ")
                  .Append(HitchPollMs.ToString(CultureInfo.InvariantCulture)).Append(" ms poll): mean ")
                  .Append((SumMs / n).ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms, longest ")
                  .Append(MaxMs.ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms");
                // Build 39 (the device report's 3.4): 100.0 ms is the longest dt the engine reports (the frame clock is not the hitch).
                if (MaxMs >= 99.95 && MaxMs <= 100.05) sb.Append(" (100.0 ms looks like a cap on the engine's frame time (inferred, not checked); see the hitch lines for longer frames)");
                for (int i = 0; i < FrameLimitNames.Length; i++)
                {
                    int over = Over[i];
                    sb.Append(i == 0 ? "; over " : ", over ").Append(FrameLimitNames[i]).Append(" ms ")
                      .Append(Percent(over, n)).Append(" (")
                      .Append(over.ToString(CultureInfo.InvariantCulture)).Append(')');
                }
                if (capText != null)
                {
                    sb.Append("; ").Append(capText);
                    if (CapSamples > 0)
                    {
                        sb.Append(", late vs the cap (over 1.2 times its frame time) ").Append(Percent(CapLate, CapSamples)).Append(" (")
                          .Append(CapLate.ToString(CultureInfo.InvariantCulture)).Append(" of ").Append(CapSamples.ToString(CultureInfo.InvariantCulture)).Append(')');
                    }
                }
                // Build 40 (the tester's build-39 report, 6.1): the split counts the samples that knew the cap (its counts add up to the
                // cap's "of N", but for polls whose wait was not known), and names the ones before the cap was known; without any
                // sample that knew it, the split of all samples against the 13.3 ms fallback, named as such.
                // Build 41 (the tester's build-40 report, 6.1: "33 samples before the cap was known" in a window of 64 = 30 + 33 + 1):
                // the samples before the cap was known are Samples - CapSamples, and the ones with no gate reading (the start's first
                // poll has none to compare with, or the read failed) are named. Build 41 review: the ones before the cap are one count
                // (those with no reading named among them: 30 + 34 = 64, not 30 + 34 + 1); only the ones after the cap was known with
                // no reading are apart (in the cap's "of N", in neither part of the split).
                int fallback = FbWaitSamples + FbNoWaitSamples;
                int beforeCap = n - CapSamples;
                int noReadingBefore = beforeCap - fallback;
                int noReadingAfter = CapSamples - (WaitSamples + NoWaitSamples);
                int noReading = n - (WaitSamples + NoWaitSamples + fallback);
                if (CapSamples > 0 && WaitSamples + NoWaitSamples > 0)
                {
                    AppendSplit(sb, "the cap", WaitSamples, WaitLate, NoWaitSamples, NoWaitLate);
                    if (beforeCap > 0 || noReadingAfter > 0)
                    {
                        sb.Append(" (");
                        if (beforeCap > 0)
                        {
                            sb.Append(CountOf(beforeCap, "sample", "samples")).Append(" before the cap was known not in the split");
                            if (noReadingBefore > 0)
                            {
                                sb.Append(", ").Append(noReadingBefore.ToString(CultureInfo.InvariantCulture)).Append(beforeCap == 1 ? " with" : " of them with")
                                  .Append(" no gate reading: ").Append(NoReadingWhy);
                            }
                        }
                        if (beforeCap > 0 && noReadingAfter > 0) sb.Append("; ");
                        if (noReadingAfter > 0)
                        {
                            sb.Append(CountOf(noReadingAfter, "sample", "samples")).Append(" after the cap was known with no gate reading, in neither count (")
                              .Append(NoReadingWhy).Append(')');
                        }
                        sb.Append(')');
                    }
                }
                else if (CapSamples <= 0 && fallback > 0)
                {
                    AppendSplit(sb, "13.3 ms (1.2 times 90 FPS, used without a known cap)", FbWaitSamples, FbWaitLate, FbNoWaitSamples, FbNoWaitLate);
                    if (noReading > 0)
                    {
                        sb.Append(" (");
                        AppendNoReading(sb, noReading);
                        sb.Append(')');
                    }
                }
                sb.Append("; ").Append(hitchCount.ToString(CultureInfo.InvariantCulture)).Append(hitchCount == 1 ? " hitch" : " hitches")
                  .Append(" of ").Append(hitchMs.ToString(CultureInfo.InvariantCulture)).Append(" ms or more");
                return sb.ToString();
            }

            /// <summary>
            /// Build 41 review: why a sample has no gate reading. The start's first poll can come after the cap was known too (the cap
            /// is read in the same poll, right before the sample), so both reasons stay in every case.
            /// </summary>
            private const string NoReadingWhy = "the start's first poll has none to compare with, or the read failed";

            /// <summary>Build 41: "1 sample with no gate reading, in neither count (the start's first poll has none to compare with, or the read failed)".</summary>
            private static void AppendNoReading(StringBuilder sb, int noReading)
            {
                sb.Append(CountOf(noReading, "sample", "samples")).Append(" with no gate reading, in neither count (").Append(NoReadingWhy).Append(')');
            }

            private static void AppendSplit(StringBuilder sb, string limit, int wait, int waitLate, int noWait, int noWaitLate)
            {
                sb.Append("; game-thread gate waits of 1 ms or more (per ").Append(HitchPollMs.ToString(CultureInfo.InvariantCulture))
                  .Append(" ms poll, not per frame): ").Append(wait.ToString(CultureInfo.InvariantCulture))
                  .Append(wait == 1 ? " sample" : " samples").Append(" after a poll with one, late vs ").Append(limit).Append(' ')
                  .Append(Percent(waitLate, wait))
                  .Append("; ").Append(noWait.ToString(CultureInfo.InvariantCulture)).Append(" without, late ")
                  .Append(Percent(noWaitLate, noWait));
            }

            private static string Percent(int part, int whole)
            {
                return whole <= 0 ? "-" : (part * 100.0 / whole).ToString("0.0", CultureInfo.InvariantCulture) + "%";
            }
        }

        /// <summary>Build 41: "1 sample", "2 samples" (the same rule as GameDataHooks' CountOf).</summary>
        private static string CountOf(long n, string one, string many = null)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n == 1 ? one : many ?? one + "s");
        }

        /// <summary>
        /// Watchdog thread, once after the first beat: the game thread's name for the lines, its managed name or else (build 34,
        /// <see cref="NativeThreadName"/>) its native one; published in <see cref="GameThreadName"/>. "'Thread-31' (its native
        /// name: the managed one is not set)", "'name'", or "(no name)".
        /// </summary>
        private string NameGameThread()
        {
            string name = gameThreadName;
            string suffix = "";
            if (string.IsNullOrEmpty(name) && NativeThreadName)
            {
                string native = ThreadName(gameTid);
                if (!string.IsNullOrEmpty(native))
                {
                    name = gameThreadName = native;
                    suffix = " (its native name: the managed one is not set)";
                }
            }
            gameThreadNameShared = string.IsNullOrEmpty(name) ? null : name;
            return ThreadLabel(name) + suffix;
        }

        /// <summary>Runs ON the game thread inside GameSynchronizationContext.ExecuteItems: must never throw.</summary>
        private void Beat(object state)
        {
            try
            {
                lastBeat = Environment.TickCount;
                beats++;
                int tid = NativeThreads.CurrentTid();
                if (gameTid == 0)
                {
                    // Build 34 review: the names first and the tid last (volatile writes): the watchdog thread names the game thread
                    // once it sees the tid, and a name written after that would overwrite its native name with the empty managed one.
                    string managed = Thread.CurrentThread.Name;
                    gameThreadName = managed;
                    if (!string.IsNullOrEmpty(managed)) gameThreadNameShared = managed;
                    gameManagedThreadId = Thread.CurrentThread.ManagedThreadId;
                    gameTid = tid;
                }
                else if (tid != 0 && tid != gameTid && otherBeatTid == 0)
                {
                    otherBeatTid = tid;
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                beatOutstanding = 0;
            }
        }

        private IThreadSnapshot Snapshotter()
        {
            IThreadSnapshot current = threads;
            if (current == null) threads = current = new ProcThreadSnapshot(null);
            return current;
        }

        private string ThreadName(int tid)
        {
            try
            {
                return Snapshotter().Name(tid) ?? "";
            }
            catch (Exception)
            {
                return "";
            }
        }

        private string Snapshot(int lagMs, int frameClockMs, bool suspended, bool withJava, string headline = "STALL: no game-thread work item ran for ")
        {
            var sb = new StringBuilder();
            sb.Append("[watchdog] ").Append(headline).Append(lagMs.ToString(CultureInfo.InvariantCulture))
              .Append(" ms; frame clock (totalTime) unchanged for ").Append(frameClockMs.ToString(CultureInfo.InvariantCulture))
              .Append(" ms; suspendUpdateInBackground=").Append(suspended ? "true" : "false")
              .Append(HostProcess.Suffix("; ")).Append('\n');
            try
            {
                if (serverState != null) sb.Append("  server: ").Append(serverState()).Append('\n');
            }
            catch (Exception)
            {
            }
            try
            {
                Func<string> context = Context;
                string known = context == null ? null : context();
                if (!string.IsNullOrEmpty(known)) sb.Append("  context: ").Append(known).Append('\n');
            }
            catch (Exception)
            {
            }
            // Build 34: the device as the hitch or stall finds it (read again when the cached reading is over a second old). Build 34
            // review: read after the game thread's state, the busiest threads and the Java stacks (a slow Binder call or sysfs read
            // must not delay them), and put in its place under the server line.
            int deviceAt = sb.Length;
            int tid = gameTid;
            string comm = null;
            IThreadSnapshot source = Snapshotter();
            if (tid != 0)
            {
                sb.Append("  game thread ").Append(tid.ToString(CultureInfo.InvariantCulture)).Append(": ").Append(source.Describe(tid)).Append('\n');
                comm = ThreadName(tid);
            }
            else
            {
                sb.Append("  game thread: unknown (no work item ever ran)\n");
            }
            try
            {
                List<string> lines = source.Busiest(tid, 12);
                sb.Append("  ").Append(source.BusiestTitle).Append(":\n");
                foreach (string line in lines) sb.Append("    ").Append(line).Append('\n');
            }
            catch (Exception ex)
            {
                sb.Append("  ").Append(source.Source).Append(" unreadable: ").Append(ex.Message).Append('\n');
            }
            if (withJava && javaStacks != null)
            {
                try
                {
                    string stacks = javaStacks(comm);
                    if (!string.IsNullOrEmpty(stacks)) sb.Append("  Java stacks:\n").Append(stacks);
                }
                catch (Exception ex)
                {
                    sb.Append("  Java stacks unavailable: ").Append(ex.GetType().Name).Append('\n');
                }
            }
            DeviceMonitor device = Device;
            if (device != null)
            {
                try
                {
                    int now = Environment.TickCount;
                    device.Sample(now, true);
                    sb.Insert(deviceAt, "  " + device.Line(now) + "\n");
                }
                catch (Exception)
                {
                }
            }
            return sb.ToString();
        }
    }
}
