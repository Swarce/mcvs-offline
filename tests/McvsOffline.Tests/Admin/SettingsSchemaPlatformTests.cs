using System;
using System.Collections.Generic;
using System.Linq;
using McvsOffline.Server.Core.Json;
using McvsOffline.Server.Services.Admin;
using Xunit;

namespace McvsOffline.Tests.Admin
{
    /// <summary>
    /// The settings page's platform filter (docs/design/pc-port.md §3.6, §4.6): the PC host shows no Android-only key, its
    /// own wording of graphics.profile and the keepPhysicsLayer key; every other platform sees today's schema (build 40: Android
    /// with its own defaults of the two CRM settings).
    /// </summary>
    public class SettingsSchemaPlatformTests
    {
        private static bool AndroidOnly(string key) =>
            key.StartsWith("hd.", StringComparison.Ordinal) || key.StartsWith("install.", StringComparison.Ordinal)
            || key.StartsWith("notifications.", StringComparison.Ordinal)
            || key == "diagnostics.publicLogCopy" || key == "diagnostics.threadDump" || key == "diagnostics.hitchDumps"
            || key == SettingsSchema.AccountMenuHideDeadButtonsKey  // no effect on PC: no Facebook/Google/Restore entry
            // The Android PERFORMANCE page and its values: Steam keeps its own page (docs/design/settings-menu.md §1.1).
            // Build 23: ABOUT drawn on MORE GAMES' button (Steam's setup() hides MORE GAMES, and its ABOUT is centred already).
            || key == "admin.settingsMenu.aboutCentre"
            || key == "admin.settingsMenu.performance" || key == "graphics.msaa" || key == "graphics.renderScale"
            || key == "graphics.lowResMaps" || key == "graphics.fpsListVersion";

        private static IEnumerable<string> AllKeys(List<SettingGroupView> views) =>
            views.SelectMany(v => v.Keys.Select(k => k.Key).Concat(v.Advanced.Select(a => a.Key)));

        [Theory]
        [InlineData("android")]
        [InlineData(null)]
        [InlineData("directory")]
        [InlineData("fake")]
        public void EveryOtherPlatformGetsTodaysSchema(string platform)
        {
            List<SettingGroupView> views = SettingsSchema.GroupsFor(platform);
            Assert.Equal(SettingsSchema.Groups.Select(g => g.Id), views.Select(v => v.Group.Id));
            Assert.Equal(SettingsSchema.Groups.Select(g => g.Label), views.Select(v => v.Group.Label));
            foreach (SettingGroupView view in views)
            {
                if (view.Group.Id == "advanced")
                {
                    Assert.Empty(view.Keys);
                    Assert.Equal(SettingsSchema.AdvancedKeys, view.Advanced);
                    Assert.Empty(view.AdvancedHelp);
                    continue;
                }
                Assert.Empty(view.Advanced);
                // Every key but the PC-only ones (build 27: graphics.pcFpsLimit).
                List<SettingDefinition> expected = SettingsSchema.Keys.Where(k => k.Group == view.Group.Id && !SettingsSchema.IsWindowsOnly(k.Key)).ToList();
                Assert.Equal(expected.Count, view.Keys.Count);
                for (int i = 0; i < expected.Count; i++)
                {
                    // Build 40: Android's own default (on), help and summary of the two CRM settings (SettingsSchema.ForPlatform).
                    if (platform == "android" && (expected[i].Key == SettingsSchema.CrmBatchNewDatabaseKey || expected[i].Key == SettingsSchema.CrmIndexedApplyKey))
                    {
                        Assert.Equal(expected[i].Key, view.Keys[i].Key);
                        Assert.Equal(expected[i].Label, view.Keys[i].Label);
                        Assert.Equal(true, view.Keys[i].Default);
                        Assert.False(view.Keys[i].Experimental);
                        continue;
                    }
                    Assert.Same(expected[i], view.Keys[i]); // the same definitions, texts included
                }
            }
            Assert.Contains("hd.enabled", AllKeys(views));
            Assert.Contains("install.manageInstaller", AllKeys(views));
            Assert.Contains(SettingsSchema.AccountMenuHideDeadButtonsKey, AllKeys(views));
            Assert.Contains("admin.settingsMenu.performance", AllKeys(views));
            Assert.Contains("graphics.renderScale", AllKeys(views));
            Assert.Contains("graphics.fpsListVersion", AllKeys(views));
            Assert.Contains("logging.keepStarts", AllKeys(views));
            Assert.DoesNotContain("embedded.physics.keepPhysicsLayer", AllKeys(views));
            Assert.DoesNotContain(SettingsSchema.GraphicsPcFpsLimitKey, AllKeys(views));
        }

