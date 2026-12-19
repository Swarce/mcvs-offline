using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using McvsOffline.Server;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Json;
using McvsOffline.Server.Services.Admin;
using McvsOffline.Server.Services.Storage;
using Xunit;

namespace McvsOffline.Tests.Admin
{
    /// <summary>GET/POST settings, reset, file, repair and codes over McvsServer.Handle (design §4.4).</summary>
    public class SettingsApiTests
    {
        private sealed class Rig : IDisposable
        {
            private readonly TempDir dir = new TempDir();

            public Rig(string settingsJson = null)
            {
                Directory.CreateDirectory(DataDir);
                if (settingsJson != null) File.WriteAllText(SettingsPath, settingsJson);
                Logs = new MemoryLogSink();
                Server = AdminTestClient.CreateServer(DataDir, Logs);
                Client = new AdminTestClient(Server);
                Client.OpenSession();
            }

            public string DataDir => dir.Combine("data");
            public string SettingsPath => dir.Combine("data", "settings.json");
            public McvsServer Server { get; }
            public AdminTestClient Client { get; }
            public MemoryLogSink Logs { get; }
            public AdminApi Api => Server.Context.Features.Get<AdminApi>();

            public Dictionary<string, object> Disk() => MiniJson.ParseObject(File.ReadAllText(SettingsPath));

            public McvsOffline.Server.Core.Http.HttpResponse Save(Dictionary<string, object> changes, bool force = false, string fingerprint = null)
            {
                var body = new Dictionary<string, object> { ["changes"] = changes, ["force"] = force };
                if (fingerprint != null) body["fingerprint"] = fingerprint;
                return Client.Post("settings", body);
            }

            public void Dispose()
            {
                Server.Dispose();
                dir.Dispose();
            }
        }

        private static Dictionary<string, object> Entry(Dictionary<string, object> settings, string key)
        {
            foreach (Dictionary<string, object> group in ((List<object>)settings["groups"]).Cast<Dictionary<string, object>>())
            foreach (Dictionary<string, object> entry in ((List<object>)group["keys"]).Cast<Dictionary<string, object>>())
                if ((string)entry["key"] == key) return entry;
            return null;
        }

        [Fact]
        public void GetDescribesEveryGroupWithValues()
        {
            using var rig = new Rig();
            var body = AdminTestClient.Json(rig.Client.Get("settings"));
            Assert.Equal(rig.SettingsPath, body["file"]);
            Assert.Equal(false, body["fallback"]);
            Assert.Null(body["error"]);
            Assert.Matches("^[0-9]+:[0-9]+$", (string)body["fingerprint"]);
            Assert.Empty((List<object>)body["restartPending"]);
            var groups = ((List<object>)body["groups"]).Cast<Dictionary<string, object>>().ToList();
            Assert.Equal(new[] { "gameplay", "graphics", "economy", "unlocks", "liveops", "diagnostics", "page", "advanced" }, groups.Select(g => (string)g["id"]));
            Assert.Equal("Graphics", groups[1]["label"]);
            Assert.Equal("Unlocks & codes", groups[3]["label"]);

            var coins = Entry(body, "economy.versusCoinsMultiplier");
            Assert.Equal("number", coins["type"]);
            Assert.Equal(0.1, coins["min"]);
            Assert.Equal(20.0, coins["max"]);
            Assert.Equal(1.0, coins["value"]);
            Assert.Equal(1.0, coins["default"]);
            Assert.Equal("menu", coins["apply"]);
            Assert.Equal(true, coins["editable"]);
            Assert.True(coins.ContainsKey("confirm"));
            Assert.Equal(400L, Entry(body, "unlocks.batchSize")["value"]);
            var crate = Entry(body, "economy.collector.enabled");
            Assert.Equal(("bool", true, true, "menu"), ((string)crate["type"], crate["value"], crate["default"], (string)crate["apply"]));
            var items = Entry(body, "economy.collector.itemsPerCrate");
            Assert.Equal(("int", 5L, 5L, 1L, 10L, 1L, "menu"),
                         ((string)items["type"], items["value"], items["default"], items["min"], items["max"], items["step"], (string)items["apply"]));
            var economy = (List<object>)groups[2]["keys"];
            Assert.Equal(new[] { "economy.collector.enabled", "economy.collector.itemsPerCrate" },
                         economy.Cast<Dictionary<string, object>>().Select(k => (string)k["key"]).Where(k => k.StartsWith("economy.collector.")));
            Assert.Equal("enable", Entry(body, "devMenu")["confirmWhen"]);

            var password = Entry(body, "superPassword");
            Assert.Equal(false, password["editable"]);
            Assert.Equal("\u2022\u2022\u2022\u2022 (default)", password["display"]);
            Assert.False(password.ContainsKey("value"));
            Assert.Equal("not set", Entry(body, "crm.overlay")["display"]);
            Assert.Equal(51780L, Entry(body, "port")["value"]);
            Assert.DoesNotContain("mcvsoffline\"", rig.Client.Get("settings").BodyText.Replace("game:mcvsoffline\"", ""));

            var presets = ((List<object>)body["presets"]).Cast<Dictionary<string, object>>().ToList();
            var relaxed = (Dictionary<string, object>)presets.Single(p => (string)p["id"] == "relaxed")["values"];
            Assert.Equal(0.5, relaxed["economy.priceMultiplier"]);
        }

