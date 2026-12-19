using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using McvsOffline.Server.Core;
using McvsOffline.Server.Core.Http;
using McvsOffline.Server.Core.Json;
using McvsOffline.Server.Core.Storage;
using McvsOffline.Server.Services.Assets;
using McvsOffline.Server.Services.Crm.Collector;
using McvsOffline.Server.Services.Storage;

namespace McvsOffline.Server.Services.Admin
{
    /// <summary>
    /// <c>GET/POST settings</c>, <c>settings/reset</c>, <c>settings/file</c>, <c>settings/repair</c> and <c>codes</c>
    /// (design §4.4). The page writes the server's copy of settings.json (<c>ServerContext.Settings</c>: Set + Save, never a
    /// reload); one lock serializes every write.
    /// <para>
    /// The file check: the length and last-write time of settings.json are recorded at boot and after each of this
    /// module's saves; a file changed on disk since (edited by hand) answers 409 <c>file_changed</c> unless the request says
    /// <c>force</c>, which first copies the file to settings.json.bak-&lt;stamp&gt; (newest 3 kept). Build 37: a save made by
    /// the same process (the game's settings menu, the host) is followed, not a conflict.
    /// </para>
    /// </summary>
    internal sealed class SettingsApi
    {
        public const int MaxFileBytes = 256 * 1024;
        public const int KeptOverwrittenCopies = 3;

        private readonly AdminApi api;
        private readonly object writeGate = new object();
        private readonly Dictionary<string, string> bootValues = new Dictionary<string, string>(StringComparer.Ordinal);
        private string recordedStamp;
        private readonly List<string> inProcessStamps = new List<string>();   // earlier recorded stamps replaced by in-process saves (fingerprints still valid)
        private int inProcessFollowed;

        public SettingsApi(AdminApi api)
        {
            this.api = api;
            // The values of the restart keys as this process uses them, for restartPending.
            foreach (SettingDefinition def in SettingsSchema.Keys)
            {
                if (def.Apply == SettingsSchema.Restart) bootValues[def.Key] = Serialize(Settings.Get(def.Key));
            }
            // Build 39: the physics keys the page may reset are restart keys too.
            foreach (SettingDefinition def in SettingsSchema.PhysicsResetKeys)
            {
                bootValues[def.Key] = Serialize(Settings.Get(def.Key));
            }
            recordedStamp = DiskStamp();
        }

        private Settings Settings
        {
            get { return api.Context.Settings; }
        }

        public void Register()
        {
            api.Get("settings", "admin.settings.get", call => AdminJson.Ok(Describe()));
            api.Post("settings", "admin.settings.set", Set, 64 * 1024);
            api.Post("settings/reset", "admin.settings.reset", Reset, 16 * 1024);
            api.Get("settings/file", "admin.settings.file", FileText);
            api.Post("settings/repair", "admin.settings.repair", Repair, 1024);
            api.Get("codes", "admin.codes", call => AdminJson.Ok(Codes()));
        }

        /// <summary>The restart keys whose value differs from the one this process started with.</summary>
        public List<string> RestartPending()
        {
            var keys = new List<string>();
            foreach (var kv in bootValues)
            {
                if (Serialize(Settings.Get(kv.Key)) != kv.Value) keys.Add(kv.Key);
            }
            return keys;
        }

        // ------------------------------------------------------------------ GET settings

