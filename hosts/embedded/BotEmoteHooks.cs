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

namespace McvsOffline
{
    /// <summary>
    /// Build 36 part 3, patch 'botemotes' (Game.dll, Android and PC): bots use the game's emotes now and then: an enemy bot may wave
    /// (Hello) or sometimes laugh after it killed the player, ally bots may call out their ultimate, a capture, a thank-you. Calm
    /// by design: silence is the usual outcome of every event.
    /// <list type="bullet">
    /// <item>The patch's handlers (<c>Game.McvsBotEmotes</c>) call <see cref="BotEmoteEvent"/> for the GS World's deaths, damage, emote
    /// components (spawned, unspawned, each emote broadcast), zone and token captures, and the player's World's emotes (counted as
    /// "seen"). A handler only records and queues: it never sends.</item>
    /// <item><see cref="Pump"/> runs from patch 'botpersona''s per-bot tick (<c>BT_Root.OnUpdate</c> on the GS World, the game thread)
    /// when something is due: it polls the bots once per second (first spawn, ultimate charge, whether each bot sees a target) and
    /// sends the queued emotes whose time has come. <c>SendEmote</c> is called only there (<see cref="Send"/> refuses anywhere else):
    /// the GS broadcasts an emote to the clients only when it is not executing an RPC, which an event handler may be.</item>
    /// </list>
    /// The reaction model (<see cref="Director"/>): one bot at most reacts to an event; a draw with a small chance (times the level,
    /// the bot's temperament from part 2, a per-trigger fatigue) decides whether it emotes at all; then a per-bot cooldown and budget,
    /// a match budget, a cap per rolling minute for the whole match (ally first-person lines included; 3 on "normal"), a minimum
    /// spacing between any two, a long cooldown for ultimate callouts; at send time the bot must be alive and out of danger (no panic,
    /// no healing need, no target seen in the last 1.5 s) and the player must not have taken or dealt damage in the last 4 s (except
    /// after a bot killed the player). Settings <c>embedded.bots.emotes</c> (off, calm, normal, lively; default normal) and
    /// <c>embedded.bots.emoteProbe</c> (default false). One <c>bots: emotes match N</c> line when a match ends (counts only).
    /// <para>
    /// Build 37: the player's World is subscribed for the "seen" count from the host's client World (<see cref="PlayerWorld"/>) at
    /// the match's first look, not only at a BT_Root's first tick there; a line says when and how; the match line adds the
    /// subscription, the raw client emote events with the reasons the uncounted ones were left out, per-trigger draws, wins,
    /// sends and suppressions, the player's deaths, and the cost of the pump and the handlers.
    /// </para>
    /// </summary>
    public static class BotEmoteHooks
    {
        /// <summary>settings.json key: off, calm, normal (the default) or lively.</summary>
        public const string LevelKey = "embedded.bots.emotes";

        /// <summary>settings.json key: the device probe (default false): the first enemy bot waves at its first spawn and laughs at its first kill of the player.</summary>
        public const string ProbeKey = "embedded.bots.emoteProbe";

        public const string DefaultLevel = "normal";
        public const int LevelOff = 0, LevelCalm = 1, LevelNormal = 2, LevelLively = 3;
        public static readonly string[] LevelNames = { "off", "calm", "normal", "lively" };

        /// <summary>The kind numbers the patch's handlers pass (BotEmotesPatch.Kind*).</summary>
        public const int KindDeath = 1, KindDamage = 2, KindEmoteSpawned = 3, KindEmoteUnspawned = 4, KindZoneCaptured = 5, KindTokenCaptured = 6,
                         KindEmoteBroadcast = 7, KindEmoteSeen = 8;

        /// <summary>The game's <c>CharacterEmoteComponent.Emote</c> values (the reflection contract test checks them on both builds).</summary>
        public const int GroupUp = 0, AbilityStatus = 1, Affirmative = 2, Thanks = 3, Hello = 4, Laugh = 5, VoiceLine = 6, EmoteCount = 7;

        internal static readonly string[] EmoteNames = { "GroupUp", "AbilityStatus", "Affirmative", "Thanks", "Hello", "Laugh", "VoiceLine" };

        /// <summary>GroupUp, AbilityStatus, Affirmative and Thanks reach only the human players of the emitter's team; the other three reach everyone.</summary>
        public static bool TeamOnly(int emote)
        {
            return emote >= GroupUp && emote <= Thanks;
        }

        public const string TeamASquad = "Arc", TeamBSquad = "Korp";

        /// <summary>At most this many "bots: emotes" and probe lines per process.</summary>
        public const int LineLimit = 200;

        /// <summary>The bots are polled this often; a queued emote is looked at this often.</summary>
        public const double PollSeconds = 1.0, QueueSeconds = 0.2;

        /// <summary>The player counts as fighting for this long after taking or dealing damage.</summary>
        public const double PlayerCombatSeconds = 4.0;

        /// <summary>The player's damage events up to this long after its death still belong to the kill (the order of the two events is the game's).</summary>
        public const double KillShotGraceSeconds = 0.5;

        /// <summary>A bot counts as in combat for this long after its awareness saw a target.</summary>
        public const double SeenTargetSeconds = 1.5;

        /// <summary>The player killed an enemy this soon after it hit an ally bot: that bot may say thanks.</summary>
        public const double SavedSeconds = 4.0;

        public const int MaxBots = 32;

        // ---- settings (written at start, read on the game thread)
        private static volatile int level = LevelNormal;
        private static volatile bool probe;
        private static volatile Action<string> info;

        private static readonly object gate = new object();
        private static ConditionalWeakTable<object, BotRef> botsByPlayer = new ConditionalWeakTable<object, BotRef>();
        private static ConditionalWeakTable<object, EmoteRef> emotes = new ConditionalWeakTable<object, EmoteRef>();       // character -> its emote component
        private static ConditionalWeakTable<object, OwnerRef> owners = new ConditionalWeakTable<object, OwnerRef>();       // emote component -> its character
        private static ConditionalWeakTable<object, HitRef> hits = new ConditionalWeakTable<object, HitRef>();             // enemy player -> the ally bot it hit last
        private static MatchState current;
        private static WeakReference closedWorld;    // the World of the match that ended last: no new match for it (its teardown)
        private static WeakReference seenWorld;      // the player's World whose emote event we counted
        private static string seenSource;            // build 37: how it was found (the host's client World, or a BT_Root's first tick there)
        private static long seenHookedAt;            // build 37: when (Stopwatch ticks)
        private static long clientRootTicks, seenOutsideMatch, seenHooks;
        private static int matchCounter, lines, matchesClosed;
        private static readonly long[] totalSent = new long[EmoteCount];
        private static long totalBroadcast, totalSeen, totalSuppressed, refusedOutsidePump;
        private static bool bindFailedLogged;
        private static volatile Bindings bound;
        private static volatile bool bindTried;
        private static int pumping;                  // > 0 only inside Pump (the game thread): the only place SendEmote may run

        /// <summary>The embedded host's log ("[game]"); null: no lines, counters only.</summary>
        public static void Configure(Action<string> infoLine)
        {
            info = infoLine;
        }

        /// <summary>The two settings (read at start). An unknown level is the default.</summary>
        public static void ConfigureBotEmotes(string levelName, bool probeOn)
        {
            level = ParseLevel(levelName);
            probe = probeOn;
        }

        public static int ParseLevel(string name)
        {
            string n = (name ?? "").Trim().ToLowerInvariant();
            for (int i = 0; i < LevelNames.Length; i++) if (n == LevelNames[i]) return i;
            return LevelNormal;
        }

        public static int Level { get { return level; } }

        public static string LevelName { get { return LevelNames[level]; } }

        public static bool Probe { get { return probe; } }

        /// <summary>Whether the pump has anything to do (the host installs it in part 2's tick only then).</summary>
        public static bool Active { get { return level != LevelOff || probe; } }

        /// <summary>The current match period (the host: <c>MatchClock.Period</c>); null: our own count.</summary>
        public static Func<int> MatchPeriod { get; set; }

        /// <summary>The bot's temperament from part 2 (<c>BotPersonaHooks.TemperamentOf</c>, by its blackboard); -1 or null: unknown.</summary>
        public static Func<object, int> TemperamentOf { get; set; }

        /// <summary>
        /// Build 37: the player's World as the host knows it (<c>GameApplication.Instance.World</c>, the client World; null: not
        /// known). The pump subscribes it at a match's first look (and again each second until it is found), so the "seen on the
        /// player's World" count no longer depends on a BT_Root ticking there. Called on the game thread.
        /// </summary>
        public static Func<object> PlayerWorld { get; set; }

        /// <summary>Build 37: where the player's World came from.</summary>
        internal const string FromHost = "the host's client World", FromRootTick = "a BT_Root's first tick there";

        /// <summary>Tests: the clock of the event handlers (Stopwatch ticks); the pump gets its time from the tick.</summary>
        internal static Func<long> Now = Stopwatch.GetTimestamp;

        // Build 38 (the build-37 report, item 8): a pump or handler call of 8 ms or more goes to the host's slow-call line (this
        // file compiles alone in the tests' fixtures, so the host sets a delegate).
        internal const string SlowPump = "emote pump (its lock wait not counted)", SlowHandler = "emote handler";

        /// <summary>Build 38: the host's note of a slow call (kind, Stopwatch start, Stopwatch ticks), or null.</summary>
        public static Action<string, long, long> SlowCall;

        /// <summary>Build 38: 8 ms in Stopwatch ticks.</summary>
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

        /// <summary>Tests: the seed of a match's draws (null: from the clock).</summary>
        internal static Func<int> Seed;

        /// <summary>True only while <see cref="Pump"/> runs (tests check that every send happens inside it).</summary>
        internal static bool InPump { get { return pumping > 0; } }

