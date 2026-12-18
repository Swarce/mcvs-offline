using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using McvsOffline.Embed.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Patch 'botmercs' (build 36 part 1) on the host side: the pure order (<see cref="BotMercHooks.Arrange"/>: a permutation, never
    /// empty, distinct operators while the pool is large enough, the short-pool order), the duplicate budget (at most one per match;
    /// the rate over 10,000 simulated matches with a model of the game's class cap, <c>findFirstGoodMercId</c>), a simulated PreBattle
    /// where the bots re-pick in turn, M2's re-pick only while dead and at most once per death (no churn), and the three entry points
    /// on look-alike game objects (the same type and member names the real Game.dll has; RealBotMercsContractTests checks those on
    /// both builds): the array re-ordered in place, the switch off, another World, the cooldown swap, the operators line.
    /// </summary>
    [Collection("GameHooks")]
    public class BotMercHookTests : IDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly List<string> lines = new List<string>();

        public BotMercHookTests(ITestOutputHelper output)
        {
            this.output = output;
            BotMercHooks.Reset();
            BotMercHooks.Configure(l => { lock (lines) lines.Add(l); });
            BotMercHooks.ConfigureBotMercs(true, true, BotMercHooks.DefaultDuplicateChance, false);   // the data line has its own test
        }

        public void Dispose()
        {
            BotMercHooks.Configure(null);
            BotMercHooks.Reset();
        }

        // ================================================================================== the pure order

        private static BotMercHooks.UseTable Use(params (int merc, bool same, bool bot)[] uses)
        {
            var t = new BotMercHooks.UseTable();
            foreach (var u in uses) t.Add(u.merc, u.same, u.bot);
            return t;
        }

        private static int[] Arranged(int[] pool, int own, BotMercHooks.UseTable use, bool[] cooldown = null, int duplicate = 0)
        {
            int[] copy = (int[])pool.Clone();
            bool[] c = cooldown == null ? null : (bool[])cooldown.Clone();
            BotMercHooks.Arrange(copy, own, use, c, duplicate, new int[copy.Length]);
            return copy;
        }

        /// <summary>
        /// Build 37: the data line's DefaultProfile.tx parts. The owner's build-36 log listed the four components with bare type names
        /// ("/Profile PlayerProfileComponent") and the line still said "profile no, League no, Divisions no, Gears no".
        /// </summary>
        [Fact]
        public void TheDataLineFindsComponentsWithBareOrFullTypeNames()
        {
            var bare = new List<string> { "/Profile PlayerProfileComponent", "/League LeagueComponent", "/Gears GearsComponent", "/Divisions DivisionsComponent" };
            foreach (string type in new[] { "PlayerProfileComponent", "LeagueComponent", "GearsComponent", "DivisionsComponent" })
                Assert.True(BotMercHooks.HasComponent(bare, type), type);
            var full = new List<string> { "/P Game.PlayerProfileComponent", "/L Game.LeagueComponent, Game", "/X ?" };
            Assert.True(BotMercHooks.HasComponent(full, "PlayerProfileComponent"));
            Assert.True(BotMercHooks.HasComponent(full, "LeagueComponent"));
            Assert.False(BotMercHooks.HasComponent(full, "GearsComponent"));
            // A longer name that only ends with the letters is not the component.
            Assert.False(BotMercHooks.HasComponent(new List<string> { "/G MyGearsComponent", "/D Game.OldDivisionsComponent" }, "GearsComponent"));
            Assert.False(BotMercHooks.HasComponent(new List<string> { "/D Game.OldDivisionsComponent" }, "DivisionsComponent"));
            Assert.False(BotMercHooks.HasComponent(new List<string>(), "LeagueComponent"));
        }

        [Fact]
        public void TheOrderIsAPermutationOfTheGamesArrayForAnyInput()
        {
            var random = new Random(36);
            for (int round = 0; round < 2000; round++)
            {
                int n = random.Next(0, 26);
                int[] pool = Enumerable.Range(0, n).Select(_ => random.Next(1, 30)).ToArray();   // repeats allowed: still a permutation
                var use = new BotMercHooks.UseTable();
                for (int k = random.Next(0, 9); k > 0; k--) use.Add(random.Next(1, 30), random.Next(2) == 0, random.Next(2) == 0);
                bool[] cooldown = pool.Select(_ => random.Next(5) == 0).ToArray();
                int[] arranged = Arranged(pool, n == 0 ? 0 : pool[random.Next(n)], use, cooldown, random.Next(3) == 0 && n > 0 ? pool[0] : 0);
                Assert.Equal(pool.OrderBy(x => x), arranged.OrderBy(x => x));
                Assert.Equal(n, arranged.Length);
            }
        }

        [Fact]
        public void FreeMercsComeFirstThenOtherTeamThenOwnTeamLeastUsedAndCooldownLast()
        {
            int[] pool = { 1, 2, 3, 4, 5, 6, 7 };
            var use = Use((1, true, true), (1, true, true), (2, true, true), (3, false, true), (3, false, false), (4, false, true));
            bool[] cooldown = { false, false, false, false, false, true, false };   // 6 on the bot's own cooldown
            int[] arranged = Arranged(pool, 7, use, cooldown);
            // own (7) free first, then 5 (free), then 4 (other team once), 3 (other team twice), 2 (own team once), 1 (own team twice), 6 (cooldown)
            Assert.Equal(new[] { 7, 5, 4, 3, 2, 1, 6 }, arranged);
            // Equal keys keep the game's shuffled order.
            Assert.Equal(new[] { 9, 3, 5, 1 }, Arranged(new[] { 9, 3, 5, 1 }, 0, Use()));
            // The budgeted duplicate goes first, unless it is on cooldown.
            Assert.Equal(2, Arranged(pool, 7, use, cooldown, 2)[0]);
            Assert.Equal(7, Arranged(pool, 7, use, new[] { false, true, false, false, false, false, false }, 2)[0]);
        }

        [Fact]
        public void AShortPoolDegradesToTheLeastUsedAndIsNeverEmpty()
        {
            // Two mercs for eight players: both used; the one used only by the other team first, then the least used in the team.
            int[] pool = { 3, 8 };
            Assert.Equal(new[] { 8, 3 }, Arranged(pool, 0, Use((3, true, true), (8, false, true), (8, false, true))));
            Assert.Equal(new[] { 8, 3 }, Arranged(pool, 0, Use((3, true, true), (3, true, true), (8, true, true))));
            Assert.Equal(new[] { 3 }, Arranged(new[] { 3 }, 0, Use((3, true, true))));
            Assert.Empty(Arranged(new int[0], 0, Use((3, true, true))));
            // A pool of one, every merc on cooldown: unchanged.
            Assert.Equal(new[] { 5, 6 }, Arranged(new[] { 5, 6 }, 5, Use(), new[] { true, true }));
        }

        [Fact]
        public void SevenBotsPickingInTurnGetDistinctOperatorsWhenThePoolIsLargeEnough()
        {
            var random = new Random(7);
            for (int round = 0; round < 500; round++)
            {
                int[] pool = Enumerable.Range(1, 21).OrderBy(_ => random.Next()).ToArray();
                var picks = new List<(int merc, int team)> { (pool[random.Next(21)], 0) };   // the player, team 0
                for (int bot = 0; bot < 7; bot++)
                {
                    int team = bot < 3 ? 0 : 1;
                    var use = new BotMercHooks.UseTable();
                    foreach (var p in picks) use.Add(p.merc, p.team == team, true);
                    int[] shuffled = pool.OrderBy(_ => random.Next()).ToArray();
                    int pick = Arranged(shuffled, 0, use)[0];
                    picks.Add((pick, team));
                }
                Assert.Equal(8, picks.Select(p => p.merc).Distinct().Count());
            }
        }

        [Fact]
        public void TheDuplicateIsDecidedOnceAndAtMostOnePerMatch()
        {
            bool granted = false;
            Assert.True(BotMercHooks.DecideDuplicate(0.01, 0.02, ref granted));
            Assert.True(granted);
            Assert.False(BotMercHooks.DecideDuplicate(0.0, 0.02, ref granted));   // the match already has one
            granted = false;
            Assert.False(BotMercHooks.DecideDuplicate(0.02, 0.02, ref granted));
            Assert.False(BotMercHooks.DecideDuplicate(0.0, 0.0, ref granted));
            Assert.True(BotMercHooks.DecideDuplicate(0.999, 1.0, ref granted));
            // The target: the first merc of the game's order a bot of the same team uses (not the player, not the other team).
            var use = Use((4, false, true), (9, true, false), (6, true, true));
            Assert.Equal(6, BotMercHooks.DuplicateTarget(new[] { 4, 9, 6, 2 }, 4, use));
            Assert.Equal(0, BotMercHooks.DuplicateTarget(new[] { 4, 9, 2 }, 3, use));
            // A merc the player plays too is never the target, on either team.
            Assert.Equal(0, BotMercHooks.DuplicateTarget(new[] { 6 }, 1, Use((6, true, true), (6, true, false))));
            Assert.Equal(0, BotMercHooks.DuplicateTarget(new[] { 6 }, 1, Use((6, true, true), (6, false, false))));
            // The duplicate's rank holds only while the player does not use its merc.
            Assert.Equal(6, Arranged(new[] { 3, 6 }, 6, Use((6, true, true)), null, 6)[0]);
            Assert.Equal(3, Arranged(new[] { 6, 3 }, 6, Use((6, true, true), (6, false, false)), null, 6)[0]);
            Assert.True(BotMercHooks.WantsRepick(new[] { 6, 3 }, 2, 6, Use((6, true, true), (6, false, false)), null, 6));
            Assert.False(BotMercHooks.WantsRepick(new[] { 6, 3 }, 2, 6, Use((6, true, true)), null, 6));
        }

        /// <summary>
        /// One simulated match: 8 players (the player in team 0), 21 mercs of 4 classes, the bots refreshing in turn at PreBattle as
        /// RefreshMercIdChoice does (the order, then the class cap of findFirstGoodMercId: a class other than the "present class"
        /// (the game passes the merc id) needs composition + 1 &lt; 3, the composition counting the bot's own pending merc too).
        /// Returns whether a duplicate was granted and whether a same-team duplicate was realized.
        /// </summary>
        private static (bool granted, bool realized, int distinct) SimulateMatch(Random random, double chance, int poolSize = 21)
        {
            int[] classOf = new int[40];
            for (int m = 1; m < 40; m++) classOf[m] = m % 4;
            int[] pool = Enumerable.Range(1, poolSize).ToArray();
            var mercs = new int[8];
            var teams = new[] { 0, 0, 0, 0, 1, 1, 1, 1 };
            var dupState = new int[8];
            var dupMerc = new int[8];
            mercs[0] = pool[random.Next(pool.Length)];
            // InitBotPlayer's team-blind pick (no team yet: everyone counts as the other team).
            for (int b = 1; b < 8; b++)
            {
                var use = new BotMercHooks.UseTable();
                for (int q = 0; q < 8; q++) if (q != b) use.Add(mercs[q], false, q != 0);
                mercs[b] = Arranged(pool.OrderBy(_ => random.Next()).ToArray(), 0, use)[0];
            }
            bool matchGranted = false;
            foreach (int b in Enumerable.Range(1, 7).OrderBy(_ => random.Next()))
            {
                var use = new BotMercHooks.UseTable();
                for (int q = 0; q < 8; q++)
                {
                    if (q == b) continue;
                    if (q != 0 && dupState[q] == BotMercHooks.DuplicateYes && mercs[q] == dupMerc[q]) continue;   // the sanctioned duplicate is invisible
                    use.Add(mercs[q], teams[q] == teams[b], q != 0);
                }
                int[] shuffled = pool.OrderBy(_ => random.Next()).ToArray();
                if (dupState[b] == BotMercHooks.DuplicateUndecided)
                {
                    int target = BotMercHooks.DuplicateTarget(shuffled, shuffled.Length, use);
                    if (target > 0)
                    {
                        bool g = matchGranted;
                        if (BotMercHooks.DecideDuplicate(random.NextDouble(), chance, ref g))
                        {
                            matchGranted = true;
                            dupState[b] = BotMercHooks.DuplicateYes;
                            dupMerc[b] = target;
                        }
                        else dupState[b] = BotMercHooks.DuplicateNo;
                    }
                }
                int[] ordered = Arranged(shuffled, mercs[b], use, null, dupState[b] == BotMercHooks.DuplicateYes ? dupMerc[b] : 0);
                int[] composition = new int[4];
                for (int q = 0; q < 8; q++) if (teams[q] == teams[b]) composition[classOf[mercs[q]]]++;
                int? good = null;
                foreach (int m in ordered)
                {
                    int c = classOf[m];
                    if (c != mercs[b] ? composition[c] + 1 < 3 : composition[c] < 3)
                    {
                        good = m;
                        break;
                    }
                }
                mercs[b] = good ?? ordered[0];
            }
            bool realized = false;
            int distinct = 0;
            for (int b = 1; b < 8; b++)
            {
                if (Enumerable.Range(0, 8).All(q => q == b || mercs[q] != mercs[b])) distinct++;
                for (int q = 0; q < 8; q++) if (q != b && teams[q] == teams[b] && mercs[q] == mercs[b]) realized = true;
            }
            return (matchGranted, realized, distinct);
        }

        [Fact]
        public void TenThousandMatchesGiveTheExpectedDuplicateRateWithTheClassCapModelled()
        {
            var random = new Random(2026);
            const int matches = 10000;
            int granted = 0, realized = 0, allDistinct = 0;
            for (int i = 0; i < matches; i++)
            {
                var r = SimulateMatch(random, BotMercHooks.DefaultDuplicateChance);
                if (r.granted) granted++;
                if (r.realized) realized++;
                if (r.distinct == 7 || (r.realized && r.distinct == 5)) allDistinct++;
            }
            double grantedRate = (double)granted / matches, realizedRate = (double)realized / matches;
            output.WriteLine("granted " + grantedRate.ToString("P2") + ", realized " + realizedRate.ToString("P2") + " (7 bots: at most 1-0.98^7 = 13.2 %), " +
                             "all other bots distinct in " + allDistinct + " of " + matches);
            // Each bot draws once, when a bot of its team already has a merc of its pool: 6 or 7 draws per match.
            Assert.InRange(grantedRate, 1 - Math.Pow(0.98, 7) - 0.01 - 0.0133, 1 - Math.Pow(0.98, 7) + 0.01);
            // The class cap can refuse the duplicate: realized <= granted, and the realized rate is reported, not assumed.
            Assert.True(realized <= granted);
            Assert.InRange(realizedRate, 0.03, 0.14);
            // Never more than one same-team duplicate pair beyond the granted one: without the chance, no duplicate at all.
            var noChance = new Random(5);
            for (int i = 0; i < 2000; i++) Assert.False(SimulateMatch(noChance, 0).realized);
            Assert.True(allDistinct > matches * 0.99);
        }

        [Fact]
        public void ADeadBotRepicksOnlyForABetterNonClashingMerc()
        {
            int[] pool = { 1, 2, 3 };
            // Its merc 1 is used by a teammate; 2 is free: re-pick.
            Assert.True(BotMercHooks.WantsRepick(pool, 3, 1, Use((1, true, true)), null, 0));
            // Its merc is used only by the other team, 2 is free: re-pick (distinct across the match).
            Assert.True(BotMercHooks.WantsRepick(pool, 3, 1, Use((1, false, true)), null, 0));
            // Every other merc is as used or worse: no re-pick (a short pool does not churn).
            Assert.False(BotMercHooks.WantsRepick(pool, 3, 1, Use((1, true, true), (2, true, true), (3, true, true)), null, 0));
            Assert.False(BotMercHooks.WantsRepick(new[] { 1, 2 }, 2, 1, Use((1, true, true), (2, true, true), (2, true, true)), null, 0));
            // Its own merc no one else uses: no re-pick.
            Assert.False(BotMercHooks.WantsRepick(pool, 3, 1, Use((2, true, true)), null, 0));
            // The budgeted duplicate is exempt.
            Assert.False(BotMercHooks.WantsRepick(pool, 3, 1, Use((1, true, true)), null, 1));
            // On its own cooldown with a free merc not on cooldown: re-pick before the respawn.
            Assert.True(BotMercHooks.WantsRepick(pool, 3, 1, Use(), new[] { true, false, false }, 0));
            // On cooldown, and every other merc on cooldown too: no re-pick.
            Assert.False(BotMercHooks.WantsRepick(pool, 3, 1, Use(), new[] { true, true, true }, 0));
            Assert.False(BotMercHooks.WantsRepick(pool, 3, 0, Use((1, true, true)), null, 0));
        }

        // ================================================================================== the entry points on look-alikes

        /// <summary>
        /// Look-alikes of the members the hooks bind (names and types as in Game.dll and Gameloft.Engine.dll 1.17.32/1.17.30; written for
        /// these tests). <c>AiUtils.GetAllowedBotMercs</c> calls <c>Hook</c> as the patched method calls McvsBotMercs.Order.
        /// </summary>
        private const string LookAlikes = @"
using System;
using System.Collections.Generic;
namespace Gameloft.Engine
{
    public class World { public bool Server = true; }
    public static class SceneExtentions { public static bool IsServer(this World world) { return world != null && world.Server; } }
    public class GameObject
    {
        public object Template { get { return null; } }
        public List<GameObject> ChildList = new List<GameObject>();
        public List<Component> Components = new List<Component>();
        public IEnumerable<GameObject> Children { get { return ChildList; } }
        public IEnumerable<Component> AllComponents { get { return Components; } }
    }
    public class Component
    {
        public World W;
        public World World { get { return W; } }
        public GameObject GameObject { get; set; }
    }
}
namespace Game
{
    using Gameloft.Engine;
    public class MultiplayerComponent : Component
    {
        public List<PlayerComponent> Players = new List<PlayerComponent>();
        public IEnumerable<PlayerComponent> ActivePlayers { get { return Players; } }
        public bool IsOffline { get { return false; } }
    }
    public static class MultiplayerExtension
    {
        public static Dictionary<World, MultiplayerComponent> Map = new Dictionary<World, MultiplayerComponent>();
        public static MultiplayerComponent GetMultiplayer(this World world) { MultiplayerComponent m; return Map.TryGetValue(world, out m) ? m : null; }
    }
    public class PlayerComponent : Component
    {
        public string Squad { get; set; }
        public bool SpawnedAsAI;
        public bool IsAI { get { return SpawnedAsAI; } }
        public int MercId { get; set; }
        public int ConfirmedMercId { get; set; }
        public int PreselectedMercId { get; set; }
        public HashSet<int> Cooldown = new HashSet<int>();
        public bool IsMercInCooldown(int mercId) { return Cooldown.Contains(mercId); }
        public int[] Allowed = new int[0];
    }
    public static class AiUtils
    {
        public static Func<int[], PlayerComponent, int[]> Hook;
        public static int[] GetAllowedBotMercs(PlayerComponent player)
        {
            int[] a = (int[])player.Allowed.Clone();
            return Hook == null ? a : Hook(a, player);
        }
    }
    public class CharacterComponent : Component
    {
        public bool IsDead { get; set; }
        public int RespawnCount { get; set; }
    }
    public class BlackBoardComponent : Component
    {
        public PlayerComponent Player { get; set; }
        public CharacterComponent Character { get; set; }
    }
    public class BT_Root : Component
    {
        public BlackBoardComponent BB { get; set; }
    }
    // What patch 'botmercs' emits into Game.dll for the host to bind (the same names and signatures).
    internal static class McvsBotMercs
    {
        public static object World(object o) { return ((Component)o).World; }
        public static bool IsServer(object o) { return SceneExtentions.IsServer((World)o); }
        public static object Multiplayer(object o) { return MultiplayerExtension.GetMultiplayer((World)o); }
        public static object ActivePlayers(object o) { return ((MultiplayerComponent)o).ActivePlayers; }
        public static object Squad(object o) { return ((PlayerComponent)o).Squad; }
        public static bool IsAI(object o) { return ((PlayerComponent)o).IsAI; }
        public static int MercId(object o) { return ((PlayerComponent)o).MercId; }
        public static int ConfirmedMercId(object o) { return ((PlayerComponent)o).ConfirmedMercId; }
        public static int PreselectedMercId(object o) { return ((PlayerComponent)o).PreselectedMercId; }
        public static bool InCooldown(object o, int i) { return ((PlayerComponent)o).IsMercInCooldown(i); }
        public static object RootBlackBoard(object o) { return ((BT_Root)o).BB; }
        public static object BlackBoardPlayer(object o) { return ((BlackBoardComponent)o).Player; }
        public static object BlackBoardCharacter(object o) { return ((BlackBoardComponent)o).Character; }
        public static bool IsDead(object o) { return ((CharacterComponent)o).IsDead; }
        public static int RespawnCount(object o) { return ((CharacterComponent)o).RespawnCount; }
        public static object AllowedBotMercs(object o) { return AiUtils.GetAllowedBotMercs((PlayerComponent)o); }
    }
}";

        private static Assembly lookAlikes;

        private sealed class Match
        {
            public Assembly A;
            public object World, Multiplayer;
            public readonly List<object> Players = new List<object>();

            public Match(Assembly a)
            {
                A = a;
                World = Activator.CreateInstance(a.GetType("Gameloft.Engine.World"));
                Multiplayer = Activator.CreateInstance(a.GetType("Game.MultiplayerComponent"));
                Set(Multiplayer, "W", World);
                var map = (System.Collections.IDictionary)a.GetType("Game.MultiplayerExtension").GetField("Map").GetValue(null);
                map[World] = Multiplayer;
            }

            public object Add(string squad, bool bot, int merc, params int[] allowed)
            {
                object p = Activator.CreateInstance(A.GetType("Game.PlayerComponent"));
                Set(p, "W", World);
                Set(p, "SpawnedAsAI", bot);
                Set(p, "Squad", squad);
                Set(p, "MercId", merc);
                Set(p, "PreselectedMercId", merc);
                Set(p, "Allowed", allowed);
                ((System.Collections.IList)Multiplayer.GetType().GetField("Players").GetValue(Multiplayer)).Add(p);
                Players.Add(p);
                return p;
            }

            /// <summary>A BT_Root of <paramref name="player"/> with a character (dead or alive), or none.</summary>
            public (object root, object character) Root(object player, bool? dead)
            {
                object bb = Activator.CreateInstance(A.GetType("Game.BlackBoardComponent"));
                Set(bb, "Player", player);
                object character = null;
                if (dead != null)
                {
                    character = Activator.CreateInstance(A.GetType("Game.CharacterComponent"));
                    Set(character, "IsDead", dead.Value);
                    Set(character, "GameObject", Activator.CreateInstance(A.GetType("Gameloft.Engine.GameObject")));
                    Set(bb, "Character", character);
                }
                object root = Activator.CreateInstance(A.GetType("Game.BT_Root"));
                Set(root, "BB", bb);
                return (root, character);
            }
        }

        private static void Set(object target, string name, object value)
        {
            Type t = target.GetType();
            PropertyInfo p = t.GetProperty(name);
            if (p != null) p.SetValue(target, value);
            else t.GetField(name).SetValue(target, value);
        }

        private static T Get<T>(object target, string name)
        {
            Type t = target.GetType();
            PropertyInfo p = t.GetProperty(name);
            return (T)(p != null ? p.GetValue(target) : t.GetField(name).GetValue(target));
        }

        private static Assembly LookAlikeAssembly()
        {
            if (lookAlikes == null) lookAlikes = Assembly.Load(FixtureCompiler.Compile("BotMercsLookAlikes" + Guid.NewGuid().ToString("N"), LookAlikes));
            return lookAlikes;
        }

        private static Match NewMatch()
        {
            Assembly a = LookAlikeAssembly();
            a.GetType("Game.AiUtils").GetField("Hook").SetValue(null, (Func<int[], object, int[]>)null);
            return new Match(a);
        }

        private static void HookAiUtils(Match m)
        {
            Type hook = typeof(Func<,,>).MakeGenericType(typeof(int[]), m.A.GetType("Game.PlayerComponent"), typeof(int[]));
            MethodInfo order = typeof(BotMercHookTests).GetMethod(nameof(OrderThroughHook), BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(m.A.GetType("Game.PlayerComponent"));
            m.A.GetType("Game.AiUtils").GetField("Hook").SetValue(null, order.Invoke(null, null));
        }

        private static Func<int[], T, int[]> OrderThroughHook<T>()
        {
            return (a, p) => (int[])BotMercHooks.BotMercsOrder(a, p);
        }

        [Fact]
        public void TheLookAlikesBindAndTheGamesArrayIsReorderedInPlace()
        {
            Match m = NewMatch();
            m.Add("Arc", false, 5);
            object bot = m.Add("Arc", true, 0, 5, 6, 7);
            m.Add("Korp", true, 6, 5, 6, 7);
            var problems = new List<string>();
            Assert.NotNull(BotMercHooks.Bindings.Create(BotMercHooks.RuntimeResolver(m.A), problems));
            Assert.Empty(problems);
            int[] game = { 5, 6, 7 };
            object result = BotMercHooks.BotMercsOrder(game, bot);
            Assert.Same(game, result);
            Assert.Equal(new[] { 7, 6, 5 }, game);   // 7 free, 6 other team, 5 the player's (own team)
        }

        [Fact]
        public void PreBattleRepicksInTurnGiveEveryBotADifferentOperatorAndAvoidThePlayer()
        {
            Match m = NewMatch();
            int[] pool = Enumerable.Range(1, 12).ToArray();
            m.Add("Arc", false, 3, pool);
            var bots = new List<object>();
            for (int i = 0; i < 7; i++) bots.Add(m.Add(i < 3 ? "Arc" : "Korp", true, 0, pool.OrderBy(x => (x * 7 + i) % 12).ToArray()));
            BotMercHooks.ConfigureBotMercs(true, true, 0, false);
            foreach (object bot in bots)
            {
                int[] ordered = (int[])BotMercHooks.BotMercsOrder(((int[])Get<int[]>(bot, "Allowed")).Clone(), bot);
                Set(bot, "MercId", ordered[0]);
            }
            int[] picks = bots.Select(b => Get<int>(b, "MercId")).ToArray();
            Assert.Equal(7, picks.Distinct().Count());
            Assert.DoesNotContain(3, picks);
            // A second round (the next refresh) keeps every bot on its own merc: no churn.
            foreach (object bot in bots)
            {
                int[] ordered = (int[])BotMercHooks.BotMercsOrder(((int[])Get<int[]>(bot, "Allowed")).Clone(), bot);
                Assert.Equal(Get<int>(bot, "MercId"), ordered[0]);
            }
            // The player's operator: last but one with avoidPlayerOperator (its team uses it), free without it.
            object late = m.Add("Arc", true, 0, picks[0], 3);
            Assert.Equal(new[] { picks[0], 3 }, (int[])BotMercHooks.BotMercsOrder(new[] { picks[0], 3 }, late));
            BotMercHooks.ConfigureBotMercs(true, false, 0, false);
            Assert.Equal(new[] { 3, picks[0] }, (int[])BotMercHooks.BotMercsOrder(new[] { picks[0], 3 }, late));
        }

        [Fact]
        public void TheSwitchOffAnotherWorldOrAMissingArgumentReturnTheGamesResult()
        {
            Match m = NewMatch();
            m.Add("Arc", false, 5);
            object bot = m.Add("Arc", true, 0, 5, 6);
            BotMercHooks.ConfigureBotMercs(false, true, 0.02, false);
            int[] game = { 5, 6 };
            Assert.Same(game, BotMercHooks.BotMercsOrder(game, bot));
            Assert.Equal(new[] { 5, 6 }, game);
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(bot, true).root));
            Assert.True(BotMercHooks.BotMercsClash(true, m.Root(bot, true).root));
            Assert.Equal(5, BotMercHooks.BotMercsNext(5, bot));
            BotMercHooks.ConfigureBotMercs(true, true, 0.02, false);
            Set(m.World, "Server", false);   // the client World
            Assert.Equal(new[] { 5, 6 }, (int[])BotMercHooks.BotMercsOrder(new[] { 5, 6 }, bot));
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(bot, true).root));
            Set(m.World, "Server", true);
            Assert.Null(BotMercHooks.BotMercsOrder(null, bot));
            Assert.Equal("x", BotMercHooks.BotMercsOrder("x", bot));
            Assert.Equal(new[] { 5, 6 }, (int[])BotMercHooks.BotMercsOrder(new[] { 5, 6 }, null));
            Assert.False(BotMercHooks.BotMercsClash(false, null));
            Assert.Equal(4, BotMercHooks.BotMercsNext(4, null));
            Assert.Equal(4, BotMercHooks.BotMercsNext(4, new object()));
        }

        [Fact]
        public void ADeadBotClashesAtMostOncePerDeathAndNeverWhileAlive()
        {
            Match m = NewMatch();
            object player = m.Add("Arc", false, 5);
            object bot = m.Add("Arc", true, 6, 5, 6, 7);
            BotMercHooks.ConfigureBotMercs(true, true, 0, false);
            BotMercHooks.BotMercsOrder(new[] { 5, 6, 7 }, bot);   // the pool is remembered from M1
            // The player switches to the bot's operator 6.
            Set(player, "PreselectedMercId", 6);
            var alive = m.Root(bot, false);
            Assert.False(BotMercHooks.BotMercsClash(false, alive.root));
            var dead = m.Root(bot, true);
            Assert.True(BotMercHooks.BotMercsClash(false, dead.root));
            Assert.False(BotMercHooks.BotMercsClash(false, dead.root));   // the same death: no second re-pick (no churn)
            Set(dead.character, "RespawnCount", 1);                       // a later death of the same character
            Assert.True(BotMercHooks.BotMercsClash(false, dead.root));
            // After its re-pick to 7: nothing to change.
            Set(bot, "MercId", 7);
            Set(dead.character, "RespawnCount", 2);
            Assert.False(BotMercHooks.BotMercsClash(false, dead.root));
            // No character (PreBattle, or BB.Character gone while dead): one re-pick per death.
            object other = m.Add("Korp", true, 7, 5, 6, 7, 8);
            BotMercHooks.BotMercsOrder(new[] { 5, 6, 7, 8 }, other);
            var none = m.Root(other, null);
            Assert.True(BotMercHooks.BotMercsClash(false, none.root));
            Assert.False(BotMercHooks.BotMercsClash(false, none.root));
            // It spawns (ConfirmedMercId is set at the spawn), any bot's look at the match sees it, it dies (0 again): a new death.
            Set(other, "ConfirmedMercId", 7);
            BotMercHooks.BotMercsOrder(new[] { 5, 6, 7 }, bot);
            Set(other, "ConfirmedMercId", 0);
            Assert.True(BotMercHooks.BotMercsClash(false, none.root));
            Assert.False(BotMercHooks.BotMercsClash(false, none.root));
            // M2 seeing it alive counts too.
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(other, false).root));
            Assert.True(BotMercHooks.BotMercsClash(false, none.root));
            Assert.False(BotMercHooks.BotMercsClash(false, none.root));
        }

        /// <summary>
        /// Build 38: the persona's life counter over-counted because the game raises Respawned before <c>RespawnCount++</c> (and may
        /// respawn twice per spawn, or spawn a new character at a merc change). M2's once-per-death key uses the same character and
        /// respawn count, but M2 runs only while the bot is dead, when neither changes (the game makes a new character only at a spawn:
        /// PlayerComponent.SpawnCharacter), so each death is flagged once: a bot whose operator always clashes, 31 deaths with every
        /// spawn pattern and many looks per death, re-picks 31 times.
        /// </summary>
        [Fact]
        public void TheOncePerDeathKeyHoldsWhenRespawnsRaiseTheCountTwiceOrMakeANewCharacter()
        {
            Match m = NewMatch();
            object player = m.Add("Arc", false, 6);
            object bot = m.Add("Arc", true, 6, 5, 6, 7);
            BotMercHooks.ConfigureBotMercs(true, true, 0, false);
            BotMercHooks.BotMercsOrder(new[] { 5, 6, 7 }, bot);
            Set(player, "PreselectedMercId", 6);   // the player plays the bot's operator: every death of the bot clashes
            var life = m.Root(bot, false);
            int flagged = 0;
            for (int death = 0; death < 31; death++)
            {
                Set(life.character, "IsDead", true);
                for (int look = 0; look < 6; look++)
                    if (BotMercHooks.BotMercsClash(false, life.root)) flagged++;
                if (death % 4 == 3)
                {
                    life = m.Root(bot, false);   // a merc change: a new character at the spawn
                }
                else
                {
                    Set(life.character, "IsDead", false);
                    int count = Get<int>(life.character, "RespawnCount");
                    Set(life.character, "RespawnCount", count + (death % 2 == 0 ? 2 : 1));   // OnRespawn twice, or once
                }
                Assert.False(BotMercHooks.BotMercsClash(false, life.root));   // never while alive
            }
            Assert.Equal(31, flagged);
        }

        [Fact]
        public void TheEpisodeRuleWithAndWithoutACharacter()
        {
            var state = new BotMercHooks.BotState();
            Assert.True(BotMercHooks.NewEpisode(state, false, 0));
            state.FlaggedEpisode = 0;
            Assert.False(BotMercHooks.NewEpisode(state, false, 0));
            state.SeenAlive = true;
            Assert.True(BotMercHooks.NewEpisode(state, false, 0));
            state.FlaggedEpisode = 42;
            Assert.False(BotMercHooks.NewEpisode(state, true, 42));   // with a character its identity and respawn count decide
            Assert.True(BotMercHooks.NewEpisode(state, true, 43));
        }

        [Fact]
        public void ThePlayerTakingTheDuplicatesMercMovesTheDuplicateBotOffItAtItsNextDeath()
        {
            Match m = NewMatch();
            object player = m.Add("Arc", false, 1);
            object a = m.Add("Arc", true, 2, 1, 2, 3, 4, 5);
            object b = m.Add("Arc", true, 0, 1, 2, 3, 4, 5);
            BotMercHooks.ConfigureBotMercs(true, true, 1.0, false);
            BotMercHooks.Draw = () => 0.5;
            BotMercHooks.BotMercsOrder(new[] { 1, 2, 3, 4, 5 }, a);
            Assert.Equal(2, ((int[])BotMercHooks.BotMercsOrder(new[] { 5, 4, 2, 3, 1 }, b))[0]);   // b is the match's duplicate on 2
            Set(b, "MercId", 2);
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(b, true).root));
            // The player switches to 2: both bots on 2 re-pick at their next death, and M1 no longer puts 2 first for the duplicate.
            Set(player, "PreselectedMercId", 2);
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(b, false).root));   // never while alive
            Assert.True(BotMercHooks.BotMercsClash(false, m.Root(b, true).root));
            Assert.True(BotMercHooks.BotMercsClash(false, m.Root(a, true).root));
            Assert.NotEqual(2, ((int[])BotMercHooks.BotMercsOrder(new[] { 2, 3, 4, 5, 1 }, b))[0]);
            Assert.NotEqual(2, ((int[])BotMercHooks.BotMercsOrder(new[] { 2, 3, 4, 5, 1 }, a))[0]);
            // The player on the other team counts the same.
            Match n = NewMatch();
            object p2 = n.Add("Korp", false, 1);
            object a2 = n.Add("Arc", true, 2, 1, 2, 3, 4, 5);
            object b2 = n.Add("Arc", true, 0, 1, 2, 3, 4, 5);
            BotMercHooks.BotMercsOrder(new[] { 1, 2, 3, 4, 5 }, a2);
            Assert.Equal(2, ((int[])BotMercHooks.BotMercsOrder(new[] { 5, 4, 2, 3, 1 }, b2))[0]);
            Set(b2, "MercId", 2);
            Set(p2, "PreselectedMercId", 2);
            Assert.NotEqual(2, ((int[])BotMercHooks.BotMercsOrder(new[] { 2, 3, 4, 5, 1 }, b2))[0]);
            Assert.True(BotMercHooks.BotMercsClash(false, m.Root(b2, true).root));
        }

        [Fact]
        public void ADeadBotsRefreshAfterTheMatchEndedOpensNoPhantomMatch()
        {
            int period = 1;
            BotMercHooks.MatchPeriod = () => period;
            Match m = NewMatch();
            m.Add("Arc", false, 5);
            object bot = m.Add("Arc", true, 0, 5, 6);
            Assert.Equal(new[] { 6, 5 }, (int[])BotMercHooks.BotMercsOrder(new[] { 5, 6 }, bot));
            period = 2;
            BotMercHooks.MatchPeriodChanged(1, 2);
            Assert.Single(lines);
            // The GS World lives on for a while: its dead bot's refresh gets the game's results and no new match state.
            Assert.Equal(new[] { 5, 6 }, (int[])BotMercHooks.BotMercsOrder(new[] { 5, 6 }, bot));
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(bot, true).root));
            Assert.Equal(5, BotMercHooks.BotMercsNext(5, bot));
            period = 3;
            Match next = NewMatch();
            BotMercHooks.BotMercsOrder(new[] { 1, 2 }, next.Add("Arc", true, 0, 1, 2));
            period = 4;
            BotMercHooks.MatchPeriodChanged(3, 4);
            Assert.Equal(2, lines.Count);
            Assert.StartsWith("bots: operators match 1:", lines[0]);
            Assert.StartsWith("bots: operators match 2:", lines[1]);
        }

        [Fact]
        public void ACooldownMercIsRepickedWhileDeadAndTheGamesSwapFollowsTheOrder()
        {
            Match m = NewMatch();
            HookAiUtils(m);
            m.Add("Arc", false, 1);
            object bot = m.Add("Arc", true, 2, 1, 2, 3, 4);
            m.Add("Korp", true, 3, 1, 2, 3, 4);
            BotMercHooks.ConfigureBotMercs(true, true, 0, false);
            BotMercHooks.BotMercsOrder(new[] { 1, 2, 3, 4 }, bot);
            ((HashSet<int>)Get<HashSet<int>>(bot, "Cooldown")).Add(2);   // it just died as 2
            var dead = m.Root(bot, true);
            Assert.True(BotMercHooks.BotMercsClash(false, dead.root));
            int[] ordered = (int[])BotMercHooks.BotMercsOrder(new[] { 1, 2, 3, 4 }, bot);
            Assert.Equal(new[] { 4, 3, 1, 2 }, ordered);   // free 4, other team 3, the player's 1, its own cooldown 2 last
            // Its re-pick came too late: the game swaps; the swap takes the order's first merc not on cooldown (4), not the game's 1.
            Assert.Equal(4, BotMercHooks.BotMercsNext(1, bot));
            // The game's own choice is kept when it is as good.
            Assert.Equal(4, BotMercHooks.BotMercsNext(4, bot));
            // The player's FindNextAvailableMercId is the game's.
            Assert.Equal(1, BotMercHooks.BotMercsNext(1, m.Players[0]));
            MatchEnds();
            Assert.Contains(lines, l => l.Contains("cooldown swaps 2 (routed 1)") && l.Contains("re-picks while dead: clash 0, cooldown 1"));
        }

        [Fact]
        public void TheBudgetedDuplicateIsExemptForBothBotsAndCountedOnce()
        {
            Match m = NewMatch();
            m.Add("Arc", false, 1);
            object a = m.Add("Arc", true, 2, 1, 2, 3, 4, 5);
            object b = m.Add("Arc", true, 0, 1, 2, 3, 4, 5);
            BotMercHooks.ConfigureBotMercs(true, true, 1.0, false);
            BotMercHooks.Draw = () => 0.5;
            BotMercHooks.BotMercsOrder(new[] { 1, 2, 3, 4, 5 }, a);   // a: no teammate bot with a merc yet (the player's does not count): undecided
            int[] forB = (int[])BotMercHooks.BotMercsOrder(new[] { 5, 4, 2, 3, 1 }, b);
            Assert.Equal(2, forB[0]);                                    // b drew the match's duplicate: a's merc first
            Set(b, "MercId", 2);
            // Neither is pushed away by the other.
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(b, true).root));
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(a, true).root));
            // a is still undecided (b's use of 2 is the sanctioned one, invisible to it) and keeps its own merc.
            int[] forA = (int[])BotMercHooks.BotMercsOrder(new[] { 1, 2, 3, 4, 5 }, a);
            Assert.Equal(2, forA[0]);   // its own merc, which no one else counts (b's use is the sanctioned one)
            object c = m.Add("Arc", true, 0, 1, 2, 3, 4, 5);
            Assert.NotEqual(2, ((int[])BotMercHooks.BotMercsOrder(new[] { 2, 3, 4, 5, 1 }, c))[0]);
            MatchEnds();
            string line = lines.Single(l => l.StartsWith("bots: operators match", StringComparison.Ordinal));
            output.WriteLine(line);
            Assert.Contains("same-team duplicates 2 bots (chance 1 per bot, granted 1)", line);
            Assert.Contains("realized so far 1 of 1 matches (100.0 %)", line);
            Assert.Contains("Arc [player merc 1, 2, 2, 0]", line);
            // Build 37: the grant is logged when it is decided: team and merc only.
            Assert.Equal("bots: operators: the same-team duplicate of match 1 is granted: a bot of Arc may play merc 2, which a teammate bot plays " +
                         "(draw 0.5000 under the chance 1; at most one per match) (patch 'botmercs')",
                         lines.Single(l => l.Contains("duplicate of match")));
            Assert.True(lines.IndexOf(lines.Single(l => l.Contains("duplicate of match"))) < lines.IndexOf(line));
        }

        [Fact]
        public void OneOperatorsLinePerMatchWithMercIdsOnlyAndTheStatusPart()
        {
            BotMercHooks.MatchPeriod = () => 3;   // match 2
            Match m = NewMatch();
            object player = m.Add("Arc", false, 4);
            Set(player, "ConfirmedMercId", 4);
            object bot = m.Add("Korp", true, 0, 4, 5, 6);
            BotMercHooks.BotMercsOrder(new[] { 4, 5, 6 }, bot);
            Set(bot, "MercId", 5);
            BotMercHooks.BotMercsOrder(new[] { 4, 5, 6 }, bot);
            Assert.Contains("one in progress", BotMercHooks.Describe());
            BotMercHooks.MatchPeriodChanged(3, 4);
            BotMercHooks.MatchPeriodChanged(4, 4);   // no match: no second line
            string line = lines.Single();
            output.WriteLine(line);
            Assert.StartsWith("bots: operators match 2: Arc [player merc 4], Korp [5]; distinct 1/1 bots", line);
            Assert.Contains("pool 3 (the game's allowed mercs per bot)", line);
            Assert.Contains("orderings 2", line);
            // Build 38: the list is the match end's own look, and the line says when it was taken.
            Assert.Matches(@"; distinct 1/1 bots \(an operator no other player plays; snapshot at \+\d+\.\d s, at the match end\);", line);
            // Build 37: the cost of the three hooks during the match.
            Assert.Matches(@"; cost: order 2 calls \d+\.\d\d ms \(max \d+\.\d\d ms, \d+\.\d{3} ms per second of the match\), re-pick check 0 calls 0\.00 ms " +
                           @"\(max 0\.00 ms, 0\.000 ms per second of the match\), cooldown swap 0 calls 0\.00 ms", line);
            Assert.EndsWith(BotMercHooks.DistinctKey + " true (patch 'botmercs')", line);
            Assert.StartsWith("bot operators: 1 matches ended, all bots distinct in 1, same-team duplicates in 0", BotMercHooks.Describe());
            // A new GS World closes the previous match without a period change.
            Match next = NewMatch();
            object nextBot = next.Add("Arc", true, 0, 1, 2);
            BotMercHooks.BotMercsOrder(new[] { 1, 2 }, nextBot);
            Match third = NewMatch();
            BotMercHooks.BotMercsOrder(new[] { 1, 2 }, third.Add("Arc", true, 0, 1, 2));
            Assert.Equal(2, lines.Count);
            Assert.Contains(", the last look a hook took);", lines[1]);   // closed by a new World: no end look
        }

        /// <summary>
        /// Build 38: the operators line counts "distinct" over one look at every player taken at the match end, whatever the switch:
        /// with <c>distinctOperators</c> off the re-pick and swap hooks return before they look, so build 37's list could be the
        /// PreBattle order's; with it on, a dead bot's re-pick look. Both now read the end's mercs.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void TheOperatorsLineIsTheMatchEndsLookWhateverTheSwitch(bool on)
        {
            Match m = NewMatch();
            object player = m.Add("Arc", false, 4);
            Set(player, "ConfirmedMercId", 4);
            object a = m.Add("Arc", true, 5, 4, 5, 6, 7);
            object k = m.Add("Korp", true, 6, 4, 5, 6, 7);
            BotMercHooks.ConfigureBotMercs(on, true, 0, false);
            BotMercHooks.BotMercsOrder(new[] { 4, 5, 6, 7 }, a);   // PreBattle: the last look a hook took (5 and 6)
            // Later in the match the Korp bot plays the player's operator, then dies (its ConfirmedMercId is 0, MercId says 4).
            Set(k, "ConfirmedMercId", 4);
            Set(k, "MercId", 4);
            Set(a, "ConfirmedMercId", 5);
            Assert.False(BotMercHooks.BotMercsClash(false, m.Root(a, false).root));   // alive: no look either way
            MatchEnds();
            string line = lines.Single(l => l.StartsWith("bots: operators match", StringComparison.Ordinal));
            output.WriteLine(line);
            Assert.StartsWith("bots: operators match 1: Arc [player merc 4, 5], Korp [4]; distinct 1/2 bots", line);
            Assert.Contains(", at the match end);", line);
        }

        [Fact]
        public void TheOperatorsLinesAreBoundedPerProcess()
        {
            for (int i = 0; i < BotMercHooks.OperatorLineLimit + 5; i++)
            {
                Match m = NewMatch();
                BotMercHooks.BotMercsOrder(new[] { 1, 2 }, m.Add("Arc", true, 0, 1, 2));
                BotMercHooks.MatchPeriodChanged(1, 2);
            }
            Assert.Equal(BotMercHooks.OperatorLineLimit, lines.Count);
            Assert.StartsWith("bot operators: " + (BotMercHooks.OperatorLineLimit + 5) + " matches ended", BotMercHooks.Describe());
        }

        [Fact]
        public void MissingMembersMakeEveryHookTheGamesAndAreLoggedOnce()
        {
            object stranger = new System.Text.StringBuilder();
            Assert.Equal(new[] { 2, 1 }, (int[])BotMercHooks.BotMercsOrder(new[] { 2, 1 }, stranger));
            Assert.Equal(3, BotMercHooks.BotMercsNext(3, stranger));
            Assert.False(BotMercHooks.BotMercsClash(false, stranger));
            Assert.Single(lines);
            Assert.Contains("the game's members were not found", lines[0]);
            Assert.Contains("patch 'botmercs' inert", lines[0]);
        }

        [Fact]
        public void TheDataLineIsWrittenOnceOutsideTheSpawnRoomAndSaysWhatItCouldNotRead()
        {
            BotMercHooks.ConfigureBotMercs(true, true, 0.02, true);
            bool inRoom = true;
            BotMercHooks.InSpawnRoom = () => inRoom;
            Match m = NewMatch();
            object noTeam = m.Add(null, true, 0, 1, 2);
            BotMercHooks.BotMercsOrder(new[] { 1, 2 }, noTeam);             // InitBotPlayer: no team yet
            object bot = m.Add("Arc", true, 0, 1, 2, 3);
            BotMercHooks.BotMercsOrder(new[] { 1, 2, 3 }, bot);             // inside CloseRoom's loop
            Assert.Empty(lines);
            inRoom = false;
            BotMercHooks.BotMercsOrder(new[] { 1, 2, 3 }, bot);             // PreBattle
            BotMercHooks.BotMercsOrder(new[] { 1, 2, 3 }, bot);
            string line = Assert.Single(lines);
            output.WriteLine(line);
            Assert.StartsWith("bots: data (once per start, at the first bot's operator choice in PreBattle): the bot's pool 3 mercs", line);
            // The look-alikes have none of the data members: each part says so, and the line is still written.
            Assert.Contains("AI tables not read (", line);
            Assert.Contains("DefaultProfile.tx not read (", line);
            Assert.Contains("IsOffline on the GS World false", line);
            Assert.EndsWith("(patch 'botmercs'; " + BotMercHooks.DiagnosticsKey + " true)", line);
        }

        [Fact]
        public void TheSettingsAreClamped()
        {
            BotMercHooks.ConfigureBotMercs(true, false, 7, true);
            Assert.Equal(1.0, BotMercHooks.DuplicateChance);
            Assert.False(BotMercHooks.AvoidPlayerOperator);
            BotMercHooks.ConfigureBotMercs(true, true, -1, false);
            Assert.Equal(0.0, BotMercHooks.DuplicateChance);
            BotMercHooks.ConfigureBotMercs(true, true, double.NaN, false);
            Assert.Equal(0.0, BotMercHooks.DuplicateChance);
            Assert.False(BotMercHooks.DataDiagnostics);
        }

        [Fact]
        public void TheOrderAllocatesNothingPerCall()
        {
            int[] pool = Enumerable.Range(1, 21).ToArray();
            var use = Use((3, true, true), (5, false, true), (9, true, false));
            var keys = new int[21];
            var cooldown = new bool[21];
            BotMercHooks.Arrange(pool, 4, use, cooldown, 0, keys);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 5000; i++)
            {
                BotMercHooks.Arrange(pool, 4, use, cooldown, 0, keys);
                BotMercHooks.WantsRepick(pool, 21, 3, use, cooldown, 0);
            }
            Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        }

        private static void MatchEnds()
        {
            BotMercHooks.MatchPeriodChanged(1, 2);
        }
    }
}