        public Dictionary<string, object> Describe()
        {
            var body = new Dictionary<string, object>(StringComparer.Ordinal);
            body["file"] = Settings.FilePath;
            body["fallback"] = Settings.IsFallback;
            body["error"] = Settings.LoadError;
            lock (writeGate)
            {
                FollowInProcessSaves();
                body["fingerprint"] = recordedStamp;
            }
            body["restartPending"] = ToObjects(RestartPending());

            var groups = new List<object>();
            // The platform's view (docs/design/pc-port.md §4.6): the PC host leaves out the Android-only keys.
            AdminHostInfo host = api.DescribeHost();
            foreach (SettingGroupView view in SettingsSchema.GroupsFor(host == null ? null : host.Platform))
            {
                SettingGroup group = view.Group;
                var keys = new List<object>();
                if (group.Id == "advanced")
                {
                    foreach (var kv in view.Advanced)
                    {
                        Dictionary<string, object> entry = DescribeAdvanced(kv.Key, kv.Value);
                        string help;
                        if (view.AdvancedHelp.TryGetValue(kv.Key, out help)) entry["help"] = help;
                        keys.Add(entry);
                    }
                }
                else
                {
                    foreach (SettingDefinition def in view.Keys)
                    {
                        Dictionary<string, object> entry = SettingsSchema.Describe(def);
                        string invalidNote;
                        entry["value"] = SettingsSchema.Read(def, Settings, out invalidNote);
                        if (invalidNote != null)
                        {
                            entry["invalidStored"] = true;
                            entry["invalidNote"] = invalidNote;
                        }
                        keys.Add(entry);
                    }
                }
                var g = new Dictionary<string, object>(StringComparer.Ordinal);
                g["id"] = group.Id;
                g["label"] = group.Label;
                g["keys"] = keys;
                groups.Add(g);
            }
            body["groups"] = groups;

            var presets = new List<object>();
            foreach (SettingPreset preset in SettingsSchema.Presets)
            {
                var p = new Dictionary<string, object>(StringComparer.Ordinal);
                p["id"] = preset.Id;
                p["label"] = preset.Label;
                p["values"] = new Dictionary<string, object>(preset.Values, StringComparer.Ordinal);
                presets.Add(p);
            }
            body["presets"] = presets;

            // Build 37: the new page's layout (tabs, sections, master switches with their state); groups and presets above stay
            // as they were for an older page (docs/design/settings-page.md §4.4).
            string platform = host == null ? null : host.Platform;
            body["layout"] = SettingsLayout.Describe(platform, key =>
            {
                // Build 40: the platform's default (SettingsSchema.ForPlatform) for a key settings.json lacks.
                SettingDefinition def = SettingsSchema.FindFor(key, platform);
                if (def == null) return null;
                string ignored;
                return SettingsSchema.Read(def, Settings, out ignored);
            });
            // How many starts the diagnostics mode still runs (host-written, read-only): the page's "2 starts left".
            object startsLeft = Settings.Get(Settings.DiagnosticsModeStartsLeftKey);
            body["diagnosticsModeStartsLeft"] = startsLeft is long ? startsLeft : startsLeft is double ? (object)(long)(double)startsLeft : null;
            body["physicsReset"] = DescribePhysicsReset();
            return body;
        }

        /// <summary>
        /// Build 39 (the device report's item 6): the physics keys left away from their defaults (an earlier A/B), for the page's
        /// note and its "Reset physics to defaults" (it stages <c>defaults</c> as edits; the normal Save writes them). Null when all
        /// are the defaults.
        /// </summary>
        private Dictionary<string, object> DescribePhysicsReset()
        {
            List<KeyValuePair<SettingDefinition, object>> differs = SettingsSchema.PhysicsNotDefault(Settings);
            if (differs.Count == 0) return null;
            var list = new List<object>();
            foreach (var kv in differs)
            {
                var d = new Dictionary<string, object>(StringComparer.Ordinal);
                d["key"] = kv.Key.Key;
                d["label"] = kv.Key.Label;
                d["value"] = ShowPlain(kv.Value);
                d["default"] = ShowPlain(kv.Key.Default);
                list.Add(d);
            }
            var defaults = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (SettingDefinition def in SettingsSchema.PhysicsResetKeys) defaults[def.Key] = JsonValue.DeepClone(def.Default);
            var o = new Dictionary<string, object>(StringComparer.Ordinal);
            o["differs"] = list;
            o["defaults"] = defaults;
            return o;
        }

