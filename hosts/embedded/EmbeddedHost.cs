// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLL and into the net8 tests.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using McvsOffline.Embedded.Admin;
using McvsOffline.Embedded.Diagnostics;
using McvsOffline.Embedded.Graphics;
#if !MCVS_WINDOWS
using McvsOffline.Embedded.Hd;
#endif
using McvsOffline.Embedded.Notifications;
using McvsOffline.Server;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Http;
using McvsOffline.Server.Core.Routing;
using McvsOffline.Server.Core.Storage;
using McvsOffline.Server.Services.Admin;

namespace McvsOffline.Embedded
{
    /// <summary>Knobs for <see cref="EmbeddedHost.Start"/>; the defaults are what the game uses.</summary>
    public sealed class EmbeddedHostOptions
    {
        public EmbeddedHostOptions()
        {
            StartAttempts = 15;
            RetryDelayMs = 2000;
            SystemLogLevel = LogLevel.Info;
            Watchdog = true;
            StatusIntervalMs = 60000;
            PortWatchIntervalMs = 2000;
        }

        /// <summary>Start the game-thread watchdog (settings diagnostics.watchdog can still turn it off).</summary>
        public bool Watchdog { get; set; }

        /// <summary>How often the status line (log files, boot trace, watchdog) is logged during the first 10 minutes; 0: never.</summary>
        public int StatusIntervalMs { get; set; }

        /// <summary>Overrides settings.port for this run (tests). Never 0: args.txt needs the real port up front.</summary>
        public int? Port { get; set; }

        /// <summary>Overrides the LocalAnubis Finder's default port 51750 for this run (tests).</summary>
        public int? FinderPort { get; set; }

        /// <summary>Overrides the bind address for this run (tests).</summary>
        public string Bind { get; set; }

        /// <summary>
        /// How often the server thread tries to bind the configured port when it could not be reserved before args.txt was
        /// written: with <c>embedded.portFallback</c> false (the port is pinned) or when no port at all could be bound. With the
        /// fallback on (the default) a busy port costs no retries: another port is used at once (docs/design/port-fallback.md).
        /// </summary>
        public int StartAttempts { get; set; }

        public int RetryDelayMs { get; set; }

        /// <summary>
        /// Binds and listens for the port reservation, with the address-reuse warning callback (tests; null: HttpServer.Listen).
        /// </summary>
        public Func<IPAddress, int, Action<string>, Socket> Listen { get; set; }

        /// <summary>
        /// How often the host checks whether the configured port came free while it defers to another copy of the game's server on
        /// the same data folder (then its own server takes the port over; docs/design/port-fallback.md §2).
        /// </summary>
        public int PortWatchIntervalMs { get; set; }

        /// <summary>Asks the program that holds a busy port what it is (tests: longer budgets on slow machines); null = <see cref="PortProbe"/>'s defaults.</summary>
        public Func<int, PortHolder> ProbePort { get; set; }

        public LogLevel SystemLogLevel { get; set; }

        /// <summary>Replaces the service modules (tests).</summary>
        public Action<Router, ServerContext> RegisterServices { get; set; }
    }

    /// <summary>
    /// Starts the offline backend inside the game process. Called once by <see cref="McvsOffline.Bootstrap.Init"/>
    /// from the patched <c>NicePlaySDKDLL.OnInitialize</c>, i.e. on the UI thread in
    /// <c>XamarinMainActivity.OnCreate</c>, before the Java GameInstaller and long before the native engine reads
    /// args.txt at <c>JNIBridge.NativeInit</c> (verify-C7 §5, verify-C1 §1.6). So:
    /// <list type="number">
    /// <item>synchronously (milliseconds): resolve the game root, create McvsOffline/, load settings.json and
    /// write the managed block of args.txt, so it is in place whatever happens next;</item>
    /// <item>still synchronously, before args.txt: reserve the server's port, 127.0.0.1:51780 (all interfaces in LAN mode). When
    /// it is busy, ask the holder (at most about 0.75 s): a working MCVS Encore server is used as it is (the dev loop's adb
    /// reverse), anything else makes this start listen on the next free port (51781..51789, then any), and args.txt, the eve
    /// URLs, the settings page and the 'geo' lookup follow it (docs/design/port-fallback.md). The LocalAnubis Finder's port
    /// (51750) is checked the same way;</item>
    /// <item>on a background thread: build the server (ServiceRegistry) on the reserved socket.</item>
    /// </list>
    /// Nothing here throws: every failure is logged (logcat + McvsOffline/logs/bootstrap.log) and the game boots anyway.
    /// <para>On PC (a platform named "windows", docs/design/pc-port.md §6.2) the same runs from the patched
    /// <c>EngineBridge.Class1.Start</c>, with these differences, chosen at run time from the platform (so the net8 tests see them):
    /// no install.*, hd.* or notifications.* defaults and <c>embedded.physics.keepPhysicsLayer</c> instead; <c>lanMode</c> forced
    /// off; GraphicsHooks on GameOptions_windows.json; a WARN for a <c>*_args.txt</c> that makes the engine ignore args.txt; no
    /// thread dump; and the platform's <see cref="IHostExtensions"/> (PcHooks, the runtime line, the watchdog's thread snapshot,
    /// the lazy patch probe's assembly-load subscription).</para>
    /// </summary>
    public sealed class EmbeddedHost
    {
        private readonly ManualResetEvent serverReady = new ManualResetEvent(false);
        private volatile McvsServer server;
        private volatile Exception serverError;
        private LogSink systemSink;
        private MemoryLogSink earlySink;
        private FileLogSink bootstrapSink;
        private SafeLogFile gameLogFile;
        private IPlatformDiagnostics diagnostics;

        /// <summary>Why <see cref="Watchdog"/> is null after StartDiagnostics (the status line and the page say it), or null.</summary>
        private volatile string watchdogOff;
        private IAdminPlatform adminPlatform;
        private INotificationPlatform notificationPlatform;
        private string platformName = "directory";
        private string argsReader = "nobody";
        private string portInUseHint = "";
        private MemoryLogSink problemSink;
        private volatile AdminHost adminHost;
        private string fallbackLogDir;
        private bool isWindows;
        private IHostExtensions extensions;
        private IDevicePlatform devicePlatform;   // build 34: Android's thermal status and CPU frequencies (null on PC)
        private volatile string argsWarning;
        private DateTime startedUtc;
        private IPAddress reservedAddress;
        private readonly ManualResetEvent portWatchStop = new ManualResetEvent(false);
        private volatile bool portWatching;
        private int finderPreferred = PortHooks.DefaultFinderPort;
        private bool finderMoved;

        private EmbeddedHost(Logger logger, Log log)
        {
            Logger = logger;
            Log = log;
        }

        /// <summary>The host started by <see cref="McvsOffline.Bootstrap.Init"/> (null before, or if it failed early).</summary>
        public static EmbeddedHost Current { get; private set; }

        /// <summary>Bootstrap logger (system log + bootstrap.log); the server has its own logger and server.log.</summary>
        public Logger Logger { get; private set; }

        public Log Log { get; private set; }

        public EmbeddedPaths Paths { get; private set; }

        public Settings Settings { get; private set; }

        /// <summary>Result of the args.txt merge, or null if it was skipped or failed.</summary>
        public ArgsMergeResult Args { get; private set; }

        public string DeviceId { get; private set; }

        /// <summary>The port the game uses for the offline server this start (the bound one; the configured one when deferring).</summary>
        public int Port { get; private set; }

        /// <summary>settings.port (or EmbeddedHostOptions.Port): the port the host prefers.</summary>
        public int ConfiguredPort { get; private set; }

        /// <summary>How the server port was chosen this start, or null when Prepare did not get that far.</summary>
        public PortReservation PortReservation { get; private set; }

        /// <summary>The LocalAnubis Finder port the game uses this start (51750 unless it was busy or the player set another).</summary>
        public int FinderPort { get; private set; }

        /// <summary>
        /// The Finder port the patched client contacts ('finderport' hook): <see cref="FinderPort"/>, except on a LAN guest
        /// (-RemoteIp) whose own Finder was moved: the client then still looks for the host's Finder on the unmoved port.
        /// </summary>
        public int ClientFinderPort { get; private set; }

        /// <summary>True while the host defers to another copy's server on its data folder and waits to take the port over.</summary>
        public bool WatchingPort { get { return portWatching; } }

        /// <summary>The boot trace ("[boot]" milestones), shared with the server (it adds the request milestones).</summary>
        public BootTrace Boot { get; private set; }

        /// <summary>The game-thread watchdog, or null when it is off.</summary>
        public GameThreadWatchdog Watchdog { get; private set; }

        /// <summary>Build 33: which start of the diagnostics mode this is (1 to 3), or 0 when it is off (<see cref="Settings.BeginDiagnosticsModeStart"/>).</summary>
        public int DiagnosticsModeStart { get; private set; }

        /// <summary>Build 33: how many hitches of this start get a thread dump (diagnostics.hitchDumps, or 3 in the diagnostics mode).</summary>
        public int HitchDumpsThisStart { get; private set; }

        /// <summary>The log retention of this start (settings logging.keepStarts, logs/starts.txt), or null before the settings are read.</summary>
        internal LogRetention Retention { get; private set; }

        /// <summary>Waits until the log retention thread has finished (tests); true when there is none.</summary>
        public bool WaitLogRetention(int timeoutMs)
        {
            LogRetention retention = Retention;
            return retention == null || retention.Wait(timeoutMs);
        }

        /// <summary>The copy of the game's own log entries (logs/game.log), or null.</summary>
        public SafeLogFile GameLogFile { get { return gameLogFile; } }

        /// <summary>logs/bootstrap.log, or null.</summary>
        public SafeLogFile BootstrapLogFile { get { return bootstrapSink == null ? null : bootstrapSink.File; } }

        /// <summary>The log files a phone-readable copy should include (existing or not).</summary>
        public string[] LogFiles
        {
            get
            {
                if (Paths == null) return new string[0];
                return new[] { Paths.BootstrapLog, Path.Combine(Paths.LogsDir, "server.log"), Path.Combine(Paths.LogsDir, "game.log") };
            }
        }

        /// <summary>Waits until every log line written so far is in its file (tests, orderly shutdown).</summary>
        public bool FlushLogs(int timeoutMs)
        {
            bool ok = Logger.Flush(timeoutMs);
            McvsServer s = server;
            if (s != null) ok &= s.Context.Logger.Flush(timeoutMs);
            if (gameLogFile != null) ok &= gameLogFile.Flush(timeoutMs);
            return ok;
        }

