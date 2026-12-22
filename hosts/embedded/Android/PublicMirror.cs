// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent file logic (compiled into the net8 tests too); the Android parts (SDK level, the Download folder, the
// media scan over JNI) are passed in by AndroidPlatform.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using McvsOffline.Server.Core.Storage;

namespace McvsOffline.Embedded.Android
{
    /// <summary>
    /// Copies of our logs and crash files in Download/MCVS-Offline/, readable on the phone with the Files app (no PC, no
    /// adb): on Android 11 and later other apps cannot open Android/data. The game targets SDK 29 and has no storage
    /// permission, but MediaProvider lets an app create files (any MIME type) and sub-folders in Download/ by direct path;
    /// a file whose database row already exists (left by an earlier install, now owned by nobody) gives EEXIST, so every
    /// session writes its own names: <c>&lt;yyyyMMdd-HHmmss&gt;-bootstrap.log.txt</c>, ... Only Android 11+ (SDK 30); any failure
    /// gives one log line and turns the mirror off for the session, except a folder that is gone (build 37: created again, at
    /// most <see cref="MaxRecreates"/> times per session). Background thread only; the crash path copies its
    /// file synchronously without waiting for the periodic copy.
    /// <para>
    /// The 0-byte uploads (design §7.5, D7): a file created through FUSE gets a MediaStore row with <c>IS_PENDING=1</c> and no
    /// <c>_size</c>, closing it tells MediaProvider nothing, and an in-place <c>O_TRUNC</c> rewrite leaves a stale (or 0) size. So
    /// every copy is written to a new <c>&lt;dest&gt;.&lt;n&gt;.tmp</c>, the old copy is deleted and the temp file renamed over it
    /// (libc rename), and one media scan per copy cycle (<c>MediaScannerConnection.scanFile</c>, no permission needed) clears
    /// <c>IS_PENDING</c> and records the real size. Besides the current logs it mirrors their rotated <c>.1</c> files (once per
    /// rotation), <c>unknown-endpoints.jsonl</c> (as <c>.jsonl.txt</c>), and this session's <c>threaddump-*</c>,
    /// <c>exception-*</c> and <c>exit-*-anr</c> files (crash and exception files are redacted when written). Every file is copied
    /// again while its size or time changes: a thread dump is written for up to 10 s after it is created and an ANR trace (up to
    /// 8 MB) is streamed in by the exit-reasons thread while the first cycles run, so a copy taken early would stay truncated.
    /// It keeps the sessions of the kept starts (<see cref="KeepSessions"/>: settings logging.keepStarts + 1, LogRetention), the
    /// crash/thread-dump/exception/exit copies made since the oldest kept start (<see cref="DiagnosticsBeforeUtc"/>) and at most 20
    /// of them, and deletes leftover <c>*.tmp</c> files of a killed copy. Copies left by an earlier install are not ours any more:
    /// they stay (counted, never a prompt).
    /// </para>
    /// </summary>
    internal sealed class PublicMirror
    {
        public const string FolderName = "MCVS-Offline";
        private const long TailBytes = 2L * 1024 * 1024;
        private const long DiagnosticBytes = 1024 * 1024;
        private const long CrashBytes = 256 * 1024;
        public const int KeepDiagnostics = 20;
        private const int IntervalMs = 30000;

        /// <summary>Prefixes of the single-file diagnostics copied under their own names (pruned to <see cref="KeepDiagnostics"/>).</summary>
        private static readonly string[] DiagnosticPrefixes = { "crash-", "threaddump-", "exception-", "exit-" };

        private readonly string[] sources;
        private readonly string logsDir;
        private readonly string sessionPrefix;
        private readonly DateTime sessionStartUtc;
        private readonly Dictionary<string, string> copied = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<string> changed = new List<string>();
        private readonly HashSet<string> written = new HashSet<string>(StringComparer.Ordinal);
        private readonly object gate = new object();
        private readonly Action<string> log;
        private volatile string directory;
        private volatile bool disabled;
        private volatile string state = "starting";
        private int tempCounter;
        private int copies;
        private int lastCopyTick;

