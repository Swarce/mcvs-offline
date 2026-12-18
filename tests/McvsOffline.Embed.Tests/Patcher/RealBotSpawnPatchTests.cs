using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using McvsOffline.Embed.Tests.Patcher.Pc;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Patcher.Core;
using McvsOffline.Patcher.Patches;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;
using Xunit.Abstractions;
using GameContext = McvsOffline.Embed.Tests.Patcher.RealGamePatchTests.GameContext;
using Reader = McvsOffline.Embed.Tests.Patcher.RealTemplatesPatchTests.Reader;

namespace McvsOffline.Embed.Tests.Patcher
{
    /// <summary>
    /// Patch 'botspawn' (build 35) on the player's REAL Game.dll: the fingerprints and the exact IL change on Android 1.17.32 and
    /// Steam 1.17.30, ILVerify (Android), and the patched <c>MultiplayerComponent.GetProfileTemplate</c> executed on net8 with the
    /// real <c>McvsOffline.GameDataHooks</c> as the server and the real Gameloft.Templates ('templates' applied, as in the default
    /// sets) on a game <c>GameProfileSection</c> built from an uninitialised object: inside a room (<c>McvsBotSpawn.Mark(0)</c> ...
    /// <c>Mark(3)</c>, what <c>CloseRoom</c> runs) the bots share one read of the profile text and each gets a tree equal, node for
    /// node, to a fresh read by the shipped code, sharing no node with another bot or with the kept read; outside a room, with the
    /// switch off, on another thread, for a changed text or another section, for a text with a declared base or <c>@layers</c>, and
    /// without the server DLL, every bot gets the game's own read.
    /// Skipped without the game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1 (Steam: MCVS_REQUIRE_PC=1).
    /// </summary>
    [Collection("GameHooks")]
    public class RealBotSpawnPatchTests
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ITestOutputHelper output;

        public RealBotSpawnPatchTests(ITestOutputHelper output)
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

