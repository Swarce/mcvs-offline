using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Patcher;
using McvsOffline.Patcher.Patches;
using Mono.Cecil;
using Xunit;
using Xunit.Abstractions;

namespace McvsOffline.Embed.Tests.Patcher.Pc
{
    /// <summary>
    /// P5 for the patched assemblies (docs/design/pc-port.md §1.3, §12.4): the PC work must not change what the patcher makes of
    /// the Android APK. The real Android assemblies (MCVS_REFS) are patched for the default options with a FIXED stand-in server
    /// (<see cref="RealGamePatchTests.HookServerSource"/>, its MVID pinned to <see cref="FixedServerMvid"/>), so DerivedMvid no
    /// longer depends on the real server DLL, which WP1/WP2 change on purpose. The expected values were recorded on day 0
    /// (D0-d) by running this same helper against the main-dev 7f24f82 patcher, before any patch class changed:
    /// <list type="bullet">
    /// <item>the SHA-256 of every patched assembly (byte-identical output);</item>
    /// <item>independent of any MVID: a digest of every method's <see cref="IlPatch.Fingerprint"/>, and a digest of the
    /// AssemblyRef, TypeRef and MemberRef tables.</item>
    /// </list>
    /// Build 17 changes the Android output on purpose with one new default patch, 'inbox' (Game.dll): the main-dev values hold
    /// for the default options without it, and the full default set equals them except for Game.dll, whose values with 'inbox'
    /// are pinned in <see cref="WithInbox"/> (recorded at build 17 by the same helper).
    /// Build 21 removes the default 'bottile' (Game.dll) on purpose: with build 20's 'bottile' put back as a test stand-in
    /// (<see cref="Build20BotTilePatch"/>, the same one-byte edit at the same place in the plan) the output is still exactly
    /// the pinned values above, so the stand-in is that patch and its removal is the only change; build 21's own Game.dll
    /// is pinned in <see cref="Build21"/>.
    /// Build 26 (port fallback, docs/design/port-fallback.md) changes two files on purpose: 'geo' (Gameloft.Util.dll) gains the
    /// McvsOffline.PortHooks call and the new mandatory 'finderport' edits ClientSettings (Gameloft.Engine.dll). With build 25's
    /// 'geo' as a test stand-in (<see cref="Build25GeoPatch"/>) and without 'finderport' the output is still exactly the
    /// pinned values; build 26's two files are pinned in <see cref="Build26"/>.
    /// Skipped without MCVS_REFS, unless MCVS_REQUIRE_REAL_CLIENT=1. On a mismatch the test prints the current values.
    /// </summary>
    public class AndroidOutputUnchangedTests
    {
        /// <summary>The stand-in server's MVID for <see cref="ApkPatcher.DerivedMvid"/>.</summary>
        public static readonly Guid FixedServerMvid = new Guid("5c0ffee0-0d0d-4a11-8a55-000000000d0d");

