using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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
    /// Patch 'fastsave' (build 34, issue #21) on the player's REAL Gameloft.OnlinePlatform.dll: Android (MCVS_REFS, executed on
    /// net8 with the real <c>McvsOffline.GameDataHooks</c> as the server, next to the shipped code on the same input) and Steam
    /// (MCVS_PC_REFS, the IL). <c>ProfileSection.IsModified</c> runs on the game's own <c>GameProfileSection</c> (an uninitialised
    /// object whose two texts are set) and <c>MatchersSection</c>; <c>FedRequestMessage.PrepareToSend</c> runs on the game's own
    /// request (no service: <c>ResolveUri</c> goes straight to it) with the game's <c>MemoryLogger</c> catching its log line. That
    /// a skipped normalize did not run is shown with texts the game's Newtonsoft cannot read: the shipped compare throws on them.
    /// Skipped without the game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1 (Android) / MCVS_REQUIRE_PC=1 (Steam).
    /// </summary>
    [Collection("GameHooks")]
    public class RealFastSavePatchTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Assembly = "Gameloft.OnlinePlatform.dll";

        private readonly ITestOutputHelper output;

        public RealFastSavePatchTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        private string Refs()
        {
            string dir = TestEnvironment.GameAssemblies;
            if (dir != null && File.Exists(Path.Combine(dir, Assembly))) return dir;
            if (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1")
                throw new InvalidOperationException("MCVS_REQUIRE_REAL_CLIENT=1 but MCVS_REFS has no " + Assembly);
            output.WriteLine("the game's assemblies are not available (MCVS_REFS): skipped");
            return null;
        }

        /// <summary>The real data hooks as McvsOffline.Server (the file is System-only on purpose).</summary>
        private static byte[] Server()
        {
            return FixtureCompiler.Compile("McvsOffline.Server", FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"));
        }

        private static MethodDefinition IsModified(ModuleDefinition module)
        {
            return module.GetType(FastSavePatch.SectionType).Methods.Single(m => m.Name == "get_IsModified");
        }

        private static MethodDefinition MoveNext(ModuleDefinition module, string type, string method, Func<MethodDefinition, bool> filter)
        {
            MethodDefinition async = module.GetType(type).Methods.Single(m => m.Name == method && filter(m) &&
                                                                              m.CustomAttributes.Any(a => a.AttributeType.Name == "AsyncStateMachineAttribute"));
            TypeDefinition machine = ((TypeReference)async.CustomAttributes.Single(a => a.AttributeType.Name == "AsyncStateMachineAttribute").ConstructorArguments[0].Value).Resolve();
            return machine.Methods.Single(m => m.Name == "MoveNext");
        }

        private static MethodDefinition SendRequest(ModuleDefinition module)
        {
            return MoveNext(module, FastSavePatch.FederationType, "SendRequest", m => m.Parameters.Count == 6 && m.Parameters[1].ParameterType.Name == "HttpCompletionOption");
        }

        private static MethodDefinition PrepareToSend(ModuleDefinition module)
        {
            return MoveNext(module, FastSavePatch.RequestType, "PrepareToSend", m => m.Parameters.Count == 2);
        }

        [Fact]
        public void TheSitesHaveTheVerifiedFingerprintsOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            using (var module = ModuleDefinition.ReadModule(Path.Combine(refs, Assembly)))
            {
                output.WriteLine("Android IsModified " + IlPatch.Fingerprint(IsModified(module)) + ", SendRequest " + IlPatch.Fingerprint(SendRequest(module)) +
                                 ", PrepareToSend " + IlPatch.Fingerprint(PrepareToSend(module)));
                Assert.Equal(FastSavePatch.IsModifiedFingerprint, IlPatch.Fingerprint(IsModified(module)));
                Assert.Equal(FastSavePatch.SendRequestFingerprint, IlPatch.Fingerprint(SendRequest(module)));
                Assert.Equal(FastSavePatch.PrepareToSendFingerprint, IlPatch.Fingerprint(PrepareToSend(module)));
                Assert.Equal("<SendRequest>d__70", SendRequest(module).DeclaringType.Name);
                Assert.Equal("<PrepareToSend>d__12", PrepareToSend(module).DeclaringType.Name);
            }
            string pc = RealPc.Folder(output);
            if (pc == null) return;
            ReaderParameters reader = RealPc.Reader(pc, null);
            using (reader.AssemblyResolver)
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, Assembly))), reader))
            {
                output.WriteLine("Steam IsModified " + IlPatch.Fingerprint(IsModified(module)) + ", SendRequest " + IlPatch.Fingerprint(SendRequest(module)) +
                                 ", PrepareToSend " + IlPatch.Fingerprint(PrepareToSend(module)));
                Assert.Equal(FastSavePatch.PcIsModifiedFingerprint, IlPatch.Fingerprint(IsModified(module)));
                Assert.Equal(FastSavePatch.PcSendRequestFingerprint, IlPatch.Fingerprint(SendRequest(module)));
                Assert.Equal(FastSavePatch.PcPrepareToSendFingerprint, IlPatch.Fingerprint(PrepareToSend(module)));
                // PrepareToSend differs from Android's in its source path strings.
                Assert.Contains(PrepareToSend(module).Body.Instructions, i => i.Operand is string s && s.Contains("OnlySteamTrunk"));
            }
        }

        private static string Text(Instruction i)
        {
            return i.OpCode + (i.Operand is MethodReference m ? " " + m.DeclaringType.Name + "::" + m.Name : i.Operand is Instruction t ? " ->" + t.OpCode : "");
        }

        /// <summary>As <see cref="Text"/>, a branch by its target's offset (a call and a callvirt have the same size: the offsets stay).</summary>
        private static string At(Instruction i)
        {
            return i.Offset.ToString("x4") + " " + i.OpCode + (i.Operand is MethodReference m ? " " + m.DeclaringType.Name + "::" + m.Name
                                                                : i.Operand is Instruction t ? " ->IL_" + t.Offset.ToString("x4") : "");
        }

        /// <summary>The patched IsModified, the two state machines (one call changed per log-only site, nothing else) and the helper.</summary>
        private static void AssertTheVerifiedChange(ModuleDefinition patched, ModuleDefinition original)
        {
            MethodDefinition isModified = IsModified(patched);
            Assert.Equal(new[]
            {
                "ldarg.0", "callvirt ProfileSection::get_SavedProfileString", "stloc.0", "ldarg.0", "callvirt ProfileSection::get_ProfileString", "stloc.1",
                "ldarg.0", "ldloc.0", "ldloc.1", "call McvsFastSave::IsModified", "dup", "ldc.i4.1", "ble.un.s ->ret", "pop",
                "ldloc.0", "call Json::NormalizeJsonString", "ldloc.1", "call Json::NormalizeJsonString", "call String::op_Inequality", "ret",
            }, isModified.Body.Instructions.Select(Text));
            Assert.Same(isModified.Body.Instructions.Last(), isModified.Body.Instructions[12].Operand);
            Assert.Equal(new[] { "System.String", "System.String" }, isModified.Body.Variables.Select(v => v.VariableType.FullName));
            Assert.False(isModified.Body.HasExceptionHandlers);

            foreach (var pair in new[] { (SendRequest(patched), SendRequest(original), 1), (PrepareToSend(patched), PrepareToSend(original), 2) })
            {
                var after = pair.Item1.Body.Instructions;
                var before = pair.Item2.Body.Instructions;
                Assert.Equal(before.Count, after.Count);
                List<int> changed = Enumerable.Range(0, after.Count).Where(i => At(after[i]) != At(before[i])).ToList();
                Assert.Equal(pair.Item3, changed.Count);
                foreach (int i in changed)
                {
                    Assert.Equal("callvirt Object::ToString", Text(before[i]));
                    Assert.Equal("System.String Gameloft.OnlinePlatform.McvsFastSave::LogParameters(Gameloft.OnlinePlatform.RequestParameters)",
                                 ((MethodReference)after[i].Operand).FullName);
                    Assert.Equal(OpCodes.Call, after[i].OpCode);
                    // A log line's parameters: the next String.Format and Log.Info follow; the format names the parameters.
                    string format = (string)before.Take(i).Last(x => x.OpCode == OpCodes.Ldstr && ((string)x.Operand).Contains("with parameters")).Operand;
                    Assert.Contains(format, new[] { FastSavePatch.SendHttpFormat, FastSavePatch.SendPostFormat, FastSavePatch.SendDeleteFormat });
                }
                // The error-path lines (SendRequest failed ... with parameters), the GET query and the DELETE query keep the game's ToString.
                int left = after.Count(i => Text(i) == "callvirt Object::ToString" && i.Previous != null);
                Assert.Equal(before.Count(i => Text(i) == "callvirt Object::ToString") - pair.Item3, left);
                Assert.Equal(pair.Item2.Body.ExceptionHandlers.Count, pair.Item1.Body.ExceptionHandlers.Count);
            }
            Assert.Equal(3, SendRequest(original).Body.Instructions.Count(i => i.OpCode == OpCodes.Ldstr && ((string)i.Operand).Contains("SendRequest failed") &&
                                                                               ((string)i.Operand).Contains("with parameters")));
            Assert.Equal(3, SendRequest(patched).Body.Instructions.Count(i => Text(i) == "callvirt Object::ToString"));

            TypeDefinition helper = patched.GetType(FastSavePatch.HelperNamespace + "." + FastSavePatch.HelperType);
            Assert.True(helper.IsNotPublic && helper.IsAbstract && helper.IsSealed);
            Assert.Equal(new[] { "ForwardModified", "ForwardParameters", "IsModified", "LogParameters" }, helper.Methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal));
            Assert.Equal("hooksMissing", Assert.Single(helper.Fields).Name);
            foreach (string forward in new[] { "ForwardModified", "ForwardParameters" })
            {
                MethodDefinition f = helper.Methods.Single(m => m.Name == forward);
                Assert.True(f.IsPrivate && f.ImplAttributes.HasFlag(Mono.Cecil.MethodImplAttributes.NoInlining));
            }
            Assert.Contains(helper.Methods.Single(m => m.Name == "ForwardModified").Body.Instructions, i => i.Operand is MethodReference m &&
                            m.FullName == "System.Int32 McvsOffline.GameDataHooks::ProfileModified(System.Object,System.String,System.String)");
            Assert.Contains(helper.Methods.Single(m => m.Name == "ForwardParameters").Body.Instructions, i => i.Operand is MethodReference m &&
                            m.FullName == "System.String McvsOffline.GameDataHooks::RequestLogParameters(System.Object)");
            foreach (string guarded in new[] { "IsModified", "LogParameters" })
                Assert.Equal("System.Object", Assert.Single(helper.Methods.Single(m => m.Name == guarded).Body.ExceptionHandlers).CatchType.FullName);
            // The rest of ProfileSection is as shipped.
            foreach (MethodDefinition m in original.GetType(FastSavePatch.SectionType).Methods.Where(m => m.HasBody && m.Name != "get_IsModified"))
                Assert.Equal(IlPatch.Fingerprint(m), IlPatch.Fingerprint(patched.GetType(FastSavePatch.SectionType).Methods.Single(x => x.FullName == m.FullName)));
        }

        [Fact]
        public void TheIlIsTheVerifiedChangeOnBothBuilds()
        {
            string refs = Refs();
            if (refs == null) return;
            var notes = new List<string>();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), notes, new FastSavePatch());
            foreach (string n in notes) output.WriteLine(n);
            Assert.Equal(new[] { Assembly }, patched.Keys);
            Assert.Equal(2, notes.Count);
            Assert.Contains(notes, n => n.Contains("get_IsModified") && n.Contains("embedded.profile.fastSave"));
            Assert.Contains(notes, n => n.Contains("Federation.SendRequest and FedRequestMessage.PrepareToSend") && n.Contains("McvsFastSave.LogParameters"));
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched[Assembly])))
            using (var original = ModuleDefinition.ReadModule(Path.Combine(refs, Assembly)))
            {
                AssertTheVerifiedChange(module, original);
            }

            string pc = RealPc.Folder(output);
            if (pc == null) return;
            Dictionary<string, byte[]> steam = RealPc.Patch(pc, PcHookServer.Compile(), null, BuildProfile.PcSteam6372049, new FastSavePatch());
            ReaderParameters reader = RealPc.Reader(pc, PcHookServer.WriteToTempFolder());
            using (reader.AssemblyResolver)
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(steam[Assembly]), reader))
            using (var original = ModuleDefinition.ReadModule(new MemoryStream(File.ReadAllBytes(Path.Combine(pc, Assembly))), reader))
            {
                TestEnvironment.AssertPcCorlib(module);
                AssertTheVerifiedChange(module, original);
            }
        }

        [Fact]
        public void APatchedAssemblyAndAServerWithoutTheHooksAreRefusedAndBothDefaultsHaveThePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> once = RealGamePatchTests.PatchReal(refs, server, null, new FastSavePatch());
            string dir = TestEnvironment.NewTempDir("fastsave-repatch");
            foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
            File.WriteAllBytes(Path.Combine(dir, Assembly), once[Assembly]);
            Assert.Contains("already patched", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(dir, server, null, new FastSavePatch())).Message);
            Directory.Delete(dir, true);
            foreach (string hook in new[] { "ProfileModified", "RequestLogParameters" })
            {
                byte[] old = FixtureCompiler.Compile("McvsOffline.Server",
                    FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs").Replace("public static " + (hook == "ProfileModified" ? "int " : "string ") + hook + "(",
                                                                                               "public static " + (hook == "ProfileModified" ? "int " : "string ") + hook + "Old("));
                Assert.Contains(hook, Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(refs, old, null, new FastSavePatch())).Message);
            }
            // The Steam original is refused on Android and the other way round (RequireBuildAssembly: its MVID).
            string pc = RealPc.Folder(output);
            if (pc != null)
            {
                string mixed = TestEnvironment.NewTempDir("fastsave-mixed");
                foreach (string f in Directory.GetFiles(refs, "*.dll")) File.Copy(f, Path.Combine(mixed, Path.GetFileName(f)));
                File.Copy(Path.Combine(pc, Assembly), Path.Combine(mixed, Assembly), true);
                Assert.Contains("of build pc-steam-6372049", Assert.Throws<PatchException>(() => RealGamePatchTests.PatchReal(mixed, server, null, new FastSavePatch())).Message);
                Directory.Delete(mixed, true);
            }

            Assert.Contains(PatchPlan.For(BuildProfile.Android1_17_32, McvsOffline.Patcher.PatcherOptions.DefaultPatches), p => p is FastSavePatch);
            Assert.Contains(PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default), p => p is FastSavePatch);
            // Build 35: 'botspawn' (Game.dll) follows it, then build 36's 'botmercs', 'botpersona', 'botemotes' and 'botloadout' (Game.dll), at the end of the PC plan.
            List<string> pcPlan = PatchPlan.For(BuildProfile.PcSteam6372049, PatchPlan.Ids(BuildProfile.PcSteam6372049).Default).Select(p => p.Id).ToList();
            Assert.Equal(new[] { "fastsave", "botspawn", "botmercs", "botpersona", "botemotes", "botloadout" }, pcPlan.Skip(pcPlan.Count - 6));
        }

        // ------------------------------------------------------------------------------------------------ execution: IsModified

        /// <summary>
        /// A JSON object of about 28,700 characters, the shape of a profile (a few fields, a big object of items, an array),
        /// with <paramref name="xp"/> and the key order chosen by <paramref name="zFirst"/>.
        /// </summary>
        private static string Profile(string xp = "1234", bool zFirst = false, string afterBrace = "")
        {
            var items = new StringBuilder();
            for (int i = 0; i < 2600; i++) items.Append(i == 0 ? "" : ",").Append("\"k").Append(i.ToString("D5")).Append("\":").Append(i % 7);
            string z = "\"Z\":\"end\"";
            string body = "\"Name\":\"P\",\"Xp\":" + xp + ",\"Items\":{" + items + "},\"List\":[3,1,2]";
            return "{" + afterBrace + (zFirst ? z + "," + body : body + "," + z) + "}";
        }

        /// <summary>A text the game's Newtonsoft cannot read (the shipped compare throws on it), of a given length.</summary>
        private static string Unreadable(int length)
        {
            return "{" + new string('x', length - 1);
        }

        private sealed class Sections
        {
            public GameContext Game;
            public Type GameProfile;
            public Type Section;

            public object New(string saved, string current)
            {
                object s = RuntimeHelpers.GetUninitializedObject(GameProfile);
                SetField(s, GameProfile, "profileString", current);
                SetField(s, GameProfile, "<SavedProfileString>k__BackingField", saved);
                return s;
            }

            /// <summary>IsModified: "True", "False" or the exception's type name.</summary>
            public string Run(object section)
            {
                try
                {
                    return ((bool)Section.GetProperty("IsModified").GetValue(section)).ToString();
                }
                catch (TargetInvocationException ex)
                {
                    return ex.InnerException.GetType().Name;
                }
            }

            public string Run(string saved, string current)
            {
                return Run(New(saved, current));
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

        private static Sections Open(GameContext game)
        {
            return new Sections
            {
                Game = game,
                GameProfile = game.Get("Game").GetType("Game.GameProfileSection", true),
                Section = game.Get("Gameloft.OnlinePlatform").GetType(FastSavePatch.SectionType, true),
            };
        }

        private static Type Hooks(GameContext game)
        {
            return game.Get("McvsOffline.Server").GetType("McvsOffline.GameDataHooks", true);
        }

        /// <summary>The pairs of the tests below: (name, saved, current).</summary>
        private static List<(string Name, string Saved, string Current)> Pairs()
        {
            string a = Profile();
            return new List<(string, string, string)>
            {
                ("same object", a, a),
                ("same characters", a, new string(a.ToCharArray())),
                ("a longer number", a, Profile(xp: "12345")),
                ("a number of the same length", a, Profile(xp: "1240")),
                ("other key order, same length", a, Profile(zFirst: true)),
                ("whitespace (other length, the same data)", a, Profile(afterBrace: " ")),
                ("unreadable, the same text", Unreadable(70000), Unreadable(70000)),
                ("unreadable, other lengths", Unreadable(70000), Unreadable(70001)),
                ("unreadable, the same length", Unreadable(70000), Unreadable(69999) + "y"),
                ("small, other lengths, the same data", "{\"a\":1,\"b\":2}", "{ \"b\":2,\"a\":1}"),
                ("small, other data", "{\"a\":1}", "{\"a\":22}"),
                ("both null", null, null),
                ("null saved", null, a),
                ("empty saved", "", a),
            };
        }

        [Fact]
        public void IsModifiedAnswersAsTheShippedCodeExceptWhereNoNormalizeRuns()
        {
            string refs = Refs();
            if (refs == null) return;
            var stock = new Dictionary<string, string>(StringComparer.Ordinal);
            using (var game = new GameContext(refs, new Dictionary<string, byte[]>(), null))
            {
                Sections s = Open(game);
                foreach (var p in Pairs()) stock[p.Name] = s.Run(p.Saved, p.Current);
            }
            foreach (var kv in stock) output.WriteLine("shipped: " + kv.Key + " -> " + kv.Value);
            // The shipped code: a real compare of the normalized texts; Newtonsoft's reader exception for the unreadable ones.
            Assert.Equal("False", stock["same object"]);
            Assert.Equal("False", stock["same characters"]);
            Assert.Equal("True", stock["a longer number"]);
            Assert.Equal("True", stock["a number of the same length"]);
            Assert.Equal("False", stock["other key order, same length"]);
            Assert.Equal("False", stock["whitespace (other length, the same data)"]);
            Assert.Equal("JsonReaderException", stock["unreadable, the same text"]);
            Assert.Equal("JsonReaderException", stock["unreadable, other lengths"]);
            Assert.Equal("False", stock["small, other lengths, the same data"]);
            Assert.Equal("True", stock["small, other data"]);
            Assert.Equal("False", stock["both null"]);
            Assert.Equal("True", stock["null saved"]);

            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new FastSavePatch());
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                var lines = new List<string>();
                hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(lines.Add) });
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { true });
                Sections s = Open(game);
                var fast = Pairs().ToDictionary(p => p.Name, p => s.Run(p.Saved, p.Current), StringComparer.Ordinal);
                foreach (var kv in fast) output.WriteLine("patched: " + kv.Key + " -> " + kv.Value);
                foreach (string line in lines) output.WriteLine(line);
                // No normalize for the same text or other lengths of a large text: the unreadable ones prove it (no exception).
                Assert.Equal("False", fast["unreadable, the same text"]);
                Assert.Equal("True", fast["unreadable, other lengths"]);
                // Equal lengths with other characters: the game's compare (it throws on the unreadable text as the shipped code does).
                Assert.Equal(stock["unreadable, the same length"], fast["unreadable, the same length"]);
                Assert.Equal("JsonReaderException", fast["unreadable, the same length"]);
                // The one documented difference on readable texts: the same data in a text of another length (whitespace the
                // game's writers do not produce) is answered "modified": one more save of the same data, never one less.
                Assert.Equal("True", fast["whitespace (other length, the same data)"]);
                // Everything else as shipped.
                foreach (string name in new[] { "same object", "same characters", "a longer number", "a number of the same length", "other key order, same length",
                                                "small, other lengths, the same data", "small, other data", "both null", "null saved", "empty saved" })
                    Assert.True(stock[name] == fast[name], name + ": shipped " + stock[name] + ", patched " + fast[name]);

                Assert.Contains(lines, l => l.StartsWith("json normalize: skipped: ProfileSection.IsModified of a GameProfileSection, 70000 chars saved and 70001 chars now: " +
                                                         "the lengths differ: modified, no normalize (fastsave); thread ", StringComparison.Ordinal));
                Assert.Contains(lines, l => l.StartsWith("json normalize: skipped: ProfileSection.IsModified of a GameProfileSection, 70000 chars saved and 70000 chars now: " +
                                                         "the same text: not modified, no normalize (fastsave)", StringComparison.Ordinal));
                Assert.Contains(lines, l => l.StartsWith("json normalize: ProfileSection.IsModified of a GameProfileSection, 70000 chars saved and 70000 chars now: " +
                                                         "the same length, other text: the game's compare", StringComparison.Ordinal));
                // The large pairs: 2 the same text + 1 unreadable same; 3 other lengths (longer number, whitespace, unreadable);
                // 3 the game's compare (same length, key order, unreadable same length) and 2 null/empty saved.
                string status = (string)hooks.GetMethod("Describe").Invoke(null, null);
                output.WriteLine(status);
                Assert.Contains("; fastsave: IsModified of large gameProfile texts: 3 the same text, 3 other lengths (no normalize), 5 the game's compare; request log lines: 0 summarized", status);

                // embedded.profile.fastSave false: the game's compare for every pair, exactly as shipped.
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { false });
                foreach (var p in Pairs()) Assert.True(stock[p.Name] == s.Run(p.Saved, p.Current), p.Name + " with the switch off");
                Assert.Contains("; fastsave: off (embedded.profile.fastSave false): ", (string)hooks.GetMethod("Describe").Invoke(null, null));
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { true });
            }
        }

        /// <summary>
        /// Build 35 part 2: the match end of the owner's build-34 log on the game's own <c>GameProfileSection</c> (synthetic texts). The
        /// match-over save's new text (compared with the text saved before the match: modified; its own second check the same), then
        /// the CloseConnection save's text, the same characters, compared with the same old saved text before the match-over POST was
        /// answered (modified), then that save's own check after the POST was answered (the same text: no POST) or after it failed
        /// (modified: sent again). The patched code gives the shipped answer at every step, with the switch on and off; the
        /// "profile: repeated save" line and the status part are the only difference (nothing is skipped).
        /// </summary>
        [Fact]
        public void TheMatchEndSequenceKeepsTheShippedAnswers()
        {
            string refs = Refs();
            if (refs == null) return;
            string beforeMatch = Profile(), matchOver = Profile(xp: "12345");
            // (saved, current) per step; "same" marks the step that reuses the previous step's current text object.
            Func<Sections, bool, List<string>> run = (s, answered) =>
            {
                var answers = new List<string>();
                object section = s.New(beforeMatch, matchOver);
                answers.Add(s.Run(section));                       // the match-over save: DoSaveProfile
                answers.Add(s.Run(section));                       // its SaveImplementation (POST sent)
                SetField(section, s.GameProfile, "profileString", new string(matchOver.ToCharArray()));
                answers.Add(s.Run(section));                       // the CloseConnection save, before the POST's answer
                if (answered) SetField(section, s.GameProfile, "<SavedProfileString>k__BackingField", matchOver);
                answers.Add(s.Run(section));                       // its SaveImplementation: answered, or failed
                return answers;
            };
            List<string> stockAnswered, stockFailed;
            using (var game = new GameContext(refs, new Dictionary<string, byte[]>(), null))
            {
                Sections s = Open(game);
                stockAnswered = run(s, true);
                stockFailed = run(s, false);
            }
            Assert.Equal(new[] { "True", "True", "True", "False" }, stockAnswered);
            Assert.Equal(new[] { "True", "True", "True", "True" }, stockFailed);

            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new FastSavePatch());
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                var lines = new List<string>();
                hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(lines.Add) });
                foreach (bool on in new[] { true, false })
                {
                    hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { on });
                    Sections s = Open(game);
                    Assert.Equal(stockAnswered, run(s, true));
                    Assert.Equal(stockFailed, run(s, false));
                }
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { true });
                List<string> repeats = lines.Where(l => l.StartsWith("profile: repeated save", StringComparison.Ordinal)).ToList();
                foreach (string line in repeats) output.WriteLine(line);
                Assert.Equal(4, repeats.Count);
                Assert.All(repeats, l => Assert.Contains("its new gameProfile text is the same as the previous save's (" + matchOver.Length + " chars; ", l));
                Assert.All(repeats, l => Assert.Contains("; the previous save's text was not the saved one yet (its POST not answered yet, or it failed), so this save " +
                                                         "compared with the older saved text (" + beforeMatch.Length + " chars)", l));
                string status = (string)hooks.GetMethod("Describe").Invoke(null, null);
                output.WriteLine(status);
                Assert.Contains("; repeated saves: 4 new gameProfile texts after an earlier one of the same section: 4 the same as the previous (", status);
                Assert.Contains("; 4 checked before the previous save's text was the saved one (then 2 found it saved, 2 sent again)", status);
            }
        }

        /// <summary>A save's second IsModified (SaveImplementation) and a small JSON section (MatchersSection) in the patched code.</summary>
        [Fact]
        public void ASmallJsonSectionKeepsTheGamesCompare()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new FastSavePatch());
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { true });
                Type matchers = game.Get("Game").GetType("Game.MatchersSection", true);
                Type json = game.Get("Gameloft.Util").GetType("Gameloft.Util.Json", true);
                object section = RuntimeHelpers.GetUninitializedObject(matchers);
                object profile = json.GetMethod("LoadObject").Invoke(null, new object[] { "{\"IsInClan\":0,\"Level\":12}" });
                SetField(section, matchers, "<JsonProfile>k__BackingField", profile);
                // The saved text with other whitespace: the same data, another length; small, so the game's compare says unchanged.
                SetField(section, matchers, "<SavedProfileString>k__BackingField", "{ \"Level\":12, \"IsInClan\":0 }");
                PropertyInfo isModified = matchers.GetProperty("IsModified");
                Assert.False((bool)isModified.GetValue(section));
                // A change to the JSON object: modified.
                profile.GetType().GetProperty("Item", new[] { typeof(string) }).SetValue(profile, json.GetMethod("Load").Invoke(null, new object[] { "13" }), new object[] { "Level" });
                Assert.True((bool)isModified.GetValue(section));
            }
        }

        /// <summary>
        /// Build 34 review: a SaveSections section of 16 K characters or more (on the owner's unlock-all profile some were 16 K to
        /// 64 K) keeps the game's compare too: only the gameProfile is answered by the lengths. The same data in a saved text of
        /// another length is "not modified", as shipped, and the status counters do not count it.
        /// </summary>
        [Fact]
        public void ALargeJsonSectionKeepsTheGamesCompare()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new FastSavePatch());
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { true });
                Type matchers = game.Get("Game").GetType("Game.MatchersSection", true);
                Type json = game.Get("Gameloft.Util").GetType("Gameloft.Util.Json", true);
                string pad = new string('m', 30000);
                object section = RuntimeHelpers.GetUninitializedObject(matchers);
                object profile = json.GetMethod("LoadObject").Invoke(null, new object[] { "{\"IsInClan\":0,\"Level\":12,\"Pad\":\"" + pad + "\"}" });
                SetField(section, matchers, "<JsonProfile>k__BackingField", profile);
                string saved = "{ \"Pad\":\"" + pad + "\", \"Level\":12, \"IsInClan\":0 }";
                Assert.True(saved.Length >= (int)hooks.GetField("FastSaveMinChars").GetValue(null));
                SetField(section, matchers, "<SavedProfileString>k__BackingField", saved);
                PropertyInfo isModified = matchers.GetProperty("IsModified");
                Assert.False((bool)isModified.GetValue(section));
                profile.GetType().GetProperty("Item", new[] { typeof(string) }).SetValue(profile, json.GetMethod("Load").Invoke(null, new object[] { "13" }), new object[] { "Level" });
                Assert.True((bool)isModified.GetValue(section));
                Assert.Contains("; fastsave: no IsModified of a large gameProfile text yet", (string)hooks.GetMethod("Describe").Invoke(null, null));
            }
        }

        [Fact]
        public void WithoutTheServerDllOrWithAThrowingHookTheGameCompares()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new FastSavePatch());
            using (var bare = new GameContext(refs, patched, null))
            {
                Type helper = bare.Get("Gameloft.OnlinePlatform").GetType(FastSavePatch.HelperNamespace + "." + FastSavePatch.HelperType, true);
                FieldInfo latch = helper.GetField("hooksMissing", Static);
                Assert.False((bool)latch.GetValue(null));
                Sections s = Open(bare);
                Assert.Equal("JsonReaderException", s.Run(Unreadable(30000), Unreadable(30000)));   // the game's normalize ran
                Assert.True((bool)latch.GetValue(null));
                Assert.Equal("False", s.Run(Profile(), Profile(zFirst: true)));
                Assert.Equal("True", s.Run(Profile(), Profile(xp: "12345")));
                // The log text is the game's (the URL encoding).
                object parameters = NewParameters(bare, ("data", new string('a', 5000) + "&="));
                string text = (string)helper.GetMethod("LogParameters", Static).Invoke(null, new[] { parameters });
                Assert.Equal(parameters.ToString(), text);
                Assert.EndsWith("%26%3D", text);
            }
            // What the hook does not decide (small texts) or cannot read (a value without StringValue) is "the game's way" inside the hook (2, null): no latch.
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                Assert.Equal(2, (int)hooks.GetMethod("ProfileModified").Invoke(null, new object[] { null, "a", "bb" }));
                Assert.Null(hooks.GetMethod("RequestLogParameters").Invoke(null, new object[] { new Dictionary<string, object> { ["x"] = new object(), ["y"] = new string('y', 9000) } }));
                Type helper = game.Get("Gameloft.OnlinePlatform").GetType(FastSavePatch.HelperNamespace + "." + FastSavePatch.HelperType, true);
                Assert.Equal(2, (int)helper.GetMethod("IsModified", Static).Invoke(null, new object[] { null, "a", "bb" }));
                Assert.False((bool)helper.GetField("hooksMissing", Static).GetValue(null));
            }
        }

        // ------------------------------------------------------------------------------------------------ execution: the log line

        private static object NewParameters(GameContext game, params (string Key, string Value)[] values)
        {
            Assembly online = game.Get("Gameloft.OnlinePlatform");
            Type parametersType = online.GetType(FastSavePatch.ParametersType, true);
            Type valueType = online.GetType("Gameloft.OnlinePlatform.RequestValue", true);
            object parameters = Activator.CreateInstance(parametersType);
            foreach (var v in values)
                ((IDictionary)parameters)[v.Key] = valueType.GetConstructor(new[] { typeof(object) }).Invoke(new object[] { v.Value });
            return parameters;
        }

        /// <summary>
        /// The game's own POST request through <c>PrepareToSend</c> (via <c>ResolveUri</c>, no service and no session): its body and
        /// the message of its "Send POST request" line, caught by the game's MemoryLogger.
        /// </summary>
        private static (string Body, string Line) Post(GameContext game, params (string Key, string Value)[] values)
        {
            Assembly online = game.Get("Gameloft.OnlinePlatform");
            Assembly logs = game.Get("Gameloft.Logs");
            Type log = logs.GetType("Gameloft.Log", true);
            Type level = logs.GetType("Gameloft.Logs.LogLevel", true);
            log.GetMethod("EnableLogCategory").Invoke(null, new[] { Enum.Parse(level, "Info") });
            object memory = Activator.CreateInstance(logs.GetType("Gameloft.Logs.MemoryLogger", true));
            object settings = log.GetProperty("Settings").GetValue(null);
            settings.GetType().GetMethod("AddLogger").Invoke(settings, new[] { memory });
            try
            {
                Type requestType = online.GetType(FastSavePatch.RequestType, true);
                var request = (HttpRequestMessage)requestType.GetConstructor(new[] { typeof(Uri), typeof(string), typeof(string) })
                    .Invoke(new object[] { new Uri("http://127.0.0.1:51780/profiles/me/myprofile"), "dc", "client" });
                request.Method = HttpMethod.Post;
                object parameters = requestType.GetProperty("Parameters").GetValue(request);
                Type valueType = online.GetType("Gameloft.OnlinePlatform.RequestValue", true);
                foreach (var v in values)
                    ((IDictionary)parameters)[v.Key] = valueType.GetConstructor(new[] { typeof(object) }).Invoke(new object[] { v.Value });
                var resolve = (Task<Uri>)requestType.GetMethod("ResolveUri").Invoke(request, new object[] { null, CancellationToken.None });
                Assert.Equal("http://127.0.0.1:51780/profiles/me/myprofile", resolve.Result.ToString());
                string body = request.Content.ReadAsStringAsync().Result;
                var messages = new List<string>();
                foreach (object entry in (IEnumerable)memory.GetType().GetProperty("Entries").GetValue(memory))
                    messages.Add((string)entry.GetType().GetField("Message").GetValue(entry));
                return (body, Assert.Single(messages, m => m.Contains("Send POST request")));
            }
            finally
            {
                settings.GetType().GetMethod("RemoveLogger").Invoke(settings, new[] { memory });
            }
        }

        [Fact]
        public void APostKeepsItsBodyAndItsLogLineGetsASummaryOfLongParameters()
        {
            string refs = Refs();
            if (refs == null) return;
            string profile = Profile();                          // ~28,700 chars of JSON: quotes, braces and commas to encode
            var big = new[] { ("data", profile), ("operation", "set"), ("visibility", "restricted") };
            var small = new[] { ("data", "{\"a\":1}"), ("operation", "merge") };
            (string Body, string Line) stockBig, stockSmall;
            using (var game = new GameContext(refs, new Dictionary<string, byte[]>(), null))
            {
                stockBig = Post(game, big);
                stockSmall = Post(game, small);
            }
            output.WriteLine("shipped line: " + stockBig.Line.Length + " chars, body " + stockBig.Body.Length + " chars");
            Assert.Contains(stockBig.Body, stockBig.Line);    // the shipped line has the whole encoded body in it
            Assert.True(stockBig.Body.Length > profile.Length);

            byte[] server = Server();
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new FastSavePatch());
            using (var game = new GameContext(refs, patched, server))
            {
                Type hooks = Hooks(game);
                var lines = new List<string>();
                hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(lines.Add) });
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { true });
                (string Body, string Line) fastBig = Post(game, big);
                (string Body, string Line) fastSmall = Post(game, small);
                output.WriteLine("patched line: " + fastBig.Line);
                // The request is the same: the body is the game's own encode.
                Assert.Equal(stockBig.Body, fastBig.Body);
                Assert.Equal(stockSmall.Body, fastSmall.Body);
                // Short parameters: the game's line exactly.
                Assert.Equal(stockSmall.Line, fastSmall.Line);
                // Long ones: a bounded summary instead of the encoding.
                int total = "data".Length + profile.Length + "operation".Length + 3 + "visibility".Length + "restricted".Length;
                Assert.Equal(stockBig.Line.Substring(0, stockBig.Line.IndexOf(" with parameters ", StringComparison.Ordinal)) + " with parameters " +
                             "(not URL-encoded for this log line by MCVS Encore: 3 parameters, " + total + " chars: data " + profile.Length +
                             " chars, operation 3 chars, visibility 10 chars)", fastBig.Line);
                Assert.True(fastBig.Line.Length < 400);
                Assert.Contains(lines, l => l.StartsWith("fastsave: a game log line got a summary of its request parameters instead of their URL encoding (3 parameters, " +
                                                         total + " chars: data " + profile.Length + " chars", StringComparison.Ordinal));
                Assert.Contains("request log lines: 1 summarized (" + total + " chars not URL-encoded)", (string)hooks.GetMethod("Describe").Invoke(null, null));

                // The switch off: the game's line again.
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { false });
                Assert.Equal(stockBig.Line.Length, Post(game, big).Line.Length);
                hooks.GetMethod("ConfigureFastSave").Invoke(null, new object[] { true });
            }
        }

        [Fact]
        public void IlVerifyAcceptsThePatchedMethods()
        {
            string refs = Refs();
            if (refs == null) return;
            RealAdminPagePatchTests.AssertIlVerifyClean(output, refs, Assembly, new IlPatch[] { new FastSavePatch() },
                                                        new[] { @"\]Gameloft\.OnlinePlatform\.ProfileSection\.get_IsModified$", @"\]<SendRequest>d__70\.MoveNext$",
                                                                @"\]<PrepareToSend>d__12\.MoveNext$" }, 3,
                                                        "ProfileSection::get_IsModified", "d__70::MoveNext", "d__12::MoveNext", "McvsFastSave::IsModified",
                                                        "McvsFastSave::LogParameters", "McvsFastSave::ForwardModified", "McvsFastSave::ForwardParameters");
        }
    }
}