        /// <summary>The real data hooks as McvsOffline.Server (the file is System-only on purpose).</summary>
        private static byte[] Server()
        {
            return FixtureCompiler.Compile("McvsOffline.Server", FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"));
        }

        // ------------------------------------------------------------------------------------------------ the sites

        private static MethodDefinition CloseRoom(ModuleDefinition game)
        {
            TypeDefinition server = game.GetType(BotSpawnPatch.ServerComponentType);
            MethodDefinition method = server.Methods.Single(m => m.Name == "CloseRoom");
            var machine = ((TypeReference)method.CustomAttributes.Single(a => a.AttributeType.Name == "AsyncStateMachineAttribute").ConstructorArguments[0].Value).Resolve();
            return machine.Methods.Single(m => m.Name == "MoveNext");
        }

        private static MethodDefinition SpawnBot(ModuleDefinition game)
        {
            return game.GetType(BotSpawnPatch.MatchmakingType).Methods.Single(m => m.Name == "SpawnBot");
        }

        private static MethodDefinition CreateBot(ModuleDefinition game)
        {
            return game.GetType(BotSpawnPatch.MultiplayerType).Methods.Single(m => m.Name == "CreateBotWithProfile");
        }

        private static MethodDefinition ProfileTemplate(ModuleDefinition game)
        {
            return game.GetType(BotSpawnPatch.MultiplayerType).Methods.Single(m => m.Name == "GetProfileTemplate");
        }

        private static MethodDefinition GetTemplate(ModuleDefinition game)
        {
            return game.GetType(BotSpawnPatch.SectionType).Methods.Single(m => m.Name == "GetTemplate");
        }

        private void AssertFingerprints(ModuleDefinition game, ModuleDefinition templates, bool pc, string build)
        {
            string close = IlPatch.Fingerprint(CloseRoom(game)), spawn = IlPatch.Fingerprint(SpawnBot(game)), create = IlPatch.Fingerprint(CreateBot(game)),
                   profile = IlPatch.Fingerprint(ProfileTemplate(game)), read = IlPatch.Fingerprint(GetTemplate(game)),
                   relied = TemplatesPatch.Combined(BotSpawnPatch.TemplatesReliedOn(templates));
            output.WriteLine(build + ": " + CloseRoom(game).FullName + " " + close + ", SpawnBot " + spawn + ", CreateBotWithProfile " + create +
                             ", GetProfileTemplate " + profile + ", GameProfileSection.GetTemplate " + read + ", Gameloft.Templates relied on " + relied);
            Assert.Equal(pc ? BotSpawnPatch.PcCloseRoomFingerprint : BotSpawnPatch.CloseRoomFingerprint, close);
            Assert.Equal(pc ? BotSpawnPatch.PcSpawnBotFingerprint : BotSpawnPatch.SpawnBotFingerprint, spawn);
            Assert.Equal(pc ? BotSpawnPatch.PcCreateBotFingerprint : BotSpawnPatch.CreateBotFingerprint, create);
            Assert.Equal(pc ? BotSpawnPatch.PcGetProfileTemplateFingerprint : BotSpawnPatch.GetProfileTemplateFingerprint, profile);
            Assert.Equal(pc ? BotSpawnPatch.PcGetTemplateFingerprint : BotSpawnPatch.GetTemplateFingerprint, read);
            Assert.Equal(BotSpawnPatch.TemplatesReliedOnFingerprint, relied);
        }

        [Fact]
        public void TheSitesAndTheTemplatesMethodsReliedOnHaveTheVerifiedFingerprintsOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            using (var resolver = new DefaultAssemblyResolver())
            {
                resolver.AddSearchDirectory(refs);
                var reader = new ReaderParameters { AssemblyResolver = resolver };
                using (var game = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll"), reader))
                using (var templates = ModuleDefinition.ReadModule(Path.Combine(refs, "Gameloft.Templates.dll"), reader))
                    AssertFingerprints(game, templates, false, "Android 1.17.32");
            }
            string pc = RealPc.Folder(output);
            if (pc == null) return;
            ReaderParameters pcReader = RealPc.Reader(pc, null);
            using (pcReader.AssemblyResolver)
            using (var game = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, "Game.dll"))), pcReader))
            using (var templates = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, "Gameloft.Templates.dll"))), pcReader))
            {
                TestEnvironment.AssertPcCorlib(game);
                AssertFingerprints(game, templates, true, "Steam 1.17.30");
            }
        }

        // ------------------------------------------------------------------------------------------------ the IL

        private static bool IsMark(Instruction i)
        {
            return i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.Name == "Mark" && m.DeclaringType.Name == BotSpawnPatch.HelperType;
        }

        /// <summary>The points marked in <paramref name="method"/>, in IL order.</summary>
        private static List<int> Marks(MethodDefinition method)
        {
            return method.Body.Instructions.Where(IsMark).Select(i => (int)(sbyte)i.Previous.Operand).ToList();
        }

        /// <summary>An instruction's text without offsets; a branch's short and long forms are the same, its target by its own text.</summary>
        private static string Text(Instruction i, Func<Instruction, Instruction> target)
        {
            string op = i.OpCode.Name;
            if (op.EndsWith(".s", StringComparison.Ordinal) && i.Operand is Instruction) op = op.Substring(0, op.Length - 2);
            if (i.Operand is Instruction t) return op + " -> " + Text(target(t), target);
            if (i.Operand is Instruction[] ts) return op + " -> [" + string.Join(", ", ts.Select(x => Text(target(x), target))) + "]";
            if (i.Operand is MethodReference m) return op + " " + m.FullName;
            if (i.Operand is FieldReference f) return op + " " + f.FullName;
            if (i.Operand is TypeReference type) return op + " " + type.FullName;
            if (i.Operand is VariableDefinition v) return op + " V_" + v.Index;
            if (i.Operand is ParameterDefinition p) return op + " " + p.Name;
            return op + (i.Operand == null ? "" : " " + Convert.ToString(i.Operand, CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// The body without the inserted <c>ldc.i4.s k; call Mark</c> pairs: every instruction's text (a branch that targets an
        /// inserted <c>ldc.i4.s</c> as targeting the instruction after its pair) and the handlers.
        /// </summary>
        private static List<string> WithoutMarks(MethodDefinition method)
        {
            var code = method.Body.Instructions;
            var inserted = new HashSet<Instruction>(code.Where(IsMark).SelectMany(c => new[] { c.Previous, c }));
            Func<Instruction, Instruction> target = t => { while (inserted.Contains(t)) t = t.Next; return t; };
            var texts = code.Where(i => !inserted.Contains(i)).Select(i => Text(i, target)).ToList();
            foreach (ExceptionHandler h in method.Body.ExceptionHandlers)
                texts.Add("eh " + h.HandlerType + " " + Text(target(h.TryStart), target) + " / " + Text(target(h.HandlerStart), target) + " " + h.CatchType?.FullName);
            return texts;
        }

        private static List<string> Shipped(MethodDefinition method)
        {
            return WithoutMarks(method);
        }

        private static void AssertTheVerifiedChange(ModuleDefinition patched, ModuleDefinition original)
        {
            // The marks, in order.
            Assert.Equal(new[] { 0, 1, 2, 3, 21 }, Marks(CloseRoom(patched)));
            Assert.Equal(new[] { 4, 5 }, Marks(SpawnBot(patched)));
            Assert.Equal(new[] { 6, 7, 8, 9, 8, 14, 8, 22, 8, 15, 8, 16, 23, 8, 17, 18, 19, 20, 8 }, Marks(CreateBot(patched)));   // build 38: 22 and 23
            // Apart from them, the three bodies are the shipped ones (branches, handlers and all).
            Assert.Equal(Shipped(CloseRoom(original)), WithoutMarks(CloseRoom(patched)));
            Assert.Equal(Shipped(SpawnBot(original)), WithoutMarks(SpawnBot(patched)));
            Assert.Equal(Shipped(CreateBot(original)), WithoutMarks(CreateBot(patched)));
            // Where they are: RoomBegin right before RemoveExtraHumans' ldarg.0, RoomEnd right after BalanceTeams.
            var close = CloseRoom(patched).Body.Instructions;
            Instruction remove = close.Single(i => i.Operand is MethodReference m && m.Name == "RemoveExtraHumans");
            Assert.True(IsMark(remove.Previous.Previous.Previous) && (sbyte)remove.Previous.Previous.Previous.Previous.Operand == 0);
            Instruction spawn = close.Single(i => i.Operand is MethodReference m && m.Name == "SpawnBot");
            Assert.Equal(2, close.Count(i => i.Operand is MethodReference m && m.Name == "BalanceTeams"));   // the other is in another branch
            Instruction balance = close.Skip(close.IndexOf(spawn)).First(i => i.Operand is MethodReference m && m.Name == "BalanceTeams");
            Assert.True(IsMark(balance.Next.Next) && (sbyte)balance.Next.Operand == 3);
            Assert.True(IsMark(balance.Previous.Previous.Previous) && (sbyte)balance.Previous.Previous.Previous.Previous.Operand == 2);
            Assert.Equal(OpCodes.Pop, spawn.Next.OpCode);   // the loop body is untouched
            // Review fix: RoomFailed at the start of CloseRoom's own catch (Exception) around the loop: "pop; Mark(21); leave".
            ExceptionHandler roomCatch = CloseRoom(patched).Body.ExceptionHandlers
                .Where(h => h.HandlerType == ExceptionHandlerType.Catch && h.CatchType.FullName == "System.Exception" &&
                            close.IndexOf(h.TryStart) <= close.IndexOf(spawn) && close.IndexOf(spawn) < close.IndexOf(h.TryEnd))
                .OrderBy(h => close.IndexOf(h.TryEnd) - close.IndexOf(h.TryStart)).First();
            Assert.Equal(OpCodes.Pop, roomCatch.HandlerStart.OpCode);
            Assert.True(IsMark(roomCatch.HandlerStart.Next.Next) && (sbyte)roomCatch.HandlerStart.Next.Operand == 21);
            Assert.True(roomCatch.HandlerStart.Next.Next.Next.OpCode.Code == Code.Leave || roomCatch.HandlerStart.Next.Next.Next.OpCode.Code == Code.Leave_S);
            Assert.Equal(1, CloseRoom(patched).Body.ExceptionHandlers.Count(h => h.HandlerType == ExceptionHandlerType.Catch && h.CatchType.FullName == "System.Exception" &&
                                                                                 IsMark(h.HandlerStart.Next?.Next ?? h.HandlerStart)));
            // CreateBotWithProfile: the branch of "humanPlayerComponent?.Profile" (null: ldnull; br) now runs the template mark too.
            var create = CreateBot(patched).Body.Instructions;
            Instruction template = create.Single(i => i.Operand is MethodReference m && m.Name == "GetProfileTemplate");
            Instruction templateMark = template.Previous.Previous;
            Assert.Equal(9, (sbyte)templateMark.Operand);
            Assert.Contains(create, i => i.OpCode.FlowControl == FlowControl.Branch && i.Operand == templateMark);
            Assert.DoesNotContain(create, i => i.Operand == template);
            Assert.False(CreateBot(patched).Body.HasExceptionHandlers);
            // SpawnBot: the bot's end right after its CreateBotWithProfile call, then the shipped ret.
            Instruction createCall = SpawnBot(patched).Body.Instructions.Single(i => i.Operand is MethodReference m && m.Name == "CreateBotWithProfile");
            Assert.True(IsMark(createCall.Next.Next) && createCall.Next.Next.Next.OpCode == OpCodes.Ret);
            Assert.True(IsMark(SpawnBot(patched).Body.Instructions[1]));

            // GetProfileTemplate: the section's read goes through the helper, nothing else changes.
            var shippedRead = ProfileTemplate(original).Body.Instructions.Select(i => Text(i, t => t)).ToList();
            var patchedRead = ProfileTemplate(patched).Body.Instructions.Select(i => Text(i, t => t)).ToList();
            int site = shippedRead.FindIndex(t => t.Contains("GameProfileSection::GetTemplate()"));
            Assert.Equal("callvirt Gameloft.Templates.TObject Game.GameProfileSection::GetTemplate()", shippedRead[site]);
            Assert.Equal("call Gameloft.Templates.TObject Game.McvsBotSpawn::ProfileTemplate(Game.GameProfileSection)", patchedRead[site]);
            shippedRead.RemoveAt(site);
            patchedRead.RemoveAt(site);
            Assert.Equal(shippedRead, patchedRead);
            Assert.Equal(IlPatch.Fingerprint(GetTemplate(original)), IlPatch.Fingerprint(GetTemplate(patched)));

            // The helper.
            TypeDefinition helper = patched.GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType);
            Assert.True(helper.IsNotPublic && helper.IsAbstract && helper.IsSealed);
            Assert.Equal(new[] { "AnyBase", "ForwardKey", "ForwardMark", "Mark", "ProfileTemplate" }, helper.Methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal));
            Assert.Equal(new[] { "hooksMissing:System.Boolean", "key:System.Object", "master:Gameloft.Templates.TObject", "section:Game.GameProfileSection" },
                         helper.Fields.Select(f => f.Name + ":" + f.FieldType.FullName).OrderBy(n => n, StringComparer.Ordinal));
            Assert.True(helper.Fields.All(f => f.IsStatic && f.IsPrivate));
            foreach (string name in new[] { "ForwardKey", "ForwardMark" })
            {
                MethodDefinition forward = helper.Methods.Single(m => m.Name == name);
                Assert.True(forward.IsPrivate && forward.ImplAttributes.HasFlag(Mono.Cecil.MethodImplAttributes.NoInlining));
            }
            Assert.Contains(helper.Methods.Single(m => m.Name == "ForwardMark").Body.Instructions,
                            i => i.Operand is MethodReference m && m.FullName == "System.Void McvsOffline.GameDataHooks::BotSpawnMark(System.Int32)");
            Assert.Contains(helper.Methods.Single(m => m.Name == "ForwardKey").Body.Instructions,
                            i => i.Operand is MethodReference m && m.FullName == "System.Object McvsOffline.GameDataHooks::BotProfileKey(System.Object)");
            foreach (string name in new[] { "Mark", "ProfileTemplate" })
                Assert.Equal("System.Object", Assert.Single(helper.Methods.Single(m => m.Name == name).Body.ExceptionHandlers).CatchType.FullName);
            MethodDefinition read = helper.Methods.Single(m => m.Name == "ProfileTemplate");
            Assert.Equal(2, read.Body.Instructions.Count(i => i.Operand is MethodReference m && m.Name == "Copy" && m.DeclaringType.FullName == BotSpawnPatch.NodeType));
            Assert.Single(read.Body.Instructions, i => i.Operand is MethodReference m && m.FullName == "Gameloft.Templates.TObject Game.GameProfileSection::GetTemplate()");
            Assert.Single(read.Body.Instructions, i => i.Operand is MethodReference m && m.Name == "AnyBase");
            Assert.Equal(new[] { 12, 10, 11, 13, 12 }, read.Body.Instructions.Where(IsMark).Select(i => (int)(sbyte)i.Previous.Operand));
            // Review fix: the kept read is loaded once into a local, tested and copied from there (Mark may clear the field meanwhile).
            Instruction load = Assert.Single(read.Body.Instructions, i => i.OpCode == OpCodes.Ldsfld && i.Operand is FieldReference f && f.Name == "master");
            Assert.Equal(OpCodes.Stloc_2, load.Next.OpCode);
            Assert.Equal(3, read.Body.Variables.Count);
            // Mark clears the cache on RoomBegin, RoomEnd and RoomFailed: three compares that branch to the clearing code.
            MethodDefinition markHelper = helper.Methods.Single(m => m.Name == "Mark");
            Assert.Equal(3, markHelper.Body.Instructions.Count(i => i.OpCode == OpCodes.Stsfld && i.Operand is FieldReference f && f.Name != "hooksMissing"));
            Assert.Contains(markHelper.Body.Instructions, i => i.OpCode == OpCodes.Ldc_I4_S && (sbyte)i.Operand == BotSpawnPatch.MarkRoomFailed);
        }

        [Fact]
        public void TheIlIsTheVerifiedChangeOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            var notes = new List<string>();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), notes, new BotSpawnPatch());
            foreach (string n in notes) output.WriteLine(n);
            Assert.Equal(new[] { "Game.dll" }, patched.Keys);
            Assert.Equal(2, notes.Count);
            Assert.Contains(notes, n => n.Contains("GetProfileTemplate") && n.Contains("TNode.Copy()") && n.Contains("embedded.bots.fastSpawn"));
            Assert.Contains(notes, n => n.Contains("CloseRoom") && n.Contains("SpawnBot") && n.Contains("CreateBotWithProfile") && n.Contains("BotSpawnMark"));
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"])))
            using (var original = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
                AssertTheVerifiedChange(module, original);

            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotSpawnPatch());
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
        public void APatchedGameDllAndAServerWithoutTheHooksAreRefusedAndBothDefaultsHaveThePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> once = RealGamePatchTests.PatchReal(refs, server, null, new BotSpawnPatch());
            string dir = TestEnvironment.NewTempDir("botspawn-repatch");
            foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            File.WriteAllBytes(Path.Combine(dir, "Game.dll"), once["Game.dll"]);
            Assert.Contains("already patched", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(dir, server, null, new BotSpawnPatch())).Message);
            Directory.Delete(dir, true);
            foreach (string hook in new[] { "void BotSpawnMark(", "object BotProfileKey(" })
            {
                byte[] old = FixtureCompiler.Compile("McvsOffline.Server",
                    FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs").Replace("public static " + hook, "public static " + hook.Replace("(", "Old(")));
                string name = hook.Substring(hook.IndexOf(' ') + 1).TrimEnd('(');
                Assert.Contains(name, Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, old, null, new BotSpawnPatch())).Message);
            }
            // The Steam original on Android is refused before anything changes.
            string pc = RealPc.Folder(output);
            if (pc != null)
            {
                string mixed = TestEnvironment.NewTempDir("botspawn-steam-on-android");
                foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(mixed, Path.GetFileName(f)));
                File.Copy(Path.Combine(pc, "Game.dll"), Path.Combine(mixed, "Game.dll"), true);
                Assert.Contains("of build", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(mixed, server, null, new BotSpawnPatch())).Message);
                Directory.Delete(mixed, true);
            }

            Assert.Contains(PatchPlan.For(BuildProfile.Android1_17_32, McvsOffline.Patcher.PatcherOptions.DefaultPatches), p => p is BotSpawnPatch);
            Assert.Contains(PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default), p => p is BotSpawnPatch);
            // Build 36: 'botmercs', 'botpersona', 'botemotes' and 'botloadout' (which needs it) come after it in both default sets.
            Assert.Equal(new[] { "botspawn", "botmercs", "botpersona", "botemotes", "botloadout" }, McvsOffline.Patcher.PatcherOptions.DefaultPatches.Skip(McvsOffline.Patcher.PatcherOptions.DefaultPatches.Length - 5));
            Assert.Equal(new[] { "botspawn", "botmercs", "botpersona", "botemotes", "botloadout" }, PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Select(p => p.Id).Reverse().Take(5).Reverse());
        }

        [Fact]
        public void IlVerifyAcceptsThePatchedMethods()
        {
            string refs = Refs();
            if (refs == null) return;
            RealAdminPagePatchTests.AssertIlVerifyClean(output, refs, "Game.dll", new IlPatch[] { new BotSpawnPatch() },
                new[] { @"\]<CloseRoom>d__86\.MoveNext$", @"\]Game\.GameMatchmakingComponent\.SpawnBot$", @"\]Game\.MultiplayerComponent\.(CreateBotWithProfile|GetProfileTemplate)$" }, 4,
                "d__86::MoveNext", "GameMatchmakingComponent::SpawnBot", "MultiplayerComponent::CreateBotWithProfile", "MultiplayerComponent::GetProfileTemplate",
                "McvsBotSpawn::Mark", "McvsBotSpawn::ProfileTemplate", "McvsBotSpawn::AnyBase", "McvsBotSpawn::ForwardMark", "McvsBotSpawn::ForwardKey");
        }

        /// <summary>
        /// Review fix (build 35): ILVerify of the Steam Game.dll patched with 'botspawn' alone, as the Android test above: the four
        /// changed methods verify before and after (the helper too: no finding names it), and the whole assembly has the shipped
        /// findings afterwards (RealPcPatchTests checks the whole default set the same way).
        /// </summary>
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
            Dictionary<string, byte[]> images = RealPc.Patch(pc, server, null, BuildProfile.PcSteam6372049, new BotSpawnPatch());
            string dir = TestEnvironment.NewTempDir("pc-botspawn-ilverify");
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
                    "-i", @"\]<CloseRoom>d__\d+\.MoveNext$",   // ILVerify names a nested type without its declaring one
                    "-i", @"\]Game\.GameMatchmakingComponent\.SpawnBot$",
                    "-i", @"\]Game\.MultiplayerComponent\.(CreateBotWithProfile|GetProfileTemplate)$",
                    "--statistics",
                }).ToList();
                foreach (string file in new[] { shipped, patchedFile })
                {
                    var (exit, text) = RealAdminPagePatchTests.IlVerify(tool, file, references, arguments);
                    output.WriteLine((file == patchedFile ? "patched: " : "original: ") + text.Trim());
                    Assert.True(exit == 0, "ilverify exit code " + exit + ":\n" + text);
                    Assert.Contains("Methods verified: 4", text);
                }
                List<string> before = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, shipped, references, system).Text);
                List<string> after = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, system).Text);
                output.WriteLine("whole assembly: " + before.Count + " shipped findings, " + after.Count + " after patching");
                Assert.Equal(before, after);
                Assert.DoesNotContain(after, l => l.Contains("McvsBotSpawn") || l.Contains("CloseRoom") || l.Contains("SpawnBot") ||
                                                  l.Contains("CreateBotWithProfile") || l.Contains("GetProfileTemplate"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        // ------------------------------------------------------------------------------------------------ execution

        /// <summary>The patched GetProfileTemplate, the helper and the hooks in one load context, with sections built from uninitialised objects.</summary>
        private sealed class Bots : IDisposable
        {
            public readonly GameContext Game;
            public readonly Reader Reader;
            public readonly List<string> Lines = new List<string>();
            private readonly Type sectionType, profileType, helper, hooks;
            private readonly object multiplayer;
            private readonly MethodInfo getProfileTemplate, mark;

            public Bots(string folder, Dictionary<string, byte[]> patched, byte[] server)
            {
                Game = new GameContext(folder, patched, server);
                Reader = new Reader(Game);
                Assembly game = Game.Get("Game");
                sectionType = game.GetType(BotSpawnPatch.SectionType, true);
                profileType = game.GetType("Game.PlayerProfileComponent", true);
                Type multiplayerType = game.GetType(BotSpawnPatch.MultiplayerType, true);
                multiplayer = RuntimeHelpers.GetUninitializedObject(multiplayerType);
                getProfileTemplate = multiplayerType.GetMethod("GetProfileTemplate", All);
                helper = game.GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType);
                mark = helper?.GetMethod("Mark", All);
                if (server != null)
                {
                    hooks = Game.Get("McvsOffline.Server").GetType("McvsOffline.GameDataHooks", true);
                    hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(l => { lock (Lines) Lines.Add(l); }) });
                }
            }

            public object Section(string text)
            {
                object section = RuntimeHelpers.GetUninitializedObject(sectionType);
                sectionType.GetField("profileString", All).SetValue(section, text);
                return section;
            }

            public object Profile(object section)
            {
                object profile = RuntimeHelpers.GetUninitializedObject(profileType);
                profileType.GetField("gameProfileSection", All).SetValue(profile, section);
                return profile;
            }

            /// <summary>What CreateBotWithProfile gets for a bot of this human: the patched GetProfileTemplate(profile).</summary>
            public object Template(object profile)
            {
                try
                {
                    return getProfileTemplate.Invoke(multiplayer, new[] { profile });
                }
                catch (TargetInvocationException ex)
                {
                    throw ex.InnerException;
                }
            }

            public void Mark(int point)
            {
                mark.Invoke(null, new object[] { point });
            }

            public object Master { get { return helper.GetField("master", All).GetValue(null); } }

            public bool HooksMissing { get { return (bool)helper.GetField("hooksMissing", All).GetValue(null); } }

            public int TemplateReads { get { return (int)hooks.GetProperty("TemplateReads").GetValue(null); } }

            public void FastSpawn(bool on)
            {
                hooks.GetMethod("ConfigureBotSpawn").Invoke(null, new object[] { on });
            }

            public string Status { get { return (string)hooks.GetMethod("Describe").Invoke(null, null); } }

            public void Dispose()
            {
                Game.Dispose();
            }
        }

        private static Dictionary<string, byte[]> Patched(string refs, byte[] server)
        {
            return RealGamePatchTests.PatchReal(refs, server, null, new TemplatesPatch(), new BotSpawnPatch());
        }

        /// <summary>The shipped code's tree of <paramref name="text"/> (an unpatched context), or the exception it throws.</summary>
        private static string ShippedTree(string folder, string text)
        {
            using (var game = new GameContext(folder, new Dictionary<string, byte[]>(), null))
                return new Reader(game).Outcome(text);
        }

        private static void AssertNothingShared(Reader reader, IList<object> trees)
        {
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (object tree in trees)
            {
                HashSet<object> nodes = reader.Nodes(tree);
                Assert.False(seen.Overlaps(nodes), "two trees share a node");
                seen.UnionWith(nodes);
            }
        }

        [Fact]
        public void TheBotsOfOneRoomShareOneReadAndEachGetsItsOwnCopyEqualToTheShippedRead()
        {
            string refs = Refs();
            if (refs == null) return;
            List<string> keys = RealTemplatesPatchTests.UnlockKeys();
            string text = RealTemplatesPatchTests.UnlockAllProfile(keys);
            string shipped = ShippedTree(refs, text);
            byte[] server = Server();
            using (var bots = new Bots(refs, Patched(refs, server), server))
            {
                object profile = bots.Profile(bots.Section(text));
                bots.Mark(BotSpawnPatch.MarkRoomBegin);
                var trees = new List<object>();
                for (int i = 0; i < 7; i++)
                {
                    bots.Mark(BotSpawnPatch.MarkBotBegin);
                    trees.Add(bots.Template(profile));
                    bots.Mark(BotSpawnPatch.MarkBotEnd);
                }
                object master = bots.Master;
                Assert.NotNull(master);
                Assert.Equal(1, bots.TemplateReads);                 // one read of the text for the seven bots
                foreach (object tree in trees) Assert.Equal(shipped, bots.Reader.Describe(tree));
                AssertNothingShared(bots.Reader, trees.Concat(new[] { master }).ToList());
                Assert.True(bots.Reader.Nodes(master).Count > 40000);
                // A bot that changes its tree changes no other bot's, nor the next copy.
                object first = bots.Reader.Child(trees[0], 0);
                first.GetType().GetMethod("RemoveSelf").Invoke(first, null);
                Assert.NotEqual(shipped, bots.Reader.Describe(trees[0]));
                Assert.Equal(shipped, bots.Reader.Describe(trees[1]));
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(1, bots.TemplateReads);
                bots.Mark(BotSpawnPatch.MarkRoomEnd);
                Assert.Null(bots.Master);                            // nothing kept after the room

                string line = Assert.Single(bots.Lines, l => l.StartsWith("bots: CloseRoom 1 spawned 7 bots in ", StringComparison.Ordinal));
                output.WriteLine(line);
                Assert.Contains("profile template: 1 read of a " + text.Length + "-char text (", line);
                Assert.Contains(", 1 check (", line);
                Assert.Contains(", 8 copies of the shared read (", line);
                Assert.Contains("embedded.bots.fastSpawn: the bots share one read, each gets its own copy", line);
                Assert.Contains("the game's reads of the profile text ", line);
                Assert.Contains("copies of the kept read (TNode.Copy) ", line);
                Assert.Contains("(patch 'botspawn')", line);
                string status = bots.Status;
                Assert.Contains("; bot spawns: 1 CloseRoom, 7 bots, ", status);
                Assert.Contains("profile template reads 1, copies of the shared read 8; embedded.bots.fastSpawn true", status);

                // A new room reads again (the cache was emptied), once.
                bots.Mark(BotSpawnPatch.MarkRoomBegin);
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(2, bots.TemplateReads);
                bots.Mark(BotSpawnPatch.MarkRoomEnd);
            }
        }

        [Fact]
        public void ACopyCostsLessThanARead()
        {
            string refs = Refs();
            if (refs == null) return;
            string text = RealTemplatesPatchTests.UnlockAllProfile(RealTemplatesPatchTests.UnlockKeys());
            byte[] server = Server();
            double read, copy;
            using (var bots = new Bots(refs, Patched(refs, server), server))
            {
                object master = bots.Reader.Read(text);
                MethodInfo copyMethod = master.GetType().GetMethod("Copy");
                // Build 36: interleaved, best of 9 (with the suite's other tests in parallel on a 4-core machine, two back-to-back
                // best-of-5 series could see different loads and flip the comparison; alone the ratio is 57-74 %).
                read = copy = double.MaxValue;
                for (int i = 0; i < 9; i++)
                {
                    read = Math.Min(read, Best(() => bots.Reader.Read(text), 1));
                    copy = Math.Min(copy, Best(() => copyMethod.Invoke(master, null), 1));
                }
            }
            output.WriteLine(string.Format(CultureInfo.InvariantCulture, "the {0}-char unlock-all profile on net8, best of 9 interleaved: a read {1:F1} ms ('templates' applied), a TNode.Copy of it {2:F1} ms ({3:F0}% of a read)",
                                           text.Length, read, copy, 100 * copy / read));
            Assert.True(copy < read, "copy " + copy + " ms, read " + read + " ms");
        }

        private static double Best(Action action, int reps)
        {
            double best = double.MaxValue;
            for (int i = 0; i < reps; i++)
            {
                var sw = Stopwatch.StartNew();
                action();
                best = Math.Min(best, sw.Elapsed.TotalMilliseconds);
            }
            return best;
        }

        [Fact]
        public void EdgeCasesAndRandomDocumentsGiveTheShippedTreeOrExceptionToEveryBotOfARoom()
        {
            string refs = Refs();
            if (refs == null) return;
            List<KeyValuePair<string, string>> cases = RealTemplatesPatchTests.EdgeCases().Concat(RealTemplatesPatchTests.RandomCases(200, 35)).ToList();
            cases.Add(new KeyValuePair<string, string>("empty layers", "{\"@version\":\"0.1\",\"@layers\":[],\"$default\":{\"a\":1}}"));
            // Review fix: Newtonsoft's JsonTextReader also takes single-quoted names; the hook's scan finds them too.
            cases.Add(new KeyValuePair<string, string>("single-quoted layers", "{'@version':'0.1','@layers':[],'$default':{'a':1}}"));
            cases.Add(new KeyValuePair<string, string>("not a template", "null"));
            cases.Add(new KeyValuePair<string, string>("empty object", "{}"));
            cases.Add(new KeyValuePair<string, string>("blank", "  "));
            List<string> shipped;
            using (var game = new GameContext(refs, new Dictionary<string, byte[]>(), null))
            {
                var reader = new Reader(game);
                shipped = cases.Select(c => c.Value.Trim().Length == 0 || c.Value == "null" || c.Value == "{}" ? "null" : reader.Outcome(c.Value)).ToList();
            }
            byte[] server = Server();
            int kept = 0, notKept = 0;
            using (var bots = new Bots(refs, Patched(refs, server), server))
            {
                for (int c = 0; c < cases.Count; c++)
                {
                    object profile = bots.Profile(bots.Section(cases[c].Value));
                    bots.Mark(BotSpawnPatch.MarkRoomBegin);
                    var trees = new List<object>();
                    for (int bot = 0; bot < 3; bot++)
                    {
                        string outcome;
                        try
                        {
                            object tree = bots.Template(profile);
                            if (tree != null) trees.Add(tree);
                            outcome = bots.Reader.Describe(tree);
                        }
                        catch (Exception ex)
                        {
                            outcome = "throws " + ex.GetType().FullName + ": " + ex.Message;
                        }
                        Assert.True(shipped[c] == outcome, cases[c].Key + ", bot " + bot + ": " + cases[c].Value + "\nshipped:\n" + shipped[c] + "\nin a room:\n" + outcome);
                    }
                    if (cases[c].Key.EndsWith("layers", StringComparison.Ordinal)) Assert.Null(bots.Master);   // @layers: never kept
                    if (bots.Master != null) kept++;
                    else if (trees.Count > 0) notKept++;
                    AssertNothingShared(bots.Reader, bots.Master == null ? trees : trees.Concat(new[] { bots.Master }).ToList());
                    bots.Mark(BotSpawnPatch.MarkRoomEnd);
                }
            }
            output.WriteLine(cases.Count + " documents: " + kept + " kept for the room, " + notKept + " read by every bot (a declared base or @layers), the rest throw or are no template");
            Assert.True(kept > cases.Count / 2, kept + " kept");
            Assert.True(notKept >= 3, notKept + " not kept");   // the local @base edge case, the empty @layers in both quotes
        }

        [Fact]
        public void OutsideARoomWithTheSwitchOffOnAnotherThreadOrForAnotherTextEveryBotGetsTheGamesRead()
        {
            string refs = Refs();
            if (refs == null) return;
            string text = RealTemplatesPatchTests.UnlockAllProfile(RealTemplatesPatchTests.UnlockKeys(), 120000);
            string shipped = ShippedTree(refs, text);
            byte[] server = Server();
            using (var bots = new Bots(refs, Patched(refs, server), server))
            {
                object section = bots.Section(text);
                object profile = bots.Profile(section);
                // No room: a bot spawned outside CloseRoom's loop.
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(2, bots.TemplateReads);
                Assert.Null(bots.Master);

                // A room on another thread: this thread's bots read.
                var other = new Thread(() => bots.Mark(BotSpawnPatch.MarkRoomBegin));
                other.Start();
                other.Join();
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(3, bots.TemplateReads);
                Assert.Null(bots.Master);

                // The switch off: every bot of a room reads.
                bots.FastSpawn(false);
                bots.Mark(BotSpawnPatch.MarkRoomBegin);
                for (int i = 0; i < 3; i++) Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(6, bots.TemplateReads);
                Assert.Null(bots.Master);
                bots.Mark(BotSpawnPatch.MarkRoomEnd);
                string off = bots.Lines.Last(l => l.StartsWith("bots: CloseRoom", StringComparison.Ordinal));
                output.WriteLine(off);
                Assert.Contains("profile template: 3 reads of a " + text.Length + "-char text (", off);
                Assert.Contains("0 copies", off);
                Assert.Contains("embedded.bots.fastSpawn false: the game's read for every bot", off);
                bots.FastSpawn(true);

                // A changed text (a new string: the profile was saved or loaded) or another human's section: read again, then kept.
                bots.Mark(BotSpawnPatch.MarkRoomBegin);
                bots.Template(profile);
                Assert.Same(section, Field(bots, "section"));
                string changed = text.Replace("\"Xp\":105200", "\"Xp\":105201");
                section.GetType().GetField("profileString", All).SetValue(section, changed);
                object afterChange = bots.Template(profile);
                Assert.Equal(8, bots.TemplateReads);
                Assert.Contains("Int64 105201", bots.Reader.Describe(afterChange));
                object other2 = bots.Profile(bots.Section(text));
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(other2)));
                Assert.Equal(9, bots.TemplateReads);
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(other2)));
                Assert.Equal(9, bots.TemplateReads);
                bots.Mark(BotSpawnPatch.MarkRoomEnd);
            }
        }

        /// <summary>
        /// Review fixes: a room that never ended (no RoomEnd: an exception in the loop) does not keep its read into the next room
        /// (RoomBegin alone empties the cache), and CloseRoom's catch (RoomFailed) ends the room and empties it too.
        /// </summary>
        [Fact]
        public void ARoomBeginAloneOrCloseRoomsCatchEmptiesTheKeptRead()
        {
            string refs = Refs();
            if (refs == null) return;
            string text = RealTemplatesPatchTests.UnlockAllProfile(RealTemplatesPatchTests.UnlockKeys(), 120000);
            string shipped = ShippedTree(refs, text);
            byte[] server = Server();
            using (var bots = new Bots(refs, Patched(refs, server), server))
            {
                object profile = bots.Profile(bots.Section(text));
                bots.Mark(BotSpawnPatch.MarkRoomBegin);
                bots.Template(profile);
                object first = bots.Master;
                Assert.NotNull(first);
                Assert.Equal(1, bots.TemplateReads);
                bots.Mark(BotSpawnPatch.MarkRoomBegin);              // the next room, the first never ended
                Assert.Null(bots.Master);
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(2, bots.TemplateReads);                 // read again, not copied from the old room's read
                object second = bots.Master;
                Assert.NotNull(second);
                Assert.NotSame(first, second);
                Assert.Contains(bots.Lines, l => l.StartsWith("bots: CloseRoom 1 spawned ", StringComparison.Ordinal) && l.Contains("no end seen"));

                bots.Mark(BotSpawnPatch.MarkBotBegin);
                bots.Mark(BotSpawnPatch.MarkRoomFailed);             // CloseRoom's catch: the loop threw
                Assert.Null(bots.Master);
                string failed = Assert.Single(bots.Lines, l => l.StartsWith("bots: CloseRoom 2 spawned ", StringComparison.Ordinal));
                output.WriteLine(failed);
                Assert.Contains(" up to an exception the game caught in CloseRoom", failed);
                // After it, this thread has no room: a later bot (FillWithBots) gets the game's read and nothing is kept.
                Assert.Equal(shipped, bots.Reader.Describe(bots.Template(profile)));
                Assert.Equal(3, bots.TemplateReads);
                Assert.Null(bots.Master);
                bots.Mark(BotSpawnPatch.MarkRoomFailed);             // a catch without a room: nothing
                Assert.Equal(2, bots.Lines.Count(l => l.StartsWith("bots: CloseRoom ", StringComparison.Ordinal) && l.Contains(" spawned ")));
            }
        }

        private static object Field(Bots bots, string name)
        {
            return bots.Game.Get("Game").GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType).GetField(name, All).GetValue(null);
        }

        [Fact]
        public void WithoutTheServerDllEveryBotGetsTheGamesReadAndTheMarksDoNothing()
        {
            string refs = Refs();
            if (refs == null) return;
            string text = RealTemplatesPatchTests.UnlockAllProfile(RealTemplatesPatchTests.UnlockKeys(), 120000);
            string shipped = ShippedTree(refs, text);
            using (var bots = new Bots(refs, Patched(refs, Server()), null))
            {
                object profile = bots.Profile(bots.Section(text));
                bots.Mark(BotSpawnPatch.MarkRoomBegin);
                Assert.True(bots.HooksMissing);
                object a = bots.Template(profile), b = bots.Template(profile);
                Assert.Equal(shipped, bots.Reader.Describe(a));
                Assert.Equal(shipped, bots.Reader.Describe(b));
                AssertNothingShared(bots.Reader, new[] { a, b });
                Assert.Null(bots.Master);
                bots.Mark(BotSpawnPatch.MarkRoomEnd);
            }
        }
    }
}
