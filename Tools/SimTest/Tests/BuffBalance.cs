using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;
using RoomKind = Arena.RoomKind;

// What a buff room is worth against what its cell costs (Docs/BuffRooms.md). First a table with no fighting: how much bigger a wave gets with each
// cell (Game.ExpansionScale), and each stack's buff over it. Then a duo of Good bots plays the same two waves on maps with that many copies on: how
// long a wave took, kills and health lost (share of max health) a minute standing, and whether they lived. "Plain" is as many ordinary rooms.
// Run: run.sh 1 1 buffbal [wave] [seeds] [Foundry:3,Plain:3,None:0,...] (parts run side by side by naming different rooms).
static partial class Program
{
    static int BuffSeed0 => int.Parse(Environment.GetEnvironmentVariable("SEED0") ?? "1");  // SEED0=<n>: start from another seed, to run seeds side by side

    static void BuffBalanceReport(float dt, int wave, int seeds, string list)
    {
        string cc = Environment.GetEnvironmentVariable("CELLCROWD");  // CELLCROWD=<early>,<late>: try other crowd shares a cell
        if (cc != null) { var v = Array.ConvertAll(cc.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); Game.CellCrowdEarly = v[0]; Game.CellCrowd = v[1]; }
        if (list == "")
        {
            Console.WriteLine("  cells | the wave's size, waves 1-10 | after wave 10");
            for (int n = 0; n <= Expansion.CellsPerMap; n++)
                Console.WriteLine("  {0,5} | x{1:0.00} | x{2:0.00}", n, CrowdWith(n, 5), CrowdWith(n, 15));
            Console.WriteLine("  copies | Foundry: damage / wave size, waves 1-10 | after 10 | Bunker: toughness / wave size, waves 1-10 | after 10");
            foreach (int n in new[] { 1, 2, 3, 5, 8, 12 })
            {
                float early = CrowdWith(n, 5) / CrowdWith(0, 5), late = CrowdWith(n, 15) / CrowdWith(0, 15);
                float foundry = BuffRooms.Up(BuffRooms.FoundryDamage, n), bunker = BuffRooms.Up(BuffRooms.BunkerTough, n);
                Console.WriteLine("  {0,6} | x{1:0.00} | x{2:0.00} | x{3:0.00} | x{4:0.00}", n, foundry / early, foundry / late, bunker / early, bunker / late);
            }
            return;
        }
        foreach (var part in list.Split(','))
        {
            var kv = part.Split(':');
            int copies = int.Parse(kv[1]);
            var runs = Enumerable.Range(BuffSeed0, seeds).Select(s => BuffWave(dt, wave, s * 37, kv[0], copies)).ToList();
            Console.WriteLine("  {0,-10} x{1,-2} | crowd x{2:0.00} | {3,4:0} s a wave | {4,4:0} kills a minute | {5,4:0}% of max health lost a minute standing | {6}/{7} lived | on: {8:0}", kv[0], copies, runs.Average(r => r[0]), runs.Average(r => r[1]),
                60f * runs.Sum(r => r[4]) / runs.Sum(r => r[1]), 60f * runs.Sum(r => r[2]) / runs.Sum(r => r[7]), runs.Count(r => r[5] > 0f), runs.Count, runs.Average(r => r[6]));
        }
    }

