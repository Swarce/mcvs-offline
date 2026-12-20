// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLL and into the net8 tests.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Threading;
using McvsOffline.Embedded.Diagnostics;
using McvsOffline.Server.Core;

namespace McvsOffline
{
    /// <summary>
    /// Entry points the patched game code calls (patcher/Patches: NativeOnlinePatch, HeadlessEnginePatch, PhysicsPatch, StorePatch, InboxPatch,
    /// BotMovePatch). Their
    /// signatures are part of the patch contract (the patcher looks them up by name and parameter types). They run on the game
    /// thread or a loading-pool thread: cheap, never throw (the patched IL also guards every call), and the only one that can
    /// wait is <see cref="EnterPhysicsStep"/>, for at most <c>embedded.physics.stepGateTimeoutMs</c>.
    /// </summary>
    public static class GameHooks
    {
        private static volatile bool allowNativeOnline;
        private static volatile Log log;
        private static volatile BootTrace boot;
        private static int nativeOnlineCalls;
        private static int headlessReports;
        private static int storeReports;
        private static readonly System.Collections.Generic.HashSet<string> storeReported = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        private static int inboxReports;
        private static readonly System.Collections.Generic.HashSet<string> inboxReported = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        // Physics (device test 2). The defaults are the fix; settings.json can revert each part for an A/B run.
        private static volatile bool serverPhysicsMultithreaded;
        private static volatile bool clientPhysicsMultithreaded = true;
        private static volatile bool physicsStepGate = true;            // false: stepGateMode off (kept for the old callers' meaning)
        private static volatile int physicsGateMode = GateAlways;       // build 33: GateOff, GateAuto or GateAlways
        private static volatile int physicsStepGateTimeoutMs = DefaultStepGateTimeoutMs;
        private static readonly object physicsGate = new object();
        private static int physicsGateOwner;   // managed thread id of the World stepping now, 0 = free (under physicsGate)
        private static int physicsWorlds;

        /// <summary>At most this many "physics: … World #N" lines per start (build 40: the rest are counted on the status line).</summary>
        public const int PhysicsWorldLineLimit = 8;
        private static int serverWorldsSingleThreaded;
        private static int physicsSteps;
        private static int physicsContended;
        private static int physicsTimeouts;
        /// <summary>Build 39 (declared before the histogram: static fields start in order): the upper bounds (ms) of the gate-wait histogram's buckets; the last bucket is everything above.</summary>
        internal static readonly double[] WaitBucketsMs = { 0.5, 1, 2, 4, 8, 16 };

        // Build 39 (the device report's 3.5 item 2: Environment.TickCount moves in 4 ms steps on the tester's phone, so build 30's
        // summary counted every wait as 0, 4 or 8 ms): the gate summary from Stopwatch ticks, all under physicsGate.
        private static long physicsWaitTotalTicks, physicsMaxWaitTicks;
        private static long physicsWaits1, physicsWaits4, physicsWaits16;
        private static readonly long[] physicsWaitThreadTicks = new long[3];   // by StepOnGameThread / StepOnOtherThread / StepThreadUnknown
        private static readonly long[] physicsWaitHistogram = new long[WaitBucketsMs.Length + 1];
        private static long gameThreadLongWaits;   // build 39: game-thread gate waits of 1 ms or more (the watchdog's per-frame split)
        // Build 33 (issue #21), all under physicsGate: every step in flight (entered, not yet left), those that run without the
        // gate, the multithreaded Havok worlds built so far (monotonic), and the per-thread and per-match step counters.
        private static int physicsMtWorlds;
        private static int physicsInFlight, physicsUngatedInFlight;
        private static readonly StepCounters[] physicsTotal = { new StepCounters(), new StepCounters(), new StepCounters() };
        private static readonly StepCounters[] physicsMatchStats = { new StepCounters(), new StepCounters(), new StepCounters() };
        private static int physicsMatch = -1;        // MatchPeriod of physicsMatchStats (-1: not read yet)
        private static int physicsMatchLines;
        [ThreadStatic] private static long stepStarted;   // Stopwatch timestamp of this thread's step in flight, 0 = none
        [ThreadStatic] private static int stepThread;      // its StepOnGameThread / StepOnOtherThread / StepThreadUnknown

        /// <summary>How long a physics step waits for another World's step before it goes ahead without the gate.</summary>
        public const int DefaultStepGateTimeoutMs = 2000;

        /// <summary>settings.json <c>embedded.physics.stepGateMode</c> (build 33): the gate serializes every World's step (default).</summary>
        public const string StepGateAlways = "always";

        /// <summary>The gate serializes the steps only once two multithreaded Havok worlds were built (they share one job queue).</summary>
        public const string StepGateAuto = "auto";

        /// <summary>No gate: every World steps when the game says so (as <c>embedded.physics.stepGate</c> false).</summary>
        public const string StepGateOff = "off";

        /// <summary>The settings key of the mode.</summary>
        public const string StepGateModeKey = "embedded.physics.stepGateMode";

        private const int GateOff = 0, GateAuto = 1, GateAlways = 2;
        private const int StepOnGameThread = 0, StepOnOtherThread = 1, StepThreadUnknown = 2;

        /// <summary>
        /// Build 39: the physics keys away from their defaults ("serverMultithreaded true (default false)"), set by the host at the
        /// start; null: all are the defaults. The status line's physics part names them.
        /// </summary>
        public static string PhysicsNotDefaults
        {
            get { return physicsNotDefaults; }
            set { physicsNotDefaults = value; }
        }

        private static volatile string physicsNotDefaults;

        /// <summary>
        /// Build 39 (the device report's item 7): game-thread gate waits of 1 ms or more so far (Stopwatch), for the watchdog's split of
        /// its frame samples (<c>GameThreadWatchdog.GateWaitMark</c>). Lock-free read.
        /// </summary>
        public static long GameThreadLongWaits { get { return Interlocked.Read(ref gameThreadLongWaits); } }

        /// <summary>At most this many per-match "physics:" lines per process.</summary>
        internal const int PhysicsMatchLineLimit = 200;

        /// <summary>
        /// Build 33: the managed thread id of the game thread, 0 when not known (the host: the watchdog's heartbeat), to split the
        /// step and gate counters by thread. Must not block; null: every step is counted as "thread not known".
        /// </summary>
        public static Func<int> GameThreadId { get; set; }

        /// <summary>
        /// Build 34: the current match period (the host: <see cref="MatchClock.Period"/>: 0 before the first match, 2k-1 during
        /// match k, from its GS World's creation until the player left it, 2k after it). When it goes up, the step counters of the
        /// period that ended go to one "physics: (match N, ...)" line and start again. Read on every step's exit: must be a
        /// lock-free read. Null: no per-match lines. (Build 33 counted the GS lobbyconfigs requests, two per automatch.)
        /// </summary>
        public static Func<int> MatchPeriod { get; set; }

        /// <summary>One thread kind's physics step counters (under <see cref="physicsGate"/>).</summary>
        private sealed class StepCounters
        {
            public long Steps, HoldTicks, HoldMaxTicks, Hold4;
            public long Waits, WaitTicks, WaitMaxTicks;
            public long Overlaps;

            public void Clear()
            {
                Steps = HoldTicks = HoldMaxTicks = Hold4 = Waits = WaitTicks = WaitMaxTicks = Overlaps = 0;
            }

            public StepCounters Copy()
            {
                return (StepCounters)MemberwiseClone();
            }
        }

