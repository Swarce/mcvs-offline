using System;
using System.Collections.Generic;
using System.Globalization;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Json;
using McvsOffline.Server.Services.Crm.Collector;

namespace McvsOffline.Server.Services.Admin
{
    /// <summary>One key of the settings catalogue (design §3).</summary>
    public sealed class SettingDefinition
    {
        public string Key { get; internal set; }

        /// <summary>Group id: gameplay, graphics, economy, unlocks, liveops, diagnostics.</summary>
        public string Group { get; internal set; }

        public string Label { get; internal set; }

        public string Help { get; internal set; }

        /// <summary>bool, int, number, enum, string, tokens.</summary>
        public string Type { get; internal set; }

        public double? Min { get; internal set; }

        public double? Max { get; internal set; }

        public double? Step { get; internal set; }

        /// <summary>enum values, or the tokens a tokens value may hold.</summary>
        public List<string> Options { get; internal set; }

        /// <summary>For the page (a JavaScript regular expression); the server checks with <see cref="Check"/>.</summary>
        public string Pattern { get; internal set; }

        public int? MaxLength { get; internal set; }

        public object Default { get; internal set; }

        /// <summary>live (read on every use), menu (next CRM fetch: after the next match) or restart.</summary>
        public string Apply { get; internal set; }

        public bool Editable { get; internal set; }

        /// <summary>Shown before saving a change (with <see cref="ConfirmWhen"/>), or null.</summary>
        public string Confirm { get; internal set; }

        /// <summary>any, enable (false → true), decrease; or null.</summary>
        public string ConfirmWhen { get; internal set; }

        /// <summary>any or enable: a "presettings" backup of the current player's save is taken before saving; or null.</summary>
        public string BackupBefore { get; internal set; }

        /// <summary>
        /// Build 39: an experimental A/B setting (off by default; the page marks its row "Experimental"). Only for keys no master
        /// switch drives. Build 40: a platform's copy (<see cref="SettingsSchema.ForPlatform"/>) may drop the mark with its own default.
        /// </summary>
        public bool Experimental { get; internal set; }

        /// <summary>
        /// For a key whose module does not simply fall back to its default (the Cosmetic crate's, read by
        /// <c>CollectorOptions</c>): the value the module uses, read from the whole settings, and a note when it differs
        /// from what is stored (null: <see cref="SettingsSchema.Coerce"/> of the stored value).
        /// </summary>
        internal SettingReader Reader { get; set; }

        /// <summary>The server-side check of a string value (patterns without a regex engine) and its message.</summary>
        internal Func<string, bool> Check { get; set; }

        internal string CheckMessage { get; set; }

        /// <summary>A copy with another help text (a platform's wording of the same key).</summary>
        internal SettingDefinition WithHelp(string help)
        {
            var copy = (SettingDefinition)MemberwiseClone();
            copy.Help = help ?? "";
            return copy;
        }

        /// <summary>A copy with another help text and confirmation text (a platform's wording of the same key).</summary>
        internal SettingDefinition WithHelp(string help, string confirm)
        {
            SettingDefinition copy = WithHelp(help);
            copy.Confirm = confirm;
            return copy;
        }

        /// <summary>A copy with another label, help text and confirmation text (a platform's wording of the same key).</summary>
        internal SettingDefinition WithWording(string label, string help, string confirm)
        {
            SettingDefinition copy = WithHelp(help, confirm);
            copy.Label = label ?? "";
            return copy;
        }

        /// <summary>
        /// Build 40: the page's one-line summary of this key when a platform words it differently (<see cref="SettingsSchema.ForPlatform"/>);
        /// null: <c>SettingsLayout.SummaryOf</c>.
        /// </summary>
        internal string Summary { get; set; }

        /// <summary>
        /// Build 40: a copy with another default, help text, summary and experimental mark (a platform's default of the same key:
        /// <see cref="SettingsSchema.ForPlatform"/>).
        /// </summary>
        internal SettingDefinition WithPlatformDefault(object defaultValue, string help, string summary, bool experimental)
        {
            SettingDefinition copy = WithHelp(help);
            copy.Default = defaultValue;
            copy.Summary = summary;
            copy.Experimental = experimental;
            return copy;
        }
    }

    /// <summary>
    /// One group of the page as a platform shows it (<see cref="SettingsSchema.GroupsFor"/>): the editable keys, or for
    /// the "advanced" group the read-only keys with their labels and, where there is one, a description.
    /// </summary>
    public sealed class SettingGroupView
    {
        public SettingGroup Group { get; internal set; }

        /// <summary>The group's editable keys in page order (empty for "advanced").</summary>
        public List<SettingDefinition> Keys { get; internal set; }

        /// <summary>The read-only keys (key, label) of "advanced", in page order; empty for the other groups.</summary>
        public List<KeyValuePair<string, string>> Advanced { get; internal set; }

        /// <summary>Descriptions of some read-only keys (key → text); keys without one are absent.</summary>
        public Dictionary<string, string> AdvancedHelp { get; internal set; }
    }

    /// <summary>The value a module uses for a key, and a note for the page when it is not what settings.json holds.</summary>
    internal delegate object SettingReader(SettingDefinition def, Settings settings, out string invalidNote);

    public sealed class SettingGroup
    {
        public SettingGroup(string id, string label)
        {
            Id = id;
            Label = label;
        }

        public string Id { get; private set; }

        public string Label { get; private set; }
    }

    public sealed class SettingPreset
    {
        public string Id { get; internal set; }

        public string Label { get; internal set; }

        public Dictionary<string, object> Values { get; internal set; }
    }

    /// <summary>
    /// The settings catalogue the page renders and the server enforces (design §3): the allowlist of editable keys with
    /// type, page range, default, when the change applies and the confirmations; the read-only "Advanced" keys; the
    /// server-side denylist; the Economy presets. The page has no key list of its own.
    /// </summary>
    public static class SettingsSchema
    {
        public const string TypeBool = "bool";
        public const string TypeInt = "int";
        public const string TypeNumber = "number";
        public const string TypeEnum = "enum";
        public const string TypeString = "string";
        public const string TypeTokens = "tokens";

        public const string Live = "live";
        public const string Menu = "menu";
        public const string Restart = "restart";

        /// <summary>The Cosmetic crate's kill switch (O7).</summary>
        public const string CollectorEnabledKey = CollectorOptions.SettingsPath + ".enabled";

        /// <summary>Read by the embedded host's AdminHooks.AccountMenuButtons each time Settings › Account opens.</summary>
        public const string AccountMenuHideDeadButtonsKey = "admin.accountMenu.hideDeadButtons";

        public const string BotsMoveFromRestKey = "embedded.bots.moveFromRest";

        /// <summary>
        /// Build 33 (patch 'gsautosave', issue #21): true keeps the GS World's periodic profile autosave during a match (the game's
        /// behaviour); false (the default) leaves it out. Read by the embedded host at start (McvsOffline.GameDataHooks). Both platforms.
        /// </summary>
        public const string GsMatchAutoSaveKey = "embedded.profile.gsMatchAutoSave";

        /// <summary>
        /// Build 34 (patch 'fastsave', issue #21): true (the default) lets a profile save skip the normalize of the profile when the
        /// saved and the new text are the same or differ in length, and the game's request log lines skip the URL encoding of long
        /// parameters; false is the game's code for both. Read by the embedded host at start (McvsOffline.GameDataHooks). Both platforms.
        /// </summary>
        public const string FastSaveKey = "embedded.profile.fastSave";

        /// <summary>
        /// Build 35 (patch 'botspawn'): true (the default) lets the bots one room spawns share one read of the human's profile text,
        /// each bot getting its own copy of it; false is the game's read for every bot. The per-phase timing of the bot spawns does not
        /// depend on it. Read by the embedded host at start (McvsOffline.GameDataHooks). Both platforms.
        /// </summary>
        public const string FastSpawnKey = "embedded.bots.fastSpawn";

        /// <summary>
        /// Build 36 part 1 (patch 'botmercs'): true (the default) lets every bot prefer an operator no other player of the match uses
        /// (the game's own filters and class cap still apply); false is the game's own order. Read by the embedded host at start
        /// (McvsOffline.BotMercHooks). Both platforms.
        /// </summary>
        public const string DistinctOperatorsKey = "embedded.bots.distinctOperators";

        /// <summary>
        /// Build 36 part 1 (patch 'botmercs'): true (the default) counts the player's own operator as used, so bots avoid it too (a
        /// bot whose operator the player switches to changes at its next death, never while alive). Both platforms.
        /// </summary>
        public const string AvoidPlayerOperatorKey = "embedded.bots.avoidPlayerOperator";

        /// <summary>
        /// Build 36 part 1 (patch 'botmercs'): the chance per bot (0 to 1, default 0.02) that it may play the same operator as a bot of
        /// its own team; at most one such duplicate per match (with 7 bots about 1 match in 8). Both platforms.
        /// </summary>
        public const string DuplicateOperatorChanceKey = "embedded.bots.duplicateOperatorChance";

        /// <summary>
        /// Build 36 part 1 (patch 'botmercs'): true (the default) writes one "bots: data" line per start (the AI tables, the bot's
        /// cooldown and respawn delay, DefaultProfile.tx's size and components); data only. Both platforms.
        /// </summary>
        public const string BotDataDiagnosticsKey = "embedded.bots.dataDiagnostics";

        /// <summary>
        /// Build 36 part 2 (patch 'botpersona'): true (the default) gives every bot a play style and a temperament (per-bot tactical
        /// settings around the game's own, the team's average aim unchanged); false gives every bot the game's settings. Read by the
        /// embedded host at start (McvsOffline.BotPersonaHooks). Both platforms.
        /// </summary>
        public const string BotPersonalitiesKey = "embedded.bots.personalities";

        /// <summary>
        /// Build 36 part 2 (patch 'botpersona'): how much each bot's play-style settings vary around the style (0 to 0.3, default 0.15:
        /// each factor times a draw between 0.85 and 1.15). The aim spread is fixed (±10 %, team mean unchanged). Both platforms.
        /// </summary>
        public const string BotPersonalityJitterKey = "embedded.bots.personalityJitter";

        /// <summary>
        /// Build 36 part 2 (patch 'botpersona'): true lets one ally bot (in your team only) be a Bodyguard that follows you and
        /// protects you; false (the default) never. Enemy bots never get it. Both platforms.
        /// </summary>
        public const string BotBodyguardKey = "embedded.bots.bodyguard";

        /// <summary>
        /// Build 36 part 3 (patch 'botemotes'): how often bots use the game's emotes (wave, laugh, voice line, and for ally bots the
        /// team callouts): off, calm, normal (the default: at most 3 per minute for the whole match, ally callouts included, silence
        /// the usual outcome) or lively. Read by the embedded host at start (McvsOffline.BotEmoteHooks). Both platforms.
        /// </summary>
        public const string BotEmotesKey = "embedded.bots.emotes";

