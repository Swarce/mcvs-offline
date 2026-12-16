using System.Collections.Generic;
using System.IO;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Json;
using Xunit;

namespace McvsOffline.Tests
{
    public class SettingsTests
    {
        [Fact]
        public void MissingFileIsCreatedWithDefaults()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            var s = Settings.Load(path, null);
            Assert.True(File.Exists(path));
            Assert.Equal(51780, s.Port);
            Assert.Equal("127.0.0.1", s.Bind);
            Assert.False(s.UnlockAll);
            Assert.False(s.DevMenu);
            Assert.True(s.InstantBots);
            Assert.False(s.LanMode);
            Assert.Equal(1.0, s.CreditsMultiplier);
            Assert.Equal("game:mcvsoffline", s.SuperCredential);
            Assert.Equal("mcvsoffline", s.SuperPassword);
            var written = MiniJson.ParseObject(File.ReadAllText(path));
            Assert.Equal(51780L, written["port"]);
            Assert.True(written.ContainsKey("economy"));
        }

        [Fact]
        public void UserValuesAndUnknownKeysArePreservedAndNewDefaultsAdded()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            File.WriteAllText(path, "{\"port\":12345,\"unlockAll\":true,\"economy\":{\"creditsMultiplier\":2.5},\"storage\":{\"myModuleKey\":7}}");
            var s = Settings.Load(path, null);
            Assert.Equal(12345, s.Port);
            Assert.True(s.UnlockAll);
            Assert.Equal(2.5, s.CreditsMultiplier);
            Assert.Equal(1.0, s.VersusCoinsMultiplier);
            Assert.Equal(7L, s.GetLong("storage.myModuleKey", 0));
            Assert.True(s.GetBool("storage.absent", true));

