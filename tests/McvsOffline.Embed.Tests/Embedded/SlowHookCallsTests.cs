using System.Collections.Generic;
using System.Diagnostics;
using McvsOffline;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 38 (the build-37 report, item 8): a timed bot hook call of 8 ms or more is noted with its kind and its time in the match;
    /// one line per match lists the first ones, the count and the longest.
    /// </summary>
    [Collection("GameHooks")]
    public class SlowHookCallsTests : System.IDisposable
    {
        public SlowHookCallsTests()
        {
            SlowHookCalls.ResetForTests();
        }

        public void Dispose()
        {
            SlowHookCalls.ResetForTests();
        }

        private static long Ms(double ms)
        {
            return (long)(Stopwatch.Frequency * ms / 1000.0);
        }

        [Fact]
        public void OnlyCallsOfEightMsOrMoreInAMatchAreNotedAndTheMatchEndWritesOneLine()
        {
            var lines = new List<string>();
            SlowHookCalls.Configure(lines.Add);
            long t0 = Stopwatch.GetTimestamp();
            SlowHookCalls.Note(BotPersonaHooks.SlowApply, t0, Ms(30));   // before the first match: not counted
            SlowHookCalls.MatchPeriodChanged(0, 1);
            Assert.Equal(0, SlowHookCalls.Count);
            SlowHookCalls.BeginForTests(t0);
            SlowHookCalls.Note(BotPersonaHooks.SlowTick, t0 + Ms(1000), Ms(7.9));   // under the threshold
            Assert.Equal(0, SlowHookCalls.Count);
            Assert.Equal("bots: slow hook calls match 1: no single timed bot hook call of 8 ms or more (the persona tick, Sample, Apply and sites, " +
                         "the emote pump and handlers, the operators hooks)", SlowHookCalls.Line(1));
            SlowHookCalls.Note(BotPersonaHooks.SlowApplyDraw, t0 + Ms(12300), Ms(21.19));
            SlowHookCalls.Note(BotPersonaHooks.SlowSite, t0 + Ms(12300), Ms(21.22));
            // Build 39: one moment, the Apply listed under the site's call that holds it.
            Assert.Equal("bots: slow hook calls match 1: 1 slow moment (2 timed calls of 8 ms or more; time from the creation of the match's GS World; " +
                         "a call inside another is listed under it with \"of which\"): +12.3 s persona row/table/respawn site 21.2 ms (of which persona " +
                         "Apply (it drew the match's personas) 21.2 ms)", SlowHookCalls.Line(1));
            for (int i = 0; i < 8; i++) SlowHookCalls.Note(BotEmoteHooks.SlowPump, t0 + Ms(60000 + i * 1000), Ms(9 + i));
            SlowHookCalls.Note(BotMercHooks.SlowOrder, t0 + Ms(200000), Ms(30.89));
            string full = SlowHookCalls.Line(1);
            Assert.StartsWith("bots: slow hook calls match 1: at least 7 slow moments (11 timed calls of 8 ms or more; ", full);
            Assert.EndsWith("+65.0 s emote pump (its lock wait not counted) 14.0 ms; 3 more not listed; the longest: +200.0 s operators order " +
                            "(includes the once-per-start data line when it ran) 30.9 ms", full);

            // The match ends (an even period): one line; the next match starts empty.
            SlowHookCalls.MatchPeriodChanged(1, 2);
            Assert.Single(lines);
            Assert.StartsWith("bots: slow hook calls match 1: at least 7 slow moments (11 timed calls", lines[0]);
            SlowHookCalls.Note(BotEmoteHooks.SlowHandler, Stopwatch.GetTimestamp(), Ms(50));   // after the match: not counted
            SlowHookCalls.MatchPeriodChanged(2, 3);
            Assert.Equal(0, SlowHookCalls.Count);
            SlowHookCalls.MatchPeriodChanged(3, 4);
            Assert.Equal(2, lines.Count);
            Assert.StartsWith("bots: slow hook calls match 2: no single timed bot hook call", lines[1]);
            SlowHookCalls.MatchPeriodChanged(4, 4);   // no match on: no line
            Assert.Equal(2, lines.Count);
        }

        /// <summary>Build 38 review: a match closed by the next match's GS World (period 5 straight to 7) still gets its line.</summary>
        [Fact]
        public void AMatchClosedByTheNextMatchStillGetsItsLine()
        {
            var lines = new List<string>();
            SlowHookCalls.Configure(lines.Add);
            SlowHookCalls.MatchPeriodChanged(4, 5);
            SlowHookCalls.Note(BotPersonaHooks.SlowTick, Stopwatch.GetTimestamp(), Ms(12));
            SlowHookCalls.MatchPeriodChanged(5, 7);
            Assert.Single(lines);
            Assert.StartsWith("bots: slow hook calls match 3: 1 slow moment (1 timed call of 8 ms or more; ", lines[0]);
            Assert.Equal(0, SlowHookCalls.Count);
            SlowHookCalls.MatchPeriodChanged(7, 8);
            Assert.Equal(2, lines.Count);
            Assert.StartsWith("bots: slow hook calls match 4: no single timed bot hook call", lines[1]);
        }
    }
}
