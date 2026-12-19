using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// <see cref="GameDataHooks.ProfileModified"/> and <see cref="GameDataHooks.RequestLogParameters"/> (patch 'fastsave', build 34,
    /// issue #21) on look-alikes of the game's types (a section object, a <c>Dictionary&lt;string, RequestValue&gt;</c> whose values
    /// have a public <c>StringValue</c>, as Gameloft.OnlinePlatform). RealFastSavePatchTests runs the same code from the real
    /// <c>ProfileSection.IsModified</c> and <c>FedRequestMessage.PrepareToSend</c>.
    /// </summary>
    [Collection("GameHooks")]
    public class FastSaveHookTests
    {
        public class GameProfileSection
        {
        }

        public sealed class DerivedProfile : GameProfileSection
        {
        }

        /// <summary>A section derived from the gameProfile's type (counts as the gameProfile).</summary>
        public class GameProfileSectionBase
        {
        }

        public sealed class DerivedSection : GameProfileSectionBase
        {
        }

        /// <summary>One of <c>SaveSections</c>' sections (Game.MatchersSection): never answered by the lengths.</summary>
        public sealed class MatchersSection
        {
        }

        public sealed class RequestValue
        {
            public RequestValue(string value)
            {
                StringValue = value;
            }

            public string StringValue { get; }

            /// <summary>The game's ToString URL-encodes: never called by the hook.</summary>
            public override string ToString()
            {
                throw new InvalidOperationException("encoded");
            }
        }

        public sealed class RequestParameters : Dictionary<string, RequestValue>
        {
        }

        /// <summary>A request value that counts the reads of its text.</summary>
        public sealed class CountingValue
        {
            private readonly string value;
            public int Reads;

            public CountingValue(string value)
            {
                this.value = value;
            }

            public string StringValue
            {
                get
                {
                    Interlocked.Increment(ref Reads);
                    return value;
                }
            }
        }

        private static List<string> Fresh()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            GameDataHooks.MatchPeriod = null;
            GameDataHooks.PeriodSpan = null;
            GameDataHooks.GameThreadId = null;
            GameDataHooks.GameThreadName = null;
            return lines;
        }

        private static string Text(int length, char c = 'a')
        {
            return new string(c, length);
        }

        [Fact]
        public void TheKeyIsTheSchemasAndItIsOnUntilConfigured()
        {
            Fresh();
            try
            {
                Assert.Equal("embedded.profile.fastSave", GameDataHooks.FastSaveKey);
                Assert.Equal(McvsOffline.Server.Services.Admin.SettingsSchema.FastSaveKey, GameDataHooks.FastSaveKey);
                Assert.True(GameDataHooks.FastSave);
                Assert.Equal(GameDataHooks.NormalizeCacheMinChars, GameDataHooks.FastSaveMinChars);
                GameDataHooks.ConfigureFastSave(false);
                Assert.False(GameDataHooks.FastSave);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void TheSameTextIsNotModifiedOtherLengthsOfALargeTextAreModifiedAndTheRestIsTheGamesCompare()
        {
            List<string> lines = Fresh();
            try
            {
                var section = new GameProfileSection();
                string big = Text(70000);
                int min = GameDataHooks.FastSaveMinChars;
                // The same text: the same object, the same characters, both null.
                Assert.Equal(0, GameDataHooks.ProfileModified(section, big, big));
                Assert.Equal(0, GameDataHooks.ProfileModified(section, big, new string(big.ToCharArray())));
                Assert.Equal(0, GameDataHooks.ProfileModified(section, null, null));
                Assert.Equal(0, GameDataHooks.ProfileModified(section, "{}", "{}"));
                // Other lengths: modified when the longer has at least FastSaveMinChars characters, either way round.
                Assert.Equal(1, GameDataHooks.ProfileModified(section, big, Text(70001)));
                Assert.Equal(1, GameDataHooks.ProfileModified(section, Text(70001), big));
                Assert.Equal(1, GameDataHooks.ProfileModified(section, Text(min - 1), Text(min)));
                Assert.Equal(1, GameDataHooks.ProfileModified(section, "{}", Text(min)));
                // Small texts of other lengths, equal lengths with other characters, a null or an empty one: the game's compare.
                Assert.Equal(2, GameDataHooks.ProfileModified(section, Text(min - 2), Text(min - 1)));
                Assert.Equal(2, GameDataHooks.ProfileModified(section, "{\"a\":1}", "{ \"a\":1}"));
                Assert.Equal(2, GameDataHooks.ProfileModified(section, big, Text(70000, 'b')));
                Assert.Equal(2, GameDataHooks.ProfileModified(section, null, big));
                Assert.Equal(2, GameDataHooks.ProfileModified(section, big, null));
                Assert.Equal(2, GameDataHooks.ProfileModified(section, "", big));
                Assert.Equal(0, GameDataHooks.ProfileModified(null, "", ""));            // the same (empty) text, no section

                // Lines only for texts of NormalizeLogMinChars or more, saying what was decided. (Build 35 part 2: this one section's
                // repeated texts also get "profile: repeated save" lines, tested in RepeatedSaveHookTests.)
                Assert.Contains(lines, l => l.StartsWith("profile: repeated save: ", StringComparison.Ordinal));
                lines = lines.Where(l => l.StartsWith("json normalize: ", StringComparison.Ordinal)).ToList();
                Assert.Equal("json normalize: skipped: ProfileSection.IsModified of a GameProfileSection, 70000 chars saved and 70000 chars now: the same text: " +
                             "not modified, no normalize (fastsave); thread ", lines[0].Substring(0, lines[0].IndexOf("; thread ", StringComparison.Ordinal) + "; thread ".Length));
                Assert.Contains(lines, l => l.StartsWith("json normalize: skipped: ProfileSection.IsModified of a GameProfileSection, 70000 chars saved and 70001 chars now: " +
                                                         "the lengths differ: modified, no normalize (fastsave); thread ", StringComparison.Ordinal));
                Assert.Contains(lines, l => l.StartsWith("json normalize: ProfileSection.IsModified of a GameProfileSection, 70000 chars saved and 70000 chars now: " +
                                                         "the same length, other text: the game's compare (both texts normalized; fastsave answers only for the same " +
                                                         "text or other lengths)", StringComparison.Ordinal));
                Assert.Contains(lines, l => l.StartsWith("json normalize: ProfileSection.IsModified of a GameProfileSection, null saved and 70000 chars now: the game's compare " +
                                                         "(fastsave answers only for the same text or other lengths of a large text)", StringComparison.Ordinal));
                Assert.All(lines, l => Assert.Contains("; the last profile save: none yet", l));
                Assert.All(lines, l => Assert.Contains(" (game thread not known yet); for ", l));
                Assert.Contains(lines, l => l.StartsWith("json normalize: ProfileSection.IsModified of a GameProfileSection, 0 chars saved and 70000 chars now: the game's compare",
                                                         StringComparison.Ordinal));
                Assert.Equal(8, lines.Count);   // 2 same, 2 lengths, 1 same length, null/big, big/null, empty/big; the small and the mid-size ones get no line
                Assert.Contains("; fastsave: IsModified of large gameProfile texts: 2 the same text, 4 other lengths (no normalize), 4 the game's compare; request log lines: 0 summarized (0 chars not URL-encoded)",
                                GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 35 (the build-34 log's status said "json normalize 3 large ones computed (59.4 ms)", and nothing said which sections:
        /// texts of 16 K to 64 K characters get no line): a large normalize of the very strings an <c>IsModified</c> handed to the game's
        /// compare (answer 2, on the same thread) counts for that section's type in the status line, computed or from the cache; other
        /// strings count apart.
        /// </summary>
        [Fact]
        public void TheLargeNormalizesAreCountedBySectionInTheStatusLine()
        {
            Fresh();
            try
            {
                var section = new MatchersSection();
                string saved = "{\"a\":\"" + Text(20000) + "\"}", current = "{\"a\":\"" + Text(20000, 'b') + "\"}";
                Assert.DoesNotContain("by the section whose", GameDataHooks.Describe());

                // The game's compare: both texts normalized (computed), then the same pair again (from the cache).
                for (int round = 0; round < 2; round++)
                {
                    Assert.Equal(2, GameDataHooks.ProfileModified(section, saved, current));
                    foreach (string text in new[] { saved, current })
                    {
                        string cached = GameDataHooks.CachedNormalizedJson(text);
                        if (cached == null) GameDataHooks.RememberNormalizedJson("n" + text, text);
                    }
                }
                // A large normalize of another string (not from IsModified): counted apart.
                string other = Text(17000, 'c');
                Assert.Null(GameDataHooks.CachedNormalizedJson(other));
                GameDataHooks.RememberNormalizedJson("n", other);
                // The same characters in a new string after an answer that is not the game's compare: not the section's either.
                Assert.Equal(0, GameDataHooks.ProfileModified(section, saved, saved));
                Assert.NotNull(GameDataHooks.CachedNormalizedJson(new string(saved.ToCharArray())));

                string status = GameDataHooks.Describe();
                Assert.Contains("; json normalize 3 large ones computed (", status);
                Assert.Contains("), 3 from the cache (texts of 16 K chars or more, only those of 64 K or more get a line; by the section whose " +
                                "ProfileSection.IsModified asked: MatchersSection 2 computed, 2 from the cache; other strings 1 computed, 1 from the cache " +
                                "(no 'fastsave' patch, or not from IsModified)); templates: ", status);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 34 review: only the gameProfile is answered "modified" by the lengths. The other sections of a save (the standard,
        /// snapshot and matchers sections of <c>SaveSections</c>; on the owner's unlock-all profile some were 16 K to 64 K characters)
        /// keep the game's compare whatever their length, and the status counters count the gameProfile only. The same text is
        /// "not modified" for every section (exact).
        /// </summary>
        [Fact]
        public void OnlyTheGameProfileIsAnsweredByTheLengths()
        {
            List<string> lines = Fresh();
            try
            {
                int min = GameDataHooks.FastSaveMinChars;
                string mid = Text(min + 1000), big = Text(70000);
                var matchers = new MatchersSection();
                Assert.Equal(2, GameDataHooks.ProfileModified(matchers, mid, Text(min + 1001)));
                Assert.Equal(2, GameDataHooks.ProfileModified(matchers, big, Text(70001)));
                Assert.Equal(2, GameDataHooks.ProfileModified(null, big, Text(70001)));
                Assert.Equal(0, GameDataHooks.ProfileModified(matchers, mid, new string(mid.ToCharArray())));
                Assert.Equal(0, GameDataHooks.ProfileModified(matchers, big, big));
                Assert.Contains("; fastsave: no IsModified of a large gameProfile text yet (or no 'fastsave' patch)", GameDataHooks.Describe());
                // Texts of 64 K or more still get their line, with the section's type and why.
                Assert.Contains(lines, l => l.StartsWith("json normalize: ProfileSection.IsModified of a MatchersSection, 70000 chars saved and 70001 chars now: " +
                                                         "the game's compare (fastsave answers other lengths only for the gameProfile); thread ", StringComparison.Ordinal));
                Assert.Contains(lines, l => l.StartsWith("json normalize: ProfileSection.IsModified of a null section, 70000 chars saved and 70001 chars now: the game's compare", StringComparison.Ordinal));
                Assert.Equal(3, lines.Count);   // the two mid-size calls get no line

                // A type derived from the gameProfile's counts as the gameProfile (the name is looked up the base types).
                Assert.Equal("GameProfileSection", GameDataHooks.GameProfileSectionType);
                Assert.Equal(2, GameDataHooks.ProfileModified(new DerivedSection(), mid, Text(min + 1001)));   // its base is not named so
                Assert.Equal(1, GameDataHooks.ProfileModified(new DerivedProfile(), mid, Text(min + 1001)));
                Assert.Contains("; fastsave: IsModified of large gameProfile texts: 0 the same text, 1 other lengths (no normalize), 0 the game's compare", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void WithTheSwitchOffEveryAnswerIsTheGamesCompareAndTheLogTextTheGames()
        {
            List<string> lines = Fresh();
            try
            {
                GameDataHooks.ConfigureFastSave(false);
                string big = Text(70000);
                Assert.Equal(2, GameDataHooks.ProfileModified(new GameProfileSection(), big, big));
                Assert.Equal(2, GameDataHooks.ProfileModified(new GameProfileSection(), big, Text(70001)));
                Assert.Equal(2, GameDataHooks.ProfileModified(new GameProfileSection(), "a", "a"));
                Assert.Null(GameDataHooks.RequestLogParameters(new RequestParameters { ["data"] = new RequestValue(big) }));
                Assert.Equal(2, lines.Count);
                Assert.All(lines, l => Assert.Contains(": the game's compare (embedded.profile.fastSave false); thread ", l));
                Assert.Contains("; fastsave: off (embedded.profile.fastSave false): IsModified of large gameProfile texts: 0 the same text, 0 other lengths (no normalize), " +
                                "0 the game's compare, 2 with the switch off; request log lines: 0 summarized (0 chars not URL-encoded)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void NothingYetSaysSo()
        {
            Fresh();
            try
            {
                Assert.Contains("; fastsave: no IsModified of a large gameProfile text yet (or no 'fastsave' patch); request log lines: 0 summarized (0 chars not URL-encoded)",
                                GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void TheLinesAreBounded()
        {
            List<string> lines = Fresh();
            try
            {
                string big = Text(70000);
                for (int i = 0; i < GameDataHooks.FastSaveLineLimit + 5; i++) GameDataHooks.ProfileModified(new GameProfileSection(), big, big);
                Assert.Equal(GameDataHooks.FastSaveLineLimit, lines.Count);
                Assert.Contains("IsModified of large gameProfile texts: " + (GameDataHooks.FastSaveLineLimit + 5) + " the same text", GameDataHooks.Describe());
                // Only the first NormalizeCallerLines walk the stack.
                Assert.Equal(GameDataHooks.NormalizeCallerLines, lines.Count(l => l.Contains("; for ")));
                Assert.Equal(GameDataHooks.FastSaveLineLimit - GameDataHooks.NormalizeCallerLines, lines.Count(l => l.Contains("; callers not walked")));

                lines.Clear();
                var parameters = new RequestParameters { ["data"] = new RequestValue(big) };
                for (int i = 0; i < GameDataHooks.LogParametersLineLimit + 3; i++) Assert.NotNull(GameDataHooks.RequestLogParameters(parameters));
                Assert.Equal(GameDataHooks.LogParametersLineLimit, lines.Count);
                Assert.Contains("request log lines: " + (GameDataHooks.LogParametersLineLimit + 3) + " summarized (" + ((GameDataHooks.LogParametersLineLimit + 3) * 70004) +
                                " chars not URL-encoded)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 39 (the device report's §9, the privacy follow-up): every value of a request summary prints only as a length; nothing of
        /// a value (a token, a name, a JSON body) reaches the log line or the summary. Synthetic values.
        /// </summary>
        [Fact]
        public void EveryRequestSummaryValuePrintsOnlyAsALength()
        {
            List<string> lines = Fresh();
            try
            {
                var secret = new Dictionary<string, string>
                {
                    ["access_token"] = "TOKEN-abcdef0123456789",
                    ["data"] = "{\"name\":\"PlayerNameXyz\",\"credential\":\"anonymous:qwerty\"}" + Text(6000),
                    ["fed_id"] = "fed-777-zz",
                    ["empty"] = "",
                };
                var parameters = new RequestParameters();
                foreach (var kv in secret) parameters[kv.Key] = new RequestValue(kv.Value);
                string summary = GameDataHooks.RequestLogParameters(parameters);
                Assert.NotNull(summary);
                foreach (string text in new[] { summary }.Concat(lines))
                {
                    foreach (var kv in secret)
                    {
                        if (kv.Value.Length == 0) continue;
                        Assert.DoesNotContain(kv.Value.Substring(0, Math.Min(10, kv.Value.Length)), text);
                    }
                    Assert.DoesNotContain("PlayerNameXyz", text);
                    Assert.DoesNotContain("qwerty", text);
                }
                // Each parameter: its name, then its length as "N chars"; nothing else.
                var m = System.Text.RegularExpressions.Regex.Match(summary, @"^\(not URL-encoded for this log line by MCVS Encore: 4 parameters, \d+ chars: (.*)\)$");
                Assert.True(m.Success, summary);
                string[] items = m.Groups[1].Value.Split(new[] { ", " }, StringSplitOptions.None);
                Assert.Equal(4, items.Length);
                foreach (string item in items) Assert.Matches(@"^(access_token|data|fed_id|empty) \d+ chars$", item);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void ShortParametersKeepTheGamesTextAndLongOnesGetTheirNamesAndLengths()
        {
            List<string> lines = Fresh();
            try
            {
                // At most LogParametersMaxChars (names and values): the game's text (null).
                var small = new RequestParameters { ["access_token"] = new RequestValue("t0k3n"), ["data"] = new RequestValue(Text(GameDataHooks.LogParametersMaxChars - 21)) };
                Assert.Null(GameDataHooks.RequestLogParameters(small));
                small["x"] = new RequestValue("");
                Assert.Equal("(not URL-encoded for this log line by MCVS Encore: 3 parameters, 4097 chars: access_token 5 chars, data 4075 chars, x 0 chars)",
                             GameDataHooks.RequestLogParameters(small));
                // A null value counts as empty; the values are never URL-encoded (RequestValue.ToString throws here).
                var withNull = new RequestParameters { ["data"] = new RequestValue(Text(5000)), ["empty"] = null, ["none"] = new RequestValue(null) };
                Assert.Equal("(not URL-encoded for this log line by MCVS Encore: 3 parameters, 5013 chars: data 5000 chars, empty 0 chars, none 0 chars)",
                             GameDataHooks.RequestLogParameters(withNull));
                // One parameter; at most LogParametersNames names, a long name cut at 64.
                Assert.Equal("(not URL-encoded for this log line by MCVS Encore: 1 parameter, 6004 chars: data 6000 chars)",
                             GameDataHooks.RequestLogParameters(new RequestParameters { ["data"] = new RequestValue(Text(6000)) }));
                var many = new RequestParameters();
                for (int i = 0; i < 15; i++) many["p" + i.ToString("D2")] = new RequestValue(Text(400));
                many[new string('n', 80)] = new RequestValue("v");
                string summary = GameDataHooks.RequestLogParameters(many);
                Assert.StartsWith("(not URL-encoded for this log line by MCVS Encore: 16 parameters, 6126 chars: p00 400 chars, p01 400 chars, ", summary);
                Assert.EndsWith("p11 400 chars, and 4 more)", summary);
                Assert.True(summary.Length < 300);
                string longName = GameDataHooks.RequestLogParameters(new RequestParameters { [new string('n', 80)] = new RequestValue(Text(5000)) });
                Assert.Contains(new string('n', 64) + "... 5000 chars)", longName);
                // Plain strings as values (another look-alike) and other objects: a value without StringValue is the game's text.
                Assert.NotNull(GameDataHooks.RequestLogParameters(new Dictionary<string, string> { ["data"] = Text(5000) }));
                Assert.Null(GameDataHooks.RequestLogParameters(new Dictionary<string, object> { ["data"] = Text(5000), ["n"] = 1 }));
                Assert.Null(GameDataHooks.RequestLogParameters(null));
                Assert.Null(GameDataHooks.RequestLogParameters("not a dictionary"));
                Assert.Equal(6, lines.Count);
                Assert.Equal("fastsave: a game log line got a summary of its request parameters instead of their URL encoding (3 parameters, 4097 chars: access_token 5 " +
                             "chars, data 4075 chars, x 0 chars; 1 this start; the request body is encoded as before)", lines[0]);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Build 34 review: every request's log lines come here (twice: SendRequest, PrepareToSend). A short one is answered after one
        /// pass over its values (their lengths summed, no list built, one read of each text); only a long one reads them again for
        /// its summary.
        /// </summary>
        [Fact]
        public void AShortRequestIsAnsweredAfterOnePassOverItsValues()
        {
            List<string> lines = Fresh();
            try
            {
                var token = new CountingValue("t0k3n");
                var name = new CountingValue("gameProfile");
                var shortOne = new Dictionary<string, CountingValue> { ["access_token"] = token, ["selector"] = name };
                Assert.Null(GameDataHooks.RequestLogParameters(shortOne));
                Assert.Equal(1, token.Reads);
                Assert.Equal(1, name.Reads);
                var data = new CountingValue(Text(5000));
                var longOne = new Dictionary<string, CountingValue> { ["data"] = data, ["access_token"] = token };
                Assert.Equal("(not URL-encoded for this log line by MCVS Encore: 2 parameters, 5021 chars: data 5000 chars, access_token 5 chars)",
                             GameDataHooks.RequestLogParameters(longOne));
                Assert.Equal(2, data.Reads);
                Assert.Single(lines);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void TheDecisionsAreCountedFromSeveralThreads()
        {
            Fresh();
            try
            {
                string big = Text(70000);
                var threads = Enumerable.Range(0, 4).Select(_ => new Thread(() =>
                {
                    for (int i = 0; i < 50; i++)
                    {
                        GameDataHooks.ProfileModified(new GameProfileSection(), big, Text(70001));
                        GameDataHooks.RequestLogParameters(new RequestParameters { ["data"] = new RequestValue(big) });
                    }
                })).ToList();
                threads.ForEach(t => t.Start());
                threads.ForEach(t => t.Join());
                Assert.Contains("IsModified of large gameProfile texts: 0 the same text, 200 other lengths (no normalize), 0 the game's compare; request log lines: 200 summarized (" +
                                (200L * 70004) + " chars not URL-encoded)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }
    }
}
