using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Healer Hemomancer's Transfusion Darts: Thirsty Darts (TransfusionDarts.cs) and Full Draw (FullDraw.cs).
static partial class Program
{
    static void ThirstyDartsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Bleeder", Role.Healer, 0, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var mate = g.Players[2];
        g.DevSetGod(1, true);
        g.DevSetLayout(LayoutId.Open);
        var w = Defs.WeaponOf(WeaponId.TransfusionDarts);
        Check(me.Weapon.Id == WeaponId.TransfusionDarts && w.Desc.Contains("Full Draw"), "the Healer Hemomancer's first weapon is the Transfusion Darts, with Full Draw (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), far = new V2(500f, 800f), mateAt = far;
        float power = me.Stats.DmgMult;
        bool pinned = true, parry = false, dodge = false;
        V2 walk = V2.Zero;
        Func<EnemyType, V2, Enemy> Foe = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var kinds = new List<Effect>();  // every effect raised since Clear
        var theirs = new HashSet<FxKind>();  // ...and what the other screen got
        Action<float, V2, bool, bool> Step = (secs, aim, fire, alt) =>
        {
            for (int f = 0; f < secs / dt - 0.01f; f++)
            {
                if (pinned) me.Pos = from;
                mate.Pos = mateAt; client.Game.Players[2].Pos = mateAt; queue.Clear();
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s)
                {
                    x.Poll();
                    x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt && f < 3, Parry = parry, Dodge = dodge, Move = walk } : new PlayerInput { AimAt = mateAt + new V2(300f, 0f) });
                }
                foreach (var fx in g.Effects)
                    if (!kinds.Contains(fx)) kinds.Add(fx);
                foreach (var fx in client.Game.Effects) theirs.Add(fx.Kind);
            }
        };
        Action Ready = () => { me.HmDrawAt = 0f; typeof(Game).GetMethod("ResetLocalCooldowns", flags | System.Reflection.BindingFlags.Public).Invoke(g, null); };
        Action Clear = () =>
        {
            Step(0.1f, from + new V2(0f, -300f), false, false);
            queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Effects.Clear(); kinds.Clear();
            me.Thirst.Step = 0; me.Thirst.Swing = -1; me.Thirst.Want = false; me.Thirst.In.Clear(); me.FireCd = 0f; me.Hp = me.MaxHp; mate.Hp = mate.MaxHp;
        };
        Action Forget = () => { g.Effects.Clear(); kinds.Clear(); };
        Action<V2, float> Click = (at, then) => { Step(dt, at, true, false); Step(then, at, false, false); };
        Action<int> Next = step => { me.Thirst.Step = step; me.Thirst.Idle = 0f; me.FireCd = 0f; };
        Func<FxKind, int> Seen = k => kinds.Count(fx => fx.Kind == k);
        Func<int, int> Swings = step => kinds.Count(fx => fx.Kind == FxKind.DartSwing && (int)fx.Pos2.Y == step);
        Func<Enemy, int> In = e => me.Thirst.In.Count(d => d.On == e.Id && !d.Given);
        Func<Enemy, float> Hurt = e => 1e6f - e.Hp;

        // --- Thirsty Darts: a click a move, the darts stay in ---
        Clear();
        var foe = Foe(EnemyType.Grunt, from + new V2(200f, 0f));
        Click(foe.Pos, 0.05f);
        Check(Swings(Game.DartRight) == 1 && g.Bullets.Values.All(b => b.Kind != Defs.TransfuseShot), "a click starts the first throw: nothing has left the hand yet");
        Step(0.35f, foe.Pos, false, false);
        float two = 2f * w.Damage * power;
        Check(In(foe) == 2 && Hurt(foe) >= two - 0.5f && Hurt(foe) < two * 1.8f, "a pair of darts hits for " + w.Damage + " each and sticks in it (" + Hurt(foe).ToString("0.0") + ", " + In(foe) + " in)");
        Check(theirs.Contains(FxKind.DartIn) && theirs.Contains(FxKind.DartSwing), "the other screen sees the throw and the darts in there");
        Click(foe.Pos, 0.4f);
        Check(In(foe) == 4 && Swings(Game.DartLeft) == 1, "the next click throws with the other hand (" + In(foe) + " in)");
        Click(foe.Pos, 0.5f);
        Check(In(foe) == 9 && Swings(Game.DartRun) == 1, "the run-up throws five more (" + In(foe) + " in)");
        float pre = foe.Hp, x0 = foe.Pos.X;
        Click(foe.Pos, 0.38f);
        float tear = pre - foe.Hp, all = 9f * Game.TearDmg * power;
        Check(me.Thirst.In.Count == 0 && Seen(FxKind.DartTear) == 1 && Seen(FxKind.DartDive) == 9 && tear >= all - 0.5f && tear < all * 1.8f, "the tear takes all nine out, " + Game.TearDmg + " each (" + tear.ToString("0.0") + ")");
        Check(foe.Pos.X < x0 - 5f, "and drags it toward you (" + (x0 - foe.Pos.X).ToString("0") + " px)");
        pre = foe.Hp;
        float high = 0f;
        for (int f = 0; f < 36; f++) { Step(dt, foe.Pos, false, false); high = Math.Max(high, Game.AirHeight(foe)); }
        float dive = pre - foe.Hp, down = 9f * Game.DiveDmg * power;
        Check(Seen(FxKind.DartLand) == 1 && dive >= down - 0.5f && dive < down * 1.5f && high > 20f, "with nobody hurt all nine dive back into it, " + Game.DiveDmg + " each, and throw it up (" + dive.ToString("0.0") + ", " + high.ToString("0") + " px)");
        Check(theirs.Contains(FxKind.DartTear) && theirs.Contains(FxKind.DartDive) && theirs.Contains(FxKind.DartLand), "the other screen sees the ring and the dive");
        Step(0.5f, foe.Pos, false, false);
        Forget();
        Click(foe.Pos, 0.3f);
        Check(Swings(Game.DartRight) == 1, "then the chain starts over");
        Step(Game.DartReset + 0.3f, foe.Pos, false, false);
        Forget();
        Click(foe.Pos, 0.05f);
        Check(Swings(Game.DartRight) == 1, "left alone, it starts over too");
        Step(0.3f, foe.Pos, false, false);
        bool still = In(foe) > 0;
        Step(Game.DartTime, foe.Pos, false, false);
        Check(still && me.Thirst.In.Count == 0, "darts fall out after " + Game.DartTime + " s");
        Next(Game.DartRip);
        Forget();
        Click(foe.Pos, 0.05f);
        Check(Swings(Game.DartRip) == 0 && Swings(Game.DartRight) == 1, "nothing stuck in anybody: nothing to tear out, so it throws instead");

        // held: the whole chain again and again
        Clear();
        foe = Foe(EnemyType.Grunt, from + new V2(200f, 0f));
        for (int f = 0; f < 60 * 8; f++) { foe.Pos = from + new V2(200f, 0f); Step(dt, foe.Pos, true, false); }
        float dps = Hurt(foe) / 8f;
        Check(Swings(Game.DartRip) >= 3 && dps > 30f * power && dps < 65f * power, "held, it goes round by itself: " + Swings(Game.DartRip) + " tears in 8 s, " + dps.ToString("0") + " damage a second");

        // the run-up shares its darts out; one whose enemy dies still comes
        Clear();
        var pack = new[] { Foe(EnemyType.Grunt, from + new V2(220f, 0f)), Foe(EnemyType.Grunt, from + new V2(210f, 75f)), Foe(EnemyType.Grunt, from + new V2(210f, -75f)) };
        var behind = Foe(EnemyType.Grunt, from + new V2(-200f, 0f));
        Next(Game.DartRun);
        Click(pack[0].Pos, 0.45f);
        Check(pack.All(e => In(e) >= 1) && pack.Sum(In) == Game.DartBunch && In(behind) == 0, "the run-up shares its five out between the enemies ahead (" + string.Join("/", pack.Select(e => In(e).ToString()).ToArray()) + ", behind " + In(behind) + ")");
        pack[1].Hp = 0f;
        Step(0.1f, pack[0].Pos, false, false);
        float a0 = pack[0].Hp, a2 = pack[2].Hp;
        Click(pack[0].Pos, 0.9f);
        Check(Seen(FxKind.DartDive) == Game.DartBunch && a0 - pack[0].Hp + a2 - pack[2].Hp >= (3f * Game.TearDmg + 5f * Game.DiveDmg) * power - 1f, "a dead enemy's darts come too, into the others (" + (a0 - pack[0].Hp + a2 - pack[2].Hp).ToString("0.0") + ")");

        // a heavy one is hurt but not moved
        Clear();
        var big = Foe(EnemyType.Thunderhead, from + new V2(200f, 0f));
        Next(Game.DartRun);
        Click(big.Pos, 0.45f);
        pre = big.Hp;
        Step(dt, big.Pos, true, false);
        high = 0f;
        for (int f = 0; f < 60; f++) { Step(dt, big.Pos, false, false); high = Math.Max(high, Game.AirHeight(big)); }
        Check(pre - big.Hp >= 5f * (Game.TearDmg + Game.DiveDmg) * power - 1f && high == 0f, "a heavy enemy takes it all but keeps its feet (" + (pre - big.Hp).ToString("0") + ")");

        // the parry drops a move that hasn't landed; another weapon leaves the darts behind
        Clear();
        foe = Foe(EnemyType.Grunt, from + new V2(200f, 0f));
        Next(Game.DartRun);
        Click(foe.Pos, 0.45f);
        Step(0.05f, foe.Pos, true, false);
        parry = true;
        Step(0.3f, foe.Pos, false, false);
        parry = false;
        Check(Swings(Game.DartBroken) == 1 && Seen(FxKind.DartTear) == 0 && In(foe) == 5, "a parry drops the tear; the darts stay in (" + In(foe) + ")");
        me.Weapon = Defs.WeaponOf(WeaponId.SanguineOrb);
        Step(0.1f, foe.Pos, false, false);
        Check(me.Thirst.In.Count == 0 && Seen(FxKind.DartTear) == 1 && Seen(FxKind.DartDive) == 0, "putting the weapon away, they fall out");
        me.Weapon = w;
        Step(1.2f, foe.Pos, false, false);

        // --- A hurt teammate ---
        Clear();
        mateAt = from + new V2(180f, 0f);
        foe = Foe(EnemyType.Grunt, from + new V2(300f, 0f));
        Step(0.1f, mateAt, false, false);
        mate.Hp = mate.MaxHp * 0.2f;
        float h0 = mate.Hp;
        Click(mateAt, 0.35f);
        Check(Math.Abs(mate.Hp - h0 - 2f * Game.TransfuseHeal) < 3f && me.Thirst.In.Count(d => d.Given) == 2 && In(foe) == 0, "darts heal a hurt teammate in the way " + Game.TransfuseHeal + " each and stick in them (+" + (mate.Hp - h0).ToString("0.0") + ")");
        mate.Hp = mate.MaxHp;
        Next(Game.DartRun);
        Click(mateAt, 0.5f);
        Check(In(foe) == 5, "with nothing to heal they fly on to the enemy behind (" + In(foe) + ")");
        mate.Hp = h0 = mate.MaxHp * 0.3f;
        pre = foe.Hp;
        Click(foe.Pos, 1f);
        int third = kinds.Count(fx => fx.Kind == FxKind.DartDive && (int)fx.Pos2.Y == Game.StandBase - 2);
        Check(third == 2 && Math.Abs(mate.Hp - h0 - third * Game.DiveHeal) < 4f && Seen(FxKind.DartHeal) >= 1, "one in three of the ring dives into the most hurt player, " + Game.DiveHeal + " each (" + third + ", +" + (mate.Hp - h0).ToString("0.0") + ")");
        Check(pre - foe.Hp >= (5f * Game.TearDmg + 5f * Game.DiveDmg) * power - 1f, "the rest into the enemy (" + (pre - foe.Hp).ToString("0.0") + ")");

        // --- Full Draw ---
        Clear(); Ready();
        pinned = false;
        me.Pos = from;
        mateAt = from + new V2(60f, 160f);
        V2 mid = from + new V2(250f, 0f);
        var near = new[] { Foe(EnemyType.Grunt, mid), Foe(EnemyType.Grunt, mid + new V2(40f, 45f)), Foe(EnemyType.Thunderhead, mid + new V2(50f, -60f)) };
        var away = Foe(EnemyType.Grunt, mid + new V2(0f, 260f));
        mate.Hp = h0 = mate.MaxHp * 0.2f;
        Step(0.3f, mid, false, true);
        Check(Seen(FxKind.FullDraw) == 1 && near.All(e => e.Hp >= 1e6f) && g.DrawNow > 0f, "Full Draw: the syringe grows, nothing has hit yet");
        Step(0.17f, mid, true, false);
        float stab = Game.DrawStabDmg * power;
        Check(Hurt(near[0]) >= stab - 0.5f && Hurt(near[0]) < stab * 1.5f && near[0].StunT > 0f, "you dash in and stab the one at your cursor for " + stab.ToString("0") + ", and it's held there (" + Hurt(near[0]).ToString("0.0") + ")");
        float gap = near[0].Pos.DistanceTo(me.Pos);
        Check(Math.Abs(gap - Game.DrawOff) < 14f, "you stand a needle's length from it (" + gap.ToString("0") + " px)");
        Step(0.5f, mid, true, false);
        float drunk = Hurt(near[1]), sip = Game.DrawDrinkDmg * power;
        Check(drunk >= sip - 0.5f && drunk < sip * 1.6f && away.Hp >= 1e6f && Seen(FxKind.DrawDrink) == 3, "the plunger drinks " + sip.ToString("0") + " from everyone round it, not from one far off (" + drunk.ToString("0.0") + ")");
        Check(Seen(FxKind.DartSwing) == 0, "Fire waits for it");
        var before = near.Select(e => e.Hp).ToArray();
        float back = me.Pos.X;
        float[] up = new float[3];
        for (int f = 0; f < 56; f++) { Step(dt, mid, false, false); for (int i = 0; i < 3; i++) up[i] = Math.Max(up[i], Game.AirHeight(near[i])); }
        float ram = Game.DrawRamDmg * power;
        Check(near.Select((e, i) => before[i] - e.Hp).All(d => d >= ram - 0.5f && d < ram * 1.5f) && away.Hp >= 1e6f, "then the whole barrel, " + ram.ToString("0") + " to each in the cone (" + string.Join("/", near.Select((e, i) => (before[i] - e.Hp).ToString("0")).ToArray()) + ")");
        Check(up[0] > 20f && up[1] > 20f && up[2] == 0f && me.Pos.X < back - 20f, "it throws them up, not the heavy one; you kicked off " + (back - me.Pos.X).ToString("0") + " px back");
        Check(Math.Abs(mate.Hp - h0 - Game.DrawHeal) < 6f && Seen(FxKind.DartGive) == 1, "the most hurt player near is healed " + Game.DrawHeal + " (" + (mate.Hp - h0).ToString("0.0") + ")");
        Check(g.DrawNow < 0f && g.DashT <= 0f && theirs.Contains(FxKind.FullDraw) && theirs.Contains(FxKind.DrawRam) && theirs.Contains(FxKind.DrawDrink), "then you're free again, and the other screen saw all of it");
        float stop = me.Pos.X;
        walk = new V2(-1f, 0f);
        Step(0.3f, mid, false, false);
        walk = V2.Zero;
        Check(me.Pos.X < stop - 20f, "and can walk off (" + (stop - me.Pos.X).ToString("0") + " px)");
        Forget();
        Step(0.3f, mid, false, true);
        Check(Seen(FxKind.FullDraw) == 0, "Alt again during its " + Game.DrawCd + " s cooldown does nothing");

        Clear(); Ready();
        me.Pos = from;
        Step(0.3f, mid, false, true);
        Check(Seen(FxKind.FullDraw) == 0 && g.HemomancerAltCd(WeaponId.TransfusionDarts) <= 0f, "nobody in reach: nothing happens, and nothing is spent");
        foe = Foe(EnemyType.Grunt, mid);
        Step(0.1f, mid, false, false);
        Step(0.42f, mid, false, true);
        float after = foe.Hp;
        parry = true;
        Step(0.2f, mid, false, false);
        parry = false;
        stop = me.Pos.X;
        Step(1.4f, mid, false, false);
        Check(after < 1e6f && foe.Hp == after && kinds.Any(fx => fx.Kind == FxKind.FullDraw && fx.Pos2.Y == 0f) && Math.Abs(me.Pos.X - stop) < 1f, "a parry drops the syringe: no more of it, and no more dash (" + Hurt(foe).ToString("0") + ")");

        // a dodge lets you go; the rest still comes
        Clear(); Ready();
        me.Pos = from;
        foe = Foe(EnemyType.Grunt, mid);
        Step(0.6f, mid, false, true);
        dodge = true; walk = new V2(0f, 1f);
        Step(dt, mid, false, false);
        dodge = false; walk = V2.Zero;
        bool free = g.DrawNow < 0f;
        float y0 = me.Pos.Y;
        Step(0.25f, mid, false, false);
        Check(free && me.Pos.Y > y0 + 30f, "a dodge lets you go of it early (" + (me.Pos.Y - y0).ToString("0") + " px)");

        // on a client: the message reaches the host
        Clear();
        me.Pos = from;
        mate.Kit = Kit.Hemomancer; mate.Role = Role.Healer; mate.Weapon = w;
        var cm = client.Game.Players[2];
        cm.Kit = Kit.Hemomancer; cm.Role = Role.Healer; cm.Weapon = w;
        foe = Foe(EnemyType.Grunt, mateAt + new V2(200f, 0f));
        Step(0.3f, mid, false, false);
        float off = 0f;
        for (int f = 0; f < 100; f++)
        {
            me.Pos = from;
            host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = mid });
            client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = foe.Pos, WeaponAction = f > 2 && f < 6 });
            off = Math.Max(off, cm.Pos.X - mateAt.X);
        }
        Check(Hurt(foe) >= (Game.DrawStabDmg + Game.DrawDrinkDmg + Game.DrawRamDmg) * 0.9f && off > 60f, "a client's Full Draw works too (" + Hurt(foe).ToString("0") + ", dashed " + off.ToString("0") + " px)");
    }
}
