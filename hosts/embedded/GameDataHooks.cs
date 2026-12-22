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
    /// <item>Patch 'crmtables', build 39 (Gameloft.Engine <c>Database.OnTableLoaded</c>, <c>Table.ApplyCRMTableChanges</c>,
    /// <c>PerUserDatabase.GetDatabase</c>): <see cref="CrmApplyBegin"/>/<see cref="CrmApplyEnd"/> time every full CRM apply and
    /// <see cref="CrmRowFor"/>/<see cref="CrmRowScanned"/> count its cells and the rows walked (all on the 'bots: CloseRoom' line);
    /// two settings, off in build 39 for an A/B, on by default on Android since build 40 (the host's default; off on PC):
    /// <see cref="CrmBatchKey"/> (<see cref="CrmBatchBegin"/>: a new per-user database's changer handlers as one batch, the last
    /// changer applied once) and <see cref="CrmIndexedKey"/> (<see cref="CrmRowFor"/> answers from a map of the index column). Build
    /// 40: <see cref="CrmDatabaseLoaded"/> takes a new per-user database's CRM fingerprint after its handlers. Build 41: the longest
    /// full apply per room, per status window and per start, and a line per apply of <see cref="SlowApplyMs"/> or more, with its
    /// database, where it ran, its cells and rows, the GCs during it and what came right before it.</item>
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
                // Build 39: every Changer set the patched setter sees (the batch's stored sets do not come here).
                Interlocked.Increment(ref crmSets);
                bool room = InRoomThread();
                if (room) roomCrmSets++;
                // Build 41 review: a database's first Changer with table changers is applied by the game's setter right away (its
                // OnTableLoaded, no Load), so that apply is this database's.
                if (current == null && incoming != null)
                {
                    IList first = Get(incoming, "TableChangers") as IList;
                    if (first != null && first.Count > 0) NoteCrmContext(FileOf(database), AfterFirstChanger);
                }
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
                if (room)
                {
                    if (difference == null) roomCrmSame++;
                    else roomCrmOther++;
                }
                if (Interlocked.Increment(ref crmLines) > CrmLineLimit)
                {
                    if (room) roomCrmLinesDropped++;
                }
                else
                {
                    Info("crm tables: " + file + (difference == null
                             ? " got the same CRM cells again (" + CountOf(a.Count, "table") + ", " +
                               CountOf(cells, "cell") + "): kept, no reload from disk"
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
                if (Interlocked.Increment(ref fileLines) > FileLineLimit)
                {
                    if (InRoomThread()) roomCrmLinesDropped++;
                }
                else
                {
                    Info("crm tables: " + path + " restored from memory (" + CountOf(count, "table") + ", " +
                         CountOf(kept.RowCount, "row") + ") in " + Ms(ticks) + ", no read from disk");
                }
                // Build 41: the game's OnTableLoaded (its full apply) comes next. Build 41 review: noted after the line, so the gap to
                // the apply does not hold the line's write.
                NoteCrmContext(path, AfterRestore);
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
            string parsed = null;
            try
            {
                if (started == 0 || database == null || string.IsNullOrEmpty(path)) return;
                long ticks = Stopwatch.GetTimestamp() - started;
                Interlocked.Increment(ref filesParsed);
                Interlocked.Add(ref fileParseTicks, ticks);
                BotRoomCrm(ticks, false);
                parsed = path;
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
                            kept = "its rows are kept in memory for the next loads (" + CountOf(file.Names.Length, "table") + ", " +
                                   CountOf(file.RowCount, "row") + ", " + CountOf(file.CellCount, "cell") + ")";
                        }
                    }
                }
                if (Interlocked.Increment(ref fileLines) > FileLineLimit)
                {
                    if (InRoomThread()) roomCrmLinesDropped++;
                }
                else
                {
                    Info("crm tables: " + path + " read from disk and parsed in " + Ms(ticks) +
                         (fresh ? " (a new database)" : " (a reload)") + (kept == null ? "" : "; " + kept));
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                // Build 41: the game's OnTableLoaded (its full apply) comes next. Build 41 review: noted after the line (the gap to the
                // apply does not hold its write), and also when the keeping failed.
                if (parsed != null) NoteCrmContext(parsed, AfterParse);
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

        // ------------------------------------------------------------------------------------------------ crmtables, build 39

        /// <summary>
        /// Build 39 (an A/B setting; build 40: default true on Android, false on PC): a NEW per-user database's <c>PerUserDatabase.DatabaseLoaded</c>
        /// handlers run as one batch (<see cref="CrmBatchBegin"/>): each handler's <c>Changer</c> is stored, and the CRM cells of
        /// the last one are applied once at the end, instead of a reload and a full apply per handler. Off: the game's sequence.
        /// </summary>
        public const string CrmBatchKey = "embedded.crm.batchNewDatabase";

        /// <summary>
        /// Build 39 (an A/B setting; build 40: default true on Android, false on PC): <c>Table.ApplyCRMTableChanges</c> finds a cell's row through a
        /// map of the index column, built once per table apply (<see cref="CrmRowFor"/>), instead of the game's scan of the rows
        /// for every cell. Off: the game's scan.
        /// </summary>
        public const string CrmIndexedKey = "embedded.crm.indexedApply";

        /// <summary>Build 39: at most this many "crm tables: ... batch" lines per process (then the counters and the room lines).</summary>
        public const int CrmBatchLineLimit = 20;

        /// <summary>
        /// Build 40: the marker the Android host writes once it turned a stored false of <see cref="CrmBatchKey"/> and
        /// <see cref="CrmIndexedKey"/> (build 39's default) on, so a later false stays (the owner's build-38 precedent).
        /// </summary>
        public const string CrmDefaultsVersionKey = "embedded.crm.defaultsVersion";

        /// <summary>The value of <see cref="CrmDefaultsVersionKey"/>: the build whose defaults (true on Android) the stored values follow.</summary>
        public const long CrmDefaultsVersion = 40;

        /// <summary>Build 40: at most this many "crm tables: ... fingerprint" lines per process (databases outside a bot room).</summary>
        public const int CrmFingerprintLineLimit = 16;

        /// <summary>
        /// Build 40: a fingerprint hashes at most this many cells of one database (then only the tables' names and row counts):
        /// the cost stays bounded whatever a CRM document names. The same limit in both modes, so the fingerprints stay comparable.
        /// </summary>
        public const int CrmFingerprintCellLimit = 250000;

        /// <summary>
        /// Build 39: the names of the game's <c>DatabaseLoaded</c> handlers that only set the new database's <c>Changer</c> (they
        /// read no table): <c>CRMComponent</c> (Gameloft.Engine) and <c>GameplayCRMComponent</c> (Game), both
        /// <c>PerUserDatabase_DatabaseLoaded</c>.
        /// </summary>
        internal static readonly string[] CrmChangerHandlerTypes = { "Gameloft.Engine.CRMComponent", "Game.GameplayCRMComponent" };

        /// <summary>Build 39: <c>ScheduleDataTableController&lt;T&gt;</c>, the one other DatabaseLoaded subscriber of the game's assemblies.</summary>
        internal const string ScheduleControllerType = "Gameloft.Engine.Notifications.ScheduleDataTableController`1";

        internal const string DatabaseLoadedHandlerName = "PerUserDatabase_DatabaseLoaded";

        // The two A/B switches (volatile). Until the host configures them: off (the game's code).
        private static volatile bool crmBatchOn, crmIndexedOn;
        // Status counters (Interlocked).
        private static int crmSets, crmNewDatabases, crmBatches, crmBatchRefused, crmBatchDeferred, crmBatchStopped, crmBatchLines;
        private static int crmApplies, crmTableApplies;
        private static long crmApplyTicks, crmApplyMaxTicks, crmCells, crmRowsWalked, crmIndexLookups, crmIndexBuilds;
        private static string crmLastRefusal;
        [ThreadStatic] private static long applyStarted;
        // The indexed lookup of one table apply (this thread): the table's arrays, per column a state and a map of the first row per key.
        private const byte ColumnNone = 0, ColumnSeen = 1, ColumnMapped = 2, ColumnScan = 3;
        [ThreadStatic] private static object[][] ixRows;
        [ThreadStatic] private static string[] ixFields;
        [ThreadStatic] private static byte[] ixState;
        [ThreadStatic] private static Dictionary<string, int>[] ixMaps;
        [ThreadStatic] private static int[] ixMapRows;   // per column: the most rows its map has held (about its capacity)
        // Build 39 review: a map that held more than this many rows and over 4 times the current table's is made anew.
        internal const int MapShrinkRows = 1024;

        // Build 41 (the tester's build-40 report, section 4: every build-40 log had one full apply of 35-96 ms among applies of about
        // 2 ms, and the room line could not show it). Per apply, read outside its timed bracket: the process's cell, row and index
        // counters and the GC counts at its begin (this thread's apply; another thread's apply at the same time would add to the
        // counters, none was seen in the logs). This thread's CRM context: the file of the database the next apply is for and the
        // CRM work that came right before it (set by the restore, the parse and the batch's end), when that work ended, and when
        // this thread's previous apply and its last fingerprint ended.
        [ThreadStatic] private static long applyCells0, applyRows0, applyIndexed0;
        [ThreadStatic] private static int applyGen0, applyGen1, applyGen2;
        [ThreadStatic] private static string ctxFile, ctxEvent;
        [ThreadStatic] private static long ctxEventEnd, lastApplyEnd, lastPrintEnd;
        // Build 41 review (the tester's build-40 L2: Mono's dump caught the game thread inside an apply, and the capture runs GCs of its
        // own): thread dumps begun and running (the host brackets each capture), read at the apply's begin and end.
        [ThreadStatic] private static int applyDumps0;
        [ThreadStatic] private static bool applyDumpRunning0;
        private static int dumpsStarted, dumpsRunning;
        // The generations whose counts are read (gen0 to gen2 at most; Mono's SGen has gen0 and gen1).
        private static readonly int GcGenerations = Math.Min(2, Math.Max(0, GC.MaxGeneration));
        private static readonly object applyGate = new object();
        // Under applyGate: the longest apply of the start and of the status window, and the window's apply count.
        private static ApplyRecord startLongest, windowLongest;
        private static int windowApplies;
        // Status counters (Interlocked): applies of SlowApplyMs or more, and their lines.
        private static int slowApplies, slowApplyLines;

        /// <summary>Build 41: a full apply of this many ms or more gets a line of its own (at most <see cref="SlowApplyLineLimit"/> per start).</summary>
        public const double SlowApplyMs = 20.0;

        /// <summary>Build 41: at most this many slow-apply lines per start; then one line says so, and the status line keeps counting.</summary>
        public const int SlowApplyLineLimit = 8;

        // The context's words (CRM work right before an apply).
        private const string AfterRestore = "a restore from memory", AfterParse = "a read from disk and parse", AfterBatch = "the end of a new per-user database's batch (its one apply)",
                             AfterPrint = "a CRM fingerprint", AfterApply = "another full apply",
                             // Build 41 review: the game's Changer setter applies right away when a database gets its first Changer (no
                             // Load); a batch whose stored sets had no CRM cells has no apply of its own.
                             AfterFirstChanger = "the database's first Changer set (the game applies it right away)",
                             AfterBatchNoApply = "the end of a new per-user database's batch (no apply of its own)";

        /// <summary>Build 41: one full apply, as the room line, the status line and the slow-apply line describe it.</summary>
        internal sealed class ApplyRecord
        {
            public long Ticks, Cells, Rows, Indexed;
            public int Gen0, Gen1, Gen2;
            public string File;    // the database's file ("Design/MCVS_Meta.xlsx"); null: not known
            public string Where;   // "CloseRoom 1, bot 1", "CloseRoom 1, outside the bots", "outside a bot room, …"
            public string InRoom;  // inside a room: "bot 1" or "outside the bots"; null outside one
            public bool Dump;      // build 41 review: a thread dump capture began or ran during it

            /// <summary>"MCVS_Meta" (the kind), or "a database not known".</summary>
            public string Kind { get { return File == null ? "a database not known" : KindOf(File); } }

            /// <summary>
            /// "1594 cells, 3051 rows walked, indexed, 1560 cells by index; GC gen0 +1, gen1 +1 during it"; build 41 review: then
            /// "; a thread dump ran during it" when one did (its pauses and its own GCs are then in the apply's time).
            /// </summary>
            public string Detail()
            {
                return CountOf(Cells, "cell") + ", " + CountOf(Rows, "row") + " walked, " +
                       (Indexed > 0 ? "indexed, " + CountOf(Indexed, "cell") + " by index" : Cells > 0 ? "scanned, no cell by index" : "no cell looked up") +
                       "; " + GcText(Gen0, Gen1, Gen2) + (Dump ? "; a thread dump ran during it" : "");
            }
        }

        /// <summary>"GC gen0 +1, gen1 +1 during it" (the generations the runtime has, up to gen2), or "no GC during it".</summary>
        internal static string GcText(int gen0, int gen1, int gen2)
        {
            if (gen0 == 0 && gen1 == 0 && gen2 == 0) return "no GC during it";
            var sb = new System.Text.StringBuilder("GC gen0 +");
            sb.Append(gen0.ToString(CultureInfo.InvariantCulture));
            if (GcGenerations >= 1) sb.Append(", gen1 +").Append(gen1.ToString(CultureInfo.InvariantCulture));
            if (GcGenerations >= 2) sb.Append(", gen2 +").Append(gen2.ToString(CultureInfo.InvariantCulture));
            return sb.Append(" during it").ToString();
        }

        /// <summary>
        /// settings.json <see cref="CrmBatchKey"/> and <see cref="CrmIndexedKey"/> (patch 'crmtables', build 39; false in build 39,
        /// since build 40 true on Android and false on PC by default; the diagnostics mode does not change them). Read at start.
        /// </summary>
        public static void ConfigureCrmSpeedups(bool batchNewDatabase, bool indexedApply)
        {
            crmBatchOn = batchNewDatabase;
            crmIndexedOn = indexedApply;
        }

        /// <summary>The value of <see cref="CrmBatchKey"/> that <see cref="ConfigureCrmSpeedups"/> set (false until then).</summary>
        public static bool CrmBatchOn { get { return crmBatchOn; } }

        /// <summary>The value of <see cref="CrmIndexedKey"/> that <see cref="ConfigureCrmSpeedups"/> set (false until then).</summary>
        public static bool CrmIndexedOn { get { return crmIndexedOn; } }

        /// <summary>Build 39: full CRM applies timed (<c>Database.OnTableLoaded</c>'s <c>ApplyCRMTableChanges</c>).</summary>
        public static int CrmApplyCount { get { return Interlocked.CompareExchange(ref crmApplies, 0, 0); } }

        /// <summary>Build 39: new per-user databases seen by <see cref="CrmBatchBegin"/>.</summary>
        public static int CrmNewDatabaseCount { get { return Interlocked.CompareExchange(ref crmNewDatabases, 0, 0); } }

        /// <summary>Build 39: batches that ran (<see cref="CrmBatchEnd"/>), and new databases not batched with the switch on.</summary>
        public static int CrmBatchCount { get { return Interlocked.CompareExchange(ref crmBatches, 0, 0); } }

        public static int CrmBatchRefusedCount { get { return Interlocked.CompareExchange(ref crmBatchRefused, 0, 0); } }

        /// <summary>Build 39: cells the indexed lookup answered from a map (<see cref="CrmRowFor"/>).</summary>
        public static long CrmIndexLookupCount { get { return Interlocked.Read(ref crmIndexLookups); } }

        /// <summary>Build 39: cells looked up (every <see cref="CrmRowFor"/> call) and the rows walked (scans and map builds).</summary>
        public static long CrmCellCount { get { return Interlocked.Read(ref crmCells); } }

        public static long CrmRowsWalkedCount { get { return Interlocked.Read(ref crmRowsWalked); } }

        /// <summary>
        /// Called by the patched <c>PerUserDatabase.GetDatabase(path, credential, acceptInvalid)</c> (<c>McvsCrmTables.RaiseLoaded</c>)
        /// for a NEW per-user database, with the event's handlers, before they run; the database's <c>Changer</c> is still null.
        /// Counts the new database (for the room line and the status). True only with <see cref="CrmBatchKey"/> on and when every
        /// handler is one of the game's changer handlers (<see cref="CrmChangerHandlerTypes"/>) or a
        /// <c>ScheduleDataTableController</c> that does not watch this file (its handler then does nothing): the patched IL then
        /// stores each handler's changer without a reload and applies the last one once after the last handler (also when a
        /// handler throws). A controller that watches this file (it would take the new database and read its table during the
        /// event, so it must see every intermediate state), a handler of any other kind, or any failure: false, the game's
        /// sequence. A reflection walk of the handler list per new database (a few per bot), never per frame. Never throws.
        /// </summary>
        public static bool CrmBatchBegin(object database, object handlers)
        {
            try
            {
                Interlocked.Increment(ref crmNewDatabases);
                if (InRoomThread())
                {
                    roomNewDatabases++;
                    // Build 41 (the tester's build-40 report, 6.9): kept for the room's end, which reads their credentials (one list
                    // add here; nothing is read inside the room).
                    // Build 41 review: weak references (a room that never ends keeps no bot database alive after the game unloads it).
                    if (database != null && roomDatabases.Count < RoomDatabaseLimit) roomDatabases.Add(new WeakReference(database));
                }
                if (!crmBatchOn || database == null) return false;
                Delegate list = handlers as Delegate;
                if (list == null) return false;
                string file = Get(database, "File") as string;
                string refusal = BatchRefusal(list, file);
                if (refusal != null)
                {
                    Interlocked.Increment(ref crmBatchRefused);
                    crmLastRefusal = refusal;
                    if (InRoomThread()) roomBatchRefused++;
                    if (Interlocked.Increment(ref crmBatchLines) <= CrmBatchLineLimit)
                        Info("crm tables: " + file + ": a new per-user database's DatabaseLoaded handlers run one by one (not batched: " + refusal + ") (" + CrmBatchKey + ")");
                    else if (InRoomThread()) roomCrmLinesDropped++;   // build 40 (report 6.4): on the room's "not written" summary
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Null when every handler of <paramref name="list"/> may run in a batch on a new database of <paramref name="file"/>, else
        /// why not. A changer handler (<see cref="CrmChangerHandlerTypes"/>) only sets the database's <c>Changer</c>; a
        /// <c>ScheduleDataTableController</c>'s handler does something only when its own database has the same file (the game:
        /// <c>Database != null &amp;&amp; database.File == Database.File</c>, then <c>SetDatabase</c> and a typed <c>GetTable</c> of
        /// the new database during the event).
        /// </summary>
        internal static string BatchRefusal(Delegate list, string file)
        {
            if (string.IsNullOrEmpty(file)) return "the database has no file";
            foreach (Delegate handler in list.GetInvocationList())
            {
                MethodInfo method = handler.Method;
                Type declaring = method == null ? null : method.DeclaringType;
                if (declaring == null || method.Name != DatabaseLoadedHandlerName || handler.Target == null)
                    return "a DatabaseLoaded handler of an unknown kind (" + (declaring == null ? "?" : declaring.FullName) + "." + (method == null ? "?" : method.Name) + ")";
                if (Array.IndexOf(CrmChangerHandlerTypes, declaring.FullName) >= 0) continue;
                // The game's trimmed mscorlib has GetGenericTypeDefinition only as a throwing stub (EmbeddedDllResolutionTests): the
                // closed type's namespace and name ("ScheduleDataTableController`1") say the same.
                if (declaring.Namespace + "." + declaring.Name == ScheduleControllerType)
                {
                    object watched = Get(handler.Target, "Database");
                    if (watched == null) continue;
                    if (!string.Equals(Get(watched, "File") as string, file, StringComparison.Ordinal)) continue;
                    return "a ScheduleDataTableController watches " + file + " and would read the new database's table during the event";
                }
                return "a DatabaseLoaded handler of an unknown kind (" + declaring.FullName + "." + method.Name + ")";
            }
            return null;
        }

        /// <summary>
        /// Called by the patched IL after the batch's last handler (in its finally, before the one apply): how many changer sets were
        /// deferred, whether any of them would have reloaded the tables (then the last changer is applied once now), and whether the
        /// batch ended early (a changer with a table named like the PC build's GamepadAimAssist side effect: from that set on the
        /// game's own setter ran). Counters and one line (at most <see cref="CrmBatchLineLimit"/> per process). Never throws.
        /// </summary>
        public static void CrmBatchEnd(object database, int sets, bool reload, bool stopped)
        {
            try
            {
                Interlocked.Increment(ref crmBatches);
                Interlocked.Add(ref crmBatchDeferred, sets);
                if (stopped) Interlocked.Increment(ref crmBatchStopped);
                if (InRoomThread())
                {
                    roomBatches++;
                    roomBatchDeferred += sets;
                }
                if (Interlocked.Increment(ref crmBatchLines) <= CrmBatchLineLimit)
                {
                    Info("crm tables: " + (Get(database, "File") as string) + ": a new per-user database's DatabaseLoaded handlers ran as one batch: " +
                         sets.ToString(CultureInfo.InvariantCulture) + (sets == 1 ? " changer set" : " changer sets") + " stored, " +
                         (stopped ? "ended early (a changer with a GamepadAimAssist table: the game's setter from there on)"
                                  : reload ? "the last changer is applied once now" : "nothing to apply (no CRM cells)") + " (" + CrmBatchKey + ")");
                }
                else if (InRoomThread())
                {
                    // Build 40 (the tester's build-39 report, 6.4: rooms 2 and 3 had no batch lines and no summary): on the room's
                    // "not written" summary; outside a room, on the status line's "lines not written".
                    roomCrmLinesDropped++;
                }
                // Build 41: the batch's one apply comes next (McvsFlushBatch applies only when a stored set would have reloaded). Build
                // 41 review: a batch with no apply of its own names no database for the next apply, and the context is noted after
                // the line (the gap to the apply does not hold its write).
                if (reload) NoteCrmContext(FileOf(database), AfterBatch);
                else NoteCrmContext(null, AfterBatchNoApply);
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------------------------------------------ crmtables, build 40

        // Build 40: the CRM fingerprints. Taken for the bots' databases (inside a CloseRoom's bot loop) only when the host says so
        // (the diagnostics mode); for every other new per-user database (the player's) always. Status counters (Interlocked).
        private static volatile bool crmPrintBots;
        private static int crmPrints, crmPrintsRoom, crmPrintsSkipped, crmPrintLines, crmPrintsCapped, crmPrintsPastLimit;
        private static int crmPrintsCountOnly;   // build 41: fingerprints of databases without CRM cells (their table count only)
        private static long crmPrintTicks, crmPrintMaxTicks, crmPrintCells;

        /// <summary>
        /// Build 40 (the host, at start): whether the bots' new per-user databases get a CRM fingerprint too (true in the diagnostics
        /// mode: their cost is inside the bot spawn's pause); the player's (outside a bot room) always get one.
        /// </summary>
        public static void ConfigureCrmFingerprints(bool bots)
        {
            crmPrintBots = bots;
        }

        /// <summary>Build 40: whether <see cref="CrmDatabaseLoaded"/> takes the bots' fingerprints (<see cref="ConfigureCrmFingerprints"/>).</summary>
        public static bool CrmFingerprintBots { get { return crmPrintBots; } }

        /// <summary>Build 40: fingerprints taken (inside and outside bot rooms).</summary>
        public static int CrmFingerprintCount { get { return Interlocked.CompareExchange(ref crmPrints, 0, 0); } }

        /// <summary>
        /// Called by the patched <c>PerUserDatabase.GetDatabase</c> (<c>McvsCrmTables.RaiseLoaded</c>) after a NEW per-user database's
        /// <c>DatabaseLoaded</c> handlers, in both modes: after the batch's one apply or after the game's last reload, so the
        /// database holds its final rows (a handler that threw: no call). Takes its CRM fingerprint (<see cref="CrmFingerprint"/>),
        /// timed: inside a bot room (only with <see cref="ConfigureCrmFingerprints"/>'s yes) for the room's line, else one line
        /// (at most <see cref="CrmFingerprintLineLimit"/> per process). Never throws.
        /// </summary>
        public static void CrmDatabaseLoaded(object database)
        {
            bool budgeted = false;
            try
            {
                if (database == null) return;
                bool room = InRoomThread();
                if (room && !crmPrintBots)
                {
                    Interlocked.Increment(ref crmPrintsSkipped);
                    return;
                }
                // Build 40 review: outside a room the line budget is checked before the hash (a fingerprint past the limit would cost
                // time for no line); the skips are counted on the status line.
                if (!room)
                {
                    budgeted = true;
                    if (Interlocked.Increment(ref crmPrintLines) > CrmFingerprintLineLimit)
                    {
                        Interlocked.Increment(ref crmPrintsPastLimit);
                        return;
                    }
                }
                long started = Stopwatch.GetTimestamp();
                CrmPrint print = CrmFingerprint(database);
                string file = Get(database, "File") as string;
                long ended = Stopwatch.GetTimestamp();
                long ticks = ended - started;
                // Build 41: for the slow-apply line (what came before an apply, and when this thread's last fingerprint ended). Build
                // 41 review: a fingerprint names no database for the next apply (the game's apply that could follow is another
                // database's, and the hooks before it name it).
                lastPrintEnd = ended;
                ctxFile = null;
                ctxEvent = AfterPrint;
                ctxEventEnd = ended;
                Interlocked.Increment(ref crmPrints);
                Interlocked.Add(ref crmPrintTicks, ticks);
                Interlocked.Add(ref crmPrintCells, print.Cells);
                MaxLong(ref crmPrintMaxTicks, ticks);
                if (print.Capped) Interlocked.Increment(ref crmPrintsCapped);
                if (print.TableCountOnly) Interlocked.Increment(ref crmPrintsCountOnly);
                if (room)
                {
                    Interlocked.Increment(ref crmPrintsRoom);
                    RoomPrint(KindOf(file), print.Text, ticks, print.Cells, print.TableCountOnly);
                    return;
                }
                // Build 40 review: whose database it is is known for sure only before the first bot room (the player's, at the start).
                // Build 41 (the tester's build-40 report, 6.9): after a room, its credential (the game's key of the database) is
                // compared with the ones of the player's databases at the start and of the bots' databases in the rooms. The
                // credential itself is never written.
                int rooms = SpawnRoomsFinished;
                string owner = rooms == 0 ? null : OwnerAfterRooms(database);
                if (rooms == 0) NotePlayerCredential(database);
                Info("crm tables: " + file + ": CRM fingerprint " + print.Text + " after its load (a new per-user database outside a bot room, " +
                     (rooms == 0 ? "before the first one: the player's at the start; "
                                 : "after " + CountOf(rooms, "bot room") + ": " + owner + "; ") +
                     print.Describe() + "; " + Ms(ticks) + "; " + CrmBatchKey + " " + (crmBatchOn ? "true" : "false") + ", " + CrmIndexedKey + " " +
                     (crmIndexedOn ? "true" : "false") + ")");
                budgeted = false;
                // Build 41 review: outside a room the fingerprint ends after its line (the gap to a later apply does not hold its write).
                lastPrintEnd = ctxEventEnd = Stopwatch.GetTimestamp();
            }
            catch (Exception)
            {
                // A foreign object (no line written) gives its line back.
                if (budgeted) Interlocked.Decrement(ref crmPrintLines);
            }
        }

        // Build 41 (the tester's build-40 report, 6.9: a Gameplay and Meta pair after each room said "whose is not known"): the
        // credentials of the player's databases at the start and of the bots' new databases in the rooms, from the game's own map
        // of per-user databases (PerUserDatabase.databases, key "path@credential"), by reflection: no IL. Compared only, never
        // written to a log.
        private static readonly object ownerGate = new object();
        private static readonly Dictionary<string, bool> playerCredentials = new Dictionary<string, bool>(StringComparer.Ordinal);   // under ownerGate
        private static readonly Dictionary<string, bool> botCredentials = new Dictionary<string, bool>(StringComparer.Ordinal);      // under ownerGate
        private static readonly List<WeakReference> roomDatabases = new List<WeakReference>();   // the room's thread: its new per-user databases
        internal const int RoomDatabaseLimit = 64;          // per room (7 bots make about 21)
        private const int OwnerCredentialLimit = 256;       // per set
        private static volatile Tuple<Type, FieldInfo> perUserMap;   // the database type it was found for, and the field (null: none)

        /// <summary>
        /// The game's key of a per-user database ("Design/MCVS_Meta.xlsx@&lt;credential&gt;"), found by reference in
        /// <c>PerUserDatabase.databases</c> of the database's own assembly and namespace; null when there is no such map or the database is not in
        /// it. Never throws.
        /// </summary>
        internal static string PerUserKeyOf(object database)
        {
            try
            {
                IDictionary map = PerUserMap(database);
                if (map == null) return null;
                foreach (DictionaryEntry entry in map)
                {
                    if (ReferenceEquals(entry.Value, database)) return entry.Key as string;
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static IDictionary PerUserMap(object database)
        {
            if (database == null) return null;
            Type type = database.GetType();
            Tuple<Type, FieldInfo> cached = perUserMap;
            if (cached == null || !ReferenceEquals(cached.Item1, type))
            {
                // The game's PerUserDatabase is in its Database's namespace (Gameloft.Engine); a stand-in's in its own.
                Type perUser = type.Assembly.GetType((type.Namespace == null ? "" : type.Namespace + ".") + "PerUserDatabase");
                cached = Tuple.Create(type, perUser == null ? null : perUser.GetField("databases", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public));
                perUserMap = cached;
            }
            return cached.Item2 == null ? null : cached.Item2.GetValue(null) as IDictionary;
        }

        /// <summary>The credential part of a key: after its first '@' (the game takes the path as the part before it).</summary>
        private static string CredentialOfKey(string key)
        {
            if (key == null) return null;
            int at = key.IndexOf('@');
            return at < 0 || at == key.Length - 1 ? null : key.Substring(at + 1);
        }

        /// <summary>Before the first bot room: the credential of a database of the player's (the start's lines say so).</summary>
        private static void NotePlayerCredential(object database)
        {
            string credential = CredentialOfKey(PerUserKeyOf(database));
            if (credential == null) return;
            lock (ownerGate)
            {
                if (playerCredentials.Count < OwnerCredentialLimit) playerCredentials[credential] = true;
            }
        }

        /// <summary>At a room's end (its thread): the credentials of the room's new per-user databases, the bots'. Never throws.</summary>
        private static void NoteBotCredentials()
        {
            if (roomDatabases.Count == 0) return;
            try
            {
                var live = new List<object>(roomDatabases.Count);
                foreach (WeakReference reference in roomDatabases)
                {
                    object target = reference.Target;
                    if (target != null) live.Add(target);
                }
                if (live.Count == 0) return;
                IDictionary map = PerUserMap(live[0]);
                if (map == null) return;
                var found = new List<string>();
                foreach (DictionaryEntry entry in map)
                {
                    foreach (object database in live)
                    {
                        if (!ReferenceEquals(entry.Value, database)) continue;
                        string credential = CredentialOfKey(entry.Key as string);
                        if (credential != null) found.Add(credential);
                        break;
                    }
                }
                lock (ownerGate)
                {
                    foreach (string credential in found)
                    {
                        if (botCredentials.Count >= OwnerCredentialLimit) break;
                        botCredentials[credential] = true;
                    }
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                roomDatabases.Clear();
            }
        }

        /// <summary>
        /// After a bot room, whose a new database outside a room is: "the player's (the credential of the player's databases at the
        /// start)", "a bot's (the credential of a bot's database in a bot room)", or "whose is not known" (no key, or a credential
        /// seen in neither).
        /// </summary>
        internal static string OwnerAfterRooms(object database)
        {
            string credential = CredentialOfKey(PerUserKeyOf(database));
            if (credential == null) return "whose is not known";
            lock (ownerGate)
            {
                if (playerCredentials.ContainsKey(credential)) return "the player's (the credential of the player's databases at the start)";
                if (botCredentials.ContainsKey(credential)) return "a bot's (the credential of a bot's database in a bot room)";
            }
            return "whose is not known (its credential is neither the player's at the start nor a bot's in a room)";
        }

        /// <summary>"MCVS_Meta" for "Design/MCVS_Meta.xlsx" (the database's kind on the room line); "?" without a file.</summary>
        internal static string KindOf(string file)
        {
            if (string.IsNullOrEmpty(file)) return "?";
            int slash = Math.Max(file.LastIndexOf('/'), file.LastIndexOf('\\'));
            string name = slash >= 0 ? file.Substring(slash + 1) : file;
            int dot = name.LastIndexOf('.');
            return dot > 0 ? name.Substring(0, dot) : name;
        }

        /// <summary>One database's CRM fingerprint (<see cref="CrmFingerprint"/>).</summary>
        internal struct CrmPrint
        {
            public ulong Hash;
            public int CrmTables, Tables, Missing;
            public long Rows, Cells;
            public bool Capped;

            /// <summary>The 8 hex digits the lines print (the 64-bit hash folded).</summary>
            public string Text { get { return ((uint)(Hash ^ (Hash >> 32))).ToString("x8", CultureInfo.InvariantCulture); } }

            /// <summary>
            /// Build 41 (the tester's build-40 report, 6.4: 18 of 29 matches were of databases without CRM cells): no table named by a
            /// final changer, so only the table count went into the hash; the same value in both modes proves nothing about content.
            /// </summary>
            public bool TableCountOnly { get { return CrmTables == 0; } }

            public string Describe()
            {
                // Build 40 review: plurals ("1 named table missing"). Build 41: a database without CRM cells says it has nothing to compare.
                return CrmTables == 0
                    ? "table count only (no CRM cells: " + CountOf(Tables, "table") + "), nothing to compare"
                    : CountOf(CrmTables, "CRM table") + " of " + Tables.ToString(CultureInfo.InvariantCulture) + ", " +
                      CountOf(Rows, "row") + ", " + CountOf(Cells, "cell") + " hashed" +
                      (Missing > 0 ? ", " + CountOf(Missing, "named table") + " missing" : "") +
                      (Capped ? " (capped at " + CrmFingerprintCellLimit.ToString(CultureInfo.InvariantCulture) + " cells)" : "");
            }
        }

        private const ulong PrintPrime = 0x100000001b3UL, PrintBasis = 0xcbf29ce484222325UL;

        /// <summary>
        /// One value into the hash. Build 40 review: a multiply carries information only upward, so a bare xor-multiply kept a
        /// difference in bit 63 in bit 63 for ever and two of them cancelled (two doubles' signs flipped gave the same hash); the
        /// shift after the multiply brings the high half down, so the next multiply spreads it again.
        /// </summary>
        private static ulong Mix(ulong h, ulong v)
        {
            h = (h ^ v) * PrintPrime;
            return h ^ (h >> 32);
        }

        private static ulong MixText(ulong h, string s)
        {
            if (s == null) return Mix(h, 0xfeUL);
            h = Mix(h, (ulong)s.Length + 0x100UL);
            for (int i = 0; i < s.Length; i++) h = Mix(h, s[i]);
            return h;
        }

        /// <summary>A cell: its kind and value, the same bits for the same value whatever the run (no string.GetHashCode).</summary>
        private static ulong MixCell(ulong h, object cell)
        {
            if (cell == null) return Mix(h, 0xf0UL);
            string s = cell as string;
            if (s != null) return MixText(Mix(h, 0xf1UL), s);
            if (cell is long) return Mix(Mix(h, 0xf2UL), (ulong)(long)cell);
            if (cell is double) return Mix(Mix(h, 0xf3UL), (ulong)BitConverter.DoubleToInt64Bits((double)cell));
            if (cell is int) return Mix(Mix(h, 0xf4UL), (ulong)(long)(int)cell);
            if (cell is bool) return Mix(h, (bool)cell ? 0xf5UL : 0xf6UL);
            if (cell is float) return Mix(Mix(h, 0xf7UL), (ulong)BitConverter.DoubleToInt64Bits((float)cell));
            // Anything else (decimal, a date, a JSON array cell): its type and invariant text.
            return MixText(MixText(Mix(h, 0xf8UL), cell.GetType().FullName), Convert.ToString(cell, CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Build 40: a deterministic hash of <paramref name="database"/>'s CRM tables, the ones its final <c>Changer</c> names
        /// (where the batch and the index do their work): per table, in the changer's order (each name once), its name, its
        /// field names, its row count and every cell in order (kind and value); then the database's table count. Tables the changer
        /// does not name are the file's rows in both modes (every reload of the game restores the file first; the batch applies
        /// no intermediate changer) and are not hashed, to keep the cost down; a database without CRM cells hashes its table count.
        /// The same final rows give the same hash, with the batch and the index on or off. At most
        /// <see cref="CrmFingerprintCellLimit"/> cells (then names, row counts and row lengths only). Reflection: the database's Tables and
        /// Changer, each named table's Fields and Rows (cached FieldInfos), no allocation per cell. Throws on a foreign object.
        /// </summary>
        internal static CrmPrint CrmFingerprint(object database)
        {
            var print = new CrmPrint();
            ulong h = PrintBasis;
            IDictionary tables = Get(database, "Tables") as IDictionary;
            print.Tables = tables == null ? 0 : tables.Count;
            object changer = Get(database, "Changer");
            IList changers = changer == null ? null : Get(changer, "TableChangers") as IList;
            if (changers != null && tables != null)
            {
                // A Dictionary, not a HashSet: the game's trimmed System.Core is not relied on here.
                var seen = new Dictionary<string, bool>(StringComparer.Ordinal);
                foreach (object tc in changers)
                {
                    string name = tc == null ? null : Get(tc, "TableName") as string;
                    if (name == null || seen.ContainsKey(name)) continue;
                    seen[name] = true;
                    print.CrmTables++;
                    h = MixText(h, name);
                    object table = tables.Contains(name) ? tables[name] : null;
                    if (table == null)
                    {
                        print.Missing++;
                        h = Mix(h, 0xe0UL);
                        continue;
                    }
                    string[] fields = GetField(table, "Fields") as string[];
                    object[][] rows = GetField(table, "Rows") as object[][];
                    h = Mix(h, fields == null ? 0xe1UL : (ulong)fields.Length);
                    if (fields != null)
                    {
                        foreach (string f in fields) h = MixText(h, f);
                    }
                    if (rows == null)
                    {
                        h = Mix(h, 0xe2UL);
                        continue;
                    }
                    h = Mix(h, (ulong)rows.Length + 0x10000UL);
                    print.Rows += rows.Length;
                    foreach (object[] row in rows)
                    {
                        if (row == null)
                        {
                            h = Mix(h, 0xe3UL);
                            continue;
                        }
                        h = Mix(h, (ulong)row.Length + 0x20000UL);
                        // Build 40 review: past the limit no cell is hashed any more (shorter later rows neither): names, row counts
                        // and row lengths only, as the docs say.
                        if (print.Capped || print.Cells + row.Length > CrmFingerprintCellLimit)
                        {
                            print.Capped = true;
                            continue;
                        }
                        print.Cells += row.Length;
                        for (int c = 0; c < row.Length; c++) h = MixCell(h, row[c]);
                    }
                }
            }
            h = Mix(h, (ulong)print.Tables + 0x30000UL);
            print.Hash = h;
            return print;
        }

        /// <summary>
        /// The patched <c>Database.OnTableLoaded</c>: right before its <c>ApplyCRMTableChanges(Changer)</c> (a full CRM apply). Build 41:
        /// first the counters and the GC counts for this apply's record (<see cref="ApplyRecord"/>), then the timer starts, so the
        /// timed bracket holds only the game's apply, as before.
        /// </summary>
        public static void CrmApplyBegin()
        {
            try
            {
                applyCells0 = Interlocked.Read(ref crmCells);
                applyRows0 = Interlocked.Read(ref crmRowsWalked);
                applyIndexed0 = Interlocked.Read(ref crmIndexLookups);
                applyGen0 = GC.CollectionCount(0);
                applyGen1 = GcGenerations >= 1 ? GC.CollectionCount(1) : 0;
                applyGen2 = GcGenerations >= 2 ? GC.CollectionCount(2) : 0;
                applyDumps0 = Volatile.Read(ref dumpsStarted);
                applyDumpRunning0 = Volatile.Read(ref dumpsRunning) > 0;
            }
            catch (Exception)
            {
            }
            applyStarted = Stopwatch.GetTimestamp();
        }

        /// <summary>
        /// The patched <c>Database.OnTableLoaded</c>: right after its <c>ApplyCRMTableChanges(Changer)</c> (an apply that threw is not
        /// counted). Build 41: the timer stops first; then the apply's record (<see cref="NoteApply"/>).
        /// </summary>
        public static void CrmApplyEnd()
        {
            long now = Stopwatch.GetTimestamp();
            long started = applyStarted;
            applyStarted = 0;
            if (started == 0) return;
            try
            {
                long ticks = now - started;
                // Build 39 review: the index of the last table apply keeps no table alive after the full apply (a bot's database can
                // be dropped); the maps keep only their keys until their column slot is built again.
                ixRows = null;
                ixFields = null;
                Interlocked.Increment(ref crmApplies);
                Interlocked.Add(ref crmApplyTicks, ticks);
                MaxLong(ref crmApplyMaxTicks, ticks);
                bool room = InRoomThread();
                if (room)
                {
                    roomApplies++;
                    roomApplyTicks += ticks;
                }
                NoteApply(now, ticks, room);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 41: an apply that just ended: its record goes to the room's, the status window's and the start's longest when it is
        /// longer (a record is made only then), and an apply of <see cref="SlowApplyMs"/> or more gets a line (at most
        /// <see cref="SlowApplyLineLimit"/> per start, then one line says so). The thread's context is used up. Build 41 review: past
        /// the limit, an apply that is the start's new longest still gets a line (the 96 ms apply after L2's room came after 25 applies
        /// of about 15-21 ms); inside a room the lines wait for the room's end (<see cref="FinishRoom"/>), so their cost is not in the
        /// room's times.
        /// </summary>
        private static void NoteApply(long now, long ticks, bool room)
        {
            int gen0 = GC.CollectionCount(0) - applyGen0;
            int gen1 = GcGenerations >= 1 ? GC.CollectionCount(1) - applyGen1 : 0;
            int gen2 = GcGenerations >= 2 ? GC.CollectionCount(2) - applyGen2 : 0;
            long cells = Interlocked.Read(ref crmCells) - applyCells0;
            long rows = Interlocked.Read(ref crmRowsWalked) - applyRows0;
            long indexed = Interlocked.Read(ref crmIndexLookups) - applyIndexed0;
            bool dump = applyDumpRunning0 || Volatile.Read(ref dumpsRunning) > 0 || Volatile.Read(ref dumpsStarted) != applyDumps0;
            string file = ctxFile, before = ctxEvent;
            long beforeEnd = ctxEventEnd, previousEnd = lastApplyEnd, printEnd = lastPrintEnd;
            ctxFile = null;
            ctxEvent = AfterApply;
            ctxEventEnd = now;
            lastApplyEnd = now;
            ApplyRecord record = null;
            if (room && (roomLongest == null || ticks > roomLongest.Ticks))
            {
                record = MakeApplyRecord(ticks, cells, rows, indexed, gen0, gen1, gen2, file, true, dump);
                roomLongest = record;
            }
            bool startRecord = false;
            lock (applyGate)
            {
                windowApplies++;
                if (windowLongest == null || ticks > windowLongest.Ticks)
                    windowLongest = record ?? (record = MakeApplyRecord(ticks, cells, rows, indexed, gen0, gen1, gen2, file, room, dump));
                if (startLongest == null || ticks > startLongest.Ticks)
                {
                    startLongest = record ?? (record = MakeApplyRecord(ticks, cells, rows, indexed, gen0, gen1, gen2, file, room, dump));
                    startRecord = true;
                }
            }
            if (ticks * 1000.0 / Stopwatch.Frequency < SlowApplyMs) return;
            Interlocked.Increment(ref slowApplies);
            int n = Interlocked.Increment(ref slowApplyLines);
            bool past = n > SlowApplyLineLimit;
            if (n == SlowApplyLineLimit + 1) WriteSlowApply(room, new SlowApply());   // the limit's one line
            if (past && !startRecord) return;
            if (record == null) record = MakeApplyRecord(ticks, cells, rows, indexed, gen0, gen1, gen2, file, room, dump);
            WriteSlowApply(room, new SlowApply
            {
                Record = record, N = past ? 0 : n, Before = before, BeforeGap = before == null ? 0 : now - ticks - beforeEnd,
                PreviousGap = previousEnd == 0 ? -1 : now - ticks - previousEnd, PrintGap = printEnd == 0 ? -1 : now - ticks - printEnd,
            });
        }

        /// <summary>Build 41 review: a slow-apply line waiting for its room's end (<see cref="Record"/> null: the limit's one line).</summary>
        internal sealed class SlowApply
        {
            public ApplyRecord Record;
            public int N;   // its number among the start's lines; 0: past the limit, the start's longest so far
            public string Before;
            public long BeforeGap, PreviousGap, PrintGap;
        }

        // The room's thread: its slow-apply lines, written after the room's line (at most this many; more are written at once).
        private static readonly List<SlowApply> roomSlowApplies = new List<SlowApply>();
        internal const int RoomSlowApplyLimit = 2 * SlowApplyLineLimit;

        private static void WriteSlowApply(bool room, SlowApply entry)
        {
            if (room && roomSlowApplies.Count < RoomSlowApplyLimit)
            {
                roomSlowApplies.Add(entry);
                return;
            }
            Info(SlowApplyText(entry, false));
        }

        private static string SlowApplyText(SlowApply entry, bool afterRoom)
        {
            if (entry.Record == null)
            {
                return "crm tables: more than " + SlowApplyLineLimit.ToString(CultureInfo.InvariantCulture) + " full CRM applies of " +
                       SlowApplyMs.ToString("0", CultureInfo.InvariantCulture) + " ms or more this start: no more lines but for a new longest of the start " +
                       "(the status line's 'crm applies' part has their count and the longest)";
            }
            string line = SlowApplyLine(entry.Record, entry.N, entry.Before, entry.BeforeGap, entry.PreviousGap, entry.PrintGap, RoomThreadLabel());
            return afterRoom ? line + "; written after the room's line (its time is not in the room's)" : line;
        }

        /// <summary>Build 41 review: the room's slow-apply lines, after its line (the room's thread, at its end).</summary>
        private static void FlushRoomSlowApplies()
        {
            if (roomSlowApplies.Count == 0) return;
            try
            {
                foreach (SlowApply entry in roomSlowApplies) Info(SlowApplyText(entry, true));
            }
            finally
            {
                roomSlowApplies.Clear();
            }
        }

        private static ApplyRecord MakeApplyRecord(long ticks, long cells, long rows, long indexed, int gen0, int gen1, int gen2, string file, bool room, bool dump)
        {
            var r = new ApplyRecord { Ticks = ticks, Cells = cells, Rows = rows, Indexed = indexed, Gen0 = gen0, Gen1 = gen1, Gen2 = gen2, File = file, Dump = dump };
            if (room)
            {
                r.InRoom = roomBotDepth > 0 ? "bot " + roomBots.ToString(CultureInfo.InvariantCulture) : "outside the bots";
                r.Where = "CloseRoom " + roomNumber.ToString(CultureInfo.InvariantCulture) + ", " + r.InRoom;
            }
            else if (roomActive)
            {
                // Build 41 review: a room runs on another thread meanwhile.
                r.Where = "outside a bot room, on another thread while CloseRoom " + roomNumber.ToString(CultureInfo.InvariantCulture) + " runs";
            }
            else
            {
                int rooms = SpawnRoomsFinished;
                r.Where = rooms == 0 ? "outside a bot room, before the first one: at the start" : "outside a bot room, after " + CountOf(rooms, "bot room");
            }
            return r;
        }

        /// <summary>
        /// Build 41: "crm tables: a full CRM apply took 35.0 ms (20 ms or more, line 1 of at most 8 per start): Design/MCVS_Meta.xlsx,
        /// CloseRoom 1, bot 1, on thread …; 1594 cells, …; right before it: …, which ended 0.1 ms before it; the previous full apply on
        /// this thread ended 59.0 ms before it; the last CRM fingerprint on this thread ended 12.0 ms before it (…)". The gaps are in
        /// Stopwatch ticks to the apply's begin; -1: none on this thread yet.
        /// </summary>
        internal static string SlowApplyLine(ApplyRecord r, int n, string before, long beforeGap, long previousGap, long printGap, string thread)
        {
            // Build 41 review: n 0 is a line past the limit, written because the apply is the start's longest so far.
            return "crm tables: a full CRM apply took " + Ms(r.Ticks) + " (" + SlowApplyMs.ToString("0", CultureInfo.InvariantCulture) + " ms or more, " +
                   (n > 0 ? "line " + n.ToString(CultureInfo.InvariantCulture) + " of at most " + SlowApplyLineLimit.ToString(CultureInfo.InvariantCulture) + " per start"
                          : "past the " + SlowApplyLineLimit.ToString(CultureInfo.InvariantCulture) + " lines per start: the start's longest so far") + "): " +
                   (r.File ?? "a database not known") + ", " + r.Where + ", on thread " + thread + "; " + r.Detail() + "; right before it: " +
                   (before == null ? "no CRM work on this thread yet" : before + ", which ended " + Ms(beforeGap) + " before it") + "; " +
                   (previousGap < 0 ? "no earlier full apply on this thread" : "the previous full apply on this thread ended " + Ms(previousGap) + " before it") + "; " +
                   (printGap < 0 ? "no CRM fingerprint on this thread yet" : "the last CRM fingerprint on this thread ended " + Ms(printGap) + " before it") +
                   " (" + CrmBatchKey + " " + (crmBatchOn ? "true" : "false") + ", " + CrmIndexedKey + " " + (crmIndexedOn ? "true" : "false") + ")";
        }

        /// <summary>Build 41: a database's <c>File</c>, null when it has none or on any failure.</summary>
        private static string FileOf(object database)
        {
            try
            {
                return Get(database, "File") as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Build 41: this thread's next full apply is for <paramref name="file"/>'s database, right after <paramref name="what"/>.</summary>
        private static void NoteCrmContext(string file, string what)
        {
            ctxFile = file;
            ctxEvent = what;
            ctxEventEnd = Stopwatch.GetTimestamp();
        }

        /// <summary>
        /// Build 41 review (the host, around each thread dump capture: the tester's build-40 L2 had Mono's dump catch the game thread
        /// inside a full apply): a capture begins; the apply records of applies it overlaps say so. Pair with <see cref="ThreadDumpEnds"/>.
        /// </summary>
        public static void ThreadDumpBegins()
        {
            Interlocked.Increment(ref dumpsStarted);
            Interlocked.Increment(ref dumpsRunning);
        }

        /// <summary>Build 41 review: the capture <see cref="ThreadDumpBegins"/> announced ended.</summary>
        public static void ThreadDumpEnds()
        {
            Interlocked.Decrement(ref dumpsRunning);
        }

        /// <summary>The patched <c>Table.ApplyCRMTableChanges</c>: its first instruction (a table apply begins; the index maps of this thread start empty).</summary>
        public static void CrmTableApplyBegin()
        {
            ixRows = null;
            ixFields = null;
            Interlocked.Increment(ref crmTableApplies);
        }

        /// <summary>
        /// Called by the patched <c>Table.ApplyCRMTableChanges</c> for every cell, in place of the game's
        /// <c>GetRowByFieldValue&lt;string&gt;(IndexField, CellRefValue)</c>, with the table's <c>Fields</c> and <c>Rows</c> and the
        /// column the apply then writes into (<paramref name="writeColumn"/>). Returns the index of the row the game's scan finds
        /// (the FIRST row whose index cell, converted as the game's <c>TryConvert&lt;string&gt;</c> does it (<c>Convert.ChangeType(cell,
        /// typeof(string), InvariantCulture)</c>), equals the value ordinally), -1 for none (the field is not in the table, or no
        /// row matches), or -2: run the game's scan (the switch off, the first lookup of a column in this apply (one scan is
        /// cheaper than a map), a column the apply has written into (its keys may have changed), a row that is null or too short or a
        /// key that converts to null (the game's scan would throw when it reaches it), or any failure). Every write of the game's
        /// apply goes into the row this returned, at <paramref name="writeColumn"/>, so marking that column after each lookup keeps
        /// every map equal to what a scan would see. No reflection; a map per column, reused (cleared) between applies on a thread.
        /// Never throws.
        /// </summary>
        public static int CrmRowFor(string[] fields, object[][] rows, string field, string value, int writeColumn)
        {
            try
            {
                Interlocked.Increment(ref crmCells);
                bool room = InRoomThread();
                if (room) roomCells++;
                if (!crmIndexedOn || fields == null || rows == null || value == null) return -2;
                // Table.GetFieldIndex: Array.FindIndex(Fields, X => X == field).
                int column = -1;
                for (int i = 0; i < fields.Length; i++)
                {
                    if (string.Equals(fields[i], field))
                    {
                        column = i;
                        break;
                    }
                }
                if (column < 0) return -1;
                if (!ReferenceEquals(ixRows, rows) || !ReferenceEquals(ixFields, fields))
                {
                    ixRows = rows;
                    ixFields = fields;
                    if (ixState == null || ixState.Length < fields.Length)
                    {
                        ixState = new byte[Math.Max(fields.Length, 16)];
                        var maps = new Dictionary<string, int>[ixState.Length];
                        var sizes = new int[ixState.Length];
                        if (ixMaps != null) Array.Copy(ixMaps, maps, Math.Min(ixMaps.Length, maps.Length));
                        if (ixMapRows != null) Array.Copy(ixMapRows, sizes, Math.Min(ixMapRows.Length, sizes.Length));
                        ixMaps = maps;
                        ixMapRows = sizes;
                    }
                    else
                    {
                        Array.Clear(ixState, 0, ixState.Length);
                    }
                }
                int result;
                switch (ixState[column])
                {
                    case ColumnMapped:
                        if (!ixMaps[column].TryGetValue(value, out result)) result = -1;
                        Interlocked.Increment(ref crmIndexLookups);
                        if (room) roomIndexLookups++;
                        break;
                    case ColumnSeen:
                        if (BuildIndex(rows, column, room))
                        {
                            ixState[column] = ColumnMapped;
                            if (!ixMaps[column].TryGetValue(value, out result)) result = -1;
                            Interlocked.Increment(ref crmIndexLookups);
                            if (room) roomIndexLookups++;
                        }
                        else
                        {
                            ixState[column] = ColumnScan;
                            result = -2;
                        }
                        break;
                    case ColumnNone:
                        ixState[column] = ColumnSeen;
                        result = -2;
                        break;
                    default:
                        result = -2;
                        break;
                }
                if (writeColumn >= 0 && writeColumn < ixState.Length) ixState[writeColumn] = ColumnScan;
                if (result >= rows.Length) return -2;
                return result;
            }
            catch (Exception)
            {
                ixRows = null;
                ixFields = null;
                return -2;
            }
        }

        /// <summary>The first row per key of <paramref name="column"/> (the game's comparison), or false when a scan could throw.</summary>
        private static bool BuildIndex(object[][] rows, int column, bool room)
        {
            Dictionary<string, int> map = ixMaps[column];
            // Build 39 review: a map sized for a much larger table is dropped (Clear costs its whole capacity at every rebuild).
            if (map != null && ixMapRows[column] > MapShrinkRows && ixMapRows[column] > 4 * rows.Length) map = null;
            if (map == null)
            {
                ixMaps[column] = map = new Dictionary<string, int>(rows.Length, StringComparer.Ordinal);
                ixMapRows[column] = rows.Length;
            }
            else
            {
                map.Clear();
                if (rows.Length > ixMapRows[column]) ixMapRows[column] = rows.Length;
            }
            Interlocked.Add(ref crmRowsWalked, rows.Length);
            if (room) roomRowsWalked += rows.Length;
            for (int r = 0; r < rows.Length; r++)
            {
                object[] row = rows[r];
                if (row == null || column >= row.Length) return false;
                string key;
                try
                {
                    // Database.TryConvert(typeof(string), value, ref converted) for a string target: Convert.ChangeType, false on any exception.
                    key = (string)Convert.ChangeType(row[column], typeof(string), CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    continue;
                }
                if (key == null) return false;   // EqualsAfterConvert: converted.Equals(b) on null throws in the game's scan
                if (!map.ContainsKey(key)) map.Add(key, r);
            }
            Interlocked.Increment(ref crmIndexBuilds);
            return true;
        }

        /// <summary>
        /// Called by the patched <c>Table.ApplyCRMTableChanges</c> after a lookup the game's scan answered (<see cref="CrmRowFor"/>
        /// returned -2): counts the rows that scan walked (up to the row it found, or all of them). Never throws.
        /// </summary>
        public static void CrmRowScanned(object[][] rows, object[] row)
        {
            try
            {
                if (rows == null) return;
                // Build 39 review: a plain reference loop (Array.IndexOf<T> calls Equals per row); it still walks the rows up to the
                // found one again, a small cost inside the timed apply on the scan side (see STATUS, build 39 review fixes).
                int walked = rows.Length;
                if (row != null)
                {
                    for (int i = 0; i < rows.Length; i++)
                    {
                        if (ReferenceEquals(rows[i], row))
                        {
                            walked = i + 1;
                            break;
                        }
                    }
                }
                Interlocked.Add(ref crmRowsWalked, walked);
                if (InRoomThread()) roomRowsWalked += walked;
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Tests (build 39 review): whether this thread's index still holds a table's arrays.</summary>
        internal static bool CrmIndexHoldsTable { get { return ixRows != null || ixFields != null; } }

        /// <summary>Tests (build 39 review): the most rows the map of <paramref name="column"/> has held on this thread (0: none).</summary>
        internal static int CrmIndexMapRows(int column)
        {
            int[] sizes = ixMapRows;
            return sizes == null || column >= sizes.Length ? 0 : sizes[column];
        }

        /// <summary>
        /// "; crm applies: ..." for the status line. Build 41: after the index maps, the start's longest apply with its record, the
        /// status window's applies and its longest ("since the last status line"; a status line (<paramref name="statusLine"/>) starts
        /// the next window), and how many took <see cref="SlowApplyMs"/> or more.
        /// </summary>
        private static string DescribeCrmApplies(bool statusLine)
        {
            int applies = Interlocked.CompareExchange(ref crmApplies, 0, 0);
            string refusal = crmLastRefusal;
            ApplyRecord longest, windowRecord;
            int window;
            lock (applyGate)
            {
                longest = startLongest;
                windowRecord = windowLongest;
                window = windowApplies;
                if (statusLine)
                {
                    windowLongest = null;
                    windowApplies = 0;
                }
            }
            return "; crm applies: " + applies.ToString(CultureInfo.InvariantCulture) + " full (" + Ms(Interlocked.Read(ref crmApplyTicks)) + ", longest " +
                   Ms(Interlocked.Read(ref crmApplyMaxTicks)) + "), " + Interlocked.Read(ref crmCells).ToString(CultureInfo.InvariantCulture) + " cells looked up, " +
                   Interlocked.Read(ref crmRowsWalked).ToString(CultureInfo.InvariantCulture) + " rows walked, " +
                   Interlocked.Read(ref crmIndexLookups).ToString(CultureInfo.InvariantCulture) + " cells by index (" +
                   Interlocked.Read(ref crmIndexBuilds).ToString(CultureInfo.InvariantCulture) + " index maps)" +
                   (longest == null ? "" : "; the longest apply " + ApplyRecordText(longest)) + "; since the last status line: " +
                   // Build 41 review: the window's longest that is the start's is not written twice (status lines are long already).
                   (window == 0 || windowRecord == null ? "no full apply"
                    : CountOf(window, "full apply", "full applies") + (ReferenceEquals(windowRecord, longest) ? ", the longest is the start's"
                                                                                                              : ", the longest " + ApplyRecordText(windowRecord))) +
                   // Build 41 review: the count is the start's, not the window's.
                   "; this start: " + Interlocked.CompareExchange(ref slowApplies, 0, 0).ToString(CultureInfo.InvariantCulture) + " of " +
                   SlowApplyMs.ToString("0", CultureInfo.InvariantCulture) + " ms or more; changer sets applied " +
                   Interlocked.CompareExchange(ref crmSets, 0, 0).ToString(CultureInfo.InvariantCulture) + "; new per-user databases " +
                   Interlocked.CompareExchange(ref crmNewDatabases, 0, 0).ToString(CultureInfo.InvariantCulture) + ", batches " + BatchCounts(refusal) + "; " + CrmBatchKey + " " + (crmBatchOn ? "true" : "false") + ", " +
                   CrmIndexedKey + " " + (crmIndexedOn ? "true" : "false");
        }

        /// <summary>
        /// The status line's batch counts: "3 (84 changer sets stored by the batch, 0 ended early), not batched 1 (the last: …)"; build 41
        /// (the tester's build-40 report, 6.6): "0 (batching off)" with the switch off and nothing counted.
        /// </summary>
        private static string BatchCounts(string refusal)
        {
            int batches = Interlocked.CompareExchange(ref crmBatches, 0, 0);
            int refused = Interlocked.CompareExchange(ref crmBatchRefused, 0, 0);
            if (!crmBatchOn && batches == 0 && refused == 0) return "0 (batching off)";
            return batches.ToString(CultureInfo.InvariantCulture) + " (" +
                   Interlocked.CompareExchange(ref crmBatchDeferred, 0, 0).ToString(CultureInfo.InvariantCulture) + " changer sets stored by the batch, " +
                   Interlocked.CompareExchange(ref crmBatchStopped, 0, 0).ToString(CultureInfo.InvariantCulture) + " ended early), not batched " +
                   refused.ToString(CultureInfo.InvariantCulture) + (refusal == null ? "" : " (the last: " + refusal + ")");
        }

        /// <summary>Build 41: "35.0 ms (MCVS_Meta, CloseRoom 1, bot 1; 1594 cells, …; GC gen0 +1, gen1 +1 during it)".</summary>
        private static string ApplyRecordText(ApplyRecord r)
        {
            return Ms(r.Ticks) + " (" + r.Kind + ", " + r.Where + "; " + r.Detail() + ")";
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
        // Build 39 (the device report's item 5, shadow mode only): GS World candidates of a match-end reuse, under repeatGate.
        private static int reuseCandidates, reuseWould, reuseRight, reuseWrong, reuseNot, reuseNotSame, reuseLines;
        private static long reuseRightTicks;

        /// <summary>Build 39: the match-end reuse guard's longest gap from the previous save's text to this save's FromObject.</summary>
        public const double ReuseGapMs = 1000;

        /// <summary>Build 39: at most this many "profile: match-end reuse (shadow ...)" lines per process.</summary>
        public const int ReuseLineLimit = 40;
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
                ShadowReuse(world, stale, now - fromObject - toJson - previousStamp, fromObject + toJson, same, previous, current);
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
                      RepeatAnchor + "): a skip of this FromObject would have kept the same text"
                    : "its new gameProfile text is not the same as the previous save's (" + Chars(current.Length) + ", the previous " + Chars(previous.Length) +
                      ", first difference at char " + FirstDifference(previous, current).ToString(CultureInfo.InvariantCulture) + cost + "; " +
                      Ms(now - previousStamp) + RepeatAnchor + "): a skip of this FromObject would have lost a change";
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

        /// <summary>
        /// Build 39 (the device report's item 5: shadow mode only, nothing is skipped and no answer changes). For a new gameProfile text
        /// of the GS World that follows an earlier one of the same section: would a guard keyed on STATE (not on which save came first:
        /// the tester's log had the CloseConnection save first in 4 of 6 match ends) have reused the earlier save's text instead of a
        /// new FromObject, and would that have been right? The guard says yes when the previous text was a change that is not the saved
        /// text yet (its POST not answered: the saved text is still the object it was compared with) and this save's FromObject began
        /// less than <see cref="ReuseGapMs"/> after the previous text's check. Right means the new text is the same characters (an
        /// ordinal compare of the two whole texts). One line per candidate (at most <see cref="ReuseLineLimit"/>), counts in the status.
        /// Not checked: a fingerprint of the player's state (XP, currencies, play time) before FromObject, which a real reuse would need.
        /// </summary>
        private static void ShadowReuse(string world, bool stale, long gapTicks, long savedTicks, bool same, string previous, string current)
        {
            if (!string.Equals(world, "GS", StringComparison.Ordinal)) return;
            double gapMs = gapTicks <= 0 ? 0 : gapTicks * 1000.0 / Stopwatch.Frequency;
            bool would = stale && gapMs < ReuseGapMs;
            int line;
            lock (repeatGate)
            {
                reuseCandidates++;
                if (would)
                {
                    reuseWould++;
                    if (same)
                    {
                        reuseRight++;
                        reuseRightTicks += savedTicks;
                    }
                    else reuseWrong++;
                }
                else
                {
                    reuseNot++;
                    if (same) reuseNotSame++;
                }
                line = ++reuseLines;
            }
            if (line > ReuseLineLimit) return;
            string guard = "GS World, the same section; the previous text " + (stale ? "was a change not saved yet (its POST not answered)" : "was already saved, or was no change") +
                           "; this FromObject began " + gapMs.ToString("0", CultureInfo.InvariantCulture) + " ms after the previous text, " +
                           (gapMs < ReuseGapMs ? "under " : "not under ") + ReuseGapMs.ToString("0", CultureInfo.InvariantCulture) + " ms";
            string compared = "compared: the whole new text with the previous save's, ordinally (" + Chars(current.Length) + " and " + Chars(previous.Length) + ")";
            string verdict = would
                ? same ? "the guard would reuse the previous text, and that would have been right: the texts are the same (" + Ms(savedTicks) + " of FromObject and ToString saved)"
                       : "the guard would reuse the previous text, and that would have been WRONG: the new text differs at char " +
                         FirstDifference(previous, current).ToString(CultureInfo.InvariantCulture) + " (a change would have been lost)"
                : "the guard would not reuse" + (same ? " (the texts are the same)" : " (the texts differ)");
            Info("profile: match-end reuse (shadow mode: nothing is skipped): " + verdict + "; guard: " + guard + "; " + compared);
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
                string shadow = reuseCandidates == 0 ? "" :
                    "; match-end reuse (shadow mode, nothing skipped): " + CountOf(reuseCandidates, "GS World candidate") + ", the guard would reuse " +
                    reuseWould.ToString(CultureInfo.InvariantCulture) + " (" + reuseRight.ToString(CultureInfo.InvariantCulture) + " right, " +
                    Ms(reuseRightTicks) + " saved; " + reuseWrong.ToString(CultureInfo.InvariantCulture) + " wrong), would not " +
                    reuseNot.ToString(CultureInfo.InvariantCulture) + " (" + reuseNotSame.ToString(CultureInfo.InvariantCulture) + " of them the same text)";
                return "; repeated saves: " + repeatNew.ToString(CultureInfo.InvariantCulture) + " new gameProfile text" + (repeatNew == 1 ? "" : "s") +
                       " after an earlier one of the same section: " + repeatSame.ToString(CultureInfo.InvariantCulture) + " the same as the previous (" +
                       Ms(repeatSameTicks) + " of FromObject and ToString), " + (repeatNew - repeatSame).ToString(CultureInfo.InvariantCulture) + " other; " +
                       repeatStale.ToString(CultureInfo.InvariantCulture) + " checked before the previous save's text was the saved one (then " +
                       repeatStaleSaved.ToString(CultureInfo.InvariantCulture) + " found it saved, " + repeatStaleOld.ToString(CultureInfo.InvariantCulture) +
                       " sent again)" + shadow;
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
        /// Build 40 (the tester's build-39 report, 6.6: the same two saves were "319.8 ms" apart on the save line and "261.4 ms" on the
        /// repeated-save line): each line names its time anchors. The save line measures from the previous save's FromObject end to
        /// this one's; the repeated-save line from the previous text check to this one (after FromObject and ToString).
        /// </summary>
        internal const string SaveAnchor = " after the previous one, from its FromObject's end to this one's";

        /// <summary>Build 40: the repeated-save line's anchors (see <see cref="SaveAnchor"/>).</summary>
        internal const string RepeatAnchor = " after the previous one's text check (from that check to this one's, after FromObject and ToString)";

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
                : Ms(now - previousStamp) + SaveAnchor + " (" + previous + ")";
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

        /// <summary>One status-line part: "data hooks: crm tables ...; json normalize ..." (not a status line: no window starts).</summary>
        public static string Describe()
        {
            return DescribeStatus(false);
        }

        /// <summary>
        /// One status-line part: "data hooks: crm tables ...; json normalize ...". Build 41: <paramref name="statusLine"/> true (a status
        /// line of the host) starts the next window of the parts that print one ("since the last status line"). Not an overload of
        /// <see cref="Describe()"/>: the real-engine tests find that one by name.
        /// </summary>
        public static string DescribeStatus(bool statusLine)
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
            return "data hooks: crm tables " + CountOf(crmSkipped, "reload") + " skipped (same cells), " +
                   crmChanged.ToString(CultureInfo.InvariantCulture) + " reloaded (other cells), compare total " +
                   Ms(Interlocked.Read(ref crmCompareTicks)) + "; database files " + filesParsed.ToString(CultureInfo.InvariantCulture) +
                   " parsed (" + Ms(Interlocked.Read(ref fileParseTicks)) + "), " + filesRestored.ToString(CultureInfo.InvariantCulture) +
                   " restored from memory (" + Ms(Interlocked.Read(ref fileRestoreTicks)) + "), " + CountOf(kept, "file") + " kept" + (forgotten > 0 ? " (" + forgotten.ToString(CultureInfo.InvariantCulture) + " forgotten: data changed)" : "") +
                   DescribeCrmApplies(statusLine) + DescribeCrmPrints() + "; json normalize " + misses.ToString(CultureInfo.InvariantCulture) +
                   " large ones computed (" + Ms(missTicks) + "), " + hits.ToString(CultureInfo.InvariantCulture) + " from the cache" +
                   DescribeNormalizeSections() + DescribeTemplates() + DescribeSaves() + DescribeAutoSaves() + DescribeFastSave() + DescribeRepeats() + DescribeBotSpawns() + DescribeLinesNotWritten();
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.4: line limits that cut lines silently): "; lines not written (their per-start limits
        /// reached): crm batch 5 (at most 20), …" for every limit of these hooks that left lines out, "" when none did.
        /// </summary>
        internal static string DescribeLinesNotWritten()
        {
            var sb = new System.Text.StringBuilder();
            NotWrittenPart(sb, "crm changer", crmLines, CrmLineLimit);
            NotWrittenPart(sb, "crm file", fileLines, FileLineLimit);
            NotWrittenPart(sb, "crm batch", crmBatchLines, CrmBatchLineLimit);
            NotWrittenPart(sb, "crm fingerprint", crmPrintLines, CrmFingerprintLineLimit);
            NotWrittenPart(sb, "template", templateLines, TemplateLineLimit);
            NotWrittenPart(sb, "profile", profileLines, ProfileLineLimit);
            NotWrittenPart(sb, "autosave", autoSaveLines, AutoSaveLineLimit);
            NotWrittenPart(sb, "fastsave", fastLines, FastSaveLineLimit);
            NotWrittenPart(sb, "save parameters", paramsLines, LogParametersLineLimit);
            NotWrittenPart(sb, "repeated save", repeatLines, RepeatSaveLineLimit);
            NotWrittenPart(sb, "match-end reuse", reuseLines, ReuseLineLimit);
            NotWrittenPart(sb, "slow bot", slowBotLines, SlowBotLineLimit);
            NotWrittenPart(sb, "bot room", botRoomLines, BotRoomLineLimit);
            return sb.Length == 0 ? "" : "; lines not written (their per-start limits reached): " + sb;
        }

        private static void NotWrittenPart(System.Text.StringBuilder sb, string what, int counted, int limit)
        {
            int dropped = counted - limit;
            if (dropped <= 0) return;
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(what).Append(' ').Append(dropped.ToString(CultureInfo.InvariantCulture)).Append(" (at most ")
              .Append(limit.ToString(CultureInfo.InvariantCulture)).Append(')');
        }

        /// <summary>"; templates: none read (no 'templates' patch)" or "; templates: 412 read (...)".</summary>
        private static string DescribeTemplates()
        {
            int reads = Interlocked.CompareExchange(ref templateReads, 0, 0);
            int converted = Interlocked.CompareExchange(ref fromObjects, 0, 0);
            if (reads == 0 && converted == 0 && Interlocked.CompareExchange(ref jsonTexts, 0, 0) == 0) return "; templates: none read yet (or no 'templates' patch)";
            return "; templates: " + reads.ToString(CultureInfo.InvariantCulture) + " read (" + Ms(Interlocked.Read(ref templateReadTicks)) +
                   ", longest " + Ms(Interlocked.Read(ref templateMaxReadTicks)) + "; " + CountOf(Interlocked.CompareExchange(ref templateLargeReads, 0, 0), "slow or large one", "slow or large ones") + ", " + Ms(Interlocked.Read(ref templateLargeReadTicks)) + "), " +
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
            crmBatchOn = crmIndexedOn = false;
            crmSets = crmNewDatabases = crmBatches = crmBatchRefused = crmBatchDeferred = crmBatchStopped = crmBatchLines = 0;
            crmApplies = crmTableApplies = 0;
            crmApplyTicks = crmApplyMaxTicks = crmCells = crmRowsWalked = crmIndexLookups = crmIndexBuilds = 0;
            crmLastRefusal = null;
            crmPrintBots = false;
            crmPrints = crmPrintsRoom = crmPrintsSkipped = crmPrintLines = crmPrintsCapped = crmPrintsPastLimit = 0;
            crmPrintTicks = crmPrintMaxTicks = crmPrintCells = 0;
            crmPrintsCountOnly = 0;
            lock (ownerGate)
            {
                playerCredentials.Clear();
                botCredentials.Clear();
            }
            roomDatabases.Clear();
            roomSlowApplies.Clear();
            applyStarted = 0;
            lock (applyGate)
            {
                startLongest = windowLongest = null;
                windowApplies = 0;
            }
            slowApplies = slowApplyLines = 0;
            ctxFile = ctxEvent = null;
            ctxEventEnd = lastApplyEnd = lastPrintEnd = 0;
            roomLongest = null;
            ixRows = null;
            ixFields = null;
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
                reuseCandidates = reuseWould = reuseRight = reuseWrong = reuseNot = reuseNotSame = reuseLines = 0;
                reuseRightTicks = 0;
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
            roomsFinished = 0;
            roomFinishedAt = 0;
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
        // Build 39: the room's CRM work (the room's thread only): changer sets (same cells kept, other cells reloaded), new per-user
        // databases, batches, full applies and their time, cells looked up, rows walked, cells found by index, lines not written.
        private static int roomCrmSets, roomCrmSame, roomCrmOther, roomNewDatabases, roomBatches, roomBatchDeferred, roomBatchRefused,
                           roomApplies, roomCrmLinesDropped;
        private static long roomApplyTicks, roomCells, roomRowsWalked, roomIndexLookups;
        // Build 41: the room's longest full apply (the room's thread only).
        private static ApplyRecord roomLongest;
        // Build 40: the room's CRM fingerprints (the room's thread only): per new per-user database its kind and fingerprint, and
        // their cost (only with the bots' fingerprints on: ConfigureCrmFingerprints).
        private static readonly List<string> roomPrintKinds = new List<string>(), roomPrintTexts = new List<string>();
        private static readonly List<bool> roomPrintCountOnly = new List<bool>();   // build 41: the database had no CRM cells
        private static long roomPrintTicks, roomPrintCells;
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
                bool isGenerated = g != null && g(number);
                if (g != null) generated = isGenerated ? "; generated bot profiles (patch 'botloadout')" : "; no generated bot profile in this room so far (the player's full profile per bot)";
                // Build 39: the template phase by the name the room's line gives it (the build-38 log's context said "GetProfileTemplate's
                // own work" for the generated profile).
                string phaseName = phase == PhaseTemplateCall
                    ? TemplatePhaseName(isGenerated, roomEntries[PhaseTemplateCall], roomEntries[PhaseTemplateRead], roomEntries[PhaseTemplateCopy])
                    : phase >= 0 && phase < PhaseCount ? PhaseNames[phase] : "?";
                return "inside CloseRoom " + number.ToString(CultureInfo.InvariantCulture) + "'s bot spawn (bot " + bots.ToString(CultureInfo.InvariantCulture) +
                       " so far, now in: " + phaseName + "; " + FastSpawnKey + " " + (fastSpawn ? "true" : "false") +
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
        /// Build 39: true while a room's bot spawns run (on any thread); for the watchdog's dump budget (at most one dump per start for
        /// a hitch inside a room). A volatile read, any thread.
        /// </summary>
        public static bool SpawnRoomActive { get { return roomActive; } }

        private static int roomsFinished;     // build 40: rooms whose line was started (FinishRoom), any thread reads it
        private static long roomFinishedAt;   // build 40: the last FinishRoom's Stopwatch timestamp

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.3): how many rooms ended so far and when the last one did (a Stopwatch timestamp);
        /// the hitch dump's line says whether the dump completed inside the room it began in. Any thread.
        /// </summary>
        public static int SpawnRoomsFinished { get { return Volatile.Read(ref roomsFinished); } }

        /// <summary>Build 40: the Stopwatch timestamp of the last room's end (0: none yet). Any thread.</summary>
        public static long SpawnRoomFinishedAt { get { return Interlocked.Read(ref roomFinishedAt); } }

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
            roomCrmSets = roomCrmSame = roomCrmOther = roomNewDatabases = roomBatches = roomBatchDeferred = roomBatchRefused = roomApplies = roomCrmLinesDropped = 0;
            roomApplyTicks = roomCells = roomRowsWalked = roomIndexLookups = 0;
            roomLongest = null;
            roomDatabases.Clear();
            roomSlowApplies.Clear();   // build 41 review: an earlier room's were written at its end (FinishRoom runs before a new room)
            roomPrintKinds.Clear();
            roomPrintTexts.Clear();
            roomPrintCountOnly.Clear();
            roomPrintTicks = roomPrintCells = 0;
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
            // Build 41: the room's new per-user databases' credentials, read after the room's end time was taken (not in its times).
            NoteBotCredentials();
            Interlocked.Exchange(ref roomFinishedAt, Stopwatch.GetTimestamp());
            Interlocked.Increment(ref roomsFinished);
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
            if (Interlocked.Increment(ref botRoomLines) > BotRoomLineLimit)
            {
                FlushRoomSlowApplies();
                return;
            }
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
              .Append("); ").Append(RoomCrmPart())
              .Append("; ").Append(RoomPrintPart())
              .Append("; GC gen0 +").Append(gc0.ToString(CultureInfo.InvariantCulture));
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
            // Build 39: the per-event crm lines stop at their per-start limits (room 3 of a start had none); a room that had some
            // not written gets one summary of its CRM work instead.
            if (roomCrmLinesDropped > 0)
            {
                Info("crm tables: CloseRoom " + roomNumber.ToString(CultureInfo.InvariantCulture) + ": " + roomCrmLinesDropped.ToString(CultureInfo.InvariantCulture) +
                     (roomCrmLinesDropped == 1 ? " line" : " lines") + " not written (the per-start limits: " + CrmLineLimit.ToString(CultureInfo.InvariantCulture) +
                     " changer lines, " + FileLineLimit.ToString(CultureInfo.InvariantCulture) + " file lines, " + CrmBatchLineLimit.ToString(CultureInfo.InvariantCulture) +
                     " batch lines); this room: CRM table restores " +
                     roomCrmRestores.ToString(CultureInfo.InvariantCulture) + " (" + Ms(roomCrmRestoreTicks) + "), CRM file parses " +
                     roomCrmParses.ToString(CultureInfo.InvariantCulture) + " (" + Ms(roomCrmParseTicks) + "); " + RoomCrmPart());
            }
            // Build 41 review: the room's slow-apply lines, after its line (their cost is not in the room's times).
            FlushRoomSlowApplies();
        }

        /// <summary>
        /// Build 39: the room's CRM work for its line, apart from the row copies ("CRM table restores") the line already has:
        /// "CRM applies 21 full (35.2 ms; 4,410 cells, 1,234,567 rows walked, 0 cells by index), changer sets 28 (14 other cells:
        /// the game reloads, 7 the same cells: kept); new per-user databases 21 (batching off), per bot 3.0 applies
        /// (5.0 ms), 630 cells, 176,366 rows walked, 6.0 restores; embedded.crm.batchNewDatabase false, embedded.crm.indexedApply false".
        /// </summary>
        private static string RoomCrmPart()
        {
            var sb = new System.Text.StringBuilder(320);
            sb.Append("CRM applies ").Append(roomApplies.ToString(CultureInfo.InvariantCulture)).Append(" full (").Append(Ms(roomApplyTicks)).Append("; ")
              .Append(roomCells.ToString(CultureInfo.InvariantCulture)).Append(" cells, ").Append(roomRowsWalked.ToString(CultureInfo.InvariantCulture))
              // Build 40 (the tester's build-39 report, 6.5: "changer sets 0" next to "84 changer sets stored"): the sets the game's setter
              // applied, then the ones the batch stored instead.
              .Append(" rows walked, ").Append(roomIndexLookups.ToString(CultureInfo.InvariantCulture)).Append(" cells by index)");
            // Build 41 (the tester's build-40 report, 6.8: one apply of 35 ms hid among applies of about 2 ms): the longest one.
            ApplyRecord longest = roomLongest;
            if (roomApplies > 0 && longest != null)
                sb.Append(", the longest ").Append(Ms(longest.Ticks)).Append(" (").Append(longest.Kind).Append(", ").Append(longest.InRoom ?? longest.Where)
                  .Append("; ").Append(longest.Detail()).Append(')');
            sb.Append(", changer sets applied ")
              .Append(roomCrmSets.ToString(CultureInfo.InvariantCulture)).Append(" (").Append(roomCrmOther.ToString(CultureInfo.InvariantCulture))
              .Append(" other cells: the game reloads, ").Append(roomCrmSame.ToString(CultureInfo.InvariantCulture)).Append(" the same cells: kept)");
            if (roomBatches > 0) sb.Append("; ").Append(roomBatchDeferred.ToString(CultureInfo.InvariantCulture)).Append(" stored by the batch");
            // Build 40 review: a semicolon before the new databases too (a comma after "stored by the batch" read oddly).
            // Build 41 (the tester's build-40 report, 6.6: "(batched 0, not batched 0)" with batching off read like a counting bug, as
            // "not batched" counts only the refusals while the switch is on): "(batching off)".
            sb.Append("; new per-user databases ").Append(roomNewDatabases.ToString(CultureInfo.InvariantCulture));
            if (!crmBatchOn && roomBatches == 0 && roomBatchRefused == 0) sb.Append(" (batching off)");
            else sb.Append(" (batched ").Append(roomBatches.ToString(CultureInfo.InvariantCulture))
                   .Append(", not batched ").Append(roomBatchRefused.ToString(CultureInfo.InvariantCulture)).Append(')');
            if (roomBots > 0)
            {
                double bots = roomBots;
                sb.Append(", per bot ").Append((roomApplies / bots).ToString("0.0", CultureInfo.InvariantCulture)).Append(" applies (")
                  .Append(Ms((long)(roomApplyTicks / bots))).Append("), ").Append((roomCells / bots).ToString("0", CultureInfo.InvariantCulture)).Append(" cells, ")
                  .Append((roomRowsWalked / bots).ToString("0", CultureInfo.InvariantCulture)).Append(" rows walked, ")
                  .Append((roomCrmRestores / bots).ToString("0.0", CultureInfo.InvariantCulture)).Append(" restores");
            }
            sb.Append("; ").Append(CrmBatchKey).Append(crmBatchOn ? " true, " : " false, ").Append(CrmIndexedKey).Append(crmIndexedOn ? " true" : " false");
            return sb.ToString();
        }

        /// <summary>
        /// Build 40: a bot's new per-user database's fingerprint, for the room's line (the room's thread). Build 40 review: its time
        /// is left out of the room's times (the total, the phase it fell in, the bot's own time), so a room line of the diagnostics
        /// mode stays comparable with build 39's: the room's start, its last mark and the bot's start move later by it. The line
        /// prints the fingerprints' time on its own. (The watchdog's hitch times cannot leave it out: the game thread did wait.)
        /// </summary>
        private static void RoomPrint(string kind, string text, long ticks, long cells, bool countOnly)
        {
            roomPrintKinds.Add(kind);
            roomPrintTexts.Add(text);
            roomPrintCountOnly.Add(countOnly);
            roomPrintTicks += ticks;
            roomPrintCells += cells;
            roomStart += ticks;
            roomLast += ticks;
            if (roomBotDepth > 0) roomBotStart += ticks;
        }

        /// <summary>
        /// Build 40: the room's CRM fingerprints for its line: "CRM fingerprints (21 databases, 1.2 ms left out of the room's times
        /// above, 30000 cells hashed): MCVS_Meta 1a2b3c4d (7 bots); table count only (no CRM cells, nothing to compare): MCVS_Gameplay
        /// 5e6f7a8b (7 bots), MCVS_AI 9c0d1e2f (7 bots)", each kind in the order first seen, its distinct fingerprints with how many
        /// of the room's new databases of that kind (one per bot) have each ("2 different:" before them when they differ). Build 41
        /// (the tester's build-40 report, 6.4): the databases without CRM cells (their table count only) in a group of their own after
        /// the ones compared by content. Outside the diagnostics mode: "CRM fingerprints of the bots: only in the diagnostics mode".
        /// </summary>
        private static string RoomPrintPart()
        {
            if (!crmPrintBots) return "CRM fingerprints of the bots: only in the diagnostics mode";
            var sb = new System.Text.StringBuilder(160);
            sb.Append("CRM fingerprints (").Append(roomPrintKinds.Count.ToString(CultureInfo.InvariantCulture))
              .Append(roomPrintKinds.Count == 1 ? " database, " : " databases, ").Append(Ms(roomPrintTicks))
              .Append(" left out of the room's times above, ").Append(CountOf(roomPrintCells, "cell")).Append(" hashed)");
            if (roomPrintKinds.Count == 0) return sb.Append(": none").ToString();
            sb.Append(':');
            bool content = RoomPrintGroup(sb, false, " ");
            if (roomPrintCountOnly.Contains(true))
            {
                sb.Append(content ? "; " : " ").Append("table count only (no CRM cells, nothing to compare):");
                RoomPrintGroup(sb, true, " ");
            }
            return sb.ToString();
        }

        /// <summary>Build 41: one group of the room's fingerprints (by content, or by table count only); false when it had none.</summary>
        private static bool RoomPrintGroup(System.Text.StringBuilder sb, bool countOnly, string first)
        {
            var kinds = new List<string>();
            for (int i = 0; i < roomPrintKinds.Count; i++)
            {
                if (roomPrintCountOnly[i] == countOnly && !kinds.Contains(roomPrintKinds[i])) kinds.Add(roomPrintKinds[i]);
            }
            for (int k = 0; k < kinds.Count; k++)
            {
                var texts = new List<string>();
                var counts = new List<int>();
                for (int i = 0; i < roomPrintKinds.Count; i++)
                {
                    if (roomPrintKinds[i] != kinds[k] || roomPrintCountOnly[i] != countOnly) continue;
                    int at = texts.IndexOf(roomPrintTexts[i]);
                    if (at < 0)
                    {
                        texts.Add(roomPrintTexts[i]);
                        counts.Add(1);
                    }
                    else
                    {
                        counts[at]++;
                    }
                }
                sb.Append(k == 0 ? first : ", ").Append(kinds[k]).Append(' ');
                if (texts.Count > 1) sb.Append(texts.Count.ToString(CultureInfo.InvariantCulture)).Append(" different: ");
                for (int t = 0; t < texts.Count; t++)
                {
                    if (t > 0) sb.Append(", ");
                    sb.Append(texts[t]).Append(" (").Append(counts[t].ToString(CultureInfo.InvariantCulture)).Append(counts[t] == 1 ? " bot)" : " bots)");
                }
            }
            return kinds.Count > 0;
        }

        /// <summary>"; crm fingerprints: ..." for the status line (build 40).</summary>
        private static string DescribeCrmPrints()
        {
            int prints = Interlocked.CompareExchange(ref crmPrints, 0, 0), room = Interlocked.CompareExchange(ref crmPrintsRoom, 0, 0);
            int skipped = Interlocked.CompareExchange(ref crmPrintsSkipped, 0, 0), capped = Interlocked.CompareExchange(ref crmPrintsCapped, 0, 0);
            int pastLimit = Interlocked.CompareExchange(ref crmPrintsPastLimit, 0, 0);
            int countOnly = Interlocked.CompareExchange(ref crmPrintsCountOnly, 0, 0);
            return "; crm fingerprints: " + prints.ToString(CultureInfo.InvariantCulture) + " (" + (prints - room).ToString(CultureInfo.InvariantCulture) +
                   " outside bot rooms, " + room.ToString(CultureInfo.InvariantCulture) + " in them" +
                   (skipped > 0 ? ", " + CountOf(skipped, "bot database", "bot databases") + " not hashed: only in the diagnostics mode" : "") +
                   (pastLimit > 0 ? ", " + pastLimit.ToString(CultureInfo.InvariantCulture) + " outside bot rooms not hashed: past the " +
                                    CrmFingerprintLineLimit.ToString(CultureInfo.InvariantCulture) + "-line limit" : "") +
                   (capped > 0 ? ", " + capped.ToString(CultureInfo.InvariantCulture) + " capped" : "") + "), " +
                   // Build 41 (the tester's build-40 report, 6.4 and 6.5): how many were compared by content and how many hashed only a
                   // table count; the cells are the total of all fingerprints, not the longest one's.
                   (prints - countOnly).ToString(CultureInfo.InvariantCulture) + " compared by content, " + countOnly.ToString(CultureInfo.InvariantCulture) +
                   " by table count only, " + Ms(Interlocked.Read(ref crmPrintTicks)) + " in all, " +
                   Interlocked.Read(ref crmPrintCells).ToString(CultureInfo.InvariantCulture) + " cells (longest " + Ms(Interlocked.Read(ref crmPrintMaxTicks)) + ")";
        }

        /// <summary>Build 39: true on the thread whose room's bot spawns run (the room counters are that thread's only).</summary>
        private static bool InRoomThread()
        {
            return roomActive && roomThread == Thread.CurrentThread.ManagedThreadId;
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
            return TemplatePhaseName(roomGenerated, roomEntries[PhaseTemplateCall], roomEntries[PhaseTemplateRead], roomEntries[PhaseTemplateCopy]);
        }

        /// <summary>Build 39: the template phase's name from the room's state (the room line and the watchdog's context share it).</summary>
        internal static string TemplatePhaseName(bool generated, int calls, int reads, int copies)
        {
            if (generated) return "the generated profile (patch 'botloadout': the player's summary and each bot's build)";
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
                sb.Append(calls == 0 ? "no GetProfileTemplate call" : CountOf(calls, "GetProfileTemplate call") + ", no read seen (generated profiles, patch 'botloadout', or the hook's latch)");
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
            var small = new List<string>();
            foreach (int p in order)
            {
                string name = p == PhaseTemplateCall ? TemplatePhaseName() : PhaseNames[p];
                string count = entries == null ? "" : " (" + entries[p].ToString(CultureInfo.InvariantCulture) + ")";
                if (ticks[p] * 1000.0 / Stopwatch.Frequency >= minMs) parts.Add(name + " " + Ms(ticks[p]) + count);
                // Build 39: a phase that ran but took less than the threshold is named, not dropped (the FedId phase is about 0.01 ms).
                else if (entries != null ? entries[p] > 0 : ticks[p] > 0) small.Add(name + count);
            }
            string text = parts.Count == 0 ? "none measured" : string.Join(", ", parts.ToArray());
            if (small.Count > 0) text += ", under " + minMs.ToString("0.0#", CultureInfo.InvariantCulture) + " ms: " + string.Join(", ", small.ToArray());
            return text;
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
                   CountOf(Interlocked.CompareExchange(ref botsTimed, 0, 0), "bot") + ", " + Ms(Interlocked.Read(ref botRoomTicks)) +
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

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.10): "1 table", "2 tables". Here, not in a shared helper: the tests compile this
        /// file on its own as the stand-in server.
        /// </summary>
        private static string CountOf(long n, string one, string many = null)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n == 1 ? one : many ?? one + "s");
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