        private Dictionary<string, object> DescribeAdvanced(string key, string label)
        {
            object value = Settings.Get(key);
            var o = new Dictionary<string, object>(StringComparer.Ordinal);
            o["key"] = key;
            o["label"] = label;
            o["type"] = TypeOf(value);
            o["editable"] = false;
            // Build 39: a physics key the page may reset says when its reset applies (the Save bar counts it as a restart change).
            if (ResetOnly(key) != null) o["apply"] = SettingsSchema.Restart;
            switch (key)
            {
                case "superPassword":
                    o["display"] = "•••• (" + (Settings.SuperPassword == Settings.DefaultSuperPassword ? "default" : "custom") + ")";
                    return o;
                case "crm.overlay":
                    o["display"] = value == null ? "not set" : "set, " + MiniJson.Serialize(value).Length.ToString(CultureInfo.InvariantCulture) + " characters";
                    return o;
                case "crm.pointcutActions":
                case "assets.coupons":
                {
                    int count = value is List<object> ? ((List<object>)value).Count
                        : value is Dictionary<string, object> ? ((Dictionary<string, object>)value).Count : 0;
                    o["display"] = value == null ? "none" : count.ToString(CultureInfo.InvariantCulture);
                    return o;
                }
            }
            if (value is Dictionary<string, object> || value is List<object>)
            {
                o["display"] = MiniJson.Serialize(value);
                return o;
            }
            o["value"] = value;
            o["display"] = value == null ? "(default)" : value is string ? (string)value : MiniJson.Serialize(value);
            return o;
        }

        private static string TypeOf(object value)
        {
            if (value is bool) return SettingsSchema.TypeBool;
            if (value is long) return SettingsSchema.TypeInt;
            if (value is double) return SettingsSchema.TypeNumber;
            if (value is string) return SettingsSchema.TypeString;
            if (value is List<object>) return "array";
            if (value is Dictionary<string, object>) return "object";
            return "unknown";
        }

        // ------------------------------------------------------------------ POST settings / settings/reset

        private HttpResponse Set(AdminCall call)
        {
            var changes = JsonValue.GetObject(call.Body, "changes");
            if (changes == null) return AdminJson.Error(HttpStatus.BadRequest, "bad_request", "\"changes\" must be an object.");
            return Apply(changes, call.Body);
        }

        private HttpResponse Reset(AdminCall call)
        {
            List<object> keys = JsonValue.GetArray(call.Body, "keys");
            if (keys == null) return AdminJson.Error(HttpStatus.BadRequest, "bad_request", "\"keys\" must be a list of setting names.");
            var changes = new Dictionary<string, object>(StringComparer.Ordinal);
            var notEditable = new List<object>();
            // Build 40: a reset writes the platform's default (Android's own for the two CRM settings).
            string platform = Platform();
            foreach (object k in keys)
            {
                string key = k as string;
                SettingDefinition def = key == null ? null : SettingsSchema.FindFor(key, platform) ?? ResetOnly(key);
                if (def == null) notEditable.Add(key);
                else changes[key] = JsonValue.DeepClone(def.Default);
            }
            if (notEditable.Count > 0) return NotEditable(notEditable);
            return Apply(changes, call.Body);
        }

