using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using McvsOffline.Patcher.Core;

namespace McvsOffline.Patcher.Pc
{
    /// <summary>
    /// The player-facing text of the PC installer's reports, shared by the patcher's <c>pc</c> verb and the kit, so both print
    /// the same lines (and WR2 can compare a Linux run with the player's).
    /// </summary>
    public static class PcReportText
    {
        public static string StateName(PcInstallState state)
        {
            switch (state)
            {
                case PcInstallState.NotInstalled: return "not installed";
                case PcInstallState.Current: return "installed, current";
                case PcInstallState.Stale: return "installed, STALE";
                case PcInstallState.Damaged: return "DAMAGED";
                case PcInstallState.NotActive: return "installed, NOT ACTIVE";
                case PcInstallState.Older: return "installed, OLDER BUILD";
                default: return "PARTIAL";
            }
        }

        /// <summary>
        /// A version as people read it: "1.10.0+40" (since build 40: the Semantic Version and the build number) gives
        /// "1.10.0 (build 40)"; a bare build number ("37", builds 37 to 39) gives "1.7.0 (build 37)" (<see cref="BuildText"/>);
        /// anything else (an install.json of build 36 or older says "0.1.0") stays as it is; null or empty gives "?". The same rule
        /// as the server's McvsVersion.Describe, which the patcher does not reference (a test compares the two).
        /// </summary>
        public static string VersionText(string version)
        {
            if (string.IsNullOrEmpty(version)) return "?";
            if (Regex.IsMatch(version, "^[0-9]+\\z")) return BuildText(version);
            Match m = SemanticWithBuild.Match(version);
            if (m.Success) return m.Groups[1].Value + " (build " + m.Groups[2].Value + ")";
            return version;
        }

        /// <summary>
        /// A build number as people read it: an old build (1 to 40) with its version ("37" gives "1.7.0 (build 37)"), any other
        /// number as "build 42". The server's McvsVersion.DescribeBuild (a test compares the two).
        /// </summary>
        public static string BuildText(string build)
        {
            int n;
            string version = Regex.IsMatch(build ?? "", "^[1-9][0-9]?\\z") && int.TryParse(build, NumberStyles.None, CultureInfo.InvariantCulture, out n) &&
                             n < OldBuilds.Length ? OldBuilds[n] : null;
            return version == null ? "build " + build : version + " (build " + build + ")";
        }

        // The version of builds 1 to 39, which carried no Semantic Version, and of build 40 (known from its build number alone where
        // only that is stored): the server's McvsVersion table (a test compares them).
        private static readonly string[] OldBuilds =
        {
            null, "0.1.0", "0.2.0", "0.3.0", "0.4.0", "0.5.0", "0.6.0", "0.6.1", "0.7.0", "0.8.0",
            "0.9.0", "0.10.0", "0.11.0", "0.12.0", "0.13.0", "0.14.0", "0.15.0", "0.16.0", "0.16.1", "0.17.0",
            "0.17.1", "0.18.0", "0.19.0", "0.20.0", "0.20.1", "0.21.0", "0.22.0", "0.23.0", "0.24.0", "1.0.0",
            "1.1.0", "1.1.1", "1.2.0", "1.3.0", "1.4.0", "1.5.0", "1.6.0", "1.7.0", "1.8.0", "1.9.0",
            "1.10.0",
        };

        /// <summary>
        /// An informational version without the SDK's source-revision suffix: "1.10.0+40" stays; "1.10.0+40.&lt;commit&gt;" (the SDK
        /// appends the commit when IncludeSourceRevisionInInformationalVersion is on) gives "1.10.0+40"; metadata that does not start
        /// with a build number ("0.1.0+&lt;commit&gt;") is dropped, which gives "0.1.0"; an older "37+&lt;commit&gt;" gives "37".
        /// </summary>
        public static string WithoutSourceRevision(string version)
        {
            if (string.IsNullOrEmpty(version)) return version;
            int plus = version.IndexOf('+');
            if (plus < 0) return version;
            string head = version.Substring(0, plus);
            if (Regex.IsMatch(head, "^[0-9]+\\z")) return head;
            int dot = version.IndexOf('.', plus);
            string build = dot < 0 ? version.Substring(plus + 1) : version.Substring(plus + 1, dot - plus - 1);
            return Regex.IsMatch(build, "^[0-9]+\\z") ? head + "+" + build : head;
        }

