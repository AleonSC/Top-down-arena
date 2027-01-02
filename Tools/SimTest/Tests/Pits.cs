using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Pits (Core/Pits.cs): set in a cell layout (Cell Editor PIT), in the world and in play.
static partial class Program
{
    static void PitsTest(float dt)
    {
        int before = CellLayouts.All.Length;
        // The world: a cell's set pits are the world's pits, none in the core.
        int wells = AddPitCell("Wells test", new[] { 100, 100, 50, 50 }, new[] { 450, 100, 50, 50 }, new[] { 100, 450, 50, 50 }, new[] { 450, 450, 50, 50 });
        int chasm = AddPitCell("Chasm test");
        try
        {
            var rooms = new List<ExpansionRoom>(Expansion.GridCore());
            Check(Expansion.Build(rooms, Expansion.GridCoreCuts()).Pits.Length == 0, "the core has no pits");
            var mono = Expansion.PlacementsFor(rooms, PieceShape.Mono).First(); rooms.Add(mono.Rooms[0]);
            ForceCells(mono.Rooms[0], wells);
            var w = Expansion.Build(rooms, Expansion.GridCoreCuts());
            var cell = mono.Rooms[0];
            Check(w.Pits.Length == 4 && w.Pits.All(p => !p.Round && p.Pos.X > cell.X && p.Pos.X < cell.X1 && p.Pos.Y > cell.Y && p.Pos.Y < cell.Y1), "a cell with four set (square) pits puts them in the world (" + w.Pits.Length + ")");
            Check(!w.Pits.Any(p => w.Cover.Any(c => c.Pos.CloserThan(p.Pos, 1f))), "pits are not walls (shots fly over)");

            // A wall that ends 36 px from a pit: steering has a spot either side of the gap, in the middle of it (without them a pack behind the wall sees no corner at all).
            var alcove = CellGen.Empty("Alcove test");
            alcove.Pits = new[] { new[] { 200, 200, 200, 200 } };
            alcove.Walls = new[] { new[] { 275, 25, 50, 150 } };  // (25 on the cell's plan: 36 px)
            ForceCells(cell, CellLayouts.Add(alcove));
            CellLayouts.ForgetTurned();
            w = Expansion.Build(rooms, Expansion.GridCoreCuts());
            var pit = w.Pits.Single();
            var end = w.Cover.Where(c => !c.Round).Select(c => new { c.Pos, c.HW, c.HH, X = Math.Abs(c.Pos.X - pit.Pos.X) - c.HW - pit.HW, Y = Math.Abs(c.Pos.Y - pit.Pos.Y) - c.HH - pit.HH }).First(c => Math.Abs(Math.Max(c.X, c.Y) - 36f) < 1f && Math.Min(c.X, c.Y) < 0f);
            bool sideways = end.X > 0f;  // (the cell may have been turned)
            V2 into = sideways ? new V2(Math.Sign(end.Pos.X - pit.Pos.X), 0f) : new V2(0f, Math.Sign(end.Pos.Y - pit.Pos.Y)), by = sideways ? new V2(0f, 1f) : new V2(1f, 0f);
            V2 mid = pit.Pos + into * ((sideways ? pit.HW : pit.HH) + 18f);
            float side = (sideways ? end.HH : end.HW) + Layouts.WayPad;
            Check(new[] { -1f, 1f }.All(k => w.With(LayoutId.Open).Waypoints.Any(p => p.CloserThan(mid + by * (k * side), 1f))), "a wall ending 36 px from a pit has a steering spot either side of the gap");
        }
        finally { CellLayouts.ClearForced(); }

        // In play: an enemy shoved in dies (the kill to the shover), one walking never goes in, a player falls, climbs out and loses 15%.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        try
        {
            WaitForGame(host, client, dt);
            var g = host.Game; var cg = client.Game;
            var keep = new HashSet<int>();
            Action calm = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } foreach (var id in g.Enemies.Keys.Where(k => !keep.Contains(k)).ToList()) g.Enemies.Remove(id); };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, calm);
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, calm);
            var me = g.Players[1];
            me.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
            var spot = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            ForceCells(spot.Rooms[0], chasm);
            g.PlayPieceCard(0, spot.Orient, spot.X, spot.Y);
            Run(s, dt, 1f, () => g.Expanded.Count == CoreBoxes + 1 && cg.Expanded.Count == CoreBoxes + 1, calm);
            for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
            Run(s, dt, 0.3f, null, calm);
            var pits = g.ActivePits;
            Check(pits.Length == 2 && cg.ActivePits.Length == 2, "the built cell has its two set pits on both machines (" + pits.Length + ", " + cg.ActivePits.Length + ")");
            if (pits.Length == 2)
            {
                var pit = pits[0];
                bool tall = pit.HH > pit.HW;  // (turned: the chasm runs across the knock)
                V2 across = tall ? new V2(1f, 0f) : new V2(0f, 1f);
                float half = tall ? pit.HW : pit.HH;

                // shoved in
                var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
                var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, pit.Pos - across * (half + 40f), 0f, 0, false });
                keep.Add(e.Id); e.T = 5f; e.LastHitBy = 1; e.SpawnT = 0f;
                int kills = me.Run.Kills, pk = g.PitKills;
                typeof(Game).GetMethod("KnockEnemy", flags).Invoke(g, new object[] { e, across * (half + 40f) });
                Run(s, dt, 0.6f, null, calm);
                Check(!g.Enemies.ContainsKey(e.Id) && g.PitKills == pk + 1 && me.Run.Kills == kills + 1, "an enemy shoved into a pit dies, the kill to whoever hit it");

                // launched (Launch.cs): carried over it by the shove, and in as it comes down
                var up = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, pit.Pos - across * (half + 40f), 0f, 0, false });
                keep.Add(up.Id); up.T = 5f; up.LastHitBy = 1; up.SpawnT = 0f;
                typeof(Game).GetMethod("Launch", flags).Invoke(g, new object[] { up, Game.LaunchAir, false });
                typeof(Game).GetMethod("KnockEnemy", flags).Invoke(g, new object[] { up, across * (half + 40f) });
                Run(s, dt, 0.5f, null, calm);
                bool over = g.Enemies.ContainsKey(up.Id) && g.PitAt(up.Pos) >= 0;
                Run(s, dt, 0.4f, null, calm);
                Check(over && !g.Enemies.ContainsKey(up.Id), "one thrown in the air hangs over the pit, and falls in as it lands");
                pk = g.PitKills - 1;

                // walking: never in
                var w2 = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, pit.Pos - across * (half + 40f), 0f, 0, false });
                keep.Add(w2.Id); w2.T = 5f; w2.SpawnT = 0f;
                foreach (var p in g.Players.Values) { p.Pos = pit.Pos + across * (half + 80f); }
                g.DevSetGod(1, true); g.DevSetGod(2, true);
                bool everIn = false;
                Run(s, dt, 3f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 80f); everIn |= g.Enemies.ContainsKey(w2.Id) && g.PitAt(w2.Pos) >= 0; });
                Check(!everIn && g.Enemies.ContainsKey(w2.Id) && g.PitKills == pk + 1, "an enemy walking at you across a pit never steps in");
                g.Enemies.Remove(w2.Id);
                g.DevSetGod(1, false); g.DevSetGod(2, false);

                // a player (the client's own game moves them)
                var friend = g.Players[2];
                friend.Hp = friend.MaxHp; friend.InvulnT = 0f;
                g.Orbs.Clear();  // (a health orb from the kills above can lie where they climb out and heal the fall away)
                cg.Me.Pos = pit.Pos + across * (half + 80f);  // (standing by the pit: their last safe ground)
                Run(s, dt, 0.2f, null, calm);
                V2 stood = cg.Me.Pos;
                cg.Me.Pos = pit.Pos;
                int falls = g.PlayerFalls;
                Run(s, dt, 0.2f, null, calm);
                Check(cg.PitFallT > 0f && cg.PitAt(cg.Me.Pos) >= 0, "a player who walks off the lip drops in: held down in the pit a moment (" + cg.PitFallT.ToString("0.00") + " s left)");
                Run(s, dt, Game.PitDrop + 0.1f, null, calm);
                Check(cg.PitFallT <= 0f && cg.PitAt(cg.Me.Pos) < 0 && cg.Me.Pos.CloserThan(stood, 3f), "a player who falls in lands back on their last safe ground (" + (cg.Me.Pos - stood).Length.ToString("0") + " px off)");
                Check(g.PlayerFalls == falls + 1 && Math.Abs(friend.Hp - friend.MaxHp * (1f - Game.PitHurt)) < 1.5f && friend.InvulnT > 0.3f, "and the host takes 15% of their health and gives a moment's shield (" + friend.Hp.ToString("0") + " / " + friend.MaxHp.ToString("0") + ")");

                // never lethal: the host's own player at 5 HP
                // (no stray shots: at 5 HP one would down you before the fall, which is not what this checks)
                Action still = () => { calm(); foreach (var id in g.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind)).Select(b => b.Id).ToList()) g.Bullets.Remove(id); };
                still();
                me.Hp = 5f; me.InvulnT = 0f;
                Run(s, dt, 0.1f, null, still);
                me.Pos = pit.Pos;
                Run(s, dt, Game.PitDrop + 0.3f, null, still);
                Check(!me.Downed && Math.Abs(me.Hp - 1f) < 0.01f && g.PitAt(me.Pos) < 0, "a fall never downs you: it stops at 1 HP (" + me.Hp.ToString("0.00") + " HP, downed " + me.Downed + ", in a pit " + (g.PitAt(me.Pos) >= 0) + ")");
            }
        }
        finally
        {
            CellLayouts.ClearForced();
            while (CellLayouts.All.Length > before)
                CellLayouts.Remove(CellLayouts.All.Length - 1);
            CellLayouts.ForgetTurned();
            host.Leave(""); client.Leave("");
        }
    }
}
