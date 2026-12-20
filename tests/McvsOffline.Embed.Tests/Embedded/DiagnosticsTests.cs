using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Embedded.Diagnostics;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// The crash reporter and the game-thread watchdog, off the device. In the GameHooks collection: EmbeddedHost.Start (the host
    /// tests) sets CrashReporter's crash directory, flush and context too, and a parallel start sent these tests' crash files there.
    /// </summary>
    [Collection("GameHooks")]
    public class DiagnosticsTests
    {
        [Fact]
        public void CrashReportsGoToAFileOnceEachAndNeverThrow()
        {
            string dir = TestEnvironment.NewTempDir("crash");
            CrashReporter.Install();
            CrashReporter.ResetForTests();
            Assert.Contains("AppDomain ok", CrashReporter.Hooks);
            Assert.Contains("unobserved-tasks ok", CrashReporter.Hooks);   // the backing field exists on net8 too

            int flushes = 0;
            var mirrored = new List<string>();
            CrashReporter.SetCrashDirectory(dir);
            CrashReporter.Context = () => "boot: 26 requests, last #26 GET /verify";
            CrashReporter.FlushLogs = budget => flushes++;
            CrashReporter.Mirror = p => mirrored.Add(p);
            try
            {
                var ex = new NullReferenceException("probe from Game.InputSettingsComponent.OnStart");
                CrashReporter.Report("AppDomain.UnhandledException", ex, true);
                CrashReporter.Report("AppDomain.UnhandledException", ex, true);   // same object (raiser, then AppDomain): once

                string[] files = Directory.GetFiles(dir, "crash-*.txt");
                Assert.Single(files);
                string text = File.ReadAllText(files[0]);
                Assert.StartsWith("FATAL unhandled exception via AppDomain.UnhandledException", text);
                Assert.Contains("probe from Game.InputSettingsComponent.OnStart", text);
                Assert.Contains("--- context ---\nboot: 26 requests", text);
                Assert.Equal(1, flushes);
                Assert.Equal(new[] { files[0] }, mirrored);
                Assert.Equal(files[0], CrashReporter.LastCrashFile);

                CrashReporter.Context = () => throw new InvalidOperationException("context broken");
                CrashReporter.Report("TaskScheduler.UnobservedTaskException", new AggregateException(new TimeoutException("t")), false);
                // Any() rather than Single(): the hook is live, so a real unobserved fault of another test may land here too.
                Assert.Contains(Directory.GetFiles(dir, "exception-*.txt"),
                                f => File.ReadAllText(f).Contains("inner[0] System.TimeoutException: t"));
            }
            finally
            {
                CrashReporter.Context = null;
                CrashReporter.FlushLogs = null;
                CrashReporter.Mirror = null;
                CrashReporter.SetCrashDirectory(null);
                CrashReporter.ResetForTests();
            }
        }

        /// <summary>
        /// Build 35 (the build-33 log had an exception file and no line for it in bootstrap.log: the report went to logcat only):
        /// a written report gets a "[crash] report written: ..." line through <see cref="CrashReporter.InfoLine"/> (before the logs are
        /// flushed), and the status line always says how many were written this start (0 too), the last one's name and failed writes.
        /// </summary>
        [Fact]
        public void AWrittenReportGetsALineInBootstrapLogAndACountInTheStatus()
        {
            string dir = TestEnvironment.NewTempDir("crash-line");
            CrashReporter.Install();
            CrashReporter.ResetForTests();
            var info = new List<string>();
            var order = new List<string>();
            CrashReporter.SetCrashDirectory(dir);
            CrashReporter.InfoLine = l => { lock (info) info.Add(l); order.Add("line"); };
            CrashReporter.FlushLogs = budget => order.Add("flush");
            try
            {
                Assert.Equal(", exception reports written: 0", CrashReporter.DescribeReports());
                CrashReporter.Report("AppDomain.UnhandledException", new InvalidOperationException("probe 1"), true);
                string file = Path.GetFileName(Directory.GetFiles(dir, "crash-*.txt").Single());
                string line;
                // The hook is live: a real unobserved fault of another test may add a report of its own, so the counts are read back.
                lock (info) line = info.Single(l => l.Contains(file));
                Assert.Matches("^report written: " + System.Text.RegularExpressions.Regex.Escape(file) + @" in the logs folder \(fatal; [1-9]\d* this start\)$", line);
                Assert.Equal(new[] { "line", "flush" }, order.Take(2).ToArray());
                int written = CrashReporter.ReportsWritten;
                Assert.True(written >= 1);
                Assert.StartsWith(", exception reports written: " + written + " (the last ", CrashReporter.DescribeReports());

                // A folder that cannot be written: a line and a count of the failure.
                string blocked = Path.Combine(dir, "a-file");
                File.WriteAllText(blocked, "x");
                CrashReporter.SetCrashDirectory(blocked);
                CrashReporter.Report("AppDomain.UnhandledException", new InvalidOperationException("probe 2"), true);
                lock (info) Assert.Contains(info, l => l.StartsWith("cannot write a report file in the logs folder: ", StringComparison.Ordinal));
                Assert.EndsWith("), 1 could not be written", CrashReporter.DescribeReports());
            }
            finally
            {
                CrashReporter.InfoLine = null;
                CrashReporter.FlushLogs = null;
                CrashReporter.SetCrashDirectory(null);
                CrashReporter.ResetForTests();
            }
        }

        /// <summary>A stream whose every read fails as the game's chunked HTTP stream did after StopListening.</summary>
        private sealed class AbortedStream : Stream
        {
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => 0; set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override int Read(byte[] buffer, int offset, int count) => throw Aborted();

            public override async System.Threading.Tasks.Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                await System.Threading.Tasks.Task.Yield();
                throw Aborted();
            }

            public override async System.Threading.Tasks.ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await System.Threading.Tasks.Task.Yield();
                throw Aborted();
            }

            private static IOException Aborted()
            {
                return new IOException("Unable to read data from the transport connection: Operation aborted.",
                                       new System.Net.Sockets.SocketException((int)System.Net.Sockets.SocketError.OperationAborted));
            }
        }

        /// <summary>The fault a listener loop leaves behind: ReadLineAsync on a stream closed under it, as the task's exception.</summary>
        private static AggregateException ListenerFault()
        {
            var task = new StreamReader(new AbortedStream()).ReadLineAsync();
            try
            {
                task.Wait(5000);
            }
            catch (AggregateException)
            {
            }
            Assert.True(task.IsFaulted);
            return task.Exception;
        }

        /// <summary>
        /// Build 30: the owner's log had two exception files, each the game's own chat/alert listener reading a chunked HTTP stream
        /// that StopListening had closed (an IOException "Operation aborted" in StreamReader.ReadLineAsync, reported by the
        /// finalizer at the next GC). Those are one INFO line now, no file and no copy in Downloads; every other fault (another
        /// IOException, a mix, another socket error, no stack under ReadLineAsync) is reported as before.
        /// </summary>
        [Fact]
        public void AnAbortedListenerReadIsALineAndEveryOtherFaultAReport()
        {
            AggregateException listener = ListenerFault();
            Assert.True(CrashReporter.IsAbortedListenerRead(listener));
            Assert.True(CrashReporter.IsAbortedListenerRead(new AggregateException(listener)));   // nested aggregates are flattened

            var otherSocket = new IOException("x", new System.Net.Sockets.SocketException((int)System.Net.Sockets.SocketError.ConnectionReset));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(otherSocket)));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(new IOException("Operation aborted"))));   // no socket cause
            var notThrown = new IOException("y", new System.Net.Sockets.SocketException((int)System.Net.Sockets.SocketError.OperationAborted));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(notThrown)));       // no ReadLineAsync stack
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(listener.InnerExceptions[0], new TimeoutException("t"))));
            Assert.False(CrashReporter.IsAbortedListenerRead(listener.InnerExceptions[0]));             // not the task's aggregate
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException()));
            Assert.False(CrashReporter.IsAbortedListenerRead(null));

            string dir = TestEnvironment.NewTempDir("crash-listener");
            CrashReporter.Install();
            CrashReporter.ResetForTests();
            var mirrored = new List<string>();
            CrashReporter.SetCrashDirectory(dir);
            CrashReporter.Mirror = p => mirrored.Add(p);
            try
            {
                CrashReporter.Unobserved(listener);
                CrashReporter.Unobserved(ListenerFault());
                Assert.Equal(2, CrashReporter.ListenerAborts);
                Assert.Empty(Directory.GetFiles(dir, "exception-*.txt"));
                Assert.DoesNotContain(mirrored, m => m.Contains("crash-listener"));

                CrashReporter.Unobserved(new AggregateException(otherSocket));
                Assert.Contains(Directory.GetFiles(dir, "exception-*.txt"), f => File.ReadAllText(f).Contains("ConnectionReset") || File.ReadAllText(f).Contains("inner[0] System.IO.IOException: x"));
                Assert.Equal(2, CrashReporter.ListenerAborts);
            }
            finally
            {
                CrashReporter.Mirror = null;
                CrashReporter.SetCrashDirectory(null);
                CrashReporter.ResetForTests();
            }
        }

        /// <summary>
        /// Build 37 (the owner's build-36 exception file): a failed real-money purchase reaches UnobservedTaskException as an
        /// AggregateException of the engine's PurchaseFailedException; the game already shows the failure, so it is one INFO line and a
        /// status count, no report file and no copy in Downloads. A mix with any other exception is still reported.
        /// </summary>
        [Fact]
        public void AFailedStorePurchaseIsALineNotAReport()
        {
            string dir = TestEnvironment.NewTempDir("crash-purchase");
            CrashReporter.Install();
            CrashReporter.ResetForTests();
            var mirrored = new List<string>();
            var info = new List<string>();
            CrashReporter.SetCrashDirectory(dir);
            CrashReporter.Mirror = p => mirrored.Add(p);
            CrashReporter.InfoLine = l => { lock (info) info.Add(l); };
            try
            {
                var failed = new AggregateException(new Gameloft.Engine.IapStoreComponent.PurchaseFailedException("Purchase failed"));
                var canceled = new AggregateException(new AggregateException(new Gameloft.Engine.IapStoreComponent.PurchaseCanceledException("Purchase canceled by the user")));
                Assert.Equal(CrashReporter.PurchaseFailedType, typeof(Gameloft.Engine.IapStoreComponent.PurchaseFailedException).FullName);
                Assert.NotNull(CrashReporter.FailedPurchaseKind(failed));
                Assert.Contains("was cancelled", CrashReporter.FailedPurchaseKind(canceled));
                Assert.Null(CrashReporter.FailedPurchaseKind(new AggregateException(new Gameloft.Engine.IapStoreComponent.PurchaseFailedException("x"), new InvalidOperationException("y"))));
                Assert.Null(CrashReporter.FailedPurchaseKind(new Gameloft.Engine.IapStoreComponent.PurchaseFailedException("not the task's aggregate")));
                Assert.Null(CrashReporter.FailedPurchaseKind(new AggregateException(new OtherStore.PurchaseFailedException())));   // another type of the same short name

                CrashReporter.Unobserved(failed);
                CrashReporter.Unobserved(canceled);
                Assert.Equal(2, CrashReporter.FailedPurchases);
                Assert.Empty(Directory.GetFiles(dir, "exception-*.txt"));
                Assert.Empty(mirrored);
                Assert.Equal(2, info.Count(l => l.StartsWith("unobserved task fault: the game's store purchase ", StringComparison.Ordinal)));
                Assert.Contains("failed store purchases: 2", CrashReporter.DescribeFailedPurchases());
                Assert.Contains("exception reports written: 0", CrashReporter.DescribeReports());

                CrashReporter.Unobserved(new AggregateException(new Gameloft.Engine.IapStoreComponent.PurchaseFailedException("x"), new InvalidOperationException("y")));
                Assert.Single(Directory.GetFiles(dir, "exception-*.txt"));
                Assert.Equal(2, CrashReporter.FailedPurchases);
            }
            finally
            {
                CrashReporter.InfoLine = null;
                CrashReporter.Mirror = null;
                CrashReporter.SetCrashDirectory(null);
                CrashReporter.ResetForTests();
            }
            Assert.Equal("", CrashReporter.DescribeFailedPurchases());
        }

        /// <summary>
        /// An exception as Mono's runtime prints it after an await (the owner's build-33 exception file had exactly these two
        /// frames; synthetic here: .NET 8's StreamReader completes the same race without a fault, so the frames are given).
        /// </summary>
        private static Exception WithFrames(Exception ex, params string[] frames)
        {
            var text = new System.Text.StringBuilder();
            foreach (string frame in frames) text.Append("  at ").Append(frame).Append('\n');
            return System.Runtime.ExceptionServices.ExceptionDispatchInfo.SetRemoteStackTrace(ex, text.ToString());
        }

        private const string ReadBuffer = "System.IO.StreamReader.ReadBufferAsync () [0x0023a] in <a1b2c3d4e5f60718a1b2c3d4e5f60718>:0 ";
        private const string ReadLine = "System.IO.StreamReader.ReadLineAsyncInternal () [0x00093] in <a1b2c3d4e5f60718a1b2c3d4e5f60718>:0 ";

        /// <summary>The build-33 device's fault: the listener's abandoned read, its reader disposed under it.</summary>
        private static AggregateException DisposedReaderFault()
        {
            return new AggregateException(WithFrames(new NullReferenceException("Object reference not set to an instance of an object"), ReadBuffer, ReadLine));
        }

        /// <summary>
        /// Build 34: the owner's build-33 exception file was the game's listener again (ReadLineAsync().WithCancellation in a using:
        /// the read is abandoned on a stop and the reader disposed, so the read's end meets a null decoder): an AggregateException
        /// whose only inner exception is a NullReferenceException with only the frames StreamReader.ReadBufferAsync &lt;-
        /// ReadLineAsyncInternal. That exact shape (async plumbing frames allowed) is filtered; a game or project frame, an inner
        /// exception, another exception type (ObjectDisposedException included), another innermost frame, another IOException and
        /// a listener fault mixed with another fault are reported as before; a mix of the two listener kinds is filtered (build 34
        /// review: each is benign on its own). A filtered fault leaves an INFO line for bootstrap.log and a status count.
        /// </summary>
        [Fact]
        public void TheDisposedReaderFaultOfAListenerIsALineAndEveryLookAlikeAReport()
        {
            Assert.True(CrashReporter.IsAbortedListenerRead(DisposedReaderFault()));
            Assert.True(CrashReporter.IsAbortedListenerRead(new AggregateException(DisposedReaderFault())));   // flattened
            Assert.True(CrashReporter.IsDisposedListenerRead(DisposedReaderFault().InnerExceptions[0]));
            // The same with the async plumbing .NET prints between them.
            Assert.True(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new NullReferenceException(),
                "System.IO.StreamReader.ReadBufferAsync(CancellationToken cancellationToken)",
                "System.Runtime.CompilerServices.ConfiguredValueTaskAwaitable`1.ConfiguredValueTaskAwaiter.GetResult()",
                "System.IO.StreamReader.ReadLineAsyncInternal(CancellationToken cancellationToken) in /_/StreamReader.cs:line 1",
                "System.Threading.Tasks.Task.ExecuteWithThreadLocal(Task& currentTaskSlot, Thread threadPoolThread)"))));

            // A game frame or a project frame anywhere: not the listener's read alone.
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new NullReferenceException(), ReadBuffer, ReadLine,
                "Gameloft.Util.MoreStreamReader.ReadLineAsync (System.IO.StreamReader reader, System.Threading.CancellationToken ct) [0x00010] in <x>:0 "))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new NullReferenceException(),
                ReadBuffer, "McvsOffline.GameDataHooks.Describe () [0x00001] in <x>:0 "))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new NullReferenceException(),
                ReadBuffer, "(wrapper managed-to-native) System.Object.__icall_wrapper_mono_gc_alloc_obj(intptr,intptr)"))));
            // An inner exception, another type, a subclass, another innermost frame, no frames.
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new NullReferenceException("x", new InvalidOperationException("y")), ReadBuffer, ReadLine))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new ObjectDisposedException("System.IO.StreamReader"), ReadBuffer, ReadLine))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new InvalidOperationException("x"), ReadBuffer, ReadLine))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new SubNullReference(), ReadBuffer, ReadLine))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(WithFrames(new NullReferenceException(), ReadLine, ReadBuffer))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(new NullReferenceException())));
            Assert.False(CrashReporter.IsAbortedListenerRead(DisposedReaderFault().InnerExceptions[0]));   // not the task's aggregate
            // An IOException of another kind with the same frames, and a listener fault with another fault.
            var reset = WithFrames(new IOException("x", new System.Net.Sockets.SocketException((int)System.Net.Sockets.SocketError.ConnectionReset)), ReadBuffer, ReadLine);
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(reset)));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(DisposedReaderFault().InnerExceptions[0], new TimeoutException("t"))));
            Assert.False(CrashReporter.IsAbortedListenerRead(new AggregateException(DisposedReaderFault().InnerExceptions[0], ListenerFault().InnerExceptions[0], reset)));
            // Build 34 review: the two listener kinds together are filtered (each is benign on its own).
            Assert.True(CrashReporter.IsAbortedListenerRead(new AggregateException(DisposedReaderFault().InnerExceptions[0], ListenerFault().InnerExceptions[0])));

            string dir = TestEnvironment.NewTempDir("crash-disposed-reader");
            CrashReporter.Install();
            CrashReporter.ResetForTests();
            var mirrored = new List<string>();
            var info = new List<string>();
            CrashReporter.SetCrashDirectory(dir);
            CrashReporter.Mirror = p => mirrored.Add(p);
            CrashReporter.InfoLine = l => info.Add(l);
            try
            {
                Assert.Equal("", CrashReporter.DescribeListenerAborts());
                CrashReporter.Unobserved(DisposedReaderFault());
                CrashReporter.Unobserved(ListenerFault());
                Assert.Equal(2, CrashReporter.ListenerAborts);
                Assert.Empty(Directory.GetFiles(dir, "exception-*.txt"));
                Assert.Empty(mirrored);
                Assert.Equal(new[]
                {
                    "unobserved task fault: a listener's abandoned read whose StreamReader was disposed under it (NullReferenceException in " +
                    "StreamReader.ReadBufferAsync; probably the game's chat/alert listener: ReadLineAsync().WithCancellation in a using), not reported (1 this start)",
                    "unobserved task fault: a listener's read of a closed HTTP stream (IOException 'Operation aborted' in StreamReader.ReadLineAsync; " +
                    "the game's chat/alert listener after StopListening), not reported (2 this start)",
                }, info);
                Assert.Equal(", listener reads filtered: 2 (unobserved task faults of listener reads, probably the game's chat/alert listeners, not reported)",
                             CrashReporter.DescribeListenerAborts());

                // Both kinds in one fault: one line that names both, no report.
                CrashReporter.Unobserved(new AggregateException(DisposedReaderFault().InnerExceptions[0], ListenerFault().InnerExceptions[0]));
                Assert.Equal(3, CrashReporter.ListenerAborts);
                Assert.Empty(Directory.GetFiles(dir, "exception-*.txt"));
                Assert.StartsWith("unobserved task fault: listener reads of both kinds: a listener's read of a closed HTTP stream (", info[2]);
                Assert.EndsWith("; and a listener's abandoned read whose StreamReader was disposed under it (NullReferenceException in StreamReader.ReadBufferAsync; " +
                                "probably the game's chat/alert listener: ReadLineAsync().WithCancellation in a using), not reported (3 this start)", info[2]);

                // Only the first lines; the count goes on.
                for (int i = 0; i < CrashReporter.ListenerAbortLines + 3; i++) CrashReporter.Unobserved(DisposedReaderFault());
                Assert.Equal(CrashReporter.ListenerAbortLines, info.Count);
                Assert.Equal(CrashReporter.ListenerAbortLines + 6, CrashReporter.ListenerAborts);
                // Build 40 (the tester's build-39 report, 6.4: 15 counted, 10 lines): the status part counts the lines not written.
                Assert.Equal(", listener reads filtered: 16 (unobserved task faults of listener reads, probably the game's chat/alert listeners, not reported; " +
                             "6 more listener fault lines not written (at most 10 per start))", CrashReporter.DescribeListenerAborts());

                // A look-alike is reported.
                CrashReporter.Unobserved(new AggregateException(WithFrames(new ObjectDisposedException("System.IO.StreamReader"), ReadBuffer, ReadLine)));
                Assert.Single(Directory.GetFiles(dir, "exception-*.txt"));
                Assert.Equal(CrashReporter.ListenerAbortLines + 6, CrashReporter.ListenerAborts);
            }
            finally
            {
                CrashReporter.InfoLine = null;
                CrashReporter.Mirror = null;
                CrashReporter.SetCrashDirectory(null);
                CrashReporter.ResetForTests();
            }
        }

        private sealed class SubNullReference : NullReferenceException
        {
        }

        /// <summary>
        /// Review finding: one shared budget of 5 let five unobserved task faults (routine: MoreAsync.WithCancellation never
        /// observes the task it abandons) silence the FATAL report that follows. Fatal and non-fatal budgets are separate.
        /// </summary>
        [Fact]
        public void NonFatalReportsNeverUseUpTheFatalReport()
        {
            string dir = TestEnvironment.NewTempDir("crash-budget");
            CrashReporter.Install();
            CrashReporter.ResetForTests();
            int flushes = 0;
            var mirrored = new List<string>();
            CrashReporter.SetCrashDirectory(dir);
            CrashReporter.FlushLogs = budget => flushes++;
            CrashReporter.Mirror = p => mirrored.Add(p);
            try
            {
                // An object first reported as an unobserved fault, then as the crash, gets its fatal report too.
                var both = new InvalidOperationException("first unobserved, then fatal");
                CrashReporter.Report("TaskScheduler.UnobservedTaskException", both, false);
                CrashReporter.Report("AppDomain.UnhandledException", both, true);
                Assert.Single(Directory.GetFiles(dir, "crash-*.txt"));

                // Use up the rest of the non-fatal budget and more.
                for (int i = 0; i < CrashReporter.NonFatalBudget + 3; i++)
                    CrashReporter.Report("TaskScheduler.UnobservedTaskException",
                                         new AggregateException(new OperationCanceledException("abandoned " + i)), false);
                // Exactly the budget, whatever the source (the hook is live: a real unobserved fault would count too).
                Assert.Equal(CrashReporter.NonFatalBudget, Directory.GetFiles(dir, "exception-*.txt").Length);
                int flushesBefore = flushes;

                // The crash after them is still reported: logcat, crash file, flush, mirror.
                var crash = new NullReferenceException("probe: InputSettingsComponent.OnStart after the non-fatal budget");
                CrashReporter.Report("AndroidEnvironment.UnhandledExceptionRaiser", crash, true);
                CrashReporter.Report("AppDomain.UnhandledException", crash, true);   // same object: once
                string[] crashes = Directory.GetFiles(dir, "crash-*.txt");
                Assert.Equal(2, crashes.Length);
                string file = Assert.Single(crashes, f => File.ReadAllText(f).Contains("after the non-fatal budget"));
                Assert.StartsWith("FATAL unhandled exception via AndroidEnvironment.UnhandledExceptionRaiser", File.ReadAllText(file));
                Assert.Equal(flushesBefore + 1, flushes);
                Assert.Equal(file, mirrored.Last());
                Assert.Equal(file, CrashReporter.LastCrashFile);

                // The fatal budget is bounded too.
                for (int i = 0; i < CrashReporter.FatalBudget + 2; i++)
                    CrashReporter.Report("AppDomain.UnhandledException", new Exception("fatal " + i), true);
                Assert.Equal(CrashReporter.FatalBudget, Directory.GetFiles(dir, "crash-*.txt").Length);
            }
            finally
            {
                CrashReporter.FlushLogs = null;
                CrashReporter.Mirror = null;
                CrashReporter.SetCrashDirectory(null);
                CrashReporter.ResetForTests();
            }
        }

        /// <summary>Design §5.4: crash and exception files are mirrored to Download/ and zipped for sharing: no ticket or password in them.</summary>
        [Fact]
        public void CrashFilesAreRedacted()
        {
            string dir = TestEnvironment.NewTempDir("crash-redact");
            CrashReporter.Install();
            CrashReporter.ResetForTests();
            CrashReporter.SetCrashDirectory(dir);
            const string ticket = "0123456789abcdef0123456789abcdef";
            try
            {
                CrashReporter.Context = () => "last request POST /auth/authorize password=hunter2secret";
                CrashReporter.Report("AppDomain.UnhandledException",
                                     new InvalidOperationException("could not open http://127.0.0.1:51780/_mcvs/ui/#t=" + ticket + " (cookie mcvs_s=" + ticket + ticket + ")"), true);
                string text = File.ReadAllText(Assert.Single(Directory.GetFiles(dir, "crash-*.txt")));
                Assert.Contains("/_mcvs/ui/#t=<redacted>", text);
                Assert.Contains("mcvs_s=<redacted>", text);
                Assert.Contains("password=hunt…<redacted>", text);
                Assert.DoesNotContain(ticket, text);
                Assert.DoesNotContain("hunter2secret", text);
                Assert.Contains("FATAL unhandled exception via AppDomain.UnhandledException", text);
            }
            finally
            {
                CrashReporter.Context = null;
                CrashReporter.SetCrashDirectory(null);
                CrashReporter.ResetForTests();
            }
        }

        /// <summary>
        /// Build 30: a mirror cycle streams each changed log through one 64 KB buffer instead of reading it into a new array of its
        /// size (0.5 MB per log in the owner's match: large-object garbage for the Mono GC that stops the game thread). The copies
        /// are the same bytes: a whole small file, and the last 2 MB of a bigger one.
        /// </summary>
        [Fact]
        public void TheLogMirrorCopiesTheSameTailWithoutAnArrayOfTheFilesSize()
        {
            string downloads = TestEnvironment.NewTempDir("mirror-stream-downloads");
            string logs = TestEnvironment.NewTempDir("mirror-stream-logs");
            string server = Path.Combine(logs, "server.log"), game = Path.Combine(logs, "game.log");
            var random = new Random(30);
            byte[] small = new byte[1500 * 1024];
            byte[] big = new byte[2 * 1024 * 1024 + 123457];
            random.NextBytes(small);
            random.NextBytes(big);
            File.WriteAllBytes(server, small);
            File.WriteAllBytes(game, big);
            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new[] { server, game }, logs, s => { })
            {
                SdkInt = () => 34,
                DownloadsDir = () => downloads,
                Scan = paths => { },
            };
            Assert.True(mirror.Open());
            mirror.CopyAll();   // warm-up (JIT, first file handles)
            File.AppendAllText(server, "x");
            File.AppendAllText(game, "y");
            long before = GC.GetAllocatedBytesForCurrentThread();
            mirror.CopyAll();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(allocated < 512 * 1024, "one cycle of two changed logs (1.5 MB and 2.1 MB) allocated " + allocated + " bytes");

            string target = Path.Combine(downloads, "MCVS-Offline");
            string p = mirror.SessionPrefix;
            Assert.Equal(small.Concat(new[] { (byte)'x' }).ToArray(), File.ReadAllBytes(Path.Combine(target, p + "server.log.txt")));
            byte[] gameNow = big.Concat(new[] { (byte)'y' }).ToArray();
            Assert.Equal(gameNow.Skip(gameNow.Length - 2 * 1024 * 1024).ToArray(), File.ReadAllBytes(Path.Combine(target, p + "game.log.txt")));
            Assert.Empty(Directory.GetFiles(target, "*.tmp"));
        }

        /// <summary>
        /// Design §7.5, D7 (the 0-byte uploads): every copy goes through a new temp file renamed over the old copy (a new file, never
        /// an in-place rewrite of the old one), one media scan per cycle lists what changed, rotated logs, unknown endpoints and this
        /// session's dumps are mirrored (again while they are still being written), old sessions and diagnostics pruned, leftover
        /// temp files deleted.
        /// </summary>
        [Fact]
        public void TheLogMirrorWritesThroughTempFilesAndAsksForAScan()
        {
            string downloads = TestEnvironment.NewTempDir("mirror-downloads");
            string logs = TestEnvironment.NewTempDir("mirror-logs");
            string target = Path.Combine(downloads, "MCVS-Offline");
            Directory.CreateDirectory(target);
            // Leftovers: a killed copy's temp file, seven old sessions, 25 old crash copies, a file of an earlier install.
            File.WriteAllText(Path.Combine(target, "20200101-000000-server.log.txt.3.tmp"), "partial");
            for (int i = 1; i <= 7; i++) File.WriteAllText(Path.Combine(target, "2020010" + i + "-000000-bootstrap.log.txt"), "old");
            for (int i = 0; i < 25; i++)
            {
                string crash = Path.Combine(target, "crash-20200101-0000" + i.ToString("00") + "-000-1.txt");
                File.WriteAllText(crash, "old crash");
                File.SetLastWriteTimeUtc(crash, new DateTime(2020, 1, 1, 0, 0, i, DateTimeKind.Utc));
            }
            File.WriteAllText(Path.Combine(target, "notes.txt"), "not ours");

            string server = Path.Combine(logs, "server.log"), bootstrap = Path.Combine(logs, "bootstrap.log"), game = Path.Combine(logs, "game.log");
            File.WriteAllText(server, "server line 1\n");
            File.WriteAllText(server + ".1", "the end of the previous session\n");
            File.WriteAllText(bootstrap, "boot\n");
            File.WriteAllText(Path.Combine(logs, "unknown-endpoints.jsonl"), "{\"path\":\"/x\"}\n");
            File.WriteAllText(Path.Combine(logs, "threaddump-20261026-101500.txt"), "dump");
            File.WriteAllText(Path.Combine(logs, "exit-1234-anr.txt"), "anr");
            string oldDump = Path.Combine(logs, "exception-20200101-000000-000-1.txt");
            File.WriteAllText(oldDump, "an older session's exception");
            File.SetLastWriteTimeUtc(oldDump, DateTime.UtcNow.AddDays(-2));

            var scans = new List<string[]>();
            var lines = new List<string>();
            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new[] { bootstrap, server, game }, logs, s => lines.Add(s))
            {
                SdkInt = () => 34,
                DownloadsDir = () => downloads,
                Scan = paths => scans.Add(paths),
                KeepSessions = 5,   // logging.keepStarts 4
            };
            Assert.Equal(2, new McvsOffline.Embedded.Android.PublicMirror(null, null, null).KeepSessions);   // the default: keepStarts 1
            Assert.Equal("starting", mirror.Describe());
            Assert.True(mirror.Open());
            string p = mirror.SessionPrefix;
            Assert.True(File.Exists(Path.Combine(target, p + "session.txt")));
            Assert.Empty(Directory.GetFiles(target, "*.tmp"));
            // Build 38 review: the first scan also lists the newest other session's copies again (its exit's scan may not have run).
            Assert.Equal(new[] { Path.Combine(target, p + "session.txt"), Path.Combine(target, "20200107-000000-bootstrap.log.txt") }.OrderBy(x => x),
                         Assert.Single(scans).OrderBy(x => x));
            // 5 sessions kept (ours and the four newest old ones), 20 diagnostics, the foreign file untouched.
            Assert.Contains("[mirror] keeping 5 starts: deleted 8 copies (0.0 MB)", lines);
            Assert.Equal(4, Directory.GetFiles(target, "2020010?-000000-bootstrap.log.txt").Length);
            Assert.False(File.Exists(Path.Combine(target, "20200103-000000-bootstrap.log.txt")));
            Assert.Equal(20, Directory.GetFiles(target, "crash-*.txt").Length);
            Assert.False(File.Exists(Path.Combine(target, "crash-20200101-000004-000-1.txt")));
            Assert.True(File.Exists(Path.Combine(target, "crash-20200101-000005-000-1.txt")));
            Assert.True(File.Exists(Path.Combine(target, "notes.txt")));

            scans.Clear();
            mirror.CopyAll();
            string[] scanned = Assert.Single(scans);
            var expected = new[]
            {
                p + "bootstrap.log.txt", p + "server.log.txt", p + "server.log.1.txt", p + "unknown-endpoints.jsonl.txt",
                "threaddump-20261026-101500.txt", "exit-1234-anr.txt",
            };
            Assert.Equal(expected.Select(n => Path.Combine(target, n)).OrderBy(x => x), scanned.OrderBy(x => x));
            Assert.Equal("server line 1\n", File.ReadAllText(Path.Combine(target, p + "server.log.txt")));
            Assert.Equal("the end of the previous session\n", File.ReadAllText(Path.Combine(target, p + "server.log.1.txt")));
            Assert.False(File.Exists(Path.Combine(target, "exception-20200101-000000-000-1.txt")));   // an older session's: not again
            Assert.Empty(Directory.GetFiles(target, "*.tmp"));
            Assert.StartsWith("active, 7 files, last copy ", mirror.Describe());

            // Nothing changed: no copy, no scan.
            scans.Clear();
            mirror.CopyAll();
            Assert.Empty(scans);

            // The log grows: only that copy is rewritten (through a temp file) and scanned; a rotation copies .1 once more.
            string serverCopy = Path.Combine(target, p + "server.log.txt");
            string heldServerCopy = HoldOldFile(serverCopy, Path.Combine(downloads, "held-server-copy"));
            File.AppendAllText(server, "server line 2\n");
            mirror.CopyAll();
            Assert.Equal(new[] { serverCopy }, Assert.Single(scans));
            Assert.Equal("server line 1\nserver line 2\n", File.ReadAllText(serverCopy));
            // A new file took the name: the old one, still reachable through the second name, kept its text. An in-place
            // O_TRUNC rewrite of the old copy (what left MediaStore with a stale or 0 size) would have changed it too.
            Assert.Equal("server line 1\n", File.ReadAllText(heldServerCopy));
            scans.Clear();
            File.WriteAllText(server + ".1", "rotated again\n");
            mirror.CopyAll();
            Assert.Equal(new[] { Path.Combine(target, p + "server.log.1.txt") }, Assert.Single(scans));

            // A thread dump is written for up to 10 s and an ANR trace streams in on the exit-reasons thread: copied again while
            // they change (through new files as well), not once at whatever size the first cycle saw.
            scans.Clear();
            string dumpCopy = Path.Combine(target, "threaddump-20261026-101500.txt"), anrCopy = Path.Combine(target, "exit-1234-anr.txt");
            string heldDumpCopy = HoldOldFile(dumpCopy, Path.Combine(downloads, "held-dump-copy"));
            File.AppendAllText(Path.Combine(logs, "threaddump-20261026-101500.txt"), " continued");
            File.AppendAllText(Path.Combine(logs, "exit-1234-anr.txt"), " trace");
            mirror.CopyAll();
            Assert.Equal(new[] { anrCopy, dumpCopy }, Assert.Single(scans).OrderBy(x => x, StringComparer.Ordinal));
            Assert.Equal("dump continued", File.ReadAllText(dumpCopy));
            Assert.Equal("anr trace", File.ReadAllText(anrCopy));
            Assert.Equal("dump", File.ReadAllText(heldDumpCopy));
            scans.Clear();
            mirror.CopyAll();
            Assert.Empty(scans);   // finished: not copied again

            // The crash path copies at once and scans.
            scans.Clear();
            string crashFile = Path.Combine(logs, "crash-20261026-101600-000-1.txt");
            File.WriteAllText(crashFile, "FATAL");
            mirror.CopyCrashFile(crashFile);
            Assert.Contains(Path.Combine(target, "crash-20261026-101600-000-1.txt"), Assert.Single(scans));
            // Still at most 20 crash/thread-dump/exception/exit copies in all: the oldest crash copies made room.
            Assert.Equal(20, Directory.GetFiles(target, "crash-*.txt").Length + Directory.GetFiles(target, "threaddump-*").Length +
                             Directory.GetFiles(target, "exit-*").Length);
            Assert.True(File.Exists(Path.Combine(target, "crash-20261026-101600-000-1.txt")));
            Assert.True(File.Exists(Path.Combine(target, "threaddump-20261026-101500.txt")));
            Assert.True(File.Exists(Path.Combine(target, "exit-1234-anr.txt")));

            // An exception file the crash path copied is not copied again by the next cycle; it grows: copied again.
            string exceptionFile = Path.Combine(logs, "exception-20261026-101700-000-2.txt");
            File.WriteAllText(exceptionFile, "unobserved");
            mirror.CopyCrashFile(exceptionFile);
            scans.Clear();
            mirror.CopyAll();
            Assert.Empty(scans);
            File.AppendAllText(exceptionFile, " and more");
            mirror.CopyAll();
            Assert.Equal(new[] { Path.Combine(target, "exception-20261026-101700-000-2.txt") }, Assert.Single(scans));
            Assert.Equal("unobserved and more", File.ReadAllText(Path.Combine(target, "exception-20261026-101700-000-2.txt")));
            Assert.Equal(20, new[] { "crash-*", "threaddump-*", "exception-*", "exit-*" }.Sum(pattern => Directory.GetFiles(target, pattern).Length));
            Assert.Empty(Directory.GetFiles(target, "*.tmp"));
        }

        /// <summary>
        /// A second name for <paramref name="path"/> (a hard link, libc link): it keeps the file's text when the mirror replaces the
        /// copy with a new file, and shows any in-place rewrite of it.
        /// </summary>
        private static string HoldOldFile(string path, string secondName)
        {
            Assert.True(Libc.link(path, secondName) == 0, "link failed, errno " + Marshal.GetLastWin32Error());
            return secondName;
        }

        private static class Libc
        {
            [DllImport("libc", SetLastError = true)]
            public static extern int link(string oldpath, string newpath);
        }

        /// <summary>
        /// Build 38: <see cref="McvsOffline.Embedded.Android.PublicMirror.CopyNow"/> copies at once from any thread, waits at most its
        /// budget for the periodic cycle's lock, and does nothing while the mirror is off.
        /// </summary>
        [Fact]
        public void TheLogMirrorCopiesNowOnlyWhenItsLockIsFreeInTime()
        {
            string downloads = TestEnvironment.NewTempDir("mirror-copynow");
            string logs = TestEnvironment.NewTempDir("mirror-copynow-logs");
            string server = Path.Combine(logs, "server.log");
            File.WriteAllText(server, "line 1\n");
            var off = new McvsOffline.Embedded.Android.PublicMirror(new[] { server }, logs, null) { SdkInt = () => 29, DownloadsDir = () => downloads };
            Assert.False(off.CopyNow(0));   // not opened
            Assert.False(off.Open());
            Assert.False(off.CopyNow(0));   // off before Android 11

            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new[] { server }, logs, null) { SdkInt = () => 34, DownloadsDir = () => downloads };
            Assert.True(mirror.Open());
            string copy = Path.Combine(downloads, "MCVS-Offline", mirror.SessionPrefix + "server.log.txt");
            Assert.True(mirror.CopyNow(0));
            Assert.Equal("line 1\n", File.ReadAllText(copy));
            File.AppendAllText(server, "the last line before the exit\n");
            Assert.True(mirror.CopyNow(0));
            Assert.Equal("line 1\nthe last line before the exit\n", File.ReadAllText(copy));
            Assert.Equal(2, mirror.CopiesOnDemand);

            // The periodic cycle (here: the crash path) holds the lock: CopyNow gives up after its budget.
            var gate = (object)typeof(McvsOffline.Embedded.Android.PublicMirror)
                .GetField("gate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(mirror);
            using (var held = new ManualResetEventSlim(false))
            using (var release = new ManualResetEventSlim(false))
            {
                var holder = new Thread(() => { lock (gate) { held.Set(); release.Wait(); } });
                holder.Start();
                Assert.True(held.Wait(5000));
                var watch = System.Diagnostics.Stopwatch.StartNew();
                Assert.False(mirror.CopyNow(200));
                Assert.InRange(watch.ElapsedMilliseconds, 150, 5000);
                release.Set();
                holder.Join();
            }
            Assert.Equal(2, mirror.CopiesOnDemand);
        }

        [Fact]
        public void TheLogMirrorStaysOffBeforeAndroid11()
        {
            var lines = new List<string>();
            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new string[0], null, s => lines.Add(s))
            {
                SdkInt = () => 29,
                DownloadsDir = () => TestEnvironment.NewTempDir("mirror-29"),
            };
            Assert.False(mirror.Open());
            Assert.Equal("off: Android API 29 (< 30)", mirror.Describe());
            Assert.Contains("[mirror] Android API 29 (< 30): no copy of the logs in Download/", lines);
        }

        /// <summary>
        /// Build 37 (the owner's build-36 log: "[mirror] copy failed, stopping: DirectoryNotFoundException" about a minute after the
        /// start, then no copy for the session): a folder that is gone is created again and every file copied again, at most
        /// <see cref="McvsOffline.Embedded.Android.PublicMirror.MaxRecreates"/> times per session; after that the mirror stops.
        /// </summary>
        [Fact]
        public void TheLogMirrorRecreatesAFolderThatIsGoneAFewTimesThenStops()
        {
            string downloads = TestEnvironment.NewTempDir("mirror-gone");
            string logs = TestEnvironment.NewTempDir("mirror-gone-logs");
            string target = Path.Combine(downloads, "MCVS-Offline");
            string bootstrap = Path.Combine(logs, "bootstrap.log");
            File.WriteAllText(bootstrap, "boot\n");
            File.WriteAllText(Path.Combine(logs, "exception-20991231-000000-000-1.txt"), "an exception of this session");
            var lines = new List<string>();
            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new[] { bootstrap }, logs, s => lines.Add(s))
            {
                SdkInt = () => 34,
                DownloadsDir = () => downloads,
            };
            Assert.True(mirror.Open());
            mirror.CopyCycle();
            string p = mirror.SessionPrefix;
            Assert.True(File.Exists(Path.Combine(target, p + "bootstrap.log.txt")));
            for (int i = 1; i <= McvsOffline.Embedded.Android.PublicMirror.MaxRecreates; i++)
            {
                Directory.Delete(target, true);
                File.AppendAllText(bootstrap, "line " + i + "\n");
                mirror.CopyCycle();
                Assert.Equal(i, mirror.Recreates);
                Assert.StartsWith("active, ", mirror.Describe());
                Assert.Contains("[mirror] the folder was gone: recreated (" + i + " of at most 3 per session); every file is copied again", lines);
                Assert.Contains("line " + i, File.ReadAllText(Path.Combine(target, p + "bootstrap.log.txt")));
                Assert.True(File.Exists(Path.Combine(target, "exception-20991231-000000-000-1.txt")));   // copied again, not only the changed log
                Assert.True(File.Exists(Path.Combine(target, p + "session.txt")));
            }
            Directory.Delete(target, true);
            File.AppendAllText(bootstrap, "once more\n");
            mirror.CopyCycle();
            Assert.Equal("off: copy failed (DirectoryNotFoundException, the folder was gone again)", mirror.Describe());
            Assert.Contains(lines, l => l.StartsWith("[mirror] copy failed, stopping: DirectoryNotFoundException") && l.EndsWith("(the folder was gone again after 3 recreations)"));
            mirror.CopyCycle();   // off: nothing more
            Assert.False(Directory.Exists(target));
        }

        /// <summary>The Downloads copies follow logging.keepStarts: the sessions of the kept starts, nothing else of the folder.</summary>
        [Fact]
        public void TheLogMirrorKeepsTheSessionsOfTheKeptStarts()
        {
            string downloads = TestEnvironment.NewTempDir("logret-mirror-sessions");
            string target = Path.Combine(downloads, "MCVS-Offline");
            Directory.CreateDirectory(target);
            foreach (string prefix in new[] { "20200101-080000-", "20200102-190211-", "20200103-200000-" })
            {
                File.WriteAllText(Path.Combine(target, prefix + "session.txt"), "s");
                File.WriteAllText(Path.Combine(target, prefix + "server.log.txt"), "server");
                File.WriteAllText(Path.Combine(target, prefix + "game.log.1.txt"), "game");
            }
            string[] foreign = { "mcvs-save-x.json", "mcvs-logs-20261029-101010.zip", "notes.txt", "20261029-1010-x.txt", "2026102a-101010-x.txt" };
            foreach (string name in foreign) File.WriteAllText(Path.Combine(target, name), "keep");
            var lines = new List<string>();
            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new string[0], null, s => lines.Add(s))
            {
                SdkInt = () => 34,
                DownloadsDir = () => downloads,
                KeepSessions = 2,
            };
            Assert.True(mirror.Open());
            var names = Directory.GetFiles(target).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
            var expected = foreign.Concat(new[] { "20200103-200000-session.txt", "20200103-200000-server.log.txt", "20200103-200000-game.log.1.txt",
                                                  mirror.SessionPrefix + "session.txt" }).OrderBy(n => n, StringComparer.Ordinal).ToList();
            Assert.Equal(expected, names);   // this start and the newest earlier one
            Assert.Contains("[mirror] keeping 2 starts: deleted 6 copies (0.0 MB)", lines);
            Assert.Equal("20261028-200000-", McvsOffline.Embedded.Android.PublicMirror.SessionPrefixOf("20261028-200000-x"));
            Assert.Null(McvsOffline.Embedded.Android.PublicMirror.SessionPrefixOf("2026102a-200000-x"));
            Assert.Null(McvsOffline.Embedded.Android.PublicMirror.SessionPrefixOf("20261028-200000-"));
        }

        /// <summary>
        /// Session names are local times: after a trip west (or the DST fall-back hour) the previous start sorts below an older
        /// one. The sessions are ranked by their copies' write times (UTC), and this session is never deleted.
        /// </summary>
        [Fact]
        public void TheLogMirrorRanksSessionsByWriteTimeNotByTheirLocalTimeNames()
        {
            string downloads = TestEnvironment.NewTempDir("logret-mirror-tz");
            string target = Path.Combine(downloads, "MCVS-Offline");
            Directory.CreateDirectory(target);
            DateTime now = DateTime.UtcNow;
            // "older": two days ago, at 18:00 local (UTC+2); "previous": yesterday, at 11:30 local after flying to UTC-5.
            var sessions = new[] { ("29991231-180000-", now.AddDays(-2)), ("29991231-113000-", now.AddDays(-1)) };
            foreach (var (prefix, written) in sessions)
            {
                foreach (string name in new[] { "session.txt", "server.log.txt" })
                {
                    string path = Path.Combine(target, prefix + name);
                    File.WriteAllText(path, "s");
                    File.SetLastWriteTimeUtc(path, written);
                }
            }
            var lines = new List<string>();
            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new string[0], null, s => lines.Add(s))
            {
                SdkInt = () => 34,
                DownloadsDir = () => downloads,
                KeepSessions = 2,
            };
            Assert.True(mirror.Open());
            var names = Directory.GetFiles(target).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
            Assert.Equal(new[] { "29991231-113000-server.log.txt", "29991231-113000-session.txt", mirror.SessionPrefix + "session.txt" }
                             .OrderBy(n => n, StringComparer.Ordinal), names);   // the previous start stays, the older one goes

            // The ranking itself: this session is never deleted, even with the oldest time and the lowest name.
            var times = new Dictionary<string, DateTime>(StringComparer.Ordinal)
            {
                ["20261029-080000-"] = now.AddDays(-9),   // this one (clock wrong right now)
                ["20261029-180000-"] = now.AddDays(-2),
                ["20261029-113000-"] = now.AddDays(-1),
                ["20261028-120000-"] = now.AddDays(-1),   // tie: the higher name stays
            };
            Assert.Equal(new[] { "20261028-120000-", "20261029-180000-" },
                         McvsOffline.Embedded.Android.PublicMirror.SessionsToDelete(times, "20261029-080000-", 2));
            Assert.Equal(new[] { "20261029-113000-", "20261028-120000-", "20261029-180000-" },
                         McvsOffline.Embedded.Android.PublicMirror.SessionsToDelete(times, "20261029-080000-", 1));
            Assert.Empty(McvsOffline.Embedded.Android.PublicMirror.SessionsToDelete(times, "20261029-080000-", 4));
        }

        /// <summary>After the clock went back (LogRetention) neither names nor times rank the sessions: none is deleted.</summary>
        [Fact]
        public void TheLogMirrorKeepsEverySessionAfterTheClockWentBack()
        {
            string downloads = TestEnvironment.NewTempDir("logret-mirror-clock");
            string target = Path.Combine(downloads, "MCVS-Offline");
            Directory.CreateDirectory(target);
            foreach (string prefix in new[] { "20200101-080000-", "20200102-190211-", "20200103-200000-" })
                File.WriteAllText(Path.Combine(target, prefix + "session.txt"), "s");
            var mirror = new McvsOffline.Embedded.Android.PublicMirror(new string[0], null, null)
            {
                SdkInt = () => 34,
                DownloadsDir = () => downloads,
                KeepSessions = 1,
                KeepAllSessions = true,
            };
            Assert.True(mirror.Open());
            Assert.Equal(4, Directory.GetFiles(target, "*-session.txt").Length);
        }

        [Fact]
        public void TheLogMirrorDropsDiagnosticCopiesOfOlderStartsThenCapsThem()
        {
            DateTime cutoff = new DateTime(2026, 10, 28, 19, 2, 11, DateTimeKind.Utc);
            string Folder(string name, int older, int newer)
            {
                string downloads = TestEnvironment.NewTempDir(name);
                string target = Path.Combine(downloads, "MCVS-Offline");
                Directory.CreateDirectory(target);
                for (int i = 0; i < older; i++)
                {
                    string path = Path.Combine(target, "threaddump-20261027-0800" + i.ToString("00") + ".txt");
                    File.WriteAllText(path, "old");
                    File.SetLastWriteTimeUtc(path, cutoff.AddHours(-1).AddSeconds(i));
                }
                for (int i = 0; i < newer; i++)
                {
                    string path = Path.Combine(target, "crash-20261028-2000" + i.ToString("00") + "-000-1.txt");
                    File.WriteAllText(path, "new");
                    File.SetLastWriteTimeUtc(path, cutoff.AddMinutes(10).AddSeconds(i));
                }
                return downloads;
            }
            int Count(string downloads, string pattern) => Directory.GetFiles(Path.Combine(downloads, "MCVS-Offline"), pattern).Length;

            // Older than the oldest kept start: gone; the newer ones stay.
            string a = Folder("logret-mirror-diag", 4, 3);
            var lines = new List<string>();
            Assert.True(new McvsOffline.Embedded.Android.PublicMirror(new string[0], null, s => lines.Add(s))
            {
                SdkInt = () => 34, DownloadsDir = () => a, DiagnosticsBeforeUtc = cutoff,
            }.Open());
            Assert.Equal(0, Count(a, "threaddump-*"));
            Assert.Equal(3, Count(a, "crash-*"));
            Assert.Contains("[mirror] keeping 2 starts: deleted 4 copies (0.0 MB)", lines);

            // Then the count cap still applies to what is left.
            string b = Folder("logret-mirror-cap", 2, 23);
            Assert.True(new McvsOffline.Embedded.Android.PublicMirror(new string[0], null, null)
            {
                SdkInt = () => 34, DownloadsDir = () => b, DiagnosticsBeforeUtc = cutoff,
            }.Open());
            Assert.Equal(0, Count(b, "threaddump-*"));
            Assert.Equal(McvsOffline.Embedded.Android.PublicMirror.KeepDiagnostics, Count(b, "crash-*"));
            Assert.False(File.Exists(Path.Combine(b, "MCVS-Offline", "crash-20261028-200002-000-1.txt")));
            Assert.True(File.Exists(Path.Combine(b, "MCVS-Offline", "crash-20261028-200003-000-1.txt")));

            // No cutoff (not enough starts recorded): only the count cap, as before.
            string c = Folder("logret-mirror-nocut", 4, 3);
            Assert.True(new McvsOffline.Embedded.Android.PublicMirror(new string[0], null, null) { SdkInt = () => 34, DownloadsDir = () => c }.Open());
            Assert.Equal(4, Count(c, "threaddump-*"));
            Assert.Equal(3, Count(c, "crash-*"));
        }

        [Fact]
        public void WatchdogReportsAStalledGameThreadAndItsRecovery()
        {
            var reports = new ConcurrentQueue<string>();
            var dumps = new ConcurrentQueue<int>();
            FakeGameApplication.Instance = new FakeGameApplication();
            var watchdog = new GameThreadWatchdog(() => "last request #5 GET /config/c/datacenters", s => reports.Enqueue(s),
                                                  comm => "    \"main\" RUNNABLE\n", 50, new[] { 400, 800 },
                                                  (tid, comm) => dumps.Enqueue(tid));
            Assert.True(watchdog.Bind(typeof(FakeGameApplication)));
            watchdog.Start();
            try
            {
                // A pumping game thread: no report.
                var pump = new Thread(() =>
                {
                    int until = Environment.TickCount + 600;
                    while (Environment.TickCount < until)
                    {
                        FakeGameApplication.Instance.Context.Drain();
                        FakeGameApplication.Instance.totalTime += 0.016;
                        Thread.Sleep(10);
                    }
                });
                pump.Start();
                pump.Join();
                Assert.True(watchdog.Beats > 0);
                Assert.Empty(reports.Where(r => r.Contains("STALL")));
                Assert.NotEqual(0, watchdog.GameTid);   // gettid() through libc on Linux

                // The game thread stops draining its queue: snapshots at 400 and 800 ms, Java stacks in the second.
                SpinWait.SpinUntil(() => reports.Count(r => r.Contains("STALL")) >= 2, 5000);
                List<string> stalls = reports.Where(r => r.Contains("STALL")).ToList();
                Assert.Equal(2, stalls.Count);
                Assert.Contains("server: last request #5", stalls[0]);
                Assert.Contains("game thread " + watchdog.GameTid + ": '", stalls[0]);
                Assert.Contains(" syscall ", stalls[0]);
                Assert.DoesNotContain("Java stacks", stalls[0]);
                Assert.Contains("Java stacks:\n    \"main\" RUNNABLE", stalls[1]);
                SpinWait.SpinUntil(() => dumps.Count > 0, 5000);   // the thread dump starts with the second snapshot
                Assert.Equal(new[] { watchdog.GameTid }, dumps.ToArray());
                Assert.Equal(1, FakeGameApplication.Instance.Context.Pending);   // at most one heartbeat outstanding

                // A recovered game thread keeps draining its queue; a single drain can race the watchdog's loop.
                SpinWait.SpinUntil(() =>
                {
                    FakeGameApplication.Instance.Context.Drain();
                    return reports.Any(r => r.Contains("runs again"));
                }, 5000);
                Assert.Contains(reports, r => r.Contains("runs again"));

                // In the background the game does not update: not a stall.
                FakeGameApplication.Instance.suspendUpdateInBackground = true;
                int before = reports.Count(r => r.Contains("STALL"));
                Thread.Sleep(1000);
                Assert.Equal(before, reports.Count(r => r.Contains("STALL")));
            }
            finally
            {
                watchdog.Stop();
                FakeGameApplication.Instance = null;
            }
        }

        [Fact]
        public void NativeThreadsDescribeThisProcess()
        {
            int tid = NativeThreads.CurrentTid();
            Assert.True(tid > 0);
            Assert.Contains(tid, NativeThreads.Tids());
            string line = NativeThreads.Describe(tid, true);
            Assert.Contains(" state R", line);   // the calling thread is running
            Assert.Equal("futex: waiting for a lock or condition", NativeThreads.SyscallName("98 0x7 0x80 0x0"));
            Assert.Equal("in user space", NativeThreads.SyscallName("running"));
            Assert.True(NativeThreads.CpuTicks(NativeThreads.StatFields(tid)) >= 0);
        }

        [Fact]
        public void ThreadDumpShowsWhereABlockedThreadSleeps()
        {
            var gate = new object();
            int blockedTid = 0;
            var entered = new ManualResetEventSlim(false);
            var sections = new List<string>();
            string file = Path.Combine(Path.GetTempPath(), "mcvs-threaddump-test-" + Guid.NewGuid().ToString("N") + ".txt");
            Thread blocked = null;
            Monitor.Enter(gate);
            try
            {
                blocked = new Thread(() =>
                {
                    blockedTid = NativeThreads.CurrentTid();
                    entered.Set();
                    lock (gate) { }   // sleeps in a futex until the test lets go
                });
                blocked.IsBackground = true;
                blocked.Start();
                entered.Wait(5000);
                SpinWait.SpinUntil(() => (NativeThreads.Read("/proc/self/task/" + blockedTid + "/wchan") ?? "").Contains("futex"), 5000);

                ThreadDump.Capture(blockedTid, ThreadDump.Related(blockedTid, "no-such-comm"), file, 1000, s => sections.Add(s));
            }
            finally
            {
                Monitor.Exit(gate);
                blocked?.Join(5000);
                try { File.Delete(file); } catch (Exception) { }
            }
            string all = string.Join("\n", sections);
            Assert.StartsWith("[threaddump] native view: dumpable ", sections[0]);
            // Build 33: the header says how long the thread list took and the garbage collections meanwhile.
            Assert.Matches(@"^\[threaddump\] native view: [^\n]*; \d+ ms into the capture, GC gen0 \+\d+, gen2 \+\d+ since it started\n", sections[0]);
            string line = sections[0].Split('\n').Single(l => l.StartsWith("  " + blockedTid + " ", StringComparison.Ordinal));
            Assert.Contains("futex(", line);   // syscall readable (dumpable raised and restored)
            Assert.Contains("timeout none (untimed wait)", line);
            Assert.Contains("[threaddump] native stack of " + blockedTid + " (raw):", all);
            Assert.Contains("libc", sections.First(s => s.StartsWith("[threaddump] native stack of " + blockedTid + " (named)", StringComparison.Ordinal)));
            Assert.Contains("[threaddump] managed dump unavailable", all);   // CoreCLR: no Mono runtime exports
        }

        [Fact]
        public void ThreadDumpFindsTheDumpFlagOfTheShippedRuntime()
        {
            // libmonosgen-2.0.so (Mono 2020-02/165f4b03417, arm64) at 0x1da64c: mono_threads_request_thread_dump.
            Assert.Equal(0x3735d0L, ThreadDump.DecodeDumpFlag(0xb0000cc8u, 0x320003e9u, 0x39174109u, 0x1400f9d5u, 0x1da64cL));
            Assert.Equal(0L, ThreadDump.DecodeDumpFlag(0xb0000cc8u, 0x52800029u, 0x39174109u, 0x1400f9d5u, 0x1da64cL));   // other code
            Assert.Equal(0L, ThreadDump.DecodeDumpFlag(0xd503201fu, 0x320003e9u, 0x39174109u, 0x1400f9d5u, 0x1da64cL));
        }

        /// <summary>The members the watchdog reads from Gameloft.Engine.GameApplication, by the same names.</summary>
        private sealed class FakeGameApplication
        {
            public static FakeGameApplication Instance { get; set; }

            public FakeContext Context { get; } = new FakeContext();

            internal double totalTime;
            internal bool suspendUpdateInBackground;
        }

        private sealed class FakeContext : SynchronizationContext
        {
            private readonly ConcurrentQueue<KeyValuePair<SendOrPostCallback, object>> items = new ConcurrentQueue<KeyValuePair<SendOrPostCallback, object>>();

            public int Pending { get { return items.Count; } }

            public override void Post(SendOrPostCallback d, object state)
            {
                items.Enqueue(new KeyValuePair<SendOrPostCallback, object>(d, state));
            }

            public void Drain()
            {
                while (items.TryDequeue(out var item)) item.Key(item.Value);
            }
        }
    }
}

namespace Gameloft.Engine
{
    /// <summary>Build 37 test stand-in: the engine's store exceptions have these full names (Gameloft.Engine.dll, both builds).</summary>
    public class IapStoreComponent
    {
        public class PurchaseFailedException : System.Exception
        {
            public PurchaseFailedException(string message) : base(message) { }
        }

        public class PurchaseCanceledException : System.Exception
        {
            public PurchaseCanceledException(string message) : base(message) { }
        }
    }
}

namespace OtherStore
{
    public class PurchaseFailedException : System.Exception
    {
    }
}
