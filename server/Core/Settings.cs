using System;
using System.Collections.Generic;
using System.IO;
using McvsOffline.Server.Core.Json;
using McvsOffline.Server.Core.Storage;

namespace McvsOffline.Server.Core
{
    /// <summary>
    /// Player/host settings, stored as settings.json in the data directory (ARCHITECTURE §3 "Settings").
    /// <para>
    /// The document is the defaults deep-merged with the file, so unknown keys are preserved and modules can keep
    /// their own settings under their own key (read them with <see cref="GetBool"/> etc. and a default; no need to
    /// touch this file). Typed properties cover the settings several modules share.
    /// </para>
    /// <para>
    /// <see cref="Override"/> sets in-memory values (command line, tests) that are never saved. Overrides are applied
    /// over the file in the order they were set: an object deep-merges into the object at its path, anything else
    /// replaces the value. So <c>Override("assets", {"couponsEnabled": false})</c> leaves every other "assets.*" key
    /// as the file has it, and <c>Override("economy.xpMultiplier", 2)</c> is also visible through
    /// <c>GetObject("economy")</c>. Thread-safe.
    /// </para>
    /// </summary>
    public sealed class Settings
    {
        public const string FileName = "settings.json";

        public const string DefaultSuperCredential = "game:mcvsoffline";
        public const string DefaultSuperPassword = "mcvsoffline";
        public const string DefaultDataCenter = "mcvs";

        /// <summary>
        /// Marker of the build-30 change of <c>crm.botNames</c> (the in-match bots' generated names) from on to off: present once
        /// <see cref="Load"/> has applied it. Builds 28 and 29 wrote <c>true</c> into settings.json whenever the settings page's
        /// Reset or a toggle back on stored that key, so a stored <c>true</c> without this marker is turned off once; a player who
        /// turns it on from build 30 on keeps it.
        /// </summary>
        public const string BotNamesVersionKey = "crm.botNamesVersion";

        /// <summary>The value of <see cref="BotNamesVersionKey"/>: the build whose default (off) the stored value follows.</summary>
        public const long BotNamesVersion = 30;

        /// <summary>
        /// Marker of the build-33 change of <c>logging.fileLevel</c> from "debug" to "info" (issue #21: every request and response
        /// body went to server.log in the middle of a match). Every settings.json written before build 33 stored "debug" (the then
        /// default), so a stored "debug" without this marker becomes "info" once; a player who chooses debug from build 33 on keeps it.
        /// </summary>
        public const string FileLevelVersionKey = "logging.fileLevelVersion";

        /// <summary>The value of <see cref="FileLevelVersionKey"/>: the build whose default ("info") the stored value follows.</summary>
        public const long FileLevelVersion = 33;

        /// <summary>The settings page's "Diagnostics mode (for bug reports)" switch (build 33): see <see cref="BeginDiagnosticsModeStart"/>.</summary>
        public const string DiagnosticsModeKey = "diagnostics.mode";

        /// <summary>How many more starts the diagnostics mode runs (written by <see cref="BeginDiagnosticsModeStart"/>, not on the page).</summary>
        public const string DiagnosticsModeStartsLeftKey = "diagnostics.modeStartsLeft";

        /// <summary>The diagnostics mode lasts this many starts, then turns itself off.</summary>
        public const int DiagnosticsModeStarts = 3;

        private readonly object gate = new object();
        private readonly Dictionary<string, object> values;
        private readonly Dictionary<string, object> overrides = new Dictionary<string, object>(StringComparer.Ordinal);

        // values + overrides, rebuilt lazily after Set/Override (settings are read on every request; written rarely).
        private Dictionary<string, object> effective;

        /// <summary>Defaults only, not backed by a file.</summary>
        public Settings()
        {
            values = CreateDefaults();
        }

        private Settings(Dictionary<string, object> values, string filePath)
        {
            this.values = values;
            FilePath = filePath;
        }

