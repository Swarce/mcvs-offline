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
    /// Build 36 part 1, patch 'botmercs' (Game.dll, Android and PC): every bot prefers an operator no other player of the match uses,
    /// with a rare, budgeted same-team duplicate. The patched IL calls three entry points (each through a [NoInlining] forwarder and a
    /// <c>hooksMissing</c> latch: a failure here is the game's own result):
    /// <list type="bullet">
    /// <item><see cref="BotMercsOrder"/> at the end of <c>AiUtils.GetAllowedBotMercs</c> (M1): the game's array of a bot's allowed
    /// mercs, re-ordered in place (a permutation: no id is ever added or removed) by <see cref="Arrange"/>.</item>
    /// <item><see cref="BotMercsClash"/> at the end of <c>BT_Root.SelectedMercIsUnbalanced</c> (M2): true also while the bot is dead
    /// (no character, or a dead one) when its merc is used by another player beyond the duplicate budget or is on its own cooldown,
    /// and the order would give a better merc (<see cref="WantsRepick"/>); at most once per death, so a bot never re-picks in a
    /// loop.</item>
    /// <item><see cref="BotMercsNext"/> at the end of <c>PlayerComponent.FindNextAvailableMercId</c> (M3): a bot's spawn request for a
    /// merc on cooldown (the game's swap when the GS World is not offline) takes the first merc of the same order that is not on
    /// cooldown, when it is better than the game's next merc by Xp.</item>
    /// </list>
    /// "Used" is what a player actually plays or is about to: its <c>ConfirmedMercId</c> (set at a spawn, 0 after a death) and its
    /// pending pick (<c>PreselectedMercId</c> for the player, <c>MercId</c> for a bot). Settings <c>embedded.bots.distinctOperators</c>
    /// (default true; false: the game's order, the operators line still written), <c>embedded.bots.avoidPlayerOperator</c> (default
    /// true; false: the player's operator does not count) and <c>embedded.bots.duplicateOperatorChance</c> (default 0.02 per bot, at
    /// most one per match). One <c>bots: operators match N</c> line per match (merc ids by team only), and once per start a
    /// <c>bots: data</c> line of the AI tables and DefaultProfile.tx (settings <c>embedded.bots.dataDiagnostics</c>, default false since build 38) that
    /// the later parts of build 36 depend on. The game's members are read through typed accessors the patch emits into Game.dll,
    /// bound once per process as delegates (<see cref="Bindings"/>): no reflection per call (the game's trimmed mscorlib cannot make
    /// a generic delegate over the game's types). All calls come from the GS World's game thread; another World returns at once.
    /// </summary>
    public static class BotMercHooks
    {
        /// <summary>settings.json key: each bot prefers an operator no one else uses (default true).</summary>
        public const string DistinctKey = "embedded.bots.distinctOperators";

        /// <summary>settings.json key: the player's own operator counts as used (default true).</summary>
        public const string AvoidPlayerKey = "embedded.bots.avoidPlayerOperator";

        /// <summary>settings.json key: the chance per bot of the match's one same-team duplicate (default 0.02).</summary>
        public const string DuplicateChanceKey = "embedded.bots.duplicateOperatorChance";

        /// <summary>settings.json key: the one-time data diagnostics line (default true).</summary>
        public const string DiagnosticsKey = "embedded.bots.dataDiagnostics";

        /// <summary>
        /// Build 38: marker of the change of <see cref="DiagnosticsKey"/>'s default from true to false (the host's defaults wrote true
        /// into every settings.json in builds 36 and 37): a stored true without it is turned off once.
        /// </summary>
        public const string DiagnosticsVersionKey = "embedded.bots.dataDiagnosticsVersion";

        /// <summary>The value of <see cref="DiagnosticsVersionKey"/>: the build whose default (false) the stored value follows.</summary>
        public const long DiagnosticsVersion = 38;

        /// <summary>The default of <see cref="DuplicateChanceKey"/>: with 7 bots about 1 match in 8 may get one.</summary>
        public const double DefaultDuplicateChance = 0.02;

        /// <summary>At most this many "bots: operators" lines per process (then only the status counters).</summary>
        public const int OperatorLineLimit = 200;

        /// <summary>At most this many players of a match are looked at (the match has 8).</summary>
        public const int MaxPlayers = 32;

        // ---- settings (written at start, read on the game thread)
        private static volatile bool distinct = true, avoidPlayer = true, diagnostics;
        private static long duplicateBits = BitConverter.DoubleToInt64Bits(DefaultDuplicateChance);
        private static volatile Action<string> info;

        private static readonly object gate = new object();
        private static Random random = new Random(Environment.TickCount);
        // ---- per-bot state, weakly keyed by the bot's PlayerComponent (gone with its World)
        private static ConditionalWeakTable<object, BotState> bots = new ConditionalWeakTable<object, BotState>();
        // ---- the current match (under gate): the GS World is held weakly; its line is written when it ends
        private static MatchState current;
        private static WeakReference closedWorld;   // the World of the match that ended last: no new match for it (its teardown)
        private static int matchCounter;

        // Build 37: the cost of the three hooks on the game thread (Stopwatch ticks; plain fields: the game thread only; no allocation).
        private static long orderCalls, orderTicks, orderMax, clashCalls, clashTicks, clashMax, nextCalls, nextTicks, nextMax;

        /// <summary>Tests: the hooks' calls so far (the process).</summary>
        internal static long OrderCalls { get { return orderCalls; } }

        internal static long ClashCalls { get { return clashCalls; } }

        private static void Spent(ref long calls, ref long ticks, ref long max, long started, string kind)
        {
            long spent = Stopwatch.GetTimestamp() - started;
            calls++;
            ticks += spent;
            if (spent > max) max = spent;
            if (spent >= SlowCallTicks)
            {
                // Build 38: when and which (the host's slow-call line; this file compiles alone in the tests' fixtures).
                try
                {
                    Action<string, long, long> note = SlowCall;
                    if (note != null) note(kind, started, spent);
                }
                catch (Exception)
                {
                }
            }
        }

        internal const string SlowOrder = "operators order (includes the once-per-start data line when it ran)", SlowRepick = "operators re-pick check",
                              SlowSwap = "operators cooldown swap";

        /// <summary>Build 38: the host's note of a timed call of 8 ms or more (kind, Stopwatch start, Stopwatch ticks), or null.</summary>
        public static Action<string, long, long> SlowCall;

        /// <summary>Build 38: 8 ms in Stopwatch ticks.</summary>
        internal static long SlowCallTicks = (long)(Stopwatch.Frequency * 0.008);
        // ---- process counters (under gate)
        private static int matchesLogged, matchesWithDuplicate, duplicatesGranted, operatorLines, totalRepicksClash, totalRepicksCooldown,
                           totalSwaps, totalSwapsRouted, totalDistinctMatches;
        private static bool bindFailedLogged, diagnosticsDone;
        private static volatile Bindings bound;
        private static volatile bool bindTried;
        [ThreadStatic] private static Scratch scratch;

        /// <summary>The embedded host's log ("[game]"); null: no lines, counters only.</summary>
        public static void Configure(Action<string> infoLine)
        {
            info = infoLine;
        }

        /// <summary>
        /// The four settings (read at start): <paramref name="distinctOperators"/> false makes M1, M2 and M3 return the game's
        /// result (the operators line is still written, for an A/B); <paramref name="avoidPlayerOperator"/> false leaves the player's
        /// operator out of what counts as used; <paramref name="duplicateChance"/> is clamped to 0..1; <paramref name="dataDiagnostics"/>
        /// false skips the one-time data line.
        /// </summary>
        public static void ConfigureBotMercs(bool distinctOperators, bool avoidPlayerOperator, double duplicateChance, bool dataDiagnostics)
        {
            distinct = distinctOperators;
            avoidPlayer = avoidPlayerOperator;
            if (double.IsNaN(duplicateChance) || duplicateChance < 0) duplicateChance = 0;
            if (duplicateChance > 1) duplicateChance = 1;
            Interlocked.Exchange(ref duplicateBits, BitConverter.DoubleToInt64Bits(duplicateChance));
            diagnostics = dataDiagnostics;
        }

        /// <summary>The values <see cref="ConfigureBotMercs"/> set (the defaults until then).</summary>
        public static bool DistinctOperators { get { return distinct; } }

        public static bool AvoidPlayerOperator { get { return avoidPlayer; } }

        public static double DuplicateChance { get { return BitConverter.Int64BitsToDouble(Interlocked.Read(ref duplicateBits)); } }

        public static bool DataDiagnostics { get { return diagnostics; } }

        /// <summary>True while a <c>CloseRoom</c> bot loop runs on this thread (the host: GameDataHooks' room); the data line waits.</summary>
        public static Func<bool> InSpawnRoom { get; set; }

        /// <summary>The current match period (the host: <c>MatchClock.Period</c>: 2k-1 during match k); null: our own count.</summary>
        public static Func<int> MatchPeriod { get; set; }

        /// <summary>Tests: the draw in [0, 1) the duplicate decision uses (null: a <see cref="Random"/>).</summary>
        internal static Func<double> Draw;

        // =========================================================================================== the pure order

        /// <summary>How a merc is used by the other players of a match, seen from one bot.</summary>
        internal sealed class UseTable
        {
            public readonly int[] Merc = new int[2 * MaxPlayers];
            public readonly int[] Same = new int[2 * MaxPlayers];        // players of the bot's team (the player included when counted)
            public readonly int[] Other = new int[2 * MaxPlayers];       // players of the other team
            public readonly int[] SameBots = new int[2 * MaxPlayers];    // bots of the bot's team (duplicate candidates)
            public readonly int[] Human = new int[2 * MaxPlayers];       // the player, either team (only counted with avoidPlayerOperator)
            public int Count;

            public void Clear()
            {
                Count = 0;
            }

            /// <summary>One more player uses <paramref name="merc"/> (0 or less: nothing).</summary>
            public void Add(int merc, bool sameTeam, bool bot)
            {
                if (merc <= 0) return;
                int i = Find(merc);
                if (i < 0)
                {
                    if (Count >= Merc.Length) return;
                    i = Count++;
                    Merc[i] = merc;
                    Same[i] = Other[i] = SameBots[i] = Human[i] = 0;
                }
                if (!bot) Human[i]++;
                if (sameTeam)
                {
                    Same[i]++;
                    if (bot) SameBots[i]++;
                }
                else
                {
                    Other[i]++;
                }
            }

            public int Find(int merc)
            {
                for (int i = 0; i < Count; i++) if (Merc[i] == merc) return i;
                return -1;
            }
        }

        // The ranks of the order (key = rank * RankStep + secondary, plus CooldownKey for a merc on the bot's own cooldown).
        internal const int RankDuplicate = 0, RankOwn = 1, RankFree = 2, RankOtherTeam = 3, RankSameTeam = 4;
        internal const int RankStep = 1000, CooldownKey = 10000;
        /// <summary>A key below this is a merc no one of the bot's team uses and that is not on its cooldown ("not clashing").</summary>
        internal const int NotClashingBelow = RankSameTeam * RankStep;

        /// <summary>
        /// The sort key of <paramref name="merc"/> for a bot whose own merc is <paramref name="own"/>: the budgeted duplicate first
        /// (<paramref name="duplicateMerc"/>, 0 = none) while the player does not use it (once the player plays or picks it, it is
        /// ranked like any other merc, so the duplicate bot moves off it at its next death), the bot's own merc when no one else uses it, the mercs no one uses, the ones
        /// used only by the other team (least used first), the ones used in its own team (least used first); a merc on the bot's own
        /// cooldown after all of them.
        /// </summary>
        internal static int Key(int merc, int own, UseTable use, bool cooldown, int duplicateMerc)
        {
            int i = use.Find(merc);
            int same = i < 0 ? 0 : use.Same[i], other = i < 0 ? 0 : use.Other[i];
            int key;
            if (duplicateMerc > 0 && merc == duplicateMerc && (i < 0 || use.Human[i] == 0)) key = RankDuplicate * RankStep;
            else if (same == 0 && other == 0) key = (merc == own ? RankOwn : RankFree) * RankStep;
            else if (same == 0) key = RankOtherTeam * RankStep + Math.Min(other, 99);
            else key = RankSameTeam * RankStep + Math.Min(same, 30) * 32 + Math.Min(other, 31);
            return cooldown ? key + CooldownKey : key;
        }

        /// <summary>
        /// Re-orders <paramref name="pool"/> in place by <see cref="Key"/> (a stable insertion sort: mercs of equal key keep the game's
        /// shuffled order). <paramref name="cooldown"/>[i] says whether pool[i] is on the bot's own cooldown (it moves with its merc);
        /// <paramref name="keys"/> is scratch of at least the pool's length. Never adds or removes an element; no allocation.
        /// </summary>
        internal static void Arrange(int[] pool, int own, UseTable use, bool[] cooldown, int duplicateMerc, int[] keys)
        {
            int n = pool.Length;
            for (int i = 0; i < n; i++) keys[i] = Key(pool[i], own, use, cooldown != null && cooldown[i], duplicateMerc);
            for (int i = 1; i < n; i++)
            {
                int k = keys[i], m = pool[i];
                bool c = cooldown != null && cooldown[i];
                int j = i - 1;
                while (j >= 0 && keys[j] > k)
                {
                    keys[j + 1] = keys[j];
                    pool[j + 1] = pool[j];
                    if (cooldown != null) cooldown[j + 1] = cooldown[j];
                    j--;
                }
                keys[j + 1] = k;
                pool[j + 1] = m;
                if (cooldown != null) cooldown[j + 1] = c;
            }
        }

        /// <summary>
        /// M2's question for a dead bot: is its merc <paramref name="own"/> worse than another merc of <paramref name="pool"/> that is
        /// not clashing (no one of its team uses it, not on its cooldown)? True when its merc is used by another player (or is on its
        /// cooldown) and the order would give a different, better merc that does not clash; false for the budgeted duplicate (its key
        /// is the best) and when no better merc exists (a short pool: no re-pick that changes nothing).
        /// </summary>
        internal static bool WantsRepick(int[] pool, int count, int own, UseTable use, bool[] cooldown, int duplicateMerc)
        {
            if (own <= 0 || pool == null) return false;
            int ownKey = -1;
            for (int i = 0; i < count; i++)
            {
                if (pool[i] == own)
                {
                    ownKey = Key(own, own, use, cooldown != null && cooldown[i], duplicateMerc);
                    break;
                }
            }
            if (ownKey < 0) ownKey = Key(own, own, use, false, duplicateMerc);   // not in the pool (any more): judged by its use
            if (ownKey < RankFree * RankStep) return false;                       // the duplicate, or its own merc no one else uses
            for (int i = 0; i < count; i++)
            {
                if (pool[i] == own) continue;
                int k = Key(pool[i], own, use, cooldown != null && cooldown[i], duplicateMerc);
                if (k < ownKey && k < NotClashingBelow) return true;
            }
            return false;
        }

        /// <summary>
        /// The duplicate's merc: the first merc of <paramref name="pool"/> (the game's shuffled order) that bots of the same team use and
        /// the player does not, on either team (the player's operator is never repeated); 0 = none.
        /// </summary>
        internal static int DuplicateTarget(int[] pool, int count, UseTable use)
        {
            for (int i = 0; i < count; i++)
            {
                int u = use.Find(pool[i]);
                if (u >= 0 && use.SameBots[u] > 0 && use.Same[u] == use.SameBots[u] && use.Human[u] == 0) return pool[i];
            }
            return 0;
        }

        /// <summary>The one decision per bot: true (this bot is the match's duplicate) when the match has none yet and the draw is under the chance.</summary>
        internal static bool DecideDuplicate(double draw, double chance, ref bool matchGranted)
        {
            if (matchGranted || chance <= 0 || !(draw < chance)) return false;
            matchGranted = true;
            return true;
        }

        // =========================================================================================== state

        internal const int DuplicateUndecided = 0, DuplicateNo = 1, DuplicateYes = 2;

        /// <summary>No death flagged yet (the trimmed BCL has no <c>long.MinValue</c>).</summary>
        internal const long NoEpisode = -0x7fffffffffffffffL - 1;

        /// <summary>One bot's memory for the match (weakly keyed by its PlayerComponent).</summary>
        internal sealed class BotState
        {
            public int Match = -1;
            public int Duplicate;          // DuplicateUndecided / No / Yes
            public int DuplicateMerc;
            public int[] Pool = new int[0];
            public int PoolCount;
            public long FlaggedEpisode = NoEpisode;
            public bool SeenAlive;         // seen playing (a ConfirmedMercId, or a live character) since the last flagged death
        }

        private sealed class MatchState
        {
            public WeakReference World;
            public int Number;
            public bool DuplicateGranted;
            public int PoolMax, PoolMin = 0x7fffffff, Orderings, RepicksClash, RepicksCooldown, Swaps, SwapsRouted;
            public int EmoteSeen, EmoteWith;
            public long Started, OrderCalls0, OrderTicks0, ClashCalls0, ClashTicks0, NextCalls0, NextTicks0;
            public readonly List<int> EmoteWithout = new List<int>();
            public readonly List<long> EmoteChecked = new List<long>();
            // The latest look at the match's players (from the last call): team, bot or player, the merc it plays or is about to.
            public int Players;
            public readonly string[] Squads = new string[MaxPlayers];
            public readonly bool[] Humans = new bool[MaxPlayers];
            public readonly int[] Mercs = new int[MaxPlayers];
            public bool Distinct;
            // Build 38: when the look was taken (Stopwatch), and whether it is the match end's own look (every player, whatever the switch).
            public long LookedAt;
            public bool FinalLook;
        }

        /// <summary>Per-thread scratch of one call (no allocation per call).</summary>
        private sealed class Scratch
        {
            public readonly UseTable Use = new UseTable();
            public int[] Keys = new int[64];
            public bool[] Cooldown = new bool[64];
            public readonly object[] Players = new object[MaxPlayers];
            public readonly string[] Squads = new string[MaxPlayers];
            public readonly bool[] Humans = new bool[MaxPlayers];
            public readonly int[] Mercs = new int[MaxPlayers];
            public int Count;

            public void Fit(int n)
            {
                if (Keys.Length < n)
                {
                    Keys = new int[n * 2];
                    Cooldown = new bool[n * 2];
                }
            }
        }

        private static Scratch Local()
        {
            Scratch s = scratch;
            if (s == null) scratch = s = new Scratch();
            return s;
        }

        // =========================================================================================== the IL entry points

        /// <summary>
        /// M1 (<c>AiUtils.GetAllowedBotMercs</c>' result, <paramref name="player"/> its argument): the same int[] re-ordered in place by
        /// <see cref="Arrange"/>, or <paramref name="mercs"/> unchanged (the switch off, another World, a pool of one, any failure).
        /// Also runs the once-per-start data line the first time it is called outside a CloseRoom bot loop for a bot that has a team.
        /// Never throws.
        /// </summary>
        public static object BotMercsOrder(object mercs, object player)
        {
            long started = Stopwatch.GetTimestamp();
            object result = OrderCore(mercs, player);
            Spent(ref orderCalls, ref orderTicks, ref orderMax, started, SlowOrder);
            return result;
        }

        private static object OrderCore(object mercs, object player)
        {
            try
            {
                int[] pool = mercs as int[];
                Bindings b = Bind(player);
                if (pool == null || b == null || player == null) return mercs;
                object world = b.World(player);
                if (world == null || !b.IsServer(world)) return mercs;
                Scratch s = Local();
                MatchState match;
                string squad;
                int own;
                if (!Gather(b, world, player, s, out squad, out own, out match)) return mercs;
                BotState state = State(player, match);
                lock (gate)
                {
                    match.Orderings++;
                    if (pool.Length > match.PoolMax) match.PoolMax = pool.Length;
                    if (pool.Length < match.PoolMin) match.PoolMin = pool.Length;
                }
                if (state.Pool.Length < pool.Length) state.Pool = new int[pool.Length];
                Array.Copy(pool, state.Pool, pool.Length);
                state.PoolCount = pool.Length;
                if (diagnostics && !diagnosticsDone && squad != null && !InRoom()) RunDiagnostics(b, world, player, pool.Length);
                if (!distinct || pool.Length < 2) return mercs;

                int duplicateMerc = DuplicateFor(state, match, pool, pool.Length, squad, s.Use);
                s.Fit(pool.Length);
                for (int i = 0; i < pool.Length; i++) s.Cooldown[i] = b.InCooldown(player, pool[i]);
                Arrange(pool, own, s.Use, s.Cooldown, duplicateMerc, s.Keys);
                return pool;
            }
            catch (Exception)
            {
                return mercs;
            }
        }

        /// <summary>
        /// M2 (<c>BT_Root.SelectedMercIsUnbalanced</c>' result, <paramref name="root"/> the bot's BT_Root): the game's true stays true;
        /// otherwise true only while the bot is dead (no character, or a dead one), at most once per death, when
        /// <see cref="WantsRepick"/> says its merc clashes (another player uses it beyond the duplicate budget, or it is on its own
        /// cooldown) and a better merc exists. Never throws.
        /// </summary>
        public static bool BotMercsClash(bool unbalanced, object root)
        {
            if (unbalanced || !distinct) return unbalanced;
            long started = Stopwatch.GetTimestamp();
            bool result = ClashCore(root);
            Spent(ref clashCalls, ref clashTicks, ref clashMax, started, SlowRepick);
            return result;
        }

        private static bool ClashCore(object root)
        {
            try
            {
                Bindings b = Bind(root);
                if (b == null || root == null) return false;
                object bb = b.RootBlackBoard(root);
                object player = bb == null ? null : b.BlackBoardPlayer(bb);
                if (player == null) return false;
                object character = b.BlackBoardCharacter(bb);
                if (character != null && !b.IsDead(character))
                {
                    BotState alive;
                    if (bots.TryGetValue(player, out alive)) alive.SeenAlive = true;
                    return false;   // never while it plays
                }
                object world = b.World(player);
                if (world == null || !b.IsServer(world)) return false;
                Scratch s = Local();
                MatchState match;
                string squad;
                int own;
                if (!Gather(b, world, player, s, out squad, out own, out match)) return false;
                if (character != null && diagnostics) CheckEmoteComponent(b, character, own, match);
                BotState state = State(player, match);
                long episode = character == null ? 0 : ((long)RuntimeHelpers.GetHashCode(character) << 32) | (uint)b.RespawnCount(character);
                if (!NewEpisode(state, character != null, episode) || state.PoolCount == 0) return false;
                s.Fit(state.PoolCount);
                bool ownCooldown = false;
                for (int i = 0; i < state.PoolCount; i++)
                {
                    s.Cooldown[i] = b.InCooldown(player, state.Pool[i]);
                    if (state.Pool[i] == own) ownCooldown = s.Cooldown[i];
                }
                int duplicateMerc = state.Duplicate == DuplicateYes ? state.DuplicateMerc : 0;
                if (!WantsRepick(state.Pool, state.PoolCount, own, s.Use, s.Cooldown, duplicateMerc)) return false;
                state.FlaggedEpisode = episode;
                state.SeenAlive = false;
                lock (gate)
                {
                    if (ownCooldown)
                    {
                        match.RepicksCooldown++;
                        totalRepicksCooldown++;
                    }
                    else
                    {
                        match.RepicksClash++;
                        totalRepicksClash++;
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// M3 (<c>PlayerComponent.FindNextAvailableMercId</c>' result, <paramref name="player"/> the player it ran for): for a bot,
        /// the first merc of M1's order (the game's <c>GetAllowedBotMercs</c>, re-ordered) that is not on its cooldown, when its key
        /// is better than the game's merc; the game's result for the player, another World, the switch off, or any failure.
        /// Counted as a cooldown swap either way. Never throws.
        /// </summary>
        public static int BotMercsNext(int merc, object player)
        {
            if (!distinct) return merc;
            long started = Stopwatch.GetTimestamp();
            int result = NextCore(merc, player);
            Spent(ref nextCalls, ref nextTicks, ref nextMax, started, SlowSwap);
            return result;
        }

        private static int NextCore(int merc, object player)
        {
            try
            {
                Bindings b = Bind(player);
                if (b == null || player == null || !b.IsAI(player)) return merc;
                object world = b.World(player);
                if (world == null || !b.IsServer(world)) return merc;
                int[] ordered = b.AllowedBotMercs(player) as int[];   // M1 runs inside (the same thread; its scratch is done with)
                Scratch s = Local();
                MatchState match;
                string squad;
                int own;
                if (!Gather(b, world, player, s, out squad, out own, out match)) return merc;
                BotState state = State(player, match);
                int duplicateMerc = state.Duplicate == DuplicateYes ? state.DuplicateMerc : 0;
                int chosen = merc;
                if (ordered != null)
                {
                    int gameKey = merc > 0 ? Key(merc, own, s.Use, b.InCooldown(player, merc), duplicateMerc) : 0x7fffffff;
                    foreach (int m in ordered)
                    {
                        if (b.InCooldown(player, m)) continue;
                        if (Key(m, own, s.Use, false, duplicateMerc) < gameKey) chosen = m;
                        break;
                    }
                }
                lock (gate)
                {
                    match.Swaps++;
                    totalSwaps++;
                    if (chosen != merc)
                    {
                        match.SwapsRouted++;
                        totalSwapsRouted++;
                    }
                }
                return chosen;
            }
            catch (Exception)
            {
                return merc;
            }
        }

        /// <summary>
        /// The host's match clock changed period (on the game thread): when a match ended (an even period), its operators line now.
        /// Never throws.
        /// </summary>
        public static void MatchPeriodChanged(int before, int now)
        {
            try
            {
                if (now % 2 != 0) return;
                MatchState m;
                lock (gate)
                {
                    m = current;
                }
                if (m != null) LookAtTheEnd(m);
                string line;
                lock (gate)
                {
                    line = CloseMatchLocked();
                }
                if (line != null) Info(line);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 38, at the match end on the game thread: one look at every player of the match's GS World (each one's ConfirmedMercId,
        /// else the merc it is about to play), whatever <c>distinctOperators</c> says, so the operators line's "distinct" is counted
        /// over the same moment in every match. Build 37 kept the last look a hook took, and with the switch off the re-pick and swap
        /// hooks return before they look, so its lists came from different moments and an A/B's counts were not comparable. Keeps the
        /// last look when the World or the players cannot be read. Never throws.
        /// </summary>
        private static void LookAtTheEnd(MatchState m)
        {
            try
            {
                Bindings b = bound;
                object world = m.World == null ? null : m.World.Target;
                if (b == null || world == null) return;
                object multiplayer = b.Multiplayer(world);
                IEnumerable players = multiplayer == null ? null : b.ActivePlayers(multiplayer) as IEnumerable;
                if (players == null) return;
                var squads = new string[MaxPlayers];
                var humans = new bool[MaxPlayers];
                var mercs = new int[MaxPlayers];
                int count = 0;
                foreach (object q in players)
                {
                    if (q == null) continue;
                    if (count >= MaxPlayers) break;
                    bool ai = b.IsAI(q);
                    int confirmed = b.ConfirmedMercId(q), pending = ai ? b.MercId(q) : b.PreselectedMercId(q);
                    if (!ai && pending <= 0) pending = b.MercId(q);
                    squads[count] = b.Squad(q) as string;
                    humans[count] = !ai;
                    mercs[count] = confirmed > 0 ? confirmed : pending;
                    count++;
                }
                if (count == 0) return;
                lock (gate)
                {
                    m.Players = count;
                    Array.Copy(squads, m.Squads, count);
                    Array.Copy(humans, m.Humans, count);
                    Array.Copy(mercs, m.Mercs, count);
                    m.LookedAt = Stopwatch.GetTimestamp();
                    m.FinalLook = true;
                }
            }
            catch (Exception)
            {
            }
        }

        // =========================================================================================== the match

        private static bool InRoom()
        {
            Func<bool> f = InSpawnRoom;
            try
            {
                return f != null && f();
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// M2's once-per-death rule: with a character, a death is its identity and respawn count (a new one each life); without one
        /// (<c>BB.Character</c> follows the active character, which may be gone while the bot is dead), a death is new when nothing
        /// was flagged yet or the bot was seen playing since the last flag (<see cref="BotState.SeenAlive"/>: its ConfirmedMercId in
        /// any bot's look at the match, or a live character in M2).
        /// </summary>
        internal static bool NewEpisode(BotState state, bool hasCharacter, long episode)
        {
            if (state.FlaggedEpisode == NoEpisode) return true;
            if (hasCharacter) return state.FlaggedEpisode != episode;
            return state.FlaggedEpisode != episode || state.SeenAlive;
        }

        private static BotState State(object player, MatchState match)
        {
            BotState state = bots.GetValue(player, k => new BotState());
            if (state.Match != match.Number)
            {
                state.Match = match.Number;
                state.Duplicate = DuplicateUndecided;
                state.DuplicateMerc = 0;
                state.PoolCount = 0;
                state.FlaggedEpisode = NoEpisode;
                state.SeenAlive = false;
            }
            return state;
        }

        /// <summary>
        /// The duplicate of this bot: decided once per bot per match, when it has a team and a bot of its team uses a merc of its pool
        /// (before that it stays undecided); the memoized merc while the decision holds; 0 otherwise.
        /// </summary>
        private static int DuplicateFor(BotState state, MatchState match, int[] pool, int count, string squad, UseTable use)
        {
            if (state.Duplicate == DuplicateUndecided && squad != null)
            {
                int target = DuplicateTarget(pool, count, use);
                if (target > 0)
                {
                    double chance = DuplicateChance;
                    Func<double> d = Draw;
                    double draw;
                    if (d != null) draw = d();
                    else lock (gate) draw = random.NextDouble();
                    string line = null;
                    lock (gate)
                    {
                        bool granted = match.DuplicateGranted;
                        if (DecideDuplicate(draw, chance, ref granted))
                        {
                            match.DuplicateGranted = true;
                            state.Duplicate = DuplicateYes;
                            state.DuplicateMerc = target;
                            duplicatesGranted++;
                            // Build 37: the grant itself (the owner's build-36 log showed a same-team pair and "granted 1", not which).
                            if (operatorLines < OperatorLineLimit) line = GrantLine(match.Number, squad, target, draw, chance);
                        }
                        else
                        {
                            state.Duplicate = DuplicateNo;
                        }
                    }
                    if (line != null) Info(line);
                }
            }
            return state.Duplicate == DuplicateYes ? state.DuplicateMerc : 0;
        }

        /// <summary>"bots: operators: the same-team duplicate of match 1 is granted: a bot of Arc may play merc 11, which a teammate bot plays (draw 0.0123 under the chance 0.02; at most one per match)". Team and merc only.</summary>
        internal static string GrantLine(int match, string squad, int merc, double draw, double chance)
        {
            return "bots: operators: the same-team duplicate of match " + match.ToString(CultureInfo.InvariantCulture) + " is granted: a bot of " + (squad ?? "(no team)") +
                   " may play merc " + merc.ToString(CultureInfo.InvariantCulture) + ", which a teammate bot plays (draw " + draw.ToString("0.0000", CultureInfo.InvariantCulture) +
                   " under the chance " + chance.ToString("0.###", CultureInfo.InvariantCulture) + "; at most one per match) (patch 'botmercs')";
        }

        /// <summary>
        /// Looks at every active player of the bot's match once: fills the use table seen from <paramref name="bot"/> (its own entry
        /// left out; the budgeted duplicate's own use of its merc left out, so its teammate is not pushed away; the player's operator
        /// left out when <c>avoidPlayerOperator</c> is false) and the match's latest look (for the operators line). The match state
        /// follows the World: a new GS World closes the previous match's line first. False when the members are missing.
        /// </summary>
        private static bool Gather(Bindings b, object world, object bot, Scratch s, out string squad, out int own, out MatchState match)
        {
            squad = null;
            own = 0;
            match = null;
            object multiplayer = b.Multiplayer(world);
            IEnumerable players = multiplayer == null ? null : b.ActivePlayers(multiplayer) as IEnumerable;
            if (players == null) return false;
            s.Count = 0;
            foreach (object q in players)
            {
                if (q == null) continue;
                if (s.Count >= MaxPlayers) break;
                s.Players[s.Count++] = q;
            }
            squad = b.Squad(bot) as string;
            own = b.MercId(bot);
            s.Use.Clear();
            bool avoid = avoidPlayer;
            for (int i = 0; i < s.Count; i++)
            {
                object q = s.Players[i];
                bool ai = b.IsAI(q);
                string qs = b.Squad(q) as string;
                int confirmed = b.ConfirmedMercId(q), pending = ai ? b.MercId(q) : b.PreselectedMercId(q);
                if (!ai && pending <= 0) pending = b.MercId(q);
                s.Squads[i] = qs;
                s.Humans[i] = !ai;
                s.Mercs[i] = confirmed > 0 ? confirmed : pending;
                s.Players[i] = null;   // nothing kept past this call
                BotState qState = null;
                if (ai && bots.TryGetValue(q, out qState) && confirmed > 0) qState.SeenAlive = true;   // spawned (0 again after a death)
                if (ReferenceEquals(q, bot)) continue;
                if (!ai && !avoid) continue;
                int sanctioned = qState != null && qState.Duplicate == DuplicateYes ? qState.DuplicateMerc : 0;
                bool same = squad != null && string.Equals(squad, qs, StringComparison.Ordinal);
                if (confirmed > 0 && confirmed != sanctioned) s.Use.Add(confirmed, same, ai);
                if (pending > 0 && pending != confirmed && pending != sanctioned) s.Use.Add(pending, same, ai);
            }
            string line = null;
            lock (gate)
            {
                if (current == null || !ReferenceEquals(current.World.Target, world))
                {
                    if (closedWorld != null && ReferenceEquals(closedWorld.Target, world)) return false;   // a dead bot's refresh after the end
                    line = CloseMatchLocked();
                    current = new MatchState { World = new WeakReference(world), Number = NextMatchNumber(), Started = Stopwatch.GetTimestamp(),
                                               OrderCalls0 = orderCalls, OrderTicks0 = orderTicks, ClashCalls0 = clashCalls, ClashTicks0 = clashTicks,
                                               NextCalls0 = nextCalls, NextTicks0 = nextTicks };
                    orderMax = clashMax = nextMax = 0;
                }
                match = current;
                match.Players = s.Count;
                match.Distinct = distinct;
                match.LookedAt = Stopwatch.GetTimestamp();
                for (int i = 0; i < s.Count; i++)
                {
                    match.Squads[i] = s.Squads[i];
                    match.Humans[i] = s.Humans[i];
                    match.Mercs[i] = s.Mercs[i];
                }
            }
            if (line != null) Info(line);
            return true;
        }

        private static int NextMatchNumber()
        {
            Func<int> period = MatchPeriod;
            int p = 0;
            try
            {
                if (period != null) p = period();
            }
            catch (Exception)
            {
                p = 0;
            }
            matchCounter++;
            return p > 0 ? (p + 1) / 2 : matchCounter;
        }

        /// <summary>Under <see cref="gate"/>: the current match's operators line (null when there is none or the limit is reached); the match is closed.</summary>
        private static string CloseMatchLocked()
        {
            MatchState m = current;
            current = null;
            if (m == null) return null;
            closedWorld = m.World;
            if (m.Players == 0) return null;
            matchesLogged++;
            string line = OperatorsLine(m, out bool hasDuplicate, out bool allDistinct);
            if (hasDuplicate) matchesWithDuplicate++;
            if (allDistinct) totalDistinctMatches++;
            if (operatorLines >= OperatorLineLimit) return null;
            operatorLines++;
            return line;
        }

        /// <summary>
        /// "bots: operators match 3: Arc [4, 9, player merc 12, 17], Korp [2, 5, 8, 21]; distinct 7/7 bots; same-team duplicates 0
        /// (chance 0.02 per bot, granted 0); realized so far 1 of 3 matches (33.3 %); pool 21 (the game's allowed mercs); re-picks
        /// while dead: clash 1, cooldown 0; cooldown swaps 0 (routed 0); orderings 9; ..." (merc ids and team names only).
        /// </summary>
        private static string OperatorsLine(MatchState m, out bool hasDuplicate, out bool allDistinct)
        {
            var sb = new StringBuilder(256);
            sb.Append("bots: operators match ").Append(m.Number.ToString(CultureInfo.InvariantCulture)).Append(": ");
            var teams = new List<string>(2);
            for (int i = 0; i < m.Players; i++)
            {
                string t = m.Squads[i] ?? "(no team)";
                if (!teams.Contains(t)) teams.Add(t);
            }
            int bots = 0, botsDistinct = 0, duplicates = 0;
            for (int t = 0; t < teams.Count; t++)
            {
                if (t > 0) sb.Append(", ");
                sb.Append(teams[t]).Append(" [");
                bool first = true;
                for (int i = 0; i < m.Players; i++)
                {
                    if ((m.Squads[i] ?? "(no team)") != teams[t]) continue;
                    if (!first) sb.Append(", ");
                    first = false;
                    if (m.Humans[i]) sb.Append("player merc ");
                    sb.Append(m.Mercs[i].ToString(CultureInfo.InvariantCulture));
                }
                sb.Append(']');
            }
            for (int i = 0; i < m.Players; i++)
            {
                if (m.Humans[i]) continue;
                bots++;
                bool unique = m.Mercs[i] > 0, sameTeamTwin = false;
                for (int j = 0; j < m.Players; j++)
                {
                    if (j == i || m.Mercs[j] != m.Mercs[i]) continue;
                    unique = false;
                    if (string.Equals(m.Squads[i], m.Squads[j], StringComparison.Ordinal)) sameTeamTwin = true;
                }
                if (unique) botsDistinct++;
                if (sameTeamTwin) duplicates++;
            }
            hasDuplicate = duplicates > 0;
            allDistinct = bots > 0 && botsDistinct == bots;
            int realized = matchesWithDuplicate + (hasDuplicate ? 1 : 0);
            sb.Append("; distinct ").Append(botsDistinct.ToString(CultureInfo.InvariantCulture)).Append('/').Append(bots.ToString(CultureInfo.InvariantCulture))
              .Append(" bots (an operator no other player plays; snapshot at +")
              .Append((m.LookedAt > m.Started ? (m.LookedAt - m.Started) / (double)Stopwatch.Frequency : 0).ToString("0.0", CultureInfo.InvariantCulture))
              .Append(m.FinalLook ? " s, at the match end)" : " s, the last look a hook took)");
            // Build 41 (the tester's build-40 report, 6.10: "0 of 1 matches"): singular for 1.
            sb.Append("; same-team duplicates ").Append(duplicates.ToString(CultureInfo.InvariantCulture)).Append(duplicates == 1 ? " bot (chance " : " bots (chance ")
              .Append(DuplicateChance.ToString("0.###", CultureInfo.InvariantCulture)).Append(" per bot, granted ")
              .Append(m.DuplicateGranted ? "1" : "0").Append("); realized so far ").Append(realized.ToString(CultureInfo.InvariantCulture))
              .Append(" of ").Append(matchesLogged.ToString(CultureInfo.InvariantCulture)).Append(matchesLogged == 1 ? " match (" : " matches (")
              .Append((100.0 * realized / Math.Max(1, matchesLogged)).ToString("0.0", CultureInfo.InvariantCulture)).Append(" %)");
            sb.Append("; pool ").Append(m.PoolMax == 0 ? "not seen" : (m.PoolMin == m.PoolMax ? m.PoolMax.ToString(CultureInfo.InvariantCulture)
                                                                         : m.PoolMin.ToString(CultureInfo.InvariantCulture) + "-" + m.PoolMax.ToString(CultureInfo.InvariantCulture)))
              .Append(" (the game's allowed mercs per bot)");
            sb.Append("; re-picks while dead: clash ").Append(m.RepicksClash.ToString(CultureInfo.InvariantCulture)).Append(", cooldown ")
              .Append(m.RepicksCooldown.ToString(CultureInfo.InvariantCulture));
            sb.Append("; cooldown swaps ").Append(m.Swaps.ToString(CultureInfo.InvariantCulture)).Append(" (routed ")
              .Append(m.SwapsRouted.ToString(CultureInfo.InvariantCulture)).Append(')');
            sb.Append("; orderings ").Append(m.Orderings.ToString(CultureInfo.InvariantCulture));
            if (m.EmoteSeen > 0)
            {
                sb.Append("; CharacterEmoteComponent on ").Append(m.EmoteWith.ToString(CultureInfo.InvariantCulture)).Append(" of ")
                  .Append(m.EmoteSeen.ToString(CultureInfo.InvariantCulture)).Append(" bot characters seen");
                if (m.EmoteWithout.Count > 0) sb.Append(" (without: mercs ").Append(string.Join(", ", m.EmoteWithout.ConvertAll(x => x.ToString(CultureInfo.InvariantCulture)).ToArray())).Append(')');
            }
            // Build 37: what the three hooks cost on the game thread during the match (the order's includes the once-per-start data
            // line when it ran in this match).
            double seconds = (Stopwatch.GetTimestamp() - m.Started) / (double)Stopwatch.Frequency;
            sb.Append("; cost: order ");
            AppendCost(sb, orderCalls - m.OrderCalls0, orderTicks - m.OrderTicks0, orderMax, seconds);
            sb.Append(", re-pick check ");
            AppendCost(sb, clashCalls - m.ClashCalls0, clashTicks - m.ClashTicks0, clashMax, seconds);
            sb.Append(", cooldown swap ");
            AppendCost(sb, nextCalls - m.NextCalls0, nextTicks - m.NextTicks0, nextMax, seconds);
            sb.Append(m.Distinct ? "; " + DistinctKey + " true" : "; " + DistinctKey + " false: the game's own order");
            if (!avoidPlayer) sb.Append(", " + AvoidPlayerKey + " false");
            sb.Append(" (patch 'botmercs')");
            return sb.ToString();
        }

        /// <summary>"312 calls 4.10 ms (max 0.30 ms, 0.015 ms per second of the match)".</summary>
        internal static void AppendCost(StringBuilder sb, long calls, long ticks, long maxTicks, double matchSeconds)
        {
            double ms = ticks * 1000.0 / Stopwatch.Frequency, max = maxTicks * 1000.0 / Stopwatch.Frequency;
            sb.Append(calls.ToString(CultureInfo.InvariantCulture)).Append(" calls ").Append(ms.ToString("0.00", CultureInfo.InvariantCulture))
              .Append(" ms (max ").Append(max.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms");
            if (matchSeconds > 0) sb.Append(", ").Append((ms / matchSeconds).ToString("0.000", CultureInfo.InvariantCulture)).Append(" ms per second of the match");
            sb.Append(')');
        }

        /// <summary>"bot operators: 3 matches, all bots distinct in 2, same-team duplicates in 1 (granted 1), re-picks while dead 4 (clash 3, cooldown 1), cooldown swaps 0 (routed 0); embedded.bots.distinctOperators true".</summary>
        public static string Describe()
        {
            lock (gate)
            {
                string settings = DistinctKey + " " + (distinct ? "true" : "false") + ", " + AvoidPlayerKey + " " + (avoidPlayer ? "true" : "false") + ", " +
                                  DuplicateChanceKey + " " + DuplicateChance.ToString("0.###", CultureInfo.InvariantCulture);
                if (matchesLogged == 0 && current == null) return "bot operators: no bot match yet (or no 'botmercs' patch); " + settings;
                return "bot operators: " + matchesLogged.ToString(CultureInfo.InvariantCulture) + (matchesLogged == 1 ? " match" : " matches") + " ended" + (current != null ? " and one in progress" : "") +
                       ", all bots distinct in " + totalDistinctMatches.ToString(CultureInfo.InvariantCulture) + ", same-team duplicates in " +
                       matchesWithDuplicate.ToString(CultureInfo.InvariantCulture) + " (granted " + duplicatesGranted.ToString(CultureInfo.InvariantCulture) +
                       "), re-picks while dead " + (totalRepicksClash + totalRepicksCooldown).ToString(CultureInfo.InvariantCulture) + " (clash " +
                       totalRepicksClash.ToString(CultureInfo.InvariantCulture) + ", cooldown " + totalRepicksCooldown.ToString(CultureInfo.InvariantCulture) +
                       "), cooldown swaps " + totalSwaps.ToString(CultureInfo.InvariantCulture) + " (routed " + totalSwapsRouted.ToString(CultureInfo.InvariantCulture) +
                       "); " + settings;
            }
        }

        /// <summary>Tests: forget the state, the counters, the bindings and the settings.</summary>
        internal static void Reset()
        {
            lock (gate)
            {
                bots = new ConditionalWeakTable<object, BotState>();
                current = null;
                closedWorld = null;
                matchCounter = matchesLogged = matchesWithDuplicate = duplicatesGranted = operatorLines = 0;
                totalRepicksClash = totalRepicksCooldown = totalSwaps = totalSwapsRouted = totalDistinctMatches = 0;
                orderCalls = orderTicks = orderMax = clashCalls = clashTicks = clashMax = nextCalls = nextTicks = nextMax = 0;
                bindFailedLogged = diagnosticsDone = false;
                random = new Random(Environment.TickCount);
            }
            bound = null;
            bindTried = false;
            distinct = avoidPlayer = true;
            diagnostics = false;
            Interlocked.Exchange(ref duplicateBits, BitConverter.DoubleToInt64Bits(DefaultDuplicateChance));
            Draw = null;
            InSpawnRoom = null;
            MatchPeriod = null;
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

        /// <summary>The helper type patch 'botmercs' adds to Game.dll: the IL entry points and the accessors the host binds.</summary>
        public const string AccessorType = "Game.McvsBotMercs";

        /// <summary>
        /// The game members the hooks read, as delegates over the typed accessors patch 'botmercs' emits into Game.dll
        /// (<see cref="AccessorType"/>: e.g. <c>public static int MercId(object p) =&gt; ((PlayerComponent)p).MercId;</c>), bound
        /// once per process with <c>Delegate.CreateDelegate</c> (exact signatures over <c>object</c>): no reflection and no
        /// allocation per call. The game's trimmed mscorlib on Android has <c>Type.MakeGenericType</c>,
        /// <c>MethodInfo.MakeGenericMethod</c> and <c>GetGenericArguments</c> only as throwing stubs, so a delegate over the game's own
        /// types cannot be made here; the patch makes the typed calls instead. A wrong object type is an InvalidCastException,
        /// which every entry point catches (the game's result). <see cref="AccessorNames"/> lists them for the patch and the tests.
        /// </summary>
        internal sealed class Bindings
        {
            public Func<object, object> World, Multiplayer, ActivePlayers, Squad, RootBlackBoard, BlackBoardPlayer, BlackBoardCharacter, AllowedBotMercs;
            public Func<object, bool> IsServer, IsAI, IsDead;
            public Func<object, int> MercId, ConfirmedMercId, PreselectedMercId, RespawnCount;
            public Func<object, int, bool> InCooldown;
            public Func<string, Type> Resolve;

            /// <summary>Binds every accessor of <see cref="AccessorType"/> through <paramref name="resolve"/>; null (and the problems) when one is missing.</summary>
            public static Bindings Create(Func<string, Type> resolve, List<string> problems)
            {
                Type helper = resolve(AccessorType);
                if (helper == null)
                {
                    problems.Add(AccessorType + " not found (no 'botmercs' patch in Game.dll)");
                    return null;
                }
                var b = new Bindings { Resolve = resolve };
                b.World = (Func<object, object>)Bind(helper, "World", typeof(Func<object, object>), problems);
                b.IsServer = (Func<object, bool>)Bind(helper, "IsServer", typeof(Func<object, bool>), problems);
                b.Multiplayer = (Func<object, object>)Bind(helper, "Multiplayer", typeof(Func<object, object>), problems);
                b.ActivePlayers = (Func<object, object>)Bind(helper, "ActivePlayers", typeof(Func<object, object>), problems);
                b.Squad = (Func<object, object>)Bind(helper, "Squad", typeof(Func<object, object>), problems);
                b.IsAI = (Func<object, bool>)Bind(helper, "IsAI", typeof(Func<object, bool>), problems);
                b.MercId = (Func<object, int>)Bind(helper, "MercId", typeof(Func<object, int>), problems);
                b.ConfirmedMercId = (Func<object, int>)Bind(helper, "ConfirmedMercId", typeof(Func<object, int>), problems);
                b.PreselectedMercId = (Func<object, int>)Bind(helper, "PreselectedMercId", typeof(Func<object, int>), problems);
                b.InCooldown = (Func<object, int, bool>)Bind(helper, "InCooldown", typeof(Func<object, int, bool>), problems);
                b.RootBlackBoard = (Func<object, object>)Bind(helper, "RootBlackBoard", typeof(Func<object, object>), problems);
                b.BlackBoardPlayer = (Func<object, object>)Bind(helper, "BlackBoardPlayer", typeof(Func<object, object>), problems);
                b.BlackBoardCharacter = (Func<object, object>)Bind(helper, "BlackBoardCharacter", typeof(Func<object, object>), problems);
                b.IsDead = (Func<object, bool>)Bind(helper, "IsDead", typeof(Func<object, bool>), problems);
                b.RespawnCount = (Func<object, int>)Bind(helper, "RespawnCount", typeof(Func<object, int>), problems);
                b.AllowedBotMercs = (Func<object, object>)Bind(helper, "AllowedBotMercs", typeof(Func<object, object>), problems);
                return problems.Count == 0 ? b : null;
            }

            private static Delegate Bind(Type helper, string name, Type delegateType, List<string> problems)
            {
                Type[] parameters = delegateType == typeof(Func<object, int, bool>) ? new[] { typeof(object), typeof(int) } : new[] { typeof(object) };
                MethodInfo m = helper.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, parameters, null);
                Delegate d = m == null ? null : Delegate.CreateDelegate(delegateType, m, false);
                if (d == null) problems.Add(AccessorType + "." + name + " not found with the signature of " + delegateType.Name);
                return d;
            }
        }

        /// <summary>The accessors <see cref="Bindings"/> binds (patch 'botmercs' emits them; a test checks both lists).</summary>
        internal static readonly string[] AccessorNames =
        {
            "World", "IsServer", "Multiplayer", "ActivePlayers", "Squad", "IsAI", "MercId", "ConfirmedMercId", "PreselectedMercId", "InCooldown",
            "RootBlackBoard", "BlackBoardPlayer", "BlackBoardCharacter", "IsDead", "RespawnCount", "AllowedBotMercs",
        };

        /// <summary>
        /// The bindings, made once from the runtime types of the first object the IL passes (its Game.dll, and the Gameloft.Engine.dll
        /// of <c>Component.World</c>'s type); null when a member is missing (one log line; every hook then returns the game's result).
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
                    Func<string, Type> resolve = RuntimeResolver(sample.GetType().Assembly);
                    bound = Bindings.Create(resolve, problems);
                }
                catch (Exception ex)
                {
                    problems.Add(ex.GetType().Name + ": " + ex.Message);
                    bound = null;
                }
                if (bound == null && !bindFailedLogged)
                {
                    bindFailedLogged = true;
                    line = "bots: operators: the game's members were not found (" + string.Join("; ", problems.ToArray()) +
                           "): the game's own operator choice (patch 'botmercs' inert)";
                }
                b = bound;
            }
            if (line != null) Info(line);
            return b;
        }

        /// <summary>
        /// Type names looked up in Game.dll (the given assembly), then in Gameloft.Engine.dll (<c>Component</c>'s assembly) and
        /// Gameloft.Templates.dll (the assembly of <c>GameObject.Template</c>'s type). The embedded BCL is trimmed: only
        /// <c>Assembly.GetType(string)</c> is used.
        /// </summary>
        internal static Func<string, Type> RuntimeResolver(Assembly game)
        {
            Assembly engine = null, templates = null;
            Type component = game.GetType("Game.PlayerComponent");
            for (Type t = component; t != null && engine == null; t = t.BaseType)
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

        // =========================================================================================== the one-time data line

        /// <summary>
        /// Once per start (settings <c>embedded.bots.dataDiagnostics</c>), at the first M1 call outside a CloseRoom bot loop for a bot
        /// with a team (the PreBattle re-pick): one <c>bots: data</c> line with the data parts 2-4 of build 36 depend on, each part read
        /// by plain reflection on its own (a missing one says so), and the time it took. Data only: table sizes and column names, the
        /// difficulty steps, the bot's cooldown and respawn delay, DefaultProfile.tx's size and component types; no player name, id or
        /// profile value (only counts of the bot profile's mercs).
        /// </summary>
        private static void RunDiagnostics(Bindings b, object world, object player, int poolLength)
        {
            lock (gate)
            {
                if (diagnosticsDone) return;
                diagnosticsDone = true;
            }
            long started = Stopwatch.GetTimestamp();
            var sb = new StringBuilder(512);
            sb.Append("bots: data (once per start, at the first bot's operator choice in PreBattle): ");
            Func<string, Type> resolve = b.Resolve;
            Part(sb, "the bot's pool", () => poolLength.ToString(CultureInfo.InvariantCulture) + " mercs (the game's allowed mercs for this bot)");
            Part(sb, "AI tables", () => AiTables(resolve));
            Part(sb, "the bot profile's mercs", () => ProfileMercs(resolve, world, player));
            Part(sb, "AgentSelectCooldown", () =>
            {
                object time = Read(player, "AgentSelectCooldown");
                return Convert.ToSingle(Read(time, "Seconds"), CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.InvariantCulture) + " s";
            });
            Part(sb, "IsOffline on the GS World", () => Convert.ToBoolean(Read(b.Multiplayer(world), "IsOffline"), CultureInfo.InvariantCulture) ? "true" : "false");
            Part(sb, "this bot's TimeBeforeRespawning", () =>
                Convert.ToSingle(Read(Read(player, "BtRoot"), "TimeBeforeRespawning"), CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.InvariantCulture) + " s");
            Part(sb, "LoadExcel table", () => LoadExcelTable(Read(Read(player, "BtRoot"), "BB")));
            long profileStarted = Stopwatch.GetTimestamp();
            string profileText = null;
            Part(sb, "DefaultProfile.tx", () => profileText = DefaultProfile(resolve));
            double profileMs = (Stopwatch.GetTimestamp() - profileStarted) * 1000.0 / Stopwatch.Frequency;
            if (profileText != null) sb.Append(" (" + profileMs.ToString("0.0", CultureInfo.InvariantCulture) + " ms)");
            double ms = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            sb.Append("; ").Append(ms.ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms on thread ")
              .Append(Thread.CurrentThread.ManagedThreadId.ToString(CultureInfo.InvariantCulture)).Append(" (patch 'botmercs'; ").Append(DiagnosticsKey).Append(" true)");
            Info(sb.ToString());
        }

        private static void Part(StringBuilder sb, string what, Func<string> read)
        {
            if (sb[sb.Length - 2] != ':') sb.Append("; ");
            sb.Append(what).Append(' ');
            try
            {
                sb.Append(read());
            }
            catch (Exception ex)
            {
                Exception e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                sb.Append("not read (").Append(e.GetType().Name).Append(')');
            }
        }

        private static object Read(object target, string name)
        {
            if (target == null) throw new InvalidOperationException("null");
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(target, null);
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(target);
            }
            throw new InvalidOperationException(target.GetType().Name + "." + name + " not found");
        }

        /// <summary>"AllowedBots 30 rows (21 allowed); BotDifficulty 10 rows, columns [...], TimeToRespawn 5-9 s; PVPBots 8 steps (MMR:difficulty 0:1, 800:2, ...)".</summary>
        private static string AiTables(Func<string, Type> resolve)
        {
            Type paths = resolve("Game.DatabasePaths"), database = resolve("Gameloft.Engine.Database");
            string path = (string)paths.GetProperty("AiDatabase", BindingFlags.Static | BindingFlags.Public).GetValue(null, null);
            object db = database.GetMethod("GetDatabase", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(string) }, null).Invoke(null, new object[] { path });
            if (db == null) return "(no AI database)";
            var tables = Read(db, "Tables") as IDictionary;
            if (tables == null) return "(no tables)";
            var sb = new StringBuilder();
            object allowed = tables.Contains("AllowedBots") ? tables["AllowedBots"] : null;
            if (allowed == null) sb.Append("AllowedBots missing");
            else
            {
                var rows = (object[][])Read(allowed, "Rows");
                int yes = 0;
                foreach (object[] row in rows) if (row != null && row.Length > 1 && Truthy(row[1])) yes++;
                sb.Append("AllowedBots ").Append(rows.Length.ToString(CultureInfo.InvariantCulture)).Append(" rows (")
                  .Append(yes.ToString(CultureInfo.InvariantCulture)).Append(" allowed)");
            }
            object difficulty = tables.Contains("BotDifficulty") ? tables["BotDifficulty"] : null;
            if (difficulty == null) sb.Append(", BotDifficulty missing");
            else
            {
                var fields = (string[])Read(difficulty, "Fields");
                var rows = (object[][])Read(difficulty, "Rows");
                sb.Append(", BotDifficulty ").Append(rows.Length.ToString(CultureInfo.InvariantCulture)).Append(" rows, columns [")
                  .Append(string.Join(", ", fields)).Append(']');
                int respawn = Array.IndexOf(fields, "TimeToRespawn");
                if (respawn >= 0)
                {
                    float lo = 3.4e38f, hi = -3.4e38f;
                    foreach (object[] row in rows)
                    {
                        if (row == null || row.Length <= respawn) continue;
                        float v = Convert.ToSingle(row[respawn], CultureInfo.InvariantCulture);
                        lo = Math.Min(lo, v);
                        hi = Math.Max(hi, v);
                    }
                    if (lo <= hi) sb.Append(", TimeToRespawn ").Append(lo.ToString("0.##", CultureInfo.InvariantCulture)).Append('-')
                                    .Append(hi.ToString("0.##", CultureInfo.InvariantCulture)).Append(" s");
                }
            }
            object pvp = tables.Contains("PVPBots") ? tables["PVPBots"] : null;
            if (pvp == null) sb.Append(", PVPBots missing");
            else
            {
                var fields = (string[])Read(pvp, "Fields");
                var rows = (object[][])Read(pvp, "Rows");
                int mmr = Array.IndexOf(fields, "MMR"), level = Array.IndexOf(fields, "Difficulty");
                sb.Append(", PVPBots ").Append(rows.Length.ToString(CultureInfo.InvariantCulture)).Append(" steps");
                if (mmr >= 0 && level >= 0)
                {
                    sb.Append(" (MMR:difficulty");
                    int shown = 0;
                    foreach (object[] row in rows)
                    {
                        if (row == null || row.Length <= Math.Max(mmr, level)) continue;
                        if (shown++ >= 20)
                        {
                            sb.Append(" ...");
                            break;
                        }
                        sb.Append(' ').Append(Convert.ToString(row[mmr], CultureInfo.InvariantCulture)).Append(':').Append(Convert.ToString(row[level], CultureInfo.InvariantCulture));
                    }
                    sb.Append(')');
                }
            }
            return sb.ToString();
        }

        private static bool Truthy(object value)
        {
            if (value is bool) return (bool)value;
            if (value is string) return string.Equals((string)value, "true", StringComparison.OrdinalIgnoreCase) || (string)value == "1";
            try
            {
                return Convert.ToDouble(value, CultureInfo.InvariantCulture) != 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>"23 entries, 21 unlocked, 21 displayed" (counts of the bot profile's merc entries; the profile is a copy of the player's).</summary>
        private static string ProfileMercs(Func<string, Type> resolve, object world, object player)
        {
            object profile = Read(player, "Profile");
            var list = Read(profile, "Mercs") as IEnumerable;
            int entries = 0, unlocked = 0;
            if (list != null)
            {
                foreach (object merc in list)
                {
                    if (merc == null || (Read(merc, "Id") as string) == "0") continue;
                    entries++;
                    if (!(bool)Read(merc, "Locked")) unlocked++;
                }
            }
            string displayed;
            try
            {
                Type world0 = resolve("Gameloft.Engine.World");
                object meta = resolve("Game.GameplaySceneExtentions").GetMethod("GetMetaGame", BindingFlags.Static | BindingFlags.Public, null, new[] { world0 }, null)
                                                                      .Invoke(null, new[] { world });
                object mercs = meta.GetType().GetMethod("GetComponent", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(Type) }, null)
                                   .Invoke(meta, new object[] { resolve("Game.MercsComponent") });
                var shown = mercs.GetType().GetMethod("GetDisplayedMercs", BindingFlags.Instance | BindingFlags.Public, null, new[] { profile.GetType() }, null)
                                 .Invoke(mercs, new[] { profile }) as IEnumerable;
                int n = 0;
                foreach (object unused in shown) n++;
                displayed = n.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                Exception e = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                displayed = "not read (" + e.GetType().Name + ")";
            }
            return entries.ToString(CultureInfo.InvariantCulture) + " entries, " + unlocked.ToString(CultureInfo.InvariantCulture) + " unlocked, " +
                   displayed + " displayed";
        }

        /// <summary>"'MCVS_AI_xxx' columns [a, b, c]" (the table <c>BlackBoardComponent.LoadExcel</c> reads), or "none".</summary>
        private static string LoadExcelTable(object blackBoard)
        {
            object table = Read(blackBoard, "table");
            if (table == null) return "none (no table on this bot's blackboard)";
            var fields = (string[])Read(table, "Fields");
            string name = Read(blackBoard, "Table") as string;
            return "'" + (name ?? "?") + "' columns [" + string.Join(", ", fields) + "]";
        }

        /// <summary>
        /// "412 nodes, text 18234 chars, no declared base, components [/Profile Game.PlayerProfileComponent, ...]; profile yes, League
        /// yes, Divisions yes, Gears no" (TObject.FromFile: the TemplateManager's cached template; nothing is changed).
        /// </summary>
        private static string DefaultProfile(Func<string, Type> resolve)
        {
            Type tobject = resolve("Gameloft.Templates.TObject");
            object template = tobject.GetMethod("FromFile", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(string), typeof(List<string>) }, null)
                                     .Invoke(null, new object[] { "DefaultProfile.tx", null });
            if (template == null) return "(no template)";
            int nodes = 0;
            bool declaredBase = false;
            var stack = new Stack<object>();
            stack.Push(template);
            while (stack.Count > 0 && nodes < 5000000)
            {
                object node = stack.Pop();
                nodes++;
                if (!declaredBase && Read(node, "DeclaredBase") != null) declaredBase = true;
                var children = node as IEnumerable;
                if (children != null) foreach (object c in children) if (c != null) stack.Push(c);
            }
            var components = new List<string>();
            CollectComponents(template, components, 0);
            string text = (string)tobject.GetMethod("ToString", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(string) }, null).Invoke(template, new object[] { "j" });
            Func<string, string> has = type => HasComponent(components, type) ? "yes" : "no";
            return nodes.ToString(CultureInfo.InvariantCulture) + " nodes, text " + (text == null ? 0 : text.Length).ToString(CultureInfo.InvariantCulture) + " chars, " +
                   (declaredBase ? "a declared base (@base)" : "no declared base") + ", components [" + string.Join(", ", components.ToArray()) + "]; profile " +
                   has("PlayerProfileComponent") + ", League " + has("LeagueComponent") + ", Divisions " + has("DivisionsComponent") + ", Gears " + has("GearsComponent");
        }

        /// <summary>
        /// Build 37: whether one of the "/Name Type" entries declares <paramref name="type"/>: the exact bare name (DefaultProfile.tx
        /// writes "PlayerProfileComponent"), or a "Namespace.Type" ending in it, an assembly part after a comma ignored (the rule of
        /// <c>BotLoadoutHooks.IsComponent</c>). Build 36 asked for a namespace dot and said "profile no, League no, Divisions no,
        /// Gears no" on the owner's phone, where all four are there.
        /// </summary>
        internal static bool HasComponent(List<string> components, string type)
        {
            foreach (string entry in components)
            {
                if (entry == null) continue;
                int space = entry.IndexOf(' ');
                string declared = space < 0 ? entry : entry.Substring(space + 1);
                int comma = declared.IndexOf(',');
                if (comma >= 0) declared = declared.Substring(0, comma);
                declared = declared.Trim();
                if (declared == type || declared.EndsWith("." + type, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>The children named "/..." with their @type, at the root and inside a "$default" (at most 2 levels, 64 names).</summary>
        private static void CollectComponents(object node, List<string> components, int depth)
        {
            var children = node as IEnumerable;
            if (children == null || depth > 1) return;
            foreach (object c in children)
            {
                if (c == null || components.Count >= 64) continue;
                string name = Convert.ToString(Read(c, "Name"), CultureInfo.InvariantCulture) ?? "";
                if (name.StartsWith("/", StringComparison.Ordinal)) components.Add(name + " " + (Read(c, "DeclaredType") as string ?? "?"));
                else if (name == "$default") CollectComponents(c, components, depth + 1);
            }
        }

        /// <summary>
        /// Once per bot character object (a dead bot's, at M2): does a child of its GameObject carry a <c>CharacterEmoteComponent</c>
        /// (what the player's HUD looks for)? Counted per match for the operators line (part 3 depends on it). Plain reflection, once
        /// per character.
        /// </summary>
        private static void CheckEmoteComponent(Bindings b, object character, int merc, MatchState match)
        {
            long id = RuntimeHelpers.GetHashCode(character);
            lock (gate)
            {
                if (match.EmoteChecked.Count >= 256 || match.EmoteChecked.Contains(id)) return;
                match.EmoteChecked.Add(id);
            }
            bool with = false;
            try
            {
                object gameObject = Read(character, "GameObject");
                var children = Read(gameObject, "Children") as IEnumerable;
                if (children != null)
                {
                    foreach (object child in children)
                    {
                        var components = child == null ? null : Read(child, "AllComponents") as IEnumerable;
                        if (components == null) continue;
                        foreach (object component in components)
                        {
                            if (component != null && component.GetType().Name == "CharacterEmoteComponent") with = true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                return;
            }
            lock (gate)
            {
                match.EmoteSeen++;
                if (with) match.EmoteWith++;
                else if (merc > 0 && !match.EmoteWithout.Contains(merc) && match.EmoteWithout.Count < 32) match.EmoteWithout.Add(merc);
            }
        }
    }
}
