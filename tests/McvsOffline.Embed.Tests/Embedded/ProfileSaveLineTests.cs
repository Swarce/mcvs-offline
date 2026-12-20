using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using McvsOffline.Embed.Tests.Support;
using Xunit;

namespace McvsOffline.Embed.Tests.Embedded
{
    /// <summary>
    /// Build 32 diagnostics: each profile save (<c>TObject.FromObject</c> of a GameObject, from
    /// <c>GameProfileSection.FromGameObject</c> in <c>PlayerProfileComponent.DoSaveProfile</c>) gets a "profile: save" line with
    /// its World and the game methods that asked for it; a profile text read gets its callers in the "templates:" line. Run on a
    /// fixture assembly named "Game" whose types have the game's names and shapes (async state machines and an async lambda as in
    /// <c>GameplayComponent.OnMatchOverAsync</c>), calling the real <c>GameDataHooks</c> (compiled into the fixture).
    /// </summary>
    [Collection("GameHooks")]
    public class ProfileSaveLineTests
    {
        private const string GameSource = @"
using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
namespace Gameloft.Engine
{
    public class ServerComponent { public string ServerType { get; set; } }
    public class World { public bool? IsServer { get; set; } public ServerComponent Server { get; set; } }
    public class GameObject
    {
        public World World { get; set; }
        // As Gameloft.Engine: the static default template, null only while the first GameObject's InitTemplate builds it.
        public object DefaultTemplate { get; set; } = new object();

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void InitTemplate()
        {
            long started = McvsOffline.GameDataHooks.TemplateClock();
            McvsOffline.GameDataHooks.TemplateFromObject(this, started);
        }
    }
}
namespace Game
{
    public class GameProfileSection
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void FromGameObject(Gameloft.Engine.GameObject go)
        {
            long started = McvsOffline.GameDataHooks.TemplateClock();
            McvsOffline.GameDataHooks.TemplateFromObject(go, started);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void GetTemplate()
        {
            long started = McvsOffline.GameDataHooks.TemplateClock();
            McvsOffline.GameDataHooks.TemplateRead(""DefaultProfile.tx"", started, started, 3, 11368);
        }
    }
    public class ProfileComponent
    {
        public async Task SaveProfile(bool forceSaveIfPaused = false) { await DoSaveProfile(); }
        protected virtual Task DoSaveProfile() { return Task.FromResult(true); }
    }
    public class PlayerProfileComponent : ProfileComponent
    {
        public Gameloft.Engine.GameObject GameObject;
        public GameProfileSection Section = new GameProfileSection();
        protected override async Task DoSaveProfile()
        {
            Section.FromGameObject(GameObject);
            await Task.Yield();
        }
        public override string ToString() { return ""profile""; }
    }
    public class GameplayComponent
    {
        public Task OnMatchOverAsync(PlayerProfileComponent playerProfile)
        {
            Func<Task> func = async delegate
            {
                await playerProfile.SaveProfile();
            };
            return func();
        }
    }
    public class OfflineBotsGameplayComponent
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void OnControlMessageReceived(PlayerProfileComponent profile)
        {
            profile.SaveProfile(true).Wait();
        }
    }
    public class ProfileManagerComponent
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void LoadProfile(PlayerProfileComponent profile) { profile.Section.GetTemplate(); }
    }
    public static class JsonHelper
    {
        // The patched NormalizeJsonString's shape: the cache first, else the game's code and then RememberNormalizedJson.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static string NormalizeJsonString(string json)
        {
            string cached = McvsOffline.GameDataHooks.CachedNormalizedJson(json);
            if (cached != null) return cached;
            GC.Collect(0);
            return McvsOffline.GameDataHooks.RememberNormalizedJson(""normalized"", json);
        }
    }
    public class ProfileSaveRequest
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public string Build(string json) { return JsonHelper.NormalizeJsonString(json); }
    }
}";

        [Fact]
        public void EachSaveNamesItsWorldAndCallersAndTheOneBefore()
        {
            // The hooks are compiled into the fixture (the test assembly itself holds a GameDataHooks): their own frames are left
            // out by namespace, as on the device by assembly.
            byte[] game = FixtureCompiler.Compile("Game", GameSource, FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"));
            using (var box = new FixtureCompiler.Sandbox().With("Game", game))
            {
                Type hooks = box.Get("Game").GetType("McvsOffline.GameDataHooks", true);
                hooks.GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                var lines = new List<string>();
                hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(l => { lock (lines) lines.Add(l); }) });
                Assembly g = box.Get("Game");

                object Go(bool? isServer, string serverType)
                {
                    object server0 = Activator.CreateInstance(g.GetType("Gameloft.Engine.ServerComponent", true));
                    server0.GetType().GetProperty("ServerType").SetValue(server0, serverType);
                    object world = Activator.CreateInstance(g.GetType("Gameloft.Engine.World", true));
                    world.GetType().GetProperty("IsServer").SetValue(world, isServer);
                    world.GetType().GetProperty("Server").SetValue(world, server0);
                    object go = Activator.CreateInstance(g.GetType("Gameloft.Engine.GameObject", true));
                    go.GetType().GetProperty("World").SetValue(go, world);
                    return go;
                }

                object Profile(object go)
                {
                    object p = Activator.CreateInstance(g.GetType("Game.PlayerProfileComponent", true));
                    p.GetType().GetField("GameObject").SetValue(p, go);
                    return p;
                }

                // The GS's match-over save (an async lambda), then the TS's bot-match save.
                object gs = Profile(Go(true, "gs")), ts = Profile(Go(true, "ts")), client = Profile(Go(false, null));
                object gameplay = Activator.CreateInstance(g.GetType("Game.GameplayComponent", true));
                ((Task)gameplay.GetType().GetMethod("OnMatchOverAsync").Invoke(gameplay, new[] { gs })).Wait();
                object bots = Activator.CreateInstance(g.GetType("Game.OfflineBotsGameplayComponent", true));
                bots.GetType().GetMethod("OnControlMessageReceived").Invoke(bots, new[] { ts });
                ((Task)gameplay.GetType().GetMethod("OnMatchOverAsync").Invoke(gameplay, new[] { client })).Wait();
                object manager = Activator.CreateInstance(g.GetType("Game.ProfileManagerComponent", true));
                manager.GetType().GetMethod("LoadProfile").Invoke(manager, new[] { gs });

                List<string> saves = lines.FindAll(l => l.StartsWith("profile: ", StringComparison.Ordinal));
                Assert.Equal(3, saves.Count);
                const string chain = "GameProfileSection.FromGameObject <- PlayerProfileComponent.DoSaveProfile <- ProfileComponent.SaveProfile <- ";
                Assert.StartsWith("profile: save in the GS World, for " + chain + "GameplayComponent.OnMatchOverAsync; FromObject ", saves[0]);
                Assert.EndsWith("; the first of this start", saves[0]);
                Assert.StartsWith("profile: save in the TS World, for " + chain + "OfflineBotsGameplayComponent.OnControlMessageReceived", saves[1]);
                Assert.Contains(" after the previous one, from its FromObject's end to this one's (GS: " + chain + "GameplayComponent.OnMatchOverAsync", saves[1]);
                Assert.StartsWith("profile: save in the client World, for " + chain + "GameplayComponent.OnMatchOverAsync", saves[2]);
                Assert.Contains(" after the previous one, from its FromObject's end to this one's (TS: ", saves[2]);
                string read = lines.Find(l => l.StartsWith("templates: DefaultProfile.tx read in ", StringComparison.Ordinal));
                Assert.NotNull(read);
                Assert.EndsWith("(patch 'templates'); for GameProfileSection.GetTemplate <- ProfileManagerComponent.LoadProfile", read);

                // A FromObject of anything else adds no profile line; the lines stop at the limit.
                hooks.GetMethod("TemplateFromObject").Invoke(null, new object[] { new List<int>(), hooks.GetMethod("TemplateClock").Invoke(null, null) });
                int limit = (int)hooks.GetField("ProfileLineLimit").GetValue(null);
                for (int i = 0; i < limit + 5; i++) bots.GetType().GetMethod("OnControlMessageReceived").Invoke(bots, new[] { ts });
                Assert.Equal(limit, lines.FindAll(l => l.StartsWith("profile: ", StringComparison.Ordinal)).Count);
                hooks.GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                hooks.GetMethod("Configure").Invoke(null, new object[] { null });
            }
        }

        /// <summary>
        /// Build 33 (issue #21: 85-432 ms normalizes in the middle of a match): a large normalize's line names its thread (and whether
        /// it is the game thread), the garbage collections during it, the game methods that asked for it and the last profile
        /// save's World with how long before it started; the status line counts the saves per World, in all and in this match.
        /// </summary>
        [Fact]
        public void ALargeNormalizeNamesItsThreadCallersGcAndTheLastSave()
        {
            byte[] game = FixtureCompiler.Compile("Game", GameSource, FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"));
            using (var box = new FixtureCompiler.Sandbox().With("Game", game))
            {
                Assembly g = box.Get("Game");
                Type hooks = g.GetType("McvsOffline.GameDataHooks", true);
                hooks.GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                var lines = new List<string>();
                hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(l => { lock (lines) lines.Add(l); }) });
                int match = 0;   // build 34: the match period (match k is 2k-1)
                int gameThread = 0;
                hooks.GetProperty("MatchPeriod").SetValue(null, new Func<int>(() => match));
                hooks.GetProperty("GameThreadId").SetValue(null, new Func<int>(() => gameThread));
                hooks.GetProperty("GameThreadName").SetValue(null, new Func<string>(() => "Thread-31"));
                try
                {
                    object request = Activator.CreateInstance(g.GetType("Game.ProfileSaveRequest", true));
                    MethodInfo build = request.GetType().GetMethod("Build");
                    int min = (int)hooks.GetField("NormalizeLogMinChars").GetValue(null);
                    string Big(char c) => "{\"k\":\"" + new string(c, min) + "\"}";

                    // No save yet, on the "game" thread: no managed name (as the game's), so its native one (build 34).
                    object result = null;
                    var gameWorker = new System.Threading.Thread(() =>
                    {
                        gameThread = Environment.CurrentManagedThreadId;
                        result = build.Invoke(request, new object[] { Big('a') });
                    });
                    gameWorker.Start();
                    gameWorker.Join();
                    Assert.Equal("normalized", result);
                    string first = lines.Find(l => l.StartsWith("json normalize: ", StringComparison.Ordinal));
                    Assert.NotNull(first);
                    Assert.Contains("; thread 'Thread-31' #" + gameThread + " (the game thread)", first);
                    gameThread = -5;   // that thread is gone and its id may be given to the next one: no game thread from here on
                    Assert.Matches(@"; GC gen0 \+[1-9]\d*(, gen\d+ \+\d+)? during it", first);
                    Assert.Contains("; for JsonHelper.NormalizeJsonString <- ProfileSaveRequest.Build", first);
                    Assert.EndsWith("; the last profile save: none yet", first);
                    Assert.Contains("profile saves by World: none yet", (string)hooks.GetMethod("Describe").Invoke(null, null));

                    // A GS save in match 2, then a normalize on another thread.
                    match = 3;
                    object server0 = Activator.CreateInstance(g.GetType("Gameloft.Engine.ServerComponent", true));
                    server0.GetType().GetProperty("ServerType").SetValue(server0, "gs");
                    object world = Activator.CreateInstance(g.GetType("Gameloft.Engine.World", true));
                    world.GetType().GetProperty("IsServer").SetValue(world, (bool?)true);
                    world.GetType().GetProperty("Server").SetValue(world, server0);
                    object go = Activator.CreateInstance(g.GetType("Gameloft.Engine.GameObject", true));
                    go.GetType().GetProperty("World").SetValue(go, world);
                    object profile = Activator.CreateInstance(g.GetType("Game.PlayerProfileComponent", true));
                    profile.GetType().GetField("GameObject").SetValue(profile, go);
                    object gameplay = Activator.CreateInstance(g.GetType("Game.GameplayComponent", true));
                    ((Task)gameplay.GetType().GetMethod("OnMatchOverAsync").Invoke(gameplay, new[] { profile })).Wait();
                    ((Task)gameplay.GetType().GetMethod("OnMatchOverAsync").Invoke(gameplay, new[] { profile })).Wait();
                    System.Threading.Thread.Sleep(20);
                    var worker = new System.Threading.Thread(() => build.Invoke(request, new object[] { Big('b') })) { Name = "pool-worker" };
                    worker.Start();
                    worker.Join();
                    string second = lines.FindLast(l => l.StartsWith("json normalize: ", StringComparison.Ordinal));
                    Assert.NotSame(first, second);
                    Assert.Contains("; thread 'pool-worker' #", second);
                    Assert.Contains(" (not the game thread)", second);
                    var since = System.Text.RegularExpressions.Regex.Match(second, @"; the last profile save: the GS World's, (\d+\.\d+) ms before$");
                    Assert.True(since.Success, second);
                    Assert.InRange(double.Parse(since.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 15.0, 10000.0);

                    string status = (string)hooks.GetMethod("Describe").Invoke(null, null);
                    Assert.Contains("; profile saves by World: GS 2 (match 2 so far: GS 2)", status);
                    var unnamed = new System.Threading.Thread(() => build.Invoke(request, new object[] { Big('c') }));
                    unnamed.Start();
                    unnamed.Join();
                    Assert.Contains("; thread (no name) #", lines.FindLast(l => l.StartsWith("json normalize: ", StringComparison.Ordinal)));
                    match = 4;
                    Assert.Contains("; profile saves by World: GS 2 (after match 2 so far: none)", (string)hooks.GetMethod("Describe").Invoke(null, null));
                    match = 5;
                    Assert.Contains("; profile saves by World: GS 2 (match 3 so far: none)", (string)hooks.GetMethod("Describe").Invoke(null, null));
                    // Counted past the line limit too.
                    int limit = (int)hooks.GetField("ProfileLineLimit").GetValue(null);
                    for (int i = 0; i < limit + 3; i++)
                        ((Task)gameplay.GetType().GetMethod("OnMatchOverAsync").Invoke(gameplay, new[] { profile })).Wait();
                    Assert.Contains("; profile saves by World: GS " + (limit + 5) + " (match 3 so far: GS " + (limit + 3) + ")",
                                    (string)hooks.GetMethod("Describe").Invoke(null, null));
                }
                finally
                {
                    hooks.GetProperty("MatchPeriod").SetValue(null, null);
                    hooks.GetProperty("GameThreadId").SetValue(null, null);
                    hooks.GetProperty("GameThreadName").SetValue(null, null);
                    hooks.GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                    hooks.GetMethod("Configure").Invoke(null, new object[] { null });
                }
            }
        }

        /// <summary>
        /// Build 34: the device's "profile saves by World: ? 1" was the first GameObject of the process building GameObject's
        /// default template (<c>GameObject.InitTemplate</c>, from World..ctor in GameApplication..ctor), not a save: it keeps its
        /// line, says so, and is counted apart; the saves after it are counted as before.
        /// </summary>
        [Fact]
        public void TheDefaultTemplateBuildIsNotCountedAsASave()
        {
            byte[] game = FixtureCompiler.Compile("Game", GameSource, FixtureCompiler.RepoSource("hosts", "embedded", "GameDataHooks.cs"));
            using (var box = new FixtureCompiler.Sandbox().With("Game", game))
            {
                Assembly g = box.Get("Game");
                Type hooks = g.GetType("McvsOffline.GameDataHooks", true);
                hooks.GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                var lines = new List<string>();
                hooks.GetMethod("Configure").Invoke(null, new object[] { new Action<string>(l => { lock (lines) lines.Add(l); }) });
                try
                {
                    object first = Activator.CreateInstance(g.GetType("Gameloft.Engine.GameObject", true));
                    first.GetType().GetProperty("World").SetValue(first, Activator.CreateInstance(g.GetType("Gameloft.Engine.World", true)));
                    first.GetType().GetProperty("DefaultTemplate").SetValue(first, null);
                    first.GetType().GetMethod("InitTemplate").Invoke(first, null);
                    // Build 35: the "templates:" prefix, not the closing lines' "profile:".
                    Assert.DoesNotContain(lines, l => l.StartsWith("profile: ", StringComparison.Ordinal));
                    string line = lines.Single(l => l.StartsWith("templates: GameObject's default template", StringComparison.Ordinal));
                    Assert.StartsWith("templates: GameObject's default template, not a profile save: TObject.FromObject(GameObject) in the ? World, " +
                                      "for GameObject.InitTemplate; FromObject ", line);
                    Assert.EndsWith(" ms; built once per process, not counted as a save", line);
                    string status = (string)hooks.GetMethod("Describe").Invoke(null, null);
                    Assert.Contains("; profile saves by World: none yet; 1 FromObject(GameObject) not a save (GameObject's default template)", status);

                    // A save after it: counted, and the first save of the start.
                    object server0 = Activator.CreateInstance(g.GetType("Gameloft.Engine.ServerComponent", true));
                    server0.GetType().GetProperty("ServerType").SetValue(server0, "ts");
                    object world = Activator.CreateInstance(g.GetType("Gameloft.Engine.World", true));
                    world.GetType().GetProperty("IsServer").SetValue(world, (bool?)true);
                    world.GetType().GetProperty("Server").SetValue(world, server0);
                    object go = Activator.CreateInstance(g.GetType("Gameloft.Engine.GameObject", true));
                    go.GetType().GetProperty("World").SetValue(go, world);
                    object profile = Activator.CreateInstance(g.GetType("Game.PlayerProfileComponent", true));
                    profile.GetType().GetField("GameObject").SetValue(profile, go);
                    ((Task)g.GetType("Game.ProfileComponent", true).GetMethod("SaveProfile").Invoke(profile, new object[] { false })).Wait();
                    string save = lines.Last(l => l.StartsWith("profile: ", StringComparison.Ordinal));
                    Assert.StartsWith("profile: save in the TS World, for ", save);
                    Assert.EndsWith("; the first of this start", save);
                    Assert.Contains("; profile saves by World: TS 1; 1 FromObject(GameObject) not a save (GameObject's default template)",
                                    (string)hooks.GetMethod("Describe").Invoke(null, null));
                }
                finally
                {
                    hooks.GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                    hooks.GetMethod("Configure").Invoke(null, new object[] { null });
                }
            }
        }
    }
}
