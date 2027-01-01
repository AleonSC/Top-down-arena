using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Ninja DPS's fourth weapon, the Nunchaku: two stances (Nunchaku.cs, NunchakuMotion.cs).
static partial class Program
{
    /// Storm's chain lands what NunchakuMotion.cs says, the Thunderclap stuns and throws up, and it starts over; Alt is the Rotor into the Windmill (off the
    /// floor, over them, seen by the other screen), whose wheels hurt at rest and send small shots back while it stands and through every step but Long Link's
    /// slam; its chain shoves (Gate) and drags in (Crosswind); Alt back is Hammerfall, and every counted shot flies out again as it lands; with the move
    /// cooling down Alt only changes stance; the parry and the switch take back what hasn't landed; Iron Links; the extra projectile's wave.
    static void NunchakuTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Chucks", Role.Dps, 3, 0, Kit.Ninja);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Nunchaku && Defs.WeaponCount(Role.Dps, Kit.Ninja) == 4, "the Ninja DPS's fourth key is the Nunchaku (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f);
        bool held = true;  // (the Ninja is put back where it was every tick)
        Func<EnemyType, V2, Enemy> Foe = (kind, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { kind, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                if (held) me.Pos = from;
                queue.Clear(); me.Hp = me.MaxHp;
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = me.Pos + new V2(400f, 0f), Fire = fire && f < 2, WeaponAction = alt && f < 3 } : new PlayerInput()); }
            }
        };
        Action Clear = () => { g.Enemies.Clear(); g.Bullets.Clear(); };
        Action Press = () => { me.FireCd = 0f; Step(dt * 2f, true, false); };
        Action<int, int> Ready = (stance, step) => { me.NunStance = (byte)stance; me.Combo = me.Combo & ~7 | step; me.ComboT = 1f; me.NunT = 99f; };  // (the next press is this step)
        Action Cooled = () => { me.NunRotorCd = me.NunFallCd = me.NunSwitchCd = 0f; foreach (var f in new[] { "nunSwitchLocalCd", "nunRotorLocalCd", "nunFallLocalCd" }) typeof(Game).GetField(f, flags).SetValue(g, 0f); };
        float mult = me.Stats.DmgMult;
        queue.Clear(); Clear();

        // both chains: each press the next step, its hits landing when and for what NunchakuMotion.cs says, and the first again after the last
        for (int stance = 0; stance < 2; stance++)
        {
            Ready(stance, 0);
            var steps = stance == 0 ? NunchakuMotion.Storm : NunchakuMotion.Windmill;
            for (int k = 0; k < NunchakuMotion.Steps; k++)
            {
                Clear();
                var d = Foe(EnemyType.Brute, from + new V2(90f, 0f));
                Press();
                Check(Game.NunStepOf(me.Combo) == k + 1 && me.NunCode == NunchakuMotion.Code(stance, k), "press " + (k + 1) + " is " + steps[k].Name);
                float early = steps[k].Hits[0].At - 0.06f;
                Step(early, false, false);
                Check(d.Hp == d.MaxHp, steps[k].Name + " hasn't landed yet at " + early.ToString("0.00") + " s");
                Step(steps[k].Dur - early - dt * 3f, false, false);
                float took = d.MaxHp - d.Hp, want = 20f * steps[k].Hits.Sum(h => h.Mult) * mult;
                Check(Math.Abs(took - want) < 1f, steps[k].Name + " deals " + want.ToString("0") + " to an enemy 90 px ahead (" + took.ToString("0.#") + ")");
            }
            Clear();
            Press();
            Check(Game.NunStepOf(me.Combo) == 1, "after " + steps[3].Name + " the chain starts over");
            Step(NunchakuMotion.Steps + Game.NunChainWindow, false, false);
            Press();
            Check(Game.NunStepOf(me.Combo) == 1, "and after a second without a step, too");
            Step(0.7f, false, false);
        }
        Check(g.Effects.Any(e => e.Kind == FxKind.NunStep && (int)Math.Round(e.Radius) == 108), "each step is sent as FxKind.NunStep (Buzzsaw: id 1, code 8)");

        // the Thunderclap stuns and throws up; Gate shoves; Crosswind drags in
        Ready(0, 3); Clear();
        var grunt = Foe(EnemyType.Grunt, from + new V2(90f, 20f));
        Press(); Step(0.45f, false, false);
        Check(grunt.StunT > 0f && grunt.AirT > 0f, "the Thunderclap stuns and throws up (" + grunt.StunT.ToString("0.00") + " s)");
        Step(1.5f, false, false);
        Ready(1, 1); Clear();
        grunt = Foe(EnemyType.Grunt, from + new V2(105f, 20f));
        float was = grunt.Pos.DistanceTo(from);
        Press(); Step(0.6f, false, false);
        Check(grunt.Pos.DistanceTo(from) > was + 50f, "Gate shoves them away (" + was.ToString("0") + " -> " + grunt.Pos.DistanceTo(from).ToString("0") + " px)");
        Ready(1, 2); Clear();
        grunt = Foe(EnemyType.Grunt, from + new V2(-20f, 135f));
        var brute = Foe(EnemyType.Gnomon, from + new V2(-130f, 0f));
        was = grunt.Pos.DistanceTo(from);
        Press(); Step(0.8f, false, false);
        Check(grunt.Pos.DistanceTo(from) < was - 40f && grunt.Pos.DistanceTo(from) > Game.NunPullStop, "Crosswind drags them in (" + was.ToString("0") + " -> " + grunt.Pos.DistanceTo(from).ToString("0") + " px)");
        Check(brute.Pos.DistanceTo(from) > 125f, "but not a heavy (" + brute.Pos.DistanceTo(from).ToString("0") + ")");
        Step(1f, false, false);

        // Alt: the Rotor, off the floor and over them, into the Windmill, which the other screen sees
        Ready(0, 0); Clear(); Cooled();
        float speed = me.Speed;
        Foe(EnemyType.Brute, from + new V2(60f, 0f));
        var under = Foe(EnemyType.Brute, from + new V2(112f, 60f));
        held = false;
        Step(0.3f, false, true);
        Check(me.NunStance == 1 && me.NunCode == 12, "Alt is the Rotor into the Windmill (code " + me.NunCode + ")");
        Check(me.InvulnT > 0f, "nothing touches you up there");
        Step(0.4f, false, false);
        Check(me.Pos.X > from.X + 90f, "it carries you over them (" + (me.Pos.X - from.X).ToString("0") + " px)");
        Step(0.4f, false, false);
        Check(under.Hp < under.MaxHp, "and hits round where it lands");
        held = true;
        Check(Math.Abs(me.Speed - speed * Game.NunGuardSlow) < 0.5f, "you move at 75% in the Windmill (" + me.Speed.ToString("0") + " of " + speed.ToString("0") + ")");
        Step(dt * 3f, false, false);
        Check(client.Game.Players[1].NunStance == 1, "the other screen sees the stance");

        // the wheels at rest hurt and shove what touches them, each enemy once every NunDiscGap
        Clear();
        V2 wheel = Game.NunWheelAt(from, me.Aim, NunchakuMotion.Rest[0]), by = wheel + new V2(30f, 10f);
        grunt = Foe(EnemyType.Grunt, by);
        Step(dt * 2f, false, false);
        float first = grunt.MaxHp - grunt.Hp;
        Check(Math.Abs(first - 20f * Game.NunDiscMult * mult) < 0.5f, "an enemy touching a wheel takes 6 (" + first.ToString("0.#") + ")");
        Step(0.2f, false, false);
        Check(grunt.Pos.DistanceTo(wheel) > by.DistanceTo(wheel) + 10f, "and is shoved out from it (" + by.DistanceTo(wheel).ToString("0") + " -> " + grunt.Pos.DistanceTo(wheel).ToString("0") + " px)");
        grunt.Pos = by;
        Step(Game.NunDiscGap * 0.5f, false, false);
        grunt.Pos = by;
        Step(Game.NunDiscGap * 0.7f, false, false);
        float twice = grunt.MaxHp - grunt.Hp;
        Check(twice > first * 1.5f && twice < first * 2.5f, "it's hit again after " + Game.NunDiscGap + " s, not every tick (" + twice.ToString("0.#") + ")");

        // the wheels send shots back, one count each, standing and through the chain
        Clear();
        Foe(EnemyType.Brute, from + new V2(330f, 0f));  // (something for them to fly at)
        me.NunSwats = 0;
        Func<V2, Bullet> Shot = at => (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + at, new V2(-60f, 0f), 0f, 2f, 5f, 0, false, 0f });
        var b = Shot(new V2(60f, 15f));
        Step(dt * 3f, false, false);
        Check(!g.Bullets.ContainsKey(b.Id) && me.NunSwats == 1, "a small shot hitting a wheel is sent back (counted: " + me.NunSwats + ")");
        Check(g.Bullets.Values.Any(x => x.Owner == 1), "as the Ninja's own shot");
        Step(dt * 3f, false, false);
        Check(client.Game.Players[1].NunSwats == 1, "the other screen sees the count");
        var tries = new[] { new { K = 0, At = 0.3f, By = new V2(75f, 6f) }, new { K = 1, At = 0.3f, By = new V2(115f, 20f) }, new { K = 2, At = 0.5f, By = new V2(-60f, 30f) }, new { K = 3, At = 0.3f, By = new V2(-50f, -50f) } };
        foreach (var t in tries)
        {
            Ready(1, t.K); g.Bullets.Clear(); me.NunSwats = 0;
            Press(); Step(t.At, false, false);
            b = Shot(t.By);
            Step(dt * 2f, false, false);
            Check(!g.Bullets.ContainsKey(b.Id) && me.NunSwats == 1, NunchakuMotion.Windmill[t.K].Name + " keeps the guard up");
        }
        Step(0.35f, false, false);
        b = Shot(new V2(40f, 10f));
        Step(dt * 2f, false, false);
        Check(g.Bullets.ContainsKey(b.Id), "the opening: Long Link's slam lets shots through");
        Step(1f, false, false);

        // Alt back: Hammerfall, and all the counted shots fly out as it lands
        Clear(); Cooled();
        var hit = Foe(EnemyType.Brute, from + new V2(70f, 0f));
        Foe(EnemyType.Brute, from + new V2(-260f, 120f));
        me.NunSwats = 5;
        Step(0.4f, false, true);
        Check(me.NunStance == 0 && me.NunCode == 4 && Math.Abs(me.Speed - speed) < 0.5f, "Alt back is Hammerfall into the Storm, full speed");
        Check(me.NunSwats == 0 && me.NunVolley == 5 && g.Bullets.Count == 0, "the counted shots wait for its landing");
        var bolts = new HashSet<int>();
        for (int i = 0; i < 24; i++)
        {
            Step(dt, false, false);
            foreach (var x in g.Bullets.Values) if (x.Owner == 1) bolts.Add(x.Id);
        }
        Check(bolts.Count == 5 && me.NunVolley == 0, "then each flies out as a bolt (" + bolts.Count + ")");
        Check(hit.MaxHp - hit.Hp >= 20f * 1.8f * mult, "and Hammerfall lands (" + (hit.MaxHp - hit.Hp).ToString("0") + ")");
        Step(0.6f, false, false);

        // with the moves cooling down, Alt only changes stance (and still throws the shots, at once)
        Check(me.NunFallCd > 2f && me.NunRotorCd == 0f, "each way's move cools down by itself (Hammerfall: " + me.NunFallCd.ToString("0.0") + " s left)");
        Clear();
        int count = me.NunCount;
        me.NunRotorCd = 2f;
        typeof(Game).GetField("nunRotorLocalCd", flags).SetValue(g, 2f);
        Step(dt * 4f, false, true);
        Check(me.NunStance == 1 && me.NunCount == count, "while the Rotor cools down Alt only changes stance");
        Step(0.35f, false, false);
        me.NunSwats = 3;
        Step(0.15f, false, true);
        Check(me.NunStance == 0 && me.NunCount == count && g.Bullets.Values.Count(x => x.Owner == 1) == 3, "and the way back throws the counted shots at once");
        Step(1f, false, false);

        // the parry and the switch take back what hasn't landed
        Ready(0, 3); Clear();
        hit = Foe(EnemyType.Brute, from + new V2(80f, 0f));
        Press(); Step(0.2f, false, false);
        typeof(Game).GetMethod("ResetNunChain", flags).Invoke(g, new object[] { me });
        Step(0.5f, false, false);
        Check(Game.NunStepOf(me.Combo) == 0 && hit.Hp == hit.MaxHp, "raising the parry resets the chain: the Thunderclap never lands");

        // the chain's small steps: on the spot only, and up to a foe's body
        Ready(0, 2); Clear(); held = false; me.Pos = from;
        Press(); Step(0.9f, false, false);
        Check(me.Pos.X > from.X + 35f && me.Pos.X < from.X + 56f, "the Drumroll walks over them (" + (me.Pos.X - from.X).ToString("0") + " px)");
        held = true; Step(0.6f, false, false);

        // Iron Links: wider wheels, harder bolts; the extra projectile: one more wave after a finisher
        var links = Upgrades.All.First(u => u.Name == "Iron Links");
        Check(links.Weapons != null && links.Weapons.Contains(WeaponId.Nunchaku), "Iron Links is a Nunchaku card");
        float bolt = Game.NunVolleyDamage(me);
        links.Apply(me.Stats);
        Check(Math.Abs(Game.NunWide(me) - 1.25f) < 0.01f && Math.Abs(Game.NunVolleyDamage(me) - bolt - 3f) < 0.01f, "with Iron Links the wheels are 25% wider and each bolt deals 3 more");
        Ready(0, 3); Clear();
        hit = Foe(EnemyType.Brute, from + new V2(90f, 0f));
        typeof(Game).GetMethod("PlayNun", flags).Invoke(g, new object[] { me, 3, 0f, 1f, 1 });
        Step(1f, false, false);
        Check(Math.Abs(hit.MaxHp - hit.Hp - 20f * 4.1f * (1f + 0.6f * Game.LaunchMult)) < 2f, "+1 projectile: a second wave after the Thunderclap, at 60%, on them while they're up (" + (hit.MaxHp - hit.Hp).ToString("0") + ")");
    }
}
