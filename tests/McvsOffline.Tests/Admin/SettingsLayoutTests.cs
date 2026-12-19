using System;
using System.Collections.Generic;
using System.Linq;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Json;
using McvsOffline.Server.Services.Admin;
using Xunit;

namespace McvsOffline.Tests.Admin
{
    /// <summary>
    /// Build 37: the new page's layout (SettingsLayout, docs/design/settings-page.md §2.2): every key has exactly one home, the
    /// master switches drive existing editable keys, their state follows the rule, the presets are the defaults, and nothing is
    /// renamed or removed.
    /// </summary>
    public class SettingsLayoutTests
    {
        public static IEnumerable<object[]> Platforms()
        {
            yield return new object[] { "android" };
            yield return new object[] { "windows" };
            yield return new object[] { "directory" };
            yield return new object[] { null };
        }

        private static IEnumerable<LayoutRow> Rows(LayoutView view, Func<LayoutTab, bool> which)
        {
            return view.Tabs.Where(which).SelectMany(t => t.Sections).SelectMany(s => s.Rows);
        }

        private static List<string> EditableShownOn(string platform)
        {
            return SettingsSchema.GroupsFor(platform).SelectMany(v => v.Keys).Select(k => k.Key).ToList();
        }

        private static Func<string, object> Defaults(Dictionary<string, object> changes = null)
        {
            return key =>
            {
                if (changes != null && changes.TryGetValue(key, out object v)) return v;
                return SettingsSchema.Find(key)?.Default;
            };
        }

        [Theory]
        [MemberData(nameof(Platforms))]
        public void EveryEditableKeyHasExactlyOneHome(string platform)
        {
            LayoutView view = SettingsLayout.For(platform);
            List<string> homes = Rows(view, t => t.Kind != SettingsLayout.KindReadOnly).Where(r => r.Key != null).Select(r => r.Key).ToList();
            Assert.Equal(homes.Count, homes.Distinct().Count());
            Assert.Equal(EditableShownOn(platform).OrderBy(k => k, StringComparer.Ordinal), homes.OrderBy(k => k, StringComparer.Ordinal));
            // A read-only key is never in an editable tab, and an editable key never in Advanced.
            foreach (string key in homes) Assert.NotNull(SettingsSchema.Find(key));
            foreach (LayoutRow row in Rows(view, t => t.Kind == SettingsLayout.KindReadOnly)) Assert.Null(SettingsSchema.Find(row.Key));
        }

        [Theory]
        [MemberData(nameof(Platforms))]
        public void EveryReadOnlyKeyHasExactlyOneAdvancedHome(string platform)
        {
            LayoutView view = SettingsLayout.For(platform);
            List<string> advanced = Rows(view, t => t.Kind == SettingsLayout.KindReadOnly).Select(r => r.Key).ToList();
            Assert.Equal(advanced.Count, advanced.Distinct().Count());
            List<string> expected = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced.Select(kv => kv.Key).ToList();
            Assert.Equal(expected.OrderBy(k => k, StringComparer.Ordinal), advanced.OrderBy(k => k, StringComparer.Ordinal));
            Assert.True(view.Tabs.Single(t => t.Id == "advanced").Sections.Count >= 9);
            Assert.Equal(platform == "windows", advanced.Contains("embedded.physics.keepPhysicsLayer"));
        }

        [Fact]
        public void TheTabsAreTheFourFeatureTabsThenTheFineTuneTabsThenAdvancedAndDeveloper()
        {
            LayoutView view = SettingsLayout.For("android");
            Assert.Equal(new[] { "gameplay", "graphics", "progress", "system", "bots", "graphicsDetails", "economy", "liveops", "menus",
                                 "diagnostics", "saves", "advanced", "developer" }, view.Tabs.Select(t => t.Id));
            Assert.Equal(new[] { "feature", "feature", "feature", "feature", "finetune", "finetune", "finetune", "finetune", "finetune",
                                 "finetune", "screen", "readonly", "developer" }, view.Tabs.Select(t => t.Kind));
            Assert.Equal("saves", view.Tabs.Single(t => t.Id == "saves").Screen);
            Assert.Equal(new[] { "devMenu", SettingsSchema.BotEmoteProbeKey, SettingsSchema.BotDataDiagnosticsKey, "gameLog.levels", "gameLog.mute",
                                 "unlocks.batchSize" }, view.Tabs.Single(t => t.Id == "developer").Sections.SelectMany(s => s.Rows).Select(r => r.Key));
            // Feature tabs hold only switches, masters and the few plain choices; fine-tune tabs hold no master row.
            var choices = new[] { "graphics.profile", SettingsSchema.GraphicsPcFpsLimitKey, SettingsSchema.AppearanceKey, SettingsSchema.MotionKey };
            foreach (LayoutRow row in Rows(view, t => t.Kind == SettingsLayout.KindFeature).Where(r => r.Key != null))
                Assert.True(SettingsSchema.Find(row.Key).Type == "bool" || choices.Contains(row.Key), row.Key);
            Assert.DoesNotContain(Rows(view, t => t.Kind != SettingsLayout.KindFeature), r => r.Master != null);
        }

