using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Gore Mortar (Assets/Scripts/Core/Weapons/Hemomancer/GoreMortar.cs, RedLeap.cs): Three Shells (the Glob, the Bone, the Heart), what each costs and leaves, its range, extra projectiles, the parry; the Red Leap.
static partial class Program
{
    static AltRig GoreRig()
    {
        var r = AltRigFor(Role.Tank, Kit.Hemomancer, 0);
        r.Me.Weapon = Defs.WeaponOf(WeaponId.GoreMortar);
        r.Me.Stats.CritChance = 0f;
        return r;
    }

    static List<Zone> GorePools(AltRig r) => r.G.Zones.Values.Where(z => z.Kind == ZoneKind.BloodPool).ToList();
    static int GoreShells(AltRig r, int step) => r.G.Effects.Count(x => { Game.GoreUnpack(x.Radius, out _, out int s, out _); return x.Kind == FxKind.MortarShell && s == step; });

    static void GoreMortarTest(float dt)
    {
        var r = GoreRig();
        var me = r.Me;
        var g = r.G;
        V2 from = r.MePos, aim = from + new V2(230f, 0f);
        r.FriendPos = from + new V2(0f, 380f);
        Func<Enemy, float> lost = e => e.MaxHp - e.Hp;
        float unit = me.Stats.DmgMult;
        Func<float, float, bool> about = (x, want) => x > want * unit * 0.95f && x < want * unit * 1.45f;  // (Blood Price on top)
        Check(!Game.ChargeWeapon(WeaponId.GoreMortar) && me.Weapon.Desc.Contains("Three Shells") && me.Weapon.Desc.Contains("Alternative Fire: Red Leap"), "the Gore Mortar doesn't charge any more; Three Shells and the Red Leap are in its description");
        AltPlay(r, 0.5f, false, aim);

        // The Glob.
        var pack = new[] { new V2(0f, 10f), new V2(45f, -20f), new V2(-40f, 25f) }.Select(o => FanFoe(r, EnemyType.Grunt, aim + o)).ToList();
        var under = FanFoe(r, EnemyType.Grunt, from + new V2(110f, 0f));
        var heavy = FanFoe(r, EnemyType.Gatekeeper, aim + new V2(10f, 40f));
        V2 heavy0 = heavy.Pos;
        me.Hp = me.MaxHp;
        AltPlay(r, dt0, true, aim);
        AltPlay(r, 0.2f, false, aim);
        Check(ClientSees(r, FxKind.MortarWind) && GoreShells(r, 1) == 0 && me.Hp >= me.MaxHp - 0.01f, "a press loads the first shell: nothing is paid yet, and your friend sees it");
        float flew = GoreMotion.Flight(GoreMotion.Glob, 230f), hp0 = me.Hp;
        float cost = 0f;
        for (int f = 0; f < 12 && GoreShells(r, 1) == 0; f++) { hp0 = me.Hp; AltPlay(r, dt0, false, aim); cost = hp0 - me.Hp; }
        Check(GoreShells(r, 1) == 1 && Math.Abs(cost - me.MaxHp * Game.ClotCost) < 0.5f && ClientSees(r, FxKind.MortarShell), "it goes off: 3% of your max health (" + cost.ToString("0.0") + ")");
        Check(pack.All(e => lost(e) == 0f), "and is in the air");
        AltPlay(r, flew + 0.03f, false, aim);
        var pools = GorePools(r);
        Console.WriteLine("  glob: {0}, the heavy {1:0}, under its arc {2:0}", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), lost(heavy), lost(under));
        Check(pack.All(e => about(lost(e), 27f)) && about(lost(heavy), 27f) && lost(under) == 0f, "it lands on everyone there for 27, over the one in the way");
        Check(pools.Count == 1 && OrbNear(pools[0].Radius, Game.ClotGlobPool, 0.5f) && OrbNear(pools[0].Duration, 4f, 0.05f) && pools[0].Pos.DistanceTo(aim) < 1f, "and leaves a 100 px pool for 4 s at your cursor");

