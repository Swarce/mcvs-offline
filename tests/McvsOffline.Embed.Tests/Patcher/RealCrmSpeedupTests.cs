using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Patcher.Patches;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;
using Xunit.Abstractions;
using GameContext = McvsOffline.Embed.Tests.Patcher.RealGamePatchTests.GameContext;

namespace McvsOffline.Embed.Tests.Patcher
{
    /// <summary>
    /// Build 39's two experimental CRM settings of patch 'crmtables' on the player's REAL Gameloft.Engine.dll (Android 1.17.32;
    /// the patched methods have the same fingerprints on Steam 1.17.30), executed on net8 next to the shipped engine with the real
    /// <c>McvsOffline.GameDataHooks</c> as the server:
    /// <list type="bullet">
    /// <item><c>embedded.crm.batchNewDatabase</c>: <c>PerUserDatabase.GetDatabase</c> creates new per-user databases whose
    /// <c>DatabaseLoaded</c> handlers set four changers (none, A, B, A again: the shape of a bot's spawn in the tester's log), on
    /// 7 credentials. Shipped, patched with the switch off, patched with it on and patched without the server give the same rows,
    /// the same Changer object (the last handler's), the same handler order, TablesLoaded after the final state, and after a
    /// throwing handler the state of the last completed set; with the switch on each database is restored and applied once
    /// instead of four restores and three applies. A ScheduleDataTableController that watches the file, an unknown handler, and
    /// a changer with a GamepadAimAssist table keep the game's sequence.</item>
    /// <item><c>embedded.crm.indexedApply</c>: generated tables (duplicate keys, empty strings, numbers as index values, a
    /// changer that writes into an index column, null and short rows, a non-convertible cell) get the same rows (or the same
    /// exception) through <c>Database.Changer</c> with and without the map, and with the switch off.</item>
    /// </list>
    /// The engine's file read, the File setter's <c>GlfStream.Exists</c> and the Database constructor's <c>GameApplication.Instance</c> are
    /// replaced in EVERY copy (shipped and patched) by test stand-ins. Skipped without the game's assemblies unless
    /// MCVS_REQUIRE_REAL_CLIENT=1.
    /// </summary>
    [Collection("GameHooks")]
    public class RealCrmSpeedupTests
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ITestOutputHelper output;

        public RealCrmSpeedupTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        /// <summary>The game's assemblies: Android's (MCVS_REFS) or, for <paramref name="pc"/>, the Steam install's (MCVS_PC_REFS); null: skipped.</summary>
        private string Folder(bool pc)
        {
            return pc ? McvsOffline.Embed.Tests.Patcher.Pc.RealPc.Folder(output) : Refs();
        }