        [Theory]
        [MemberData(nameof(Platforms))]
        public void EveryMasterDrivesExistingEditableKeysShownOnItsPlatform(string platform)
        {
            LayoutView view = SettingsLayout.For(platform);
            var owner = new Dictionary<string, string>();
            foreach (SettingMaster m in view.Masters)
            {
                Assert.Single(Rows(view, t => t.Kind == SettingsLayout.KindFeature), r => r.Master == m.Id);
                Assert.NotEmpty(m.Members);
                Assert.Contains(m.Members, x => x.Counts);
                foreach (MasterMember member in m.Members)
                {
                    SettingDefinition def = SettingsSchema.Find(member.Key);
                    Assert.True(def != null, m.Id + ": " + member.Key);
                    Assert.True(SettingsSchema.IsShownOn(member.Key, platform), member.Key);
                    string problem;
                    // An off-only member (build 38) has no on value, never decides the state, and has an off value.
                    if (member.On == null) Assert.True(!member.Counts && member.Off != null, member.Key + ": an off-only member");
                    else Assert.True(SettingsSchema.Validate(def, member.On, out _, out problem), member.Key + " on: " + problem);
                    if (member.Off != null) Assert.True(SettingsSchema.Validate(def, member.Off, out _, out problem), member.Key + " off: " + problem);
                    if (member.OnValues != null)
                        foreach (object v in member.OnValues) Assert.True(SettingsSchema.Validate(def, v, out _, out problem), member.Key + ": " + problem);
                    Assert.False(owner.ContainsKey(member.Key), member.Key + " in two masters");
                    owner[member.Key] = m.Id;
                }
                foreach (string key in m.Values)
                {
                    Assert.NotNull(SettingsSchema.Find(key));
                    Assert.DoesNotContain(m.Members, x => x.Key == key);
                }
                LayoutTab fine = view.Tabs.Single(t => t.Id == m.FineTuneTab);
                Assert.Contains(fine.Sections, s => s.Id == m.FineTuneSection);
                if (m.Requires != null) Assert.Contains(view.Masters, x => x.Id == m.Requires);
                if (m.Kind == SettingsLayout.MasterPreset)
                    foreach (string id in m.Presets) Assert.Contains(SettingsSchema.Presets, p => p.Id == id);
            }
            Assert.Equal(10, view.Masters.Count);
        }

        [Fact]
        public void MastersFollowThePlatform()
        {
            Assert.Equal(new[] { "admin.settingsMenu.trim", "admin.settingsMenu.sameFrame", "admin.settingsMenu.aboutCentre", "admin.accountMenu.hideDeadButtons" },
                         SettingsLayout.For("android").Masters.Single(m => m.Id == "tidyMenus").Members.Select(x => x.Key));
            Assert.Equal(new[] { "admin.settingsMenu.trim", "admin.settingsMenu.sameFrame" },
                         SettingsLayout.For("windows").Masters.Single(m => m.Id == "tidyMenus").Members.Select(x => x.Key));
            Assert.Equal(new[] { Settings.DiagnosticsModeKey, "diagnostics.watchdog", "gameLog.file" },
                         SettingsLayout.For("windows").Masters.Single(m => m.Id == "bugReportMode").Members.Select(x => x.Key));
            // The full catalogue is unchanged by a platform's view.
            Assert.Equal(4, SettingsLayout.FindMaster("tidyMenus").Members.Count);
        }