        /// <param name="sources">The current log files (bootstrap.log, server.log, game.log), existing or not.</param>
        /// <param name="logsDir">McvsOffline/logs: rotated files, unknown endpoints, crash and thread-dump files.</param>
        public PublicMirror(string[] sources, string logsDir, Action<string> log)
        {
            this.sources = sources ?? new string[0];
            this.logsDir = logsDir;
            this.log = log ?? (s => { });
            sessionStartUtc = DateTime.UtcNow;
            sessionPrefix = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-";
            SdkInt = () => 0;
            DownloadsDir = () => null;
            KeepSessions = McvsOffline.Embedded.Diagnostics.LogRetention.DefaultKeepStarts + 1;
        }

        /// <summary>Sessions kept, this one included (logging.keepStarts + 1; at least 1). Set before <see cref="Start"/>.</summary>
        public int KeepSessions { get; set; }

        /// <summary>
        /// The clock went back (LogRetention): no session is deleted at this start, since neither their names nor their write
        /// times say which ones are the kept starts. Set before <see cref="Start"/>.
        /// </summary>
        public bool KeepAllSessions { get; set; }

        /// <summary>
        /// Crash/thread-dump/exception/exit copies last written before this go first (the start of the oldest kept start); null:
        /// only the count cap <see cref="KeepDiagnostics"/>. Set before <see cref="Start"/>.
        /// </summary>
        public DateTime? DiagnosticsBeforeUtc { get; set; }

        /// <summary>Build.VERSION.SDK_INT (the mirror runs on 30 and later).</summary>
        public Func<int> SdkInt { get; set; }

        /// <summary>The public Download folder.</summary>
        public Func<string> DownloadsDir { get; set; }

        /// <summary>Asks the media scanner to (re)index these paths; may be null (no scan).</summary>
        public Action<string[]> Scan { get; set; }

        /// <summary>The folder, once it is known to be writable.</summary>
        public string Directory { get { return directory; } }

        /// <summary>This session's file name prefix ("yyyyMMdd-HHmmss-").</summary>
        public string SessionPrefix { get { return sessionPrefix; } }

        /// <summary>One line for the settings page: "active, 3 files, last copy 12 s ago", "starting", or "off: ...".</summary>
        public string Describe()
        {
            if (directory == null || disabled) return state;
            int last = lastCopyTick;
            string age = last == 0 ? "no copy yet" : "last copy " + ((Environment.TickCount - last) / 1000).ToString(CultureInfo.InvariantCulture) + " s ago";
            int now = CopiesOnDemand;
            // Build 41 (the tester's build-40 report, 6.10): singular for 1.
            return "active, " + copies.ToString(CultureInfo.InvariantCulture) + (copies == 1 ? " file, " : " files, ") + age +
                   (now > 0 ? ", " + now.ToString(CultureInfo.InvariantCulture) + (now == 1 ? " copy" : " copies") + " at an exit, a settings save or a pause" : "");
        }

        public void Start()
        {
            var thread = new Thread(Run);
            thread.IsBackground = true;
            thread.Name = "mcvs-mirror";
            thread.Start();
        }

        /// <summary>Crash path: copy one file now, unless the periodic copy holds the lock (then nothing waits).</summary>
        public void CopyCrashFile(string path)
        {
            if (disabled || directory == null || path == null) return;
            bool taken = false;
            try
            {
                Monitor.TryEnter(gate, ref taken);
                if (!taken) return;
                string name = Path.GetFileName(path);
                CopyIfChanged(path, name.EndsWith(".txt", StringComparison.Ordinal) ? name : name + ".txt", CrashBytes);
                CopyAll();
            }
            catch (Exception)
            {
            }
            finally
            {
                if (taken) Monitor.Exit(gate);
            }
        }

        private int copiesOnDemand;

