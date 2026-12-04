using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arena;

// Boss arenas (Docs/BossArenas.md, Core/BossArenas.cs, BossArenaEdits.cs, BossArenaGame.cs, BossBeam.cs): one per boss, plain boxes to
// start, grown per side and drawn in the Cell Editor; the beam-in lands the team in its boss's arena and beams them back after.
static partial class Program
{
    static int[] ArenaP(params int[] v) => v;

    /// A drawn arena for the tests: 400 px out on the left, 200 right, 200 up, 100 in at the bottom; two walls, a pillar, three crates,
    /// two pits, a spike plate and a laser, a sleeper spot and a loot stash.
    static BossArena TestArena(int index)
    {
        var a = BossArenaEdits.CopyOf(BossArenas.All[index]);
        a.Left = 400; a.Right = 200; a.Top = 200; a.Bottom = -100;
        a.Pieces = new[]
        {
            ArenaP(CoreLayouts.Wall, -600, 200, 100, 600), ArenaP(CoreLayouts.Wall, 2600, -200, 400, 100), ArenaP(CoreLayouts.Pillar, 850, 350, 50),
            ArenaP(CoreLayouts.Crate, 1250, 450), ArenaP(CoreLayouts.Crate, 1350, 450), ArenaP(CoreLayouts.Heavy, 2050, 1350),
            ArenaP(CoreLayouts.Pit, -400, 1000, 200, 200), ArenaP(CoreLayouts.RoundPit, 3500, 600, 100),
            ArenaP(CoreLayouts.Trap, (int)TrapKind.Spike, 400, 1200, 200, 100, 1), ArenaP(CoreLayouts.Trap, (int)TrapKind.Laser, 2800, 100, 2800, 500, 0, CellLayout.LaserSweep, 200),
            ArenaP(CoreLayouts.Sleeper, -500, -200), ArenaP(CoreLayouts.Loot, 3300, 1500),
        };
        return a;
    }