        [Fact]
        public void TheDefaultsGiveCleanStatesAndThePresetsAreTheDefaults()
        {
            foreach (SettingMaster m in SettingsLayout.Masters)
            {
                string state = SettingsLayout.StateOf(m, Defaults());
                if (m.Id == "bugReportMode") Assert.Equal("off", state);
                else if (m.Id == "rewardsPace") Assert.Equal("standard", state);
                else Assert.True(state == "on", m.Id + " is " + state + " by default");
                // A master that is on by default has its members' defaults as its preset (on) values.
                if (m.Kind == SettingsLayout.MasterSwitch && m.Id != "bugReportMode")
                    foreach (MasterMember member in m.Members.Where(x => x.On != null))
                        Assert.True(SettingsLayout.Same(SettingsSchema.Find(member.Key).Default, member.On), member.Key);
            }
            SettingPreset standard = SettingsSchema.Presets.Single(p => p.Id == "standard");
            foreach (KeyValuePair<string, object> kv in standard.Values)
                Assert.True(SettingsLayout.Same(SettingsSchema.Find(kv.Key).Default, kv.Value), kv.Key);
            Assert.Equal(standard.Values.Keys.OrderBy(k => k), SettingsLayout.FindMaster("rewardsPace").Members.Select(x => x.Key).OrderBy(k => k));
            foreach (MasterMember member in SettingsLayout.FindMaster("rewardsPace").Members)
                Assert.True(SettingsLayout.Same(standard.Values[member.Key], member.On), member.Key);
        }

        [Fact]
        public void DynamicBotsStates()
        {
            SettingMaster bots = SettingsLayout.FindMaster("dynamicBots");
            // Build 38: only how bots play (the spawn speedups are Faster match start), and the emote test as an off-only member.
            Assert.Equal(new[] { SettingsSchema.DistinctOperatorsKey, SettingsSchema.AvoidPlayerOperatorKey, SettingsSchema.BotPersonalitiesKey,
                                 SettingsSchema.BotEmotesKey, SettingsSchema.BotLoadoutVarietyKey, SettingsSchema.BotEmoteProbeKey }, bots.Members.Select(m => m.Key));
            MasterMember probe = bots.Members.Single(m => m.Key == SettingsSchema.BotEmoteProbeKey);
            Assert.Null(probe.On);
            Assert.Equal(false, probe.Off);
            Assert.False(probe.Counts);
            // The probe never decides the state: on with the probe on, off with it left on.
            Assert.Equal("on", SettingsLayout.StateOf(bots, Defaults(new Dictionary<string, object> { [SettingsSchema.BotEmoteProbeKey] = true })));
            Assert.Equal("on", SettingsLayout.StateOf(bots, Defaults()));
            // Another on value than the preset, or a value key away from its default: on, tuned.
            Assert.Equal("tuned", SettingsLayout.StateOf(bots, Defaults(new Dictionary<string, object> { [SettingsSchema.BotEmotesKey] = "calm" })));
            Assert.Equal("tuned", SettingsLayout.StateOf(bots, Defaults(new Dictionary<string, object> { [SettingsSchema.BotBodyguardKey] = true })));
            Assert.Equal("tuned", SettingsLayout.StateOf(bots, Defaults(new Dictionary<string, object> { [SettingsSchema.DuplicateOperatorChanceKey] = 0.1 })));
            Assert.Equal("on", SettingsLayout.StateOf(bots, Defaults(new Dictionary<string, object> { [SettingsSchema.DuplicateOperatorChanceKey] = 0.02 })));
            // One part off: custom; every part off: off.
            Assert.Equal("custom", SettingsLayout.StateOf(bots, Defaults(new Dictionary<string, object> { [SettingsSchema.BotEmotesKey] = "off" })));
            var off = bots.Members.ToDictionary(m => m.Key, m => m.Off);
            Assert.Equal("off", SettingsLayout.StateOf(bots, Defaults(off)));
            off[SettingsSchema.BotEmoteProbeKey] = true;
            Assert.Equal("off", SettingsLayout.StateOf(bots, Defaults(off)));
            off[SettingsSchema.BotEmoteProbeKey] = false;
            off[SettingsSchema.BotBodyguardKey] = true;   // a value key does not make an off master custom
            Assert.Equal("off", SettingsLayout.StateOf(bots, Defaults(off)));
            Assert.Equal("restart", SettingsLayout.ApplyOf(bots));
        }