        /// <summary>
        /// Build 36 part 3 (patch 'botemotes'): a device test (default false): the first enemy bot of a match waves at its first spawn
        /// and laughs at its first kill of the player, outside the limits, and the log says whether each was sent. Both platforms.
        /// </summary>
        public const string BotEmoteProbeKey = "embedded.bots.emoteProbe";

        /// <summary>
        /// Build 36 part 4 (patch 'botloadout'): each bot's profile is made from the game's DefaultProfile.tx plus only what a bot uses
        /// of the player's profile (merc entries, gears, MMR, trophies, Xp, division, league), checked per room at run time (any failed
        /// check: build 35's copy). Default true. Read by the embedded host at start (McvsOffline.BotLoadoutHooks). Both platforms.
        /// </summary>
        public const string BotGeneratedProfileKey = "embedded.bots.generatedProfile";

        /// <summary>Build 36 part 4: each bot's skins and weapon camos drawn from the ones the player owns for that operator (default true).</summary>
        public const string BotLoadoutVarietyKey = "embedded.bots.loadoutVariety";

        /// <summary>Build 36 part 4: each bot may also use a different weapon the player owns for that operator (default false: it changes strength).</summary>
        public const string BotWeaponVarietyKey = "embedded.bots.weaponVariety";

        /// <summary>
        /// Build 36 part 4: a generated bot's displayed operators are unlocked without the game building every operator first (default
        /// true; a bot with an equipped weapon it does not own gets the game's unlock).
        /// </summary>
        public const string BotCheapUnlockKey = "embedded.bots.cheapUnlock";

        /// <summary>
        /// Build 39 (patch 'crmtables'): a new per-user database's <c>DatabaseLoaded</c> CRM handlers run as one batch (each
        /// changer stored, the last one applied once) instead of a reload and a full apply per handler (the player's databases at
        /// the start and each bot's in a match). Not a member of Faster match start and not changed by the diagnostics mode. Build
        /// 40 (the owner: "On for Android only"): default true on Android (<see cref="AndroidDefaults"/>), false and experimental on
        /// PC; a stored false of build 39 is turned on once on Android (the embedded host). Read by the embedded host at start
        /// (McvsOffline.GameDataHooks). Both platforms.
        /// </summary>
        public const string CrmBatchNewDatabaseKey = "embedded.crm.batchNewDatabase";

        /// <summary>
        /// Build 39 (patch 'crmtables'): <c>Table.ApplyCRMTableChanges</c> finds a cell's row through a map of the index column built
        /// once per table apply instead of the game's scan per cell (any case the map cannot answer as the scan does: the scan).
        /// Same rules and the same build-40 defaults as <see cref="CrmBatchNewDatabaseKey"/>. Both platforms.
        /// </summary>
        public const string CrmIndexedApplyKey = "embedded.crm.indexedApply";

        /// <summary>
        /// Read by the embedded host (AdminHost.SettingsMenuTrim) each time the game's Settings menu opens: SOCIAL MEDIA, FORUM,
        /// CUSTOMER CARE (and MORE GAMES) hidden and the tiles left centred (docs/design/settings-menu.md §3.2). Both platforms.
        /// </summary>
        public const string SettingsMenuTrimKey = "admin.settingsMenu.trim";

        /// <summary>
        /// Read by the embedded host (AdminHost.SettingsMenuSameFrame) each time the game's Settings menu opens: our Flash work from
        /// inside the game's natives, Android's dress of the menu before the game sets it up (build 22) and, with the trim on, the
        /// layout in the frame that opens it (build 21's same-frame step); off, the layout comes one frame later (build 20). The host
        /// sets it false by itself when the previous start ended during that work (docs/design/settings-menu.md §3.2, §5 risk 2).
        /// Both platforms.
        /// </summary>
        public const string SettingsMenuSameFrameKey = "admin.settingsMenu.sameFrame";

        /// <summary>
        /// Read by the embedded host (AdminHost.SettingsMenuAboutCentre) each time the game's Settings menu opens, with the trim on:
        /// Android's ABOUT drawn on MORE GAMES' button at setup()'s own centred x (MenuSettings.as:212), the real ABOUT off the panel and
        /// MORE GAMES' tap opening ABOUT (docs/design/settings-menu.md §3.2, "Build 23"); off, ABOUT stays at setup()'s 208 (build 22).
        /// Android only.
        /// </summary>
        public const string SettingsMenuAboutCentreKey = "admin.settingsMenu.aboutCentre";

        /// <summary>
        /// Read by the embedded host (AdminHost.SettingsMenuPerformance) on every call of its Settings menu natives: the Android
        /// PERFORMANCE tile and page, and GRAPHICS SETTINGS and FRAME RATE LIMIT out of Gameplay Settings (§3.3, §3.5); read once
        /// at start for the 90 and 120 FPS limits (§3.4). Android only.
        /// </summary>
        public const string SettingsMenuPerformanceKey = "admin.settingsMenu.performance";

        /// <summary>ANTIALIASING of the Android PERFORMANCE page: GameOptions <c>renderTargetMSAA</c> at the next start (§3.4).</summary>
        public const string GraphicsMsaaKey = "graphics.msaa";

        /// <summary>SCREEN SCALE of the Android PERFORMANCE page: <c>PostProcessManager.RenderTargetSizeScale</c>, live and at start (§3.4).</summary>
        public const string GraphicsRenderScaleKey = "graphics.renderScale";

        /// <summary>LOW RESOLUTION MAPS of the Android PERFORMANCE page: the levels' low-end layers from the next level load (§3.4).</summary>
        public const string GraphicsLowResMapsKey = "graphics.lowResMaps";

        /// <summary>
        /// Written by the embedded host only (read-only on the page): the FRAME RATE LIMIT value list the stored <c>MaxFramerate</c>
        /// index belongs to; 0 or absent is the game's own list (§3.4, skeptic E7).
        /// </summary>
        public const string GraphicsFpsListVersionKey = "graphics.fpsListVersion";

        /// <summary>
        /// PC only (patch 'fpslimit', build 27): the frame rate limit the Steam game gives its pacer instead of its FPS LIMIT row.
        /// Applied at once by the embedded host (Settings.Changed, GraphicsHooks.FrameRateSettingChanged) and whenever the game sets
        /// its limit; docs/design/pc-port.md §8.11.
        /// </summary>
        public const string GraphicsPcFpsLimitKey = "graphics.pcFpsLimit";

        /// <summary>
        /// Build 37: how the settings page looks (the owner's "Liquid glass" design, docs/design/settings-page.md §2.1): glass (the
        /// default: translucent header, tab bar and dialogs where the browser can blur), frosted (the same without the blur) or
        /// solid. Read by the page only; applies at once. Both platforms.
        /// </summary>
        public const string AppearanceKey = "admin.appearance";

        /// <summary>
        /// Build 37: how much the settings page moves: auto (the default: full motion unless the system asks for reduced motion),
        /// full or reduced. Read by the page only; applies at once. Both platforms.
        /// </summary>
        public const string MotionKey = "admin.motion";

        /// <summary>liveops.arenaRotation: rotate, off and every mode of the shipped liveops.json <c>arena.modes</c> (a test
        /// keeps the list equal to the catalogue).</summary>
        internal static readonly string[] ArenaRotationChoices =
        {
            "rotate", "off", "havoc", "override", "ambush", "grandBounty", "bountiful", "blitzTDM", "blitzZoneControl", "blitzWarzone",
            "blitzBounty", "scorechargeTDM", "scorechargeZoneControl", "scorechargeWarzone", "scorechargeBounty", "competitiveTDM",
            "competitiveZoneControl", "competitiveWarzone", "competitiveBounty", "competitiveRegular", "tdm", "zoneControl", "warzone",
            "bounty", "tripleElixir",
        };

        private static readonly SettingGroup[] GroupList =
        {
            new SettingGroup("gameplay", "Gameplay"),
            new SettingGroup("graphics", "Graphics"),
            new SettingGroup("economy", "Economy"),
            new SettingGroup("unlocks", "Unlocks & codes"),
            new SettingGroup("liveops", "Live ops"),
            new SettingGroup("diagnostics", "Diagnostics"),
            // Build 37: the page's own look (admin.appearance, admin.motion); an older page shows it as one more group.
            new SettingGroup("page", "This page"),
            new SettingGroup("advanced", "Advanced"),
        };

        private static readonly List<SettingDefinition> KeyList = BuildKeys();

        /// <summary>
        /// Shown read-only (design §3.2), in this order, as key, label, key, label... (a flat list: the game's trimmed
        /// mscorlib cannot resolve the accessors of a two-dimensional array).
        /// </summary>
        private static readonly string[] AdvancedList =
        {
            "port", "Port", "bind", "Listen address", "publicUrl", "Public URL", "lanMode", "LAN mode",
            "superCredential", "Game server credential", "superPassword", "Super password", "dataCenter", "Data center",
            "logging.consoleLevel", "Console log detail", "logging.bodyLimit", "Logged body limit",
            "logging.fileMaxBytes", "server.log size", "logging.fileCount", "server.log files",
            "embedded.manageArgs", "Manage args.txt", "embedded.lanAdvertiseHost", "LAN address to advertise",
            "embedded.portFallback", "Use another port when the port is busy",
            "embedded.nativeOnlineSdk", "Native online SDK",
            "embedded.physics.serverMultithreaded", "Server physics threads",
            "embedded.physics.clientMultithreaded", "Client physics threads",
            "embedded.physics.stepGate", "Physics step gate", "embedded.physics.stepGateMode", "Physics step gate mode",
            "embedded.physics.stepGateTimeoutMs", "Physics step gate timeout (ms)",
            "install.manageInstaller", "Manage the installer", "install.suppressUpdateCheck", "Skip the update check",
            "install.rebuildIndex", "Rebuild the data index", "install.verifyRestoredData", "Verify restored data",
            "install.monitorInstaller", "Log the installer",
            "crm.usePreconfiguration", "Use the game's CRM preconfiguration", "crm.offlineStore", "Offline store",
            "crm.iap", "In-app purchases", "crm.omitOwnedSignatures", "Hide owned signatures in the shop",
            "crm.overlay", "CRM overlay", "crm.pointcutActions", "Extra pointcut actions", "assets.coupons", "Extra codes",
            "matchmaker.tsRoomCapacity", "Menu room capacity", "matchmaker.gsRoomCapacity", "Match room capacity",
            "storage.cache", "Profile cache", "storage.absentField", "Absent profile fields",
            "auth.requireSuperPassword", "Require the super password", "admin.enabled", "This page",
            "admin.openVia", "How the page opens", "admin.restartVia", "How the game restarts",
            "security.hostCheck", "Host check",
            "notifications.request", "Ask for the notification permission (Android 13+)",
            "notifications.requestedAt", "Notification permission asked",
            GraphicsFpsListVersionKey, "Frame rate limit list",
        };

        /// <summary>Never editable, whatever the schema says (design §3.2); prefixes end with '.'.</summary>
        private static readonly string[] Denylist =
        {
            "port", "bind", "publicUrl", "lanMode", "superCredential", "superPassword", "dataCenter", "pandora.",
            "embedded.manageArgs", "embedded.lanAdvertiseHost", "embedded.portFallback", "crm.overlay", "crm.pointcutActions", "crm.developerIpRange",
            "assets.coupons", "admin.enabled", "admin.openVia", "admin.restartVia", "security.", "install.",
        };