        [Fact]
        public void WindowsLeavesOutTheAndroidOnlyKeys()
        {
            List<SettingGroupView> views = SettingsSchema.GroupsFor("windows");
            List<string> keys = AllKeys(views).ToList();
            Assert.DoesNotContain(keys, AndroidOnly);
            Assert.DoesNotContain("admin.accountMenu.hideDeadButtons", keys);
            Assert.Contains("admin.redeemCode", keys);
            // The trim of the Settings grid is the same on both platforms; the PERFORMANCE page is Android's only.
            Assert.Contains("admin.settingsMenu.trim", keys);
            Assert.Equal(keys.IndexOf("admin.settingsMenu.trim") + 1, keys.IndexOf("admin.settingsMenu.sameFrame"));
            Assert.DoesNotContain("admin.settingsMenu.performance", keys);
            Assert.DoesNotContain("admin.settingsMenu.aboutCentre", keys);
            Assert.DoesNotContain("graphics.msaa", keys);
            Assert.DoesNotContain("graphics.fpsListVersion", keys);
            // The PC host deletes the logs of older starts the same way (McvsOffline\logs and %TEMP%\McvsOffline\logs).
            Assert.Equal(keys.IndexOf("logging.fileLevel") + 1, keys.IndexOf("logging.keepStarts"));
            // Everything else is still there, in the same order.
            List<string> android = AllKeys(SettingsSchema.GroupsFor("android")).Where(k => !AndroidOnly(k)).ToList();
            Assert.Equal(android, keys.Where(k => k != "embedded.physics.keepPhysicsLayer" && k != SettingsSchema.GraphicsPcFpsLimitKey).ToList());
            Assert.Equal(SettingsSchema.Groups.Select(g => g.Id), views.Select(v => v.Group.Id));
        }

        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheBotSwitchIsAGameplayKeyOnBothPlatforms(string platform)
        {
            SettingDefinition key = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay").Keys.Single(k => k.Key == "embedded.bots.moveFromRest");
            Assert.Same(SettingsSchema.Find(SettingsSchema.BotsMoveFromRestKey), key);
            Assert.Equal("Bots start moving at any frame rate", key.Label);
            Assert.Equal(SettingsSchema.TypeBool, key.Type);
            Assert.Equal(true, key.Default);
            Assert.Equal(SettingsSchema.Restart, key.Apply);
            Assert.True(key.Editable);
            Assert.Contains("1/60 s", key.Help);
            Assert.Contains("60 FPS limit", key.Help);
            Assert.Contains("'botmove' patch", key.Help);
            Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == key.Key);
        }

