using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The Arc Knuckles (Core/ArcKnuckles.cs, ArcKnucklesChain.cs; Docs/ArcKnuckles.md): the Knight DPS's fourth weapon.
// Sky Breaker's six moves, held and clicked, the Chain Fist at every step of it and in the air, on the floor and on a heavy one, the Haymaker's
// throw, half the cooldown back for a catch that dies, hanging over the one spot, a shield, the idle and parry resets, the Counter Hammer, the other player's view.
static partial class Program
{
    static void ArcKnucklesTest(float dt)
    {
        // The lobby: the Knight DPS has a fourth weapon; roles without one keep three.
        Check(Defs.WeaponCount(Role.Dps, Kit.Knight) == 4 && Defs.Weapon(Role.Dps, Kit.Knight, 3).Id == WeaponId.ArcKnuckles,
            "the Knight DPS's fourth weapon key is the Arc Knuckles");
        var three = Enumerable.Range(0, 3).SelectMany(r => Enum.GetValues(typeof(Kit)).Cast<Kit>().Where(k => (int)k < Defs.KitCount).Select(k => ((Role)r, k)))
            .Where(rk => Defs.WeaponLimit(rk.Item1, rk.Item2) == 3).ToList();  // (whichever still have three: more get a 4th over time)
        Check(three.All(rk => Defs.WeaponCount(rk.Item1, rk.Item2) == 3 && Defs.Weapon(rk.Item1, rk.Item2, 3) == Defs.Weapon(rk.Item1, rk.Item2, 0)),
            "roles without a 4th weapon keep three (a fourth pick they don't have is their first weapon)");
        Check(Defs.WeaponOf(WeaponId.ArcKnuckles).Name == "Arc Knuckles", "the Arc Knuckles have their definition");

        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Weapon = Defs.Weapon(Role.Dps, Kit.Knight, 3);
        me.Hp = me.MaxHp;
        float baseDmg = me.Weapon.Damage * me.Stats.DmgMult;
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<Enemy, float> Took = en => { float t = en.MaxHp - en.Hp; en.Hp = en.MaxHp; return t; };
        Action Clear = () => { foreach (var en in new List<Enemy>(g.Enemies.Values)) g.Enemies.Remove(en.Id); g.Bullets.Clear(); };
        var heard = new HashSet<Sfx>();
        var other = s[1].Game;
        bool untouchable = false;
        var moves = new List<KnuckleMove>();       // each move as it starts
        var seenOver = new HashSet<FxKind>();      // what the other player's game drew
        byte count = me.KnuckleCount;
        // seconds of input: Fire held, the weapon-action key pressed at the start
        Action<float, V2, bool, bool> Step = (secs, cursor, fire, alt) =>
        {
            for (int f = 0; f < Math.Max(1, (int)Math.Round(secs / dt)); f++)
            {
                queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = cursor, Fire = fire, WeaponAction = alt && f < 2 } : new PlayerInput()); }
                foreach (var c in g.Sounds) heard.Add(c.Sfx);
                g.Sounds.Clear();
                untouchable |= me.InvulnT > 0f;
                if (me.KnuckleCount != count) { count = me.KnuckleCount; moves.Add(me.KnuckleMove); }
                foreach (var fx in other.Effects) seenOver.Add(fx.Kind);
            }
        };
        // Up to a move (Fire held; it has just begun), or false after 4 s.
        Func<KnuckleMove, V2, bool> Upto = (move, cursor) =>
        {
            for (float t = 0f; t < 4f; t += dt)
            {
                byte was = me.KnuckleCount;
                Step(dt, cursor, true, false);
                if (me.KnuckleCount != was && me.KnuckleMove == move)
                    return true;
            }
            return false;
        };
        Action Fresh = () => { Clear(); Step(Game.KnuckleChainCd + 0.1f, new V2(900f, 500f), false, false); moves.Clear(); heard.Clear(); seenOver.Clear(); untouchable = false; };
        V2 S = new V2(500f, 500f), ahead = S + new V2(300f, 0f);
        me.Pos = S;
        Fresh();

        // Sky Breaker: held, the six in order; the Uppercut takes the group up with you, the Flurry keeps it there, the Hammer brings it all down.
        var a = Dummy(S + new V2(57f, 0f));
        var b = Dummy(S + new V2(72f, 22f));
        Check(me.KnuckleStep == 0 && !me.KnuckleAir, "the Arc Knuckles start at the Jab, on the floor");
        Step(dt, ahead, true, false);
        Step(0.15f, ahead, false, false);
        Check(me.KnuckleMove == KnuckleMove.Jab && Math.Abs(Took(a) - baseDmg * Game.KnuckleJabMult) < 0.1f && moves.Count == 1, "a click is one move, the Jab (70%)");
        Check(Upto(KnuckleMove.Uppercut, ahead), "held, it runs on: the Cross, the Hook, the Rising Uppercut");
        Took(b);
        float punches = Took(a);
        Step(0.2f, ahead, true, false);
        Check(Math.Abs(punches - baseDmg * (Game.KnuckleCrossMult + Game.KnuckleHookMult)) < 0.1f && Game.Airborne(a) && Game.Airborne(b) && me.KnuckleAir && a.StunT > 0f, "the Uppercut throws the group up, stunned, and you go up with it");
        Check(other.Players[1].KnuckleAir && other.Players[1].KnuckleMove == KnuckleMove.Uppercut, "the other player sees you up there");
        Check(Upto(KnuckleMove.Flurry, ahead), "the Air Flurry is next");
        Took(a);
        Check(Upto(KnuckleMove.Hammer, ahead), "then the Meteor Hammer");
        float flurry = Took(a) / Game.LaunchMult;  // (in the air: +25%)
        Check(Math.Abs(flurry - baseDmg * (Game.FlurryMult * 4f + Game.FlurryEndMult)) < 0.3f && Game.Airborne(a) && me.KnuckleAir, "five punches up there, and the enemy still is (" + flurry + ")");
        V2 a0 = a.Pos;
        Step(Game.KnuckleLand[5] + 0.1f, ahead, true, false);
        float hammer = Took(a);
        Check(hammer > baseDmg * Game.KnuckleHammerMult - 0.1f && !me.KnuckleAir && !Game.Airborne(a) && a.Pos.X > a0.X + 10f, "it lands on it: everyone back on the floor, shoved (" + hammer + ")");
        Check(moves.Count == 6 && seenOver.Contains(FxKind.KnuckleSlam) && seenOver.Contains(FxKind.KnuckleHit) && heard.Contains(Sfx.KnuckleSlam), "six moves (" + string.Join(", ", moves) + "), its shockwave seen by the other player");
        Check(Upto(KnuckleMove.Jab, ahead), "held on, it starts over");

        // Too long without a move, or down on the floor with the rest of it in the air: it starts over.
        Fresh();
        Upto(KnuckleMove.Cross, ahead);
        Step(0.5f, ahead, false, false);
        bool kept = me.KnuckleStep == 2;
        Step(Game.KnuckleIdle, ahead, false, false);
        Check(kept && me.KnuckleStep == 0, "the combo waits a moment for the next click, then starts over");
        Upto(KnuckleMove.Flurry, ahead);
        Step(0.42f + Game.KnuckleHang + 0.1f, ahead, false, false);
        Check(!me.KnuckleAir && me.KnuckleStep == 0, "hanging in the air runs out: down again, and it starts over");

        // The Chain Fist at every step of it: it catches the enemy, brings it to you, the Haymaker throws it, and the combo goes on where it was.
        var order = new[] { KnuckleMove.Jab, KnuckleMove.Cross, KnuckleMove.Hook, KnuckleMove.Uppercut, KnuckleMove.Flurry, KnuckleMove.Hammer };
        for (int k = 0; k < 6; k++)
        {
            Fresh();
            me.Pos = S;
            Check(Upto(order[k], ahead), order[k] + " comes round");
            var next = order[(k + 1) % 6];
            Step(k == 5 ? Game.KnuckleLand[5] + 0.05f : k == 4 ? 0.3f : k == 3 ? 0.2f : 0.1f, ahead, true, false);  // (it has landed)
            bool air = me.KnuckleAir;
            var far = Dummy(me.Pos + new V2(190f, 0f));
            var past = Dummy(me.Pos + new V2(170f, 0f) + new V2(0f, 70f));
            moves.Clear(); heard.Clear();
            Step(dt, far.Pos, true, true);
            Check(me.KnuckleMove == KnuckleMove.ChainFist && me.KnuckleTarget == far.Id, "after the " + order[k] + (air ? ", in the air" : "") + ": the Chain Fist, at once");
            bool up = false;
            for (float t = 0f; t < 0.6f && !me.KnuckleHooked; t += dt)
            {
                Step(dt, ahead, true, false);
                up |= Game.Airborne(far);
            }
            float gap = far.Pos.DistanceTo(me.Pos) - far.Radius - me.Def.BodyR;
            Check(me.KnuckleHooked && gap < 20f && far.StunT > 0.4f && Took(far) >= baseDmg * Game.KnuckleChainMult - 0.1f && up == air, "it reels the enemy in to your fist" + (air ? ", up in the air with you" : "") + " (" + gap + " px)");
            Check(Took(past) >= baseDmg * Game.KnuckleShockMult - 0.1f && past.Charged && far.Charged, "its lightning jumps to the one beside it");
            Check(me.KnuckleAir == air, "you're where you were");
            past.Pos = me.Pos + new V2(170f, 0f);
            Step(0.2f, ahead, true, false);
            Check(moves.Contains(KnuckleMove.Haymaker) && !me.KnuckleHooked && Took(far) >= baseDmg * Game.KnuckleHayMult - 0.1f, "held Fire throws the Haymaker");
            Step(0.24f, ahead, true, false);
            Check(far.Pos.X > me.Pos.X + 110f && Took(past) >= baseDmg * Game.KnuckleThrowMult - 0.1f, "which throws it through the one behind it");
            Step(0.12f, ahead, true, false);
            Check(moves.Last() == next && (moves.Count == 5 || moves.Count == 4), "and the combo goes on with the " + next + " (" + string.Join(", ", moves) + ")");
        }
        Check(heard.Contains(Sfx.KnuckleRocket) && heard.Contains(Sfx.KnuckleGrab) && heard.Contains(Sfx.KnuckleThrow) && seenOver.Contains(FxKind.KnuckleArc), "with its sounds, and its lightning seen by the other player");

        // Cut off before it lands, a move isn't lost: it's still the next one.
        Fresh();
        me.Pos = S;
        a = Dummy(S + new V2(60f, 0f));
        Upto(KnuckleMove.Uppercut, ahead);
        Took(a);
        Step(0.05f, ahead, false, true);
        Step(0.2f, ahead, false, false);
        Check(me.KnuckleStep == 3 && !me.KnuckleAir, "a Chain Fist cuts off an Uppercut before it lands: it's still to come");
        Step(0.02f, ahead, true, true);
        Step(0.5f, ahead, false, false);
        Check(moves.Count(m => m == KnuckleMove.ChainFist) == 1, "it has a cooldown");

        // Up in the air you stay over the one spot: no walking, no Dodge; down again, you walk.
        Fresh();
        me.Pos = S;
        Action<float, bool> Walk = (secs, dodge) =>
        {
            for (int f = 0; f < (int)Math.Round(secs / dt); f++)
            {
                queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = me.Pos + new V2(300f, 0f), Move = new V2(0f, 1f), Dodge = dodge && f == 0 } : new PlayerInput()); }
            }
        };
        Upto(KnuckleMove.Uppercut, ahead);
        Step(0.2f, ahead, false, false);
        V2 spot = me.Pos;
        int dodges = g.Dodges;
        Walk(0.3f, true);
        Check(me.KnuckleAir && me.Pos.CloserThan(spot, 0.5f) && g.Dodges == dodges, "in the air off the Uppercut you can't walk or Dodge");
        Walk(1.2f, false);
        Check(!me.KnuckleAir && me.Pos.FartherThan(spot, 20f), "back on the floor you walk again");

        // What the Chain Fist caught dies: half the cooldown comes off, on the host and in your own game. By the fist, by the Haymaker, a heavy one too; not
        // someone the lightning killed, nor one you let go of.
        foreach (int how in new[] { 0, 1, 2, 3, 4 })
        {
            Fresh();
            me.Pos = S;
            var caught = Dummy(S + new V2(190f, 0f));
            if (how == 2)
            {
                g.Enemies.Remove(caught.Id);
                caught = (Enemy)spawn.Invoke(g, new object[] { FirstEnemy(d => d.Heavy && !d.IsBoss), S + new V2(190f, 0f), 0f, 0, false });
                caught.MaxHp = caught.Hp = 1e5f; caught.Speed = 0f; caught.FireT = 99f; caught.SpawnT = 0f;
            }
            var by = Dummy(caught.Pos + new V2(0f, 60f));
            if (how == 0) caught.Hp = 1f;
            if (how == 3) by.Hp = 1f;
            byte kills = me.KnuckleGrabKills;
            Step(dt, caught.Pos, false, true);
            float ran = dt;
            Step(0.6f, ahead, false, false);
            ran += 0.6f;
            if (how == 1 || how == 2) { caught.Hp = 1f; Step(0.3f, ahead, true, false); ran += 0.3f; }
            if (how == 4) { Step(Game.KnuckleHookTime, ahead, false, false); caught.Hp = 1f; Step(0.5f, caught.Pos, true, false); ran += Game.KnuckleHookTime + 0.5f; }
            float want = Game.KnuckleChainCd * (how < 3 ? 1f - Game.KnuckleGrabRefund : 1f) - ran;
            bool died = (how == 3 ? by : caught).Hp <= 0f;
            Check(died && me.KnuckleGrabKills == (byte)(kills + (how < 3 ? 1 : 0)) && Math.Abs(g.ChainFistLocalCd - want) < 0.1f && Math.Abs(me.KnuckleChainCd - want) < 0.2f,
                (how == 0 ? "the fist kills what it catches: half its cooldown back" : how == 1 ? "the Haymaker kills the catch: half back" : how == 2 ? "a heavy one too" : how == 3 ? "one its lightning killed: nothing back" : "one you had let go of: nothing back") + " (" + g.ChainFistLocalCd + " s left, " + want + ")");
        }

        // Nothing there: out and back, and the combo goes on.
        Fresh();
        Step(dt, ahead, false, true);
        Step(0.6f, ahead, false, false);
        Check(string.Join(",", moves) == "ChainFist,Return" && !me.KnuckleHooked, "a Chain Fist at nothing comes back empty");
        Upto(KnuckleMove.Jab, ahead);
        Check(me.KnuckleMove == KnuckleMove.Jab, "and the combo goes on");

        // A heavy one stays: the chain pulls you to it, untouchable, from the air too, and the Haymaker hits it harder.
        foreach (bool air in new[] { false, true })
        {
            Fresh();
            me.Pos = S;
            if (air) { Upto(KnuckleMove.Uppercut, ahead); Step(0.25f, ahead, true, false); }
            var big = (Enemy)spawn.Invoke(g, new object[] { FirstEnemy(d => d.Heavy && !d.IsBoss), me.Pos + new V2(210f, 0f), 0f, 0, false });
            big.MaxHp = big.Hp = 1e5f; big.Speed = 0f; big.FireT = 99f; big.SpawnT = 0f;
            V2 stood = big.Pos;
            untouchable = false;
            Step(dt, big.Pos, false, true);
            Step(0.55f, big.Pos, false, false);
            float gap = big.Pos.DistanceTo(me.Pos) - big.Radius - me.Def.BodyR;
            Check(me.KnuckleMove == KnuckleMove.Drag && gap < 25f && gap > -2f && big.Pos.CloserThan(stood, 2f) && untouchable && me.KnuckleAir == air, "a heavy one stays and pulls you to it, untouchable" + (air ? ", in the air" : "") + " (" + gap + " px)");
            Took(big);
            Step(0.2f, big.Pos, true, false);
            float hay = Took(big);
            Check(Math.Abs(hay - baseDmg * (Game.KnuckleHayMult + Game.KnuckleHayHeavy)) < 0.2f && big.Pos.CloserThan(stood, 60f), "the Haymaker hits it harder instead of throwing it (" + hay + ")");
        }

        // The Haymaker not thrown: the catch is let go. The parry ends the combo and lets it go too.
        Fresh();
        me.Pos = S;
        a = Dummy(S + new V2(190f, 0f));
        Step(dt, a.Pos, false, true);
        Step(0.6f, a.Pos, false, false);
        bool hooked = me.KnuckleHooked;
        Step(Game.KnuckleHookTime, a.Pos, false, false);
        Check(hooked && !me.KnuckleHooked, "a catch you don't hit is let go");
        Upto(KnuckleMove.Flurry, ahead);
        for (int f = 0; f < 6; f++)
        {
            queue.Clear();
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = ahead, Parry = true } : new PlayerInput()); }
        }
        Check(me.KnuckleStep == 0 && me.KnuckleMove == KnuckleMove.None && !me.KnuckleAir, "raising the parry starts it over, on the floor");
        Fresh();

        // With the Counter Hammer card (Docs/MoveSwaps.md step 3), a perfect parry arms it: the next click is the gold slam.
        g.GrantUpgrade(1, Array.FindIndex(Upgrades.All, u => u.Name == "Counter Hammer"));
        Clear();
        V2 from = new V2(500f, 450f);
        Action<int, bool, bool> Pinned = (frames, fire, parry) =>
        {
            for (int f = 0; f < frames; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = new V2(800f, 450f), Fire = fire && f < 2, Parry = parry } : new PlayerInput()); }
                foreach (var c in g.Sounds) heard.Add(c.Sfx);
                g.Sounds.Clear();
            }
        };
        var hd = Dummy(new V2(560f, 452f));
        Pinned(40, false, false);
        shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(50f, 34f), new V2(-330f, -224f), 0f, 2f, 10f, 0, false, 0f });  // (off the dummy's line)
        Pinned(12, false, true);
        Check(me.KnuckleArmed && heard.Contains(Sfx.KnuckleArm), "a perfect parry arms the Counter Hammer (the coils are heard charging)");
        Pinned(10, false, false);
        Check(s[1].Game.Players[1].KnuckleArmed, "the other player sees it armed (the pips go gold)");
        Took(hd);
        Pinned(2, true, false);
        Check(!me.KnuckleArmed, "the next click is the Counter Hammer");
        Pinned(30, false, false);
        float counter = Took(hd);
        Check(Math.Abs(counter - baseDmg * Game.KnuckleCounterMult) < 0.6f && heard.Contains(Sfx.KnuckleCounter), "it lands for 317% with its own sound (" + counter + ")");
        Pinned(40, false, false);
        shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(50f, 34f), new V2(-330f, -224f), 0f, 2f, 10f, 0, false, 0f });
        Pinned(12, false, true);
        bool armed = me.KnuckleArmed;
        Pinned((int)((Game.KnuckleArmTime + 0.3f) / dt), false, false);
        Check(armed && !me.KnuckleArmed, "an unused Counter Hammer fades after 3 s");

        // A thrown enemy stops at a wall: carried at throw speed, a frame at a time, it never crosses to the far side.
        Clear();
        var tgt = Dummy(S);
        g.DevSetLayout(HubCross);
        Solid wall = default(Solid);
        bool found = false;
        foreach (var so in g.ActiveLayout.Solids)
            if (!so.Edge && !so.Round && (!found || Math.Min(so.HW, so.HH) < Math.Min(wall.HW, wall.HH))) { wall = so; found = true; }
        Check(found, "the Cross floor plan has a wall to throw into");
        if (found)
        {
            bool across = wall.HW <= wall.HH;  // throw across its thin side
            V2 dir = across ? new V2(1f, 0f) : new V2(0f, 1f);
            float half = across ? wall.HW : wall.HH;
            tgt.Pos = wall.Pos - dir * (half + tgt.Radius + 30f);
            bool stopped = false;
            for (int f = 0; f < 30 && !stopped; f++)
                stopped = g.KnuckleCarry(tgt, tgt.Pos + dir * Game.KnuckleThrowSpeed * dt);
            float past = (tgt.Pos - wall.Pos).X * dir.X + (tgt.Pos - wall.Pos).Y * dir.Y;
            Check(stopped && past < -half, "a thrown enemy stops on its own side of a wall, not through it (" + past + ")");
        }
        g.DevSetLayout(LayoutId.Open);

        s[0].Leave(""); s[1].Leave("");
    }
}
