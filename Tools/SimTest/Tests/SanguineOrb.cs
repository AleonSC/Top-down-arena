using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Sanguine Orb (Assets/Scripts/Core/Weapons/Hemomancer/SanguineOrb.cs, CrimsonMaw.cs): Blood Volley's serve, return and spike, its reserve and coats, the parry, the Crimson Maw.
static partial class Program
{
    static bool OrbNear(float x, float want, float by) => Math.Abs(x - want) <= by;

    static AltRig SanguineRig()
    {
        var r = AltRigFor(Role.Healer, Kit.Hemomancer, 0);
        r.Me.Weapon = Defs.WeaponOf(WeaponId.SanguineOrb);
        r.Me.Stats.CritChance = 0f;
        return r;
    }

    static void SanguineOrbTest(float dt)
    {
        var r = SanguineRig();
        var me = r.Me;
        var g = r.G;
        var friend = g.Players[2];
        V2 from = r.MePos, aim = from + new V2(160f, 0f);
        r.FriendPos = from + new V2(-60f, 280f);  // (out of the healer's own aura)
        Func<Enemy, float> lost = e => e.MaxHp - e.Hp;
        float unit = me.Weapon.Damage * me.Stats.DmgMult;
        Func<float, float, bool> about = (x, want) => x > want * 0.95f && x < want * 1.5f;  // (the bleed ticks on top)
        AltPlay(r, 0.5f, false, aim);
        me.BloodReserve = 0f;

        // One press: the serve, off the one nearest the cursor and two more, and home.
        var pack = new[] { new V2(160f, 0f), new V2(230f, -50f), new V2(260f, 60f), new V2(330f, 10f) }.Select(o => FanFoe(r, EnemyType.Grunt, from + o)).ToList();
        var far = FanFoe(r, EnemyType.Grunt, from + new V2(-300f, -250f));
        AltPlay(r, dt0, true, aim);
        AltPlay(r, 0.08f, false, aim);
        Check(ClientSees(r, FxKind.VolleySwing) && pack.All(e => lost(e) == 0f) && !me.Volley.Out, "a press starts the serve, and your friend sees the swing");
        AltPlay(r, 0.9f, false, aim);
        var served = pack.Where(e => lost(e) > 0f).ToList();
        Console.WriteLine("  serve: {0}; reserve {1:0}", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), me.BloodReserve);
        Check(served.Count == 3 && served.Contains(pack[0]) && served.All(e => about(lost(e), unit)) && lost(far) == 0f, "the serve bounces off the one at your cursor and two more for 14 each");
        Check(served.All(e => e.BleedT > 0f) && OrbNear(me.BloodReserve, 18f, 0.5f) && OrbNear(r.Client.Game.Players[1].BloodReserve, me.BloodReserve, 0.6f), "each bleeds and puts 6 in the reserve, which your friend sees");
        Check(ClientSees(r, FxKind.VolleyHop) && !me.Volley.Out && me.Volley.Step == Game.BvReturn, "the ball comes home, and the return is next");

        // The return goes for whoever the serve missed first, and is harder; a press while it's out is kept.
        var missed = pack.First(e => !served.Contains(e));
        foreach (var e in g.Enemies.Values) { e.Hp = e.MaxHp; e.BleedT = 0f; }
        V2 by = missed.Pos + new V2(0f, 30f);
        AltPlay(r, dt0, true, by);
        AltPlay(r, 0.5f, false, by);
        Check(lost(missed) >= unit * 20f / 14f * 0.95f && lost(missed) < unit * 20f / 14f * 1.5f, "the return hits the one the serve missed, for 20 (" + lost(missed).ToString("0") + ")");
        Check(me.Volley.Out, "and is still on its way");
        float reserve = me.BloodReserve;
        friend.Hp = friend.MaxHp * 0.3f;
        AltPlay(r, dt0, true, aim);  // (pressed early: kept)

