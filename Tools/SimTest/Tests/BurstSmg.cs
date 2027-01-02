using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Burst SMG (Assets/Scripts/Core/Weapons/Soldier/BurstSmg.cs, MagDump.cs): Stitch's three bursts, and Mag Dump.
static partial class Program
{
    static void BurstSmgTest(float dt)
    {
        StitchTest(dt);
        MagDumpTest(dt);
        MagLocalTest(dt);
    }

    /// Out of the way, at rest: nothing held in place, no orbs or shots, the string from its start.
    static void SmgClear(AltRig r, V2 aim)
    {
        AltPlay(r, 1.2f, false, aim);
        foreach (var e in r.G.Enemies.Values) e.Hp = 0f;
        r.Keep.Clear(); r.Free.Clear(); r.At.Clear();
        AltPlay(r, 0.6f, false, aim);
        r.G.Orbs.Clear(); r.G.Bullets.Clear(); r.Me.MagCd = 0f;
    }

    static Enemy SmgFoe(AltRig r, EnemyType kind, V2 at, float hp)
    {
        var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", NonPub).Invoke(r.G, new object[] { kind, at, 0f, 0, false });
        e.Hp = e.MaxHp = hp; e.SpawnT = 0f; e.FireT = 99f;
        r.Free.Add(e);
        return e;
    }

    static int SmgOrbs(AltRig r) => r.G.Orbs.Values.Count(o => !o.Tiny);