        private string Refs()
        {
            string dir = TestEnvironment.GameAssemblies;
            if (dir != null && File.Exists(Path.Combine(dir, "Gameloft.Engine.dll"))) return dir;
            if (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1")
                throw new InvalidOperationException("MCVS_REQUIRE_REAL_CLIENT=1 but MCVS_REFS has no Gameloft.Engine.dll");
            output.WriteLine("the game's assemblies are not available (MCVS_REFS): skipped");
            return null;
        }

        private static byte[] Server()
        {
            return FixtureCompiler.Compile("McvsOffline.Server", FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"));
        }

        /// <summary>The four ways the engine runs: the shipped one, and the patched one with the switch off, on, and without the server.</summary>
        private enum Variant { Shipped, Off, On, NoServer }

        /// <summary>
        /// A look-alike of the game's <c>CRMComponent</c> handler (the same full name and method name, which is all the batch hook
        /// goes by) that sets a given changer, can throw instead, and can watch the new database's TablesLoaded.
        /// </summary>
        private const string HandlerSource = @"
namespace Gameloft.Engine
{
    public class CRMComponent
    {
        public static System.Collections.Generic.List<string> Calls = new System.Collections.Generic.List<string>();
        public string Name;
        public CRMDatabaseChanger Next;
        public bool Throw;
        public System.Func<object, string> Snapshot;
        public System.Collections.Generic.List<string> Seen;

        public void PerUserDatabase_DatabaseLoaded(PerUserDatabase.DatabaseLoadedArgs args)
        {
            Calls.Add(Name);
            if (Throw) throw new System.InvalidOperationException(Name);
            if (Seen != null)
            {
                Database db = args.Database;
                db.TablesLoaded += (s, e) => Seen.Add(Snapshot(db));
            }
            args.Database.Changer = Next;
        }
    }

    public class OtherListener
    {
        public void Handle(PerUserDatabase.DatabaseLoadedArgs args) { }
    }
}";

        private static byte[] Handlers(string refs)
        {
            byte[][] references = new[] { "Gameloft.Engine.dll", "Gameloft.OnlinePlatform.dll", "Gameloft.Util.dll", "Newtonsoft.Json.dll" }
                .Select(f => File.ReadAllBytes(Path.Combine(refs, f))).ToArray();
            return FixtureCompiler.Compile("McvsTestHandlers", new[] { HandlerSource }, references);
        }

        /// <summary>
        /// <see cref="RealHitchPatchTests.Instrument"/> plus <c>the File setter's <c>GlfStream.Exists</c> check answering true and the Database constructor
        /// without its <c>GameApplication.Instance.SupportsDataChanged</c> read (a development-build subscription), so that
        /// <c>PerUserDatabase.GetDatabase</c> runs outside the game.
        /// </summary>
        private static byte[] Instrument(string refs, byte[] image)
        {
            byte[] withReads = RealHitchPatchTests.Instrument(refs, image);
            using (var resolver = new DefaultAssemblyResolver())
            {
                resolver.AddSearchDirectory(refs);
                using (var module = ModuleDefinition.ReadModule(new MemoryStream(withReads), new ReaderParameters { AssemblyResolver = resolver, InMemory = true }))
                {
                    // Database.File's setter: "if (!GlfStream.Exists(file)) throw" (GlfStream's type initializer needs the engine) -> true.
                    MethodDefinition setFile = module.GetType(CrmTablesPatch.TypeName).Methods.Single(m => m.Name == "set_File");
                    Instruction exists = setFile.Body.Instructions.Single(i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "Exists" &&
                                                                               ((MethodReference)i.Operand).DeclaringType.Name == "GlfStream");
                    setFile.Body.GetILProcessor().InsertBefore(exists, Instruction.Create(OpCodes.Pop));
                    exists.OpCode = OpCodes.Ldc_I4_1;
                    exists.Operand = null;
                    MethodDefinition ctor = module.GetType(CrmTablesPatch.TypeName).Methods.Single(m => m.IsConstructor && !m.IsStatic && m.Parameters.Count == 0);
                    Instruction instance = ctor.Body.Instructions.Single(i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "get_Instance" &&
                                                                              i.Next.OpCode == OpCodes.Callvirt && ((MethodReference)i.Next.Operand).Name == "get_SupportsDataChanged");
                    instance.Next.OpCode = OpCodes.Nop;
                    instance.Next.Operand = null;
                    instance.OpCode = OpCodes.Ldc_I4_0;
                    instance.Operand = null;
                    var stream = new MemoryStream();
                    module.Write(stream);
                    return stream.ToArray();
                }
            }
        }

        private sealed class Images
        {
            public byte[] Shipped, Patched, Server, Handlers, Newtonsoft;
        }

        private Images Build(string refs, bool pc)
        {
            var images = new Images { Server = Server(), Handlers = Handlers(refs) };
            byte[] patched = pc
                ? McvsOffline.Embed.Tests.Patcher.Pc.RealPc.Patch(refs, PcHookServer.Compile(), null, McvsOffline.Patcher.Core.BuildProfile.PcSteam6372049, new CrmTablesPatch())["Gameloft.Engine.dll"]
                : RealGamePatchTests.PatchReal(refs, images.Server, null, new CrmTablesPatch())["Gameloft.Engine.dll"];
            images.Shipped = Instrument(refs, File.ReadAllBytes(Path.Combine(refs, "Gameloft.Engine.dll")));
            // Steam's Newtonsoft.Json (a .NET Framework build) needs System.Security.Permissions to populate objects on net8, which
            // this test host lacks: the Steam engine runs here with the Android game's Newtonsoft.Json (the engine is what is tested).
            string android = TestEnvironment.GameAssemblies;
            if (pc && android != null && File.Exists(Path.Combine(android, "Newtonsoft.Json.dll"))) images.Newtonsoft = File.ReadAllBytes(Path.Combine(android, "Newtonsoft.Json.dll"));
            images.Patched = Instrument(refs, patched);
            return images;
        }

        private static GameContext Context(string refs, Images images, Variant variant)
        {
            var overrides = new Dictionary<string, byte[]>
            {
                ["Gameloft.Engine.dll"] = variant == Variant.Shipped ? images.Shipped : images.Patched,
                ["McvsTestHandlers.dll"] = images.Handlers,
            };
            if (images.Newtonsoft != null) overrides["Newtonsoft.Json.dll"] = images.Newtonsoft;
            return new GameContext(refs, overrides, variant == Variant.Shipped || variant == Variant.NoServer ? null : images.Server);
        }

        /// <summary>The engine's types and members one run needs, in one context.</summary>
        private sealed class Engine
        {
            public Type Database, Table, ChangerType, PerUser, Credential, Hooks;
            public MethodInfo Parse, GetDatabase, GetByKey;
            public ConstructorInfo NewChanger;
            public PropertyInfo Changer, Tables;
            public EventInfo Loaded;
            public Type Handler;
            public List<string> Lines = new List<string>();

            public Engine(GameContext game, Variant variant)
            {
                Assembly engine = game.Get("Gameloft.Engine");
                Database = engine.GetType("Gameloft.Engine.Database", true);
                Table = engine.GetType("Gameloft.Engine.Database+Table", true);
                ChangerType = engine.GetType("Gameloft.Engine.CRMDatabaseChanger", true);
                PerUser = engine.GetType("Gameloft.Engine.PerUserDatabase", true);
                Credential = game.Get("Gameloft.OnlinePlatform").GetType("Gameloft.OnlinePlatform.Credential", true);
                Type jobject = game.Get("Newtonsoft.Json").GetType("Newtonsoft.Json.Linq.JObject", true);
                Parse = jobject.GetMethod("Parse", new[] { typeof(string) });
                NewChanger = ChangerType.GetConstructor(new[] { jobject });
                GetDatabase = PerUser.GetMethods().Single(m => m.Name == "GetDatabase" && m.GetParameters().Length == 3 && m.GetParameters()[2].ParameterType == typeof(bool));
                GetByKey = PerUser.GetMethods().Single(m => m.Name == "GetDatabase" && m.GetParameters().Length == 1);
                Changer = Database.GetProperty("Changer");
                Tables = Database.GetProperty("Tables", All);
                Loaded = PerUser.GetEvent("DatabaseLoaded");
                Handler = game.Get("McvsTestHandlers").GetType("Gameloft.Engine.CRMComponent", true);
                if (variant == Variant.Off || variant == Variant.On)
                {
                    Hooks = game.Get("McvsOffline.Server").GetType("McvsOffline.GameDataHooks", true);
                    Hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(l => { lock (Lines) Lines.Add(l); }) });
                    Hooks.GetMethod("ConfigureCrmSpeedups").Invoke(null, new object[] { variant == Variant.On, false });
                }
            }

            public object NewChangerOf(string json)
            {
                return json == null ? null : NewChanger.Invoke(new[] { Parse.Invoke(null, new object[] { json }) });
            }

            public object Cred(string name)
            {
                object boxed = Activator.CreateInstance(Credential);
                Credential.GetField("<FormattedCredential>k__BackingField", All).SetValue(boxed, name);
                return boxed;
            }

            public object Look(string name, object next, bool fail = false, List<string> seen = null)
            {
                object handler = Activator.CreateInstance(Handler);
                Handler.GetField("Name").SetValue(handler, name);
                Handler.GetField("Next").SetValue(handler, next);
                Handler.GetField("Throw").SetValue(handler, fail);
                if (seen != null)
                {
                    Handler.GetField("Seen").SetValue(handler, seen);
                    Handler.GetField("Snapshot").SetValue(handler, new Func<object, string>(db => Snap(db)));
                }
                return handler;
            }

            public Delegate Subscribe(object handler)
            {
                Delegate d = Delegate.CreateDelegate(Loaded.EventHandlerType, handler, handler.GetType().GetMethod("PerUserDatabase_DatabaseLoaded"));
                Loaded.AddEventHandler(null, d);
                return d;
            }

            public List<string> Calls { get { return (List<string>)Handler.GetField("Calls").GetValue(null); } }

            public string Snap(object database)
            {
                return RealHitchPatchTests.Snapshot((IDictionary)Tables.GetValue(database), Table);
            }

            public int Count(string property)
            {
                return Hooks == null ? -1 : Convert.ToInt32(Hooks.GetProperty(property).GetValue(null), CultureInfo.InvariantCulture);
            }
        }

