using System.Collections.Generic;
using System.Linq;
using McvsOffline.Server.Core;
using McvsOffline.Server.Services.Admin;
using Xunit;

namespace McvsOffline.Tests.Admin
{
    /// <summary>
    /// Build 38 (the build-37 device report, item 10): <c>POST page/report</c>, the page's session report, is one INFO line with
    /// the boot times, layout, look, the blur's @supports result, the errors and the frame summary; unknown words and numbers out
    /// of range are dropped; the usual session and X-MCVS rules hold; at most 50 lines per start; each logged report asks the host
    /// to copy the logs.
    /// </summary>
    public class PageReportApiTests
    {
        private static Dictionary<string, object> Report()
        {
            return new Dictionary<string, object>
            {
                ["why"] = "hidden", ["seq"] = 1L, ["statusMs"] = 290L, ["settingsMs"] = 812L, ["openMs"] = 23400L,
                ["layout"] = "phone portrait", ["width"] = 409L, ["height"] = 689L, ["look"] = "glass", ["motion"] = "auto",
                ["blur"] = true, ["errors"] = 0L, ["firstError"] = null,
                ["frames"] = 512L, ["frameMeanMs"] = 16.9, ["framesOver20"] = 16L, ["framesOver50"] = 2L, ["frameMaxMs"] = 120L,
            };
        }

        [Fact]
        public void TheReportIsOneInfoLine()
        {
            using var dir = new TempDir();
            var logs = new MemoryLogSink();
            using var server = AdminTestClient.CreateServer(dir.Combine("data"), logs);
            var host = new FakeAdminHost();
            server.Context.Features.Set<IAdminHost>(host);
            var client = new AdminTestClient(server);
            Assert.Equal(401, client.Post("page/report", Report()).StatusCode);   // a session is needed
            client.OpenSession();
            int alive = host.PageAliveCount;
            var response = client.Post("page/report", Report());
            Assert.Equal(200, response.StatusCode);
            // Build 38 review: the report is sent while the page hides (often after a save-now ended the lease), so it does not
            // renew the watchdog's page lease; an ordinary session request still does.
            Assert.Equal(alive, host.PageAliveCount);
            client.Get("ping");
            Assert.True(host.PageAliveCount > alive);
            Assert.Equal(true, AdminTestClient.At(response, "logged"));
            Assert.Equal(1, host.LogsChangedCount);
            Assert.True(server.Context.Logger.Flush(5000));
            string line = logs.Snapshot().Select(e => e.Message).Single(m => m.StartsWith("admin: page report ", System.StringComparison.Ordinal));
            Assert.Equal("admin: page report 1 of this start (the page hid; its report 1): boot 812 ms to the first settings render (status 290 ms; " +
                         "from the page script's start), open 23.4 s; layout phone portrait, viewport 409x689; look glass (blur @supports: yes), " +
                         "motion auto; page errors 0; frames: 512 gaps sampled (requestAnimationFrame, for a few seconds after the first render and " +
                         "each screen, tab or scroll), mean 16.9 ms, over 20 ms 3.1% (16), over 50 ms 0.4% (2), longest 120 ms", line);
            Assert.Equal(LogLevel.Info, logs.Snapshot().Single(e => e.Message == line).Level);
            // Build 39: the same line reaches the host's own log (bootstrap.log on the phone), which testers post.
            Assert.Equal(new[] { line }, host.HostLines.ToArray());
        }

        [Fact]
        public void UnknownWordsAndNumbersOutOfRangeAreDroppedAndTheErrorIsCut()
        {
            var body = Report();
            body["why"] = "<script>";
            body["layout"] = "tablet named Alice";
            body["look"] = 5L;
            body["blur"] = null;
            body["settingsMs"] = -1L;
            body["statusMs"] = "fast";
            body["width"] = 1e12;
            body["errors"] = 2L;
            body["firstError"] = "TypeError: x is undefined\n\tat line 4" + new string('z', 400);
            body["frames"] = 0L;
            string line = PageReportApi.Line(body, 7);
            Assert.StartsWith("admin: page report 7 of this start (sent for an unknown reason; its report 1): boot no settings render yet (status not read; ", line);
            Assert.Contains("; layout ?, viewport 0x689; look ? (blur @supports: not testable), motion auto; page errors 2 (the first: TypeError: x is undefined  at line 4zz", line);
            Assert.DoesNotContain("Alice", line);
            Assert.DoesNotContain("\n", line);
            Assert.EndsWith("); frames: none sampled", line);
            string first = PageReportApi.Text(body["firstError"] as string);
            Assert.Equal(PageReportApi.MaxErrorChars, first.Length);
            Assert.Null(PageReportApi.Text("\n\t "));
            // Build 38 review: line and paragraph separators and the bidi controls become spaces too.
            Assert.Equal("a b c d e f", PageReportApi.Text("a\u2028b\u2029c\u202Ed\u2066e\u200Ef"));
            Assert.Equal("caf\u00e9 \u00fc", PageReportApi.Text("caf\u00e9\u0085\u00fc"));
            // An empty body still gives a line (every part says it is not known).
            Assert.StartsWith("admin: page report 1 of this start (sent for an unknown reason; its report 0): boot no settings render yet",
                              PageReportApi.Line(new Dictionary<string, object>(), 1));
        }

        [Fact]
        public void TheWriteRulesHoldAndTheLinesAreBoundedPerStart()
        {
            using var dir = new TempDir();
            var logs = new MemoryLogSink();
            using var server = AdminTestClient.CreateServer(dir.Combine("data"), logs);
            var client = new AdminTestClient(server);
            client.OpenSession();
            // Without X-MCVS: refused (csrf), as every write.
            client.SendCsrfHeader = false;
            Assert.Equal(403, client.Post("page/report", Report()).StatusCode);
            client.SendCsrfHeader = true;
            Assert.Equal(413, client.Post("page/report", "{\"pad\":\"" + new string('x', PageReportApi.BodyLimit) + "\"}").StatusCode);
            for (int i = 0; i < PageReportApi.MaxLinesPerStart + 5; i++)
            {
                var r = client.Post("page/report", Report());
                Assert.Equal(200, r.StatusCode);   // 55 writes stay under the shared limit of 60 a minute
                Assert.Equal(i < PageReportApi.MaxLinesPerStart, AdminTestClient.At(r, "logged"));
            }
            Assert.True(server.Context.Logger.Flush(5000));
            var messages = logs.Snapshot().Select(e => e.Message).ToList();
            Assert.Equal(PageReportApi.MaxLinesPerStart, messages.Count(m => m.StartsWith("admin: page report ", System.StringComparison.Ordinal)));
            Assert.Single(messages, m => m == "admin: page reports: more than 50 this start: no more are logged");
        }
    }
}