        /// <summary>Build 33 (patch 'gsautosave', issue #21): the GS World's autosave during a match, off by default, on both platforms.</summary>
        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheGsMatchAutoSaveSwitchIsAGameplayKeyOnBothPlatformsAndOffByDefault(string platform)
        {
            SettingDefinition key = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay").Keys.Single(k => k.Key == "embedded.profile.gsMatchAutoSave");
            Assert.Same(SettingsSchema.Find(SettingsSchema.GsMatchAutoSaveKey), key);
            Assert.Equal("Save the profile during a match", key.Label);
            Assert.Equal(SettingsSchema.TypeBool, key.Type);
            Assert.Equal(false, key.Default);
            Assert.Equal(SettingsSchema.Restart, key.Apply);
            Assert.True(key.Editable);
            Assert.Contains("every 5 minutes", key.Help);
            Assert.Contains("The end of the match, and leaving it, still save everything", key.Help);
            Assert.Contains("'gsautosave' patch", key.Help);
            Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == key.Key);
        }

        /// <summary>Build 34 (patch 'fastsave', issue #21): cheaper profile saves, on by default, on both platforms, right after the autosave switch.</summary>
        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheFastSaveSwitchIsAGameplayKeyOnBothPlatformsAndOnByDefault(string platform)
        {
            SettingGroupView gameplay = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay");
            SettingDefinition key = gameplay.Keys.Single(k => k.Key == "embedded.profile.fastSave");
            Assert.Same(SettingsSchema.Find(SettingsSchema.FastSaveKey), key);
            Assert.Equal("Faster profile saves", key.Label);
            Assert.Equal(SettingsSchema.TypeBool, key.Type);
            Assert.Equal(true, key.Default);
            Assert.Equal(SettingsSchema.Restart, key.Apply);
            Assert.True(key.Editable);
            // Build 34 review: no stronger claim than the code makes (a length change is treated as a change; never a save less).
            Assert.Contains("the same (unchanged) or differ in length (treated as a change)", key.Help);
            Assert.Contains("known or safely assumed", key.Help);
            Assert.Contains("A save the game would make is never left out", key.Help);
            Assert.Contains("'fastsave' patch", key.Help);
            List<string> order = gameplay.Keys.Select(k => k.Key).ToList();
            Assert.Equal(order.IndexOf(SettingsSchema.GsMatchAutoSaveKey) + 1, order.IndexOf(SettingsSchema.FastSaveKey));
            Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == key.Key);
        }

        /// <summary>Build 35 (patch 'botspawn'): one read of the profile for the bots of a match, on by default, on both platforms, right after the save switches.</summary>
        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheFastSpawnSwitchIsAGameplayKeyOnBothPlatformsAndOnByDefault(string platform)
        {
            SettingGroupView gameplay = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay");
            SettingDefinition key = gameplay.Keys.Single(k => k.Key == "embedded.bots.fastSpawn");
            Assert.Same(SettingsSchema.Find(SettingsSchema.FastSpawnKey), key);
            Assert.Equal("Faster bot spawn", key.Label);
            Assert.Equal(SettingsSchema.TypeBool, key.Type);
            Assert.Equal(true, key.Default);
            Assert.Equal(SettingsSchema.Restart, key.Apply);
            Assert.True(key.Editable);
            Assert.Contains("gives each bot its own copy of that read", key.Help);
            Assert.Contains("The bots and their profiles are the same either way", key.Help);
            Assert.Contains("'botspawn' patch", key.Help);
            List<string> order = gameplay.Keys.Select(k => k.Key).ToList();
            Assert.Equal(order.IndexOf(SettingsSchema.FastSaveKey) + 1, order.IndexOf(SettingsSchema.FastSpawnKey));
            Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == key.Key);
        }

        /// <summary>
        /// Build 36 part 1 (patch 'botmercs'): different operators per bot, the player's operator avoided, a 0.02 duplicate chance
        /// (0 to 1), right after the bot spawn switch, both platforms; the data line switch in Diagnostics, on by default.
        /// </summary>
        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheBotOperatorKeysAreOnBothPlatformsWithTheirDefaults(string platform)
        {
            SettingGroupView gameplay = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay");
            List<string> order = gameplay.Keys.Select(k => k.Key).ToList();
            Assert.Equal(order.IndexOf(SettingsSchema.FastSpawnKey) + 1, order.IndexOf(SettingsSchema.DistinctOperatorsKey));
            Assert.Equal(order.IndexOf(SettingsSchema.DistinctOperatorsKey) + 1, order.IndexOf(SettingsSchema.AvoidPlayerOperatorKey));
            Assert.Equal(order.IndexOf(SettingsSchema.AvoidPlayerOperatorKey) + 1, order.IndexOf(SettingsSchema.DuplicateOperatorChanceKey));
            SettingDefinition distinct = gameplay.Keys.Single(k => k.Key == "embedded.bots.distinctOperators");
            Assert.Equal(SettingsSchema.TypeBool, distinct.Type);
            Assert.Equal(true, distinct.Default);
            Assert.Equal(SettingsSchema.Restart, distinct.Apply);
            Assert.Contains("'botmercs' patch", distinct.Help);
            Assert.Contains("only while it is dead", distinct.Help);
            SettingDefinition avoid = gameplay.Keys.Single(k => k.Key == "embedded.bots.avoidPlayerOperator");
            Assert.Equal(true, avoid.Default);
            Assert.Contains("at its next death", avoid.Help);
            SettingDefinition chance = gameplay.Keys.Single(k => k.Key == "embedded.bots.duplicateOperatorChance");
            Assert.Equal(SettingsSchema.TypeNumber, chance.Type);
            Assert.Equal(0.02, chance.Default);
            Assert.Equal(0.0, chance.Min);
            Assert.Equal(1.0, chance.Max);
            Assert.Contains("At most one such bot per match", chance.Help);
            SettingDefinition data = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "diagnostics").Keys.Single(k => k.Key == SettingsSchema.BotDataDiagnosticsKey);
            Assert.Equal(false, data.Default);   // build 38: off by default
            Assert.Equal(SettingsSchema.Restart, data.Apply);
            foreach (string key in new[] { SettingsSchema.DistinctOperatorsKey, SettingsSchema.AvoidPlayerOperatorKey, SettingsSchema.DuplicateOperatorChanceKey })
                Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == key);
        }

        /// <summary>
        /// Build 36 part 2 (patch 'botpersona'): personalities on, a 0.15 jitter (0 to 0.3), no bodyguard, right after the operator
        /// keys, both platforms.
        /// </summary>
        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheBotPersonaKeysAreOnBothPlatformsWithTheirDefaults(string platform)
        {
            SettingGroupView gameplay = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay");
            List<string> order = gameplay.Keys.Select(k => k.Key).ToList();
            Assert.Equal(order.IndexOf(SettingsSchema.DuplicateOperatorChanceKey) + 1, order.IndexOf(SettingsSchema.BotPersonalitiesKey));
            Assert.Equal(order.IndexOf(SettingsSchema.BotPersonalitiesKey) + 1, order.IndexOf(SettingsSchema.BotPersonalityJitterKey));
            Assert.Equal(order.IndexOf(SettingsSchema.BotPersonalityJitterKey) + 1, order.IndexOf(SettingsSchema.BotBodyguardKey));
            SettingDefinition personalities = gameplay.Keys.Single(k => k.Key == "embedded.bots.personalities");
            Assert.Equal(SettingsSchema.TypeBool, personalities.Type);
            Assert.Equal(true, personalities.Default);
            Assert.Equal(SettingsSchema.Restart, personalities.Apply);
            Assert.Contains("'botpersona' patch", personalities.Help);
            Assert.Contains("the team's average aim unchanged", personalities.Help);
            Assert.DoesNotContain("average strength stays the same", personalities.Help);   // review fix: only the aim is zero-sum
            SettingDefinition jitter = gameplay.Keys.Single(k => k.Key == "embedded.bots.personalityJitter");
            Assert.Equal(SettingsSchema.TypeNumber, jitter.Type);
            Assert.Equal(0.15, jitter.Default);
            Assert.Equal(0.0, jitter.Min);
            Assert.Equal(0.3, jitter.Max);
            SettingDefinition guard = gameplay.Keys.Single(k => k.Key == "embedded.bots.bodyguard");
            Assert.Equal(false, guard.Default);
            Assert.Contains("Enemy bots never follow or protect anyone", guard.Help);
            foreach (string key in new[] { SettingsSchema.BotPersonalitiesKey, SettingsSchema.BotPersonalityJitterKey, SettingsSchema.BotBodyguardKey })
                Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == key);
        }

        /// <summary>
        /// Build 36 part 3 (patch 'botemotes'): the emote level (off, calm, normal, lively; normal by default) and the probe (off by
        /// default), right after the bodyguard key, both platforms.
        /// </summary>
        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheBotEmoteKeysAreOnBothPlatformsWithTheirDefaults(string platform)
        {
            SettingGroupView gameplay = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay");
            List<string> order = gameplay.Keys.Select(k => k.Key).ToList();
            Assert.Equal(order.IndexOf(SettingsSchema.BotBodyguardKey) + 1, order.IndexOf(SettingsSchema.BotEmotesKey));
            Assert.Equal(order.IndexOf(SettingsSchema.BotEmotesKey) + 1, order.IndexOf(SettingsSchema.BotEmoteProbeKey));
            SettingDefinition emotes = gameplay.Keys.Single(k => k.Key == "embedded.bots.emotes");
            Assert.Equal(SettingsSchema.TypeEnum, emotes.Type);
            Assert.Equal("normal", emotes.Default);
            Assert.Equal(new[] { "off", "calm", "normal", "lively" }, emotes.Options);
            Assert.Equal(SettingsSchema.Restart, emotes.Apply);
            Assert.Contains("'botemotes' patch", emotes.Help);
            Assert.Contains("at most 3 per minute", emotes.Help);
            Assert.Contains("never while you are fighting", emotes.Help);
            SettingDefinition probe = gameplay.Keys.Single(k => k.Key == "embedded.bots.emoteProbe");
            Assert.Equal(SettingsSchema.TypeBool, probe.Type);
            Assert.Equal(false, probe.Default);
            Assert.Equal(SettingsSchema.Restart, probe.Apply);
            foreach (string key in new[] { SettingsSchema.BotEmotesKey, SettingsSchema.BotEmoteProbeKey })
                Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == key);
        }

        /// <summary>
        /// Build 36 part 4 (patch 'botloadout'): generated bot profiles (on), skin variety (on), weapon variety (off) and the cheap unlock
        /// (on), right after the emote probe, both platforms.
        /// </summary>
        [Theory]
        [InlineData("windows")]
        [InlineData("android")]
        public void TheBotLoadoutKeysAreOnBothPlatformsWithTheirDefaults(string platform)
        {
            SettingGroupView gameplay = SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "gameplay");
            List<string> order = gameplay.Keys.Select(k => k.Key).ToList();
            string[] keys = { SettingsSchema.BotGeneratedProfileKey, SettingsSchema.BotLoadoutVarietyKey, SettingsSchema.BotWeaponVarietyKey, SettingsSchema.BotCheapUnlockKey };
            Assert.Equal(new[] { "embedded.bots.generatedProfile", "embedded.bots.loadoutVariety", "embedded.bots.weaponVariety", "embedded.bots.cheapUnlock" }, keys);
            Assert.Equal(order.IndexOf(SettingsSchema.BotEmoteProbeKey) + 1, order.IndexOf(keys[0]));
            for (int i = 1; i < keys.Length; i++) Assert.Equal(order.IndexOf(keys[i - 1]) + 1, order.IndexOf(keys[i]));
            bool[] defaults = { true, true, false, true };
            for (int i = 0; i < keys.Length; i++)
            {
                SettingDefinition d = gameplay.Keys.Single(k => k.Key == keys[i]);
                Assert.Equal(SettingsSchema.TypeBool, d.Type);
                Assert.Equal(defaults[i], d.Default);
                Assert.Equal(SettingsSchema.Restart, d.Apply);
                Assert.DoesNotContain(SettingsSchema.GroupsFor(platform).Single(v => v.Group.Id == "advanced").Advanced, kv => kv.Key == keys[i]);
            }
            SettingDefinition generated = gameplay.Keys.Single(k => k.Key == keys[0]);
            Assert.Contains("'botloadout' patch", generated.Help);
            Assert.Contains("a pause of a few seconds remains", generated.Help);
            Assert.Contains("can make bots a little stronger or weaker", gameplay.Keys.Single(k => k.Key == keys[2]).Help);
        }

        /// <summary>
        /// Build 27 (patch 'fpslimit'): the PC page's frame rate limit, right after the graphics profile keys; editable, applied at
        /// once, "game" by default, the choices of PcFrameRate.Options; never shown on another platform.
        /// </summary>
        [Fact]
        public void TheFrameRateLimitIsAPcGraphicsKeyAppliedAtOnce()
        {
            List<SettingDefinition> pc = SettingsSchema.GroupsFor("windows").Single(v => v.Group.Id == "graphics").Keys;
            Assert.Equal(new[] { "graphics.profile", "graphics.fullProfile", "graphics.pcFpsLimit" }, pc.Select(k => k.Key));
            SettingDefinition key = pc[2];
            Assert.Same(SettingsSchema.Find(SettingsSchema.GraphicsPcFpsLimitKey), key);
            Assert.Equal("graphics.pcFpsLimit", SettingsSchema.GraphicsPcFpsLimitKey);
            Assert.Equal("Frame rate limit", key.Label);
            Assert.Equal(SettingsSchema.TypeEnum, key.Type);
            Assert.Equal("game", key.Default);
            Assert.Equal(SettingsSchema.Live, key.Apply);
            Assert.True(key.Editable);
            Assert.Equal(new[] { "game", "30", "60", "90", "120", "144", "165", "240", "unlimited" }, key.Options);
            foreach (string phrase in new[] { "in-game FPS LIMIT", "VSYNC", "Unlimited", "1000 FPS", "'botmove'", "'fpslimit'", "Applies at once" })
                Assert.Contains(phrase, key.Help);
            Assert.True(SettingsSchema.Validate(key, "unlimited", out object normalized, out string problem), problem);
            Assert.Equal("unlimited", normalized);
            Assert.False(SettingsSchema.Validate(key, "75", out normalized, out problem));
            Assert.False(SettingsSchema.Validate(key, -1L, out normalized, out problem));
            Assert.True(SettingsSchema.IsWindowsOnly(key.Key));
            Assert.False(SettingsSchema.IsWindowsOnly("graphics.profile"));
            foreach (string other in new[] { "android", "directory", null })
                Assert.DoesNotContain(SettingsSchema.GroupsFor(other).SelectMany(v => v.Keys), k => k.Key == key.Key);
        }

        [Fact]
        public void WindowsHasThePcWordingOfTheGraphicsProfile()
        {
            SettingDefinition pc = SettingsSchema.GroupsFor("windows").Single(v => v.Group.Id == "graphics").Keys.Single(k => k.Key == "graphics.profile");
            SettingDefinition android = SettingsSchema.Find("graphics.profile");
            Assert.Contains("the game's choice for this PC", pc.Help);
            Assert.Contains("Ultra: HighGPU on PC, which has no High_Ultra", pc.Help);
            // GameOptions_windows.json's GPU selection (WR2 verify #18): no "MidGPU on cards it does not know" on PC.
            Assert.DoesNotContain("MidGPU on", pc.Help);
            Assert.Contains("HighGPU only with at least 700 MB of GPU memory and 4 cores", pc.Help);
            Assert.Contains("MidGPU with at least 550 MB of GPU memory, 4 GB of RAM and 4 cores, otherwise LowGPU", pc.Help);
            Assert.Contains("The in-game Graphics quality (Settings › Graphics) overrides it.", pc.Help);
            Assert.Contains("32-bit process", pc.Help);
            Assert.DoesNotContain("phone", pc.Help);
            Assert.Contains("phone", android.Help); // the catalogue itself is unchanged
            // Only the text differs: type, options, default and apply are the same key.
            Assert.Equal(android.Key, pc.Key);
            Assert.Equal(android.Type, pc.Type);
            Assert.Equal(android.Options, pc.Options);
            Assert.Equal(android.Default, pc.Default);
            Assert.Equal(android.Apply, pc.Apply);
            Assert.Equal(android.Label, pc.Label);
        }

        /// <summary>No PC GPU block sets excludedLoadingLayers: on PC fullProfile only moves reducedAiUpdateFrequency.</summary>
        [Fact]
        public void WindowsHasThePcWordingOfFullProfile()
        {
            SettingDefinition pc = SettingsSchema.GroupsFor("windows").SelectMany(v => v.Keys).Single(k => k.Key == "graphics.fullProfile");
            SettingDefinition android = SettingsSchema.Find("graphics.fullProfile");
            Assert.Contains("AI update rate", pc.Help);
            Assert.Contains("On PC this is the only difference", pc.Help);
            Assert.DoesNotContain("stays unloaded", pc.Help);
            Assert.DoesNotContain("Physics", pc.Confirm);
            Assert.Contains("bot AI twice as often", pc.Confirm);
            Assert.Contains("stays unloaded", android.Help);      // the catalogue itself is unchanged
            Assert.Contains("Physics layer", android.Confirm);
            Assert.Same(android, SettingsSchema.GroupsFor("android").SelectMany(v => v.Keys).Single(k => k.Key == "graphics.fullProfile"));
            Assert.Equal(android.Type, pc.Type);
            Assert.Equal(android.Default, pc.Default);
            Assert.Equal(android.Apply, pc.Apply);
            Assert.Equal("High profiles change world loading too", android.Label);
            Assert.NotEqual(android.Label, pc.Label);
            Assert.DoesNotContain("world loading", pc.Label);
            Assert.Contains("AI rate", pc.Label);
            Assert.Equal(android.ConfirmWhen, pc.ConfirmWhen);
            Assert.Equal(android.BackupBefore, pc.BackupBefore);
        }

        /// <summary>The PC has no Downloads copies, thread dumps or exit files, and cleans %TEMP%\McvsOffline\logs too.</summary>
        [Fact]
        public void WindowsHasThePcWordingOfKeepStarts()
        {
            SettingDefinition pc = SettingsSchema.GroupsFor("windows").SelectMany(v => v.Keys).Single(k => k.Key == "logging.keepStarts");
            SettingDefinition android = SettingsSchema.Find("logging.keepStarts");
            Assert.Contains(@"McvsOffline\logs and %TEMP%\McvsOffline\logs", pc.Help);
            Assert.Contains("crash and exception files", pc.Help);
            Assert.DoesNotContain("Downloads", pc.Help);
            Assert.DoesNotContain("thread dump", pc.Help);
            Assert.DoesNotContain("exit files", pc.Help);
            Assert.Contains("Downloads/MCVS-Offline", android.Help);   // the catalogue itself is unchanged
            Assert.Equal(android.Help, SettingsSchema.GroupsFor("android").SelectMany(v => v.Keys).Single(k => k.Key == "logging.keepStarts").Help);
            Assert.Equal(android.Type, pc.Type);
            Assert.Equal(android.Default, pc.Default);
            Assert.Equal(android.Apply, pc.Apply);
            Assert.Equal(android.Label, pc.Label);
        }

        /// <summary>WR2 F5: the PC game enables every level itself, so the setting filters game.log instead.</summary>
        [Fact]
        public void WindowsHasThePcWordingOfGameLogLevels()
        {
            SettingDefinition pc = SettingsSchema.GroupsFor("windows").SelectMany(v => v.Keys).Single(k => k.Key == "gameLog.levels");
            SettingDefinition android = SettingsSchema.Find("gameLog.levels");
            Assert.Contains("game.log keeps Fatal plus the levels chosen here", pc.Help);
            Assert.DoesNotContain("--game-log", pc.Help);
            Assert.Contains("--game-log all", android.Help);
            Assert.Equal(android.Help, SettingsSchema.GroupsFor("android").SelectMany(v => v.Keys).Single(k => k.Key == "gameLog.levels").Help);
            Assert.Equal(android.Default, pc.Default);
            Assert.Equal(android.Label, pc.Label);
        }

        [Fact]
        public void WindowsShowsKeepPhysicsLayerWithItsLabelAndDescription()
        {
            SettingGroupView advanced = SettingsSchema.GroupsFor("windows").Single(v => v.Group.Id == "advanced");
            int gate = advanced.Advanced.FindIndex(kv => kv.Key == "embedded.physics.stepGateTimeoutMs");
            KeyValuePair<string, string> keep = advanced.Advanced[gate + 1];
            Assert.Equal("embedded.physics.keepPhysicsLayer", keep.Key);
            Assert.Equal("Keep the levels' Physics layer", keep.Value);
            Assert.Contains("excludedLoadingLayers", advanced.AdvancedHelp[keep.Key]);
            Assert.Contains("GameOptions_windows.json", advanced.AdvancedHelp[keep.Key]);
            Assert.Single(advanced.AdvancedHelp);
            // Read-only: it is no editable key, so the page cannot write it.
            Assert.Null(SettingsSchema.Find("embedded.physics.keepPhysicsLayer"));
        }

        [Fact]
        public void TheServedSchemaFollowsTheHostsPlatform()
        {
            using var dir = new TempDir();
            using var server = AdminTestClient.CreateServer(dir.Combine("data"));
            var host = new FakeAdminHost();
            host.Info.Platform = "android";
            server.Context.Features.Set<IAdminHost>(host);
            var client = new AdminTestClient(server);
            client.OpenSession();

            string android = MiniJson.Serialize(AdminTestClient.Json(client.Get("settings"))["groups"]);
            Assert.Contains("\"hd.enabled\"", android);
            Assert.Contains("\"notifications.request\"", android);
            Assert.DoesNotContain("keepPhysicsLayer", android);
            Assert.DoesNotContain("pcFpsLimit", android);

            host.Info.Platform = "windows";
            var groups = (List<object>)AdminTestClient.Json(client.Get("settings"))["groups"];
            string windows = MiniJson.Serialize(groups);
            foreach (string key in new[] { "\"hd.enabled\"", "\"install.manageInstaller\"", "\"notifications.request\"",
                                           "\"diagnostics.publicLogCopy\"", "\"diagnostics.threadDump\"",
                                           "\"diagnostics.hitchDumps\"" })
                Assert.DoesNotContain(key, windows);
            Assert.Contains("this PC", windows);
            Assert.Contains("\"graphics.pcFpsLimit\"", windows);
            var keep = groups.Cast<Dictionary<string, object>>().Single(g => (string)g["id"] == "advanced")["keys"] as List<object>;
            var entry = keep.Cast<Dictionary<string, object>>().Single(e => (string)e["key"] == "embedded.physics.keepPhysicsLayer");
            Assert.Equal("Keep the levels' Physics layer", entry["label"]);
            Assert.Equal(false, entry["editable"]);
            Assert.Contains("Physics", (string)entry["help"]);
        }

        /// <summary>
        /// Build 40: the served schema and a reset follow the host's platform default of the two CRM settings: on an Android host a
        /// settings.json without them reads true (the page's value and default) and a reset writes true; on the PC host false; the
        /// Experimental mark only on the PC.
        /// </summary>
        [Fact]
        public void TheCrmSettingsDefaultsFollowTheHostsPlatform()
        {
            using var dir = new TempDir();
            using var server = AdminTestClient.CreateServer(dir.Combine("data"));
            var host = new FakeAdminHost();
            server.Context.Features.Set<IAdminHost>(host);
            var client = new AdminTestClient(server);
            client.OpenSession();
            foreach (string platform in new[] { "android", "windows" })
            {
                bool android = platform == "android";
                host.Info.Platform = platform;
                server.Context.Settings.Set(SettingsSchema.CrmBatchNewDatabaseKey, null);   // as missing: the default
                server.Context.Settings.Set(SettingsSchema.CrmIndexedApplyKey, null);
                var body = AdminTestClient.Json(client.Get("settings"));
                var entries = ((List<object>)body["groups"]).Cast<Dictionary<string, object>>().SelectMany(g => ((List<object>)g["keys"]).Cast<Dictionary<string, object>>()).ToList();
                foreach (string key in new[] { SettingsSchema.CrmBatchNewDatabaseKey, SettingsSchema.CrmIndexedApplyKey })
                {
                    Dictionary<string, object> entry = entries.Single(e => (string)e["key"] == key);
                    Assert.Equal(android, entry["default"]);
                    Assert.Equal(android, entry["value"]);
                    Assert.Equal(!android, entry.ContainsKey("experimental"));
                }
                // A reset writes the platform's default.
                server.Context.Settings.Set(SettingsSchema.CrmBatchNewDatabaseKey, !android);
                var reply = client.Post("settings/reset", new Dictionary<string, object> { ["keys"] = new List<object> { SettingsSchema.CrmBatchNewDatabaseKey } });
                Assert.Equal(200, reply.StatusCode);
                Assert.Equal(android, server.Context.Settings.Get(SettingsSchema.CrmBatchNewDatabaseKey));
            }
        }
    }
}
