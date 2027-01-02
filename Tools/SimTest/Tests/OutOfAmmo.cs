using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Twin Rifle's second variant, Out of Ammo (OutOfAmmo.cs).
static partial class Program
{
    /// Nothing is shot. Holding Fire runs Pin and Carve (Cross Cut, Rifle Jab, Pincer, Carve, Boot): the rifles pick one enemy up, it's carved and kicked into the ones
    /// behind; a heavy one is only hurt; a stun or a parry lets go. Each rifle swats one bullet and recovers (two at once, the third leaks). Alt is the Mincer:
    /// cuts, swats everything, throws them out at its end, then a cooldown. The other screen sees it.
    static void OutOfAmmoTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Gunner", Role.Dps, 5, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.OutOfAmmo, "the Soldier DPS's fifth pick is Out of Ammo (" + me.Weapon.Id + ")");
        Check(Defs.WeaponCount(Role.Dps, Kit.Soldier) == 4 && Defs.Weapon(Role.Dps, Kit.Soldier, 3).Id == WeaponId.DoubleBarrel, "it has no lobby key of its own (the Twin Rifle's Variants window offers it)");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        V2 from = new V2(400f, 450f), aimAt = new V2(700f, 450f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<EnemyType, V2, Enemy> Foe = (type, at) => { var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f; return d; };
        var moves = new List<int>();
        int lastSeq = me.AmmoSeq;
        bool holdFire = false, parry = false;
        Action<float, bool, V2?> Step = (secs, alt, pin) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                if (pin != null) foreach (var e in g.Enemies.Values) e.Pos = pin.Value;
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aimAt, Fire = holdFire, Parry = parry, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                if (me.AmmoSeq != lastSeq) { lastSeq = me.AmmoSeq; moves.Add(me.AmmoMove); }
            }
        };
        Action Fresh = () => { holdFire = parry = false; Step(1f, false, null); queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); moves.Clear(); };
        const float Whole = 12f + 14f + 10f + 7f * 4f + 26f;
        Fresh();

        // Nothing moves until you fire, and one click is one Cross Cut, which dazes.
        var dummy = Dummy(new V2(from.X + 60f, from.Y));
        Step(1f, false, dummy.Pos);
        Check(moves.Count == 0 && dummy.Hp == dummy.MaxHp, "nothing is hit until you fire");
        holdFire = true; Step(0.1f, false, dummy.Pos); holdFire = false; Step(0.15f, false, dummy.Pos);
        Check(dummy.DazeT > 0f || dummy.DazeImmuneT > 0f, "a cut dazes the enemy");
        Step(1.5f, false, dummy.Pos);
        Check(moves.Count == 1 && moves[0] == 1 && Math.Abs(dummy.MaxHp - dummy.Hp - 12f) < 0.5f, "one click is one Cross Cut (" + string.Join(",", moves) + ", " + (dummy.MaxHp - dummy.Hp).ToString("0") + ")");

        // Fire held on a big one: the five beats in turn, all the damage, never lifted or moved.
        Fresh();
        var heavy = Foe(EnemyType.RiotCaptain, new V2(from.X + 70f, from.Y));
        heavy.T2 = 99f;  // (none of its own moves: its shield charge runs off mid-string)
        V2 stood = heavy.Pos; bool lifted = false;
        holdFire = true;
        float took = -1f;
        for (int f = 0; f < 1.74f / dt; f++) { Step(dt, false, null); lifted |= heavy.AirT > 0f || heavy.Pos.DistanceTo(stood) > 3f; }
        took = heavy.MaxHp - heavy.Hp;
        holdFire = false;
        Check(!g.Bullets.Values.Any(b => b.Owner == 1), "nothing is shot");
        Check(moves.Take(5).SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "holding Fire runs Cross Cut, Rifle Jab, Pincer, Carve, Boot (" + string.Join(",", moves) + ")");
        Check(Math.Abs(took - Whole) < 1f, "the whole string deals " + took.ToString("0") + " (" + Whole.ToString("0") + ")");
        Check(!lifted, "a heavy one is hurt but neither lifted nor moved");

        // On a grunt: the rifles pick it up in front of you, hold it through the Carve, and the Boot sends it into the ones behind.
        Fresh();
        var grunt = Foe(EnemyType.Grunt, new V2(from.X + 62f, from.Y));
        var back = Foe(EnemyType.Grunt, new V2(from.X + 165f, from.Y + 6f)); var far = Foe(EnemyType.Grunt, new V2(from.X + 165f, from.Y + 170f));
        holdFire = true;
        while (moves.Count == 0 || moves.Last() < 3) Step(dt, false, null);
        holdFire = false;  // (let go as the rifles shut: it finishes by itself)
        bool seen = false, held = false, harmless = true; float drift = 0f;
        for (int f = 0; f < 0.62f / dt; f++)
        {
            Step(dt, false, null);
            if (me.AmmoGrab != grunt.Id || me.AmmoMove != 4 || me.AmmoT < 0.1f) continue;
            held = true; seen |= client.Game.Players[1].AmmoGrab == grunt.Id;
            drift = Math.Max(drift, grunt.Pos.DistanceTo(from + new V2(Game.AmmoHoldOut + grunt.Radius, 0f)));
            harmless &= grunt.AirT > 0f && grunt.StunT > 0f;
        }
        Check(held && drift < 5f, "the Pincer picks one up and holds it in front of you (" + drift.ToString("0.0") + " px off)");
        Check(harmless, "off the floor and harmless");
        Check(seen, "the other screen sees who is held");
        Step(1f, false, null);
        Check(moves.SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "once they have someone the string goes on to the Boot by itself (" + string.Join(",", moves) + ")");
        Check(me.AmmoGrab == 0 && grunt.Pos.X - from.X > 170f, "the Boot sends it flying (" + (grunt.Pos.X - from.X).ToString("0") + " px out)");
        Check(back.Hp < back.MaxHp && back.Pos.DistanceTo(new V2(from.X + 165f, from.Y + 6f)) > 20f, "and it bowls over the one behind (" + (back.MaxHp - back.Hp).ToString("0") + ")");
        Check(far.Hp == far.MaxHp, "but not one it never met");
        Check(client.Game.Players[1].AmmoSeq == me.AmmoSeq, "the other screen sees the beats");

        // A stun, and a parry, let go of who's held.
        foreach (bool stun in new[] { true, false })
        {
            Fresh();
            grunt = Foe(EnemyType.Grunt, new V2(from.X + 62f, from.Y));
            holdFire = true;
            for (int f = 0; f < 3f / dt && me.AmmoGrab == 0; f++) Step(dt, false, null);
            bool had = me.AmmoGrab == grunt.Id;
            holdFire = false;
            if (stun) me.StunT = 0.4f; else parry = true;
            Step(0.1f, false, null);
            me.StunT = 0f;
            Check(had && me.AmmoGrab == 0 && me.AmmoMove == 0, (stun ? "a stun" : "a parry") + " lets go of who's held (" + had + ", " + me.AmmoGrab + ", " + me.AmmoMove + ")");
            Step(0.5f, false, null);
            Check(grunt.AirT <= 0f, "and it's back on the floor");
        }

        // An enemy behind you is not in the way.
        Fresh();
        var behind = Dummy(new V2(from.X - 60f, from.Y));
        holdFire = true; Step(1.7f, false, behind.Pos); holdFire = false;
        Check(behind.Hp == behind.MaxHp, "an enemy behind you is left alone");

        // Swats: three bullets at once, one per rifle, the third leaks until a rifle has recovered.
        g.Enemies.Clear(); g.Bullets.Clear(); me.AmmoSwatCdL = me.AmmoSwatCdR = 0f;
        Dummy(new V2(1300f, 200f));  // (a wave with nobody left clears the bullets)
        Action<V2> Bullet = at => shoot.Invoke(g, new object[] { (byte)10, at, new V2(-1f, 0f) * 40f, 0f, 3f, 5f, 0, false, 0f });
        Bullet(new V2(from.X + 50f, from.Y - 20f)); Bullet(new V2(from.X + 50f, from.Y + 20f)); Bullet(new V2(from.X + 55f, from.Y));
        int before = g.Bullets.Values.Count(b => Defs.IsEnemyShot(b.Kind));
        Step(dt * 2f, false, null);
        int after = g.Bullets.Values.Count(b => Defs.IsEnemyShot(b.Kind));
        Check(before == 3 && after == 1, "each rifle swats one bullet: 3 -> " + after);
        Check(me.SwatSeqL > 0 && me.SwatSeqR > 0, "both rifles swung");
        Step(0.7f, false, null);
        Check(g.Bullets.Values.Count(b => Defs.IsEnemyShot(b.Kind)) == 0, "a rifle that has recovered swats the next");

        // Alt, the Mincer: everything round you cut, every bullet in reach swatted, and thrown out as it stops.
        Fresh(); me.AmmoCd = 0f;
        var a = Foe(EnemyType.Grunt, new V2(from.X + 55f, from.Y - 30f)); var b2 = Dummy(new V2(from.X - 50f, from.Y + 35f));
        for (int i = 0; i < 6; i++) { float ang = i * 1.0472f; Bullet(from + V2.FromAngle(ang) * 60f); }
        Step(dt * 4f, true, null);
        Check(me.AmmoSpin > 0f, "Alt starts the Mincer");
        Check(!g.Bullets.Values.Any(b => Defs.IsEnemyShot(b.Kind)), "it swats every bullet in reach, however many");
        Step(1.24f, false, null);
        float cut = b2.MaxHp - b2.Hp, near = a.Pos.DistanceTo(from);
        Check(Math.Abs(cut - 6f * Game.AmmoSpinDamage) < 1f && near - a.Radius < Game.AmmoSpinRadius, "six cuts in 1.2 s, and they're still in it (" + cut.ToString("0") + ", " + near.ToString("0") + " px)");
        Step(0.5f, false, null);
        Check(Math.Abs(b2.MaxHp - b2.Hp - cut - Game.AmmoLastDamage) < 1f, "its last blow is the big one (" + (b2.MaxHp - b2.Hp - cut).ToString("0") + ")");
        Check(a.Pos.DistanceTo(from) > near + 120f, "and throws them out (" + a.Pos.DistanceTo(from).ToString("0") + " px)");
        Check(me.AmmoSpin == 0f && me.AmmoCd > 3f, "it ends, and Alt cools down (" + me.AmmoCd.ToString("0.0") + " s)");
        Step(dt * 4f, true, null);
        Check(me.AmmoSpin == 0f, "Alt does nothing while it cools down");
    }
}