        private sealed class BatchRun
        {
            public List<string> Snapshots = new List<string>();
            public List<string> Changers = new List<string>();        // which handler's object each database's Changer is
            public List<string> Calls = new List<string>();
            public List<string> LastSeen = new List<string>();        // the snapshot TablesLoaded saw last (watching databases)
            public List<int> Seen = new List<int>();
            public List<string> Errors = new List<string>();
            public List<string> Prints = new List<string>();          // build 40: each database's CRM fingerprint (the test's own hash)
            public List<string> Edited = new List<string>();          // ... after one cell of its first CRM table was changed
            public int Reads, Applies = -1, Batches = -1, Refused = -1, NewDatabases = -1;
            public List<string> Lines;
            public Variant Variant;
        }

        /// <summary>
        /// For each of <paramref name="bots"/> credentials: subscribe the handlers <paramref name="make"/> builds (named changers:
        /// "A", "B", "E" = no cells, "AIM" = a GamepadAimAssist table), create the database with GetDatabase, unsubscribe, and
        /// record its rows, which handler's object its Changer is, the handler calls, TablesLoaded's last snapshot and any error.
        /// </summary>
        private BatchRun RunBatch(string refs, Images images, Variant variant, string file, int bots,
                                  Func<Engine, Dictionary<string, object>, List<string>, List<object>> make, Action<Engine, GameContext> before = null,
                                  bool indexed = false, bool edit = false)
        {
            var run = new BatchRun { Variant = variant };
            using (GameContext game = Context(refs, images, variant))
            {
                var e = new Engine(game, variant);
                // Build 40: the index too (the switch of the batch stays the variant's).
                if (indexed && e.Hooks != null) e.Hooks.GetMethod("ConfigureCrmSpeedups").Invoke(null, new object[] { variant == Variant.On, true });
                before?.Invoke(e, game);
                for (int b = 1; b <= bots; b++)
                {
                    var changers = new Dictionary<string, object>
                    {
                        ["A"] = e.NewChangerOf(RealHitchPatchTests.Cells1), ["A2"] = e.NewChangerOf(RealHitchPatchTests.Cells1),
                        ["B"] = e.NewChangerOf(RealHitchPatchTests.Cells2), ["E"] = e.NewChangerOf("{}"),
                        ["AIM"] = e.NewChangerOf(@"{ ""GamepadAimAssistTuning"": { ""Id@X"": { ""a"": ""1"" } }, ""Bots"": { ""Name@Name"": { ""Kim"": ""Aim"" } } }"),
                    };
                    var seen = new List<string>();
                    List<object> handlers = make(e, changers, seen);
                    var delegates = handlers.Select(h => h is Delegate d ? AddRaw(e, d) : e.Subscribe(h)).ToList();
                    e.Calls.Clear();
                    object database = null;
                    try
                    {
                        database = e.GetDatabase.Invoke(null, new[] { file, e.Cred("bot:" + b), (object)true });
                    }
                    catch (TargetInvocationException ex)
                    {
                        run.Errors.Add(ex.InnerException.GetType().Name + ": " + ex.InnerException.Message);
                        database = e.GetByKey.Invoke(null, new object[] { file + "@bot:" + b });
                        if (database == null) throw new InvalidOperationException("GetDatabase failed before the database was stored", ex.InnerException);
                    }
                    foreach (Delegate d in delegates) e.Loaded.RemoveEventHandler(null, d);
                    // Build 41 (the tester's build-40 report, 6.9): the hook finds the game's key of the database (path@credential) in the
                    // real engine's map, by reflection, as it does after a bot room to tell the player's databases from the bots'.
                    Assert.Equal(file + "@bot:" + b, McvsOffline.GameDataHooks.PerUserKeyOf(database));
                    run.Snapshots.Add(e.Snap(database));
                    object current = e.Changer.GetValue(database);
                    run.Changers.Add(current == null ? "null" : changers.Where(kv => ReferenceEquals(kv.Value, current)).Select(kv => kv.Key).DefaultIfEmpty("other").First());
                    run.Calls.Add(string.Join(",", e.Calls));
                    run.Seen.Add(seen.Count);
                    run.LastSeen.Add(seen.Count == 0 ? null : seen[seen.Count - 1]);
                    // Build 40: the CRM fingerprint of the final rows (this test's McvsOffline.GameDataHooks, by reflection on the engine's
                    // objects, so also for the shipped engine), and with edit one cell of the first named table changed.
                    run.Prints.Add(McvsOffline.GameDataHooks.CrmFingerprint(database).Text);
                    if (edit)
                    {
                        IList named = (IList)e.ChangerType.GetProperty("TableChangers").GetValue(current);
                        string first = (string)named[0].GetType().GetProperty("TableName").GetValue(named[0]);
                        object table = ((IDictionary)e.Tables.GetValue(database))[first];
                        object[][] rows = (object[][])e.Table.GetField("Rows").GetValue(table);
                        rows[rows.Length - 1][rows[rows.Length - 1].Length - 1] = "an edited cell";
                        run.Edited.Add(McvsOffline.GameDataHooks.CrmFingerprint(database).Text);
                    }
                }
                run.Reads = (int)game.Get("Gameloft.Engine").GetType("Gameloft.Engine.AssetStream", true).GetField(RealHitchPatchTests.ReadsField, All).GetValue(null);
                run.Applies = e.Count("CrmApplyCount");
                run.Batches = e.Count("CrmBatchCount");
                run.Refused = e.Count("CrmBatchRefusedCount");
                run.NewDatabases = e.Count("CrmNewDatabaseCount");
                run.Lines = e.Lines;
            }
            return run;
        }