        /// <summary>
        /// Build 37: GET settings keeps every field an older page reads (file, fallback, error, fingerprint, restartPending, groups
        /// with their keys and fields, presets) and adds the new page's layout, a summary per key and the diagnostics mode's
        /// remaining starts. A master's state follows the saved values; the appearance keys save like any other key.
        /// </summary>
        /// <summary>
        /// Build 39 (the device report's item 6: a physics A/B left in settings.json confounded a tester's two runs): GET settings names
        /// the physics keys away from their defaults; the page may write each of them only with its default (the normal Save, or
        /// settings/reset), and any other value stays "not editable".
        /// </summary>
        [Fact]
        public void LeftoverPhysicsKeysCanOnlyBeResetToTheirDefaults()
        {
            using var rig = new Rig("{\"embedded\": {\"physics\": {\"serverMultithreaded\": true, \"stepGateMode\": \"Auto\", \"stepGate\": true}}}");
            var body = AdminTestClient.Json(rig.Client.Get("settings"));
            var reset = (Dictionary<string, object>)body["physicsReset"];
            var differs = ((List<object>)reset["differs"]).Cast<Dictionary<string, object>>().ToList();
            Assert.Equal(new[] { "embedded.physics.serverMultithreaded", "embedded.physics.stepGateMode" }, differs.Select(d => (string)d["key"]));
            Assert.Equal("true", differs[0]["value"]);
            Assert.Equal("false", differs[0]["default"]);
            // Build 39 review: a text value without JSON quotes, as the host's WARN writes it.
            Assert.Equal("Auto", differs[1]["value"]);
            Assert.Equal("always", differs[1]["default"]);
            var defaults = (Dictionary<string, object>)reset["defaults"];
            Assert.Equal(false, defaults["embedded.physics.serverMultithreaded"]);
            Assert.Equal("always", defaults["embedded.physics.stepGateMode"]);
            Assert.Equal(2000L, defaults["embedded.physics.stepGateTimeoutMs"]);
            Assert.Equal("restart", Entry(body, "embedded.physics.serverMultithreaded")["apply"]);

            // Any other value: not editable, nothing written.
            var refused = rig.Save(new Dictionary<string, object> { ["embedded.physics.serverMultithreaded"] = true });
            Assert.Equal(400, refused.StatusCode);
            Assert.Equal("not_editable", AdminTestClient.At(refused, "error"));
            Assert.Equal(400, rig.Save(new Dictionary<string, object> { ["embedded.physics.stepGateTimeoutMs"] = 5L }).StatusCode);
            Assert.Equal(true, JsonPath.Get(rig.Disk(), "embedded.physics.serverMultithreaded"));

            // The defaults, as the page stages them: saved, restart keys, logged; then nothing is left over.
            var saved = rig.Save(new Dictionary<string, object> { ["embedded.physics.serverMultithreaded"] = false, ["embedded.physics.stepGateMode"] = "always" });
            Assert.Equal(200, saved.StatusCode);
            Assert.Equal(true, AdminTestClient.At(saved, "restartRequired"));
            Assert.Equal(false, JsonPath.Get(rig.Disk(), "embedded.physics.serverMultithreaded"));
            Assert.Equal("always", JsonPath.Get(rig.Disk(), "embedded.physics.stepGateMode"));
            body = AdminTestClient.Json(rig.Client.Get("settings"));
            Assert.Null(body["physicsReset"]);
            Assert.Contains("embedded.physics.serverMultithreaded", ((List<object>)body["restartPending"]).Cast<string>());
            Assert.True(rig.Server.Context.Logger.Flush(5000));
            Assert.Contains(rig.Logs.Snapshot(), e => e.Message == "admin: settings embedded.physics.serverMultithreaded true -> false (restart)");

            // settings/reset takes them too.
            rig.Server.Context.Settings.Set("embedded.physics.clientMultithreaded", false);
            var reply = rig.Client.Post("settings/reset", new Dictionary<string, object> { ["keys"] = new List<object> { "embedded.physics.clientMultithreaded" } });
            Assert.Equal(200, reply.StatusCode);
            Assert.Equal(true, JsonPath.Get(rig.Disk(), "embedded.physics.clientMultithreaded"));
        }

