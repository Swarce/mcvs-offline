using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    /// Patch 'botpersona' (build 36 part 2) on the player's REAL Game.dll: the fingerprints of the four changed methods on Android
    /// 1.17.32 and Steam 1.17.30, the exact IL change (only the helper calls and their arguments, the rest as shipped), the refusals
    /// (an already patched Game.dll, a server without a hook, the Steam file on Android), both default sets, ILVerify on both builds
    /// (the four methods verify before and after, the whole assembly keeps its shipped findings), the helpers executed on net8 with
    /// the real <c>McvsOffline.BotPersonaHooks</c> and without the server DLL (the <c>hooksMissing</c> latch), and the reflection
    /// contract: every accessor binds on both builds, the enum values the host writes are the game's (the behaviour mapping of
    /// <c>BlackBoardComponent.SetBehavior</c>, never Undefined), and the capture handler subscribes and unsubscribes.
    /// Skipped without the game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1 (Steam: MCVS_REQUIRE_PC=1).
    /// </summary>
    [Collection("GameHooks")]
    public class RealBotPersonaPatchTests
    {
        private readonly ITestOutputHelper output;

        public RealBotPersonaPatchTests(ITestOutputHelper output)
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

        private static byte[] Server()
        {
            return FixtureCompiler.Compile("McvsOffline.Server", FixtureCompiler.RepoSource("hosts", "embedded", "BotPersonaHooks.cs"));
        }

        private static MethodDefinition ApplyRow(ModuleDefinition game) => game.GetType(BotPersonaPatch.BlackBoardType).Methods.Single(m => m.Name == "ApplyBotDifficulty");

        private static MethodDefinition LoadExcel(ModuleDefinition game) => game.GetType(BotPersonaPatch.BlackBoardType).Methods.Single(m => m.Name == "LoadExcel");

        private static MethodDefinition OnRespawn(ModuleDefinition game) => game.GetType(BotPersonaPatch.BlackBoardType).Methods.Single(m => m.Name == "OnRespawn");

        private static MethodDefinition OnUpdate(ModuleDefinition game) => game.GetType(BotPersonaPatch.RootType).Methods.Single(m => m.Name == "OnUpdate" && !m.HasParameters);

        private void AssertFingerprints(ModuleDefinition game, bool pc, string build)
        {
            string row = IlPatch.Fingerprint(ApplyRow(game)), excel = IlPatch.Fingerprint(LoadExcel(game)), respawn = IlPatch.Fingerprint(OnRespawn(game)),
                   update = IlPatch.Fingerprint(OnUpdate(game));
            output.WriteLine(build + ": ApplyBotDifficulty " + row + ", LoadExcel " + excel + ", OnRespawn " + respawn + ", BT_Root.OnUpdate " + update);
            Assert.Equal(pc ? BotPersonaPatch.PcApplyDifficultyFingerprint : BotPersonaPatch.ApplyDifficultyFingerprint, row);
            Assert.Equal(pc ? BotPersonaPatch.PcLoadExcelFingerprint : BotPersonaPatch.LoadExcelFingerprint, excel);
            Assert.Equal(pc ? BotPersonaPatch.PcOnRespawnFingerprint : BotPersonaPatch.OnRespawnFingerprint, respawn);
            Assert.Equal(pc ? BotPersonaPatch.PcOnUpdateFingerprint : BotPersonaPatch.OnUpdateFingerprint, update);
        }

        [Fact]
        public void TheSitesHaveTheVerifiedFingerprintsOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            using (var game = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
                AssertFingerprints(game, false, "Android 1.17.32");
            string pc = RealPc.Folder(output);
            if (pc == null) return;
            ReaderParameters reader = RealPc.Reader(pc, null);
            using (reader.AssemblyResolver)
            using (var game = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, "Game.dll"))), reader))
            {
                TestEnvironment.AssertPcCorlib(game);
                AssertFingerprints(game, true, "Steam 1.17.30");
            }
        }

        // ------------------------------------------------------------------------------------------------ the IL change

        private static bool IsHelperCall(Instruction i, string name = null)
        {
            return i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.DeclaringType.Name == BotPersonaPatch.HelperType && (name == null || m.Name == name);
        }

        /// <summary>The instructions the patch inserted: each helper call and the argument loads before it.</summary>
        private static HashSet<Instruction> Inserted(MethodDefinition method)
        {
            var set = new HashSet<Instruction>();
            foreach (Instruction call in method.Body.Instructions.Where(i => IsHelperCall(i)))
            {
                int args = ((MethodReference)call.Operand).Parameters.Count;
                set.Add(call);
                Instruction p = call.Previous;
                for (int k = 0; k < args; k++, p = p.Previous) set.Add(p);
            }
            return set;
        }

        private static string Name(Instruction i)
        {
            string n = i.OpCode.Name;
            return n.EndsWith(".s", StringComparison.Ordinal) ? n.Substring(0, n.Length - 2) : n;
        }

        private static string Operand(Instruction i, HashSet<Instruction> inserted)
        {
            if (i.Operand is Instruction target)
            {
                Instruction t = target;
                while (inserted.Contains(t)) t = t.Next;   // a branch to a hook's first instruction reads as a branch to what it guards
                return Name(t) + (t.Operand is MethodReference r ? " " + r.FullName : "");
            }
            return i.Operand is MethodReference mr ? mr.FullName : i.Operand is FieldReference f ? f.FullName : i.Operand is VariableDefinition v ? "V" + v.Index :
                   i.Operand is Instruction[] targets ? "switch " + targets.Length : Convert.ToString(i.Operand, System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The patched body is the shipped one plus, exactly, <paramref name="entry"/> (a helper call as the first instructions, or
        /// null) and <paramref name="atRet"/> before each ret (or null), with the expected argument loads.
        /// </summary>
        private static void AssertSites(MethodDefinition patched, MethodDefinition shipped, string[] entry, string[] atRet)
        {
            HashSet<Instruction> inserted = Inserted(patched);
            var code = patched.Body.Instructions;
            int rets = shipped.Body.Instructions.Count(i => i.OpCode == OpCodes.Ret);
            int expected = (entry == null ? 0 : entry.Length) + (atRet == null ? 0 : atRet.Length * rets);
            Assert.Equal(expected, inserted.Count);
            if (entry != null)
            {
                Assert.Equal(entry, code.Take(entry.Length).Select(i => i.OpCode.Name + (i.Operand is MethodReference m ? " " + m.Name : "")));
                Assert.DoesNotContain(code, i => i.Operand == code[0] || (i.Operand is Instruction[] t && t.Contains(code[0])));
            }
            if (atRet != null)
            {
                foreach (Instruction ret in code.Where(i => i.OpCode == OpCodes.Ret))
                {
                    var before = new List<Instruction>();
                    Instruction p = ret.Previous;
                    for (int k = 0; k < atRet.Length; k++, p = p.Previous) before.Insert(0, p);
                    Assert.Equal(atRet, before.Select(i => i.OpCode.Name + (i.Operand is MethodReference m ? " " + m.Name : "")));
                    Assert.DoesNotContain(code, i => i.Operand == ret);   // nothing branches past the hook to the ret
                }
            }
            var kept = code.Where(i => !inserted.Contains(i)).ToList();
            Assert.Equal(shipped.Body.Instructions.Select(i => Name(i) + " " + Operand(i, new HashSet<Instruction>())), kept.Select(i => Name(i) + " " + Operand(i, inserted)));
            Assert.Equal(shipped.Body.ExceptionHandlers.Count, patched.Body.ExceptionHandlers.Count);
            Assert.Equal(shipped.Body.Variables.Select(v => v.VariableType.FullName), patched.Body.Variables.Select(v => v.VariableType.FullName));
        }

        private static void AssertTheVerifiedChange(ModuleDefinition patched, ModuleDefinition original)
        {
            AssertSites(ApplyRow(patched), ApplyRow(original), new[] { "ldarg.0", "ldc.i4.1", "call Before" }, new[] { "ldarg.0", "ldc.i4.1", "ldarg.1", "call After" });
            AssertSites(LoadExcel(patched), LoadExcel(original), new[] { "ldarg.0", "ldc.i4.2", "call Before" }, new[] { "ldarg.0", "ldc.i4.2", "ldc.i4.0", "call After" });
            AssertSites(OnRespawn(patched), OnRespawn(original), null, new[] { "ldarg.0", "ldc.i4.3", "ldc.i4.0", "call After" });
            AssertSites(OnUpdate(patched), OnUpdate(original), new[] { "ldarg.0", "call Tick" }, null);
            Assert.Equal(5, ApplyRow(patched).Body.Instructions.Count(i => IsHelperCall(i, "After")));
            TypeDefinition helper = patched.GetType(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType);
            Assert.NotNull(helper);
            Assert.Equal(new[] { "hooksMissing" }, helper.Fields.Select(f => f.Name));
            Assert.Equal(new[] { "ForwardBefore", "ForwardAfter", "ForwardTick", "ForwardCaptured", "Before", "After", "Tick", "OnZoneCaptured" }
                             .Concat(BotPersonaPatch.AccessorNames), helper.Methods.Select(m => m.Name));
            foreach (string name in BotPersonaPatch.AccessorNames)
            {
                MethodDefinition accessor = helper.Methods.Single(m => m.Name == name);
                Assert.True(accessor.IsPublic && accessor.IsStatic, name);
                Assert.Equal("System.Object", accessor.Parameters[0].ParameterType.FullName);
                Assert.Equal(OpCodes.Castclass, accessor.Body.Instructions[1].OpCode);
                Assert.Empty(accessor.Body.ExceptionHandlers);
            }
            foreach (MethodDefinition forward in helper.Methods.Where(m => m.Name.StartsWith("Forward", StringComparison.Ordinal)))
            {
                Assert.True(forward.NoInlining);
                MethodReference target = (MethodReference)forward.Body.Instructions.Single(i => i.OpCode == OpCodes.Call).Operand;
                Assert.Equal(BotPersonaPatch.HooksType, target.DeclaringType.FullName);
                Assert.Equal("McvsOffline.Server", target.DeclaringType.Scope.Name);
            }
            foreach (MethodDefinition m in helper.Methods.Where(m => m.Name == "Before" || m.Name == "After" || m.Name == "Tick" || m.Name == "OnZoneCaptured"))
            {
                Assert.Single(m.Body.ExceptionHandlers);
                Assert.Equal(OpCodes.Ldsfld, m.Body.Instructions[0].OpCode);   // the latch is read first
                Assert.Contains(m.Body.Instructions, i => i.OpCode == OpCodes.Stsfld && ((FieldReference)i.Operand).Name == "hooksMissing");
            }
            MethodDefinition handler = helper.Methods.Single(m => m.Name == "OnZoneCaptured");
            Assert.Equal("Game.ZoneCapturedEventArgs", handler.Parameters[1].ParameterType.FullName);
            Assert.Contains(helper.Methods.Single(m => m.Name == "HookCaptures").Body.Instructions, i => i.OpCode == OpCodes.Ldftn && i.Operand == handler);
        }

        [Fact]
        public void TheIlIsTheVerifiedChangeOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            var notes = new List<string>();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), notes, new BotPersonaPatch());
            foreach (string n in notes) output.WriteLine(n);
            Assert.Equal(new[] { "Game.dll" }, patched.Keys);
            Assert.Equal(4, notes.Count);
            Assert.Contains(notes, n => n.Contains("ApplyBotDifficulty") && n.Contains("nothing compounds") && n.Contains("embedded.bots.personalities"));
            Assert.Contains(notes, n => n.Contains("LoadExcel") && n.Contains("table refresh"));
            Assert.Contains(notes, n => n.Contains("OnRespawn") && n.Contains("respawn"));
            Assert.Contains(notes, n => n.Contains("OnUpdate") && n.Contains("off the GS World"));
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"])))
            using (var original = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
                AssertTheVerifiedChange(module, original);

            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotPersonaPatch());
            ReaderParameters reader = RealPc.Reader(pc, PcHookServer.WriteToTempFolder());
            using (reader.AssemblyResolver)
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(steam["Game.dll"]), reader))
            using (var original = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, "Game.dll"))), reader))
            {
                TestEnvironment.AssertPcCorlib(module);
                AssertTheVerifiedChange(module, original);
            }
        }

        [Fact]
        public void APatchedGameDllAndAServerWithoutAHookAreRefusedAndBothDefaultsHaveThePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> once = RealGamePatchTests.PatchReal(refs, server, null, new BotPersonaPatch());
            string dir = TestEnvironment.NewTempDir("botpersona-repatch");
            foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            File.WriteAllBytes(Path.Combine(dir, "Game.dll"), once["Game.dll"]);
            Assert.Contains("already patched", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(dir, server, null, new BotPersonaPatch())).Message);
            Directory.Delete(dir, true);
            foreach (string hook in new[] { "void BotPersonaBefore(", "void BotPersonaAfter(", "void BotPersonaTick(", "void BotPersonaCaptured(" })
            {
                byte[] old = FixtureCompiler.Compile("McvsOffline.Server",
                    FixtureCompiler.RepoSource("hosts", "embedded", "BotPersonaHooks.cs").Replace("public static " + hook, "public static " + hook.Replace("(", "Old(")));
                string name = hook.Substring(hook.IndexOf(' ') + 1).TrimEnd('(');
                Assert.Contains(name, Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, old, null, new BotPersonaPatch())).Message);
            }
            string pc = RealPc.Folder(output);
            if (pc != null)
            {
                string mixed = TestEnvironment.NewTempDir("botpersona-steam-on-android");
                foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(mixed, Path.GetFileName(f)));
                File.Copy(Path.Combine(pc, "Game.dll"), Path.Combine(mixed, "Game.dll"), true);
                Assert.Contains("of build", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(mixed, server, null, new BotPersonaPatch())).Message);
                Directory.Delete(mixed, true);
            }

            Assert.Contains(PatchPlan.For(BuildProfile.Android1_17_32, McvsOffline.Patcher.PatcherOptions.DefaultPatches), p => p is BotPersonaPatch);
            Assert.Contains(PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default), p => p is BotPersonaPatch);
            // Build 36 part 3: 'botemotes' (which needs it) follows it in both default sets.
            Assert.Equal(new[] { "botpersona", "botemotes", "botloadout" }, McvsOffline.Patcher.PatcherOptions.DefaultPatches.Skip(McvsOffline.Patcher.PatcherOptions.DefaultPatches.Length - 3));
            Assert.Equal(new[] { "botpersona", "botemotes", "botloadout" }, PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Select(p => p.Id).Reverse().Take(3).Reverse());
            Assert.Equal(28, PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Count);
            // With 'botmercs' (both change Game.dll; different methods): both apply, in the default order.
            Dictionary<string, byte[]> both = RealGamePatchTests.PatchReal(refs, RealAdminPagePatchTests.GameBclServer(refs), null, new BotMercsPatch(), new BotPersonaPatch());
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(both["Game.dll"])))
            {
                Assert.NotNull(module.GetType(BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType));
                Assert.NotNull(module.GetType(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType));
            }
        }

        /// <summary>The four changed methods, plus the helper's 8 methods and its accessors (verified on the patched file only).</summary>
        private const int ChangedMethods = 4;

        [Fact]
        public void IlVerifyAcceptsThePatchedMethods()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.NotNull(RealAdminPagePatchTests.IlVerifyTool() ?? (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1" ? null : "skip"));
            RealAdminPagePatchTests.AssertIlVerifyClean(output, refs, "Game.dll", new IlPatch[] { new BotPersonaPatch() },
                new[] { @"\]Game\.BlackBoardComponent\.(ApplyBotDifficulty|LoadExcel|OnRespawn)$", @"\]Game\.BT_Root\.OnUpdate$" }, ChangedMethods,
                "BlackBoardComponent::ApplyBotDifficulty", "BlackBoardComponent::LoadExcel", "BlackBoardComponent::OnRespawn", "BT_Root::OnUpdate");
            // The helper type itself (the latched helpers, the forwarders, the capture handler and every accessor): no finding.
            string tool = RealAdminPagePatchTests.IlVerifyTool();
            byte[] serverImage = RealAdminPagePatchTests.GameBclServer(refs);
            Dictionary<string, byte[]> images = RealGamePatchTests.PatchReal(refs, serverImage, null, new BotPersonaPatch());
            string dir = TestEnvironment.NewTempDir("botpersona-ilverify");
            try
            {
                string patchedFile = Path.Combine(dir, "Game.dll"), serverFile = Path.Combine(dir, "McvsOffline.Server.dll");
                File.WriteAllBytes(patchedFile, images["Game.dll"]);
                File.WriteAllBytes(serverFile, serverImage);
                var references = Directory.GetFiles(refs, "*.dll").Where(f => Path.GetFileName(f) != "Game.dll").Concat(new[] { serverFile }).ToList();
                var (exit, text) = RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, new[] { "-i", @"\]Game\.McvsBotPersona\..*$", "--statistics" });
                output.WriteLine("helper: " + text.Trim());
                Assert.True(exit == 0, "ilverify exit code " + exit + ":\n" + text);
                Assert.Contains("Methods verified: " + (8 + BotPersonaPatch.AccessorNames.Length), text);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void IlVerifyAcceptsThePatchedMethodsOnPc()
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
            Dictionary<string, byte[]> images = RealPc.Patch(pc, server, null, BuildProfile.PcSteam6372049, new BotPersonaPatch());
            string dir = TestEnvironment.NewTempDir("pc-botpersona-ilverify");
            try
            {
                string patchedFile = Path.Combine(dir, "Game.dll"), serverFile = Path.Combine(dir, "McvsOffline.Server.dll");
                File.WriteAllBytes(patchedFile, images["Game.dll"]);
                File.WriteAllBytes(serverFile, server);
                string shipped = Path.Combine(pc, "Game.dll");
                string[] net452 = { "mscorlib", "System", "System.Core", "System.Net.Http", "System.Xml", "System.Xml.Linq", "System.IO.Compression",
                                    "System.Windows.Forms", "System.Drawing", "System.Runtime.Serialization", "System.Data", "System.Numerics" };
                var references = net452.Select(n => Path.Combine(TestEnvironment.Net452Refs, n + ".dll"))
                    .Concat(RealPc.ManagedAssemblies(pc).Where(f => Path.GetFileName(f) != "Game.dll"))
                    .Concat(new[] { serverFile }).ToList();
                var system = new[] { "--system-module", "mscorlib" };
                var arguments = system.Concat(new[]
                {
                    "-i", @"\]Game\.BlackBoardComponent\.(ApplyBotDifficulty|LoadExcel|OnRespawn)$",
                    "-i", @"\]Game\.BT_Root\.OnUpdate$",
                    "--statistics",
                }).ToList();
                foreach (string file in new[] { shipped, patchedFile })
                {
                    var (exit, text) = RealAdminPagePatchTests.IlVerify(tool, file, references, arguments);
                    output.WriteLine((file == patchedFile ? "patched: " : "original: ") + text.Trim());
                    Assert.True(exit == 0, "ilverify exit code " + exit + ":\n" + text);
                    Assert.Contains("Methods verified: " + ChangedMethods, text);
                }
                var helperRun = RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, system.Concat(new[] { "-i", @"\]Game\.McvsBotPersona\..*$", "--statistics" }).ToList());
                output.WriteLine("helper: " + helperRun.Text.Trim());
                Assert.True(helperRun.Exit == 0, "ilverify exit code " + helperRun.Exit + ":\n" + helperRun.Text);
                Assert.Contains("Methods verified: " + (8 + BotPersonaPatch.AccessorNames.Length), helperRun.Text);
                List<string> before = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, shipped, references, system).Text);
                List<string> after = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, system).Text);
                output.WriteLine("whole assembly: " + before.Count + " shipped findings, " + after.Count + " after patching");
                Assert.Equal(before, after);
                Assert.DoesNotContain(after, l => l.Contains("McvsBotPersona") || l.Contains("ApplyBotDifficulty") || l.Contains("LoadExcel") || l.Contains("OnRespawn") ||
                                                  l.Contains("BT_Root.OnUpdate"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        // ------------------------------------------------------------------------------------------------ execution

        [Fact]
        public void TheHelpersCallTheHostAndWithoutTheServerTheGameRunsAsShipped()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), null, new BotPersonaPatch());
            BotPersonaHooks.Reset();
            try
            {
                foreach (bool withServer in new[] { true, false })
                {
                    using (var game = new GameContext(refs, patched, withServer ? Server() : null))
                    {
                        Type helper = game.Get("Game").GetType(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType, true);
                        MethodInfo before = helper.GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo after = helper.GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo tick = helper.GetMethod("Tick", BindingFlags.Static | BindingFlags.NonPublic);
                        FieldInfo missing = helper.GetField("hooksMissing", BindingFlags.Static | BindingFlags.NonPublic);
                        // Null arguments: the host returns at once; without the server DLL the first call latches and nothing throws.
                        before.Invoke(null, new object[] { null, 1 });
                        after.Invoke(null, new object[] { null, 1, 3 });
                        tick.Invoke(null, new object[] { null });
                        tick.Invoke(null, new object[] { null });
                        Assert.Equal(!withServer, (bool)missing.GetValue(null));
                        output.WriteLine((withServer ? "with" : "without") + " the server DLL: no exception, hooksMissing " + missing.GetValue(null));
                    }
                }
            }
            finally
            {
                BotPersonaHooks.Reset();
            }
        }

        // ------------------------------------------------------------------------------------------------ the reflection contract

        public static TheoryData<string> Platforms()
        {
            var data = new TheoryData<string> { "android" };
            string pc = Environment.GetEnvironmentVariable("MCVS_PC_REFS");
            if (string.IsNullOrEmpty(pc)) pc = "/home/user/mcvs-work/pc/install";
            if (File.Exists(Path.Combine(pc, "Game.dll")) || Environment.GetEnvironmentVariable("MCVS_REQUIRE_PC") == "1") data.Add("pc");
            return data;
        }

        /// <summary>
        /// The host and the patch name the same accessors; on both builds' real Game.dll patched with 'botpersona' every accessor binds
        /// (the delegates are made, as at the first call on the device), the match types resolve, the enum values the host writes are
        /// the game's: <c>AiPositionBehavior</c> (and the strings <c>BlackBoardComponent.SetBehavior</c> maps: "Hunter" 1, "FollowHuman"
        /// 2, "CaptureZone" 3, "CaptureZoneThenHunt" 4; any other string is Undefined 0, which the host never writes), the target
        /// strategy, the strafe and cover enums, the sniper weapon category, the two teams; the capture handler subscribes and
        /// unsubscribes on a real ZoneBasedMatchComponent type's event without a World.
        /// </summary>
        [Theory]
        [MemberData(nameof(Platforms))]
        public void EveryMemberTheHostReadsResolvesInTheRealAssemblies(string platform)
        {
            Assert.Equal(BotPersonaPatch.AccessorNames, BotPersonaHooks.AccessorNames);
            Assert.Equal(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType, BotPersonaHooks.AccessorType);
            Assert.Equal(BotPersonaPatch.SiteRow, BotPersonaHooks.SiteRow);
            Assert.Equal(BotPersonaPatch.SiteExcel, BotPersonaHooks.SiteExcel);
            Assert.Equal(BotPersonaPatch.SiteSpawn, BotPersonaHooks.SiteSpawn);
            string dir = platform == "pc" ? RealPc.Folder(output) : Refs();
            if (dir == null) return;
            Dictionary<string, byte[]> patched = platform == "pc"
                ? RealPc.Patch(dir, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotPersonaPatch())
                : RealGamePatchTests.PatchReal(dir, Server(), null, new BotPersonaPatch());
            using (var game = new GameContext(dir, patched, null))
            {
                Func<string, Type> resolve = BotPersonaHooks.RuntimeResolver(game.Get("Game"));
                var problems = new List<string>();
                BotPersonaHooks.Bindings bindings = BotPersonaHooks.Bindings.Create(resolve, problems);
                foreach (string p in problems) output.WriteLine(platform + ": " + p);
                Assert.Empty(problems);
                Assert.NotNull(bindings);
                Assert.NotNull(bindings.SetFloat);
                Assert.NotNull(bindings.HookCaptures);
                Assert.Throws<InvalidCastException>(() => bindings.GetDanger(new object()));
                Assert.Throws<InvalidCastException>(() => bindings.SetBehavior(new object(), BotPersonaHooks.BehaviorHunter));
                // A player without a BtRoot (set from data): the blackboard accessor is null-safe.
                Assert.Null(bindings.PlayerBlackBoard(System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(resolve("Game.PlayerComponent"))));

                // The enums the host writes as ints.
                AssertEnum(resolve("Game.BlackBoardComponent+AiPositionBehavior"), ("Undefined", BotPersonaHooks.BehaviorUndefined), ("Hunter", BotPersonaHooks.BehaviorHunter),
                           ("FollowHuman", BotPersonaHooks.BehaviorFollowHuman), ("CaptureZone", BotPersonaHooks.BehaviorCaptureZone),
                           ("FirstCaptureZoneThenHunt", BotPersonaHooks.BehaviorCaptureZoneThenHunt));
                AssertEnum(resolve("Game.AwarenessComponent+TargetChoiceStrategyEnum"), ("ClosestTarget", BotPersonaHooks.TargetClosest),
                           ("MostDangerous", BotPersonaHooks.TargetMostDangerous), ("Protect", BotPersonaHooks.TargetProtect));
                AssertEnum(resolve("Game.AwarenessComponent+StrafeExperienceEnum"), ("CannotStrafe", BotPersonaHooks.StrafeCannot),
                           ("StrafeAccordingToClosestTarget", BotPersonaHooks.StrafeClosest), ("StrafeAccordingToMainThreat", BotPersonaHooks.StrafeMainThreat));
                AssertEnum(resolve("Game.AwarenessComponent+StrafeReloadExperienceEnum"), ("DontTakeCoverWhileReloading", BotPersonaHooks.CoverNo),
                           ("CanTakeCoverWhileReloading", BotPersonaHooks.CoverYes));
                AssertEnum(resolve("Game.AwarenessComponent+StrafeHealingExperienceEnum"), ("DontTakeCoverForHealing", BotPersonaHooks.CoverNo),
                           ("CanTakeCoverForHealing", BotPersonaHooks.CoverYes));
                Assert.Equal(BotPersonaHooks.WeaponSniper, (int)Enum.Parse(resolve("Game.WeaponCategory"), "Sniper"));
                Assert.Equal(0, (int)Enum.Parse(resolve("Game.TeamGame.Team"), "TeamA"));
                Assert.Equal(1, (int)Enum.Parse(resolve("Game.TeamGame.Team"), "TeamB"));
                Assert.Equal(new[] { BotPersonaHooks.KeyImprecision, BotPersonaHooks.KeyAdditive, BotPersonaHooks.KeyRotation, BotPersonaHooks.KeyMoveCoef },
                             new[] { "Key_ImprecisionRatio", "Key_AdditiveError", "Key_RotationSpeed", "Key_StrafeMultiplier" }
                                 .Select(f => (string)resolve("Game.BlackBoardComponent").GetField(f, BindingFlags.Static | BindingFlags.Public).GetValue(null)));

                // The capture handler: subscribed and unsubscribed on a bare ZoneBasedMatchComponent subclass instance (no World).
                Type zone = resolve("Game.ControlPointMatchComponent");
                Assert.True(bindings.ZoneMatchType.IsAssignableFrom(zone));
                Assert.True(bindings.TeamMatchType.IsAssignableFrom(zone));
                object match = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(zone);
                FieldInfo eventField = bindings.ZoneMatchType.GetField("ZoneCapturedEvent", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(eventField);
                bindings.HookCaptures(match);
                var subscribed = (Delegate)eventField.GetValue(match);
                Assert.NotNull(subscribed);
                Assert.Equal("OnZoneCaptured", subscribed.Method.Name);
                Assert.Equal(BotPersonaPatch.HelperType, subscribed.Method.DeclaringType.Name);
                bindings.UnhookCaptures(match);
                Assert.Null(eventField.GetValue(match));
                output.WriteLine(platform + ": " + BotPersonaPatch.AccessorNames.Length + " accessors bound; enums and the capture handler checked");
            }
        }

        /// <summary>
        /// The strings <c>BlackBoardComponent.SetBehavior</c> maps, read from its IL on both builds (the Android C# decompile shows an
        /// empty body): each <c>ldstr S; call op_Equality; brfalse; ldarg.0; ldc.i4 N; call set_PositionBehavior</c>, and the default.
        /// "CaptureZoneThenHunt" is 4 (the enum's FirstCaptureZoneThenHunt); "FirstCaptureZoneThenHunt" is not a case (it would be
        /// Undefined 0). The host writes the property, never these strings; the values it writes are the cases' values.
        /// </summary>
        [Theory]
        [MemberData(nameof(Platforms))]
        public void SetBehaviorMapsTheStringsTheHostsValuesStandFor(string platform)
        {
            string dir = platform == "pc" ? RealPc.Folder(output) : Refs();
            if (dir == null) return;
            ReaderParameters reader = platform == "pc" ? RealPc.Reader(dir, null) : new ReaderParameters();
            using (reader.AssemblyResolver)
            using (var game = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(dir, "Game.dll"))), reader))
            {
                MethodDefinition set = game.GetType(BotPersonaPatch.BlackBoardType).Methods.Single(m => m.Name == "SetBehavior" && m.Parameters.Count == 1);
                var code = set.Body.Instructions;
                var map = new Dictionary<string, int>(StringComparer.Ordinal);
                int fallback = -1;
                for (int i = 0; i < code.Count; i++)
                {
                    if (!(code[i].Operand is MethodReference m) || m.Name != "set_PositionBehavior") continue;
                    int value = code[i - 1].OpCode.Code - Code.Ldc_I4_0;
                    Assert.InRange(value, 0, 4);
                    if (i >= 6 && code[i - 5].OpCode == OpCodes.Ldstr && code[i - 4].Operand is MethodReference eq && eq.Name == "op_Equality")
                    {
                        string text = (string)code[i - 5].Operand;
                        if (!map.ContainsKey(text)) map[text] = value;   // a repeated case (FollowHuman) is unreachable
                    }
                    else
                    {
                        fallback = value;
                    }
                }
                output.WriteLine(platform + ": SetBehavior " + string.Join(", ", map.Select(k => k.Key + " " + k.Value)) + ", otherwise " + fallback);
                Assert.Equal(BotPersonaHooks.BehaviorHunter, map["Hunter"]);
                Assert.Equal(BotPersonaHooks.BehaviorFollowHuman, map["FollowHuman"]);
                Assert.Equal(BotPersonaHooks.BehaviorCaptureZone, map["CaptureZone"]);
                Assert.Equal(BotPersonaHooks.BehaviorCaptureZoneThenHunt, map["CaptureZoneThenHunt"]);
                Assert.False(map.ContainsKey("FirstCaptureZoneThenHunt"));
                Assert.Equal(BotPersonaHooks.BehaviorUndefined, fallback);
                Assert.Equal(4, map.Count);
            }
        }

        private static void AssertEnum(Type type, params (string Name, int Value)[] expected)
        {
            Assert.NotNull(type);
            Assert.True(type.IsEnum, type.FullName);
            Assert.Equal(expected.Select(e => e.Name).OrderBy(n => n), Enum.GetNames(type).OrderBy(n => n));
            foreach (var e in expected) Assert.Equal(e.Value, Convert.ToInt32(Enum.Parse(type, e.Name), System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
