// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLL and into the net8 tests.
using System;
using System.Collections.Generic;
using System.IO;
using McvsOffline.Server.Core;
using McvsOffline.Server.Services.Admin;

namespace McvsOffline.Embedded
{
    /// <summary>The few things <see cref="EmbeddedHost"/> needs from the device.</summary>
    public interface IEmbeddedPlatform
    {
        /// <summary>Short name for the log and the settings page ("android", "windows", "directory").</summary>
        string Name { get; }

        /// <summary>
        /// The game root: the directory the native engine resolves as GlfRootPath, where Data/ and args.txt live.
        /// Throws when it cannot be determined.
        /// </summary>
        string ResolveGameRoot(Log log);

        /// <summary>A sink for the platform's system log (logcat on Android), or null.</summary>
        LogSink CreateSystemLogSink(LogLevel minLevel);

        /// <summary>
        /// The game method that started the host, for the boot trace: "NicePlaySDKDLL.OnInitialize" (Android),
        /// "EngineBridge.Class1.Start" (Windows), "test host".
        /// </summary>
        string EntryPoint { get; }

        /// <summary>Where the native engine reads args.txt: "JNIBridge.NativeInit" (Android), "MainLoop_Start" (Windows), "nobody".</summary>
        string ArgsReader { get; }

        /// <summary>
        /// One sentence appended to the error when the server cannot bind its port after every retry: only when the port
        /// fallback is off (embedded.portFallback false) or no port at all could be bound (Android: another app, a phone restart
        /// frees it; Windows: another program or a reserved port range).
        /// </summary>
        string PortInUseHint { get; }
    }

    /// <summary>
    /// Optional platform diagnostics (Android: the AndroidEnvironment crash hook, internal storage for log fallback, the
    /// game's own log levels, Java stacks, the phone-readable copy of the logs and the previous exit reasons). Every member
    /// must catch everything.
    /// </summary>
    public interface IPlatformDiagnostics
    {
        /// <summary>Crash hooks beyond AppDomain (called once, right after <see cref="Diagnostics.CrashReporter.Install"/>).</summary>
        void InstallCrashHooks();

        /// <summary>A directory on storage that is always writable, for log files whose own directory fails; or null.</summary>
        string FallbackLogDirectory();

        /// <summary>Applies settings.json "gameLog" to the game's logger; copies its entries to <paramref name="gameLog"/>. A description, or null.</summary>
        string ApplyGameLog(Settings settings, SafeLogFile gameLog);

        /// <summary>Java stacks of the UI thread and the threads named like <paramref name="gameThreadComm"/>, or null.</summary>
        string JavaStacks(string gameThreadComm);

        /// <summary>Background extras once the host runs (the copy of the logs on the phone, the previous exit reasons).</summary>
        void StartBackground(EmbeddedHost host);

        /// <summary>Extra state for the status line (Android: whether the native IAP library reports initialized), or null.</summary>
        string StatusExtras();
    }

#if !MCVS_WINDOWS
    /// <summary>
    /// Optional: what <see cref="Install.InstallerData"/> needs to prepare the Java installer's state before it runs (Android:
    /// getFilesDir() and the installer's SharedPreferences through the game's own SUtils). Every member must catch everything.
    /// </summary>
    public interface IInstallerPlatform
    {
        /// <summary>Context.getFilesDir() (GameInstaller.SaveFolder), or null.</summary>
        string InternalFilesDir();

        /// <summary>The installer's preferences (MainActivityPrefs), or null.</summary>
        Install.IInstallerPrefs InstallerPrefs();

        /// <summary>Starts logging the installer's progress (state machine, errors) while it runs; diagnostics only.</summary>
        void MonitorInstaller(Log log, BootTrace boot);

        /// <summary>
        /// Whether the Java installer has handed over to the game (GameInstaller.sbStarted, or its state 21): 1 yes, 0 not yet,
        /// -1 cannot tell (its class or fields cannot be read). Reads fields only; never throws.
        /// </summary>
        int InstallerHandedOver();
    }
#endif

