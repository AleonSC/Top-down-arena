using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// A move that carries somebody off, on somebody too heavy to carry (Assets/Scripts/Core/Combat/Cling.cs): the Greatsword stuck fast in them and wrenched out
// (GreatswordSkewer.cs), the Lance's hook hauling you to them (Lance.cs). Mag Dump's ride: RockBack.cs.
static partial class Program
{
    static void ClingTest(float dt)
    {
        WrenchTest();
        HookFlyTest();
    }

    /// Nobody about, you at 400,450 with nothing on cooldown.
    static void ClingClear(AltRig r, V2 at)
    {
        var me = r.Me;
        foreach (var e in r.G.Enemies.Values) e.Hp = 0f;
        r.Free.Clear(); r.Keep.Clear();
        RockPlay(r, 1.6f, f => new PlayerInput { AimAt = at + new V2(200f, 0f) }, f => { me.Pos = at; });
        r.G.Orbs.Clear(); r.G.Bullets.Clear();
        me.FangCd = me.LanceHookCd = me.LanceVaultCd = 0f; me.InvulnT = 0f; me.Hp = me.MaxHp;
        typeof(Game).GetField("fangLocalCd", NonPub).SetValue(r.G, 0f);
        typeof(Game).GetField("hookLocalCd", NonPub).SetValue(r.G, 0f);
    }

