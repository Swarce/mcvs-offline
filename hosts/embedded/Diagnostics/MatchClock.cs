// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Platform-independent (reflection on Gameloft.Engine, no IL change): compiled into the embedded DLLs and the net8 tests.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading;

namespace McvsOffline.Embedded.Diagnostics
{
    /// <summary>
    /// Build 34 (issue #21): where each match begins and ends, for the per-match lines and counters (the watchdog's "frames:"
    /// lines, the "physics:" lines, the profile saves per match). Build 33 counted a match at every GS lobbyconfigs request, but
    /// an automatch makes two (the automatch itself, then the controller's connect that creates the GS World), so "match 1" was
    /// the 2 s hand-off between them, and the last match got no closing lines (they were written when the next match began).
    /// <para>
    /// The boundaries now come from the game's own Worlds (no IL change): <c>GameApplication.WorldAdded</c> and
    /// <c>WorldRemoved</c> (the game's events for every <c>Worlds.Add</c>/<c>Remove</c>), subscribed by reflection from the first
    /// World's physics hook (<see cref="Attach()"/>). Every match runs in a GS World of its own: the controller's connect game
    /// (<c>ServerManager._AddClientAsync</c>) creates a new headless World for each new room (automatch, private room alike),
    /// and the TS World is the first headless World of a process (QuickLaunch, at boot). So a match begins when a headless World
    /// whose <c>Server.ServerType</c> is "gs" is added (when the type is not readable: any headless World after the first), and
    /// ends at the first of: the last connection of that GS World closed (<c>ServerComponent.ConnectionClosed</c> with
    /// <c>IsConnected</c> false: the player left it, from the results screen or the pause menu), that GS World removed (the game
    /// removes an empty GS World 10 s after its last player left: <c>EmptyConnectionsGracePeriodInSeconds</c>), or the next GS
    /// World added (no end seen). The firing range has no GS World: it is not a match.
    /// </para>
    /// <para>
    /// The result is one number, <see cref="Period"/>, read lock-free (a volatile int; the physics step hooks read it under the
    /// step gate's lock): 0 before the first match, 2k-1 during match k, 2k after match k (results left, the menu, the firing
    /// range) until the next match. It only goes up. On PC the same code runs (the Steam 1.17.30 Gameloft.Engine has the same
    /// members); LAN is not covered (a LAN guest's matches are in the host's process).
    /// </para>
    /// </summary>
    public static class MatchClock
    {
        /// <summary>At most this many "match N began/ended" lines per process.</summary>
        public const int LineLimit = 200;

        /// <summary>How many World creations may try to find GameApplication.Instance before the clock gives up.</summary>
        public const int AttachTries = 8;

        private const int EndReasonSlots = 16;

        private static volatile int period;
        private static readonly object gate = new object();
        private static volatile int attachState;   // 0: not attached yet, 1: attached, 2: gave up
        private static int attachTries;
        private static volatile string attachProblem;
        private static int headlessWorlds;          // under gate
        private static int allWorlds;               // under gate: every World added (build 35: the client's too, as the physics lines count)
        private static readonly List<GsWorld> gsWorlds = new List<GsWorld>();   // under gate: the live GS Worlds, newest last
        private static readonly string[] endReasons = new string[EndReasonSlots];   // under gate, by match number
        private static int matchStartedAt;          // under gate: Environment.TickCount when the current match began
        private static int lines;

        /// <summary>Where "match N began/ended" lines go (the host: bootstrap.log, "[game]"); null: none.</summary>
        public static Action<string> Info { get; set; }

        /// <summary>
        /// Called after every change of <see cref="Period"/> with (the period before, the period now), on the thread of the game
        /// event (the game thread). The host passes the profile saves' closing line. Must not block; exceptions are swallowed.
        /// </summary>
        public static Action<int, int> PeriodChanged { get; set; }

        /// <summary>
        /// Build 40 (the tester's build-39 report, 6.9: the TS World was made again 3 to 6 times after a match, every 2.3 s, and no line
        /// said so): at most this many "TS World N created/closed" lines per start; the status line counts the rest.
        /// </summary>
        public const int TsWorldLineLimit = 40;

        /// <summary>
        /// Build 40: the game methods on the current thread's stack (the host: <c>GameDataHooks.Callers</c>), for the TS World lines;
        /// null: no caller part.
        /// </summary>
        public static Func<string> Callers { get; set; }