        /// <summary>The write pipeline of §4.4 (steps 1-6): all or nothing.</summary>
        private HttpResponse Apply(Dictionary<string, object> changes, Dictionary<string, object> body)
        {
            // Build 40: the platform's definitions (SettingsSchema.ForPlatform), read before the lock (the host's Describe).
            string platform = Platform();
            lock (writeGate)
            {
                // 1. A broken settings.json is repaired first (the page shows the repair panel).
                if (Settings.IsFallback)
                    return AdminJson.Error(HttpStatus.Conflict, "settings_fallback",
                                           "settings.json could not be read. Repair it first (Settings shows how).");

                // 2. Allowlist and validation; nothing is written when anything is wrong. Build 39: a reset-only physics key
                // passes with its default value only (SettingsSchema.FindResetOnly).
                var notEditable = new List<object>();
                var defs = new Dictionary<string, SettingDefinition>(StringComparer.Ordinal);
                foreach (var kv in changes)
                {
                    SettingDefinition found = SettingsSchema.FindFor(kv.Key, platform) ?? SettingsSchema.FindResetOnly(kv.Key, kv.Value);
                    if (found == null) notEditable.Add(kv.Key);
                    else defs[kv.Key] = found;
                }
                if (notEditable.Count > 0) return NotEditable(notEditable);
                var normalized = new Dictionary<string, object>(StringComparer.Ordinal);
                var problems = new List<object>();
                foreach (var kv in changes)
                {
                    SettingDefinition def = defs[kv.Key];
                    object value;
                    string problem;
                    if (SettingsSchema.Validate(def, kv.Value, out value, out problem))
                    {
                        normalized[kv.Key] = value;
                    }
                    else
                    {
                        var p = new Dictionary<string, object>(StringComparer.Ordinal);
                        p["key"] = kv.Key;
                        p["message"] = problem;
                        problems.Add(p);
                    }
                }
                if (problems.Count > 0)
                    return AdminJson.Error(HttpStatus.BadRequest, "invalid", "Some values are not valid.", AdminJson.Details("problems", problems));

                // 3. The file on disk must still be the one this module last saw.
                bool force = JsonValue.GetBool(body, "force");
                string fingerprint = JsonValue.GetString(body, "fingerprint");
                FollowInProcessSaves();
                string onDisk = DiskStamp();
                bool changedOnDisk = onDisk != recordedStamp;
                bool stale = fingerprint != null && fingerprint != recordedStamp && !inProcessStamps.Contains(fingerprint);
                string overwrittenCopy = null;
                if ((changedOnDisk || stale) && !force)
                {
                    return AdminJson.Error(HttpStatus.Conflict, "file_changed",
                                           "settings.json was changed outside this page since it was loaded.",
                                           AdminJson.Details("fingerprint", onDisk));
                }
                var warnings = new List<object>();
                if (changedOnDisk && force)
                {
                    try
                    {
                        overwrittenCopy = KeepOverwrittenCopy();
                    }
                    catch (Exception ex)
                    {
                        api.Log.Warn("admin: could not copy settings.json before overwriting it", ex);
                        return AdminJson.Error(HttpStatus.InternalServerError, "save_failed",
                                               "settings.json could not be copied before overwriting it: " + ex.Message);
                    }
                }

                // 4. A backup of the current player's save before a risky change.
                var oldValues = new Dictionary<string, object>(StringComparer.Ordinal);
                bool backupWanted = false;
                foreach (var kv in normalized)
                {
                    SettingDefinition def = defs[kv.Key];
                    string invalidNote;
                    object old = SettingsSchema.Read(def, Settings, out invalidNote);
                    oldValues[kv.Key] = old;
                    if (def.BackupBefore == "any" && !JsonValue.DeepEquals(old, kv.Value)) backupWanted = true;
                    if (def.BackupBefore == "enable" && Equals(old, false) && Equals(kv.Value, true)) backupWanted = true;
                }
                object backup = null;
                if (backupWanted) backup = TakeBackup(warnings);

                // 5. Write everything or nothing.
                try
                {
                    Settings.SetAndSave(Writes(normalized));
                }
                catch (Exception ex)
                {
                    api.Log.Error("admin: saving settings.json failed", ex);
                    return AdminJson.Error(HttpStatus.InternalServerError, "save_failed", "settings.json could not be saved: " + ex.Message);
                }
                TakeOwnWrite();

                // 6. The answer, and one log line per change.
                var applied = new List<object>();
                bool restartRequired = false;
                foreach (var kv in normalized)
                {
                    SettingDefinition def = defs[kv.Key];
                    var a = new Dictionary<string, object>(StringComparer.Ordinal);
                    a["key"] = kv.Key;
                    a["apply"] = def.Apply;
                    applied.Add(a);
                    if (def.Apply == SettingsSchema.Restart) restartRequired = true;
                    string line = "admin: settings " + kv.Key + " " + Show(oldValues[kv.Key]) + " -> " + Show(kv.Value) + " (" + def.Apply + ")";
                    api.Log.Info(line);
                    // Build 39: the save's lines in the host's log too (bootstrap.log on the phone). Review fix: testers post that log,
                    // so a free-text value (a country, a redeem code) prints there as its length only; server.log keeps the value.
                    var hostLog = api.Host as IAdminHostLog;
                    if (hostLog != null)
                        hostLog.HostLine("admin: settings " + kv.Key + " " + ShowForHost(def, oldValues[kv.Key]) + " -> " + ShowForHost(def, kv.Value) + " (" + def.Apply + ")");
                }
                // Build 38: the save's lines reach the player's copy of the logs now, not at the next 30 s cycle (the build-37 log's
                // last save was missing from Download/: the game went to the background 3 s after it).
                var copy = api.Host as IAdminLogCopy;
                if (copy != null) copy.LogsChanged();
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                result["ok"] = true;
                result["applied"] = applied;
                result["restartRequired"] = restartRequired;
                result["backup"] = backup;
                result["warnings"] = warnings;
                result["overwrittenCopy"] = overwrittenCopy;
                result["settings"] = Describe();
                return AdminJson.Ok(result);
            }
        }

