using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Bulwark Barrier (BulwarkBarrier.cs): the half guard, the chain (Stab, Stab, Spike, Vault, Shield Throw), the Brace soaking shots into Ram, Repulse.
static partial class Program
{
    static void BulwarkTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Tank", Role.Tank, 3, 0, Kit.Knight);
        var client = JoinAs(port, false, "Healer", Role.Healer, 0);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.Bot = client.Game.Bot = false;
        Check(me.Weapon.Id == WeaponId.BulwarkBarrier, "the Tank Knight's fourth weapon is the Bulwark Barrier");
        V2 from = new V2(500f, 450f);
        var keep = new List<Enemy>();
        var fxSeen = new List<Effect>();
        Func<V2, Enemy> dummy = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; e.FrozenT = 30f;
            keep.Add(e);
            return e;
        };
        // One frame on both games; `pin` keeps you where you are put.
        Action<PlayerInput, bool> frame = (input, pin) =>
        {
            foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
            foreach (var e in keep) e.FireT = 99f;
            if (pin) me.Pos = from;
            ally.Pos = client.Game.Me.Pos = from + new V2(-300f, 200f);
            host.Poll(); g.FixedStep(dt, input); g.Update(dt);
            client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
            foreach (var e in client.Game.Effects) if ((e.Kind == FxKind.BulwarkStep || e.Kind == FxKind.BulwarkBlock || e.Kind == FxKind.BulwarkRepulse || e.Kind == FxKind.BulwarkThrow) && !fxSeen.Contains(e)) fxSeen.Add(e);
        };
        Action<float, PlayerInput, bool> play = (secs, input, pin) => { for (int f = 0; f < secs * 60; f++) frame(input, pin); };
        var aimRight = new PlayerInput { AimAt = from + new V2(300f, 0f) };
        var brace = new PlayerInput { AimAt = from + new V2(300f, 0f), WeaponAction = true };
        Action reset = () => { foreach (var e in keep) e.Hp = 0f; keep.Clear(); g.Bullets.Clear(); me.Combo = 0; me.ComboT = 0f; me.FireCd = 0f; me.BbRam = 0f; me.BbStored = 0; me.BbBrace = false; play(0.3f, aimRight, true); fxSeen.Clear(); };
        // An enemy round from `at` flying at you.
        Func<V2, byte, Bullet> fire = (at, kind) => (Bullet)shot.Invoke(g, new object[] { kind, at, (from - at).Normalized() * 300f, 0f, 3f, 10f, -1, false, 0f });
        play(0.4f, aimRight, true);

        // The chain: held fire runs Stab, Stab, Spike, Vault, Shield Throw, and starts over once the shield is caught;
        // the other screen sees every step and the throw.
        reset();
        var steps = new List<int>();
        for (int f = 0; f < 400 && steps.Count < 6; f++)
        {
            frame(new PlayerInput { Fire = true, AimAt = from + new V2(300f, 0f) }, true);
            int st = TwinBladesMotion.StepOf(me.Combo);
            if (st != 0 && (steps.Count == 0 || steps[steps.Count - 1] != st))
                steps.Add(st);
        }
        var fxSteps = fxSeen.Where(e => e.Kind == FxKind.BulwarkStep).Select(e => (int)Math.Round(e.Radius) % 10).Distinct().OrderBy(x => x);
        play(1.3f, aimRight, true);
        Console.WriteLine("  chain: steps {0}, on the other screen {1}; after a pause the step is {2}", string.Join(",", steps), string.Join(",", fxSteps), TwinBladesMotion.StepOf(me.Combo));
        Check(string.Join(",", steps) == "1,2,3,4,5,1" && string.Join(",", fxSteps) == "1,2,3,4,5", "the chain runs Stab, Stab, Spike, Vault, Shield Throw, then starts over");
        Check(fxSeen.Any(e => e.Kind == FxKind.BulwarkThrow), "the other screen sees the shield thrown");
        Check(TwinBladesMotion.StepOf(me.Combo) == 0, "the chain starts over after a pause");

        // The Spike: a line of force 150 px out, no wider than its lane, and a short stun.
        Action<int> press = step => { me.Combo = (step << 3) | (step - 1); me.ComboT = 1f; me.FireCd = 0f; frame(new PlayerInput { Fire = true, AimAt = from + new V2(300f, 0f) }, true); };
        reset();
        var far = dummy(from + new V2(150f, 0f)); var wide = dummy(from + new V2(90f, 90f));
        far.FrozenT = 0f; far.Speed = 0f;
        float hp0 = far.Hp;
        press(3);
        play(0.35f, aimRight, true);
        Console.WriteLine("  spike: took {0:0} at 150 px, stunned {1:0.00} s, beside the line {2:0}", hp0 - far.Hp, far.StunT, 1e5f - wide.Hp);
        Check(Math.Abs(hp0 - far.Hp - 20f) < 1.5f && far.StunT > 0.05f && wide.Hp == 1e5f, "the Spike hits for 20 along its line and stuns");

        // The Vault: over the shield and into them: a long step in that stops short of the first of them, 26, thrown well back.
        reset();
        var kicked = dummy(from + new V2(95f, 0f));
        kicked.FrozenT = 0f; kicked.Speed = 0f; kicked.Hp = hp0 = 1e5f;
        V2 was = kicked.Pos;
        float nearest = 999f, most = 0f;
        press(4);
        for (int f = 0; f < 60; f++)
        {
            frame(aimRight, false);
            nearest = Math.Min(nearest, kicked.Pos.X - me.Pos.X);
            most = Math.Max(most, me.Pos.X - from.X);
        }
        Console.WriteLine("  vault: took {0:0}, thrown {1:0} px, went {2:0} px in, never nearer than {3:0} px", hp0 - kicked.Hp, kicked.Pos.X - was.X, most, nearest);
        Check(Math.Abs(hp0 - kicked.Hp - 26f) < 1.5f, "the Vault kicks for 26");
        Check(nearest > me.Def.BodyR + kicked.Radius - 1f && most > 10f, "it steps in, and stops short of the enemy");
        me.Pos = from;
        reset();
        var grunt = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, from + new V2(70f, 0f), 0f, 0, false });
        grunt.Hp = grunt.MaxHp = 1e5f; grunt.SpawnT = 0f; grunt.Speed = 0f; keep.Add(grunt); was = grunt.Pos;
        press(4);
        play(1f, aimRight, true);
        Console.WriteLine("  vault: a grunt thrown {0:0} px", grunt.Pos.X - was.X);
        Check(grunt.Pos.X - was.X > 110f, "the Vault throws small ones well back");
        reset();
        me.Pos = from;
        press(4);
        play(0.5f, aimRight, false);
        Console.WriteLine("  vault with nobody there: {0:0} px in", me.Pos.X - from.X);
        Check(Math.Abs(me.Pos.X - from.X - Game.BbStepIn[3]) < 8f, "with nobody there it goes the whole way");

        // The Shield Throw: from one enemy to the next, four in all, each once, then home; while it is away there is no guard and no Brace.
        reset();
        var ring = new[] { new V2(130f, 0f), new V2(200f, 90f), new V2(290f, 30f), new V2(330f, -80f), new V2(230f, -120f) }.Select(at => dummy(from + at)).ToList();
        press(5);
        play(Game.BbThrowWind + 0.12f, aimRight, true);
        var awayShot = fire(from + new V2(60f, -60f), Defs.SmallShot);  // (clear of the shield's own line, which cuts shots)
        play(0.3f, new PlayerInput { AimAt = from + new V2(300f, 0f), WeaponAction = true }, true);
        bool bracedAway = me.BbBrace, shotThrough = !g.Bullets.ContainsKey(awayShot.Id) && !fxSeen.Any(e => e.Kind == FxKind.BulwarkBlock && e.Pos2.Y < 0.5f);
        int waited = 0;
        while (g.BulwarkAway(me) && waited++ < 180) frame(aimRight, true);
        play(0.15f, aimRight, true);
        float blow = Game.BbMult[4] * me.Weapon.Damage;
        var took = ring.Select(e => (int)Math.Round(1e5f - e.Hp)).ToList();
        int legs = fxSeen.Count(e => e.Kind == FxKind.BulwarkThrow);
        Console.WriteLine("  throw: took {0} (a blow is {1:0}); {2} legs on the other screen; braced while away {3}, a front shot got through {4}; step after the catch {5}",
            string.Join(",", took), blow, legs, bracedAway, shotThrough, TwinBladesMotion.StepOf(me.Combo));
        Check(took.Count(x => x == (int)Math.Round(blow)) == Game.BbThrowTargets && took.Count(x => x == 0) == 1 && took[0] > 0, "the thrown shield strikes four enemies once each");
        Check(legs == Game.BbThrowTargets + 1, "the other screen sees each leg of its flight, and the way home");
        Check(!bracedAway && shotThrough, "while the shield is away there is no guard and no Brace");
        Check(waited < 180 && TwinBladesMotion.StepOf(me.Combo) == 0 && me.FireCd < 0.2f, "caught, the shield is ready and the chain starts over");

        // The parry: raised during a step it starts the chain over, and a throw still winding up never leaves the hand.
        reset();
        press(5);
        play(0.05f, new PlayerInput { AimAt = from + new V2(300f, 0f), Parry = true }, true);
        play(0.6f, aimRight, true);
        bool thrown = fxSeen.Any(e => e.Kind == FxKind.BulwarkThrow);
        Console.WriteLine("  parry in the throw's wind-up: thrown {0}, step {1}", thrown, TwinBladesMotion.StepOf(me.Combo));
        Check(!thrown && TwinBladesMotion.StepOf(me.Combo) == 0, "the parry takes back a throw still winding up and starts the chain over");
        reset();
        frame(new PlayerInput { Fire = true, AimAt = from + new V2(300f, 0f) }, true);
        play(0.35f, new PlayerInput { Fire = true, AimAt = from + new V2(300f, 0f) }, true);
        int before = TwinBladesMotion.StepOf(me.Combo);
        play(0.05f, new PlayerInput { AimAt = from + new V2(300f, 0f), Parry = true }, true);
        play(0.5f, aimRight, true);
        frame(new PlayerInput { Fire = true, AimAt = from + new V2(300f, 0f) }, true);
        Console.WriteLine("  parry mid-chain: step {0} -> next press {1}", before, TwinBladesMotion.StepOf(me.Combo));
        Check(before >= 2 && TwinBladesMotion.StepOf(me.Combo) == 1, "the parry starts the chain over at the first Stab");
        play(0.6f, aimRight, true);

        // Melee on the braced plate: a body leaning on it is blocked and fills Ram, slower than shots; unbraced, nothing.
        reset();
        var leaner = dummy(from + new V2(me.Def.HitR + 20f, 0f));
        leaner.FrozenT = 0f; leaner.Speed = 0f;
        play(0.2f, aimRight, true);
        float unbracedRam = me.BbRam;
        play(0.2f, brace, true);
        leaner.Pos = from + new V2(me.Def.HitR + leaner.Radius - 4f, 0f);
        play(1f, brace, true);
        int meleeFx = fxSeen.Count(e => e.Kind == FxKind.BulwarkBlock && Math.Abs(e.Pos2.Y - 2f) < 0.1f);
        Console.WriteLine("  melee on the braced plate: Ram {0:0} after 1 s ({1} blocks), unbraced {2:0}", me.BbRam, meleeFx, unbracedRam);
        Check(me.BbRam > 0f && meleeFx > 0, "melee stopped on the braced plate fills Ram");
        Check(Game.BbRamMelee < Game.BbRamShot && me.BbRam <= meleeFx * Game.BbRamMelee + 0.1f, "a melee blow fills Ram slower than a shot");
        Check(unbracedRam == 0f, "unbraced, melee fills nothing");
        play(0.2f, aimRight, true);

        // The guard: a shot from the front stops on the plate (red aimed shots too); one from behind gets through it.
        reset();
        var front = fire(from + new V2(160f, 20f), Defs.SmallShot);
        var red = fire(from + new V2(150f, -60f), Defs.PierceShot);
        play(0.6f, aimRight, true);
        int blocks = fxSeen.Count(e => e.Kind == FxKind.BulwarkBlock && e.Pos2.Y < 0.5f);
        fxSeen.Clear();
        var back = fire(from + new V2(-160f, 10f), Defs.SmallShot);
        play(0.6f, aimRight, true);
        int backBlocks = fxSeen.Count(e => e.Kind == FxKind.BulwarkBlock && e.Pos.X < from.X);
        Console.WriteLine("  guard: front and red shots stopped {0}, from behind {1}; still flying {2}", blocks, backBlocks, g.Bullets.Count);
        Check(blocks == 2 && !g.Bullets.ContainsKey(front.Id) && !g.Bullets.ContainsKey(red.Id), "the guard stops shots from the front, red aimed shots too");
        Check(backBlocks == 0 && !g.Bullets.ContainsKey(back.Id), "a shot from behind gets past the shield to you");

        // The Brace: held, you slow down and shots soak into Ram (7 a round, 14 a red one); the other screen sees it.
        reset();
        float walk = me.Speed;
        play(0.2f, brace, true);
        float braced = me.Speed;
        fire(from + new V2(160f, 0f), Defs.SmallShot);
        fire(from + new V2(160f, 40f), Defs.SmallShot);
        fire(from + new V2(150f, -50f), Defs.PierceShot);
        play(0.7f, brace, true);
        Console.WriteLine("  brace: speed {0:0} -> {1:0}; Ram {2:0}; the other screen braced {3}, Ram {4:0}", walk, braced, me.BbRam, client.Game.Players[1].BbBrace, client.Game.Players[1].BbRam);
        Check(me.BbBrace && Math.Abs(braced / walk - Game.BraceSlow) < 0.02f, "bracing slows you to 38%");
        Check(Math.Abs(me.BbRam - (2 * Game.BbRamShot + Game.BbRamBig)) < 0.1f, "soaked shots fill Ram: 7 a round, 14 a red one");
        Check(client.Game.Players[1].BbBrace && Math.Abs(client.Game.Players[1].BbRam - me.BbRam) < 0.1f, "the other screen sees the Brace and the Ram");
        Check(me.BbStored == 3 && client.Game.Players[1].BbStored == 3, "the shots it stopped hang in its light, on the other screen too");
        me.StunT = 0.3f;
        play(0.4f, aimRight, true);
        Check(!me.BbBrace && me.BbRam > 0f, "a stun knocks the Brace down and keeps the Ram");
        play(Game.BbRamHold + 0.6f, aimRight, true);
        Console.WriteLine("  Ram after {0:0.0} s out of the Brace: {1:0.0}", Game.BbRamHold + 0.6f, me.BbRam);
        Check(me.BbRam < 2 * Game.BbRamShot + Game.BbRamBig - 3f, "Ram drains once you've been out of the Brace a while");

        // Repulse at full Ram, by letting go: a cone that hits hard, stuns and shoves, and every shot held goes back.
        reset();
        var hit = dummy(from + new V2(150f, 20f)); var behind = dummy(from + new V2(-90f, 0f));
        hit.FrozenT = 0f; hit.Speed = 0f;
        play(0.2f, brace, true);
        me.BbRam = Game.BbRamMax; me.BbStored = 10;
        int shotsMax = 0;
        play(0.1f, aimRight, true);
        bool waits = me.BbRam == Game.BbRamMax && hit.Hp == 1e5f;
        for (int f = 0; f < 60; f++)
        {
            frame(aimRight, true);
            shotsMax = Math.Max(shotsMax, g.Bullets.Values.Count(b => b.Kind == Defs.RepulsedShot));
        }
        Console.WriteLine("  Repulse: hit for {0:0}, behind {1:0}, {2} shots back, Ram {3:0}", 1e5f - hit.Hp, 1e5f - behind.Hp, shotsMax, me.BbRam);
        Check(waits && 1e5f - hit.Hp >= Game.BbBlastDmg + Game.BbBlastDmgPer * Game.BbRamMax - 1f && behind.Hp == 1e5f, "after its wind-up it hits what is ahead for 80 or more, and nothing behind");
        Check(shotsMax == 10 && me.BbStored == 0, "every shot held goes back out");
        Check(me.BbRam == 0f && !me.BbBrace, "it spends the Ram and drops the Brace");
        Check(fxSeen.Any(e => e.Kind == FxKind.BulwarkRepulse), "the other screen sees it");

        // The parry in its wind-up takes it back and keeps the Ram.
        reset();
        play(0.2f, brace, true);
        me.BbRam = 50f; me.BbStored = 4;
        play(0.05f, aimRight, true);
        play(0.05f, new PlayerInput { AimAt = from + new V2(300f, 0f), Parry = true }, true);
        play(0.4f, aimRight, true);
        Check(me.BbRam == 50f && me.BbStored == 4 && !fxSeen.Any(e => e.Kind == FxKind.BulwarkRepulse), "the parry takes back a Repulse still winding up and keeps its Ram");
        play(1f, aimRight, true);

        // No Ram: letting go does nothing, and Fire out of the Brace is the chain's first Stab.
        reset();
        play(0.2f, brace, true);
        play(0.5f, aimRight, true);
        Check(!me.BbBrace && !fxSeen.Any(e => e.Kind == FxKind.BulwarkRepulse || e.Kind == FxKind.BulwarkStep), "with no Ram, letting go just drops the Brace");
        play(0.2f, brace, true);
        frame(new PlayerInput { AimAt = from + new V2(300f, 0f), WeaponAction = true, Fire = true }, true);
        Check(TwinBladesMotion.StepOf(me.Combo) == 1 && !me.BbBrace, "with no Ram, Fire while braced is the first Stab");
    }
}
