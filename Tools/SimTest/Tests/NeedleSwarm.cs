using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The DPS Hemomancer's 1st weapon, the Needle Swarm (NeedleSwarm.cs).
static partial class Program
{
    /// The swarm comes out full and free; missing needles are siphoned for health (not under 15%); an enemy shot coming in through the
    /// ring breaks a needle and stops; held Fire sends the flock to the cursor (Murmuration), cutting everything in its way on each pass,
    /// and home again when let go; a thin swarm cuts for less; Alt's Iron Maiden holds the light ones, goes through everyone and back
    /// through, with a cooldown; the other screen sees the count, the flock and the cage; going down or putting the weapon away loses the swarm.
    static void NeedleSwarmTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Bleeder", Role.Dps, 0, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.NeedleSwarm && me.Weapon.Name == "Needle Swarm", "the Hemomancer DPS's 1st weapon is the Needle Swarm (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(600f, 450f);
        Func<V2, float, Enemy> Dummy = (at, hp) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            d.MaxHp = d.Hp = hp; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Action<float, V2, bool, bool> Step = (secs, cursor, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Speed = 0f; }
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = cursor, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput()); }
            }
        };
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        V2 away = from + new V2(0f, -300f);

        // full and free when it comes out
        Step(dt * 3f, away, false, false);
        Check(me.NsCount == Game.NsBase, "the swarm comes out full (" + me.NsCount + " of " + Game.NsBase + ")");

        // the siphon: missing needles cost health, never under 15%
        me.Hp = me.MaxHp; me.NsCount = 100;
        float hp0 = me.Hp;
        Step(1f, away, false, false);
        int got = me.NsCount - 100;
        float per = (hp0 - me.Hp) / Math.Max(1, got), want = me.MaxHp * Game.NsCost;
        Check(got >= 28 && got <= 34, "missing needles are siphoned back, about 32 a second (" + got + ")");
        Check(per > want * 0.7f && per < want * 1.1f, "each costs " + (Game.NsCost * 100f).ToString("0.##") + "% of max health (" + per.ToString("0.00") + " of " + want.ToString("0.00") + ")");
        me.Hp = me.MaxHp * 0.1f; me.NsCount = 100;
        Step(0.5f, away, false, false);
        Check(me.NsCount == 100, "no siphon under 15% health (" + me.NsCount + ")");
        me.Hp = me.MaxHp;
        Step(3f, away, false, false);

        // a shot coming in through the ring breaks a needle and stops
        me.Hp = me.MaxHp * 0.1f;  // (under the siphon's floor, so the broken needle isn't straight back)
        int before = me.NsCount;
        float hpShot = me.Hp;
        var shot = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(200f, 0f), new V2(-300f, 0f), 0f, 3f, 10f, 0, false, 0f });
        Step(0.9f, away, false, false);
        Check(!g.Bullets.ContainsKey(shot.Id) && me.NsCount == before - 1 && me.Hp >= hpShot - 0.01f, "an enemy shot stops on the ring and breaks a needle (" + before + " -> " + me.NsCount + ", health " + hpShot.ToString("0") + " -> " + me.Hp.ToString("0") + ")");
        Check(g.Effects.Any(e => e.Kind == FxKind.NeedleSwarm && e.Pos2.Y < 0.5f) || client.Game.Effects.Any(e => e.Kind == FxKind.NeedleSwarm), "the break is shown (FxKind.NeedleSwarm)");
        me.Hp = me.MaxHp;
        Step(3f, away, false, false);

        // Murmuration: held Fire sends the flock to the cursor and it cuts everything on each pass
        V2 spot = from + new V2(300f, 0f);
        var a = Dummy(spot, 1e6f);
        var b = Dummy(spot + new V2(45f, 0f), 1e6f);
        var c = Dummy(from + new V2(0f, 260f), 1e6f);
        Step(0.05f, spot, true, false);
        Check(me.FlockT > 0f && me.NsFlock.DistanceTo(from) < 120f && a.Hp == a.MaxHp, "holding Fire sends the flock out from you (" + me.NsFlock.DistanceTo(from).ToString("0") + " px)");
        Step(0.5f, spot, true, false);
        Check(me.NsFlock.DistanceTo(spot) < Game.FlockLong + 12f, "it's over the cursor within half a second (" + me.NsFlock.DistanceTo(spot).ToString("0") + " px off)");
        float aHp = a.Hp, bHp = b.Hp;
        int cuts = 0;
        float least = float.MaxValue;
        for (int f = 0; f < 2.1f / dt; f++)
        {
            float was = a.Hp;
            Step(dt, spot, true, false);
            if (was - a.Hp > 20f) { cuts++; least = Math.Min(least, was - a.Hp); }
        }
        Check(cuts >= 5 && cuts <= 7, "three laps cut an enemy under the cursor about six times (" + cuts + ")");
        Check(least >= me.Weapon.Damage * 0.99f && least < me.Weapon.Damage * 1.4f, "each pass for " + me.Weapon.Damage + " (" + least.ToString("0") + ")");
        Check(aHp - a.Hp > 150f && bHp - b.Hp > 100f, "and everything in its way, not only one enemy (" + (aHp - a.Hp).ToString("0") + ", " + (bHp - b.Hp).ToString("0") + ")");
        Check(c.Hp == c.MaxHp, "an enemy away from it isn't touched");
        Check(a.Bleeding || a.BleedStacks > 0, "the cuts make it bleed");
        var other = client.Game.Players[1];
        Check(Math.Abs(other.NsCount - me.NsCount) <= 3 && other.FlockT > 0f && other.NsFlock.DistanceTo(me.NsFlock) < 150f, "the other screen sees the swarm's count and the flock");
        float held = a.Hp;
        Step(0.5f, spot, false, false);
        Check(me.FlockT == 0f && other.FlockT == 0f, "let go and it comes home, on both screens");
        held = a.Hp;
        Step(0.5f, spot, false, false);
        Check(held - a.Hp < 30f, "and stops cutting (" + (held - a.Hp).ToString("0") + " of bleed)");
        Step(1.5f, from + new V2(0f, -900f), true, false);
        float far = me.FlockMid.DistanceTo(from);
        Check(Math.Abs(far - Game.FlockReach) < 3f, "it goes " + Game.FlockReach + " px out at most (" + far.ToString("0") + ")");
        Step(0.5f, away, false, false);
        g.Enemies.Clear();

        // the fifth bleed stack bursts it, and everyone round it takes a third (a pack bursts on each other)
        Enemy full = Dummy(spot, 1e6f), near = Dummy(spot + new V2(45f, 0f), 1e6f);
        full.BleedStacks = Game.BleedBurstAt - 1;
        typeof(Game).GetMethod("NeedleBleed", flags).Invoke(g, new object[] { me, full, 90f });
        float burst = full.MaxHp - full.Hp, splash = near.MaxHp - near.Hp;
        Check(burst > 350f && Math.Abs(splash - burst * Game.BleedBurstSplash) < 1f && full.BleedStacks == 0, "a full bleed bursts, for a third on those round it (" + burst.ToString("0") + ", " + splash.ToString("0") + ")");
        g.Enemies.Clear();

        // a thin swarm cuts for less
        var thin = Dummy(spot, 1e6f);
        float least2 = float.MaxValue;
        for (int f = 0; f < 1.2f / dt; f++)
        {
            float was = thin.Hp;
            me.Hp = me.MaxHp;
            me.NsCount = Game.NsBase / 4;
            Step(dt, spot, true, false);
            if (was - thin.Hp > 10f) least2 = Math.Min(least2, was - thin.Hp);
        }
        Check(least2 < least * 0.65f, "a quarter of a swarm cuts for half (" + least2.ToString("0") + ", a full one " + least.ToString("0") + ")");
        me.Hp = me.MaxHp;
        g.Enemies.Clear();
        Step(5f, away, false, false);

        // the Iron Maiden: holds whoever is light enough, then through them and back through
        var heavy = (Enemy)spawn.Invoke(g, new object[] { EnemyType.RiotCaptain, spot + new V2(0f, 40f), 0f, 0, false });
        heavy.MaxHp = heavy.Hp = 1e6f; heavy.Speed = 0f; heavy.SpawnT = 0f; heavy.T2 = 99f;  // (T2: no shield charge of its own meanwhile, RiotCaptain.cs)
        var light = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, spot + new V2(-70f, 0f), 0f, 0, false });
        light.MaxHp = light.Hp = 1e6f; light.SpawnT = 0f;
        var outside = Dummy(spot + new V2(0f, -Game.MaidenRadius - 70f), 1e6f);
        V2 heavyAt = heavy.Pos;
        Step(0.45f, spot, false, true);
        Check(me.MaidenT > 0f && me.MaidenCool > 9f && light.Hp == light.MaxHp, "Alt shuts a cage round the cursor, with a 10 s cooldown");
        Step(0.15f, spot, true, false);
        Check(light.StunT > 0f && heavy.StunT <= 0f && me.FlockT == 0f, "a light enemy in it is held, a heavy one isn't, and Fire waits");
        Step(0.5f, spot, false, false);
        float one = light.MaxHp - light.Hp, hOne = heavy.MaxHp - heavy.Hp;
        Check(one >= Game.MaidenDmg * 0.99f && one < Game.MaidenDmg * 1.5f && hOne >= Game.MaidenDmg * 0.99f, "the needles go through everyone in it for " + Game.MaidenDmg + " (" + one.ToString("0") + ", " + hOne.ToString("0") + ")");
        Check(light.AirT > 0f && heavy.AirT <= 0f, "holding the light one up");
        Step(0.5f, spot, false, false);
        float two = light.MaxHp - light.Hp - one;
        Check(two >= Game.MaidenDmg * 0.99f && heavy.MaxHp - heavy.Hp - hOne >= Game.MaidenDmg * 0.99f, "and back through for " + Game.MaidenDmg + " more (" + two.ToString("0") + ")");
        Check(heavy.Pos.DistanceTo(heavyAt) < 2f, "the heavy one never moved");
        Check(outside.Hp == outside.MaxHp, "nothing outside the cage is hurt");
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.NeedleSwarm && (int)e.Pos2.Y == Game.NsFxMaiden), "the other screen sees the cage");
        Step(1f, spot, false, false);
        float cool = me.MaidenCool;
        Step(0.3f, spot, false, true);
        Check(me.MaidenT == 0f && me.MaidenCool < cool, "Alt again during its cooldown does nothing");
        me.MaidenCool = 0f;
        Step(0.3f, spot, false, true);
        Check(me.MaidenT > 0f, "and comes back after it");

        // putting the weapon away, or going down, loses the swarm; it comes back full when taken out again
        var keep = me.Weapon;
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.Implosion);
        Step(dt * 2f, away, false, false);
        Check(me.NsCount == 0 && !me.NsReady && me.MaidenT == 0f, "putting the weapon away loses the swarm");
        me.Weapon = keep;
        Step(dt * 2f, away, false, false);
        Check(me.NsCount == Game.NsBase, "and it comes back full when taken out again");
        g.Enemies.Clear();
        host.Leave("");
    }
}
