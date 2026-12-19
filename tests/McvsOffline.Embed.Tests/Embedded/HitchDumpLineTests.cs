using System;
using System.Diagnostics;
using McvsOffline.Embedded;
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

        [Fact]
        public void TheRoomLineSaysWhetherTheDumpCompletedInsideTheRoom()
        {
            Assert.Null(EmbeddedHost.HitchDumpRoomLine(false, 3, 4, 1, 2));
            Assert.Equal("the managed dump above began and completed inside a bot spawn room (its CloseRoom was still running): the game thread's block " +
                         "shows the room's code if it had managed frames then",
                         EmbeddedHost.HitchDumpRoomLine(true, 3, 3, 0, 0));
            long now = Stopwatch.GetTimestamp();
            long ended = now - Stopwatch.Frequency * 3 / 1000;   // 3 ms ago
            Assert.Equal("the managed dump above began inside a bot spawn room and completed 3.0 ms after that room ended (its 'bots: CloseRoom' line " +
                         "is above): the game thread may have left the room's code before Mono's dump reached it",
                         EmbeddedHost.HitchDumpRoomLine(true, 3, 4, ended, now));
            Assert.Contains(" ms after 2 rooms ended ", EmbeddedHost.HitchDumpRoomLine(true, 3, 5, ended, now));
        }
    }
}
