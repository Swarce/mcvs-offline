using System;
using System.Collections.Generic;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Json;

namespace McvsOffline.Server.Services.Admin
{
    /// <summary>
    /// One tab of the build-37 page (docs/design/settings-page.md §2.2): a feature tab (plain switches and master switches),
    /// a fine-tune tab (every value, grouped), the Saves screen's backup settings, the read-only Advanced tab or the Developer
    /// tab (collapsed).
    /// </summary>
    public sealed class LayoutTab
    {
        public string Id { get; internal set; }

        public string Label { get; internal set; }

        /// <summary>feature, finetune, screen (rendered on another screen: <see cref="Screen"/>), readonly or developer.</summary>
        public string Kind { get; internal set; }

        /// <summary>For kind screen: the page screen that shows this tab's sections (saves).</summary>
        public string Screen { get; internal set; }

        /// <summary>One line under the tab's title, or null.</summary>
        public string Help { get; internal set; }

        public List<LayoutSection> Sections { get; internal set; }
    }

    /// <summary>A titled group of rows inside a tab (the title may be null: the tab's only section).</summary>
    public sealed class LayoutSection
    {
        public string Id { get; internal set; }

        public string Label { get; internal set; }

        public string Help { get; internal set; }

        public List<LayoutRow> Rows { get; internal set; }
    }

    /// <summary>
    /// A row: a key's home (an editable key, or a read-only key in Advanced), a master switch, or both: a master that is one
    /// key (Live events is <c>liveops.enabled</c>) is that key's home, shown as the master.
    /// </summary>
    public sealed class LayoutRow
    {
        /// <summary>The key whose home this row is, or null for a master row that is no key's home.</summary>
        public string Key { get; internal set; }

        /// <summary>The master switch this row shows (<see cref="SettingMaster.Id"/>), or null for a plain key row.</summary>
        public string Master { get; internal set; }

        /// <summary>A plainer label for this row than the key's own (null: the key's label).</summary>
        public string Label { get; internal set; }
    }

    /// <summary>One key a master switch drives (docs/design/settings-page.md §2.2 "Master switches").</summary>
    public sealed class MasterMember
    {
        public string Key { get; internal set; }

        /// <summary>
        /// The preset (on) value: what turning the master on stages when the key holds no on value; null for an off-only member
        /// (build 38: turning the master on leaves it as it is, turning it off stages <see cref="Off"/>).
        /// </summary>
        public object On { get; internal set; }

        /// <summary>The value turning the master off stages, or null: turning off leaves the key as it is.</summary>
        public object Off { get; internal set; }

        /// <summary>Other values that also count as on (emotes calm and lively), or null.</summary>
        public List<object> OnValues { get; internal set; }

        /// <summary>A number at least this counts as on (automatic backups: any count above 0), or null.</summary>
        public double? OnMin { get; internal set; }

        /// <summary>
        /// True when the key decides the master's state; false for a key the master only makes sure of when turned on (the
        /// diagnostics mode's detectors).
        /// </summary>
        public bool Counts { get; internal set; }

        /// <summary>A sentence the page shows when this member is what makes the master Custom, or null.</summary>
        public string Note { get; internal set; }
    }

    /// <summary>
    /// A master switch: one row on a feature tab that drives several existing keys (no key of its own: its state is computed
    /// from its members every time, and turning it on or off stages edits of its members in the page's normal Save).
    /// </summary>
    public sealed class SettingMaster
    {
        public string Id { get; internal set; }

        public string Label { get; internal set; }

        /// <summary>The one-line description under the switch.</summary>
        public string Help { get; internal set; }

        /// <summary>switch (on, off, custom, tuned) or preset (one of <see cref="Presets"/>, or custom).</summary>
        public string Kind { get; internal set; }

        /// <summary>The fine-tune tab and section where its members and values live (the "Fine-tune ›" link).</summary>
        public string FineTuneTab { get; internal set; }

        public string FineTuneSection { get; internal set; }

        public List<MasterMember> Members { get; internal set; }

        /// <summary>The value keys of the family: never changed by the master; away from their defaults the master is "tuned".</summary>
        public List<string> Values { get; internal set; }

        /// <summary>For kind preset: the ids of <see cref="SettingsSchema.Presets"/> it offers.</summary>
        public List<string> Presets { get; internal set; }

        /// <summary>Another master that must be on for this one to have an effect (Special Events need Live events), or null.</summary>
        public string Requires { get; internal set; }

        /// <summary>A sentence shown when the master is turned off (what still works), or null.</summary>
        public string OffNote { get; internal set; }
    }

    /// <summary>The layout as one platform shows it (<see cref="SettingsLayout.For"/>): hidden keys and empty masters left out.</summary>
    public sealed class LayoutView
    {
        public List<LayoutTab> Tabs { get; internal set; }

        public List<SettingMaster> Masters { get; internal set; }
    }

    /// <summary>
    /// The build-37 page's layout (docs/design/settings-page.md §2.2): which tab and section each key lives in, the master
    /// switches, the one-line summaries and the Advanced grouping. It renames and removes nothing: every key keeps its name,
    /// type, default and validation in <see cref="SettingsSchema"/>, so settings.json and saves stay compatible, and
    /// <c>GET settings</c> keeps its old <c>groups</c> beside the new <c>layout</c> for an older page.
    /// </summary>
    public static class SettingsLayout
    {
        public const string KindFeature = "feature";
        public const string KindFineTune = "finetune";
        public const string KindScreen = "screen";
        public const string KindReadOnly = "readonly";
        public const string KindDeveloper = "developer";