        // The Bone.
        foreach (var e in g.Enemies.Values) { e.Hp = e.MaxHp; }
        foreach (var e in pack) e.Pos = aim + (e.Pos - aim).Normalized() * 35f;
        AltPlay(r, dt0, true, aim);
        float burst = GoreMotion.Wind[1] + GoreMotion.Flight(GoreMotion.Bone, 230f);
        AltPlay(r, burst + 0.05f, false, aim);
        Check(GoreShells(r, 2) == 1 && pack.All(e => lost(e) == 0f), "the second is the Bone: it bursts overhead first");
        AltPlay(r, GoreMotion.After(GoreMotion.Bone, Game.GoreBones), false, aim);
        Console.WriteLine("  bones: {0}, the heavy {1:0}", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), lost(heavy));
        Check(pack.All(e => lost(e) >= 8f * unit * 0.95f && lost(e) <= 24f * unit * 1.45f) && pack.Max(e => lost(e)) > 15f * unit, "the bones come down all over it: 8 each, 3 at most in anyone");
        Check(pack.All(e => e.SlowMult == 0f && e.SlowT > 0.5f) && heavy.SlowMult > 0f, "and pin those they hit, but not a heavy");
        Check(GorePools(r).Count == 1, "they leave no pool");

        // The Heart.
        foreach (var e in g.Enemies.Values) e.Hp = e.MaxHp;
        var wide = FanFoe(r, EnemyType.Grunt, aim + new V2(85f, 0f));
        AltPlay(r, dt0, true, aim);
        float there = GoreMotion.Wind[2] + GoreMotion.Flight(GoreMotion.Heart, 230f);
        AltPlay(r, there + 0.1f, false, aim);
        float off0 = wide.Pos.DistanceTo(aim), pool0 = GorePools(r).Count == 0 ? 0f : GorePools(r)[0].Radius;
        Check(GoreShells(r, 3) == 1 && lost(wide) == 0f, "the third is the Heart: it lands and beats first");
        AltPlay(r, 0.42f, false, aim);
        float off1 = wide.Pos.DistanceTo(aim), pool1 = GorePools(r).Count == 0 ? 0f : GorePools(r)[0].Radius;
        Check(off1 < off0 * 0.75f && heavy.Pos.DistanceTo(heavy0) < 3f, "each beat pulls them in, but not a heavy (" + off0.ToString("0") + " to " + off1.ToString("0") + " px)");
        Check(pool0 > 0f && pool1 < pool0 * 0.75f, "and it drinks the pool it's in (" + pool0.ToString("0") + " to " + pool1.ToString("0") + " px)");
        AltPlay(r, 0.14f, false, aim);
        Console.WriteLine("  heart: {0}, the heavy {1:0}", string.Join(" ", pack.Concat(new[] { wide }).Select(e => lost(e).ToString("0"))), lost(heavy));
        Check(about(lost(wide), 60f) && about(lost(heavy), 60f) && Game.Airborne(wide) && !Game.Airborne(heavy), "then it bursts for 60 and throws them up");
        pools = GorePools(r);
        Check(pools.Count == 1 && OrbNear(pools[0].Radius, Game.ClotPoolRadius, 0.5f), "one pool is left, its own: 130 px");
        AltPlay(r, 0.5f, false, aim);
        Check(wide.Pos.DistanceTo(aim) > off1 + 25f, "and they're thrown out of it");

        // The chain: from the top after the Heart, or after a while; Fire held runs it over and over.
        AltPlay(r, 1.2f, false, aim);
        g.Effects.Clear();
        AltPlay(r, 0.7f, true, aim); AltPlay(r, 2.2f, false, aim);
        int second = GoreShells(r, 2);
        g.Effects.Clear();
        AltPlay(r, 0.4f, true, aim);
        Check(second == 1 && GoreShells(r, 1) == 1 && GoreShells(r, 3) == 0, "left alone for a while, the chain starts over at the Glob");
        AltPlay(r, 2.5f, false, aim);
        g.Effects.Clear();
        var fired = new HashSet<Effect>();
        int seen = 0;
        for (int f = 0; f < 60 * 8; f++)
        {
            AltPlay(r, dt0, true, aim);
            fired.UnionWith(g.Effects.Where(x => x.Kind == FxKind.MortarShell));
            seen = Math.Max(seen, GoreShells(r, 3));
        }
        Check(fired.Count >= 8 && fired.Count <= 11 && seen >= 1, "Fire held runs it over and over (" + fired.Count + " shells in 8 s)");
        AltPlay(r, 2.5f, false, aim);

        // How far: the cursor, not past its range, not at his feet.
        Check(OrbNear(g.GoreSpot(me, from + new V2(300f, 0f)).DistanceTo(from), 300f, 1f) && OrbNear(g.GoreSpot(me, from + new V2(900f, 0f)).DistanceTo(from), Game.GoreFar, 1f) && OrbNear(g.GoreSpot(me, from + new V2(10f, 0f)).DistanceTo(from), Game.GoreNear, 1f),
            "it lands at your cursor, from 90 to 520 px away");
        me.Stats.ShotSpeedMult = 1.2f;
        Check(OrbNear(Game.GoreReach(me), 624f, 0.5f), "Velocity Rounds: farther");
        me.Stats.ShotSpeedMult = 1f;

        // A parry drops the one he's loading, free, and the chain keeps its place.
        var reset = typeof(Game).GetMethod("ResetGoreMortar", NonPub);
        foreach (var e in g.Enemies.Values) e.Hp = e.MaxHp;
        g.Effects.Clear();
        AltPlay(r, 0.5f, true, aim);  // (the Glob's off)
        AltPlay(r, 0.25f, false, aim);
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.1f, false, aim);
        int step = me.Combo & 7;
        reset.Invoke(g, new object[] { me });
        AltPlay(r, 0.5f, false, aim);
        Check(step == 2 && (me.Combo & 7) == 1 && GoreShells(r, 2) == 0, "a parry drops the shell he's loading, and the Bone is still next");

        // Extra projectiles: one more Glob each, more bones.
        AltPlay(r, 3f, false, aim);
        g.Effects.Clear();
        me.Stats.ExtraShots = 1;
        AltPlay(r, 0.9f, true, aim); AltPlay(r, 0.5f, false, aim);
        int bones = g.Effects.Where(x => x.Kind == FxKind.MortarShell).Max(x => { Game.GoreUnpack(x.Radius, out _, out _, out int n); return n; });
        Check(GoreShells(r, 1) == 2 && bones == Game.GoreBones + 4, "an extra projectile: two Globs side by side, and 4 more bones");
        me.Stats.ExtraShots = 0;
        AltPlay(r, 3f, false, aim);

        // Put away before it goes off: nothing.
        g.Effects.Clear();
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.1f, false, aim);
        me.Weapon = Defs.WeaponOf(WeaponId.LeechTendrils);
        AltPlay(r, 0.5f, false, aim);
        Check(GoreShells(r, 1) == 0, "put away before it goes off, it's gone");
        me.Weapon = Defs.WeaponOf(WeaponId.GoreMortar);

        // Held on one enemy that can't be moved.
        foreach (var e in r.Free.ToList()) r.Free.Remove(e);
        AltPlay(r, 0.5f, false, aim);
        var still = AltDummy(r, aim);
        AltPlay(r, 2f, false, aim);
        still.Hp = still.MaxHp;
        me.Hp = me.MaxHp;
        AltPlay(r, 12f, true, aim);
        Console.WriteLine("  held on one enemy: {0:0} damage a second", lost(still) / 12f);
        Check(lost(still) / 12f > 38f && lost(still) / 12f < 80f, "held on one enemy it does about 50 a second");
        r.Host.Leave(""); r.Client.Leave("");
    }

    /// AltPlay, with you free to move.
    static void GoreGo(AltRig r, float secs, V2 aim, bool fire = false)
    {
        for (int f = 0; f < Math.Round(secs * 60f); f++)
        {
            AltPlay(r, dt0, fire, aim);
            r.MePos = r.Me.Pos;
        }
    }

    static void GoreLeapPress(AltRig r, V2 at)
    {
        r.Host.Poll(); r.G.FixedStep(dt0, new PlayerInput { AimAt = at, WeaponAction = true }); r.G.Update(dt0);
        r.MePos = r.Me.Pos;
    }

    static void RedLeapTest(float dt)
    {
        var r = GoreRig();
        var me = r.Me;
        var g = r.G;
        V2 from = r.MePos, at = from + new V2(240f, 0f);
        r.FriendPos = from + new V2(0f, 380f);
        Func<Enemy, float> lost = e => e.MaxHp - e.Hp;
        float unit = me.Stats.DmgMult;
        Func<float, float, bool> about = (x, want) => x > want * unit * 0.95f && x < want * unit * 1.45f;
        GoreGo(r, 0.5f, at);
        var pack = new[] { new V2(70f, 10f), new V2(-60f, 40f), new V2(-20f, -80f) }.Select(o => FanFoe(r, EnemyType.Grunt, at + o)).ToList();
        var heavy = FanFoe(r, EnemyType.Gatekeeper, at + new V2(50f, 60f));
        var outside = FanFoe(r, EnemyType.Grunt, at + new V2(0f, 220f));
        V2 heavy0 = heavy.Pos;
        foreach (var e in pack) e.TargetId = 2;
        me.Hp = me.MaxHp;
        GoreLeapPress(r, at);
        Check(me.HmLeapAt > 0f && g.HemomancerAltCd(WeaponId.GoreMortar) > 0.9f && g.LateAltCd(WeaponId.GoreMortar) > 0.9f && g.RedLeapNow >= 0f, "the Alt key begins the Red Leap, and its 9 s cooldown shows");
        GoreGo(r, 0.28f, at, true);  // (Fire held all the while)
        Check(ClientSees(r, FxKind.RedLeap) && me.Pos.DistanceTo(from) < 2f, "he swells first, where he stands, and your friend sees it");
        GoreGo(r, 0.4f, at, true);
        Check(me.Pos.X > from.X + 60f && me.Pos.X < at.X - 40f && me.InvulnT > 0f && pack.All(e => lost(e) == 0f), "then he's over them in the air, where nothing can hit him");
        float d0 = pack.Average(e => e.Pos.DistanceTo(at));
        GoreGo(r, 0.38f, at, true);
        float d1 = pack.Average(e => e.Pos.DistanceTo(at));
        Console.WriteLine("  leap: the shot {0}, dragged from {1:0} to {2:0} px", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), d0, d1);
        Check(pack.All(e => about(lost(e), 25f) && e.StunT > 0f) && d1 < d0 * 0.85f, "on the way down he fires where he'll land: 25, and they're held and dragged in");
        GoreGo(r, 0.2f, at, true);
        Console.WriteLine("  leap: and landing {0}, the heavy {1:0}; {2:0.0} px from the cursor", string.Join(" ", pack.Select(e => lost(e).ToString("0"))), lost(heavy), me.Pos.DistanceTo(at));
        Check(me.Pos.DistanceTo(at) < 6f && pack.All(e => about(lost(e), 80f)) && about(lost(heavy), 80f) && lost(outside) == 0f, "he lands at your cursor for 55 more, and nobody outside is hurt");
        Check(pack.All(Game.Airborne) && !Game.Airborne(heavy) && heavy.Pos.DistanceTo(heavy0) < 3f, "they're thrown up, but not a heavy");
        Check(pack.All(e => e.TargetId == 1) && heavy.TargetId == 1, "and everyone he hit turns on him");
        Check(GorePools(r).Count == 1 && OrbNear(GorePools(r)[0].Radius, Game.ClotPoolRadius, 0.5f), "he leaves a 130 px pool");
        Check(GoreShells(r, 1) == 0, "no shell went off meanwhile");
        GoreGo(r, 0.4f, at);
        Check(g.RedLeapNow < 0f && g.DashT <= 0f && me.Pos.DistanceTo(at) < 8f, "and it's over: he stays where he landed");

        // Its range, the cooldown, another weapon, going down in the middle.
        Check(OrbNear(g.RedLeapSpot(me, me.Pos + new V2(900f, 0f)).DistanceTo(me.Pos), Game.RedLeapFar, 1f), "no farther than 300 px");
        g.Effects.Clear();
        AltPress(r, WeaponAlt.RedLeap, at);
        Check(!g.Effects.Any(x => x.Kind == FxKind.RedLeap), "a second press inside the cooldown does nothing");
        me.HmLeapAt = 0f;
        foreach (var e in g.Enemies.Values) e.Hp = e.MaxHp;
        AltPress(r, WeaponAlt.RedLeap, at);
        GoreGo(r, 0.4f, at);
        me.StunT = 0.5f;
        GoreGo(r, 1.2f, at);
        Check(pack.All(e => lost(e) == 0f), "a stun in the air ends it: no blows");
        me.HmLeapAt = 0f; me.StunT = 0f;
        me.Weapon = Defs.WeaponOf(WeaponId.LeechTendrils);
        AltPress(r, WeaponAlt.RedLeap, at);
        Check(me.HmLeapAt == 0f, "with another weapon the Red Leap does nothing");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
