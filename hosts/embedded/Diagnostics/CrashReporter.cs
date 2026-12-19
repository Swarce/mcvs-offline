// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLL and into the net8 tests (the Android-only hook is added by
// McvsOffline.Embedded.Android.AndroidDiagnostics).
using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Storage;

namespace McvsOffline.Embedded.Diagnostics
{
    /// <summary>
    /// Unhandled-exception reporter, installed as the very first thing in <see cref="McvsOffline.Bootstrap.Init"/> (before
    /// the game's own handler, which GameApplication subscribes later, so ours runs first). Device test 1 RUN 2: the managed
    /// crash ran the AppDomain handlers, then Mono called exit(), which crashed the Adreno driver 4 ms later and left a
    /// misleading native tombstone; nothing was on disk. The report is therefore written synchronously and in order of
    /// cost: logcat (FATAL), a crash file (fsync), the queued log lines, then the phone-readable copy.
    /// <list type="bullet">
    /// <item><c>AppDomain.UnhandledException</c>: managed threads, native-to-managed callbacks (the game thread), and Java
    /// uncaught exceptions (JNIEnv.PropagateUncaughtException raises it).</item>
    /// <item>Android's <c>AndroidEnvironment.UnhandledExceptionRaiser</c> (added by the Android code; never sets Handled).</item>
    /// <item>Unobserved task faults, NON-FATAL: <c>TaskScheduler.add_UnobservedTaskException</c> is trimmed from the game's
    /// mscorlib, so the delegate is combined into its backing field by reflection.</item>
    /// </list>
    /// Guards: a per-thread re-entrancy flag; the same exception object is reported once (a fatal report of an object
    /// already reported as non-fatal still goes through); separate budgets of <see cref="NonFatalBudget"/> non-fatal and
    /// <see cref="FatalBudget"/> fatal reports per process, so routine unobserved task faults (MoreAsync.WithCancellation
    /// abandons the task it waits on) can never use up the report of the crash itself. On PC a third kind,
    /// <see cref="ReportProbablyFatal"/> (<see cref="ProbablyFatalBudget"/> per process), records the game's own Fatal lines for
    /// an exception it rethrows into native code, which no AppDomain handler sees there (docs/design/pc-port.md §6.4). Never throws, never waits on
    /// another thread without a budget. The report text goes through <c>LogRedaction.Redact</c> before it is written
    /// anywhere (an exception message may carry a page ticket; design §5.4).
    /// </summary>
    public static class CrashReporter
    {
        /// <summary>Non-fatal reports (unobserved task faults) written per process; later ones are dropped.</summary>
        public const int NonFatalBudget = 5;

        /// <summary>Fatal reports written per process (the first always is; more only for distinct exceptions).</summary>
        public const int FatalBudget = 3;

        /// <summary>"Probably fatal" reports (PC: the game's Fatal lines before it rethrows into native code) per process.</summary>
        public const int ProbablyFatalBudget = 3;

        // Severity of a report: a later report of the same exception object is a duplicate unless it is more severe.
        private const int NonFatalKind = 0;
        private const int ProbablyFatalKind = 1;
        private const int FatalKind = 2;

        private static int installed;
        private static int fatalReports;
        private static int nonFatalReports;
        private static int probablyFatalReports;
        private static int sequence;
        private static object lastReported;
        private static int lastReportedKind;
        private static volatile string crashDirectory;
        private static volatile string lastGameFatal;
        [ThreadStatic] private static bool inReport;

        /// <summary>Recent context (boot trace, watchdog, log files); must be cheap and never block.</summary>
        public static Func<string> Context;

        /// <summary>Drains the asynchronous log files synchronously (bounded by the budget in ms).</summary>
        public static Action<int> FlushLogs;

        /// <summary>Copies a crash file to the phone-readable folder (best effort, non-blocking).</summary>
        public static Action<string> Mirror;