        public const string MasterSwitch = "switch";
        public const string MasterPreset = "preset";

        public const string StateOn = "on";
        public const string StateOff = "off";
        public const string StateCustom = "custom";
        public const string StateTuned = "tuned";

        /// <summary>The layout format: bumped when a page must not read an older server's layout.</summary>
        public const long Version = 1;

        /// <summary>The rule the page applies (and <see cref="StateOf"/> computes), in words for the docs and the page's help.</summary>
        public const string StateRule =
            "A master switch is On when every key it counts holds an on value, Off when every key it counts that it can turn "
            + "off holds its off value, and Custom otherwise. On while a member holds another on value than its preset, or a "
            + "value of its family differs from its default, is On (tuned). A preset choice is the preset whose values every "
            + "member holds, else Custom. Keys hidden on this platform are left out.";

        private static readonly List<SettingMaster> MasterList = BuildMasters();
        private static readonly List<LayoutTab> TabList = BuildTabs();
        private static readonly Dictionary<string, string> SummaryMap = BuildSummaries();

        /// <summary>Every tab, on every platform, in page order.</summary>
        public static List<LayoutTab> Tabs
        {
            get { return new List<LayoutTab>(TabList); }
        }

        /// <summary>Every master switch, on every platform.</summary>
        public static List<SettingMaster> Masters
        {
            get { return new List<SettingMaster>(MasterList); }
        }

        /// <summary>The master <paramref name="id"/>, or null.</summary>
        public static SettingMaster FindMaster(string id)
        {
            foreach (SettingMaster m in MasterList)
            {
                if (string.Equals(m.Id, id, StringComparison.Ordinal)) return m;
            }
            return null;
        }

        /// <summary>The one-line description of a key (the full text stays in its help), or null.</summary>
        public static string SummaryOf(string key)
        {
            string summary;
            return key != null && SummaryMap.TryGetValue(key, out summary) ? summary : null;
        }

        /// <summary>
        /// The layout as <paramref name="platform"/> (<c>AdminHostInfo.Platform</c>) shows it: rows of keys that platform hides
        /// (<see cref="SettingsSchema.IsShownOn"/>), members it hides, masters with no member left (and their rows), and sections
        /// and tabs left empty are dropped.
        /// </summary>
        public static LayoutView For(string platform)
        {
            var masters = new List<SettingMaster>();
            var shownMasters = new HashSet<string>(StringComparer.Ordinal);
            foreach (SettingMaster m in MasterList)
            {
                var members = new List<MasterMember>();
                foreach (MasterMember member in m.Members)
                {
                    if (SettingsSchema.IsShownOn(member.Key, platform)) members.Add(member);
                }
                if (members.Count == 0) continue;
                var values = new List<string>();
                foreach (string key in m.Values)
                {
                    if (SettingsSchema.IsShownOn(key, platform)) values.Add(key);
                }
                var copy = (SettingMaster)MemberwiseCopy(m);
                copy.Members = members;
                copy.Values = values;
                masters.Add(copy);
                shownMasters.Add(m.Id);
            }
            var tabs = new List<LayoutTab>();
            foreach (LayoutTab tab in TabList)
            {
                var sections = new List<LayoutSection>();
                foreach (LayoutSection section in tab.Sections)
                {
                    var rows = new List<LayoutRow>();
                    foreach (LayoutRow row in section.Rows)
                    {
                        if (row.Master != null ? shownMasters.Contains(row.Master) : IsShown(tab, row.Key, platform)) rows.Add(row);
                    }
                    if (rows.Count == 0) continue;
                    sections.Add(new LayoutSection { Id = section.Id, Label = section.Label, Help = section.Help, Rows = rows });
                }
                if (sections.Count == 0) continue;
                tabs.Add(new LayoutTab { Id = tab.Id, Label = tab.Label, Kind = tab.Kind, Screen = tab.Screen, Help = tab.Help, Sections = sections });
            }
            return new LayoutView { Tabs = tabs, Masters = masters };
        }

        private static bool IsShown(LayoutTab tab, string key, string platform)
        {
            if (tab.Kind != KindReadOnly) return SettingsSchema.IsShownOn(key, platform);
            foreach (SettingGroupView view in SettingsSchema.GroupsFor(platform))
            {
                if (view.Group.Id != "advanced") continue;
                foreach (KeyValuePair<string, string> kv in view.Advanced)
                {
                    if (kv.Key == key) return true;
                }
            }
            return false;
        }

        private static object MemberwiseCopy(SettingMaster m)
        {
            return new SettingMaster
            {
                Id = m.Id, Label = m.Label, Help = m.Help, Kind = m.Kind, FineTuneTab = m.FineTuneTab, FineTuneSection = m.FineTuneSection,
                Members = m.Members, Values = m.Values, Presets = m.Presets, Requires = m.Requires, OffNote = m.OffNote,
            };
        }

        /// <summary>
        /// The apply badge of a master: the slowest of its members' (restart, then menu, then live), as the platform shows them.
        /// </summary>
        public static string ApplyOf(SettingMaster master)
        {
            string slowest = SettingsSchema.Live;
            foreach (MasterMember member in master.Members)
            {
                SettingDefinition def = SettingsSchema.Find(member.Key);
                if (def == null) continue;
                if (Rank(def.Apply) > Rank(slowest)) slowest = def.Apply;
            }
            return slowest;
        }

        private static int Rank(string apply)
        {
            return apply == SettingsSchema.Restart ? 2 : apply == SettingsSchema.Menu ? 1 : 0;
        }

