using System;
using System.Collections.ObjectModel;
using McvsOffline.Server.Core.Http;

namespace McvsOffline.Server.Core
{
    /// <summary>
    /// The version of MCVS Encore. Since build 37 the build number IS the version (the owner: "the current builds are already
    /// release builds"): people see <see cref="Display"/> ("MCVS Encore build 37"), machine fields carry the number alone
    /// (<see cref="Build"/>, <see cref="Current"/>). Up to build 36 <see cref="Current"/> was "0.1.0-dev"; saves, install
    /// manifests and logs written then still carry it, and every reader accepts both (<see cref="Describe"/>). The assembly
    /// version (Directory.Build.props, 0.1.0) is not this: the patched PC game DLLs reference the server assembly by its own
    /// version, which never changes.
    /// </summary>
    public static class McvsVersion
    {
        /// <summary>The build number (docs/STATUS.md "build N"), bumped for every build handed to a device test.</summary>
        public const string Build = "37";

        /// <summary>
        /// The machine version: the build number (GET /, the Server header, save bundles' <c>server.version</c>, the PC install
        /// manifest). The embedded build cannot carry AssemblyVersion attributes (trimmed mscorlib), so it lives here; the PC
        /// installer reads it from the server DLL with Cecil, so it stays a constant.
        /// </summary>
        public const string Current = Build;

        /// <summary>The name people see: "MCVS Encore build 37" (page header, About, the log's start lines).</summary>
        public const string Display = "MCVS Encore build " + Build;

        /// <summary>The version label of old builds (0.1 up to build 36), as old saves, manifests and logs carry it.</summary>
        public const string LegacyVersion = "0.1.0-dev";

        /// <summary>
        /// A version as people read it: a bare build number ("37") gives "build 37"; anything else (an old "0.1.0-dev",
        /// "mcvs-offline/0.1.0-dev") is returned as it is; null or empty gives "?".
        /// </summary>
        public static string Describe(string version)
        {
            if (string.IsNullOrEmpty(version)) return "?";
            for (int i = 0; i < version.Length; i++)
            {
                if (version[i] < '0' || version[i] > '9') return version;
            }
            return "build " + version;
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
