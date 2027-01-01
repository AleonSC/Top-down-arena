using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// Somebody too heavy to move, pushed (Assets/Scripts/Core/RockBack.cs), and Mag Dump on a boss: the ride and the flip off it (Assets/Scripts/Core/MagDump.cs).
static partial class Program
{
    /// Real play for `secs`: you move by yourself, `carry` moves what it likes first. Counts the rocks your friend sees.
    static int RockPlay(AltRig r, float secs, Func<int, PlayerInput> input, Action<int> carry = null)
    {
        int rocks = 0;
        var seen = new HashSet<Effect>(r.Client.Game.Effects);
        for (int f = 0; f < Math.Round(secs * 60f); f++)
        {
            foreach (var e in r.G.Enemies.Values) if (!r.Keep.Contains(e) && !r.Free.Contains(e)) e.Hp = 0f;
            if (carry != null) carry(f);
            r.Host.Poll(); r.G.FixedStep(dt0, input(f)); r.G.Update(dt0);
            r.Client.Poll(); r.Client.Game.FixedStep(dt0, new PlayerInput { AimAt = r.FriendPos }); r.Client.Game.Update(dt0);
            foreach (var fx in r.Client.Game.Effects)
                if (seen.Add(fx) && fx.Kind == FxKind.RockBack)
                    rocks++;
        }
        return rocks;
    }

    static bool rockSlid;  // the boss was pushed along at some point