        /// <summary>Build 33: how many hitches of a start get a thread dump (default 0; Android only).</summary>
        public const string HitchDumpsKey = "diagnostics.hitchDumps";

        /// <summary>Hitch dumps per start while the diagnostics mode runs (<see cref="Settings.DiagnosticsModeKey"/>).</summary>
        public const int DiagnosticsModeHitchDumps = 3;

        /// <summary><c>AdminHostInfo.Platform</c> of the PC (Steam) host.</summary>
        public const string PlatformWindows = "windows";

        /// <summary><c>AdminHostInfo.Platform</c> of the Android host (build 40: the platform of <see cref="AndroidDefaults"/>).</summary>
        public const string PlatformAndroid = "android";

        /// <summary>
        /// Keys the PC host neither writes nor uses (docs/design/pc-port.md §3.6): the Android installer and HD textures,
        /// notifications, the public log copy and the Mono thread dump; admin.accountMenu.hideDeadButtons, which
        /// changes nothing on PC (the Steam build's Account list is Redeem code and GameCenter: no Facebook, Google or
        /// Restore entry to hide, and a GameCenter entry is never centred); and the Android PERFORMANCE page with its values
        /// (Steam keeps its own PERFORMANCE page: docs/design/settings-menu.md §1.1). Prefixes end with '.'.
        /// </summary>
        private static readonly string[] WindowsHidden =
        {
            "hd.", "install.", "notifications.", "diagnostics.publicLogCopy", "diagnostics.threadDump", HitchDumpsKey,
            AccountMenuHideDeadButtonsKey, SettingsMenuAboutCentreKey, SettingsMenuPerformanceKey, GraphicsMsaaKey, GraphicsRenderScaleKey,
            GraphicsLowResMapsKey, GraphicsFpsListVersionKey,
        };

        /// <summary>
        /// Editable keys only the PC host uses: <see cref="GroupsFor"/> leaves them out on every other platform. They stay in
        /// <see cref="Keys"/> (so <see cref="Find"/> validates a save) and inert elsewhere: nothing but the PC host reads them.
        /// </summary>
        private static readonly string[] WindowsOnly =
        {
            GraphicsPcFpsLimitKey,
        };

        /// <summary>True for the editable keys only the PC page shows (<see cref="WindowsOnly"/>).</summary>
        public static bool IsWindowsOnly(string key)
        {
            return Array.IndexOf(WindowsOnly, key) >= 0;
        }

        /// <summary>Read-only keys only the PC host has, as key, label, description, inserted after <see cref="WindowsAdvancedAfter"/>.</summary>
        private static readonly string[] WindowsAdvanced =
        {
            "embedded.physics.keepPhysicsLayer", "Keep the levels' Physics layer",
            "On: the 'graphics' patch removes Physics from every excludedLoadingLayers list of GameOptions_windows.json, so "
            + "the match servers inside the game always load the levels' collision layer (the PC's low-memory fallback would "
            + "drop it). Read at the next start.",
        };

        private const string WindowsAdvancedAfter = "embedded.physics.stepGateTimeoutMs";

        // GameOptions_windows.json, profiles.GPU.selection: HighGPU for the listed cards or GPUMEM>=700, CORES>=4 and feature level
        // above 9.3; MidGPU for the listed cards or GPUMEM>=550, MEM_T>=4000, CORES>=4 and above 9.3; LowGPU930 at 9.3; else LowGPU.
        // The native GameOptions init then applies MyLocalStorage › Performance (the in-game Graphics quality) on top.
        private const string WindowsGraphicsProfileHelp =
            "Which of Gameloft's own GPU profiles the game uses. Auto: the game's choice for this PC; on graphics cards not in "
            + "Gameloft's list it picks HighGPU only with at least 700 MB of GPU memory and 4 cores, MidGPU with at least 550 MB "
            + "of GPU memory, 4 GB of RAM and 4 cores, otherwise LowGPU (most integrated graphics). The in-game Graphics quality "
            + "(Settings › Graphics) overrides it. Mid: MidGPU. High: HighGPU (normal maps, full lightmaps, shadows, bloom); it "
            + "costs memory, and the game is a 32-bit process with 2 GB at most. Ultra: HighGPU on PC, which has no High_Ultra. "
            + "Needs a build with the 'graphics' patch.";

        // No GPU block of GameOptions_windows.json sets excludedLoadingLayers (only MEM LowEnd does, and the MEM rule keeps Physics):
        // the one world option a High profile moves on PC is reducedAiUpdateFrequency.
        private const string WindowsFullProfileLabel = "High profiles change the bots' AI rate too";

        private const string WindowsFullProfileHelp =
            "Off: High and Ultra keep the bots' AI update rate at the Mid value, because the match servers in the game share it. "
            + "On: Gameloft's profile as it is, so bots think twice as often. On PC this is the only difference: the levels' "
            + "Physics layer follows 'Keep the levels' Physics layer' (Advanced), not this switch.";

        private const string WindowsFullProfileConfirm =
            "This also changes the match servers inside the game: they run bot AI twice as often. If matches stall or stutter, "
            + "turn it off again.";

        private const string WindowsKeepStartsHelp =
            "At every start the game deletes the logs of older starts: in McvsOffline\\logs and %TEMP%\\McvsOffline\\logs (server, "
            + "bootstrap and game logs with their numbered files, crash and exception files). 1 keeps the previous start next to the "
            + "current one; 0 keeps only the current start. The numbered log files also stay within their own file count. Saves, "
            + "settings and the zips you saved are never deleted.";

        private const string WindowsGameLogLevelsHelp =
            "The PC game logs every level itself; logs\\game.log keeps Fatal plus the levels chosen here.";

        // Build 40: the two CRM settings of patch 'crmtables' (build 39), on by default on Android only (the owner: "On for Android
        // only", after a tester's build-39 A/B on a phone); off and experimental on PC, which never ran them.
        private const string CrmBatchLabel = "Apply new tables' CRM cells once";

        private const string CrmIndexedLabel = "Find server cell rows through an index";

        private const string CrmBatchWhat =
            "When the game makes a new copy of its design tables (yours at the start, and each bot's when a match adds bots), every "
            + "part of the game running in this app (the menus, the match server inside it) then gives that copy its own server "
            + "cells one after the other: the tables are rebuilt and the cells applied up to three times, during the start pause. "
            + "On: each part's cells are noted and only the last ones are applied, once, after the last part, which gives the same "
            + "tables. It is used only when every part that listens is one this app knows (the log says when it is not).";

        private const string CrmIndexedWhat =
            "When the game applies the server's cells to its design tables (at the start, for each bot and at each match start), "
            + "it looks for each cell's row by reading the table from the top. On: each table gets a lookup index once per apply, "
            + "which finds the same rows; any case the index cannot answer exactly as the game would (a value that cannot be "
            + "compared, a column the cells change) uses the game's own search.";

        private const string CrmEvidence =
            "In a tester's comparison on a phone (build 39, both settings together) a match's bot spawn took about 510 ms instead "
            + "of 890 ms, and none of its 3 spawns hitched (3 of 3 did with both off); one phone, three matches each.";

        private const string CrmBatchHelpOff =
            "Experimental, off by default: it is untested on PC (on Android it is on by default since build 40). " + CrmBatchWhat
            + " Off: the game's own order. Faster match start does not turn it on. Needs build 39 or later.";

        private const string CrmIndexedHelpOff =
            "Experimental, off by default: it is untested on PC (on Android it is on by default since build 40). " + CrmIndexedWhat
            + " Off: the game's own search. The log times every apply either way. Faster match start does not turn it on. Needs "
            + "build 39 or later.";

        private const string CrmBatchHelpAndroid =
            "On by default (since build 40). " + CrmBatchWhat + " " + CrmEvidence + " To turn it off, switch it off and restart: "
            + "the game's own order. Faster match start does not change it.";

        private const string CrmIndexedHelpAndroid =
            "On by default (since build 40). " + CrmIndexedWhat + " " + CrmEvidence + " To turn it off, switch it off and restart: "
            + "the game's own search. The log times every apply either way. Faster match start does not change it.";

        /// <summary>
        /// Build 40: the keys whose default differs on <see cref="PlatformAndroid"/>, as key, default, help, summary (no Experimental
        /// mark there). Every other platform (the PC, the test hosts, the standalone server) uses the definition in <see cref="Keys"/>.
        /// </summary>
        private static readonly object[] AndroidDefaults =
        {
            CrmBatchNewDatabaseKey, true, CrmBatchHelpAndroid, "On by default: a new table copy gets its server cells once, not up to three times.",
            CrmIndexedApplyKey, true, CrmIndexedHelpAndroid, "On by default: server cells find their table rows through an index.",
        };

        /// <summary>
        /// Build 40: <paramref name="def"/> as <paramref name="platform"/> (<c>AdminHostInfo.Platform</c>, the embedded host's platform
        /// name) has it: on <see cref="PlatformAndroid"/> a key of <see cref="AndroidDefaults"/> gets its Android default, help and
        /// summary and loses the Experimental mark; anything else is <paramref name="def"/> itself (null stays null).
        /// </summary>
        public static SettingDefinition ForPlatform(SettingDefinition def, string platform)
        {
            if (def == null || !string.Equals(platform, PlatformAndroid, StringComparison.Ordinal)) return def;
            for (int i = 0; i + 3 < AndroidDefaults.Length; i += 4)
            {
                if (string.Equals((string)AndroidDefaults[i], def.Key, StringComparison.Ordinal))
                    return def.WithPlatformDefault(AndroidDefaults[i + 1], (string)AndroidDefaults[i + 2], (string)AndroidDefaults[i + 3], false);
            }
            return def;
        }

        /// <summary>Build 40: <see cref="Find"/> as <paramref name="platform"/> has the key (<see cref="ForPlatform"/>).</summary>
        public static SettingDefinition FindFor(string key, string platform)
        {
            return ForPlatform(Find(key), platform);
        }

        /// <summary>
        /// Build 40: the default of an editable key on <paramref name="platform"/> (what the embedded host writes into a settings.json
        /// that lacks it and reads when it is missing): <see cref="ForPlatform"/>'s. Throws for a key that is not in <see cref="Keys"/>.
        /// </summary>
        public static object DefaultFor(string key, string platform)
        {
            SettingDefinition def = FindFor(key, platform);
            if (def == null) throw new ArgumentException("not an editable settings key: " + key, "key");
            return JsonValue.DeepClone(def.Default);
        }

        public static List<SettingGroup> Groups
        {
            get { return new List<SettingGroup>(GroupList); }
        }

