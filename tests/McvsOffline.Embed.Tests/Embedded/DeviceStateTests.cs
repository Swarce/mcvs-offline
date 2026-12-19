using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Embedded.Diagnostics;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 34 (issue #21): the device's thermal status and CPU frequencies in the diagnostics lines (<see cref="DeviceMonitor"/>,
    /// <see cref="CpuFreqReader"/>). The owner's S22 saved 1.5-1.66 times slower after a match in build 33 than in build 32 with the
    /// same code, and no line said whether the phone was hot. The sysfs layouts here are synthetic (a 4+3+1 phone like the S22's
    /// Snapdragon 8 Gen 1); no device file is copied.
    /// </summary>
    public class DeviceStateTests
    {
        private const string Root = "/sys/devices/system/cpu";

        // ------------------------------------------------------------------ parsing

        [Fact]
        public void CpuListsAndFrequenciesAreParsed()
        {
            Assert.Equal(new[] { 0, 1, 2, 3 }, CpuFreqReader.ParseCpuList("0 1 2 3\n"));
            Assert.Equal(new[] { 0, 1, 2, 3 }, CpuFreqReader.ParseCpuList("0-3\n"));
            Assert.Equal(new[] { 0, 1, 2, 3, 7 }, CpuFreqReader.ParseCpuList("0-3,7"));
            Assert.Equal(new[] { 4, 5, 6 }, CpuFreqReader.ParseCpuList("6 4 5 5"));
            Assert.Null(CpuFreqReader.ParseCpuList(""));
            Assert.Null(CpuFreqReader.ParseCpuList("\n"));
            Assert.Null(CpuFreqReader.ParseCpuList(null));
            Assert.Null(CpuFreqReader.ParseCpuList("cpu0"));
            Assert.Null(CpuFreqReader.ParseCpuList("3-1"));
            Assert.Null(CpuFreqReader.ParseCpuList("-1"));

            Assert.Equal(1785, CpuFreqReader.ParseMhz("1785600\n"));   // kHz, cut to MHz
            Assert.Equal(3000, CpuFreqReader.ParseMhz("3000000"));
            Assert.Equal(-1, CpuFreqReader.ParseMhz("0"));
            Assert.Equal(-1, CpuFreqReader.ParseMhz("<unknown>"));
            Assert.Equal(-1, CpuFreqReader.ParseMhz(""));
            Assert.Equal(-1, CpuFreqReader.ParseMhz(null));

            Assert.Equal("0-3", CpuFreqReader.Label(new[] { 0, 1, 2, 3 }));
            Assert.Equal("7", CpuFreqReader.Label(new[] { 7 }));
            Assert.Equal("0,2,5-6", CpuFreqReader.Label(new[] { 0, 2, 5, 6 }));
            Assert.Equal("1785/-/2995", CpuFreqReader.Join(new[] { 1785, -1, 2995 }));
            Assert.Equal("?", CpuFreqReader.Join(null));

            Assert.Equal("permission denied", CpuFreqReader.ErrorText(new UnauthorizedAccessException("x")));
            Assert.Equal("not found", CpuFreqReader.ErrorText(new System.IO.FileNotFoundException("x")));
            Assert.Equal("not found", CpuFreqReader.ErrorText(new System.IO.DirectoryNotFoundException("x")));
            Assert.Equal("IOException", CpuFreqReader.ErrorText(new System.IO.IOException("x")));

            Assert.Equal("none", ThermalJni.StatusName(0));
            Assert.Equal("moderate", ThermalJni.StatusName(2));
            Assert.Equal("shutdown", ThermalJni.StatusName(6));
            Assert.Equal("status 9", ThermalJni.StatusName(9));
            Assert.Equal("not read", ThermalJni.StatusName(-1));
            Assert.Equal(ThermalJni.StatusNames.Length, ThermalJni.StatusFields.Length);
        }

        [Fact]
        public void TheRealSysfsReaderSaysWhyAFileIsNotRead()
        {
            string dir = TestEnvironment.NewTempDir("sysfs");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, "policy0"));
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, "policy4"));
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, "other"));
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "policy0", "scaling_cur_freq"), "1785600\n");
            var files = new RealSysfs();
            string error;
            Assert.Equal("1785600\n", files.Read(System.IO.Path.Combine(dir, "policy0", "scaling_cur_freq"), out error));
            Assert.Null(error);
            Assert.Null(files.Read(System.IO.Path.Combine(dir, "policy9", "scaling_cur_freq"), out error));
            Assert.Equal("not found", error);
            Assert.Equal(new[] { "policy0", "policy4" }, files.List(dir, "policy").OrderBy(n => n, StringComparer.Ordinal).ToArray());
            Assert.Null(files.List(System.IO.Path.Combine(dir, "none"), "policy"));
        }

        // ------------------------------------------------------------------ the clusters

        [Fact]
        public void ThePoliciesGiveOneFrequencyPerCluster()
        {
            FakeSysfs fs = Phone();
            var reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal("cpufreq/policy*", reader.Source);
            Assert.Equal(new[] { "0-3", "4-6", "7" }, reader.Clusters.Select(c => c.Label).ToArray());
            Assert.Equal(new[] { 1785, 2400, 2995 }, reader.ReadMhz());
            Assert.Equal(new[] { 1785, 2496, 3000 }, reader.MaxMhz());
            Assert.Empty(reader.Unreadable);
            Assert.Equal(Root + "/cpufreq/policy4/scaling_cur_freq", reader.Clusters[1].CurPath);

            // Later reads follow the files; a cluster that cannot be read this time (its CPUs offline) is "-", the others go on.
            fs.Files[Root + "/cpufreq/policy4/scaling_cur_freq"] = "1209600\n";
            fs.Denied.Add(Root + "/cpufreq/policy7/scaling_cur_freq");
            Assert.Equal(new[] { 1785, 1209, -1 }, reader.ReadMhz());
            Assert.Equal("1785/1209/-", CpuFreqReader.Join(reader.ReadMhz()));
        }

        [Fact]
        public void WithoutAListingThePoliciesAreFoundByTheirFirstCpu()
        {
            FakeSysfs fs = Phone();
            fs.NoListing = true;
            var reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal(new[] { "0-3", "4-6", "7" }, reader.Clusters.Select(c => c.Label).ToArray());

            // And without "possible" either: one try per processor the runtime counts (policy0 is always there).
            fs.Files.TryRemove(Root + "/possible", out _);
            reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal("0-3", reader.Clusters[0].Label);
        }

        [Fact]
        public void APolicyWhoseOwnFileIsDeniedUsesItsFirstCpusFile()
        {
            FakeSysfs fs = Phone();
            fs.Denied.Add(Root + "/cpufreq/policy4/scaling_cur_freq");
            fs.Files[Root + "/cpu4/cpufreq/scaling_cur_freq"] = "2400000\n";
            var reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal(Root + "/cpu4/cpufreq/scaling_cur_freq", reader.Clusters[1].CurPath);
            Assert.Equal(new[] { 1785, 2400, 2995 }, reader.ReadMhz());
        }

        [Fact]
        public void WithThePoliciesDeniedEachCpusFolderIsGroupedByItsRelatedCpus()
        {
            var fs = new FakeSysfs { NoListing = true };
            fs.Files[Root + "/possible"] = "0-7\n";
            int[] khz = { 1785600, 1785600, 1785600, 1785600, 2400000, 2400000, 2400000, 2995200 };
            string[] related = { "0 1 2 3", "0 1 2 3", "0 1 2 3", "0 1 2 3", "4 5 6", "4 5 6", "4 5 6", "7" };
            for (int cpu = 0; cpu < 8; cpu++)
            {
                string dir = Root + "/cpu" + cpu + "/cpufreq/";
                fs.Files[dir + "scaling_cur_freq"] = khz[cpu] + "\n";
                fs.Files[dir + "related_cpus"] = related[cpu] + "\n";
                fs.Files[dir + "cpuinfo_max_freq"] = (cpu < 4 ? 1785600 : cpu < 7 ? 2496000 : 3000000) + "\n";
            }
            for (int p = 0; p < 8; p++) fs.DeniedPrefixes.Add(Root + "/cpufreq/policy" + p + "/");
            var reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal("cpu*/cpufreq", reader.Source);
            Assert.Equal(new[] { "0-3", "4-6", "7" }, reader.Clusters.Select(c => c.Label).ToArray());
            Assert.Equal(new[] { 1785, 2400, 2995 }, reader.ReadMhz());
            Assert.Equal(new[] { 1785, 2496, 3000 }, reader.MaxMhz());

            // No related_cpus either: each CPU on its own.
            for (int cpu = 0; cpu < 8; cpu++) fs.Files.TryRemove(Root + "/cpu" + cpu + "/cpufreq/related_cpus", out _);
            reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal(8, reader.Clusters.Count);
        }

        [Fact]
        public void APartlyReadablePhoneSaysWhichClusterIsNot()
        {
            FakeSysfs fs = Phone();
            fs.Denied.Add(Root + "/cpufreq/policy7/scaling_cur_freq");
            fs.Denied.Add(Root + "/cpu7/cpufreq/scaling_cur_freq");
            var reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal(new[] { "0-3", "4-6" }, reader.Clusters.Select(c => c.Label).ToArray());
            Assert.Equal(new[] { "7 (permission denied)" }, reader.Unreadable);
        }

        /// <summary>
        /// Build 34 review: a cluster whose CPUs are all offline when the reader opens (its policy's files answer "busy") is kept and
        /// read again each time ("-" until it answers; its highest frequency at its first answer), not left out for the whole start.
        /// A denied or missing file is still left out, and with nothing readable nothing is kept.
        /// </summary>
        [Fact]
        public void AClusterOfflineAtTheStartIsReadAgainEachTime()
        {
            FakeSysfs fs = Phone();
            string dir = Root + "/cpufreq/policy7/";
            fs.Busy[dir + "scaling_cur_freq"] = true;
            fs.Busy[dir + "cpuinfo_max_freq"] = true;
            var reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal(new[] { "0-3", "4-6", "7" }, reader.Clusters.Select(c => c.Label).ToArray());
            Assert.True(reader.Clusters[2].NotReadAtOpen);
            Assert.Equal(new[] { "7 (IOException)" }, reader.Waiting);
            Assert.Empty(reader.Unreadable);
            Assert.Equal(new[] { 1785, 2400, -1 }, reader.ReadMhz());
            Assert.Equal(new[] { 1785, 2496, -1 }, reader.MaxMhz());
            Assert.False(reader.TakeMaxChanged());

            // Its CPU comes back: its frequency, and its highest once.
            fs.Busy.Clear();
            Assert.Equal(new[] { 1785, 2400, 2995 }, reader.ReadMhz());
            Assert.True(reader.TakeMaxChanged());
            Assert.False(reader.TakeMaxChanged());
            Assert.Equal(new[] { 1785, 2496, 3000 }, reader.MaxMhz());
            int reads = fs.Reads;
            reader.ReadMhz();
            Assert.Equal(reads + 3, fs.Reads);   // the highest is not read again

            // The monitor: the one-time line says so, and the closing parts get the highest once it is known.
            fs = Phone();
            fs.Busy[dir + "scaling_cur_freq"] = true;
            fs.Busy[dir + "cpuinfo_max_freq"] = true;
            var notes = new List<string>();
            var monitor = new DeviceMonitor(new FakeThermal { Statuses = { 0 } }, new CpuFreqReader(fs, Root)) { Note = notes.Add };
            monitor.BindReaderThread();
            Assert.True(monitor.Sample(1000, false));
            Assert.Contains("CPU frequencies of 3 clusters (cpu 0-3, 4-6, 7; at most 1785/2496/- MHz) from cpufreq/policy*/scaling_cur_freq; caps not " +
                            "readable (" + Root + "/cpufreq/policy0/scaling_max_freq: not found); not answering now, " +
                            "read again each time (its CPUs offline?): cpu 7 (IOException); read every 5 s", notes[0]);
            Assert.StartsWith("device: thermal none; cpu MHz 1785/2400/- of 1785/2496/- (read ", monitor.Describe());
            fs.Busy.Clear();
            Assert.True(monitor.Sample(7000, false));
            Assert.StartsWith("device: thermal none; cpu MHz 1785/2400/2995 of 1785/2496/3000 (read ", monitor.Describe());

            // Denied stays out; nothing readable keeps nothing.
            fs = Phone();
            fs.Denied.Add(dir + "scaling_cur_freq");
            fs.Denied.Add(Root + "/cpu7/cpufreq/scaling_cur_freq");
            reader = new CpuFreqReader(fs, Root);
            Assert.Null(reader.Open());
            Assert.Equal(2, reader.Clusters.Count);
            Assert.Empty(reader.Waiting);
            fs = Phone();
            foreach (string p in new[] { "policy0", "policy4", "policy7" }) fs.Busy[Root + "/cpufreq/" + p + "/scaling_cur_freq"] = true;
            reader = new CpuFreqReader(fs, Root);
            Assert.Equal(Root + "/cpufreq/policy0/scaling_cur_freq: IOException", reader.Open());
            Assert.Empty(reader.Clusters);
            Assert.Empty(reader.Waiting);
        }

        [Fact]
        public void AnUnreadableSysfsIsSaidOnceWithTheFirstFile()
        {
            FakeSysfs fs = Phone();
            fs.DeniedPrefixes.Add(Root + "/");
            var reader = new CpuFreqReader(fs, Root);
            string problem = reader.Open();
            Assert.Equal(Root + "/cpu0/cpufreq/scaling_cur_freq: permission denied", problem);
            Assert.Empty(reader.Clusters);
            Assert.Empty(reader.ReadMhz());
        }

        // ------------------------------------------------------------------ the monitor

        [Fact]
        public void TheMonitorReadsEveryFiveSecondsAndFreshAtAHitch()
        {
            var thermal = new FakeThermal { Statuses = { 1 }, Headrooms = { 0.62f } };
            var notes = new List<string>();
            var monitor = new DeviceMonitor(thermal, new CpuFreqReader(Phone(), Root)) { Note = notes.Add };
            Assert.Equal("device: not read yet (the watchdog reads it every 5 s)", monitor.Describe());
            monitor.BindReaderThread();
            Assert.True(monitor.Sample(1000, false));
            Assert.Single(notes);
            Assert.Equal("[watchdog] device: thermal status from FakePowerManager (API 34), headroom (1.0: severe throttling) from getThermalHeadroom(0); " +
                         "CPU frequencies of 3 clusters (cpu 0-3, 4-6, 7; at most 1785/2496/3000 MHz) from cpufreq/policy*/scaling_cur_freq; " +
                         "caps not readable (" + Root + "/cpufreq/policy0/scaling_max_freq: not found); " +
                         "read every 5 s and at each hitch, by the watchdog thread only", notes[0]);
            Assert.Equal("device: thermal light, headroom 0.62; cpu MHz 1785/2400/2995 of 1785/2496/3000 (read 0.3 s ago)", monitor.Line(1300));
            Assert.False(monitor.Sample(5999, false));   // cached
            Assert.False(monitor.Sample(1999, true));    // fresh, but read 1 s ago at most
            Assert.True(monitor.Sample(2000, true));     // a hitch: read again
            Assert.Equal(1, thermal.HeadroomCalls);       // the headroom at most every 5 s (Android gives NaN when asked faster)
            // Build 35: so the headroom is older than the rest, and the line says how old.
            Assert.Equal("device: thermal light, headroom 0.62 (read 1.2 s ago); cpu MHz 1785/2400/2995 of 1785/2496/3000 (read 0.2 s ago)", monitor.Line(2200));
            Assert.True(monitor.Sample(7000, false));
            Assert.Equal(2, thermal.HeadroomCalls);
            Assert.Equal(3, thermal.StatusCalls);
            Assert.Equal(3, monitor.Samples);
            Assert.Single(notes);
            Assert.StartsWith("device: thermal light, headroom 0.62; cpu MHz 1785/2400/2995 of 1785/2496/3000 (read ", monitor.Describe());
            Assert.EndsWith(" s ago); highest thermal status this start: light", monitor.Describe());
            Assert.Equal(0, monitor.RefusedCalls);
        }

        [Fact]
        public void OnlyTheBoundThreadReads()
        {
            var thermal = new FakeThermal { Statuses = { 0 } };
            FakeSysfs fs = Phone();
            var monitor = new DeviceMonitor(thermal, new CpuFreqReader(fs, Root));

            // Not bound yet: nothing is read.
            Assert.False(monitor.Sample(1000, false));
            Assert.Null(monitor.EndPeriod(1000, true));
            Assert.Equal(2, monitor.RefusedCalls);

            // Bound to another thread (the watchdog's): this thread reads nothing, there it reads.
            var bound = new ManualResetEventSlim();
            var done = new ManualResetEventSlim();
            bool readThere = false;
            var reader = new Thread(() =>
            {
                monitor.BindReaderThread();
                bound.Set();
                done.Wait(10000);
                readThere = monitor.Sample(5000, false);
            }) { IsBackground = true, Name = "reader" };
            reader.Start();
            Assert.True(bound.Wait(10000));
            Assert.False(monitor.Sample(1000, false));
            Assert.False(monitor.Sample(1000, true));
            Assert.Null(monitor.EndPeriod(1000, false));
            Assert.Equal(5, monitor.RefusedCalls);
            Assert.Equal(0, thermal.OpenCalls + thermal.StatusCalls);
            Assert.Equal(0, fs.Reads);
            done.Set();
            Assert.True(reader.Join(10000));
            Assert.True(readThere);
            Assert.Equal(new[] { "reader" }, thermal.Threads.Distinct().ToArray());
            Assert.Equal(new[] { "reader" }, fs.Threads.Distinct().ToArray());
            // The status line reads the cached reading from any thread, without a read.
            int reads = fs.Reads;
            Assert.StartsWith("device: thermal none; cpu MHz 1785/2400/2995 of 1785/2496/3000 (read ", monitor.Describe());
            Assert.Equal(reads, fs.Reads);
            Assert.Equal(1, thermal.StatusCalls);
        }

        [Fact]
        public void WithoutAThermalSourceOrReadableFilesItIsSaidOnce()
        {
            var thermal = new FakeThermal { OpenProblem = "PowerManager.getCurrentThermalStatus needs Android 10 (API 29); this phone has API 28" };
            FakeSysfs fs = Phone();
            fs.DeniedPrefixes.Add(Root + "/");
            var notes = new List<string>();
            var monitor = new DeviceMonitor(thermal, new CpuFreqReader(fs, Root)) { Note = notes.Add };
            monitor.BindReaderThread();
            Assert.True(monitor.Sample(1000, false));
            Assert.True(monitor.Sample(7000, false));
            Assert.Equal(new[]
            {
                "[watchdog] device: thermal status not available (PowerManager.getCurrentThermalStatus needs Android 10 (API 29); this phone has API 28); " +
                "CPU frequencies not readable (" + Root + "/cpu0/cpufreq/scaling_cur_freq: permission denied); nothing is shown",
            }, notes);
            Assert.Equal(1, thermal.OpenCalls);
            Assert.Equal(0, thermal.StatusCalls);
            int reads = fs.Reads;
            Assert.True(monitor.Sample(13000, false));
            Assert.Equal(reads, fs.Reads);   // tried once: the files are not read again
            Assert.Equal("device: thermal not available (PowerManager.getCurrentThermalStatus needs Android 10 (API 29); this phone has API 28); " +
                         "cpu MHz not readable (" + Root + "/cpu0/cpufreq/scaling_cur_freq: permission denied) (read 0.0 s ago)", monitor.Line(13000));
            Assert.Null(monitor.EndPeriod(14000, false));   // no "device:" part in the closing lines: the first line said why

            // No source at all (a platform without one) and an Open that throws (JNI not available).
            notes.Clear();
            var none = new DeviceMonitor(null, null) { Note = notes.Add };
            none.BindReaderThread();
            none.Sample(1000, false);
            Assert.Equal("[watchdog] device: thermal status not available (no thermal source on this platform); CPU frequencies not read " +
                         "(no CPU frequency files on this platform); nothing is shown", notes.Single());
            notes.Clear();
            var throwing = new DeviceMonitor(new FakeThermal { OpenThrows = new InvalidOperationException("no JNI") }, new CpuFreqReader(Phone(), Root)) { Note = notes.Add };
            throwing.BindReaderThread();
            throwing.Sample(1000, false);
            Assert.StartsWith("[watchdog] device: thermal status not available (InvalidOperationException: no JNI); CPU frequencies of 3 clusters", notes.Single());
            Assert.StartsWith("device: thermal not available (InvalidOperationException: no JNI); cpu MHz 1785/2400/2995", throwing.Line(1000));
        }

        [Fact]
        public void AThermalCallThatFailsIsSaidOnceAndNotTriedAgain()
        {
            var thermal = new FakeThermal { Statuses = { 2 }, Headrooms = { 0.8f } };
            var notes = new List<string>();
            var monitor = new DeviceMonitor(thermal, new CpuFreqReader(Phone(), Root)) { Note = notes.Add };
            monitor.BindReaderThread();
            Assert.True(monitor.Sample(1000, false));
            thermal.StatusThrows = new InvalidOperationException("binder died");
            Assert.True(monitor.Sample(7000, false));
            Assert.True(monitor.Sample(13000, false));
            Assert.Equal(2, thermal.StatusCalls);
            Assert.Equal(1, thermal.HeadroomCalls);   // the headroom stops with the status
            Assert.Equal("[watchdog] device: getCurrentThermalStatus failed (InvalidOperationException: binder died): the thermal status is not read any more", notes[1]);
            Assert.Equal(2, notes.Count);
            Assert.StartsWith("device: thermal not available (getCurrentThermalStatus failed: InvalidOperationException); cpu MHz 1785/2400/2995", monitor.Line(13000));
            Assert.EndsWith("; highest thermal status this start: moderate", monitor.Describe());
        }

        [Fact]
        public void AHeadroomWithoutAValueIsAskedThreeTimesThenNoMore()
        {
            float nan = DeviceSample.NoValue;
            Assert.True(float.IsNaN(nan));
            var thermal = new FakeThermal { Statuses = { 0 }, Headrooms = { nan } };
            var notes = new List<string>();
            var monitor = new DeviceMonitor(thermal, null) { Note = notes.Add };
            monitor.BindReaderThread();
            for (int i = 0; i < 6; i++) monitor.Sample(1000 + i * DeviceMonitor.SampleIntervalMs, false);
            Assert.Equal(DeviceMonitor.HeadroomNanLimit, thermal.HeadroomCalls);
            Assert.Equal("[watchdog] device: getThermalHeadroom gave no value 3 times in a row (not supported on this device): the headroom is not read any more", notes.Last());
            Assert.Equal("device: thermal none; cpu MHz not readable (no CPU frequency files on this platform) (read 0.0 s ago)", monitor.Line(26000));

            // Below API 30 (no headroom) it is never asked, and the first line says so.
            notes.Clear();
            var old = new FakeThermal { Statuses = { 0 }, Headroom30 = false };
            var noHeadroom = new DeviceMonitor(old, null) { Note = notes.Add };
            noHeadroom.BindReaderThread();
            noHeadroom.Sample(1000, false);
            Assert.Contains("thermal status from FakePowerManager (API 34), no headroom (needs Android 11, API 30)", notes.Single());
            Assert.Equal(0, old.HeadroomCalls);
        }

        [Fact]
        public void EachPeriodGetsItsThermalAtTheStartAndTheEndAndItsFrequencies()
        {
            var thermal = new FakeThermal { Statuses = { 0 }, Headrooms = { 0.4f } };
            FakeSysfs fs = Phone();
            var monitor = new DeviceMonitor(thermal, new CpuFreqReader(fs, Root));
            monitor.BindReaderThread();
            monitor.Sample(1000, false);
            Assert.Null(monitor.EndPeriod(1000, true));   // the first period starts

            thermal.Statuses[0] = 2;
            fs.Files[Root + "/cpufreq/policy7/scaling_cur_freq"] = "1209600\n";
            monitor.Sample(7000, false);
            thermal.Statuses[0] = 1;
            thermal.Headrooms[0] = 0.5f;
            fs.Files[Root + "/cpufreq/policy7/scaling_cur_freq"] = "2400000\n";
            string text = monitor.EndPeriod(13000, false);   // read again at the end
            Assert.Equal("device: thermal none at the start, light at the end, highest moderate, headroom 0.50 at the end; " +
                         "cpu MHz mean 1785/2400/1804, lowest 1785/2400/1209 of 1785/2496/3000 (2 reads)", text);

            // The next period starts from the end of the last one.
            monitor.Sample(19000, false);
            Assert.Equal("device: thermal light at the start, light at the end, highest light, headroom 0.50 at the end; " +
                         "cpu MHz mean 1785/2400/2400, lowest 1785/2400/2400 of 1785/2496/3000 (1 read)", monitor.EndPeriod(19500, false));
            Assert.EndsWith("; highest thermal status this start: moderate", monitor.Describe());
        }

        // ------------------------------------------------------------------ build 35: caps and the game thread's CPU

        /// <summary>
        /// Build 35: field 39 of a thread's /proc stat (<c>processor</c>, the CPU it last ran on), counted after the last ')' since a
        /// thread name can hold spaces and parentheses. The stat lines are synthetic.
        /// </summary>
        [Fact]
        public void TheGameThreadsCpuIsField39OfItsStat()
        {
            Assert.Equal(5, CpuFreqReader.ParseProcessor(Stat(4321, "Thread-31", 5)));
            Assert.Equal(7, CpuFreqReader.ParseProcessor(Stat(4321, "a (b) c", 7)));
            Assert.Equal(-1, CpuFreqReader.ParseProcessor("4321 (Thread-31) R 1 2 3"));
            Assert.Equal(-1, CpuFreqReader.ParseProcessor("no parenthesis"));
            Assert.Equal(-1, CpuFreqReader.ParseProcessor(""));
            Assert.Equal(-1, CpuFreqReader.ParseProcessor(null));
            Assert.Equal(-1, CpuFreqReader.ParseProcessor(Stat(4321, "x", 5).Replace(" 5 0 0 0", " -5 0 0 0")));
        }

        /// <summary>
        /// Build 35 (the build-34 log could not tell throttling from low demand: in combat the big cores read 1324/1401 MHz at
        /// "moderate", after the match up to 2112/2284 at the same status): each cluster's scaling_max_freq (the cap now) is read with
        /// its frequency, and the CPU the game thread last ran on with each reading, on the reader thread only; the first line says
        /// where from, the HITCH and status lines show them, and each period's part the lowest cap and the game thread's clusters.
        /// </summary>
        [Fact]
        public void TheCapsAndTheGameThreadsCpuAreReadWithTheFrequencies()
        {
            var thermal = new FakeThermal { Statuses = { 2 } };
            FakeSysfs fs = PhoneWithCaps();
            var notes = new List<string>();
            int tid = 0;
            var monitor = new DeviceMonitor(thermal, new CpuFreqReader(fs, Root)) { Note = notes.Add, GameThreadTid = () => Volatile.Read(ref tid) };
            monitor.BindReaderThread();
            Assert.True(monitor.Sample(1000, false));
            Assert.Equal("[watchdog] device: thermal status from FakePowerManager (API 34), headroom (1.0: severe throttling) from getThermalHeadroom(0); " +
                         "CPU frequencies of 3 clusters (cpu 0-3, 4-6, 7; at most 1785/2496/3000 MHz) from cpufreq/policy*/scaling_cur_freq, their caps now " +
                         "from scaling_max_freq; the game thread's CPU from /proc/self/task/<tid>/stat (field 39); read every 5 s and at each hitch, by the " +
                         "watchdog thread only", notes.Single());
            // No game thread yet: "?".
            Assert.Equal("device: thermal moderate; cpu MHz 1785/2400/2995 of 1785/2496/3000, cap 1785/2496/3000; game thread on cpu ? (read 0.0 s ago)",
                         monitor.Line(1000));
            Assert.Null(monitor.EndPeriod(1000, true));

            // Throttled: the big cores' caps fall; the game thread runs on cpu 5, then 7.
            Volatile.Write(ref tid, 4321);
            fs.Files["/proc/self/task/4321/stat"] = Stat(4321, "Thread-31", 5);
            fs.Files[Root + "/cpufreq/policy4/scaling_max_freq"] = "1324800\n";
            fs.Files[Root + "/cpufreq/policy4/scaling_cur_freq"] = "1324800\n";
            fs.Files[Root + "/cpufreq/policy7/scaling_max_freq"] = "1401600\n";
            Assert.True(monitor.Sample(7000, false));
            Assert.Equal("device: thermal moderate; cpu MHz 1785/1324/2995 of 1785/2496/3000, cap 1785/1324/1401; game thread on cpu 5 (cluster 4-6) " +
                         "(read 0.5 s ago)", monitor.Line(7500));
            Assert.StartsWith("device: thermal moderate; cpu MHz 1785/1324/2995 of 1785/2496/3000, cap 1785/1324/1401; game thread on cpu 5 (cluster 4-6) (read ",
                              monitor.Describe());
            fs.Files["/proc/self/task/4321/stat"] = Stat(4321, "Thread-31", 7);
            fs.Denied.Add(Root + "/cpufreq/policy0/scaling_max_freq");   // a cap not readable this time: "-"
            Assert.True(monitor.Sample(13000, false));
            Assert.Contains(", cap -/1324/1401; game thread on cpu 7 (cluster 7) (read ", monitor.Line(13000));
            Assert.Equal("device: thermal moderate at the start, moderate at the end, highest moderate; cpu MHz mean 1785/1324/2995, lowest 1785/1324/2995 " +
                         "of 1785/2496/3000, lowest cap 1785/1324/1401; the game thread's CPU per read: cluster 4-6 1, cluster 7 1 (2 reads)", monitor.EndPeriod(13500, false));

            // The stat not readable: "?" and counted apart in the period.
            fs.Files.TryRemove("/proc/self/task/4321/stat", out _);
            Assert.True(monitor.Sample(19000, false));
            Assert.Contains("; game thread on cpu ? (read ", monitor.Line(19000));
            Assert.EndsWith("; the game thread's CPU per read: not known 1 (1 read)", monitor.EndPeriod(19500, false));
            Assert.Equal(0, monitor.RefusedCalls);
        }

        /// <summary>
        /// Build 38 (the build-37 report, item 8): each status line's frames part gets the readings since the previous status line:
        /// the mean MHz per cluster, the lowest cap per cluster and how often the game thread was on the fastest cluster; taking it
        /// starts a new window, from any thread.
        /// </summary>
        [Fact]
        public void TheStatusWindowHasTheMeanMhzTheLowestCapAndTheTopClusterShare()
        {
            var thermal = new FakeThermal { Statuses = { 2 } };
            FakeSysfs fs = PhoneWithCaps();
            int tid = 4321;
            fs.Files["/proc/self/task/4321/stat"] = Stat(4321, "Thread-31", 7);
            var monitor = new DeviceMonitor(thermal, new CpuFreqReader(fs, Root)) { Note = s => { }, GameThreadTid = () => tid };
            Assert.Null(monitor.TakeWindow());   // not opened yet: the CPU is not read
            monitor.BindReaderThread();
            Assert.True(monitor.Sample(1000, false));
            fs.Files[Root + "/cpufreq/policy4/scaling_max_freq"] = "1324800\n";
            fs.Files[Root + "/cpufreq/policy4/scaling_cur_freq"] = "1324800\n";
            fs.Files[Root + "/cpufreq/policy7/scaling_max_freq"] = "1401600\n";
            fs.Files["/proc/self/task/4321/stat"] = Stat(4321, "Thread-31", 5);
            Assert.True(monitor.Sample(7000, false));
            string window = null;
            var other = new Thread(() => window = monitor.TakeWindow());   // the status thread, not the reader
            other.Start();
            other.Join();
            Assert.Equal("cpu since the last status line (2 reads): MHz mean 1785/1862/2995, lowest cap 1785/1324/1401, " +
                         "the game thread's CPU known in 2 of 2 reads, on cluster 7 in 1 of them (50%)", window);
            Assert.Equal("cpu since the last status line (0 reads): no reading", monitor.TakeWindow());
            Assert.True(monitor.Sample(13000, false));
            Assert.Equal("cpu since the last status line (1 read): MHz mean 1785/1324/2995, lowest cap 1785/1324/1401, " +
                         "the game thread's CPU known in 1 of 1 read, on cluster 7 in 0 of them (0%)", monitor.TakeWindow());
            // Build 38 review: a read a hitch forced (the regular one not due) stays out of the window; a due one counts.
            Assert.True(monitor.Sample(14500, true));
            Assert.Equal("cpu since the last status line (0 reads): no reading", monitor.TakeWindow());
            Assert.True(monitor.Sample(20000, true));
            Assert.StartsWith("cpu since the last status line (1 read): ", monitor.TakeWindow());
            Assert.Equal(0, monitor.RefusedCalls);
        }

        /// <summary>Build 35: some clusters' caps readable: the first line says how many and why not the others; no cap at all, no part.</summary>
        [Fact]
        public void APhoneWithoutReadableCapsShowsNoCap()
        {
            FakeSysfs fs = PhoneWithCaps();
            fs.Denied.Add(Root + "/cpufreq/policy7/scaling_max_freq");
            var notes = new List<string>();
            var monitor = new DeviceMonitor(new FakeThermal { Statuses = { 0 } }, new CpuFreqReader(fs, Root)) { Note = notes.Add };
            monitor.BindReaderThread();
            monitor.Sample(1000, false);
            Assert.Contains("from cpufreq/policy*/scaling_cur_freq, the caps now of 2 from scaling_max_freq (" + Root +
                            "/cpufreq/policy7/scaling_max_freq: permission denied); read every 5 s", notes.Single());
            Assert.Equal("device: thermal none; cpu MHz 1785/2400/2995 of 1785/2496/3000, cap 1785/2496/- (read 0.0 s ago)", monitor.Line(1000));

            notes.Clear();
            fs = Phone();
            monitor = new DeviceMonitor(new FakeThermal { Statuses = { 0 } }, new CpuFreqReader(fs, Root)) { Note = notes.Add };
            monitor.BindReaderThread();
            monitor.Sample(1000, false);
            Assert.Contains("; caps not readable (" + Root + "/cpufreq/policy0/scaling_max_freq: not found); read every 5 s", notes.Single());
            Assert.Equal("device: thermal none; cpu MHz 1785/2400/2995 of 1785/2496/3000 (read 0.0 s ago)", monitor.Line(1000));
            Assert.Null(new CpuFreqReader(fs, Root).ReadCapMhz());
        }

        /// <summary>Build 35: a synthetic /proc/&lt;pid&gt;/task/&lt;tid&gt;/stat line with <paramref name="cpu"/> in field 39.</summary>
        internal static string Stat(int tid, string comm, int cpu)
        {
            var fields = new List<string> { "R" };   // field 3
            for (int field = 4; field <= 52; field++) fields.Add(field == 39 ? cpu.ToString() : "0");
            return tid + " (" + comm + ") " + string.Join(" ", fields) + "\n";
        }

        /// <summary><see cref="Phone"/> with each policy's scaling_max_freq at its highest (no cap).</summary>
        internal static FakeSysfs PhoneWithCaps()
        {
            FakeSysfs fs = Phone();
            fs.Files[Root + "/cpufreq/policy0/scaling_max_freq"] = "1785600\n";
            fs.Files[Root + "/cpufreq/policy4/scaling_max_freq"] = "2496000\n";
            fs.Files[Root + "/cpufreq/policy7/scaling_max_freq"] = "3000000\n";
            return fs;
        }

        // ------------------------------------------------------------------ fakes

        /// <summary>A 4+3+1 phone: policy0 (cpu 0-3), policy4 (4-6), policy7 (7).</summary>
        internal static FakeSysfs Phone()
        {
            var fs = new FakeSysfs();
            fs.Files[Root + "/possible"] = "0-7\n";
            fs.Dirs[Root + "/cpufreq"] = new[] { "policy0", "policy4", "policy7" };
            Policy(fs, 0, "0 1 2 3", 1785600, 1785600);
            Policy(fs, 4, "4 5 6", 2400000, 2496000);
            Policy(fs, 7, "7", 2995200, 3000000);
            return fs;
        }

        private static void Policy(FakeSysfs fs, int id, string related, int curKhz, int maxKhz)
        {
            string dir = Root + "/cpufreq/policy" + id + "/";
            fs.Files[dir + "related_cpus"] = related + "\n";
            fs.Files[dir + "scaling_cur_freq"] = curKhz + "\n";
            fs.Files[dir + "cpuinfo_max_freq"] = maxKhz + "\n";
        }

        internal sealed class FakeSysfs : ISysfs
        {
            public readonly ConcurrentDictionary<string, string> Files = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
            public readonly Dictionary<string, string[]> Dirs = new Dictionary<string, string[]>(StringComparer.Ordinal);
            public readonly HashSet<string> Denied = new HashSet<string>(StringComparer.Ordinal);
            /// <summary>Files that exist but do not answer now (an offline cluster's policy: EBUSY, an IOException on Mono).</summary>
            public readonly ConcurrentDictionary<string, bool> Busy = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
            public readonly List<string> DeniedPrefixes = new List<string>();
            public readonly ConcurrentQueue<string> Threads = new ConcurrentQueue<string>();
            public bool NoListing;
            private int reads;

            public int Reads { get { return Volatile.Read(ref reads); } }

            public string Read(string path, out string error)
            {
                Interlocked.Increment(ref reads);
                Threads.Enqueue(Thread.CurrentThread.Name ?? "?");
                error = null;
                if (Denied.Contains(path) || DeniedPrefixes.Any(p => path.StartsWith(p, StringComparison.Ordinal)))
                {
                    error = "permission denied";
                    return null;
                }
                if (Busy.ContainsKey(path))
                {
                    error = "IOException";
                    return null;
                }
                string text;
                if (Files.TryGetValue(path, out text)) return text;
                error = "not found";
                return null;
            }

            public string[] List(string dir, string prefix)
            {
                Threads.Enqueue(Thread.CurrentThread.Name ?? "?");
                if (NoListing || DeniedPrefixes.Any(p => dir.StartsWith(p, StringComparison.Ordinal))) return null;
                string[] names;
                return Dirs.TryGetValue(dir, out names) ? names.Where(n => n.StartsWith(prefix, StringComparison.Ordinal)).ToArray() : null;
            }
        }

        internal sealed class FakeThermal : IThermalSource
        {
            public readonly List<int> Statuses = new List<int>();
            public readonly List<float> Headrooms = new List<float>();
            public readonly ConcurrentQueue<string> Threads = new ConcurrentQueue<string>();
            public string OpenProblem;
            public Exception OpenThrows;
            public Exception StatusThrows;
            public bool Headroom30 = true;
            public int OpenCalls;
            public int StatusCalls;
            public int HeadroomCalls;

            public string Name { get; private set; }

            public bool HasHeadroom { get { return Headroom30; } }

            public string Open()
            {
                Threads.Enqueue(Thread.CurrentThread.Name ?? "?");
                OpenCalls++;
                if (OpenThrows != null) throw OpenThrows;
                Name = "FakePowerManager (API 34)";
                return OpenProblem;
            }

            public int Status()
            {
                Threads.Enqueue(Thread.CurrentThread.Name ?? "?");
                StatusCalls++;
                if (StatusThrows != null) throw StatusThrows;
                return Statuses[0];
            }

            public float Headroom(int forecastSeconds)
            {
                Threads.Enqueue(Thread.CurrentThread.Name ?? "?");
                HeadroomCalls++;
                Assert.Equal(DeviceMonitor.HeadroomForecastSeconds, forecastSeconds);
                return Headrooms.Count > 0 ? Headrooms[0] : DeviceSample.NoValue;
            }
        }
    }
}
