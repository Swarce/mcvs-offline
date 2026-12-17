using System;
using System.Collections.Generic;
using System.Linq;
using McvsOffline.Patcher.Patches;

namespace McvsOffline.Patcher.Core
{
    /// <summary>The patch ids of one build, by role (docs/design/pc-port.md §8.1).</summary>
    public sealed class PatchIds
    {
        public PatchIds(IEnumerable<string> mandatory, IEnumerable<string> defaults, IEnumerable<string> optional, IEnumerable<string> excluded)
        {
            Mandatory = mandatory.ToList().AsReadOnly();
            Default = defaults.ToList().AsReadOnly();
            Optional = optional.ToList().AsReadOnly();
            Excluded = excluded.ToList().AsReadOnly();
        }

        /// <summary>Always applied.</summary>
        public IReadOnlyList<string> Mandatory { get; }

        /// <summary>Applied unless the player chooses otherwise (--patch default).</summary>
        public IReadOnlyList<string> Default { get; }

        /// <summary>Accepted on request, not applied by default.</summary>
        public IReadOnlyList<string> Optional { get; }

        /// <summary>Ids of the other build: asking for one is an error (§8.8).</summary>
        public IReadOnlyList<string> Excluded { get; }
    }

    /// <summary>
    /// Which IL patches a build gets, in the build's fixed order (docs/design/pc-port.md §8.1). Android is exactly
    /// <see cref="ApkPatcher.SelectPatches"/> (P5: same ids, same order; non-IL ids such as <c>targetsdk</c> select no IL patch);
    /// the PC list lives here only.
    /// </summary>
    public static class PatchPlan
    {
        /// <summary>The PC order: per file as ApkPatcher.AllPatches, then the new ones (§8.1).</summary>
        private static readonly string[] PcOrder =
        {
            "hook-pc",
            "headless", "store", "signatures", "inbox", "adminpage", "forum",
            "headless-engine", "physics", "quicklaunch", "headless-diag", "nativeonline", "waits", "adminlink", "graphics", "gameload",
            "geo", "botmove", "fpslimit", "crmtables", "jsonnorm", "templates", "gsautosave", "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout",
        };

        private static readonly PatchIds PcIds = new PatchIds(
            new[] { "hook-pc", "headless", "headless-engine", "physics", "quicklaunch", "headless-diag", "graphics", "gameload" },
            new[] { "nativeonline", "waits", "adminlink", "geo", "store", "signatures", "inbox", "adminpage", "botmove", "fpslimit", "crmtables", "jsonnorm", "templates", "gsautosave", "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout" },
            new[] { "forum" },
            new[] { "hook", "finder", "finderport", "lan", "debloat", "targetsdk", "game" });

        private static readonly PatchIds AndroidIds = new PatchIds(
            PatcherOptions.MandatoryPatches,
            PatcherOptions.DefaultPatches,
            PatcherOptions.OptionalPatches.Where(id => !PatcherOptions.DefaultPatches.Contains(id)),
            new[] { "hook-pc", "quicklaunch", "headless-diag", "gameload", "fpslimit" });

        /// <summary>
        /// Patch ids earlier builds had, on either platform, and when they went: <c>--patch</c> (APK, <c>pc install</c>, the kit)
        /// leaves one out with <see cref="RemovedWarning"/> instead of refusing the run, so a saved command line or an older
        /// copy of the docs' list keeps working (without the patch, nothing it did is applied). <see cref="For"/> still refuses
        /// them: the callers drop them first.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Removed = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["bottile"] = "removed in build 21 (the hidden PRACTICE tile it served is gone)",
        };

        /// <summary>"patch 'bottile' was removed in build 21 (...): ignored".</summary>
        public static string RemovedWarning(string id)
        {
            return "patch '" + id + "' was " + Removed[id] + ": ignored";
        }

        /// <summary>The patches that need another patch of the same run (the patch itself refuses too, at its site).</summary>
        public static readonly IReadOnlyDictionary<string, string> Needs = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["botloadout"] = "botspawn",
            ["botemotes"] = "botpersona",
        };

        /// <summary>
        /// Refuses a selection with a patch whose prerequisite (<see cref="Needs"/>) is not selected, before anything is read or
        /// written: an <see cref="ArgumentException"/> that names both.
        /// </summary>
        public static void CheckNeeds(ICollection<string> ids)
        {
            foreach (KeyValuePair<string, string> n in Needs)
                if (ids.Contains(n.Key) && !ids.Contains(n.Value))
                    throw new ArgumentException("patch '" + n.Key + "' needs patch '" + n.Value + "': add it to --patch (or use the default set)");
        }

        public static PatchIds Ids(BuildProfile build)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            return build.IsPc ? PcIds : AndroidIds;
        }

        /// <summary>
        /// The mandatory patches plus <paramref name="optionalIds"/> (default or optional ids of the build), in the build's order.
        /// An id the build excludes, or an unknown one, is an <see cref="ArgumentException"/>.
        /// </summary>
        public static IReadOnlyList<IlPatch> For(BuildProfile build, IEnumerable<string> optionalIds)
        {
            PatchIds ids = Ids(build);
            var chosen = new HashSet<string>(ids.Mandatory, StringComparer.Ordinal);
            foreach (string id in optionalIds ?? Enumerable.Empty<string>())
            {
                if (ids.Excluded.Contains(id)) throw new ArgumentException("patch '" + id + "' is not available on build " + build.Id);
                if (!ids.Default.Contains(id) && !ids.Optional.Contains(id) && !ids.Mandatory.Contains(id))
                    throw new ArgumentException("unknown patch '" + id + "' for build " + build.Id);
                chosen.Add(id);
            }
            CheckNeeds(chosen);
            if (!build.IsPc) return ApkPatcher.SelectPatches(chosen).AsReadOnly();
            return PcOrder.Where(chosen.Contains).Select(CreatePc).ToList().AsReadOnly();
        }

        private static IlPatch CreatePc(string id)
        {
            switch (id)
            {
                case "hook-pc": return new EngineBridgeHookPatch();
                case "headless": return new HeadlessGamePatch();
                case "store": return new StorePatch();
                case "signatures": return new SignaturesPatch();
                case "inbox": return new InboxPatch();
                case "adminpage": return new AdminPagePatch();
                case "forum": return new ForumPatch();
                case "headless-engine": return new HeadlessEnginePatch();
                case "physics": return new PhysicsPatch();
                case "quicklaunch": return new QuickLaunchPatch();
                case "headless-diag": return new HeadlessDiagnosticsPatch();
                case "nativeonline": return new NativeOnlinePatch();
                case "waits": return new WaitsPatch();
                case "adminlink": return new AdminLinkPatch();
                case "graphics": return new GraphicsPatch();
                case "gameload": return new GameAssemblyLoadPatch();
                case "geo": return new GeoPatch();
                case "botmove": return new BotMovePatch();
                case "fpslimit": return new FpsLimitPatch();
                case "crmtables": return new CrmTablesPatch();
                case "jsonnorm": return new JsonNormPatch();
                case "templates": return new TemplatesPatch();
                case "gsautosave": return new GsAutoSavePatch();
                case "fastsave": return new FastSavePatch();
                case "botspawn": return new BotSpawnPatch();
                case "botmercs": return new BotMercsPatch();
                case "botpersona": return new BotPersonaPatch();
                case "botemotes": return new BotEmotesPatch();
                case "botloadout": return new BotLoadoutPatch();
                default: throw new ArgumentException("unknown PC patch '" + id + "'");
            }
        }
    }
}
