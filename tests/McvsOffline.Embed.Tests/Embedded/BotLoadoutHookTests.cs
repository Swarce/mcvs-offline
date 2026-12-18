using System;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using McvsOffline.Patcher.Patches;
using Xunit;
using Xunit.Abstractions;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Patch 'botloadout' (build 36 part 4) on the host side, on a fake game behind the same bindings (RealBotLoadoutPatchTests binds the
    /// real ones on both builds and checks the summary and the fill on real game objects): a room's bots generated, the fill writing into
    /// the existing lists (the Mercs property never assigned), the per-room checks with synthetic trees (a declared base, an oversized
    /// tree, a missing component) and the other reasons for build 35's copy, a fault in either phase (the session's latch, one line), the
    /// cheap unlock against a model of the game's <c>CheatUnlockAllMercs</c>, and the room's part on build 35's CloseRoom line.
    /// </summary>
    [Collection("GameHooks")]
    public class BotLoadoutHookTests : IDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly List<string> lines = new List<string>();
        private int roomNumber = 1;

        public BotLoadoutHookTests(ITestOutputHelper output)
        {
            this.output = output;
            BotLoadoutHooks.Reset();
            BotLoadoutHooks.Configure(l => { lock (lines) lines.Add(l); });
            BotLoadoutHooks.RoomNumber = () => roomNumber;
            BotLoadoutHooks.Draw = n => 0;
        }

        public void Dispose()
        {
            BotLoadoutHooks.Configure(null);
            BotLoadoutHooks.Reset();
            GameDataHooks.BotRoomProfile = null;
            GameDataHooks.BotRoomGenerated = null;
            GameDataHooks.Configure(null);
            GameDataHooks.Reset();
        }

        // ================================================================================== the fake game

        private sealed class Node : IEnumerable
        {
            public string Name, Type;
            public Node Base;
            public readonly List<Node> Children = new List<Node>();

            public Node Copy()
            {
                var n = new Node { Name = Name, Type = Type, Base = Base };
                foreach (Node c in Children) n.Children.Add(c.Copy());
                return n;
            }

            public IEnumerator GetEnumerator() => Children.GetEnumerator();
        }

        private sealed class Slot
        {
            public int GearId = -1;
        }

        private sealed class Gear
        {
            public int Tier;
            public List<int> Stats = new List<int>();
        }

        private sealed class Entry
        {
            public string Id;
            public bool Locked;
            public int Level, Xp, Autoclaim;
            public List<int> MasteryToClaim = new List<int>();
            public List<string> NewSkins = new List<string>(), NewWeapons = new List<string>(), NewAccessories = new List<string>(), NewCamos = new List<string>(),
                                NewMods = new List<string>(), Skins = new List<string>(), Camos = new List<string>(), Weapons = new List<string>();
            public Dictionary<string, int> Fragments = new Dictionary<string, int>();
            public string EquippedSkin = "1", EquippedCamo = "1", EquippedWeapon = "";
            public List<Slot> Slots = new List<Slot>();

            public Entry Clone()
            {
                var e = (Entry)MemberwiseClone();
                e.MasteryToClaim = new List<int>(MasteryToClaim);
                e.NewSkins = new List<string>(NewSkins);
                e.NewWeapons = new List<string>(NewWeapons);
                e.NewAccessories = new List<string>(NewAccessories);
                e.NewCamos = new List<string>(NewCamos);
                e.NewMods = new List<string>(NewMods);
                e.Skins = new List<string>(Skins);
                e.Camos = new List<string>(Camos);
                e.Weapons = new List<string>(Weapons);
                e.Fragments = new Dictionary<string, int>(Fragments);
                e.Slots = Slots.Select(s => new Slot { GearId = s.GearId }).ToList();
                return e;
            }
        }

        private sealed class Divisions
        {
            public int Trophies;
        }

        private sealed class League
        {
            public int Id;
        }

        private sealed class Gears
        {
            public Hashtable Inventory = new Hashtable();
        }

        private sealed class Profile
        {
            public object Template;
            private List<Entry> mercs = new List<Entry>();
            public int MercsAssigned;
            public int Mmr, Gentle, Xp;
            public Divisions Divisions = new Divisions();
            public League League = new League();
            public Gears Gears = new Gears();
            public bool Loaded;

            public List<Entry> Mercs
            {
                get { return mercs; }
                set
                {
                    MercsAssigned++;
                    mercs = value;
                }
            }

            public void NullMercs() => mercs = null;

            public void NewMercs() => mercs = new List<Entry>();
        }

        private sealed class Spec
        {
            public string Id;
            public bool Displayed;
        }

        /// <summary>A snapshot of the converter (never handed out): the fake's "tree" of an entry or a gear.</summary>
        private sealed class Snap
        {
            public object Value;
        }

        private sealed class Game
        {
            public Node DefaultProfile = Tree("PlayerProfileComponent", "LeagueComponent", "DivisionsComponent", "GearsComponent");
            public List<Spec> Specs = new List<Spec>();
            public int Instantiations;
            public Func<int, bool> FailInstantiate = n => false;

            public static Node Tree(params string[] components)
            {
                var root = new Node { Name = "root" };
                var def = new Node { Name = "$default" };
                root.Children.Add(def);
                foreach (string c in components) def.Children.Add(new Node { Name = "/" + c.Replace("Component", ""), Type = "Game." + c });
                def.Children[0].Children.Add(new Node { Name = "MatchMakingRating" });
                return root;
            }

            public BotLoadoutHooks.Bindings Bindings()
            {
                var b = new BotLoadoutHooks.Bindings();
                b.DefaultProfile = () => DefaultProfile;
                b.Copy = n => ((Node)n).Copy();
                b.DeclaredBase = n => ((Node)n).Base;
                b.DeclaredType = n => ((Node)n).Type;
                b.NodeName = n => ((Node)n).Name;
                b.Context = w => "context";
                b.Snapshot = (o, c) => new Snap { Value = o is Entry e ? (object)e.Clone() : new Gear { Tier = ((Gear)o).Tier, Stats = new List<int>(((Gear)o).Stats) } };
                b.Instantiate = (n, t, c) =>
                {
                    if (FailInstantiate(++Instantiations)) throw new InvalidOperationException("converter");
                    object v = ((Snap)n).Value;
                    return v is Entry e ? (object)e.Clone() : new Gear { Tier = ((Gear)v).Tier, Stats = new List<int>(((Gear)v).Stats) };
                };
                b.World = o => "world";
                b.Profile = o => null;
                b.TemplateOf = p => ((Profile)p).Template;
                b.IsLoaded = p => ((Profile)p).Loaded;
                b.Mercs = p => ((Profile)p).Mercs;
                b.MatchMakingRating = p => ((Profile)p).Mmr;
                b.SetMatchMakingRating = (p, v) => ((Profile)p).Mmr = v;
                b.GentleTrophies = p => ((Profile)p).Gentle;
                b.SetGentleTrophies = (p, v) => ((Profile)p).Gentle = v;
                b.Xp = p => ((Profile)p).Xp;
                b.SetXp = (p, v) => ((Profile)p).Xp = v;
                b.Divisions = p => ((Profile)p).Divisions;
                b.DivisionTrophies = d => ((Divisions)d).Trophies;
                b.SetDivisionTrophies = (d, v) => ((Divisions)d).Trophies = v;
                b.League = p => ((Profile)p).League;
                b.LeagueDivisionId = l => ((League)l).Id;
                b.SetLeagueDivisionId = (l, v) => ((League)l).Id = v;
                b.Gears = p => ((Profile)p).Gears;
                b.GearInventory = g => ((Gears)g).Inventory;
                b.EntryId = e => ((Entry)e).Id;
                b.Locked = e => ((Entry)e).Locked;
                b.SetLocked = (e, v) => ((Entry)e).Locked = v;
                b.SetAutoclaim = (e, v) => ((Entry)e).Autoclaim = v;
                b.MasteryToClaim = e => ((Entry)e).MasteryToClaim;
                b.NewSkins = e => ((Entry)e).NewSkins;
                b.NewWeapons = e => ((Entry)e).NewWeapons;
                b.NewAccessories = e => ((Entry)e).NewAccessories;
                b.NewCamos = e => ((Entry)e).NewCamos;
                b.NewMods = e => ((Entry)e).NewMods;
                b.WeaponsFragments = e => ((Entry)e).Fragments;
                b.Skins = e => ((Entry)e).Skins;
                b.Camos = e => ((Entry)e).Camos;
                b.Weapons = e => ((Entry)e).Weapons;
                b.EquippedSkin = e => ((Entry)e).EquippedSkin;
                b.SetEquippedSkin = (e, v) => ((Entry)e).EquippedSkin = v;
                b.EquippedCamo = e => ((Entry)e).EquippedCamo;
                b.SetEquippedCamo = (e, v) => ((Entry)e).EquippedCamo = v;
                b.EquippedWeapon = e => ((Entry)e).EquippedWeapon;
                b.SetEquippedWeapon = (e, v) => ((Entry)e).EquippedWeapon = v;
                b.GearSlots = e => ((Entry)e).Slots;
                b.SlotGear = (s, inv) => ((Hashtable)inv).ContainsKey(((Slot)s).GearId) ? ((Slot)s).GearId : -1;
                b.MercSpecs = (w, p) => Specs;
                b.SpecId = s => ((Spec)s).Id;
                b.SpecDisplayed = s => ((Spec)s).Displayed;
                b.UnlockMerc = (p, id) =>
                {
                    Entry e = ((Profile)p).Mercs.FirstOrDefault(x => x.Id == id);
                    if (e != null) e.Locked = false;
                    return e;
                };
                b.NewMercsList = p => ((Profile)p).NewMercs();
                b.NewInventory = g => ((Gears)g).Inventory = new Hashtable();
                return b;
            }
        }

        private static Profile Player()
        {
            var p = new Profile { Mmr = 1800, Gentle = 2400, Xp = 98765, Loaded = true };
            p.Divisions.Trophies = 321;
            p.League.Id = 7;
            p.Gears.Inventory[11] = new Gear { Tier = 3, Stats = { 2, 6 } };
            p.Gears.Inventory[12] = new Gear { Tier = 4, Stats = { 1, 5 } };
            p.Gears.Inventory[13] = new Gear { Tier = 1 };
            foreach (string id in new[] { "1", "0", "4", "9" })
            {
                var e = new Entry
                {
                    Id = id, Locked = id == "9", Level = 10, Xp = 5000, Autoclaim = 6, MasteryToClaim = { 3 }, NewSkins = { "5" }, Skins = { "1", "5", "8" },
                    Camos = { "1", "2" }, Weapons = { id + "1", id + "2", id + "1" }, EquippedWeapon = id + "2", EquippedSkin = "5", Fragments = { ["x"] = 2 },
                };
                for (int s = 0; s < 6; s++) e.Slots.Add(new Slot { GearId = id == "1" && s < 2 ? 11 + s : -1 });
                p.Mercs.Add(e);
            }
            return p;
        }

        /// <summary>A bot: L1 (the template), the game's AddGameObject (here: the profile object keeps it), L2; true when generated.</summary>
        private static bool SpawnBot(Profile human, out Profile bot)
        {
            object template = BotLoadoutHooks.BotLoadoutTemplate("multiplayer", human);
            bot = new Profile { Template = template ?? new object() };
            bot.Mercs.Add(new Entry { Id = "1", Locked = false });   // DefaultProfile.tx's own entry
            bot.Gears.Inventory[1] = new Gear { Tier = 1 };
            return template != null && BotLoadoutHooks.BotLoadoutFill("world", bot, "human");
        }

        private string RoomPart() => BotLoadoutHooks.RoomProfilePart(roomNumber);

        // ================================================================================== generated

        [Fact]
        public void ARoomsBotsAreGeneratedFromDefaultProfileAndThePlayersEntriesWithoutSharingAnything()
        {
            var game = new Game();
            BotLoadoutHooks.UseBindings(game.Bindings());
            BotLoadoutHooks.ConfigureBotLoadout(true, true, false, true);
            Profile human = Player();
            var bots = new List<Profile>();
            for (int i = 0; i < 7; i++)
            {
                Assert.True(SpawnBot(human, out Profile bot));
                bots.Add(bot);
            }
            foreach (Profile bot in bots)
            {
                Assert.Equal(0, bot.MercsAssigned);                           // the Mercs property is never assigned
                Assert.Equal(new[] { "1", "0", "4", "9" }, bot.Mercs.Select(e => e.Id));   // DefaultProfile's own entry replaced
                Assert.Equal(new[] { true, false, true, true }, bot.Mercs.Select(e => e.Locked));
                Assert.All(bot.Mercs, e =>
                {
                    Assert.Equal(0, e.Autoclaim);
                    Assert.Empty(e.MasteryToClaim);
                    Assert.Empty(e.NewSkins);
                    Assert.Empty(e.Fragments);
                    Assert.Equal(new[] { e.Id + "1", e.Id + "2" }, e.Weapons);
                    Assert.Equal(e.Id + "2", e.EquippedWeapon);              // weapon variety off
                    Assert.Equal("1", e.EquippedSkin);                         // the draw: the first owned skin
                    Assert.Equal(10, e.Level);
                    Assert.Equal(5000, e.Xp);
                    Assert.DoesNotContain(human.Mercs, h => ReferenceEquals(h, e) || ReferenceEquals(h.Skins, e.Skins) || ReferenceEquals(h.Slots, e.Slots));
                });
                Assert.Equal(new[] { 11, 12 }, bot.Gears.Inventory.Keys.Cast<int>().OrderBy(k => k));   // only the gears a slot uses; DefaultProfile's gone
                Assert.Equal(3, ((Gear)bot.Gears.Inventory[11]).Tier);
                Assert.NotSame(human.Gears.Inventory[11], bot.Gears.Inventory[11]);
                Assert.Equal(11, bot.Mercs[0].Slots[0].GearId);
                Assert.Equal((1800, 2400, 98765, 321, 7), (bot.Mmr, bot.Gentle, bot.Xp, bot.Divisions.Trophies, bot.League.Id));
            }
            Assert.NotSame(bots[0].Mercs[0], bots[1].Mercs[0]);
            Assert.NotSame(bots[0].Gears.Inventory[11], bots[1].Gears.Inventory[11]);
            // The player's objects are untouched.
            Assert.Equal(6, human.Mercs[0].Autoclaim);
            Assert.Equal(3, human.Mercs[0].Weapons.Count);
            Assert.False(human.Mercs[0].Locked);
            // The summary was taken once per room: 4 entries + 2 gears per bot instantiated, none for the summary.
            Assert.Equal(7 * 6, game.Instantiations);

            string part = RoomPart();
            output.WriteLine(part);
            Assert.StartsWith("profile: generated (DefaultProfile.tx ", part);
            Assert.Contains("4 merc entries, locked until the unlock; 2 gears; 0 owned signatures", part);
            Assert.Contains("variety: skins changed on 28 of 28 entries, camos on 0", part);   // the draw: the first owned skin "1" (equipped "5"), camo "1" (equipped "1")
            Assert.DoesNotContain("the full profile", part);
            Assert.Null(RoomPart());   // the room is forgotten
            Assert.Contains("generated 7 bots, the full profile 0", BotLoadoutHooks.Describe());
            Assert.Single(lines, l => l.StartsWith("bots: loadout components (first room of this session, type names only): DefaultProfile.tx [/PlayerProfile Game.PlayerProfileComponent, "));
        }

        [Fact]
        public void OutsideARoomOrWithTheSwitchOffBuild35sPathIsTaken()
        {
            var game = new Game();
            BotLoadoutHooks.UseBindings(game.Bindings());
            roomNumber = 0;
            Assert.False(SpawnBot(Player(), out Profile bot));
            Assert.Equal(1, bot.Mercs.Count);
            Assert.Null(RoomPart());
            roomNumber = 2;
            BotLoadoutHooks.ConfigureBotLoadout(false, true, false, true);
            Assert.False(SpawnBot(Player(), out bot));
            Assert.Equal("profile: the full profile (embedded.bots.generatedProfile false)", RoomPart());
            Assert.Equal(0, game.Instantiations);
        }

        public static TheoryData<string, string> Refusals() => new TheoryData<string, string>
        {
            { "base", "the full profile (DefaultProfile.tx has a declared base (@base))" },
            { "large", "the full profile (DefaultProfile.tx has more than 20000 nodes (a full profile?))" },
            { "nogears", "the full profile (DefaultProfile.tx declares no GearsComponent (gear bonuses would be lost))" },
            { "noleague", "the full profile (DefaultProfile.tx declares no LeagueComponent)" },
            { "nodefault", "the full profile (DefaultProfile.tx was not found)" },
            { "playernogears", "the full profile (the player's profile object has no GearsComponent)" },
            { "playernomercs", "the full profile (the player's profile has no merc entries)" },
            { "noplayer", "the full profile (no player profile (the game's DefaultProfile bot))" },
            { "checkthrows", "the full profile (DefaultProfile.tx could not be checked (InvalidOperationException))" },
        };

        /// <summary>The per-room checks with synthetic trees, and the player's side: any failed check is build 35's copy for the room, with the reason.</summary>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void AFailedCheckGivesTheRoomBuild35sCopyWithTheReason(string what, string expected)
        {
            var game = new Game();
            Profile human = Player();
            switch (what)
            {
                case "base": game.DefaultProfile.Children[0].Children[1].Base = new Node { Name = "base" }; break;
                case "large":
                    for (int i = 0; i < BotLoadoutHooks.NodeBound; i++) game.DefaultProfile.Children[0].Children[0].Children.Add(new Node { Name = "n" });
                    break;
                case "nogears": game.DefaultProfile = Game.Tree("PlayerProfileComponent", "LeagueComponent", "DivisionsComponent"); break;
                case "noleague": game.DefaultProfile = Game.Tree("PlayerProfileComponent", "DivisionsComponent", "GearsComponent"); break;
                case "nodefault": game.DefaultProfile = null; break;
                case "playernogears": human.Gears = null; break;
                case "playernomercs": human.Mercs.Clear(); break;
                case "noplayer": human = null; break;
            }
            BotLoadoutHooks.Bindings bindings = game.Bindings();
            // A check that throws fails closed: every bot of the room is copied and counted, none generated from an unchecked template.
            if (what == "checkthrows") bindings.DeclaredBase = n => throw new InvalidOperationException("base");
            BotLoadoutHooks.UseBindings(bindings);
            for (int i = 0; i < 3; i++) Assert.False(SpawnBot(human, out Profile bot));
            string part = RoomPart();
            output.WriteLine(part);
            Assert.Equal("profile: " + expected, part);
            Assert.Equal(0, game.Instantiations);
            Assert.Contains("the full profile 3", BotLoadoutHooks.Describe());
        }

        [Fact]
        public void ComponentNamesMatchWithOrWithoutNamespaceOrAssembly()
        {
            Assert.True(BotLoadoutHooks.IsComponent("/Gears Game.GearsComponent", "GearsComponent"));
            Assert.True(BotLoadoutHooks.IsComponent("/Gears Game.GearsComponent, Game", "GearsComponent"));
            Assert.True(BotLoadoutHooks.IsComponent("/Gears GearsComponent", "GearsComponent"));
            Assert.False(BotLoadoutHooks.IsComponent("/Gears Game.MyGearsComponent", "GearsComponent"));
            Assert.False(BotLoadoutHooks.IsComponent("/Gears ?", "GearsComponent"));
        }

        // ================================================================================== faults

        [Fact]
        public void AFaultWhileBuildingCopiesThatBotAndLatchesTheSession()
        {
            var game = new Game { FailInstantiate = n => n == 8 };   // the second bot's second entry
            BotLoadoutHooks.UseBindings(game.Bindings());
            Profile human = Player();
            Assert.True(SpawnBot(human, out _));
            Assert.False(SpawnBot(human, out Profile second));
            Assert.Equal(1, second.Mercs.Count);   // nothing of it was written
            Assert.False(SpawnBot(human, out _));  // the latch
            string part = RoomPart();
            output.WriteLine(part);
            Assert.StartsWith("profile: generated for 1 of 3 bots (", part);
            Assert.Contains("; the full profile for 2 (a fault while building a bot's entries)", part);
            Assert.Single(lines, l => l.StartsWith("bots: loadout: InvalidOperationException while building a bot's merc entries and gears"));
            roomNumber = 2;
            Assert.False(SpawnBot(human, out _));
            Assert.Equal("profile: the full profile (a fault earlier this session (InvalidOperationException while building a bot's merc entries and gears (that bot got build 35's copy)))", RoomPart());
        }

        [Fact]
        public void AFaultWhileFillingRunsTheGamesSignaturesAndLatchesTheSession()
        {
            var game = new Game();
            BotLoadoutHooks.Bindings b = game.Bindings();
            b.SetXp = (p, v) => throw new InvalidOperationException("xp");
            BotLoadoutHooks.UseBindings(b);
            Profile human = Player();
            Assert.False(SpawnBot(human, out Profile bot));   // false: the game's AllSignatures runs
            Assert.False(SpawnBot(human, out _));             // the latch: copied
            string part = RoomPart();
            output.WriteLine(part);
            Assert.Contains("; the full profile for 1 (a fault earlier this session", part);
            Assert.Contains("; a fault while filling 1 (those bots keep DefaultProfile.tx's own values)", part);
            Assert.Single(lines, l => l.Contains("while filling a generated profile"));
            Assert.Contains("faults 1 (copy path for the session)", BotLoadoutHooks.Describe());
        }

        [Fact]
        public void AMissingComponentOnTheBotIsAFaultBeforeAnythingIsWritten()
        {
            var game = new Game();
            BotLoadoutHooks.UseBindings(game.Bindings());
            Profile human = Player();
            object template = BotLoadoutHooks.BotLoadoutTemplate("multiplayer", human);
            var bot = new Profile { Template = template, Gears = null };
            bot.Mercs.Add(new Entry { Id = "1" });
            Assert.False(BotLoadoutHooks.BotLoadoutFill("world", bot, "human"));
            Assert.Single(bot.Mercs);
            Assert.Equal(0, bot.Mmr);
            // Another profile object than the generated template's: a fault too.
            BotLoadoutHooks.Reset();
            BotLoadoutHooks.RoomNumber = () => roomNumber;
            BotLoadoutHooks.UseBindings(game.Bindings());
            BotLoadoutHooks.BotLoadoutTemplate("multiplayer", human);
            Assert.False(BotLoadoutHooks.BotLoadoutFill("world", new Profile { Template = new object() }, "human"));
            // No pending bot (L1 gave build 35's path): the game's AllSignatures.
            Assert.False(BotLoadoutHooks.BotLoadoutFill("world", new Profile(), "human"));
        }

        [Fact]
        public void ANullMercsListIsSetByItsFieldNeverByTheProperty()
        {
            var game = new Game();
            BotLoadoutHooks.UseBindings(game.Bindings());
            Profile human = Player();
            object template = BotLoadoutHooks.BotLoadoutTemplate("multiplayer", human);
            var bot = new Profile { Template = template };
            bot.NullMercs();
            Assert.True(BotLoadoutHooks.BotLoadoutFill("world", bot, "human"));
            Assert.Equal(4, bot.Mercs.Count);
            Assert.Equal(0, bot.MercsAssigned);
        }

        // ================================================================================== L3

        /// <summary>The game's <c>CheatUnlockAllMercs</c> on the merc entries (what it does to them; the build of each merc is left out).</summary>
        private static int GameUnlock(List<Spec> specs, List<Entry> mercs)
        {
            int count = 0;
            foreach (Spec spec in specs)
            {
                if (spec.Id == "0") continue;
                Entry e = mercs.FirstOrDefault(x => x.Id == spec.Id);
                bool locked = e == null || e.Locked;   // GetBuiltMerc of a missing entry is a locked base merc
                if (locked && spec.Displayed)
                {
                    if (e != null) e.Locked = false;
                    count++;
                }
            }
            return count;
        }

        [Fact]
        public void TheCheapUnlockLeavesTheEntriesAsTheGamesUnlockDoes()
        {
            var game = new Game();
            BotLoadoutHooks.Bindings b = game.Bindings();
            var random = new Random(36);
            for (int round = 0; round < 500; round++)
            {
                var specs = new List<Spec>();
                var a = new List<Entry>();
                for (int i = 0; i < random.Next(0, 25); i++)
                {
                    string id = random.Next(0, 30).ToString();
                    specs.Add(new Spec { Id = id, Displayed = random.Next(3) != 0 });
                    if (random.Next(4) != 0) a.Add(new Entry { Id = id, Locked = random.Next(2) == 0 });
                }
                if (random.Next(2) == 0) a.Add(new Entry { Id = "0", Locked = true });
                List<Entry> c = a.Select(e => e.Clone()).ToList();
                var owned = a.Select(e => e.Id).Distinct().ToDictionary(id => id, id => true);
                var profile = new Profile();
                foreach (Entry e in c) profile.Mercs.Add(e);
                int cheap = BotLoadoutHooks.CheapUnlock(b, specs, profile.Mercs, owned, profile);
                int expected = GameUnlock(specs, a);
                Assert.Equal(expected, cheap);
                Assert.Equal(a.Select(e => e.Id + ":" + e.Locked), c.Select(e => e.Id + ":" + e.Locked));
            }
        }

        [Fact]
        public void TheGamesUnlockRunsForAnotherProfileTheSwitchOffOrAWeaponNotOwned()
        {
            var game = new Game { Specs = { new Spec { Id = "1", Displayed = true }, new Spec { Id = "4", Displayed = true }, new Spec { Id = "9", Displayed = false } } };
            BotLoadoutHooks.UseBindings(game.Bindings());
            Profile human = Player();
            Assert.True(SpawnBot(human, out Profile bot));
            bot.Loaded = false;
            Assert.Equal(-1, BotLoadoutHooks.BotLoadoutUnlock("world", new Profile()));   // not a generated profile
            Assert.Equal(2, BotLoadoutHooks.BotLoadoutUnlock("world", bot));
            Assert.Equal(new[] { false, false, false, true }, bot.Mercs.Select(e => e.Locked));   // 1 and 4 opened; "0" kept the player's (open); the hidden 9 stays locked
            Assert.True(SpawnBot(human, out Profile notOwned));
            notOwned.Mercs[2].EquippedWeapon = "x";   // not what the fill recorded: the record decides
            Assert.Equal(2, BotLoadoutHooks.BotLoadoutUnlock("world", notOwned));
            human.Mercs[2].EquippedWeapon = "not owned";
            roomNumber = 2;
            Assert.True(SpawnBot(human, out Profile third));
            Assert.Equal(-1, BotLoadoutHooks.BotLoadoutUnlock("world", third));
            BotLoadoutHooks.ConfigureBotLoadout(true, true, false, false);
            Assert.True(SpawnBot(human, out Profile fourth));
            fourth.Loaded = true;
            Assert.Equal(-1, BotLoadoutHooks.BotLoadoutUnlock("world", fourth));
            string part = RoomPart();
            output.WriteLine(part);
            Assert.Contains("unlock: without the game's build of every merc for 0 bots, the game's for 2 (1 with an equipped weapon not owned) (embedded.bots.cheapUnlock false)", part);
            Assert.Contains("profiles initialized before InitBotPlayer 1 of 2", part);
        }

        // ================================================================================== the CloseRoom line

        [Fact]
        public void TheRoomsPartGoesOnBuild35sCloseRoomLine()
        {
            var roomLines = new List<string>();
            GameDataHooks.Reset();
            GameDataHooks.Configure(l => { lock (roomLines) roomLines.Add(l); });
            GameDataHooks.BotRoomProfile = BotLoadoutHooks.RoomProfilePart;
            BotLoadoutHooks.RoomNumber = () => GameDataHooks.BotRoomNumber;
            var game = new Game();
            BotLoadoutHooks.UseBindings(game.Bindings());
            Assert.Equal(0, GameDataHooks.BotRoomNumber);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkRoomBegin);
            Assert.Equal(1, GameDataHooks.BotRoomNumber);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkLoop);
            for (int i = 0; i < 2; i++)
            {
                GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkBotBegin);
                GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkTemplate);
                Assert.True(SpawnBot(Player(), out _));
                GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkBotEnd);
            }
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkBalance);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkRoomEnd);
            Assert.Equal(0, GameDataHooks.BotRoomNumber);
            string line = roomLines.Single(l => l.StartsWith("bots: CloseRoom 1 "));
            output.WriteLine(line);
            // Build 37: the template part says what replaced the read (the owner's build-36 log listed three alternatives).
            Assert.Contains("profile template: replaced by the generated profile (2 calls, patch 'botloadout'; no read of the player's profile text)", line);
            Assert.DoesNotContain("GetProfileTemplate's own work", line);
            Assert.Contains(" in 2 summaries, per bot ", line);   // each bot here has its own player profile object: two summaries, not "once"
            Assert.Contains("; profile: generated (DefaultProfile.tx ", line);
            Assert.EndsWith(") (patch 'botloadout') (patch 'botspawn')", line);
            // A room the patch saw no bot of: nothing added.
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkRoomBegin);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkRoomEnd);
            Assert.DoesNotContain("botloadout", roomLines.Single(l => l.StartsWith("bots: CloseRoom 2 ")));
        }

        /// <summary>
        /// Build 37 review: a slow bot's line, written during the room, names the generated profile too (it fell back to "the profile
        /// template call (no read seen ...)" because the room's answer comes only at its end).
        /// </summary>
        [Fact]
        public void ASlowBotsLineNamesTheGeneratedProfile()
        {
            var roomLines = new List<string>();
            GameDataHooks.Reset();
            GameDataHooks.Configure(l => { lock (roomLines) roomLines.Add(l); });
            GameDataHooks.BotRoomProfile = BotLoadoutHooks.RoomProfilePart;
            GameDataHooks.BotRoomGenerated = BotLoadoutHooks.RoomGenerated;
            GameDataHooks.SlowBotThresholdMs = 0;   // every bot gets its line
            BotLoadoutHooks.RoomNumber = () => GameDataHooks.BotRoomNumber;
            var game = new Game();
            BotLoadoutHooks.UseBindings(game.Bindings());
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkRoomBegin);
            Assert.False(BotLoadoutHooks.RoomGenerated(GameDataHooks.BotRoomNumber));
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkLoop);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkBotBegin);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkTemplate);
            System.Threading.Thread.Sleep(5);       // the template phase shows on the bot's line from 1 ms on
            Assert.True(SpawnBot(Player(), out _));
            Assert.True(BotLoadoutHooks.RoomGenerated(GameDataHooks.BotRoomNumber));
            Assert.False(BotLoadoutHooks.RoomGenerated(GameDataHooks.BotRoomNumber + 1));
            // Build 38 review: the watchdog's snapshot asks this while the game thread may hold the hooks' lock (the bind): no wait.
            var gate = typeof(BotLoadoutHooks).GetField("gate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
            using (var held = new System.Threading.ManualResetEventSlim(false))
            using (var release = new System.Threading.ManualResetEventSlim(false))
            {
                var holder = new System.Threading.Thread(() => { lock (gate) { held.Set(); release.Wait(); } });
                holder.Start();
                Assert.True(held.Wait(5000));
                bool answer = false;
                int roomNumber = GameDataHooks.BotRoomNumber;   // the spawn thread's room (asked here, on that thread)
                var asker = new System.Threading.Thread(() => answer = BotLoadoutHooks.RoomGenerated(roomNumber));
                asker.Start();
                bool returned = asker.Join(2000);
                release.Set();
                holder.Join();
                asker.Join();
                Assert.True(returned, "RoomGenerated waited for the hooks' lock");
                Assert.True(answer);
            }
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkBotEnd);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkBalance);
            GameDataHooks.BotSpawnMark(BotSpawnPatch.MarkRoomEnd);
            string slow;
            lock (roomLines) slow = roomLines.Single(l => l.StartsWith("bots: CloseRoom 1, bot 1 took "));
            output.WriteLine(slow);
            Assert.Contains("the generated profile (patch 'botloadout': the player's summary and each bot's build)", slow);
            Assert.DoesNotContain("no read seen", slow);
            string line;
            lock (roomLines) line = roomLines.Single(l => l.StartsWith("bots: CloseRoom 1 "));
            Assert.Contains("; profile: generated (DefaultProfile.tx ", line);   // asking during the room did not take the room's part
        }

        /// <summary>Build 37: the summary time is the sum of every Summarize call of the room; more than one is said so (it read "once").</summary>
        [Fact]
        public void TheRoomLineSaysHowManySummariesItsTimeCovers()
        {
            var one = new BotLoadoutHooks.Room { Generated = 2, SummaryCalls = 1, SummaryTicks = Stopwatch.Frequency / 2 };
            Assert.Contains("the player's summary 500.0 ms once, per bot ", BotLoadoutHooks.Describe(one));
            var two = new BotLoadoutHooks.Room { Generated = 2, SummaryCalls = 2, SummaryTicks = Stopwatch.Frequency / 2 };
            Assert.Contains("the player's summary 500.0 ms in 2 summaries, per bot ", BotLoadoutHooks.Describe(two));
        }

        [Fact]
        public void TheHostAndThePatchAgree()
        {
            Assert.Equal(BotLoadoutPatch.AccessorNames, BotLoadoutHooks.AccessorNames);
            Assert.Equal(BotLoadoutPatch.HelperNamespace + "." + BotLoadoutPatch.HelperType, BotLoadoutHooks.AccessorType);
            Assert.Equal(BotLoadoutPatch.HooksType, typeof(BotLoadoutHooks).FullName);
            foreach (string hook in new[] { BotLoadoutPatch.TemplateHook, BotLoadoutPatch.FillHook, BotLoadoutPatch.UnlockHook })
                Assert.NotNull(typeof(BotLoadoutHooks).GetMethod(hook));
            Assert.Equal(McvsOffline.Server.Services.Admin.SettingsSchema.BotGeneratedProfileKey, BotLoadoutHooks.GeneratedKey);
            Assert.Equal(McvsOffline.Server.Services.Admin.SettingsSchema.BotLoadoutVarietyKey, BotLoadoutHooks.VarietyKey);
            Assert.Equal(McvsOffline.Server.Services.Admin.SettingsSchema.BotWeaponVarietyKey, BotLoadoutHooks.WeaponVarietyKey);
            Assert.Equal(McvsOffline.Server.Services.Admin.SettingsSchema.BotCheapUnlockKey, BotLoadoutHooks.CheapUnlockKey);
        }
    }
}
