using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The DPS Ninja's Shuriken: Skipping Stars (Core/SkipStars.cs) and the Great Star you ride (Core/GreatStar.cs; Docs/ShurikenRework.md).
static partial class Program
{
    /// Fire: a throw's first hit and its skips, who it goes to, the third throw's two stars that come home, the card and extra projectiles. Alt: the stance, drawing
    /// by hand, the ride along the route and home (what it cuts, for how much, how it throws them, touch), a boss under it, every way off, and a guest riding.
    static void ShurikenTest(float dt)
    {
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var cg = s[1].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var volley = typeof(Game).GetMethod("FireVolley", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        V2 from = new V2(500f, 450f), aimAt = new V2(900f, 450f), guestAt = new V2(300f, 750f);
        me.Weapon = Defs.WeaponOf(WeaponId.Shuriken);
        me.Kit = Kit.Ninja;
        bool pin = true, pinGuest = true, god = true;
        Func<EnemyType, V2, Enemy> put = (type, rel) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, from + rel, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        PlayerInput mine = new PlayerInput(), theirs = new PlayerInput();
        Action<float> play = secs =>
        {
            for (int f = 0, n = Math.Max(1, (int)Math.Round(secs / dt)); f < n; f++)
            {
                if (pin) me.Pos = from;
                if (pinGuest) cg.Me.Pos = guestAt;
                if (god) { me.Hp = me.MaxHp; g.Players[2].Hp = g.Players[2].MaxHp; }
                queue.Clear();
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; if (e.Hp < 1000f && e.MaxHp < 1e5f) e.Hp = 0f; }
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? mine : theirs); }
            }
        };
        Action clear = () =>
        {
            mine = new PlayerInput { AimAt = aimAt }; theirs = new PlayerInput { AimAt = aimAt };
            pin = pinGuest = god = true;
            play(1.4f);
            g.Enemies.Clear(); g.Bullets.Clear();
            play(0.1f);
            g.Enemies.Clear();
        };
        Func<Enemy, float> lost = e => 1e5f - e.Hp;
        Func<float, float, bool> near = (got, should) => Math.Abs(got - should) < 0.02f * should + 0.05f;
        float dmg = me.Weapon.Damage * me.Stats.DmgMult, half = dmg * Game.SkipStarShare;
        Action<int> fire = extra => volley.Invoke(g, new object[] { me, 0f, extra });

        // --- Skipping Stars
        clear();
        var a = put(EnemyType.Brute, new V2(200f, 0f));
        var b = put(EnemyType.Brute, new V2(330f, 90f));
        var c = put(EnemyType.Brute, new V2(450f, 0f));
        var farOff = put(EnemyType.Brute, new V2(200f, -350f));
        fire(0);
        var star = g.Bullets.Values.First(x => x.Kind == Defs.SkipStar);
        play(0.1f);
        float drift = 0f;
        bool seen = false;
        for (int f = 0; f < 120 && g.Bullets.ContainsKey(star.Id); f++)
        {
            play(dt);
            Bullet copy;
            if (cg.Bullets.TryGetValue(star.Id, out copy)) { seen = true; drift = Math.Max(drift, copy.Pos.DistanceTo(star.Pos)); }
        }
        Console.WriteLine("  a throw at three: {0:0.0}, {1:0.0}, {2:0.0}; out of reach {3:0.0}; client's copy off by {4:0} px at most", lost(a), lost(b), lost(c), lost(farOff), drift);
        Check(near(lost(a) + lost(b) + lost(c), dmg + Game.SkipStarSkips * half) && lost(a) >= dmg * 0.98f && near(lost(b), half * 2f) | near(lost(b), half) && near(lost(c), half) | near(lost(c), half * 2f) && lost(farOff) == 0f,
            "a star hits the first enemy for 24, then skips three times for 12, to those not hit yet first, and never farther than its reach");
        Check(!g.Bullets.ContainsKey(star.Id) && seen && drift < 90f, "the star is gone after its last skip, and the other screen's copy goes the same way");

        // Alone, a star has nobody to skip to; the third throw in a row is two that come home, cutting once more on the way.
        clear();
        a = put(EnemyType.Brute, new V2(200f, 0f));
        fire(0); play(0.35f);
        int first = g.Bullets.Count;
        float one = lost(a);
        fire(0); play(0.35f);
        float two = lost(a) - one;
        fire(0);
        int twins = g.Bullets.Values.Count(x => x.Kind == Defs.SkipStarTwin);
        var catches = new HashSet<Effect>();
        for (int f = 0; f < 90; f++) { play(dt); catches.UnionWith(g.Effects.Where(x => x.Kind == FxKind.StarCatch)); }
        float third = lost(a) - one - two;
        Console.WriteLine("  alone: {0:0.0}, {1:0.0}, then {2} stars for {3:0.0}; {4} left in the air", one, two, twins, third, g.Bullets.Count);
        Check(near(one, dmg) && near(two, dmg) && first == 0 && twins == 2 && near(third, 2f * (dmg + half)) && g.Bullets.Count == 0,
            "alone it takes a throw's 24 each; the third throw is two stars that cut it going and coming back to the hand");
        Check(catches.Count == 2, "both stars are caught (" + catches.Count + ")");
        fire(0);
        bool again = g.Bullets.Values.Any(x => x.Kind == Defs.SkipStar);
        play(Game.SkipStarRest + 0.2f);
        fire(0); fire(0);  // (the same tick: one throw, as with Barrage)
        bool rested = g.Bullets.Values.Count(x => x.Kind == Defs.SkipStar) == 2;
        play(0.3f); fire(0);
        bool second = g.Bullets.Values.All(x => x.Kind != Defs.SkipStarTwin);
        Check(again && rested && second, "the three throws start over after the third, and after a rest");

        // Extra projectiles and the card.
        int plain = Game.StarSkipsOf(me, false, 0);
        Check(plain == 3 && Game.StarSkipsOf(me, true, 0) == 5 && Game.StarSkipsOf(me, false, 2) == 7, "an extra projectile is two more skips");
        clear();
        a = put(EnemyType.Brute, new V2(200f, 0f));
        fire(1); play(0.6f);
        Check(near(lost(a), dmg * (1f + Game.SkipExtra)), "... and 25% more damage (" + lost(a).ToString("0.0") + ")");

        // A shield takes it.
        clear();
        var shield = put(EnemyType.Shielder, new V2(200f, 0f));
        shield.Facing = MathX.Pi;
        fire(0); play(0.4f);
        Check(g.Bullets.Count == 0, "a star that meets a shield is stopped or spent there");

        // --- The stance
        Func<Bullet> great = () => g.Bullets.Values.FirstOrDefault(x => x.Kind == Defs.GreatStar && x.Owner == me.Id);
        Action alt = () => { mine.WeaponAction = true; play(dt); mine.WeaponAction = false; play(0.35f); };
        clear();
        alt();
        bool on = me.StarStance == 1, sees = cg.Players[1].StarStance == 1;
        alt();
        bool offAgain = me.StarStance == 0;
        alt();
        Check(on && sees && offAgain && me.StarStance == 1, "Alt swaps between the skipping stars and the Great Star, on every screen");

        // --- Drawn by hand and ridden: up and over, then back along the floor
        float big = dmg * Game.GreatStarMult;
        a = put(EnemyType.Brute, new V2(140f, -140f));     // on the way out, a little to one side
        var heavy = put(EnemyType.Brute, new V2(330f, -140f));
        var home = put(EnemyType.Brute, new V2(200f, 6f));  // only on the straight way home
        farOff = put(EnemyType.Brute, new V2(200f, 200f));
        V2 aAt = a.Pos;
        pin = false;
        Action<V2[]> draw = pts =>
        {
            V2 at = me.Pos;
            mine.Fire = true;
            foreach (var q in pts)
            {
                V2 to = from + q;
                for (int n = Math.Max(1, (int)(at.DistanceTo(to) / 18f)), i = 1; i <= n; i++) { mine.AimAt = at + (to - at) * (i / (float)n); play(dt); }
                at = to;
            }
            mine.Fire = false;
        };
        draw(new[] { new V2(60f, -120f), new V2(400f, -120f), new V2(400f, 0f) });
        int points = g.GreatStarRoute.Count;
        bool none = great() == null && g.Bullets.Count == 0;
        play(dt * 2f);
        bool off = g.RidingStar && great() != null;
        Check(points >= 10 && none && off, "in the stance, holding Fire draws the route (" + points + " points) and letting go sets off on the star");
        float route = 120f * 1.118f + 340f + 120f, time = 0f, apart = 0f, top = 0f, right = 0f;
        bool rode = false, back = false;
        while (great() != null && time < 6f)
        {
            play(dt); time += dt;
            if (great() != null) apart = Math.Max(apart, great().Pos.DistanceTo(me.Pos));
            top = Math.Min(top, me.Pos.Y - from.Y); right = Math.Max(right, me.Pos.X - from.X);
            Bullet copy = cg.Bullets.Values.FirstOrDefault(x => x.Kind == Defs.GreatStar);
            rode |= cg.Players[1].StarRiding && copy != null && copy.Pos.CloserThan(cg.Players[1].Disp, 30f);
            List<V2> line; float gone, outLen;
            back |= cg.StarRideOf(1, out line, out gone, out outLen) && gone > outLen;
        }
        float want = (route + 400f) / Game.StarRideSpeed;
        Console.WriteLine("  the ride: {0:0.00} s (the route and home at {1} px/s: {2:0.00}), up to {3:0},{4:0}; on the way out {5:0.0} and {6:0.0}, home {7:0.0}, off it {8:0.0}; a was thrown {9:0} px; star off its rider by {10:0} px",
            time, Game.StarRideSpeed, want, right, top, lost(a), lost(heavy), lost(home), lost(farOff), a.Pos.DistanceTo(aAt), apart);
        Check(Math.Abs(time - want) < 0.35f && Math.Abs(top + 120f) < 8f && Math.Abs(right - 400f) < 8f && me.Pos.CloserThan(from, 6f) && !g.RidingStar, "you ride the whole route and home to where you stood");
        Check(near(lost(a), big) && near(lost(heavy), big) && near(lost(home), big * Game.GreatStarBackShare) && lost(farOff) == 0f, "it cuts everyone on the route for 60 and on the way home for 30");
        Check(apart < 12f && rode && back, "every screen keeps the star under its rider, and knows when they turn home");

        // A light enemy goes up and off to the side it was on; its touch doesn't hurt the rider.
        clear();
        pin = false;
        var light = put(EnemyType.Grunt, new V2(200f, -12f));
        V2 was = light.Pos;
        draw(new[] { new V2(300f, 0f) });
        god = false;
        me.Hp = me.MaxHp; me.InvulnT = 0f;
        float hp = me.Hp, air = 0f;
        for (int f = 0; f < 50; f++) { play(dt); air = Math.Max(air, light.AirT); }
        Console.WriteLine("  a grunt: {0:0.00} s in the air, moved {1:0},{2:0}; the rider lost {3:0.0}", air, light.Pos.X - was.X, light.Pos.Y - was.Y, hp - me.Hp);
        Check(air > 0.15f && light.Pos.Y < was.Y - 12f && near(lost(light), big), "a light enemy is thrown up and off to its own side");
        Check(me.Hp >= hp, "an enemy the rider touches doesn't hurt them");

        // Alt hops off early: no stance switch, the star back in the hand, and a short wait before the next.
        clear();
        pin = false;
        draw(new[] { new V2(300f, 0f) });
        play(0.3f);
        bool riding = g.RidingStar;
        mine.WeaponAction = true; play(dt); mine.WeaponAction = false; play(dt * 3f);
        float hopped = me.Pos.X - from.X;
        Check(riding && !g.RidingStar && great() == null && me.StarStance == 1 && hopped > 60f && hopped < 250f, "Alt hops off where you are (" + hopped.ToString("0") + " px out), still in the stance");
        clear();
        pin = false;
        draw(new[] { new V2(300f, 0f) });
        play(0.3f);
        int dodges = g.Dodges;
        mine.Dodge = true; play(dt); mine.Dodge = false; play(dt * 3f);
        Check(!g.RidingStar && great() == null && g.Dodges == dodges, "so does Dodge, which isn't spent on it");
        clear();
        pin = false;
        draw(new[] { new V2(300f, 0f) });
        play(0.3f);
        me.StunT = 0.5f; play(dt * 3f);
        Check(!g.RidingStar && great() == null, "a stun ends the ride");
        me.StunT = 0f;
        clear();
        pin = false;
        draw(new[] { new V2(300f, 0f) });
        play(0.3f);
        me.Pos += new V2(0f, 120f); play(dt * 3f);
        Check(!g.RidingStar && great() == null, "so does anything that takes you off the line");

        // A click: straight out and back.
        clear();
        pin = false;
        mine.AimAt = from + new V2(5f, 0f); mine.Fire = true; play(dt); mine.Fire = false;
        right = 0f; time = 0f;
        do { play(dt); time += dt; right = Math.Max(right, me.Pos.X - from.X); } while (great() != null && time < 6f);
        Check(Math.Abs(right - Game.GreatStarStraight) < 8f && me.Pos.CloserThan(from, 6f), "a click rides " + right.ToString("0") + " px straight at the cursor and home");

        // A boss: you go through it, cutting again and again while you're on it.
        clear();
        pin = false;
        var boss = put(EnemyType.Warden, new V2(300f, 0f));
        boss.MaxHp = boss.Hp = 1e5f;
        boss.Facing = 0f;
        V2 bossAt = boss.Pos;
        mine.AimAt = from + new V2(5f, 0f); mine.Fire = true; play(dt); mine.Fire = false;
        right = 0f; time = 0f;
        do { boss.Pos = bossAt; boss.Hp = Math.Min(boss.Hp, 1e5f); play(dt); time += dt; right = Math.Max(right, me.Pos.X - from.X); } while (great() != null && time < 6f);
        Console.WriteLine("  a boss: {0:0.0} there and back, {1:0} px out", lost(boss), right);
        Check(Math.Abs(right - Game.GreatStarStraight) < 8f, "a boss's body doesn't stop the ride");

        // --- A guest rides
        clear();
        mine = new PlayerInput { AimAt = aimAt };
        foreach (var x in new[] { g.Players[2], cg.Players[2] }) { x.Weapon = Defs.WeaponOf(WeaponId.Shuriken); x.Kit = Kit.Ninja; x.StarStance = 1; }
        play(0.3f);
        a = put(EnemyType.Brute, guestAt + new V2(200f, 0f) - from);
        pinGuest = false;
        theirs.Fire = true;
        for (int i = 0; i < 20; i++) { theirs.AimAt = guestAt + new V2(15f * (i + 1), 0f); play(dt); }
        theirs.Fire = false;
        play(dt * 2f);
        bool guestRides = cg.RidingStar;
        right = 0f; time = 0f;
        bool hostSees = false;
        do { play(dt); time += dt; right = Math.Max(right, cg.Me.Pos.X - guestAt.X); hostSees |= g.Players[2].StarRiding; } while ((cg.RidingStar || g.GreatStarOut(2)) && time < 6f);
        float gbig = Defs.WeaponOf(WeaponId.Shuriken).Damage * g.Players[2].Stats.DmgMult * Game.GreatStarMult;
        play(0.2f);
        Console.WriteLine("  a guest: out {0:0} px and home in {1:0.00} s; it cut {2:0.0}", right, time, lost(a));
        Check(guestRides && hostSees && Math.Abs(right - 292f) < 10f && cg.Me.Pos.CloserThan(guestAt, 6f) && lost(a) >= gbig * 1.45f, "a guest rides the route and home, and the host does the cutting");
        Check(!cg.GreatStarOut(2) && !g.GreatStarOut(2), "and the star is back in their hand on both screens");
        foreach (var x in s) x.Leave("");
    }
}