        private static Delegate AddRaw(Engine e, Delegate d)
        {
            e.Loaded.AddEventHandler(null, d);
            return d;
        }

        private string NewFile(string name)
        {
            string file = Path.Combine(TestEnvironment.NewTempDir(name), "MCVS_Test.xlsx");
            File.WriteAllText(file, RealHitchPatchTests.BaseDatabase);
            return file;
        }

        private void AssertSame(BatchRun shipped, BatchRun other, string what)
        {
            // Build 39 review: the game's own sequence (the switch off, no server) also raises TablesLoaded as often as the shipped one.
            if (other.Variant != Variant.On) Assert.Equal(shipped.Seen, other.Seen);
            for (int i = 0; i < shipped.Snapshots.Count; i++)
            {
                Assert.True(shipped.Snapshots[i] == other.Snapshots[i], what + " database " + (i + 1) + ":\n" + shipped.Snapshots[i] + "\nvs\n" + other.Snapshots[i]);
                Assert.Equal(shipped.Changers[i], other.Changers[i]);
                Assert.Equal(shipped.Calls[i], other.Calls[i]);
                Assert.Equal(shipped.LastSeen[i], other.LastSeen[i]);
            }
            Assert.Equal(shipped.Errors, other.Errors);
        }

        /// <summary>The spawn's shape: none, A, B, A again (a new object), the first handler watching TablesLoaded.</summary>
        private static List<object> SpawnHandlers(Engine e, Dictionary<string, object> c, List<string> seen)
        {
            return new List<object> { e.Look("h1", c["E"], seen: seen), e.Look("h2", c["A"]), e.Look("h3", c["B"]), e.Look("h4", c["A2"]) };
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ABatchedNewDatabaseHasTheShippedRowsChangerAndOrderWithOneRestoreAndOneApply(bool pc)
        {
            string refs = Folder(pc);
            if (refs == null) return;
            Images images = Build(refs, pc);
            string file = NewFile("crm-batch");
            BatchRun shipped = RunBatch(refs, images, Variant.Shipped, file, 7, SpawnHandlers);
            BatchRun off = RunBatch(refs, images, Variant.Off, file, 7, SpawnHandlers);
            BatchRun on = RunBatch(refs, images, Variant.On, file, 7, SpawnHandlers);
            BatchRun latched = RunBatch(refs, images, Variant.NoServer, file, 7, SpawnHandlers);
            foreach (string l in on.Lines) output.WriteLine(l);
            AssertSame(shipped, off, "switch off");
            AssertSame(shipped, on, "switch on");
            AssertSame(shipped, latched, "no server");
            Assert.All(shipped.Changers, c => Assert.Equal("A2", c));                 // the last handler's object
            Assert.All(shipped.Calls, c => Assert.Equal("h1,h2,h3,h4", c));          // every handler, in order
            Assert.Contains("rifle|Double:15|Rifle|null|", shipped.Snapshots[0]);     // A's ADD cell once
            Assert.Contains("Flank Sinatra|", shipped.Snapshots[6]);
            // TablesLoaded: the shipped engine raised it at each of its three reloads, the batch once, both after the final state.
            Assert.All(shipped.Seen, n => Assert.Equal(3, n));
            Assert.All(on.Seen, n => Assert.Equal(1, n));
            for (int i = 0; i < 7; i++) Assert.Equal(on.Snapshots[i], on.LastSeen[i]);
            // Restores and applies: the shipped engine read the file 4 times per database (the new database and three reloads)
            // and applied 3 times; the batch reads it for the first two databases only (the second's parse is kept) and applies once.
            output.WriteLine("file reads: shipped " + shipped.Reads + ", off " + off.Reads + ", on " + on.Reads + "; applies off " + off.Applies + ", on " + on.Applies);
            Assert.Equal(28, shipped.Reads);
            Assert.Equal(shipped.Reads, latched.Reads);
            Assert.Equal(2, on.Reads);
            Assert.Equal(21, off.Applies);
            Assert.Equal(7, on.Applies);
            Assert.Equal(7, on.Batches);
            Assert.Equal(0, off.Batches);
            Assert.Equal(7, off.NewDatabases);
            Assert.Equal(7, on.Lines.Count(l => l.Contains(": a new per-user database's DatabaseLoaded handlers ran as one batch: 4 changer sets stored, the last changer is applied once now (embedded.crm.batchNewDatabase)")));
            Assert.DoesNotContain(on.Lines, l => l.Contains("got other CRM cells"));
            Assert.Equal(14, off.Lines.Count(l => l.Contains("got other CRM cells")));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AThrowingHandlerLeavesTheStateOfTheLastCompletedSet(bool pc)
        {
            string refs = Folder(pc);
            if (refs == null) return;
            Images images = Build(refs, pc);
            string file = NewFile("crm-batch-throw");
            Func<Engine, Dictionary<string, object>, List<string>, List<object>> make = (e, c, seen) =>
                new List<object> { e.Look("h1", c["E"]), e.Look("h2", c["A"]), e.Look("h3", c["B"], fail: true), e.Look("h4", c["A2"]) };
            BatchRun shipped = RunBatch(refs, images, Variant.Shipped, file, 3, make);
            BatchRun on = RunBatch(refs, images, Variant.On, file, 3, make);
            BatchRun off = RunBatch(refs, images, Variant.Off, file, 3, make);
            AssertSame(shipped, on, "switch on");
            AssertSame(shipped, off, "switch off");
            Assert.Equal(3, shipped.Errors.Count);
            Assert.All(shipped.Errors, x => Assert.Equal("InvalidOperationException: h3", x));
            Assert.All(shipped.Changers, c => Assert.Equal("A", c));
            Assert.All(shipped.Calls, c => Assert.Equal("h1,h2,h3", c));
            Assert.Contains("rifle|Double:15|Rifle|null|", shipped.Snapshots[0]);
            Assert.Equal(3, on.Batches);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AWatchingControllerAnUnknownHandlerOrAnAimAssistTableKeepTheGamesSequence(bool pc)
        {
            string refs = Folder(pc);
            if (refs == null) return;
            Images images = Build(refs, pc);
            string file = NewFile("crm-batch-refused");

            // A ScheduleDataTableController whose database has the same file: refused; one that watches another file: batched.
            foreach (bool sameFile in new[] { true, false })
            {
                Action<Engine, GameContext> controller = (e, game) =>
                {
                    Type open = game.Get("Gameloft.Engine").GetType("Gameloft.Engine.Notifications.ScheduleDataTableController`1", true);
                    Type item = game.Get("Gameloft.Engine").GetType("Gameloft.Engine.Notifications.ScheduleDataTableItem", true);
                    object c = Activator.CreateInstance(open.MakeGenericType(item));   // subscribes DatabaseLoaded in its constructor
                    object watched = RuntimeHelpers.GetUninitializedObject(e.Database);
                    e.Tables.SetValue(watched, Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), e.Table)));
                    e.Database.GetField("file", All).SetValue(watched, sameFile ? file : "Design/MCVS_Notifications.xlsx");
                    e.Database.GetField("tableCache", All).SetValue(watched, Activator.CreateInstance(e.Database.GetField("tableCache", All).FieldType));
                    c.GetType().GetMethod("SetDatabase").Invoke(c, new[] { watched });
                };
                BatchRun shipped = RunBatch(refs, images, Variant.Shipped, file, 2, SpawnHandlers, controller);
                BatchRun on = RunBatch(refs, images, Variant.On, file, 2, SpawnHandlers, controller);
                foreach (string l in on.Lines) output.WriteLine(l);
                AssertSame(shipped, on, sameFile ? "a controller of this file" : "a controller of another file");
                if (sameFile)
                {
                    Assert.Equal(0, on.Batches);
                    Assert.Equal(2, on.Refused);
                    Assert.Contains(on.Lines, l => l.Contains("(not batched: a ScheduleDataTableController watches " + file));
                }
                else
                {
                    Assert.Equal(2, on.Batches);
                }
            }

            // An unknown handler (another type's method): refused.
            Func<Engine, Dictionary<string, object>, List<string>, List<object>> unknown = (e, c, seen) =>
            {
                List<object> list = SpawnHandlers(e, c, seen);
                object other = Activator.CreateInstance(e.Handler.Assembly.GetType("Gameloft.Engine.OtherListener", true));
                list.Add(Delegate.CreateDelegate(e.Loaded.EventHandlerType, other, other.GetType().GetMethod("Handle")));
                return list;
            };
            BatchRun shippedU = RunBatch(refs, images, Variant.Shipped, file, 2, unknown);
            BatchRun onU = RunBatch(refs, images, Variant.On, file, 2, unknown);
            AssertSame(shippedU, onU, "an unknown handler");
            Assert.Equal(0, onU.Batches);
            Assert.Contains(onU.Lines, l => l.Contains("(not batched: a DatabaseLoaded handler of an unknown kind (Gameloft.Engine.OtherListener.Handle))"));

            // A changer with a GamepadAimAssist table in the middle: the batch ends there, the game's setter from then on.
            Func<Engine, Dictionary<string, object>, List<string>, List<object>> aim = (e, c, seen) =>
                new List<object> { e.Look("h1", c["A"], seen: seen), e.Look("h2", c["AIM"]), e.Look("h3", c["B"]) };
            BatchRun shippedA = RunBatch(refs, images, Variant.Shipped, file, 2, aim);
            BatchRun onA = RunBatch(refs, images, Variant.On, file, 2, aim);
            foreach (string l in onA.Lines) output.WriteLine(l);
            AssertSame(shippedA, onA, "a GamepadAimAssist table");
            Assert.Equal(2, onA.Lines.Count(l => l.Contains("ended early (a changer with a GamepadAimAssist table")));
        }