        /// <summary>
        /// Build 34: where the INFO line of a filtered listener fault goes once the host has its logs (bootstrap.log, "[crash]");
        /// before it is set the line goes to logcat (SelfLog), which was its only place before build 34 (the build-33 device logs
        /// could not say whether build 32 had any); since build 38 not to both (the host's log reaches logcat too).
        /// </summary>
        public static Action<string> InfoLine;

        /// <summary>The installed hooks, e.g. "AppDomain ok, unobserved-tasks ok" (for the start-up line and the tests).</summary>
        public static string Hooks { get; private set; }

        /// <summary>Paths of the crash files written by this process.</summary>
        public static string LastCrashFile { get; private set; }

        public static void Install()
        {
            Install(null);
        }

        /// <summary>
        /// <see cref="Install()"/>, with the unobserved-task hook through <paramref name="subscribeUnobserved"/> first (the PC host
        /// subscribes the public <c>TaskScheduler.UnobservedTaskException</c> event, which the game's Android mscorlib lacks;
        /// docs/design/pc-port.md §6.1); the backing-field hook is the fallback. One of the two, never both (each report once).
        /// </summary>
        public static void Install(Func<EventHandler<UnobservedTaskExceptionEventArgs>, bool> subscribeUnobserved)
        {
            if (Interlocked.Exchange(ref installed, 1) != 0) return;
            string domain = "no", tasks = "no";
            try
            {
                AppDomain.CurrentDomain.UnhandledException += OnUnhandled;
                domain = "ok";
            }
            catch (Exception)
            {
            }
            try
            {
                if (subscribeUnobserved != null && subscribeUnobserved(OnUnobserved)) tasks = "ok (event)";
            }
            catch (Exception)
            {
            }
            try
            {
                if (tasks == "no" && HookUnobservedTasks()) tasks = "ok";
            }
            catch (Exception)
            {
            }
            Hooks = "AppDomain " + domain + ", unobserved-tasks " + tasks;
        }

        /// <summary>Adds a hook name to <see cref="Hooks"/> (the Android raiser).</summary>
        public static void AddHook(string description)
        {
            Hooks = (Hooks == null ? "" : Hooks + ", ") + description;
        }

        /// <summary>Until this is set (the game folder is known), reports go to logcat only.</summary>
        public static void SetCrashDirectory(string directory)
        {
            crashDirectory = directory;
        }

        /// <summary>Where crash files go (null until the host knows the game folder); the PC native filter reads it.</summary>
        public static string CrashDirectory
        {
            get { return crashDirectory; }
        }

        /// <summary>
        /// The game's last Fatal log line, redacted and short (PC: set by the game-log bridge, read by the native crash filter,
        /// which cannot see the managed exception); null when there was none.
        /// </summary>
        public static string LastGameFatal
        {
            get { return lastGameFatal; }
            set { lastGameFatal = value; }
        }

        private static void OnUnhandled(object sender, UnhandledExceptionEventArgs e)
        {
            // UnhandledExceptionEventArgs.IsTerminating is trimmed from the game's mscorlib; on this runtime every unhandled
            // exception terminates the process.
            Report("AppDomain.UnhandledException", e == null ? null : e.ExceptionObject, true);
        }

        private static void OnUnobserved(object sender, UnobservedTaskExceptionEventArgs e)
        {
            Unobserved(UnobservedException(e));
        }

        private static int listenerAborts;

        /// <summary>Unobserved faults recognised as an aborted listener read (<see cref="IsAbortedListenerRead"/>) this process.</summary>
        public static int ListenerAborts { get { return listenerAborts; } }

        /// <summary>"listener reads filtered: 2 (not reported)" for the status line; "" when there was none.</summary>
        public static string DescribeListenerAborts()
        {
            int n = listenerAborts;
            // Build 40 (the tester's build-39 report, 6.4: 15 counted, 10 lines): the lines the limit left out.
            return n == 0 ? "" : ", listener reads filtered: " + n.ToString(CultureInfo.InvariantCulture) + " (unobserved task faults of listener reads, probably the game's chat/alert listeners, not reported" +
                                 McvsOffline.Embedded.LogWords.NotWritten(n - ListenerAbortLines, "listener fault", "at most " + ListenerAbortLines.ToString(CultureInfo.InvariantCulture) + " per start") + ")";
        }

