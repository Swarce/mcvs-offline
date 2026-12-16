using System;
using System.Collections.Generic;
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
            GameDataHooks.MatchNumber = null;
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
                int match = 3;
                GameDataHooks.MatchNumber = () => match;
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

                // The next match starts its own count; the totals go on.
                match = 4;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Contains("(GS left out 3, 1 this match; gsMatchAutoSave false)", GameDataHooks.Describe());
                match = 5;
                Assert.Contains("(GS left out 3, 0 this match; gsMatchAutoSave false)", GameDataHooks.Describe());

                GameDataHooks.ConfigureProfileSaves(true);
                Assert.True(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Contains(lines, l => l == "profile: the GS World's periodic autosave is due: the game's save (embedded.profile.gsMatchAutoSave true)");
                Assert.Contains("GS 4", GameDataHooks.Describe());
                Assert.Contains("(GS left out 3, 0 this match; gsMatchAutoSave true)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
                GameDataHooks.Configure(null);
                GameDataHooks.MatchNumber = null;
            }
        }

        /// <summary>
        /// Build 33 review: a stale (lower) match number, or one that could not be read, does not start a new match's count.
        /// </summary>
        [Fact]
        public void AStaleOrFailedMatchNumberKeepsTheMatchCount()
        {
            Fresh();
            try
            {
                GameDataHooks.ConfigureProfileSaves(false);
                int match = 5;
                GameDataHooks.MatchNumber = () => match >= 0 ? match : throw new InvalidOperationException("no match");
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                match = 4;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                match = -1;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                match = 5;
                Assert.Contains("(GS left out 3, 3 this match; gsMatchAutoSave false)", GameDataHooks.Describe());
                match = 6;
                Assert.False(GameDataHooks.ProfileAutoSave(Of("GS")));
                Assert.Contains("(GS left out 4, 1 this match; gsMatchAutoSave false)", GameDataHooks.Describe());
            }
            finally
            {
                GameDataHooks.Reset();
                GameDataHooks.Configure(null);
                GameDataHooks.MatchNumber = null;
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
