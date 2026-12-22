using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using McvsOffline.Patcher.Pc;
using McvsOffline.Server;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Http;
using McvsOffline.Tests.Content;
using Mono.Cecil;
using Xunit;

namespace McvsOffline.Tests
{
    /// <summary>
    /// Build 40 (owner decision, "Use 1.10.0"): Semantic Versioning 2.0.0 with build 29 as 1.0.0, so build 40 is 1.10.0. People
    /// see "MCVS Encore 1.10.0 (build 40)"; machine fields carry "1.10.0+40"; the build number stays. The assembly versions never
    /// change (the server DLLs 0.0.0.0, which the patched PC game DLLs reference; the tools 0.1.0.0). Old labels are still read:
    /// "0.1.0-dev" (up to build 36) and the bare build number (builds 37 to 39). docs/RELEASING.md.
    /// </summary>
    public class VersionTests
    {
        // SemVer 2.0.0's version core: MAJOR.MINOR.PATCH, no leading zeros.
        private const string SemVerCore = @"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$";

        // A pre-release (SemVer 2.0.0 §9): dot-separated identifiers, numeric ones without leading zeros.
        private const string SemVerPrerelease = @"^(0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)(\.(0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*$";

        [Fact]
        public void TheVersionIsASemanticVersionWithTheBuildAsMetadata()
        {
            Assert.Matches(SemVerCore, McvsVersion.Core);
            if (McvsVersion.Prerelease == "") Assert.Equal(McvsVersion.Core, McvsVersion.Semantic);
            else
            {
                Assert.Matches(SemVerPrerelease, McvsVersion.Prerelease);
                Assert.Equal(McvsVersion.Core + "-" + McvsVersion.Prerelease, McvsVersion.Semantic);
            }
            Assert.Matches("^[1-9][0-9]*$", McvsVersion.Build);
            Assert.Equal(McvsVersion.Semantic + "+" + McvsVersion.Build, McvsVersion.Current);
            Assert.Equal("MCVS Encore " + McvsVersion.Semantic + " (build " + McvsVersion.Build + ")", McvsVersion.Display);
            Assert.True(McvsVersion.IsSemantic(McvsVersion.Semantic));
            Assert.DoesNotContain("dev", McvsVersion.Current);
            Assert.DoesNotContain("dev", McvsVersion.Display);
            // The Server header: "+" and "." are tchars (RFC 9110 §5.6.2), so "McvsOffline/1.10.0+40" is one product token.
            Assert.Equal("McvsOffline/" + McvsVersion.Current, HttpResponseWriter.ServerHeader);
            Assert.Matches("^[!#$%&'*+.^_`|~0-9A-Za-z-]+/[!#$%&'*+.^_`|~0-9A-Za-z-]+$", HttpResponseWriter.ServerHeader);
            Assert.Equal("0.1.0-dev", McvsVersion.LegacyVersion);
        }