    /// How much bigger wave `wave` is with this many one-cell rooms built.
    static float CrowdWith(int cells, int wave)
    {
        var s = new Session { AutoStart = 1 };
        s.Host(nextPort++, "A", Role.Tank, 0);
        var g = s.Game;
        for (int f = 0; f < 600 && g.State == MatchState.Idle; f++)
            Step(s, 1f / 60f);
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f);  // (after the start, which reads the lobby's)
        g.Expanded.Clear();
        g.Expanded.AddRange(Expansion.GridCore());
        AddRooms(g, "Plain", cells);
        g.RoomsUp = true;
        g.Wave = wave;
        float x = g.ExpansionScale;
        if (Environment.GetEnvironmentVariable("CROWDDBG") != null)
            Console.WriteLine("  {0} cells: on {1}, {2}: {3}", cells, g.RoomsOn, g.ArenaKind, string.Join(" ", g.ExpansionWorld.Areas.Select((r, i) => (r.Core ? "c" : r.Sealed ? "s" : "") + r.Size.X.ToString("0") + "x" + r.Size.Y.ToString("0")).ToArray()));
        s.Leave("");
        return x;
    }

    /// `n` one-cell rooms on the map, on if they're buff rooms, at the spots nearest the core.
    static void AddRooms(Game g, string name, int n)
    {
        var card = name == "Plain" || name == "None" ? PieceCard.None : (PieceCard)Enum.Parse(typeof(PieceCard), name, true);
        for (int k = 0; k < n; k++)
        {
            var q = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono)[0].Rooms[0];
            q.Owner = 1;
            var d = RoomCards.Of(card);
            if (d != null) { q.Kind = RoomKind.Buff; q.Mini = (byte)d.Buff; q.On = true; }
            g.Expanded.Add(q);
        }
        typeof(Game).GetField("expWorld", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(g, null);
    }

    /// One duo's two waves: { wave size, seconds, % of max health taken, downs, kills } a wave, lived, copies on, seconds standing a wave.
    static float[] BuffWave(float dt, int wave, int seed, string name, int copies)
    {
        bool keepLong = Game.LongRunDefault, keepQuick = Session.QuickDefault;
        Game.LongRunDefault = true; Session.QuickDefault = false;
        Game.SeedForTests(seed);
        var host = new Session { AutoStart = 2, StartWave = wave };
        host.Game.Bot = true; host.Game.BotLevel = BotSkill.Good; host.Game.BotRerolls = false;
        int port = nextPort++;
        host.Host(port, "A", Role.Tank, 0);
        host.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        host.Diff.Set(DiffKnob.Campaign, 1f);
        var c = new Session(); c.Game.Bot = true; c.Game.BotLevel = BotSkill.Good; c.Game.BotRerolls = false;
        c.Join("127.0.0.1", port, "B", Role.Dps, 0);
        WaitForGame(host, c, dt);
        var g = host.Game;
        AddRooms(g, name, copies);
        typeof(Game).GetMethod("BroadcastExpansion", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        float time = 0f, scale = 0f, taken = 0f, downs = 0f, kills = 0f, up = 0f;
        int seen = 0, cur = -1, from = g.Wave;
        var hurt0 = new Dictionary<int, float>();
        for (int f = 0; f < 60 * 60 * 12 && g.State != MatchState.GameOver && g.State != MatchState.Victory; f++)
        {
            foreach (var p in g.Players.Values) { p.PendingMods = p.PendingCards = p.WavePicks = 0; Array.Clear(p.Hand, 0, p.Hand.Length); }  // (the bots build nothing of their own)
            Step(host, dt); Step(c, dt);
            bool fighting = g.State == MatchState.Fighting && !g.BossNow && !g.InRoom;
            if (fighting && cur != g.Wave)
            {
                if (++seen > 2)
                    break;
                cur = g.Wave;
                scale += g.ExpansionScale;
                foreach (var p in g.Players.Values) hurt0[p.Id] = p.Run.DamageTaken;
            }
            if (!fighting || seen == 0)
            {
                if (seen == 2 && !fighting) break;
                continue;
            }
            time += dt;
            up += dt * g.Players.Values.Count(p => !p.Downed) / g.Players.Count;
        }
        foreach (var p in g.Players.Values) { taken += 100f * p.Run.DamageTaken / Math.Max(1f, p.MaxHp) / g.Players.Count; downs += p.Run.Downs; }
        kills = g.Players.Values.Sum(p => p.Run.Kills);
        float lived = g.State == MatchState.GameOver ? 0f : 1f, on = name == "Plain" || name == "None" ? 0f : g.BuffCount((BuffRoomId)RoomCards.Of((PieceCard)Enum.Parse(typeof(PieceCard), name, true)).Buff);
        host.Leave(""); c.Leave("");
        Game.LongRunDefault = keepLong; Session.QuickDefault = keepQuick;
        int w = Math.Max(1, seen);
        return new[] { scale / w, time / w, taken / w, downs / w, kills / w, lived, on, up / w };
    }
}