        /// <summary>
        /// Build 40: the CRM fingerprint of a new per-user database's final rows (taken by the patched <c>RaiseLoaded</c>'s Loaded
        /// hook after the handlers, and by this test's own copy of the hash on the shipped engine) is the same with the batch and the
        /// index on or off, and the shipped engine's; another final changer or one changed cell gives another one. The hook's line
        /// (outside a bot room) carries the same value.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheCrmFingerprintIsTheSameWithTheBatchAndTheIndexOnOrOffAndDiffersWithACell(bool pc)
        {
            string refs = Folder(pc);
            if (refs == null) return;
            Images images = Build(refs, pc);
            string file = NewFile("crm-print");
            BatchRun shipped = RunBatch(refs, images, Variant.Shipped, file, 3, SpawnHandlers, edit: true);
            Assert.Single(shipped.Prints.Distinct());   // the three databases have the same final rows
            var others = new List<Tuple<string, BatchRun>>
            {
                Tuple.Create("batch off, index off", RunBatch(refs, images, Variant.Off, file, 3, SpawnHandlers)),
                Tuple.Create("batch off, index on", RunBatch(refs, images, Variant.Off, file, 3, SpawnHandlers, indexed: true)),
                Tuple.Create("batch on, index off", RunBatch(refs, images, Variant.On, file, 3, SpawnHandlers)),
                Tuple.Create("batch on, index on", RunBatch(refs, images, Variant.On, file, 3, SpawnHandlers, indexed: true)),
                Tuple.Create("no server", RunBatch(refs, images, Variant.NoServer, file, 3, SpawnHandlers)),
            };
            foreach (var other in others)
            {
                AssertSame(shipped, other.Item2, other.Item1);
                Assert.Equal(shipped.Prints, other.Item2.Prints);
                if (other.Item2.Variant == Variant.NoServer) continue;
                // The hook's own lines: one per database, after its handlers, with the same value.
                List<string> printLines = other.Item2.Lines.Where(l => l.Contains(": CRM fingerprint ")).ToList();
                foreach (string l in printLines) output.WriteLine(other.Item1 + ": " + l);
                Assert.Equal(3, printLines.Count);
                Assert.All(printLines, l => Assert.Contains(": CRM fingerprint " + shipped.Prints[0] + " after its load (a new per-user database outside a bot room, " +
                                                            "before the first one: the player's at the start; 3 CRM tables of 2, 7 rows, 19 cells hashed, 1 named table missing; ", l));
            }
            // Another final changer (B: one value differs), and one changed cell: other fingerprints.
            Func<Engine, Dictionary<string, object>, List<string>, List<object>> endsWithB = (e, c, seen) =>
                new List<object> { e.Look("h1", c["E"]), e.Look("h2", c["A"]), e.Look("h3", c["B"]) };
            BatchRun b = RunBatch(refs, images, Variant.On, file, 1, endsWithB, indexed: true);
            Assert.NotEqual(shipped.Prints[0], b.Prints[0]);
            Assert.All(shipped.Edited, x => Assert.NotEqual(shipped.Prints[0], x));
        }

