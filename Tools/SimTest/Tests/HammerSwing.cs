using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Warhammer's Swing stance (HammerSwing.cs, HammerSwingMotion.cs).
static partial class Program
{
    /// The motion is continuous and its crossings fall inside the cut; Alt flips to the Swing stance (no charging, the other screen
    /// sees it); the Hook hits the whole front once each and nothing behind, bats sideways; Backhand, then the Millstone hits all
    /// round; the chain starts over after a wait and on the parry; the parry takes back slices still winding up; Alt back to
    /// the Slam stance charges again; putting the hammer away drops the stance; the bot's rule.
    static void HammerSwingTest(float dt)
    {
        // The motion: no jumps from one phase to the next, rests on the right sides, crossings in order inside the cut.
        for (int step = 1; step <= 3; step++)
        {
            float total = HammerSwingMotion.StepTotal(step), worst = 0f;
            var prev = HammerSwingMotion.At(step, 0.0001f);
            for (float c = 0.002f; c < total; c += 0.002f)
            {
                var m = HammerSwingMotion.At(step, c);
                worst = Math.Max(worst, Math.Abs(m.A - prev.A));
                prev = m;
            }
            Check(worst < 0.35f, "step " + step + "'s hammer moves smoothly (largest jump in 2 ms: " + worst.ToString("0.00") + " rad)");
            float end = MathX.WrapPi(HammerSwingMotion.At(step, total - 0.0005f).A);
            Check(Math.Abs(end - HammerSwingMotion.RestAfter(step)) < 0.02f, "step " + step + " comes to rest on its side (" + end.ToString("0.00") + ")");
            float t0 = HammerSwingMotion.CrossTime(step, step == 2 ? 1f : -1f), t1 = HammerSwingMotion.CrossTime(step, step == 2 ? -1f : 1f);
            Check(t0 < t1 && t0 >= HammerSwingMotion.CutStart(step) && t1 <= HammerSwingMotion.CutEnd(step), "step " + step + "'s head crosses its arc in order, inside the cut (" + t0.ToString("0.000") + " .. " + t1.ToString("0.000") + ")");
            float rel = step == 3 ? 2.5f : 0.4f, ct = HammerSwingMotion.CrossTime(step, rel);
            float at = step == 3 ? HammerSwingMotion.At(step, ct).A - rel : MathX.WrapPi(HammerSwingMotion.At(step, ct).A - rel);
            Check(Math.Abs(MathX.WrapPi(at)) < 0.01f, "step " + step + "'s crossing time puts the head on the bearing");
        }

        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Hammer", Role.Tank, 0, 0, Kit.Knight);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Warhammer && me.HamStance == 0 && Game.ChargesNow(me), "the Tank Knight's Warhammer starts in the Slam stance, charging");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), far = from + new V2(400f, 0f);
        var dummies = new HashSet<int>();
        Func<float, float, EnemyType, Enemy> Dummy = (rel, dist, type) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, from + V2.FromAngle(rel) * dist, 0f, 0, false });
            dummies.Add(d.Id);
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var heard = new HashSet<Sfx>();
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var id in g.Enemies.Keys.Where(id => !dummies.Contains(id)).ToList()) g.Enemies.Remove(id);
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = far, Fire = fire && f < 2, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                foreach (var c in client.Game.Sounds) heard.Add(c.Sfx);
            }
        };
        float mult = me.Stats.DmgMult;
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // Alt: the Swing stance
        Step(dt * 4f, false, true);
        Step(0.4f, false, false);
        Check(me.HamStance == 1 && !Game.ChargesNow(me), "Alt flips the Warhammer to the Swing stance, which doesn't charge");
        Check(client.Game.Players[1].HamStance == 1, "the other screen sees the stance");
        Check(heard.Contains(Sfx.Clang), "the flip clangs on the other screen");

        // the Hook: the whole front, each once; nothing behind; sideways
        var front = Dummy(0f, 100f, EnemyType.Grunt);
        var left = Dummy(-1.3f, 100f, EnemyType.Brute);
        var right = Dummy(1.3f, 100f, EnemyType.Brute);
        var back = Dummy(MathX.Pi, 80f, EnemyType.Brute);
        V2 frontAt = front.Pos;
        Step(dt * 2f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1, "Fire plays the Hook (" + TwinBladesMotion.StepOf(me.Combo) + ")");
        Check(g.Effects.Any(e => e.Kind == FxKind.HammerSwing && Math.Round(e.Radius) == 11), "the step is sent as FxKind.HammerSwing (id 1, step 1)");
        Step(HammerSwingMotion.StepTotal(1), false, false);
        float hook = Game.HamSweepMult * 80f * mult;
        foreach (var d in new[] { front, left, right })
            Check(Math.Abs(d.MaxHp - d.Hp - hook) < 1f, "the Hook hits " + (d == front ? "ahead" : d == left ? "to one side" : "to the other") + " once for " + hook.ToString("0") + " (" + (d.MaxHp - d.Hp).ToString("0.#") + ")");
        Check(back.Hp == back.MaxHp, "and misses what is behind you");
        V2 moved = front.Pos - frontAt, along = V2.FromAngle(MathX.Pi / 2f);
        Check(moved.Dot(along) > 20f, "the Hook bats what it hits along the swing (" + moved.Dot(along).ToString("0") + " px sideways)");
        Check(heard.Contains(Sfx.KnuckleImpact), "a hit lands with its knock");

        // Backhand, then the Millstone all round
        foreach (var d in g.Enemies.Values) d.Hp = d.MaxHp;
        front.Pos = from + new V2(100f, 0f);
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 2, "the next press is the Backhand (" + TwinBladesMotion.StepOf(me.Combo) + ")");
        Step(HammerSwingMotion.StepTotal(2), false, false);
        Check(Math.Abs(front.MaxHp - front.Hp - hook) < 1f && back.Hp == back.MaxHp, "the Backhand sweeps the front the other way (" + (front.MaxHp - front.Hp).ToString("0.#") + ")");
        foreach (var d in g.Enemies.Values) d.Hp = d.MaxHp;
        front.Pos = from + new V2(100f, 0f);
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 3, "then the Millstone (" + TwinBladesMotion.StepOf(me.Combo) + ")");
        Step(HammerSwingMotion.StepTotal(3), false, false);
        float mill = Game.HamMillMult * 80f * mult;
        Check(Math.Abs(back.MaxHp - back.Hp - mill) < 1f && Math.Abs(left.MaxHp - left.Hp - mill) < 1f, "the Millstone goes all round, behind you too, once each for " + mill.ToString("0") + " (" + (back.MaxHp - back.Hp).ToString("0.#") + ")");
        Check(heard.Contains(Sfx.GreatRaise) && heard.Contains(Sfx.KnuckleImpactHeavy), "the Millstone has its own whoosh and heavy hit");
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1, "and the chain goes round to the Hook");

        // the chain starts over after a wait
        Step(HammerSwingMotion.StepTotal(1) + Game.HamChainWindow + 0.1f, false, false);
        me.FireCd = 0f; Step(dt * 2f, true, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1, "a wait starts the chain over at the Hook (" + TwinBladesMotion.StepOf(me.Combo) + ")");

        // the parry: back to the Hook, slices still winding up never land
        Step(0.6f, false, false);
        foreach (var d in g.Enemies.Values) d.Hp = d.MaxHp;
        me.FireCd = 0f; Step(dt * 2f, true, false);
        typeof(Game).GetMethod("ResetAttackChains", flags).Invoke(g, new object[] { me });
        Step(HammerSwingMotion.StepTotal(2), false, false);
        Check(TwinBladesMotion.StepOf(me.Combo) == 0 && front.Hp == front.MaxHp, "raising the parry starts the chain over and the step's slices never land");

        // Alt back: the Slam stance charges again; the bot flips with a crowd on it
        Step(dt * 4f, false, true);
        Step(0.4f, false, false);
        Check(me.HamStance == 0 && Game.ChargesNow(me), "Alt flips back to the Slam stance, which charges");
        bool firing = false; V2 aimAt = far;
        var view = new Game.AltView { Me = me, Near = 4 };
        var rule = Defs.WeaponOf(WeaponId.Warhammer).BotAlt;
        Check(rule != null && rule(g, view, dt, false, ref firing, ref aimAt), "the bot takes the Swing stance with a crowd on it");

        // putting it away drops the stance
        me.HamStance = 1;
        var oldWeapon = me.Weapon;
        me.Weapon = Defs.WeaponOf(WeaponId.Lance);
        Step(dt * 2f, false, false);
        Check(me.HamStance == 0, "putting the Warhammer away puts the stance back to Slam");
        me.Weapon = oldWeapon;
    }
}