    /// <summary>
    /// Optional: what the settings page needs from the device (design §8.2; Android: <c>AndroidPlatform</c> over the JNI table of
    /// <c>AndroidJni</c>). <see cref="Admin.AdminHost"/> decides when and in which order; the platform only performs. Every member
    /// is thread-safe, catches everything and returns a failure result instead of throwing.
    /// </summary>
    public interface IAdminPlatform
    {
        /// <summary>Build.VERSION.SDK_INT.</summary>
        int SdkInt { get; }

        /// <summary>InGameBrowser.SetParameters("EN") + OpenURL(url, true). False: not called or failed.</summary>
        bool OpenInGameBrowserJni(string url);

        /// <summary>InGameBrowser.SetParameters("EN") + OpenURLWithPostData(url, postData).</summary>
        bool OpenInGameBrowserWithPostData(string url, string postData);

        /// <summary>InGameBrowser.b (public static boolean: a browser is shown).</summary>
        bool IsInGameBrowserOpen();

        /// <summary>InGameBrowser.QuitIGB() when a browser is shown. False: none was open, or the call failed.</summary>
        bool QuitInGameBrowser();

        /// <summary>Copies path into Download/MCVS-Offline/displayName and, unless subject is null, starts the share chooser.</summary>
        AdminShareResult ShareFile(string path, string mimeType, string displayName, string subject, string text);

        /// <summary>
        /// The game's own SUtils.shareInfo(subject, text, title) on the UI thread, within a second: Ok "text" once it ran, Ok false
        /// with Method "text" when it started but had not ended (the sheet may still open), "none" when it never runs.
        /// </summary>
        AdminShareResult ShareText(string subject, string text);

        /// <summary>
        /// ClipboardManager.setPrimaryClip(ClipData.newPlainText(label, text)) on the UI thread, within a second. True once it ran;
        /// false otherwise (a copy the UI thread had not started is withdrawn).
        /// </summary>
        bool CopyToClipboard(string label, string text);

        /// <summary>Toast.makeText(context, text, LENGTH_LONG).show() on the UI thread.</summary>
        void ShowToast(string text);

        /// <summary>
        /// MainActivity.d.a(relaunch) on the UI thread (§8.8). True: it ran or is running. False: it never runs (no MainActivity,
        /// it threw, or the UI thread had not started it within 2 s and it was withdrawn), so the host's restart may follow at once.
        /// </summary>
        bool ExitViaGame(bool relaunch);

        /// <summary>Relaunch alarm (when relaunch), finishAndRemoveTask, killProcess 200 ms later, on the UI thread (§8.8).</summary>
        bool ExitViaHost(bool relaunch);

        /// <summary>Environment.getExternalStoragePublicDirectory("Download") + "/MCVS-Offline", or null.</summary>
        string PublicDownloadsDir();

        /// <summary>StatFs.getAvailableBytes of path's volume, -1 on failure.</summary>
        long FreeBytes(string path);

        /// <summary>AndroidJni table entries that did not resolve ("class.name descriptor").</summary>
        List<string> MissingJniMembers();

        /// <summary>What this platform can do for the page; AdminHost combines it with the game-side state. Never null.</summary>
        AdminPlatformCapabilities Capabilities();
    }

    /// <summary>
    /// What an <see cref="IAdminPlatform"/> can do for the settings page (docs/design/pc-port.md §3.3). <see cref="Admin.AdminHost"/>
    /// turns it into AdminHostInfo: CanOpenPage = the game's browser is bound or <see cref="OpenPage"/>, CanExit from
    /// admin.restartVia and the two exit routes, the rest one to one.
    /// </summary>
    public sealed class AdminPlatformCapabilities
    {
        /// <summary>The platform can open the page without the game's browser.</summary>
        public bool OpenPage { get; set; }