        /// <summary>Copies of the counters (taken under <see cref="physicsGate"/>, formatted after it is released).</summary>
        private static StepCounters[] CopySteps(StepCounters[] counters)
        {
            var copy = new StepCounters[counters.Length];
            for (int i = 0; i < counters.Length; i++) copy[i] = counters[i].Copy();
            return copy;
        }

        /// <summary>
        /// The mode a settings.json value names: "always", "auto" or "off" (any case, trimmed), else null.
        /// </summary>
        public static string ParseStepGateMode(string value)
        {
            if (value == null) return null;
            string v = value.Trim().ToLowerInvariant();
            return v == StepGateAlways || v == StepGateAuto || v == StepGateOff ? v : null;
        }

        /// <summary>Set by the embedded host once settings.json is read (before the game creates any World).</summary>
        public static void Configure(bool nativeOnlineSdk, Log hostLog, BootTrace bootTrace)
        {
            allowNativeOnline = nativeOnlineSdk;
            log = hostLog;
            boot = bootTrace;
        }

        /// <summary>
        /// settings.json <c>embedded.physics</c> (device test 2): <paramref name="serverMultithreaded"/> lets TS/GS Worlds keep the
        /// game's multithreaded Havok (default false, as on Gameloft's dedicated servers), <paramref name="clientMultithreaded"/>
        /// (default true) the client World, <paramref name="stepGate"/> (default true) serializes every World's physics step.
        /// </summary>
        public static void ConfigurePhysics(bool serverMultithreaded, bool clientMultithreaded, bool stepGate, int stepGateTimeoutMs)
        {
            ConfigurePhysics(serverMultithreaded, clientMultithreaded, stepGate, StepGateAlways, stepGateTimeoutMs);
        }

        /// <summary>
        /// Build 33: as above, with <c>embedded.physics.stepGateMode</c>: <see cref="StepGateAlways"/> (the default: every step
        /// through the gate, as builds 2-32), <see cref="StepGateAuto"/> (only once two multithreaded Havok worlds were built) or
        /// <see cref="StepGateOff"/>. <paramref name="stepGate"/> false means off whatever the mode; an unknown mode is "always".
        /// </summary>
        public static void ConfigurePhysics(bool serverMultithreaded, bool clientMultithreaded, bool stepGate, string stepGateMode, int stepGateTimeoutMs)
        {
            serverPhysicsMultithreaded = serverMultithreaded;
            clientPhysicsMultithreaded = clientMultithreaded;
            string mode = ParseStepGateMode(stepGateMode) ?? StepGateAlways;
            physicsGateMode = !stepGate || mode == StepGateOff ? GateOff : mode == StepGateAuto ? GateAuto : GateAlways;
            physicsStepGate = physicsGateMode != GateOff;
            physicsStepGateTimeoutMs = stepGateTimeoutMs < 1 ? 1 : stepGateTimeoutMs;
        }

        /// <summary>The step gate's mode in effect: "always", "auto" or "off".</summary>
        public static string StepGateMode
        {
            get
            {
                int mode = physicsGateMode;
                return mode == GateOff ? StepGateOff : mode == GateAuto ? StepGateAuto : StepGateAlways;
            }
        }

        /// <summary>Times the game asked to start the native online SDK (tests, status line).</summary>
        public static int NativeOnlineCalls { get { return nativeOnlineCalls; } }

        /// <summary>Headless-World component exceptions reported so far.</summary>
        public static int HeadlessReports { get { return headlessReports; } }

        /// <summary>Physics steps that went through the gate, contended entries, and entries that timed out (status line, tests).</summary>
        public static int PhysicsSteps { get { return physicsSteps; } }

        public static int PhysicsContended { get { return physicsContended; } }

        public static int PhysicsTimeouts { get { return physicsTimeouts; } }