        /// <summary>The file this instance was loaded from (null for in-memory settings).</summary>
        public string FilePath { get; private set; }

        /// <summary>
        /// True when <see cref="FilePath"/> exists but could not be read or is not a JSON object: this instance holds the
        /// defaults in memory and <see cref="Save"/> refuses to write them over the player's file (a typo must never
        /// cost the player's settings).
        /// </summary>
        public bool IsFallback { get; private set; }

        /// <summary>
        /// Why <see cref="IsFallback"/> is set: the read error, or the JSON parser's message (with its offset); null
        /// otherwise.
        /// </summary>
        public string LoadError { get; private set; }

        /// <summary>The default document. Order here is the order a fresh settings.json is written in.</summary>
        public static Dictionary<string, object> CreateDefaults()
        {
            var economy = new Dictionary<string, object>(StringComparer.Ordinal);
            economy["creditsMultiplier"] = 1.0;
            economy["versusCoinsMultiplier"] = 1.0;
            economy["xpMultiplier"] = 1.0;
            economy["priceMultiplier"] = 1.0;
            // The Cosmetic crate's opt-out, written so a new settings.json shows it (docs/design/economy-collector.md §4.4,
            // O7); its other keys stay implicit (CollectorOptions holds their defaults).
            var collector = new Dictionary<string, object>(StringComparer.Ordinal);
            collector["enabled"] = true;
            economy["collector"] = collector;

            var logging = new Dictionary<string, object>(StringComparer.Ordinal);
            logging["consoleLevel"] = "info";
            // Build 33 (issue #21): "info"; an older settings.json's stored "debug" is changed once (MigrateDefaults).
            logging["fileLevel"] = "info";
            logging["bodyLimit"] = 64L * 1024;
            logging["fileMaxBytes"] = 5L * 1024 * 1024;
            logging["fileCount"] = 5L;

            var d = new Dictionary<string, object>(StringComparer.Ordinal);
            d["port"] = (long)McvsConstants.DefaultPort;
            d["bind"] = "127.0.0.1";
            d["publicUrl"] = "";
            d["lanMode"] = false;
            d["unlockAll"] = false;
            d["devMenu"] = false;
            d["instantBots"] = true;
            d["economy"] = economy;
            d["superCredential"] = DefaultSuperCredential;
            d["superPassword"] = DefaultSuperPassword;
            d["dataCenter"] = DefaultDataCenter;
            d["logging"] = logging;
            return d;
        }

        /// <summary>
        /// Loads <paramref name="path"/> over the defaults. A missing file is created with the defaults; new default
        /// keys are added to an existing file. A file that cannot be read or parsed is left untouched: the defaults
        /// are used in memory (<see cref="IsFallback"/>) so a typo never destroys the player's settings.
        /// </summary>
        public static Settings Load(string path, Log log)
        {
            log = log ?? Log.Null;
            string full = Path.GetFullPath(path);
            Dictionary<string, object> doc = CreateDefaults();
            string text;
            try
            {
                text = AtomicFile.ReadAllTextOrNull(full);
            }
            catch (Exception ex)
            {
                log.Error("cannot read " + full + "; using defaults (the file is left unchanged)", ex);
                return Fallback(doc, full, log, ex.Message);
            }

            bool writeBack = text == null; // only a missing file is created
            if (text != null)
            {
                object parsed = null;
                string error = null;
                try
                {
                    parsed = MiniJson.Parse(text);
                    if (!(parsed is Dictionary<string, object>)) error = "the file is not a JSON object";
                }
                catch (JsonParseException ex)
                {
                    error = ex.Message;
                }
                if (error == null)
                {
                    var fileDoc = (Dictionary<string, object>)parsed;
                    writeBack = HasMissingKeys(doc, fileDoc);
                    JsonPath.DeepMerge(doc, fileDoc);
                }
                else
                {
                    log.Error(full + " is not a valid JSON object (" + error + "); using defaults (the file is left unchanged: fix it and restart)");
                    return Fallback(doc, full, log, error);
                }
            }

            var settings = new Settings(doc, full);
            settings.Validate(log);
            if (settings.MigrateDefaults(log)) writeBack = true;
            if (writeBack)
            {
                try
                {
                    settings.Save();
                }
                catch (Exception ex)
                {
                    log.Warn("cannot write " + full, ex);
                }
            }
            return settings;
        }

