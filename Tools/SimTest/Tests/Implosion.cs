using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The DPS Hemomancer's Implosion: Blood Moons (Core/Implosion.cs) and its Alt, Dead Weight (Core/DeadWeight.cs).
static partial class Program
{
    /// Three presses on one enemy each hook a moon out of it (22), which cuts an enemy it passes once (12); another enemy starts over; the moons hold, then
    /// go one by one. The fourth press holds it while the others are pulled in, lands the three (18 each) and blasts: 90 to it, 55 round it, thrown up, not
    /// a far one; an extra projectile takes the blast to one more. Dead Weight: everyone in the circle goes up, a walker-in too, not a Heavy; then 90 and 40 to
    /// each, no Fire meanwhile, and not again for its cooldown. The other screen sees all of it.
    static void ImplosionTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Bleeder", Role.Dps, 1, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true);
        g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Implosion && me.Moons == 0, "the Hemomancer DPS's second key is the Implosion (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f);
        Func<EnemyType, V2, Enemy> Dummy = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Action<float, Func<V2>, bool, bool> Step = (secs, cursor, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Speed = 0f; }
                V2 at = cursor();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = at, Fire = fire && f < 2, WeaponAction = alt && f < 2 } : new PlayerInput()); }
            }
        };
        Func<Enemy, Func<V2>> On = e => () => e.Pos;
        Func<Enemy, float> Lost = e => e.MaxHp - e.Hp;
        Action<Enemy> Press = e => Step(0.5f, On(e), true, false);  // (a press, then wait out the time between them)
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // Three moons, each hooked a moment after its press
        var a = Dummy(EnemyType.Brute, from + new V2(300f, 0f));
        Step(0.05f, On(a), true, false);
        float early = Lost(a);
        Step(0.45f, On(a), false, false);
        float d1 = Lost(a);
        Check(early < 0.01f && d1 > 0f && me.MoonFoe == a.Id && me.Moons == 1, "a press hooks a moon out of the enemy, " + Game.BloodMoonHook + " s later (" + d1.ToString("0.0") + ")");
        var near = Dummy(EnemyType.Grunt, a.Pos + new V2(0f, a.Radius + 40f));
        var far = Dummy(EnemyType.Grunt, a.Pos + new V2(0f, -330f));
        Press(a); Press(a);
        float cuts = Lost(near) / d1 / Game.BloodMoonCut;
        Check(Math.Abs(Lost(a) / d1 - 3f) < 0.02f && me.Moons == 3, "three presses, three moons, the same from each (" + (Lost(a) / d1).ToString("0.00") + ")");
        Check(Math.Abs(cuts - Math.Round(cuts)) < 0.02f && cuts > 0.9f && cuts < 3.1f && Lost(far) < 0.01f, "each moon cuts an enemy it passes, once (" + cuts.ToString("0.00") + " cuts), and not one far off");
        Step(dt * 3f, On(a), false, false);
        Check(client.Game.Players[1].Moons == 3 && client.Game.Players[1].MoonFoe == a.Id, "the other screen sees the moons and whose they are");

        // Another enemy starts over; going back starts over too; then they hold, and go one by one
        var b = Dummy(EnemyType.Brute, from + new V2(300f, -200f));
        Press(b);
        Check(me.MoonFoe == b.Id && me.Moons == 1, "a press on another enemy starts over there");
        Press(a);
        Check(me.MoonFoe == a.Id && me.Moons == 1, "and back on the first, one moon again");
        Press(a);
        Step(Game.BloodMoonHold - 0.6f, On(a), false, false);
        bool held = me.Moons == 2;
        Step(0.1f + Game.BloodMoonDrop * 0.5f, On(a), false, false);
        bool dropped = me.Moons == 1;
        Step(Game.BloodMoonDrop, On(a), false, false);
        Check(held && dropped && me.Moons == 0 && me.MoonFoe == 0, "moons stay " + Game.BloodMoonHold + " s, then go one every " + Game.BloodMoonDrop + " s");
        b.Hp = 0f;

        // The fourth press
        Press(a); Press(a); Press(a);
        near.Pos = a.Pos + new V2(0f, 115f);
        g.Effects.Clear();
        float aBefore = Lost(a), nearBefore = Lost(near), gap0 = near.Pos.DistanceTo(a.Pos);
        Step(dt * 2f, On(a), true, false);
        Step(Game.BloodMoonLands[0] - 0.08f, On(a), false, false);
        float gapMid = near.Pos.DistanceTo(a.Pos);
        bool stunned = a.StunT > 0f, quiet = Lost(a) - aBefore < 0.01f;
        Step(Game.ImplodeFall - Game.BloodMoonLands[0] + 0.1f, On(a), false, false);
        float blast = (Lost(a) - aBefore) / d1, area = (Lost(near) - nearBefore) / d1, full = Game.BloodMoonFall * 3f + Game.BloodMoonBlast;
        Console.WriteLine("  the fourth press: target {0:0.00}x, near {1:0.00}x, pulled {2:0} px, far {3:0.0}", blast, area, gap0 - gapMid, Lost(far));
        Check(stunned && quiet && gap0 - gapMid > 25f, "the fourth press holds it while the others are pulled in (" + (gap0 - gapMid).ToString("0") + " px)");
        Check(Math.Abs(blast - full) < 0.05f && Math.Abs(area - Game.BloodMoonArea) < 0.05f && Lost(far) < 0.01f, "then the three moons land (18 each) and it goes off: 90 to it, 55 round it, nothing far off");
        bool up = Game.Airborne(near) && Game.Airborne(a);
        Step(0.3f, On(a), false, false);
        Check(up && near.Pos.DistanceTo(a.Pos) > gapMid + 10f && me.Moons == 0, "both are thrown up and apart, and the chain starts over (" + (near.Pos.DistanceTo(a.Pos) - gapMid).ToString("0") + " px)");
        Check(client.Game.Effects.Any(x => x.Kind == FxKind.BloodMoons && (int)x.Pos2.X == 1 && (int)x.Pos2.Y == a.Id), "the other screen sees them fall");
        Step(2.5f, On(a), false, false);

        // One more projectile: one more enemy takes the blast
        near.Pos = a.Pos + new V2(0f, Game.ImplodeChain - 5f);
        me.MoonFoe = a.Id; me.Moons = 3; me.AimAt = a.Pos;
        nearBefore = Lost(near);
        typeof(Game).GetMethod("FireImplosion", flags).Invoke(g, new object[] { me, me.Stats.DmgMult, 1 });
        typeof(Game).GetMethod("TickImplosion", flags).Invoke(g, new object[] { Game.ImplodeFall + 0.01f });
        Check((Lost(near) - nearBefore) / d1 > Game.BloodMoonBlast * Game.ImplodeChainMult - 0.05f, "an extra projectile: the nearest other enemy takes the blast too, at " + Game.ImplodeChainMult);
        Step(2.5f, On(a), false, false);

        // Dead Weight
        a.Hp = 0f; near.Hp = 0f; far.Hp = 0f;
        Step(0.1f, () => from, false, false);
        V2 c = from + new V2(260f, 0f);
        Func<V2> Spot = () => c;
        var g1 = Dummy(EnemyType.Grunt, c + new V2(-40f, 0f));
        var g2 = Dummy(EnemyType.Grunt, c + new V2(50f, 30f));
        var late = Dummy(EnemyType.Grunt, c + new V2(0f, 220f));
        var big = Dummy(EnemyType.Thunderhead, c + new V2(0f, -60f));
        Step(Game.DeadWeightRise + 0.1f, Spot, false, true);
        Check(Game.Airborne(g1) && Game.Airborne(g2) && g1.StunT > 0f && !Game.Airborne(late) && !Game.Airborne(big), "Dead Weight lifts everyone in the circle off the floor, not a Heavy, nor one outside it");
        late.Pos = c + new V2(0f, 40f);
        Step(0.3f, Spot, true, false);
        Check(Game.Airborne(late) && Lost(g1) < 0.01f && me.Moons == 0, "who comes in goes up too, and you can't fire meanwhile");
        Check(client.Game.Effects.Any(x => x.Kind == FxKind.DeadWeight) && client.Game.Enemies[g1.Id].AirT > 0f, "the other screen sees it");
        Step(Game.DeadWeightFall - Game.DeadWeightRise - 0.4f + 0.05f, Spot, false, false);
        float slam = Lost(g1) / d1;
        Step(Game.DeadWeightCrushAt - Game.DeadWeightFall, Spot, false, false);
        float both = Lost(g1) / d1;
        Console.WriteLine("  dead weight: slam {0:0.00}x, with the crush {1:0.00}x, a Heavy {2:0.00}x, who came late {3:0.00}x", slam, both, Lost(big) / d1, Lost(late) / d1);
        Check(Math.Abs(slam - Game.DeadWeightSlam) < 0.05f && Math.Abs(both - Game.DeadWeightSlam - Game.DeadWeightCrush) < 0.05f && Math.Abs(Lost(late) / d1 - both) < 0.05f && Lost(big) > 0f && !Game.Airborne(g1),
            "it all comes down: 90 to each, then 40 as the floor gives in");
        Step(1f, Spot, false, false);
        float once = Lost(g1);
        Step(2f, Spot, false, true);
        Check(Math.Abs(Lost(g1) - once) < 0.01f, "not again so soon");
        Step(Game.DeadWeightCd - 3.5f, Spot, false, false);
        Step(1.5f, Spot, false, true);
        Check(Lost(g1) > once + 1f, "after " + Game.DeadWeightCd + " s, again");

        s[0].Leave(""); s[1].Leave("");
    }
}
