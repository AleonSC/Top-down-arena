using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// Launching (Core/Launch.cs, Docs/Height.md): heavy moves that throw enemies up in the air, and shoves into walls inside the arena (Core/Knock.cs).
static partial class Program
{
    static void LaunchTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game; var cg = s[1].Game;
        g.DevSetGod(2, true);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var hurt = typeof(Game).GetMethod("HurtEnemy", bf);
        var knock = typeof(Game).GetMethod("KnockEnemy", bf);
        var launch = typeof(Game).GetMethod("Launch", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Hp = me.MaxHp;
        V2 S = new V2(500f, 500f), aimAt = S + new V2(300f, 0f);
        Func<EnemyType, V2, Enemy> Foe = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<Enemy, float, float> Hit = (e, dmg) => { float hp = e.Hp; hurt.Invoke(g, new object[] { e, dmg, 1 }); return hp - e.Hp; };
        Func<Enemy, float, bool, bool> Up = (e, t, again) => { float left = e.AirT; launch.Invoke(g, new object[] { e, t, again }); return e.AirT > left; };
        Action Clear = () => { foreach (var e in new List<Enemy>(g.Enemies.Values)) g.Enemies.Remove(e.Id); g.Bullets.Clear(); };
        var heard = new List<Sfx>();
        Action each = null;
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < (int)Math.Round(secs / dt); f++)
            {
                queue.Clear();
                me.Pos = S; g.Players[2].Pos = new V2(1300f, 800f);
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = aimAt, Fire = fire, WeaponAction = alt && f < 2 } : new PlayerInput()); }
                foreach (var c in g.Sounds) heard.Add(c.Sfx);
                g.Sounds.Clear();
                each?.Invoke();
            }
        };

        // --- The rule.
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Knight, 0);
        Clear();
        var a = Foe(EnemyType.Grunt, S + new V2(0f, 200f));
        float ground = Hit(a, 100f);
        heard.Clear();
        Check(Up(a, Game.LaunchAir, false) && a.StunT >= Game.LaunchAir && Game.AirHeight(a) < 0.01f, "a launch throws a Grunt up for 0.7 s, stunned, from the floor");
        Check(Math.Abs(Hit(a, 100f) - ground * 1.25f) < 0.1f, "a player's hit on it in the air does +25%");
        Check(!Up(a, 2f, false), "it can't be launched again while it's up");
        float top = 0f, was = 0f, jump = 0f, cTop = 0f, cJump = 0f, cWas = 0f, apart = 0f;
        V2 at0 = a.Pos;
        each = () =>
        {
            float h = Game.AirHeight(a); top = Math.Max(top, h); jump = Math.Max(jump, Math.Abs(h - was)); was = h;
            Enemy c;
            float ch = cg.Enemies.TryGetValue(a.Id, out c) ? Game.AirHeight(c) : 0f;
            cTop = Math.Max(cTop, ch); cJump = Math.Max(cJump, Math.Abs(ch - cWas)); cWas = ch;
            apart = Math.Max(apart, Math.Abs(h - ch));
        };
        Step(0.75f, false, false);
        Check(!Game.Airborne(a) && was == 0f && top > 35f && top < 50f && jump < 4.5f && a.Pos.CloserThan(at0, 1f), "it rises " + top.ToString("0") + " px and comes down smoothly where it was");
        Step(0.2f, false, false);
        each = null;
        Check(cTop > 35f && cJump < 9f && cWas == 0f && apart < 20f, "the other player's game draws the same rise (" + cTop.ToString("0") + " px, never more than " + apart.ToString("0") + " px apart)");
        Check(heard.Count(x => x == Sfx.EnemyLaunch) == 1, "with one launch sound");
        Check(Math.Abs(Hit(a, 100f) - ground) < 0.1f, "back on the floor it takes the usual damage");
        Check(!Up(a, Game.LaunchAir, false), "just landed, it can't go up again");
        Check(Up(a, 0.5f, true), "except by a Blood Brawler's string");
        Step(0.25f, false, false);
        float half = Game.AirHeight(a);
        Check(Up(a, 0.8f, true) && Math.Abs(Game.AirHeight(a) - half) < 0.01f && half > 20f, "which throws it up again from the height it's at");
        Step(0.85f, false, false);
        Step(Game.LaunchRest + 0.05f, false, false);
        Check(Up(a, Game.LaunchAir, false), "1.5 s after landing it can be launched again");
        var heavy = Foe(FirstEnemy(d => d.Heavy && !d.IsBoss), S + new V2(-250f, 0f));
        var egg = Foe(EnemyType.HiveEgg, S + new V2(-250f, 200f));
        var boss = Foe(EnemyType.Warden, S + new V2(500f, -200f));
        Check(!Up(heavy, 1f, true) && !Up(egg, 1f, true) && !Up(boss, 1f, true), "a Heavy, an egg and a boss stay down");

        // Touching: an airborne enemy doesn't hurt whoever stands under it; on the floor it does.
        Clear();
        var bite = Foe(FirstEnemy(d => d.Melee && !d.Heavy && !d.IsBoss && d.Contact > 0f && d.Speed > 0f), S);
        Up(bite, 0.7f, false);
        me.Hp = me.MaxHp; me.InvulnT = 0f; me.MeleeGraceT = 0f;
        Step(0.5f, false, false);
        Check(me.Hp >= me.MaxHp - 0.01f, "an enemy in the air doesn't hurt by touch (" + bite.Def.Name + ")");
        Step(1.2f, false, false);
        Check(me.Hp < me.MaxHp, "back on the floor it does");
        g.DevSetGod(1, true);

        // --- The weapons. The most air time each enemy got, and whether anything was hit in the air.
        Func<Enemy, Func<bool>, float, bool, float> Air = (e, stop, secs, fire) =>
        {
            float most = 0f;
            each = () => most = Math.Max(most, e.AirMax * (Game.Airborne(e) ? 1f : 0f));
            for (float t = 0f; t < secs && (stop == null || !stop()); t += dt)
                Step(dt, fire, false);
            each = null;
            return most;
        };
        Action<Role, int> Wield = (role, slot) => { Clear(); me.Weapon = Defs.Weapon(role, Kit.Knight, slot); me.Combo = 0; me.ComboT = 0f; me.FireCd = 0f; Step(0.5f, false, false); };
        Wield(Role.Tank, 0);
        a = Foe(EnemyType.Grunt, S + new V2(120f, 0f));
        heavy = Foe(FirstEnemy(d => d.Heavy && !d.IsBoss), S + new V2(120f, 60f));
        Step(0.1f, true, false);
        float tap = Air(a, null, 0.6f, false);
        a.Pos = S + new V2(120f, 0f);
        Step(3f, true, false);
        float hp0 = heavy.Hp;
        float full = Air(a, null, 0.6f, false);
        Check(me.Weapon.Id == WeaponId.Warhammer && tap == 0f && full == Game.LaunchAir && heavy.Hp < hp0 && !Game.Airborne(heavy),
            "the Warhammer: a full charge throws them up, a tap doesn't, and a Heavy only takes the hit (" + tap + ", " + full + ")");

        Wield(Role.Healer, 0);
        a = Foe(EnemyType.Grunt, S + new V2(95f, 0f));
        int upAt = 0;
        for (int f = 0; f < 240 && upAt == 0; f++)
        {
            Step(dt, true, false);
            a.Pos = S + new V2(95f, 0f); a.KnockLeft = V2.Zero;
            if (Game.Airborne(a)) upAt = me.Combo & 7;
        }
        Check(me.Weapon.Id == WeaponId.Quarterstaff && upAt == 3, "the Quarterstaff's third step, the Lantern Slam, throws them up (step " + upAt + ")");

        // The Greatsword: Fire held through the ten steps; Full Moon throws it up and the Eclipse lands on it there.
        Wield(Role.Dps, 1);
        a = Foe(EnemyType.Grunt, S + new V2(80f, 0f));
        var ups = new List<string>();
        bool airHit = false;
        float last = a.Hp, air = 0f;
        for (int f = 0; f < 900 && !airHit; f++)
        {
            bool wasUp = Game.Airborne(a);
            Step(dt, true, false);
            a.Pos = S + new V2(80f, 0f); a.KnockLeft = V2.Zero;
            var move = Game.GreatMoveOf(me.GreatStep);
            if (!wasUp && Game.Airborne(a)) { ups.Add(move.ToString()); air = a.AirMax; }
            airHit |= wasUp && last - a.Hp > me.Weapon.Damage * 4f;
            last = a.Hp;
        }
        Check(me.Weapon.Id == WeaponId.Greatsword && ups.Count == 1 && ups[0] == "FullMoon" && airHit, "the Greatsword: only Full Moon throws them up (" + string.Join(", ", ups) + ", " + air + " s), and the Eclipse after it catches them in the air");

        // The Arc Knuckles: the last blow of each stance's chain.
        Wield(Role.Dps, 3);
        a = Foe(EnemyType.Grunt, S + new V2(120f, 0f));
        me.KnuckleMove = 7;
        Step(0.6f, true, false);
        float quake = Air(a, null, 0.6f, false);
        Clear();
        a = Foe(EnemyType.Grunt, S + new V2(120f, 0f));
        Step(0.5f, false, true);
        me.KnuckleChain = 5;
        Step(2f * dt, true, false);
        float rocket = Air(a, null, 0.7f, false);
        Check(me.Weapon.Id == WeaponId.ArcKnuckles && quake == Game.LaunchAir && rocket == Game.LaunchAir, "the Arc Knuckles: the Quake Punch and the Rocket Punch throw them up (" + quake + ", " + rocket + ")");

        // --- Bots go for one in the air, in reach, before a nearer one.
        Clear();
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0);
        var near = Foe(EnemyType.Grunt, S + new V2(120f, 0f));
        var up = Foe(EnemyType.Grunt, S + new V2(-150f, 0f));
        var targets = typeof(Game).GetMethod("BotTargets", bf);
        Func<Enemy> Shoots = () => { var o = new object[] { me, null, null }; targets.Invoke(g, o); return o[1] == o[2] ? (Enemy)o[1] : null; };
        var before = Shoots();
        Up(up, 0.7f, false);
        Check(before == near && Shoots() == up, "a bot turns to the one in the air");

        // --- Shoves: a wall inside the arena hurts like the arena's edge.
        Clear();
        var layout = g.Layout; bool rooms = g.RoomsUp;
        g.RoomsUp = cg.RoomsUp = false;
        var wall = new Solid { Pos = new V2(800f, 450f), HW = 25f, HH = 150f };
        var walls = Layouts.Add("LaunchWall", "", EdgeGates.Open, new List<Solid> { wall }, new List<LayoutCrate>());
        g.Layout = walls;
        S = wall.Pos + new V2(-300f, 0f);
        float r = Defs.Get(EnemyType.Grunt).Radius;
        Func<V2, V2, float> Shove = (from, push) =>
        {
            Clear();
            var e = Foe(EnemyType.Grunt, from);
            e.CageT = 9f;  // (it doesn't walk)
            knock.Invoke(g, new object[] { e, push });
            Step(0.4f, false, false);
            a = e;
            return e.MaxHp - e.Hp;
        };
        V2 face = new V2(wall.Pos.X - wall.HW - r, wall.Pos.Y);
        float inner = Shove(face - new V2(20f, 0f), new V2(200f, 0f));
        bool stopped = Math.Abs(a.Pos.X - face.X) < r * 0.4f && a.KnockLeft.LengthSq == 0f;
        float graze = Shove(face + new V2(0f, -wall.HH + 20f), new V2(6f, 60f));
        float open = Shove(face - new V2(80f, 0f), new V2(-50f, 0f));
        g.Layout = LayoutId.Open;
        V2 edgeAt = new V2(g.ArenaMin.X + r + 20f, wall.Pos.Y);
        float edge = Shove(edgeAt, new V2(-200f, 0f));
        g.Layout = walls;
        Check(inner > Game.WallSlamBase && stopped && Math.Abs(inner - edge) < 3f, "a shove into a wall inside the arena hurts like its edge (" + inner.ToString("0.0") + " and " + edge.ToString("0.0") + ") and stops there");
        Check(graze == 0f && open == 0f, "one along the wall, or into the open, does nothing (" + graze.ToString("0.0") + ")");
        g.Layout = layout; g.RoomsUp = cg.RoomsUp = rooms;
    }
}