    static void StitchTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Soldier, 3);
        var me = r.Me;
        V2 aim = new V2(700f, 450f);
        Check(me.Weapon.Id == WeaponId.BurstSmg, "the Healer Soldier's fourth weapon is the Burst SMG");
        SmgClear(r, aim);

        // the shape of a string: when each round goes, fired into nothing
        Func<float, float, List<float>> fire = (secs, hold) =>
        {
            var at = new List<float>();
            for (int f = 0; f * dt < secs; f++)
            {
                AltPlay(r, dt, f * dt < hold, aim);
                for (int i = 0; i < r.NewShots; i++) at.Add(f * dt);
            }
            return at;
        };
        var one = fire(3.6f, 3.6f);
        Func<List<float>, List<int>> bursts = l =>
        {
            var n = new List<int> { 1 };
            for (int i = 1; i < l.Count; i++)
                if (l[i] - l[i - 1] > 0.15f) n.Add(1); else n[n.Count - 1]++;
            return n;
        };
        var b = bursts(one);
        Console.WriteLine("  stitch: bursts of " + string.Join(", ", b) + "; the second string starts at " + one[18].ToString("0.00") + " s");
        Check(b.Count >= 6 && b[0] == 5 && b[1] == 5 && b[2] == 8 && b[3] == 5 && b[4] == 5 && b[5] == 8, "held, it fires bursts of 5, 5 and 8, over and over");
        Check(one[18] > 1.75f && one[18] < 2.1f, "a string takes about 1.9 s");
        AltPlay(r, 1.5f, false, aim);
        Check(fire(1f, 0.02f).Count == 5, "one tap fires the whole first burst");
        Check(me.SmgBurst == 1 && r.Client.Game.Players[1].SmgBurst == 1 && r.Client.Game.Players[1].SmgSeq == me.SmgSeq, "your friend sees which burst it was");
        AltPlay(r, 1f, false, aim);
        fire(0.6f, 0.02f);
        Check(me.SmgBurst == 1, "a pause starts the string over");

        // damage, the lift and the orb
        SmgClear(r, aim);
        var light = SmgFoe(r, EnemyType.Grunt, new V2(560f, 450f), 1e5f);
        bool early = false, up = false;
        float from = 0f;
        for (int f = 0; f < 96; f++)
        {
            AltPlay(r, dt, f < 66, light.Pos);
            if (me.SmgBurst < 3) { early |= light.AirT > 0f; from = light.Pos.X; }
            else up |= light.AirT > 0f;
            if (me.SmgBurst < 3) light.Pos = new V2(560f, 450f);
        }
        float dealt = 1e5f - light.Hp;
        Console.WriteLine("  stitch: a string deals " + dealt.ToString("0.0") + ", orbs " + SmgOrbs(r) + ", moved " + (light.Pos.X - from).ToString("0"));
        Check(!early && up, "only the third burst lifts who it hits");
        Check(SmgOrbs(r) == 1, "a string pops one health orb out of them (" + SmgOrbs(r) + ")");
        Check(light.Pos.X > from + 20f, "the last round shoves them back");
        Check(Math.Abs(dealt - (5 * 7f + 5 * 8f + 9f + 7 * 9f * Game.LaunchMult)) < 1f, "its rounds hit for 7, then 8, then 9 (more once they're in the air, as any hit)");

        SmgClear(r, aim);
        var big = SmgFoe(r, EnemyType.Thunderhead, new V2(560f, 450f), 1e5f);
        float air = 0f;
        for (int f = 0; f < 96; f++) { AltPlay(r, dt, f < 66, big.Pos); air = Math.Max(air, big.AirT); }
        Check(air == 0f && SmgOrbs(r) == 1, "a heavy stays down, and still drops the orb");

        SmgClear(r, aim);
        var weak = SmgFoe(r, EnemyType.Grunt, new V2(560f, 450f), 95f);
        for (int f = 0; f < 84; f++) AltPlay(r, dt, f < 66, weak.Pos);
        Check(SmgOrbs(r) == 1, "one the third burst kills before its last round drops it too");

        // extra projectiles, and what cuts a string short
        SmgClear(r, aim);
        me.Stats.ExtraShots = 1;
        Check(fire(1f, 0.02f).Count == 10, "an extra projectile: one more round a shot");
        me.Stats.ExtraShots = 0;
        SmgClear(r, aim);
        AltPlay(r, 0.5f, true, aim);
        me.StunT = 0.3f;
        AltPlay(r, 0.7f, true, aim);
        Check(me.SmgBurst < 3, "a stun cuts the string short: it starts over");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void MagDumpTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Soldier, 3);
        var me = r.Me;
        V2 aim = new V2(700f, 450f);
        SmgClear(r, aim);

        // a light one, with somebody behind it
        var foe = SmgFoe(r, EnemyType.Grunt, new V2(470f, 450f), 1e5f);
        var behind = SmgFoe(r, EnemyType.Grunt, new V2(560f, 450f), 1e5f);
        behind.FrozenT = 3f;
        AltPress(r, WeaponAlt.MagDump, aim);
        AltPlay(r, 0.5f, true, aim);
        Check(me.MagGrab == foe.Id && r.Client.Game.Players[1].MagGrab == foe.Id, "Mag Dump grabs the nearest ahead, and your friend sees it");
        Check(foe.AirT > 0f && foe.StunT > 0f && Math.Abs(foe.Pos.DistanceTo(me.Pos) - Game.MagHoldOut - foe.Radius) < 3f, "held at arm's length, off the floor and harmless");
        AltPlay(r, 0.4f, true, aim);
        float mag = 1e5f - foe.Hp;
        Check(Math.Abs(mag - Game.MagRounds * Game.MagDamage * Game.LaunchMult) < 0.5f, "the whole magazine goes in (" + mag.ToString("0.0") + ")");
        Check(r.G.Bullets.Values.Count(x => x.Owner == 1) == 0, "it can't fire meanwhile");
        float was = behind.Hp;
        AltPlay(r, 0.6f, false, aim);
        Console.WriteLine("  mag dump: " + (1e5f - foe.Hp).ToString("0.0") + " to who's held, " + (was - behind.Hp).ToString("0.0") + " to the one behind, thrown " + (foe.Pos.X - 470f).ToString("0") + " px, orbs " + SmgOrbs(r));
        Check(1e5f - foe.Hp - mag >= Game.MagBoot - 0.5f && foe.Pos.X > 560f, "the boot hurts them and sends them off");
        Check(was - behind.Hp >= Game.MagBowl - 0.5f, "they bowl over whoever is behind");
        Check(SmgOrbs(r) == Game.MagOrbs, "three health orbs (" + SmgOrbs(r) + ")");
        Check(me.MagT == 0f || me.MagT > Game.MagBootAt, "it's over");
        AltPlay(r, 0.5f, false, aim);
        AltPress(r, WeaponAlt.MagDump, aim);
        AltPlay(r, dt, false, aim);
        Check(me.MagT == 0f && me.MagCd > 4f, "not again before its cooldown is up");

        // a weak one hangs on till the boot, and dies of it
        SmgClear(r, aim);
        foe = SmgFoe(r, EnemyType.Grunt, new V2(470f, 450f), 20f);
        AltPress(r, WeaponAlt.MagDump, aim);
        AltPlay(r, 0.85f, false, aim);
        Check(foe.Hp > 0f && me.MagGrab == foe.Id, "one that would die is held up till the boot");
        AltPlay(r, 1.2f, false, aim);
        Check(foe.Hp <= 0f && SmgOrbs(r) >= Game.MagOrbs, "and is dead when it lands");

        // a heavy
        SmgClear(r, aim);
        var big = SmgFoe(r, EnemyType.Thunderhead, new V2(490f, 450f), 1e5f);
        AltPress(r, WeaponAlt.MagDump, aim);
        float air = 0f;
        for (int f = 0; f < 80; f++) { AltPlay(r, dt, false, aim); air = Math.Max(air, big.AirT); }
        Check(air == 0f && 1e5f - big.Hp >= Game.MagRounds * Game.MagDamage + Game.MagBoot - 0.5f && SmgOrbs(r) == Game.MagOrbs, "a heavy stays put, takes it all and drops the orbs (" + (1e5f - big.Hp).ToString("0.0") + ")");

        // nobody there
        SmgClear(r, aim);
        AltPress(r, WeaponAlt.MagDump, aim);
        int rounds = 0;
        for (int f = 0; f < 72; f++) { AltPlay(r, dt, false, aim); rounds += r.NewShots; }
        Check(rounds == Game.MagRounds, "with nobody there the magazine goes ahead of you (" + rounds + ")");
        Check(me.MagT == 0f && me.MagCd < Game.MagMissCd && SmgOrbs(r) == 0, "and the cooldown is short");

        // cut short: a stun, another weapon
        SmgClear(r, aim);
        foe = SmgFoe(r, EnemyType.Grunt, new V2(470f, 450f), 1e5f);
        AltPress(r, WeaponAlt.MagDump, aim);
        AltPlay(r, 0.5f, false, aim);
        me.StunT = 0.4f;
        AltPlay(r, 0.6f, false, aim);
        Check(me.MagT == 0f && me.MagGrab == 0 && foe.AirT <= 0f && SmgOrbs(r) == 0, "a stun makes you let go");
        SmgClear(r, aim);
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Soldier, 1);
        AltPress(r, WeaponAlt.MagDump, aim);
        Check(me.MagT == 0f, "it does nothing with another weapon");
        r.Host.Leave(""); r.Client.Leave("");
    }

    /// Your own game: one press one Mag Dump, the lunge, Stitch's steps.
    static void MagLocalTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Soldier, 3);
        var g = r.G; var me = r.Me;
        V2 aim = new V2(900f, 450f);
        SmgClear(r, aim);
        var local = typeof(Game).GetMethod("LocalMagDump", NonPub);
        Func<bool, bool> press = p => (bool)local.Invoke(g, new object[] { me, aim, p, dt });
        me.MagCd = 1f;
        Check(!press(true), "your key does nothing while it cools down");
        me.MagCd = 0f;
        bool a = press(true);
        float t0 = g.MagNow;
        press(true);
        Check(a && t0 == 0f && g.MagNow > 0f, "your key: one press, one Mag Dump");
        for (int f = 0; f < 120; f++) press(false);
        Check(g.MagNow < 0f, "and it's over by itself");

        // walk-free play: nothing holds you in place
        Func<float, bool, V2, float> go = (secs, fire, move) =>
        {
            float x0 = me.Pos.X;
            for (int f = 0; f * dt < secs; f++)
            {
                foreach (var e in g.Enemies.Values) if (!r.Free.Contains(e)) e.Hp = 0f;
                r.Host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = fire, Move = move, AimAt = me.Pos + new V2(300f, 0f) }); g.Update(dt);
                r.Client.Poll(); r.Client.Game.FixedStep(dt, new PlayerInput { AimAt = r.FriendPos }); r.Client.Game.Update(dt);
            }
            return me.Pos.X - x0;
        };
        go(1.5f, false, V2.Zero);
        me.Pos = r.MePos;
        float stepped = go(1.3f, true, V2.Zero);
        go(1.5f, false, V2.Zero);
        me.Pos = r.MePos;
        float strafed = go(1.3f, true, new V2(0f, 1f));
        go(1.5f, false, V2.Zero);
        Console.WriteLine("  stitch: steps in " + stepped.ToString("0.0") + " px standing, " + strafed.ToString("0.0") + " px while strafing");
        Check(stepped > 25f && stepped < 34f, "standing still, you step in 30 px over a string");
        Check(Math.Abs(strafed) < 4f, "moving, you don't");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