        /// <summary>
        /// The master's state from the values <paramref name="valueOf"/> gives (the page: a pending edit, else the server's value;
        /// here the server's value): <see cref="StateOn"/>, <see cref="StateOff"/>, <see cref="StateCustom"/> or
        /// <see cref="StateTuned"/> for a switch; a preset id or <see cref="StateCustom"/> for a preset choice (<see cref="StateRule"/>).
        /// </summary>
        public static string StateOf(SettingMaster master, Func<string, object> valueOf)
        {
            if (master.Kind == MasterPreset)
            {
                foreach (SettingPreset preset in SettingsSchema.Presets)
                {
                    if (master.Presets == null || !master.Presets.Contains(preset.Id)) continue;
                    bool all = true;
                    foreach (MasterMember member in master.Members)
                    {
                        object want;
                        if (!preset.Values.TryGetValue(member.Key, out want) || !Same(valueOf(member.Key), want)) all = false;
                    }
                    if (all) return preset.Id;
                }
                return StateCustom;
            }
            bool allOn = true, allOff = true, anyCounted = false, tuned = false;
            foreach (MasterMember member in master.Members)
            {
                if (!member.Counts) continue;
                anyCounted = true;
                object value = valueOf(member.Key);
                if (!IsOn(member, value)) allOn = false;
                else if (!Same(value, member.On)) tuned = true;
                if (member.Off != null && !Same(value, member.Off)) allOff = false;
            }
            if (!anyCounted) return StateCustom;
            if (allOn)
            {
                foreach (string key in master.Values)
                {
                    // Build 40 review: the platform-less default; right while no key with a per-platform default is a master's value
                    // (SettingsLayoutTests.NoKeyWithAPlatformDefaultIsAMastersMemberOrValue).
                    SettingDefinition def = SettingsSchema.Find(key);
                    if (def != null && !Same(valueOf(key), def.Default)) tuned = true;
                }
                return tuned ? StateTuned : StateOn;
            }
            return allOff ? StateOff : StateCustom;
        }

        /// <summary>Whether <paramref name="value"/> counts as on for <paramref name="member"/>.</summary>
        public static bool IsOn(MasterMember member, object value)
        {
            if (Same(value, member.On)) return true;
            if (member.OnValues != null)
            {
                foreach (object v in member.OnValues)
                {
                    if (Same(value, v)) return true;
                }
            }
            if (member.OnMin.HasValue)
            {
                double? d = AsDouble(value);
                if (d.HasValue && d.Value >= member.OnMin.Value) return true;
            }
            return false;
        }

        /// <summary>Equal values, with numbers compared as numbers (5 and 5.0, 0.02 and 0.0200000001).</summary>
        public static bool Same(object a, object b)
        {
            double? x = AsDouble(a), y = AsDouble(b);
            if (x.HasValue && y.HasValue) return Math.Abs(x.Value - y.Value) < 1e-9;
            return JsonValue.DeepEquals(a, b);
        }

        private static double? AsDouble(object value)
        {
            if (value is long) return (long)value;
            if (value is double) return (double)value;
            if (value is int) return (int)value;
            return null;
        }

        // ------------------------------------------------------------------ JSON (GET settings → "layout")

        /// <summary>
        /// The <c>layout</c> object of <c>GET settings</c>: version, the state rule, the platform's tabs and masters (each with
        /// its apply badge and its state from <paramref name="valueOf"/>), and per key its home (tab, section) and its master
        /// and role (member or value).
        /// </summary>
        public static Dictionary<string, object> Describe(string platform, Func<string, object> valueOf)
        {
            LayoutView view = For(platform);
            var o = new Dictionary<string, object>(StringComparer.Ordinal);
            o["version"] = Version;
            o["stateRule"] = StateRule;
            var homes = new Dictionary<string, object>(StringComparer.Ordinal);
            var tabs = new List<object>();
            foreach (LayoutTab tab in view.Tabs)
            {
                var t = new Dictionary<string, object>(StringComparer.Ordinal);
                t["id"] = tab.Id;
                t["label"] = tab.Label;
                t["kind"] = tab.Kind;
                if (tab.Screen != null) t["screen"] = tab.Screen;
                t["help"] = tab.Help;
                var sections = new List<object>();
                foreach (LayoutSection section in tab.Sections)
                {
                    var s = new Dictionary<string, object>(StringComparer.Ordinal);
                    s["id"] = section.Id;
                    s["label"] = section.Label;
                    s["help"] = section.Help;
                    var rows = new List<object>();
                    foreach (LayoutRow row in section.Rows)
                    {
                        var r = new Dictionary<string, object>(StringComparer.Ordinal);
                        if (row.Master != null) r["master"] = row.Master;
                        if (row.Key != null) r["key"] = row.Key;
                        if (row.Label != null) r["label"] = row.Label;
                        rows.Add(r);
                        if (row.Key == null) continue;
                        var home = new Dictionary<string, object>(StringComparer.Ordinal);
                        home["tab"] = tab.Id;
                        home["section"] = section.Id;
                        homes[row.Key] = home;
                    }
                    s["rows"] = rows;
                    sections.Add(s);
                }
                t["sections"] = sections;
                tabs.Add(t);
            }
            o["tabs"] = tabs;

            var masters = new List<object>();
            foreach (SettingMaster m in view.Masters)
            {
                var d = new Dictionary<string, object>(StringComparer.Ordinal);
                d["id"] = m.Id;
                d["label"] = m.Label;
                d["help"] = m.Help;
                d["kind"] = m.Kind;
                d["apply"] = ApplyOf(m);
                d["fineTune"] = m.FineTuneTab;
                d["fineTuneSection"] = m.FineTuneSection;
                d["requires"] = m.Requires;
                d["offNote"] = m.OffNote;
                var members = new List<object>();
                foreach (MasterMember member in m.Members)
                {
                    var e = new Dictionary<string, object>(StringComparer.Ordinal);
                    e["key"] = member.Key;
                    e["on"] = JsonValue.DeepClone(member.On);
                    e["off"] = JsonValue.DeepClone(member.Off);
                    if (member.OnValues != null) e["onValues"] = JsonValue.DeepClone(member.OnValues);
                    if (member.OnMin.HasValue) e["onMin"] = member.OnMin.Value;
                    e["counts"] = member.Counts;
                    if (member.Note != null) e["note"] = member.Note;
                    members.Add(e);
                    Role(homes, member.Key, m.Id, "member");
                }
                d["members"] = members;
                var values = new List<object>();
                foreach (string key in m.Values)
                {
                    values.Add(key);
                    Role(homes, key, m.Id, "value");
                }
                d["values"] = values;
                if (m.Presets != null) d["presets"] = new List<object>(m.Presets.ToArray());
                d["state"] = valueOf == null ? null : StateOf(m, valueOf);
                masters.Add(d);
            }
            o["masters"] = masters;
            o["keys"] = homes;
            return o;
        }