        private static int reportsWritten;
        private static int reportsFailed;

        /// <summary>Build 35: report files (crash-, exception-) written by this process.</summary>
        public static int ReportsWritten { get { return Interlocked.CompareExchange(ref reportsWritten, 0, 0); } }

        /// <summary>
        /// Build 35: ", exception reports written: 0" for the status line, always there (a log without a report line now shows that
        /// none was written; the build-33 log had a report file and no line for it), with the files' count, the last one's name and
        /// the failed writes.
        /// </summary>
        public static string DescribeReports()
        {
            int written = ReportsWritten;
            int failed = Interlocked.CompareExchange(ref reportsFailed, 0, 0);
            string last = LastCrashFile;
            return ", exception reports written: " + written.ToString(CultureInfo.InvariantCulture) +
                   (written > 0 && last != null ? " (the last " + Path.GetFileName(last) + ")" : "") +
                   (failed > 0 ? ", " + failed.ToString(CultureInfo.InvariantCulture) + " could not be written" : "");
        }

        /// <summary>At most this many INFO lines for aborted listener reads per process (then only the counter).</summary>
        public const int ListenerAbortLines = 10;

        /// <summary>
        /// Build 38 (the build-37 report's cleanup): a filtered fault's line goes to the host's log (<see cref="InfoLine"/>, which
        /// reaches logcat as well) and only to logcat (SelfLog) when the host has no log yet or its write failed: it was written
        /// twice to logcat before. Never throws.
        /// </summary>
        private static void FaultLine(string line)
        {
            try
            {
                Action<string> info = InfoLine;
                if (info != null)
                {
                    info(line);
                    return;
                }
            }
            catch (Exception)
            {
            }
            SelfLog.Write(SelfLog.Info, line);
        }

        /// <summary>
        /// An unobserved task fault: a report, unless it is the game's own listener loop whose stream was closed on purpose
        /// (build 30: the owner's log had two "exception" files, each an AggregateException of an IOException "Operation aborted"
        /// in <c>StreamReader.ReadLineAsync</c> over a chunked HTTP stream: <c>ChatRoom.Listen</c> / <c>Alerts.StartListen</c>
        /// after <c>StopListening</c> closed it; the finalizer only reports them at the next GC), or (build 34) the same loop's
        /// read that was abandoned and whose reader was disposed under it (<see cref="IsDisposedListenerRead"/>). Those get one
        /// INFO line in bootstrap.log (<see cref="InfoLine"/>; the first <see cref="ListenerAbortLines"/>) and logcat, a count in
        /// the status line, no report file and no copy in Downloads.
        /// </summary>
        internal static void Unobserved(object exception)
        {
            string kind = ListenerReadKind(exception as Exception);
            if (kind != null)
            {
                int n = Interlocked.Increment(ref listenerAborts);
                if (n <= ListenerAbortLines)
                {
                    string line = "unobserved task fault: " + kind + ", not reported (" + n.ToString(CultureInfo.InvariantCulture) + " this start)";
                    FaultLine(line);
                }
                return;
            }
            string purchase = FailedPurchaseKind(exception as Exception);
            if (purchase != null)
            {
                int n = Interlocked.Increment(ref failedPurchases);
                if (n <= ListenerAbortLines)
                {
                    string line = "unobserved task fault: " + purchase + ", not reported (" + n.ToString(CultureInfo.InvariantCulture) + " this start)";
                    FaultLine(line);
                }
                return;
            }
            Report("TaskScheduler.UnobservedTaskException", exception, false);
        }

        /// <summary>The engine's purchase exceptions (<c>Gameloft.Engine.IapStoreComponent</c>), matched by the type's full name.</summary>
        internal const string PurchaseFailedType = "Gameloft.Engine.IapStoreComponent+PurchaseFailedException",
                              PurchaseCanceledType = "Gameloft.Engine.IapStoreComponent+PurchaseCanceledException";