        /// <summary>
        /// Build 38 (owner decision "Keep spawn speedups on"): the three spawn speedups are their own master on the Gameplay tab's
        /// Matches section, fine-tuned in Bot behaviour's Match loading; on by default; nothing is migrated (the state follows the keys).
        /// </summary>
        [Fact]
        public void FasterMatchStartHoldsTheThreeSpawnSpeedups()
        {
            SettingMaster fast = SettingsLayout.FindMaster("fasterMatchStart");
            Assert.Equal("Faster match start", fast.Label);
            Assert.Equal(new[] { SettingsSchema.FastSpawnKey, SettingsSchema.BotGeneratedProfileKey, SettingsSchema.BotCheapUnlockKey }, fast.Members.Select(m => m.Key));
            Assert.All(fast.Members, m => Assert.Equal((true, (object)true, (object)false), (m.Counts, m.On, m.Off)));
            Assert.Equal(("bots", "loading"), (fast.FineTuneTab, fast.FineTuneSection));
            Assert.Equal("on", SettingsLayout.StateOf(fast, Defaults()));
            Assert.Equal("custom", SettingsLayout.StateOf(fast, Defaults(new Dictionary<string, object> { [SettingsSchema.FastSpawnKey] = false })));
            Assert.Equal("off", SettingsLayout.StateOf(fast, Defaults(fast.Members.ToDictionary(m => m.Key, m => m.Off))));
            Assert.Equal("restart", SettingsLayout.ApplyOf(fast));
            // Review fix: at Custom with the lighter profiles off, the same note as fully off says why the bots wear what you equipped.
            Assert.Equal(SettingsLayout.BotSkinsNeedGeneratedProfile, fast.Members.Single(m => m.Key == SettingsSchema.BotGeneratedProfileKey).Note);
            Assert.Equal(SettingsLayout.BotSkinsNeedGeneratedProfile, fast.OffNote);
            Assert.All(fast.Members.Where(m => m.Key != SettingsSchema.BotGeneratedProfileKey), m => Assert.Null(m.Note));
            // A settings.json of build 37 saved with Dynamic bots off (all eight parts false): Dynamic bots off, Faster match start
            // off too (its keys say so; the page shows it and one tap turns it on).
            var build37Off = new Dictionary<string, object>
            {
                [SettingsSchema.DistinctOperatorsKey] = false, [SettingsSchema.AvoidPlayerOperatorKey] = false, [SettingsSchema.BotPersonalitiesKey] = false,
                [SettingsSchema.BotEmotesKey] = "off", [SettingsSchema.BotGeneratedProfileKey] = false, [SettingsSchema.BotLoadoutVarietyKey] = false,
                [SettingsSchema.BotCheapUnlockKey] = false, [SettingsSchema.FastSpawnKey] = false,
            };
            Assert.Equal("off", SettingsLayout.StateOf(SettingsLayout.FindMaster("dynamicBots"), Defaults(build37Off)));
            Assert.Equal("off", SettingsLayout.StateOf(fast, Defaults(build37Off)));
            LayoutView view = SettingsLayout.For("android");
            LayoutTab gameplay = view.Tabs.Single(t => t.Id == "gameplay");
            Assert.Equal(new[] { "matches", "bots" }, gameplay.Sections.Select(x => x.Id));
            Assert.Equal("Matches", gameplay.Sections[0].Label);
            Assert.Contains(gameplay.Sections[0].Rows, r => r.Master == "fasterMatchStart");
            Assert.Contains(gameplay.Sections[1].Rows, r => r.Master == "dynamicBots");
            // Build 39: the section also holds the two CRM rows (not members: see the next test).
            Assert.Equal(new[] { SettingsSchema.FastSpawnKey, SettingsSchema.BotGeneratedProfileKey, SettingsSchema.BotCheapUnlockKey,
                                 SettingsSchema.CrmBatchNewDatabaseKey, SettingsSchema.CrmIndexedApplyKey },
                         view.Tabs.Single(t => t.Id == "bots").Sections.Single(x => x.Id == "loading").Rows.Select(r => r.Key));
        }

