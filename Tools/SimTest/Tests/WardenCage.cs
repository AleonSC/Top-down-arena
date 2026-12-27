using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The Warden's cage drop (Core/WardenCage.cs): shadows that follow and then stand still, one of a pair always left free, the one under it hurt and held in
// on their own game, the bars worn by a teammate's shots, blasts and the prisoner's casts, opening by itself, an empty one going back up; every
// cage open again by the next cross; bots walking out from under it and freeing each other. And his baton charge baited into a wall (Warden.cs).
static partial class Program
{
    static void WardenCageTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var s = StartScripted(dt, 5, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f; });
        Run(s, dt, 0.2f);
        var w = Find(s[0], EnemyType.Warden); var ws = w.Warden;
        var me = g.Players[1]; var friend = g.Players[2];
        V2 mine = new V2(200f, 800f), theirs = new V2(1200f, 700f);
        Action quiet = () => { foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss) e.Hp = 0f; foreach (var b in g.Bullets.Values) if (Defs.IsEnemyShot(b.Kind)) b.Life = 0f; w.Hp = w.MaxHp * 0.5f; };
        Func<WardenState> seen = () => cg.Enemies.ContainsKey(w.Id) ? cg.Enemies[w.Id].Warden : null;
        ws.Stage = WardenStage.Lockdown; ws.Step = 4; ws.Turn = WardenTurn.Cage; ws.TurnT = 0f; ws.TurnLen = 99f; ws.GatesSent = 0; ws.TransT = 0f; ws.LightMode = WardenLight.Off; ws.Gates.Clear();

        // The first shadow: one of the two at a time; it follows, then stands still; whoever has walked off is safe, and it goes back up.
        Run(s, dt, 4f, () => ws.Cages.Count > 0, () => { quiet(); me.Pos = mine; cg.Players[2].Pos = theirs; });
        var c = ws.Cages.FirstOrDefault();
        Check(c != null && ws.Cages.Count == 1, "a pair: one shadow at a time, so one of them is always free");
        if (c == null) return;
        Action<V2> follow = d => { if (c.Target == 1) me.Pos += d; else cg.Players[2].Pos += d; };
        float walked = 0f;
        Run(s, dt, 2f, () => c.T >= Game.CageWarn - Game.CageLock - 0.02f, () => { quiet(); if (walked < 60f) { follow(new V2(0f, -2f)); walked += 2f; } });
        V2 under = g.Players[c.Target].Pos, stood = c.Pos;
        ws.GatesSent = 99;
        float hurt0 = g.Players[c.Target].Run.DamageTaken; bool clientShadow = seen() != null && seen().Cages.Count == 1; float moved = 0f;
        Run(s, dt, 0.7f, () => c.T >= Game.CageWarn + 0.05f, () => { quiet(); follow(new V2(-185f * dt, 0f)); if (c.T < Game.CageWarn) moved = Math.Max(moved, c.Pos.DistanceTo(stood)); });
        Console.WriteLine("  cage: shadow {0:0} px from its target as it stops, then moved {1:0} px; the slowest class walks out: prisoner {2}, hurt {3:0}", stood.DistanceTo(under), moved, c.Prisoner, g.Players[1].Run.DamageTaken + g.Players[2].Run.DamageTaken - hurt0);
        Check(clientShadow && stood.DistanceTo(under) < 25f && moved < 12f, "the shadow follows its target (everyone sees it), then stands still");
        Check(Game.CageDown(c) && c.Prisoner == 0, "walking off once it stands still, at the slowest class's speed, gets you out from under it");
        Run(s, dt, 2f, () => ws.Cages.Count == 0, quiet);
        Check(ws.Cages.Count == 0, "a cage that catches nobody goes back up");

        // Caught: hurt, and held in on your own game, however you walk; not someone it can't hurt.
        Func<int, V2, WardenCage> drop = (who, at) => { var n = new WardenCage { Pos = at, Target = who, T = Game.CageWarn - 0.1f }; ws.Cages.Add(n); return n; };
        Action stay = () => { quiet(); me.Pos = mine; };
        Run(s, dt, 0.4f, null, () => { stay(); cg.Players[2].Pos = theirs; });
        friend.InvulnT = 1f;
        c = drop(2, theirs);
        Run(s, dt, 0.3f, null, () => { stay(); cg.Players[2].Pos = theirs; });
        Check(c.Prisoner == 0, "dodging as it lands (can't be hurt): it doesn't catch you");
        Run(s, dt, 2f, () => ws.Cages.Count == 0, stay);
        // The grace after a hit isn't a way out: it keeps your health safe only; a real dodge (sent by the client) in that grace still is one.
        foreach (bool dodge in new[] { false, true })
        {
            friend.InvulnT = friend.HitGraceT = 0.45f; hurt0 = friend.Run.DamageTaken;
            c = drop(2, theirs);
            if (dodge) cg.FixedStep(dt, new PlayerInput { Dodge = true, AimAt = mine });
            Run(s, dt, 0.3f, null, () => { stay(); cg.Players[2].Pos = theirs; });
            Check(c.Prisoner == (dodge ? 0 : 2) && friend.Run.DamageTaken == hurt0, dodge ? "dodging in that grace gets you out" : "just hit by his bursts: caught all the same, but not hurt again");
            c.Left = 0f;
            Run(s, dt, 3f, () => ws.Cages.Count == 0, stay);
        }
        friend.InvulnT = friend.HitGraceT = 0f; hurt0 = friend.Run.DamageTaken;
        c = drop(2, theirs);
        Run(s, dt, 0.3f, null, stay);
        float far = 0f;
        Run(s, dt, 1.2f, null, () => { stay(); cg.Players[2].Pos += new V2(5f, 2f); far = Math.Max(far, friend.Pos.DistanceTo(c.Pos)); });
        Console.WriteLine("  cage: caught {0} for {1:0}, pushing at the bars got {2:0} px out (radius {3:0}); client's cages {4}, prisoner {5}", c.Prisoner, friend.Run.DamageTaken - hurt0, far, Game.CageR, seen().Cages.Count, seen().Cages.Count > 0 ? seen().Cages[0].Prisoner : -1);
        Check(c.Prisoner == 2 && friend.Run.DamageTaken > hurt0 && seen().Cages.Count == 1 && seen().Cages[0].Prisoner == 2, "under it as it lands: hurt and locked in (everyone sees it)");
        Check(far > 10f && far < Game.CageR, "the bars hold the prisoner in on their own game");

        // Out sooner: a teammate's shot, a blast, a cast inside; the prisoner's own shots go out between the bars.
        var spawn = typeof(Game).GetMethod("SpawnBullet", flags);
        Func<int, V2, V2, float> shoot = (owner, from, vel) =>
        {
            c.Left = 3f;
            spawn.Invoke(g, new object[] { Defs.DpsShot, from, vel, 0f, 0.4f, 10f, owner, false, 0f });
            Run(s, dt, 0.25f, null, stay);
            return 3f - 0.25f - c.Left;
        };
        float byShot = shoot(1, c.Pos + new V2(-110f, 0f), new V2(600f, 0f)), byOwn = shoot(2, c.Pos, new V2(600f, 0f));
        c.Left = 3f;
        typeof(Game).GetMethod("GateLockBlast", flags).Invoke(g, new object[] { c.Pos + new V2(90f, 0f), 60f, 1 });
        float byBlast = 3f - c.Left;
        foreach (var sl in friend.Slots) if (sl.Id != AbilityId.None) { sl.Charges = sl.MaxCharges; sl.Timer = 0f; }
        c.Left = 3f;
        typeof(Game).GetMethod("HostAbility", flags, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null).Invoke(g, new object[] { 2, 0, friend.Pos, false });
        float byCast = 3f - c.Left;
        Console.WriteLine("  cage: off its clock: a teammate's shot {0:0.00} s, a blast {1:0.00}, a cast inside {2:0.00}, the prisoner's own shot {3:0.00}", byShot, byBlast, byCast, byOwn);
        Check(Math.Abs(byShot - Game.CageHitCut) < 0.06f && Math.Abs(byBlast - Game.CageHitCut) < 0.01f && Math.Abs(byCast - Game.CageSkillCut) < 0.01f && Math.Abs(byOwn) < 0.06f,
            "a teammate's shot or a blast on the bars, and an ability cast inside, take time off; the prisoner's own shots go out between them");

        // He turns on the one who's still free, and gives the cage room.
        ws.Cages.Clear(); friend.InvulnT = 0f; w.TargetId = 2; w.RetargetT = 0.5f;
        cg.Players[2].Pos = friend.Pos = w.Pos + new V2(90f, 0f);
        Run(s, dt, 0.3f, null, stay);
        friend.InvulnT = 0f;
        c = drop(2, friend.Pos);
        Run(s, dt, 0.2f, null, stay);
        int turnedTo = w.TargetId; float near0 = w.Pos.DistanceTo(c.Pos);
        Run(s, dt, 2.5f, null, stay);
        Console.WriteLine("  cage: player {0} in it, he turns on {1} and backs off from {2:0} to {3:0} px", c.Prisoner, turnedTo, near0, w.Pos.DistanceTo(c.Pos));
        Check(c.Prisoner == 2 && turnedTo == 1 && w.TargetId == 1 && w.Pos.DistanceTo(c.Pos) > 160f, "he turns on whoever is still free, and keeps off the cage so its bars can be shot");

        // It opens by itself after CageHold.
        ws.Cages.Clear();
        friend.InvulnT = 0f; friend.Pos = theirs;
        Run(s, dt, 0.3f, null, () => { stay(); cg.Players[2].Pos = theirs; });
        friend.InvulnT = 0f;
        c = drop(2, theirs);
        float held = 0f;
        Run(s, dt, 7f, () => held > 0f && c.Prisoner == 0, () => { stay(); if (c.Prisoner == 2) held += dt; });
        Check(Math.Abs(held - Game.CageHold) < 0.1f, "left alone it opens by itself after " + Game.CageHold + " s (" + held.ToString("0.00") + ")");

        // Played through, dodged and not: three drops a turn, never both of them shut in, all open again by the next cross.
        foreach (bool dodged in new[] { true, false })
        {
            ws.Cages.Clear(); ws.Gates.Clear();
            ws.Step = 3; ws.Turn = WardenTurn.Rest; ws.TurnT = 0f; ws.TurnLen = 0.2f;
            var all = new HashSet<WardenCage>(); int most = 0; bool overlap = false, crossed = false;
            Run(s, dt, 14f, () => ws.Turn == WardenTurn.Cross && ws.TurnT > 0.6f, () =>
            {
                quiet(); me.InvulnT = friend.InvulnT = dodged ? 1f : 0f;
                foreach (var q in ws.Cages) all.Add(q);
                most = Math.Max(most, ws.Cages.Count(q => q.Prisoner != 0 || !Game.CageDown(q)));
                if (ws.Turn == WardenTurn.Cross) { crossed = true; overlap |= ws.Cages.Any(q => q.Prisoner != 0); }
            });
            Console.WriteLine("  cage: {0}: {1} in a turn, at most {2} on the two at once, still shut as the cross starts {3}", dodged ? "dodged" : "standing still", all.Count, most, overlap);
            Check(crossed && !overlap && most == 1 && (dodged ? all.Count == Game.CageDrops : all.Count >= 1), (dodged ? "three cages a turn" : "standing under them, never both of a pair shut in") + ", every one open again by the next cross");
        }

        // Alone (the other one down): they're for you, and it still opens.
        ws.Cages.Clear(); friend.Downed = true;
        ws.Step = 3; ws.Turn = WardenTurn.Rest; ws.TurnT = 0f; ws.TurnLen = 0.2f;
        bool alone = false;
        Run(s, dt, 11f, () => alone && ws.Cages.Count == 0, () => { quiet(); friend.Downed = true; friend.Hp = 0f; friend.Pos = theirs; me.InvulnT = 0f; alone |= ws.Cages.Any(q => q.Prisoner == 1); });
        Console.WriteLine("  cage: alone: caught {0}, cages left {1}, turn {2} at {3:0.0} s, his health {4:0} of {5:0}, down {6}, state {7}", alone, ws.Cages.Count, ws.Turn, ws.TurnT, me.Hp, me.MaxHp, me.Downed, g.State);
        Check(alone && ws.Cages.Count == 0, "the last one standing gets caged too, and it opens");
        s[0].Leave(""); s[1].Leave("");

        WallCrash(dt);
        CageBots(dt);
    }

    /// His baton charge baited into a wall: he stops there, dazed for WardenCrashTime, seen by everyone; one that runs its course doesn't daze him.
    static void WallCrash(float dt)
    {
        var s = StartScripted(dt, 5, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f; });
        Run(s, dt, 0.2f);
        var w = Find(s[0], EnemyType.Warden); var ws = w.Warden;
        foreach (bool wall in new[] { true, false })
        {
            ws.Stage = WardenStage.Riot; ws.Step = 2; ws.Turn = WardenTurn.Charge; ws.TurnT = 0f; ws.TurnLen = 2.1f; ws.TransT = ws.StunT = 0f; ws.LightMode = WardenLight.Off;
            ws.CallT = 0f; ws.Aux = 0f; ws.ChargeLeft = 620f; w.Pos = new V2(wall ? 1300f : 300f, 450f);
            float dazed = 0f, move = 0f; bool client = false; V2 last = w.Pos; int shots = 0; var had = new HashSet<int>();
            Run(s, dt, 4.5f, () => ws.Turn != WardenTurn.Charge, () =>
            {
                foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss) e.Hp = 0f;
                w.Hp = w.MaxHp * 0.2f; g.Players[1].Pos = new V2(1550f, 450f); cg.Players[2].Pos = new V2(1550f, 100f);
                if (ws.StunT > 0f)
                {
                    if (dazed > 0f) move = Math.Max(move, w.Pos.DistanceTo(last));
                    dazed += dt;
                    if (dazed > 0.1f) shots += g.Bullets.Values.Count(b => b.Source == EnemyType.Warden && !had.Contains(b.Id));
                }
                foreach (int id in g.Bullets.Keys) had.Add(id);
                last = w.Pos;
                client |= cg.Enemies.ContainsKey(w.Id) && cg.Enemies[w.Id].Warden.StunT > 0f;
            });
            Console.WriteLine("  baton charge {0}: dazed {1:0.00} s at x {2:0}, client saw it {3}, moved {4:0.0} px and fired {5} while dazed; on to {6}", wall ? "into a wall" : "in the open", dazed, w.Pos.X, client, move, shots, ws.Turn);
            if (wall)
                Check(Math.Abs(dazed - Game.WardenCrashTime) < 0.06f && client && move < 2f && shots == 0 && ws.Turn == WardenTurn.Rest, "baited into a wall, his baton charge dazes him for 1.5 s (everyone sees it), then his round goes on");
            else
                Check(dazed == 0f && !client, "a charge that runs its course doesn't");
        }

        // Already low enough for his last stand as he hits it: that starts at once, instead of after the daze.
        ws.Stage = WardenStage.Riot; ws.Step = 2; ws.Turn = WardenTurn.Charge; ws.TurnT = 0f; ws.TurnLen = 2.1f; ws.TransT = ws.StunT = 0f;
        ws.Aux = 0f; ws.ChargeLeft = 620f; w.Pos = new V2(1300f, 450f);
        float hitAt = -1f, waited = 0f;
        Run(s, dt, 4f, () => ws.TransT > 0f, () =>
        {
            foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss) e.Hp = 0f;
            w.Hp = w.MaxHp * 0.09f; g.Players[1].Pos = new V2(1550f, 450f); cg.Players[2].Pos = new V2(1550f, 100f);
            if (ws.StunT > 0f && hitAt < 0f) hitAt = w.Pos.X;
            if (hitAt >= 0f) waited += dt;
        });
        Console.WriteLine("  baton charge into a wall below 10%: hit it at x {0:0}, his last stand began {1:0.00} s later", hitAt, waited);
        Check(ws.TransT > 0f && ws.TransTo == WardenStage.LastStand && hitAt > 1400f && waited < 0.1f, "low enough for his last stand, it starts as he hits the wall, the charge finished first");
        s[0].Leave(""); s[1].Leave("");
    }

    /// Bots: how many cages catch them, and that a bot frees its teammate sooner than the cage would.
    static void CageBots(float dt)
    {
        foreach (var level in new[] { BotSkill.Casual, BotSkill.Good, BotSkill.Expert })
        {
            var s = StartScripted(dt, 5, 0);
            var g = s[0].Game; var cg = s[1].Game;
            g.Bot = cg.Bot = true; g.BotLevel = cg.BotLevel = level;
            Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f; });
            Run(s, dt, 0.2f);
            var w = Find(s[0], EnemyType.Warden); var ws = w.Warden;
            ws.Stage = WardenStage.Lockdown; ws.Turn = WardenTurn.Rest; ws.TransT = 0f; ws.LightMode = WardenLight.Off; ws.Gates.Clear();
            var all = new HashSet<WardenCage>(); var caught = new Dictionary<WardenCage, float>();
            for (int turn = 0; turn < 5; turn++)
            {
                ws.Step = 3; ws.Turn = WardenTurn.Rest; ws.TurnT = 0f; ws.TurnLen = 0.1f;
                Run(s, dt, 11f, null, () =>
                {
                    foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss) e.Hp = 0f;
                    w.Hp = w.MaxHp * 0.5f;
                    foreach (var p in g.Players.Values) if (!p.Downed) p.Hp = p.MaxHp;
                    foreach (var q in ws.Cages) { all.Add(q); if (q.Prisoner != 0) caught[q] = (caught.ContainsKey(q) ? caught[q] : 0f) + dt; }
                });
            }
            float mean = caught.Count > 0 ? caught.Values.Average() : 0f;
            Console.WriteLine("  {0} bots: {1} cages, caught by {2}, held {3:0.0} s on average", level, all.Count, caught.Count, mean);
            Check(all.Count >= 12 && caught.Count <= all.Count * (level == BotSkill.Casual ? 0.8f : 0.5f), level + " bots walk out from under most of the cages");
            Check(caught.Count == 0 || mean < Game.CageHold * 0.8f, level + " bots get each other out sooner than the cage would");
            s[0].Leave(""); s[1].Leave("");
        }
    }
}
