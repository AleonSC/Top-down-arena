using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The Warden's iron ball (Core/WardenBall.cs): called down on everyone as each phase starts, a dodge as the shackle snaps, the slow walk on each
// player's own game, the ball hauled along on its chain, shot apart by anyone (no kill), gone with the phase, a downed player and the Warden; bots free themselves.
static partial class Program
{
    static void WardenBallTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var s = StartScripted(dt, 5, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f; });
        var w = Find(s[0], EnemyType.Warden); var ws = w.Warden;
        Check(ws == null || !ws.BallsCalled, "no ball during his entrance");
        Run(s, dt, 0.1f); w = Find(s[0], EnemyType.Warden); ws = w.Warden;
        var me = g.Players[1]; var friend = g.Players[2];
        V2 mine = new V2(300f, 700f), theirs = new V2(1200f, 700f);
        float hold = 1f;
        Action quiet = () =>
        {
            foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss && e.Type != EnemyType.IronBall) e.Hp = 0f;
            foreach (var b in g.Bullets.Values) if (Defs.IsEnemyShot(b.Kind)) b.Life = 0f;
            w.Hp = w.MaxHp * hold; me.Hp = me.MaxHp; friend.Hp = friend.MaxHp;
        };
        Func<int, Enemy> ball = who => g.Enemies.Values.FirstOrDefault(e => e.Type == EnemyType.IronBall && e.LinkId == who);
        Func<int> balls = () => g.Enemies.Values.Count(e => e.Type == EnemyType.IronBall);
        Action place = () => { quiet(); me.Pos = mine; cg.Players[2].Pos = theirs; };

        // The first phase opens with it.
        Check(ws.CallT > 0f && ws.TurnT == 0f && balls() == 2, "the fight opens with a ball for each player, before his first turn");
        Check(g.IsSpawning(ball(1)) && Game.IsPlanted(EnemyType.IronBall) && !Game.IsTrap(EnemyType.IronBall) && Game.IsHidden(ball(1)), "in the air nothing can hit it; it holds no wave open, and has its own look");
        Run(s, dt, 0.9f, null, place);
        var cb = cg.Enemies.Values.FirstOrDefault(e => e.Type == EnemyType.IronBall && e.LinkId == 2);
        Check(cb != null && cb.Pos.DistanceTo(theirs) < 130f && cg.TheWarden().Warden.CallT > 0f, "the client sees its ball, beside it, and him calling them");
        float shotsIn = 0f;
        Run(s, dt, 0.5f, null, () => { place(); if (ws.CallT <= 0f) shotsIn = ws.TurnT; });
        Check(shotsIn > 0f && ws.Turn == WardenTurn.Rings, "then straight into his first turn");

        // The snap: a dodge as it closes escapes it; standing there doesn't, and hurts nobody.
        float hurt = me.Run.DamageTaken + friend.Run.DamageTaken;
        Run(s, dt, 0.8f, () => ball(1) == null || ball(1).Phase >= Game.BallOn, () => { place(); friend.InvulnT = 0.2f; });
        Check(ball(1) != null && ball(1).Phase == Game.BallOn && ball(2) != null && ball(2).Phase == Game.BallMissed, "it snaps onto a player who stands there; one dodging as it snaps gets away");
        Run(s, dt, 1f, null, place);
        Check(ball(2) == null && ball(1) != null && me.Run.DamageTaken + friend.Run.DamageTaken == hurt, "the one that missed goes; no ball hurts anyone");

        // The weight: slowed on your own game, the ball rolls after you and never holds you back.
        var move = new PlayerInput { Move = new V2(1f, 0f), AimAt = new V2(1500f, 700f) };
        Func<Player, float> walk = p => { V2 from = p.Pos; for (int i = 0; i < 60; i++) { quiet(); g.FixedStep(dt, p == me ? move : default(PlayerInput)); cg.FixedStep(dt, p == me ? default(PlayerInput) : move); } return p.Pos.DistanceTo(from); };
        me.Pos = mine; Run(s, dt, 0.2f, null, quiet);
        V2 ballAt = ball(1).Pos;
        float slowed = walk(me), apart = ball(1).Pos.DistanceTo(me.Pos), moved = ball(1).Pos.DistanceTo(ballAt);
        g.Enemies.Remove(ball(1).Id); me.Pos = mine; Run(s, dt, 0.1f, null, quiet);
        float free = walk(me);
        Console.WriteLine("  ball: walked {0:0} px in 1 s with it, {1:0} without; it's {2:0} px behind", slowed, free, apart);
        Check(Math.Abs(slowed / free - Game.IronSlow) < 0.04f, "shackled, you walk at IronSlow of your speed");
        Check(apart > Game.IronReach * 0.8f && apart < Game.IronReach * 1.35f && moved > 40f, "the ball is hauled along on the end of its chain");

        // Shot apart by a teammate, on the client's own slow walk; no kill for it.
        var call = typeof(Game).GetMethod("CallIronBalls", flags);
        Action again = () => { call.Invoke(g, new object[] { w, ws }); Run(s, dt, Game.IronSnap + 0.2f, null, place); };
        again();
        Check(cg.IronBallOf(cg.Players[2]) != null && g.IronBallOf(friend) == ball(2), "called again: both shackled, the client knows its own");
        float before = cg.Players[2].Pos.X; walk(friend); float cSlow = Math.Abs(cg.Players[2].Pos.X - before);
        int kills = me.Run.Kills + friend.Run.Kills;
        Func<Enemy, int, int> shoot = (e, by) =>
        {
            int ticks = 0; var m = typeof(Game).GetMethod("SpawnBullet", flags);
            for (; ticks < 600 && g.Enemies.ContainsKey(e.Id); ticks++)
            {
                if (ticks % 6 == 0)
                    m.Invoke(g, new object[] { Defs.DpsShot, e.Pos + new V2(0f, -60f), new V2(0f, 600f), 0f, 0.4f, 10f, by, false, 0f });
                quiet(); Step(s[0], dt); Step(s[1], dt);
            }
            return ticks;
        };
        var other = ball(2); float hp = other.MaxHp; int took = shoot(other, 1);
        Run(s, dt, 0.2f, null, quiet);
        before = cg.Players[2].Pos.X; walk(friend); float cFree = Math.Abs(cg.Players[2].Pos.X - before);
        Console.WriteLine("  ball: {0:0} health at wave 5, shot apart in {1:0.0} s at 100 a second; the client walked {2:0} with it, {3:0} free", hp, took * dt, cSlow, cFree);
        Check(took < 600 && ball(1) != null && cg.IronBallOf(cg.Players[2]) == null && cFree > cSlow * 1.4f, "a teammate's shots break it: that player is free, the other still shackled");
        Check(me.Run.Kills + friend.Run.Kills == kills, "it isn't a kill");
        Check(hp > 50f && hp < 200f, "its health suits a second or two of fire");

        // Left behind (a portal), it's put down beside you; downed, or in a Holding Cell, you're let go.
        me.Pos = mine + new V2(900f, 0f); Run(s, dt, 0.1f, null, quiet);
        Check(ball(1) != null && ball(1).Pos.DistanceTo(me.Pos) < Game.IronReach * 1.5f, "left far behind, it's beside you again");
        me.Downed = true; Run(s, dt, 0.1f, null, quiet);
        Check(ball(1) == null, "a downed player is let go"); me.Downed = false; me.Hp = me.MaxHp;

        // Every phase opens with it, after the change clears the last ones.
        foreach (var stage in new[] { WardenStage.Lockdown, WardenStage.Riot, WardenStage.LastStand })
        {
            again();
            hold = stage == WardenStage.Lockdown ? 0.6f : stage == WardenStage.Riot ? 0.25f : 0.05f;
            Run(s, dt, 1f, () => ws.TransT > 0f, place);
            bool cleared = ws.TransT > 0f && balls() == 0;
            Run(s, dt, Game.WardenTransTime + 1f, () => ws.Stage == stage && balls() > 0, place);
            Check(cleared && ws.Stage == stage && balls() == 2 && ws.CallT > 0f, stage + " clears the last balls and opens with new ones");
            Run(s, dt, Game.IronSnap + 0.1f, null, place);
            Check(g.IronBallOf(me) != null && g.IronBallOf(friend) != null, stage + ": both shackled");
            Run(s, dt, 3f, null, place);
            Check(balls() == 2, stage + ": once a phase, and they stay until shot");
        }
        ws.Armor = 0f; w.Hp = 0f; Run(s, dt, 0.2f);
        Check(balls() == 0, "his death lets everyone go");

        // Bots shoot themselves free.
        s = StartScripted(dt, 5, 0); g = s[0].Game; cg = s[1].Game; g.Bot = cg.Bot = false;
        Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f && b.Warden != null && b.Warden.BallsCalled; });
        w = Find(s[0], EnemyType.Warden); ws = w.Warden; me = g.Players[1]; friend = g.Players[2]; hold = 1f;
        Run(s, dt, Game.IronSnap + 0.2f, null, place);
        bool on = g.IronBallOf(me) != null && g.IronBallOf(friend) != null;
        g.Bot = cg.Bot = true; float clock = 0f;
        Run(s, dt, 12f, () => balls() == 0, () => { quiet(); clock += dt; });
        Console.WriteLine("  ball: two bots free after {0:0.0} s", clock);
        Check(on && balls() == 0, "shackled bots shoot their balls apart");
    }
}
