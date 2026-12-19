using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using McvsOffline.Server.Core.Http;
using McvsOffline.Server.Core.Json;

namespace McvsOffline.Server.Services.Admin
{
    /// <summary>
    /// <c>POST page/report</c> (build 38, design §4.8): the settings page's session report, sent when the page hides, logged as one
    /// INFO line. The build-37 device report could not tell from any log how long the page took to its first settings render,
    /// which layout ran, whether the <c>@supports backdrop-filter</c> blur was on, whether the page had script errors, or how its
    /// frames went. The page sends numbers and a few known words only; anything else is dropped here. No personal data: no names,
    /// ids, setting values or typed text (the first error message is the script's own, cut to <see cref="MaxErrorChars"/>).
    /// At most <see cref="MaxLinesPerStart"/> lines per start, then one line that says so.
    /// </summary>
    internal sealed class PageReportApi
    {
        public const int MaxLinesPerStart = 50;
        public const int MaxErrorChars = 160;
        public const int BodyLimit = 4096;

        private static readonly string[] Whys = { "hidden", "restart" };
        private static readonly string[] Layouts = { "landscape", "phone portrait", "desktop" };
        private static readonly string[] Looks = { "glass", "frosted", "solid" };
        private static readonly string[] Motions = { "auto", "full", "reduced" };

        private readonly AdminApi api;
        private int lines;

        public PageReportApi(AdminApi api)
        {
            this.api = api;
        }

        public void Register()
        {
            // No lease renewal: the page sends this while it hides (build 38 review; see AdminApi.SessionMode.RequiredNoLease).
            api.Map("POST", "page/report", "admin.page.report", Report, BodyLimit, AdminApi.SessionMode.RequiredNoLease);
        }

        /// <summary>Lines logged so far (tests).</summary>
        internal int Lines { get { return Interlocked.CompareExchange(ref lines, 0, 0); } }

        private HttpResponse Report(AdminCall call)
        {
            int n = Interlocked.Increment(ref lines);
            bool logged = n <= MaxLinesPerStart;
            string text = logged ? Line(call.Body, n)
                : n == MaxLinesPerStart + 1 ? "admin: page reports: more than " + MaxLinesPerStart.ToString(CultureInfo.InvariantCulture) + " this start: no more are logged"
                : null;
            if (text != null)
            {
                api.Log.Info(text);
                // Build 39: the same line in the host's log (bootstrap.log on the phone), which testers post.
                var hostLog = api.Host as IAdminHostLog;
                if (hostLog != null) hostLog.HostLine(text);
            }
            if (logged)
            {
                // Build 38: the page hides when it closes, often right before a restart or the app's move to the background.
                var copy = api.Host as IAdminLogCopy;
                if (copy != null) copy.LogsChanged();
            }
            var body = new Dictionary<string, object>(StringComparer.Ordinal);
            body["ok"] = true;
            body["logged"] = logged;
            return AdminJson.Ok(body);
        }

