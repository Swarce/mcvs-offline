// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent: compiled into the embedded DLL, into the net8 tests and into the patcher tests' server fixture.
// Self-contained on purpose (System only): the patch fixtures compile this file alone.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace McvsOffline
{
    /// <summary>
    /// Entry points of the build-30 hitch patches (the owner's S22 log of one bot match: the game thread stopped for seconds at
    /// the match start and on the results screen). Both keep the game's behaviour identical and only skip work whose result is
    /// already known; both are called by the patched IL through a guarded forwarder, so a failure here means "do it the game's
    /// way". They run on the game thread (and on whatever thread the game calls them from): cheap, never throw.
    /// <list type="bullet">
    /// <item>Patch 'crmtables' (Gameloft.Engine <c>Database.Changer</c> setter): <see cref="SameCrmChanges"/>. The game makes a new
    /// <c>CRMDatabaseChanger</c> object for every CRM refresh (<c>CRMComponent.GetChanger</c>), so the setter's
    /// <c>changer == value</c> test never holds and, whenever the old or the new changer has cells, the database is read and parsed
    /// again from disk (<c>Load(File)</c>: MCVS_Meta.xlsx is 1.6 MB of JSON, 34 MB of garbage per load) and the cells applied to
    /// the fresh tables. Our CRM document always has MCVS_Meta cells (the collector layer, the live-ops modifier), so the GS
    /// creation and the client's handshake reply reloaded it at every match start, and the TS on every return to the menu. When
    /// the incoming changer holds exactly the same cells in the same order, the tables already are the shipped rows plus those
    /// cells, so the patched setter stores the new object and raises <c>TablesLoaded</c> (what Load's <c>OnTableLoaded</c>
    /// ends with, for the typed tables and the other listeners) without the reload.</item>
    /// <item>Patch 'crmtables', build 31 (Gameloft.Engine <c>Database.Load(string)</c>): <see cref="RestoreDatabaseFile"/>,
    /// <see cref="DatabaseFileParsed"/> and <see cref="ForgetDatabaseFiles"/>. The owner's build-30 log: during agent selection
    /// the GS adds a bot about every 5 s, each bot gets new per-user databases (<c>PerUserDatabase.GetDatabase</c>: a new
    /// <c>Database</c>, its file parsed), and in our single process all three Worlds' <c>DatabaseLoaded</c> handlers run on it,
    /// so MCVS_Meta was parsed three times per bot (the new database, then the client's per-player cells, then the GS cells
    /// again), about 265 ms each on the game thread. The second time a new database parses a file, its freshly parsed rows
    /// (before any CRM cell) are copied and kept; every later <c>Load</c> of that file, by any database, gets a copy of those
    /// rows instead of reading and parsing the file, then the game's own <c>OnTableLoaded</c> applies the cells and raises
    /// <c>TablesLoaded</c> as after a parse.</item>
    /// <item>Patch 'jsonnorm' (Gameloft.Util <c>Json.NormalizeJsonString</c>): <see cref="CachedNormalizedJson"/> and
    /// <see cref="RememberNormalizedJson"/>. <c>ProfileSection.IsModified</c> normalizes both the saved and the current profile
    /// text (a full parse, a recursive sort, a re-serialization), and every profile save evaluates it twice: four
    /// normalizations of the ~611 KB unlock-all gameProfile per save, on the game thread. The function is pure, so the last
    /// few large results are kept and an identical input (ordinal) gets the same string back.</item>
    /// <item>Patch 'templates', build 32 (Gameloft.Templates <c>JsonTemplateReader</c>, <c>TObject.FromObject</c>): timing only,
    /// <see cref="TemplateClock"/>, <see cref="TemplateRead"/>, <see cref="TemplateFromObject"/> and <see cref="TemplateToJson"/>. The reader change itself is
    /// pure IL (a per-object dictionary instead of two linear scans per property); these say on the device how long each large
    /// template read (the profile of every bot at agent select, every profile load) and each large FromObject (the profile save's
    /// writer) took.</item>
    /// <item>Patch 'gsautosave', build 33 (Game <c>PlayerProfileComponent.OnUpdateOnline</c>): <see cref="ProfileAutoSave"/>, asked
    /// once per due periodic autosave of a server World's profile (issue #21: the GS World's autosave during a match, a profile
    /// save on the game thread). Settings <c>embedded.profile.gsMatchAutoSave</c> (<see cref="ConfigureProfileSaves"/>, default
    /// false) leaves out the GS World's; the TS World's and every other save are the game's.</item>
    /// <item>Patch 'fastsave', build 34 (Gameloft.OnlinePlatform <c>ProfileSection.IsModified</c>, <c>Federation.SendRequest</c>,
    /// <c>FedRequestMessage.PrepareToSend</c>): <see cref="ProfileModified"/> answers a save's "is the profile modified?" without a
    /// normalize when the saved and the new text are the same (not modified) or differ in length (modified), and
    /// <see cref="RequestLogParameters"/> gives the game's request log lines a summary of long parameters instead of their URL
    /// encoding (the body keeps its own). Settings <c>embedded.profile.fastSave</c> (<see cref="ConfigureFastSave"/>, default true);
    /// false is the game's code for both. Build 35 part 2: the same hook names a save whose new gameProfile text repeats the
    /// previous one, or was checked before the previous save's text was saved (<see cref="RepeatedText"/>; a diagnostic only, with
    /// the switch on or off).</item>
    /// <item>Patch 'botspawn', build 35 (Game <c>GameServerComponent.CloseRoom</c>, <c>GameMatchmakingComponent.SpawnBot</c>,
    /// <c>MultiplayerComponent.CreateBotWithProfile</c> and <c>GetProfileTemplate</c>): <see cref="BotSpawnMark"/> times every phase of
    /// the bots one <c>CloseRoom</c> spawns (one line per room; the owner's build-34 log: a 5.7 s stall, 3.8 s of it not logged), and
    /// <see cref="BotProfileKey"/> lets the bots of one room share one read of the human's profile text, each with its own copy.
    /// Settings <c>embedded.bots.fastSpawn</c> (<see cref="ConfigureBotSpawn"/>, default true); false is the game's read for every
    /// bot (the timing stays).</item>
    /// </list>
    /// </summary>
    public static class GameDataHooks
    {
        /// <summary>Inputs shorter than this are normalized as before, without the cache (they are cheap).</summary>
        public const int NormalizeCacheMinChars = 16 * 1024;

        /// <summary>Large results kept (the saved and the current text of the gameProfile and of the root profile).</summary>
        public const int NormalizeCacheSlots = 4;

        /// <summary>A normalization of at least this many characters gets a log line.</summary>
        public const int NormalizeLogMinChars = 64 * 1024;

        /// <summary>At most this many crm-tables lines per process (then only the counters of the status line).</summary>
        public const int CrmLineLimit = 40;

        /// <summary>The parse of a file by a new database that makes its rows kept (the first one of a file is not kept: most
        /// files are loaded once per process, and a copy of them would only cost memory).</summary>
        public const int KeepFileAtParse = 2;

        /// <summary>At most this many files are kept.</summary>
        public const int KeptFilesLimit = 32;

        /// <summary>At most this many database-file lines (parsed, kept, restored) per process.</summary>
        public const int FileLineLimit = 80;

        /// <summary>A template read or a FromObject that took at least this long gets a "templates:" line.</summary>
        public const double TemplateLogMinMs = 100;

        /// <summary>A template read with an object of at least this many names gets a "templates:" line, however fast.</summary>
        public const int TemplateLogMinNames = 1000;

        /// <summary>At most this many "templates:" lines per process (then only the counters of the status line).</summary>
        public const int TemplateLineLimit = 60;

        /// <summary>At most this many "profile: save" lines per process.</summary>
        public const int ProfileLineLimit = 40;

        /// <summary>
        /// Build 33 review: only the first this many "json normalize:" lines of a process walk the stack for their callers (the
        /// lines themselves have no limit; a stack walk on the thread that normalized, possibly the game thread, is not free).
        /// </summary>
        public const int NormalizeCallerLines = 40;

        /// <summary>At most this many "profile: autosave" lines per process (then only the counters of the status line).</summary>
        public const int AutoSaveLineLimit = 20;

        /// <summary>settings.json key of <see cref="ConfigureProfileSaves"/> (patch 'gsautosave', build 33).</summary>
        public const string GsMatchAutoSaveKey = "embedded.profile.gsMatchAutoSave";

        /// <summary>settings.json key of <see cref="ConfigureFastSave"/> (patch 'fastsave', build 34).</summary>
        public const string FastSaveKey = "embedded.profile.fastSave";

        /// <summary>
        /// Build 34 (patch 'fastsave'): <see cref="ProfileModified"/> answers "modified" for texts of other lengths only for the
        /// gameProfile (<see cref="GameProfileSectionType"/>) and only when the longer one has at least this many characters. Build 34
        /// review: the other sections (the standard, snapshot and matchers sections of <c>SaveSections</c>; some of them 16 K to 64 K
        /// characters on the owner's unlock-all profile) keep the game's compare whatever their length.
        /// </summary>
        public const int FastSaveMinChars = NormalizeCacheMinChars;

        /// <summary>
        /// Build 34 review: the name of the game's gameProfile section type (Game.dll <c>Game.GameProfileSection</c>, whose
        /// <c>ProfileString</c> is the writer's stored text): the only section <see cref="ProfileModified"/> answers "modified" for by
        /// the lengths, and the only one its status counters count. A type derived from it counts too.
        /// </summary>
        public const string GameProfileSectionType = "GameProfileSection";

        /// <summary>Build 34: request parameters of at most this many characters (names and values) keep the game's log text.</summary>
        public const int LogParametersMaxChars = 4096;

        /// <summary>Build 34: at most this many parameter names in a summary.</summary>
        public const int LogParametersNames = 12;

        /// <summary>Build 34: at most this many "json normalize: ... (fastsave)" lines per process (then only the status counters).</summary>
        public const int FastSaveLineLimit = 60;

        /// <summary>Build 34: at most this many "fastsave: a game log line ..." lines per process (then only the status counters).</summary>
        public const int LogParametersLineLimit = 10;

        /// <summary>A template read of this source gets its callers in its "templates:" line (the profile text's reads).</summary>
        public const string ProfileTemplateSource = "DefaultProfile.tx";

        /// <summary>At most this many game methods in a caller chain.</summary>
        public const int CallerChainLength = 8;

        private static volatile Action<string> info;
        private static readonly object gate = new object();

        // crmtables
        private static int crmSkipped, crmChanged, crmLines;
        private static long crmCompareTicks;

        // crmtables, Database.Load (the maps under fileGate)
        private static readonly object fileGate = new object();
        private static readonly Dictionary<string, KeptFile> keptFiles = new Dictionary<string, KeptFile>(StringComparer.Ordinal);
        private static readonly Dictionary<string, int> freshParses = new Dictionary<string, int>(StringComparer.Ordinal);
        private static int filesParsed, filesRestored, fileLines, filesForgotten;
        private static long fileParseTicks, fileRestoreTicks;
        [ThreadStatic] private static long loadStarted;
        [ThreadStatic] private static bool loadFresh;

        // jsonnorm (under gate)
        private static readonly string[] normInput = new string[NormalizeCacheSlots];
        private static readonly string[] normOutput = new string[NormalizeCacheSlots];
        private static readonly long[] normUsed = new long[NormalizeCacheSlots];
        private static long normClock;
        private static int normHits, normMisses, normHitsSinceLine;
        private static long normMissTicks;

        // Build 35 (the build-34 log's "3 large ones computed" could not be told apart): the section type whose IsModified handed its
        // two texts to the game's compare on this thread (ProfileModified's answer 2), so the large normalizes of those very strings
        // count for it. Under gate: per section name, {computed, from the cache}; normOther the large ones of other strings.
        [ThreadStatic] private static string pendingSection;
        [ThreadStatic] private static string pendingSaved;
        [ThreadStatic] private static string pendingCurrent;
        private static readonly Dictionary<string, int[]> normBySection = new Dictionary<string, int[]>(StringComparer.Ordinal);
        private static readonly int[] normOther = new int[2];
        [ThreadStatic] private static long normStarted;
        [ThreadStatic] private static int normGen0;      // GC counts when this thread's normalize started (build 33)
        [ThreadStatic] private static int normGenMax;

        // templates (Interlocked)
        private static int templateReads, templateLargeReads, templateIndexed, templateLargest, templateLines;
        private static long templateReadTicks, templateLargeReadTicks, templateMaxReadTicks;
        private static int fromObjects, fromObjectsLarge;
        private static long fromObjectLargeTicks, fromObjectMaxTicks;
        private static int jsonTexts, jsonTextsLarge;
        private static long jsonLargeTicks, jsonMaxTicks;
        // profile saves (lastSave* and the counts under gate)
        private static int profileLines;
        private static int normalizeCallerLines;   // build 33 review: "json normalize:" lines that walked the stack
        private static long lastSaveStamp;
        private static string lastSave;
        private static string lastSaveWorld;
        private static readonly Dictionary<string, int> savesByWorld = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly Dictionary<string, int> periodSavesByWorld = new Dictionary<string, int>(StringComparer.Ordinal);
        private static int savesPeriod = -1;      // the match period of periodSavesByWorld (build 34)
        private static int notSaves;             // FromObject(GameObject) calls that are not saves (GameObject's default template)
        private static int matchLines;
        // gsautosave (the counts under gate). Until the host configures it: the game's autosave.
        private static volatile bool gsMatchAutoSave = true;
        private static int autoSaveLines;
        private static readonly Dictionary<string, int> autoSavesDue = new Dictionary<string, int>(StringComparer.Ordinal);
        private static int autoSavesSkipped, matchAutoSavesSkipped;
        private static readonly Dictionary<string, int> matchAutoSavesDue = new Dictionary<string, int>(StringComparer.Ordinal);
        private static int autoSavesMatch = -1;   // the match number (not the period) of matchAutoSaves*
        // fastsave (Interlocked). Until the host configures it: on (the patch is only there when the player chose it).
        private static volatile bool fastSave = true;
        private static int fastSame, fastLengths, fastCompared, fastOff, fastLines;
        private static int paramsSummarized, paramsLines;
        private static long paramsCharsNotEncoded;
        // The reads that ended on this thread, newest last (start, inclusive ticks): a read that ends takes out those that started
        // after it (they ran inside it: a non-local @base, BindBase -> TemplateManager.GetTemplate -> a nested ReadDefaultTemplate).
        private const int NestedSlots = 32;
        [ThreadStatic] private static long[] endedStarts;
        [ThreadStatic] private static long[] endedTicks;
        [ThreadStatic] private static int endedCount;

        /// <summary>The embedded host's log (bootstrap.log, "[game]"); null: no lines, counters only.</summary>
        public static void Configure(Action<string> infoLine)
        {
            info = infoLine;
        }

        /// <summary>
        /// Build 34: the current match period (the host: <c>MatchClock.Period</c>): 0 before the first match, 2k-1 during match k
        /// (from the creation of its GS World until the player left it), 2k after it, until the next match. For the status line's
        /// profile saves per World in the current period and the autosaves per match; null: totals only. Must not block. (Build
        /// 33 counted the GS lobbyconfigs requests, two per automatch.)
        /// </summary>
        public static Func<int> MatchPeriod { get; set; }

        /// <summary>
        /// Build 34: a period's text for the closing line of a match (the host: <c>MatchClock.Span</c>, which says how the match
        /// ended); null: "match 2".
        /// </summary>
        public static Func<int, string> PeriodSpan { get; set; }

        /// <summary>At most this many "profile: match N" closing lines per process.</summary>
        public const int MatchLineLimit = 200;

        /// <summary>The managed thread id of the game thread, 0 when not known (the host: the watchdog's first heartbeat).</summary>
        public static Func<int> GameThreadId { get; set; }

        /// <summary>
        /// Build 34: the game thread's name for the "json normalize" lines when it has no managed name (the host: the watchdog's
        /// copy of its native name, read once off the game thread); null: none.
        /// </summary>
        public static Func<string> GameThreadName { get; set; }

        // ------------------------------------------------------------------------------------------------ crmtables

        /// <summary>
        /// True when <paramref name="incoming"/> holds exactly the cells of <paramref name="current"/>, both non-null, distinct
        /// objects with at least one table changer, and <paramref name="database"/> has a file: the patched setter then keeps the
        /// tables (they are the file's rows plus these cells) instead of reloading them. False in every other case, including
        /// any failure, and the game's own setter runs.
        /// </summary>
        public static bool SameCrmChanges(object database, object current, object incoming)
        {
            try
            {
                if (current == null || incoming == null || ReferenceEquals(current, incoming)) return false;
                long started = Stopwatch.GetTimestamp();
                IList a = Get(current, "TableChangers") as IList;
                IList b = Get(incoming, "TableChangers") as IList;
                if (a == null || b == null || a.Count == 0 || b.Count == 0) return false;   // the game's setter: no reload or the in-place apply
                string file = Get(database, "File") as string;
                if (string.IsNullOrEmpty(file)) return false;
                int cells;
                string difference = Compare(a, b, out cells);
                long ticks = Stopwatch.GetTimestamp() - started;
                Interlocked.Add(ref crmCompareTicks, ticks);
                if (difference == null) Interlocked.Increment(ref crmSkipped);
                else Interlocked.Increment(ref crmChanged);
                if (Interlocked.Increment(ref crmLines) <= CrmLineLimit)
                {
                    Info("crm tables: " + file + (difference == null
                             ? " got the same CRM cells again (" + a.Count.ToString(CultureInfo.InvariantCulture) + " tables, " +
                               cells.ToString(CultureInfo.InvariantCulture) + " cells): kept, no reload from disk"
                             : " got other CRM cells (" + difference + "): the game reloads it") +
                         " (compared in " + Ms(ticks) + ")");
                }
                return difference == null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Null when the two lists of <c>CRMTableChanger</c> are equal in order (TableName; FieldChangers in order with
        /// FieldToChange, IndexField; TableCells in order with CellRefValue, Operator, CellNewValue), else what differs first.
        /// </summary>
        internal static string Compare(IList a, IList b, out int cells)
        {
            cells = 0;
            if (a.Count != b.Count) return "tables " + a.Count + " -> " + b.Count;
            for (int t = 0; t < a.Count; t++)
            {
                object ta = a[t], tb = b[t];
                if (ta == null || tb == null) return "table " + t + " is null";
                string name = Get(ta, "TableName") as string;
                if (!string.Equals(name, Get(tb, "TableName") as string, StringComparison.Ordinal)) return "table " + t + " name";
                IList fa = Get(ta, "FieldChangers") as IList, fb = Get(tb, "FieldChangers") as IList;
                if (fa == null || fb == null || fa.Count != fb.Count) return name + " fields";
                for (int f = 0; f < fa.Count; f++)
                {
                    object xa = fa[f], xb = fb[f];
                    if (xa == null || xb == null) return name + " field " + f + " is null";
                    if (!string.Equals(Get(xa, "FieldToChange") as string, Get(xb, "FieldToChange") as string, StringComparison.Ordinal) ||
                        !string.Equals(Get(xa, "IndexField") as string, Get(xb, "IndexField") as string, StringComparison.Ordinal))
                        return name + " field " + f;
                    IList ca = Get(xa, "TableCells") as IList, cb = Get(xb, "TableCells") as IList;
                    if (ca == null || cb == null || ca.Count != cb.Count) return name + " field " + f + " cells";
                    for (int c = 0; c < ca.Count; c++)
                    {
                        object pa = ca[c], pb = cb[c];
                        if (pa == null || pb == null) return name + " cell is null";
                        if (!string.Equals(Get(pa, "CellRefValue") as string, Get(pb, "CellRefValue") as string, StringComparison.Ordinal) ||
                            !Equals(Get(pa, "Operator"), Get(pb, "Operator")) || !Equals(Get(pa, "CellNewValue"), Get(pb, "CellNewValue")))
                            return name + " " + (Get(pa, "CellRefValue") as string ?? "?");
                    }
                    cells += ca.Count;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------------------------------------ crmtables: Database.Load

        /// <summary>The rows of one file as its parse left them (before any CRM cell): never handed out, only copied.</summary>
        private sealed class KeptFile
        {
            public ConstructorInfo TableConstructor;
            public string[] Names;
            public string[][] Fields;
            public object[][][] Rows;
            public int RowCount, CellCount;
        }

        /// <summary>
        /// Called first by the patched <c>Database.Load(path)</c>. True when <paramref name="path"/>'s rows are kept: then every
        /// table of the file in <paramref name="database"/> (an existing <c>Table</c> object, or a new one as <c>Load</c> makes it)
        /// gets a copy of the kept <c>Fields</c> and <c>Rows</c> (new arrays, the same interned strings and boxed values a parse
        /// gives), and the patched method goes on with the game's <c>OnTableLoaded(null)</c>, as after its parse. False (also on
        /// any failure, after which the game's parse sets every table of the file again): the game reads and parses the file.
        /// </summary>
        public static bool RestoreDatabaseFile(object database, string path)
        {
            loadStarted = 0;
            try
            {
                if (database == null || string.IsNullOrEmpty(path)) return false;
                IDictionary tables = Get(database, "Tables") as IDictionary;
                if (tables == null) return false;
                long started = Stopwatch.GetTimestamp();
                KeptFile kept;
                lock (fileGate) keptFiles.TryGetValue(path, out kept);
                if (kept == null)
                {
                    loadFresh = tables.Count == 0;
                    loadStarted = started;
                    return false;
                }
                // Every array first, then the assignments (they cannot fail half-way for a reason of ours).
                int count = kept.Names.Length;
                var fields = new string[count][];
                var rows = new object[count][][];
                for (int t = 0; t < count; t++)
                {
                    fields[t] = (string[])kept.Fields[t].Clone();
                    object[][] source = kept.Rows[t];
                    var copy = new object[source.Length][];
                    for (int r = 0; r < source.Length; r++) copy[r] = (object[])source[r].Clone();
                    rows[t] = copy;
                }
                for (int t = 0; t < count; t++)
                {
                    string name = kept.Names[t];
                    object table = tables.Contains(name) ? tables[name] : null;
                    if (table == null)
                    {
                        // Load: value = (Tables[item.Key] = new Table()); value.Database = this; value.Name = item.Key;
                        table = kept.TableConstructor.Invoke(null);
                        tables[name] = table;
                        Set(table, "Database", database);
                        Set(table, "Name", name);
                    }
                    SetField(table, "Fields", fields[t]);
                    SetField(table, "Rows", rows[t]);
                }
                long ticks = Stopwatch.GetTimestamp() - started;
                Interlocked.Increment(ref filesRestored);
                Interlocked.Add(ref fileRestoreTicks, ticks);
                BotRoomCrm(ticks, true);
                if (Interlocked.Increment(ref fileLines) <= FileLineLimit)
                {
                    Info("crm tables: " + path + " restored from memory (" + count.ToString(CultureInfo.InvariantCulture) + " tables, " +
                         kept.RowCount.ToString(CultureInfo.InvariantCulture) + " rows) in " + Ms(ticks) + ", no read from disk");
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Called by the patched <c>Database.Load(path)</c> after the game's parse, before its <c>OnTableLoaded(null)</c> (which
        /// applies the CRM cells). Counts the parse; at the <see cref="KeepFileAtParse"/>-th parse of a file by a new database
        /// (an empty <c>Tables</c> before it, so every table came from this file) keeps a copy of its rows, unless a cell is not
        /// an immutable value (a JSON object or array: nothing is kept for that file).
        /// </summary>
        public static void DatabaseFileParsed(object database, string path)
        {
            long started = loadStarted;
            bool fresh = loadFresh;
            loadStarted = 0;
            try
            {
                if (started == 0 || database == null || string.IsNullOrEmpty(path)) return;
                long ticks = Stopwatch.GetTimestamp() - started;
                Interlocked.Increment(ref filesParsed);
                Interlocked.Add(ref fileParseTicks, ticks);
                BotRoomCrm(ticks, false);
                string kept = null;
                if (fresh)
                {
                    int parses;
                    bool keep;
                    lock (fileGate)
                    {
                        freshParses.TryGetValue(path, out parses);
                        freshParses[path] = ++parses;
                        keep = parses >= KeepFileAtParse && !keptFiles.ContainsKey(path) && keptFiles.Count < KeptFilesLimit;
                    }
                    if (keep)
                    {
                        KeptFile file = Snapshot(Get(database, "Tables") as IDictionary);
                        if (file == null)
                        {
                            kept = "not kept in memory (a cell is not a plain value)";
                        }
                        else
                        {
                            lock (fileGate)
                            {
                                if (!keptFiles.ContainsKey(path) && keptFiles.Count < KeptFilesLimit) keptFiles[path] = file;
                            }
                            kept = "its rows are kept in memory for the next loads (" + file.Names.Length.ToString(CultureInfo.InvariantCulture) +
                                   " tables, " + file.RowCount.ToString(CultureInfo.InvariantCulture) + " rows, " +
                                   file.CellCount.ToString(CultureInfo.InvariantCulture) + " cells)";
                        }
                    }
                }
                if (Interlocked.Increment(ref fileLines) <= FileLineLimit)
                {
                    Info("crm tables: " + path + " read from disk and parsed in " + Ms(ticks) +
                         (fresh ? " (a new database)" : " (a reload)") + (kept == null ? "" : "; " + kept));
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>The game's <c>Database.Game_DataChanged</c> (a data file changed, development builds): nothing kept is used again.</summary>
        public static void ForgetDatabaseFiles()
        {
            try
            {
                lock (fileGate)
                {
                    if (keptFiles.Count > 0) filesForgotten += keptFiles.Count;
                    keptFiles.Clear();
                    freshParses.Clear();
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>A copy of every table's Fields and Rows in the dictionary's order, or null when a cell is not a plain value.</summary>
        private static KeptFile Snapshot(IDictionary tables)
        {
            if (tables == null || tables.Count == 0) return null;
            var names = new List<string>();
            var fields = new List<string[]>();
            var rows = new List<object[][]>();
            Type tableType = null;
            int rowCount = 0, cellCount = 0;
            foreach (DictionaryEntry entry in tables)
            {
                string name = entry.Key as string;
                object table = entry.Value;
                if (name == null || table == null) return null;
                if (tableType == null) tableType = table.GetType();
                else if (table.GetType() != tableType) return null;
                string[] f = GetField(table, "Fields") as string[];
                object[][] r = GetField(table, "Rows") as object[][];
                if (f == null || r == null) return null;
                var copy = new object[r.Length][];
                for (int i = 0; i < r.Length; i++)
                {
                    object[] row = r[i];
                    if (row == null) return null;
                    foreach (object cell in row)
                    {
                        if (!IsPlainValue(cell)) return null;
                    }
                    copy[i] = (object[])row.Clone();
                    cellCount += row.Length;
                }
                rowCount += r.Length;
                names.Add(name);
                fields.Add((string[])f.Clone());
                rows.Add(copy);
            }
            ConstructorInfo constructor = tableType == null ? null : tableType.GetConstructor(Type.EmptyTypes);
            if (constructor == null) return null;
            return new KeptFile
            {
                TableConstructor = constructor, Names = names.ToArray(), Fields = fields.ToArray(), Rows = rows.ToArray(),
                RowCount = rowCount, CellCount = cellCount,
            };
        }

        /// <summary>Null, a string or a boxed primitive, decimal, DateTime, DateTimeOffset, TimeSpan or Guid: values nothing can change.</summary>
        internal static bool IsPlainValue(object cell)
        {
            if (cell == null || cell is string) return true;
            Type type = cell.GetType();
            return type.IsPrimitive || type.IsEnum || cell is decimal || cell is DateTime || cell is DateTimeOffset || cell is TimeSpan || cell is Guid;
        }

        // ------------------------------------------------------------------------------------------------ jsonnorm

        /// <summary>
        /// The normalized text of an input that was normalized before and is still kept (same characters), else null: the patched
        /// <c>NormalizeJsonString</c> then runs the game's code and hands the result to <see cref="RememberNormalizedJson"/>.
        /// </summary>
        public static string CachedNormalizedJson(string json)
        {
            try
            {
                if (json == null || json.Length < NormalizeCacheMinChars) return null;
                lock (gate)
                {
                    for (int i = 0; i < NormalizeCacheSlots; i++)
                    {
                        string kept = normInput[i];
                        if (kept == null || kept.Length != json.Length) continue;
                        if (!ReferenceEquals(kept, json) && !string.Equals(kept, json, StringComparison.Ordinal)) continue;
                        normUsed[i] = ++normClock;
                        normHits++;
                        normHitsSinceLine++;
                        CountNormalize(json, 1);
                        return normOutput[i];
                    }
                }
                normGen0 = GC.CollectionCount(0);
                normGenMax = GC.CollectionCount(GC.MaxGeneration);
                normStarted = Stopwatch.GetTimestamp();
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Keeps the game's result for <paramref name="json"/> (large inputs only) and returns it unchanged.</summary>
        public static string RememberNormalizedJson(string normalized, string json)
        {
            try
            {
                if (json == null || json.Length < NormalizeCacheMinChars || normalized == null) return normalized;
                long started = normStarted;
                normStarted = 0;
                long ticks = started == 0 ? 0 : Stopwatch.GetTimestamp() - started;
                int hits;
                lock (gate)
                {
                    int slot = 0;
                    for (int i = 0; i < NormalizeCacheSlots; i++)
                    {
                        if (normInput[i] == null) { slot = i; break; }
                        if (normUsed[i] < normUsed[slot]) slot = i;
                    }
                    normInput[slot] = json;
                    normOutput[slot] = normalized;
                    normUsed[slot] = ++normClock;
                    normMisses++;
                    normMissTicks += ticks;
                    CountNormalize(json, 0);
                    hits = normHitsSinceLine;
                    normHitsSinceLine = 0;
                }
                if (json.Length >= NormalizeLogMinChars)
                {
                    Info("json normalize: " + json.Length.ToString(CultureInfo.InvariantCulture) + " chars in " + Ms(ticks) + " (" +
                         hits.ToString(CultureInfo.InvariantCulture) + " large ones from the cache since the last line)" +
                         NormalizeContext(started));
                }
                return normalized;
            }
            catch (Exception)
            {
                return normalized;
            }
        }

        /// <summary>
        /// Build 35, under gate: counts a large normalize (<paramref name="kind"/> 0 computed, 1 from the cache) for the section whose
        /// <c>IsModified</c> handed <paramref name="json"/> (that very string) to the game's compare on this thread, else as "other".
        /// </summary>
        private static void CountNormalize(string json, int kind)
        {
            string section = pendingSection;
            int[] counts = normOther;
            if (section != null && (ReferenceEquals(json, pendingSaved) || ReferenceEquals(json, pendingCurrent)))
            {
                if (ReferenceEquals(json, pendingSaved)) pendingSaved = null;
                else pendingCurrent = null;
                if (pendingSaved == null && pendingCurrent == null) pendingSection = null;
                if (!normBySection.TryGetValue(section, out counts))
                {
                    if (normBySection.Count >= 16) counts = normOther;
                    else normBySection[section] = counts = new int[2];
                }
            }
            counts[kind]++;
        }

        /// <summary>
        /// Build 35: the status part's split of the large normalizes: " (texts of 16 K chars or more, only those of 64 K or more get a
        /// line; by the section whose ProfileSection.IsModified asked: MatchersSection 2 computed, 3 from the cache; other strings 0
        /// computed, 0 from the cache)", or "" when there was none.
        /// </summary>
        private static string DescribeNormalizeSections()
        {
            var parts = new List<string>();
            int otherComputed, otherCached;
            lock (gate)
            {
                var names = new List<string>(normBySection.Keys);
                names.Sort(StringComparer.Ordinal);
                foreach (string name in names)
                {
                    int[] c = normBySection[name];
                    parts.Add(name + " " + c[0].ToString(CultureInfo.InvariantCulture) + " computed, " + c[1].ToString(CultureInfo.InvariantCulture) + " from the cache");
                }
                otherComputed = normOther[0];
                otherCached = normOther[1];
            }
            if (parts.Count == 0 && otherComputed == 0 && otherCached == 0) return "";
            return " (texts of " + (NormalizeCacheMinChars / 1024).ToString(CultureInfo.InvariantCulture) + " K chars or more, only those of " +
                   (NormalizeLogMinChars / 1024).ToString(CultureInfo.InvariantCulture) + " K or more get a line; by the section whose " +
                   "ProfileSection.IsModified asked: " + (parts.Count == 0 ? "none" : string.Join(", ", parts.ToArray())) + "; other strings " +
                   otherComputed.ToString(CultureInfo.InvariantCulture) + " computed, " + otherCached.ToString(CultureInfo.InvariantCulture) +
                   " from the cache (no 'fastsave' patch, or not from IsModified))";
        }

        /// <summary>
        /// Build 33 (issue #21: 85-432 ms normalizes in the middle of a match): where a large normalize ran. "; thread 'name' #id (the
        /// game thread); GC gen0 +a, gen1 +b during it; for Caller &lt;- ...; the last profile save: the GS World's, 12.3 ms before".
        /// Only for the large ones that get a line (they take tens of ms; the stack walk costs far less). Never throws.
        /// </summary>
        internal static string NormalizeContext(long started)
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                Thread thread = Thread.CurrentThread;
                int id = thread.ManagedThreadId;
                Func<int> game = GameThreadId;
                int gameId = 0;
                try
                {
                    if (game != null) gameId = game();
                }
                catch (Exception)
                {
                }
                string name = thread.Name;
                if (string.IsNullOrEmpty(name) && gameId != 0 && id == gameId)
                {
                    // Build 34: the game thread has no managed name; the watchdog read its native one once (no file read here).
                    try
                    {
                        Func<string> gameName = GameThreadName;
                        if (gameName != null) name = gameName();
                    }
                    catch (Exception)
                    {
                    }
                }
                sb.Append("; thread ").Append(ThreadLabel(name)).Append(" #").Append(id.ToString(CultureInfo.InvariantCulture))
                  .Append(gameId == 0 ? " (game thread not known yet)" : id == gameId ? " (the game thread)" : " (not the game thread)");
                if (started != 0)
                {
                    int max = GC.MaxGeneration;
                    sb.Append("; GC gen0 +").Append((GC.CollectionCount(0) - normGen0).ToString(CultureInfo.InvariantCulture));
                    if (max > 0) sb.Append(", gen").Append(max.ToString(CultureInfo.InvariantCulture)).Append(" +")
                                   .Append((GC.CollectionCount(max) - normGenMax).ToString(CultureInfo.InvariantCulture));
                    sb.Append(" during it");
                }
                if (Interlocked.Increment(ref normalizeCallerLines) <= NormalizeCallerLines)
                {
                    string chain = Callers();
                    sb.Append("; for ").Append(chain.Length > 0 ? chain : "?");
                }
                else
                {
                    sb.Append("; callers not walked (only for the first ").Append(NormalizeCallerLines.ToString(CultureInfo.InvariantCulture)).Append(" lines)");
                }
                long saveStamp;
                string saveWorld;
                lock (gate)
                {
                    saveStamp = lastSaveStamp;
                    saveWorld = lastSaveWorld;
                }
                long since = started != 0 ? started : Stopwatch.GetTimestamp();
                sb.Append("; the last profile save: ");
                if (saveWorld == null) sb.Append("none yet");
                else sb.Append("the ").Append(saveWorld).Append(" World's, ").Append(Ms(since - saveStamp)).Append(" before");
                return sb.ToString();
            }
            catch (Exception)
            {
                return "";
            }
        }

        // ------------------------------------------------------------------------------------------------ fastsave

        /// <summary>
        /// settings.json <c>embedded.profile.fastSave</c> (patch 'fastsave', build 34): true (the default the host writes) lets
        /// <see cref="ProfileModified"/> and <see cref="RequestLogParameters"/> answer; false is the game's code for both (the
        /// normalized compare of every save, the URL encoding in every request log line). Read at start.
        /// </summary>
        public static void ConfigureFastSave(bool on)
        {
            fastSave = on;
        }

        /// <summary>The value <see cref="ConfigureFastSave"/> set (true until then).</summary>
        public static bool FastSave { get { return fastSave; } }

        /// <summary>
        /// Called by the patched <c>ProfileSection.IsModified</c> (patch 'fastsave', <c>McvsFastSave.IsModified</c>) with the section and
        /// the texts the game's getters gave (<c>SavedProfileString</c>, then <c>ProfileString</c>), on the thread that saves (the
        /// game thread for every profile save). 0: not modified, 1: modified, 2: the game's compare
        /// (<c>Json.NormalizeJsonString(saved) != Json.NormalizeJsonString(current)</c>, on the same two strings).
        /// <list type="bullet">
        /// <item>0 for the same text (ordinal; the same object or the same characters): <c>NormalizeJsonString</c> is a pure function
        /// of its string (a parse, a sort of every object's properties by name, a compact write), so the game's two results are equal
        /// and its answer is false. Both null is the same text too (the game: null != null, false).</item>
        /// <item>1 when the section is the gameProfile (<see cref="GameProfileSectionType"/>), both texts are non-empty, their lengths
        /// differ and the longer has at least <see cref="FastSaveMinChars"/> characters. Normalized texts that are equal can come from raw texts of other lengths only through formatting (whitespace,
        /// escapes, number or date spellings) the game's writers (<c>TObject.ToString("j")</c>, <c>ToCompactString</c>) do not
        /// produce for the same data; if it happens, the answer adds a save of the same data, it never leaves one out. The one
        /// other difference: a text the game's Newtonsoft cannot read makes the game's compare throw (the save's caller swallows
        /// it: no save); here the save goes ahead with it.</item>
        /// <item>2 otherwise: equal lengths with other characters (a number changed to another of the same length), a null or empty
        /// text, small texts, every other section of other text whatever its length (the standard, snapshot and matchers sections),
        /// the switch off, any failure here.</item>
        /// </list>
        /// Large texts (at least <see cref="NormalizeLogMinChars"/>) get a "json normalize:" line (at most <see cref="FastSaveLineLimit"/>
        /// per process) that says what was decided; the gameProfile's answers for texts of <see cref="FastSaveMinChars"/> or more count
        /// in the status line. Never throws (2 on any failure).
        /// </summary>
        public static int ProfileModified(object section, string saved, string current)
        {
            try
            {
                int savedLength = saved == null ? -1 : saved.Length, currentLength = current == null ? -1 : current.Length;
                bool profile = IsGameProfileSection(section);
                bool large = profile && Math.Max(savedLength, currentLength) >= FastSaveMinChars;
                int answer;
                string why;
                if (!fastSave)
                {
                    answer = 2;
                    why = "the game's compare (" + FastSaveKey + " false)";
                    if (large) Interlocked.Increment(ref fastOff);
                }
                else if (ReferenceEquals(saved, current) || (savedLength == currentLength && string.Equals(saved, current, StringComparison.Ordinal)))
                {
                    answer = 0;
                    why = "the same text: not modified, no normalize (fastsave)";
                    if (large) Interlocked.Increment(ref fastSame);
                }
                else if (savedLength > 0 && currentLength > 0 && savedLength != currentLength && large)
                {
                    answer = 1;
                    why = "the lengths differ: modified, no normalize (fastsave)";
                    Interlocked.Increment(ref fastLengths);
                }
                else
                {
                    answer = 2;
                    why = savedLength == currentLength && savedLength > 0
                        ? "the same length, other text: the game's compare (both texts normalized; fastsave answers only for the same text or other lengths)"
                        : profile
                            ? "the game's compare (fastsave answers only for the same text or other lengths of a large text)"
                            : "the game's compare (fastsave answers other lengths only for the gameProfile)";
                    if (large) Interlocked.Increment(ref fastCompared);
                }
                if (Math.Max(savedLength, currentLength) >= NormalizeLogMinChars && Interlocked.Increment(ref fastLines) <= FastSaveLineLimit)
                {
                    Info("json normalize: " + (answer == 2 ? "" : "skipped: ") + "ProfileSection.IsModified of a " +
                         (section == null ? "null section" : section.GetType().Name) + ", " + Chars(savedLength) + " saved and " +
                         Chars(currentLength) + " now: " + why + NormalizeContext(0));
                }
                if (large) RepeatedText(section, saved, current);
                // Build 35: the game's compare normalizes these two strings next, on this thread: name their section in the status.
                if (answer == 2 && section != null)
                {
                    pendingSection = section.GetType().Name;
                    pendingSaved = saved;
                    pendingCurrent = current;
                }
                else
                {
                    pendingSection = null;
                    pendingSaved = pendingCurrent = null;
                }
                return answer;
            }
            catch (Exception)
            {
                return 2;
            }
        }

        /// <summary>True for the game's gameProfile section (<see cref="GameProfileSectionType"/>, or a type derived from it).</summary>
        private static bool IsGameProfileSection(object section)
        {
            if (section == null) return false;
            for (Type t = section.GetType(); t != null && t != typeof(object); t = t.BaseType)
            {
                if (string.Equals(t.Name, GameProfileSectionType, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static string Chars(int length)
        {
            return length < 0 ? "null" : length.ToString(CultureInfo.InvariantCulture) + " chars";
        }

        // ------------------------------------------------------------------------------------------------ repeated save texts (build 35 part 2)

        /// <summary>Build 35 part 2: at most this many "profile: repeated save" lines per process (then only the status counters).</summary>
        public const int RepeatSaveLineLimit = 20;

        /// <summary>
        /// Build 35 part 2: what <see cref="RepeatedText"/> remembers of a gameProfile section: its last new text (a strong reference:
        /// the next text is compared with it; the section itself usually still holds it as its saved text), the saved text that text
        /// was first compared with (weak: only its identity matters), whether the two differed, when, and whether that check was made
        /// before the previous save's text had become the saved one.
        /// </summary>
        private sealed class SaveTrack
        {
            public string Text;
            // Review fix: the text before Text (weak: only its identity matters). A save's own check (SaveImplementation) can come
            // after the next save's first check (A1, B1, A2): A's text then is a recheck, not a new text.
            public WeakReference Before;
            public WeakReference Saved;
            public bool SavedNull;
            public bool Changed;
            public long Stamp;
            public bool StaleOpen;
        }

        private static readonly object repeatGate = new object();
        private static ConditionalWeakTable<object, SaveTrack> saveTracks = new ConditionalWeakTable<object, SaveTrack>();
        // GetValue with a callback (GetOrCreateValue is not in the Android profile's mscorlib).
        private static readonly ConditionalWeakTable<object, SaveTrack>.CreateValueCallback NewTrack = key => new SaveTrack();
        private static int repeatNew, repeatSame, repeatStale, repeatStaleSaved, repeatStaleOld, repeatLines;
        private static long repeatSameTicks;
        // The last profile save's FromObject and ToString("j") on this thread, and its World (ProfileSave, TemplateToJson).
        [ThreadStatic] private static long threadSaveFromObject;
        [ThreadStatic] private static long threadSaveToJson;
        [ThreadStatic] private static string threadSaveWorld;

        /// <summary>
        /// Build 35 part 2, a diagnostic only: nothing is skipped and no answer changes. Called by <see cref="ProfileModified"/> for every
        /// check of a large gameProfile text (<see cref="FastSaveMinChars"/> or more), with or without the switch. A save's first check
        /// (<c>PlayerProfileComponent.DoSaveProfile</c>, right after <c>FromGameObject</c>) brings a new text object; its second
        /// (<c>ProfileSection.SaveImplementation</c>) the same object again (also after the next save's first check: a recheck of
        /// the text before the last one is neither new nor counted). For a new text this compares it with the section's
        /// previous new text (ordinal) and says whether the saved text it is compared with is still the one the previous text was
        /// compared with although that one was a change (the previous save's text not yet the saved one: its POST not answered yet,
        /// or it failed). The owner's build-34 log: at the match end the GS World's CloseConnection save made the same 622,242
        /// characters as the match-over save 1.2 s before (FromObject 1000.3 ms, ToString 115.5 ms) and compared them with the text
        /// saved before the match, as the match-over save's POST had not been answered on the game thread yet. One line per new text
        /// that is the same as the previous one or was checked that way (at most <see cref="RepeatSaveLineLimit"/>), so the next
        /// device log says whether a skip of that FromObject would have kept the same text; at the save's own second check, whether
        /// the previous save's text had become the saved one by then (no gameProfile POST) or not (the save is sent again). Never throws.
        /// </summary>
        private static void RepeatedText(object section, string saved, string current)
        {
            try
            {
                if (section == null || current == null) return;
                long now = Stopwatch.GetTimestamp();
                long fromObject = threadSaveFromObject, toJson = threadSaveToJson;
                string world = threadSaveWorld;
                string previous;
                long previousStamp;
                bool stale;
                lock (repeatGate)
                {
                    SaveTrack track = saveTracks.GetValue(section, NewTrack);
                    if (ReferenceEquals(current, track.Text))
                    {
                        // The same text checked again: the save's own check (SaveImplementation), after the earlier save finished.
                        if (track.StaleOpen)
                        {
                            track.StaleOpen = false;
                            if (SameText(saved, current)) repeatStaleSaved++;
                            else repeatStaleOld++;
                        }
                        return;
                    }
                    if (track.Before != null && ReferenceEquals(current, track.Before.Target))
                    {
                        // The text before the last one checked again: an earlier save's own check, after a later save's first
                        // check. Neither new nor counted (its stale state, if any, belonged to the text it was checked as).
                        return;
                    }
                    previous = track.Text;
                    previousStamp = track.Stamp;
                    track.Before = previous == null ? null : new WeakReference(previous);
                    // The saved text is still the very object the previous text was compared with, and that one was a change.
                    stale = previous != null && track.Changed &&
                            (saved == null ? track.SavedNull : !track.SavedNull && track.Saved != null && ReferenceEquals(saved, track.Saved.Target));
                    track.Text = current;
                    track.SavedNull = saved == null;
                    track.Saved = saved == null ? null : new WeakReference(saved);
                    track.Changed = !SameText(saved, current);
                    track.Stamp = now;
                    track.StaleOpen = stale;
                }
                threadSaveFromObject = threadSaveToJson = 0;
                threadSaveWorld = null;
                if (previous == null) return;
                bool same = SameText(previous, current);
                lock (repeatGate)
                {
                    repeatNew++;
                    if (same)
                    {
                        repeatSame++;
                        repeatSameTicks += fromObject + toJson;
                    }
                    if (stale) repeatStale++;
                }
                if (!same && !stale) return;
                if (Interlocked.Increment(ref repeatLines) > RepeatSaveLineLimit) return;
                string cost = fromObject == 0 ? "" : "; FromObject " + Ms(fromObject) + (toJson == 0 ? "" : ", ToString " + Ms(toJson));
                string text = same
                    ? "its new gameProfile text is the same as the previous save's (" + Chars(current.Length) + cost + "; " + Ms(now - previousStamp) +
                      " after the previous one): a skip of this FromObject would have kept the same text"
                    : "its new gameProfile text is not the same as the previous save's (" + Chars(current.Length) + ", the previous " + Chars(previous.Length) +
                      ", first difference at char " + FirstDifference(previous, current).ToString(CultureInfo.InvariantCulture) + cost + "; " +
                      Ms(now - previousStamp) + " after the previous one): a skip of this FromObject would have lost a change";
                string baseline = stale
                    ? "; the previous save's text was not the saved one yet (its POST not answered yet, or it failed), so this save compared with the older saved text (" +
                      Chars(saved == null ? -1 : saved.Length) + "); its own save checks again once the previous one is done"
                    : "; the previous save's text was already the saved one";
                Info("profile: repeated save" + (world == null ? "" : " in the " + world + " World") + ": " + text + baseline +
                     " (diagnostic only: nothing is skipped)");
            }
            catch (Exception)
            {
            }
        }

        /// <summary>The same object, or the same characters (ordinal); both null is the same.</summary>
        private static bool SameText(string a, string b)
        {
            return ReferenceEquals(a, b) || (a != null && b != null && a.Length == b.Length && string.Equals(a, b, StringComparison.Ordinal));
        }

        /// <summary>The index of the first character that differs (the shorter one's length when one is the start of the other).</summary>
        private static int FirstDifference(string a, string b)
        {
            int n = Math.Min(a.Length, b.Length);
            for (int i = 0; i < n; i++)
            {
                if (a[i] != b[i]) return i;
            }
            return n;
        }

        /// <summary>
        /// "; repeated saves: 2 new gameProfile texts after an earlier one of the same section: 1 the same as the previous (1115.8 ms
        /// of FromObject and ToString), 1 other; 1 checked before the previous save's text was the saved one (then 1 found it saved, 0
        /// sent again)" ("none yet").
        /// </summary>
        private static string DescribeRepeats()
        {
            lock (repeatGate)
            {
                if (repeatNew == 0) return "; repeated saves: none yet (no second large gameProfile text of a section, or no 'fastsave' patch)";
                return "; repeated saves: " + repeatNew.ToString(CultureInfo.InvariantCulture) + " new gameProfile text" + (repeatNew == 1 ? "" : "s") +
                       " after an earlier one of the same section: " + repeatSame.ToString(CultureInfo.InvariantCulture) + " the same as the previous (" +
                       Ms(repeatSameTicks) + " of FromObject and ToString), " + (repeatNew - repeatSame).ToString(CultureInfo.InvariantCulture) + " other; " +
                       repeatStale.ToString(CultureInfo.InvariantCulture) + " checked before the previous save's text was the saved one (then " +
                       repeatStaleSaved.ToString(CultureInfo.InvariantCulture) + " found it saved, " + repeatStaleOld.ToString(CultureInfo.InvariantCulture) +
                       " sent again)";
            }
        }

        /// <summary>
        /// Called by the patched log lines of <c>Federation.SendRequest</c> ("Send http request: ... with parameters") and
        /// <c>FedRequestMessage.PrepareToSend</c> ("Send POST/DELETE request ... with parameters") (patch 'fastsave',
        /// <c>McvsFastSave.LogParameters</c>) in place of <c>Parameters.ToString()</c>, the URL encoding of every parameter that only
        /// those lines use (<c>Gameloft.Log.Info</c> takes a string: the encode always runs; game.log cuts the line at 8,192 characters).
        /// Null: the game's own text (parameters of at most <see cref="LogParametersMaxChars"/> characters, names and values; the
        /// switch off; anything this cannot read). Else a bounded summary instead: "(not URL-encoded for this log line by MCVS Encore:
        /// 2 parameters, 624361 chars: data 624321 chars, access_token 40 chars)". The values are read through
        /// <c>RequestValue.StringValue</c> (the text the encode would get), never encoded. The first <see cref="LogParametersLineLimit"/>
        /// summaries get a line; all count in the status line. Never throws (null on any failure).
        /// </summary>
        public static string RequestLogParameters(object parameters)
        {
            try
            {
                if (!fastSave) return null;
                var dictionary = parameters as IDictionary;
                if (dictionary == null) return null;
                // Build 34 review: every request comes here twice (SendRequest, PrepareToSend); most are short, so the lengths are
                // summed first and the names listed only for the long ones (the values' text is read again then: a property read).
                long total = 0;
                foreach (DictionaryEntry entry in dictionary)
                {
                    string key = entry.Key as string;
                    total += (key == null ? 0 : key.Length) + ValueLength(entry.Value);
                }
                if (total <= LogParametersMaxChars) return null;
                var names = new List<string>();
                var lengths = new List<int>();
                total = 0;
                foreach (DictionaryEntry entry in dictionary)
                {
                    string key = entry.Key as string;
                    int length = ValueLength(entry.Value);
                    total += (key == null ? 0 : key.Length) + length;
                    names.Add(key ?? "(null)");
                    lengths.Add(length);
                }
                if (total <= LogParametersMaxChars) return null;
                var sb = new System.Text.StringBuilder();
                sb.Append(names.Count.ToString(CultureInfo.InvariantCulture)).Append(names.Count == 1 ? " parameter, " : " parameters, ")
                  .Append(total.ToString(CultureInfo.InvariantCulture)).Append(" chars: ");
                for (int i = 0; i < names.Count && i < LogParametersNames; i++)
                {
                    if (i > 0) sb.Append(", ");
                    string name = names[i];
                    sb.Append(name.Length > 64 ? name.Substring(0, 64) + "..." : name).Append(' ')
                      .Append(lengths[i].ToString(CultureInfo.InvariantCulture)).Append(" chars");
                }
                if (names.Count > LogParametersNames) sb.Append(", and ").Append((names.Count - LogParametersNames).ToString(CultureInfo.InvariantCulture)).Append(" more");
                string summary = sb.ToString();
                int n = Interlocked.Increment(ref paramsSummarized);
                Interlocked.Add(ref paramsCharsNotEncoded, total);
                if (Interlocked.Increment(ref paramsLines) <= LogParametersLineLimit)
                {
                    Info("fastsave: a game log line got a summary of its request parameters instead of their URL encoding (" + summary + "; " +
                         n.ToString(CultureInfo.InvariantCulture) + " this start; the request body is encoded as before)");
                }
                return "(not URL-encoded for this log line by MCVS Encore: " + summary + ")";
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The length of a request value's text (a string, or <c>RequestValue.StringValue</c>); 0 for null.</summary>
        private static int ValueLength(object value)
        {
            if (value == null) return 0;
            string text = value as string ?? Get(value, "StringValue") as string;
            return text == null ? 0 : text.Length;
        }

        /// <summary>
        /// "; fastsave: IsModified of large gameProfile texts: 2 the same text, 5 other lengths (no normalize), 1 the game's compare; request log
        /// lines: 6 summarized (3745926 chars not URL-encoded)", or "; fastsave: off (embedded.profile.fastSave false): ...".
        /// </summary>
        private static string DescribeFastSave()
        {
            int same = Interlocked.CompareExchange(ref fastSame, 0, 0), lengths = Interlocked.CompareExchange(ref fastLengths, 0, 0);
            int compared = Interlocked.CompareExchange(ref fastCompared, 0, 0), off = Interlocked.CompareExchange(ref fastOff, 0, 0);
            int summarized = Interlocked.CompareExchange(ref paramsSummarized, 0, 0);
            string text = "; fastsave: " + (fastSave ? "" : "off (" + FastSaveKey + " false): ");
            if (same + lengths + compared + off == 0) text += "no IsModified of a large gameProfile text yet (or no 'fastsave' patch)";
            else
            {
                text += "IsModified of large gameProfile texts: " + same.ToString(CultureInfo.InvariantCulture) + " the same text, " +
                        lengths.ToString(CultureInfo.InvariantCulture) + " other lengths (no normalize), " +
                        compared.ToString(CultureInfo.InvariantCulture) + " the game's compare" +
                        (off > 0 ? ", " + off.ToString(CultureInfo.InvariantCulture) + " with the switch off" : "");
            }
            return text + "; request log lines: " + summarized.ToString(CultureInfo.InvariantCulture) + " summarized (" +
                   Interlocked.Read(ref paramsCharsNotEncoded).ToString(CultureInfo.InvariantCulture) + " chars not URL-encoded)";
        }

        // ------------------------------------------------------------------------------------------------ templates

        /// <summary>The patched reader's clock (<see cref="Stopwatch.GetTimestamp"/>).</summary>
        public static long TemplateClock()
        {
            return Stopwatch.GetTimestamp();
        }

        /// <summary>
        /// After a <c>JsonTemplateReader</c> read its default template (<c>ReadDefaultTemplate</c>'s first call): from
        /// <paramref name="started"/> to now, the JSON parse up to <paramref name="rooted"/> (0: unknown), <paramref name="indexed"/>
        /// objects of 8 names or more found their children by the dictionary, the largest with <paramref name="largest"/> names.
        /// A slow or large one gets a "templates:" line; every read counts in the status line. Build 32 review: a template read
        /// inside this one on the same thread (a base template that was not cached yet) has its own call and line, so its time is
        /// taken out of this read's total, nodes part and status counters, and the line says how much was taken out.
        /// </summary>
        public static void TemplateRead(string source, long started, long rooted, int indexed, int largest)
        {
            try
            {
                if (started == 0) return;
                long now = Stopwatch.GetTimestamp();
                int nestedReads;
                long nested = TakeNested(started, now - started, out nestedReads);
                long ticks = NotNegative(now - started - nested);
                Interlocked.Increment(ref templateReads);
                Interlocked.Add(ref templateReadTicks, ticks);
                if (indexed > 0) Interlocked.Add(ref templateIndexed, indexed);
                Max(ref templateLargest, largest);
                MaxLong(ref templateMaxReadTicks, ticks);
                double ms = ticks * 1000.0 / Stopwatch.Frequency;
                if (ms < TemplateLogMinMs && largest < TemplateLogMinNames) return;
                Interlocked.Increment(ref templateLargeReads);
                Interlocked.Add(ref templateLargeReadTicks, ticks);
                if (Interlocked.Increment(ref templateLines) > TemplateLineLimit) return;
                string json = rooted >= started && rooted <= now
                    ? "JSON " + Ms(rooted - started) + ", nodes " + Ms(NotNegative(now - rooted - nested))
                    : "";
                if (nestedReads > 0)
                {
                    json += (json.Length > 0 ? "; " : "") + "not counting " + Ms(nested) + " in " + nestedReads.ToString(CultureInfo.InvariantCulture) +
                            (nestedReads == 1 ? " template" : " templates") + " read inside it, counted on their own";
                }
                if (json.Length > 0) json = " (" + json + ")";
                string callers = "";
                if (string.Equals(source, ProfileTemplateSource, StringComparison.Ordinal))
                {
                    // Build 32: who read the profile text (a World's first load, a TS reload, a bot's template, the default profile).
                    string chain = Callers();
                    if (chain.Length > 0) callers = "; for " + chain;
                }
                Info("templates: " + (source ?? "?") + " read in " + Ms(ticks) + json + "; " + indexed.ToString(CultureInfo.InvariantCulture) +
                     " objects of 8+ names indexed, the largest " + largest.ToString(CultureInfo.InvariantCulture) + " names (patch 'templates')" + callers);
            }
            catch (Exception)
            {
            }
        }

        // Not Math.Max: against the game's Android mscorlib (MCVS_REFS) the embedded build found no Math.Max(long, long) overload.
        private static long NotNegative(long value)
        {
            return value < 0 ? 0 : value;
        }

        /// <summary>
        /// The inclusive ticks of the reads that ended on this thread since <paramref name="started"/> (each started at or after
        /// it, so it ran inside this read; their own nested reads were taken out by them), and records this read. Reads on one
        /// thread either nest or follow each other, so those are the newest records.
        /// </summary>
        private static long TakeNested(long started, long inclusive, out int count)
        {
            long[] starts = endedStarts, ticks = endedTicks;
            if (starts == null)
            {
                endedStarts = starts = new long[NestedSlots];
                endedTicks = ticks = new long[NestedSlots];
                endedCount = 0;
            }
            int n = endedCount;
            long nested = 0;
            count = 0;
            while (n > 0 && starts[n - 1] >= started)
            {
                n--;
                nested += ticks[n];
                count++;
            }
            if (n == NestedSlots)
            {
                Array.Copy(starts, 1, starts, 0, n - 1);
                Array.Copy(ticks, 1, ticks, 0, n - 1);
                n--;
            }
            starts[n] = started;
            ticks[n] = inclusive;
            endedCount = n + 1;
            return nested;
        }

        /// <summary>After <c>TObject.FromObject(instance)</c> (the profile save's writer among others): a slow one gets a line.</summary>
        public static void TemplateFromObject(object instance, long started)
        {
            try
            {
                if (started == 0) return;
                long ticks = Stopwatch.GetTimestamp() - started;
                Interlocked.Increment(ref fromObjects);
                MaxLong(ref fromObjectMaxTicks, ticks);
                ProfileSave(instance, ticks);
                if (ticks * 1000.0 / Stopwatch.Frequency < TemplateLogMinMs) return;
                Interlocked.Increment(ref fromObjectsLarge);
                Interlocked.Add(ref fromObjectLargeTicks, ticks);
                if (Interlocked.Increment(ref templateLines) > TemplateLineLimit) return;
                Info("templates: TObject.FromObject(" + (instance == null ? "null" : instance.GetType().Name) + ") took " + Ms(ticks) +
                     " (the template writer: a profile save builds its text from it)");
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 32 diagnostics (the build-31 log's two overlapping saves on the results screen): <c>TObject.FromObject</c> of a
        /// <c>GameObject</c> is <c>GameProfileSection.FromGameObject</c>, the first thing <c>PlayerProfileComponent.DoSaveProfile</c>
        /// does, before its first await, so the stack still holds the save's callers. One line per such save (at most
        /// <see cref="ProfileLineLimit"/>): the World (TS, GS or client: <c>World.IsServer</c>, <c>World.Server.ServerType</c>), the
        /// game methods on the stack, the FromObject time, and how long after the previous one it started and from where.
        /// </summary>
        private static void ProfileSave(object instance, long ticks)
        {
            if (instance == null || instance.GetType().Name != "GameObject") return;
            string world = WorldOf(instance);
            long now = Stopwatch.GetTimestamp();
            if (IsDefaultTemplateBuild(instance))
            {
                // Build 34: the first GameObject of a process builds GameObject's default template with FromObject
                // (GameObject.InitTemplate, from World..ctor in GameApplication..ctor): not a save, not counted as one.
                Interlocked.Increment(ref notSaves);
                if (Interlocked.Increment(ref profileLines) <= ProfileLineLimit)
                {
                    string callers = Callers();
                    // Build 35: the "templates:" prefix (it was "profile:", the prefix of the per-match closing lines).
                    Info("templates: GameObject's default template, not a profile save: TObject.FromObject(GameObject) in the " + world + " World, for " +
                         (callers.Length > 0 ? callers : "?") + "; FromObject " + Ms(ticks) + "; built once per process, not counted as a save");
                }
                return;
            }
            // Build 35 part 2: the save's FromObject time and World for RepeatedText (its IsModified follows on this thread).
            threadSaveFromObject = ticks;
            threadSaveToJson = 0;
            threadSaveWorld = world;
            int match = CurrentPeriod();
            bool line = Interlocked.Increment(ref profileLines) <= ProfileLineLimit;
            string chain = line ? Callers() : null;
            string self = line ? world + ": " + (chain.Length > 0 ? chain : "?") : null;
            long previousStamp;
            string previous;
            string closing;
            lock (gate)
            {
                previousStamp = lastSaveStamp;
                previous = lastSave;
                lastSaveStamp = now;
                lastSave = self ?? world + ": (no line: over the limit)";
                lastSaveWorld = world;
                // Build 33: the status line's saves per World, in all and in the current period (issue #21: the GS World's autosave).
                closing = NextPeriodLocked(match);
                Count(savesByWorld, world);
                Count(periodSavesByWorld, world);
            }
            if (closing != null) Info(closing);
            if (!line) return;
            string after = previous == null ? "the first of this start"
                : Ms(now - previousStamp) + " after the previous one (" + previous + ")";
            string what = chain.IndexOf("DoSaveProfile", StringComparison.Ordinal) >= 0 ? "save" : "TObject.FromObject(GameObject)";
            Info("profile: " + what + " in the " + world + " World, for " + (chain.Length > 0 ? chain : "?") + "; FromObject " + Ms(ticks) +
                 "; " + after);
        }

        private static void Count(Dictionary<string, int> counts, string key)
        {
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
        }

        /// <summary>The current match period (0 without <see cref="MatchPeriod"/>), or -1 when it failed (ignored by the counters).</summary>
        private static int CurrentPeriod()
        {
            try
            {
                Func<int> match = MatchPeriod;
                return match == null ? 0 : match();
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>Build 34: true during a match (odd period), as <c>MatchClock.IsMatch</c>.</summary>
        private static bool IsMatchPeriod(int period)
        {
            return period > 0 && (period & 1) == 1;
        }

        /// <summary>The match a period belongs to (k for match k and the time after it), as <c>MatchClock.MatchOf</c>.</summary>
        private static int MatchOfPeriod(int period)
        {
            return period <= 0 ? 0 : (period + 1) / 2;
        }

        /// <summary>"before the first match", "match 3", "after match 3", as <c>MatchClock.Name</c>.</summary>
        private static string PeriodName(int period)
        {
            if (period <= 0) return "before the first match";
            string k = MatchOfPeriod(period).ToString(CultureInfo.InvariantCulture);
            return IsMatchPeriod(period) ? "match " + k : "after match " + k;
        }

        /// <summary>
        /// Under <see cref="gate"/>: when <paramref name="period"/> is above the counted one, the period's saves start again and the
        /// autosaves too when a new match began; returns the closing line of the match that ended ("profile: match 2 (...): profile
        /// saves by World GS 3; periodic autosaves due GS 1 (left out 1)"), or null. A lower or failed (-1) period is ignored (build 33
        /// review: periods only go up; read before the lock, a thread can bring one that another has already moved past).
        /// </summary>
        private static string NextPeriodLocked(int period)
        {
            if (period <= savesPeriod) return null;
            string closing = null;
            if (IsMatchPeriod(savesPeriod) && matchLines < MatchLineLimit)
            {
                matchLines++;
                string span = PeriodName(savesPeriod);
                try
                {
                    Func<int, string> spanOf = PeriodSpan;
                    if (spanOf != null) span = spanOf(savesPeriod) ?? span;
                }
                catch (Exception)
                {
                }
                bool sameMatch = autoSavesMatch == MatchOfPeriod(savesPeriod);
                closing = "profile: " + span + ": profile saves by World " + (periodSavesByWorld.Count == 0 ? "none" : JoinCounts(periodSavesByWorld)) +
                          "; periodic autosaves due " + (!sameMatch || matchAutoSavesDue.Count == 0 ? "none" : JoinCounts(matchAutoSavesDue)) +
                          " (GS left out " + (sameMatch ? matchAutoSavesSkipped : 0).ToString(CultureInfo.InvariantCulture) + "; gsMatchAutoSave " +
                          (gsMatchAutoSave ? "true" : "false") + ")";
            }
            periodSavesByWorld.Clear();
            savesPeriod = period;
            NextAutoSaveMatchLocked(MatchOfPeriod(period));
            return closing;
        }

        /// <summary>Under <see cref="gate"/>: a new match number starts the per-match autosave counters again.</summary>
        private static void NextAutoSaveMatchLocked(int match)
        {
            if (match <= autoSavesMatch) return;
            matchAutoSavesSkipped = 0;
            matchAutoSavesDue.Clear();
            autoSavesMatch = match;
        }

        /// <summary>
        /// Build 34: the match period changed (the host: <c>MatchClock.PeriodChanged</c>, on the game thread). When a match ended, its
        /// closing line now ("profile: match 2 (...): profile saves by World ...; periodic autosaves due ..."), so the last match of a
        /// start gets one too; the next save or autosave would write it otherwise. Never throws.
        /// </summary>
        public static void MatchPeriodChanged(int before, int now)
        {
            try
            {
                string closing;
                lock (gate) closing = NextPeriodLocked(now);
                if (closing != null) Info(closing);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// "; profile saves by World: GS 5, TS 3, client 2 (match 4 so far: GS 2)" ("none yet"; "after match 4 so far: TS 1" once
        /// the player left the match's GS World).
        /// </summary>
        private static string DescribeSaves()
        {
            int period = MatchPeriod != null ? CurrentPeriod() : 0;
            lock (gate)
            {
                string skipped = notSaves > 0 ? "; " + notSaves.ToString(CultureInfo.InvariantCulture) + " FromObject(GameObject) not a save (GameObject's default template)" : "";
                if (savesByWorld.Count == 0) return "; profile saves by World: none yet" + skipped;
                string text = "; profile saves by World: " + JoinCounts(savesByWorld);
                if (period > 0)
                {
                    text += " (" + PeriodName(period) + " so far: " +
                            (period != savesPeriod || periodSavesByWorld.Count == 0 ? "none" : JoinCounts(periodSavesByWorld)) + ")";
                }
                return text + skipped;
            }
        }

        /// <summary>
        /// True for <c>GameObject.InitTemplate</c>'s FromObject (the first GameObject of the process builds GameObject's static
        /// default template; <c>DefaultTemplate</c> is still null while FromObject runs, and set for every later one, the saves
        /// among them). A GameObject without that property (another build, a test look-alike) counts as a save, as before.
        /// </summary>
        private static bool IsDefaultTemplateBuild(object gameObject)
        {
            try
            {
                PropertyInfo p = gameObject.GetType().GetProperty("DefaultTemplate", BindingFlags.Instance | BindingFlags.Public);
                return p != null && p.GetIndexParameters().Length == 0 && p.GetValue(gameObject, null) == null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>"'Thread-31'", or "(no name)": the same rendering as the watchdog's (GameThreadWatchdog.ThreadLabel).</summary>
        internal static string ThreadLabel(string name)
        {
            return string.IsNullOrEmpty(name) ? "(no name)" : "'" + name + "'";
        }

        private static string JoinCounts(Dictionary<string, int> counts)
        {
            var keys = new List<string>(counts.Keys);
            keys.Sort(StringComparer.Ordinal);
            var parts = new List<string>();
            foreach (string key in keys) parts.Add(key + " " + counts[key].ToString(CultureInfo.InvariantCulture));
            return string.Join(", ", parts.ToArray());
        }

        // ------------------------------------------------------------------------------------------------ gsautosave

        /// <summary>
        /// settings.json <c>embedded.profile.gsMatchAutoSave</c> (patch 'gsautosave', build 33): true keeps the GS World's periodic
        /// profile autosave during a match (the game's behaviour), false (the default the host writes) leaves it out. Read at start.
        /// </summary>
        public static void ConfigureProfileSaves(bool gsMatchAutoSaveOn)
        {
            gsMatchAutoSave = gsMatchAutoSaveOn;
        }

        /// <summary>The value <see cref="ConfigureProfileSaves"/> set (true until then: the game's autosave).</summary>
        public static bool GsMatchAutoSave { get { return gsMatchAutoSave; } }

        /// <summary>
        /// Called by <c>PlayerProfileComponent.OnUpdateOnline</c> (patch 'gsautosave', <c>Game.McvsProfileAutoSave.Allow</c>) on the
        /// game thread once the game's periodic autosave of <paramref name="profile"/> is due (<c>World.IsServer() &amp;&amp; AutoSave
        /// &amp;&amp; DateTime.Now &gt; nextSaveDate</c>, at most once per <c>AutoSaveIntervalMinutes</c> per profile). True: the game's
        /// <c>AutoSaveAsync</c> runs. False: the patched IL calls the game's <c>ResetAutoSaveTimer()</c> instead (asked again an
        /// interval later). False only for a profile of the GS World (<c>World.Server.ServerType</c>) while
        /// <c>embedded.profile.gsMatchAutoSave</c> is false: the GS World only hosts a match (lobby, battle, results), whose end
        /// saves every connected player's whole profile (<c>GameplayComponent.OnMatchOverAsync</c>) as does a player leaving
        /// (<c>GameServerComponent.SaveAndReleaseProfile</c>). Counts what it sees for the status line; a few lines. Never throws
        /// (true on any failure).
        /// </summary>
        public static bool ProfileAutoSave(object profile)
        {
            try
            {
                string world = WorldOf(profile);
                bool skip = world == "GS" && !gsMatchAutoSave;
                int period = CurrentPeriod();
                // Build 34 review: only an autosave due during a match counts for that match (its closing line, "N this match",
                // "N in match K"); one due after it (period 2k) counts in the totals only. The period counted is the highest seen
                // (a stale or failed read counts where the clock already is).
                bool inMatch;
                int counted;
                int skippedThisMatch;
                string closing;
                lock (gate)
                {
                    closing = NextPeriodLocked(period);
                    counted = savesPeriod;
                    inMatch = IsMatchPeriod(counted);
                    Count(autoSavesDue, world);
                    if (inMatch) Count(matchAutoSavesDue, world);
                    if (skip)
                    {
                        autoSavesSkipped++;
                        if (inMatch) matchAutoSavesSkipped++;
                    }
                    skippedThisMatch = matchAutoSavesSkipped;
                }
                if (closing != null) Info(closing);
                if (Interlocked.Increment(ref autoSaveLines) <= AutoSaveLineLimit)
                {
                    Info(skip
                        ? "profile: the GS World's periodic autosave is due: left out (" + GsMatchAutoSaveKey + " false; the match end and a player " +
                          "leaving save the whole profile; asked again in AutoSaveIntervalMinutes; " +
                          (inMatch ? skippedThisMatch.ToString(CultureInfo.InvariantCulture) + " left out this match)"
                                   : (counted > 0 ? "after match " + MatchOfPeriod(counted).ToString(CultureInfo.InvariantCulture) : "not during a match") +
                                     ": not counted for a match)")
                        : "profile: the " + world + " World's periodic autosave is due: the game's save (" +
                          (world == "GS" ? GsMatchAutoSaveKey + " true" : "only the GS World's can be left out") + ")");
                }
                return !skip;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// "; periodic autosaves due: GS 2, TS 1 (GS left out 2, 1 this match)" ("1 in match 3" once the player left it: those left
        /// out during match 3, build 34 review) or "none yet" when none was due yet.
        /// </summary>
        private static string DescribeAutoSaves()
        {
            int period = MatchPeriod != null ? CurrentPeriod() : 0;
            int match = MatchOfPeriod(period);
            lock (gate)
            {
                if (autoSavesDue.Count == 0) return "; periodic autosaves due: none yet (gsMatchAutoSave " + (gsMatchAutoSave ? "true" : "false") + ")";
                return "; periodic autosaves due: " + JoinCounts(autoSavesDue) + " (GS left out " + autoSavesSkipped.ToString(CultureInfo.InvariantCulture) +
                       (match > 0 ? ", " + (match == autoSavesMatch ? matchAutoSavesSkipped : 0).ToString(CultureInfo.InvariantCulture) +
                                    (IsMatchPeriod(period) ? " this match" : " in match " + match.ToString(CultureInfo.InvariantCulture)) : "") +
                       "; gsMatchAutoSave " + (gsMatchAutoSave ? "true" : "false") + ")";
            }
        }

        /// <summary>"TS", "GS" (the server World's <c>Server.ServerType</c>), "client", or "?".</summary>
        private static string WorldOf(object gameObject)
        {
            try
            {
                object world = Get(gameObject, "World");
                if (world == null) return "?";
                object isServer = Get(world, "IsServer");
                if (!(isServer is bool) || !(bool)isServer) return isServer is bool ? "client" : "?";
                string type = Get(Get(world, "Server"), "ServerType") as string;
                return string.IsNullOrEmpty(type) ? "server" : type.ToUpperInvariant();
            }
            catch (Exception)
            {
                return "?";
            }
        }

        /// <summary>
        /// The game's methods on this thread's stack, innermost first, joined with " &lt;- " (at most <see cref="CallerChainLength"/>):
        /// frames of the framework, of Gameloft.Templates and of this assembly are left out, an async method's state machine and a
        /// lambda count as the method that holds them, a method repeated next to itself once. "" when the stack is unavailable.
        /// </summary>
        internal static string Callers()
        {
            try
            {
                var trace = new StackTrace(1, false);
                var names = new List<string>();
                int frames = trace.FrameCount;
                for (int i = 0; i < frames && names.Count < CallerChainLength; i++)
                {
                    StackFrame frame = trace.GetFrame(i);
                    MethodBase method = frame == null ? null : frame.GetMethod();
                    string name = GameMethod(method);
                    if (name == null) continue;
                    if (names.Count > 0 && names[names.Count - 1] == name) continue;
                    names.Add(name);
                }
                return string.Join(" <- ", names.ToArray());
            }
            catch (Exception)
            {
                return "";
            }
        }

        /// <summary>"Type.Method" for a game method (state machines and lambdas folded into their method), null for the rest.</summary>
        internal static string GameMethod(MethodBase method)
        {
            if (method == null) return null;
            Type type = method.DeclaringType;
            if (type == null) return null;
            string assembly = type.Assembly.GetName().Name ?? "";
            if (!IsGameAssembly(assembly)) return null;
            if ((type.Namespace ?? "").StartsWith("McvsOffline", StringComparison.Ordinal)) return null;
            string name = method.Name;
            // <Name>d__12.MoveNext (an async method), <<Name>b__0>d.MoveNext (an async lambda): the method that holds it.
            if (name == "MoveNext" && type.Name.StartsWith("<", StringComparison.Ordinal))
            {
                name = Inner(type.Name);
                type = type.DeclaringType ?? type;
            }
            // <Name>b__0 (a lambda), possibly in a display class (<>c__DisplayClass5_0, <>c).
            if (name.StartsWith("<", StringComparison.Ordinal)) name = Inner(name);
            while (type.Name.StartsWith("<", StringComparison.Ordinal) && type.DeclaringType != null) type = type.DeclaringType;
            string typeName = type.Name;
            int tick = typeName.IndexOf('`');
            if (tick > 0) typeName = typeName.Substring(0, tick);
            return typeName + "." + name;
        }

        /// <summary>"&lt;Name&gt;d__12" → "Name", "&lt;&lt;Name&gt;b__0&gt;d" → "Name".</summary>
        private static string Inner(string name)
        {
            while (name.StartsWith("<", StringComparison.Ordinal))
            {
                int depth = 0, end = -1;
                for (int i = 0; i < name.Length; i++)
                {
                    if (name[i] == '<') depth++;
                    else if (name[i] == '>' && --depth == 0)
                    {
                        end = i;
                        break;
                    }
                }
                if (end <= 1) return name;
                name = name.Substring(1, end - 1);
            }
            return name;
        }

        /// <summary>Game, GameManager and Gameloft.* except Gameloft.Templates (the writer and the reader themselves).</summary>
        private static bool IsGameAssembly(string assembly)
        {
            if (assembly == "Game" || assembly == "GameManager" || assembly == "EngineBridge") return true;
            return assembly.StartsWith("Gameloft.", StringComparison.Ordinal) && assembly != "Gameloft.Templates";
        }

        /// <summary>
        /// After <c>TObject.ToString("j")</c> (or "J") wrote <paramref name="text"/>: the profile save's text (GameProfileSection.FromGameObject
        /// is FromObject, then this). A slow one gets a line; every one counts in the status line.
        /// </summary>
        public static void TemplateToJson(string text, long started)
        {
            try
            {
                if (started == 0) return;
                long ticks = Stopwatch.GetTimestamp() - started;
                Interlocked.Increment(ref jsonTexts);
                MaxLong(ref jsonMaxTicks, ticks);
                if (threadSaveFromObject != 0) threadSaveToJson = ticks;   // build 35 part 2: the save's text (FromGameObject)
                if (ticks * 1000.0 / Stopwatch.Frequency < TemplateLogMinMs) return;
                Interlocked.Increment(ref jsonTextsLarge);
                Interlocked.Add(ref jsonLargeTicks, ticks);
                if (Interlocked.Increment(ref templateLines) > TemplateLineLimit) return;
                Info("templates: TObject.ToString(\"j\") wrote " + (text == null ? 0 : text.Length).ToString(CultureInfo.InvariantCulture) +
                     " chars in " + Ms(ticks) + " (the template writer's text: a profile save stores it)");
            }
            catch (Exception)
            {
            }
        }

        private static void Max(ref int target, int value)
        {
            int seen;
            while (value > (seen = Interlocked.CompareExchange(ref target, 0, 0)) && Interlocked.CompareExchange(ref target, value, seen) != seen)
            {
            }
        }

        private static void MaxLong(ref long target, long value)
        {
            long seen;
            while (value > (seen = Interlocked.Read(ref target)) && Interlocked.CompareExchange(ref target, value, seen) != seen)
            {
            }
        }

        // ------------------------------------------------------------------------------------------------ status

        public static int CrmReloadsSkipped { get { return crmSkipped; } }

        public static int CrmReloadsKept { get { return crmChanged; } }

        public static int FilesParsed { get { return filesParsed; } }

        public static int FilesRestored { get { return filesRestored; } }

        public static int FilesKept { get { lock (fileGate) return keptFiles.Count; } }

        public static int NormalizeHits { get { lock (gate) return normHits; } }

        public static int NormalizeMisses { get { lock (gate) return normMisses; } }

        public static int TemplateReads { get { return Interlocked.CompareExchange(ref templateReads, 0, 0); } }

        public static int TemplateObjectsIndexed { get { return Interlocked.CompareExchange(ref templateIndexed, 0, 0); } }

        public static int TemplateLargestObject { get { return Interlocked.CompareExchange(ref templateLargest, 0, 0); } }

        /// <summary>One status-line part: "data hooks: crm tables ...; json normalize ...".</summary>
        public static string Describe()
        {
            int hits, misses;
            long missTicks;
            lock (gate)
            {
                hits = normHits;
                misses = normMisses;
                missTicks = normMissTicks;
            }
            int kept, forgotten;
            lock (fileGate)
            {
                kept = keptFiles.Count;
                forgotten = filesForgotten;
            }
            return "data hooks: crm tables " + crmSkipped.ToString(CultureInfo.InvariantCulture) + " reloads skipped (same cells), " +
                   crmChanged.ToString(CultureInfo.InvariantCulture) + " reloaded (other cells), compare total " +
                   Ms(Interlocked.Read(ref crmCompareTicks)) + "; database files " + filesParsed.ToString(CultureInfo.InvariantCulture) +
                   " parsed (" + Ms(Interlocked.Read(ref fileParseTicks)) + "), " + filesRestored.ToString(CultureInfo.InvariantCulture) +
                   " restored from memory (" + Ms(Interlocked.Read(ref fileRestoreTicks)) + "), " + kept.ToString(CultureInfo.InvariantCulture) +
                   " files kept" + (forgotten > 0 ? " (" + forgotten.ToString(CultureInfo.InvariantCulture) + " forgotten: data changed)" : "") +
                   "; json normalize " + misses.ToString(CultureInfo.InvariantCulture) +
                   " large ones computed (" + Ms(missTicks) + "), " + hits.ToString(CultureInfo.InvariantCulture) + " from the cache" +
                   DescribeNormalizeSections() + DescribeTemplates() + DescribeSaves() + DescribeAutoSaves() + DescribeFastSave() + DescribeRepeats() + DescribeBotSpawns();
        }

        /// <summary>"; templates: none read (no 'templates' patch)" or "; templates: 412 read (...)".</summary>
        private static string DescribeTemplates()
        {
            int reads = Interlocked.CompareExchange(ref templateReads, 0, 0);
            int converted = Interlocked.CompareExchange(ref fromObjects, 0, 0);
            if (reads == 0 && converted == 0 && Interlocked.CompareExchange(ref jsonTexts, 0, 0) == 0) return "; templates: none read yet (or no 'templates' patch)";
            return "; templates: " + reads.ToString(CultureInfo.InvariantCulture) + " read (" + Ms(Interlocked.Read(ref templateReadTicks)) +
                   ", longest " + Ms(Interlocked.Read(ref templateMaxReadTicks)) + "; " + Interlocked.CompareExchange(ref templateLargeReads, 0, 0).ToString(CultureInfo.InvariantCulture) +
                   " slow or large ones, " + Ms(Interlocked.Read(ref templateLargeReadTicks)) + "), " +
                   Interlocked.CompareExchange(ref templateIndexed, 0, 0).ToString(CultureInfo.InvariantCulture) + " objects indexed (largest " +
                   Interlocked.CompareExchange(ref templateLargest, 0, 0).ToString(CultureInfo.InvariantCulture) + " names); FromObject " +
                   converted.ToString(CultureInfo.InvariantCulture) + " (" + Interlocked.CompareExchange(ref fromObjectsLarge, 0, 0).ToString(CultureInfo.InvariantCulture) +
                   " of 100 ms or more, " + Ms(Interlocked.Read(ref fromObjectLargeTicks)) + ", longest " + Ms(Interlocked.Read(ref fromObjectMaxTicks)) + "); ToString(j) " +
                   Interlocked.CompareExchange(ref jsonTexts, 0, 0).ToString(CultureInfo.InvariantCulture) + " (" +
                   Interlocked.CompareExchange(ref jsonTextsLarge, 0, 0).ToString(CultureInfo.InvariantCulture) + " of 100 ms or more, " +
                   Ms(Interlocked.Read(ref jsonLargeTicks)) + ", longest " + Ms(Interlocked.Read(ref jsonMaxTicks)) + ")";
        }

        /// <summary>Tests: forget the counters and the cache.</summary>
        internal static void Reset()
        {
            lock (gate)
            {
                for (int i = 0; i < NormalizeCacheSlots; i++)
                {
                    normInput[i] = null;
                    normOutput[i] = null;
                    normUsed[i] = 0;
                }
                normClock = 0;
                normHits = normMisses = normHitsSinceLine = 0;
                normMissTicks = 0;
                normBySection.Clear();
                normOther[0] = normOther[1] = 0;
                pendingSection = null;
                pendingSaved = pendingCurrent = null;
            }
            crmSkipped = crmChanged = crmLines = 0;
            crmCompareTicks = 0;
            lock (fileGate)
            {
                keptFiles.Clear();
                freshParses.Clear();
                filesParsed = filesRestored = fileLines = filesForgotten = 0;
                fileParseTicks = fileRestoreTicks = 0;
            }
            loadStarted = 0;
            loadFresh = false;
            templateReads = templateLargeReads = templateIndexed = templateLargest = templateLines = 0;
            templateReadTicks = templateLargeReadTicks = templateMaxReadTicks = 0;
            endedCount = 0;
            fromObjects = fromObjectsLarge = 0;
            fromObjectLargeTicks = fromObjectMaxTicks = 0;
            jsonTexts = jsonTextsLarge = 0;
            jsonLargeTicks = jsonMaxTicks = 0;
            profileLines = 0;
            normalizeCallerLines = 0;
            lock (gate)
            {
                lastSaveStamp = 0;
                lastSave = null;
                lastSaveWorld = null;
                savesByWorld.Clear();
                periodSavesByWorld.Clear();
                savesPeriod = -1;
                notSaves = 0;
                matchLines = 0;
                autoSavesDue.Clear();
                matchAutoSavesDue.Clear();
                autoSavesSkipped = matchAutoSavesSkipped = 0;
                autoSavesMatch = -1;
            }
            autoSaveLines = 0;
            gsMatchAutoSave = true;
            fastSave = true;
            fastSame = fastLengths = fastCompared = fastOff = fastLines = 0;
            paramsSummarized = paramsLines = 0;
            paramsCharsNotEncoded = 0;
            lock (repeatGate)
            {
                saveTracks = new ConditionalWeakTable<object, SaveTrack>();
                repeatNew = repeatSame = repeatStale = repeatStaleSaved = repeatStaleOld = 0;
                repeatSameTicks = 0;
            }
            repeatLines = 0;
            threadSaveFromObject = threadSaveToJson = 0;
            threadSaveWorld = null;
            fastSpawn = true;
            roomActive = false;
            roomThread = roomNumber = roomBots = roomBotDepth = roomSavedPhase = roomPhase = roomSlowLines = 0;
            roomStart = roomLast = roomBotStart = roomSlowestTicks = 0;
            roomLayersText = roomRefusedText = null;
            roomLayers = false;
            botRooms = botsTimed = botRoomLines = slowBotLines = botReads = botCopies = botRefused = botLayers = botOff = 0;
            botRoomTicks = botLongestRoomTicks = 0;
            SlowBotThresholdMs = SlowBotMs;
        }

        // ------------------------------------------------------------------------------------------------ botspawn

        /// <summary>settings.json key of <see cref="ConfigureBotSpawn"/> (patch 'botspawn', build 35).</summary>
        public const string FastSpawnKey = "embedded.bots.fastSpawn";

        /// <summary>Build 35: at most this many "bots: CloseRoom" lines per process (then only the status counters).</summary>
        public const int BotRoomLineLimit = 50;

        /// <summary>Build 35: a bot whose spawn took at least this long gets its own line (its phases).</summary>
        public const double SlowBotMs = 1500;

        /// <summary>Tests: the threshold <see cref="BotDone"/> uses (<see cref="SlowBotMs"/>; Reset puts it back).</summary>
        internal static double SlowBotThresholdMs = SlowBotMs;

        /// <summary>Build 35: at most this many slow-bot lines per CloseRoom.</summary>
        public const int SlowBotLinesPerRoom = 3;

        /// <summary>Build 35: at most this many slow-bot lines per process.</summary>
        public const int SlowBotLineLimit = 20;

        // The points the patched IL marks (patch 'botspawn'; BotSpawnPatch's constants are the same numbers, a test checks).
        /// <summary>CloseRoom: before <c>RemoveExtraHumans()</c> (a room's bot spawns begin; the cache of the patched IL is emptied).</summary>
        public const int BotMarkRoomBegin = 0;
        /// <summary>CloseRoom: before the <c>while (Bots.Count() &lt; n) SpawnBot()</c> loop.</summary>
        public const int BotMarkLoop = 1;
        /// <summary>CloseRoom: after the loop, before <c>BalanceTeams()</c>.</summary>
        public const int BotMarkBalance = 2;
        /// <summary>CloseRoom: after <c>BalanceTeams()</c> (the room's line; the cache of the patched IL is emptied).</summary>
        public const int BotMarkRoomEnd = 3;
        /// <summary><c>GameMatchmakingComponent.SpawnBot</c>: its first instruction (a bot begins).</summary>
        public const int BotMarkBotBegin = 4;
        /// <summary><c>GameMatchmakingComponent.SpawnBot</c>: after its <c>CreateBotWithProfile</c> call (the bot is done).</summary>
        public const int BotMarkBotEnd = 5;
        /// <summary><c>MultiplayerComponent.CreateBotWithProfile</c>: its first instruction (the bot's name and credential).</summary>
        public const int BotMarkCreate = 6;
        /// <summary>CreateBotWithProfile: before <c>AddGameObjectFromFile(PlayerTemplate, ...)</c>.</summary>
        public const int BotMarkPlayerObject = 7;
        /// <summary>CreateBotWithProfile: after one of the timed calls (the rest of the method).</summary>
        public const int BotMarkCreateRest = 8;
        /// <summary>CreateBotWithProfile: before <c>GetProfileTemplate(...)</c>.</summary>
        public const int BotMarkTemplate = 9;
        /// <summary>The patched GetProfileTemplate: before the game's <c>GameProfileSection.GetTemplate()</c> (a read of the profile text).</summary>
        public const int BotMarkTemplateRead = 10;
        /// <summary>The patched GetProfileTemplate: before the walk that looks for a declared base in a read it may keep.</summary>
        public const int BotMarkTemplateCheck = 11;
        /// <summary>The patched GetProfileTemplate: before <c>TNode.Copy()</c> of the kept read (the bot's own tree).</summary>
        public const int BotMarkTemplateCopy = 12;
        /// <summary>The patched GetProfileTemplate: the read has a declared base (not kept; every bot of the room reads again).</summary>
        public const int BotMarkTemplateRefused = 13;
        /// <summary>CreateBotWithProfile: before <c>BotProfilesRoot.AddGameObject(template, ...)</c> (the profile object).</summary>
        public const int BotMarkProfileObject = 14;
        /// <summary>CreateBotWithProfile: before <c>PlayerComponent.InitPlayer</c>.</summary>
        public const int BotMarkInitPlayer = 15;
        /// <summary>CreateBotWithProfile: before <c>CheatsComponent.AllSignatures</c>.</summary>
        public const int BotMarkSignatures = 16;
        /// <summary>CreateBotWithProfile: before the Player object's <c>FinishCreate</c>.</summary>
        public const int BotMarkPlayerFinish = 17;
        /// <summary>CreateBotWithProfile: before the profile object's <c>FinishCreate</c>.</summary>
        public const int BotMarkProfileFinish = 18;
        /// <summary>CreateBotWithProfile: before <c>InitBotPlayer</c>.</summary>
        public const int BotMarkInitBot = 19;
        /// <summary>CreateBotWithProfile: before <c>OnPlayerListChanged</c>.</summary>
        public const int BotMarkListChanged = 20;
        /// <summary>
        /// CloseRoom: the start of its own <c>catch (Exception) {}</c> (review fix): an exception the game catches ended the room
        /// before its end mark (the room's line says so; the cache of the patched IL is emptied). Without a room on this thread (an
        /// exception before the bot spawns, or after the room ended) it is ignored.
        /// </summary>
        public const int BotMarkRoomFailed = 21;
        /// <summary>One more than the highest mark.</summary>
        /// <summary>Build 38: the profile's FedId set by reflection in CreateBotWithProfile (patch 'botspawn').</summary>
        public const int BotMarkFedId = 22;
        /// <summary>Build 38: the three GetSignature*List calls and their picks after AllSignatures (patch 'botspawn').</summary>
        public const int BotMarkSignatureLists = 23;
        public const int BotMarkCount = 24;

        // The phases the marks start (index into the tick arrays); a bot's phases are PhasePick and up.
        private const int PhaseIdle = 0, PhaseSetup = 1, PhaseLoop = 2, PhaseBalance = 3, PhasePick = 4, PhaseName = 5, PhasePlayerObject = 6,
                          PhaseCreateRest = 7, PhaseTemplateCall = 8, PhaseTemplateRead = 9, PhaseTemplateCheck = 10, PhaseTemplateCopy = 11,
                          PhaseProfileObject = 12, PhaseInitPlayer = 13, PhaseSignatures = 14, PhasePlayerFinish = 15, PhaseProfileFinish = 16,
                          PhaseInitBot = 17, PhaseListChanged = 18, PhaseFedId = 19, PhaseSignatureLists = 20, PhaseCount = 21;

        private static readonly string[] PhaseNames =
        {
            "idle", "before the loop (RemoveExtraHumans, UpdateBotsWithRoomInfo)", "the loop itself (Bots.Count)", "BalanceTeams",
            "SpawnBot's player pick and mods power", "the bot's name and credential", "the Player object (AddGameObjectFromFile)",
            "the rest of CreateBotWithProfile", "GetProfileTemplate's own work", "the game's reads of the profile text",
            "the checks of a read for a declared base", "copies of the kept read (TNode.Copy)",
            "the profile object (AddGameObject from the template)", "InitPlayer", "AllSignatures", "the Player object's FinishCreate",
            "the profile object's FinishCreate", "InitBotPlayer", "OnPlayerListChanged",
            "the profile's FedId (set by reflection)", "the three GetSignature*List calls and their picks",
        };

        // fastSpawn (volatile). Until the host configures it: on (the patch is only there when the player chose it).
        private static volatile bool fastSpawn = true;
        // The room: touched only by the thread that marked its RoomBegin (the game thread), except the status counters (Interlocked).
        private static volatile bool roomActive;
        private static int roomThread, roomNumber, roomBots, roomBotDepth, roomSavedPhase, roomPhase, roomSlowLines;
        private static long roomStart, roomLast, roomBotStart, roomSlowestTicks;
        private static int roomSlowest, roomGc0, roomGcMax, roomCrmRestores, roomCrmParses, roomTextChars;
        private static long roomCrmRestoreTicks, roomCrmParseTicks;
        private static readonly long[] roomTicks = new long[PhaseCount];
        private static readonly int[] roomEntries = new int[PhaseCount];
        private static readonly long[] botTicks = new long[PhaseCount];
        private static string roomLayersText, roomRefusedText;
        private static bool roomLayers;
        // Status counters (Interlocked).
        private static int botRooms, botsTimed, botRoomLines, slowBotLines, botReads, botCopies, botRefused, botLayers, botOff;
        private static long botRoomTicks, botLongestRoomTicks;
        // ProfileString of the game's sections, by type (ProfileSection's protected property).
        private static readonly Dictionary<Type, PropertyInfo> profileStrings = new Dictionary<Type, PropertyInfo>();

        /// <summary>
        /// settings.json <c>embedded.bots.fastSpawn</c> (patch 'botspawn', build 35): true (the default the host writes) lets the
        /// bots that one <c>CloseRoom</c> spawns share one read of the human's profile text, each bot getting its own copy of it
        /// (<see cref="BotProfileKey"/>); false is the game's read for every bot. The timing lines (<see cref="BotSpawnMark"/>) do not
        /// depend on it. Read at start.
        /// </summary>
        public static void ConfigureBotSpawn(bool on)
        {
            fastSpawn = on;
        }

        /// <summary>The value <see cref="ConfigureBotSpawn"/> set (true until then).</summary>
        public static bool FastSpawn { get { return fastSpawn; } }

        /// <summary>
        /// Build 38, for the watchdog's STALL and HITCH reports (any thread; a racy read of the room's counters, for a log line only):
        /// "inside CloseRoom 1's bot spawn (bot 5 so far, now in: AllSignatures; embedded.bots.fastSpawn false; ...)" while a room's
        /// bot spawns run, else null. The owner's build-37 log had a 5 s STALL inside the room with the spawn speedups off, which read
        /// like a regression without this context.
        /// </summary>
        public static string SpawnContext()
        {
            try
            {
                if (!roomActive) return null;
                int number = roomNumber, bots = roomBots, phase = roomPhase;
                string generated = "";
                Func<int, bool> g = BotRoomGenerated;
                if (g != null) generated = g(number) ? "; generated bot profiles (patch 'botloadout')" : "; no generated bot profile in this room so far (the player's full profile per bot)";
                return "inside CloseRoom " + number.ToString(CultureInfo.InvariantCulture) + "'s bot spawn (bot " + bots.ToString(CultureInfo.InvariantCulture) +
                       " so far, now in: " + (phase >= 0 && phase < PhaseCount ? PhaseNames[phase] : "?") + "; " + FastSpawnKey + " " + (fastSpawn ? "true" : "false") +
                       generated + "): the bots' spawn, timed on the room's 'bots: CloseRoom' line";
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Build 36: true while a room's bot spawns run on this thread (between <see cref="BotMarkRoomBegin"/> and its end); the
        /// once-per-start data line of patch 'botmercs' waits for a call outside it. False without the 'botspawn' patch.
        /// </summary>
        public static bool InBotSpawnRoom { get { return roomActive && roomThread == Thread.CurrentThread.ManagedThreadId; } }

        /// <summary>
        /// Build 36 part 4: the number of the room whose bot spawns run on this thread, 0 outside one (patch 'botloadout' checks
        /// DefaultProfile.tx and takes the player's summary once per room).
        /// </summary>
        public static int BotRoomNumber { get { return roomActive && roomThread == Thread.CurrentThread.ManagedThreadId ? roomNumber : 0; } }

        /// <summary>
        /// Build 36 part 4 (the host: <c>BotLoadoutHooks.RoomProfilePart</c>): asked once at the end of every room with its number, its
        /// answer ("profile: generated (...)" or "profile: copied (reason)") goes on the room's line; null: nothing added.
        /// </summary>
        public static Func<int, string> BotRoomProfile { get; set; }

        /// <summary>
        /// Build 37 review (the host: <c>BotLoadoutHooks.RoomGenerated</c>): asked before a slow bot's line during a room, so that
        /// line names the generated profile too (the room's own answer comes only at its end); null: not asked.
        /// </summary>
        public static Func<int, bool> BotRoomGenerated { get; set; }

        /// <summary>
        /// Called by the patched IL (patch 'botspawn', <c>Game.McvsBotSpawn.Mark</c>) at the points of <c>GameServerComponent.CloseRoom</c>'s
        /// bot spawns (the <c>BotMark*</c> constants): <see cref="BotMarkRoomBegin"/> starts a room on this thread, every later mark
        /// on the same thread charges the time since the previous one to the phase that was running and starts its own phase, and
        /// <see cref="BotMarkRoomEnd"/> writes the room's line (the bot count, the total, the time per phase for all bots together,
        /// the CRM table restores and the GCs inside it, the slowest bot); <see cref="BotMarkRoomFailed"/> (CloseRoom's catch) writes
        /// it too, saying an exception ended the room. A bot of <see cref="SlowBotMs"/> or more gets a line of its
        /// own. Marks on another thread, or without a room (a bot spawned outside CloseRoom), are ignored. Two
        /// <see cref="Stopwatch.GetTimestamp"/> reads and a few array writes per mark, no allocation; never throws.
        /// </summary>
        public static void BotSpawnMark(int point)
        {
            try
            {
                long now = Stopwatch.GetTimestamp();
                int thread = Thread.CurrentThread.ManagedThreadId;
                if (point == BotMarkRoomBegin)
                {
                    if (roomActive && roomThread == thread) FinishRoom(roomLast, RoomNotEnded);
                    StartRoom(now, thread);
                    return;
                }
                if (!roomActive || roomThread != thread || point < 0 || point >= BotMarkCount) return;
                long ticks = now - roomLast;
                roomTicks[roomPhase] += ticks;
                if (roomBotDepth > 0) botTicks[roomPhase] += ticks;
                roomLast = now;
                switch (point)
                {
                    case BotMarkRoomEnd:
                        FinishRoom(now, null);
                        return;
                    case BotMarkRoomFailed:
                        FinishRoom(now, RoomFailed);
                        return;
                    case BotMarkBotBegin:
                        if (roomBotDepth++ == 0)
                        {
                            roomSavedPhase = roomPhase;
                            roomBotStart = now;
                            Array.Clear(botTicks, 0, PhaseCount);
                            roomBots++;
                        }
                        Enter(PhasePick);
                        return;
                    case BotMarkBotEnd:
                        if (roomBotDepth > 0 && --roomBotDepth == 0)
                        {
                            BotDone(now - roomBotStart);
                            roomPhase = roomSavedPhase;
                        }
                        return;
                    case BotMarkTemplateRefused:
                        Interlocked.Increment(ref botRefused);
                        roomRefusedText = roomLayersText;
                        return;
                    case BotMarkTemplateRead:
                        Interlocked.Increment(ref botReads);
                        Enter(PhaseTemplateRead);
                        return;
                    case BotMarkTemplateCopy:
                        Interlocked.Increment(ref botCopies);
                        Enter(PhaseTemplateCopy);
                        return;
                    default:
                        Enter(PhaseOf(point));
                        return;
                }
            }
            catch (Exception)
            {
            }
        }

        private static int PhaseOf(int point)
        {
            switch (point)
            {
                case BotMarkLoop: return PhaseLoop;
                case BotMarkBalance: return PhaseBalance;
                case BotMarkCreate: return PhaseName;
                case BotMarkPlayerObject: return PhasePlayerObject;
                case BotMarkCreateRest: return PhaseCreateRest;
                case BotMarkTemplate: return PhaseTemplateCall;
                case BotMarkTemplateRead: return PhaseTemplateRead;
                case BotMarkTemplateCheck: return PhaseTemplateCheck;
                case BotMarkTemplateCopy: return PhaseTemplateCopy;
                case BotMarkProfileObject: return PhaseProfileObject;
                case BotMarkInitPlayer: return PhaseInitPlayer;
                case BotMarkSignatures: return PhaseSignatures;
                case BotMarkPlayerFinish: return PhasePlayerFinish;
                case BotMarkProfileFinish: return PhaseProfileFinish;
                case BotMarkInitBot: return PhaseInitBot;
                case BotMarkListChanged: return PhaseListChanged;
                case BotMarkFedId: return PhaseFedId;
                case BotMarkSignatureLists: return PhaseSignatureLists;
                default: return PhaseCreateRest;
            }
        }

        private static void Enter(int phase)
        {
            roomPhase = phase;
            roomEntries[phase]++;
        }

        private static void StartRoom(long now, int thread)
        {
            Array.Clear(roomTicks, 0, PhaseCount);
            Array.Clear(roomEntries, 0, PhaseCount);
            Array.Clear(botTicks, 0, PhaseCount);
            roomGenerated = false;
            roomThread = thread;
            roomNumber = Interlocked.Increment(ref botRooms);
            roomBots = roomBotDepth = roomSlowLines = roomSlowest = 0;
            roomSlowestTicks = 0;
            roomCrmRestores = roomCrmParses = 0;
            roomCrmRestoreTicks = roomCrmParseTicks = 0;
            roomTextChars = 0;
            roomLayersText = roomRefusedText = null;
            roomLayers = false;
            roomGc0 = GC.CollectionCount(0);
            roomGcMax = GC.MaxGeneration > 0 ? GC.CollectionCount(GC.MaxGeneration) : 0;
            roomPhase = PhaseSetup;
            roomEntries[PhaseSetup] = 1;
            roomStart = roomLast = now;
            roomActive = true;
        }

        private static void BotDone(long ticks)
        {
            Interlocked.Increment(ref botsTimed);
            if (ticks > roomSlowestTicks)
            {
                roomSlowestTicks = ticks;
                roomSlowest = roomBots;
            }
            if (ticks * 1000.0 / Stopwatch.Frequency < SlowBotThresholdMs) return;
            if (roomSlowLines >= SlowBotLinesPerRoom || Interlocked.Increment(ref slowBotLines) > SlowBotLineLimit) return;
            roomSlowLines++;
            if (!roomGenerated)
            {
                try
                {
                    Func<int, bool> generated = BotRoomGenerated;
                    roomGenerated = generated != null && generated(roomNumber);
                }
                catch (Exception)
                {
                }
            }
            Info("bots: CloseRoom " + roomNumber.ToString(CultureInfo.InvariantCulture) + ", bot " + roomBots.ToString(CultureInfo.InvariantCulture) +
                 " took " + Ms(ticks) + " (" + SlowBotThresholdMs.ToString("0", CultureInfo.InvariantCulture) + " ms or more): " + Phases(botTicks, null, PhasePick, 1.0));
        }

        private const string RoomNotEnded = " up to its last mark (no end seen: the next CloseRoom began first; an exception in the loop?)";
        private const string RoomFailed = " up to an exception the game caught in CloseRoom (its catch ran before the room's end: the loop or BalanceTeams threw)";

        /// <summary>
        /// The room's line (once per room: at its RoomEnd; at CloseRoom's catch when an exception ended it; at the next RoomBegin
        /// when it never ended, then up to its last mark). <paramref name="unended"/> is null for a room that ended normally, else
        /// the words that say how it ended.
        /// </summary>
        private static void FinishRoom(long end, string unended)
        {
            roomActive = false;
            string profilePart = null;
            try
            {
                Func<int, string> profile = BotRoomProfile;
                if (profile != null) profilePart = profile(roomNumber);
            }
            catch (Exception)
            {
            }
            // Build 37: the room's bots got generated profiles (patch 'botloadout'): the template phase is our own build, named so.
            roomGenerated = profilePart != null && profilePart.StartsWith("profile: generated", StringComparison.Ordinal);
            long total = end - roomStart;
            Interlocked.Add(ref botRoomTicks, total);
            MaxLong(ref botLongestRoomTicks, total);
            if (Interlocked.Increment(ref botRoomLines) > BotRoomLineLimit) return;
            int gc0 = GC.CollectionCount(0) - roomGc0, max = GC.MaxGeneration;
            int gcMax = max > 0 ? GC.CollectionCount(max) - roomGcMax : 0;
            long botsTotal = 0;
            for (int p = PhasePick; p < PhaseCount; p++) botsTotal += roomTicks[p];
            var sb = new System.Text.StringBuilder(1024);
            sb.Append("bots: CloseRoom ").Append(roomNumber.ToString(CultureInfo.InvariantCulture)).Append(" spawned ")
              .Append(roomBots.ToString(CultureInfo.InvariantCulture)).Append(roomBots == 1 ? " bot in " : " bots in ").Append(Ms(total));
            if (unended != null) sb.Append(unended);
            sb.Append(" on thread ").Append(RoomThreadLabel()).Append("; profile template: ").Append(TemplateSummary())
              .Append("; per phase, all bots together (").Append(Ms(botsTotal)).Append("): ").Append(Phases(roomTicks, roomEntries, PhasePick, 0.05))
              .Append("; outside the bots: ").Append(PhaseNames[PhaseSetup]).Append(' ').Append(Ms(roomTicks[PhaseSetup]))
              .Append(", ").Append(PhaseNames[PhaseLoop]).Append(' ').Append(Ms(roomTicks[PhaseLoop]))
              .Append(", ").Append(PhaseNames[PhaseBalance]).Append(' ').Append(Ms(roomTicks[PhaseBalance]));
            sb.Append("; inside these: CRM table restores ").Append(roomCrmRestores.ToString(CultureInfo.InvariantCulture)).Append(" (").Append(Ms(roomCrmRestoreTicks))
              .Append("), CRM file parses ").Append(roomCrmParses.ToString(CultureInfo.InvariantCulture)).Append(" (").Append(Ms(roomCrmParseTicks))
              .Append("); GC gen0 +").Append(gc0.ToString(CultureInfo.InvariantCulture));
            if (max > 0) sb.Append(", gen").Append(max.ToString(CultureInfo.InvariantCulture)).Append(" +").Append(gcMax.ToString(CultureInfo.InvariantCulture));
            sb.Append(" during it");
            if (roomBots > 0)
            {
                sb.Append("; a bot ").Append(Ms(botsTotal / roomBots)).Append(" on average, the slowest bot ").Append(roomSlowest.ToString(CultureInfo.InvariantCulture))
                  .Append(" (").Append(Ms(roomSlowestTicks)).Append(')');
            }
            if (!string.IsNullOrEmpty(profilePart)) sb.Append("; ").Append(profilePart).Append(" (patch 'botloadout')");
            sb.Append(" (patch 'botspawn')");
            Info(sb.ToString());
        }

        private static string RoomThreadLabel()
        {
            string name = Thread.CurrentThread.Name;
            int id = Thread.CurrentThread.ManagedThreadId;
            int gameId = 0;
            try
            {
                Func<int> game = GameThreadId;
                if (game != null) gameId = game();
                if (string.IsNullOrEmpty(name) && gameId != 0 && id == gameId)
                {
                    Func<string> gameName = GameThreadName;
                    if (gameName != null) name = gameName();
                }
            }
            catch (Exception)
            {
            }
            return ThreadLabel(name) + " #" + id.ToString(CultureInfo.InvariantCulture) +
                   (gameId == 0 ? "" : id == gameId ? " (the game thread)" : " (not the game thread)");
        }

        /// <summary>Build 37: the room line was about a room whose bots got generated profiles (FinishRoom, from botloadout's part).</summary>
        private static bool roomGenerated;

        /// <summary>
        /// Build 37: the name of the template phase. With patch 'botloadout' the call's operand is our own generated profile (the
        /// player's summary and each bot's build), not the game's GetProfileTemplate: the owner's build-36 log called 1433.5 ms of our
        /// own work "GetProfileTemplate's own work".
        /// </summary>
        private static string TemplatePhaseName()
        {
            if (roomGenerated) return "the generated profile (patch 'botloadout': the player's summary and each bot's build)";
            int reads = roomEntries[PhaseTemplateRead], copies = roomEntries[PhaseTemplateCopy], calls = roomEntries[PhaseTemplateCall];
            if (calls > 0 && reads == 0 && copies == 0) return "the profile template call (no read seen: the generated profile, or the hook's latch)";
            return PhaseNames[PhaseTemplateCall];
        }

        /// <summary>"1 read of a 621276-char text (175.2 ms), 1 check (3.1 ms), 7 copies (210.4 ms; fastSpawn)" and the like.</summary>
        private static string TemplateSummary()
        {
            int reads = roomEntries[PhaseTemplateRead], checks = roomEntries[PhaseTemplateCheck], copies = roomEntries[PhaseTemplateCopy];
            int calls = roomEntries[PhaseTemplateCall];
            var sb = new System.Text.StringBuilder();
            if (reads == 0 && copies == 0 && roomGenerated)
            {
                sb.Append("replaced by the generated profile (").Append(calls.ToString(CultureInfo.InvariantCulture)).Append(calls == 1 ? " call" : " calls")
                  .Append(", patch 'botloadout'; no read of the player's profile text)");
                return sb.ToString();
            }
            if (reads == 0 && copies == 0)
            {
                sb.Append(calls == 0 ? "no GetProfileTemplate call" : calls.ToString(CultureInfo.InvariantCulture) + " GetProfileTemplate calls, no read seen (generated profiles, patch 'botloadout', or the hook's latch)");
                return sb.ToString();
            }
            sb.Append(reads.ToString(CultureInfo.InvariantCulture)).Append(reads == 1 ? " read" : " reads");
            if (roomTextChars > 0) sb.Append(" of a ").Append(roomTextChars.ToString(CultureInfo.InvariantCulture)).Append("-char text");
            sb.Append(" (").Append(Ms(roomTicks[PhaseTemplateRead])).Append(')');
            if (checks > 0) sb.Append(", ").Append(checks.ToString(CultureInfo.InvariantCulture)).Append(checks == 1 ? " check (" : " checks (").Append(Ms(roomTicks[PhaseTemplateCheck])).Append(')');
            // Build 38: "copies" means only these (TNode copies of the shared read); botloadout's "full profile" is the other thing.
            sb.Append(", ").Append(copies.ToString(CultureInfo.InvariantCulture)).Append(copies == 1 ? " copy of the shared read (" : " copies of the shared read (")
              .Append(Ms(roomTicks[PhaseTemplateCopy])).Append(')');
            if (!fastSpawn) sb.Append("; " + FastSpawnKey + " false: the game's read for every bot");
            else if (roomLayers) sb.Append("; not kept: the text declares @layers, the game's read for every bot");
            else if (roomRefusedText != null) sb.Append("; not kept: the read has a declared base (@base), the game's read for every bot");
            else if (copies > 0) sb.Append("; " + FastSpawnKey + ": the bots share one read, each gets its own copy");
            return sb.ToString();
        }

        /// <summary>"the profile object 2100.4 ms (7), ..." for the bot phases, longest first; phases under <paramref name="minMs"/> left out.</summary>
        private static string Phases(long[] ticks, int[] entries, int from, double minMs)
        {
            var order = new List<int>();
            for (int p = from; p < PhaseCount; p++) order.Add(p);
            order.Sort((a, b) => ticks[b].CompareTo(ticks[a]));
            var parts = new List<string>();
            foreach (int p in order)
            {
                if (ticks[p] * 1000.0 / Stopwatch.Frequency < minMs) continue;
                parts.Add((p == PhaseTemplateCall ? TemplatePhaseName() : PhaseNames[p]) + " " + Ms(ticks[p]) + (entries == null ? "" : " (" + entries[p].ToString(CultureInfo.InvariantCulture) + ")"));
            }
            return parts.Count == 0 ? "none measured" : string.Join(", ", parts.ToArray());
        }

        /// <summary>Called by the crmtables hooks: a CRM table restore (true) or a file parse (false) on the room's thread counts for the room.</summary>
        internal static void BotRoomCrm(long ticks, bool restore)
        {
            if (!roomActive || roomThread != Thread.CurrentThread.ManagedThreadId) return;
            if (restore)
            {
                roomCrmRestores++;
                roomCrmRestoreTicks += ticks;
            }
            else
            {
                roomCrmParses++;
                roomCrmParseTicks += ticks;
            }
        }

        /// <summary>
        /// Called by the patched <c>MultiplayerComponent.GetProfileTemplate</c> (patch 'botspawn', <c>Game.McvsBotSpawn.ProfileTemplate</c>)
        /// with the human's <c>GameProfileSection</c> before the game's <c>GetTemplate()</c> would read its text. Returns that text (the
        /// section's <c>ProfileString</c>, the same string object <c>GetTemplate</c> reads) when the patched IL may keep the read for
        /// the next bots of the same room and hand each bot a copy; null for the game's read: the switch off, no room on this thread
        /// (a bot spawned outside <c>CloseRoom</c>'s loop), no text, a text that declares <c>@layers</c> (the reader would merge
        /// layer files into the template and release them from the TemplateManager), or a text whose read had a declared base in
        /// this room. Never throws (null).
        /// </summary>
        public static object BotProfileKey(object section)
        {
            try
            {
                if (!roomActive || roomThread != Thread.CurrentThread.ManagedThreadId || section == null) return null;
                string text = ProfileStringOf(section);
                if (string.IsNullOrEmpty(text)) return null;
                roomTextChars = text.Length;
                if (!fastSpawn)
                {
                    Interlocked.Increment(ref botOff);
                    return null;
                }
                if (!ReferenceEquals(text, roomLayersText))
                {
                    roomLayersText = text;
                    roomLayers = DeclaresLayers(text);
                    if (roomLayers) Interlocked.Increment(ref botLayers);
                }
                if (roomLayers || ReferenceEquals(text, roomRefusedText)) return null;
                return text;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // The quotes a JSON name may have for Newtonsoft's JsonTextReader (DeclaresLayers).
        private static readonly char[] Quotes = { '"', '\'' };

        /// <summary>The section's <c>ProfileString</c> (protected, virtual: the getter of its own type), or null.</summary>
        private static string ProfileStringOf(object section)
        {
            Type type = section.GetType();
            PropertyInfo p;
            lock (profileStrings)
            {
                if (!profileStrings.TryGetValue(type, out p))
                {
                    for (Type t = type; t != null && p == null; t = t.BaseType)
                        p = t.GetProperty("ProfileString", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    profileStrings[type] = p;
                }
            }
            if (p == null || p.PropertyType != typeof(string)) return null;
            return p.GetValue(section, null) as string;
        }

        /// <summary>
        /// True when the JSON text may have a property named <c>@layers</c> (the reader's directive: its layer files are merged into
        /// the templates that follow it and released from the TemplateManager again, so each read has its own effects): a literal
        /// <c>@</c> followed by <c>layers</c> and a quote (<c>"</c>, or <c>'</c>: Newtonsoft's <c>JsonTextReader</c>, the reader of
        /// a <c>.tx</c> text, also takes single-quoted names; an unquoted name cannot start with <c>@</c>), a backslash between an
        /// <c>@</c> and the next quote of either kind (an escape: not decided here), or a <c>\u0040</c> anywhere (an escaped
        /// <c>@</c>). Conservative: a value that contains such text answers true too (the game's read for every bot). The game's
        /// writer (<c>TObject.ToString("j")</c>) writes no <c>@layers</c>.
        /// </summary>
        internal static bool DeclaresLayers(string text)
        {
            if (text == null) return false;
            for (int at = text.IndexOf('@'); at >= 0; at = text.IndexOf('@', at + 1))
            {
                int quote = text.IndexOfAny(Quotes, at + 1);
                if (quote < 0) break;
                if (quote - at - 1 == 6 && string.CompareOrdinal(text, at + 1, "layers", 0, 6) == 0) return true;
                if (text.IndexOf('\\', at + 1, quote - at - 1) >= 0) return true;
            }
            return text.IndexOf("\\u0040", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// "; bot spawns: 2 CloseRooms, 14 bots, 11.2 s (the longest room 5.7 s); profile template reads 2, copies of the shared read 14 (fastSpawn true)"
        /// or "; bot spawns: none timed yet (no CloseRoom, or no 'botspawn' patch)".
        /// </summary>
        private static string DescribeBotSpawns()
        {
            int rooms = Interlocked.CompareExchange(ref botRooms, 0, 0);
            if (rooms == 0) return "; bot spawns: none timed yet (no CloseRoom yet, or no 'botspawn' patch); " + FastSpawnKey + " " + (fastSpawn ? "true" : "false");
            int refused = Interlocked.CompareExchange(ref botRefused, 0, 0), layers = Interlocked.CompareExchange(ref botLayers, 0, 0),
                off = Interlocked.CompareExchange(ref botOff, 0, 0);
            return "; bot spawns: " + rooms.ToString(CultureInfo.InvariantCulture) + (rooms == 1 ? " CloseRoom, " : " CloseRooms, ") +
                   Interlocked.CompareExchange(ref botsTimed, 0, 0).ToString(CultureInfo.InvariantCulture) + " bots, " + Ms(Interlocked.Read(ref botRoomTicks)) +
                   " (the longest room " + Ms(Interlocked.Read(ref botLongestRoomTicks)) + ")" +
                   (roomActive ? " (CloseRoom " + roomNumber.ToString(CultureInfo.InvariantCulture) + " in progress: its bots so far are counted, its time is not)" : "") +
                   "; profile template reads " +
                   Interlocked.CompareExchange(ref botReads, 0, 0).ToString(CultureInfo.InvariantCulture) + ", copies of the shared read " +
                   Interlocked.CompareExchange(ref botCopies, 0, 0).ToString(CultureInfo.InvariantCulture) +
                   (refused > 0 ? ", reads not kept (a declared base) " + refused.ToString(CultureInfo.InvariantCulture) : "") +
                   (layers > 0 ? ", texts not kept (@layers) " + layers.ToString(CultureInfo.InvariantCulture) : "") +
                   (off > 0 ? ", bots read with the switch off " + off.ToString(CultureInfo.InvariantCulture) : "") +
                   "; " + FastSpawnKey + " " + (fastSpawn ? "true" : "false");
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static readonly Dictionary<Type, Dictionary<string, PropertyInfo>> properties = new Dictionary<Type, Dictionary<string, PropertyInfo>>();

        /// <summary>A public instance property of the object's type, the PropertyInfo cached per type and name.</summary>
        private static object Get(object target, string property)
        {
            if (target == null) return null;
            Type type = target.GetType();
            PropertyInfo p;
            lock (properties)
            {
                Dictionary<string, PropertyInfo> ofType;
                if (!properties.TryGetValue(type, out ofType))
                {
                    ofType = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);
                    properties[type] = ofType;
                }
                if (!ofType.TryGetValue(property, out p))
                {
                    p = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public);
                    ofType[property] = p;
                }
            }
            if (p == null) throw new InvalidOperationException(type.FullName + " has no public property " + property);
            return p.GetValue(target, null);
        }

        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> fieldInfos = new Dictionary<Type, Dictionary<string, FieldInfo>>();

        private static FieldInfo FieldOf(object target, string field)
        {
            Type type = target.GetType();
            FieldInfo f;
            lock (fieldInfos)
            {
                Dictionary<string, FieldInfo> ofType;
                if (!fieldInfos.TryGetValue(type, out ofType))
                {
                    ofType = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);
                    fieldInfos[type] = ofType;
                }
                if (!ofType.TryGetValue(field, out f))
                {
                    f = type.GetField(field, BindingFlags.Instance | BindingFlags.Public);
                    ofType[field] = f;
                }
            }
            if (f == null) throw new InvalidOperationException(type.FullName + " has no public field " + field);
            return f;
        }

        /// <summary>A public instance field (Table.Fields, Table.Rows), the FieldInfo cached per type and name.</summary>
        private static object GetField(object target, string field)
        {
            return target == null ? null : FieldOf(target, field).GetValue(target);
        }

        private static void SetField(object target, string field, object value)
        {
            FieldOf(target, field).SetValue(target, value);
        }

        /// <summary>Sets a public instance property (its setter may be non-public: Table.Database and Table.Name are public).</summary>
        private static void Set(object target, string property, object value)
        {
            PropertyInfo p = target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public);
            if (p == null || !p.CanWrite) throw new InvalidOperationException(target.GetType().FullName + " has no settable property " + property);
            p.SetValue(target, value, null);
        }

        private static string Ms(long ticks)
        {
            return (ticks * 1000.0 / Stopwatch.Frequency).ToString("0.0", CultureInfo.InvariantCulture) + " ms";
        }

        private static void Info(string line)
        {
            try
            {
                Action<string> sink = info;
                if (sink != null) sink(line);
            }
            catch (Exception)
            {
            }
        }
    }
}