        /// <summary>Sends refused because they were not made from the pump (must stay 0; tests).</summary>
        internal static long RefusedOutsidePump { get { return refusedOutsidePump; } }

        // =========================================================================================== the reaction model (pure)

        /// <summary>What a bot reacts to.</summary>
        public enum Trigger
        {
            KilledPlayer, Streak, KilledBot, Capture, CaptureWithPlayer, UltCharging, UltReady, EnemyUltReady, MatchStart, Saved,
        }

        internal const int TriggerCount = 10;

        /// <summary>Why a reaction that won its draw was not sent.</summary>
        public enum Reason
        {
            Cooldown, Budget, Rate, Spacing, Danger, PlayerFighting, Dead, Stale, NoComponent, Queue, Failed,
        }

        internal const int ReasonCount = 11;

        internal static readonly string[] ReasonNames =
        {
            "cooldown", "budget", "rate", "spacing", "danger", "player fighting", "dead", "ultimate used", "no emote component", "queue", "failed",
        };

        /// <summary>The limits of one level (calm, normal, lively).</summary>
        internal sealed class Limits
        {
            public double ChanceScale;     // times every base chance
            public int PerMinute;          // at most this many emotes in any 60 s of the match (all bots, ally first-person lines included)
            public double Spacing;         // at least this many seconds between any two emotes
            public int MatchBudget;        // per match, all bots
            public int BotBudget;          // per bot per match
            public double CooldownScale;   // times the temperament's per-bot cooldown
            public double UltCooldown;     // an ally bot calls out its ultimate at most once per this many seconds
        }

        internal static Limits LimitsFor(int lvl)
        {
            switch (lvl)
            {
                case LevelCalm: return new Limits { ChanceScale = 0.5, PerMinute = 1, Spacing = 20, MatchBudget = 10, BotBudget = 2, CooldownScale = 1.5, UltCooldown = 360 };
                case LevelLively: return new Limits { ChanceScale = 1.6, PerMinute = 5, Spacing = 5, MatchBudget = 40, BotBudget = 7, CooldownScale = 0.7, UltCooldown = 150 };
                default: return new Limits { ChanceScale = 1.0, PerMinute = 3, Spacing = 8, MatchBudget = 24, BotBudget = 4, CooldownScale = 1.0, UltCooldown = 240 };
            }
        }

        /// <summary>The base chance that the reacting bot emotes at all (before level, temperament and fatigue): silence is the usual outcome.</summary>
        internal static double BaseChance(Trigger t)
        {
            switch (t)
            {
                case Trigger.KilledPlayer: return 0.35;
                case Trigger.Streak: return 0.25;
                case Trigger.KilledBot: return 0.04;
                case Trigger.Capture: return 0.15;
                case Trigger.CaptureWithPlayer: return 0.2;
                case Trigger.UltCharging: return 0.15;
                case Trigger.UltReady: return 0.2;
                case Trigger.EnemyUltReady: return 0.05;
                case Trigger.MatchStart: return 0.3;
                case Trigger.Saved: return 0.3;
                default: return 0;
            }
        }

        /// <summary>The candidate emotes of a trigger (weights; 0 = not a candidate). Enemy bots never get a team-only emote.</summary>
        internal static double TriggerWeight(Trigger t, bool ally, int emote)
        {
            if (!ally && TeamOnly(emote)) return 0;
            switch (t)
            {
                case Trigger.KilledPlayer: return emote == Hello ? 1.0 : emote == Laugh ? 0.5 : emote == VoiceLine ? 0.15 : 0;
                case Trigger.Streak: return emote == Laugh ? 0.6 : emote == VoiceLine ? 0.6 : emote == Hello ? 0.2 : 0;
                case Trigger.KilledBot: return emote == VoiceLine ? 1.0 : 0;
                case Trigger.Capture:
                    if (ally) return emote == GroupUp ? 0.6 : emote == Affirmative ? 0.6 : emote == VoiceLine ? 0.2 : 0;
                    return emote == VoiceLine ? 1.0 : emote == Laugh ? 0.2 : 0;
                case Trigger.CaptureWithPlayer: return emote == Affirmative ? 1.0 : emote == GroupUp ? 0.3 : 0;
                case Trigger.UltCharging:
                case Trigger.UltReady: return emote == AbilityStatus ? 1.0 : 0;
                case Trigger.EnemyUltReady: return emote == VoiceLine ? 1.0 : 0;
                case Trigger.MatchStart: return emote == Hello ? 1.0 : 0;
                case Trigger.Saved: return emote == Thanks ? 1.0 : 0;
                default: return 0;
            }
        }

        /// <summary>How talkative a temperament is (Stoic, Friendly, Joker, Hype, Trash-talker; index -1: unknown).</summary>
        internal static double Talk(int temperament)
        {
            switch (temperament)
            {
                case 0: return 0.25;
                case 1: return 1.0;
                case 2: return 1.1;
                case 3: return 1.1;
                case 4: return 1.0;
                default: return 0.6;
            }
        }

        /// <summary>A temperament's per-bot cooldown in seconds (before the level's scale and a ±30 % jitter).</summary>
        internal static double Cooldown(int temperament)
        {
            switch (temperament)
            {
                case 0: return 90;
                case 1: return 40;
                case 2: return 35;
                case 3: return 35;
                case 4: return 40;
                default: return 50;
            }
        }

        /// <summary>A temperament's weight on an emote (Friendly greets and thanks, Joker laughs, Hype calls out, Trash-talker laughs at you).</summary>
        internal static double TemperamentWeight(int temperament, int emote, Trigger t)
        {
            switch (temperament)
            {
                case 1: return emote == Hello || emote == Thanks || emote == GroupUp ? 2.0 : emote == Laugh ? 0.3 : 1.0;
                case 2: return emote == Laugh || emote == VoiceLine ? 2.0 : 1.0;
                case 3: return emote == AbilityStatus || emote == GroupUp ? 2.0 : emote == VoiceLine ? 1.5 : 1.0;
                case 4:
                    if (emote == Laugh) return t == Trigger.KilledPlayer ? 2.5 : 1.5;
                    return emote == VoiceLine ? 1.3 : emote == Hello ? 0.7 : 1.0;
                default: return 1.0;
            }
        }

        /// <summary>A trigger that follows a kill: its delay starts after the game's own kill voice line.</summary>
        internal static bool KillTrigger(Trigger t)
        {
            return t == Trigger.KilledPlayer || t == Trigger.Streak || t == Trigger.KilledBot;
        }

        /// <summary>One bot as the reaction model sees it.</summary>
        internal sealed class Bot
        {
            public bool Ally;
            public int Temperament = -1;
            public double NextFree = Never;
            public int Sent;
            public int LastEmote = -1;
            public double LastUlt = Never;
            public readonly double[] Fatigue = new double[TriggerCount];      // the multiplier left after the last fire
            public readonly double[] FatigueAt = new double[TriggerCount];
            public bool Queued;
            public object Tag;

            public Bot()
            {
                for (int i = 0; i < TriggerCount; i++) Fatigue[i] = 1;
            }
        }

        /// <summary>A queued emote: sent by the pump when it is due and every gate is open, dropped at its deadline.</summary>
        internal sealed class Item
        {
            public Bot Bot;
            public Trigger Trigger;
            public int Emote;
            public double Due, Deadline;
            public bool Probe;
            public float Threshold;        // AbilityStatus: the charge the trigger saw (a lower charge at send time: the ultimate was used)
        }

        /// <summary>"Long ago" in seconds (the trimmed BCL has no <c>double.NegativeInfinity</c> field; a literal instead).</summary>
        internal const double Never = -1e9;

        /// <summary>The result of a reaction: queued, silent (lost its draw) or suppressed (with a <see cref="Reason"/>).</summary>
        internal const int Queued = -1, Silent = -2, Off = -3;

        /// <summary>
        /// The reaction model of one match (pure: times in seconds, a seeded Random; the gates are callbacks). Not thread-safe: the
        /// host calls it under its lock.
        /// </summary>
        internal sealed class Director
        {
            public readonly int Level;
            public readonly Limits L;
            private readonly Random rng;
            public readonly List<Item> Queue = new List<Item>(4);
            private readonly Queue<double> window = new Queue<double>(8);
            private double lastSent = Never;
            private readonly double[] usedAt = new double[EmoteCount];
            private readonly Bot[] usedBy = new Bot[EmoteCount];
            public readonly int[] Sent = new int[EmoteCount];
            public readonly int[] Suppressed = new int[ReasonCount];
            public int MatchSent, SilentDraws, Draws, ByAlly, ByEnemy, BotMax, Probes;
            private readonly double[] weights = new double[EmoteCount];
            // Build 37: per trigger (the owner's build-36 log could not say why no Hello or Laugh was sent): draws, draws won (the
            // chance passed), sent, suppressed (at the reaction or while queued). Won = sent + suppressed + still queued at the end.
            // Probes are not counted.
            public readonly int[] TriggerDraws = new int[TriggerCount], TriggerWon = new int[TriggerCount], TriggerSent = new int[TriggerCount],
                                  TriggerSuppressed = new int[TriggerCount];

            public Director(int level, Random rng)
            {
                Level = level;
                L = LimitsFor(level);
                this.rng = rng;
                for (int i = 0; i < EmoteCount; i++) usedAt[i] = Never;
            }

            /// <summary>The fatigue multiplier of a trigger for a bot now: ×0.6 per fire, back to 1 over 60 s.</summary>
            public static double FatigueOf(Bot bot, Trigger t, double now)
            {
                int k = (int)t;
                double m = bot.Fatigue[k];
                if (m >= 1) return 1;
                double recovered = (now - bot.FatigueAt[k]) / 60.0;
                if (recovered >= 1) return 1;
                return 1 - (1 - m) * (1 - (recovered < 0 ? 0 : recovered));
            }

