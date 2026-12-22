using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// <see cref="GameDataHooks"/> (build 30, patches 'crmtables' and 'jsonnorm') on look-alikes of the game's types (same public
    /// property names as Gameloft.Engine's CRMDatabaseChanger, CRMTableChanger, CRMTableFieldChanger, CRMTableCell and Database).
    /// RealHitchPatchTests runs the same code against the real game assemblies.
    /// </summary>
    [Collection("GameHooks")]
    public class GameDataHooksTests
    {
        public enum CellValueOperator { SET, ADD, MUL }

        public sealed class Cell
        {
            public Cell(string key, object value, CellValueOperator op = CellValueOperator.SET)
            {
                CellRefValue = key;
                CellNewValue = value;
                Operator = op;
            }

            public object CellNewValue { get; private set; }
            public string CellRefValue { get; private set; }
            public CellValueOperator Operator { get; private set; }
        }

        public sealed class Field
        {
            public string FieldToChange { get; set; }
            public string IndexField { get; set; }
            public List<Cell> TableCells { get; set; } = new List<Cell>();
        }

        public sealed class TableChanger
        {
            public string TableName { get; set; }
            public List<Field> FieldChangers { get; set; } = new List<Field>();
        }

        public sealed class Changer
        {
            public List<TableChanger> TableChangers { get; private set; } = new List<TableChanger>();
        }

        public sealed class Database
        {
            public string File { get; set; } = "Design/MCVS_Meta.xlsx";
        }

        /// <summary>Two tables: Weapons (Id@Damage: +5, *2, 12; Id@Name) and Bots (Name@Name).</summary>
        private static Changer Make(double rifle = 5, string name = "Rifle X", CellValueOperator op = CellValueOperator.ADD, bool swap = false)
        {
            var changer = new Changer();
            var weapons = new TableChanger { TableName = "Weapons" };
            var damage = new Field { FieldToChange = "Damage", IndexField = "Id" };
            var cells = new List<Cell> { new Cell("rifle", rifle, op), new Cell("pistol", 2.0, CellValueOperator.MUL), new Cell("smg", 12.0) };
            if (swap) cells.Reverse();
            damage.TableCells.AddRange(cells);
            var names = new Field { FieldToChange = "Name", IndexField = "Id" };
            names.TableCells.Add(new Cell("rifle", name));
            weapons.FieldChangers.Add(damage);
            weapons.FieldChangers.Add(names);
            var bots = new TableChanger { TableName = "Bots" };
            var botNames = new Field { FieldToChange = "Name", IndexField = "Name" };
            botNames.TableCells.Add(new Cell("Bruno", "Flank Sinatra"));
            bots.FieldChangers.Add(botNames);
            changer.TableChangers.Add(weapons);
            changer.TableChangers.Add(bots);
            return changer;
        }

        [Fact]
        public void OnlyTheSameCellsInTheSameOrderAreTheSame()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                var db = new Database();
                Assert.True(GameDataHooks.SameCrmChanges(db, Make(), Make()));
                Assert.Contains("crm tables: Design/MCVS_Meta.xlsx got the same CRM cells again (2 tables, 5 cells): kept, no reload from disk (compared in ",
                                lines.Single());
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), Make(rifle: 6)));                  // another value
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), Make(op: CellValueOperator.SET)));  // another operator, same value
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), Make(name: "Rifle Y")));
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), Make(swap: true)));                 // order matters (later cells win)
                Changer more = Make();
                more.TableChangers.Add(new TableChanger { TableName = "Extra" });
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), more));
                Changer numberAsText = Make();
                numberAsText.TableChangers[0].FieldChangers[0].TableCells[2] = new Cell("smg", "12");   // "12" is not 12.0
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), numberAsText));
                Assert.Contains(lines, l => l.Contains("got other CRM cells (Weapons rifle): the game reloads it"));
                Assert.Contains(lines, l => l.Contains("got other CRM cells (tables 2 -> 3)"));

                // The cases the game's own setter decides: no reload, the in-place first apply, or no file.
                Changer c = Make();
                Assert.False(GameDataHooks.SameCrmChanges(db, c, c));
                Assert.False(GameDataHooks.SameCrmChanges(db, null, Make()));
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), null));
                Assert.False(GameDataHooks.SameCrmChanges(db, new Changer(), new Changer()));
                Assert.False(GameDataHooks.SameCrmChanges(db, Make(), new Changer()));
                Assert.False(GameDataHooks.SameCrmChanges(new Database { File = "" }, Make(), Make()));
                Assert.False(GameDataHooks.SameCrmChanges(new object(), Make(), Make()));      // no File property: a failure is "no"
                Assert.False(GameDataHooks.SameCrmChanges(db, new object(), new object()));   // nor TableChangers

                Assert.Equal(1, GameDataHooks.CrmReloadsSkipped);
                Assert.Equal(6, GameDataHooks.CrmReloadsKept);
                Assert.StartsWith("data hooks: crm tables 1 reload skipped (same cells), 6 reloaded (other cells), compare total ", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void TheCrmLinesStopAtTheLimitAndTheCountersGoOn()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                for (int i = 0; i < GameDataHooks.CrmLineLimit + 10; i++) Assert.True(GameDataHooks.SameCrmChanges(new Database(), Make(), Make()));
                Assert.Equal(GameDataHooks.CrmLineLimit, lines.Count);
                Assert.Equal(GameDataHooks.CrmLineLimit + 10, GameDataHooks.CrmReloadsSkipped);
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        private static string Big(char c, int extra = 0)
        {
            return "{\"k\":\"" + new string(c, GameDataHooks.NormalizeLogMinChars + extra) + "\"}";
        }

        [Fact]
        public void LargeResultsAreKeptForTheSameCharactersOnly()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                string a = Big('a'), normA = "normalized a";
                Assert.Null(GameDataHooks.CachedNormalizedJson(a));
                Assert.Same(normA, GameDataHooks.RememberNormalizedJson(normA, a));
                Assert.Same(normA, GameDataHooks.CachedNormalizedJson(a));
                Assert.Same(normA, GameDataHooks.CachedNormalizedJson(new string(a.ToCharArray())));   // equal text, another string
                Assert.Null(GameDataHooks.CachedNormalizedJson(Big('b')));                             // same length, other text
                Assert.Null(GameDataHooks.CachedNormalizedJson(Big('a', 1)));
                Assert.Single(lines);
                Assert.StartsWith("json normalize: " + a.Length + " chars in ", lines[0]);
                Assert.Contains(" ms (0 large ones from the cache since the last line); thread '", lines[0]);
                Assert.Contains("; the last profile save: none yet", lines[0]);

                // Small inputs are never kept (and the result passes through).
                Assert.Null(GameDataHooks.CachedNormalizedJson("{\"b\":1}"));
                Assert.Equal("x", GameDataHooks.RememberNormalizedJson("x", "{\"b\":1}"));
                Assert.Null(GameDataHooks.CachedNormalizedJson("{\"b\":1}"));
                Assert.Null(GameDataHooks.CachedNormalizedJson(null));
                Assert.Null(GameDataHooks.RememberNormalizedJson(null, a));

                // Least recently used goes first: a is used again, so b (the oldest after it) is dropped by the fifth.
                string[] inputs = { Big('b'), Big('c'), Big('d') };
                foreach (string s in inputs) GameDataHooks.RememberNormalizedJson("n" + s[6], s);
                Assert.Same(normA, GameDataHooks.CachedNormalizedJson(a));
                GameDataHooks.RememberNormalizedJson("ne", Big('e'));
                Assert.Null(GameDataHooks.CachedNormalizedJson(Big('b')));
                Assert.Equal("nc", GameDataHooks.CachedNormalizedJson(Big('c')));
                Assert.Same(normA, GameDataHooks.CachedNormalizedJson(a));
                Assert.Equal(5, GameDataHooks.NormalizeMisses);
                Assert.Equal(5, GameDataHooks.NormalizeHits);
                Assert.Contains("json normalize 5 large ones computed (", GameDataHooks.Describe());
                // Build 35: none came from a section's IsModified here (no 'fastsave' hook call): all "other strings".
                Assert.Contains(", 5 from the cache (texts of 16 K chars or more, only those of 64 K or more get a line; by the section whose " +
                                "ProfileSection.IsModified asked: none; other strings 5 computed, 5 from the cache (no 'fastsave' patch, or not from " +
                                "IsModified)); templates: ", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 33 review: the "json normalize:" lines have no count limit, so only the first
        /// <see cref="GameDataHooks.NormalizeCallerLines"/> walk the stack for their callers; the later ones say so.
        /// </summary>
        [Fact]
        public void OnlyTheFirstNormalizeLinesWalkTheStack()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                int total = GameDataHooks.NormalizeCallerLines + 2;
                for (int i = 0; i < total; i++)
                {
                    string json = Big('a', i);
                    Assert.Null(GameDataHooks.CachedNormalizedJson(json));
                    GameDataHooks.RememberNormalizedJson("n", json);
                }
                Assert.Equal(total, lines.Count);
                Assert.Equal(GameDataHooks.NormalizeCallerLines, lines.Count(l => l.Contains("; for ")));
                Assert.Equal(2, lines.Count(l => l.Contains("; callers not walked (only for the first " + GameDataHooks.NormalizeCallerLines + " lines)")));
                Assert.Contains("; the last profile save: none yet", lines[total - 1]);
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        // ------------------------------------------------------------------------------------------------ crmtables: Database.Load

        /// <summary>Look-alike of Gameloft.Engine.Database.Table: public fields Fields and Rows, properties Database and Name.</summary>
        public sealed class Table
        {
            public string[] Fields;
            public object[][] Rows;
            public object Database { get; set; }
            public string Name { get; set; }
        }

        /// <summary>Look-alike of a Database for Load: its Tables dictionary.</summary>
        public sealed class FileDatabase
        {
            public Dictionary<string, Table> Tables { get; } = new Dictionary<string, Table>();
        }

        private const string MetaFile = "Design/MCVS_Meta.xlsx";

        /// <summary>The game's Load with the patch around it: Restore, else "parse" (two tables, new arrays), then Parsed.</summary>
        private static bool Load(FileDatabase db, string path = MetaFile, object oddCell = null)
        {
            if (GameDataHooks.RestoreDatabaseFile(db, path)) return true;
            foreach (string name in new[] { "Weapons", "Bots" })
            {
                Table t;
                if (!db.Tables.TryGetValue(name, out t))
                {
                    t = db.Tables[name] = new Table();
                    t.Database = db;
                    t.Name = name;
                }
                t.Fields = name == "Weapons" ? new[] { "Id", "Damage" } : new[] { "Name" };
                t.Rows = name == "Weapons"
                    ? new[] { new object[] { "rifle", 10L }, new object[] { "pistol", oddCell ?? 4.5 } }
                    : new[] { new object[] { "Ace" }, new object[] { "Bruno" }, new object[] { "Kim" } };
            }
            GameDataHooks.DatabaseFileParsed(db, path);
            return false;
        }

        [Fact]
        public void AFileIsKeptAtItsSecondParseByANewDatabaseAndRestoredAsCopies()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                var human = new FileDatabase();
                Assert.False(Load(human));                       // parse 1 by a new database: not kept
                Assert.False(Load(human));                       // a reload of an existing database: not kept either
                Assert.Equal(0, GameDataHooks.FilesKept);
                var bot1 = new FileDatabase();
                Assert.False(Load(bot1));                        // parse 2 by a new database: kept
                Assert.Equal(1, GameDataHooks.FilesKept);
                Assert.Contains("crm tables: Design/MCVS_Meta.xlsx read from disk and parsed in ", lines.Last());
                Assert.EndsWith(" (a new database); its rows are kept in memory for the next loads (2 tables, 5 rows, 7 cells)", lines.Last());

                bot1.Tables["Weapons"].Rows[0][1] = 15.0;        // a CRM cell applied after the parse: not in the kept copy
                var bot2 = new FileDatabase();
                Assert.True(Load(bot2));                         // restored: new Table objects, the dictionary in the file's order
                Assert.Equal(new[] { "Weapons", "Bots" }, bot2.Tables.Keys);
                Assert.Same(bot2, bot2.Tables["Bots"].Database);
                Assert.Equal("Bots", bot2.Tables["Bots"].Name);
                Assert.Equal(10L, bot2.Tables["Weapons"].Rows[0][1]);
                Assert.Equal("Kim", bot2.Tables["Bots"].Rows[2][0]);
                Assert.StartsWith("crm tables: Design/MCVS_Meta.xlsx restored from memory (2 tables, 5 rows) in ", lines.Last());
                Assert.EndsWith(", no read from disk", lines.Last());

                // A reload of an existing database keeps its Table objects and gets new arrays: nothing is shared.
                Table weapons = human.Tables["Weapons"];
                human.Tables["Weapons"].Rows[1][1] = "changed";
                Assert.True(Load(human));
                Assert.Same(weapons, human.Tables["Weapons"]);
                Assert.Equal(4.5, human.Tables["Weapons"].Rows[1][1]);
                Assert.NotSame(human.Tables["Weapons"].Rows, bot2.Tables["Weapons"].Rows);
                Assert.NotSame(human.Tables["Weapons"].Rows[0], bot2.Tables["Weapons"].Rows[0]);
                Assert.NotSame(human.Tables["Weapons"].Fields, bot2.Tables["Weapons"].Fields);
                human.Tables["Weapons"].Fields[0] = "X";
                var bot3 = new FileDatabase();
                Assert.True(Load(bot3));
                Assert.Equal("Id", bot3.Tables["Weapons"].Fields[0]);
                Assert.Equal(1, GameDataHooks.FilesKept);

                // Another file has its own count.
                Assert.False(Load(new FileDatabase(), "Design/MCVS_AI.xlsx"));
                Assert.Equal(3, GameDataHooks.FilesRestored);
                Assert.Equal(4, GameDataHooks.FilesParsed);
                string status = GameDataHooks.Describe();
                Assert.Contains("; database files 4 parsed (", status);
                Assert.Contains(" 3 restored from memory (", status);
                Assert.Contains(" 1 file kept; crm applies: 0 full (", status);

                // Game_DataChanged: nothing kept is used again, and the counts start over.
                GameDataHooks.ForgetDatabaseFiles();
                Assert.Equal(0, GameDataHooks.FilesKept);
                Assert.False(Load(new FileDatabase()));
                Assert.False(Load(new FileDatabase()));
                Assert.True(Load(new FileDatabase()));
                Assert.Contains(" 1 file kept (1 forgotten: data changed); crm applies: ", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void AFileWithACellThatIsNotAPlainValueIsNeverKept()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                var odd = new List<int> { 1 };                   // a JSON object or array cell (JToken) is mutable
                Assert.False(Load(new FileDatabase(), MetaFile, odd));
                Assert.False(Load(new FileDatabase(), MetaFile, odd));
                Assert.EndsWith("; not kept in memory (a cell is not a plain value)", lines.Last());
                Assert.False(Load(new FileDatabase(), MetaFile, odd));
                Assert.Equal(0, GameDataHooks.FilesKept);
                Assert.True(GameDataHooks.IsPlainValue(null));
                Assert.True(GameDataHooks.IsPlainValue("x"));
                Assert.True(GameDataHooks.IsPlainValue(3L));
                Assert.True(GameDataHooks.IsPlainValue(2.5));
                Assert.True(GameDataHooks.IsPlainValue(true));
                Assert.True(GameDataHooks.IsPlainValue(DateTime.UtcNow));
                Assert.False(GameDataHooks.IsPlainValue(new object[0]));
                Assert.False(GameDataHooks.IsPlainValue(new object()));
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void TheLoadHooksSayNoAndKeepNothingOnInputTheyDoNotKnow()
        {
            GameDataHooks.Reset();
            try
            {
                Assert.False(GameDataHooks.RestoreDatabaseFile(null, MetaFile));
                Assert.False(GameDataHooks.RestoreDatabaseFile(new FileDatabase(), null));
                Assert.False(GameDataHooks.RestoreDatabaseFile(new FileDatabase(), ""));
                Assert.False(GameDataHooks.RestoreDatabaseFile(new object(), MetaFile));   // no Tables: a failure is "no"
                GameDataHooks.DatabaseFileParsed(new object(), MetaFile);                   // without a Restore call first: ignored
                GameDataHooks.DatabaseFileParsed(null, null);
                Assert.Equal(0, GameDataHooks.FilesParsed);
                // A parse that fails (the file is missing) leaves nothing behind for the next Load.
                Assert.False(GameDataHooks.RestoreDatabaseFile(new FileDatabase(), MetaFile));
                Assert.False(Load(new FileDatabase()));
                Assert.Equal(1, GameDataHooks.FilesParsed);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 32 review: a template read inside another on the same thread (a base template not cached yet, read by a nested
        /// ReadDefaultTemplate) has its own line; the outer read's total, nodes part and the status counters leave its time out,
        /// and the outer line says how much. A read after them (not inside) leaves nothing out.
        /// </summary>
        [Fact]
        public void ATemplateReadInsideAnotherIsCountedOnce()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                long second = System.Diagnostics.Stopwatch.Frequency;
                long now = GameDataHooks.TemplateClock();
                long outerStarted = now - second, outerRooted = now - second * 9 / 10;
                // The base template: started 0.4 s ago (inside the outer read, after its JSON), ends now.
                GameDataHooks.TemplateRead("Base.tx", now - second * 4 / 10, now - second * 35 / 100, 0, 0);
                GameDataHooks.TemplateRead("DefaultProfile.tx", outerStarted, outerRooted, 3, 11368);
                Assert.Equal(2, lines.Count);
                Assert.StartsWith("templates: Base.tx read in ", lines[0]);
                Assert.DoesNotContain("not counting", lines[0]);
                Match outer = Regex.Match(lines[1], @"^templates: DefaultProfile\.tx read in ([0-9.]+) ms \(JSON ([0-9.]+) ms, nodes ([0-9.]+) ms; not counting ([0-9.]+) ms in 1 template read inside it, counted on their own\); 3 objects");
                Assert.True(outer.Success, lines[1]);
                double total = Number(outer, 1), json = Number(outer, 2), nodes = Number(outer, 3), inner = Number(outer, 4);
                Assert.InRange(inner, 395, 700);
                Assert.InRange(total, 595, 800);   // about 1 s minus the base's 0.4 s
                Assert.InRange(json, 99, 101);
                Assert.InRange(nodes, total - json - 1, total - json + 1);
                // The status total is the two own times (about 1 s), not 1.4 s.
                Match status = Regex.Match(GameDataHooks.Describe(), @"; templates: 2 read \(([0-9.]+) ms, longest ([0-9.]+) ms");
                Assert.True(status.Success, GameDataHooks.Describe());
                Assert.InRange(Number(status, 1), 995, 1300);
                Assert.InRange(Number(status, 2), total - 1, total + 1);

                // A three-level chain in the order the reads end: C inside B inside A.
                lines.Clear();
                now = GameDataHooks.TemplateClock();
                GameDataHooks.TemplateRead("C.tx", now - second / 10, 0, 0, 0);
                GameDataHooks.TemplateRead("B.tx", now - second * 3 / 10, 0, 0, 0);
                GameDataHooks.TemplateRead("A.tx", now - second * 6 / 10, 0, 0, 0);
                Match b = Regex.Match(lines[1], @"^templates: B\.tx read in ([0-9.]+) ms \(not counting ([0-9.]+) ms in 1 template read inside it");
                Match a = Regex.Match(lines[2], @"^templates: A\.tx read in ([0-9.]+) ms \(not counting ([0-9.]+) ms in 1 template read inside it");
                Assert.True(b.Success && a.Success, string.Join("\n", lines));
                Assert.InRange(Number(b, 1), 195, 300);   // B's own 0.2 s
                Assert.InRange(Number(a, 1), 295, 400);   // A's own 0.3 s: B (0.3 s, C included) is taken out once
                Assert.InRange(Number(a, 2), 295, 400);

                // A read that starts after them nested nothing.
                lines.Clear();
                long later = GameDataHooks.TemplateClock();
                GameDataHooks.TemplateRead("After.tx", later - second / 5, 0, 0, 0);
                Assert.DoesNotContain("not counting", Assert.Single(lines));
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        private static double Number(Match m, int group)
        {
            return double.Parse(m.Groups[group].Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Build 32, patch 'templates': timing only; a slow or large read gets a line, every read counts, lines are capped.</summary>
        [Fact]
        public void TemplateReadsAreCountedAndTheSlowOrLargeOnesLogged()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                Assert.Contains("; templates: none read yet (or no 'templates' patch)", GameDataHooks.Describe());
                long now = GameDataHooks.TemplateClock();
                long second = System.Diagnostics.Stopwatch.Frequency;
                // In the order they started (reads on one thread follow each other or nest; none of these nests in another).
                GameDataHooks.TemplateRead("Slow.tx", now - second, 0, 1, 9);                               // slow: logged, no JSON split
                GameDataHooks.TemplateRead("DefaultProfile.tx", now - second / 2, now - second / 4, 23, 11368);
                GameDataHooks.TemplateRead("Small.tx", now, now, 0, 0);                                     // fast and small: counted only
                GameDataHooks.TemplateRead("Never.tx", 0, 0, 5, 50000);                                     // no clock (hooks were missing): ignored
                Assert.Equal(3, GameDataHooks.TemplateReads);
                Assert.Equal(24, GameDataHooks.TemplateObjectsIndexed);
                Assert.Equal(11368, GameDataHooks.TemplateLargestObject);
                Assert.Equal(2, lines.Count);
                Assert.StartsWith("templates: Slow.tx read in ", lines[0]);
                Assert.DoesNotContain("JSON", lines[0]);
                Assert.DoesNotContain("(", lines[0].Substring(0, lines[0].IndexOf("; ", StringComparison.Ordinal)));
                Assert.StartsWith("templates: DefaultProfile.tx read in ", lines[1]);
                Assert.Contains(" (JSON ", lines[1]);
                Assert.DoesNotContain("not counting", lines[1]);
                Assert.EndsWith("; 23 objects of 8+ names indexed, the largest 11368 names (patch 'templates')", lines[1]);

                GameDataHooks.TemplateFromObject(new List<int>(), now - second / 5);
                GameDataHooks.TemplateFromObject(null, now);                                                // fast: counted only
                Assert.StartsWith("templates: TObject.FromObject(List`1) took ", lines[2]);
                GameDataHooks.TemplateToJson(new string('x', 611274), now - second / 4);
                GameDataHooks.TemplateToJson("{}", now);                                                    // fast: counted only
                GameDataHooks.TemplateToJson(null, 0);                                                      // no clock: ignored
                Assert.StartsWith("templates: TObject.ToString(\"j\") wrote 611274 chars in ", lines[3]);
                Assert.EndsWith(" (the template writer's text: a profile save stores it)", lines[3]);
                string status = GameDataHooks.Describe();
                Assert.Contains("); ToString(j) 2 (1 of 100 ms or more, ", status);
                Assert.Contains("; templates: 3 read (", status);
                Assert.Contains("2 slow or large ones", status);
                Assert.Contains("24 objects indexed (largest 11368 names); FromObject 2 (1 of 100 ms or more, ", status);

                for (int i = 0; i < GameDataHooks.TemplateLineLimit + 5; i++)
                {
                    long at = GameDataHooks.TemplateClock();
                    GameDataHooks.TemplateRead("Big.tx", at, at, 1, 5000);
                }
                Assert.Equal(GameDataHooks.TemplateLineLimit, lines.Count);
                Assert.Equal(3 + GameDataHooks.TemplateLineLimit + 5, GameDataHooks.TemplateReads);
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        // ------------------------------------------------------------------------------------------------ build 39

        /// <summary>
        /// <see cref="GameDataHooks.CrmRowFor"/> with embedded.crm.indexedApply on: the first lookup of a column is the game's scan,
        /// the second builds the map (the FIRST row per key, the game's string conversion: 2L is "2", 1.5 is "1.5", true is "True"),
        /// a column the apply wrote into goes back to the scan, a key that converts to null or a short row makes the column a scan,
        /// a field the table does not have is -1, a new table apply starts empty. RealCrmSpeedupTests compares it with the game's own
        /// scan on generated tables.
        /// </summary>
        [Fact]
        public void TheIndexedLookupFollowsTheGamesFirstMatchAndFallsBackToItsScan()
        {
            GameDataHooks.Reset();
            try
            {
                GameDataHooks.ConfigureCrmSpeedups(false, true);
                string[] fields = { "Id", "Value", "Note" };
                object[][] rows =
                {
                    new object[] { "a", 1L, null }, new object[] { 2L, 2L, null }, new object[] { 1.5, 3L, null }, new object[] { true, 4L, null },
                    new object[] { "a", 5L, null }, new object[] { "", 6L, null },
                };
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Id", "a", 1));      // first lookup of Id: the game's scan
                Assert.Equal(0, GameDataHooks.CrmRowFor(fields, rows, "Id", "a", 1));       // the map: the first "a"
                Assert.Equal(1, GameDataHooks.CrmRowFor(fields, rows, "Id", "2", 1));
                Assert.Equal(2, GameDataHooks.CrmRowFor(fields, rows, "Id", "1.5", 1));
                Assert.Equal(3, GameDataHooks.CrmRowFor(fields, rows, "Id", "True", 1));
                Assert.Equal(5, GameDataHooks.CrmRowFor(fields, rows, "Id", "", 1));
                Assert.Equal(-1, GameDataHooks.CrmRowFor(fields, rows, "Id", "A", 1));      // ordinal
                Assert.Equal(-1, GameDataHooks.CrmRowFor(fields, rows, "Missing", "a", 1)); // no such field: the game's null
                Assert.Equal(1, GameDataHooks.CrmRowFor(fields, rows, "Id", "2", 0));       // this changer writes into Id ...
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Id", "a", 1));      // ... so Id is the game's scan from now on
                Assert.Equal(7, GameDataHooks.CrmIndexLookupCount);                         // answered by the map ("A" included)
                // A null key (the game's scan throws when it reaches it) or a short row: the column stays the game's scan.
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Note", "x", 1));
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Note", "x", 1));
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Note", "x", 1));
                object[][] shortRows = { new object[] { "a", 1L }, new object[] { "b" } };
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, shortRows, "Value", "1", 2));
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, shortRows, "Value", "1", 2));
                // A new table apply starts empty; the switch off is always the scan.
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Value", "3", 2));
                Assert.Equal(2, GameDataHooks.CrmRowFor(fields, rows, "Value", "3", 2));
                GameDataHooks.ConfigureCrmSpeedups(false, false);
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Value", "3", 2));
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Value", "3", 2));
                Assert.Equal(-2, GameDataHooks.CrmRowFor(null, rows, "Value", "3", 2));
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 39 review (CRM finding 4): after a full apply the index keeps no table's arrays (a bot's database can be dropped),
        /// and a map that held a much larger table is made anew instead of cleared (Clear costs its whole capacity). Finding 3: a
        /// scan the game answered counts the rows up to the found one, or all of them.
        /// </summary>
        [Fact]
        public void TheIndexKeepsNoTableAfterTheApplyAndDropsAnOversizeMap()
        {
            GameDataHooks.Reset();
            try
            {
                GameDataHooks.ConfigureCrmSpeedups(false, true);
                string[] fields = { "Id", "Value" };
                Func<int, object[][]> table = n =>
                {
                    var t = new object[n][];
                    for (int i = 0; i < n; i++) t[i] = new object[] { "k" + i, (long)i };
                    return t;
                };
                object[][] big = table(5000), small = table(10);
                GameDataHooks.CrmApplyBegin();
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, big, "Id", "k7", 1));
                Assert.Equal(4999, GameDataHooks.CrmRowFor(fields, big, "Id", "k4999", 1));
                Assert.True(GameDataHooks.CrmIndexHoldsTable);
                Assert.Equal(5000, GameDataHooks.CrmIndexMapRows(0));
                GameDataHooks.CrmApplyEnd();
                Assert.False(GameDataHooks.CrmIndexHoldsTable);
                GameDataHooks.CrmApplyBegin();
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, small, "Id", "k3", 1));
                Assert.Equal(3, GameDataHooks.CrmRowFor(fields, small, "Id", "k3", 1));
                Assert.Equal(-1, GameDataHooks.CrmRowFor(fields, small, "Id", "k4999", 1));   // nothing of the big table is left
                Assert.Equal(10, GameDataHooks.CrmIndexMapRows(0));                           // made anew for 10 rows
                GameDataHooks.CrmApplyEnd();
                // A map near the table's size is reused (cleared), and keeps the most rows it held.
                object[][] mid = table(8);
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, mid, "Id", "k1", 1));
                Assert.Equal(1, GameDataHooks.CrmRowFor(fields, mid, "Id", "k1", 1));
                Assert.Equal(10, GameDataHooks.CrmIndexMapRows(0));
                // The rows a scan walked: up to the found row, or all of them.
                long before = GameDataHooks.CrmRowsWalkedCount;
                GameDataHooks.CrmRowScanned(small, small[3]);
                Assert.Equal(before + 4, GameDataHooks.CrmRowsWalkedCount);
                GameDataHooks.CrmRowScanned(small, null);
                Assert.Equal(before + 14, GameDataHooks.CrmRowsWalkedCount);
                GameDataHooks.CrmRowScanned(small, new object[] { "k3", 3L });                // an equal row that is not one of them
                Assert.Equal(before + 24, GameDataHooks.CrmRowsWalkedCount);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 41 (the tester's build-40 report, section 4): an apply's record says which database it was for (the restore, the parse
        /// or the batch right before it names it), what came right before it (a restore, a parse, a fingerprint, another apply), how
        /// many cells it looked up and whether by index; the measurement stays inside the same bracket (the counts and the GC reads
        /// are outside the timed part).
        /// </summary>
        [Fact]
        public void AnAppliesRecordNamesItsDatabaseWhatCameBeforeAndItsIndexUse()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            try
            {
                // A restore from memory, then the game's apply (20 ms or more: a line). Two parses by new databases keep the file.
                Load(new FileDatabase());
                Load(new FileDatabase());
                Assert.True(Load(new FileDatabase()));
                GameDataHooks.CrmApplyBegin();
                System.Threading.Thread.Sleep(21);
                GameDataHooks.CrmApplyEnd();
                string slow = lines.Single(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("(20 ms or more, line 1 of at most 8 per start): Design/MCVS_Meta.xlsx, outside a bot room, before the first one: at the start, on thread ", slow);
                Assert.Contains("; 0 cells, 0 rows walked, no cell looked up; ", slow);
                Assert.Contains("; right before it: a restore from memory, which ended ", slow);
                Assert.Contains("; no earlier full apply on this thread; no CRM fingerprint on this thread yet (", slow);
                Assert.Contains("; the longest apply ", GameDataHooks.Describe());
                Assert.Contains(" ms (MCVS_Meta, outside a bot room, before the first one: at the start; 0 cells, ", GameDataHooks.Describe());

                // A parse (a file not kept), then a fingerprint, then an apply: the fingerprint came right before it. Build 41 review:
                // the fingerprint names no database, so the parse's file is not given to an apply that may be another database's.
                Load(new FileDatabase(), "Design/MCVS_AI.xlsx");
                GameDataHooks.CrmDatabaseLoaded(PrintDb());
                GameDataHooks.CrmApplyBegin();
                System.Threading.Thread.Sleep(21);
                GameDataHooks.CrmApplyEnd();
                slow = lines.Last(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("(20 ms or more, line 2 of at most 8 per start): a database not known, ", slow);
                Assert.Contains("; right before it: a CRM fingerprint, which ended ", slow);
                Assert.Contains("; the previous full apply on this thread ended ", slow);
                Assert.Contains("; the last CRM fingerprint on this thread ended ", slow);

                // Build 41 review: a Load with no Changer (no apply), then the database's first Changer: the game's setter applies it
                // right away (no Load), and the apply is named after that database, not the file loaded last.
                Load(new FileDatabase(), "Design/MCVS_AI.xlsx");
                Assert.False(GameDataHooks.SameCrmChanges(new Database { File = "Design/MCVS_Global.xlsx" }, null, Make()));
                GameDataHooks.CrmApplyBegin();
                System.Threading.Thread.Sleep(21);
                GameDataHooks.CrmApplyEnd();
                slow = lines.Last(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("(20 ms or more, line 3 of at most 8 per start): Design/MCVS_Global.xlsx, ", slow);
                Assert.Contains("; right before it: the database's first Changer set (the game applies it right away), which ended ", slow);
                // A first Changer without table changers: no apply follows, nothing is noted.
                Load(new FileDatabase(), "Design/MCVS_Bots.xlsx");
                Assert.False(GameDataHooks.SameCrmChanges(new Database { File = "Design/MCVS_Global.xlsx" }, null, new Changer()));
                GameDataHooks.CrmApplyBegin();
                System.Threading.Thread.Sleep(21);
                GameDataHooks.CrmApplyEnd();
                slow = lines.Last(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("(20 ms or more, line 4 of at most 8 per start): Design/MCVS_Bots.xlsx, ", slow);
                Assert.Contains("; right before it: a read from disk and parse, which ended ", slow);

                // Build 41 review: a batch with no apply of its own (no CRM cells) names no database; one that applies names its own.
                GameDataHooks.CrmBatchEnd(new Database { File = "Design/MCVS_Gameplay.xlsx" }, 3, false, false);
                GameDataHooks.CrmApplyBegin();
                System.Threading.Thread.Sleep(21);
                GameDataHooks.CrmApplyEnd();
                slow = lines.Last(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("(20 ms or more, line 5 of at most 8 per start): a database not known, ", slow);
                Assert.Contains("; right before it: the end of a new per-user database's batch (no apply of its own), which ended ", slow);
                Assert.DoesNotContain("a thread dump ran during it", slow);

                // Build 41 review: a thread dump capture during the apply is named in its record.
                GameDataHooks.CrmBatchEnd(new Database(), 3, true, false);
                GameDataHooks.CrmApplyBegin();
                GameDataHooks.ThreadDumpBegins();
                GameDataHooks.ThreadDumpEnds();
                System.Threading.Thread.Sleep(21);
                GameDataHooks.CrmApplyEnd();
                slow = lines.Last(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("(20 ms or more, line 6 of at most 8 per start): Design/MCVS_Meta.xlsx, ", slow);
                Assert.Contains("; right before it: the end of a new per-user database's batch (its one apply), which ended ", slow);
                Assert.Contains(" during it; a thread dump ran during it; right before it: ", slow);

                // The index: the first lookup of a column scans, the next ones build and use its map.
                GameDataHooks.ConfigureCrmSpeedups(false, true);
                string[] fields = { "Id", "Value" };
                object[][] rows = { new object[] { "a", 1L }, new object[] { "b", 2L }, new object[] { "c", 3L } };
                GameDataHooks.CrmApplyBegin();
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Id", "b", 1));
                GameDataHooks.CrmRowScanned(rows, rows[1]);
                Assert.Equal(2, GameDataHooks.CrmRowFor(fields, rows, "Id", "c", 1));
                Assert.Equal(0, GameDataHooks.CrmRowFor(fields, rows, "Id", "a", 1));
                System.Threading.Thread.Sleep(60);   // the longest of the start and of the window
                GameDataHooks.CrmApplyEnd();
                Assert.Contains(" (a database not known, outside a bot room, before the first one: at the start; 3 cells, 5 rows walked, indexed, 2 cells by index; ",
                                GameDataHooks.Describe());
                slow = lines.Last(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("; right before it: another full apply, which ended ", slow);
                Assert.Contains("(embedded.crm.batchNewDatabase false, embedded.crm.indexedApply true)", slow);
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        /// <summary>Build 41: the GC part of an apply's record names the generations the runtime has (up to gen2), or no GC at all.</summary>
        [Fact]
        public void TheGcPartNamesTheGenerations()
        {
            Assert.Equal("no GC during it", GameDataHooks.GcText(0, 0, 0));
            string text = GameDataHooks.GcText(1, 1, 0);
            Assert.StartsWith(GC.MaxGeneration >= 1 ? "GC gen0 +1, gen1 +1" : "GC gen0 +1", text);
            Assert.EndsWith(GC.MaxGeneration >= 2 ? ", gen2 +0 during it" : " during it", text);
        }

        /// <summary>Look-alikes of the game's DatabaseLoaded subscribers (the hook goes by the full name and the method name).</summary>
        public sealed class Args
        {
        }

        public sealed class ForeignListener
        {
            public void PerUserDatabase_DatabaseLoaded(Args a)
            {
            }
        }

        /// <summary>
        /// <see cref="GameDataHooks.BatchRefusal"/>: only the game's changer handlers and ScheduleDataTableControllers of another file
        /// (or none) may run in a batch; a handler of another type or a static one may not. (The real handler types are checked in
        /// RealCrmSpeedupTests.)
        /// </summary>
        [Fact]
        public void OnlyKnownHandlersMayRunInABatch()
        {
            var foreign = new ForeignListener();
            Action<Args> one = foreign.PerUserDatabase_DatabaseLoaded;
            Assert.Equal("a DatabaseLoaded handler of an unknown kind (" + typeof(ForeignListener).FullName + ".PerUserDatabase_DatabaseLoaded)",
                         GameDataHooks.BatchRefusal(one, "Design/MCVS_Meta.xlsx"));
            Action<Args> lambda = a => { };
            Assert.StartsWith("a DatabaseLoaded handler of an unknown kind (", GameDataHooks.BatchRefusal(lambda, "Design/MCVS_Meta.xlsx"));
            Assert.Equal("the database has no file", GameDataHooks.BatchRefusal(one, null));
            Assert.Equal(new[] { "Gameloft.Engine.CRMComponent", "Game.GameplayCRMComponent" }, GameDataHooks.CrmChangerHandlerTypes);
            Assert.Equal("Gameloft.Engine.Notifications.ScheduleDataTableController`1", GameDataHooks.ScheduleControllerType);
            // The switch off: never a batch, the new database still counted.
            GameDataHooks.Reset();
            Assert.False(GameDataHooks.CrmBatchBegin(new Database(), one));
            Assert.Equal(1, GameDataHooks.CrmNewDatabaseCount);
            GameDataHooks.ConfigureCrmSpeedups(true, false);
            try
            {
                Assert.False(GameDataHooks.CrmBatchBegin(new Database(), one));
                Assert.Equal(1, GameDataHooks.CrmBatchRefusedCount);
                Assert.False(GameDataHooks.CrmBatchBegin(new Database(), null));
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        // ------------------------------------------------------------------------------------------------ crmtables, build 40

        /// <summary>Look-alike of a per-user Database for the CRM fingerprint: File, Tables and Changer.</summary>
        public sealed class PrintDatabase
        {
            public string File { get; set; } = "Design/MCVS_Meta.xlsx";
            public Dictionary<string, Table> Tables { get; } = new Dictionary<string, Table>();
            public Changer Changer { get; set; }
        }

        /// <summary>Weapons (named by <see cref="Make"/>'s changer), Bots (named too) and Other (not named).</summary>
        private static PrintDatabase PrintDb()
        {
            var db = new PrintDatabase { Changer = Make() };
            db.Tables["Weapons"] = new Table { Fields = new[] { "Id", "Damage", "Name" }, Rows = new[]
            {
                new object[] { "rifle", 15.0, "Rifle X" }, new object[] { "pistol", 8.0, "Pistol" }, new object[] { "smg", 12.0, null },
            } };
            db.Tables["Bots"] = new Table { Fields = new[] { "Name" }, Rows = new[] { new object[] { "Flank Sinatra" }, new object[] { "Kim" } } };
            db.Tables["Other"] = new Table { Fields = new[] { "Id", "Value" }, Rows = new[] { new object[] { "a", 1L }, new object[] { "b", true } } };
            return db;
        }

        /// <summary>
        /// Build 40: the CRM fingerprint hashes the tables the final changer names (each once), their field names, row counts and
        /// every cell (kind and value), and the database's table count; the same rows give the same value in every process (no
        /// string.GetHashCode: pinned), a cell, a cell's kind, a row or a named table's field changes it, a table the changer does
        /// not name does not.
        /// </summary>
        [Fact]
        public void TheCrmFingerprintFollowsTheNamedTablesCells()
        {
            GameDataHooks.CrmPrint print = GameDataHooks.CrmFingerprint(PrintDb());
            Assert.Equal(print.Hash, GameDataHooks.CrmFingerprint(PrintDb()).Hash);
            Assert.Equal("f889a5ef", print.Text);
            Assert.Equal(2, print.CrmTables);
            Assert.Equal(3, print.Tables);
            Assert.Equal(5, print.Rows);
            Assert.Equal(11, print.Cells);
            Assert.False(print.Capped);
            Assert.Equal("2 CRM tables of 3, 5 rows, 11 cells hashed", print.Describe());

            var changes = new List<Action<PrintDatabase>>
            {
                db => db.Tables["Weapons"].Rows[0][1] = 15.5,                       // a cell
                db => db.Tables["Weapons"].Rows[0][1] = 15L,                        // the same number as another kind
                db => db.Tables["Weapons"].Rows[0][1] = "15",                       // or as text
                db => db.Tables["Weapons"].Rows[2][2] = "",                         // null against an empty string
                db => db.Tables["Bots"].Rows = db.Tables["Bots"].Rows.Take(1).ToArray(),   // a row less
                db => db.Tables["Bots"].Fields = new[] { "Nick" },                 // a field name
                db => { var r = db.Tables["Weapons"].Rows; var t = r[0]; r[0] = r[1]; r[1] = t; },   // the order of the rows
                db => db.Tables.Remove("Bots"),                                    // a named table missing
                db => db.Tables["Extra"] = new Table { Fields = new string[0], Rows = new object[0][] },   // the table count
                db => db.Changer = null,                                           // no CRM cells
                // Build 40 review: two sign flips (a bare xor-multiply kept bit 63 in bit 63, and two flips cancelled).
                db => { db.Tables["Weapons"].Rows[0][1] = -15.0; db.Tables["Weapons"].Rows[1][1] = -8.0; },
                db => { db.Tables["Weapons"].Rows[0][1] = -15.0; db.Tables["Weapons"].Rows[2][1] = -12.0; },
            };
            for (int i = 0; i < changes.Count; i++)
            {
                PrintDatabase db = PrintDb();
                changes[i](db);
                Assert.True(print.Hash != GameDataHooks.CrmFingerprint(db).Hash, "change " + i + " kept the fingerprint");
            }
            // A table the changer does not name, and a second changer of the same table: not hashed (again).
            PrintDatabase other = PrintDb();
            other.Tables["Other"].Rows[0][1] = 2L;
            other.Changer.TableChangers.Add(new TableChanger { TableName = "Weapons" });
            Assert.Equal(print.Hash, GameDataHooks.CrmFingerprint(other).Hash);
            // Without a changer: the table count only.
            PrintDatabase none = PrintDb();
            none.Changer = null;
            // Build 41: said so (nothing to compare), and marked.
            Assert.Equal("table count only (no CRM cells: 3 tables), nothing to compare", GameDataHooks.CrmFingerprint(none).Describe());
            Assert.True(GameDataHooks.CrmFingerprint(none).TableCountOnly);
            Assert.False(print.TableCountOnly);
            // A changer whose named tables are all missing names them: hashed by those names, not by the table count only.
            PrintDatabase allMissing = PrintDb();
            allMissing.Tables.Remove("Weapons");
            allMissing.Tables.Remove("Bots");
            Assert.False(GameDataHooks.CrmFingerprint(allMissing).TableCountOnly);
            // Build 40 review: plurals.
            PrintDatabase one = PrintDb();
            one.Changer.TableChangers.RemoveAt(1);
            one.Tables["Weapons"].Rows = one.Tables["Weapons"].Rows.Take(1).ToArray();
            one.Tables["Weapons"].Fields = new[] { "Id" };
            one.Tables["Weapons"].Rows[0] = new object[] { "rifle" };
            Assert.Equal("1 CRM table of 3, 1 row, 1 cell hashed", GameDataHooks.CrmFingerprint(one).Describe());
            PrintDatabase missing = PrintDb();
            missing.Tables.Remove("Bots");
            Assert.Equal("2 CRM tables of 2, 3 rows, 9 cells hashed, 1 named table missing", GameDataHooks.CrmFingerprint(missing).Describe());
            Assert.Equal("MCVS_Meta", GameDataHooks.KindOf("Design/MCVS_Meta.xlsx"));
            Assert.Equal("MCVS_AI", GameDataHooks.KindOf("C:\\data\\MCVS_AI.xlsx"));
            Assert.Equal("?", GameDataHooks.KindOf(null));
        }

        /// <summary>
        /// Build 40: outside a bot room every new per-user database gets one fingerprint line (at most 16 per process), timed and
        /// counted on the status line; the hook never throws on a foreign object.
        /// </summary>
        [Fact]
        public void ANewDatabaseOutsideABotRoomGetsAFingerprintLine()
        {
            var lines = new List<string>();
            GameDataHooks.Reset();
            GameDataHooks.Configure(lines.Add);
            try
            {
                GameDataHooks.CrmDatabaseLoaded(PrintDb());
                GameDataHooks.CrmDatabaseLoaded(null);
                GameDataHooks.CrmDatabaseLoaded(new object());   // no File, Tables or Changer: nothing, no exception
                Assert.Single(lines);
                Assert.Matches(new Regex(@"^crm tables: Design/MCVS_Meta\.xlsx: CRM fingerprint f889a5ef after its load \(a new per-user database outside a bot room, " +
                                         @"before the first one: the player's at the start; 2 CRM tables of 3, 5 rows, 11 cells hashed; \d+\.\d ms; embedded\.crm\.batchNewDatabase false, " +
                                         @"embedded\.crm\.indexedApply false\)$"), lines[0]);
                for (int i = 0; i < 20; i++) GameDataHooks.CrmDatabaseLoaded(PrintDb());
                Assert.Equal(GameDataHooks.CrmFingerprintLineLimit, lines.Count);
                // Build 40 review: past the line limit nothing is hashed any more (the budget is checked first); counted.
                Assert.Equal(GameDataHooks.CrmFingerprintLineLimit, GameDataHooks.CrmFingerprintCount);
                // Build 41: compared by content against table count only; the cells are the total (not inside "longest").
                Assert.Matches(new Regex(@"; crm fingerprints: 16 \(16 outside bot rooms, 0 in them, 5 outside bot rooms not hashed: past the 16-line limit\), " +
                                         @"16 compared by content, 0 by table count only, \d+\.\d ms in all, 176 cells \(longest \d+\.\d ms\)"), GameDataHooks.Describe());
                Assert.Contains("crm fingerprint 5 (at most 16)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Configure(null);
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 40: the cost of one fingerprint on a database shaped like the tester's MCVS_Meta (29 CRM tables of 541; the sizes of
        /// the CRM tables are not in the logs: 29 x 120 rows x 15 cells, 52,200 cells, an assumption). Measured here (.NET 8 on the
        /// development machine), printed; the phone's cost is printed by the device's own lines. Also: the cell limit.
        /// </summary>
        [Fact]
        public void TheFingerprintsCostIsMeasuredAndBounded()
        {
            var db = new PrintDatabase { Changer = new Changer() };
            var r = new Random(40);
            for (int t = 0; t < 541; t++)
            {
                string name = "T" + t;
                int rows = t < 29 ? 120 : 30;
                var table = new Table { Fields = Enumerable.Range(0, 15).Select(f => "F" + f).ToArray(), Rows = new object[rows][] };
                for (int i = 0; i < rows; i++)
                {
                    table.Rows[i] = Enumerable.Range(0, 15).Select(f => f % 3 == 0 ? (object)("text" + r.Next(1000)) : f % 3 == 1 ? (object)(double)r.Next(100) : r.Next(5)).ToArray();
                }
                db.Tables[name] = table;
                if (t < 29) db.Changer.TableChangers.Add(new TableChanger { TableName = name });
            }
            GameDataHooks.CrmFingerprint(db);   // warm-up (the reflection caches, the JIT)
            const int runs = 50;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            GameDataHooks.CrmPrint print = default(GameDataHooks.CrmPrint);
            for (int i = 0; i < runs; i++) print = GameDataHooks.CrmFingerprint(db);
            watch.Stop();
            double ms = watch.Elapsed.TotalMilliseconds / runs;
            Assert.Equal(52200, print.Cells);
            Console.WriteLine("CRM fingerprint of a Meta-shaped database (29 tables, 52,200 cells): " + ms.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) +
                              " ms on this machine, " + (ms * 1e6 / print.Cells).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ns per cell");
            // The limit: past it only the row lengths are hashed, and the line says so.
            var big = new PrintDatabase { Changer = new Changer() };
            big.Tables["Big"] = new Table { Fields = new[] { "A" }, Rows = Enumerable.Range(0, GameDataHooks.CrmFingerprintCellLimit + 10).Select(i => new object[] { (long)i }).ToArray() };
            big.Changer.TableChangers.Add(new TableChanger { TableName = "Big" });
            GameDataHooks.CrmPrint capped = GameDataHooks.CrmFingerprint(big);
            Assert.True(capped.Capped);
            Assert.Equal(GameDataHooks.CrmFingerprintCellLimit, capped.Cells);
            Assert.EndsWith("(capped at 250000 cells)", capped.Describe());
        }
    }
}
