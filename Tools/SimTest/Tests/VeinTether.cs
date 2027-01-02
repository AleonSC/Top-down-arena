using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Vein Tether: Heartline (Core/VeinTether.cs) and its Alt, the Lamprey (Core/Lamprey.cs). The beam itself: VeinBeamTest (Hemomancer.cs).
static partial class Program
{
    static AltRig VeinRig()
    {
        var r = AltRigFor(Role.Healer, Kit.Hemomancer, 2);
        r.Me.Stats.CritChance = 0f;
        r.Me.Hp = r.Me.MaxHp;
        return r;
    }

    static float VeinLost(Enemy e) => e.MaxHp - e.Hp;

    static void HeartlineTest(float dt)
    {
        var r = VeinRig();
        var me = r.Me;
        var g = r.G;
        V2 from = r.MePos, at = from + new V2(200f, 0f), off = from + new V2(0f, -300f);
        Check(me.Weapon.Id == WeaponId.VeinTether && me.Weapon.Desc.Contains("Alternative Fire: Lamprey"), "the Lamprey is in the Vein Tether's description");
        AltPlay(r, 0.5f, false, at);
        Func<Game, int, int> bursts = (gm, steps) => gm.Effects.Count(x => x.Kind == FxKind.Heartline && (int)x.Pos2.Y == Game.HlFxBurst + steps);
        Func<Enemy> fresh = () => { foreach (var e in r.Keep.ToList()) { r.Keep.Remove(e); e.Hp = 0f; } AltPlay(r, 0.5f, false, off); g.Effects.Clear(); return AltDummy(r, at); };

        // The longer it's on the same one, the harder it beats.
        var foe = fresh();
        var ticks = new List<float>();
        float hp = foe.Hp;
        for (int f = 0; f < 150; f++)
        {
            AltPlay(r, dt0, true, at);
            if (foe.Hp < hp)
                ticks.Add(hp - foe.Hp);
            hp = foe.Hp;
        }
        float one = ticks[0];
        Console.WriteLine("  heartline: ticks of {0}", string.Join(" ", ticks.Select(x => x.ToString("0.0")).Distinct()));
        Check(OrbNear(ticks[4], one, 0.05f) && OrbNear(ticks[5], one * 1.25f, 0.1f) && OrbNear(ticks[10], one * 1.5f, 0.1f) && OrbNear(ticks[15], one * 1.75f, 0.1f) && OrbNear(ticks[ticks.Count - 1], one * 1.75f, 0.1f), "every fifth tick on the same enemy is a beat: +25% a step, three steps");
        Check(me.Heart.Steps == 3 && ClientSees(r, FxKind.Heartline), "it has swelled as far as it goes, and your friend sees the beats");

        // Off them: it bursts there and then, and builds up anew.
        var near = FanFoe(r, EnemyType.Grunt, at + new V2(0f, 50f));
        V2 near0 = near.Pos;
        float h0 = VeinLost(foe);
        me.Hp = me.MaxHp * 0.5f;
        AltPlay(r, 0.3f, true, off);
        float burst = VeinLost(near);
        Console.WriteLine("  heartline: the burst hit {0:0.0} beside, {1:0.0} on it; shoved {2:0} px", burst, VeinLost(foe) - h0, near.Pos.DistanceTo(near0));
        Check(bursts(g, 3) == 1 && bursts(r.Client.Game, 3) == 1, "moved off them, three steps burst, once, on both screens");
        Check(burst > 29.9f && burst < 30f * 1.5f && VeinLost(foe) - h0 >= burst * 0.95f, "10 damage a step to everyone in it");
        Check(Game.Airborne(near) && near.Pos.DistanceTo(near0) > 5f, "a full one shoves and throws them up");
        Check(me.Hp - me.MaxHp * 0.5f > burst * 0.5f, "and it heals you as the beam does");
        Check(me.Heart.Steps == 0 && me.Heart.Foe == 0, "nothing is left of it");
        near.Hp = 0f; r.Free.Remove(near);

        // Let go after one beat, and the one it's on dying: a burst each. Nothing built up: none.
        foe = fresh();
        for (int f = 0; f < 120 && me.Heart.Steps < 1; f++) AltPlay(r, dt0, true, at);
        AltPlay(r, 0.25f, false, at);
        Check(bursts(g, 1) == 1, "let go after a beat, one step bursts");
        foe = fresh();
        for (int f = 0; f < 120 && me.Heart.Steps < 2; f++) AltPlay(r, dt0, true, at);
        foe.Hp = 0f; r.Keep.Remove(foe);
        AltPlay(r, 0.1f, true, at);
        Check(bursts(g, 2) == 1, "the one it's in dying sets it off too");
        foe = fresh();
        AltPlay(r, 0.2f, true, at);
        AltPlay(r, 0.3f, false, at);
        Check(!g.Effects.Any(x => x.Kind == FxKind.Heartline), "let go before the first beat, nothing bursts");

        // Another weapon in hand, or the Alt.
        foe = fresh();
        for (int f = 0; f < 120 && me.Heart.Steps < 2; f++) AltPlay(r, dt0, true, at);
        me.Weapon = Defs.WeaponOf(WeaponId.TransfusionDarts);
        AltPlay(r, 0.1f, false, at);
        Check(!g.Effects.Any(x => x.Kind == FxKind.Heartline && x.Pos2.Y >= Game.HlFxBurst) && me.Heart.Foe == 0, "put away, it's just gone");
        me.Weapon = Defs.WeaponOf(WeaponId.VeinTether);
        foe = fresh();
        for (int f = 0; f < 120 && me.Heart.Steps < 2; f++) AltPlay(r, dt0, true, at);
        AltPress(r, WeaponAlt.Lamprey, at);
        Check(bursts(g, 2) == 1 && !g.BeamOn(me), "the Lamprey sets it off as it's called, and the beam is off");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void LampreyTest(float dt)
    {
        var r = VeinRig();
        var me = r.Me;
        var g = r.G;
        var friend = g.Players[2];
        V2 from = r.MePos, at = from + new V2(250f, 0f), lips = Game.LampreyLips(from, from + new V2(Game.LampreyReach, 0f));
        r.FriendPos = from + new V2(0f, 280f);  // (out of the healer's own aura)
        AltPlay(r, 0.5f, false, at);
        var line = new[] { new V2(70f, 0f), new V2(150f, 30f), new V2(230f, -30f) }.Select(o => FanFoe(r, EnemyType.Grunt, from + o)).ToList();
        var heavy = FanFoe(r, EnemyType.Gatekeeper, from + new V2(190f, 20f));
        var outside = FanFoe(r, EnemyType.Grunt, from + new V2(150f, 130f));
        V2 heavy0 = heavy.Pos;
        friend.Hp = friend.MaxHp * 0.4f;
        float gulp = Game.LampreyGulpDmg * me.Stats.DmgMult;
        AltPress(r, WeaponAlt.Lamprey, at);
        Check(me.HmLampreyAt > 0f, "the cooldown starts at the press");
        AltPlay(r, 0.22f, true, at);  // (Fire held all the while)
        Check(ClientSees(r, FxKind.Lamprey) && line.All(e => VeinLost(e) == 0f && e.Pos.DistanceTo(lips) > 20f), "the blood gathers first: nobody is caught yet, and your friend sees it");
        AltPlay(r, 0.4f, true, at);
        Console.WriteLine("  lamprey: caught at {0} px from its mouth; the heavy moved {1:0}", string.Join(" ", line.Select(e => e.Pos.DistanceTo(lips).ToString("0"))), heavy.Pos.DistanceTo(heavy0));
        Check(line.All(e => e.Pos.DistanceTo(lips) < 22f) && heavy.Pos.DistanceTo(heavy0) < 4f, "everyone on the line is dragged to its mouth, but not a heavy");
        Check(line.All(e => VeinLost(e) == 0f) && !g.BeamOn(me) && !r.Client.Game.BeamOn(r.Client.Game.Players[1]), "no beam meanwhile, on either screen");
        AltPlay(r, 0.5f, false, at);
        Console.WriteLine("  lamprey: {0}, the heavy {1:0}", string.Join(" ", line.Select(e => VeinLost(e).ToString("0"))), VeinLost(heavy));
        Check(line.All(e => VeinLost(e) > gulp * 2.9f && VeinLost(e) < gulp * 4.5f) && VeinLost(heavy) > gulp * 2.5f && VeinLost(outside) == 0f, "three gulps of 12 each, heavies too, and nobody beside the line");
        AltPlay(r, 0.16f, false, at);
        Check(line.All(Game.Airborne) && !Game.Airborne(heavy), "then it lets them drop");
        friend.Hp = friend.MaxHp * 0.4f; me.Hp = me.MaxHp * 0.9f;
        float f0 = friend.Hp, m0 = me.Hp;
        AltPlay(r, 0.2f, false, at);
        Check(friend.Hp - f0 < 5f, "nothing is poured yet");
        AltPlay(r, 0.15f, false, at);
        Console.WriteLine("  lamprey: the friend healed {0:0.0}, you {1:0.0}", friend.Hp - f0, me.Hp - m0);
        Check(friend.Hp - f0 > 34f && friend.Hp - f0 < 41f && me.Hp - m0 < 5f, "35 health over the hurt ally, and only there");
        me.Hp = me.MaxHp;
        AltPlay(r, 0.5f, true, line[0].Pos);
        Check(g.BeamOn(me), "then the beam is back");

        // The cooldown, the Alt key, nobody else hurt, and another weapon.
        AltPlay(r, 0.5f, false, at);
        g.Effects.Clear();
        AltPress(r, WeaponAlt.Lamprey, at);
        Check(!g.Effects.Any(x => x.Kind == FxKind.Lamprey), "a second press inside the cooldown does nothing");
        me.HmLampreyAt = 0f; friend.Hp = friend.MaxHp; me.Hp = me.MaxHp * 0.5f;
        float half = me.Hp;
        r.Host.Poll(); g.FixedStep(dt0, new PlayerInput { AimAt = at, WeaponAction = true }); g.Update(dt0);
        Check(g.Effects.Any(x => x.Kind == FxKind.Lamprey) && g.HemomancerAltCd(WeaponId.VeinTether) > 0.9f && g.LateAltCd(WeaponId.VeinTether) > 0.9f, "the Alt key calls it, and the ring under you shows its cooldown");
        foreach (var e in line.Concat(new[] { heavy })) { e.Hp = 0f; r.Free.Remove(e); }
        AltPlay(r, 1.7f, false, at);
        Check(me.Hp - half > 34f, "with no ally hurt it pours over you, whatever it caught");
        AltPlay(r, 0.5f, false, at);
        me.HmLampreyAt = 0f;
        var late = FanFoe(r, EnemyType.Grunt, from + new V2(150f, 0f));
        AltPress(r, WeaponAlt.Lamprey, at);
        AltPlay(r, 0.5f, false, at);
        me.Weapon = Defs.WeaponOf(WeaponId.TransfusionDarts);
        half = me.Hp = me.MaxHp * 0.5f;
        AltPlay(r, 1.3f, false, at);
        Check(VeinLost(late) == 0f && me.Hp - half < 20f, "put away before it drinks, it lets them go and pours nothing");
        me.HmLampreyAt = 0f;
        AltPress(r, WeaponAlt.Lamprey, at);
        Check(me.HmLampreyAt == 0f, "with another weapon the Lamprey does nothing");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
