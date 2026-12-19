using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 35 part 2: the "profile: repeated save" diagnostic of <see cref="GameDataHooks.ProfileModified"/> (patch 'fastsave') on
    /// look-alikes of the game's types. The match end of the owner's build-34 log, with synthetic texts: the GS World's match-over save
    /// (a new text, compared with the text saved before the match), its POST not answered yet when the CloseConnection save makes the
    /// same text again and compares it with the same old saved text ("modified"), then that save's own check (SaveImplementation)
    /// after the match-over save was answered ("the same text": no gameProfile POST) or after it failed (still "modified": the save is
    /// sent again). Nothing is skipped: every answer is the one a fresh section gives for the same two texts.
    /// RealFastSavePatchTests.TheMatchEndSequenceKeepsTheShippedAnswers runs the same sequence on the game's own GameProfileSection.
    /// </summary>
    [Collection("GameHooks")]
    public class RepeatedSaveHookTests
    {
        public class GameProfileSection
        {
        }

        public sealed class MatchersSection
        {
        }

        public sealed class Server
        {
            public string ServerType { get; set; }
        }

        public sealed class World
        {
            public bool IsServer { get; set; }
            public Server Server { get; set; }
        }

        public sealed class GameObject
        {
            public World World { get; set; }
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

        /// <summary>A profile-shaped text of about <paramref name="length"/> characters with an Xp field.</summary>
        private static string Profile(int length, string xp)
        {
            string head = "{\"Xp\":" + xp + ",\"Items\":\"";
            return head + new string('i', Math.Max(0, length - head.Length - 2)) + "\"}";
        }

        private static List<string> Repeats(List<string> lines)
        {
            return lines.Where(l => l.StartsWith("profile: repeated save", StringComparison.Ordinal)).ToList();
        }

        /// <summary>The answer a section without history gives for the same two texts (the diagnostic changes no answer).</summary>
        private static int FreshAnswer(string saved, string current)
        {
            return GameDataHooks.ProfileModified(new GameProfileSection(), saved, current);
        }

        /// <summary>A profile save of the GS World as the 'templates' hooks see it: FromObject of its GameObject, then ToString("j").</summary>
        private static void FromGameObject(string text, double fromObjectMs, double toJsonMs)
        {
            var go = new GameObject { World = new World { IsServer = true, Server = new Server { ServerType = "gs" } } };
            GameDataHooks.TemplateFromObject(go, Stopwatch.GetTimestamp() - (long)(fromObjectMs * Stopwatch.Frequency / 1000));
            GameDataHooks.TemplateToJson(text, Stopwatch.GetTimestamp() - (long)(toJsonMs * Stopwatch.Frequency / 1000));
        }

        [Fact]
        public void TheMatchEndSaveOfTheSameTextIsNamedAndItsOwnCheckFindsTheEarlierSaveSaved()
        {
            List<string> lines = Fresh();
            try
            {
                var section = new GameProfileSection();
                string beforeMatch = Profile(70000, "100");
                string matchOver = Profile(70100, "250");
                // The match-over save: a new text, compared with the text saved before the match (modified), twice (DoSaveProfile,
                // then SaveImplementation, the same object); its POST goes out.
                FromGameObject(matchOver, 800, 110);
                Assert.Equal(1, GameDataHooks.ProfileModified(section, beforeMatch, matchOver));
                Assert.Equal(1, GameDataHooks.ProfileModified(section, beforeMatch, matchOver));
                Assert.Empty(Repeats(lines));
                // The CloseConnection save before that POST's answer ran on the game thread: the same characters in a new string,
                // compared with the same old saved text: "modified", as the game answers.
                string closeConnection = new string(matchOver.ToCharArray());
                FromGameObject(closeConnection, 1000, 115);
                Assert.Equal(1, GameDataHooks.ProfileModified(section, beforeMatch, closeConnection));
                Assert.Equal(1, FreshAnswer(beforeMatch, closeConnection));
                string line = Assert.Single(Repeats(lines));
                Assert.StartsWith("profile: repeated save in the GS World: its new gameProfile text is the same as the previous save's (70100 chars; FromObject 1", line);
                Assert.Contains(" ms, ToString 11", line);
                Assert.Contains(" after the previous one's text check (from that check to this one's, after FromObject and ToString)): a skip of this FromObject would have kept the same text; the previous save's text was not the saved one yet " +
                                "(its POST not answered yet, or it failed), so this save compared with the older saved text (70000 chars); its own save checks again " +
                                "once the previous one is done (diagnostic only: nothing is skipped)", line);
                // The match-over POST answered (SavedProfileString is its text): the CloseConnection save's own check finds the same
                // text and sends no gameProfile POST, as the game does.
                Assert.Equal(0, GameDataHooks.ProfileModified(section, matchOver, closeConnection));
                Assert.Single(Repeats(lines));
                string status = GameDataHooks.Describe();
                Assert.Contains("; repeated saves: 1 new gameProfile text after an earlier one of the same section: 1 the same as the previous (", status);
                Assert.Contains(" of FromObject and ToString), 0 other; 1 checked before the previous save's text was the saved one (then 1 found it saved, 0 sent again)", status);
                // The FromObject and ToString of the repeated text are what the status counts (about 1115 ms here).
                double ms = double.Parse(status.Split(new[] { "the same as the previous (" }, StringSplitOptions.None)[1].Split(' ')[0],
                                         System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(ms, 1100, 1300);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        private static void FromGameObjectOf(string serverType, string text, double fromObjectMs, double toJsonMs)
        {
            var go = new GameObject { World = new World { IsServer = true, Server = new Server { ServerType = serverType } } };
            GameDataHooks.TemplateFromObject(go, Stopwatch.GetTimestamp() - (long)(fromObjectMs * Stopwatch.Frequency / 1000));
            GameDataHooks.TemplateToJson(text, Stopwatch.GetTimestamp() - (long)(toJsonMs * Stopwatch.Frequency / 1000));
        }

        private static List<string> Reuses(List<string> lines)
        {
            return lines.Where(l => l.StartsWith("profile: match-end reuse (shadow mode: nothing is skipped): ", StringComparison.Ordinal)).ToList();
        }

        /// <summary>
        /// Build 39 (the device report's item 5, shadow mode): the guard is keyed on state, not on which save came first (the tester's
        /// log had CloseConnection first in 4 of 6 match ends, match-over first in 2): whichever GS save is second, while the first one's
        /// text is a change not saved yet and its FromObject began within 1 s, the guard "would reuse"; the line says whether that was
        /// right (the same text) or wrong (a change). Every answer stays the game's.
        /// </summary>
        [Fact]
        public void TheShadowReuseGuardIsKeyedOnStateAndSaysRightOrWrong()
        {
            List<string> lines = Fresh();
            try
            {
                // Order 1 (match-over, then CloseConnection) and order 2 (CloseConnection, then match-over) are the same shape here:
                // the second GS save of a section while the first one's POST is unanswered.
                foreach (string order in new[] { "match-over first", "CloseConnection first" })
                {
                    var section = new GameProfileSection();
                    string saved = Profile(70000, "100");
                    string first = Profile(70100, "250");
                    FromGameObjectOf("gs", first, 150, 10);
                    Assert.Equal(1, GameDataHooks.ProfileModified(section, saved, first));
                    string second = new string(first.ToCharArray());
                    FromGameObjectOf("gs", second, 150, 10);
                    Assert.Equal(1, GameDataHooks.ProfileModified(section, saved, second));
                    Assert.Equal(1, FreshAnswer(saved, second));
                    string line = Reuses(lines).Last();
                    Assert.StartsWith("profile: match-end reuse (shadow mode: nothing is skipped): the guard would reuse the previous text, and that would have been " +
                                      "right: the texts are the same (", line);
                    Assert.Contains("; guard: GS World, the same section; the previous text was a change not saved yet (its POST not answered); this FromObject began ", line);
                    Assert.Contains(" ms after the previous text, under 1000 ms; compared: the whole new text with the previous save's, ordinally (70100 chars and 70100 chars)", line);
                }
                Assert.Equal(2, Reuses(lines).Count);

                // A change between the two saves (a level-up, a reward): the guard would reuse, and that would have been wrong.
                var changed = new GameProfileSection();
                string before = Profile(70000, "100");
                string a = Profile(70100, "250");
                FromGameObjectOf("gs", a, 150, 10);
                GameDataHooks.ProfileModified(changed, before, a);
                string b = Profile(70100, "260");
                FromGameObjectOf("gs", b, 150, 10);
                Assert.Equal(1, GameDataHooks.ProfileModified(changed, before, b));   // the game's answer (other lengths than the saved text)
                Assert.Contains("the guard would reuse the previous text, and that would have been WRONG: the new text differs at char 7 (a change would have been lost)",
                                Reuses(lines).Last());

                // The first save already answered (its text is the saved one): no reuse.
                var answered = new GameProfileSection();
                string s0 = Profile(70000, "100");
                string s1 = Profile(70100, "250");
                FromGameObjectOf("gs", s1, 150, 10);
                GameDataHooks.ProfileModified(answered, s0, s1);
                string s2 = new string(s1.ToCharArray());
                FromGameObjectOf("gs", s2, 150, 10);
                Assert.Equal(0, GameDataHooks.ProfileModified(answered, s1, s2));
                Assert.StartsWith("profile: match-end reuse (shadow mode: nothing is skipped): the guard would not reuse (the texts are the same); guard: GS World, the same " +
                                  "section; the previous text was already saved, or was no change", Reuses(lines).Last());

                // More than a second between the two: no reuse.
                var late = new GameProfileSection();
                string l0 = Profile(70000, "100");
                string l1 = Profile(70100, "250");
                FromGameObjectOf("gs", l1, 1, 1);
                GameDataHooks.ProfileModified(late, l0, l1);
                System.Threading.Thread.Sleep(1150);
                string l2 = new string(l1.ToCharArray());
                FromGameObjectOf("gs", l2, 1, 1);
                GameDataHooks.ProfileModified(late, l0, l2);
                Assert.Contains("the guard would not reuse (the texts are the same)", Reuses(lines).Last());
                Assert.Contains(" ms after the previous text, not under 1000 ms;", Reuses(lines).Last());

                // The TS World's saves are no candidates.
                int count = Reuses(lines).Count;
                var ts = new GameProfileSection();
                FromGameObjectOf("ts", l1, 150, 10);
                GameDataHooks.ProfileModified(ts, l0, l1);
                FromGameObjectOf("ts", l2, 150, 10);
                GameDataHooks.ProfileModified(ts, l0, l2);
                Assert.Equal(count, Reuses(lines).Count);
                Assert.Contains("; match-end reuse (shadow mode, nothing skipped): 5 GS World candidates, the guard would reuse 3 (2 right, ", GameDataHooks.Describe());
                Assert.Contains(" saved; 1 wrong), would not 2 (2 of them the same text)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// Review fix: a save's own check (SaveImplementation) can come after the next save's first check (A1, B1, A2, B2: the
        /// section's NonConcurrentTask queues A's while B's DoSaveProfile runs). A2 is a recheck of the text before the last, not a new
        /// text: no line, no count, and the answers stay the game's.
        /// </summary>
        [Fact]
        public void ARecheckOfTheTextBeforeTheLastIsNeitherNewNorCounted()
        {
            List<string> lines = Fresh();
            try
            {
                var section = new GameProfileSection();
                string saved = Profile(70000, "100");
                string a = Profile(70100, "250");
                string b = Profile(70200, "300");
                Assert.Equal(1, GameDataHooks.ProfileModified(section, saved, a));    // A1
                Assert.Equal(1, GameDataHooks.ProfileModified(section, saved, b));    // B1: another change, compared too early
                string line = Assert.Single(Repeats(lines));
                Assert.Contains("is not the same as the previous save's (70200 chars, the previous 70100 chars, first difference at char ", line);
                Assert.Equal(1, GameDataHooks.ProfileModified(section, saved, a));    // A2: A's own check, after B1
                Assert.Equal(1, FreshAnswer(saved, a));
                Assert.Single(Repeats(lines));                                         // no spurious "not the same" line for A
                Assert.Equal(1, GameDataHooks.ProfileModified(section, a, b));        // B2, after A's POST was answered: B is sent
                Assert.Single(Repeats(lines));
                Assert.Contains("; repeated saves: 1 new gameProfile text after an earlier one of the same section: 0 the same as the previous (0.0 ms of FromObject " +
                                "and ToString), 1 other; 1 checked before the previous save's text was the saved one (then 0 found it saved, 1 sent again)",
                                GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>
        /// The failure path: the match-over POST failed (its SaveImplementation threw before setting SavedProfileString), so the saved
        /// text is still the one from before the match. The CloseConnection save's own check answers "modified" and its text is sent:
        /// the game's retry, unchanged. The status says "sent again".
        /// </summary>
        [Fact]
        public void WhenTheEarlierSaveFailedTheLaterSaveIsStillModifiedAndSent()
        {
            List<string> lines = Fresh();
            try
            {
                var section = new GameProfileSection();
                string beforeMatch = Profile(70000, "100");
                string matchOver = Profile(70100, "250");
                Assert.Equal(1, GameDataHooks.ProfileModified(section, beforeMatch, matchOver));
                string closeConnection = new string(matchOver.ToCharArray());
                Assert.Equal(1, GameDataHooks.ProfileModified(section, beforeMatch, closeConnection));
                // SaveImplementation of the CloseConnection save: the match-over save failed, the baseline did not move.
                Assert.Equal(1, GameDataHooks.ProfileModified(section, beforeMatch, closeConnection));
                Assert.Equal(1, FreshAnswer(beforeMatch, closeConnection));
                Assert.Single(Repeats(lines));
                Assert.Contains("1 checked before the previous save's text was the saved one (then 0 found it saved, 1 sent again)", GameDataHooks.Describe());
                // With the switch off the diagnostic is the same and every answer is the game's compare.
                lines = Fresh();
                GameDataHooks.ConfigureFastSave(false);
                section = new GameProfileSection();
                Assert.Equal(2, GameDataHooks.ProfileModified(section, beforeMatch, matchOver));
                Assert.Equal(2, GameDataHooks.ProfileModified(section, beforeMatch, closeConnection));
                Assert.Equal(2, GameDataHooks.ProfileModified(section, matchOver, closeConnection));
                Assert.Single(Repeats(lines));
                Assert.Contains("(then 1 found it saved, 0 sent again)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void ANormalSaveAfterASavedOneGetsNoLineAndOtherCasesSaySo()
        {
            List<string> lines = Fresh();
            try
            {
                var section = new GameProfileSection();
                string handshake = Profile(70000, "100"), loaded = Profile(69990, "1");
                // The TS World: the handshake save (saved), then the pause save with another text against the handshake's text.
                Assert.Equal(1, GameDataHooks.ProfileModified(section, loaded, handshake));
                Assert.Equal(1, GameDataHooks.ProfileModified(section, loaded, handshake));
                string pause = Profile(70005, "105");
                Assert.Equal(1, GameDataHooks.ProfileModified(section, handshake, pause));
                Assert.Empty(Repeats(lines));
                Assert.Contains("; repeated saves: 1 new gameProfile text after an earlier one of the same section: 0 the same as the previous (0.0 ms of FromObject and ToString), " +
                                "1 other; 0 checked before", GameDataHooks.Describe());
                // A save whose new text is the same as the saved one (not modified): named, the baseline was already the saved text.
                string again = new string(pause.ToCharArray());
                Assert.Equal(0, GameDataHooks.ProfileModified(section, pause, again));
                string same = Assert.Single(Repeats(lines));
                Assert.StartsWith("profile: repeated save: its new gameProfile text is the same as the previous save's (70005 chars; ", same);
                Assert.EndsWith(" after the previous one's text check (from that check to this one's, after FromObject and ToString)): a skip of this FromObject would have kept the same text; the previous save's text was already the saved " +
                                "one (diagnostic only: nothing is skipped)", same);
                // A save checked against a stale baseline with another text (something changed in between): a skip would have lost it.
                string next = Profile(70006, "777");
                Assert.Equal(1, GameDataHooks.ProfileModified(section, pause, Profile(70020, "106")));       // modified, its POST not answered
                Assert.Equal(1, GameDataHooks.ProfileModified(section, pause, next));
                string other = Repeats(lines).Last();
                Assert.StartsWith("profile: repeated save: its new gameProfile text is not the same as the previous save's (70006 chars, the previous 70020 chars, " +
                                  "first difference at char 6; ", other);
                Assert.Contains("a skip of this FromObject would have lost a change; the previous save's text was not the saved one yet", other);
                Assert.Equal(2, Repeats(lines).Count);
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        [Fact]
        public void OnlyLargeGameProfileTextsAreTrackedAndTheLinesAreBounded()
        {
            List<string> lines = Fresh();
            try
            {
                string big = Profile(70000, "1");
                // Other sections, small texts, a null text or section: nothing tracked.
                var matchers = new MatchersSection();
                GameDataHooks.ProfileModified(matchers, big, big);
                GameDataHooks.ProfileModified(matchers, big, new string(big.ToCharArray()));
                var small = new GameProfileSection();
                GameDataHooks.ProfileModified(small, "{}", "{\"a\":1}");
                GameDataHooks.ProfileModified(small, "{}", "{\"a\":1}");
                GameDataHooks.ProfileModified(null, big, new string(big.ToCharArray()));
                GameDataHooks.ProfileModified(new GameProfileSection(), big, null);
                Assert.Empty(Repeats(lines));
                Assert.Contains("; repeated saves: none yet (no second large gameProfile text of a section, or no 'fastsave' patch)", GameDataHooks.Describe());

                var section = new GameProfileSection();
                GameDataHooks.ProfileModified(section, big, big);
                for (int i = 0; i < GameDataHooks.RepeatSaveLineLimit + 5; i++) GameDataHooks.ProfileModified(section, big, new string(big.ToCharArray()));
                Assert.Equal(GameDataHooks.RepeatSaveLineLimit, Repeats(lines).Count);
                Assert.Contains("; repeated saves: " + (GameDataHooks.RepeatSaveLineLimit + 5) + " new gameProfile texts after an earlier one of the same section: " +
                                (GameDataHooks.RepeatSaveLineLimit + 5) + " the same as the previous", GameDataHooks.Describe());
                // Reset forgets the sections and the counters.
                GameDataHooks.Reset();
                Assert.Contains("; repeated saves: none yet", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }

        /// <summary>Each section has its own history (the TS and the GS World each have one), and a section that dies is forgotten.</summary>
        [Fact]
        public void EachSectionHasItsOwnHistory()
        {
            List<string> lines = Fresh();
            try
            {
                string a = Profile(70000, "1"), b = Profile(70000, "2");
                var ts = new GameProfileSection();
                var gs = new GameProfileSection();
                Assert.Equal(1, GameDataHooks.ProfileModified(ts, Profile(69000, "0"), a));
                Assert.Equal(2, GameDataHooks.ProfileModified(gs, a, b));
                Assert.Equal(0, GameDataHooks.ProfileModified(ts, a, new string(a.ToCharArray())));
                Assert.Equal(0, GameDataHooks.ProfileModified(gs, b, new string(b.ToCharArray())));
                Assert.Equal(2, Repeats(lines).Count);
                Assert.All(Repeats(lines), l => Assert.Contains("the previous save's text was already the saved one", l));
            }
            finally
            {
                GameDataHooks.Reset();
            }
        }
    }
}
