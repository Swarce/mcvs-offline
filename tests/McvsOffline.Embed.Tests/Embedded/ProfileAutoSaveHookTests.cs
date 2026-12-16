using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// <see cref="GameDataHooks.ProfileAutoSave"/> (patch 'gsautosave', build 33, issue #21) on look-alikes of the game's types (a
    /// component with a public <c>World</c>, a World with <c>bool? IsServer</c> and <c>Server.ServerType</c>, as Gameloft.Engine).
    /// RealGsAutoSavePatchTests runs the same code from the real <c>PlayerProfileComponent.OnUpdateOnline</c>.
    /// </summary>
    [Collection("GameHooks")]
    public class ProfileAutoSaveHookTests
    {
        public sealed class ServerComponent
        {
            public string ServerType { get; set; }
        }

        public sealed class World
        {
            public bool? IsServer { get; set; }
            public ServerComponent Server { get; set; }
        }

        public sealed class Profile
        {
            public World World { get; set; }
        }

        private static Profile Of(string serverType, bool? isServer = true)
        {
            return new Profile { World = new World { IsServer = isServer, Server = new ServerComponent { ServerType = serverType } } };
        }

        private static List<string> Fresh()
        {
            GameDataHooks.Reset();
            var lines = new List<string>();
            GameDataHooks.Configure(lines.Add);
            GameDataHooks.MatchPeriod = null;
            GameDataHooks.PeriodSpan = null;
            return lines;
        }

        [Fact]
        public void UnconfiguredItIsTheGamesAutoSave()
        {
            Fresh();
            try
            {
                Assert.True(GameDataHooks.GsMatchAutoSave);
                Assert.True(GameDataHooks.ProfileAutoSave(Of("gs")));
                Assert.Equal("embedded.profile.gsMatchAutoSave", GameDataHooks.GsMatchAutoSaveKey);
                Assert.Equal(McvsOffline.Server.Services.Admin.SettingsSchema.GsMatchAutoSaveKey, GameDataHooks.GsMatchAutoSaveKey);
            }
            finally
            {
                GameDataHooks.Reset();
                GameDataHooks.Configure(null);
            }
        }

        [Fact]
        public void OnlyTheGsWorldsIsLeftOutAndOnlyWhenTheSettingIsFalse()
        {
            List<string> lines = Fresh();
            try
            {
                GameDataHooks.ConfigureProfileSaves(false);
                int period = 5;   // match 3 (build 34: match k is the period 2k-1, the time after it 2k)
                GameDataHooks.MatchPeriod = () => period;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("gs")));
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.True(GameDataHooks.ProfileAutoSave(Of("ts")));
                Assert.True(GameDataHooks.ProfileAutoSave(Of("gs", false)));    // a client World (never asked by the game: IsServer() first)
                Assert.True(GameDataHooks.ProfileAutoSave(Of("")));             // a server World without a type
                Assert.True(GameDataHooks.ProfileAutoSave(new Profile()));     // no World
                Assert.True(GameDataHooks.ProfileAutoSave(null));
                Assert.True(GameDataHooks.ProfileAutoSave("not a component"));
                string status = GameDataHooks.Describe();
                Assert.Contains("; periodic autosaves due: ? 3, GS 2, TS 1, client 1, server 1 (GS left out 2, 2 this match; gsMatchAutoSave false)", status);
                Assert.Contains(lines, l => l == "profile: the GS World's periodic autosave is due: left out (embedded.profile.gsMatchAutoSave false; " +
                                                "the match end and a player leaving save the whole profile; asked again in AutoSaveIntervalMinutes; 1 left out this match)");
                Assert.Contains(lines, l => l.EndsWith("2 left out this match)"));
                Assert.Contains(lines, l => l == "profile: the TS World's periodic autosave is due: the game's save (only the GS World's can be left out)");

                // The next match starts its own count; the totals go on. After it, the count is the match's.
                period = 7;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Contains("(GS left out 3, 1 this match; gsMatchAutoSave false)", GameDataHooks.Describe());
                period = 8;
                Assert.Contains("(GS left out 3, 1 in match 4; gsMatchAutoSave false)", GameDataHooks.Describe());
                // Build 34 review: one due after match 4 counts in the totals only, not for match 4.
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Contains("(GS left out 4, 1 in match 4; gsMatchAutoSave false)", GameDataHooks.Describe());
                Assert.Equal("profile: the GS World's periodic autosave is due: left out (embedded.profile.gsMatchAutoSave false; the match end and a player " +
                             "leaving save the whole profile; asked again in AutoSaveIntervalMinutes; after match 4: not counted for a match)", lines.Last());
                period = 9;
                Assert.Contains("(GS left out 4, 0 this match; gsMatchAutoSave false)", GameDataHooks.Describe());

                GameDataHooks.ConfigureProfileSaves(true);
                Assert.True(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Contains(lines, l => l == "profile: the GS World's periodic autosave is due: the game's save (embedded.profile.gsMatchAutoSave true)");
                Assert.Contains("GS 5", GameDataHooks.Describe());
                Assert.Contains("(GS left out 4, 0 this match; gsMatchAutoSave true)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
                GameDataHooks.Configure(null);
                GameDataHooks.MatchPeriod = null;
            }
        }

        /// <summary>
        /// Build 33 review: a stale (lower) match period, or one that could not be read, does not start a new match's count.
        /// </summary>
        [Fact]
        public void AStaleOrFailedMatchPeriodKeepsTheMatchCount()
        {
            Fresh();
            try
            {
                GameDataHooks.ConfigureProfileSaves(false);
                int period = 9;   // match 5
                GameDataHooks.MatchPeriod = () => period >= 0 ? period : throw new InvalidOperationException("no match");
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                period = 7;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                period = -1;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                period = 9;
                Assert.Contains("(GS left out 3, 3 this match; gsMatchAutoSave false)", GameDataHooks.Describe());
                period = 11;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Contains("(GS left out 4, 1 this match; gsMatchAutoSave false)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
                GameDataHooks.Configure(null);
                GameDataHooks.MatchPeriod = null;
            }
        }

        /// <summary>
        /// Build 34: a match gets one closing line with its saves and autosaves when it ends (the host passes the match clock's
        /// period changes), so the last match of a start has one too; the time after it is counted on its own, and a save after
        /// the change writes the line when the change was not passed (no line twice).
        /// </summary>
        [Fact]
        public void AMatchGetsItsClosingLineWhenItEnds()
        {
            List<string> lines = Fresh();
            try
            {
                GameDataHooks.ConfigureProfileSaves(false);
                int period = 0;
                GameDataHooks.MatchPeriod = () => period;
                GameDataHooks.PeriodSpan = p => "match " + ((p + 1) / 2) + " (from the creation of its GS World until the player left it)";
                Assert.True(GameDataHooks.ProfileAutoSave(Of("ts")));            // before the first match: no line at the next change
                period = 1;
                GameDataHooks.MatchPeriodChanged(0, 1);
                Assert.DoesNotContain(lines, l => l.StartsWith("profile: match", StringComparison.Ordinal) || l.StartsWith("profile: before", StringComparison.Ordinal));
                Assert.False(GameDataHooks.ProfileAutoSave(Of("gs")));
                Assert.False(GameDataHooks.ProfileAutoSave(Of("gs")));
                period = 2;
                GameDataHooks.MatchPeriodChanged(1, 2);
                Assert.Equal("profile: match 1 (from the creation of its GS World until the player left it): profile saves by World none; periodic autosaves due " +
                             "GS 2 (GS left out 2; gsMatchAutoSave false)", lines.Single(l => l.StartsWith("profile: match 1 ", StringComparison.Ordinal)));
                GameDataHooks.MatchPeriodChanged(1, 2);                           // the same change again: no second line
                Assert.True(GameDataHooks.ProfileAutoSave(Of("ts")));
                Assert.False(GameDataHooks.ProfileAutoSave(Of("gs")));            // after match 1: not counted for it (build 34 review)
                Assert.Single(lines, l => l.StartsWith("profile: match 1 ", StringComparison.Ordinal));
                Assert.Contains("(GS left out 3, 2 in match 1; gsMatchAutoSave false)", GameDataHooks.Describe());

                // Match 2 ends without the change being passed: the next autosave writes its line, once.
                period = 3;
                GameDataHooks.MatchPeriodChanged(2, 3);
                period = 4;
                Assert.True(GameDataHooks.ProfileAutoSave(Of("ts")));
                Assert.Equal("profile: match 2 (from the creation of its GS World until the player left it): profile saves by World none; periodic autosaves due " +
                             "none (GS left out 0; gsMatchAutoSave false)", lines.Single(l => l.StartsWith("profile: match 2 ", StringComparison.Ordinal)));
                GameDataHooks.MatchPeriodChanged(3, 4);
                Assert.Single(lines, l => l.StartsWith("profile: match 2 ", StringComparison.Ordinal));
            }
            finally
            {
                GameDataHooks.Reset();
                GameDataHooks.Configure(null);
                GameDataHooks.MatchPeriod = null;
                GameDataHooks.PeriodSpan = null;
            }
        }

        [Fact]
        public void TheLinesStopAtTheLimitAndTheCountersGoOn()
        {
            List<string> lines = Fresh();
            try
            {
                Assert.Contains("; periodic autosaves due: none yet (gsMatchAutoSave true)", GameDataHooks.Describe());
                GameDataHooks.ConfigureProfileSaves(false);
                for (int i = 0; i < GameDataHooks.AutoSaveLineLimit + 5; i++) Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Equal(GameDataHooks.AutoSaveLineLimit, lines.Count);
                Assert.Contains("periodic autosaves due: GS 25 (GS left out 25; gsMatchAutoSave false)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
                GameDataHooks.Configure(null);
            }
        }
    }
}
