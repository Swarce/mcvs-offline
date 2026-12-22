using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using McvsOffline.Patcher.Patches;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// <see cref="GameDataHooks.BotSpawnMark"/> and <see cref="GameDataHooks.BotProfileKey"/> (patch 'botspawn', build 35) on their
    /// own: the marks the patched <c>CloseRoom</c>, <c>SpawnBot</c>, <c>CreateBotWithProfile</c> and <c>GetProfileTemplate</c> make
    /// (in the order the patched IL makes them), the room's line, the slow-bot lines and their limits, marks of another thread or
    /// without a room, a room that never ended, the CRM restores counted inside a room, the key (a look-alike section with the
    /// game's protected <c>ProfileString</c>), the switch and the <c>@layers</c> scan. RealBotSpawnPatchTests runs the same code
    /// from the real patched Game.dll.
    /// </summary>
    [Collection("GameHooks")]
    public class BotSpawnHookTests : IDisposable
    {
        private readonly List<string> lines = new List<string>();

        public BotSpawnHookTests()
        {
            GameDataHooks.Reset();
            GameDataHooks.Configure(l => { lock (lines) lines.Add(l); });
        }

        public void Dispose()
        {
            GameDataHooks.Configure(null);
            GameDataHooks.Reset();
        }

        /// <summary>The game's section shape: ProfileSection's protected abstract text, the gameProfile's override over a field.</summary>
        public abstract class ProfileSection
        {
            protected abstract string ProfileString { get; set; }
        }

        public sealed class GameProfileSection : ProfileSection
        {
            private string profileString;

            public GameProfileSection(string text)
            {
                profileString = text;
            }

            protected override string ProfileString
            {
                get { return profileString; }
                set { profileString = value; }
            }

            public void Set(string text)
            {
                profileString = text;
            }
        }

        private static void Mark(int point)
        {
            GameDataHooks.BotSpawnMark(point);
        }

        /// <summary>The marks of one bot as the patched IL makes them, with the template's marks of a read and its copy (first bot) or a copy.</summary>
        private static void Bot(bool first, Action insideProfileObject = null, Action insideSignatureLists = null)
        {
            Mark(BotSpawnPatch.MarkBotBegin);
            Mark(BotSpawnPatch.MarkCreate);
            Mark(BotSpawnPatch.MarkPlayerObject);
            Mark(BotSpawnPatch.MarkCreateRest);
            Mark(BotSpawnPatch.MarkTemplate);
            if (first)
            {
                Mark(BotSpawnPatch.MarkTemplateRead);
                Mark(BotSpawnPatch.MarkTemplateCheck);
            }
            Mark(BotSpawnPatch.MarkTemplateCopy);
            Mark(BotSpawnPatch.MarkCreateRest);
            Mark(BotSpawnPatch.MarkProfileObject);
            insideProfileObject?.Invoke();
            Mark(BotSpawnPatch.MarkCreateRest);
            Mark(BotSpawnPatch.MarkFedId);              // build 38
            Mark(BotSpawnPatch.MarkCreateRest);
            Mark(BotSpawnPatch.MarkInitPlayer);
            Mark(BotSpawnPatch.MarkCreateRest);
            Mark(BotSpawnPatch.MarkSignatures);
            Mark(BotSpawnPatch.MarkSignatureLists);     // build 38: in place of the CreateRest after AllSignatures
            insideSignatureLists?.Invoke();
            Mark(BotSpawnPatch.MarkCreateRest);
            Mark(BotSpawnPatch.MarkPlayerFinish);
            Mark(BotSpawnPatch.MarkProfileFinish);
            Mark(BotSpawnPatch.MarkInitBot);
            Mark(BotSpawnPatch.MarkListChanged);
            Mark(BotSpawnPatch.MarkCreateRest);
            Mark(BotSpawnPatch.MarkBotEnd);
        }

        private string RoomLine()
        {
            lock (lines) return Assert.Single(lines, l => l.StartsWith("bots: CloseRoom ", StringComparison.Ordinal) && l.Contains(" spawned "));
        }

        [Fact]
        public void ThePatchesPointsAreTheHooksPoints()
        {
            var patch = typeof(BotSpawnPatch).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral && f.FieldType == typeof(int) && f.Name.StartsWith("Mark", StringComparison.Ordinal))
                                              .ToDictionary(f => f.Name.Substring(4), f => (int)f.GetRawConstantValue());
            var hooks = typeof(GameDataHooks).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral && f.Name.StartsWith("BotMark", StringComparison.Ordinal) && f.Name != "BotMarkCount")
                                             .ToDictionary(f => f.Name.Substring(7), f => (int)f.GetRawConstantValue());
            Assert.Equal(24, patch.Count);
            Assert.Equal(patch.Count, hooks.Count);
            Assert.Equal(24, GameDataHooks.BotMarkCount);
            // The same numbers under the same names (the hooks say InitBot where the patch says InitBot, and so on).
            foreach (var kv in patch) Assert.True(hooks.ContainsKey(kv.Key) && hooks[kv.Key] == kv.Value, "Mark" + kv.Key + " = " + kv.Value);
            Assert.Equal(Enumerable.Range(0, 24), patch.Values.OrderBy(v => v));
        }

        /// <summary>
        /// Build 38: the two new phases inside "the rest of CreateBotWithProfile" (the FedId set, and the three signature lists after
        /// AllSignatures, where a generated bot's first profile database is likely built) are on the room's line; a status written
        /// in the middle of the room says the room is in progress; the watchdog's context names the room, the bot and the phase.
        /// </summary>
        [Fact]
        public void TheFedIdAndTheSignatureListsAreTimedAndAMidRoomStatusAndStallSaySo()
        {
            Func<int, bool> generated = GameDataHooks.BotRoomGenerated;
            GameDataHooks.BotRoomGenerated = null;
            try
            {
                FedIdAndSignatureLists();
            }
            finally
            {
                GameDataHooks.BotRoomGenerated = generated;
            }
        }

        private void FedIdAndSignatureLists()
        {
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkLoop);
            string mid = null, context = null;
            for (int i = 0; i < 3; i++)
                Bot(i == 0, null, () =>
                {
                    Thread.Sleep(20);
                    if (i == 1)
                    {
                        mid = GameDataHooks.Describe();
                        context = GameDataHooks.SpawnContext();
                    }
                });
            Mark(BotSpawnPatch.MarkBalance);
            Mark(BotSpawnPatch.MarkRoomEnd);
            string line = RoomLine();
            Assert.Contains("the three GetSignature*List calls and their picks ", line);
            // Build 39: the FedId phase is near 0 ms here, under the line's floor for a phase: named with its count, not left out
            // (the build-38 checklist expected it on the line).
            Assert.Contains(", under 0.05 ms: ", line);
            Assert.Contains("the profile's FedId (set by reflection) (3)", line.Substring(line.IndexOf(", under 0.05 ms: ", StringComparison.Ordinal)));
            int perPhase = line.IndexOf("; per phase, all bots together (", StringComparison.Ordinal);
            Assert.StartsWith("the three GetSignature*List calls and their picks ", line.Substring(line.IndexOf("): ", perPhase, StringComparison.Ordinal) + 3));
            Assert.Contains(" (CloseRoom 1 in progress: its bots so far are counted, its time is not)", mid);
            Assert.Equal("inside CloseRoom 1's bot spawn (bot 2 so far, now in: the three GetSignature*List calls and their picks; embedded.bots.fastSpawn true): " +
                         "the bots' spawn, timed on the room's 'bots: CloseRoom' line", context);
            Assert.DoesNotContain("in progress", GameDataHooks.Describe());
            Assert.Null(GameDataHooks.SpawnContext());
        }

        [Fact]
        public void ARoomOfSevenBotsGetsOneLineWithEveryPhase()
        {
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkLoop);
            for (int i = 0; i < 7; i++) Bot(i == 0, () => Thread.Sleep(i == 2 ? 30 : 2));
            Mark(BotSpawnPatch.MarkBalance);
            Mark(BotSpawnPatch.MarkRoomEnd);
            string line = RoomLine();
            Assert.StartsWith("bots: CloseRoom 1 spawned 7 bots in ", line);
            Assert.Contains(" on thread ", line);
            Assert.Contains("; profile template: 1 read (", line);
            Assert.Contains(", 1 check (", line);
            Assert.Contains(", 7 copies of the shared read (", line);
            Assert.Contains("embedded.bots.fastSpawn: the bots share one read, each gets its own copy", line);
            // The profile object (the slept phase) is the longest, first, with its 7 entries.
            int perPhase = line.IndexOf("; per phase, all bots together (", StringComparison.Ordinal);
            Assert.True(perPhase > 0);
            Assert.StartsWith("the profile object (AddGameObject from the template) ", line.Substring(line.IndexOf("): ", perPhase, StringComparison.Ordinal) + 3));
            Assert.Contains("the profile object (AddGameObject from the template) ", line);
            Assert.Contains(" ms (7)", line);
            Assert.Contains("; outside the bots: before the loop (RemoveExtraHumans, UpdateBotsWithRoomInfo) ", line);
            Assert.Contains(", the loop itself (Bots.Count) ", line);
            Assert.Contains(", BalanceTeams ", line);
            Assert.Contains("; inside these: CRM table restores 0 (0.0 ms), CRM file parses 0 (0.0 ms); CRM applies 0 full (0.0 ms; 0 cells, 0 rows walked, 0 cells by index), " +
                            "changer sets applied 0 (0 other cells: the game reloads, 0 the same cells: kept); new per-user databases 0 (batching off), per bot 0.0 applies (0.0 ms), " +
                            "0 cells, 0 rows walked, 0.0 restores; embedded.crm.batchNewDatabase false, embedded.crm.indexedApply false; CRM fingerprints of the bots: only in the " +
                            "diagnostics mode; GC gen0 +", line);
            Assert.Contains(" during it; a bot ", line);
            Assert.Contains(" on average, the slowest bot 3 (", line);
            Assert.EndsWith("(patch 'botspawn')", line);
            Assert.DoesNotContain("no end seen", line);
            string status = GameDataHooks.Describe();
            Assert.Contains("; bot spawns: 1 CloseRoom, 7 bots, ", status);
            Assert.Contains("profile template reads 1, copies of the shared read 7; embedded.bots.fastSpawn true", status);
        }

        [Fact]
        public void BeforeAnyRoomTheStatusSaysSoAndMarksWithoutARoomOrOnAnotherThreadAreIgnored()
        {
            Assert.Contains("; bot spawns: none timed yet (no CloseRoom yet, or no 'botspawn' patch); embedded.bots.fastSpawn true", GameDataHooks.Describe());
            Bot(true);                                         // a bot spawned outside CloseRoom (FillWithBots, a training room)
            Mark(BotSpawnPatch.MarkRoomEnd);
            Assert.Empty(lines);
            Assert.Contains("; bot spawns: none timed yet", GameDataHooks.Describe());
            Mark(BotSpawnPatch.MarkRoomBegin);
            var other = new Thread(() => { Bot(true); Mark(BotSpawnPatch.MarkRoomEnd); });
            other.Start();
            other.Join();
            Assert.Empty(lines);                               // the other thread's marks: no bot, no end
            Bot(true);
            Mark(BotSpawnPatch.MarkRoomEnd);
            Assert.StartsWith("bots: CloseRoom 1 spawned 1 bot in ", RoomLine());
            Mark(-1);
            Mark(GameDataHooks.BotMarkCount);                  // out of range: ignored, never throws
        }

        [Fact]
        public void ARoomThatNeverEndedGetsItsLineAtTheNextRoomUpToItsLastMark()
        {
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkLoop);
            Bot(true);
            Mark(BotSpawnPatch.MarkBotBegin);                  // the second bot threw (no BotEnd, no RoomEnd)
            Thread.Sleep(40);
            Mark(BotSpawnPatch.MarkRoomBegin);
            string first;
            lock (lines) first = Assert.Single(lines);
            Assert.StartsWith("bots: CloseRoom 1 spawned 2 bots in ", first);
            Assert.Contains(" up to its last mark (no end seen: the next CloseRoom began first; an exception in the loop?)", first);
            Bot(false);
            Mark(BotSpawnPatch.MarkRoomEnd);
            string second;
            lock (lines) second = lines[1];
            Assert.StartsWith("bots: CloseRoom 2 spawned 1 bot in ", second);
            Assert.DoesNotContain("no end seen", second);
            Assert.Contains("; bot spawns: 2 CloseRooms, 2 bots, ", GameDataHooks.Describe());   // a bot that never ended is not timed
        }

        /// <summary>
        /// Review fix: CloseRoom's catch (RoomFailed) ends the room at once with a line that says so; later marks and keys of that
        /// thread are outside a room (a FillWithBots bot is neither timed into it nor given a key), and a catch without a room
        /// (an exception before the bot spawns, or after the room ended) does nothing.
        /// </summary>
        [Fact]
        public void CloseRoomsCatchEndsTheRoomThatThrew()
        {
            var section = new GameProfileSection("{\"$default\":{}}");
            Mark(BotSpawnPatch.MarkRoomFailed);                // no room: ignored
            Assert.Empty(lines);
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkLoop);
            Bot(true);
            Mark(BotSpawnPatch.MarkBotBegin);                  // the second bot threw: CloseRoom's catch runs
            Assert.NotNull(GameDataHooks.BotProfileKey(section));
            Mark(BotSpawnPatch.MarkRoomFailed);
            string line = RoomLine();
            Assert.StartsWith("bots: CloseRoom 1 spawned 2 bots in ", line);
            Assert.Contains(" up to an exception the game caught in CloseRoom (its catch ran before the room's end: the loop or BalanceTeams threw)", line);
            Assert.DoesNotContain("no end seen", line);
            Assert.Null(GameDataHooks.BotProfileKey(section));  // no room any more
            Bot(true);                                         // FillWithBots later: not timed
            Mark(BotSpawnPatch.MarkRoomEnd);
            Mark(BotSpawnPatch.MarkRoomFailed);
            RoomLine();                                        // still one line
            Assert.Contains("; bot spawns: 1 CloseRoom, 1 bot, ", GameDataHooks.Describe());   // the bot that threw is not timed; build 41: singular
        }

        [Fact]
        public void ASlowBotGetsALineOfItsOwnAtMostThreePerRoom()
        {
            GameDataHooks.SlowBotThresholdMs = 15;
            Mark(BotSpawnPatch.MarkRoomBegin);
            for (int i = 0; i < 5; i++) Bot(i == 0, () => Thread.Sleep(20));
            Bot(false);
            Mark(BotSpawnPatch.MarkRoomEnd);
            List<string> slow;
            lock (lines) slow = lines.Where(l => l.Contains(", bot ") && l.Contains(" took ")).ToList();
            Assert.Equal(3, slow.Count);
            Assert.StartsWith("bots: CloseRoom 1, bot 1 took ", slow[0]);
            Assert.Contains(" (15 ms or more): the profile object (AddGameObject from the template) ", slow[0]);
            Assert.StartsWith("bots: CloseRoom 1, bot 3 took ", slow[2]);
            Assert.StartsWith("bots: CloseRoom 1 spawned 6 bots", RoomLine());
        }

        [Fact]
        public void TheLinesAreBoundedPerProcess()
        {
            for (int r = 0; r < GameDataHooks.BotRoomLineLimit + 5; r++)
            {
                Mark(BotSpawnPatch.MarkRoomBegin);
                Bot(true);
                Mark(BotSpawnPatch.MarkRoomEnd);
            }
            lock (lines) Assert.Equal(GameDataHooks.BotRoomLineLimit, lines.Count);
            Assert.Contains("; bot spawns: " + (GameDataHooks.BotRoomLineLimit + 5) + " CloseRooms, ", GameDataHooks.Describe());
        }

        [Fact]
        public void CrmRestoresAndParsesOnTheRoomsThreadCountForTheRoom()
        {
            GameDataHooks.BotRoomCrm(System.Diagnostics.Stopwatch.Frequency / 100, true);   // no room: not counted
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkBotBegin);
            for (int i = 0; i < 4; i++) GameDataHooks.BotRoomCrm(System.Diagnostics.Stopwatch.Frequency / 100, true);
            GameDataHooks.BotRoomCrm(System.Diagnostics.Stopwatch.Frequency / 50, false);
            var other = new Thread(() => GameDataHooks.BotRoomCrm(System.Diagnostics.Stopwatch.Frequency, true));
            other.Start();
            other.Join();
            Mark(BotSpawnPatch.MarkBotEnd);
            Mark(BotSpawnPatch.MarkRoomEnd);
            Assert.Contains("; inside these: CRM table restores 4 (40.0 ms), CRM file parses 1 (20.0 ms); ", RoomLine());
        }

        [Fact]
        public void TheKeyIsTheSectionsOwnTextOnlyInsideARoomOnItsThreadWithTheSwitchOn()
        {
            string text = "{\"@version\":\"0.1\",\"$default\":{\"@type\":\"GameObject\",\"a\":1}}";
            var section = new GameProfileSection(text);
            Assert.Null(GameDataHooks.BotProfileKey(section));                // no room
            Mark(BotSpawnPatch.MarkRoomBegin);
            Assert.Same(text, GameDataHooks.BotProfileKey(section));          // the very string GetTemplate reads
            object fromOtherThread = "unset";
            var other = new Thread(() => fromOtherThread = GameDataHooks.BotProfileKey(section));
            other.Start();
            other.Join();
            Assert.Null(fromOtherThread);
            Assert.Null(GameDataHooks.BotProfileKey(null));
            Assert.Null(GameDataHooks.BotProfileKey(new object()));           // no ProfileString: the game's read
            Assert.Null(GameDataHooks.BotProfileKey(new GameProfileSection(null)));
            Assert.Null(GameDataHooks.BotProfileKey(new GameProfileSection("")));
            string changed = text.Replace("1", "2");
            section.Set(changed);
            Assert.Same(changed, GameDataHooks.BotProfileKey(section));
            // A read with a declared base (the patched IL marks it refused): that text is read by every bot of the room.
            Mark(BotSpawnPatch.MarkTemplateRefused);
            Assert.Null(GameDataHooks.BotProfileKey(section));
            section.Set(text);
            Assert.Same(text, GameDataHooks.BotProfileKey(section));
            // @layers: the game's read.
            section.Set("{\"@version\":\"0.1\",\"@layers\":[\"x\"],\"$default\":{}}");
            Assert.Null(GameDataHooks.BotProfileKey(section));
            // The switch off: the game's read, counted.
            GameDataHooks.ConfigureBotSpawn(false);
            Assert.False(GameDataHooks.FastSpawn);
            section.Set(text);
            Assert.Null(GameDataHooks.BotProfileKey(section));
            Mark(BotSpawnPatch.MarkRoomEnd);
            Assert.Null(GameDataHooks.BotProfileKey(section));
            string status = GameDataHooks.Describe();
            Assert.Contains(", reads not kept (a declared base) 1, texts not kept (@layers) 1, bots read with the switch off 1; embedded.bots.fastSpawn false", status);
            GameDataHooks.ConfigureBotSpawn(true);
            Assert.True(GameDataHooks.FastSpawn);
        }

        [Theory]
        [InlineData("{\"@version\":\"0.1\",\"$default\":{\"@type\":\"GameObject\",\"/Profile\":{\"@type\":\"Game.PlayerProfileComponent\",\"Mail\":\"a@b.c\"}}}", false)]
        [InlineData("{\"@version\":\"0.1\",\"$default\":{\"@layer\":\"x\",\"@base\":\"$b\"}}", false)]
        [InlineData("{\"@version\":\"0.1\",\"@layers\":[],\"$default\":{}}", true)]
        [InlineData("{\"$default\":{},\"@layers\":[\"a\"]}", true)]
        [InlineData("{\"@lay\\u0065rs\":[],\"$default\":{}}", true)]
        [InlineData("{\"\\u0040layers\":[],\"$default\":{}}", true)]
        [InlineData("{\"\\U0040layers\":[],\"$default\":{}}", true)]
        [InlineData("{\"$default\":{\"Name\":\"@layers\"}}", true)]
        [InlineData("{\"$default\":{\"Name\":\"me@home \\\"x\\\"\"}}", true)]
        [InlineData("{\"$default\":{\"@layersX\":1,\"@Layers\":2}}", false)]
        [InlineData("{'@version':'0.1','@layers':['x'],'$default':{}}", true)]      // review fix: single-quoted names (JsonTextReader takes them)
        [InlineData("{'@lay\\u0065rs':[],'$default':{}}", true)]
        [InlineData("{\"$default\":{\"Name\":\"it's @home\",\"@Mail\":'a'}}", false)]
        [InlineData("@", false)]
        [InlineData("", false)]
        public void LayersAreFoundInEverySpellingTheJsonReaderAccepts(string text, bool layers)
        {
            Assert.Equal(layers, GameDataHooks.DeclaresLayers(text));
        }

        public sealed class LookAlikeDatabase
        {
            public string File { get; set; } = "Design/MCVS_Meta.xlsx";
        }

        /// <summary>
        /// Build 39: the room's line has the CRM work apart from the row copies: the full applies and their time, the cells looked up,
        /// the rows the game's scans walked, the new per-user databases and the per-bot averages; work on another thread does not count.
        /// </summary>
        [Fact]
        public void TheRoomLineHasTheCrmAppliesCellsRowsAndNewDatabasesPerRoomAndPerBot()
        {
            var rows = new object[10][];
            for (int i = 0; i < rows.Length; i++) rows[i] = new object[] { "k" + i, 1L };
            string[] fields = { "Id", "Value" };
            Action applyOnce = () =>
            {
                GameDataHooks.CrmApplyBegin();
                GameDataHooks.CrmTableApplyBegin();
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Id", "k3", 1));   // the switch off: the game's scan
                GameDataHooks.CrmRowScanned(rows, rows[3]);                                 // it walked 4 rows
                Assert.Equal(-2, GameDataHooks.CrmRowFor(fields, rows, "Id", "nope", 1));
                GameDataHooks.CrmRowScanned(rows, null);                                    // all 10
                Thread.Sleep(5);
                GameDataHooks.CrmApplyEnd();
            };
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkLoop);
            for (int b = 0; b < 2; b++)
            {
                Bot(b == 0, null, () =>
                {
                    Assert.False(GameDataHooks.CrmBatchBegin(new LookAlikeDatabase(), (Action<object>)(o => { })));   // the switch off: counted only
                    applyOnce();
                    applyOnce();
                });
            }
            var other = new Thread(() => applyOnce());
            other.Start();
            other.Join();
            Mark(BotSpawnPatch.MarkBalance);
            Mark(BotSpawnPatch.MarkRoomEnd);
            string line = RoomLine();
            Assert.Contains("; CRM applies 4 full (", line);
            // Build 41: the room's longest apply (no restore, parse or batch named its database here; the switch off: scanned).
            Assert.Matches(new Regex(@" ms; 8 cells, 56 rows walked, 0 cells by index\), the longest \d+\.\d ms \(a database not known, bot [12]; 2 cells, 14 rows walked, " +
                                     @"scanned, no cell by index; (no GC during it|GC gen0 \+\d+(, gen1 \+\d+)?(, gen2 \+\d+)? during it)\), changer sets applied 0 \(0 other cells: the game reloads, " +
                                     @"0 the same cells: kept\); new per-user databases 2 \(batching off\), per bot 2\.0 applies \("), line);
            Assert.Contains("), 4 cells, 28 rows walked, 0.0 restores; embedded.crm.batchNewDatabase false, embedded.crm.indexedApply false; CRM fingerprints of the " +
                            "bots: only in the diagnostics mode; GC gen0 +", line);
            lock (lines) Assert.DoesNotContain(lines, l => l.StartsWith("crm tables: CloseRoom ", StringComparison.Ordinal));   // no line was dropped
            string status = GameDataHooks.Describe();
            Assert.Contains("; crm applies: 5 full (", status);
            Assert.Contains("10 cells looked up, 70 rows walked, 0 cells by index (0 index maps); the longest apply ", status);
            Assert.Contains(" full applies, the longest ", status);
            Assert.Matches(new Regex(@"; this start: \d+ of 20 ms or more; changer sets applied 0; "), status);
            // Build 41 (the tester's build-40 report, 6.6): with batching off, "(batching off)" instead of counts that are 0 by definition.
            Assert.Contains("; changer sets applied 0; new per-user databases 2, batches 0 (batching off); embedded.crm.batchNewDatabase false, " +
                            "embedded.crm.indexedApply false", status);
            Assert.DoesNotContain("not batched", status);
        }

        /// <summary>
        /// Build 41 (the tester's build-40 report, 6.9: a pair of databases after each room said "whose is not known"): the game's key
        /// of a new database ("path@credential", in <c>PerUserDatabase.databases</c>) is compared with the ones of the player's
        /// databases at the start and the bots' in the rooms (also outside the diagnostics mode); the credential is never written.
        /// Synthetic credentials.
        /// </summary>
        [Fact]
        public void ADatabaseAfterARoomIsThePlayersOrABotsByItsCredential()
        {
            var made = new List<string>();
            Func<string, string, GameDataHooksTests.PrintDatabase> db = (file, credential) =>
            {
                var d = new GameDataHooksTests.PrintDatabase { File = file };
                PerUserDatabase.Add(file + "@" + credential, d);
                made.Add(file + "@" + credential);
                return d;
            };
            try
            {
                // At the start: the player's databases (their credential is noted).
                GameDataHooks.CrmDatabaseLoaded(db("Design/MCVS_Meta.xlsx", "anonymous:synthetic-player"));
                // A room of two bots, each with a new database (the batch hook sees it; no fingerprint outside the diagnostics mode).
                Mark(BotSpawnPatch.MarkRoomBegin);
                Mark(BotSpawnPatch.MarkLoop);
                for (int b = 1; b <= 2; b++)
                {
                    int bot = b;
                    Bot(b == 1, null, () => GameDataHooks.CrmBatchBegin(db("Design/MCVS_AI.xlsx", "bot:synthetic-" + bot), null));
                }
                Mark(BotSpawnPatch.MarkBalance);
                Mark(BotSpawnPatch.MarkRoomEnd);
                Assert.Contains("new per-user databases 2 (batching off)", RoomLine());
                lock (lines) lines.Clear();
                // After the room: the player's, a bot's, another credential, and a database the game's map does not have.
                GameDataHooks.CrmDatabaseLoaded(db("Design/MCVS_Gameplay.xlsx", "anonymous:synthetic-player"));
                GameDataHooks.CrmDatabaseLoaded(db("Design/MCVS_Gameplay.xlsx", "bot:synthetic-2"));
                GameDataHooks.CrmDatabaseLoaded(db("Design/MCVS_Gameplay.xlsx", "someone:else"));
                GameDataHooks.CrmDatabaseLoaded(new GameDataHooksTests.PrintDatabase());
                List<string> got;
                lock (lines) got = lines.ToList();
                Assert.Equal(4, got.Count);
                Assert.Contains("outside a bot room, after 1 bot room: the player's (the credential of the player's databases at the start); ", got[0]);
                Assert.Contains("outside a bot room, after 1 bot room: a bot's (the credential of a bot's database in a bot room); ", got[1]);
                Assert.Contains("outside a bot room, after 1 bot room: whose is not known (its credential is neither the player's at the start nor a bot's in a room); ", got[2]);
                Assert.Contains("outside a bot room, after 1 bot room: whose is not known; ", got[3]);
                Assert.All(got, l => Assert.DoesNotContain("synthetic", l));
                Assert.All(got, l => Assert.DoesNotContain("someone:else", l));
                Assert.Equal("Design/MCVS_Gameplay.xlsx@someone:else", GameDataHooks.PerUserKeyOf(PerUserDatabase.Get("Design/MCVS_Gameplay.xlsx@someone:else")));
                Assert.Null(GameDataHooks.PerUserKeyOf(new GameDataHooksTests.PrintDatabase()));
                Assert.Null(GameDataHooks.PerUserKeyOf(null));
            }
            finally
            {
                foreach (string key in made) PerUserDatabase.Remove(key);
            }
        }

        /// <summary>
        /// Build 40: with the bots' fingerprints on (the diagnostics mode) each bot's new per-user database is hashed after its handlers
        /// and the room's line lists, per kind, the distinct fingerprints and how many bots share each, with their cost; no line per
        /// database inside the room; off (outside the diagnostics mode) they are counted as not hashed. The status counts both.
        /// </summary>
        [Fact]
        public void TheRoomLineHasTheBotsCrmFingerprintsPerKindInTheDiagnosticsMode()
        {
            GameDataHooks.ConfigureCrmFingerprints(true);
            try
            {
                Mark(BotSpawnPatch.MarkRoomBegin);
                Mark(BotSpawnPatch.MarkLoop);
                for (int b = 0; b < 3; b++)
                {
                    int bot = b;
                    Bot(b == 0, null, () =>
                    {
                        var meta = new GameDataHooksTests.PrintDatabase();
                        meta.Tables["Weapons"] = new GameDataHooksTests.Table { Fields = new[] { "Id" }, Rows = new[] { new object[] { bot == 2 ? "odd" : "rifle" } } };
                        meta.Changer = new GameDataHooksTests.Changer();
                        meta.Changer.TableChangers.Add(new GameDataHooksTests.TableChanger { TableName = "Weapons" });
                        GameDataHooks.CrmDatabaseLoaded(meta);
                        GameDataHooks.CrmDatabaseLoaded(new GameDataHooksTests.PrintDatabase { File = "Design/MCVS_AI.xlsx" });
                    });
                }
                Mark(BotSpawnPatch.MarkBalance);
                Mark(BotSpawnPatch.MarkRoomEnd);
                string line = RoomLine();
                // Build 41: the AI databases have no CRM cells: in the group of their own, after the ones compared by content.
                Assert.Matches(new Regex(@"; CRM fingerprints \(6 databases, \d+\.\d ms left out of the room's times above, 3 cells hashed\): MCVS_Meta 2 different: [0-9a-f]{8} \(2 bots\), " +
                                         @"[0-9a-f]{8} \(1 bot\); table count only \(no CRM cells, nothing to compare\): MCVS_AI [0-9a-f]{8} \(3 bots\); GC gen0 \+"), line);
                lock (lines) Assert.DoesNotContain(lines, l => l.Contains("CRM fingerprint ") && l.StartsWith("crm tables: ", StringComparison.Ordinal));
                Assert.Contains("; crm fingerprints: 6 (0 outside bot rooms, 6 in them), 3 compared by content, 3 by table count only, ", GameDataHooks.Describe());
                // Build 40 review: a new database outside a room after a room: its origin is not known (not "the player's").
                GameDataHooks.CrmDatabaseLoaded(new GameDataHooksTests.PrintDatabase());
                lock (lines) Assert.Contains(lines, l => l.StartsWith("crm tables: Design/MCVS_Meta.xlsx: CRM fingerprint ", StringComparison.Ordinal) &&
                                                         l.Contains(" after its load (a new per-user database outside a bot room, after 1 bot room: whose is not known; table count only (no CRM cells: 0 tables), nothing to compare; "));
                // Outside the diagnostics mode: not hashed in a room, counted.
                lock (lines) lines.Clear();
                GameDataHooks.ConfigureCrmFingerprints(false);
                Mark(BotSpawnPatch.MarkRoomBegin);
                Mark(BotSpawnPatch.MarkLoop);
                Bot(true, null, () => GameDataHooks.CrmDatabaseLoaded(new GameDataHooksTests.PrintDatabase()));
                Mark(BotSpawnPatch.MarkBalance);
                Mark(BotSpawnPatch.MarkRoomEnd);
                Assert.Contains("; CRM fingerprints of the bots: only in the diagnostics mode; GC gen0 +", RoomLine());
                Assert.Contains("; crm fingerprints: 7 (1 outside bot rooms, 6 in them, 1 bot database not hashed: only in the diagnostics mode), ", GameDataHooks.Describe());

                // Build 40 review: the fingerprints' time is left out of the room's times (its total, its phases, the bot's own
                // time), so a diagnostics-mode room line stays comparable with build 39's: a bot whose only work is a big fingerprint.
                lock (lines) lines.Clear();
                GameDataHooks.ConfigureCrmFingerprints(true);
                var big = new GameDataHooksTests.PrintDatabase { Changer = new GameDataHooksTests.Changer() };
                big.Tables["Big"] = new GameDataHooksTests.Table { Fields = new[] { "A", "B" }, Rows = Enumerable.Range(0, 120000).Select(i => new object[] { (long)i, i * 0.5 }).ToArray() };
                big.Changer.TableChangers.Add(new GameDataHooksTests.TableChanger { TableName = "Big" });
                Mark(BotSpawnPatch.MarkRoomBegin);
                Mark(BotSpawnPatch.MarkLoop);
                Bot(true, null, () => GameDataHooks.CrmDatabaseLoaded(big));
                Mark(BotSpawnPatch.MarkBalance);
                Mark(BotSpawnPatch.MarkRoomEnd);
                string bigLine = RoomLine();
                var total = Regex.Match(bigLine, @" spawned 1 bot in (\d+\.\d) ms ");
                var hashed = Regex.Match(bigLine, @"; CRM fingerprints \(1 database, (\d+\.\d) ms left out of the room's times above, 240000 cells hashed\)");
                Assert.True(total.Success && hashed.Success, bigLine);
                double totalMs = double.Parse(total.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                double hashedMs = double.Parse(hashed.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                Assert.True(hashedMs >= 0.5 && totalMs < hashedMs, bigLine);
            }
            finally
            {
                GameDataHooks.ConfigureCrmFingerprints(false);
            }
        }

        /// <summary>
        /// Build 41 (the tester's build-40 report, section 4 and 6.8: one apply of 35-96 ms per log hid among applies of about 2 ms): the
        /// room line and the status line name the longest full apply (its database, the bot, its cells and rows, indexed or scanned,
        /// the GCs during it); an apply of 20 ms or more gets a line with what came right before it, at most 8 per start, then one line
        /// says so; the status window's longest starts again at each status line, not at another description.
        /// </summary>
        [Fact]
        public void TheLongestApplyIsNamedAndASlowApplyGetsALine()
        {
            Action<int, bool> apply = (ms, collect) =>
            {
                GameDataHooks.CrmApplyBegin();
                if (collect) GC.Collect();
                Thread.Sleep(ms);
                GameDataHooks.CrmApplyEnd();
            };
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkLoop);
            Bot(true, null, () =>
            {
                GameDataHooks.CrmBatchEnd(new LookAlikeDatabase(), 4, true, false);   // the batch's end names the database of its one apply
                apply(60, true);
            });
            Bot(false, null, () => apply(1, false));
            Mark(BotSpawnPatch.MarkBalance);
            Mark(BotSpawnPatch.MarkRoomEnd);
            string line = RoomLine();
            Assert.Matches(new Regex(@"; CRM applies 2 full \(\d+\.\d ms; 0 cells, 0 rows walked, 0 cells by index\), the longest ([6-9]\d|\d{3,})\.\d ms \(MCVS_Meta, bot 1; " +
                                     @"0 cells, 0 rows walked, no cell looked up; GC gen0 \+[1-9]\d*(, gen1 \+\d+)?(, gen2 \+\d+)? during it\), changer sets applied 0 "), line);
            string slow;
            lock (lines) slow = Assert.Single(lines, l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
            Assert.Matches(new Regex(@"^crm tables: a full CRM apply took \d+\.\d ms \(20 ms or more, line 1 of at most 8 per start\): Design/MCVS_Meta\.xlsx, CloseRoom 1, bot 1, " +
                                     @"on thread .+; 0 cells, 0 rows walked, no cell looked up; GC gen0 \+[1-9].* during it; right before it: the end of a new per-user database's batch " +
                                     @"\(its one apply\), which ended \d+\.\d ms before it; no earlier full apply on this thread; no CRM fingerprint on this thread yet " +
                                     @"\(embedded\.crm\.batchNewDatabase false, embedded\.crm\.indexedApply false\); written after the room's line \(its time is not in the room's\)$"), slow);
            // Build 41 review: inside a room the line waits for the room's end, so its cost is not in the room's times.
            lock (lines) Assert.True(lines.IndexOf(slow) > lines.IndexOf(line));

            // The status: the start's longest, the window's (since the last status line), the slow count. A status line starts the next
            // window; a description that is not a status line (the page) does not.
            string status = GameDataHooks.DescribeStatus(true);
            Assert.Matches(new Regex(@"\(0 index maps\); the longest apply \d+\.\d ms \(MCVS_Meta, CloseRoom 1, bot 1; 0 cells, 0 rows walked, no cell looked up; GC gen0 \+[1-9][^)]*\); " +
                                     @"since the last status line: 2 full applies, the longest is the start's; this start: 1 of 20 ms or more; changer sets applied 0"), status);
            Assert.Contains("; since the last status line: no full apply; this start: 1 of 20 ms or more; ", GameDataHooks.DescribeStatus(true));
            apply(1, false);   // outside a room, after it; nothing named its database
            Assert.Contains("; since the last status line: 1 full apply, the longest ", GameDataHooks.Describe());
            Assert.Contains("; since the last status line: 1 full apply, the longest ", GameDataHooks.Describe());
            Assert.Contains(" (a database not known, outside a bot room, after 1 bot room; 0 cells, ", GameDataHooks.Describe());
            Assert.Contains("; the longest apply ", GameDataHooks.DescribeStatus(true));
            Assert.Contains(" (MCVS_Meta, CloseRoom 1, bot 1; ", GameDataHooks.Describe());   // the start's longest stays

            // Slow applies outside the room: what came before (another apply), then the limit and its one line.
            for (int i = 0; i < 9; i++) apply(21, false);
            lock (lines)
            {
                var slowLines = lines.Where(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal)).ToList();
                Assert.Equal(GameDataHooks.SlowApplyLineLimit, slowLines.Count);
                Assert.Contains("(20 ms or more, line 2 of at most 8 per start): a database not known, outside a bot room, after 1 bot room, on thread ", slowLines[1]);
                Assert.Contains("; right before it: another full apply, which ended ", slowLines[1]);
                Assert.Contains("; the previous full apply on this thread ended ", slowLines[1]);
                Assert.Contains("(20 ms or more, line 8 of at most 8 per start)", slowLines[7]);
                Assert.Single(lines, l => l == "crm tables: more than 8 full CRM applies of 20 ms or more this start: no more lines but for a new longest of the start " +
                                               "(the status line's 'crm applies' part has their count and the longest)");
                Assert.DoesNotContain("written after the room's line", slowLines[1]);   // outside a room: written at once
            }
            Assert.Contains("; this start: 10 of 20 ms or more; ", GameDataHooks.Describe());
            lock (lines) Assert.Equal(GameDataHooks.SlowApplyLineLimit + 1, lines.Count(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal) ||
                                                                                       l.StartsWith("crm tables: more than 8 ", StringComparison.Ordinal)));
            // Build 41 review (L2: the 96 ms apply came after 25 routine ones): past the limit, the start's new longest still gets a line.
            // Longer than the start's longest so far (the room's apply holds a GC.Collect, which can be long in a full test run).
            Match longestSoFar = Regex.Match(GameDataHooks.Describe(), @"; crm applies: \d+ full \([\d.]+ ms, longest ([\d.]+) ms\)");
            Assert.True(longestSoFar.Success);
            apply((int)double.Parse(longestSoFar.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) + 60, false);
            lock (lines)
            {
                string longest = lines.Last(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
                Assert.Contains("(20 ms or more, past the 8 lines per start: the start's longest so far): a database not known, outside a bot room, after 1 bot room, ", longest);
                Assert.Contains("; right before it: another full apply, which ended ", longest);
            }
            apply(21, false);   // past the limit and not the longest: no line
            lock (lines) Assert.Equal(GameDataHooks.SlowApplyLineLimit + 2, lines.Count(l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal) ||
                                                                                       l.StartsWith("crm tables: more than 8 ", StringComparison.Ordinal)));
            Assert.Contains("; this start: 12 of 20 ms or more; ", GameDataHooks.Describe());
        }

        /// <summary>
        /// Build 41 review: an apply on another thread while a room runs is named so (not "before the first one: at the start"), and its
        /// line is written at once (it is not in the room's times).
        /// </summary>
        [Fact]
        public void AnApplyOnAnotherThreadDuringARoomIsNamedSo()
        {
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkLoop);
            var other = new Thread(() =>
            {
                GameDataHooks.CrmApplyBegin();
                Thread.Sleep(25);
                GameDataHooks.CrmApplyEnd();
            });
            other.Start();
            other.Join();
            string slow;
            lock (lines) slow = Assert.Single(lines, l => l.StartsWith("crm tables: a full CRM apply took ", StringComparison.Ordinal));
            Assert.Contains("(20 ms or more, line 1 of at most 8 per start): a database not known, outside a bot room, on another thread while CloseRoom 1 runs, on thread ", slow);
            Assert.DoesNotContain("written after the room's line", slow);
            Mark(BotSpawnPatch.MarkBalance);
            Mark(BotSpawnPatch.MarkRoomEnd);
            Assert.Contains("; CRM applies 0 full (", RoomLine());
        }

        /// <summary>
        /// Build 41 (the tester's build-40 report, 6.4): a room whose fingerprinted databases all have no CRM cells lists them only in the
        /// table-count-only group.
        /// </summary>
        [Fact]
        public void ARoomWithOnlyTableCountFingerprintsSaysSo()
        {
            GameDataHooks.ConfigureCrmFingerprints(true);
            try
            {
                Mark(BotSpawnPatch.MarkRoomBegin);
                Mark(BotSpawnPatch.MarkLoop);
                Bot(true, null, () => GameDataHooks.CrmDatabaseLoaded(new GameDataHooksTests.PrintDatabase { File = "Design/MCVS_Gameplay.xlsx" }));
                Mark(BotSpawnPatch.MarkBalance);
                Mark(BotSpawnPatch.MarkRoomEnd);
                Assert.Matches(new Regex(@"; CRM fingerprints \(1 database, \d+\.\d ms left out of the room's times above, 0 cells hashed\): table count only " +
                                         @"\(no CRM cells, nothing to compare\): MCVS_Gameplay [0-9a-f]{8} \(1 bot\); GC gen0 \+"), RoomLine());
                Assert.Contains("; crm fingerprints: 1 (0 outside bot rooms, 1 in them), 0 compared by content, 1 by table count only, ", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.ConfigureCrmFingerprints(false);
            }
        }

        /// <summary>
        /// Build 39: the per-event crm lines stop at their per-start limit (the build-38 log's third room had none); a room in which
        /// some were not written gets one summary line of its CRM work.
        /// </summary>
        [Fact]
        public void ARoomWhoseCrmLinesHitTheLimitGetsASummaryLine()
        {
            var db = new GameDataHooksTests.Database();
            Func<double, GameDataHooksTests.Changer> make = v =>
            {
                var c = new GameDataHooksTests.Changer();
                var t = new GameDataHooksTests.TableChanger { TableName = "Weapons" };
                var f = new GameDataHooksTests.Field { FieldToChange = "Damage", IndexField = "Id" };
                f.TableCells.Add(new GameDataHooksTests.Cell("rifle", v));
                t.FieldChangers.Add(f);
                c.TableChangers.Add(t);
                return c;
            };
            for (int i = 0; i < GameDataHooks.CrmLineLimit - 2; i++) GameDataHooks.SameCrmChanges(db, make(i), make(i + 1));   // before the room
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkBotBegin);
            for (int i = 0; i < 5; i++) GameDataHooks.SameCrmChanges(db, make(i), make(i + 1));    // 2 written, 3 not
            GameDataHooks.SameCrmChanges(db, make(1), make(1));                                     // the same cells: kept (not written)
            Mark(BotSpawnPatch.MarkBotEnd);
            Mark(BotSpawnPatch.MarkRoomEnd);
            string line = RoomLine();
            Assert.Contains("changer sets applied 6 (5 other cells: the game reloads, 1 the same cells: kept)", line);
            string summary;
            lock (lines) summary = Assert.Single(lines, l => l.StartsWith("crm tables: CloseRoom 1: ", StringComparison.Ordinal));
            Assert.StartsWith("crm tables: CloseRoom 1: 4 lines not written (the per-start limits: 40 changer lines, 80 file lines, 20 batch lines); this room: CRM table restores 0 (0.0 ms), " +
                              "CRM file parses 0 (0.0 ms); CRM applies 0 full", summary);
            Assert.Contains("changer sets applied 6 (5 other cells: the game reloads, 1 the same cells: kept)", summary);
        }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.4 and 6.5: rooms 2 and 3 had no batch lines and no "not written" summary, and the
        /// room line's "changer sets 0" stood next to "84 changer sets stored"): batch lines past their limit count on the room's
        /// summary (and the status line's "lines not written" outside a room); the room line says applied, then stored by the batch.
        /// </summary>
        [Fact]
        public void BatchLinesPastTheLimitAreCountedAndTheRoomLineNamesTheStoredSets()
        {
            var db = new GameDataHooksTests.Database();
            for (int i = 0; i < GameDataHooks.CrmBatchLineLimit - 1; i++) GameDataHooks.CrmBatchEnd(db, 4, true, false);   // before the room
            Mark(BotSpawnPatch.MarkRoomBegin);
            Mark(BotSpawnPatch.MarkBotBegin);
            for (int i = 0; i < 3; i++) GameDataHooks.CrmBatchEnd(db, 4, true, false);                                   // 1 written, 2 not
            Mark(BotSpawnPatch.MarkBotEnd);
            Mark(BotSpawnPatch.MarkRoomEnd);
            string line = RoomLine();
            Assert.Contains("changer sets applied 0 (0 other cells: the game reloads, 0 the same cells: kept); 12 stored by the batch; new per-user databases 0 " +
                            "(batched 3, not batched 0)", line);
            string summary;
            lock (lines) summary = Assert.Single(lines, l => l.StartsWith("crm tables: CloseRoom 1: ", StringComparison.Ordinal));
            Assert.StartsWith("crm tables: CloseRoom 1: 2 lines not written (the per-start limits: 40 changer lines, 80 file lines, 20 batch lines)", summary);
            GameDataHooks.CrmBatchEnd(db, 4, true, false);                                                               // after the room
            Assert.Contains("; lines not written (their per-start limits reached): crm batch 3 (at most 20)", GameDataHooks.Describe());
        }

        /// <summary>
        /// Build 39: the watchdog's context names the template phase as the room's line does (the build-38 log's said "GetProfileTemplate's
        /// own work" for the generated profile).
        /// </summary>
        [Fact]
        public void TheContextNamesTheGeneratedProfilePhaseAsTheRoomLineDoes()
        {
            Func<int, bool> generated = GameDataHooks.BotRoomGenerated;
            GameDataHooks.BotRoomGenerated = room => true;
            try
            {
                Mark(BotSpawnPatch.MarkRoomBegin);
                Mark(BotSpawnPatch.MarkBotBegin);
                Mark(BotSpawnPatch.MarkCreate);
                Mark(BotSpawnPatch.MarkTemplate);
                string context = GameDataHooks.SpawnContext();
                Assert.Contains("now in: the generated profile (patch 'botloadout': the player's summary and each bot's build); ", context);
                Assert.DoesNotContain("GetProfileTemplate's own work", context);
                Mark(BotSpawnPatch.MarkBotEnd);
                Mark(BotSpawnPatch.MarkRoomEnd);
            }
            finally
            {
                GameDataHooks.BotRoomGenerated = generated;
            }
            Assert.Equal("the profile template call (no read seen: the generated profile, or the hook's latch)", GameDataHooks.TemplatePhaseName(false, 1, 0, 0));
            Assert.Equal("GetProfileTemplate's own work", GameDataHooks.TemplatePhaseName(false, 1, 1, 1));
        }

        [Fact]
        public void MarksAreCheap()
        {
            Mark(BotSpawnPatch.MarkRoomBegin);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                Mark(BotSpawnPatch.MarkBotBegin);
                Mark(BotSpawnPatch.MarkCreate);
                Mark(BotSpawnPatch.MarkProfileObject);
                Mark(BotSpawnPatch.MarkCreateRest);
                Mark(BotSpawnPatch.MarkBotEnd);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(allocated < 1024, allocated + " bytes allocated by 5000 marks");
            Mark(BotSpawnPatch.MarkRoomEnd);
            Assert.StartsWith("bots: CloseRoom 1 spawned 1000 bots", RoomLine());
        }
    }
}

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 41: a stand-in for the game's map of per-user databases (a private static "databases", key "path@credential"), which
    /// <see cref="McvsOffline.GameDataHooks.PerUserKeyOf"/> reads by reflection in the namespace of the database's type (the
    /// game's Gameloft.Engine; here the one of <see cref="GameDataHooksTests.PrintDatabase"/>).
    /// </summary>
    public static class PerUserDatabase
    {
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> databases =
            new System.Collections.Concurrent.ConcurrentDictionary<string, object>();

        public static void Add(string key, object database) { databases[key] = database; }

        public static object Get(string key) { object d; return databases.TryGetValue(key, out d) ? d : null; }

        public static void Remove(string key) { object d; databases.TryRemove(key, out d); }
    }
}
