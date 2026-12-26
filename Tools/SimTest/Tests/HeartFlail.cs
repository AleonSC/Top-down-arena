using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Healer Hemomancer's fourth weapon, the Heart Flail (HeartFlail.cs).
static partial class Program
{
    /// A click winds up at once and swings the heart: it hits, bleeds and shoves the enemy on its arc (not one behind), quickens the beat and
    /// its blood drops heal the hurt ally; the third click smashes over a shield and stuns; the chain catches an enemy too close for the
    /// heart, a click yanks it in, and a boss is never caught; holding spins it, healing the ally near you each beat; a wall stops it; at
    /// 180 beats the next beat is a Cardiac Burst; Alt throws it to the cursor, harder out of a spin, short of a wall; it roots and heals,
    /// Alt again ruptures it and it comes home; the other screen's own flail follows; Pacemaker is its card.
    static void HeartFlailTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Heart", Role.Healer, 3, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.HeartFlail && Defs.WeaponCount(Role.Healer, Kit.Hemomancer) == 4, "the Healer Hemomancer's fourth key is the Heart Flail (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), right = from + new V2(400f, 0f);
        Func<EnemyType, V2, Enemy> Dummy = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        V2 allyPos = from + new V2(-60f, 120f);
        V2 aim = right;
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; ally.Pos = allyPos; client.Game.Players[2].Pos = allyPos; queue.Clear();
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s) { x.Poll(); ally.Pos = allyPos; x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt } : new PlayerInput()); }
                client.Game.Update(dt);
            }
        };
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        float unit = me.Weapon.Damage * me.Stats.DmgMult;
        Action Clear = () => { g.Enemies.Clear(); g.Bullets.Clear(); queue.Clear(); Step(1.8f, false, false); };
        Clear();

        // a click: the Swing
        var ahead = Dummy(EnemyType.Grunt, from + new V2(95f, 0f));
        var behind = Dummy(EnemyType.Grunt, from + new V2(-105f, 0f));
        ally.Hp = ally.MaxHp * 0.5f;
        float allyHp0 = ally.Hp;
        int bpm0 = me.HfBpm;
        Step(dt * 2f, true, false);
        Check(me.HfMode == Game.HfSwing, "the wind-up starts as you press, not when you let go");
        float first = -1f;
        V2 a0 = ahead.Pos;
        for (int f = 0; f < 0.6f / dt; f++)
        {
            Step(dt, false, false);
            if (first < 0f && took(ahead) > 0f) first = (f + 3) * dt;
        }
        Check(took(ahead) >= unit * 0.9f, "a click swings the heart through the enemy ahead (" + took(ahead).ToString("0.#") + ")");
        Check(first > 0.25f && first < 0.45f, "about 0.35 s after the press (" + first.ToString("0.00") + ")");
        Check(took(behind) == 0f, "and not the one behind you");
        Check(ahead.BleedT > 0f, "the hit makes it bleed");
        Check(ahead.Pos.DistanceTo(a0) > 50f, "and shoves it (" + ahead.Pos.DistanceTo(a0).ToString("0") + " px)");
        Check(me.HfBpm > bpm0, "the hit quickens the beat (" + bpm0 + " -> " + me.HfBpm + ")");
        Step(Game.HfDropFlight + 0.1f, false, false);
        Check(ally.Hp >= allyHp0 + Game.HfDrops * Game.HfDropHeal - 0.5f, "its blood drops heal the hurt ally 3 x 6 (" + (ally.Hp - allyHp0).ToString("0.#") + ")");
        Check(client.Game.Players[1].HfBpm == me.HfBpm, "the beat reaches the other screen (" + client.Game.Players[1].HfBpm + ")");

        // three clicks: the third is a Smash, over a shield that stops the first two
        Clear();
        var shield = Dummy(EnemyType.RiotShield, from + new V2(92f, 0f));
        shield.ShieldHp = shield.ShieldMax = 1e6f;
        shield.Facing = MathX.Pi;
        float beforeSmash = -1f;
        bool smashed = false, stunned = false;
        for (int c = 0; c < 3; c++)
        {
            if (c == 2) beforeSmash = took(shield);
            for (int f = 0; f < 0.75f / dt; f++)
            {
                shield.Pos = from + new V2(92f, 0f); shield.KnockLeft = V2.Zero; shield.Facing = MathX.Pi;
                Step(dt, f < 3, false);
                smashed |= me.HfMode == Game.HfSmash;
                stunned |= shield.StunT > 0.5f;
            }
        }
        Check(beforeSmash == 0f && shield.ShieldHp < shield.ShieldMax, "a riot shield stops the first two swings, and wears (" + beforeSmash.ToString("0.#") + ")");
        Check(smashed && took(shield) >= unit * 0.9f, "the third click smashes down over it (" + took(shield).ToString("0.#") + ")");
        Check(stunned, "and stuns it");

        // too close for the heart: the chain catches it; a click yanks it in
        Clear();
        var close = Dummy(EnemyType.Grunt, from + new V2(58f, 0f));
        Step(dt * 3f, true, false);
        bool caught = false, caughtThere = false;
        for (int f = 0; f < 0.7f / dt; f++)
        {
            Step(dt, false, false);
            caught |= me.HfMode == Game.HfCaught && me.HfHeld == close.Id;
            caughtThere |= client.Game.HfRigOf(client.Game.Players[1]).HeldId == close.Id;
        }
        Check(caught && caughtThere, "the chain catches an enemy too close for the heart, on both screens (" + caught + ", " + caughtThere + ")");
        Check(close.StunT > 0f && took(close) >= unit * Game.HfCatchMult * 0.9f, "it's held, for half a hit (" + took(close).ToString("0.#") + ")");
        float t0 = took(close);
        Step(dt * 3f, true, false);
        Step(0.5f, false, false);
        Check(close.Pos.DistanceTo(from) < 56f && took(close) >= t0 + unit * 0.9f && close.StunT > 0.4f, "a click yanks it to your feet, hit and stunned (" + close.Pos.DistanceTo(from).ToString("0") + " px, " + (took(close) - t0).ToString("0.#") + ")");
        Clear();
        var boss = Dummy(EnemyType.Brute, from + new V2(62f, 0f));
        boss.Def = Defs.Get(EnemyType.Colossus);
        caught = false;
        for (int f = 0; f < 3f / dt; f++)
        {
            Step(dt, f % 20 < 3, false);
            caught |= me.HfMode == Game.HfCaught;
        }
        Check(!caught && took(boss) > unit, "a boss is hit but never caught (" + took(boss).ToString("0") + ")");

        // held: the Spin
        Clear();
        var left = Dummy(EnemyType.Grunt, from + new V2(-100f, 0f));
        var up = Dummy(EnemyType.Grunt, from + new V2(0f, -102f));
        allyPos = from + new V2(-40f, 135f);
        ally.Hp = ally.MaxHp * 0.4f;
        float allyHp1 = ally.Hp;
        bool spinSeen = false, pulse = false;
        float off = 0f;
        for (int f = 0; f < 3f / dt; f++)
        {
            Step(dt, true, false);
            spinSeen |= me.HfMode == Game.HfSpin && client.Game.Players[1].HfMode == Game.HfSpin;
            pulse |= client.Game.Effects.Any(e => e.Kind == FxKind.HeartPulse);
            if (f * dt > 2f) off = Math.Max(off, client.Game.HfRigOf(client.Game.Players[1]).Heart.DistanceTo(me.HfPos));
        }
        Check(spinSeen, "holding Fire spins the heart, on both screens");
        Check(took(left) > 0f && took(up) > 0f, "the spin hits all round you (" + took(left).ToString("0") + ", " + took(up).ToString("0") + ")");
        Check(off < 90f, "the other screen's heart keeps with the host's (" + off.ToString("0") + " px at most)");
        Check(pulse && ally.Hp > allyHp1 + Game.HfPulseHeal - 0.5f, "each beat while spinning heals the ally near you (" + (ally.Hp - allyHp1).ToString("0.#") + ")");
        Step(0.2f, false, false);
        Check(me.HfMode == Game.HfRest, "letting go lets the heart coast back to your side");

        // the Cardiac Burst
        Clear();
        var near = Dummy(EnemyType.Grunt, from + new V2(150f, 0f));
        ally.Hp = ally.MaxHp * 0.4f;
        float allyHp2 = ally.Hp;
        var hf = typeof(Game).GetField("hfHost", flags).GetValue(g) as System.Collections.IDictionary;
        var h = hf[1];
        h.GetType().GetField("BpmF").SetValue(h, Game.HfBpmMax);
        V2 n0 = near.Pos;
        bool burst = false;
        for (int f = 0; f < 0.6f / dt; f++)
        {
            Step(dt, false, false);
            burst |= client.Game.Effects.Any(e => e.Kind == FxKind.HeartBurst);
        }
        Check(burst && ally.Hp >= allyHp2 + Game.HfBurstHeal - 0.5f, "at 180 beats the next beat is a Cardiac Burst that heals 30 (" + (ally.Hp - allyHp2).ToString("0.#") + ")");
        Check(near.Pos.X - n0.X > 40f, "and shoves the enemies round you (" + (near.Pos.X - n0.X).ToString("0") + " px)");
        Check(me.HfBpm <= Game.HfBpmMin + 1f, "and the beat starts over at 60 (" + me.HfBpm + ")");

        // Alt: Open Heart
        Clear();
        V2 spot = from + new V2(250f, 0f);
        var there = Dummy(EnemyType.Grunt, spot + new V2(30f, 0f));
        allyPos = spot + new V2(0f, 120f);
        ally.Hp = ally.MaxHp * 0.3f;
        float allyHp3 = ally.Hp;
        aim = spot;
        Step(dt * 2f, false, true);
        Step(dt * 2f, false, false);
        Check(me.HfMode == Game.HfFly && me.HfCd > Game.HfThrowCd - 0.3f, "Alt throws the heart and starts the 12 s cooldown (" + me.HfCd.ToString("0.0") + ")");
        Func<float> Land = () =>
        {
            float t = 0f;
            for (; t < 2.5f && me.HfMode != Game.HfRoot; t += dt)
                Step(dt, false, false);
            return t;
        };
        float flew = Land();
        Check(me.HfMode == Game.HfRoot && me.HfPos.DistanceTo(spot) < 8f && flew < 1.3f, "it comes round, lands at the cursor and roots (" + me.HfPos.DistanceTo(spot).ToString("0") + " px off, " + flew.ToString("0.00") + " s)");
        float standing = took(there);
        Check(standing >= unit * Game.HfLandMult * 0.9f, "the landing hits the enemy by it (" + standing.ToString("0.#") + ")");
        Step(Game.HfRootTime - 0.1f, true, false);
        Check(ally.Hp >= allyHp3 + Game.HfVeinHps * 2.5f, "its veins heal the ally near it about 8 a second (" + (ally.Hp - allyHp3).ToString("0.#") + ")");
        Check(client.Game.Players[1].HfMode == Game.HfRoot && client.Game.HfRigOf(client.Game.Players[1]).Heart.DistanceTo(spot) < 12f, "the other screen sees it rooted there");
        Step(1.4f, false, false);
        Check(me.HfMode == Game.HfRest, "then it reels back to you");
        Step(dt * 2f, false, true);
        Step(dt * 2f, false, false);
        Check(me.HfMode != Game.HfFly, "Alt does nothing while it cools down");

        // out of a full spin it lands harder; Alt again: Rupture
        Clear();
        there = Dummy(EnemyType.Grunt, spot + new V2(0f, 30f));
        var ring = Dummy(EnemyType.Grunt, spot + new V2(0f, -105f));
        Step(2.6f, true, false);
        me.HfCd = 0f;
        Step(dt * 2f, true, true);
        Land();
        Check(took(there) > standing * 1.4f, "thrown out of a full spin it lands harder (" + took(there).ToString("0.#") + ")");
        Check(took(ring) == 0f, "the landing doesn't reach the one 105 px off");
        Step(0.3f, false, false);
        bool rupture = false;
        Step(dt, false, true);
        for (int f = 0; f < 0.2f / dt; f++)
        {
            Step(dt, false, false);
            rupture |= client.Game.Effects.Any(e => e.Kind == FxKind.HeartPulse && e.Pos2.Y == Game.HfFxRupture);
        }
        Check(rupture && took(ring) >= unit * 0.9f && ring.BleedT > 0f, "Alt again bursts the heart, bleeding all round it (" + took(ring).ToString("0.#") + ")");
        Check(me.HfMode == Game.HfReel || me.HfMode == Game.HfRest, "and it comes home at once, its healing given up (" + me.HfMode + ")");

        // a bot: clicks for one enemy (so its third is a Smash), spins in a crowd, and ruptures a heart nobody needs
        var seen = new HashSet<int>();
        Action<float> Bot = secs => { seen.Clear(); g.BotLevel = BotSkill.Expert; g.Bot = true; for (int f = 0; f < secs / dt; f++) { Step(dt, false, false); seen.Add(me.HfMode); } g.Bot = false; };
        Clear();
        ally.Hp = ally.MaxHp; me.Hp = me.MaxHp; me.HfCd = 99f;
        Dummy(EnemyType.Brute, from + new V2(95f, 0f));
        Bot(5f);
        Check(seen.Contains(Game.HfSwing) && seen.Contains(Game.HfSmash) && !seen.Contains(Game.HfSpin), "a bot clicks at one enemy: swings and Smashes (" + string.Join(" ", seen) + ")");
        Clear();
        Dummy(EnemyType.Grunt, from + new V2(60f, 0f));
        Bot(3f);
        Check(seen.Contains(Game.HfCaught), "a bot catches one too close (" + string.Join(" ", seen) + ")");
        Clear();
        for (int i = 0; i < 5; i++) Dummy(EnemyType.Brute, from + V2.FromAngle(i * MathX.Tau / 5f) * 100f);
        me.HfCd = 99f;
        Bot(3f);
        Check(seen.Contains(Game.HfSpin), "a bot spins in a crowd (" + string.Join(" ", seen) + ")");
        Clear();
        for (int i = 0; i < 4; i++) Dummy(EnemyType.Grunt, from + new V2(220f, 0f) + V2.FromAngle(i * MathX.Tau / 4f) * 50f);
        me.HfCd = 0f; rupture = false;
        for (int f = 0; f < 4f / dt && !rupture; f++)
        {
            me.Hp = me.MaxHp; ally.Hp = ally.MaxHp;
            Bot(dt);
            rupture = g.Effects.Any(e => e.Kind == FxKind.HeartPulse && e.Pos2.Y == Game.HfFxRupture);
        }
        Check(rupture, "a bot throws the heart into a pack and ruptures it");

        // Pacemaker
        var card = Upgrades.All.First(u => u.Name == "Pacemaker");
        Check(card.Weapons != null && card.Weapons.Contains(WeaponId.HeartFlail), "Pacemaker is the Heart Flail's card");
        card.Apply(me.Stats);
        Check(me.Stats.HfBpmMult > 1.4f && me.Stats.HfPulseMult > 1.4f, "Pacemaker: the beat quickens faster and pulses heal more");
    }

    /// The rig alone (HeartFlailRig.cs): it never runs away or stretches; the chain catches at every angle too close for the heart and never
    /// a boss; a swing strikes a boss once; a wall stops the heart, and it slips free if it's stuck behind one; how long a tick takes.
    static void HeartFlailRigTest(float dt)
    {
        var none = new Action<HeartFlailRig>(r => { });
        Func<float, Func<float, bool>, Action<HeartFlailRig>, Action<HeartFlailRig, float>, HeartFlailRig> Go = (secs, fire, feed, each) =>
        {
            var r = new HeartFlailRig();
            r.Reset(V2.Zero, 0f);
            for (float t = 0f; t < secs; t += dt)
            {
                r.Events.Clear();
                r.Trigger(dt, fire(t));
                r.BeginFoes();
                feed(r);
                r.Step(dt, V2.Zero, 0f);
                each(r, t);
            }
            return r;
        };
        Func<float, bool> click = t => t < 0.07f, hold = t => true;

        // a minute of wild input in a crowd
        double top = 0, longest = 0;
        bool nan = false;
        var lens = new List<double>();
        Go(60f, t => Math.Sin(t * 3.1f) + Math.Sin(t * 7.3f) > 0, r => { for (int i = 0; i < 5; i++) r.AddFoe(i + 1, V2.FromAngle(i * 1.25f) * (70f + 25f * (float)Math.Sin(i * 2f)), 10.5f, 34f, 1f, false, i == 2, dt); }, (r, t) =>
        {
            double l = 0;
            for (int i = 0; i < HeartFlailRig.N; i++)
            {
                double x = r.P[i * 3 + 3] - r.P[i * 3], y = r.P[i * 3 + 4] - r.P[i * 3 + 1], z = r.P[i * 3 + 5] - r.P[i * 3 + 2];
                l += Math.Sqrt(x * x + y * y + z * z);
            }
            nan |= double.IsNaN(l) || double.IsNaN(r.Speed);
            lens.Add(l);
            top = Math.Max(top, r.Speed); longest = Math.Max(longest, l);
        });
        lens.Sort();
        Check(!nan && top <= 2601, "a minute of wild input never runs away (" + top.ToString("0") + " px/s at most)");
        Check(lens[lens.Count * 99 / 100] < HeartFlailRig.FullL * 1.05 && longest < HeartFlailRig.FullL * 1.35, "the chain hardly stretches (" + lens[lens.Count * 99 / 100].ToString("0") + " px, " + longest.ToString("0") + " at worst)");

        // caught at every angle from 40 to 66 px; a boss never
        int missed = 0;
        string where = "";
        for (float d = 40f; d <= 66f; d += 6.5f)
            for (float a = -0.8f; a <= 0.81f; a += 0.4f)
            {
                bool got = false;
                V2 at = V2.FromAngle(a) * d;
                Go(1.2f, click, r => r.AddFoe(7, at, 10.5f, 34f, 1f, false, false, dt), (r, t) => got |= r.HeldId == 7);
                if (!got) { missed++; where += " " + d.ToString("0") + "@" + a.ToString("0.0"); }
            }
        Check(missed == 0, "the chain catches an enemy 40-66 px off at every angle (missed" + (missed == 0 ? " none" : where) + ")");
        bool heldBoss = false;
        int struck = 0;
        Go(1.2f, click, r => r.AddFoe(7, new V2(95f, 0f), 40f, 60f, 40f, true, false, dt), (r, t) => { heldBoss |= r.HeldId != 0; struck += r.Events.Count(e => e.Kind == HeartFlailRig.What.Hit); });
        Check(!heldBoss && struck == 1, "one swing glances off a boss once and never catches it (" + struck + ")");

        // a wall ahead: the heart stays on its side of it, spinning or swinging
        float past = -999f;
        int walls = 0;
        var wall = new HeartFlailRig.Wall { X = 90, Y = 0, HW = 20, HH = 400, C = 1, S = 0, H = 1000 };
        Go(4f, hold, r => r.AddWall(wall), (r, t) => { past = Math.Max(past, r.Heart.X); walls += r.Events.Count(e => e.Kind == HeartFlailRig.What.Wall); });
        Check(past < 62f && walls > 1, "a wall stops the heart (" + past.ToString("0") + " px, its face at 70; " + walls + " knocks)");
        // a pillar between you and a heart left behind it
        var pillar = new HeartFlailRig.Wall { X = 45, Y = 0, HW = 14, HH = 14, C = 1, S = 0, H = 1000 };
        var stuck = new HeartFlailRig();
        stuck.Reset(new V2(90f, 20f), 0f);
        for (float t = 0f; t < 4f; t += dt)
        {
            stuck.Events.Clear();
            stuck.Trigger(dt, false);
            stuck.BeginFoes();
            stuck.AddWall(pillar);
            stuck.Step(dt, new V2(Math.Max(0f, 90f - t * 120f), 20f * (1f - Math.Min(1f, t))), MathX.Pi);
        }
        Check(stuck.Heart.Length < 60f, "a heart dragged round a pillar gets back to you (" + stuck.Heart.Length.ToString("0") + " px)");

        // what it costs
        int n = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Go(10f, hold, r => { for (int i = 0; i < 5; i++) r.AddFoe(i + 1, V2.FromAngle(i * 1.25f) * 85f, 10.5f, 34f, 1f, false, false, dt); }, (r, t) => n++);
        double ms = sw.Elapsed.TotalMilliseconds / n;
        n = 0;
        sw.Restart();
        Go(10f, t => false, none, (r, t) => n++);
        Console.WriteLine("    a tick: " + ms.ToString("0.000") + " ms spinning among five, " + (sw.Elapsed.TotalMilliseconds / n).ToString("0.0000") + " ms at rest");
        Check(ms < 1.0, "a tick is cheap (" + ms.ToString("0.000") + " ms)");
    }
}
