using System;
using System.Collections.Generic;
using McvsOffline.Embedded.Diagnostics;

namespace McvsOffline.Embed.Tests.Support
{
    /// <summary>
    /// Look-alikes of the game members <see cref="MatchClock"/> reads (Gameloft.Engine: <c>GameApplication.WorldAdded</c> and
    /// <c>WorldRemoved</c> of type <c>ItemEventHandler&lt;World&gt;</c> with <c>ItemEventArgs&lt;T&gt;.Item</c>, <c>World.Headless</c>,
    /// <c>World.Server</c>, <c>ServerComponent.ServerType</c>, <c>IsConnected</c> and the <c>EventHandler&lt;Connection&gt;
    /// ConnectionClosed</c> event). RealGameReflectionTests checks the same members on the real assemblies of both builds.
    /// </summary>
    public static class MatchClockFakes
    {
        public sealed class ItemEventArgs<T> : EventArgs
        {
            public ItemEventArgs(T item)
            {
                Item = item;
            }

            public T Item { get; private set; }
        }

        public delegate void ItemEventHandler<T>(object sender, ItemEventArgs<T> e);

        public sealed class Connection
        {
        }

        public sealed class ServerComponent
        {
            public string ServerType { get; set; }

            public bool IsConnected { get { return Connections > 0; } }

            public int Connections { get; set; }

            public event EventHandler<Connection> ConnectionClosed;

            /// <summary>One connection goes (the game: RemoveConnectionAsync, then OnConnectionClosed).</summary>
            public void Close()
            {
                if (Connections > 0) Connections--;
                EventHandler<Connection> handler = ConnectionClosed;
                if (handler != null) handler(this, new Connection());
            }

            public int Subscribers { get { return ConnectionClosed == null ? 0 : ConnectionClosed.GetInvocationList().Length; } }
        }

        public sealed class World
        {
            public bool Headless { get; set; }

            public ServerComponent Server { get; set; }

            /// <summary>Build 38: the game's World.CurrentLevelPath (null until a level is loaded).</summary>
            public string CurrentLevelPath { get; set; }
        }

        public sealed class GameApplication
        {
            public readonly List<World> Worlds = new List<World>();

            public event ItemEventHandler<World> WorldAdded;

            public event ItemEventHandler<World> WorldRemoved;

            public World Add(bool headless, string serverType, int connections = 1)
            {
                var world = new World { Headless = headless, Server = new ServerComponent { ServerType = serverType, Connections = connections } };
                Worlds.Add(world);
                ItemEventHandler<World> handler = WorldAdded;
                if (handler != null) handler(this, new ItemEventArgs<World>(world));
                return world;
            }

            public void Remove(World world)
            {
                Worlds.Remove(world);
                ItemEventHandler<World> handler = WorldRemoved;
                if (handler != null) handler(this, new ItemEventArgs<World>(world));
            }

            /// <summary>The boot: the client World, then the TS World (QuickLaunch).</summary>
            public void Boot()
            {
                Add(false, null, 0);
                Add(true, "ts");
            }
        }

        /// <summary>A fresh clock attached to a new look-alike application that has booted (client and TS Worlds).</summary>
        public static GameApplication Attached(List<string> lines = null)
        {
            MatchClock.Reset();
            MatchClock.Info = lines == null ? (Action<string>)null : l => { lock (lines) lines.Add(l); };
            var app = new GameApplication();
            if (!MatchClock.Attach(app)) throw new InvalidOperationException("the match clock did not attach");
            app.Boot();
            // Build 40: the boot's "TS World 1 of this start created" line is left out here (MatchClockTests checks it on its own).
            if (lines != null) lock (lines) lines.RemoveAll(l => l.StartsWith("TS World ", StringComparison.Ordinal));
            return app;
        }

        /// <summary>Back to a fresh clock with no callbacks.</summary>
        public static void Detach()
        {
            MatchClock.Reset();
            MatchClock.Info = null;
            MatchClock.PeriodChanged = null;
            MatchClock.Callers = null;
        }
    }
}