        /// <summary>
        /// Build 39 (owner decision): the two CRM settings are rows of Bot behaviour › Match loading, members of no master (Faster
        /// match start's On preset does not turn them on and they do not change its state), not driven by the diagnostics mode.
        /// Build 40 (the owner: "On for Android only"): on Android they are on by default, without the Experimental mark, and their
        /// help says so, with the A/B evidence and how to turn them off; on PC (and every other platform) they stay off,
        /// experimental, and the help says they are untested on PC. Both helps say the batch touches the player's databases too.
        /// </summary>
        [Fact]
        public void TheCrmRowsAreInMatchLoadingNoMastersMembersOnByDefaultOnAndroidOnlyAndExperimentalOnPc()
        {
            foreach (string key in new[] { SettingsSchema.CrmBatchNewDatabaseKey, SettingsSchema.CrmIndexedApplyKey })
            {
                bool batch = key == SettingsSchema.CrmBatchNewDatabaseKey;
                foreach (string platform in new[] { "windows", "directory", null })
                {
                    SettingDefinition pc = SettingsSchema.FindFor(key, platform);
                    Assert.True(pc.Experimental, key);
                    Assert.Equal(false, pc.Default);
                    Assert.Equal(false, SettingsSchema.DefaultFor(key, platform));
                    Assert.StartsWith("Experimental, off by default: it is untested on PC (on Android it is on by default since build 40). ", pc.Help);
                    Assert.Contains("Faster match start does not turn it on.", pc.Help);
                    Assert.Equal(true, SettingsSchema.Describe(pc)["experimental"]);
                    Assert.StartsWith("Experimental, off (untested on PC): ", (string)SettingsSchema.Describe(pc)["summary"]);
                }
                SettingDefinition android = SettingsSchema.FindFor(key, "android");
                Assert.False(android.Experimental, key);
                Assert.Equal(true, android.Default);
                Assert.Equal(true, SettingsSchema.DefaultFor(key, "android"));
                Assert.Equal("restart", android.Apply);
                Assert.Equal(SettingsSchema.Find(key).Label, android.Label);
                Assert.StartsWith("On by default (since build 40). ", android.Help);
                Assert.Contains("a match's bot spawn took about 510 ms instead of 890 ms, and none of its 3 spawns hitched (3 of 3 did with both off); one phone, three matches each.", android.Help);
                Assert.Contains("To turn it off, switch it off and restart: the game's own " + (batch ? "order" : "search") + ".", android.Help);
                Assert.Contains("Faster match start does not change it.", android.Help);
                Assert.DoesNotContain("Experimental", android.Help);
                Assert.False(SettingsSchema.Describe(android).ContainsKey("experimental"));
                Assert.Equal(true, SettingsSchema.Describe(android)["default"]);
                Assert.StartsWith("On by default: ", (string)SettingsSchema.Describe(android)["summary"]);
                // The schema's own definition is the PC's (Find stays platform-free for validation).
                Assert.Equal(false, SettingsSchema.Find(key).Default);
                // Report 6.8: the batch touches each new per-user database, the player's at the start and each bot's in a match.
                if (batch)
                {
                    Assert.Contains("(yours at the start, and each bot's when a match adds bots)", android.Help);
                    Assert.Contains("(yours at the start, and each bot's when a match adds bots)", SettingsSchema.Find(key).Help);
                    Assert.DoesNotContain("When a match adds a bot,", android.Help);
                }
                Assert.All(SettingsLayout.Masters, m =>
                {
                    Assert.DoesNotContain(m.Members, x => x.Key == key);
                    Assert.DoesNotContain(m.Values ?? new List<string>(), v => v == key);
                });
            }
            Assert.False(SettingsSchema.Describe(SettingsSchema.Find(SettingsSchema.FastSpawnKey)).ContainsKey("experimental"));
            // Only these two keys differ per platform.
            foreach (SettingDefinition def in SettingsSchema.Keys)
            {
                if (def.Key == SettingsSchema.CrmBatchNewDatabaseKey || def.Key == SettingsSchema.CrmIndexedApplyKey) continue;
                Assert.Same(def.Key, SettingsSchema.ForPlatform(def, "android").Key);
                Assert.Equal(def.Default, SettingsSchema.ForPlatform(def, "android").Default);
                Assert.Equal(def.Help, SettingsSchema.ForPlatform(def, "android").Help);
            }
            SettingMaster fast = SettingsLayout.FindMaster("fasterMatchStart");
            foreach (bool on in new[] { true, false })
            {
                Assert.Equal("on", SettingsLayout.StateOf(fast, Defaults(new Dictionary<string, object>
                {
                    [SettingsSchema.CrmBatchNewDatabaseKey] = on, [SettingsSchema.CrmIndexedApplyKey] = on,
                })));
            }
            LayoutTab bots = SettingsLayout.For("android").Tabs.Single(t => t.Id == "bots");
            Assert.Equal("loading", bots.Sections.Single(x => x.Rows.Any(r => r.Key == SettingsSchema.CrmBatchNewDatabaseKey)).Id);
            Assert.Equal("loading", SettingsLayout.For("windows").Tabs.Single(t => t.Id == "bots").Sections.Single(x => x.Rows.Any(r => r.Key == SettingsSchema.CrmIndexedApplyKey)).Id);
            // The page's groups: Android's copies, the PC's own.
            SettingDefinition inAndroid = SettingsSchema.GroupsFor("android").SelectMany(g => g.Keys).Single(d => d.Key == SettingsSchema.CrmBatchNewDatabaseKey);
            SettingDefinition inPc = SettingsSchema.GroupsFor("windows").SelectMany(g => g.Keys).Single(d => d.Key == SettingsSchema.CrmBatchNewDatabaseKey);
            Assert.Equal(true, inAndroid.Default);
            Assert.False(inAndroid.Experimental);
            Assert.Equal(false, inPc.Default);
            Assert.True(inPc.Experimental);
            Assert.Throws<ArgumentException>(() => SettingsSchema.DefaultFor("port", "android"));
        }

