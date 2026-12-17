using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'botmercs' patch of Game.dll (build 36 part 1; the owner asked for bots that each play a different operator, with a
    /// rare same-team duplicate).
    /// <para>
    /// What the game does (Android 1.17.32 and Steam 1.17.30, the same IL): a bot's operator comes from
    /// <c>AiUtils.GetAllowedBotMercs(player)</c>, a shuffled array of the AI database's allowed bots that the bot's profile has
    /// unlocked and displayed (and, in some arenas, restricted). <c>BT_Root.RefreshMercIdChoice</c> takes the first merc of that
    /// array whose class is not yet full in the team (<c>findFirstGoodMercId</c>) at the bot's first refresh in PreBattle, and again
    /// only when <c>SelectedMercIsUnbalanced</c> says its class is held by 3 or more teammates (or its MercId is 0); nothing keeps two
    /// bots, or a bot and the player, from the same operator. When a character dies its merc goes on a cooldown
    /// (<c>PlayerComponent.AgentSelectCooldown</c>, 30 s by default), and a spawn request for a merc on cooldown is turned into
    /// <c>FindNextAvailableMercId()</c> (the profile's displayed mercs by Xp, the first one not on cooldown) when the World is not
    /// offline, which the headless GS World is not.
    /// </para>
    /// Three sites, each a stack-neutral call before a <c>ret</c> (the method's own result in, a result of the same type out):
    /// <list type="number">
    /// <item><b>M1</b>, <c>AiUtils.GetAllowedBotMercs</c> (one <c>ret</c>): <c>ldarg.0; call McvsBotMercs.Order(int[], PlayerComponent)</c>.
    /// The host returns the same array, its elements only re-ordered (never an id added or removed): the bot's own merc first when no
    /// one else uses it, then the mercs no one uses, the ones used only by the other team, the ones used in its own team (least used
    /// first), the bot's own mercs on cooldown last; the match's one budgeted duplicate goes first for the bot that drew it. The game's
    /// filters and class cap stay in force, as its three callers (InitBotPlayer, RefreshMercIdChoice, the DuplicateMerc retry) still
    /// pick from the array.</item>
    /// <item><b>M2</b>, <c>BT_Root.SelectedMercIsUnbalanced</c> (two <c>ret</c>s): <c>ldarg.0; call McvsBotMercs.Clash(bool, BT_Root)</c>.
    /// The game's true stays true; the host may also answer true while the bot is dead (no character, or a dead one) when its merc is
    /// used by another player beyond the duplicate budget or is on its own cooldown, and the order of M1 would give a better merc:
    /// the bot then re-picks before its respawn, never while it is alive.</item>
    /// <item><b>M3</b>, <c>PlayerComponent.FindNextAvailableMercId</c> (two <c>ret</c>s): <c>ldarg.0; call McvsBotMercs.Next(int,
    /// PlayerComponent)</c>. For a bot whose spawn request still names a merc on cooldown (its re-pick came too late), the host may
    /// return the first merc of M1's order that is not on cooldown instead of the game's next merc by Xp; a human's call is
    /// unchanged.</item>
    /// </list>
    /// The helper type also gets 16 typed accessors (<see cref="AccessorNames"/>: <c>public static int MercId(object p) =&gt;
    /// ((PlayerComponent)p).MercId;</c> and the like) that the host binds once as delegates over <c>object</c>: the game's trimmed
    /// mscorlib on Android cannot make a generic delegate over the game's types at run time.
    /// All three go through [NoInlining] forwarders into McvsOffline.Server.dll (<c>McvsOffline.BotMercHooks</c>) with one
    /// <c>hooksMissing</c> latch: without the server DLL, or after a failing call, the game's own result is returned. M1 also keeps
    /// the game's array when the host's answer is not an int[] of the same length. Every changed method is checked against its IL
    /// fingerprint first (the same on Android 1.17.32 and Steam 1.17.30).
    /// </summary>
    public sealed class BotMercsPatch : IlPatch
    {
        public const string AiUtilsType = "Game.AiUtils";
        public const string RootType = "Game.BT_Root";
        public const string PlayerType = "Game.PlayerComponent";
        public const string HelperNamespace = "Game";
        public const string HelperType = "McvsBotMercs";
        public const string HooksType = "McvsOffline.BotMercHooks";
        public const string OrderHook = "BotMercsOrder";
        public const string ClashHook = "BotMercsClash";
        public const string NextHook = "BotMercsNext";

        public const string GetAllowedFingerprint = "a66bec8d06a7fffcdbce9eae6855d596f9a4bb2236b2408a712ac2321e065fb5";
        public const string PcGetAllowedFingerprint = GetAllowedFingerprint;
        public const string UnbalancedFingerprint = "38c563c1ce556e8d57e719a46f8ffcfb28fc6dff847d40d042888e5a9c581304";
        public const string PcUnbalancedFingerprint = UnbalancedFingerprint;
        public const string NextAvailableFingerprint = "897fdc81bd50d98b08da501a26a7c5ddf0cea94d7daa12d7afbdffbf0912a672";
        public const string PcNextAvailableFingerprint = NextAvailableFingerprint;
        /// <summary><c>BT_Root.RefreshMercIdChoice</c>, the caller whose order of calls the design relies on (not changed).</summary>
        public const string RefreshFingerprint = "53429ed9c24d66ff8b208aa11e195ebb24756d634aa64c767fe9a31f728eb315";
        public const string PcRefreshFingerprint = RefreshFingerprint;

        public override string Id => "botmercs";

        public override string AssemblyFile => "Game.dll";

        public override string Description => "bot operators: each bot prefers an operator no other player uses, with a rare budgeted same-team duplicate, re-picks only while dead, and a bot's cooldown swap follows the same order (AiUtils.GetAllowedBotMercs, BT_Root.SelectedMercIsUnbalanced, PlayerComponent.FindNextAvailableMercId; Game.dll)";

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string allowedPrint = ForBuild(context, GetAllowedFingerprint, PcGetAllowedFingerprint);
            string unbalancedPrint = ForBuild(context, UnbalancedFingerprint, PcUnbalancedFingerprint);
            string nextPrint = ForBuild(context, NextAvailableFingerprint, PcNextAvailableFingerprint);
            string refreshPrint = ForBuild(context, RefreshFingerprint, PcRefreshFingerprint);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Game.dll is already patched: run the patcher on your original game files");
            TypeDefinition aiUtils = RequireType(module, AiUtilsType);
            TypeDefinition root = RequireType(module, RootType);
            TypeDefinition player = RequireType(module, PlayerType);

            MethodDefinition allowed = RequireMethod(aiUtils, "GetAllowedBotMercs", m => m.IsStatic && m.Parameters.Count == 1 &&
                                                     m.Parameters[0].ParameterType.FullName == PlayerType && m.ReturnType.FullName == "System.Int32[]",
                                                     "static int[] GetAllowedBotMercs(PlayerComponent)");
            RequireFingerprint(allowed, allowedPrint, "AiUtils.GetAllowedBotMercs");
            MethodDefinition unbalanced = RequireMethod(root, "SelectedMercIsUnbalanced", m => !m.IsStatic && m.Parameters.Count == 1 &&
                                                        m.ReturnType.MetadataType == MetadataType.Boolean, "bool SelectedMercIsUnbalanced(IEnumerable<int>)");
            RequireFingerprint(unbalanced, unbalancedPrint, "BT_Root.SelectedMercIsUnbalanced");
            MethodDefinition next = RequireMethod(player, "FindNextAvailableMercId", m => !m.IsStatic && !m.HasParameters &&
                                                  m.ReturnType.MetadataType == MetadataType.Int32, "int FindNextAvailableMercId()");
            RequireFingerprint(next, nextPrint, "PlayerComponent.FindNextAvailableMercId");
            MethodDefinition refresh = RequireMethod(root, "RefreshMercIdChoice", m => !m.IsStatic && m.Parameters.Count == 2, "RefreshMercIdChoice(profile, multiplayer)");
            RequireFingerprint(refresh, refreshPrint, "BT_Root.RefreshMercIdChoice");

            Instruction[] allowedRets = Rets(allowed, 1);
            Instruction[] unbalancedRets = Rets(unbalanced, 2);
            Instruction[] nextRets = Rets(next, 2);
            // RefreshMercIdChoice: SelectedMercIsUnbalanced is asked before GetAllowedBotMercs, both once (M2 decides, M1 orders).
            var refreshCode = refresh.Body.Instructions;
            Instruction askUnbalanced = refreshCode.SingleOrDefault(i => IsCall(i, RootType, "SelectedMercIsUnbalanced"));
            Instruction askAllowed = refreshCode.SingleOrDefault(i => IsCall(i, AiUtilsType, "GetAllowedBotMercs"));
            if (askUnbalanced == null || askAllowed == null || refreshCode.IndexOf(askUnbalanced) > refreshCode.IndexOf(askAllowed))
                throw new PatchException(refresh.FullName + ": SelectedMercIsUnbalanced and GetAllowedBotMercs are not where the fingerprint says:\n" + Dump(refresh));

            // ---- references
            TypeSystem ts = module.TypeSystem;
            var intArray = new ArrayType(ts.Int32);
            MethodReference orderHook = ImportServerMethod(module, context, HooksType, OrderHook, "System.Object", "System.Object", "System.Object");
            MethodReference clashHook = ImportServerMethod(module, context, HooksType, ClashHook, "System.Boolean", "System.Boolean", "System.Object");
            MethodReference nextHook = ImportServerMethod(module, context, HooksType, NextHook, "System.Int32", "System.Int32", "System.Object");

            // ---- the helper type
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            // private static bool hooksMissing;   (set once a call to McvsOffline.Server.dll failed: the game's results from then on)
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            helper.Fields.Add(hooksMissing);
            MethodDefinition forwardOrder = PatchSites.Forwarder(helper, "ForwardOrder", ts.Object, orderHook, ts.Object, ts.Object);
            MethodDefinition forwardClash = PatchSites.Forwarder(helper, "ForwardClash", ts.Boolean, clashHook, ts.Boolean, ts.Object);
            MethodDefinition forwardNext = PatchSites.Forwarder(helper, "ForwardNext", ts.Int32, nextHook, ts.Int32, ts.Object);
            MethodDefinition order = OrderHelper(helper, intArray, player, hooksMissing, forwardOrder);
            MethodDefinition clash = PassHelper(helper, "Clash", ts.Boolean, root, hooksMissing, forwardClash);
            MethodDefinition nextHelper = PassHelper(helper, "Next", ts.Int32, player, hooksMissing, forwardNext);

            // ---- the accessors the host binds (McvsOffline.BotMercHooks.Bindings): typed calls over object parameters
            Accessors(module, helper, player, root, allowed);

            // ---- the sites
            foreach (Instruction ret in allowedRets) AtRet(allowed, ret, order);
            foreach (Instruction ret in unbalancedRets) AtRet(unbalanced, ret, clash);
            foreach (Instruction ret in nextRets) AtRet(next, ret, nextHelper);

            context.Notes.Add(allowed.FullName + ": the game's array of a bot's allowed mercs is re-ordered by " + HelperNamespace + "." + HelperType +
                              ".Order (no id added or removed: operators no other player uses first; settings embedded.bots.distinctOperators, " +
                              "avoidPlayerOperator, duplicateOperatorChance)");
            context.Notes.Add(unbalanced.FullName + ": a dead bot whose operator another player uses (or that is on its cooldown) may re-pick before its respawn (" +
                              HelperNamespace + "." + HelperType + ".Clash)");
            context.Notes.Add(next.FullName + ": a bot's cooldown swap takes the first operator of the same order that is not on cooldown (" +
                              HelperNamespace + "." + HelperType + ".Next)");
        }

        /// <summary>
        /// The accessors, in <see cref="AccessorNames"/>' order (the host binds them by name with <c>Delegate.CreateDelegate</c> over
        /// <c>Func&lt;object, ...&gt;</c>; the game's trimmed mscorlib on Android cannot make a generic delegate over the game's
        /// types at run time, so the typed calls are made here). Each is
        /// <c>public static R name(object o) =&gt; ((T)o).Member;</c> (a static member takes <c>(T)o</c> as its argument;
        /// <c>InCooldown</c> also passes an int): a wrong object is an InvalidCastException, which the host catches.
        /// </summary>
        public static readonly string[] AccessorNames =
        {
            "World", "IsServer", "Multiplayer", "ActivePlayers", "Squad", "IsAI", "MercId", "ConfirmedMercId", "PreselectedMercId", "InCooldown",
            "RootBlackBoard", "BlackBoardPlayer", "BlackBoardCharacter", "IsDead", "RespawnCount", "AllowedBotMercs",
        };

        private static void Accessors(ModuleDefinition module, TypeDefinition helper, TypeDefinition player, TypeDefinition root, MethodDefinition allowed)
        {
            TypeSystem ts = module.TypeSystem;
            TypeDefinition multiplayer = RequireType(module, "Game.MultiplayerComponent");
            TypeDefinition extension = RequireType(module, "Game.MultiplayerExtension");
            TypeDefinition blackBoard = RequireType(module, "Game.BlackBoardComponent");
            TypeDefinition character = RequireType(module, "Game.CharacterComponent");
            TypeDefinition component = null;
            for (TypeReference t = player.BaseType; t != null && component == null;)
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
                if (d.FullName == "Gameloft.Engine.Component") component = d;
                t = d.BaseType;
            }
            if (component == null) throw new PatchException(PlayerType + " does not derive from Gameloft.Engine.Component");
            MethodDefinition getWorld = Getter(component, "World", null);
            TypeReference world = getWorld.ReturnType;
            if (world.FullName != "Gameloft.Engine.World") throw new PatchException("Gameloft.Engine.Component.World is " + world.FullName);
            TypeDefinition scene = component.Module.GetType("Gameloft.Engine.SceneExtentions");
            if (scene == null) throw new PatchException("Gameloft.Engine.SceneExtentions not found");
            MethodDefinition isServer = RequireMethod(scene, "IsServer", m => m.IsStatic && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == world.FullName &&
                                                      m.ReturnType.MetadataType == MetadataType.Boolean, "static bool IsServer(World)");
            MethodDefinition getMultiplayer = RequireMethod(extension, "GetMultiplayer", m => m.IsStatic && m.Parameters.Count == 1 &&
                                                            m.Parameters[0].ParameterType.FullName == world.FullName && m.ReturnType.FullName == multiplayer.FullName,
                                                            "static MultiplayerComponent GetMultiplayer(World)");
            MethodDefinition cooldown = RequireMethod(player, "IsMercInCooldown", m => !m.IsStatic && m.Parameters.Count == 1 &&
                                                      m.Parameters[0].ParameterType.MetadataType == MetadataType.Int32 && m.ReturnType.MetadataType == MetadataType.Boolean,
                                                      "bool IsMercInCooldown(int)");
            TypeReference componentRef = module.ImportReference(component), worldRef = module.ImportReference(world);
            var byName = new System.Collections.Generic.Dictionary<string, MethodDefinition>(System.StringComparer.Ordinal)
            {
                ["World"] = Emit(helper, "World", ts.Object, componentRef, module.ImportReference(getWorld), false),
                ["IsServer"] = Emit(helper, "IsServer", ts.Boolean, worldRef, module.ImportReference(isServer), false),
                ["Multiplayer"] = Emit(helper, "Multiplayer", ts.Object, worldRef, getMultiplayer, false),
                ["ActivePlayers"] = Emit(helper, "ActivePlayers", ts.Object, multiplayer, Getter(multiplayer, "ActivePlayers", null), false),
                ["Squad"] = Emit(helper, "Squad", ts.Object, player, Getter(player, "Squad", "System.String"), false),
                ["IsAI"] = Emit(helper, "IsAI", ts.Boolean, player, Getter(player, "IsAI", "System.Boolean"), false),
                ["MercId"] = Emit(helper, "MercId", ts.Int32, player, Getter(player, "MercId", "System.Int32"), false),
                ["ConfirmedMercId"] = Emit(helper, "ConfirmedMercId", ts.Int32, player, Getter(player, "ConfirmedMercId", "System.Int32"), false),
                ["PreselectedMercId"] = Emit(helper, "PreselectedMercId", ts.Int32, player, Getter(player, "PreselectedMercId", "System.Int32"), false),
                ["InCooldown"] = Emit(helper, "InCooldown", ts.Boolean, player, cooldown, true),
                ["RootBlackBoard"] = Emit(helper, "RootBlackBoard", ts.Object, root, Getter(root, "BB", blackBoard.FullName), false),
                ["BlackBoardPlayer"] = Emit(helper, "BlackBoardPlayer", ts.Object, blackBoard, Getter(blackBoard, "Player", player.FullName), false),
                ["BlackBoardCharacter"] = Emit(helper, "BlackBoardCharacter", ts.Object, blackBoard, Getter(blackBoard, "Character", character.FullName), false),
                ["IsDead"] = Emit(helper, "IsDead", ts.Boolean, character, Getter(character, "IsDead", "System.Boolean"), false),
                ["RespawnCount"] = Emit(helper, "RespawnCount", ts.Int32, character, Getter(character, "RespawnCount", "System.Int32"), false),
                ["AllowedBotMercs"] = Emit(helper, "AllowedBotMercs", ts.Object, player, allowed, false),
            };
            if (!byName.Keys.SequenceEqual(AccessorNames)) throw new PatchException("the accessor list is out of order");
        }

        /// <summary>The getter of the instance property <paramref name="name"/> of <paramref name="type"/> (of <paramref name="returnType"/> when given).</summary>
        private static MethodDefinition Getter(TypeDefinition type, string name, string returnType)
        {
            PropertyDefinition p = type.Properties.SingleOrDefault(x => x.Name == name && !x.HasParameters);
            MethodDefinition get = p?.GetMethod;
            if (get == null || get.IsStatic || (returnType != null && get.ReturnType.FullName != returnType))
                throw new PatchException(type.FullName + "." + name + (returnType != null ? " (" + returnType + ")" : "") + " has no instance getter");
            return get;
        }

        /// <summary><c>public static R name(object o[, int i]) { return target((T)o[, i]); }</c> (a call for a static target, else callvirt).</summary>
        private static MethodDefinition Emit(TypeDefinition helper, string name, TypeReference returnType, TypeReference castTo, MethodReference target, bool intArg)
        {
            ModuleDefinition module = helper.Module;
            TypeSystem ts = module.TypeSystem;
            var method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig, returnType);
            method.Parameters.Add(new ParameterDefinition("o", ParameterAttributes.None, ts.Object));
            if (intArg) method.Parameters.Add(new ParameterDefinition("i", ParameterAttributes.None, ts.Int32));
            MethodReference imported = target.Module == module ? target : module.ImportReference(target);
            bool isStatic = !imported.HasThis;
            ILProcessor il = method.Body.GetILProcessor();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Castclass, castTo.Module == module ? castTo : module.ImportReference(castTo));
            if (intArg) il.Emit(OpCodes.Ldarg_1);
            il.Emit(isStatic ? OpCodes.Call : OpCodes.Callvirt, imported);
            il.Emit(OpCodes.Ret);
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>The <paramref name="expected"/> <c>ret</c>s of <paramref name="method"/>, none inside a protected region.</summary>
        private static Instruction[] Rets(MethodDefinition method, int expected)
        {
            var code = method.Body.Instructions;
            Instruction[] rets = code.Where(i => i.OpCode == OpCodes.Ret).ToArray();
            if (rets.Length != expected) throw new PatchException(method.FullName + ": expected " + expected + " ret, found " + rets.Length + ":\n" + Dump(method));
            foreach (Instruction ret in rets)
            {
                int at = code.IndexOf(ret);
                if (method.Body.ExceptionHandlers.Any(h => code.IndexOf(h.TryStart) <= at && at < code.IndexOf(h.HandlerEnd ?? h.HandlerStart)))
                    throw new PatchException(method.FullName + ": its ret at IL_" + ret.Offset.ToString("x4") + " is inside a protected region:\n" + Dump(method));
            }
            return rets;
        }

        /// <summary><c>ldarg.0; call helper</c> before <paramref name="ret"/> (the method's result and its first argument in, a result out).</summary>
        private static void AtRet(MethodDefinition method, Instruction ret, MethodDefinition helper)
        {
            PatchSites.InsertBeforeRetargeted(method, ret, new[] { Instruction.Create(OpCodes.Ldarg_0), Instruction.Create(OpCodes.Call, helper) });
        }

        /// <summary>
        /// <code>
        /// internal static int[] Order(int[] mercs, PlayerComponent player)
        /// {
        ///     int[] r = mercs;
        ///     if (!hooksMissing)
        ///     {
        ///         try { int[] o = ForwardOrder(mercs, player) as int[]; if (o != null &amp;&amp; mercs != null &amp;&amp; o.Length == mercs.Length) r = o; }
        ///         catch { hooksMissing = true; }
        ///     }
        ///     return r;
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition OrderHelper(TypeDefinition helper, TypeReference intArray, TypeReference player, FieldDefinition hooksMissing,
                                                    MethodDefinition forward)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("Order", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, intArray);
            method.Parameters.Add(new ParameterDefinition("mercs", ParameterAttributes.None, intArray));
            method.Parameters.Add(new ParameterDefinition("player", ParameterAttributes.None, player));
            method.Body.Variables.Add(new VariableDefinition(intArray));   // r
            method.Body.Variables.Add(new VariableDefinition(intArray));   // o
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction result = il.Create(OpCodes.Ldloc_0);
            Instruction leave = il.Create(OpCodes.Leave_S, result);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, result);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Call, forward);
            il.Emit(OpCodes.Isinst, intArray);
            il.Emit(OpCodes.Stloc_1);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Brfalse_S, leave);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Brfalse_S, leave);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Ldlen);
            il.Emit(OpCodes.Conv_I4);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldlen);
            il.Emit(OpCodes.Conv_I4);
            il.Emit(OpCodes.Bne_Un_S, leave);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Stloc_0);
            il.Append(leave);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, result);
            il.Append(result);
            il.Emit(OpCodes.Ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = result, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>
        /// <code>
        /// internal static T name(T value, A arg)
        /// {
        ///     T r = value;
        ///     if (!hooksMissing) { try { r = forward(value, arg); } catch { hooksMissing = true; } }
        ///     return r;
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition PassHelper(TypeDefinition helper, string name, TypeReference valueType, TypeReference argType, FieldDefinition hooksMissing,
                                                   MethodDefinition forward)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition(name, MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, valueType);
            method.Parameters.Add(new ParameterDefinition("value", ParameterAttributes.None, valueType));
            method.Parameters.Add(new ParameterDefinition("arg", ParameterAttributes.None, argType));
            method.Body.Variables.Add(new VariableDefinition(valueType));
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction result = il.Create(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, result);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Ldarg_1);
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
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = result, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }
    }
}