        /// <summary>Build 38: <see cref="CopyNow"/> calls that copied (the page's status line).</summary>
        public int CopiesOnDemand { get { return Interlocked.CompareExchange(ref copiesOnDemand, 0, 0); } }

        /// <summary>
        /// Build 38 (the build-37 report: the copies ran on a 30 s timer only, so every start's last seconds, its last page save,
        /// restart and exit among them, were missing from Download/): one copy cycle now, from any thread, waiting at most
        /// <paramref name="budgetMs"/> for the periodic cycle's lock (0: no wait). The exit's "flush the logs" step, each settings
        /// save of the page and the start of each pause call it after the logs are flushed. False when the mirror is off, the lock
        /// was not free in time or the copy failed (a failure is left to the next periodic cycle, which recreates a folder that is
        /// gone or turns the mirror off). Never throws.
        /// </summary>
        public bool CopyNow(int budgetMs)
        {
            if (disabled || directory == null) return false;
            bool taken = false;
            try
            {
                // The game's trimmed mscorlib has only TryEnter(object, ref bool): poll it until the budget is spent.
                int start = Environment.TickCount;
                for (;;)
                {
                    Monitor.TryEnter(gate, ref taken);
                    if (taken || unchecked(Environment.TickCount - start) >= budgetMs) break;
                    Thread.Sleep(10);
                }
                if (!taken) return false;
                CopyAll();
                Interlocked.Increment(ref copiesOnDemand);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (taken) Monitor.Exit(gate);
            }
        }

        private void Run()
        {
            if (!Open()) return;
            while (!disabled)
            {
                CopyCycle();
                Thread.Sleep(IntervalMs);
            }
        }

        /// <summary>The folder was recreated at most this many times per session (build 37); a folder gone again after that turns the mirror off.</summary>
        public const int MaxRecreates = 3;

        private int recreates;

        /// <summary>Folder recreations so far (tests).</summary>
        public int Recreates { get { return recreates; } }

        /// <summary>
        /// One periodic cycle (tests call it after <see cref="Open"/>). Build 37: the owner's build-36 log had "[mirror] copy failed,
        /// stopping: DirectoryNotFoundException" a minute after the start (the folder was gone, why is not known) and no copy for the
        /// rest of the session. A folder that is gone is now created again, once per cycle and at most <see cref="MaxRecreates"/>
        /// times per session, and every file is copied again; any other failure still turns the mirror off. Never throws.
        /// </summary>
        public void CopyCycle()
        {
            if (disabled) return;
            try
            {
                lock (gate) CopyAll();
            }
            catch (Exception ex)
            {
                string folder = directory;
                bool gone = ex is DirectoryNotFoundException || (folder != null && !System.IO.Directory.Exists(folder));
                if (gone && recreates < MaxRecreates && Recreate())
                {
                    recreates++;
                    log("[mirror] the folder was gone: recreated (" + recreates.ToString(CultureInfo.InvariantCulture) + " of at most " +
                        MaxRecreates.ToString(CultureInfo.InvariantCulture) + " per session); every file is copied again");
                    return;
                }
                disabled = true;
                state = "off: copy failed (" + ex.GetType().Name + (gone ? ", the folder was gone" + (recreates >= MaxRecreates ? " again" : "") : "") + ")";
                log("[mirror] copy failed, stopping: " + ex.GetType().Name + ": " + ex.Message +
                    (gone && recreates >= MaxRecreates ? " (the folder was gone again after " + recreates.ToString(CultureInfo.InvariantCulture) + " recreations)" : ""));
            }
        }