        /// <summary>
        /// What step 5 writes: the changes, except that a Cosmetic crate key written while <c>economy.collector</c> is not
        /// an object (the shorthand <c>"collector": false</c>, or a value the collector cannot read, which is off) first
        /// turns it into <c>{"enabled": &lt;what the collector read&gt;}</c>. Writing the sub-key alone would replace the
        /// value with an object without <c>enabled</c>, and so switch the crate back on.
        /// </summary>
        private Dictionary<string, object> Writes(Dictionary<string, object> normalized)
        {
            object collector = Settings.Get(CollectorOptions.SettingsPath);
            bool touchesCollector = false;
            foreach (string key in normalized.Keys)
            {
                if (key.StartsWith(CollectorOptions.SettingsPath + ".", StringComparison.Ordinal)) touchesCollector = true;
            }
            if (!touchesCollector || collector == null || collector is Dictionary<string, object>) return normalized;

            var block = new Dictionary<string, object>(StringComparer.Ordinal);
            block["enabled"] = CollectorOptions.FromSettings(Settings, null).Enabled;
            api.Log.Info("admin: settings " + CollectorOptions.SettingsPath + " " + MiniJson.Serialize(collector) + " is written as an object "
                         + "with enabled = " + ((bool)block["enabled"] ? "true" : "false") + " (the kill switch kept)");
            var writes = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var kv in normalized)
            {
                // The catalogue's collector keys are direct children of economy.collector.
                if (kv.Key.StartsWith(CollectorOptions.SettingsPath + ".", StringComparison.Ordinal))
                    block[kv.Key.Substring(CollectorOptions.SettingsPath.Length + 1)] = kv.Value;
                else writes[kv.Key] = kv.Value;
            }
            writes[CollectorOptions.SettingsPath] = block;
            return writes;
        }

        private object TakeBackup(List<object> warnings)
        {
            Func<string, string, BackupInfo> create = api.CreateBackup;
            if (create == null)
            {
                warnings.Add("Backups are not available in this build: no backup was made.");
                return null;
            }
            CurrentPlayer player = api.CurrentPlayer();
            if (player == null || player.AccountId == null)
            {
                warnings.Add("The current player is not known: no backup was made.");
                return null;
            }
            try
            {
                BackupInfo info = create(player.AccountId, "presettings");
                if (info == null)
                {
                    warnings.Add("There is no save of the current player yet: no backup was made.");
                    return null;
                }
                var o = new Dictionary<string, object>(StringComparer.Ordinal);
                o["id"] = info.Id;
                api.Log.Info("admin: settings: backup " + info.Id + " of " + player.AccountId + " before the change");
                return o;
            }
            catch (Exception ex)
            {
                api.Log.Warn("admin: settings: the backup before the change failed", ex);
                warnings.Add("The backup failed (" + ex.Message + "); the change was saved anyway.");
                return null;
            }
        }

        /// <summary>Build 40: the host's platform (<c>AdminHostInfo.Platform</c>), or null without a host.</summary>
        private string Platform()
        {
            AdminHostInfo host = api.DescribeHost();
            return host == null ? null : host.Platform;
        }