        private static void Role(Dictionary<string, object> homes, string key, string master, string role)
        {
            object home;
            if (!homes.TryGetValue(key, out home)) return;
            var h = (Dictionary<string, object>)home;
            h["master"] = master;
            h["role"] = role;
        }

        // ------------------------------------------------------------------ the masters (docs/design/settings-page.md §2.2)

        private static MasterMember Member(string key, object on, object off)
        {
            return new MasterMember { Key = key, On = on, Off = off, Counts = true };
        }

        private static MasterMember Ensure(string key, object on)
        {
            return new MasterMember { Key = key, On = on, Off = null, Counts = false };
        }

        /// <summary>
        /// Build 38: a key the master only turns off (no on value: turning the master on leaves it as it is; it does not decide the
        /// state). Dynamic bots off also stops the emote test, so off is a clean "the game's own bots" baseline.
        /// </summary>
        private static MasterMember OffOnly(string key, object off)
        {
            return new MasterMember { Key = key, On = null, Off = off, Counts = false };
        }

        private static List<string> Keys(params string[] keys)
        {
            return new List<string>(keys);
        }

        /// <summary>The note on Faster match start when the lighter bot profiles are off (fully off, or Custom with that part off).</summary>
        internal const string BotSkinsNeedGeneratedProfile = "Bots then wear what you equipped: their skins need the lighter bot profiles.";

