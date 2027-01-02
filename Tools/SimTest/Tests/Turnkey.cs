using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The Turnkey (Core/Turnkey.cs): the Warden faction's trapper. It debuts on the approach's fifth wave, runs from you (out
// of corners too), plants Floor Mines, Shackle Traps and Mop Slicks, builds Cell Doors that let Rioters out (jammed once it
// dies), and none of what it leaves holds a wave open.
static partial class Program
{
    static void TurnkeyTest(float dt)
    {
        var NPf = BindingFlags.NonPublic | BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", NPf);
        var hurt = typeof(Game).GetMethod("HurtEnemy", NPf);
        var build = typeof(Game).GetMethod("BuildWave", NPf);
        var queueF = typeof(Game).GetField("spawnQueue", NPf);
        var squadsF = typeof(Game).GetField("squadQueue", NPf);

        // --- The roster and its debut ---------------------------------------------------------------------------------
        var tm = Approaches.For(EnemyType.Warden).Members.FirstOrDefault(m => m.Type == EnemyType.Turnkey);
        Check(tm != null && tm.Debut == 5 && tm.From == 3, "the Warden's faction has the Turnkey, from its third step, debuting on the approach's fifth wave");
        Check(Approaches.All.All(f => f.Members.All(m => m.Debut == 0 || m.Type == EnemyType.Turnkey)), "only the Turnkey has a debut wave");
        Func<Action<Game>, int, int, int> turnkeys = (setup, n, seed) =>
        {
            Game.SeedForTests(5150 + n * 100 + seed);
            var g0 = new Session().Game;
            setup(g0);
            build.Invoke(g0, new object[] { n });
            var all = new List<EnemyType>((List<EnemyType>)queueF.GetValue(g0));
            foreach (var q in (List<SquadDef>)squadsF.GetValue(g0))
                all.AddRange(q.Members);
            return all.Count(t => t == EnemyType.Turnkey);
        };
        Action<Game> quick = g0 => { g0.Quick = true; g0.QuickOrder = new[] { EnemyType.Warden, EnemyType.HiveQueen }; };
        Action<Game> quickLater = g0 => { g0.Quick = true; g0.QuickOrder = new[] { EnemyType.HiveQueen, EnemyType.Warden }; };
        Action<Game> plain = g0 => { g0.Diff.Set(DiffKnob.Campaign, 0f); g0.Diff.Set(DiffKnob.ApproachShare, 0.6f); };
        int q5 = 0, sooner = 0, l15 = 0, p5 = 0, hive5 = 0;
        for (int r = 0; r < 12; r++)
        {
            q5 += turnkeys(quick, 5, r) > 0 ? 1 : 0;
            sooner += turnkeys(quick, 1, r) + turnkeys(quick, 2, r) + turnkeys(quick, 3, r) + turnkeys(quick, 4, r);
            l15 += turnkeys(quickLater, 15, r) > 0 ? 1 : 0;
            p5 += turnkeys(plain, 5, r) > 0 ? 1 : 0;
            hive5 += turnkeys(quickLater, 5, r);
        }
        Console.WriteLine("  Turnkey in wave 5 of the Warden's approach: Quick Play {0}/12, Quick Play's second leg (wave 15) {1}/12, a plain run {2}/12; in waves 1-4: {3}; before the Hive Queen: {4}",
            q5, l15, p5, sooner, hive5);
        Check(q5 == 12 && l15 == 12 && p5 == 12, "a Turnkey always comes on the fifth wave of the Warden's approach (Quick Play, its later legs, a plain run)");
        Check(sooner == 0 && hive5 == 0, "never before that, and not in another boss's approach");

        // --- Live: a test arena held open by a frozen anchor --------------------------------------------------------------
        var s = StartPlain(dt, 19);
        var g = s[0].Game;
        var me = g.Players[1];
        var friend = g.Players[2];
        Func<EnemyType, V2, Enemy> put = (t, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { t, at, 0f, 0, false });
            e.SpawnT = 0f;
            return e;
        };
        Enemy anchor = null;
        Action quiet = () =>
        {
            ((List<EnemyType>)queueF.GetValue(g)).Clear();
            ClearSquads(g);
            if (anchor == null) { anchor = put(EnemyType.Grunt, new V2(1500f, 80f)); anchor.Hp = anchor.MaxHp = 1e7f; }
            foreach (var e0 in g.Enemies.Values) if (e0 != anchor) e0.Hp = 0f;
            Run(s, dt, 0.2f, null, () => { anchor.FrozenT = 1f; anchor.FireT = 99f; anchor.Pos = new V2(1500f, 80f); });
            g.Bullets.Clear();
            g.Patches.Clear();
        };
        Run(s, dt, 8f, () => g.State == MatchState.Fighting);
        quiet();
        g.DevSetGod(2, true);
        Action away = () => { friend.Pos = new V2(150f, 820f); friend.VanishT = 1e6f; };
        Action hold = () => { ((List<EnemyType>)queueF.GetValue(g)).Clear(); ClearSquads(g); anchor.FrozenT = 1f; anchor.FireT = 99f; away(); };
        V2 home = new V2(800f, 450f);
        me.Pos = home; me.Hp = me.MaxHp = 5000f;

        // Runs: kept from working, it gets away from you.
        var tk = put(EnemyType.Turnkey, home + new V2(-150f, 0f));
        Run(s, dt, 2f, null, () => { hold(); me.Pos = home; tk.Phase = 1; tk.PhaseT = 99f; tk.T2 = 99f; });
        float fled = tk.Pos.DistanceTo(home);
        // ...and out of a corner, round you rather than into the walls.
        V2 corner = g.ArenaMin + new V2(30f, 30f);
        tk.Pos = corner;
        V2 meAt = corner + new V2(110f, 110f);
        Run(s, dt, 2.5f, null, () => { hold(); me.Pos = meAt; tk.Phase = 1; tk.PhaseT = 99f; tk.T2 = 99f; });
        float outOfCorner = tk.Pos.DistanceTo(corner), fromMe = tk.Pos.DistanceTo(meAt);
        Console.WriteLine("  runs: 150 -> {0:0} px from you in 2 s; from a corner with you 155 px off: {1:0} px out of it, {2:0} px from you", fled, outOfCorner, fromMe);
        Check(fled > Game.TurnkeyFlee - 30f, "a Turnkey runs from you (to about TurnkeyFlee away)");
        Check(outOfCorner > 250f && fromMe > 200f, "a cornered Turnkey slides out round you instead of pinning itself in the corner");
        tk.Hp = 0f;
        quiet();

        // Gives up (TurnkeyCornered): past TurnkeyGiveUp s alive, or as the wave's last foe, it walks at you instead.
        me.Pos = home;
        tk = put(EnemyType.Turnkey, home + new V2(-320f, 0f));
        Run(s, dt, 0.1f, null, () => { hold(); me.Pos = home; });
        bool freshRuns = !g.TurnkeyCornered(tk);
        g.Enemies.Remove(anchor.Id);
        bool lastGivesUp = g.TurnkeyCornered(tk);
        g.Enemies[anchor.Id] = anchor;
        tk.T = Game.TurnkeyGiveUp + 1f;
        Run(s, dt, 1.5f, null, () => { hold(); me.Pos = home; tk.Phase = 1; tk.PhaseT = 99f; tk.T2 = 99f; });
        float closed = tk.Pos.DistanceTo(home);
        Console.WriteLine("  gives up: fresh with another foe left: running {0}; the last foe: gives up {1}; after {2} s: 320 -> {3:0} px from you in 1.5 s",
            freshRuns, lastGivesUp, Game.TurnkeyGiveUp, closed);
        Check(freshRuns && lastGivesUp, "a Turnkey keeps running while another foe is left, and gives up as the wave's last");
        Check(closed < 150f, "after TurnkeyGiveUp s it walks at you instead of running");
        tk.Hp = 0f;
        quiet();

        // Works: plants traps, builds a door that lets Rioters out; the friend's game sees it all.
        me.Pos = home;
        tk = put(EnemyType.Turnkey, home + new V2(-380f, 0f));
        int tkId = tk.Id;
        bool planted = false, built = false, clientPhase = false, clientDoor = false;
        int traps = 0, slicks = 0;
        var seenTraps = new HashSet<int>();
        var rioters = new HashSet<int>();
        Run(s, dt, 12f, null, () =>
        {
            hold();
            me.Pos = home;
            planted |= tk.Phase == 2;
            built |= tk.Phase == 3;
            foreach (var o in g.Enemies.Values)
            {
                if ((o.Type == EnemyType.FloorMine || o.Type == EnemyType.ShackleTrap) && o.ParentId == tkId && seenTraps.Add(o.Id)) traps++;
                if (o.Type == EnemyType.Rioter && g.Enemies.TryGetValue(o.ParentId, out var d) && d.Type == EnemyType.CellDoor) rioters.Add(o.Id);
            }
            slicks = Math.Max(slicks, g.Patches.Values.Count(pt => pt.Kind == PatchKind.Slick));
            Enemy ce;
            if (s[1].Game.Enemies.TryGetValue(tkId, out ce) && ce.Phase >= 2 && ce.PhaseT > 0f) clientPhase = true;
            clientDoor |= s[1].Game.Enemies.Values.Any(o => o.Type == EnemyType.CellDoor);
        });
        var doors = g.Enemies.Values.Where(o => o.Type == EnemyType.CellDoor).ToList();
        int foes = g.Foes(), counted = g.Enemies.Values.Count(o => !Game.IsPlanted(o.Type));
        Console.WriteLine("  works for 12 s: planted {0}, built {1}; {2} traps, {3} slicks, {4} doors, {5} Rioters let out; Foes {6} (of {7} enemies)",
            planted, built, traps, slicks, doors.Count, rioters.Count, foes, g.Enemies.Count);
        Check(planted && traps + slicks >= 2, "it stops to plant traps (mines, shackles, slicks) as it goes");
        Check(built && doors.Count >= 1 && rioters.Count >= 1, "it builds a Cell Door, and the door lets Rioters out");
        Check(doors.All(d => d.ParentId == tkId) && rioters.Count <= Game.DoorKids * Math.Max(1, doors.Count) + 2, "a door's Rioters are capped");
        Check(foes == counted && doors.Count > 0, "doors and traps don't hold the wave open (Foes skips them)");
        Check(clientPhase && clientDoor, "the friend's game sees the Turnkey working and its door");

        // Its doors stand in an outer wall, facing in: the body DoorIn from a wall's face, floor in front, none behind.
        Func<Enemy, float> faceGap = d =>
        {
            V2 n = V2.FromAngle(d.Facing), face = d.Pos - n * Game.DoorIn;
            float gap = float.MaxValue;
            if (g.RoomsOn)
                foreach (var w in g.CurrentWorld.Walls())
                    if (!w.Round && Layouts.Inside(w, face - n * 2f, 0f)) gap = 0f;
            if (!g.RoomsOn)
                gap = Math.Min(Math.Min(Math.Abs(face.X - g.ArenaMin.X), Math.Abs(face.X - g.ArenaMax.X)), Math.Min(Math.Abs(face.Y - g.ArenaMin.Y), Math.Abs(face.Y - g.ArenaMax.Y)));
            return gap;
        };
        Func<V2, bool> floor = p => g.CurrentWorld.Areas.Any(a => a.Contains(p));
        bool inWall = doors.All(d => faceGap(d) < 1f), facingIn = doors.All(d => floor(d.Pos + V2.FromAngle(d.Facing) * 60f));
        Console.WriteLine("  its doors: {0}; in a wall {1}, facing in {2}; rooms {3}", string.Join(" ", doors.Select(d => string.Format("({0:0},{1:0} {2:0}deg)", d.Pos.X, d.Pos.Y, d.Facing * 57.3f))), inWall, facingIn, g.RoomsOn);
        Check(inWall && facingIn, "a Cell Door is built into an outer wall, facing into the arena");
        Check(doors.Count < 2 || doors[0].Pos.FartherThan(doors[1].Pos, Game.DoorApart - 1f), "its doors stand apart along the wall");
        var doorSpot = typeof(Game).GetMethod("DoorSpot");
        var spotArgs = new object[] { new V2(800f, 450f), null, null };
        bool found = (bool)doorSpot.Invoke(g, spotArgs);
        V2 spotAt = (V2)spotArgs[1], spotIn = (V2)spotArgs[2];
        Check(found && floor(spotAt + spotIn * 60f) && spotAt.DistanceTo(new V2(800f, 450f)) <= Game.DoorReach, "DoorSpot finds a free spot on a wall near the middle of the arena");

        // Its death jams its doors: no more Rioters.
        hurt.Invoke(g, new object[] { tk, 1e6f, 1 });
        Run(s, dt, 0.5f, null, () => { hold(); me.Pos = home; });
        int before = rioters.Count;
        Run(s, dt, 6f, null, () =>
        {
            hold();
            me.Pos = home;
            foreach (var o in g.Enemies.Values)
                if (o.Type == EnemyType.Rioter && g.Enemies.TryGetValue(o.ParentId, out var d) && d.Type == EnemyType.CellDoor) rioters.Add(o.Id);
        });
        bool jammed = doors.All(d => !g.Enemies.ContainsKey(d.Id) || g.Enemies[d.Id].Phase == 2);
        Check(!g.Enemies.ContainsKey(tkId) && jammed && rioters.Count == before, "with its Turnkey dead a door jams shut and lets no more out");
        quiet();

        // Being built: a door stands at its spot (phase 3) and opens for business when the work's done; if its Turnkey dies
        // at the work, the half-built door goes.
        var tk2 = put(EnemyType.Turnkey, home + new V2(300f, -200f));
        tk2.T2 = 0f; tk2.PhaseT = 0f; tk2.Phase = 1;
        Enemy building = null;
        Run(s, dt, 1f, () => (building = g.Enemies.Values.FirstOrDefault(o => o.Type == EnemyType.CellDoor && o.ParentId == tk2.Id)) != null, () => { hold(); me.Pos = home; });
        bool startedBuilt = building != null && building.Phase == 3 && tk2.Phase == 3;
        Run(s, dt, 0.3f, null, () => { hold(); me.Pos = home; tk2.Pos = home + new V2(300f, -200f); });
        bool clientBuilding = building != null && s[1].Game.Enemies.TryGetValue(building.Id, out var cb) && cb.Phase == 3;
        Run(s, dt, Game.TurnkeyBuild, null, () => { hold(); me.Pos = home; tk2.Pos = home + new V2(300f, -200f); });
        bool opened = building != null && building.Phase == 1;
        Console.WriteLine("  a door being built: started {0} (the friend sees it {1}), working after {2:0.0} s {3}", startedBuilt, clientBuilding, Game.TurnkeyBuild, opened);
        Check(startedBuilt && clientBuilding && opened, "a door stands at its spot while the Turnkey builds it, then starts letting Rioters out");
        tk2.T2 = 0f; tk2.PhaseT = 0f; tk2.Phase = 1;
        Enemy half = null;
        Run(s, dt, 1f, () => (half = g.Enemies.Values.FirstOrDefault(o => o.Type == EnemyType.CellDoor && o.ParentId == tk2.Id && o.Phase == 3)) != null, () => { hold(); me.Pos = home; });
        if (half != null) hurt.Invoke(g, new object[] { tk2, 1e6f, 1 });
        Run(s, dt, 0.5f, null, () => { hold(); me.Pos = home; });
        Check(half != null && !g.Enemies.ContainsKey(half.Id), "a door half built when its Turnkey dies goes with it");

        quiet();

        // In the Rooms world: on a wall with floor in front and none behind (not a wall between two rooms).
        foreach (var gg in new[] { g, s[1].Game }) gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        Run(s, dt, 0.6f, null, () => { hold(); });
        if (g.RoomsOn)
        {
            var hub = g.CurrentWorld.Areas[g.CurrentWorld.Hub];
            var rArgs = new object[] { (hub.Min + hub.Max) * 0.5f, null, null };
            bool rFound = (bool)doorSpot.Invoke(g, rArgs);
            V2 rAt = (V2)rArgs[1], rIn = (V2)rArgs[2], rFace = rAt - rIn * Game.DoorIn;
            bool onWall = g.CurrentWorld.Walls().Any(w => !w.Round && Layouts.Inside(w, rFace - rIn * 2f, 0f));
            bool outer = floor(rFace + rIn * 40f) && !g.CurrentWorld.Areas.Any(a => !a.Sealed && !a.Floating && a.Contains(rFace - rIn * (Rooms.WallT + 16f)));
            Console.WriteLine("  the Rooms world: a door spot {0} at {1:0},{2:0} facing {3:0},{4:0}; on a wall {5}, outer {6}", rFound, rAt.X, rAt.Y, rIn.X, rIn.Y, onWall, outer);
            Check(rFound && onWall && outer, "in the Rooms world a door goes on an outer wall, facing in");
        }
        else
            Console.WriteLine("  (the Rooms world didn't come up: its check skipped)");
        foreach (var gg in new[] { g, s[1].Game }) gg.Diff.Set(DiffKnob.ArenaExpanding, 0f);
        Run(s, dt, 0.3f, null, () => { hold(); });

        // A Floor Mine: arms, beeps when you step close, blows up.
        me.Pos = home;
        var mine = put(EnemyType.FloorMine, home + new V2(0f, -120f));
        int mineId = mine.Id;
        Run(s, dt, Game.FloorMineArm + 0.1f, null, () => { hold(); me.Pos = home; });
        bool armed = mine.Phase == 1;
        float hp0 = me.Hp;
        Run(s, dt, 1.5f, () => !g.Enemies.ContainsKey(mineId), () => { hold(); me.Pos = home + new V2(0f, -120f + Game.FloorMineTrigger); });
        Run(s, dt, 0.2f, null, () => { hold(); });
        Console.WriteLine("  Floor Mine: armed {0}, blew up {1}, you lost {2:0}", armed, !g.Enemies.ContainsKey(mineId), hp0 - me.Hp);
        Check(armed && !g.Enemies.ContainsKey(mineId) && me.Hp < hp0, "a Floor Mine arms, then blows up when you step close");

        // A Shackle Trap: snaps shut and holds you.
        me.Pos = home;
        var snare = put(EnemyType.ShackleTrap, home + new V2(120f, 0f));
        int snareId = snare.Id;
        Run(s, dt, Game.SnareArm + 0.1f, null, () => { hold(); me.Pos = home; });
        me.InvulnT = 0f;
        bool held = false;
        Run(s, dt, 0.3f, () => me.StunT > 0f, () => { hold(); me.Pos = home + new V2(120f, 0f); });
        held = me.StunT > 0f;
        Run(s, dt, Game.SnareLinger + 0.3f, null, () => { hold(); });
        Check(held && !g.Enemies.ContainsKey(snareId), "a Shackle Trap snaps shut on you (rooted), then lets go and is gone");

        // A Mop Slick slows you while you stand in it.
        g.Patches.Clear();
        typeof(Game).GetMethod("SpawnPatchAt", NPf).Invoke(g, new object[] { PatchKind.Slick, home, Game.SlickWarn, Game.SlickWarn + Game.SlickLife, Game.SlickRadius, Game.SlickRadius });
        Run(s, dt, Game.SlickWarn + 0.1f, null, () => { hold(); me.Pos = home; });
        var slowAt = typeof(Game).GetMethod("HoneySlowAt", NPf);
        float inside = (float)slowAt.Invoke(g, new object[] { home }), outside = (float)slowAt.Invoke(g, new object[] { home + new V2(200f, 0f) });
        Check(Math.Abs(inside - Game.SlickSlow) < 0.01f && outside == 1f && s[1].Game.Patches.Values.Any(pt => pt.Kind == PatchKind.Slick), "a Mop Slick slows you inside it (and the friend's game has it)");

        // The wave cleared: what it left behind goes.
        put(EnemyType.CellDoor, home + new V2(-200f, 0f));
        put(EnemyType.FloorMine, home + new V2(-250f, 60f));
        typeof(Game).GetMethod("ClearPods", NPf).Invoke(g, new object[0]);
        Check(!g.Enemies.Values.Any(o => Game.IsPlanted(o.Type)), "a cleared wave takes its doors and traps with it");
        foreach (var h in s) h.Leave("");
    }
}
