using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'botloadout' patch of Game.dll (build 36 part 4; the owner asked whether making the bots' loadouts at run time from only
    /// what they need would be cheaper than copying the player's whole profile).
    /// <para>
    /// What the game does (Android 1.17.32 and Steam 1.17.30, the same IL): <c>MultiplayerComponent.CreateBotWithProfile</c> makes each
    /// bot's profile object from <c>GetProfileTemplate(human?.Profile)</c>, a tree of the player's whole profile text (build 35's
    /// 'botspawn' reads it once per room and gives each bot a <c>TNode.Copy()</c>), then runs <c>CheatsComponent.AllSignatures</c> (the
    /// bot "owns" every kill signature), and <c>InitBotPlayer</c> runs <c>CheatsComponent.UnlockAllMercs</c>, which builds every merc of
    /// the specs (<c>MercsComponent.GetBuiltMerc</c>) only to unlock the displayed ones.
    /// </para>
    /// Three sites, each with the same stack shape as the call it replaces:
    /// <list type="number">
    /// <item><b>L1</b>, in <c>CreateBotWithProfile</c>, <c>call instance MultiplayerComponent::GetProfileTemplate(profile)</c> becomes
    /// <c>call McvsBotLoadout.Template(MultiplayerComponent, PlayerProfileComponent)</c>: the host's TObject when it gives one (a
    /// <c>Copy()</c> of the TemplateManager's <c>DefaultProfile.tx</c>, after the room's checks passed and this bot's merc entries and gears
    /// were built), else <c>GetProfileTemplate</c>'s own two lines: <c>TObject.FromFile("DefaultProfile.tx", null)</c> for a null
    /// profile, else <c>McvsBotSpawn.ProfileTemplate(profile.GameProfileSection)</c> (build 35's kept read and copy).</item>
    /// <item><b>L2</b>, in <c>CreateBotWithProfile</c>, <c>call CheatsComponent::AllSignatures(World, PlayerProfileComponent)</c> becomes
    /// <c>ldarg.1; call McvsBotLoadout.Fill(World, PlayerProfileComponent, PlayerComponent)</c>: when the host filled a generated
    /// profile (the merc entries and gears built at L1 written into the existing lists, MMR, trophies, Xp, division and league), the
    /// owned signatures stay empty; otherwise the game's <c>AllSignatures</c>.</item>
    /// <item><b>L3</b>, in <c>InitBotPlayer</c>, <c>call CheatsComponent::UnlockAllMercs(World, PlayerProfileComponent)</c> becomes
    /// <c>call McvsBotLoadout.UnlockAll(World, PlayerProfileComponent)</c>: for a generated profile (settings
    /// <c>embedded.bots.cheapUnlock</c>) the host unlocks the displayed, locked entries itself (<c>PlayerProfileComponent.UnlockMerc</c>,
    /// what <c>CheatUnlockAllMercs</c> does for them) without building every merc; a negative answer is the game's
    /// <c>UnlockAllMercs</c>.</item>
    /// </list>
    /// <c>CreateBotWithProfile</c> is the method 'botspawn' already changed (its marks), so this patch needs 'botspawn' earlier in the
    /// same run (which checked the shipped body's fingerprint) and checks the body as 'botspawn' leaves it
    /// (<see cref="PatchedCreateBotFingerprint"/>), finding its two sites by operand; <c>InitBotPlayer</c> is checked as shipped. The
    /// helper type also gets typed accessors (<see cref="AccessorNames"/>) that the host binds once as delegates over <c>object</c>.
    /// All three go through [NoInlining] forwarders into McvsOffline.Server.dll (<c>McvsOffline.BotLoadoutHooks</c>) with one
    /// <c>hooksMissing</c> latch: without the server DLL, or after a failing call, the game's (build 35's) code runs.
    /// </summary>
    public sealed class BotLoadoutPatch : IlPatch
    {
        public const string MultiplayerType = "Game.MultiplayerComponent";
        public const string PlayerType = "Game.PlayerComponent";
        public const string ProfileType = "Game.PlayerProfileComponent";
        public const string CheatsType = "Game.CheatsComponent";
        public const string HelperNamespace = "Game";
        public const string HelperType = "McvsBotLoadout";
        public const string HooksType = "McvsOffline.BotLoadoutHooks";
        public const string TemplateHook = "BotLoadoutTemplate";
        public const string FillHook = "BotLoadoutFill";
        public const string UnlockHook = "BotLoadoutUnlock";

        /// <summary>
        /// <c>MultiplayerComponent.CreateBotWithProfile</c> as 'botspawn' leaves it (its marks, build 38's FedId and signature-list marks included; the shipped body is
        /// <see cref="BotSpawnPatch.CreateBotFingerprint"/>, which 'botspawn' checks in the same run). The same on both builds.
        /// </summary>
        public const string PatchedCreateBotFingerprint = "635d291341d5f45db281d61629961e263fa29a58cd3707603bc98c00966ae63b";
        public const string PcPatchedCreateBotFingerprint = PatchedCreateBotFingerprint;
        /// <summary><c>MultiplayerComponent.InitBotPlayer</c> as shipped.</summary>
        public const string InitBotFingerprint = "1f7998344efbf9d850b312abed10b86cdb5b0cd7359bce222b4f64c951cb458f";
        public const string PcInitBotFingerprint = InitBotFingerprint;

        public override string Id => "botloadout";

        public override string AssemblyFile => "Game.dll";

        public override string Description => "bot loadouts: each bot's profile is made from the game's DefaultProfile.tx plus the player's merc entries and gears (built once per room), without owned signatures, and its displayed mercs are unlocked without building every merc (MultiplayerComponent.CreateBotWithProfile, InitBotPlayer; needs 'botspawn'; Game.dll)";

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string createPrint = ForBuild(context, PatchedCreateBotFingerprint, PcPatchedCreateBotFingerprint);
            string initPrint = ForBuild(context, InitBotFingerprint, PcInitBotFingerprint);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Game.dll is already patched: run the patcher on your original game files");
            TypeDefinition spawnHelper = module.GetType(BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType);
            if (spawnHelper == null)
                throw new PatchException("patch 'botloadout' needs patch 'botspawn' (its fallback is build 35's kept read) earlier in the same run");
            MethodDefinition keptRead = spawnHelper.Methods.SingleOrDefault(m => m.Name == "ProfileTemplate" && m.IsStatic && m.Parameters.Count == 1)
                                        ?? throw new PatchException(spawnHelper.FullName + ".ProfileTemplate(section) not found");
            TypeDefinition multiplayer = RequireType(module, MultiplayerType);
            TypeDefinition player = RequireType(module, PlayerType);
            TypeDefinition profile = RequireType(module, ProfileType);
            TypeDefinition cheats = RequireType(module, CheatsType);

            MethodDefinition createBot = RequireMethod(multiplayer, "CreateBotWithProfile", m => !m.IsStatic && m.Parameters.Count == 8, "CreateBotWithProfile(8 parameters)");
            RequireFingerprint(createBot, createPrint, "MultiplayerComponent.CreateBotWithProfile as patch 'botspawn' leaves it");
            MethodDefinition initBot = RequireMethod(multiplayer, "InitBotPlayer", m => !m.IsStatic && m.Parameters.Count == 5, "InitBotPlayer(5 parameters)");
            RequireFingerprint(initBot, initPrint, "MultiplayerComponent.InitBotPlayer");
            MethodDefinition getProfileTemplate = RequireMethod(multiplayer, "GetProfileTemplate", m => !m.IsStatic && m.Parameters.Count == 1, "GetProfileTemplate(profile)");

            // L1: ...; call instance TObject MultiplayerComponent::GetProfileTemplate(PlayerProfileComponent)  (this and the profile on the stack)
            Instruction templateCall = One(createBot, MultiplayerType, "GetProfileTemplate");
            if (templateCall.OpCode != OpCodes.Call || ((MethodReference)templateCall.Operand).Resolve() != getProfileTemplate)
                throw new PatchException(createBot.FullName + ": its GetProfileTemplate call is not where the fingerprint says:\n" + Dump(createBot));
            // L2: ldarg.0; call get_World; ldloc profile; [botspawn's mark]; call CheatsComponent::AllSignatures(World, PlayerProfileComponent)
            Instruction signatures = One(createBot, CheatsType, "AllSignatures");
            var signaturesRef = (MethodReference)signatures.Operand;
            if (signatures.OpCode != OpCodes.Call || signaturesRef.Parameters.Count != 2 || signaturesRef.ReturnType.MetadataType != MetadataType.Void ||
                signaturesRef.Parameters[1].ParameterType.FullName != ProfileType || PatchSites.BranchesTo(createBot.Body, signatures).Count > 0 ||
                !(signatures.Previous != null && signatures.Previous.Operand is MethodReference mark && mark.DeclaringType.FullName == spawnHelper.FullName && mark.Name == "Mark"))
                throw new PatchException(createBot.FullName + ": its AllSignatures call is not where the fingerprint says:\n" + Dump(createBot));
            // L3: ...; call int32 CheatsComponent::UnlockAllMercs(World, PlayerProfileComponent); pop
            Instruction unlock = One(initBot, CheatsType, "UnlockAllMercs");
            var unlockRef = (MethodReference)unlock.Operand;
            if (unlock.OpCode != OpCodes.Call || unlockRef.Parameters.Count != 2 || unlockRef.ReturnType.MetadataType != MetadataType.Int32 ||
                unlock.Next == null || unlock.Next.OpCode != OpCodes.Pop)
                throw new PatchException(initBot.FullName + ": its UnlockAllMercs call is not where the fingerprint says:\n" + Dump(initBot));

            // ---- references
            TypeSystem ts = module.TypeSystem;
            TypeReference tobject = getProfileTemplate.ReturnType;
            TypeDefinition tobjectDef = Resolve(tobject);
            if (tobjectDef.FullName != BotSpawnPatch.ObjectType) throw new PatchException("GetProfileTemplate does not return " + BotSpawnPatch.ObjectType);
            MethodDefinition fromFile = RequireMethod(tobjectDef, "FromFile", m => m.IsStatic && m.Parameters.Count == 2 && m.Parameters[0].ParameterType.MetadataType == MetadataType.String,
                                                      "static TObject FromFile(string, List<string>)");
            MethodDefinition getSection = Getter(profile, "GameProfileSection", "Game.GameProfileSection");
            MethodReference templateHook = ImportServerMethod(module, context, HooksType, TemplateHook, "System.Object", "System.Object", "System.Object");
            MethodReference fillHook = ImportServerMethod(module, context, HooksType, FillHook, "System.Boolean", "System.Object", "System.Object", "System.Object");
            MethodReference unlockHook = ImportServerMethod(module, context, HooksType, UnlockHook, "System.Int32", "System.Object", "System.Object");

            // ---- the helper type
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            // private static bool hooksMissing;   (set once a call to McvsOffline.Server.dll failed: the game's code from then on)
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            helper.Fields.Add(hooksMissing);
            MethodDefinition forwardTemplate = PatchSites.Forwarder(helper, "ForwardTemplate", ts.Object, templateHook, ts.Object, ts.Object);
            MethodDefinition forwardFill = PatchSites.Forwarder(helper, "ForwardFill", ts.Boolean, fillHook, ts.Object, ts.Object, ts.Object);
            MethodDefinition forwardUnlock = PatchSites.Forwarder(helper, "ForwardUnlock", ts.Int32, unlockHook, ts.Object, ts.Object);
            MethodDefinition template = TemplateHelper(helper, multiplayer, profile, tobject, hooksMissing, forwardTemplate, module.ImportReference(fromFile), getSection, keptRead);
            MethodDefinition fill = FillHelper(helper, signaturesRef, player, hooksMissing, forwardFill);
            MethodDefinition unlockAll = UnlockHelper(helper, unlockRef, hooksMissing, forwardUnlock);

            // ---- the accessors the host binds (McvsOffline.BotLoadoutHooks.Bindings)
            Accessors(module, helper, multiplayer, player, profile, tobjectDef);

            // ---- the sites
            templateCall.Operand = template;
            ILProcessor il = createBot.Body.GetILProcessor();
            il.InsertBefore(signatures, Instruction.Create(OpCodes.Ldarg_1));
            signatures.Operand = fill;
            PatchSites.FixShortBranches(createBot);
            unlock.Operand = unlockAll;

            context.Notes.Add(createBot.FullName + ": a bot's profile is DefaultProfile.tx plus the player's merc entries and gears (built once per room; " + HelperNamespace + "." +
                              HelperType + ".Template and .Fill; settings embedded.bots.generatedProfile, loadoutVariety, weaponVariety; any failed check: build 35's copy)");
            context.Notes.Add(initBot.FullName + ": a generated bot's displayed mercs are unlocked without building every merc (" + HelperNamespace + "." + HelperType +
                              ".UnlockAll; settings embedded.bots.cheapUnlock)");
        }

        // ================================================================================================ the entry helpers

        /// <summary>
        /// <code>
        /// internal static TObject Template(MultiplayerComponent multiplayer, PlayerProfileComponent profile)
        /// {
        ///     object r = null;
        ///     if (!hooksMissing) { try { r = ForwardTemplate(multiplayer, profile); } catch { hooksMissing = true; } }
        ///     TObject t = r as TObject;
        ///     if (t != null) return t;                                       // generated: a Copy() of DefaultProfile.tx
        ///     if (profile == null) return TObject.FromFile("DefaultProfile.tx", null);              // GetProfileTemplate's own lines
        ///     return McvsBotSpawn.ProfileTemplate(profile.GameProfileSection);                      // (build 35's kept read)
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition TemplateHelper(TypeDefinition helper, TypeReference multiplayer, TypeReference profile, TypeReference tobject,
                                                       FieldDefinition hooksMissing, MethodDefinition forward, MethodReference fromFile, MethodReference getSection,
                                                       MethodReference keptRead)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("Template", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, tobject);
            method.Parameters.Add(new ParameterDefinition("multiplayer", ParameterAttributes.None, multiplayer));
            method.Parameters.Add(new ParameterDefinition("profile", ParameterAttributes.None, profile));
            method.Body.Variables.Add(new VariableDefinition(ts.Object));
            method.Body.Variables.Add(new VariableDefinition(tobject));
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction after = il.Create(OpCodes.Ldloc_0);
            Instruction copy = il.Create(OpCodes.Ldarg_1);
            Instruction section = il.Create(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, after);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Call, forward);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Leave_S, after);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, after);
            il.Append(after);
            il.Emit(OpCodes.Isinst, tobject);
            il.Emit(OpCodes.Stloc_1);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Brfalse_S, copy);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Ret);
            il.Append(copy);
            il.Emit(OpCodes.Brtrue_S, section);
            il.Emit(OpCodes.Ldstr, "DefaultProfile.tx");
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Call, fromFile);
            il.Emit(OpCodes.Ret);
            il.Append(section);
            il.Emit(OpCodes.Callvirt, getSection);
            il.Emit(OpCodes.Call, keptRead);
            il.Emit(OpCodes.Ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = after, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>
        /// <code>
        /// internal static void Fill(World world, PlayerProfileComponent bot, PlayerComponent human)
        /// {
        ///     bool filled = false;
        ///     if (!hooksMissing) { try { filled = ForwardFill(world, bot, human); } catch { hooksMissing = true; } }
        ///     if (!filled) CheatsComponent.AllSignatures(world, bot);        // the game's call (a copied profile)
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition FillHelper(TypeDefinition helper, MethodReference allSignatures, TypeReference player, FieldDefinition hooksMissing,
                                                   MethodDefinition forward)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("Fill", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Void);
            method.Parameters.Add(new ParameterDefinition("world", ParameterAttributes.None, allSignatures.Parameters[0].ParameterType));
            method.Parameters.Add(new ParameterDefinition("bot", ParameterAttributes.None, allSignatures.Parameters[1].ParameterType));
            method.Parameters.Add(new ParameterDefinition("human", ParameterAttributes.None, player));
            method.Body.Variables.Add(new VariableDefinition(ts.Boolean));
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction after = il.Create(OpCodes.Ldloc_0);
            Instruction end = il.Create(OpCodes.Ret);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, after);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Call, forward);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Leave_S, after);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, after);
            il.Append(after);
            il.Emit(OpCodes.Brtrue_S, end);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Call, allSignatures);
            il.Append(end);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = after, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>
        /// <code>
        /// internal static int UnlockAll(World world, PlayerProfileComponent profile)
        /// {
        ///     int n = -1;
        ///     if (!hooksMissing) { try { n = ForwardUnlock(world, profile); } catch { hooksMissing = true; } }
        ///     if (n &lt; 0) n = CheatsComponent.UnlockAllMercs(world, profile);     // the game's call
        ///     return n;
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition UnlockHelper(TypeDefinition helper, MethodReference unlockAllMercs, FieldDefinition hooksMissing, MethodDefinition forward)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("UnlockAll", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Int32);
            method.Parameters.Add(new ParameterDefinition("world", ParameterAttributes.None, unlockAllMercs.Parameters[0].ParameterType));
            method.Parameters.Add(new ParameterDefinition("profile", ParameterAttributes.None, unlockAllMercs.Parameters[1].ParameterType));
            method.Body.Variables.Add(new VariableDefinition(ts.Int32));
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction after = il.Create(OpCodes.Ldloc_0);
            Instruction end = il.Create(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ldc_I4_M1);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, after);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Call, forward);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Leave_S, after);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, after);
            il.Append(after);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Bge_S, end);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Call, unlockAllMercs);
            il.Emit(OpCodes.Stloc_0);
            il.Append(end);
            il.Emit(OpCodes.Ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = after, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        // ================================================================================================ the accessors

        /// <summary>
        /// The accessors, in this order (the host binds them by name with <c>Delegate.CreateDelegate</c>; the game's trimmed mscorlib on
        /// Android cannot make a generic delegate over the game's types at run time, so the typed calls are made here). Each is
        /// <c>public static R name(object o, ...)</c> over a cast of its object parameters: a wrong object is an InvalidCastException,
        /// which the host catches.
        /// </summary>
        public static readonly string[] AccessorNames =
        {
            // templates and the game's converter
            "DefaultProfile", "Copy", "DeclaredBase", "DeclaredType", "NodeName", "Context", "Snapshot", "Instantiate",
            // the profile and its sibling components
            "World", "Profile", "TemplateOf", "IsLoaded", "Mercs", "MatchMakingRating", "SetMatchMakingRating", "GentleTrophies", "SetGentleTrophies", "Xp",
            "Divisions", "DivisionTrophies", "SetDivisionTrophies", "League", "LeagueDivisionId", "SetLeagueDivisionId", "Gears", "GearInventory",
            // a merc entry (Merc.ShortDef) and a gear slot
            "EntryId", "Locked", "SetLocked", "SetAutoclaim", "MasteryToClaim", "NewSkins", "NewWeapons", "NewAccessories", "NewCamos", "NewMods",
            "WeaponsFragments", "Skins", "Camos", "Weapons", "EquippedSkin", "SetEquippedSkin", "EquippedCamo", "SetEquippedCamo", "EquippedWeapon",
            "SetEquippedWeapon", "GearSlots", "SlotGear",
            // the merc specs (L3)
            "MercSpecs", "SpecId", "SpecDisplayed", "UnlockMerc",
        };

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

            /// <summary>
            /// <c>public static R name(p0, p1, ...)</c>: each parameter is <c>object</c> (loaded and cast to its type) or, for a null cast,
            /// a plain value of <c>plain[i]</c> (int, bool, string); then <paramref name="body"/>, then <c>ret</c>.
            /// </summary>
            public MethodDefinition Add(string name, TypeReference returnType, TypeReference[] casts, TypeReference[] plain, System.Action<ILProcessor, MethodDefinition> body)
            {
                TypeSystem ts = module.TypeSystem;
                var method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig, returnType);
                ILProcessor il = method.Body.GetILProcessor();
                for (int i = 0; i < casts.Length; i++)
                {
                    TypeReference type = casts[i] != null ? ts.Object : plain[i];
                    method.Parameters.Add(new ParameterDefinition("p" + i, ParameterAttributes.None, type));
                    il.Append(PatchSites.LoadArgument(i));
                    if (casts[i] != null) il.Emit(OpCodes.Castclass, Import(casts[i]));
                }
                body(il, method);
                il.Emit(OpCodes.Ret);
                helper.Methods.Add(method);
                Names.Add(name);
                return method;
            }

            /// <summary>A chain of calls on the cast object (callvirt for instance members, call for static ones), boxed for a value-type result returned as object.</summary>
            public void Calls(string name, TypeReference returnType, TypeReference castTo, params MethodReference[] chain)
            {
                Add(name, returnType, new[] { castTo }, new TypeReference[1], (il, m) =>
                {
                    foreach (MethodReference c in chain) il.Emit(c.HasThis ? OpCodes.Callvirt : OpCodes.Call, Import(c));
                    TypeReference last = chain[chain.Length - 1].ReturnType;
                    if (returnType.MetadataType == MetadataType.Object && last.IsValueType) il.Emit(OpCodes.Box, Import(last));
                });
            }

            /// <summary><c>((T)o).Setter(value)</c> for a plain value.</summary>
            public void Sets(string name, TypeReference castTo, TypeReference valueType, MethodReference setter)
            {
                Add(name, module.TypeSystem.Void, new[] { castTo, null }, new[] { null, valueType }, (il, m) => il.Emit(OpCodes.Callvirt, Import(setter)));
            }
        }

        private static void Accessors(ModuleDefinition module, TypeDefinition helper, TypeDefinition multiplayer, TypeDefinition player, TypeDefinition profile,
                                      TypeDefinition tobject)
        {
            TypeSystem ts = module.TypeSystem;
            var e = new Emitter(module, helper);

            // Gameloft.Templates: TNode (Copy, DeclaredBase, DeclaredType, Name), TemplateActivator (CreateTemplate, CreateInstance), TemplateContext.
            TypeDefinition tnode = Resolve(tobject.BaseType);
            if (tnode.FullName != BotSpawnPatch.NodeType) throw new PatchException(BotSpawnPatch.ObjectType + " does not derive from " + BotSpawnPatch.NodeType);
            TypeDefinition activator = tnode.Module.GetType("Gameloft.Templates.TemplateActivator") ?? throw new PatchException("Gameloft.Templates.TemplateActivator not found");
            MethodDefinition createTemplate = RequireMethod(activator, "CreateTemplate", m => m.IsStatic && m.IsPublic && m.Parameters.Count == 2 &&
                                                            m.Parameters[0].ParameterType.MetadataType == MetadataType.Object && m.ReturnType.FullName == tnode.FullName,
                                                            "static TNode CreateTemplate(object, TemplateContext)");
            TypeDefinition templateContext = Resolve(createTemplate.Parameters[1].ParameterType);
            if (templateContext.FullName != "Gameloft.Templates.TemplateContext") throw new PatchException("CreateTemplate's context is " + templateContext.FullName);
            MethodDefinition createInstance = RequireMethod(activator, "CreateInstance", m => m.IsStatic && m.IsPublic && m.Parameters.Count == 3 &&
                                                            m.Parameters[0].ParameterType.FullName == tnode.FullName && m.Parameters[1].ParameterType.FullName == "System.Type" &&
                                                            m.Parameters[2].ParameterType.FullName == templateContext.FullName && m.ReturnType.MetadataType == MetadataType.Object,
                                                            "static object CreateInstance(TNode, Type, TemplateContext)");
            MethodDefinition fromFile = RequireMethod(tobject, "FromFile", m => m.IsStatic && m.Parameters.Count == 2 && m.Parameters[0].ParameterType.MetadataType == MetadataType.String,
                                                      "static TObject FromFile(string, List<string>)");
            MethodDefinition copy = RequireMethod(tnode, "Copy", m => !m.IsStatic && m.IsPublic && !m.HasParameters && m.ReturnType.FullName == tnode.FullName, "TNode Copy()");
            MethodDefinition declaredBase = Getter(tnode, "DeclaredBase", tnode.FullName);
            MethodDefinition declaredType = Getter(tnode, "DeclaredType", "System.String");
            MethodDefinition nodeName = Getter(tnode, "Name", null);

            // Gameloft.Engine: Component (World, GameObject, GetComponent<T>), World (CreateTemplateContext), GameObject (Template).
            TypeDefinition component = BaseNamed(player, "Gameloft.Engine.Component");
            MethodDefinition getWorld = Getter(component, "World", "Gameloft.Engine.World");
            TypeDefinition world = Resolve(getWorld.ReturnType);
            MethodDefinition createContext = RequireMethod(world, "CreateTemplateContext", m => !m.IsStatic && m.IsPublic && !m.HasParameters &&
                                                           m.ReturnType.FullName == templateContext.FullName, "TemplateContext CreateTemplateContext()");
            MethodDefinition getGameObject = Getter(component, "GameObject", "Gameloft.Engine.GameObject");
            MethodDefinition getTemplate = Getter(Resolve(getGameObject.ReturnType), "Template", tobject.FullName);
            MethodDefinition getComponent = RequireMethod(component, "GetComponent", m => !m.IsStatic && m.IsPublic && !m.HasParameters && m.HasGenericParameters &&
                                                          m.GenericParameters.Count == 1 && m.ReturnType == m.GenericParameters[0], "public T GetComponent<T>()");
            MethodReference GetComponentOf(TypeDefinition t)
            {
                var g = new GenericInstanceMethod(e.Import(getComponent));
                g.GenericArguments.Add(t);
                return g;
            }

            // Game: the profile, its sibling components, Merc.ShortDef, GearSlotData, GearData, the merc specs.
            TypeDefinition divisions = RequireType(module, "Game.DivisionsComponent");
            TypeDefinition league = RequireType(module, "Game.LeagueComponent");
            TypeDefinition gears = RequireType(module, "Game.GearsComponent");
            TypeDefinition merc = RequireType(module, "Game.Merc");
            TypeDefinition shortDef = merc.NestedTypes.SingleOrDefault(t => t.Name == "ShortDef") ?? throw new PatchException("Game.Merc/ShortDef not found");
            TypeDefinition slot = RequireType(module, "Game.GearSlotData");
            TypeDefinition mercs = RequireType(module, "Game.MercsComponent");
            TypeDefinition specs = RequireType(module, "Game.MercDataSpecs");
            TypeDefinition sceneExt = RequireType(module, "Game.GameplaySceneExtentions");
            MethodDefinition getMetaGame = RequireMethod(sceneExt, "GetMetaGame", m => m.IsStatic && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == world.FullName &&
                                                         m.ReturnType.FullName == "Gameloft.Engine.GameObject", "static GameObject GetMetaGame(World)");
            TypeDefinition gameObject = Resolve(getMetaGame.ReturnType);
            MethodDefinition goGetComponent = RequireMethod(gameObject, "GetComponent", m => !m.IsStatic && m.IsPublic && !m.HasParameters && m.HasGenericParameters &&
                                                            m.GenericParameters.Count == 1 && m.ReturnType == m.GenericParameters[0], "public T GetComponent<T>()");
            MethodDefinition getFedId = null;
            for (TypeDefinition t = profile; t != null && getFedId == null; t = t.BaseType == null ? null : Resolve(t.BaseType))
                getFedId = t.Properties.SingleOrDefault(p => p.Name == "FedId" && !p.HasParameters)?.GetMethod;
            if (getFedId == null || !getFedId.IsPublic || getFedId.ReturnType.FullName != "Gameloft.OnlinePlatform.Credential")
                throw new PatchException(ProfileType + ".FedId (Credential) has no public getter");
            MethodDefinition getSpecs = RequireMethod(mercs, "GetSpecs", m => !m.IsStatic && m.IsPublic && m.Parameters.Count == 1 &&
                                                      m.Parameters[0].ParameterType.FullName == getFedId.ReturnType.FullName, "GetSpecs(Credential)");
            MethodDefinition unlockMerc = RequireMethod(profile, "UnlockMerc", m => !m.IsStatic && m.IsPublic && m.Parameters.Count == 1 &&
                                                        m.Parameters[0].ParameterType.MetadataType == MetadataType.String && m.ReturnType.FullName == shortDef.FullName,
                                                        "ShortDef UnlockMerc(string)");
            PropertyDefinition inventory = gears.Properties.SingleOrDefault(p => p.Name == "GearInventory" && !p.HasParameters) ?? throw new PatchException("GearsComponent.GearInventory not found");
            MethodDefinition getGear = RequireMethod(slot, "GetGear", m => !m.IsStatic && m.IsPublic && m.Parameters.Count == 2 &&
                                                     m.Parameters[0].ParameterType.FullName == inventory.PropertyType.FullName && m.Parameters[1].ParameterType.IsByReference &&
                                                     ((ByReferenceType)m.Parameters[1].ParameterType).ElementType.MetadataType == MetadataType.Int32,
                                                     "GearData GetGear(SynchronizationFriendlyDictionary<int, GearData>, out int)");

            TypeReference objectType = ts.Object;
            TypeReference worldRef = e.Import(world);
            TypeReference nodeRef = e.Import(tnode);
            // ---- templates and the converter
            e.Add("DefaultProfile", objectType, new TypeReference[0], new TypeReference[0], (il, m) =>
            {
                il.Emit(OpCodes.Ldstr, "DefaultProfile.tx");
                il.Emit(OpCodes.Ldnull);
                il.Emit(OpCodes.Call, e.Import(fromFile));
            });
            e.Calls("Copy", objectType, nodeRef, copy);
            e.Calls("DeclaredBase", objectType, nodeRef, declaredBase);
            e.Calls("DeclaredType", ts.String, nodeRef, declaredType);
            e.Calls("NodeName", objectType, nodeRef, nodeName);
            e.Calls("Context", objectType, worldRef, createContext);
            e.Add("Snapshot", objectType, new[] { objectType, e.Import(templateContext) }, new TypeReference[2], (il, m) => il.Emit(OpCodes.Call, e.Import(createTemplate)));
            e.Add("Instantiate", objectType, new[] { nodeRef, e.Import(createInstance.Parameters[1].ParameterType), e.Import(templateContext) }, new TypeReference[3],
                  (il, m) => il.Emit(OpCodes.Call, e.Import(createInstance)));
            // ---- the profile and its sibling components
            e.Calls("World", objectType, e.Import(component), getWorld);
            e.Calls("Profile", objectType, player, Getter(player, "Profile", profile.FullName));
            e.Calls("TemplateOf", objectType, e.Import(component), getGameObject, getTemplate);
            MethodDefinition isLoaded = Getter(profile, "IsLoaded", "System.Boolean");
            e.Calls("IsLoaded", ts.Boolean, profile, isLoaded);
            e.Calls("Mercs", objectType, profile, Getter(profile, "Mercs", null));
            e.Calls("MatchMakingRating", ts.Int32, profile, Getter(profile, "MatchMakingRating", "System.Int32"));
            e.Sets("SetMatchMakingRating", profile, ts.Int32, Setter(profile, "MatchMakingRating"));
            e.Calls("GentleTrophies", ts.Int32, profile, Getter(profile, "GentleTrophies", "System.Int32"));
            e.Sets("SetGentleTrophies", profile, ts.Int32, Setter(profile, "GentleTrophies"));
            e.Calls("Xp", ts.Int32, profile, Getter(profile, "Xp", "System.Int32"));
            e.Calls("Divisions", objectType, e.Import(component), GetComponentOf(divisions));
            e.Calls("DivisionTrophies", ts.Int32, divisions, Getter(divisions, "DivisionTrophies", "System.Int32"));
            e.Sets("SetDivisionTrophies", divisions, ts.Int32, Setter(divisions, "DivisionTrophies"));
            e.Calls("League", objectType, e.Import(component), GetComponentOf(league));
            e.Calls("LeagueDivisionId", ts.Int32, league, Getter(league, "LeagueDivisionId", "System.Int32"));
            e.Sets("SetLeagueDivisionId", league, ts.Int32, Setter(league, "LeagueDivisionId"));
            e.Calls("Gears", objectType, e.Import(component), GetComponentOf(gears));
            e.Calls("GearInventory", objectType, gears, inventory.GetMethod ?? throw new PatchException("GearsComponent.GearInventory has no getter"));
            // ---- a merc entry and a gear slot
            e.Calls("EntryId", ts.String, shortDef, Getter(shortDef, "Id", "System.String"));
            e.Calls("Locked", ts.Boolean, shortDef, Getter(shortDef, "Locked", "System.Boolean"));
            e.Sets("SetLocked", shortDef, ts.Boolean, Setter(shortDef, "Locked"));
            e.Sets("SetAutoclaim", shortDef, ts.Int32, Setter(shortDef, "AutoclaimMasteryLevel"));
            foreach (string list in new[] { "MasteryToClaim", "NewSkins", "NewWeapons", "NewAccessories", "NewCamos", "NewMods", "WeaponsFragments", "Skins", "Camos", "Weapons" })
                e.Calls(list, objectType, shortDef, Getter(shortDef, list, null));
            foreach (string equipped in new[] { "EquippedSkin", "EquippedCamo", "EquippedWeapon" })
            {
                e.Calls(equipped, ts.String, shortDef, Getter(shortDef, equipped, "System.String"));
                e.Sets("Set" + equipped, shortDef, ts.String, Setter(shortDef, equipped));
            }
            e.Calls("GearSlots", objectType, shortDef, Getter(shortDef, "GearSlots", null));
            // public static int SlotGear(object slot, object inventory) { int id; ((GearSlotData)slot).GetGear((SFD<int, GearData>)inventory, out id); return id; }
            e.Add("SlotGear", ts.Int32, new[] { (TypeReference)slot, inventory.PropertyType }, new TypeReference[2], (il, m) =>
            {
                m.Body.InitLocals = true;
                m.Body.Variables.Add(new VariableDefinition(ts.Int32));
                il.Emit(OpCodes.Ldloca_S, m.Body.Variables[0]);
                il.Emit(OpCodes.Callvirt, e.Import(getGear));
                il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Ldloc_0);
            });
            // ---- the merc specs (L3)
            // public static object MercSpecs(object world, object profile) => ((World)world).GetMetaGame().GetComponent<MercsComponent>().GetSpecs(((PlayerProfileComponent)profile).FedId);
            var metaComponent = new GenericInstanceMethod(e.Import(goGetComponent));
            metaComponent.GenericArguments.Add(mercs);
            e.Add("MercSpecs", objectType, new[] { worldRef, (TypeReference)profile }, new TypeReference[2], (il, m) =>
            {
                m.Body.InitLocals = true;
                m.Body.Variables.Add(new VariableDefinition(e.Import(profile)));
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Call, e.Import(getMetaGame));
                il.Emit(OpCodes.Callvirt, metaComponent);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Callvirt, e.Import(getFedId));
                il.Emit(OpCodes.Callvirt, e.Import(getSpecs));
            });
            e.Calls("SpecId", ts.String, specs, Getter(specs, "Id", "System.String"));
            e.Calls("SpecDisplayed", ts.Boolean, specs, Getter(specs, "IsDisplayed", "System.Boolean"));
            e.Add("UnlockMerc", objectType, new[] { (TypeReference)profile, null }, new[] { null, ts.String }, (il, m) => il.Emit(OpCodes.Callvirt, e.Import(unlockMerc)));
            if (!e.Names.SequenceEqual(AccessorNames)) throw new PatchException("the accessor list is out of order: " + string.Join(", ", e.Names));
        }

        // ================================================================================================ helpers

        /// <summary>The one call of <paramref name="declaringType"/>::<paramref name="name"/> in <paramref name="method"/>.</summary>
        private static Instruction One(MethodDefinition method, string declaringType, string name)
        {
            Instruction[] calls = method.Body.Instructions.Where(i => IsCall(i, declaringType, name)).ToArray();
            if (calls.Length != 1) throw new PatchException(method.FullName + ": expected one call of " + declaringType + "::" + name + ", found " + calls.Length);
            return calls[0];
        }

        private static TypeDefinition Resolve(TypeReference type)
        {
            TypeDefinition d;
            try
            {
                d = type.Resolve();
            }
            catch (AssemblyResolutionException ex)
            {
                throw new PatchException("cannot resolve " + type.FullName + ": " + ex.Message);
            }
            return d ?? throw new PatchException("cannot resolve " + type.FullName);
        }

        private static TypeDefinition BaseNamed(TypeDefinition type, string fullName)
        {
            for (TypeReference t = type.BaseType; t != null;)
            {
                TypeDefinition d = Resolve(t);
                if (d.FullName == fullName) return d;
                t = d.BaseType;
            }
            throw new PatchException(type.FullName + " does not derive from " + fullName);
        }

        /// <summary>The public getter of the instance property <paramref name="name"/> of <paramref name="type"/> (of <paramref name="returnType"/> when given).</summary>
        private static MethodDefinition Getter(TypeDefinition type, string name, string returnType)
        {
            PropertyDefinition p = type.Properties.SingleOrDefault(x => x.Name == name && !x.HasParameters);
            MethodDefinition get = p?.GetMethod;
            if (get == null || get.IsStatic || !get.IsPublic || (returnType != null && get.ReturnType.FullName != returnType))
                throw new PatchException(type.FullName + "." + name + (returnType != null ? " (" + returnType + ")" : "") + " has no public instance getter");
            return get;
        }

        /// <summary>The public setter of the instance property <paramref name="name"/> of <paramref name="type"/>.</summary>
        private static MethodDefinition Setter(TypeDefinition type, string name)
        {
            PropertyDefinition p = type.Properties.SingleOrDefault(x => x.Name == name && !x.HasParameters);
            MethodDefinition set = p?.SetMethod;
            if (set == null || set.IsStatic || !set.IsPublic) throw new PatchException(type.FullName + "." + name + " has no public instance setter");
            return set;
        }
    }
}
