using System;
using System.IO;
using System.Text.RegularExpressions;
using McvsOffline.Patcher.Pc;
using McvsOffline.Server;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Http;
using McvsOffline.Tests.Content;
using Xunit;

namespace McvsOffline.Tests
{
    /// <summary>
    /// Build 37 (owner decision): the build number IS the version. People see "MCVS Encore build 37"; machine fields carry "37";
    /// nothing says "dev"; the assembly version stays 0.1.0.0 (the patched PC game DLLs reference the server by its version); old
    /// "0.1.0-dev" labels are still read.
    /// </summary>
    public class VersionTests
    {
        [Fact]
        public void TheBuildNumberIsTheVersion()
        {
            Assert.Matches("^[1-9][0-9]*$", McvsVersion.Build);
            Assert.Equal(McvsVersion.Build, McvsVersion.Current);
            Assert.Equal("MCVS Encore build " + McvsVersion.Build, McvsVersion.Display);
            Assert.DoesNotContain("dev", McvsVersion.Current);
            Assert.DoesNotContain("dev", McvsVersion.Display);
            Assert.Equal("McvsOffline/" + McvsVersion.Build, HttpResponseWriter.ServerHeader);
            Assert.Matches("^[!#$%&'*+.^_`|~0-9A-Za-z-]+/[!#$%&'*+.^_`|~0-9A-Za-z-]+$", HttpResponseWriter.ServerHeader);   // a product token
            Assert.Equal("0.1.0-dev", McvsVersion.LegacyVersion);
        }

        [Fact]
        public void VersionsReadAsPeopleReadThem()
        {
            Assert.Equal("build 37", McvsVersion.Describe("37"));
            Assert.Equal("0.1.0-dev", McvsVersion.Describe("0.1.0-dev"));
            Assert.Equal("0.26", McvsVersion.Describe("0.26"));
            Assert.Equal("?", McvsVersion.Describe(null));
            Assert.Equal("?", McvsVersion.Describe(""));
            Assert.Equal("build 37", PcReportText.VersionText("37"));
            Assert.Equal("0.1.0", PcReportText.VersionText("0.1.0"));
            Assert.Equal("?", PcReportText.VersionText(null));
        }

        /// <summary>The assembly version is unchanged; the tools' informational version is McvsBuild, the same number as McvsVersion.Build.</summary>
        [Fact]
        public void TheAssemblyVersionStaysAndTheToolsCarryTheBuild()
        {
            Assert.Equal(new Version(0, 1, 0, 0), typeof(McvsVersion).Assembly.GetName().Version);
            Assert.Equal(new Version(0, 1, 0, 0), typeof(PcInstaller).Assembly.GetName().Version);
            Assert.Equal(McvsVersion.Build, PcInstaller.ToolVersion());

            string props = File.ReadAllText(Path.Combine(ContentTestSupport.RepoRoot, "Directory.Build.props"));
            Assert.Contains("<Version>0.1.0</Version>", props);
            Assert.Equal(McvsVersion.Build, Regex.Match(props, "<McvsBuild>([^<]*)</McvsBuild>").Groups[1].Value);
            Assert.Contains("<InformationalVersion>$(McvsBuild)</InformationalVersion>", props);
        }

        [Fact]
        public void TheRootAndStatusRoutesCarryTheBuild()
        {
            using var dir = new TempDir();
            var options = new ServerOptions { DataDir = dir.Combine("data"), ConsoleLog = false, FileLog = false };
            using var server = McvsServer.Create(options);
            var root = server.Handle(HttpRequest.Create("GET", "/"));
            Assert.Contains("\"version\":\"mcvs-offline/" + McvsVersion.Build + "\"", root.BodyText);
        }
    }
}
