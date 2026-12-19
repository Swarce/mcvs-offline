// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace McvsOffline
{
    /// <summary>
    /// Build 38 (the build-37 device report, item 8: the bot hooks' cost counters gave each timer's max, 21-35 ms single calls, but
    /// not when they happened nor which call it was): every timed bot hook call of <see cref="ThresholdMs"/> or more is noted with its
    /// kind and its time in the match, and one <c>bots: slow hook calls match N</c> line at the match end lists the first
    /// <see cref="Kept"/>. The timers are the cost counters' own (persona tick, Sample, Apply, sites; emote pump, handlers; the
    /// operators hooks); the check is one comparison per timed call, and a slow call takes a short lock and writes into fixed arrays
    /// (the kinds are the hook files' constant strings: no allocation; each hook file reaches <see cref="Note"/> through its own
    /// <c>SlowCall</c> delegate, set by the host, since those files also compile alone in the tests). Nested timers are noted apart: a site's call holds its Apply, the tick holds
    /// Sample and the emote pump. Any thread.
    /// </summary>
    internal static class SlowHookCalls
    {
        /// <summary>A single call this long or longer is noted.</summary>
        public const double ThresholdMs = 8.0;

        /// <summary>The calls listed per match (the count and the longest cover the rest).</summary>
        public const int Kept = 8;

        /// <summary>At most this many lines per process (one per match).</summary>
        public const int LineLimit = 200;

        /// <summary><see cref="ThresholdMs"/> in Stopwatch ticks (declared before <see cref="ThresholdTicks"/>: static fields start in order).</summary>
        public static readonly long DefaultThresholdTicks = (long)(Stopwatch.Frequency * ThresholdMs / 1000.0);

        /// <summary>The threshold in Stopwatch ticks (a field: the hooks compare it once per timed call). Tests may lower it.</summary>
        public static long ThresholdTicks = DefaultThresholdTicks;

        private static readonly object gate = new object();
        private static readonly string[] kinds = new string[Kept];
        private static readonly long[] ats = new long[Kept];
        private static readonly long[] spents = new long[Kept];
        private static int count;
        private static string longestKind;
        private static long longestAt, longestSpent;
        private static volatile bool inMatch;
        private static long matchStart;
        private static int matchNumber;   // under gate: the match the notes belong to
        private static int lines;
        private static Action<string> info;

        /// <summary>The host's log ("[game]"); null: notes only (tests read <see cref="Line"/>).</summary>
        public static void Configure(Action<string> infoLine)
        {
            info = infoLine;
        }

        /// <summary>Calls noted in the current match (tests).</summary>
        internal static int Count
        {
            get { lock (gate) return count; }
        }

        /// <summary>
        /// A timed call ended: <paramref name="started"/> is its Stopwatch start, <paramref name="spent"/> its Stopwatch ticks. A call
        /// under <see cref="ThresholdTicks"/> or outside a match costs one comparison. Never throws.
        /// </summary>
        public static void Note(string kind, long started, long spent)
        {
            if (spent < ThresholdTicks || !inMatch) return;
            lock (gate)
            {
                if (!inMatch) return;
                if (count < Kept)
                {
                    kinds[count] = kind;
                    ats[count] = started;
                    spents[count] = spent;
                }
                count++;
                if (spent > longestSpent)
                {
                    longestSpent = spent;
                    longestKind = kind;
                    longestAt = started;
                }
            }
        }

        /// <summary>The host's match clock changed period: a match began (odd) starts the notes, a match ended (even) writes its line.</summary>
        public static void MatchPeriodChanged(int before, int now)
        {
            try
            {
                string line = null;
                lock (gate)
                {
                    if (now % 2 != 0)
                    {
                        // Build 38 review: a match closed by the next match's GS World (one match period straight to the next)
                        // still gets its line before the notes start again.
                        if (inMatch && matchNumber != (now + 1) / 2)
                        {
                            line = LineLocked(matchNumber);
                            if (++lines > LineLimit) line = null;
                        }
                        Reset();
                        inMatch = true;
                        matchNumber = (now + 1) / 2;
                        matchStart = Stopwatch.GetTimestamp();
                    }
                    else
                    {
                        if (!inMatch) return;
                        line = LineLocked(now / 2);
                        Reset();
                        inMatch = false;
                        if (++lines > LineLimit) line = null;
                    }
                }
                Action<string> log = info;
                if (line != null && log != null) log(line);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Tests: the line the current match would get now, as match <paramref name="match"/>.</summary>
        internal static string Line(int match)
        {
            lock (gate) return LineLocked(match);
        }

        private static string LineLocked(int match)
        {
            var sb = new StringBuilder("bots: slow hook calls match ");
            sb.Append(match.ToString(CultureInfo.InvariantCulture)).Append(": ");
            if (count == 0)
            {
                return sb.Append("no single timed bot hook call of ").Append(ThresholdMs.ToString("0", CultureInfo.InvariantCulture))
                         .Append(" ms or more (the persona tick, Sample, Apply and sites, the emote pump and handlers, the operators hooks)").ToString();
            }
            // Build 39 (the device report's 5.2 item 13: one moment read as "2 single calls"): the listed calls grouped into moments, a call
            // inside another (a site's call holds its Apply, the tick its Sample and the emote pump) listed under it.
            int listed = count < Kept ? count : Kept;
            var order = new int[listed];
            for (int i = 0; i < listed; i++) order[i] = i;
            // By start, the longer first at the same start (insertion sort: at most 8, no allocation of a comparer).
            for (int i = 1; i < listed; i++)
            {
                int x = order[i], j = i - 1;
                while (j >= 0 && (ats[order[j]] > ats[x] || (ats[order[j]] == ats[x] && spents[order[j]] < spents[x])))
                {
                    order[j + 1] = order[j];
                    j--;
                }
                order[j + 1] = x;
            }
            int moments = 0;
            long momentEnd = 0;   // Stopwatch times are positive (long.MinValue is not in the game's trimmed mscorlib)
            for (int i = 0; i < listed; i++)
            {
                long end = ats[order[i]] + spents[order[i]];
                if (ats[order[i]] >= momentEnd)
                {
                    moments++;
                    momentEnd = end;
                }
                else if (end > momentEnd)
                {
                    momentEnd = end;
                }
            }
            sb.Append(count > Kept ? "at least " : "").Append(moments.ToString(CultureInfo.InvariantCulture)).Append(moments == 1 ? " slow moment (" : " slow moments (")
              .Append(count.ToString(CultureInfo.InvariantCulture)).Append(count == 1 ? " timed call" : " timed calls").Append(" of ")
              .Append(ThresholdMs.ToString("0", CultureInfo.InvariantCulture)).Append(" ms or more; time from the creation of the match's GS World; a call inside another is listed under it with \"of which\")");
            momentEnd = 0;
            bool open = false;
            for (int i = 0; i < listed; i++)
            {
                int e = order[i];
                if (ats[e] >= momentEnd)
                {
                    if (open) sb.Append(')');
                    open = false;
                    sb.Append(i == 0 ? ": " : "; ").Append('+').Append(Seconds(ats[e])).Append(" s ").Append(kinds[e]).Append(' ')
                      .Append(Ms(spents[e], "0.0")).Append(" ms");
                    momentEnd = ats[e] + spents[e];
                }
                else
                {
                    sb.Append(open ? ", " : " (of which ").Append(kinds[e]).Append(' ').Append(Ms(spents[e], "0.0")).Append(" ms");
                    open = true;
                    long end = ats[e] + spents[e];
                    if (end > momentEnd) momentEnd = end;
                }
            }
            if (open) sb.Append(')');
            if (count > Kept)
            {
                sb.Append("; ").Append((count - Kept).ToString(CultureInfo.InvariantCulture)).Append(" more not listed; the longest: +")
                  .Append(Seconds(longestAt)).Append(" s ").Append(longestKind).Append(' ').Append(Ms(longestSpent, "0.0")).Append(" ms");
            }
            return sb.ToString();
        }

        private static string Seconds(long at)
        {
            double s = (at - matchStart) / (double)Stopwatch.Frequency;
            return (s < 0 ? 0 : s).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static string Ms(long ticks, string format)
        {
            return (ticks * 1000.0 / Stopwatch.Frequency).ToString(format, CultureInfo.InvariantCulture);
        }

        private static void Reset()
        {
            for (int i = 0; i < Kept; i++)
            {
                kinds[i] = null;
                ats[i] = 0;
                spents[i] = 0;
            }
            count = 0;
            longestKind = null;
            longestAt = 0;
            longestSpent = 0;
        }

        /// <summary>Tests: no match, no notes, no lines.</summary>
        internal static void ResetForTests()
        {
            lock (gate)
            {
                Reset();
                inMatch = false;
                matchStart = 0;
                matchNumber = 0;
                lines = 0;
                info = null;
                ThresholdTicks = DefaultThresholdTicks;
            }
        }

        /// <summary>Tests: a match is on from <paramref name="start"/> (a Stopwatch time).</summary>
        internal static void BeginForTests(long start)
        {
            lock (gate)
            {
                Reset();
                inMatch = true;
                matchStart = start;
            }
        }
    }
}
