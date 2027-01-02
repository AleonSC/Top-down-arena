using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Spirit Fan (Assets/Scripts/Core/Weapons/Ninja/SpiritFan.cs, GreatFan.cs): Updraft's draw, lift and downburst, the parry, the Great Fan.
static partial class Program
{
    static Enemy FanFoe(AltRig r, EnemyType type, V2 at)
    {
        var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", NonPub).Invoke(r.G, new object[] { type, at, 0f, 0, false });
        e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.Speed = 0f; e.FireT = 99f;
        if (type == EnemyType.Gatekeeper)
            e.T2 = 99f;  // (none of its own attacks: one is a charge)
        r.Free.Add(e);
        return e;
    }

    static void SpiritFanTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Ninja, 1);
        var me = r.Me;
        var g = r.G;
        var friend = g.Players[2];
        Check(me.Weapon.Id == WeaponId.SpiritFan, "the Healer Ninja's second weapon is the Spirit Fan");
        V2 from = r.MePos, aim = from + new V2(140f, 0f);
        r.FriendPos = aim + new V2(-40f, 80f);
        Func<Enemy, float> lost = e => e.MaxHp - e.Hp;
        float unit = me.Weapon.Damage * me.Stats.DmgMult;
        Func<float, float, bool> about = (x, want) => x > want * 0.95f && x < want * 1.45f;  // (crits; 25% more in the air)
        AltPlay(r, 0.5f, false, aim);

        // One press: the draw, and nothing after it.
        var pack = new[] { new V2(110f, -44f), new V2(170f, 6f), new V2(126f, 44f), new V2(212f, -34f) }.Select(o => FanFoe(r, EnemyType.Grunt, from + o)).ToList();
        var side = FanFoe(r, EnemyType.Grunt, from + new V2(60f, 160f));
        var heavy = FanFoe(r, EnemyType.Gatekeeper, from + new V2(215f, 40f));
        V2 heavy0 = heavy.Pos, side0 = side.Pos;
        friend.Hp = friend.MaxHp * 0.3f;
        AltPlay(r, dt0, true, aim);
        AltPlay(r, 0.08f, false, aim);
        Check(ClientSees(r, FxKind.FanStep) && pack.All(e => lost(e) == 0f), "a press starts the draw, and your friend sees the swing");
        AltPlay(r, 0.4f, false, aim);
        float widest = pack.Max(e => e.Pos.DistanceTo(aim));
        Console.WriteLine("  draw: {0} damage, the pack within {1:0} px of its middle", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), widest);
        Check(pack.All(e => about(lost(e), unit)), "the draw hits everyone in the cone for 18");
        Check(widest < 32f, "and hauls them into one clump (within " + widest.ToString("0") + " px)");
        Check(lost(side) == 0f && side.Pos.DistanceTo(side0) < 3f, "an enemy outside the cone is left alone");
        Check(lost(heavy) > 0f && heavy.Pos.DistanceTo(heavy0) < 3f, "a heavy is hit but stays where it is");
        AltPlay(r, 0.3f, false, aim);
        Check(me.Fan.Step == Game.FanLift && pack.All(e => about(lost(e), unit)), "one press is one swing");

        // The lift, its press kept, and the downburst.
        foreach (var e in g.Enemies.Values) e.Hp = e.MaxHp;
        AltPlay(r, dt0, true, aim);
        AltPlay(r, 0.25f, false, aim);
        Console.WriteLine("  lift: {0} damage, {1} of {2} in the air", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), pack.Count(Game.Airborne), pack.Count);
        Check(pack.All(e => about(lost(e), unit * 22f / 18f)) && pack.All(Game.Airborne) && !Game.Airborne(heavy), "the lift hits the clump for 22 and throws it up, but not the heavy");
        float hurt0 = friend.Hp;
        AltPlay(r, dt0, true, aim);  // (pressed early: kept)
        AltPlay(r, 0.35f, false, aim);
        var up = pack.Select(lost).ToList();
        AltPlay(r, 0.4f, false, aim);
        float burst = lost(pack[0]) - up[0], healed = friend.Hp - hurt0;
        AltPlay(r, 0.4f, false, aim);
        float thrown = pack.Min(e => e.Pos.DistanceTo(aim));
        Console.WriteLine("  downburst: {0:0} damage, the friend healed {1:0.0}, the pack {2:0} px or more from its middle", burst, healed, thrown);
        Check(burst > unit * 60f / 18f * 0.95f && burst < unit * 60f / 18f * 2f, "a press during the lift is kept: the downburst, 60 (and 25% more in the air)");
        Check(pack.All(e => !Game.Airborne(e)) && thrown > 35f, "it slams them down and throws them apart");
        Check(healed >= 13f && healed < 30f, "and heals an ally in it for 14");

        // Every chain lifts them again.
        AltPlay(r, 1.2f, false, aim);
        Check(me.Fan.Step == Game.FanDraw, "left alone for a second, the chain starts over");
        int lifts = 0;
        bool was = false;
        for (int f = 0; f < 60 * 4; f++)
        {
            AltPlay(r, dt0, true, aim);
            bool now = pack.Count(Game.Airborne) >= 3;
            lifts += now && !was ? 1 : 0;
            was = now;
        }
        Check(lifts >= 2, "Fire held runs the chain, and it lifts them every time round (" + lifts + " in 4 s)");

        // A parry drops a swing before it lands; the chain keeps its place.
        AltPlay(r, 2.5f, false, aim);
        foreach (var e in g.Enemies.Values) e.Hp = e.MaxHp;
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.05f, false, aim);
        typeof(Game).GetMethod("ResetFanSwing", NonPub).Invoke(g, new object[] { me });
        AltPlay(r, 0.5f, false, aim);
        Check(pack.All(e => lost(e) == 0f) && me.Fan.Step == Game.FanDraw && me.Fan.Swing < 0, "a parry drops the swing and keeps the chain's place");

        // Held on one enemy that can't be moved: about what the other Healers' weapons do.
        foreach (var e in pack) { r.Free.Remove(e); }
        r.Free.Remove(side); r.Free.Remove(heavy);
        var still = AltDummy(r, aim);
        AltPlay(r, 2f, false, aim);
        still.Hp = still.MaxHp;
        AltPlay(r, 10f, true, aim);
        Console.WriteLine("  held on one enemy: {0:0} damage a second", lost(still) / 10f);
        Check(lost(still) / 10f > 46f && lost(still) / 10f < 76f, "held on one enemy it does about 57 a second");

        // Put away mid-swing: nothing lands.
        AltPlay(r, 1.5f, false, aim); still.Hp = still.MaxHp;
        AltPlay(r, 0.05f, true, aim);
        me.Weapon = Defs.WeaponOf(WeaponId.Ofuda);
        AltPlay(r, 0.5f, false, aim);
        Check(lost(still) == 0f && !me.Fan.Busy, "put away, its swing is gone");
        r.Host.Leave(""); r.Client.Leave("");
    }

    /// The Great Fan: everyone in front thrown and lifted, enemy shots turned into yours, allies healed; its cooldown; a stray press with another weapon.
    static void GreatFanTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Ninja, 1);
        var me = r.Me;
        var g = r.G;
        var friend = g.Players[2];
        V2 from = r.MePos = new V2(600f, 450f), aim = from + new V2(300f, 0f);
        r.FriendPos = from + new V2(110f, 70f);
        Check(me.Weapon.Desc.Contains("Alternative Fire: Great Fan"), "the Great Fan is in the Spirit Fan's description");
        AltPlay(r, 0.3f, false, aim);
        var grunt = FanFoe(r, EnemyType.Grunt, from + new V2(120f, 0f));
        var heavy = FanFoe(r, EnemyType.Gatekeeper, from + new V2(30f, -150f));
        var behind = FanFoe(r, EnemyType.Grunt, from + new V2(-120f, 0f));
        V2 grunt0 = grunt.Pos, heavy0 = heavy.Pos, behind0 = behind.Pos;
        Func<V2, int> shot = at => ((Bullet)typeof(Game).GetMethod("SpawnBullet", NonPub).Invoke(g, new object[] { Defs.SmallShot, from + at, at.Normalized() * 0.01f, 0f, 3f, 10f, 0, false, 0f })).Id;
        friend.Hp = friend.MaxHp * 0.3f;
        AltPress(r, WeaponAlt.GreatFan, aim);
        Check(me.NeAltReadyAt > 0f, "the cooldown starts at the press");
        AltPlay(r, 0.55f, true, aim);  // (Fire held all the while)
        Check(ClientSees(r, FxKind.GreatFan) && grunt.Hp == grunt.MaxHp && !g.Effects.Any(x => x.Kind == FxKind.FanStep), "it grows first: nothing is hit yet, no Fire meanwhile, and your friend sees it");
        g.Bullets.Clear();
        var front = new[] { shot(new V2(100f, 40f)), shot(new V2(180f, -60f)), shot(new V2(60f, 150f)) };
        int outside = shot(new V2(-100f, 30f)), far = shot(new V2(330f, 0f));
        float f0 = friend.Hp;
        AltPlay(r, 0.22f, false, aim);
        var darts = g.Bullets.Values.Where(b => b.Owner == 1 && b.Kind == Defs.GustShot).ToList();
        Console.WriteLine("  great fan: {0} shots turned, friend healed {1:0.0}, the grunt took {2:0}", darts.Count, friend.Hp - f0, grunt.MaxHp - grunt.Hp);
        Check(front.All(id => !g.Bullets.ContainsKey(id)) && g.Bullets.ContainsKey(outside) && g.Bullets.ContainsKey(far), "enemy shots in front are gone; those behind you or past its reach stay");
        Check(darts.Count == 3 && darts.All(b => b.Vel.Dot(b.Pos - from) > 0f) && Math.Abs(darts[0].Dmg - Game.GreatFanDart * me.Stats.DmgMult) < 0.5f, "each is now your dart, flying outward for " + Game.GreatFanDart);
        Check(friend.Hp - f0 >= Game.GreatFanHeal - 0.5f && friend.Hp - f0 < Game.GreatFanHeal + 6f, "an ally in it is healed " + Game.GreatFanHeal);
        Check(Game.Airborne(grunt) && !Game.Airborne(heavy) && heavy.Hp < heavy.MaxHp && behind.Hp == behind.MaxHp, "it throws an enemy up; a heavy only takes the damage; nobody behind you is touched");
        Check(ClientSees(r, FxKind.GreatFanSweep) && r.Client.Game.Bullets.Values.Any(b => b.Kind == Defs.GustShot), "your friend sees the sweep and the darts");
        AltPlay(r, 0.25f, false, aim);  // (then it lands, and walks on)
        float thrown = grunt.Pos.X - grunt0.X;
        Console.WriteLine("  great fan: grunt thrown {0:0} px, heavy {1:0}, behind {2:0}", thrown, heavy.Pos.DistanceTo(heavy0), behind.Pos.DistanceTo(behind0));
        Check(thrown > Game.GreatFanThrow * 0.8f && thrown < Game.GreatFanThrow * 1.25f, "an enemy in it is thrown about " + Game.GreatFanThrow + " px (" + thrown.ToString("0") + ")");
        Check(heavy.Pos.DistanceTo(heavy0) < 3f && behind.Pos.DistanceTo(behind0) < 3f, "heavies and enemies behind you aren't moved");

        // The cooldown, your own press, and another weapon.
        int sweeps = g.Effects.Count(x => x.Kind == FxKind.GreatFan);
        AltPress(r, WeaponAlt.GreatFan, aim);
        Check(g.Effects.Count(x => x.Kind == FxKind.GreatFan) == sweeps, "a second press inside the cooldown does nothing");
        AltPlay(r, 1f, false, aim);
        me.NeAltReadyAt = 0f;
        r.Host.Poll(); g.FixedStep(dt0, new PlayerInput { AimAt = aim, WeaponAction = true }); g.Update(dt0);
        Check(g.Effects.Any(x => x.Kind == FxKind.GreatFan && x.T < 0.1f) && g.NinjaEngineerAltCd(WeaponId.SpiritFan) > 0.9f && g.LateAltCd(WeaponId.SpiritFan) > 0.9f, "the Alt key opens it, and the ring under you shows its cooldown");
        behind.Hp = behind.MaxHp; grunt.Hp = grunt.MaxHp; grunt.Pos = grunt0;
        me.Weapon = Defs.WeaponOf(WeaponId.Ofuda);
        AltPlay(r, 1f, false, aim);
        Check(grunt.Hp == grunt.MaxHp, "put away before the sweep, it's gone");
        me.NeAltReadyAt = 0f;
        AltPress(r, WeaponAlt.GreatFan, aim);
        Check(me.NeAltReadyAt == 0f, "with another weapon the Great Fan does nothing");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
