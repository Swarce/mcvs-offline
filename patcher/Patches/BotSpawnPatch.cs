using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'botspawn' patch of Game.dll (build 35; the owner's build-34 log on the Galaxy S22: the GS World spawned its 7 bots in
    /// one 5.7 s stall of the game thread, of which the logs explained 1.9 s: 7 reads of the human's profile text, 1336 ms, and 28
    /// CRM table restores, 482 ms).
    /// <para>
    /// <c>GameServerComponent.CloseRoom</c> (an async method; its continuation runs on the game thread) ends with
    /// <c>while (multiplayer.Bots.Count() &lt; n) gameMatchmakingComponent.SpawnBot();</c>. <c>SpawnBot</c> picks a connected human
    /// and calls <c>MultiplayerComponent.CreateBotWithProfile(human, ...)</c>, which makes the bot's Player object from its template
    /// file, then its profile object from <c>GetProfileTemplate(human.Profile)</c> = <c>human.Profile.GameProfileSection.GetTemplate()</c>:
    /// <c>TemplateReader.FromStream(UTF-8 bytes of ProfileString, "DefaultProfile.tx").ReadDefaultTemplate()</c>, a fresh parse of the
    /// human's whole profile text (~620,000 characters on an unlock-all profile) for every bot. The new <c>TObject</c> becomes the
    /// bot's profile object's template (<c>GameObject.Create</c> → <c>template.ToObject&lt;GameObject&gt;</c>; the object keeps it as
    /// its <c>Template</c>), so each bot needs a tree of its own.
    /// </para>
    /// Two changes:
    /// <list type="number">
    /// <item><b>One read per room.</b> In <c>GetProfileTemplate</c> the <c>callvirt GameProfileSection::GetTemplate()</c> becomes
    /// <c>call McvsBotSpawn.ProfileTemplate(section)</c> (the same stack shape):
    /// <code>
    /// internal static TObject ProfileTemplate(GameProfileSection section)
    /// {
    ///     object key = null;                       // GameDataHooks.BotProfileKey: the section's ProfileString, or null (the game's read)
    ///     if (!hooksMissing) { try { key = ForwardKey(section); } catch { hooksMissing = true; } }
    ///     TObject kept;                            // master is read once (Mark clears it from any thread)
    ///     if (key != null &amp;&amp; key == McvsBotSpawn.key &amp;&amp; section == McvsBotSpawn.section &amp;&amp; (kept = master) != null)
    ///         return (TObject)kept.Copy();         // Mark(TemplateCopy) first
    ///     TObject t = section.GetTemplate();       // the game's read; Mark(TemplateRead) first
    ///     if (key != null &amp;&amp; t != null)
    ///     {
    ///         if (AnyBase(t)) Mark(TemplateRefused);              // a declared base anywhere in the tree: not kept
    ///         else { master = t; McvsBotSpawn.key = key; McvsBotSpawn.section = section; t = (TObject)t.Copy(); }
    ///     }
    ///     return t;
    /// }
    /// </code>
    /// The key is the very string object <c>GetTemplate</c> reads, and the hook gives one only inside a room's spawns on the room's
    /// thread, with settings <c>embedded.bots.fastSpawn</c> true and a text without an <c>@layers</c> directive. The kept read
    /// (<c>master</c>) is never handed out: every bot, the first included, gets <c>TNode.Copy()</c> of it, the game's own deep copy
    /// (a <c>MemberwiseClone</c> of each node with a new child list and a new annotations dictionary; the 'templates' patch makes
    /// the copies of objects linear, arrays keep <c>TArray.Add</c>'s scan). Why a copy equals a new read of the same text: <c>JsonTemplateReader</c>'s result is a function of the text alone
    /// except for declared bases (<c>@base</c>: <c>DeclaredBase</c> points at a TemplateManager template or at the read's own local
    /// template, and with hot reloading it subscribes to its events) and layers (<c>@layers</c>: layer files read, merged and
    /// released from the TemplateManager); a tree without any <c>DeclaredBase</c> (<c>AnyBase</c> walks it) from a text without
    /// <c>@layers</c> has neither, and its values are immutable (interned strings, boxed primitives), so a copy holds the same
    /// nodes, names, values, order, parents and annotations, sharing nothing mutable with another bot. The cache is emptied at the
    /// start and at the end of every room and when <c>CloseRoom</c>'s catch runs (<c>Mark</c> 0, 3 and 21), so a later room (a new match, a changed profile) reads again; a section
    /// whose text changed is a new key (a new string object).</item>
    /// <item><b>Timing.</b> <c>ldc.i4.s point; call McvsBotSpawn.Mark(int32)</c> (stack-neutral) at the points
    /// <see cref="McvsOffline.Patcher.Patches.BotSpawnPatch"/>'s constants name: in <c>CloseRoom</c>'s state machine before
    /// <c>RemoveExtraHumans()</c> (the room begins), before the spawn loop, before and after <c>BalanceTeams()</c> (the room ends),
    /// at the start of <c>CloseRoom</c>'s own <c>catch (Exception) {}</c> (an exception ended the room);
    /// <c>SpawnBot</c>'s first instruction and after its <c>CreateBotWithProfile</c> call; in <c>CreateBotWithProfile</c> its first
    /// instruction and around its calls (the Player object, the profile template, the profile object, InitPlayer, AllSignatures,
    /// the two FinishCreate, InitBotPlayer, OnPlayerListChanged; build 38: the profile's FedId set by reflection, and the three
    /// GetSignature*List calls with their picks after AllSignatures). <c>GameDataHooks.BotSpawnMark</c> charges the time between two
    /// marks to the phase the first one started and writes one line per room.</item>
    /// </list>
    /// Both go through [NoInlining] forwarders into McvsOffline.Server.dll with one <c>hooksMissing</c> latch: without the server
    /// DLL (or after a failing call) <c>Mark</c> does nothing and <c>ProfileTemplate</c> is the game's read. Every changed method,
    /// and <c>GameProfileSection.GetTemplate</c> which the equivalence reads, is checked against its IL fingerprint first (the same
    /// on Android 1.17.32 and Steam 1.17.30); the Gameloft.Templates members it relies on are checked by the tests on both builds.
    /// </summary>
    public sealed class BotSpawnPatch : IlPatch
    {
        public const string ServerComponentType = "Game.GameServerComponent";
        public const string MatchmakingType = "Game.GameMatchmakingComponent";
        public const string MultiplayerType = "Game.MultiplayerComponent";
        public const string SectionType = "Game.GameProfileSection";
        public const string NodeType = "Gameloft.Templates.TNode";
        public const string ObjectType = "Gameloft.Templates.TObject";
        public const string GameObjectType = "Gameloft.Engine.GameObject";
        public const string ProfileType = "Game.PlayerProfileComponent";
        public const string HelperNamespace = "Game";
        public const string HelperType = "McvsBotSpawn";
        public const string HooksType = "McvsOffline.GameDataHooks";
        public const string MarkHook = "BotSpawnMark";
        public const string KeyHook = "BotProfileKey";

        public const string CloseRoomFingerprint = "1cbfb57d0f8d05d6a8ee9e9ef06a3211a9052bbab0b0764b52c5dd9028432d36";
        public const string PcCloseRoomFingerprint = CloseRoomFingerprint;
        public const string SpawnBotFingerprint = "4daa45f2c32256496890ddcc8efdca2cf963d05320c5c9a41a0740a11c297b9a";
        public const string PcSpawnBotFingerprint = SpawnBotFingerprint;
        public const string CreateBotFingerprint = "de5dd8d3d934c80980ff37e838511c99f1aeb6c96df155d59f3fb591fa7215f9";
        public const string PcCreateBotFingerprint = CreateBotFingerprint;
        public const string GetProfileTemplateFingerprint = "7850f7d1fb5670860f923260bd93464f62f3d6cb8516ee74ad92ddba17df0532";
        public const string PcGetProfileTemplateFingerprint = GetProfileTemplateFingerprint;
        /// <summary><c>GameProfileSection.GetTemplate()</c>, which the equivalence argument reads (not changed).</summary>
        public const string GetTemplateFingerprint = "7698a17324437e12ca97e5bb1db3951ceca4250f2d7f6caa3ad23cc68eafefab";
        public const string PcGetTemplateFingerprint = GetTemplateFingerprint;

        /// <summary>
        /// <see cref="TemplatesPatch.Combined"/> of <see cref="TemplatesReliedOn"/>: the Gameloft.Templates methods the equivalence
        /// argument reads (the reader's Load, ReadTemplate, BindNodes and BindBase; TNode's Copy, CopyNode, Add, DeclaredBase, Nodes and
        /// its IEnumerable; TArray.Add; TValue.Value's setter), as shipped (the same on both builds). This patch is in Game.dll, so
        /// the tests check them on both builds' originals ('templates' makes Copy and Add linear and is checked on its own).
        /// </summary>
        public const string TemplatesReliedOnFingerprint = "473076c94087b1549fc6e2b01b7bb38a008c4219e7d83f4de8fb44a6dab82785";

        /// <summary>The methods behind <see cref="TemplatesReliedOnFingerprint"/>, in a fixed order; a missing one is a <see cref="PatchException"/>.</summary>
        public static List<MethodDefinition> TemplatesReliedOn(ModuleDefinition templates)
        {
            TypeDefinition reader = RequireType(templates, "Gameloft.Templates.JsonTemplateReader"), node = RequireType(templates, NodeType),
                           array = RequireType(templates, "Gameloft.Templates.TArray"), value = RequireType(templates, "Gameloft.Templates.TValue");
            return new List<MethodDefinition>
            {
                RequireMethod(reader, "Load", m => !m.HasParameters, "Load()"),
                RequireMethod(reader, "ReadTemplate", m => m.Parameters.Count == 1, "ReadTemplate(JProperty)"),
                RequireMethod(reader, "BindNodes", m => m.Parameters.Count == 2, "BindNodes(TNode, TNode)"),
                RequireMethod(reader, "BindBase", m => m.Parameters.Count == 2, "BindBase(TNode, string)"),
                RequireMethod(node, "Copy", m => !m.HasParameters, "Copy()"),
                RequireMethod(node, "CopyNode", m => !m.HasParameters, "CopyNode()"),
                RequireMethod(node, "Add", m => m.Parameters.Count == 2, "Add(TNode, bool)"),
                RequireMethod(node, "get_DeclaredBase", m => !m.HasParameters, "get_DeclaredBase()"),
                RequireMethod(node, "set_DeclaredBase", m => m.Parameters.Count == 1, "set_DeclaredBase(TNode)"),
                RequireMethod(node, "Nodes", m => !m.HasParameters, "Nodes()"),
                RequireMethod(node, "System.Collections.IEnumerable.GetEnumerator", m => !m.HasParameters, "IEnumerable.GetEnumerator()"),
                RequireMethod(array, "Add", m => m.Parameters.Count == 2, "Add(TNode, bool)"),
                RequireMethod(value, "set_Value", m => m.Parameters.Count == 1, "set_Value(object)"),
            };
        }

        // The points (GameDataHooks.BotMark*: the same numbers, a test checks).
        public const int MarkRoomBegin = 0;
        public const int MarkLoop = 1;
        public const int MarkBalance = 2;
        public const int MarkRoomEnd = 3;
        public const int MarkBotBegin = 4;
        public const int MarkBotEnd = 5;
        public const int MarkCreate = 6;
        public const int MarkPlayerObject = 7;
        public const int MarkCreateRest = 8;
        public const int MarkTemplate = 9;
        public const int MarkTemplateRead = 10;
        public const int MarkTemplateCheck = 11;
        public const int MarkTemplateCopy = 12;
        public const int MarkTemplateRefused = 13;
        public const int MarkProfileObject = 14;
        public const int MarkInitPlayer = 15;
        public const int MarkSignatures = 16;
        public const int MarkPlayerFinish = 17;
        public const int MarkProfileFinish = 18;
        public const int MarkInitBot = 19;
        public const int MarkListChanged = 20;
        /// <summary>
        /// Review fix: the first instruction of <c>CloseRoom</c>'s own <c>catch (Exception) {}</c> (after its <c>pop</c>): an exception
        /// between the room's begin and end (in <c>SpawnBot</c>, <c>CreateBotWithProfile</c> or <c>BalanceTeams</c>) ends the room
        /// there, so the kept read is dropped and no later bot of that thread counts into a room that is over.
        /// </summary>
        public const int MarkRoomFailed = 21;
        /// <summary>
        /// Build 38 (the owner's build-37 log: "the rest of CreateBotWithProfile" was 1424 ms with generated profiles and 75 ms without):
        /// before <c>typeof(PlayerProfileComponent).GetFieldOrProperty("FedId")</c> (its <c>ldstr "FedId"</c>), the profile's FedId set
        /// by reflection; <see cref="MarkCreateRest"/> follows its <c>SetValue</c>.
        /// </summary>
        public const int MarkFedId = 22;
        /// <summary>
        /// Build 38: right after <c>AllSignatures</c> (in place of build 35's <see cref="MarkCreateRest"/> there), the three
        /// <c>GetSignature*List()</c> calls and their picks (where a bot's first <c>GetDatabase()</c> may build its profile
        /// database when AllSignatures did not); <see cref="MarkCreateRest"/> follows <c>set_KillSignatureSoundId</c>.
        /// </summary>
        public const int MarkSignatureLists = 23;

        public override string Id => "botspawn";

        public override string AssemblyFile => "Game.dll";

        public override string Description => "bot spawn: the bots of one room share one read of the human's profile text, each with its own copy (MultiplayerComponent.GetProfileTemplate), and the room's spawns are timed per phase (GameServerComponent.CloseRoom, GameMatchmakingComponent.SpawnBot, MultiplayerComponent.CreateBotWithProfile; Game.dll)";

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string closePrint = ForBuild(context, CloseRoomFingerprint, PcCloseRoomFingerprint);
            string spawnPrint = ForBuild(context, SpawnBotFingerprint, PcSpawnBotFingerprint);
            string createPrint = ForBuild(context, CreateBotFingerprint, PcCreateBotFingerprint);
            string templatePrint = ForBuild(context, GetProfileTemplateFingerprint, PcGetProfileTemplateFingerprint);
            string getTemplatePrint = ForBuild(context, GetTemplateFingerprint, PcGetTemplateFingerprint);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Game.dll is already patched: run the patcher on your original game files");
            TypeDefinition serverComponent = RequireType(module, ServerComponentType);
            TypeDefinition matchmaking = RequireType(module, MatchmakingType);
            TypeDefinition multiplayer = RequireType(module, MultiplayerType);
            TypeDefinition section = RequireType(module, SectionType);

            MethodDefinition closeRoom = StateMachine(serverComponent, "CloseRoom");
            RequireFingerprint(closeRoom, closePrint, "GameServerComponent.CloseRoom state machine");
            MethodDefinition spawnBot = RequireMethod(matchmaking, "SpawnBot", m => !m.IsStatic && !m.HasParameters, "SpawnBot()");
            RequireFingerprint(spawnBot, spawnPrint, "GameMatchmakingComponent.SpawnBot()");
            MethodDefinition createBot = RequireMethod(multiplayer, "CreateBotWithProfile", m => !m.IsStatic && m.Parameters.Count == 8, "CreateBotWithProfile(8 parameters)");
            RequireFingerprint(createBot, createPrint, "MultiplayerComponent.CreateBotWithProfile");
            MethodDefinition profileTemplate = RequireMethod(multiplayer, "GetProfileTemplate", m => !m.IsStatic && m.Parameters.Count == 1, "GetProfileTemplate(profile)");
            RequireFingerprint(profileTemplate, templatePrint, "MultiplayerComponent.GetProfileTemplate");
            MethodDefinition getTemplate = RequireMethod(section, "GetTemplate", m => !m.IsStatic && !m.HasParameters, "TObject GetTemplate()");
            RequireFingerprint(getTemplate, getTemplatePrint, "GameProfileSection.GetTemplate");

            // CloseRoom: ... callvirt RemoveExtraHumans; ...; callvirt UpdateBotsWithRoomInfo; stloc; br loop-condition; [ldloc; callvirt
            // SpawnBot; pop;] condition; ldarg.0; ldfld <>4__this; callvirt BalanceTeams
            var close = closeRoom.Body.Instructions;
            Instruction removeExtra = One(closeRoom, ServerComponentType, "RemoveExtraHumans");
            Instruction update = One(closeRoom, ServerComponentType, "UpdateBotsWithRoomInfo");
            Instruction spawnCall = One(closeRoom, MatchmakingType, "SpawnBot");
            // The method has a second BalanceTeams (another branch): this one is the first call after the loop.
            Instruction balance = close.Skip(Index(close, spawnCall)).FirstOrDefault(i => IsCall(i, ServerComponentType, "BalanceTeams"));
            if (balance == null) throw new PatchException(closeRoom.FullName + ": no BalanceTeams after the bot loop:\n" + Dump(closeRoom));
            Instruction removeStart = ThisCallStart(closeRoom, removeExtra);
            Instruction balanceStart = ThisCallStart(closeRoom, balance);
            Instruction loopBranch = update.Next?.Next;
            Instruction loopBack = balanceStart.Previous;
            Instruction body = spawnCall.Previous;
            // CloseRoom's own try { ... } catch (Exception) { } around the whole method (the innermost catch around the loop; the
            // state machine's outer catch is the builder's SetException): its handler is "pop; leave".
            ExceptionHandler roomCatch = closeRoom.Body.ExceptionHandlers
                .Where(h => h.HandlerType == ExceptionHandlerType.Catch && h.CatchType != null && h.CatchType.FullName == "System.Exception" &&
                            Index(close, h.TryStart) <= Index(close, spawnCall) && Index(close, spawnCall) < Index(close, h.TryEnd))
                .OrderBy(h => Index(close, h.TryEnd) - Index(close, h.TryStart)).FirstOrDefault();
            if (roomCatch == null || roomCatch.HandlerStart.OpCode != OpCodes.Pop || roomCatch.HandlerStart.Next == null ||
                (roomCatch.HandlerStart.Next.OpCode != OpCodes.Leave_S && roomCatch.HandlerStart.Next.OpCode != OpCodes.Leave) ||
                Index(close, roomCatch.TryStart) > Index(close, removeStart) || Index(close, roomCatch.TryEnd) <= Index(close, balance))
                throw new PatchException(closeRoom.FullName + ": its catch (Exception) around the bot loop is not where the fingerprint says:\n" + Dump(closeRoom));
            Instruction catchStart = roomCatch.HandlerStart;
            if (!(update.Next != null && IsStloc(update.Next) && loopBranch != null && (loopBranch.OpCode == OpCodes.Br_S || loopBranch.OpCode == OpCodes.Br) &&
                  loopBranch.Next == body && spawnCall.Next != null && spawnCall.Next.OpCode == OpCodes.Pop && loopBranch.Operand == spawnCall.Next.Next &&
                  loopBack != null && (loopBack.OpCode == OpCodes.Blt_S || loopBack.OpCode == OpCodes.Blt) && loopBack.Operand == body &&
                  Index(close, removeStart) < Index(close, update) && balance.Next != null))
                throw new PatchException(closeRoom.FullName + ": the bot loop is not where the fingerprint says:\n" + Dump(closeRoom));

            // SpawnBot: ...; callvirt CreateBotWithProfile; ret
            Instruction createCall = One(spawnBot, MultiplayerType, "CreateBotWithProfile");
            if (createCall.Next == null || createCall.Next.OpCode != OpCodes.Ret)
                throw new PatchException(spawnBot.FullName + ": CreateBotWithProfile is not its last call:\n" + Dump(spawnBot));

            // CreateBotWithProfile: the timed calls, in this order.
            Instruction fromFile = One(createBot, GameObjectType, "AddGameObjectFromFile");
            Instruction templateCall = One(createBot, MultiplayerType, "GetProfileTemplate");
            Instruction addObject = One(createBot, GameObjectType, "AddGameObject");
            Instruction initPlayer = One(createBot, "Game.PlayerComponent", "InitPlayer");
            Instruction signatures = One(createBot, "Game.CheatsComponent", "AllSignatures");
            Instruction[] finishes = createBot.Body.Instructions.Where(i => IsCall(i, GameObjectType, "FinishCreate")).ToArray();
            Instruction initBot = One(createBot, MultiplayerType, "InitBotPlayer");
            Instruction listChanged = One(createBot, MultiplayerType, "OnPlayerListChanged");
            var created = createBot.Body.Instructions;
            Instruction[] order = { fromFile, templateCall, addObject, initPlayer, signatures, finishes.ElementAtOrDefault(0), finishes.ElementAtOrDefault(1), initBot, listChanged };
            if (finishes.Length != 2 || order.Zip(order.Skip(1), (a, b) => Index(created, a) < Index(created, b)).Any(ok => !ok) || createBot.Body.HasExceptionHandlers)
                throw new PatchException(createBot.FullName + ": the timed calls are not where the fingerprint says:\n" + Dump(createBot));
            // Build 38: the FedId set (ldtoken PlayerProfileComponent; call GetTypeFromHandle; ldstr "FedId"; ...; callvirt
            // FieldOrPropertyInfo::SetValue) between AddGameObject and InitPlayer, and the three signature lists right after
            // AllSignatures (ldloc; callvirt GetSignatureBackgroundsList ... callvirt set_KillSignatureSoundId) before the first FinishCreate.
            Instruction[] fedIds = created.Where(i => i.OpCode == OpCodes.Ldstr && (i.Operand as string) == "FedId").ToArray();
            Instruction setValue = One(createBot, "Gameloft.Util.FieldOrPropertyInfo", "SetValue");
            Instruction backgrounds = One(createBot, ProfileType, "GetSignatureBackgroundsList");
            Instruction avatars = One(createBot, ProfileType, "GetSignatureAvatarsList");
            Instruction sounds = One(createBot, ProfileType, "GetSignatureSoundsList");
            Instruction soundSet = One(createBot, ProfileType, "set_KillSignatureSoundId");
            Instruction fedId = fedIds.Length == 1 ? fedIds[0] : null;
            Instruction[] inner = { addObject, fedId, setValue, initPlayer, signatures, backgrounds, avatars, sounds, soundSet, finishes[0] };
            if (fedId == null || fedId.Previous == null || !IsCall(fedId.Previous, "System.Type", "GetTypeFromHandle") || fedId.Previous.Previous == null ||
                fedId.Previous.Previous.OpCode != OpCodes.Ldtoken || inner.Zip(inner.Skip(1), (a, b) => Index(created, a) < Index(created, b)).Any(ok => !ok) ||
                signatures.Next == null || backgrounds.Previous != signatures.Next || !IsLdloc(signatures.Next) ||
                PatchSites.BranchesTo(createBot.Body, signatures.Next).Count > 0 || PatchSites.BranchesTo(createBot.Body, fedId.Previous.Previous).Count > 0)
                throw new PatchException(createBot.FullName + ": the FedId set or the signature lists are not where the fingerprint says:\n" + Dump(createBot));
            Instruction fedIdStart = fedId.Previous.Previous;

            // GetProfileTemplate: ...; ldarg.1; callvirt get_GameProfileSection; callvirt GameProfileSection::GetTemplate(); ret
            Instruction readSite = One(profileTemplate, SectionType, "GetTemplate");
            if (readSite.OpCode != OpCodes.Callvirt || readSite.Next == null || readSite.Next.OpCode != OpCodes.Ret ||
                !IsCall(readSite.Previous, "Game.PlayerProfileComponent", "get_GameProfileSection"))
                throw new PatchException(profileTemplate.FullName + ": the section's read is not where the fingerprint says:\n" + Dump(profileTemplate));
            var getTemplateRef = (MethodReference)readSite.Operand;

            // ---- references
            TypeSystem ts = module.TypeSystem;
            TypeReference objectRef = profileTemplate.ReturnType;
            TypeDefinition objectDef = Resolve(objectRef, ObjectType);
            if (objectDef.BaseType == null || objectDef.BaseType.FullName != NodeType)
                throw new PatchException(ObjectType + " does not derive from " + NodeType);
            TypeReference nodeRef = module.ImportReference(objectDef.BaseType);
            MethodReference declaredBase = NodeMethod(module, nodeRef, "get_DeclaredBase");
            MethodReference copy = NodeMethod(module, nodeRef, "Copy");
            TypeReference enumerable = PatchSites.CorlibType(module, "System.Collections", "IEnumerable");
            TypeReference enumerator = PatchSites.CorlibType(module, "System.Collections", "IEnumerator");
            MethodReference getEnumerator = CorlibMethod(module, enumerable, "GetEnumerator", true, enumerator);
            MethodReference moveNext = CorlibMethod(module, enumerator, "MoveNext", true, ts.Boolean);
            MethodReference current = CorlibMethod(module, enumerator, "get_Current", true, ts.Object);
            if (!Resolve(nodeRef, NodeType).Interfaces.Any(i => i.InterfaceType.FullName == "System.Collections.IEnumerable"))
                throw new PatchException(NodeType + " does not implement System.Collections.IEnumerable");
            MethodReference markHook = ImportServerMethod(module, context, HooksType, MarkHook, "System.Void", "System.Int32");
            MethodReference keyHook = ImportServerMethod(module, context, HooksType, KeyHook, "System.Object", "System.Object");

            // ---- the helper type
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            // private static bool hooksMissing;   (set once a call to McvsOffline.Server.dll failed: the game's code from then on)
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            var master = new FieldDefinition("master", FieldAttributes.Private | FieldAttributes.Static, objectRef);
            var key = new FieldDefinition("key", FieldAttributes.Private | FieldAttributes.Static, ts.Object);
            var keySection = new FieldDefinition("section", FieldAttributes.Private | FieldAttributes.Static, section);
            helper.Fields.Add(hooksMissing);
            helper.Fields.Add(master);
            helper.Fields.Add(key);
            helper.Fields.Add(keySection);
            MethodDefinition forwardMark = PatchSites.Forwarder(helper, "ForwardMark", ts.Void, markHook, ts.Int32);
            MethodDefinition forwardKey = PatchSites.Forwarder(helper, "ForwardKey", ts.Object, keyHook, ts.Object);
            MethodDefinition mark = MarkHelper(helper, hooksMissing, master, key, keySection, forwardMark);
            MethodDefinition anyBase = AnyBaseHelper(helper, nodeRef, declaredBase, getEnumerator, moveNext, current);
            MethodDefinition read = ProfileTemplateHelper(helper, section, objectRef, hooksMissing, master, key, keySection, forwardKey, mark, anyBase,
                                                          getTemplateRef, copy);

            // ---- change 1: the read (same stack shape: the section in, a TObject out)
            readSite.OpCode = OpCodes.Call;
            readSite.Operand = read;

            // ---- change 2: the marks
            MarkBefore(closeRoom, removeStart, MarkRoomBegin, mark);
            MarkBefore(closeRoom, loopBranch, MarkLoop, mark);
            MarkBefore(closeRoom, balanceStart, MarkBalance, mark);
            MarkAfter(closeRoom, balance, MarkRoomEnd, mark);
            MarkAfter(closeRoom, catchStart, MarkRoomFailed, mark);

            MarkBefore(spawnBot, spawnBot.Body.Instructions[0], MarkBotBegin, mark);
            MarkAfter(spawnBot, createCall, MarkBotEnd, mark);

            MarkBefore(createBot, createBot.Body.Instructions[0], MarkCreate, mark);
            MarkBefore(createBot, fromFile, MarkPlayerObject, mark);
            MarkAfter(createBot, fromFile, MarkCreateRest, mark);
            MarkBefore(createBot, templateCall, MarkTemplate, mark);
            MarkAfter(createBot, templateCall, MarkCreateRest, mark);
            MarkBefore(createBot, addObject, MarkProfileObject, mark);
            MarkAfter(createBot, addObject, MarkCreateRest, mark);
            MarkBefore(createBot, fedIdStart, MarkFedId, mark);
            MarkAfter(createBot, setValue, MarkCreateRest, mark);
            MarkBefore(createBot, initPlayer, MarkInitPlayer, mark);
            MarkAfter(createBot, initPlayer, MarkCreateRest, mark);
            MarkBefore(createBot, signatures, MarkSignatures, mark);
            MarkAfter(createBot, signatures, MarkSignatureLists, mark);
            MarkAfter(createBot, soundSet, MarkCreateRest, mark);
            MarkBefore(createBot, finishes[0], MarkPlayerFinish, mark);
            MarkBefore(createBot, finishes[1], MarkProfileFinish, mark);
            MarkBefore(createBot, initBot, MarkInitBot, mark);
            MarkBefore(createBot, listChanged, MarkListChanged, mark);
            MarkAfter(createBot, listChanged, MarkCreateRest, mark);

            context.Notes.Add(profileTemplate.FullName + ": the human's profile text is read once per room and every bot gets its own TNode.Copy() of that read " +
                              "(" + HelperNamespace + "." + HelperType + ".ProfileTemplate, " + HooksType + "." + KeyHook + "; settings embedded.bots.fastSpawn)");
            context.Notes.Add(closeRoom.DeclaringType.DeclaringType.Name + ".CloseRoom, " + matchmaking.Name + ".SpawnBot and " + multiplayer.Name +
                              ".CreateBotWithProfile: their bot spawns are timed per phase (" + HelperNamespace + "." + HelperType + ".Mark, " + HooksType + "." + MarkHook + ")");
        }

        /// <summary>The MoveNext of the one async method <paramref name="name"/> of <paramref name="type"/>.</summary>
        private static MethodDefinition StateMachine(TypeDefinition type, string name)
        {
            MethodDefinition method = RequireMethod(type, name, m => m.CustomAttributes.Any(a => a.AttributeType.Name == "AsyncStateMachineAttribute"), "async method");
            CustomAttribute attribute = method.CustomAttributes.Single(a => a.AttributeType.Name == "AsyncStateMachineAttribute");
            TypeDefinition machine = (attribute.ConstructorArguments[0].Value as TypeReference)?.Resolve();
            if (machine == null || machine.DeclaringType != type) throw new PatchException(method.FullName + ": its state machine type was not found");
            return RequireMethod(machine, "MoveNext", m => !m.IsStatic && !m.HasParameters, "MoveNext()");
        }

        /// <summary>The one call of <paramref name="declaringType"/>::<paramref name="name"/> in <paramref name="method"/>.</summary>
        private static Instruction One(MethodDefinition method, string declaringType, string name)
        {
            Instruction[] calls = method.Body.Instructions.Where(i => IsCall(i, declaringType, name)).ToArray();
            if (calls.Length != 1) throw new PatchException(method.FullName + ": expected one call of " + declaringType + "::" + name + ", found " + calls.Length);
            return calls[0];
        }

        /// <summary>The <c>ldarg.0; ldfld &lt;&gt;4__this</c> that loads the target of <paramref name="call"/> in a state machine.</summary>
        private static Instruction ThisCallStart(MethodDefinition method, Instruction call)
        {
            Instruction field = call.Previous, load = field?.Previous;
            if (load == null || load.OpCode != OpCodes.Ldarg_0 || field.OpCode != OpCodes.Ldfld || !(field.Operand is FieldReference f) || f.Name != "<>4__this")
                throw new PatchException(method.FullName + ": the call at IL_" + call.Offset.ToString("x4") + " is not on <>4__this:\n" + Dump(method));
            return load;
        }

        private static bool IsLdloc(Instruction i)
        {
            Code c = i.OpCode.Code;
            return c == Code.Ldloc || c == Code.Ldloc_S || c == Code.Ldloc_0 || c == Code.Ldloc_1 || c == Code.Ldloc_2 || c == Code.Ldloc_3;
        }

        private static bool IsStloc(Instruction i)
        {
            Code c = i.OpCode.Code;
            return c == Code.Stloc || c == Code.Stloc_S || c == Code.Stloc_0 || c == Code.Stloc_1 || c == Code.Stloc_2 || c == Code.Stloc_3;
        }

        private static int Index(Mono.Collections.Generic.Collection<Instruction> code, Instruction i)
        {
            return i == null ? -1 : code.IndexOf(i);
        }

        private static TypeDefinition Resolve(TypeReference type, string expected)
        {
            TypeDefinition resolved;
            try
            {
                resolved = type.Resolve();
            }
            catch (AssemblyResolutionException ex)
            {
                throw new PatchException("cannot resolve " + expected + ": " + ex.Message);
            }
            if (resolved == null || resolved.FullName != expected) throw new PatchException("cannot resolve " + expected + " (found " + type.FullName + ")");
            return resolved;
        }

        /// <summary>An instance method of TNode without parameters that returns a TNode, checked to exist.</summary>
        private static MethodReference NodeMethod(ModuleDefinition module, TypeReference node, string name)
        {
            var reference = new MethodReference(name, node, node) { HasThis = true };
            MethodDefinition resolved;
            try
            {
                resolved = reference.Resolve();
            }
            catch (AssemblyResolutionException ex)
            {
                throw new PatchException("cannot resolve " + NodeType + "::" + name + ": " + ex.Message);
            }
            if (resolved == null || resolved.IsStatic || !resolved.IsPublic) throw new PatchException(NodeType + " has no public " + name + "()");
            return module.ImportReference(reference);
        }

        /// <summary><c>ldc.i4.s point; call Mark</c> before <paramref name="at"/>; every branch to <paramref name="at"/> now runs it too.</summary>
        private static void MarkBefore(MethodDefinition method, Instruction at, int point, MethodDefinition mark)
        {
            PatchSites.InsertBeforeRetargeted(method, at, new[] { Instruction.Create(OpCodes.Ldc_I4_S, (sbyte)point), Instruction.Create(OpCodes.Call, mark) });
        }

        /// <summary><c>ldc.i4.s point; call Mark</c> right after <paramref name="at"/> (only the path through it; a branch to the next instruction skips it).</summary>
        private static void MarkAfter(MethodDefinition method, Instruction at, int point, MethodDefinition mark)
        {
            Instruction next = at.Next;
            if (next == null || method.Body.ExceptionHandlers.Any(h => h.TryStart == next || h.TryEnd == next || h.HandlerStart == next || h.HandlerEnd == next ||
                                                                       h.FilterStart == next))
                throw new PatchException(method.FullName + ": IL_" + at.Offset.ToString("x4") + " ends a protected region, no mark after it");
            ILProcessor il = method.Body.GetILProcessor();
            Instruction load = Instruction.Create(OpCodes.Ldc_I4_S, (sbyte)point), call = Instruction.Create(OpCodes.Call, mark);
            il.InsertAfter(at, load);
            il.InsertAfter(load, call);
            PatchSites.FixShortBranches(method);
        }

        /// <summary>
        /// <code>
        /// internal static void Mark(int point)
        /// {
        ///     if (point == 0 || point == 3 || point == 21) { master = null; key = null; section = null; }   // a room begins, ends or failed: nothing kept
        ///     if (!hooksMissing) { try { ForwardMark(point); } catch { hooksMissing = true; } }
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition MarkHelper(TypeDefinition helper, FieldDefinition hooksMissing, FieldDefinition master, FieldDefinition key,
                                                   FieldDefinition section, MethodDefinition forward)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("Mark", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Void);
            method.Parameters.Add(new ParameterDefinition("point", ParameterAttributes.None, ts.Int32));
            ILProcessor il = method.Body.GetILProcessor();
            Instruction clear = il.Create(OpCodes.Ldnull);
            Instruction forwardStart = il.Create(OpCodes.Ldsfld, hooksMissing);
            Instruction ret = il.Create(OpCodes.Ret);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Brfalse_S, clear);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4_3);
            il.Emit(OpCodes.Beq_S, clear);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4_S, (sbyte)MarkRoomFailed);
            il.Emit(OpCodes.Bne_Un_S, forwardStart);
            il.Append(clear);
            il.Emit(OpCodes.Stsfld, master);
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Stsfld, key);
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Stsfld, section);
            il.Append(forwardStart);
            il.Emit(OpCodes.Brtrue_S, ret);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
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

        /// <summary>
        /// <code>
        /// private static bool AnyBase(TNode node)
        /// {
        ///     if (node.DeclaredBase != null) return true;
        ///     IEnumerator e = ((IEnumerable)node).GetEnumerator();       // TNode's own: its children (the List's enumerator)
        ///     while (e.MoveNext()) if (AnyBase((TNode)e.Current)) return true;
        ///     return false;
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition AnyBaseHelper(TypeDefinition helper, TypeReference node, MethodReference declaredBase, MethodReference getEnumerator,
                                                      MethodReference moveNext, MethodReference current)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("AnyBase", MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Boolean);
            method.Parameters.Add(new ParameterDefinition("node", ParameterAttributes.None, node));
            method.Body.Variables.Add(new VariableDefinition(getEnumerator.ReturnType));
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction yes = il.Create(OpCodes.Ldc_I4_1);
            Instruction no = il.Create(OpCodes.Ldc_I4_0);
            Instruction loop = il.Create(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Callvirt, declaredBase);
            il.Emit(OpCodes.Brtrue_S, yes);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Callvirt, getEnumerator);
            il.Emit(OpCodes.Stloc_0);
            il.Append(loop);
            il.Emit(OpCodes.Callvirt, moveNext);
            il.Emit(OpCodes.Brfalse_S, no);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Callvirt, current);
            il.Emit(OpCodes.Castclass, node);
            il.Emit(OpCodes.Call, method);
            il.Emit(OpCodes.Brfalse_S, loop);
            il.Append(yes);
            il.Emit(OpCodes.Ret);
            il.Append(no);
            il.Emit(OpCodes.Ret);
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>The helper the patched <c>GetProfileTemplate</c> calls (see the class comment for its C#).</summary>
        private static MethodDefinition ProfileTemplateHelper(TypeDefinition helper, TypeDefinition section, TypeReference tobject, FieldDefinition hooksMissing,
                                                              FieldDefinition master, FieldDefinition key, FieldDefinition keySection, MethodDefinition forwardKey,
                                                              MethodDefinition mark, MethodDefinition anyBase, MethodReference getTemplate, MethodReference copy)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("ProfileTemplate", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, tobject);
            method.Parameters.Add(new ParameterDefinition("section", ParameterAttributes.None, section));
            method.Body.Variables.Add(new VariableDefinition(ts.Object));
            method.Body.Variables.Add(new VariableDefinition(tobject));
            method.Body.Variables.Add(new VariableDefinition(tobject));   // the kept read, loaded once (review fix: Mark may clear master meanwhile)
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction afterKey = il.Create(OpCodes.Ldloc_0);
            Instruction read = il.Create(OpCodes.Ldc_I4_S, (sbyte)MarkTemplateRead);
            Instruction keep = il.Create(OpCodes.Ldloc_1);
            Instruction done = il.Create(OpCodes.Ldloc_1);

            // object key = null; if (!hooksMissing) { try { key = ForwardKey(section); } catch { hooksMissing = true; } }
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, afterKey);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Call, forwardKey);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Leave_S, afterKey);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, afterKey);

            // if (key != null && key == McvsBotSpawn.key && section == McvsBotSpawn.section && (kept = master) != null) { Mark(copy); return (TObject)kept.Copy(); }
            il.Append(afterKey);
            il.Emit(OpCodes.Brfalse_S, read);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ldsfld, key);
            il.Emit(OpCodes.Bne_Un_S, read);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldsfld, keySection);
            il.Emit(OpCodes.Bne_Un_S, read);
            il.Emit(OpCodes.Ldsfld, master);
            il.Emit(OpCodes.Stloc_2);
            il.Emit(OpCodes.Ldloc_2);
            il.Emit(OpCodes.Brfalse_S, read);
            il.Emit(OpCodes.Ldc_I4_S, (sbyte)MarkTemplateCopy);
            il.Emit(OpCodes.Call, mark);
            il.Emit(OpCodes.Ldloc_2);
            il.Emit(OpCodes.Callvirt, copy);
            il.Emit(OpCodes.Castclass, tobject);
            il.Emit(OpCodes.Ret);

            // Mark(read); TObject t = section.GetTemplate();
            il.Append(read);
            il.Emit(OpCodes.Call, mark);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Callvirt, getTemplate);
            il.Emit(OpCodes.Stloc_1);
            // if (key != null && t != null) { Mark(check); if (AnyBase(t)) Mark(refused); else { keep it; Mark(copy); t = (TObject)t.Copy(); } }
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Brfalse_S, done);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Brfalse_S, done);
            il.Emit(OpCodes.Ldc_I4_S, (sbyte)MarkTemplateCheck);
            il.Emit(OpCodes.Call, mark);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Call, anyBase);
            il.Emit(OpCodes.Brfalse_S, keep);
            il.Emit(OpCodes.Ldc_I4_S, (sbyte)MarkTemplateRefused);
            il.Emit(OpCodes.Call, mark);
            il.Emit(OpCodes.Br_S, done);
            il.Append(keep);
            il.Emit(OpCodes.Stsfld, master);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Stsfld, key);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Stsfld, keySection);
            il.Emit(OpCodes.Ldc_I4_S, (sbyte)MarkTemplateCopy);
            il.Emit(OpCodes.Call, mark);
            il.Emit(OpCodes.Ldloc_1);
            il.Emit(OpCodes.Callvirt, copy);
            il.Emit(OpCodes.Castclass, tobject);
            il.Emit(OpCodes.Stloc_1);
            il.Append(done);
            il.Emit(OpCodes.Ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = afterKey, CatchType = ts.Object,
            });
            PatchSites.FixShortBranches(method);
            helper.Methods.Add(method);
            return method;
        }
    }
}