        private sealed class TsWorld
        {
            public object World;
            public int Number;
            public int CreatedAt;   // Environment.TickCount
        }

        private static readonly List<TsWorld> tsWorlds = new List<TsWorld>();   // under gate: the live TS Worlds (at most 8 kept)
        private static int tsCreated, tsClosed;   // under gate
        private static int tsUnfollowed;          // under gate (build 40 review): TS Worlds dropped from tsWorlds (more than 8 alive): their close is not seen
        private static int tsLines;               // Interlocked: TS World lines asked for (written up to TsWorldLineLimit)

        private sealed class GsWorld
        {
            public object World;
            public object Server;
            public int Match;
            public bool Ended;
            public Delegate ConnectionClosed;
            public EventInfo ConnectionClosedEvent;
        }

        /// <summary>0 before the first match, 2k-1 during match k, 2k after it (until the next one). Lock-free; only goes up.</summary>
        public static int Period
        {
            get { return period; }
        }

        /// <summary>True for the period of a match (odd).</summary>
        public static bool IsMatch(int periodValue)
        {
            return periodValue > 0 && (periodValue & 1) == 1;
        }

        /// <summary>The match a period belongs to: k for match k and for the time after it, 0 before the first.</summary>
        public static int MatchOf(int periodValue)
        {
            return periodValue <= 0 ? 0 : (periodValue + 1) / 2;
        }

        /// <summary>"before the first match", "match 3", "after match 3".</summary>
        public static string Name(int periodValue)
        {
            if (periodValue <= 0) return "before the first match";
            string k = MatchOf(periodValue).ToString(CultureInfo.InvariantCulture);
            return IsMatch(periodValue) ? "match " + k : "after match " + k;
        }

        /// <summary>
        /// For a closing line: "match 3 (from the creation of its GS World until the player left it)", "after match 3 (until the
        /// next match's GS World)", "before the first match". The end is the one recorded for that match ("now: no end yet" while
        /// it has none).
        /// </summary>
        public static string Span(int periodValue)
        {
            if (periodValue <= 0) return "before the first match";
            if (!IsMatch(periodValue)) return Name(periodValue) + " (until the next match's GS World)";
            string reason;
            lock (gate) reason = endReasons[MatchOf(periodValue) % EndReasonSlots];
            return Name(periodValue) + " (from the creation of its GS World until " + (reason ?? "now: no end yet") + ")";
        }

        /// <summary>
        /// Called by the physics hook for every World's Havok world (on the game thread, inside <c>new World(...)</c>): the first
        /// call that finds <c>GameApplication.Instance</c> subscribes its WorldAdded and WorldRemoved events (the client World's
        /// own add follows). Cheap after the first success; gives up after <see cref="AttachTries"/> calls. Never throws.
        /// </summary>
        public static void Attach()
        {
            if (attachState != 0) return;
            try
            {
                if (Interlocked.Increment(ref attachTries) > AttachTries)
                {
                    GiveUp("GameApplication.Instance not found in the first " + AttachTries.ToString(CultureInfo.InvariantCulture) + " World creations");
                    return;
                }
                Type type = LoadedTypes.EngineType("Gameloft.Engine.GameApplication");
                PropertyInfo instance = type == null ? null : type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                object app = instance == null ? null : instance.GetValue(null, null);
                if (app != null) Attach(app);
            }
            catch (Exception ex)
            {
                GiveUp(ex.GetType().Name + ": " + ex.Message);
            }
        }

        /// <summary>Subscribes <paramref name="app"/>'s WorldAdded and WorldRemoved (once per process); false when it cannot.</summary>
        internal static bool Attach(object app)
        {
            lock (gate)
            {
                if (attachState == 1) return true;
                try
                {
                    EventInfo added = app.GetType().GetEvent("WorldAdded", BindingFlags.Public | BindingFlags.Instance);
                    EventInfo removed = app.GetType().GetEvent("WorldRemoved", BindingFlags.Public | BindingFlags.Instance);
                    Delegate onAdded = added == null ? null : Handler(added, "WorldAddedHandler");
                    Delegate onRemoved = removed == null ? null : Handler(removed, "WorldRemovedHandler");
                    if (onAdded == null || onRemoved == null)
                    {
                        GiveUpLocked("GameApplication.WorldAdded/WorldRemoved not found or of another shape");
                        return false;
                    }
                    added.AddEventHandler(app, onAdded);
                    removed.AddEventHandler(app, onRemoved);
                    attachState = 1;
                    return true;
                }
                catch (Exception ex)
                {
                    GiveUpLocked(ex.GetType().Name + ": " + ex.Message);
                    return false;
                }
            }
        }

