using System;
using System.Collections.ObjectModel;
using McvsOffline.Server.Core.Http;

namespace McvsOffline.Server.Core
{
    /// <summary>
    /// The version of MCVS Encore (docs/RELEASING.md). Since build 40 it follows Semantic Versioning 2.0.0: <see cref="Semantic"/>
    /// ("1.10.1-rc.1" now, build 40 was "1.10.0"; build 29 was 1.0.0, the owner's "Use 1.10.0"). The build number (<see cref="Build"/>)
    /// stays: one per build handed to a device test, shown next to the version. People see <see cref="Display"/> ("MCVS Encore
    /// 1.10.1-rc.1 (build 41)"); machine fields carry <see cref="Current"/> ("1.10.1-rc.1+41", the build as SemVer build metadata). Older builds wrote other labels:
    /// "0.1.0-dev" up to build 36, the bare build number ("37") in builds 37 to 39. Saves, install manifests and logs written then
    /// still carry them, and every reader accepts all three (<see cref="Describe"/>, <see cref="TryParse"/>); a known old build is
    /// shown with its version (<see cref="OfBuild"/>: "37" reads "1.7.0 (build 37)"). The assembly version is not this: it never
    /// changes (the server DLLs are 0.0.0.0, which the patched game DLLs reference; the tools 0.1.0.0).
    /// </summary>
    public static class McvsVersion
    {
        /// <summary>MAJOR.MINOR.PATCH, Directory.Build.props' McvsVersion (a test checks both).</summary>
        public const string Core = "1.10.1";

        /// <summary>
        /// The pre-release of a release candidate ("rc.1", which makes the version "1.10.1-rc.1"), Directory.Build.props'
        /// McvsPrerelease; empty for a release. 1.10.0 (build 40) had none: the owner's "Use 1.10.0". Build 41 is a fix build handed
        /// out before its branch is merged: 1.10.1-rc.1 (docs/RELEASING.md).
        /// </summary>
        public const string Prerelease = "rc.1";

        /// <summary>The Semantic Version: <see cref="Core"/>, and "-" and <see cref="Prerelease"/> for a release candidate.</summary>
        public const string Semantic = Prerelease == "" ? Core : Core + "-" + Prerelease;

        /// <summary>
        /// The build number (docs/STATUS.md "Build N"), bumped for every build handed to a device test, Directory.Build.props'
        /// McvsBuild (a test checks both).
        /// </summary>
        public const string Build = "41";

        /// <summary>
        /// The machine version, "1.10.1-rc.1+41" (build 40: "1.10.0+40") (GET /, the Server header, the status API's <c>version</c>, save bundles'
        /// <c>server.version</c>, the PC install manifest). The embedded build cannot carry AssemblyVersion attributes (trimmed
        /// mscorlib), so it lives here; the PC installer reads it from the server DLL with Cecil, so it stays a constant.
        /// </summary>
        public const string Current = Semantic + "+" + Build;

        /// <summary>The name people see: "MCVS Encore 1.10.1-rc.1 (build 41)" (page header, About, the log's start lines, the PC kit).</summary>
        public const string Display = "MCVS Encore " + Semantic + " (build " + Build + ")";

        /// <summary>The version label of old builds (0.1 up to build 36), as old saves, manifests and logs carry it.</summary>
        public const string LegacyVersion = "0.1.0-dev";

        // The version of builds 1 to 39, which carried no Semantic Version, and of build 40, whose version is known from its build
        // number alone where only that is stored (CHANGELOG.md, docs/RELEASING.md; a test checks both).
        private static readonly string[] OldBuilds =
        {
            null, "0.1.0", "0.2.0", "0.3.0", "0.4.0", "0.5.0", "0.6.0", "0.6.1", "0.7.0", "0.8.0",
            "0.9.0", "0.10.0", "0.11.0", "0.12.0", "0.13.0", "0.14.0", "0.15.0", "0.16.0", "0.16.1", "0.17.0",
            "0.17.1", "0.18.0", "0.19.0", "0.20.0", "0.20.1", "0.21.0", "0.22.0", "0.23.0", "0.24.0", "1.0.0",
            "1.1.0", "1.1.1", "1.2.0", "1.3.0", "1.4.0", "1.5.0", "1.6.0", "1.7.0", "1.8.0", "1.9.0",
            "1.10.0",
        };

        /// <summary>
        /// The version of an old build (1 to 40): "37" gives "1.7.0", "29" gives "1.0.0", "40" gives "1.10.0"; null for anything else
        /// (a later or unknown build, not a number). Builds 40 and later carry their version themselves; build 40 is listed for the
        /// places that store only a build number.
        /// </summary>
        public static string OfBuild(string build)
        {
            if (!IsNumber(build) || build.Length > 2 || build[0] == '0') return null;
            int n = build.Length == 1 ? build[0] - '0' : (build[0] - '0') * 10 + (build[1] - '0');
            return n < OldBuilds.Length ? OldBuilds[n] : null;
        }

