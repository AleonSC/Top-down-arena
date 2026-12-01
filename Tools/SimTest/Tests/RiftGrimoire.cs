using System;
using System.Linq;
using Arena;

// The DPS Arcanist's Rift Orb (RiftOrb.cs) and Grimoire (Grimoire.cs), weapons 2 and 3 (Docs/Arcanist.md).
static partial class Program
{
    static void RiftGrimoireTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);

        Check(Defs.Weapon(Role.Dps, Kit.Arcanist, 1).Id == WeaponId.RiftOrb && Defs.Weapon(Role.Dps, Kit.Arcanist, 2).Id == WeaponId.Grimoire
            && !Defs.WeaponGap(Role.Dps, Kit.Arcanist, 1) && !Defs.WeaponGap(Role.Dps, Kit.Arcanist, 2), "the DPS Arcanist's weapons 2 and 3: Rift Orb and Grimoire");

        // --- Rift Orb ---
        {
            int port = nextPort++;
            var host = HostAs(new Session { AutoStart = 1, StartWave = 3 }, port, false, "Arc", Role.Dps, 1, 0, Kit.Arcanist);
            var g = host.Game;
            host.StartMatch();
            for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
            g.Bot = false;
            var me = g.Players[1];
            Check(me.Weapon.Id == WeaponId.RiftOrb, "a DPS Arcanist can pick the Rift Orb");
            g.DevSetGod(1, true);
            V2 mePos = new V2(500f, 450f), aim = new V2(800f, 450f);
            bool fire = false, alt = false;
            Action<float> step = secs =>
            {
                for (int f = 0; f < secs / dt; f++)
                {
                    me.Pos = mePos;
                    foreach (var e in g.Enemies.Values) e.FireT = 99f;
                    host.Poll();
                    g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt });
                }
            };
            Func<EnemyType, V2, Enemy> make = (type, at) =>
            {
                var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
                e.Hp = e.MaxHp = 5000f; e.SpawnT = 0f; e.FireT = 99f; e.Pos = e.Disp = at;
                return e;
            };
            Func<int> orbs = () => g.Zones.Values.Count(z => z.Kind == ZoneKind.RiftOrb && z.Owner == 1 && z.T > 0f);

            g.Enemies.Clear();
            var a = make(EnemyType.Grunt, aim + new V2(45f, 0f));
            var b = make(EnemyType.Grunt, aim + new V2(-20f, 50f));
            fire = true; step(0.05f); fire = false;
            var orb = g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.RiftOrb);
            Check(orb != null && orb.Radius <= Game.RiftFlyR + 0.1f && orb.Pos.DistanceTo(aim) > 100f, "Fire lobs an orb toward the cursor");
            step(1f);
            Check(orb.Landed && orb.Pos.DistanceTo(aim) < 1f && orb.Radius >= Game.RiftR - 0.1f, "it lands at the cursor and opens into a " + Game.RiftR + " px well");
            float hp0 = a.Hp;
            var walker = make(EnemyType.Grunt, aim + new V2(-70f, 0f));  // on your side of it, walking at you
            step(1f);
            Check(walker.Pos.DistanceTo(aim) < 40f, "it pulls regular enemies in, even ones walking away (70 to " + walker.Pos.DistanceTo(aim).ToString("0") + " px)");
            Check(a.Hp < hp0 - 4f, "and grinds them (" + (hp0 - a.Hp).ToString("0") + " in a second)");
            Check(orb.Aim >= 3f, "the well counts the enemies inside (" + orb.Aim + ")");

            // Alt collapses it: 25 + 6 per enemy caught.
            float ha = a.Hp, hb = b.Hp;
            alt = true; step(dt); alt = false; step(0.1f);
            Check(orbs() == 0 && ha - a.Hp >= Game.RiftBurstDmg + 2 * Game.RiftBurstPer - 0.5f && hb - b.Hp >= Game.RiftBurstDmg - 0.5f,
                "Alt collapses it: " + (ha - a.Hp).ToString("0") + " to each of the two caught");

            // The cap: two out at once; a third shot collapses the oldest.
            fire = true;
            step(2f);  // shots at 0, 0.9 and 1.8 s
            fire = false;
            step(0.05f);
            Check(orbs() == Game.RiftMax, "two orbs out at once (" + orbs() + " after three shots)");

            // Its time runs out: a weaker collapse.
            step(Game.RiftTime + 1.2f);
            Check(orbs() == 0, "the orbs collapse on their own when their time runs out");

            // Heavy enemies are slowed, not pulled; bosses are left be.
            g.Enemies.Clear();
            var brute = make(EnemyType.Gatekeeper, aim + new V2(40f, 0f));
            fire = true; step(0.05f); fire = false;
            step(0.9f);
            Check(brute.SlowT > 0f && brute.KnockLeft.Length < 1f, "a heavy enemy in the well is slowed, not pulled (slow " + brute.SlowT.ToString("0.00") + ", knock " + brute.KnockLeft.Length.ToString("0.0") + ", at " + brute.Pos.DistanceTo(aim).ToString("0") + ")");
        }

        // --- Grimoire ---
        {
            int port = nextPort++;
            var host = HostAs(new Session { AutoStart = 1, StartWave = 3 }, port, false, "Arc", Role.Dps, 2, 0, Kit.Arcanist);
            var g = host.Game;
            host.StartMatch();
            for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
            g.Bot = false;
            var me = g.Players[1];
            Check(me.Weapon.Id == WeaponId.Grimoire, "a DPS Arcanist can pick the Grimoire");
            g.DevSetGod(1, true);
            V2 mePos = new V2(500f, 450f), aim = new V2(700f, 450f);
            bool fire = false, alt = false;
            Action<float> step = secs =>
            {
                for (int f = 0; f < secs / dt; f++)
                {
                    me.Pos = mePos;
                    foreach (var e in g.Enemies.Values) e.FireT = 99f;
                    host.Poll();
                    g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt });
                }
            };
            Func<EnemyType, V2, Enemy> make = (type, at) =>
            {
                var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
                e.Hp = e.MaxHp = 5000f; e.SpawnT = 0f; e.FireT = 99f; e.Pos = e.Disp = at;
                return e;
            };
            g.Enemies.Clear();
            step(0.5f);
            var book = g.GrimoireOf(me);
            Check(book != null && Game.GrimoirePage(book) == Game.GrBolt && book.Pos.DistanceTo(me.Pos) < 40f, "a Grimoire floats at your shoulder, open at the Bolt");

            // Bolt: pierces two enemies in a line.
            Func<float, V2> onLine = u => V2.Lerp(book.Pos, aim, u);  // the Bolt flies from the book to the cursor
            var e1 = make(EnemyType.Grunt, onLine(0.45f));
            var e2 = make(EnemyType.Grunt, onLine(0.85f));
            fire = true; step(dt); fire = false; step(0.4f);
            Check(e1.Hp < e1.MaxHp - 10f && e2.Hp < e2.MaxHp - 10f, "the Bolt pierces through both enemies in its line");
            Check(Game.GrimoirePage(book) == Game.GrArc, "then the book turns to the Chain arc");

            // Chain arc: the enemy at the cursor, then jumps.
            g.Enemies.Clear();
            var c1 = make(EnemyType.Grunt, aim);
            var c2 = make(EnemyType.Grunt, aim + new V2(80f, 0f));
            var c3 = make(EnemyType.Grunt, aim + new V2(160f, 0f));
            var far = make(EnemyType.Grunt, aim + new V2(0f, 400f));
            step(0.3f);
            fire = true; step(dt); fire = false; step(0.05f);
            Check(c1.Hp < c1.MaxHp - 10f && c2.Hp < c2.MaxHp - 10f && c3.Hp < c3.MaxHp - 10f && far.Hp >= far.MaxHp,
                "the Chain arc hits the enemy at the cursor and jumps to two more nearby, not one far off");
            Check(Game.GrimoirePage(book) == Game.GrNova, "then the Nova");

            // Nova: everything round you.
            g.Enemies.Clear();
            var n1 = make(EnemyType.Grunt, mePos + new V2(60f, 0f));
            var n2 = make(EnemyType.Grunt, mePos + new V2(-50f, 30f));
            var nFar = make(EnemyType.Grunt, mePos + new V2(300f, 0f));
            step(0.3f);
            fire = true; step(dt); fire = false; step(0.05f);
            Check(n1.Hp < n1.MaxHp - 10f && n2.Hp < n2.MaxHp - 10f && nFar.Hp >= nFar.MaxHp && n1.Pos.DistanceTo(mePos) > 60f,
                "the Nova hits and shoves everything round you, not beyond");
            Check(Game.GrimoirePage(book) == Game.GrBolt, "and the book is back at the Bolt");

            // Alt holds the page: Fire repeats it at 60%.
            alt = true; step(dt); alt = false; step(0.3f);
            Check(Game.GrimoireHeld(book), "Alt holds the open page");
            g.Enemies.Clear();
            var h1 = make(EnemyType.Grunt, onLine(0.6f));
            fire = true; step(dt); fire = false; step(0.4f);
            float held = h1.MaxHp - h1.Hp;
            Check(Game.GrimoirePage(book) == Game.GrBolt && Math.Abs(held - me.Weapon.Damage * me.Stats.DmgMult * Game.GrHeldMult) < 2f,
                "a held page stays open, at 60% damage (" + held.ToString("0.0") + ")");
            alt = true; step(dt); alt = false; step(0.05f);
            Check(!Game.GrimoireHeld(book), "Alt again lets it go");
        }
    }
}
