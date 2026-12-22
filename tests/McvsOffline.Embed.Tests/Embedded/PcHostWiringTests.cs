using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Embedded;
using McvsOffline.Embedded.Notifications;
using McvsOffline.Embedded.Windows;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;
using Xunit.Abstractions;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// EmbeddedHost on a Windows platform (docs/design/pc-port.md §6.2, §12.2 EmbeddedHostTests): the defaults it writes, lanMode
    /// forced off, GraphicsHooks.ConfigureWindows, PcHooks, the *_args.txt warning, and P1 on the host side (a boot adds only
    /// args.txt and McvsOffline\ to the game folder). Android's defaults stay as they were.
    /// </summary>
    [Collection("GameHooks")]
    public class WindowsEmbeddedHostTests
    {
        /// <summary>The top-level entries of the Steam depot (build 6372049), as WP0 listed them.</summary>
        internal static readonly string[] DepotFiles =
        {
            "EngineBridge.dll", "Game.dll", "GameManager.dll", "Gameloft.Aspects.dll", "Gameloft.Collections.dll", "Gameloft.Engine.Math.dll",
            "Gameloft.Engine.dll", "Gameloft.Logs.dll", "Gameloft.OnlinePlatform.dll", "Gameloft.Sequences.dll", "Gameloft.Templates.dll",
            "Gameloft.Util.dll", "ModernCombatVersus.exe", "NativeEngine.dll", "Newtonsoft.Json.dll", "Shaders_high_end.pak", "Shaders_low_end.pak",
            "WCPToolkit.dll", "nativegame.dll", "steam_api.dll", "steam_appid.txt",
        };

        internal static readonly string[] DepotFolders = { "Assets", "Data", "Strings", "_CommonRedist" };

        /// <summary>A copy of the depot's names (empty files) with Data\MCVS.game.</summary>
        internal static string DepotRoot(string prefix)
        {
            string root = TestEnvironment.NewTempDir(prefix);
            foreach (string folder in DepotFolders) Directory.CreateDirectory(Path.Combine(root, folder));
            foreach (string file in DepotFiles) File.WriteAllBytes(Path.Combine(root, file), new byte[0]);
            File.WriteAllText(Path.Combine(root, "Data", "MCVS.game"), "{}");
            return root;
        }

        private static WindowsPlatform Platform(string root)
        {
            return new WindowsPlatform { GameRoot = root, Steam = new SteamOverlayTests.FakeSteam(), CheckInstall = false, WatchInputDevices = false };
        }

        private static EmbeddedHost Boot(WindowsPlatform platform)
        {
            EmbeddedHost host = EmbeddedHost.Start(platform, new EmbeddedHostOptions { Port = TestEnvironment.FreePort(), Watchdog = false, StatusIntervalMs = 0 });
            Assert.NotNull(host);
            Assert.True(host.WaitForServer(30000));
            Assert.Null(host.ServerError);
            return host;
        }

        private static Dictionary<string, object> SettingsFile(EmbeddedHost host)
        {
            return (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(host.Paths.SettingsFile));
        }

        [Fact]
        public void APcHostWritesOnlyThePcDefaults()
        {
            string root = DepotRoot("pchost-defaults");
            EmbeddedHost host = Boot(Platform(root));
            try
            {
                Dictionary<string, object> settings = SettingsFile(host);
                Assert.False(settings.ContainsKey("install"));
                Assert.False(settings.ContainsKey("hd"));
                Assert.False(settings.ContainsKey("notifications"));
                var diagnostics = (Dictionary<string, object>)settings["diagnostics"];
                // Build 33: the diagnostics mode (server.log at debug for 3 starts) on both platforms; no hitch dumps on PC.
                Assert.Equal(new[] { "watchdog", "mode" }, diagnostics.Keys.ToArray());
                Assert.Equal(false, diagnostics["mode"]);
                var physics = (Dictionary<string, object>)((Dictionary<string, object>)settings["embedded"])["physics"];
                Assert.Equal(true, physics["keepPhysicsLayer"]);
                // Build 33: the step gate's mode is written as "always" (the gate of builds 2-32).
                Assert.Equal("always", physics["stepGateMode"]);
                Assert.Equal("always", GameHooks.StepGateMode);
                // Build 27: patch 'botmove' is in the PC default set; its switch is written on.
                var bots = (Dictionary<string, object>)((Dictionary<string, object>)settings["embedded"])["bots"];
                Assert.Equal(new[] { "moveFromRest", "fastSpawn", "distinctOperators", "avoidPlayerOperator", "duplicateOperatorChance", "dataDiagnostics", "dataDiagnosticsVersion",
                                     "personalities", "personalityJitter", "bodyguard", "emotes", "emoteProbe", "generatedProfile", "loadoutVariety", "weaponVariety", "cheapUnlock" },
                             bots.Keys.ToArray());
                Assert.Equal(true, bots["moveFromRest"]);
                // Build 35: patch 'botspawn' is in the PC default set; its switch is written on next to moveFromRest.
                Assert.Equal(true, bots["fastSpawn"]);
                Assert.True(GameDataHooks.FastSpawn);
                // Build 36 part 1: patch 'botmercs' is in the PC default set; its four switches are written after fastSpawn.
                Assert.Equal(true, bots["distinctOperators"]);
                Assert.Equal(true, bots["avoidPlayerOperator"]);
                Assert.Equal(0.02, Convert.ToDouble(bots["duplicateOperatorChance"], System.Globalization.CultureInfo.InvariantCulture));
                Assert.Equal(false, bots["dataDiagnostics"]);   // build 38: off by default
                Assert.Equal(38L, Convert.ToInt64(bots["dataDiagnosticsVersion"], System.Globalization.CultureInfo.InvariantCulture));
                Assert.True(BotMercHooks.DistinctOperators);
                // Build 36 part 2: patch 'botpersona' is in the PC default set; its three switches follow.
                Assert.Equal(true, bots["personalities"]);
                Assert.Equal(0.15, Convert.ToDouble(bots["personalityJitter"], System.Globalization.CultureInfo.InvariantCulture));
                Assert.Equal(false, bots["bodyguard"]);
                Assert.True(BotPersonaHooks.Personalities);
                Assert.False(BotPersonaHooks.Bodyguard);
                // Build 36 part 3: patch 'botemotes' is in the PC default set; its two switches follow.
                Assert.Equal("normal", bots["emotes"]);
                Assert.Equal(false, bots["emoteProbe"]);
                Assert.Equal(BotEmoteHooks.LevelNormal, BotEmoteHooks.Level);
                // Build 36 part 4: patch 'botloadout' is in the PC default set; its four switches follow.
                Assert.Equal(true, bots["generatedProfile"]);
                Assert.Equal(true, bots["loadoutVariety"]);
                Assert.Equal(false, bots["weaponVariety"]);
                Assert.Equal(true, bots["cheapUnlock"]);
                Assert.True(BotLoadoutHooks.GeneratedProfile);
                // Build 40 (the owner: "On for Android only"): the two CRM settings stay off on PC, and nothing is migrated (no marker).
                var crm = (Dictionary<string, object>)((Dictionary<string, object>)settings["embedded"])["crm"];
                Assert.Equal(new[] { "batchNewDatabase", "indexedApply" }, crm.Keys.ToArray());
                Assert.Equal(false, crm["batchNewDatabase"]);
                Assert.Equal(false, crm["indexedApply"]);
                Assert.False(GameDataHooks.CrmBatchOn);
                Assert.False(GameDataHooks.CrmIndexedOn);
                Assert.Contains("\nbots: no MoveTo ramp call", host.DescribeState());
                Assert.Contains("; settings embedded.bots.moveFromRest true", host.DescribeState());
                // Build 34: patch 'fastsave' is in the PC default set too; its switch is written on next to gsMatchAutoSave.
                var profile = (Dictionary<string, object>)((Dictionary<string, object>)settings["embedded"])["profile"];
                Assert.Equal(new[] { "gsMatchAutoSave", "fastSave" }, profile.Keys.ToArray());
                Assert.Equal(false, profile["gsMatchAutoSave"]);
                Assert.Equal(true, profile["fastSave"]);
                Assert.True(GameDataHooks.FastSave);
                Assert.Equal("auto", ((Dictionary<string, object>)settings["graphics"])["profile"]);
                // Build 27 (patch 'fpslimit'): the frame rate limit is written as "game" (the in-game FPS LIMIT, as shipped).
                Assert.Equal("game", ((Dictionary<string, object>)settings["graphics"])["pcFpsLimit"]);
                Assert.Equal(60f, GraphicsHooks.FrameRateLimit(60f));
                Assert.Contains("frame rate limit 60, the in-game FPS LIMIT (settings graphics.pcFpsLimit game)", host.DescribeState());
                Assert.True(host.FlushLogs(10000));
                string log = File.ReadAllText(host.Paths.BootstrapLog);
                Assert.DoesNotContain("replaces the in-game FPS LIMIT", log);   // the default: no settings line, only the hook's
                Assert.Contains("graphics: frame rate limit 60, the in-game FPS LIMIT (settings graphics.pcFpsLimit game)", log);
                Assert.Contains("MCVS Encore host started by the game (EngineBridge.Class1.Start)", log);
                Assert.Contains("args.txt updated: the native engine reads it at MainLoop_Start", log);
                Assert.Contains("runtime: CLR ", log);
                Assert.Contains("not needed on Windows: the logs are plain files in " + host.Paths.LogsDir, host.MirrorStatus());
                Assert.Contains("steam running yes, overlay enabled yes", host.DescribeState());
                // Build 34: no thermal status or CPU frequencies on PC: one "device:" part says so, and the watchdog reads none.
                Assert.Contains("\ndevice: not measured on this platform\n", host.DescribeState());
                Assert.False(host.Watchdog != null && host.Watchdog.Device != null);
            }
            finally
            {
                host.Server?.Dispose();
                GraphicsHooks.ResetForTests();
                PcHooks.ResetForTests();
            }
        }

        [Fact]
        public void LanModeIsForcedOffWithOneWarning()
        {
            string root = DepotRoot("pchost-lan");
            Directory.CreateDirectory(Path.Combine(root, "McvsOffline"));
            File.WriteAllText(Path.Combine(root, "McvsOffline", "settings.json"), "{\"lanMode\": true}");
            EmbeddedHost host = Boot(Platform(root));
            try
            {
                Assert.False(host.Settings.LanMode);
                Assert.False(host.Server.Context.Settings.LanMode);
                Assert.Equal("127.0.0.1", host.Server.Context.BaseUrl.Split('/')[2].Split(':')[0]);
                Assert.True(host.FlushLogs(10000));
                string log = File.ReadAllText(host.Paths.BootstrapLog);
                Assert.Single(log.Split('\n'), l => l.Contains("WARN") && l.Contains("lanMode is true, but LAN play is not supported on PC"));
                Assert.Equal(true, SettingsFile(host)["lanMode"]);   // the file keeps the player's value
            }
            finally
            {
                host.Server?.Dispose();
                GraphicsHooks.ResetForTests();
                PcHooks.ResetForTests();
            }
        }

        [Fact]
        public void GraphicsHooksGetTheWindowsFileAndThePhysicsSetting()
        {
            string root = DepotRoot("pchost-graphics");
            EmbeddedHost host = Boot(Platform(root));
            try
            {
                Assert.True(GraphicsHooks.IsWindows);
                Assert.Contains("GameOptions_windows.json", GraphicsHooks.Describe());
                Assert.NotEqual(GameOptionsWindowsTests.LookAlike, GraphicsHooks.GameOptionsJson(GameOptionsWindowsTests.LookAlike));   // MEM rule on
            }
            finally
            {
                host.Server?.Dispose();
                GraphicsHooks.ResetForTests();
            }

            File.WriteAllText(Path.Combine(root, "McvsOffline", "settings.json"), "{\"embedded\": {\"physics\": {\"keepPhysicsLayer\": false}}}");
            host = Boot(Platform(root));
            try
            {
                Assert.True(GraphicsHooks.IsWindows);
                Assert.Same(GameOptionsWindowsTests.LookAlike, GraphicsHooks.GameOptionsJson(GameOptionsWindowsTests.LookAlike));
                Assert.Equal("off", GraphicsHooks.MemRule);
                Assert.True(host.FlushLogs(10000));
                Assert.Contains("keepPhysicsLayer is false", File.ReadAllText(host.Paths.BootstrapLog));
            }
            finally
            {
                host.Server?.Dispose();
                GraphicsHooks.ResetForTests();
                PcHooks.ResetForTests();
            }

            // Android-like hosts never configure the Windows path.
            string other = TestEnvironment.NewTempDir("pchost-directory");
            EmbeddedHost directory = EmbeddedHost.Start(new DirectoryPlatform(other, false), new EmbeddedHostOptions { Port = TestEnvironment.FreePort(), Watchdog = false, StatusIntervalMs = 0 });
            try
            {
                Assert.True(directory.WaitForServer(30000));
                Assert.False(GraphicsHooks.IsWindows);
            }
            finally
            {
                directory.Server?.Dispose();
            }
        }

        [Fact]
        public void TheBotSwitchIsReadAtStartAndTheInputResetsAreWatched()
        {
            string root = DepotRoot("pchost-bots");
            Directory.CreateDirectory(Path.Combine(root, "McvsOffline"));
            File.WriteAllText(Path.Combine(root, "McvsOffline", "settings.json"), "{\"embedded\": {\"bots\": {\"moveFromRest\": false}}}");
            WindowsPlatform platform = Platform(root);
            platform.WatchInputDevices = true;
            Assert.True(new WindowsPlatform().WatchInputDevices);   // on by default
            Func<IEnumerable<System.Reflection.Assembly>> loaded = LoadedTypes.Source;   // LoadedTypesIsolation's
            LoadedTypes.Source = () => new System.Reflection.Assembly[0];   // the engine is not loaded in the tests
            EmbeddedHost host = Boot(platform);
            try
            {
                // The A/B value reaches GameHooks: a blocked start stays blocked.
                Assert.Equal(0.0497f, GameHooks.BotMoveRamp(0.0497f, 0f, 0.016566f));
                Assert.Contains("settings embedded.bots.moveFromRest false", host.DescribeState());
                Assert.True(host.FlushLogs(10000));
                string log = File.ReadAllText(host.Paths.BootstrapLog);
                Assert.Contains("settings embedded.bots differs from the defaults: moveFromRest False", log);
                Assert.Contains("bots: Gameloft.Engine.InputManager is not loaded: input device resets are not counted", log);
            }
            finally
            {
                host.Server?.Dispose();
                LoadedTypes.Source = loaded;
                GameHooks.ResetBots();
                GraphicsHooks.ResetForTests();
                PcHooks.ResetForTests();
            }
        }

        /// <summary>
        /// Build 27 (patch 'fpslimit'): graphics.pcFpsLimit is read from the host's copy at start and from the server's copy (the one
        /// the settings page saves) once the server runs; a save of it reaches GraphicsHooks.FrameRateSettingChanged, which here
        /// finds no game thread (no engine in the tests) and says so.
        /// </summary>
        [Fact]
        public void TheFrameRateLimitIsReadAtStartAndFollowsTheSettingsPage()
        {
            string root = DepotRoot("pchost-fps");
            Directory.CreateDirectory(Path.Combine(root, "McvsOffline"));
            File.WriteAllText(Path.Combine(root, "McvsOffline", "settings.json"), "{\"graphics\": {\"pcFpsLimit\": \"144\"}}");
            Func<IEnumerable<System.Reflection.Assembly>> loaded = LoadedTypes.Source;   // LoadedTypesIsolation's
            LoadedTypes.Source = () => new System.Reflection.Assembly[0];   // the engine is not loaded in the tests
            EmbeddedHost host = Boot(Platform(root));
            try
            {
                Assert.Equal(144f, GraphicsHooks.FrameRateLimit(60f));
                Assert.Contains("frame rate limit 144 from settings graphics.pcFpsLimit (in-game FPS LIMIT 60 not used); VSYNC unknown", host.DescribeState());
                host.Server.Context.Settings.SetAndSave(new Dictionary<string, object> { ["graphics.pcFpsLimit"] = "unlimited" });
                Assert.Equal(1000f, GraphicsHooks.FrameRateLimit(60f));
                host.Server.Context.Settings.SetAndSave(new Dictionary<string, object> { ["graphics.pcFpsLimit"] = "game" });
                Assert.Equal(90f, GraphicsHooks.FrameRateLimit(90f));
                Assert.True(host.FlushLogs(10000));
                string log = File.ReadAllText(host.Paths.BootstrapLog);
                Assert.Contains("settings graphics.pcFpsLimit 144 (replaces the in-game FPS LIMIT when the game sets it; needs patch 'fpslimit')", log);
                Assert.Contains("graphics: frame rate limit 144 from settings graphics.pcFpsLimit (in-game FPS LIMIT 60 not used); VSYNC unknown", log);
                Assert.Contains("graphics: settings graphics.pcFpsLimit 'unlimited' saved, but the game thread could not be reached; it applies at the next start or FPS LIMIT change", log);
                Assert.Contains("graphics: frame rate limit 90, the in-game FPS LIMIT (settings graphics.pcFpsLimit game); VSYNC unknown", log);
            }
            finally
            {
                host.Server?.Dispose();
                LoadedTypes.Source = loaded;
                GraphicsHooks.ResetForTests();
                PcHooks.ResetForTests();
            }
        }

        [Fact]
        public void AnArgsPrefixFileGivesTheWarningAndTheStatusLine()
        {
            string root = DepotRoot("pchost-prefix");
            File.WriteAllText(Path.Combine(root, "steam_args.txt"), "-Online");
            EmbeddedHost host = Boot(Platform(root));
            try
            {
                Assert.True(host.FlushLogs(10000));
                string log = File.ReadAllText(host.Paths.BootstrapLog);
                Assert.Contains("WARN", log.Split('\n').Single(l => l.Contains("steam_args.txt present: the engine ignores args.txt")));
                Assert.Contains("steam_args.txt present: the engine ignores args.txt (remove it, or the game goes online)", host.DescribeState());
            }
            finally
            {
                host.Server?.Dispose();
                GraphicsHooks.ResetForTests();
                PcHooks.ResetForTests();
            }
        }

        [Fact]
        public void ABootAddsOnlyArgsTxtAndMcvsOfflineToTheGameFolder()
        {
            string root = DepotRoot("pchost-p1");
            File.WriteAllText(Path.Combine(root, "args.txt"), "-Width 1280\r\n");   // the player's own args.txt is merged, not replaced
            string[] before = Directory.GetFileSystemEntries(root).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            var sizes = DepotFiles.ToDictionary(f => f, f => new FileInfo(Path.Combine(root, f)).Length);
            EmbeddedHost host = Boot(Platform(root));
            try
            {
                Assert.True(host.FlushLogs(10000));
            }
            finally
            {
                host.Server?.Dispose();
                GraphicsHooks.ResetForTests();
                PcHooks.ResetForTests();
            }
            string[] after = Directory.GetFileSystemEntries(root).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            string[] expected = before.Union(new[] { "args.txt", "McvsOffline" }).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(expected, after);
            foreach (string folder in DepotFolders.Where(f => f != "Data")) Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(root, folder)));
            Assert.Equal(new[] { "MCVS.game" }, Directory.GetFileSystemEntries(Path.Combine(root, "Data")).Select(Path.GetFileName).ToArray());
            foreach (string file in DepotFiles) Assert.Equal(sizes[file], new FileInfo(Path.Combine(root, file)).Length);
            Assert.StartsWith("-Width 1280", File.ReadAllText(Path.Combine(root, "args.txt")));
        }

        [Fact]
        public void TheDepotNamesAreTheRealOnes()
        {
            string pc = TestEnvironment.PcRefs;
            if (pc == null)
            {
                Assert.False(TestEnvironment.RequirePc, "MCVS_REQUIRE_PC=1 but MCVS_PC_REFS is missing");
                return;
            }
            string[] real = Directory.GetFileSystemEntries(pc).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(DepotFiles.Concat(DepotFolders).OrderBy(n => n, StringComparer.Ordinal).ToArray(), real);
        }

        // ------------------------------------------------------------------ Android keeps its defaults

        private sealed class AndroidLikePlatform : IEmbeddedPlatform, IInstallerPlatform, INotificationPlatform
        {
            private readonly string root;

            public AndroidLikePlatform(string root)
            {
                this.root = root;
            }

            public string Name { get { return "android"; } }
            public string EntryPoint { get { return "NicePlaySDKDLL.OnInitialize"; } }
            public string ArgsReader { get { return "JNIBridge.NativeInit"; } }
            public string PortInUseHint { get { return "adb reverse"; } }
            public string ResolveGameRoot(Log log) { return root; }
            public LogSink CreateSystemLogSink(LogLevel minLevel) { return null; }
            public string InternalFilesDir() { return null; }
            public McvsOffline.Embedded.Install.IInstallerPrefs InstallerPrefs() { return null; }
            public void MonitorInstaller(Log log, BootTrace boot) { }
            public int InstallerHandedOver() { return 1; }
            public int SdkInt { get { return 34; } }
            public int TargetSdk() { return 33; }
            public bool? Declared() { return true; }
            public bool? Granted() { return true; }
            public bool Request() { return true; }
        }

        [Fact]
        public void AnAndroidHostStillGetsEveryAndroidDefault()
        {
            string root = TestEnvironment.NewTempDir("androidhost-defaults");
            Directory.CreateDirectory(Path.Combine(root, "Data"));
            EmbeddedHost host = EmbeddedHost.Start(new AndroidLikePlatform(root), new EmbeddedHostOptions { Port = TestEnvironment.FreePort(), Watchdog = false, StatusIntervalMs = 0 });
            try
            {
                Assert.True(host.WaitForServer(30000));
                Dictionary<string, object> settings = SettingsFile(host);
                Assert.Equal(new[] { "manageInstaller", "suppressUpdateCheck", "rebuildIndex", "verifyRestoredData", "monitorInstaller" },
                             ((Dictionary<string, object>)settings["install"]).Keys.ToArray());
                Assert.Equal(true, ((Dictionary<string, object>)settings["hd"])["enabled"]);
                Assert.Equal(new[] { "request", "requestedAt" }, ((Dictionary<string, object>)settings["notifications"]).Keys.ToArray());
                var diagnostics = (Dictionary<string, object>)settings["diagnostics"];
                Assert.Equal(true, diagnostics["publicLogCopy"]);
                Assert.Equal(true, diagnostics["threadDump"]);
                Assert.False(((Dictionary<string, object>)((Dictionary<string, object>)settings["embedded"])["physics"]).ContainsKey("keepPhysicsLayer"));
                // Written on Android too (inert without --patch botmove, which the default APK does not have).
                Assert.Equal(true, ((Dictionary<string, object>)((Dictionary<string, object>)settings["embedded"])["bots"])["moveFromRest"]);
                Assert.False(GraphicsHooks.IsWindows);
                // Build 40 (the owner: "On for Android only"): the two CRM settings on, the marker written for a new file.
                var crm = (Dictionary<string, object>)((Dictionary<string, object>)settings["embedded"])["crm"];
                Assert.Equal(true, crm["batchNewDatabase"]);
                Assert.Equal(true, crm["indexedApply"]);
                Assert.Equal(40L, Convert.ToInt64(crm["defaultsVersion"], System.Globalization.CultureInfo.InvariantCulture));
                Assert.True(GameDataHooks.CrmBatchOn);
                Assert.True(GameDataHooks.CrmIndexedOn);
            }
            finally
            {
                host.Server?.Dispose();
                GameDataHooks.ConfigureCrmSpeedups(false, false);
            }
        }

        /// <summary>
        /// Build 40, Android: build 39 wrote both CRM settings as false, so a stored false without the marker
        /// <c>embedded.crm.defaultsVersion</c> is turned on once, with one line naming it (the owner's build-38 precedent); with the
        /// marker (turned off again from build 40) it stays off; a stored true stays; a value that is not a bool (only a hand edit
        /// makes one) is left alone; a new file gets true and the marker, without the line.
        /// </summary>
        [Theory]
        [InlineData("{\"embedded\": {\"crm\": {\"batchNewDatabase\": false, \"indexedApply\": false}}}", true, true, "embedded.crm.batchNewDatabase and embedded.crm.indexedApply turned on once (build 40")]
        [InlineData("{\"embedded\": {\"crm\": {\"batchNewDatabase\": false, \"indexedApply\": false, \"defaultsVersion\": 40}}}", false, false, null)]
        [InlineData("{\"embedded\": {\"crm\": {\"batchNewDatabase\": true, \"indexedApply\": false}}}", true, true, "embedded.crm.indexedApply turned on once (build 40")]
        [InlineData("{\"embedded\": {\"crm\": {\"batchNewDatabase\": false, \"indexedApply\": true, \"defaultsVersion\": 40}}}", false, true, null)]
        [InlineData("{\"embedded\": {\"crm\": {\"batchNewDatabase\": true, \"indexedApply\": true}}}", true, true, null)]
        [InlineData("{\"embedded\": {\"crm\": {\"batchNewDatabase\": \"false\"}}}", false, true, null)]
        [InlineData(null, true, true, null)]
        public void OnAndroidAStoredFalseOfBuild39IsTurnedOnOnceAndAFalseAfterThatStays(string stored, bool batch, bool index, string line)
        {
            string root = TestEnvironment.NewTempDir("androidhost-crm");
            Directory.CreateDirectory(Path.Combine(root, "Data"));
            Directory.CreateDirectory(Path.Combine(root, "McvsOffline"));
            string file = Path.Combine(root, "McvsOffline", "settings.json");
            if (stored != null) File.WriteAllText(file, stored);
            EmbeddedHost host = EmbeddedHost.Start(new AndroidLikePlatform(root), new EmbeddedHostOptions { Port = TestEnvironment.FreePort(), Watchdog = false, StatusIntervalMs = 0 });
            try
            {
                Assert.True(host.WaitForServer(30000));
                var crm = (Dictionary<string, object>)((Dictionary<string, object>)SettingsFile(host)["embedded"])["crm"];
                bool notABool = stored != null && stored.Contains("\"false\"");
                if (notABool) Assert.Equal("false", crm["batchNewDatabase"]);   // left as it was (hand-edited; Settings.GetBool reads it as false)
                else Assert.Equal(batch, crm["batchNewDatabase"]);
                Assert.Equal(index, crm["indexedApply"]);
                Assert.Equal(40L, Convert.ToInt64(crm["defaultsVersion"], System.Globalization.CultureInfo.InvariantCulture));
                Assert.Equal(batch, GameDataHooks.CrmBatchOn);
                Assert.Equal(index, GameDataHooks.CrmIndexedOn);
                Assert.True(host.FlushLogs(10000));
                string bootstrap = File.ReadAllText(host.Paths.BootstrapLog);
                Assert.Equal(line == null ? 0 : 1, Regex.Matches(bootstrap, "turned on once \\(build 40").Count);
                if (line != null) Assert.Contains("settings: " + line + ": on by default on Android, the owner's decision after a tester's build-39 comparison on a phone", bootstrap);
                Assert.Contains("settings embedded.crm.batchNewDatabase " + (batch ? "true" : "false") + ", embedded.crm.indexedApply " + (index ? "true" : "false") + " (", bootstrap);
                // Build 41 (the tester's build-40 report, 6.11): whether each value is the platform default; the turn-on line no longer
                // names the build before.
                Func<string, bool, string> part = (name, on) => name + " " + (on ? "true" : "false") + (on ? " (the platform default)" : " (not the platform default, true)");
                string batchPart = notABool ? "batchNewDatabase false (stored as a value that is not true or false, read as false)" : part("batchNewDatabase", batch);
                Assert.Contains("; both on by default on Android since build 40; stored: " + batchPart + ", " + part("indexedApply", index) +
                                "; CRM fingerprints: the player's new databases always, the bots' only in the diagnostics mode)", bootstrap);
                if (line != null) Assert.Contains("an earlier build stored false with its default). To keep", bootstrap);
                Assert.DoesNotContain("build 39 stored false", bootstrap);
            }
            finally
            {
                host.Server?.Dispose();
                GameDataHooks.ConfigureCrmSpeedups(false, false);
            }
        }

        /// <summary>Build 40, PC: no migration: a stored false or true stays as it is and no marker is written.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void OnPcTheStoredCrmSettingsStayAsTheyAre(bool value)
        {
            string root = DepotRoot("pchost-crm");
            Directory.CreateDirectory(Path.Combine(root, "McvsOffline"));
            string v = value ? "true" : "false";
            File.WriteAllText(Path.Combine(root, "McvsOffline", "settings.json"), "{\"embedded\": {\"crm\": {\"batchNewDatabase\": " + v + ", \"indexedApply\": " + v + "}}}");
            EmbeddedHost host = Boot(Platform(root));
            try
            {
                var crm = (Dictionary<string, object>)((Dictionary<string, object>)SettingsFile(host)["embedded"])["crm"];
                Assert.Equal(new[] { "batchNewDatabase", "indexedApply" }, crm.Keys.ToArray());
                Assert.Equal(value, crm["batchNewDatabase"]);
                Assert.Equal(value, crm["indexedApply"]);
                Assert.Equal(value, GameDataHooks.CrmBatchOn);
                Assert.True(host.FlushLogs(10000));
                string bootstrap = File.ReadAllText(host.Paths.BootstrapLog);
                Assert.DoesNotContain("turned on once", bootstrap);
                Assert.Contains("; both off by default here, untested on PC; stored: batchNewDatabase " + v + (value ? " (not the platform default, false)" : " (the platform default)") +
                                ", indexedApply " + v + (value ? " (not the platform default, false)" : " (the platform default)") +
                                "; CRM fingerprints: the player's new databases always, the bots' only in the diagnostics mode)", bootstrap);
            }
            finally
            {
                host.Server?.Dispose();
                GameDataHooks.ConfigureCrmSpeedups(false, false);
            }
        }
    }

    /// <summary>
    /// The Windows-only one-line delegations in the built PC DLL (docs/design/pc-port.md §3.1, §12.2): Bootstrap.Init calls
    /// WindowsBoot.Init, which reaches EmbeddedHost.Start with a new WindowsPlatform; FileSystem.Rename calls WindowsFiles.Rename
    /// (WP1's MoveFileExW behind FileSystem.Retry once it lands); nothing calls into Install/ or Hd/. Together with the net8 tests
    /// running WindowsBoot, WindowsFiles and WindowsThreads, every #if MCVS_WINDOWS line is covered or a one-line delegation.
    /// </summary>
    public class PcHostWiringTests
    {
        private readonly ITestOutputHelper output;

        public PcHostWiringTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        private ModuleDefinition PcDll()
        {
            string dll = TestEnvironment.PcServerDll;
            if (dll == null)
            {
                if (TestEnvironment.RequirePc) throw new InvalidOperationException("MCVS_REQUIRE_PC=1 but the PC server DLL of this configuration is not built");
                output.WriteLine("the PC server DLL is not built: skipped");
                return null;
            }
            return ModuleDefinition.ReadModule(dll, new ReaderParameters { InMemory = true });
        }

        private static IEnumerable<MethodReference> Calls(MethodDefinition method)
        {
            return method.Body.Instructions.Where(i => i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt || i.OpCode == OpCodes.Newobj)
                         .Select(i => (MethodReference)i.Operand);
        }

        private static MethodDefinition Method(ModuleDefinition module, string type, string name)
        {
            TypeDefinition t = module.GetType(type);
            Assert.True(t != null, type + " is missing");
            MethodDefinition m = t.Methods.FirstOrDefault(x => x.Name == name);
            Assert.True(m != null, type + "::" + name + " is missing");
            return m;
        }

        [Fact]
        public void BootstrapInitReachesEmbeddedHostStartWithAWindowsPlatform()
        {
            using (ModuleDefinition module = PcDll())
            {
                if (module == null) return;
                MethodDefinition init = Method(module, "McvsOffline.Bootstrap", "Init");
                Assert.Equal(new[] { "McvsOffline.Embedded.Windows.WindowsBoot::Init" }, Calls(init).Select(c => c.DeclaringType.FullName + "::" + c.Name).ToArray());
                MethodDefinition core = Method(module, "McvsOffline.Embedded.Windows.WindowsBoot", "InitCore");
                List<string> calls = Calls(core).Select(c => c.DeclaringType.FullName + "::" + c.Name).ToList();
                Assert.Contains("McvsOffline.Embedded.Windows.WindowsPlatform::.ctor", calls);
                Assert.Contains("McvsOffline.Embedded.EmbeddedHost::Start", calls);
                Assert.True(calls.IndexOf("McvsOffline.Embedded.Windows.WindowsPlatform::.ctor") < calls.IndexOf("McvsOffline.Embedded.EmbeddedHost::Start"));
                Assert.Contains("McvsOffline.Embedded.Windows.WindowsBoot::InstallDiagnostics",
                                Method(module, "McvsOffline.Embedded.Windows.WindowsBoot", ".cctor").Body.Instructions
                                    .Where(i => i.OpCode == OpCodes.Ldftn).Select(i => ((MethodReference)i.Operand).DeclaringType.FullName + "::" + ((MethodReference)i.Operand).Name));
            }
        }

        [Fact]
        public void TheOtherWindowsDelegationsAreOneCall()
        {
            using (ModuleDefinition module = PcDll())
            {
                if (module == null) return;
                MethodDefinition tid = Method(module, "McvsOffline.Embedded.Diagnostics.NativeThreads", "CurrentTid");
                Assert.Contains(Calls(tid), c => c.DeclaringType.FullName == "McvsOffline.Embedded.Windows.Win32" && c.Name == "GetCurrentThreadId");
                Assert.DoesNotContain(Calls(tid), c => c.Name == "gettid");

                MethodDefinition rename = Method(module, "McvsOffline.Server.Core.Storage.FileSystem", "Rename");
                List<MethodReference> renameCalls = Calls(rename).ToList();
                output.WriteLine("FileSystem.Rename calls: " + string.Join(", ", renameCalls.Select(c => c.DeclaringType.Name + "." + c.Name)));
                Assert.Contains(renameCalls, c => c.DeclaringType.Name == "WindowsFiles" && c.Name == "Rename");
                TypeDefinition windowsFiles = module.Types.FirstOrDefault(t => t.Name == "WindowsFiles");
                Assert.NotNull(windowsFiles);
                MethodDefinition moveFile = windowsFiles.Methods.FirstOrDefault(m => m.Name == "MoveFileExW" && m.IsPInvokeImpl);
                if (moveFile != null)
                {
                    // WP1's final body: MoveFileExW through FileSystem.Retry.
                    Assert.Contains(windowsFiles.Methods.Where(m => m.HasBody).SelectMany(Calls), c => c.Name == "Retry" && c.DeclaringType.Name == "FileSystem");
                }
                else
                {
                    output.WriteLine("WindowsFiles has no MoveFileExW yet (WP1's day-0 stand-in)");
                }
            }
        }

        /// <summary>
        /// WR2 F3: WindowsBoot's first step sets the pid and installs our top-level filter after the crash reporter; the filter is
        /// created by WindowsPlatform with the kernel32 implementation; the game-log bridge gets the Fatal-line watcher on PC.
        /// </summary>
        [Fact]
        public void TheCrashCaptureIsWiredIntoTheBoot()
        {
            using (ModuleDefinition module = PcDll())
            {
                if (module == null) return;
                List<string> boot = Calls(Method(module, "McvsOffline.Embedded.Windows.WindowsBoot", "InstallDiagnostics"))
                                        .Select(c => c.DeclaringType.Name + "::" + c.Name).ToList();
                output.WriteLine("InstallDiagnostics: " + string.Join(", ", boot));
                int pid = boot.IndexOf("HostProcess::set_Id");
                int reporter = boot.FindIndex(c => c.StartsWith("CrashReporter::Install", StringComparison.Ordinal));
                int filter = boot.IndexOf("WindowsPlatform::InstallNativeCrashFilter");
                Assert.True(pid >= 0 && reporter > pid && filter > reporter, string.Join(", ", boot));

                List<string> install = Calls(Method(module, "McvsOffline.Embedded.Windows.WindowsPlatform", "InstallNativeCrashFilter"))
                                           .Select(c => c.DeclaringType.Name + "::" + c.Name).ToList();
                Assert.Contains("Win32CrashFilterNative::.ctor", install);
                Assert.Contains("NativeCrashFilter::Install", install);
                Assert.Contains("CrashReporter::AddHook", install);
                Assert.Contains("WindowsPlatform::InstallNativeCrashFilter",
                                Calls(Method(module, "McvsOffline.Embedded.Windows.WindowsPlatform", "InstallCrashHooks")).Select(c => c.DeclaringType.Name + "::" + c.Name));

                MethodDefinition applyGameLog = Method(module, "McvsOffline.Embedded.Windows.WindowsPlatform", "ApplyGameLog");
                if (module.GetType("McvsOffline.Embedded.Diagnostics.GameLogBridge") == null &&
                    applyGameLog.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "game log: bridge not compiled in"))
                {
                    // A PC DLL built without the game's assemblies (CI: no MCVS_PC_REFS) has no game-log bridge (MCVS_GAMELOG).
                    if (TestEnvironment.RequirePc) throw new InvalidOperationException("MCVS_REQUIRE_PC=1 but the PC server DLL was built without the game-log bridge");
                    output.WriteLine("the PC server DLL has no game-log bridge (built without the game's assemblies): its wiring is not checked");
                    return;
                }
                List<string> gameLog = Calls(applyGameLog).Select(c => c.DeclaringType.Name + "::" + c.Name + "/" + c.Parameters.Count).ToList();
                Assert.Contains("GameFatalLines::.ctor/2", gameLog);
                Assert.Contains("GameLogBridge::Apply/6", gameLog);
                // The bridge reads LogEntry.Member and hands Fatal entries to the watcher.
                List<string> entry = Method(module, "McvsOffline.Embedded.Diagnostics.GameLogBridge", "EntryAdded").Body.Instructions
                                         .Select(i => i.Operand as MemberReference).Where(r => r != null).Select(r => r.Name).ToList();
                Assert.Contains("Member", entry);
                Assert.Contains("Fatal", entry);
            }
        }

        [Fact]
        public void NothingCallsIntoInstallOrHdAndThereIsNoThreadDump()
        {
            using (ModuleDefinition module = PcDll())
            {
                if (module == null) return;
                Assert.DoesNotContain(module.Types, t => t.Namespace.StartsWith("McvsOffline.Embedded.Install", StringComparison.Ordinal) ||
                                                         t.Namespace.StartsWith("McvsOffline.Embedded.Hd", StringComparison.Ordinal));
                var targets = module.Types.SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)
                                    .Select(i => i.Operand as MemberReference).Where(r => r != null)
                                    .Select(r => r.DeclaringType == null ? "" : r.DeclaringType.FullName).ToList();
                Assert.DoesNotContain(targets, t => t.StartsWith("McvsOffline.Embedded.Install", StringComparison.Ordinal) ||
                                                    t.StartsWith("McvsOffline.Embedded.Hd", StringComparison.Ordinal));
                TypeDefinition dump = module.GetType("McvsOffline.Embedded.Diagnostics.ThreadDump");
                Assert.NotNull(dump);   // the stub
                Assert.DoesNotContain(dump.Methods, m => m.IsPInvokeImpl);
                // build 32: Capture with a thread filter, EnteredFromNative; build 40 review: Capture with the managed dump's times (and
                // its ManagedDumpTimes type, never filled on PC).
                Assert.Equal(6, dump.Methods.Count(m => m.IsPublic && m.IsStatic));
                Assert.Contains(dump.NestedTypes, t => t.Name == "ManagedDumpTimes");
            }
        }
    }
}