        // The spike.
        AltPlay(r, 0.5f, false, aim);
        foreach (var e in pack) { e.Hp = e.MaxHp; e.BleedT = 0f; }
        var heavy = FanFoe(r, EnemyType.Gatekeeper, aim + new V2(20f, 60f));
        V2 heavy0 = heavy.Pos;
        reserve = me.BloodReserve;
        me.Hp = me.MaxHp;
        float hurt0 = 0f;
        bool air = false;
        for (int f = 0; f < 90 && !ClientSees(r, FxKind.VolleyBurst); f++)
            AltPlay(r, dt0, false, aim);
        hurt0 = friend.Hp;
        AltPlay(r, 0.1f, false, aim);
        air = Game.Airborne(pack[0]);
        float spike = lost(pack[0]);
        Console.WriteLine("  spike: {0:0} damage; reserve {1:0} then {2:0}; the friend's coat {3:0.0} s", spike, reserve, me.BloodReserve, friend.CoatT);
        Check(about(spike, unit * 54f / 14f) && air && !Game.Airborne(heavy) && lost(heavy) > 0f, "a press kept: the spike bursts at your cursor for 54 and throws them up, but not a heavy");
        Check(friend.CoatT > 3f && r.Client.Game.Players[2].CoatT > 0f && ClientSees(r, FxKind.VolleyGift) && OrbNear(me.BloodReserve, reserve + 10f - Game.AllyCoatCost, 0.6f), "it adds 10 to the reserve, and 25 of that coats a hurt ally in blood");
        AltPlay(r, 0.6f, false, aim);
        Check(pack[0].Pos.DistanceTo(aim) > 25f && heavy.Pos.DistanceTo(heavy0) < 3f, "those it caught are thrown out of its middle");
        AltPlay(r, 3.6f, false, aim);
        Console.WriteLine("  the coat healed {0:0.0}", friend.Hp - hurt0);
        Check(friend.CoatT <= 0f && friend.Hp - hurt0 > Game.AllyCoatHeal - 1f && friend.Hp - hurt0 < Game.AllyCoatHeal + 9f, "the coat heals 30 over 4 s");  // (plus a little from the healer's aura)
        Check(me.Volley.Step == Game.BvServe, "after the spike, or a second left alone, the chain starts at the serve");

        // With nobody hurt the reserve is kept; yourself when you're the hurt one; not without 25.
        var coats = typeof(Game).GetMethod("BvCoats", NonPub);
        friend.Hp = friend.MaxHp; me.Hp = me.MaxHp; me.BloodReserve = 90f;
        coats.Invoke(g, new object[] { me, aim });
        Check(me.BloodReserve == 90f, "with nobody hurt the reserve is kept");
        me.Hp = me.MaxHp * 0.5f;
        coats.Invoke(g, new object[] { me, aim });
        Check(me.CoatT > 0f && me.BloodReserve == 65f, "you're coated when you're the one hurt");
        me.CoatT = 0f; me.BloodReserve = 24f;
        coats.Invoke(g, new object[] { me, aim });
        Check(me.CoatT == 0f && me.BloodReserve == 24f, "not with under 25 in the reserve");

