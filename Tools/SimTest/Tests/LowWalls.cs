using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Low walls (Core/LowWalls.cs, Docs/Height.md): set in a cell layout (Cell Editor LOW WALL), in the world and in play.
static partial class Program
{
    static void LowWallsTest(float dt)
    {
        int before = CellLayouts.All.Length;
        var cell = CellGen.Empty("Low walls test");
        cell.LowWalls = new[] { new[] { 200, 150, 200, 25 }, new[] { 425, 375, 25, 100 } };

        // --- The layout: saved, folded into code, turned, mirrored, cut into a room's cells and put back.
        var back = CellLayoutEdits.FromLine(CellLayoutEdits.Line(cell).Split('\t'), 0);
        Func<int[][], string> Str = a => string.Join(";", a.Select(w => string.Join(",", w)));
        Check(Str(back.LowWalls) == Str(cell.LowWalls) && Str(CellLayoutEdits.Clone(cell).LowWalls) == Str(cell.LowWalls), "a layout's low walls are saved and loaded");
        // (owner's cells come back from the save file, and reach a teammate, with low walls and a NODE spot: both lines were skipped as too long until Jan 2)
        foreach (bool sync in new[] { false, true })
        {
            var saved = CellLayoutEdits.Clone(cell); saved.Name = sync ? "Low walls synced" : "Low walls saved"; saved.Made = true; saved.Node = new[] { 300, 300 };
            string savedLine = CellLayoutEdits.Line(saved);
            bool read = sync ? CellLayoutEdits.ApplyLine(savedLine) : CellLayoutEdits.Parse(savedLine + "\n") == 1;
            var got = Array.Find(CellLayouts.All, l => l.Name == saved.Name);
            Check(read && got != null && Str(got.LowWalls) == Str(cell.LowWalls) && got.Node != null && got.Node[0] == 300, "a cell with low walls and a NODE spot is read back from " + (sync ? "a teammate" : "the save file"));
        }
        before = CellLayouts.All.Length;
        Check(LayoutFold.CellEntry(CellLayoutEdits.Line(cell).Split('\t')).Contains("LowWalls = new[] { W(200, 150, 200, 25), W(425, 375, 25, 100) }"), "and written into the code");
        Check(Str(CellLayouts.Mirrored(cell).LowWalls) == "200,150,200,25;150,375,25,100" && Str(CellGen.Turn(cell, 1, 600, 600).LowWalls) == "425,200,25,200;125,425,100,25", "they mirror and turn with the cell");
        Check(CellLayoutEdits.Problems(cell).Count == 0, "a cell with low walls has no problems");
        var lane = CellLayoutEdits.Clone(cell); lane.LowWalls = new[] { new[] { 250, 25, 100, 25 } };
        var onChest = CellLayoutEdits.Clone(cell); onChest.Chests = new[] { new[] { 1, 300, 160 } };
        Check(CellLayoutEdits.Problems(lane).Any(p => p.Contains("low wall blocks a door lane")) && CellLayoutEdits.Problems(onChest).Any(p => p.Contains("chest")), "one in a door lane, or on a chest, is a problem");
        var wide = CellGen.Empty(); wide.LowWalls = new[] { new[] { 500, 100, 200, 25 } };
        var cut = RoomWhole.Split(PieceShape.Domino, wide, new[] { "a", "b" });
        Check(cut.Length == 2 && Str(cut[0].LowWalls) == "500,100,100,25" && Str(cut[1].LowWalls) == "0,100,100,25", "one drawn over a room's seam is cut between its cells (" + string.Join(" | ", cut.Select(c => Str(c.LowWalls))) + ")");

        // --- In play.
        int li = CellLayouts.Add(cell);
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
            Action calm = () =>
            {
                foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; p.Hp = p.MaxHp; }
                foreach (var id in g.Enemies.Keys.Where(k => !keep.Contains(k)).ToList()) g.Enemies.Remove(id);
            };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, calm);
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, calm);
            var me = g.Players[1];
            me.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
            var spot = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            ForceCells(spot.Rooms[0], li);
            g.PlayPieceCard(0, spot.Orient, spot.X, spot.Y);
            Run(s, dt, 1f, () => g.Expanded.Count == CoreBoxes + 1 && cg.Expanded.Count == CoreBoxes + 1, calm);
            for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
            Run(s, dt, 0.3f, null, calm);
            Check(g.LowWallsNow.Length == 2 && cg.LowWallsNow.Length == 2, "the built cell has its two low walls on both machines (" + g.LowWallsNow.Length + ", " + cg.LowWallsNow.Length + ")");
            if (g.LowWallsNow.Length != 2)
                return;
            var w = g.LowWallsNow.OrderByDescending(x => Math.Max(x.HW, x.HH)).First();
            bool tall = w.HH > w.HW;
            V2 across = tall ? new V2(1f, 0f) : new V2(0f, 1f), along = tall ? new V2(0f, 1f) : new V2(1f, 0f);
            float half = Math.Min(w.HW, w.HH);
            Check(Math.Abs(half * 2f - CellLayouts.Square * 0.5f) < 0.1f && !g.CurrentWorld.Cover.Any(c => c.Pos.CloserThan(w.Pos, 1f)) && !g.CurrentWorld.SightGrid().Blocks(w.Pos - across * 80f, w.Pos + across * 80f, 0f), "it's half a floor square thick (" + (half * 2f).ToString("0.0") + " px), and hides nothing");
            g.DevSetGod(1, true); g.DevSetGod(2, true);
            g.Bot = cg.Bot = false;

            // --- Shots.
            var fire = typeof(Game).GetMethods(flags).First(m => m.Name == "SpawnBullet" && m.GetParameters().Length == 9);
            Func<byte, int, float, float> Reach = (kind, owner, from) =>  // how far past the wall's middle a shot fired `from` px before its near face gets
            {
                g.Bullets.Clear();
                V2 at = w.Pos - across * (half + from);
                g.Players[1].Pos = owner == 1 ? at : w.Pos + along * 260f;
                cg.Me.Pos = g.Players[2].Pos = w.Pos + along * 260f;
                var b = (Bullet)fire.Invoke(g, new object[] { kind, at, across * 500f, 0f, 0.5f, 1f, owner, false, 0f });
                float far = -999f;
                Run(s, dt, 0.45f, null, () => { calm(); if (owner == 1) me.Pos = at; if (g.Bullets.ContainsKey(b.Id)) far = Math.Max(far, (b.Pos - w.Pos).Dot(across)); });
                return far;
            };
            float mineFar = Reach(Defs.DpsShot, 1, 120f), mineNear = Reach(Defs.DpsShot, 1, 40f), foeFar = Reach((byte)10, 0, 120f), foeNear = Reach((byte)10, 0, 40f);
            Check(mineFar < 0f && foeFar < 0f, "a straight shot from away stops on it, yours (" + mineFar.ToString("0") + ") and theirs (" + foeFar.ToString("0") + ")");
            Check(mineNear > 60f && foeNear > 60f, "one fired from right behind it goes over, yours (" + mineNear.ToString("0") + ") and theirs (" + foeNear.ToString("0") + ")");
            Check(Reach(Defs.GrenadeShot, 1, 120f) > 20f, "a lobbed shot flies over it");
            Check(g.LowWallCuts(w.Pos - across * 150f, w.Pos + across * 150f) && !g.LowWallCuts(w.Pos - across * 50f, w.Pos + across * 150f) && !g.LowWallCuts(w.Pos - across * 150f - along * 150f, w.Pos + across * 150f - along * 150f), "and a shooter knows it");
            g.Bullets.Clear();

            // --- You: walking stops, a Dodge vaults (on the guest's own game, as it moves them).
            Action<PlayerInput, float> Move = (inp, secs) => { for (int f = 0; f < (int)Math.Round(secs / dt); f++) { calm(); me.Pos = w.Pos + along * 260f; foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == client ? inp : new PlayerInput()); } } };
            var cm = cg.Me;
            float edge = half + cm.Def.HitR + 5f;
            Func<float> Side = () => (cm.Pos - w.Pos).Dot(across);
            Move(new PlayerInput(), 1.5f);
            cm.Pos = w.Pos - across * (edge + 10f);
            Move(new PlayerInput { Move = across, AimAt = w.Pos + across * 400f }, 0.6f);
            Check(Math.Abs(Side() + edge) < 1f, "you can't walk through it (" + Side().ToString("0.0") + " px, its edge " + (-edge).ToString("0.0") + ")");
            int vaults = cg.Vaults, kicks = cg.WallKicks;
            float lift = 0f;
            for (int k = 0; k < 14; k++)
            {
                Move(new PlayerInput { Move = across, AimAt = w.Pos + across * 400f, Dodge = k < 2 }, dt);
                lift = Math.Max(lift, cg.LowWallLift(cm.Pos, cm.Def.HitR + 5f));
            }
            Check(Side() >= edge - 0.5f && cg.Vaults == vaults + 1 && cg.WallKicks == kicks, "a Dodge into it goes over to the far side, with no wall kick (" + Side().ToString("0") + " px)");
            Check(lift > 15f && cg.LowWallLift(cm.Pos, cm.Def.HitR) < 0.01f, "the body rises over it (" + lift.ToString("0") + " px) and is back down after");
            Move(new PlayerInput(), 1.5f);
            cm.Pos = w.Pos - across * (edge + 60f);
            Move(new PlayerInput { Move = across, AimAt = w.Pos + across * 400f, Dodge = true }, dt * 2f);
            Move(new PlayerInput(), 0.3f);
            Check(Side() >= edge - 0.5f, "one that would end on top carries on to the far side (" + Side().ToString("0") + " px)");

            // --- Enemies.
            var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
            Func<EnemyType, float, Enemy> Foe = (type, side) =>
            {
                var e = (Enemy)spawn.Invoke(g, new object[] { type, w.Pos + across * side, 0f, 0, false });
                e.T = 5f; e.SpawnT = 0f; e.FireT = 99f; e.MaxHp = e.Hp = 1e5f;
                keep.Clear(); keep.Add(e.Id);
                return e;
            };
            var grunt = Foe(EnemyType.Grunt, -(half + 40f));
            grunt.Speed = Math.Max(grunt.Speed, 90f);
            float r0 = grunt.Radius * 0.8f, held = 0f, up = 0f, over = -1f, clock = 0f, seenUp = 0f;
            int climbs = g.Climbs;
            Run(s, dt, 6f, () => over >= 0f, () =>
            {
                calm(); clock += dt; grunt.FireT = 99f;
                foreach (var p in g.Players.Values) p.Pos = w.Pos + across * 220f;
                cg.Me.Pos = w.Pos + across * 220f;
                float at = (grunt.Pos - w.Pos).Dot(across);
                if (Math.Abs(at + half + r0) < 1.5f) held += dt;
                up = Math.Max(up, g.LowWallLift(grunt.Pos, r0));
                if (cg.Enemies.TryGetValue(grunt.Id, out var seen)) seenUp = Math.Max(seenUp, cg.LowWallLift(seen.Pos, r0));
                if (at > half + r0 - 0.5f && over < 0f) over = clock;
            });
            Check(over > 0f && g.Climbs == climbs + 1 && held > 0.3f && held < 0.7f, "a Grunt stops at it, then climbs over (held " + held.ToString("0.00") + " s, over in " + over.ToString("0.00") + " s)");
            Check(up > 15f && seenUp > 12f, "and both screens see it go up (" + up.ToString("0") + ", " + seenUp.ToString("0") + " px)");

            var knock = typeof(Game).GetMethod("KnockEnemy", flags);
            Func<Enemy, bool, float> Shove = (e, air) =>
            {
                e.Pos = w.Pos - across * (half + 30f); e.Speed = 0f; e.StunT = 5f; e.LowT = 0f; e.LowDir = V2.Zero;
                if (air) { e.AirRestT = 0f; typeof(Game).GetMethod("Launch", flags).Invoke(g, new object[] { e, Game.LaunchAir, false }); }
                float hp = e.Hp;
                knock.Invoke(g, new object[] { e, across * 130f });
                Run(s, dt, 0.4f, null, () => { calm(); g.Players[1].Pos = g.Players[2].Pos = cg.Me.Pos = w.Pos + along * 300f; });
                return hp - e.Hp;
            };
            var shoved = Foe(EnemyType.Grunt, -(half + 30f));
            float slam = Shove(shoved, false);
            float sideS = (shoved.Pos - w.Pos).Dot(across);
            Check(slam > Game.WallSlamBase && sideS < 0f, "one shoved into it slams, as on a wall (" + slam.ToString("0.0") + ")");
            float flown = Shove(shoved, true);
            Check(flown < 0.1f && (shoved.Pos - w.Pos).Dot(across) > half, "one thrown in the air is carried over it");

            var heavy = Foe(EnemyType.Gnomon, -(half + 45f));
            Check(heavy.Def.Heavy, "(a Gnomon is Heavy)");
            heavy.Speed = Math.Max(heavy.Speed, 60f);
            Run(s, dt, 6f, () => g.LowSmashes > 0, () => { calm(); heavy.FireT = 99f; foreach (var p in g.Players.Values) p.Pos = w.Pos + across * 220f; cg.Me.Pos = w.Pos + across * 220f; });
            Run(s, dt, 0.3f, null, calm);
            Check(g.LowSmashes == 1 && g.LowWallsNow.Length == 1 && cg.LowWallsNow.Length == 1 && g.LowWallAt(w.Pos, 1f) < 0 && cg.LowWallAt(w.Pos, 1f) < 0, "a Heavy walks through it, and it's gone on both screens");
            keep.Clear();
            Run(s, dt, 0.1f, null, calm);
            typeof(Game).GetMethod("PickLayout", flags).Invoke(g, null);
            Run(s, dt, 0.3f, null, calm);
            Check(g.LowWallsNow.Length == 2 && cg.LowWallsNow.Length == 2, "the next wave brings it back");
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