            var written = MiniJson.ParseObject(File.ReadAllText(path));
            Assert.Equal(12345L, written["port"]);
            Assert.Equal(7L, JsonPath.Get(written, "storage.myModuleKey"));
            Assert.Equal(1.0, JsonPath.Get(written, "economy.versusCoinsMultiplier")); // new default added
        }

        [Fact]
        public void InvalidFileIsLeftUntouchedAndDefaultsAreUsed()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            File.WriteAllText(path, "{\"port\": 1234,,}");
            var logs = new MemoryLogSink();
            var logger = new Logger();
            logger.AddSink(logs);
            var s = Settings.Load(path, logger.For("settings"));
            Assert.Equal(51780, s.Port);
            Assert.Equal("{\"port\": 1234,,}", File.ReadAllText(path));
            Assert.True(logs.Contains("not a valid JSON object"));

            // The in-memory defaults are never written over the player's file, whoever asks (a host adding its keys).
            Assert.True(s.IsFallback);
            s.Set("embedded.manageArgs", true);
            Assert.Throws<System.InvalidOperationException>(() => s.Save());
            Assert.Equal("{\"port\": 1234,,}", File.ReadAllText(path));
            Assert.True(s.GetBool("embedded.manageArgs", false)); // still usable in memory
        }

        [Fact]
        public void AReadableFileIsNotAFallback()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            Assert.False(Settings.Load(path, null).IsFallback); // created
            Assert.False(Settings.Load(path, null).IsFallback); // read back
            Assert.False(new Settings().IsFallback);
        }

        /// <summary>
        /// Review finding (build 30): the settings page's Reset in builds 28 and 29 stored the then default <c>crm.botNames: true</c>,
        /// and the build-30 default (off) alone did not turn those bots' names off. A stored true without the marker is turned off
        /// once and the marker written; a player who turns it on again keeps it at every later start.
        /// </summary>
        [Fact]
        public void ABuild29BotNamesTrueIsTurnedOffOnceAndAnOnSetAfterwardsIsKept()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            File.WriteAllText(path, "{\"crm\":{\"botNames\":true,\"dailyCapMultiplier\":2}}");
            var logs = new MemoryLogSink();
            var logger = new Logger();
            logger.AddSink(logs);
            var s = Settings.Load(path, logger.For("settings"));
            Assert.False(s.GetBool("crm.botNames", true));
            Assert.False(McvsOffline.Server.Services.Crm.CrmOptions.FromSettings(s, Log.Null).BotNames);
            Assert.True(logs.Contains("crm.botNames turned off once"));
            var written = MiniJson.ParseObject(File.ReadAllText(path));
            Assert.Equal(false, JsonPath.Get(written, "crm.botNames"));
            Assert.Equal(Settings.BotNamesVersion, JsonPath.Get(written, Settings.BotNamesVersionKey));
            Assert.Equal(2L, JsonPath.Get(written, "crm.dailyCapMultiplier"));

            // The player turns Generated bot names on again (the page's save path): it stays on.
            s.SetAndSave(new Dictionary<string, object> { { "crm.botNames", true } });
            var again = Settings.Load(path, null);
            Assert.True(again.GetBool("crm.botNames", false));
            Assert.True(Settings.Load(path, null).GetBool("crm.botNames", false));
        }

        [Fact]
        public void ANewSettingsFileCarriesTheBotNamesMarkerSoALaterOnIsKept()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            var s = Settings.Load(path, null);
            Assert.False(s.GetBool("crm.botNames", false));
            Assert.Equal(Settings.BotNamesVersion, JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), Settings.BotNamesVersionKey));
            s.SetAndSave(new Dictionary<string, object> { { "crm.botNames", true } });
            Assert.True(Settings.Load(path, null).GetBool("crm.botNames", false));

            // A build-29 file that never stored the key gets only the marker; a stored false stays false.
            File.WriteAllText(path, "{\"crm\":{\"botNames\":false}}");
            Assert.False(Settings.Load(path, null).GetBool("crm.botNames", true));
            Assert.Equal(Settings.BotNamesVersion, JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), Settings.BotNamesVersionKey));
        }

        /// <summary>
        /// Build 33 (issue #21): every settings.json before build 33 stored the then default <c>logging.fileLevel: "debug"</c> (every
        /// request and response body in server.log, mid-match too). It becomes "info" once, with one line, and the marker is written;
        /// debug chosen afterwards is kept, and other stored levels are never touched.
        /// </summary>
        [Fact]
        public void AStoredDebugFileLevelBecomesInfoOnceAndALaterDebugIsKept()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            File.WriteAllText(path, "{\"logging\":{\"fileLevel\":\"debug\",\"fileCount\":7},\"crm\":{\"botNamesVersion\":30}}");
            var logs = new MemoryLogSink();
            var logger = new Logger();
            logger.AddSink(logs);
            var s = Settings.Load(path, logger.For("settings"));
            Assert.Equal(LogLevel.Info, s.FileLogLevel);
            Assert.True(logs.Contains("logging.fileLevel changed once from debug to info"));
            var written = MiniJson.ParseObject(File.ReadAllText(path));
            Assert.Equal("info", JsonPath.Get(written, "logging.fileLevel"));
            Assert.Equal(Settings.FileLevelVersion, JsonPath.Get(written, Settings.FileLevelVersionKey));
            Assert.Equal(7L, JsonPath.Get(written, "logging.fileCount"));

            // The player chooses debug again (the page's save path): kept at every later start, with no second line.
            s.SetAndSave(new Dictionary<string, object> { { "logging.fileLevel", "debug" } });
            var again = new MemoryLogSink();
            var logger2 = new Logger();
            logger2.AddSink(again);
            Assert.Equal(LogLevel.Debug, Settings.Load(path, logger2.For("settings")).FileLogLevel);
            Assert.Equal(LogLevel.Debug, Settings.Load(path, null).FileLogLevel);
            Assert.False(again.Contains("fileLevel changed once"));

            // A file without the marker that stored another level keeps it; one without the key gets the new default.
            File.WriteAllText(path, "{\"logging\":{\"fileLevel\":\"warn\"}}");
            Assert.Equal(LogLevel.Warn, Settings.Load(path, null).FileLogLevel);
            Assert.Equal(Settings.FileLevelVersion, JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), Settings.FileLevelVersionKey));
            File.WriteAllText(path, "{\"port\":51780}");
            Assert.Equal(LogLevel.Info, Settings.Load(path, null).FileLogLevel);
            // A new file is written with info and the marker.
            File.Delete(path);
            Assert.Equal(LogLevel.Info, Settings.Load(path, null).FileLogLevel);
            var fresh = MiniJson.ParseObject(File.ReadAllText(path));
            Assert.Equal("info", JsonPath.Get(fresh, "logging.fileLevel"));
            Assert.Equal(Settings.FileLevelVersion, JsonPath.Get(fresh, Settings.FileLevelVersionKey));
            Assert.Equal(Settings.BotNamesVersion, JsonPath.Get(fresh, Settings.BotNamesVersionKey));
        }

        /// <summary>
        /// Build 33: the diagnostics mode runs for <see cref="Settings.DiagnosticsModeStarts"/> starts, counted in settings.json, then
        /// turns its switch off; turning it on again starts a new run; off clears a leftover count.
        /// </summary>
        [Fact]
        public void TheDiagnosticsModeCountsItsStartsThenTurnsItselfOff()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            Assert.Equal(0, Settings.Load(path, null).BeginDiagnosticsModeStart(null));
            Assert.Null(JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), Settings.DiagnosticsModeStartsLeftKey));

            Settings.Load(path, null).SetAndSave(new Dictionary<string, object> { { Settings.DiagnosticsModeKey, true } });
            var logs = new MemoryLogSink();
            var logger = new Logger();
            logger.AddSink(logs);
            for (int start = 1; start <= Settings.DiagnosticsModeStarts; start++)
            {
                var s = Settings.Load(path, null);
                Assert.True(s.GetBool(Settings.DiagnosticsModeKey, false));
                Assert.Equal(start, s.BeginDiagnosticsModeStart(logger.For("settings")));
                Assert.Equal(start, s.DiagnosticsModeStart);
                var file = MiniJson.ParseObject(File.ReadAllText(path));
                Assert.Equal((long)(Settings.DiagnosticsModeStarts - start), JsonPath.Get(file, Settings.DiagnosticsModeStartsLeftKey));
                Assert.Equal(start < Settings.DiagnosticsModeStarts, JsonPath.Get(file, Settings.DiagnosticsModeKey));
            }
            Assert.True(logs.Contains("diagnostics mode, start 1 of 3"));
            Assert.True(logs.Contains("diagnostics mode, start 3 of 3"));
            Assert.True(logs.Contains("turns itself off for the next start"));
            // The fourth start runs without it.
            var after = Settings.Load(path, null);
            Assert.Equal(0, after.BeginDiagnosticsModeStart(null));
            Assert.False(after.GetBool(Settings.DiagnosticsModeKey, true));

            // On again: a new run of 3. Turned off after one start: the count is cleared, so the next on starts at 1 again.
            after.SetAndSave(new Dictionary<string, object> { { Settings.DiagnosticsModeKey, true } });
            Assert.Equal(1, Settings.Load(path, null).BeginDiagnosticsModeStart(null));
            Settings.Load(path, null).SetAndSave(new Dictionary<string, object> { { Settings.DiagnosticsModeKey, false } });
            Assert.Equal(0, Settings.Load(path, null).BeginDiagnosticsModeStart(null));
            Assert.Equal(0L, JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), Settings.DiagnosticsModeStartsLeftKey));
            Settings.Load(path, null).SetAndSave(new Dictionary<string, object> { { Settings.DiagnosticsModeKey, true } });
            Assert.Equal(1, Settings.Load(path, null).BeginDiagnosticsModeStart(null));

            // Build 33 review: saving the switch unchanged (true) keeps the run going; turning it off and on again between two
            // starts (no start that saw it off) still starts a new run of 3.
            Settings.Load(path, null).SetAndSave(new Dictionary<string, object> { { Settings.DiagnosticsModeKey, true } });
            Assert.Equal(2L, JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), Settings.DiagnosticsModeStartsLeftKey));
            Assert.Equal(2, Settings.Load(path, null).BeginDiagnosticsModeStart(null));
            var page = Settings.Load(path, null);
            page.SetAndSave(new Dictionary<string, object> { { Settings.DiagnosticsModeKey, false } });
            Assert.Equal(0L, JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), Settings.DiagnosticsModeStartsLeftKey));
            page.SetAndSave(new Dictionary<string, object> { { Settings.DiagnosticsModeKey, true } });
            Assert.Equal(1, Settings.Load(path, null).BeginDiagnosticsModeStart(null));

            // A count out of range (edited by hand) starts a full run; in-memory settings count without a file.
            File.WriteAllText(path, "{\"diagnostics\":{\"mode\":true,\"modeStartsLeft\":99}}");
            Assert.Equal(1, Settings.Load(path, null).BeginDiagnosticsModeStart(null));
            var memory = new Settings();
            memory.Set(Settings.DiagnosticsModeKey, true);
            Assert.Equal(1, memory.BeginDiagnosticsModeStart(null));
        }

        /// <summary>Build 33: a broken settings.json is never written, the diagnostics mode's count neither.</summary>
        [Fact]
        public void TheDiagnosticsModeLeavesABrokenFileAlone()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            File.WriteAllText(path, "{ broken");
            var s = Settings.Load(path, null);
            Assert.True(s.IsFallback);
            Assert.Equal(0, s.BeginDiagnosticsModeStart(null));
            Assert.Equal("{ broken", File.ReadAllText(path));
        }

        [Fact]
        public void OverridesWinButAreNeverSaved()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            var s = Settings.Load(path, null);
            s.Override("port", 0L);
            s.Override("economy", MiniJson.ParseObject("{\"creditsMultiplier\":3}"));
            Assert.Equal(0, s.Port);
            Assert.Equal(3.0, s.CreditsMultiplier);
            s.Set("devMenu", true);
            s.Save();
            var written = MiniJson.ParseObject(File.ReadAllText(path));
            Assert.Equal(51780L, written["port"]);
            Assert.Equal(true, written["devMenu"]);
            Assert.Equal(0L, JsonPath.Get(s.Snapshot(), "port"));
        }

        [Fact]
        public void ObjectOverridesMergeIntoTheFileInsteadOfHidingIt()
        {
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            File.WriteAllText(path, "{\"assets\":{\"couponsEnabled\":true,\"coupons\":{\"A\":1}},\"economy\":{\"xpMultiplier\":4}}");
            var s = Settings.Load(path, null);

            // A parent override only replaces the keys it names (CONTENT request): deeper paths fall through.
            s.Override("assets", MiniJson.ParseObject("{\"couponsEnabled\":false}"));
            Assert.False(s.GetBool("assets.couponsEnabled", true));
            Assert.Equal(1L, s.GetLong("assets.coupons.A", 0));

            // A child override is visible through its parent object and the snapshot.
            s.Override("economy.priceMultiplier", 2.5);
            Dictionary<string, object> economy = s.GetObject("economy");
            Assert.Equal(2.5, economy["priceMultiplier"]);
            Assert.Equal(4L, economy["xpMultiplier"]);
            Assert.Equal(2.5, JsonPath.Get(s.Snapshot(), "economy.priceMultiplier"));

            // A scalar override over an object replaces it; later overrides apply on top, and Set stays visible.
            s.Override("economy", 7L);
            Assert.Equal(7L, s.Get("economy"));
            s.Set("devMenu", true);
            Assert.True(s.DevMenu);
            Assert.Equal(7L, s.Get("economy"));
        }

        /// <summary>
        /// The Cosmetic crate's opt-out is discoverable (docs/design/economy-collector.md §4.4, O7): a new settings.json has
        /// <c>economy.collector.enabled: true</c> and nothing else of the collector; an existing file gets it added and keeps
        /// its own collector keys; the plain opt-out (<c>"collector": false</c>) is kept and read as off.
        /// </summary>
        [Fact]
        public void CreateDefaultsHasCollectorEnabled()
        {
            Dictionary<string, object> defaults = Settings.CreateDefaults();
            Assert.Equal(true, JsonPath.Get(defaults, "economy.collector.enabled"));
            Assert.Single((Dictionary<string, object>)JsonPath.Get(defaults, "economy.collector"));
            Assert.True(McvsOffline.Server.Services.Crm.Collector.CollectorOptions.FromSettings(new Settings(), null).Enabled);

            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            Settings.Load(path, null);
            Assert.Equal(true, JsonPath.Get(MiniJson.ParseObject(File.ReadAllText(path)), "economy.collector.enabled"));

            File.WriteAllText(path, "{\"economy\":{\"xpMultiplier\":2,\"collector\":{\"itemsPerCrate\":3}}}");
            var s = Settings.Load(path, null);
            var written = MiniJson.ParseObject(File.ReadAllText(path));
            Assert.Equal(true, JsonPath.Get(written, "economy.collector.enabled"));
            Assert.Equal(3L, JsonPath.Get(written, "economy.collector.itemsPerCrate"));
            Assert.Equal(2L, JsonPath.Get(written, "economy.xpMultiplier"));
            Assert.Equal(3, McvsOffline.Server.Services.Crm.Collector.CollectorOptions.FromSettings(s, null).ItemsPerCrate);

            foreach (string optOut in new[] { "{\"economy\":{\"collector\":false}}", "{\"economy\":{\"collector\":{\"enabled\":false}}}" })
            {
                File.WriteAllText(path, optOut);
                s = Settings.Load(path, null);
                Assert.False(McvsOffline.Server.Services.Crm.Collector.CollectorOptions.FromSettings(s, null).Enabled, optOut);
                Assert.DoesNotContain("\"enabled\":true", File.ReadAllText(path).Replace(" ", ""));
            }
        }

        [Fact]
        public void ValuesThatWouldBreakCmdArgsFallBackToDefaults()
        {
            // The Controller splits lobbyconfigs cmd_args on '-' (verify-C2 §1.4).
            using var dir = new TempDir();
            string path = dir.Combine("settings.json");
            File.WriteAllText(path, "{\"superCredential\":\"game:mcvs-offline\",\"superPassword\":\"has space\",\"dataCenter\":\"\"}");
            var s = Settings.Load(path, null);
            Assert.Equal(Settings.DefaultSuperCredential, s.SuperCredential);
            Assert.Equal(Settings.DefaultSuperPassword, s.SuperPassword);
            Assert.Equal(Settings.DefaultDataCenter, s.DataCenter);
            Assert.Contains("game:mcvs-offline", File.ReadAllText(path)); // the player's file is not rewritten
            Assert.True(Settings.IsCmdArgSafe("http://127.0.0.1:51780/"));
            Assert.False(Settings.IsCmdArgSafe("mcvs-stub"));
        }
    }
}