        [Fact]
        public void VersionsReadAsPeopleReadThem()
        {
            Assert.Equal("1.10.0 (build 40)", McvsVersion.Describe("1.10.0+40"));
            Assert.Equal("1.11.0-rc.1 (build 41)", McvsVersion.Describe("1.11.0-rc.1+41"));
            Assert.Equal(McvsVersion.Semantic + " (build " + McvsVersion.Build + ")", McvsVersion.Describe(McvsVersion.Current));
            // Builds 37 to 39 wrote the bare number; an old build reads with its version (CHANGELOG.md), a later one as "build N".
            Assert.Equal("1.7.0 (build 37)", McvsVersion.Describe("37"));
            Assert.Equal("1.9.0 (build 39)", McvsVersion.Describe("39"));
            Assert.Equal("1.0.0 (build 29)", McvsVersion.DescribeBuild("29"));
            Assert.Equal("0.1.0 (build 1)", McvsVersion.DescribeBuild("1"));
            Assert.Equal("build 41", McvsVersion.Describe("41"));
            // Build 41: build 40 is in the table too (its version is known from the build number alone where only that is stored).
            Assert.Equal("1.10.0 (build 40)", McvsVersion.Describe("40"));
            Assert.Equal("1.10.1-rc.1 (build 41)", McvsVersion.Describe("1.10.1-rc.1+41"));
            Assert.Equal("build 0", McvsVersion.Describe("0"));
            Assert.Equal("build 037", McvsVersion.Describe("037"));
            Assert.Equal("0.1.0-dev", McvsVersion.Describe("0.1.0-dev"));
            Assert.Equal("mcvs-offline/0.1.0-dev", McvsVersion.Describe("mcvs-offline/0.1.0-dev"));
            Assert.Equal("1.10.0", McvsVersion.Describe("1.10.0"));
            Assert.Equal("0.26", McvsVersion.Describe("0.26"));
            Assert.Equal("1.10.0+x", McvsVersion.Describe("1.10.0+x"));
            Assert.Equal("?", McvsVersion.Describe(null));
            Assert.Equal("?", McvsVersion.Describe(""));

            Assert.Equal("1.10.0 (build 40)", PcReportText.VersionText("1.10.0+40"));
            Assert.Equal("1.7.0 (build 37)", PcReportText.VersionText("37"));
            Assert.Equal("0.1.0", PcReportText.VersionText("0.1.0"));
            Assert.Equal("01.10.0+40", PcReportText.VersionText("01.10.0+40"));
            Assert.Equal("?", PcReportText.VersionText(null));
            // The patcher's copy of the rule, also on hand-edited install.json values: a trailing line break, a leading zero in a
            // numeric pre-release identifier, the old label with build metadata, every build number around the table.
            var inputs = new[] { McvsVersion.Current, "37", "0.1.0", "0.1.0-dev", "1.11.0-rc.1+41", "1.10.0", "1.10.0+x", "", null,
                                 "37\n", "1.10.0+40\n", "1.10.0-rc.01+40", "1.10.0-rc.1x+40", "1.10.0-01a+40", "1.10.0--+40", "1.10.0-+40",
                                 "0.1.0-dev+5", "01.10.0+40", "1.10.0+040", "0", "01", "100", "1.10.0+40+1" }
                .Concat(Enumerable.Range(0, 46).Select(n => n.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            foreach (string v in inputs)
                Assert.Equal(McvsVersion.Describe(v), PcReportText.VersionText(v));
            Assert.Equal("37\n", McvsVersion.Describe("37\n"));
            Assert.Equal("1.10.0+40\n", McvsVersion.Describe("1.10.0+40\n"));
            Assert.Equal("1.10.0-rc.01+40", McvsVersion.Describe("1.10.0-rc.01+40"));

            Assert.Equal("1.10.0+40", PcReportText.WithoutSourceRevision("1.10.0+40"));
            Assert.Equal("1.10.0+40", PcReportText.WithoutSourceRevision("1.10.0+40.cec9f7a6d952c154e7defeed88854bcdc208f926"));
            Assert.Equal("40", PcReportText.WithoutSourceRevision("40+cec9f7a6d952c154e7defeed88854bcdc208f926"));
            Assert.Equal("0.1.0", PcReportText.WithoutSourceRevision("0.1.0"));
            Assert.Equal("0.1.0", PcReportText.WithoutSourceRevision("0.1.0+cec9f7a6d952c154e7defeed88854bcdc208f926"));
            Assert.Equal("1.11.0-rc.1+41", PcReportText.WithoutSourceRevision("1.11.0-rc.1+41.cec9f7a6d952c154e7defeed88854bcdc208f926"));
        }

        /// <summary>
        /// The versions of builds 1 to 39 (they carried none) and of build 40 (listed for the places that store only a build number)
        /// are CHANGELOG.md's: every "## [version] - build N" heading up to build 40 gives McvsVersion.OfBuild and the patcher's copy
        /// the same version; later builds carry their own.
        /// </summary>
        [Fact]
        public void OldBuildsReadWithTheirChangelogVersion()
        {
            string changelog = File.ReadAllText(Path.Combine(ContentTestSupport.RepoRoot, "CHANGELOG.md"));
            var headings = Regex.Matches(changelog, @"^## \[([^\]]+)\] - build ([0-9]+)\b", RegexOptions.Multiline)
                .Cast<Match>().ToDictionary(m => int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), m => m.Groups[1].Value);
            for (int n = 1; n <= 40; n++)
            {
                string build = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(headings.ContainsKey(n), "CHANGELOG.md has no heading for build " + build);
                Assert.Equal(headings[n], McvsVersion.OfBuild(build));
                Assert.Equal(headings[n] + " (build " + build + ")", McvsVersion.DescribeBuild(build));
                Assert.Equal(McvsVersion.DescribeBuild(build), PcReportText.BuildText(build));
            }
            Assert.Equal(McvsVersion.Semantic, headings[int.Parse(McvsVersion.Build, System.Globalization.CultureInfo.InvariantCulture)]);
            foreach (string other in new[] { "0", "41", "100", "037", "", null, "x" })
            {
                Assert.Null(McvsVersion.OfBuild(other));
            }
            Assert.Equal("1.10.0 (build 40)", PcReportText.BuildText("40"));
            Assert.Equal("build 41", PcReportText.BuildText("41"));
        }

        [Theory]
        [InlineData("1.10.0+40", true, "1.10.0", "40")]
        [InlineData("1.10.0", true, "1.10.0", null)]
        [InlineData("1.11.0-rc.1+41", true, "1.11.0-rc.1", "41")]
        [InlineData("0.24.0+28", true, "0.24.0", "28")]
        [InlineData("0.1.0-dev", false, null, null)]   // builds 1 to 36: not a version of this scheme
        [InlineData("37", false, null, null)]          // builds 37 to 39
        [InlineData("mcvs-offline/1.10.0+40", false, null, null)]
        [InlineData("1.10+40", false, null, null)]
        [InlineData("01.10.0+40", false, null, null)]
        [InlineData("1.10.0+", false, null, null)]
        [InlineData("1.10.0+4a", false, null, null)]
        [InlineData("1.10.0-+40", false, null, null)]
        [InlineData("1.10.0-rc.01+40", false, null, null)]
        [InlineData(null, false, null, null)]
        public void TryParseSplitsTheVersionAndTheBuild(string version, bool ok, string semantic, string build)
        {
            string s, b;
            Assert.Equal(ok, McvsVersion.TryParse(version, out s, out b));
            Assert.Equal((semantic, build), (s, b));
        }

        /// <summary>
        /// One source: Directory.Build.props' McvsVersion, McvsPrerelease and McvsBuild equal McvsVersion.Core, .Prerelease and .Build; the tools carry
        /// "1.10.0+40" (no git commit after it) and file version 1.10.0.40; the assembly version is pinned and unchanged.
        /// </summary>
        [Fact]
        public void ThePropsAreTheOneSourceAndTheAssemblyVersionStays()
        {
            string props = File.ReadAllText(Path.Combine(ContentTestSupport.RepoRoot, "Directory.Build.props"));
            Assert.Equal(McvsVersion.Core, Regex.Match(props, "<McvsVersion>([^<]*)</McvsVersion>").Groups[1].Value);
            Assert.Equal(McvsVersion.Prerelease, Regex.Match(props, "<McvsPrerelease>([^<]*)</McvsPrerelease>").Groups[1].Value);
            Assert.Equal(McvsVersion.Build, Regex.Match(props, "<McvsBuild>([^<]*)</McvsBuild>").Groups[1].Value);
            Assert.Contains("<InformationalVersion>$(McvsSemantic)+$(McvsBuild)</InformationalVersion>", props);
            // A Windows file version is four numbers: never the pre-release (CS7035 and a wrong Win32 version otherwise).
            Assert.Contains("<FileVersion>$(McvsVersion).$(McvsBuild)</FileVersion>", props);
            Assert.Contains("<IncludeSourceRevisionInInformationalVersion>false</IncludeSourceRevisionInInformationalVersion>", props);
            Assert.Contains("<Version>0.1.0</Version>", props);
            Assert.Contains("<AssemblyVersion>0.1.0.0</AssemblyVersion>", props);

            foreach (Assembly tool in new[] { typeof(McvsVersion).Assembly, typeof(PcInstaller).Assembly })
            {
                Assert.Equal(new Version(0, 1, 0, 0), tool.GetName().Version);
                Assert.Equal(McvsVersion.Current, tool.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion);
                Assert.Equal(McvsVersion.Core + "." + McvsVersion.Build, tool.GetCustomAttribute<AssemblyFileVersionAttribute>().Version);
            }
            Assert.Equal(McvsVersion.Current, PcInstaller.ToolVersion());
        }

        /// <summary>
        /// The two server DLLs that ship (the PC one and Android's embedded one) keep assembly version 0.0.0.0, which the patched
        /// game DLLs and the PC exe.config's codeBase entries name, and carry this McvsVersion as constants (the PC installer
        /// reads them with Cecil for install.json).
        /// </summary>
        [Fact]
        public void TheShippedServerDllsKeepVersionZeroAndCarryTheVersion()
        {
            string pc = PcEmbeddedAssemblyTests.PcServerDll;
            Assert.True(File.Exists(pc), pc + " not built");
            CheckServerDll(pc);
            string embedded = EmbeddedAssemblyTests.FindEmbeddedDll();
            if (embedded == null)
            {
                Assert.True(Environment.GetEnvironmentVariable("MCVS_REQUIRE_EMBEDDED") != "1", "embedded DLL not found; build server/McvsOffline.Server.Embedded.csproj first");
                return;
            }
            CheckServerDll(embedded);
        }

        private static void CheckServerDll(string path)
        {
            using (ModuleDefinition module = ModuleDefinition.ReadModule(path))
            {
                Assert.Equal(new Version(0, 0, 0, 0), module.Assembly.Name.Version);
                Assert.DoesNotContain(module.Assembly.CustomAttributes, a => a.AttributeType.Name.StartsWith("AssemblyInformationalVersion", StringComparison.Ordinal));
                TypeDefinition type = module.GetType("McvsOffline.Server.Core.McvsVersion");
                Assert.Equal(McvsVersion.Current, type.Fields.Single(f => f.Name == "Current").Constant);
                Assert.Equal(McvsVersion.Build, type.Fields.Single(f => f.Name == "Build").Constant);
                Assert.Equal(McvsVersion.Semantic, type.Fields.Single(f => f.Name == "Semantic").Constant);
            }
        }

        /// <summary>CHANGELOG.md's first release is this version and names this build; the README's badge names both.</summary>
        [Fact]
        public void TheChangelogAndTheReadmeNameThisVersion()
        {
            string changelog = File.ReadAllText(Path.Combine(ContentTestSupport.RepoRoot, "CHANGELOG.md"));
            Match first = Regex.Match(changelog, @"^## \[([^\]]+)\](.*)$", RegexOptions.Multiline);
            Assert.True(first.Success, "CHANGELOG.md has no release heading");
            Assert.Equal(McvsVersion.Semantic, first.Groups[1].Value);
            Assert.Contains("build " + McvsVersion.Build, first.Groups[2].Value);
            Assert.Contains("## [1.0.0] - build 29", changelog);

            string readme = File.ReadAllText(Path.Combine(ContentTestSupport.RepoRoot, "README.md"));
            // shields.io splits the badge at "-", so a release candidate's "-rc.1" is written "--rc.1".
            Assert.Contains("badge/release-" + McvsVersion.Semantic.Replace("-", "--") + "%20(build%20" + McvsVersion.Build + ")", readme);
        }

        [Fact]
        public void TheRootAndStatusRoutesCarryTheVersion()
        {
            using var dir = new TempDir();
            var options = new ServerOptions { DataDir = dir.Combine("data"), ConsoleLog = false, FileLog = false };
            using var server = McvsServer.Create(options);
            var root = server.Handle(HttpRequest.Create("GET", "/"));
            Assert.Contains("\"version\":\"mcvs-offline/" + McvsVersion.Current + "\"", root.BodyText);
            Assert.Equal(HttpResponseWriter.ServerHeader, "McvsOffline/" + McvsVersion.Semantic + "+" + McvsVersion.Build);
        }
    }
}