        public bool ShareFile { get; set; }

        /// <summary>Android: Download/MCVS-Offline; Windows: McvsOffline\exports.</summary>
        public bool SaveToDownloads { get; set; }

        public bool ShareText { get; set; }

        public bool Copy { get; set; }

        public bool Toast { get; set; }

        public bool ExitViaGame { get; set; }

        public bool ExitViaHost { get; set; }

        /// <summary>The page must not promise that the game comes back after a restart.</summary>
        public bool RelaunchUnconfirmed { get; set; }

        /// <summary>The page can be reopened in the system browser (Windows).</summary>
        public bool OpenInBrowser { get; set; }
    }

    /// <summary>
    /// Optional (Windows): opening the page without the in-game browser (docs/design/pc-port.md §6.5). PageOpener uses it when
    /// the platform implements it. Every member is thread-safe and never throws.
    /// </summary>
    public interface IPagePlatform
    {
        /// <summary>admin.openVia values besides "auto" and "game" this platform takes (Windows: "overlay", "system").</summary>
        string[] OpenModes { get; }

        /// <summary>Opens url by mode ("auto", or one of <see cref="OpenModes"/>); the route used ("overlay", "system") or null. Never throws.</summary>
        string Open(string url, string mode);
    }

    /// <summary>
    /// Optional (Android): where <see cref="Diagnostics.DeviceMonitor"/> reads the device's heat and CPU speed. The PC host has none, so its
    /// status line says "device: not measured on this platform". Every member catches everything.
    /// </summary>
    public interface IDevicePlatform
    {
        /// <summary>The thermal status source, or null.</summary>
        Diagnostics.IThermalSource ThermalSource();

        /// <summary>The files the CPU frequencies are read from (the real sysfs on Android), or null.</summary>
        Diagnostics.ISysfs CpuFiles();
    }

    /// <summary>
    /// Optional (Windows): host pieces only the PC build has (docs/design/pc-port.md §6.2), which EmbeddedHost cannot reference
    /// directly because it is compiled into the Android DLL too: the PC hooks' wiring, the "[boot] runtime:" line, the
    /// watchdog's thread snapshot and the assembly-load subscription of the lazy patch probe. Every member catches everything.
    /// </summary>
    public interface IHostExtensions
    {
        /// <summary>Right after settings.json is read and the shared hooks are configured (the boot thread, before args.txt).</summary>
        void Configure(EmbeddedHost host);

        /// <summary>The game-thread watchdog's thread snapshot, or null for the default (/proc).</summary>
        Diagnostics.IThreadSnapshot ThreadSnapshot();

        /// <summary>
        /// Calls <paramref name="loaded"/> for every assembly loaded from now on (AppDomain.AssemblyLoad, on the loading thread) and
        /// returns the action that ends it; null when assembly loads cannot be watched.
        /// </summary>
        Action WatchAssemblyLoads(Action<System.Reflection.Assembly> loaded);
    }

    /// <summary>A fixed directory as game root (tests, and running the embedded host on a PC).</summary>
    public sealed class DirectoryPlatform : IEmbeddedPlatform
    {
        private readonly string root;
        private readonly bool console;

        public DirectoryPlatform(string root, bool console)
        {
            if (string.IsNullOrEmpty(root)) throw new ArgumentException("root required", "root");
            this.root = root;
            this.console = console;
        }

        public string Name { get { return "directory"; } }

        public string EntryPoint { get { return "test host"; } }

        public string ArgsReader { get { return "nobody"; } }

        public string PortInUseHint { get { return "Another program holds the port; stop it, or change 'port' or 'embedded.portFallback' in settings.json."; } }

        public string ResolveGameRoot(Log log)
        {
            Directory.CreateDirectory(root);
            return Path.GetFullPath(root);
        }

        public LogSink CreateSystemLogSink(LogLevel minLevel)
        {
            return console ? new ConsoleLogSink(minLevel) : null;
        }
    }
}
