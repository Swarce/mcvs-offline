using McvsOffline.Embedded;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>Build 40 (the tester's build-39 report, 6.4 and 6.10): counts in the right number, and the "not written" part.</summary>
    public class LogWordsTests
    {
        [Fact]
        public void CountsTakeTheRightNumber()
        {
            Assert.Equal("1 server World", LogWords.Count(1, "server World"));
            Assert.Equal("0 server Worlds", LogWords.Count(0, "server World"));
            Assert.Equal("2 server Worlds", LogWords.Count(2, "server World"));
            Assert.Equal("1 match", LogWords.Count(1, "match", "matches"));
            Assert.Equal("3 matches", LogWords.Count(3, "match", "matches"));
        }

        [Fact]
        public void NotWrittenIsEmptyUntilALimitDroppedLines()
        {
            Assert.Equal("", LogWords.NotWritten(0, "TS World", "at most 40 per start"));
            Assert.Equal("", LogWords.NotWritten(-3, "TS World", "at most 40 per start"));
            Assert.Equal("; 1 more TS World line not written (at most 40 per start)", LogWords.NotWritten(1, "TS World", "at most 40 per start"));
            Assert.Equal("; 5 more listener fault lines not written (at most 10 per start)", LogWords.NotWritten(5, "listener fault", "at most 10 per start"));
        }
    }
}