        /// <summary>
        /// Build 40 review: the masters' ApplyOf and StateOf read the platform-less definition (SettingsSchema.Find), which is right
        /// only while no key with a per-platform default is a master's member or value: every key whose Android copy differs from the
        /// definition is in none (a later per-platform key that joins a master must pass the platform there first).
        /// </summary>
        [Fact]
        public void NoKeyWithAPlatformDefaultIsAMastersMemberOrValue()
        {
            int differing = 0;
            foreach (SettingDefinition def in SettingsSchema.Keys)
            {
                foreach (string platform in new[] { "android", "windows", "directory" })
                {
                    SettingDefinition copy = SettingsSchema.ForPlatform(def, platform);
                    if (Equals(copy.Default, def.Default) && copy.Experimental == def.Experimental) continue;
                    differing++;
                    Assert.All(SettingsLayout.Masters, m =>
                    {
                        Assert.DoesNotContain(m.Members, x => x.Key == def.Key);
                        Assert.DoesNotContain(m.Values ?? new List<string>(), v => v == def.Key);
                    });
                }
            }
            Assert.Equal(2, differing);   // the two CRM settings on Android
        }

        [Fact]
        public void TheOtherMastersStates()
        {
            SettingMaster smoother = SettingsLayout.FindMaster("smootherMatches");
            Assert.Equal("on", SettingsLayout.StateOf(smoother, Defaults()));
            Assert.Equal("off", SettingsLayout.StateOf(smoother, Defaults(new Dictionary<string, object>
            {
                [SettingsSchema.GsMatchAutoSaveKey] = true, [SettingsSchema.FastSaveKey] = false, [SettingsSchema.BotsMoveFromRestKey] = false,
            })));
            Assert.Equal("custom", SettingsLayout.StateOf(smoother, Defaults(new Dictionary<string, object> { [SettingsSchema.GsMatchAutoSaveKey] = true })));

            SettingMaster pace = SettingsLayout.FindMaster("rewardsPace");
            Assert.Equal("relaxed", SettingsLayout.StateOf(pace, Defaults(SettingsSchema.Presets.Single(p => p.Id == "relaxed").Values)));
            Assert.Equal("fast", SettingsLayout.StateOf(pace, Defaults(new Dictionary<string, object> { ["economy.versusCoinsMultiplier"] = 5L })));
            Assert.Equal("custom", SettingsLayout.StateOf(pace, Defaults(new Dictionary<string, object> { ["economy.xpMultiplier"] = 2.0 })));
            Assert.Equal("menu", SettingsLayout.ApplyOf(pace));

            SettingMaster live = SettingsLayout.FindMaster("liveEvents");
            Assert.Equal("off", SettingsLayout.StateOf(live, Defaults(new Dictionary<string, object> { ["liveops.enabled"] = false })));
            Assert.Equal("tuned", SettingsLayout.StateOf(live, Defaults(new Dictionary<string, object> { ["liveops.dailyQuests"] = false })));

            SettingMaster special = SettingsLayout.FindMaster("specialEvents");
            Assert.Equal("liveEvents", special.Requires);
            Assert.Equal("on", SettingsLayout.StateOf(special, Defaults()));
            Assert.Equal("tuned", SettingsLayout.StateOf(special, Defaults(new Dictionary<string, object> { ["liveops.arenaRotation"] = "havoc" })));
            Assert.Equal("off", SettingsLayout.StateOf(special, Defaults(new Dictionary<string, object> { ["liveops.arenaEvents"] = false, ["liveops.arenaRotation"] = "havoc" })));
            Assert.Equal("custom", SettingsLayout.StateOf(special, Defaults(new Dictionary<string, object> { ["liveops.arenaRotation"] = "off" })));
            Assert.Null(special.Members.Single(m => m.Key == "liveops.arenaRotation").Off);   // turning off keeps the chosen mode

            SettingMaster diag = SettingsLayout.FindMaster("bugReportMode");
            Assert.Equal("on", SettingsLayout.StateOf(diag, Defaults(new Dictionary<string, object> { [Settings.DiagnosticsModeKey] = true, ["diagnostics.watchdog"] = false })));
            Assert.Equal("off", SettingsLayout.StateOf(diag, Defaults(new Dictionary<string, object> { ["diagnostics.watchdog"] = false })));
            Assert.All(diag.Members.Where(m => m.Key != Settings.DiagnosticsModeKey), m => Assert.Null(m.Off));   // off touches only the mode
            Assert.Equal("restart", SettingsLayout.ApplyOf(diag));

            SettingMaster backups = SettingsLayout.FindMaster("autoBackups");
            Assert.Equal("on", SettingsLayout.StateOf(backups, Defaults()));
            Assert.Equal("tuned", SettingsLayout.StateOf(backups, Defaults(new Dictionary<string, object> { ["storage.backups.keep"] = 5L })));
            Assert.Equal("off", SettingsLayout.StateOf(backups, Defaults(new Dictionary<string, object> { ["storage.backups.keep"] = 0L })));
            Assert.Equal("live", SettingsLayout.ApplyOf(backups));

            Assert.Equal("live", SettingsLayout.ApplyOf(SettingsLayout.FindMaster("tidyMenus")));
            Assert.Equal("menu", SettingsLayout.ApplyOf(SettingsLayout.FindMaster("redeemCodes")));
        }

