using System;
using System.Collections.Generic;
using Arena;

// The tank Hemomancer's Blood Blast: the five-step chain, its health costs, blood stacks and the kill heal (Core/BloodBlast.cs).
static partial class Program
{
    static void BloodBlastTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var fire = typeof(Game).GetMethod("FireVolley", flags);
        var weaponDash = typeof(Game).GetMethod("HostWeaponDash", flags);

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 3, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Healer", Role.Healer, 0, 0, Kit.Hemomancer);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var hp = g.Players[1];
        g.DevSetGod(2, true);
        Check(hp.Weapon.Id == WeaponId.BloodBlast && hp.Weapon.Melee, "the tank Hemomancer's 4th weapon is the Blood Blast, a melee weapon");

        var keep = new HashSet<Enemy>();
        Action clear = () => { foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f; };
        Func<EnemyType, V2, Enemy> foe = (type, at) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e6f; e.Speed = 0f; keep.Add(e); return e; };
        Func<V2, Enemy> dummy = at => foe(EnemyType.Grunt, at);
        Action<float> run = secs => Run(s, dt, secs, null, () => { clear(); g.Orbs.Clear(); hp.InvulnT = 1f; foreach (var e in keep) { e.FrozenT = 5f; } });  // (no health orbs: a kill's drop would add to the heals measured)
        Action press = () => fire.Invoke(g, new object[] { hp, 0f, 0 });
        V2 me = new V2(300f, 450f);
        aimOverride = me + new V2(500f, 0f);  // (a step goes where he aims as it lands)
        hp.Pos = hp.Disp = me;
        clear(); run(0.3f);
        var front = dummy(me + new V2(80f, 0f));
        var back = dummy(me + new V2(-55f, 0f));
        V2 fp = front.Pos, bp = back.Pos;
        Action<Enemy, V2> put = (e, at) => { e.Pos = e.Disp = at; e.KnockLeft = V2.Zero; e.AirT = e.AirRestT = 0f; e.StunT = 0f; };
        Action home = () => { put(front, fp); put(back, bp); hp.Pos = hp.Disp = me; };

        // The chain: five steps in order, each costing its share of max health; every press stacks what it hits once.
        var steps = new List<int>();
        var dealt = new List<float>();
        bool costs = true, pulled = false, burstOut = false, thrown = false, moon = false;
        for (int i = 1; i <= Game.BlastSteps; i++)
        {
            home();
            run(0.05f);
            hp.Hp = hp.MaxHp;
            float h0 = hp.Hp, f0 = front.Hp;
            press();
            costs &= Math.Abs(h0 - hp.Hp - Game.BlastCost(hp, i)) < 0.01f;
            if (i == BlastMotion.Briar) { run(0.6f); thrown = Game.Airborne(front); run(0.5f); }
            else if (i == BlastMotion.Moon) { run(BlastMotion.MoonAt - 0.1f); bool none = front.Hp == f0; run(0.2f); moon = none && Game.Airborne(front) && front.StunT > 0.8f; run(0.6f); }
            else run(1.1f);
            dealt.Add((f0 - front.Hp) / (Might * hp.Stats.DmgMult));
            if (i == BlastMotion.Hook) pulled = front.Pos.X < fp.X - 10f;
            if (i == BlastMotion.Talons) burstOut = Math.Abs(front.Pos.X - fp.X) > 8f;
            steps.Add(Game.BlastStepOf(hp.Combo));
        }
        Console.WriteLine("  steps {0}; damage {1}; front {2} stacks, back {3}; at {4:0}", string.Join(",", steps), string.Join(", ", dealt.ConvertAll(x => x.ToString("0.0"))), front.BlastStacks, back.BlastStacks, front.Pos.X);
        Check(string.Join(",", steps) == "1,2,3,4,5", "Fire runs the chain: Reaper's Hook, Red Talons, Bonesaws, Briar Patch, Blood Moon");
        Check(costs, "each step costs its share of max health (1.5, 1.5, 2, 2.2, 3.3%)");
        Check(front.BlastStacks == 5 && front.BlastOwner == hp.Id, "every press stacks an enemy it hits once (the rakes, the wounds and the saws' bites add one between them)");
        Check(back.BlastStacks == 0, "none of it reaches straight behind you");
        float[] want = { 36f, 56f, 0f, 50f, 84f };
        for (int i = 0; i < 5; i++)
            if (i != 2)
                Check(Math.Abs(dealt[i] / want[i] - 1f) < 0.12f, BlastMotion.Of(i + 1).Name + " does about " + want[i] + " to one enemy (" + dealt[i].ToString("0.0") + ")");
        Check(pulled, "Reaper's Hook hauls it in");
        Check(burstOut, "the Talons' wounds burst and shove");
        Check(thrown, "Briar Patch throws it up");
        Check(moon, "Blood Moon comes down 0.86 s in, throws it up and stuns it");
        var ce = client.Game.Enemies[front.Id];
        Check(ce.BlastStacks == 5 && ce.BlastOwner == hp.Id, "clients see the stacks and whose they are");

        // It never times out: after a long pause the next press is the next step (1 after 5).
        run(3f);
        home(); press(); run(1f);
        Check(Game.BlastStepOf(hp.Combo) == 1, "after Blood Moon it goes back to Reaper's Hook");
        home(); press(); run(3f);

        // Bonesaws (step 3): out through the crowd, and the burst at the end. An enemy in the wheels' way is bitten up to three times.
        var mid = dummy(me + new V2(130f, 0f));
        var end = dummy(me + new V2(215f, 30f));
        var wide = dummy(me + new V2(130f, 150f));
        float m0 = mid.Hp, e0 = end.Hp, w0 = wide.Hp;
        home(); press(); run(1.1f);
        float per = Might * hp.Stats.DmgMult;
        Console.WriteLine("  saws: mid {0:0.0}, end {1:0.0}, wide {2:0.0}", (m0 - mid.Hp) / per, (e0 - end.Hp) / per, (w0 - wide.Hp) / per);
        Check(Game.BlastStepOf(hp.Combo) == 3, "the chain never times out: a long pause still plays the next step");
        Check(Math.Abs((m0 - mid.Hp) / per - 66f) < 7f && mid.BlastStacks == 1, "in the wheels' way: three bites and the burst they carry it into, one stack");
        Check((e0 - end.Hp) / per > 23f && wide.Hp == w0, "they burst at the end; nothing out to the side");

        // Briar Patch: seven ranks run out, wider and wider; each enemy is struck once.
        put(mid, me + new V2(130f, 0f)); put(end, me + new V2(195f, 60f)); put(wide, me + new V2(70f, 80f));
        m0 = mid.Hp; e0 = end.Hp; w0 = wide.Hp;
        home(); press(); run(0.42f);
        bool notYet = end.Hp == e0;
        run(0.8f);
        Check(notYet && Math.Abs((m0 - mid.Hp) / per - 50f) < 6f && Math.Abs((e0 - end.Hp) / per - 50f) < 6f && wide.Hp == w0, "the thorns run out from him, each enemy struck once, narrow near him and wide at the end");

        // The parry takes back a step that hasn't landed: the next press plays it again, and it never hits. One that has landed stands.
        put(mid, me + new V2(130f, 300f)); put(end, me + new V2(160f, 300f)); put(wide, me + new V2(190f, 300f));
        var reset = typeof(Game).GetMethod("ResetAttackChains", flags);
        home(); press(); run(0.3f);
        float p0 = front.Hp;
        reset.Invoke(g, new object[] { hp });
        run(1f);
        Check(front.Hp == p0 && Game.BlastStepOf(hp.Combo) == 4, "a parry in Blood Moon's wind-up: it never lands, and it's the next press again");
        home(); press(); run(1f);
        reset.Invoke(g, new object[] { hp });
        Check(front.Hp < p0 && Game.BlastStepOf(hp.Combo) == 5, "once it has landed the chain goes on");

        // A step goes the way he aims as it lands, not as it was pressed.
        home();
        float fa = front.Hp, ba = back.Hp;
        press();
        aimOverride = me - new V2(500f, 0f);
        run(0.6f);
        Check(front.Hp == fa && back.Hp < ba, "turned round in the wind-up, Reaper's Hook lands the way he now aims");
        aimOverride = me + new V2(500f, 0f);
        run(0.5f);

        // Stacks cap at 10.
        for (int i = 0; i < 7; i++) { home(); press(); run(1f); }
        Check(front.BlastStacks == Game.BlastStackMax, "an enemy holds at most 10 stacks");

        // A kill sends the blood home: the heal lands as it arrives, 2 a stack.
        hp.Hp = 100f;
        keep.Remove(front);
        front.Hp = 0f;
        run(0.4f);
        float early = hp.Hp;
        run(Game.BlastReturnTime);
        float healed = hp.Hp - 100f;
        Console.WriteLine("  kill: {0:0.0} at 0.4 s, {1:0.0} on arrival (10 stacks)", early - 100f, healed);
        Check(early - 100f < 1f && Math.Abs(healed - Game.BlastStackMax * Game.BlastHealPerStack) < 2f, "a stacked kill's blood heals 2 a stack, when it reaches you");

        // Crimson Tide, ridden: 12% of max health; it rises, carries you and everyone it meets, and comes down.
        foreach (var e in new[] { back, mid, end, wide }) { keep.Remove(e); e.BlastStacks = 0; e.Hp = 0f; }
        run(0.5f);
        var near = dummy(me + new V2(90f, 20f));
        var far = dummy(me + new V2(220f, -40f));
        var heavy = foe(EnemyType.Brute, me + new V2(120f, -60f));
        var side = dummy(me + new V2(0f, -190f));
        put(near, near.Pos);
        hp.Pos = hp.Disp = me;
        hp.Hp = hp.MaxHp;
        float tn = near.Hp, tf = far.Hp, ts = side.Hp, th = heavy.Hp;
        weaponDash.Invoke(g, new object[] { 1, 46, me + new V2(400f, 0f) });
        float tidePaid = hp.MaxHp - hp.Hp, hp1 = hp.Hp;
        run(0.34f);
        bool gathering = near.Hp == tn && hp.Pos.DistanceTo(me) < 2f;
        run(0.6f);
        bool carrying = near.Pos.X > hp.Pos.X && near.Pos.X > me.X + 110f && Game.Airborne(near), riding = hp.Pos.X > me.X + 60f;
        float carried = (tn - near.Hp) / per;
        run(0.4f);
        float all = (tn - near.Hp) / per, gone = hp.Pos.X - me.X;
        bool stun = near.StunT > 0.5f;
        run(1.2f);
        Console.WriteLine("  tide: paid {0:0.0}; carried {1:0.0}, all {2:0.0}, far {3:0.0}, heavy {4:0.0}, side {5:0.0}; went {6:0}; healed {7:0.0}", tidePaid, carried, all, (tf - far.Hp) / per, (th - heavy.Hp) / per, (ts - side.Hp) / per, gone, hp.Hp - hp1);
        Check(Math.Abs(tidePaid - hp.MaxHp * Game.TideCost) < 0.01f, "Crimson Tide costs 12% of max health");
        Check(gathering && riding && Math.Abs(gone - BlastMotion.TideFar) < 12f, "it rises for 0.36 s, then carries you 196 px along the aim");
        Check(carrying && Math.Abs(carried - 40f) < 8f, "everyone it meets is hit for 40 and swept along in front of you");
        Check(Math.Abs(all - 105f) < 20f && stun, "it comes down for 65 more and stuns them");
        Check(th > heavy.Hp && ts == side.Hp, "a Heavy is hit too; nothing off to the side");
        Check(near.BlastStacks == 1 && far.BlastStacks == 1 && side.BlastStacks == 0, "every enemy the Tide hits gets one blood stack");
        Check(Math.Abs(hp.Hp - hp1 - hp.MaxHp * Game.TideDrink * 3f) < 1.5f, "the blood of each of them it comes down on heals you 3.5% of max health");
        float cdHp = hp.Hp;
        weaponDash.Invoke(g, new object[] { 1, 46, me + new V2(400f, 0f) });
        Check(hp.Hp == cdHp && hp.BlastTideCd > 0f, "it can't go again during its 8 s cooldown");

        // Blood Harvest (Rare card): +1 health a stack and +5 stacks an enemy.
        var card = Array.Find(Upgrades.All, u => u.Name == "Blood Harvest");
        Check(card != null && card.Rarity == Rarity.Rare && card.MaxStacks == 2 && Array.IndexOf(card.Weapons, WeaponId.BloodBlast) >= 0, "Blood Harvest is a Rare Blood Blast card, two stacks");
        card.Apply(hp.Stats);
        foreach (var e in new[] { near, far, heavy, side }) { keep.Remove(e); e.Hp = 0f; }
        run(0.5f);
        var tall = dummy(fp);
        for (int i = 0; i < 16; i++) { hp.Pos = hp.Disp = me; put(tall, fp); press(); run(1f); }
        hp.Hp = 100f;
        keep.Remove(tall);
        tall.Hp = 0f;
        run(Game.BlastReturnTime + 0.2f);
        Console.WriteLine("  harvest: cap {0}, healed {1:0.0}", Game.BlastStackCap(hp), hp.Hp - 100f);
        Check(Game.BlastStackCap(hp) == 15 && Math.Abs((hp.Hp - 100f) - 15 * 3f) < 2f, "with Blood Harvest an enemy holds 15 stacks and each heals 3");

        // Switching weapons starts the chain over.
        hp.BlastStep = 3;
        hp.Weapon = Defs.Weapon(Role.Tank, Kit.Hemomancer, 0);
        run(0.1f);
        Check(hp.BlastStep == 0, "putting the Blood Blast away starts its chain over");
        aimOverride = null;
        s[0].Leave(""); s[1].Leave("");
    }
}