    static void RockBackTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Soldier, 0);
        var me = r.Me;
        V2 aim = new V2(700f, 450f);
        SmgClear(r, aim);
        var push = typeof(Game).GetMethod("PushFoe", NonPub);
        Func<int, PlayerInput> still = f => new PlayerInput { AimAt = aim };
        var boss = SmgFoe(r, EnemyType.Warden, new V2(560f, 450f), 1e5f);
        V2 at = boss.Pos;
        Action<int> hold = f => { boss.Pos = at; };
        RockPlay(r, 1f, still, hold);

        push.Invoke(r.G, new object[] { boss, new V2(90f, 0f) });
        Check(boss.Pos.DistanceTo(at) < 0.01f && boss.KnockLeft.IsZero && boss.Hp == 1e5f && boss.StunT <= 0f, "a boss isn't moved, hurt or stunned by a push");
        int one = RockPlay(r, 0.3f, still, hold);
        Check(one == 1, "it rocks back, and your friend sees it (" + one + ")");
        RockPlay(r, 0.5f, still, hold);
        push.Invoke(r.G, new object[] { boss, new V2(6f, 0f) });
        int small = RockPlay(r, 0.6f, still, hold);
        int steady = RockPlay(r, 1.5f, still, f => { boss.Pos = at; push.Invoke(r.G, new object[] { boss, new V2(3f, 0f) }); });
        Check(small == 0 && steady >= 3 && steady <= 6, "a nudge does nothing, a steady push rocks it again and again, not every tick (" + small + ", " + steady + ")");

        var light = SmgFoe(r, EnemyType.Grunt, new V2(560f, 700f), 1e5f);
        push.Invoke(r.G, new object[] { light, new V2(90f, 0f) });
        Check(light.KnockLeft.X > 80f, "a light one slides as ever");
        r.Free.Remove(light);

        // a weapon that shoves, for real
        float hp = boss.Hp;
        me.Pos = new V2(440f, 450f);
        int blown = RockPlay(r, 1.5f, f => new PlayerInput { AimAt = at, Fire = true }, f => { boss.Pos = at; boss.FireT = 99f; });
        Check(blown > 0 && boss.Hp < hp, "the Air Cannon's blasts rock it (" + blown + ")");

        // the abilities that push: Roar's three waves, Shockwave's one
        var ability = typeof(Game).GetMethod("HostAbility", NonPub, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
        var heavy = SmgFoe(r, EnemyType.Thunderhead, new V2(440f, 330f), 1e5f);
        V2 by = heavy.Pos;
        Func<AbilityId, int> cast = id =>
        {
            RockPlay(r, 1f, still, f => { boss.Pos = at; heavy.Pos = by; heavy.KnockLeft = V2.Zero; });
            boss.Hp = heavy.Hp = 1e5f; boss.StunT = 0f;
            me.Pos = new V2(440f, 450f); me.Aim = 0f;
            me.Slots[0].Id = id; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
            ability.Invoke(r.G, new object[] { me.Id, 0, at, false });
            return RockPlay(r, 1.6f, f => new PlayerInput { AimAt = at }, f =>
            {
                rockSlid |= !boss.KnockLeft.IsZero;
                boss.Pos = at; boss.FireT = heavy.FireT = 99f; me.InvulnT = 1f;
            });
        };
        rockSlid = false;
        int roar = cast(AbilityId.Roar);
        Check(roar == 3 && boss.Hp < 1e5f && boss.StunT <= 0f && !rockSlid, "each of Roar's three waves rocks a boss in its cone, without moving or stunning it (" + roar + ")");
        int wave = cast(AbilityId.Shockwave);
        float slid = heavy.Pos.DistanceTo(by);
        Check(wave == 2 && boss.Hp < 1e5f && !rockSlid, "Shockwave rocks the boss and the Heavy it reaches, once each (" + wave + ")");
        Check(slid > 30f && slid < 60f, "and still shoves the Heavy its 50 px (" + slid.ToString("0") + ")");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void MagRideTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Soldier, 3);
        var g = r.G; var me = r.Me;
        V2 aim = new V2(700f, 450f);
        SmgClear(r, aim);
        var boss = SmgFoe(r, EnemyType.Warden, new V2(530f, 450f), 1e5f);
        V2 from = boss.Pos;
        me.Pos = new V2(400f, 450f); me.Hp = me.MaxHp;
        // it walks off at 150 px/s while you're on it
        int orbs = 0;
        float worst = 0f, bootX = 0f, inv = 0f, hurt = 0f;
        int grabbed = 0;
        int rocks = RockPlay(r, 1.9f, f => new PlayerInput { AimAt = boss.Pos, WeaponAction = f >= 2 && f < 6 }, f =>
        {
            boss.FireT = 99f;
            boss.Pos = from + new V2(0f, 2.5f * f);
            hurt = Math.Max(hurt, me.MaxHp - me.Hp);
            orbs = Math.Max(orbs, SmgOrbs(r));
            if (me.MagGrab == boss.Id)
            {
                grabbed++;
                if (r.Client.Game.Players[1].MagGrab == boss.Id && me.MagT > 0.4f && me.MagT < 0.95f)
                    worst = Math.Max(worst, Math.Abs(me.Pos.DistanceTo(boss.Pos) - boss.Radius - Game.MagRideOut));
                bootX = me.Pos.DistanceTo(boss.Pos);
            }
            if (g.MagFlipping) inv = Math.Max(inv, me.InvulnT);
        });
        float all = 1e5f - boss.Hp, off = me.Pos.DistanceTo(boss.Pos);
        Console.WriteLine("  on a boss: " + all.ToString("0.0") + " damage, held " + grabbed + " ticks, off its edge by " + worst.ToString("0.0") + " at most, flipped from " + bootX.ToString("0") + " to " + off.ToString("0") + " px");
        Check(grabbed > 40 && worst > 0f && worst < 8f, "you ride a boss: it walks, you stay on it");
        Check(Math.Abs(all - Game.MagRounds * Game.MagDamage - Game.MagBoot - Game.MagBowl) < 1f, "it takes the magazine, the boot and the bowl it can't be thrown into (" + all.ToString("0.0") + ")");
        Check(orbs == Game.MagOrbs, "the three orbs still come out (" + orbs + ")");
        Check(rocks >= 1, "the boot rocks it back");
        Check(off - bootX > Game.MagFlipFar * 0.8f && inv > 0.3f && !g.MagRiding && !g.MagFlipping, "you flip off it, untouchable, and land");
        Check(hurt < 0.01f, "its body doesn't hurt you");

        // a dodge lets go: no flip, and you're where the dodge put you
        SmgClear(r, aim);
        boss = SmgFoe(r, EnemyType.Warden, new V2(530f, 450f), 1e5f);
        me.Pos = new V2(400f, 450f);
        bool flipped = false, rode = false, back = false;
        RockPlay(r, 1.6f, f => new PlayerInput { AimAt = boss.Pos, Move = f >= 36 && f < 44 ? new V2(-1f, 0f) : V2.Zero, WeaponAction = f >= 2 && f < 6, Dodge = f == 36, DodgeHeld = f == 36 }, f =>
        {
            boss.FireT = 99f; boss.Pos = new V2(530f, 450f);
            rode |= g.MagRiding;
            back |= f > 44 && g.MagRiding;
            flipped |= g.MagFlipping;
        });
        Check(rode && !back && !flipped, "a dodge lets go of it for good");

        // a Heavy that would die of the rounds hangs on till the boot
        SmgClear(r, aim);
        var big = SmgFoe(r, EnemyType.Thunderhead, new V2(490f, 450f), 30f);
        me.Pos = new V2(400f, 450f);
        float diedAt = -1f;
        RockPlay(r, 1.6f, f => new PlayerInput { AimAt = new V2(490f, 450f), WeaponAction = f >= 2 && f < 6 }, f =>
        {
            big.FireT = 99f;
            if (big.Hp <= 0f && diedAt < 0f) diedAt = me.MagT;
        });
        Check(diedAt >= Game.MagBootAt - 0.02f, "a weak Heavy dies of the boot, not before (" + diedAt.ToString("0.00") + ")");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
