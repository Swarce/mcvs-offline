using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using McvsOffline.Embedded.Diagnostics;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 32 review: a hitch's managed dump goes to the log filtered (<see cref="ThreadDump.EnteredFromNative"/>), every thread
    /// stays in the file. The sample has the shape of the owner's build-31 dump (threaddump-20261111-182137.txt): stray text before
    /// the first thread, the header and the first frame on one line, the game thread under <c>_UpdateWorlds</c> and the render
    /// thread under <c>_OnAfter3DRender</c> (the two blocks the filter kept of that dump's 54), the server's and the pool's threads.
    /// </summary>
    public class ThreadDumpEmitTests
    {
        private const string Path = "/storage/emulated/0/McvsOffline/logs/threaddump-hitch-20261111-182137.txt";

        private static string Sample(int gameFrames)
        {
            var sb = new StringBuilder();
            sb.Append("Init_private\n\n");
            sb.Append("\"mcvs-status\"  at <unknown> <0xffffffff>\n");
            sb.Append("  at (wrapper managed-to-native) System.Threading.Thread.SleepInternal (int) <0x00007>\n");
            sb.Append("  at McvsOffline.Embedded.EmbeddedHost.StatusLoop (int) [0x0002f] in <17e7>:0\n\n");
            sb.Append("\"Thread-29\"  at Gameloft.Templates.TName.op_Equality (Gameloft.Templates.TName,Gameloft.Templates.TName) [0x00000] in <a1>:0\n");
            for (int i = 0; i < gameFrames; i++)
                sb.Append("  at Gameloft.Templates.JsonTemplateReader.ReadNode (Gameloft.Templates.TName,Newtonsoft.Json.Linq.JToken,int) [0x000").Append(i % 10).Append("0] in <a1>:0\n");
            sb.Append("  at Gameloft.Engine.GameApplication.UpdateWorlds (double,double) [0x00012] in <e1>:0\n");
            sb.Append("  at (wrapper native-to-managed) Gameloft.Engine.GameApplication._UpdateWorlds (double,double) <0x00053>\n\n");
            sb.Append("\"<unnamed thread>\"  at <unknown> <0xffffffff>\n");
            sb.Append("  at Gameloft.Util.ThreadPool.Worker () [0x00016] in <73ed>:0\n\n");
            sb.Append("\"RenderThread\"  at <unknown> <0xffffffff>\n");
            sb.Append("  at (wrapper native-to-managed) Gameloft.Engine.World._OnAfter3DRender (intptr) <0x0004b>\n");
            return sb.ToString();
        }

        [Fact]
        public void TheFilteredEmitKeepsTheThreadsNativeCodeEnteredAndCountsTheOthers()
        {
            var lines = new List<string>();
            int skipped = ThreadDump.EmitDump(Sample(60), Path, lines.Add, ThreadDump.EnteredFromNative);
            Assert.Equal(2, skipped);   // mcvs-status and the pool worker; the stray "Init_private" is no thread block
            Assert.All(lines, l => Assert.StartsWith("[threaddump] ", l));
            Assert.All(lines, l => Assert.False(l.EndsWith("\n", StringComparison.Ordinal)));
            string all = string.Join("\n", lines.Take(lines.Count - 1));   // the closing line names the left-out blocks
            Assert.DoesNotContain("mcvs-status", all);
            Assert.DoesNotContain("ThreadPool.Worker", all);
            Assert.DoesNotContain("Init_private", all);
            // The game thread's long block is split into entries of at most ~2800 characters, in order, header first.
            int gameEntries = lines.Count - 2;   // the render thread's one entry and the closing line
            Assert.True(gameEntries >= 2, string.Join("\n---\n", lines));
            Assert.StartsWith("[threaddump] \"Thread-29\" (the game thread)  at Gameloft.Templates.TName.op_Equality", lines[0]);
            Assert.All(lines.Take(gameEntries), l => Assert.True(l.Length <= 2800 + 200, l.Length.ToString()));
            Assert.Contains("_UpdateWorlds", lines[gameEntries - 1]);
            Assert.Equal(60, lines.Take(gameEntries).Sum(l => CountOf(l, "JsonTemplateReader.ReadNode")));
            Assert.StartsWith("[threaddump] \"RenderThread\"  at", lines[gameEntries]);
            Assert.Single(lines, l => l.Contains("(the game thread)  at"));
            Assert.Equal("[threaddump] 2 other thread blocks are only in " + Path + "; by name: 'mcvs-status' 1, '<unnamed thread>' 1; the game thread's block was " +
                         "recognised: the one marked '(the game thread)' above (under GameApplication._UpdateWorlds)", lines.Last());
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.3: the extract had the render thread's block only): without a block under
        /// <c>GameApplication._UpdateWorlds</c> the closing line says the game thread's block is not in the extract, and it names the
        /// left-out blocks by thread name, most first, with how many have no managed frame (bounded); the cause is called inferred.
        /// </summary>
        [Fact]
        public void TheClosingLineNamesTheLeftOutBlocksAndAMissingGameThread()
        {
            var sb = new StringBuilder();
            sb.Append("\"<unnamed thread>\"  at <unknown> <0xffffffff>\n\n");                       // a thread in native code: no managed frame
            sb.Append("\"<unnamed thread>\"  at <unknown> <0xffffffff>\n  at Gameloft.Util.ThreadPool.Worker () [0x00016] in <73ed>:0\n\n");
            sb.Append("\"<unnamed thread>\"  at <unknown> <0xffffffff>\n\n");
            sb.Append("\"<threadpool thread>\"  at (wrapper managed-to-native) System.Threading.Monitor.Wait () <0x7>\n\n");
            for (int i = 0; i < 9; i++) sb.Append("\"worker-").Append(i).Append("\"  at X.Run () [0x0] in <1>:0\n\n");
            sb.Append("\"<unnamed thread>\"  at <unknown> <0xffffffff>\n  at (wrapper native-to-managed) Gameloft.Engine.World._OnAfter3DRender (intptr) <0x0004b>\n");
            var lines = new List<string>();
            int skipped = ThreadDump.EmitDump(sb.ToString(), Path, lines.Add, ThreadDump.EnteredFromNative);
            Assert.Equal(13, skipped);
            Assert.Equal(2, lines.Count);   // the render thread's block and the closing line
            Assert.Equal("[threaddump] 13 other thread blocks are only in " + Path + "; by name: '<unnamed thread>' 3 (2 with no managed frame), " +
                         "'<threadpool thread>' 1, 'worker-0' 1, 'worker-1' 1, 'worker-2' 1, 'worker-3' 1, 'worker-4' 1, 'worker-5' 1, 3 more names (3 blocks); " +
                         "the game thread's block was not recognised in this extract (no block under GameApplication._UpdateWorlds): probably it had no " +
                         "managed frame entered from native code then (inferred), or Mono's dump left it out or the game thread was under another native " +
                         "entry (its block would then be above) (Mono names threads only, not their ids; an unnamed one is among the '<unnamed thread>' " +
                         "blocks of the file)", lines.Last());
            Assert.Equal(8, ThreadDump.SkippedNamesShown);
            // Build 40 review: a dump that did not complete says the dump may not have reached the game thread.
            lines.Clear();
            ThreadDump.EmitDump(sb.ToString(), Path, lines.Add, ThreadDump.EnteredFromNative, false);
            Assert.Contains("(inferred), or Mono's dump did not reach it (the dump is NOT complete) (Mono names threads only", lines.Last());
        }

        /// <summary>
        /// Build 41 (the tester's build-40 report, 6.7: both extracted blocks were "&lt;unnamed thread&gt;" and nothing said which was the
        /// game thread's): the block under <c>GameApplication._UpdateWorlds</c> is marked, the closing line says it was recognised, and
        /// the dump's times carry it for the room line. Synthetic blocks.
        /// </summary>
        [Fact]
        public void TwoUnnamedBlocksTheGameThreadsIsMarkedAndRecognised()
        {
            var sb = new StringBuilder();
            sb.Append("\"<unnamed thread>\"  at <unknown> <0xffffffff>\n  at (wrapper managed-to-native) System.Threading.WaitHandle.Wait_internal (intptr*,int,bool,int) <0x00007>\n");
            sb.Append("  at (wrapper native-to-managed) Some.Native.Entry () <0x1>\n\n");
            sb.Append("\"<unnamed thread>\"  at Gameloft.Engine.Database/Table.GetRowByFieldValue<T_REF> (int,T_REF) [0x00014] in <a1>:0\n");
            sb.Append("  at Gameloft.Engine.GameApplication.UpdateWorlds (double,double) [0x000a5] in <a1>:0\n");
            sb.Append("  at (wrapper native-to-managed) Gameloft.Engine.GameApplication._UpdateWorlds (double,double) <0x00053>\n\n");
            sb.Append("\"mcvs-http-1\"  at X.Run () [0x0] in <1>:0\n");
            var lines = new List<string>();
            var times = new ThreadDump.ManagedDumpTimes();
            Assert.Equal(1, ThreadDump.EmitDump(sb.ToString(), Path, lines.Add, ThreadDump.EnteredFromNative, true, times));
            Assert.Equal(3, lines.Count);
            Assert.StartsWith("[threaddump] \"<unnamed thread>\"  at <unknown>", lines[0]);
            Assert.DoesNotContain("(the game thread)", lines[0]);
            Assert.StartsWith("[threaddump] \"<unnamed thread>\" (the game thread)  at Gameloft.Engine.Database/Table.GetRowByFieldValue", lines[1]);
            Assert.EndsWith("; the game thread's block was recognised: the one marked '(the game thread)' above (under GameApplication._UpdateWorlds)", lines[2]);
            Assert.True(times.GameThreadRecognised);

            // Without the game thread's block: not recognised, and the times say so.
            var missing = new ThreadDump.ManagedDumpTimes();
            lines.Clear();
            ThreadDump.EmitDump("\"<unnamed thread>\"  at <unknown> <0xffffffff>\n  at (wrapper native-to-managed) Some.Native.Entry () <0x1>\n", Path, lines.Add,
                                ThreadDump.EnteredFromNative, true, missing);
            Assert.False(missing.GameThreadRecognised);
            Assert.DoesNotContain(lines, l => l.Contains("(the game thread)"));
            Assert.Contains("the game thread's block was not recognised in this extract", lines.Last());
        }

        [Fact]
        public void WithoutAFilterEveryBlockIsEmittedAndNoClosingLine()
        {
            var lines = new List<string>();
            Assert.Equal(0, ThreadDump.EmitDump(Sample(3), Path, lines.Add, null));
            string all = string.Join("\n", lines);
            foreach (string name in new[] { "Init_private", "\"mcvs-status\"", "\"Thread-29\"", "\"<unnamed thread>\"", "\"RenderThread\"" })
                Assert.Contains(name, all);
            Assert.Equal(5, lines.Count);   // the stray text and four threads, one entry each
            Assert.DoesNotContain(lines, l => l.Contains("other thread blocks"));
            Assert.Equal(0, ThreadDump.EmitDump("", Path, lines.Add, ThreadDump.EnteredFromNative));
        }

        [Fact]
        public void EnteredFromNativeTakesOnlyBlocksWithANativeToManagedFrame()
        {
            Assert.True(ThreadDump.EnteredFromNative("\"Thread-29\"\n  at (wrapper native-to-managed) Gameloft.Engine.GameApplication._UpdateWorlds (double,double) <0x00053>"));
            Assert.False(ThreadDump.EnteredFromNative("\"mcvs-status\"\n  at (wrapper managed-to-native) System.Threading.Thread.SleepInternal (int) <0x00007>"));
            Assert.False(ThreadDump.EnteredFromNative(null));
        }

        private static int CountOf(string text, string part)
        {
            int n = 0;
            for (int i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + part.Length, StringComparison.Ordinal)) n++;
            return n;
        }
    }
}