            /// <summary>
            /// One event for one bot (the caller picked it: at most one bot reacts to an event). Returns <see cref="Queued"/>,
            /// <see cref="Silent"/>, <see cref="Off"/> or the <see cref="Reason"/> it was suppressed for. <paramref name="threshold"/>: the
            /// ultimate charge an AbilityStatus is about.
            /// </summary>
            public int React(Bot bot, Trigger t, double now, bool revenge, float threshold)
            {
                if (Level == LevelOff || bot == null) return Off;
                Draws++;
                TriggerDraws[(int)t]++;
                double p = BaseChance(t) * L.ChanceScale * Talk(bot.Temperament) * FatigueOf(bot, t, now);
                if (revenge) p *= 1.4;
                if (p > 0.9) p = 0.9;
                if (rng.NextDouble() >= p)
                {
                    SilentDraws++;
                    return Silent;
                }
                TriggerWon[(int)t]++;
                if (bot.Queued || Queue.Count >= 2) return Suppress(Reason.Queue, t);
                if (MatchSent >= L.MatchBudget || bot.Sent >= L.BotBudget) return Suppress(Reason.Budget, t);
                if (now < bot.NextFree) return Suppress(Reason.Cooldown, t);
                if ((t == Trigger.UltCharging || t == Trigger.UltReady) && now - bot.LastUlt < L.UltCooldown) return Suppress(Reason.Cooldown, t);
                int emote = PickEmote(bot, t, revenge, now);
                if (emote < 0)
                {
                    TriggerWon[(int)t]--;   // no candidate emote: a silent draw after all
                    SilentDraws++;
                    return Silent;
                }
                int k = (int)t;
                bot.Fatigue[k] = FatigueOf(bot, t, now) * 0.6;
                bot.FatigueAt[k] = now;
                // After a kill the game plays its own kill (and multi-kill) voice line at once: start after it.
                double delay = KillTrigger(t) ? 2.0 + 1.5 * rng.NextDouble() : 0.6 + 1.9 * rng.NextDouble();
                var item = new Item { Bot = bot, Trigger = t, Emote = emote, Due = now + delay, Threshold = threshold };
                item.Deadline = item.Due + (t == Trigger.KilledPlayer ? 6.0 : 4.0);
                Queue.Add(item);
                bot.Queued = true;
                return Queued;
            }

            /// <summary>The device probe: an emote for a bot outside the model (no draw, budget, spacing or rate; counted apart).</summary>
            public Item QueueProbe(Bot bot, int emote, double due, double deadline)
            {
                var item = new Item { Bot = bot, Trigger = Trigger.MatchStart, Emote = emote, Due = due, Deadline = deadline, Probe = true };
                Queue.Add(item);
                return item;
            }

            private int Suppress(Reason r, Trigger t)
            {
                Suppressed[(int)r]++;
                TriggerSuppressed[(int)t]++;
                return (int)r;
            }

            /// <summary>Build 37: the reactions still queued when the match ended (dropped without a reason; probes not counted).</summary>
            public int Pending
            {
                get
                {
                    int n = 0;
                    foreach (Item q in Queue) if (!q.Probe) n++;
                    return n;
                }
            }

            private int PickEmote(Bot bot, Trigger t, bool revenge, double now)
            {
                double total = 0;
                for (int e = 0; e < EmoteCount; e++)
                {
                    double w = TriggerWeight(t, bot.Ally, e);
                    if (w > 0)
                    {
                        w *= TemperamentWeight(bot.Temperament, e, t);
                        if (revenge && e == Laugh) w *= 2;
                        if (e == bot.LastEmote) w *= 0.5;                                  // a mild preference for a change, not a rule
                        if (usedBy[e] != null && usedBy[e] != bot && now - usedAt[e] < 10) w *= 0.3;   // another bot just used it
                    }
                    weights[e] = w;
                    total += w;
                }
                if (total <= 0) return -1;
                double r = rng.NextDouble() * total;
                for (int e = 0; e < EmoteCount; e++)
                {
                    if (weights[e] <= 0) continue;
                    r -= weights[e];
                    if (r < 0) return e;
                }
                for (int e = EmoteCount - 1; e >= 0; e--) if (weights[e] > 0) return e;
                return -1;
            }

            private int InWindow(double now)
            {
                while (window.Count > 0 && now - window.Peek() >= 60) window.Dequeue();
                return window.Count;
            }

            /// <summary>
            /// Sends at most one due item. <paramref name="gate"/>: 0 when the bot may emote now, else a <see cref="Reason"/> + 1 (Dead,
            /// Stale and NoComponent drop the item; Danger and PlayerFighting make it wait until its deadline). <paramref name="send"/>:
            /// true when sent. Returns true when something was sent.
            /// </summary>
            public bool Pump(double now, Func<Item, int> gate, Func<Item, bool> send)
            {
                for (int i = 0; i < Queue.Count; i++)
                {
                    Item item = Queue[i];
                    if (item.Due > now) continue;
                    int g = gate(item);
                    int wait = -1;
                    if (g > 0)
                    {
                        var r = (Reason)(g - 1);
                        if (r == Reason.Dead || r == Reason.Stale || r == Reason.NoComponent || r == Reason.Failed)
                        {
                            Drop(i--, r);
                            continue;
                        }
                        wait = (int)r;
                    }
                    else if (!item.Probe && now - lastSent < L.Spacing) wait = (int)Reason.Spacing;
                    else if (!item.Probe && InWindow(now) >= L.PerMinute) wait = (int)Reason.Rate;
                    if (wait >= 0)
                    {
                        if (now > item.Deadline) Drop(i--, (Reason)wait);
                        continue;
                    }
                    Queue.RemoveAt(i);
                    item.Bot.Queued = HasQueued(item.Bot);
                    if (!send(item))
                    {
                        Suppressed[(int)Reason.Failed]++;
                        if (!item.Probe) TriggerSuppressed[(int)item.Trigger]++;
                        return false;
                    }
                    Record(item, now);
                    return true;
                }
                return false;
            }

            private bool HasQueued(Bot bot)
            {
                foreach (Item q in Queue) if (q.Bot == bot && !q.Probe) return true;
                return false;
            }

            private void Drop(int index, Reason r)
            {
                Item item = Queue[index];
                Queue.RemoveAt(index);
                item.Bot.Queued = HasQueued(item.Bot);
                if (item.Probe) return;
                Suppressed[(int)r]++;
                TriggerSuppressed[(int)item.Trigger]++;
            }

            private void Record(Item item, double now)
            {
                Bot bot = item.Bot;
                Sent[item.Emote]++;
                lastSent = now;
                window.Enqueue(now);
                usedAt[item.Emote] = now;
                usedBy[item.Emote] = bot;
                bot.LastEmote = item.Emote;
                if (item.Bot.Ally) ByAlly++;
                else ByEnemy++;
                if (item.Probe)
                {
                    Probes++;
                    return;
                }
                MatchSent++;
                TriggerSent[(int)item.Trigger]++;
                bot.Sent++;
                if (bot.Sent > BotMax) BotMax = bot.Sent;
                bot.NextFree = now + Cooldown(bot.Temperament) * L.CooldownScale * (0.7 + 0.6 * rng.NextDouble());
                if (item.Emote == AbilityStatus) bot.LastUlt = now;
            }

            public int SentTotal
            {
                get
                {
                    int n = 0;
                    foreach (int s in Sent) n += s;
                    return n;
                }
            }
        }

        // =========================================================================================== state

        /// <summary>One bot of the match (weakly keyed by its PlayerComponent; holds no game object strongly).</summary>
        internal sealed class BotRef
        {
            public WeakReference Player;
            public Bot Bot;
            public int Match = -1;
            public string Squad;
            public bool Alive, SeenAlive, LastKilledByPlayer, SeenKnown;
            public int LifeKills, MercId;
            public float LastSeen;
            public long SeenChangedAt;
            public float LastCharge = -1;
        }

        private sealed class EmoteRef
        {
            public object Component;   // the character's CharacterEmoteComponent (the table holds the character weakly)
        }

        private sealed class OwnerRef
        {
            public WeakReference Character;
        }

        private sealed class HitRef
        {
            public BotRef Ally;
            public long At;
        }

        private sealed class MatchState
        {
            public WeakReference World;
            public int Number;
            public int Seed;
            public Director Director;
            public Random Picker;          // which bot reacts to a capture or greets (apart from the model's draws)
            public Func<Item, int> GateFn;
            public Func<Item, bool> SendFn;
            public long PumpNow;
            public long Start;
            public WeakReference Human;
            public string HumanSquad;
            public long PlayerCombatAt = -0x3fffffffffffffffL;   // never (the trimmed BCL has no long.MinValue field)
            public long PlayerDiedAt = -0x3fffffffffffffffL;     // the player's last death (never)
            public long NextPoll;
            public bool WorldHooked;
            public WeakReference ZoneHooked, TokenHooked;
            public readonly List<BotRef> Bots = new List<BotRef>();
            public long GreetAt;
            public bool Greeted;
            public BotRef ProbeBot;
            public string ProbeHello = "not sent (no enemy bot spawned)", ProbeLaugh = "not sent (the bot did not kill the player)";
            public Item ProbeHelloItem, ProbeLaughItem;
            public readonly int[] Broadcast = new int[EmoteCount];
            public readonly int[] Seen = new int[EmoteCount];
            public int Suicides, BotsWithComponent, BotsSeen;
            // Build 37: the player's World subscription and the raw client emote events (before Seen's filters).
            public string SeenSource;                 // null: not subscribed during this match
            public bool SeenBefore;                   // subscribed before the match's first look
            public long SeenHookedAt;
            public int PlayerWorldLooks, PlayerWorldMissing;
            public int SeenRaw, SeenOwn, SeenNoCharacter, SeenNoPlayer, SeenBadEmote;
            public int ClientRootTicks;
            public int PlayerDeaths, PlayerKilledByBots, Pending;
            public long RealStart;                    // Stopwatch.GetTimestamp() at the match's first look (the cost per second)
            public long PumpCalls0, PumpTicks0, PumpWaitTicks0, HandlerCalls0, HandlerTicks0;
        }

