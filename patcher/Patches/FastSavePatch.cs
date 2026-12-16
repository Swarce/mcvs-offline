using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace McvsOffline.Patcher.Patches
{
    /// <summary>
    /// Default 'fastsave' patch of Gameloft.OnlinePlatform.dll (build 34, issue #21; the owner's build-33 log on the Galaxy S22:
    /// every profile save spent 260-384 ms in a normalize of the ~620,000-character gameProfile text and 488-762 ms from the end of
    /// that normalize to the request, on the game thread). Two changes, both only skip work whose result is known or never used:
    /// <list type="number">
    /// <item><c>ProfileSection.IsModified</c> is <c>Json.NormalizeJsonString(SavedProfileString) != Json.NormalizeJsonString(ProfileString)</c>
    /// (a full parse, sort and re-serialization of each text; the 'jsonnorm' patch keeps the results of texts seen before, so a
    /// save computed one, the new text's). The patched getter reads both texts once and asks
    /// <c>McvsFastSave.IsModified(this, saved, current)</c> first: 0 is "not modified", 1 "modified", anything else the game's
    /// normalized compare on the same two strings. <c>McvsOffline.GameDataHooks.ProfileModified</c> answers 0 for the same text
    /// (ordinal: <c>NormalizeJsonString</c> is a pure function of its string, so the game's answer is false too), 1 for the
    /// gameProfile (a <c>GameProfileSection</c>) when the lengths differ and the longer text has at least 16,384 characters
    /// (normalized texts that are equal can differ in length only by formatting the game's own writer does not produce, and then
    /// the answer adds one save of the same data, it never leaves one out), and 2 otherwise (every other section whatever its
    /// length, small texts, equal lengths, a null or empty text, settings <c>embedded.profile.fastSave</c> false).
    /// <code>
    /// public bool get_IsModified()
    /// {
    ///     string saved = SavedProfileString, current = ProfileString;               // the game's getters, each once
    ///     int answer = McvsFastSave.IsModified(this, saved, current);               // added
    ///     if ((uint)answer &lt;= 1) return answer != 0;
    ///     return Json.NormalizeJsonString(saved) != Json.NormalizeJsonString(current);   // the game's compare
    /// }
    /// </code></item>
    /// <item>The game builds three log lines per POST from <c>Parameters.ToString()</c> (the URL encoding of every parameter: for a
    /// gameProfile save the whole profile, about twice its length once encoded), and <c>Gameloft.Log.Info</c> takes a plain
    /// string, so the encode always runs, then the line is copied to logcat and game.log (which cuts it at 8,192 characters).
    /// Two of the three are log-only: <c>Federation.SendRequest</c>'s "Send http request: ... with parameters {3}" and
    /// <c>FedRequestMessage.PrepareToSend</c>'s "Send POST request ... with parameters {2}" (and its DELETE twin). There the
    /// <c>callvirt Object::ToString()</c> on the parameters becomes <c>call McvsFastSave.LogParameters(parameters)</c>, which returns
    /// the game's own text when <c>GameDataHooks.RequestLogParameters</c> answers null (parameters of at most 4,096 characters,
    /// the switch off) and a bounded summary (the names and lengths) for longer ones. The body (<c>Parameters.Content</c>, its own
    /// encode), the GET query and every error-path line (<c>SendRequest failed ... with parameters</c>) are unchanged, so the
    /// request is the same byte for byte.</item>
    /// </list>
    /// Both helpers forward to McvsOffline.Server.dll through [NoInlining] forwarders and fall back to the game's code when it is
    /// missing or throws (one <c>hooksMissing</c> latch). Every method is checked against the IL fingerprint of its build first
    /// (<c>get_IsModified</c> is the same on Android 1.17.32 and Steam 1.17.30; the two state machines differ in their source path
    /// strings), and a module that already has the helper is refused.
    /// </summary>
    public sealed class FastSavePatch : IlPatch
    {
        public const string SectionType = "Gameloft.OnlinePlatform.ProfileSection";
        public const string FederationType = "Gameloft.OnlinePlatform.Federation";
        public const string RequestType = "Gameloft.OnlinePlatform.FedRequestMessage";
        public const string ParametersType = "Gameloft.OnlinePlatform.RequestParameters";
        public const string UtilJsonType = "Gameloft.Util.Json";
        public const string HelperNamespace = "Gameloft.OnlinePlatform";
        public const string HelperType = "McvsFastSave";
        public const string HooksType = "McvsOffline.GameDataHooks";
        public const string ModifiedHook = "ProfileModified";
        public const string ParametersHook = "RequestLogParameters";

        /// <summary>The log lines whose parameters text is log-only (the format strings, exactly as shipped on both builds).</summary>
        public const string SendHttpFormat = "[{0}] Send http request: [{1}]/{2} with parameters {3}\n";
        public const string SendPostFormat = "[{0}] Send POST request {1} with parameters {2}";
        public const string SendDeleteFormat = "[{0}] Send DELETE request {1} with parameters {2}";

        public const string IsModifiedFingerprint = "903e0c20015b5c4e3597a81c3f4daf76c0be69077fa3c89792df81ee571ccf5c";
        public const string PcIsModifiedFingerprint = IsModifiedFingerprint;
        public const string SendRequestFingerprint = "8d8d0ee3a71fd3b414db177ce9f256580d85345f0aa6239d63e382c42a190925";
        public const string PcSendRequestFingerprint = "fd6ccbd9d02b8a10cf362f9ad6b32c1073fb97ee4fd85c69b93fcdfd82207c6d";
        public const string PrepareToSendFingerprint = "772c003b04a897c944b877f57e3ec7d6afa157be55e922985a83f444bab6ddeb";
        public const string PcPrepareToSendFingerprint = "0d75e077f9e695d5a54df55a1fcddacd25b08441c5680117fcfe89a71fd530b5";

        public override string Id => "fastsave";

        public override string AssemblyFile => "Gameloft.OnlinePlatform.dll";

        public override string Description => "profile saves: no normalize of the profile when the saved and the new text are the same or differ in length (ProfileSection.IsModified), and no URL encoding of a long request only for two log lines (Federation.SendRequest, FedRequestMessage.PrepareToSend; Gameloft.OnlinePlatform.dll)";

        public override void Apply(ModuleDefinition module, PatchContext context)
        {
            // ---- locate and verify
            PatchSites.RequireBuildAssembly(module, context, Id);
            string isModifiedPrint = ForBuild(context, IsModifiedFingerprint, PcIsModifiedFingerprint);
            string sendPrint = ForBuild(context, SendRequestFingerprint, PcSendRequestFingerprint);
            string preparePrint = ForBuild(context, PrepareToSendFingerprint, PcPrepareToSendFingerprint);
            if (module.GetType(HelperNamespace + "." + HelperType) != null)
                throw new PatchException("Gameloft.OnlinePlatform.dll is already patched: run the patcher on your original game files");
            TypeDefinition section = RequireType(module, SectionType);
            TypeDefinition federation = RequireType(module, FederationType);
            TypeDefinition request = RequireType(module, RequestType);
            TypeDefinition parameters = RequireType(module, ParametersType);

            MethodDefinition isModified = RequireMethod(section, "get_IsModified",
                m => !m.IsStatic && !m.HasParameters && m.ReturnType.MetadataType == MetadataType.Boolean, "bool get_IsModified()");
            RequireFingerprint(isModified, isModifiedPrint, "ProfileSection.IsModified");
            MethodDefinition send = StateMachine(federation, "SendRequest", m => m.Parameters.Count == 6 &&
                m.Parameters[0].ParameterType.FullName == RequestType && m.Parameters[1].ParameterType.FullName == "System.Net.Http.HttpCompletionOption");
            RequireFingerprint(send, sendPrint, "Federation.SendRequest(FedRequestMessage, HttpCompletionOption, ...) state machine");
            MethodDefinition prepare = StateMachine(request, "PrepareToSend", m => m.Parameters.Count == 2 && m.Parameters[0].ParameterType.FullName == "System.Uri");
            RequireFingerprint(prepare, preparePrint, "FedRequestMessage.PrepareToSend(Uri, CancellationToken) state machine");

            // IsModified, as fingerprinted: ldarg.0; callvirt get_SavedProfileString; call NormalizeJsonString; ldarg.0;
            // callvirt get_ProfileString; call NormalizeJsonString; call op_Inequality; ret
            var code = isModified.Body.Instructions;
            if (!(code.Count == 8 && code[0].OpCode == OpCodes.Ldarg_0 && IsCall(code[1], SectionType, "get_SavedProfileString") &&
                  IsCall(code[2], UtilJsonType, "NormalizeJsonString") && code[3].OpCode == OpCodes.Ldarg_0 &&
                  IsCall(code[4], SectionType, "get_ProfileString") && IsCall(code[5], UtilJsonType, "NormalizeJsonString") &&
                  IsCall(code[6], "System.String", "op_Inequality") && code[7].OpCode == OpCodes.Ret && !isModified.Body.HasVariables))
                throw new PatchException(isModified.FullName + ": the compare is not where the fingerprint says:\n" + Dump(isModified));
            var getSaved = (MethodReference)code[1].Operand;
            var getCurrent = (MethodReference)code[4].Operand;
            var normalize = (MethodReference)code[2].Operand;
            var inequality = (MethodReference)code[6].Operand;

            Instruction sendSite = LogOnlyToString(send, SendHttpFormat);
            Instruction postSite = LogOnlyToString(prepare, SendPostFormat);
            Instruction deleteSite = LogOnlyToString(prepare, SendDeleteFormat);
            var toString = (MethodReference)postSite.Operand;

            // ---- references
            TypeSystem ts = module.TypeSystem;
            MethodReference modifiedHook = ImportServerMethod(module, context, HooksType, ModifiedHook, "System.Int32", "System.Object", "System.String", "System.String");
            MethodReference parametersHook = ImportServerMethod(module, context, HooksType, ParametersHook, "System.String", "System.Object");

            // ---- the helper type
            TypeDefinition helper = PatchSites.AddHelperType(module, HelperNamespace, HelperType);
            // private static bool hooksMissing;   (set once a call to McvsOffline.Server.dll failed: the game's code from then on)
            var hooksMissing = new FieldDefinition("hooksMissing", FieldAttributes.Private | FieldAttributes.Static, ts.Boolean);
            helper.Fields.Add(hooksMissing);
            MethodDefinition forwardModified = PatchSites.Forwarder(helper, "ForwardModified", ts.Int32, modifiedHook, ts.Object, ts.String, ts.String);
            MethodDefinition forwardParameters = PatchSites.Forwarder(helper, "ForwardParameters", ts.String, parametersHook, ts.Object);
            MethodDefinition modified = IsModifiedHelper(helper, section, hooksMissing, forwardModified);
            MethodDefinition logParameters = LogParametersHelper(helper, parameters, hooksMissing, forwardParameters, toString);

            // ---- change 1: get_IsModified
            {
                MethodBody body = isModified.Body;
                body.Instructions.Clear();
                body.Variables.Add(new VariableDefinition(ts.String));
                body.Variables.Add(new VariableDefinition(ts.String));
                body.InitLocals = true;
                ILProcessor il = body.GetILProcessor();
                Instruction ret = il.Create(OpCodes.Ret);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Callvirt, getSaved);
                il.Emit(OpCodes.Stloc_0);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Callvirt, getCurrent);
                il.Emit(OpCodes.Stloc_1);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Ldloc_1);
                il.Emit(OpCodes.Call, modified);
                il.Emit(OpCodes.Dup);
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Ble_Un_S, ret);
                il.Emit(OpCodes.Pop);
                il.Emit(OpCodes.Ldloc_0);
                il.Emit(OpCodes.Call, normalize);
                il.Emit(OpCodes.Ldloc_1);
                il.Emit(OpCodes.Call, normalize);
                il.Emit(OpCodes.Call, inequality);
                il.Append(ret);
                PatchSites.FixShortBranches(isModified);
            }

            // ---- change 2: the log-only parameter texts (same stack shape: the parameters in, a string out)
            foreach (Instruction site in new[] { sendSite, postSite, deleteSite })
            {
                site.OpCode = OpCodes.Call;
                site.Operand = logParameters;
            }

            context.Notes.Add(isModified.FullName + ": the same text, or the gameProfile's texts of other lengths (16384 chars or more), are answered by " + HooksType + "." +
                              ModifiedHook + " without normalizing (settings embedded.profile.fastSave)");
            context.Notes.Add(send.DeclaringType.DeclaringType.Name + ".SendRequest and " + prepare.DeclaringType.DeclaringType.Name +
                              ".PrepareToSend (POST, DELETE): the log lines' parameters text comes from " + HelperNamespace + "." + HelperType +
                              ".LogParameters (a summary for long parameters instead of their URL encoding; the request body is unchanged)");
        }

        /// <summary>The MoveNext of the one async method <paramref name="name"/> of <paramref name="type"/> that <paramref name="filter"/> picks.</summary>
        private static MethodDefinition StateMachine(TypeDefinition type, string name, System.Func<MethodDefinition, bool> filter)
        {
            MethodDefinition method = RequireMethod(type, name, m => filter(m) && m.CustomAttributes.Any(a => a.AttributeType.Name == "AsyncStateMachineAttribute"),
                                                    "async method");
            CustomAttribute attribute = method.CustomAttributes.Single(a => a.AttributeType.Name == "AsyncStateMachineAttribute");
            TypeDefinition machine = (attribute.ConstructorArguments[0].Value as TypeReference)?.Resolve();
            if (machine == null || machine.DeclaringType != type) throw new PatchException(method.FullName + ": its state machine type was not found");
            return RequireMethod(machine, "MoveNext", m => !m.IsStatic && !m.HasParameters, "MoveNext()");
        }

        /// <summary>
        /// The <c>callvirt Object::ToString()</c> on <c>FedRequestMessage.Parameters</c> between <c>ldstr <paramref name="format"/></c> and
        /// the next <c>Gameloft.Log::Info</c>: exactly one, after the one <c>get_Parameters</c> there and before a <c>String::Format</c>.
        /// </summary>
        private static Instruction LogOnlyToString(MethodDefinition method, string format)
        {
            var code = method.Body.Instructions;
            int[] starts = Enumerable.Range(0, code.Count).Where(i => code[i].OpCode == OpCodes.Ldstr && (string)code[i].Operand == format).ToArray();
            if (starts.Length != 1) throw new PatchException(method.FullName + ": expected one log line \"" + format.TrimEnd('\n') + "\", found " + starts.Length);
            int end = -1;
            for (int i = starts[0] + 1; i < code.Count; i++)
            {
                if (IsCall(code[i], "Gameloft.Log", "Info")) { end = i; break; }
            }
            if (end < 0) throw new PatchException(method.FullName + ": no Log.Info after \"" + format.TrimEnd('\n') + "\"");
            var between = new List<int>(Enumerable.Range(starts[0] + 1, end - starts[0] - 1));
            int[] strings = between.Where(i => IsCall(code[i], "System.Object", "ToString") && code[i].OpCode == OpCodes.Callvirt).ToArray();
            int[] getters = between.Where(i => IsCall(code[i], RequestType, "get_Parameters")).ToArray();
            int[] formats = between.Where(i => IsCall(code[i], "System.String", "Format")).ToArray();
            if (strings.Length != 1 || getters.Length != 1 || formats.Length != 1 || !(getters[0] < strings[0] && strings[0] < formats[0]))
                throw new PatchException(method.FullName + ": the parameters text of \"" + format.TrimEnd('\n') + "\" is not where the fingerprint says:\n" + Dump(method));
            return code[strings[0]];
        }

        /// <summary>
        /// <code>
        /// internal static int IsModified(ProfileSection section, string saved, string current)
        /// {
        ///     int r = 2;                                                       // the game's compare
        ///     if (!hooksMissing) { try { r = ForwardModified(section, saved, current); } catch { hooksMissing = true; } }
        ///     return r;
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition IsModifiedHelper(TypeDefinition helper, TypeDefinition section, FieldDefinition hooksMissing, MethodDefinition forward)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("IsModified", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.Int32);
            method.Parameters.Add(new ParameterDefinition("section", ParameterAttributes.None, section));
            method.Parameters.Add(new ParameterDefinition("saved", ParameterAttributes.None, ts.String));
            method.Parameters.Add(new ParameterDefinition("current", ParameterAttributes.None, ts.String));
            method.Body.Variables.Add(new VariableDefinition(ts.Int32));
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction result = il.Create(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ldc_I4_2);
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
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = result, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }

        /// <summary>
        /// <code>
        /// internal static string LogParameters(RequestParameters parameters)
        /// {
        ///     string r = null;
        ///     if (!hooksMissing) { try { r = ForwardParameters(parameters); } catch { hooksMissing = true; } }
        ///     if (r == null) r = parameters.ToString();                        // the game's own text (the URL encoding)
        ///     return r;
        /// }
        /// </code>
        /// </summary>
        private static MethodDefinition LogParametersHelper(TypeDefinition helper, TypeDefinition parameters, FieldDefinition hooksMissing,
                                                            MethodDefinition forward, MethodReference toString)
        {
            TypeSystem ts = helper.Module.TypeSystem;
            var method = new MethodDefinition("LogParameters", MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig, ts.String);
            method.Parameters.Add(new ParameterDefinition("parameters", ParameterAttributes.None, parameters));
            method.Body.Variables.Add(new VariableDefinition(ts.String));
            method.Body.InitLocals = true;
            ILProcessor il = method.Body.GetILProcessor();
            Instruction check = il.Create(OpCodes.Ldloc_0);
            Instruction result = il.Create(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldsfld, hooksMissing);
            il.Emit(OpCodes.Brtrue_S, check);
            Instruction tryStart = il.Create(OpCodes.Ldarg_0);
            il.Append(tryStart);
            il.Emit(OpCodes.Call, forward);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Leave_S, check);
            Instruction handler = il.Create(OpCodes.Pop);
            il.Append(handler);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stsfld, hooksMissing);
            il.Emit(OpCodes.Leave_S, check);
            il.Append(check);
            il.Emit(OpCodes.Brtrue_S, result);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Callvirt, toString);
            il.Emit(OpCodes.Stloc_0);
            il.Append(result);
            il.Emit(OpCodes.Ret);
            method.Body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart, TryEnd = handler, HandlerStart = handler, HandlerEnd = check, CatchType = ts.Object,
            });
            helper.Methods.Add(method);
            return method;
        }
    }
}
