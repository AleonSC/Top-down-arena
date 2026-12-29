using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The DPS Hemomancer's Blood Brawler, the Puppet Fists (BloodBrawler.cs; Docs/BloodBrawler.md).
static partial class Program
{
    /// Fire near an enemy marks it and lands the seven-move string: Left Jab, Right Cross (shove), Uppercut (airborne,
    /// stunned), Double Rise (airborne hits +25%), Flurry (six hits, bleeds), Grab & Reel (pulled in), Heart Rip (heals);
    /// 1% health a move; it starts over after the Heart Rip, on another enemy or after the window; it sticks to the mark
    /// when the cursor drifts off it and carries on to the next enemy when the mark dies; nothing near the cursor or out of
    /// reach fires nothing. Alt, the Puppet Flail: grabs the enemy at the cursor, 4% health; the other screen sees it; it's swung
    /// round you twice, off the floor, hitting those round you once a round (not ones farther off), Fire waits; it's slammed where you
    /// aim, the crater hitting who's there; the cooldown; Puppeteer: another round; it dies on the way: the slam still comes; a Phylactery is
    /// hammered twice where it stands; putting the weapon away drops it all.
    static void BloodBrawlerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Bleeder", Role.Dps, 2, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.BloodBrawler && me.Weapon.Reach == 320f, "the Hemomancer DPS's third key is the Blood Brawler, 320 px reach (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        // run `secs` with the cursor at cursor(), Fire down on the frames fire(f) says, Alt on the first 3 frames if alt
        Action<float, Func<V2>, Func<int, bool>, bool> Run2 = (secs, cursor, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Speed = 0f; }
                V2 at = cursor();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = at, Fire = fire(f), WeaponAction = alt && f < 3 } : new PlayerInput()); }
            }
        };
        Action<float, Func<V2>, bool, bool> Step = (secs, cursor, fire, alt) => Run2(secs, cursor, f => fire, alt);
        Func<Enemy, Func<V2>> On = e => () => e.Pos;
        float hpBefore = 0f;
        Action<Enemy> Press = e => { me.Hp = me.MaxHp * 0.8f; hpBefore = me.Hp; Step(dt * 2f, On(e), true, false); };
        Action<Func<V2>> PressAt = c => { me.Hp = me.MaxHp * 0.8f; hpBefore = me.Hp; Step(dt * 2f, c, true, false); };
        Action<Enemy, int> Finish = (e, step) => Step(Game.BsStepTime(step) + 0.05f, On(e), false, false);  // the move plays out, inside the window
        Func<string> Cost = () => (hpBefore - me.Hp).ToString("0.##");
        float D = me.Weapon.Damage;
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // 1 Left Jab: the mark, 1% health, a hit
        var a = Dummy(from + new V2(240f, 0f));
        Press(a);
        Check(Game.BsStepOf(me.Combo) == 1 && me.BsTarget == a.Id, "Fire near an enemy marks it and lands the Left Jab (step " + Game.BsStepOf(me.Combo) + ")");
        Check(Math.Abs(hpBefore - me.Hp - me.MaxHp * Game.BfMoveCost) < 0.2f, "a move costs 1% of max health (" + Cost() + ")");
        Finish(a, 1);
        float jab = a.MaxHp - a.Hp;
        Check(jab >= D - 0.5f && jab < D * 1.3f, "the Left Jab hits for " + D + " (" + jab.ToString("0") + ")");
        Step(dt * 3f, On(a), false, false);
        Check(client.Game.Players[1].BsTarget == a.Id, "the other screen sees the mark");

        // 2 Right Cross: a shove away
        V2 a1 = a.Pos;
        Press(a);
        Finish(a, 2);
        Check(Game.BsStepOf(me.Combo) == 2 && a.Pos.X - a1.X > 15f, "step 2, the Right Cross, shoves it away (" + (a.Pos.X - a1.X).ToString("0") + " px)");

        // 3 Uppercut: airborne and stunned
        Press(a);
        Step(Game.BsHitDelay(3) + 0.05f, On(a), false, false);
        Check(Game.BsStepOf(me.Combo) == 3 && a.AirT > 0f && a.StunT > 0f, "step 3, the Uppercut, throws it in the air, stunned (" + a.AirT.ToString("0.00") + " s)");
        Step(Game.BsStepTime(3) - Game.BsHitDelay(3), On(a), false, false);

        // 4 Double Rise: two hits on it in the air, +25%
        float hp4 = a.Hp;
        Press(a);
        Finish(a, 4);
        float rise = hp4 - a.Hp;
        Check(Game.BsStepOf(me.Combo) == 4 && a.AirT > 0f && rise > 2f * D * 1.2f, "step 4, the Double Rise, juggles it, both hits +25% in the air (" + rise.ToString("0") + ")");

        // 5 Flurry: six hits that open cuts
        float hp5 = a.Hp;
        a.BleedT = 0f;
        Press(a);
        Finish(a, 5);
        float flurry = hp5 - a.Hp;
        Check(Game.BsStepOf(me.Combo) == 5 && flurry >= 6f * 0.4f * D - 1f && a.BleedT > 0f, "step 5, the Flurry, lands six hits (" + flurry.ToString("0") + ") and makes it bleed");

        // 6 Grab & Reel: pulled in
        V2 a6 = a.Pos;
        Press(a);
        Finish(a, 6);
        Check(Game.BsStepOf(me.Combo) == 6 && a6.X - a.Pos.X > 50f, "step 6, Grab & Reel, pulls it in (" + (a6.X - a.Pos.X).ToString("0") + " px)");

        // 7 Heart Rip: it heals you more than it costs
        Press(a);
        float paid = hpBefore - me.Hp;
        Finish(a, 7);
        Step(0.1f, On(a), false, false);
        Check(Game.BsStepOf(me.Combo) == 7 && me.Hp > hpBefore && paid > 0f, "step 7, the Heart Rip, heals you past its cost (" + (me.Hp - hpBefore).ToString("+0.#;-0.#") + ")");

        // it starts over after the Heart Rip
        Press(a);
        Check(Game.BsStepOf(me.Combo) == 1, "after the Heart Rip the next press is the Left Jab again");
        Finish(a, 1);

        // the string sticks to the mark when the cursor drifts off it; a press on another enemy starts over on it
        var b = Dummy(from + new V2(200f, 120f));
        PressAt(() => a.Pos + new V2(0f, -200f));  // (nothing near the cursor)
        Check(Game.BsStepOf(me.Combo) == 2 && me.BsTarget == a.Id, "with the cursor off it, the press still lands the next move on the mark");
        Finish(a, 2);
        Press(b);
        Check(Game.BsStepOf(me.Combo) == 1 && me.BsTarget == b.Id, "a press on another enemy starts over on it");
        Finish(b, 1);
        Press(b);
        Check(Game.BsStepOf(me.Combo) == 2, "the next press on it moves on");
        Finish(b, 2);

        // the mark dies: the string carries on to the next enemy you press on
        b.Hp = 0f;
        Step(dt * 3f, On(a), false, false);
        Press(a);
        Check(Game.BsStepOf(me.Combo) == 3 && me.BsTarget == a.Id, "when the mark dies the string carries on to the next enemy (step " + Game.BsStepOf(me.Combo) + ")");
        Step(Game.BsStepTime(3) + Game.BfWindow + 0.2f, On(a), false, false);
        Press(a);
        Check(Game.BsStepOf(me.Combo) == 1, "after the window it starts over");
        Finish(a, 1);

        // nothing near the cursor, or out of reach: nothing fires
        Step(Game.BfThread + 1f, On(a), false, false);
        int step0 = me.Combo;
        me.Hp = me.MaxHp * 0.8f; hpBefore = me.Hp;
        Step(0.3f, () => from + new V2(0f, -250f), true, false);
        Check(me.Combo == step0 && hpBefore - me.Hp < 0.1f, "with no enemy near the cursor nothing fires, and it costs nothing");
        var far = Dummy(from + new V2(500f, 0f));
        float farHp = far.Hp;
        Step(0.3f, On(far), true, false);
        Check(far.Hp == farHp && me.BsTarget != far.Id, "an enemy beyond " + me.Weapon.Reach + " px can't be hit");
        int park = 0;
        foreach (var e in g.Enemies.Values) e.Pos = from + new V2(-900f, -300f + 60f * park++);  // (out of the way, but alive: an empty arena ends the wave)
        g.Bullets.Clear();
        Step(Game.BfThread + 0.5f, () => from, false, false);

        // Alt, the Puppet Flail: the enemy at the cursor is grabbed, carried round and slammed; the ones round you are swung into
        Func<V2, Enemy> Light = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        V2 slam = from + new V2(0f, 150f);
        var t = Light(from + new V2(250f, 0f));
        var c1 = Light(from + new V2(-90f, 10f));
        var c2 = Light(from + new V2(10f, -105f));
        var off = Light(from + new V2(-260f, -60f));
        var under = Light(slam + new V2(50f, 40f));
        me.Hp = me.MaxHp * 0.8f; hpBefore = me.Hp;
        Step(dt * 4f, On(t), false, true);
        Check(me.PuppetT > 0f && me.PuppetSrc == t.Id && me.PuppetTurns == Game.PuppetRounds, "Alt grabs the enemy at the cursor for " + Game.PuppetRounds + " rounds (" + me.PuppetTurns + ")");
        Check(Math.Abs(hpBefore - me.Hp - me.MaxHp * Game.PuppetCost) < 0.3f, "it costs 4% of max health (" + Cost() + ")");
        Step(Game.PuppetYank - me.PuppetT + 0.05f, () => slam, false, false);
        Check(Math.Abs(t.Pos.DistanceTo(from) - Game.PuppetR) < 4f && Game.Airborne(t) && t.StunT > 0f, "it's yanked in, off the floor and stunned (" + t.Pos.DistanceTo(from).ToString("0") + " px from you)");
        var there = client.Game.Players[1];
        Check(there.PuppetT > 0f && there.PuppetSrc == t.Id && there.PuppetTurns == me.PuppetTurns && Math.Abs(there.PuppetArc - me.PuppetArc) < 0.001f, "the other screen sees it");
        float c1B = c1.Hp, c2B = c2.Hp, offB = off.Hp, uB = under.Hp, round = 0f;
        int combo = me.Combo, shots = 0;
        V2 last = t.Pos;
        while (me.PuppetT < Game.PuppetSpun(me.PuppetTurns) - dt)
        {
            Step(dt, () => slam, true, false);
            round += Math.Abs(MathX.WrapPi((t.Pos - from).Angle - (last - from).Angle));
            last = t.Pos;
            shots += me.Combo != combo ? 1 : 0;
        }
        float bash = D * Game.PuppetBash;
        Check(round > MathX.Tau * 1.8f && round < MathX.Tau * 2.1f, "it goes round you twice (" + (round / MathX.Tau).ToString("0.00") + ")");
        Check(shots == 0, "Fire waits while you swing it");
        Check(c1B - c1.Hp >= 2f * bash - 1f && c1B - c1.Hp < 2.8f * bash && c2B - c2.Hp >= 2f * bash - 1f, "those round you are hit once a round for " + bash + " (" + (c1B - c1.Hp).ToString("0") + ", " + (c2B - c2.Hp).ToString("0") + ")");
        Check(off.Hp == offB, "one farther off isn't");
        float tB = t.Hp;
        uB = under.Hp;
        Step(Game.PuppetLands(me.PuppetTurns) - me.PuppetT + dt * 2f, () => slam, false, false);
        Check(t.Pos.DistanceTo(slam) < 30f && !Game.Airborne(t) && t.StunT > 0.5f, "it's slammed where you aim (" + t.Pos.DistanceTo(slam).ToString("0") + " px off)");
        Check(tB - t.Hp >= D * Game.PuppetCrash - 1f && uB - under.Hp >= D * Game.PuppetCrash - 1f, "the crater hits it and who's there for " + D * Game.PuppetCrash + " (" + (tB - t.Hp).ToString("0") + ", " + (uB - under.Hp).ToString("0") + ")");
        Step(Game.PuppetAfter + 0.05f, () => slam, false, false);
        Check(me.PuppetT <= 0f && me.PuppetSrc == 0, "then the fists are home");
        Step(dt * 4f, On(t), false, true);
        Check(me.PuppetT <= 0f, "the Puppet Flail waits out its " + Game.PuppetCooldown + " s cooldown");

        // Puppeteer: one more round
        var card = Upgrades.All.First(u => u.Name == "Puppeteer");
        Check(card.Weapons != null && card.Weapons.Contains(WeaponId.BloodBrawler), "Puppeteer is a Blood Brawler card");
        card.Apply(me.Stats);
        me.PuppetCd = 0f;
        Step(dt * 4f, On(t), false, true);
        Check(me.PuppetTurns == Game.PuppetRounds + 1, "Puppeteer swings it one more round (" + me.PuppetTurns + ")");

        // it dies on the way: the fists finish without it
        Step(0.6f, () => slam, false, false);
        t.Hp = 0f;
        uB = under.Hp;
        under.Pos = slam;
        Step(Game.PuppetLands(me.PuppetTurns) - me.PuppetT + dt * 2f, () => slam, false, false);
        Check(uB - under.Hp >= D * Game.PuppetCrash - 1f, "if it dies on the way the slam still comes (" + (uB - under.Hp).ToString("0") + ")");
        Step(Game.PuppetAfter + 0.05f, () => slam, false, false);

        // too heavy to lift: hammered twice where it stands
        foreach (var e in g.Enemies.Values.ToList())
            if (e.Type == EnemyType.Brute)
                e.Pos = from + new V2(-900f, 300f);
        var heavy = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Phylactery, from + new V2(220f, -40f), 0f, 0, false });
        heavy.MaxHp = heavy.Hp = 1e6f; heavy.Speed = 0f; heavy.FireT = 99f; heavy.SpawnT = 0f;
        V2 stood = heavy.Pos;
        float hB = heavy.Hp;
        me.PuppetCd = 0f;
        Step(dt * 4f, On(heavy), false, true);
        Check(me.PuppetT > 0f && me.PuppetTurns == 0, "a Phylactery is too heavy to lift");
        Step(Game.PuppetOver(0) + 0.05f, On(heavy), false, false);
        float took = hB - heavy.Hp, want = D * (Game.PuppetPoundMult + Game.PuppetCrash);
        Check(took >= want - 1f && took < want * 1.5f && heavy.Pos.DistanceTo(stood) < 2f, "it's hammered twice where it stands (" + took.ToString("0") + " of " + want + ")");

        // putting the weapon away drops the mark and the puppet
        me.PuppetCd = 0f;
        Step(dt * 20f, On(under), false, true);
        Check(me.PuppetT > 0f && Game.Airborne(under), "after the cooldown it grabs again");
        var keep = me.Weapon;
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.Implosion);
        Step(dt * 2f, On(under), false, false);
        Check(me.BsTarget == 0 && me.PuppetT <= 0f && me.PuppetSrc == 0, "putting the weapon away drops the mark and the puppet");
        me.Weapon = keep;
    }
}