        // MAJOR.MINOR.PATCH and an optional pre-release, both without leading zeros in numbers (not the old "0.1.0-dev"), then "+"
        // and the build number (SemVer 2.0.0), to the very end: McvsVersion.TryParse.
        private static readonly Regex SemanticWithBuild =
            new Regex("^(?!0\\.1\\.0-dev\\+)((?:0|[1-9][0-9]*)\\.(?:0|[1-9][0-9]*)\\.(?:0|[1-9][0-9]*)" +
                      "(?:-(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)(?:\\.(?:0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*))*)?)\\+([0-9]+)\\z",
                      RegexOptions.CultureInvariant);

        public static List<string> Status(PcStatusReport r)
        {
            var lines = new List<string>();
            lines.Add("game folder: " + r.GameFolder);
            if (r.State == PcInstallState.NotActive && r.StateDetail != null) lines.Add("state:       " + r.StateDetail);
            else lines.Add("state:       " + StateName(r.State) + (r.StateDetail != null && r.State != PcInstallState.Current && r.State != PcInstallState.NotInstalled
                                                                    ? " - " + r.StateDetail : ""));
            foreach (string p in r.Problems) lines.Add("  " + p);
            lines.Add("build:       " + (r.UnknownFiles.Count == 0 && r.Identity.Count > 0 ? "Steam build 6372049 (game 1.17.30), every file known" : "NOT the verified build 6372049"));
            foreach (PcFileIdentity id in r.Identity.Where(i => !i.Known)) lines.Add("  " + id);
            lines.Add("game running: " + (r.GameRunning ? "yes" : "no"));
            if (r.Manifest != null)
            {
                lines.Add("installed by: " + r.Manifest.InstallerName + " " + VersionText(r.Manifest.InstallerVersion) + ", server build " + (r.Manifest.ServerBuild ?? "?") + ", at " +
                          r.Manifest.WrittenUtc + "; patches " + string.Join(",", r.Manifest.Patches));
            }
            if (r.ManifestError != null) lines.Add("install.json: " + r.ManifestError);
            lines.Add("config:      " + PcExeConfig.FileName + " " + r.Config);
            lines.Add("data folder: " + Bytes(r.DataFolderBytes) + " (McvsOffline\\ without bin\\)");
            if (r.SettingsPort.HasValue || r.InstalledPort.HasValue)
            {
                string ports = "port:        settings.json " + (r.SettingsPort.HasValue ? r.SettingsPort.Value.ToString(CultureInfo.InvariantCulture) : "(default)") +
                               ", install.json " + (r.InstalledPort.HasValue ? r.InstalledPort.Value.ToString(CultureInfo.InvariantCulture) : "-");
                if (r.SettingsPort.HasValue && r.InstalledPort.HasValue && r.SettingsPort != r.InstalledPort)
                {
                    ports += " (they differ: the server prefers settings.json's; from build 26 on the geo lookup follows the port the server " +
                             "actually uses, so this is harmless; an older install calls install.json's: run install again)";
                }
                lines.Add(ports);
            }
            if (r.Activation != null) lines.Add("activation:  " + r.Activation);
            if (r.HookEvidence != null) lines.Add("hook:        " + r.HookEvidence);
            if (r.LastBootstrapLine != null) lines.Add("last boot:   " + r.LastBootstrapLine);
            foreach (string e in r.Errors) lines.Add("ERROR: " + e);
            foreach (string l in r.Leftovers) lines.Add("leftover: " + l);
            if (r.GameWritten.Count > 0) lines.Add("written by the game, not ours: " + string.Join(", ", r.GameWritten));
            if (r.CrashDump != null) lines.Add("the game's own crash dump: " + r.CrashDump + " (from its last crash; collect reports it, never includes it)");
            if (r.OtherFiles.Count > 0) lines.Add("other files, not ours: " + string.Join(", ", r.OtherFiles));
            return lines;
        }