        [Fact]
        public void EveryEditableKeyHasAHelpTextAndASummary()
        {
            foreach (SettingDefinition def in SettingsSchema.Keys)
            {
                Assert.False(string.IsNullOrWhiteSpace(def.Help), def.Key + " has no help text");
                string summary = SettingsLayout.SummaryOf(def.Key);
                Assert.False(string.IsNullOrWhiteSpace(summary), def.Key + " has no summary");
                Assert.True(summary.Length <= 100, def.Key + ": the summary is one short line");
                Assert.Equal(summary, SettingsSchema.Describe(def)["summary"]);
            }
            foreach (SettingMaster m in SettingsLayout.Masters) Assert.False(string.IsNullOrWhiteSpace(m.Help), m.Id);
        }

        /// <summary>The inventory's inconsistency: keep's help said existing backups stay, its confirmation said they are deleted.</summary>
        [Fact]
        public void TheBackupsKeepHelpAndConfirmationAgree()
        {
            SettingDefinition keep = SettingsSchema.Find("storage.backups.keep");
            Assert.Contains("0: no new automatic backups, and the existing ones stay", keep.Help);
            Assert.Contains("With 0 no new automatic backup is taken and the existing ones stay", keep.Confirm);
            Assert.Contains("oldest automatic backups beyond it at the next automatic backup", keep.Help);
            Assert.Contains("deleted at the next automatic backup", keep.Confirm);
        }

