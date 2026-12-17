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
    /// Patch 'botemotes' (build 36 part 3) on the player's REAL Game.dll: the fingerprints of the three emote methods the host relies on
    /// (<c>SendEmote</c>, <c>SendEmoteRequest</c>, <c>BroadcastEmote</c>) on Android 1.17.32 and Steam 1.17.30; no game method changes
    /// (every method of the file patched with 'botpersona' alone is unchanged); the helper's handlers (latch read first), forwarder and
    /// accessors; the refusals (an already patched Game.dll, no 'botpersona' before it, a server without the hook, the Steam file on
    /// Android); both default sets; ILVerify on both builds (the helper verifies, the whole assembly keeps its findings); the handlers
    /// executed on net8 with and without the server DLL; the reflection contract: every accessor binds, the <c>Emote</c> enum's names and
    /// values, the event args' fields, every handler binds (<c>Delegate.CreateDelegate</c>) to the real handler type of its event, and the
    /// subscriptions add and remove our handlers on real objects.
    /// Skipped without the game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1 (Steam: MCVS_REQUIRE_PC=1).
    /// </summary>
    [Collection("GameHooks")]
    public class RealBotEmotesPatchTests
    {
        private readonly ITestOutputHelper output;

        public RealBotEmotesPatchTests(ITestOutputHelper output)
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

        /// <summary>The server fixture: both hook files ('botemotes' needs 'botpersona' in the same run).</summary>
        private static byte[] Server(string emotes = null)
        {
            return FixtureCompiler.Compile("McvsOffline.Server", FixtureCompiler.RepoSource("hosts", "embedded", "BotPersonaHooks.cs"),
                                           emotes ?? FixtureCompiler.RepoSource("hosts", "embedded", "BotEmoteHooks.cs"));
        }

        private static IEnumerable<MethodDefinition> EmoteMethods(ModuleDefinition game, string name) =>
            game.GetType(BotEmotesPatch.EmoteType).Methods.Where(m => m.Name == name);

        private void AssertFingerprints(ModuleDefinition game, bool pc, string build)
        {
            string send = IlPatch.Fingerprint(EmoteMethods(game, "SendEmote").Single()), request = IlPatch.Fingerprint(EmoteMethods(game, "SendEmoteRequest").Single()),
                   broadcast = IlPatch.Fingerprint(EmoteMethods(game, "BroadcastEmote").Single());
            output.WriteLine(build + ": SendEmote " + send + ", SendEmoteRequest " + request + ", BroadcastEmote " + broadcast);
            Assert.Equal(pc ? BotEmotesPatch.PcSendEmoteFingerprint : BotEmotesPatch.SendEmoteFingerprint, send);
            Assert.Equal(pc ? BotEmotesPatch.PcSendEmoteRequestFingerprint : BotEmotesPatch.SendEmoteRequestFingerprint, request);
            Assert.Equal(pc ? BotEmotesPatch.PcBroadcastEmoteFingerprint : BotEmotesPatch.BroadcastEmoteFingerprint, broadcast);
        }

        [Fact]
        public void TheEmoteMethodsHaveTheVerifiedFingerprintsOnBothBuilds()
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

        // ------------------------------------------------------------------------------------------------ what the patch adds

        /// <summary>
        /// <paramref name="withEmotes"/> (patched with 'botpersona' and 'botemotes') against <paramref name="personaOnly"/> (patched with
        /// 'botpersona' alone): every game type's every method is the same IL; the only new type is the helper, as specified.
        /// </summary>
        private void AssertOnlyTheHelperIsAdded(ModuleDefinition withEmotes, ModuleDefinition personaOnly)
        {
            int methods = 0;
            foreach (TypeDefinition type in personaOnly.GetTypes())
            {
                TypeDefinition same = withEmotes.GetType(type.FullName);
                Assert.NotNull(same);
                foreach (MethodDefinition m in type.Methods.Where(m => m.HasBody))
                {
                    MethodDefinition other = same.Methods.Single(x => x.FullName == m.FullName);
                    Assert.True(IlPatch.Fingerprint(m) == IlPatch.Fingerprint(other), m.FullName + " changed");
                    methods++;
                }
            }
            output.WriteLine(methods + " methods unchanged");
            Assert.Equal(new[] { BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType },
                         withEmotes.GetTypes().Select(t => t.FullName).Except(personaOnly.GetTypes().Select(t => t.FullName)));
            TypeDefinition helper = withEmotes.GetType(BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType);
            Assert.True(helper.IsNotPublic && helper.IsAbstract && helper.IsSealed);
            Assert.Equal(new[] { "hooksMissing" }, helper.Fields.Select(f => f.Name));
            Assert.Equal(new[] { "ForwardEvent" }.Concat(BotEmotesPatch.HandlerNames).Concat(BotEmotesPatch.AccessorNames), helper.Methods.Select(m => m.Name));
            MethodDefinition forward = helper.Methods.Single(m => m.Name == "ForwardEvent");
            Assert.True(forward.NoInlining);
            MethodReference target = (MethodReference)forward.Body.Instructions.Single(i => i.OpCode == OpCodes.Call).Operand;
            Assert.Equal(BotEmotesPatch.HooksType + "::" + BotEmotesPatch.EventHook, target.DeclaringType.FullName + "::" + target.Name);
            Assert.Equal("McvsOffline.Server", target.DeclaringType.Scope.Name);
            for (int k = 0; k < BotEmotesPatch.HandlerNames.Length; k++)
            {
                MethodDefinition h = helper.Methods.Single(m => m.Name == BotEmotesPatch.HandlerNames[k]);
                Assert.True(h.IsPrivate && h.IsStatic && h.Parameters.Count == 2);
                Assert.Single(h.Body.ExceptionHandlers);
                Assert.Equal(OpCodes.Ldsfld, h.Body.Instructions[0].OpCode);   // the latch is read first
                Assert.Contains(h.Body.Instructions, i => i.OpCode == OpCodes.Stsfld && ((FieldReference)i.Operand).Name == "hooksMissing");
                Assert.Contains(h.Body.Instructions, i => i.OpCode == OpCodes.Ldc_I4 && (int)i.Operand == k + 1);   // its kind
                Assert.Contains(h.Body.Instructions, i => i.OpCode == OpCodes.Call && i.Operand == forward);
            }
            foreach (string name in BotEmotesPatch.AccessorNames)
            {
                MethodDefinition accessor = helper.Methods.Single(m => m.Name == name);
                Assert.True(accessor.IsPublic && accessor.IsStatic, name);
                Assert.Equal("System.Object", accessor.Parameters[0].ParameterType.FullName);
                Assert.Equal(OpCodes.Castclass, accessor.Body.Instructions[1].OpCode);
                Assert.Empty(accessor.Body.ExceptionHandlers);
                // Only the subscriptions refer to a handler; the send is SendEmote's only call site.
                bool subscribes = name.StartsWith("Hook", StringComparison.Ordinal) || name.StartsWith("Unhook", StringComparison.Ordinal);
                Assert.Equal(subscribes, accessor.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldftn));
                Assert.Equal(name == "SendEmote", accessor.Body.Instructions.Any(i => i.Operand is MethodReference r && r.Name == "SendEmote"));
            }
            // The GS World gets the five routed events, the player's World only the emote event; each one added, then removed.
            MethodDefinition hookWorld = helper.Methods.Single(m => m.Name == "HookWorld"), unhookWorld = helper.Methods.Single(m => m.Name == "UnhookWorld");
            Assert.Equal(new[] { "OnDeath", "OnDamage", "OnEmoteSpawned", "OnEmoteUnspawned", "OnEmoteBroadcast" },
                         hookWorld.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldftn).Select(i => ((MethodReference)i.Operand).Name));
            Assert.Equal(5, hookWorld.Body.Instructions.Count(i => i.Operand is GenericInstanceMethod g && g.Name == "AddHandler"));
            Assert.Equal(5, unhookWorld.Body.Instructions.Count(i => i.Operand is GenericInstanceMethod g && g.Name == "RemoveHandler"));
            Assert.Equal(new[] { "OnEmoteSeen" }, helper.Methods.Single(m => m.Name == "HookSeen").Body.Instructions.Where(i => i.OpCode == OpCodes.Ldftn)
                                                       .Select(i => ((MethodReference)i.Operand).Name));
            Assert.Equal(new[] { "CharacterDeathEvent", "DamageEvent", "CharacterEmoteSpawnedEvent", "CharacterEmoteUnspawnedEvent", "CharacterEmoteEvent" },
                         hookWorld.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldsfld).Select(i => ((FieldReference)i.Operand).Name));
        }

        [Fact]
        public void ThePatchAddsOnlyTheHelperOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            var notes = new List<string>();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), notes, new BotPersonaPatch(), new BotEmotesPatch());
            Dictionary<string, byte[]> persona = RealGamePatchTests.PatchReal(refs, Server(), null, new BotPersonaPatch());
            foreach (string n in notes) output.WriteLine(n);
            Assert.Equal(new[] { "Game.dll" }, patched.Keys);
            Assert.Equal(4 + 2, notes.Count);
            Assert.Contains(notes, n => n.Contains("McvsBotEmotes") && n.Contains("only from patch 'botpersona''s tick") && n.Contains("embedded.bots.emotes"));
            Assert.Contains(notes, n => n.Contains("SendEmote") && n.Contains("unchanged") && n.Contains("3 emotes per 2 s"));
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"])))
            using (var personaOnly = ModuleDefinition.ReadModule(new MemoryStream(persona["Game.dll"])))
                AssertOnlyTheHelperIsAdded(module, personaOnly);

            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotPersonaPatch(), new BotEmotesPatch());
            Dictionary<string, byte[]> steamPersona = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotPersonaPatch());
            ReaderParameters reader = RealPc.Reader(pc, PcHookServer.WriteToTempFolder());
            using (reader.AssemblyResolver)
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(steam["Game.dll"]), reader))
            using (var personaOnly = ModuleDefinition.ReadModule(new MemoryStream(steamPersona["Game.dll"]), reader))
            {
                TestEnvironment.AssertPcCorlib(module);
                AssertOnlyTheHelperIsAdded(module, personaOnly);
            }
        }

        [Fact]
        public void APatchedGameDllNoPersonaPatchAndAServerWithoutTheHookAreRefusedAndBothDefaultsHaveThePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> once = RealGamePatchTests.PatchReal(refs, server, null, new BotPersonaPatch(), new BotEmotesPatch());
            string dir = TestEnvironment.NewTempDir("botemotes-repatch");
            foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            File.WriteAllBytes(Path.Combine(dir, "Game.dll"), once["Game.dll"]);
            Assert.Contains("already patched", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(dir, server, null, new BotEmotesPatch())).Message);
            Directory.Delete(dir, true);
            // Without 'botpersona' (its tick sends the emotes) earlier in the same run.
            Assert.Contains("needs patch 'botpersona'", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, server, null, new BotEmotesPatch())).Message);
            Assert.Contains("needs patch 'botpersona'",
                            Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, server, null, new BotEmotesPatch(), new BotPersonaPatch())).Message);
            // A server without the hook.
            byte[] old = Server(FixtureCompiler.RepoSource("hosts", "embedded", "BotEmoteHooks.cs").Replace("public static void BotEmoteEvent(", "public static void BotEmoteEventOld("));
            Assert.Contains("BotEmoteEvent", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, old, null, new BotPersonaPatch(), new BotEmotesPatch())).Message);
            string pc = RealPc.Folder(output);
            if (pc != null)
            {
                string mixed = TestEnvironment.NewTempDir("botemotes-steam-on-android");
                foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(mixed, Path.GetFileName(f)));
                File.Copy(Path.Combine(pc, "Game.dll"), Path.Combine(mixed, "Game.dll"), true);
                Assert.Contains("of build", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(mixed, server, null, new BotEmotesPatch())).Message);
                Directory.Delete(mixed, true);
            }

            Assert.Contains(PatchPlan.For(BuildProfile.Android1_17_32, McvsOffline.Patcher.PatcherOptions.DefaultPatches), p => p is BotEmotesPatch);
            Assert.Contains(PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default), p => p is BotEmotesPatch);
            // Build 36 part 4: 'botloadout' follows it in both default sets.
            Assert.Equal(new[] { "botemotes", "botloadout" }, McvsOffline.Patcher.PatcherOptions.DefaultPatches.Skip(McvsOffline.Patcher.PatcherOptions.DefaultPatches.Length - 2));
            Assert.Equal(new[] { "botemotes", "botloadout" }, PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Select(p => p.Id).Reverse().Take(2).Reverse());
            Assert.Equal(28, PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Count);
            // With the other build-36 patches (all change Game.dll): all apply, in the default order.
            Dictionary<string, byte[]> all = RealGamePatchTests.PatchReal(refs, RealAdminPagePatchTests.GameBclServer(refs), null, new BotMercsPatch(), new BotPersonaPatch(), new BotEmotesPatch());
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(all["Game.dll"])))
            {
                Assert.NotNull(module.GetType(BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType));
                Assert.NotNull(module.GetType(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType));
                Assert.NotNull(module.GetType(BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType));
            }
        }

        /// <summary>The helper's methods: the forwarder, the handlers and the accessors.</summary>
        private static int HelperMethods => 1 + BotEmotesPatch.HandlerNames.Length + BotEmotesPatch.AccessorNames.Length;

        [Fact]
        public void IlVerifyAcceptsTheHelperAndTheAssemblyKeepsItsFindings()
        {
            string refs = Refs();
            if (refs == null) return;
            string tool = RealAdminPagePatchTests.IlVerifyTool();
            Assert.NotNull(tool ?? (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1" ? null : "skip"));
            if (tool == null) return;
            byte[] serverImage = RealAdminPagePatchTests.GameBclServer(refs);
            Dictionary<string, byte[]> both = RealGamePatchTests.PatchReal(refs, serverImage, null, new BotPersonaPatch(), new BotEmotesPatch());
            Dictionary<string, byte[]> persona = RealGamePatchTests.PatchReal(refs, serverImage, null, new BotPersonaPatch());
            string dir = TestEnvironment.NewTempDir("botemotes-ilverify");
            try
            {
                string patchedFile = Path.Combine(dir, "Game.dll"), personaFile = Path.Combine(dir, "persona", "Game.dll"), serverFile = Path.Combine(dir, "McvsOffline.Server.dll");
                Directory.CreateDirectory(Path.GetDirectoryName(personaFile));
                File.WriteAllBytes(patchedFile, both["Game.dll"]);
                File.WriteAllBytes(personaFile, persona["Game.dll"]);
                File.WriteAllBytes(serverFile, serverImage);
                var references = Directory.GetFiles(refs, "*.dll").Where(f => Path.GetFileName(f) != "Game.dll").Concat(new[] { serverFile }).ToList();
                var (exit, text) = RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, new[] { "-i", @"\]Game\.McvsBotEmotes\..*$", "--statistics" });
                output.WriteLine("helper: " + text.Trim());
                Assert.True(exit == 0, "ilverify exit code " + exit + ":\n" + text);
                Assert.Contains("Methods verified: " + HelperMethods, text);
                List<string> before = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, personaFile, references, new string[0]).Text);
                List<string> after = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, new string[0]).Text);
                output.WriteLine("whole assembly: " + before.Count + " findings with 'botpersona', " + after.Count + " with 'botpersona' and 'botemotes'");
                Assert.Equal(before, after);
                Assert.DoesNotContain(after, l => l.Contains("McvsBotEmotes"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void IlVerifyAcceptsTheHelperOnPc()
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
            Dictionary<string, byte[]> both = RealPc.Patch(pc, server, null, BuildProfile.PcSteam6372049, new BotPersonaPatch(), new BotEmotesPatch());
            Dictionary<string, byte[]> persona = RealPc.Patch(pc, server, null, BuildProfile.PcSteam6372049, new BotPersonaPatch());
            string dir = TestEnvironment.NewTempDir("pc-botemotes-ilverify");
            try
            {
                string patchedFile = Path.Combine(dir, "Game.dll"), personaFile = Path.Combine(dir, "persona", "Game.dll"), serverFile = Path.Combine(dir, "McvsOffline.Server.dll");
                Directory.CreateDirectory(Path.GetDirectoryName(personaFile));
                File.WriteAllBytes(patchedFile, both["Game.dll"]);
                File.WriteAllBytes(personaFile, persona["Game.dll"]);
                File.WriteAllBytes(serverFile, server);
                string[] net452 = { "mscorlib", "System", "System.Core", "System.Net.Http", "System.Xml", "System.Xml.Linq", "System.IO.Compression",
                                    "System.Windows.Forms", "System.Drawing", "System.Runtime.Serialization", "System.Data", "System.Numerics" };
                var references = net452.Select(n => Path.Combine(TestEnvironment.Net452Refs, n + ".dll"))
                    .Concat(RealPc.ManagedAssemblies(pc).Where(f => Path.GetFileName(f) != "Game.dll"))
                    .Concat(new[] { serverFile }).ToList();
                var system = new[] { "--system-module", "mscorlib" };
                var helperRun = RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, system.Concat(new[] { "-i", @"\]Game\.McvsBotEmotes\..*$", "--statistics" }).ToList());
                output.WriteLine("helper: " + helperRun.Text.Trim());
                Assert.True(helperRun.Exit == 0, "ilverify exit code " + helperRun.Exit + ":\n" + helperRun.Text);
                Assert.Contains("Methods verified: " + HelperMethods, helperRun.Text);
                List<string> before = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, personaFile, references, system).Text);
                List<string> after = RealAdminPagePatchTests.Findings(RealAdminPagePatchTests.IlVerify(tool, patchedFile, references, system).Text);
                output.WriteLine("whole assembly: " + before.Count + " findings with 'botpersona', " + after.Count + " with 'botpersona' and 'botemotes'");
                Assert.Equal(before, after);
                Assert.DoesNotContain(after, l => l.Contains("McvsBotEmotes"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        // ------------------------------------------------------------------------------------------------ execution

        [Fact]
        public void TheHandlersCallTheHostAndWithoutTheServerTheGameRunsAsShipped()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), null, new BotPersonaPatch(), new BotEmotesPatch());
            BotEmoteHooks.Reset();
            try
            {
                foreach (bool withServer in new[] { true, false })
                {
                    using (var game = new GameContext(refs, patched, withServer ? Server() : null))
                    {
                        Type helper = game.Get("Game").GetType(BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType, true);
                        FieldInfo missing = helper.GetField("hooksMissing", BindingFlags.Static | BindingFlags.NonPublic);
                        // Null arguments: the host returns at once; without the server DLL the first call latches and nothing throws.
                        foreach (string name in BotEmotesPatch.HandlerNames)
                        {
                            MethodInfo handler = helper.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
                            handler.Invoke(null, new object[] { null, null });
                        }
                        Assert.Equal(!withServer, (bool)missing.GetValue(null));
                        output.WriteLine((withServer ? "with" : "without") + " the server DLL: no exception, hooksMissing " + missing.GetValue(null));
                    }
                }
            }
            finally
            {
                BotEmoteHooks.Reset();
            }
        }

        // ------------------------------------------------------------------------------------------------ the reflection contract

        public static TheoryData<string> Platforms() => RealBotPersonaPatchTests.Platforms();

        /// <summary>
        /// The host and the patch name the same accessors and kinds; on both builds' real Game.dll every accessor binds (as at the first
        /// call on the device); the <c>Emote</c> enum's names and values are the host's; the event args have the fields the accessors
        /// read; every handler binds with <c>Delegate.CreateDelegate</c> to the real handler type of its event (the routed
        /// <c>RoutedEventHandler&lt;T&gt;</c> of each static <c>RoutedEvent&lt;T&gt;</c> field, the <c>EventHandler&lt;T&gt;</c> of each
        /// match event); the subscriptions add and remove our handlers on real objects without a World (the match events) and on a bare
        /// World (the routed events); <c>EmoteCharacter</c> of a component without a GameObject is null.
        /// </summary>
        [Theory]
        [MemberData(nameof(Platforms))]
        public void EveryMemberTheHostReadsResolvesInTheRealAssemblies(string platform)
        {
            Assert.Equal(BotEmotesPatch.AccessorNames, BotEmoteHooks.AccessorNames);
            Assert.Equal(BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType, BotEmoteHooks.AccessorType);
            Assert.Equal(new[] { BotEmotesPatch.KindDeath, BotEmotesPatch.KindDamage, BotEmotesPatch.KindEmoteSpawned, BotEmotesPatch.KindEmoteUnspawned,
                                 BotEmotesPatch.KindZoneCaptured, BotEmotesPatch.KindTokenCaptured, BotEmotesPatch.KindEmoteBroadcast, BotEmotesPatch.KindEmoteSeen },
                         new[] { BotEmoteHooks.KindDeath, BotEmoteHooks.KindDamage, BotEmoteHooks.KindEmoteSpawned, BotEmoteHooks.KindEmoteUnspawned,
                                 BotEmoteHooks.KindZoneCaptured, BotEmoteHooks.KindTokenCaptured, BotEmoteHooks.KindEmoteBroadcast, BotEmoteHooks.KindEmoteSeen });
            string dir = platform == "pc" ? RealPc.Folder(output) : Refs();
            if (dir == null) return;
            Dictionary<string, byte[]> patched = platform == "pc"
                ? RealPc.Patch(dir, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new BotPersonaPatch(), new BotEmotesPatch())
                : RealGamePatchTests.PatchReal(dir, Server(), null, new BotPersonaPatch(), new BotEmotesPatch());
            using (var game = new GameContext(dir, patched, null))
            {
                Func<string, Type> resolve = BotEmoteHooks.RuntimeResolver(game.Get("Game"));
                var problems = new List<string>();
                BotEmoteHooks.Bindings bindings = BotEmoteHooks.Bindings.Create(resolve, problems);
                foreach (string p in problems) output.WriteLine(platform + ": " + p);
                Assert.Empty(problems);
                Assert.NotNull(bindings);
                Assert.Throws<InvalidCastException>(() => bindings.SendEmote(new object(), BotEmoteHooks.Hello));
                Assert.Throws<InvalidCastException>(() => bindings.ElixirCharge(new object()));
                Assert.Throws<InvalidCastException>(() => bindings.DeathKiller(new object()));

                // The Emote enum: the names and values the host sends.
                Type emote = resolve("Game.CharacterEmoteComponent+Emote");
                Assert.NotNull(emote);
                Assert.Equal(BotEmoteHooks.EmoteNames.Concat(new[] { "EmoteCount" }), Enum.GetNames(emote));
                for (int e = 0; e < BotEmoteHooks.EmoteCount; e++) Assert.Equal(e, (int)Enum.Parse(emote, BotEmoteHooks.EmoteNames[e]));
                Assert.Equal(BotEmoteHooks.EmoteCount, (int)Enum.Parse(emote, "EmoteCount"));
                Assert.Equal(0, (int)Enum.Parse(resolve("Game.TeamGame.Team"), "TeamA"));
                Assert.Equal(1, (int)Enum.Parse(resolve("Game.TeamGame.Team"), "TeamB"));

                // The event args' fields the accessors read.
                Type player = resolve("Game.PlayerComponent"), character = resolve("Game.CharacterComponent"), emoteComponent = resolve("Game.CharacterEmoteComponent");
                AssertField(resolve("Game.CharacterDeathEventArgs"), "Character", character);
                AssertField(resolve("Game.CharacterDeathEventArgs"), "Killer", player);
                AssertField(resolve("Game.DamageReceivedRoutedEventArgs"), "Damage", resolve("Game.Damage"));
                AssertField(resolve("Game.DamageReceivedRoutedEventArgs"), "Health", resolve("Game.HealthComponent"));
                AssertField(resolve("Game.CharacterEmoteComponent+CharacterEmoteSpawnedEventArgs"), "CharacterEmote", emoteComponent);
                AssertField(resolve("Game.CharacterEmoteComponent+CharacterEmoteUnspawnedEventArgs"), "CharacterEmote", emoteComponent);
                AssertField(resolve("Game.CharacterEmoteComponent+CharacterEmoteEventArgs"), "Character", character);
                AssertField(resolve("Game.CharacterEmoteComponent+CharacterEmoteEventArgs"), "Emote", emote);
                AssertField(resolve("Game.ZoneCapturedEventArgs"), "Capturers", typeof(List<>).MakeGenericType(player));
                Assert.Equal(player, resolve("Game.UpholdTokenCapturedEventArgs").GetProperty("Capturer").PropertyType);
                Assert.Equal(player, resolve("Game.Damage").GetProperty("Inflictor").PropertyType);

                // Every handler binds to the real handler type of its event (net8 can build the closed types; the device never needs to).
                Type helper = game.Get("Game").GetType(BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType, true);
                var routed = new (string Handler, Type Owner, string Event)[]
                {
                    ("OnDeath", character, "CharacterDeathEvent"), ("OnDamage", resolve("Game.HealthComponent"), "DamageEvent"),
                    ("OnEmoteSpawned", emoteComponent, "CharacterEmoteSpawnedEvent"), ("OnEmoteUnspawned", emoteComponent, "CharacterEmoteUnspawnedEvent"),
                    ("OnEmoteBroadcast", emoteComponent, "CharacterEmoteEvent"), ("OnEmoteSeen", emoteComponent, "CharacterEmoteEvent"),
                };
                foreach (var r in routed)
                {
                    FieldInfo ev = r.Owner.GetField(r.Event, BindingFlags.Static | BindingFlags.Public);
                    Assert.NotNull(ev);
                    Assert.Equal("RoutedEvent`1", ev.FieldType.GetGenericTypeDefinition().Name);
                    Type args = ev.FieldType.GetGenericArguments()[0];
                    Type handlerType = resolve("Gameloft.Util.RoutedEventHandler`1") ?? ev.FieldType.Assembly.GetType("Gameloft.Util.RoutedEventHandler`1", true);
                    Delegate d = Delegate.CreateDelegate(handlerType.MakeGenericType(args), helper.GetMethod(r.Handler, BindingFlags.Static | BindingFlags.NonPublic), true);
                    Assert.NotNull(d);
                }
                foreach (var r in new[] { ("OnZoneCaptured", resolve("Game.ZoneBasedMatchComponent"), "ZoneCapturedEvent"), ("OnTokenCaptured", resolve("Game.UpholdMatchComponent"), "TokenCapturedEvent") })
                {
                    EventInfo ev = r.Item2.GetEvent(r.Item3);
                    Assert.NotNull(ev);
                    Assert.NotNull(Delegate.CreateDelegate(ev.EventHandlerType, helper.GetMethod(r.Item1, BindingFlags.Static | BindingFlags.NonPublic), true));
                }

                // The match subscriptions on bare instances (no World): our handler added, then removed.
                AssertSubscription(bindings.HookZone, bindings.UnhookZone, resolve("Game.ControlPointMatchComponent"), bindings.ZoneMatchType, "ZoneCapturedEvent", "OnZoneCaptured");
                AssertSubscription(bindings.HookToken, bindings.UnhookToken, bindings.UpholdMatchType, bindings.UpholdMatchType, "TokenCapturedEvent", "OnTokenCaptured");
                // The World subscriptions on a bare World: added and removed without an exception (the engine keeps them in its node
                // handler table).
                Type world = resolve("Gameloft.Engine.World");
                object bare = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(world);
                bindings.HookWorld(bare);
                bindings.UnhookWorld(bare);
                bindings.HookSeen(bare);
                bindings.UnhookSeen(bare);
                // A component that has no GameObject has no character.
                Assert.Null(bindings.EmoteCharacter(System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(emoteComponent)));
                output.WriteLine(platform + ": " + BotEmotesPatch.AccessorNames.Length + " accessors bound; the Emote enum, the args' fields, " +
                                 BotEmotesPatch.HandlerNames.Length + " handlers bound to their events' handler types, the subscriptions checked");
            }
        }

        private static void AssertField(Type type, string name, Type fieldType)
        {
            Assert.NotNull(type);
            FieldInfo f = type.GetField(name, BindingFlags.Instance | BindingFlags.Public);
            Assert.True(f != null, type.FullName + "." + name + " not found");
            Assert.Equal(fieldType, f.FieldType);
        }

        private static void AssertSubscription(Action<object> hook, Action<object> unhook, Type instanceType, Type declaring, string eventName, string handler)
        {
            object match = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(instanceType);
            FieldInfo field = declaring.GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            hook(match);
            var subscribed = (Delegate)field.GetValue(match);
            Assert.NotNull(subscribed);
            Assert.Equal(handler, subscribed.Method.Name);
            Assert.Equal(BotEmotesPatch.HelperType, subscribed.Method.DeclaringType.Name);
            unhook(match);
            Assert.Null(field.GetValue(match));
        }
    }
}