        public static List<string> Install(PcInstallReport r, bool dryRun)
        {
            var lines = new List<string>();
            foreach (string w in r.Warnings) lines.Add("warning: " + w);
            if (r.ExitCode != PcExitCodes.Ok)
            {
                lines.Add("error: " + r.Error);
                return lines;
            }
            foreach (string n in r.Notes) lines.Add("patched  " + n);
            lines.Add("patches  " + string.Join(",", r.Applied));
            foreach (string path in r.Written)
                lines.Add((dryRun ? "would write " : "wrote    ") + path + "  sha256 " + r.WrittenSha256[path]);
            foreach (string removed in r.Removed) lines.Add("removed  " + removed);
            if (r.SettingsPort.HasValue)
            {
                lines.Add("port     " + r.SettingsPort.Value.ToString(CultureInfo.InvariantCulture) + (dryRun ? " would be" : " is") + " the server port in " +
                          GameFolder.DataDirName + "\\" + PcSettingsPort.FileName + " (the game reads it there; your other settings are unchanged)");
            }
            if (dryRun)
            {
                lines.Add("dry run: every patch site verified, nothing written");
                return lines;
            }
            if (r.GameFolder != null)
            {
                lines.Add("exe      " + System.IO.Path.Combine(r.GameFolder, GameFolder.ExeName));
                lines.Add("config   " + System.IO.Path.Combine(r.GameFolder, PcExeConfig.FileName) + " (Windows reads it when that exe starts)");
            }
            lines.Add("next     " + PcInstaller.StartThenStatus);
            return lines;
        }

        public static List<string> Uninstall(PcInstallReport r)
        {
            var lines = new List<string>();
            if (r.ExitCode != PcExitCodes.Ok && r.LeftBehind.Count == 0)
            {
                lines.Add("error: " + r.Error);
                return lines;
            }
            foreach (string removed in r.Removed) lines.Add("removed  " + removed);
            if (r.Removed.Count == 0) lines.Add("nothing of MCVS Encore was found to remove");
            foreach (string n in r.Notes) lines.Add("note     " + n);
            foreach (string left in r.LeftBehind) lines.Add("LEFT     " + left);
            if (r.ExitCode != PcExitCodes.Ok) lines.Add("error: " + r.Error);
            return lines;
        }

        public static List<string> Verify(PcInstallReport r)
        {
            var lines = new List<string>();
            if (r.Status != null) lines.AddRange(Status(r.Status));
            foreach (string path in r.Written) lines.Add("written  " + path + "  sha256 " + r.WrittenSha256[path]);
            foreach (string w in r.Warnings) lines.Add("warning: " + w);
            lines.Add(r.ExitCode == PcExitCodes.Ok ? "verify: every written file, witness and the config read back as installed" : "error: " + r.Error);
            return lines;
        }

        public static string Bytes(long bytes)
        {
            if (bytes < 1024) return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
        }

        /// <summary>
        /// --patch for the PC build: "default" (the build's default set), "none" (mandatory only), "all" (default + optional), or
        /// a comma-separated list that may contain "default" (e.g. "default,forum"). Unknown ids are left for PatchPlan.For to refuse.
        /// </summary>
        public static List<string> ParsePatchList(string value)
        {
            PatchIds ids = PatchPlan.Ids(BuildProfile.PcSteam6372049);
            var list = new List<string>();
            foreach (string raw in (value ?? "").Split(','))
            {
                string id = raw.Trim().ToLowerInvariant();
                if (id.Length == 0) continue;
                if (id == "none") continue;
                if (id == "default") list.AddRange(ids.Default);
                else if (id == "all") list.AddRange(ids.Default.Concat(ids.Optional));
                else list.Add(id);
            }
            return list.Distinct(StringComparer.Ordinal).ToList();
        }
    }
}
