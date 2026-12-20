using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using McvsOffline.Embedded.Diagnostics;
using McvsOffline.Embed.Tests.Support;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// The build-30 hitch probe of <see cref="GameThreadWatchdog"/>: the owner's S22 log had 1 to 5 s game-thread blocks on the
    /// results screen and at the match start, all under the first 5 s stall report, so the log never said where the game thread
    /// was. A frame clock that stood for at least <see cref="GameThreadWatchdog.HitchMs"/> now gets one "HITCH:" notice with the
    /// snapshot taken during the block (and a dump for the first ones) and a "hitch over" line with about how long it stood; no
    /// STALL report. Before <see cref="GameThreadWatchdog.HitchArmed"/> hitches are only counted.
    /// </summary>
    [Collection(WatchdogHitchCollection.Name)]
    public class WatchdogHitchTests
    {
        [Fact]
        public void ABlockOfASecondAndAHalfIsOneHitchWithItsLengthAndNoStall()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var dumps = new ConcurrentQueue<int>();
            var game = new HitchGame();
            HitchGame.Instance = game;
            var watchdog = new GameThreadWatchdog(() => "server state", s => reports.Enqueue(s), null, 200, new[] { 5000 }, (tid, comm) => dumps.Enqueue(tid))
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchDumps = 1,
                Context = () => "inside CloseRoom 1's bot spawn (test)",   // build 38: GameDataHooks.SpawnContext in the host
            };
            Assert.True(watchdog.Bind(typeof(HitchGame)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 5, 10000));
                Assert.DoesNotContain(notices, n => n.Contains("HITCH"));
                game.Block(1500);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)), 10000),
                            "notices:\n" + string.Join("\n", notices) + "\nreports:\n" + string.Join("\n", reports));
                string hitch = notices.Single(n => n.StartsWith("[watchdog] HITCH: the game thread has not finished a frame for ", StringComparison.Ordinal));
                Assert.Contains("  server: server state\n  context: inside CloseRoom 1's bot spawn (test)\n", hitch);
                Assert.Contains("  game thread ", hitch);
                Assert.Matches(@"for \d+ ms; frame clock \(totalTime\) unchanged for \d+ ms", hitch);
                string over = notices.Single(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal));
                int waited = int.Parse(Regex.Match(over, @"finished a frame again after about (\d+) ms \(hitch 1 of this start\)").Groups[1].Value);
                // Build 33: "hitch over" says whether the hitch was dumped; the heartbeat recorded the game thread's managed id.
                Assert.EndsWith("; dumped: a native thread dump", over);
                Assert.Equal(game.ThreadId, GameThreadWatchdog.GameManagedThreadId);
                Assert.InRange(waited, 1300, 3000);
                Assert.True(SpinWait.SpinUntil(() => dumps.Count == 1, 5000));
                Assert.Equal(1, watchdog.Hitches);
                Assert.Contains("1 hitch of 400 ms or more (longest " + waited + " ms)", watchdog.Describe());

                // A second hitch: noticed and measured; no second dump (HitchDumps 1). Build 38: while it is open the status says so.
                game.Block(1500);
                Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == 2, 5000));
                Assert.Contains("2 hitches of 400 ms or more (1 in progress, its length not counted yet; longest " + waited + " ms)", watchdog.Describe());
                Assert.True(SpinWait.SpinUntil(() => notices.Count(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)) == 2, 10000));
                Assert.EndsWith("; not dumped (only the first 1 of a start)", notices.Last(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)));
                Assert.Equal(2, watchdog.Hitches);
                Thread.Sleep(300);
                Assert.Single(dumps);
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame.Instance = null;
            }
        }

        /// <summary>
        /// Build 33 (issue #21): the host's default of no hitch dumps (diagnostics.hitchDumps 0): the HITCH snapshot and "hitch over"
        /// still come, no dump is started, and "hitch over" says so.
        /// </summary>
        [Fact]
        public void WithHitchDumpsOffAHitchGetsItsLinesAndNoDump()
        {
            var notices = new ConcurrentQueue<string>();
            var dumps = new ConcurrentQueue<int>();
            var game = new HitchGame9();
            HitchGame9.Instance = game;
            var watchdog = new GameThreadWatchdog(() => "server state", s => notices.Enqueue(s), null, 200, new[] { 5000 }, (tid, comm) => dumps.Enqueue(tid))
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchDumps = 0,
                HitchDump = (tid, comm) => dumps.Enqueue(-tid),
                HitchManagedDump = (tid, comm) => dumps.Enqueue(-tid),
                HitchManagedDumps = 0,
            };
            Assert.True(watchdog.Bind(typeof(HitchGame9)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Block(1200);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)), 10000),
                            string.Join("\n", notices));
                Assert.Single(notices, n => n.StartsWith("[watchdog] HITCH: ", StringComparison.Ordinal));
                Assert.EndsWith("(hitch 1 of this start); not dumped (hitch dumps are off)",
                                notices.Single(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)));
                Thread.Sleep(300);
                Assert.Empty(dumps);
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame9.Instance = null;
            }
        }

        /// <summary>
        /// Build 33 (issue #21): the probe's polls sample the game's last frame time (<c>GameApplication.time</c>) into a histogram
        /// that restarts at every match with one "frames:" line for the one that ended (before the first match included). Build
        /// 34: the matches are <see cref="MatchClock"/>'s (a GS World's, until the player leaves it), so a match's line comes when
        /// it ends, the last one's too, and the time after it has its own.
        /// </summary>
        [Fact]
        public void FrameTimesGetAHistogramPerMatch()
        {
            var notices = new ConcurrentQueue<string>();
            var game = new HitchGame8();
            HitchGame8.Instance = game;
            MatchClockFakes.GameApplication app = MatchClockFakes.Attached();
            // 9.5 ms: a 120 FPS frame a little late (dt jitters around 8.3 ms at a steady 120 FPS) is not counted as late.
            game.FrameSeconds = 0.0095;
            var watchdog = new GameThreadWatchdog(() => "server state", s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = GameThreadWatchdog.DefaultHitchMs,
                MatchPeriod = () => MatchClock.Period,
            };
            Assert.True(watchdog.Bind(typeof(HitchGame8)));
            game.Start();
            watchdog.Start();
            try
            {
                Func<int> frameLines = () => notices.Count(n => n.StartsWith("[watchdog] frames: ", StringComparison.Ordinal));
                Assert.True(SpinWait.SpinUntil(() => watchdog.FrameSamples >= 5, 10000));
                Assert.Contains("; frames so far: ", watchdog.Describe());
                MatchClockFakes.World gs = app.Add(true, "gs");
                Assert.True(SpinWait.SpinUntil(() => frameLines() == 1, 5000));
                string before = notices.Single(n => n.StartsWith("[watchdog] frames: ", StringComparison.Ordinal));
                Assert.StartsWith("[watchdog] frames: before the first match: ", before);
                Assert.Contains(" frame-time samples (the game's last frame, one per 100 ms poll): mean 9.5 ms, longest 9.5 ms; over 10.0 ms 0.0% (0), " +
                                "over 13.3 ms 0.0% (0), over 20.0 ms 0.0% (0), over 40.0 ms 0.0% (0); 0 hitches of 700 ms or more", before);
                Assert.EndsWith("; the next histogram starts now", before);

                // Match 1: 25 ms frames, then 50 ms ones; the line comes when the player leaves its GS World (no next match).
                // (The poll that wrote the line may sample one last 9.5 ms frame into match 1.)
                game.FrameSeconds = 0.025;
                Thread.Sleep(600);
                game.FrameSeconds = 0.050;
                Thread.Sleep(400);
                Assert.Contains("; frames in match 1: ", watchdog.Describe());
                gs.Server.Close();
                Assert.True(SpinWait.SpinUntil(() => frameLines() == 2, 5000));
                string first = notices.Last(n => n.StartsWith("[watchdog] frames: ", StringComparison.Ordinal));
                Assert.StartsWith("[watchdog] frames: match 1 (from the creation of its GS World until the player left it): ", first);
                Assert.Contains("longest 50.0 ms; over 10.0 ms ", first);
                var over20 = Regex.Match(first, @"over 20\.0 ms \d+\.\d% \((\d+)\)");
                Assert.True(over20.Success, first);
                Assert.True(int.Parse(over20.Groups[1].Value) >= 3, first);
                var over33 = Regex.Match(first, @"over 40\.0 ms (\d+\.\d)% \((\d+)\)");
                Assert.True(over33.Success, first);
                Assert.InRange(int.Parse(over33.Groups[2].Value), 1, 100);
                Assert.True(double.Parse(over33.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) < 100.0, first);

                // The menu after it, until the next match's GS World.
                game.FrameSeconds = 0.0095;
                Assert.True(SpinWait.SpinUntil(() => watchdog.Describe().Contains("; frames after match 1: "), 5000));
                app.Add(true, "gs");
                Assert.True(SpinWait.SpinUntil(() => frameLines() == 3, 5000));
                Assert.StartsWith("[watchdog] frames: after match 1 (until the next match's GS World): ",
                                  notices.Last(n => n.StartsWith("[watchdog] frames: ", StringComparison.Ordinal)));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame8.Instance = null;
                MatchClockFakes.Detach();
            }
        }

        /// <summary>
        /// Build 34 (issue #21): the device's thermal status and CPU frequencies are read by the watchdog thread only (bound at its
        /// start; never the game thread, never the test's thread), said once at the first read, shown fresh in each HITCH snapshot and
        /// per match period in the "frames:" line (the thermal status at the start, at the end and the highest; the CPU MHz).
        /// </summary>
        [Fact]
        public void TheDeviceIsReadByTheWatchdogThreadOnlyAndShownInTheHitchAndFramesLines()
        {
            var notices = new ConcurrentQueue<string>();
            var game = new HitchGame12();
            HitchGame12.Instance = game;
            MatchClockFakes.GameApplication app = MatchClockFakes.Attached();
            var thermal = new DeviceStateTests.FakeThermal { Statuses = { 1 }, Headrooms = { 0.62f } };
            DeviceStateTests.FakeSysfs fs = DeviceStateTests.PhoneWithCaps();
            var device = new DeviceMonitor(thermal, new CpuFreqReader(fs, CpuFreqReader.Root));
            var watchdog = new GameThreadWatchdog(() => "server state", s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                MatchPeriod = () => MatchClock.Period,
                Device = device,
            };
            Assert.True(watchdog.Bind(typeof(HitchGame12)));
            Assert.Null(device.GameThreadTid);
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] device: ", StringComparison.Ordinal)), 10000));
                Assert.Equal("[watchdog] device: thermal status from FakePowerManager (API 34), headroom (1.0: severe throttling) from getThermalHeadroom(0); " +
                             "CPU frequencies of 3 clusters (cpu 0-3, 4-6, 7; at most 1785/2496/3000 MHz) from cpufreq/policy*/scaling_cur_freq, their caps " +
                             "now from scaling_max_freq; the game thread's CPU from /proc/self/task/<tid>/stat (field 39); " +
                             "read every 5 s and at each hitch, by the watchdog thread only",
                             notices.Single(n => n.StartsWith("[watchdog] device: ", StringComparison.Ordinal)));
                Assert.True(SpinWait.SpinUntil(() => watchdog.FrameSamples >= 3, 10000));
                // Build 35: the watchdog gave the monitor the game thread's tid; its stat (synthetic) says cpu 7.
                Assert.NotNull(device.GameThreadTid);
                Assert.Equal(watchdog.GameTid, device.GameThreadTid());
                fs.Files["/proc/self/task/" + watchdog.GameTid + "/stat"] = DeviceStateTests.Stat(watchdog.GameTid, "Thread-31", 7);

                // The test's thread reads nothing (the status line only shows the cached reading).
                int reads = fs.Reads;
                Assert.False(device.Sample(Environment.TickCount + 60000, true));
                Assert.True(device.RefusedCalls >= 1);
                Assert.Equal(reads, fs.Reads);
                Assert.StartsWith("device: thermal light, headroom 0.62; cpu MHz 1785/2400/2995 of 1785/2496/3000, cap 1785/2496/3000; game thread on cpu ", device.Describe());

                // A hitch more than a second after the last reading: read again, as the hitch finds the phone.
                thermal.Statuses[0] = 2;
                fs.Files[CpuFreqReader.Root + "/cpufreq/policy7/scaling_cur_freq"] = "1209600\n";
                Thread.Sleep(1300);
                game.Block(1200);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)), 10000),
                            string.Join("\n", notices));
                string hitch = notices.Single(n => n.StartsWith("[watchdog] HITCH: ", StringComparison.Ordinal));
                // The headroom is read at most every 5 s: when older than the rest, its own age (build 35).
                Assert.Matches(@"\n  server: server state\n  device: thermal moderate, headroom 0\.62( \(read \d+\.\d s ago\))?; cpu MHz 1785/2400/1209 of " +
                               @"1785/2496/3000, cap 1785/2496/3000; game thread on cpu 7 \(cluster 7\) \(read ", hitch);

                // The period before the first match, then match 1: each "frames:" line has its device part.
                MatchClockFakes.World gs = app.Add(true, "gs");
                Func<string[]> frameLines = () => notices.Where(n => n.StartsWith("[watchdog] frames: ", StringComparison.Ordinal)).ToArray();
                Assert.True(SpinWait.SpinUntil(() => frameLines().Length == 1, 5000));
                string before = frameLines()[0];
                Assert.StartsWith("[watchdog] frames: before the first match: ", before);
                Assert.Contains("; 1 hitch of 400 ms or more; device: thermal light at the start, moderate at the end, highest moderate, headroom 0.62 at the end; " +
                                "cpu MHz mean 1785/2400/", before);
                Assert.Contains(", lowest 1785/2400/1209 of 1785/2496/3000, lowest cap 1785/2496/3000; the game thread's CPU per read: ", before);
                Assert.Matches(@" \(\d+ reads?\); the next histogram starts now$", before);
                thermal.Statuses[0] = 0;
                Thread.Sleep(1200);
                gs.Server.Close();
                Assert.True(SpinWait.SpinUntil(() => frameLines().Length == 2, 5000));
                Assert.Contains("; device: thermal moderate at the start, none at the end, highest moderate, headroom 0.62 at the end; cpu MHz mean ", frameLines()[1]);

                // Build 38: a status line's watchdog part has the readings since the previous status line; the other callers do not take it.
                Assert.DoesNotContain("cpu since the last status line", watchdog.Describe());
                Assert.Matches(@"; cpu since the last status line \(\d+ reads?\): MHz mean 1785/2400/\d+, lowest cap 1785/2496/3000, the game thread's CPU known in \d+ of \d+ reads?, on cluster 7 in \d+ of them",
                               watchdog.Describe(true));
                Assert.Contains("cpu since the last status line (", watchdog.Describe(true));

                // Every read of the device ran on the watchdog's thread.
                Assert.NotEmpty(thermal.Threads);
                Assert.Equal(new[] { "mcvs-watchdog" }, thermal.Threads.Distinct().ToArray());
                Assert.Equal(new[] { "mcvs-watchdog" }, fs.Threads.Distinct().ToArray());
                Assert.DoesNotContain(game.ThreadName, thermal.Threads);
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame12.Instance = null;
                MatchClockFakes.Detach();
            }
        }

        /// <summary>
        /// Build 34: the game thread has no managed name (the device's lines said '' and '?'); its native name is read once by the
        /// watchdog thread (never per normalize, never on the game thread) and used by the status line and the normalize lines, with
        /// one rendering ("'Thread-31'", or "(no name)"). Off (PC: Windows has no such name here), nothing changes.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AnUnnamedGameThreadGetsItsNativeNameOnce(bool native)
        {
            var notices = new ConcurrentQueue<string>();
            var game = new HitchGame11 { ThreadName = null };
            HitchGame11.Instance = game;
            var threads = new NamedThreads { Native = "Thread-31" };
            var watchdog = new GameThreadWatchdog(() => "server state", s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                Threads = threads,
                NativeThreadName = native,
            };
            Assert.True(watchdog.Bind(typeof(HitchGame11)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] game thread is tid ", StringComparison.Ordinal)), 10000));
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                string announced = notices.Single(n => n.StartsWith("[watchdog] game thread is tid ", StringComparison.Ordinal));
                if (native)
                {
                    Assert.EndsWith(" 'Thread-31' (its native name: the managed one is not set)", announced);
                    Assert.Contains(" 'Thread-31', last work item ", watchdog.Describe());
                    Assert.Equal("Thread-31", GameThreadWatchdog.GameThreadName);
                    Assert.Equal(1, threads.Reads);
                }
                else
                {
                    Assert.EndsWith(" (no name)", announced);
                    Assert.Contains(" (no name), last work item ", watchdog.Describe());
                    Assert.Null(GameThreadWatchdog.GameThreadName);
                    Assert.Equal(0, threads.Reads);
                }
                Assert.Equal("(no name)", GameThreadWatchdog.ThreadLabel(null));
                Assert.Equal("(no name)", GameThreadWatchdog.ThreadLabel(""));
                Assert.Equal("'x'", GameThreadWatchdog.ThreadLabel("x"));
                Assert.Equal(GameThreadWatchdog.ThreadLabel(null), GameDataHooks.ThreadLabel(null));
                Assert.Equal(GameThreadWatchdog.ThreadLabel("Thread-31"), GameDataHooks.ThreadLabel("Thread-31"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame11.Instance = null;
            }
        }

        /// <summary>
        /// Build 34 review: a HITCH snapshot reads the game thread's state and the busiest threads before it reads the device (a slow
        /// Binder call or sysfs read on a hot phone must not delay the one piece of evidence the snapshot exists for); the device
        /// line keeps its place under the server line.
        /// </summary>
        [Fact]
        public void AHitchReadsTheGameThreadBeforeTheDevice()
        {
            var notices = new ConcurrentQueue<string>();
            var events = new ConcurrentQueue<string>();
            var game = new HitchGame13();
            HitchGame13.Instance = game;
            var thermal = new OrderedThermal { Events = events };
            DeviceStateTests.FakeSysfs fs = DeviceStateTests.Phone();
            var device = new DeviceMonitor(thermal, new CpuFreqReader(fs, CpuFreqReader.Root));
            var watchdog = new GameThreadWatchdog(() => "server state", s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                Device = device,
                Threads = new OrderedThreads { Events = events },
            };
            Assert.True(watchdog.Bind(typeof(HitchGame13)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] device: ", StringComparison.Ordinal)), 10000));
                Assert.True(SpinWait.SpinUntil(() => watchdog.FrameSamples >= 3, 10000));
                Thread.Sleep(1300);
                while (events.TryDequeue(out _))
                {
                }
                game.Block(1200);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)), 10000),
                            string.Join("\n", notices));
                string hitch = notices.Single(n => n.StartsWith("[watchdog] HITCH: ", StringComparison.Ordinal));
                Assert.Contains("\n  server: server state\n  device: thermal light; cpu MHz ", hitch);
                Assert.Contains("\n  game thread ", hitch);
                string[] order = events.ToArray();
                int describe = Array.IndexOf(order, "describe"), busiest = Array.IndexOf(order, "busiest"), status = Array.IndexOf(order, "thermal");
                Assert.True(describe >= 0 && busiest > describe && status > busiest, string.Join(", ", order));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame13.Instance = null;
            }
        }

        /// <summary>
        /// Build 35 (the build-34 log ended 26 s after its last status line: 2 hitches, a save and a listener fault were in no
        /// counter): the watchdog calls <see cref="GameThreadWatchdog.Paused"/> once at the start of each pause of the game loop, on
        /// its own thread: the game going to the background (<c>Interrupted</c>, Android's onPause; <c>suspendUpdateInBackground</c>
        /// on PC) and a lease (the MCVS Encore page). Staying in the background calls it no more; coming back and going again does.
        /// </summary>
        [Fact]
        public void EachPauseOfTheGameLoopCallsPausedOnceOnTheWatchdogThread()
        {
            var notices = new ConcurrentQueue<string>();
            var paused = new ConcurrentQueue<string>();
            var threads = new ConcurrentQueue<string>();
            var game = new HitchGame14();
            HitchGame14.Instance = game;
            var watchdog = new GameThreadWatchdog(() => "server state", s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                Paused = why =>
                {
                    threads.Enqueue(Thread.CurrentThread.Name);
                    paused.Enqueue(why);
                },
            };
            Assert.True(watchdog.Bind(typeof(HitchGame14)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                Assert.Empty(paused);

                game.Interrupted = true;
                Assert.True(SpinWait.SpinUntil(() => paused.Count == 1, 5000));
                Thread.Sleep(600);   // six polls more in the background: no second call
                Assert.Equal(new[] { "the game went to the background" }, paused.ToArray());

                game.Interrupted = false;
                Thread.Sleep(400);   // back: the next pause calls again
                Assert.Single(paused);
                game.Interrupted = true;
                Assert.True(SpinWait.SpinUntil(() => paused.Count == 2, 5000));
                game.Interrupted = false;
                Thread.Sleep(400);

                // A lease (the settings page): one call however often it is renewed.
                watchdog.PauseFor(8000, "MCVS Encore page open");
                Assert.True(SpinWait.SpinUntil(() => paused.Count == 3, 5000));
                watchdog.PauseFor(8000, "MCVS Encore page open");
                Thread.Sleep(500);
                Assert.Equal(new[] { "the game went to the background", "the game went to the background", "paused: MCVS Encore page open" }, paused.ToArray());
                Assert.Equal(3, watchdog.Pauses);
                Assert.Equal(new[] { "mcvs-watchdog" }, threads.Distinct().ToArray());
                // Being in the background is no hitch.
                Assert.DoesNotContain(notices, n => n.StartsWith("[watchdog] HITCH: ", StringComparison.Ordinal));
                watchdog.PauseFor(0, null);
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame14.Instance = null;
            }
        }

        /// <summary>
        /// Build 35 (the build-33 and build-34 logs: the first HITCH snapshot of a start always had an empty list of busiest threads,
        /// as the snapshot had no CPU baseline): the watchdog takes one at its start and when the hitch probe is armed (a
        /// <see cref="IThreadSnapshot.Busiest"/> call for 0 lines), so the first snapshot's list covers the time since then.
        /// </summary>
        [Fact]
        public void TheBusiestThreadsGetABaselineAtTheStartAndWhenTheProbeIsArmed()
        {
            var notices = new ConcurrentQueue<string>();
            var calls = new ConcurrentQueue<int>();
            var game = new HitchGame15();
            HitchGame15.Instance = game;
            int armed = 0;
            var watchdog = new GameThreadWatchdog(() => "server state", s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchArmed = () => Volatile.Read(ref armed) != 0,
                Threads = new CountingThreads { Calls = calls },
            };
            Assert.True(watchdog.Bind(typeof(HitchGame15)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => calls.Count >= 1, 5000));
                Assert.Equal(new[] { 0 }, calls.ToArray());   // the start's baseline: no line asked for
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                Volatile.Write(ref armed, 1);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch probe armed:", StringComparison.Ordinal)), 5000));
                Assert.Equal(new[] { 0, 0 }, calls.ToArray());   // and the arming's
                game.Block(1200);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)), 10000),
                            string.Join("\n", notices));
                Assert.Equal(new[] { 0, 0, 12 }, calls.ToArray());   // the first snapshot: its lines since the arming
                Assert.Contains("\n  busiest:\n    1 'x' state R +5 ticks\n", notices.Single(n => n.StartsWith("[watchdog] HITCH: ", StringComparison.Ordinal)));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame15.Instance = null;
            }
        }

        /// <summary>
        /// Build 35: the Linux snapshot over /proc: a first call for 0 lines (the baseline) returns nothing and reads no thread's
        /// details; the next call lists the threads that used CPU since, as the first HITCH snapshot now does.
        /// </summary>
        [Fact]
        public void TheProcSnapshotsBaselineGivesTheNextCallItsBusiestThreads()
        {
            if (!System.IO.Directory.Exists("/proc/self/task")) return;   // Linux only (the tests' machine; Android)
            var snapshot = new ProcThreadSnapshot(null);
            int stop = 0;
            var started = new ManualResetEventSlim();
            var busy = new Thread(() =>
            {
                started.Set();
                double x = 0;
                while (Volatile.Read(ref stop) == 0) x += Math.Sqrt(x + 1);
                GC.KeepAlive(x);
            }) { IsBackground = true, Name = "busy" };
            busy.Start();
            Assert.True(started.Wait(10000));
            try
            {
                Assert.Empty(snapshot.Busiest(0, 0));   // the baseline: no line, whatever ran before
                Thread.Sleep(500);                       // the busy thread runs on: tens of clock ticks
                var lines = snapshot.Busiest(0, 12);
                Assert.NotEmpty(lines);
                Assert.Matches(@"^\d+ '.*' state \S+ \+\d+ ticks$", lines[0]);
            }
            finally
            {
                Volatile.Write(ref stop, 1);
                busy.Join(10000);
            }
        }

        [Fact]
        public void WithoutHitchMsTheSameBlockLeavesNoLine()
        {
            var lines = new ConcurrentQueue<string>();
            var game = new HitchGame2();
            HitchGame2.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => lines.Enqueue(s), null, 200, new[] { 5000 }, null) { Notice = s => lines.Enqueue(s) };
            Assert.True(watchdog.Bind(typeof(HitchGame2)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Block(1500);
                int beats = watchdog.Beats;
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= beats + 3, 10000));
                Assert.DoesNotContain(lines, l => l.Contains("HITCH") || l.Contains("hitch"));
                Assert.Equal(0, watchdog.Hitches);
                Assert.DoesNotContain("hitches", watchdog.Describe());
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame2.Instance = null;
            }
        }

        /// <summary>
        /// Review finding (build 30): the probe watched the once-a-second beat, so a 0.9 s block (the match start) was seen only when
        /// the beat happened to be posted in its first 0.2 s, about one block in twelve. With the host's own settings (beat every
        /// 1000 ms, HitchMs 700) a 1 s block is now seen whatever its phase, and the snapshot is taken while the game thread is
        /// still blocked.
        /// </summary>
        [Fact]
        public void WithTheHostsSettingsEveryOneSecondBlockIsSeenWhileItLasts()
        {
            var notices = new ConcurrentQueue<string>();
            var reports = new ConcurrentQueue<string>();
            var duringBlock = new ConcurrentQueue<bool>();
            var game = new HitchGame3();
            HitchGame3.Instance = game;
            // The snapshot's first read (the server state) says whether the game thread was still blocked when it was taken.
            var watchdog = new GameThreadWatchdog(() =>
                {
                    duringBlock.Enqueue(game.Blocked);
                    return "server state";
                }, s => reports.Enqueue(s), null, 1000, null, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = GameThreadWatchdog.DefaultHitchMs,
                HitchSnapshots = 100,
            };
            Assert.True(watchdog.Bind(typeof(HitchGame3)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 1, 10000));
                // Seven phases against the beat (posted once a second) and against the 100 ms poll.
                int[] phases = { 0, 140, 290, 430, 570, 710, 860 };
                for (int i = 0; i < phases.Length; i++)
                {
                    Thread.Sleep(300 + phases[i]);
                    game.Block(1000);
                    Assert.True(SpinWait.SpinUntil(() => notices.Count(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)) == i + 1, 5000),
                                "phase " + phases[i] + " ms: notices:\n" + string.Join("\n", notices) + "\nreports:\n" + string.Join("\n", reports));
                    Assert.Equal(i + 1, notices.Count(n => n.StartsWith("[watchdog] HITCH:", StringComparison.Ordinal)));
                }
                Assert.Equal(phases.Length, watchdog.Hitches);
                Assert.Equal(phases.Length, duringBlock.Count);
                Assert.All(duringBlock, b => Assert.True(b, "a HITCH snapshot was taken after the block had ended"));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame3.Instance = null;
            }
        }

        /// <summary>
        /// Review finding (build 30): the loading blocks of a start used up the two dumps (and WARN lines, and files in Downloads)
        /// before the match. Before <see cref="GameThreadWatchdog.HitchArmed"/> a hitch is only counted; after it, the snapshot and
        /// the hitch's own dump (<see cref="GameThreadWatchdog.HitchDump"/>), never the stall's thread dump.
        /// </summary>
        [Fact]
        public void HitchesBeforeArmingAreOnlyCountedAndAHitchUsesItsOwnDump()
        {
            var notices = new ConcurrentQueue<string>();
            var stallDumps = new ConcurrentQueue<int>();
            var hitchDumps = new ConcurrentQueue<int>();
            bool armed = false;
            var game = new HitchGame4();
            HitchGame4.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, (tid, comm) => stallDumps.Enqueue(tid))
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchArmed = () => Volatile.Read(ref armed),
                HitchDump = (tid, comm) => hitchDumps.Enqueue(tid),
            };
            Assert.True(watchdog.Bind(typeof(HitchGame4)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Block(1000);
                Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == 1, 5000));
                Assert.True(SpinWait.SpinUntil(() => !game.Blocked, 5000));
                Thread.Sleep(300);
                Assert.DoesNotContain(notices, n => n.Contains("HITCH") || n.Contains("hitch over"));
                Assert.Empty(hitchDumps);
                Assert.Contains("1 hitch of 400 ms or more (1 before the probe was armed; longest ", watchdog.Describe());

                Volatile.Write(ref armed, true);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch probe armed: 1 hitch of 400 ms or more before", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                game.Block(1000);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch over:", StringComparison.Ordinal)), 5000), string.Join("\n", notices));
                Assert.Single(notices, n => n.StartsWith("[watchdog] HITCH:", StringComparison.Ordinal));
                Assert.Contains(notices, n => n.Contains("(hitch 1 of this start)"));
                Assert.True(SpinWait.SpinUntil(() => hitchDumps.Count == 1, 5000));
                Assert.Empty(stallDumps);
                Assert.Equal(2, watchdog.Hitches);
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame4.Instance = null;
            }
        }

        /// <summary>
        /// Android: in the background the native loop stops calling UpdateWorlds (the frame clock stands) and only
        /// <c>GameApplication.Interrupted</c> says so; that is not a hitch.
        /// </summary>
        [Fact]
        public void TheFrameClockStandingInTheBackgroundIsNoHitch()
        {
            var notices = new ConcurrentQueue<string>();
            var game = new HitchGame5();
            HitchGame5.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
            };
            Assert.True(watchdog.Bind(typeof(HitchGame5)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Interrupted = true;
                Thread.Sleep(1500);
                game.Interrupted = false;
                Thread.Sleep(500);
                Assert.Equal(0, watchdog.Hitches);
                Assert.DoesNotContain(notices, n => n.Contains("HITCH"));

                // The same watchdog still sees a real block afterwards.
                game.Block(1000);
                Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == 1, 5000), string.Join("\n", notices));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame5.Instance = null;
            }
        }

        /// <summary>
        /// Build 37 (the owner's build-36 log: "STALL: no game-thread work item ran for 5028 ms" while the game was in the
        /// background): on Android only <c>Interrupted</c> is set (suspendUpdateInBackground stays false), and the game thread runs no
        /// work item there. That is no STALL; the return is one notice with how long it was away, and a real block afterwards
        /// is still a STALL.
        /// </summary>
        [Fact]
        public void TheBackgroundOnAndroidIsNoStallAndTheReturnIsNoted()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new BackgroundGame();
            BackgroundGame.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
            };
            Assert.True(watchdog.Bind(typeof(BackgroundGame)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                game.Interrupted = true;
                Thread.Sleep(1500);   // nearly 4 times the stall threshold, no work item ran
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
                game.Interrupted = false;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
                Assert.Single(notices, n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal));

                game.Block(1200);
                Assert.True(SpinWait.SpinUntil(() => reports.Any(r => r.Contains("STALL")), 5000), string.Join("\n", reports));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                BackgroundGame.Instance = null;
            }
        }

        /// <summary>
        /// Build 38 (the build-37 report's blind spot): the game goes to the background while the page's lease is on and is still
        /// there when the lease ends. The end of the lease says so, and the return gets its "back from the background" line, with
        /// no STALL.
        /// </summary>
        [Fact]
        public void ABackgroundThatBeganDuringTheLeaseIsStillNotedAtTheReturn()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseBackgroundGame();
            LeaseBackgroundGame.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
            };
            Assert.True(watchdog.Bind(typeof(LeaseBackgroundGame)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                watchdog.PauseFor(8000, "MCVS Encore page open");
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)), 5000));
                game.Interrupted = true;
                Thread.Sleep(400);
                watchdog.PauseFor(0, null);   // the page closed while the game was in the background
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game went to the background during the page's pause ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Assert.Contains(notices, n => n.EndsWith(" s ago and is still there now that the pause ended", StringComparison.Ordinal));
                Thread.Sleep(1000);   // still in the background: no STALL
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
                game.Interrupted = false;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Assert.Single(notices, n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseBackgroundGame.Instance = null;
            }
        }

        /// <summary>
        /// Build 38 review: Android pauses the game's activity while the in-game browser covers it (Interrupted is true for the whole
        /// page and a moment after it closes; a save-now ends the lease before the activity resumes). An ordinary page session
        /// writes no background line.
        /// </summary>
        [Fact]
        public void TheInGameBrowsersOwnPauseIsNotABackground()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var paused = new ConcurrentQueue<string>();
            var game = new LeaseBackgroundGame3();
            LeaseBackgroundGame3.Instance = game;
            bool browser = false;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
                Paused = s => paused.Enqueue(s),
                BrowserOpen = () => Volatile.Read(ref browser),
                LeaseGraceMs = 800,
            };
            Assert.True(watchdog.Bind(typeof(LeaseBackgroundGame3)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                Volatile.Write(ref browser, true);
                watchdog.PauseFor(8000, "MCVS Encore page open");
                game.Interrupted = true;   // the browser covers the game's activity
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)), 5000));
                Thread.Sleep(400);
                // Save now: the lease ends while the browser is still open and the activity has not resumed yet.
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n == "[watchdog] resumed"), 5000));
                Thread.Sleep(200);
                Volatile.Write(ref browser, false);
                Thread.Sleep(200);
                game.Interrupted = false;   // the activity resumed within the grace
                Thread.Sleep(1200);
                Assert.DoesNotContain(notices, n => n.Contains("background"));
                Assert.Equal(new[] { "paused: MCVS Encore page open" }, paused.ToArray());
                Assert.True(!reports.Any(r => r.Contains("STALL")), string.Join("\n", reports) + "\n--\n" + string.Join("\n", notices));
                game.Block(1200);
                Assert.True(SpinWait.SpinUntil(() => reports.Any(r => r.Contains("STALL")), 5000), string.Join("\n", reports));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseBackgroundGame3.Instance = null;
            }
        }

        /// <summary>
        /// Build 38 review: Home while the in-game browser was open. The lease ends with the game still in the background; once that
        /// lasts past the grace it is a background since the lease ended (one line, the pause's status call), and the return gets
        /// its "back from the background" line, with no STALL.
        /// </summary>
        [Fact]
        public void ABackgroundStillThereAfterTheGraceIsNotedSinceTheLeaseEnded()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var paused = new ConcurrentQueue<string>();
            var game = new LeaseBackgroundGame4();
            LeaseBackgroundGame4.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
                Paused = s => paused.Enqueue(s),
                BrowserOpen = () => true,
                LeaseGraceMs = 600,
            };
            Assert.True(watchdog.Bind(typeof(LeaseBackgroundGame4)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                watchdog.PauseFor(8000, "MCVS Encore page open");
                game.Interrupted = true;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)), 5000));
                Thread.Sleep(300);
                watchdog.PauseFor(0, null);   // the lease ran out while the app was in the background
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game is still in the background ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Assert.Contains(notices, n => n.EndsWith(" s after the page's pause ended (it went there while the page was open, or its activity did not resume)", StringComparison.Ordinal));
                Assert.DoesNotContain(notices, n => n.Contains("during the page's pause"));
                Assert.Equal(new[] { "paused: MCVS Encore page open", "the game went to the background" }, paused.ToArray());
                Thread.Sleep(800);
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
                game.Interrupted = false;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Assert.Single(notices, n => n.StartsWith("[watchdog] the game is still in the background ", StringComparison.Ordinal));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseBackgroundGame4.Instance = null;
            }
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.2): a background still there after one lease (noted since that lease ended) and
        /// a new page pause that begins in it; the game comes back during the new pause. One line at its end, from the background's
        /// real start, and no "back from the background after N s" from the old start right after it.
        /// </summary>
        [Fact]
        public void ABackgroundThatANewPauseBeganInIsOneLineAtItsEnd()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseBackgroundGame5();
            LeaseBackgroundGame5.Instance = game;
            bool browser = true;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
                BrowserOpen = () => Volatile.Read(ref browser),
                LeaseGraceMs = 300,
            };
            Assert.True(watchdog.Bind(typeof(LeaseBackgroundGame5)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                watchdog.PauseFor(8000, "MCVS Encore page open");
                game.Interrupted = true;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)), 5000));
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game is still in the background ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Thread.Sleep(600);
                // The page opens again while the game is in the background; the browser closes and the game comes back in the pause.
                watchdog.PauseFor(8000, "MCVS Encore page open");
                Assert.True(SpinWait.SpinUntil(() => notices.Count(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)) == 2, 5000));
                Volatile.Write(ref browser, false);
                Thread.Sleep(200);
                game.Interrupted = false;
                Thread.Sleep(300);
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game was in the background for ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                string line = notices.Single(n => n.StartsWith("[watchdog] the game was in the background for ", StringComparison.Ordinal));
                var m = Regex.Match(line, @"^\[watchdog\] the game was in the background for (\d+\.\d) s, from (\d+\.\d) s before the page's pause began \(1 time; back before the pause ended\)$");
                Assert.True(m.Success, line);
                double total = double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                double before = double.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(before >= 0.5 && total > before, line);
                Thread.Sleep(500);
                Assert.DoesNotContain(notices, n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseBackgroundGame5.Instance = null;
            }
        }

        /// <summary>
        /// Build 40 review: a background carried into a page pause that ends behind the open in-game browser gets no "still there" at
        /// once (the flag is the browser's own pause): the line waits for the grace; the game back within it is one line with an upper
        /// bound, and no "back from the background" after it.
        /// </summary>
        [Fact]
        public void ACarriedBackgroundBehindTheOpenBrowserWaitsForTheGrace()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseBackgroundGame6();
            LeaseBackgroundGame6.Instance = game;
            bool browser = true;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
                BrowserOpen = () => Volatile.Read(ref browser),
                LeaseGraceMs = 600,
            };
            Assert.True(watchdog.Bind(typeof(LeaseBackgroundGame6)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                // A background noted after one lease (as in the 6.2 test), then a new pause that begins in it.
                watchdog.PauseFor(8000, "MCVS Encore page open");
                game.Interrupted = true;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)), 5000));
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game is still in the background ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                watchdog.PauseFor(8000, "MCVS Encore page open");
                Assert.True(SpinWait.SpinUntil(() => notices.Count(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)) == 2, 5000));
                Thread.Sleep(200);
                // The pause ends with the browser still open and the flag still set (the browser's own pause): no line yet.
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Count(n => n.StartsWith("[watchdog] resumed", StringComparison.Ordinal)) == 2, 5000));
                Thread.Sleep(150);
                Assert.DoesNotContain(notices, n => n.Contains("is still there"));
                // The browser closes and the activity resumes within the grace: one line, no return line.
                Volatile.Write(ref browser, false);
                game.Interrupted = false;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game was in the background from ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                string line = notices.Single(n => n.StartsWith("[watchdog] the game was in the background from ", StringComparison.Ordinal));
                Assert.Matches(new Regex(@"^\[watchdog\] the game was in the background from \d+\.\d s before the page's pause began until at most \d+\.\d s after it " +
                                         @"ended \(at most \d+\.\d s; the in-game browser was open or the game's activity resumed after the pause, so its return was not seen\)$"), line);
                Thread.Sleep(500);
                Assert.DoesNotContain(notices, n => n.Contains("is still there") || n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal) ||
                                                    n.StartsWith("[watchdog] the game was in the background for ", StringComparison.Ordinal));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseBackgroundGame6.Instance = null;
            }
        }

        /// <summary>
        /// Build 40 review: a carried background still set when the pause ended (browser closed) waits for the grace too; still set
        /// after it: one "still there" line from its real start, then "back from the background after N s" at the return.
        /// </summary>
        [Fact]
        public void ACarriedBackgroundStillThereAfterTheGraceIsOneLineFromItsStart()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseBackgroundGame7();
            LeaseBackgroundGame7.Instance = game;
            bool browser = true;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
                BrowserOpen = () => Volatile.Read(ref browser),
                LeaseGraceMs = 300,
            };
            Assert.True(watchdog.Bind(typeof(LeaseBackgroundGame7)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                watchdog.PauseFor(8000, "MCVS Encore page open");
                game.Interrupted = true;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)), 5000));
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game is still in the background ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Thread.Sleep(400);
                Volatile.Write(ref browser, false);
                watchdog.PauseFor(8000, "MCVS Encore page open");
                Assert.True(SpinWait.SpinUntil(() => notices.Count(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)) == 2, 5000));
                Thread.Sleep(200);
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.Contains("is still there")), 5000), string.Join("\n", notices));
                string line = notices.Single(n => n.Contains("is still there"));
                var m = Regex.Match(line, @"^\[watchdog\] the game went to the background (\d+\.\d) s before the page's pause began \((\d+\.\d) s ago\) and is still there " +
                                          @"(\d+\.\d) s after the pause ended$");
                Assert.True(m.Success, line);
                Assert.True(double.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture) >= 0.3, line);
                double ago = double.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                game.Interrupted = false;
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                string back = notices.Single(n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal));
                double after = double.Parse(Regex.Match(back, @"after (\d+\.\d) s").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(after >= ago, back + " / " + line);   // from the background's real start
                Assert.DoesNotContain(notices, n => n.StartsWith("[watchdog] the game is still in the background ", StringComparison.Ordinal) &&
                                                    n != notices.First(x => x.StartsWith("[watchdog] the game is still in the background ", StringComparison.Ordinal)));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseBackgroundGame7.Instance = null;
            }
        }

        /// <summary>Build 38: a background that began and ended within the lease is one line at the lease's end; no return line.</summary>
        [Fact]
        public void ABackgroundWithinTheLeaseIsOneLineAtItsEnd()
        {
            var reports = new ConcurrentQueue<string>();
            var notices = new ConcurrentQueue<string>();
            var game = new LeaseBackgroundGame2();
            LeaseBackgroundGame2.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => reports.Enqueue(s), null, 50, new[] { 400 }, null)
            {
                Notice = s => notices.Enqueue(s),
            };
            Assert.True(watchdog.Bind(typeof(LeaseBackgroundGame2)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                watchdog.PauseFor(8000, "MCVS Encore page open");
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] paused:", StringComparison.Ordinal)), 5000));
                game.Interrupted = true;
                Thread.Sleep(400);
                game.Interrupted = false;
                Thread.Sleep(300);
                watchdog.PauseFor(0, null);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] the game was in the background for ", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                Assert.Contains(notices, n => n.EndsWith(" s during the page's pause (1 time; back before the pause ended)", StringComparison.Ordinal));
                Thread.Sleep(500);
                Assert.DoesNotContain(notices, n => n.StartsWith("[watchdog] back from the background after ", StringComparison.Ordinal));
                Assert.DoesNotContain(notices, n => n.Contains("is still there"));
                Assert.DoesNotContain(reports, r => r.Contains("STALL"));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                LeaseBackgroundGame2.Instance = null;
            }
        }

        /// <summary>
        /// Build 32 (the owner's build-31 log had one managed dump for 14 hitches, and no times for the boot's hitches): before
        /// arming each hitch gets one line when it ends (up to <see cref="GameThreadWatchdog.EarlyHitchLines"/>); after arming the
        /// first <see cref="GameThreadWatchdog.HitchManagedDumps"/> hitches, at least <see cref="GameThreadWatchdog.HitchManagedDumpSpacingMs"/>
        /// apart, start the managed dump instead of the native one, then the native one as before.
        /// </summary>
        [Fact]
        public void EarlyHitchesGetALineAndTheFirstArmedOnesAManagedDump()
        {
            var notices = new ConcurrentQueue<string>();
            var nativeDumps = new ConcurrentQueue<int>();
            var managedDumps = new ConcurrentQueue<int>();
            bool armed = false;
            var game = new HitchGame6();
            HitchGame6.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchArmed = () => Volatile.Read(ref armed),
                HitchDumps = 5,
                HitchDump = (tid, comm) => nativeDumps.Enqueue(tid),
                HitchManagedDumps = 2,
                HitchManagedDumpSpacingMs = 0,
                HitchManagedDump = (tid, comm) => managedDumps.Enqueue(tid),
                EarlyHitchLines = 1,
            };
            Assert.True(watchdog.Bind(typeof(HitchGame6)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                for (int i = 1; i <= 2; i++)
                {
                    game.Block(1000);
                    Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == i, 5000));
                    Assert.True(SpinWait.SpinUntil(() => !game.Blocked, 5000));
                    Thread.Sleep(400);
                }
                // One line for the first early hitch (EarlyHitchLines 1), none for the second; no snapshot, no dump.
                Assert.Single(notices, n => n.StartsWith("[watchdog] hitch before the probe was armed: the frame clock stood about ", StringComparison.Ordinal));
                Assert.Contains(notices, n => n.Contains("(early hitch 1; no snapshot)"));
                Assert.DoesNotContain(notices, n => n.Contains("HITCH:"));
                Assert.Empty(nativeDumps);
                Assert.Empty(managedDumps);
                // Build 40 (report 6.4): the status line counts the early hitch line the limit left out.
                Assert.Contains(" hitches of 400 ms or more (2 before the probe was armed (1 line of them not written: at most 1 per start); longest ", watchdog.Describe());

                Volatile.Write(ref armed, true);
                Assert.True(SpinWait.SpinUntil(() => notices.Any(n => n.StartsWith("[watchdog] hitch probe armed: 2 hitches", StringComparison.Ordinal)), 5000),
                            string.Join("\n", notices));
                for (int i = 1; i <= 3; i++)
                {
                    game.Block(1000);
                    Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == 2 + i, 5000), string.Join("\n", notices));
                    Assert.True(SpinWait.SpinUntil(() => !game.Blocked, 5000));
                    Thread.Sleep(400);
                }
                Assert.True(SpinWait.SpinUntil(() => managedDumps.Count == 2 && nativeDumps.Count == 1, 5000),
                            managedDumps.Count + " managed, " + nativeDumps.Count + " native");
                Assert.Contains(notices, n => n.StartsWith("[watchdog] hitch 1: a managed thread dump (1 of at most 2 per start), off the game thread", StringComparison.Ordinal));
                Assert.Contains(notices, n => n.StartsWith("[watchdog] hitch 2: a managed thread dump (2 of at most 2 per start)", StringComparison.Ordinal));
                Assert.Single(notices, n => n.StartsWith("[watchdog] hitch before the probe was armed", StringComparison.Ordinal));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame6.Instance = null;
            }
        }

        /// <summary>
        /// Build 32 review: the spacing of the managed hitch dumps. A hitch that starts within
        /// <see cref="GameThreadWatchdog.HitchManagedDumpSpacingMs"/> of the last managed dump gets the native dump instead (one
        /// of <see cref="GameThreadWatchdog.HitchDumps"/>); a later one gets the next managed dump.
        /// </summary>
        [Fact]
        public void AHitchSoonAfterAManagedDumpGetsTheNativeOneAndALaterOneTheNextManagedOne()
        {
            var notices = new ConcurrentQueue<string>();
            var nativeDumps = new ConcurrentQueue<int>();
            var managedDumps = new ConcurrentQueue<int>();
            var game = new HitchGame7();
            HitchGame7.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchDumps = 5,
                HitchDump = (tid, comm) => nativeDumps.Enqueue(tid),
                HitchManagedDumps = 3,
                HitchManagedDumpSpacingMs = 4000,
                HitchManagedDump = (tid, comm) => managedDumps.Enqueue(tid),
            };
            Assert.True(watchdog.Bind(typeof(HitchGame7)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                // Hitch 1: managed. Hitch 2 starts about 1.8 s later: within the 4 s, so the native dump.
                for (int i = 1; i <= 2; i++)
                {
                    game.Block(1000);
                    Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == i, 5000), string.Join("\n", notices));
                    Assert.True(SpinWait.SpinUntil(() => !game.Blocked, 5000));
                    Thread.Sleep(400);
                }
                Assert.True(SpinWait.SpinUntil(() => managedDumps.Count == 1 && nativeDumps.Count == 1, 5000),
                            managedDumps.Count + " managed, " + nativeDumps.Count + " native");
                Assert.Single(notices, n => n.Contains(": a managed thread dump ("));
                // Hitch 3 starts more than 4 s after hitch 1: the second managed dump.
                Thread.Sleep(2500);
                game.Block(1000);
                Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == 3, 5000), string.Join("\n", notices));
                Assert.True(SpinWait.SpinUntil(() => managedDumps.Count == 2, 5000), managedDumps.Count + " managed, " + nativeDumps.Count + " native");
                Assert.Single(nativeDumps);
                Assert.Contains(notices, n => n.StartsWith("[watchdog] hitch 3: a managed thread dump (2 of at most 3 per start)", StringComparison.Ordinal));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame7.Instance = null;
            }
        }

        /// <summary>
        /// Build 33 review: with both kinds of hitch dump on (the host sets <see cref="GameThreadWatchdog.HitchDumps"/> and
        /// <see cref="GameThreadWatchdog.HitchManagedDumps"/> to the same N), only the first N hitches of a start get a dump, managed
        /// and native counted together. Before the fix a hitch after the first N, far enough from the last managed dump, still took
        /// one of the managed dumps the closer hitches had left (up to 2N - 1 dumped hitches).
        /// </summary>
        [Fact]
        public void OnlyTheFirstHitchesGetADumpWhateverItsKind()
        {
            var notices = new ConcurrentQueue<string>();
            var nativeDumps = new ConcurrentQueue<int>();
            var managedDumps = new ConcurrentQueue<int>();
            var game = new HitchGame10();
            HitchGame10.Instance = game;
            var watchdog = new GameThreadWatchdog(null, s => notices.Enqueue(s), null, 200, new[] { 5000 }, null)
            {
                Notice = s => notices.Enqueue(s),
                HitchMs = 400,
                HitchDumps = 2,
                HitchDump = (tid, comm) => nativeDumps.Enqueue(tid),
                HitchManagedDumps = 2,
                HitchManagedDumpSpacingMs = 2500,
                HitchManagedDump = (tid, comm) => managedDumps.Enqueue(tid),
            };
            Assert.True(watchdog.Bind(typeof(HitchGame10)));
            game.Start();
            watchdog.Start();
            try
            {
                Assert.True(SpinWait.SpinUntil(() => watchdog.Beats >= 3, 10000));
                // Hitch 1: managed. Hitch 2, about 1.5 s later (within the 2.5 s): native.
                for (int i = 1; i <= 2; i++)
                {
                    game.Block(1000);
                    Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == i, 5000), string.Join("\n", notices));
                    Assert.True(SpinWait.SpinUntil(() => !game.Blocked, 5000));
                    Thread.Sleep(400);
                }
                Assert.True(SpinWait.SpinUntil(() => managedDumps.Count == 1 && nativeDumps.Count == 1, 5000),
                            managedDumps.Count + " managed, " + nativeDumps.Count + " native");
                // Hitch 3, well over 2.5 s after the managed dump: the second managed dump is left, but this is the third hitch.
                Thread.Sleep(1500);
                game.Block(1000);
                Assert.True(SpinWait.SpinUntil(() => watchdog.Hitches == 3, 5000), string.Join("\n", notices));
                Assert.True(SpinWait.SpinUntil(() => !game.Blocked, 5000));
                Assert.True(SpinWait.SpinUntil(() => notices.Count(n => n.StartsWith("[watchdog] hitch over: ", StringComparison.Ordinal)) == 3, 5000),
                            string.Join("\n", notices));
                Thread.Sleep(300);
                Assert.Single(managedDumps);
                Assert.Single(nativeDumps);
                Assert.Contains(notices, n => n.StartsWith("[watchdog] hitch over: ", StringComparison.Ordinal) &&
                                              n.EndsWith("(hitch 3 of this start); not dumped (only the first 2 of a start)", StringComparison.Ordinal));
            }
            finally
            {
                watchdog.Stop();
                game.Stop();
                HitchGame10.Instance = null;
            }
        }

        /// <summary>A "game thread" that drains the context every 16 ms and can be blocked for a while.</summary>
        internal class GameLoop
        {
            private readonly ConcurrentQueue<(SendOrPostCallback, object)> queue = new ConcurrentQueue<(SendOrPostCallback, object)>();
            private volatile bool stopped;
            private volatile bool blocked;
            private int blockMs;

            /// <summary>Like <c>GameApplication.totalTime</c>: advanced every frame (the watchdog reads it by reflection).</summary>
            internal double totalTime;

            /// <summary>Like <c>GameApplication.time</c>: the last frame's dt in seconds (build 33's frame-time samples read it).</summary>
            internal double time;

            /// <summary>The dt each frame reports (the loop itself still sleeps 16 ms).</summary>
            public double FrameSeconds = 0.016;

            /// <summary>The fake game thread's managed id.</summary>
            public int ThreadId;

            /// <summary>The fake game thread's managed name (null: none, as the real game thread's).</summary>
            public string ThreadName = "fake-game";

            /// <summary>Like <c>GameApplication.Interrupted</c>: true in the background, where no frame runs.</summary>
            public bool Interrupted { get; set; }

            public bool Blocked { get { return blocked; } }

            public GameLoop()
            {
                Context = new LoopContext(this);
            }

            public SynchronizationContext Context { get; }

            public void Start()
            {
                new Thread(() =>
                {
                    ThreadId = Environment.CurrentManagedThreadId;
                    while (!stopped)
                    {
                        int block = Interlocked.Exchange(ref blockMs, 0);
                        if (block > 0)
                        {
                            blocked = true;
                            Thread.Sleep(block);
                            blocked = false;
                        }
                        if (Interrupted)
                        {
                            Thread.Sleep(16);
                            continue;
                        }
                        Volatile.Write(ref time, FrameSeconds);
                        Volatile.Write(ref totalTime, totalTime + 0.016);
                        while (queue.TryDequeue(out var item)) item.Item1(item.Item2);
                        Thread.Sleep(16);
                    }
                }) { IsBackground = true, Name = ThreadName }.Start();
            }

            public void Block(int ms)
            {
                Interlocked.Exchange(ref blockMs, ms);
            }

            public void Stop()
            {
                stopped = true;
            }

            private sealed class LoopContext : SynchronizationContext
            {
                private readonly GameLoop loop;

                public LoopContext(GameLoop loop)
                {
                    this.loop = loop;
                }

                public override void Post(SendOrPostCallback d, object state)
                {
                    loop.queue.Enqueue((d, state));
                }
            }
        }

        private sealed class HitchGame : GameLoop
        {
            public static HitchGame Instance { get; set; }
        }

        private sealed class HitchGame2 : GameLoop
        {
            public static HitchGame2 Instance { get; set; }
        }

        private sealed class HitchGame3 : GameLoop
        {
            public static HitchGame3 Instance { get; set; }
        }

        private sealed class HitchGame4 : GameLoop
        {
            public static HitchGame4 Instance { get; set; }
        }

        private sealed class HitchGame5 : GameLoop
        {
            public static HitchGame5 Instance { get; set; }
        }

        private sealed class BackgroundGame : GameLoop
        {
            public static BackgroundGame Instance { get; set; }
        }

        private sealed class HitchGame6 : GameLoop
        {
            public static HitchGame6 Instance { get; set; }
        }

        private sealed class HitchGame7 : GameLoop
        {
            public static HitchGame7 Instance { get; set; }
        }

        private sealed class HitchGame8 : GameLoop
        {
            public static HitchGame8 Instance { get; set; }
        }

        private sealed class HitchGame9 : GameLoop
        {
            public static HitchGame9 Instance { get; set; }
        }

        private sealed class HitchGame10 : GameLoop
        {
            public static HitchGame10 Instance { get; set; }
        }

        private sealed class HitchGame11 : GameLoop
        {
            public static HitchGame11 Instance { get; set; }
        }

        private sealed class HitchGame12 : GameLoop
        {
            public static HitchGame12 Instance { get; set; }
        }

        private sealed class HitchGame13 : GameLoop
        {
            public static HitchGame13 Instance { get; set; }
        }

        private sealed class HitchGame14 : GameLoop
        {
            public static HitchGame14 Instance { get; set; }
        }

        private sealed class LeaseBackgroundGame : GameLoop
        {
            public static LeaseBackgroundGame Instance { get; set; }
        }

        private sealed class LeaseBackgroundGame2 : GameLoop
        {
            public static LeaseBackgroundGame2 Instance { get; set; }
        }

        private sealed class LeaseBackgroundGame3 : GameLoop
        {
            public static LeaseBackgroundGame3 Instance { get; set; }
        }

        private sealed class LeaseBackgroundGame4 : GameLoop
        {
            public static LeaseBackgroundGame4 Instance { get; set; }
        }

        private sealed class LeaseBackgroundGame5 : GameLoop
        {
            public static LeaseBackgroundGame5 Instance { get; set; }
        }

        private sealed class LeaseBackgroundGame6 : GameLoop
        {
            public static LeaseBackgroundGame6 Instance { get; set; }
        }

        private sealed class LeaseBackgroundGame7 : GameLoop
        {
            public static LeaseBackgroundGame7 Instance { get; set; }
        }

        private sealed class HitchGame15 : GameLoop
        {
            public static HitchGame15 Instance { get; set; }
        }

        /// <summary>Build 35: records the lines each <see cref="IThreadSnapshot.Busiest"/> call asks for (0: the baseline).</summary>
        private sealed class CountingThreads : IThreadSnapshot
        {
            public ConcurrentQueue<int> Calls;

            public string Name(int tid)
            {
                return "x";
            }

            public string Describe(int tid)
            {
                return "'x' state R";
            }

            public string BusiestTitle { get { return "busiest"; } }

            public string Source { get { return "fake"; } }

            public System.Collections.Generic.List<string> Busiest(int gameTid, int max)
            {
                Calls.Enqueue(max);
                var lines = new System.Collections.Generic.List<string>();
                if (max > 0) lines.Add("1 'x' state R +5 ticks");
                return lines;
            }
        }

        /// <summary>A thermal source that says when it is read, in one queue with <see cref="OrderedThreads"/>.</summary>
        private sealed class OrderedThermal : IThermalSource
        {
            public ConcurrentQueue<string> Events;

            public string Name { get { return "FakePowerManager (API 34)"; } }

            public bool HasHeadroom { get { return false; } }

            public string Open()
            {
                return null;
            }

            public int Status()
            {
                Events.Enqueue("thermal");
                return 1;
            }

            public float Headroom(int forecastSeconds)
            {
                return DeviceSample.NoValue;
            }
        }

        /// <summary>A snapshot that says when the game thread and the busiest threads are read.</summary>
        private sealed class OrderedThreads : IThreadSnapshot
        {
            public ConcurrentQueue<string> Events;

            public string Name(int tid)
            {
                return "Thread-31";
            }

            public string Describe(int tid)
            {
                Events.Enqueue("describe");
                return "'Thread-31' state R";
            }

            public string BusiestTitle { get { return "busiest"; } }

            public string Source { get { return "fake"; } }

            public System.Collections.Generic.List<string> Busiest(int gameTid, int max)
            {
                Events.Enqueue("busiest");
                return new System.Collections.Generic.List<string>();
            }
        }

        /// <summary>A snapshot whose native names are given (Android: /proc/self/task/&lt;tid&gt;/comm; Windows: none).</summary>
        private sealed class NamedThreads : IThreadSnapshot
        {
            public string Native;
            public int Reads;

            public string Name(int tid)
            {
                Interlocked.Increment(ref Reads);
                return Native;
            }

            public string Describe(int tid)
            {
                return "'" + Native + "' state R";
            }

            public string BusiestTitle { get { return "busiest"; } }

            public string Source { get { return "fake"; } }

            public System.Collections.Generic.List<string> Busiest(int gameTid, int max)
            {
                return new System.Collections.Generic.List<string>();
            }
        }
    }

    /// <summary>
    /// The probe reads the frame clock every 100 ms: with the whole suite running in parallel its thread (and the fake game's)
    /// can be scheduled hundreds of ms late, so these tests run on their own.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public class WatchdogHitchCollection
    {
        public const string Name = "WatchdogHitch";
    }
}
