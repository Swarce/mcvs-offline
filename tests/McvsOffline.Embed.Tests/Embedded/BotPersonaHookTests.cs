using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using Style = McvsOffline.BotPersonaHooks.Style;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Patch 'botpersona' (build 36 part 2) on the host side: the draw (team-distinct styles, the Bodyguard only in the player's team
    /// and only with its switch, the zero-sum team aim, determinism under a seed), the guards on every persona, the Hunter cap, the
    /// mood, and the entry points on a fake game bound through <see cref="BotPersonaHooks.Bindings"/> (the real accessors are checked
    /// on both builds' Game.dll by RealBotPersonaPatchTests): the base read once, the persona applied with a character, re-applied
    /// idempotently over respawns and table reloads, a row re-apply that writes only some columns (nothing compounds), nothing off the
    /// GS World or with the switch off, the tick's sampling (no allocation per frame), captures, and the two log lines.
    /// </summary>
    [Collection("GameHooks")]
    public class BotPersonaHookTests : IDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly List<string> lines = new List<string>();

        public BotPersonaHookTests(ITestOutputHelper output)
        {
            this.output = output;
            BotPersonaHooks.Reset();
            BotPersonaHooks.Configure(l => { lock (lines) lines.Add(l); });
            BotPersonaHooks.Seed = () => 3636;
        }

        public void Dispose()
        {
            BotPersonaHooks.Configure(null);
            BotPersonaHooks.Reset();
        }

        // ================================================================================== the draw and the guards

        private static string[] Squads(int a, int b)
        {
            return Enumerable.Repeat("Arc", a).Concat(Enumerable.Repeat("Korp", b)).ToArray();
        }

        private static void AssertGuards(BotPersonaHooks.Persona p, bool bodyguardAllowed)
        {
            for (int k = 0; k < BotPersonaHooks.FImprecision; k++)
            {
                float f = p.Factor[k];
                if (float.IsNaN(f)) continue;
                if (k == BotPersonaHooks.FMoveCoef) Assert.InRange(f, 0.9f, 1.0f);
                else Assert.InRange(f, 0.4f, 2.0f);
            }
            Assert.InRange(p.Factor[BotPersonaHooks.FImprecision], 0.9f - 1e-6f, 1.1f + 1e-6f);
            Assert.InRange(p.Factor[BotPersonaHooks.FAdditive], 0.9f - 1e-6f, 1.1f + 1e-6f);
            Assert.InRange(p.Factor[BotPersonaHooks.FRotation], 0.9f - 1e-6f, 1.1f + 1e-6f);
            Assert.Equal(p.Factor[BotPersonaHooks.FImprecision], p.Factor[BotPersonaHooks.FAdditive]);
            Assert.NotEqual(BotPersonaHooks.StrafeCannot, p.Value[BotPersonaHooks.IStrafeCombat]);
            int b = p.Value[BotPersonaHooks.IBehavior];
            Assert.True(b == BotPersonaHooks.Keep || b == BotPersonaHooks.BehaviorHunter || b == BotPersonaHooks.BehaviorCaptureZone ||
                        b == BotPersonaHooks.BehaviorCaptureZoneThenHunt || (bodyguardAllowed && b == BotPersonaHooks.BehaviorFollowHuman), "behaviour " + b);
            Assert.NotEqual(BotPersonaHooks.BehaviorUndefined, b);
            if (!bodyguardAllowed)
            {
                Assert.NotEqual(Style.Bodyguard, p.Style);
                Assert.NotEqual(BotPersonaHooks.TargetProtect, p.Value[BotPersonaHooks.ITarget]);
                Assert.NotEqual(BotPersonaHooks.BehaviorFollowHuman, b);
            }
            // Never touched: there is no knob for health, damage, mod tier, AiModPower, elixir, ability use or respawn delay.
            Assert.Equal(BotPersonaHooks.FloatKnobs, BotPersonaHooks.FloatNames.Length);
            Assert.Equal(BotPersonaHooks.IntKnobs, BotPersonaHooks.IntNames.Length);
        }

        [Fact]
        public void EveryDrawnPersonaStaysInsideTheGuards()
        {
            var rng = new Random(1);
            for (int round = 0; round < 3000; round++)
            {
                int a = rng.Next(0, 8), b = rng.Next(0, 8);
                bool bodyguard = rng.Next(2) == 0;
                double jitter = rng.NextDouble() * BotPersonaHooks.MaxJitter;
                string human = rng.Next(3) == 0 ? null : "Arc";
                BotPersonaHooks.Persona[] ps = BotPersonaHooks.Draw(Squads(a, b), human, bodyguard, jitter, new Random(round));
                Assert.Equal(a + b, ps.Length);
                for (int i = 0; i < ps.Length; i++) AssertGuards(ps[i], bodyguard && human != null && i < a);
            }
            // Every template, with and without its quirk, before jitter.
            foreach (Style s in Enum.GetValues(typeof(Style)))
            {
                foreach (bool quirk in new[] { false, true })
                {
                    BotPersonaHooks.Persona p = BotPersonaHooks.Template(s, quirk);
                    BotPersonaHooks.Guard(p, true);
                    AssertGuards(p, true);
                }
            }
        }

        [Fact]
        public void TheTeamAimMeanIsExactlyOneForEachAimKey()
        {
            for (int seed = 0; seed < 2000; seed++)
            {
                var rng = new Random(seed);
                int a = rng.Next(1, 8), b = rng.Next(1, 8);
                BotPersonaHooks.Persona[] ps = BotPersonaHooks.Draw(Squads(a, b), "Arc", false, 0.15, new Random(seed));
                foreach (var team in new[] { ps.Take(a).ToArray(), ps.Skip(a).ToArray() })
                {
                    Assert.Equal(1.0, team.Average(p => (double)p.Factor[BotPersonaHooks.FImprecision]), 5);
                    Assert.Equal(1.0, team.Average(p => (double)p.Factor[BotPersonaHooks.FAdditive]), 5);
                    Assert.Equal(1.0, team.Average(p => (double)p.Factor[BotPersonaHooks.FRotation]), 5);
                    Assert.Equal(0.0, team.Sum(p => p.AimDeviation), 9);
                    if (team.Length == 1) Assert.Equal(0.0, team[0].AimDeviation);
                }
            }
            // A Hot-head aims a little better than its team's mean (inside the zero sum), on average.
            double hot = 0;
            int hots = 0;
            for (int seed = 0; seed < 4000; seed++)
            {
                foreach (BotPersonaHooks.Persona p in BotPersonaHooks.Draw(Squads(4, 4), "Arc", false, 0.15, new Random(seed)))
                {
                    if (p.Style != Style.HotHead) continue;
                    hot += p.AimDeviation;
                    hots++;
                }
            }
            output.WriteLine("Hot-head mean aim deviation " + (hot / hots).ToString("0.000", CultureInfo.InvariantCulture) + " over " + hots);
            Assert.True(hot / hots > 0.02);
        }

        [Fact]
        public void PlayStylesAreDistinctInsideEachTeamAndTheDrawIsDeterministicUnderASeed()
        {
            var counts = new Dictionary<Style, int>();
            for (int seed = 0; seed < 3000; seed++)
            {
                BotPersonaHooks.Persona[] ps = BotPersonaHooks.Draw(Squads(3, 4), "Arc", true, 0.15, new Random(seed));
                Assert.Equal(3, ps.Take(3).Select(p => p.Style).Distinct().Count());
                Assert.Equal(4, ps.Skip(3).Select(p => p.Style).Distinct().Count());
                foreach (var p in ps) counts[p.Style] = counts.TryGetValue(p.Style, out int c) ? c + 1 : 1;
                BotPersonaHooks.Persona[] again = BotPersonaHooks.Draw(Squads(3, 4), "Arc", true, 0.15, new Random(seed));
                for (int i = 0; i < ps.Length; i++)
                {
                    Assert.Equal(ps[i].Name, again[i].Name);
                    Assert.Equal(ps[i].Factor, again[i].Factor);
                    Assert.Equal(ps[i].Value, again[i].Value);
                }
            }
            output.WriteLine(string.Join(", ", counts.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value)));
            foreach (Style s in Enum.GetValues(typeof(Style))) Assert.True(counts.ContainsKey(s), s + " never drawn");
            // A team larger than the seven styles repeats only after all seven were used.
            BotPersonaHooks.Persona[] big = BotPersonaHooks.Draw(Enumerable.Repeat("Korp", 9).ToArray(), null, false, 0.15, new Random(5));
            Assert.Equal(7, big.Take(7).Select(p => p.Style).Distinct().Count());
            // Different seeds give different matches.
            Assert.NotEqual(string.Join(",", BotPersonaHooks.Draw(Squads(4, 4), "Arc", false, 0.15, new Random(1)).Select(p => p.Name)),
                            string.Join(",", BotPersonaHooks.Draw(Squads(4, 4), "Arc", false, 0.15, new Random(2)).Select(p => p.Name)));
        }

        [Fact]
        public void NoEnemyBotIsEverABodyguardAndAllyBodyguardsNeedTheSwitch()
        {
            int allyGuards = 0;
            for (int seed = 0; seed < 4000; seed++)
            {
                BotPersonaHooks.Persona[] on = BotPersonaHooks.Draw(Squads(3, 4), "Arc", true, 0.15, new Random(seed));
                Assert.DoesNotContain(on.Skip(3), p => p.Style == Style.Bodyguard || p.Value[BotPersonaHooks.IBehavior] == BotPersonaHooks.BehaviorFollowHuman ||
                                                      p.Value[BotPersonaHooks.ITarget] == BotPersonaHooks.TargetProtect);
                Assert.True(on.Take(3).Count(p => p.Style == Style.Bodyguard) <= 1);
                allyGuards += on.Take(3).Count(p => p.Style == Style.Bodyguard);
                BotPersonaHooks.Persona[] off = BotPersonaHooks.Draw(Squads(3, 4), "Arc", false, 0.15, new Random(seed));
                Assert.DoesNotContain(off, p => p.Style == Style.Bodyguard || p.Value[BotPersonaHooks.ITarget] == BotPersonaHooks.TargetProtect);
                BotPersonaHooks.Persona[] noHuman = BotPersonaHooks.Draw(Squads(4, 4), null, true, 0.15, new Random(seed));
                Assert.DoesNotContain(noHuman, p => p.Style == Style.Bodyguard);
            }
            output.WriteLine("ally bodyguards with the switch on: " + allyGuards + " in 4000 matches");
            Assert.InRange(allyGuards, 200, 2000);
            // The guard also turns a Bodyguard that is not allowed into Steady.
            BotPersonaHooks.Persona g = BotPersonaHooks.Template(Style.Bodyguard, false);
            BotPersonaHooks.Guard(g, false);
            Assert.Equal(Style.Steady, g.Style);
            Assert.Equal(BotPersonaHooks.Keep, g.Value[BotPersonaHooks.IBehavior]);
        }

        [Fact]
        public void HuntersAreCappedPerTeamAndASniperCounts()
        {
            BotPersonaHooks.Persona rusher = BotPersonaHooks.Template(Style.Rusher, false), steady = BotPersonaHooks.Template(Style.Steady, false);
            var calm = default(BotPersonaHooks.Mood);
            Assert.Equal(1, BotPersonaHooks.HunterCap(4));
            Assert.Equal(1, BotPersonaHooks.HunterCap(7));
            Assert.Equal(BotPersonaHooks.BehaviorHunter, BotPersonaHooks.EffectiveBehavior(rusher, 4, calm, 0, 1, false, out bool hunts));
            Assert.True(hunts);
            Assert.Equal(BotPersonaHooks.BehaviorCaptureZoneThenHunt, BotPersonaHooks.EffectiveBehavior(rusher, 4, calm, 1, 1, false, out hunts));
            Assert.False(hunts);
            // A sniper keeps its behaviour (the game forces Hunter on it) and counts as the team's hunter.
            Assert.Equal(BotPersonaHooks.BehaviorCaptureZoneThenHunt, BotPersonaHooks.EffectiveBehavior(steady, 4, calm, 1, 1, true, out hunts));
            Assert.True(hunts);
            // Push: a Hunter plays the objective this life.
            Assert.Equal(BotPersonaHooks.BehaviorCaptureZoneThenHunt, BotPersonaHooks.EffectiveBehavior(rusher, 4, new BotPersonaHooks.Mood { Push = true }, 0, 1, false, out hunts));

            // On a fake match: every bot spawns, dies and respawns 20 times in a random order; a team never has more than one hunter
            // (sniper or not), and most bots play CaptureZoneThenHunt or CaptureZone.
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            BotPersonaHooks.Seed = () => 7;
            List<FakeBot> bots = game.AddBots(Squads(4, 4));
            game.Human("Arc");
            foreach (FakeBot b in bots) Row(b, 3);
            var rng = new Random(9);
            int zoneLives = 0, lives = 0;
            for (int round = 0; round < 20; round++)
            {
                foreach (FakeBot b in bots.OrderBy(_ => rng.Next()))
                {
                    b.Sniper = rng.Next(6) == 0;
                    game.Spawn(b);
                    lives++;
                    if (b.Behavior == BotPersonaHooks.BehaviorCaptureZoneThenHunt || b.Behavior == BotPersonaHooks.BehaviorCaptureZone) zoneLives++;
                    foreach (string team in new[] { "Arc", "Korp" })
                    {
                        // At most one bot of a team is set to Hunter by us (a sniper is forced to it by the game, and it blocks the others).
                        int nonSniperHunters = bots.Count(x => x.Squad == team && x.Alive && !x.Sniper && x.Behavior == BotPersonaHooks.BehaviorHunter);
                        Assert.True(nonSniperHunters <= 1, team + ": " + nonSniperHunters + " hunters");
                    }
                    game.Kill(b);
                }
            }
            output.WriteLine("zone behaviours in " + zoneLives + " of " + lives + " lives");
            Assert.True(zoneLives * 2 > lives);
        }

        [Fact]
        public void TheMoodFollowsTheLastLivesAndTheScore()
        {
            Assert.False(BotPersonaHooks.MoodFor(0, 0, 10, 10).Cautious);
            Assert.False(BotPersonaHooks.MoodFor(1, 0, 10, 10).Cautious);
            Assert.True(BotPersonaHooks.MoodFor(2, 0, 10, 10).Cautious);
            Assert.True(BotPersonaHooks.MoodFor(0, 3, 10, 10).Confident);
            Assert.False(BotPersonaHooks.MoodFor(0, 2, 10, 10).Confident);
            Assert.True(BotPersonaHooks.MoodFor(0, 0, 30, 100).Push);
            Assert.False(BotPersonaHooks.MoodFor(0, 0, 70, 100).Push);
            Assert.False(BotPersonaHooks.MoodFor(0, 0, 0, 4).Push);
            Assert.False(BotPersonaHooks.MoodFor(0, 0, float.NaN, float.NaN).Push);

            var baseF = Enumerable.Repeat(1f, BotPersonaHooks.FloatKnobs).ToArray();
            var outF = new float[BotPersonaHooks.FloatKnobs];
            var outI = new int[BotPersonaHooks.IntKnobs];
            BotPersonaHooks.Persona steady = BotPersonaHooks.Template(Style.Steady, false);
            BotPersonaHooks.Compose(baseF, steady, new BotPersonaHooks.Mood { Cautious = true }, 4, outF, outI);
            Assert.Equal(1.2f, outF[BotPersonaHooks.FDanger], 4);
            Assert.Equal(0.8f, outF[BotPersonaHooks.FCourage], 4);
            BotPersonaHooks.Compose(baseF, steady, new BotPersonaHooks.Mood { Confident = true }, 4, outF, outI);
            Assert.Equal(1.2f, outF[BotPersonaHooks.FCourage], 4);
            Assert.True(float.IsNaN(outF[BotPersonaHooks.FDanger]));
            BotPersonaHooks.Compose(baseF, steady, default(BotPersonaHooks.Mood), 4, outF, outI);
            Assert.True(float.IsNaN(outF[BotPersonaHooks.FCourage]));
            // No style sets the strafe speed; a factor (none today) would apply to the reader's default 1 and stay within [0.9, 1.0].
            baseF[BotPersonaHooks.FMoveCoef] = float.NaN;
            BotPersonaHooks.Compose(baseF, BotPersonaHooks.Template(Style.Marksman, false), default(BotPersonaHooks.Mood), 4, outF, outI);
            Assert.True(float.IsNaN(outF[BotPersonaHooks.FMoveCoef]));
            BotPersonaHooks.Persona slow = BotPersonaHooks.Template(Style.Steady, false);
            slow.Factor[BotPersonaHooks.FMoveCoef] = 0.8f;
            BotPersonaHooks.Compose(baseF, slow, default(BotPersonaHooks.Mood), 4, outF, outI);
            Assert.Equal(0.9f, outF[BotPersonaHooks.FMoveCoef], 4);
            // A panic time the persona moves stays within 1-6 s, but a data value outside that range is never moved further or pulled in.
            baseF[BotPersonaHooks.FPanic] = 3f;
            BotPersonaHooks.Compose(baseF, BotPersonaHooks.Template(Style.Survivor, false), default(BotPersonaHooks.Mood), 4, outF, outI);
            Assert.Equal(4.5f, outF[BotPersonaHooks.FPanic], 4);
            baseF[BotPersonaHooks.FPanic] = 1.2f;
            BotPersonaHooks.Compose(baseF, BotPersonaHooks.Template(Style.Rusher, false), default(BotPersonaHooks.Mood), 4, outF, outI);
            Assert.Equal(1f, outF[BotPersonaHooks.FPanic]);
            baseF[BotPersonaHooks.FPanic] = 10f;
            BotPersonaHooks.Compose(baseF, BotPersonaHooks.Template(Style.Survivor, false), default(BotPersonaHooks.Mood), 4, outF, outI);
            Assert.Equal(10f, outF[BotPersonaHooks.FPanic]);
            BotPersonaHooks.Compose(baseF, BotPersonaHooks.Template(Style.Rusher, false), default(BotPersonaHooks.Mood), 4, outF, outI);
            Assert.Equal(6.7f, outF[BotPersonaHooks.FPanic], 4);
        }

        [Fact]
        public void NoPersonaChangesTheStrafeSpeedAndTheJitterNeverTouchesIt()
        {
            foreach (Style style in Enum.GetValues(typeof(Style)))
                foreach (bool quirk in new[] { false, true })
                    Assert.True(float.IsNaN(BotPersonaHooks.Template(style, quirk).Factor[BotPersonaHooks.FMoveCoef]), style + " sets the strafe speed");
            Assert.False(BotPersonaHooks.Jittered(BotPersonaHooks.FMoveCoef));
            Assert.False(BotPersonaHooks.Jittered(BotPersonaHooks.FImprecision));
            Assert.True(BotPersonaHooks.Jittered(BotPersonaHooks.FCourage));
            for (int round = 0; round < 500; round++)
            {
                foreach (BotPersonaHooks.Persona p in BotPersonaHooks.Draw(Squads(4, 4), "Arc", true, BotPersonaHooks.MaxJitter, new Random(round)))
                    Assert.True(float.IsNaN(p.Factor[BotPersonaHooks.FMoveCoef]));
                Assert.True(float.IsNaN(BotPersonaHooks.DrawLate(new List<Style>(), true, BotPersonaHooks.MaxJitter, new Random(round)).Factor[BotPersonaHooks.FMoveCoef]));
            }
        }

        // ================================================================================== the entry points on a fake game

        private static void Row(FakeBot b, int difficulty, Action<FakeBot> row = null)
        {
            BotPersonaHooks.BotPersonaBefore(b.BB, BotPersonaHooks.SiteRow);
            (row ?? (x => x.WriteRow(difficulty)))(b);
            BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteRow, difficulty);
        }

        private static void Excel(FakeBot b, Action<FakeBot> table)
        {
            BotPersonaHooks.BotPersonaBefore(b.BB, BotPersonaHooks.SiteExcel);
            table?.Invoke(b);
            BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteExcel, 0);
        }

        [Fact]
        public void ThePersonaIsAppliedOnceACharacterExistsAndReAppliedIdempotentlyOverRespawnsAndTableReloads()
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            List<FakeBot> bots = game.AddBots(Squads(3, 4));
            game.Human("Arc");
            // InitBotPlayer: the BB's first table load (no character, no team yet), then the row.
            foreach (FakeBot b in bots)
            {
                b.Squad = null;
                Excel(b, null);
                Row(b, 2);
            }
            Assert.All(bots, b => Assert.Null(BotPersonaHooks.StateOf(b.BB).Persona));
            Assert.Empty(lines);
            // BalanceTeams: the teams exist; the Terminator rule re-applies row 9 to the all-bot team.
            for (int i = 0; i < bots.Count; i++) bots[i].Squad = i < 3 ? "Arc" : "Korp";
            foreach (FakeBot b in bots.Skip(3)) Row(b, 9);
            Assert.All(bots, b => Assert.Null(BotPersonaHooks.StateOf(b.BB).Persona));   // no character yet: nothing drawn
            // The first spawn draws the whole match. Build 38: with every call counted as slow, the slow-call line names the draw.
            McvsOffline.SlowHookCalls.ResetForTests();
            McvsOffline.SlowHookCalls.ThresholdTicks = 0;
            long slowTicks = BotPersonaHooks.SlowCallTicks;
            BotPersonaHooks.SlowCallTicks = 0;
            BotPersonaHooks.SlowCall = McvsOffline.SlowHookCalls.Note;
            try
            {
                McvsOffline.SlowHookCalls.BeginForTests(System.Diagnostics.Stopwatch.GetTimestamp());
                game.Spawn(bots[0]);
                game.Spawn(bots[1]);
                string slow = McvsOffline.SlowHookCalls.Line(1);
                // Build 39: an Apply inside a site's call is listed under it ("of which persona Apply ...").
                Assert.Contains("persona Apply (it drew the match's personas) ", slow);
                Assert.Contains("persona Apply ", slow.Substring(slow.IndexOf("drew the match", System.StringComparison.Ordinal)));   // the second spawn: no draw
            }
            finally
            {
                BotPersonaHooks.SlowCallTicks = slowTicks;
                BotPersonaHooks.SlowCall = null;
                McvsOffline.SlowHookCalls.ResetForTests();
            }
            Assert.All(bots, b => Assert.NotNull(BotPersonaHooks.StateOf(b.BB).Persona));
            string personas = Assert.Single(lines);
            output.WriteLine(personas);
            Assert.StartsWith("bots: personas match 1: Arc (player's team) [", personas);
            Assert.Contains("difficulty row Arc 2 (terminator no), Korp 9 (terminator yes)", personas);
            Assert.Contains("aim team mean (errors/rotation) Arc 1.00/1.00, Korp 1.00/1.00", personas);
            Assert.Contains("embedded.bots.bodyguard false", personas);
            foreach (FakeBot b in bots.Skip(2)) game.Spawn(b);

            // Snapshot the live knobs; respawns (reused characters) and table reloads change nothing.
            foreach (FakeBot b in bots) b.Floats["Health"] = 100f;   // a column the fake table load writes
            var snapshot = bots.Select(b => b.Snapshot()).ToList();
            for (int round = 0; round < 10; round++)
            {
                foreach (FakeBot b in bots)
                {
                    game.Respawn(b);
                    Excel(b, x => x.Floats["Health"] = 100f);
                    BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteSpawn, 0);
                }
            }
            for (int i = 0; i < bots.Count; i++) Assert.Equal(snapshot[i], bots[i].Snapshot());

            // The live values are base × the persona's factors (no compounding over the 30 re-applies).
            foreach (FakeBot b in bots)
            {
                BotPersonaHooks.BotState s = BotPersonaHooks.StateOf(b.BB);
                BotPersonaHooks.Persona p = s.Persona;
                float aim = p.Factor[BotPersonaHooks.FImprecision];
                Assert.Equal(b.RowImprecision * aim, b.Floats[BotPersonaHooks.KeyImprecision], 4);
                if (!float.IsNaN(p.Factor[BotPersonaHooks.FDanger])) Assert.Equal(1f * p.Factor[BotPersonaHooks.FDanger], b.Danger, 4);
                else Assert.Equal(1f, b.Danger);
            }
        }

        [Fact]
        public void ARowReApplyThatWritesOnlySomeColumnsDoesNotCompound()
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            List<FakeBot> bots = game.AddBots(Squads(4, 0));
            foreach (FakeBot b in bots) Row(b, 2);
            foreach (FakeBot b in bots) game.Spawn(b);
            FakeBot rusher = bots.FirstOrDefault(b => BotPersonaHooks.StateOf(b.BB).Persona.Style == Style.Rusher)
                             ?? bots.First(b => BotPersonaHooks.StateOf(b.BB).Persona.Value[BotPersonaHooks.ITarget] != BotPersonaHooks.Keep);
            BotPersonaHooks.Persona p = BotPersonaHooks.StateOf(rusher.BB).Persona;
            float aim = p.Factor[BotPersonaHooks.FImprecision];
            float danger = p.Factor[BotPersonaHooks.FDanger];
            Assert.True(BotPersonaHooks.StateOf(rusher.BB).RowSeen);
            Assert.Equal(1, rusher.Target);   // a row applied: the target strategy stays the row's (here the class default MostDangerous)
            // A row without the optional TargetStrategy and StrafeDelay columns, three times, with new aim values: the target and the
            // strafe delay stay the game's, the aim is the new row × the same factor, the persona's own knobs do not compound.
            float delayBefore = rusher.StrafeDelay;
            for (int i = 0; i < 3; i++) Row(rusher, 5, x => x.WriteRow(5, optionalColumns: false, imprecision: 0.5f));
            Assert.Equal(1, rusher.Target);
            Assert.Equal(delayBefore, rusher.StrafeDelay, 5);
            Assert.Equal(0.5f * aim, rusher.Floats[BotPersonaHooks.KeyImprecision], 5);
            if (!float.IsNaN(danger)) Assert.Equal(danger, rusher.Danger, 5);
            Assert.Equal(1, BotPersonaHooks.StateOf(rusher.BB).BaseI[BotPersonaHooks.ITarget]);
            // A row with the columns: their values are the live ones (the persona does not move them).
            Row(rusher, 6, x => x.WriteRow(6, optionalColumns: true, imprecision: 0.4f, strafeDelay: 2f, target: 0));
            Assert.Equal(0, BotPersonaHooks.StateOf(rusher.BB).BaseI[BotPersonaHooks.ITarget]);
            Assert.Equal(0, rusher.Target);
            Assert.Equal(2f, rusher.StrafeDelay, 5);
            Assert.Equal(0.4f * aim, rusher.Floats[BotPersonaHooks.KeyImprecision], 5);
            Assert.Equal(6, BotPersonaHooks.StateOf(rusher.BB).Difficulty);
            // ApplyBotDifficulty's early return (a negative difficulty) is not counted as a row.
            int applies = BotPersonaHooks.StateOf(rusher.BB).RowApplies;
            Row(rusher, -1, x => { });
            Assert.Equal(6, BotPersonaHooks.StateOf(rusher.BB).Difficulty);
            Assert.Equal(applies, BotPersonaHooks.StateOf(rusher.BB).RowApplies);
        }

        /// <summary>The knobs the difficulty row owns keep the row's values for every style, on a low row (no cover) and a high one.</summary>
        [Theory]
        [InlineData(1, 0, 0, 0.1f)]
        [InlineData(9, 1, 1, 1.5f)]
        public void TheRowsKnobsStayTheRowsForEveryStyle(int difficulty, int cover, int target, float strafeDelay)
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            List<FakeBot> bots = game.AddBots(Squads(7, 7));
            foreach (FakeBot b in bots) Row(b, difficulty, x => x.WriteRow(difficulty, optionalColumns: true, strafeDelay: strafeDelay, target: target, cover: cover));
            foreach (FakeBot b in bots) game.Spawn(b);
            var styles = new HashSet<Style>();
            foreach (FakeBot b in bots)
            {
                styles.Add(BotPersonaHooks.StateOf(b.BB).Persona.Style);
                Assert.Equal(cover, b.StrafeReload);
                Assert.Equal(cover, b.StrafeHealing);
                Assert.Equal(target, b.Target);
                Assert.Equal(strafeDelay, b.StrafeDelay, 5);
                game.Respawn(b);
                Assert.Equal(cover, b.StrafeReload);
                Assert.Equal(target, b.Target);
            }
            Assert.Contains(Style.Survivor, styles);   // 7 bots per team: every style but the Bodyguard is drawn in each team
            Assert.Contains(Style.HotHead, styles);
            Assert.Contains(Style.Marksman, styles);
            // Without a row (the knobs are the class defaults), the persona's cover and target apply.
            var noRow = new FakeGame();
            BotPersonaHooks.Reset();
            BotPersonaHooks.Seed = () => 3636;
            BotPersonaHooks.UseBindings(noRow.Bindings());
            List<FakeBot> free = noRow.AddBots(Squads(7, 0));
            foreach (FakeBot b in free) noRow.Spawn(b);
            FakeBot hothead = free.Single(b => BotPersonaHooks.StateOf(b.BB).Persona.Style == Style.HotHead);
            Assert.False(BotPersonaHooks.StateOf(hothead.BB).RowSeen);
            Assert.Equal(BotPersonaHooks.CoverNo, hothead.StrafeReload);
        }

        [Fact]
        public void AGameWriteBetweenTwoSitesIsKeptAndBecomesTheBase()
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            List<FakeBot> bots = game.AddBots(Squads(7, 0));
            foreach (FakeBot b in bots) Row(b, 2);
            foreach (FakeBot b in bots) game.Spawn(b);
            FakeBot bot = bots.First(b => !float.IsNaN(BotPersonaHooks.StateOf(b.BB).Persona.Factor[BotPersonaHooks.FDanger]));
            float factor = BotPersonaHooks.StateOf(bot.BB).Persona.Factor[BotPersonaHooks.FDanger];
            Assert.Equal(factor, bot.Danger, 5);
            // The game writes the knob outside our sites (its fast access, a cheat command); the next row keeps it as the base.
            bot.Danger = 7f;
            Row(bot, 2);
            Assert.Equal(7f, BotPersonaHooks.StateOf(bot.BB).BaseF[BotPersonaHooks.FDanger], 5);
            Assert.Equal(7f * factor, bot.Danger, 4);
            // A knob still holding the persona's value gets its base back before the game's writer, as before.
            Row(bot, 3, x => x.WriteRow(3, imprecision: 0.5f));
            Assert.Equal(0.5f * BotPersonaHooks.StateOf(bot.BB).Persona.Factor[BotPersonaHooks.FImprecision], bot.Floats[BotPersonaHooks.KeyImprecision], 5);
            Assert.Equal(7f * factor, bot.Danger, 4);
            Assert.True(BotPersonaHooks.SameValue(0.30000001f, 0.3f));
            Assert.False(BotPersonaHooks.SameValue(0.31f, 0.3f));
            Assert.True(BotPersonaHooks.SameValue(float.NaN, float.NaN));
        }

        [Fact]
        public void NothingHappensOffTheGsWorldOrWithTheSwitchOff()
        {
            var game = new FakeGame { Server = false };
            BotPersonaHooks.UseBindings(game.Bindings());
            List<FakeBot> bots = game.AddBots(Squads(2, 2));
            foreach (FakeBot b in bots)
            {
                Row(b, 2);
                game.Spawn(b);
                BotPersonaHooks.BotPersonaTick(b.Root);
            }
            Assert.All(bots, b => Assert.Null(BotPersonaHooks.StateOf(b.BB)));
            Assert.Equal(0, game.Writes);
            Assert.Empty(lines);

            BotPersonaHooks.Reset();
            BotPersonaHooks.ConfigureBotPersona(false, 0.15, false);
            game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            bots = game.AddBots(Squads(2, 2));
            foreach (FakeBot b in bots)
            {
                Row(b, 2);
                game.Spawn(b);
                BotPersonaHooks.BotPersonaTick(b.Root);
            }
            Assert.Equal(0, game.Writes);
            Assert.All(bots, b => Assert.Null(BotPersonaHooks.StateOf(b.BB)));
            Assert.Contains("personalities false", BotPersonaHooks.Describe());
        }

        [Fact]
        public void TheTickNoticesANewCharacterSamplesOncePerSecondAndAllocatesNothingPerFrame()
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            List<FakeBot> bots = game.AddBots(Squads(2, 2));
            foreach (FakeBot b in bots) Row(b, 2);
            FakeBot bot = bots[0];
            // A new character the blackboard was not told about (no OnRespawn, no table load): the tick applies the persona.
            game.Spawn(bot, notify: false);
            BotPersonaHooks.BotPersonaTick(bot.Root);   // the first call caches the root
            BotPersonaHooks.BotPersonaTick(bot.Root);
            Assert.NotNull(BotPersonaHooks.StateOf(bot.BB).Persona);
            Assert.True(game.Writes > 0);
            // A client World's BT_Root: one cached lookup per frame, nothing else.
            var client = new FakeGame { Server = false };
            FakeBot remote = client.AddBots(new[] { "Arc" })[0];
            BotPersonaHooks.BotPersonaTick(remote.Root);
            int reads = game.Reads;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20000; i++)
            {
                BotPersonaHooks.BotPersonaTick(bot.Root);
                BotPersonaHooks.BotPersonaTick(remote.Root);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            output.WriteLine("40000 ticks: " + allocated + " bytes, " + (game.Reads - reads) + " game reads");
            Assert.Equal(0, allocated);
            Assert.True(game.Reads - reads < 50, "the tick reads the game at most once per second per bot");
            Assert.Equal(0, client.Writes);
            Assert.Null(BotPersonaHooks.StateOf(remote.BB));
        }

        [Fact]
        public void MoodIsAppliedAtTheSpawnAfterTwoLivesWithoutAKill()
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            List<FakeBot> bots = game.AddBots(Squads(2, 2));
            foreach (FakeBot b in bots) Row(b, 2);
            foreach (FakeBot b in bots) game.Spawn(b);
            FakeBot bot = bots[1];
            BotPersonaHooks.Persona p = BotPersonaHooks.StateOf(bot.BB).Persona;
            float danger = float.IsNaN(p.Factor[BotPersonaHooks.FDanger]) ? 1f : p.Factor[BotPersonaHooks.FDanger];
            Assert.Equal(danger, bot.Danger, 4);
            // Two deaths without a kill, then the respawn: cautious.
            game.Kill(bot);
            game.Respawn(bot);
            Assert.False(BotPersonaHooks.StateOf(bot.BB).Mood.Cautious);
            game.Kill(bot);
            game.Respawn(bot);
            Assert.True(BotPersonaHooks.StateOf(bot.BB).Mood.Cautious);
            Assert.Equal(Math.Min(2f, danger * 1.2f), bot.Danger, 4);
            // Three kills in the next life: confident, and the cautious danger is gone.
            bot.KillsCount += 3;
            game.Kill(bot);
            game.Respawn(bot);
            Assert.False(BotPersonaHooks.StateOf(bot.BB).Mood.Cautious);
            Assert.True(BotPersonaHooks.StateOf(bot.BB).Mood.Confident);
            Assert.Equal(danger, bot.Danger, 4);
            // Its team far behind: push (a Hunter plays the objective).
            game.ScoreA = 10;
            game.ScoreB = 60;
            game.Kill(bot);
            game.Respawn(bot);
            Assert.True(BotPersonaHooks.StateOf(bot.BB).Mood.Push);
            Assert.NotEqual(BotPersonaHooks.BehaviorHunter, bot.Behavior);
        }

        [Fact]
        public void CapturesKillsAndDeathsAreCountedPerStyleInTheResultsLine()
        {
            var game = new FakeGame { ZoneMatch = true };
            BotPersonaHooks.UseBindings(game.Bindings());
            BotPersonaHooks.MatchPeriod = () => 1;
            List<FakeBot> bots = game.AddBots(Squads(4, 4));
            game.Human("Arc");
            foreach (FakeBot b in bots) Row(b, 2);
            foreach (FakeBot b in bots) game.Spawn(b);
            Assert.Equal(1, game.Hooked);
            // A capture by team A (Arc) with two Arc bots and one Korp bot inside: two captures.
            BotPersonaHooks.BotPersonaCaptured(new FakeCapture { Team = 0, Players = new List<object> { bots[0].Player, bots[1].Player, bots[5].Player, game.HumanPlayer } });
            bots[0].KillsCount = 4;
            game.Kill(bots[0]);
            game.Respawn(bots[0]);
            BotPersonaHooks.MatchPeriodChanged(1, 2);
            Assert.Equal(0, game.Hooked);   // unsubscribed at the match end
            string results = lines.Last();
            output.WriteLine(results);
            Assert.StartsWith("bots: persona results match 1:", results);
            Assert.Equal(2, bots.Sum(b => BotPersonaHooks.StateOf(b.BB).Captures));
            Style style0 = BotPersonaHooks.StateOf(bots[0].BB).Persona.Style;
            List<FakeBot> same = bots.Where(b => BotPersonaHooks.StateOf(b.BB).Persona.Style == style0).ToList();
            Assert.Contains(style0 + " (" + same.Count + (same.Count == 1 ? " bot)" : " bots)") + " kills " + same.Sum(b => b.KillsCount) + ", deaths " +
                            same.Sum(b => b.DeathsCount) + ", captures " + same.Sum(b => BotPersonaHooks.StateOf(b.BB).Captures), results);
            Assert.Contains("mood lives: cautious 0", results);
            // Build 37: the hook calls are named so, next to the lives, and the cost of the work. Build 38: the lives are the first
            // lives plus the deaths (8 bots, 1 death: 9).
            Assert.Contains("; persona applied after rows 8, tables 8, OnRespawn hook calls 1; bot lives 9; cost: tick 0 calls 0.00 ms", results);
            Assert.Matches(@", Sample \d+ calls [0-9.]+ ms \(max [0-9.]+ ms, [0-9.]+ ms per second of the match\), Apply \d+ calls [0-9.]+ ms \(max [0-9.]+ ms, [0-9.]+ ms per second of the match\), " +
                           @"row/table/respawn sites \(both entry points, every World\) 32 calls [0-9.]+ ms", results);
            Assert.DoesNotContain("Player", results);
            Assert.Contains("bot personas: 1 match drawn (8 bots)", BotPersonaHooks.Describe());
            // The ended match's World is not reopened (its teardown): no second draw, no second line.
            int count = lines.Count;
            game.Respawn(bots[2]);
            Excel(bots[3], null);
            Assert.Equal(count, lines.Count);
            Assert.Contains("bot personas: 1 match drawn (8 bots)", BotPersonaHooks.Describe());
        }

        /// <summary>
        /// Build 38: with personalities off the tick still runs for the emote pump (the emote test, or emotes on), and build 37 printed
        /// its cost only on the persona results line, which such a match never writes. A match that drew no personas gets a tick cost
        /// line of its own; a match with a draw keeps it on the results line (no second line).
        /// </summary>
        [Fact]
        public void TheTickCostIsLoggedEvenWithPersonalitiesOff()
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            BotPersonaHooks.ConfigureBotPersona(false, 0.15, false);
            int pumped = 0;
            BotPersonaHooks.Extension = (bb, now) => { pumped++; return now; };
            List<FakeBot> bots = game.AddBots(Squads(2, 2));
            foreach (FakeBot b in bots) game.Spawn(b);
            BotPersonaHooks.MatchPeriodChanged(0, 1);   // match 1 begins
            for (int i = 0; i < 50; i++)
                foreach (FakeBot b in bots) BotPersonaHooks.BotPersonaTick(b.Root);
            BotPersonaHooks.MatchPeriodChanged(1, 2);
            string line = Assert.Single(lines);
            output.WriteLine(line);
            Assert.True(pumped > 0);
            Assert.Matches(@"^bots: tick cost match 1: tick 196 calls [0-9.]+ ms \(max [0-9.]+ ms, [0-9.]+ ms per second of the match\) on the GS World \(includes the emote pump\), " +
                           @"client World calls 0, not timed; no persona results line this match \(embedded\.bots\.personalities false\) \(patch 'botpersona'\)$", line);
            // With personalities on and a draw, the results line carries the tick: no second line.
            lines.Clear();
            BotPersonaHooks.ConfigureBotPersona(true, 0.15, false);
            BotPersonaHooks.MatchPeriod = () => 3;
            var next = new FakeGame();
            BotPersonaHooks.UseBindings(next.Bindings());
            List<FakeBot> others = next.AddBots(Squads(2, 2));
            BotPersonaHooks.MatchPeriodChanged(2, 3);
            foreach (FakeBot b in others) next.Spawn(b);
            foreach (FakeBot b in others) BotPersonaHooks.BotPersonaTick(b.Root);
            BotPersonaHooks.MatchPeriodChanged(3, 4);
            Assert.Contains(lines, l => l.StartsWith("bots: persona results match 2:", StringComparison.Ordinal));
            Assert.DoesNotContain(lines, l => l.StartsWith("bots: tick cost", StringComparison.Ordinal));
            // A match where the tick never ran: no line.
            lines.Clear();
            BotPersonaHooks.MatchPeriodChanged(4, 5);
            BotPersonaHooks.MatchPeriodChanged(5, 6);
            Assert.Empty(lines);
        }

        /// <summary>
        /// Build 38 (the owner's build-37 log: "OnRespawn hook calls 81; bot lives 81" for 7 bots and 31 deaths): the game raises
        /// Respawned before <c>RespawnCount++</c>, OnRespawn may run twice for one spawn, and a merc change spawns a new character; a
        /// life is still counted once, on a change of the game's death count. 7 bots and 31 deaths are 38 lives, whatever the tick sees.
        /// </summary>
        [Fact]
        public void BotLivesAreTheFirstLivesPlusTheDeathsWhateverTheRespawnHooksDo()
        {
            var game = new FakeGame();
            BotPersonaHooks.UseBindings(game.Bindings());
            BotPersonaHooks.MatchPeriod = () => 1;
            List<FakeBot> bots = game.AddBots(Squads(3, 4));
            game.Human("Arc");
            foreach (FakeBot b in bots) Row(b, 2);
            foreach (FakeBot b in bots) game.Spawn(b);
            foreach (FakeBot b in bots) BotPersonaHooks.BotPersonaTick(b.Root);   // the first call caches the root
            int deaths = 0;
            for (int round = 0; deaths < 31; round++)
            {
                FakeBot b = bots[round % bots.Count];
                game.Kill(b);
                deaths++;
                // While dead: a table load and the tick look at it (no life yet: the bot is dead).
                Excel(b, null);
                BotPersonaHooks.BotPersonaTick(b.Root);
                if (round % 5 == 4)
                {
                    // A merc change: a new character (LoadCharacterComponents → LoadExcel), then OnRespawn on it.
                    game.Spawn(b);
                    BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteSpawn, 0);
                }
                else
                {
                    // A reused character: OnRespawn twice for the one spawn, both before the game's RespawnCount++.
                    b.Character.Dead = false;
                    BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteSpawn, 0);
                    BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteSpawn, 0);
                    b.Character.Respawns++;
                }
                // The tick's look after the increment (a new respawn count on the same character).
                BotPersonaHooks.BotPersonaTick(b.Root);
            }
            BotPersonaHooks.MatchPeriodChanged(1, 2);
            string results = lines.Last();
            output.WriteLine(results);
            Assert.Equal(31, bots.Sum(b => b.DeathsCount));
            Assert.Contains("; bot lives 38;", results);
            Assert.Contains(", bot lives 38;", BotPersonaHooks.Describe());
        }

        // ================================================================================== the fake game

        /// <summary>
        /// A stand-in for the game's objects behind <see cref="BotPersonaHooks.Bindings"/>: players with a blackboard, an awareness, a
        /// character, match stats; the World and the match. Counts the knob writes and the reads.
        /// </summary>
        private sealed class FakeGame
        {
            public bool Server = true, ZoneMatch;
            public int Writes, Reads, Hooked;
            public float ScoreA, ScoreB;
            public readonly FakeWorld World;

            public FakeGame()
            {
                World = new FakeWorld { Game = this };
            }
            public readonly List<object> Players = new List<object>();
            public FakePlayer HumanPlayer;

            public List<FakeBot> AddBots(string[] squads)
            {
                var list = new List<FakeBot>();
                foreach (string s in squads)
                {
                    var b = new FakeBot(this) { Squad = s };
                    Players.Add(b.Player);
                    list.Add(b);
                }
                return list;
            }

            public void Human(string squad)
            {
                HumanPlayer = new FakePlayer { Squad = squad, Ai = false };
                Players.Insert(0, HumanPlayer);
            }

            /// <summary>A new character (the game's LoadCharacterComponents → LoadExcel; <paramref name="notify"/> false: no hook).</summary>
            public void Spawn(FakeBot b, bool notify = true)
            {
                b.Character = new FakeCharacter { Owner = b };
                if (notify)
                {
                    BotPersonaHooks.BotPersonaBefore(b.BB, BotPersonaHooks.SiteExcel);
                    BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteExcel, 0);
                }
            }

            public void Kill(FakeBot b)
            {
                if (b.Character != null) b.Character.Dead = true;
                b.DeathsCount++;
            }

            /// <summary>A reused character's respawn: OnRespawn (site 3), then the count goes up.</summary>
            public void Respawn(FakeBot b)
            {
                if (b.Character == null) b.Character = new FakeCharacter { Owner = b };
                b.Character.Dead = false;
                BotPersonaHooks.BotPersonaAfter(b.BB, BotPersonaHooks.SiteSpawn, 0);
                b.Character.Respawns++;
            }

            private T R<T>(T v)
            {
                Reads++;
                return v;
            }

            public BotPersonaHooks.Bindings Bindings()
            {
                var b = new BotPersonaHooks.Bindings
                {
                    World = o => R(o is FakeBot.FakeBB bb ? bb.Bot.Game.World : o is FakeBot.FakeRoot r ? r.Bot.Game.World : null),
                    IsServer = w => R(((FakeWorld)w).Game.Server),
                    Multiplayer = w => R((object)this),
                    ActivePlayers = m => R((object)Players),
                    CurrentMatch = w => R((object)this),
                    Squad = p => R((object)((FakePlayer)p).Squad),
                    IsAI = p => R(((FakePlayer)p).Ai),
                    PlayerBlackBoard = p => R((object)((FakePlayer)p).Bot?.BB),
                    MatchStats = p => R((object)((FakePlayer)p).Bot),
                    Kills = s => R(((FakeBot)s).KillsCount),
                    Deaths = s => R(((FakeBot)s).DeathsCount),
                    RootBlackBoard = r => R((object)((FakeBot.FakeRoot)r).Bot.BB),
                    BlackBoardPlayer = bb => R((object)((FakeBot.FakeBB)bb).Bot.Player),
                    BlackBoardCharacter = bb => R((object)((FakeBot.FakeBB)bb).Bot.Character),
                    BlackBoardAwareness = bb => R((object)((FakeBot.FakeBB)bb).Bot),
                    GetBehavior = bb => R(((FakeBot.FakeBB)bb).Bot.Behavior),
                    SetBehavior = (bb, v) => { Writes++; ((FakeBot.FakeBB)bb).Bot.Behavior = v; },
                    GetFloat = (bb, k) => R(((FakeBot.FakeBB)bb).Bot.Floats.TryGetValue(k, out float v) ? v : float.NaN),
                    SetFloat = (bb, k, v) => { Writes++; ((FakeBot.FakeBB)bb).Bot.Floats[k] = v; },
                    GetDanger = bb => R(((FakeBot.FakeBB)bb).Bot.Danger),
                    SetDanger = (bb, v) => { Writes++; ((FakeBot.FakeBB)bb).Bot.Danger = v; },
                    GetThreat = bb => R(((FakeBot.FakeBB)bb).Bot.Threat),
                    SetThreat = (bb, v) => { Writes++; ((FakeBot.FakeBB)bb).Bot.Threat = v; },
                    GetProximity = bb => R(((FakeBot.FakeBB)bb).Bot.Proximity),
                    SetProximity = (bb, v) => { Writes++; ((FakeBot.FakeBB)bb).Bot.Proximity = v; },
                    GetCanSprint = bb => R(((FakeBot.FakeBB)bb).Bot.CanSprint),
                    SetCanSprint = (bb, v) => { Writes++; ((FakeBot.FakeBB)bb).Bot.CanSprint = v; },
                    GetSprintDistance = bb => R(((FakeBot.FakeBB)bb).Bot.SprintDistance),
                    SetSprintDistance = (bb, v) => { Writes++; ((FakeBot.FakeBB)bb).Bot.SprintDistance = v; },
                    GetTarget = a => R(((FakeBot)a).Target),
                    SetTarget = (a, v) => { Writes++; ((FakeBot)a).Target = v; },
                    GetCourage = a => R(((FakeBot)a).Courage),
                    SetCourage = (a, v) => { Writes++; ((FakeBot)a).Courage = v; },
                    GetPanic = a => R(((FakeBot)a).Panic),
                    SetPanic = (a, v) => { Writes++; ((FakeBot)a).Panic = v; },
                    GetStrafeCombat = a => R(((FakeBot)a).StrafeCombat),
                    SetStrafeCombat = (a, v) => { Writes++; ((FakeBot)a).StrafeCombat = v; },
                    GetStrafeReload = a => R(((FakeBot)a).StrafeReload),
                    SetStrafeReload = (a, v) => { Writes++; ((FakeBot)a).StrafeReload = v; },
                    GetStrafeHealing = a => R(((FakeBot)a).StrafeHealing),
                    SetStrafeHealing = (a, v) => { Writes++; ((FakeBot)a).StrafeHealing = v; },
                    GetStrafeDelay = a => R(((FakeBot)a).StrafeDelay),
                    SetStrafeDelay = (a, v) => { Writes++; ((FakeBot)a).StrafeDelay = v; },
                    GetProtectTime = a => R(((FakeBot)a).ProtectTime),
                    SetProtectTime = (a, v) => { Writes++; ((FakeBot)a).ProtectTime = v; },
                    IsDead = c => R(((FakeCharacter)c).Dead),
                    RespawnCount = c => R(((FakeCharacter)c).Respawns),
                    CurrentWeapon = c => R((object)c),
                    WeaponCategory = w => R(((FakeCharacter)w).Owner.Sniper ? BotPersonaHooks.WeaponSniper : 0),
                    TeamScoreA = m => R(ScoreA),
                    TeamScoreB = m => R(ScoreB),
                    HookCaptures = m => Hooked++,
                    UnhookCaptures = m => Hooked--,
                    CapturedPlayers = a => ((FakeCapture)a).Players,
                    CapturedTeam = a => ((FakeCapture)a).Team,
                    TeamMatchType = typeof(FakeGame),
                    ZoneMatchType = ZoneMatch ? typeof(FakeGame) : typeof(FakeCapture),
                };
                return b;
            }
        }

        private sealed class FakeWorld
        {
            public FakeGame Game;
        }

        private sealed class FakeCapture
        {
            public int Team;
            public List<object> Players;
        }

        private class FakePlayer
        {
            public string Squad;
            public bool Ai = true;
            public FakeBot Bot;
        }

        private sealed class FakeCharacter
        {
            public FakeBot Owner;
            public bool Dead;
            public int Respawns;
        }

        /// <summary>A bot: its player, blackboard and BT_Root objects, and the knobs (the class defaults of the real game).</summary>
        private sealed class FakeBot
        {
            public sealed class FakeBB
            {
                public FakeBot Bot;
            }

            public sealed class FakeRoot
            {
                public FakeBot Bot;
            }

            public readonly FakeGame Game;
            public readonly FakePlayer Player;
            public readonly FakeBB BB;
            public readonly FakeRoot Root;
            public FakeCharacter Character;
            public string Squad { get { return Player.Squad; } set { Player.Squad = value; } }
            public bool Sniper;
            public int KillsCount, DeathsCount;
            // BlackBoardComponent / AwarenessComponent class defaults (1.17.32)
            public int Behavior = BotPersonaHooks.BehaviorCaptureZoneThenHunt, Target = BotPersonaHooks.TargetMostDangerous,
                       StrafeCombat = BotPersonaHooks.StrafeClosest, StrafeReload = 1, StrafeHealing = 1;
            public float Danger = 1, Threat = 1, Proximity = 1, SprintDistance = 30, Courage = 1, Panic = 3, StrafeDelay = 0, ProtectTime = 5;
            public bool CanSprint = true;
            public readonly Dictionary<string, float> Floats = new Dictionary<string, float>(StringComparer.Ordinal);
            public float RowImprecision;

            public FakeBot(FakeGame game)
            {
                Game = game;
                Player = new FakePlayer { Bot = this };
                BB = new FakeBB { Bot = this };
                Root = new FakeRoot { Bot = this };
            }

            public bool Alive { get { return Character != null && !Character.Dead; } }

            /// <summary>What ApplyBotDifficulty writes (the three aim keys, the cover settings; the optional columns when present).</summary>
            public void WriteRow(int difficulty, bool optionalColumns = false, float imprecision = -1, float strafeDelay = 0.5f, int target = 1, int cover = 1)
            {
                RowImprecision = imprecision > 0 ? imprecision : 0.2f + 0.01f * difficulty;
                Floats[BotPersonaHooks.KeyImprecision] = RowImprecision;
                Floats[BotPersonaHooks.KeyAdditive] = 0.1f;
                Floats[BotPersonaHooks.KeyRotation] = 200f;
                StrafeReload = cover;
                StrafeHealing = cover;
                if (optionalColumns)
                {
                    Target = target;
                    StrafeDelay = strafeDelay;
                }
            }

            public string Snapshot()
            {
                return string.Join(",", new object[]
                {
                    Behavior, Target, StrafeCombat, StrafeReload, StrafeHealing, Danger, Threat, Proximity, SprintDistance, Courage, Panic, StrafeDelay,
                    ProtectTime, CanSprint,
                }.Select(o => Convert.ToString(o, CultureInfo.InvariantCulture)).Concat(Floats.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value.ToString("R", CultureInfo.InvariantCulture))));
            }
        }
    }
}
