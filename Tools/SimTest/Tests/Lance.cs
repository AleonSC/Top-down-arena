using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Lance (Lance.cs): the Shield stance (Rim Jab, Shield Bash, Wide Sweep, Breaching Thrust), the Rush stance (Running Thrust, Hoist, Ride Through, Timber),
// Impact, and the two moves that change stance (Pole Vault, Hook & Haul).
static partial class Program
{
    static void LanceTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Tank", Role.Tank, 1, 0, Kit.Knight);
        var client = JoinAs(port, false, "Healer", Role.Healer, 0);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.Bot = client.Game.Bot = false;
        Check(me.Weapon.Id == WeaponId.Lance, "the Tank Knight's second weapon is the Lance");
        V2 from = new V2(500f, 450f);
        var keep = new List<Enemy>();
        var pins = new Dictionary<Enemy, V2>();
        var heard = new HashSet<Sfx>();
        // A Brute (shoved, not heavy) with endless health; `still`: frozen in place so it doesn't walk at you (pushes still slide it).
        Func<V2, bool, Enemy> dummy = (at, still) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; e.FrozenT = still ? 30f : 0f;
            keep.Add(e);
            return e;
        };
        Action<float, PlayerInput> play = (secs, input) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
                foreach (var e in keep) { if (pins.ContainsKey(e)) e.Pos = pins[e]; e.FireT = 99f; }
                me.Pos = from;
                ally.Pos = client.Game.Me.Pos = from + new V2(-300f, 200f);
                host.Poll(); g.FixedStep(dt, input);
                foreach (var c in g.Sounds) heard.Add(c.Sfx);
                g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
            }
        };
        Action reset = () => { foreach (var e in keep) e.Hp = 0f; keep.Clear(); pins.Clear(); g.Bullets.Clear(); me.Combo = 0; me.ComboT = 0f; me.FireCd = 0f; me.LancePrimed = me.LanceRush = false; play(0.1f, new PlayerInput()); };
        // One step of a stance's chain (5-8: the Rush stance's 1-4), aimed along +x: the step before it was `step - 1` a moment ago.
        Action<int> step = n => { me.LanceRush = n > 4; n = n > 4 ? n - 4 : n; me.Combo = me.Combo >> 3 << 3 | n - 1; me.ComboT = n == 1 ? 0f : 1f; me.LancePrimed = false; volley.Invoke(g, new object[] { me, 0f, 0 }); };
        play(0.3f, new PlayerInput());

        // The chains: held fire runs each stance's four moves and starts over, and every screen sees each one.
        for (int rush = 0; rush < 2; rush++)
        {
            var steps = new List<int>();
            var fx = new HashSet<int>();
            me.LanceRush = rush == 1;
            bool seen = true;
            for (int f = 0; f < 420 && steps.Count < 5; f++)
            {
                play(1f / 60f, new PlayerInput { Fire = true, AimAt = from + new V2(300f, 0f) });
                foreach (var e in client.Game.Effects) if (e.Kind == FxKind.LanceStep) fx.Add((int)Math.Round(e.Radius) % 16);
                seen &= f < 20 || client.Game.Players[1].LanceRush == me.LanceRush;
                int st = TwinBladesMotion.StepOf(me.Combo);
                if (st != 0 && (steps.Count == 0 || steps[steps.Count - 1] != st))
                    steps.Add(st);
            }
            play(2f, new PlayerInput { AimAt = from + new V2(300f, 0f) });
            Console.WriteLine("  {0} chain: steps {1}, moves on the client {2}; after a pause the step is {3}", rush == 1 ? "rush" : "shield", string.Join(",", steps), string.Join(",", fx.OrderBy(x => x)), TwinBladesMotion.StepOf(me.Combo));
            Check(string.Join(",", steps) == "1,2,3,4,1" && fx.SetEquals(Enumerable.Range(1 + 4 * rush, 4)) && seen, (rush == 1 ? "the Rush stance chains Running Thrust, Hoist, Ride Through and Timber" : "the Shield stance chains Rim Jab, Shield Bash, Wide Sweep and the Breaching Thrust") + ", then starts over, on every screen");
            Check(TwinBladesMotion.StepOf(me.Combo) == 0, "the chain starts over after a pause");
            reset();
        }

        // A jab: a thin box straight ahead, 14 and a small shove; something off to the side isn't hit.
        var ahead = dummy(from + new V2(120f, 0f), true);
        var beside = dummy(from + new V2(100f, Game.LanceJabHalfWidth + 19f + 20f), true);
        float a0 = ahead.Hp, b0 = beside.Hp, ax = ahead.Pos.X;
        step(1);
        play(0.4f, new PlayerInput());
        Console.WriteLine("  jab: ahead took {0:0} and slid {1:0} px; beside took {2:0}", a0 - ahead.Hp, ahead.Pos.X - ax, b0 - beside.Hp);
        Check(Math.Abs(a0 - ahead.Hp - 14f) < 0.5f && ahead.Pos.X - ax > 20f && ahead.Pos.X - ax < 40f, "a jab hits 14 straight ahead and shoves 30 px");
        Check(beside.Hp == b0, "a jab is a thin box: something beside its line isn't hit");
        reset();

        // The Shield Bash: what is right in front is punched back into the one behind it, an Impact for both.
        var near = dummy(from + new V2(70f, 0f), true);
        var next = dummy(from + new V2(160f, 0f), true);
        float n0 = near.Hp, x0 = next.Hp, nx = near.Pos.X;
        step(2);
        play(0.6f, new PlayerInput());
        Console.WriteLine("  bash: took {0:0} and went back {1:0} px, the one behind took {2:0}", n0 - near.Hp, near.Pos.X - nx, x0 - next.Hp);
        Check(Math.Abs(n0 - near.Hp - 12f - Game.ImpactDmg) < 0.5f && near.Pos.X - nx > 25f && Math.Abs(x0 - next.Hp - Game.ImpactDmg) < 0.5f, "the Shield Bash hits 12 and bowls the nearest into the one behind it (Impact)");
        reset();

        // The Wide Sweep: everything across the front is hit once, batted along the swing (to your left); nothing behind you.
        var right = dummy(from + V2.FromAngle(0.9f) * 100f, true);
        var left = dummy(from + V2.FromAngle(-0.9f) * 100f, true);
        var behind = dummy(from + new V2(-100f, 0f), true);
        float r0 = right.Hp, l0 = left.Hp, h0 = behind.Hp, ly = left.Pos.Y;
        step(3);
        play(0.6f, new PlayerInput());
        Console.WriteLine("  sweep: right took {0:0}, left took {1:0} and was batted {2:0} px left, behind took {3:0}", r0 - right.Hp, l0 - left.Hp, ly - left.Pos.Y, h0 - behind.Hp);
        Check(Math.Abs(r0 - right.Hp - 16f) < 0.5f && Math.Abs(l0 - left.Hp - 16f) < 0.5f && behind.Hp == h0, "the Wide Sweep hits each enemy across the front once, for 16");
        Check(ly - left.Pos.Y > 40f, "the Wide Sweep bats enemies along its swing, out of your lane");
        reset();

        // The Breaching Thrust: 40, a 160 px shove straight ahead and a 1 s stun.
        var target = dummy(from + new V2(140f, 0f), false);
        float t0 = target.Hp, tx = target.Pos.X, stun = 0f;
        step(4);
        for (int f = 0; f < 42; f++) { play(1f / 60f, new PlayerInput()); stun = Math.Max(stun, target.FrozenT); }
        Console.WriteLine("  breaching thrust: took {0:0}, slid {1:0} px, stunned {2:0.00} s", t0 - target.Hp, target.Pos.X - tx, stun);
        Check(Math.Abs(t0 - target.Hp - 40f) < 0.5f && target.Pos.X - tx > 130f && stun > 0.9f, "the Breaching Thrust hits 40, shoves 160 px and stuns for 1 s");
        reset();

        // Impact: shoved into another enemy, both take 10 and the second slides on; shoved into a wall, 18.
        var front = dummy(from + new V2(110f, 0f), true);
        var back = dummy(from + new V2(250f, 0f), true);
        float f0 = front.Hp, k0 = back.Hp, kx = back.Pos.X;
        step(4);
        play(0.7f, new PlayerInput());
        bool impactSeen = client.Game.Effects.Any(e => e.Kind == FxKind.LanceImpact) || g.Effects.Any(e => e.Kind == FxKind.LanceImpact);
        Console.WriteLine("  impact: the shoved one took {0:0}, the one it hit took {1:0} and slid {2:0} px (effect seen {3})", f0 - front.Hp, k0 - back.Hp, back.Pos.X - kx, impactSeen);
        Check(Math.Abs(f0 - front.Hp - 50f) < 0.5f && Math.Abs(k0 - back.Hp - Game.ImpactDmg) < 0.5f && back.Pos.X - kx > 20f && impactSeen,
            "a shoved enemy that hits another: both take Impact damage, and the one it hits slides on");
        reset();
        V2 nearWall = new V2(g.ArenaMax.X - 260f, 450f);
        from = nearWall;
        var walled = dummy(nearWall + new V2(160f, 0f), true);
        float w0 = walled.Hp;
        step(4);
        play(0.6f, new PlayerInput());
        bool wallSeen = g.Effects.Any(e => e.Kind == FxKind.LanceImpact && Math.Round(e.Pos2.Y) == -1);
        Console.WriteLine("  wall: took {0:0} (wall effect {1})", w0 - walled.Hp, wallSeen);
        Check(Math.Abs(w0 - walled.Hp - 40f - Game.WallImpactDmg) < 0.5f && wallSeen, "a shoved enemy that hits the wall takes 18 (Impact)");
        from = new V2(500f, 450f);
        reset();

        // The Rush stance. Running Thrust: 16 down a line, past the first.
        var l1 = dummy(from + new V2(90f, 0f), true);
        var l2 = dummy(from + new V2(160f, 10f), true);
        float p0 = l1.Hp, p1 = l2.Hp;
        step(5);
        play(0.15f, new PlayerInput());
        Console.WriteLine("  running thrust: took {0:0} and {1:0}", p0 - l1.Hp, p1 - l2.Hp);
        Check(Math.Abs(p0 - l1.Hp - 16f) < 0.5f && Math.Abs(p1 - l2.Hp - 16f) < 0.5f, "the Running Thrust hits everything down its line for 16");
        play(0.5f, new PlayerInput());
        reset();

        // Hoist: the nearest is carried up on the point and thrown into the rest.
        var up = dummy(from + new V2(110f, 0f), true);
        var rest = dummy(from + new V2(215f, 20f), true);
        float u0 = up.Hp, e0 = rest.Hp, closest = 999f;
        bool lifted = false;
        step(6);
        for (int f = 0; f < 50; f++) { play(1f / 60f, new PlayerInput()); closest = Math.Min(closest, up.Pos.X - from.X); lifted |= client.Game.Effects.Any(e => e.Kind == FxKind.LanceHoist && (int)e.Pos2.X == up.Id); }
        Console.WriteLine("  hoist: took {0:0}, drawn in to {1:0} px and thrown to {2:0}; the one it landed on took {3:0}; seen {4}", u0 - up.Hp, closest, up.Pos.X - from.X, e0 - rest.Hp, lifted);
        Check(Math.Abs(u0 - up.Hp - 30f) < 0.5f && closest < 80f && up.Pos.X - from.X > 170f && Math.Abs(e0 - rest.Hp - Game.ImpactDmg) < 0.5f && lifted, "Hoist lifts the nearest (20), and throws it into the rest: an Impact for all of them");
        reset();

        // Ride Through: each one in the way is hit once and thrown to its own side.
        var onLeft = dummy(from + new V2(100f, -14f), true);
        var onRight = dummy(from + new V2(110f, 14f), true);
        float o0 = onLeft.Hp, o1 = onRight.Hp, ol = onLeft.Pos.Y, or = onRight.Pos.Y;
        step(7);
        play(0.7f, new PlayerInput());
        Console.WriteLine("  ride through: took {0:0} and {1:0}, thrown {2:0} px left and {3:0} px right", o0 - onLeft.Hp, o1 - onRight.Hp, ol - onLeft.Pos.Y, onRight.Pos.Y - or);
        Check(Math.Abs(o0 - onLeft.Hp - 24f) < 0.5f && Math.Abs(o1 - onRight.Hp - 24f) < 0.5f && ol - onLeft.Pos.Y > 40f && onRight.Pos.Y - or > 40f, "Ride Through hits each one in the way once for 24 and throws it to its own side");
        reset();

        // Timber: a long line, thrown up in the air.
        var felled = dummy(from + new V2(230f, 0f), false);
        float q0 = felled.Hp;
        bool flew = false;
        step(8);
        for (int f = 0; f < 50; f++) { play(1f / 60f, new PlayerInput()); flew |= Game.Airborne(felled); }
        Console.WriteLine("  timber: took {0:0}, in the air {1}", q0 - felled.Hp, flew);
        Check(Math.Abs(q0 - felled.Hp - 44f) < 0.5f && flew, "Timber hits 44 out to 240 px and throws them up in the air");
        reset();
        foreach (int n in new[] { 1, 2, 3, 4, 5, 6, 7, 8 })
        {
            V2 was = me.Pos;
            g.Me.Aim = 0f;
            step(n);
            V2 spot = from;
            for (int f = 0; f < 60; f++) { spot = new V2(Math.Max(spot.X, me.Pos.X), from.Y); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = me.Pos + new V2(300f, 0f) }); g.Update(dt); foreach (var e in g.Enemies.Values) e.Hp = 0f; }
            float gone = me.Pos.X - was.X, fwd = LanceMotion.Of((LanceMove)n).Fwd;
            Console.WriteLine("  {0} carries you {1:0} px", LanceMotion.Of((LanceMove)n).Name, gone);
            Check(Math.Abs(gone - fwd) < 8f, LanceMotion.Of((LanceMove)n).Name + " carries you " + fwd + " px");
            me.ComboT = me.FireCd = 0f; me.Pos = from;
        }
        reset();

        // A tap of Alt from the Shield stance: the Pole Vault, over the one in front, landing on the ones behind it; then it's the Rush stance.
        me.Pos = from;
        var jumped = dummy(from + new V2(90f, 0f), true);
        var landedOn = dummy(from + new V2(270f, 0f), true);
        float j0 = jumped.Hp, d0 = landedOn.Hp;
        me.LanceVaultCd = 0f;
        for (int f = 0; f < 60; f++)
        {
            foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
            host.Poll(); g.FixedStep(dt, new PlayerInput { WeaponAction = f == 1, AimAt = from + new V2(400f, 0f) });
            foreach (var c in g.Sounds) heard.Add(c.Sfx);
            g.Update(dt); client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
        }
        Console.WriteLine("  pole vault: went {0:0} px, the one under it took {1:0}, the one where it landed {2:0}; rush {3} (client {4}), cooldown {5:0.0} s", me.Pos.X - from.X, j0 - jumped.Hp, d0 - landedOn.Hp, me.LanceRush, client.Game.Players[1].LanceRush, me.LanceVaultCd);
        Check(me.Pos.X - from.X > 190f && jumped.Hp == j0 && Math.Abs(d0 - landedOn.Hp - 22f) < 0.5f, "the Pole Vault goes over the ones in front and hits 22 where it lands");
        Check(me.LanceRush && client.Game.Players[1].LanceRush && me.LanceVaultCd > 2f && me.LanceHookCd <= 0f, "a tap of Alt in the Shield stance leaves you in the Rush stance (every screen sees it), and Alt is ready to go back");
        foreach (var e in keep) e.Hp = 0f;
        keep.Clear();
        me.Combo = 0; me.ComboT = me.FireCd = 0f;
        play(0.5f, new PlayerInput());

        // And from the Rush stance: Hook & Haul. The enemy nearest the cursor is hauled onto the shield, hurt, stunned and bashed; the next press is the Breaching Thrust.
        var far = dummy(from + new V2(220f, 30f), false);
        float h1 = far.Hp, hauled = 999f;
        play(2f / 60f, new PlayerInput { WeaponAction = true, AimAt = far.Pos + new V2(10f, 0f) });
        bool hookSeen = false;
        for (int f = 0; f < 36; f++) { play(1f / 60f, new PlayerInput { AimAt = far.Pos }); hauled = Math.Min(hauled, far.Pos.DistanceTo(from)); hookSeen |= client.Game.Effects.Any(e => e.Kind == FxKind.LanceHook); }
        float cd = me.LanceHookCd;
        bool primed = me.LancePrimed, clientPrimed = client.Game.Players[1].LancePrimed;
        Console.WriteLine("  hook: hauled to {0:0} px, took {1:0} with the bash, stunned {2:0.00}, primed {3} (client {4}), cooldown {5:0.0} s, effect seen {6}", hauled, h1 - far.Hp, far.FrozenT, primed, clientPrimed, cd, hookSeen);
        Check(hauled < Game.HookHold + 20f && Math.Abs(h1 - far.Hp - 20f) < 0.5f && far.FrozenT > 0.2f, "Hook & Haul hauls the enemy nearest your cursor onto your shield: 10, and 10 more with the bash");
        Check(primed && clientPrimed && cd > 0f && hookSeen, "the hook primes the Breaching Thrust (every screen sees it) and has a cooldown");
        Check(!me.LanceRush && !client.Game.Players[1].LanceRush, "a tap of Alt in the Rush stance leaves you in the Shield stance");
        play(0.3f, new PlayerInput { AimAt = from + new V2(300f, 0f) });
        play(2f / 60f, new PlayerInput { Fire = true, AimAt = from + new V2(300f, 0f) });
        Console.WriteLine("  after the hook the next press is step {0}", TwinBladesMotion.StepOf(me.Combo));
        Check(TwinBladesMotion.StepOf(me.Combo) == 4 && !me.LancePrimed, "after a hook, the next press is the Breaching Thrust");
        play(0.8f, new PlayerInput());
        // The vault, done a moment ago, isn't ready yet: a tap does nothing until it is.
        bool tooSoon = me.LanceVaultCd > 0.1f;
        play(2f / 60f, new PlayerInput { WeaponAction = true, AimAt = from + new V2(300f, 0f) });
        play(0.1f, new PlayerInput());
        tooSoon &= !me.LanceRush;
        play(me.LanceVaultCd + 0.1f, new PlayerInput());
        play(2f / 60f, new PlayerInput { WeaponAction = true, AimAt = from + new V2(300f, 0f) });
        play(0.1f, new PlayerInput());
        Check(tooSoon && me.LanceRush, "a tap of Alt does nothing until its move is ready again");
        play(1f, new PlayerInput());
        reset();

        // Its own sound bank (LanceSoundBank.cs), and none of the generic swing whooshes.
        var want = new[] { Sfx.LanceJab, Sfx.LanceSweep, Sfx.LanceBreach, Sfx.LanceHitSfx, Sfx.LanceHitHeavy, Sfx.LanceImpactSfx, Sfx.LanceWall, Sfx.LanceHookOut, Sfx.LanceHaul, Sfx.VowBash, Sfx.LeapSlamJump, Sfx.LeapSlamLand };
        var missing = want.Where(x => !heard.Contains(x)).ToList();
        Console.WriteLine("  lance sounds missing: {0}", missing.Count == 0 ? "none" : string.Join(", ", missing));
        Check(missing.Count == 0, "every Lance sound is raised: a jab, the bash, the sweep, the Breaching Thrust, a hit and a heavy one, Impact, a wall, the vault, the hook and its haul");
        Check(!heard.Contains(Sfx.SwingLight) && !heard.Contains(Sfx.SwingHeavy), "the Lance no longer uses the generic swing sounds");
        host.Leave(""); client.Leave("");
    }
}
