using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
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

namespace McvsOffline.Embed.Tests.Patcher
{
    /// <summary>
    /// Patch 'gsautosave' (build 33, issue #21) on the player's REAL Game.dll: Android (MCVS_REFS, executed on net8 with the real
    /// <c>McvsOffline.GameDataHooks</c> as the server) and Steam (MCVS_PC_REFS, the IL). <c>PlayerProfileComponent.OnUpdateOnline</c>
    /// is run on a profile whose World is built from uninitialised game objects (a SynchronizationComponent whose ServerComponent
    /// is enabled, with a ServerType): the game's autosave path is recognised by its first step, <c>World.CancellationToken</c>
    /// (a World without a token source throws there), the skip by the game's own <c>ResetAutoSaveTimer</c> moving the timer.
    /// Skipped without the game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1 (Android) / MCVS_REQUIRE_PC=1 (Steam).
    /// </summary>
    [Collection("GameHooks")]
    public class RealGsAutoSavePatchTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ITestOutputHelper output;

        public RealGsAutoSavePatchTests(ITestOutputHelper output)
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

        private static MethodDefinition Method(ModuleDefinition module, string name)
        {
            return module.GetType(GsAutoSavePatch.TypeName).Methods.Single(m => m.Name == name);
        }

        [Fact]
        public void TheSitesHaveTheVerifiedFingerprintsOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            using (var module = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
            {
                Assert.Equal(GsAutoSavePatch.OnUpdateOnlineFingerprint, IlPatch.Fingerprint(Method(module, "OnUpdateOnline")));
                Assert.Equal(GsAutoSavePatch.ResetTimerFingerprint, IlPatch.Fingerprint(Method(module, "ResetAutoSaveTimer")));
            }
            string pc = RealPc.Folder(output);
            if (pc == null) return;
            ReaderParameters reader = RealPc.Reader(pc, null);
            using (reader.AssemblyResolver)
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, "Game.dll"))), reader))
            {
                MethodDefinition onUpdate = Method(module, "OnUpdateOnline");
                Assert.Equal(GsAutoSavePatch.PcOnUpdateOnlineFingerprint, IlPatch.Fingerprint(onUpdate));
                Assert.Equal(GsAutoSavePatch.ResetTimerFingerprint, IlPatch.Fingerprint(Method(module, "ResetAutoSaveTimer")));
                // The only difference to Android: the source path FireAndForgetTask gets.
                Assert.Contains(onUpdate.Body.Instructions, i => i.Operand is string s && s.Contains("OnlySteamTrunk"));
            }
        }

        private static string Text(Instruction i)
        {
            return i.OpCode + (i.Operand is MethodReference m ? " " + m.Name : i.Operand is Instruction t ? " ->" + t.OpCode : "");
        }

        /// <summary>
        /// The patched body: the shipped instructions up to the condition's last <c>brfalse.s</c>, the six inserted ones, then the
        /// shipped autosave call unchanged; the helper's shape.
        /// </summary>
        private static void AssertTheVerifiedChange(ModuleDefinition patched, ModuleDefinition original)
        {
            MethodDefinition onUpdate = Method(patched, "OnUpdateOnline");
            MethodDefinition before = Method(original, "OnUpdateOnline");
            var code = onUpdate.Body.Instructions;
            Assert.Equal(before.Body.Instructions.Count + 6, code.Count);
            int at = code.IndexOf(Assert.Single(code, i => i.Operand is MethodReference m && m.Name == "Allow"));
            Assert.Equal(new[]
            {
                "call op_GreaterThan", "brfalse.s ->ret",
                "ldarg.0", "call Allow", "brtrue.s ->ldarg.0", "ldarg.0", "call ResetAutoSaveTimer", "ret",
                "ldarg.0", "ldarg.0", "call get_World", "callvirt get_CancellationToken", "call AutoSaveAsync",
            }, Enumerable.Range(at - 3, 13).Select(i => Text(code[i])));
            Assert.Same(code[at + 5], ((Instruction)code[at + 1].Operand));   // brtrue.s targets the shipped autosave call's first ldarg.0
            Assert.Equal(before.Body.Instructions.Take(at - 1).Select(Text), code.Take(at - 1).Select(Text));
            Assert.Equal(before.Body.Instructions.Skip(at - 1).Select(Text), code.Skip(at + 5).Select(Text));
            Assert.Equal("System.Boolean Game.McvsProfileAutoSave::Allow(System.Object)", ((MethodReference)code[at].Operand).FullName);
            Assert.Equal("System.Void Game.PlayerProfileComponent::ResetAutoSaveTimer()", ((MethodReference)code[at + 3].Operand).FullName);
            Assert.False(onUpdate.Body.HasExceptionHandlers);

            TypeDefinition helper = patched.GetType(GsAutoSavePatch.HelperNamespace + "." + GsAutoSavePatch.HelperType);
            Assert.True(helper.IsNotPublic && helper.IsAbstract && helper.IsSealed);
            Assert.Equal(new[] { "Allow", "Forward" }, helper.Methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal));
            Assert.Equal("hooksMissing", Assert.Single(helper.Fields).Name);
            MethodDefinition forward = helper.Methods.Single(m => m.Name == "Forward");
            Assert.True(forward.IsPrivate && forward.ImplAttributes.HasFlag(Mono.Cecil.MethodImplAttributes.NoInlining));
            Assert.Contains(forward.Body.Instructions, i => i.Operand is MethodReference m &&
                            m.FullName == "System.Boolean McvsOffline.GameDataHooks::ProfileAutoSave(System.Object)");
            Assert.Equal("System.Object", Assert.Single(helper.Methods.Single(m => m.Name == "Allow").Body.ExceptionHandlers).CatchType.FullName);
            // The rest of PlayerProfileComponent is as shipped.
            Assert.Equal(GsAutoSavePatch.ResetTimerFingerprint, IlPatch.Fingerprint(Method(patched, "ResetAutoSaveTimer")));
            Assert.Equal(IlPatch.Fingerprint(Method(original, "OnConstantUpdate")), IlPatch.Fingerprint(Method(patched, "OnConstantUpdate")));
        }

        [Fact]
        public void TheIlIsTheVerifiedChangeOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            var notes = new List<string>();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), notes, new GsAutoSavePatch());
            foreach (string n in notes) output.WriteLine(n);
            Assert.Equal(new[] { "Game.dll" }, patched.Keys);
            Assert.Contains(notes, n => n.Contains("McvsProfileAutoSave.Allow") && n.Contains("embedded.profile.gsMatchAutoSave"));
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched["Game.dll"])))
            using (var original = ModuleDefinition.ReadModule(Path.Combine(refs, "Game.dll")))
            {
                AssertTheVerifiedChange(module, original);
            }

            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new GsAutoSavePatch());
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
        public void APatchedGameDllAndAServerWithoutTheHookAreRefusedAndBothDefaultsHaveThePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> once = RealGamePatchTests.PatchReal(refs, server, null, new GsAutoSavePatch());
            string dir = TestEnvironment.NewTempDir("gsautosave-repatch");
            foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            File.WriteAllBytes(Path.Combine(dir, "Game.dll"), once["Game.dll"]);
            Assert.Contains("already patched", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(dir, server, null, new GsAutoSavePatch())).Message);
            Directory.Delete(dir, true);
            byte[] old = FixtureCompiler.Compile("McvsOffline.Server",
                FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs").Replace("public static bool ProfileAutoSave(", "public static bool ProfileAutoSaveOld("));
            Assert.Contains("ProfileAutoSave", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, old, null, new GsAutoSavePatch())).Message);

            Assert.Contains(PatchPlan.For(BuildProfile.Android1_17_32, McvsOffline.Patcher.PatcherOptions.DefaultPatches), p => p is GsAutoSavePatch);
            Assert.Contains(PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default), p => p is GsAutoSavePatch);
        }

        // ------------------------------------------------------------------------------------------------ execution

        /// <summary>A PlayerProfileComponent of a server World (uninitialised game objects), its periodic autosave due.</summary>
        private sealed class Scene
        {
            public object Profile;
            public object World;
            public Type ProfileType;
            public MethodInfo OnUpdateOnline;

            public DateTime NextSaveDate
            {
                get { return (DateTime)ProfileType.GetField("nextSaveDate", Instance).GetValue(Profile); }
                set { ProfileType.GetField("nextSaveDate", Instance).SetValue(Profile, value); }
            }

            /// <summary>Runs OnUpdateOnline: null, or the exception it threw.</summary>
            public Exception Run()
            {
                try
                {
                    OnUpdateOnline.Invoke(Profile, null);
                    return null;
                }
                catch (TargetInvocationException ex)
                {
                    return ex.InnerException;
                }
            }
        }

        private static void SetField(object target, Type type, string name, object value)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Instance | BindingFlags.DeclaredOnly);
                if (f == null) continue;
                f.SetValue(target, value);
                return;
            }
            throw new InvalidOperationException(type.FullName + " has no field " + name);
        }

        /// <param name="serverType">"GS", "TS".</param>
        /// <param name="tokenSource">The World's CancellationTokenSource; null makes the game's autosave path throw at its first step.</param>
        private static Scene Build(GameContext game, string serverType, CancellationTokenSource tokenSource)
        {
            Assembly engine = game.Get("Gameloft.Engine"), util = game.Get("Gameloft.Util"), gameDll = game.Get("Game");
            Type componentType = engine.GetType("Gameloft.Engine.Component", true);
            Type worldType = engine.GetType("Gameloft.Engine.World", true);
            Type gameObjectType = engine.GetType("Gameloft.Engine.GameObject", true);
            Type syncType = engine.GetType("Gameloft.Engine.SynchronizationComponent", true);
            Type serverComponentType = engine.GetType("Gameloft.Engine.ServerComponent", true);
            Type statusType = componentType.GetNestedType("StatusFlags", BindingFlags.Public | BindingFlags.NonPublic);
            Type profileType = gameDll.GetType(GsAutoSavePatch.TypeName, true);

            object server = RuntimeHelpers.GetUninitializedObject(serverComponentType);
            SetField(server, serverComponentType, "status", Enum.Parse(statusType, "Enabled"));
            SetField(server, serverComponentType, "serverType", serverType);
            object sync = RuntimeHelpers.GetUninitializedObject(syncType);
            SetField(sync, syncType, "Server", server);

            // World.GetGlobalComponent<T>() reads globalComponents: a ConcurrentCache<Type, Component> whose factory answers the two.
            object world = RuntimeHelpers.GetUninitializedObject(worldType);
            Type funcType = typeof(Func<,>).MakeGenericType(typeof(Type), componentType);
            ParameterExpression key = Expression.Parameter(typeof(Type), "t");
            Expression body = Expression.Condition(Expression.Equal(key, Expression.Constant(syncType)), Expression.Constant(sync, componentType),
                Expression.Condition(Expression.Equal(key, Expression.Constant(serverComponentType)), Expression.Constant(server, componentType),
                                     Expression.Constant(null, componentType)));
            Delegate factory = Expression.Lambda(funcType, body, key).Compile();
            Type cacheType = util.GetType("Gameloft.Util.ConcurrentCache`2", true).MakeGenericType(typeof(Type), componentType);
            object cache = cacheType.GetConstructor(new[] { funcType }).Invoke(new object[] { factory });
            SetField(world, worldType, "globalComponents", cache);
            SetField(world, worldType, "cancellationTokenSource", tokenSource);
            SetField(world, worldType, "<IsServer>k__BackingField", (bool?)true);

            object gameObject = RuntimeHelpers.GetUninitializedObject(gameObjectType);
            SetField(gameObject, gameObjectType, "world", world);
            object profile = RuntimeHelpers.GetUninitializedObject(profileType);
            SetField(profile, profileType, "<GameObject>k__BackingField", gameObject);
            SetField(profile, profileType, "autoSave", true);
            SetField(profile, profileType, "<AutoSaveIntervalMinutes>k__BackingField", 5u);
            SetField(profile, profileType, "<EnableSave>k__BackingField", false);   // SaveProfile then returns at once (no Session here)
            SetField(profile, profileType, "nextSaveDate", DateTime.MinValue);      // due
            return new Scene
            {
                Profile = profile, World = world, ProfileType = profileType,
                OnUpdateOnline = profileType.GetMethod("OnUpdateOnline", Instance),
            };
        }

        private static Type Hooks(GameContext game)
        {
            return game.Get("McvsOffline.Server").GetType("McvsOffline.GameDataHooks", true);
        }

        private static string Status(GameContext game)
        {
            return (string)Hooks(game).GetMethod("Describe").Invoke(null, null);
        }

        /// <summary>
        /// The game's path was taken: World.CancellationToken (<c>cancellationTokenSource.Token</c>, inlined into OnUpdateOnline) is the
        /// first thing it does after the condition, and the timer was not touched (a skip restarts it and throws nothing).
        /// </summary>
        private static void AssertTheGamesAutoSaveRan(Scene scene)
        {
            Exception thrown = scene.Run();
            Assert.IsType<NullReferenceException>(thrown);
            Assert.Contains("PlayerProfileComponent.OnUpdateOnline", thrown.StackTrace);
            Assert.Equal(DateTime.MinValue, scene.NextSaveDate);
        }

        private static void AssertSkippedAndTimerReset(Scene scene, Exception thrown, DateTime before)
        {
            Assert.Null(thrown);
            DateTime next = scene.NextSaveDate;
            Assert.InRange(next, before.AddMinutes(5), DateTime.Now.AddMinutes(5));   // the game's ResetAutoSaveTimer: Now + 5 minutes
        }

        [Fact]
        public void TheShippedCodeAutoSavesADueProfileOfTheGsWorld()
        {
            string refs = Refs();
            if (refs == null) return;
            using (var stock = new GameContext(refs, new Dictionary<string, byte[]>(), null))
            {
                Scene scene = Build(stock, "GS", null);
                AssertTheGamesAutoSaveRan(scene);
                // With a token source the whole path runs (SaveProfile returns at once: EnableSave false) and the timer restarts.
                scene = Build(stock, "GS", new CancellationTokenSource());
                DateTime before = DateTime.Now;
                Assert.Null(scene.Run());
                Assert.InRange(scene.NextSaveDate, before.AddMinutes(5), DateTime.Now.AddMinutes(5));
                // Not due: nothing.
                scene = Build(stock, "GS", null);
                scene.NextSaveDate = DateTime.Now.AddMinutes(1);
                Assert.Null(scene.Run());
            }
        }

        [Fact]
        public void TheGsWorldsDueAutoSaveIsLeftOutAndAskedAgainAnIntervalLater()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new GsAutoSavePatch());
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                var lines = new List<string>();
                hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(lines.Add) });
                hooks.GetMethod("ConfigureProfileSaves").Invoke(null, new object[] { false });

                Scene gs = Build(game, "GS", null);
                DateTime before = DateTime.Now;
                AssertSkippedAndTimerReset(gs, gs.Run(), before);
                Assert.Contains(lines, l => l.StartsWith("profile: the GS World's periodic autosave is due: left out (embedded.profile.gsMatchAutoSave false"));
                Assert.Contains("periodic autosaves due: GS 1 (GS left out 1", Status(game));
                // The timer is running again: the next frames do not ask.
                Assert.Null(gs.Run());
                Assert.Null(gs.Run());
                Assert.Contains("periodic autosaves due: GS 1 (GS left out 1", Status(game));
                // Due again (an interval later): asked again, left out again.
                gs.NextSaveDate = DateTime.MinValue;
                before = DateTime.Now;
                AssertSkippedAndTimerReset(gs, gs.Run(), before);
                Assert.Contains("periodic autosaves due: GS 2 (GS left out 2", Status(game));

                // The TS World's autosave is the game's.
                Scene ts = Build(game, "TS", null);
                AssertTheGamesAutoSaveRan(ts);
                Assert.Contains("periodic autosaves due: GS 2, TS 1 (GS left out 2", Status(game));
                Assert.Contains(lines, l => l.StartsWith("profile: the TS World's periodic autosave is due: the game's save"));

                // embedded.profile.gsMatchAutoSave true: the GS World's too, the whole path.
                hooks.GetMethod("ConfigureProfileSaves").Invoke(null, new object[] { true });
                AssertTheGamesAutoSaveRan(Build(game, "GS", null));
                Scene full = Build(game, "GS", new CancellationTokenSource());
                before = DateTime.Now;
                Assert.Null(full.Run());
                Assert.InRange(full.NextSaveDate, before.AddMinutes(5), DateTime.Now.AddMinutes(5));
                Assert.Contains("periodic autosaves due: GS 4, TS 1 (GS left out 2", Status(game));
                Assert.Contains("gsMatchAutoSave true", Status(game));

                // Not due, or AutoSave off: the hook is not asked.
                hooks.GetMethod("ConfigureProfileSaves").Invoke(null, new object[] { false });
                Scene idle = Build(game, "GS", null);
                idle.NextSaveDate = DateTime.Now.AddMinutes(1);
                Assert.Null(idle.Run());
                SetField(idle.Profile, idle.ProfileType, "autoSave", false);
                idle.NextSaveDate = DateTime.MinValue;
                Assert.Null(idle.Run());
                Assert.Equal(DateTime.MinValue, idle.NextSaveDate);
                Assert.Contains("periodic autosaves due: GS 4, TS 1 (GS left out 2", Status(game));
                // A client World (World.IsServer() false) never gets there.
                Scene client = Build(game, "GS", null);
                Type serverComponentType = game.Get("Gameloft.Engine").GetType("Gameloft.Engine.ServerComponent", true);
                object serverComponent = game.Get("Gameloft.Engine").GetType("Gameloft.Engine.World", true).GetProperty("Server").GetValue(client.World);
                SetField(serverComponent, serverComponentType, "status", Enum.ToObject(serverComponentType.BaseType.GetNestedType("StatusFlags", BindingFlags.Public | BindingFlags.NonPublic), 0));
                Assert.Null(client.Run());
                Assert.Equal(DateTime.MinValue, client.NextSaveDate);
                Assert.Contains("periodic autosaves due: GS 4, TS 1 (GS left out 2", Status(game));
            }
        }

        [Fact]
        public void WithoutTheServerDllOrAThrowingHookTheGameAutoSaves()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new GsAutoSavePatch());
            using (var bare = new GameContext(refs, patched, null))
            {
                Type helper = bare.Get("Game").GetType(GsAutoSavePatch.HelperNamespace + "." + GsAutoSavePatch.HelperType, true);
                FieldInfo latch = helper.GetField("hooksMissing", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.False((bool)latch.GetValue(null));
                AssertTheGamesAutoSaveRan(Build(bare, "GS", null));
                Assert.True((bool)latch.GetValue(null));
                Scene full = Build(bare, "GS", new CancellationTokenSource());
                DateTime before = DateTime.Now;
                Assert.Null(full.Run());
                Assert.InRange(full.NextSaveDate, before.AddMinutes(5), DateTime.Now.AddMinutes(5));
            }
            // The hook's own failure (a profile without a World it can read) is "the game's way" inside the hook: true.
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                hooks.GetMethod("ConfigureProfileSaves").Invoke(null, new object[] { false });
                Assert.True((bool)hooks.GetMethod("ProfileAutoSave").Invoke(null, new object[] { new object() }));
                Assert.True((bool)hooks.GetMethod("ProfileAutoSave").Invoke(null, new object[] { null }));
                Type helper = game.Get("Game").GetType(GsAutoSavePatch.HelperNamespace + "." + GsAutoSavePatch.HelperType, true);
                Assert.True((bool)helper.GetMethod("Allow", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { "not a profile" }));
                Assert.False((bool)helper.GetField("hooksMissing", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));
            }
        }

        [Fact]
        public void IlVerifyAcceptsThePatchedMethods()
        {
            string refs = Refs();
            if (refs == null) return;
            RealAdminPagePatchTests.AssertIlVerifyClean(output, refs, "Game.dll", new IlPatch[] { new GsAutoSavePatch() },
                                                        new[] { @"\]Game\.PlayerProfileComponent\.OnUpdateOnline$" }, 1,
                                                        "PlayerProfileComponent::OnUpdateOnline", "McvsProfileAutoSave::Allow", "McvsProfileAutoSave::Forward");
        }
    }
}