        // ------------------------------------------------------------------------------------------------ the indexed lookup

        private static readonly object[] KeyPool = { "a", "b", "", "1", "2", "1.5", "True", "zz", 1L, 2L, 1.5, 2.0, true, "A" };
        private static readonly string[] RefPool = { "a", "b", "", "1", "2", "1.5", "True", "zz", "A", "missing", "2.0" };
        private static readonly string[] CellPool = { "\"+5\"", "\"-2\"", "\"*3\"", "\"7\"", "\"text\"", "4", "\"x1\"" };
        private static readonly string[] FieldNames = { "Id", "Num", "Val", "Name", "Other" };

        /// <summary>One generated table and its changer, as JSON-ish parts the engine's types are built from (deterministic per seed).</summary>
        private sealed class Case
        {
            public string[] Fields;
            public List<object[]> Rows = new List<object[]>();   // cells: string, long, double, bool, null, or Jarr (a JSON array)
            public string ChangerJson;
        }

        private static readonly object Jarr = new object();

        private static Case Generate(int seed)
        {
            var r = new Random(seed);
            var c = new Case();
            int extra = r.Next(3);
            c.Fields = FieldNames.Take(3 + extra).ToArray();
            if (r.Next(10) == 0) c.Fields = c.Fields.Concat(new[] { "Id" }).ToArray();   // a duplicated field name: the first one counts
            int rows = r.Next(0, 30);
            bool nulls = r.Next(6) == 0, shortRow = r.Next(12) == 0, jarr = r.Next(8) == 0;
            for (int i = 0; i < rows; i++)
            {
                var row = new object[c.Fields.Length];
                for (int f = 0; f < row.Length; f++) row[f] = KeyPool[r.Next(KeyPool.Length)];
                if (nulls && r.Next(5) == 0) row[r.Next(row.Length)] = null;
                if (jarr && r.Next(6) == 0) row[0] = Jarr;
                if (shortRow && i == rows / 2) row = row.Take(1).ToArray();
                c.Rows.Add(row);
            }
            var sb = new StringBuilder("{ \"T\": {");
            int changers = r.Next(1, 5);
            var used = new HashSet<string>();
            for (int k = 0; k < changers; k++)
            {
                string index = r.Next(8) == 0 ? "Missing" : c.Fields[r.Next(c.Fields.Length)];
                string write = r.Next(10) == 0 ? "Missing" : c.Fields[r.Next(c.Fields.Length)];
                if (r.Next(4) == 0) write = index;                                 // a changer that writes into its own index column
                string name = index + "@" + write;
                if (!used.Add(name)) continue;
                if (used.Count > 1) sb.Append(',');
                sb.Append('"').Append(name).Append("\": {");
                int cells = r.Next(1, 9);
                var refs = new HashSet<string>();
                for (int n = 0; n < cells; n++)
                {
                    string key = RefPool[r.Next(RefPool.Length)];
                    if (!refs.Add(key)) continue;
                    if (refs.Count > 1) sb.Append(',');
                    sb.Append('"').Append(key).Append("\": ").Append(CellPool[r.Next(CellPool.Length)]);
                }
                sb.Append('}');
            }
            sb.Append("} }");
            c.ChangerJson = sb.ToString();
            return c;
        }

