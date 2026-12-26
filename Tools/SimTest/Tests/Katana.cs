using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

/// The Katana (Core/Katana.cs, Docs/KatanaCombo.md).
static partial class Program
{
    static void KatanaTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var w = Defs.WeaponOf(WeaponId.Katana);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Katana", w.Role, w.Choice, 0, w.Kit);
        var client = JoinAs(port, false, "Tank", Role.Tank, 0);
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        g.Bot = client.Game.Bot = false;
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.DevSetLayout(LayoutId.Open);
        me.Weapon = w; me.Kit = w.Kit;
        V2 from = new V2(500f, 450f), right = new V2(300f, 0f);
        var keep = new List<Enemy>();
        var pins = new Dictionary<Enemy, V2>();
        bool stay = true;  // you're put back where you started every tick
        Func<V2, Enemy> dummy = off =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, from + off, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; keep.Add(e); pins[e] = from + off;
            return e;
        };
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        Func<List<Bullet>> cals = () => g.Bullets.Values.Where(b => b.Kind == Defs.Caltrop).ToList();
        var steps = new List<int>();
        var stepAt = new List<float>();
        float clock = 0f;
        Action<float, Func<float, PlayerInput>> play = (secs, input) =>
        {
            for (int f = 0; f < Math.Round(secs / dt); f++)
            {
                foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
                foreach (var e in keep) { if (pins.ContainsKey(e)) e.Pos = pins[e]; e.FireT = 99f; }
                if (stay) me.Pos = from;
                byte was = me.KatanaCount;
                var i = input(f * dt); i.AimAt = me.Pos + right;
                host.Poll(); g.FixedStep(dt, i); g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
                clock += dt;
                if (me.KatanaCount != was) { steps.Add(me.KatanaStep); stepAt.Add(clock); }
            }
        };
        Func<float, PlayerInput> idle = t => new PlayerInput(), fire = t => new PlayerInput { Fire = true };
        Action reset = () =>
        {
            foreach (var e in keep) e.Hp = 0f;
            keep.Clear(); pins.Clear(); g.Bullets.Clear();
            stay = true; me.Pos = from; play(1.2f, idle);
            g.Sounds.Clear(); g.Bullets.Clear(); steps.Clear(); stepAt.Clear();
        };
        Func<Sfx, bool> heard = x => g.Sounds.Any(c => c.Sfx == x);
        float kw = w.Damage * me.Stats.DmgMult;
        reset();

        // The combo, Fire held: five quick slashes, Engetsu, the Momentum Burst, and round again.
        play(1.62f, fire);
        Console.WriteLine("  katana held: steps {0}; at {1}", string.Join(" ", steps), string.Join(" ", stepAt.Select(x => (x - stepAt[0]).ToString("0.00"))));
        Check(steps.Take(8).SequenceEqual(new[] { 0, 1, 2, 3, 4, Game.KatanaMoon, Game.KatanaBurstStep, 0 }), "held, the Katana goes five quick slashes, Engetsu, the Momentum Burst and round again");
        Check(stepAt[4] - stepAt[0] < 0.5f, "the five quick slashes take half a second");
        reset();

        // A quick slash cuts what's in front of you, a little; every screen knows where the combo is.
        var front = dummy(new V2(70f, 0f)); var behind = dummy(new V2(-70f, 0f));
        play(0.03f, fire); play(0.02f, idle);
        bool swept = client.Game.Effects.Any(fx => fx.Kind == FxKind.KatanaSweep);  // (over in 0.08 s)
        play(0.04f, idle);
        Check(Math.Abs(took(front) - kw * Game.KatanaSlashMult) < 0.5f && took(behind) == 0f, "a quick slash cuts what's in front of you (" + took(front).ToString("0.0") + ")");
        Check(heard(Sfx.KatanaSwipe1) && heard(Sfx.KatanaHit) && heard(Sfx.KatanaChain1) && !heard(Sfx.KatanaChain2), "it whooshes, bites and rings the combo's first chime");
        play(0.2f, idle);
        var seen = client.Game.Players[1];
        Check(swept && seen.KatanaNext == 1 && seen.KatanaStep == 0 && seen.KatanaCount == me.KatanaCount, "and the other screen sees it");
        play(Game.KatanaIdleReset, idle);
        Check(me.KatanaNext == 0, "left alone, the combo starts over");
        reset();

        // The parry: the quick slashes start again with no wait.
        var foe = dummy(new V2(60f, 0f));
        play(0.5f, fire);
        bool five = me.KatanaNext == Game.KatanaMoon;
        play(0.05f, t => new PlayerInput { Parry = true, Fire = true });
        bool back = me.KatanaNext == 0 && me.FireCd <= 0f;
        play(0.05f, fire);
        Check(five && back && steps.Last() == 0 && steps.Count == 6, "a tap of the parry after the fifth slash starts them again at once (" + string.Join(" ", steps) + ")");
        reset();
        foe = dummy(new V2(60f, 0f));
        play(1.1f, fire);  // (the Burst winding up)
        bool winding = steps.Last() == Game.KatanaBurstStep && cals().Count == 0;
        play(0.4f, t => new PlayerInput { Parry = true });
        Check(winding && cals().Count == 0 && !heard(Sfx.KatanaBurstSfx), "a Burst still winding up never lands once the parry is up");
        reset();

        // What each is for: one enemy melts faster if you parry the big moves away; a crowd takes more, and is held, if you let them come.
        Func<bool, int, float> dps = (cancel, crowd) =>
        {
            reset();
            var many = Enumerable.Range(0, crowd).Select(k => dummy(V2.FromAngle(k * MathX.Tau / crowd) * 62f)).ToList();
            play(12f, t => new PlayerInput { Fire = true, Parry = cancel && me.KatanaNext == Game.KatanaMoon && me.KatanaIdle > 0.05f });
            return many.Sum(took) / 12f;
        };
        float one = dps(false, 1), oneCancel = dps(true, 1), six = dps(false, 6), sixCancel = dps(true, 6);
        Console.WriteLine("  katana damage a second: one enemy {0:0} played out, {1:0} parrying; six round you {2:0} played out, {3:0} parrying", one, oneCancel, six, sixCancel);
        Check(oneCancel > one * 1.1f, "one enemy: parrying the big moves away does more");
        Check(six > sixCancel * 1.2f, "six round you: playing the combo out does more");
        reset();

        // Engetsu: a full circle, and a step into it.
        var round = new[] { dummy(new V2(100f, 0f)), dummy(new V2(-100f, 0f)), dummy(new V2(30f, 110f)) }; var outside = dummy(new V2(-230f, 0f));
        me.KatanaNext = Game.KatanaMoon; me.KatanaIdle = 0f; stay = false;
        play(0.03f, fire); play(0.35f, idle);
        Check(round.All(e => Math.Abs(took(e) - kw * Game.KatanaMoonMult) < 0.5f) && took(outside) == 0f, "Engetsu cuts everything round you");
        Check(me.Pos.X - from.X > 20f && me.Pos.X - from.X < 40f, "and steps you into it (" + (me.Pos.X - from.X).ToString("0") + " px)");
        reset();

        // The Momentum Burst: shoves, stuns, cuts small bullets, scatters caltrops.
        var near = dummy(new V2(80f, 0f)); pins.Remove(near); outside = dummy(new V2(-300f, 0f));
        V2 nearAt = near.Pos;
        var shot = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(0f, -90f), V2.Zero, 0f, 9f, 5f, 0, false, 0f });
        me.KatanaNext = Game.KatanaBurstStep; me.KatanaIdle = 0f;
        play(0.03f, fire); play(0.27f, idle);
        float stun = near.StunT, hurt = took(near); bool cut = !g.Bullets.ContainsKey(shot.Id);
        play(0.4f, idle);
        var lying = cals();
        Console.WriteLine("  katana Burst: shoved {0:0} px, cut {1:0.0}, stunned {2:0.00} s more, {3} caltrops", near.Pos.DistanceTo(nearAt), hurt, stun, lying.Count);
        Check(near.Pos.DistanceTo(nearAt) > 80f && Math.Abs(hurt - kw * Game.KatanaBurstMult) < 0.5f && stun > 0.3f && took(outside) == 0f, "the Momentum Burst shoves, cuts and stuns what's round you");
        Check(cut && heard(Sfx.KatanaWindup) && heard(Sfx.KatanaBurstSfx) && heard(Sfx.KatanaCaltrops), "it cuts the small bullets in its ring");
        Check(lying.Count == Game.KatanaCaltropCount && lying.All(b => b.Vel.IsZero && !b.Tossed && b.Pos.DistanceTo(from) > 50f && b.Pos.DistanceTo(from) < 160f), "and scatters caltrops that lie round you");
        var lone = lying.OrderByDescending(c => lying.Where(o => o != c).Min(o => o.Pos.DistanceTo(c.Pos))).First();
        var stepper = dummy(lone.Pos - from);
        play(0.15f, idle);
        Check(took(stepper) >= kw * Game.KatanaCaltropMult - 0.5f && stepper.SlowT > 0f && cals().Count < Game.KatanaCaltropCount, "an enemy that steps on one is hurt and slowed, and the caltrop breaks");
        foreach (var e in keep) e.Hp = 0f; keep.Clear(); pins.Clear();
        for (int k = 0; k < 6; k++) { me.KatanaNext = Game.KatanaBurstStep; me.FireCd = 0f; play(0.03f, fire); play(0.4f, idle); }
        Check(cals().Count == Game.KatanaCaltropMax, "no more than " + Game.KatanaCaltropMax + " lie at once (" + cals().Count + ")");
        reset();

        // The dash: along your aim, cutting the line, ready again almost at once, keeping your place in the combo and protecting you from nothing.
        var line1 = dummy(new V2(50f, 0f)); var line2 = dummy(new V2(105f, 0f)); var offLine = dummy(new V2(70f, 90f));
        play(0.25f, fire); int place = me.KatanaNext; float before1 = took(line1), before2 = took(line2);
        play(0.1f, idle); before1 = took(line1); before2 = took(line2);
        stay = false; steps.Clear();
        play(0.03f, t => new PlayerInput { WeaponAction = true });
        float inv = me.InvulnT;
        play(0.12f, idle);
        Console.WriteLine("  katana dash: {0:0} px, cut {1:0.0} and {2:0.0}, off the line {3:0.0}", me.Pos.X - from.X, took(line1) - before1, took(line2) - before2, took(offLine));
        Check(Math.Abs(me.Pos.X - from.X - Game.KatanaDashLen) < 15f && Math.Abs(took(line1) - before1 - kw * Game.KatanaDashMult) < 0.5f && Math.Abs(took(line2) - before2 - kw * Game.KatanaDashMult) < 0.5f && took(offLine) == 0f,
            "Alt dashes you 120 px and cuts the line");
        Check(inv <= 0f && place > 0 && me.KatanaNext == place, "it protects you from nothing and keeps your place in the combo");
        Check(steps.SequenceEqual(new[] { Game.KatanaDashStep }) && heard(Sfx.KatanaLunge) && client.Game.Effects.Any(fx => fx.Kind == FxKind.KatanaDash), "every screen sees it");
        reset();
        stay = false;
        play(1f, t => new PlayerInput { WeaponAction = MathX.Fmod(t, 0.1f) < 0.05f });
        Check(steps.Count >= 4 && steps.Count <= 5, "mashed, it goes about four times a second (" + steps.Count + ")");
        reset();

        // +1: Engetsu and the dash strike once more at 60%, and two more caltrops.
        var plus = dummy(new V2(70f, 0f));
        me.KatanaNext = Game.KatanaMoon;
        volley.Invoke(g, new object[] { me, 0f, 1 });
        play(0.4f, idle);
        Check(Math.Abs(took(plus) - kw * Game.KatanaMoonMult * (1f + Game.KatanaExtraMult)) < 0.5f, "+1: Engetsu strikes once more at 60%");
        me.KatanaNext = Game.KatanaBurstStep;
        volley.Invoke(g, new object[] { me, 0f, 1 });
        play(0.5f, idle);
        Check(cals().Count >= Game.KatanaCaltropCount + 1, "+1: two more caltrops (" + cals().Count + " left)");
        host.Leave(""); client.Leave("");
    }
}
