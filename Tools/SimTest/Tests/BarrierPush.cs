using System.Linq;
using System;
using Arena;

// The Tank Soldier's Barrier: enemies inside are put out at its edge and held there while it stands, even as you walk into them.
static partial class Program
{
    static void BarrierPushTest(float dt)
    {
        barriersAllowed = true;
        var s = StartScripted(dt, 3, 0);
        Run(s, dt, 20, () => s[0].Game.Enemies.Values.Any(e => !e.Def.IsBoss && e.SpawnT <= 0f));
        var g = s[0].Game;
        var me = g.Players[1];
        g.Bot = false;
        foreach (var q in g.Players.Values) if (q != me) q.Pos = new V2(40f, 40f);
        V2 c = new V2(Game.Width / 2f, Game.Height / 2f);
        me.Pos = c;
        var foe = g.Enemies.Values.FirstOrDefault(e => !e.Def.IsBoss && e.SpawnT <= 0f);
        Check(foe != null, "there is an enemy to test with");
        foe.Pos = c + new V2(20f, 0f);
        float lim = me.BarrierRadius + foe.Radius - 2f;  // (less the step you take before the next tick)
        float worst = 9999f;
        V2 at = c;
        float t = 0f;
        bool pushSeen = false;
        Run(s, dt, 2f, null, () =>
        {
            me.BarrierT = Math.Max(me.BarrierT, 3f);
            me.BarrierHp = me.BarrierMax = 9999f;
            at += new V2(60f * dt, 0f);  // walking into it: it's pushed along
            me.Pos = at;
            t += dt;
            pushSeen |= s[1].Game.Effects.Any(fx => fx.Kind == FxKind.BarrierPush);
            if (t > 0.1f && foe.Hp > 0f)  // (after the first ticks: the callback runs before the step)
                worst = Math.Min(worst, foe.Pos.DistanceTo(me.Pos));
        });
        Check(worst >= lim, "enemies are held outside the Barrier (closest " + worst + ", edge " + lim + ")");
        Check(pushSeen, "an enemy bouncing off it shows the push on the client (FxKind.BarrierPush)");
        Check(foe.Hp <= 0f || foe.Pos.X > c.X + 60f, "walking into an enemy pushes it along (x " + (foe.Pos.X - c.X) + ")");
        // A heavy enemy isn't pushed.
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var big = (Enemy)spawn.Invoke(g, new object[] { HeavyFoe(), me.Pos + new V2(0f, 20f), 0f, 0, false });
        big.SpawnT = 0f; big.Speed = 0f; big.MaxHp = big.Hp = 1e5f;
        V2 bigAt = big.Pos;
        Run(s, dt, 0.5f, null, () => { me.BarrierT = Math.Max(me.BarrierT, 3f); me.Pos = at; });
        Check(big.Pos.DistanceTo(bigAt) < 5f, "heavy enemies aren't pushed out (moved " + big.Pos.DistanceTo(bigAt) + " px)");

        // ... but one coming into it is seen to: a ripple and a rock, once a touch
        big.Speed = 0f; big.Hp = 0f;
        var boss = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Warden, me.Pos + new V2(0f, 400f), 0f, 0, false });
        boss.SpawnT = 0f; boss.MaxHp = boss.Hp = 1e5f;
        float gone = 400f;  // how far it's held from you
        int ripples = 0, rocks = 0;
        var seen = new System.Collections.Generic.HashSet<Effect>();
        Action<float> bossAt = secs => Run(s, dt, secs, null, () =>
        {
            foreach (var e in g.Enemies.Values) if (e != boss) { e.Hp = 0f; e.Pos = me.Pos + new V2(0f, -500f); }
            me.BarrierT = Math.Max(me.BarrierT, 3f); me.BarrierHp = me.BarrierMax = 9999f; me.Pos = at; me.InvulnT = 1f;
            boss.Pos = me.Pos + new V2(0f, gone); boss.FireT = 99f; boss.Hp = 1e5f;
            foreach (var fx in s[1].Game.Effects)
                if ((fx.Kind == FxKind.BarrierPush || fx.Kind == FxKind.RockBack && (int)fx.Pos2.Y == boss.Id) && seen.Add(fx))
                    if (fx.Kind == FxKind.RockBack) rocks++; else ripples++;
        });
        bossAt(1f);
        ripples = rocks = 0;
        gone = me.BarrierRadius + boss.Radius - 6f;
        bossAt(1.5f);
        Check(ripples == 1 && rocks == 1 && boss.KnockLeft.IsZero, "a boss coming into it ripples it and rocks back, once, and isn't held off (" + ripples + ", " + rocks + ")");
        gone = 400f; bossAt(1f);
        gone = me.BarrierRadius; bossAt(0.5f);
        Check(ripples == 2 && rocks == 2, "gone and back, it does so again (" + ripples + ", " + rocks + ")");
        me.BarrierT = 0f;
        barriersAllowed = false;
        s[0].Leave(""); s[1].Leave("");
    }
}