        /// <summary>
        /// The page's groups as <paramref name="platform"/> (<c>AdminHostInfo.Platform</c>) shows them (§4.6 of
        /// docs/design/pc-port.md). On <see cref="PlatformWindows"/>: no <c>hd.*</c>, <c>install.*</c>,
        /// <c>notifications.*</c>, <c>diagnostics.publicLogCopy</c>, <c>diagnostics.threadDump</c> or
        /// <c>admin.accountMenu.hideDeadButtons</c> entry (labels and settings), the PC wording of <c>graphics.profile</c>, <c>graphics.fullProfile</c>,
        /// <c>logging.keepStarts</c> and <c>gameLog.levels</c>, and <c>embedded.physics.keepPhysicsLayer</c> among the
        /// read-only keys. Any other platform (android, directory, none) gets exactly <see cref="Groups"/>,
        /// <see cref="Keys"/> and <see cref="AdvancedKeys"/>, except that Android's keys come through <see cref="ForPlatform"/>
        /// (build 40: its own defaults of the two CRM settings).
        /// </summary>
        public static List<SettingGroupView> GroupsFor(string platform)
        {
            bool windows = string.Equals(platform, PlatformWindows, StringComparison.Ordinal);
            var views = new List<SettingGroupView>();
            foreach (SettingGroup group in GroupList)
            {
                var view = new SettingGroupView
                {
                    Group = group,
                    Keys = new List<SettingDefinition>(),
                    Advanced = new List<KeyValuePair<string, string>>(),
                    AdvancedHelp = new Dictionary<string, string>(StringComparer.Ordinal),
                };
                if (group.Id == "advanced")
                {
                    foreach (KeyValuePair<string, string> kv in AdvancedKeys)
                    {
                        if (windows && HiddenOnWindows(kv.Key)) continue;
                        view.Advanced.Add(kv);
                        if (!windows || kv.Key != WindowsAdvancedAfter) continue;
                        for (int i = 0; i + 2 < WindowsAdvanced.Length; i += 3)
                        {
                            view.Advanced.Add(new KeyValuePair<string, string>(WindowsAdvanced[i], WindowsAdvanced[i + 1]));
                            view.AdvancedHelp[WindowsAdvanced[i]] = WindowsAdvanced[i + 2];
                        }
                    }
                }
                else
                {
                    foreach (SettingDefinition def in KeyList)
                    {
                        if (def.Group != group.Id) continue;
                        if (!windows)
                        {
                            // Build 40: Android's own defaults (ForPlatform); the test hosts and the standalone server keep def.
                            if (!IsWindowsOnly(def.Key)) view.Keys.Add(ForPlatform(def, platform));
                            continue;
                        }
                        if (HiddenOnWindows(def.Key)) continue;
                        if (def.Key == "graphics.profile") view.Keys.Add(def.WithHelp(WindowsGraphicsProfileHelp));
                        else if (def.Key == "graphics.fullProfile") view.Keys.Add(def.WithWording(WindowsFullProfileLabel, WindowsFullProfileHelp, WindowsFullProfileConfirm));
                        else if (def.Key == "logging.keepStarts") view.Keys.Add(def.WithHelp(WindowsKeepStartsHelp));
                        else if (def.Key == "gameLog.levels") view.Keys.Add(def.WithHelp(WindowsGameLogLevelsHelp));
                        else view.Keys.Add(def);
                    }
                }
                views.Add(view);
            }
            return views;
        }

        /// <summary>
        /// Whether <paramref name="platform"/>'s page shows <paramref name="key"/> (an editable or a read-only key): the PC leaves
        /// out <see cref="WindowsHidden"/>, every other platform the PC-only keys (<see cref="WindowsOnly"/> and the PC's
        /// read-only <c>embedded.physics.keepPhysicsLayer</c>).
        /// </summary>
        public static bool IsShownOn(string key, string platform)
        {
            if (string.Equals(platform, PlatformWindows, StringComparison.Ordinal)) return !HiddenOnWindows(key);
            if (IsWindowsOnly(key)) return false;
            for (int i = 0; i + 2 < WindowsAdvanced.Length; i += 3)
            {
                if (WindowsAdvanced[i] == key) return false;
            }
            return true;
        }

        private static bool HiddenOnWindows(string key)
        {
            foreach (string hidden in WindowsHidden)
            {
                if (hidden.EndsWith(".", StringComparison.Ordinal) ? key.StartsWith(hidden, StringComparison.Ordinal) : key == hidden)
                    return true;
            }
            return false;
        }

        /// <summary>Every editable key of §3.1, in page order.</summary>
        public static List<SettingDefinition> Keys
        {
            get { return new List<SettingDefinition>(KeyList); }
        }

        /// <summary>The Advanced keys (key, label), in page order.</summary>
        public static List<KeyValuePair<string, string>> AdvancedKeys
        {
            get
            {
                var list = new List<KeyValuePair<string, string>>();
                for (int i = 0; i + 1 < AdvancedList.Length; i += 2)
                    list.Add(new KeyValuePair<string, string>(AdvancedList[i], AdvancedList[i + 1]));
                return list;
            }
        }

        public static List<SettingPreset> Presets
        {
            get
            {
                return new List<SettingPreset>
                {
                    Preset("standard", "Standard", 1.0, 1.0, 1.0, 1.0, 1.0),
                    Preset("relaxed", "Relaxed", 2.0, 1.0, 1.0, 0.5, 1.0),
                    Preset("fast", "Fast", 5.0, 1.0, 1.0, 1.0, 1.0),
                };
            }
        }

        /// <summary>
        /// Build 39 (the device report's item 6: a physics A/B left in settings.json confounded the tester's two runs): the
        /// read-only physics keys of Advanced that the page may reset, and only to these defaults (the host's, EmbeddedHost and
        /// GameHooks): <c>POST settings</c> and <c>settings/reset</c> accept each of them only with its default value; any other
        /// value stays "not editable". Restart keys.
        /// </summary>
        private static readonly SettingDefinition[] PhysicsResetList =
        {
            ResetOnly("embedded.physics.serverMultithreaded", "Server physics threads", TypeBool, false),
            ResetOnly("embedded.physics.clientMultithreaded", "Client physics threads", TypeBool, true),
            ResetOnly("embedded.physics.stepGate", "Physics step gate", TypeBool, true),
            ResetOnly("embedded.physics.stepGateMode", "Physics step gate mode", TypeString, "always"),
            ResetOnly("embedded.physics.stepGateTimeoutMs", "Physics step gate timeout (ms)", TypeInt, 2000L),
        };

        private static SettingDefinition ResetOnly(string key, string label, string type, object defaultValue)
        {
            var def = new SettingDefinition
            {
                Group = "advanced", Key = key, Label = label, Type = type, Default = defaultValue, Apply = Restart, Help = "",
                Editable = false,
            };
            if (type == TypeInt)
            {
                def.Min = 1;
                def.Max = 60000;
            }
            return def;
        }

        /// <summary>Build 39: the physics keys the page may only reset (<see cref="PhysicsResetList"/>), in page order.</summary>
        public static List<SettingDefinition> PhysicsResetKeys
        {
            get { return new List<SettingDefinition>(PhysicsResetList); }
        }

        /// <summary>
        /// Build 39: the reset-only definition of <paramref name="key"/> (<see cref="PhysicsResetList"/>) when
        /// <paramref name="value"/> is its default, else null. The definition is not editable: only its default can be written.
        /// </summary>
        public static SettingDefinition FindResetOnly(string key, object value)
        {
            if (string.IsNullOrEmpty(key) || IsDenied(key)) return null;
            foreach (SettingDefinition def in PhysicsResetList)
            {
                if (!string.Equals(def.Key, key, StringComparison.Ordinal)) continue;
                object normalized;
                string problem;
                return Validate(def, value, out normalized, out problem) && JsonValue.DeepEquals(normalized, def.Default) ? def : null;
            }
            return null;
        }

        /// <summary>
        /// Build 39: the reset-only physics keys whose stored value is not the default (a missing key is the default), as
        /// (definition, stored value) pairs; empty when all are the defaults.
        /// </summary>
        public static List<KeyValuePair<SettingDefinition, object>> PhysicsNotDefault(Settings settings)
        {
            var list = new List<KeyValuePair<SettingDefinition, object>>();
            if (settings == null) return list;
            foreach (SettingDefinition def in PhysicsResetList)
            {
                object stored = settings.Get(def.Key);
                if (stored == null) continue;
                object normalized;
                string problem;
                if (Validate(def, stored, out normalized, out problem))
                {
                    // The host reads the mode trimmed and in any case (GameHooks.ParseStepGateMode).
                    if (normalized is string) normalized = ((string)normalized).Trim().ToLowerInvariant();
                    if (JsonValue.DeepEquals(normalized, def.Default)) continue;
                }
                list.Add(new KeyValuePair<SettingDefinition, object>(def, stored));
            }
            return list;
        }

        /// <summary>The editable definition of <paramref name="key"/>, or null (not in the allowlist, or denied).</summary>
        public static SettingDefinition Find(string key)
        {
            if (string.IsNullOrEmpty(key) || IsDenied(key)) return null;
            foreach (SettingDefinition def in KeyList)
            {
                if (string.Equals(def.Key, key, StringComparison.Ordinal)) return def.Editable ? def : null;
            }
            return null;
        }