        private static int failedPurchases;

        /// <summary>Unobserved faults recognised as a failed or cancelled store purchase (<see cref="FailedPurchaseKind"/>) this process.</summary>
        public static int FailedPurchases { get { return Interlocked.CompareExchange(ref failedPurchases, 0, 0); } }

        /// <summary>", failed store purchases: 1 (not reported; the game shows the failure)" for the status line; "" when there was none.</summary>
        public static string DescribeFailedPurchases()
        {
            int n = FailedPurchases;
            return n == 0 ? "" : ", failed store purchases: " + n.ToString(CultureInfo.InvariantCulture) + " (unobserved task faults of the game's store, not reported; the game shows the failure itself" +
                                 McvsOffline.Embedded.LogWords.NotWritten(n - ListenerAbortLines, "purchase fault", "at most " + ListenerAbortLines.ToString(CultureInfo.InvariantCulture) + " per start") + ")";
        }

        /// <summary>
        /// Build 37 (the owner's build-36 exception file): a real-money purchase on the offline game fails in the game's own store
        /// code (<c>IapStoreComponent.BuyItem</c> throws <c>PurchaseFailedException</c>, "Purchase failed"); the game reports it to
        /// its UI, and the faulted task's exception reaches <c>UnobservedTaskException</c> at the next GC. Our server is not in that
        /// path and nothing is lost, so it gets one INFO line and a status count, no report file. True only for an
        /// AggregateException whose every inner exception (flattened) is exactly one of the engine's two purchase exceptions (by
        /// full type name, so no game type is loaded here).
        /// </summary>
        internal static string FailedPurchaseKind(Exception exception)
        {
            try
            {
                var aggregate = exception as AggregateException;
                if (aggregate == null) return null;
                var inner = aggregate.Flatten().InnerExceptions;
                if (inner.Count == 0) return null;
                bool failed = false, canceled = false;
                foreach (Exception ex in inner)
                {
                    string name = ex == null ? null : ex.GetType().FullName;
                    if (name == PurchaseFailedType) failed = true;
                    else if (name == PurchaseCanceledType) canceled = true;
                    else return null;
                }
                return "the game's store purchase " + (failed && canceled ? "failed and was cancelled" : failed ? "failed" : "was cancelled") +
                       " (IapStoreComponent." + (failed ? "PurchaseFailedException" : "PurchaseCanceledException") + "; the game showed it, our server is not in that path)";
            }
            catch (Exception)
            {
                return null;
            }
        }

        private const string AbortedReadKind = "a listener's read of a closed HTTP stream (IOException 'Operation aborted' in " +
                                               "StreamReader.ReadLineAsync; the game's chat/alert listener after StopListening)";

        private const string DisposedReadKind = "a listener's abandoned read whose StreamReader was disposed under it (NullReferenceException in " +
                                                "StreamReader.ReadBufferAsync; probably the game's chat/alert listener: ReadLineAsync().WithCancellation in a using)";

        private const string BothKinds = "listener reads of both kinds: " + AbortedReadKind + "; and " + DisposedReadKind;

        /// <summary>
        /// True for an AggregateException whose every inner exception (flattened) is one of the two listener faults: an IOException
        /// caused by a SocketException "Operation aborted" and thrown under <c>StreamReader.ReadLineAsync</c> or a chunked HTTP read
        /// stream (a listener whose connection was closed under it), or (build 34) <see cref="IsDisposedListenerRead"/>. A mix of
        /// the two kinds is true too (build 34 review: each is benign on its own). Anything else among them makes it false.
        /// </summary>
        internal static bool IsAbortedListenerRead(Exception exception)
        {
            return ListenerReadKind(exception) != null;
        }

