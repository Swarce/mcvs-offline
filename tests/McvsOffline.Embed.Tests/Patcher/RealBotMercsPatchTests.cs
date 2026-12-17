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
    /// Patch 'botmercs' (build 36 part 1) on the player's REAL Game.dll: the fingerprints of the three changed methods and of
    /// <c>BT_Root.RefreshMercIdChoice</c> on Android 1.17.32 and Steam 1.17.30, the exact IL change (only <c>ldarg.0; call
    /// McvsBotMercs.X</c> before each <c>ret</c>, the rest as shipped), the refusals (an already patched Game.dll, a server without a
    /// hook, the Steam file on Android), both default sets, ILVerify on both builds (the three methods verify before and after, the
    /// whole assembly has its shipped findings), the helper executed on net8 with the real <c>McvsOffline.BotMercHooks</c> and
    /// without the server DLL (the <c>hooksMissing</c> latch: the game's result), and the reflection contract: every member the host
    /// binds or reads exists with the expected type in both builds' real assemblies, and the bindings are made (the delegates).
    /// Skipped without the game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1 (Steam: MCVS_REQUIRE_PC=1).
    /// </summary>
    [Collection("GameHooks")]
    public class RealBotMercsPatchTests
    {
        private readonly ITestOutputHelper output;

        public RealBotMercsPatchTests(ITestOutputHelper output)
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

        /// <summary>The real hooks as McvsOffline.Server (both files are System-only on purpose).</summary>
        private static byte[] Server()
        {
            return FixtureCompiler.Compile("McvsOffline.Server", FixtureCompiler.RepoSource("hosts", "embedded", "BotMercHooks.cs"));
        }

        private static MethodDefinition Allowed(ModuleDefinition game) => game.GetType(BotMercsPatch.AiUtilsType).Methods.Single(m => m.Name == "GetAllowedBotMercs");

        private static MethodDefinition Unbalanced(ModuleDefinition game) => game.GetType(BotMercsPatch.RootType).Methods.Single(m => m.Name == "SelectedMercIsUnbalanced");

        private static MethodDefinition Next(ModuleDefinition game) => game.GetType(BotMercsPatch.PlayerType).Methods.Single(m => m.Name == "FindNextAvailableMercId");

        private static MethodDefinition Refresh(ModuleDefinition game) => game.GetType(BotMercsPatch.RootType).Methods.Single(m => m.Name == "RefreshMercIdChoice");

        private void AssertFingerprints(ModuleDefinition game, bool pc, string build)
        {
            string allowed = IlPatch.Fingerprint(Allowed(game)), unbalanced = IlPatch.Fingerprint(Unbalanced(game)), next = IlPatch.Fingerprint(Next(game)),
                   refresh = IlPatch.Fingerprint(Refresh(game));
            output.WriteLine(build + ": GetAllowedBotMercs " + allowed + ", SelectedMercIsUnbalanced " + unbalanced + ", FindNextAvailableMercId " + next +
                             ", RefreshMercIdChoice " + refresh);
            Assert.Equal(pc ? BotMercsPatch.PcGetAllowedFingerprint : BotMercsPatch.GetAllowedFingerprint, allowed);
            Assert.Equal(pc ? BotMercsPatch.PcUnbalancedFingerprint : BotMercsPatch.UnbalancedFingerprint, unbalanced);
            Assert.Equal(pc ? BotMercsPatch.PcNextAvailableFingerprint : BotMercsPatch.NextAvailableFingerprint, next);
            Assert.Equal(pc ? BotMercsPatch.PcRefreshFingerprint : BotMercsPatch.RefreshFingerprint, refresh);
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

        /// <summary>
        /// The patched body is the shipped one with <c>ldarg.0; call McvsBotMercs.<paramref name="helper"/></c> before each of its
        /// <paramref name="rets"/> rets, every branch to a ret now going to the inserted <c>ldarg.0</c>.
        /// </summary>
        private static void AssertRetSites(MethodDefinition patched, MethodDefinition shipped, string helper, int rets)
        {
            var code = patched.Body.Instructions;
            var calls = code.Where(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.DeclaringType.Name == BotMercsPatch.HelperType).ToList();
            Assert.Equal(rets, calls.Count);
            foreach (Instruction call in calls)
            {
                Assert.Equal(helper, ((MethodReference)call.Operand).Name);
                Assert.Equal(OpCodes.Ldarg_0, call.Previous.OpCode);
                Assert.Equal(OpCodes.Ret, call.Next.OpCode);
                Assert.DoesNotContain(code, i => i.Operand == call.Next);   // nothing branches past the hook to the ret
            }
            var kept = code.Where(i => !calls.Contains(i) && !calls.Any(c => c.Previous == i)).ToList();
            Assert.Equal(shipped.Body.Instructions.Select(i => Name(i) + " " + Operand(i)), kept.Select(i => Name(i) + " " + Operand(i)));
            Assert.Equal(shipped.Body.ExceptionHandlers.Count, patched.Body.ExceptionHandlers.Count);
            Assert.Equal(shipped.Body.Variables.Select(v => v.VariableType.FullName), patched.Body.Variables.Select(v => v.VariableType.FullName));
        }

        /// <summary>The opcode without its short form (a branch the insertion pushed out of range becomes its long form).</summary>
        private static string Name(Instruction i)
        {
            string n = i.OpCode.Name;
            return n.EndsWith(".s", StringComparison.Ordinal) ? n.Substring(0, n.Length - 2) : n;
        }

        /// <summary>An operand without offsets (a branch to a hook's ldarg.0 reads as a branch to the ret it guards).</summary>
        private static string Operand(Instruction i)
        {
            if (i.Operand is Instruction target)
            {
                Instruction t = target;
                if (t.OpCode == OpCodes.Ldarg_0 && t.Next != null && t.Next.OpCode == OpCodes.Call && t.Next.Operand is MethodReference m &&
                    m.DeclaringType.Name == BotMercsPatch.HelperType) t = t.Next.Next;
                return Name(t) + (t.Operand is MethodReference r ? " " + r.FullName : "");
            }
            return i.Operand is MethodReference mr ? mr.FullName : i.Operand is FieldReference f ? f.FullName : i.Operand is VariableDefinition v ? "V" + v.Index :
                   i.Operand is Instruction[] targets ? "switch " + targets.Length : Convert.ToString(i.Operand);
        }

        private static void AssertTheVerifiedChange(ModuleDefinition patched, ModuleDefinition original)
        {
            AssertRetSites(Allowed(patched), Allowed(original), "Order", 1);
            AssertRetSites(Unbalanced(patched), Unbalanced(original), "Clash", 2);
            AssertRetSites(Next(patched), Next(original), "Next", 2);
            Assert.Equal(IlPatch.Fingerprint(Refresh(original)), IlPatch.Fingerprint(Refresh(patched)));
            TypeDefinition helper = patched.GetType(BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType);
            Assert.NotNull(helper);
            Assert.Equal(new[] { "hooksMissing" }, helper.Fields.Select(f => f.Name));
            Assert.Equal(new[] { "ForwardOrder", "ForwardClash", "ForwardNext", "Order", "Clash", "Next" }.Concat(BotMercsPatch.AccessorNames), helper.Methods.Select(m => m.Name));
            // The accessors: one typed call each, over an object parameter (the host binds them as Func<object, ...>).
            foreach (string name in BotMercsPatch.AccessorNames)
            {
                MethodDefinition accessor = helper.Methods.Single(m => m.Name == name);
                Assert.True(accessor.IsPublic && accessor.IsStatic);
                Assert.Equal("System.Object", accessor.Parameters[0].ParameterType.FullName);
                Assert.Equal(name == "InCooldown" ? 2 : 1, accessor.Parameters.Count);
                Assert.Equal(OpCodes.Castclass, accessor.Body.Instructions[1].OpCode);
                Assert.Single(accessor.Body.Instructions, i => i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt);
                Assert.Empty(accessor.Body.ExceptionHandlers);
            }
            foreach (MethodDefinition forward in helper.Methods.Where(m => m.Name.StartsWith("Forward", StringComparison.Ordinal)))
            {
                Assert.True(forward.NoInlining);
                MethodReference target = (MethodReference)forward.Body.Instructions.Single(i => i.OpCode == OpCodes.Call).Operand;
                Assert.Equal(BotMercsPatch.HooksType, target.DeclaringType.FullName);
                Assert.Equal("McvsOffline.Server", target.DeclaringType.Scope.Name);
            }
            // Every helper catches into the latch.
            foreach (MethodDefinition m in helper.Methods.Where(m => m.Name == "Order" || m.Name == "Clash" || m.Name == "Next"))
            {
                Assert.Single(m.Body.ExceptionHandlers);
                Assert.Contains(m.Body.Instructions, i => i.OpCode == OpCodes.Stsfld && ((FieldReference)i.Operand).Name == "hooksMissing");
            }
        }

        [Fact]
        public void TheIlIsTheVerifiedChangeOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            var notes = new List<string>();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), notes, new BotMercsPatch());
            foreach (string n in notes) output.WriteLine(n);
            Assert.Equal(new[] { "Game.dll" }, patched.Keys);
            Assert.Equal(3, notes.Count);
            Assert.Contains(notes, n => n.Contains("GetAllowedBotMercs") && n.Contains("no id added or removed") && n.Contains("embedded.bots.distinctOperators"));
            Assert.Contains(notes, n => n.Contains("SelectedMercIsUnbalanced") && n.Contains("before its respawn"));
            Assert.Contains(notes, n => n.Contains("FindNextAvailableMercId") && n.Contains("cooldown"));
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"])))
            using (var original = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
                AssertTheVerifiedChange(module, original);

            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotMercsPatch());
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
            Dictionary<string, byte[]> once = RealGamePatchTests.PatchReal(refs, server, null, new BotMercsPatch());
            string dir = TestEnvironment.NewTempDir("botmercs-repatch");
            foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            File.WriteAllBytes(Path.Combine(dir, "Game.dll"), once["Game.dll"]);
            Assert.Contains("already patched", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(dir, server, null, new BotMercsPatch())).Message);
            Directory.Delete(dir, true);
            foreach (string hook in new[] { "object BotMercsOrder(", "bool BotMercsClash(", "int BotMercsNext(" })
            {
                byte[] old = FixtureCompiler.Compile("McvsOffline.Server",
                    FixtureCompiler.RepoSource("hosts", "embedded", "BotMercHooks.cs").Replace("public static " + hook, "public static " + hook.Replace("(", "Old(")));
                string name = hook.Substring(hook.IndexOf(' ') + 1).TrimEnd('(');
                Assert.Contains(name, Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, old, null, new BotMercsPatch())).Message);
            }
            string pc = RealPc.Folder(output);
            if (pc != null)
            {
                string mixed = TestEnvironment.NewTempDir("botmercs-steam-on-android");
                foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(mixed, Path.GetFileName(f)));
                File.Copy(Path.Combine(pc, "Game.dll"), Path.Combine(mixed, "Game.dll"), true);
                Assert.Contains("of build", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(mixed, server, null, new BotMercsPatch())).Message);
                Directory.Delete(mixed, true);
            }

            Assert.Contains(PatchPlan.For(BuildProfile.Android1_17_32, McvsOffline.Patcher.PatcherOptions.DefaultPatches), p => p is BotMercsPatch);
            Assert.Contains(PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default), p => p is BotMercsPatch);
            // Build 36 parts 2 and 3: 'botpersona' and 'botemotes' follow it in both default sets.
            Assert.Equal(new[] { "botmercs", "botpersona", "botemotes", "botloadout" }, McvsOffline.Patcher.PatcherOptions.DefaultPatches.Skip(McvsOffline.Patcher.PatcherOptions.DefaultPatches.Length - 4));
            Assert.Equal(new[] { "botmercs", "botpersona", "botemotes", "botloadout" }, PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Select(p => p.Id).Reverse().Take(4).Reverse());
        }

        [Fact]
        public void IlVerifyAcceptsThePatchedMethods()
        {
            string refs = Refs();
            if (refs == null) return;
            Assert.NotNull(RealAdminPagePatchTests.IlVerifyTool() ?? (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1" ? null : "skip"));
            RealAdminPagePatchTests.AssertIlVerifyClean(output, refs, "Game.dll", new IlPatch[] { new BotMercsPatch() },
                new[] { @"\]Game\.AiUtils\.GetAllowedBotMercs$", @"\]Game\.BT_Root\.SelectedMercIsUnbalanced$", @"\]Game\.PlayerComponent\.FindNextAvailableMercId$" }, 3,
                "AiUtils::GetAllowedBotMercs", "BT_Root::SelectedMercIsUnbalanced", "PlayerComponent::FindNextAvailableMercId",
                "McvsBotMercs::Order", "McvsBotMercs::Clash", "McvsBotMercs::Next", "McvsBotMercs::ForwardOrder", "McvsBotMercs::ForwardClash", "McvsBotMercs::ForwardNext");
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
            Dictionary<string, byte[]> images = RealPc.Patch(pc, server, null, BuildProfile.PcSteam6372049, new BotMercsPatch());
            string dir = TestEnvironment.NewTempDir("pc-botmercs-ilverify");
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
                    "-i", @"\]Game\.AiUtils\.GetAllowedBotMercs$",
                    "-i", @"\]Game\.BT_Root\.SelectedMercIsUnbalanced$",
                    "-i", @"\]Game\.PlayerComponent\.FindNextAvailableMercId$",
                    "--statistics",
                }).ToList();
                foreach (string file in new[] { shipped, patchedFile })
                {
                    var (exit, text) = RealAdminPagePatchTests.IlVerify(tool, file, references, arguments);
                    output.WriteLine((file == patchedFile ? "patched: " : "original: ") + text.Trim());
                    Assert.True(exit == 0, "ilverify exit code " + exit + ":\n" + text);
                    Assert.Contains("Methods verified: 3", text);
                }
                List<string> before = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, shipped, references, system).Text);
                List<string> after = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, system).Text);
                output.WriteLine("whole assembly: " + before.Count + " shipped findings, " + after.Count + " after patching");
                Assert.Equal(before, after);
                Assert.DoesNotContain(after, l => l.Contains("McvsBotMercs") || l.Contains("GetAllowedBotMercs") || l.Contains("SelectedMercIsUnbalanced") ||
                                                  l.Contains("FindNextAvailableMercId"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        // ------------------------------------------------------------------------------------------------ execution

        [Fact]
        public void TheHelpersReturnTheHostsAnswerAndWithoutTheServerTheGamesResult()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), null, new BotMercsPatch());
            BotMercHooks.Reset();
            try
            {
                foreach (bool withServer in new[] { true, false })
                {
                    using (var game = new GameContext(refs, patched, withServer ? Server() : null))
                    {
                        Type helper = game.Get("Game").GetType(BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType, true);
                        MethodInfo order = helper.GetMethod("Order", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo clash = helper.GetMethod("Clash", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo next = helper.GetMethod("Next", BindingFlags.Static | BindingFlags.NonPublic);
                        FieldInfo missing = helper.GetField("hooksMissing", BindingFlags.Static | BindingFlags.NonPublic);
                        int[] mercs = { 3, 1, 2 };
                        // No player (the host's answer for a missing argument is the game's array, the same object).
                        Assert.Same(mercs, order.Invoke(null, new object[] { mercs, null }));
                        Assert.Equal(new[] { 3, 1, 2 }, mercs);
                        Assert.Null(order.Invoke(null, new object[] { null, null }));
                        Assert.True((bool)clash.Invoke(null, new object[] { true, null }));
                        Assert.False((bool)clash.Invoke(null, new object[] { false, null }));
                        Assert.Equal(7, (int)next.Invoke(null, new object[] { 7, null }));
                        Assert.Equal(!withServer, (bool)missing.GetValue(null));
                        output.WriteLine((withServer ? "with" : "without") + " the server DLL: the game's results, hooksMissing " + missing.GetValue(null));
                    }
                }
            }
            finally
            {
                BotMercHooks.Reset();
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
        /// The host and the patch name the same accessors, and on both builds' real Game.dll patched with 'botmercs' the host binds every
        /// one of them (the delegates are made, as at the first call on the device), through the resolver the host uses (Game.dll, then
        /// the assembly of <c>Component</c>, then that of <c>GameObject.Template</c>); every member the once-per-start data line reads by
        /// plain reflection exists with the expected type (<see cref="VerifyDataMembers"/>).
        /// </summary>
        [Theory]
        [MemberData(nameof(Platforms))]
        public void EveryMemberTheHostReadsResolvesInTheRealAssemblies(string platform)
        {
            Assert.Equal(BotMercsPatch.AccessorNames, BotMercHooks.AccessorNames);
            Assert.Equal(BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType, BotMercHooks.AccessorType);
            string dir = platform == "pc" ? RealPc.Folder(output) : Refs();
            if (dir == null) return;
            Dictionary<string, byte[]> patched = platform == "pc"
                ? RealPc.Patch(dir, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotMercsPatch())
                : RealGamePatchTests.PatchReal(dir, Server(), null, new BotMercsPatch());
            using (var game = new GameContext(dir, patched, null))
            {
                Func<string, Type> resolve = BotMercHooks.RuntimeResolver(game.Get("Game"));
                Assert.NotNull(resolve("Gameloft.Engine.World"));
                Assert.NotNull(resolve("Gameloft.Templates.TObject"));
                var bindProblems = new List<string>();
                BotMercHooks.Bindings bindings = BotMercHooks.Bindings.Create(resolve, bindProblems);
                foreach (string p in bindProblems) output.WriteLine(platform + ": " + p);
                Assert.Empty(bindProblems);
                Assert.NotNull(bindings);
                Assert.NotNull(bindings.InCooldown);
                Assert.NotNull(bindings.AllowedBotMercs);
                // A wrong object is an InvalidCastException (the hooks catch it and return the game's result).
                Assert.Throws<InvalidCastException>(() => bindings.MercId(new object()));
                List<string> problems = VerifyDataMembers(resolve);
                foreach (string p in problems) output.WriteLine(platform + ": " + p);
                Assert.Empty(problems);
                output.WriteLine(platform + ": " + BotMercsPatch.AccessorNames.Length + " accessors bound, every data member found");
            }
        }

        /// <summary>The members the data line reads by plain reflection (BotMercHooks.RunDiagnostics), with their types.</summary>
        private static List<string> VerifyDataMembers(Func<string, Type> resolve)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var problems = new List<string>();
            Type Need(string name)
            {
                Type t = resolve(name);
                if (t == null) problems.Add(name + " not found");
                return t;
            }
            void Prop(string type, string name, Type expected)
            {
                Type t = resolve(type);
                PropertyInfo p = t?.GetProperty(name, any);
                if (p == null) problems.Add(type + "." + name + " not found");
                else if (expected != null && p.PropertyType != expected) problems.Add(type + "." + name + " is " + p.PropertyType.FullName + ", expected " + expected.FullName);
            }
            Type player = Need("Game.PlayerComponent");
            PropertyInfo cooldown = player?.GetProperty("AgentSelectCooldown", any);
            if (cooldown == null || cooldown.PropertyType.FullName != "Gameloft.Engine.Time" || cooldown.PropertyType.GetProperty("Seconds")?.PropertyType != typeof(float))
                problems.Add("PlayerComponent.AgentSelectCooldown (Time with a float Seconds) not found");
            Prop("Game.MultiplayerComponent", "IsOffline", typeof(bool));
            Prop("Game.PlayerComponent", "Profile", Need("Game.PlayerProfileComponent"));
            Prop("Game.PlayerComponent", "BtRoot", Need("Game.BT_Root"));
            Prop("Game.BT_Root", "TimeBeforeRespawning", typeof(float));
            Prop("Game.BT_Root", "BB", Need("Game.BlackBoardComponent"));
            Prop("Game.DatabasePaths", "AiDatabase", typeof(string));
            Type database = Need("Gameloft.Engine.Database"), table = Need("Gameloft.Engine.Database+Table");
            if (database?.GetMethod("GetDatabase", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(string) }, null) == null) problems.Add("Database.GetDatabase(string) not found");
            if (table != null) Prop("Gameloft.Engine.Database", "Tables", typeof(Dictionary<,>).MakeGenericType(typeof(string), table));
            if (table?.GetField("Fields")?.FieldType != typeof(string[])) problems.Add("Database.Table.Fields (string[]) not found");
            if (table?.GetField("Rows")?.FieldType != typeof(object[][])) problems.Add("Database.Table.Rows (object[][]) not found");
            Type propertyTable = Need("Gameloft.Engine.PropertyTableComponent");
            if (propertyTable?.GetField("table", any)?.FieldType != table) problems.Add("PropertyTableComponent.table (Database.Table) not found");
            Prop("Gameloft.Engine.PropertyTableComponent", "Table", typeof(string));
            if (propertyTable != null && !propertyTable.IsAssignableFrom(resolve("Game.BlackBoardComponent"))) problems.Add("BlackBoardComponent is not a PropertyTableComponent");
            Type shortDef = Need("Game.Merc+ShortDef");
            if (shortDef != null)
            {
                Prop("Game.PlayerProfileComponent", "Mercs", typeof(List<>).MakeGenericType(shortDef));
                Prop("Game.Merc+ShortDef", "Id", typeof(string));
                Prop("Game.Merc+ShortDef", "Locked", typeof(bool));
            }
            Type world = Need("Gameloft.Engine.World"), gameObject = Need("Gameloft.Engine.GameObject");
            if (Need("Game.GameplaySceneExtentions")?.GetMethod("GetMetaGame", BindingFlags.Static | BindingFlags.Public, null, new[] { world }, null)?.ReturnType != gameObject)
                problems.Add("GameplaySceneExtentions.GetMetaGame(World) returning GameObject not found");
            if (gameObject?.GetMethod("GetComponent", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(Type) }, null) == null) problems.Add("GameObject.GetComponent(Type) not found");
            MethodInfo displayed = Need("Game.MercsComponent")?.GetMethod("GetDisplayedMercs", BindingFlags.Instance | BindingFlags.Public, null, new[] { resolve("Game.PlayerProfileComponent") }, null);
            if (displayed == null || !typeof(System.Collections.IEnumerable).IsAssignableFrom(displayed.ReturnType)) problems.Add("MercsComponent.GetDisplayedMercs(PlayerProfileComponent) not found");
            Type tobject = Need("Gameloft.Templates.TObject"), tnode = Need("Gameloft.Templates.TNode");
            if (tobject?.GetMethod("FromFile", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(string), typeof(List<string>) }, null) == null) problems.Add("TObject.FromFile(string, List<string>) not found");
            if (tobject?.GetMethod("ToString", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(string) }, null) == null) problems.Add("TObject.ToString(string) not found");
            Prop("Gameloft.Templates.TNode", "Name", null);
            Prop("Gameloft.Templates.TNode", "DeclaredType", typeof(string));
            Prop("Gameloft.Templates.TNode", "DeclaredBase", tnode);
            if (tnode != null && !typeof(System.Collections.IEnumerable).IsAssignableFrom(tnode)) problems.Add("TNode is not IEnumerable");
            Prop("Gameloft.Engine.Component", "GameObject", gameObject);
            Prop("Gameloft.Engine.GameObject", "Children", null);
            Prop("Gameloft.Engine.GameObject", "AllComponents", null);
            Prop("Gameloft.Engine.GameObject", "Template", tobject);
            Need("Game.CharacterEmoteComponent");
            return problems;
        }
    }
}
