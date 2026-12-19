using System;
using System.Collections.Generic;
using System.Linq;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Embedded.Diagnostics;
using Xunit;
using static McvsOffline.Embed.Tests.Support.MatchClockFakes;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 34 (issue #21): <see cref="MatchClock"/> counts one match per GS World, from its creation until the player leaves it
    /// (build 33 counted every GS lobbyconfigs request: two per automatch, so "match 1" was a 2 s hand-off), and ends the match
    /// when it ends, so the last match of a start gets its closing lines. Run on look-alikes of the game's events
    /// (<see cref="MatchClockFakes"/>; the real members are checked in RealGameReflectionTests).
    /// </summary>
    [Collection("GameHooks")]
    public class MatchClockTests : IDisposable
    {
        public void Dispose()
        {
            MatchClockFakes.Detach();
        }

        [Fact]
        public void TheBootIsNoMatchAndAnAutomatchIsOneFromItsGsWorldUntilThePlayerLeavesIt()
        {
            var lines = new List<string>();
            var changes = new List<string>();
            GameApplication app = MatchClockFakes.Attached(lines);
            MatchClock.PeriodChanged = (a, b) => changes.Add(a + "->" + b);
            Assert.Equal(0, MatchClock.Period);                       // the client and the TS World
            Assert.Equal("matches: none yet", MatchClock.Describe());

            // The automatch's two GS lobbyconfigs requests make no World; the controller's connect game makes one GS World.
            World gs = app.Add(true, "gs");
            Assert.Equal(1, MatchClock.Period);
            Assert.True(MatchClock.IsMatch(MatchClock.Period));
            Assert.Equal("match 1", MatchClock.Name(1));
            Assert.StartsWith("matches: 1, now match 1 (its GS World created ", MatchClock.Describe());
            Assert.Equal("match 1 began: a GS World was created (World #3 of this start, its headless World 2, server type gs); the per-match lines and counters start again",
                         lines.Single());
            Assert.Equal(1, gs.Server.Subscribers);

            // Build 38: once the GS World has loaded its level, the status part and the closing line name it.
            gs.CurrentLevelPath = "Levels/Rooftop/Rooftop.level";
            Assert.Matches(@"^matches: 1, now match 1 \(its GS World created \d+\.\d s ago, level Levels/Rooftop/Rooftop\.level\)$", MatchClock.Describe());

            // The results screen's "continue" (or the pause menu's leave): the last connection closes.
            gs.Server.Close();
            Assert.Equal(2, MatchClock.Period);
            Assert.False(MatchClock.IsMatch(2));
            Assert.Equal("after match 1", MatchClock.Name(2));
            Assert.Equal("match 1 (from the creation of its GS World until the player left it)", MatchClock.Span(1));
            Assert.Equal("after match 1 (until the next match's GS World)", MatchClock.Span(2));
            Assert.Matches(@"^match 1 ended \(level Levels/Rooftop/Rooftop\.level\): the player left its GS World \(the results screen or the pause menu\), \d+\.\d s after its GS World was created; " +
                           @"its closing lines follow, and the counters count 'after match 1' until the next match$", lines[1]);
            Assert.Equal("matches: 1, now after match 1 (until the next match's GS World)", MatchClock.Describe());

            // The game removes the empty GS World 10 s later: no second end, and its handler is gone.
            app.Remove(gs);
            Assert.Equal(2, MatchClock.Period);
            Assert.Equal(0, gs.Server.Subscribers);
            Assert.Equal(2, lines.Count);

            // The next match; a GS World removed while its match is on ends it too.
            World second = app.Add(true, "gs");
            Assert.Equal(3, MatchClock.Period);
            app.Remove(second);
            Assert.Equal(4, MatchClock.Period);
            Assert.Equal("match 2 (from the creation of its GS World until it was removed)", MatchClock.Span(3));
            Assert.StartsWith("match 2 ended (level not known): its GS World was removed, ", lines.Last());
            Assert.Equal(new[] { "0->1", "1->2", "2->3", "3->4" }, changes);
        }

        [Fact]
        public void ANewGsWorldWithoutAnEndClosesTheMatchBeforeAndAnOldWorldNeverEndsTheNewOne()
        {
            var lines = new List<string>();
            GameApplication app = MatchClockFakes.Attached(lines);
            World first = app.Add(true, "gs");
            first.CurrentLevelPath = "Levels/DogDays/DogDays.level";
            World second = app.Add(true, "gs");                      // no end seen for match 1
            Assert.Equal(3, MatchClock.Period);
            Assert.Equal("match 1 (from the creation of its GS World until the next match's GS World was created (no end seen))", MatchClock.Span(1));
            Assert.Contains("match 1 ended (level Levels/DogDays/DogDays.level): the next match's GS World was created (no end seen before)", lines);

            // Match 1's World goes away late (its connection, then the World): match 2 goes on.
            first.Server.Close();
            app.Remove(first);
            Assert.Equal(3, MatchClock.Period);

            // A connection that closes while another is still open is no end either.
            second.Server.Connections = 2;
            second.Server.Close();
            Assert.Equal(3, MatchClock.Period);
            second.Server.Close();
            Assert.Equal(4, MatchClock.Period);
            Assert.Equal("match 2 (from the creation of its GS World until the player left it)", MatchClock.Span(3));
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.9: the TS World was made again several times after a match and no line said so):
        /// one line per TS World created and closed, with its number, how long it lived, the counts and the callers; bounded, the
        /// rest counted on the status line, which names the TS Worlds once there was more than one.
        /// </summary>
        [Fact]
        public void EachTsWorldCreatedAndClosedGetsALineWithItsCallersAndACount()
        {
            var lines = new List<string>();
            MatchClock.Reset();
            MatchClock.Info = l => { lock (lines) lines.Add(l); };
            int calls = 0;
            MatchClock.Callers = () => { calls++; return "GameServerComponent.TakeProfileLock <- ServerManager.Connect"; };
            var app = new GameApplication();
            Assert.True(MatchClock.Attach(app));
            app.Boot();
            Assert.Equal("TS World 1 of this start created (World #2, its headless World 1, server type ts; 0 closed before it), for " +
                         "GameServerComponent.TakeProfileLock <- ServerManager.Connect", lines.Single());
            Assert.Equal("matches: none yet", MatchClock.Describe());   // one TS World: nothing to add

            World ts = app.Worlds[1];
            app.Remove(ts);
            Assert.Matches(@"^TS World 1 closed after \d+\.\d s \(1 created and 1 closed this start\), for GameServerComponent\.TakeProfileLock <- ServerManager\.Connect$", lines[1]);
            World again = app.Add(true, "ts");
            Assert.Equal(0, MatchClock.Period);                       // a TS World is never a match
            Assert.StartsWith("TS World 2 of this start created (World #3, its headless World 2, server type ts; 1 closed before it), for ", lines[2]);
            Assert.Equal("matches: none yet, TS Worlds 2 created, 1 closed", MatchClock.Describe());

            // Bounded: past the limit no line (and no caller read), a count on the status line.
            for (int i = 0; i < MatchClock.TsWorldLineLimit; i++) app.Remove(app.Add(true, "ts"));
            Assert.Equal(MatchClock.TsWorldLineLimit, lines.Count);
            Assert.Equal(MatchClock.TsWorldLineLimit, calls);
            Assert.Equal("matches: none yet, TS Worlds " + (2 + MatchClock.TsWorldLineLimit) + " created, " + (1 + MatchClock.TsWorldLineLimit) + " closed; " +
                         (3 + 2 * MatchClock.TsWorldLineLimit - MatchClock.TsWorldLineLimit) + " more TS World lines not written (at most " +
                         MatchClock.TsWorldLineLimit + " per start)", MatchClock.Describe());
            Assert.NotNull(again);
            // Build 40 review: more than 8 TS Worlds alive at once: the oldest is no longer followed, and the status line says so.
            for (int i = 0; i < 8; i++) app.Add(true, "ts");   // with `again`: 9 alive
            Assert.Contains(" closed (1 not followed to their close: more than 8 alive at once); ", MatchClock.Describe());

            // Without a caller reader: "for ?".
            MatchClock.Reset();
            MatchClock.Callers = null;
            lines.Clear();
            var other = new GameApplication();
            Assert.True(MatchClock.Attach(other));
            other.Boot();
            Assert.EndsWith("; 0 closed before it), for ?", lines.Single());
        }

        [Fact]
        public void WithoutAReadableServerTypeTheFirstHeadlessWorldIsTheTs()
        {
            MatchClock.Reset();
            var app = new GameApplication();
            Assert.True(MatchClock.Attach(app));
            app.Add(false, null, 0);
            app.Add(true, null);                                       // the TS: the first headless World
            Assert.Equal(0, MatchClock.Period);
            World gs = app.Add(true, "");
            Assert.Equal(1, MatchClock.Period);
            gs.Server.Close();
            Assert.Equal(2, MatchClock.Period);
            app.Add(true, "ts");                                       // a World that says it is a TS never begins a match
            Assert.Equal(2, MatchClock.Period);
        }

        [Fact]
        public void AnApplicationOfAnotherShapeIsNotCountedAndSaysSo()
        {
            var lines = new List<string>();
            MatchClock.Reset();
            MatchClock.Info = l => lines.Add(l);
            Assert.False(MatchClock.Attach(new object()));
            Assert.Equal("matches: not counted (GameApplication.WorldAdded/WorldRemoved not found or of another shape)", MatchClock.Describe());
            Assert.Equal("matches: not counted (GameApplication.WorldAdded/WorldRemoved not found or of another shape); the per-match lines and counters " +
                         "stay in one period", lines.Single());
            Assert.Equal(0, MatchClock.Period);

            // Without any GameApplication (the tests' process): the World creations give up after a few tries, once.
            MatchClock.Reset();
            for (int i = 0; i < MatchClock.AttachTries + 3; i++) MatchClock.Attach();
            Assert.StartsWith("matches: not counted (", MatchClock.Describe());
        }

        [Fact]
        public void EventsOfAnotherShapeGetNoHandler()
        {
            Assert.Null(MatchClock.Handler(typeof(OtherShapes).GetEvent("NoSender"), "WorldAddedHandler"));
            Assert.Null(MatchClock.Handler(typeof(OtherShapes).GetEvent("ValueArgs"), "WorldAddedHandler"));
            Assert.Null(MatchClock.Handler(typeof(OtherShapes).GetEvent("Returns"), "WorldAddedHandler"));
            Assert.NotNull(MatchClock.Handler(typeof(GameApplication).GetEvent("WorldAdded"), "WorldAddedHandler"));
            Assert.NotNull(MatchClock.Handler(typeof(ServerComponent).GetEvent("ConnectionClosed"), "ConnectionClosedHandler"));
        }

        [Fact]
        public void APeriodChangedCallbackThatThrowsChangesNothing()
        {
            GameApplication app = MatchClockFakes.Attached();
            MatchClock.PeriodChanged = (a, b) => throw new InvalidOperationException("listener");
            World gs = app.Add(true, "gs");
            gs.Server.Close();
            Assert.Equal(2, MatchClock.Period);
        }

        public sealed class OtherShapes
        {
            public event Action<int> NoSender;
            public event EventHandler<int> ValueArgs;
            public event Func<object, EventArgs, bool> Returns;

            public void Touch()
            {
                NoSender?.Invoke(0);
                ValueArgs?.Invoke(this, 0);
                Returns?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
