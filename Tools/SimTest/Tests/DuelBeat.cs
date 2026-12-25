using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Duelist's countdown to his next volley (DuelBeat, Duelist.cs), which his animated moves are timed by (DuelMoves.cs): right at any fire rate and while
// he's slowed, the same for a client between snapshots; which volley is a fan, who of the Masquerade's four fires, which way his spiral's streams leave, and what his guard turns aside.
static partial class Program
{
    static void DuelBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 30, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var e0 = Find(s[0], EnemyType.Duelist); return e0 != null && e0.SpawnT <= 0f && e0.Duel != null && e0.Duel.TurnT > 0f; });
        var e = Find(s[0], EnemyType.Duelist); var q = e.Duel;
        Func<DuelState> theirs = () => { var o = Find(s[1], EnemyType.Duelist); return o != null ? o.Duel : null; };
        var rounds = (DuelTurn[][])typeof(Game).GetField("DuelTurns", flags).GetValue(null);
        float step = (float)typeof(Game).GetField("DuelSpiralTurn", flags).GetValue(null);  // (his spiral turns that much a shot)
        Action<int> health = stage => e.Hp = e.MaxHp * new[] { 0.9f, 0.5f, 0.2f, 0.09f }[stage];
        Action<DuelTurn, float> before = (turn, breather) =>  // the turn before `turn`, with that long left of it
        {
            int stage = Array.FindIndex(rounds, l => l.Contains(turn)), n = rounds[stage].Length;
            q.Stage = (DuelStage)stage; q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step];
            q.TurnT = 0f; q.TurnLen = breather; q.TransT = q.SaluteT = q.StaggerT = q.DashWarn = 0f; q.Dash = DuelDash.None; q.Fired = 99; q.Ring = 0f;
            q.Blades.Clear();
            foreach (var d in g.Enemies.Values.Where(d => d.Type == EnemyType.Decoy).ToList()) g.Enemies.Remove(d.Id);  // (of a Masquerade cut short)
            health(stage);
        };
        // At the plain fire rate, at 1.6 times it, and in a Tortoise Oracle's circle (a boss at 0.75 speed).
        foreach (string how in new[] { "x1", "x1.6", "slowed" })
        {
            bool slowed = how == "slowed";
            g.Diff.Set(DiffKnob.FireRate, how == "x1.6" ? 1.6f : 1f);
            foreach (var turn in new[] { DuelTurn.Volleys, DuelTurn.Masquerade, DuelTurn.Flourish })
            {
                int stage = Array.FindIndex(rounds, l => l.Contains(turn));
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                before(turn, turn == DuelTurn.Flourish ? 999f : 0.8f);
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys);
                float clock = 0f, due = -1f, arm = 0f, worst = 0f, every = 0f;
                int volleys = 0, close = 0, apart = 0, looks = 0, streams = 0, turned = 0, kinds = 0, fans = 0;
                bool fan = false; int whose = -1;
                Run(s, dt, turn == DuelTurn.Flourish ? 7f : 9.5f, () => q.Turn != turn && clock > 1.4f, () =>
                {
                    health(stage);
                    if (slowed)
                        g.Zones[99999] = new Zone { Id = 99999, Kind = ZoneKind.TortoiseOracle, Pos = e.Pos, Radius = 400f, T = 5f, Duration = 5f, Owner = 1 };
                    g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
                    clock += dt;
                    var made = g.Bullets.Values.Where(b => b.Source == e.Type && !seen.Contains(b.Id)).ToList();
                    var volley = made.Where(b => b.Kind == (turn == DuelTurn.Flourish ? Defs.SmallShot : b.Kind)).ToList();
                    if (q.Turn == turn && volley.Count > 0)
                    {
                        volleys++; every = q.ShotEvery;
                        float off = due < 0f ? 9f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                        if (turn == DuelTurn.Volleys)
                        {
                            bool was = volley.Count(b => b.Kind == Defs.SmallShot) >= 8;
                            if (was) fans++;
                            if (was == fan) kinds++;
                        }
                        else if (turn == DuelTurn.Masquerade)
                        {
                            bool his = volley.Any(b => b.Kind == Defs.PierceShot);
                            if (his == (whose == q.RealSlot)) kinds++;
                        }
                        else if (volley.Count == 3)
                        {
                            streams++;
                            if (Math.Abs(MathX.WrapPi((volley[0].Vel.Angle - arm) * 3f) / 3f) < 0.02f) turned++;  // (any one of the three)
                        }
                    }
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f; arm = q.Arm + (q.ShotEvery > 0f ? step * q.ShotIn / q.ShotEvery : 0f); fan = q.Fan; whose = q.MaskShot % 4;
                    var c = theirs();
                    if (q.Turn == turn && q.ShotEvery > 0f && c != null && c.Turn == turn)
                    {
                        looks++;
                        float d = Math.Abs(c.ShotIn - q.ShotIn);
                        if (turn == DuelTurn.Flourish ? Math.Abs(MathX.WrapPi((c.Arm - q.Arm) * 3f) / 3f) > 0.35f  // (its shots come too fast to tell one from the next: its streams)
                            : Math.Min(d, Math.Abs(q.ShotEvery - d)) > 0.15f && c.Fan == q.Fan && c.MaskShot % 4 == q.MaskShot % 4)
                            apart++;  // (round the countdown; a snapshot's age off)
                    }
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                });
                Console.WriteLine("  duelist beat {0}, {1}: {2} volleys ({3} fans), every {4:0.00} s, off by at most {5:0.000} s; the client apart {6} of {7}; {8} foretold right, {9} of {10} streams", turn, how, volleys, fans, every, worst, apart, looks, kinds, turned, streams);
                Check(volleys >= 4 && close == volleys, "the countdown is right for every " + turn + " volley, " + how);
                Check(looks > 0 && apart <= looks / 20, "a client counts down to the same " + turn + " volleys, " + how);
                if (turn == DuelTurn.Volleys)
                    Check(kinds == volleys && fans > 0 && fans < volleys, "whether it's a thrust or a fan is known before it leaves, " + how);
                else if (turn == DuelTurn.Masquerade)
                    Check(kinds == volleys, "whose turn it is to fire, of the four, is known before he does, " + how);
                else
                    Check(streams > 20 && turned == streams, "which way the spiral's streams leave is known before they do, " + how);
            }
        }
        g.Diff.Set(DiffKnob.FireRate, 1f);
        g.Zones.Remove(99999);

        // The Masquerade's four places: a client knows who has which.
        before(DuelTurn.Masquerade, 0.2f);
        Run(s, dt, 3f, () => q.Turn == DuelTurn.Masquerade && q.TurnT > 0.7f, () => health(1));
        DuelState at;
        var decoys = g.Enemies.Values.Where(d => d.Type == EnemyType.Decoy && d.Hp > 0f).ToList();
        bool placed = decoys.Count == 3 && decoys.All(d => { Enemy o; return g.MaskSlotOf(d, out at) == (int)d.Ang && cg.Enemies.TryGetValue(d.Id, out o) && cg.MaskSlotOf(o, out at) == (int)d.Ang && at != null; });
        var his2 = Find(s[1], EnemyType.Duelist);
        Check(placed && his2 != null && cg.MaskSlotOf(his2, out at) == q.RealSlot && g.MaskSlotOf(e, out at) == q.RealSlot, "a client knows which of the four places each decoy has, and his");
        before(DuelTurn.Crossing, 0.1f);
        Run(s, dt, 3f, () => q.Turn == DuelTurn.Crossing, () => health(1));
        Check(g.MaskSlotOf(e, out at) == -1, "out of the Masquerade nobody has a place");

        // Nothing to count down to in a turn without volleys.
        before(DuelTurn.Guard, 0.2f);
        Run(s, dt, 3f, () => q.Turn == DuelTurn.Guard && q.TurnT > 0.3f, () => health(0));
        var cq = theirs();
        Check(q.Turn == DuelTurn.Guard && q.ShotEvery == 0f && q.ShotIn == 0f, "nothing to count down to on his guard");
        Check(cq != null && cq.Step == q.Step && Math.Abs(cq.TurnLen - q.TurnLen) < 0.01f, "a client knows where in its round he is, and how long this turn is");

        // A shot on his guard is parried: counted, with the side it came from, on the client too.
        var shoot = typeof(Game).GetMethod("SpawnBullet", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        int parried = q.Parried;
        V2 front = V2.FromAngle(e.Facing);  // (his guard turns slowly: the client stands where he's already facing)
        Action stand = () => { health(0); e.TargetId = 2; g.Players[2].Pos = cg.Players[2].Pos = e.Pos + front * 260f; g.Players[1].Pos = e.Pos + front.Rotated(0.5f) * 200f; };  // (the host, nearer, is to his right)
        stand();
        shoot.Invoke(g, new object[] { Defs.TankShot, e.Pos + front * 90f, front * -600f, 0f, 1f, 40f, 1, false, 0f });
        Run(s, dt, 0.25f, null, stand);
        cq = theirs();
        Console.WriteLine("  duelist guard: {0} parried, {1:0.00} off his facing; the client {2}, {3:0.00}", q.Parried - parried, q.ParryAt, cq.Parried - parried, cq.ParryAt);
        Check(q.Parried == parried + 1 && q.ParryAt > 0.1f && cq.Parried == q.Parried && Math.Abs(cq.ParryAt - q.ParryAt) < 0.05f, "a shot his guard turns aside is a parry, on the side it came from, and a client knows it");

        before(DuelTurn.Guard, 1f);
        Check(Game.DuelTurnBeside(q, 1) == DuelTurn.Guard && Game.DuelTurnBeside(q, -1) == DuelTurn.Lunge, "the turns either side of a breather, round the phase's list");
    }
}