        [Fact]
        public void TheOldFieldsStayAndTheLayoutIsAdded()
        {
            using var rig = new Rig();
            var body = AdminTestClient.Json(rig.Client.Get("settings"));
            foreach (string field in new[] { "file", "fallback", "error", "fingerprint", "restartPending", "groups", "presets" })
                Assert.True(body.ContainsKey(field), field);
            var oldFields = new[] { "key", "label", "help", "type", "default", "apply", "editable", "confirm", "confirmWhen", "backupBefore", "value" };
            int keys = 0;
            foreach (Dictionary<string, object> group in ((List<object>)body["groups"]).Cast<Dictionary<string, object>>())
            {
                Assert.Equal(new[] { "id", "label", "keys" }, group.Keys);
                if ((string)group["id"] == "advanced") continue;
                foreach (Dictionary<string, object> entry in ((List<object>)group["keys"]).Cast<Dictionary<string, object>>())
                {
                    foreach (string field in oldFields) Assert.True(entry.ContainsKey(field), entry["key"] + "." + field);
                    Assert.False(string.IsNullOrEmpty((string)entry["summary"]), (string)entry["key"]);
                    keys++;
                }
            }
            Assert.Equal(SettingsSchema.Keys.Count - 1, keys);   // all but the PC's frame rate limit (no host: not Windows)
            Assert.Null(body["diagnosticsModeStartsLeft"]);

            var layout = (Dictionary<string, object>)body["layout"];
            Assert.Equal(1L, layout["version"]);
            var tabs = ((List<object>)layout["tabs"]).Cast<Dictionary<string, object>>().Select(t => (string)t["id"]).ToList();
            Assert.Equal(new[] { "gameplay", "graphics", "progress", "system", "bots", "graphicsDetails", "economy", "liveops", "menus",
                                 "diagnostics", "saves", "advanced", "developer" }, tabs);
            string State(Dictionary<string, object> b, string id) =>
                (string)((List<object>)((Dictionary<string, object>)b["layout"])["masters"]).Cast<Dictionary<string, object>>().Single(m => (string)m["id"] == id)["state"];
            Assert.Equal("on", State(body, "dynamicBots"));
            Assert.Equal("on", State(body, "fasterMatchStart"));
            Assert.Equal("standard", State(body, "rewardsPace"));
            Assert.Equal("off", State(body, "bugReportMode"));

            Assert.Equal(200, rig.Save(new Dictionary<string, object>
            {
                ["embedded.bots.emotes"] = "off", ["economy.versusCoinsMultiplier"] = 5.0, ["admin.appearance"] = "solid", ["admin.motion"] = "reduced",
            }).StatusCode);
            body = AdminTestClient.Json(rig.Client.Get("settings"));
            Assert.Equal("custom", State(body, "dynamicBots"));
            Assert.Equal("on", State(body, "fasterMatchStart"));   // build 38: the spawn speedups are not Dynamic bots
            Assert.Equal("fast", State(body, "rewardsPace"));
            Assert.Equal("solid", JsonPath.Get(rig.Disk(), "admin.appearance"));
            Assert.Equal("reduced", Entry(body, "admin.motion")["value"]);
            Assert.DoesNotContain("admin.appearance", ((List<object>)body["restartPending"]).Cast<string>());   // applies at once

            rig.Server.Context.Settings.Set(Settings.DiagnosticsModeStartsLeftKey, 2L);
            Assert.Equal(2L, AdminTestClient.Json(rig.Client.Get("settings"))["diagnosticsModeStartsLeft"]);
        }

