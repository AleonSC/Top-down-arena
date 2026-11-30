using System;
using System.Linq;
using Arena;

// The Fireball, Waterball and Earthball as charge weapons, and their Swirl (Core/BallCharge.cs).
static partial class Program
{
    /// A tap throws a small ball, a full charge a big one (and a teammate's game draws it the same size); clicking fast
    /// spams taps BallRecover apart; a full Fireball bursts where it ends; the Swirl goes once round you, hits each enemy
    /// once, eats enemy shots and leaves a Ring of Fire (a client sees it swirl too); the Waterball's shoves, the
    /// Earthball's stuns; the cooldown holds.
    static void BallChargeTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
        var spawnBullet = typeof(Game).GetMethod("SpawnBullet", flags);
        foreach (var id in new[] { WeaponId.Fireball, WeaponId.Waterball, WeaponId.Earthball })
            Check(Defs.WeaponOf(id).Charge && Defs.WeaponOf(id).BotAlt != null && Defs.WeaponOf(id).Desc.Contains("Alternative Fire"), id + " charges, has a Swirl and a bot rule for it");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Solo", Role.Dps, 0, 0, Kit.Elementalist);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var g = host.Game;
        WaitForGame(host, client, dt);
        g.Bot = client.Game.Bot = false;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true);
        foreach (var q in g.Players.Values) q.DevGod = true;
        Check(me.Weapon.Id == WeaponId.Fireball, "picking 0 plays the Fireball");
        V2 from = new V2(500f, 450f);
        Func<EnemyType, V2, Enemy> dummy = (type, at) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.Speed = 0f; e.FireT = 99f; return e; };
        Action<float, Func<int, PlayerInput>> run = (secs, input) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                me.Pos = from;
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                host.Poll(); g.FixedStep(dt, input(f));
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput());
            }
        };
        Func<int, PlayerInput> idle = f => new PlayerInput { AimAt = from + new V2(600f, 0f) };

        // A tap and a full charge (the host fires them as the shooter's release says).
        g.Enemies.Clear(); g.Bullets.Clear();
        me.BowShotDraw = Game.BowMinDraw;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var tap = g.Bullets.Values.First(b => b.Owner == 1);
        me.BowShotDraw = 5f;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var full = g.Bullets.Values.First(b => b.Owner == 1 && b != tap);
        Console.WriteLine("  tap: radius {0:0.0}, {1:0} dmg, {2:0} px/s; full: radius {3:0.0}, {4:0} dmg, {5:0} px/s, burn {6:0.0} vs {7:0.0}/s",
            tap.Radius, tap.Dmg, tap.Vel.Length, full.Radius, full.Dmg, full.Vel.Length, full.Ignite, tap.Ignite);
        Check(tap.Charge == 0f && full.Charge == 1f && full.Radius > tap.Radius * 3f, "a full ball is over three times the size of a tap");
        Check(Math.Abs(full.Dmg / tap.Dmg - Game.BallFullDmg) < 0.01f && full.Vel.Length < tap.Vel.Length && full.Ignite > tap.Ignite * 3f,
            "and hits 7.5 times as hard, flies slower and burns hotter");
        run(0.1f, idle);
        Bullet ct, cf;
        client.Game.Bullets.TryGetValue(tap.Id, out ct);
        client.Game.Bullets.TryGetValue(full.Id, out cf);
        Check(ct != null && cf != null && Math.Abs(ct.Radius - tap.Radius) < 0.1f && Math.Abs(cf.Radius - full.Radius) < 0.1f && cf.Charge > 0.99f,
            "a teammate's game draws each ball its own size (" + (cf == null ? -1f : cf.Radius) + ")");

        // Clicking fast spams taps, BallRecover apart; holding past full and letting go throws one full ball.
        g.Bullets.Clear();
        int before = 0, shots = 0;
        var seen = new System.Collections.Generic.HashSet<int>();
        run(1.2f, f =>
        {
            foreach (var b in g.Bullets.Values) if (b.Owner == 1 && seen.Add(b.Id)) { shots++; if (b.Charge > 0f) before++; }
            return new PlayerInput { AimAt = from + new V2(600f, 0f), Fire = f % 6 < 3 };  // 10 clicks a second
        });
        Console.WriteLine("  10 clicks a second for 1.2 s: {0} balls ({1} charged)", shots, before);
        Check(shots >= 5 && shots <= 7 && before == 0, "clicking fast throws a tap every 0.2 s, no faster, all small");
        g.Bullets.Clear(); seen.Clear();
        run(0.3f, idle);
        run(1.6f, f => new PlayerInput { AimAt = from + new V2(600f, 0f), Fire = true });
        Check(me.DrawT > 1.4f && g.Bullets.Values.All(b => b.Owner != 1), "holding grows the ball in your hand, nothing thrown yet");
        run(0.1f, idle);
        var held = g.Bullets.Values.Where(b => b.Owner == 1).ToList();
        Check(held.Count == 1 && held[0].Charge > 0.99f, "letting go throws one full ball");

        // A full Fireball bursts where it burns out: an enemy beside the end of its path is hit and burning.
        g.Enemies.Clear(); g.Bullets.Clear();
        me.BowShotDraw = 5f;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var fb = g.Bullets.Values.First(b => b.Owner == 1);
        V2 end = fb.Pos + fb.Vel * fb.Life;
        var nearEnd = dummy(EnemyType.Grunt, end + new V2(0f, 65f));
        run(fb.Life + 0.2f, f => { nearEnd.Pos = end + new V2(0f, 65f); return idle(f); });
        Console.WriteLine("  burst at the end: {0:0} dmg, burning {1}", nearEnd.MaxHp - nearEnd.Hp, nearEnd.BurnT > 0f);
        Check(nearEnd.Hp < nearEnd.MaxHp && nearEnd.BurnT > 0f, "a full Fireball bursts where it ends, hurting and burning what's beside it");
        Check(g.Effects.Any(e => e.Kind == FxKind.BallBurst) || client.Game.Effects.Any(e => e.Kind == FxKind.BallBurst), "the burst is shown");

        // The Swirl: once round you, each enemy hit once, enemy shots eaten, a Ring of Fire left behind.
        g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear();
        var ring = Enumerable.Range(0, 6).Select(i => from + V2.FromAngle(i * MathX.Tau / 6f + 0.3f) * Game.SwirlR).ToArray();
        var ds = ring.Select(at => dummy(EnemyType.Grunt, at)).ToArray();
        var shot = (Bullet)spawnBullet.Invoke(g, new object[] { (byte)10, from + V2.FromAngle(2.5f) * Game.SwirlR, V2.Zero, 0f, 5f, 5f, 0, false, 0f });
        me.Aim = 0f;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BallSwirl, new V2(0.5f, 0f) });
        var sw = g.Bullets.Values.FirstOrDefault(b => b.Owner == 1 && b.Swirl);
        Check(sw != null && Math.Abs(sw.Charge - 0.5f) < 0.01f, "Alt swirls the ball you were holding, at its charge");
        float hit = sw != null ? sw.Dmg : 0f;
        bool clientSwirls = false, round = true;
        run(Game.SwirlT + 0.1f, f =>
        {
            for (int k = 0; k < ds.Length; k++) ds[k].Pos = ring[k];
            Bullet cs;
            if (sw != null && client.Game.Bullets.TryGetValue(sw.Id, out cs))
            {
                clientSwirls |= cs.Swirl;
                round &= Math.Abs(cs.Pos.DistanceTo(client.Game.Players[1].Pos) - Game.SwirlR) < 12f;
            }
            return idle(f);
        });
        Console.WriteLine("  swirl: hits {0}; shot eaten {1}; ring {2}", string.Join(" / ", ds.Select(e => (e.MaxHp - e.Hp).ToString("0"))), !g.Bullets.ContainsKey(shot.Id), g.Zones.Values.Any(z => z.Kind == ZoneKind.RingOfFire));
        Check(ds.All(e => e.MaxHp - e.Hp >= hit - 1f && e.MaxHp - e.Hp < hit * 1.5f), "it hits every enemy round you once (and sets it burning)");
        Check(!g.Bullets.ContainsKey(shot.Id), "it eats the enemy shot in its way");
        Check(g.Bullets.Values.All(b => !b.Swirl), "it's gone after one loop");
        Check(g.Zones.Values.Any(z => z.Kind == ZoneKind.RingOfFire), "the Fireball's Swirl leaves a Ring of Fire");
        Check(clientSwirls && round, "a teammate's game shows it going round you");
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BallSwirl, new V2(0f, 0f) });
        Check(g.Bullets.Values.All(b => !b.Swirl), "the Swirl is on cooldown");
        var walker = dummy(EnemyType.Grunt, from + new V2(Game.SwirlR, 0f));
        run(0.3f, f => { walker.Pos = from + new V2(Game.SwirlR, 0f); return idle(f); });
        Check(walker.BurnT > 0f, "an enemy on the ring catches fire");

        // The Waterball's Swirl shoves out; the Earthball's stuns.
        foreach (var id in new[] { WeaponId.Waterball, WeaponId.Earthball })
        {
            me.Weapon = Defs.WeaponOf(id);
            me.SwirlReadyAt = 0f;
            g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear();
            V2 spot = from + new V2(Game.SwirlR, 0f);
            var e = dummy(EnemyType.Grunt, spot);
            dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BallSwirl, new V2(0f, 0f) });
            float stun = 0f;
            run(0.2f, f => { stun = Math.Max(stun, e.StunT); return idle(f); });
            float moved = e.Pos.DistanceTo(spot);
            Console.WriteLine("  {0} swirl: moved {1:0} px, stun {2:0.00} s, wet {3:0.0} s", id, moved, stun, e.WetT);
            if (id == WeaponId.Waterball)
                Check(moved > 40f && e.WetT > 0f, "the Waterball's Swirl shoves enemies out and soaks them");
            else
                Check(stun > 0.3f && e.Hp < e.MaxHp, "the Earthball's Swirl stuns what it hits");
        }
        client.Leave("");
        host.Leave("");
    }
}
