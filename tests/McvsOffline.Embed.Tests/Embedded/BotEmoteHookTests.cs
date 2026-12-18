using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using McvsOffline.Embed.Tests.Support;
using Xunit;
using Xunit.Abstractions;
using Trigger = McvsOffline.BotEmoteHooks.Trigger;
using Reason = McvsOffline.BotEmoteHooks.Reason;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Patch 'botemotes' (build 36 part 3) on the host side: the reaction model over a simulated 10-minute event stream at every level
    /// (the per-minute cap for the whole match, the spacing, the budgets, the cooldowns, the long ultimate cooldown, variety, silence as
    /// the usual outcome, nothing while the bot is in danger or dead or the player is fighting, enemies never use a team-only emote), the
    /// rule that the game's <c>SendEmote</c> runs only inside the pump (part 2's tick) and never from an event handler, and the entry
    /// points on a fake game bound through <see cref="BotEmoteHooks.Bindings"/> (the real accessors are checked on both builds' Game.dll
    /// by RealBotEmotesPatchTests): suicides ignored, captures filtered by the capturing team and alive, the ultimate polled and a
    /// stale AbilityStatus cancelled, alive checked before NeedHealing, the probe, the match line, every subscription removed at the end,
    /// and part 2's tick calling the pump only on the GS World, when due, without allocating.
    /// </summary>
    [Collection("GameHooks")]
    public class BotEmoteHookTests : IDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly List<string> lines = new List<string>();

        public BotEmoteHookTests(ITestOutputHelper output)
        {
            this.output = output;
            BotEmoteHooks.Reset();
            BotPersonaHooks.Reset();
            BotEmoteHooks.Configure(l => { lock (lines) lines.Add(l); });
            BotEmoteHooks.Seed = () => 3636;
        }

        public void Dispose()
        {
            BotEmoteHooks.Configure(null);
            BotEmoteHooks.Reset();
            BotPersonaHooks.Reset();
        }

        // ================================================================================== the model over 10 minutes

        private sealed class Sent
        {
            public double At;
            public SimBot Bot;
            public int Emote;
            public Trigger Trigger;
            public bool Probe;
        }

        private sealed class SimBot
        {
            public BotEmoteHooks.Bot Bot;
            public bool Danger, Dead, UltUsed;
        }

        private sealed class SimResult
        {
            public List<Sent> Sends = new List<Sent>();
            public BotEmoteHooks.Director Director;
            public List<SimBot> Bots;
            public int Violations;
            public string Violation;
        }

        /// <summary>
        /// A 10-minute match: 3 ally bots and 4 enemy bots with random temperaments; every second: kills of the player (about one a
        /// minute), kills between bots, captures, ultimate crossings, the player fighting in bursts (about half the time), each bot in
        /// danger a third of the time or dead now and then. The pump runs every 0.2 s; every send is checked against the state at that
        /// moment.
        /// </summary>
        private static SimResult Simulate(int level, int seed, double minutes = 10)
        {
            var rng = new Random(seed);
            var d = new BotEmoteHooks.Director(level, new Random(seed * 31 + 7));
            var bots = new List<SimBot>();
            for (int i = 0; i < 7; i++)
                bots.Add(new SimBot { Bot = new BotEmoteHooks.Bot { Ally = i < 3, Temperament = rng.Next(-1, 5) } });
            var result = new SimResult { Director = d, Bots = bots };
            bool playerFighting = false;
            double fightUntil = 0;
            for (double t = 0; t < minutes * 60; t += 0.2)
            {
                bool second = Math.Abs(t - Math.Round(t)) < 1e-6;
                if (second)
                {
                    // The player's fights: bursts of 5-20 s, about half the time.
                    if (t >= fightUntil)
                    {
                        playerFighting = rng.NextDouble() < 0.5;
                        fightUntil = t + 5 + rng.NextDouble() * 15;
                    }
                    foreach (SimBot b in bots)
                    {
                        b.Danger = rng.NextDouble() < 0.33;
                        if (b.Dead) b.Dead = rng.NextDouble() < 0.7;          // respawns after a few seconds
                        else if (rng.NextDouble() < 0.02) b.Dead = true;
                        b.UltUsed = rng.NextDouble() < 0.2;
                    }
                    SimBot Pick(bool? ally) => bots.Where(b => !b.Dead && (ally == null || b.Bot.Ally == ally)).OrderBy(_ => rng.Next()).FirstOrDefault();
                    if (rng.NextDouble() < 1 / 60.0) d.React(Pick(false)?.Bot, Trigger.KilledPlayer, t, rng.NextDouble() < 0.3, 0);
                    if (rng.NextDouble() < 1 / 8.0) d.React(Pick(null)?.Bot, rng.NextDouble() < 0.2 ? Trigger.Streak : Trigger.KilledBot, t, false, 0);
                    if (rng.NextDouble() < 1 / 30.0)
                    {
                        SimBot c = Pick(null);
                        if (c != null) d.React(c.Bot, c.Bot.Ally && rng.NextDouble() < 0.4 ? Trigger.CaptureWithPlayer : Trigger.Capture, t, false, 0);
                    }
                    if (rng.NextDouble() < 1 / 20.0)
                    {
                        SimBot u = Pick(null);
                        if (u != null)
                        {
                            if (u.Bot.Ally) d.React(u.Bot, rng.NextDouble() < 0.5 ? Trigger.UltCharging : Trigger.UltReady, t, false, 0.5f);
                            else d.React(u.Bot, Trigger.EnemyUltReady, t, false, 0);
                        }
                    }
                    if (rng.NextDouble() < 1 / 45.0) d.React(Pick(true)?.Bot, Trigger.Saved, t, false, 0);
                    if (t == 5) d.React(Pick(null)?.Bot, Trigger.MatchStart, t, false, 0);
                }
                double now = t;
                d.Pump(now, item =>
                {
                    SimBot b = bots.Single(x => x.Bot == item.Bot);
                    if (b.Dead) return (int)Reason.Dead + 1;
                    if (item.Emote == BotEmoteHooks.AbilityStatus && b.UltUsed) return (int)Reason.Stale + 1;
                    if (b.Danger) return (int)Reason.Danger + 1;
                    if (item.Trigger != Trigger.KilledPlayer && playerFighting) return (int)Reason.PlayerFighting + 1;
                    return 0;
                }, item =>
                {
                    SimBot b = bots.Single(x => x.Bot == item.Bot);
                    string bad = b.Dead ? "dead" : b.Danger ? "danger" : item.Trigger != Trigger.KilledPlayer && playerFighting ? "player fighting" :
                                 !b.Bot.Ally && BotEmoteHooks.TeamOnly(item.Emote) ? "team-only from an enemy" : null;
                    if (bad != null)
                    {
                        result.Violations++;
                        result.Violation = bad;
                    }
                    result.Sends.Add(new Sent { At = now, Bot = b, Emote = item.Emote, Trigger = item.Trigger, Probe = item.Probe });
                    return true;
                });
            }
            return result;
        }

        [Fact]
        public void TenMinutesOfEventsStayInsideEveryLimitAtEveryLevel()
        {
            var totals = new double[4];
            var distinct = new List<int>();
            int repeatsBySameBot = 0;
            for (int level = BotEmoteHooks.LevelOff; level <= BotEmoteHooks.LevelLively; level++)
            {
                BotEmoteHooks.Limits l = BotEmoteHooks.LimitsFor(level);
                for (int seed = 1; seed <= 40; seed++)
                {
                    SimResult r = Simulate(level, seed);
                    Assert.True(r.Violations == 0, "level " + level + " seed " + seed + ": sent while " + r.Violation);
                    totals[level] += r.Sends.Count;
                    if (level == BotEmoteHooks.LevelOff)
                    {
                        Assert.Empty(r.Sends);
                        Assert.Equal(0, r.Director.Draws);
                        continue;
                    }
                    List<Sent> s = r.Sends;
                    // The cap per rolling minute, for the whole match (ally first-person lines included).
                    for (int i = 0; i < s.Count; i++) Assert.True(s.Count(x => x.At > s[i].At - 60 && x.At <= s[i].At) <= l.PerMinute, "level " + level + ": more than " + l.PerMinute + " in a minute");
                    // The spacing between any two.
                    for (int i = 1; i < s.Count; i++) Assert.True(s[i].At - s[i - 1].At >= l.Spacing - 1e-9, "level " + level + ": " + (s[i].At - s[i - 1].At) + " s apart");
                    // The match budget and the per-bot budget.
                    Assert.True(s.Count <= l.MatchBudget);
                    foreach (var g in s.GroupBy(x => x.Bot))
                    {
                        Assert.True(g.Count() <= l.BotBudget);
                        var times = g.Select(x => x.At).ToList();
                        double cooldown = BotEmoteHooks.Cooldown(g.Key.Bot.Temperament) * l.CooldownScale * 0.7;
                        for (int i = 1; i < times.Count; i++) Assert.True(times[i] - times[i - 1] >= cooldown - 1e-9, "a bot emoted again within its cooldown");
                        // The ultimate callout: at most once per bot per several minutes.
                        var ult = g.Where(x => x.Emote == BotEmoteHooks.AbilityStatus).Select(x => x.At).ToList();
                        for (int i = 1; i < ult.Count; i++) Assert.True(ult[i] - ult[i - 1] >= l.UltCooldown, "two ultimate callouts " + (ult[i] - ult[i - 1]) + " s apart");
                        var emotes = g.Select(x => x.Emote).ToList();
                        for (int i = 1; i < emotes.Count; i++) if (emotes[i] == emotes[i - 1]) repeatsBySameBot++;
                    }
                    // Silence is the usual outcome of an event.
                    Assert.True(r.Director.SilentDraws > 2 * s.Count, "silent " + r.Director.SilentDraws + ", sent " + s.Count);
                    Assert.Equal(s.Count, r.Director.SentTotal);
                    if (level == BotEmoteHooks.LevelNormal) distinct.Add(s.Select(x => x.Emote).Distinct().Count());
                }
            }
            for (int level = 1; level < 4; level++)
                output.WriteLine(BotEmoteHooks.LevelNames[level] + ": " + (totals[level] / 40).ToString("0.0") + " emotes per 10-minute match (" + (totals[level] / 400).ToString("0.00") + " per minute)");
            output.WriteLine("normal: distinct emotes per match " + string.Join(",", distinct) + "; the same emote twice in a row by one bot " + repeatsBySameBot + " times (allowed)");
            Assert.True(totals[1] < totals[2] && totals[2] < totals[3], "calm < normal < lively");
            Assert.True(totals[2] / 400 <= 2.0, "normal averages at most 2 per minute");
            Assert.True(totals[2] / 400 >= 0.5, "normal is not silent");
            Assert.True(distinct.Average() >= 4, "variety: " + distinct.Average());
            Assert.True(distinct.Count(x => x >= 4) >= 30);
            Assert.True(repeatsBySameBot > 0, "no forced alternation: a bot may repeat an emote");
        }

        [Fact]
        public void TemperamentsWeighTheEmotesAndTheSameEmoteIsNotForbidden()
        {
            // A Trash-talker that just laughed still laughs most after killing the player (a mild preference for a change, not a rule).
            int laughs = 0, waves = 0;
            for (int i = 0; i < 4000; i++)
            {
                var d = new BotEmoteHooks.Director(BotEmoteHooks.LevelLively, new Random(i));
                var bot = new BotEmoteHooks.Bot { Ally = false, Temperament = 4, LastEmote = BotEmoteHooks.Laugh };
                if (d.React(bot, Trigger.KilledPlayer, 0, true, 0) != BotEmoteHooks.Queued) continue;
                int e = d.Queue.Single().Emote;
                Assert.False(BotEmoteHooks.TeamOnly(e));
                if (e == BotEmoteHooks.Laugh) laughs++;
                if (e == BotEmoteHooks.Hello) waves++;
            }
            output.WriteLine("revenge kill of the player by a Trash-talker that last laughed: laugh " + laughs + ", wave " + waves);
            Assert.True(laughs > waves);
            // A Friendly enemy waves after killing the player far more than it laughs.
            laughs = waves = 0;
            for (int i = 0; i < 4000; i++)
            {
                var d = new BotEmoteHooks.Director(BotEmoteHooks.LevelLively, new Random(i));
                var bot = new BotEmoteHooks.Bot { Ally = false, Temperament = 1 };
                if (d.React(bot, Trigger.KilledPlayer, 0, false, 0) != BotEmoteHooks.Queued) continue;
                int e = d.Queue.Single().Emote;
                if (e == BotEmoteHooks.Laugh) laughs++;
                if (e == BotEmoteHooks.Hello) waves++;
            }
            Assert.True(waves > 5 * laughs);
            // A Stoic is mostly silent; a kill reaction starts after the game's kill voice line (at least 2 s).
            int queued = 0;
            for (int i = 0; i < 4000; i++)
            {
                var d = new BotEmoteHooks.Director(BotEmoteHooks.LevelNormal, new Random(i));
                if (d.React(new BotEmoteHooks.Bot { Temperament = 0 }, Trigger.KilledPlayer, 10, false, 0) != BotEmoteHooks.Queued) continue;
                queued++;
                Assert.InRange(d.Queue.Single().Due, 12.0, 13.5);
            }
            output.WriteLine("Stoic reactions to a kill of the player: " + queued + " in 4000");
            Assert.InRange(queued, 200, 500);
            // Enemy bots never get a team-only emote, whatever the trigger.
            foreach (Trigger t in Enum.GetValues(typeof(Trigger)))
                for (int e = 0; e < BotEmoteHooks.EmoteCount; e++)
                    if (BotEmoteHooks.TeamOnly(e)) Assert.Equal(0, BotEmoteHooks.TriggerWeight(t, false, e));
        }

        // ================================================================================== send only from the tick

        /// <summary>
        /// The game's SendEmote has exactly one call site in the host, inside <c>Send</c>, which refuses unless the pump runs; event
        /// handlers only queue (the GS broadcasts an emote to the clients only when it is not executing an RPC).
        /// </summary>
        [Fact]
        public void SendEmoteIsCalledOnlyFromThePump()
        {
            string source = FixtureCompiler.RepoSource("hosts", "embedded", "BotEmoteHooks.cs");
            Assert.Single(Regex.Matches(source, @"\.SendEmote\("));
            int call = source.IndexOf("b.SendEmote(", StringComparison.Ordinal);
            int send = source.LastIndexOf("private static bool Send(", call, StringComparison.Ordinal);
            Assert.True(send > 0, "SendEmote is called outside Send");
            Assert.Contains("if (pumping <= 0)", source.Substring(send, call - send));
            Assert.Single(Regex.Matches(source, @"\bSend\(b, m, item\)"));   // Send's only caller: the match's send callback
            Assert.Single(Regex.Matches(source, @"\.SendFn\b(?! =)"));            // which only the pump passes to the director
            int pump = source.IndexOf("public static long Pump(", StringComparison.Ordinal);
            int pumpEnd = source.IndexOf("public static void WorldSeen(", StringComparison.Ordinal);
            int caller = source.IndexOf("m.SendFn);", StringComparison.Ordinal);
            Assert.InRange(caller, pump, pumpEnd);

            // At run time: every event kind through the handler entry sends nothing; the pump sends, inside itself only.
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("lively", true);
            game.Start(3, 4);
            game.Pump(0);
            for (int i = 0; i < 60; i++)
            {
                game.Advance(1);
                int before = game.Sends.Count;
                FakeBot enemy = game.Bots[3 + i % 4], ally = game.Bots[i % 3];
                game.Kill(game.HumanPlayer, enemy.Player);
                game.KillBot(ally, enemy);
                game.Capture(enemy.Squad == "Korp" ? 1 : 0, enemy.Player);
                game.Damage(enemy.Player, ally.Player);
                Assert.Equal(before, game.Sends.Count);   // handlers never send
                game.Respawn(ally);
                game.Respawn(enemy);
                game.Respawn(game.HumanBot);
                game.Pump(0.2);
                game.Pump(0.2);
            }
            output.WriteLine(game.Sends.Count + " sends, all inside the pump");
            Assert.NotEmpty(game.Sends);
            Assert.All(game.Sends, s => Assert.True(s.InPump));
            Assert.Equal(0, BotEmoteHooks.RefusedOutsidePump);
        }

        // ================================================================================== the entry points on a fake game

        [Fact]
        public void AKillOfThePlayerMayGetAWaveAfterTheGamesKillLineAndSuicidesAreIgnored()
        {
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("lively", false);
            game.Start(3, 4);
            game.Pump(0);
            Assert.Equal(1, game.WorldHooks);
            // A suicide: Killer is the victim's own player (CharacterDeathEventArgs without an inflictor).
            FakeBot enemy = game.Bots[3];
            game.Kill(enemy.Player, enemy.Player);
            Assert.Equal(0, BotEmoteHooks.CurrentDirector.Draws);
            game.Settle();
            // Kills of the player by enemy bots: every reaction comes 2 s or more after the kill.
            int reactions = 0;
            for (int i = 0; i < 200 && game.Sends.Count < 3; i++)
            {
                game.Respawn(game.HumanBot);
                game.Advance(30);
                game.Pump(0);
                FakeBot killer = game.Bots[3 + i % 4];
                killer.SeenTarget += 1;   // it saw the player just now
                double killAt = game.Seconds;
                int before = game.Sends.Count;
                game.Kill(killer.Player, game.HumanPlayer);
                for (int k = 0; k < 50; k++) game.Pump(0.2);
                if (game.Sends.Count > before)
                {
                    reactions++;
                    FakeSend s = game.Sends.Last();
                    Assert.True(s.At - killAt >= 2.0 - 1e-9, "sent " + (s.At - killAt) + " s after the kill");
                    Assert.Same(killer, s.Bot);
                    Assert.False(BotEmoteHooks.TeamOnly(s.Emote));
                }
            }
            output.WriteLine(reactions + " reactions: " + string.Join(", ", game.Sends.Select(s => BotEmoteHooks.EmoteNames[s.Emote])));
            Assert.True(reactions >= 1);
            Assert.Contains(game.Sends, s => s.Emote == BotEmoteHooks.Hello || s.Emote == BotEmoteHooks.Laugh || s.Emote == BotEmoteHooks.VoiceLine);
        }

        /// <summary>
        /// The reaction to a kill of the player is exempt from the player-fighting gate only while the player has not fought since that
        /// death: held by the bot's own combat until the player respawned and fights again, it waits and is dropped at its deadline.
        /// </summary>
        [Fact]
        public void AReactionToAKillOfThePlayerWaitsWhenThePlayerFightsAgainAfterRespawning()
        {
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("lively", false);
            BotEmoteHooks.Seed = () => 7;
            game.Start(3, 4);
            game.Pump(0);
            game.Advance(10);
            game.Pump(0);
            game.Settle();
            FakeBot killer = game.Bots[3];
            for (int i = 0; i < 400 && !BotEmoteHooks.CurrentDirector.Queue.Any(q => q.Trigger == Trigger.KilledPlayer); i++)
            {
                game.Respawn(game.HumanBot);
                game.Advance(60);
                game.Pump(0);
                game.Sends.Clear();
                game.Damage(killer.Player, game.HumanPlayer);   // the kill shot (its damage just before the death)
                game.Kill(killer.Player, game.HumanPlayer);
            }
            double due = BotEmoteHooks.CurrentDirector.Queue.Single(q => q.Trigger == Trigger.KilledPlayer).Due;
            // The killer is busy (it keeps seeing a target) past the reaction's due time: held as danger.
            while (game.Seconds < due + 0.5) { killer.SeenTarget += 1; game.Pump(0.25); }
            Assert.DoesNotContain(game.Sends, s => s.Bot == killer);
            Assert.Contains(BotEmoteHooks.CurrentDirector.Queue, q => q.Trigger == Trigger.KilledPlayer);
            // The player respawns and fights: the reaction waits (player fighting) and is dropped at its deadline.
            game.Respawn(game.HumanBot);
            int fightingBefore = BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.PlayerFighting];
            for (int i = 0; i < 48; i++)
            {
                game.Damage(game.HumanPlayer, game.Bots[4].Player);
                game.Pump(0.25);
            }
            Assert.DoesNotContain(game.Sends, s => s.Bot == killer);
            Assert.DoesNotContain(BotEmoteHooks.CurrentDirector.Queue, q => q.Trigger == Trigger.KilledPlayer);
            Assert.True(BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.PlayerFighting] > fightingBefore);
        }

        [Fact]
        public void NothingIsSentWhileThePlayerFightsOrTheBotIsInDangerAndAliveIsCheckedFirst()
        {
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("lively", false);
            BotEmoteHooks.Seed = () => 11;
            game.Start(3, 4);
            game.Pump(0);
            game.Advance(10);
            game.Pump(0);
            game.Settle();
            FakeBot ally = game.Bots[0], enemy = game.Bots[3];
            // Queue reactions (zone captures by the ally) until one is queued.
            for (int i = 0; i < 400 && BotEmoteHooks.CurrentDirector.Queue.Count == 0; i++) game.Capture(0, ally.Player);
            Assert.NotEmpty(BotEmoteHooks.CurrentDirector.Queue);
            // The player is fighting (damage dealt to an enemy every second): nothing is sent; the reaction is dropped at its deadline.
            for (int i = 0; i < 40; i++)
            {
                game.Damage(game.HumanPlayer, enemy.Player);
                game.Pump(0.25);
            }
            Assert.Empty(game.Sends);
            Assert.Empty(BotEmoteHooks.CurrentDirector.Queue);
            Assert.True(BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.PlayerFighting] >= 1);
            // The bot in danger (panic): nothing; then the bot dies with a reaction queued: dropped as dead, NeedHealing never read on it.
            game.Advance(10);
            ally.Panic = true;
            for (int i = 0; i < 400 && BotEmoteHooks.CurrentDirector.Queue.Count == 0; i++) game.Capture(0, ally.Player);
            for (int i = 0; i < 40; i++) game.Pump(0.25);
            Assert.Empty(game.Sends);
            Assert.True(BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.Danger] >= 1);
            ally.Panic = false;
            game.Advance(60);
            for (int i = 0; i < 400 && BotEmoteHooks.CurrentDirector.Queue.Count == 0; i++) game.Capture(0, ally.Player);
            game.Kill(ally.Player, ally.Player);   // dies (no reaction to a suicide); the fake's NeedHealing throws on a dead bot, as the game's does
            int deadBefore = BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.Dead];
            for (int i = 0; i < 40; i++) game.Pump(0.25);
            Assert.Empty(game.Sends);
            Assert.True(BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.Dead] > deadBefore);
            Assert.Equal(0, game.NeedHealingOnDead);
            // A bot that just saw a target is in combat: it waits for 1.5 s without a new sighting.
            game.Respawn(ally);
            game.Advance(120);
            game.Pump(0);
            for (int i = 0; i < 400 && BotEmoteHooks.CurrentDirector.Queue.Count == 0; i++) game.Capture(0, ally.Player);
            double due = BotEmoteHooks.CurrentDirector.Queue.Single().Due;
            while (game.Seconds < due + 1) { ally.SeenTarget += 1; game.Pump(0.25); }
            Assert.Empty(game.Sends);
            for (int i = 0; i < 12; i++) game.Pump(0.25);
            Assert.Single(game.Sends);
            Assert.Same(ally, game.Sends[0].Bot);
        }

        [Fact]
        public void CapturesAreFilteredByTheCapturingTeamAndAliveAndOneBotReacts()
        {
            var game = new FakeGame { Zone = true };
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("lively", false);
            game.Start(3, 4);
            game.Pump(0);
            Assert.Equal(1, game.ZoneHooks);
            game.Settle();
            FakeBot ally = game.Bots[0], deadAlly = game.Bots[1], enemy = game.Bots[3];
            game.KillBot(enemy, deadAlly);
            int draws = BotEmoteHooks.CurrentDirector.Draws;
            // Team B captures with an ally inside (contesting) and a dead ally: no ally reacts; only the enemy may.
            for (int i = 0; i < 50; i++) game.Capture(1, ally.Player, deadAlly.Player);
            Assert.Equal(draws, BotEmoteHooks.CurrentDirector.Draws);
            for (int i = 0; i < 50; i++) game.Capture(1, ally.Player, enemy.Player, deadAlly.Player);
            Assert.Equal(draws + 50, BotEmoteHooks.CurrentDirector.Draws);   // one reaction per event, never more
            Assert.All(BotEmoteHooks.CurrentDirector.Queue, q => Assert.False(q.Bot.Ally));
            // With the player among the capturers of the player's team, an ally's reaction is Affirmative or GroupUp.
            BotEmoteHooks.CurrentDirector.Queue.Clear();
            game.Advance(100);
            for (int i = 0; i < 400 && BotEmoteHooks.CurrentDirector.Queue.Count == 0; i++) game.Capture(0, game.HumanPlayer, ally.Player);
            BotEmoteHooks.Item item = BotEmoteHooks.CurrentDirector.Queue.Single();
            Assert.Equal(Trigger.CaptureWithPlayer, item.Trigger);
            Assert.Contains(item.Emote, new[] { BotEmoteHooks.Affirmative, BotEmoteHooks.GroupUp });
        }

        [Fact]
        public void TheUltimateIsPolledInTheTickAndAStaleCalloutIsCancelled()
        {
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("lively", false);
            game.Start(3, 4);
            game.Pump(0);
            game.Settle();
            FakeBot ally = game.Bots[0];
            int sent = 0, stale = 0, rounds = 0;
            for (int round = 0; round < 400 && (sent == 0 || stale == 0); round++)
            {
                rounds++;
                game.Advance(200);   // past the ultimate cooldown
                ally.Charge = 0.2f;
                game.Pump(0);
                game.Pump(1.0);
                ally.Charge = 1.0f;   // ready: polled at the next second
                game.Pump(1.0);
                if (BotEmoteHooks.CurrentDirector.Queue.Count == 0) continue;
                bool useIt = round % 2 == 0;
                if (useIt) ally.Charge = 0;   // the bot used its ultimate before the callout was due
                int before = game.Sends.Count, staleBefore = BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.Stale];
                for (int i = 0; i < 40; i++) game.Pump(0.25);
                if (useIt)
                {
                    Assert.Equal(before, game.Sends.Count);
                    if (BotEmoteHooks.CurrentDirector.Suppressed[(int)Reason.Stale] > staleBefore) stale++;
                }
                else if (game.Sends.Count > before)
                {
                    Assert.Equal(BotEmoteHooks.AbilityStatus, game.Sends.Last().Emote);
                    sent++;
                }
            }
            output.WriteLine(rounds + " rounds: " + sent + " callouts sent, " + stale + " cancelled because the ultimate was used");
            Assert.True(sent > 0 && stale > 0);
            Assert.Equal(0, game.ElixirEvents);   // no per-frame elixir subscription: only polls
        }

        [Fact]
        public void TheProbeWavesAtTheFirstSpawnAndLaughsAtTheFirstKillAndTheLogSaysSo()
        {
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("off", true);
            Assert.True(BotEmoteHooks.Active);
            game.Start(3, 4);
            game.Pump(0);
            for (int i = 0; i < 20; i++) game.Pump(0.25);
            FakeSend hello = Assert.Single(game.Sends);
            Assert.Equal(BotEmoteHooks.Hello, hello.Emote);
            Assert.False(hello.Bot.Ally);
            Assert.Contains(lines, l => l.StartsWith("bots: emote probe match 1: Hello sent by the first enemy bot (merc ") && l.Contains(", broadcast on the GS at its first spawn"));
            // Another enemy kills the player: nothing (level off); the probe bot does: a laugh.
            FakeBot other = game.Bots.First(b => !b.Ally && b != hello.Bot);
            game.Kill(other.Player, game.HumanPlayer);
            for (int i = 0; i < 20; i++) game.Pump(0.25);
            Assert.Single(game.Sends);
            game.Respawn(game.HumanBot);
            // Build 38: the line names the bot's merc at the send (it re-picked since the match's first look).
            hello.Bot.Player.Merc = 47;
            game.Kill(hello.Bot.Player, game.HumanPlayer);
            for (int i = 0; i < 20; i++) game.Pump(0.25);
            Assert.Equal(2, game.Sends.Count);
            Assert.Equal(BotEmoteHooks.Laugh, game.Sends[1].Emote);
            Assert.Contains(lines, l => l.StartsWith("bots: emote probe match 1: Laugh sent by the first enemy bot (merc 47)") && l.Contains("at its first kill of the player"));
            game.SeenOnClient(hello.Bot, BotEmoteHooks.Hello);
            game.EndMatch();
            string end = lines.Last();
            output.WriteLine(end);
            Assert.StartsWith("bots: emotes match 1: level off; sent 2 (Hello 1, Laugh 1)", end);
            Assert.Contains("seen on the player's World 1 (Hello 1)", end);
            Assert.Contains("; probe: Hello sent by the first enemy bot", end);
        }

        [Fact]
        public void TheMatchLineCountsAndEverySubscriptionIsRemovedAtTheEnd()
        {
            var game = new FakeGame { Zone = true };
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("normal", false);
            BotEmoteHooks.MatchPeriod = () => 3;
            game.Start(3, 4);
            BotEmoteHooks.WorldSeen(game.Bots[0].Root, game.ClientWorld, false);
            game.Pump(0);
            Assert.Equal(1, game.WorldHooks);
            Assert.Equal(1, game.ZoneHooks);
            Assert.Equal(1, game.SeenHooks);
            var rng = new Random(5);
            for (int i = 0; i < 600; i++)
            {
                FakeBot a = game.Bots[rng.Next(7)], b = game.Bots[rng.Next(7)];
                if (rng.Next(20) == 0) game.Kill(game.Bots[3 + rng.Next(4)].Player, game.HumanPlayer);
                if (a.Ally != b.Ally && rng.Next(4) == 0) game.KillBot(a, b);
                if (rng.Next(30) == 0) game.Capture(rng.Next(2), game.Bots.Select(x => x.Player).ToArray());
                game.Pump(0.5);
                game.Pump(0.5);
                foreach (FakeBot x in game.Bots) if (!x.Alive && rng.Next(5) == 0) game.Respawn(x);
                if (!game.HumanBot.Alive && rng.Next(4) == 0) game.Respawn(game.HumanBot);
            }
            game.EndMatch();
            Assert.Equal(0, game.WorldHooks);
            Assert.Equal(0, game.ZoneHooks);
            Assert.Equal(0, game.SeenHooks);
            string end = lines.Single(l => l.StartsWith("bots: emotes match "));
            output.WriteLine(end);
            Assert.Matches(@"^bots: emotes match 2: level normal; sent \d+( \([A-Za-z]+ \d+(, [A-Za-z]+ \d+)*\))?, by enemy bots \d+, by ally bots \d+, per bot max \d+ \(probes not counted\); " +
                           @"broadcast on the GS \d+, seen on the player's World \d+; seen hook: [^;]+; draws \d+, silent \d+; suppressed: cooldown \d+, budget \d+, rate \d+, " +
                           @"spacing \d+, danger \d+, player fighting \d+, dead \d+, ultimate used \d+, no emote component \d+, queue \d+, failed \d+; " +
                           @"queued at the end \d+; per trigger \(draws/won/sent/suppressed\):( [A-Za-z]+ \d+/\d+/\d+/\d+(, [A-Za-z]+ \d+/\d+/\d+/\d+)*| none); " +
                           @"player deaths \d+ \(by bots \d+\), deaths without a killer \d+ \(bots and the player\); " +
                           @"emote component on 7 of 7 bots; cost: pump \d+ calls \d+\.\d\d ms \(max \d+\.\d\d ms, \d+\.\d{3} ms per second of the match\), " +
                           @"lock wait \d+\.\d\d ms \(max \d+\.\d\d ms\), handlers \d+ calls \d+\.\d\d ms \(max \d+\.\d\d ms, \d+\.\d{3} ms per second of the match\) \(patch 'botemotes'\)$", end);
            Assert.Contains("; seen hook: subscribed before the match (a BT_Root's first tick there), client emote events 0", end);
            Assert.True(game.Sends.Count <= 3 * 10 + 3);
            Assert.DoesNotContain("player name", end);
            // After the end, the World is not reopened.
            Assert.Null(BotEmoteHooks.CurrentDirector);
            game.Pump(1);
            Assert.Null(BotEmoteHooks.CurrentDirector);
            Assert.Contains("bot emotes: 1 matches ended, sent ", BotEmoteHooks.Describe());
        }

        /// <summary>
        /// Build 37 (the owner's build-36 log said "seen on the player's World 0" while the owner saw the ally bots' Thanks): in a
        /// match where no BT_Root ever ticks on the client World, the pump subscribes the player's World the host knows at the
        /// match's first look; one line says so; the client's emote events are counted, raw and filtered with reasons; the
        /// subscription is removed at the end and made again for the next match.
        /// </summary>
        [Fact]
        public void ThePlayersWorldIsSubscribedFromTheHostWhenNoClientBtRootTicks()
        {
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("normal", false);
            BotEmoteHooks.MatchPeriod = () => 1;
            int looks = 0;
            object client = null;   // the client World is not known for the first two looks
            BotEmoteHooks.PlayerWorld = () =>
            {
                looks++;
                return looks <= 2 ? null : client;
            };
            game.Start(3, 4);
            client = null;
            game.Pump(0);
            game.Pump(1);
            Assert.Equal(0, game.SeenHooks);
            client = game.ClientWorld;
            game.Pump(1);
            Assert.Equal(1, game.SeenHooks);
            Assert.Contains("bots: emotes: the player's World is subscribed for the emotes seen there (from the host's client World; match 1, +2.0 s; subscription 1 of this start)", lines);
            for (int i = 0; i < 5; i++) game.Pump(1);
            Assert.Equal(1, game.SeenHooks);   // once: not again while it holds
            Assert.Equal(3, looks);
            // The GS World is never taken for the player's.
            BotEmoteHooks.PlayerWorld = () => game.World;

            game.SeenOnClient(game.Bots[0], BotEmoteHooks.Thanks);
            game.SeenOnClient(game.Bots[5], BotEmoteHooks.VoiceLine);
            game.SeenOnClient(game.HumanBot, BotEmoteHooks.Hello);                            // the player's own
            BotEmoteHooks.BotEmoteEvent(new FakeEmoteEvent { Character = null, Emote = 3 }, BotEmoteHooks.KindEmoteSeen);   // no character
            game.EndMatch();
            Assert.Equal(0, game.SeenHooks);
            string end = lines.Last();
            output.WriteLine(end);
            Assert.Contains("seen on the player's World 2 (Thanks 1, VoiceLine 1); seen hook: subscribed at +2.0 s (the host's client World), " +
                            "client emote events 4 (not counted: the player's own 1, no character 1, no player 0, unknown emote 0), client BT_Root first ticks 0", end);

            // The next match (its own GS World) subscribes again at its first look.
            var next = new FakeGame();
            BotEmoteHooks.UseBindings(next.Bindings());
            BotEmoteHooks.MatchPeriod = () => 3;
            BotEmoteHooks.PlayerWorld = () => next.ClientWorld;
            next.Start(1, 1);
            next.Pump(0);
            Assert.Equal(1, next.SeenHooks);
            Assert.Contains(lines, l => l.Contains("(from the host's client World; match 2, +0.0 s; subscription 2 of this start)"));
        }

        /// <summary>Build 37: without the host's World and without a client BT_Root tick, the match line says "never".</summary>
        [Fact]
        public void TheMatchLineSaysWhenThePlayersWorldWasNeverSubscribed()
        {
            var game = new FakeGame();
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("normal", false);
            BotEmoteHooks.PlayerWorld = () => null;
            game.Start(1, 2);
            for (int i = 0; i < 5; i++) game.Pump(1);
            game.EndMatch();
            Assert.Equal(0, game.SeenHooks);
            Assert.Contains("; seen hook: never (the player's World looked for 5 times, not found 5), client emote events 0", lines.Last());
            Assert.Contains("the player's World subscribed 0 times", BotEmoteHooks.Describe());
        }

        /// <summary>
        /// Build 37: per trigger, every draw won is sent, suppressed, or still queued at the end (won = sent + suppressed + queued);
        /// the player's deaths are counted with the bots' share; the cost of the pump and the handlers is on the line.
        /// </summary>
        [Fact]
        public void PerTriggerCountsAddUpAndThePlayersDeathsAndTheCostAreCounted()
        {
            var game = new FakeGame { Zone = true };
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("lively", false);
            game.Start(3, 4);
            game.Pump(0);
            var rng = new Random(37);
            int playerKills = 0, suicides = 0;
            for (int i = 0; i < 900; i++)
            {
                if (rng.Next(15) == 0 && game.HumanBot.Alive)
                {
                    game.Kill(game.Bots[3 + rng.Next(4)].Player, game.HumanPlayer);
                    playerKills++;
                }
                else if (rng.Next(200) == 0 && game.HumanBot.Alive)
                {
                    game.Kill(game.HumanPlayer, game.HumanPlayer);   // a fall: no other killer
                    suicides++;
                }
                FakeBot a = game.Bots[rng.Next(7)], b = game.Bots[rng.Next(7)];
                if (a.Ally != b.Ally && rng.Next(3) == 0) game.KillBot(a, b);
                if (rng.Next(20) == 0) game.Capture(rng.Next(2), game.Bots.Select(x => x.Player).ToArray());
                game.Pump(0.5);
                game.Pump(0.5);
                foreach (FakeBot x in game.Bots) if (!x.Alive && rng.Next(4) == 0) game.Respawn(x);
                if (!game.HumanBot.Alive && rng.Next(3) == 0) game.Respawn(game.HumanBot);
            }
            BotEmoteHooks.Director d = BotEmoteHooks.CurrentDirector;
            int pending = d.Queue.Count(q => !q.Probe);
            for (int t = 0; t < BotEmoteHooks.TriggerCount; t++)
            {
                Assert.True(d.TriggerWon[t] <= d.TriggerDraws[t]);
                Assert.True(d.TriggerSent[t] + d.TriggerSuppressed[t] <= d.TriggerWon[t]);
            }
            Assert.Equal(d.TriggerWon.Sum(), d.TriggerSent.Sum() + d.TriggerSuppressed.Sum() + pending);
            Assert.Equal(d.Draws, d.TriggerDraws.Sum());
            Assert.Equal(d.MatchSent, d.TriggerSent.Sum());
            Assert.Equal(d.Suppressed.Sum(), d.TriggerSuppressed.Sum());
            Assert.Equal(d.Draws - d.SilentDraws, d.TriggerWon.Sum());
            Assert.True(d.TriggerDraws[(int)Trigger.KilledPlayer] > 0);
            Assert.True(BotEmoteHooks.PumpCalls >= 1800);
            Assert.True(BotEmoteHooks.HandlerCalls > 0);
            game.EndMatch();
            string end = lines.Last();
            output.WriteLine(end);
            Assert.Contains("; player deaths " + (playerKills + suicides) + " (by bots " + playerKills + "), deaths without a killer " + suicides + " (bots and the player);", end);
            Assert.Contains("; queued at the end " + pending + ";", end);
            Assert.Contains(" KilledPlayer " + d.TriggerDraws[(int)Trigger.KilledPlayer] + "/" + d.TriggerWon[(int)Trigger.KilledPlayer] + "/" +
                            d.TriggerSent[(int)Trigger.KilledPlayer] + "/" + d.TriggerSuppressed[(int)Trigger.KilledPlayer], end);
            Assert.Matches(@"; cost: pump \d+ calls ", end);
        }

        [Fact]
        public void ABotWithoutAnEmoteComponentIsSkippedAndCounted()
        {
            var game = new FakeGame { EmoteComponents = false };
            BotEmoteHooks.UseBindings(game.Bindings());
            BotEmoteHooks.ConfigureBotEmotes("off", true);
            game.Start(3, 4);
            game.Pump(0);
            for (int i = 0; i < 100; i++) game.Pump(0.25);
            Assert.Empty(game.Sends);
            game.EndMatch();
            Assert.Contains("emote component on 0 of 7 bots", lines.Last());
            Assert.Contains("probe: Hello queued", lines.Last());
        }

        // ================================================================================== part 2's tick

        [Fact]
        public void PartTwosTickCallsThePumpOnlyOnTheGsWorldWhenDueWithoutAllocating()
        {
            var persona = new PersonaFake();
            BotPersonaHooks.UseBindings(persona.Bindings());
            BotPersonaHooks.ConfigureBotPersona(false, 0.15, false);   // personalities off: the extension still runs
            int calls = 0;
            object lastBb = null;
            long next = 0;
            BotPersonaHooks.Extension = (bb, now) =>
            {
                calls++;
                lastBb = bb;
                next = now + Stopwatch.Frequency;   // again in a second
                return next;
            };
            var seen = new List<bool>();
            BotPersonaHooks.WorldSeen = (root, world, server) => seen.Add(server);
            object gsRoot = persona.Root(true), clientRoot = persona.Root(false);
            BotPersonaHooks.BotPersonaTick(clientRoot);
            BotPersonaHooks.BotPersonaTick(gsRoot);
            Assert.Equal(new[] { false, true }, seen);
            for (int i = 0; i < 100; i++)
            {
                BotPersonaHooks.BotPersonaTick(clientRoot);
                BotPersonaHooks.BotPersonaTick(gsRoot);
            }
            Assert.Equal(1, calls);   // due once; the next call in a second
            Assert.Same(persona.BB, lastBb);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 40000; i++)
            {
                BotPersonaHooks.BotPersonaTick(gsRoot);
                BotPersonaHooks.BotPersonaTick(clientRoot);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            output.WriteLine("allocated over 80,000 ticks: " + allocated + " bytes; pump calls " + calls);
            Assert.Equal(0, allocated);   // build 37: the cost counters included
            Assert.Equal(0, persona.Writes);   // nothing of part 2 with the personalities off
            // Build 37: every call is counted (the GS root's timed, the client root's only counted).
            Assert.True(BotPersonaHooks.TickCalls >= 40100, BotPersonaHooks.TickCalls.ToString());
            Assert.True(BotPersonaHooks.TickClientCalls >= 40100, BotPersonaHooks.TickClientCalls.ToString());
            // A throwing extension never reaches the game (the tick's latch stays open).
            BotPersonaHooks.Extension = (bb, now) => throw new InvalidOperationException("broken");
            Threads.Sleep(1100);
            BotPersonaHooks.BotPersonaTick(gsRoot);
        }

        private static class Threads
        {
            public static void Sleep(int ms) => System.Threading.Thread.Sleep(ms);
        }

        /// <summary>The smallest part-2 fake: two BT_Roots (one per World) and one blackboard.</summary>
        private sealed class PersonaFake
        {
            public readonly object BB = new object();
            public int Writes;
            private readonly object gs = new object(), client = new object();
            private readonly Dictionary<object, object> worlds = new Dictionary<object, object>();

            public object Root(bool server)
            {
                var root = new object();
                worlds[root] = server ? gs : client;
                return root;
            }

            public BotPersonaHooks.Bindings Bindings()
            {
                return new BotPersonaHooks.Bindings
                {
                    World = o => worlds.TryGetValue(o, out object w) ? w : null,
                    IsServer = w => ReferenceEquals(w, gs),
                    RootBlackBoard = r => BB,
                    SetBehavior = (b, v) => Writes++,
                    SetFloat = (b, k, v) => Writes++,
                };
            }
        }

        // ================================================================================== the fake game

        private sealed class FakeSend
        {
            public FakeBot Bot;
            public int Emote;
            public bool InPump;
            public double At;
        }

        /// <summary>
        /// A stand-in for the game's objects behind <see cref="BotEmoteHooks.Bindings"/>: a GS World with players (the player and the
        /// bots), their blackboards, characters, awareness and emote components; the event args; a fake Stopwatch clock. The emote
        /// component's SendEmote broadcasts at once on the GS (the emote event), as the game's does.
        /// </summary>
        private sealed class FakeGame
        {
            public readonly object World = new object(), ClientWorld = new object();
            public readonly List<FakeBot> Bots = new List<FakeBot>();
            public FakePlayer HumanPlayer;
            public FakeBot HumanBot;
            public readonly List<FakeSend> Sends = new List<FakeSend>();
            public bool Zone, EmoteComponents = true;
            public int WorldHooks, ZoneHooks, SeenHooks, NeedHealingOnDead, ElixirEvents;
            public long Ticks;
            private readonly object match = new object();

            public double Seconds => Ticks / (double)Stopwatch.Frequency;

            public FakeGame()
            {
                BotEmoteHooks.Now = () => Ticks;
            }

            public void Advance(double seconds)
            {
                Ticks += (long)(seconds * Stopwatch.Frequency);
            }

            public void Start(int allies, int enemies)
            {
                HumanBot = new FakeBot(this, "Arc", false, 0);
                HumanPlayer = HumanBot.Player;
                for (int i = 0; i < allies + enemies; i++)
                {
                    var b = new FakeBot(this, i < allies ? "Arc" : "Korp", true, 10 + i) { Temperament = i % 5 };
                    Bots.Add(b);
                }
                foreach (FakeBot b in Bots) Respawn(b);
                Respawn(HumanBot);
            }

            public void Respawn(FakeBot b)
            {
                bool fresh = b.Character == null;
                if (fresh) b.Character = new FakeCharacter { Owner = b };
                b.Character.Dead = false;
                if (fresh && b.Player.Ai && EmoteComponents) BotEmoteHooks.BotEmoteEvent(new FakeSpawned { Emote = new FakeEmote { Character = b.Character } }, BotEmoteHooks.KindEmoteSpawned);
            }

            public void Pump(double seconds)
            {
                Advance(seconds);
                BotEmoteHooks.Pump(Bots[0].BB, Ticks);
            }

            public void Kill(FakePlayer killer, FakePlayer victim)
            {
                if (victim.Bot.Character != null) victim.Bot.Character.Dead = true;
                BotEmoteHooks.BotEmoteEvent(new FakeDeath { Character = victim.Bot.Character, Killer = killer }, BotEmoteHooks.KindDeath);
            }

            public void KillBot(FakeBot killer, FakeBot victim) => Kill(killer.Player, victim.Player);

            public void Damage(FakePlayer inflictor, FakePlayer victim)
            {
                BotEmoteHooks.BotEmoteEvent(new FakeDamage { Inflictor = inflictor, Victim = victim }, BotEmoteHooks.KindDamage);
            }

            public void Capture(int team, params FakePlayer[] capturers)
            {
                BotEmoteHooks.BotEmoteEvent(new FakeCapture { Team = team, Players = capturers.Cast<object>().ToList() }, BotEmoteHooks.KindZoneCaptured);
            }

            public void SeenOnClient(FakeBot bot, int emote)
            {
                BotEmoteHooks.BotEmoteEvent(new FakeEmoteEvent { Character = bot.Character, Emote = emote }, BotEmoteHooks.KindEmoteSeen);
            }

            /// <summary>Ten seconds of pumps (the match-start greeting, if any, is sent or dropped), then the sends forgotten.</summary>
            public void Settle()
            {
                for (int i = 0; i < 40; i++) Pump(0.25);
                Sends.Clear();
            }

            public void EndMatch()
            {
                BotEmoteHooks.MatchPeriodChanged(3, 4);
            }

            public BotEmoteHooks.Bindings Bindings()
            {
                return new BotEmoteHooks.Bindings
                {
                    World = o => World,
                    IsServer = w => ReferenceEquals(w, World),
                    Multiplayer = w => this,
                    ActivePlayers = m => new object[] { HumanPlayer }.Concat(Bots.Select(b => (object)b.Player)).ToList(),
                    CurrentMatch = w => match,
                    IsAI = p => ((FakePlayer)p).Ai,
                    IsMyPlayer = p => !((FakePlayer)p).Ai,
                    Squad = p => ((FakePlayer)p).Squad,
                    MercId = p => ((FakePlayer)p).Merc,
                    PlayerBlackBoard = p => ((FakePlayer)p).Ai ? ((FakePlayer)p).Bot.BB : null,
                    BlackBoardCharacter = bb => ((FakeBot.FakeBB)bb).Bot.Character,
                    BlackBoardAwareness = bb => ((FakeBot.FakeBB)bb).Bot,
                    IsDead = c => ((FakeCharacter)c).Dead,
                    CharacterPlayer = c => ((FakeCharacter)c).Owner.Player,
                    PanicHealthDamage = a => ((FakeBot)a).Panic,
                    NeedHealing = a =>
                    {
                        var b = (FakeBot)a;
                        if (!b.Alive)
                        {
                            NeedHealingOnDead++;
                            throw new NullReferenceException("BB.Health");
                        }
                        return false;
                    },
                    LastSeenTarget = a => ((FakeBot)a).SeenTarget,
                    ElixirCharge = p => ((FakePlayer)p).Bot.Charge,
                    DeathCharacter = a => ((FakeDeath)a).Character,
                    DeathKiller = a => ((FakeDeath)a).Killer,
                    DamageInflictor = a => ((FakeDamage)a).Inflictor,
                    DamageVictim = a => ((FakeDamage)a).Victim,
                    SpawnedEmote = a => ((FakeSpawned)a).Emote,
                    UnspawnedEmote = a => ((FakeSpawned)a).Emote,
                    EmoteCharacter = e => ((FakeEmote)e).Character,
                    EmoteEventCharacter = a => ((FakeEmoteEvent)a).Character,
                    EmoteEventEmote = a => ((FakeEmoteEvent)a).Emote,
                    CapturedPlayers = a => ((FakeCapture)a).Players,
                    CapturedTeam = a => ((FakeCapture)a).Team,
                    TokenCapturer = a => null,
                    SendEmote = (e, emote) =>
                    {
                        var c = ((FakeEmote)e).Character;
                        Sends.Add(new FakeSend { Bot = c.Owner, Emote = emote, InPump = BotEmoteHooks.InPump, At = Seconds });
                        // The GS's SendEmoteRequest broadcasts at once (the emote event on the GS World).
                        BotEmoteHooks.BotEmoteEvent(new FakeEmoteEvent { Character = c, Emote = emote }, BotEmoteHooks.KindEmoteBroadcast);
                    },
                    HookWorld = w => WorldHooks++,
                    UnhookWorld = w => WorldHooks--,
                    HookSeen = w => SeenHooks++,
                    UnhookSeen = w => SeenHooks--,
                    HookZone = m => ZoneHooks++,
                    UnhookZone = m => ZoneHooks--,
                    HookToken = m => { },
                    UnhookToken = m => { },
                    ZoneMatchType = Zone ? typeof(object) : typeof(FakeCapture),
                    UpholdMatchType = typeof(FakeDeath),
                };
            }
        }

        private sealed class FakeDeath
        {
            public object Character;
            public object Killer;
        }

        private sealed class FakeDamage
        {
            public object Inflictor, Victim;
        }

        private sealed class FakeSpawned
        {
            public FakeEmote Emote;
        }

        private sealed class FakeEmote
        {
            public FakeCharacter Character;
        }

        private sealed class FakeEmoteEvent
        {
            public FakeCharacter Character;
            public int Emote;
        }

        private sealed class FakeCapture
        {
            public int Team;
            public List<object> Players;
        }

        private sealed class FakePlayer
        {
            public string Squad;
            public bool Ai;
            public int Merc;
            public FakeBot Bot;
        }

        private sealed class FakeCharacter
        {
            public FakeBot Owner;
            public bool Dead;
        }

        /// <summary>A player (bot or not) with its blackboard, character, awareness state and charge.</summary>
        private sealed class FakeBot
        {
            public sealed class FakeBB
            {
                public FakeBot Bot;
            }

            public readonly FakePlayer Player;
            public readonly FakeBB BB;
            public readonly object Root = new object();
            public FakeCharacter Character;
            public bool Panic;
            public float SeenTarget;
            public float Charge = -1;
            public int Temperament;

            public FakeBot(FakeGame game, string squad, bool ai, int merc)
            {
                Player = new FakePlayer { Squad = squad, Ai = ai, Merc = merc, Bot = this };
                BB = new FakeBB { Bot = this };
            }

            public string Squad => Player.Squad;

            public bool Ally => Player.Squad == "Arc";

            public bool Alive => Character != null && !Character.Dead;
        }
    }
}
