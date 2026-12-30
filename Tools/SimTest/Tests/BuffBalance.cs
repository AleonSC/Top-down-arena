using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;
using RoomKind = Arena.RoomKind;

// What a buff room is worth (Docs/BuffRooms.md). First a table with no fighting: how big the waves are (Game.CrowdAt, the same however much is
// built since Dec 30) and each stack's buff. Then a duo of Good bots plays the same two waves on maps with that many copies on: how long a wave
// took, kills and health lost (share of max health) a minute standing, and whether they lived. "Plain" is as many ordinary rooms, "None:0" camping the bare core.
// Run: run.sh 1 1 buffbal [wave] [seeds] [Foundry:3,Plain:3,None:0,...] (parts run side by side by naming different rooms).
static partial class Program
{
    static int BuffSeed0 => int.Parse(Environment.GetEnvironmentVariable("SEED0") ?? "1");  // SEED0=<n>: start from another seed, to run seeds side by side

    static void BuffBalanceReport(float dt, int wave, int seeds, string list)
    {
        CrowdFromEnv();
        if (list == "")
        {
            Console.WriteLine("  the wave's size: " + string.Join(", ", new[] { 1, 2, 3, 10, 11 }.Select(w => "wave " + w + " x" + Game.CrowdAt(w).ToString("0.00"))));
            Console.WriteLine("  copies | Foundry: damage | Bunker: toughness");
            foreach (int n in new[] { 1, 2, 3, 5, 8, 12 })
                Console.WriteLine("  {0,6} | x{1:0.00} | x{2:0.00}", n, BuffRooms.Up(BuffRooms.FoundryDamage, n), BuffRooms.Up(BuffRooms.BunkerTough, n));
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

    /// CROWD=<waves 3-10>,<after>: a report tries other wave sizes.
    static void CrowdFromEnv()
    {
        string cc = Environment.GetEnvironmentVariable("CROWD");
        if (cc == null) return;
        var v = Array.ConvertAll(cc.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
        Game.CrowdEarly = v[0]; Game.CrowdLate = v[1];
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