        /// <summary>True for the keys of the server-side denylist (and everything under its prefixes).</summary>
        public static bool IsDenied(string key)
        {
            if (key == null) return true;
            foreach (string denied in Denylist)
            {
                if (denied.EndsWith(".", StringComparison.Ordinal))
                {
                    if (key.StartsWith(denied, StringComparison.Ordinal) || key == denied.Substring(0, denied.Length - 1)) return true;
                }
                else if (key == denied)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Validates a value sent by the page against the key's type and page range. On success
        /// <paramref name="normalized"/> is the value to store (int → long, number → double, enum → its option's spelling,
        /// tokens → one space-separated string); otherwise <paramref name="problem"/> is a sentence for the player.
        /// </summary>
        public static bool Validate(SettingDefinition def, object value, out object normalized, out string problem)
        {
            normalized = null;
            problem = null;
            switch (def.Type)
            {
                case TypeBool:
                    if (value is bool)
                    {
                        normalized = value;
                        return true;
                    }
                    problem = "Must be on or off.";
                    return false;

                case TypeInt:
                {
                    long? l = value is long ? (long)value : value is double && Num.IsIntegralLong((double)value) ? (long)(double)value : (long?)null;
                    if (l == null)
                    {
                        problem = "Must be a whole number.";
                        return false;
                    }
                    if ((def.Min.HasValue && l.Value < def.Min.Value) || (def.Max.HasValue && l.Value > def.Max.Value))
                    {
                        problem = "Must be between " + Format(def.Min) + " and " + Format(def.Max) + ".";
                        return false;
                    }
                    normalized = l.Value;
                    return true;
                }

                case TypeNumber:
                {
                    double? d = value is double ? (double)value : value is long ? (double)(long)value : (double?)null;
                    if (d == null || double.IsNaN(d.Value) || double.IsInfinity(d.Value))
                    {
                        problem = "Must be a number.";
                        return false;
                    }
                    if ((def.Min.HasValue && d.Value < def.Min.Value - 1e-9) || (def.Max.HasValue && d.Value > def.Max.Value + 1e-9))
                    {
                        problem = "Must be between " + Format(def.Min) + " and " + Format(def.Max) + ".";
                        return false;
                    }
                    normalized = d.Value;
                    return true;
                }

                case TypeEnum:
                {
                    string s = value as string;
                    string option = s == null ? null : OptionOf(def, s);
                    if (option == null)
                    {
                        problem = "Must be one of: " + string.Join(", ", def.Options.ToArray()) + ".";
                        return false;
                    }
                    normalized = option;
                    return true;
                }

                case TypeString:
                {
                    string s = value as string;
                    if (s == null)
                    {
                        problem = "Must be text.";
                        return false;
                    }
                    if ((def.MaxLength.HasValue && s.Length > def.MaxLength.Value) || (def.Check != null && !def.Check(s)))
                    {
                        problem = def.CheckMessage ?? "Not a valid value.";
                        return false;
                    }
                    normalized = s;
                    return true;
                }

                case TypeTokens:
                {
                    string s = value as string;
                    var tokens = new List<string>();
                    if (s == null)
                    {
                        problem = "Must be text.";
                        return false;
                    }
                    foreach (string piece in s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string option = OptionOf(def, piece);
                        if (option == null || tokens.Contains(option))
                        {
                            problem = "Choose among: " + string.Join(", ", def.Options.ToArray()) + " (each once).";
                            return false;
                        }
                        tokens.Add(option);
                    }
                    normalized = string.Join(" ", tokens.ToArray());
                    return true;
                }

                default:
                    problem = "This setting cannot be changed here.";
                    return false;
            }
        }

        /// <summary>The page's note for a stored value of the wrong type (<see cref="Coerce"/>).</summary>
        public const string InvalidNote = "The value in settings.json is not valid; the default is used.";

        /// <summary>
        /// The value a key has now, as the server uses it (the page's <c>value</c>): <see cref="Coerce"/> of the stored
        /// (effective) value, or the key's <see cref="SettingDefinition.Reader"/>. <paramref name="invalidNote"/> is null
        /// when settings.json holds exactly that value (or nothing), else what the page says about it (<c>invalidStored</c>).
        /// </summary>
        public static object Read(SettingDefinition def, Settings settings, out string invalidNote)
        {
            if (def.Reader != null) return def.Reader(def, settings, out invalidNote);
            bool invalid;
            object value = Coerce(def, settings.Get(def.Key), out invalid);
            invalidNote = invalid ? InvalidNote : null;
            return value;
        }

        /// <summary>
        /// The stored (effective) value for display, coerced to the key's type: null gives the default; a value of the
        /// wrong type gives the default with <paramref name="invalid"/> set.
        /// </summary>
        public static object Coerce(SettingDefinition def, object stored, out bool invalid)
        {
            invalid = false;
            if (stored == null) return JsonValue.DeepClone(def.Default);
            switch (def.Type)
            {
                case TypeBool:
                    if (stored is bool) return stored;
                    break;
                case TypeInt:
                    if (stored is long) return stored;
                    if (stored is double && Num.IsIntegralLong((double)stored)) return (long)(double)stored;
                    break;
                case TypeNumber:
                    if (stored is double) return stored;
                    if (stored is long) return (double)(long)stored;
                    break;
                case TypeEnum:
                {
                    string option = stored is string ? OptionOf(def, (string)stored) : null;
                    if (option != null) return option;
                    break;
                }
                case TypeString:
                case TypeTokens:
                    if (stored is string) return stored;
                    break;
            }
            invalid = true;
            return JsonValue.DeepClone(def.Default);
        }

        /// <summary>
        /// The Cosmetic crate's keys as <see cref="CollectorOptions.FromSettings"/> reads them (the only parser of
        /// <c>economy.collector.*</c>): the shorthand <c>"collector": false</c>, the spellings "off"/"yes"/1, an
        /// unreadable kill switch or an unreadable settings.json (off, O7), item counts as strings or out of range (the
        /// collector's value). Flagged whenever that is not what settings.json holds as the key's type.
        /// </summary>
        private static object ReadCollectorKey(SettingDefinition def, Settings settings, out string invalidNote)
        {
            invalidNote = null;
            bool isSwitch = def.Key == CollectorEnabledKey;
            CollectorOptions used = CollectorOptions.FromSettings(settings, null);
            object value = isSwitch ? (object)used.Enabled : (long)used.ItemsPerCrate;
            if (settings.IsFallback)
            {
                if (isSwitch) invalidNote = "settings.json cannot be read, so the Cosmetic crate is off until it is repaired.";
                return value;
            }
            object collector = settings.Get(CollectorOptions.SettingsPath);
            var block = collector as Dictionary<string, object>;
            object stored = null;
            if (block != null) block.TryGetValue(def.Key.Substring(CollectorOptions.SettingsPath.Length + 1), out stored);
            else if (isSwitch) stored = collector; // "collector": false, the shorthand of the kill switch
            if (stored == null) return value;
            bool invalid;
            object coerced = Coerce(def, stored, out invalid);
            if (!invalid && JsonValue.DeepEquals(coerced, value)) return value;
            string held = "settings.json holds " + MiniJson.Serialize(stored) + (block == null ? " as economy.collector" : "");
            if (isSwitch && !CollectorOptions.Switch(stored).HasValue)
                invalidNote = held + ", which the server cannot read as on or off: the Cosmetic crate is off.";
            else if (isSwitch)
                invalidNote = held + ", which the server reads as " + (used.Enabled ? "on" : "off") + ".";
            else
                invalidNote = held + "; the server uses " + used.ItemsPerCrate.ToString(CultureInfo.InvariantCulture) + ".";
            return value;
        }

        /// <summary>The schema fields of a key as the page reads them (design §4.4), without value.</summary>
        public static Dictionary<string, object> Describe(SettingDefinition def)
        {
            var o = new Dictionary<string, object>(StringComparer.Ordinal);
            o["key"] = def.Key;
            o["label"] = def.Label;
            o["help"] = def.Help;
            // Build 37: one plain line for the row (SettingsLayout); the help stays the full text behind "More".
            o["summary"] = def.Summary ?? SettingsLayout.SummaryOf(def.Key);
            o["type"] = def.Type;
            if (def.Type == TypeInt || def.Type == TypeNumber)
            {
                o["min"] = NumberValue(def.Type, def.Min);
                o["max"] = NumberValue(def.Type, def.Max);
                o["step"] = NumberValue(def.Type, def.Step ?? 1);
            }
            if (def.Options != null) o["options"] = new List<object>(def.Options.ToArray());
            if (def.Pattern != null) o["pattern"] = def.Pattern;
            if (def.MaxLength.HasValue) o["maxLength"] = (long)def.MaxLength.Value;
            o["default"] = JsonValue.DeepClone(def.Default);
            o["apply"] = def.Apply;
            o["editable"] = def.Editable;
            o["confirm"] = def.Confirm;
            o["confirmWhen"] = def.ConfirmWhen;
            o["backupBefore"] = def.BackupBefore;
            if (def.Experimental) o["experimental"] = true;
            return o;
        }

        private static object NumberValue(string type, double? value)
        {
            if (value == null) return null;
            if (type == TypeInt) return (long)value.Value;
            return value.Value;
        }

        private static string OptionOf(SettingDefinition def, string value)
        {
            if (def.Options == null) return null;
            foreach (string option in def.Options)
            {
                if (string.Equals(option, value, StringComparison.OrdinalIgnoreCase)) return option;
            }
            return null;
        }

        private static string Format(double? value)
        {
            return value.HasValue ? value.Value.ToString("0.###", CultureInfo.InvariantCulture) : "?";
        }

        private static SettingPreset Preset(string id, string label, double versusCoins, double credits, double xp, double prices, double dailyCap)
        {
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            values["economy.versusCoinsMultiplier"] = versusCoins;
            values["economy.creditsMultiplier"] = credits;
            values["economy.xpMultiplier"] = xp;
            values["economy.priceMultiplier"] = prices;
            values["crm.dailyCapMultiplier"] = dailyCap;
            return new SettingPreset { Id = id, Label = label, Values = values };
        }

        // ------------------------------------------------------------------ the catalogue (design §3.1)

        private static List<SettingDefinition> BuildKeys()
        {
            const string backupConfirm = "Changing this starts a new season now; the running season's ranks and progress reset. "
                                         + "A backup of your save is made now (season ranks are not part of it).";
            var keys = new List<SettingDefinition>
            {
                // Gameplay
                Bool("gameplay", "instantBots", "Instant bot matches", true, Menu,
                     "Matches start at once and bots fill the empty slots. Off: the game waits for other players first."),
                // Read by the embedded host at start (GameHooks.ConfigureBots; patch 'botmove', build 27).
                Bool("gameplay", BotsMoveFromRestKey, "Bots start moving at any frame rate", true, Restart,
                     "On: a bot standing still always takes its first step. The game's start-up step is too small when a frame lasts "
                     + "less than 1/60 s, which the PC's 60 FPS limit produces (bots then wait at spawn until they see someone) and a "
                     + "phone running above 60 frames/s would too. Off: the game's own code, for an A/B run; the log still counts the "
                     + "blocked starts. Needs a build with the 'botmove' patch (on PC in the default set; an APK only with --patch botmove)."),
                Bool("gameplay", GsMatchAutoSaveKey, "Save the profile during a match", false, Restart,
                     "Off (the default): the match server inside the game skips its save of your profile every 5 minutes during a "
                     + "match; each save of a large profile can stall the game for a moment. The end of the match, and leaving it, "
                     + "still save everything. Only if the game is closed in the middle of a match is that match's progress lost (its "
                     + "contract and achievement progress so far; its result is applied only at its end anyway). On: the game's own saves every 5 minutes. Needs a build with the "
                     + "'gsautosave' patch (build 33 or later)."),
                Bool("gameplay", FastSaveKey, "Faster profile saves", true, Restart,
                     "On (the default): a save of your profile skips work whose result is known or safely assumed: the comparison of the "
                     + "whole profile with the last saved one when the two texts are the same (unchanged) or differ in length (treated as "
                     + "a change), and the encoding of the whole profile only for the game's own log lines. A save the game would make is "
                     + "never left out. Off: the game's own code, for a "
                     + "comparison or if a save ever misbehaves. Needs a build with the 'fastsave' patch (build 34 or later)."),
                Bool("gameplay", FastSpawnKey, "Faster bot spawn", true, Restart,
                     "On (the default): when a match fills its empty slots with bots, the game reads your whole profile once for all "
                     + "of them and gives each bot its own copy of that read, instead of reading it again for every bot (each read of a "
                     + "large profile takes a moment while the match loads). The bots and their profiles are the same either way. Off: "
                     + "the game's own read for every bot, for a comparison. The log times every bot spawn either way. Needs a build "
                     + "with the 'botspawn' patch (build 35 or later)."),
                // Read by the embedded host at start (BotMercHooks.ConfigureBotMercs; patch 'botmercs', build 36).
                Bool("gameplay", DistinctOperatorsKey, "Bots play different operators", true, Restart,
                     "On (the default): each bot prefers an operator that no other player of the match plays, so a match shows many "
                     + "different operators. The game's own rules still apply (which operators bots may use, at most a few of one class "
                     + "per team). A bot changes its operator only while it is dead, never in the middle of a fight. Off: the game's own "
                     + "choice, where several bots can play the same operator. Needs a build with the 'botmercs' patch (build 36 or later)."),
                Bool("gameplay", AvoidPlayerOperatorKey, "Bots avoid your operator", true, Restart,
                     "On (the default): bots also avoid the operator you play. If you switch to an operator a bot is playing, that bot "
                     + "changes at its next death. Off: bots may play your operator. Needs 'Bots play different operators' on."),
                Chance(Number("gameplay", DuplicateOperatorChanceKey, "Chance of a repeated operator in a team", 0, 1, 0.01, Restart,
                       "The chance for each bot that it may play the same operator as a bot of its own team, which puts that team at a "
                       + "slight disadvantage. At most one such bot per match. 0.02 (the default) gives about 1 match in 8; 0 never; 1 in "
                       + "nearly every match. The game's class rule can still refuse it."), 0.02),
                // Read by the embedded host at start (BotPersonaHooks.ConfigureBotPersona; patch 'botpersona', build 36).
                Bool("gameplay", BotPersonalitiesKey, "Bot personalities", true, Restart,
                     "On (the default): each bot gets its own play style (for example a rusher, a marksman who keeps its distance, a "
                     + "bot that plays the objective, a careful survivor) and a temperament, so bots behave differently from one another. "
                     + "Their aim is still set by the game's difficulty for your level, only spread a little between the bots of a team "
                     + "(the team's average aim unchanged), and the cover and target choices of that difficulty are kept; how much the "
                     + "play styles change a bot's strength is not measured yet. Bots also react to how their match goes (more careful after dying twice, bolder "
                     + "after a kill streak, back to the objective when their team is far behind). Off: every bot plays with the game's "
                     + "own settings. Needs a build with the 'botpersona' patch (build 36 or later)."),
                Chance(Number("gameplay", BotPersonalityJitterKey, "How much bots of one style differ", 0, 0.3, 0.01, Restart,
                       "How much two bots of the same play style differ from each other: 0.15 (the default) varies each setting of the "
                       + "style by up to 15 % either way; 0 makes them identical; 0.3 is the most. Aim is not affected. Needs 'Bot "
                       + "personalities' on."), 0.15),
                Bool("gameplay", BotBodyguardKey, "A bodyguard bot in your team", false, Restart,
                     "On: one bot of your own team may be a bodyguard that follows you and protects you. Off (the default): no "
                     + "bodyguard. Enemy bots never follow or protect anyone. Needs 'Bot personalities' on."),
                // Read by the embedded host at start (BotEmoteHooks.ConfigureBotEmotes; patch 'botemotes', build 36).
                Choice("gameplay", BotEmotesKey, "Bot emotes", "normal", Restart,
                       "How often bots use the game's emotes. An enemy bot may wave or laugh after it killed you; ally bots may call out "
                       + "their ultimate, a capture or a thank-you. Most of the time a bot stays silent, never while you are fighting. "
                       + "Normal (the default): at most 3 per minute for the whole match. Calm: at most 1 per minute. Lively: up to 5 per "
                       + "minute. Off: bots never emote. While an emote's voice line plays, the game lowers its other sounds a little. Needs "
                       + "a build with the 'botemotes' patch (build 36 or later).",
                       "off", "calm", "normal", "lively"),
                Bool("gameplay", BotEmoteProbeKey, "Bot emote test", false, Restart,
                     "A test for bug reports: the first enemy bot of each match waves when it first appears and laughs the first time "
                     + "it kills you, and the log says whether each was sent. Off (the default) for normal play. Turning Dynamic bots "
                     + "off turns this off too; turning Dynamic bots on leaves it as it is."),
                // Read by the embedded host at start (BotLoadoutHooks.ConfigureBotLoadout; patch 'botloadout', build 36).
                Bool("gameplay", BotGeneratedProfileKey, "Lighter bot profiles", true, Restart,
                     "On (the default): each bot's profile is made from the game's own starter profile plus only what a bot uses of "
                     + "yours (your operators, their levels, upgrades, weapons, gear and skins, your rating and trophies), instead of a "
                     + "full copy of your whole profile. This shortens the pause when a match with bots starts, but a pause of a few "
                     + "seconds remains. Bots stay as strong as before. If a check fails for a match, that match uses the full copy "
                     + "(build 35), and the log says why. Off: always the full copy. Needs a build with the 'botloadout' patch (build 36 "
                     + "or later)."),
                Bool("gameplay", BotLoadoutVarietyKey, "Bots wear different skins", true, Restart,
                     "On (the default): each bot wears a skin and a weapon camo picked from the ones you own for its operator (on a "
                     + "profile with everything unlocked, any of them). Off: bots wear what you equipped. Needs 'Lighter bot profiles' on."),
                Bool("gameplay", BotWeaponVarietyKey, "Bots use different weapons", false, Restart,
                     "On: a bot may use another weapon you own for its operator. This can make bots a little stronger or weaker. Off "
                     + "(the default): bots use the weapon you equipped. Needs 'Lighter bot profiles' on."),
                Bool("gameplay", BotCheapUnlockKey, "Quicker bot operator unlock", true, Restart,
                     "On (the default): when a match with bots starts, each bot's operators are unlocked without the game building "
                     + "every operator first, which saves time in the start pause. The result is the same. Off: the game's own unlock. "
                     + "Needs 'Lighter bot profiles' on."),
                // Read by the embedded host at start (GameDataHooks.ConfigureCrmSpeedups; patch 'crmtables', build 39). Not members of
                // Faster match start, not turned on by the diagnostics mode (the owner's build-39 rule). Build 40 (the owner: "On for
                // Android only"): this is the PC's (and every other platform's) definition, experimental and off; Android's copy
                // (AndroidDefaults, ForPlatform) is on by default, with its own help and no Experimental mark.
                Experimental(Bool("gameplay", CrmBatchNewDatabaseKey, CrmBatchLabel, false, Restart, CrmBatchHelpOff)),
                Experimental(Bool("gameplay", CrmIndexedApplyKey, CrmIndexedLabel, false, Restart, CrmIndexedHelpOff)),
                // Read by the embedded host each time Settings opens (SettingsMenu/UiNatives; docs/design/settings-menu.md §3).
                Bool("gameplay", SettingsMenuTrimKey, "Shorter Settings menu", true, Live,
                     "Hides SOCIAL MEDIA, FORUM and CUSTOMER CARE (and MORE GAMES on phones) in the game's Settings menu, which "
                     + "cannot work offline, and centres the tiles that are left, with ABOUT alone below them. Applies the next time "
                     + "Settings opens."),
                Bool("gameplay", SettingsMenuSameFrameKey, "Lay out Settings before it is drawn", true, Live,
                     "Prepares the game's Settings menu before the game draws it (the shorter menu and the PERFORMANCE tile), so the "
                     + "stock menu never shows. Off: the layout comes one frame later (build 20 behaviour) and the stock menu can flash "
                     + "briefly. Turns itself off when the game closed during this step at the last start; switch it back on to try "
                     + "again. Applies the next time Settings opens."),
                Bool("gameplay", SettingsMenuAboutCentreKey, "ABOUT centred in the Settings menu", true, Live,
                     "With the shorter Settings menu, ABOUT is drawn centred below the tiles (on the button the game centres itself, "
                     + "which MORE GAMES used), and a tap on it opens ABOUT. Off: ABOUT sits right of centre (build 22). Applies the "
                     + "next time Settings opens."),
                Bool("gameplay", SettingsMenuPerformanceKey, "PERFORMANCE in the Settings menu", true, Live,
                     "Adds a PERFORMANCE tile to the game's Settings menu, as on Steam: GRAPHICS, ANTIALIASING, SCREEN SCALE, FRAME "
                     + "RATE LIMIT and LOW RESOLUTION MAPS. GRAPHICS SETTINGS and FRAME RATE LIMIT then leave Gameplay Settings, also "
                     + "during a match. FRAME RATE LIMIT offers 90 and 120 from the next start. Off: the game's own menus. Applies the "
                     + "next time Settings opens."),
                Confirmed(Bool("gameplay", "devMenu", "Developer cheat menu", false, Restart,
                               "Gameloft's developer menu (IsDevelopment in the menu server handshake)."),
                          "Cheats can damage your profile. A backup of your save is made now.", "enable", "enable"),
                Bool("gameplay", "leaderboards.virtualPlayers", "Leaderboard opponents", true, Live,
                     "Division leaderboards are filled with generated players."),
                // Read by the CRM game object (CrmBotNames, build 28; default off since build 30); the GS installs the renames
                // before each match.
                Bool("gameplay", "crm.botNames", "Generated bot names", false, Restart,
                     "Off (default): the bots in a match use the game's own names. On: they carry gamer tags made by the server, "
                     + "a new set about every match mixed with some of the game's own names (needs the game's data "
                     + "files, which the server reads the game's bot list from). Leaderboard opponents keep their generated names "
                     + "either way. After turning it off the game keeps the last names it got until it restarts."),
                Text("gameplay", "geo.country", "Country", "US", Restart, "Two-letter country code reported to the game.",
                     "^[A-Z]{2}$", 2, IsCountry, "Two capital letters, for example US."),

                // Graphics (patch 'graphics' and the embedded host read them at the next start; docs/research/pc-textures.md)
                Choice("graphics", "graphics.profile", "Graphics profile", "auto", Restart,
                       "Which of Gameloft's own GPU profiles the game uses. Auto: the game's choice for this phone (MidGPU on "
                       + "phones it does not know). Mid: MidGPU. High: HighGPU (normal maps, full lightmaps, shadows, bloom). "
                       + "Ultra: High_Ultra (everything; the heaviest). Needs a build with the 'graphics' patch.",
                       "auto", "mid", "high", "ultra"),
                Confirmed(Bool("graphics", "graphics.fullProfile", "High profiles change world loading too", false, Restart,
                               "Off: High and Ultra keep two options at the Mid values because the match servers in the game share "
                               + "them (the levels' Physics layer stays unloaded, bots think at the usual rate). On: Gameloft's "
                               + "profile as it is."),
                          "This also changes the match servers inside the game: they load the levels' Physics layer and run bot AI "
                          + "twice as often. If matches stall or stutter, turn it off again.", "enable", null),
                // PC only (WindowsOnly; patch 'fpslimit'): applied at once by the PC host (Settings.Changed) and whenever the game
                // sets its limit (start, FPS LIMIT row). The values are text so the page shows them as one list.
                Choice("graphics", GraphicsPcFpsLimitKey, "Frame rate limit", "game", Live,
                       "The frame rate limit of the game. Game: the in-game FPS LIMIT (Settings › Performance: 30, 60, 90 or 120), as "
                       + "shipped. 144, 165, 240: limits that row does not offer. Unlimited: the game no longer holds frames back (its "
                       + "pacer allows up to 1000 FPS), so VSYNC and your graphics card decide. With VSYNC on, your screen's refresh rate "
                       + "is the limit: above 60 needs a faster screen or VSYNC off. More frames cost more CPU and heat (the match servers "
                       + "inside the game run at the same rate and bots think more often), and above 60 bots need the 'botmove' patch "
                       + "or they wait at spawn. The in-game row keeps showing its own value while another one is chosen here. Applies "
                       + "at once. Needs a build with the 'fpslimit' patch (both patches are in the PC default set).",
                       "game", "30", "60", "90", "120", "144", "165", "240", "unlimited"),
                // The values of the game's PERFORMANCE page on Android (SettingsMenu/PerformancePage, Graphics/PerformancePrefs;
                // settings-menu.md §2, §3.4). The page shows "auto" as what the engine has now. All restart from here: the embedded
                // host reads them from its own copy at start, and nothing applies a save of this page's copy to the running engine;
                // only the game's page applies its own changes live (SCREEN SCALE at once, LOW RESOLUTION MAPS from the next match).
                Choice("graphics", GraphicsMsaaKey, "Antialiasing", "auto", Restart,
                       "ANTIALIASING on the game's PERFORMANCE page. Auto: what the graphics profile sets. Off, 2x, 4x, 8x: the "
                       + "multisampling of the 3D scene; more is smoother and slower, and 8x may not work on every phone. Needs a build "
                       + "with the 'graphics' patch.",
                       "auto", "off", "2x", "4x", "8x"),
                Text("graphics", GraphicsRenderScaleKey, "Screen scale", "auto", Restart,
                     "SCREEN SCALE on the game's PERFORMANCE page: the resolution the 3D scene is drawn at, from 0 (40 %) to 100 "
                     + "(full), as on Steam. Auto: what the graphics profile sets. A change here applies at the next start; the "
                     + "game's PERFORMANCE page applies it at once.",
                     "^(auto|[0-9]{1,3})$", 4, IsRenderScale, "auto, or a whole number from 0 to 100."),
                Choice("graphics", GraphicsLowResMapsKey, "Low resolution maps", "auto", Restart,
                       "LOW RESOLUTION MAPS on the game's PERFORMANCE page: the levels' low-end versions instead of the high-end "
                       + "ones, as on Steam. Auto: what the graphics profile sets. A change here applies at the next start; the "
                       + "game's PERFORMANCE page applies it from the next match.",
                       "auto", "on", "off"),
                Bool("graphics", "hd.enabled", "HD textures", true, Restart,
                     "On: an HD texture pack you put in McvsOffline/hd/ (mcvs-hd-*.zip, made on your PC from your own Steam "
                     + "copy) is installed into the game's data at the next start. Off: an installed pack is removed at the "
                     + "next start and the original textures come back. Without a pack nothing changes."),

                // Economy
                Number("economy", "economy.versusCoinsMultiplier", "VersusCoins per match", 0.1, 20, 0.1, Menu,
                       "Multiplies VersusCoins for wins, defeats, MVP and the daily cap."),
                Number("economy", "economy.creditsMultiplier", "Credits per match", 0.1, 20, 0.1, Menu,
                       "Same for Credits (faster loot crates)."),
                Number("economy", "economy.xpMultiplier", "XP speed", 0.1, 20, 0.1, Menu,
                       "Divides the XP needed per player level and agent mastery level."),
                Number("economy", "economy.priceMultiplier", "Shop prices", 0.05, 10, 0.05, Menu,
                       "Scales every VersusCoins price in the offline shop (at least 1)."),
                Number("economy", "crm.dailyCapMultiplier", "Daily cap", 0.1, 20, 0.1, Menu,
                       "Extra factor on the two daily caps only."),
                // Read by CollectorOptions at the next CRM fetch (docs/design/economy-collector.md §4.4), and shown as it
                // reads them: a stored kill switch it cannot read switches the crate off (O7), and the page says so.
                // Switching replaces the running daily missions and weekly event once (their progress is lost, §3.2).
                ReadingCollector(Confirmed(Bool("economy", CollectorEnabledKey, "Cosmetic crate", true, Menu,
                                                "Random cosmetic crates in daily missions, weekly events and season rewards. "
                                                + "Off restores the original rewards. Switching restarts the running daily "
                                                + "missions and weekly event."),
                                           "The running daily missions and weekly event are replaced after the next match: "
                                           + "their progress is lost (rewards already claimed stay).", "any", null)),
                ReadingCollector(Integer("economy", CollectorOptions.SettingsPath + ".itemsPerCrate", "Items per Cosmetic crate",
                                         CollectorOptions.DefaultItemsPerCrate, 1, 10, 1, Menu,
                                         "How many cosmetic items one Cosmetic crate gives (1 to 10; 5 by default). Applies to the "
                                         + "crates of the next CRM fetch, after the next match.")),

                // Unlocks & codes
                Confirmed(Bool("unlocks", "unlockAll", "Unlock everything", false, Live,
                               "Grants what UNLOCKALL grants, through the inventory, at the game's next save (~11,400 rewards; "
                               + "the level jumps to ~46 and the game lags while it levels up)."),
                          "This cannot be undone: turning it off later removes nothing. A backup of your save is made now.", "enable", "enable"),
                Bool("unlocks", "assets.couponsEnabled", "Unlock codes", true, Live,
                     "Settings > Account > Redeem code accepts the codes listed below."),
                Bool("unlocks", "crm.redeemCoupons", "Redeem-code button", true, Menu,
                     "Shows the Redeem code button in Settings > Account."),
                Bool("unlocks", AccountMenuHideDeadButtonsKey, "Only Redeem code and MCVS Encore in Settings > Account", true, Live,
                     "Hides the Facebook, Google Play Games and Restore buttons, which cannot work offline, and centres the "
                     + "buttons that are left. Applies the next time Settings > Account opens."),
                Integer("unlocks", "unlocks.batchSize", "Rewards per batch", 400, 50, 400, 50, Live,
                        "Unlock-all rewards per batch; keep at most 400 (reward popups)."),
                Text("unlocks", "admin.redeemCode", "Code that opens this page", "MCVSOFFLINE", Live,
                     "Typing it in Redeem code opens this page (the game then says the code does not exist). Empty: off.",
                     "^([A-Z0-9]{4,20})?$", 20, IsRedeemCode, "4 to 20 capital letters or digits, or empty."),

                // Live ops
                Bool("liveops", "liveops.enabled", "Live events", true, Menu, "Division seasons, daily missions and weekly events."),
                Bool("liveops", "liveops.divisionSeasons", "Division seasons", true, Menu,
                     "Ranked division seasons with their leaderboards and end-of-season rewards. Off: no seasons (Live events stays "
                     + "on for the other parts)."),
                Bool("liveops", "liveops.dailyQuests", "Daily missions", true, Menu,
                     "A new set of daily missions every day at the daily reset hour. Off: no daily missions."),
                Bool("liveops", "liveops.weeklyEvents", "Weekly events", true, Menu,
                     "A weekly event with goals, rewards and the weekly modifier. Off: no weekly event."),
                Confirmed(Integer("liveops", "liveops.seasonDays", "Season length (days)", 7, 1, 28, 1, Menu,
                                  "How many days a division season lasts (1 to 28; 7 by default). The weekly event's goals and the "
                                  + "rivals' targets scale with it, so the daily effort stays the same."),
                          backupConfirm, "any", "any"),
                Confirmed(Text("liveops", "liveops.seasonStart", "Season anchor (UTC)", "2024-01-01T00:00:00Z", Menu,
                               "Any season start; seasons repeat every season length from it.",
                               @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$", 20, IsIsoUtc, "A UTC date and time like 2024-01-01T00:00:00Z."),
                          backupConfirm, "any", "any"),
                Integer("liveops", "liveops.dailyResetHour", "Daily reset hour (UTC)", 0, 0, 23, 1, Menu,
                        "The hour (UTC, 0 to 23) at which the daily missions change. The Special Events' windows start from it too."),
                Choice("liveops", "liveops.modifiers", "Weekly modifier", "rotate", Menu, "Rotate changes it every season.",
                       "rotate", "off", "standard", "coinRush", "trophyFever", "creditRush", "mvpBounty", "rivalSurge"),
                Number("liveops", "liveops.difficulty", "Event difficulty", 0.1, 10, 0.1, Menu,
                       "Scales every season rival's score (0.1 to 10): 0.5 halves the matches needed for a promotion, 2 doubles them."),
                Number("liveops", "liveops.seasonRewardMultiplier", "Season rewards", 0.1, 20, 0.1, Menu,
                       "Multiplies the quantities of the end-of-season rewards."),
                // Special Events (docs/LIVEOPS.md §8a). Once the game has shown one, switching them off (here or with Live
                // events) only applies after a restart: the game keeps the Special Event it has seen.
                Bool("liveops", "liveops.arenaEvents", "Special Events", true, Menu,
                     "Battle > Special Event: a new Arena mode every few hours, filled with bots like Classic, with a Credits "
                     + "and VersusCoins bonus on wins. Turning it off applies after the game restarts once a Special Event was shown."),
                Choice("liveops", "liveops.arenaRotation", "Special Event mode", "rotate", Menu,
                       "Rotate: a new mode every window, each mode once before any repeats. A mode: always that one (tdm, "
                       + "zoneControl, warzone, bounty are the plain modes; tripleElixir only runs when chosen here). Off: no "
                       + "Special Event (after a restart once one was shown).",
                       ArenaRotationChoices),
                Integer("liveops", "liveops.arenaHours", "Special Event length (hours)", 24, 1, 168, 1, Menu,
                        "Windows run back to back from the daily reset hour: 24 gives one mode a day, and a divisor of 24 keeps them aligned to the reset."),
                Choice("liveops", "liveops.arenaMap", "Special Event map", "Random", Menu,
                       "Random: a random map each match. A map: every Special Event match there.",
                       "Random", "Snow", "Desert", "Favelas", "Rooftop", "DogDays", "Port", "Stadium", "Stadium2"),
                Bool("liveops", "crm.newsfeedLink", "Inbox message for this page", true, Menu,
                     "The \"MCVS Encore\" inbox message. Off removes it at the next CRM fetch."),

                // Diagnostics
                // Build 33 (issue #21): the heavy diagnostics are off by default; this switch turns them on for a few starts.
                Bool("diagnostics", Settings.DiagnosticsModeKey, "Diagnostics mode (for bug reports)", false, Restart,
                     "For the next " + Settings.DiagnosticsModeStarts.ToString(CultureInfo.InvariantCulture) + " starts: server.log at debug "
                     + "detail (every request and response) and, on Android, thread dumps of the first "
                     + DiagnosticsModeHitchDumps.ToString(CultureInfo.InvariantCulture) + " hitches of each start. Then it turns "
                     + "itself off. Turn it on, restart the game, play until the problem shows, then save the logs for your report. "
                     + "The dumps can make those hitches noticeably longer (a dump pauses the game while it runs), and the larger "
                     + "log costs some speed."),
                // Build 36 part 1 (patch 'botmercs'): read by the embedded host at start (BotMercHooks.ConfigureBotMercs).
                // Build 38: off by default (a stored true from builds 36-37 is turned off once by the embedded host).
                Bool("diagnostics", BotDataDiagnosticsKey, "Bot data line in the log", false, Restart,
                     "On: once per start, at the first bot match, the log gets one line about the game's bot data (the size of the bot "
                     + "tables, the operator cooldown, the default bot profile's parts). It reads data only and costs about 30 ms once, "
                     + "inside the pause after the bots spawn. Off (the default since build 38): no such line."),
                Confirmed(Integer("diagnostics", "storage.backups.keep", "Automatic backups kept", 20, 0, 200, 1, Live,
                                  "Per account. Counts only the automatic backups taken every N minutes; backups before imports, "
                                  + "restores, risky settings and events, and your own backups are kept separately. "
                                  + "A lower number deletes the oldest automatic backups beyond it at the next automatic backup. "
                                  + "0: no new automatic backups, and the existing ones stay."),
                          "Older automatic backups beyond the new number are deleted at the next automatic backup. With 0 no new "
                          + "automatic backup is taken and the existing ones stay.", "decrease", null),
                Integer("diagnostics", "storage.backups.intervalMinutes", "Minutes between automatic backups", 30, 5, 1440, 5, Live,
                        "An automatic backup is taken at the first save of your profile at least this many minutes after the last "
                        + "one (5 to 1440; 30 by default)."),
                Bool("diagnostics", "storage.autoRestoreCorrupt", "Repair unreadable saves", true, Live,
                     "An unreadable save file is replaced by its newest readable backup (the broken file is kept)."),
                Choice("diagnostics", "logging.fileLevel", "server.log detail", "info", Restart,
                       "info: what the server did, one line per request. debug: also every request and response body (large; "
                       + "written in the middle of a match too). trace: even more. warn and error: problems only. Since build 33 the "
                       + "default is info; the diagnostics mode uses debug for a few starts without changing this.",
                       "trace", "debug", "info", "warn", "error"),
                Integer("diagnostics", "logging.keepStarts", "Starts whose logs are kept", 1, 0, 10, 1, Restart,
                        "At every start the game deletes the logs of older starts: in logs/ (server, bootstrap and game logs with their "
                        + "numbered files, crash, exception, thread dump and exit files) and their copies in Downloads/MCVS-Offline. "
                        + "1 keeps the previous start next to the current one; 0 keeps only the current start. The numbered log files "
                        + "also stay within their own file count. Saves, settings and the zips you saved are never deleted."),
                TokenList("diagnostics", "gameLog.levels", "Game log levels", "error warning", Restart,
                          "A build patched with --game-log all logs every level anyway.", "error", "warning", "info", "debug"),
                Text("diagnostics", "gameLog.mute", "Muted game log categories", "profile:debug", Restart,
                     "Space-separated category:level pairs (levels all, debug, info, warning, error).",
                     "^([A-Za-z]+:(all|debug|info|warning|error))?( [A-Za-z]+:(all|debug|info|warning|error))*$", 512,
                     IsMuteList, "Space-separated category:level pairs, for example profile:debug."),
                Bool("diagnostics", "gameLog.file", "Copy the game's log to logs/game.log", true, Restart,
                     "The game's own log lines (the levels above, Fatal always) in logs/game.log, next to server.log."),
                Bool("diagnostics", "diagnostics.watchdog", "Freeze watchdog", true, Restart,
                     "Logs where the game waits when it stops responding (after 5 s) and a short HITCH line when a frame takes "
                     + "0.7 s or more, with a frame-time summary per match. Cheap: it reads the game's frame clock from a thread "
                     + "of its own."),
                Bool("diagnostics", "diagnostics.threadDump", "Thread dumps on freezes", true, Restart,
                     "When the game has not responded for 15 s (and again at 180 s): where every thread is, in the log and "
                     + "logs/threaddump-*.txt. Only on such freezes; hitches have their own setting below."),
                Integer("diagnostics", HitchDumpsKey, "Thread dumps of hitches per start", 0, 0, 10, 1, Restart,
                        "The first this many hitches of a start (after the first match began) also get a thread dump. A dump "
                        + "pauses every thread for a moment, so it can make that hitch longer: 0 (the default) takes none. The "
                        + "diagnostics mode uses " + DiagnosticsModeHitchDumps.ToString(CultureInfo.InvariantCulture) + "."),
                Bool("diagnostics", "diagnostics.publicLogCopy", "Log copies in Downloads/MCVS-Offline", true, Restart,
                     "Android 11 and later."),
                Bool("diagnostics", "tracking.disable", "Block the game's analytics uploads", false, Live,
                     "The game's analytics uploads reach this server, not Gameloft. On: the server refuses them with the code that "
                     + "makes the game stop sending them for the session. Off (the default): the server accepts them and stores "
                     + "nothing of them (only its own log lines)."),

                // This page (build 37): read by the page itself; applied at once.
                Choice("page", AppearanceKey, "Appearance", "glass", Live,
                       "How this page looks. Glass (the default): the header, the tab bar and the dialogs are translucent over a still "
                       + "background, blurred where the browser can. Frosted: the same without the blur. Solid: plain opaque surfaces, "
                       + "the most legible. The system's reduce-transparency and high-contrast settings always win.",
                       "glass", "frosted", "solid"),
                Choice("page", MotionKey, "Motion", "auto", Live,
                       "How much this page moves. Automatic (the default): full motion unless the system asks for reduced motion. "
                       + "Full: the springs and the press feedback always. Reduced: changes appear at once, with short cross-fades only.",
                       "auto", "full", "reduced"),
            };
            return keys;
        }

        private static SettingDefinition Base(string group, string key, string label, string type, object defaultValue, string apply, string help)
        {
            return new SettingDefinition
            {
                Group = group, Key = key, Label = label, Type = type, Default = defaultValue, Apply = apply, Help = help ?? "",
                Editable = true,
            };
        }

        private static SettingDefinition Bool(string group, string key, string label, bool defaultValue, string apply, string help)
        {
            return Base(group, key, label, TypeBool, defaultValue, apply, help);
        }

        private static SettingDefinition Experimental(SettingDefinition def)
        {
            def.Experimental = true;
            return def;
        }

        private static SettingDefinition ReadingCollector(SettingDefinition def)
        {
            def.Reader = ReadCollectorKey;
            return def;
        }

        private static SettingDefinition Integer(string group, string key, string label, long defaultValue, long min, long max, long step,
                                                 string apply, string help)
        {
            SettingDefinition def = Base(group, key, label, TypeInt, defaultValue, apply, help);
            def.Min = min;
            def.Max = max;
            def.Step = step;
            return def;
        }

        private static SettingDefinition Number(string group, string key, string label, double min, double max, double step,
                                                string apply, string help)
        {
            SettingDefinition def = Base(group, key, label, TypeNumber, 1.0, apply, help);
            def.Min = min;
            def.Max = max;
            def.Step = step;
            return def;
        }

        /// <summary>A number whose default is not 1.</summary>
        private static SettingDefinition Chance(SettingDefinition def, double defaultValue)
        {
            def.Default = defaultValue;
            return def;
        }

        private static SettingDefinition Choice(string group, string key, string label, string defaultValue, string apply, string help,
                                                params string[] options)
        {
            SettingDefinition def = Base(group, key, label, TypeEnum, defaultValue, apply, help);
            def.Options = new List<string>(options);
            return def;
        }

        private static SettingDefinition TokenList(string group, string key, string label, string defaultValue, string apply, string help,
                                                   params string[] options)
        {
            SettingDefinition def = Base(group, key, label, TypeTokens, defaultValue, apply, help);
            def.Options = new List<string>(options);
            return def;
        }

        private static SettingDefinition Text(string group, string key, string label, string defaultValue, string apply, string help,
                                              string pattern, int maxLength, Func<string, bool> check, string checkMessage)
        {
            SettingDefinition def = Base(group, key, label, TypeString, defaultValue, apply, help);
            def.Pattern = pattern;
            def.MaxLength = maxLength;
            def.Check = check;
            def.CheckMessage = checkMessage;
            return def;
        }

        private static SettingDefinition Confirmed(SettingDefinition def, string confirm, string confirmWhen, string backupBefore)
        {
            def.Confirm = confirm;
            def.ConfirmWhen = confirmWhen;
            def.BackupBefore = backupBefore;
            return def;
        }

        // ------------------------------------------------------------------ string checks (the patterns, by hand)

        /// <summary>^[A-Z]{2}$</summary>
        internal static bool IsCountry(string s)
        {
            return s.Length == 2 && IsUpper(s[0]) && IsUpper(s[1]);
        }

        /// <summary>^([A-Z0-9]{4,20})?$</summary>
        internal static bool IsRedeemCode(string s)
        {
            if (s.Length == 0) return true;
            if (s.Length < 4 || s.Length > 20) return false;
            foreach (char c in s)
            {
                if (!IsUpper(c) && !IsDigit(c)) return false;
            }
            return true;
        }

        /// <summary>^(auto|[0-9]{1,3})$ and at most 100.</summary>
        internal static bool IsRenderScale(string s)
        {
            if (s == "auto") return true;
            if (s.Length < 1 || s.Length > 3) return false;
            int value = 0;
            foreach (char c in s)
            {
                if (!IsDigit(c)) return false;
                value = value * 10 + (c - '0');
            }
            return value <= 100;
        }

        /// <summary>^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$ and a real date and time.</summary>
        internal static bool IsIsoUtc(string s)
        {
            const string shape = "dddd-dd-ddTdd:dd:ddZ";
            if (s.Length != shape.Length) return false;
            for (int i = 0; i < shape.Length; i++)
            {
                if (shape[i] == 'd' ? !IsDigit(s[i]) : s[i] != shape[i]) return false;
            }
            DateTime parsed;
            return DateTime.TryParseExact(s, "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture,
                                          DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed);
        }

        /// <summary>^([A-Za-z]+:(all|debug|info|warning|error))?( [A-Za-z]+:(all|debug|info|warning|error))*$</summary>
        internal static bool IsMuteList(string s)
        {
            if (s.Length == 0) return true;
            string[] parts = s.Split(' ');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0 && i == 0) continue; // the first pair is optional: " a:all" matches
                if (!IsMutePair(parts[i])) return false;
            }
            return true;
        }

        private static bool IsMutePair(string pair)
        {
            int colon = pair.IndexOf(':');
            if (colon <= 0) return false;
            for (int i = 0; i < colon; i++)
            {
                char c = pair[i];
                if (!IsUpper(c) && !(c >= 'a' && c <= 'z')) return false;
            }
            string level = pair.Substring(colon + 1);
            return level == "all" || level == "debug" || level == "info" || level == "warning" || level == "error";
        }

        private static bool IsUpper(char c)
        {
            return c >= 'A' && c <= 'Z';
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }
    }
}