        private static List<SettingMaster> BuildMasters()
        {
            var emotes = Member(SettingsSchema.BotEmotesKey, "normal", "off");
            emotes.OnValues = new List<object> { "calm", "lively" };
            var sameFrame = Member(SettingsSchema.SettingsMenuSameFrameKey, true, false);
            sameFrame.Note = "The game turned 'Lay out Settings before it is drawn' off after a start that ended during it; turn it on "
                             + "to try again.";
            var rotation = Member("liveops.arenaRotation", "rotate", null);
            rotation.OnValues = new List<object>();
            foreach (string choice in SettingsSchema.ArenaRotationChoices)
            {
                if (choice != "off" && choice != "rotate") rotation.OnValues.Add(choice);
            }
            rotation.Note = "Special Event mode is set to off in Live ops.";
            // Build 38 review: the skins of Dynamic bots need the lighter profiles, which are in Faster match start; the note shows
            // when that master is at Custom with this part off (its OffNote covers fully off).
            var generated = Member(SettingsSchema.BotGeneratedProfileKey, true, false);
            generated.Note = BotSkinsNeedGeneratedProfile;
            var keep = Member("storage.backups.keep", 20L, 0L);
            keep.OnMin = 1;

            return new List<SettingMaster>
            {
                // Build 38 (owner decision "Keep spawn speedups on"): Dynamic bots controls only how bots play; the three spawn
                // speedups are their own master, Faster match start. Off also stops the emote test (an off-only member).
                new SettingMaster
                {
                    Id = "dynamicBots", Label = "Dynamic bots", Kind = MasterSwitch,
                    Help = "Bots pick different operators, have their own play style, emote now and then, and wear your skins. Off: "
                           + "the game's own bots (the emote test in Developer turns off too).",
                    FineTuneTab = "bots", FineTuneSection = "operators",
                    Members = new List<MasterMember>
                    {
                        Member(SettingsSchema.DistinctOperatorsKey, true, false),
                        Member(SettingsSchema.AvoidPlayerOperatorKey, true, false),
                        Member(SettingsSchema.BotPersonalitiesKey, true, false),
                        emotes,
                        Member(SettingsSchema.BotLoadoutVarietyKey, true, false),
                        OffOnly(SettingsSchema.BotEmoteProbeKey, false),
                    },
                    Values = Keys(SettingsSchema.DuplicateOperatorChanceKey, SettingsSchema.BotPersonalityJitterKey,
                                  SettingsSchema.BotBodyguardKey, SettingsSchema.BotWeaponVarietyKey),
                },
                new SettingMaster
                {
                    Id = "fasterMatchStart", Label = "Faster match start", Kind = MasterSwitch,
                    Help = "Shortens the pause when a match with bots starts: one read of your profile for all bots, lighter bot "
                           + "profiles and a quicker operator unlock. A pause of a few seconds remains. Off: the game's own bot spawn, "
                           + "a longer freeze.",
                    FineTuneTab = "bots", FineTuneSection = "loading",
                    Members = new List<MasterMember>
                    {
                        Member(SettingsSchema.FastSpawnKey, true, false),
                        generated,
                        Member(SettingsSchema.BotCheapUnlockKey, true, false),
                    },
                    Values = Keys(),
                    OffNote = BotSkinsNeedGeneratedProfile,
                },
                new SettingMaster
                {
                    Id = "smootherMatches", Label = "Smoother matches", Kind = MasterSwitch,
                    Help = "MCVS Encore's fixes: no profile autosave in the middle of a match, faster profile saves, bots that move at "
                           + "any frame rate. Off: the game's own code, for a comparison.",
                    FineTuneTab = "graphicsDetails", FineTuneSection = "fixes",
                    Members = new List<MasterMember>
                    {
                        Member(SettingsSchema.GsMatchAutoSaveKey, false, true),
                        Member(SettingsSchema.FastSaveKey, true, false),
                        Member(SettingsSchema.BotsMoveFromRestKey, true, false),
                    },
                    Values = Keys(),
                },
                new SettingMaster
                {
                    Id = "tidyMenus", Label = "Tidy game menus", Kind = MasterSwitch,
                    Help = "Hides the game's buttons that cannot work offline (social media, forum, customer care, Facebook, Google "
                           + "Play Games) and centres what is left.",
                    FineTuneTab = "menus", FineTuneSection = "gameMenus",
                    Members = new List<MasterMember>
                    {
                        Member(SettingsSchema.SettingsMenuTrimKey, true, false),
                        sameFrame,
                        Member(SettingsSchema.SettingsMenuAboutCentreKey, true, false),
                        Member(SettingsSchema.AccountMenuHideDeadButtonsKey, true, false),
                    },
                    Values = Keys(),
                },
                new SettingMaster
                {
                    Id = "rewardsPace", Label = "Rewards pace", Kind = MasterPreset,
                    Help = "How fast you earn VersusCoins, Credits and XP, and what the shop costs.",
                    FineTuneTab = "economy", FineTuneSection = "multipliers",
                    Members = new List<MasterMember>
                    {
                        Member("economy.versusCoinsMultiplier", 1.0, null),
                        Member("economy.creditsMultiplier", 1.0, null),
                        Member("economy.xpMultiplier", 1.0, null),
                        Member("economy.priceMultiplier", 1.0, null),
                        Member("crm.dailyCapMultiplier", 1.0, null),
                    },
                    Values = Keys(),
                    Presets = Keys("standard", "relaxed", "fast"),
                },
                new SettingMaster
                {
                    Id = "liveEvents", Label = "Live events", Kind = MasterSwitch,
                    Help = "Division seasons, daily missions and weekly events.",
                    FineTuneTab = "liveops", FineTuneSection = "eventTypes",
                    Members = new List<MasterMember> { Member("liveops.enabled", true, false) },
                    Values = Keys("liveops.divisionSeasons", "liveops.dailyQuests", "liveops.weeklyEvents"),
                    OffNote = "Off also stops the Special Events.",
                },
                new SettingMaster
                {
                    Id = "specialEvents", Label = "Special Events", Kind = MasterSwitch,
                    Help = "A new Arena mode every few hours, filled with bots, with a bonus on wins.",
                    FineTuneTab = "liveops", FineTuneSection = "specialEvents",
                    Members = new List<MasterMember> { Member("liveops.arenaEvents", true, false), rotation },
                    Values = Keys("liveops.arenaHours", "liveops.arenaMap"),
                    Requires = "liveEvents",
                    OffNote = "Once the game has shown a Special Event, turning them off applies after a restart.",
                },
                new SettingMaster
                {
                    Id = "redeemCodes", Label = "Redeem codes", Kind = MasterSwitch,
                    Help = "Unlock codes in Settings › Account › Redeem code.",
                    FineTuneTab = "menus", FineTuneSection = "codes",
                    Members = new List<MasterMember>
                    {
                        Member("assets.couponsEnabled", true, false),
                        Member("crm.redeemCoupons", true, false),
                    },
                    Values = Keys(),
                    OffNote = "The code that opens this page stops working with the button; the MCVS Encore button in Settings › "
                              + "Account and the inbox message still open it.",
                },
                new SettingMaster
                {
                    Id = "bugReportMode", Label = "Diagnostics for bug reports", Kind = MasterSwitch,
                    Help = "For the next " + Settings.DiagnosticsModeStarts.ToString(System.Globalization.CultureInfo.InvariantCulture)
                           + " starts the logs record everything, then it turns itself off. Turn it on, restart, play until the "
                           + "problem shows, then share the logs.",
                    FineTuneTab = "diagnostics", FineTuneSection = "mode",
                    Members = new List<MasterMember>
                    {
                        Member(Settings.DiagnosticsModeKey, true, false),
                        Ensure("diagnostics.watchdog", true),
                        Ensure("diagnostics.threadDump", true),
                        Ensure("gameLog.file", true),
                    },
                    Values = Keys(),
                },
                new SettingMaster
                {
                    Id = "autoBackups", Label = "Automatic backups", Kind = MasterSwitch,
                    Help = "A backup of your save every few minutes of play; the newest ones are kept.",
                    FineTuneTab = "saves", FineTuneSection = "backups",
                    Members = new List<MasterMember> { keep },
                    Values = Keys("storage.backups.intervalMinutes"),
                    OffNote = "No new automatic backups; the existing ones stay.",
                },
            };
        }