        // Fire held runs the whole chain. A parry drops a swing that hasn't met the ball and keeps its place.
        AltPlay(r, 1.5f, false, aim);
        g.Effects.Clear();
        int bursts = 0;
        bool was = false;
        for (int f = 0; f < 60 * 6; f++)
        {
            AltPlay(r, dt0, true, aim);
            bool now = g.Effects.Any(x => x.Kind == FxKind.VolleyBurst && x.T < 0.1f);
            bursts += now && !was ? 1 : 0;
            was = now;
        }
        Check(bursts >= 2 && bursts <= 4, "Fire held runs the chain over and over (" + bursts + " spikes in 6 s)");
        AltPlay(r, 2.5f, false, aim);
        foreach (var e in g.Enemies.Values) { e.Hp = e.MaxHp; e.BleedT = 0f; }
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.05f, false, aim);
        typeof(Game).GetMethod("ResetVolleySwing", NonPub).Invoke(g, new object[] { me });
        AltPlay(r, 0.5f, false, aim);
        Check(pack.All(e => lost(e) == 0f) && me.Volley.Step == Game.BvServe && me.Volley.Swing < 0, "a parry drops the swing and keeps the chain's place");

        // Nobody there: it flies to the cursor and back all the same.
        foreach (var e in pack) r.Free.Remove(e);
        r.Free.Remove(far); r.Free.Remove(heavy);
        AltPlay(r, 0.3f, false, aim);
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.25f, false, aim);
        Check(me.Volley.Out, "with no enemy near, it goes to your cursor");
        AltPlay(r, 1f, false, aim);
        Check(!me.Volley.Out && me.Volley.Step == Game.BvReturn, "and comes back");

        // Held on one enemy that can't be moved: about what the other Healers' weapons do.
        var still = AltDummy(r, aim);
        AltPlay(r, 2f, false, aim);
        still.Hp = still.MaxHp; still.BleedT = 0f;
        AltPlay(r, 12f, true, aim);
        Console.WriteLine("  held on one enemy: {0:0} damage a second", lost(still) / 12f);
        Check(lost(still) / 12f > 44f && lost(still) / 12f < 66f, "held on one enemy it does about 54 a second");

        // Put away mid-flight: the ball is gone.
        AltPlay(r, 2f, false, aim);
        AltPlay(r, 0.2f, true, aim);
        me.Weapon = Defs.WeaponOf(WeaponId.TransfusionDarts);
        still.Hp = still.MaxHp; still.BleedT = 0f;
        AltPlay(r, 0.5f, false, aim);
        Check(lost(still) == 0f && !me.Volley.Busy, "put away, its ball is gone");
        r.Host.Leave(""); r.Client.Leave("");
    }

    /// The Crimson Maw: the drag, three bites, the throw and the spit; its cooldown; a stray press with another weapon.
    static void CrimsonMawTest(float dt)
    {
        var r = SanguineRig();
        var me = r.Me;
        var g = r.G;
        var friend = g.Players[2];
        V2 from = r.MePos, at = from + new V2(220f, 0f);
        r.FriendPos = from + new V2(0f, 280f);  // (out of the healer's own aura)
        Check(me.Weapon.Desc.Contains("Alternative Fire: Crimson Maw"), "the Crimson Maw is in the Sanguine Orb's description");
        AltPlay(r, 0.5f, false, at);
        var pack = new[] { new V2(80f, 0f), new V2(-50f, 60f), new V2(-30f, -70f) }.Select(o => FanFoe(r, EnemyType.Grunt, at + o)).ToList();
        var heavy = FanFoe(r, EnemyType.Gatekeeper, at + new V2(10f, 50f));
        var outside = FanFoe(r, EnemyType.Grunt, at + new V2(0f, 200f));
        V2 heavy0 = heavy.Pos;
        Func<Enemy, float> lost = e => e.MaxHp - e.Hp;
        float bite = Game.CrimsonMawDmg * me.Stats.DmgMult;
        me.BloodReserve = 40f;
        friend.Hp = friend.MaxHp * 0.2f;
        AltPress(r, WeaponAlt.CrimsonMaw, at);
        Check(me.HmMawAt > 0f, "the cooldown starts at the press");
        AltPlay(r, 0.5f, true, at);  // (Fire held all the while)
        Check(ClientSees(r, FxKind.CrimsonMaw) && pack.All(e => lost(e) == 0f) && !g.Effects.Any(x => x.Kind == FxKind.VolleySwing), "the blood runs there first: nothing is hit yet, no Fire meanwhile, and your friend sees it");
        float far0 = pack.Average(e => e.Pos.DistanceTo(at));
        AltPlay(r, 0.3f, false, at);
        float far1 = pack.Average(e => e.Pos.DistanceTo(at));
        Check(far1 < far0 * 0.65f && pack.All(e => e.StunT > 0f) && heavy.Pos.DistanceTo(heavy0) < 3f, "the jaws drag them in and hold them, but not a heavy (" + far0.ToString("0") + " to " + far1.ToString("0") + " px)");
        AltPlay(r, 0.6f, false, at);
        Console.WriteLine("  maw: {0}, the heavy {1:0}; reserve {2:0}", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), lost(heavy), me.BloodReserve);
        Check(pack.All(e => lost(e) > bite * 2.9f && lost(e) < bite * 3.6f) && lost(heavy) > bite * 2.5f && lost(outside) == 0f, "three bites of 25 each, and nobody outside them");
        Check(OrbNear(me.BloodReserve, 70f, 0.5f), "each bite puts 10 in the reserve");
        friend.Hp = friend.MaxHp * 0.2f; me.Hp = me.MaxHp * 0.3f;  // (only now: Blood Price hits harder the more hurt you are)
        float f0 = friend.Hp, m0 = me.Hp;
        AltPlay(r, 0.25f, false, at);
        Check(pack.All(Game.Airborne) && !Game.Airborne(heavy) && ClientSees(r, FxKind.VolleyGift), "then they're thrown up, and blood goes to the hurt");
        AltPlay(r, 0.4f, false, at);
        Console.WriteLine("  maw: the friend healed {0:0.0}, you {1:0.0}; thrown to {2:0} px", friend.Hp - f0, me.Hp - m0, pack.Average(e => e.Pos.DistanceTo(at)));
        Check(friend.Hp - f0 > 69f && friend.Hp - f0 < 80f && me.Hp - m0 > 69f && me.Hp - m0 < 80f && me.BloodReserve == 0f, "the whole reserve, 70, heals every hurt ally near and you");
        AltPlay(r, 0.5f, false, at);
        Check(pack.Average(e => e.Pos.DistanceTo(at)) > 90f, "and they land outside it");
        Check(!me.Volley.Busy && !g.Effects.Any(x => x.Kind == FxKind.VolleySwing), "a press from early in the Maw isn't played after it");

        // The cooldown, your own press, nobody hurt, and another weapon.
        g.Effects.Clear();
        AltPress(r, WeaponAlt.CrimsonMaw, at);
        Check(!g.Effects.Any(x => x.Kind == FxKind.CrimsonMaw), "a second press inside the cooldown does nothing");
        AltPlay(r, 1f, false, at);
        me.HmMawAt = 0f; me.BloodReserve = 30f; me.Hp = me.MaxHp; friend.Hp = friend.MaxHp;
        foreach (var e in pack) e.Pos = at;
        r.Host.Poll(); g.FixedStep(dt0, new PlayerInput { AimAt = at, WeaponAction = true }); g.Update(dt0);
        Check(g.Effects.Any(x => x.Kind == FxKind.CrimsonMaw && x.T < 0.1f) && g.HemomancerAltCd(WeaponId.SanguineOrb) > 0.9f && g.LateAltCd(WeaponId.SanguineOrb) > 0.9f, "the Alt key opens it, and the ring under you shows its cooldown");
        AltPlay(r, 1.5f, false, at);
        me.Hp = me.MaxHp; friend.Hp = friend.MaxHp;
        AltPlay(r, 1f, false, at);
        Check(OrbNear(me.BloodReserve, 60f, 0.5f), "with nobody hurt the reserve is kept");
        me.HmMawAt = 0f;
        foreach (var e in pack) { e.Hp = e.MaxHp; e.BleedT = 0f; }
        AltPress(r, WeaponAlt.CrimsonMaw, at);
        AltPlay(r, 0.1f, false, at);
        me.Weapon = Defs.WeaponOf(WeaponId.TransfusionDarts);
        AltPlay(r, 1.2f, false, at);
        Check(pack.All(e => lost(e) == 0f), "put away before the slam, it's gone");
        me.HmMawAt = 0f;
        AltPress(r, WeaponAlt.CrimsonMaw, at);
        Check(me.HmMawAt == 0f, "with another weapon the Crimson Maw does nothing");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
