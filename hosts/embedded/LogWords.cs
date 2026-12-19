// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLLs and into the net8 tests.
using System.Globalization;

namespace McvsOffline.Embedded
{
    /// <summary>
    /// Build 40 (the tester's build-39 report, 6.10: "1 server Worlds", "1 matches ended"): a count with its noun in the right number,
    /// for the log lines.
    /// </summary>
    internal static class LogWords
    {
        /// <summary>"1 table", "0 tables", "2 tables" (the plural is the noun + "s").</summary>
        public static string Count(long n, string one)
        {
            return Count(n, one, one + "s");
        }

        /// <summary>"1 match", "3 matches".</summary>
        public static string Count(long n, string one, string many)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n == 1 ? one : many);
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.4): "; 12 more lines not written (at most 20 per start)" when a line limit dropped
        /// lines, else "".
        /// </summary>
        public static string NotWritten(long dropped, string what, string limit)
        {
            if (dropped <= 0) return "";
            return "; " + Count(dropped, "more " + what + " line", "more " + what + " lines") + " not written (" + limit + ")";
        }
    }
}