        /// <summary>
        /// Every case applied through <c>Database.Changer</c> (null to the case's changer: the game's in-place <c>OnTableLoaded</c>):
        /// the table's rows afterwards, or the exception's type, per case.
        /// </summary>
        private List<string> RunIndexed(string refs, Images images, Variant variant, bool indexed, IList<Case> cases, out long byIndex, out long walked)
        {
            var results = new List<string>();
            byIndex = walked = -1;
            using (GameContext game = Context(refs, images, variant))
            {
                var e = new Engine(game, variant);
                if (e.Hooks != null) e.Hooks.GetMethod("ConfigureCrmSpeedups").Invoke(null, new object[] { false, indexed });
                Type jarray = game.Get("Newtonsoft.Json").GetType("Newtonsoft.Json.Linq.JArray", true);
                foreach (Case c in cases)
                {
                    object database = RuntimeHelpers.GetUninitializedObject(e.Database);
                    var tables = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), e.Table));
                    e.Tables.SetValue(database, tables);
                    e.Database.GetField("file", All).SetValue(database, "Design/MCVS_Generated.xlsx");
                    object table = Activator.CreateInstance(e.Table);
                    e.Table.GetField("Fields").SetValue(table, (string[])c.Fields.Clone());
                    e.Table.GetField("Rows").SetValue(table, c.Rows.Select(row => row.Select(x => ReferenceEquals(x, Jarr) ? Activator.CreateInstance(jarray) : x).ToArray()).ToArray());
                    tables["T"] = table;
                    string outcome;
                    try
                    {
                        e.Changer.SetValue(database, e.NewChangerOf(c.ChangerJson));
                        outcome = "ok";
                    }
                    catch (TargetInvocationException ex)
                    {
                        outcome = ex.InnerException.GetType().Name;
                    }
                    results.Add(outcome + "\n" + RealHitchPatchTests.Snapshot(tables, e.Table).Replace("JArray:", "JArray "));
                }
                if (e.Hooks != null)
                {
                    byIndex = (long)e.Hooks.GetProperty("CrmIndexLookupCount").GetValue(null);
                    walked = (long)e.Hooks.GetProperty("CrmRowsWalkedCount").GetValue(null);
                }
            }
            return results;
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheIndexedLookupGivesTheShippedRowsOnGeneratedTables(bool pc)
        {
            string refs = Folder(pc);
            if (refs == null) return;
            Images images = Build(refs, pc);
            var cases = Enumerable.Range(1, 400).Select(Generate).ToList();
            List<string> shipped = RunIndexed(refs, images, Variant.Shipped, false, cases, out _, out _);
            List<string> on = RunIndexed(refs, images, Variant.On, true, cases, out long byIndex, out long walkedOn);
            List<string> off = RunIndexed(refs, images, Variant.Off, false, cases, out long byIndexOff, out long walkedOff);
            List<string> latched = RunIndexed(refs, images, Variant.NoServer, true, cases, out _, out _);
            for (int i = 0; i < cases.Count; i++)
            {
                Assert.True(shipped[i] == on[i], "case " + (i + 1) + " " + cases[i].ChangerJson + ":\n" + shipped[i] + "\nvs (indexed)\n" + on[i]);
                Assert.True(shipped[i] == off[i], "case " + (i + 1) + " (switch off)");
                Assert.True(shipped[i] == latched[i], "case " + (i + 1) + " (no server)");
            }
            int failures = shipped.Count(s => !s.StartsWith("ok\n", StringComparison.Ordinal));
            output.WriteLine("cases " + cases.Count + ", the game threw in " + failures + "; cells by index " + byIndex + ", rows walked on " + walkedOn +
                             ", off " + walkedOff);
            Assert.InRange(failures, 1, cases.Count / 2);   // the null and short rows make the game's scan throw in some
            Assert.True(byIndex > 100, "the map answered " + byIndex + " cells");
            Assert.Equal(0, byIndexOff);
            Assert.True(walkedOff > 0);
        }

        [Fact]
        public void TheBuild39IlIsTheVerifiedChange()
        {
            string refs = Refs();
            if (refs == null) return;
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, Server(), null, new CrmTablesPatch());
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(patched["Gameloft.Engine.dll"])))
            {
                TypeDefinition database = module.GetType(CrmTablesPatch.TypeName);
                TypeDefinition helper = module.GetType("Gameloft.Engine.McvsCrmTables");
                // The setter: the batch's branch first, then build 30's "same cells" prefix, then the game's code.
                var setter = database.Methods.Single(m => m.Name == "set_Changer").Body.Instructions;
                Assert.Equal("mcvsBatch", ((FieldReference)setter[1].Operand).Name);
                Assert.Contains(setter, i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "SideEffects");
                Assert.Contains(setter, i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "Same");
                Assert.Contains(setter, i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "Load");
                // GetDatabase: the Invoke is RaiseLoaded, after new DatabaseLoadedArgs; nothing else changed.
                var get = module.GetType(CrmTablesPatch.PerUserType).Methods.Single(m => m.Name == "GetDatabase" && m.Parameters.Count == 3).Body.Instructions;
                Instruction raise = get.Single(i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "RaiseLoaded");
                Assert.Equal(OpCodes.Newobj, raise.Previous.OpCode);
                Assert.DoesNotContain(get, i => i.Operand is MethodReference m && m.Name == "Invoke");
                // OnTableLoaded: ApplyBegin, the apply, ApplyEnd.
                var loaded = database.Methods.Single(m => m.Name == "OnTableLoaded").Body.Instructions;
                Instruction apply = loaded.Single(i => i.Operand is MethodReference m && m.Name == "ApplyCRMTableChanges");
                Assert.Equal("ApplyEnd", ((MethodReference)apply.Next.Operand).Name);
                Assert.Equal("ApplyBegin", ((MethodReference)apply.Previous.Previous.Previous.Previous.Operand).Name);
                // Table.ApplyCRMTableChanges: TableApplyBegin first; "ldloc fieldIndex; call RowFor" in place of the lookup.
                var table = database.NestedTypes.Single(t => t.Name == "Table").Methods.Single(m => m.Name == "ApplyCRMTableChanges").Body.Instructions;
                Assert.Equal("TableApplyBegin", ((MethodReference)table[0].Operand).Name);
                Instruction rowFor = table.Single(i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "RowFor");
                Assert.True(rowFor.Previous.OpCode == OpCodes.Ldloc || rowFor.Previous.OpCode == OpCodes.Ldloc_2);
                Assert.DoesNotContain(table, i => i.Operand is MethodReference m && m.Name == "GetRowByFieldValue");
                // The helper's RowFor falls back to the game's GetRowByFieldValue<string>; every hook goes through the latch.
                Assert.Contains(helper.Methods.Single(m => m.Name == "RowFor").Body.Instructions, i => i.Operand is GenericInstanceMethod g && g.Name == "GetRowByFieldValue");
                // Build 40: RaiseLoaded ends both its paths with "ldloc.0; call Loaded; ret" (the database's final rows, its CRM fingerprint).
                var raiseIl = helper.Methods.Single(m => m.Name == "RaiseLoaded").Body.Instructions;
                List<Instruction> loadedCalls = raiseIl.Where(i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "Loaded").ToList();
                Assert.Equal(2, loadedCalls.Count);
                Assert.All(loadedCalls, i => Assert.True(i.Previous.OpCode == OpCodes.Ldloc_0 && i.Next.OpCode == OpCodes.Ret));
                Assert.Equal(2, raiseIl.Count(i => i.OpCode == OpCodes.Ret));
                Assert.Equal("Loaded", ((MethodReference)raiseIl.Last(i => i.Operand is MethodReference m && m.Name == "Invoke").Next.Next.Operand).Name);
                foreach (string name in new[] { "BatchBegin", "BatchEnd", "ApplyBegin", "ApplyEnd", "TableApplyBegin", "Scanned", "RowFor", "Loaded" })
                    Assert.Contains(helper.Methods.Single(m => m.Name == name).Body.Instructions, i => i.OpCode == OpCodes.Stsfld && ((FieldReference)i.Operand).Name == "hooksMissing");
                Assert.Contains(database.Methods.Single(m => m.Name == "McvsFlushBatch").Body.Instructions, i => i.Operand is MethodReference m && m.Name == "OnTableLoaded");
            }
        }

        [Fact]
        public void IlVerifyAcceptsTheBuild39Methods()
        {
            string refs = Refs();
            if (refs == null) return;
            RealAdminPagePatchTests.AssertIlVerifyClean(output, refs, "Gameloft.Engine.dll", new IlPatch[] { new CrmTablesPatch() },
                new[] { @"\]Gameloft\.Engine\.Database\.OnTableLoaded$", @"\]Gameloft\.Engine\.PerUserDatabase\.GetDatabase$", @"ApplyCRMTableChanges$" }, 6,
                "Database::OnTableLoaded", "Database::McvsFlushBatch", "PerUserDatabase::GetDatabase", "Table::ApplyCRMTableChanges", "McvsCrmTables::");
        }
    }
}