        private static void GiveUp(string why)
        {
            lock (gate) GiveUpLocked(why);
        }

        private static void GiveUpLocked(string why)
        {
            if (attachState != 0) return;
            attachState = 2;
            attachProblem = why;
            Line("matches: not counted (" + why + "); the per-match lines and counters stay in one period");
        }

        /// <summary>
        /// A delegate of the event's own type (<c>ItemEventHandler&lt;World&gt;</c>, <c>EventHandler&lt;Connection&gt;</c>: two
        /// parameters, the first an object, the second a reference type) bound to our static (object, object) handler: both
        /// runtimes bind a parameter of a reference type to a method parameter it is assignable to (Mono's
        /// <c>Delegate.arg_type_match</c> in the game's mscorlib; <c>MethodInfo.MakeGenericMethod</c>, the exact-signature way, is a
        /// linker stub there). Null for any other shape.
        /// </summary>
        internal static Delegate Handler(EventInfo evt, string handlerName)
        {
            Type type = evt.EventHandlerType;
            MethodInfo invoke = type == null ? null : type.GetMethod("Invoke");
            if (invoke == null || invoke.ReturnType != typeof(void)) return null;
            ParameterInfo[] parameters = invoke.GetParameters();
            if (parameters.Length != 2 || parameters[0].ParameterType != typeof(object) || parameters[1].ParameterType.IsValueType) return null;
            MethodInfo handler = typeof(MatchClock).GetMethod(handlerName, BindingFlags.NonPublic | BindingFlags.Static);
            if (handler == null) return null;
            return Delegate.CreateDelegate(type, handler, false);
        }

        private static void WorldAddedHandler(object sender, object args)
        {
            WorldAdded(Get(args, "Item"));
        }

        private static void WorldRemovedHandler(object sender, object args)
        {
            WorldRemoved(Get(args, "Item"));
        }

        private static void ConnectionClosedHandler(object sender, object connection)
        {
            ConnectionClosed(sender);
        }

