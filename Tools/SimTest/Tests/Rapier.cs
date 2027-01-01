using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The DPS Knight's Rapier: two stances, and the switch between them a move of its own (Rapier.cs, RapierMotion.cs; Docs/RapierRework.md).
static partial class Program
{
    /// The poses are whole and the cuts cover the arcs they're drawn through; each stance plays its four steps in order, each enemy is hit once a blow with what the move
    /// does to it; Passata goes through them untouchable and marks them, Riposte sends shots back and lunges; Tempo (a stack a blow, quicker chains, the grace, the drain),
    /// skewered shots, extra projectiles, the cooldowns, a plain change of stance, the parry; the other screen sees the stance and the Tempo.
    static void RapierTest(float dt)
    {
        foreach (RpMove id in Enum.GetValues(typeof(RpMove)))
        {
            var m = RapierMotion.Of(id);
            if (m == null)
                continue;
            foreach (var h in m.Hits.Where(h => h.Kind == RpHit.Cut))
            {
                var slices = m.Slices(h.At, h.To);
                float swept = Math.Abs(m.Bearing(h.To) - m.Bearing(h.At)), had = slices.Sum(x => 2f * x.Half);
                bool order = true;
                for (int i = 1; i < slices.Count; i++)
                    order &= slices[i].T > slices[i - 1].T;
                Check(slices.Count > 2 && order && had > swept - 0.05f && had < swept + 0.1f,
                    m.Name + ": its cut lands in order all along the " + (swept * 180f / MathX.Pi).ToString("0") + " degrees the blade is drawn through (" + slices.Count + " slices)");
            }
        }

        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        var fire_ = typeof(Game).GetMethod("FireRapier", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Weapon = Defs.WeaponOf(WeaponId.Rapier);
        V2 from = new V2(500f, 450f), aimAt = new V2(900f, 450f);
        bool held = true;  // (kept where it stands)
        Func<EnemyType, V2, Enemy> put = (type, off) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, from + off, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<V2, Enemy> grunt = off => put(EnemyType.Grunt, off);
        Action<float, bool, bool> play = (time, fire, alt) =>  // pressed on the first tick
        {
            int n = (int)Math.Round(time / dt);
            for (int f = 0; f < n; f++)
            {
                if (held) me.Pos = from;
                queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = aimAt, Fire = fire && f == 0, WeaponAction = alt && f == 0 } : new PlayerInput()); }
            }
        };
        Action tempo0 = () => { me.RapierTempoF = 0f; me.RapierTempo = 0; };
        Action clear = () =>
        {
            held = true;
            play(1.6f, false, false);
            g.Enemies.Clear(); g.Bullets.Clear();
            me.Combo &= ~7; me.ComboT = me.FireCd = me.PassataCd = me.RiposteCd = me.RapierSwitchCd = me.InvulnT = 0f; me.RapierStance = 0; tempo0();
            me.Hp = me.MaxHp;
            foreach (var n in new[] { "passataLocalCd", "riposteLocalCd", "rapierSwitchLocalCd" })
                typeof(Game).GetField(n, bf).SetValue(g, 0f);
        };
        Func<Enemy, float> lost = e => { float d = e.MaxHp - e.Hp; e.Hp = e.MaxHp; return d; };
        Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 0.6f;
        float unit = me.Stats.DmgMult;
        // A stance's four steps, everyone put back before each: what each enemy took a step, then how high and how long stunned the first was, and the Tempo.
        Func<int, V2[], List<float[]>> chain = (first, spots) =>
        {
            var took = new List<float[]>(); var moves = new List<int>();
            var all = spots.Select(at => grunt(at)).ToList();
            for (int k = 0; k < 4; k++)
            {
                for (int i = 0; i < all.Count; i++) { all[i].Pos = from + spots[i]; all[i].AirT = all[i].StunT = 0f; all[i].KnockLeft = V2.Zero; }
                float air = 0f, stun = 0f;
                tempo0();
                var step = RapierMotion.Of(first + k);
                for (float t = 0f; t < step.Len + 0.01f; t += dt)
                {
                    play(dt, t == 0f, false);
                    air = Math.Max(air, all[0].AirT > 0f ? all[0].AirMax : 0f); stun = Math.Max(stun, all[0].StunT);
                }
                moves.Add(me.RapierMove);
                took.Add(all.Select(e => lost(e)).Concat(new[] { air, stun, me.RapierTempo }).ToArray());
            }
            Console.WriteLine("  {0}: {1}; took (then air, stun, Tempo) {2}", Game.RapierStanceNames[me.RapierStance], string.Join(",", moves), string.Join(" | ", took.Select(x => string.Join("/", x.Select(v => v.ToString("0.#"))))));
            Check(moves.SequenceEqual(Enumerable.Range(first, 4)), Game.RapierStanceNames[me.RapierStance] + "'s chain plays its four steps in order, each as soon as the last has played");
            return took;
        };

        // --- Point ---
        clear();
        var p = chain(1, new[] { new V2(90f, 0f), new V2(125f, 4f), new V2(90f, 70f) });
        Check(near(p[0][0], 18f * unit) && p[0][1] == 0f && p[0][2] == 0f, "the Thrust takes the nearest on its line, and only that one");
        Check(near(p[1][0], 22f * unit) && p[1][5] == 2f, "High and Low stabs twice, a Tempo for each");
        Check(near(p[2][0], 18f * unit) && p[2][3] > 0.3f && p[2][4] > 0.7f, "Envelop flicks it up into the air, stunned (" + p[2][4].ToString("0.00") + " s)");
        Check(near(p[3][0], 44f * unit) && near(p[3][1], 44f * unit) && p[3][2] == 0f, "the Heartseeker goes through everyone on the line, and nobody off it");
        play(0.02f, true, false);
        Check(me.RapierMove == (byte)RpMove.Thrust, "after the Heartseeker the chain starts over");
        play(0.4f, false, false); play(0.02f, true, false);
        Check(me.RapierMove == (byte)RpMove.HighLow, "a next step in time goes on");
        play(0.48f + Game.RapierChainWindow + 0.1f, false, false); play(0.02f, true, false);
        Check(me.RapierMove == (byte)RpMove.Thrust, "a pause past the chain window starts it over");
        clear();
        var one = grunt(new V2(90f, 0f)); var two = grunt(new V2(125f, 4f));
        play(0.04f, true, false); typeof(Game).GetMethod("ResetRapierChain", bf).Invoke(g, new object[] { me }); play(0.5f, false, false);
        Check(lost(one) == 0f, "the parry takes back a stab still on its way");
        fire_.Invoke(g, new object[] { me, me.Stats.DmgMult, 1 }); play(0.3f, false, false);
        Check(near(lost(one), 18f * unit) && near(lost(two), 18f * unit), "an extra projectile: one more enemy on a stab");

        // Shots on a stab's line are skewered: 3 at most, and no Tempo for them.
        clear();
        var shots = new List<Bullet>(); grunt(new V2(-300f, 0f));  // (somebody left, or the fight is over and the shots go)
        for (int k = 0; k < 5; k++)
            shots.Add((Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(40f + 18f * k, 0f), V2.Zero, 0f, 5f, 5f, 0, false, 0f }));
        var aside = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(60f, 80f), V2.Zero, 0f, 5f, 5f, 0, false, 0f });
        play(0.3f, true, false);
        int gone = shots.Count(b => !g.Bullets.ContainsKey(b.Id));
        Check(gone == Game.RapierSkewerMax && g.Bullets.ContainsKey(aside.Id) && me.RapierTempo == 0, "a stab skewers up to 3 enemy bullets along its line (" + gone + "), and they add no Tempo");

        // Its lunge: as far as the first body in the way.
        clear(); held = false; me.Pos = from;
        play(1.5f, false, false);
        me.Combo = (me.Combo & ~7) | 3; me.ComboT = 1f;
        play(0.6f, true, false);
        float alone = me.Pos.X - from.X;
        clear(); held = false; me.Pos = from; one = grunt(new V2(70f, 0f));
        me.Combo = (me.Combo & ~7) | 3; me.ComboT = 1f;
        play(0.6f, true, false);
        Console.WriteLine("  heartseeker: {0:0} px ahead with nobody there, {1:0} with one 70 px away", alone, me.Pos.X - from.X);
        Check(alone > 50f && me.Pos.X - from.X < 50f && lost(one) > 0f, "the Heartseeker lunges, and stops short of whoever is in the way");

        // --- Passata: through them, untouchable ---
        clear(); held = false; me.Pos = from;
        var line = new[] { new V2(60f, 20f), new V2(90f, -30f), new V2(150f, 40f) }.Select(at => grunt(at)).ToList(); var apart = grunt(new V2(60f, 260f));
        play(0.24f, false, true);
        float safe = me.InvulnT, early = line.Sum(e => e.MaxHp - e.Hp);
        play(0.2f, false, false);
        Check(line.Sum(e => e.MaxHp - e.Hp) == 0f && early == 0f && me.Pos.X > from.X + 100f, "Passata carries you through them (" + (me.Pos.X - from.X).ToString("0") + " px), the cuts still waiting");
        Check(safe > 0f, "and nothing touches you on the way");
        play(0.3f, false, false);
        Check(line.All(e => near(lost(e), 24f * unit)) && apart.Hp == apart.MaxHp, "every mark opens at once, on everyone it went past");
        Check(me.RapierStance == 1 && me.RapierMove == (byte)RpMove.Passata && s[1].Game.Players[1].RapierStance == 1, "you're in Edge, and the other screen sees it");
        Check(me.RapierTempo == 1, "a Tempo for the blow, not for each of them");

        // --- Edge ---
        held = true; play(1f, false, false); g.Enemies.Clear(); me.Combo &= ~7;
        var q = chain(5, new[] { new V2(95f, 0f), new V2(75f, 60f), new V2(-85f, 0f) });
        Check(near(q[0][0], 14f * unit) && near(q[0][1], 14f * unit) && q[0][2] == 0f, "the Crossing Cut hits everyone in front once");
        Check(near(q[1][0], 24f * unit) && q[1][3] > 0.2f, "the Moulinet cuts twice, the second from under: up they go");
        Check(near(q[2][0], 24f * unit) && near(q[2][2], 24f * unit), "the Pirouette goes all the way round, twice");
        Check(q[3][0] > 26f * unit && q[3][2] == 0f && q[3][4] > 0.3f, "the Flourish throws its crescents ahead, and the last one stuns");
        var far = grunt(new V2(270f, 0f));
        me.Combo = (me.Combo & ~7) | 3; me.ComboT = 1f; play(1.7f, true, false);
        Check(lost(far) >= 25f * unit, "its last crescent reaches well past the blade");

        // --- Riposte ---
        play(Game.RapierAltCd, false, false); g.Enemies.Clear(); g.Bullets.Clear(); held = false; me.Pos = from; me.Hp = me.MaxHp;
        play(0.12f, false, true);
        for (int k = 0; k < 3; k++)
            shoot.Invoke(g, new object[] { Defs.SmallShot, from + new V2(110f + 8f * k, 12f * k - 12f), new V2(-420f, 0f), 0f, 5f, 5f, 0, false, 0f });
        play(0.3f, false, false);
        int back = g.Bullets.Values.Count(b => b.Owner == 1);
        Check(back == 3 && me.Hp == me.MaxHp, "the Riposte's wheel sends shots back as yours (" + back + " of 3)");
        line = new[] { new V2(110f, 0f), new V2(150f, 8f) }.Select(at => grunt(at)).ToList();
        g.Bullets.Clear();
        play(0.4f, false, false);
        Check(line.All(e => near(lost(e), 30f * unit)) && me.Pos.X > from.X + 30f, "then lunges through everyone on the line");
        Check(me.RapierStance == 0 && me.RapierMove == (byte)RpMove.Riposte, "and you're back on Point");

        // --- The cooldowns ---
        play(0.6f, false, false); held = true;
        int played = me.RapierPlayed;
        clear(); play(0.1f, false, true); play(1f, false, false);  // (Passata)
        played = me.RapierPlayed; me.RiposteCd = 3f; typeof(Game).GetField("riposteLocalCd", bf).SetValue(g, 3f);
        play(0.3f, false, true);
        Check(me.RapierStance == 0 && me.RapierPlayed == played, "a switch still cooling: that change of stance is plain");
        play(Game.RapierAltCd, false, false); play(0.1f, false, true);
        Check(me.RapierStance == 1 && me.RapierMove == (byte)RpMove.Passata && me.RapierPlayed == played + 1, "five seconds later it's a move again");

        // --- Tempo ---
        clear();
        one = grunt(new V2(80f, 0f));
        fire_.Invoke(g, new object[] { me, 1f, 0 }); float slow = me.FireCd;
        play(1.6f, false, false);
        me.RapierTempoF = me.RapierTempo = Game.RapierTempoMax; me.RapierHitAgo = 0f; me.Combo &= ~7;
        fire_.Invoke(g, new object[] { me, 1f, 0 }); float quick = me.FireCd;
        Console.WriteLine("  tempo: a Thrust lasts {0:0.000} s without, {1:0.000} s at {2}", slow, quick, Game.RapierTempoMax);
        Check(Math.Abs(slow / quick - Game.RapierQuick) < 0.02f, "full Tempo plays the chain " + Game.RapierQuick + " times as quick");
        clear(); one = grunt(new V2(80f, 0f));
        for (int k = 0; k < 6; k++) { me.Combo &= ~7; me.FireCd = 0f; one.Pos = from + new V2(80f, 0f); fire_.Invoke(g, new object[] { me, 1f, 0 }); play(0.3f, false, false); }
        int built = me.RapierTempo, seen = s[1].Game.Players[1].RapierTempo;
        play(Game.RapierGrace - 0.5f, false, false);
        int kept = me.RapierTempo; bool grace = me.RapierGraceLeft > 0;
        play(1.5f, false, false);
        Console.WriteLine("  tempo: built {0} (the other screen sees {1}), {2} near the end of its grace, {3} 1.5 s later", built, seen, kept, me.RapierTempo);
        Check(built == 6 && seen == built && kept == built && grace, "a stack a hit, on every screen, held through the grace period");
        Check(me.RapierTempo < kept && me.RapierTempo >= kept - 4, "then it drains slowly");

        me.RapierStance = 1;
        me.Weapon = Defs.WeaponOf(WeaponId.Greatsword);
        play(0.1f, false, false);
        Check(me.RapierStance == 0 && me.RapierTempo == 0, "another weapon leaves the stance and the Tempo behind");
        s[0].Leave(""); s[1].Leave("");
    }
}