        /// <summary>
        /// Called by <c>OnlinePlatformComponent.Init_private</c> (the managed side of the native "GaiaInit"), once per World
        /// that knows its datacenter. True lets the native online SDK start (settings.json <c>embedded.nativeOnlineSdk</c>).
        /// </summary>
        public static bool AllowNativeOnlineInit(string datacenter)
        {
            try
            {
                bool allow = allowNativeOnline;
                int n = Interlocked.Increment(ref nativeOnlineCalls);
                if (n <= 5)
                {
                    Mark("native online SDK init requested (OnlinePlatformComponent.Init_private, datacenter '" + datacenter + "', call " +
                         n.ToString(CultureInfo.InvariantCulture) + "): " +
                         (allow ? "started, settings embedded.nativeOnlineSdk is true" : "skipped, settings embedded.nativeOnlineSdk is false"));
                }
                return allow;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Called by the headless-World safety net (<c>McvsHeadlessSafeAction</c> in Gameloft.Engine) when a component event
        /// of a TS/GS World threw; the rest of that event was skipped. Each line names a component that needs a precise fix.
        /// </summary>
        public static void HeadlessComponentException(string component, string eventName, Exception exception)
        {
            try
            {
                int n = Interlocked.Increment(ref headlessReports);
                if (n > 100) return;
                string text = "headless world: " + component + "." + eventName + " threw, the rest of it is skipped (report " +
                              n.ToString(CultureInfo.InvariantCulture) + ")";
                BootTrace b = boot;
                if (b != null) b.Warn(text);
                Log l = log;
                if (l != null) l.Warn(text, exception);
                else SelfLog.Write(SelfLog.Warn, "[headless] " + text + ": " + exception);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Called by the shop's safety net (patch 'store', <c>Game.McvsStoreSafety.Report</c>) when the availability check of one
        /// unified-store item threw; that item is left out of the shop. One line per item id (the shop rebuilds its lists on every
        /// visit), on stdout (logcat mono-stdout) and in bootstrap.log.
        /// </summary>
        public static void StoreItemException(object item, Exception exception)
        {
            try
            {
                string id = ItemId(item);
                lock (storeReported)
                {
                    if (storeReported.Count >= 100 || !storeReported.Add(id)) return;
                }
                Interlocked.Increment(ref storeReports);
                string text = "store item " + id + " threw " + (exception == null ? "?" : exception.ToString());
                try
                {
                    Console.WriteLine("[McvsOffline] " + text);
                }
                catch (Exception)
                {
                }
                Log l = log;
                if (l != null) l.Warn("store item " + id + " is left out of the shop: its availability check threw", exception);
                else SelfLog.Write(SelfLog.Warn, "[store] " + text);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Items the store safety net reported (distinct ids).</summary>
        public static int StoreReports { get { return storeReports; } }

        /// <summary>
        /// Called by the inbox patch (<c>Game.McvsInbox.Report</c>) when <c>RewardItem.GetObject</c> threw for one reward of an inbox
        /// message, or while the claim popup's list was built; that reward is left out of what the inbox shows (a claim still
        /// claims it). One line per reward id (the inbox rebuilds its list every 10 s while open), on stdout (logcat mono-stdout)
        /// and in bootstrap.log.
        /// </summary>
        public static void InboxRewardException(object reward, Exception exception)
        {
            try
            {
                string id = ItemId(reward);
                lock (inboxReported)
                {
                    if (inboxReported.Count >= 100 || !inboxReported.Add(id)) return;
                }
                Interlocked.Increment(ref inboxReports);
                string text = "inbox reward " + id + " threw " + (exception == null ? "?" : exception.ToString());
                try
                {
                    Console.WriteLine("[McvsOffline] " + text);
                }
                catch (Exception)
                {
                }
                Log l = log;
                if (l != null) l.Warn("inbox reward " + id + " is left out of the inbox list: building its entry threw", exception);
                else SelfLog.Write(SelfLog.Warn, "[inbox] " + text);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Inbox rewards the inbox patch reported (distinct ids).</summary>
        public static int InboxReports { get { return inboxReports; } }

        private static string ItemId(object item)
        {
            if (item == null) return "(null)";
            try
            {
                PropertyInfo p = item.GetType().GetProperty("Id", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object v = p == null ? null : p.GetValue(item, null);
                if (v != null) return Convert.ToString(v, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
            }
            return item.GetType().FullName;
        }

        /// <summary>
        /// Called by the <c>PhysicsComponent</c> constructor (patch 'physics', <c>McvsPhysics.UseMultithreading</c>) for every
        /// World's Havok world, with the game's own choice (<c>PhysicsComponent.PhysicsMultithreaded</c>, from
        /// GameOptions_android.json: true) and whether the World is a headless TS/GS. Returns what the native constructor gets.
        /// <para>
        /// Multithreaded Havok worlds all share ONE process-wide hkCpuThreadPool and hkJobQueue, which support one stepping thread
        /// at a time. Gameloft ran each server World alone in its own Linux process without GameOptions (single-threaded Havok);
        /// in-process, the client World stepped on a loading-pool thread while the TS World stepped on the game thread, through
        /// the same pool, and the game thread never came back (device test 2). Server Worlds therefore get single-threaded Havok.
        /// </para>
        /// </summary>
        public static bool PhysicsMultithreading(bool headless, bool requested)
        {
            bool use = requested;
            try
            {
                // Build 34: the match clock subscribes the game's WorldAdded/WorldRemoved at the first World (game thread).
                MatchClock.Attach();
                use = requested && (headless ? serverPhysicsMultithreaded : clientPhysicsMultithreaded);
                if (headless && requested && !use) Interlocked.Increment(ref serverWorldsSingleThreaded);
                if (headless) NoteServerWorld();
                int mt = 0;
                if (use)
                {
                    // Build 33: the 'auto' gate starts once two multithreaded Havok worlds exist (they step through one job queue).
                    // Never counted down: the hook does not see a World go away.
                    lock (physicsGate) mt = ++physicsMtWorlds;
                }
                int n = Interlocked.Increment(ref physicsWorlds);
                if (n <= PhysicsWorldLineLimit)
                {
                    string text = "physics: " + (headless ? "server (headless) World" : "client World") + " #" + n.ToString(CultureInfo.InvariantCulture) +
                                  ": Havok " + (use ? "multithreaded" : "single-threaded") + " (GameOptions multithreadedPhysics " + Bool(requested) +
                                  (headless ? ", settings embedded.physics.serverMultithreaded " + Bool(serverPhysicsMultithreaded)
                                            : ", settings embedded.physics.clientMultithreaded " + Bool(clientPhysicsMultithreaded)) +
                                  "; step gate " + DescribeGateMode() + ")";
                    if (n == 1) text += "; " + DescribeEngineThreading();
                    Mark(text);
                }
                if (mt == 2 && physicsGateMode == GateAuto)
                {
                    Mark("physics: step gate auto: a second multithreaded Havok world was built (World #" + n.ToString(CultureInfo.InvariantCulture) +
                         "): from now on every World's physics step goes through the gate (a step already running without it is waited for)");
                }
            }
            catch (Exception)
            {
            }
            return use;
        }

        /// <summary>
        /// Called by <c>PhysicsComponent.UpdateSimulationSteps</c> (patch 'physics') before a World's 1-4 Havok steps, on the
        /// thread that steps (the game thread, or a loading-pool thread for the client's deferred physics; the game thread runs
        /// the client's step itself when it has not started by the next frame: <c>WaitDeferred</c>, WaitAndWork ExecuteTask).
        /// True: the caller must call <see cref="ExitPhysicsStep"/> when its steps are done (the patched IL does, in a finally);
        /// since build 33 every step that is not a re-entry gets true, so the exit can count the steps in flight and time them,
        /// whether it holds the gate or not. The gate itself is taken unless the mode is off (<c>embedded.physics.stepGateMode</c>),
        /// or 'auto' while fewer than two multithreaded Havok worlds were built, or another World's step held it for longer than
        /// the timeout (logged); then the caller steps without it, as the original game did. False: a re-entry on this thread
        /// (not expected) or a failure: no exit.
        /// </summary>
        public static bool EnterPhysicsStep()
        {
            try
            {
                if (stepStarted != 0) return false;   // re-entry on this thread (not expected): the outer step's exit covers it
                int me = Thread.CurrentThread.ManagedThreadId;
                int kind = StepThreadKind(me);
                int mode = physicsGateMode;
                long waitedTicks = -1;
                bool timedOut = false;
                // The game's trimmed mscorlib has no timed Monitor.TryEnter: the gate is an owner field under a short lock, and a
                // waiter sleeps in Monitor.Wait(lock, remaining), which releases the lock.
                lock (physicsGate)
                {
                    if (physicsGateOwner == me) return false;   // re-entry (not expected): the outer call releases it
                    bool gated = mode == GateAlways || (mode == GateAuto && physicsMtWorlds >= 2);
                    if (gated)
                    {
                        Interlocked.Increment(ref physicsSteps);
                        if (GateBusy(mode))
                        {
                            int started = Environment.TickCount;
                            long startedTicks = Stopwatch.GetTimestamp();
                            int timeout = physicsStepGateTimeoutMs;
                            while (GateBusy(mode))
                            {
                                int left = timeout - (Environment.TickCount - started);
                                if (left <= 0) break;
                                Monitor.Wait(physicsGate, left);
                            }
                            timedOut = GateBusy(mode);
                            // Build 39: TickCount only bounds the timeout loop above; every number below is Stopwatch ticks.
                            long waitTicks = Stopwatch.GetTimestamp() - startedTicks;
                            waitedTicks = waitTicks;
                            CountWait(physicsTotal[kind], waitTicks);
                            CountWait(physicsMatchStats[kind], waitTicks);
                            CountGateWaitLocked(kind, waitTicks);
                        }
                        if (!timedOut) physicsGateOwner = me;
                    }
                    if (physicsInFlight > 0)
                    {
                        // Another World's step is running now (no gate, 'auto' before it gates, or a timed-out wait).
                        physicsTotal[kind].Overlaps++;
                        physicsMatchStats[kind].Overlaps++;
                    }
                    physicsInFlight++;
                    if (physicsGateOwner != me) physicsUngatedInFlight++;
                    stepThread = kind;
                    long now = Stopwatch.GetTimestamp();
                    stepStarted = now == 0 ? 1 : now;
                }
                // From here on the step is in flight: true whatever the counting and logging below do, so that its exit runs.
                try
                {
                    if (waitedTicks >= 0) Interlocked.Increment(ref physicsContended);
                    if (timedOut)
                    {
                        int n = Interlocked.Increment(ref physicsTimeouts);
                        if (n <= 5)
                        {
                            Warn("physics step gate: another World's physics step held it for " + TicksMs(waitedTicks, "0") +
                                 " ms; stepping without the gate (timeout " + n.ToString(CultureInfo.InvariantCulture) + ", thread " +
                                 me.ToString(CultureInfo.InvariantCulture) + ", step gate " + StepGateMode + ")");
                        }
                    }
                }
                catch (Exception)
                {
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Ends the step <see cref="EnterPhysicsStep"/> began on this thread (only when it returned true): releases the gate if
        /// this thread holds it, counts the step's time, and writes the "physics: (match N, ...)" line when its period ended (a
        /// match began or ended: <see cref="MatchPeriod"/>): "physics: match N (...): steps ...".
        /// </summary>
        public static void ExitPhysicsStep()
        {
            try
            {
                long now = Stopwatch.GetTimestamp();
                long started = stepStarted;
                int kind = stepThread;
                stepStarted = 0;
                int me = Thread.CurrentThread.ManagedThreadId;
                int match = PhysicsMatch();
                int endedMatch = -1;
                StepCounters[] ended = null;
                lock (physicsGate)
                {
                    try
                    {
                        // A new match first: this step counts in it. Only copies here; the line is built after the lock.
                        if (match >= 0) ended = NextPhysicsMatchLocked(match, out endedMatch);
                        if (started != 0)
                        {
                            CountStep(physicsTotal[kind], now - started);
                            CountStep(physicsMatchStats[kind], now - started);
                        }
                    }
                    finally
                    {
                        // Build 33 review: the gate and the in-flight counts are released whatever the counting above did.
                        if (started != 0 && physicsInFlight > 0) physicsInFlight--;
                        if (physicsGateOwner == me)
                        {
                            physicsGateOwner = 0;
                            Monitor.PulseAll(physicsGate);
                        }
                        else if (started != 0 && physicsUngatedInFlight > 0 && --physicsUngatedInFlight == 0)
                        {
                            Monitor.PulseAll(physicsGate);   // 'auto': a gated step may be waiting for the ungated ones to end
                        }
                    }
                }
                if (ended != null) PhysicsInfo(EndedMatchLine(endedMatch, ended));
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 34: the match period changed (the host: <c>MatchClock.PeriodChanged</c>, on the game thread, outside any step):
        /// the ended period's "physics:" line now, right after the match clock's "match N ended" line, instead of at the next step
        /// (the steps still write it when this was not called; never twice). The bots' lines keep their own match (the ramp calls
        /// of a GS World: its bots can go on for the 10 s before an empty GS World is removed). Never throws.
        /// </summary>
        public static void MatchPeriodChanged(int before, int now)
        {
            try
            {
                int endedMatch;
                StepCounters[] ended;
                lock (physicsGate) ended = NextPhysicsMatchLocked(now, out endedMatch);
                if (ended != null) PhysicsInfo(EndedMatchLine(endedMatch, ended));
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Held by another World's step, or ('auto') a step that began without the gate is still running.</summary>
        private static bool GateBusy(int mode)
        {
            return physicsGateOwner != 0 || (mode == GateAuto && physicsUngatedInFlight > 0);
        }

        private static int StepThreadKind(int managedThreadId)
        {
            int game = 0;
            try
            {
                Func<int> id = GameThreadId;
                if (id != null) game = id();
            }
            catch (Exception)
            {
            }
            return game == 0 ? StepThreadUnknown : game == managedThreadId ? StepOnGameThread : StepOnOtherThread;
        }

        /// <summary>The current match period, or -1 when not known (no <see cref="MatchPeriod"/>, or it failed).</summary>
        private static int PhysicsMatch()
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

        /// <summary>
        /// Build 39, under <see cref="physicsGate"/>: one gate wait in the summary (Stopwatch ticks): total, max, the 1/4/16 ms counts, the
        /// thread kind's total and the histogram; a game-thread wait of 1 ms or more also moves <see cref="GameThreadLongWaits"/>.
        /// </summary>
        private static void CountGateWaitLocked(int kind, long ticks)
        {
            physicsWaitTotalTicks += ticks;
            if (ticks > physicsMaxWaitTicks) physicsMaxWaitTicks = ticks;
            physicsWaitThreadTicks[kind] += ticks;
            double ms = ticks * 1000.0 / Stopwatch.Frequency;
            if (ms >= 1)
            {
                physicsWaits1++;
                if (kind == StepOnGameThread) Interlocked.Increment(ref gameThreadLongWaits);
            }
            if (ms >= 4) physicsWaits4++;
            if (ms >= 16) physicsWaits16++;
            int bucket = 0;
            while (bucket < WaitBucketsMs.Length && ms >= WaitBucketsMs[bucket]) bucket++;
            physicsWaitHistogram[bucket]++;
        }

        /// <summary>Tests: one gate wait of <paramref name="ms"/> on the game thread (true) or another thread, counted as a real wait is.</summary>
        internal static void CountGateWaitForTests(bool gameThread, double ms)
        {
            int kind = gameThread ? StepOnGameThread : StepOnOtherThread;
            long ticks = (long)(ms * Stopwatch.Frequency / 1000.0);
            lock (physicsGate)
            {
                CountWait(physicsTotal[kind], ticks);
                CountWait(physicsMatchStats[kind], ticks);
                CountGateWaitLocked(kind, ticks);
            }
        }

        private static void CountWait(StepCounters c, long ticks)
        {
            c.Waits++;
            c.WaitTicks += ticks;
            if (ticks > c.WaitMaxTicks) c.WaitMaxTicks = ticks;
        }

        private static void CountStep(StepCounters c, long ticks)
        {
            c.Steps++;
            c.HoldTicks += ticks;
            if (ticks > c.HoldMaxTicks) c.HoldMaxTicks = ticks;
            if (ticks * 1000 >= 4 * Stopwatch.Frequency) c.Hold4++;
        }

        /// <summary>
        /// Under <see cref="physicsGate"/>: when the period <paramref name="match"/> is above the counted one, copies of the ended
        /// period's counters for its line (null when it had no step or the line limit was reached; <paramref name="endedMatch"/>
        /// its period) and fresh counters. A lower period is ignored (build 33 review: read before the lock, a thread can bring a
        /// period that another thread's step has already moved past; periods only go up).
        /// </summary>
        private static StepCounters[] NextPhysicsMatchLocked(int match, out int endedMatch)
        {
            endedMatch = physicsMatch;
            if (match <= physicsMatch) return null;
            StepCounters[] ended = null;
            if (physicsMatch >= 0 && HasSteps(physicsMatchStats) && physicsMatchLines < PhysicsMatchLineLimit)
            {
                physicsMatchLines++;
                ended = CopySteps(physicsMatchStats);
            }
            foreach (StepCounters c in physicsMatchStats) c.Clear();
            physicsMatch = match;
            return ended;
        }

        /// <summary>
        /// "physics: match 2 (from the creation of its GS World until the player left it): steps ...; step gate always" (build 34;
        /// also "after match 2 (until the next match's GS World): ..." and "before the first match: ...", as the "frames:" lines).
        /// </summary>
        private static string EndedMatchLine(int period, StepCounters[] counters)
        {
            return "physics: " + MatchClock.Span(period) + ": " + DescribeSteps(counters) + "; step gate " + StepGateMode;
        }

        private static bool HasSteps(StepCounters[] counters)
        {
            foreach (StepCounters c in counters)
            {
                if (c.Steps > 0 || c.Waits > 0) return true;
            }
            return false;
        }

        /// <summary>
        /// "steps on the game thread N (held X ms in all, max Y ms, A of 4 ms or more; W gate waits, T ms in all, max Z ms), on other
        /// threads ...; O overlaps (a step began while another World's step ran: on the game thread a, on other threads b)".
        /// </summary>
        private static string DescribeSteps(StepCounters[] counters)
        {
            var sb = new System.Text.StringBuilder("steps");
            string[] names = { "on the game thread", "on other threads", "on a thread not known yet (no watchdog beat)" };
            bool any = false;
            long overlaps = 0;
            for (int i = 0; i < counters.Length; i++)
            {
                StepCounters c = counters[i];
                overlaps += c.Overlaps;
                if (c.Steps == 0 && c.Waits == 0 && i == StepThreadUnknown) continue;
                sb.Append(any ? ", " : " ").Append(names[i]).Append(' ').Append(c.Steps.ToString(CultureInfo.InvariantCulture))
                  .Append(" (held ").Append(TicksMs(c.HoldTicks, "0")).Append(" ms in all, max ").Append(TicksMs(c.HoldMaxTicks, "0.0"))
                  .Append(" ms, ").Append(c.Hold4.ToString(CultureInfo.InvariantCulture)).Append(" of 4 ms or more; ")
                  .Append(Embedded.LogWords.Count(c.Waits, "gate wait")).Append(", ").Append(TicksMs(c.WaitTicks, "0"))
                  .Append(" ms in all, max ").Append(TicksMs(c.WaitMaxTicks, "0.0")).Append(" ms)");
                any = true;
            }
            sb.Append("; ").Append(overlaps.ToString(CultureInfo.InvariantCulture)).Append(" overlaps (a step began while another World's step ran: ")
              .Append("on the game thread ").Append(counters[StepOnGameThread].Overlaps.ToString(CultureInfo.InvariantCulture))
              .Append(", on other threads ").Append(counters[StepOnOtherThread].Overlaps.ToString(CultureInfo.InvariantCulture));
            if (counters[StepThreadUnknown].Overlaps > 0)
                sb.Append(", thread not known ").Append(counters[StepThreadUnknown].Overlaps.ToString(CultureInfo.InvariantCulture));
            return sb.Append(')').ToString();
        }

        private static string TicksMs(long ticks, string format)
        {
            return Number(ticks * 1000.0 / Stopwatch.Frequency, format);
        }

        /// <summary>"always", "off", or "auto (gating: 2 multithreaded Havok worlds built)" / "auto (not gating: ...)".</summary>
        private static string DescribeGateMode()
        {
            int mode = physicsGateMode;
            if (mode != GateAuto) return StepGateMode;
            int mt = physicsMtWorlds;
            return "auto (" + (mt >= 2 ? "gating" : "not gating") + ": " + mt.ToString(CultureInfo.InvariantCulture) +
                   (mt == 1 ? " multithreaded Havok world" : " multithreaded Havok worlds") + " built)";
        }

        /// <summary>
        /// One status-line part: what the physics hooks decided and did. Since build 30 the waits also carry their total and how
        /// many lasted 4 ms or more and 16 ms or more (a frame at 60 FPS), to tell an in-match stutter of the gate from noise.
        /// Since build 33 (issue #21): the gate's mode, and every step's time and gate waits split by the thread that stepped
        /// (the game thread steps the TS/GS Worlds; the client's deferred step usually runs on a loading-pool thread), with the
        /// overlaps, for the whole process and for the current match period (measured with the gate off too; build 34: "match 2 so
        /// far" from its GS World's creation, "after match 2 so far" once the player left it).
        /// </summary>
        public static string DescribePhysics()
        {
            int worlds = physicsWorlds;
            // Build 39: a leftover A/B says so in every status line (the diagnostics mode's first one included).
            string notDefault = PhysicsNotDefaults;
            string text = "physics: " + (notDefault == null ? "" : "(not the defaults: " + notDefault + "; reset them on the page: Settings › Advanced) ") +
                          (worlds == 0
                ? "no World built yet, step gate " + DescribeGateMode()
                : Embedded.LogWords.Count(worlds, "Havok world") + " built (" +
                  Embedded.LogWords.Count(serverWorldsSingleThreaded, "server World") + " made single-threaded, " +
                  physicsMtWorlds.ToString(CultureInfo.InvariantCulture) + " multithreaded" +
                  // Build 40 (the tester's build-39 report, 6.4: the later Worlds of a start had no line, the GS Worlds of
                  // matches 2 and 3 among them): the lines the limit left out (the TS and GS World lines of the match clock name them).
                  Embedded.LogWords.NotWritten(worlds - PhysicsWorldLineLimit, "'physics: … World #'",
                                               "at most " + PhysicsWorldLineLimit.ToString(CultureInfo.InvariantCulture) + " per start") +
                  "), step gate " + DescribeGateMode() + (physicsGateMode == GateOff ? "" : ": " + DescribeGate()));
            int match = PhysicsMatch();
            StepCounters[] total;
            StepCounters[] current = null;
            int counted;
            lock (physicsGate)
            {
                // Copies only: the text is built after the lock (a step entering or leaving waits for this lock).
                if (worlds == 0 && !HasSteps(physicsTotal)) return text;
                total = CopySteps(physicsTotal);
                counted = physicsMatch;
                if (HasSteps(physicsMatchStats)) current = CopySteps(physicsMatchStats);
            }
            text += "; " + DescribeSteps(total);
            if (match > 0 || counted > 0)
            {
                text += "; " + MatchClock.Name(match >= 0 ? match : counted) + " so far: " +
                        ((match >= 0 && match != counted) || current == null ? "no step yet" : DescribeSteps(current));
            }
            return text;
        }

        /// <summary>
        /// "N entries, M waited (Stopwatch: max X ms, total Y ms, on the game thread G ms, on other threads O ms; A of 1 ms or more, B of 4
        /// ms or more, C of 16 ms or more; by length: under 0.5 ms a, 0.5-1 ms b, ..., 16 ms or more g), T timeouts". Build 39: Stopwatch
        /// ticks (build 30-38 used Environment.TickCount, which moves in 4 ms steps on some phones).
        /// </summary>
        internal static string DescribeGate()
        {
            long total, max, w1, w4, w16;
            long[] byThread = new long[3];
            long[] histogram = new long[physicsWaitHistogram.Length];
            lock (physicsGate)
            {
                total = physicsWaitTotalTicks;
                max = physicsMaxWaitTicks;
                w1 = physicsWaits1;
                w4 = physicsWaits4;
                w16 = physicsWaits16;
                Array.Copy(physicsWaitThreadTicks, byThread, byThread.Length);
                Array.Copy(physicsWaitHistogram, histogram, histogram.Length);
            }
            var sb = new System.Text.StringBuilder();
            sb.Append(physicsSteps.ToString(CultureInfo.InvariantCulture)).Append(" entries, ")
              .Append(physicsContended.ToString(CultureInfo.InvariantCulture)).Append(" waited (Stopwatch: max ").Append(TicksMs(max, "0.0"))
              .Append(" ms, total ").Append(TicksMs(total, "0")).Append(" ms, on the game thread ").Append(TicksMs(byThread[StepOnGameThread], "0"))
              .Append(" ms, on other threads ").Append(TicksMs(byThread[StepOnOtherThread], "0")).Append(" ms");
            if (byThread[StepThreadUnknown] > 0) sb.Append(", thread not known ").Append(TicksMs(byThread[StepThreadUnknown], "0")).Append(" ms");
            sb.Append("; ").Append(w1.ToString(CultureInfo.InvariantCulture)).Append(" of 1 ms or more, ")
              .Append(w4.ToString(CultureInfo.InvariantCulture)).Append(" of 4 ms or more, ")
              .Append(w16.ToString(CultureInfo.InvariantCulture)).Append(" of 16 ms or more; by length:");
            for (int i = 0; i < histogram.Length; i++)
            {
                string name = i == 0 ? "under " + Number(WaitBucketsMs[0], "0.#") + " ms"
                    : i == WaitBucketsMs.Length ? Number(WaitBucketsMs[i - 1], "0.#") + " ms or more"
                    : Number(WaitBucketsMs[i - 1], "0.#") + "-" + Number(WaitBucketsMs[i], "0.#") + " ms";
                sb.Append(i == 0 ? " " : ", ").Append(name).Append(' ').Append(histogram[i].ToString(CultureInfo.InvariantCulture));
            }
            return sb.Append("), ").Append(physicsTimeouts.ToString(CultureInfo.InvariantCulture)).Append(" timeouts").ToString();
        }

        /// <summary>The steps in flight now and those of them without the gate (tests).</summary>
        internal static int PhysicsStepsInFlight { get { lock (physicsGate) return physicsInFlight; } }

        internal static int PhysicsUngatedInFlight { get { lock (physicsGate) return physicsUngatedInFlight; } }

        /// <summary>Clears the build-33 step counters, the multithreaded Havok world count and the match (tests).</summary>
        internal static void ResetPhysicsSteps()
        {
            lock (physicsGate)
            {
                foreach (StepCounters c in physicsTotal) c.Clear();
                foreach (StepCounters c in physicsMatchStats) c.Clear();
                physicsWaitTotalTicks = physicsMaxWaitTicks = physicsWaits1 = physicsWaits4 = physicsWaits16 = 0;
                Array.Clear(physicsWaitThreadTicks, 0, physicsWaitThreadTicks.Length);
                Array.Clear(physicsWaitHistogram, 0, physicsWaitHistogram.Length);
                physicsMtWorlds = 0;
                physicsMatch = -1;
                physicsMatchLines = 0;
            }
        }

        private static void PhysicsInfo(string text)
        {
            Log l = log;
            if (l != null) l.Info(text);
            else SelfLog.Write(SelfLog.Info, "[physics] " + text);
        }

        // ------------------------------------------------------------------ bots (patch 'botmove', build 27)

        /// <summary><c>BT_Action_MoveTo.moveToVector</c> stops a bot whose speed is not above this.</summary>
        public const float BotStartThreshold = 0.05f;

        /// <summary>The first step a resting bot gets when its own is at or under the threshold: a 17 ms frame's 3*dt.</summary>
        public const float BotFirstStep = 0.051f;

        /// <summary>A "bots:" line every 30 s while MoveTo ramp calls arrive.</summary>
        internal const int BotLineIntervalMs = 30000;

        /// <summary>
        /// A ramp call after this long without one starts a new match (the counters restart), as does the first ramp call after
        /// a headless World was created (<see cref="PhysicsMultithreading"/>: each match's GS World), however soon it comes.
        /// </summary>
        internal const int BotMatchGapMs = 60000;

        /// <summary>The p50 is taken over the last this many AI-tick dts of the match (a ring; min and max cover the whole match).</summary>
        internal const int BotDtSamples = 4096;

        private static volatile bool botMoveFromRest = true;
        private static readonly object botGate = new object();
        private static readonly float[] botDt = new float[BotDtSamples];
        private static int botCalls, botFromRest, botBlocked, botHelped, botShortFrames, botMatches, botHeadlessBase;
        private static int botHeadlessEnd;                    // headlessReports at the last ramp call
        private static int serverWorlds, serverWorldReports;  // headless Worlds created; headlessReports when the last one was
        private static int botServerWorlds;                   // serverWorlds at the last ramp call
        private static float botMinDt, botMaxDt;
        private static int botLastCall, botLastLine, botFirstBlockLogged;
        private static int botInputResets;
        private static volatile string botWorldLine;

        /// <summary>Milliseconds for the match and line timers (tests replace it).</summary>
        internal static Func<int> BotClock = () => Environment.TickCount;

        /// <summary>settings.json <c>embedded.bots.moveFromRest</c> (default true): a resting bot always takes its first step.</summary>
        public static void ConfigureBots(bool moveFromRest)
        {
            botMoveFromRest = moveFromRest;
        }

        /// <summary>
        /// Called by <c>BT_Action_MoveTo.adaptSpeed</c> (patch 'botmove', <c>Gameloft.Sequences.McvsBotMove.Ramp</c>) on the game
        /// thread, for a bot whose speed is ramping (an AI tick of a match server's World): <paramref name="ramped"/> is the game's
        /// <c>Sqrt(prevSq) + dt * acceleration</c>, <paramref name="prevSq"/> the bot's input Forward² + Strafe² (0 = at rest),
        /// <paramref name="dt"/> the frame's DeltaTime. Returns the speed the game goes on with: <paramref name="ramped"/> unchanged,
        /// except a step at or under 0.05 (which <c>moveToVector</c> would turn into a stop) is raised to 0.051 while
        /// <c>embedded.bots.moveFromRest</c> is on. 3 * dt is above 0.05 for every frame of at least 1/60 s, so the game's own
        /// value comes back bit for bit there; the PC's 60 FPS limit ends its frames about 0.1 ms early (dt 16.57 ms, 3*dt =
        /// 0.0497), which left every resting bot where it stood. Counts what it sees for the "bots:" lines. Never throws.
        /// </summary>
        public static float BotMoveRamp(float ramped, float prevSq, float dt)
        {
            float result = ramped;
            try
            {
                bool blocked = ramped <= BotStartThreshold;
                bool help = blocked && botMoveFromRest;
                if (help) result = BotFirstStep;
                RecordBotRamp(ramped, prevSq, dt, blocked, help);
            }
            catch (Exception)
            {
            }
            return result;
        }

        private static void RecordBotRamp(float ramped, float prevSq, float dt, bool blocked, bool help)
        {
            int now = BotClock();
            string[] finished = null;
            bool newMatch = false, line = false;
            lock (botGate)
            {
                bool newWorld = serverWorlds != botServerWorlds;
                if (botCalls > 0 && (newWorld || now - botLastCall >= BotMatchGapMs))
                {
                    finished = BotLines(botHeadlessEnd);
                    ClearBotStats();
                }
                if (botCalls == 0)
                {
                    newMatch = true;
                    // The match's exceptions start where its server World was created (its load included), else where the
                    // last match's ramp calls ended, else (no World and no match seen: no 'physics' patch) here.
                    botHeadlessBase = newWorld ? serverWorldReports : botMatches > 0 ? botHeadlessEnd : headlessReports;
                    botMatches++;
                    botLastLine = now;
                    botMinDt = dt;
                    botMaxDt = dt;
                }
                botServerWorlds = serverWorlds;
                botHeadlessEnd = headlessReports;
                botLastCall = now;
                botCalls++;
                if (prevSq == 0f) botFromRest++;
                if (blocked) botBlocked++;
                if (help) botHelped++;
                if (dt < 1f / 60f) botShortFrames++;
                if (dt < botMinDt) botMinDt = dt;
                if (dt > botMaxDt) botMaxDt = dt;
                botDt[(botCalls - 1) % BotDtSamples] = dt;
                if (now - botLastLine >= BotLineIntervalMs)
                {
                    botLastLine = now;
                    line = true;
                }
            }
            if (finished != null)
            {
                foreach (string text in finished) BotInfo(text.Replace("bots: ", "bots: (match ended) "));
            }
            if (newMatch)
            {
                botWorldLine = DescribeBotWorlds();
                BotInfo("bots: match " + botMatches.ToString(CultureInfo.InvariantCulture) + ": the first MoveTo ramp call (settings embedded.bots.moveFromRest " +
                        Bool(botMoveFromRest) + "); " + botWorldLine.Substring("bots: ".Length));
            }
            if (blocked && Interlocked.Exchange(ref botFirstBlockLogged, 1) == 0)
            {
                Mark("bots: a bot's step from speed " + Number(prevSq <= 0f ? 0f : Math.Sqrt(prevSq), "0.000") + " was " + Number(ramped, "0.0000") +
                     " (frame " + Ms(dt) + " ms, under 1/60 s), not above the game's 0.05 start threshold: " +
                     (help ? "raised to " + Number(BotFirstStep, "0.000") + " (settings embedded.bots.moveFromRest true)"
                           : "left as it is, the bot stays where it is (settings embedded.bots.moveFromRest false)"));
            }
            if (line)
            {
                botWorldLine = DescribeBotWorlds();
                foreach (string text in BotLinesLocked()) BotInfo(text);
            }
        }

        /// <summary>Seconds as milliseconds with three decimals ("16.566"): 1/60 s is 16.667.</summary>
        private static string Ms(float seconds)
        {
            return Number(seconds * 1000.0, "0.000");
        }

        private static string Number(double value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private static void ClearBotStats()
        {
            botCalls = botFromRest = botBlocked = botHelped = botShortFrames = 0;
            for (int i = 0; i < botDt.Length; i++) botDt[i] = 0f;
        }

        private static string[] BotLinesLocked()
        {
            lock (botGate) return BotLines(headlessReports);
        }

        /// <summary>
        /// <see cref="PhysicsMultithreading"/>: a headless World was created (the TS World at boot, a GS World for each match).
        /// The next ramp call starts a new match, whose headless-World exceptions are counted from here.
        /// </summary>
        private static void NoteServerWorld()
        {
            lock (botGate)
            {
                serverWorldReports = headlessReports;
                serverWorlds++;
            }
        }

        /// <summary>
        /// The three "bots:" lines of the current match (under <see cref="botGate"/>), its headless-World exceptions counted up to
        /// <paramref name="headlessNow"/> (the live count, or the one at the match's last ramp call for the "(match ended)" lines).
        /// </summary>
        private static string[] BotLines(int headlessNow)
        {
            var ramp = new System.Text.StringBuilder("bots: MoveTo ramp ");
            ramp.Append(botCalls.ToString(CultureInfo.InvariantCulture)).Append(" calls, ").Append(botFromRest.ToString(CultureInfo.InvariantCulture))
                .Append(" from rest; ").Append(botBlocked.ToString(CultureInfo.InvariantCulture)).Append(" under the 0.05 start threshold (moveFromRest ")
                .Append(botMoveFromRest ? "on: " + botHelped.ToString(CultureInfo.InvariantCulture) + " helped" : "off: none raised").Append(')');
            if (botCalls > 0)
            {
                ramp.Append("; AI-tick dt ms min ").Append(Ms(botMinDt)).Append(" p50 ").Append(Ms(BotMedian()))
                    .Append(" max ").Append(Ms(botMaxDt)).Append(", ")
                    .Append(((botShortFrames * 100L + botCalls / 2) / botCalls).ToString(CultureInfo.InvariantCulture)).Append("% under 1/60 s");
            }
            string world = botWorldLine ?? "bots: the match servers' Worlds were not read yet";
            string resets = "bots: input device resets " + botInputResets.ToString(CultureInfo.InvariantCulture) + " (process total); headless-World exceptions this match " +
                            (headlessNow - botHeadlessBase).ToString(CultureInfo.InvariantCulture) + " (its load included)";
            return new[] { world, ramp.ToString(), resets };
        }

        /// <summary>The median of the last <see cref="BotDtSamples"/> AI-tick dts, in seconds (the lower middle value).</summary>
        private static float BotMedian()
        {
            int n = botCalls < BotDtSamples ? botCalls : BotDtSamples;
            if (n == 0) return 0f;
            var values = new float[n];
            Array.Copy(botDt, values, n);
            return Select(values, (n - 1) / 2);
        }

        /// <summary>The <paramref name="k"/>-th smallest value (quickselect; the game's trimmed mscorlib has no Array.Sort(Array)).</summary>
        internal static float Select(float[] values, int k)
        {
            int left = 0, right = values.Length - 1;
            while (left < right)
            {
                float pivot = values[(left + right) / 2];
                int i = left, j = right;
                while (i <= j)
                {
                    while (values[i] < pivot) i++;
                    while (values[j] > pivot) j--;
                    if (i > j) break;
                    float t = values[i];
                    values[i] = values[j];
                    values[j] = t;
                    i++;
                    j--;
                }
                if (k <= j) right = j;
                else if (k >= i) left = i;
                else break;
            }
            return values[k];
        }

        /// <summary>
        /// Build 35: why the status line has no bot ramp lines, by the 'botmove' witness (<see cref="McvsOffline.Embedded.GamePatchProbe.WitnessOf"/>):
        /// "no MoveTo ramp calls: no 'botmove' patch in this install (it is optional in the APK; on PC it is a default the install
        /// can leave out)", "no MoveTo ramp call yet
        /// (the 'botmove' patch is in; no bot has started from rest yet)", or, before the witnesses are read, "no MoveTo ramp call yet
        /// (no bot match yet, or no 'botmove' patch: its witness is not read yet)".
        /// </summary>
        internal static string NoRampCallReason(bool? botMovePatch)
        {
            if (botMovePatch == false) return "no MoveTo ramp calls: no 'botmove' patch in this install (optional in the APK, a default on PC)";
            if (botMovePatch == true) return "no MoveTo ramp call yet (the 'botmove' patch is in; no bot has started from rest yet)";
            return "no MoveTo ramp call yet (no bot match yet, or no 'botmove' patch: its witness is not read yet)";
        }

        /// <summary>
        /// One status-line part: the current (or last) match's "bots:" lines, or "bots: " and <see cref="NoRampCallReason"/> before
        /// the first one.
        /// </summary>
        public static string DescribeBots()
        {
            try
            {
                lock (botGate)
                {
                    if (botMatches == 0)
                    {
                        // Build 35: say which case applies (the build-34 log said "no bot match, or no 'botmove' patch" during a
                        // 7-bot match: the patch is optional and was not in that APK).
                        return "bots: " + NoRampCallReason(McvsOffline.Embedded.GamePatchProbe.WitnessOf("botmove")) + "; settings embedded.bots.moveFromRest " +
                               Bool(botMoveFromRest) + ", input device resets " + botInputResets.ToString(CultureInfo.InvariantCulture);
                    }
                    return "bots: match " + botMatches.ToString(CultureInfo.InvariantCulture) + "\n" + string.Join("\n", BotLines(headlessReports));
                }
            }
            catch (Exception)
            {
                return "bots: unavailable";
            }
        }

        /// <summary>
        /// PC (PcHooks, <c>InputManager.OnDeviceDisconnect</c>): an input device went away, and <c>CharacterComponent.ResetInputsWin</c>
        /// zeroes the movement input of every character, the match servers' bots included: from 0 a bot needs a first step again.
        /// The first 20 lines, then every 50th. Never throws.
        /// </summary>
        internal static void BotInputDeviceReset(string device)
        {
            try
            {
                int n = Interlocked.Increment(ref botInputResets);
                if (n > 20 && n % 50 != 0) return;
                BotInfo("bots: input device disconnected (" + (device ?? "?") + "): the game zeroes every character's movement input, the match " +
                        "servers' bots included (CharacterComponent.ResetInputsWin; reset " + n.ToString(CultureInfo.InvariantCulture) + ")");
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Input device resets seen so far (tests, status).</summary>
        public static int BotInputResets { get { return botInputResets; } }

        /// <summary>Resets every bot counter (tests).</summary>
        internal static void ResetBots()
        {
            lock (botGate)
            {
                ClearBotStats();
                botMatches = 0;
                botHeadlessBase = botHeadlessEnd = 0;
                serverWorlds = serverWorldReports = botServerWorlds = 0;
                botInputResets = 0;
                botFirstBlockLogged = 0;
                botWorldLine = null;
            }
            botMoveFromRest = true;
            BotClock = () => Environment.TickCount;
        }

        /// <summary>
        /// "bots: server Worlds w2 at 60.1 frames/s (TotalFrames/TotalTime), BT_Root.AiModulo 4 -> 15.0 thinks/s; client FPS cap
        /// 60, Vsync true (in-game)", plus "; pacer limit 144 (settings graphics.pcFpsLimit)" while that setting replaces the in-game
        /// cap, read by reflection from the loaded engine and Game (never a load) on the game thread.
        /// </summary>
        private static string DescribeBotWorlds()
        {
            try
            {
                Type app = Embedded.LoadedTypes.EngineType("Gameloft.Engine.GameApplication");
                PropertyInfo instance = app == null ? null : app.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                object application = instance == null ? null : instance.GetValue(null, null);
                FieldInfo worlds = application == null ? null : app.GetField("Worlds", BindingFlags.Public | BindingFlags.Instance);
                Type root = Embedded.LoadedTypes.Find(Embedded.LoadedTypes.GameAssembly, "Game.BT_Root");
                FieldInfo modulo = root == null ? null : root.GetField("AiModulo", BindingFlags.Public | BindingFlags.Static);
                IDictionary<string, string> prefs = GraphicsHooks.ReadInGamePreferences(
                    Embedded.LoadedTypes.Find(Embedded.LoadedTypes.GameAssembly, "Game.GamePreferencesComponent"));
                return FormatBotWorlds(worlds == null ? null : worlds.GetValue(application) as System.Collections.IEnumerable,
                                       modulo == null ? null : modulo.GetValue(null) as int?, prefs) + GraphicsHooks.FrameRateOverrideNote();
            }
            catch (Exception ex)
            {
                return "bots: the match servers' Worlds could not be read (" + ex.GetType().Name + ")";
            }
        }

        /// <summary>The world line from a <c>GameApplication.Worlds</c> list, <c>BT_Root.AiModulo</c> and the PC preferences (tests).</summary>
        internal static string FormatBotWorlds(System.Collections.IEnumerable worlds, int? aiModulo, IDictionary<string, string> prefs)
        {
            var sb = new System.Text.StringBuilder("bots: ");
            double fps = 0;
            int index = 0, headless = 0;
            if (worlds != null)
            {
                foreach (object w in worlds)
                {
                    index++;
                    if (w == null || !(InstanceValue(w, "Headless") is bool) || !(bool)InstanceValue(w, "Headless")) continue;
                    object frames = InstanceValue(w, "TotalFrames");
                    object time = InstanceValue(w, "TotalTime");
                    object seconds = time == null ? null : InstanceValue(time, "Seconds");
                    double s = seconds == null ? 0 : Convert.ToDouble(seconds, CultureInfo.InvariantCulture);
                    double f = frames == null ? 0 : Convert.ToDouble(frames, CultureInfo.InvariantCulture);
                    sb.Append(headless == 0 ? "server Worlds " : ", ").Append('w').Append(index.ToString(CultureInfo.InvariantCulture));
                    if (s > 0)
                    {
                        fps = f / s;
                        sb.Append(" at ").Append(Number(fps, "0.0"));
                    }
                    else
                    {
                        fps = 0;
                        sb.Append(" at ?");
                    }
                    headless++;
                }
            }
            if (headless == 0) sb.Append("no server World");
            else sb.Append(" frames/s (TotalFrames/TotalTime)");
            if (aiModulo.HasValue)
            {
                sb.Append(", BT_Root.AiModulo ").Append(aiModulo.Value.ToString(CultureInfo.InvariantCulture));
                if (fps > 0 && aiModulo.Value > 0) sb.Append(" -> ").Append(Number(fps / aiModulo.Value, "0.0")).Append(" thinks/s");
            }
            else
            {
                sb.Append(", BT_Root.AiModulo ?");
            }
            string cap, vsync;
            if (prefs != null && prefs.TryGetValue("FPS", out cap))
            {
                sb.Append("; client FPS cap ").Append(cap);
                if (prefs.TryGetValue("Vsync", out vsync)) sb.Append(", Vsync ").Append(vsync);
                sb.Append(" (in-game)");
            }
            return sb.ToString();
        }

        private static object InstanceValue(object target, string name)
        {
            try
            {
                Type t = target.GetType();
                PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(target, null);
                FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                return f == null ? null : f.GetValue(target);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void BotInfo(string text)
        {
            Log l = log;
            if (l != null) l.Info(text);
            else SelfLog.Write(SelfLog.Info, "[bots] " + text);
        }

        /// <summary>The engine's threading choices (GameOptions), read once by reflection for the boot trace.</summary>
        private static string DescribeEngineThreading()
        {
            try
            {
                Type physics = Embedded.LoadedTypes.EngineType("Gameloft.Engine.PhysicsComponent");
                Type app = Embedded.LoadedTypes.EngineType("Gameloft.Engine.GameApplication");
                string deferred = StaticProperty(physics, "DefaultDeferred");
                object instance = app == null ? null : app.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static).GetValue(null, null);
                string renderThread = InstanceProperty(app, instance, "RenderThreadEnabled");
                string renderMode = InstanceProperty(app, instance, "RenderThreadMode");
                return "engine threading: PhysicsComponent.DefaultDeferred " + deferred + " (client physics on a loading-pool thread), " +
                       "GameApplication.RenderThreadEnabled " + renderThread + ", RenderThreadMode " + renderMode;
            }
            catch (Exception ex)
            {
                return "engine threading unavailable: " + ex.GetType().Name;
            }
        }

        private static string StaticProperty(Type type, string name)
        {
            try
            {
                PropertyInfo p = type == null ? null : type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                object v = p == null ? null : p.GetValue(null, null);
                return v == null ? "?" : Convert.ToString(v, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return "?";
            }
        }

        private static string InstanceProperty(Type type, object instance, string name)
        {
            try
            {
                if (instance == null) return "? (no GameApplication yet)";
                PropertyInfo p = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object v = p == null ? null : p.GetValue(instance, null);
                return v == null ? "?" : Convert.ToString(v, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return "?";
            }
        }

        private static string Bool(bool value)
        {
            return value ? "true" : "false";
        }

        private static void Mark(string text)
        {
            BootTrace b = boot;
            if (b != null)
            {
                b.Mark(text);
                return;
            }
            Log l = log;
            if (l != null) l.Info(text);
            else SelfLog.Write(SelfLog.Info, "[boot] " + text);
        }

        private static void Warn(string text)
        {
            BootTrace b = boot;
            if (b != null)
            {
                b.Warn(text);
                return;
            }
            Log l = log;
            if (l != null) l.Warn(text);
            else SelfLog.Write(SelfLog.Warn, "[physics] " + text);
        }
    }
}