        // ------------------------------------------------------------------ the tabs (docs/design/settings-page.md §2.2)

        private static LayoutRow K(string key)
        {
            return new LayoutRow { Key = key };
        }

        private static LayoutRow K(string key, string label)
        {
            return new LayoutRow { Key = key, Label = label };
        }

        private static LayoutRow M(string master)
        {
            return new LayoutRow { Master = master };
        }

        /// <summary>A master that is one key: the row is that key's home.</summary>
        private static LayoutRow M(string master, string key)
        {
            return new LayoutRow { Master = master, Key = key };
        }

        private static LayoutSection S(string id, string label, string help, params LayoutRow[] rows)
        {
            return new LayoutSection { Id = id, Label = label, Help = help, Rows = new List<LayoutRow>(rows) };
        }

        private static LayoutTab T(string id, string label, string kind, string help, params LayoutSection[] sections)
        {
            return new LayoutTab { Id = id, Label = label, Kind = kind, Help = help, Sections = new List<LayoutSection>(sections) };
        }

        private static LayoutSection R(string id, string label, params string[] keys)
        {
            var rows = new LayoutRow[keys.Length];
            for (int i = 0; i < keys.Length; i++) rows[i] = K(keys[i]);
            return S(id, label, null, rows);
        }

        private static List<LayoutTab> BuildTabs()
        {
            var saves = T("saves", "Backups", KindScreen, "Automatic backups of your save.",
                          S("backups", "Backup settings", null, K("storage.backups.keep"), K("storage.backups.intervalMinutes")));
            saves.Screen = "saves";
            return new List<LayoutTab>
            {
                // Feature tabs: plain switches, three plain choices and the master switches.
                T("gameplay", "Gameplay", KindFeature, null,
                  S("matches", "Matches", null, K("instantBots"), M("fasterMatchStart")),
                  S("bots", "Bots and rivals", null, M("dynamicBots"), K("crm.botNames"), K("leaderboards.virtualPlayers"))),
                T("graphics", "Graphics & performance", KindFeature, null,
                  S("main", null, null, K("graphics.profile"), K("hd.enabled"),
                    K(SettingsSchema.SettingsMenuPerformanceKey, "PERFORMANCE page in the game's Settings"),
                    K(SettingsSchema.GraphicsPcFpsLimitKey), M("smootherMatches"))),
                T("progress", "Progress", KindFeature, null,
                  S("main", null, null, M("rewardsPace"), K(SettingsSchema.CollectorEnabledKey), M("liveEvents", "liveops.enabled"), M("specialEvents", "liveops.arenaEvents"),
                    M("redeemCodes"), K("unlockAll"))),
                T("system", "System", KindFeature, null,
                  S("main", null, null, M("tidyMenus"), M("autoBackups"), K("storage.autoRestoreCorrupt"), M("bugReportMode"),
                    K("tracking.disable"), K("crm.newsfeedLink")),
                  S("page", "This page", null, K(SettingsSchema.AppearanceKey), K(SettingsSchema.MotionKey))),

                // Fine-tune tabs: every value, grouped.
                T("bots", "Bot behaviour", KindFineTune, "The parts of Dynamic bots and of Faster match start.",
                  R("operators", "Operators", SettingsSchema.DistinctOperatorsKey, SettingsSchema.AvoidPlayerOperatorKey,
                    SettingsSchema.DuplicateOperatorChanceKey),
                  R("personalities", "Personalities", SettingsSchema.BotPersonalitiesKey, SettingsSchema.BotPersonalityJitterKey,
                    SettingsSchema.BotBodyguardKey),
                  R("emotes", "Emotes", SettingsSchema.BotEmotesKey),
                  R("loadouts", "Loadouts", SettingsSchema.BotLoadoutVarietyKey, SettingsSchema.BotWeaponVarietyKey),
                  // Build 39: the last two rows are the CRM settings, not members of Faster match start (its On preset does not
                  // turn them on and they do not change its state); build 40: on by default on Android, experimental on PC.
                  S("loading", "Match loading", null, K(SettingsSchema.FastSpawnKey), K(SettingsSchema.BotGeneratedProfileKey),
                    K(SettingsSchema.BotCheapUnlockKey), K(SettingsSchema.CrmBatchNewDatabaseKey), K(SettingsSchema.CrmIndexedApplyKey))),
                T("graphicsDetails", "Graphics details", KindFineTune, null,
                  R("profile", "Profile", "graphics.fullProfile"),
                  S("performancePage", "PERFORMANCE page values", "The game's PERFORMANCE page changes these too.",
                    K(SettingsSchema.GraphicsMsaaKey), K(SettingsSchema.GraphicsRenderScaleKey), K(SettingsSchema.GraphicsLowResMapsKey)),
                  R("fixes", "Performance fixes", SettingsSchema.GsMatchAutoSaveKey, SettingsSchema.FastSaveKey,
                    SettingsSchema.BotsMoveFromRestKey)),
                T("economy", "Economy", KindFineTune, null,
                  R("multipliers", "Multipliers", "economy.versusCoinsMultiplier", "economy.creditsMultiplier", "economy.xpMultiplier",
                    "economy.priceMultiplier", "crm.dailyCapMultiplier"),
                  R("crate", "Cosmetic crate", "economy.collector.itemsPerCrate")),
                T("liveops", "Live ops", KindFineTune, null,
                  R("eventTypes", "Event types", "liveops.divisionSeasons", "liveops.dailyQuests", "liveops.weeklyEvents"),
                  R("seasons", "Seasons", "liveops.seasonDays", "liveops.seasonStart", "liveops.dailyResetHour",
                    "liveops.seasonRewardMultiplier"),
                  R("weekly", "Weekly events", "liveops.modifiers", "liveops.difficulty"),
                  R("specialEvents", "Special Events", "liveops.arenaRotation", "liveops.arenaHours", "liveops.arenaMap")),
                T("menus", "Menus & codes", KindFineTune, null,
                  R("codes", "Redeem codes", "assets.couponsEnabled", "crm.redeemCoupons"),
                  R("openPage", "Opening this page", "admin.redeemCode"),
                  R("gameMenus", "Game menus", SettingsSchema.SettingsMenuTrimKey, SettingsSchema.SettingsMenuSameFrameKey,
                    SettingsSchema.SettingsMenuAboutCentreKey, SettingsSchema.AccountMenuHideDeadButtonsKey),
                  R("region", "Region", "geo.country")),
                T("diagnostics", "Diagnostics", KindFineTune, null,
                  R("mode", "Bug-report mode", Settings.DiagnosticsModeKey),
                  R("freezes", "Freeze detection", "diagnostics.watchdog", "diagnostics.threadDump", SettingsSchema.HitchDumpsKey),
                  R("logFiles", "Log files", "logging.fileLevel", "logging.keepStarts", "gameLog.file", "diagnostics.publicLogCopy")),
                saves,

                // Read-only, grouped.
                T("advanced", "Advanced", KindReadOnly, "Edit settings.json on a PC to change these.",
                  R("network", "Network", "port", "bind", "publicUrl", "lanMode", "embedded.lanAdvertiseHost", "embedded.portFallback",
                    "security.hostCheck"),
                  R("login", "Game server login", "superCredential", "superPassword", "auth.requireSuperPassword", "dataCenter"),
                  R("physics", "Physics", "embedded.physics.serverMultithreaded", "embedded.physics.clientMultithreaded",
                    "embedded.physics.stepGate", "embedded.physics.stepGateMode", "embedded.physics.stepGateTimeoutMs",
                    "embedded.physics.keepPhysicsLayer"),
                  R("start", "Game start", "embedded.manageArgs", "embedded.nativeOnlineSdk"),
                  R("installer", "Installer", "install.manageInstaller", "install.suppressUpdateCheck", "install.rebuildIndex",
                    "install.verifyRestoredData", "install.monitorInstaller"),
                  R("store", "Store and CRM", "crm.usePreconfiguration", "crm.offlineStore", "crm.iap", "crm.omitOwnedSignatures",
                    "crm.overlay", "crm.pointcutActions", "assets.coupons"),
                  R("matchmaking", "Matchmaking", "matchmaker.tsRoomCapacity", "matchmaker.gsRoomCapacity"),
                  R("storage", "Storage", "storage.cache", "storage.absentField"),
                  R("page", "This page", "admin.enabled", "admin.openVia", "admin.restartVia"),
                  R("notifications", "Notifications", "notifications.request", "notifications.requestedAt"),
                  R("logging", "Logging internals", "logging.consoleLevel", "logging.bodyLimit", "logging.fileMaxBytes", "logging.fileCount"),
                  R("graphics", "Graphics", SettingsSchema.GraphicsFpsListVersionKey)),

                // Last, its body collapsed each time it opens: options for testing and bug reports.
                T("developer", "Developer", KindDeveloper, "Options for testing and bug reports.",
                  R("testing", null, "devMenu", SettingsSchema.BotEmoteProbeKey, SettingsSchema.BotDataDiagnosticsKey, "gameLog.levels",
                    "gameLog.mute", "unlocks.batchSize")),
            };
        }