        // ---- build 37: the cost of this patch's work on the game thread (Stopwatch ticks; no allocation)
        private static long pumpCalls, pumpTicks, pumpMax, handlerCalls, handlerTicks, handlerMax, pumpWaitTicks, pumpWaitMax;

        /// <summary>Tests: the pump's and the handlers' calls so far (the process).</summary>
        internal static long PumpCalls { get { lock (gate) return pumpCalls; } }

        internal static long HandlerCalls { get { lock (gate) return handlerCalls; } }

        // =========================================================================================== the IL entry point

        /// <summary>
        /// The patch's handlers (<c>Game.McvsBotEmotes.On*</c>): records the event and queues a reaction; never sends (it may run while
        /// the GS executes an RPC). Never throws.
        /// </summary>
        public static void BotEmoteEvent(object args, int kind)
        {
            if (args == null) return;
            Bindings b = bound;
            if (b == null) return;
            try
            {
                lock (gate)
                {
                    long started = Stopwatch.GetTimestamp();
                    try
                    {
                        Event(b, args, kind);
                    }
                    finally
                    {
                        long spent = Stopwatch.GetTimestamp() - started;
                        handlerCalls++;
                        handlerTicks += spent;
                        if (spent > handlerMax) handlerMax = spent;
                        if (spent >= SlowCallTicks) NoteSlow(SlowHandler, started, spent);   // build 38
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Under <see cref="gate"/>: one event.</summary>
        private static void Event(Bindings b, object args, int kind)
        {
            MatchState m = current;
            switch (kind)
            {
                case KindEmoteSeen: Seen(b, m, args); return;
                case KindEmoteSpawned: EmoteSpawned(b, args); return;        // also before the match's first pump
                case KindEmoteUnspawned: EmoteUnspawned(b, args); return;
            }
            if (m == null) return;
            long now = Now();
            switch (kind)
            {
                case KindDeath: Death(b, m, args, now); break;
                case KindDamage: Damage(b, m, args, now); break;
                case KindZoneCaptured: ZoneCaptured(b, m, args, now); break;
                case KindTokenCaptured: TokenCaptured(b, m, args, now); break;
                case KindEmoteBroadcast: Broadcast(b, m, args); break;
            }
        }

        // =========================================================================================== the pump (part 2's tick)

        /// <summary>
        /// Called by part 2's tick (<c>BotPersonaHooks.Extension</c>) on the GS World's game thread with a bot's blackboard and the
        /// Stopwatch time, when the previous call asked for it: polls the bots once per second, sends at most one due emote. Returns
        /// the time of the next call it wants. Never throws.
        /// </summary>
        public static long Pump(object blackBoard, long now)
        {
            long idle = now + Ticks(PollSeconds);
            if (!Active || blackBoard == null) return now + Ticks(60);
            Bindings b = Bind(blackBoard);
            if (b == null) return now + Ticks(60);
            pumping++;
            // Build 38: the pump's time starts once the lock is taken; the wait for it (the status thread's Describe takes the same
            // lock) is counted apart. Build 37 timed both together, so a 35 ms max could be a wait rather than work.
            long asked = Stopwatch.GetTimestamp(), started = 0;
            string line = null, hookLine = null;
            try
            {
                lock (gate)
                {
                    started = Stopwatch.GetTimestamp();
                    object world = b.World(blackBoard);
                    if (world == null || !b.IsServer(world)) return idle;
                    MatchState m = Match(b, world, now, out line);
                    if (m != null)
                    {
                        if (!m.WorldHooked)
                        {
                            m.WorldHooked = true;
                            b.HookWorld(world);
                        }
                        if (now >= m.NextPoll)
                        {
                            m.NextPoll = now + Ticks(PollSeconds);
                            hookLine = HookPlayerWorld(b, m, now);
                            Poll(b, world, m, now);
                        }
                        m.PumpNow = now;
                        m.Director.Pump(Seconds(m, now), m.GateFn, m.SendFn);
                        idle = m.Director.Queue.Count > 0 ? now + Ticks(QueueSeconds) : m.NextPoll;
                    }
                }
                return idle;
            }
            catch (Exception)
            {
                return idle;
            }
            finally
            {
                pumping--;
                long end = Stopwatch.GetTimestamp();
                if (started == 0) started = end;
                long spent = end - started, waited = started - asked;
                lock (gate)
                {
                    pumpCalls++;
                    pumpTicks += spent;
                    if (spent > pumpMax) pumpMax = spent;
                    pumpWaitTicks += waited;
                    if (waited > pumpWaitMax) pumpWaitMax = waited;
                }
                if (spent >= SlowCallTicks) NoteSlow(SlowPump, started, spent);   // build 38
                if (line != null) Info(line);
                if (hookLine != null) Info(hookLine);
            }
        }

        /// <summary>
        /// Build 37, under <see cref="gate"/> at the match's once-per-second look: the player's World from the host
        /// (<see cref="PlayerWorld"/>), subscribed for the emotes seen there unless it already is. The owner's build-36 log said "seen
        /// on the player's World 0" while the owner saw the ally bots' Thanks: the subscription waited for a BT_Root to tick on the
        /// client World, and nothing said whether it ever did. Returns the line to log, or null.
        /// </summary>
        private static string HookPlayerWorld(Bindings b, MatchState m, long now)
        {
            object hooked = seenWorld == null ? null : seenWorld.Target;
            if (hooked != null) return null;
            Func<object> find = PlayerWorld;
            if (find == null) return null;
            m.PlayerWorldLooks++;
            object world;
            try
            {
                world = find();
            }
            catch (Exception)
            {
                world = null;
            }
            if (world == null || b.IsServer(world))
            {
                m.PlayerWorldMissing++;
                return null;
            }
            return HookSeenLocked(b, world, FromHost, m, now);
        }

        /// <summary>Under <see cref="gate"/>: subscribes <paramref name="world"/> (the player's) for the emotes seen there; the line to log.</summary>
        private static string HookSeenLocked(Bindings b, object world, string source, MatchState m, long now)
        {
            object old = seenWorld == null ? null : seenWorld.Target;
            if (ReferenceEquals(old, world)) return null;
            if (old != null) b.UnhookSeen(old);
            seenWorld = null;
            b.HookSeen(world);
            seenWorld = new WeakReference(world);
            seenSource = source;
            seenHookedAt = now;
            seenHooks++;
            string when;
            if (m != null)
            {
                m.SeenSource = source;
                m.SeenHookedAt = now;
                m.SeenBefore = false;
                when = "match " + m.Number.ToString(CultureInfo.InvariantCulture) + ", +" + Seconds(m, now).ToString("0.0", CultureInfo.InvariantCulture) + " s";
            }
            else when = "before the match's first look";
            if (lines >= LineLimit) return null;
            lines++;
            return "bots: emotes: the player's World is subscribed for the emotes seen there (from " + source + "; " + when +
                   "; subscription " + seenHooks.ToString(CultureInfo.InvariantCulture) + " of this start)";
        }

        /// <summary>
        /// Part 2's tick saw a BT_Root for the first time (<c>BotPersonaHooks.WorldSeen</c>): on the player's World (not the GS) the
        /// emote event is counted ("seen on the player's World"); subscribed once per World, removed when the match ends. Build 37:
        /// also counted ("client BT_Root first ticks"); the pump subscribes the host's client World too (<see cref="PlayerWorld"/>),
        /// whichever comes first. Never throws.
        /// </summary>
        public static void WorldSeen(object root, object world, bool server)
        {
            if (server || !Active || root == null || world == null) return;
            try
            {
                Bindings b = Bind(root);
                if (b == null) return;
                string line;
                lock (gate)
                {
                    clientRootTicks++;
                    MatchState m = current;
                    if (m != null) m.ClientRootTicks++;
                    line = HookSeenLocked(b, world, FromRootTick, m, m != null ? m.PumpNow : 0);
                }
                if (line != null) Info(line);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>The host's match clock changed period (on the game thread): when a match ended (an even period), its line now.</summary>
        public static void MatchPeriodChanged(int before, int now)
        {
            try
            {
                if (now % 2 != 0) return;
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

        // =========================================================================================== the work

        private static long Ticks(double seconds)
        {
            return (long)(seconds * Stopwatch.Frequency);
        }

        private static double Seconds(MatchState m, long ticks)
        {
            return (ticks - m.Start) / (double)Stopwatch.Frequency;
        }

        /// <summary>The bot record of an AI player (created on first sight; its team side refreshed from the player's team).</summary>
        private static BotRef BotFor(Bindings b, MatchState m, object player)
        {
            BotRef r;
            if (!botsByPlayer.TryGetValue(player, out r))
            {
                if (m.Bots.Count >= MaxBots) return null;
                r = new BotRef { Player = new WeakReference(player) };
                botsByPlayer.Add(player, r);
            }
            if (r.Match != m.Number)
            {
                r.Match = m.Number;
                r.Bot = new Bot { Tag = r };
                r.Alive = r.SeenAlive = r.LastKilledByPlayer = r.SeenKnown = false;
                r.LifeKills = 0;
                r.LastCharge = -1;
                r.Squad = b.Squad(player) as string;
                try
                {
                    r.MercId = b.MercId(player);
                }
                catch (Exception)
                {
                    r.MercId = 0;
                }
                m.Bots.Add(r);
            }
            if (r.Squad == null) r.Squad = b.Squad(player) as string;
            r.Bot.Ally = m.HumanSquad != null && string.Equals(r.Squad, m.HumanSquad, StringComparison.Ordinal);
            return r;
        }

        private static BotRef BotIfAI(Bindings b, MatchState m, object player)
        {
            if (player == null || !b.IsAI(player)) return null;
            return BotFor(b, m, player);
        }

        private static int React(MatchState m, BotRef r, Trigger t, long now, bool revenge = false, float threshold = 0)
        {
            if (r == null) return Off;
            return m.Director.React(r.Bot, t, Seconds(m, now), revenge, threshold);
        }

        /// <summary>The once-per-second look at the match: the player, each bot's life, first spawn, target sightings and ultimate charge.</summary>
        private static void Poll(Bindings b, object world, MatchState m, long now)
        {
            object multiplayer = b.Multiplayer(world);
            var players = multiplayer == null ? null : b.ActivePlayers(multiplayer) as IEnumerable;
            if (players == null) return;
            if (m.Human == null || m.Human.Target == null)
            {
                foreach (object p in players)
                {
                    if (p == null || b.IsAI(p)) continue;
                    m.Human = new WeakReference(p);
                    m.HumanSquad = b.Squad(p) as string;
                    break;
                }
            }
            int alive = 0;
            foreach (object p in players)
            {
                if (p == null || !b.IsAI(p)) continue;
                BotRef r = BotFor(b, m, p);
                if (r == null) continue;
                object bb = b.PlayerBlackBoard(p);
                object character = bb == null ? null : b.BlackBoardCharacter(bb);
                bool isAlive = character != null && !b.IsDead(character);
                if (r.Bot.Temperament < 0 && bb != null)
                {
                    Func<object, int> temperament = TemperamentOf;
                    if (temperament != null) r.Bot.Temperament = temperament(bb);
                }
                if (isAlive)
                {
                    alive++;
                    if (!r.Alive) r.LifeKills = 0;
                    if (!r.SeenAlive)
                    {
                        r.SeenAlive = true;
                        FirstSpawn(m, r, now);
                    }
                    object awareness = b.BlackBoardAwareness(bb);
                    if (awareness != null) NoteSeen(b, r, awareness, now);
                    Charge(b, m, r, p, now);
                }
                r.Alive = isAlive;
            }
            if (alive > 0 && m.GreetAt == 0) m.GreetAt = now + Ticks(3);
            if (!m.Greeted && m.GreetAt != 0 && now >= m.GreetAt)
            {
                m.Greeted = true;
                BotRef pick = null;
                int seen = 0;
                foreach (BotRef r in m.Bots)
                {
                    if (!r.Alive || r.Match != m.Number) continue;
                    seen++;
                    if (NextDouble(m) * seen < 1) pick = r;   // each alive bot equally likely
                }
                if (pick != null) React(m, pick, Trigger.MatchStart, now);
            }
            HookMatchEvents(b, world, m);
        }

        private static double NextDouble(MatchState m)
        {
            return m.Picker.NextDouble();
        }

        /// <summary>The bot's awareness saw a target: the value changed since the last look (its own clock; only the change matters).</summary>
        private static void NoteSeen(Bindings b, BotRef r, object awareness, long now)
        {
            float seen = b.LastSeenTarget(awareness);
            if (!r.SeenKnown)
            {
                r.SeenKnown = true;
                r.LastSeen = seen;
                return;
            }
            if (seen != r.LastSeen)
            {
                r.LastSeen = seen;
                r.SeenChangedAt = now;
            }
        }

        private static void Charge(Bindings b, MatchState m, BotRef r, object player, long now)
        {
            float c = b.ElixirCharge(player);
            float last = r.LastCharge;
            r.LastCharge = c;
            if (c < 0 || last < 0) return;
            const float Ready = 0.999f;
            if (r.Bot.Ally)
            {
                if (last < Ready && c >= Ready) React(m, r, Trigger.UltReady, now, false, Ready);
                else if (last < 0.5f && c >= 0.5f && c < Ready) React(m, r, Trigger.UltCharging, now, false, 0.5f);
            }
            else if (last < Ready && c >= Ready) React(m, r, Trigger.EnemyUltReady, now);
        }

        private static void FirstSpawn(MatchState m, BotRef r, long now)
        {
            if (!probe || m.ProbeBot != null || m.HumanSquad == null || r.Bot.Ally) return;
            m.ProbeBot = r;
            double t = Seconds(m, now);
            m.ProbeHelloItem = m.Director.QueueProbe(r.Bot, Hello, t + 1.5, t + 20);
            m.ProbeHello = "queued";
        }

        private static void HookMatchEvents(Bindings b, object world, MatchState m)
        {
            if (m.ZoneHooked != null || m.TokenHooked != null) return;
            object match = b.CurrentMatch(world);
            if (match == null) return;
            if (b.ZoneMatchType != null && b.ZoneMatchType.IsInstanceOfType(match))
            {
                b.HookZone(match);
                m.ZoneHooked = new WeakReference(match);
            }
            else if (b.UpholdMatchType != null && b.UpholdMatchType.IsInstanceOfType(match))
            {
                b.HookToken(match);
                m.TokenHooked = new WeakReference(match);
            }
            else m.ZoneHooked = new WeakReference(null);   // neither: nothing to hook, do not look again
        }

        // ---- the events (under the lock; record and queue only)

        private static void Death(Bindings b, MatchState m, object args, long now)
        {
            object victimCharacter = b.DeathCharacter(args);
            object killer = b.DeathKiller(args);
            object victim = victimCharacter == null ? null : b.CharacterPlayer(victimCharacter);
            object human = m.Human == null ? null : m.Human.Target;
            if (killer == null || victim == null || ReferenceEquals(killer, victim))
            {
                m.Suicides++;   // CharacterDeathEventArgs: no inflictor means the victim's own player
                if (human != null && victim != null && ReferenceEquals(victim, human)) m.PlayerDeaths++;
                return;
            }
            BotRef killerBot = BotIfAI(b, m, killer), victimBot = BotIfAI(b, m, victim);
            bool playerKilled = human != null && ReferenceEquals(victim, human);
            if (playerKilled)
            {
                m.PlayerDiedAt = now;
                m.PlayerDeaths++;
                if (killerBot != null) m.PlayerKilledByBots++;
            }
            if (victimBot != null)
            {
                victimBot.Alive = false;
                victimBot.LifeKills = 0;
                victimBot.LastKilledByPlayer = human != null && ReferenceEquals(killer, human);
            }
            if (killerBot != null)
            {
                killerBot.LifeKills++;
                if (playerKilled)
                {
                    bool revenge = killerBot.LastKilledByPlayer;
                    killerBot.LastKilledByPlayer = false;
                    if (probe && killerBot == m.ProbeBot && m.ProbeLaughItem == null)
                    {
                        double t = Seconds(m, now);
                        m.ProbeLaughItem = m.Director.QueueProbe(killerBot.Bot, Laugh, t + 2.0, t + 20);
                        m.ProbeLaugh = "queued";
                    }
                    React(m, killerBot, Trigger.KilledPlayer, now, revenge);
                }
                else React(m, killerBot, killerBot.LifeKills >= 3 ? Trigger.Streak : Trigger.KilledBot, now);
            }
            if (human != null && ReferenceEquals(killer, human) && victimBot != null && !victimBot.Bot.Ally)
            {
                HitRef hit;
                if (hits.TryGetValue(victim, out hit) && hit.Ally != null && hit.Ally.Match == m.Number && hit.Ally.Alive &&
                    now - hit.At < Ticks(SavedSeconds))
                {
                    React(m, hit.Ally, Trigger.Saved, now);
                    hit.Ally = null;
                }
            }
        }

        private static void Damage(Bindings b, MatchState m, object args, long now)
        {
            object human = m.Human == null ? null : m.Human.Target;
            if (human == null) return;
            object inflictor = b.DamageInflictor(args);
            object victim = b.DamageVictim(args);
            if (ReferenceEquals(inflictor, human) || ReferenceEquals(victim, human))
            {
                m.PlayerCombatAt = now;
                return;
            }
            if (inflictor == null || victim == null) return;
            BotRef target;
            if (!botsByPlayer.TryGetValue(victim, out target) || target.Match != m.Number || !target.Bot.Ally) return;
            BotRef shooter;
            if (!botsByPlayer.TryGetValue(inflictor, out shooter) || shooter.Match != m.Number || shooter.Bot.Ally) return;
            HitRef hit = hits.GetValue(inflictor, k => new HitRef());
            hit.Ally = target;
            hit.At = now;
        }

        private static void EmoteSpawned(Bindings b, object args)
        {
            object component = b.SpawnedEmote(args);
            if (component == null) return;
            object character = b.EmoteCharacter(component);
            if (character == null) return;
            emotes.Remove(character);
            emotes.Add(character, new EmoteRef { Component = component });
            owners.Remove(component);
            owners.Add(component, new OwnerRef { Character = new WeakReference(character) });
        }

        private static void EmoteUnspawned(Bindings b, object args)
        {
            object component = b.UnspawnedEmote(args);
            OwnerRef owner;
            if (component == null || !owners.TryGetValue(component, out owner)) return;
            object character = owner.Character.Target;
            EmoteRef e;
            if (character != null && emotes.TryGetValue(character, out e) && ReferenceEquals(e.Component, component)) emotes.Remove(character);
            owners.Remove(component);
        }

        /// <summary>A zone captured: one bot of the capturing team among the capturers, alive, reacts (an ally with the player there: Affirmative).</summary>
        private static void ZoneCaptured(Bindings b, MatchState m, object args, long now)
        {
            int team = b.CapturedTeam(args);
            string squad = team == 0 ? TeamASquad : team == 1 ? TeamBSquad : null;
            var players = b.CapturedPlayers(args) as IEnumerable;
            if (squad == null || players == null) return;
            object human = m.Human == null ? null : m.Human.Target;
            bool withPlayer = false;
            BotRef pick = null;
            int n = 0;
            foreach (object p in players)
            {
                if (p == null) continue;
                if (human != null && ReferenceEquals(p, human))
                {
                    withPlayer = string.Equals(m.HumanSquad, squad, StringComparison.Ordinal);
                    continue;
                }
                BotRef r = BotIfAI(b, m, p);
                if (r == null || !string.Equals(r.Squad, squad, StringComparison.Ordinal) || !IsAlive(b, p)) continue;
                n++;
                if (pick == null || NextDouble(m) * n < 1) pick = r;
            }
            if (pick == null) return;
            React(m, pick, withPlayer && pick.Bot.Ally ? Trigger.CaptureWithPlayer : Trigger.Capture, now);
        }

        private static void TokenCaptured(Bindings b, MatchState m, object args, long now)
        {
            object capturer = b.TokenCapturer(args);
            BotRef r = BotIfAI(b, m, capturer);
            if (r == null || !IsAlive(b, capturer)) return;
            React(m, r, Trigger.Capture, now);
        }

        private static bool IsAlive(Bindings b, object player)
        {
            object bb = b.PlayerBlackBoard(player);
            object character = bb == null ? null : b.BlackBoardCharacter(bb);
            return character != null && !b.IsDead(character);
        }

        /// <summary>An emote broadcast on the GS World (the game's path ran: the engine's limit let it through); bots only.</summary>
        private static void Broadcast(Bindings b, MatchState m, object args)
        {
            object character = b.EmoteEventCharacter(args);
            object player = character == null ? null : b.CharacterPlayer(character);
            if (player == null || !b.IsAI(player)) return;
            int e = b.EmoteEventEmote(args);
            if (e >= 0 && e < EmoteCount) m.Broadcast[e]++;
        }

        /// <summary>An emote arrived on the player's World from another character than the player's own.</summary>
        private static void Seen(Bindings b, MatchState m, object args)
        {
            if (m == null)
            {
                seenOutsideMatch++;
                return;
            }
            // Build 37: every event is counted raw, and each one that is not counted says why.
            m.SeenRaw++;
            object character = b.EmoteEventCharacter(args);
            if (character == null)
            {
                m.SeenNoCharacter++;
                return;
            }
            object player = b.CharacterPlayer(character);
            if (player == null)
            {
                m.SeenNoPlayer++;
                return;
            }
            if (b.IsMyPlayer(player))
            {
                m.SeenOwn++;
                return;
            }
            int e = b.EmoteEventEmote(args);
            if (e >= 0 && e < EmoteCount) m.Seen[e]++;
            else m.SeenBadEmote++;
        }

        // ---- the gates and the send (the pump only)

        /// <summary>0 when the bot may emote now; else the <see cref="Reason"/> + 1.</summary>
        private static int Gate(Bindings b, MatchState m, Item item, long now)
        {
            var r = item.Bot.Tag as BotRef;
            object player = r == null ? null : r.Player.Target;
            if (player == null) return (int)Reason.Dead + 1;
            object bb = b.PlayerBlackBoard(player);
            object character = bb == null ? null : b.BlackBoardCharacter(bb);
            if (character == null || b.IsDead(character)) return (int)Reason.Dead + 1;
            if (item.Emote == AbilityStatus && b.ElixirCharge(player) < item.Threshold - 0.001f) return (int)Reason.Stale + 1;
            EmoteRef e;
            if (!emotes.TryGetValue(character, out e) || e.Component == null) return (int)Reason.NoComponent + 1;
            if (item.Probe) return 0;
            object awareness = b.BlackBoardAwareness(bb);
            if (awareness != null)
            {
                if (b.PanicHealthDamage(awareness) || b.NeedHealing(awareness)) return (int)Reason.Danger + 1;
                NoteSeen(b, r, awareness, now);
                if (r.SeenChangedAt != 0 && now - r.SeenChangedAt < Ticks(SeenTargetSeconds)) return (int)Reason.Danger + 1;
            }
            // The reaction to a kill of the player is exempt only while the player has not fought since that death (the kill shot's
            // own damage, within a short grace, does not count): a player who respawned and fights again is not talked over.
            bool killExempt = item.Trigger == Trigger.KilledPlayer && m.PlayerCombatAt <= m.PlayerDiedAt + Ticks(KillShotGraceSeconds);
            if (!killExempt && now - m.PlayerCombatAt < Ticks(PlayerCombatSeconds)) return (int)Reason.PlayerFighting + 1;
            return 0;
        }

        /// <summary>
        /// The only place that calls the game's <c>SendEmote</c>: refused unless the pump runs (part 2's tick on the GS World, never an
        /// event handler, so never while the GS executes an RPC).
        /// </summary>
        private static bool Send(Bindings b, MatchState m, Item item)
        {
            if (pumping <= 0)
            {
                refusedOutsidePump++;
                return false;
            }
            var r = item.Bot.Tag as BotRef;
            object player = r == null ? null : r.Player.Target;
            object bb = player == null ? null : b.PlayerBlackBoard(player);
            object character = bb == null ? null : b.BlackBoardCharacter(bb);
            EmoteRef e;
            if (character == null || !emotes.TryGetValue(character, out e) || e.Component == null) return false;
            int before = m.Broadcast[item.Emote];
            b.SendEmote(e.Component, item.Emote);
            if (item.Probe)
            {
                // Build 38: the bot's merc now, at the send (build 37 named the merc read at the match's first look, before the bots'
                // first PreBattle choice, so the line could name a merc the bot never played).
                try
                {
                    r.MercId = b.MercId(player);
                }
                catch (Exception)
                {
                }
                string result = "sent by the first enemy bot (merc " + r.MercId.ToString(CultureInfo.InvariantCulture) + ")" +
                                (m.Broadcast[item.Emote] > before ? ", broadcast on the GS" : ", not broadcast on the GS (the engine's limit?)");
                if (item == m.ProbeHelloItem) m.ProbeHello = result;
                else m.ProbeLaugh = result;
                string line = "bots: emote probe match " + m.Number.ToString(CultureInfo.InvariantCulture) + ": " + EmoteNames[item.Emote] + " " + result +
                              (item == m.ProbeHelloItem ? " at its first spawn" : " at its first kill of the player") +
                              "; whether it was seen on the player's World is in the match's emotes line (" + ProbeKey + ")";
                if (lines < LineLimit)
                {
                    lines++;
                    Info(line);
                }
            }
            return true;
        }

        // ---- the match

        /// <summary>The match of this GS World (a new World closes the previous match first: <paramref name="line"/>); null for the World whose match ended.</summary>
        private static MatchState Match(Bindings b, object world, long now, out string line)
        {
            line = null;
            if (current != null && ReferenceEquals(current.World.Target, world)) return current;
            if (closedWorld != null && ReferenceEquals(closedWorld.Target, world)) return null;
            line = CloseMatchLocked();
            int number = NextMatchNumber();
            Func<int> seed = Seed;
            int s = seed != null ? seed() : Environment.TickCount ^ (number * 7919);
            var m = new MatchState { World = new WeakReference(world), Number = number, Seed = s, Director = new Director(level, new Random(s)), Picker = new Random(s ^ 0x5bd1e995),
                                     Start = now, NextPoll = now };
            m.GateFn = item => Gate(b, m, item, m.PumpNow);   // made once per match: the pump allocates no delegate
            m.SendFn = item => Send(b, m, item);
            // Build 37: a subscription made before the match (a BT_Root's first tick on the client World) counts for it.
            if (seenWorld != null && seenWorld.Target != null)
            {
                m.SeenSource = seenSource;
                m.SeenHookedAt = seenHookedAt;
                m.SeenBefore = true;
            }
            m.RealStart = Stopwatch.GetTimestamp();
            m.PumpCalls0 = pumpCalls;
            m.PumpTicks0 = pumpTicks;
            m.PumpWaitTicks0 = pumpWaitTicks;
            m.HandlerCalls0 = handlerCalls;
            m.HandlerTicks0 = handlerTicks;
            pumpMax = handlerMax = pumpWaitMax = 0;
            current = m;
            return current;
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

        /// <summary>Under <see cref="gate"/>: removes every subscription of the match; the emotes line (null past the limit).</summary>
        private static string CloseMatchLocked()
        {
            MatchState m = current;
            current = null;
            if (m == null) return null;
            closedWorld = m.World;
            Bindings b = bound;
            if (b != null)
            {
                object world = m.World.Target;
                object zone = m.ZoneHooked == null ? null : m.ZoneHooked.Target;
                object token = m.TokenHooked == null ? null : m.TokenHooked.Target;
                object seen = seenWorld == null ? null : seenWorld.Target;
                Try(() => { if (world != null && m.WorldHooked) b.UnhookWorld(world); });
                Try(() => { if (zone != null) b.UnhookZone(zone); });
                Try(() => { if (token != null) b.UnhookToken(token); });
                Try(() => { if (seen != null) b.UnhookSeen(seen); });
            }
            int withComponent = 0, bots = 0;
            if (b != null)
            {
                foreach (BotRef r in m.Bots)
                {
                    if (r.Match != m.Number) continue;
                    bots++;
                    object character = null;
                    Try(() =>
                    {
                        object player = r.Player.Target;
                        object bb = player == null ? null : b.PlayerBlackBoard(player);
                        character = bb == null ? null : b.BlackBoardCharacter(bb);
                    });
                    EmoteRef e;
                    if (character != null && emotes.TryGetValue(character, out e) && e.Component != null) withComponent++;
                }
            }
            m.BotsWithComponent = withComponent;
            m.BotsSeen = bots;
            m.Pending = m.Director.Pending;
            seenWorld = null;
            seenSource = null;
            m.WorldHooked = false;
            m.ZoneHooked = m.TokenHooked = null;
            m.Director.Queue.Clear();
            matchesClosed++;
            for (int e = 0; e < EmoteCount; e++)
            {
                totalSent[e] += m.Director.Sent[e];
                totalBroadcast += m.Broadcast[e];
                totalSeen += m.Seen[e];
            }
            foreach (int s in m.Director.Suppressed) totalSuppressed += s;
            if (lines >= LineLimit) return null;
            lines++;
            return MatchLine(m);
        }

        private static void Try(Action a)
        {
            try
            {
                a();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// "bots: emotes match 3: level normal; sent 6 (Hello 2, Laugh 1, ...), by enemy bots 4, by ally bots 2, per bot max 2; broadcast on
        /// the GS 6, seen on the player's World 6; draws 61, silent 52; suppressed: cooldown 1, ...; emote component on 7 of 7 bots (patch 'botemotes')".
        /// Counts and merc ids only.
        /// </summary>
        private static string MatchLine(MatchState m)
        {
            Director d = m.Director;
            var sb = new StringBuilder(512);
            sb.Append("bots: emotes match ").Append(m.Number.ToString(CultureInfo.InvariantCulture)).Append(": level ").Append(LevelNames[d.Level]);
            sb.Append("; sent ").Append(d.SentTotal.ToString(CultureInfo.InvariantCulture));
            AppendCounts(sb, d.Sent);
            sb.Append(", by enemy bots ").Append(d.ByEnemy.ToString(CultureInfo.InvariantCulture)).Append(", by ally bots ").Append(d.ByAlly.ToString(CultureInfo.InvariantCulture))
              .Append(", per bot max ").Append(d.BotMax.ToString(CultureInfo.InvariantCulture)).Append(" (probes not counted)");
            int broadcast = 0, seen = 0;
            for (int e = 0; e < EmoteCount; e++)
            {
                broadcast += m.Broadcast[e];
                seen += m.Seen[e];
            }
            sb.Append("; broadcast on the GS ").Append(broadcast.ToString(CultureInfo.InvariantCulture)).Append(", seen on the player's World ")
              .Append(seen.ToString(CultureInfo.InvariantCulture));
            AppendCounts(sb, m.Seen);
            // Build 37: whether (and how) the player's World was subscribed, and its raw events.
            sb.Append("; seen hook: ");
            if (m.SeenSource == null && m.PlayerWorldLooks == 0) sb.Append("never (no player's World from the host, no client BT_Root tick)");
            else if (m.SeenSource == null)
                sb.Append("never (the player's World looked for ").Append(m.PlayerWorldLooks.ToString(CultureInfo.InvariantCulture)).Append(" times, not found ")
                  .Append(m.PlayerWorldMissing.ToString(CultureInfo.InvariantCulture)).Append(')');
            else if (m.SeenBefore) sb.Append("subscribed before the match (").Append(m.SeenSource).Append(')');
            else sb.Append("subscribed at +").Append(Seconds(m, m.SeenHookedAt).ToString("0.0", CultureInfo.InvariantCulture)).Append(" s (").Append(m.SeenSource).Append(')');
            sb.Append(", client emote events ").Append(m.SeenRaw.ToString(CultureInfo.InvariantCulture)).Append(" (not counted: the player's own ")
              .Append(m.SeenOwn.ToString(CultureInfo.InvariantCulture)).Append(", no character ").Append(m.SeenNoCharacter.ToString(CultureInfo.InvariantCulture))
              .Append(", no player ").Append(m.SeenNoPlayer.ToString(CultureInfo.InvariantCulture)).Append(", unknown emote ")
              .Append(m.SeenBadEmote.ToString(CultureInfo.InvariantCulture)).Append("), client BT_Root first ticks ")
              .Append(m.ClientRootTicks.ToString(CultureInfo.InvariantCulture));
            sb.Append("; draws ").Append(d.Draws.ToString(CultureInfo.InvariantCulture)).Append(", silent ").Append(d.SilentDraws.ToString(CultureInfo.InvariantCulture));
            sb.Append("; suppressed:");
            for (int r = 0; r < ReasonCount; r++)
                sb.Append(r == 0 ? " " : ", ").Append(ReasonNames[r]).Append(' ').Append(d.Suppressed[r].ToString(CultureInfo.InvariantCulture));
            sb.Append("; queued at the end ").Append(m.Pending.ToString(CultureInfo.InvariantCulture));
            // Build 37: per trigger: draws/won/sent/suppressed (won = sent + suppressed + queued at the end).
            sb.Append("; per trigger (draws/won/sent/suppressed):");
            bool anyTrigger = false;
            for (int t = 0; t < TriggerCount; t++)
            {
                if (d.TriggerDraws[t] == 0) continue;
                sb.Append(anyTrigger ? ", " : " ").Append(((Trigger)t).ToString()).Append(' ').Append(d.TriggerDraws[t].ToString(CultureInfo.InvariantCulture))
                  .Append('/').Append(d.TriggerWon[t].ToString(CultureInfo.InvariantCulture)).Append('/').Append(d.TriggerSent[t].ToString(CultureInfo.InvariantCulture))
                  .Append('/').Append(d.TriggerSuppressed[t].ToString(CultureInfo.InvariantCulture));
                anyTrigger = true;
            }
            if (!anyTrigger) sb.Append(" none");
            sb.Append("; player deaths ").Append(m.PlayerDeaths.ToString(CultureInfo.InvariantCulture)).Append(" (by bots ")
              .Append(m.PlayerKilledByBots.ToString(CultureInfo.InvariantCulture)).Append("), deaths without a killer ").Append(m.Suicides.ToString(CultureInfo.InvariantCulture))
              .Append(" (bots and the player)");
            sb.Append("; emote component on ").Append(m.BotsWithComponent.ToString(CultureInfo.InvariantCulture)).Append(" of ")
              .Append(m.BotsSeen.ToString(CultureInfo.InvariantCulture)).Append(" bots");
            // Build 37: what this patch's work cost on the game thread during the match.
            double matchSeconds = (Stopwatch.GetTimestamp() - m.RealStart) / (double)Stopwatch.Frequency;
            sb.Append("; cost: pump ");
            AppendCost(sb, pumpCalls - m.PumpCalls0, pumpTicks - m.PumpTicks0, pumpMax, matchSeconds);
            // Build 38: the pump's time is its work once it holds the lock; the wait for the lock (the status thread) apart.
            double waitMs = (pumpWaitTicks - m.PumpWaitTicks0) * 1000.0 / Stopwatch.Frequency, waitMax = pumpWaitMax * 1000.0 / Stopwatch.Frequency;
            sb.Append(", lock wait ").Append(waitMs.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms (max ")
              .Append(waitMax.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ms), handlers ");
            AppendCost(sb, handlerCalls - m.HandlerCalls0, handlerTicks - m.HandlerTicks0, handlerMax, matchSeconds);
            if (probe) sb.Append("; probe: Hello ").Append(m.ProbeHello).Append(", Laugh ").Append(m.ProbeLaugh).Append(" (probe emotes ").Append(d.Probes.ToString(CultureInfo.InvariantCulture)).Append(", counted in sent; not held by the limits, but later emotes wait for them as for any other)");
            sb.Append(" (patch 'botemotes')");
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

        private static void AppendCounts(StringBuilder sb, int[] counts)
        {
            bool any = false;
            for (int e = 0; e < EmoteCount; e++)
            {
                if (counts[e] == 0) continue;
                sb.Append(any ? ", " : " (").Append(EmoteNames[e]).Append(' ').Append(counts[e].ToString(CultureInfo.InvariantCulture));
                any = true;
            }
            if (any) sb.Append(')');
        }

        /// <summary>"bot emotes: 3 matches, sent 12 (Hello 5, ...), broadcast on the GS 12, seen on the player's World 11; embedded.bots.emotes normal, ...".</summary>
        public static string Describe()
        {
            lock (gate)
            {
                string settings = LevelKey + " " + LevelNames[level] + ", " + ProbeKey + " " + (probe ? "true" : "false");
                if (matchesClosed == 0 && current == null) return "bot emotes: no match yet (or no 'botemotes' patch); " + settings;
                long sent = 0;
                var sb = new StringBuilder(256);
                var counts = new int[EmoteCount];
                for (int e = 0; e < EmoteCount; e++)
                {
                    long n = totalSent[e] + (current != null ? current.Director.Sent[e] : 0);
                    sent += n;
                    counts[e] = (int)Math.Min(n, 0x7fffffff);
                }
                sb.Append("bot emotes: ").Append(matchesClosed.ToString(CultureInfo.InvariantCulture) + (matchesClosed == 1 ? " match" : " matches")).Append(" ended, sent ").Append(sent.ToString(CultureInfo.InvariantCulture));
                AppendCounts(sb, counts);
                // Build 38: only "sent" adds the match in progress; the other totals are the ended matches'.
                if (current != null) sb.Append(" (this match included)");
                sb.Append(", broadcast on the GS ").Append(totalBroadcast.ToString(CultureInfo.InvariantCulture)).Append(", seen on the player's World ")
                  .Append(totalSeen.ToString(CultureInfo.InvariantCulture)).Append(", suppressed ").Append(totalSuppressed.ToString(CultureInfo.InvariantCulture))
                  .Append(" (ended matches); the player's World subscribed ").Append(seenHooks.ToString(CultureInfo.InvariantCulture) + (seenHooks == 1 ? " time" : " times"))
                  .Append(", client emote events outside a match ").Append(seenOutsideMatch.ToString(CultureInfo.InvariantCulture))
                  .Append(", client BT_Root first ticks ").Append(clientRootTicks.ToString(CultureInfo.InvariantCulture)).Append("; ").Append(settings);
                return sb.ToString();
            }
        }

        /// <summary>Tests: forget the state, the counters, the bindings and the settings.</summary>
        internal static void Reset()
        {
            lock (gate)
            {
                botsByPlayer = new ConditionalWeakTable<object, BotRef>();
                emotes = new ConditionalWeakTable<object, EmoteRef>();
                owners = new ConditionalWeakTable<object, OwnerRef>();
                hits = new ConditionalWeakTable<object, HitRef>();
                current = null;
                closedWorld = null;
                seenWorld = null;
                seenSource = null;
                seenHookedAt = clientRootTicks = seenOutsideMatch = seenHooks = 0;
                pumpCalls = pumpTicks = pumpMax = handlerCalls = handlerTicks = handlerMax = pumpWaitTicks = pumpWaitMax = 0;
                matchCounter = lines = matchesClosed = 0;
                for (int e = 0; e < EmoteCount; e++) totalSent[e] = 0;
                totalBroadcast = totalSeen = totalSuppressed = refusedOutsidePump = 0;
                bindFailedLogged = false;
                pumping = 0;
            }
            bound = null;
            bindTried = false;
            level = LevelNormal;
            probe = false;
            Seed = null;
            MatchPeriod = null;
            TemperamentOf = null;
            PlayerWorld = null;
            Now = Stopwatch.GetTimestamp;
        }

        /// <summary>Tests: install bindings made outside (a fake game).</summary>
        internal static void UseBindings(Bindings b)
        {
            bound = b;
            bindTried = true;
        }

        /// <summary>Tests: the current match's model (null when none).</summary>
        internal static Director CurrentDirector
        {
            get
            {
                lock (gate)
                {
                    return current == null ? null : current.Director;
                }
            }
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

        /// <summary>The helper type patch 'botemotes' adds to Game.dll: the handlers and the accessors the host binds.</summary>
        public const string AccessorType = "Game.McvsBotEmotes";

        /// <summary>The accessors <see cref="Bindings"/> binds (patch 'botemotes' emits them in this order; a test checks both lists).</summary>
        internal static readonly string[] AccessorNames =
        {
            "World", "IsServer", "Multiplayer", "ActivePlayers", "CurrentMatch",
            "IsAI", "IsMyPlayer", "Squad", "MercId", "PlayerBlackBoard",
            "BlackBoardCharacter", "BlackBoardAwareness", "IsDead", "CharacterPlayer",
            "PanicHealthDamage", "NeedHealing", "LastSeenTarget", "ElixirCharge",
            "DeathCharacter", "DeathKiller", "DamageInflictor", "DamageVictim",
            "SpawnedEmote", "UnspawnedEmote", "EmoteCharacter", "EmoteEventCharacter", "EmoteEventEmote",
            "CapturedPlayers", "CapturedTeam", "TokenCapturer",
            "SendEmote",
            "HookWorld", "UnhookWorld", "HookSeen", "UnhookSeen", "HookZone", "UnhookZone", "HookToken", "UnhookToken",
        };

        /// <summary>
        /// The game members the hooks read, as delegates over the typed accessors patch 'botemotes' emits into Game.dll
        /// (<see cref="AccessorType"/>), bound once per process with <c>Delegate.CreateDelegate</c> over <c>Func</c>/<c>Action</c> of
        /// <c>object</c>, <c>int</c>, <c>float</c> and <c>bool</c>: no reflection and no allocation per call. Also the two match types
        /// whose capture events the host subscribes (<c>ZoneBasedMatchComponent</c>, <c>UpholdMatchComponent</c>).
        /// </summary>
        internal sealed class Bindings
        {
            public Func<object, object> World, Multiplayer, ActivePlayers, CurrentMatch, Squad, PlayerBlackBoard, BlackBoardCharacter, BlackBoardAwareness,
                                        CharacterPlayer, DeathCharacter, DeathKiller, DamageInflictor, DamageVictim, SpawnedEmote, UnspawnedEmote, EmoteCharacter,
                                        EmoteEventCharacter, CapturedPlayers, TokenCapturer;
            public Func<object, bool> IsServer, IsAI, IsMyPlayer, IsDead, PanicHealthDamage, NeedHealing;
            public Func<object, int> MercId, EmoteEventEmote, CapturedTeam;
            public Func<object, float> LastSeenTarget, ElixirCharge;
            public Action<object, int> SendEmote;
            public Action<object> HookWorld, UnhookWorld, HookSeen, UnhookSeen, HookZone, UnhookZone, HookToken, UnhookToken;
            public Type ZoneMatchType, UpholdMatchType;

            /// <summary>Binds every accessor of <see cref="AccessorType"/> through <paramref name="resolve"/>; null (and the problems) when one is missing.</summary>
            public static Bindings Create(Func<string, Type> resolve, List<string> problems)
            {
                Type helper = resolve(AccessorType);
                if (helper == null)
                {
                    problems.Add(AccessorType + " not found (no 'botemotes' patch in Game.dll)");
                    return null;
                }
                var b = new Bindings();
                b.World = O(helper, "World", problems);
                b.IsServer = B(helper, "IsServer", problems);
                b.Multiplayer = O(helper, "Multiplayer", problems);
                b.ActivePlayers = O(helper, "ActivePlayers", problems);
                b.CurrentMatch = O(helper, "CurrentMatch", problems);
                b.IsAI = B(helper, "IsAI", problems);
                b.IsMyPlayer = B(helper, "IsMyPlayer", problems);
                b.Squad = O(helper, "Squad", problems);
                b.MercId = I(helper, "MercId", problems);
                b.PlayerBlackBoard = O(helper, "PlayerBlackBoard", problems);
                b.BlackBoardCharacter = O(helper, "BlackBoardCharacter", problems);
                b.BlackBoardAwareness = O(helper, "BlackBoardAwareness", problems);
                b.IsDead = B(helper, "IsDead", problems);
                b.CharacterPlayer = O(helper, "CharacterPlayer", problems);
                b.PanicHealthDamage = B(helper, "PanicHealthDamage", problems);
                b.NeedHealing = B(helper, "NeedHealing", problems);
                b.LastSeenTarget = F(helper, "LastSeenTarget", problems);
                b.ElixirCharge = F(helper, "ElixirCharge", problems);
                b.DeathCharacter = O(helper, "DeathCharacter", problems);
                b.DeathKiller = O(helper, "DeathKiller", problems);
                b.DamageInflictor = O(helper, "DamageInflictor", problems);
                b.DamageVictim = O(helper, "DamageVictim", problems);
                b.SpawnedEmote = O(helper, "SpawnedEmote", problems);
                b.UnspawnedEmote = O(helper, "UnspawnedEmote", problems);
                b.EmoteCharacter = O(helper, "EmoteCharacter", problems);
                b.EmoteEventCharacter = O(helper, "EmoteEventCharacter", problems);
                b.EmoteEventEmote = I(helper, "EmoteEventEmote", problems);
                b.CapturedPlayers = O(helper, "CapturedPlayers", problems);
                b.CapturedTeam = I(helper, "CapturedTeam", problems);
                b.TokenCapturer = O(helper, "TokenCapturer", problems);
                b.SendEmote = (Action<object, int>)Bind(helper, "SendEmote", typeof(Action<object, int>), new[] { typeof(object), typeof(int) }, typeof(void), problems);
                b.HookWorld = A(helper, "HookWorld", problems);
                b.UnhookWorld = A(helper, "UnhookWorld", problems);
                b.HookSeen = A(helper, "HookSeen", problems);
                b.UnhookSeen = A(helper, "UnhookSeen", problems);
                b.HookZone = A(helper, "HookZone", problems);
                b.UnhookZone = A(helper, "UnhookZone", problems);
                b.HookToken = A(helper, "HookToken", problems);
                b.UnhookToken = A(helper, "UnhookToken", problems);
                b.ZoneMatchType = resolve("Game.ZoneBasedMatchComponent");
                b.UpholdMatchType = resolve("Game.UpholdMatchComponent");
                if (b.ZoneMatchType == null) problems.Add("Game.ZoneBasedMatchComponent not found");
                if (b.UpholdMatchType == null) problems.Add("Game.UpholdMatchComponent not found");
                return problems.Count == 0 ? b : null;
            }

            private static Func<object, object> O(Type h, string n, List<string> p) => (Func<object, object>)Bind(h, n, typeof(Func<object, object>), new[] { typeof(object) }, typeof(object), p);

            private static Func<object, bool> B(Type h, string n, List<string> p) => (Func<object, bool>)Bind(h, n, typeof(Func<object, bool>), new[] { typeof(object) }, typeof(bool), p);

            private static Func<object, int> I(Type h, string n, List<string> p) => (Func<object, int>)Bind(h, n, typeof(Func<object, int>), new[] { typeof(object) }, typeof(int), p);

            private static Func<object, float> F(Type h, string n, List<string> p) => (Func<object, float>)Bind(h, n, typeof(Func<object, float>), new[] { typeof(object) }, typeof(float), p);

            private static Action<object> A(Type h, string n, List<string> p) => (Action<object>)Bind(h, n, typeof(Action<object>), new[] { typeof(object) }, typeof(void), p);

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
                    line = "bots: emotes: the game's members were not found (" + string.Join("; ", problems.ToArray()) +
                           "): no bot emotes (patch 'botemotes' inert)";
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