        /// <summary>
        /// A build number as people read it: an old build with its version ("37" gives "1.7.0 (build 37)", "40" gives "1.10.0 (build
        /// 40)"), any other number as "build 42".
        /// </summary>
        public static string DescribeBuild(string build)
        {
            string version = OfBuild(build);
            return version == null ? "build " + build : version + " (build " + build + ")";
        }

        /// <summary>
        /// A version as people read it: "1.10.0+40" gives "1.10.0 (build 40)"; a bare build number ("37", builds 37 to 39) gives
        /// "1.7.0 (build 37)" (<see cref="DescribeBuild"/>); anything else (an old "0.1.0-dev", "mcvs-offline/0.1.0-dev") is returned
        /// as it is; null or empty gives "?".
        /// </summary>
        public static string Describe(string version)
        {
            if (string.IsNullOrEmpty(version)) return "?";
            if (IsNumber(version)) return DescribeBuild(version);
            string semantic, build;
            if (TryParse(version, out semantic, out build) && build != null) return semantic + " (build " + build + ")";
            return version;
        }

        /// <summary>
        /// Splits a version of build 40 or later, "1.10.0+40" (or "1.11.0-rc.1+41"), into its Semantic Version ("1.10.0") and build
        /// number ("40"); a version without build metadata ("1.10.0") gives a null build. False for anything else: an old
        /// "0.1.0-dev", a bare build number of builds 37 to 39, a prefix such as "mcvs-offline/", null.
        /// </summary>
        public static bool TryParse(string version, out string semantic, out string build)
        {
            semantic = null;
            build = null;
            if (string.IsNullOrEmpty(version)) return false;
            int plus = version.IndexOf('+');
            string core = plus < 0 ? version : version.Substring(0, plus);
            string meta = plus < 0 ? null : version.Substring(plus + 1);
            if (meta != null && !IsNumber(meta)) return false;
            if (!IsSemantic(core)) return false;
            if (core == LegacyVersion) return false;
            semantic = core;
            build = meta;
            return true;
        }

        /// <summary>
        /// True for a SemVer 2.0.0 version without build metadata: MAJOR.MINOR.PATCH, numbers without leading zeros, and an optional
        /// pre-release of dot-separated identifiers ("1.11.0-rc.1").
        /// </summary>
        public static bool IsSemantic(string version)
        {
            if (string.IsNullOrEmpty(version)) return false;
            int dash = version.IndexOf('-');
            string core = dash < 0 ? version : version.Substring(0, dash);
            string[] parts = core.Split('.');
            if (parts.Length != 3) return false;
            foreach (string part in parts)
            {
                if (!IsNumber(part) || (part.Length > 1 && part[0] == '0')) return false;
            }
            if (dash < 0) return true;
            foreach (string id in version.Substring(dash + 1).Split('.'))
            {
                if (id.Length == 0) return false;
                foreach (char c in id)
                {
                    if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && c != '-') return false;
                }
                if (IsNumber(id) && id.Length > 1 && id[0] == '0') return false;
            }
            return true;
        }

        private static bool IsNumber(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text)
            {
                if (c < '0' || c > '9') return false;
            }
            return true;
        }
    }

    /// <summary>Fixed facts about the game build we serve (APK 1.17.32). Configurable values live in Settings.</summary>
    public static class McvsConstants
    {
        /// <summary>Federation client id of the Google Play build (report 02 §0.6). The default wherever no caller id is known.</summary>
        public const string ClientId = "2620:66102:1.17.32:android:googleplay";

        /// <summary>Federation client id of the Steam (PC) build 6372049, game 1.17.30 (docs/design/pc-port.md §4.4).</summary>
        public const string ClientIdSteam = "2620:70425:1.17.30:steam:steam";

        /// <summary>The platforms (fourth client-id segment) of the game builds we serve.</summary>
        public static readonly ReadOnlyCollection<string> KnownPlatforms = new ReadOnlyCollection<string>(new[] { "android", "steam" });

        /// <summary>
        /// True when <paramref name="clientId"/> has the game's form (<see cref="GameRequest.IsClientId"/>) and names one of
        /// the <see cref="KnownPlatforms"/>: the Android or the Steam build, any version.
        /// </summary>
        public static bool IsGameClientId(string clientId)
        {
            if (!GameRequest.IsClientId(clientId)) return false;
            string platform = clientId.Split(':')[3];
            foreach (string known in KnownPlatforms)
                if (string.Equals(platform, known, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Default Federation port: any non-80/443 port, so FormatUri never rewrites our URLs (ARCHITECTURE §2.2).</summary>
        public const int DefaultPort = 51780;

        /// <summary>LocalAnubis Finder port used by the game itself (Embedded mode); never bind it.</summary>
        public const int LocalAnubisFinderPort = 51750;

        /// <summary>Root key of the game's own section in the Seshat profile (verify-C3 §1).</summary>
        public const string GameProfileSelector = "_mcvs";

        /// <summary>The account id prefix used in credentials and paths: "fed_id:&lt;account&gt;".</summary>
        public const string FedIdPrefix = "fed_id:";
    }
}