        /// <summary>Build 39: a reset-only physics key's definition (its default is what a reset writes), or null.</summary>
        private static SettingDefinition ResetOnly(string key)
        {
            foreach (SettingDefinition def in SettingsSchema.PhysicsResetKeys)
            {
                if (string.Equals(def.Key, key, StringComparison.Ordinal)) return SettingsSchema.FindResetOnly(key, def.Default);
            }
            return null;
        }

        private static HttpResponse NotEditable(List<object> keys)
        {
            return AdminJson.Error(HttpStatus.BadRequest, "not_editable", "These settings cannot be changed from this page.",
                                   AdminJson.Details("keys", keys));
        }

        // ------------------------------------------------------------------ settings/file, settings/repair

        private HttpResponse FileText(AdminCall call)
        {
            if (!Settings.IsFallback || Settings.FilePath == null)
                return AdminJson.Error(HttpStatus.NotFound, "not_found", "settings.json is readable.");
            string text;
            try
            {
                byte[] bytes = ReadPrefix(Settings.FilePath, MaxFileBytes + 1);
                bool truncated = bytes.Length > MaxFileBytes;
                text = new UTF8Encoding(false, false).GetString(bytes, 0, Math.Min(bytes.Length, MaxFileBytes));
                if (truncated) text += "\n[... the file is longer than 256 KiB; the rest is not shown]\n";
            }
            catch (Exception ex)
            {
                text = "(settings.json cannot be read: " + ex.Message + ")";
            }
            return AdminJson.WithApiHeaders(HttpResponse.Text(MaskSuperPassword(text)));
        }

        private HttpResponse Repair(AdminCall call)
        {
            if (JsonValue.GetString(call.Body, "confirm") != "move-aside")
                return AdminJson.Error(HttpStatus.BadRequest, "invalid", "Confirm with \"move-aside\".");
            lock (writeGate)
            {
                if (!Settings.IsFallback)
                    return AdminJson.Error(HttpStatus.Conflict, "invalid", "settings.json is readable: there is nothing to repair.");
                string moved;
                try
                {
                    moved = Settings.MoveAsideAndReset(api.Context.Clock.UtcNow);
                }
                catch (Exception ex)
                {
                    api.Log.Error("admin: repairing settings.json failed", ex);
                    return AdminJson.Error(HttpStatus.InternalServerError, "save_failed", "settings.json could not be repaired: " + ex.Message);
                }
                TakeOwnWrite();
                string name = moved == null ? null : Path.GetFileName(moved);
                api.Log.Warn("admin: the unreadable settings.json was moved aside" + (name == null ? "" : " to " + name)
                             + "; the defaults were saved (the host adds its keys at the next start)");
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                result["ok"] = true;
                result["movedTo"] = name;
                result["restartRequired"] = true;
                return AdminJson.Ok(result);
            }
        }

