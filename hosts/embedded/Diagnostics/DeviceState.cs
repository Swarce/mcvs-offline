// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent (Linux sysfs, a thermal source given by the platform): compiled into the embedded DLLs and the net8 tests.
// Only the Android host creates a DeviceMonitor (AndroidPlatform is the only IDevicePlatform); on PC nothing here runs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace McvsOffline.Embedded.Diagnostics
{
    /// <summary>
    /// Build 34: the device's thermal status (Android: <c>PowerManager</c> through JNI, <c>AndroidThermal</c>). Called by
    /// <see cref="DeviceMonitor"/> on the watchdog thread only. <see cref="Open"/> runs once; after a failure the monitor never
    /// calls it again.
    /// </summary>
    public interface IThermalSource
    {
        /// <summary>One-time setup: null when ready, else why the status cannot be read (one short text). May throw.</summary>
        string Open();

        /// <summary>What it reads, for the one-time line ("PowerManager.getCurrentThermalStatus (API 34)"), after <see cref="Open"/>.</summary>
        string Name { get; }

        /// <summary>True when <see cref="Headroom"/> can be called (Android 11, API 30, and later).</summary>
        bool HasHeadroom { get; }

        /// <summary><c>PowerManager.getCurrentThermalStatus()</c>: 0 none to 6 shutdown. Throws on failure.</summary>
        int Status();

        /// <summary><c>PowerManager.getThermalHeadroom(forecastSeconds)</c>: 1.0 is severe throttling; NaN when not supported. Throws on failure.</summary>
        float Headroom(int forecastSeconds);
    }

    /// <summary>Reads small sysfs files (the CPU frequencies). Never throws.</summary>
    public interface ISysfs
    {
        /// <summary>The file's text, or null with <paramref name="error"/> ("permission denied", "not found", ...).</summary>
        string Read(string path, out string error);

        /// <summary>The names of the entries of <paramref name="dir"/> that start with <paramref name="prefix"/>, or null when it cannot be listed.</summary>
        string[] List(string dir, string prefix);
    }

    /// <summary>The Java members <c>AndroidThermal</c> calls (checked against android.jar by JniTableTests).</summary>
    public static class ThermalJni
    {
        public const string PowerService = "power";                 // Context.POWER_SERVICE
        public const string PowerManagerClass = "android/os/PowerManager";
        public const string StatusMethod = "getCurrentThermalStatus";
        public const string StatusDescriptor = "()I";
        public const int StatusMinSdk = 29;
        public const string HeadroomMethod = "getThermalHeadroom";
        public const string HeadroomDescriptor = "(I)F";
        public const int HeadroomMinSdk = 30;

        /// <summary>PowerManager.THERMAL_STATUS_NONE (0) to THERMAL_STATUS_SHUTDOWN (6), lower case, by value.</summary>
        public static readonly string[] StatusNames = { "none", "light", "moderate", "severe", "critical", "emergency", "shutdown" };

        /// <summary>The field names of <see cref="StatusNames"/> in android.jar.</summary>
        public static readonly string[] StatusFields =
        {
            "THERMAL_STATUS_NONE", "THERMAL_STATUS_LIGHT", "THERMAL_STATUS_MODERATE", "THERMAL_STATUS_SEVERE",
            "THERMAL_STATUS_CRITICAL", "THERMAL_STATUS_EMERGENCY", "THERMAL_STATUS_SHUTDOWN",
        };

        /// <summary>"light", "status 9" for an unknown value, "not read" for a negative one.</summary>
        public static string StatusName(int status)
        {
            if (status < 0) return "not read";
            return status < StatusNames.Length ? StatusNames[status] : "status " + status.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The real files (StreamReader to EOF: sysfs reports a size of 4096 or 0, whatever the text).</summary>
    public sealed class RealSysfs : ISysfs
    {
        public string Read(string path, out string error)
        {
            error = null;
            try
            {
                using (var reader = new StreamReader(path)) return reader.ReadToEnd();
            }
            catch (Exception ex)
            {
                error = CpuFreqReader.ErrorText(ex);
                return null;
            }
        }

        public string[] List(string dir, string prefix)
        {
            try
            {
                var names = new List<string>();
                foreach (string d in Directory.GetDirectories(dir))
                {
                    string name = Path.GetFileName(d);
                    if (name.StartsWith(prefix ?? "", StringComparison.Ordinal)) names.Add(name);
                }
                return names.ToArray();
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>One CPU cluster (a cpufreq policy): its CPUs, the file of its current frequency, its highest frequency.</summary>
    public sealed class CpuCluster
    {
        public int[] Cpus;

        /// <summary>The scaling_cur_freq file that was readable at <see cref="CpuFreqReader.Open"/>.</summary>
        public string CurPath;

        /// <summary>cpuinfo_max_freq in MHz (read once), or -1.</summary>
        public int MaxMhz = -1;

        /// <summary>
        /// Build 35: the cluster's scaling_max_freq (the cap the kernel's governor, the thermal and power drivers put on it now), next to
        /// <see cref="CurPath"/>; null when it was not readable at <see cref="CpuFreqReader.Open"/>. A cap under <see cref="MaxMhz"/>
        /// means throttling or a power limit; a low frequency under a cap at the highest means low demand.
        /// </summary>
        public string CapPath;

        /// <summary>Build 35: the scaling_max_freq of a <see cref="NotReadAtOpen"/> cluster, read once another cluster's cap is readable.</summary>
        internal string WaitingCapPath;

        /// <summary>
        /// Build 34 review: true for a cluster whose files exist but could not be read at <see cref="CpuFreqReader.Open"/> (an
        /// offline cluster's cpufreq policy answers "busy" until one of its CPUs is back): read again each time ("-" until it
        /// answers), its highest frequency at its first answer.
        /// </summary>
        public bool NotReadAtOpen;

        /// <summary>The folders to read <see cref="MaxMhz"/> from once a <see cref="NotReadAtOpen"/> cluster answers.</summary>
        internal string[] Dirs;

        /// <summary>"0-3", "7", "0,2".</summary>
        public string Label
        {
            get { return CpuFreqReader.Label(Cpus); }
        }
    }

    /// <summary>
    /// The CPU frequency of each cluster: <c>/sys/devices/system/cpu/cpufreq/policy*/</c> (<c>related_cpus</c>,
    /// <c>scaling_cur_freq</c>, <c>cpuinfo_max_freq</c>), else <c>cpu*/cpufreq/</c> grouped by their <c>related_cpus</c>.
    /// <see cref="Open"/> tries once (an untrusted app may not read them under SELinux); the frequencies are kHz in the files and
    /// MHz here (kHz / 1000, cut: 1785600 is 1785).
    /// </summary>
    public sealed class CpuFreqReader
    {
        public const string Root = "/sys/devices/system/cpu";

        private readonly ISysfs files;
        private readonly string root;
        private readonly List<CpuCluster> clusters = new List<CpuCluster>();

        public CpuFreqReader(ISysfs files, string root = Root)
        {
            this.files = files;
            this.root = (root ?? Root).TrimEnd('/');
        }

        /// <summary>The readable clusters, by first CPU (empty until <see cref="Open"/>, or when nothing was readable).</summary>
        public IList<CpuCluster> Clusters
        {
            get { return clusters; }
        }

        /// <summary>"cpufreq/policy*" or "cpu*/cpufreq" once open.</summary>
        public string Source { get; private set; }

        /// <summary>The files it reads (build 35: the device monitor reads the game thread's /proc stat with them too).</summary>
        public ISysfs Files
        {
            get { return files; }
        }

        /// <summary>Build 35: why no cluster's scaling_max_freq was readable at <see cref="Open"/> ("...: permission denied"), or null.</summary>
        public string CapProblem { get; private set; }

        /// <summary>Build 35: the clusters whose scaling_max_freq is read (<see cref="CpuCluster.CapPath"/>).</summary>
        public int CapClusters
        {
            get
            {
                int n = 0;
                foreach (CpuCluster c in clusters)
                {
                    if (c.CapPath != null) n++;
                }
                return n;
            }
        }

        /// <summary>Clusters found whose current frequency was not readable ("4-6 (permission denied)"), for the one-time line.</summary>
        public List<string> Unreadable { get; } = new List<string>();

        /// <summary>
        /// Build 34 review: clusters kept although their current frequency was not readable at <see cref="Open"/> for another reason
        /// than "permission denied" or "not found" ("7 (IOException)": its CPUs offline); read again each time.
        /// </summary>
        public List<string> Waiting { get; } = new List<string>();

        private bool maxChanged;

        /// <summary>True once after a <see cref="CpuCluster.NotReadAtOpen"/> cluster's highest frequency was read (<see cref="MaxMhz()"/> changed).</summary>
        public bool TakeMaxChanged()
        {
            bool changed = maxChanged;
            maxChanged = false;
            return changed;
        }

        /// <summary>
        /// Finds the clusters once: null when at least one current frequency is readable, else why not
        /// ("/sys/devices/system/cpu/cpufreq/policy0/scaling_cur_freq: permission denied"). Never throws.
        /// </summary>
        public string Open()
        {
            clusters.Clear();
            Unreadable.Clear();
            Waiting.Clear();
            CapProblem = null;
            string firstError = null;
            try
            {
                string possibleError = null;   // not the reason given: the frequencies' own files are
                int[] possible = ParseCpuList(Text(root + "/possible", ref possibleError));
                if (possible == null || possible.Length == 0)
                {
                    int n = Math.Max(1, Math.Min(64, Environment.ProcessorCount));
                    possible = new int[n];
                    for (int i = 0; i < n; i++) possible[i] = i;
                }

                // The policies: listed, else policyN for each possible CPU N (a policy is named after its first CPU).
                var policies = new List<int>();
                string[] names = files.List(root + "/cpufreq", "policy");
                if (names != null)
                {
                    foreach (string name in names)
                    {
                        int id;
                        if (int.TryParse(name.Substring("policy".Length), NumberStyles.None, CultureInfo.InvariantCulture, out id)) policies.Add(id);
                    }
                }
                if (policies.Count == 0) policies.AddRange(possible);
                policies.Sort();
                var covered = new HashSet<int>();
                foreach (int policy in policies)
                {
                    string dir = root + "/cpufreq/policy" + policy.ToString(CultureInfo.InvariantCulture);
                    string relatedError = null;
                    int[] related = ParseCpuList(Text(dir + "/related_cpus", ref relatedError));
                    if (related == null || related.Length == 0) continue;
                    if (covered.Contains(related[0])) continue;
                    foreach (int cpu in related) covered.Add(cpu);
                    AddCluster(related, new[] { dir, CpuDir(related[0]) }, ref firstError);
                }
                if (ReadableClusters() > 0)
                {
                    Source = "cpufreq/policy*";
                }
                else
                {
                    // No policy readable: each CPU's own cpufreq folder, grouped by its related_cpus (alone when unreadable).
                    covered.Clear();
                    clusters.Clear();
                    Unreadable.Clear();
                    Waiting.Clear();
                    foreach (int cpu in possible)
                    {
                        if (covered.Contains(cpu)) continue;
                        string relatedError = null;
                        int[] related = ParseCpuList(Text(CpuDir(cpu) + "/related_cpus", ref relatedError));
                        if (related == null || related.Length == 0 || Array.IndexOf(related, cpu) < 0) related = new[] { cpu };
                        foreach (int c in related) covered.Add(c);
                        AddCluster(related, new[] { CpuDir(related[0]), CpuDir(cpu) }, ref firstError);
                    }
                    if (ReadableClusters() > 0) Source = "cpu*/cpufreq";
                }
                if (ReadableClusters() == 0)
                {
                    // Nothing answered: no cluster is kept for later either.
                    clusters.Clear();
                    Waiting.Clear();
                }
                clusters.Sort((a, b) => a.Cpus[0].CompareTo(b.Cpus[0]));
                if (CapClusters > 0)
                {
                    foreach (CpuCluster c in clusters)
                    {
                        if (c.NotReadAtOpen && c.CapPath == null) c.CapPath = c.WaitingCapPath;
                    }
                }
                if (clusters.Count > 0 && CapClusters == 0 && CapProblem == null) CapProblem = "no scaling_max_freq found";
                return clusters.Count > 0 ? null : firstError ?? "no cpufreq files found";
            }
            catch (Exception ex)
            {
                clusters.Clear();
                return ex.GetType().Name;
            }
        }

        private int ReadableClusters()
        {
            int n = 0;
            foreach (CpuCluster c in clusters)
            {
                if (!c.NotReadAtOpen) n++;
            }
            return n;
        }

        private string CpuDir(int cpu)
        {
            return root + "/cpu" + cpu.ToString(CultureInfo.InvariantCulture) + "/cpufreq";
        }

        /// <summary>A cluster whose scaling_cur_freq is readable in one of <paramref name="dirs"/>; else one Unreadable entry.</summary>
        private void AddCluster(int[] cpus, string[] dirs, ref string firstError)
        {
            string curPath = null;
            string error = null;
            string busyPath = null, busyError = null;
            foreach (string dir in dirs)
            {
                string path = dir + "/scaling_cur_freq";
                string e = null;
                if (ParseMhz(Text(path, ref e)) > 0)
                {
                    curPath = path;
                    break;
                }
                if (error == null) error = e ?? "no number";
                if (firstError == null) firstError = path + ": " + (e ?? "no number");
                if (busyPath == null && e != null && e != "permission denied" && e != "not found")
                {
                    busyPath = path;
                    busyError = e;
                }
            }
            if (curPath == null)
            {
                if (busyPath != null)
                {
                    // Build 34 review: the file is there but did not answer (an offline cluster's policy is "busy"): read it again each
                    // time instead of leaving the cluster out for the whole start.
                    Waiting.Add(Label(cpus) + " (" + busyError + ")");
                    // Build 35: its cap is read with its frequency, from the same folder ("-" until it answers), when another cluster's
                    // cap was readable (Open sets it at the end).
                    clusters.Add(new CpuCluster { Cpus = cpus, CurPath = busyPath, NotReadAtOpen = true, Dirs = dirs,
                                                  WaitingCapPath = busyPath.Substring(0, busyPath.Length - "scaling_cur_freq".Length) + "scaling_max_freq" });
                    return;
                }
                Unreadable.Add(Label(cpus) + " (" + (error ?? "?") + ")");
                return;
            }
            int max = -1;
            foreach (string dir in dirs)
            {
                string e = null;
                max = ParseMhz(Text(dir + "/cpuinfo_max_freq", ref e));
                if (max > 0) break;
            }
            // Build 35: the cap (scaling_max_freq) next to the readable current frequency.
            string capPath = curPath.Substring(0, curPath.Length - "scaling_cur_freq".Length) + "scaling_max_freq";
            string capError = null;
            if (ParseMhz(Text(capPath, ref capError)) <= 0)
            {
                if (CapProblem == null) CapProblem = capPath + ": " + (capError ?? "no number");
                capPath = null;
            }
            clusters.Add(new CpuCluster { Cpus = cpus, CurPath = curPath, MaxMhz = max > 0 ? max : -1, CapPath = capPath });
        }

        private string Text(string path, ref string error)
        {
            string e;
            string text = files.Read(path, out e);
            if (text == null && error == null) error = e ?? "unreadable";
            return text;
        }

        /// <summary>The current frequency of each cluster in MHz (-1: not readable this time). Never throws.</summary>
        public int[] ReadMhz()
        {
            var mhz = new int[clusters.Count];
            for (int i = 0; i < mhz.Length; i++)
            {
                try
                {
                    string e;
                    CpuCluster c = clusters[i];
                    mhz[i] = ParseMhz(files.Read(c.CurPath, out e));
                    if (mhz[i] > 0 && c.NotReadAtOpen && c.Dirs != null)
                    {
                        // Its first answer: its highest frequency, once.
                        string[] dirs = c.Dirs;
                        c.Dirs = null;
                        foreach (string dir in dirs)
                        {
                            int max = ParseMhz(files.Read(dir + "/cpuinfo_max_freq", out e));
                            if (max <= 0) continue;
                            c.MaxMhz = max;
                            maxChanged = true;
                            break;
                        }
                    }
                }
                catch (Exception)
                {
                    mhz[i] = -1;
                }
            }
            return mhz;
        }

        /// <summary>
        /// Build 35: the cap of each cluster in MHz (scaling_max_freq; -1: not readable this time or not read), or null when no
        /// cluster's cap is read. Never throws.
        /// </summary>
        public int[] ReadCapMhz()
        {
            if (CapClusters == 0) return null;
            var cap = new int[clusters.Count];
            for (int i = 0; i < cap.Length; i++)
            {
                try
                {
                    string e;
                    string path = clusters[i].CapPath;
                    cap[i] = path == null ? -1 : ParseMhz(files.Read(path, out e));
                }
                catch (Exception)
                {
                    cap[i] = -1;
                }
            }
            return cap;
        }

        /// <summary>Build 35: the index of the cluster of <paramref name="cpu"/>, or -1.</summary>
        public int ClusterOf(int cpu)
        {
            for (int i = 0; i < clusters.Count; i++)
            {
                if (Array.IndexOf(clusters[i].Cpus, cpu) >= 0) return i;
            }
            return -1;
        }

        /// <summary>
        /// Build 35: field 39 of a /proc/&lt;pid&gt;/task/&lt;tid&gt;/stat text (<c>processor</c>: the CPU the thread last ran on), or -1.
        /// The fields are counted after the last ')' (a thread name may hold spaces and parentheses).
        /// </summary>
        public static int ParseProcessor(string stat)
        {
            if (stat == null) return -1;
            int close = stat.LastIndexOf(')');
            if (close < 0 || close + 2 >= stat.Length) return -1;
            string[] f = stat.Substring(close + 2).Split(' ');
            // f[0] is field 3 (state), so field 39 is f[36].
            int cpu;
            if (f.Length < 37 || !int.TryParse(f[36], NumberStyles.None, CultureInfo.InvariantCulture, out cpu)) return -1;
            return cpu;
        }

        /// <summary>The highest frequency of each cluster in MHz (-1: not known).</summary>
        public int[] MaxMhz()
        {
            var max = new int[clusters.Count];
            for (int i = 0; i < max.Length; i++) max[i] = clusters[i].MaxMhz;
            return max;
        }

        /// <summary>"0 1 2 3", "0-3", "0-3,7", "4-6\n": the CPUs in order without repeats; null when it is not such a list.</summary>
        public static int[] ParseCpuList(string text)
        {
            if (text == null) return null;
            var cpus = new SortedSet<int>();
            foreach (string part in text.Split(new[] { ' ', ',', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int dash = part.IndexOf('-');
                int from, to;
                if (dash < 0)
                {
                    if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out from)) return null;
                    to = from;
                }
                else if (!int.TryParse(part.Substring(0, dash), NumberStyles.None, CultureInfo.InvariantCulture, out from) ||
                         !int.TryParse(part.Substring(dash + 1), NumberStyles.None, CultureInfo.InvariantCulture, out to) || to < from || to - from > 1024)
                {
                    return null;
                }
                for (int c = from; c <= to; c++) cpus.Add(c);
            }
            if (cpus.Count == 0) return null;
            var result = new int[cpus.Count];
            cpus.CopyTo(result);
            return result;
        }

        /// <summary>A kHz file ("1785600\n") in MHz (1785), or -1.</summary>
        public static int ParseMhz(string text)
        {
            if (text == null) return -1;
            long khz;
            if (!long.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out khz) || khz <= 0) return -1;
            long mhz = khz / 1000;
            return mhz > McvsOffline.Server.Core.Num.IntMax ? -1 : (int)mhz;
        }

        /// <summary>"0-3", "7", "0,2,5-6".</summary>
        public static string Label(int[] cpus)
        {
            if (cpus == null || cpus.Length == 0) return "?";
            var sb = new StringBuilder();
            int i = 0;
            while (i < cpus.Length)
            {
                int j = i;
                while (j + 1 < cpus.Length && cpus[j + 1] == cpus[j] + 1) j++;
                if (sb.Length > 0) sb.Append(',');
                sb.Append(cpus[i].ToString(CultureInfo.InvariantCulture));
                if (j > i) sb.Append('-').Append(cpus[j].ToString(CultureInfo.InvariantCulture));
                i = j + 1;
            }
            return sb.ToString();
        }

        /// <summary>"1785/2400/2995" ("-" for a cluster not read).</summary>
        public static string Join(int[] mhz)
        {
            if (mhz == null) return "?";
            var sb = new StringBuilder();
            for (int i = 0; i < mhz.Length; i++)
            {
                if (i > 0) sb.Append('/');
                sb.Append(mhz[i] > 0 ? mhz[i].ToString(CultureInfo.InvariantCulture) : "-");
            }
            return sb.ToString();
        }

        /// <summary>"permission denied", "not found", or the exception's type name.</summary>
        public static string ErrorText(Exception ex)
        {
            if (ex is UnauthorizedAccessException) return "permission denied";
            if (ex is FileNotFoundException || ex is DirectoryNotFoundException) return "not found";
            return ex == null ? "?" : ex.GetType().Name;
        }
    }

    /// <summary>One reading of the device (immutable): thermal status (-1: not read), headroom (NaN: none), MHz per cluster (null: none).</summary>
    public sealed class DeviceSample
    {
        /// <summary>NaN (the game's trimmed mscorlib has no float.NaN).</summary>
        public const float NoValue = 0f / 0f;

        public DeviceSample(int tick, int thermal, float headroom, int[] mhz)
            : this(tick, thermal, headroom, mhz, null, -1, tick)
        {
        }

        /// <summary>Build 35: with the caps per cluster (null: none), the game thread's CPU (-1: not read) and the headroom's own time.</summary>
        public DeviceSample(int tick, int thermal, float headroom, int[] mhz, int[] capMhz, int gameCpu, int headroomTick)
        {
            Tick = tick;
            Thermal = thermal;
            Headroom = headroom;
            Mhz = mhz;
            CapMhz = capMhz;
            GameCpu = gameCpu;
            HeadroomTick = headroomTick;
        }

        /// <summary>Build 35: scaling_max_freq of each cluster in MHz (-1: not read this time), or null.</summary>
        public int[] CapMhz { get; private set; }

        /// <summary>Build 35: the CPU the game thread last ran on (/proc stat field 39), or -1 (not known or not readable).</summary>
        public int GameCpu { get; private set; }

        /// <summary>Build 35: when the headroom was read (it is read at most every 5 s, so it can be older than the sample).</summary>
        public int HeadroomTick { get; private set; }

        public int Tick { get; private set; }

        public int Thermal { get; private set; }

        public float Headroom { get; private set; }

        public int[] Mhz { get; private set; }
    }

    /// <summary>
    /// Build 34 (issue #21): the device's heat and CPU speed in the diagnostics lines. On the owner's S22 the saves after a match were
    /// 1.5-1.66 times slower in build 33 than in build 32 with the same code, and nothing in the logs said whether the phone was hot
    /// or its CPUs slowed down. The thermal status (<see cref="IThermalSource"/>: Android's PowerManager, API 29+; its headroom on API
    /// 30+) and the current frequency of each CPU cluster (<see cref="CpuFreqReader"/>) are read every <see cref="SampleIntervalMs"/>
    /// and at each hitch (at most once per <see cref="FreshMs"/>) and cached.
    /// <para>
    /// Only the thread bound by <see cref="BindReaderThread"/> reads (the watchdog's: never the game thread): <see cref="Sample"/> and
    /// <see cref="EndPeriod"/> on any other thread read nothing and are counted (<see cref="RefusedCalls"/>). <see cref="Describe"/>
    /// and <see cref="Line"/> only read the cached sample, from any thread. A source that is not available or fails is said once (one
    /// <see cref="Note"/> line) and not tried again. Per match period (the watchdog's "frames:" lines) it keeps the thermal status at
    /// the start, at the end and the highest seen, and the mean and lowest frequency of each cluster.
    /// </para>
    /// </summary>
    public sealed class DeviceMonitor
    {
        /// <summary>How often the watchdog reads the device (the cached sample is at most this old).</summary>
        public const int SampleIntervalMs = 5000;

        /// <summary>A hitch, a stall or a period's end reads again when the cached sample is older than this.</summary>
        public const int FreshMs = 1000;

        /// <summary>getThermalHeadroom at most this often (Android returns NaN when it is called much faster than once a second).</summary>
        public const int HeadroomIntervalMs = 5000;

        /// <summary>getThermalHeadroom's forecast: 0, the headroom now.</summary>
        public const int HeadroomForecastSeconds = 0;

        /// <summary>This many NaN headrooms in a row: not supported on this device, not asked again.</summary>
        public const int HeadroomNanLimit = 3;

        private readonly IThermalSource thermal;
        private readonly CpuFreqReader cpu;
        private volatile int readerThread;
        private int refused;
        private bool opened;                       // reader thread only
        private volatile bool thermalOn;
        private volatile bool headroomOn;
        private volatile bool cpuOn;
        private volatile string thermalProblem;
        private volatile string cpuProblem;
        private volatile int[] maxMhz;
        private int lastHeadroomTick;              // reader thread only
        private bool headroomEverRead;             // reader thread only
        private float lastHeadroom = DeviceSample.NoValue;    // reader thread only
        private int headroomNans;                  // reader thread only
        private volatile DeviceSample current;
        private volatile int highestThermal = -1;
        private int samples;

        // The current period (reader thread only).
        private int periodStartThermal = -1;
        private int periodHighestThermal = -1;
        private long[] periodMhzSum;
        private int[] periodMhzMin;
        private int[] periodMhzCount;
        private int periodReads;
        private int[] periodCapMin;                // build 35: the lowest cap per cluster (-1: none read)
        private int[] periodGameCpu;               // build 35: readings with the game thread on each cluster; the last slot: another CPU or not read
        private bool gameCpuOn;                    // reader thread only: GameThreadTid and the files are there

        // Build 38: the window since the last status line (written on the reader thread, taken by the status line's thread; under windowGate).
        private readonly object windowGate = new object();
        private long[] windowMhzSum;
        private int[] windowMhzCount;
        private int[] windowCapMin;
        private int windowReads;
        private int windowGameReads;               // readings with the game thread's CPU known
        private int windowGameTop;                 // of those, on the last (fastest) cluster

        public DeviceMonitor(IThermalSource thermal, CpuFreqReader cpu)
        {
            this.thermal = thermal;
            this.cpu = cpu;
        }

        /// <summary>The one-time line and the "not read any more" lines ("[watchdog] device: ..."); the watchdog sets its own when null.</summary>
        public Action<string> Note { get; set; }

        /// <summary>
        /// Build 35: the game thread's kernel id (0: not known yet); the watchdog sets it at its start. With it each reading also takes
        /// the CPU the game thread last ran on (field 39 of /proc/self/task/&lt;tid&gt;/stat, through the CPU reader's files): one small
        /// read more per reading, on the reader thread. Null: not read.
        /// </summary>
        public Func<int> GameThreadTid { get; set; }

        /// <summary>Calls of <see cref="Sample"/> or <see cref="EndPeriod"/> from a thread other than the reader's (nothing was read).</summary>
        public int RefusedCalls
        {
            get { return Interlocked.CompareExchange(ref refused, 0, 0); }
        }

        /// <summary>Readings taken so far.</summary>
        public int Samples
        {
            get { return Interlocked.CompareExchange(ref samples, 0, 0); }
        }

        /// <summary>The latest reading, or null.</summary>
        public DeviceSample Current
        {
            get { return current; }
        }

        /// <summary>The calling thread becomes the only one that reads the device (the watchdog calls it once, on its own thread).</summary>
        public void BindReaderThread()
        {
            readerThread = Thread.CurrentThread.ManagedThreadId;
        }

        private bool OnReaderThread()
        {
            int reader = readerThread;
            if (reader != 0 && reader == Thread.CurrentThread.ManagedThreadId) return true;
            Interlocked.Increment(ref refused);
            return false;
        }

        /// <summary>
        /// Reader thread only: reads the device when the cached sample is older than <see cref="SampleIntervalMs"/> (or, with
        /// <paramref name="fresh"/>, <see cref="FreshMs"/>). True when it read. Another thread: false, nothing read. Never throws.
        /// </summary>
        public bool Sample(int now, bool fresh)
        {
            if (!OnReaderThread()) return false;
            try
            {
                if (!opened) Open();
                DeviceSample last = current;
                if (last != null && unchecked(now - last.Tick) < (fresh ? FreshMs : SampleIntervalMs)) return false;
                // Build 38 review: a read only a hitch asked for (the regular one was not due) stays out of the status line's window,
                // whose "the game thread on cluster N in X of Y reads" would otherwise lean toward moments the game thread is blocked.
                Read(now, !(fresh && last != null && unchecked(now - last.Tick) < SampleIntervalMs));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void Open()
        {
            opened = true;
            string thermalText;
            if (thermal == null)
            {
                thermalProblem = "no thermal source on this platform";
                thermalText = "thermal status not available (" + thermalProblem + ")";
            }
            else
            {
                string problem;
                try
                {
                    problem = thermal.Open();
                }
                catch (Exception ex)
                {
                    problem = ex.GetType().Name + (string.IsNullOrEmpty(ex.Message) ? "" : ": " + ex.Message);
                }
                if (problem == null)
                {
                    thermalOn = true;
                    headroomOn = thermal.HasHeadroom;
                    thermalText = "thermal status from " + (thermal.Name ?? "the platform") +
                                  (headroomOn ? ", headroom (1.0: severe throttling) from getThermalHeadroom(" +
                                                HeadroomForecastSeconds.ToString(CultureInfo.InvariantCulture) + ")" : ", no headroom (needs Android 11, API 30)");
                }
                else
                {
                    thermalProblem = problem;
                    thermalText = "thermal status not available (" + problem + ")";
                }
            }
            string cpuText;
            if (cpu == null)
            {
                cpuProblem = "no CPU frequency files on this platform";
                cpuText = "CPU frequencies not read (" + cpuProblem + ")";
            }
            else
            {
                string problem = cpu.Open();
                if (problem == null)
                {
                    cpuOn = true;
                    int[] max = cpu.MaxMhz();
                    maxMhz = max;
                    var labels = new List<string>();
                    foreach (CpuCluster c in cpu.Clusters) labels.Add(c.Label);
                    int caps = cpu.CapClusters;
                    cpuText = "CPU frequencies of " + cpu.Clusters.Count.ToString(CultureInfo.InvariantCulture) + (cpu.Clusters.Count == 1 ? " cluster" : " clusters") +
                              " (cpu " + string.Join(", ", labels.ToArray()) + "; at most " + CpuFreqReader.Join(max) + " MHz) from " + cpu.Source + "/scaling_cur_freq" +
                              // Build 35: the cap now (scaling_max_freq), to tell throttling from low demand.
                              (caps == cpu.Clusters.Count ? ", their caps now from scaling_max_freq"
                               : caps > 0 ? ", the caps now of " + caps.ToString(CultureInfo.InvariantCulture) + " from scaling_max_freq (" + cpu.CapProblem + ")"
                               : "; caps not readable (" + (cpu.CapProblem ?? "?") + ")") +
                              (cpu.Unreadable.Count > 0 ? "; not readable: cpu " + string.Join(", ", cpu.Unreadable.ToArray()) : "") +
                              (cpu.Waiting.Count > 0 ? "; not answering now, read again each time (its CPUs offline?): cpu " + string.Join(", ", cpu.Waiting.ToArray()) : "");
                    if (GameThreadTid != null)
                    {
                        gameCpuOn = true;
                        cpuText += "; the game thread's CPU from /proc/self/task/<tid>/stat (field 39)";
                    }
                }
                else
                {
                    cpuProblem = problem;
                    cpuText = "CPU frequencies not readable (" + problem + ")";
                }
            }
            Say("[watchdog] device: " + thermalText + "; " + cpuText + "; " +
                (thermalOn || cpuOn ? "read every " + (SampleIntervalMs / 1000).ToString(CultureInfo.InvariantCulture) +
                                      " s and at each hitch, by the watchdog thread only" : "nothing is shown"));
        }

        private void Read(int now, bool inWindow)
        {
            int status = -1;
            float headroom = DeviceSample.NoValue;
            if (thermalOn)
            {
                try
                {
                    status = thermal.Status();
                }
                catch (Exception ex)
                {
                    thermalOn = false;
                    headroomOn = false;
                    thermalProblem = "getCurrentThermalStatus failed: " + ex.GetType().Name;
                    Say("[watchdog] device: getCurrentThermalStatus failed (" + ex.GetType().Name + (string.IsNullOrEmpty(ex.Message) ? "" : ": " + ex.Message) +
                        "): the thermal status is not read any more");
                }
            }
            if (headroomOn)
            {
                if (!headroomEverRead || unchecked(now - lastHeadroomTick) >= HeadroomIntervalMs)
                {
                    headroomEverRead = true;
                    lastHeadroomTick = now;
                    try
                    {
                        float h = thermal.Headroom(HeadroomForecastSeconds);
                        if (float.IsNaN(h) || float.IsInfinity(h))
                        {
                            if (++headroomNans >= HeadroomNanLimit)
                            {
                                headroomOn = false;
                                Say("[watchdog] device: getThermalHeadroom gave no value " + HeadroomNanLimit.ToString(CultureInfo.InvariantCulture) +
                                    " times in a row (not supported on this device): the headroom is not read any more");
                            }
                            h = DeviceSample.NoValue;
                        }
                        else
                        {
                            headroomNans = 0;
                        }
                        lastHeadroom = h;
                    }
                    catch (Exception ex)
                    {
                        headroomOn = false;
                        lastHeadroom = DeviceSample.NoValue;
                        Say("[watchdog] device: getThermalHeadroom failed (" + ex.GetType().Name + "): the headroom is not read any more");
                    }
                }
                headroom = lastHeadroom;
            }
            int[] mhz = null, caps = null;
            int gameCpu = -1;
            if (cpuOn)
            {
                mhz = cpu.ReadMhz();
                if (cpu.TakeMaxChanged()) maxMhz = cpu.MaxMhz();
                caps = cpu.ReadCapMhz();
                if (gameCpuOn) gameCpu = ReadGameCpu();
            }
            var sample = new DeviceSample(now, status, headroom, mhz, caps, gameCpu, headroomEverRead ? lastHeadroomTick : now);
            current = sample;
            Interlocked.Increment(ref samples);
            if (status > highestThermal) highestThermal = status;
            AddToPeriod(sample, inWindow);
        }

        /// <summary>Build 35, reader thread: the CPU the game thread last ran on, or -1 (no tid yet, the file not readable). Never throws.</summary>
        private int ReadGameCpu()
        {
            try
            {
                Func<int> tid = GameThreadTid;
                int id = tid == null ? 0 : tid();
                if (id <= 0) return -1;
                string error;
                return CpuFreqReader.ParseProcessor(cpu.Files.Read("/proc/self/task/" + id.ToString(CultureInfo.InvariantCulture) + "/stat", out error));
            }
            catch (Exception)
            {
                return -1;
            }
        }

        private void AddToWindow(DeviceSample s)
        {
            lock (windowGate)
            {
                windowReads++;
                if (s.Mhz != null)
                {
                    if (windowMhzSum == null || windowMhzSum.Length != s.Mhz.Length)
                    {
                        windowMhzSum = new long[s.Mhz.Length];
                        windowMhzCount = new int[s.Mhz.Length];
                    }
                    for (int i = 0; i < s.Mhz.Length; i++)
                    {
                        if (s.Mhz[i] <= 0) continue;
                        windowMhzSum[i] += s.Mhz[i];
                        windowMhzCount[i]++;
                    }
                }
                if (s.CapMhz != null)
                {
                    if (windowCapMin == null || windowCapMin.Length != s.CapMhz.Length)
                    {
                        windowCapMin = new int[s.CapMhz.Length];
                        for (int i = 0; i < windowCapMin.Length; i++) windowCapMin[i] = -1;
                    }
                    for (int i = 0; i < s.CapMhz.Length; i++)
                    {
                        int v = s.CapMhz[i];
                        if (v > 0 && (windowCapMin[i] < 0 || v < windowCapMin[i])) windowCapMin[i] = v;
                    }
                }
                if (gameCpuOn && cpu != null && s.GameCpu >= 0)
                {
                    int cluster = cpu.ClusterOf(s.GameCpu);
                    if (cluster >= 0)
                    {
                        windowGameReads++;
                        if (cluster == cpu.Clusters.Count - 1) windowGameTop++;
                    }
                }
            }
        }

        /// <summary>
        /// Build 38 (the build-37 report, item 8: one cap reading per minute, so a window's frame times could not be put next to its
        /// clocks): the readings since the last call, for the status line's frames part, then a new window. Any thread (the status
        /// line's); only the counters are read. "cpu since the last status line (12 reads): MHz mean 1069/1643/1805, lowest cap
        /// 1363/1555/1843, the game thread on cluster 7 in 9 of 12 reads (75%)"; null when the CPU is not read on this device.
        /// </summary>
        public string TakeWindow()
        {
            if (!cpuOn || cpu == null) return null;
            lock (windowGate)
            {
                try
                {
                    var sb = new StringBuilder("cpu since the last status line (");
                    sb.Append(windowReads.ToString(CultureInfo.InvariantCulture)).Append(windowReads == 1 ? " read)" : " reads)");
                    if (windowReads == 0) return sb.Append(": no reading").ToString();
                    sb.Append(':');
                    if (windowMhzCount != null)
                    {
                        var mean = new int[windowMhzCount.Length];
                        for (int i = 0; i < mean.Length; i++) mean[i] = windowMhzCount[i] > 0 ? (int)(windowMhzSum[i] / windowMhzCount[i]) : -1;
                        sb.Append(" MHz mean ").Append(CpuFreqReader.Join(mean));
                    }
                    else
                    {
                        sb.Append(" MHz not read");
                    }
                    if (windowCapMin != null) sb.Append(", lowest cap ").Append(CpuFreqReader.Join(windowCapMin));
                    if (gameCpuOn && cpu.Clusters.Count > 0)
                    {
                        // Build 39 (the device report's 5.2 item 16: "(11 reads) ... in 1 of 9 reads" was not explained): the reads that knew
                        // the game thread's CPU, then how many of them found it on the fastest cluster.
                        sb.Append(", the game thread's CPU known in ").Append(windowGameReads.ToString(CultureInfo.InvariantCulture)).Append(" of ")
                          .Append(windowReads.ToString(CultureInfo.InvariantCulture)).Append(windowReads == 1 ? " read" : " reads")
                          .Append(", on cluster ").Append(cpu.Clusters[cpu.Clusters.Count - 1].Label).Append(" in ")
                          .Append(windowGameTop.ToString(CultureInfo.InvariantCulture)).Append(" of them");
                        if (windowGameReads > 0) sb.Append(" (").Append((windowGameTop * 100 / windowGameReads).ToString(CultureInfo.InvariantCulture)).Append("%)");
                    }
                    return sb.ToString();
                }
                finally
                {
                    windowMhzSum = null;
                    windowMhzCount = null;
                    windowCapMin = null;
                    windowReads = 0;
                    windowGameReads = 0;
                    windowGameTop = 0;
                }
            }
        }

        private void AddToPeriod(DeviceSample s, bool inWindow)
        {
            if (inWindow) AddToWindow(s);
            periodReads++;
            if (s.Thermal > periodHighestThermal) periodHighestThermal = s.Thermal;
            if (s.CapMhz != null)
            {
                if (periodCapMin == null || periodCapMin.Length != s.CapMhz.Length)
                {
                    periodCapMin = new int[s.CapMhz.Length];
                    for (int i = 0; i < periodCapMin.Length; i++) periodCapMin[i] = -1;
                }
                for (int i = 0; i < s.CapMhz.Length; i++)
                {
                    int v = s.CapMhz[i];
                    if (v > 0 && (periodCapMin[i] < 0 || v < periodCapMin[i])) periodCapMin[i] = v;
                }
            }
            if (gameCpuOn && cpu != null)
            {
                int n = cpu.Clusters.Count;
                if (periodGameCpu == null || periodGameCpu.Length != n + 1) periodGameCpu = new int[n + 1];
                int cluster = s.GameCpu < 0 ? -1 : cpu.ClusterOf(s.GameCpu);
                periodGameCpu[cluster < 0 ? n : cluster]++;
            }
            if (s.Mhz == null) return;
            if (periodMhzSum == null || periodMhzSum.Length != s.Mhz.Length)
            {
                periodMhzSum = new long[s.Mhz.Length];
                periodMhzMin = new int[s.Mhz.Length];
                periodMhzCount = new int[s.Mhz.Length];
            }
            for (int i = 0; i < s.Mhz.Length; i++)
            {
                int v = s.Mhz[i];
                if (v <= 0) continue;
                periodMhzSum[i] += v;
                if (periodMhzCount[i] == 0 || v < periodMhzMin[i]) periodMhzMin[i] = v;
                periodMhzCount[i]++;
            }
        }

        private void StartPeriod()
        {
            DeviceSample s = current;
            periodStartThermal = s == null ? -1 : s.Thermal;
            periodHighestThermal = periodStartThermal;
            periodMhzSum = null;
            periodMhzMin = null;
            periodMhzCount = null;
            periodReads = 0;
            periodCapMin = null;
            periodGameCpu = null;
        }

        /// <summary>
        /// Reader thread only, when the match period changes: reads the device again (when the cached sample is older than
        /// <see cref="FreshMs"/>), returns the ended period's part for its closing line ("device: thermal none at the start, light at
        /// the end, highest light; cpu MHz mean 1601/2104/2510, lowest 1209/1478/1478 of 1785/2496/3000 (37 reads)") and starts the
        /// next period. <paramref name="first"/>: only starts the first period (returns null). Null too when nothing is readable on this
        /// device, and on another thread (nothing read).
        /// </summary>
        public string EndPeriod(int now, bool first)
        {
            if (!OnReaderThread()) return null;
            try
            {
                if (first)
                {
                    StartPeriod();
                    return null;
                }
                Sample(now, true);
                string text = DescribePeriod();
                StartPeriod();
                return text;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private string DescribePeriod()
        {
            DeviceSample end = current;
            var sb = new StringBuilder("device: ");
            if (end == null || !(thermalOn || cpuOn || end.Thermal >= 0 || end.Mhz != null || periodHighestThermal >= 0 || periodMhzCount != null))
                return null;   // nothing readable on this device: the one-time line said so
            if (end.Thermal >= 0 || periodHighestThermal >= 0)
            {
                sb.Append("thermal ").Append(ThermalJni.StatusName(periodStartThermal)).Append(" at the start, ")
                  .Append(ThermalJni.StatusName(end.Thermal)).Append(" at the end, highest ").Append(ThermalJni.StatusName(periodHighestThermal));
                if (!float.IsNaN(end.Headroom)) sb.Append(", headroom ").Append(Headroom(end.Headroom)).Append(" at the end");
            }
            else
            {
                sb.Append("thermal not read");
            }
            sb.Append("; ");
            if (periodMhzCount != null)
            {
                var mean = new int[periodMhzCount.Length];
                var low = new int[periodMhzCount.Length];
                for (int i = 0; i < mean.Length; i++)
                {
                    mean[i] = periodMhzCount[i] > 0 ? (int)(periodMhzSum[i] / periodMhzCount[i]) : -1;
                    low[i] = periodMhzCount[i] > 0 ? periodMhzMin[i] : -1;
                }
                sb.Append("cpu MHz mean ").Append(CpuFreqReader.Join(mean)).Append(", lowest ").Append(CpuFreqReader.Join(low))
                  .Append(" of ").Append(CpuFreqReader.Join(maxMhz));
                if (periodCapMin != null) sb.Append(", lowest cap ").Append(CpuFreqReader.Join(periodCapMin));
            }
            else
            {
                sb.Append("cpu MHz not read");
            }
            string onClusters = GameCpuCounts(periodGameCpu);
            if (onClusters != null) sb.Append("; the game thread's CPU per read: ").Append(onClusters);
            sb.Append(" (").Append(periodReads.ToString(CultureInfo.InvariantCulture)).Append(periodReads == 1 ? " read)" : " reads)");
            return sb.ToString();
        }

        /// <summary>
        /// The cached reading for a HITCH or STALL snapshot (any thread; the watchdog reads it fresh first): "device: thermal light,
        /// headroom 0.62; cpu MHz 1785/2400/2995 of 1785/2496/3000 (read 0.3 s ago)".
        /// </summary>
        public string Line(int now)
        {
            DeviceSample s = current;
            if (s == null) return "device: not read yet";
            var sb = new StringBuilder("device: ");
            if (s.Thermal >= 0)
            {
                sb.Append("thermal ").Append(ThermalJni.StatusName(s.Thermal));
                if (!float.IsNaN(s.Headroom))
                {
                    sb.Append(", headroom ").Append(Headroom(s.Headroom));
                    // Build 35: the headroom is read at most every 5 s; when it is a second or more older than the rest, its own age.
                    if (unchecked(s.Tick - s.HeadroomTick) >= FreshMs) sb.Append(" (read ").Append(Ago(now, s.HeadroomTick)).Append(" s ago)");
                }
            }
            else
            {
                sb.Append("thermal ").Append(thermalProblem != null ? "not available (" + thermalProblem + ")" : "not read");
            }
            sb.Append("; ");
            if (s.Mhz != null)
            {
                sb.Append("cpu MHz ").Append(CpuFreqReader.Join(s.Mhz)).Append(" of ").Append(CpuFreqReader.Join(maxMhz));
                if (s.CapMhz != null) sb.Append(", cap ").Append(CpuFreqReader.Join(s.CapMhz));
            }
            else
            {
                sb.Append("cpu MHz ").Append(cpuProblem != null ? "not readable (" + cpuProblem + ")" : "not read");
            }
            if (gameCpuOn && s.Mhz != null)
            {
                int cluster = s.GameCpu < 0 ? -1 : cpu.ClusterOf(s.GameCpu);
                sb.Append("; game thread on cpu ").Append(s.GameCpu < 0 ? "?" : s.GameCpu.ToString(CultureInfo.InvariantCulture));
                if (cluster >= 0) sb.Append(" (cluster ").Append(cpu.Clusters[cluster].Label).Append(')');
            }
            sb.Append(" (read ").Append(Ago(now, s.Tick)).Append(" s ago)");
            return sb.ToString();
        }

        /// <summary>The status line's part (any thread, the cached reading only): <see cref="Line"/> and the highest thermal status of this start.</summary>
        public string Describe()
        {
            DeviceSample s = current;
            if (s == null) return "device: not read yet (the watchdog reads it every " + (SampleIntervalMs / 1000).ToString(CultureInfo.InvariantCulture) + " s)";
            string line = Line(Environment.TickCount);
            int highest = highestThermal;
            return highest >= 0 ? line + "; highest thermal status this start: " + ThermalJni.StatusName(highest) : line;
        }

        /// <summary>"0.3": seconds from <paramref name="tick"/> to <paramref name="now"/>, one decimal (0 when negative).</summary>
        private static string Ago(int now, int tick)
        {
            return (Math.Max(0, unchecked(now - tick)) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Build 35: "cluster 0-3 2, cluster 4-6 30, cluster 7 21, not known 1" (the readings with the game thread on each cluster,
        /// clusters with none left out; "not known": no tid yet, the stat not readable, or a CPU of no cluster), or null when the game
        /// thread's CPU is not read.
        /// </summary>
        private string GameCpuCounts(int[] counts)
        {
            if (counts == null || cpu == null) return null;
            var parts = new List<string>();
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] == 0) continue;
                string label = i < cpu.Clusters.Count ? "cluster " + cpu.Clusters[i].Label : "not known";
                parts.Add(label + " " + counts[i].ToString(CultureInfo.InvariantCulture));
            }
            return parts.Count == 0 ? null : string.Join(", ", parts.ToArray());
        }

        private static string Headroom(float h)
        {
            return h.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void Say(string line)
        {
            try
            {
                Action<string> note = Note;
                if (note != null) note(line);
            }
            catch (Exception)
            {
            }
        }
    }
}