        private static Settings Fallback(Dictionary<string, object> defaults, string full, Log log, string error)
        {
            var fallback = new Settings(defaults, full);
            fallback.IsFallback = true;
            fallback.LoadError = error;
            fallback.Validate(log);
            fallback.MigrateDefaults(Log.Null);   // in memory only (the file stays as it is); a repair saves the marker with the defaults
            return fallback;
        }

        /// <summary>
        /// The settings page's repair of an unreadable file (design §4.4): renames <see cref="FilePath"/> to
        /// "settings.json.broken-&lt;yyyyMMddTHHmmssZ&gt;" next to it (a missing file is not an error), clears
        /// <see cref="IsFallback"/> and saves the in-memory document (the defaults). Returns the path the broken file was
        /// moved to, or null when there was no file any more. Throws <see cref="InvalidOperationException"/> unless this
        /// instance is a fallback backed by a file; I/O errors propagate (nothing is changed then). Thread-safe.
        /// </summary>
        public string MoveAsideAndReset(DateTime nowUtc)
        {
            lock (gate)
            {
                if (FilePath == null) throw new InvalidOperationException("settings are not backed by a file");
                if (!IsFallback) throw new InvalidOperationException(FilePath + " is readable; nothing to repair");
                string movedTo = null;
                if (File.Exists(FilePath))
                {
                    string stamp = nowUtc.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", System.Globalization.CultureInfo.InvariantCulture);
                    movedTo = FilePath + ".broken-" + stamp;
                    for (int n = 2; File.Exists(movedTo); n++)
                        movedTo = FilePath + ".broken-" + stamp + "-" + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    FileSystem.Rename(FilePath, movedTo);
                }
                IsFallback = false;
                LoadError = null;
                Save();
                return movedTo;
            }
        }

        /// <summary>
        /// Raised after <see cref="SetAndSave"/> has saved, with the paths it wrote (a fresh array), on the saving thread and
        /// outside the lock. A handler that throws is ignored and the others still run. For a host that applies a key at once
        /// (the PC's graphics.pcFpsLimit); most keys are simply read again where they are used.
        /// </summary>
        public event Action<ICollection<string>> Changed;