        [Fact]
        public void PostWritesSettingsJsonAndLogsEachChange()
        {
            using var rig = new Rig();
            var response = rig.Save(new Dictionary<string, object> { ["economy.versusCoinsMultiplier"] = 2.0, ["instantBots"] = false });
            Assert.Equal(200, response.StatusCode);
            var body = AdminTestClient.Json(response);
            Assert.Equal(true, body["ok"]);
            Assert.Equal(false, body["restartRequired"]);
            Assert.Null(body["backup"]);
            Assert.Null(body["overwrittenCopy"]);
            var applied = ((List<object>)body["applied"]).Cast<Dictionary<string, object>>().ToList();
            Assert.Contains(applied, a => (string)a["key"] == "economy.versusCoinsMultiplier" && (string)a["apply"] == "menu");

            var disk = rig.Disk();
            Assert.Equal(2.0, JsonPath.Get(disk, "economy.versusCoinsMultiplier"));
            Assert.Equal(false, disk["instantBots"]);
            Assert.Equal(2.0, rig.Server.Context.Settings.VersusCoinsMultiplier);
            Assert.Equal(2.0, Entry((Dictionary<string, object>)body["settings"], "economy.versusCoinsMultiplier")["value"]);
            Assert.True(rig.Logs.Contains("admin: settings economy.versusCoinsMultiplier 1 -> 2 (menu)"));
            Assert.True(rig.Logs.Contains("admin: settings instantBots true -> false (menu)"));

            // Nested keys are created where needed.
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["storage.backups.keep"] = 5L, ["geo.country"] = "DE" }).StatusCode);
            Assert.Equal(5L, JsonPath.Get(rig.Disk(), "storage.backups.keep"));
            Assert.Equal("DE", JsonPath.Get(rig.Disk(), "geo.country"));
        }

        /// <summary>
        /// The Cosmetic crate's keys are written nested into economy.collector and the collector reads them at the next
        /// CRM fetch (apply "menu"); a stored kill switch the collector cannot read is shown off (O7), flagged.
        /// </summary>
        [Fact]
        public void TheCosmeticCrateKeysReachTheCollector()
        {
            using (var rig = new Rig())
            {
                var response = rig.Save(new Dictionary<string, object> { ["economy.collector.itemsPerCrate"] = 3L, ["economy.collector.enabled"] = false });
                Assert.Equal(200, response.StatusCode);
                var applied = ((List<object>)AdminTestClient.Json(response)["applied"]).Cast<Dictionary<string, object>>().ToList();
                Assert.All(applied, a => Assert.Equal("menu", (string)a["apply"]));
                Assert.Equal(3L, JsonPath.Get(rig.Disk(), "economy.collector.itemsPerCrate"));
                Assert.Equal(false, JsonPath.Get(rig.Disk(), "economy.collector.enabled"));
                var options = McvsOffline.Server.Services.Crm.Collector.CollectorRuntime.For(rig.Server.Context).Options;
                Assert.Equal(3, options.ItemsPerCrate);
                Assert.False(options.Enabled);
                Assert.False(rig.Save(new Dictionary<string, object> { ["economy.collector.itemsPerCrate"] = 11L }).StatusCode == 200);
            }

            using (var rig = new Rig("{\"economy\":{\"collector\":{\"enabled\":\"maybe\"}}}"))
            {
                var entry = Entry(AdminTestClient.Json(rig.Client.Get("settings")), "economy.collector.enabled");
                Assert.Equal(false, entry["value"]);
                Assert.Equal(true, entry["invalidStored"]);
                Assert.Equal("settings.json holds \"maybe\", which the server cannot read as on or off: the Cosmetic crate is off.", entry["invalidNote"]);
                Assert.False(McvsOffline.Server.Services.Crm.Collector.CollectorRuntime.For(rig.Server.Context).Options.Enabled);
            }
        }

        /// <summary>
        /// The kill switch's shorthand <c>"collector": false</c> (ECONOMY.md §5): the page shows the crate off, and saving
        /// the item count keeps it off (economy.collector becomes {"enabled": false, "itemsPerCrate": N}). A collector
        /// value the server cannot read is shown off, flagged, and kept off the same way (O7).
        /// </summary>
        [Theory]
        [InlineData("false", false, false)]
        [InlineData("\"off\"", false, true)]
        [InlineData("\"maybe\"", false, true)]
        [InlineData("2.5", false, true)]
        [InlineData("true", true, false)]
        public void TheKillSwitchShorthandSurvivesAnItemsEdit(string collector, bool enabled, bool flagged)
        {
            using var rig = new Rig("{\"economy\":{\"collector\":" + collector + "}}");
            var runtime = McvsOffline.Server.Services.Crm.Collector.CollectorRuntime.For(rig.Server.Context);
            Assert.Equal(enabled, runtime.Options.Enabled);
            var settings = AdminTestClient.Json(rig.Client.Get("settings"));
            var entry = Entry(settings, "economy.collector.enabled");
            Assert.Equal(enabled, entry["value"]);
            Assert.Equal(flagged, entry.ContainsKey("invalidStored"));
            Assert.Equal(5L, Entry(settings, "economy.collector.itemsPerCrate")["value"]);

            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.collector.itemsPerCrate"] = 3L }).StatusCode);
            Assert.Equal(enabled, JsonPath.Get(rig.Disk(), "economy.collector.enabled"));
            Assert.Equal(3L, JsonPath.Get(rig.Disk(), "economy.collector.itemsPerCrate"));
            Assert.Equal(enabled, runtime.Options.Enabled);
            Assert.Equal(3, runtime.Options.ItemsPerCrate);
            Assert.True(rig.Logs.Contains("admin: settings economy.collector " + collector + " is written as an object with enabled = "
                                          + (enabled ? "true" : "false") + " (the kill switch kept)"));
            settings = AdminTestClient.Json(rig.Client.Get("settings"));
            Assert.Equal(enabled, Entry(settings, "economy.collector.enabled")["value"]);
            Assert.False(Entry(settings, "economy.collector.enabled").ContainsKey("invalidStored"));

            // A reset of the item count goes the same way.
            Assert.Equal(200, rig.Client.Post("settings/reset", new Dictionary<string, object> { ["keys"] = new List<object> { "economy.collector.itemsPerCrate" } }).StatusCode);
            Assert.Equal(enabled, runtime.Options.Enabled);
        }

        /// <summary>The page shows the item count the collector uses: a numeric string, a clamped value, flagged.</summary>
        [Fact]
        public void TheItemCountIsShownAsTheCollectorReadsIt()
        {
            using (var rig = new Rig("{\"economy\":{\"collector\":{\"itemsPerCrate\":\"8\"}}}"))
            {
                var entry = Entry(AdminTestClient.Json(rig.Client.Get("settings")), "economy.collector.itemsPerCrate");
                Assert.Equal(8L, entry["value"]);
                Assert.Equal(true, entry["invalidStored"]);
                Assert.Equal(8, McvsOffline.Server.Services.Crm.Collector.CollectorRuntime.For(rig.Server.Context).Options.ItemsPerCrate);
            }
            using (var rig = new Rig("{\"economy\":{\"collector\":{\"itemsPerCrate\":15}}}"))
            {
                var entry = Entry(AdminTestClient.Json(rig.Client.Get("settings")), "economy.collector.itemsPerCrate");
                Assert.Equal(10L, entry["value"]);
                Assert.Equal("settings.json holds 15; the server uses 10.", entry["invalidNote"]);
                Assert.Equal(10, McvsOffline.Server.Services.Crm.Collector.CollectorRuntime.For(rig.Server.Context).Options.ItemsPerCrate);
            }
        }

        /// <summary>
        /// A settings.json the server cannot parse leaves the kill switch unreadable: the Cosmetic crate is off (O7) until
        /// the file is repaired, which starts from the defaults (on).
        /// </summary>
        [Fact]
        public void ABrokenFileSwitchesTheCosmeticCrateOff()
        {
            using var rig = new Rig("{\"economy\":{\"collector\":{\"enabled\":false}}, \"instantBots\": true,, }");
            var runtime = McvsOffline.Server.Services.Crm.Collector.CollectorRuntime.For(rig.Server.Context);
            Assert.True(rig.Server.Context.Settings.IsFallback);
            Assert.False(runtime.Options.Enabled);
            var entry = Entry(AdminTestClient.Json(rig.Client.Get("settings")), "economy.collector.enabled");
            Assert.Equal(false, entry["value"]);
            Assert.Equal("settings.json cannot be read, so the Cosmetic crate is off until it is repaired.", entry["invalidNote"]);

            Assert.Equal(200, rig.Client.Post("settings/repair", new Dictionary<string, object> { ["confirm"] = "move-aside" }).StatusCode);
            Assert.True(runtime.Options.Enabled);
        }

        [Fact]
        public void OneBadValueWritesNothing()
        {
            using var rig = new Rig();
            string before = File.ReadAllText(rig.SettingsPath);
            var response = rig.Save(new Dictionary<string, object>
            {
                ["economy.xpMultiplier"] = 3.0,
                ["liveops.seasonDays"] = 99L,
                ["geo.country"] = "germany",
            });
            Assert.Equal(400, response.StatusCode);
            Assert.Equal("invalid", AdminTestClient.At(response, "error"));
            var problems = ((List<object>)AdminTestClient.At(response, "details.problems")).Cast<Dictionary<string, object>>().ToList();
            Assert.Equal(new[] { "liveops.seasonDays", "geo.country" }, problems.Select(p => (string)p["key"]));
            Assert.All(problems, p => Assert.False(string.IsNullOrEmpty((string)p["message"])));
            Assert.Equal(before, File.ReadAllText(rig.SettingsPath));
            Assert.Equal(1.0, rig.Server.Context.Settings.XpMultiplier);
        }

        [Theory]
        [InlineData("port")]
        [InlineData("superPassword")]
        [InlineData("crm.overlay")]
        [InlineData("security.hostCheck")]
        [InlineData("admin.enabled")]
        [InlineData("no.such.key")]
        public void KeysOutsideTheAllowlistAreRefused(string key)
        {
            using var rig = new Rig();
            string before = File.ReadAllText(rig.SettingsPath);
            var response = rig.Save(new Dictionary<string, object> { [key] = 1L, ["economy.xpMultiplier"] = 2.0 });
            Assert.Equal(400, response.StatusCode);
            Assert.Equal("not_editable", AdminTestClient.At(response, "error"));
            Assert.Equal(new List<object> { key }, AdminTestClient.At(response, "details.keys"));
            Assert.Equal(before, File.ReadAllText(rig.SettingsPath));
        }

        [Fact]
        public void AnExternalEditIsNotOverwrittenWithoutForce()
        {
            using var rig = new Rig();
            string fingerprint = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");

            var edited = rig.Disk();
            edited["handEdited"] = "by the player on a PC";
            File.WriteAllText(rig.SettingsPath, MiniJson.Serialize(edited, true));
            File.SetLastWriteTimeUtc(rig.SettingsPath, DateTime.UtcNow.AddSeconds(5));

            var conflict = rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }, fingerprint: fingerprint);
            Assert.Equal(409, conflict.StatusCode);
            Assert.Equal("file_changed", AdminTestClient.At(conflict, "error"));
            Assert.Equal("by the player on a PC", rig.Disk()["handEdited"]);

            var forced = rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }, force: true, fingerprint: fingerprint);
            Assert.Equal(200, forced.StatusCode);
            string copy = (string)AdminTestClient.At(forced, "overwrittenCopy");
            Assert.StartsWith("settings.json.bak-", copy);
            Assert.Contains("by the player on a PC", File.ReadAllText(Path.Combine(rig.DataDir, copy)));
            Assert.Equal(2.0, JsonPath.Get(rig.Disk(), "economy.xpMultiplier"));
            Assert.False(rig.Disk().ContainsKey("handEdited"));

            // The page's own save is the new reference: no conflict now; an old fingerprint is one, though.
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 3.0 }).StatusCode);
            Assert.Equal(409, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 4.0 }, fingerprint: fingerprint).StatusCode);
        }

        /// <summary>
        /// Build 37 (the owner's build-36 log: the game's PERFORMANCE page saved graphics.msaa, then the page's Save got 409, a WARN
        /// "edited outside the page" and a needless .bak): a save through the same Settings object (the game's settings menu, the
        /// host) is no conflict, for a page loaded before or after it; an edit outside the process still is.
        /// </summary>
        [Fact]
        public void TheGamesOwnSettingsWritesAreNoConflict()
        {
            using var rig = new Rig();
            string before = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");
            var settings = rig.Server.Context.Settings;

            // The game's own menu saves (a later mtime, as on the phone).
            settings.SetAndSave(new Dictionary<string, object> { ["graphics.msaa"] = "x2" });
            File.SetLastWriteTimeUtc(rig.SettingsPath, DateTime.UtcNow.AddSeconds(3));
            settings.SetAndSave(new Dictionary<string, object> { ["graphics.msaa"] = "x4" });

            // A page loaded before the game's save: its old fingerprint is still good; nothing kept, no WARN.
            var saved = rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }, fingerprint: before);
            Assert.Equal(200, saved.StatusCode);
            Assert.Null(AdminTestClient.At(saved, "overwrittenCopy"));
            Assert.Empty(Directory.GetFiles(rig.DataDir, "settings.json.bak-*"));
            Assert.Equal("x4", JsonPath.Get(rig.Disk(), "graphics.msaa"));            // the game's write is kept
            Assert.Equal(2.0, JsonPath.Get(rig.Disk(), "economy.xpMultiplier"));
            Assert.True(rig.Logs.Contains("settings.json was saved by the game"));
            Assert.DoesNotContain(rig.Logs.Snapshot(), e => e.Level == LogLevel.Warn && e.Message.Contains("settings"));

            // A page loaded after the game's save gets the new stamp.
            settings.SetAndSave(new Dictionary<string, object> { ["graphics.msaa"] = "off" });
            File.SetLastWriteTimeUtc(rig.SettingsPath, DateTime.UtcNow.AddSeconds(6));
            settings.SetAndSave(new Dictionary<string, object> { ["graphics.msaa"] = "x2" });
            string after = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");
            Assert.Equal(Settings.StampOf(rig.SettingsPath), after);
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 3.0 }, fingerprint: after).StatusCode);

            // An edit outside the process is still a conflict.
            string now = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");
            File.AppendAllText(rig.SettingsPath, " ");
            File.SetLastWriteTimeUtc(rig.SettingsPath, DateTime.UtcNow.AddSeconds(9));
            Assert.Equal(409, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 4.0 }, fingerprint: now).StatusCode);
        }

        /// <summary>
        /// Build 37 review: the fingerprints remembered from the game's own saves stop counting once the page itself saves. Page A
        /// loads, the game saves, page B saves: A's old fingerprint is a conflict now (it would overwrite B's values otherwise).
        /// </summary>
        [Fact]
        public void APageSaveEndsTheGraceForFingerprintsOlderThanTheGamesSave()
        {
            using var rig = new Rig();
            string pageA = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");
            var settings = rig.Server.Context.Settings;
            settings.SetAndSave(new Dictionary<string, object> { ["graphics.msaa"] = "x2" });
            File.SetLastWriteTimeUtc(rig.SettingsPath, DateTime.UtcNow.AddSeconds(3));
            settings.SetAndSave(new Dictionary<string, object> { ["graphics.msaa"] = "x4" });

            string pageB = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");
            Assert.NotEqual(pageA, pageB);
            settings.SetAndSave(new Dictionary<string, object> { ["graphics.msaa"] = "off" });  // the game again: B's stamp is remembered too
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }, fingerprint: pageB).StatusCode);

            var late = rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 5.0 }, fingerprint: pageA);
            Assert.Equal(409, late.StatusCode);
            Assert.Equal("file_changed", AdminTestClient.At(late, "error"));
            Assert.Equal(409, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 5.0 }, fingerprint: pageB).StatusCode);
            Assert.Equal(2.0, JsonPath.Get(rig.Disk(), "economy.xpMultiplier"));
            Assert.Empty(Directory.GetFiles(rig.DataDir, "settings.json.bak-*"));
        }

        /// <summary>Build 37 review: after a Repair, a fingerprint from before it (or remembered from a game save) is a conflict.</summary>
        [Fact]
        public void ARepairEndsTheGraceForOldFingerprints()
        {
            const string broken = "{\n  \"economy\": { oops }\n}\n";
            using var rig = new Rig(broken);
            string before = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");
            Assert.Equal(200, rig.Client.Post("settings/repair", new Dictionary<string, object> { ["confirm"] = "move-aside" }).StatusCode);
            Assert.Equal(409, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }, fingerprint: before).StatusCode);
            string after = (string)AdminTestClient.At(rig.Client.Get("settings"), "fingerprint");
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }, fingerprint: after).StatusCode);
        }

        [Fact]
        public void ForcedOverwritesKeepTheNewestThreeCopies()
        {
            using var rig = new Rig();
            var clock = rig.Server.Context.Clock;
            for (int i = 0; i < 5; i++)
            {
                File.AppendAllText(rig.SettingsPath, " ");
                File.SetLastWriteTimeUtc(rig.SettingsPath, DateTime.UtcNow.AddSeconds(10 + i));
                Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 1.0 + i }, force: true).StatusCode);
            }
            Assert.Equal(3, Directory.GetFiles(rig.DataDir, "settings.json.bak-*").Length);
        }

        /// <summary>
        /// Build 39 review: the host's copy of a save line (bootstrap.log, which testers post) prints a free-text value as its length
        /// only; a bool, a number and a key's fixed choice as they are. server.log keeps the value.
        /// </summary>
        [Fact]
        public void TheHostCopyOfASaveLinePrintsFreeTextAsItsLength()
        {
            using var rig = new Rig();
            var host = new FakeAdminHost();
            rig.Server.Context.Features.Set<IAdminHost>(host);
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["geo.country"] = "DE" }).StatusCode);
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["embedded.bots.emotes"] = "lively", ["devMenu"] = true }).StatusCode);
            List<string> lines = host.HostLines;
            Assert.Contains("admin: settings geo.country (text, 2 chars) -> (text, 2 chars) (restart)", lines);
            Assert.DoesNotContain(lines, l => l.Contains("DE"));
            Assert.Contains(lines, l => l.StartsWith("admin: settings embedded.bots.emotes \"normal\" -> \"lively\" (", StringComparison.Ordinal));
            Assert.Contains(lines, l => l.StartsWith("admin: settings devMenu false -> true (", StringComparison.Ordinal));
            Assert.True(rig.Server.Context.Logger.Flush(5000));
            Assert.Contains(rig.Logs.Snapshot(), e => e.Message.StartsWith("admin: settings geo.country \"US\" -> \"DE\"", StringComparison.Ordinal));
            Assert.Equal("(a list of 2)", SettingsApi.ShowForHost(null, new List<object> { "a", "b" }));
            Assert.Equal("(text, 1 char)", SettingsApi.ShowForHost(null, "x"));
        }

        [Fact]
        public void RiskyChangesBackUpTheCurrentPlayerFirst()
        {
            using var rig = new Rig();
            var host = new FakeAdminHost();
            host.Info.GameCredential = "anonymous:player1";
            rig.Server.Context.Features.Set<IAdminHost>(host);
            string account = rig.Server.Context.Accounts.GetOrCreate("anonymous:player1").Id;

            // Before admin-saves sets the delegate: a warning, the change is still saved.
            var noDelegate = rig.Save(new Dictionary<string, object> { ["devMenu"] = true });
            Assert.Equal(200, noDelegate.StatusCode);
            Assert.Null(AdminTestClient.At(noDelegate, "backup"));
            Assert.Single((List<object>)AdminTestClient.At(noDelegate, "warnings"));
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["devMenu"] = false }).StatusCode);

            var calls = new List<string>();
            rig.Api.CreateBackup = (a, reason) =>
            {
                calls.Add(a + ":" + reason);
                return new BackupInfo { Id = "20261026T101500123Z-r5-" + reason, Reason = reason };
            };
            var enable = rig.Save(new Dictionary<string, object> { ["devMenu"] = true, ["economy.xpMultiplier"] = 2.0 });
            Assert.Equal(200, enable.StatusCode);
            Assert.Equal(new[] { account + ":presettings" }, calls);
            Assert.Equal("20261026T101500123Z-r5-presettings", AdminTestClient.At(enable, "backup.id"));
            Assert.Equal(true, AdminTestClient.At(enable, "restartRequired"));

            // Already on: no backup. Turning it off: none either. A changed season length ("any"): one.
            rig.Save(new Dictionary<string, object> { ["devMenu"] = true });
            rig.Save(new Dictionary<string, object> { ["devMenu"] = false });
            Assert.Single(calls);
            rig.Save(new Dictionary<string, object> { ["liveops.seasonDays"] = 7L });  // unchanged
            Assert.Single(calls);
            rig.Save(new Dictionary<string, object> { ["liveops.seasonDays"] = 14L, ["unlockAll"] = true });
            Assert.Equal(2, calls.Count);

            // No current player: a warning instead.
            host.Info.GameCredential = null;
            host.Info.DeviceId = "unknown-device";
            var unknown = rig.Save(new Dictionary<string, object> { ["liveops.seasonDays"] = 21L });
            Assert.Equal(200, unknown.StatusCode);
            Assert.Null(AdminTestClient.At(unknown, "backup"));
            Assert.Single((List<object>)AdminTestClient.At(unknown, "warnings"));
        }

        /// <summary>
        /// Build 38 (the build-37 report, item 2): each saved settings POST asks the host to copy the logs where the player reads
        /// them (IAdminLogCopy), after its log lines; a refused POST does not.
        /// </summary>
        [Fact]
        public void ASavedChangeAsksTheHostToCopyTheLogs()
        {
            using var rig = new Rig();
            var host = new FakeAdminHost();
            rig.Server.Context.Features.Set<IAdminHost>(host);
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }).StatusCode);
            Assert.Equal(1, host.LogsChangedCount);
            Assert.Equal(400, rig.Save(new Dictionary<string, object> { ["no.such.key"] = 1L }).StatusCode);
            Assert.Equal(1, host.LogsChangedCount);
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 1.0 }).StatusCode);
            Assert.Equal(2, host.LogsChangedCount);
        }

        [Fact]
        public void RestartKeysArePendingUntilTheNextStart()
        {
            using var rig = new Rig();
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["devMenu"] = true, ["logging.fileLevel"] = "warn" }).StatusCode);
            var pending = (List<object>)AdminTestClient.At(rig.Client.Get("settings"), "restartPending");
            Assert.Equal(new List<object> { "devMenu", "logging.fileLevel" }, pending.OrderBy(k => (string)k).ToList());
            Assert.Equal(2L, AdminTestClient.At(rig.Client.Get("status"), "settings.restartPending"));
            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["devMenu"] = false }).StatusCode);
            Assert.Equal(new List<object> { "logging.fileLevel" }, AdminTestClient.At(rig.Client.Get("settings"), "restartPending"));
        }

        [Fact]
        public void ResetWritesTheDefaults()
        {
            using var rig = new Rig();
            rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 3.0, ["liveops.modifiers"] = "coinRush" });
            var reset = rig.Client.Post("settings/reset", new Dictionary<string, object> { ["keys"] = new List<object> { "economy.xpMultiplier", "liveops.modifiers" } });
            Assert.Equal(200, reset.StatusCode);
            Assert.Equal(1.0, JsonPath.Get(rig.Disk(), "economy.xpMultiplier"));
            Assert.Equal("rotate", JsonPath.Get(rig.Disk(), "liveops.modifiers"));
            Assert.Equal(400, rig.Client.Post("settings/reset", new Dictionary<string, object> { ["keys"] = new List<object> { "port" } }).StatusCode);
            Assert.Equal(400, rig.Client.Post("settings/reset", "{}").StatusCode);
        }

        [Fact]
        public void ABrokenFileIsShownMaskedAndRepaired()
        {
            const string broken = "{\n  \"port\": 51780,\n  \"superPassword\" : \"MySecret_42\",\n  \"economy\": { oops }\n}\n";
            using var rig = new Rig(broken);

            var get = AdminTestClient.Json(rig.Client.Get("settings"));
            Assert.Equal(true, get["fallback"]);
            Assert.Contains("offset", (string)get["error"]);
            var status = rig.Client.Get("status");
            Assert.Equal(true, AdminTestClient.At(status, "settings.fallback"));

            var file = rig.Client.Get("settings/file");
            Assert.Equal(200, file.StatusCode);
            Assert.StartsWith("text/plain", file.ContentType);
            Assert.Contains("\"superPassword\" : \"***\"", file.BodyText);
            Assert.DoesNotContain("MySecret_42", file.BodyText);
            Assert.Contains("{ oops }", file.BodyText);

            var refused = rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 });
            Assert.Equal(409, refused.StatusCode);
            Assert.Equal("settings_fallback", AdminTestClient.At(refused, "error"));

            Assert.Equal(400, rig.Client.Post("settings/repair", new Dictionary<string, object> { ["confirm"] = "yes" }).StatusCode);
            var repair = rig.Client.Post("settings/repair", new Dictionary<string, object> { ["confirm"] = "move-aside" });
            Assert.Equal(200, repair.StatusCode);
            string movedTo = (string)AdminTestClient.At(repair, "movedTo");
            Assert.StartsWith("settings.json.broken-", movedTo);
            Assert.Equal(true, AdminTestClient.At(repair, "restartRequired"));
            Assert.Equal(broken, File.ReadAllText(Path.Combine(rig.DataDir, movedTo)));

            Assert.Equal(200, rig.Save(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 }).StatusCode);
            Assert.Equal(2.0, JsonPath.Get(rig.Disk(), "economy.xpMultiplier"));
            Assert.Equal(404, rig.Client.Get("settings/file").StatusCode);
            Assert.Equal(409, rig.Client.Post("settings/repair", new Dictionary<string, object> { ["confirm"] = "move-aside" }).StatusCode);
        }

        [Fact]
        public void SettingsFileIsOnlyForABrokenFile()
        {
            using var rig = new Rig();
            Assert.Equal(404, rig.Client.Get("settings/file").StatusCode);
        }

        [Fact]
        public void MaskingWorksOnBrokenJson()
        {
            Assert.Equal("{\"superPassword\":\"***\"}", SettingsApi.MaskSuperPassword("{\"superPassword\":\"abc\\\"def\"}"));
            Assert.Equal("a \"superPassword\"\n:\n \"***\", \"superPassword\": \"***\"",
                         SettingsApi.MaskSuperPassword("a \"superPassword\"\n:\n \"x\", \"superPassword\": \"y\""));
            Assert.Equal("\"superPassword\": \"***\"", SettingsApi.MaskSuperPassword("\"superPassword\": \"unterminated"));
            Assert.Equal("\"superPassword\": 42", SettingsApi.MaskSuperPassword("\"superPassword\": 42"));
            Assert.Equal("nothing", SettingsApi.MaskSuperPassword("nothing"));
        }

        [Fact]
        public void CodesListTheRedeemCodes()
        {
            using var rig = new Rig();
            rig.Server.Context.Settings.Override("assets.coupons", MiniJson.ParseObject("{\"GIFT500\":{\"rewards\":[{\"type\":\"HardCurrency\",\"quantity\":500}],\"description\":\"500 gold\"},"
                                                                                   + "\"ALLCAMOS\":{\"groups\":[\"camos\"]},"
                                                                                   + "\"UNLOCKGOLD\":{\"groups\":[\"gearSlots\"],\"rewards\":[{\"type\":\"HardCurrency\",\"quantity\":500}]}}"));
            var body = AdminTestClient.Json(rig.Client.Get("codes"));
            var codes = ((List<object>)body["codes"]).Cast<Dictionary<string, object>>().ToList();
            var unlockAll = codes.Single(c => (string)c["code"] == "UNLOCKALL");
            Assert.Equal(true, unlockAll["numericSuffix"]);
            Assert.False(string.IsNullOrEmpty((string)unlockAll["description"]));
            var gift = codes.Single(c => (string)c["code"] == "GIFT500");
            Assert.Equal("500 gold", gift["description"]);
            Assert.Equal(false, gift["numericSuffix"]);
            // Delivery and size: the unlock codes go through the ledger; an oversized inbox code carries a warning.
            Assert.Equal("ledger", unlockAll["delivery"]);
            Assert.True((long)unlockAll["rewards"] > 11000);
            Assert.False(unlockAll.ContainsKey("warning"));
            Assert.Equal("inbox", gift["delivery"]);
            Assert.Equal(1L, gift["rewards"]);
            Assert.False(gift.ContainsKey("warning"));
            var big = codes.Single(c => (string)c["code"] == "ALLCAMOS");
            Assert.Equal("inbox", big["delivery"]);
            Assert.StartsWith("4409 rewards are too many for one inbox message (at most 300)", (string)big["warning"]);
            // The ledger advice is only for a code of unlocks: a ledger code drops a reward with a quantity other than 1.
            Assert.Contains("if it holds only unlocks (each quantity 1), give it \"delivery\": \"ledger\"", (string)big["warning"]);
            var gold = codes.Single(c => (string)c["code"] == "UNLOCKGOLD");
            Assert.Equal("ledger", gold["delivery"]);
            Assert.Equal(110L, gold["rewards"]);
            Assert.StartsWith("1 of its rewards have a quantity other than 1: a ledger code grants only unlocks", (string)gold["warning"]);
            Assert.Equal("MCVSOFFLINE", body["pageCode"]);
            Assert.Equal(true, body["enabled"]);
        }
    }
}
