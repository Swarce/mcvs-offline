using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'crmtables' patch of Gameloft.Engine.dll (build 30; the owner's S22 log: the game thread stopped at every match
    /// start and on every return to the menu while it re-read the game's own design databases).
    /// <para>
    /// <c>Database.Changer</c>'s setter is
    /// <code>
    /// if (changer == value) return;
    /// bool first = changer == null &amp;&amp; value != null;
    /// bool reload = (changer?.TableChangers.Count ?? 0) &gt; 0 || (value?.TableChangers.Count ?? 0) &gt; 0;
    /// changer = value;
    /// if (reload) { if (first) OnTableLoaded(null); else Load(File); }
    /// </code>
    /// and every CRM refresh hands it a NEW <c>CRMDatabaseChanger</c> (<c>CRMComponent.GetChanger</c>), so the reference test
    /// never holds: whenever a database has CRM cells, each refresh reads its whole file again (<c>Load</c>: AssetStream,
    /// <c>Json.LoadObject</c>, <c>Populate</c>, string interning; MCVS_Meta.xlsx is 1.6 MB, 34 MB of garbage per load) and applies
    /// the cells to the fresh rows (<c>OnTableLoaded</c> → <c>ApplyCRMTableChanges</c>, then <c>TablesLoaded</c>). Our CRM
    /// document always carries MCVS_Meta cells, so the GS creation (<c>GameplayCRMComponent.InitGameplayCrmSettingsAsync</c>), the
    /// client's handshake reply (<c>OnClientConnected</c>) and the TS's refresh after the results screen reloaded it every time.
    /// </para>
    /// <para>
    /// The change, before the setter's first instruction:
    /// <code>
    /// if (McvsCrmTables.Same(this, changer, value)) { changer = value; TablesLoaded?.Invoke(this, EventArgs.Empty); return; }
    /// </code>
    /// <c>McvsOffline.GameDataHooks.SameCrmChanges</c> answers true only for two distinct changers that both have table changers
    /// and hold the same cells in the same order (table name; field and index field; cell key, operator and value), with a file
    /// set on the database. The tables then already are the file's rows plus exactly these cells (the previous assignment loaded
    /// or applied them, and the cells of a changer are a function of its contents: ADD and MUL included, applied once), so the
    /// reload would give the same rows; what it ends with, <c>TablesLoaded</c>, still runs, so the typed tables
    /// (<c>TableLoader</c>) and the game's listeners rebuild as before. In every other case (and without McvsOffline.Server.dll:
    /// a <c>hooksMissing</c> latch, one exception) the game's setter runs unchanged.
    /// </para>
    /// <para>
    /// Build 31 (the owner's build-30 log: during agent selection MCVS_Meta.xlsx was parsed three times for every bot the GS
    /// adds, about every 5 s: the new per-user database of the bot, then the client's per-player cells, then the GS cells
    /// again, because in our single process all three Worlds' <c>PerUserDatabase.DatabaseLoaded</c> handlers run on it), the
    /// private <c>Database.Load(string path)</c> becomes
    /// <code>
    /// if (McvsCrmTables.Restore(this, path)) { OnTableLoaded(null); return; }
    /// foreach (...) { ...the game's parse... }
    /// McvsCrmTables.Parsed(this, path);
    /// OnTableLoaded(null);
    /// </code>
    /// <c>GameDataHooks.DatabaseFileParsed</c> keeps a copy of a file's freshly parsed rows (before any CRM cell) the second
    /// time a new database parses it; from then on <c>GameDataHooks.RestoreDatabaseFile</c> gives every <c>Load</c> of that
    /// file new copies of those arrays (the same interned strings and boxed values the parse gives) instead of reading and
    /// parsing it, and the game's own <c>OnTableLoaded</c> applies the CRM cells and raises <c>TablesLoaded</c> as before.
    /// <c>Database.Game_DataChanged</c> (a changed data file, development builds only) first calls
    /// <c>McvsCrmTables.Forget()</c>, so nothing kept outlives its file. Without McvsOffline.Server.dll the same latch makes the
    /// method the game's.
    /// </para>
    /// <para>
    /// Build 39 (a tester's build-38 log: a bot's spawn restores MCVS_Meta 4 times and applies its CRM cells 3 times, because in
    /// our single process the new per-user database's <c>DatabaseLoaded</c> handlers of every World set their changers one after
    /// the other; the applies were timed nowhere): <c>Database.OnTableLoaded</c> times every full CRM apply,
    /// <c>Table.ApplyCRMTableChanges</c> counts its row lookups and, with <c>embedded.crm.indexedApply</c>, answers them from a
    /// map of the index column, and <c>PerUserDatabase.GetDatabase(string, Credential, bool)</c> with
    /// <c>embedded.crm.batchNewDatabase</c> runs a new database's changer handlers as one batch (the last changer applied once);
    /// both settings are off by default (an A/B of the next device logs) and then the game's code runs. See
    /// <see cref="ApplyBuild39"/>. Build 40 (the owner: "On for Android only", after a tester's build-39 A/B on a phone): both are on
    /// by default on Android (the host's default; the IL is the same on both builds), and the helper's <c>RaiseLoaded</c> ends both its
    /// paths with <c>McvsCrmTables.Loaded(database)</c> (<c>GameDataHooks.CrmDatabaseLoaded</c>: the new database's CRM fingerprint,
    /// after the batch's one apply or the game's last reload; no game method changes for it). <c>Database.OnTableLoaded</c>, <c>Table.ApplyCRMTableChanges</c> and
    /// <c>PerUserDatabase.GetDatabase</c> have the same fingerprints on Android 1.17.32 and Steam 1.17.30.
    /// </para>
    /// Every changed method is checked against the IL fingerprint of the verified build first.
    /// </summary>
    public sealed class CrmTablesPatch : IlPatch
    {
        public const string TypeName = "Gameloft.Engine.Database";
        public const string ChangerType = "Gameloft.Engine.CRMDatabaseChanger";
        public const string HelperNamespace = "Gameloft.Engine";
        public const string HelperType = "McvsCrmTables";
        public const string HooksType = "McvsOffline.GameDataHooks";
        public const string SetterFingerprint = "6e201fcb907b841d27c1e98433a7410cb712ba5b4ebf5e9ef91ed2166f594b6b";
        public const string PcSetterFingerprint = SetterFingerprint;
        public const string LoadFingerprint = "51d31a01c5e5c1f7c5f14fac8568a431a7ec069289887c796ca58e94b845f7b9";
        public const string PcLoadFingerprint = LoadFingerprint;
        public const string DataChangedFingerprint = "887ba6c2fcf9816a34ff1c275c562c97bcc4493d5000899a661fbbb857a2b007";
        public const string PcDataChangedFingerprint = DataChangedFingerprint;

        // Build 39: the three methods the CRM timing, the batch of a new per-user database and the indexed lookup change.
        public const string PerUserType = "Gameloft.Engine.PerUserDatabase";
        public const string OnTableLoadedFingerprint = "454553878dc2d1c0f52fc6ade983d74ba427c0f8a33d4757ad14aef22f0e2434";
        public const string PcOnTableLoadedFingerprint = OnTableLoadedFingerprint;
        public const string TableApplyFingerprint = "d7c03ced467259991752b4ddb564eaf6224518c3d0291f72b0d4330fd03a5acc";
        public const string PcTableApplyFingerprint = TableApplyFingerprint;
        public const string GetDatabaseFingerprint = "894b8b3dcdcdd2f8aa24ddca106d75c284a4e895b8f3b4bd682439f13413b958";
        public const string PcGetDatabaseFingerprint = GetDatabaseFingerprint;

        /// <summary>
        /// Build 39: a changer with a table whose name contains this ends a batch before it is stored (the PC build's
        /// <c>Database.ApplyCRMTableChanges</c> sets <c>GameApplication.IsDisableGamepadAimAssist</c> from such a table, a side effect
        /// of every apply that the batch must not skip; Android has no such code, the check is the same on both).
        /// </summary>
        public const string AimAssistTableName = "GamepadAimAssist";

        public override string Id => "crmtables";

        public override string AssemblyFile => "Gameloft.Engine.dll";

        public override string Description => "CRM tables: a database that gets the same CRM cells again keeps its tables instead of re-reading its file, a file read before is restored from memory instead of parsed again, every CRM apply is timed, two settings (on by default on Android since build 40, off on PC) apply a new per-user database's CRM cells once and find their rows through an index, and a new per-user database's CRM tables get a fingerprint after its load (Database.Changer, Database.Load, Database.OnTableLoaded, Table.ApplyCRMTableChanges, PerUserDatabase.GetDatabase; Gameloft.Engine.dll)";

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string fingerprint = ForBuild(context, SetterFingerprint, PcSetterFingerprint);
            TypeDefinition database = RequireType(module, TypeName);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Gameloft.Engine.dll is already patched: run the patcher on your original game files");
            MethodDefinition setter = RequireMethod(database, "set_Changer",
                m => !m.IsStatic && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == ChangerType &&
                     m.ReturnType.MetadataType == MetadataType.Void,
                "instance void set_Changer(CRMDatabaseChanger)");
            RequireFingerprint(setter, fingerprint, "Database.set_Changer");
            MethodDefinition load = RequireMethod(database, "Load",
                m => !m.IsStatic && m.IsPrivate && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.MetadataType == MetadataType.String &&
                     m.ReturnType.MetadataType == MetadataType.Void,
                "private instance void Load(string)");
            RequireFingerprint(load, ForBuild(context, LoadFingerprint, PcLoadFingerprint), "Database.Load");
            MethodDefinition dataChanged = RequireMethod(database, "Game_DataChanged",
                m => !m.IsStatic && m.Parameters.Count == 2 && m.ReturnType.MetadataType == MetadataType.Void,
                "instance void Game_DataChanged(object, DataChangedEventArgs)");
            RequireFingerprint(dataChanged, ForBuild(context, DataChangedFingerprint, PcDataChangedFingerprint), "Database.Game_DataChanged");
            MethodDefinition onTableLoaded = RequireMethod(database, "OnTableLoaded",
                m => !m.IsStatic && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "System.EventArgs" &&
                     m.ReturnType.MetadataType == MetadataType.Void,
                "instance void OnTableLoaded(EventArgs)");
            // Load ends with "ldarg.0; ldnull; call OnTableLoaded; ret", the target of the foreach's leave and the end of its finally.
            var loadCode = load.Body.Instructions;
            Instruction tail = loadCode[loadCode.Count - 4];
            if (tail.OpCode != OpCodes.Ldarg_0 || loadCode[loadCode.Count - 3].OpCode != OpCodes.Ldnull ||
                !(loadCode[loadCode.Count - 2].OpCode == OpCodes.Call && loadCode[loadCode.Count - 2].Operand is MethodReference called &&
                  called.Resolve() == onTableLoaded) ||
                loadCode[loadCode.Count - 1].OpCode != OpCodes.Ret || loadCode.Count(i => i.OpCode == OpCodes.Ret) != 1)
                throw new PatchException(load.FullName + " does not end with OnTableLoaded(null):\n" + Dump(load));
            FieldDefinition changer = RequireField(database, "changer", ChangerType);
            FieldDefinition tablesLoaded = RequireField(database, "TablesLoaded", "System.EventHandler");
            if (changer.IsStatic || tablesLoaded.IsStatic) throw new PatchException(TypeName + ": changer/TablesLoaded are static");
            Build39Sites sites = LocateBuild39(module, context, database, setter, onTableLoaded);

            // ---- references
            TypeSystem ts = module.TypeSystem;
            MethodReference hook = ImportServerMethod(module, context, HooksType, "SameCrmChanges", "System.Boolean",
                                                      "System.Object", "System.Object", "System.Object");
            MethodReference restoreHook = ImportServerMethod(module, context, HooksType, "RestoreDatabaseFile", "System.Boolean",
                                                             "System.Object", "System.String");
            MethodReference parsedHook = ImportServerMethod(module, context, HooksType, "DatabaseFileParsed", "System.Void",
                                                            "System.Object", "System.String");
            MethodReference forgetHook = ImportServerMethod(module, context, HooksType, "ForgetDatabaseFiles", "System.Void");
            TypeReference eventArgs = PatchSites.CorlibType(module, "System", "EventArgs");
            TypeReference eventHandler = PatchSites.CorlibType(module, "System", "EventHandler");
            var empty = new FieldReference("Empty", eventArgs, eventArgs);
            if (empty.Resolve() == null) throw new PatchException("the game's mscorlib has no System.EventArgs::Empty");
            FieldReference emptyField = module.ImportReference(empty);
            MethodReference invoke = CorlibMethod(module, eventHandler, "Invoke", true, ts.Void, ts.Object, eventArgs);

            // ---- the helper type
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            helper.Fields.Add(hooksMissing);
            MethodDefinition forward = PatchSites.Forwarder(helper, "Forward", ts.Boolean, hook, ts.Object, ts.Object, ts.Object);

            // internal static bool Same(object database, object current, object incoming)
            // {
            //     bool r = false;
            //     if (!hooksMissing) { try { r = Forward(database, current, incoming); } catch { hooksMissing = true; } }
            //     return r;
            // }
            var same = new MethodDefinition("Same", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Boolean);
            same.Parameters.Add(new ParameterDefinition("database", ParameterAttributes.None, ts.Object));
            same.Parameters.Add(new ParameterDefinition("current", ParameterAttributes.None, ts.Object));
            same.Parameters.Add(new ParameterDefinition("incoming", ParameterAttributes.None, ts.Object));
            var r = new VariableDefinition(ts.Boolean);
            same.Body.Variables.Add(r);
            same.Body.InitLocals = true;
            {
                ILProcessor il = same.Body.GetILProcessor();
                Instruction result = il.Create(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Ldsfld, hooksMissing);
                il.Emit(OpCodes.Brtrue_S, result);
                Instruction tryStart = il.Create(OpCodes.Ldarg_0);
                il.Append(tryStart);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Ldarg_2);
                il.Emit(OpCodes.Call, forward);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Leave_S, result);
                Instruction handler = il.Create(OpCodes.Pop);
                il.Append(handler);
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Stsfld, hooksMissing);
                il.Emit(OpCodes.Leave_S, result);
                il.Append(result);
                il.Emit(OpCodes.Ret);
                same.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
                {
                    TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = result, CatchType = ts.Object,
                });
            }
            helper.Methods.Add(same);

            // internal static bool Restore(object database, string path), Parsed(object, string), Forget(): the same latch.
            MethodDefinition restore = Latched(helper, hooksMissing, "Restore", ts.Boolean,
                PatchSites.Forwarder(helper, "ForwardRestore", ts.Boolean, restoreHook, ts.Object, ts.String), ts.Object, ts.String);
            MethodDefinition parsed = Latched(helper, hooksMissing, "Parsed", ts.Void,
                PatchSites.Forwarder(helper, "ForwardParsed", ts.Void, parsedHook, ts.Object, ts.String), ts.Object, ts.String);
            MethodDefinition forget = Latched(helper, hooksMissing, "Forget", ts.Void,
                PatchSites.Forwarder(helper, "ForwardForget", ts.Void, forgetHook));

            // ---- change: the same cells keep the tables
            {
                MethodBody body = setter.Body;
                ILProcessor il = body.GetILProcessor();
                Instruction first = body.Instructions[0];
                Instruction popRet = il.Create(OpCodes.Pop);
                var added = new[]
                {
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Ldfld, changer),
                    il.Create(OpCodes.Ldarg_1),
                    il.Create(OpCodes.Call, same),
                    il.Create(OpCodes.Brfalse, first),
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Ldarg_1),
                    il.Create(OpCodes.Stfld, changer),
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Ldfld, tablesLoaded),
                    il.Create(OpCodes.Dup),
                    il.Create(OpCodes.Brfalse, popRet),
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Ldsfld, emptyField),
                    il.Create(OpCodes.Callvirt, invoke),
                    il.Create(OpCodes.Ret),
                    popRet,
                    il.Create(OpCodes.Ret),
                };
                foreach (Instruction i in added) il.InsertBefore(first, i);
                PatchSites.FixShortBranches(setter);
            }
            context.Notes.Add(setter.FullName + ": a changer with the same CRM cells as the current one is stored and TablesLoaded raised, " +
                              "without Load(File) (the file was re-read and re-parsed for every CRM refresh before)");

            // ---- change: a file parsed before is restored from memory
            {
                MethodBody body = load.Body;
                ILProcessor il = body.GetILProcessor();
                Instruction first = body.Instructions[0];
                var prefix = new[]
                {
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Ldarg_1),
                    il.Create(OpCodes.Call, restore),
                    il.Create(OpCodes.Brfalse, first),
                    il.Create(OpCodes.Ldarg_0),
                    il.Create(OpCodes.Ldnull),
                    il.Create(OpCodes.Call, module.ImportReference(onTableLoaded)),
                    il.Create(OpCodes.Ret),
                };
                foreach (Instruction i in prefix) il.InsertBefore(first, i);
                InsertAtRegionEnd(load, tail, new[] { il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldarg_1), il.Create(OpCodes.Call, parsed) });
            }
            {
                MethodBody body = dataChanged.Body;
                ILProcessor il = body.GetILProcessor();
                il.InsertBefore(body.Instructions[0], il.Create(OpCodes.Call, forget));
                PatchSites.FixShortBranches(dataChanged);
            }
            context.Notes.Add(load.FullName + ": a file whose freshly parsed rows are kept (from its second parse by a new database) is " +
                              "restored from memory, then OnTableLoaded(null) as after the parse (every reload, and every new per-user " +
                              "database of a bot, read and parsed the file before); " + dataChanged.Name + " forgets the kept rows");
            ApplyBuild39(module, context, helper, hooksMissing, database, setter, changer, onTableLoaded, sites);
        }

        // ------------------------------------------------------------------------------------------------ build 39

        /// <summary>The build-39 sites, found and checked before anything changes.</summary>
        private sealed class Build39Sites
        {
            public MethodDefinition GetDatabase, TableApply;
            public TypeDefinition Table, ChangerTableType;
            public FieldDefinition Fields, Rows;
            public Instruction Invoke;                 // GetDatabase: callvirt Action<DatabaseLoadedArgs>::Invoke(!0)
            public MethodReference GetArgsDatabase;    // DatabaseLoadedArgs::get_Database()
            public Instruction ApplyCall;              // OnTableLoaded: call Database::ApplyCRMTableChanges(CRMDatabaseChanger)
            public Instruction ApplyFirst;             // its "ldarg.0" (the first of "ldarg.0; ldarg.0; call get_Changer")
            public Instruction Lookup;                 // Table.ApplyCRMTableChanges: call GetRowByFieldValue<string>(string, !!0)
            public VariableDefinition FieldIndex;      // the local GetFieldIndex(FieldToChange) is stored in
            public MethodReference GetTableChangers, TableChangersCount, GetTableName, GetChanger;
        }

        /// <summary>
        /// Build 39: finds and checks <c>PerUserDatabase.GetDatabase(string, Credential, bool)</c>'s raise of <c>DatabaseLoaded</c> (the
        /// new-database branch), <c>Database.OnTableLoaded</c>'s full CRM apply and <c>Table.ApplyCRMTableChanges</c>'s row lookup
        /// (fingerprints of both builds, the sites by operand and in order).
        /// </summary>
        private Build39Sites LocateBuild39(ModuleDefinition module, PatchContext context, TypeDefinition database, MethodDefinition setter,
                                           MethodDefinition onTableLoaded)
        {
            var sites = new Build39Sites();
            RequireFingerprint(onTableLoaded, ForBuild(context, OnTableLoadedFingerprint, PcOnTableLoadedFingerprint), "Database.OnTableLoaded");
            sites.Table = database.NestedTypes.SingleOrDefault(t => t.Name == "Table");
            if (sites.Table == null) throw new PatchException(TypeName + ": nested type Table not found");
            sites.TableApply = RequireMethod(sites.Table, "ApplyCRMTableChanges",
                m => !m.IsStatic && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "Gameloft.Engine.CRMTableChanger" &&
                     m.ReturnType.MetadataType == MetadataType.Void,
                "instance void ApplyCRMTableChanges(CRMTableChanger)");
            RequireFingerprint(sites.TableApply, ForBuild(context, TableApplyFingerprint, PcTableApplyFingerprint), "Database.Table.ApplyCRMTableChanges");
            sites.Fields = RequireField(sites.Table, "Fields", "System.String[]");
            sites.Rows = RequireField(sites.Table, "Rows", "System.Object[][]");
            if (sites.Fields.IsStatic || sites.Rows.IsStatic || !sites.Fields.IsPublic || !sites.Rows.IsPublic)
                throw new PatchException(sites.Table.FullName + ": Fields/Rows are not public instance fields");
            TypeDefinition perUser = RequireType(module, PerUserType);
            sites.GetDatabase = RequireMethod(perUser, "GetDatabase",
                m => m.IsStatic && m.Parameters.Count == 3 && m.Parameters[0].ParameterType.MetadataType == MetadataType.String &&
                     m.Parameters[1].ParameterType.FullName == "Gameloft.OnlinePlatform.Credential" &&
                     m.Parameters[2].ParameterType.MetadataType == MetadataType.Boolean && m.ReturnType.FullName == TypeName,
                "static Database GetDatabase(string, Credential, bool)");
            RequireFingerprint(sites.GetDatabase, ForBuild(context, GetDatabaseFingerprint, PcGetDatabaseFingerprint), "PerUserDatabase.GetDatabase");

            // GetDatabase: "DatabaseLoaded?.Invoke(new DatabaseLoadedArgs(database, credential))", once, after "databases[key] = database".
            var gc = sites.GetDatabase.Body.Instructions;
            var invokes = gc.Where(i => i.OpCode == OpCodes.Callvirt && i.Operand is MethodReference m && m.Name == "Invoke" &&
                                        m.DeclaringType is GenericInstanceType g && g.ElementType.FullName == "System.Action`1" &&
                                        g.GenericArguments.Count == 1 && g.GenericArguments[0].FullName == PerUserType + "/DatabaseLoadedArgs").ToList();
            if (invokes.Count != 1) throw new PatchException(sites.GetDatabase.FullName + ": expected one DatabaseLoaded.Invoke, found " + invokes.Count + ":\n" + Dump(sites.GetDatabase));
            sites.Invoke = invokes[0];
            Instruction argsNew = sites.Invoke.Previous;
            if (argsNew == null || argsNew.OpCode != OpCodes.Newobj || !(argsNew.Operand is MethodReference ctor) ||
                ctor.DeclaringType.FullName != PerUserType + "/DatabaseLoadedArgs" || ctor.Parameters.Count != 2)
                throw new PatchException(sites.GetDatabase.FullName + ": the Invoke is not fed by new DatabaseLoadedArgs(database, credential):\n" + Dump(sites.GetDatabase));
            int setItem = gc.ToList().FindIndex(i => i.OpCode == OpCodes.Callvirt && i.Operand is MethodReference m && m.Name == "set_Item");
            int newDatabase = gc.ToList().FindIndex(i => i.OpCode == OpCodes.Newobj && i.Operand is MethodReference m && m.DeclaringType.FullName == TypeName);
            if (newDatabase < 0 || setItem < newDatabase || gc.IndexOf(sites.Invoke) < setItem)
                throw new PatchException(sites.GetDatabase.FullName + ": new Database(), databases[key] = ... and the Invoke are not in this order:\n" + Dump(sites.GetDatabase));
            TypeDefinition args = ctor.DeclaringType.Resolve();
            MethodDefinition getArgsDatabase = args?.Methods.SingleOrDefault(m => m.Name == "get_Database" && !m.IsStatic && m.Parameters.Count == 0 && m.ReturnType.FullName == TypeName);
            if (getArgsDatabase == null) throw new PatchException(PerUserType + "/DatabaseLoadedArgs has no Database getter");
            sites.GetArgsDatabase = module.ImportReference(getArgsDatabase);

            // OnTableLoaded: "if (Changer != null) ApplyCRMTableChanges(Changer);" once, as "ldarg.0; ldarg.0; call get_Changer; call Apply".
            var oc = onTableLoaded.Body.Instructions;
            var applies = oc.Where(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.Name == "ApplyCRMTableChanges" &&
                                        m.DeclaringType.FullName == TypeName && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == ChangerType).ToList();
            if (applies.Count != 1) throw new PatchException(onTableLoaded.FullName + ": expected one ApplyCRMTableChanges(Changer), found " + applies.Count);
            sites.ApplyCall = applies[0];
            Instruction getChanger = sites.ApplyCall.Previous;
            Instruction second = getChanger?.Previous, first = second?.Previous;
            if (getChanger == null || getChanger.OpCode != OpCodes.Call || !(getChanger.Operand is MethodReference gcm) || gcm.Name != "get_Changer" ||
                second.OpCode != OpCodes.Ldarg_0 || first == null || first.OpCode != OpCodes.Ldarg_0 || sites.ApplyCall.Next == null)
                throw new PatchException(onTableLoaded.FullName + ": the apply is not \"ldarg.0; ldarg.0; call get_Changer; call ApplyCRMTableChanges\":\n" + Dump(onTableLoaded));
            if (onTableLoaded.Body.Instructions.Any(i => i.Operand == first || i.Operand == second || i.Operand == getChanger || i.Operand == sites.ApplyCall))
                throw new PatchException(onTableLoaded.FullName + ": a branch targets the apply's instructions");
            sites.ApplyFirst = first;
            sites.GetChanger = (MethodReference)getChanger.Operand;

            // Table.ApplyCRMTableChanges: "int fieldIndex = GetFieldIndex(FieldToChange.Replace('#', '.'))" once, then the row lookup
            // "GetRowByFieldValue(fieldChanger.IndexField, tableCell.CellRefValue)" once.
            var tc = sites.TableApply.Body.Instructions;
            var fieldIndexCalls = tc.Where(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.Name == "GetFieldIndex" &&
                                                m.DeclaringType.FullName == sites.Table.FullName).ToList();
            var lookups = tc.Where(i => i.OpCode == OpCodes.Call && i.Operand is GenericInstanceMethod m && m.Name == "GetRowByFieldValue" &&
                                        m.DeclaringType.FullName == sites.Table.FullName && m.GenericArguments.Count == 1 &&
                                        m.GenericArguments[0].MetadataType == MetadataType.String && m.Parameters.Count == 2 &&
                                        m.Parameters[0].ParameterType.MetadataType == MetadataType.String).ToList();
            if (fieldIndexCalls.Count != 1 || lookups.Count != 1)
                throw new PatchException(sites.TableApply.FullName + ": expected one GetFieldIndex and one GetRowByFieldValue<string>(string, string), found " +
                                         fieldIndexCalls.Count + " and " + lookups.Count + ":\n" + Dump(sites.TableApply));
            sites.Lookup = lookups[0];
            if (tc.IndexOf(fieldIndexCalls[0]) > tc.IndexOf(sites.Lookup))
                throw new PatchException(sites.TableApply.FullName + ": the row lookup comes before GetFieldIndex");
            sites.FieldIndex = StoredLocal(fieldIndexCalls[0].Next, sites.TableApply.Body);
            if (sites.FieldIndex == null || sites.FieldIndex.VariableType.MetadataType != MetadataType.Int32)
                throw new PatchException(sites.TableApply.FullName + ": GetFieldIndex's result is not stored in an int local");
            Instruction cellRef = sites.Lookup.Previous, cellLocal = cellRef?.Previous, indexField = cellLocal?.Previous, changerLocal = indexField?.Previous,
                        self = changerLocal?.Previous;
            if (!(cellRef != null && IsCall(cellRef, "Gameloft.Engine.CRMTableCell", "get_CellRefValue") && IsLdloc(cellLocal) &&
                  IsCall(indexField, "Gameloft.Engine.CRMTableFieldChanger", "get_IndexField") && IsLdloc(changerLocal) && self != null && self.OpCode == OpCodes.Ldarg_0))
                throw new PatchException(sites.TableApply.FullName + ": the lookup is not GetRowByFieldValue(fieldChanger.IndexField, tableCell.CellRefValue):\n" + Dump(sites.TableApply));
            if (tc.Any(i => i.Operand == sites.Lookup)) throw new PatchException(sites.TableApply.FullName + ": a branch targets the lookup");
            if (sites.TableApply.Body.ExceptionHandlers.Any(h => h.TryStart == tc[0] || h.HandlerStart == tc[0]))
                throw new PatchException(sites.TableApply.FullName + ": its first instruction starts a protected region");

            // The setter's own "changer?.TableChangers.Count" calls (the batch counts the same way).
            var sc = setter.Body.Instructions;
            var getters = sc.Where(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.Name == "get_TableChangers" && m.DeclaringType.FullName == ChangerType).ToList();
            var counts = sc.Where(i => i.OpCode == OpCodes.Callvirt && i.Operand is MethodReference m && m.Name == "get_Count" &&
                                       m.DeclaringType is GenericInstanceType g && g.ElementType.FullName == "System.Collections.Generic.List`1").ToList();
            if (getters.Count != 2 || counts.Count != 2) throw new PatchException(setter.FullName + ": expected two TableChangers.Count reads:\n" + Dump(setter));
            sites.GetTableChangers = (MethodReference)getters[0].Operand;
            sites.TableChangersCount = (MethodReference)counts[0].Operand;
            sites.ChangerTableType = RequireType(module, "Gameloft.Engine.CRMTableChanger");
            MethodDefinition tableName = sites.ChangerTableType.Methods.SingleOrDefault(m => m.Name == "get_TableName" && !m.IsStatic && m.Parameters.Count == 0 &&
                                                                                                m.ReturnType.MetadataType == MetadataType.String);
            if (tableName == null) throw new PatchException("Gameloft.Engine.CRMTableChanger has no TableName getter");
            sites.GetTableName = tableName;
            foreach (string name in new[] { "mcvsBatch", "mcvsBatchReload", "mcvsBatchStopped", "mcvsBatchSets", "McvsFlushBatch" })
            {
                if (database.Fields.Any(f => f.Name == name) || database.Methods.Any(m => m.Name == name))
                    throw new PatchException("Gameloft.Engine.dll is already patched: run the patcher on your original game files");
            }
            return sites;
        }

        private static bool IsLdloc(Instruction i)
        {
            if (i == null) return false;
            switch (i.OpCode.Code)
            {
                case Code.Ldloc: case Code.Ldloc_S: case Code.Ldloc_0: case Code.Ldloc_1: case Code.Ldloc_2: case Code.Ldloc_3: return true;
                default: return false;
            }
        }

        /// <summary>The local a stloc (any form) stores into, or null.</summary>
        private static VariableDefinition StoredLocal(Instruction i, MethodBody body)
        {
            if (i == null) return null;
            switch (i.OpCode.Code)
            {
                case Code.Stloc_0: return body.Variables[0];
                case Code.Stloc_1: return body.Variables[1];
                case Code.Stloc_2: return body.Variables[2];
                case Code.Stloc_3: return body.Variables[3];
                case Code.Stloc: case Code.Stloc_S: return i.Operand as VariableDefinition;
                default: return null;
            }
        }

        /// <summary>
        /// Build 39: the changes. Every hook goes through the helper's <c>hooksMissing</c> latch (a missing server DLL: the game's
        /// code); with both settings off (their default) the game's code runs, timed.
        /// <list type="bullet">
        /// <item><c>Database.OnTableLoaded</c>: <c>McvsCrmTables.ApplyBegin()</c> and <c>ApplyEnd()</c> around its
        /// <c>ApplyCRMTableChanges(Changer)</c> (the full CRM apply, timed and counted).</item>
        /// <item><c>Table.ApplyCRMTableChanges</c>: <c>McvsCrmTables.TableApplyBegin()</c> first; the row lookup becomes
        /// <c>McvsCrmTables.RowFor(this, IndexField, CellRefValue, fieldIndex)</c>: the hook's row (embedded.crm.indexedApply), or the
        /// game's <c>GetRowByFieldValue</c> and the rows it walked counted.</item>
        /// <item><c>PerUserDatabase.GetDatabase(string, Credential, bool)</c>: the new database's <c>DatabaseLoaded?.Invoke(args)</c>
        /// becomes <c>McvsCrmTables.RaiseLoaded(handlers, args)</c>: with the hook's yes (embedded.crm.batchNewDatabase and only the
        /// game's changer handlers) the database's <c>mcvsBatch</c> is set while the handlers run and, in a finally, the last changer
        /// is applied once (<c>Database.McvsFlushBatch</c>: <c>OnTableLoaded(null)</c> when a stored set would have reloaded);
        /// otherwise the game's Invoke. Build 40: either way it then calls <c>McvsCrmTables.Loaded(database)</c> (a handler that threw:
        /// no call).</item>
        /// <item><c>Database.Changer</c>'s setter, first: while <c>mcvsBatch</c> is set, the game's identity test, then store the
        /// changer, count it and note whether the game would have reloaded (<c>changer?.TableChangers.Count &gt; 0 ||
        /// value?.TableChangers.Count &gt; 0</c>), without the reload; a changer with a <c>GamepadAimAssist</c> table first applies what
        /// is pending and ends the batch (the game's setter from then on).</item>
        /// </list>
        /// </summary>
        private void ApplyBuild39(ModuleDefinition module, PatchContext context, TypeDefinition helper, FieldDefinition hooksMissing, TypeDefinition database,
                                  MethodDefinition setter, FieldDefinition changer, MethodDefinition onTableLoaded, Build39Sites sites)
        {
            TypeSystem ts = module.TypeSystem;
            var stringArray = new ArrayType(ts.String);
            var objectArray = new ArrayType(ts.Object);
            var rowsType = new ArrayType(objectArray);
            MethodReference batchBeginHook = ImportServerMethod(module, context, HooksType, "CrmBatchBegin", "System.Boolean", "System.Object", "System.Object");
            MethodReference batchEndHook = ImportServerMethod(module, context, HooksType, "CrmBatchEnd", "System.Void", "System.Object", "System.Int32", "System.Boolean", "System.Boolean");
            MethodReference applyBeginHook = ImportServerMethod(module, context, HooksType, "CrmApplyBegin", "System.Void");
            MethodReference applyEndHook = ImportServerMethod(module, context, HooksType, "CrmApplyEnd", "System.Void");
            MethodReference tableBeginHook = ImportServerMethod(module, context, HooksType, "CrmTableApplyBegin", "System.Void");
            MethodReference rowHook = ImportServerMethod(module, context, HooksType, "CrmRowFor", "System.Int32", "System.String[]", "System.Object[][]",
                                                         "System.String", "System.String", "System.Int32");
            MethodReference scannedHook = ImportServerMethod(module, context, HooksType, "CrmRowScanned", "System.Void", "System.Object[][]", "System.Object[]");
            // Build 40: after a new database's handlers (both paths), for its CRM fingerprint.
            MethodReference loadedHook = ImportServerMethod(module, context, HooksType, "CrmDatabaseLoaded", "System.Void", "System.Object");

            MethodDefinition batchBegin = Latched(helper, hooksMissing, "BatchBegin", ts.Boolean,
                PatchSites.Forwarder(helper, "ForwardBatchBegin", ts.Boolean, batchBeginHook, ts.Object, ts.Object), ts.Object, ts.Object);
            MethodDefinition batchEnd = Latched(helper, hooksMissing, "BatchEnd", ts.Void,
                PatchSites.Forwarder(helper, "ForwardBatchEnd", ts.Void, batchEndHook, ts.Object, ts.Int32, ts.Boolean, ts.Boolean), ts.Object, ts.Int32, ts.Boolean, ts.Boolean);
            MethodDefinition applyBegin = Latched(helper, hooksMissing, "ApplyBegin", ts.Void, PatchSites.Forwarder(helper, "ForwardApplyBegin", ts.Void, applyBeginHook));
            MethodDefinition applyEnd = Latched(helper, hooksMissing, "ApplyEnd", ts.Void, PatchSites.Forwarder(helper, "ForwardApplyEnd", ts.Void, applyEndHook));
            MethodDefinition tableBegin = Latched(helper, hooksMissing, "TableApplyBegin", ts.Void, PatchSites.Forwarder(helper, "ForwardTableApplyBegin", ts.Void, tableBeginHook));
            MethodDefinition scanned = Latched(helper, hooksMissing, "Scanned", ts.Void,
                PatchSites.Forwarder(helper, "ForwardScanned", ts.Void, scannedHook, rowsType, objectArray), rowsType, objectArray);
            MethodDefinition loadedDone = Latched(helper, hooksMissing, "Loaded", ts.Void,
                PatchSites.Forwarder(helper, "ForwardLoaded", ts.Void, loadedHook, ts.Object), ts.Object);
            // [NoInlining] private static int ForwardRow(string[], object[][], string, string, int) => CrmRowFor(...): five arguments (the
            // shared Forwarder takes four).
            var forwardRow = new MethodDefinition("ForwardRow", MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Int32);
            forwardRow.ImplAttributes |= MethodImplAttributes.NoInlining;
            foreach (TypeReference t in new TypeReference[] { stringArray, rowsType, ts.String, ts.String, ts.Int32 })
                forwardRow.Parameters.Add(new ParameterDefinition("a" + forwardRow.Parameters.Count, ParameterAttributes.None, t));
            {
                ILProcessor il = forwardRow.Body.GetILProcessor();
                for (int p = 0; p < 4; p++) il.Append(PatchSites.LoadArgument(p));
                il.Emit(OpCodes.Ldarg_S, forwardRow.Parameters[4]);
                il.Emit(OpCodes.Call, rowHook);
                il.Emit(OpCodes.Ret);
            }
            helper.Methods.Add(forwardRow);

            // ---- Database: the batch's state and its end
            var fBatch = new FieldDefinition("mcvsBatch", FieldAttributes.Assembly, ts.Boolean);
            var fReload = new FieldDefinition("mcvsBatchReload", FieldAttributes.Assembly, ts.Boolean);
            var fStopped = new FieldDefinition("mcvsBatchStopped", FieldAttributes.Assembly, ts.Boolean);
            var fSets = new FieldDefinition("mcvsBatchSets", FieldAttributes.Assembly, ts.Int32);
            database.Fields.Add(fBatch);
            database.Fields.Add(fReload);
            database.Fields.Add(fStopped);
            database.Fields.Add(fSets);

            // internal void McvsFlushBatch() { bool reload = mcvsBatchReload; mcvsBatch = false; mcvsBatchReload = false; if (reload) OnTableLoaded(null); }
            var flush = new MethodDefinition("McvsFlushBatch", MethodAttributes.Assembly | MethodAttributes.HideBySig, ts.Void);
            flush.Body.Variables.Add(new VariableDefinition(ts.Boolean));
            flush.Body.InitLocals = true;
            {
                ILProcessor il = flush.Body.GetILProcessor();
                Instruction ret = il.Create(OpCodes.Ret);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, fReload);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Stfld, fBatch);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Stfld, fReload);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Brfalse, ret);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldnull);
                il.Emit(OpCodes.Call, onTableLoaded);
                il.Append(ret);
            }
            database.Methods.Add(flush);

            // ---- helper: internal static bool SideEffects(CRMDatabaseChanger c): a table named like GamepadAimAssist, a null entry or
            // name, or any exception: true (the batch ends, the game's setter decides).
            MethodDefinition sideEffects = SideEffectsMethod(module, helper, sites);

            // ---- helper: internal static void RaiseLoaded(Action<DatabaseLoadedArgs> handlers, DatabaseLoadedArgs args)
            var invokeRef = (MethodReference)sites.Invoke.Operand;
            var raise = new MethodDefinition("RaiseLoaded", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Void);
            raise.Parameters.Add(new ParameterDefinition("handlers", ParameterAttributes.None, invokeRef.DeclaringType));
            raise.Parameters.Add(new ParameterDefinition("args", ParameterAttributes.None, ((MethodReference)sites.Invoke.Previous.Operand).DeclaringType));
            raise.Body.Variables.Add(new VariableDefinition(database));
            raise.Body.InitLocals = true;
            {
                ILProcessor il = raise.Body.GetILProcessor();
                Instruction plain = il.Create(OpCodes.Ldarg_0);
                // Build 40: both paths end with "ldloc.0; call Loaded; ret" (the database's final rows, for its CRM fingerprint).
                Instruction end = il.Create(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Callvirt, sites.GetArgsDatabase);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Brfalse, plain);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Callvirt, sites.GetChanger);
                il.Emit(OpCodes.Brtrue, plain);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Call, batchBegin);
                il.Emit(OpCodes.Brfalse, plain);
                foreach (var f in new[] { fReload, fStopped })
                {
                    il.Emit(OpCodes.Ldloc_0);
                    il.Emit(OpCodes.Ldc_I4_0);
                    il.Emit(OpCodes.Stfld, f);
                }
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Stfld, fSets);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Stfld, fBatch);
                Instruction tryStart = il.Create(OpCodes.Ldarg_0);
                il.Append(tryStart);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Callvirt, invokeRef);
                il.Emit(OpCodes.Leave, end);
                Instruction finallyStart = il.Create(OpCodes.Ldloc_0);
                il.Append(finallyStart);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldfld, fSets);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldfld, fReload);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldfld, fStopped);
                il.Emit(OpCodes.Call, batchEnd);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Call, flush);
                il.Emit(OpCodes.Endfinally);
                il.Append(end);
                il.Emit(OpCodes.Call, loadedDone);
                il.Emit(OpCodes.Ret);
                il.Append(plain);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Callvirt, invokeRef);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Call, loadedDone);
                il.Emit(OpCodes.Ret);
                raise.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally)
                {
                    TryStart = tryStart, TryEnd = finallyStart, HandlerStart = finallyStart, HandlerEnd = end,
                });
            }
            helper.Methods.Add(raise);

            // ---- helper: internal static object[] RowFor(Table t, string field, string value, int write)
            var rowFor = new MethodDefinition("RowFor", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, objectArray);
            rowFor.Parameters.Add(new ParameterDefinition("table", ParameterAttributes.None, sites.Table));
            rowFor.Parameters.Add(new ParameterDefinition("field", ParameterAttributes.None, ts.String));
            rowFor.Parameters.Add(new ParameterDefinition("value", ParameterAttributes.None, ts.String));
            rowFor.Parameters.Add(new ParameterDefinition("write", ParameterAttributes.None, ts.Int32));
            rowFor.Body.Variables.Add(new VariableDefinition(ts.Int32));
            rowFor.Body.Variables.Add(new VariableDefinition(objectArray));
            rowFor.Body.InitLocals = true;
            {
                ILProcessor il = rowFor.Body.GetILProcessor();
                Instruction after = il.Create(OpCodes.Ldloc_0);
                Instruction notRow = il.Create(OpCodes.Ldloc_0);
                Instruction scan = il.Create(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldc_I4, -2);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Ldsfld, hooksMissing);
                il.Emit(OpCodes.Brtrue, after);
                Instruction tryStart = il.Create(OpCodes.Ldarg_0);
                il.Append(tryStart);
                il.Emit(OpCodes.Ldfld, sites.Fields);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, sites.Rows);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Ldarg_2);
                il.Emit(OpCodes.Ldarg_3);
                il.Emit(OpCodes.Call, forwardRow);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Leave, after);
                Instruction handler = il.Create(OpCodes.Pop);
                il.Append(handler);
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Stsfld, hooksMissing);
                il.Emit(OpCodes.Leave, after);
                il.Append(after);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Blt, notRow);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, sites.Rows);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldelem_Ref);
                il.Emit(OpCodes.Ret);
                il.Append(notRow);
                il.Emit(OpCodes.Ldc_I4_M1);
                il.Emit(OpCodes.Bne_Un, scan);
                il.Emit(OpCodes.Ldnull);
                il.Emit(OpCodes.Ret);
                il.Append(scan);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Ldarg_2);
                il.Emit(OpCodes.Call, (MethodReference)sites.Lookup.Operand);
                il.Emit(OpCodes.Stloc_1);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, sites.Rows);
                il.Emit(OpCodes.Ldloc_1);
                il.Emit(OpCodes.Call, scanned);
                il.Emit(OpCodes.Ldloc_1);
                il.Emit(OpCodes.Ret);
                rowFor.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
                {
                    TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = after, CatchType = ts.Object,
                });
            }
            helper.Methods.Add(rowFor);

            // ---- change: the setter defers while a batch is open (before the build-30 "same cells" prefix)
            {
                MethodBody body = setter.Body;
                ILProcessor il = body.GetILProcessor();
                Instruction game = body.Instructions[0];
                Instruction ret = il.Create(OpCodes.Ret);
                Instruction defer = il.Create(OpCodes.Ldarg_0);
                Instruction noOld = il.Create(OpCodes.Ldarg_1);
                Instruction reload = il.Create(OpCodes.Ldarg_0);
                Instruction store = il.Create(OpCodes.Ldarg_0);
                var added = new List<Instruction>
                {
                    il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, fBatch), il.Create(OpCodes.Brfalse, game),
                    il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, changer), il.Create(OpCodes.Ldarg_1), il.Create(OpCodes.Beq, ret),
                    il.Create(OpCodes.Ldarg_1), il.Create(OpCodes.Brfalse, defer),
                    il.Create(OpCodes.Ldarg_1), il.Create(OpCodes.Call, sideEffects), il.Create(OpCodes.Brfalse, defer),
                    il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldc_I4_1), il.Create(OpCodes.Stfld, fStopped),
                    il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Call, flush), il.Create(OpCodes.Br, game),
                    defer, il.Create(OpCodes.Ldfld, changer), il.Create(OpCodes.Brfalse, noOld),
                    il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, changer), il.Create(OpCodes.Call, sites.GetTableChangers),
                    il.Create(OpCodes.Callvirt, sites.TableChangersCount), il.Create(OpCodes.Brtrue, reload),
                    noOld, il.Create(OpCodes.Brfalse, store),
                    il.Create(OpCodes.Ldarg_1), il.Create(OpCodes.Call, sites.GetTableChangers), il.Create(OpCodes.Callvirt, sites.TableChangersCount),
                    il.Create(OpCodes.Brfalse, store),
                    reload, il.Create(OpCodes.Ldc_I4_1), il.Create(OpCodes.Stfld, fReload),
                    store, il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldfld, fSets), il.Create(OpCodes.Ldc_I4_1), il.Create(OpCodes.Add),
                    il.Create(OpCodes.Stfld, fSets),
                    il.Create(OpCodes.Ldarg_0), il.Create(OpCodes.Ldarg_1), il.Create(OpCodes.Stfld, changer),
                    ret,
                };
                foreach (Instruction i in added) il.InsertBefore(game, i);
                PatchSites.FixShortBranches(setter);
            }

            // ---- change: GetDatabase raises DatabaseLoaded through RaiseLoaded (the same stack: the handlers and the args)
            sites.Invoke.OpCode = OpCodes.Call;
            sites.Invoke.Operand = raise;
            PatchSites.FixShortBranches(sites.GetDatabase);

            // ---- change: OnTableLoaded times its full CRM apply
            {
                ILProcessor il = onTableLoaded.Body.GetILProcessor();
                il.InsertBefore(sites.ApplyFirst, il.Create(OpCodes.Call, applyBegin));
                il.InsertAfter(sites.ApplyCall, il.Create(OpCodes.Call, applyEnd));
                PatchSites.FixShortBranches(onTableLoaded);
            }

            // ---- change: Table.ApplyCRMTableChanges: TableApplyBegin() first, the row lookup through RowFor(this, field, value, fieldIndex)
            {
                MethodDefinition method = sites.TableApply;
                ILProcessor il = method.Body.GetILProcessor();
                il.InsertBefore(method.Body.Instructions[0], il.Create(OpCodes.Call, tableBegin));
                il.InsertBefore(sites.Lookup, il.Create(OpCodes.Ldloc, sites.FieldIndex));
                sites.Lookup.Operand = rowFor;
                PatchSites.FixShortBranches(method);
            }

            context.Notes.Add(setter.FullName + " and " + sites.GetDatabase.FullName + ": with embedded.crm.batchNewDatabase (default true on Android, false on PC) a new " +
                              "per-user database's DatabaseLoaded changer handlers are stored as one batch and the last changer applied once at its end " +
                              "(a reload and a full CRM apply per handler before); off, or any other handler: the game's sequence; after the handlers, in " +
                              "both cases, GameDataHooks.CrmDatabaseLoaded takes the database's CRM fingerprint (build 40)");
            context.Notes.Add(onTableLoaded.FullName + " and " + sites.TableApply.FullName + ": every full CRM apply is timed and its row lookups counted; with " +
                              "embedded.crm.indexedApply (default true on Android, false on PC) a cell's row comes from a map of the index column built once per table apply " +
                              "(the game's scan per cell before); off, or any doubt: the game's GetRowByFieldValue");
        }

        /// <summary>
        /// <c>internal static bool SideEffects(CRMDatabaseChanger c) { try { IList t = c.TableChangers; if (t == null) return true;
        /// for (int i = 0; i &lt; t.Count; i++) { var x = t[i] as CRMTableChanger; if (x == null || x.TableName == null ||
        /// x.TableName.Contains("GamepadAimAssist")) return true; } return false; } catch { return true; } }</c>
        /// </summary>
        private static MethodDefinition SideEffectsMethod(ModuleDefinition module, TypeDefinition helper, Build39Sites sites)
        {
            TypeSystem ts = module.TypeSystem;
            TypeReference ilist = PatchSites.CorlibType(module, "System.Collections", "IList");
            TypeReference icollection = PatchSites.CorlibType(module, "System.Collections", "ICollection");
            MethodReference getItem = CorlibMethod(module, ilist, "get_Item", true, ts.Object, ts.Int32);
            MethodReference getCount = CorlibMethod(module, icollection, "get_Count", true, ts.Int32);
            MethodReference contains = CorlibMethod(module, ts.String, "Contains", true, ts.Boolean, ts.String);
            var method = new MethodDefinition("SideEffects", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Boolean);
            method.Parameters.Add(new ParameterDefinition("changer", ParameterAttributes.None, module.GetType(ChangerType)));
            method.Body.Variables.Add(new VariableDefinition(ilist));                      // 0
            method.Body.Variables.Add(new VariableDefinition(ts.Int32));                   // 1
            method.Body.Variables.Add(new VariableDefinition(sites.ChangerTableType));     // 2
            method.Body.Variables.Add(new VariableDefinition(ts.String));                  // 3
            method.Body.Variables.Add(new VariableDefinition(ts.Boolean));                 // 4
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction end = il.Create(OpCodes.Ldloc_S, method.Body.Variables[4]);
            Instruction leave = il.Create(OpCodes.Leave, end);
            Instruction loop = il.Create(OpCodes.Ldloc_0);
            Instruction cond = il.Create(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stloc_S, method.Body.Variables[4]);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Call, sites.GetTableChangers);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Brfalse, leave);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stloc_1);
            il.Emit(OpCodes.Br, cond);
            il.Append(loop);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Callvirt, getItem);
            il.Emit(OpCodes.Isinst, sites.ChangerTableType);
            il.Emit(OpCodes.Stloc_2);
            il.Emit(OpCodes.Ldloc_2);
            il.Emit(OpCodes.Brfalse, leave);
            il.Emit(OpCodes.Ldloc_2);
            il.Emit(OpCodes.Callvirt, sites.GetTableName);
            il.Emit(OpCodes.Stloc_3);
            il.Emit(OpCodes.Ldloc_3);
            il.Emit(OpCodes.Brfalse, leave);
            il.Emit(OpCodes.Ldloc_3);
            il.Emit(OpCodes.Ldstr, AimAssistTableName);
            il.Emit(OpCodes.Callvirt, contains);
            il.Emit(OpCodes.Brtrue, leave);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Add);
            il.Emit(OpCodes.Stloc_1);
            il.Append(cond);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Callvirt, getCount);
            il.Emit(OpCodes.Blt, loop);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stloc_S, method.Body.Variables[4]);
            il.Append(leave);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Leave, end);
            il.Append(end);
            il.Emit(OpCodes.Ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = end, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>
        /// <c>internal static R name(params) { R r = default; if (!hooksMissing) { try { r = forward(params); } catch { hooksMissing = true; } } return r; }</c>
        /// (void: without r).
        /// </summary>
        private static MethodDefinition Latched(TypeDefinition helper, FieldDefinition hooksMissing, string name, TypeReference returnType,
                                                MethodDefinition forward, params TypeReference[] parameters)
        {
            ModuleDefinition module = helper.Module;
            bool hasResult = returnType.MetadataType != MetadataType.Void;
            var method = new MethodDefinition(name, MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, returnType);
            for (int p = 0; p < parameters.Length; p++) method.Parameters.Add(new ParameterDefinition("a" + p, ParameterAttributes.None, parameters[p]));
            if (hasResult)
            {
                method.Body.Variables.Add(new VariableDefinition(returnType));
                method.Body.InitLocals = true;
            }
            ILProcessor il = method.Body.GetILProcessor();
            Instruction result = hasResult ? il.Create(OpCodes.Ldloc_0) : il.Create(OpCodes.Ret);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, result);
            Instruction tryStart = null;
            for (int p = 0; p < parameters.Length; p++)
            {
                Instruction load = PatchSites.LoadArgument(p);
                il.Append(load);
                if (tryStart == null) tryStart = load;
            }
            Instruction call = il.Create(OpCodes.Call, forward);
            il.Append(call);
            if (tryStart == null) tryStart = call;
            if (hasResult) il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Leave_S, result);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, result);
            il.Append(result);
            if (hasResult) il.Emit(OpCodes.Ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = result, CatchType = module.TypeSystem.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>
        /// Inserts <paramref name="sequence"/> before <paramref name="at"/>, an instruction right after a protected region (here
        /// the end of Load's foreach finally and the target of its leave): every branch to <paramref name="at"/> and every region
        /// that ended there now ends at, and goes to, the first inserted instruction, so the sequence runs after the region.
        /// </summary>
        private static void InsertAtRegionEnd(MethodDefinition method, Instruction at, Instruction[] sequence)
        {
            MethodBody body = method.Body;
            if (body.ExceptionHandlers.Any(h => h.TryStart == at || h.HandlerStart == at || h.FilterStart == at))
                throw new PatchException(method.FullName + ": IL_" + at.Offset.ToString("x4") + " starts a protected region");
            var branches = PatchSites.BranchesTo(body, at);
            ILProcessor il = body.GetILProcessor();
            foreach (Instruction i in sequence) il.InsertBefore(at, i);
            Instruction first = sequence[0];
            foreach (Instruction branch in branches)
            {
                if (branch.Operand is Instruction[] targets)
                {
                    for (int k = 0; k < targets.Length; k++) if (targets[k] == at) targets[k] = first;
                }
                else
                {
                    branch.Operand = first;
                }
            }
            foreach (ExceptionHandler h in body.ExceptionHandlers)
            {
                if (h.TryEnd == at) h.TryEnd = first;
                if (h.HandlerEnd == at) h.HandlerEnd = first;
            }
            PatchSites.FixShortBranches(method);
        }
    }
}