        /// <summary>
        /// Sets several persisted values and saves them in one step: when <see cref="Save"/> throws, every value is put
        /// back as it was (also keys that did not exist) and the exception propagates. Thread-safe. <see cref="Changed"/>
        /// follows a successful save.
        /// </summary>
        public void SetAndSave(IDictionary<string, object> changes)
        {
            if (changes == null) throw new ArgumentNullException("changes");
            Write(changes);
            Action<ICollection<string>> handlers = Changed;
            if (handlers == null) return;
            var keys = new string[changes.Count];
            changes.Keys.CopyTo(keys, 0);
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<ICollection<string>>)handler)((string[])keys.Clone());
                }
                catch (Exception)
                {
                }
            }
        }

        private void Write(IDictionary<string, object> changes)
        {
            lock (gate)
            {
                Dictionary<string, object> before = JsonValue.DeepCloneObject(values);
                try
                {
                    // Build 33 review: turning the diagnostics mode on or off (the page) clears a leftover count, so that turning
                    // it off and on again without a start in between still gives a new run of DiagnosticsModeStarts.
                    object mode;
                    bool modeFlips = changes.TryGetValue(DiagnosticsModeKey, out mode) &&
                                     (JsonValue.AsBool(mode) == true) != (JsonValue.AsBool(JsonPath.Get(values, DiagnosticsModeKey)) == true);
                    foreach (var kv in changes) JsonPath.Set(values, kv.Key, JsonValue.DeepClone(kv.Value));
                    if (modeFlips && !changes.ContainsKey(DiagnosticsModeStartsLeftKey) && JsonPath.Get(values, DiagnosticsModeStartsLeftKey) != null)
                        JsonPath.Set(values, DiagnosticsModeStartsLeftKey, 0L);
                    effective = null;
                    Save();
                }
                catch
                {
                    values.Clear();
                    foreach (var kv in before) values[kv.Key] = kv.Value;
                    effective = null;
                    throw;
                }
            }
        }

        /// <summary>
        /// Saves the document (without overrides) to <see cref="FilePath"/>, atomically. Throws for in-memory settings
        /// and for a <see cref="IsFallback"/> instance, which would replace the player's unreadable file with defaults.
        /// </summary>
        public void Save()
        {
            if (FilePath == null) throw new InvalidOperationException("settings are not backed by a file");
            if (IsFallback) throw new InvalidOperationException(FilePath + " could not be read; refusing to overwrite it with defaults");
            string text;
            lock (gate) text = MiniJson.Serialize(values, true) + "\n";
            lock (saveGate)
            {
                AtomicFile.WriteAllText(FilePath, text);
                lastSaveStamp = StampOf(FilePath);
                saves++;
            }
        }

        private readonly object saveGate = new object();
        private volatile string lastSaveStamp;
        private long saves;

        /// <summary>
        /// Build 37: the <see cref="StampOf"/> of the file as this process's last <see cref="Save"/> left it (null before the first
        /// save). Every writer in the process (the settings page, the game's PERFORMANCE page, the host's start) saves through this
        /// object, so a file on disk with this stamp was not edited outside the process.
        /// </summary>
        public string LastSaveStamp { get { return lastSaveStamp; } }

        /// <summary>Saves made by this object.</summary>
        public long Saves { get { lock (saveGate) return saves; } }

        /// <summary>"&lt;length&gt;:&lt;last-write ticks&gt;" of a file, "missing" or "unknown" (the settings page's file check).</summary>
        public static string StampOf(string path)
        {
            if (path == null) return "unknown";
            try
            {
                if (!File.Exists(path)) return "missing";
                return new FileInfo(path).Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":"
                       + File.GetLastWriteTimeUtc(path).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        // ------------------------------------------------------------------------- generic access

        /// <summary>A copy of the effective value (file + overrides) at a dotted path, or null.</summary>
        public object Get(string path)
        {
            lock (gate) return JsonValue.DeepClone(JsonPath.Get(Effective(), path));
        }

        public string GetString(string path, string defaultValue)
        {
            return JsonValue.AsString(Get(path)) ?? defaultValue;
        }

        public bool GetBool(string path, bool defaultValue)
        {
            return JsonValue.AsBool(Get(path)) ?? defaultValue;
        }

        public long GetLong(string path, long defaultValue)
        {
            return JsonValue.AsLong(Get(path)) ?? defaultValue;
        }

        public double GetDouble(string path, double defaultValue)
        {
            return JsonValue.AsDouble(Get(path)) ?? defaultValue;
        }

        /// <summary>A copy of the object at <paramref name="path"/>, or null.</summary>
        public Dictionary<string, object> GetObject(string path)
        {
            return Get(path) as Dictionary<string, object>;
        }

        /// <summary>Sets a persisted value (call <see cref="Save"/> to write it).</summary>
        public void Set(string path, object value)
        {
            lock (gate)
            {
                JsonPath.Set(values, path, JsonValue.DeepClone(value));
                effective = null;
            }
        }

        /// <summary>
        /// Sets an in-memory value that wins over the file and is never saved (e.g. --port). An object is deep-merged
        /// into the object at <paramref name="path"/>; see the class remarks.
        /// </summary>
        public void Override(string path, object value)
        {
            lock (gate)
            {
                overrides[path] = JsonValue.DeepClone(value);
                effective = null;
            }
        }

        /// <summary>Effective settings (file + overrides) as a new object, for diagnostics.</summary>
        public Dictionary<string, object> Snapshot()
        {
            lock (gate) return JsonValue.DeepCloneObject(Effective());
        }

        /// <summary>The effective document; callers hold <see cref="gate"/> and never hand it out uncloned.</summary>
        private Dictionary<string, object> Effective()
        {
            if (effective != null) return effective;
            var doc = JsonValue.DeepCloneObject(values);
            foreach (var kv in overrides)
            {
                var patch = kv.Value as Dictionary<string, object>;
                var existing = JsonPath.Get(doc, kv.Key) as Dictionary<string, object>;
                if (patch != null && existing != null) JsonPath.DeepMerge(existing, JsonValue.DeepCloneObject(patch));
                else JsonPath.Set(doc, kv.Key, JsonValue.DeepClone(kv.Value));
            }
            effective = doc;
            return doc;
        }

        // ------------------------------------------------------------------------- shared typed settings

        /// <summary>TCP port of the Federation server (default 51780).</summary>
        public int Port
        {
            get
            {
                long port = GetLong("port", McvsConstants.DefaultPort);
                return port >= 0 && port <= 65535 ? (int)port : McvsConstants.DefaultPort;
            }
        }

        /// <summary>Bind address: "127.0.0.1" (default), "0.0.0.0"/"*" for LAN, "::" for dual-stack.</summary>
        public string Bind { get { return GetString("bind", "127.0.0.1"); } }

        /// <summary>
        /// Base URL handed to clients (eve urls, pandora locate). Empty: http://127.0.0.1:&lt;port&gt;/, or the
        /// request's Host in LAN mode. Must keep an explicit non-80/443 port (report 02 §1.3 FormatUri).
        /// </summary>
        public string PublicUrl { get { return GetString("publicUrl", ""); } }

        /// <summary>LAN host mode: service URLs are built from the request's Host header (verify-C6 §5).</summary>
        public bool LanMode { get { return GetBool("lanMode", false); } }

        /// <summary>
        /// Opt-in unlock-all through the IAP inventory ledger (verify-C5 (c); server/Services/Unlocks). The unlock
        /// coupon codes are independent of this (assets.couponsEnabled).
        /// </summary>
        public bool UnlockAll { get { return GetBool("unlockAll", false); } }

        /// <summary>
        /// Dev cheat menu. The menu is ON by default over loopback in Embedded mode, so CRM must send
        /// IsDevelopment=false unless this is true (verify-C5 (a)).
        /// </summary>
        public bool DevMenu { get { return GetBool("devMenu", false); } }

        /// <summary>Instant bot-filled PvP: CRM Matchmaking MinPlayers 1 / MaxOpenTimeInSeconds 0 (verify-C4 §3.4).</summary>
        public bool InstantBots { get { return GetBool("instantBots", true); } }

        public double CreditsMultiplier { get { return GetDouble("economy.creditsMultiplier", 1.0); } }

        public double VersusCoinsMultiplier { get { return GetDouble("economy.versusCoinsMultiplier", 1.0); } }

        public double XpMultiplier { get { return GetDouble("economy.xpMultiplier", 1.0); } }

        public double PriceMultiplier { get { return GetDouble("economy.priceMultiplier", 1.0); } }

        /// <summary>
        /// Game-server super credential ("type:name"). It is repeated in args.txt and in the lobbyconfigs cmd_args,
        /// which the Controller splits on '-' (verify-C2 §1.4): no '-' and no whitespace allowed.
        /// </summary>
        public string SuperCredential { get { return GetString("superCredential", DefaultSuperCredential); } }

        public string SuperPassword { get { return GetString("superPassword", DefaultSuperPassword); } }

        /// <summary>Datacenter name returned by eve and passed as -DataCenter (same cmd_args restrictions).</summary>
        public string DataCenter { get { return GetString("dataCenter", DefaultDataCenter); } }

        public LogLevel ConsoleLogLevel { get { return LogEntry.ParseLevel(GetString("logging.consoleLevel", "info"), LogLevel.Info); } }

        public LogLevel FileLogLevel { get { return LogEntry.ParseLevel(GetString("logging.fileLevel", "info"), LogLevel.Info); } }

        /// <summary>Maximum characters of a request body/parameter written to the normal request log.</summary>
        public int LogBodyLimit { get { return (int)Num.Clamp(GetLong("logging.bodyLimit", 64 * 1024), 256, 64L * 1024 * 1024); } }

        public long LogFileMaxBytes { get { return Num.Max(64L * 1024, GetLong("logging.fileMaxBytes", 5L * 1024 * 1024)); } }

        public int LogFileCount { get { return (int)Num.Clamp(GetLong("logging.fileCount", 5), 1, 50); } }

        /// <summary>True when <paramref name="value"/> can be placed in lobbyconfigs cmd_args unchanged.</summary>
        public static bool IsCmdArgSafe(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (char c in value)
            {
                if (c == '-' || char.IsWhiteSpace(c)) return false;
            }
            return true;
        }

        private void Validate(Log log)
        {
            string credential = SuperCredential;
            int colon = credential.IndexOf(':');
            if (!IsCmdArgSafe(credential) || colon <= 0 || colon == credential.Length - 1 || credential.IndexOf(':', colon + 1) >= 0)
            {
                log.Warn("settings: superCredential '" + credential + "' must look like 'game:name' without '-' or spaces; using " + DefaultSuperCredential);
                Override("superCredential", DefaultSuperCredential);
            }
            if (!IsCmdArgSafe(SuperPassword))
            {
                log.Warn("settings: superPassword must be non-empty without '-' or spaces; using the default");
                Override("superPassword", DefaultSuperPassword);
            }
            if (!IsCmdArgSafe(DataCenter))
            {
                log.Warn("settings: dataCenter '" + DataCenter + "' must be non-empty without '-' or spaces; using " + DefaultDataCenter);
                Override("dataCenter", DefaultDataCenter);
            }
        }

        /// <summary>
        /// One-time changes of stored values whose default changed (<see cref="BotNamesVersionKey"/>, <see cref="FileLevelVersionKey"/>).
        /// Reads and writes the document only, never the overrides. True when the document changed (the caller saves it).
        /// </summary>
        private bool MigrateDefaults(Log log)
        {
            lock (gate)
            {
                bool changed = false;
                long? version = JsonValue.AsLong(JsonPath.Get(values, BotNamesVersionKey));
                if (!version.HasValue || version.Value < BotNamesVersion)
                {
                    if (JsonValue.AsBool(JsonPath.Get(values, "crm.botNames")) == true)
                    {
                        JsonPath.Set(values, "crm.botNames", false);
                        log.Info("settings: crm.botNames turned off once (build 30: the in-match bots use the game's own names by default; " +
                                 "builds 28 and 29 stored true for a reset or a toggle back on). Turn 'Generated bot names' on again to keep them.");
                    }
                    JsonPath.Set(values, BotNamesVersionKey, BotNamesVersion);
                    changed = true;
                }
                long? levelVersion = JsonValue.AsLong(JsonPath.Get(values, FileLevelVersionKey));
                if (!levelVersion.HasValue || levelVersion.Value < FileLevelVersion)
                {
                    string stored = JsonValue.AsString(JsonPath.Get(values, "logging.fileLevel"));
                    if (string.Equals(stored, "debug", StringComparison.OrdinalIgnoreCase))
                    {
                        JsonPath.Set(values, "logging.fileLevel", "info");
                        log.Info("settings: logging.fileLevel changed once from debug to info (build 33: request and response bodies no longer go " +
                                 "to server.log by default). Choose debug again under Diagnostics, server.log detail, to keep them; " +
                                 "'Diagnostics mode (for bug reports)' turns it on for 3 starts.");
                    }
                    JsonPath.Set(values, FileLevelVersionKey, FileLevelVersion);
                    changed = true;
                }
                if (changed) effective = null;
                return changed;
            }
        }

        /// <summary>
        /// The diagnostics mode at the start of a process (the embedded host, once per start, after <see cref="Load"/>): while
        /// <see cref="DiagnosticsModeKey"/> is true, this start runs in it (server.log at debug detail, hitch dumps; the host applies
        /// them) and <see cref="DiagnosticsModeStartsLeftKey"/> counts down from <see cref="DiagnosticsModeStarts"/>; the start that
        /// uses the last one turns the switch off for the next start. With the switch off a leftover count is cleared, so turning it
        /// on again starts a new run of <see cref="DiagnosticsModeStarts"/> (<see cref="SetAndSave"/> also clears it when it turns the
        /// switch on or off, for a switch turned off and on again between two starts). Saves the file when it changed (not for a fallback
        /// instance or in-memory settings; a failed save is logged and the start still runs in the mode). Returns the starts this
        /// one was (1 = the first of the run), or 0 when the mode is off. Thread-safe; never throws.
        /// </summary>
        public int BeginDiagnosticsModeStart(Log log)
        {
            log = log ?? Log.Null;
            int number;
            int left;
            lock (gate)
            {
                bool on = JsonValue.AsBool(JsonPath.Get(values, DiagnosticsModeKey)) == true;
                long? stored = JsonValue.AsLong(JsonPath.Get(values, DiagnosticsModeStartsLeftKey));
                if (!on)
                {
                    if (!stored.HasValue || stored.Value == 0) return 0;
                    JsonPath.Set(values, DiagnosticsModeStartsLeftKey, 0L);
                    effective = null;
                    number = 0;
                    left = 0;
                }
                else
                {
                    long current = stored.HasValue && stored.Value > 0 && stored.Value <= DiagnosticsModeStarts ? stored.Value : DiagnosticsModeStarts;
                    left = (int)current - 1;
                    number = DiagnosticsModeStarts - left;
                    JsonPath.Set(values, DiagnosticsModeStartsLeftKey, (long)left);
                    if (left == 0) JsonPath.Set(values, DiagnosticsModeKey, false);
                    effective = null;
                }
            }
            DiagnosticsModeStart = number;
            if (number > 0)
            {
                log.Info("settings: diagnostics mode, start " + number.ToString(System.Globalization.CultureInfo.InvariantCulture) + " of " +
                         DiagnosticsModeStarts.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                         ": server.log at debug detail and thread dumps of the first hitches of this start" +
                         (left == 0 ? "; the switch turns itself off for the next start" : ""));
            }
            if (FilePath == null || IsFallback) return number;
            try
            {
                Save();
            }
            catch (Exception ex)
            {
                log.Warn("cannot save " + FilePath + " (diagnostics mode count)", ex);
            }
            return number;
        }

        /// <summary>What <see cref="BeginDiagnosticsModeStart"/> returned for this instance (0: not in the diagnostics mode).</summary>
        public int DiagnosticsModeStart { get; private set; }

        private static bool HasMissingKeys(Dictionary<string, object> defaults, Dictionary<string, object> actual)
        {
            foreach (var kv in defaults)
            {
                object value;
                if (!actual.TryGetValue(kv.Key, out value)) return true;
                var d = kv.Value as Dictionary<string, object>;
                var a = value as Dictionary<string, object>;
                if (d != null && a != null && HasMissingKeys(d, a)) return true;
            }
            return false;
        }
    }
}
