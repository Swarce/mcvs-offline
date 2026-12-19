using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using McvsOffline;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Embedded.Diagnostics;
using McvsOffline.Server.Core;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>GameHooks' side of the 'physics' patch: which Worlds get multithreaded Havok, and the step gate.</summary>
    [Collection("GameHooks")]
    public class PhysicsHooksTests : IDisposable
    {
        private readonly Logger logger = new Logger();
        private readonly MemoryLogSink sink = new MemoryLogSink(LogLevel.Debug, 1000);

        public PhysicsHooksTests()
        {
            logger.AddSink(sink);
            GameHooks.Configure(false, logger.For("game"), null);
            GameHooks.GameThreadId = null;   // a host test leaves its own
            GameHooks.MatchPeriod = null;
            GameHooks.ResetPhysicsSteps();
        }

        public void Dispose()
        {
            GameHooks.ConfigurePhysics(false, true, true, GameHooks.DefaultStepGateTimeoutMs);
            GameHooks.GameThreadId = null;
            GameHooks.MatchPeriod = null;
            GameHooks.ResetPhysicsSteps();
            GameHooks.Configure(false, null, null);
            MatchClockFakes.Detach();
        }

        private List<string> Lines()
        {
            logger.Flush(5000);
            return sink.Snapshot().Select(e => e.Message).ToList();
        }

        [Fact]
        public void OnlyTheClientKeepsMultithreadedHavokByDefault()
        {
            GameHooks.ConfigurePhysics(false, true, true, GameHooks.DefaultStepGateTimeoutMs);
            Assert.False(GameHooks.PhysicsMultithreading(headless: true, requested: true));
            Assert.True(GameHooks.PhysicsMultithreading(headless: false, requested: true));
            Assert.False(GameHooks.PhysicsMultithreading(headless: false, requested: false));   // the game's own "no" always wins
            Assert.False(GameHooks.PhysicsMultithreading(headless: true, requested: false));

            GameHooks.ConfigurePhysics(true, false, true, GameHooks.DefaultStepGateTimeoutMs);   // A/B: everything reverted / inverted
            Assert.True(GameHooks.PhysicsMultithreading(headless: true, requested: true));
            Assert.False(GameHooks.PhysicsMultithreading(headless: false, requested: true));
            Assert.Contains("Havok worlds built", GameHooks.DescribePhysics());
        }

        [Fact]
        public void TheGateLetsOneWorldStepAtATime()
        {
            GameHooks.ConfigurePhysics(false, true, true, 5000);
            int inside = 0, maxInside = 0, rounds = 0, notTaken = 0;
            var threads = new Thread[3];
            for (int t = 0; t < threads.Length; t++)
            {
                threads[t] = new Thread(() =>
                {
                    for (int i = 0; i < 50; i++)
                    {
                        if (!GameHooks.EnterPhysicsStep())
                        {
                            Interlocked.Increment(ref notTaken);
                            continue;
                        }
                        int now = Interlocked.Increment(ref inside);
                        if (now > maxInside) maxInside = now;
                        Thread.SpinWait(2000);
                        Interlocked.Decrement(ref inside);
                        Interlocked.Increment(ref rounds);
                        GameHooks.ExitPhysicsStep();
                    }
                });
                threads[t].Start();
            }
            foreach (Thread t in threads) Assert.True(t.Join(20000));
            Assert.Equal(0, notTaken);
            Assert.Equal(150, rounds);
            Assert.Equal(1, maxInside);
        }

        [Fact]
        public void AStuckStepNeverHoldsTheOtherWorldForLongerThanTheTimeout()
        {
            GameHooks.ConfigurePhysics(false, true, true, 300);
            var holding = new ManualResetEventSlim(false);
            var release = new ManualResetEventSlim(false);
            bool holderTook = false;
            var holder = new Thread(() =>
            {
                holderTook = GameHooks.EnterPhysicsStep();
                holding.Set();
                release.Wait(10000);
                GameHooks.ExitPhysicsStep();
            });
            holder.Start();
            Assert.True(holding.Wait(5000));
            Assert.True(holderTook);
            try
            {
                int timeouts = GameHooks.PhysicsTimeouts;
                var watch = Stopwatch.StartNew();
                // Not taken: the caller steps without the gate. Since build 33 it still gets true and exits, so the step is
                // counted in flight and timed; that exit does not release the holder's gate.
                Assert.True(GameHooks.EnterPhysicsStep());
                Assert.InRange(watch.ElapsedMilliseconds, 250, 3000);
                Assert.Equal(timeouts + 1, GameHooks.PhysicsTimeouts);
                Assert.Equal(2, GameHooks.PhysicsStepsInFlight);
                Assert.Equal(1, GameHooks.PhysicsUngatedInFlight);
                GameHooks.ExitPhysicsStep();
                Assert.Equal(1, GameHooks.PhysicsStepsInFlight);
                Assert.Equal(0, GameHooks.PhysicsUngatedInFlight);
                GameHooks.ExitPhysicsStep();                    // a stray exit from a thread that does not own the gate is ignored
                Assert.Equal(1, GameHooks.PhysicsStepsInFlight);
            }
            finally
            {
                release.Set();
                holder.Join(5000);
            }
            // Released: the next step takes it at once, and a waiter is woken when the holder leaves.
            Assert.True(GameHooks.EnterPhysicsStep());
            var waiterTook = false;
            var waiter = new Thread(() => { waiterTook = GameHooks.EnterPhysicsStep(); if (waiterTook) GameHooks.ExitPhysicsStep(); });
            waiter.Start();
            Thread.Sleep(50);
            GameHooks.ExitPhysicsStep();
            Assert.True(waiter.Join(5000));
            Assert.True(waiterTook);
        }

        /// <summary>
        /// Build 30: the status line gives the gate's waits as a total and two counts (4 ms or more, 16 ms or more), so the next
        /// device log tells how much of a match the game thread spent waiting for the client's deferred physics step.
        /// </summary>
        [Fact]
        public void TheStatusLineCountsTheWaitsByLength()
        {
            GameHooks.ConfigurePhysics(false, true, true, 5000);
            // Build 39: Stopwatch numbers, the per-thread totals, the 1 ms count and the histogram.
            System.Text.RegularExpressions.Match Parse() => System.Text.RegularExpressions.Regex.Match(GameHooks.DescribeGate(),
                @"^(\d+) entries, (\d+) waited \(Stopwatch: max \d+\.\d ms, total (\d+) ms, on the game thread \d+ ms, on other threads \d+ ms(?:, thread not known \d+ ms)?; " +
                @"(\d+) of 1 ms or more, (\d+) of 4 ms or more, (\d+) of 16 ms or more; by length: under 0\.5 ms \d+, 0\.5-1 ms \d+, 1-2 ms \d+, 2-4 ms \d+, " +
                @"4-8 ms \d+, 8-16 ms \d+, 16 ms or more \d+\), (\d+) timeouts$");
            System.Text.RegularExpressions.Match before = Parse();
            Assert.True(before.Success, GameHooks.DescribeGate());
            int Field(System.Text.RegularExpressions.Match m, int i) => int.Parse(m.Groups[i].Value);

            var holding = new ManualResetEventSlim(false);
            var release = new ManualResetEventSlim(false);
            var holder = new Thread(() =>
            {
                Assert.True(GameHooks.EnterPhysicsStep());
                holding.Set();
                release.Wait(10000);
                GameHooks.ExitPhysicsStep();
            });
            holder.Start();
            Assert.True(holding.Wait(5000));
            var waiter = new Thread(() => { if (GameHooks.EnterPhysicsStep()) GameHooks.ExitPhysicsStep(); });
            waiter.Start();
            Thread.Sleep(120);   // the waiter waits about this long
            release.Set();
            Assert.True(waiter.Join(5000));
            Assert.True(holder.Join(5000));

            System.Text.RegularExpressions.Match after = Parse();
            Assert.True(after.Success, GameHooks.DescribeGate());
            Assert.Equal(Field(before, 2) + 1, Field(after, 2));
            Assert.InRange(Field(after, 3) - Field(before, 3), 60, 5000);
            Assert.Equal(Field(before, 4) + 1, Field(after, 4));
            Assert.Equal(Field(before, 5) + 1, Field(after, 5));
            Assert.Equal(Field(before, 6) + 1, Field(after, 6));
        }

        /// <summary>
        /// Build 39 (the tester's build-38 log: the summary said "1314 of 4 ms or more" and 5264 ms in all, 4 ms times the count, against
        /// 5845 ms in the per-thread Stopwatch totals): a wait of about 1 ms is not counted as 4 ms or more, and the summary's total equals
        /// the per-thread totals of the steps line within a millisecond.
        /// </summary>
        [Fact]
        public void AShortWaitIsMeasuredWithStopwatchAndMatchesThePerThreadTotal()
        {
            GameHooks.ResetPhysicsSteps();
            GameHooks.ConfigurePhysics(false, true, true, 5000);
            long marks = GameHooks.GameThreadLongWaits;
            // 1.2 ms on the game thread (TickCount would have counted 0 or 4 ms), 0.3 ms and 17 ms on another thread.
            GameHooks.CountGateWaitForTests(true, 1.2);
            GameHooks.CountGateWaitForTests(false, 0.3);
            GameHooks.CountGateWaitForTests(false, 17);
            string gate = GameHooks.DescribeGate();
            Assert.Contains("(Stopwatch: max 17.0 ms, total 19 ms, on the game thread 1 ms, on other threads 17 ms; 2 of 1 ms or more, 1 of 4 ms or more, " +
                            "1 of 16 ms or more; by length: under 0.5 ms 1, 0.5-1 ms 0, 1-2 ms 1, 2-4 ms 0, 4-8 ms 0, 8-16 ms 0, 16 ms or more 1)", gate);
            // Only the game thread's wait of 1 ms or more moves the watchdog's mark.
            Assert.Equal(marks + 1, GameHooks.GameThreadLongWaits);
            // The per-thread totals of the steps part agree with the summary's total (19 ms).
            string status = GameHooks.DescribePhysics();
            var steps = System.Text.RegularExpressions.Regex.Matches(status, @"(\d+) gate waits?, ([\d.]+) ms in all");
            Assert.True(steps.Count >= 2, status);
            Assert.Contains("on the game thread 0 (held 0 ms in all, max 0.0 ms, 0 of 4 ms or more; 1 gate wait, 1 ms in all", status);
            Assert.Contains("on other threads 0 (held 0 ms in all, max 0.0 ms, 0 of 4 ms or more; 2 gate waits, 17 ms in all", status);
            GameHooks.ResetPhysicsSteps();
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.4: B's later Worlds, the GS Worlds of matches 2 and 3 among them, had no line): past
        /// the 8 World lines of a start the status line counts the ones not written; the counts are in the right number.
        /// </summary>
        [Fact]
        public void TheWorldLinesPastTheLimitAreCountedOnTheStatusLine()
        {
            GameHooks.ConfigurePhysics(false, true, true, GameHooks.DefaultStepGateTimeoutMs);
            for (int i = 0; i < GameHooks.PhysicsWorldLineLimit + 3; i++) GameHooks.PhysicsMultithreading(headless: false, requested: true);
            string status = GameHooks.DescribePhysics();
            var built = System.Text.RegularExpressions.Regex.Match(status, @"physics: (\d+) Havok worlds built \(");
            Assert.True(built.Success, status);
            int worlds = int.Parse(built.Groups[1].Value);
            Assert.True(worlds >= GameHooks.PhysicsWorldLineLimit + 3, status);
            Assert.Contains(" multithreaded; " + (worlds - GameHooks.PhysicsWorldLineLimit) + " more 'physics: … World #' lines not written (at most 8 per start)), step gate ", status);
        }

        [Fact]
        public void TheGateCanBeTurnedOff()
        {
            GameHooks.ConfigurePhysics(false, true, false, GameHooks.DefaultStepGateTimeoutMs);
            Assert.Equal(GameHooks.StepGateOff, GameHooks.StepGateMode);
            int steps = GameHooks.PhysicsSteps;
            Assert.True(GameHooks.EnterPhysicsStep());   // build 33: counted and timed, so the caller exits
            Assert.Equal(1, GameHooks.PhysicsUngatedInFlight);
            GameHooks.ExitPhysicsStep();
            Assert.Equal(steps, GameHooks.PhysicsSteps);
            Assert.Equal(0, GameHooks.PhysicsStepsInFlight);
            GameHooks.PhysicsMultithreading(headless: false, requested: true);
            Assert.Contains("step gate off; steps ", GameHooks.DescribePhysics());
            Assert.DoesNotContain("entries", GameHooks.DescribePhysics());
        }

        /// <summary>A step on its own thread: enters at once, exits when released.</summary>
        private sealed class Stepper : IDisposable
        {
            private readonly ManualResetEventSlim entered = new ManualResetEventSlim(false);
            private readonly ManualResetEventSlim release = new ManualResetEventSlim(false);
            private readonly Thread thread;
            private volatile bool took;

            public Stepper()
            {
                thread = new Thread(() =>
                {
                    took = GameHooks.EnterPhysicsStep();
                    entered.Set();
                    release.Wait(20000);
                    if (took) GameHooks.ExitPhysicsStep();
                }) { IsBackground = true };
                thread.Start();
            }

            public bool Took { get { return took; } }

            public bool Entered(int ms) { return entered.Wait(ms); }

            public void Release()
            {
                release.Set();
                Assert.True(thread.Join(5000));
            }

            public void Dispose()
            {
                release.Set();
                thread.Join(5000);
            }
        }

        private static void Step(int holdMs = 0)
        {
            Assert.True(GameHooks.EnterPhysicsStep());
            if (holdMs > 0) Thread.Sleep(holdMs);
            GameHooks.ExitPhysicsStep();
        }

        /// <summary>Build 33: embedded.physics.stepGateMode always / auto / off; stepGate false still means off.</summary>
        [Fact]
        public void TheModeComesFromStepGateModeAndStepGateFalseStillMeansOff()
        {
            Assert.Equal("embedded.physics.stepGateMode", GameHooks.StepGateModeKey);
            Assert.Equal("auto", GameHooks.ParseStepGateMode(" Auto "));
            Assert.Equal("always", GameHooks.ParseStepGateMode("ALWAYS"));
            Assert.Equal("off", GameHooks.ParseStepGateMode("off"));
            Assert.Null(GameHooks.ParseStepGateMode("sometimes"));
            Assert.Null(GameHooks.ParseStepGateMode(null));

            GameHooks.ConfigurePhysics(false, true, true, GameHooks.DefaultStepGateTimeoutMs);
            Assert.Equal("always", GameHooks.StepGateMode);
            GameHooks.ConfigurePhysics(false, true, true, "auto", GameHooks.DefaultStepGateTimeoutMs);
            Assert.Equal("auto", GameHooks.StepGateMode);
            GameHooks.ConfigurePhysics(false, true, false, "auto", GameHooks.DefaultStepGateTimeoutMs);
            Assert.Equal("off", GameHooks.StepGateMode);
            GameHooks.ConfigurePhysics(false, true, false, "always", GameHooks.DefaultStepGateTimeoutMs);
            Assert.Equal("off", GameHooks.StepGateMode);
            GameHooks.ConfigurePhysics(false, true, true, "off", GameHooks.DefaultStepGateTimeoutMs);
            Assert.Equal("off", GameHooks.StepGateMode);
            GameHooks.ConfigurePhysics(false, true, true, "bogus", GameHooks.DefaultStepGateTimeoutMs);
            Assert.Equal("always", GameHooks.StepGateMode);
        }

        /// <summary>
        /// Build 33, 'auto': with the defaults only the client's Havok world is multithreaded, so nothing shares the job queue
        /// and the Worlds step without the gate (the overlap is counted).
        /// </summary>
        [Fact]
        public void AutoLetsTheWorldsStepTogetherWhileOnlyOneHavokWorldIsMultithreaded()
        {
            GameHooks.ConfigurePhysics(false, true, true, "auto", 5000);
            int main = Thread.CurrentThread.ManagedThreadId;
            GameHooks.GameThreadId = () => main;
            Assert.True(GameHooks.PhysicsMultithreading(headless: false, requested: true));
            Assert.False(GameHooks.PhysicsMultithreading(headless: true, requested: true));
            int entries = GameHooks.PhysicsSteps;
            using (var client = new Stepper())
            {
                Assert.True(client.Entered(5000));
                Assert.True(client.Took);
                var watch = Stopwatch.StartNew();
                Assert.True(GameHooks.EnterPhysicsStep());
                Assert.InRange(watch.ElapsedMilliseconds, 0, 1000);
                Assert.Equal(2, GameHooks.PhysicsStepsInFlight);
                Assert.Equal(2, GameHooks.PhysicsUngatedInFlight);
                GameHooks.ExitPhysicsStep();
                client.Release();
            }
            Assert.Equal(entries, GameHooks.PhysicsSteps);
            Assert.Equal(0, GameHooks.PhysicsUngatedInFlight);
            string status = GameHooks.DescribePhysics();
            Assert.Contains("step gate auto (not gating: 1 multithreaded Havok world built): ", status);
            Assert.Contains("steps on the game thread 1 (", status);
            Assert.Contains("on other threads 1 (", status);
            Assert.Contains("; 1 overlaps (a step began while another World's step ran: on the game thread 1, on other threads 0)", status);
        }

        /// <summary>
        /// Build 33, 'auto': once a second multithreaded Havok world is built (here a server World with serverMultithreaded true,
        /// the device-test-2 mix), the next step waits for the one already running without the gate, and from then on they take turns.
        /// </summary>
        [Fact]
        public void AutoGatesOnceASecondMultithreadedWorldIsBuiltAndWaitsForTheStepAlreadyRunning()
        {
            GameHooks.ConfigurePhysics(true, true, true, "auto", 5000);
            Assert.True(GameHooks.PhysicsMultithreading(headless: false, requested: true));
            int entries = GameHooks.PhysicsSteps;
            using (var client = new Stepper())
            using (var server = new LazyStepper())
            using (var third = new LazyStepper())
            {
                Assert.True(client.Entered(5000));
                Assert.Equal(1, GameHooks.PhysicsUngatedInFlight);
                Assert.True(GameHooks.PhysicsMultithreading(headless: true, requested: true));
                Assert.Contains(Lines(), l => l.StartsWith("physics: step gate auto: a second multithreaded Havok world was built", StringComparison.Ordinal));

                server.Start();
                Assert.False(server.Entered(250));   // waits for the client's step that began without the gate
                client.Release();
                Assert.True(server.Entered(5000));
                Assert.Equal(0, GameHooks.PhysicsUngatedInFlight);
                Assert.Equal(1, GameHooks.PhysicsStepsInFlight);

                third.Start();
                Assert.False(third.Entered(250));    // the gate is held
                server.Release();
                Assert.True(third.Entered(5000));
                third.Release();
            }
            Assert.Equal(entries + 2, GameHooks.PhysicsSteps);
            Assert.Equal(0, GameHooks.PhysicsStepsInFlight);
            Assert.Contains("step gate auto (gating: 2 multithreaded Havok worlds built): ", GameHooks.DescribePhysics());
        }

        /// <summary>A <see cref="Stepper"/> started later.</summary>
        private sealed class LazyStepper : IDisposable
        {
            private Stepper stepper;

            public void Start() { stepper = new Stepper(); }

            public bool Entered(int ms) { return stepper.Entered(ms); }

            public void Release() { stepper.Release(); }

            public void Dispose() { if (stepper != null) stepper.Dispose(); }
        }

        /// <summary>
        /// Build 33, 'always' (the default) is the gate of builds 2-32: a step that timed out and runs without the gate does not
        /// hold up the next one, which takes the free gate at once.
        /// </summary>
        [Fact]
        public void AlwaysDoesNotWaitForAStepThatTimedOut()
        {
            GameHooks.ConfigurePhysics(false, true, true, 300);
            using (var holder = new Stepper())
            using (var late = new LazyStepper())
            using (var next = new LazyStepper())
            {
                Assert.True(holder.Entered(5000));
                late.Start();
                Assert.True(late.Entered(5000));   // timed out after 300 ms, steps without the gate
                Assert.Equal(1, GameHooks.PhysicsUngatedInFlight);
                holder.Release();
                int contended = int.Parse(System.Text.RegularExpressions.Regex.Match(GameHooks.DescribeGate(), @"entries, (\d+) waited").Groups[1].Value);
                next.Start();
                Assert.True(next.Entered(5000));
                Assert.Equal(contended, int.Parse(System.Text.RegularExpressions.Regex.Match(GameHooks.DescribeGate(), @"entries, (\d+) waited").Groups[1].Value));
                Assert.Equal(1, GameHooks.PhysicsUngatedInFlight);
                Assert.Equal(2, GameHooks.PhysicsStepsInFlight);
                next.Release();
                late.Release();
            }
            Assert.Equal(0, GameHooks.PhysicsStepsInFlight);
        }

        /// <summary>Build 33: with the gate off the steps are still counted and timed by thread, and their overlaps counted.</summary>
        [Fact]
        public void OffStillCountsTheStepsTheirTimeAndTheOverlaps()
        {
            GameHooks.ConfigurePhysics(false, true, false, GameHooks.DefaultStepGateTimeoutMs);
            GameHooks.PhysicsMultithreading(headless: false, requested: true);
            int main = Thread.CurrentThread.ManagedThreadId;
            GameHooks.GameThreadId = () => main;
            using (var client = new Stepper())
            {
                Assert.True(client.Entered(5000));
                Step(12);
                client.Release();
            }
            string status = GameHooks.DescribePhysics();
            Assert.Matches(@"step gate off; steps on the game thread 1 \(held \d+ ms in all, max \d+\.\d ms, 1 of 4 ms or more; 0 gate waits, 0 ms in all, max 0\.0 ms\), " +
                           @"on other threads 1 \(held \d+ ms in all, max \d+\.\d ms, 1 of 4 ms or more; 0 gate waits", status);
            Assert.Contains("; 1 overlaps (a step began while another World's step ran: on the game thread 1, on other threads 0)", status);
            Assert.DoesNotContain("thread not known", status);
        }

        /// <summary>Build 33: the gate's waits are split by the thread that waited (issue #21: 9,856 waits in 20 minutes, whose?).</summary>
        [Fact]
        public void TheGateWaitsAreSplitByTheWaitingThread()
        {
            GameHooks.ConfigurePhysics(false, true, true, 5000);
            GameHooks.PhysicsMultithreading(headless: false, requested: true);
            int main = Thread.CurrentThread.ManagedThreadId;
            GameHooks.GameThreadId = () => main;
            using (var client = new Stepper())
            {
                Assert.True(client.Entered(5000));
                var releaser = new Thread(() => { Thread.Sleep(80); client.Release(); });
                releaser.Start();
                Step();
                Assert.True(releaser.Join(5000));
            }
            System.Text.RegularExpressions.Match game = System.Text.RegularExpressions.Regex.Match(GameHooks.DescribePhysics(),
                @"steps on the game thread 1 \(held [^;]+; 1 gate wait, (\d+) ms in all, max (\d+)\.\d ms\), on other threads 1 \(held [^;]+; 0 gate waits");
            Assert.True(game.Success, GameHooks.DescribePhysics());
            Assert.InRange(int.Parse(game.Groups[1].Value), 40, 5000);
        }

        /// <summary>
        /// Build 33: the step counters start again at every match with one "physics:" line for the one that ended; the status line
        /// has the process totals and the current match. Build 34: a match is its GS World's (<see cref="MatchClock"/>), from its
        /// creation until the player left it, and its line comes when it ends (the last match of a start gets one too); the time
        /// after it is counted as "after match N" until the next match.
        /// </summary>
        [Fact]
        public void EachMatchGetsItsOwnLineAndCountersWhenItEnds()
        {
            GameHooks.ConfigurePhysics(false, true, false, GameHooks.DefaultStepGateTimeoutMs);
            GameHooks.PhysicsMultithreading(headless: false, requested: true);
            int main = Thread.CurrentThread.ManagedThreadId;
            MatchClockFakes.GameApplication app = MatchClockFakes.Attached();
            GameHooks.GameThreadId = () => main;
            GameHooks.MatchPeriod = () => MatchClock.Period;
            Step();
            Step();
            Assert.DoesNotContain("so far", GameHooks.DescribePhysics());
            MatchClockFakes.World gs = app.Add(true, "gs");
            Step();
            Assert.Contains(Lines(), l => l.StartsWith("physics: before the first match: steps on the game thread 2 (", StringComparison.Ordinal) &&
                                          l.EndsWith("; step gate off", StringComparison.Ordinal));
            Assert.Contains("; match 1 so far: steps on the game thread 1 (", GameHooks.DescribePhysics());

            // The player leaves the GS World: the match's line comes with the next step (the client World steps every frame).
            gs.Server.Close();
            Assert.Contains("; after match 1 so far: no step yet", GameHooks.DescribePhysics());
            Step();
            Assert.Contains(Lines(), l => l.StartsWith("physics: match 1 (from the creation of its GS World until the player left it): steps on the game thread 1 (",
                                                       StringComparison.Ordinal));
            string status = GameHooks.DescribePhysics();
            Assert.Contains("step gate off; steps on the game thread 4 (", status);
            Assert.Contains("; after match 1 so far: steps on the game thread 1 (", status);

            // The next match closes the time after the first; with the host's callback the line comes at once, and the next step
            // writes none.
            MatchClock.PeriodChanged = GameHooks.MatchPeriodChanged;
            app.Add(true, "gs");
            Assert.Contains(Lines(), l => l.StartsWith("physics: after match 1 (until the next match's GS World): steps on the game thread 1 (", StringComparison.Ordinal));
            Step();
            Assert.Contains("; match 2 so far: steps on the game thread 1 (", GameHooks.DescribePhysics());
            Assert.Equal(3, Lines().Count(l => l.StartsWith("physics: ", StringComparison.Ordinal) && l.Contains(": steps on ")));
        }

        /// <summary>
        /// Build 33 review: the match period is read before the lock, so a step on another thread can bring the period of a
        /// match that already ended (lower) or none (MatchPeriod threw). Neither ends the current one nor clears its counters.
        /// </summary>
        [Fact]
        public void AStaleOrFailedMatchPeriodDoesNotSwitchMatches()
        {
            GameHooks.ConfigurePhysics(false, true, false, GameHooks.DefaultStepGateTimeoutMs);
            MatchClock.Reset();
            int main = Thread.CurrentThread.ManagedThreadId;
            int period = 7;   // match 4
            GameHooks.GameThreadId = () => main;
            GameHooks.MatchPeriod = () => period >= 0 ? period : throw new InvalidOperationException("no match");
            Step();
            period = 9;       // match 5
            Step();
            Assert.Single(Lines(), l => l.StartsWith("physics: match 4 ", StringComparison.Ordinal));
            period = 7;       // a stale read
            Step();
            period = -1;      // MatchPeriod throws
            Step();
            period = 9;
            Step();
            Assert.Equal(1, Lines().Count(l => l.StartsWith("physics: ", StringComparison.Ordinal) && l.Contains(": steps on ")));
            Assert.Contains("; match 5 so far: steps on the game thread 4 (", GameHooks.DescribePhysics());
            period = 10;      // after match 5
            Step();
            Assert.Contains(Lines(), l => l.StartsWith("physics: match 5 (from the creation of its GS World until now: no end yet): steps on the game thread 4 (",
                                                       StringComparison.Ordinal));
            Assert.Contains("; after match 5 so far: steps on the game thread 1 (", GameHooks.DescribePhysics());
            Assert.Equal(0, GameHooks.PhysicsStepsInFlight);
        }
    }
}
