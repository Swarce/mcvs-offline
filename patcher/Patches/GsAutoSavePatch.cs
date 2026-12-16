using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'gsautosave' patch of Game.dll (build 33, issue #21: a Galaxy S26 Ultra log with mid-match profile saves of the
    /// GS World, each a 85 to 432 ms "json normalize" on the game thread). The GS World's periodic profile autosave can be left
    /// out while it hosts a match; settings <c>embedded.profile.gsMatchAutoSave</c> decides (false by default, true = the game).
    /// <para>
    /// <c>PlayerProfileComponent.OnUpdateOnline</c> (called from <c>OnConstantUpdate</c>, every frame, for every profile of every
    /// World) starts <c>AutoSaveAsync</c> when <c>World.IsServer() &amp;&amp; AutoSave &amp;&amp; DateTime.Now &gt; nextSaveDate</c>.
    /// The GS World sets <c>AutoSave = true</c> in its handshake (<c>GameServerComponent</c>, for TS and GS alike), and the timer is
    /// <c>AutoSaveIntervalMinutes</c> (5) after the profile was set, after AutoSave changed or after the last save. In the GS World
    /// the whole profile is also saved, unconditionally, at the match end (<c>GameplayComponent.OnMatchOverAsync</c>:
    /// <c>SaveProfile</c> then <c>DisableSave</c> for every connected player, after the match result is applied) and when a player
    /// leaves (<c>CloseConnection</c>/<c>CloseConnectionAsync</c> → <c>SaveAndReleaseProfile</c>), so what only the periodic autosave
    /// writes is the in-progress match state (achievement and contract progress counted live from kills, a milestone reward claimed
    /// mid-match), and only for a process killed mid-match. After the match end the GS World's saves are disabled anyway.
    /// </para>
    /// The change, once the game's condition holds (the hook is asked once per due autosave, not per frame):
    /// <code>
    /// if (World.IsServer() &amp;&amp; AutoSave &amp;&amp; DateTime.Now &gt; nextSaveDate)
    /// {
    ///     if (!McvsProfileAutoSave.Allow(this)) { ResetAutoSaveTimer(); return; }   // added: skipped, asked again in AutoSaveIntervalMinutes
    ///     AutoSaveAsync(World.CancellationToken).FireAndForgetTask(...);
    /// }
    /// </code>
    /// <c>Game.McvsProfileAutoSave.Allow</c> asks <c>McvsOffline.GameDataHooks.ProfileAutoSave</c> through a [NoInlining] forwarder
    /// and answers true (the game's autosave) when McvsOffline.Server.dll is missing or throws (a <c>hooksMissing</c> latch).
    /// <c>ResetAutoSaveTimer</c> is the game's own (<c>nextSaveDate = DateTime.Now.AddMinutes(AutoSaveIntervalMinutes)</c>).
    /// Both methods are checked against the IL fingerprint of the verified builds first; the bodies differ between Android
    /// 1.17.32 and Steam 6372049 only in the source path string of <c>FireAndForgetTask</c>.
    /// </summary>
    public sealed class GsAutoSavePatch : IlPatch
    {
        public const string TypeName = "Game.PlayerProfileComponent";
        public const string HelperNamespace = "Game";
        public const string HelperType = "McvsProfileAutoSave";
        public const string HooksType = "McvsOffline.GameDataHooks";
        public const string HookMethod = "ProfileAutoSave";
        public const string OnUpdateOnlineFingerprint = "6bc7a582d8a07bc41a1cf87caea11aee49198889e4d252fe70dc8e1639f647b1";
        public const string PcOnUpdateOnlineFingerprint = "c26c2ec47ae5a0b09f3c03d368172cfbc47ba41392326c6f26ed1548d4d6df36";
        public const string ResetTimerFingerprint = "4bc31eb7c2e8ebcb9f99f84a0b954f903ee41cfe6b874850849f14e485078a4c";

        public override string Id => "gsautosave";

        public override string AssemblyFile => "Game.dll";

        public override string Description => "profile: the GS World's periodic autosave can be left out during a match (PlayerProfileComponent.OnUpdateOnline; Game.dll)";

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string fingerprint = ForBuild(context, OnUpdateOnlineFingerprint, PcOnUpdateOnlineFingerprint);
            string resetFingerprint = ForBuild(context, ResetTimerFingerprint, ResetTimerFingerprint);
            TypeDefinition profile = RequireType(module, TypeName);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Game.dll is already patched: run the patcher on your original game files");
            MethodDefinition onUpdate = RequireMethod(profile, "OnUpdateOnline",
                m => !m.IsStatic && !m.HasParameters && m.ReturnType.MetadataType == MetadataType.Void, "void OnUpdateOnline()");
            RequireFingerprint(onUpdate, fingerprint, "PlayerProfileComponent.OnUpdateOnline()");
            MethodDefinition resetTimer = RequireMethod(profile, "ResetAutoSaveTimer",
                m => !m.IsStatic && !m.HasParameters && m.ReturnType.MetadataType == MetadataType.Void, "void ResetAutoSaveTimer()");
            RequireFingerprint(resetTimer, resetFingerprint, "PlayerProfileComponent.ResetAutoSaveTimer()");

            // The site, as fingerprinted: IL_0020 call op_GreaterThan; IL_0025 brfalse.s IL_004c (the last ret) |
            //   IL_0027 ldarg.0; ldarg.0; call get_World(); callvirt get_CancellationToken(); call AutoSaveAsync(CancellationToken)
            MethodBody body = onUpdate.Body;
            var code = body.Instructions;
            int[] calls = Enumerable.Range(0, code.Count).Where(i => IsCall(code[i], TypeName, "AutoSaveAsync")).ToArray();
            if (calls.Length != 1) throw new PatchException(onUpdate.FullName + ": expected one call of AutoSaveAsync, found " + calls.Length);
            int call = calls[0];
            Instruction last = code[code.Count - 1];
            if (!(call >= 6 && code[call - 4].OpCode == OpCodes.Ldarg_0 && code[call - 3].OpCode == OpCodes.Ldarg_0 &&
                  IsCall(code[call - 2], "Gameloft.Engine.Component", "get_World") && IsCall(code[call - 1], "Gameloft.Engine.World", "get_CancellationToken") &&
                  code[call - 5].OpCode == OpCodes.Brfalse_S && code[call - 5].Operand == last && last.OpCode == OpCodes.Ret &&
                  IsCall(code[call - 6], "System.DateTime", "op_GreaterThan")))
                throw new PatchException(onUpdate.FullName + ": the autosave site (brfalse.s ret; ldarg.0; ...; call AutoSaveAsync) is not where the fingerprint says:\n" + Dump(onUpdate));
            Instruction start = code[call - 4];
            if (code.Any(i => i.Operand == start || (i.Operand is Instruction[] targets && targets.Contains(start))) || body.HasExceptionHandlers)
                throw new PatchException(onUpdate.FullName + ": unexpected branch or handler at the autosave site");

            TypeSystem ts = module.TypeSystem;
            MethodReference hook = ImportServerMethod(module, context, HooksType, HookMethod, "System.Boolean", "System.Object");

            // ---- the helper type
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            // private static bool hooksMissing;   (set once a call to McvsOffline.Server.dll failed: the game's autosave from then on)
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            helper.Fields.Add(hooksMissing);
            // [NoInlining] private static bool Forward(object profile) => GameDataHooks.ProfileAutoSave(profile);
            MethodDefinition forward = PatchSites.Forwarder(helper, "Forward", ts.Boolean, hook, ts.Object);

            // internal static bool Allow(object profile)
            // {
            //     bool r = true;                                                  // without McvsOffline.Server.dll: the game's autosave
            //     if (!hooksMissing) { try { r = Forward(profile); } catch { hooksMissing = true; } }
            //     return r;
            // }
            var allow = new MethodDefinition("Allow", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Boolean);
            allow.Parameters.Add(new ParameterDefinition("profile", ParameterAttributes.None, ts.Object));
            allow.Body.Variables.Add(new VariableDefinition(ts.Boolean));
            allow.Body.InitLocals = true;
            {
                ILProcessor il = allow.Body.GetILProcessor();
                Instruction result = il.Create(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Ldsfld, hooksMissing);
                il.Emit(OpCodes.Brtrue_S, result);
                Instruction tryStart = il.Create(OpCodes.Ldarg_0);
                il.Append(tryStart);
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
                allow.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
                {
                    TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = result, CatchType = ts.Object,
                });
            }
            helper.Methods.Add(allow);

            // ---- change: a due autosave asks McvsProfileAutoSave.Allow(this) first; no: ResetAutoSaveTimer(); return
            {
                ILProcessor il = body.GetILProcessor();
                foreach (Instruction i in new[]
                         {
                             il.Create(OpCodes.Ldarg_0),
                             il.Create(OpCodes.Call, allow),
                             il.Create(OpCodes.Brtrue_S, start),
                             il.Create(OpCodes.Ldarg_0),
                             il.Create(OpCodes.Call, resetTimer),
                             il.Create(OpCodes.Ret),
                         })
                    il.InsertBefore(start, i);
                PatchSites.FixShortBranches(onUpdate);
            }
            context.Notes.Add(onUpdate.FullName + ": a due periodic autosave asks " + HelperNamespace + "." + HelperType +
                              ".Allow(this) first; no: ResetAutoSaveTimer() and no save (the GS World during a match; settings embedded.profile.gsMatchAutoSave)");
        }
    }
}
