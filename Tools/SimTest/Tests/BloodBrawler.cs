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
    /// reach fires nothing. Alt, Grip & Pound: grabs the enemy and the ones near it (not far ones), yanks them in and stuns
    /// them, 4% health; the other screen sees the grip; fresh presses punch fast and held Fire slower, hitting the held one
    /// and the one on that side; when the stun runs out they're shoved away for 20 + 3 a punch; then the cooldown; Puppeteer;
    /// putting the weapon away drops it all.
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
        Check(Game.BsStepOf(me.Combo) == 3 && a.BsLiftT > 0f && a.StunT > 0f, "step 3, the Uppercut, throws it in the air, stunned (" + a.BsLiftT.ToString("0.00") + " s)");
        Step(Game.BsStepTime(3) - Game.BsHitDelay(3), On(a), false, false);

        // 4 Double Rise: two hits on it in the air, +25%
        float hp4 = a.Hp;
        Press(a);
        Finish(a, 4);
        float rise = hp4 - a.Hp;
        Check(Game.BsStepOf(me.Combo) == 4 && a.BsLiftT > 0f && rise > 2f * D * 1.2f, "step 4, the Double Rise, juggles it, both hits +25% in the air (" + rise.ToString("0") + ")");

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

        // Alt, Grip & Pound: the enemy at the cursor and the ones near it are yanked in and stunned; a far one isn't
        var t = Dummy(from + new V2(280f, 0f));
        var c1 = Dummy(from + new V2(290f, 60f));
        var c2 = Dummy(from + new V2(300f, -60f));
        var off = Dummy(from + new V2(280f, 220f));
        me.Hp = me.MaxHp * 0.8f; hpBefore = me.Hp;
        Step(dt * 4f, On(t), false, true);
        Check(me.GripT > 0f && me.GripSrc == t.Id && me.GripBound.Contains(c1.Id) && me.GripBound.Contains(c2.Id) && !me.GripBound.Contains(off.Id),
            "Alt grips the enemy at the cursor and the ones within " + Game.GripNear + " px of it, not one farther off (" + me.GripBound.Count + " more)");
        Check(Math.Abs(hpBefore - me.Hp - me.MaxHp * Game.GripCost) < 0.3f, "the grip costs 4% of max health (" + Cost() + ")");
        Step(0.35f, On(t), false, false);
        float held = t.Pos.DistanceTo(from);
        Check(held < 150f && t.StunT > 0f && c1.StunT > 0f && c2.StunT > 0f && off.StunT <= 0f, "they're yanked in front of you (" + held.ToString("0") + " px) and stunned");
        Check(client.Game.Players[1].GripT > 0f && client.Game.Players[1].GripBound.Count == me.GripBound.Count, "the other screen sees the grip");

        // punches: fresh presses fast, held Fire slower; each hits the held one and the one on that side
        float tB = t.Hp, c1B = c1.Hp, c2B = c2.Hp;
        Run2(0.6f, On(t), f => f % 4 == 0, false);  // a press every 4 frames (15 a second: the 0.1 s gap holds it to about 10)
        int tapped = me.GripN;
        Check(tapped >= 4 && tapped <= 7, "tapping Fire punches about " + (1f / Game.GripPunchCd).ToString("0") + " times a second (" + tapped + " in 0.6 s)");
        Check(t.Hp < tB && c1.Hp < c1B && c2.Hp < c2B, "the punches hit the held enemy and the gripped ones on each side");
        float per = (tB - t.Hp) / tapped;
        Check(per > D * Game.GripPunchMult * 0.9f && per < D * Game.GripPunchMult * 1.6f, "a punch hits the held one for " + (D * Game.GripPunchMult).ToString("0.#") + " (" + per.ToString("0.#") + ")");
        Step(0.6f, On(t), true, false);
        int heldN = me.GripN - tapped;
        Check(heldN >= 1 && heldN < tapped, "holding Fire punches slower than tapping (" + heldN + " in 0.6 s)");

        // the stun runs out: shoved away for 20 + 3 a punch
        int punches = me.GripN;
        float before = t.Hp;
        V2 tAt = t.Pos;
        Step(me.GripT + 0.1f, On(t), false, false);
        Step(0.35f, On(t), false, false);
        float push = before - t.Hp;
        Check(me.GripT <= 0f && me.GripBound.Count == 0 && t.Pos.DistanceTo(from) - tAt.DistanceTo(from) > 150f, "when the stun runs out they're shoved away (" + (t.Pos.DistanceTo(from) - tAt.DistanceTo(from)).ToString("0") + " px)");
        Check(push >= D * (Game.GripPushBase + Game.GripPushPer * punches) - 1f, "the shove hits for 20 + 3 a punch (" + push.ToString("0") + " after " + punches + ")");
        Step(dt * 4f, On(t), false, true);
        Check(me.GripT <= 0f, "Grip & Pound then waits out its " + Game.GripCooldown + " s cooldown");

        // Puppeteer: one more gripped, 0.5 s longer
        var card = Upgrades.All.First(u => u.Name == "Puppeteer");
        Check(card.Weapons != null && card.Weapons.Contains(WeaponId.BloodBrawler), "Puppeteer is a Blood Brawler card");

        // putting the weapon away drops the mark and the grip
        me.GripCd = 0f;
        Step(dt * 4f, On(t), false, true);
        Check(me.GripT > 0f, "after the cooldown it grips again");
        var keep = me.Weapon;
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.Implosion);
        Step(dt * 2f, On(t), false, false);
        Check(me.BsTarget == 0 && me.GripT <= 0f && me.GripBound.Count == 0, "putting the weapon away drops the mark and the grip");
        me.Weapon = keep;
    }
}