// Payback (Docs/BarrierRework.md): the shots a Barrier stops heat it, and pressed again, out of time or shattered it goes off.
static partial class Program
{
    static void PaybackTest(float dt)
    {
        const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        barriersAllowed = true;
        var s = StartScripted(dt, 3, 0);
        Run(s, dt, 20, () => s[0].Game.Enemies.Values.Any(e => !e.Def.IsBoss && e.SpawnT <= 0f));
        var g = s[0].Game;
        var me = g.Players[1];
        foreach (var x in s) x.Game.Bot = false;
        g.Props.Clear(); g.Layout = LayoutId.Open; g.RoomsUp = false;
        V2 c = new V2(Game.Width / 2f, Game.Height / 2f);
        var spawnFoe = typeof(Game).GetMethod("SpawnEnemyAt", inst);
        var spawnShot = typeof(Game).GetMethod("SpawnBullet", inst);
        var ability = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
        g.Enemies.Clear();
        Func<EnemyType, V2, Enemy> foe = (type, at) =>
        {
            var e = (Enemy)spawnFoe.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Speed = 0f; e.MaxHp = e.Hp = 1e5f; e.Pos = at; e.FireT = 99f;
            return e;
        };
        var near = foe(EnemyType.Grunt, c + new V2(150f, 0f));
        var heavy = foe(HeavyFoe(), c + new V2(-190f, 0f));
        var far = foe(EnemyType.Grunt, c + new V2(0f, 330f));
        Action hold = () =>
        {
            foreach (var id in g.Enemies.Keys.ToList()) if (id != near.Id && id != heavy.Id && id != far.Id) g.Enemies.Remove(id);
            foreach (var q in g.Players.Values) if (q != me) { q.Pos = new V2(40f, 40f); q.InvulnT = 1f; }
            me.Hp = me.MaxHp; me.FireCd = 1f; near.FireT = heavy.FireT = far.FireT = 99f;
        };
        Action<float> go = t => Run(s, dt, t, null, hold);
        Action reset = () =>
        {
            g.Bullets.Clear(); g.Effects.Clear();
            me.Pos = c; me.BarrierT = 0f; me.Slots[0].Id = AbilityId.Barrier; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; me.Slots[1].Id = AbilityId.None;
            near.Pos = c + new V2(150f, 0f); heavy.Pos = c + new V2(-190f, 0f); far.Pos = c + new V2(0f, 330f);
            foreach (var e in new[] { near, heavy, far }) { e.Hp = e.MaxHp; e.KnockLeft = V2.Zero; }
        };
        Action press = () => ability.Invoke(g, new object[] { me.Id, 0, c, false });
        Action<int, float, bool> shots = (n, dmg, boss) =>
        {
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(i * 0.7f + 0.4f);
                spawnShot.Invoke(g, new object[] { Defs.SmallShot, me.Pos + d * (me.BarrierRadius + 30f), d * -400f, 0f, 3f, dmg, 0, boss, 0f });
            }
        };
        Func<Enemy, float> hurt = e => e.MaxHp - e.Hp;
        Func<Effect> blast = () => g.Effects.LastOrDefault(e => e.Kind == FxKind.BarrierBlast);
        float scale = g.EnemyDamageScale(Math.Max(1, g.Wave));

