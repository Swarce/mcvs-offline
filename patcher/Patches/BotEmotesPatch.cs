using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'botemotes' patch of Game.dll (build 36 part 3; the owner asked for bots that use the in-game emotes, calmly).
    /// <para>
    /// What the game does (Android 1.17.32 and Steam 1.17.30): no AI ever emotes; the only caller of
    /// <c>CharacterEmoteComponent.SendEmote</c> is the player's HUD. On the GS World <c>SendEmote</c> runs <c>SendEmoteRequest</c>
    /// locally (the server is its callee), which keeps the engine's limit of 3 emotes per 2 s per character, fills in the
    /// emitter's ultimate charge for AbilityStatus and calls <c>BroadcastEmote</c>: Hello, Laugh and VoiceLine go to every client,
    /// GroupUp, AbilityStatus, Affirmative and Thanks only to the human players of the emitter's team (and spectators). The
    /// broadcast only leaves the GS when it is not called while the GS executes an RPC, so the host sends only from the bots'
    /// own update (part 2's tick).
    /// </para>
    /// No game method changes. The patch adds the helper type <c>Game.McvsBotEmotes</c>: event handlers (each latched by one
    /// <c>hooksMissing</c> flag and forwarding the event args and a kind number to <c>McvsOffline.BotEmoteHooks.BotEmoteEvent</c>
    /// through a [NoInlining] forwarder), the subscriptions the host makes per World and per match (the routed
    /// <c>CharacterComponent.CharacterDeathEvent</c>, <c>HealthComponent.DamageEvent</c>, <c>CharacterEmoteComponent</c>'s spawned,
    /// unspawned and emote events on the GS World; the emote event alone on the player's World; <c>ZoneBasedMatchComponent
    /// .ZoneCapturedEvent</c> and <c>UpholdMatchComponent.TokenCapturedEvent</c> per match), and the typed accessors the host binds
    /// once as delegates (<see cref="AccessorNames"/>; the game's trimmed mscorlib on Android cannot make generic delegates or
    /// methods over the game's types at run time, so the handler delegates and <c>World.AddHandler&lt;T&gt;</c> are built here in IL).
    /// The three emote methods whose behaviour the host relies on (<c>SendEmote</c>, <c>SendEmoteRequest</c>, <c>BroadcastEmote</c>)
    /// are checked against their IL fingerprints on both builds; the patch needs 'botpersona' (its tick) in the same run.
    /// </summary>
    public sealed class BotEmotesPatch : IlPatch
    {
        public const string EmoteType = "Game.CharacterEmoteComponent";
        public const string HelperNamespace = "Game";
        public const string HelperType = "McvsBotEmotes";
        public const string HooksType = "McvsOffline.BotEmoteHooks";
        public const string EventHook = "BotEmoteEvent";

        /// <summary>The kind numbers the handlers pass (the host's <c>BotEmoteHooks.Kind*</c>).</summary>
        public const int KindDeath = 1, KindDamage = 2, KindEmoteSpawned = 3, KindEmoteUnspawned = 4, KindZoneCaptured = 5, KindTokenCaptured = 6,
                         KindEmoteBroadcast = 7, KindEmoteSeen = 8;

        public const string SendEmoteFingerprint = "ba5b16aec870ecda540b986bf382be63c703de1fcdc3251f22f7093d34957c5b";
        public const string PcSendEmoteFingerprint = SendEmoteFingerprint;
        public const string SendEmoteRequestFingerprint = "79c663c9e08a2e5ac9cc530c279ef144cbfff44198452ae805380630c19e1275";
        /// <summary>The PC bodies of SendEmoteRequest and BroadcastEmote differ only in the source file path passed to <c>RemoteCall</c>.</summary>
        public const string PcSendEmoteRequestFingerprint = "45a0ddcfeb17ecb990ab2e6f459c9624fa7ba8d465df08cefc064c4579f5361e";
        public const string BroadcastEmoteFingerprint = "74fecd20da5bb8a536ef0e19bc14d5615fa48362c7dbbdd3bdaefcaa564cd9cc";
        public const string PcBroadcastEmoteFingerprint = "32722b865fecfd83553b310f1b9ebc8821ef70c22dcb81e454a18ece70577a35";

        public override string Id => "botemotes";

        public override string AssemblyFile => "Game.dll";

        public override string Description => "bot emotes and taunts: bots wave, laugh and call out now and then, calmly (Game.McvsBotEmotes: event handlers and accessors; sent only from patch 'botpersona''s tick; Game.dll)";

        /// <summary>
        /// The accessors the host binds (<c>McvsOffline.BotEmoteHooks.Bindings</c>), in this order. Each is <c>public static R
        /// name(object o[, int v])</c> over the game member it names; a wrong object is an InvalidCastException, which the host catches.
        /// </summary>
        public static readonly string[] AccessorNames =
        {
            "World", "IsServer", "Multiplayer", "ActivePlayers", "CurrentMatch",
            "IsAI", "IsMyPlayer", "Squad", "MercId", "PlayerBlackBoard",
            "BlackBoardCharacter", "BlackBoardAwareness", "IsDead", "CharacterPlayer",
            "PanicHealthDamage", "NeedHealing", "LastSeenTarget", "ElixirCharge",
            "DeathCharacter", "DeathKiller", "DamageInflictor", "DamageVictim",
            "SpawnedEmote", "UnspawnedEmote", "EmoteCharacter", "EmoteEventCharacter", "EmoteEventEmote",
            "CapturedPlayers", "CapturedTeam", "TokenCapturer",
            "SendEmote",
            "HookWorld", "UnhookWorld", "HookSeen", "UnhookSeen", "HookZone", "UnhookZone", "HookToken", "UnhookToken",
        };

        /// <summary>The handlers the patch adds (name, kind), in this order.</summary>
        public static readonly string[] HandlerNames =
        {
            "OnDeath", "OnDamage", "OnEmoteSpawned", "OnEmoteUnspawned", "OnZoneCaptured", "OnTokenCaptured", "OnEmoteBroadcast", "OnEmoteSeen",
        };

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string sendPrint = ForBuild(context, SendEmoteFingerprint, PcSendEmoteFingerprint);
            string requestPrint = ForBuild(context, SendEmoteRequestFingerprint, PcSendEmoteRequestFingerprint);
            string broadcastPrint = ForBuild(context, BroadcastEmoteFingerprint, PcBroadcastEmoteFingerprint);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Game.dll is already patched: run the patcher on your original game files");
            if (module.GetType(BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType) == null)
                throw new PatchException("patch 'botemotes' needs patch 'botpersona' (its per-bot tick sends the emotes) earlier in the same run");
            TypeDefinition emote = RequireType(module, EmoteType);
            TypeDefinition emoteEnum = emote.NestedTypes.SingleOrDefault(t => t.Name == "Emote" && t.IsEnum) ?? throw new PatchException(EmoteType + "/Emote not found");
            MethodDefinition send = RequireMethod(emote, "SendEmote", m => !m.IsStatic && m.IsPublic && m.Parameters.Count == 1 &&
                                                  m.Parameters[0].ParameterType.FullName == emoteEnum.FullName && m.ReturnType.MetadataType == MetadataType.Void,
                                                  "public void SendEmote(Emote)");
            RequireFingerprint(send, sendPrint, "CharacterEmoteComponent.SendEmote");
            MethodDefinition request = RequireMethod(emote, "SendEmoteRequest", m => !m.IsStatic && m.Parameters.Count == 1 && m.ReturnType.MetadataType == MetadataType.Void,
                                                     "void SendEmoteRequest(Emote)");
            RequireFingerprint(request, requestPrint, "CharacterEmoteComponent.SendEmoteRequest");
            MethodDefinition broadcast = RequireMethod(emote, "BroadcastEmote", m => !m.IsStatic && m.Parameters.Count == 1 && m.ReturnType.MetadataType == MetadataType.Void,
                                                       "void BroadcastEmote(EmoteInfo)");
            RequireFingerprint(broadcast, broadcastPrint, "CharacterEmoteComponent.BroadcastEmote");

            // ---- the host entry point and the helper type
            TypeSystem ts = module.TypeSystem;
            MethodReference eventHook = ImportServerMethod(module, context, HooksType, EventHook, "System.Void", "System.Object", "System.Int32");
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            helper.Fields.Add(hooksMissing);
            MethodDefinition forward = PatchSites.Forwarder(helper, "ForwardEvent", ts.Void, eventHook, ts.Object, ts.Int32);

            Accessors(module, helper, emote, emoteEnum, send, hooksMissing, forward);

            context.Notes.Add(HelperNamespace + "." + HelperType + ": handlers of the bots' deaths, damage, emote components, zone and token captures, subscribed by the host per " +
                              "World and per match; " + AccessorNames.Length + " accessors; bots emote only from patch 'botpersona''s tick (settings embedded.bots.emotes, emoteProbe)");
            context.Notes.Add(send.FullName + ", " + request.Name + ", " + broadcast.Name + ": unchanged, checked against their IL fingerprints (the GS sends locally and " +
                              "broadcasts; 3 emotes per 2 s per character)");
        }

        // ============================================================================================ the handlers

        /// <summary>
        /// <code>
        /// private static void name(sender, TArgs e) { if (hooksMissing) return; try { ForwardEvent(e, kind); } catch { hooksMissing = true; } }
        /// </code>
        /// </summary>
        private static MethodDefinition Handler(TypeDefinition helper, string name, TypeReference senderType, TypeReference argsType, int kind,
                                                FieldDefinition hooksMissing, MethodDefinition forward)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition(name, MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Void);
            method.Parameters.Add(new ParameterDefinition("sender", ParameterAttributes.None, senderType));
            method.Parameters.Add(new ParameterDefinition("e", ParameterAttributes.None, argsType));
            ILProcessor il = method.Body.GetILProcessor();
            Instruction ret = il.Create(OpCodes.Ret);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, ret);
            Instruction tryStart = il.Create(OpCodes.Ldarg_1);
            il.Append(tryStart);
            il.Append(Instruction.Create(OpCodes.Ldc_I4, kind));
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

        /// <summary>The getter of the public instance property <paramref name="name"/> of <paramref name="type"/>, its type checked.</summary>
        private static MethodDefinition Getter(TypeDefinition type, string name, string propertyType)
        {
            PropertyDefinition p = type.Properties.SingleOrDefault(x => x.Name == name && !x.HasParameters);
            MethodDefinition m = p == null ? null : p.GetMethod;
            if (m == null || m.IsStatic || !m.IsPublic || (propertyType != null && p.PropertyType.FullName != propertyType))
                throw new PatchException(type.FullName + "." + name + (propertyType != null ? " (" + propertyType + ")" : "") + " has no public instance getter");
            return m;
        }

        private static FieldDefinition PublicField(TypeDefinition type, string name, string fieldType)
        {
            FieldDefinition f = type.Fields.SingleOrDefault(x => x.Name == name && !x.IsStatic && x.IsPublic);
            if (f == null || (fieldType != null && f.FieldType.FullName != fieldType))
                throw new PatchException(type.FullName + "." + name + (fieldType != null ? " (" + fieldType + ")" : "") + " is not a public instance field");
            return f;
        }

        private static FieldDefinition StaticRoutedEvent(TypeDefinition type, string name, TypeDefinition args)
        {
            FieldDefinition f = type.Fields.SingleOrDefault(x => x.Name == name && x.IsStatic && x.IsPublic);
            if (f == null || !(f.FieldType is GenericInstanceType g) || g.ElementType.Name != "RoutedEvent`1" || g.GenericArguments.Count != 1 ||
                g.GenericArguments[0].FullName != args.FullName)
                throw new PatchException(type.FullName + "." + name + " is not a public static RoutedEvent<" + args.FullName + ">");
            return f;
        }

        private sealed class Emitter
        {
            private readonly ModuleDefinition module;
            private readonly TypeDefinition helper;
            public readonly List<string> Names = new List<string>();

            public TypeSystem TypeSystem => module.TypeSystem;

            public Emitter(ModuleDefinition module, TypeDefinition helper)
            {
                this.module = module;
                this.helper = helper;
            }

            public TypeReference Import(TypeReference t) => t.Module == module ? t : module.ImportReference(t);

            public MethodReference Import(MethodReference m) => m.Module == module ? m : module.ImportReference(m);

            public FieldReference Import(FieldReference f) => f.Module == module ? f : module.ImportReference(f);

            /// <summary><c>public static R name(object o, extra...) { [body] }</c>; the body starts with <c>ldarg.0; castclass castTo</c>.</summary>
            public MethodDefinition Add(string name, TypeReference returnType, TypeReference castTo, TypeReference[] extra, System.Action<ILProcessor, MethodDefinition> body)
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
                return method;
            }

            /// <summary>A chain of calls on the cast object (callvirt for instance members, call for static ones).</summary>
            public void Calls(string name, TypeReference returnType, TypeReference castTo, params MethodReference[] chain)
            {
                Add(name, returnType, castTo, null, (il, m) =>
                {
                    foreach (MethodReference c in chain) il.Emit(c.HasThis ? OpCodes.Callvirt : OpCodes.Call, Import(c));
                });
            }

            /// <summary>A public instance field of the cast object.</summary>
            public void Field(string name, TypeReference returnType, TypeReference castTo, FieldReference field)
            {
                Add(name, returnType, castTo, null, (il, m) => il.Emit(OpCodes.Ldfld, Import(field)));
            }

            /// <summary>
            /// The value on the stack, then each step only when the value so far is not null (null otherwise):
            /// <c>v = o.step1; if (v == null) return null; v = v.step2; ...</c>.
            /// </summary>
            public void NullSafe(string name, TypeReference castTo, params MemberReference[] steps)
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
                        if (steps[i] is FieldReference f) il.Emit(OpCodes.Ldfld, Import(f));
                        else
                        {
                            var c = (MethodReference)steps[i];
                            il.Emit(c.HasThis ? OpCodes.Callvirt : OpCodes.Call, Import(c));
                        }
                    }
                    il.Append(end);
                });
            }
        }

        private static void Accessors(ModuleDefinition module, TypeDefinition helper, TypeDefinition emote, TypeDefinition emoteEnum, MethodDefinition send,
                                      FieldDefinition hooksMissing, MethodDefinition forward)
        {
            TypeSystem ts = module.TypeSystem;
            TypeDefinition player = RequireType(module, "Game.PlayerComponent");
            TypeDefinition multiplayer = RequireType(module, "Game.MultiplayerComponent");
            TypeDefinition extension = RequireType(module, "Game.MultiplayerExtension");
            TypeDefinition scene = RequireType(module, "Game.GameplaySceneExtentions");
            TypeDefinition gameplay = RequireType(module, "Game.GameplayComponent");
            TypeDefinition root = RequireType(module, "Game.BT_Root");
            TypeDefinition bb = RequireType(module, "Game.BlackBoardComponent");
            TypeDefinition character = RequireType(module, "Game.CharacterComponent");
            TypeDefinition awareness = RequireType(module, "Game.AwarenessComponent");
            TypeDefinition health = RequireType(module, "Game.HealthComponent");
            TypeDefinition damage = RequireType(module, "Game.Damage");
            TypeDefinition elixir = RequireType(module, "Game.ElixirManagerComponent");
            TypeDefinition deathArgs = RequireType(module, "Game.CharacterDeathEventArgs");
            TypeDefinition damageArgs = RequireType(module, "Game.DamageReceivedRoutedEventArgs");
            TypeDefinition zoneMatch = RequireType(module, "Game.ZoneBasedMatchComponent");
            TypeDefinition captureArgs = RequireType(module, "Game.ZoneCapturedEventArgs");
            TypeDefinition captureZone = RequireType(module, "Game.CaptureZoneComponent");
            TypeDefinition uphold = RequireType(module, "Game.UpholdMatchComponent");
            TypeDefinition tokenArgs = RequireType(module, "Game.UpholdTokenCapturedEventArgs");
            TypeDefinition spawnedArgs = emote.NestedTypes.SingleOrDefault(t => t.Name == "CharacterEmoteSpawnedEventArgs") ?? throw new PatchException(EmoteType + "/CharacterEmoteSpawnedEventArgs not found");
            TypeDefinition unspawnedArgs = emote.NestedTypes.SingleOrDefault(t => t.Name == "CharacterEmoteUnspawnedEventArgs") ?? throw new PatchException(EmoteType + "/CharacterEmoteUnspawnedEventArgs not found");
            TypeDefinition emoteArgs = emote.NestedTypes.SingleOrDefault(t => t.Name == "CharacterEmoteEventArgs") ?? throw new PatchException(EmoteType + "/CharacterEmoteEventArgs not found");

            // Gameloft.Engine.Component (World, GameObject, GetComponent<T>), World (IsServer, AddHandler<T>/RemoveHandler<T>), GameObject.
            TypeDefinition component = null;
            for (TypeReference t = player.BaseType; t != null && component == null;)
            {
                TypeDefinition d = Resolve(t);
                if (d.FullName == "Gameloft.Engine.Component") component = d;
                t = d.BaseType;
            }
            if (component == null) throw new PatchException(player.FullName + " does not derive from Gameloft.Engine.Component");
            MethodDefinition getWorld = Getter(component, "World", "Gameloft.Engine.World");
            TypeDefinition world = Resolve(getWorld.ReturnType);
            MethodDefinition getGameObject = Getter(component, "GameObject", "Gameloft.Engine.GameObject");
            TypeDefinition gameObject = Resolve(getGameObject.ReturnType);
            MethodDefinition getParent = Getter(gameObject, "Parent", gameObject.FullName);
            MethodDefinition goGetComponent = RequireMethod(gameObject, "GetComponent", m => !m.IsStatic && m.IsPublic && !m.HasParameters && m.HasGenericParameters &&
                                                            m.GenericParameters.Count == 1 && m.ReturnType == m.GenericParameters[0], "public T GetComponent<T>()");
            MethodDefinition compGetComponent = RequireMethod(component, "GetComponent", m => !m.IsStatic && m.IsPublic && !m.HasParameters && m.HasGenericParameters &&
                                                              m.GenericParameters.Count == 1 && m.ReturnType == m.GenericParameters[0], "public T GetComponent<T>()");
            TypeDefinition sceneExt = component.Module.GetType("Gameloft.Engine.SceneExtentions") ?? throw new PatchException("Gameloft.Engine.SceneExtentions not found");
            MethodDefinition isServer = RequireMethod(sceneExt, "IsServer", m => m.IsStatic && m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == world.FullName &&
                                                         m.ReturnType.MetadataType == MetadataType.Boolean, "static bool IsServer(World)");
            MethodDefinition addHandler = RoutedMethod(world, "AddHandler");
            MethodDefinition removeHandler = RoutedMethod(world, "RemoveHandler");
            // RoutedEventHandler<T> (from AddHandler's second parameter) and its sender type (its Invoke's first parameter).
            TypeReference handlerOpen = ((GenericInstanceType)addHandler.Parameters[1].ParameterType).ElementType;
            TypeDefinition handlerDef = Resolve(handlerOpen);
            MethodDefinition invoke = handlerDef.Methods.SingleOrDefault(m => m.Name == "Invoke" && m.Parameters.Count == 2)
                                      ?? throw new PatchException(handlerDef.FullName + ".Invoke(sender, e) not found");
            TypeReference routedSender = invoke.Parameters[0].ParameterType;
            MethodDefinition getMultiplayer = RequireMethod(extension, "GetMultiplayer", m => m.IsStatic && m.Parameters.Count == 1 &&
                                                            m.Parameters[0].ParameterType.FullName == world.FullName && m.ReturnType.FullName == multiplayer.FullName,
                                                            "static MultiplayerComponent GetMultiplayer(World)");
            MethodDefinition getGameplay = RequireMethod(scene, "GetGameplay", m => m.IsStatic && m.Parameters.Count == 1 &&
                                                         m.Parameters[0].ParameterType.FullName == world.FullName && m.ReturnType.FullName == gameplay.FullName,
                                                         "static GameplayComponent GetGameplay(World)");

            // The routed events and the instance events.
            FieldDefinition deathEvent = StaticRoutedEvent(character, "CharacterDeathEvent", deathArgs);
            FieldDefinition damageEvent = StaticRoutedEvent(health, "DamageEvent", damageArgs);
            FieldDefinition spawnedEvent = StaticRoutedEvent(emote, "CharacterEmoteSpawnedEvent", spawnedArgs);
            FieldDefinition unspawnedEvent = StaticRoutedEvent(emote, "CharacterEmoteUnspawnedEvent", unspawnedArgs);
            FieldDefinition emoteEvent = StaticRoutedEvent(emote, "CharacterEmoteEvent", emoteArgs);
            EventDefinition captured = InstanceEvent(zoneMatch, "ZoneCapturedEvent", captureArgs);
            EventDefinition token = InstanceEvent(uphold, "TokenCapturedEvent", tokenArgs);

            // ---- the handlers (in HandlerNames order)
            TypeReference sender = module.ImportReference(routedSender);
            MethodDefinition onDeath = Handler(helper, "OnDeath", sender, deathArgs, KindDeath, hooksMissing, forward);
            MethodDefinition onDamage = Handler(helper, "OnDamage", sender, damageArgs, KindDamage, hooksMissing, forward);
            MethodDefinition onSpawned = Handler(helper, "OnEmoteSpawned", sender, spawnedArgs, KindEmoteSpawned, hooksMissing, forward);
            MethodDefinition onUnspawned = Handler(helper, "OnEmoteUnspawned", sender, unspawnedArgs, KindEmoteUnspawned, hooksMissing, forward);
            MethodDefinition onCaptured = Handler(helper, "OnZoneCaptured", ts.Object, captureArgs, KindZoneCaptured, hooksMissing, forward);
            MethodDefinition onToken = Handler(helper, "OnTokenCaptured", ts.Object, tokenArgs, KindTokenCaptured, hooksMissing, forward);
            MethodDefinition onBroadcast = Handler(helper, "OnEmoteBroadcast", sender, emoteArgs, KindEmoteBroadcast, hooksMissing, forward);
            MethodDefinition onSeen = Handler(helper, "OnEmoteSeen", sender, emoteArgs, KindEmoteSeen, hooksMissing, forward);
            if (!helper.Methods.Where(m => m.Name.StartsWith("On")).Select(m => m.Name).SequenceEqual(HandlerNames))
                throw new PatchException("the handler list is out of order");

            var e = new Emitter(module, helper);
            TypeReference worldRef = e.Import(world);
            // World and players
            e.Calls("World", ts.Object, e.Import(component), getWorld);
            e.Calls("IsServer", ts.Boolean, worldRef, isServer);
            e.Calls("Multiplayer", ts.Object, worldRef, getMultiplayer);
            e.Calls("ActivePlayers", ts.Object, multiplayer, Getter(multiplayer, "ActivePlayers", null));
            e.Calls("CurrentMatch", ts.Object, worldRef, getGameplay, Getter(gameplay, "CurrentMatch", "Game.GameMatch"));
            e.Calls("IsAI", ts.Boolean, player, Getter(player, "IsAI", "System.Boolean"));
            e.Calls("IsMyPlayer", ts.Boolean, player, Getter(player, "IsMyPlayer", "System.Boolean"));
            e.Calls("Squad", ts.Object, player, Getter(player, "Squad", "System.String"));
            e.Calls("MercId", ts.Int32, player, Getter(player, "MercId", "System.Int32"));
            e.NullSafe("PlayerBlackBoard", player, Getter(player, "BtRoot", root.FullName), Getter(root, "BB", bb.FullName));
            // The bot: its character, its danger
            e.Calls("BlackBoardCharacter", ts.Object, bb, Getter(bb, "Character", character.FullName));
            e.Calls("BlackBoardAwareness", ts.Object, bb, Getter(bb, "Awareness", awareness.FullName));
            e.Calls("IsDead", ts.Boolean, character, Getter(character, "IsDead", "System.Boolean"));
            e.Calls("CharacterPlayer", ts.Object, character, Getter(character, "Player", player.FullName));
            e.Calls("PanicHealthDamage", ts.Boolean, awareness, Getter(awareness, "PanicHealthDamage", "System.Boolean"));
            e.Calls("NeedHealing", ts.Boolean, awareness, Getter(awareness, "NeedHealing", "System.Boolean"));
            e.Calls("LastSeenTarget", ts.Single, awareness, Getter(awareness, "LastTimeSeenTarget", "System.Single"));
            // public static float ElixirCharge(object player)
            // { var m = ((PlayerComponent)player).GetComponent<ElixirManagerComponent>(); if (m == null) return -1; int c = m.ElixirCost; if (c <= 0) return -1; return m.ElixirAmount / c; }
            var getElixir = new GenericInstanceMethod(e.Import(compGetComponent));
            getElixir.GenericArguments.Add(elixir);
            MethodDefinition elixirCost = Getter(elixir, "ElixirCost", "System.Int32"), elixirAmount = Getter(elixir, "ElixirAmount", "System.Single");
            e.Add("ElixirCharge", ts.Single, player, null, (il, m) =>
            {
                m.Body.InitLocals = true;
                var manager = new VariableDefinition(elixir);
                var cost = new VariableDefinition(ts.Int32);
                m.Body.Variables.Add(manager);
                m.Body.Variables.Add(cost);
                Instruction haveManager = il.Create(OpCodes.Ldloc_0), haveCost = il.Create(OpCodes.Ldloc_0), end = il.Create(OpCodes.Nop);
                il.Emit(OpCodes.Callvirt, getElixir);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Brtrue_S, haveManager);
                il.Emit(OpCodes.Ldc_R4, -1f);
                il.Emit(OpCodes.Br_S, end);
                il.Append(haveManager);
                il.Emit(OpCodes.Callvirt, elixirCost);
                il.Emit(OpCodes.Stloc_1);
                il.Emit(OpCodes.Ldloc_1);
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Bgt_S, haveCost);
                il.Emit(OpCodes.Ldc_R4, -1f);
                il.Emit(OpCodes.Br_S, end);
                il.Append(haveCost);
                il.Emit(OpCodes.Callvirt, elixirAmount);
                il.Emit(OpCodes.Ldloc_1);
                il.Emit(OpCodes.Conv_R4);
                il.Emit(OpCodes.Div);
                il.Append(end);
            });
            // The event args
            e.Field("DeathCharacter", ts.Object, deathArgs, PublicField(deathArgs, "Character", character.FullName));
            e.Field("DeathKiller", ts.Object, deathArgs, PublicField(deathArgs, "Killer", player.FullName));
            e.NullSafe("DamageInflictor", damageArgs, PublicField(damageArgs, "Damage", damage.FullName), Getter(damage, "Inflictor", player.FullName));
            e.NullSafe("DamageVictim", damageArgs, PublicField(damageArgs, "Health", health.FullName), Getter(health, "Character", character.FullName),
                       Getter(character, "Player", player.FullName));
            e.Field("SpawnedEmote", ts.Object, spawnedArgs, PublicField(spawnedArgs, "CharacterEmote", emote.FullName));
            e.Field("UnspawnedEmote", ts.Object, unspawnedArgs, PublicField(unspawnedArgs, "CharacterEmote", emote.FullName));
            // public static object EmoteCharacter(object emote)
            // { for (GameObject g = ((CharacterEmoteComponent)emote).GameObject; g != null; g = g.Parent) { var c = g.GetComponent<CharacterComponent>(); if (c != null) return c; } return null; }
            // (the game's own way: CharacterEmoteComponent.OnStart takes the first CharacterComponent of its GameObject and its parents)
            var getCharacter = new GenericInstanceMethod(e.Import(goGetComponent));
            getCharacter.GenericArguments.Add(character);
            e.Add("EmoteCharacter", ts.Object, emote, null, (il, m) =>
            {
                m.Body.InitLocals = true;
                var go = new VariableDefinition(e.Import(gameObject));
                m.Body.Variables.Add(go);
                Instruction loop = il.Create(OpCodes.Ldloc_0), none = il.Create(OpCodes.Ldnull), end = il.Create(OpCodes.Nop);
                il.Emit(OpCodes.Callvirt, e.Import(getGameObject));
                il.Emit(OpCodes.Stloc_0);
                il.Append(loop);
                il.Emit(OpCodes.Brfalse_S, none);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Callvirt, getCharacter);
                il.Emit(OpCodes.Dup);
                il.Emit(OpCodes.Brtrue_S, end);
                il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Callvirt, e.Import(getParent));
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Br_S, loop);
                il.Append(none);
                il.Append(end);
            });
            e.Field("EmoteEventCharacter", ts.Object, emoteArgs, PublicField(emoteArgs, "Character", character.FullName));
            e.Field("EmoteEventEmote", ts.Int32, emoteArgs, PublicField(emoteArgs, "Emote", emoteEnum.FullName));
            e.Field("CapturedPlayers", ts.Object, captureArgs, PublicField(captureArgs, "Capturers", null));
            e.Add("CapturedTeam", ts.Int32, captureArgs, null, (il, m) =>
            {
                il.Emit(OpCodes.Ldfld, e.Import(PublicField(captureArgs, "Zone", captureZone.FullName)));
                il.Emit(OpCodes.Callvirt, e.Import(Getter(captureZone, "ControllingTeam", "Game.TeamGame.Team")));
            });
            e.Calls("TokenCapturer", ts.Object, tokenArgs, Getter(tokenArgs, "Capturer", player.FullName));
            // public static void SendEmote(object emoteComponent, int emote) => ((CharacterEmoteComponent)emoteComponent).SendEmote((Emote)emote);
            e.Add("SendEmote", ts.Void, emote, new[] { ts.Int32 }, (il, m) =>
            {
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Callvirt, send);
            });
            // The subscriptions: the GS World's five routed events; the player's World's emote event; the two match events.
            var gsEvents = new[]
            {
                new RoutedSubscription(deathEvent, deathArgs, onDeath), new RoutedSubscription(damageEvent, damageArgs, onDamage),
                new RoutedSubscription(spawnedEvent, spawnedArgs, onSpawned), new RoutedSubscription(unspawnedEvent, unspawnedArgs, onUnspawned),
                new RoutedSubscription(emoteEvent, emoteArgs, onBroadcast),
            };
            var seenEvents = new[] { new RoutedSubscription(emoteEvent, emoteArgs, onSeen) };
            e.Add("HookWorld", ts.Void, worldRef, null, (il, m) => Routed(e, il, handlerOpen, addHandler, gsEvents));
            e.Add("UnhookWorld", ts.Void, worldRef, null, (il, m) => Routed(e, il, handlerOpen, removeHandler, gsEvents));
            e.Add("HookSeen", ts.Void, worldRef, null, (il, m) => Routed(e, il, handlerOpen, addHandler, seenEvents));
            e.Add("UnhookSeen", ts.Void, worldRef, null, (il, m) => Routed(e, il, handlerOpen, removeHandler, seenEvents));
            InstanceSubscription(e, ts, zoneMatch, captured, onCaptured, "HookZone", "UnhookZone");
            InstanceSubscription(e, ts, uphold, token, onToken, "HookToken", "UnhookToken");
            if (!e.Names.SequenceEqual(AccessorNames)) throw new PatchException("the accessor list is out of order: " + string.Join(", ", e.Names));
        }

        private sealed class RoutedSubscription
        {
            public readonly FieldDefinition Event;
            public readonly TypeDefinition Args;
            public readonly MethodDefinition Handler;

            public RoutedSubscription(FieldDefinition ev, TypeDefinition args, MethodDefinition handler)
            {
                Event = ev;
                Args = args;
                Handler = handler;
            }
        }

        /// <summary><c>World.AddHandler&lt;T&gt;(RoutedEvent&lt;T&gt;, RoutedEventHandler&lt;T&gt;)</c> (or RemoveHandler): public, instance, one generic parameter.</summary>
        private static MethodDefinition RoutedMethod(TypeDefinition world, string name)
        {
            MethodDefinition m = world.Methods.SingleOrDefault(x => x.Name == name && !x.IsStatic && x.IsPublic && x.HasGenericParameters && x.GenericParameters.Count == 1 &&
                                                                    x.Parameters.Count == 2 && x.ReturnType.MetadataType == MetadataType.Void &&
                                                                    x.Parameters[0].ParameterType is GenericInstanceType a && a.ElementType.Name == "RoutedEvent`1" &&
                                                                    x.Parameters[1].ParameterType is GenericInstanceType h && h.ElementType.Name == "RoutedEventHandler`1");
            if (m == null) throw new PatchException(world.FullName + "." + name + "<T>(RoutedEvent<T>, RoutedEventHandler<T>) not found");
            return m;
        }

        /// <summary>
        /// On the cast World: for each event, <c>world.AddHandler&lt;TArgs&gt;(Type.Event, new RoutedEventHandler&lt;TArgs&gt;(handler))</c>
        /// (the World is duplicated for every call but the last).
        /// </summary>
        private static void Routed(Emitter e, ILProcessor il, TypeReference handlerOpen, MethodDefinition method, RoutedSubscription[] events)
        {
            TypeSystem ts = e.TypeSystem;
            for (int i = 0; i < events.Length; i++)
            {
                RoutedSubscription s = events[i];
                if (i < events.Length - 1) il.Emit(OpCodes.Dup);
                var handlerType = new GenericInstanceType(e.Import(handlerOpen));
                handlerType.GenericArguments.Add(e.Import(s.Args));
                var ctor = new MethodReference(".ctor", ts.Void, handlerType) { HasThis = true };
                ctor.Parameters.Add(new ParameterDefinition(ts.Object));
                ctor.Parameters.Add(new ParameterDefinition(ts.IntPtr));
                var call = new GenericInstanceMethod(e.Import(method));
                call.GenericArguments.Add(e.Import(s.Args));
                il.Emit(OpCodes.Ldsfld, e.Import(s.Event));
                il.Emit(OpCodes.Ldnull);
                il.Emit(OpCodes.Ldftn, s.Handler);
                il.Emit(OpCodes.Newobj, ctor);
                il.Emit(OpCodes.Callvirt, call);
            }
        }

        private static EventDefinition InstanceEvent(TypeDefinition type, string name, TypeDefinition args)
        {
            EventDefinition ev = type.Events.SingleOrDefault(x => x.Name == name) ?? throw new PatchException(type.FullName + "." + name + " not found");
            if (!(ev.EventType is GenericInstanceType handler) || handler.ElementType.FullName != "System.EventHandler`1" || handler.GenericArguments.Count != 1 ||
                handler.GenericArguments[0].FullName != args.FullName || ev.AddMethod == null || ev.RemoveMethod == null)
                throw new PatchException(type.FullName + "." + name + " is " + ev.EventType.FullName + ", expected EventHandler<" + args.FullName + ">");
            return ev;
        }

        /// <summary><c>hook(object match) =&gt; ((Type)match).Event += handler;</c> and the matching <c>-=</c>.</summary>
        private static void InstanceSubscription(Emitter e, TypeSystem ts, TypeDefinition type, EventDefinition ev, MethodDefinition handler, string hook, string unhook)
        {
            var ctor = new MethodReference(".ctor", ts.Void, e.Import(ev.EventType)) { HasThis = true };
            ctor.Parameters.Add(new ParameterDefinition(ts.Object));
            ctor.Parameters.Add(new ParameterDefinition(ts.IntPtr));
            foreach (var pair in new[] { new KeyValuePair<string, MethodDefinition>(hook, ev.AddMethod), new KeyValuePair<string, MethodDefinition>(unhook, ev.RemoveMethod) })
            {
                MethodDefinition target = pair.Value;
                e.Add(pair.Key, ts.Void, type, null, (il, m) =>
                {
                    il.Emit(OpCodes.Ldnull);
                    il.Emit(OpCodes.Ldftn, handler);
                    il.Emit(OpCodes.Newobj, ctor);
                    il.Emit(OpCodes.Callvirt, e.Import(target));
                });
            }
        }
    }
}