        /// <summary>The line text of the listener fault <paramref name="exception"/> is, or null (see <see cref="IsAbortedListenerRead"/>).</summary>
        private static string ListenerReadKind(Exception exception)
        {
            try
            {
                var aggregate = exception as AggregateException;
                if (aggregate == null) return null;
                var inner = aggregate.Flatten().InnerExceptions;
                if (inner.Count == 0) return null;
                string kind = null;
                foreach (Exception ex in inner)
                {
                    string one = IsAbortedSocketRead(ex) ? AbortedReadKind : IsDisposedListenerRead(ex) ? DisposedReadKind : null;
                    if (one == null) return null;
                    kind = kind == null || ReferenceEquals(kind, one) ? one : BothKinds;
                }
                return kind;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Build 30's kind: an IOException from a SocketException "Operation aborted" under ReadLineAsync or a chunked read.</summary>
        private static bool IsAbortedSocketRead(Exception ex)
        {
            if (!(ex is IOException)) return false;
            var socket = ex.InnerException as System.Net.Sockets.SocketException;
            if (socket == null) return false;
            if (socket.SocketErrorCode != System.Net.Sockets.SocketError.OperationAborted &&
                (socket.Message ?? "").IndexOf("Operation aborted", StringComparison.OrdinalIgnoreCase) < 0)
                return false;
            string stack = ex.StackTrace ?? "";
            return stack.IndexOf("ReadLineAsync", StringComparison.Ordinal) >= 0 || stack.IndexOf("ChunkedEncodingReadStream", StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// Build 34 (the owner's build-33 exception file): the game's listeners read through <c>ReadLineAsync().WithCancellation</c>
        /// (Gameloft.Util <c>MoreStreamReader</c>) inside a <c>using</c> of the reader (<c>ChatRoom</c>, <c>AlertListener</c>); on
        /// a stop the wait is cancelled and the reader disposed while its read is still pending, and when that read completes,
        /// <c>ReadBufferAsync</c> uses the decoder <c>Dispose</c> set to null: a NullReferenceException nobody observes. True only
        /// for exactly that: a NullReferenceException (not a subclass) with no inner exception whose stack's innermost frame is
        /// <c>System.IO.StreamReader.ReadBufferAsync</c> and every frame <c>System.IO.StreamReader</c> or async plumbing
        /// (<c>System.Runtime.CompilerServices</c>, <c>System.Runtime.ExceptionServices</c>, <c>System.Threading.Tasks</c>,
        /// <c>System.Threading.ExecutionContext</c>): no game or project frame, no ObjectDisposedException or other type.
        /// </summary>
        internal static bool IsDisposedListenerRead(Exception ex)
        {
            if (ex == null || ex.GetType() != typeof(NullReferenceException) || ex.InnerException != null) return false;
            string stack = ex.StackTrace;
            if (string.IsNullOrEmpty(stack)) return false;
            int frames = 0;
            foreach (string raw in stack.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("---", StringComparison.Ordinal)) continue;   // "--- End of stack trace ..."
                if (!line.StartsWith("at ", StringComparison.Ordinal)) return false;
                string frame = line.Substring(3).TrimStart();
                int paren = frame.IndexOf('(');
                string method = (paren < 0 ? frame : frame.Substring(0, paren)).Trim();
                if (frames == 0 && !method.StartsWith("System.IO.StreamReader.ReadBufferAsync", StringComparison.Ordinal) &&
                    !method.StartsWith("System.IO.StreamReader+<ReadBufferAsync>", StringComparison.Ordinal))
                    return false;
                if (!IsReaderOrPlumbing(method)) return false;
                frames++;
            }
            return frames > 0;
        }

        private static bool IsReaderOrPlumbing(string method)
        {
            foreach (string prefix in new[]
                     {
                         "System.IO.StreamReader.", "System.IO.StreamReader+<", "System.Runtime.CompilerServices.",
                         "System.Runtime.ExceptionServices.", "System.Threading.Tasks.", "System.Threading.ExecutionContext.",
                     })
            {
                if (method.StartsWith(prefix, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>UnobservedTaskExceptionEventArgs.Exception is trimmed from the game's mscorlib: property, else its field.</summary>
        private static object UnobservedException(object args)
        {
            if (args == null) return null;
            try
            {
                Type t = args.GetType();
                PropertyInfo p = t.GetProperty("Exception", BindingFlags.Instance | BindingFlags.Public);
                if (p != null) return p.GetValue(args, null);
                FieldInfo f = t.GetField("m_exception", BindingFlags.Instance | BindingFlags.NonPublic);
                return f == null ? null : f.GetValue(args);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// TaskScheduler.add_UnobservedTaskException is trimmed from the game's mscorlib; its static backing field
        /// (_unobservedTaskException in Mono's reference source, UnobservedTaskException on .NET) is not.
        /// </summary>
        private static bool HookUnobservedTasks()
        {
            var handler = new EventHandler<UnobservedTaskExceptionEventArgs>(OnUnobserved);
            foreach (string name in new[] { "_unobservedTaskException", "UnobservedTaskException" })
            {
                FieldInfo field = typeof(TaskScheduler).GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
                if (field == null || field.FieldType != typeof(EventHandler<UnobservedTaskExceptionEventArgs>)) continue;
                field.SetValue(null, Delegate.Combine((Delegate)field.GetValue(null), handler));
                return true;
            }
            return false;
        }

        /// <summary>Tests only: a fresh budget and duplicate guard (the reporter is process-wide).</summary>
        internal static void ResetForTests()
        {
            Interlocked.Exchange(ref fatalReports, 0);
            Interlocked.Exchange(ref nonFatalReports, 0);
            Interlocked.Exchange(ref probablyFatalReports, 0);
            lastReported = null;
            listenerAborts = 0;
            failedPurchases = 0;
            reportsWritten = 0;
            reportsFailed = 0;
            lastReportedKind = NonFatalKind;
            lastGameFatal = null;
        }

        /// <summary>Writes one report (see the class remarks). Never throws.</summary>
        public static void Report(string source, object exception, bool fatal)
        {
            Report(source, exception, fatal ? FatalKind : NonFatalKind, null);
        }

        /// <summary>
        /// PC: the game logged an exception as Fatal and rethrows it into native code, where the process usually ends without
        /// any managed handler running (docs/design/pc-port.md §6.4). An <c>exception-*.txt</c> headed "PROBABLY FATAL" with the
        /// exception, <paramref name="detail"/> (the game's line and the managed stack of the logging thread) and the context.
        /// Its own budget; a later FATAL report of the same object still goes through. Never throws.
        /// </summary>
        public static void ReportProbablyFatal(string source, object exception, string detail)
        {
            Report(source, exception, ProbablyFatalKind, detail);
        }

        private static void Report(string source, object exception, int kind, string detail)
        {
            if (inReport) return;
            // The raiser, then AppDomain: the same object once. Only an equal or lesser report is a duplicate.
            if (exception != null && ReferenceEquals(exception, lastReported) && lastReportedKind >= kind) return;
            int used, budget;
            switch (kind)
            {
                case FatalKind:
                    used = Interlocked.Increment(ref fatalReports);
                    budget = FatalBudget;
                    break;
                case ProbablyFatalKind:
                    used = Interlocked.Increment(ref probablyFatalReports);
                    budget = ProbablyFatalBudget;
                    break;
                default:
                    used = Interlocked.Increment(ref nonFatalReports);
                    budget = NonFatalBudget;
                    break;
            }
            if (used > budget) return;
            bool fatal = kind == FatalKind;
            inReport = true;
            try
            {
                lastReported = exception;
                lastReportedKind = kind;
                int number = Interlocked.Increment(ref sequence);
                // Crash files are mirrored to Download/ and zipped for sharing: no ticket, cookie or password in them (§5.4).
                string text = Redact(Build(source, exception, kind, detail));
                SelfLog.Write(kind == NonFatalKind ? SelfLog.Error : SelfLog.Fatal, text);
                string path = WriteCrashFile(text, fatal, number);
                try
                {
                    Action<int> flush = FlushLogs;
                    if (flush != null) flush(200);
                }
                catch (Exception)
                {
                }
                try
                {
                    Action<string> mirror = Mirror;
                    if (path != null && mirror != null) mirror(path);
                }
                catch (Exception)
                {
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                inReport = false;
            }
        }

        private static string Build(string source, object exception, int kind, string detail)
        {
            var sb = new StringBuilder(4096);
            Thread t = Thread.CurrentThread;
            if (kind == ProbablyFatalKind)
                sb.Append("PROBABLY FATAL exception via ").Append(source)
                  .Append(" (the game logged it as Fatal and rethrows it into native code, where the process usually ends)\n");
            else
                sb.Append(kind == FatalKind ? "FATAL" : "NON-FATAL").Append(" unhandled exception via ").Append(source).Append('\n');
            sb.Append("time ").Append(DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture))
              .Append(" (").Append(BootClock.Stamp()).Append(" since start), thread '").Append(t.Name ?? "")
              .Append("' managed ").Append(t.ManagedThreadId.ToString(CultureInfo.InvariantCulture))
              .Append(" tid ").Append(NativeThreads.CurrentTid().ToString(CultureInfo.InvariantCulture)).Append(HostProcess.Suffix(", ")).Append('\n');
            sb.Append(exception == null ? "(no exception object)" : exception.ToString()).Append('\n');
            var aggregate = exception as AggregateException;
            if (aggregate != null)
            {
                int i = 0;
                foreach (Exception inner in aggregate.InnerExceptions)
                {
                    sb.Append("inner[").Append(i.ToString(CultureInfo.InvariantCulture)).Append("] ").Append(inner).Append('\n');
                    i++;
                }
            }
            if (!string.IsNullOrEmpty(detail)) sb.Append(detail).Append('\n');
            try
            {
                Func<string> context = Context;
                string text = context == null ? null : context();
                if (!string.IsNullOrEmpty(text)) sb.Append("--- context ---\n").Append(text).Append('\n');
            }
            catch (Exception)
            {
            }
            return sb.ToString();
        }

        /// <summary>LogRedaction.Redact; the unredacted text if that ever fails (a report is never lost).</summary>
        private static string Redact(string text)
        {
            try
            {
                return McvsOffline.Server.Core.Http.LogRedaction.Redact(text) ?? text;
            }
            catch (Exception)
            {
                return text;
            }
        }

        /// <summary>A line for bootstrap.log through <see cref="InfoLine"/> ("[crash] ..."), when the host has set it. Never throws.</summary>
        private static void Line(string line)
        {
            try
            {
                Action<string> info = InfoLine;
                if (info != null) info(line);
            }
            catch (Exception)
            {
            }
        }

        private static string WriteCrashFile(string text, bool fatal, int number)
        {
            string dir = crashDirectory;
            if (string.IsNullOrEmpty(dir)) return null;
            try
            {
                Directory.CreateDirectory(dir);
                string name = (fatal ? "crash-" : "exception-") + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) +
                              "-" + number.ToString(CultureInfo.InvariantCulture) + ".txt";
                string path = Path.Combine(dir, name);
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                using (var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    FileSystem.FlushToDisk(fs);
                }
                LastCrashFile = path;
                int n = Interlocked.Increment(ref reportsWritten);
                SelfLog.Write(SelfLog.Info, "[crash] report written to " + path);
                // Build 35: bootstrap.log names the file too (it went to logcat only); the flush after the write puts it in the file.
                Line("report written: " + name + " in the logs folder (" + (fatal ? "fatal" : "not fatal") + "; " +
                     n.ToString(CultureInfo.InvariantCulture) + " this start)");
                return path;
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref reportsFailed);
                SelfLog.Write(SelfLog.Error, "[crash] cannot write the crash file in " + dir + ": " + ex.GetType().FullName + ": " + ex.Message);
                Line("cannot write a report file in the logs folder: " + ex.GetType().Name);
                return null;
            }
        }
    }
}
