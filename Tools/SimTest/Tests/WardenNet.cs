using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The net the Warden throws at whoever his searchlight caught (Core/WardenNet.cs): it comes down on its shadow, seen by both games; the slowest class
// walks out if it's quick, not if it's late; running straight on doesn't get you out, turning does; so does a dodge as it lands, the grace after a hit
// doesn't; no stun pins you under it; everyone under it is taken; bots walk out.
static partial class Program
{
    static void WardenNetTest(float dt)
    {
        const float Slowest = 185f;  // (the Tank's walk, Defs.cs)
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var s = StartScripted(dt, 5, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f; });
        Run(s, dt, 0.2f);
        var w = Find(s[0], EnemyType.Warden); var ws = w.Warden;
        var me = g.Players[1]; var friend = g.Players[2];
        var throwNet = typeof(Game).GetMethod("ThrowNet", flags);
        V2 open = new V2(800f, 640f), away = new V2(200f, 800f);
        Func<WardenState> seen = () => cg.Enemies.ContainsKey(w.Id) ? cg.Enemies[w.Id].Warden : null;
        Action quiet = () =>
        {
            foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss) e.Hp = 0f;
            foreach (var b in g.Bullets.Values) if (Defs.IsEnemyShot(b.Kind)) b.Life = 0f;
            w.Hp = w.MaxHp; w.TargetId = 1; w.RetargetT = 99f;
        };
        // The light on, nobody in it, both of them where they belong (`run`: walking right already, so the throw leads them).
        Action<bool> ready = run =>
        {
            foreach (var c in g.HoldingCells) c.Left = 0f;
            Run(s, dt, 3f, () => g.HoldingCells.Count == 0 && g.CellOf(me) == null, quiet);
            ws.Turn = WardenTurn.Light; ws.TurnT = 0f; ws.TurnLen = 99f; ws.TransT = 0f; ws.Net = null; ws.LightMode = WardenLight.Off; ws.Gates.Clear(); ws.Cages.Clear();
            me.InvulnT = me.HitGraceT = me.StunT = 0f;
            float x = run ? -0.6f * Slowest : 0f;
            Run(s, dt, 0.6f, null, () => { quiet(); if (run) x += Slowest * dt; me.Pos = open + new V2(x, 0f); cg.Players[2].Pos = away; ws.LightMode = WardenLight.Off; });
        };
        // Throws it at the host, who walks as `walk` says (from the seconds since the throw) until it's down; true if it caught them.
        Func<bool, Func<float, V2>, bool> thrown = (run, walk) =>
        {
            ready(run);
            throwNet.Invoke(g, new object[] { w, ws, me });
            var n = ws.Net;
            V2 at = me.Pos;
            Run(s, dt, 2f, () => Game.NetDown(n), () => { quiet(); at += walk(n.T) * (Slowest * dt); if (!Game.NetDown(n)) me.Pos = at; });
            return n.Holds(1);
        };
        V2 right = new V2(1f, 0f), up = new V2(0f, -1f), still = V2.Zero;

        // Standing still: its shadow lies round you, on the client's screen too, and it takes you to a cell.
        ready(false);
        throwNet.Invoke(g, new object[] { w, ws, me });
        var net = ws.Net;
        V2 shadow = net.At; bool clientSaw = false; float drift = 0f;
        Run(s, dt, 2f, () => Game.NetDown(net), () => { quiet(); me.Pos = open; drift = Math.Max(drift, net.At.DistanceTo(shadow)); clientSaw |= seen() != null && seen().Net != null && seen().Net.At.DistanceTo(shadow) < 1f && !Game.NetDown(seen().Net); });
        bool held = net.Holds(1), clientHeld = false;
        V2 stuck = me.Pos;
        Run(s, dt, 0.4f, null, () => { quiet(); clientHeld |= seen() != null && seen().Net != null && seen().Net.Holds(1); });
        Run(s, dt, 2f, () => g.CellOf(me) != null, quiet);
        Console.WriteLine("  net: standing still: shadow {0:0} px off them, moved {1:0}, seen by the client {2}/{3}, held {4}, in a cell {5}", shadow.DistanceTo(open), drift, clientSaw, clientHeld, held, g.CellOf(me) != null);
        Check(shadow.DistanceTo(open) < 10f && drift == 0f && clientSaw, "the net's shadow lies on the floor from the throw on, in one spot, on everyone's screen");
        Check(held && clientHeld && g.CellOf(me) != null && g.CellOf(friend) == null, "standing in it as the net lands: held, then in a Holding Cell, and only the one under it");

        // Walking out from a standstill: in time or too late, at the slowest class's speed.
        bool quick = thrown(false, t => t > 0.25f ? right : still);
        ws.LightMode = ws.Net == null ? ws.LightMode : WardenLight.Net;
        float lay = 0f;
        Run(s, dt, 2f, () => ws.Net == null, () => { quiet(); lay += dt; });
        bool jailed = g.CellOf(me) != null, lightBack = ws.LightMode == WardenLight.Follow || ws.LightMode == WardenLight.Lock;
        bool late = thrown(false, t => t > 0.42f ? right : still);
        Console.WriteLine("  net: the slowest class from a standstill: off after 0.25 s caught {0} (it lay there {1:0.00} s, light back {2}), after 0.42 s caught {3}", quick, lay, lightBack, late);
        Check(!quick && !jailed && lightBack && Math.Abs(lay - Game.NetLie) < 0.1f, "off within a quarter second, the slowest class just walks out: nobody jailed, and the searchlight comes back on");
        Check(late, "too late, and it still lands on you");

        // On the run: it's thrown where you're heading.
        bool straight = thrown(true, t => right), turned = thrown(true, t => t < 0.25f ? right : up), back = thrown(true, t => t < 0.4f ? right : right * -1f);
        Console.WriteLine("  net: on the run: straight on caught {0}, turning off to the side {1}, turning back {2}", straight, turned, back);
        Check(straight && !turned && !back, "thrown ahead of a runner: straight on doesn't get you out, turning does");

        // A dodge as it lands gets you out; just having been hit doesn't. No stun while it's in the air, and the throw shakes yours off.
        Func<float, float, bool> landing = (invuln, grace) => { bool c = false; ready(false); throwNet.Invoke(g, new object[] { w, ws, me }); var n = ws.Net; Run(s, dt, 2f, () => Game.NetDown(n), () => { quiet(); me.Pos = open; me.InvulnT = invuln; me.HitGraceT = grace; }); c = n.Holds(1); return c; };
        bool dodged = landing(0.3f, 0f), graced = landing(0.3f, 0.45f);
        Check(!dodged && graced, "a dodge as it lands gets you out from under it, the grace after a hit doesn't");
        ready(false);
        me.StunT = 1f;
        throwNet.Invoke(g, new object[] { w, ws, me });
        bool shaken = me.StunT == 0f;
        typeof(Game).GetMethod("SpawnBullet", flags).Invoke(g, new object[] { Defs.StunShot, open + new V2(-40f, 0f), new V2(600f, 0f), 0f, 1f, 1f, 0, true, 0f });
        float stunned = 0f, dealt = me.Run.DamageTaken;
        Run(s, dt, 0.4f, null, () => { foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss) e.Hp = 0f; me.Pos = open; stunned = Math.Max(stunned, me.StunT); });
        Console.WriteLine("  net: the throw shook off a stun {0}; a stun shot under it: {1:0.0} damage, stunned {2:0.00} s", shaken, me.Run.DamageTaken - dealt, stunned);
        Check(shaken && stunned == 0f && me.Run.DamageTaken > dealt, "no stun pins you under it (the shot still hurts)");

        // Two under it: both taken.
        ready(false);
        throwNet.Invoke(g, new object[] { w, ws, me });
        net = ws.Net;
        Run(s, dt, 2f, () => Game.NetDown(net), () => { quiet(); me.Pos = open; cg.Players[2].Pos = open + new V2(60f, 0f); });
        int both = net.Caught.Count;
        Run(s, dt, 2f, () => g.HoldingCells.Count >= 2, quiet);
        Check(both == 2 && g.CellOf(me) != null && g.CellOf(friend) != null, "everyone under it is taken, not only the one it was thrown at (" + both + ")");
        s[0].Leave(""); s[1].Leave("");

        NetBots(dt);
    }

    /// Bots get out of its shadow: the better, the more often.
    static void NetBots(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        foreach (var level in new[] { BotSkill.Casual, BotSkill.Good, BotSkill.Expert })
        {
            var s = StartScripted(dt, 5, 0);
            var g = s[0].Game; var cg = s[1].Game;
            g.Bot = cg.Bot = true; g.BotLevel = cg.BotLevel = level;
            Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f; });
            Run(s, dt, 0.2f);
            var w = Find(s[0], EnemyType.Warden); var ws = w.Warden;
            int thrown = 0, caught = 0;
            for (int k = 0; k < 16; k++)
            {
                var at = g.Players[1 + k % 2];
                WardenNet n = null;
                Run(s, dt, 2.2f, () => n != null && Game.NetDown(n), () =>
                {
                    foreach (var e in g.Enemies.Values) if (!e.Def.IsBoss) e.Hp = 0f;
                    w.Hp = w.MaxHp;
                    foreach (var p in g.Players.Values) if (!p.Downed) p.Hp = p.MaxHp;
                    ws.Turn = WardenTurn.Light; ws.TurnT = 0f; ws.TurnLen = 99f; ws.TransT = 0f;
                    if (n == null) { ws.LightMode = WardenLight.Off; ws.Net = null; ws.LightT += dt; if (ws.LightT > 1f) { ws.LightT = 0f; typeof(Game).GetMethod("ThrowNet", flags).Invoke(g, new object[] { w, ws, at }); n = ws.Net; } }
                });
                if (n == null) continue;
                thrown++;
                if (n.Holds(at.Id)) caught++;
                n.Caught.Clear();
                ws.Net = null;
            }
            Console.WriteLine("  {0} bots: {1} nets, caught by {2}", level, thrown, caught);
            Check(thrown == 16 && caught <= (level == BotSkill.Casual ? 11 : 6), level + " bots get out from under " + (level == BotSkill.Casual ? "some" : "most") + " of his nets");
            s[0].Leave(""); s[1].Leave("");
        }
    }
}
