using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Fuma Shuriken (Core/FumaShuriken.cs, FumaMotion.cs): both chains, the changes, the circle and the parry, run from the ninja suite with its host Tank Ninja and joining client.
static partial class Program
{
    static void FumaOrbitTest(Game g, Session client, Player hp, Session[] s, float dt, Action<float> run, Func<V2, Enemy> dummy, Action<int, float> place, HashSet<Enemy> keep)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var parry = typeof(Game).GetMethod("FumaParry", flags);
        var steal = typeof(Game).GetMethod("FumaSteal", flags);
        Action swap = () => { hp.Aim = 0f; dash.Invoke(g, new object[] { 1, 24, hp.Pos + new V2(100f, 0f) }); };
        Action fire = () => { hp.FireCd = 0f; volley.Invoke(g, new object[] { hp, 0f, 0 }); };
        Func<Enemy, float> taken = e => e.MaxHp - e.Hp;
        var mine = new List<Enemy>();
        var outer = dummy;
        dummy = p => { var e = outer(p); mine.Add(e); return e; };
        Action drop = () => { foreach (var e in mine) { e.Hp = 0f; keep.Remove(e); } mine.Clear(); };
        var parked = keep.ToList();
        // (the suite's own dummies sit this out in a corner, out of reach)
        var parkedAt = parked.Select(e => e.Pos).ToList();
        foreach (var e in parked) e.Pos = new V2(60f, 60f);

        drop(); place(1, 500f); run(0.1f);
        hp.Aim = 0f; hp.FumaSwitchCd = 0f; hp.ComboT = 0f;
        V2 at = hp.Pos;
        float drift = 0f, leap = 0f, went = -1f;  // leap: the most the star's step grows or shrinks from one tick of the Orbit stance to the next (a jump is one long step)
        V2 lastAt = V2.Zero; int lastStance = -1;
        Action<float> go = t => Run(s, dt, t, null, () =>
        {
            V2 nowAt = Game.FumaPose(hp, hp.FumaClock, 0, 1);
            float step = lastStance == 1 && hp.FumaStance == 1 ? nowAt.DistanceTo(lastAt) : -1f;
            if (step >= 0f && went >= 0f) leap = Math.Max(leap, Math.Abs(step - went));
            went = step;
            lastAt = nowAt; lastStance = hp.FumaStance;
            hp.Pos = at; foreach (var e in keep) e.FrozenT = 5f;
            var cq = client.Game.Players[1];
            if (cq.FumaMove == hp.FumaMove && cq.FumaMoveAt == hp.FumaMoveAt && cq.FumaStance == hp.FumaStance && hp.FumaStance + hp.FumaMove > 0)
                drift = Math.Max(drift, (Game.FumaPose(cq, hp.FumaClock, 0, 1) - Game.FumaPose(hp, hp.FumaClock, 0, 1)).Length);
        });
        var seen = new List<FumaMove>();
        Func<float> play = () => { fire(); seen.Add((FumaMove)hp.FumaMove); float len = FumaMotion.Of(hp.FumaMove).Len; go(len + 0.05f); return len; };
        float baseDmg = hp.Weapon.Damage / Game.FumaBaseDmg;
        Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 0.4f * baseDmg;