        /// <summary>
        /// "admin: page report 1 of this start (the page hid; its report 1): boot 812 ms to the first settings render (status 290 ms),
        /// open 23.4 s; layout phone portrait, viewport 409x689; look glass (blur @supports: yes), motion auto; page errors 0;
        /// frames: 512 gaps sampled, mean 16.9 ms, over 20 ms 3.1% (16), over 50 ms 0.4% (2), longest 120 ms".
        /// </summary>
        internal static string Line(Dictionary<string, object> body, int number)
        {
            body = body ?? new Dictionary<string, object>(StringComparer.Ordinal);
            var sb = new StringBuilder("admin: page report ");
            sb.Append(number.ToString(CultureInfo.InvariantCulture)).Append(" of this start (");
            string why = Word(body, "why", Whys);
            sb.Append(why == "restart" ? "before a restart" : why == "hidden" ? "the page hid" : "sent for an unknown reason")
              .Append("; its report ").Append(Count(body, "seq", 99)).Append("): ");
            long settings = Number(body, "settingsMs", 600000), status = Number(body, "statusMs", 600000);
            sb.Append("boot ").Append(settings < 0 ? "no settings render yet" : settings.ToString(CultureInfo.InvariantCulture) + " ms to the first settings render")
              .Append(" (status ").Append(status < 0 ? "not read" : status.ToString(CultureInfo.InvariantCulture) + " ms")
              .Append("; from the page script's start), open ");
            long open = Number(body, "openMs", 86400000);
            sb.Append(open < 0 ? "?" : (open / 1000.0).ToString("0.0", CultureInfo.InvariantCulture)).Append(" s; layout ")
              .Append(Word(body, "layout", Layouts)).Append(", viewport ").Append(Count(body, "width", 100000)).Append('x').Append(Count(body, "height", 100000))
              .Append("; look ").Append(Word(body, "look", Looks)).Append(" (blur @supports: ");
            object blur = JsonValue.Get(body, "blur");
            sb.Append(blur is bool ? ((bool)blur ? "yes" : "no") : "not testable").Append("), motion ").Append(Word(body, "motion", Motions));
            long errors = Count(body, "errors", 1000000);
            sb.Append("; page errors ").Append(errors.ToString(CultureInfo.InvariantCulture));
            string first = Text(JsonValue.Get(body, "firstError") as string);
            if (errors > 0 && first != null) sb.Append(" (the first: ").Append(first).Append(')');
            long frames = Count(body, "frames", 1000000);
            if (frames <= 0)
            {
                sb.Append("; frames: none sampled");
            }
            else
            {
                long over20 = Math.Min(frames, Count(body, "framesOver20", 1000000)), over50 = Math.Min(frames, Count(body, "framesOver50", 1000000));
                sb.Append("; frames: ").Append(frames.ToString(CultureInfo.InvariantCulture))
                  .Append(" gaps sampled (requestAnimationFrame, for a few seconds after the first render and each screen, tab or scroll), mean ")
                  .Append(Decimal(body, "frameMeanMs", 100000)).Append(" ms, over 20 ms ").Append(Percent(over20, frames)).Append(" (")
                  .Append(over20.ToString(CultureInfo.InvariantCulture)).Append("), over 50 ms ").Append(Percent(over50, frames)).Append(" (")
                  .Append(over50.ToString(CultureInfo.InvariantCulture)).Append("), longest ").Append(Count(body, "frameMaxMs", 600000)).Append(" ms");
            }
            return sb.ToString();
        }

        private static string Word(Dictionary<string, object> body, string key, string[] known)
        {
            string value = JsonValue.Get(body, key) as string;
            foreach (string k in known)
            {
                if (string.Equals(k, value, StringComparison.Ordinal)) return k;
            }
            return "?";
        }

        /// <summary>A number in [0, max] (rounded), else -1.</summary>
        private static long Number(Dictionary<string, object> body, string key, long max)
        {
            object v = JsonValue.Get(body, key);
            double d;
            if (v is long) d = (long)v;
            else if (v is int) d = (int)v;
            else if (v is double) d = (double)v;
            else return -1;
            if (double.IsNaN(d) || d < 0 || d > max) return -1;
            return (long)Math.Round(d);
        }

        private static long Count(Dictionary<string, object> body, string key, long max)
        {
            long n = Number(body, key, max);
            return n < 0 ? 0 : n;
        }

        private static string Decimal(Dictionary<string, object> body, string key, double max)
        {
            object v = JsonValue.Get(body, key);
            double d = v is double ? (double)v : v is long ? (long)v : v is int ? (int)v : -1;
            if (double.IsNaN(d) || d < 0 || d > max) return "?";
            return d.ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static string Percent(long part, long whole)
        {
            return (whole <= 0 ? 0 : part * 100.0 / whole).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>
        /// Not a control character (Cc), a surrogate, a line or paragraph separator (U+2028, U+2029: some viewers break the log line
        /// there) or a format character (Cf: the bidi controls U+202A-202E and U+2066-2069 reorder what a viewer shows). Build 38 review.
        /// </summary>
        internal static bool Printable(char c)
        {
            switch (char.GetUnicodeCategory(c))
            {
                case UnicodeCategory.Control:
                case UnicodeCategory.Surrogate:
                case UnicodeCategory.LineSeparator:
                case UnicodeCategory.ParagraphSeparator:
                case UnicodeCategory.Format:
                case UnicodeCategory.PrivateUse:
                case UnicodeCategory.OtherNotAssigned:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>The first error message: printable characters only, at most <see cref="MaxErrorChars"/>, or null.</summary>
        internal static string Text(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            var sb = new StringBuilder();
            foreach (char c in value)
            {
                if (sb.Length >= MaxErrorChars) break;
                sb.Append(Printable(c) ? c : ' ');
            }
            string text = sb.ToString().Trim();
            return text.Length == 0 ? null : text;
        }
    }
}
