using System;
using System.Diagnostics;
using McvsOffline.Embedded;
using McvsOffline.Embedded.Diagnostics;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 40 (the tester's build-39 report): the hitch dump's room line (6.3: the dump completed 3 ms after its room's line and
    /// nothing said so) and the thread-dump files' names in UTC (6.7: local time told the phone's UTC offset).
    /// </summary>
    public class HitchDumpLineTests
    {
        [Fact]
        public void TheDumpFileStampIsUtc()
        {
            var utc = new DateTime(2026, 12, 19, 13, 6, 22, DateTimeKind.Utc);
            Assert.Equal("20261219-130622Z", EmbeddedHost.DumpFileStamp(utc));
            // A local time is turned into UTC first: the name never carries the phone's offset.
            Assert.Equal("20261219-130622Z", EmbeddedHost.DumpFileStamp(utc.ToLocalTime()));
        }

        private static long Ms(double ms)
        {
            return (long)(ms * Stopwatch.Frequency / 1000.0);
        }

        /// <summary>
        /// Build 40 review: the line is measured against Mono's dump's own window (its request to the poll that saw it complete),
        /// not from before the native view to after the extract was written, and it is written only when Mono's dump ran.
        /// </summary>
        [Fact]
        public void TheRoomLineSaysWhereTheRoomEndedAgainstMonosDump()
        {
            long t0 = Stopwatch.GetTimestamp();
            var times = new ThreadDump.ManagedDumpTimes { Ran = true, Finished = true, Started = t0, Ended = t0 + Ms(60) };
            // Began outside a room, or Mono's dump never ran: no line.
            Assert.Null(EmbeddedHost.HitchDumpRoomLine(false, 3, 4, t0, times));
            Assert.Null(EmbeddedHost.HitchDumpRoomLine(true, 3, 4, t0, new ThreadDump.ManagedDumpTimes()));
            Assert.Null(EmbeddedHost.HitchDumpRoomLine(true, 3, 4, t0, null));
            // The room still running.
            Assert.Equal("the managed dump above ran inside a bot spawn room: its CloseRoom was still running when Mono's dump completed; the game " +
                         "thread's block shows the room's code if it had managed frames then",
                         EmbeddedHost.HitchDumpRoomLine(true, 3, 3, 0, times));
            // The room ended during the native view, before Mono's dump began.
            Assert.Equal("the managed dump above began in a bot spawn room, but the room ended 20.0 ms before Mono's dump began (during the native " +
                         "view; its 'bots: CloseRoom' line is above): the game thread's block shows it after the room",
                         EmbeddedHost.HitchDumpRoomLine(true, 3, 4, t0 - Ms(20), times));
            // The room ended while Mono's dump ran.
            Assert.Equal("the managed dump above began in a bot spawn room, and the room ended 3.0 ms after Mono's dump began and 57.0 ms before " +
                         "its poll saw it complete (its 'bots: CloseRoom' line is above): the game thread may have left the room's code before " +
                         "Mono's dump reached it",
                         EmbeddedHost.HitchDumpRoomLine(true, 3, 4, t0 + Ms(3), times));
            // The room ended after Mono's dump completed, while the extract was written: the dump ran inside the room.
            Assert.Equal("the managed dump above ran inside a bot spawn room: the room ended 5.0 ms after Mono's dump's poll saw it complete (while " +
                         "the extract was written); the game thread's block shows the room's code if it had managed frames then",
                         EmbeddedHost.HitchDumpRoomLine(true, 3, 4, t0 + Ms(65), times));
            // Two rooms ended.
            Assert.Contains(", and 2 rooms ended before its poll saw it complete (the last 3.0 ms after Mono's dump began)",
                            EmbeddedHost.HitchDumpRoomLine(true, 3, 5, t0 + Ms(3), times));
            // Build 41 (the tester's build-40 report, 6.7): the line says whether the extract recognised the game thread's block.
            times.GameThreadRecognised = true;
            Assert.Equal("the managed dump above ran inside a bot spawn room: its CloseRoom was still running when Mono's dump completed; the game " +
                         "thread's block (marked '(the game thread)' above) shows the room's code if it had managed frames then",
                         EmbeddedHost.HitchDumpRoomLine(true, 3, 3, 0, times));
            Assert.EndsWith("the game thread's block (marked '(the game thread)' above) shows it after the room", EmbeddedHost.HitchDumpRoomLine(true, 3, 4, t0 - Ms(20), times));
            times.GameThreadRecognised = false;
            Assert.EndsWith("; the game thread's block was not recognised in the extract (see the line above), so it cannot show the room's code",
                            EmbeddedHost.HitchDumpRoomLine(true, 3, 3, 0, times));
            times.GameThreadRecognised = null;
            // A dump that did not complete says so.
            times.Finished = false;
            Assert.Contains("when Mono's dump was given up (NOT complete)", EmbeddedHost.HitchDumpRoomLine(true, 3, 3, 0, times));
            Assert.Contains("57.0 ms before its poll gave up", EmbeddedHost.HitchDumpRoomLine(true, 3, 4, t0 + Ms(3), times));
        }
    }
}
