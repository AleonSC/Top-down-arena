using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Embolus Spears (Assets/Scripts/Core/Weapons/Hemomancer/EmbolusSpears.cs, EmbolusMotion.cs): Crosscast, Clot Rain, Pinwheel, what they cost and give back, the chain, the parry, walls; the Great Embolus.
static partial class Program
{
    static int EsCasts(AltRig r, EsPart part) => r.G.Effects.Count(x => { if (x.Kind != FxKind.EmbolusCast) return false; Game.EsCastOf(x, out _, out EsPart p, out _); return p == part; });

    /// The Alt's key, for a tick.
    static void EsPress(AltRig r, V2 aim)
    {
        r.G.FixedStep(dt0, new PlayerInput { AimAt = aim, WeaponAction = true });
        r.G.Update(dt0);
    }

    static void EmbolusTest(float dt)
    {
        var r = AltRigFor(Role.Dps, Kit.Hemomancer, 3);
        var me = r.Me;
        var g = r.G;
        me.Stats.CritChance = 0f;
        V2 from = r.MePos, aim = from + new V2(230f, 0f);
        r.FriendPos = from + new V2(0f, 380f);
        Func<Enemy, float> lost = e => e.MaxHp - e.Hp;
        float unit = me.Stats.DmgMult;
        Func<float, float, bool> about = (x, want) => x > want * unit * 0.95f && x < want * unit * 1.45f;  // (Blood Price on top)
        Action heal = () => { foreach (var e in g.Enemies.Values) e.Hp = e.MaxHp; me.Hp = me.MaxHp; };
        Check(me.Weapon.Id == WeaponId.EmbolusSpears && me.Weapon.Desc.Contains("Clot Rain") && me.Weapon.Desc.Contains("Alternative Fire: Great Embolus"), "the Hemomancer DPS's fourth key is the Embolus Spears, the chain and the Great Embolus in its description");
        AltPlay(r, 0.4f, false, aim);

        // Where the two go: crossing at the cursor, and never far off it.
        bool cross = true;
        foreach (float d in new[] { 90f, 150f, 230f, 440f })
            for (int s = -1; s <= 1; s += 2)
            {
                float far = EmbolusMotion.CrossFar(d), u = (d - Game.EsHandFwd) / (far - Game.EsHandFwd);
                cross &= EmbolusMotion.CrossAt(V2.Zero, new V2(1f, 0f), d, s, u).DistanceTo(new V2(d, 0f)) < 0.5f && OrbNear(EmbolusMotion.CrossAt(V2.Zero, new V2(1f, 0f), d, s, 1f).X, far, 0.5f);
                for (float x = 0f; x <= 1f; x += 0.05f)
                    cross &= Math.Abs(EmbolusMotion.CrossAt(V2.Zero, new V2(1f, 0f), d, s, x).Y) < 57f;
                cross &= EmbolusMotion.CrossAt(V2.Zero, new V2(1f, 0f), d, s, 1f).Y * s < 0f;
            }
        Check(cross, "both of a Crosscast's spears pass over the cursor, each from its own side to the other");

        // Crosscast.
        var on = AltDummy(r, aim);
        var off = AltDummy(r, from + new V2(100f, 130f));
        var behind = AltDummy(r, from + new V2(-90f, 0f));
        heal();
        AltPlay(r, dt0, true, aim);
        AltPlay(r, 0.1f, false, aim);
        Check(ClientSees(r, FxKind.EmbolusMove) && EsCasts(r, EsPart.CrossL) == 0 && me.Hp >= me.MaxHp - 0.01f, "a press begins the move: nothing thrown or paid yet, and your friend sees it");
        AltPlay(r, 0.12f, false, aim);
        float paid1 = me.MaxHp - me.Hp;
        Check(EsCasts(r, EsPart.CrossL) == 1 && EsCasts(r, EsPart.CrossR) == 0 && OrbNear(paid1, me.MaxHp * 0.06f, 0.5f), "the left one goes first, for 6% of your max health (" + paid1.ToString("0.0") + ")");
        AltPlay(r, 0.3f, false, aim);
        Check(EsCasts(r, EsPart.CrossR) == 1 && ClientSees(r, FxKind.EmbolusCast) && OrbNear(me.MaxHp - me.Hp, me.MaxHp * Game.EsCost, 0.5f), "then the right one: 12% in all");
        float out_ = lost(on);
        Check(about(out_, 84f) && lost(off) == 0f && lost(behind) == 0f, "what's at the cursor takes both, 42 each (" + out_.ToString("0") + "), nobody else");
        AltPlay(r, 0.45f, false, aim);
        Console.WriteLine("  crosscast: out {0:0}, and back {1:0}", out_, lost(on) - out_);
        Check(lost(on) - out_ > 42f * unit * 0.95f && about(lost(on), 168f) && ClientSees(r, FxKind.EmbolusHit), "both tear back through it, 42 each again");
        Check(me.Hp >= me.MaxHp - 0.1f, "and caught, they give the health back");

        // Clot Rain.
        heal();
        var near = FanFoe(r, EnemyType.Grunt, aim + new V2(60f, 40f));
        AltPlay(r, 0.12f, false, aim);
        AltPlay(r, dt0, true, aim);
        AltPlay(r, 0.5f, false, aim);
        Check(EsCasts(r, EsPart.Rain) == 1 && lost(on) == 0f && OrbNear(me.MaxHp - me.Hp, me.MaxHp * Game.EsCost, 0.5f), "the second is the Clot Rain: both hurled up, nothing down yet");
        AltPlay(r, 0.6f, false, aim);
        float stabbed = lost(on);
        Check((stabbed == 0f || about(stabbed, 30f)) && lost(near) < 31f * unit * 1.45f, "one that comes down on somebody is 30, once each (" + stabbed.ToString("0") + ", " + lost(near).ToString("0") + ")");
        float hp0 = me.Hp;
        AltPlay(r, 0.25f, false, aim);
        Console.WriteLine("  clot rain: {0:0} then {1:0}; the grunt {2:0}", stabbed, lost(on) - stabbed, lost(near));
        Check(lost(on) - stabbed > 90f * unit * 0.55f && lost(on) - stabbed < 91f * unit * 1.45f && Game.Airborne(near) && lost(behind) == 0f, "then all of them burst for 90 and throw up who's in it");
        Check(OrbNear(me.Hp - hp0, me.MaxHp * Game.EsBurstHeal * 2f, 0.6f) && ClientSees(r, FxKind.EmbolusBlast), "two in the burst: 8% of your health back (" + (me.Hp - hp0).ToString("0.0") + ")");
        near.Hp = 0f; r.Free.Remove(near);
        int spots = 0;
        for (int n = 16; n <= 40; n += 4)  // (every number of spears: no two in one place, all of them inside)
            for (int i = 0; i < n; i++)
            {
                V2 a = EmbolusMotion.RainSpot(aim, i, n, 100f);
                if (a.DistanceTo(aim) > 100.5f || Enumerable.Range(0, i).Any(j => EmbolusMotion.RainSpot(aim, j, n, 100f).DistanceTo(a) < 14f))
                    spots++;
            }
        Check(spots == 0, "they fall spread out in the circle, whatever their number");

        // Pinwheel.
        heal();
        r.At[on] = from + new V2(140f, 0f);
        AltPlay(r, 0.1f, false, aim);
        for (int f = 0; f < 45 && EsCasts(r, EsPart.Wheel) == 0; f++)
            AltPlay(r, dt0, f < 25, aim);
        Check(EsCasts(r, EsPart.Wheel) == 1, "the third is the Pinwheel");
        AltPlay(r, 0.97f, false, aim);
        Console.WriteLine("  pinwheel: {0:0} ahead, {1:0} behind", lost(on), lost(behind));
        Check(lost(on) >= 28f * 2f * unit * 0.95f && lost(on) <= 28f * 4f * unit * 1.45f && lost(behind) > 0f && lost(off) > 0f, "it hits all round you, the same one more than once");
        Check(me.Hp >= me.MaxHp - 0.1f, "caught, it gives all of its health back");
        r.At[on] = aim;

        // The chain.
        AltPlay(r, 2f, false, aim);
        g.Effects.Clear();
        var casts = new List<EsPart>();
        var seen = new HashSet<Effect>();
        for (int f = 0; f < 60 * 9; f++)
        {
            AltPlay(r, dt0, true, aim);
            foreach (var x in g.Effects)
                if (x.Kind == FxKind.EmbolusCast && seen.Add(x))
                {
                    Game.EsCastOf(x, out _, out EsPart p, out _);
                    casts.Add(p);
                }
        }
        Console.WriteLine("  held: " + string.Join(" ", casts));
        Check(casts.Count >= 8 && casts.Select((p, i) => p == new[] { EsPart.CrossL, EsPart.CrossR, EsPart.Rain, EsPart.Wheel }[i % 4]).All(x => x), "Fire held runs the three over and over");
        AltPlay(r, 3f, false, aim);
        g.Effects.Clear();
        AltPlay(r, 0.5f, true, aim);
        Check(EsCasts(r, EsPart.CrossL) == 1, "left alone for a while, it starts over at the Crosscast");
        AltPlay(r, 2.5f, false, aim);

        // A parry: what hasn't left the hands is taken back.
        var reset = typeof(Game).GetMethod("ResetEmbolus", NonPub);
        heal(); g.Effects.Clear();
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.2f, false, aim);
        reset.Invoke(g, new object[] { me });
        AltPlay(r, 0.9f, false, aim);
        Check(EsCasts(r, EsPart.CrossL) == 1 && EsCasts(r, EsPart.CrossR) == 0 && (me.Combo & 7) == 0 && me.Hp >= me.MaxHp - 0.1f, "a parry keeps the right one in his hand, the left comes back, and the chain starts over");