        /// <summary>A World was added to <c>GameApplication.Worlds</c>: a GS World begins a match. Never throws.</summary>
        internal static void WorldAdded(object world)
        {
            try
            {
                if (world == null) return;
                int all;
                lock (gate) all = ++allWorlds;
                if (!(Get(world, "Headless") is bool) || !(bool)Get(world, "Headless")) return;   // the client World
                object server = Get(world, "Server");
                string type = (Get(server, "ServerType") as string ?? "").Trim().ToLowerInvariant();
                int before, now, number, headless;
                GsWorld previousLevel = null;
                var entry = new GsWorld { World = world, Server = server };
                TsWorld ts = null;
                int tsClosedNow = 0;
                lock (gate)
                {
                    headless = ++headlessWorlds;
                    bool gs = type == "gs" || (type != "ts" && headless > 1);
                    if (!gs)
                    {
                        ts = new TsWorld { World = world, Number = ++tsCreated, CreatedAt = Environment.TickCount };
                        tsWorlds.Add(ts);
                        if (tsWorlds.Count > 8)
                        {
                            tsWorlds.RemoveAt(0);
                            tsUnfollowed++;
                        }
                        tsClosedNow = tsClosed;
                    }
                }
                if (ts != null)
                {
                    TsLine("TS World " + ts.Number.ToString(CultureInfo.InvariantCulture) + " of this start created (World #" + all.ToString(CultureInfo.InvariantCulture) +
                           ", its headless World " + headless.ToString(CultureInfo.InvariantCulture) + ", server type " + (type.Length > 0 ? type : "not readable") +
                           "; " + tsClosedNow.ToString(CultureInfo.InvariantCulture) + " closed before it)");
                    return;
                }
                lock (gate)
                {
                    before = period;
                    number = MatchOf(before) + 1;
                    entry.Match = number;
                    if (IsMatch(before))
                    {
                        endReasons[MatchOf(before) % EndReasonSlots] = "the next match's GS World was created (no end seen)";
                        foreach (GsWorld w in gsWorlds)
                        {
                            if (w.Match == MatchOf(before) && !w.Ended) previousLevel = w;
                        }
                    }
                    endReasons[number % EndReasonSlots] = null;
                    foreach (GsWorld w in gsWorlds) w.Ended = true;   // an older GS World still alive belongs to a match that is over
                    gsWorlds.Add(entry);
                    if (gsWorlds.Count > 8) gsWorlds.RemoveAt(0);
                    matchStartedAt = Environment.TickCount;
                    now = period = 2 * number - 1;
                }
                Subscribe(entry);
                if (IsMatch(before))
                    Line("match " + MatchOf(before).ToString(CultureInfo.InvariantCulture) + " ended" + LevelPart(previousLevel) +
                         ": the next match's GS World was created (no end seen before)");
                // Build 35: numbered like the "physics: server (headless) World #3" line just before it (every World of the start,
                // the client's included); build 34 gave only the headless count ("headless World 2" for that same World).
                Line("match " + number.ToString(CultureInfo.InvariantCulture) + " began: a GS World was created (World #" +
                     all.ToString(CultureInfo.InvariantCulture) + " of this start, its headless World " + headless.ToString(CultureInfo.InvariantCulture) +
                     ", server type " + (type.Length > 0 ? type : "not readable") + "); the per-match lines and counters start again");
                Changed(before, now);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>A World was removed: a GS World whose match was still on ends it. Never throws.</summary>
        internal static void WorldRemoved(object world)
        {
            try
            {
                GsWorld entry = null;
                TsWorld ts = null;
                int created = 0, closed = 0;
                lock (gate)
                {
                    foreach (GsWorld w in gsWorlds)
                    {
                        if (ReferenceEquals(w.World, world)) entry = w;
                    }
                    if (entry != null) gsWorlds.Remove(entry);
                    foreach (TsWorld w in tsWorlds)
                    {
                        if (ReferenceEquals(w.World, world)) ts = w;
                    }
                    if (ts != null)
                    {
                        tsWorlds.Remove(ts);
                        closed = ++tsClosed;
                        created = tsCreated;
                    }
                }
                if (ts != null)
                {
                    TsLine("TS World " + ts.Number.ToString(CultureInfo.InvariantCulture) + " closed after " +
                           (unchecked(Environment.TickCount - ts.CreatedAt) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s (" +
                           created.ToString(CultureInfo.InvariantCulture) + " created and " + closed.ToString(CultureInfo.InvariantCulture) + " closed this start)");
                    return;
                }
                if (entry == null) return;
                Unsubscribe(entry);
                End(entry, "it was removed", "its GS World was removed");
            }
            catch (Exception)
            {
            }
        }

        /// <summary>A connection of a GS World's server closed: the last one (the player left it) ends its match. Never throws.</summary>
        internal static void ConnectionClosed(object server)
        {
            try
            {
                object connected = Get(server, "IsConnected");
                if (!(connected is bool) || (bool)connected) return;
                GsWorld entry = null;
                lock (gate)
                {
                    foreach (GsWorld w in gsWorlds)
                    {
                        if (ReferenceEquals(w.Server, server)) entry = w;
                    }
                }
                if (entry != null) End(entry, "the player left it", "the player left its GS World (the results screen or the pause menu)");
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Ends <paramref name="entry"/>'s match if it is the one on: <paramref name="reason"/> for the closing lines' "until ...".</summary>
        private static void End(GsWorld entry, string reason, string lineReason)
        {
            int before, now, seconds;
            lock (gate)
            {
                if (entry.Ended) return;
                entry.Ended = true;
                if (period != 2 * entry.Match - 1) return;   // a later match is on: this one was closed when it began
                before = period;
                now = period = 2 * entry.Match;
                endReasons[entry.Match % EndReasonSlots] = reason;
                seconds = Environment.TickCount - matchStartedAt;
            }
            Line("match " + entry.Match.ToString(CultureInfo.InvariantCulture) + " ended" + LevelPart(entry) + ": " + lineReason + ", " +
                 (seconds / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s after its GS World was created; its closing lines follow, and " +
                 "the counters count 'after match " + entry.Match.ToString(CultureInfo.InvariantCulture) + "' until the next match");
            Changed(before, now);
        }

        private static void Subscribe(GsWorld entry)
        {
            try
            {
                if (entry.Server == null) return;
                EventInfo evt = entry.Server.GetType().GetEvent("ConnectionClosed", BindingFlags.Public | BindingFlags.Instance);
                Delegate handler = evt == null ? null : Handler(evt, "ConnectionClosedHandler");
                if (handler == null) return;
                evt.AddEventHandler(entry.Server, handler);
                entry.ConnectionClosed = handler;
                entry.ConnectionClosedEvent = evt;
            }
            catch (Exception)
            {
            }
        }

        private static void Unsubscribe(GsWorld entry)
        {
            try
            {
                if (entry.ConnectionClosed != null) entry.ConnectionClosedEvent.RemoveEventHandler(entry.Server, entry.ConnectionClosed);
            }
            catch (Exception)
            {
            }
        }

        private static void Changed(int before, int now)
        {
            try
            {
                Action<int, int> changed = PeriodChanged;
                if (changed != null) changed(before, now);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 40: a TS World line with the game methods that created or closed it ("…, for ServerManager.X &lt;- …"), up to
        /// <see cref="TsWorldLineLimit"/> per start; the caller chain is read only for a line that is written. Never throws.
        /// </summary>
        private static void TsLine(string text)
        {
            try
            {
                if (Interlocked.Increment(ref tsLines) > TsWorldLineLimit) return;
                Action<string> info = Info;
                if (info == null) return;
                string callers = null;
                Func<string> read = Callers;
                if (read != null) callers = read();
                info(text + ", for " + (string.IsNullOrEmpty(callers) ? "?" : callers));
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 40: the status line's TS World part once a TS World was made again (", TS Worlds 7 created, 6 closed"; with "; 2 more TS
        /// World lines not written (at most 40 per start)" when the limit was reached), "" while there was at most one.
        /// </summary>
        private static string TsPart()
        {
            int created, closed, unfollowed;
            lock (gate)
            {
                created = tsCreated;
                closed = tsClosed;
                unfollowed = tsUnfollowed;
            }
            if (created <= 1 && closed == 0) return "";
            return ", TS Worlds " + created.ToString(CultureInfo.InvariantCulture) + " created, " + closed.ToString(CultureInfo.InvariantCulture) + " closed" +
                   // Build 40 review: a TS World dropped from the list (more than 8 alive at once) is not seen when it closes.
                   (unfollowed > 0 ? " (" + unfollowed.ToString(CultureInfo.InvariantCulture) + " not followed to their close: more than 8 alive at once)" : "") +
                   McvsOffline.Embedded.LogWords.NotWritten(Volatile.Read(ref tsLines) - TsWorldLineLimit, "TS World",
                                                            "at most " + TsWorldLineLimit.ToString(CultureInfo.InvariantCulture) + " per start");
        }

        private static void Line(string text)
        {
            try
            {
                Action<string> info = Info;
                if (info != null && Interlocked.Increment(ref lines) <= LineLimit) info(text);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Build 38 (the build-37 report, item 8: Map04's match had no level name in the log): " (level Levels/Rooftop/Rooftop.level)"
        /// from the GS World's <c>World.CurrentLevelPath</c>, read once when the match ends (at its creation no level is loaded yet);
        /// " (level not known)" when it cannot be read. Never throws.
        /// </summary>
        private static string LevelPart(GsWorld entry)
        {
            string level = entry == null ? null : LevelOf(entry.World);
            return string.IsNullOrEmpty(level) ? " (level not known)" : " (level " + level + ")";
        }

        /// <summary>The World's <c>CurrentLevelPath</c>, or null. Never throws.</summary>
        internal static string LevelOf(object world)
        {
            try
            {
                return Get(world, "CurrentLevelPath") as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Build 38: the current match's level for the status line (one read of its GS World), or null.</summary>
        private static string CurrentLevel(int match)
        {
            GsWorld current = null;
            lock (gate)
            {
                foreach (GsWorld w in gsWorlds)
                {
                    if (w.Match == match && !w.Ended) current = w;
                }
            }
            return current == null ? null : LevelOf(current.World);
        }

        private static object Get(object target, string name)
        {
            if (target == null) return null;
            PropertyInfo p = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(target, null);
            FieldInfo f = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return f == null ? null : f.GetValue(target);
        }

        /// <summary>
        /// The status line's part: "matches: 2, now match 2 (its GS World created 35.2 s ago, level Levels/DogDays/DogDays.level)" (build 38:
        /// the level once its World has one), "matches: 2, now after match 2 (until the
        /// next match's GS World)", "matches: none yet", "matches: not counted (...)".
        /// </summary>
        public static string Describe()
        {
            if (attachState == 2) return "matches: not counted (" + (attachProblem ?? "?") + ")";
            return DescribeMatches() + TsPart();
        }

        private static string DescribeMatches()
        {
            int p = period;
            if (attachState == 0) return "matches: none yet (the GS World events are not bound yet)";
            if (p == 0) return "matches: none yet";
            if (!IsMatch(p)) return "matches: " + MatchOf(p).ToString(CultureInfo.InvariantCulture) + ", now " + Span(p);
            int since;
            lock (gate) since = Environment.TickCount - matchStartedAt;
            string level = CurrentLevel(MatchOf(p));
            return "matches: " + MatchOf(p).ToString(CultureInfo.InvariantCulture) + ", now match " + MatchOf(p).ToString(CultureInfo.InvariantCulture) +
                   " (its GS World created " + (since / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s ago" +
                   (string.IsNullOrEmpty(level) ? "" : ", level " + level) + ")";
        }

        /// <summary>
        /// The members the clock uses, checked on the real assemblies (tests): GameApplication's two events, ItemEventArgs.Item,
        /// World.Headless, World.Server and (build 38) World.CurrentLevelPath, ServerComponent.ServerType, IsConnected and ConnectionClosed, and that a handler of
        /// each event's own type can be made. Each problem is one text; none: an empty list.
        /// </summary>
        internal static List<string> Verify(Func<string, Type> resolve)
        {
            var problems = new List<string>();
            Type app = resolve("Gameloft.Engine.GameApplication");
            Type world = resolve("Gameloft.Engine.World");
            Type server = resolve("Gameloft.Engine.ServerComponent");
            if (app == null || world == null || server == null)
            {
                problems.Add("GameApplication, World or ServerComponent not found");
                return problems;
            }
            foreach (string name in new[] { "WorldAdded", "WorldRemoved" })
            {
                EventInfo evt = app.GetEvent(name, BindingFlags.Public | BindingFlags.Instance);
                if (evt == null || Handler(evt, name == "WorldAdded" ? "WorldAddedHandler" : "WorldRemovedHandler") == null)
                {
                    problems.Add("GameApplication." + name + " missing or of another shape");
                    continue;
                }
                Type args = evt.EventHandlerType.GetMethod("Invoke").GetParameters()[1].ParameterType;
                PropertyInfo item = args.GetProperty("Item", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (item == null || item.PropertyType != world) problems.Add(args.Name + ".Item is not a World");
            }
            PropertyInfo instance = app.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            if (instance == null || instance.PropertyType != app) problems.Add("GameApplication.Instance missing");
            PropertyInfo headless = world.GetProperty("Headless", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (headless == null || headless.PropertyType != typeof(bool)) problems.Add("World.Headless missing or not a bool");
            // Build 38: the level of a match's closing line.
            PropertyInfo levelPath = world.GetProperty("CurrentLevelPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (levelPath == null || levelPath.PropertyType != typeof(string)) problems.Add("World.CurrentLevelPath missing or not a string");
            PropertyInfo serverProperty = world.GetProperty("Server", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (serverProperty == null || serverProperty.PropertyType != server) problems.Add("World.Server missing or not a ServerComponent");
            PropertyInfo type = server.GetProperty("ServerType", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (type == null || type.PropertyType != typeof(string)) problems.Add("ServerComponent.ServerType missing or not a string");
            PropertyInfo connected = server.GetProperty("IsConnected", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (connected == null || connected.PropertyType != typeof(bool)) problems.Add("ServerComponent.IsConnected missing or not a bool");
            EventInfo closed = server.GetEvent("ConnectionClosed", BindingFlags.Public | BindingFlags.Instance);
            if (closed == null || Handler(closed, "ConnectionClosedHandler") == null) problems.Add("ServerComponent.ConnectionClosed missing or of another shape");
            return problems;
        }

        /// <summary>Tests: a fresh clock (period 0, not attached, no World seen).</summary>
        internal static void Reset()
        {
            lock (gate)
            {
                period = 0;
                attachState = 0;
                attachTries = 0;
                attachProblem = null;
                headlessWorlds = 0;
                allWorlds = 0;
                gsWorlds.Clear();
                for (int i = 0; i < endReasons.Length; i++) endReasons[i] = null;
                lines = 0;
                tsWorlds.Clear();
                tsCreated = tsClosed = tsLines = tsUnfollowed = 0;
            }
        }
    }
}