        // ------------------------------------------------------------------ one-line summaries (the full text is the help)

        private static Dictionary<string, string> BuildSummaries()
        {
            string[] list =
            {
                "instantBots", "Matches start at once; bots fill the empty slots.",
                SettingsSchema.BotsMoveFromRestKey, "A bot standing still always takes its first step, at any frame rate.",
                SettingsSchema.GsMatchAutoSaveKey, "Off: no profile autosave every 5 minutes in the middle of a match.",
                SettingsSchema.FastSaveKey, "Profile saves skip work whose result is already known.",
                SettingsSchema.FastSpawnKey, "One read of your profile for all bots of a match, not one per bot.",
                SettingsSchema.DistinctOperatorsKey, "Each bot prefers an operator nobody else in the match plays.",
                SettingsSchema.AvoidPlayerOperatorKey, "Bots also avoid the operator you play.",
                SettingsSchema.DuplicateOperatorChanceKey, "How often a team may get two bots on one operator (at most once a match).",
                SettingsSchema.BotPersonalitiesKey, "Each bot gets its own play style and temperament.",
                SettingsSchema.BotPersonalityJitterKey, "How much two bots of the same play style differ.",
                SettingsSchema.BotBodyguardKey, "One bot of your team may follow and protect you.",
                SettingsSchema.BotEmotesKey, "How often bots wave, laugh or call out; silence is the usual outcome.",
                SettingsSchema.BotEmoteProbeKey, "Test: the first enemy bot waves and laughs, and the log says whether it was sent.",
                SettingsSchema.BotGeneratedProfileKey, "Bot profiles built from the game's starter profile plus what bots use of yours.",
                SettingsSchema.BotLoadoutVarietyKey, "Bots wear skins and camos you own for their operator.",
                SettingsSchema.BotWeaponVarietyKey, "Bots may use another weapon you own (changes their strength).",
                SettingsSchema.BotCheapUnlockKey, "Unlocks the bots' operators without building every operator first.",
                SettingsSchema.CrmBatchNewDatabaseKey, "Experimental, off (untested on PC): a new table copy gets its server cells once.",
                SettingsSchema.CrmIndexedApplyKey, "Experimental, off (untested on PC): server cells find their table rows through an index.",
                SettingsSchema.SettingsMenuTrimKey, "Hides the Settings tiles that cannot work offline.",
                SettingsSchema.SettingsMenuSameFrameKey, "Prepares the Settings menu before it is drawn, so the stock menu never flashes.",
                SettingsSchema.SettingsMenuAboutCentreKey, "ABOUT centred below the tiles of the shorter Settings menu.",
                SettingsSchema.SettingsMenuPerformanceKey, "Adds Steam's PERFORMANCE page to the phone's Settings menu.",
                "devMenu", "Gameloft's developer cheat menu (a backup of your save is made first).",
                "leaderboards.virtualPlayers", "Division leaderboards filled with generated players.",
                "crm.botNames", "Bots in a match carry gamer tags made by the server.",
                "geo.country", "The two-letter country the game is told.",
                "graphics.profile", "Which of Gameloft's GPU profiles the game uses.",
                "graphics.fullProfile", "High and Ultra also change the match servers inside the game.",
                SettingsSchema.GraphicsPcFpsLimitKey, "The frame rate limit, beyond the in-game list.",
                SettingsSchema.GraphicsMsaaKey, "Antialiasing of the 3D scene.",
                SettingsSchema.GraphicsRenderScaleKey, "The resolution the 3D scene is drawn at.",
                SettingsSchema.GraphicsLowResMapsKey, "The levels' low-end versions.",
                "hd.enabled", "Installs an HD texture pack from McvsOffline/hd/ at the next start.",
                "economy.versusCoinsMultiplier", "VersusCoins for wins, defeats, MVP and the daily cap.",
                "economy.creditsMultiplier", "Credits per match.",
                "economy.xpMultiplier", "How fast you level up.",
                "economy.priceMultiplier", "VersusCoins prices in the offline shop.",
                "crm.dailyCapMultiplier", "An extra factor on the two daily caps.",
                SettingsSchema.CollectorEnabledKey, "Random cosmetic crates in missions, events and season rewards.",
                "economy.collector.itemsPerCrate", "How many items one Cosmetic crate holds.",
                "unlockAll", "Grants everything once; cannot be undone (a backup is made first).",
                "assets.couponsEnabled", "Redeem code accepts the unlock codes.",
                "crm.redeemCoupons", "Shows the Redeem code button in Settings › Account.",
                SettingsSchema.AccountMenuHideDeadButtonsKey, "Settings › Account shows only Redeem code and MCVS Encore.",
                "unlocks.batchSize", "Unlock-all rewards per batch.",
                "admin.redeemCode", "Typing this code in Redeem code opens this page.",
                "liveops.enabled", "Division seasons, daily missions and weekly events.",
                "liveops.divisionSeasons", "Ranked seasons with division leaderboards.",
                "liveops.dailyQuests", "New missions every day.",
                "liveops.weeklyEvents", "A weekly event with goals and a modifier.",
                "liveops.seasonDays", "How long a season lasts.",
                "liveops.seasonStart", "The start the seasons repeat from.",
                "liveops.dailyResetHour", "The UTC hour the daily missions change.",
                "liveops.modifiers", "The weekly event's modifier.",
                "liveops.difficulty", "How hard the season's rivals are to beat.",
                "liveops.seasonRewardMultiplier", "The size of the end-of-season rewards.",
                "liveops.arenaEvents", "A new Arena mode every few hours, filled with bots.",
                "liveops.arenaRotation", "Which Special Event mode runs.",
                "liveops.arenaHours", "How long each Special Event lasts.",
                "liveops.arenaMap", "The Special Event map.",
                "crm.newsfeedLink", "The MCVS Encore message in the game's inbox.",
                Settings.DiagnosticsModeKey, "The logs record everything for a few starts, then it turns itself off.",
                SettingsSchema.BotDataDiagnosticsKey, "One line about the game's bot data per start.",
                "storage.backups.keep", "How many automatic backups are kept per account.",
                "storage.backups.intervalMinutes", "How often an automatic backup is taken.",
                "storage.autoRestoreCorrupt", "An unreadable save is replaced by its newest readable backup.",
                "logging.fileLevel", "How much server.log records.",
                "logging.keepStarts", "How many earlier starts keep their logs.",
                "gameLog.levels", "Which of the game's own log levels are kept.",
                "gameLog.mute", "Game log categories left out.",
                "gameLog.file", "The game's own log in logs/game.log.",
                "diagnostics.watchdog", "Logs where the game waits when it freezes or hitches.",
                "diagnostics.threadDump", "Where every thread is, when the game freezes for 15 s.",
                SettingsSchema.HitchDumpsKey, "Thread dumps of the first hitches of a start.",
                "diagnostics.publicLogCopy", "Copies of the logs in Downloads/MCVS-Offline.",
                "tracking.disable", "The game's analytics are refused instead of accepted.",
                SettingsSchema.AppearanceKey, "How this page looks: glass, frosted or solid.",
                SettingsSchema.MotionKey, "How much this page moves.",
            };
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < list.Length; i += 2) map[list[i]] = list[i + 1];
            return map;
        }
    }
}
