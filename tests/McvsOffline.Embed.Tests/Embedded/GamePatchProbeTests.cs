using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using McvsOffline.Embed.Tests.Patcher;
using McvsOffline.Embed.Tests.Support;
using McvsOffline.Embedded;
using McvsOffline.Patcher.Patches;
using McvsOffline.Server;
using McvsOffline.Server.Core;
using Xunit;
using Xunit.Abstractions;
using GameContext = McvsOffline.Embed.Tests.Patcher.RealGamePatchTests.GameContext;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// The embedded host's client probe (economy-collector §2.13, WP-H): the 'store' patch is seen in the player's REAL
    /// Game.dll (MCVS_REFS) once the patcher has patched it in memory, as <see cref="RealStorePatchTests"/> does, and not
    /// in the shipped one; no Game assembly or a failing probe is "unknown". The real-client tests are skipped without the
    /// game's assemblies unless MCVS_REQUIRE_REAL_CLIENT=1.
    /// </summary>
    public class GamePatchProbeTests
    {
        private readonly ITestOutputHelper output;

        public GamePatchProbeTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        private string Refs()
        {
            string dir = TestEnvironment.GameAssemblies;
            if (dir != null && File.Exists(Path.Combine(dir, "Game.dll"))) return dir;
            if (Environment.GetEnvironmentVariable("MCVS_REQUIRE_REAL_CLIENT") == "1")
                throw new InvalidOperationException("MCVS_REQUIRE_REAL_CLIENT=1 but MCVS_REFS has no Game.dll");
            output.WriteLine("the game's assemblies are not available (MCVS_REFS): skipped");
            return null;
        }

        private static ClientCapabilities Probe(Assembly game, MemoryLogSink sink)
        {
            var logger = new Logger();
            logger.AddSink(sink);
            // Among other assemblies, as in the game process.
            return GamePatchProbe.Detect(new[] { typeof(object).Assembly, game, typeof(GamePatchProbe).Assembly }, logger.For("game"));
        }

        [Fact]
        public void TheTypeIsTheOneTheStorePatchAdds()
        {
            Assert.Equal("Game." + StorePatch.SafetyType, GamePatchProbe.StoreSafetyType);
        }

        /// <summary>Build 35: the later witnesses are the classes the patches add, in the assemblies they patch.</summary>
        [Fact]
        public void TheLaterWitnessesAreTheClassesThePatchesAdd()
        {
            var expected = new[]
            {
                new[] { "botmove", new BotMovePatch().AssemblyFile, BotMovePatch.HelperNamespace + "." + BotMovePatch.HelperType },
                new[] { "crmtables", new CrmTablesPatch().AssemblyFile, CrmTablesPatch.HelperNamespace + "." + CrmTablesPatch.HelperType },
                new[] { "jsonnorm", new JsonNormPatch().AssemblyFile, JsonNormPatch.HelperNamespace + "." + JsonNormPatch.HelperType },
                new[] { "templates", new TemplatesPatch().AssemblyFile, TemplatesPatch.HelperNamespace + "." + TemplatesPatch.HelperType },
                new[] { "gsautosave", new GsAutoSavePatch().AssemblyFile, GsAutoSavePatch.HelperNamespace + "." + GsAutoSavePatch.HelperType },
                new[] { "fastsave", new FastSavePatch().AssemblyFile, FastSavePatch.HelperNamespace + "." + FastSavePatch.HelperType },
                new[] { "botspawn", new BotSpawnPatch().AssemblyFile, BotSpawnPatch.HelperNamespace + "." + BotSpawnPatch.HelperType },
                new[] { "botmercs", new BotMercsPatch().AssemblyFile, BotMercsPatch.HelperNamespace + "." + BotMercsPatch.HelperType },
                new[] { "botpersona", new BotPersonaPatch().AssemblyFile, BotPersonaPatch.HelperNamespace + "." + BotPersonaPatch.HelperType },
                new[] { "botemotes", new BotEmotesPatch().AssemblyFile, BotEmotesPatch.HelperNamespace + "." + BotEmotesPatch.HelperType },
                new[] { "botloadout", new BotLoadoutPatch().AssemblyFile, BotLoadoutPatch.HelperNamespace + "." + BotLoadoutPatch.HelperType },
            };
            Assert.Equal(expected.Length, GamePatchProbe.LaterWitnesses.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i][0], GamePatchProbe.LaterWitnesses[i][0]);
                Assert.Equal(Path.GetFileNameWithoutExtension(expected[i][1]), GamePatchProbe.LaterWitnesses[i][1]);
                Assert.Equal(expected[i][2], GamePatchProbe.LaterWitnesses[i][2]);
            }
        }

        /// <summary>
        /// Build 35 (the Android probe named only 'store' and 'inbox'; the PC "patches:" line stops at 'fpslimit'): one line names the
        /// later patches from the loaded assemblies (fixtures here: yes, no, not loaded yet), with install.json's list on PC
        /// ("off (not applied)", "NO" for an applied one that is missing), and remembers each answer for the bots' status part.
        /// </summary>
        [Fact]
        public void TheLaterWitnessesAreReadFromTheLoadedAssemblies()
        {
            using (var box = new FixtureCompiler.Sandbox()
                       .With("Game", FixtureCompiler.Compile("Game", "namespace Game { public static class McvsProfileAutoSave { } public static class McvsBotSpawn { } }"))
                       .With("Gameloft.Engine", FixtureCompiler.Compile("Gameloft.Engine", "namespace Gameloft.Engine { public static class McvsCrmTables { } }"))
                       .With("Gameloft.Util", FixtureCompiler.Compile("Gameloft.Util", "namespace Gameloft.Util { public static class Json { } }"))
                       .With("Gameloft.Templates", FixtureCompiler.Compile("Gameloft.Templates", "namespace Gameloft.Templates { public static class McvsTemplates { } }")))
            {
                var loaded = new[] { box.Get("Game"), box.Get("Gameloft.Engine"), box.Get("Gameloft.Util"), box.Get("Gameloft.Templates"), typeof(object).Assembly };
                GamePatchProbe.ResetWitnesses();
                try
                {
                    bool complete, problem;
                    string line = GamePatchProbe.DescribeWitnesses(loaded, null, out complete, out problem);
                    Assert.Equal("patch witnesses: botmove no, crmtables yes, jsonnorm no, templates yes, gsautosave yes, fastsave unknown " +
                                 "(Gameloft.OnlinePlatform not loaded yet), botspawn yes, botmercs no, botpersona no, botemotes no, botloadout no", line);
                    Assert.False(complete);
                    Assert.False(problem);
                    Assert.False(GamePatchProbe.WitnessOf("botmove"));
                    Assert.True(GamePatchProbe.WitnessOf("botspawn"));
                    Assert.Null(GamePatchProbe.WitnessOf("fastsave"));
                    Assert.Null(GamePatchProbe.WitnessOf("store"));

                    // PC: install.json applied jsonnorm but not botmove.
                    line = GamePatchProbe.DescribeWitnesses(loaded, new HashSet<string> { "jsonnorm", "crmtables" }, out complete, out problem);
                    Assert.StartsWith("patch witnesses: botmove " + GamePatchProbe.NotApplied + ", crmtables yes, jsonnorm NO, ", line);
                    Assert.True(problem);
                    Assert.Equal("patch witnesses: botmove unknown (Game not loaded yet), crmtables unknown (Gameloft.Engine not loaded yet), " +
                                 "jsonnorm unknown (Gameloft.Util not loaded yet), templates unknown (Gameloft.Templates not loaded yet), gsautosave " +
                                 "unknown (Game not loaded yet), fastsave unknown (Gameloft.OnlinePlatform not loaded yet), botspawn unknown (Game not loaded yet), " +
                                 "botmercs unknown (Game not loaded yet), botpersona unknown (Game not loaded yet), botemotes unknown (Game not loaded yet), botloadout unknown (Game not loaded yet)",
                                 GamePatchProbe.DescribeWitnesses(new Assembly[0], null, out complete, out problem));
                }
                finally
                {
                    GamePatchProbe.ResetWitnesses();
                }
            }
        }

        [Fact]
        public void TheRealGameDllPatchedByThePatcherHasTheStorePatch()
        {
            string refs = Refs();
            if (refs == null) return;
            byte[] server = FixtureCompiler.Compile("McvsOffline.Server", RealGamePatchTests.HookServerSource);
            Dictionary<string, byte[]> patched = RealGamePatchTests.PatchReal(refs, server, null, new StorePatch());
            var sink = new MemoryLogSink();
            using (var game = new GameContext(refs, patched, server))
            {
                ClientCapabilities found = Probe(game.Get(GamePatchProbe.GameAssembly), sink);
                Assert.True(found.StorePatch);
            }
            Assert.True(sink.Contains("Game.dll: 'store' patch present"));
        }

        [Fact]
        public void TheShippedGameDllHasNot()
        {
            string refs = Refs();
            if (refs == null) return;
            var sink = new MemoryLogSink();
            using (var game = new GameContext(refs, new Dictionary<string, byte[]>(), null))
            {
                Assembly g = game.Get(GamePatchProbe.GameAssembly);
                Assert.Equal(Path.GetFullPath(Path.Combine(refs, "Game.dll")), Path.GetFullPath(g.Location));
                Assert.False(Probe(g, sink).StorePatch);
            }
            Assert.True(sink.Contains("Game.dll: 'store' patch missing"));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ALookAlikeGameAssemblyIsReadByName(bool patched)
        {
            string source = "namespace Game { public static class GameDll { public static void OnInitialize() { } } }" +
                            (patched ? " namespace Game { static class McvsStoreSafety { static int reported; } }" : "");
            var images = new Dictionary<string, byte[]> { { "Game.dll", FixtureCompiler.Compile("Game", source) } };
            using (var game = new GameContext(TestEnvironment.NewTempDir("probe"), images, null))
            {
                Assert.Equal(patched, Probe(game.Get(GamePatchProbe.GameAssembly), new MemoryLogSink()).StorePatch);
            }
        }

        [Fact]
        public void NoGameAssemblyIsUnknown()
        {
            var sink = new MemoryLogSink();
            var logger = new Logger();
            logger.AddSink(sink);
            ClientCapabilities found = GamePatchProbe.Detect(new[] { typeof(object).Assembly, typeof(GamePatchProbe).Assembly }, logger.For("game"));
            Assert.NotNull(found);
            Assert.Null(found.StorePatch);
            Assert.True(sink.Contains("no Game assembly is loaded"));

            Assert.Null(GamePatchProbe.Detect(new Assembly[0], null).StorePatch);
            // The process-wide probe: whatever other tests have loaded meanwhile, it answers and does not throw.
            Assert.NotNull(GamePatchProbe.Detect());
        }

        [Fact]
        public void AFailingProbeIsUnknownAndLogged()
        {
            var sink = new MemoryLogSink();
            var logger = new Logger();
            logger.AddSink(sink);
            ClientCapabilities found = GamePatchProbe.Detect(Throwing(), logger.For("game"));
            Assert.NotNull(found);
            Assert.Null(found.StorePatch);
            LogEntry warning = Assert.Single(sink.Snapshot(), e => e.Level == LogLevel.Warn);
            Assert.Contains("could not be probed", warning.Message);
            Assert.IsType<BadImageFormatException>(warning.Exception);
            // Without a logger, too.
            Assert.Null(GamePatchProbe.Detect(Throwing(), null).StorePatch);
        }

        private static IEnumerable<Assembly> Throwing()
        {
            yield return typeof(object).Assembly;
            throw new BadImageFormatException("broken");
        }

        [Theory]
        [InlineData(true, "client: 'store' patch present")]
        [InlineData(false, "client: Game.dll lacks the patcher's 'store' patch")]
        [InlineData(null, "client: 'store' patch unknown (assumed present)")]
        public void TheServerRegistersWhatTheHostReports(bool? storePatch, string logged)
        {
            var sink = new MemoryLogSink();
            var reported = new ClientCapabilities { StorePatch = storePatch };
            var options = new ServerOptions
            {
                DataDir = TestEnvironment.NewTempDir("caps"), Port = 0, ConsoleLog = false, FileLog = false,
                RegisterServices = (r, c) => { }, ClientCapabilities = reported,
            };
            options.ExtraSinks.Add(sink);
            using (McvsServer server = McvsServer.Create(options))
            {
                Assert.Same(reported, server.Context.Features.Get<ClientCapabilities>());
            }
            Assert.True(sink.Contains(logged));
        }

        [Fact]
        public void WithoutAReportTheServerRegistersUnknown()
        {
            var options = new ServerOptions { DataDir = TestEnvironment.NewTempDir("caps"), Port = 0, ConsoleLog = false, FileLog = false, RegisterServices = (r, c) => { } };
            using (McvsServer server = McvsServer.Create(options))
            {
                ClientCapabilities registered = server.Context.Features.Get<ClientCapabilities>();
                Assert.NotNull(registered);
                Assert.Null(registered.StorePatch);
            }
        }
    }
}