        reset(); press();
        Check(me.BarrierT > 3.9f && me.BarrierHeat == 0f && me.Slots[0].Charges == 0, "a cast puts it up cold");
        press();
        Check(me.BarrierT > 0f && blast() == null, "a double tap doesn't set it off");
        shots(10, 12f / scale, false);
        go(0.5f);
        Check(Math.Abs(me.BarrierHeat - 0.5f) < 0.02f && me.BarrierHp == me.BarrierMax, "ten ordinary shots heat it halfway and don't wear it down (heat " + me.BarrierHeat + ")");
        Check(Math.Abs(s[1].Game.Players[1].BarrierHeat - 0.5f) < 0.02f, "other screens see its heat");
        float d0 = near.Pos.DistanceTo(c), h0 = heavy.Pos.DistanceTo(c), want = Game.BarrierBlastDamage(me) * me.Stats.DmgMult, timer = me.Slots[0].Timer;
        me.Pos = c + new V2(20f, 0f);  // (on the move)
        press();
        Check(me.BarrierT == 0f && blast() != null && Math.Abs(blast().Pos2.Y - 0.5f) < 0.02f, "pressed again it goes off, with its heat");
        Check(!g.Effects.Any(e => e.Kind == FxKind.Callout && e.T < 0.3f), "going off is no cast: the body does nothing for it");
        Check(me.Slots[0].Timer == timer, "and it costs no cooldown");
        Check(Math.Abs(want - 100f * me.Stats.DmgMult) < 3f && Math.Abs(hurt(near) - want) < 1f && Math.Abs(hurt(heavy) - want) < 1f, "half hot it hits everyone in reach for 100 (" + hurt(near) + ", " + hurt(heavy) + ")");
        Check(hurt(far) == 0f, "nobody past its reach is hit");
        go(0.5f);
        Check(near.Pos.DistanceTo(c) > d0 + 60f, "it throws them back (" + (near.Pos.DistanceTo(c) - d0) + " px)");
        Check(Math.Abs(heavy.Pos.DistanceTo(c) - h0) < 5f, "heavies aren't moved");
        Check(s[1].Game.Effects.Any(e => e.Kind == FxKind.BarrierBlast && (int)e.Pos2.X == 1), "other screens see it go off");

        reset(); press(); go(4.3f);
        Check(me.BarrierT == 0f && Math.Abs(hurt(near) - 40f * me.Stats.DmgMult) < 1f, "out of time it goes off by itself, cold for 40 (" + hurt(near) + ")");

        reset(); press(); shots(40, 12f / scale, false);
        for (int i = 0; i < 24; i++) { me.Pos += new V2(4f, 0f); go(dt); }
        Check(me.BarrierHeat == 1f && !g.Bullets.Values.Any(b => b.Owner == 0 && b.Pos.DistanceTo(me.Pos) < me.BarrierRadius - 10f), "walking into the shots, none slip through it");

        reset(); press(); shots(40, 12f / scale, false); go(0.4f);
        Check(me.BarrierHeat == 1f && Math.Abs(Game.BarrierBlastDamage(me) - 160f) < 0.1f, "it tops out at 160");

        reset(); press(); shots(4, 100f, true); go(0.4f);
        Check(me.BarrierT == 0f && blast() != null && Math.Abs(hurt(near) - 160f * me.Stats.DmgMult) < 1f, "a boss's shots shatter it, and that sets it off (" + hurt(near) + ")");
        barriersAllowed = false;
        s[0].Leave(""); s[1].Leave("");
    }
}