        // Extra projectiles, and a wall.
        heal(); g.Effects.Clear();
        me.Stats.ExtraShots = 1;
        AltPlay(r, dt0, true, aim); AltPlay(r, 1.05f, false, aim);
        Check(about(lost(on), 168f * 1.2f), "an extra projectile: 20% more (" + lost(on).ToString("0") + ")");
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.5f, false, aim);
        Check(g.Effects.Any(x => { if (x.Kind != FxKind.EmbolusCast) return false; Game.EsCastOf(x, out _, out EsPart p, out int n); return p == EsPart.Rain && n == Game.EsRainSpears + Game.EsExtraRain; }), "and 4 more spears in the rain");
        me.Stats.ExtraShots = 0;
        AltPlay(r, 3f, false, aim);
        V2 was = r.MePos;
        r.MePos = new V2(g.ArenaMax.X - 130f, 450f);
        V2 wall = r.MePos + new V2(300f, 0f);
        AltPlay(r, 0.2f, false, wall);
        g.Effects.Clear();
        AltPlay(r, dt0, true, wall); AltPlay(r, 0.5f, false, wall);
        Check(g.Effects.Where(x => x.Kind == FxKind.EmbolusCast).All(x => x.Color.A < 0.5f) && EsCasts(r, EsPart.CrossL) == 1, "the arena's edge stops them");
        r.MePos = was;
        AltPlay(r, 3f, false, aim);

        // Great Embolus.
        heal(); g.Effects.Clear();
        var front = FanFoe(r, EnemyType.Grunt, from + new V2(150f, 0f));
        var beside = FanFoe(r, EnemyType.Grunt, from + new V2(170f, 26f));
        var heavy = FanFoe(r, EnemyType.Gatekeeper, aim + new V2(20f, -90f));
        V2 heavy0 = heavy.Pos;
        EsPress(r, aim);
        AltPlay(r, 0.8f, false, aim);
        Check(ClientSees(r, FxKind.EmbolusMove) && EsCasts(r, EsPart.Great) == 0 && me.Hp >= me.MaxHp - 0.01f, "the Great Embolus: made over your head first");
        AltPlay(r, 0.5f, false, aim);
        Check(EsCasts(r, EsPart.Great) == 1 && OrbNear(me.MaxHp - me.Hp, me.MaxHp * Game.EsCost, 0.5f) && about(lost(front), 100f) && about(lost(beside), 100f), "hurled through everyone on its way for 100 (" + lost(front).ToString("0") + ")");
        Check(front.Pos.X > aim.X - 40f && Math.Abs(front.Pos.Y - from.Y) < 20f && Math.Abs(beside.Pos.Y - from.Y) > 40f, "who's in front is carried to where it stops, who's beside it thrown aside");
        float f0 = lost(front), h0 = lost(heavy);
        hp0 = me.Hp;
        AltPlay(r, 0.25f, false, aim);
        Console.WriteLine("  great: {0:0} then {1:0}; the heavy {2:0}", f0, lost(front) - f0, lost(heavy) - h0);
        Check(lost(front) - f0 > 130f * unit * 0.55f && lost(front) - f0 < 131f * unit * 1.45f && lost(heavy) > h0 && Game.Airborne(front), "then it blows up for 130 and throws them up");
        Check(heavy.Pos.DistanceTo(heavy0) < 3f && me.Hp >= me.MaxHp - 0.5f && me.Hp > hp0, "a heavy stays put; four in it give all the health back");
        AltPlay(r, 1f, false, aim);
        g.Effects.Clear();
        EsPress(r, aim); AltPlay(r, 1.2f, false, aim);
        Check(EsCasts(r, EsPart.Great) == 0 && g.EsGreatLeft > 5f, "then 10 s to wait");
        AltPlay(r, Game.EsGreatCd - 3.6f, false, aim);
        g.Effects.Clear();
        EsPress(r, aim); AltPlay(r, 0.3f, false, aim);
        reset.Invoke(g, new object[] { me });
        AltPlay(r, 1.5f, false, aim);
        Check(EsCasts(r, EsPart.Great) == 1, "after that, again; a parry on the way doesn't stop it");

        // Burst Vessels.
        float r0 = g.EsBurstRadius(me, EsPart.Rain), r1 = g.EsBurstRadius(me, EsPart.Great);
        Upgrades.All.First(u => u.Name == "Burst Vessels").Apply(me.Stats);
        Check(OrbNear(g.EsBurstRadius(me, EsPart.Rain), r0 * 1.3f, 0.5f) && OrbNear(g.EsBurstRadius(me, EsPart.Great), r1 * 1.3f, 0.5f), "Burst Vessels: both bursts 30% wider");

        // Put away: what's on a cord crumbles.
        AltPlay(r, 1.5f, false, aim);
        heal(); g.Effects.Clear();
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.55f, false, aim);
        float there = lost(on);
        me.Weapon = Defs.WeaponOf(WeaponId.Implosion);
        AltPlay(r, 0.6f, false, aim);
        Check(there > 0f && lost(on) == there && me.Hp < me.MaxHp - 5f, "putting them away crumbles what's out, its health lost");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