        /// <summary>Crash path: writes the queued lines on the calling thread (bounded); never throws.</summary>
        public void FlushLogsNow(int budgetMs)
        {
            try
            {
                Logger.FlushNow(budgetMs);
                McvsServer s = server;
                if (s != null) s.Context.Logger.FlushNow(budgetMs);
                if (gameLogFile != null) gameLogFile.FlushNow(budgetMs);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Context for crash reports and the status line: boot trace, watchdog, log files.</summary>
        public string DescribeState()
        {
            return DescribeState(false);
        }

        /// <summary>
        /// Build 38: <paramref name="statusLine"/> for the status lines (periodic and at a pause): the watchdog's part then carries the
        /// device's readings since the previous status line (and starts a new window); crash reports and the page do not take it.
        /// </summary>
        public string DescribeState(bool statusLine)
        {
            var sb = new System.Text.StringBuilder();
            try
            {
                if (Boot != null) sb.Append("boot: ").Append(Boot.Describe()).Append('\n');
                if (Watchdog != null) sb.Append("watchdog: ").Append(Watchdog.Describe(statusLine)).Append('\n');
                else sb.Append("watchdog: ").Append(watchdogOff ?? "not started yet").Append('\n');
                sb.Append(DescribeDevice()).Append('\n');
                sb.Append("diagnostics: ").Append(DescribeDiagnosticsMode()).Append('\n');
                // Build 39: the Downloads mirror's state in the status line (it was only on the page).
                Func<string> mirrorState = MirrorStatus;
                string mirrorText = mirrorState == null ? null : mirrorState();
                if (!isWindows && !string.IsNullOrEmpty(mirrorText)) sb.Append("mirror: ").Append(mirrorText).Append('\n');   // Windows: no mirror (and no path in the line)
                if (bootstrapSink != null) sb.Append("log ").Append(bootstrapSink.File.Describe()).Append('\n');
                McvsServer s = server;
                if (s != null)
                {
                    foreach (string line in s.DescribeLogFiles()) sb.Append("log ").Append(line).Append('\n');
                }
                if (gameLogFile != null) sb.Append("log ").Append(gameLogFile.Describe()).Append('\n');
                sb.Append("native online SDK init calls: ").Append(GameHooks.NativeOnlineCalls)
                  .Append(", headless-World exceptions: ").Append(GameHooks.HeadlessReports)
                  .Append(", store items skipped: ").Append(GameHooks.StoreReports)
                  .Append(CrashReporter.DescribeListenerAborts()).Append(CrashReporter.DescribeFailedPurchases()).Append(CrashReporter.DescribeReports()).Append('\n');
                sb.Append(MatchClock.Describe()).Append('\n');
                sb.Append(GameHooks.DescribePhysics());
                sb.Append('\n').Append(GameHooks.DescribeBots());
                sb.Append('\n').Append(GameDataHooks.DescribeStatus(statusLine));
                sb.Append('\n').Append(BotMercHooks.Describe());
                sb.Append('\n').Append(BotPersonaHooks.Describe());
                sb.Append('\n').Append(BotEmoteHooks.Describe());
                sb.Append('\n').Append(BotLoadoutHooks.Describe());
                sb.Append('\n').Append(GraphicsHooks.Describe());
                string args = argsWarning;
                if (args != null) sb.Append('\n').Append(args);
                PortReservation ports = PortReservation;
                if (ports != null && ports.Outcome != PortOutcome.Configured)
                    sb.Append("\nport: ").Append(ports.Outcome).Append(", ").Append(ports.Port).Append(" (configured ").Append(ConfiguredPort).Append("): ").Append(ports.Reason);
                if (FinderPort != PortHooks.DefaultFinderPort) sb.Append("\nLocalAnubis Finder port: ").Append(FinderPort);
                if (ClientFinderPort != FinderPort) sb.Append(" (the client contacts ").Append(ClientFinderPort).Append(": LAN guest)");
#if !MCVS_WINDOWS
                sb.Append('\n').Append(HdInstaller.Status);
#endif
                string extras = diagnostics == null ? null : diagnostics.StatusExtras();
                if (!string.IsNullOrEmpty(extras)) sb.Append('\n').Append(extras);
            }
            catch (Exception)
            {
            }
            return sb.ToString();
        }

        /// <summary>The running server, or null while starting / after a failure.</summary>
        public McvsServer Server { get { return server; } }

        /// <summary>The settings page's view of this host (registered as the server's IAdminHost), or null before the server exists.</summary>
        internal AdminHost AdminHost { get { return adminHost; } }

        /// <summary>The lazy probe of the client's patches (the instance the server reads is its Target), or null before the server thread.</summary>
        public PatchWatcher Patches { get; private set; }

        /// <summary>One line on the phone-readable copy of the logs (set by the platform's diagnostics), or null.</summary>
        public Func<string> MirrorStatus { get; set; }

        /// <summary>
        /// Build 38: one copy of the logs to Download/MCVS-Offline now (PublicMirror.CopyNow, the argument bounds the wait for its
        /// lock); set by the Android diagnostics, null elsewhere (Windows: the logs are plain files).
        /// </summary>
        public Func<int, bool> MirrorCopyNow { get; set; }

        /// <summary>Build 38: how long a copy on demand waits for the periodic copy's lock.</summary>
        public const int MirrorCopyWaitMs = 1000;

        /// <summary>Build 38 review: how many times a worker of <see cref="CopyLogsSoon"/> asks again for a copy whose lock was busy.</summary>
        public const int MirrorCopyRetries = 2;

        private int mirrorCopyBusy;
        private int mirrorCopyAgain;

        /// <summary>
        /// Build 38 (the build-37 report: the Downloads copies missed the end of every start): flushes the logs, then copies them to
        /// Download/ now, on the calling thread. The exit's "flush the logs" step. True when a copy was made. Never throws.
        /// </summary>
        public bool CopyLogsNow(int budgetMs)
        {
            try
            {
                Func<int, bool> copy = MirrorCopyNow;
                if (copy == null) return false;
                MirrorLine("a pause, a settings save or a page report");
                FlushLogs(budgetMs);
                return copy(budgetMs);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Build 39: at most this many "mirror:" lines per start (<see cref="MirrorLine"/>).</summary>
        public const int MirrorLineLimit = 40;

        private int mirrorLines;

        /// <summary>
        /// Build 39 (the device report's item 8: the Downloads mirror wrote no log line, its counts were only on the page): one line in
        /// the host's log (bootstrap.log) before a copy on demand, so the copy holds it: "mirror: copying the logs to
        /// Download/MCVS-Offline now (the exit; copy request 3 of this start; active, 4 files, last copy 12 s ago, ...)". At most
        /// <see cref="MirrorLineLimit"/> per start. Never throws.
        /// </summary>
        internal void MirrorLine(string why)
        {
            try
            {
                int n = Interlocked.Increment(ref mirrorLines);
                if (n > MirrorLineLimit + 1) return;
                Log mirror = Logger.For("mirror");
                if (n == MirrorLineLimit + 1)
                {
                    mirror.Info("mirror: more than " + MirrorLineLimit.ToString(CultureInfo.InvariantCulture) + " copies on demand this start: no more lines (the status line has the mirror's counts)");
                    return;
                }
                Func<string> status = MirrorStatus;
                string state = status == null ? null : status();
                mirror.Info("mirror: copying the logs to Download/MCVS-Offline now (" + why + "; copy request " + n.ToString(CultureInfo.InvariantCulture) +
                            " of this start" + (string.IsNullOrEmpty(state) ? "" : "; " + state) + ")");
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 38: the same off the calling thread (after a settings save of the page, at the start of a pause): one worker at a
        /// time; a request while it runs makes it copy once more. Never throws, never blocks.
        /// </summary>
        public void CopyLogsSoon()
        {
            try
            {
                if (MirrorCopyNow == null) return;
                Interlocked.Exchange(ref mirrorCopyAgain, 1);
                if (Interlocked.CompareExchange(ref mirrorCopyBusy, 1, 0) != 0) return;
                var worker = new Thread(() =>
                {
                    int retries = 0;
                    for (;;)
                    {
                        while (Interlocked.Exchange(ref mirrorCopyAgain, 0) == 1)
                        {
                            // Review fix: a copy that gave up because the periodic cycle held the lock for the whole wait is
                            // asked for again, at most MirrorCopyRetries times per worker (a mirror that is off answers at once
                            // and is not retried).
                            int start = Environment.TickCount;
                            bool copied = CopyLogsNow(MirrorCopyWaitMs);
                            if (!copied && unchecked(Environment.TickCount - start) >= MirrorCopyWaitMs && retries < MirrorCopyRetries)
                            {
                                retries++;
                                Interlocked.Exchange(ref mirrorCopyAgain, 1);
                            }
                        }
                        Interlocked.Exchange(ref mirrorCopyBusy, 0);
                        if (Interlocked.CompareExchange(ref mirrorCopyAgain, 0, 0) == 0 || Interlocked.CompareExchange(ref mirrorCopyBusy, 1, 0) != 0) return;
                    }
                });
                worker.IsBackground = true;
                worker.Name = "mcvs-mirror-now";
                worker.Start();
            }
            catch (Exception)
            {
                Interlocked.Exchange(ref mirrorCopyBusy, 0);
            }
        }

        /// <summary>Why the server could not start, or null.</summary>
        public Exception ServerError { get { return serverError; } }

        /// <summary>Waits until the server thread has finished (started or given up).</summary>
        public bool WaitForServer(int timeoutMs)
        {
            return serverReady.WaitOne(timeoutMs, false);
        }

        /// <summary>Runs both phases; never throws. Returns null only if not even a logger could be created.</summary>
        public static EmbeddedHost Start(IEmbeddedPlatform platform, EmbeddedHostOptions options)
        {
            BootClock.Touch();
            // Before anything of this process can write in logs/: every file it writes is at or after this time (LogRetention).
            DateTime startedUtc = DateTime.UtcNow;
            options = options ?? new EmbeddedHostOptions();
            EmbeddedHost host;
            try
            {
                var logger = new Logger();
                LogSink system = null;
                try
                {
                    system = platform.CreateSystemLogSink(options.SystemLogLevel);
                }
                catch (Exception)
                {
                }
                if (system != null) logger.AddSink(system);
                // Lines logged before the game folder (and so bootstrap.log) is known; replayed into the file.
                var early = new MemoryLogSink(LogLevel.Debug, 200);
                logger.AddSink(early);
                host = new EmbeddedHost(logger, logger.For("embedded"));
                host.systemSink = system;
                host.earlySink = early;
                host.startedUtc = startedUtc;
            }
            catch (Exception)
            {
                return null;
            }

            Current = host;
            try
            {
                host.Prepare(platform, options);
            }
            catch (Exception ex)
            {
                host.Log.Error("MCVS Encore could not prepare the offline backend; the game will start without it", ex);
                host.serverReady.Set();
            }
            return host;
        }

        private void Prepare(IEmbeddedPlatform platform, EmbeddedHostOptions options)
        {
            // Design §5.4: bootstrap.log, logcat and the problem list never carry a page ticket, a cookie or a password; the
            // server's own logger gets the same redactor in McvsServer.Create.
            Logger.Redactor = LogRedaction.Redact;
            // WARN/ERROR lines of this logger for the settings page's "recent problems" (IAdminHost.RecentProblems).
            problemSink = new MemoryLogSink(LogLevel.Warn, 100);
            Logger.AddSink(problemSink);
            // "MCVS Encore 1.10.0 (build 40) embedded host starting (...)"; builds 37 to 39 "MCVS Encore build 37 embedded host
            // starting (...)", up to build 36 "MCVS Encore 0.1.0-dev embedded host starting (...)".
            // Every reader (PcBootActivation, the kit's StallDumps, the tests) keys on " embedded host starting", so both match.
            Log.Info(McvsVersion.Display + " embedded host starting (platform " + platform.Name + HostProcess.Suffix(", ") + ")");
            platformName = platform.Name;
            argsReader = platform.ArgsReader;
            portInUseHint = platform.PortInUseHint;
            diagnostics = platform as IPlatformDiagnostics;
            isWindows = platformName == "windows";
            extensions = platform as IHostExtensions;
            devicePlatform = platform as IDevicePlatform;
            if (CrashReporter.Hooks != null) Logger.For("crash").Info("hooks: " + CrashReporter.Hooks);
            Boot = new BootTrace(Logger.For("boot"));
            Boot.Mark("MCVS Encore host started by the game (" + platform.EntryPoint + ")");

            string root = platform.ResolveGameRoot(Log);
            Paths = new EmbeddedPaths(root);
            CrashReporter.SetCrashDirectory(Paths.LogsDir);
            CrashReporter.FlushLogs = FlushLogsNow;
            CrashReporter.Context = DescribeState;
            // Build 34: a filtered listener fault leaves an INFO line in bootstrap.log too (it went to logcat only).
            Log crashLog = Logger.For("crash");
            CrashReporter.InfoLine = line => crashLog.Info(line);
            try
            {
                Directory.CreateDirectory(Paths.LogsDir);
            }
            catch (Exception ex)
            {
                Log.Warn("cannot create " + Paths.LogsDir + " (the log files fall back to internal storage)", ex);
            }
            if (diagnostics != null)
            {
                string internalDir = diagnostics.FallbackLogDirectory();
                if (!string.IsNullOrEmpty(internalDir)) fallbackLogDir = Path.Combine(Path.Combine(internalDir, EmbeddedPaths.DataFolderName), "logs");
            }
            try
            {
                bootstrapSink = new FileLogSink(Paths.BootstrapLog, LogLevel.Debug, 512 * 1024, 3, LogFileOptions());
                foreach (LogEntry entry in earlySink.Snapshot()) bootstrapSink.Write(entry);
                Logger.AddSink(bootstrapSink);
            }
            catch (Exception ex)
            {
                Log.Warn("cannot open " + Paths.BootstrapLog, ex);
            }
            finally
            {
                Logger.RemoveSink(earlySink);
            }
            Log.Info("game root " + Paths.GameRoot + "; data directory " + Paths.DataDir);
            string restartReason = AdminHost.TakeRestartMarker(Paths.LogsDir);
            if (restartReason != null) Boot.Mark("previous exit: restart requested from the settings page (" + restartReason + ")");

            Settings = Settings.Load(Paths.SettingsFile, Logger.For("settings"));
            AddEmbeddedDefaults(platform);
            // Build 33: the settings page's "Diagnostics mode (for bug reports)" counts this start (once per start, before the
            // server loads its own copy of settings.json): server.log at debug detail and hitch dumps for a few starts.
            DiagnosticsModeStart = Settings.BeginDiagnosticsModeStart(Logger.For("settings"));
            if (isWindows)
            {
                // LAN is not supported on PC (docs/design/pc-port.md X): the host's copy here, the server's in RunServer.
                if (Settings.LanMode) Log.Warn("settings lanMode is true, but LAN play is not supported on PC: running without it");
                Settings.Override("lanMode", false);
                MirrorStatus = () => "not needed on Windows: the logs are plain files in " + Paths.LogsDir;
            }
            // starts.txt and the cutoff (milliseconds); the deleting runs on its own thread once every log file of this start is
            // open (RunServer). Before game.log is opened: its earlier start's file is rotated by its own writer.
            int keepStarts = (int)Num.Clamp(Settings.GetLong("logging.keepStarts", LogRetention.DefaultKeepStarts), 0, LogRetention.MaxKeepStarts);
            Retention = LogRetention.Begin(Paths.LogsDir, startedUtc, keepStarts, platformName + " " + McvsVersion.Describe(McvsVersion.Current), Logger.For("logs"));
            GameHooks.Configure(Settings.GetBool("embedded.nativeOnlineSdk", false), Logger.For("game"), Boot);
            Log dataLog = Logger.For("game");
            GameDataHooks.Configure(line => dataLog.Info(line));
            // Build 36 part 1 (patch 'botmercs'): the operators line per match and the once-per-start data line.
            BotMercHooks.Configure(line => dataLog.Info(line));
            BotMercHooks.InSpawnRoom = () => GameDataHooks.InBotSpawnRoom;
            BotMercHooks.MatchPeriod = () => MatchClock.Period;
            // Build 36 part 2 (patch 'botpersona'): the personas line when a match's personas are drawn, the results line when it ends.
            BotPersonaHooks.Configure(line => dataLog.Info(line));
            BotPersonaHooks.MatchPeriod = () => MatchClock.Period;
            // Build 36 part 3 (patch 'botemotes'): the emotes line when a match ends; the bots' temperaments come from part 2.
            BotEmoteHooks.Configure(line => dataLog.Info(line));
            BotEmoteHooks.MatchPeriod = () => MatchClock.Period;
            BotEmoteHooks.TemperamentOf = BotPersonaHooks.TemperamentOf;
            // Build 37: the player's World for the "seen" count comes from the host (GameApplication.Instance.World), not only from a
            // BT_Root ticking there (the owner's build-36 log: "seen on the player's World 0" while the owner saw the ally Thanks).
            // GameReflection binds lazily and never loads Game itself (PC: pc-port §8.9).
            GameReflection emoteGame = null;
            BotEmoteHooks.PlayerWorld = () => (emoteGame ?? (emoteGame = GameReflection.Load())).ClientWorld();
            // Build 36 part 4 (patch 'botloadout'): generated bot profiles per CloseRoom room; their part goes on build 35's room line.
            BotLoadoutHooks.Configure(line => dataLog.Info(line));
            BotLoadoutHooks.RoomNumber = () => GameDataHooks.BotRoomNumber;
            GameDataHooks.BotRoomProfile = BotLoadoutHooks.RoomProfilePart;
            GameDataHooks.BotRoomGenerated = BotLoadoutHooks.RoomGenerated;
            // Build 33 (issue #21): the json normalize line names the thread and the status line counts the saves per match.
            // Build 34: the matches are the GS Worlds' (MatchClock: from a GS World's creation until the player left it; a volatile
            // read), not the GS lobbyconfigs requests (two per automatch); a match's closing lines are written when it ends.
            MatchClock.Info = line => dataLog.Info(line);
            MatchClock.Callers = () => GameDataHooks.Callers();   // build 40: the TS World lines' callers
            MatchClock.PeriodChanged = (before, now) =>
            {
                GameDataHooks.MatchPeriodChanged(before, now);
                GameHooks.MatchPeriodChanged(before, now);
                BotMercHooks.MatchPeriodChanged(before, now);
                BotPersonaHooks.MatchPeriodChanged(before, now);
                BotEmoteHooks.MatchPeriodChanged(before, now);
                SlowHookCalls.MatchPeriodChanged(before, now);   // build 38: after the bot lines of the match
            };
            SlowHookCalls.Configure(line => dataLog.Info(line));
            BotPersonaHooks.SlowCall = SlowHookCalls.Note;
            BotMercHooks.SlowCall = SlowHookCalls.Note;
            BotEmoteHooks.SlowCall = SlowHookCalls.Note;
            GameDataHooks.MatchPeriod = () => MatchClock.Period;
            GameDataHooks.PeriodSpan = MatchClock.Span;
            GameDataHooks.GameThreadId = () => GameThreadWatchdog.GameManagedThreadId;
            GameDataHooks.GameThreadName = () => GameThreadWatchdog.GameThreadName;
            // ... and the physics step counters by thread and per match.
            GameHooks.MatchPeriod = () => MatchClock.Period;
            GameHooks.GameThreadId = () => GameThreadWatchdog.GameManagedThreadId;
            ConfigurePhysics();
            ConfigureBots();
            ConfigureProfileSaves();
            ConfigureGraphics();
            ConfigureExtensions();
            if (isWindows) CheckArgsPrefixFiles();
            ApplyGameLog();
#if !MCVS_WINDOWS
            // Before the Java GameInstaller (it starts after OnCreate returns): data already on the device must be accepted
            // without Gameloft's CDN (docs/INSTALL-OFFLINE.md).
            PrepareInstallerData(platform);
#endif
            ResolveAdminPlatform(platform);
            notificationPlatform = platform as INotificationPlatform;

            int port = options.Port ?? Settings.Port;
            if (port <= 0 || port > 65535)
            {
                Log.Warn("settings.port " + port + " cannot be used in args.txt; using " + McvsConstants.DefaultPort);
                port = McvsConstants.DefaultPort;
            }
            ConfiguredPort = port;
            Port = port;
            LanSupport.ConfiguredHost = Settings.GetString("embedded.lanAdvertiseHost", "");

            bool manageArgs = Settings.GetBool("embedded.manageArgs", true);
            byte[] existingArgs = ReadArgsFile();
            PortReservation reservation = ReservePort(options, port);
            PortReservation = reservation;
            if (reservation != null) Port = reservation.Port;
            FinderPort = ChooseFinderPort(options, manageArgs, existingArgs);
            ClientFinderPort = ChooseClientFinderPort(existingArgs);
            PortHooks.Configure(Port, ClientFinderPort);

            byte[] gameArgs = existingArgs;
            if (manageArgs)
            {
                try
                {
                    gameArgs = WriteArgs(Port, FinderPort, existingArgs);
                }
                catch (Exception ex)
                {
                    Log.Error("could not update " + Paths.ArgsFile + "; the game will not find the offline server", ex);
                }
            }
            else
            {
                Log.Warn("settings.embedded.manageArgs is false: args.txt is left alone");
            }
            CheckGameFollowsPort(manageArgs, gameArgs);

            if (reservation != null && reservation.Outcome == PortOutcome.Deferred)
            {
                // Never two servers on one port, nor (another copy of the game) on one data folder: the game uses the one that answers.
                StartLogCleanup(null);
                serverReady.Set();
                if (IsOwnData(reservation.Holder)) WatchDeferredPort(options, port, reservation);
            }
            else
            {
                var thread = new Thread(() => RunServer(options, port, reservation));
                thread.IsBackground = true;
                thread.Name = "mcvs-embedded-start";
                thread.Start();
            }

            StartDiagnostics(options);
        }

        /// <summary>
        /// The settings page's device side (design §8.6): resolves the platform's JNI table once, here on the UI thread, and logs
        /// the members that did not resolve (the capabilities that need them are off; Status › host › missingJni).
        /// </summary>
        private void ResolveAdminPlatform(IEmbeddedPlatform platform)
        {
            adminPlatform = platform as IAdminPlatform;
            if (adminPlatform == null) return;
            try
            {
                List<string> missing = adminPlatform.MissingJniMembers();
                if (missing != null && missing.Count > 0)
                    Log.Warn("settings page: " + missing.Count + " JNI member(s) did not resolve: " + string.Join(", ", missing.ToArray()));
            }
            catch (Exception ex)
            {
                Log.Warn("settings page: the JNI table could not be resolved", ex);
            }
        }

        /// <summary>The server's IAdminHost: registered after McvsServer.Create and before Start (design §8.2, §8.9).</summary>
        private AdminHost CreateAdminHost(McvsServer created)
        {
            try
            {
                // On PC this runs before the engine loads Game: GameReflection binds lazily and never loads it (pc-port §8.9).
                var admin = new AdminHost(created.Context, adminPlatform, GameReflection.Load(), created.Context.Logger.For("admin"))
                {
                    PlatformName = platformName,
                    DeviceId = DeviceId,
                    GameRoot = Paths.GameRoot,
                    LogsDir = Paths.LogsDir,
                    FallbackLogsDir = fallbackLogDir,
                    StartedUtc = startedUtc,
                    Watchdog = () => this.Watchdog,
                    WatchdogOff = () => this.WatchdogOffReason,
                    Problems = problemSink,
                    MirrorStatus = () =>
                    {
                        Func<string> mirror = this.MirrorStatus;
                        return mirror == null ? null : mirror();
                    },
                    // Build 38: the AdminHost's exit flush (AdminHost.Exit, after its "admin: exit" line) also copies the logs to
                    // Download/ (the build-37 report: each start's last seconds, its page save and restart among them, were missing
                    // there). Review fix: the wait for the mirror's lock gets only what is left of the flush's budget, so flush and
                    // wait together stay within it (the copy itself, a few small files, is not bounded). AdminHost.Exit can run on
                    // the game thread (the game's PERFORMANCE restart prompt).
                    FlushLogs = ms =>
                    {
                        int start = Environment.TickCount;
                        Func<int, bool> copy = this.MirrorCopyNow;
                        if (copy != null) MirrorLine("the exit");
                        bool ok = this.FlushLogs(ms);
                        if (copy != null) copy(Math.Max(0, ms - unchecked(Environment.TickCount - start)));
                        return ok;
                    },
                    CopyLogsSoon = this.CopyLogsSoon,
                    // Build 39: the page's report line and settings save lines reach bootstrap.log too (testers post that file).
                    BootstrapLine = s => Logger.For("admin").Info(s),
                };
                created.Context.Features.Set<IAdminHost>(admin);
                adminHost = admin;
                return admin;
            }
            catch (Exception ex)
            {
                Log.Warn("settings page: the host side could not be set up", ex);
                return null;
            }
        }

        /// <summary>
        /// The one-time notification permission request at the first main menu (Android 13+, target-sdk.md WP-T5): the decision
        /// reads the server's copy of settings.json (the page edits that one; notifications.requestedAt is written there), the
        /// main menu is read on the game thread, and the dialog gets a watchdog lease. The page's status row follows it.
        /// </summary>
        private void StartNotificationPrompt(McvsServer created, AdminHost admin)
        {
            if (notificationPlatform == null) return;
            try
            {
                Settings serverSettings = created.Context.Settings;
                GameReflection game = admin != null ? admin.Game : GameReflection.Load();
                var prompt = new NotificationPrompt(notificationPlatform, () => serverSettings, Logger.For("notifications"))
                {
                    AtMainMenu = () => game.AtMainMenu(2000),
                    BrowserOpen = () => adminPlatform != null && adminPlatform.IsInGameBrowserOpen(),
                    Mark = s => Boot.Mark(s),
                };
                if (admin != null)
                {
                    prompt.Lease = (ms, reason) => admin.Lease(ms, reason);
                    admin.NotificationStatus = prompt.Describe;
                }
                prompt.Start();
            }
            catch (Exception ex)
            {
                Log.Warn("notifications: the permission request could not be set up", ex);
            }
        }

#if !MCVS_WINDOWS
        /// <summary>settings.json "install.*": the Java installer's state (InstallerData) and its progress in the log.</summary>
        private void PrepareInstallerData(IEmbeddedPlatform platform)
        {
            var installer = platform as IInstallerPlatform;
            if (installer == null) return;
            Log log = Logger.For("install");
            try
            {
                if (Settings.GetBool("install.monitorInstaller", true)) installer.MonitorInstaller(log, Boot);
                string internalDir = installer.InternalFilesDir();
                if (string.IsNullOrEmpty(internalDir))
                {
                    log.Warn("installer data: internal storage (getFilesDir) unknown; the installer's state is left alone");
                    return;
                }
                var options = new McvsOffline.Embedded.Install.InstallerDataOptions
                {
                    Manage = Settings.GetBool("install.manageInstaller", true),
                    SuppressUpdateCheck = Settings.GetBool("install.suppressUpdateCheck", true),
                    RebuildIndex = Settings.GetBool("install.rebuildIndex", true),
                    VerifyRestoredData = Settings.GetBool("install.verifyRestoredData", true),
                };
                var locations = new McvsOffline.Embedded.Install.InstallerDataLocations(internalDir, Paths.GameRoot);
                long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                // The HD texture pack (docs/design/hd-install.md) lives in the installer's index too: its files are made to match
                // before InstallerData looks at the data, and the pack is installed or removed after it, still before the installer.
                var hdOptions = new HdInstallerOptions { Enabled = Settings.GetBool("hd.enabled", true), ManageInstaller = options.Manage };
                Log hdLog = Logger.For("hd");
                options.HdOriginalSizes = HdInstaller.Prepare(locations, hdOptions, hdLog).OriginalSizes;
                McvsOffline.Embedded.Install.InstallerDataResult result =
                    McvsOffline.Embedded.Install.InstallerData.Prepare(locations, installer.InstallerPrefs(), options, log, now);
                Boot.Mark(result.Summary);
                HdResult hd = HdInstaller.Apply(locations, hdOptions, hdLog);
                Boot.Mark(hd.Summary.StartsWith("hd textures: ", StringComparison.Ordinal) ? "hd: " + hd.Summary.Substring(13) : hd.Summary);
                McvsOffline.Embedded.Install.PackIndex verify = result.IndexToVerify;
                if (verify != null && hd.IndexChanged)
                {
                    // The CRC check reads the index as it is now: the HD files carry their own CRCs.
                    string error;
                    byte[] raw = File.Exists(locations.PackInfo) ? File.ReadAllBytes(locations.PackInfo) : null;
                    verify = raw == null ? null : McvsOffline.Embedded.Install.PackIndex.TryParse(raw, out error);
                }
                if (verify != null) StartDataVerify(installer, locations, verify, result.WaitForInstaller, log);
            }
            catch (Exception ex)
            {
                log.Warn("installer data: preparation failed; the game's installer runs as usual", ex);
            }
        }

        /// <summary>The background CRC check waits this long for the installer to hand over to the game, polling every second.</summary>
        private const int DataVerifyHandOverTimeoutMs = 2 * 60 * 60 * 1000;

        /// <summary>After the hand-over, the game loads first.</summary>
        private const int DataVerifyAfterHandOverMs = 60000;

        /// <summary>When the installer's state cannot be read and it had nothing to download: a fixed wait from the start.</summary>
        private const int DataVerifyFallbackDelayMs = 90000;

        /// <summary>
        /// The CRC32 check of data whose Gameloft index was given back to the installer (only sizes were checked before it ran):
        /// a background thread that waits until the installer has handed over to the game (until then it may still be writing
        /// files it downloads, which would look damaged) and the game has loaded, then reads the whole pack with a 2 ms pause per
        /// MiB. A check that does not get through resumes at the next start (InstallerData.VerifyContent, verify-pending).
        /// </summary>
        private void StartDataVerify(IInstallerPlatform installer, McvsOffline.Embedded.Install.InstallerDataLocations locations,
                                     McvsOffline.Embedded.Install.PackIndex index, bool mustWait, Log log)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    int handedOver = 0;
                    int started = Environment.TickCount;
                    while (Environment.TickCount - started < DataVerifyHandOverTimeoutMs)
                    {
                        handedOver = installer.InstallerHandedOver();
                        if (handedOver != 0) break;
                        Thread.Sleep(1000);
                    }
                    if (handedOver > 0)
                    {
                        Thread.Sleep(DataVerifyAfterHandOverMs);
                    }
                    else if (handedOver < 0 && !mustWait)
                    {
                        // Every file passed the installer's size test, so it downloads nothing: nothing changes under the check.
                        Thread.Sleep(Math.Max(0, DataVerifyFallbackDelayMs - (Environment.TickCount - started)));
                    }
                    else
                    {
                        log.Info("installer data: the background CRC check is left for a later start (" +
                                 (handedOver < 0 ? "the installer's state cannot be read and it still has files to fetch"
                                                 : "the installer has not handed over to the game after " + (DataVerifyHandOverTimeoutMs / 60000) + " minutes") + ")");
                        return;
                    }
                    log.Info("installer data: checking the CRC32 of every file in the background (" + index.LogicalFiles + " files)");
                    McvsOffline.Embedded.Install.InstallerData.VerifyContent(locations, index, log, null, 2);
                }
                catch (Exception ex)
                {
                    log.Warn("installer data: background data check failed", ex);
                }
            });
            thread.IsBackground = true;   // (Thread.Priority is trimmed from the game's BCL; the pauses keep it light)
            thread.Name = "mcvs-data-check";
            thread.Start();
        }
#endif

        /// <summary>
        /// settings.json "embedded.physics" (device test 2, patch 'physics'): the defaults are the fix (single-threaded Havok for
        /// the in-process TS/GS Worlds, one World's physics step at a time); each key reverts one part for an A/B run.
        /// </summary>
        private void ConfigurePhysics()
        {
            bool server = Settings.GetBool("embedded.physics.serverMultithreaded", false);
            bool client = Settings.GetBool("embedded.physics.clientMultithreaded", true);
            bool gate = Settings.GetBool("embedded.physics.stepGate", true);
            // Build 33 (issue #21): "always" (the default, every World's step through the gate), "auto" (only once two
            // multithreaded Havok worlds were built) or "off"; stepGate false still means off.
            string rawMode = Settings.GetString(GameHooks.StepGateModeKey, GameHooks.StepGateAlways);
            string mode = GameHooks.ParseStepGateMode(rawMode);
            if (mode == null)
            {
                Log.Warn("settings " + GameHooks.StepGateModeKey + " '" + rawMode + "' is not always, auto or off: using always");
                mode = GameHooks.StepGateAlways;
            }
            long timeout = Settings.GetLong("embedded.physics.stepGateTimeoutMs", GameHooks.DefaultStepGateTimeoutMs);
            if (timeout < 1 || timeout > 60000) timeout = GameHooks.DefaultStepGateTimeoutMs;
            GameHooks.ConfigurePhysics(server, client, gate, mode, (int)timeout);
            string differs = PhysicsDifferences(server, client, gate, mode, timeout);
            GameHooks.PhysicsNotDefaults = differs;
            if (differs != null)
            {
                // Build 39 (the device report's item 6: a leftover serverMultithreaded true confounded the tester's two runs): only the
                // keys that differ, in plain words, and how to get back. Once per start.
                Log.Warn("settings embedded.physics are not the defaults: " + differs + ". This is left from a physics test (an A/B run); " +
                         "it changes how the game runs (serverMultithreaded true made each physics step 12-19 times costlier in a tester's " +
                         "log) and makes bug reports hard to compare. Reset: the MCVS Encore page, Settings › Advanced › Reset physics to " +
                         "defaults, Save, restart (or remove the keys from settings.json). The step gate in effect: " + GameHooks.StepGateMode);
            }
        }

        /// <summary>
        /// Build 39: "serverMultithreaded true (default false), stepGateMode auto (default always)": the physics keys away from their
        /// defaults, lowercase, or null when all are the defaults.
        /// </summary>
        internal static string PhysicsDifferences(bool server, bool client, bool gate, string mode, long timeout)
        {
            var parts = new List<string>();
            if (server) parts.Add("serverMultithreaded true (default false)");
            if (!client) parts.Add("clientMultithreaded false (default true)");
            if (!gate) parts.Add("stepGate false (default true)");
            if (mode != GameHooks.StepGateAlways) parts.Add("stepGateMode " + mode + " (default " + GameHooks.StepGateAlways + ")");
            if (timeout != GameHooks.DefaultStepGateTimeoutMs)
                parts.Add("stepGateTimeoutMs " + timeout.ToString(CultureInfo.InvariantCulture) + " (default " +
                          GameHooks.DefaultStepGateTimeoutMs.ToString(CultureInfo.InvariantCulture) + ")");
            return parts.Count == 0 ? null : string.Join(", ", parts.ToArray());
        }

        /// <summary>
        /// settings.json "embedded.bots" (patch 'botmove', build 27): <c>moveFromRest</c> (default true) lets a resting bot take its
        /// first step on frames shorter than 1/60 s (the PC's 60 FPS limit); false is the game's own code, for an A/B run (the
        /// "bots:" lines still count the blocked starts). Without the patch the key changes nothing.
        /// <c>fastSpawn</c> (patch 'botspawn', build 35; default true) lets the bots of one room share one read of the human's profile
        /// text, each bot getting its own copy; false is the game's read for every bot (an A/B run). The "bots: CloseRoom" timing
        /// lines do not depend on it. Without the patch the key changes nothing.
        /// </summary>
        private void ConfigureBots()
        {
            bool moveFromRest = Settings.GetBool("embedded.bots.moveFromRest", true);
            GameHooks.ConfigureBots(moveFromRest);
            if (!moveFromRest)
                Log.Warn("settings embedded.bots differs from the defaults: moveFromRest False (A/B run: a resting bot starts only on frames of at least 1/60 s)");
            bool fastSpawn = Settings.GetBool(GameDataHooks.FastSpawnKey, true);
            GameDataHooks.ConfigureBotSpawn(fastSpawn);
            Log.Info("settings " + GameDataHooks.FastSpawnKey + " " + (fastSpawn ? "true (the bots of one room share one read of the human's profile text, each " +
                                                                                   "with its own copy; needs patch 'botspawn')"
                                                                                 : "false (the game's read of the human's profile text for every bot; the " +
                                                                                   "bot spawns are still timed)"));
            // Build 39 (patch 'crmtables'): the two CRM settings of a new per-user database; build 40: the schema's platform default
            // (on on Android, off on PC). The diagnostics mode does not change them; it takes the bots' CRM fingerprints (build 40).
            bool batchNewDatabase = Settings.GetBool(GameDataHooks.CrmBatchKey, (bool)SettingsSchema.DefaultFor(SettingsSchema.CrmBatchNewDatabaseKey, platformName));
            bool indexedApply = Settings.GetBool(GameDataHooks.CrmIndexedKey, (bool)SettingsSchema.DefaultFor(SettingsSchema.CrmIndexedApplyKey, platformName));
            GameDataHooks.ConfigureCrmSpeedups(batchNewDatabase, indexedApply);
            GameDataHooks.ConfigureCrmFingerprints(DiagnosticsModeStart > 0);
            bool crmDefaultsOn = platformName == "android";
            Log.Info("settings " + GameDataHooks.CrmBatchKey + " " + (batchNewDatabase ? "true" : "false") + ", " + GameDataHooks.CrmIndexedKey + " " +
                     (indexedApply ? "true" : "false") + " (" +
                     (batchNewDatabase || indexedApply
                         ? (batchNewDatabase ? "a new per-user database's CRM changers are applied once; " : "") +
                           (indexedApply ? "a CRM apply finds its rows through a map; " : "") + "needs patch 'crmtables' of build 39 or later"
                         : "the game's CRM sequence and row scan; every CRM apply is timed on the 'bots: CloseRoom' line") +
                     (crmDefaultsOn ? "; both on by default on Android since build 40" : "; both off by default here, untested on PC") +
                     CrmStoredPart(batchNewDatabase, indexedApply, crmDefaultsOn) +
                     "; CRM fingerprints: the player's new databases always, the bots' " +
                     (GameDataHooks.CrmFingerprintBots ? "too (the diagnostics mode)" : "only in the diagnostics mode") + ")");
            bool distinctOperators = Settings.GetBool(BotMercHooks.DistinctKey, true);
            bool avoidPlayer = Settings.GetBool(BotMercHooks.AvoidPlayerKey, true);
            double duplicateChance = Settings.GetDouble(BotMercHooks.DuplicateChanceKey, BotMercHooks.DefaultDuplicateChance);
            bool dataDiagnostics = Settings.GetBool(BotMercHooks.DiagnosticsKey, false);
            BotMercHooks.ConfigureBotMercs(distinctOperators, avoidPlayer, duplicateChance, dataDiagnostics);
            Log.Info("settings " + BotMercHooks.DistinctKey + " " + (distinctOperators ? "true" : "false") + ", " + BotMercHooks.AvoidPlayerKey + " " +
                     (avoidPlayer ? "true" : "false") + ", " + BotMercHooks.DuplicateChanceKey + " " +
                     BotMercHooks.DuplicateChance.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ", " + BotMercHooks.DiagnosticsKey + " " +
                     (dataDiagnostics ? "true" : "false") + (distinctOperators ? " (each bot prefers an operator no other player uses; needs patch 'botmercs')"
                                                                              : " (the game's own operator choice; the operators line is still written)"));
            bool personalities = Settings.GetBool(BotPersonaHooks.PersonalitiesKey, true);
            double jitter = Settings.GetDouble(BotPersonaHooks.JitterKey, BotPersonaHooks.DefaultJitter);
            bool bodyguardOn = Settings.GetBool(BotPersonaHooks.BodyguardKey, false);
            BotPersonaHooks.ConfigureBotPersona(personalities, jitter, bodyguardOn);
            Log.Info("settings " + BotPersonaHooks.PersonalitiesKey + " " + (personalities ? "true" : "false") + ", " + BotPersonaHooks.JitterKey + " " +
                     BotPersonaHooks.Jitter.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + ", " + BotPersonaHooks.BodyguardKey + " " +
                     (bodyguardOn ? "true" : "false") + (personalities ? " (each bot gets a play style and a temperament, its aim at the team's average; needs patch 'botpersona')"
                                                                       : " (every bot keeps the game's settings)"));
            // Build 36 part 3 (patch 'botemotes'): the emotes are sent from part 2's tick (BotPersonaHooks.Extension), installed only
            // when there is something to send, so "off" without the probe costs nothing per frame.
            BotEmoteHooks.ConfigureBotEmotes(Settings.GetString(BotEmoteHooks.LevelKey, BotEmoteHooks.DefaultLevel), Settings.GetBool(BotEmoteHooks.ProbeKey, false));
            BotPersonaHooks.Extension = BotEmoteHooks.Active ? BotEmoteHooks.Pump : (Func<object, long, long>)null;
            BotPersonaHooks.WorldSeen = BotEmoteHooks.Active ? BotEmoteHooks.WorldSeen : (Action<object, object, bool>)null;
            Log.Info("settings " + BotEmoteHooks.LevelKey + " " + BotEmoteHooks.LevelName + ", " + BotEmoteHooks.ProbeKey + " " + (BotEmoteHooks.Probe ? "true" : "false") +
                     (BotEmoteHooks.Level == BotEmoteHooks.LevelOff ? " (bots never emote" + (BotEmoteHooks.Probe ? ", except the probe" : "") + ")"
                                                                    : " (bots wave, laugh and call out now and then, sent from patch 'botpersona''s tick; needs patch 'botemotes')"));
            // Build 36 part 4 (patch 'botloadout'): generated bot profiles (checked per room at run time), skin variety, no weapon
            // variety, the unlock without the game's build of every merc.
            bool generatedProfile = Settings.GetBool(BotLoadoutHooks.GeneratedKey, true);
            bool loadoutVariety = Settings.GetBool(BotLoadoutHooks.VarietyKey, true);
            bool weaponVariety = Settings.GetBool(BotLoadoutHooks.WeaponVarietyKey, false);
            bool cheapUnlock = Settings.GetBool(BotLoadoutHooks.CheapUnlockKey, true);
            BotLoadoutHooks.ConfigureBotLoadout(generatedProfile, loadoutVariety, weaponVariety, cheapUnlock);
            Log.Info("settings " + BotLoadoutHooks.GeneratedKey + " " + (generatedProfile ? "true" : "false") + ", " + BotLoadoutHooks.VarietyKey + " " +
                     (loadoutVariety ? "true" : "false") + ", " + BotLoadoutHooks.WeaponVarietyKey + " " + (weaponVariety ? "true" : "false") + ", " +
                     BotLoadoutHooks.CheapUnlockKey + " " + (cheapUnlock ? "true" : "false") +
                     (generatedProfile ? " (each bot's profile is DefaultProfile.tx plus the player's merc entries and gears, checked per room; needs patch 'botloadout')"
                                       : " (build 35's copy of the player's profile for every bot)"));
        }

        /// <summary>
        /// settings.json <c>embedded.profile.gsMatchAutoSave</c> (patch 'gsautosave', build 33, issue #21): false (the default) leaves
        /// out the GS World's periodic profile autosave during a match (the match end and a player leaving still save the whole
        /// profile; a process killed mid-match loses that match's progress since the last save); true is the game's autosave.
        /// Without the patch the key changes nothing.
        /// settings.json <c>embedded.profile.fastSave</c> (patch 'fastsave', build 34, issue #21): true (the default) lets a profile
        /// save skip the normalize of the profile when the saved and the new text are the same or differ in length, and the
        /// game's request log lines skip the URL encoding of long parameters; false is the game's code for both (an A/B run, or a
        /// fallback without reinstalling). Without the patch the key changes nothing.
        /// </summary>
        private void ConfigureProfileSaves()
        {
            bool gsMatchAutoSave = Settings.GetBool(GameDataHooks.GsMatchAutoSaveKey, false);
            GameDataHooks.ConfigureProfileSaves(gsMatchAutoSave);
            Log.Info("settings " + GameDataHooks.GsMatchAutoSaveKey + " " + (gsMatchAutoSave ? "true (the GS World autosaves during a match, as the game does)"
                                                                                               : "false (the GS World's periodic autosave is left out during a match; " +
                                                                                                 "the match end saves; needs patch 'gsautosave')"));
            bool fastSave = Settings.GetBool(GameDataHooks.FastSaveKey, true);
            GameDataHooks.ConfigureFastSave(fastSave);
            Log.Info("settings " + GameDataHooks.FastSaveKey + " " + (fastSave ? "true (a profile save skips the normalize when the texts are the same or differ in " +
                                                                                 "length, and request log lines skip the URL encoding of long parameters; needs patch 'fastsave')"
                                                                               : "false (the game's normalized compare at every save and the URL encoding in every " +
                                                                                 "request log line)"));
        }

        /// <summary>
        /// settings.json "graphics" (patch 'graphics', docs/research/pc-textures.md WP0): which of Gameloft's GPU profiles the engine
        /// gets (GameOptionsProfile; GameOptionsWindows with the MEM rule on PC). Applies at the next start.
        /// </summary>
        private void ConfigureGraphics()
        {
            string profile = Settings.GetString("graphics.profile", GameOptionsProfile.Auto);
            bool full = Settings.GetBool("graphics.fullProfile", false);
            GraphicsHooks.Configure(profile, full, Logger.For("game"), Boot);
            PerformancePrefs.Configure(Settings);
            string file = "GameOptions_android.json";
            if (isWindows)
            {
                bool keep = Settings.GetBool("embedded.physics.keepPhysicsLayer", true);
                GraphicsHooks.ConfigureWindows(keep);
                file = GameOptionsWindows.FileName;
                if (!keep) Log.Warn("settings embedded.physics.keepPhysicsLayer is false: a MEM profile that excludes the levels' Physics layer applies to the server Worlds too");
                ConfigureFrameRate();
            }
            string normalized = GameOptionsProfile.Normalize(profile);
            if (normalized == null)
                Log.Warn("settings graphics.profile '" + profile + "' is not one of auto, mid, high, ultra: the game picks its GPU profile itself");
            else if (normalized != GameOptionsProfile.Auto || full)
                Log.Info("settings graphics.profile " + normalized + (full ? ", graphics.fullProfile true" : "") +
                         " (applied when the game reads " + file + "; needs patch 'graphics')");
        }

        /// <summary>
        /// PC, settings.json <c>graphics.pcFpsLimit</c> (patch 'fpslimit', build 27; PcFrameRate): read from this copy until the server
        /// runs (<see cref="WatchFrameRateSetting"/> then switches to the copy the settings page saves). "game" (the default) keeps the
        /// in-game FPS LIMIT; anything else is logged here once, and the "graphics: frame rate limit" line follows when the game sets
        /// its limit.
        /// </summary>
        private void ConfigureFrameRate()
        {
            Settings hostSettings = Settings;
            GraphicsHooks.ConfigureFrameRate(() => hostSettings.Get(PcFrameRate.SettingsKey), null);
            object raw = Settings.Get(PcFrameRate.SettingsKey);
            string choice = PcFrameRate.Normalize(raw);
            if (choice == null)
                Log.Warn("settings " + PcFrameRate.SettingsKey + " '" + Convert.ToString(raw, CultureInfo.InvariantCulture) + "' is not one of " +
                         string.Join(", ", PcFrameRate.Options) + ": the in-game FPS LIMIT applies");
            else if (PcFrameRate.Overrides(choice))
                Log.Info("settings " + PcFrameRate.SettingsKey + " " + choice + " (replaces the in-game FPS LIMIT when the game sets it; needs patch 'fpslimit')");
        }

        /// <summary>
        /// PC: from now on <c>graphics.pcFpsLimit</c> is read from the server's copy of settings.json, and a save of it on the settings
        /// page reaches the pacer at once (GraphicsHooks.FrameRateSettingChanged, posted to the game thread). Never throws.
        /// </summary>
        private void WatchFrameRateSetting(McvsServer created, AdminHost admin)
        {
            if (!isWindows) return;
            try
            {
                Settings serverSettings = created.Context.Settings;
                GameReflection game = admin != null ? admin.Game : GameReflection.Load();
                Log gameLog = Logger.For("game");
                GraphicsHooks.ConfigureFrameRate(() => serverSettings.Get(PcFrameRate.SettingsKey), action => game.Post(action, gameLog));
                serverSettings.Changed += keys =>
                {
                    foreach (string key in keys)
                    {
                        if (key == PcFrameRate.SettingsKey || key == "graphics")
                        {
                            GraphicsHooks.FrameRateSettingChanged();
                            return;
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                Log.Warn("graphics: changes of " + PcFrameRate.SettingsKey + " on the settings page apply at the next start only", ex);
            }
        }

        /// <summary>The platform's own pieces (PC: PcHooks, the runtime line, the install check). Never throws.</summary>
        private void ConfigureExtensions()
        {
            if (extensions == null) return;
            try
            {
                extensions.Configure(this);
            }
            catch (Exception ex)
            {
                Log.Warn("the platform's host extensions could not be configured", ex);
            }
        }

        /// <summary>
        /// The PC engine reads "&lt;prefix&gt;_args.txt" instead of args.txt when one is in the game folder ([CR] F9, [WH] §6.2): our
        /// managed block would be ignored and the game would go online. One WARN per file, and the same sentence in the status.
        /// </summary>
        private void CheckArgsPrefixFiles()
        {
            try
            {
                var found = new List<string>();
                foreach (string path in Directory.GetFiles(Paths.GameRoot))
                {
                    string name = Path.GetFileName(path);
                    if (name.Length > ArgsFile.FileName.Length + 1 && name.EndsWith("_" + ArgsFile.FileName, StringComparison.OrdinalIgnoreCase))
                        found.Add(name);
                }
                if (found.Count == 0) return;
                found.Sort(StringComparer.OrdinalIgnoreCase);
                var lines = new List<string>();
                foreach (string name in found)
                {
                    string line = name + " present: the engine ignores args.txt";
                    lines.Add(line);
                    Boot.Warn(line);
                }
                argsWarning = string.Join("; ", lines.ToArray()) + " (remove it, or the game goes online)";
            }
            catch (Exception ex)
            {
                Log.Warn("the game folder could not be listed for *_args.txt", ex);
            }
        }

        private SafeLogFileOptions LogFileOptions()
        {
            // A new file at every start: name.1 is the previous start, and the log retention deletes whole starts.
            return new SafeLogFileOptions { FallbackDirectory = fallbackLogDir, ReportInitialSize = true, NewFileAtStart = true };
        }

        /// <summary>settings.json "gameLog" (see GameLogBridge): the game's own log levels and the logs/game.log copy.</summary>
        private void ApplyGameLog()
        {
            if (diagnostics == null) return;
            try
            {
                if (Settings.GetBool("gameLog.file", true))
                {
                    SafeLogFileOptions o = LogFileOptions();
                    o.MaxBytes = 5L * 1024 * 1024;
                    o.MaxFiles = 3;
                    gameLogFile = new SafeLogFile(Path.Combine(Paths.LogsDir, "game.log"), o);
                }
                string applied = diagnostics.ApplyGameLog(Settings, gameLogFile);
                if (applied != null) Logger.For("gamelog").Info("Gameloft.Logs levels: " + applied);
            }
            catch (Exception ex)
            {
                Logger.For("gamelog").Warn("the game's log settings could not be applied", ex);
            }
        }

        /// <summary>The status-line text when the settings turned the watchdog off.</summary>
        internal const string WatchdogOffBySettings =
            "off: settings diagnostics.watchdog is false (no stall reports, no thread dumps, no hitch probe)";

        /// <summary>Build 32: the first this many hitches before arming get one line each when they end.</summary>
        internal const int EarlyHitchLinesPerStart = 20;

        /// <summary>Build 33: most hitch dumps a start takes, whatever diagnostics.hitchDumps says.</summary>
        internal const int MaxHitchDumpsPerStart = 10;

        /// <summary>
        /// Build 33 (issue #21): how many hitches of this start get a thread dump: diagnostics.hitchDumps (default 0, at most
        /// <see cref="MaxHitchDumpsPerStart"/>), or at least <see cref="SettingsSchema.DiagnosticsModeHitchDumps"/> in the diagnostics mode.
        /// </summary>
        internal static int HitchDumpsFor(Settings settings, bool diagnosticsMode)
        {
            long configured = settings == null ? 0 : settings.GetLong(SettingsSchema.HitchDumpsKey, 0);
            int n = (int)Num.Clamp(configured, 0, MaxHitchDumpsPerStart);
            if (diagnosticsMode && n < SettingsSchema.DiagnosticsModeHitchDumps) n = SettingsSchema.DiagnosticsModeHitchDumps;
            return n;
        }

        /// <summary>The status line's "diagnostics:" part.</summary>
        internal string DescribeDiagnosticsMode()
        {
            string dumps = HitchDumpsThisStart.ToString(CultureInfo.InvariantCulture) + (HitchDumpsThisStart == 1 ? " hitch dump per start" : " hitch dumps per start") +
                           (isWindows ? " (no thread dumps on PC)" : diagnostics == null ? " (no thread dumps on this platform)" : "");
            if (DiagnosticsModeStart <= 0) return "mode off; " + dumps;
            return "mode on, start " + DiagnosticsModeStart.ToString(CultureInfo.InvariantCulture) + " of " +
                   Settings.DiagnosticsModeStarts.ToString(CultureInfo.InvariantCulture) + " (server.log at debug detail); " + dumps;
        }

        /// <summary>The status-line text when the host's options start no watchdog (tests, tools).</summary>
        internal const string WatchdogOffByHost = "off: this host starts no watchdog";

        /// <summary>The one INFO line of a start whose settings turned the watchdog off.</summary>
        internal const string WatchdogOffLine =
            "off: settings diagnostics.watchdog is false (MCVS Offline page, Settings, Diagnostics, Freeze watchdog), so this start " +
            "logs no game-thread tid, no stall report and no thread dump, and the hitch probe is off too (no HITCH: lines): it runs " +
            "in the watchdog, on its thread and its frame clock. Turn the switch on and restart the game to get them back.";

        /// <summary>The status line's text when the platform reads no device state (PC, the test hosts).</summary>
        internal const string DeviceNotMeasured = "device: not measured on this platform";

        /// <summary>
        /// Build 34: the status line's "device:" part: the watchdog's cached reading of the thermal status and CPU frequencies (Android),
        /// "not measured on this platform" (PC), or why it is not read. Reads no file and calls no Java here (the status thread).
        /// </summary>
        private string DescribeDevice()
        {
            GameThreadWatchdog watchdog = Watchdog;
            DeviceMonitor device = watchdog == null ? null : watchdog.Device;
            if (device != null) return device.Describe();
            if (devicePlatform == null) return DeviceNotMeasured;
            return "device: not read (" + (watchdog == null ? "the watchdog is off or not started: it is the only reader" : "no thermal source and no CPU frequency files") + ")";
        }

        /// <summary>Build 34: the device monitor for the watchdog when the platform has one (Android), else null (PC). Never throws.</summary>
        private DeviceMonitor CreateDeviceMonitor()
        {
            if (devicePlatform == null) return null;
            try
            {
                IThermalSource thermal = devicePlatform.ThermalSource();
                ISysfs files = devicePlatform.CpuFiles();
                if (thermal == null && files == null) return null;
                return new DeviceMonitor(thermal, files == null ? null : new CpuFreqReader(files));
            }
            catch (Exception ex)
            {
                Log.Warn("the device's thermal status and CPU frequencies cannot be read", ex);
                return null;
            }
        }

        /// <summary>Why the watchdog is not running (null while it runs or before the diagnostics start).</summary>
        internal string WatchdogOffReason { get { return Watchdog == null ? watchdogOff : null; } }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.7: the name was in local time next to the logs' UTC stamps, which tells the
        /// phone's UTC offset): "20261219-130622Z", UTC, for the thread-dump files.
        /// </summary>
        internal static string DumpFileStamp(DateTime utc)
        {
            return utc.ToUniversalTime().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "Z";
        }

        /// <summary>
        /// Build 41 review (the tester's build-40 L2: Mono's dump caught the game thread inside a full CRM apply, and the capture runs
        /// GCs of its own): a thread dump capture, bracketed so an apply it overlaps says "a thread dump ran during it".
        /// </summary>
        internal static void DuringDump(Action capture)
        {
            GameDataHooks.ThreadDumpBegins();
            try
            {
                capture();
            }
            finally
            {
                GameDataHooks.ThreadDumpEnds();
            }
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.3): after a hitch's managed dump that began inside a bot spawn room, whether
        /// Mono's own dump ran inside that room. Build 40 review: measured against Mono's dump's own window (<paramref name="times"/>:
        /// from its request to the poll that saw it complete), not from before the native view to after the extract was written;
        /// null when the capture began outside a room or Mono's dump never ran. <paramref name="roomsEndedBefore"/> is read before
        /// the room flag (a room clears its flag before it counts itself ended).
        /// </summary>
        internal static string HitchDumpRoomLine(bool beganInRoom, int roomsEndedBefore, int roomsEndedAfter, long lastRoomEndedAt, ThreadDump.ManagedDumpTimes times)
        {
            if (!beganInRoom || times == null || !times.Ran) return null;
            int ended = roomsEndedAfter - roomsEndedBefore;
            if (ended <= 0)
            {
                return "the managed dump above ran inside a bot spawn room: its CloseRoom was still running when Mono's dump " +
                       (times.Finished ? "completed" : "was given up (NOT complete)") + "; " + GameBlockPart(times, "shows the room's code if it had managed frames then");
            }
            if (ended > 1)
            {
                return "the managed dump above began in a bot spawn room, and " + ended.ToString(CultureInfo.InvariantCulture) + " rooms ended before its poll " +
                       (times.Finished ? "saw it complete" : "gave up") + " (the last " + Rel(lastRoomEndedAt, times.Started) + " Mono's dump began): the game thread may " +
                       "have left the room's code before Mono's dump reached it";
            }
            if (lastRoomEndedAt > 0 && lastRoomEndedAt < times.Started)
            {
                return "the managed dump above began in a bot spawn room, but the room ended " + Rel(lastRoomEndedAt, times.Started) + " Mono's dump began (during the " +
                       "native view; its 'bots: CloseRoom' line is above): " + GameBlockPart(times, "shows it after the room");
            }
            if (lastRoomEndedAt > times.Ended)
            {
                return "the managed dump above ran inside a bot spawn room: the room ended " + Rel(lastRoomEndedAt, times.Ended) + " Mono's dump's poll " +
                       (times.Finished ? "saw it complete" : "gave up") + " (while the extract was written); " +
                       GameBlockPart(times, "shows the room's code if it had managed frames then");
            }
            return "the managed dump above began in a bot spawn room, and the room ended " + Rel(lastRoomEndedAt, times.Started) + " Mono's dump began and " +
                   Rel(lastRoomEndedAt, times.Ended) + " its poll " + (times.Finished ? "saw it complete" : "gave up") +
                   " (its 'bots: CloseRoom' line is above): the game thread may have left the room's code before Mono's dump reached it";
        }

        /// <summary>
        /// Build 41 (the tester's build-40 report, 6.7: the line said "the game thread's block shows …" while both blocks were
        /// "&lt;unnamed thread&gt;"): "the game thread's block (marked '(the game thread)' above) shows …" when the extract recognised it,
        /// "the game thread's block was not recognised in the extract (see the line above)" when it did not, the old words when not known.
        /// </summary>
        private static string GameBlockPart(ThreadDump.ManagedDumpTimes times, string shows)
        {
            bool? seen = times == null ? null : times.GameThreadRecognised;
            if (seen == true) return "the game thread's block (marked '(the game thread)' above) " + shows;
            if (seen == false) return "the game thread's block was not recognised in the extract (see the line above), so it cannot show the room's code";
            return "the game thread's block " + shows;
        }

        /// <summary>"3.0 ms after" or "2.5 ms before" (<paramref name="at"/> against <paramref name="mark"/>, Stopwatch timestamps).</summary>
        private static string Rel(long at, long mark)
        {
            double ms = (at - mark) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            return Math.Abs(ms).ToString("0.0", CultureInfo.InvariantCulture) + (ms >= 0 ? " ms after" : " ms before");
        }

        /// <summary>"[watchdog] x" → "x": the logger's category says it already.</summary>
        internal static string WithoutTag(string line, string tag)
        {
            return line != null && line.StartsWith(tag, StringComparison.Ordinal) ? line.Substring(tag.Length) : line;
        }

        private void StartDiagnostics(EmbeddedHostOptions options)
        {
            try
            {
                if (!options.Watchdog)
                {
                    watchdogOff = WatchdogOffByHost;
                }
                else if (!Settings.GetBool("diagnostics.watchdog", true))
                {
                    // The owner's build-29 and build-30 logs had no [watchdog] line at all (build 24 still logged "game thread is
                    // tid"): the switch was off, and nothing said so. One line per start, and the status line repeats it.
                    watchdogOff = WatchdogOffBySettings;
                    Logger.For("watchdog").Info(WatchdogOffLine);
                }
                if (options.Watchdog && Settings.GetBool("diagnostics.watchdog", true))
                {
                    Log watchdogLog = Logger.For("watchdog");
                    Func<string, string> javaStacks = null;
                    if (diagnostics != null) javaStacks = diagnostics.JavaStacks;
                    Action<int, string> threadDump = null;
                    Action<int, string> hitchDump = null;
                    Action<int, string> hitchManagedDump = null;
                    int hitchDumps = HitchDumpsFor(Settings, DiagnosticsModeStart > 0);
                    // No in-process thread dump on the .NET Framework CLR ([WH] §4.5): the PC build has only ThreadDumpStub.
                    // Build 33 (issue #21): diagnostics.threadDump covers the STALL dumps only (on by default); the hitch dumps,
                    // which pause the game's threads during the hitch they describe, follow diagnostics.hitchDumps (default 0).
                    if (diagnostics != null && !isWindows)
                    {
                        // Device test 2: the game thread slept in a futex and nothing said where. Managed stacks of every thread
                        // (Mono's own dump) and native stacks of the game thread, into logcat, bootstrap.log and logs/threaddump-*.txt.
                        Log dumpLog = Logger.For("threaddump");
                        string logsDir = Paths.LogsDir;
                        if (Settings.GetBool("diagnostics.threadDump", true))
                        {
                            threadDump = (tid, comm) => DuringDump(() => ThreadDump.Capture(tid, ThreadDump.Related(tid, comm),
                                Path.Combine(logsDir, "threaddump-" + DumpFileStamp(DateTime.UtcNow) + ".txt"),
                                10000, s => dumpLog.Warn(WithoutTag(s, "[threaddump] "))));
                        }
                        // A hitch (build 30) is no problem: the native view only (no Mono managed dump, which suspends every managed
                        // thread and would lengthen the player's hitch; no file, so nothing in Downloads), at INFO.
                        hitchDump = (tid, comm) => DuringDump(() => ThreadDump.Capture(tid, ThreadDump.Related(tid, comm), null, 0,
                            s => dumpLog.Info(WithoutTag(s, "[threaddump] "))));
                        // Build 32: the owner's build-31 log had one managed dump (a STALL's) for 14 hitches, so most hitches were
                        // told apart only by the server's requests. Mono's dump finished within ~55 ms there (it said "after 4 ms": the
                        // time before the last 50 ms poll): the first hitches of a start get
                        // one too (every thread in logs/threaddump-hitch-*.txt; in the log only the threads native code entered,
                        // the game thread among them), at INFO.
                        // Build 40 (the tester's build-39 report, 6.3): a line after the dump says whether it completed inside the bot
                        // spawn room it began in (the build-39 dump completed 3 ms after its room's line, and its extract had no game
                        // thread block); 6.7: the file's name in UTC, as every other time in the logs.
                        hitchManagedDump = (tid, comm) =>
                        {
                            // Build 40 review: the count before the flag (FinishRoom clears the flag, then counts), and the line measured
                            // against Mono's dump's own window.
                            int roomsBefore = GameDataHooks.SpawnRoomsFinished;
                            bool inRoom = GameDataHooks.SpawnRoomActive;
                            var times = new ThreadDump.ManagedDumpTimes();
                            DuringDump(() => ThreadDump.Capture(tid, ThreadDump.Related(tid, comm),
                                Path.Combine(logsDir, "threaddump-hitch-" + DumpFileStamp(DateTime.UtcNow) + ".txt"),
                                3000, s => dumpLog.Info(WithoutTag(s, "[threaddump] ")), ThreadDump.EnteredFromNative, times));
                            string roomLine = HitchDumpRoomLine(inRoom, roomsBefore, GameDataHooks.SpawnRoomsFinished, GameDataHooks.SpawnRoomFinishedAt, times);
                            if (roomLine != null) dumpLog.Info(roomLine);
                        };
                    }
                    string noDumps = isWindows ? "not on PC" : diagnostics == null ? "not on this platform" : null;
                    if (noDumps != null) hitchDumps = 0;
                    HitchDumpsThisStart = hitchDumps;
                    watchdogLog.Info("hitch probe on (HITCH and hitch over lines, a frame-time summary per match); " +
                                     (noDumps != null ? "no hitch dumps (" + noDumps + ")"
                                      : hitchDumps > 0 ? "thread dumps of the first " + (hitchDumps == 1 ? "hitch" : hitchDumps.ToString(CultureInfo.InvariantCulture) + " hitches") + " of this start" +
                                                         (DiagnosticsModeStart > 0 ? " (diagnostics mode)" : " (settings diagnostics.hitchDumps)")
                                      : "no hitch dumps (settings diagnostics.hitchDumps 0)") +
                                     "; stall dumps " + (threadDump != null ? "on" : noDumps ?? "off (settings diagnostics.threadDump false)"));
                    // Stall snapshots at WARN (the page's "recent problems"); the tid and the page's pause/resume at INFO.
                    Watchdog = new GameThreadWatchdog(() => Boot.Describe(), s => watchdogLog.Warn(WithoutTag(s, "[watchdog] ")),
                                                      javaStacks, 1000, null, threadDump)
                    {
                        Notice = s => watchdogLog.Info(WithoutTag(s, "[watchdog] ")),
                        // Build 38: a STALL or HITCH inside a room's bot spawn says so (the spawn speedups' state included).
                        Context = GameDataHooks.SpawnContext,
                        // Build 30: the 1-5 s blocks of the owner's results screen and match start are under the first stall
                        // report; a hitch notice (INFO) says where the game thread is, the first two with the native stacks.
                        // Armed at the first match (the first GS lobbyconfigs request, the automatch's, about 2 s before the GS World:
                        // build 34 keeps it there so the TS's pause save at Play stays armed): the start's loading blocks are only counted.
                        HitchMs = GameThreadWatchdog.DefaultHitchMs,
                        HitchArmed = () => Boot.GsLobbyConfigs > 0,
                        HitchDump = hitchDump,
                        // Build 32: the first hitches after arming (at least 5 s apart) with Mono's managed stacks too, and
                        // one line for each of the first 20 hitches before arming (the boot's had no time in the build-31 log).
                        // Build 33: both only for the first diagnostics.hitchDumps hitches (default 0: none).
                        HitchDumps = hitchDumps,
                        HitchManagedDump = hitchManagedDump,
                        HitchManagedDumps = hitchDumps,
                        EarlyHitchLines = EarlyHitchLinesPerStart,
                        // Build 33: one frame-time histogram per match; build 34: per match period (MatchClock: a match from its
                        // GS World's creation until the player left it, then "after match N"), so the last match gets its line.
                        MatchPeriod = () => MatchClock.Period,
                        // Build 34: the game thread's native name when it has no managed one (/proc, read once; none on PC).
                        NativeThreadName = !isWindows,
                        // Build 34: the thermal status and CPU frequencies, read by the watchdog thread only (Android; null on PC).
                        Device = CreateDeviceMonitor(),
                        // Build 35: a status line (and the logs flushed) at each pause: the app went to the background or the MCVS
                        // Encore page opened. The build-34 log ended 26 s after its last status line, with 2 hitches, a save and a
                        // listener fault in no counter.
                        Paused = StatusAtPause,
                        // Build 38 review: the in-game browser pauses the game's activity (Interrupted is true under the page), so
                        // the background flags are not tracked under the page's lease while it is open.
                        BrowserOpen = () =>
                        {
                            IAdminPlatform admin = adminPlatform;
                            return admin != null && admin.IsInGameBrowserOpen();
                        },
                        // Build 39 (the tester's build-38 log: the page's 45 s lease outlived the page and hid a whole bot spawn and the
                        // first 31 s of a match): the page's lease ends once the game clearly runs again. Android only: on Windows the
                        // page is in the player's browser, the game keeps running and each request of the page renews the lease.
                        PageLeaseReason = AdminHost.PageLeaseReason,
                        EndPageLeaseEarly = !isWindows,
                        // Build 39: the FPS cap in the frame lines (Android; -1 on PC), and the frame samples split by the polls that
                        // saw a game-thread gate wait of 1 ms or more (the device report's item 7: judge a stepGateMode auto A/B).
                        FpsCap = PerformancePrefs.CurrentFpsCap,
                        GateWaitMark = () => GameHooks.GameThreadLongWaits,
                        // Build 39: at most one dump per start for a hitch inside a bot spawn room (the report's item 9).
                        HitchInSpawnRoom = () => GameDataHooks.SpawnRoomActive,
                    };
                    if (extensions != null)
                    {
                        try
                        {
                            Watchdog.Threads = extensions.ThreadSnapshot();
                        }
                        catch (Exception ex)
                        {
                            Log.Warn("the platform's thread snapshot is not available; the watchdog reads /proc", ex);
                        }
                    }
                    Watchdog.Start();
                }
            }
            catch (Exception ex)
            {
                Log.Warn("the game-thread watchdog could not start", ex);
            }
            try
            {
                Boot.StartMonitor();
            }
            catch (Exception)
            {
            }
            try
            {
                if (diagnostics != null) diagnostics.StartBackground(this);
            }
            catch (Exception ex)
            {
                Log.Warn("platform diagnostics could not start", ex);
            }
            if (options.StatusIntervalMs > 0)
            {
                var status = new Thread(() => StatusLoop(options.StatusIntervalMs));
                status.IsBackground = true;
                status.Name = "mcvs-status";
                status.Start();
            }
        }

        /// <summary>Build 35: at most this many pause status lines per process (<see cref="StatusAtPause"/>).</summary>
        public const int PauseStatusLimit = 100;

        private int pauseStatusLines;
        private int pauseStatusWritten;

        /// <summary>Build 35: pause status lines written so far (tests).</summary>
        public int PauseStatusLines { get { return Interlocked.CompareExchange(ref pauseStatusWritten, 0, 0); } }

        /// <summary>
        /// Build 35 (the watchdog's <see cref="GameThreadWatchdog.Paused"/>, on its thread): one status line at the start of a pause
        /// ("the game went to the background", "paused: MCVS Encore page open"), then the log files flushed (at most 1 s), so a
        /// session closed from the background still has its last hitches, saves and faults counted. At most
        /// <see cref="PauseStatusLimit"/> per process. Never throws.
        /// </summary>
        internal void StatusAtPause(string why)
        {
            try
            {
                if (Interlocked.Increment(ref pauseStatusLines) > PauseStatusLimit) return;
                ProbeLaterPatches();
                Logger.For("status").Info(PauseStatusLine(why, DescribeState(true)));
                Interlocked.Increment(ref pauseStatusWritten);
                FlushLogs(1000);
                CopyLogsSoon();   // build 38: the copy in Download/ too (off this watchdog's thread)
            }
            catch (Exception)
            {
            }
        }

        /// <summary>"at a pause (the game went to the background): boot: ...; watchdog: ..." (the state on one line).</summary>
        internal static string PauseStatusLine(string why, string state)
        {
            return "at a pause (" + (string.IsNullOrEmpty(why) ? "?" : why) + "): " + (state ?? "").TrimEnd('\n').Replace("\n", "; ");
        }

        /// <summary>Build 35: at most this many tries of the patch witnesses line (<see cref="ProbeLaterPatches"/>, one per status line).</summary>
        public const int WitnessTries = 10;

        private readonly object witnessLock = new object();
        private int witnessTries;
        private bool witnessesDone;

        /// <summary>
        /// Build 35 (the status thread before each status line, and each pause): one "patch witnesses: ..." line (the patches no boot
        /// line names: botmove, crmtables, jsonnorm, templates, gsautosave, fastsave, botspawn), written once every assembly they live
        /// in is loaded (Gameloft.OnlinePlatform loads with the first profile), or with what is known at the
        /// <see cref="WitnessTries"/>th try. INFO; on PC a WARN when a patch install.json lists has no class (the 'patches:' line's
        /// NOT ACTIVE check is unchanged). Returns the line once written, else null. Never throws.
        /// </summary>
        internal string ProbeLaterPatches()
        {
            try
            {
                lock (witnessLock)
                {
                    if (witnessesDone) return null;
                    int n = ++witnessTries;
                    ICollection<string> applied = isWindows && Paths != null ? GamePatchProbe.AppliedPatches(Paths.GameRoot) : null;
                    bool complete, problem;
                    string line = GamePatchProbe.DescribeWitnesses(AppDomain.CurrentDomain.GetAssemblies(), applied, out complete, out problem);
                    if (!complete && n < WitnessTries) return null;
                    witnessesDone = true;
                    if (!complete) line += " (written at try " + n.ToString(CultureInfo.InvariantCulture) + ", with what is loaded)";
                    if (problem) Log.Warn(line + ": a patch install.json lists is missing from its DLL");
                    else Log.Info(line);
                    return line;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Build 39: after the first 10 minutes, outside a match and the diagnostics mode, a status line this often.</summary>
        public const int QuietStatusIntervalMs = 10 * 60 * 1000;

        /// <summary>
        /// The status line every <paramref name="intervalMs"/> during the first 10 minutes; after that every interval during a match
        /// or in the diagnostics mode, otherwise every <see cref="QuietStatusIntervalMs"/>. Build 39 (the device report's 3.5 item 3:
        /// a match that began after the first 10 minutes had no status line at all, and the one before it lost its last minute).
        /// </summary>
        private void StatusLoop(int intervalMs)
        {
            Log status = Logger.For("status");
            int started = Environment.TickCount;
            int last = started;
            bool wasMatch = false;
            while (true)
            {
                try
                {
                    Thread.Sleep(intervalMs);
                    int now = Environment.TickCount;
                    bool inMatch = MatchClock.IsMatch(MatchClock.Period);
                    bool matchEnded = wasMatch && !inMatch;
                    wasMatch = inMatch;
                    GameThreadWatchdog watchdog = Watchdog;
                    bool background = watchdog != null && watchdog.InBackgroundOrPaused;
                    if (!StatusDue(unchecked(now - started), unchecked(now - last), intervalMs, inMatch, matchEnded, DiagnosticsModeStart > 0, background))
                        continue;
                    last = now;
                    ProbeLaterPatches();
                    status.Info(DescribeState(true).Replace("\n", "; "));
                }
                catch (Exception)
                {
                    try { Thread.Sleep(60000); } catch (Exception) { }
                }
            }
        }

        /// <summary>
        /// Build 39: whether the status loop writes a line now: always in the first 10 minutes and during a match (every interval);
        /// otherwise once <see cref="QuietStatusIntervalMs"/> has passed since the last line. Review fixes: also at the first tick after
        /// a match ended (<paramref name="matchEnded"/>: the match's last part is not left in a window that closes up to 10 minutes
        /// later), and the diagnostics mode's every interval only while the game is in the foreground (<paramref name="background"/>:
        /// in the background or paused, the 10-minute cadence; the log stays small).
        /// </summary>
        internal static bool StatusDue(int sinceStartMs, int sinceLastMs, int intervalMs, bool inMatch, bool matchEnded, bool diagnosticsMode, bool background)
        {
            if (sinceStartMs < QuietStatusIntervalMs || inMatch || matchEnded || (diagnosticsMode && !background)) return true;
            return sinceLastMs >= QuietStatusIntervalMs - intervalMs / 2;
        }

        /// <summary>
        /// Adds this host's keys to settings.json so players can find them (existing values are kept). Only the keys the platform
        /// has a use for (docs/design/pc-port.md §6.2): install.* for an installer platform, notifications.* for a notification
        /// platform, hd.* and the phone's log copy and thread dump not on PC, embedded.physics.keepPhysicsLayer only on PC.
        /// </summary>
        private void AddEmbeddedDefaults(IEmbeddedPlatform platform)
        {
            bool android = platformName == "android";
            bool changed = false;
            if (Settings.Get("embedded.manageArgs") == null)
            {
                Settings.Set("embedded.manageArgs", true);
                changed = true;
            }
            if (Settings.Get("embedded.lanAdvertiseHost") == null)
            {
                Settings.Set("embedded.lanAdvertiseHost", "");
                changed = true;
            }
            // Device test 1: the native online SDK (GaiaInit) stays off unless the player turns it back on.
            if (Settings.Get("embedded.nativeOnlineSdk") == null)
            {
                Settings.Set("embedded.nativeOnlineSdk", false);
                changed = true;
            }
            if (Settings.Get("gameLog") == null)
            {
                Settings.Set("gameLog.levels", "error warning");
                // Profile Debug entries dump whole profile documents (up to 1.4 MB) through the game's logcat writer on the game
                // thread; server.log has every request body anyway.
                Settings.Set("gameLog.mute", "profile:debug");
                Settings.Set("gameLog.file", true);
                changed = true;
            }
            if (Settings.Get("diagnostics") == null)
            {
                Settings.Set("diagnostics.watchdog", true);
                if (android) Settings.Set("diagnostics.publicLogCopy", true);
                changed = true;
            }
            // Keys added after the first device builds: added one by one, so an existing settings.json gets them too.
            if (android) changed |= AddDefault("diagnostics.threadDump", true);
            // Build 33 (issue #21): hitch dumps are opt-in, and the diagnostics mode turns them on for a few starts.
            if (android) changed |= AddDefault(SettingsSchema.HitchDumpsKey, 0L);
            changed |= AddDefault(Settings.DiagnosticsModeKey, false);
            changed |= AddDefault("logging.keepStarts", (long)LogRetention.DefaultKeepStarts);
            changed |= AddDefault("embedded.physics.serverMultithreaded", false);
            changed |= AddDefault("embedded.physics.clientMultithreaded", true);
            changed |= AddDefault("embedded.physics.stepGate", true);
            // Build 33 (issue #21): always / auto / off; always is the device-test-2 gate, unchanged.
            changed |= AddDefault(GameHooks.StepGateModeKey, GameHooks.StepGateAlways);
            changed |= AddDefault("embedded.physics.stepGateTimeoutMs", GameHooks.DefaultStepGateTimeoutMs);
            // Build 27 (patch 'botmove'): both platforms; inert without the patch (not in the default APK).
            changed |= AddDefault("embedded.bots.moveFromRest", true);
            // Build 33 (patch 'gsautosave', issue #21): both platforms; false leaves out the GS World's autosave during a match.
            changed |= AddDefault(GameDataHooks.GsMatchAutoSaveKey, false);
            // Build 34 (patch 'fastsave', issue #21): both platforms; true lets a save skip the needless normalize and log encodes.
            changed |= AddDefault(GameDataHooks.FastSaveKey, true);
            // Build 35 (patch 'botspawn'): both platforms; true lets the bots of one room share one read of the human's profile text.
            changed |= AddDefault(GameDataHooks.FastSpawnKey, true);
            // Build 36 part 1 (patch 'botmercs'): both platforms; different operators per bot, a rare budgeted duplicate, the data line.
            changed |= AddDefault(BotMercHooks.DistinctKey, true);
            changed |= AddDefault(BotMercHooks.AvoidPlayerKey, true);
            changed |= AddDefault(BotMercHooks.DuplicateChanceKey, BotMercHooks.DefaultDuplicateChance);
            // Build 38: the bot data line is off by default (the owner's build-37 log showed the corrected component check; it cost
            // about 30 ms inside the hitch after every start's first bot spawn). Builds 36 and 37 wrote true into every settings.json
            // with this default, so a stored true without the marker is turned off once; turned on again (Developer) it stays on.
            changed |= AddDefault(BotMercHooks.DiagnosticsKey, false);
            if (Settings.Get(BotMercHooks.DiagnosticsVersionKey) == null)
            {
                if (Settings.Get(BotMercHooks.DiagnosticsKey) is bool on && on)
                {
                    Settings.Set(BotMercHooks.DiagnosticsKey, false);
                    Log.Info("settings: " + BotMercHooks.DiagnosticsKey + " turned off once (build 38: the bot data line is off by default; builds 36 " +
                             "and 37 stored true). Turn Developer, 'Bot data line in the log' on again to keep it.");
                }
                Settings.Set(BotMercHooks.DiagnosticsVersionKey, BotMercHooks.DiagnosticsVersion);
                changed = true;
            }
            // Build 36 part 2 (patch 'botpersona'): both platforms; personalities with the aim at each team's average, no bodyguard.
            changed |= AddDefault(BotPersonaHooks.PersonalitiesKey, true);
            changed |= AddDefault(BotPersonaHooks.JitterKey, BotPersonaHooks.DefaultJitter);
            changed |= AddDefault(BotPersonaHooks.BodyguardKey, false);
            // Build 36 part 3 (patch 'botemotes'): both platforms; emotes at the normal level (BotEmoteHooks.DefaultLevel), no probe.
            changed |= AddDefault(BotEmoteHooks.LevelKey, BotEmoteHooks.DefaultLevel);
            changed |= AddDefault(BotEmoteHooks.ProbeKey, false);
            // Build 36 part 4 (patch 'botloadout'): both platforms; generated profiles (self-checked per room), skin variety on, weapon
            // variety off, the cheap unlock on.
            changed |= AddDefault(BotLoadoutHooks.GeneratedKey, true);
            changed |= AddDefault(BotLoadoutHooks.VarietyKey, true);
            changed |= AddDefault(BotLoadoutHooks.WeaponVarietyKey, false);
            changed |= AddDefault(BotLoadoutHooks.CheapUnlockKey, true);
            // Build 39 (patch 'crmtables'): both platforms; two A/B settings, off in build 39. Build 40 (the owner: "On for Android
            // only", after a tester's build-39 A/B on a phone): the schema's platform default, true on Android, false on PC and the
            // test hosts. Build 39 wrote false into every settings.json, so on Android a stored false without the marker is turned on
            // once (the owner's build-38 precedent, dataDiagnostics); turned off again on the page it stays off. PC: no migration.
            changed |= AddDefault(GameDataHooks.CrmBatchKey, SettingsSchema.DefaultFor(SettingsSchema.CrmBatchNewDatabaseKey, platformName));
            changed |= AddDefault(GameDataHooks.CrmIndexedKey, SettingsSchema.DefaultFor(SettingsSchema.CrmIndexedApplyKey, platformName));
            if (android) changed |= TurnOnCrmSpeedupsOnce();
            // Build 26: false pins settings.port (no fallback to another port when it is busy at start; docs/design/port-fallback.md).
            changed |= AddDefault("embedded.portFallback", true);
#if !MCVS_WINDOWS
            if (platform is IInstallerPlatform)
            {
                changed |= AddDefault("install.manageInstaller", true);
                changed |= AddDefault("install.suppressUpdateCheck", true);
                changed |= AddDefault("install.rebuildIndex", true);
                changed |= AddDefault("install.verifyRestoredData", true);
                changed |= AddDefault("install.monitorInstaller", true);
            }
#endif
            changed |= AddDefault("graphics.profile", GameOptionsProfile.Auto);
            changed |= AddDefault("graphics.fullProfile", false);
#if !MCVS_WINDOWS
            if (!isWindows) changed |= AddDefault("hd.enabled", true);
#endif
            if (platform is INotificationPlatform)
            {
                changed |= AddDefault(NotificationPermission.RequestKey, true);
                changed |= AddDefault(NotificationPermission.RequestedAtKey, "");
            }
            if (isWindows) changed |= AddDefault("embedded.physics.keepPhysicsLayer", true);
            // Build 27 (patch 'fpslimit', PC only): "game" keeps the in-game FPS LIMIT; the settings page offers 30 to 240 and unlimited.
            if (isWindows) changed |= AddDefault(PcFrameRate.SettingsKey, PcFrameRate.Game);
            if (!changed) return;
            if (Settings.IsFallback)
            {
                // The player's settings.json has a syntax error (or cannot be read): the defaults are only in memory and
                // the file must stay exactly as it is, so the player can fix it.
                Log.Warn(Paths.SettingsFile + " could not be read: running with the default settings and leaving the file unchanged");
                return;
            }
            try
            {
                Settings.Save();
            }
            catch (Exception ex)
            {
                Log.Warn("cannot save " + Paths.SettingsFile, ex);
            }
        }

        /// <summary>
        /// Build 41 (the tester's build-40 report, 6.11: the line did not say whether a value was stored or the default): "; stored:
        /// batchNewDatabase true (the platform default), indexedApply false (not the platform default, true)", or "not stored (the
        /// platform default)" for a key settings.json does not have.
        /// </summary>
        private string CrmStoredPart(bool batch, bool index, bool defaultOn)
        {
            return "; stored: " + CrmStored(GameDataHooks.CrmBatchKey, "batchNewDatabase", batch, defaultOn) + ", " +
                   CrmStored(GameDataHooks.CrmIndexedKey, "indexedApply", index, defaultOn);
        }

        private string CrmStored(string key, string name, bool value, bool defaultOn)
        {
            object stored = Settings.Get(key);
            if (stored == null) return name + " not stored (the platform default, " + (defaultOn ? "true" : "false") + ")";
            if (!(stored is bool)) return name + " " + (value ? "true" : "false") + " (stored as a value that is not true or false, read as " + (value ? "true" : "false") + ")";
            return name + " " + (value ? "true" : "false") + (value == defaultOn ? " (the platform default)" : " (not the platform default, " + (defaultOn ? "true" : "false") + ")");
        }

        /// <summary>
        /// Build 40, Android: a stored <c>false</c> of <see cref="GameDataHooks.CrmBatchKey"/> or <see cref="GameDataHooks.CrmIndexedKey"/>
        /// without the marker <see cref="GameDataHooks.CrmDefaultsVersionKey"/> (build 39 wrote false with its default) is turned on
        /// once, with one line; the marker is then written, so a later false (turned off on the page) stays. A stored true, a
        /// value that is not a bool, or the marker: unchanged. True when settings changed.
        /// </summary>
        private bool TurnOnCrmSpeedupsOnce()
        {
            if (Settings.Get(GameDataHooks.CrmDefaultsVersionKey) != null) return false;
            var turned = new List<string>();
            foreach (string key in new[] { GameDataHooks.CrmBatchKey, GameDataHooks.CrmIndexedKey })
            {
                if (Settings.Get(key) is bool on && !on)
                {
                    Settings.Set(key, true);
                    turned.Add(key);
                }
            }
            if (turned.Count > 0)
            {
                Log.Info("settings: " + string.Join(" and ", turned.ToArray()) + " turned on once (build 40: on by default on Android, the owner's " +
                         "decision after a tester's build-39 comparison on a phone; an earlier build stored false with its default). To keep " +
                         (turned.Count == 1 ? "it" : "them") + " off, turn " + (turned.Count == 1 ? "it" : "them") +
                         " off again in Settings, Bot behaviour, Match loading: that stays.");
            }
            Settings.Set(GameDataHooks.CrmDefaultsVersionKey, GameDataHooks.CrmDefaultsVersion);
            return true;
        }

        private bool AddDefault(string key, object value)
        {
            if (Settings.Get(key) != null) return false;
            Settings.Set(key, value);
            return true;
        }

        /// <summary>The current args.txt, or null when it does not exist or cannot be read (logged).</summary>
        private byte[] ReadArgsFile()
        {
            try
            {
                string path = Paths.ArgsFile;
                return File.Exists(path) ? File.ReadAllBytes(path) : null;
            }
            catch (Exception ex)
            {
                Log.Warn("cannot read " + Paths.ArgsFile, ex);
                return null;
            }
        }

        /// <summary>Writes the managed block; returns the file as the game will read it.</summary>
        private byte[] WriteArgs(int port, int finderPort, byte[] existing)
        {
            string path = Paths.ArgsFile;
            DeviceId = DeviceIdentity.LoadOrCreate(Paths.DataDir, ArgsFile.ReadManagedValue(existing, "DeviceId"), Log);
            List<ArgEntry> managed = ManagedArgs.Build(Settings, DeviceId, port, finderPort, Log);
            ArgsMergeResult result = ArgsFile.Merge(existing, managed);
            Args = result;
            foreach (string warning in result.Warnings) Log.Warn("args.txt: " + warning);
            foreach (string key in result.OverriddenKeys)
            {
                Log.Warn("args.txt: -" + key + " is set outside the managed block; the player's value is used");
            }
            if (!result.Changed)
            {
                Log.Info("args.txt is up to date (" + path + ")");
                return result.Content;
            }
            AtomicFile.WriteAllBytes(path, result.Content);
            var written = new List<string>();
            foreach (var entry in result.Written) written.Add(entry.ToString());
            Log.Info("args.txt updated (" + path + "): " + string.Join(" ", written.ToArray()));
            Boot.Mark("args.txt updated: the native engine reads it at " + argsReader);
            return result.Content;
        }

        private void RunServer(EmbeddedHostOptions options, int port, PortReservation reservation, bool tookOver = false)
        {
            Socket listener = reservation == null ? null : reservation.Listener;
            try
            {
                var serverOptions = new ServerOptions
                {
                    DataDir = Paths.DataDir,
                    DataPackDir = Paths.DataPackDir,
                    // The configured port: settings.port stays what the player set; the reserved socket carries the bound one.
                    Port = port,
                    Listener = listener,
                    PortNote = reservation != null && reservation.Outcome == PortOutcome.Fallback ? "settings port " + port + " was busy at start" : null,
                    // The bootstrap logger's system sink would duplicate lines: the server gets its own.
                    ConsoleLog = false,
                    FileLog = true,
                    BootTrace = Boot,
                    FileLogOptions = LogFileOptions(),
                    ClientCapabilities = WatchPatches(!tookOver).Target,
                    // Build 33: the diagnostics mode records the request and response bodies without changing logging.fileLevel.
                    FileLevelAtLeast = DiagnosticsModeStart > 0 ? LogLevel.Debug : (LogLevel?)null,
                };
                // LAN is not supported on PC: the server's own copy of the settings too (never saved).
                if (isWindows) serverOptions.LanMode = false;
                // Sinks are thread-safe, so the server shares the platform sink (logcat) with the bootstrap logger.
                if (systemSink != null) serverOptions.ExtraSinks.Add(systemSink);
                string bind = BindAddress(options);
                if (bind != null) serverOptions.Bind = bind;
                if (options.RegisterServices != null) serverOptions.RegisterServices = options.RegisterServices;

                McvsServer created = McvsServer.Create(serverOptions);
                if (reservation != null) reservation.Adopted();   // the server closes it from here on, even if Start never runs
                StartLogCleanup(created);
                AdminHost admin = CreateAdminHost(created);
                WatchFrameRateSetting(created, admin);
                // A reserved socket cannot be busy: one Start. Otherwise (pinned port, or nothing could be bound) the build-25 retries.
                int attempts = listener != null || options.StartAttempts < 1 ? 1 : options.StartAttempts;
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        created.Start();
                        server = created;
                        // The game's hooks (Settings › Account button, inbox marker) work from here on.
                        if (admin != null) AdminHooks.Host = admin;
                        if (admin != null) Admin.SettingsMenu.UiNatives.Start(admin);
                        StartNotificationPrompt(created, admin);
                        StartMarker.Write(StartMarkerPath, created.Port, StartMarker.Running, DateTime.UtcNow);
                        Log.Info("offline server running at " + created.Context.BaseUrl);
                        Boot.Mark("offline server listening at " + created.Context.BaseUrl);
                        return;
                    }
                    catch (SocketException ex)
                    {
                        if (attempt >= attempts)
                        {
                            serverError = ex;
                            StartMarker.Write(StartMarkerPath, port, StartMarker.Stopped, DateTime.UtcNow);
                            Log.Error("cannot listen on port " + port + " after " + attempt + " attempts (" + ex.Message + "). " + portInUseHint);
                            created.Dispose();
                            return;
                        }
                        Log.Warn("port " + port + " is busy (" + ex.Message + "); retrying in " + options.RetryDelayMs + " ms");
                        Thread.Sleep(options.RetryDelayMs);
                    }
                }
            }
            catch (Exception ex)
            {
                serverError = ex;
                if (reservation != null) reservation.Release();   // not adopted: McvsServer.Create failed
                StartMarker.Write(StartMarkerPath, port, StartMarker.Stopped, DateTime.UtcNow);
                try
                {
                    Log.Error("the offline server failed to start", ex);
                }
                catch (Exception)
                {
                }
                StartLogCleanup(null);   // without the server's files (once: a second call does nothing)
            }
            finally
            {
                serverReady.Set();
            }
        }

        /// <summary>
        /// The log retention's thread, once every log file of this start has its SafeLogFile (bootstrap.log, game.log, and the
        /// server's server.log and unknown-endpoints.jsonl): a family without one is not written by this process. Never throws.
        /// </summary>
        private void StartLogCleanup(McvsServer created)
        {
            try
            {
                LogRetention retention = Retention;
                if (retention == null) return;
                var owners = new List<SafeLogFile>();
                if (bootstrapSink != null) owners.Add(bootstrapSink.File);
                if (gameLogFile != null) owners.Add(gameLogFile);
                if (created != null) owners.AddRange(created.OpenLogFiles());
                retention.StartCleanup(owners, fallbackLogDir, Logger.For("logs"));
            }
            catch (Exception ex)
            {
                try { Log.Warn("the log cleanup could not start", ex); } catch (Exception) { }
            }
        }

        /// <summary>
        /// The client's patches for the server (ServerOptions.ClientCapabilities): probed now, and on PC again when Game loads (the
        /// bootstrap runs before it there), with the "[boot] assemblies:" and "[boot] patches:" lines.
        /// </summary>
        private PatchWatcher WatchPatches(bool onlyClient)
        {
            Func<Action<System.Reflection.Assembly>, Action> watchLoads = null;
            if (extensions != null) watchLoads = extensions.WatchAssemblyLoads;
            // The game runs in this process and is the only client of this server: a profile lock its stored profile held before
            // this server's first request is stale. Not for a server that took the port over from another copy's (onlyClient
            // false): until then this game used that server and may hold a live lock of its own, and the other copy may be back.
            var capabilities = new ClientCapabilities { InProcessClient = onlyClient };
            PatchWatcher watcher = GamePatchProbe.Watch(capabilities, Logger.For("game"), watchLoads, isWindows ? Boot : null, Paths.GameRoot);
            Patches = watcher;
            return watcher;
        }

        /// <summary>The address the server listens on: EmbeddedHostOptions.Bind (tests), every interface in LAN mode, else null (settings.bind).</summary>
        private string BindAddress(EmbeddedHostOptions options)
        {
            if (!string.IsNullOrEmpty(options.Bind)) return options.Bind;
            if (Settings.LanMode && IsLoopbackBind(Settings.Bind)) return "0.0.0.0";
            return null;
        }

        /// <summary>
        /// The port fallback (docs/design/port-fallback.md), before args.txt is written: binds the configured port, or decides what
        /// to do when it is busy, with one log line that says why. Null when the bind address itself is unusable (the server
        /// thread then reports it). Never throws.
        /// </summary>
        private PortReservation ReservePort(EmbeddedHostOptions options, int port)
        {
            PortReservation r;
            bool fallback = Settings.GetBool("embedded.portFallback", true);
            try
            {
                IPAddress address = McvsServer.ParseBind(BindAddress(options) ?? Settings.Bind);
                reservedAddress = address;
                string marker = StartMarkerPath;
                r = PortReservation.Reserve(address, port, fallback, options.Listen, options.ProbePort, m => Log.Warn(m),
                                            p => StartMarker.IsStarting(marker, p, DateTime.UtcNow));
            }
            catch (Exception ex)
            {
                Log.Warn("the server port could not be reserved before args.txt (" + ex.Message + "); the server thread binds port " + port + " itself");
                return null;
            }
            string url = ManagedArgs.EnvironmentSwitcherUrl(r.Port);
            // This start's server is being built on the reserved socket: a second copy started now waits for it (StartMarker).
            if (r.Listener != null) StartMarker.Write(StartMarkerPath, r.Port, StartMarker.Starting, DateTime.UtcNow);
            switch (r.Outcome)
            {
                case PortOutcome.Deferred:
                    string line = r.Reason + ": the game uses it at " + url + " (a standalone server through adb reverse, or another copy of the game); " +
                                  "this game's own server stays off, so its settings page is that server's";
                    if (IsOwnData(r.Holder))
                    {
                        // The likeliest deferral to end badly: the other copy may be quit at any time. WatchDeferredPort takes over then.
                        Log.Warn(line + ". It uses this game's own data folder: another copy of the game is still running; quit it before playing " +
                                 "(when its server stops, this game's own server takes port " + port + " over)");
                    }
                    else
                    {
                        Log.Info(line);
                    }
                    Boot.Mark("offline server: the MCVS Encore server already answering on port " + port + " is used");
                    break;
                case PortOutcome.Fallback:
                    Log.Warn(r.Reason + "; this start uses port " + r.Port + ": args.txt, the eve URLs, the settings page and the geo lookup follow it; " +
                             "settings.json keeps " + port + " and the next start tries it first" + (isWindows ? "" : " (a phone restart frees it)"));
                    Boot.Mark("port fallback: " + port + " busy, the offline server listens on " + r.Port);
                    if (Settings.LanMode)
                        Log.Warn("LAN guests must use -EnvironmentSwitcherUrl http://<this device's address>:" + r.Port + "/ for this start, not port " + port);
                    if (!string.IsNullOrEmpty(Settings.PublicUrl))
                        Log.Warn("settings publicUrl " + Settings.PublicUrl + " is what the server hands out, not the bound port " + r.Port);
                    break;
                case PortOutcome.Failed:
                    if (!fallback && r.Reason != null)
                        Log.Warn(r.Reason + "; embedded.portFallback is false, so the server keeps trying port " + port + " (args.txt names it)");
                    else
                        Log.Error("no port could be reserved for the offline server (" + (r.BindError == null ? "?" : r.BindError.Message) +
                                  "); the server thread tries port " + port + " again");
                    break;
            }
            return r;
        }

        /// <summary>True when the answering server uses this game's own McvsOffline folder (another copy of the game).</summary>
        private bool IsOwnData(PortHolder holder)
        {
            try
            {
                if (holder == null || string.IsNullOrEmpty(holder.DataDir)) return false;
                StringComparison cmp = isWindows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                string theirs = Path.GetFullPath(holder.DataDir).TrimEnd(Path.DirectorySeparatorChar);
                string ours = Path.GetFullPath(Paths.DataDir).TrimEnd(Path.DirectorySeparatorChar);
                return string.Equals(theirs, ours, cmp);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>logs/server-start.txt (<see cref="StartMarker"/>).</summary>
        private string StartMarkerPath
        {
            get { return Paths == null ? null : Path.Combine(Paths.LogsDir, StartMarker.FileName); }
        }

        /// <summary>
        /// Deferring to another copy of the game's server on this data folder: a background thread tries to bind the configured
        /// port every <see cref="EmbeddedHostOptions.PortWatchIntervalMs"/>. The bind only succeeds once that server has let the
        /// port go (never two listeners), and then this game's own server starts on it: port and args.txt are unchanged, so the
        /// game's next requests reach it. Never throws.
        /// </summary>
        private void WatchDeferredPort(EmbeddedHostOptions options, int port, PortReservation reservation)
        {
            IPAddress address = reservedAddress;
            if (address == null) return;
            Func<IPAddress, int, Action<string>, Socket> listen = options.Listen ?? ((a, p, w) => HttpServer.Listen(a, p, w));
            int interval = options.PortWatchIntervalMs > 0 ? options.PortWatchIntervalMs : 2000;
            try
            {
                portWatching = true;
                var thread = new Thread(() =>
                {
                    try
                    {
                        while (!portWatchStop.WaitOne(interval))
                        {
                            Socket socket;
                            try
                            {
                                socket = listen(address, port, null);
                            }
                            catch (SocketException)
                            {
                                continue;   // still held: the other server is up
                            }
                            if (portWatchStop.WaitOne(0))
                            {
                                try { socket.Close(); } catch (Exception) { }
                                return;
                            }
                            reservation.TakeOver(socket);
                            Log.Warn("the MCVS Encore server of the other copy of the game (port " + port + ", this game's data folder) has stopped; " +
                                     "this game's own server takes port " + port + " over, and the game's next requests reach it");
                            Boot.Mark("offline server: took port " + port + " over after the other copy's server stopped");
                            portWatching = false;
                            RunServer(options, port, reservation, true);
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        try { Log.Warn("the port watch stopped", ex); } catch (Exception) { }
                    }
                    finally
                    {
                        portWatching = false;
                    }
                });
                thread.IsBackground = true;
                thread.Name = "mcvs-port-watch";
                thread.Start();
            }
            catch (Exception ex)
            {
                portWatching = false;
                Log.Warn("the port watch could not start", ex);
            }
        }

        /// <summary>Stops the port watch of a deferring start (tests).</summary>
        internal void StopPortWatch()
        {
            portWatchStop.Set();
        }

        /// <summary>
        /// The Finder port for the 'finderport' hook. A LAN guest (args.txt sets -RemoteIp; the 'lan' patch points
        /// ClientSettings.LocalAnubisFinderHost at the host) contacts the host's Finder with the same property, so a move of its own
        /// Finder must not move the port it asks the host on: the unmoved port then (the player's -LocalAnubisFinderPort still wins).
        /// </summary>
        private int ChooseClientFinderPort(byte[] existingArgs)
        {
            if (!finderMoved) return FinderPort;
            try
            {
                string remoteIp = ArgsFile.ReadEffectiveValue(existingArgs, "RemoteIp");
                if (string.IsNullOrEmpty(remoteIp) || remoteIp.Trim().Length == 0) return FinderPort;
                Log.Info("LAN guest (-RemoteIp " + remoteIp.Trim() + "): this device's own LocalAnubis Finder uses " + FinderPort +
                         ", the client still looks for the host's Finder on " + finderPreferred);
                return finderPreferred;
            }
            catch (Exception)
            {
                return FinderPort;
            }
        }

        /// <summary>
        /// The LocalAnubis Finder's port for this start: the player's -LocalAnubisFinderPort when args.txt sets one, else 51750, or
        /// the next free port when that is busy (only when args.txt is managed: the managed block carries the moved port).
        /// </summary>
        private int ChooseFinderPort(EmbeddedHostOptions options, bool manageArgs, byte[] existingArgs)
        {
            int preferred = options.FinderPort ?? PortHooks.DefaultFinderPort;
            finderPreferred = preferred;
            finderMoved = false;
            try
            {
                string user = manageArgs ? ArgsFile.ReadUserValue(existingArgs, "LocalAnubisFinderPort")
                                         : ArgsFile.ReadEffectiveValue(existingArgs, "LocalAnubisFinderPort");
                if (user != null)
                {
                    int value;
                    if (!int.TryParse(user, NumberStyles.None, CultureInfo.InvariantCulture, out value) || value < 1 || value > 65535) return 0;
                    if (!FinderPortCheck.IsFree(value))
                    {
                        Log.Error("args.txt sets -LocalAnubisFinderPort " + value + ", and that port is busy: the game's LocalAnubis Finder cannot start " +
                                  "(the main menu does not load); remove the line so the host can pick a free port");
                    }
                    return value;
                }
                if (!manageArgs) return preferred;
                int chosen = FinderPortCheck.Choose(preferred, null);
                if (chosen != preferred)
                {
                    Log.Warn("the LocalAnubis Finder port " + preferred + " is busy (a frozen earlier copy of the game?); this start uses " + chosen +
                             " (-LocalAnubisFinderPort in args.txt; the patched client follows it)");
                    Boot.Mark("port fallback: LocalAnubis Finder " + preferred + " busy, the game uses " + chosen);
                    finderMoved = true;
                    if (Settings.LanMode)
                        Log.Warn("LAN guests look for this host's LocalAnubis Finder on " + preferred + ": for this start they need -LocalAnubisFinderPort " +
                                 chosen + " in their own args.txt (it moves their own Finder too), or quick launch against this host fails");
                }
                return chosen;
            }
            catch (Exception ex)
            {
                Log.Warn("the LocalAnubis Finder port could not be checked", ex);
                return preferred;
            }
        }

        /// <summary>After a port fallback: an ERROR when args.txt still sends the game elsewhere (the player's own line, or unmanaged).</summary>
        private void CheckGameFollowsPort(bool manageArgs, byte[] gameArgs)
        {
            PortReservation r = PortReservation;
            if (r == null || r.Outcome != PortOutcome.Fallback) return;
            try
            {
                string expected = ManagedArgs.EnvironmentSwitcherUrl(r.Port);
                string actual = ArgsFile.ReadEffectiveValue(gameArgs, "EnvironmentSwitcherUrl");
                if (string.Equals(actual, expected, StringComparison.Ordinal)) return;
                string where = manageArgs ? " (set outside the managed block)" : " (embedded.manageArgs is false)";
                if (actual != null && !NamesLoopbackPort(actual, r.ConfiguredPort))
                {
                    // A server the player chose on purpose (a LAN host, a PC server): the game reaches it, whatever this device's port.
                    Log.Warn("port fallback: the game uses -EnvironmentSwitcherUrl " + actual + " from args.txt" + where + ", not this device's server (port " +
                             r.Port + "); fine when that is the server you mean (a LAN host, a PC server), otherwise remove the line");
                    return;
                }
                Log.Error("port fallback: the game will use -EnvironmentSwitcherUrl " + (actual ?? "(none)") + " from args.txt" + where + ", not this start's server at " +
                          expected + ": it will not reach its server" + (actual == null ? "" : " (the busy port, unless a server you start yourself answers there, " +
                                                                                            "e.g. a standalone through adb reverse)") +
                          "; remove that line (or point it at this URL)");
            }
            catch (Exception ex)
            {
                Log.Warn("args.txt could not be checked after the port fallback", ex);
            }
        }

        /// <summary>True when <paramref name="url"/> is http://127.0.0.1, localhost or [::1] on <paramref name="port"/>: the busy port.</summary>
        internal static bool NamesLoopbackPort(string url, int port)
        {
            Uri uri;
            if (url == null || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri)) return false;
            string host = uri.Host.ToLowerInvariant();
            bool loopback = host == "127.0.0.1" || host == "localhost" || host == "[::1]" || host == "::1";
            return loopback && uri.Port == port;
        }

        private static bool IsLoopbackBind(string bind)
        {
            string b = (bind ?? "").Trim();
            return b.Length == 0 || b == "127.0.0.1" || b == "localhost" || b == "::1";
        }
    }
}
