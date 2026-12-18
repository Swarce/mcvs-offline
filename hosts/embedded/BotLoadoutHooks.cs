// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLL, into the net8 tests and into the patcher tests' server fixtures.
// Self-contained on purpose (System only, C# 7.3): the patch fixtures compile this file next to GameDataHooks.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace McvsOffline
{
    /// <summary>
    /// Build 36 part 4, patch 'botloadout' (Game.dll, Android and PC): a bot's profile is made from the game's own
    /// <c>DefaultProfile.tx</c> (the template of its offline bots) plus only what a bot uses of the player's profile, instead of a copy
    /// of the player's whole profile tree (build 35). The patched IL calls three entry points (each through a [NoInlining] forwarder and
    /// a <c>hooksMissing</c> latch: a failure here is build 35's code):
    /// <list type="bullet">
    /// <item><see cref="BotLoadoutTemplate"/> at <c>CreateBotWithProfile</c>'s <c>GetProfileTemplate</c> call (L1). Once per room (a
    /// <c>CloseRoom</c> bot loop, patch 'botspawn') it checks <c>DefaultProfile.tx</c> (no declared base, at most <see cref="NodeBound"/>
    /// nodes, the profile, League, Divisions and Gears components) and takes a summary of the player's live profile: each merc entry
    /// and each gear its slots use as a tree of the game's own converter (<c>TemplateActivator.CreateTemplate</c>, the writer of the
    /// profile text), plus MMR, trophies, Xp, division trophies and league. For each bot it then builds that bot's merc entries and gears
    /// (<c>TemplateActivator.CreateInstance</c> from the summary: new objects, nothing shared with the player's) and returns a
    /// <c>Copy()</c> of DefaultProfile.tx; any failed check or fault returns null: build 35's copy for that bot.</item>
    /// <item><see cref="BotLoadoutFill"/> at the <c>CheatsComponent.AllSignatures</c> call (L2): writes the built entries and gears into
    /// the profile object's existing lists (the <c>Mercs</c> property is never assigned) and the numbers; true skips AllSignatures
    /// (a generated bot owns no signature: the game's random pick reads the tables, not ownership).</item>
    /// <item><see cref="BotLoadoutUnlock"/> at <c>InitBotPlayer</c>'s <c>CheatsComponent.UnlockAllMercs</c> call (L3): for a generated bot
    /// (settings <c>embedded.bots.cheapUnlock</c>) unlocks the displayed, locked entries itself, without the game's build of every merc
    /// (<see cref="CheapUnlock"/>); -1 is the game's call.</item>
    /// </list>
    /// What stays equal to a copied profile: every merc entry field (the converter's round trip; merc Level and Xp together), the
    /// equipped weapon, mods, accessories, gear slots and the gears they use, MMR (difficulty), Xp (player level), trophies, division
    /// and league. What changes: every merc entry other than "0" starts Locked (the game's unlock opens the displayed ones, the only
    /// ones a bot picks, and the mastery loop skips locked entries), <c>AutoclaimMasteryLevel</c> 0 and <c>MasteryToClaim</c> empty (no
    /// reward claims), the New* lists and weapon fragments empty, no owned signature, and with settings
    /// <c>embedded.bots.loadoutVariety</c> (default true) each entry's skin and weapon camo drawn from the player's owned ones
    /// (<c>embedded.bots.weaponVariety</c>, default false: also a different owned weapon, which can change strength).
    /// One "profile: ..." part on build 35's <c>bots: CloseRoom</c> line per room (<see cref="RoomProfilePart"/>), one components line
    /// for the first room of a session, one fault line. Nothing about a bot is saved or sent: the game's <c>DisableSave</c> follows.
    /// </summary>
    public static class BotLoadoutHooks
    {
        /// <summary>settings.json key: generated bot profiles (default true; checked per room at run time).</summary>
        public const string GeneratedKey = "embedded.bots.generatedProfile";

        /// <summary>settings.json key: each bot's skins and camos drawn from the player's owned ones (default true).</summary>
        public const string VarietyKey = "embedded.bots.loadoutVariety";

        /// <summary>settings.json key: each bot may also take a different owned weapon (default false: it changes strength).</summary>
        public const string WeaponVarietyKey = "embedded.bots.weaponVariety";

        /// <summary>settings.json key: a generated bot's displayed mercs are unlocked without the game's build of every merc (default true).</summary>
        public const string CheapUnlockKey = "embedded.bots.cheapUnlock";

        /// <summary>DefaultProfile.tx with more nodes than this is not used (a full profile the game put in its place): build 35's copy.</summary>
        public const int NodeBound = 20000;

        /// <summary>The components DefaultProfile.tx must declare (else gear bonuses, the division or the league would be missing).</summary>
        internal static readonly string[] RequiredComponents = { "PlayerProfileComponent", "LeagueComponent", "DivisionsComponent", "GearsComponent" };

        // ---- settings (written at start)
        private static volatile bool generatedOn = true, varietyOn = true, weaponVarietyOn, cheapUnlockOn = true;
        private static volatile Action<string> info;

        private static readonly object gate = new object();
        private static Random random = new Random(Environment.TickCount);
        // ---- the session latch: a fault inside the fill turns the copy path on for the rest of the session (the reason)
        private static string latch;
        private static bool componentsLogged, faultLogged, bindFailedLogged;
        private static volatile Bindings bound;
        private static volatile bool bindTried;
        // ---- the current room (under gate; only the room's thread calls in)
        private static Room room;

        /// <summary>Build 38 review: the number of the current room once a bot of it was generated or faulted, else 0 (read without the lock).</summary>
        private static volatile int generatedRoom;
        [ThreadStatic] private static Prepared pending;
        // ---- generated bot profiles, weakly keyed by the bot's profile component (for L3)
        private static ConditionalWeakTable<object, BotRecord> generated = new ConditionalWeakTable<object, BotRecord>();
        // ---- process counters (under gate)
        private static int roomsSeen, botsGenerated, botsCopied, cheapUnlocks, gameUnlocks, faults;
        private static string lastCopyReason;

        /// <summary>The embedded host's log ("[game]"); null: no lines, counters only.</summary>
        public static void Configure(Action<string> infoLine)
        {
            info = infoLine;
        }

        /// <summary>The four settings (read at start).</summary>
        public static void ConfigureBotLoadout(bool generatedProfile, bool loadoutVariety, bool weaponVariety, bool cheapUnlock)
        {
            generatedOn = generatedProfile;
            varietyOn = loadoutVariety;
            weaponVarietyOn = weaponVariety;
            cheapUnlockOn = cheapUnlock;
        }

        public static bool GeneratedProfile { get { return generatedOn; } }

        public static bool LoadoutVariety { get { return varietyOn; } }

        public static bool WeaponVariety { get { return weaponVarietyOn; } }

        public static bool CheapUnlockOn { get { return cheapUnlockOn; } }

        /// <summary>
        /// The number of the <c>CloseRoom</c> bot loop running on this thread, 0 outside one (the host: <c>GameDataHooks.BotRoomNumber</c>,
        /// patch 'botspawn'). Null: never generated.
        /// </summary>
        public static Func<int> RoomNumber { get; set; }

        /// <summary>Tests: an index in [0, n) for the variety draws (null: a <see cref="Random"/>).</summary>
        internal static Func<int, int> Draw;

        // =========================================================================================== the state

        /// <summary>One room's checks, summaries and counters.</summary>
        internal sealed class Room
        {
            public int Number;
            public string Refusal;                  // a check failed: every bot of the room is copied (the reason)
            public bool Checked;                    // DefaultProfile.tx was checked
            public int Nodes;
            public string Components;
            public readonly List<KeyValuePair<object, Summary>> Summaries = new List<KeyValuePair<object, Summary>>();
            public int Generated, Copied, Faults, CheapUnlocks, GameUnlocks, InitializedBeforeUnlock, UnlockCalls, WeaponNotOwned;
            public string CopyReason;
            public long SummaryTicks, BuildTicks, WriteTicks;
            public int SummaryCalls;   // build 37: Summarize calls in the room (the line said "once" for their sum)
            public int SkinsChanged, CamosChanged, WeaponsChanged, Entries, LastEntries, LastGears;
        }

        /// <summary>The player's profile as the bots use it, once per room: trees of the converter (never handed out) and numbers.</summary>
        internal sealed class Summary
        {
            public readonly List<KeyValuePair<object, Type>> Entries = new List<KeyValuePair<object, Type>>();
            public readonly List<KeyValuePair<int, KeyValuePair<object, Type>>> Gears = new List<KeyValuePair<int, KeyValuePair<object, Type>>>();
            public int Mmr, Gentle, Xp, DivisionTrophies, League;
        }

        /// <summary>One bot's built entries and gears (phase 1, at L1), written at L2 (phase 2).</summary>
        internal sealed class Prepared
        {
            public object Template;
            public Summary Summary;
            public readonly List<object> Entries = new List<object>();
            public readonly List<KeyValuePair<int, object>> Gears = new List<KeyValuePair<int, object>>();
            public readonly Dictionary<string, bool> WeaponOwned = new Dictionary<string, bool>(StringComparer.Ordinal);
            public int SkinsChanged, CamosChanged, WeaponsChanged;
        }

        /// <summary>A generated bot profile: which entries' equipped weapon is one they own (L3's condition).</summary>
        internal sealed class BotRecord
        {
            public Dictionary<string, bool> WeaponOwned;
        }

        // =========================================================================================== L1

        /// <summary>
        /// Called by the patched <c>CreateBotWithProfile</c> (L1) with the MultiplayerComponent and the player's profile (or null). Returns
        /// a <c>Copy()</c> of DefaultProfile.tx when this bot is generated (its entries and gears are built and wait for
        /// <see cref="BotLoadoutFill"/>), null for build 35's path. Never throws.
        /// </summary>
        public static object BotLoadoutTemplate(object multiplayer, object humanProfile)
        {
            pending = null;
            try
            {
                Func<int> number = RoomNumber;
                int n = number == null ? 0 : number();
                if (n <= 0) return null;   // outside a CloseRoom bot loop: the game's (build 35's) path, no line
                Room r;
                lock (gate)
                {
                    if (room == null || room.Number != n)
                    {
                        room = new Room { Number = n };
                        roomsSeen++;
                    }
                    r = room;
                }
                string reason = Refusal(r, multiplayer, humanProfile, out Bindings b, out Summary summary);
                if (reason != null) return Copied(r, reason);
                long started = Stopwatch.GetTimestamp();
                Prepared p;
                try
                {
                    object context = b.Context(b.World(multiplayer));
                    p = Prepare(b, summary, context, r);
                    object template = b.DefaultProfile();
                    p.Template = template == null ? null : b.Copy(template);
                }
                catch (Exception ex)
                {
                    Fault(r, "building a bot's merc entries and gears (that bot got build 35's copy)", ex, false);
                    return Copied(r, "a fault while building a bot's entries");
                }
                if (p.Template == null) return Copied(r, "DefaultProfile.tx was not found");
                r.BuildTicks += Stopwatch.GetTimestamp() - started;
                pending = p;
                return p.Template;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static object Copied(Room r, string reason)
        {
            lock (gate)
            {
                r.Copied++;
                botsCopied++;
                if (r.CopyReason == null) r.CopyReason = reason;
                lastCopyReason = reason;
            }
            return null;
        }

        /// <summary>The reason this bot is copied (null: generated, with the bindings and the player's summary).</summary>
        private static string Refusal(Room r, object multiplayer, object humanProfile, out Bindings b, out Summary summary)
        {
            b = null;
            summary = null;
            if (!generatedOn) return GeneratedKey + " false";
            string l;
            lock (gate) l = latch;
            if (l != null) return "a fault earlier this session (" + l + ")";
            if (r.Refusal != null) return r.Refusal;
            if (humanProfile == null) return "no player profile (the game's DefaultProfile bot)";
            b = Bind(humanProfile);
            if (b == null) return r.Refusal = "the game's members were not found";
            if (!r.Checked)
            {
                // Fails closed: a check that throws refuses the room (Checked alone never lets an unchecked template through).
                string bad;
                try
                {
                    bad = CheckDefaultProfile(b, r);
                }
                catch (Exception ex)
                {
                    Exception e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                    bad = "DefaultProfile.tx could not be checked (" + e.GetType().Name + ")";
                }
                r.Checked = true;
                if (bad != null) r.Refusal = bad;
                try
                {
                    LogComponents(r, humanProfile);
                }
                catch (Exception)
                {
                }
                if (bad != null) return bad;
            }
            foreach (KeyValuePair<object, Summary> s in r.Summaries)
            {
                if (ReferenceEquals(s.Key, humanProfile))
                {
                    summary = s.Value;
                    return null;
                }
            }
            long started = Stopwatch.GetTimestamp();
            string refused;
            try
            {
                summary = Summarize(b, humanProfile, out refused);
            }
            catch (Exception ex)
            {
                Exception e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                refused = "the player's profile could not be read (" + e.GetType().Name + ")";
                summary = null;
            }
            r.SummaryTicks += Stopwatch.GetTimestamp() - started;
            r.SummaryCalls++;
            if (refused != null) return r.Refusal = refused;
            r.Summaries.Add(new KeyValuePair<object, Summary>(humanProfile, summary));
            r.LastEntries = summary.Entries.Count;
            r.LastGears = summary.Gears.Count;
            return null;
        }

        /// <summary>
        /// The per-room check of the TemplateManager's DefaultProfile.tx: present, no declared base anywhere, at most
        /// <see cref="NodeBound"/> nodes, and the <see cref="RequiredComponents"/> declared at its root or inside a "$default". Null when
        /// it passes, else the reason.
        /// </summary>
        internal static string CheckDefaultProfile(Bindings b, Room r)
        {
            object template = b.DefaultProfile();
            if (template == null) return "DefaultProfile.tx was not found";
            int nodes = 0;
            bool declaredBase = false;
            var stack = new Stack<object>();
            stack.Push(template);
            while (stack.Count > 0)
            {
                object node = stack.Pop();
                if (++nodes > NodeBound) break;
                if (!declaredBase && b.DeclaredBase(node) != null) declaredBase = true;
                var children = node as IEnumerable;
                if (children != null) foreach (object c in children) if (c != null) stack.Push(c);
            }
            r.Nodes = nodes;
            var components = new List<string>();
            CollectComponents(b, template, components, 0);
            r.Components = string.Join(", ", components.ToArray());
            if (nodes > NodeBound) return "DefaultProfile.tx has more than " + NodeBound.ToString(CultureInfo.InvariantCulture) + " nodes (a full profile?)";
            if (declaredBase) return "DefaultProfile.tx has a declared base (@base)";
            var missing = new List<string>();
            foreach (string required in RequiredComponents)
            {
                bool found = false;
                foreach (string c in components) if (IsComponent(c, required)) found = true;
                if (!found) missing.Add(required);
            }
            if (missing.Count > 0) return "DefaultProfile.tx declares no " + string.Join(", ", missing.ToArray()) + (missing.Contains("GearsComponent") ? " (gear bonuses would be lost)" : "");
            return null;
        }

        /// <summary>"/Name Type" of the children named "/..." with their declared type, at the root and inside a "$default" (64 at most).</summary>
        private static void CollectComponents(Bindings b, object node, List<string> components, int depth)
        {
            var children = node as IEnumerable;
            if (children == null || depth > 1) return;
            foreach (object c in children)
            {
                if (c == null || components.Count >= 64) continue;
                string name = Convert.ToString(b.NodeName(c), CultureInfo.InvariantCulture) ?? "";
                if (name.StartsWith("/", StringComparison.Ordinal)) components.Add(name + " " + (b.DeclaredType(c) ?? "?"));
                else if (name == "$default") CollectComponents(b, c, components, depth + 1);
            }
        }

        /// <summary>True when "/Name Game.GearsComponent" (or "..., Game", or a bare type name) declares <paramref name="type"/>.</summary>
        internal static bool IsComponent(string entry, string type)
        {
            int space = entry.IndexOf(' ');
            string declared = space < 0 ? entry : entry.Substring(space + 1);
            int comma = declared.IndexOf(',');
            if (comma >= 0) declared = declared.Substring(0, comma);
            declared = declared.Trim();
            return declared == type || declared.EndsWith("." + type, StringComparison.Ordinal);
        }

        /// <summary>
        /// The summary of the player's live profile (deep: trees of the game's converter, and numbers), or null with the reason. The
        /// trees are never handed out: every bot gets new objects made from them.
        /// </summary>
        internal static Summary Summarize(Bindings b, object humanProfile, out string refused)
        {
            refused = null;
            var entries = b.Mercs(humanProfile) as IList;
            if (entries == null || entries.Count == 0)
            {
                refused = "the player's profile has no merc entries";
                return null;
            }
            object gears = b.Gears(humanProfile), divisions = b.Divisions(humanProfile), league = b.League(humanProfile);
            if (gears == null || divisions == null || league == null)
            {
                refused = "the player's profile object has no " + (gears == null ? "GearsComponent" : divisions == null ? "DivisionsComponent" : "LeagueComponent");
                return null;
            }
            object context = b.Context(b.World(humanProfile));
            Summary s = Snapshot(b, context, entries, b.GearInventory(gears) as IDictionary);
            s.Mmr = b.MatchMakingRating(humanProfile);
            s.Gentle = b.GentleTrophies(humanProfile);
            s.Xp = b.Xp(humanProfile);
            s.DivisionTrophies = b.DivisionTrophies(divisions);
            s.League = b.LeagueDivisionId(league);
            return s;
        }

        /// <summary>Trees of the converter for each merc entry and for each gear a slot of an entry uses (in the order of the ids seen).</summary>
        internal static Summary Snapshot(Bindings b, object context, IList entries, IDictionary inventory)
        {
            var s = new Summary();
            var used = new List<int>();
            foreach (object entry in entries)
            {
                if (entry == null) continue;
                s.Entries.Add(new KeyValuePair<object, Type>(b.Snapshot(entry, context), entry.GetType()));
                var slots = inventory == null ? null : b.GearSlots(entry) as IEnumerable;
                if (slots == null) continue;
                foreach (object slot in slots)
                {
                    if (slot == null) continue;
                    int id = b.SlotGear(slot, inventory);
                    if (id >= 0 && !used.Contains(id)) used.Add(id);
                }
            }
            foreach (int id in used)
            {
                object gear = inventory[id];
                if (gear != null) s.Gears.Add(new KeyValuePair<int, KeyValuePair<object, Type>>(id, new KeyValuePair<object, Type>(b.Snapshot(gear, context), gear.GetType())));
            }
            return s;
        }

        /// <summary>
        /// Phase 1 for one bot: new merc entries and gears from the summary's trees, the entries edited (<see cref="Edit"/>). Nothing of
        /// the bot exists yet, so a fault here leaves no trace (build 35's copy for the bot).
        /// </summary>
        internal static Prepared Prepare(Bindings b, Summary summary, object context, Room stats)
        {
            var p = new Prepared { Summary = summary };
            foreach (KeyValuePair<object, Type> e in summary.Entries)
            {
                object entry = b.Instantiate(e.Key, e.Value, context);
                if (entry == null) throw new InvalidOperationException("the converter made no merc entry");
                Edit(b, entry, p);
                p.Entries.Add(entry);
            }
            foreach (KeyValuePair<int, KeyValuePair<object, Type>> g in summary.Gears)
            {
                object gear = b.Instantiate(g.Value.Key, g.Value.Value, context);
                if (gear == null) throw new InvalidOperationException("the converter made no gear");
                p.Gears.Add(new KeyValuePair<int, object>(g.Key, gear));
            }
            if (stats != null)
            {
                stats.SkinsChanged += p.SkinsChanged;
                stats.CamosChanged += p.CamosChanged;
                stats.WeaponsChanged += p.WeaponsChanged;
                stats.Entries += p.Entries.Count;
            }
            return p;
        }

        /// <summary>
        /// One new merc entry: locked (other than "0"; the game's unlock opens the displayed ones), no mastery to claim or autoclaim, no
        /// New* items or weapon fragments, its weapons without repeats (what the game's build of the merc does), and the variety draws
        /// from its own owned lists.
        /// </summary>
        internal static void Edit(Bindings b, object entry, Prepared p)
        {
            string id = b.EntryId(entry);
            // Relies on InitBotPlayer's unlockAllMercs being true (CheatsComponent.UnlockAllMercs opens the displayed entries): both
            // callers of CreateBotWithProfile pass true on both builds (RealBotLoadoutPatchTests checks the IL); with false, a generated
            // bot would have no allowed merc.
            if (id != "0") b.SetLocked(entry, true);
            b.SetAutoclaim(entry, 0);
            Clear(b.MasteryToClaim(entry));
            Clear(b.NewSkins(entry));
            Clear(b.NewWeapons(entry));
            Clear(b.NewAccessories(entry));
            Clear(b.NewCamos(entry));
            Clear(b.NewMods(entry));
            Clear(b.WeaponsFragments(entry));
            var weapons = b.Weapons(entry) as List<string>;
            if (weapons != null)
            {
                for (int i = weapons.Count - 1; i > 0; i--)
                {
                    if (weapons.IndexOf(weapons[i]) < i) weapons.RemoveAt(i);
                }
            }
            if (varietyOn)
            {
                string skin = Pick(b.Skins(entry) as List<string>);
                if (skin != null && skin != b.EquippedSkin(entry))
                {
                    b.SetEquippedSkin(entry, skin);
                    p.SkinsChanged++;
                }
                string camo = Pick(b.Camos(entry) as List<string>);
                if (camo != null && camo != b.EquippedCamo(entry))
                {
                    b.SetEquippedCamo(entry, camo);
                    p.CamosChanged++;
                }
            }
            if (weaponVarietyOn)
            {
                string weapon = Pick(weapons);
                if (weapon != null && weapon != b.EquippedWeapon(entry))
                {
                    b.SetEquippedWeapon(entry, weapon);
                    p.WeaponsChanged++;
                }
            }
            if (id != null && !p.WeaponOwned.ContainsKey(id))
            {
                string equipped = b.EquippedWeapon(entry);
                p.WeaponOwned[id] = weapons != null && equipped != null && weapons.Contains(equipped);
            }
        }

        private static void Clear(object collection)
        {
            var list = collection as IList;
            if (list != null)
            {
                list.Clear();
                return;
            }
            var dictionary = collection as IDictionary;
            if (dictionary != null) dictionary.Clear();
        }

        /// <summary>A uniform draw from the list's non-empty values (null for none).</summary>
        private static string Pick(List<string> values)
        {
            if (values == null || values.Count == 0) return null;
            int at;
            Func<int, int> draw = Draw;
            if (draw != null) at = draw(values.Count);
            else lock (gate) at = random.Next(values.Count);
            if (at < 0 || at >= values.Count) return null;
            string v = values[at];
            return string.IsNullOrEmpty(v) ? null : v;
        }

        // =========================================================================================== L2

        /// <summary>
        /// Called by the patched <c>CreateBotWithProfile</c> (L2) in place of <c>AllSignatures(world, bot)</c>. True: this bot's profile
        /// was generated at L1 and is now filled (no owned signatures); false: the game's AllSignatures runs (a copied profile). Never
        /// throws.
        /// </summary>
        public static bool BotLoadoutFill(object world, object botProfile, object human)
        {
            Prepared p = pending;
            pending = null;
            if (p == null || botProfile == null) return false;
            Bindings b = bound;
            Room r;
            lock (gate) r = room;
            if (b == null) return false;
            long started = Stopwatch.GetTimestamp();
            try
            {
                if (!ReferenceEquals(b.TemplateOf(botProfile), p.Template)) throw new InvalidOperationException("the profile object is not the generated template's");
                Write(b, p, botProfile);
                lock (gate)
                {
                    generated.Remove(botProfile);
                    generated.Add(botProfile, new BotRecord { WeaponOwned = p.WeaponOwned });
                    botsGenerated++;
                    if (r != null)
                    {
                        r.Generated++;
                        r.WriteTicks += Stopwatch.GetTimestamp() - started;
                        if (ReferenceEquals(r, room)) generatedRoom = r.Number;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                Fault(r, "filling a generated profile (that bot keeps DefaultProfile.tx's own values)", ex, true);
                return false;
            }
        }

        /// <summary>
        /// Phase 2: the profile object's own components first (a missing one is a fault before anything is written), then the entries
        /// into the existing <c>Mercs</c> list (cleared; the property is never assigned: that would raise PlayerProfileMercsChangedEvent),
        /// the gears into the existing inventory, the league, the trophies, MMR and Xp.
        /// </summary>
        internal static void Write(Bindings b, Prepared p, object botProfile)
        {
            object divisions = b.Divisions(botProfile), league = b.League(botProfile), gears = b.Gears(botProfile);
            if (gears == null || divisions == null || league == null)
                throw new InvalidOperationException("the bot's profile object has no " + (gears == null ? "GearsComponent" : divisions == null ? "DivisionsComponent" : "LeagueComponent"));
            var mercs = b.Mercs(botProfile) as IList;
            if (mercs == null)
            {
                // A DefaultProfile.tx whose "Mercs" is null: the list field is set (no event), never the property.
                if (b.NewMercsList == null) throw new InvalidOperationException("the bot's Mercs list is null");
                b.NewMercsList(botProfile);
                mercs = b.Mercs(botProfile) as IList;
                if (mercs == null) throw new InvalidOperationException("the bot's Mercs list is still null");
            }
            var inventory = b.GearInventory(gears) as IDictionary;
            if (inventory == null && p.Gears.Count > 0)
            {
                if (b.NewInventory == null) throw new InvalidOperationException("the bot's gear inventory is null");
                b.NewInventory(gears);
                inventory = b.GearInventory(gears) as IDictionary;
                if (inventory == null) throw new InvalidOperationException("the bot's gear inventory is still null");
            }
            mercs.Clear();
            foreach (object entry in p.Entries) mercs.Add(entry);
            if (inventory != null)
            {
                inventory.Clear();
                foreach (KeyValuePair<int, object> g in p.Gears) inventory[g.Key] = g.Value;
            }
            Summary s = p.Summary;
            b.SetLeagueDivisionId(league, s.League);
            b.SetGentleTrophies(botProfile, s.Gentle);
            b.SetMatchMakingRating(botProfile, s.Mmr);
            b.SetDivisionTrophies(divisions, s.DivisionTrophies);
            b.SetXp(botProfile, s.Xp);
        }

        // =========================================================================================== L3

        /// <summary>
        /// Called by the patched <c>InitBotPlayer</c> (L3) in place of <c>CheatsComponent.UnlockAllMercs(world, profile)</c>. For a
        /// generated profile (settings <c>embedded.bots.cheapUnlock</c>): <see cref="CheapUnlock"/>'s count; -1 for the game's call (any
        /// other profile, the switch off, an entry whose equipped weapon it does not own, a fault). Never throws.
        /// </summary>
        public static int BotLoadoutUnlock(object world, object profile)
        {
            try
            {
                Bindings b = bound;
                BotRecord record;
                Room r;
                lock (gate)
                {
                    r = room;
                    if (profile == null || b == null || !generated.TryGetValue(profile, out record)) return -1;
                }
                bool loaded = b.IsLoaded(profile);
                lock (gate)
                {
                    if (r != null)
                    {
                        r.UnlockCalls++;
                        if (loaded) r.InitializedBeforeUnlock++;
                    }
                }
                if (!cheapUnlockOn) return GameUnlock(r, false);
                int n = CheapUnlock(b, b.MercSpecs(world, profile) as IEnumerable, b.Mercs(profile) as IList, record.WeaponOwned, profile);
                if (n < 0) return GameUnlock(r, true);
                lock (gate)
                {
                    cheapUnlocks++;
                    if (r != null) r.CheapUnlocks++;
                }
                return n;
            }
            catch (Exception)
            {
                return -1;
            }
        }

        private static int GameUnlock(Room r, bool weapon)
        {
            lock (gate)
            {
                gameUnlocks++;
                if (r != null)
                {
                    r.GameUnlocks++;
                    if (weapon) r.WeaponNotOwned++;
                }
            }
            return -1;
        }

        /// <summary>
        /// What <c>MercsComponent.CheatUnlockAllMercs</c> does to a generated profile, without building every merc: each spec other than
        /// "0" that is displayed and whose entry is locked is unlocked (<c>PlayerProfileComponent.UnlockMerc</c>, as the game does). The
        /// game's build of each merc also removes repeated weapons (done at the fill) and, for an entry whose equipped weapon it does
        /// not own, equips its first weapon; that repair is not done here, so such a profile answers -1 (the game's call). The count is
        /// the game's (an id without an entry counts too; the caller drops it).
        /// </summary>
        internal static int CheapUnlock(Bindings b, IEnumerable specs, IList mercs, Dictionary<string, bool> weaponOwned, object profile)
        {
            if (specs == null || mercs == null) return -1;
            var entries = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (object entry in mercs)
            {
                if (entry == null) continue;
                string id = b.EntryId(entry);
                if (id != null && !entries.ContainsKey(id)) entries[id] = entry;   // GetMerc: the first entry with the id
            }
            var unlock = new List<string>();
            int count = 0;
            foreach (object spec in specs)
            {
                string id = b.SpecId(spec);
                if (id == "0") continue;
                object entry;
                entries.TryGetValue(id ?? "", out entry);
                if (entry != null)
                {
                    bool owned;
                    if (weaponOwned == null || !weaponOwned.TryGetValue(id, out owned) || !owned) return -1;
                }
                bool locked = entry == null || (b.Locked(entry) && !unlock.Contains(id));   // an entry this loop unlocks is unlocked for a later spec
                if (locked && b.SpecDisplayed(spec))
                {
                    if (entry != null) unlock.Add(id);
                    count++;
                }
            }
            foreach (string id in unlock) b.UnlockMerc(profile, id);
            return count;
        }

        // =========================================================================================== the room's line

        /// <summary>
        /// Build 37 review: whether this patch gave at least one bot of room <paramref name="roomNumber"/> a generated profile so far
        /// (a fault counts, as on the room's part). Asked by the host's slow-bot line during the room; the room is not forgotten.
        /// </summary>
        /// <remarks>
        /// Build 38 review: no lock. The watchdog's STALL and HITCH snapshot asks this (GameDataHooks.SpawnContext) while the game
        /// thread may hold <c>gate</c> (the one-time bind by reflection at the first room); the snapshot must not wait for it. The
        /// room number is written under the lock where a bot of the room is generated or faults, and cleared where the room is
        /// forgotten.
        /// </remarks>
        public static bool RoomGenerated(int roomNumber)
        {
            return roomNumber > 0 && generatedRoom == roomNumber;
        }

        /// <summary>
        /// The host (GameDataHooks' room line, patch 'botspawn') asks at the end of CloseRoom <paramref name="roomNumber"/>: "profile:
        /// generated (...)" or "profile: the full profile (reason)", or null when this patch saw no bot in that room. Forgets the room.
        /// </summary>
        public static string RoomProfilePart(int roomNumber)
        {
            pending = null;
            Room r;
            lock (gate)
            {
                r = room;
                if (r == null || r.Number != roomNumber) return null;
                room = null;
                generatedRoom = 0;
            }
            try
            {
                return Describe(r);
            }
            catch (Exception)
            {
                return null;
            }
        }

        internal static string Describe(Room r)
        {
            int bots = r.Generated + r.Copied + r.Faults;
            var sb = new StringBuilder(256);
            sb.Append("profile: ");
            if (r.Generated == 0 && r.Faults == 0)
            {
                // Build 38: "the full profile" (the player's whole profile for each bot); "copies" means only botspawn's copies of the shared read.
                sb.Append("the full profile (").Append(r.CopyReason ?? "no bot reached the fill").Append(')');
                return sb.ToString();
            }
            sb.Append("generated");
            if (r.Generated != bots) sb.Append(" for ").Append(r.Generated.ToString(CultureInfo.InvariantCulture)).Append(" of ").Append(bots.ToString(CultureInfo.InvariantCulture)).Append(" bots");
            sb.Append(" (DefaultProfile.tx ").Append(r.Nodes.ToString(CultureInfo.InvariantCulture)).Append(" nodes; ")
              .Append(r.LastEntries.ToString(CultureInfo.InvariantCulture)).Append(" merc entries, locked until the unlock; ")
              .Append(r.LastGears.ToString(CultureInfo.InvariantCulture)).Append(" gears; 0 owned signatures; the player's summary ").Append(Ms(r.SummaryTicks))
              .Append(r.SummaryCalls > 1 ? " in " + r.SummaryCalls.ToString(CultureInfo.InvariantCulture) + " summaries" : " once").Append(", per bot ").Append(Ms(r.BuildTicks / Math.Max(1, r.Generated + r.Faults))).Append(" to build and ").Append(Ms(r.WriteTicks / Math.Max(1, r.Generated)))
              .Append(" to write on average; variety: skins changed on ").Append(r.SkinsChanged.ToString(CultureInfo.InvariantCulture)).Append(" of ")
              .Append(r.Entries.ToString(CultureInfo.InvariantCulture)).Append(" entries, camos on ").Append(r.CamosChanged.ToString(CultureInfo.InvariantCulture));
            if (weaponVarietyOn) sb.Append(", weapons on ").Append(r.WeaponsChanged.ToString(CultureInfo.InvariantCulture));
            if (!varietyOn) sb.Append(" (" + VarietyKey + " false)");
            sb.Append("; unlock: without the game's build of every merc for ").Append(r.CheapUnlocks.ToString(CultureInfo.InvariantCulture)).Append(" bots, the game's for ")
              .Append(r.GameUnlocks.ToString(CultureInfo.InvariantCulture));
            if (r.WeaponNotOwned > 0) sb.Append(" (").Append(r.WeaponNotOwned.ToString(CultureInfo.InvariantCulture)).Append(" with an equipped weapon not owned)");
            if (!cheapUnlockOn) sb.Append(" (" + CheapUnlockKey + " false)");
            sb.Append("; profiles initialized before InitBotPlayer ").Append(r.InitializedBeforeUnlock.ToString(CultureInfo.InvariantCulture)).Append(" of ")
              .Append(r.UnlockCalls.ToString(CultureInfo.InvariantCulture)).Append(')');
            if (r.Copied > 0) sb.Append("; the full profile for ").Append(r.Copied.ToString(CultureInfo.InvariantCulture)).Append(" (").Append(r.CopyReason ?? "?").Append(')');
            if (r.Faults > 0) sb.Append("; a fault while filling ").Append(r.Faults.ToString(CultureInfo.InvariantCulture)).Append(" (those bots keep DefaultProfile.tx's own values)");
            return sb.ToString();
        }

        private static void LogComponents(Room r, object humanProfile)
        {
            lock (gate)
            {
                if (componentsLogged) return;
                componentsLogged = true;
            }
            var player = new List<string>();
            try
            {
                var components = Read(Read(humanProfile, "GameObject"), "AllComponents") as IEnumerable;
                if (components != null)
                {
                    foreach (object c in components)
                    {
                        if (c != null && player.Count < 64) player.Add(c.GetType().FullName);
                    }
                }
            }
            catch (Exception)
            {
                player.Add("not read");
            }
            Info("bots: loadout components (first room of this session, type names only): DefaultProfile.tx [" + (r.Components ?? "not read") + "] (" +
                 r.Nodes.ToString(CultureInfo.InvariantCulture) + " nodes); the player's profile object [" + string.Join(", ", player.ToArray()) + "] (patch 'botloadout')");
        }

        private static object Read(object target, string name)
        {
            if (target == null) throw new InvalidOperationException("null");
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(target, null);
            }
            throw new InvalidOperationException(target.GetType().Name + "." + name + " not found");
        }

        /// <summary>
        /// A fault inside the fill: one line per session and the session's latch (the copy path from now on). <paramref name="filled"/>:
        /// the bot's profile object already exists (phase 2; it is counted as a fault, not as copied).
        /// </summary>
        private static void Fault(Room r, string what, Exception ex, bool filled)
        {
            Exception e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
            string line = null;
            lock (gate)
            {
                faults++;
                if (r != null && filled)
                {
                    r.Faults++;
                    if (ReferenceEquals(r, room)) generatedRoom = r.Number;
                }
                if (latch == null) latch = e.GetType().Name + " while " + what;
                if (!faultLogged)
                {
                    faultLogged = true;
                    line = "bots: loadout: " + e.GetType().Name + " while " + what + (r != null ? " in CloseRoom " + r.Number.ToString(CultureInfo.InvariantCulture) : "") +
                           ": the later bots of this session get build 35's copy of the player's profile (patch 'botloadout')";
                }
            }
            if (line != null) Info(line);
        }

        /// <summary>"bot loadouts: 2 rooms, generated 14 bots, the full profile 0; ...".</summary>
        public static string Describe()
        {
            lock (gate)
            {
                string settings = GeneratedKey + " " + (generatedOn ? "true" : "false") + ", " + VarietyKey + " " + (varietyOn ? "true" : "false") + ", " +
                                  WeaponVarietyKey + " " + (weaponVarietyOn ? "true" : "false") + ", " + CheapUnlockKey + " " + (cheapUnlockOn ? "true" : "false");
                if (roomsSeen == 0) return "bot loadouts: no bot room yet (or no 'botloadout' patch); " + settings;
                return "bot loadouts: " + roomsSeen.ToString(CultureInfo.InvariantCulture) + (roomsSeen == 1 ? " room, " : " rooms, ") + "generated " +
                       botsGenerated.ToString(CultureInfo.InvariantCulture) + " bots, the full profile " + botsCopied.ToString(CultureInfo.InvariantCulture) +
                       (lastCopyReason != null ? " (last: " + lastCopyReason + ")" : "") + ", faults " + faults.ToString(CultureInfo.InvariantCulture) +
                       (latch != null ? " (copy path for the session)" : "") + "; unlock without the game's build " + cheapUnlocks.ToString(CultureInfo.InvariantCulture) +
                       ", the game's " + gameUnlocks.ToString(CultureInfo.InvariantCulture) + "; " + settings;
            }
        }

        /// <summary>Tests: forget the state, the counters, the bindings and the settings.</summary>
        internal static void Reset()
        {
            lock (gate)
            {
                room = null;
                generatedRoom = 0;
                latch = null;
                componentsLogged = faultLogged = bindFailedLogged = false;
                generated = new ConditionalWeakTable<object, BotRecord>();
                roomsSeen = botsGenerated = botsCopied = cheapUnlocks = gameUnlocks = faults = 0;
                lastCopyReason = null;
                random = new Random(Environment.TickCount);
            }
            pending = null;
            bound = null;
            bindTried = false;
            generatedOn = varietyOn = cheapUnlockOn = true;
            weaponVarietyOn = false;
            Draw = null;
            RoomNumber = null;
        }

        /// <summary>Tests: use these bindings (a fake game) instead of binding the real ones.</summary>
        internal static void UseBindings(Bindings b)
        {
            bound = b;
            bindTried = true;
        }

        private static string Ms(long ticks)
        {
            return (ticks * 1000.0 / Stopwatch.Frequency).ToString("0.0", CultureInfo.InvariantCulture) + " ms";
        }

        private static void Info(string line)
        {
            Action<string> sink = info;
            if (sink == null) return;
            try
            {
                sink(line);
            }
            catch (Exception)
            {
            }
        }

        // =========================================================================================== the game's members

        /// <summary>The helper type patch 'botloadout' adds to Game.dll: the IL entry points and the accessors the host binds.</summary>
        public const string AccessorType = "Game.McvsBotLoadout";

        /// <summary>The accessors <see cref="Bindings"/> binds (patch 'botloadout' emits them in this order; a test checks both lists).</summary>
        internal static readonly string[] AccessorNames =
        {
            "DefaultProfile", "Copy", "DeclaredBase", "DeclaredType", "NodeName", "Context", "Snapshot", "Instantiate",
            "World", "Profile", "TemplateOf", "IsLoaded", "Mercs", "MatchMakingRating", "SetMatchMakingRating", "GentleTrophies", "SetGentleTrophies", "Xp",
            "Divisions", "DivisionTrophies", "SetDivisionTrophies", "League", "LeagueDivisionId", "SetLeagueDivisionId", "Gears", "GearInventory",
            "EntryId", "Locked", "SetLocked", "SetAutoclaim", "MasteryToClaim", "NewSkins", "NewWeapons", "NewAccessories", "NewCamos", "NewMods",
            "WeaponsFragments", "Skins", "Camos", "Weapons", "EquippedSkin", "SetEquippedSkin", "EquippedCamo", "SetEquippedCamo", "EquippedWeapon",
            "SetEquippedWeapon", "GearSlots", "SlotGear",
            "MercSpecs", "SpecId", "SpecDisplayed", "UnlockMerc",
        };

        /// <summary>
        /// The game members the hooks use, as delegates over the typed accessors patch 'botloadout' emits into Game.dll
        /// (<see cref="AccessorType"/>), bound once per process with <c>Delegate.CreateDelegate</c>: the game's trimmed mscorlib on Android
        /// cannot make a generic delegate over the game's types. Three members have no public setter the IL could call and are set by
        /// reflection, once per bot: the profile's <c>Xp</c> (protected setter), and only when DefaultProfile.tx left them null, the
        /// profile's <c>mercs</c> list field and the gears' inventory. The fields are named after the accessors (tests fill them with a
        /// fake game).
        /// </summary>
        internal sealed class Bindings
        {
            public Func<object> DefaultProfile;
            public Func<object, object> Copy, DeclaredBase, NodeName, Context, World, Profile, TemplateOf, Mercs, Divisions, League, Gears, GearInventory,
                                        MasteryToClaim, NewSkins, NewWeapons, NewAccessories, NewCamos, NewMods, WeaponsFragments, Skins, Camos, Weapons, GearSlots;
            public Func<object, string> DeclaredType, EntryId, EquippedSkin, EquippedCamo, EquippedWeapon, SpecId;
            public Func<object, object, object> Snapshot, MercSpecs;
            public Func<object, object, object, object> Instantiate;
            public Func<object, bool> IsLoaded, Locked, SpecDisplayed;
            public Func<object, int> MatchMakingRating, GentleTrophies, Xp, DivisionTrophies, LeagueDivisionId;
            public Action<object, int> SetMatchMakingRating, SetGentleTrophies, SetDivisionTrophies, SetLeagueDivisionId, SetAutoclaim;
            public Action<object, bool> SetLocked;
            public Action<object, string> SetEquippedSkin, SetEquippedCamo, SetEquippedWeapon;
            public Func<object, object, int> SlotGear;
            public Func<object, string, object> UnlockMerc;
            // by reflection (no public setter)
            public Action<object, int> SetXp;
            public Action<object> NewMercsList, NewInventory;

            /// <summary>Binds every accessor of <see cref="AccessorType"/> through <paramref name="resolve"/>; null (and the problems) when one is missing.</summary>
            public static Bindings Create(Func<string, Type> resolve, List<string> problems)
            {
                Type helper = resolve(AccessorType);
                if (helper == null)
                {
                    problems.Add(AccessorType + " not found (no 'botloadout' patch in Game.dll)");
                    return null;
                }
                var b = new Bindings();
                foreach (string name in AccessorNames)
                {
                    FieldInfo field = typeof(Bindings).GetField(name, BindingFlags.Instance | BindingFlags.Public);
                    if (field == null)
                    {
                        problems.Add("Bindings." + name + " missing");
                        continue;
                    }
                    Type[] parameters = Parameters(field.FieldType);
                    MethodInfo m = parameters == null ? null : helper.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, parameters, null);
                    Delegate d = m == null ? null : Delegate.CreateDelegate(field.FieldType, m, false);
                    if (d == null) problems.Add(AccessorType + "." + name + " not found with the signature of " + field.FieldType.Name);
                    else field.SetValue(b, d);
                }
                Type profile = resolve("Game.PlayerProfileComponent"), gears = resolve("Game.GearsComponent");
                PropertyInfo xp = profile == null ? null : profile.GetProperty("Xp", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo setXp = xp == null ? null : xp.GetSetMethod(true);
                if (setXp == null || xp.PropertyType != typeof(int)) problems.Add("PlayerProfileComponent.Xp (int, with a setter) not found");
                else b.SetXp = (o, v) => setXp.Invoke(o, new object[] { v });
                FieldInfo mercs = profile == null ? null : profile.GetField("mercs", BindingFlags.Instance | BindingFlags.NonPublic);
                ConstructorInfo newList = mercs == null ? null : mercs.FieldType.GetConstructor(Type.EmptyTypes);
                if (newList != null) b.NewMercsList = o => mercs.SetValue(o, newList.Invoke(null));
                PropertyInfo inventory = gears == null ? null : gears.GetProperty("GearInventory", BindingFlags.Instance | BindingFlags.Public);
                ConstructorInfo newInventory = inventory == null || !inventory.CanWrite ? null : inventory.PropertyType.GetConstructor(Type.EmptyTypes);
                if (newInventory != null) b.NewInventory = o => inventory.SetValue(o, newInventory.Invoke(null), null);
                return problems.Count == 0 ? b : null;
            }

            /// <summary>The parameter types of an accessor bound as <paramref name="delegateType"/> (no generic reflection: the BCL is trimmed).</summary>
            private static Type[] Parameters(Type delegateType)
            {
                if (delegateType == typeof(Func<object>)) return Type.EmptyTypes;
                if (delegateType == typeof(Func<object, object>) || delegateType == typeof(Func<object, string>) || delegateType == typeof(Func<object, bool>) ||
                    delegateType == typeof(Func<object, int>)) return new[] { typeof(object) };
                if (delegateType == typeof(Func<object, object, object>) || delegateType == typeof(Func<object, object, int>)) return new[] { typeof(object), typeof(object) };
                if (delegateType == typeof(Func<object, object, object, object>)) return new[] { typeof(object), typeof(object), typeof(object) };
                if (delegateType == typeof(Action<object, int>)) return new[] { typeof(object), typeof(int) };
                if (delegateType == typeof(Action<object, bool>)) return new[] { typeof(object), typeof(bool) };
                if (delegateType == typeof(Action<object, string>) || delegateType == typeof(Func<object, string, object>)) return new[] { typeof(object), typeof(string) };
                return null;
            }
        }

        /// <summary>
        /// The bindings, made once from the runtime types of the first object the IL passes (its Game.dll, and the assemblies of
        /// <c>Component</c> and <c>GameObject.Template</c>); null when a member is missing (one log line; every bot is then copied).
        /// </summary>
        private static Bindings Bind(object sample)
        {
            Bindings b = bound;
            if (b != null || bindTried || sample == null) return b;
            string line = null;
            lock (gate)
            {
                if (bound != null || bindTried) return bound;
                bindTried = true;
                var problems = new List<string>();
                try
                {
                    bound = Bindings.Create(RuntimeResolver(sample.GetType().Assembly), problems);
                }
                catch (Exception ex)
                {
                    problems.Add(ex.GetType().Name + ": " + ex.Message);
                    bound = null;
                }
                if (bound == null && !bindFailedLogged)
                {
                    bindFailedLogged = true;
                    line = "bots: loadout: the game's members were not found (" + string.Join("; ", problems.ToArray()) +
                           "): build 35's copy of the player's profile for every bot (patch 'botloadout' inert)";
                }
                b = bound;
            }
            if (line != null) Info(line);
            return b;
        }

        /// <summary>
        /// Type names looked up in Game.dll (the given assembly), then in Gameloft.Engine.dll (<c>Component</c>'s assembly) and
        /// Gameloft.Templates.dll (the assembly of <c>GameObject.Template</c>'s type). Only <c>Assembly.GetType(string)</c> is used.
        /// </summary>
        internal static Func<string, Type> RuntimeResolver(Assembly game)
        {
            Assembly engine = null, templates = null;
            for (Type t = game.GetType("Game.PlayerComponent"); t != null && engine == null; t = t.BaseType)
            {
                if (t.FullName == "Gameloft.Engine.Component") engine = t.Assembly;
            }
            Type gameObject = engine == null ? null : engine.GetType("Gameloft.Engine.GameObject");
            PropertyInfo template = gameObject == null ? null : gameObject.GetProperty("Template", BindingFlags.Instance | BindingFlags.Public);
            if (template != null) templates = template.PropertyType.Assembly;
            return name =>
            {
                Type t = game.GetType(name);
                if (t == null && engine != null) t = engine.GetType(name);
                if (t == null && templates != null) t = templates.GetType(name);
                return t;
            };
        }
    }
}
