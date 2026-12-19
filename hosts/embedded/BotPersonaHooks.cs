// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLL, into the net8 tests and into the patcher tests' server fixtures.
// Self-contained on purpose (System only, C# 7.3): the patch fixtures compile this file on its own.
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
    /// Build 36 part 2, patch 'botpersona' (Game.dll, Android and PC): every bot of a match gets a play style and a temperament,
    /// so bots feel different from one another; the aim keeps each team's average and the difficulty row's own knobs (cover, target
    /// choice, strafe delay) are kept, the behaviour knobs' effect on strength is not measured. The patched IL calls four entry points (through
    /// [NoInlining] forwarders and one <c>hooksMissing</c> latch: without this DLL the game runs as shipped):
    /// <list type="bullet">
    /// <item><see cref="BotPersonaBefore"/> as the first instruction of <c>BlackBoardComponent.ApplyBotDifficulty</c> (site 1) and
    /// <c>LoadExcel</c> (site 2): the knobs the persona wrote get the game's own values back, so the game's method runs on
    /// them.</item>
    /// <item><see cref="BotPersonaAfter"/> before every <c>ret</c> of those two methods and of <c>BlackBoardComponent.OnRespawn</c> (site
    /// 3, a reused character's respawn): after sites 1 and 2 the knobs are read again as the bot's base (a column the row does not
    /// have keeps the value put back, so nothing compounds); then the persona is applied: live value = base × the persona's factor
    /// × the mood of this life.</item>
    /// <item><see cref="BotPersonaTick"/> as the first instruction of <c>BT_Root.OnUpdate</c> (every frame, every bot): returns at once
    /// off the GS World (a cached flag per BT_Root) and otherwise samples the bot at most once per second (a new character's
    /// spawn, its kills).</item>
    /// <item><see cref="BotPersonaCaptured"/> from the patch's handler of <c>ZoneBasedMatchComponent.ZoneCapturedEvent</c>, which the
    /// host subscribes per match (and unsubscribes when the match ends): captures per play style for the results line.</item>
    /// </list>
    /// The personas are drawn once per match, when the first bot with a team has a character (after the game balanced the teams):
    /// play styles without replacement inside each team, temperaments with replacement, a per-bot jitter of the style's factors, an
    /// aim deviation whose team mean is exactly zero (<see cref="Draw"/>). Guards (<see cref="Compose"/>): health, damage, mod tier,
    /// AiModPower, elixir, ability use and respawn delay are never touched; no bot is ever set to CannotStrafe; no style changes the
    /// strafe speed (the factor would be capped at 1.0, so it could only slow a bot); once a difficulty row applied, the knobs the row
    /// owns (target strategy, cover on reload and on heal, strafe delay) keep the row's values (<see cref="KeepRowKnobs"/>); the aim factors stay within ±10 % with a team mean of 1.0; FollowHuman and Protect only for an ally
    /// Bodyguard (setting <c>embedded.bots.bodyguard</c>, default false); at most <see cref="HunterCap"/> Hunter bots per team (a
    /// sniper counts, the game forces it to Hunter), the rest capture zones. Settings <c>embedded.bots.personalities</c> (default true)
    /// and <c>embedded.bots.personalityJitter</c> (default 0.15). One <c>bots: personas match N</c> line when a match's personas are
    /// drawn and one <c>bots: persona results match N</c> line when it ends (persona names and counts only).
    /// The game's members are read through typed accessors the patch emits into Game.dll (<see cref="AccessorType"/>), bound once
    /// per process as delegates (<see cref="Bindings"/>).
    /// </summary>
    public static class BotPersonaHooks
    {
        /// <summary>settings.json key: personalities on (default true).</summary>
        public const string PersonalitiesKey = "embedded.bots.personalities";

        /// <summary>settings.json key: the per-bot jitter of the play style's factors (default 0.15, 0 to 0.3).</summary>
        public const string JitterKey = "embedded.bots.personalityJitter";

        /// <summary>settings.json key: an ally bot may be a Bodyguard that follows and protects the player (default false).</summary>
        public const string BodyguardKey = "embedded.bots.bodyguard";

        public const double DefaultJitter = 0.15;
        public const double MaxJitter = 0.3;

        /// <summary>The aim deviation per bot: the aim factors stay within 1 ± this, with a team mean of exactly 1.</summary>
        public const double AimSpread = 0.10;

        /// <summary>The site numbers the IL passes.</summary>
        public const int SiteRow = 1, SiteExcel = 2, SiteSpawn = 3;

        /// <summary>At most this many "bots: personas" and "bots: persona results" lines per process.</summary>
        public const int LineLimit = 200;

        /// <summary>The tick samples a bot at most this often (Stopwatch ticks are converted at start).</summary>
        public const double SampleSeconds = 1.0;

        public const int MaxPlayers = 32;

        /// <summary>"Not set" for a float knob (the trimmed BCL has no <c>float.NaN</c> field; a constant instead).</summary>
        internal const float NaN = 0f / 0f;

        // ---- the game's enum values (the reflection contract test checks them on both builds)
        public const int BehaviorUndefined = 0, BehaviorHunter = 1, BehaviorFollowHuman = 2, BehaviorCaptureZone = 3, BehaviorCaptureZoneThenHunt = 4;
        public const int TargetClosest = 0, TargetMostDangerous = 1, TargetProtect = 2;
        public const int StrafeCannot = 0, StrafeClosest = 1, StrafeMainThreat = 2;
        public const int CoverNo = 0, CoverYes = 1;
        public const int WeaponSniper = 4;
        public const string TeamASquad = "Arc", TeamBSquad = "Korp";

        // ---- settings (written at start, read on the game thread)
        private static volatile bool enabled = true, bodyguard;
        private static long jitterBits = BitConverter.DoubleToInt64Bits(DefaultJitter);
        private static volatile Action<string> info;

        private static readonly object gate = new object();
        private static ConditionalWeakTable<object, BotState> bots = new ConditionalWeakTable<object, BotState>();     // keyed by the BlackBoardComponent
        private static ConditionalWeakTable<object, RootState> roots = new ConditionalWeakTable<object, RootState>();  // keyed by the BT_Root
        private static MatchState current;
        private static WeakReference closedWorld;   // the World of the match that ended last: no new match for it (its teardown)
        private static int matchCounter, personaLines, resultLines, matchesDrawn, botsDrawn;
        private static long totalRows, totalTables, totalSpawns, totalCautious, totalConfident, totalPush, totalLives;

        // Build 37: the cost of this patch's work on the game thread (Stopwatch ticks; plain fields: the game thread only; no
        // allocation). The tick's time is measured on the GS World's roots only (it includes Sample and part 3's pump); a client
        // root's call is counted, not timed (one cached lookup).
        private static long tickCalls, tickClientCalls, tickTicks, tickMax, sampleCalls, sampleSpent, sampleMax, applyCalls, applyTicks, applyMax,
                            siteCalls, siteTicks, siteMax;

        // Build 38: the tick's counters when the match clock's current match began (the tick cost line of a match without a draw).
        private static bool window;
        private static long windowStarted, windowTickCalls0, windowTickTicks0, windowClientCalls0;

        /// <summary>Tests: the tick's calls so far (the process), GS World roots and client roots.</summary>
        internal static long TickCalls { get { return tickCalls; } }

        internal static long TickClientCalls { get { return tickClientCalls; } }

        internal static long ApplyCalls { get { return applyCalls; } }

        private static void Spent(ref long calls, ref long ticks, ref long max, long started, string kind)
        {
            long spent = Stopwatch.GetTimestamp() - started;
            calls++;
            ticks += spent;
            if (spent > max) max = spent;
            if (spent >= SlowCallTicks) NoteSlow(kind, started, spent);   // build 38: when and which
        }

        // Build 38 (the build-37 report, item 8): a timed call of 8 ms or more goes to the host's slow-call line (when, which kind).
        // The kinds are constant strings; the check is one comparison per call (this file compiles alone in the tests' fixtures,
        // so the host sets a delegate).
        internal const string SlowTick = "persona tick", SlowSample = "persona Sample", SlowApply = "persona Apply",
                              SlowApplyDraw = "persona Apply (it drew the match's personas)", SlowSite = "persona row/table/respawn site";

        /// <summary>Build 38: the host's note of a slow call (kind, Stopwatch start, Stopwatch ticks), or null.</summary>
        public static Action<string, long, long> SlowCall;

        /// <summary>Build 38: 8 ms in Stopwatch ticks (tests may lower it).</summary>
        internal static long SlowCallTicks = (long)(Stopwatch.Frequency * 0.008);

        private static void NoteSlow(string kind, long started, long spent)
        {
            try
            {
                Action<string, long, long> note = SlowCall;
                if (note != null) note(kind, started, spent);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Build 38: the current Apply drew the match's personas (the slow-call line says so). Game thread only.</summary>
        private static bool applyDrew;
        private static bool bindFailedLogged;
        private static volatile Bindings bound;
        private static volatile bool bindTried;
        private static readonly long sampleTicks = (long)(Stopwatch.Frequency * SampleSeconds);

        /// <summary>The embedded host's log ("[game]"); null: no lines, counters only.</summary>
        public static void Configure(Action<string> infoLine)
        {
            info = infoLine;
        }

        /// <summary>The three settings (read at start). <paramref name="jitter"/> is clamped to 0..<see cref="MaxJitter"/>.</summary>
        public static void ConfigureBotPersona(bool personalities, double jitter, bool bodyguardOn)
        {
            enabled = personalities;
            if (double.IsNaN(jitter) || jitter < 0) jitter = 0;
            if (jitter > MaxJitter) jitter = MaxJitter;
            Interlocked.Exchange(ref jitterBits, BitConverter.DoubleToInt64Bits(jitter));
            bodyguard = bodyguardOn;
        }

        public static bool Personalities { get { return enabled; } }

        public static double Jitter { get { return BitConverter.Int64BitsToDouble(Interlocked.Read(ref jitterBits)); } }

        public static bool Bodyguard { get { return bodyguard; } }

        /// <summary>The current match period (the host: <c>MatchClock.Period</c>); null: our own count.</summary>
        public static Func<int> MatchPeriod { get; set; }

        /// <summary>Tests: the seed of a match's draw (null: from the clock).</summary>
        internal static Func<int> Seed;

        /// <summary>
        /// Build 36 part 3 ('botemotes'): called from the tick on the GS World (the game thread, never inside an RPC) with a bot's
        /// blackboard and the Stopwatch time when the time it last asked for has come; returns the time of its next call. Runs whether
        /// or not the personalities are on. Null (the default): nothing; the host sets it to <c>BotEmoteHooks.Pump</c>.
        /// </summary>
        public static Func<object, long, long> Extension { get; set; }

        /// <summary>Build 36 part 3: (root, its World, on the GS?) at a BT_Root's first tick (the host: <c>BotEmoteHooks.WorldSeen</c>).</summary>
        public static Action<object, object, bool> WorldSeen { get; set; }

        private static long extensionDue;   // the game thread only

        /// <summary>The bot's temperament for part 3 (by its blackboard): the <see cref="Temperament"/> value, or -1 when it has no persona.</summary>
        public static int TemperamentOf(object blackBoard)
        {
            BotState s;
            if (blackBoard == null || !bots.TryGetValue(blackBoard, out s) || s.Persona == null) return -1;
            return (int)s.Persona.Temperament;
        }

        // =========================================================================================== the personas (pure)

        public enum Style
        {
            Steady, Rusher, Objective, Marksman, Survivor, Flanker, HotHead, Bodyguard,
        }

        public enum Temperament
        {
            Stoic, Friendly, Joker, Hype, TrashTalker,
        }

        // The float knobs (index into Base/Factor arrays) and the int knobs.
        internal const int FDanger = 0, FThreat = 1, FProximity = 2, FCourage = 3, FSprintDistance = 4, FPanic = 5, FStrafeDelay = 6, FProtectTime = 7,
                           FMoveCoef = 8, FImprecision = 9, FAdditive = 10, FRotation = 11, FloatKnobs = 12;
        internal const int IBehavior = 0, ITarget = 1, IStrafeCombat = 2, IStrafeReload = 3, IStrafeHealing = 4, ICanSprint = 5, IntKnobs = 6;
        internal const int Keep = -1;

        /// <summary>The blackboard float keys of the aim knobs and the strafe speed (keep-on-respawn floats).</summary>
        public const string KeyImprecision = "ImprecisionRatio", KeyAdditive = "AdditiveError", KeyRotation = "RotationSpeed", KeyMoveCoef = "CombatMoveSpeedCoef";

        internal static readonly string[] FloatNames =
        {
            "Danger", "Threat", "Proximity", "Courage", "SprintDistance", "Panic", "StrafeDelay", "ProtectTime", "MoveCoef", "Imprecision", "Additive", "Rotation",
        };

        internal static readonly string[] IntNames = { "Behavior", "Target", "StrafeCombat", "StrafeReload", "StrafeHealing", "CanSprint" };

        /// <summary>One bot's persona for a match: its factors (NaN: the base is kept) and the int knobs it sets (<see cref="Keep"/>: kept).</summary>
        internal sealed class Persona
        {
            public Style Style;
            public Temperament Temperament;
            public readonly float[] Factor = new float[FloatKnobs];
            public readonly int[] Value = new int[IntKnobs];
            public double AimDeviation;
            public bool Quirk;

            public Persona()
            {
                for (int i = 0; i < FloatKnobs; i++) Factor[i] = NaN;
                for (int i = 0; i < IntKnobs; i++) Value[i] = Keep;
            }

            public string Name { get { return Style + "/" + Temperament; } }
        }

        /// <summary>The weight of each style in the draw (index = <see cref="Style"/>).</summary>
        internal static readonly double[] StyleWeights = { 1.0, 1.0, 1.2, 1.0, 0.8, 0.9, 0.8, 0.25 };

        /// <summary>The temperament weights (Stoic about 30 %).</summary>
        internal static readonly double[] TemperamentWeights = { 0.30, 0.175, 0.175, 0.175, 0.175 };

        /// <summary>The chance that a style's enum knobs take its second choice (a "quirk").</summary>
        public const double QuirkChance = 0.15;

        /// <summary>A style's settings before jitter (factors on the base; NaN keeps it) and its enum choices (first, second).</summary>
        internal static Persona Template(Style style, bool quirk)
        {
            var p = new Persona { Style = style, Quirk = quirk };
            SetAim(p, 0);   // the draw sets the team's zero-sum aim afterwards
            float[] f = p.Factor;
            int[] v = p.Value;
            switch (style)
            {
                case Style.Rusher:
                    v[IBehavior] = BehaviorHunter;
                    v[ITarget] = quirk ? TargetMostDangerous : TargetClosest;
                    v[IStrafeCombat] = quirk ? StrafeMainThreat : StrafeClosest;
                    v[IStrafeReload] = CoverNo;
                    v[ICanSprint] = 1;
                    f[FProximity] = 1.3f;
                    f[FDanger] = 0.7f;
                    f[FCourage] = 1.5f;
                    f[FSprintDistance] = 0.5f;
                    f[FPanic] = 0.67f;
                    break;
                case Style.Objective:
                    v[IBehavior] = BehaviorCaptureZone;
                    v[IStrafeCombat] = quirk ? StrafeClosest : StrafeMainThreat;
                    v[ICanSprint] = 1;
                    f[FThreat] = 0.8f;
                    break;
                case Style.Marksman:
                    v[IBehavior] = BehaviorHunter;
                    v[ITarget] = quirk ? TargetClosest : TargetMostDangerous;
                    v[IStrafeCombat] = StrafeMainThreat;
                    v[IStrafeReload] = CoverYes;
                    f[FProximity] = 0.7f;
                    f[FDanger] = 1.3f;
                    f[FCourage] = 0.7f;
                    break;
                case Style.Survivor:
                    v[ITarget] = quirk ? TargetClosest : TargetMostDangerous;
                    v[IStrafeReload] = CoverYes;
                    v[IStrafeHealing] = CoverYes;
                    f[FDanger] = 1.5f;
                    f[FCourage] = 0.6f;
                    f[FPanic] = 1.5f;
                    f[FStrafeDelay] = 0.7f;
                    break;
                case Style.Flanker:
                    v[IBehavior] = BehaviorHunter;
                    v[IStrafeCombat] = quirk ? StrafeClosest : StrafeMainThreat;
                    f[FThreat] = 0.6f;
                    f[FProximity] = 0.8f;
                    f[FDanger] = 1.3f;
                    f[FCourage] = 0.8f;
                    f[FSprintDistance] = 1.33f;
                    break;
                case Style.HotHead:
                    v[ITarget] = quirk ? TargetMostDangerous : TargetClosest;
                    v[IStrafeReload] = CoverNo;
                    v[IStrafeHealing] = CoverNo;
                    f[FProximity] = 1.2f;
                    f[FCourage] = 1.3f;
                    break;
                case Style.Bodyguard:
                    v[IBehavior] = BehaviorFollowHuman;
                    v[ITarget] = TargetProtect;
                    f[FProtectTime] = 1.4f;
                    break;
            }
            return p;
        }

        /// <summary>The aim bias of a style inside the team's zero sum (a Hot-head aims a little better, the others pay for it).</summary>
        internal static double AimBias(Style style)
        {
            return style == Style.HotHead ? 0.08 : 0.0;
        }

        /// <summary>
        /// Draws the personas of one match. <paramref name="squads"/>: each bot's team; <paramref name="humanSquad"/>: the player's team
        /// (null: none, then no Bodyguard). Styles are drawn without replacement inside each team (weighted; Bodyguard only in the
        /// player's team, only with <paramref name="bodyguardOn"/>, at most one); temperaments with replacement; each factor the style
        /// sets is multiplied by U(1 - jitter, 1 + jitter); the aim deviation of a team's bots has a mean of exactly 0 and stays within
        /// ±<see cref="AimSpread"/> (a team of one: 0). Deterministic for a given <paramref name="rng"/> state.
        /// </summary>
        internal static Persona[] Draw(string[] squads, string humanSquad, bool bodyguardOn, double jitter, Random rng)
        {
            int n = squads.Length;
            var result = new Persona[n];
            var teams = new List<string>();
            foreach (string s in squads)
            {
                string t = s ?? "";
                if (!teams.Contains(t)) teams.Add(t);
            }
            foreach (string team in teams)
            {
                bool ally = humanSquad != null && string.Equals(team, humanSquad, StringComparison.Ordinal);
                var deck = new List<Style>();
                bool bodyguardUsed = false;
                var members = new List<int>();
                for (int i = 0; i < n; i++) if (string.Equals(squads[i] ?? "", team, StringComparison.Ordinal)) members.Add(i);
                foreach (int i in members)
                {
                    if (deck.Count == 0)
                    {
                        for (int s = 0; s <= (int)Style.HotHead; s++) deck.Add((Style)s);
                        if (ally && bodyguardOn && !bodyguardUsed) deck.Add(Style.Bodyguard);
                    }
                    double total = 0;
                    foreach (Style s in deck) total += StyleWeights[(int)s];
                    double r = rng.NextDouble() * total;
                    int pick = deck.Count - 1;
                    for (int k = 0; k < deck.Count; k++)
                    {
                        r -= StyleWeights[(int)deck[k]];
                        if (r < 0)
                        {
                            pick = k;
                            break;
                        }
                    }
                    Style style = deck[pick];
                    deck.RemoveAt(pick);
                    if (style == Style.Bodyguard)
                    {
                        bodyguardUsed = true;
                        deck.Remove(Style.Bodyguard);
                    }
                    bool quirk = rng.NextDouble() < QuirkChance;
                    Persona p = Template(style, quirk);
                    p.Temperament = (Temperament)Pick(TemperamentWeights, rng.NextDouble());
                    for (int k = 0; k < FloatKnobs; k++)
                    {
                        if (!Jittered(k) || float.IsNaN(p.Factor[k])) continue;
                        p.Factor[k] = (float)(p.Factor[k] * (1 - jitter + 2 * jitter * rng.NextDouble()));
                    }
                    result[i] = p;
                }
                // The aim: a deviation per bot, centred on the team (mean exactly 0), scaled into ±AimSpread.
                var d = new double[members.Count];
                for (int k = 0; k < d.Length; k++) d[k] = (rng.NextDouble() * 2 - 1) * AimSpread + AimBias(result[members[k]].Style);
                CenterAndScale(d, AimSpread);
                for (int k = 0; k < d.Length; k++) SetAim(result[members[k]], d[k]);
            }
            for (int i = 0; i < n; i++) Guard(result[i], humanSquad != null && string.Equals(squads[i] ?? "", humanSquad, StringComparison.Ordinal) && bodyguardOn);
            return result;
        }

        /// <summary>A persona for a bot that joined after the draw (e.g. a player replaced by a bot): a style its team does not use yet, aim 0.</summary>
        internal static Persona DrawLate(IList<Style> teamStyles, bool allyBodyguard, double jitter, Random rng)
        {
            var deck = new List<Style>();
            for (int s = 0; s <= (int)Style.HotHead; s++) if (!teamStyles.Contains((Style)s)) deck.Add((Style)s);
            if (deck.Count == 0) deck.Add(Style.Steady);
            double total = 0;
            foreach (Style s in deck) total += StyleWeights[(int)s];
            double r = rng.NextDouble() * total;
            Style style = deck[deck.Count - 1];
            foreach (Style s in deck)
            {
                r -= StyleWeights[(int)s];
                if (r < 0)
                {
                    style = s;
                    break;
                }
            }
            Persona p = Template(style, rng.NextDouble() < QuirkChance);
            p.Temperament = (Temperament)Pick(TemperamentWeights, rng.NextDouble());
            for (int k = 0; k < FImprecision; k++) if (Jittered(k) && !float.IsNaN(p.Factor[k])) p.Factor[k] = (float)(p.Factor[k] * (1 - jitter + 2 * jitter * rng.NextDouble()));
            SetAim(p, 0);
            Guard(p, allyBodyguard);
            return p;
        }

        /// <summary>
        /// The factors the per-bot jitter moves: the behaviour factors, not the aim (zero-sum per team) and not the strafe speed (capped
        /// at 1.0, so a jitter around a factor could only lower its average).
        /// </summary>
        internal static bool Jittered(int k)
        {
            return k < FImprecision && k != FMoveCoef;
        }

        /// <summary>
        /// Once a difficulty row applied (<see cref="BotState.RowSeen"/>), the knobs <c>ApplyBotDifficulty</c> writes stay the row's:
        /// cover on reload and on heal (always written), the target strategy and the strafe delay (written when the table has those
        /// columns; kept either way, as which columns exist is not known here). The persona does not move a bot's strength off its row.
        /// </summary>
        internal static void KeepRowKnobs(float[] f, int[] v)
        {
            f[FStrafeDelay] = NaN;
            v[ITarget] = Keep;
            v[IStrafeReload] = Keep;
            v[IStrafeHealing] = Keep;
        }

        private static int Pick(double[] weights, double draw)
        {
            double total = 0;
            foreach (double w in weights) total += w;
            double r = draw * total;
            for (int i = 0; i < weights.Length; i++)
            {
                r -= weights[i];
                if (r < 0) return i;
            }
            return weights.Length - 1;
        }

        /// <summary>Subtracts the mean, then scales every value into ±<paramref name="limit"/> (a scale keeps the mean at 0).</summary>
        internal static void CenterAndScale(double[] d, double limit)
        {
            if (d.Length == 0) return;
            if (d.Length == 1)
            {
                d[0] = 0;
                return;
            }
            double mean = 0;
            foreach (double x in d) mean += x;
            mean /= d.Length;
            double max = 0;
            for (int i = 0; i < d.Length; i++)
            {
                d[i] -= mean;
                max = Math.Max(max, Math.Abs(d[i]));
            }
            if (max > limit)
            {
                double scale = limit / max;
                for (int i = 0; i < d.Length; i++) d[i] *= scale;
            }
        }

        /// <summary>A positive deviation is better aim: the two error keys × (1 - d), the rotation speed × (1 + d).</summary>
        private static void SetAim(Persona p, double d)
        {
            p.AimDeviation = d;
            p.Factor[FImprecision] = (float)(1 - d);
            p.Factor[FAdditive] = (float)(1 - d);
            p.Factor[FRotation] = (float)(1 + d);
        }

        /// <summary>
        /// The guards on a drawn persona: FollowHuman and Protect only for an allowed ally Bodyguard (otherwise the bot becomes Steady);
        /// never CannotStrafe; the strafe speed factor in [0.9, 1.0]; every other factor in [0.4, 2.0]; behaviours only from the game's
        /// named values (never Undefined).
        /// </summary>
        internal static void Guard(Persona p, bool bodyguardAllowed)
        {
            if (!bodyguardAllowed && (p.Style == Style.Bodyguard || p.Value[IBehavior] == BehaviorFollowHuman || p.Value[ITarget] == TargetProtect))
            {
                Temperament t = p.Temperament;
                double aim = p.AimDeviation;
                Persona steady = Template(Style.Steady, false);
                Array.Copy(steady.Factor, p.Factor, FloatKnobs);
                Array.Copy(steady.Value, p.Value, IntKnobs);
                p.Style = Style.Steady;
                p.Temperament = t;
                SetAim(p, aim);
            }
            if (p.Value[IStrafeCombat] == StrafeCannot) p.Value[IStrafeCombat] = Keep;
            int b = p.Value[IBehavior];
            if (b != Keep && b != BehaviorHunter && b != BehaviorFollowHuman && b != BehaviorCaptureZone && b != BehaviorCaptureZoneThenHunt) p.Value[IBehavior] = Keep;
            for (int k = 0; k < FImprecision; k++)
            {
                if (float.IsNaN(p.Factor[k])) continue;
                p.Factor[k] = k == FMoveCoef ? Clamp(p.Factor[k], 0.9f, 1.0f) : Clamp(p.Factor[k], 0.4f, 2.0f);
            }
            for (int k = FImprecision; k <= FRotation; k++) p.Factor[k] = Clamp(p.Factor[k], (float)(1 - AimSpread), (float)(1 + AimSpread));
        }

        private static float Clamp(float v, float lo, float hi)
        {
            return v < lo ? lo : v > hi ? hi : v;
        }

        /// <summary>The bot's mood for one life (decided at its spawn from its last lives and the score).</summary>
        internal struct Mood
        {
            public bool Cautious, Confident, Push;

            public override string ToString()
            {
                return (Cautious ? "cautious " : "") + (Confident ? "confident " : "") + (Push ? "push" : "");
            }
        }

        /// <summary>
        /// Cautious after 2 or more lives in a row without a kill (danger ×1.2, courage ×0.8); confident after 3 or more kills in the
        /// last life (courage ×1.2); push when its team is losing badly (its score at most 60 % of the other's, the other at 5 or
        /// more): a Hunter plays CaptureZoneThenHunt for this life.
        /// </summary>
        internal static Mood MoodFor(int livesWithoutKill, int killsLastLife, float ownScore, float otherScore)
        {
            return new Mood
            {
                Cautious = livesWithoutKill >= 2,
                Confident = killsLastLife >= 3,
                Push = !float.IsNaN(ownScore) && !float.IsNaN(otherScore) && otherScore >= 5 && ownScore <= 0.6f * otherScore,
            };
        }

        /// <summary>At most this many Hunter-behaviour bots in a team of <paramref name="teamBots"/> bots (one for a team of up to 7).</summary>
        internal static int HunterCap(int teamBots)
        {
            return Math.Max(1, teamBots / 8 + 1);
        }

        /// <summary>
        /// The behaviour this life: the persona's (or the game's <paramref name="baseBehavior"/>); a push mood turns Hunter into
        /// CaptureZoneThenHunt; a Hunter beyond the team's cap (<paramref name="otherHunters"/> other bots of the team already hunt) plays
        /// CaptureZoneThenHunt; a sniper is a Hunter anyway (the game forces it). <paramref name="hunts"/>: does this bot count as a
        /// Hunter for its team.
        /// </summary>
        internal static int EffectiveBehavior(Persona p, int baseBehavior, Mood mood, int otherHunters, int cap, bool sniper, out bool hunts)
        {
            int wanted = p.Value[IBehavior] == Keep ? baseBehavior : p.Value[IBehavior];
            if (wanted == BehaviorHunter && mood.Push) wanted = BehaviorCaptureZoneThenHunt;
            if (wanted == BehaviorHunter && !sniper && otherHunters >= cap) wanted = BehaviorCaptureZoneThenHunt;
            hunts = wanted == BehaviorHunter || (sniper && (wanted == BehaviorCaptureZone || wanted == BehaviorCaptureZoneThenHunt));
            return wanted;
        }

        /// <summary>
        /// The live knobs of one life: float k = base × factor × mood (NaN when neither sets it: the knob is left alone); int knobs
        /// from the persona, the behaviour from <see cref="EffectiveBehavior"/>. A float whose base is NaN (a blackboard key the game has
        /// not written) is only set for the strafe speed, whose reader's default is 1. A panic time the persona moves stays within 1-6 s
        /// or the base, whichever is wider (a data value outside 1-6 s is never moved further, nor pulled into the range).
        /// </summary>
        internal static void Compose(float[] baseF, Persona p, Mood mood, int behavior, float[] outF, int[] outI)
        {
            for (int k = 0; k < FloatKnobs; k++)
            {
                float f = p.Factor[k];
                float m = 1f;
                if (k == FDanger && mood.Cautious) m *= 1.2f;
                if (k == FCourage && mood.Cautious) m *= 0.8f;
                if (k == FCourage && mood.Confident) m *= 1.2f;
                if (float.IsNaN(f) && m == 1f)
                {
                    outF[k] = NaN;
                    continue;
                }
                float factor = (float.IsNaN(f) ? 1f : f) * m;
                if (k < FImprecision) factor = k == FMoveCoef ? Clamp(factor, 0.9f, 1.0f) : Clamp(factor, 0.4f, 2.0f);
                float b = baseF[k];
                if (float.IsNaN(b))
                {
                    if (k != FMoveCoef)
                    {
                        outF[k] = NaN;
                        continue;
                    }
                    b = 1f;
                }
                float v = b * factor;
                if (k == FPanic) v = Clamp(v, Math.Min(1f, b), Math.Max(6f, b));
                outF[k] = v;
            }
            for (int k = 0; k < IntKnobs; k++) outI[k] = p.Value[k];
            outI[IBehavior] = behavior;
        }

        // =========================================================================================== state

        /// <summary>No life seen yet (the trimmed BCL has no <c>long.MinValue</c> field; a literal instead).</summary>
        internal const long NoLife = -0x7fffffffffffffffL - 1;

        /// <summary>
        /// The value a knob gets back when the persona stops writing it: its base, or for the strafe speed key the game has not written
        /// (NaN) its reader's default, 1 (so the next read of the base is not the persona's value). NaN: nothing to put back.
        /// </summary>
        internal static float RestoreValue(int k, float baseValue)
        {
            return float.IsNaN(baseValue) && k == FMoveCoef ? 1f : baseValue;
        }

        /// <summary>One bot's state for the match (weakly keyed by its BlackBoardComponent; no game object is held).</summary>
        internal sealed class BotState
        {
            public int Match = -1;
            public bool Known;                       // the base was read once
            public readonly float[] BaseF = new float[FloatKnobs];
            public readonly int[] BaseI = new int[IntKnobs];
            public int WrittenF, WrittenI;           // bit masks of the knobs the persona wrote (put back before the game's writers)
            public readonly float[] WrittenValF = new float[FloatKnobs];   // the values it wrote (a knob the game changed since is not put back)
            public readonly int[] WrittenValI = new int[IntKnobs];
            public bool RowSeen;                     // a difficulty row applied (its knobs stay the row's: KeepRowKnobs)
            public Persona Persona;
            public string Squad;
            public int Difficulty = -1, RowApplies;
            public bool Hunts;
            public int MoodLife = -1, LivesWithoutKill, KillsAtLifeStart, KillsLastLife, Kills, Deaths, Captures;
            public bool DeadSinceLife;
            public Mood Mood;
            public long LastLife = NoLife;
        }

        /// <summary>A BT_Root's cached facts for the tick: whether it is on the GS World, and its bot's state.</summary>
        private sealed class RootState
        {
            public bool Server;
            public object BlackBoard;               // the root's BB (the same lifetime as the root)
            public long NextSample;
        }

        private sealed class MatchState
        {
            public WeakReference World;
            public int Number;
            public bool Drawn;
            public int Seed;
            public Random Rng;
            public string HumanSquad;
            public readonly List<BotState> Bots = new List<BotState>();
            public WeakReference CaptureMatch;
            public int Rows, Tables, Spawns, Cautious, Confident, Push, Late, Lives;
            // Build 37: the cost counters when the match began (the line prints the difference).
            public long Started, TickCalls0, TickClientCalls0, TickTicks0, SampleCalls0, SampleTicks0, ApplyCalls0, ApplyTicks0, SiteCalls0, SiteTicks0;
        }

        // =========================================================================================== the IL entry points

        /// <summary>
        /// Site 1 (<c>ApplyBotDifficulty</c>) or 2 (<c>LoadExcel</c>), first instruction: the knobs the persona wrote get their base
        /// back, so the game's method writes over the game's values. The first call for a bot reads its base (the class defaults and
        /// whatever the game set before). Never throws.
        /// </summary>
        public static void BotPersonaBefore(object blackBoard, int site)
        {
            if (!enabled || blackBoard == null) return;
            long started = Stopwatch.GetTimestamp();
            BeforeCore(blackBoard, site);
            Spent(ref siteCalls, ref siteTicks, ref siteMax, started, SlowSite);
        }

        private static void BeforeCore(object blackBoard, int site)
        {
            try
            {
                Bindings b = Bind(blackBoard);
                if (b == null) return;
                object world = b.World(blackBoard);
                if (world == null || !b.IsServer(world)) return;
                object awareness = b.BlackBoardAwareness(blackBoard);
                if (awareness == null) return;
                BotState state = bots.GetValue(blackBoard, k => new BotState());
                if (!state.Known)
                {
                    ReadAll(b, blackBoard, awareness, state.BaseF, state.BaseI);
                    state.Known = true;
                    return;
                }
                Restore(b, blackBoard, awareness, state);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Site 1 or 2 (every <c>ret</c>): the knobs are read again as the base (the game's values: what the row or the table wrote, the
        /// put-back base elsewhere), then the persona is applied when the bot has one and a character. Site 3 (<c>OnRespawn</c>, a reused
        /// character): the persona and this life's mood are applied. <paramref name="value"/>: the difficulty row of site 1. Never
        /// throws.
        /// </summary>
        public static void BotPersonaAfter(object blackBoard, int site, int value)
        {
            if (!enabled || blackBoard == null) return;
            long started = Stopwatch.GetTimestamp();
            AfterCore(blackBoard, site, value);
            Spent(ref siteCalls, ref siteTicks, ref siteMax, started, SlowSite);
        }

        private static void AfterCore(object blackBoard, int site, int value)
        {
            try
            {
                Bindings b = Bind(blackBoard);
                if (b == null) return;
                object world = b.World(blackBoard);
                if (world == null || !b.IsServer(world)) return;
                object awareness = b.BlackBoardAwareness(blackBoard);
                if (awareness == null) return;
                BotState state = bots.GetValue(blackBoard, k => new BotState());
                if (site == SiteRow || site == SiteExcel)
                {
                    ReadAll(b, blackBoard, awareness, state.BaseF, state.BaseI);
                    state.Known = true;
                    state.WrittenF = state.WrittenI = 0;   // the live knobs are the game's now
                    if (site == SiteRow && value >= 0)
                    {
                        // ApplyBotDifficulty returns early for a negative difficulty (and without the AI database or its table): only a
                        // real difficulty is counted, and a row counts as applied when the aim key it always writes is set.
                        state.Difficulty = value;
                        state.RowApplies++;
                        if (!float.IsNaN(state.BaseF[FImprecision])) state.RowSeen = true;
                    }
                }
                else if (!state.Known)
                {
                    ReadAll(b, blackBoard, awareness, state.BaseF, state.BaseI);
                    state.Known = true;
                }
                MatchState match = Match(b, world);
                if (match == null) return;
                if (site == SiteRow) match.Rows++;
                else if (site == SiteExcel) match.Tables++;
                else match.Spawns++;
                Apply(b, world, blackBoard, awareness, state, match);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// <c>BT_Root.OnUpdate</c>'s first instruction (every frame, every bot, both Worlds). Off the GS World: returns after one
        /// cached lookup. On it: at most once per second per bot, notices a new life (a new character, or a respawn the game did not
        /// tell the blackboard about) and samples the kills. Never throws; no allocation after a root's first call.
        /// </summary>
        public static void BotPersonaTick(object root)
        {
            if (root == null) return;
            Func<object, long, long> extension = Extension;
            if (!enabled && extension == null) return;
            RootState r;
            if (roots.TryGetValue(root, out r))
            {
                if (!r.Server)
                {
                    tickClientCalls++;
                    return;
                }
                long now = Stopwatch.GetTimestamp();
                if (extension != null && now >= extensionDue) RunExtension(extension, r.BlackBoard, now);
                if (enabled && now >= r.NextSample)
                {
                    r.NextSample = now + sampleTicks;
                    Sample(r.BlackBoard);
                }
                Spent(ref tickCalls, ref tickTicks, ref tickMax, now, SlowTick);
                return;
            }
            FirstTick(root);
        }

        /// <summary>Part 3's pump (<see cref="Extension"/>): asked again in a quarter of a second unless it names its next time. Never throws.</summary>
        private static void RunExtension(Func<object, long, long> extension, object blackBoard, long now)
        {
            extensionDue = now + sampleTicks / 4;
            try
            {
                long next = extension(blackBoard, now);
                if (next > now) extensionDue = next;
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// The patch's handler of <c>ZoneBasedMatchComponent.ZoneCapturedEvent</c> (subscribed by the host for the GS World's match):
        /// one capture for every bot among the zone's capturers that belongs to the team now controlling it. Never throws.
        /// </summary>
        public static void BotPersonaCaptured(object args)
        {
            if (args == null) return;
            try
            {
                Bindings b = bound;
                if (b == null) return;
                int team = b.CapturedTeam(args);
                string squad = team == 0 ? TeamASquad : team == 1 ? TeamBSquad : null;
                var players = b.CapturedPlayers(args) as IEnumerable;
                if (squad == null || players == null) return;
                foreach (object p in players)
                {
                    if (p == null || !b.IsAI(p)) continue;
                    object bb = b.PlayerBlackBoard(p);
                    BotState state;
                    if (bb == null || !bots.TryGetValue(bb, out state) || state.Persona == null) continue;
                    if (string.Equals(state.Squad, squad, StringComparison.Ordinal)) state.Captures++;
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>The host's match clock changed period (on the game thread): when a match ended (an even period), its results line now.</summary>
        public static void MatchPeriodChanged(int before, int now)
        {
            try
            {
                if (now % 2 != 0)
                {
                    // Build 38: a match began: the tick's counters now, for the tick cost line of a match without a persona draw.
                    lock (gate)
                    {
                        window = true;
                        windowStarted = Stopwatch.GetTimestamp();
                        windowTickCalls0 = tickCalls;
                        windowTickTicks0 = tickTicks;
                        windowClientCalls0 = tickClientCalls;
                        tickMax = 0;
                    }
                    return;
                }
                string line, costLine = null;
                lock (gate)
                {
                    bool drawn = current != null && current.Drawn;
                    line = CloseMatchLocked();
                    if (window && !drawn) costLine = TickCostLineLocked(now / 2);
                    window = false;
                }
                if (line != null) Info(line);
                if (costLine != null) Info(costLine);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 38, under <see cref="gate"/> at the end of a match that drew no personas (personalities off, or no draw): the tick's
        /// cost since the match began, when it ran. With personalities off the tick still runs on every GS World BT_Root update to
        /// carry the emote pump (patch 'botemotes', on when emotes or the emote probe are), and in build 37 its cost was printed only
        /// on the persona results line, which such a match never writes. Null when the tick did not run or the limit is reached.
        /// "bots: tick cost match 2: tick 148329 calls 218.00 ms (max 11.96 ms, 0.744 ms per second of the match) on the GS World
        /// (includes the emote pump), client World calls 0, not timed; no persona results line this match (embedded.bots.personalities
        /// false) (patch 'botpersona')".
        /// </summary>
        private static string TickCostLineLocked(int number)
        {
            long calls = tickCalls - windowTickCalls0, client = tickClientCalls - windowClientCalls0;
            if (calls <= 0 && client <= 0) return null;
            if (resultLines >= LineLimit) return null;
            resultLines++;
            double seconds = (Stopwatch.GetTimestamp() - windowStarted) / (double)Stopwatch.Frequency;
            var sb = new StringBuilder(256);
            sb.Append("bots: tick cost match ").Append(number.ToString(CultureInfo.InvariantCulture)).Append(": tick ");
            AppendCost(sb, calls, tickTicks - windowTickTicks0, tickMax, seconds);
            sb.Append(" on the GS World (includes the emote pump), client World calls ").Append(client.ToString(CultureInfo.InvariantCulture))
              .Append(", not timed; no persona results line this match (").Append(PersonalitiesKey).Append(enabled ? " true, no personas drawn" : " false")
              .Append(") (patch 'botpersona')");
            return sb.ToString();
        }

        // =========================================================================================== the work

        private static void FirstTick(object root)
        {
            try
            {
                Bindings b = Bind(root);
                if (b == null) return;
                object world = b.World(root);
                var r = new RootState { Server = world != null && b.IsServer(world) };
                if (r.Server) r.BlackBoard = b.RootBlackBoard(root);
                if (r.Server && r.BlackBoard == null) return;   // not ready yet: asked again next frame
                roots.Add(root, r);
                Action<object, object, bool> seen = WorldSeen;
                if (seen != null && world != null) seen(root, world, r.Server);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>The tick's once-per-second look at one bot: a new life applies the persona; the kills and a death are noted.</summary>
        private static void Sample(object blackBoard)
        {
            long started = Stopwatch.GetTimestamp();
            SampleCore(blackBoard);
            Spent(ref sampleCalls, ref sampleSpent, ref sampleMax, started, SlowSample);
        }

        private static void SampleCore(object blackBoard)
        {
            try
            {
                Bindings b = bound;
                BotState state;
                if (b == null || blackBoard == null || !bots.TryGetValue(blackBoard, out state)) return;
                object character = b.BlackBoardCharacter(blackBoard);
                object player = b.BlackBoardPlayer(blackBoard);
                if (state.Persona != null && player != null)
                {
                    object stats = b.MatchStats(player);
                    if (stats != null) state.Kills = b.Kills(stats);
                }
                if (character == null) return;
                if (b.IsDead(character))
                {
                    state.DeadSinceLife = true;
                    return;
                }
                long life = ((long)RuntimeHelpers.GetHashCode(character) << 32) | (uint)b.RespawnCount(character);
                if (state.Persona != null && life == state.LastLife) return;
                object world = b.World(blackBoard);
                if (world == null) return;
                object awareness = b.BlackBoardAwareness(blackBoard);
                if (awareness == null) return;
                MatchState match = Match(b, world);
                if (match == null) return;
                Apply(b, world, blackBoard, awareness, state, match);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Applies the persona to a bot with a character (drawing the match's personas first when they are not drawn yet and this bot
        /// has a team): a new life (by the game's death count) decides the mood; the behaviour follows the team's Hunter cap; the knobs
        /// the persona sets are written, the ones it wrote last time and not now get their base back.
        /// </summary>
        private static void Apply(Bindings b, object world, object blackBoard, object awareness, BotState state, MatchState match)
        {
            long started = Stopwatch.GetTimestamp();
            applyDrew = false;
            try
            {
                ApplyCore(b, world, blackBoard, awareness, state, match);
            }
            finally
            {
                Spent(ref applyCalls, ref applyTicks, ref applyMax, started, applyDrew ? SlowApplyDraw : SlowApply);
            }
        }

        private static void ApplyCore(Bindings b, object world, object blackBoard, object awareness, BotState state, MatchState match)
        {
            object player = b.BlackBoardPlayer(blackBoard);
            object character = b.BlackBoardCharacter(blackBoard);
            if (player == null || character == null || !b.IsAI(player)) return;
            if (state.Persona == null || state.Match != match.Number)
            {
                if (!match.Drawn)
                {
                    if (!(b.Squad(player) is string)) return;
                    DrawMatch(b, world, match);
                }
                if (state.Persona == null || state.Match != match.Number) JoinLate(b, player, state, match);
                if (state.Persona == null) return;
            }
            // The life: decided once per game death count.
            object stats = b.MatchStats(player);
            if (stats != null)
            {
                int kills = b.Kills(stats);
                state.Kills = kills;
                int deaths = b.Deaths(stats);
                if (deaths != state.MoodLife)
                {
                    // Build 38: a bot life is counted here, on a change of the game's death count (the first life of the match, then
                    // one per death; a jump of several deaths between two looks counts each). Build 37 keyed a life on the character
                    // and its RespawnCount, which the game raises only after OnRespawn (Respawned fires before RespawnCount++), so a
                    // respawn was seen under two keys: the owner's build-37 log read "bot lives 81" for 7 bots and 31 deaths (38).
                    match.Lives += state.MoodLife >= 0 && deaths > state.MoodLife ? deaths - state.MoodLife : 1;
                    int killsThisLife = kills - state.KillsAtLifeStart;
                    if (state.MoodLife >= 0)
                    {
                        state.LivesWithoutKill = killsThisLife > 0 ? 0 : state.LivesWithoutKill + 1;
                        state.KillsLastLife = killsThisLife;
                    }
                    state.KillsAtLifeStart = kills;
                    state.Deaths = deaths;
                    state.DeadSinceLife = false;
                    state.MoodLife = deaths;
                    float own = NaN, other = NaN;
                    TeamScores(b, world, state.Squad, out own, out other);
                    state.Mood = MoodFor(state.LivesWithoutKill, state.KillsLastLife, own, other);
                    if (state.Mood.Cautious) match.Cautious++;
                    if (state.Mood.Confident) match.Confident++;
                    if (state.Mood.Push) match.Push++;
                }
            }
            // The tick's "already applied to this character and respawn count" key (not the life count: see above).
            state.LastLife = ((long)RuntimeHelpers.GetHashCode(character) << 32) | (uint)b.RespawnCount(character);
            // The behaviour: the team's Hunter cap (other bots of the team that hunt now; a sniper counts).
            bool sniper = false;
            object weapon = b.CurrentWeapon(character);
            if (weapon != null) sniper = b.WeaponCategory(weapon) == WeaponSniper;
            int otherHunters = 0, teamBots = 0;
            lock (gate)
            {
                foreach (BotState other in match.Bots)
                {
                    if (!string.Equals(other.Squad, state.Squad, StringComparison.Ordinal)) continue;
                    teamBots++;
                    if (other != state && other.Hunts) otherHunters++;
                }
            }
            bool hunts;
            int behavior = EffectiveBehavior(state.Persona, state.BaseI[IBehavior], state.Mood, otherHunters, HunterCap(teamBots), sniper, out hunts);
            state.Hunts = hunts;
            var f = new float[FloatKnobs];
            var v = new int[IntKnobs];
            Compose(state.BaseF, state.Persona, state.Mood, behavior, f, v);
            if (state.RowSeen) KeepRowKnobs(f, v);
            int writtenF = 0, writtenI = 0;
            for (int k = 0; k < FloatKnobs; k++)
            {
                if (!float.IsNaN(f[k]))
                {
                    WriteFloat(b, blackBoard, awareness, k, f[k]);
                    state.WrittenValF[k] = f[k];
                    writtenF |= 1 << k;
                }
                else if ((state.WrittenF & (1 << k)) != 0)
                {
                    RestoreFloat(b, blackBoard, awareness, state, k);
                }
            }
            for (int k = 0; k < IntKnobs; k++)
            {
                int value = v[k];
                if (k == IBehavior && value == state.BaseI[IBehavior] && (state.WrittenI & 1) == 0) value = Keep;
                if (value != Keep && IsValidInt(k, value))
                {
                    WriteInt(b, blackBoard, awareness, k, value);
                    state.WrittenValI[k] = value;
                    writtenI |= 1 << k;
                }
                else if ((state.WrittenI & (1 << k)) != 0)
                {
                    RestoreInt(b, blackBoard, awareness, state, k);
                }
            }
            state.WrittenF = writtenF;
            state.WrittenI = writtenI;
        }

        /// <summary>
        /// Puts float knob <paramref name="k"/>'s base back, but only while it still holds the value the persona wrote: a value the game
        /// wrote since (its fast-access writes, a cheat command) is left alone and becomes the base.
        /// </summary>
        private static void RestoreFloat(Bindings b, object bb, object aw, BotState state, int k)
        {
            float live = ReadFloat(b, bb, aw, k);
            if (!SameValue(live, state.WrittenValF[k]))
            {
                state.BaseF[k] = live;
                return;
            }
            float back = RestoreValue(k, state.BaseF[k]);
            if (!float.IsNaN(back)) WriteFloat(b, bb, aw, k, back);
        }

        private static void RestoreInt(Bindings b, object bb, object aw, BotState state, int k)
        {
            int live = ReadInt(b, bb, aw, k);
            if (live != state.WrittenValI[k])
            {
                state.BaseI[k] = live;
                return;
            }
            if (state.BaseI[k] != Keep) WriteInt(b, bb, aw, k, state.BaseI[k]);
        }

        /// <summary>Equal within a float's round trip through the game's setter and getter (the strafe delay is stored as a Time).</summary>
        internal static bool SameValue(float live, float written)
        {
            if (float.IsNaN(live) || float.IsNaN(written)) return float.IsNaN(live) && float.IsNaN(written);
            return Math.Abs(live - written) <= 1e-4f * Math.Max(1f, Math.Abs(written));
        }

        private static bool IsValidInt(int k, int value)
        {
            switch (k)
            {
                case IBehavior: return value == BehaviorHunter || value == BehaviorFollowHuman || value == BehaviorCaptureZone || value == BehaviorCaptureZoneThenHunt;
                case ITarget: return value == TargetClosest || value == TargetMostDangerous || value == TargetProtect;
                case IStrafeCombat: return value == StrafeClosest || value == StrafeMainThreat;
                default: return value == 0 || value == 1;
            }
        }

        /// <summary>
        /// Puts the base back into every knob the persona wrote and that still holds the persona's value (before the game's own writers
        /// run); a knob the game changed since keeps the game's value.
        /// </summary>
        private static void Restore(Bindings b, object blackBoard, object awareness, BotState state)
        {
            for (int k = 0; k < FloatKnobs; k++)
                if ((state.WrittenF & (1 << k)) != 0) RestoreFloat(b, blackBoard, awareness, state, k);
            for (int k = 0; k < IntKnobs; k++)
                if ((state.WrittenI & (1 << k)) != 0) RestoreInt(b, blackBoard, awareness, state, k);
            state.WrittenF = state.WrittenI = 0;
        }

        private static float ReadFloat(Bindings b, object bb, object aw, int k)
        {
            switch (k)
            {
                case FDanger: return b.GetDanger(bb);
                case FThreat: return b.GetThreat(bb);
                case FProximity: return b.GetProximity(bb);
                case FCourage: return b.GetCourage(aw);
                case FSprintDistance: return b.GetSprintDistance(bb);
                case FPanic: return b.GetPanic(aw);
                case FStrafeDelay: return b.GetStrafeDelay(aw);
                case FProtectTime: return b.GetProtectTime(aw);
                case FMoveCoef: return b.GetFloat(bb, KeyMoveCoef);
                case FImprecision: return b.GetFloat(bb, KeyImprecision);
                case FAdditive: return b.GetFloat(bb, KeyAdditive);
                case FRotation: return b.GetFloat(bb, KeyRotation);
                default: return NaN;
            }
        }

        private static int ReadInt(Bindings b, object bb, object aw, int k)
        {
            switch (k)
            {
                case IBehavior: return b.GetBehavior(bb);
                case ITarget: return b.GetTarget(aw);
                case IStrafeCombat: return b.GetStrafeCombat(aw);
                case IStrafeReload: return b.GetStrafeReload(aw);
                case IStrafeHealing: return b.GetStrafeHealing(aw);
                case ICanSprint: return b.GetCanSprint(bb) ? 1 : 0;
                default: return Keep;
            }
        }

        private static void ReadAll(Bindings b, object bb, object aw, float[] f, int[] v)
        {
            f[FDanger] = b.GetDanger(bb);
            f[FThreat] = b.GetThreat(bb);
            f[FProximity] = b.GetProximity(bb);
            f[FCourage] = b.GetCourage(aw);
            f[FSprintDistance] = b.GetSprintDistance(bb);
            f[FPanic] = b.GetPanic(aw);
            f[FStrafeDelay] = b.GetStrafeDelay(aw);
            f[FProtectTime] = b.GetProtectTime(aw);
            f[FMoveCoef] = b.GetFloat(bb, KeyMoveCoef);
            f[FImprecision] = b.GetFloat(bb, KeyImprecision);
            f[FAdditive] = b.GetFloat(bb, KeyAdditive);
            f[FRotation] = b.GetFloat(bb, KeyRotation);
            v[IBehavior] = b.GetBehavior(bb);
            v[ITarget] = b.GetTarget(aw);
            v[IStrafeCombat] = b.GetStrafeCombat(aw);
            v[IStrafeReload] = b.GetStrafeReload(aw);
            v[IStrafeHealing] = b.GetStrafeHealing(aw);
            v[ICanSprint] = b.GetCanSprint(bb) ? 1 : 0;
        }

        private static void WriteFloat(Bindings b, object bb, object aw, int k, float value)
        {
            switch (k)
            {
                case FDanger: b.SetDanger(bb, value); break;
                case FThreat: b.SetThreat(bb, value); break;
                case FProximity: b.SetProximity(bb, value); break;
                case FCourage: b.SetCourage(aw, value); break;
                case FSprintDistance: b.SetSprintDistance(bb, value); break;
                case FPanic: b.SetPanic(aw, value); break;
                case FStrafeDelay: b.SetStrafeDelay(aw, value); break;
                case FProtectTime: b.SetProtectTime(aw, value); break;
                case FMoveCoef: b.SetFloat(bb, KeyMoveCoef, value); break;
                case FImprecision: b.SetFloat(bb, KeyImprecision, value); break;
                case FAdditive: b.SetFloat(bb, KeyAdditive, value); break;
                case FRotation: b.SetFloat(bb, KeyRotation, value); break;
            }
        }

        private static void WriteInt(Bindings b, object bb, object aw, int k, int value)
        {
            switch (k)
            {
                case IBehavior: b.SetBehavior(bb, value); break;
                case ITarget: b.SetTarget(aw, value); break;
                case IStrafeCombat: b.SetStrafeCombat(aw, value); break;
                case IStrafeReload: b.SetStrafeReload(aw, value); break;
                case IStrafeHealing: b.SetStrafeHealing(aw, value); break;
                case ICanSprint: b.SetCanSprint(bb, value != 0); break;
            }
        }

        private static void TeamScores(Bindings b, object world, string squad, out float own, out float other)
        {
            own = other = NaN;
            try
            {
                object m = b.CurrentMatch(world);
                if (m == null || b.TeamMatchType == null || !b.TeamMatchType.IsInstanceOfType(m)) return;
                float a = b.TeamScoreA(m), c = b.TeamScoreB(m);
                if (string.Equals(squad, TeamASquad, StringComparison.Ordinal))
                {
                    own = a;
                    other = c;
                }
                else if (string.Equals(squad, TeamBSquad, StringComparison.Ordinal))
                {
                    own = c;
                    other = a;
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// The match's draw (once, when the first bot with a team has a character): every AI player of the match with a team gets its
        /// persona; the personas line is written; the capture handler is subscribed when the match is zone-based.
        /// </summary>
        private static void DrawMatch(Bindings b, object world, MatchState match)
        {
            object multiplayer = b.Multiplayer(world);
            var players = multiplayer == null ? null : b.ActivePlayers(multiplayer) as IEnumerable;
            if (players == null) return;
            var states = new List<BotState>();
            var squads = new List<string>();
            string human = null;
            foreach (object p in players)
            {
                if (p == null || states.Count >= MaxPlayers) continue;
                string squad = b.Squad(p) as string;
                if (!b.IsAI(p))
                {
                    if (human == null) human = squad;
                    continue;
                }
                if (squad == null) continue;
                object bb = b.PlayerBlackBoard(p);
                if (bb == null) continue;
                BotState s = bots.GetValue(bb, k => new BotState());
                if (!s.Known)
                {
                    object aw = b.BlackBoardAwareness(bb);
                    if (aw == null) continue;
                    ReadAll(b, bb, aw, s.BaseF, s.BaseI);
                    s.Known = true;
                }
                states.Add(s);
                squads.Add(squad);
            }
            if (states.Count == 0) return;
            Persona[] personas = Draw(squads.ToArray(), human, bodyguard, Jitter, match.Rng);
            applyDrew = true;
            lock (gate)
            {
                match.Drawn = true;
                match.HumanSquad = human;
                for (int i = 0; i < states.Count; i++)
                {
                    BotState s = states[i];
                    ResetForMatch(s, match.Number);
                    s.Persona = personas[i];
                    s.Squad = squads[i];
                    if (!match.Bots.Contains(s)) match.Bots.Add(s);   // a bot that joined late before a draw that found no team is listed once
                }
                matchesDrawn++;
                botsDrawn += states.Count;
            }
            HookCaptures(b, world, match);
            string line = PersonasLine(match);
            bool write;
            lock (gate)
            {
                write = personaLines < LineLimit;
                if (write) personaLines++;
            }
            if (write) Info(line);
        }

        private static void ResetForMatch(BotState s, int match)
        {
            s.Match = match;
            s.Persona = null;
            s.Hunts = false;
            s.MoodLife = -1;
            s.LivesWithoutKill = s.KillsAtLifeStart = s.KillsLastLife = s.Kills = s.Deaths = s.Captures = 0;
            s.DeadSinceLife = false;
            s.Mood = default(Mood);
            s.LastLife = NoLife;
        }

        /// <summary>A bot that was not in the match's draw (it joined later): a style its team does not use, aim 0 (the team mean stays 1).</summary>
        private static void JoinLate(Bindings b, object player, BotState state, MatchState match)
        {
            string squad = b.Squad(player) as string;
            if (squad == null) return;
            var used = new List<Style>();
            lock (gate)
            {
                foreach (BotState other in match.Bots)
                    if (other != state && other.Persona != null && string.Equals(other.Squad, squad, StringComparison.Ordinal)) used.Add(other.Persona.Style);
            }
            bool ally = match.HumanSquad != null && string.Equals(match.HumanSquad, squad, StringComparison.Ordinal) && bodyguard;
            Persona p = DrawLate(used, ally, Jitter, match.Rng);
            lock (gate)
            {
                ResetForMatch(state, match.Number);
                state.Persona = p;
                state.Squad = squad;
                if (!match.Bots.Contains(state)) match.Bots.Add(state);
                match.Late++;
                botsDrawn++;
            }
        }

        private static void HookCaptures(Bindings b, object world, MatchState match)
        {
            try
            {
                object m = b.CurrentMatch(world);
                if (m == null || b.ZoneMatchType == null || !b.ZoneMatchType.IsInstanceOfType(m)) return;
                b.HookCaptures(m);
                match.CaptureMatch = new WeakReference(m);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>The match of this GS World (a new World closes the previous match first); null for the World whose match ended.</summary>
        private static MatchState Match(Bindings b, object world)
        {
            string line = null;
            MatchState match;
            lock (gate)
            {
                if (current == null || !ReferenceEquals(current.World.Target, world))
                {
                    if (closedWorld != null && ReferenceEquals(closedWorld.Target, world)) return null;
                    line = CloseMatchLocked();
                    int number = NextMatchNumber();
                    Func<int> seed = Seed;
                    int s = seed != null ? seed() : Environment.TickCount ^ (number * 7919);
                    current = new MatchState { World = new WeakReference(world), Number = number, Seed = s, Rng = new Random(s),
                                               Started = Stopwatch.GetTimestamp(), TickCalls0 = tickCalls, TickClientCalls0 = tickClientCalls, TickTicks0 = tickTicks,
                                               SampleCalls0 = sampleCalls, SampleTicks0 = sampleSpent, ApplyCalls0 = applyCalls, ApplyTicks0 = applyTicks,
                                               SiteCalls0 = siteCalls, SiteTicks0 = siteTicks };
                    tickMax = sampleMax = applyMax = siteMax = 0;
                }
                match = current;
            }
            if (line != null) Info(line);
            return match;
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

        /// <summary>Under <see cref="gate"/>: unsubscribes the capture handler; the results line (null when nothing was drawn or the limit is reached).</summary>
        private static string CloseMatchLocked()
        {
            MatchState m = current;
            current = null;
            if (m == null) return null;
            closedWorld = m.World;
            object capture = m.CaptureMatch == null ? null : m.CaptureMatch.Target;
            Bindings b = bound;
            if (capture != null && b != null)
            {
                try
                {
                    b.UnhookCaptures(capture);
                }
                catch (Exception)
                {
                }
            }
            m.CaptureMatch = null;
            totalRows += m.Rows;
            totalTables += m.Tables;
            totalSpawns += m.Spawns;
            totalLives += m.Lives;
            totalCautious += m.Cautious;
            totalConfident += m.Confident;
            totalPush += m.Push;
            if (!m.Drawn || resultLines >= LineLimit) return null;
            resultLines++;
            return ResultsLine(m);
        }

        /// <summary>
        /// "bots: personas match 3: Arc [Rusher/Joker, Objective/Stoic, Survivor/Hype], Korp [...]; difficulty row Arc 4, Korp 4
        /// (terminator Arc no, Korp no); aim team mean 1.00/1.00 Arc, 1.00/1.00 Korp; Hunter cap 1 per team; jitter 0.15; bodyguard
        /// false; mood on (counts in the results line) (patch 'botpersona')". Persona names, rows and factors only.
        /// </summary>
        private static string PersonasLine(MatchState m)
        {
            var sb = new StringBuilder(384);
            sb.Append("bots: personas match ").Append(m.Number.ToString(CultureInfo.InvariantCulture)).Append(": ");
            List<string> teams = Teams(m);
            for (int t = 0; t < teams.Count; t++)
            {
                if (t > 0) sb.Append(", ");
                sb.Append(teams[t]).Append(m.HumanSquad == teams[t] ? " (player's team)" : "").Append(" [");
                bool first = true;
                foreach (BotState s in m.Bots)
                {
                    if (s.Squad != teams[t]) continue;
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(s.Persona.Name);
                }
                sb.Append(']');
            }
            sb.Append("; difficulty row");
            for (int t = 0; t < teams.Count; t++)
            {
                int lo = 0x7fffffff, hi = -0x7fffffff - 1, applies = 0x7fffffff, count = 0;
                bool same = true;
                int first = -2;
                foreach (BotState s in m.Bots)
                {
                    if (s.Squad != teams[t]) continue;
                    count++;
                    lo = Math.Min(lo, s.Difficulty);
                    hi = Math.Max(hi, s.Difficulty);
                    applies = Math.Min(applies, s.RowApplies);
                    if (first == -2) first = s.Difficulty;
                    else if (first != s.Difficulty) same = false;
                }
                sb.Append(t > 0 ? ", " : " ").Append(teams[t]).Append(' ').Append(lo == hi ? lo.ToString(CultureInfo.InvariantCulture)
                                                                                         : lo.ToString(CultureInfo.InvariantCulture) + "-" + hi.ToString(CultureInfo.InvariantCulture));
                // The game's Terminator rule re-applies one row to every bot of an all-bot team (BalanceTeams): a second team-wide row.
                sb.Append(" (terminator ").Append(count > 0 && applies >= 2 && same && teams[t] != m.HumanSquad ? "yes" : "no").Append(')');
            }
            sb.Append("; aim team mean (errors/rotation)");
            for (int t = 0; t < teams.Count; t++)
            {
                double e = 0, r = 0;
                int count = 0;
                foreach (BotState s in m.Bots)
                {
                    if (s.Squad != teams[t]) continue;
                    count++;
                    e += s.Persona.Factor[FImprecision];
                    r += s.Persona.Factor[FRotation];
                }
                if (count == 0) continue;
                sb.Append(t > 0 ? ", " : " ").Append(teams[t]).Append(' ').Append((e / count).ToString("0.00", CultureInfo.InvariantCulture)).Append('/')
                  .Append((r / count).ToString("0.00", CultureInfo.InvariantCulture));
            }
            sb.Append("; Hunter cap ").Append(HunterCap(4).ToString(CultureInfo.InvariantCulture)).Append(" per team of up to 7 bots (snipers count); jitter ")
              .Append(Jitter.ToString("0.##", CultureInfo.InvariantCulture)).Append("; ").Append(BodyguardKey).Append(bodyguard ? " true" : " false")
              .Append("; mood on (counts in the results line); seed ").Append(m.Seed.ToString(CultureInfo.InvariantCulture)).Append(" (patch 'botpersona')");
            return sb.ToString();
        }

        /// <summary>
        /// "bots: persona results match 3: Rusher (1 bot) kills 5, deaths 4, captures 0; Objective (2 bots) ...; mood lives: cautious 2,
        /// confident 1, push 0; persona applied after rows 9, tables 12, respawns 20 (patch 'botpersona')". Counts only.
        /// </summary>
        private static string ResultsLine(MatchState m)
        {
            var sb = new StringBuilder(384);
            sb.Append("bots: persona results match ").Append(m.Number.ToString(CultureInfo.InvariantCulture)).Append(':');
            bool any = false;
            for (int st = 0; st <= (int)Style.Bodyguard; st++)
            {
                int n = 0, kills = 0, deaths = 0, captures = 0;
                foreach (BotState s in m.Bots)
                {
                    if (s.Persona == null || (int)s.Persona.Style != st) continue;
                    n++;
                    kills += s.Kills;
                    deaths += s.Deaths + (s.DeadSinceLife ? 1 : 0);
                    captures += s.Captures;
                }
                if (n == 0) continue;
                sb.Append(any ? "; " : " ").Append(((Style)st).ToString()).Append(" (").Append(n.ToString(CultureInfo.InvariantCulture)).Append(n == 1 ? " bot)" : " bots)")
                  .Append(" kills ").Append(kills.ToString(CultureInfo.InvariantCulture)).Append(", deaths ").Append(deaths.ToString(CultureInfo.InvariantCulture))
                  .Append(", captures ").Append(captures.ToString(CultureInfo.InvariantCulture));
                any = true;
            }
            sb.Append("; mood lives: cautious ").Append(m.Cautious.ToString(CultureInfo.InvariantCulture)).Append(", confident ")
              .Append(m.Confident.ToString(CultureInfo.InvariantCulture)).Append(", push ").Append(m.Push.ToString(CultureInfo.InvariantCulture))
              .Append(" (a life can count in 0, 1 or several moods, so their sum is not the bot lives)");
            if (m.Late > 0) sb.Append("; joined late ").Append(m.Late.ToString(CultureInfo.InvariantCulture));
            // Build 37: "respawns" was the count of OnRespawn hook calls (69 for 28 bot deaths in the owner's build-36 log), not of
            // lives: it is named so now, next to the bot lives (build 38: the first lives plus the deaths the persona saw).
            sb.Append("; persona applied after rows ").Append(m.Rows.ToString(CultureInfo.InvariantCulture)).Append(", tables ")
              .Append(m.Tables.ToString(CultureInfo.InvariantCulture)).Append(", OnRespawn hook calls ").Append(m.Spawns.ToString(CultureInfo.InvariantCulture))
              .Append("; bot lives ").Append(m.Lives.ToString(CultureInfo.InvariantCulture));
            double seconds = (Stopwatch.GetTimestamp() - m.Started) / (double)Stopwatch.Frequency;
            sb.Append("; cost: tick ");
            AppendCost(sb, tickCalls - m.TickCalls0, tickTicks - m.TickTicks0, tickMax, seconds);
            sb.Append(" on the GS World (includes Sample and the emote pump; client World calls ")
              .Append((tickClientCalls - m.TickClientCalls0).ToString(CultureInfo.InvariantCulture)).Append(", not timed), Sample ");
            AppendCost(sb, sampleCalls - m.SampleCalls0, sampleSpent - m.SampleTicks0, sampleMax, seconds);
            sb.Append(", Apply ");
            AppendCost(sb, applyCalls - m.ApplyCalls0, applyTicks - m.ApplyTicks0, applyMax, seconds);
            sb.Append(", row/table/respawn sites (both entry points, every World) ");
            AppendCost(sb, siteCalls - m.SiteCalls0, siteTicks - m.SiteTicks0, siteMax, seconds);
            sb.Append(" (patch 'botpersona'; captures count zone modes only)");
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

        private static List<string> Teams(MatchState m)
        {
            var teams = new List<string>(2);
            foreach (BotState s in m.Bots) if (!teams.Contains(s.Squad)) teams.Add(s.Squad);
            return teams;
        }

        /// <summary>"bot personas: 3 matches drawn (21 bots), mood lives cautious 4, confident 2, push 1; embedded.bots.personalities true, ...".</summary>
        public static string Describe()
        {
            lock (gate)
            {
                string settings = PersonalitiesKey + " " + (enabled ? "true" : "false") + ", " + JitterKey + " " + Jitter.ToString("0.##", CultureInfo.InvariantCulture) +
                                  ", " + BodyguardKey + " " + (bodyguard ? "true" : "false");
                if (matchesDrawn == 0) return "bot personas: none drawn yet (or no 'botpersona' patch); " + settings;
                return "bot personas: " + matchesDrawn.ToString(CultureInfo.InvariantCulture) + (matchesDrawn == 1 ? " match drawn (" : " matches drawn (") + botsDrawn.ToString(CultureInfo.InvariantCulture) +
                       " bots), applied after rows " + (totalRows + (current != null ? current.Rows : 0)).ToString(CultureInfo.InvariantCulture) + ", tables " +
                       (totalTables + (current != null ? current.Tables : 0)).ToString(CultureInfo.InvariantCulture) + ", OnRespawn hook calls " +
                       (totalSpawns + (current != null ? current.Spawns : 0)).ToString(CultureInfo.InvariantCulture) + ", bot lives " +
                       (totalLives + (current != null ? current.Lives : 0)).ToString(CultureInfo.InvariantCulture) + "; mood lives cautious " +
                       (totalCautious + (current != null ? current.Cautious : 0)).ToString(CultureInfo.InvariantCulture) + ", confident " +
                       (totalConfident + (current != null ? current.Confident : 0)).ToString(CultureInfo.InvariantCulture) + ", push " +
                       (totalPush + (current != null ? current.Push : 0)).ToString(CultureInfo.InvariantCulture) + "; " + settings;
            }
        }

        /// <summary>Tests: forget the state, the counters, the bindings and the settings.</summary>
        internal static void Reset()
        {
            lock (gate)
            {
                bots = new ConditionalWeakTable<object, BotState>();
                roots = new ConditionalWeakTable<object, RootState>();
                current = null;
                closedWorld = null;
                matchCounter = personaLines = resultLines = matchesDrawn = botsDrawn = 0;
                totalRows = totalTables = totalSpawns = totalCautious = totalConfident = totalPush = totalLives = 0;
                tickCalls = tickClientCalls = tickTicks = tickMax = sampleCalls = sampleSpent = sampleMax = applyCalls = applyTicks = applyMax = 0;
                siteCalls = siteTicks = siteMax = 0;
                window = false;
                windowStarted = windowTickCalls0 = windowTickTicks0 = windowClientCalls0 = 0;
                bindFailedLogged = false;
            }
            bound = null;
            bindTried = false;
            enabled = true;
            bodyguard = false;
            Interlocked.Exchange(ref jitterBits, BitConverter.DoubleToInt64Bits(DefaultJitter));
            Seed = null;
            MatchPeriod = null;
            Extension = null;
            WorldSeen = null;
            extensionDue = 0;
        }

        /// <summary>Tests: a bot's state (null when none).</summary>
        internal static BotState StateOf(object blackBoard)
        {
            BotState s;
            return blackBoard != null && bots.TryGetValue(blackBoard, out s) ? s : null;
        }

        /// <summary>Tests: install bindings made outside (a fake game).</summary>
        internal static void UseBindings(Bindings b)
        {
            bound = b;
            bindTried = true;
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

        /// <summary>The helper type patch 'botpersona' adds to Game.dll: the IL entry points and the accessors the host binds.</summary>
        public const string AccessorType = "Game.McvsBotPersona";

        /// <summary>The accessors <see cref="Bindings"/> binds (patch 'botpersona' emits them in this order; a test checks both lists).</summary>
        internal static readonly string[] AccessorNames =
        {
            "World", "IsServer", "Multiplayer", "ActivePlayers", "CurrentMatch",
            "Squad", "IsAI", "PlayerBlackBoard", "MatchStats", "Kills", "Deaths",
            "RootBlackBoard", "BlackBoardPlayer", "BlackBoardCharacter", "BlackBoardAwareness",
            "GetBehavior", "SetBehavior", "GetFloat", "SetFloat",
            "GetDanger", "SetDanger", "GetThreat", "SetThreat", "GetProximity", "SetProximity", "GetCanSprint", "SetCanSprint",
            "GetSprintDistance", "SetSprintDistance",
            "GetTarget", "SetTarget", "GetCourage", "SetCourage", "GetPanic", "SetPanic", "GetStrafeCombat", "SetStrafeCombat",
            "GetStrafeReload", "SetStrafeReload", "GetStrafeHealing", "SetStrafeHealing", "GetStrafeDelay", "SetStrafeDelay",
            "GetProtectTime", "SetProtectTime",
            "IsDead", "RespawnCount", "CurrentWeapon", "WeaponCategory",
            "TeamScoreA", "TeamScoreB", "HookCaptures", "UnhookCaptures", "CapturedPlayers", "CapturedTeam",
        };

        /// <summary>
        /// The game members the hooks read and write, as delegates over the typed accessors patch 'botpersona' emits into Game.dll
        /// (<see cref="AccessorType"/>), bound once per process with <c>Delegate.CreateDelegate</c> over <c>Func</c>/<c>Action</c> of
        /// <c>object</c>, <c>int</c>, <c>float</c>, <c>bool</c> and <c>string</c>: no reflection and no allocation per call. Also the two
        /// match types the host checks a match object against (<c>TeamBasedMatchComponent</c>, <c>ZoneBasedMatchComponent</c>).
        /// </summary>
        internal sealed class Bindings
        {
            public Func<object, object> World, Multiplayer, ActivePlayers, CurrentMatch, Squad, PlayerBlackBoard, MatchStats, RootBlackBoard, BlackBoardPlayer,
                                        BlackBoardCharacter, BlackBoardAwareness, CurrentWeapon, CapturedPlayers;
            public Func<object, bool> IsServer, IsAI, GetCanSprint, IsDead;
            public Func<object, int> Kills, Deaths, GetBehavior, GetTarget, GetStrafeCombat, GetStrafeReload, GetStrafeHealing, RespawnCount, WeaponCategory, CapturedTeam;
            public Func<object, float> GetDanger, GetThreat, GetProximity, GetSprintDistance, GetCourage, GetPanic, GetStrafeDelay, GetProtectTime, TeamScoreA, TeamScoreB;
            public Func<object, string, float> GetFloat;
            public Action<object, string, float> SetFloat;
            public Action<object, int> SetBehavior, SetTarget, SetStrafeCombat, SetStrafeReload, SetStrafeHealing;
            public Action<object, float> SetDanger, SetThreat, SetProximity, SetSprintDistance, SetCourage, SetPanic, SetStrafeDelay, SetProtectTime;
            public Action<object, bool> SetCanSprint;
            public Action<object> HookCaptures, UnhookCaptures;
            public Type TeamMatchType, ZoneMatchType;

            /// <summary>Binds every accessor of <see cref="AccessorType"/> through <paramref name="resolve"/>; null (and the problems) when one is missing.</summary>
            public static Bindings Create(Func<string, Type> resolve, List<string> problems)
            {
                Type helper = resolve(AccessorType);
                if (helper == null)
                {
                    problems.Add(AccessorType + " not found (no 'botpersona' patch in Game.dll)");
                    return null;
                }
                var b = new Bindings();
                b.World = (Func<object, object>)Bind(helper, "World", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.Multiplayer = (Func<object, object>)Bind(helper, "Multiplayer", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.ActivePlayers = (Func<object, object>)Bind(helper, "ActivePlayers", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.CurrentMatch = (Func<object, object>)Bind(helper, "CurrentMatch", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.Squad = (Func<object, object>)Bind(helper, "Squad", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.PlayerBlackBoard = (Func<object, object>)Bind(helper, "PlayerBlackBoard", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.MatchStats = (Func<object, object>)Bind(helper, "MatchStats", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.RootBlackBoard = (Func<object, object>)Bind(helper, "RootBlackBoard", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.BlackBoardPlayer = (Func<object, object>)Bind(helper, "BlackBoardPlayer", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.BlackBoardCharacter = (Func<object, object>)Bind(helper, "BlackBoardCharacter", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.BlackBoardAwareness = (Func<object, object>)Bind(helper, "BlackBoardAwareness", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.CurrentWeapon = (Func<object, object>)Bind(helper, "CurrentWeapon", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.CapturedPlayers = (Func<object, object>)Bind(helper, "CapturedPlayers", typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), problems);
                b.IsServer = (Func<object, bool>)Bind(helper, "IsServer", typeof(Func<object, bool>), new[] { typeof(object) }, typeof(bool), problems);
                b.IsAI = (Func<object, bool>)Bind(helper, "IsAI", typeof(Func<object, bool>), new[] { typeof(object) }, typeof(bool), problems);
                b.GetCanSprint = (Func<object, bool>)Bind(helper, "GetCanSprint", typeof(Func<object, bool>), new[] { typeof(object) }, typeof(bool), problems);
                b.IsDead = (Func<object, bool>)Bind(helper, "IsDead", typeof(Func<object, bool>), new[] { typeof(object) }, typeof(bool), problems);
                b.Kills = (Func<object, int>)Bind(helper, "Kills", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.Deaths = (Func<object, int>)Bind(helper, "Deaths", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.GetBehavior = (Func<object, int>)Bind(helper, "GetBehavior", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.GetTarget = (Func<object, int>)Bind(helper, "GetTarget", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.GetStrafeCombat = (Func<object, int>)Bind(helper, "GetStrafeCombat", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.GetStrafeReload = (Func<object, int>)Bind(helper, "GetStrafeReload", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.GetStrafeHealing = (Func<object, int>)Bind(helper, "GetStrafeHealing", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.RespawnCount = (Func<object, int>)Bind(helper, "RespawnCount", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.WeaponCategory = (Func<object, int>)Bind(helper, "WeaponCategory", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.CapturedTeam = (Func<object, int>)Bind(helper, "CapturedTeam", typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), problems);
                b.GetDanger = (Func<object, float>)Bind(helper, "GetDanger", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetThreat = (Func<object, float>)Bind(helper, "GetThreat", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetProximity = (Func<object, float>)Bind(helper, "GetProximity", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetSprintDistance = (Func<object, float>)Bind(helper, "GetSprintDistance", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetCourage = (Func<object, float>)Bind(helper, "GetCourage", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetPanic = (Func<object, float>)Bind(helper, "GetPanic", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetStrafeDelay = (Func<object, float>)Bind(helper, "GetStrafeDelay", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetProtectTime = (Func<object, float>)Bind(helper, "GetProtectTime", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.TeamScoreA = (Func<object, float>)Bind(helper, "TeamScoreA", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.TeamScoreB = (Func<object, float>)Bind(helper, "TeamScoreB", typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), problems);
                b.GetFloat = (Func<object, string, float>)Bind(helper, "GetFloat", typeof(Func<object, string, float>), new[] { typeof(object), typeof(string) }, typeof(float), problems);
                b.SetFloat = (Action<object, string, float>)Bind(helper, "SetFloat", typeof(Action<object, string, float>), new[] { typeof(object), typeof(string), typeof(float) }, typeof(void), problems);
                b.SetBehavior = (Action<object, int>)Bind(helper, "SetBehavior", typeof(Action<object, int>), new[] { typeof(object), typeof(int) }, typeof(void), problems);
                b.SetTarget = (Action<object, int>)Bind(helper, "SetTarget", typeof(Action<object, int>), new[] { typeof(object), typeof(int) }, typeof(void), problems);
                b.SetStrafeCombat = (Action<object, int>)Bind(helper, "SetStrafeCombat", typeof(Action<object, int>), new[] { typeof(object), typeof(int) }, typeof(void), problems);
                b.SetStrafeReload = (Action<object, int>)Bind(helper, "SetStrafeReload", typeof(Action<object, int>), new[] { typeof(object), typeof(int) }, typeof(void), problems);
                b.SetStrafeHealing = (Action<object, int>)Bind(helper, "SetStrafeHealing", typeof(Action<object, int>), new[] { typeof(object), typeof(int) }, typeof(void), problems);
                b.SetDanger = (Action<object, float>)Bind(helper, "SetDanger", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetThreat = (Action<object, float>)Bind(helper, "SetThreat", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetProximity = (Action<object, float>)Bind(helper, "SetProximity", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetSprintDistance = (Action<object, float>)Bind(helper, "SetSprintDistance", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetCourage = (Action<object, float>)Bind(helper, "SetCourage", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetPanic = (Action<object, float>)Bind(helper, "SetPanic", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetStrafeDelay = (Action<object, float>)Bind(helper, "SetStrafeDelay", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetProtectTime = (Action<object, float>)Bind(helper, "SetProtectTime", typeof(Action<object, float>), new[] { typeof(object), typeof(float) }, typeof(void), problems);
                b.SetCanSprint = (Action<object, bool>)Bind(helper, "SetCanSprint", typeof(Action<object, bool>), new[] { typeof(object), typeof(bool) }, typeof(void), problems);
                b.HookCaptures = (Action<object>)Bind(helper, "HookCaptures", typeof(Action<object>), new[] { typeof(object) }, typeof(void), problems);
                b.UnhookCaptures = (Action<object>)Bind(helper, "UnhookCaptures", typeof(Action<object>), new[] { typeof(object) }, typeof(void), problems);
                b.TeamMatchType = resolve("Game.TeamBasedMatchComponent");
                b.ZoneMatchType = resolve("Game.ZoneBasedMatchComponent");
                if (b.TeamMatchType == null) problems.Add("Game.TeamBasedMatchComponent not found");
                if (b.ZoneMatchType == null) problems.Add("Game.ZoneBasedMatchComponent not found");
                return problems.Count == 0 ? b : null;
            }

            private static Delegate Bind(Type helper, string name, Type delegateType, Type[] parameters, Type returnType, List<string> problems)
            {
                MethodInfo m = helper.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, parameters, null);
                Delegate d = m == null || m.ReturnType != returnType ? null : Delegate.CreateDelegate(delegateType, m, false);
                if (d == null) problems.Add(AccessorType + "." + name + " not found with the signature of " + delegateType.Name);
                return d;
            }
        }

        /// <summary>The bindings, made once from the runtime type of the first object the IL passes; null when a member is missing (one log line).</summary>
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
                    line = "bots: personas: the game's members were not found (" + string.Join("; ", problems.ToArray()) +
                           "): every bot keeps the game's settings (patch 'botpersona' inert)";
                }
                b = bound;
            }
            if (line != null) Info(line);
            return b;
        }

        /// <summary>Type names looked up in Game.dll (the given assembly), then in the assembly of <c>Gameloft.Engine.Component</c>.</summary>
        internal static Func<string, Type> RuntimeResolver(Assembly game)
        {
            Assembly engine = null;
            for (Type t = game.GetType("Game.PlayerComponent"); t != null && engine == null; t = t.BaseType)
            {
                if (t.FullName == "Gameloft.Engine.Component") engine = t.Assembly;
            }
            return name =>
            {
                Type t = game.GetType(name);
                if (t == null && engine != null) t = engine.GetType(name);
                return t;
            };
        }
    }
}
