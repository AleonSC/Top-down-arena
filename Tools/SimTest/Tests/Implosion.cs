using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The DPS Hemomancer's Implosion (Implosion.cs): Collapse stages, the implosion, Hemorrhage.
static partial class Program
{
    /// Clicks on one enemy land Collapse stages 1-4 for 12, 18, 26, 36 (as ratios of the first); another enemy starts over; the
    /// stages hold, then drop one at a time; the 5th click holds the enemy (stunned) while others are pulled in, then blasts it
    /// (110) and those round it (50, thrown back), not a far one; the other screen sees the stage and the blast. Hemorrhage spends
    /// a charge (none left: nothing), cuts it (25) and every enemy close round it (30), with bleed, not a far one; 8 thorns + 2 a
    /// stage; each Implosion click gives a charge back, up to 2.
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
        Check(me.Weapon.Id == WeaponId.Implosion && me.HemoCharges == Game.HemoMax, "the Hemomancer DPS's second key is the Implosion, Hemorrhage's charges full (" + me.Weapon.Id + ", " + me.HemoCharges + ")");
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
        Action<Enemy> Press = e => Step(0.5f, On(e), true, false);  // (a click, then wait out the 0.45 s between them)
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // Stages 1-4 ramp
        var a = Dummy(EnemyType.Brute, from + new V2(300f, 0f));
        var hits = new List<float>();
        for (int k = 0; k < 4; k++)
        {
            float before = Lost(a);
            Press(a);
            hits.Add(Lost(a) - before);
        }
        float d1 = hits[0];
        Console.WriteLine("  stages: {0}", string.Join(", ", hits.Select(h => h.ToString("0.0"))));
        Check(me.ClTarget == a.Id && me.ClStage == 4 && d1 > 0f, "four clicks on an enemy build Collapse to stage 4 (" + me.ClStage + ")");
        Check(Math.Abs(hits[1] / d1 - 1.5f) < 0.02f && Math.Abs(hits[2] / d1 - 26f / 12f) < 0.02f && Math.Abs(hits[3] / d1 - 3f) < 0.02f,
            "each stage hits harder: 12, 18, 26, 36");
        Step(dt * 3f, On(a), false, false);
        Check(client.Game.Players[1].ClStage == 4 && client.Game.Players[1].ClTarget == a.Id, "the other screen sees the stage and its enemy");

        // Another enemy starts over; going back starts over too
        var b = Dummy(EnemyType.Brute, from + new V2(300f, -200f));
        Press(b);
        Check(me.ClTarget == b.Id && me.ClStage == 1, "a click on another enemy starts over at stage 1 there");
        Press(a);
        Check(me.ClTarget == a.Id && me.ClStage == 1, "and back on the first, stage 1 again");

        // Holding, then dropping one at a time
        Press(a);
        Step(Game.ClHold - 0.6f, On(a), false, false);
        bool held = me.ClStage == 2;
        Step(0.1f + Game.ClDecay * 0.5f, On(a), false, false);  // (a click, then 0.5 s and 0.9 s: 1.4 s since it)
        bool dropped = me.ClStage == 1;
        Step(Game.ClDecay, On(a), false, false);
        Check(held && dropped && me.ClStage == 0 && me.ClTarget == 0, "stages hold " + Game.ClHold + " s, then drop one every " + Game.ClDecay + " s");
        b.Hp = 0f;

        // The implosion
        var near = Dummy(EnemyType.Grunt, a.Pos + new V2(0f, 110f));
        var far = Dummy(EnemyType.Grunt, a.Pos + new V2(0f, -330f));
        for (int k = 0; k < 4; k++)
            Press(a);
        float aBefore = Lost(a), nearBefore = Lost(near), gap0 = near.Pos.DistanceTo(a.Pos);
        Step(dt * 2f, On(a), true, false);
        Step(Game.ImplodeFall * 0.8f, On(a), false, false);
        float gapMid = near.Pos.DistanceTo(a.Pos);
        bool stunned = a.StunT > 0f, quiet = Lost(a) - aBefore < 0.01f;
        Step(Game.ImplodeFall * 0.4f + 0.1f, On(a), false, false);
        float blast = Lost(a) - aBefore, area = Lost(near) - nearBefore;
        Console.WriteLine("  implosion: target {0:0.0} ({1:0.00}x), near {2:0.0} ({3:0.00}x), pulled {4:0} px, far {5:0.0}", blast, blast / d1, area, area / d1, gap0 - gapMid, Lost(far));
        Check(stunned && quiet && gap0 - gapMid > 25f, "the 5th click holds it while the others are pulled in (" + (gap0 - gapMid).ToString("0") + " px)");
        Check(Math.Abs(blast / d1 - Game.ImplodeBlastMult) < 0.05f && Math.Abs(area / d1 - Game.ImplodeAreaMult) < 0.05f && Lost(far) < 0.01f,
            "then the blast: 110 to it, 50 round it, nothing far off");
        Check(near.Pos.DistanceTo(a.Pos) > gapMid + 10f && me.ClStage == 0, "the blast throws them back and Collapse starts over");
        Check(client.Game.Effects.Any(x => x.Kind == FxKind.ImplosionBlast) || g.Effects.Any(x => x.Kind == FxKind.ImplosionBlast), "the implosion's effect plays");

        // Hemorrhage
        Step(0.3f, On(a), false, false);
        me.HemoCharges = 0;
        float a0 = Lost(a);
        Step(dt * 3f, On(a), false, true);
        Check(Math.Abs(Lost(a) - a0) < 0.01f, "Hemorrhage with no charge does nothing");
        Press(a);
        Check(me.HemoCharges == 1, "an Implosion click gives a charge back");
        Press(a); Press(a); Press(a);
        Check(me.HemoCharges == Game.HemoMax, "up to " + Game.HemoMax);
        near.Pos = a.Pos + new V2(55f, 0f);
        far.Pos = a.Pos + new V2(0f, -330f);
        near.BleedT = far.BleedT = a.BleedT = 0f;
        float aH = Lost(a), nH = Lost(near), fH = Lost(far);
        g.Effects.Clear();
        Step(dt * 3f, On(a), false, true);
        var fx = g.Effects.FirstOrDefault(x => x.Kind == FxKind.Hemorrhage);
        float cutA = Lost(a) - aH, cutN = Lost(near) - nH;
        Console.WriteLine("  hemorrhage: target {0:0.0} ({1:0.00}x), near {2:0.0} ({3:0.00}x), thorns {4}", cutA, cutA / d1, cutN, cutN / d1, fx == null ? 0 : fx.Pos2.X);
        Check(me.HemoCharges == Game.HemoMax - 1 && fx != null && Math.Abs(fx.Pos2.X - (Game.HemoSpikes + Game.HemoPerStage * 4)) < 0.1f, "Hemorrhage spends a charge: 8 thorns + 2 for each of the 4 stages");
        Check(cutA / d1 > Game.HemoHitMult - 0.05f && a.BleedT > 0f && Math.Abs(cutN / d1 - Game.HemoSpikeMult) < 0.1f && near.BleedT > 0f && Lost(far) - fH < 0.01f,
            "it cuts the enemy (25) and those close round it (30), both bleeding, not a far one");

        s[0].Leave(""); s[1].Leave("");
    }
}