        /// <summary>
        /// Every <c>"superPassword"</c> member's string value replaced by <c>"***"</c>: a character scan for the name, ':'
        /// and a JSON string literal, so it also works on a file that does not parse.
        /// </summary>
        internal static string MaskSuperPassword(string text)
        {
            const string name = "\"superPassword\"";
            if (text == null || text.IndexOf(name, StringComparison.Ordinal) < 0) return text;
            var sb = new StringBuilder(text.Length);
            int copied = 0;
            int at = text.IndexOf(name, StringComparison.Ordinal);
            while (at >= 0)
            {
                int i = at + name.Length;
                while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
                if (i < text.Length && text[i] == ':')
                {
                    i++;
                    while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
                    if (i < text.Length && text[i] == '"')
                    {
                        int end = i + 1;
                        while (end < text.Length && text[end] != '"' && text[end] != '\n')
                        {
                            if (text[end] == '\\') end++;
                            end++;
                        }
                        end = Math.Min(end, text.Length);
                        bool closed = end < text.Length && text[end] == '"';
                        sb.Append(text, copied, i - copied).Append("\"***\"");
                        copied = closed ? end + 1 : end;
                        at = text.IndexOf(name, copied, StringComparison.Ordinal);
                        continue;
                    }
                }
                at = text.IndexOf(name, at + name.Length, StringComparison.Ordinal);
            }
            sb.Append(text, copied, text.Length - copied);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ codes

        private Dictionary<string, object> Codes()
        {
            var list = new List<object>();
            CouponCatalog catalog = CouponCatalog.Load(api.Context.Content, Settings, api.Log);
            foreach (CouponDescription coupon in catalog.Describe())
            {
                var o = new Dictionary<string, object>(StringComparer.Ordinal);
                o["code"] = coupon.Code;
                o["description"] = coupon.Description;
                o["numericSuffix"] = coupon.NumericSuffix;
                o["delivery"] = coupon.Delivery;   // "ledger": items arrive in batches; "inbox": one inbox message
                o["rewards"] = (long)coupon.Rewards;
                if (coupon.TooLargeForTheInbox)
                    o["warning"] = coupon.Rewards + " rewards are too many for one inbox message (at most "
                                   + CouponCatalog.MaxInboxRewards + "): redeeming it is refused. Split it, or, if it holds only unlocks (each quantity 1), give it \"delivery\": \"ledger\".";
                else if (coupon.SkippedOnTheLedger > 0)
                    o["warning"] = coupon.SkippedOnTheLedger + " of its rewards have a quantity other than 1: a ledger code grants only unlocks, "
                                   + "so they are skipped while the game says the code was redeemed. Give it \"delivery\": \"inbox\" "
                                   + "(at most " + CouponCatalog.MaxInboxRewards + " rewards) or move them to an inbox code.";
                list.Add(o);
            }
            var body = new Dictionary<string, object>(StringComparer.Ordinal);
            body["codes"] = list;
            body["pageCode"] = Settings.GetString("admin.redeemCode", "MCVSOFFLINE");
            body["enabled"] = Settings.GetBool("assets.couponsEnabled", true);
            return body;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>"&lt;length&gt;:&lt;last-write ticks&gt;" of settings.json, "missing" or "unknown".</summary>
        private string DiskStamp()
        {
            return Settings.StampOf(Settings.FilePath);
        }

        /// <summary>
        /// Build 37 (the owner's build-36 log: the game's PERFORMANCE page saved <c>graphics.msaa</c>, then the page's Save got 409
        /// "edited outside the page", a WARN and a needless .bak): a file whose stamp is the one this process's own last save left
        /// (<see cref="Settings.LastSaveStamp"/>: the game's settings menu, the host) is taken as the recorded one; the stamps it
        /// replaces stay valid as page fingerprints (the page sends only its changed keys, and the in-process write is already in
        /// the same <see cref="Settings"/> object, so nothing is lost). 409 stays for a file changed outside the process. Under
        /// <see cref="writeGate"/>.
        /// </summary>
        private void FollowInProcessSaves()
        {
            string onDisk = DiskStamp();
            if (onDisk == recordedStamp || onDisk != Settings.LastSaveStamp) return;
            RememberInProcess(recordedStamp);
            recordedStamp = onDisk;
            inProcessFollowed++;
            api.Log.Info("admin: settings.json was saved by the game (its own settings menu or the host) since the page's last look: not a change outside the page");
        }

        /// <summary>
        /// After this module's own write (a Save, forced or not, or a Repair): the new file is the reference, and the fingerprints
        /// remembered from in-process saves are dropped. Otherwise a page loaded before the game's own save, then left open while
        /// another page session saved, would still pass with its old fingerprint and overwrite that session's values (build-37
        /// review). Under <see cref="writeGate"/>.
        /// </summary>
        private void TakeOwnWrite()
        {
            recordedStamp = DiskStamp();
            inProcessStamps.Clear();
        }

        private void RememberInProcess(string stamp)
        {
            if (stamp == null || inProcessStamps.Contains(stamp)) return;
            inProcessStamps.Add(stamp);
            if (inProcessStamps.Count > 16) inProcessStamps.RemoveAt(0);
        }

        /// <summary>Tests: how often the recorded stamp followed a save made elsewhere in the process.</summary>
        internal int InProcessFollowed { get { lock (writeGate) return inProcessFollowed; } }

        /// <summary>Copies settings.json to settings.json.bak-&lt;yyyyMMddTHHmmssZ&gt; (newest 3 kept); its name, or null.</summary>
        private string KeepOverwrittenCopy()
        {
            string path = Settings.FilePath;
            if (path == null || !System.IO.File.Exists(path)) return null;
            string stamp = api.Context.Clock.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
            string copy = path + ".bak-" + stamp;
            for (int n = 2; System.IO.File.Exists(copy); n++) copy = path + ".bak-" + stamp + "-" + n.ToString(CultureInfo.InvariantCulture);
            AtomicFile.WriteAllBytes(copy, System.IO.File.ReadAllBytes(path));
            string directory = Path.GetDirectoryName(path);
            var copies = new List<string>(Directory.GetFiles(directory, Path.GetFileName(path) + ".bak-*"));
            // Oldest first by write time (a name can be reused after its copy was pruned), then by name.
            copies.Sort((a, b) =>
            {
                int c = System.IO.File.GetLastWriteTimeUtc(a).CompareTo(System.IO.File.GetLastWriteTimeUtc(b));
                return c != 0 ? c : string.CompareOrdinal(a, b);
            });
            for (int i = 0; i < copies.Count - KeptOverwrittenCopies; i++)
            {
                try { System.IO.File.Delete(copies[i]); } catch (Exception) { }
            }
            api.Log.Warn("admin: settings.json was edited outside the page; the page overwrites it (the edited file is kept as "
                         + Path.GetFileName(copy) + ")");
            return Path.GetFileName(copy);
        }

        private static byte[] ReadPrefix(string path, int max)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                var buffer = new byte[(int)Math.Min(max, stream.Length)];
                int read = 0;
                while (read < buffer.Length)
                {
                    int n = stream.Read(buffer, read, buffer.Length - read);
                    if (n <= 0) break;
                    read += n;
                }
                if (read == buffer.Length) return buffer;
                var shorter = new byte[read];
                Buffer.BlockCopy(buffer, 0, shorter, 0, read);
                return shorter;
            }
        }