        // Throw: Windmill Throw, Floor Ripsaw, Split Stars, Buzzsaw Drop. Each cuts on the way out and again on the way back.
        hp.FumaStance = 0; hp.FumaMove = 0;
        var line = dummy(at + new V2(200f, 0f));
        fire(); seen.Add((FumaMove)hp.FumaMove);
        float farOut = 0f;
        Run(s, dt, 0.7f, null, () =>
        {
            hp.Pos = at; foreach (var e in keep) e.FrozenT = 5f;
            if (hp.FumaMove != 0) farOut = Math.Max(farOut, Game.FumaPose(hp, hp.FumaClock, 0, 1).Length);
        });
        float wind = taken(line);
        Console.WriteLine("  fuma windmill: {0:0} px out, cut {1:0.0} (two of 34), then {2}", farOut, wind, hp.FumaMove == 0 ? "home" : "still out");
        Check(Math.Abs(farOut - 304f) < 12f && near(wind, 68f * baseDmg) && hp.FumaMove == 0 && hp.FumaStance == 0, "Windmill Throw goes 304 px out and back, cutting both ways");
        drop();
        var rip = dummy(at + new V2(180f, 0f));
        float up = 0f;
        fire(); seen.Add((FumaMove)hp.FumaMove);
        Run(s, dt, 0.7f, null, () => { hp.Pos = at; up = Math.Max(up, rip.AirT); foreach (var e in keep) e.FrozenT = 5f; });
        float ripHit = taken(rip);
        drop();
        var left = dummy(at + new V2(160f, 70f)); var right = dummy(at + new V2(160f, -70f));
        play();
        float l = taken(left), r = taken(right);
        drop();
        var dug = dummy(at + new V2(250f, 30f));
        float pulled = 999f;
        fire(); seen.Add((FumaMove)hp.FumaMove);
        Run(s, dt, 1.2f, null, () => { hp.Pos = at; foreach (var e in keep) e.FrozenT = 5f; if (Game.FumaTime(hp, hp.FumaClock) < 0.87f && hp.FumaMove != 0) pulled = dug.Pos.DistanceTo(at + new V2(190f, 0f)); });
        float dugHit = taken(dug), thrown = dug.Pos.DistanceTo(at + new V2(190f, 0f));
        play();
        Console.WriteLine("  fuma throw chain: {0}; ripsaw {1:0.0} up {2:0.00} s, halves {3:0.0} and {4:0.0}, buzzsaw {5:0.0}: dragged to {6:0} px, burst to {7:0} px; client drift {8:0.0} px",
            string.Join(", ", seen), ripHit, up, l, r, dugHit, pulled, thrown, drift);
        Check(seen.SequenceEqual(new[] { FumaMove.Windmill, FumaMove.Ripsaw, FumaMove.Split, FumaMove.Buzzsaw, FumaMove.Windmill }), "the Throw stance's chain: Windmill Throw, Floor Ripsaw, Split Stars, Buzzsaw Drop, and over again");
        Check(near(ripHit, 81f * baseDmg) && up > 0.3f, "Floor Ripsaw throws them up off the floor (and the second cut hits harder for it)");
        Check(near(l, 68f * baseDmg) && near(r, 68f * baseDmg), "Split Stars' halves go round either side");
        Check(dugHit >= 130f * baseDmg && pulled < 30f && thrown > pulled + 30f, "Buzzsaw Drop drags them in, then bursts");

        // Reel In: the change into Orbit brings everyone ahead to your feet; then the star circles you.
        drop();
        var reeled = new[] { dummy(at + new V2(240f, 50f)), dummy(at + new V2(250f, -50f)), dummy(at + new V2(180f, 0f)) };
        swap();
        bool reelOn = hp.FumaStance == 1 && hp.FumaMove == (byte)FumaMove.ReelIn;
        go(0.85f);
        float nearest = reeled.Max(e => e.Pos.DistanceTo(at));
        bool hurt = reeled.All(e => taken(e) >= 25f * baseDmg);
        go(0.15f);
        Console.WriteLine("  fuma reel in: {0}, the farthest of three now {1:0} px away, all hurt {2}, then move {3}", reelOn, nearest, hurt, hp.FumaMove);
        Check(reelOn && nearest < 125f && hurt && hp.FumaMove == 0 && client.Game.Players[1].FumaStance == 1, "the weapon-action key reels everyone ahead in to you and starts the Orbit stance");
        drop();
        var ring = dummy(at + new V2(0f, Game.FumaOrbitR));
        go(1.3f);
        float orbitHit = taken(ring);
        Check(orbitHit >= hp.Weapon.Damage * Game.FumaOrbitMult * 2f - 0.15f && drift < 1f, "the star circles you, cutting what it passes (" + orbitHit + "), on the same path on every screen (" + drift + " px off)");

        // The circling star slices small enemy bullets out of the air (not big orbs).
        var shootM = typeof(Game).GetMethod("SpawnBullet", flags);
        Func<byte, V2, Bullet> shot = (kind, p) => (Bullet)shootM.Invoke(g, new object[] { kind, p, new V2(0f, 0f), 0f, 5f, 5f, 0, false, 0f });
        var small = shot(Defs.SmallShot, at + new V2(-Game.FumaOrbitR, 0f));
        var fast = shot(Defs.FastShot, at + new V2(0f, -Game.FumaOrbitR));
        var big = shot(Defs.BigShot, at + new V2(Game.FumaOrbitR * 0.7f, Game.FumaOrbitR * 0.7f));
        Run(s, dt, 0.8f, null, () => { hp.Pos = at; foreach (var e in keep) e.FrozenT = 5f; });
        bool smallCut = !g.Bullets.ContainsKey(small.Id) && !g.Bullets.ContainsKey(fast.Id), bigKept = g.Bullets.ContainsKey(big.Id);
        Console.WriteLine("  fuma orbit cuts bullets: small and fast gone {0}, big orb kept {1}", smallCut, bigKept);
        Check(smallCut && bigKept, "the circling Fuma cuts small enemy bullets out of the air, like a sword swing");
        g.Bullets.Remove(big.Id);