        /// <summary>file → (whole-file SHA-256, method-fingerprint digest, reference-table digest), from the 7f24f82 patcher.</summary>
        private static readonly Dictionary<string, string[]> Expected = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "39c750a9df3e5699295f1b01d7b57909008a82dc3c7b932067fabe07ff122583", "bbc6ecd1a831ec66d40d12b827c6d22f2a5bacf1dd88b3f1611c3b3d7e12a2c0", "dabdfe2cda921657ef4d7e47c954ff9542594a791fb26622cae21b999bebd489" },
            ["Gameloft.Engine.dll"] = new[] { "cf8ec142a254356896806f103f153d95fe348f6f5a309f07be8656bb9da293a6", "2264b0ad5272d7bf998ffe90ff23dc4cb29223f0b328879ed11f8c3021823696", "29358c03195573113c0019fe7f7f583584a5d7d4596ca7ea7258402fad675c2d" },
            ["Gameloft.Util.dll"] = new[] { "42c5a155b11bf1eb65fc30b85b99772392d19a85ab4cc093031e88ef0c29ad1d", "342fb9bed176369a4e244b63c61bc981810b228a99a35c6b1fdb6d8ac452f432", "61cd1c1022b4fe5a8b228acc7bf7ad1d1c3822c9447787ab380cdd4c1cc9c78a" },
            ["NicePlaySDK.dll"] = new[] { "4442d3ef71ef5c566891b462c61c3aa8618b460fc536d6cd58661f6069ad313b", "3f99c5d454cbf68d790c4e494a76683bc2540e7382dbe993b0ef90a92a762a9c", "0bc929bd72c2f70b6ba87045b969951c234647c0cf35957fe11e1a089ba9f652" },
        };

        /// <summary>Game.dll patched for the full default set of build 17, 'inbox' included (the other files equal <see cref="Expected"/>).</summary>
        private static readonly Dictionary<string, string[]> WithInbox = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "6f68d497be4021997b7b855db73264d9ee693f3674d1f03aba0f460b4c660279", "6169bdc7012954bc1f993930be10b7cf8424e684bce45e87ab350be8fca2fd4d", "023c53c26c859c5d55e17f7c29b2e13aa5836546c01431b331a7df2522f69465" },
        };

        /// <summary>Game.dll patched for the full default set of build 21 (no 'bottile'; the other files equal <see cref="Expected"/>).</summary>
        private static readonly Dictionary<string, string[]> Build21 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "c65c94e96fea7156cd1edb9b6f36f45dfd3f19a37c261c55cd5c540cba0ce9bb", "6506627f7bbcee613092cb52b09ed99fa5f20bb7d2d0273d8c213b2150c48ae7", "023c53c26c859c5d55e17f7c29b2e13aa5836546c01431b331a7df2522f69465" },
        };

        /// <summary>Gameloft.Engine.dll and Gameloft.Util.dll patched for build 26's default set (the other files equal <see cref="Build21"/>/<see cref="Expected"/>).</summary>
        private static readonly Dictionary<string, string[]> Build26 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Gameloft.Engine.dll"] = new[] { "acdf216b6c24e508268d70d533a37c7092b1d2570b7e10e88f4ab50510ea2910", "54613162ef2e64eed644ff59312a5f3a7ef6de20e332961a9bff4569cae03133", "d847fdc647d16b4a250e6e0deb537c825fb054a5db4afe46f9be23ffc1898022" },
            ["Gameloft.Util.dll"] = new[] { "e9f21ed9f597012ffcfa11ede25958d1fe628515248bea26241de4bc50eb67f7", "dff3d08f1c35a27459187ab815354abc073a39a1a85e6cc75c172813e9c67ef0", "37f45859aedef101d34cf514476cc0e99b11ce4dc3cbfaa499041a62d24528c8" },
        };

        /// <summary>Gameloft.Engine.dll and Gameloft.Util.dll patched for build 30's default set (the other files equal <see cref="Build21"/>/<see cref="Expected"/>).</summary>
        private static readonly Dictionary<string, string[]> Build30 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Gameloft.Engine.dll"] = new[] { "bebe3bcfaa32e44fec2518895ffe9650fbdb3129b0976eb2254094b118ff7037", "0aac111cd678d6fe5e5548b1cfdc9168e953708ecabf7406af094459281cd893", "d745603cb3a08c25d218e7251b1c564d65ab4802f1f9eb7f0a1c98d64e4b2fbb" },
            ["Gameloft.Util.dll"] = new[] { "48a69bf0eeeeedfeed07667402607b28ad8349d8bf9743e619856f1f8941975c", "e9df9cf8e317570b869129b31d802f8666ca6d2a38edb70e75771f3425acd1a9", "2d2a0bd007716346f0c5514b6d5cb03d7693a3aa075969cd7bd7e0c1ebdfdb2c" },
        };

        /// <summary>
        /// Build 31: 'crmtables' also changes Database.Load (restored from memory) and Database.Game_DataChanged (Forget) and
        /// imports three more GameDataHooks members; Gameloft.Util.dll is build 30's. Build 39: 'crmtables' also changes
        /// Database.OnTableLoaded (the CRM apply timed), Database.Table.ApplyCRMTableChanges (the row lookup through
        /// McvsCrmTables.RowFor) and PerUserDatabase.GetDatabase (DatabaseLoaded through McvsCrmTables.RaiseLoaded), adds the batch's
        /// fields and McvsFlushBatch to Database and its branch at the start of the Changer setter, and imports seven more
        /// GameDataHooks members: all three values moved (build 31-38: 43210ccf…, b80dbf8b…, 6172f3e6…). Build 40: the helper's
        /// <c>McvsCrmTables.RaiseLoaded</c> (not a game method) ends both its paths with a call of the latched <c>Loaded</c>
        /// (GameDataHooks.CrmDatabaseLoaded: a new per-user database's CRM fingerprint after its handlers), one more import: all three
        /// values moved again (build 39: 2fa0eb1e…, 19a5baf0…, 9acfe3be…).
        /// </summary>
        private static readonly Dictionary<string, string[]> Build31 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Gameloft.Engine.dll"] = new[] { "fd7179035630457f1b1e258b9f62c93db9005666cb5776072af79c486ba77a64", "2bd0d9baf8f536e436165245c25c52df928cc7992176f625ee52219dde29a266", "cafb57ab676cdab8e9a9a7330cb0b54016859b33d98d5b395ccea12d196fade6" },
        };

        /// <summary>Build 32: Gameloft.Templates.dll patched by 'templates' (the other files equal <see cref="Build31"/>/<see cref="Build30"/>/...).</summary>
        private static readonly Dictionary<string, string[]> Build32 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Gameloft.Templates.dll"] = new[] { "b67809fd859c5d58b1817c3c182fb4863ea7ded4391771ff164478f0518e7215", "c7e2357d9fb427d96bcad9ceba616ed60a144106ffd5344942bdec8a68e648d3", "5e410bd71db61aebda80487588d2f524200152ba62898ba9e57e58193ed2ab40" },
        };

        /// <summary>
        /// Build 33: Game.dll also patched by 'gsautosave' (PlayerProfileComponent.OnUpdateOnline and the McvsProfileAutoSave helper,
        /// a reference to GameDataHooks.ProfileAutoSave); the other files equal <see cref="Build32"/>/<see cref="Build31"/>/....
        /// </summary>
        private static readonly Dictionary<string, string[]> Build33 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "492f30d942aba343b69f733023ce93e88bf9a94a32817a3a841bc3c2e7013301", "5ff0412ba3129a96a3075738002c2f26d3b697244557bbb2356c21944a0c7674", "3a1832b4275f46aa1f6107c721215d99cdce3f39cf03a9592d3855f2ef0d8af4" },
        };

        /// <summary>
        /// Build 34: Gameloft.OnlinePlatform.dll patched by 'fastsave' (ProfileSection.get_IsModified, the two log-only parameter
        /// texts of Federation.SendRequest and FedRequestMessage.PrepareToSend, the McvsFastSave helper, references to
        /// GameDataHooks.ProfileModified and RequestLogParameters); every other file is build 33's.
        /// </summary>
        private static readonly Dictionary<string, string[]> Build34 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Gameloft.OnlinePlatform.dll"] = new[] { "cacfc2cfd48f40a33ba83639389884883a3574929d37397a295169ad7f9922bb", "207193d4bbfecca261306700af54bae69ceaa1d519efbf46723547425bf5c18a", "92c99ed0e8e8b714d3b5599aab227cfc11fdcb6f77e3001bd1c3b490ccfbfbc5" },
        };

        /// <summary>
        /// Build 35: Game.dll also patched by 'botspawn' (the bot spawn's timing marks, GetProfileTemplate's read through the
        /// McvsBotSpawn helper, references to GameDataHooks.BotSpawnMark and BotProfileKey); every other file is build 34's. The review
        /// fixes changed it (CloseRoom's catch marks RoomFailed, Mark clears on it, ProfileTemplate loads the kept read once): the
        /// file and the method fingerprints moved, the reference tables did not. Build 38: 'botspawn' adds two marks in
        /// CreateBotWithProfile (the FedId set, the signature lists), so this pin and every later Game.dll pin moved again (the file
        /// and the method fingerprints; the reference tables did not).
        /// </summary>
        private static readonly Dictionary<string, string[]> Build35 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "4b4c6477db515659baf2e20d279b3e9ee4cd975d46bd8dd27cd6afa4cab0a5a9", "beb2028a0d50dad1306af16b6bbf7a4e16bb5feaaa28e72f3c175df1a151a34e", "2e8ce39343ed6a0f4e2094c2759b73ed3e2f2861756c20062e4b35decb09edcd" },
        };

        /// <summary>
        /// Build 36 (part 1): Game.dll also patched by 'botmercs' (the three ret sites, the McvsBotMercs helper with its 16 typed
        /// accessors, references to BotMercHooks.BotMercsOrder, BotMercsClash and BotMercsNext); every other file is build 35's.
        /// </summary>
        private static readonly Dictionary<string, string[]> Build36 = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "cbbd5f32b7c76cd75c2c27b706baa0ee61fb681ae2803e9c073b7166c0b20139", "25e10509c49c892c00bf5c553e676c65b59597f988d1f444aab40d2e33dd969d", "f70da1e24d004c9461cbc99e688254d46c1fa810becf496dac4c2ee8f098990d" },
        };

        /// <summary>
        /// Build 36 (part 2): Game.dll also patched by 'botpersona' (ApplyBotDifficulty and LoadExcel: Before first, After before every
        /// ret; OnRespawn: After; BT_Root.OnUpdate: Tick first; the McvsBotPersona helper with its typed accessors and the capture
        /// handler; since the review fixes its PlayerBlackBoard accessor is null-safe, so parts 2-4 have new pins); every other file is
        /// build 35's.
        /// </summary>
        private static readonly Dictionary<string, string[]> Build36Persona = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "430cd25bac94e543a3a54ab0c8b211aebf542c9cd17f1cf4d69c55d12932c930", "535086237742866f1865b49996982f776df66d9f02b421c712fc0dd1d20f338c", "11fafe05aec076176fd52e638b8ebfa0a75aa52cf9126632e968f2de72a1d2ea" },
        };

        /// <summary>
        /// Build 36 (part 3): Game.dll also patched by 'botemotes' (no game method changes; the McvsBotEmotes helper with its event
        /// handlers, subscriptions and typed accessors, a reference to BotEmoteHooks.BotEmoteEvent); every other file is build 35's.
        /// </summary>
        private static readonly Dictionary<string, string[]> Build36Emotes = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "aec1fa0297d481593fb89c44303485c9303fd22ed0206c2012e7f70f3d4c5250", "c5f5858fcb379769179c3ceacc2b88b09188637c747c08f0bd18e21dd3e032ac", "a864467e58f7e8e00a313a160e987bc6e9b1d1832e745e756c8884107be4bd42" },
        };

        /// <summary>
        /// Build 36 (part 4): Game.dll also patched by 'botloadout' (CreateBotWithProfile's GetProfileTemplate and AllSignatures calls,
        /// InitBotPlayer's UnlockAllMercs call, the McvsBotLoadout helper with its typed accessors, references to BotLoadoutHooks);
        /// every other file is build 35's.
        /// </summary>
        private static readonly Dictionary<string, string[]> Build36Loadout = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Game.dll"] = new[] { "1d27132262d8e18e376f22d7f69cb37baf45ea0802b97e5b066b61cf8dc7757c", "99dd71466bbe7d7dd573dce074548a797b1e8a90958dfbaf61db63e649c2a768", "271d738920fb27091e65dd716665e0d31e73beec255ca85359d7e78ca934034c" },
        };

        private readonly ITestOutputHelper output;

        public AndroidOutputUnchangedTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        /// <summary>P5: the default options without the build-17 'inbox' patch, with build 20's 'bottile', give exactly the main-dev 7f24f82 output.</summary>
        [Fact]
        public void TheDefaultAndroidOutputWithoutInboxIsTheMainDevOutput()
        {
            string refs = Refs();
            if (refs == null) return;
            AssertOutput(PatchDefault(refs, true, true, "inbox", "crmtables", "jsonnorm", "templates", "gsautosave", "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout"), Expected);
        }

        /// <summary>
        /// Build 21's default set: the build-17 output except Game.dll, which differs only by the missing 'bottile' (pinned
        /// values): its references are unchanged, only one method's IL is.
        /// </summary>
        [Fact]
        public void TheBuild21DefaultOutputIsTheBuild17OutputWithoutBotTile()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, true, Build30Patches);
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.Equal(WithInbox["Game.dll"][2], Build21["Game.dll"][2]);
            Assert.NotEqual(WithInbox["Game.dll"][1], Build21["Game.dll"][1]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
                Assert.Equal(Mono.Cecil.Cil.OpCodes.Ldc_I4_2, PcBuild20UpgradeTests.ConnectionTypeSite(game).OpCode);   // the stock lambda
        }

        /// <summary>The full default set: the main-dev output except Game.dll, which differs only by the 'inbox' patch (pinned values).</summary>
        [Fact]
        public void TheDefaultAndroidOutputIsTheMainDevOutputPlusTheInboxPatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("inbox", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, true, true, Build30Patches);
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in WithInbox) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.NotEqual(Expected["Game.dll"][1], WithInbox["Game.dll"][1]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
                Assert.NotNull(game.GetType("Game." + InboxPatch.HelperType));
        }

        /// <summary>
        /// Build 26's default set: build 21's output except Gameloft.Util.dll (the 'geo' hook call and its new reference to
        /// McvsOffline.Server) and Gameloft.Engine.dll ('finderport'), pinned in <see cref="Build26"/>; Game.dll and NicePlaySDK.dll unchanged.
        /// </summary>
        [Fact]
        public void TheBuild26DefaultOutputIsTheBuild21OutputPlusThePortHooks()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, Build30Patches);
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build26) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            foreach (string file in Build26.Keys)
            {
                Assert.NotEqual(Expected[file][1], Build26[file][1]);
                Assert.NotEqual(Expected[file][2], Build26[file][2]);
            }
            using (ModuleDefinition util = ModuleDefinition.ReadModule(new MemoryStream(patched["Gameloft.Util.dll"]), new ReaderParameters { InMemory = true }))
                Assert.Contains(util.AssemblyReferences, r => r.Name == "McvsOffline.Server");
        }

        /// <summary>The build-30 and later default patches (hitch fixes): the earlier tests leave them out and keep their pinned values.</summary>
        private static readonly string[] Build30Patches = { "crmtables", "jsonnorm", "templates", "gsautosave", "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout" };

        /// <summary>
        /// Build 30's default set: build 26's output except Gameloft.Engine.dll ('crmtables': Database.set_Changer and the
        /// McvsCrmTables helper) and Gameloft.Util.dll ('jsonnorm': Json.NormalizeJsonString and the McvsJsonNorm helper), pinned
        /// in <see cref="Build30"/>; Game.dll and NicePlaySDK.dll unchanged. Build 31's 'crmtables' changes Database.Load and
        /// Game_DataChanged too: its Gameloft.Engine.dll is pinned in <see cref="Build31"/>.
        /// </summary>
        [Fact]
        public void TheBuild31DefaultOutputIsTheBuild26OutputPlusTheHitchPatches()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("crmtables", new PatcherOptions().Patches);
            Assert.Contains("jsonnorm", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "templates", "gsautosave", "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            foreach (string file in Build30.Keys)
            {
                Assert.NotEqual(Build26[file][1], Build30[file][1]);
                Assert.NotEqual(Build26[file][2], Build30[file][2]);
            }
            foreach (string file in Build31.Keys)
            {
                Assert.NotEqual(Build30[file][1], Build31[file][1]);
                Assert.NotEqual(Build30[file][2], Build31[file][2]);
            }
            using (ModuleDefinition engine = ModuleDefinition.ReadModule(new MemoryStream(patched["Gameloft.Engine.dll"]), new ReaderParameters { InMemory = true }))
                Assert.NotNull(engine.GetType(CrmTablesPatch.HelperNamespace + "." + CrmTablesPatch.HelperType));
            using (ModuleDefinition util = ModuleDefinition.ReadModule(new MemoryStream(patched["Gameloft.Util.dll"]), new ReaderParameters { InMemory = true }))
                Assert.NotNull(util.GetType(JsonNormPatch.HelperNamespace + "." + JsonNormPatch.HelperType));
        }

        /// <summary>
        /// Build 32's default set: build 31's output plus Gameloft.Templates.dll ('templates': JsonTemplateReader.ReadObject with the
        /// McvsBind/McvsIndexFor members, ReadArray, the timing calls and the McvsTemplates helper), pinned in <see cref="Build32"/>;
        /// every other file is build 31's.
        /// </summary>
        [Fact]
        public void TheBuild32DefaultOutputIsTheBuild31OutputPlusTheTemplatesPatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("templates", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "gsautosave", "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            using (ModuleDefinition templates = ModuleDefinition.ReadModule(new MemoryStream(patched["Gameloft.Templates.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(templates.GetType(TemplatesPatch.HelperNamespace + "." + TemplatesPatch.HelperType));
                Assert.Contains(templates.AssemblyReferences, r => r.Name == "McvsOffline.Server");
            }
        }

        /// <summary>
        /// Build 33's default set: build 32's output except Game.dll ('gsautosave': PlayerProfileComponent.OnUpdateOnline asks
        /// Game.McvsProfileAutoSave.Allow before a due periodic autosave), pinned in <see cref="Build33"/>; every other file is build 32's.
        /// </summary>
        [Fact]
        public void TheBuild33DefaultOutputIsTheBuild32OutputPlusTheGsAutoSavePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("gsautosave", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            foreach (var pair in Build33) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.NotEqual(Build21["Game.dll"][1], Build33["Game.dll"][1]);
            Assert.NotEqual(Build21["Game.dll"][2], Build33["Game.dll"][2]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(game.GetType(GsAutoSavePatch.HelperNamespace + "." + GsAutoSavePatch.HelperType));
                Assert.Contains(game.AssemblyReferences, r => r.Name == "McvsOffline.Server");
            }
        }

        /// <summary>
        /// Build 34's default set: build 33's output plus Gameloft.OnlinePlatform.dll ('fastsave'), pinned in <see cref="Build34"/>;
        /// every other file is build 33's (the new GameDataHooks members change no other file's references).
        /// </summary>
        [Fact]
        public void TheBuild34DefaultOutputIsTheBuild33OutputPlusTheFastSavePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("fastsave", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "botspawn", "botmercs", "botpersona", "botemotes", "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            foreach (var pair in Build33) expected[pair.Key] = pair.Value;
            foreach (var pair in Build34) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            using (ModuleDefinition online = ModuleDefinition.ReadModule(new MemoryStream(patched["Gameloft.OnlinePlatform.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(online.GetType(FastSavePatch.HelperNamespace + "." + FastSavePatch.HelperType));
                Assert.Contains(online.AssemblyReferences, r => r.Name == "McvsOffline.Server");
            }
        }

        /// <summary>
        /// Build 35's default set: build 34's output except Game.dll ('botspawn': GameServerComponent.CloseRoom's state machine,
        /// GameMatchmakingComponent.SpawnBot and MultiplayerComponent.CreateBotWithProfile get the timing marks, GetProfileTemplate
        /// reads through Game.McvsBotSpawn.ProfileTemplate, references to GameDataHooks.BotSpawnMark and BotProfileKey), pinned in
        /// <see cref="Build35"/>; every other file is build 34's.
        /// </summary>
        [Fact]
        public void TheBuild35DefaultOutputIsTheBuild34OutputPlusTheBotSpawnPatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("botspawn", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "botmercs", "botpersona", "botemotes", "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            foreach (var pair in Build33) expected[pair.Key] = pair.Value;
            foreach (var pair in Build34) expected[pair.Key] = pair.Value;
            foreach (var pair in Build35) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.NotEqual(Build33["Game.dll"][1], Build35["Game.dll"][1]);
            Assert.NotEqual(Build33["Game.dll"][2], Build35["Game.dll"][2]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(game.GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType));
                Assert.NotNull(game.GetType(GsAutoSavePatch.HelperNamespace + "." + GsAutoSavePatch.HelperType));
            }
        }

        /// <summary>
        /// Build 36's default set (part 1): build 35's output except Game.dll ('botmercs': AiUtils.GetAllowedBotMercs,
        /// BT_Root.SelectedMercIsUnbalanced and PlayerComponent.FindNextAvailableMercId pass their result through the
        /// Game.McvsBotMercs helper, which also has the typed accessors the host binds; references to BotMercHooks.BotMercsOrder,
        /// BotMercsClash and BotMercsNext), pinned in
        /// <see cref="Build36"/>; every other file is build 35's.
        /// </summary>
        [Fact]
        public void TheBuild36DefaultOutputIsTheBuild35OutputPlusTheBotMercsPatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("botmercs", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "botpersona", "botemotes", "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            foreach (var pair in Build33) expected[pair.Key] = pair.Value;
            foreach (var pair in Build34) expected[pair.Key] = pair.Value;
            foreach (var pair in Build35) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.NotEqual(Build35["Game.dll"][1], Build36["Game.dll"][1]);
            Assert.NotEqual(Build35["Game.dll"][2], Build36["Game.dll"][2]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(game.GetType(BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType));
                Assert.NotNull(game.GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType));
            }
        }

        /// <summary>
        /// Build 36's default set (part 2): build 36 part 1's output except Game.dll ('botpersona': BlackBoardComponent.ApplyBotDifficulty
        /// and LoadExcel call Game.McvsBotPersona.Before first and After before every ret, BlackBoardComponent.OnRespawn calls After,
        /// BT_Root.OnUpdate calls Tick first; the helper also has the typed accessors and the capture handler; references to
        /// BotPersonaHooks.BotPersonaBefore, BotPersonaAfter, BotPersonaTick and BotPersonaCaptured), pinned in <see cref="Build36Persona"/>;
        /// every other file is build 35's.
        /// </summary>
        [Fact]
        public void TheBuild36Part2DefaultOutputIsThePart1OutputPlusTheBotPersonaPatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("botpersona", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "botemotes", "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            foreach (var pair in Build33) expected[pair.Key] = pair.Value;
            foreach (var pair in Build34) expected[pair.Key] = pair.Value;
            foreach (var pair in Build35) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36Persona) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.NotEqual(Build36["Game.dll"][1], Build36Persona["Game.dll"][1]);
            Assert.NotEqual(Build36["Game.dll"][2], Build36Persona["Game.dll"][2]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(game.GetType(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType));
                Assert.NotNull(game.GetType(BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType));
            }
        }

        /// <summary>
        /// Build 36's default set (part 3): build 36 part 2's output except Game.dll ('botemotes' adds the Game.McvsBotEmotes helper: the
        /// event handlers, the subscriptions and the typed accessors, and a reference to BotEmoteHooks.BotEmoteEvent; no game method
        /// changes; the method fingerprints cover the new helper too), pinned in <see cref="Build36Emotes"/>; every other file is build 35's.
        /// </summary>
        [Fact]
        public void TheBuild36Part3DefaultOutputIsThePart2OutputPlusTheBotEmotesPatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("botemotes", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false, "botloadout");
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            foreach (var pair in Build33) expected[pair.Key] = pair.Value;
            foreach (var pair in Build34) expected[pair.Key] = pair.Value;
            foreach (var pair in Build35) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36Persona) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36Emotes) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.NotEqual(Build36Persona["Game.dll"][0], Build36Emotes["Game.dll"][0]);
            Assert.NotEqual(Build36Persona["Game.dll"][2], Build36Emotes["Game.dll"][2]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(game.GetType(BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType));
                Assert.NotNull(game.GetType(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType));
            }
        }

        /// <summary>
        /// Build 36's default set (part 4): build 36 part 3's output except Game.dll ('botloadout': CreateBotWithProfile calls
        /// Game.McvsBotLoadout.Template and Fill, InitBotPlayer calls UnlockAll; the helper's typed accessors; references to
        /// BotLoadoutHooks.BotLoadoutTemplate, BotLoadoutFill and BotLoadoutUnlock), pinned in <see cref="Build36Loadout"/>; every other
        /// file is build 35's.
        /// </summary>
        [Fact]
        public void TheBuild36Part4DefaultOutputIsThePart3OutputPlusTheBotLoadoutPatch()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.Contains("botloadout", new PatcherOptions().Patches);
            Dictionary<string, byte[]> patched = PatchDefault(refs, false, false);
            var expected = new Dictionary<string, string[]>(Expected, StringComparer.Ordinal);
            foreach (var pair in Build21) expected[pair.Key] = pair.Value;
            foreach (var pair in Build30) expected[pair.Key] = pair.Value;
            foreach (var pair in Build31) expected[pair.Key] = pair.Value;
            foreach (var pair in Build32) expected[pair.Key] = pair.Value;
            foreach (var pair in Build33) expected[pair.Key] = pair.Value;
            foreach (var pair in Build34) expected[pair.Key] = pair.Value;
            foreach (var pair in Build35) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36Persona) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36Emotes) expected[pair.Key] = pair.Value;
            foreach (var pair in Build36Loadout) expected[pair.Key] = pair.Value;
            AssertOutput(patched, expected);
            Assert.NotEqual(Build36Emotes["Game.dll"][1], Build36Loadout["Game.dll"][1]);
            Assert.NotEqual(Build36Emotes["Game.dll"][2], Build36Loadout["Game.dll"][2]);
            using (ModuleDefinition game = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"]), new ReaderParameters { InMemory = true }))
            {
                Assert.NotNull(game.GetType(BotLoadoutPatch.HelperNamespace + "." + BotLoadoutPatch.HelperType));
                Assert.NotNull(game.GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType));
            }
        }

        private string Refs()
        {
            string refs = TestEnvironment.GameAssemblies;
            if (refs != null && File.Exists(Path.Combine(refs, "Game.dll"))) return refs;
            Assert.True(Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") != "1", "MCVS_REQUIRE_REAL_CLIENT=1 but MCVS_REFS has no Game.dll");
            output.WriteLine("the game's assemblies are not available (MCVS_REFS): skipped");
            return null;
        }

        private void AssertOutput(Dictionary<string, byte[]> patched, Dictionary<string, string[]> expectedValues)
        {
            var problems = new List<string>();
            foreach (var pair in patched.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                string[] actual = Describe(pair.Value);
                output.WriteLine("[\"" + pair.Key + "\"] = new[] { \"" + string.Join("\", \"", actual) + "\" },");
                string[] expected;
                if (!expectedValues.TryGetValue(pair.Key, out expected))
                {
                    problems.Add(pair.Key + ": patched now, but not in the main-dev output");
                    continue;
                }
                if (expected[1] != actual[1]) problems.Add(pair.Key + ": a patched method's IL differs (method fingerprints)");
                if (expected[2] != actual[2]) problems.Add(pair.Key + ": the AssemblyRef/TypeRef/MemberRef tables differ");
                if (expected[0] != actual[0]) problems.Add(pair.Key + ": the file differs (SHA-256)");
            }
            foreach (string missing in expectedValues.Keys.Where(k => !patched.ContainsKey(k))) problems.Add(missing + ": patched on main-dev, not now");
            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }

        /// <summary>
        /// The default options' IL patches (less <paramref name="without"/>) applied as ApkPatcher.Run applies them, with the
        /// fixed stand-in server; with <paramref name="build20BotTile"/> build 20's 'bottile' where build 20 had it (before 'finder').
        /// </summary>
        internal static Dictionary<string, byte[]> PatchDefault(string refs, bool build20BotTile, params string[] without)
        {
            return PatchDefault(refs, build20BotTile, false, without);
        }

        /// <summary>As above; <paramref name="build25Ports"/>: build 25's 'geo' (<see cref="Build25GeoPatch"/>) and no 'finderport'.</summary>
        internal static Dictionary<string, byte[]> PatchDefault(string refs, bool build20BotTile, bool build25Ports, params string[] without)
        {
            byte[] server = FixtureCompiler.Compile("McvsOffline.Server", RealGamePatchTests.HookServerSource,
                                                    FixtureCompiler.RepoSource("hosts", "embedded", "PortHooks.cs"),
                                                    FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"),
                                                    FixtureCompiler.RepoSource("hosts", "embedded", "BotMercHooks.cs"),
                                                    FixtureCompiler.RepoSource("hosts", "embedded", "BotPersonaHooks.cs"),
                                                    FixtureCompiler.RepoSource("hosts", "embedded", "BotEmoteHooks.cs"),
                                                    FixtureCompiler.RepoSource("hosts", "embedded", "BotLoadoutHooks.cs"));
            var ids = new PatcherOptions().Patches;
            foreach (string id in without) Assert.True(ids.Remove(id), id + " is not a default patch");
            List<IlPatch> patches = ApkPatcher.SelectPatches(ids);
            if (build20BotTile) patches.Insert(patches.FindIndex(p => p.Id == "finder"), new Build20BotTilePatch());
            if (build25Ports)
            {
                patches.RemoveAll(p => p is FinderPortPatch);
                patches[patches.FindIndex(p => p is GeoPatch)] = new Build25GeoPatch();
            }
            var result = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            using (var resolver = new DefaultAssemblyResolver())
            {
                resolver.AddSearchDirectory(refs);
                foreach (string d in resolver.GetSearchDirectories().Where(d => d != refs).ToList()) resolver.RemoveSearchDirectory(d);
                var reader = new ReaderParameters { AssemblyResolver = resolver, InMemory = true, ReadingMode = ReadingMode.Immediate };
                using (ModuleDefinition serverModule = ModuleDefinition.ReadModule(new MemoryStream(server)))
                {
                    serverModule.Mvid = FixedServerMvid;
                    var context = new PatchContext(serverModule, 51780);
                    foreach (var group in patches.GroupBy(p => p.AssemblyFile))
                    {
                        byte[] original = File.ReadAllBytes(Path.Combine(refs, group.Key));
                        result[group.Key] = ApkPatcher.PatchAssembly(original, group.ToList(), context, reader, FixedServerMvid, s => { });
                    }
                }
            }
            return result;
        }

        /// <summary>{ SHA-256 of the file, digest of every method's fingerprint, digest of the reference tables }.</summary>
        internal static string[] Describe(byte[] image)
        {
            using (ModuleDefinition module = ModuleDefinition.ReadModule(new MemoryStream(image), new ReaderParameters { InMemory = true }))
            {
                var methods = new List<string>();
                foreach (TypeDefinition type in AllTypes(module.Types))
                {
                    foreach (MethodDefinition method in type.Methods)
                    {
                        if (method.HasBody) methods.Add(method.FullName + " " + IlPatch.Fingerprint(method));
                    }
                }
                methods.Sort(StringComparer.Ordinal);
                var tables = new StringBuilder();
                foreach (AssemblyNameReference r in module.AssemblyReferences) tables.Append("asm ").Append(r.FullName).Append('\n');
                foreach (TypeReference t in module.GetTypeReferences()) tables.Append("type ").Append(t.Scope == null ? "" : t.Scope.Name).Append(' ').Append(t.FullName).Append('\n');
                foreach (MemberReference m in module.GetMemberReferences()) tables.Append("member ").Append(m.FullName).Append('\n');
                return new[] { Sha256(image), Sha256(Encoding.UTF8.GetBytes(string.Join("\n", methods))), Sha256(Encoding.UTF8.GetBytes(tables.ToString())) };
            }
        }

        private static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> types)
        {
            foreach (TypeDefinition type in types)
            {
                yield return type;
                foreach (TypeDefinition nested in AllTypes(type.NestedTypes)) yield return nested;
            }
        }

        private static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create()) return string.Concat(sha.ComputeHash(data).Select(b => b.ToString("x2")));
        }
    }

    /// <summary>
    /// Build 25's 'geo' as a test stand-in (AndroidOutputUnchangedTests): the same locator, the URL baked as a string and nothing
    /// else (build 26 adds the McvsOffline.PortHooks call after it).
    /// </summary>
    public sealed class Build25GeoPatch : IlPatch
    {
        public override string Id => "geo";

        public override string AssemblyFile => "Gameloft.Util.dll";

        public override string Description => "build 25's geo (test stand-in)";

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            TypeDefinition type = RequireType(module, GeoPatch.TypeName);
            MethodDefinition getter = RequireMethod(type, GeoPatch.Getter, m => !m.HasParameters && m.ReturnType.MetadataType == MetadataType.String, "string getter");
            var sites = getter.Body.Instructions
                .Where(i => i.OpCode == Mono.Cecil.Cil.OpCodes.Ldstr && ((string)i.Operand).StartsWith(GeoPatch.OriginalPrefix, StringComparison.Ordinal))
                .ToList();
            Assert.Single(sites);
            string original = (string)sites[0].Operand;
            string replaced = GeoPatch.ReplacementPrefix(context.Port) + original.Substring(GeoPatch.OriginalPrefix.Length);
            sites[0].Operand = replaced;
            context.Notes.Add(type.FullName + "::" + GeoPatch.Getter + ": \"" + original + "\" -> \"" + replaced + "\"");
        }
    }
}