        [Fact]
        public void TheAppearanceAndMotionKeysApplyAtOnce()
        {
            SettingDefinition appearance = SettingsSchema.Find(SettingsSchema.AppearanceKey);
            Assert.Equal(("admin.appearance", "page", "enum", "glass", "live"), (appearance.Key, appearance.Group, appearance.Type, (string)appearance.Default, appearance.Apply));
            Assert.Equal(new[] { "glass", "frosted", "solid" }, appearance.Options);
            SettingDefinition motion = SettingsSchema.Find(SettingsSchema.MotionKey);
            Assert.Equal(("admin.motion", "page", "enum", "auto", "live"), (motion.Key, motion.Group, motion.Type, (string)motion.Default, motion.Apply));
            Assert.Equal(new[] { "auto", "full", "reduced" }, motion.Options);
            Assert.False(SettingsSchema.IsDenied(SettingsSchema.AppearanceKey));
            Assert.False(SettingsSchema.Validate(appearance, "liquid", out _, out _));
            foreach (string platform in new[] { "android", "windows", null })
            {
                LayoutTab system = SettingsLayout.For(platform).Tabs.Single(t => t.Id == "system");
                Assert.Equal(new[] { "admin.appearance", "admin.motion" }, system.Sections.Single(s => s.Id == "page").Rows.Select(r => r.Key));
            }
        }

        [Fact]
        public void TheLayoutJsonNamesEachKeysHomeAndRole()
        {
            Dictionary<string, object> layout = SettingsLayout.Describe("android", Defaults());
            Assert.Equal(1L, layout["version"]);
            var keys = (Dictionary<string, object>)layout["keys"];
            var distinct = (Dictionary<string, object>)keys[SettingsSchema.DistinctOperatorsKey];
            Assert.Equal(("bots", "operators", "dynamicBots", "member"), ((string)distinct["tab"], (string)distinct["section"], (string)distinct["master"], (string)distinct["role"]));
            var jitter = (Dictionary<string, object>)keys[SettingsSchema.BotPersonalityJitterKey];
            Assert.Equal(("dynamicBots", "value"), ((string)jitter["master"], (string)jitter["role"]));
            var live = (Dictionary<string, object>)keys["liveops.enabled"];   // a master that is one key: its home is the master's row
            Assert.Equal(("progress", "main", "liveEvents", "member"), ((string)live["tab"], (string)live["section"], (string)live["master"], (string)live["role"]));
            var instant = (Dictionary<string, object>)keys["instantBots"];
            Assert.Equal(("gameplay", "matches"), ((string)instant["tab"], (string)instant["section"]));
            Assert.False(instant.ContainsKey("master"));
            var masters = ((List<object>)layout["masters"]).Cast<Dictionary<string, object>>().ToList();
            var bots = masters.Single(m => (string)m["id"] == "dynamicBots");
            Assert.Equal(("on", "restart", "bots"), ((string)bots["state"], (string)bots["apply"], (string)bots["fineTune"]));
            var emotes = ((List<object>)bots["members"]).Cast<Dictionary<string, object>>().Single(m => (string)m["key"] == SettingsSchema.BotEmotesKey);
            Assert.Equal(("normal", "off"), ((string)emotes["on"], (string)emotes["off"]));
            Assert.Equal(new object[] { "calm", "lively" }, (List<object>)emotes["onValues"]);
            var probeJson = ((List<object>)bots["members"]).Cast<Dictionary<string, object>>().Single(m => (string)m["key"] == SettingsSchema.BotEmoteProbeKey);
            Assert.Null(probeJson["on"]);
            Assert.Equal((false, false), ((bool)probeJson["off"], (bool)probeJson["counts"]));
            var probeHome = (Dictionary<string, object>)keys[SettingsSchema.BotEmoteProbeKey];
            Assert.Equal(("developer", "dynamicBots", "member"), ((string)probeHome["tab"], (string)probeHome["master"], (string)probeHome["role"]));
            var fastJson = masters.Single(m => (string)m["id"] == "fasterMatchStart");
            Assert.Equal(("on", "restart", "bots", "loading"), ((string)fastJson["state"], (string)fastJson["apply"], (string)fastJson["fineTune"], (string)fastJson["fineTuneSection"]));
            Assert.Equal(new object[] { "standard", "relaxed", "fast" }, (List<object>)masters.Single(m => (string)m["id"] == "rewardsPace")["presets"]);
            // It serializes (no type the page's JSON cannot carry).
            Assert.Contains("\"dynamicBots\"", MiniJson.Serialize(layout));
        }
    }
}