        // Orbit: Lash, Backlash, Falling Wheel, Cyclone. The wire cuts too.
        drop(); seen.Clear(); hp.ComboT = 0f; go(0.05f); leap = 0f;
        var far = dummy(at + new V2(200f, 0f)); var onWire = dummy(at + new V2(110f, 0f));
        play();
        float lashHit = taken(far), wireHit = taken(onWire);
        drop();
        var other = dummy(at + new V2(200f, 0f));
        play();
        float backHit = taken(other);
        drop();
        var under = dummy(at + new V2(150f, 20f));
        up = 0f;
        fire(); seen.Add((FumaMove)hp.FumaMove);
        for (int q = 0; q < (int)(0.66f / dt); q++) { go(dt); up = Math.Max(up, under.AirT); }
        float wheelHit = taken(under);
        drop();
        var lap = dummy(at + new V2(-70f, 0f));
        play();
        float cycloneHit = taken(lap), flung = lap.Pos.DistanceTo(at);
        Console.WriteLine("  fuma orbit chain: {0}; lash {1:0.0} and on the wire {2:0.0}, backlash {3:0.0}, wheel {4:0.0} up {5:0.00} s, cyclone {6:0.0} out to {7:0} px", string.Join(", ", seen), lashHit, wireHit, backHit, wheelHit, up, cycloneHit, flung);
        Check(seen.SequenceEqual(new[] { FumaMove.Lash, FumaMove.Backlash, FumaMove.Wheel, FumaMove.Cyclone }), "the Orbit stance's chain: Lash, Backlash, Falling Wheel, Cyclone");
        Check(near(lashHit, 40f * baseDmg) && near(wireHit, 40f * baseDmg) && near(backHit, 40f * baseDmg), "a Lash cuts out to 206 px, and with its wire, once each");
        Check(near(wheelHit, 70f * baseDmg) && up > 0.3f, "the Falling Wheel comes down ahead and throws them up");
        Check(leap < 20f, "the star never jumps from one Orbit move, or its circle, to the next (" + leap.ToString("0") + " px from one step to the next at most)");
        Check(cycloneHit >= 99f * baseDmg && flung > 110f, "the Cyclone goes round three times and throws them out");

        // Fling Off: the change back throws everyone round you into a crowd ahead. Pressed again before it's ready, the stance changes without the move.
        drop();
        hp.FumaSwitchCd = 0f;
        var round = new[] { dummy(at + new V2(-70f, 0f)), dummy(at + new V2(0f, 80f)), dummy(at + new V2(60f, -40f)) };
        swap();
        bool flingOn = hp.FumaStance == 0 && hp.FumaMove == (byte)FumaMove.FlingOff;
        go(1.1f);
        bool ahead = round.All(e => e.Pos.X > at.X + 90f && Math.Abs(e.Pos.Y - at.Y) < 90f);
        Console.WriteLine("  fuma fling off: {0}, all ahead {1} ({2})", flingOn, ahead, string.Join(" ", round.Select(e => (e.Pos - at).X.ToString("0") + "," + (e.Pos - at).Y.ToString("0"))));
        Check(flingOn && ahead && hp.FumaMove == 0, "Fling Off throws everyone round you into a crowd ahead and goes back to the Throw stance");
        drop();
        hp.FumaReelCd = 2f; hp.FumaSwitchCd = 0f; swap();
        Check(hp.FumaStance == 1 && hp.FumaMove == 0, "while Reel In cools down the key still changes stance, without it");
        go(0.5f);

