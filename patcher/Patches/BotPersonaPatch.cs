using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'botpersona' patch of Game.dll (build 36 part 2; the owner asked for bots that feel different from one another, at
    /// the same average strength: the aim keeps each team's average and the difficulty row's own knobs are kept; the behaviour
    /// knobs' effect on strength is not measured).
    /// <para>
    /// What the game does (Android 1.17.32 and Steam 1.17.30): every bot of a match gets the same AI settings, apart from its
    /// <c>BotDifficulty</c> row (chosen from its MMR, <c>BlackBoardComponent.ApplyBotDifficulty</c>; the game's "Terminator" rule
    /// re-applies the top row to an all-bot team when the other team averages 2400 MMR or more). Every bot starts as
    /// <c>CaptureZoneThenHunt</c>. The knobs a persona changes are public members of <c>BlackBoardComponent</c> and
    /// <c>AwarenessComponent</c> (tactical weights, path courage, sprint, strafe style and delay, cover on reload and heal, panic
    /// threshold, target choice, position behaviour) and keep-on-respawn blackboard floats (the three aim keys,
    /// <c>CombatMoveSpeedCoef</c>). <c>ApplyBotDifficulty</c> and <c>LoadExcel</c> (a character change, a merc level change, a table
    /// refresh) write some of them again.
    /// </para>
    /// Four methods change; each site is a stack-neutral call into the helper type <c>Game.McvsBotPersona</c>:
    /// <list type="number">
    /// <item><c>BlackBoardComponent.ApplyBotDifficulty(int, bool)</c>: <c>ldarg.0; ldc.i4.1; call Before(object, int)</c> first, and
    /// <c>ldarg.0; ldc.i4.1; ldarg.1; call After(object, int, int)</c> before each of its 5 <c>ret</c>s. The host puts the game's own
    /// values back before the row runs and reads them again after it (so a column the row does not have keeps its value and nothing
    /// compounds), then re-applies the bot's persona.</item>
    /// <item><c>BlackBoardComponent.LoadExcel()</c>: the same pair with site 2 (all three of its callers).</item>
    /// <item><c>BlackBoardComponent.OnRespawn(object, EventArgs)</c> (a reused character's respawn): <c>ldarg.0; ldc.i4.3; ldc.i4.0;
    /// call After</c> before its <c>ret</c>.</item>
    /// <item><c>BT_Root.OnUpdate()</c>: <c>ldarg.0; call Tick(object)</c> as its first instruction (the per-frame tick: the host returns
    /// at once off the GS World and otherwise only looks up its cached state).</item>
    /// </list>
    /// The helper type also gets the typed accessors the host binds once as delegates (<see cref="AccessorNames"/>; the game's
    /// trimmed mscorlib on Android cannot make a generic delegate over the game's types at run time), and a static handler for
    /// <c>ZoneBasedMatchComponent.ZoneCapturedEvent</c> that the host subscribes per match through <c>HookCaptures</c> /
    /// <c>UnhookCaptures</c> (it forwards the event args). Every call goes through a [NoInlining] forwarder into
    /// McvsOffline.Server.dll (<c>McvsOffline.BotPersonaHooks</c>) with one <c>hooksMissing</c> latch: without the server DLL the
    /// game runs as shipped. Every changed method is checked against its IL fingerprint first.
    /// </summary>
    public sealed class BotPersonaPatch : IlPatch
    {
        public const string BlackBoardType = "Game.BlackBoardComponent";
        public const string RootType = "Game.BT_Root";
        public const string HelperNamespace = "Game";
        public const string HelperType = "McvsBotPersona";
        public const string HooksType = "McvsOffline.BotPersonaHooks";
        public const string BeforeHook = "BotPersonaBefore";
        public const string AfterHook = "BotPersonaAfter";
        public const string TickHook = "BotPersonaTick";
        public const string CapturedHook = "BotPersonaCaptured";

        /// <summary>The site numbers the IL passes (the host's <c>BotPersonaHooks.SiteRow</c> etc.).</summary>
        public const int SiteRow = 1, SiteExcel = 2, SiteSpawn = 3;

        public const string ApplyDifficultyFingerprint = "c62c8fbd7ee7eb2e11a227890ed99bbc66d8d555f42b3381fc25e349ca0b19c0";
        public const string PcApplyDifficultyFingerprint = ApplyDifficultyFingerprint;
        public const string LoadExcelFingerprint = "dc61ad778000860cbba25bc5aa34363fbdd013fbf732a578f2583aac7f121ea8";
        public const string PcLoadExcelFingerprint = LoadExcelFingerprint;
        public const string OnRespawnFingerprint = "3854989956ec4006223f8450216190b2d8555b85e8e4146fadcdfa58f6461577";
        public const string PcOnRespawnFingerprint = OnRespawnFingerprint;
        public const string OnUpdateFingerprint = "8429ac5c7678911d2285bb0bc0f8fbb7cc536a631618f257a4cc2e46fbd439b4";
        /// <summary>The PC body differs only in the source line number passed to <c>FireAndForgetTask</c>.</summary>
        public const string PcOnUpdateFingerprint = "76d03d8a477fb6402095685ac0893f503fb8001952a1a2ae466a08155905a59e";

        public override string Id => "botpersona";

        public override string AssemblyFile => "Game.dll";

        public override string Description => "bot personalities: each bot gets a play style and a temperament, its aim at the team's average, re-applied after every difficulty row, table load and spawn (BlackBoardComponent.ApplyBotDifficulty, LoadExcel, OnRespawn, BT_Root.OnUpdate; Game.dll)";

        /// <summary>
        /// The accessors the host binds (<c>McvsOffline.BotPersonaHooks.Bindings</c>), in this order. Each is
        /// <c>public static R name(object o[, ...])</c> over the game member it names; a wrong object is an InvalidCastException, which
        /// the host catches.
        /// </summary>
        public static readonly string[] AccessorNames =
        {
            "World", "IsServer", "Multiplayer", "ActivePlayers", "CurrentMatch",
            "Squad", "IsAI", "PlayerBlackBoard", "MatchStats", "Kills", "Deaths",
            "RootBlackBoard", "BlackBoardPlayer", "BlackBoardCharacter", "BlackBoardAwareness",
            "GetBehavior", "SetBehavior", "GetFloat", "SetFloat",
            "GetDanger", "SetDanger", "GetThreat", "SetThreat", "GetProximity", "SetProximity", "GetCanSprint", "SetCanSprint",
            "GetSprintDistance", "SetSprintDistance",
            "GetTarget", "SetTarget", "GetCourage", "SetCourage", "GetPanic", "SetPanic", "GetStrafeCombat", "SetStrafeCombat",
            "GetStrafeReload", "SetStrafeReload", "GetStrafeHealing", "SetStrafeHealing", "GetStrafeDelay", "SetStrafeDelay",
            "GetProtectTime", "SetProtectTime",
            "IsDead", "RespawnCount", "CurrentWeapon", "WeaponCategory",
            "TeamScoreA", "TeamScoreB", "HookCaptures", "UnhookCaptures", "CapturedPlayers", "CapturedTeam",
        };

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string applyPrint = ForBuild(context, ApplyDifficultyFingerprint, PcApplyDifficultyFingerprint);
            string excelPrint = ForBuild(context, LoadExcelFingerprint, PcLoadExcelFingerprint);
            string respawnPrint = ForBuild(context, OnRespawnFingerprint, PcOnRespawnFingerprint);
            string updatePrint = ForBuild(context, OnUpdateFingerprint, PcOnUpdateFingerprint);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Game.dll is already patched: run the patcher on your original game files");
            TypeDefinition bb = RequireType(module, BlackBoardType);
            TypeDefinition root = RequireType(module, RootType);

            MethodDefinition applyRow = RequireMethod(bb, "ApplyBotDifficulty", m => !m.IsStatic && m.Parameters.Count == 2 &&
                                                      m.Parameters[0].ParameterType.MetadataType == MetadataType.Int32 &&
                                                      m.Parameters[1].ParameterType.MetadataType == MetadataType.Boolean &&
                                                      m.ReturnType.MetadataType == MetadataType.Void, "void ApplyBotDifficulty(int, bool)");
            RequireFingerprint(applyRow, applyPrint, "BlackBoardComponent.ApplyBotDifficulty");
            MethodDefinition loadExcel = RequireMethod(bb, "LoadExcel", m => !m.IsStatic && !m.HasParameters && m.ReturnType.MetadataType == MetadataType.Void,
                                                       "void LoadExcel()");
            RequireFingerprint(loadExcel, excelPrint, "BlackBoardComponent.LoadExcel");
            MethodDefinition onRespawn = RequireMethod(bb, "OnRespawn", m => !m.IsStatic && m.Parameters.Count == 2 && m.ReturnType.MetadataType == MetadataType.Void,
                                                       "void OnRespawn(object, EventArgs)");
            RequireFingerprint(onRespawn, respawnPrint, "BlackBoardComponent.OnRespawn");
            MethodDefinition onUpdate = RequireMethod(root, "OnUpdate", m => !m.IsStatic && !m.HasParameters && m.ReturnType.MetadataType == MetadataType.Void,
                                                      "void OnUpdate()");
            RequireFingerprint(onUpdate, updatePrint, "BT_Root.OnUpdate");

            Instruction[] rowRets = Rets(applyRow, 5);
            Instruction[] excelRets = Rets(loadExcel, 1);
            Instruction[] respawnRets = Rets(onRespawn, 1);
            Instruction rowFirst = applyRow.Body.Instructions[0], excelFirst = loadExcel.Body.Instructions[0], updateFirst = onUpdate.Body.Instructions[0];

            // ---- references
            TypeSystem ts = module.TypeSystem;
            MethodReference beforeHook = ImportServerMethod(module, context, HooksType, BeforeHook, "System.Void", "System.Object", "System.Int32");
            MethodReference afterHook = ImportServerMethod(module, context, HooksType, AfterHook, "System.Void", "System.Object", "System.Int32", "System.Int32");
            MethodReference tickHook = ImportServerMethod(module, context, HooksType, TickHook, "System.Void", "System.Object");
            MethodReference capturedHook = ImportServerMethod(module, context, HooksType, CapturedHook, "System.Void", "System.Object");

            // ---- the helper type
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            helper.Fields.Add(hooksMissing);
            MethodDefinition forwardBefore = PatchSites.Forwarder(helper, "ForwardBefore", ts.Void, beforeHook, ts.Object, ts.Int32);
            MethodDefinition forwardAfter = PatchSites.Forwarder(helper, "ForwardAfter", ts.Void, afterHook, ts.Object, ts.Int32, ts.Int32);
            MethodDefinition forwardTick = PatchSites.Forwarder(helper, "ForwardTick", ts.Void, tickHook, ts.Object);
            MethodDefinition forwardCaptured = PatchSites.Forwarder(helper, "ForwardCaptured", ts.Void, capturedHook, ts.Object);
            MethodDefinition before = LatchedVoid(helper, "Before", hooksMissing, forwardBefore, ts.Object, ts.Int32);
            MethodDefinition after = LatchedVoid(helper, "After", hooksMissing, forwardAfter, ts.Object, ts.Int32, ts.Int32);
            MethodDefinition tick = LatchedVoid(helper, "Tick", hooksMissing, forwardTick, ts.Object);

            // ---- the capture handler and the accessors (checked before any site changes; a missing member throws here)
            MethodDefinition onCaptured = CaptureHandler(module, helper, hooksMissing, forwardCaptured);
            Accessors(module, helper, bb, root, onCaptured);

            // ---- the sites
            AtEntry(applyRow, rowFirst, Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldc_I4_1), Instruction.Create(OpCodes.Call, before));
            foreach (Instruction ret in rowRets)
            {
                PatchSites.InsertBeforeRetargeted(applyRow, ret, new[]
                {
                    Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldc_I4_1), Instruction.Create(OpCodes.Ldarg_1),
                    Instruction.Create(OpCodes.Call, after),
                });
            }
            AtEntry(loadExcel, excelFirst, Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldc_I4_2), Instruction.Create(OpCodes.Call, before));
            foreach (Instruction ret in excelRets)
            {
                PatchSites.InsertBeforeRetargeted(loadExcel, ret, new[]
                {
                    Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldc_I4_2), Instruction.Create(OpCodes.Ldc_I4_0),
                    Instruction.Create(OpCodes.Call, after),
                });
            }
            foreach (Instruction ret in respawnRets)
            {
                PatchSites.InsertBeforeRetargeted(onRespawn, ret, new[]
                {
                    Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Ldc_I4_3), Instruction.Create(OpCodes.Ldc_I4_0),
                    Instruction.Create(OpCodes.Call, after),
                });
            }
            AtEntry(onUpdate, updateFirst, Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Call, tick));

            context.Notes.Add(applyRow.FullName + ": the bot's persona is taken off before the difficulty row and put back after it (" + HelperNamespace + "." +
                              HelperType + ".Before/After; the row's own values become the base: nothing compounds; settings embedded.bots.personalities, " +
                              "personalityJitter, bodyguard)");
            context.Notes.Add(loadExcel.FullName + ": the same around the blackboard table load (a new character, a merc level change, a table refresh)");
            context.Notes.Add(onRespawn.FullName + ": the persona and the bot's mood are applied again at a reused character's respawn");
            context.Notes.Add(onUpdate.FullName + ": first instruction " + HelperNamespace + "." + HelperType +
                              ".Tick (returns at once off the GS World; a new character's spawn and the bots' kills are noticed here)");
        }

        /// <summary>
        /// Inserts <paramref name="sequence"/> as the first instructions of <paramref name="method"/> (it runs once per call: the
        /// method's first instruction must not be a branch target, which the fingerprint already guarantees; checked again here).
        /// </summary>
        private static void AtEntry(MethodDefinition method, Instruction first, params Instruction[] sequence)
        {
            if (method.Body.Instructions[0] != first || PatchSites.BranchesTo(method.Body, first).Count > 0)
                throw new PatchException(method.FullName + ": its first instruction is a branch target:\n" + Dump(method));
            ILProcessor il = method.Body.GetILProcessor();
            foreach (Instruction i in sequence) il.InsertBefore(first, i);
            PatchSites.FixShortBranches(method);
        }

        /// <summary>The <paramref name="expected"/> <c>ret</c>s of <paramref name="method"/> (it has no protected region).</summary>
        private static Instruction[] Rets(MethodDefinition method, int expected)
        {
            if (method.Body.HasExceptionHandlers) throw new PatchException(method.FullName + " has an exception handler:\n" + Dump(method));
            Instruction[] rets = method.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray();
            if (rets.Length != expected) throw new PatchException(method.FullName + ": expected " + expected + " ret, found " + rets.Length + ":\n" + Dump(method));
            return rets;
        }

        /// <summary>
        /// <code>
        /// internal static void name(params) { if (hooksMissing) return; try { forward(params); } catch { hooksMissing = true; } }
        /// </code>
        /// </summary>
        private static MethodDefinition LatchedVoid(TypeDefinition helper, string name, FieldDefinition hooksMissing, MethodDefinition forward,
                                                   params TypeReference[] parameters)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition(name, MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Void);
            for (int i = 0; i < parameters.Length; i++) method.Parameters.Add(new ParameterDefinition("a" + i, ParameterAttributes.None, parameters[i]));
            ILProcessor il = method.Body.GetILProcessor();
            Instruction ret = il.Create(OpCodes.Ret);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, ret);
            Instruction tryStart = PatchSites.LoadArgument(0);
            il.Append(tryStart);
            for (int i = 1; i < parameters.Length; i++) il.Append(PatchSites.LoadArgument(i));
            il.Emit(OpCodes.Call, forward);
            il.Emit(OpCodes.Leave_S, ret);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, ret);
            il.Append(ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = ret, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>
        /// <code>
        /// private static void OnZoneCaptured(object sender, ZoneCapturedEventArgs e) { if (hooksMissing) return; try { ForwardCaptured(e); } catch { hooksMissing = true; } }
        /// </code>
        /// </summary>
        private static MethodDefinition CaptureHandler(ModuleDefinition module, TypeDefinition helper, FieldDefinition hooksMissing, MethodDefinition forward)
        {
            TypeSystem ts = module.TypeSystem;
            TypeDefinition args = RequireType(module, "Game.ZoneCapturedEventArgs");
            var method = new MethodDefinition("OnZoneCaptured", MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Void);
            method.Parameters.Add(new ParameterDefinition("sender", ParameterAttributes.None, ts.Object));
            method.Parameters.Add(new ParameterDefinition("e", ParameterAttributes.None, args));
            ILProcessor il = method.Body.GetILProcessor();
            Instruction ret = il.Create(OpCodes.Ret);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, ret);
            Instruction tryStart = il.Create(OpCodes.Ldarg_1);
            il.Append(tryStart);
            il.Emit(OpCodes.Call, forward);
            il.Emit(OpCodes.Leave_S, ret);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, ret);
            il.Append(ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = ret, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        // ============================================================================================ the accessors

        private static TypeDefinition Resolve(TypeReference t)
        {
            TypeDefinition d;
            try
            {
                d = t.Resolve();
            }
            catch (AssemblyResolutionException ex)
            {
                throw new PatchException("cannot resolve " + t.FullName + ": " + ex.Message);
            }
            if (d == null) throw new PatchException("cannot resolve " + t.FullName);
            return d;
        }

        /// <summary>The getter or setter of the instance property <paramref name="name"/> of <paramref name="type"/>, its type checked.</summary>
        private static MethodDefinition Accessor(TypeDefinition type, string name, bool setter, string propertyType)
        {
            PropertyDefinition p = type.Properties.SingleOrDefault(x => x.Name == name && !x.HasParameters);
            MethodDefinition m = p == null ? null : setter ? p.SetMethod : p.GetMethod;
            if (m == null || m.IsStatic || !m.IsPublic || (propertyType != null && p.PropertyType.FullName != propertyType))
                throw new PatchException(type.FullName + "." + name + (propertyType != null ? " (" + propertyType + ")" : "") + " has no instance " +
                                         (setter ? "setter" : "getter"));
            return m;
        }

        private sealed class Emitter
        {
            private readonly ModuleDefinition module;
            private readonly TypeDefinition helper;
            public readonly List<string> Names = new List<string>();

            public Emitter(ModuleDefinition module, TypeDefinition helper)
            {
                this.module = module;
                this.helper = helper;
            }

            public TypeReference Import(TypeReference t) => t.Module == module ? t : module.ImportReference(t);

            public MethodReference Import(MethodReference m) => m.Module == module ? m : module.ImportReference(m);

            public FieldReference Import(FieldReference f) => f.Module == module ? f : module.ImportReference(f);

            /// <summary><c>public static R name(object o, extra...) { [body] }</c>; the body starts with <c>ldarg.0; castclass castTo</c>.</summary>
            public void Add(string name, TypeReference returnType, TypeReference castTo, TypeReference[] extra, System.Action<ILProcessor, MethodDefinition> body)
            {
                TypeSystem ts = module.TypeSystem;
                var method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig, returnType);
                method.Parameters.Add(new ParameterDefinition("o", ParameterAttributes.None, ts.Object));
                if (extra != null) for (int i = 0; i < extra.Length; i++) method.Parameters.Add(new ParameterDefinition("v" + i, ParameterAttributes.None, extra[i]));
                ILProcessor il = method.Body.GetILProcessor();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Castclass, Import(castTo));
                body(il, method);
                il.Emit(OpCodes.Ret);
                helper.Methods.Add(method);
                Names.Add(name);
            }

            /// <summary>A chain of calls on the cast object (callvirt for instance members, call for static ones).</summary>
            public void Calls(string name, TypeReference returnType, TypeReference castTo, params MethodReference[] chain)
            {
                Add(name, returnType, castTo, null, (il, m) =>
                {
                    foreach (MethodReference c in chain) il.Emit(c.HasThis ? OpCodes.Callvirt : OpCodes.Call, Import(c));
                });
            }

            /// <summary>
            /// The cast object, then each getter only when the value so far is not null (null otherwise):
            /// <c>v = o.step1; if (v == null) return null; v = v.step2; ...</c>.
            /// </summary>
            public void NullSafe(string name, TypeReference castTo, params MethodReference[] steps)
            {
                Add(name, module.TypeSystem.Object, castTo, null, (il, m) =>
                {
                    Instruction end = il.Create(OpCodes.Nop);
                    for (int i = 0; i < steps.Length; i++)
                    {
                        if (i > 0)
                        {
                            Instruction next = il.Create(OpCodes.Nop);
                            il.Emit(OpCodes.Dup);
                            il.Emit(OpCodes.Brtrue_S, next);
                            il.Emit(OpCodes.Pop);
                            il.Emit(OpCodes.Ldnull);
                            il.Emit(OpCodes.Br_S, end);
                            il.Append(next);
                        }
                        il.Emit(steps[i].HasThis ? OpCodes.Callvirt : OpCodes.Call, Import(steps[i]));
                    }
                    il.Append(end);
                });
            }

            /// <summary>A getter/setter pair of an instance property of <paramref name="type"/> (value type <paramref name="valueType"/> on our side).</summary>
            public void Property(string suffix, TypeDefinition type, string property, string propertyType, TypeReference valueType)
            {
                MethodDefinition get = Accessor(type, property, false, propertyType), set = Accessor(type, property, true, propertyType);
                Calls("Get" + suffix, valueType, type, get);
                Add("Set" + suffix, module.TypeSystem.Void, type, new[] { valueType }, (il, m) =>
                {
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Callvirt, Import(set));
                });
            }
        }

        private static void Accessors(ModuleDefinition module, TypeDefinition helper, TypeDefinition bb, TypeDefinition root, MethodDefinition onCaptured)
        {
            TypeSystem ts = module.TypeSystem;
            TypeDefinition player = RequireType(module, "Game.PlayerComponent");
            TypeDefinition multiplayer = RequireType(module, "Game.MultiplayerComponent");
            TypeDefinition extension = RequireType(module, "Game.MultiplayerExtension");
            TypeDefinition scene = RequireType(module, "Game.GameplaySceneExtentions");
            TypeDefinition gameplay = RequireType(module, "Game.GameplayComponent");
            TypeDefinition character = RequireType(module, "Game.CharacterComponent");
            TypeDefinition weapon = RequireType(module, "Game.WeaponComponent");
            TypeDefinition awareness = RequireType(module, "Game.AwarenessComponent");
            TypeDefinition stats = RequireType(module, "Game.PlayerMatchStatsComponent");
            TypeDefinition teamMatch = RequireType(module, "Game.TeamBasedMatchComponent");
            TypeDefinition zoneMatch = RequireType(module, "Game.ZoneBasedMatchComponent");
            TypeDefinition captureArgs = RequireType(module, "Game.ZoneCapturedEventArgs");
            TypeDefinition captureZone = RequireType(module, "Game.CaptureZoneComponent");
            TypeDefinition floatKnowledge = bb.NestedTypes.SingleOrDefault(t => t.Name == "FloatKnowledge") ?? throw new PatchException(bb.FullName + "/FloatKnowledge not found");
            TypeDefinition behavior = bb.NestedTypes.SingleOrDefault(t => t.Name == "AiPositionBehavior") ?? throw new PatchException(bb.FullName + "/AiPositionBehavior not found");

            // Gameloft.Engine.Component.World and SceneExtentions.IsServer(World)
            TypeDefinition component = null;
            for (TypeReference t = player.BaseType; t != null && component == null;)
            {
                TypeDefinition d = Resolve(t);
                if (d.FullName == "Gameloft.Engine.Component") component = d;
                t = d.BaseType;
            }
            if (component == null) throw new PatchException(player.FullName + " does not derive from Gameloft.Engine.Component");
            MethodDefinition getWorld = Accessor(component, "World", false, "Gameloft.Engine.World");
            TypeReference world = getWorld.ReturnType;
            TypeDefinition sceneExt = component.Module.GetType("Gameloft.Engine.SceneExtentions") ?? throw new PatchException("Gameloft.Engine.SceneExtentions not found");
            MethodDefinition isServer = RequireMethod(sceneExt, "IsServer", m => m.IsStatic && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == world.FullName &&
                                                         m.ReturnType.MetadataType == MetadataType.Boolean, "static bool IsServer(World)");
            MethodDefinition getMultiplayer = RequireMethod(extension, "GetMultiplayer", m => m.IsStatic && m.Parameters.Count == 1 &&
                                                            m.Parameters[0].ParameterType.FullName == world.FullName && m.ReturnType.FullName == multiplayer.FullName,
                                                            "static MultiplayerComponent GetMultiplayer(World)");
            MethodDefinition getGameplay = RequireMethod(scene, "GetGameplay", m => m.IsStatic && m.Parameters.Count == 1 &&
                                                         m.Parameters[0].ParameterType.FullName == world.FullName && m.ReturnType.FullName == gameplay.FullName,
                                                         "static GameplayComponent GetGameplay(World)");
            MethodDefinition tryFloat = RequireMethod(bb, "TryToExtractFloat", m => !m.IsStatic && m.Parameters.Count == 3 &&
                                                      m.Parameters[0].ParameterType.MetadataType == MetadataType.String &&
                                                      m.Parameters[1].ParameterType.FullName == floatKnowledge.FullName + "&" &&
                                                      m.Parameters[2].ParameterType.FullName == "System.Single&" && m.ReturnType.MetadataType == MetadataType.Boolean,
                                                      "bool TryToExtractFloat(string, ref FloatKnowledge, out float)");
            MethodDefinition setFloat = RequireMethod(bb, "SetFloatValueKeepOnRespawn", m => !m.IsStatic && m.Parameters.Count == 2 &&
                                                      m.Parameters[0].ParameterType.MetadataType == MetadataType.String &&
                                                      m.Parameters[1].ParameterType.MetadataType == MetadataType.Single && m.ReturnType.MetadataType == MetadataType.Void,
                                                      "void SetFloatValueKeepOnRespawn(string, float)");
            FieldDefinition strafeDelay = RequireField(awareness, "StrafeDelay", "Gameloft.Engine.Time");
            TypeDefinition time = Resolve(strafeDelay.FieldType);
            MethodDefinition seconds = Accessor(time, "Seconds", false, "System.Single");
            MethodDefinition fromSeconds = RequireMethod(time, "FromSeconds", m => m.IsStatic && m.Parameters.Count == 1 &&
                                                         m.Parameters[0].ParameterType.MetadataType == MetadataType.Single && m.ReturnType.FullName == time.FullName,
                                                         "static Time FromSeconds(float)");
            FieldDefinition weaponType = weapon.Fields.SingleOrDefault(f => f.Name == "WeaponType" && !f.IsStatic && f.FieldType.FullName == "Game.WeaponCategory")
                                         ?? throw new PatchException("WeaponComponent.WeaponType (WeaponCategory) not found");
            FieldDefinition capturers = captureArgs.Fields.SingleOrDefault(f => f.Name == "Capturers" && !f.IsStatic) ?? throw new PatchException("ZoneCapturedEventArgs.Capturers not found");
            FieldDefinition zone = captureArgs.Fields.SingleOrDefault(f => f.Name == "Zone" && !f.IsStatic && f.FieldType.FullName == captureZone.FullName)
                                   ?? throw new PatchException("ZoneCapturedEventArgs.Zone not found");
            EventDefinition captured = zoneMatch.Events.SingleOrDefault(e => e.Name == "ZoneCapturedEvent") ?? throw new PatchException("ZoneBasedMatchComponent.ZoneCapturedEvent not found");
            if (!(captured.EventType is GenericInstanceType handlerType) || handlerType.ElementType.FullName != "System.EventHandler`1" ||
                handlerType.GenericArguments.Count != 1 || handlerType.GenericArguments[0].FullName != captureArgs.FullName)
                throw new PatchException("ZoneBasedMatchComponent.ZoneCapturedEvent is " + captured.EventType.FullName + ", expected EventHandler<ZoneCapturedEventArgs>");

            var e = new Emitter(module, helper);
            TypeReference worldRef = e.Import(world);
            // World and players
            e.Calls("World", ts.Object, e.Import(component), getWorld);
            e.Calls("IsServer", ts.Boolean, worldRef, isServer);
            e.Calls("Multiplayer", ts.Object, worldRef, getMultiplayer);
            e.Calls("ActivePlayers", ts.Object, multiplayer, Accessor(multiplayer, "ActivePlayers", false, null));
            e.Calls("CurrentMatch", ts.Object, worldRef, getGameplay, Accessor(gameplay, "CurrentMatch", false, "Game.GameMatch"));
            e.Calls("Squad", ts.Object, player, Accessor(player, "Squad", false, "System.String"));
            e.Calls("IsAI", ts.Boolean, player, Accessor(player, "IsAI", false, "System.Boolean"));
            // Null-safe: BtRoot is set from data and may be null (an AI player without one would otherwise throw inside the draw).
            e.NullSafe("PlayerBlackBoard", player, Accessor(player, "BtRoot", false, root.FullName), Accessor(root, "BB", false, bb.FullName));
            e.Calls("MatchStats", ts.Object, player, Accessor(player, "PlayerMatchStats", false, stats.FullName));
            e.Calls("Kills", ts.Int32, stats, Accessor(stats, "NbKills", false, "System.Int32"));
            e.Calls("Deaths", ts.Int32, stats, Accessor(stats, "nbDeaths", false, "System.Int32"));
            // The blackboard
            e.Calls("RootBlackBoard", ts.Object, root, Accessor(root, "BB", false, bb.FullName));
            e.Calls("BlackBoardPlayer", ts.Object, bb, Accessor(bb, "Player", false, player.FullName));
            e.Calls("BlackBoardCharacter", ts.Object, bb, Accessor(bb, "Character", false, character.FullName));
            e.Calls("BlackBoardAwareness", ts.Object, bb, Accessor(bb, "Awareness", false, awareness.FullName));
            e.Property("Behavior", bb, "PositionBehavior", behavior.FullName, ts.Int32);
            // public static float GetFloat(object bb, string key) { FloatKnowledge kn = null; float v; return ((BB)bb).TryToExtractFloat(key, ref kn, out v) ? v : NaN; }
            e.Add("GetFloat", ts.Single, bb, new[] { ts.String }, (il, m) =>
            {
                m.Body.InitLocals = true;
                var kn = new VariableDefinition(e.Import(floatKnowledge));
                var value = new VariableDefinition(ts.Single);
                m.Body.Variables.Add(kn);
                m.Body.Variables.Add(value);
                Instruction found = il.Create(OpCodes.Ldloc_1);
                Instruction done = il.Create(OpCodes.Nop);
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Ldloca_S, kn);
                il.Emit(OpCodes.Ldloca_S, value);
                il.Emit(OpCodes.Callvirt, e.Import(tryFloat));
                il.Emit(OpCodes.Brtrue_S, found);
                il.Emit(OpCodes.Ldc_R4, float.NaN);
                il.Emit(OpCodes.Br_S, done);
                il.Append(found);
                il.Append(done);
            });
            e.Add("SetFloat", ts.Void, bb, new[] { ts.String, ts.Single }, (il, m) =>
            {
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Ldarg_2);
                il.Emit(OpCodes.Callvirt, e.Import(setFloat));
            });
            e.Property("Danger", bb, "DangerWeightMultiplier", "System.Single", ts.Single);
            e.Property("Threat", bb, "ThreatWeightMultiplier", "System.Single", ts.Single);
            e.Property("Proximity", bb, "ProximityWeightMultiplier", "System.Single", ts.Single);
            e.Property("CanSprint", bb, "CanSprint", "System.Boolean", ts.Boolean);
            e.Property("SprintDistance", bb, "SprintMinDistanceFromClosestEnemy", "System.Single", ts.Single);
            // The awareness
            e.Property("Target", awareness, "TargetChoiceStrategy", "Game.AwarenessComponent/TargetChoiceStrategyEnum", ts.Int32);
            e.Property("Courage", awareness, "PathFindingCourage", "System.Single", ts.Single);
            e.Property("Panic", awareness, "PanicHealDamageThresholdSec", "System.Single", ts.Single);
            e.Property("StrafeCombat", awareness, "StrafeCombatExperience", "Game.AwarenessComponent/StrafeExperienceEnum", ts.Int32);
            e.Property("StrafeReload", awareness, "StrafeReloadExperience", "Game.AwarenessComponent/StrafeReloadExperienceEnum", ts.Int32);
            e.Property("StrafeHealing", awareness, "StrafeHealingExperience", "Game.AwarenessComponent/StrafeHealingExperienceEnum", ts.Int32);
            // StrafeDelay is a public Time field: seconds in and out.
            e.Add("GetStrafeDelay", ts.Single, awareness, null, (il, m) =>
            {
                il.Emit(OpCodes.Ldflda, e.Import(strafeDelay));
                il.Emit(OpCodes.Call, e.Import(seconds));
            });
            e.Add("SetStrafeDelay", ts.Void, awareness, new[] { ts.Single }, (il, m) =>
            {
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Call, e.Import(fromSeconds));
                il.Emit(OpCodes.Stfld, e.Import(strafeDelay));
            });
            e.Property("ProtectTime", awareness, "ProtectAllyIfDeadInLessThanXsec", "System.Single", ts.Single);
            // The character
            e.Calls("IsDead", ts.Boolean, character, Accessor(character, "IsDead", false, "System.Boolean"));
            e.Calls("RespawnCount", ts.Int32, character, Accessor(character, "RespawnCount", false, "System.Int32"));
            e.Calls("CurrentWeapon", ts.Object, character, Accessor(character, "CurrentWeapon", false, weapon.FullName));
            e.Add("WeaponCategory", ts.Int32, weapon, null, (il, m) => il.Emit(OpCodes.Ldfld, e.Import(weaponType)));
            // The match: scores, and the capture event (a static handler of ours, subscribed per match by the host)
            e.Calls("TeamScoreA", ts.Single, teamMatch, Accessor(teamMatch, "TeamAScore", false, "System.Single"));
            e.Calls("TeamScoreB", ts.Single, teamMatch, Accessor(teamMatch, "TeamBScore", false, "System.Single"));
            MethodReference handlerCtor = new MethodReference(".ctor", ts.Void, e.Import(captured.EventType)) { HasThis = true };
            handlerCtor.Parameters.Add(new ParameterDefinition(ts.Object));
            handlerCtor.Parameters.Add(new ParameterDefinition(ts.IntPtr));
            foreach (var pair in new[] { new KeyValuePair<string, MethodDefinition>("HookCaptures", captured.AddMethod),
                                         new KeyValuePair<string, MethodDefinition>("UnhookCaptures", captured.RemoveMethod) })
            {
                MethodDefinition target = pair.Value ?? throw new PatchException("ZoneBasedMatchComponent.ZoneCapturedEvent has no " + pair.Key + " accessor");
                e.Add(pair.Key, ts.Void, zoneMatch, null, (il, m) =>
                {
                    il.Emit(OpCodes.Ldnull);
                    il.Emit(OpCodes.Ldftn, onCaptured);
                    il.Emit(OpCodes.Newobj, handlerCtor);
                    il.Emit(OpCodes.Callvirt, e.Import(target));
                });
            }
            e.Add("CapturedPlayers", ts.Object, captureArgs, null, (il, m) => il.Emit(OpCodes.Ldfld, e.Import(capturers)));
            e.Add("CapturedTeam", ts.Int32, captureArgs, null, (il, m) =>
            {
                il.Emit(OpCodes.Ldfld, e.Import(zone));
                il.Emit(OpCodes.Callvirt, e.Import(Accessor(captureZone, "ControllingTeam", false, "Game.TeamGame.Team")));
            });
            if (!e.Names.SequenceEqual(AccessorNames)) throw new PatchException("the accessor list is out of order: " + string.Join(", ", e.Names));
        }
    }
}
