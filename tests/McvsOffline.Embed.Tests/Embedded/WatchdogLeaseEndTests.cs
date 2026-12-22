using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using McvsOffline.Embedded.Diagnostics;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 39 (a tester's build-38 log: the settings page's 45 s lease outlived the page, hid a whole bot spawn and the first 31 s
    /// of a match): the page's lease ends as soon as the game clearly runs again (a match period begins, or the in-game browser is
    /// closed and the frame clock moves for the grace), never a share lease, never on PC; a frames line says when the watchdog was
    /// paused for part of its period. Also the build-39 frame lines (the status window, the FPS cap, the gate-wait split, the 100 ms
    /// note) and the dump budget for hitches inside a bot spawn room. Fake game loops; no game.
    /// </summary>
    [Collection(WatchdogHitchCollection.Name)]
    public class WatchdogLeaseEndTests
    {
        private const string Page = "MCVS Encore page open";

        private static bool Has(ConcurrentQueue<string> lines, string start)
        {
            return lines.Any(l => l.StartsWith(start, StringComparison.Ordinal));
        }

        private static string All(ConcurrentQueue<string> a, ConcurrentQueue<string> b)
        {
            return string.Join("\n", a) + "\n--\n" + string.Join("\n", b);
        }

        [Fact]
        public void AMatchThatBeginsEndsThePageLeaseAndALaterBlockIsAHitch()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseEndGame1();
            LeaseEndGame1.Instance = game;
            int period = 0;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                MatchPeriod = () => Volatile.Read(ref period),
                BrowserOpen = () => true,   // the browser rule cannot end it here: only the match
                PageLeaseReason = Page,
                EndPageLeaseEarly = true,
            };
            Assert.True(watchdog.Bind(typeof(LeaseEndGame1)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                watchdog.PauseFor(30000, Page);
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] paused: " + Page), 5000));
                Thread.Sleep(300);
                string reason;
                Assert.True(watchdog.IsPaused(out reason));
                Volatile.Write(ref period, 1);   // match 1's GS World was created
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] resumed: the page's pause ended early, match 1 began (its GS World was created); " +
                                                                  "the page's last lease renewal was "), 5000), All(notices, reports));
                Assert.Contains(" s ago (its requests renew it, the report it sends while it hides does not; its lease would have run ",
                                notices.First(n => n.StartsWith("[watchdog] resumed", StringComparison.Ordinal)));
                Assert.False(watchdog.IsPaused(out reason));
                Assert.Equal(1, watchdog.EarlyLeaseEnds);
                Assert.Single(notices, n => n.StartsWith("[watchdog] resumed", StringComparison.Ordinal));
                Assert.Contains("the page's pause ended early 1 time (the game ran again)", watchdog.Describe());
                // The spawn after the match start is watched again: a 1 s block is a HITCH, not a STALL.
                game.Block(1000);
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] hitch over:"), 10000), All(notices, reports));
                Assert.True(Has(notices, "[watchdog] HITCH: "));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseEndGame1.Instance = null;
            }
        }

        /// <summary>
        /// Build 39 review (diagnostics finding 3): a match that begins behind the open in-game browser (its activity paused, no
        /// frames) keeps the page's pause, so no false "still in the background" line follows; once frames run (a browser flag left
        /// set does not stop it) the match rule ends it.
        /// </summary>
        [Fact]
        public void AMatchThatBeginsBehindTheOpenBrowserKeepsThePauseUntilFramesRun()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseEndGame7();
            LeaseEndGame7.Instance = game;
            int period = 0;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                MatchPeriod = () => Volatile.Read(ref period),
                BrowserOpen = () => true,
                LeaseGraceMs = 300,
                PageLeaseReason = Page,
                EndPageLeaseEarly = true,
            };
            Assert.True(watchdog.Bind(typeof(LeaseEndGame7)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Interrupted = true;   // the browser covers the game: no frame
                watchdog.PauseFor(30000, Page);
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] paused: " + Page), 5000));
                Volatile.Write(ref period, 1);   // matchmaking finished behind the browser
                Thread.Sleep(1200);
                string reason;
                Assert.True(watchdog.IsPaused(out reason), All(notices, reports));
                Assert.DoesNotContain(notices, n => n.StartsWith("[watchdog] resumed", StringComparison.Ordinal));
                Assert.DoesNotContain(notices, n => n.Contains("still in the background"));
                game.Interrupted = false;  // frames again, the browser flag still set
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] resumed: the page's pause ended early, match 1 began"), 5000), All(notices, reports));
                Thread.Sleep(800);         // more than the grace: no background line after the lease
                Assert.DoesNotContain(notices, n => n.Contains("still in the background"));
                Assert.Equal(1, watchdog.EarlyLeaseEnds);
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseEndGame7.Instance = null;
            }
        }

        [Fact]
        public void AShareLeaseSurvivesAMatchStartAndPcKeepsThePageLease()
        {
            foreach (bool pc in new[] { false, true })
            {
                var notices = new ConcurrentQueue<string>();
                var game = new LeaseEndGame2();
                LeaseEndGame2.Instance = game;
                int period = 0;
                var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
                {
                    Notice = s => notices.Enqueue(s),
                    HitchMs = 400,
                    MatchPeriod = () => Volatile.Read(ref period),
                    BrowserOpen = () => false,     // closed, and the frame clock runs
                    LeaseGraceMs = 300,
                    PageLeaseReason = Page,
                    EndPageLeaseEarly = !pc,       // the PC host leaves it off
                };
                Assert.True(watchdog.Bind(typeof(LeaseEndGame2)));
                game.Start();
                watchdog.Start();
                try
                {
                    Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                    watchdog.PauseFor(30000, pc ? Page : "share target");
                    Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] paused: "), 5000));
                    Volatile.Write(ref period, 1);
                    Thread.Sleep(1200);   // four graces and a match start
                    string reason;
                    Assert.True(watchdog.IsPaused(out reason), string.Join("\n", notices));
                    Assert.DoesNotContain(notices, n => n.StartsWith("[watchdog] resumed", StringComparison.Ordinal));
                    Assert.Equal(0, watchdog.EarlyLeaseEnds);
                }
                finally
                {
                    watchdog.Stop();
                    game.Stop();
                    LeaseEndGame2.Instance = null;
                }
            }
        }

        [Fact]
        public void AClosedBrowserEndsTheLeaseOnlyOnceTheFrameClockRunsForTheGrace()
        {
            var notices = new ConcurrentQueue<string>();
            var reports = new ConcurrentQueue<string>();
            var game = new LeaseEndGame3();
            LeaseEndGame3.Instance = game;
            bool browser = true;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                MatchPeriod = () => 0,
                BrowserOpen = () => Volatile.Read(ref browser),
                LeaseGraceMs = 500,
                PageLeaseReason = Page,
                EndPageLeaseEarly = true,
            };
            Assert.True(watchdog.Bind(typeof(LeaseEndGame3)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Interrupted = true;   // the browser covers the game: no frame
                watchdog.PauseFor(30000, Page);
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] paused: "), 5000));
                Thread.Sleep(800);         // the browser is open: paused, whatever the clock
                Volatile.Write(ref browser, false);
                Thread.Sleep(1200);        // closed, but the frame clock stands (the game in the background): still paused
                string reason;
                Assert.True(watchdog.IsPaused(out reason), All(notices, reports));
                Assert.DoesNotContain(notices, n => n.StartsWith("[watchdog] resumed", StringComparison.Ordinal));
                game.Interrupted = false;  // frames again
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] resumed: the page's pause ended early, the in-game browser is closed and the game has run frames for "),
                                           5000), All(notices, reports));
                Assert.False(watchdog.IsPaused(out reason));
                Assert.Single(notices, n => n.StartsWith("[watchdog] resumed", StringComparison.Ordinal));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseEndGame3.Instance = null;
            }
        }

        /// <summary>A period that ends while the watchdog is paused: its frames line says for how long (share lease: not ended early).</summary>
        [Fact]
        public void AFramesLineSaysWhenThePauseCoveredPartOfItsPeriod()
        {
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseEndGame4();
            LeaseEndGame4.Instance = game;
            int period = 0;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                MatchPeriod = () => Volatile.Read(ref period),
                PageLeaseReason = Page,
                EndPageLeaseEarly = true,
            };
            Assert.True(watchdog.Bind(typeof(LeaseEndGame4)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.FrameSamples >= 3, 10000));
                watchdog.PauseFor(30000, "share target");
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] paused: "), 5000));
                Thread.Sleep(700);
                Volatile.Write(ref period, 1);
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] frames: before the first match: "), 5000), string.Join("\n", notices));
                string line = notices.First(n => n.StartsWith("[watchdog] frames: ", StringComparison.Ordinal));
                Assert.Matches(@"; the watchdog was paused for \d+\.\d s of it \(share target: no frame samples, hitches or stalls then\); the next histogram starts now$", line);
                // Build 41 (the tester's build-40 report, 6.2: the status line said "paused: no frame samples" after a match start had
                // cleared the histogram's reason): the pause ends, a new period clears the histogram's reason, and the status window,
                // which still holds the paused time, keeps its own.
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => Has(notices, "[watchdog] resumed"), 5000), string.Join("\n", notices));
                Volatile.Write(ref period, 2);
                Assert.True(SpinWait.SpinUntil(() => watchdog.Describe(false).Contains("; frames after match 1: "), 5000), watchdog.Describe(false));
                string status = watchdog.Describe(true);
                Assert.Matches(@"; the watchdog was paused for \d+\.\d s of it \(share target: no frame samples, hitches or stalls then\)", status);
                Assert.DoesNotContain("(paused: no frame samples", status);
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseEndGame4.Instance = null;
            }
        }

        /// <summary>
        /// The status window (frames since the last status line, then a new window), the FPS cap and the late share against it, the
        /// split by game-thread gate waits, and the engine's 100 ms dt cap in words.
        /// </summary>
        [Fact]
        public void TheStatusWindowHasTheCapTheGateSplitAndStartsAgain()
        {
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseEndGame5();
            LeaseEndGame5.Instance = game;
            game.FrameSeconds = 0.100;   // the engine's longest dt
            long mark = 0;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 700,
                MatchPeriod = () => 0,
                FpsCap = () => 90,
                GateWaitMark = () => Interlocked.Increment(ref mark) / 2,   // every other poll saw a wait
            };
            Assert.True(watchdog.Bind(typeof(LeaseEndGame5)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.FrameSamples >= 8, 10000));
                string status = watchdog.Describe(true);
                Assert.Contains("; frames since the last status line: ", status);
                Assert.Contains(" frame-time samples (the game's last frame, one per 100 ms poll): mean 100.0 ms, longest 100.0 ms (100.0 ms looks like a cap on the engine's " +
                                "frame time (inferred, not checked); see the hitch lines for longer frames); ", status);
                Assert.Matches(@"; fps cap 90, late vs the cap \(over 1\.2 times its frame time\) 100\.0% \(\d+ of \d+\)", status);
                Assert.Matches(@"; game-thread gate waits of 1 ms or more \(per 100 ms poll, not per frame\): \d+ samples? after a poll with one, late vs the cap 100\.0%; \d+ without, late 100\.0%", status);
                // The window started again: right after, it has (nearly) nothing; the period's own text is unchanged.
                string again = watchdog.Describe(true);
                var n = System.Text.RegularExpressions.Regex.Match(again, @"frames since the last status line: (\d+) frame-time samples");
                Assert.True(!n.Success || int.Parse(n.Groups[1].Value) <= 2, again);
                Assert.Contains("; frames so far: ", watchdog.Describe());
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseEndGame5.Instance = null;
            }
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.1: "late vs the cap 12.4% (30 of 242)" next to a gate split over 272 samples, some
        /// judged against 13.3 ms): the split counts only the samples that knew the cap and names the others; without a known cap it
        /// names the 13.3 ms fallback.
        /// </summary>
        [Fact]
        public void TheGateSplitCountsOnlyTheSamplesThatKnewTheCap()
        {
            var f = new GameThreadWatchdog.FrameStats();
            // 30 samples before the cap was known, judged against 13.3 ms.
            for (int i = 0; i < 30; i++) f.Add(12.0, 0, i % 2);          // 12 ms: under 13.3, so never late as fallback
            double cap = 1.2 * 1000.0 / 120;                               // 10 ms
            for (int i = 0; i < 10; i++) f.Add(12.0, cap, 1);             // late vs the cap, after a wait
            for (int i = 0; i < 30; i++) f.Add(8.0, cap, 0);              // on time, no wait
            f.Add(8.0, cap, -1);                                           // wait not known: in the cap's count, not in the split
            string text = f.Describe(0, 700, "fps cap 120");
            Assert.Contains("; fps cap 120, late vs the cap (over 1.2 times its frame time) 24.4% (10 of 41)", text);
            Assert.Contains("; game-thread gate waits of 1 ms or more (per 100 ms poll, not per frame): 10 samples after a poll with one, late vs the cap 100.0%; " +
                            "30 without, late 0.0% (30 samples before the cap was known not in the split; 1 sample after the cap was known with no gate " +
                            "reading, in neither count (the start's first poll has none to compare with, or the read failed))", text);

            var none = new GameThreadWatchdog.FrameStats();
            none.Add(16.0, 0, 1);
            none.Add(12.0, 0, 0);
            none.Add(12.0, 0, 0);
            string noCap = none.Describe(0, 700, null);
            Assert.Contains("; game-thread gate waits of 1 ms or more (per 100 ms poll, not per frame): 1 sample after a poll with one, late vs 13.3 ms " +
                            "(1.2 times 90 FPS, used without a known cap) 100.0%; 2 without, late 0.0%", noCap);
            Assert.DoesNotContain("late vs the cap", noCap);

            var copy = f.Copy();
            Assert.Equal(text, copy.Describe(0, 700, "fps cap 120"));
            f.Clear();
            Assert.Equal("no frame-time samples", f.Describe(0, 700, "fps cap 120"));
        }

        /// <summary>
        /// The tester's run 1 spent two of its three dumps on the same spawn stall: a second hitch inside a bot spawn room gets no
        /// dump and leaves the budget to a later hitch outside one.
        /// </summary>
        /// <summary>
        /// Build 41 (the tester's build-40 report, 6.1: a window of 64 samples printed "30 without" and "33 samples before the cap was
        /// known", one short): the start's first poll, before the cap was known and with no gate reading, is counted as before the cap
        /// and named as having no gate reading. Synthetic values in the same shape.
        /// </summary>
        [Fact]
        public void TheSamplesBeforeTheCapAddUpAndTheOneWithoutAGateReadingIsNamed()
        {
            var f = new GameThreadWatchdog.FrameStats();
            f.Add(30.0, 0, -1);                                            // the start's first poll: no cap, no gate reading
            for (int i = 0; i < 33; i++) f.Add(12.0, 0, i % 3 == 0 ? 1 : 0);
            double cap = 1.2 * 1000.0 / 120;
            for (int i = 0; i < 30; i++) f.Add(i < 6 ? 20.0 : 8.0, cap, 0);
            string text = f.Describe(0, 700, "fps cap 120");
            Assert.Contains("64 frame-time samples", text);
            Assert.Contains("late vs the cap (over 1.2 times its frame time) 20.0% (6 of 30)", text);
            // Build 41 review: 30 + 34 = 64; the one with no reading is among the 34, not a third count.
            Assert.Contains("0 samples after a poll with one, late vs the cap -; 30 without, late 20.0% (34 samples before the cap was known not in the split, " +
                            "1 of them with no gate reading: the start's first poll has none to compare with, or the read failed); 0 hitches", text);

            // Every sample knew the cap and had a reading: nothing in parentheses.
            var all = new GameThreadWatchdog.FrameStats();
            for (int i = 0; i < 4; i++) all.Add(8.0, cap, i % 2);
            Assert.EndsWith("2 without, late 0.0%; 0 hitches of 700 ms or more", all.Describe(0, 700, "fps cap 120"));

            // One sample before the cap was known: singular. Without a known cap, the fallback split names the one without a reading.
            var one = new GameThreadWatchdog.FrameStats();
            one.Add(8.0, 0, 0);
            one.Add(8.0, cap, 0);
            Assert.Contains("(1 sample before the cap was known not in the split)", one.Describe(0, 700, "fps cap 120"));
            var oneNone = new GameThreadWatchdog.FrameStats();
            oneNone.Add(8.0, 0, -1);
            oneNone.Add(8.0, cap, 0);
            Assert.Contains("(1 sample before the cap was known not in the split, 1 with no gate reading: the start's first poll", oneNone.Describe(0, 700, "fps cap 120"));
            var noCap = new GameThreadWatchdog.FrameStats();
            noCap.Add(8.0, 0, -1);
            noCap.Add(8.0, 0, -1);
            noCap.Add(16.0, 0, 0);
            Assert.Contains("1 without, late 100.0% (2 samples with no gate reading, in neither count (", noCap.Describe(0, 700, null));
        }

        /// <summary>Build 41: the status window's pause reasons, each once, at most three and then "and others".</summary>
        [Fact]
        public void TheWindowKeepsItsPauseReasons()
        {
            Assert.Null(GameThreadWatchdog.AddReason(null, null));
            Assert.Equal("MCVS Encore page open", GameThreadWatchdog.AddReason(null, "MCVS Encore page open"));
            Assert.Equal("MCVS Encore page open", GameThreadWatchdog.AddReason("MCVS Encore page open", "MCVS Encore page open"));
            string two = GameThreadWatchdog.AddReason("MCVS Encore page open", "share target");
            Assert.Equal("MCVS Encore page open; share target", two);
            string three = GameThreadWatchdog.AddReason(two, "c");
            Assert.Equal("MCVS Encore page open; share target; c", GameThreadWatchdog.AddReason(three, "share target"));
            string more = GameThreadWatchdog.AddReason(three, "d");
            Assert.Equal("MCVS Encore page open; share target; c; and others", more);
            Assert.Equal(more, GameThreadWatchdog.AddReason(more, "e"));
        }

        [Fact]
        public void OnlyOneHitchInsideASpawnRoomGetsADumpPerStart()
        {
            var notices = new ConcurrentQueue<string>();
            var dumps = new ConcurrentQueue<int>();
            var game = new LeaseEndGame6();
            LeaseEndGame6.Instance = game;
            bool inRoom = true;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchDumps = 2,
                HitchDump = (tid, comm) => dumps.Enqueue(tid),
                HitchInSpawnRoom = () => Volatile.Read(ref inRoom),
            };
            Assert.True(watchdog.Bind(typeof(LeaseEndGame6)));
            game.Start();
            watchdog.Start();
            try
            {
                Func<int> overs = () => notices.Count(x => x.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal));
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Block(900);
                Assert.True(SpinWait.SpinUntil(() => overs() == 1, 10000));
                game.Block(900);
                Assert.True(SpinWait.SpinUntil(() => overs() == 2, 10000));
                Assert.EndsWith("; not dumped (at most 1 dump per start for a hitch inside a bot spawn room, and this start has had it)",
                                notices.Last(x => x.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)));
                Volatile.Write(ref inRoom, false);
                game.Block(900);
                Assert.True(SpinWait.SpinUntil(() => overs() == 3, 10000));
                Assert.EndsWith("; dumped: a native thread dump", notices.Last(x => x.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)));
                Assert.True(SpinWait.SpinUntil(() => dumps.Count == 2, 5000));
                Assert.Equal(3, watchdog.Hitches);
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseEndGame6.Instance = null;
            }
        }

        private sealed class LeaseEndGame1 : WatchdogHitchTests.GameLoop
        {
            public static LeaseEndGame1 Instance { get; set; }
        }

        private sealed class LeaseEndGame2 : WatchdogHitchTests.GameLoop
        {
            public static LeaseEndGame2 Instance { get; set; }
        }

        private sealed class LeaseEndGame3 : WatchdogHitchTests.GameLoop
        {
            public static LeaseEndGame3 Instance { get; set; }
        }

        private sealed class LeaseEndGame4 : WatchdogHitchTests.GameLoop
        {
            public static LeaseEndGame4 Instance { get; set; }
        }

        private sealed class LeaseEndGame5 : WatchdogHitchTests.GameLoop
        {
            public static LeaseEndGame5 Instance { get; set; }
        }

        private sealed class LeaseEndGame6 : WatchdogHitchTests.GameLoop
        {
            public static LeaseEndGame6 Instance { get; set; }
        }

        private sealed class LeaseEndGame7 : WatchdogHitchTests.GameLoop
        {
            public static LeaseEndGame7 Instance { get; set; }
        }
    }
}