        // Another star: thrown out to the side, and round the other side of the circle.
        float extra = hp.Stats.ExtraShots;
        hp.Stats.ExtraShots = 1; go(0.05f);
        V2 second = Game.FumaPose(hp, hp.FumaClock, 1, hp.FumaStars), firstAt = Game.FumaPose(hp, hp.FumaClock, 0, hp.FumaStars);
        hp.FumaStance = 0; hp.ComboT = 0f;
        var aside = dummy(at + new V2(250f, 0f).Rotated(Game.FumaFan));
        fire(); go(0.7f);
        Console.WriteLine("  fuma extra star: {0} stars, across the circle {1:0} px, the second thrown cut {2:0.0}", hp.FumaStars, second.DistanceTo(firstAt), taken(aside));
        Check(hp.FumaStars == 2 && Math.Abs(second.DistanceTo(firstAt) - 2f * Game.FumaR(hp)) < 1f && taken(aside) >= 67f * baseDmg, "extra projectiles are more stars: fanned out as they're thrown, sharing the circle");
        hp.Stats.ExtraShots = (int)extra; hp.FumaReelCd = 9f; hp.FumaSwitchCd = 0f; swap(); go(0.5f);

        // Raising the parry: Reversal flips the orbit, speeds it up and cuts everything in its ring.
        drop();
        var inRing = dummy(at + new V2(0f, -(Game.FumaOrbitR + 30f)));
        hp.FumaRevCd = 0f;
        float spin0 = hp.FumaSpin;
        parry.Invoke(g, new object[] { hp });
        float revHit = taken(inRing), spin1 = hp.FumaSpin;
        Run(s, dt, Game.FumaRevTime + 0.2f, null, () => { hp.Pos = at; foreach (var e in keep) e.FrozenT = 5f; });
        Console.WriteLine("  fuma reversal: spin {0:0.0} -> {1:0.0} -> {2:0.0} rad/s, the ring took {3:0.0}", spin0, spin1, hp.FumaSpin, revHit);
        Check(Math.Sign(spin1) == -Math.Sign(spin0) && Math.Abs(spin1) > Game.FumaOmega * 1.4f && Math.Abs(Math.Abs(hp.FumaSpin) - Game.FumaOmega) < 0.01f
            && revHit >= hp.Weapon.Damage * Game.FumaRevMult * 0.99f, "parrying in the Orbit stance reverses the circle, faster for a while, cutting its ring");

        // With the Star Thief card (Docs/MoveSwaps.md step 3), a perfect parry keeps the shot as a small star, which flies back at its shooter.
        drop();
        g.GrantUpgrade(hp.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Star Thief"));
        var shooter = dummy(at + new V2(400f, 0f));
        bool kept = (bool)steal.Invoke(g, new object[] { hp, new Bullet { Kind = Defs.SmallShot, Shooter = shooter.Id } });
        int minis = hp.FumaMinis;
        Run(s, dt, Game.FumaStealHold + 0.8f, null, () => { hp.Pos = at; foreach (var e in keep) e.FrozenT = 5f; });
        Console.WriteLine("  fuma steal: kept {0}, {1} circling, then {2} left; the shooter took {3:0.0}", kept, minis, hp.FumaMinis, taken(shooter));
        Check(kept && minis == 1 && hp.FumaMinis == 0 && taken(shooter) >= hp.Weapon.Damage * Game.FumaStealMult * 0.99f,
            "a perfect parry in the Orbit stance steals the shot, which circles you and then flies back at whoever fired it");

        // Back in the Throw stance, a parry while the star is out catches it into orbit from where it was.
        drop();
        hp.FumaFlingCd = 9f; hp.FumaSwitchCd = 0f; swap();
        bool throwStance = hp.FumaStance == 0;
        hp.ComboT = 0f;
        fire();
        go(0.3f);
        V2 flew = Game.FumaPose(hp, hp.FumaClock, 0, 1);
        parry.Invoke(g, new object[] { hp });
        V2 caught = Game.FumaPose(hp, hp.FumaClock, 0, 1);
        Console.WriteLine("  fuma catch: throw stance {0}, star {1:0} px out, caught {2} (starts {3:0} px out)", throwStance, flew.Length, hp.FumaStance == 1, caught.Length);
        Check(throwStance && flew.Length > 150f && hp.FumaStance == 1 && hp.FumaMove == 0 && caught.DistanceTo(flew) < 1f,
            "parrying with a Fuma in flight catches it into the Orbit stance from where it was");
        hp.FumaSwitchCd = 0f; swap();
        drop();
        for (int i = 0; i < parked.Count; i++) parked[i].Pos = parkedAt[i];
    }
}
