using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Moving floors over a void (Core/MovingFloors.cs; Docs/MovingFloors.md): platforms carry, a retracting floor drops you, the void
// is a pit no floor covers, enemies ride but never walk on.
static partial class Program
{
    static void MovingFloorsTest(float dt)
    {
        // The maths: a slide carries a rider by the slide; a spin turns it about the middle, keeping its distance.
        var slide = new MovingFloor(FloorKind.Platform, new ShiftWall { Mid = new V2(500f, 500f), Shape = ShiftShape.Rect, W = 120f, H = 120f, SlideDir = 1, SlideDist = 100f, Move = 1f, Pause = 0f, Ease = ShiftEase.Linear });
        V2 a0 = slide.Motion.PoseAt(0.2f).Mid, a1 = slide.Motion.PoseAt(0.5f).Mid;
        V2 rider = a0 + new V2(10f, 20f);
        Check(slide.Carry(rider, 0.2f, 0.5f).CloserThan(a1 + new V2(10f, 20f), 0.01f), "a sliding platform carries its rider by the slide");
        var spin = new MovingFloor(FloorKind.Platform, new ShiftWall { Mid = new V2(0f, 0f), Shape = ShiftShape.Octagon, W = 200f, H = 200f, SpinStep = 90f, Move = 1f, Pause = 0f, Ease = ShiftEase.Linear });
        V2 r1 = spin.Carry(new V2(50f, 0f), 0f, 1f);
        Check(Math.Abs(r1.Length - 50f) < 0.1f && r1.CloserThan(new V2(0f, 50f), 0.5f), "a spinning platform turns its rider about its middle (" + r1.X.ToString("0") + ", " + r1.Y.ToString("0") + ")");
        Check(slide.Holds(0.2f, a0) && !slide.Holds(0.2f, a0 + new V2(70f, 0f)) && !slide.Holds(0.2f, a0 + new V2(55f, 0f), 10f), "on the floor: inside its shape, padded in from the edge");

        // In play: The Chasm's first pit with a platform sliding along it.
        CellLayouts.Forced = "The Chasm";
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
                foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; }
                foreach (var id in g.Enemies.Keys.Where(k => !keep.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var id in g.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind)).Select(b => b.Id).ToList()) g.Bullets.Remove(id);
            };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, calm);
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == 2, calm);
            var me = g.Players[1];
            me.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
            var spot = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            g.PlayPieceCard(0, spot.Orient, spot.X, spot.Y);
            Run(s, dt, 1f, () => g.Expanded.Count == 3 && cg.Expanded.Count == 3, calm);
            for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
            Run(s, dt, 0.3f, null, calm);
            var pits = g.ActivePits;
            Check(pits.Length == 2, "the built Chasm cell has its pits (" + pits.Length + ")");
            if (pits.Length != 2)
                return;
            var pit = pits[0];
            bool tall = pit.HH > pit.HW;
            float along = Math.Max(pit.HW, pit.HH), half = Math.Min(pit.HW, pit.HH);
            V2 across = tall ? new V2(1f, 0f) : new V2(0f, 1f);
            // (moving: narrower than the pit, so it never touches ground; still: a bridge across it)
            Func<FloorKind, bool, MovingFloor> make = (kind, moves) => new MovingFloor(kind, new ShiftWall
            {
                Mid = pit.Pos, Shape = ShiftShape.Rect,
                W = tall ? half * 2f + (moves ? -30f : 40f) : 90f, H = tall ? 90f : half * 2f + (moves ? -30f : 40f),
                SlideDir = moves ? (tall ? 2 : 1) : 0, SlideDist = Math.Max(20f, along - 70f), Move = 1.2f, Pause = 0.4f,
            });
            Action<MovingFloor> place = f => { foreach (var gg in new[] { g, cg }) gg.CurrentWorld.Floors = new[] { f }; };
            g.DevSetGod(1, true); g.DevSetGod(2, true);

            // the void
            var plat = make(FloorKind.Platform, true);
            place(plat);
            V2 mid = plat.Motion.PoseAt(g.TrapClock).Mid;
            Check(g.PitAt(mid) >= 0 && g.VoidAt(mid) < 0 && g.FloorAt(mid) == 0, "over a pit, a floor covers the void");
            V2 axis = tall ? new V2(0f, 1f) : new V2(1f, 0f), off = (mid - pit.Pos).Dot(axis) > 0f ? pit.Pos - axis * (along - 10f) : pit.Pos + axis * (along - 10f);
            Check(g.VoidAt(off) >= 0, "past the floor, the pit is still void");

            // a player rides it (their own game moves them)
            int falls = g.PlayerFalls;
            cg.Me.Pos = cg.ActiveFloors[0].Motion.PoseAt(cg.TrapClock).Mid;
            V2 start = cg.Me.Pos;
            bool fell = false; float farthest = 0f;
            Run(s, dt, 3f, null, () => { calm(); fell |= cg.PitFallT > 0f; farthest = Math.Max(farthest, (cg.Me.Pos - start).Length); });
            V2 platNow = cg.ActiveFloors[0].Motion.PoseAt(cg.TrapClock).Mid;
            Check(!fell && g.PlayerFalls == falls, "a player standing on a platform never falls");
            Check(farthest > 40f && cg.Me.Pos.CloserThan(platNow, 12f), "and rides it: still on its middle after 3 s (" + (cg.Me.Pos - platNow).Length.ToString("0") + " px off, went " + farthest.ToString("0") + " px)");

            // an enemy shoved onto it rides it too, and keeps to it
            var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
            foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f);
            cg.Me.Pos = pit.Pos + across * (half + 120f);
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, plat.Motion.PoseAt(g.TrapClock).Mid, 0f, 0, false });
            keep.Add(e.Id); e.T = 5f; e.SpawnT = 0f;
            int pk = g.PitKills;
            Run(s, dt, 3f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f); cg.Me.Pos = pit.Pos + across * (half + 120f); });
            Check(g.Enemies.ContainsKey(e.Id) && g.PitKills == pk && plat.Holds(g.TrapClock, e.Pos), "an enemy on a platform rides it and keeps to it (" + (e.Pos - plat.Motion.PoseAt(g.TrapClock).Mid).Length.ToString("0") + " px from its middle)");
            g.Enemies.Remove(e.Id);

            // a still bridge: walking never takes an enemy onto it
            place(make(FloorKind.Platform, false));
            var w2 = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, pit.Pos - across * (half + 40f), 0f, 0, false });
            keep.Add(w2.Id); w2.T = 5f; w2.SpawnT = 0f;
            bool onIt = false;
            Run(s, dt, 3f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 80f); cg.Me.Pos = pit.Pos + across * (half + 80f); onIt |= g.Enemies.ContainsKey(w2.Id) && g.PitAt(w2.Pos) >= 0; });
            Check(!onIt && g.Enemies.ContainsKey(w2.Id), "an enemy never walks onto a moving floor");
            g.Enemies.Remove(w2.Id);

            // a retracting floor slides out from under you: you fall
            var ret = make(FloorKind.Retracting, true);
            place(ret);
            cg.Me.Pos = cg.ActiveFloors[0].Motion.PoseAt(cg.TrapClock).Mid;
            falls = g.PlayerFalls;
            bool dropped = false;
            Run(s, dt, 3f, () => dropped, () => { calm(); dropped |= cg.PitFallT > 0f; });
            Run(s, dt, 0.3f, null, calm);
            Check(dropped && g.PlayerFalls == falls + 1, "a retracting floor carries no one: it slides out from under you and you fall");

            // a crumbling floor: stepped on, it shakes (still ground), then goes (you fall), then comes back; on every machine
            Run(s, dt, Game.PitDrop + 0.3f, null, calm);
            var cr = make(FloorKind.Crumbling, false);
            cr.Motion.W = tall ? half * 2f - 30f : 90f; cr.Motion.H = tall ? 90f : half * 2f - 30f; cr.Motion.Finish();  // (touching no ground)
            place(cr);
            Check(g.FloorAt(pit.Pos) == 0 && !g.FloorShaking(0) && !g.FloorGone(0), "a crumbling floor starts whole");
            int crumbles = g.Crumbles;
            falls = g.PlayerFalls;
            cg.Me.Pos = pit.Pos;
            bool shookOnClient = false, fellEarly = false;
            Run(s, dt, Game.CrumbleShake - 0.15f, null, () => { calm(); shookOnClient |= cg.FloorShaking(0); fellEarly |= cg.PitFallT > 0f; });
            Check(g.Crumbles == crumbles + 1 && shookOnClient && !fellEarly, "stepped on, it shakes on every machine, and holds you while it shakes");
            dropped = false;
            Run(s, dt, 0.6f, () => dropped, () => { calm(); dropped |= cg.PitFallT > 0f; });
            Run(s, dt, 0.3f, null, calm);
            Check(dropped && g.PlayerFalls == falls + 1 && g.FloorGone(0) && cg.FloorGone(0) && g.VoidAt(pit.Pos) >= 0, "then it crumbles away and you fall");
            foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f);
            cg.Me.Pos = pit.Pos + across * (half + 120f);
            Run(s, dt, Game.CrumbleGone, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f); cg.Me.Pos = pit.Pos + across * (half + 120f); });
            Check(!g.FloorGone(0) && !cg.FloorGone(0) && g.FloorAt(pit.Pos) == 0 && cg.FloorAt(pit.Pos) == 0, "and comes back a while later");

            // an enemy shoved onto it goes down with it
            var ce = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, pit.Pos, 0f, 0, false });
            keep.Add(ce.Id); ce.T = 5f; ce.SpawnT = 0f;
            pk = g.PitKills;
            Run(s, dt, Game.CrumbleShake + 0.4f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f); cg.Me.Pos = pit.Pos + across * (half + 120f); });
            Check(!g.Enemies.ContainsKey(ce.Id) && g.PitKills == pk + 1, "an enemy on a crumbling floor falls with it");
        }
        finally
        {
            CellLayouts.Forced = null;
            host.Leave(""); client.Leave("");
        }
    }
}