        /// <summary>Creates the folder again with its session probe; forgets what was copied (the copies went with the folder). False on any failure.</summary>
        private bool Recreate()
        {
            try
            {
                string target = directory;
                if (target == null) return false;
                lock (gate)
                {
                    System.IO.Directory.CreateDirectory(target);
                    copied.Clear();
                    written.Clear();
                    changed.Clear();
                    copies = 0;
                    WriteThroughTemp(Path.Combine(target, sessionPrefix + "session.txt"),
                                     System.Text.Encoding.UTF8.GetBytes("MCVS Encore session " + sessionPrefix.TrimEnd('-') + " (the folder was recreated)\n"));
                    CopyAll();
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Creates the folder and the session probe; false (and the mirror off) when Download/ is not writable.</summary>
        public bool Open()
        {
            try
            {
                int sdk = SdkInt();
                if (sdk < 30)
                {
                    state = "off: Android API " + sdk.ToString(CultureInfo.InvariantCulture) + " (< 30)";
                    log("[mirror] Android API " + sdk.ToString(CultureInfo.InvariantCulture) + " (< 30): no copy of the logs in Download/");
                    disabled = true;
                    return false;
                }
                string downloads = DownloadsDir();
                if (string.IsNullOrEmpty(downloads)) throw new IOException("the Download folder is unknown");
                string target = Path.Combine(downloads, FolderName);
                System.IO.Directory.CreateDirectory(target);
                lock (gate)
                {
                    DeleteLeftoverTemps(target);
                    // Probe: creating a file is the operation that MediaProvider may refuse.
                    WriteThroughTemp(Path.Combine(target, sessionPrefix + "session.txt"),
                                     System.Text.Encoding.UTF8.GetBytes("MCVS Encore session " + sessionPrefix.TrimEnd('-') + "\n"));
                    directory = target;
                    Prune();
                    RescanPreviousSession();
                    FlushScan();
                }
                state = "active";
                log("[mirror] copies of the logs go to " + target + " (Files app > Downloads > " + FolderName + ")");
                return true;
            }
            catch (Exception ex)
            {
                disabled = true;
                state = "off: Download/" + FolderName + " is not writable (" + ex.GetType().Name + ")";
                log("[mirror] Download/" + FolderName + " is not writable, no copy on the phone: " + ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }

        /// <summary>One copy cycle (the caller holds the gate; tests call it directly after <see cref="Open"/>).</summary>
        public void CopyAll()
        {
            if (directory == null) return;
            foreach (string source in sources)
            {
                CopyIfChanged(source, sessionPrefix + Path.GetFileName(source) + ".txt", TailBytes);
                // The rotated file: once per rotation (its size and time change only then); the end of the previous start (the logs
                // begin a new file at every start).
                CopyIfChanged(source + ".1", sessionPrefix + Path.GetFileName(source) + ".1.txt", TailBytes);
            }
            if (!string.IsNullOrEmpty(logsDir) && System.IO.Directory.Exists(logsDir))
            {
                CopyIfChanged(Path.Combine(logsDir, "unknown-endpoints.jsonl"), sessionPrefix + "unknown-endpoints.jsonl.txt", TailBytes);
                foreach (string file in System.IO.Directory.GetFiles(logsDir))
                {
                    string name = Path.GetFileName(file);
                    if (!IsSessionDiagnostic(name)) continue;
                    // This session's files only: older ones were mirrored by their own session (and may have been pruned since).
                    if (!copied.ContainsKey(file) && new FileInfo(file).LastWriteTimeUtc < sessionStartUtc.AddMinutes(-10)) continue;
                    // Again while it is being written (size or time changed); a finished file is not copied again, so the copies
                    // the pruning removed stay removed.
                    CopyIfChanged(file, name.EndsWith(".txt", StringComparison.Ordinal) ? name : name + ".txt", DiagnosticBytes);
                }
            }
            if (changed.Count > 0)
            {
                var pruned = new PruneCount();
                PruneDiagnostics(pruned);
                if (pruned.Deleted > 0) LogPruned(pruned);
                FlushScan();
            }
        }

        /// <summary>threaddump-*.txt, exception-*.txt, exit-*-anr.txt (crash files are copied by the crash path).</summary>
        private static bool IsSessionDiagnostic(string name)
        {
            if (name.EndsWith(".tmp", StringComparison.Ordinal)) return false;
            if (name.StartsWith("threaddump-", StringComparison.Ordinal) || name.StartsWith("exception-", StringComparison.Ordinal))
                return name.EndsWith(".txt", StringComparison.Ordinal);
            return name.StartsWith("exit-", StringComparison.Ordinal) && name.EndsWith("-anr.txt", StringComparison.Ordinal);
        }

        private void CopyIfChanged(string source, string destName, long maxBytes)
        {
            var info = new FileInfo(source);
            if (!info.Exists) return;
            string signature = info.Length.ToString(CultureInfo.InvariantCulture) + ":" + info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture);
            string previous;
            if (copied.TryGetValue(source, out previous) && previous == signature) return;
            Copy(source, Path.Combine(directory, destName), maxBytes);
            copied[source] = signature;
        }

        /// <summary>The size of the one copy buffer (build 30: a cycle used to read each changed log into a new array of its size).</summary>
        public const int CopyBufferBytes = 64 * 1024;

        /// <summary>Used under <c>gate</c> only (the periodic cycle and the crash path both hold it while they copy).</summary>
        private readonly byte[] copyBuffer = new byte[CopyBufferBytes];

        /// <summary>
        /// The tail of source into destination through a temp file (File.Copy is trimmed from the game's mscorlib: streams only),
        /// streamed through <see cref="copyBuffer"/>: the same bytes as before (the last <paramref name="maxBytes"/>, or what the
        /// file still has), without a new array of the file's size per copy (game.log and server.log of one match are 0.5 MB each,
        /// and those arrays were large-object garbage for the Mono GC that stops the game thread).
        /// </summary>
        private void Copy(string source, string destination, long maxBytes)
        {
            using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long length = input.Length;
                if (length > maxBytes) input.Seek(length - maxBytes, SeekOrigin.Begin);
                long size = Math.Min(length, maxBytes);
                WriteThroughTemp(destination, output =>
                {
                    long left = size;
                    int n;
                    while (left > 0 && (n = input.Read(copyBuffer, 0, (int)Math.Min(copyBuffer.Length, left))) > 0)
                    {
                        output.Write(copyBuffer, 0, n);
                        left -= n;
                    }
                });
            }
        }

        /// <summary>Writes a new temp file, deletes the old copy, renames the temp file into place; queues the path for the scan.</summary>
        private void WriteThroughTemp(string destination, byte[] data)
        {
            WriteThroughTemp(destination, output => output.Write(data, 0, data.Length));
        }

        /// <summary><see cref="WriteThroughTemp(string, byte[])"/> with the temp file's content written by <paramref name="write"/>.</summary>
        private void WriteThroughTemp(string destination, Action<Stream> write)
        {
            string temp = destination + "." + Interlocked.Increment(ref tempCounter).ToString(CultureInfo.InvariantCulture) + ".tmp";
            try
            {
                using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    write(output);
                }
                if (File.Exists(destination)) File.Delete(destination);
                FileSystem.Rename(temp, destination);
            }
            catch (Exception)
            {
                try
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
                catch (Exception)
                {
                }
                throw;
            }
            if (!changed.Contains(destination)) changed.Add(destination);
            written.Add(destination);
            copies = written.Count;
            lastCopyTick = Environment.TickCount;
            if (lastCopyTick == 0) lastCopyTick = 1;
        }

        /// <summary>One scan request for every path written since the last one.</summary>
        private void FlushScan()
        {
            if (changed.Count == 0) return;
            string[] paths = changed.ToArray();
            changed.Clear();
            Action<string[]> scan = Scan;
            if (scan == null) return;
            try
            {
                scan(paths);
            }
            catch (Exception ex)
            {
                log("[mirror] media scan failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Build 38 review (design §7.5, D7): the copies made at the end of a start (the exit's, a pause's before a swipe-away) ask
        /// for their media scan just before the process ends; on Android 10 and later the scan only runs later on a thread of the
        /// app, so it may never run, and the Files app then lists the old size or 0 bytes. At each start the newest other
        /// session's copies are scanned again with this session's first scan. The caller holds the gate; never throws.
        /// </summary>
        private void RescanPreviousSession()
        {
            try
            {
                var newest = new Dictionary<string, DateTime>(StringComparer.Ordinal);
                string[] files = System.IO.Directory.GetFiles(directory);
                foreach (string f in files)
                {
                    string prefix = SessionPrefixOf(Path.GetFileName(f));
                    if (prefix == null || string.Equals(prefix, sessionPrefix, StringComparison.Ordinal) || f.EndsWith(".tmp", StringComparison.Ordinal)) continue;
                    DateTime written = DateTime.MinValue;
                    try { written = File.GetLastWriteTimeUtc(f); } catch (Exception) { }
                    DateTime known;
                    if (!newest.TryGetValue(prefix, out known) || written > known) newest[prefix] = written;
                }
                string previous = null;
                DateTime previousTime = DateTime.MinValue;
                foreach (KeyValuePair<string, DateTime> pair in newest)
                {
                    if (previous == null || pair.Value > previousTime || (pair.Value == previousTime && string.CompareOrdinal(pair.Key, previous) > 0))
                    {
                        previous = pair.Key;
                        previousTime = pair.Value;
                    }
                }
                if (previous == null) return;
                foreach (string f in files)
                {
                    if (f.EndsWith(".tmp", StringComparison.Ordinal)) continue;
                    if (string.Equals(SessionPrefixOf(Path.GetFileName(f)), previous, StringComparison.Ordinal) && File.Exists(f) && !changed.Contains(f)) changed.Add(f);
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>A killed copy leaves "&lt;name&gt;.&lt;n&gt;.tmp": ours, deleted at the next start.</summary>
        private static void DeleteLeftoverTemps(string target)
        {
            foreach (string f in System.IO.Directory.GetFiles(target, "*.tmp"))
            {
                try { File.Delete(f); } catch (Exception) { }
            }
        }

        /// <summary>What one pruning deleted, and how many files it could not delete (left by an earlier install: not ours).</summary>
        private sealed class PruneCount
        {
            public int Deleted;
            public long Bytes;
            public int NotOurs;
        }

        /// <summary>
        /// Keeps this session and the <see cref="KeepSessions"/> - 1 newest others, then the diagnostics; files from an earlier
        /// install are not ours any more and stay. The others are ranked by their newest copy's write time (UTC), not by their
        /// names (local time: a time-zone change or the DST fall-back hour reorders them), and are all kept after the clock went
        /// back (<see cref="KeepAllSessions"/>). One log line when something was deleted or could not be.
        /// </summary>
        private void Prune()
        {
            var pruned = new PruneCount();
            var files = new List<string>(System.IO.Directory.GetFiles(directory));
            files.Sort(StringComparer.Ordinal);
            if (!KeepAllSessions)
            {
                var times = new Dictionary<string, DateTime>(StringComparer.Ordinal);
                foreach (string f in files)
                {
                    string prefix = SessionPrefixOf(Path.GetFileName(f));
                    if (prefix == null) continue;
                    DateTime written = DateTime.MinValue;
                    try { written = File.GetLastWriteTimeUtc(f); } catch (Exception) { }
                    DateTime known;
                    if (!times.TryGetValue(prefix, out known) || written > known) times[prefix] = written;
                }
                foreach (string prefix in SessionsToDelete(times, sessionPrefix, KeepSessions))
                {
                    foreach (string f in files)
                    {
                        if (string.Equals(SessionPrefixOf(Path.GetFileName(f)), prefix, StringComparison.Ordinal)) Delete(f, pruned);
                    }
                }
            }
            PruneDiagnostics(pruned);
            if (pruned.Deleted > 0 || pruned.NotOurs > 0) LogPruned(pruned);
        }

        /// <summary>
        /// The sessions to delete: all but <paramref name="current"/> and the <paramref name="keep"/> - 1 others with the newest
        /// write time (ties: the higher name).
        /// </summary>
        internal static List<string> SessionsToDelete(Dictionary<string, DateTime> newestWriteUtc, string current, int keep)
        {
            var others = new List<KeyValuePair<string, DateTime>>();
            foreach (KeyValuePair<string, DateTime> pair in newestWriteUtc)
            {
                if (!string.Equals(pair.Key, current, StringComparison.Ordinal)) others.Add(pair);
            }
            others.Sort((a, b) =>
            {
                int c = b.Value.CompareTo(a.Value);
                return c != 0 ? c : string.CompareOrdinal(b.Key, a.Key);
            });
            int keepOthers = (keep < 1 ? 1 : keep) - 1;
            var delete = new List<string>();
            for (int i = keepOthers; i < others.Count; i++) delete.Add(others[i].Key);
            return delete;
        }

        /// <summary>"yyyyMMdd-HHmmss-" when the name starts with one (8 digits, '-', 6 digits, '-'), else null.</summary>
        internal static string SessionPrefixOf(string name)
        {
            if (name == null || name.Length <= 16 || name[8] != '-' || name[15] != '-') return null;
            for (int i = 0; i < 15; i++)
            {
                if (i == 8) continue;
                if (name[i] < '0' || name[i] > '9') return null;
            }
            return name.Substring(0, 16);
        }

        private static void Delete(string path, PruneCount count)
        {
            long size = 0;
            try { size = new FileInfo(path).Length; } catch (Exception) { }
            try
            {
                File.Delete(path);
                if (File.Exists(path))
                {
                    count.NotOurs++;
                    return;
                }
                count.Deleted++;
                count.Bytes += size;
            }
            catch (Exception)
            {
                count.NotOurs++;   // MediaProvider refuses the row of an earlier install
            }
        }

        private void LogPruned(PruneCount pruned)
        {
            string line = "[mirror] keeping " + (KeepSessions < 1 ? 1 : KeepSessions).ToString(CultureInfo.InvariantCulture) + " starts: deleted " +
                          pruned.Deleted.ToString(CultureInfo.InvariantCulture) + (pruned.Deleted == 1 ? " copy (" : " copies (") +
                          (pruned.Bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB)";
            if (pruned.NotOurs > 0)
                line += "; " + pruned.NotOurs.ToString(CultureInfo.InvariantCulture) + " from an earlier install " + (pruned.NotOurs == 1 ? "is" : "are") + " not ours";
            log(line);
        }

        /// <summary>
        /// Crash/thread-dump/exception/exit copies made before <see cref="DiagnosticsBeforeUtc"/> go; then at most
        /// <see cref="KeepDiagnostics"/>, the oldest (by time, then name) go.
        /// </summary>
        private void PruneDiagnostics(PruneCount pruned)
        {
            var diagnostics = new List<FileInfo>();
            foreach (string f in System.IO.Directory.GetFiles(directory))
            {
                string name = Path.GetFileName(f);
                if (name.EndsWith(".tmp", StringComparison.Ordinal)) continue;
                foreach (string prefix in DiagnosticPrefixes)
                {
                    if (name.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        diagnostics.Add(new FileInfo(f));
                        break;
                    }
                }
            }
            DateTime? before = DiagnosticsBeforeUtc;
            if (before != null)
            {
                var kept = new List<FileInfo>();
                foreach (FileInfo info in diagnostics)
                {
                    if (info.LastWriteTimeUtc < before.Value) Delete(info.FullName, pruned);
                    if (File.Exists(info.FullName)) kept.Add(info);
                }
                diagnostics = kept;
            }
            if (diagnostics.Count <= KeepDiagnostics) return;
            diagnostics.Sort((a, b) =>
            {
                int c = a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc);
                return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
            });
            for (int i = 0; i < diagnostics.Count - KeepDiagnostics; i++)
            {
                Delete(diagnostics[i].FullName, pruned);
            }
        }
    }
}