    static void WrenchTest()
    {
        var r = AltRigFor(Role.Tank, Kit.Knight, 0);
        var g = r.G; var me = r.Me;
        me.Weapon = Defs.WeaponOf(WeaponId.Greatsword);
        V2 at = new V2(400f, 450f);
        float unit = me.Weapon.Damage * me.Stats.DmgMult, stab = unit * Game.SkewerMult, rip = unit * (Game.SkewerCrashMult + Game.SkewerCrashPer);
        Func<Enemy, Func<int, PlayerInput>> press = e => f => new PlayerInput { AimAt = e.Pos, WeaponAction = f >= 2 && f < 5 };

        // a boss that walks off while it's in
        ClingClear(r, at);
        var boss = SmgFoe(r, EnemyType.Warden, new V2(540f, 450f), 1e5f);
        var by = SmgFoe(r, EnemyType.Brute, new V2(540f, 545f), 1e5f);
        V2 from = boss.Pos, side = by.Pos;
        int held = 0, seen = 0, clip = 0;
        float off = 0f, hurt = 0f, inv = 0f, stabbed = 0f, edge = 0f;
        bool air = false, leapt = false;
        int rocks = RockPlay(r, 1.5f, press(boss), f =>
        {
            boss.FireT = by.FireT = 99f;
            boss.Pos = from + new V2(0f, -1.5f * f); by.Pos = side + new V2(0f, -1.5f * f);
            hurt = Math.Max(hurt, me.MaxHp - me.Hp);
            air |= Game.Airborne(boss) || boss.StunT > 0f && boss.StunT > 0.6f;
            if (g.GreatHanging)
            {
                held++;
                if (held > 12) off = Math.Max(off, Math.Abs(me.Pos.DistanceTo(boss.Pos) - boss.Radius - me.Def.BodyR));
                stabbed = 1e5f - boss.Hp;
                edge = me.Pos.DistanceTo(boss.Pos);
            }
            if (r.Client.Game.Players[1].Skewered.Contains(boss.Id)) seen++;
            if (r.Client.Game.Players[1].GreatStep == (byte)Game.GreatMove.Wrench) clip++;
            if (g.LeapingOff) { leapt = true; inv = Math.Max(inv, me.InvulnT); }
        });
        float all = 1e5f - boss.Hp, gone = me.Pos.DistanceTo(boss.Pos) - edge;
        Console.WriteLine("  greatsword in a boss: stab {0:0}, then {1:0} ({2:0} beside it), held {3} ticks, {4:0} px off it at most, leapt {5:0} px, rocks {6}", stabbed, all - stabbed, 1e5f - by.Hp, held, off, gone, rocks);
        Check(held > 24 && off < 24f, "the sword sticks in a boss and you go where it goes");
        Check(seen > 20 && clip > 20, "your friend sees the sword in it");
        Check(Math.Abs(stabbed - stab) < 1f && Math.Abs(all - stab - rip) < 1f, "wrenched out, it does what one thrown would have crashed for (" + rip.ToString("0") + "), no more");
        Check(Math.Abs(1e5f - by.Hp - rip) < 1f, "and to whoever is by it");
        Check(!air && rocks >= 1, "the boss isn't lifted or stunned, it rocks");
        Check(leapt && inv > 0.25f && gone > 30f && !g.GreatHanging && !g.LeapingOff, "you leap off it, untouchable, and land");
        Check(hurt < 0.01f && me.Skewered.Count == 0, "its body doesn't hurt you");

        // a light one in line too: they're thrown, as ever
        ClingClear(r, at);
        boss = SmgFoe(r, EnemyType.Warden, new V2(560f, 450f), 1e5f);
        var light = SmgFoe(r, EnemyType.Grunt, new V2(460f, 450f), 1e5f);
        bool up = false, hung = false;
        RockPlay(r, 1.6f, press(boss), f => { boss.FireT = light.FireT = 99f; boss.Pos = new V2(560f, 450f); up |= Game.Airborne(light); hung |= g.GreatHanging; });
        Check(up && !hung, "with a light one on the blade too, it's the throw");

        // a dodge lets go, for good
        ClingClear(r, at);
        boss = SmgFoe(r, EnemyType.Warden, new V2(540f, 450f), 1e5f);
        hung = leapt = false;
        bool back = false;
        RockPlay(r, 1.5f, f => new PlayerInput { AimAt = boss.Pos, WeaponAction = f >= 2 && f < 5, Move = f >= 24 && f < 32 ? new V2(-1f, 0f) : V2.Zero, Dodge = f == 24, DodgeHeld = f == 24 }, f =>
        {
            boss.FireT = 99f; boss.Pos = new V2(540f, 450f);
            hung |= g.GreatHanging; back |= f > 32 && g.GreatHanging; leapt |= g.LeapingOff;
        });
        Console.WriteLine("  dodged off it: {0:0} damage", 1e5f - boss.Hp);
        Check(hung && !back && !leapt && Math.Abs(1e5f - boss.Hp - stab) < 1f && me.Skewered.Count == 0, "a dodge lets go: the stab is all it does");

        // dying on it
        ClingClear(r, at);
        boss = SmgFoe(r, EnemyType.Thunderhead, new V2(520f, 450f), 1e5f);
        hung = false;
        RockPlay(r, 1.2f, press(boss), f => { boss.FireT = 99f; hung |= g.GreatHanging; if (f == 24) boss.Hp = 0f; });
        Check(hung && !g.GreatHanging && me.Skewered.Count == 0, "if it dies you're let go");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void HookFlyTest()
    {
        var r = AltRigFor(Role.Tank, Kit.Knight, 0);
        var g = r.G; var me = r.Me;
        me.Weapon = Defs.WeaponOf(WeaponId.Lance);
        V2 at = new V2(400f, 450f);
        foreach (var kind in new[] { EnemyType.Warden, EnemyType.Thunderhead })
        {
            ClingClear(r, at);
            me.LanceRush = true;
            var big = SmgFoe(r, kind, new V2(640f, 470f), 1e5f);
            V2 stood = big.Pos;
            float hurt = 0f, inv = 0f;
            int flying = 0;
            bool hook = false, primed = false;
            int rocks = RockPlay(r, 0.55f, f => new PlayerInput { AimAt = big.Pos + new V2(6f, 0f), WeaponAction = f >= 2 && f < 5 }, f =>
            {
                big.FireT = 99f; big.Pos = stood;
                hurt = Math.Max(hurt, me.MaxHp - me.Hp);
                if (g.HookFlying) { flying++; inv = Math.Max(inv, me.InvulnT); }
                hook |= r.Client.Game.Effects.Any(e => e.Kind == FxKind.LanceHook && (int)Math.Round(e.Radius) % 16 == 2);
                primed |= r.Client.Game.Players[1].LancePrimed;
            });
            float gap = me.Pos.DistanceTo(big.Pos) - big.Radius - me.Def.BodyR, took = 1e5f - big.Hp;
            Console.WriteLine("  hook on a {0}: {1:0} px off its edge after, took {2:0}, {3} ticks in the air, rocks {4}", kind, gap, took, flying, rocks);
            Check(gap > -2f && gap < 60f && flying > 8, "the hook hauls you to a " + kind);
            Check(Math.Abs(took - 20f) < 0.5f, "the hook's 10 and the bash's 10, as on a light one");
            Check(inv > 0f && hurt < 0.01f && hook && primed && rocks >= 1, "untouchable on the way, seen by your friend, the Breaching Thrust primed, and it rocks");
            float hp = big.Hp;
            RockPlay(r, 1f, f => new PlayerInput { AimAt = big.Pos, Fire = f < 12 }, f => { big.FireT = 99f; big.Pos = stood; });
            Check(hp - big.Hp > 20f, "and the Breaching Thrust goes in (" + (hp - big.Hp).ToString("0") + ")");
        }

        // a light one still comes to you
        ClingClear(r, at);
        me.LanceRush = true;
        var small = SmgFoe(r, EnemyType.Grunt, new V2(620f, 450f), 1e5f);
        bool flew = false;
        float near = 999f;
        RockPlay(r, 0.6f, f => new PlayerInput { AimAt = small.Pos, WeaponAction = f >= 2 && f < 5 }, f => { small.FireT = 99f; flew |= g.HookFlying; near = Math.Min(near, small.Pos.DistanceTo(me.Pos)); });
        Check(!flew && near < Game.HookHold + 24f && me.Pos.DistanceTo(at) < 40f, "a light one is hauled to you, as ever");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
