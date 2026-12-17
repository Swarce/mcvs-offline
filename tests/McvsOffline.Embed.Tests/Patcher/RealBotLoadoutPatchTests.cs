using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using McvsOffline.Embed.Tests.Patcher.Pc;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Patcher.Core;
using McvsOffline.Patcher.Patches;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;
using Xunit.Abstractions;
using GameContext = McvsOffline.Embed.Tests.Patcher.RealGamePatchTests.GameContext;

namespace McvsOffline.Embed.Tests.Patcher
{
    /// <summary>
    /// Patch 'botloadout' (build 36 part 4) on the player's REAL Game.dll: the fingerprints (<c>CreateBotWithProfile</c> as shipped and as
    /// 'botspawn' leaves it, <c>InitBotPlayer</c> as shipped) on Android 1.17.32 and Steam 1.17.30; the exact IL change (the two call
    /// operands and one <c>ldarg.1</c>, the rest as 'botspawn' leaves it); the refusals (an already patched Game.dll, no 'botspawn'
    /// before it, a server without a hook, the Steam file on Android); both default sets; ILVerify on both builds (the changed methods
    /// and the helper verify, the whole assembly keeps its findings); the helpers executed on net8 with and without the server DLL (the
    /// game's calls run); the reflection contract on both builds; and the equivalence on real game objects: the player's merc entries
    /// and gears (real <c>Merc.ShortDef</c>, <c>ModData</c>, <c>GearSlotData</c>, <c>GearData</c>) through the host's summary and fill
    /// with the real <c>TemplateActivator</c>, field for field equal to the same objects written as text and read back with the real
    /// template reader (build 35's copy), sharing no object with the player's.
    /// Skipped without the game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1 (Steam: MCVS_REQUIRE_PC=1).
    /// </summary>
    [Collection("GameHooks")]
    public class RealBotLoadoutPatchTests
    {
        private readonly ITestOutputHelper output;

        public RealBotLoadoutPatchTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        private string Refs()
        {
            string dir = TestEnvironment.GameAssemblies;
            if (dir != null && File.Exists(Path.Combine(dir, "Game.dll"))) return dir;
            if (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1")
                throw new InvalidOperationException("MCVS_REQUIRE_REAL_CLIENT=1 but MCVS_REFS has no Game.dll");
            output.WriteLine("the game's assemblies are not available (MCVS_REFS): skipped");
            return null;
        }

        /// <summary>The server fixture: the botspawn hooks (GameDataHooks) and the loadout hooks ('botloadout' needs 'botspawn' in the same run).</summary>
        private static byte[] Server(string loadout = null)
        {
            return FixtureCompiler.Compile("McvsOffline.Server", FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"),
                                           loadout ?? FixtureCompiler.RepoSource("hosts", "embedded", "BotLoadoutHooks.cs"));
        }

        private static MethodDefinition CreateBot(ModuleDefinition game) =>
            game.GetType(BotLoadoutPatch.MultiplayerType).Methods.Single(m => m.Name == "CreateBotWithProfile" && m.Parameters.Count == 8);

        private static MethodDefinition InitBot(ModuleDefinition game) =>
            game.GetType(BotLoadoutPatch.MultiplayerType).Methods.Single(m => m.Name == "InitBotPlayer" && m.Parameters.Count == 5);

        private void AssertFingerprints(ModuleDefinition shipped, ModuleDefinition botspawn, bool pc, string build)
        {
            string create = IlPatch.Fingerprint(CreateBot(shipped)), spawned = IlPatch.Fingerprint(CreateBot(botspawn)), init = IlPatch.Fingerprint(InitBot(shipped));
            output.WriteLine(build + ": CreateBotWithProfile " + create + ", as 'botspawn' leaves it " + spawned + ", InitBotPlayer " + init);
            Assert.Equal(pc ? BotSpawnPatch.PcCreateBotFingerprint : BotSpawnPatch.CreateBotFingerprint, create);
            Assert.Equal(pc ? BotLoadoutPatch.PcPatchedCreateBotFingerprint : BotLoadoutPatch.PatchedCreateBotFingerprint, spawned);
            Assert.Equal(pc ? BotLoadoutPatch.PcInitBotFingerprint : BotLoadoutPatch.InitBotFingerprint, init);
            Assert.Equal(init, IlPatch.Fingerprint(InitBot(botspawn)));   // 'botspawn' does not change InitBotPlayer
        }

        [Fact]
        public void TheSitesHaveTheVerifiedFingerprintsOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> spawn = RealGamePatchTests.PatchReal(refs, Server(), null, new BotSpawnPatch());
            using (var game = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
            using (var spawned = ModuleDefinition.ReadModule(new MemoryStream(spawn["Game.dll"])))
                AssertFingerprints(game, spawned, false, "Android 1.17.32");
            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotSpawnPatch());
            ReaderParameters reader = RealPc.Reader(pc, PcHookServer.WriteToTempFolder());
            using (reader.AssemblyResolver)
            using (var game = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, "Game.dll"))), reader))
            using (var spawned = ModuleDefinition.ReadModule(new MemoryStream(steam["Game.dll"]), reader))
            {
                TestEnvironment.AssertPcCorlib(game);
                AssertFingerprints(game, spawned, true, "Steam 1.17.30");
            }
        }

        /// <summary>
        /// The generated profile locks every entry but "0" and relies on <c>InitBotPlayer</c>'s <c>CheatsComponent.UnlockAllMercs</c>
        /// (<c>unlockAllMercs</c> true) to open the displayed ones: on both builds every caller of <c>CreateBotWithProfile</c> passes
        /// <c>ldc.i4.1</c> for <c>unlockAllMercs</c> and <c>unlockAllSkins</c> (the matchmaking bot and the room bot). A caller that
        /// passed false would leave a generated bot without an allowed merc (merc 0: it never spawns).
        /// </summary>
        [Fact]
        public void EveryCallerOfCreateBotWithProfileUnlocksAllMercsOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            using (var game = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
                AssertCallersUnlock(game, "Android 1.17.32");
            string pc = RealPc.Folder(output);
            if (pc == null) return;
            ReaderParameters reader = RealPc.Reader(pc, null);
            using (reader.AssemblyResolver)
            using (var game = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, "Game.dll"))), reader))
                AssertCallersUnlock(game, "Steam 1.17.30");
        }

        private void AssertCallersUnlock(ModuleDefinition game, string build)
        {
            MethodDefinition create = CreateBot(game);
            Assert.Equal("unlockAllMercs", create.Parameters[6].Name);
            Assert.Equal("unlockAllSkins", create.Parameters[7].Name);
            var callers = new List<string>();
            foreach (TypeDefinition type in game.GetTypes())
            {
                foreach (MethodDefinition method in type.Methods)
                {
                    if (!method.HasBody) continue;
                    foreach (Instruction call in method.Body.Instructions)
                    {
                        if ((call.OpCode != OpCodes.Call && call.OpCode != OpCodes.Callvirt) || !(call.Operand is MethodReference target) ||
                            target.Name != "CreateBotWithProfile" || target.Resolve() != create) continue;
                        callers.Add(type.Name + "." + method.Name);
                        Assert.Equal(OpCodes.Ldc_I4_1, call.Previous.OpCode);            // unlockAllSkins
                        Assert.Equal(OpCodes.Ldc_I4_1, call.Previous.Previous.OpCode);   // unlockAllMercs
                    }
                }
            }
            output.WriteLine(build + ": CreateBotWithProfile callers " + string.Join(", ", callers) + ", all with unlockAllMercs true");
            Assert.Equal(2, callers.Count);
        }

        // ------------------------------------------------------------------------------------------------ the IL change

        /// <summary>An instruction without its offset (and a branch's target by its text), for comparing two bodies.</summary>
        private static string Text(Instruction i)
        {
            string op = i.OpCode.Name;
            if (op.EndsWith(".s", StringComparison.Ordinal)) op = op.Substring(0, op.Length - 2);
            string operand = i.Operand is Instruction t ? t.OpCode.Name : i.Operand is MethodReference m ? m.FullName : i.Operand is FieldReference f ? f.FullName :
                             i.Operand is VariableDefinition v ? "V" + v.Index : i.Operand is Instruction[] ts ? "switch " + ts.Length : Convert.ToString(i.Operand);
            return op + " " + operand;
        }

        private static void AssertTheVerifiedChange(ModuleDefinition patched, ModuleDefinition spawnOnly)
        {
            string helperName = BotLoadoutPatch.HelperNamespace + "." + BotLoadoutPatch.HelperType;
            // CreateBotWithProfile: 'botspawn''s body with GetProfileTemplate -> McvsBotLoadout.Template and one ldarg.1 before
            // AllSignatures -> McvsBotLoadout.Fill; nothing else.
            var created = CreateBot(patched).Body.Instructions.ToList();
            var before = CreateBot(spawnOnly).Body.Instructions.ToList();
            Assert.Equal(before.Count + 1, created.Count);
            Instruction fill = created.Single(i => i.Operand is MethodReference m && m.DeclaringType.FullName == helperName && m.Name == "Fill");
            Instruction template = created.Single(i => i.Operand is MethodReference m && m.DeclaringType.FullName == helperName && m.Name == "Template");
            Assert.Equal(OpCodes.Ldarg_1, fill.Previous.OpCode);
            Assert.Equal(OpCodes.Call, fill.OpCode);
            Assert.Equal(OpCodes.Call, template.OpCode);
            var kept = created.Where(i => i != fill.Previous).ToList();
            for (int k = 0; k < before.Count; k++)
            {
                if (kept[k] == fill) Assert.Equal("call System.Void Game.CheatsComponent::AllSignatures(Gameloft.Engine.World,Game.PlayerProfileComponent)", Text(before[k]));
                else if (kept[k] == template) Assert.Equal("call Gameloft.Templates.TObject Game.MultiplayerComponent::GetProfileTemplate(Game.PlayerProfileComponent)", Text(before[k]));
                else Assert.Equal(Text(before[k]), Text(kept[k]));
            }
            Assert.Equal(CreateBot(spawnOnly).Body.ExceptionHandlers.Count, CreateBot(patched).Body.ExceptionHandlers.Count);
            // InitBotPlayer: UnlockAllMercs -> McvsBotLoadout.UnlockAll; nothing else.
            var init = InitBot(patched).Body.Instructions.ToList();
            var shipped = InitBot(spawnOnly).Body.Instructions.ToList();
            Assert.Equal(shipped.Count, init.Count);
            int changed = 0;
            for (int k = 0; k < shipped.Count; k++)
            {
                if (Text(shipped[k]) == Text(init[k])) continue;
                changed++;
                Assert.Equal("call System.Int32 Game.CheatsComponent::UnlockAllMercs(Gameloft.Engine.World,Game.PlayerProfileComponent)", Text(shipped[k]));
                Assert.Equal("UnlockAll", ((MethodReference)init[k].Operand).Name);
            }
            Assert.Equal(1, changed);
            // The helper: the latch, three forwarders into the server, three entry helpers, the accessors.
            TypeDefinition helper = patched.GetType(helperName);
            Assert.NotNull(helper);
            Assert.Equal(new[] { "hooksMissing" }, helper.Fields.Select(f => f.Name));
            Assert.Equal(new[] { "ForwardTemplate", "ForwardFill", "ForwardUnlock", "Template", "Fill", "UnlockAll" }.Concat(BotLoadoutPatch.AccessorNames),
                         helper.Methods.Select(m => m.Name));
            foreach (MethodDefinition forward in helper.Methods.Where(m => m.Name.StartsWith("Forward", StringComparison.Ordinal)))
            {
                Assert.True(forward.NoInlining);
                MethodReference target = (MethodReference)forward.Body.Instructions.Single(i => i.OpCode == OpCodes.Call).Operand;
                Assert.Equal(BotLoadoutPatch.HooksType, target.DeclaringType.FullName);
                Assert.Equal("McvsOffline.Server", target.DeclaringType.Scope.Name);
            }
            foreach (MethodDefinition m in helper.Methods.Where(m => m.Name == "Template" || m.Name == "Fill" || m.Name == "UnlockAll"))
            {
                Assert.Single(m.Body.ExceptionHandlers);
                Assert.Equal(OpCodes.Ldsfld, m.Body.Instructions.First(i => i.OpCode == OpCodes.Ldsfld || i.OpCode == OpCodes.Call).OpCode);   // the latch is read before any call
                Assert.Contains(m.Body.Instructions, i => i.OpCode == OpCodes.Stsfld && ((FieldReference)i.Operand).Name == "hooksMissing");
            }
            // The game's own calls stay in the helpers (the fallbacks).
            Assert.Contains(helper.Methods.Single(m => m.Name == "Fill").Body.Instructions, i => i.Operand is MethodReference r && r.Name == "AllSignatures");
            Assert.Contains(helper.Methods.Single(m => m.Name == "UnlockAll").Body.Instructions, i => i.Operand is MethodReference r && r.Name == "UnlockAllMercs");
            MethodDefinition templateHelper = helper.Methods.Single(m => m.Name == "Template");
            Assert.Contains(templateHelper.Body.Instructions, i => i.Operand is MethodReference r && r.Name == "FromFile");
            Assert.Contains(templateHelper.Body.Instructions, i => i.Operand is MethodReference r && r.Name == "ProfileTemplate" && r.DeclaringType.Name == BotSpawnPatch.HelperType);
            foreach (string name in BotLoadoutPatch.AccessorNames)
            {
                MethodDefinition accessor = helper.Methods.Single(m => m.Name == name);
                Assert.True(accessor.IsPublic && accessor.IsStatic);
                Assert.Empty(accessor.Body.ExceptionHandlers);
            }
        }

        [Fact]
        public void TheIlIsTheVerifiedChangeOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            var notes = new List<string>();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), notes, new BotSpawnPatch(), new BotLoadoutPatch());
            Dictionary<string, byte[]> spawn = RealGamePatchTests.PatchReal(refs, Server(), null, new BotSpawnPatch());
            foreach (string n in notes) output.WriteLine(n);
            Assert.Equal(4, notes.Count);
            Assert.Contains(notes, n => n.Contains("DefaultProfile.tx plus the player's merc entries") && n.Contains("embedded.bots.generatedProfile"));
            Assert.Contains(notes, n => n.Contains("InitBotPlayer") && n.Contains("embedded.bots.cheapUnlock"));
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"])))
            using (var spawned = ModuleDefinition.ReadModule(new MemoryStream(spawn["Game.dll"])))
                AssertTheVerifiedChange(module, spawned);

            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotSpawnPatch(), new BotLoadoutPatch());
            Dictionary<string, byte[]> steamSpawn = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotSpawnPatch());
            ReaderParameters reader = RealPc.Reader(pc, PcHookServer.WriteToTempFolder());
            using (reader.AssemblyResolver)
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(steam["Game.dll"]), reader))
            using (var spawned = ModuleDefinition.ReadModule(new MemoryStream(steamSpawn["Game.dll"]), reader))
            {
                TestEnvironment.AssertPcCorlib(module);
                AssertTheVerifiedChange(module, spawned);
            }
        }

        [Fact]
        public void APatchedGameDllNoBotspawnAndAServerWithoutAHookAreRefusedAndBothDefaultsHaveThePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> once = RealGamePatchTests.PatchReal(refs, server, null, new BotSpawnPatch(), new BotLoadoutPatch());
            string dir = TestEnvironment.NewTempDir("botloadout-repatch");
            foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            File.WriteAllBytes(Path.Combine(dir, "Game.dll"), once["Game.dll"]);
            Assert.Contains("already patched", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(dir, server, null, new BotLoadoutPatch())).Message);
            Directory.Delete(dir, true);
            // Without 'botspawn' earlier in the same run (its kept read is the fallback; the body it leaves is the one checked).
            Assert.Contains("needs patch 'botspawn'", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, server, null, new BotLoadoutPatch())).Message);
            Assert.Contains("needs patch 'botspawn'",
                            Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, server, null, new BotLoadoutPatch(), new BotSpawnPatch())).Message);
            // A server without one of the hooks.
            foreach (string hook in new[] { "object BotLoadoutTemplate(", "bool BotLoadoutFill(", "int BotLoadoutUnlock(" })
            {
                byte[] old = Server(FixtureCompiler.RepoSource("hosts", "embedded", "BotLoadoutHooks.cs").Replace("public static " + hook, "public static " + hook.Replace("(", "Old(")));
                string name = hook.Substring(hook.IndexOf(' ') + 1).TrimEnd('(');
                Assert.Contains(name, Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, old, null, new BotSpawnPatch(), new BotLoadoutPatch())).Message);
            }
            string pc = RealPc.Folder(output);
            if (pc != null)
            {
                string mixed = TestEnvironment.NewTempDir("botloadout-steam-on-android");
                foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(mixed, Path.GetFileName(f)));
                File.Copy(Path.Combine(pc, "Game.dll"), Path.Combine(mixed, "Game.dll"), true);
                Assert.Contains("of build", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(mixed, server, null, new BotLoadoutPatch())).Message);
                Directory.Delete(mixed, true);
            }

            Assert.Contains(PatchPlan.For(BuildProfile.Android1_17_32, McvsOffline.Patcher.PatcherOptions.DefaultPatches), p => p is BotLoadoutPatch);
            Assert.Contains(PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default), p => p is BotLoadoutPatch);
            Assert.Equal("botloadout", McvsOffline.Patcher.PatcherOptions.DefaultPatches.Last());
            Assert.Equal("botloadout", PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Last().Id);
            Assert.Equal(28, PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Count);
            // With every build-36 patch (all change Game.dll) after 'botspawn': all apply, in the default order.
            Dictionary<string, byte[]> all = RealGamePatchTests.PatchReal(refs, RealAdminPagePatchTests.GameBclServer(refs), null,
                new BotSpawnPatch(), new BotMercsPatch(), new BotPersonaPatch(), new BotEmotesPatch(), new BotLoadoutPatch());
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(all["Game.dll"])))
            {
                Assert.NotNull(module.GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType));
                Assert.NotNull(module.GetType(BotLoadoutPatch.HelperNamespace + "." + BotLoadoutPatch.HelperType));
            }
        }

        /// <summary>The helper's methods: three forwarders, three entry helpers and the accessors.</summary>
        private static int HelperMethods => 6 + BotLoadoutPatch.AccessorNames.Length;

        private static readonly string[] VerifiedMethods =
            { @"\]Game\.MultiplayerComponent\.CreateBotWithProfile$", @"\]Game\.MultiplayerComponent\.InitBotPlayer$", @"\]Game\.McvsBotLoadout\..*$" };

        [Fact]
        public void IlVerifyAcceptsTheChangedMethodsAndTheHelperAndTheAssemblyKeepsItsFindings()
        {
            string refs = Refs();
            if (refs == null) return;
            string tool = RealAdminPagePatchTests.IlVerifyTool();
            Assert.NotNull(tool ?? (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1" ? null : "skip"));
            if (tool == null) return;
            byte[] serverImage = RealAdminPagePatchTests.GameBclServer(refs);
            Dictionary<string, byte[]> both = RealGamePatchTests.PatchReal(refs, serverImage, null, new BotSpawnPatch(), new BotLoadoutPatch());
            Dictionary<string, byte[]> spawn = RealGamePatchTests.PatchReal(refs, serverImage, null, new BotSpawnPatch());
            string dir = TestEnvironment.NewTempDir("botloadout-ilverify");
            try
            {
                string patchedFile = Path.Combine(dir, "Game.dll"), spawnFile = Path.Combine(dir, "spawn", "Game.dll"), serverFile = Path.Combine(dir, "McvsOffline.Server.dll");
                Directory.CreateDirectory(Path.GetDirectoryName(spawnFile));
                File.WriteAllBytes(patchedFile, both["Game.dll"]);
                File.WriteAllBytes(spawnFile, spawn["Game.dll"]);
                File.WriteAllBytes(serverFile, serverImage);
                var references = Directory.GetFiles(refs, "*.dll").Where(f => Path.GetFileName(f) != "Game.dll").Concat(new[] { serverFile }).ToList();
                var arguments = VerifiedMethods.SelectMany(m => new[] { "-i", m }).Concat(new[] { "--statistics" }).ToList();
                var (exit, text) = RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, arguments);
                output.WriteLine("patched: " + text.Trim());
                Assert.True(exit == 0, "ilverify exit code " + exit + ":\n" + text);
                Assert.Contains("Methods verified: " + (HelperMethods + 2), text);
                var (spawnExit, spawnText) = RealAdminPagePatchTests.IlVerify(tool, spawnFile, references, arguments);
                output.WriteLine("with 'botspawn' alone: " + spawnText.Trim());
                Assert.True(spawnExit == 0, "ilverify exit code " + spawnExit + ":\n" + spawnText);
                Assert.Contains("Methods verified: 2", spawnText);
                List<string> before = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, spawnFile, references, new string[0]).Text);
                List<string> after = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, new string[0]).Text);
                output.WriteLine("whole assembly: " + before.Count + " findings with 'botspawn', " + after.Count + " with 'botspawn' and 'botloadout'");
                Assert.Equal(before, after);
                Assert.DoesNotContain(after, l => l.Contains("McvsBotLoadout") || l.Contains("CreateBotWithProfile") || l.Contains("InitBotPlayer"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void IlVerifyAcceptsTheChangedMethodsAndTheHelperOnPc()
        {
            if (Refs() == null) return;
            string pc = RealPc.Folder(output);
            if (pc == null) return;
            string tool = RealAdminPagePatchTests.IlVerifyTool();
            if (tool == null)
            {
                Assert.False(TestEnvironment.RequirePc || Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1",
                             "ilverify was not found (MCVS_ILVERIFY or ~/.dotnet/tools/ilverify)");
                output.WriteLine("ilverify not found: skipped");
                return;
            }
            byte[] server = PcHookServer.Compile();
            Dictionary<string, byte[]> both = RealPc.Patch(pc, server, null, BuildProfile.PcSteam6372049, new BotSpawnPatch(), new BotLoadoutPatch());
            Dictionary<string, byte[]> spawn = RealPc.Patch(pc, server, null, BuildProfile.PcSteam6372049, new BotSpawnPatch());
            string dir = TestEnvironment.NewTempDir("pc-botloadout-ilverify");
            try
            {
                string patchedFile = Path.Combine(dir, "Game.dll"), spawnFile = Path.Combine(dir, "spawn", "Game.dll"), serverFile = Path.Combine(dir, "McvsOffline.Server.dll");
                Directory.CreateDirectory(Path.GetDirectoryName(spawnFile));
                File.WriteAllBytes(patchedFile, both["Game.dll"]);
                File.WriteAllBytes(spawnFile, spawn["Game.dll"]);
                File.WriteAllBytes(serverFile, server);
                string[] net452 = { "mscorlib", "System", "System.Core", "System.Net.Http", "System.Xml", "System.Xml.Linq", "System.IO.Compression",
                                    "System.Windows.Forms", "System.Drawing", "System.Runtime.Serialization", "System.Data", "System.Numerics" };
                var references = net452.Select(n => Path.Combine(TestEnvironment.Net452Refs, n + ".dll"))
                    .Concat(RealPc.ManagedAssemblies(pc).Where(f => Path.GetFileName(f) != "Game.dll"))
                    .Concat(new[] { serverFile }).ToList();
                var system = new[] { "--system-module", "mscorlib" };
                var arguments = system.Concat(VerifiedMethods.SelectMany(m => new[] { "-i", m })).Concat(new[] { "--statistics" }).ToList();
                var run = RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, arguments);
                output.WriteLine("patched: " + run.Text.Trim());
                Assert.True(run.Exit == 0, "ilverify exit code " + run.Exit + ":\n" + run.Text);
                Assert.Contains("Methods verified: " + (HelperMethods + 2), run.Text);
                List<string> before = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, spawnFile, references, system).Text);
                List<string> after = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, system).Text);
                output.WriteLine("whole assembly: " + before.Count + " findings with 'botspawn', " + after.Count + " with 'botspawn' and 'botloadout'");
                Assert.Equal(before, after);
                Assert.DoesNotContain(after, l => l.Contains("McvsBotLoadout") || l.Contains("CreateBotWithProfile") || l.Contains("InitBotPlayer"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        // ------------------------------------------------------------------------------------------------ execution

        /// <summary>The innermost exception's stack trace, for "the game's call ran" (it throws on null arguments).</summary>
        private static string Inner(Exception ex)
        {
            while (ex.InnerException != null) ex = ex.InnerException;
            return ex.GetType().Name + ": " + ex.StackTrace;
        }

        /// <summary>
        /// Without a room (the host's answer outside a CloseRoom loop) and without the server DLL (the latch), each helper takes the
        /// game's (build 35's) path: Fill calls <c>AllSignatures</c>, UnlockAll calls <c>UnlockAllMercs</c>, Template reads the profile
        /// section (the game's calls throw on the null arguments given here, which shows they ran).
        /// </summary>
        [Fact]
        public void WithoutARoomOrWithoutTheServerTheHelpersRunTheGamesCalls()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), null, new BotSpawnPatch(), new BotLoadoutPatch());
            BotLoadoutHooks.Reset();
            try
            {
                foreach (bool withServer in new[] { true, false })
                {
                    using (var game = new GameContext(refs, patched, withServer ? Server() : null))
                    {
                        Type helper = game.Get("Game").GetType(BotLoadoutPatch.HelperNamespace + "." + BotLoadoutPatch.HelperType, true);
                        FieldInfo missing = helper.GetField("hooksMissing", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo fill = helper.GetMethod("Fill", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo unlock = helper.GetMethod("UnlockAll", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo template = helper.GetMethod("Template", BindingFlags.Static | BindingFlags.NonPublic);
                        string fillTrace = Inner(Assert.ThrowsAny<Exception>(() => fill.Invoke(null, new object[] { null, null, null })));
                        Assert.Contains("AllSignatures", fillTrace);
                        string unlockTrace = Inner(Assert.ThrowsAny<Exception>(() => unlock.Invoke(null, new object[] { null, null })));
                        Assert.Contains("UnlockAllMercs", unlockTrace);
                        object profile = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(game.Get("Game").GetType("Game.PlayerProfileComponent", true));
                        string templateTrace = Inner(Assert.ThrowsAny<Exception>(() => template.Invoke(null, new object[] { null, profile })));
                        Assert.True(templateTrace.Contains("GameProfileSection") || templateTrace.Contains("ProfileTemplate"), templateTrace);
                        Assert.Equal(!withServer, (bool)missing.GetValue(null));
                        output.WriteLine((withServer ? "with" : "without") + " the server DLL: the game's calls ran; hooksMissing " + missing.GetValue(null));
                    }
                }
            }
            finally
            {
                BotLoadoutHooks.Reset();
            }
        }

        // ------------------------------------------------------------------------------------------------ the reflection contract

        public static TheoryData<string> Platforms() => RealBotPersonaPatchTests.Platforms();

        private Dictionary<string, byte[]> Patched(string platform, string dir)
        {
            return platform == "pc"
                ? RealPc.Patch(dir, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotSpawnPatch(), new BotLoadoutPatch())
                : RealGamePatchTests.PatchReal(dir, Server(), null, new BotSpawnPatch(), new BotLoadoutPatch());
        }

        /// <summary>
        /// The host and the patch name the same accessors; on both builds' real Game.dll every accessor binds (as at the first call on the
        /// device), the three members set by reflection exist (the profile's protected <c>Xp</c> setter, its <c>mercs</c> field, the
        /// gears' <c>GearInventory</c> setter), the components the per-room check requires are the game's types, and a wrong object is
        /// an InvalidCastException.
        /// </summary>
        [Theory]
        [MemberData(nameof(Platforms))]
        public void EveryMemberTheHostReadsResolvesInTheRealAssemblies(string platform)
        {
            Assert.Equal(BotLoadoutPatch.AccessorNames, BotLoadoutHooks.AccessorNames);
            Assert.Equal(BotLoadoutPatch.HelperNamespace + "." + BotLoadoutPatch.HelperType, BotLoadoutHooks.AccessorType);
            string dir = platform == "pc" ? RealPc.Folder(output) : Refs();
            if (dir == null) return;
            using (var game = new GameContext(dir, Patched(platform, dir), null))
            {
                Func<string, Type> resolve = BotLoadoutHooks.RuntimeResolver(game.Get("Game"));
                var problems = new List<string>();
                BotLoadoutHooks.Bindings b = BotLoadoutHooks.Bindings.Create(resolve, problems);
                foreach (string p in problems) output.WriteLine(platform + ": " + p);
                Assert.Empty(problems);
                Assert.NotNull(b);
                Assert.NotNull(b.SetXp);
                Assert.NotNull(b.NewMercsList);
                Assert.NotNull(b.NewInventory);
                foreach (FieldInfo f in typeof(BotLoadoutHooks.Bindings).GetFields()) Assert.True(f.GetValue(b) != null, f.Name + " not bound");
                Assert.Throws<InvalidCastException>(() => b.EntryId(new object()));
                Assert.Throws<InvalidCastException>(() => b.Mercs(new object()));
                Assert.Throws<InvalidCastException>(() => b.SlotGear(new object(), null));
                foreach (string component in BotLoadoutHooks.RequiredComponents) Assert.NotNull(resolve("Game." + component));
                Type profile = resolve("Game.PlayerProfileComponent");
                Assert.Equal(typeof(List<>).MakeGenericType(resolve("Game.Merc+ShortDef")), profile.GetField("mercs", BindingFlags.Instance | BindingFlags.NonPublic).FieldType);
                Assert.False(profile.GetProperty("Xp").GetSetMethod(true).IsPublic);   // why Xp is set by reflection
                output.WriteLine(platform + ": " + BotLoadoutPatch.AccessorNames.Length + " accessors bound, the reflection members found");
            }
        }

        // ------------------------------------------------------------------------------------------------ the equivalence on real objects

        private static void Set(object target, string name, object value)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null)
                {
                    p.SetValue(target, value is int i && p.PropertyType.IsEnum ? Enum.ToObject(p.PropertyType, i) : value);
                    return;
                }
            }
            throw new InvalidOperationException(target.GetType().Name + "." + name);
        }

        private static object Get(object target, string name)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (p != null) return p.GetValue(target);
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(target);
            }
            throw new InvalidOperationException(target.GetType().Name + "." + name);
        }

        private static IEnumerable<FieldInfo> Fields(Type t)
        {
            for (; t != null && t != typeof(object); t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) yield return f;
        }

        private static string Clean(string field)
        {
            int open = field.IndexOf('<'), close = field.IndexOf('>');
            return open == 0 && close > 0 ? field.Substring(1, close - 1) : field;
        }

        /// <summary>
        /// Every field of <paramref name="a"/> and <paramref name="b"/> equal, recursively (lists and dictionaries by their items; event
        /// delegates left out; the names in <paramref name="skip"/> left out at the top level); with <paramref name="distinct"/>, no
        /// object (other than a string or a boxed value) is the same object in both.
        /// </summary>
        private static void Compare(object a, object b, string path, ISet<string> skip, bool distinct, List<string> diffs, int depth = 0)
        {
            if (a == null || b == null)
            {
                if (a != null || b != null) diffs.Add(path + ": " + (a ?? "null") + " vs " + (b ?? "null"));
                return;
            }
            Type t = a.GetType();
            if (t != b.GetType())
            {
                diffs.Add(path + ": " + t.Name + " vs " + b.GetType().Name);
                return;
            }
            if (t.IsPrimitive || t.IsEnum || a is string || a is decimal)
            {
                if (!a.Equals(b)) diffs.Add(path + ": " + a + " vs " + b);
                return;
            }
            if (distinct && !t.IsValueType && ReferenceEquals(a, b)) diffs.Add(path + ": the same object");
            if (depth > 8) return;
            if (a is IDictionary da)
            {
                var db = (IDictionary)b;
                if (da.Count != db.Count) diffs.Add(path + ": " + da.Count + " vs " + db.Count + " entries");
                foreach (DictionaryEntry e in da)
                {
                    if (!db.Contains(e.Key)) diffs.Add(path + "[" + e.Key + "] missing");
                    else Compare(e.Value, db[e.Key], path + "[" + e.Key + "]", null, distinct, diffs, depth + 1);
                }
                return;
            }
            if (a is IList la)
            {
                var lb = (IList)b;
                if (la.Count != lb.Count) diffs.Add(path + ": " + la.Count + " vs " + lb.Count + " items");
                for (int k = 0; k < Math.Min(la.Count, lb.Count); k++) Compare(la[k], lb[k], path + "[" + k + "]", null, distinct, diffs, depth + 1);
                return;
            }
            foreach (FieldInfo f in Fields(t))
            {
                if (typeof(Delegate).IsAssignableFrom(f.FieldType)) continue;
                string name = Clean(f.Name);
                if (skip != null && (skip.Contains(name) || skip.Contains(f.Name))) continue;
                Compare(f.GetValue(a), f.GetValue(b), path + "." + name, null, distinct, diffs, depth + 1);
            }
        }

        /// <summary>The merc entry fields the fill changes on purpose (each checked on its own).</summary>
        private static readonly HashSet<string> Edited = new HashSet<string>(StringComparer.Ordinal)
        {
            "Locked", "AutoclaimMasteryLevel", "MasteryToClaim", "NewSkins", "NewWeapons", "NewAccessories", "NewCamos", "NewMods", "WeaponsFragments", "Weapons",
        };

        /// <summary>The player's live objects: three merc entries (one with id "0", one locked), and three gears in the inventory (two used by slots).</summary>
        private static (IList entries, IDictionary inventory) PlayerObjects(Func<string, Type> resolve)
        {
            Type shortDef = resolve("Game.Merc+ShortDef"), modData = resolve("Game.ModData"), gearData = resolve("Game.GearData");
            PropertyInfo inventoryProperty = resolve("Game.GearsComponent").GetProperty("GearInventory");
            var inventory = (IDictionary)Activator.CreateInstance(inventoryProperty.PropertyType);
            var entries = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(shortDef));
            for (int g = 11; g <= 13; g++)
            {
                object gear = Activator.CreateInstance(gearData);
                Set(gear, "Tier", g - 9);
                Set(gear, "Level", g - 6);
                Set(gear, "FailedUpgradeCount", 1);
                Set(gear, "NextSubstat", 4);
                Set(gear, "NextSubstatValue", 0.375f);
                Set(gear, "Stats", new List<int> { 2, 6 });
                Set(gear, "Slt", g - 10);
                var sub = (IDictionary)Activator.CreateInstance(gearData.GetProperty("Sub", BindingFlags.Instance | BindingFlags.NonPublic).PropertyType);
                sub.Add(1, 0.5f + g);
                sub.Add(3, -0.25f);
                Set(gear, "Sub", sub);
                Set(gear, "IsEquipped", g != 13);
                inventory.Add(g, gear);
            }
            foreach (string id in new[] { "3", "0", "5" })
            {
                object e = Activator.CreateInstance(shortDef);
                Set(e, "Id", id);
                Set(e, "Level", id == "3" ? 12 : 1);
                Set(e, "Xp", id == "3" ? 3456 : 0);
                Set(e, "Fatigue", 2);
                Set(e, "Locked", id == "5");
                Set(e, "IsNew", false);
                Set(e, "UpgradeSeen", false);
                Set(e, "AutoclaimMasteryLevel", 7);
                ((IList)Get(e, "MasteryToClaim")).Add(5);
                Set(e, "Skins", new List<string> { "1", "4", "7" });
                Set(e, "EquippedSkin", "4");
                Set(e, "NewSkins", new List<string> { "7" });
                Set(e, "Weapons", new List<string> { id + "1", id + "2", id + "1" });
                Set(e, "EquippedWeapon", id + "2");
                ((IDictionary)Get(e, "WeaponsFragments")).Add(id + "3", 4);
                Set(e, "Accessories", new List<string> { "a1", "a2" });
                Set(e, "EquippedAccessories", new List<string> { "a2" });
                Set(e, "Camos", new List<string> { "1", "9", "12" });
                Set(e, "EquippedCamo", "9");
                var mods = (IList)Get(e, "Mods");
                foreach (string m in new[] { "m1", "m2" })
                {
                    object mod = Activator.CreateInstance(modData, m);
                    Set(mod, "Locked", m == "m2");
                    mods.Add(mod);
                }
                var slots = (IList)Get(e, "GearSlots");
                MethodInfo setGear = slots[0].GetType().GetMethod("SetGearIdInSlot");
                if (id == "3")
                {
                    setGear.Invoke(slots[0], new object[] { 11, false, null });
                    setGear.Invoke(slots[2], new object[] { 12, false, null });
                    Set(slots[0], "Locked", false);
                    Set(slots[2], "Locked", false);
                }
                if (id == "5") setGear.Invoke(slots[1], new object[] { 12, false, null });
                entries.Add(e);
            }
            return (entries, inventory);
        }

        /// <summary>
        /// The summary and the fill on real game objects with the real converter: every field of every new merc entry equals the same
        /// entry written as text and read back with the real template reader (what build 35's copy of the profile text gives) and the
        /// player's live entry, except the fields the fill changes on purpose (each checked: locked other than "0", no autoclaim, no
        /// mastery to claim, no New* items or fragments, the weapons without repeats); every gear a slot uses equals the player's, in
        /// every field (the protected stats and sub-stats included); no list, entry, mod, slot, gear or dictionary is shared with the
        /// player's objects or between two bots. With variety on, the skin and camo come from the entry's own owned lists, and only
        /// with weapon variety the weapon.
        /// </summary>
        [Theory]
        [MemberData(nameof(Platforms))]
        public void TheGeneratedEntriesAndGearsEqualTheCopiedOnesAndShareNothing(string platform)
        {
            string dir = platform == "pc" ? RealPc.Folder(output) : Refs();
            if (dir == null) return;
            BotLoadoutHooks.Reset();
            try
            {
                using (var game = new GameContext(dir, Patched(platform, dir), null))
                {
                    Func<string, Type> resolve = BotLoadoutHooks.RuntimeResolver(game.Get("Game"));
                    var problems = new List<string>();
                    BotLoadoutHooks.Bindings b = BotLoadoutHooks.Bindings.Create(resolve, problems);
                    Assert.Empty(problems);
                    var (entries, inventory) = PlayerObjects(resolve);

                    // The summary: one tree per entry, one per gear a slot uses (11 and 12; 13 is in no slot).
                    BotLoadoutHooks.Summary summary = BotLoadoutHooks.Snapshot(b, null, entries, inventory);
                    Assert.Equal(3, summary.Entries.Count);
                    Assert.Equal(new[] { 11, 12 }, summary.Gears.Select(g => g.Key));

                    // Build 35's path for the same entries: the converter's tree as text, read back by the real template reader.
                    var reader = new RealTemplatesPatchTests.Reader(game);
                    Type tobject = resolve("Gameloft.Templates.TObject");
                    MethodInfo toText = tobject.GetMethod("ToString", new[] { typeof(string) });
                    var copied = new List<object>();
                    foreach (object e in entries)
                    {
                        string text = (string)toText.Invoke(b.Snapshot(e, null), new object[] { "j" });
                        copied.Add(b.Instantiate(reader.Read(text), e.GetType(), null));
                    }

                    BotLoadoutHooks.ConfigureBotLoadout(true, false, false, true);   // no variety: every other field must be equal
                    var room = new BotLoadoutHooks.Room();
                    BotLoadoutHooks.Prepared first = BotLoadoutHooks.Prepare(b, summary, null, room);
                    BotLoadoutHooks.Prepared second = BotLoadoutHooks.Prepare(b, summary, null, room);
                    Assert.Equal(3, first.Entries.Count);
                    Assert.Equal(6, room.Entries);
                    for (int k = 0; k < entries.Count; k++)
                    {
                        object ours = first.Entries[k], player = entries[k];
                        string id = b.EntryId(ours);
                        var diffs = new List<string>();
                        Compare(copied[k], ours, "copied vs generated " + id, Edited, false, diffs);
                        Compare(player, ours, "player vs generated " + id, Edited, true, diffs);
                        Compare(first.Entries[k], second.Entries[k], "bot 1 vs bot 2 " + id, null, true, diffs);
                        foreach (string d in diffs) output.WriteLine(platform + ": " + d);
                        Assert.Empty(diffs);
                        // The fields the fill changes on purpose.
                        Assert.Equal(id != "0", b.Locked(ours));
                        Assert.Equal(id == "5", b.Locked(player));
                        Assert.Equal(0, (int)Get(ours, "AutoclaimMasteryLevel"));
                        Assert.Empty((IList)Get(ours, "MasteryToClaim"));
                        Assert.Empty((IList)Get(ours, "NewSkins"));
                        Assert.Empty((IDictionary)Get(ours, "WeaponsFragments"));
                        Assert.Equal(new[] { id + "1", id + "2" }, (List<string>)Get(ours, "Weapons"));
                        Assert.Equal(new[] { id + "1", id + "2", id + "1" }, (List<string>)Get(player, "Weapons"));   // the player's untouched
                        Assert.Equal(7, (int)Get(player, "AutoclaimMasteryLevel"));
                        Assert.Equal((int)Get(player, "Level"), (int)Get(ours, "Level"));
                        Assert.Equal((int)Get(player, "Xp"), (int)Get(ours, "Xp"));
                        Assert.True(first.WeaponOwned[id]);
                        // The slots point at the same gear ids.
                        var ourSlots = (IList)b.GearSlots(ours);
                        var playerSlots = (IList)b.GearSlots(player);
                        for (int s = 0; s < playerSlots.Count; s++) Assert.Equal(b.SlotGear(playerSlots[s], inventory), b.SlotGear(ourSlots[s], inventory));
                    }
                    Assert.Equal(2, first.Gears.Count);
                    foreach (KeyValuePair<int, object> g in first.Gears)
                    {
                        var diffs = new List<string>();
                        Compare(inventory[g.Key], g.Value, "player vs generated gear " + g.Key, null, true, diffs);
                        Compare(g.Value, second.Gears.Single(x => x.Key == g.Key).Value, "bot 1 vs bot 2 gear " + g.Key, null, true, diffs);
                        foreach (string d in diffs) output.WriteLine(platform + ": " + d);
                        Assert.Empty(diffs);
                        Assert.Equal(Get(inventory[g.Key], "SubStats").GetType(), Get(g.Value, "SubStats").GetType());
                        Assert.Equal(2, ((IDictionary)Get(g.Value, "SubStats")).Count);
                    }

                    // Variety: from the entry's own owned lists (the last one here), the weapon only with weapon variety.
                    BotLoadoutHooks.Draw = n => n - 1;
                    BotLoadoutHooks.ConfigureBotLoadout(true, true, false, true);
                    BotLoadoutHooks.Prepared varied = BotLoadoutHooks.Prepare(b, summary, null, null);
                    foreach (object e in varied.Entries)
                    {
                        Assert.Equal("7", b.EquippedSkin(e));
                        Assert.Equal("12", b.EquippedCamo(e));
                        Assert.Equal(b.EntryId(e) + "2", b.EquippedWeapon(e));
                    }
                    Assert.Equal(3, varied.SkinsChanged);
                    Assert.Equal(3, varied.CamosChanged);
                    Assert.Equal(0, varied.WeaponsChanged);
                    BotLoadoutHooks.Draw = n => 0;
                    BotLoadoutHooks.ConfigureBotLoadout(true, true, true, true);
                    varied = BotLoadoutHooks.Prepare(b, summary, null, null);
                    foreach (object e in varied.Entries) Assert.Equal(b.EntryId(e) + "1", b.EquippedWeapon(e));
                    Assert.Equal(3, varied.WeaponsChanged);
                    output.WriteLine(platform + ": 3 entries and 2 gears equal to the copied ones field for field, nothing shared");
                }
            }
            finally
            {
                BotLoadoutHooks.Reset();
            }
        }
    }
}