        private static string Serialize(object value)
        {
            return value == null ? "null" : MiniJson.Serialize(value);
        }

        /// <summary>A value for a log line: numbers without a trailing ".0", strings quoted.</summary>
        /// <summary>
        /// Build 39 review: a value as the host's copy of a save line shows it (bootstrap.log, which testers post): a bool, a number,
        /// null or one of the key's fixed choices as <see cref="Show"/> writes it; any other text as "(text, N chars)"; a list or an
        /// object as its size only.
        /// </summary>
        internal static string ShowForHost(SettingDefinition def, object value)
        {
            if (value == null || value is bool || value is double || value is long || value is int) return Show(value);
            var text = value as string;
            if (text != null)
            {
                if (def != null && def.Options != null && def.Options.Contains(text)) return Show(text);
                return "(text, " + text.Length.ToString(CultureInfo.InvariantCulture) + (text.Length == 1 ? " char)" : " chars)");
            }
            var list = value as System.Collections.IList;
            if (list != null) return "(a list of " + list.Count.ToString(CultureInfo.InvariantCulture) + ")";
            var map = value as System.Collections.IDictionary;
            if (map != null) return "(an object of " + map.Count.ToString(CultureInfo.InvariantCulture) + (map.Count == 1 ? " key)" : " keys)");
            return "(a value)";
        }

        /// <summary>Build 39 review: a physics value for the page's note, a text without JSON quotes ("auto", not "\"auto\"").</summary>
        private static string ShowPlain(object value)
        {
            var text = value as string;
            return text ?? Show(value);
        }

        private static string Show(object value)
        {
            if (value is double)
            {
                double d = (double)value;
                return Num.IsIntegralLong(d) ? ((long)d).ToString(CultureInfo.InvariantCulture) : d.ToString("R", CultureInfo.InvariantCulture);
            }
            return Serialize(value);
        }

        private static List<object> ToObjects(List<string> values)
        {
            var list = new List<object>(values.Count);
            foreach (string v in values) list.Add(v);
            return list;
        }
    }
}