    static void BossArenasTest(float dt)
    {
        // The data: eleven arenas, one per boss (the Twin Reapers share one), all plain to start.
        var bosses = new[] { EnemyType.Colossus, EnemyType.Devourer, EnemyType.DualReaper, EnemyType.Duelist, EnemyType.Eclipse, EnemyType.HiveQueen, EnemyType.Lich,
            EnemyType.ReaperOfDawn, EnemyType.ReaperOfDusk, EnemyType.Singularity, EnemyType.StormHerald, EnemyType.Warden };
        var idx = bosses.Select(BossArenas.IndexOf).ToArray();
        Check(BossArenas.All.Length == 11 && idx.All(i => i >= 0) && idx.Distinct().Count() == 11 && BossArenas.IndexOf(EnemyType.ReaperOfDawn) == BossArenas.IndexOf(EnemyType.ReaperOfDusk)
              && BossArenas.All.Select(a => a.Name).Distinct().Count() == 11 && BossArenas.IndexOf(EnemyType.Grunt) < 0
              && Game.BossCycle.All(b => BossArenas.IndexOf(b) >= 0),
            "eleven boss arenas: one per boss, Reaper of Dawn and Reaper of Dusk share the Twin Reapers' (every boss of the cycle has one)");
        Check(BossArenas.All.All(BossArenas.Plain) && BossArenas.All.All(a => BossArenas.Min(a).DistanceTo(V2.Zero) < 0.01f && BossArenas.Max(a).DistanceTo(new V2(Game.Width, Game.Height)) < 0.01f),
            "every arena starts as a plain box: the hub's own 1600 x 900, nothing in it");
        Check(BossArenas.Margin(830) == 800 && BossArenas.Margin(-500) == -200 && BossArenas.Margin(124) == 100 && BossArenas.Margin(126) == 150 && BossArenas.Margin(-75) == -100,
            "a side's margin is whole 50 px squares, at most 800 out and 200 in (so 3200 x 2500 at most)");

        // In the world: the box round the hub's anchor, its walls, pillars and the rim, pits, traps and crates in the arena's units (100 a 50 px square).
        int li = BossArenas.IndexOf(EnemyType.Lich);
        var test = TestArena(li);
        var plan = BossArenas.Plan(test);
        var spike = plan.Traps.FirstOrDefault(t => t.Kind == TrapKind.Spike);
        var laser = plan.Traps.FirstOrDefault(t => t.Kind == TrapKind.Laser);
        Check(plan.Min.DistanceTo(new V2(-400f, -200f)) < 0.01f && plan.Max.DistanceTo(new V2(1800f, 800f)) < 0.01f
              && plan.Layout.Solids.Length == 3 + 4 && plan.Pits.Length == 2 && plan.Traps.Count == 2 && plan.Layout.Crates.Length == 3
              && plan.Layout.Crates[0].Pos.DistanceTo(new V2(625f, 225f)) < 0.01f && plan.Layout.Crates[2].Heavy
              && spike.Pos.DistanceTo(new V2(250f, 625f)) < 0.5f && Math.Abs(spike.HalfX - 50f) < 0.5f && laser.To.DistanceTo(new V2(1400f, 250f)) < 0.5f && Math.Abs(laser.Amount - 100) <= 1
              && plan.Layout.Waypoints.Length > 0 && BossArenas.Plan(test) == plan,
            "a drawn arena in the world: its box (-400,-200)-(1800,800), 3 walls and pillars plus the rim, 2 pits, 2 traps, 3 crates at half the frame's units, built once");
        var pits0 = plan.Pits.Length;
        test.Left = 300;
        Check(BossArenas.Plan(test) != plan && BossArenas.Plan(test).Min.X == -300f && pits0 == 2, "an edit builds it again");
        test.Left = 400;

        // The plan's problems: a piece out of the box, a wall on the boss's spot in the middle.
        Check(BossArenas.Problems(test, test.Pieces).Count == 0
              && BossArenas.Problems(test, test.Pieces.Concat(new[] { ArenaP(CoreLayouts.Wall, -1000, 0, 100, 100) }).ToArray()).Single().StartsWith("1 pieces leave")
              && BossArenas.Problems(test, test.Pieces.Concat(new[] { ArenaP(CoreLayouts.Wall, 1550, 850, 100, 100) }).ToArray()).Single().Contains("boss's spot")
              && BossArenas.Problems(test, test.Pieces.Concat(new[] { ArenaP(CoreLayouts.Crate, 1650, 950) }).ToArray()).Count == 0,
            "a plan's problems: a piece out of the box, a wall or pit on the boss's spot (a crate may stand there)");

        // The edits file: only edited arenas, read back as drawn; REVERT is the code's.
        {
            BossArenaEdits.Set(li, test);
            string file = BossArenaEdits.Serialize();
            string line = BossArenaEdits.Line("Lich", BossArenas.All[li]);
            BossArenaEdits.Revert(li);
            bool plainAgain = BossArenas.Plain(BossArenas.All[li]) && !BossArenaEdits.IsEdited(li);
            int read = BossArenaEdits.Parse(file);
            bool back = BossArenaEdits.Line("Lich", BossArenas.All[li]) == line && BossArenaEdits.IsEdited(li);
            int lines = file.Split('\n').Count(l => l.Length > 0 && !l.StartsWith("#!"));
            BossArenaEdits.Parse("Lich\t9999,-9999,30,0\t");
            bool clamped = BossArenas.All[li].Left == 800 && BossArenas.All[li].Right == -200 && BossArenas.All[li].Top == 50;
            BossArenaEdits.Revert(li);
            Check(lines == 1 && read == 1 && back && plainAgain && clamped && BossArenas.Plain(BossArenas.All[li]),
                "the edits file holds only the edited arena, reads back as drawn, keeps margins in range; REVERT is the code's");

            // SAVE in the Unity editor folds a line into BossArenas.cs (its margins and pieces), and COPY CODE gives the same entry.
            string code = File.ReadAllText(Path.Combine(ScriptsDir, "Core", "BossArenas.cs")).Replace("\r\n", "\n");
            var folded = new List<string>();
            string rest;
            string next = LayoutFold.Arenas(code, BossArenaEdits.Line("Lich", test) + "\nNobody\t0,0,0,0\t\n", out rest, folded);
            var again = new List<string>();
            string rest2;
            string twice = LayoutFold.Arenas(next, BossArenaEdits.Line("Lich", test) + "\n", out rest2, again);
            string copy = LayoutFold.ArenaCopyText(test);
            string entry = copy.Substring(copy.IndexOf("new BossArena", StringComparison.Ordinal)).TrimEnd('\n');
            Check(folded.SequenceEqual(new[] { "Lich" }) && rest.StartsWith("Nobody") && next.Contains("Name = \"Lich\", Left = 400, Right = 200, Top = 200, Bottom = -100,")
                  && next.Contains("P(0, -600, 200, 100, 600)") && twice == next && rest2.Length == 0 && next.Contains(entry)
                  && next.Contains("Name = \"Colossus\", Left = 0, Right = 0, Top = 0, Bottom = 0,") && next.Length > code.Length,
                "SAVE folds an arena's margins and pieces into BossArenas.cs (again: no change), an unknown name stays in the file; COPY CODE is the same entry");
        }

        // In a game: the drawn arena of the boss coming next. The beam-in lands everyone in it, the same arena on the client; walled
        // round its box, its plan the floor plan, its pits and traps in play; after the boss everyone is beamed back where they stood.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.PropsOn = true;
        Action NoPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Action Quiet = () =>
        {
            ((IList)typeof(Game).GetField("spawnQueue", flags).GetValue(g)).Clear();
            ((IList)typeof(Game).GetField("squadQueue", flags).GetValue(g)).Clear();
            foreach (var e in g.Enemies.Values) e.Hp = 0f;
            foreach (var b in g.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind)).ToList()) g.Bullets.Remove(b.Id);
        };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 3, NoPicks);
        Quiet();
        Run(s, dt, 10f, () => g.State == MatchState.Intermission, () => { NoPicks(); Quiet(); });

        // A plain arena: the boss is fought in the hub as ever (no beam outside the rooms, nothing up).
        g.Wave = 5; g.BossSlot = false; g.Leg = 1;
        int ai = g.ArenaIndexNow();
        bool plainBoss = false;
        {
            g.State = MatchState.Intermission; g.StateTimer = 0f;
            Run(s, dt, 3f, () => g.State == MatchState.Fighting, NoPicks);
            plainBoss = g.State == MatchState.Fighting && g.BossNow && !g.BossArenaUp && !cg.BossArenaUp && !g.Walled && g.ArenaMax.DistanceTo(new V2(Game.Width, Game.Height)) < 0.01f
                        && g.Players.Values.All(p => p.WarpT == 0f);
            Quiet();
            Run(s, dt, 6f, () => g.State == MatchState.Intermission && !g.Players.Values.Any(p => p.WarpT > 0f), () => { NoPicks(); Quiet(); });
        }
        Check(ai >= 0 && plainBoss && !g.BossArenaUp, "a plain arena: the boss is fought in the hub as before (no beam, no arena, the edges wrap)");

        // Drawn: the next boss's arena.
        g.Wave = 5; g.BossSlot = false; g.Leg = 1;
        g.State = MatchState.Intermission; g.StateTimer = 30f;
        BossArenaEdits.Set(ai, TestArena(ai));
        var homes = new Dictionary<int, V2> { { 1, new V2(700f, 450f) }, { 2, new V2(1500f, 300f) } };
        foreach (var kv in homes)
        {
            g.Players[kv.Key].Pos = g.Players[kv.Key].Disp = kv.Value;
            cg.Players[kv.Key].Pos = cg.Players[kv.Key].Disp = kv.Value;
        }
        Run(s, dt, 0.3f, null, NoPicks);
        g.StateTimer = 0f;
        Run(s, dt, 0.4f, null, NoPicks);
        Check(g.State == MatchState.Intermission && g.Players.Values.All(p => p.WarpT > 0f) && g.Effects.Count(e => e.Kind == FxKind.BossBeam) >= 2
              && cg.Effects.Any(e => e.Kind == FxKind.BossBeam) && !g.BossArenaUp,
            "a drawn arena: the boss wave waits while the whole team is beamed (" + g.State + ")");
        Run(s, dt, 1f, () => g.BossArenaUp && cg.BossArenaUp, NoPicks);
        var pl = g.ArenaPlan;
        Func<Game, Player, bool> inArena = (gg, p) => p.Pos.X > gg.ArenaMin.X && p.Pos.Y > gg.ArenaMin.Y && p.Pos.X < gg.ArenaMax.X && p.Pos.Y < gg.ArenaMax.Y
            && !gg.ActiveLayout.Solids.Any(w => Layouts.Inside(w, p.Pos, p.Def.BodyR - 1f)) && gg.PitAt(p.Pos) < 0;
        Check(pl != null && cg.ArenaPlan != null && cg.ArenaPlan.Arena == pl.Arena && g.ArenaMin.DistanceTo(new V2(-400f, -200f)) < 0.01f
              && cg.ArenaMin.DistanceTo(g.ArenaMin) < 0.01f && cg.ArenaMax.DistanceTo(g.ArenaMax) < 0.01f && g.Walled && cg.Walled && !g.RoomsOn
              && g.ActiveLayout == pl.Layout && cg.ActiveLayout.Solids.Length == pl.Layout.Solids.Length && g.ActivePits.Length == 2 && cg.ActivePits.Length == 2
              && g.RoomTrapList.Count == 2 && cg.RoomTrapList.Count == 2 && g.Players.Values.All(p => inArena(g, p)),
            "the arena goes up as they move, on the client too (from the boss of the wave): its box, walls, pits and traps; everyone landed inside it, off its walls and pits");
        Run(s, dt, 2f, () => g.State == MatchState.Fighting, NoPicks);
        var randomIn = typeof(Game).GetMethod("RandomInArena", flags, null, new[] { typeof(float) }, null);
        var spots = Enumerable.Range(0, 300).Select(i => (V2)randomIn.Invoke(g, new object[] { 20f })).ToList();
        int crates = g.Props.Values.Count(p => p.Kind == PropKind.Crate || p.Kind == PropKind.HeavyCrate);
        Check(g.State == MatchState.Fighting && g.BossNow && g.BossArenaUp && crates == 3 && g.Enemies.Values.Any(e => e.Dormant)
              && spots.All(p => p.X >= -380f && p.X <= 1780f && p.Y >= -180f && p.Y <= 780f) && spots.Any(p => p.X < 0f) && spots.Any(p => p.Y < 0f),
            "the boss wave starts in it: its crates and sleepers down, spots picked across its box (" + crates + " crates)");
        // Out past its side: held in by its walls (no wrap).
        var me = g.Players[1];
        me.Pos = me.Disp = new V2(-450f, 300f);
        Run(s, dt, 0.3f, null, NoPicks);
        Check(g.Players[1].Pos.X >= -400f + g.Players[1].Def.BodyR - 1f && g.Players[1].Pos.X < 0f, "out past its left side: held in by its wall at -400, no wrap (" + g.Players[1].Pos.X + ")");
        foreach (var kv in homes) g.Players[kv.Key].Pos = g.Players[kv.Key].Disp = new V2(-300f + kv.Key * 60f, -100f);  // (out in the margins when the boss falls)

        // The boss falls: a moment, then each is beamed back to the spot they left and the arena goes.
        Quiet();
        Run(s, dt, 3f, () => g.State == MatchState.Intermission, () => { NoPicks(); Quiet(); });
        bool stillUp = g.State == MatchState.Intermission && g.BossArenaUp;
        Run(s, dt, 5f, () => !g.BossArenaUp && !cg.BossArenaUp && g.Players.Values.All(p => p.WarpT == 0f), NoPicks);
        Run(s, dt, 0.3f, null, NoPicks);
        Check(stillUp && !g.BossArenaUp && !cg.BossArenaUp && homes.All(kv => g.Players[kv.Key].Pos.DistanceTo(kv.Value) < 2f && cg.Players[kv.Key].Pos.DistanceTo(kv.Value) < 2f)
              && g.ArenaMax.DistanceTo(new V2(Game.Width, Game.Height)) < 0.01f && cg.ArenaMax.DistanceTo(new V2(Game.Width, Game.Height)) < 0.01f && g.ActivePits.Length == 0
              && !g.Props.Values.Any(p => p.Pos.X < 0f || p.Pos.Y < 0f),
            "after the boss everyone is beamed back to where they stood, the arena gone on both (its crates with it)");

        // TEST (the Cell Editor): beams the team into an arena now, back after the next wave.
        string why = g.DevTestBossArena(ai);
        Run(s, dt, 1.5f, () => g.BossArenaUp, NoPicks);
        Check(why == "" && g.BossArenaUp && g.ArenaIndexUp == ai, "the editor's TEST beams the team into the arena now");

        // The bosses' arena things follow its box (-400, -200)..(1800, 800): the Warden's riot doors sit on its walls and its adds come
        // in through them inside it; the Queen's honeycomb covers it; the Dual Reaper's pillars stand in its corners.
        V2 lo = g.BossLo, hi = g.BossHi;
        Func<V2, bool> inBox = p => p.X > lo.X && p.Y > lo.Y && p.X < hi.X && p.Y < hi.Y;
        var doors = Enumerable.Range(0, Game.RiotDoors.Length).Select(i => g.RiotDoorAt(i)).ToList();
        bool onWalls = doors.Take(2).All(d => d.X == lo.X) && doors.Skip(2).Take(2).All(d => d.X == hi.X) && doors.Skip(4).All(d => d.Y == hi.Y)
                       && doors.All(d => d.X >= lo.X && d.X <= hi.X && d.Y >= lo.Y && d.Y <= hi.Y);
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        Run(s, dt, 0.2f, null, NoPicks);
        typeof(Game).GetMethod("OpenRiotDoors", flags).Invoke(g, new object[] { new WardenState(), 6 });
        typeof(Game).GetMethod("CallGuards", flags).Invoke(g, new object[] { new WardenState(), 12 });
        var adds = g.Enemies.Values.Where(e => e.Type == EnemyType.Rioter || e.Type == EnemyType.Guard).ToList();
        Check(lo.X == -400f && lo.Y == -200f && hi.X == 1800f && hi.Y == 800f && onWalls && adds.Count >= 6 && adds.All(e => inBox(e.Pos))
              && adds.Any(e => e.Pos.X < 0f) && adds.Any(e => e.Pos.X > Game.Width),
            "a stretched arena: the Warden's riot doors on its walls, its rioters and guards come in through them inside its box (" + adds.Count + ")");
        var cells = g.HiveCells;
        var pillars = (V2[])typeof(Game).GetMethod("PillarSpots", flags).Invoke(g, null);
        Check(cells.All(c => c.X >= lo.X && c.Y >= lo.Y && c.X <= hi.X && c.Y <= hi.Y) && cells.Any(c => c.X < -300f) && cells.Any(c => c.Y < -100f)
              && cells.Any(c => c.X > 1700f) && !cells.Any(c => c.Y > 800f) && cells.Length > Game.HubHiveCells.Length && cg.HiveCells.Length == cells.Length
              && pillars.All(inBox) && pillars[0].DistanceTo(lo + new V2(110f, 110f)) < 0.01f && pillars[3].DistanceTo(hi - new V2(110f, 110f)) < 0.01f,
            "a stretched arena: the Queen's honeycomb covers its box (the same cells on the client), the Dual Reaper's pillars in its corners (" + cells.Length + " cells)");
        BossArenaEdits.Revert(ai);
        Run(s, dt, 0.1f, null, NoPicks);
        Check(Enumerable.Range(0, Game.RiotDoors.Length).All(i => g.RiotDoorAt(i).X == Game.RiotDoors[i].X && g.RiotDoorAt(i).Y == Game.RiotDoors[i].Y)
              && g.HiveCells == Game.HubHiveCells,
            "the hub's box again: the Warden's doors and the honeycomb exactly the hub's");
    }
}
