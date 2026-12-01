using System;
using System.Linq;
using Arena;

// Move swaps (Docs/MoveSwaps.md, MoveSwaps.cs): Very Rare cards that replace the Dodge or the Parry.
// Phase Shift: no dash, a 0.6 s ghost (shots pass through, half speed, no shooting), 1.6 s cooldown, seen by the client,
// a client's own press reaches the host. Bubble: a 360° dome that slows enemy shots to a quarter, soaks 60 at your body
// then breaks, no perfect parry, full move speed. The pool: one swap per move, the shield's own cards leave with Bubble.
static partial class Program
{
    static void MoveSwapsTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var recalc = typeof(Game).GetMethod("Recalc", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        Func<string, int> Card = name => Array.FindIndex(Upgrades.All, u => u.Name == name);

        // The pool.
        var none = new System.Collections.Generic.List<int>();
        var phase = new System.Collections.Generic.List<int> { Card("Phase Shift") };
        var bubble = new System.Collections.Generic.List<int> { Card("Bubble") };
        Check(Card("Phase Shift") >= 0 && Card("Bubble") >= 0 && Upgrades.All[Card("Bubble")].Rarity == Rarity.VeryRare && Upgrades.All[Card("Phase Shift")].Rarity == Rarity.VeryRare,
            "Phase Shift and Bubble are Very Rare cards");
        Check(Game.SwapAvailable(Upgrades.All[Card("Phase Shift")], none) && !Game.SwapAvailable(Upgrades.All[Card("Phase Shift")], phase),
            "Phase Shift is offered once: holding it takes it out of the pool");
        Check(Game.SwapAvailable(Upgrades.All[Card("Bubble")], phase) && !Game.SwapAvailable(Upgrades.All[Card("Bubble")], bubble),
            "a Dodge swap leaves the Parry swap in the pool; a Parry swap takes itself out");
        Check(new[] { "Wide Guard", "Riposte", "Counterstance", "Light Guard" }.All(n => Game.SwapAvailable(Upgrades.All[Card(n)], none) && !Game.SwapAvailable(Upgrades.All[Card(n)], bubble))
            && Game.SwapAvailable(Upgrades.All[Card("Reinforced Guard")], bubble) && Game.SwapAvailable(Upgrades.All[Card("Ghost Step")], phase),
            "the shield's cards leave with Bubble; Reinforced Guard stays, and Ghost Step stays with Phase Shift");

        var s = StartBuffed(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var cg = s[1].Game;
        var me = g.Players[1];
        var ally = g.Players[2];
        PlayerInput hostIn = new PlayerInput(), clientIn = new PlayerInput();
        Action<int> step = frames =>
        {
            for (int f = 0; f < frames; f++)
            {
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Speed = 0f; e.Pos = new V2(-400f, -400f); }
                s[0].Poll(); g.FixedStep(dt, hostIn); g.Update(dt);
                s[1].Poll(); cg.FixedStep(dt, clientIn); cg.Update(dt);
                hostIn.Dodge = clientIn.Dodge = false;
            }
        };
        Action<Player, string> give = (p, name) => { p.Taken.Add(Card(name)); recalc.Invoke(g, new object[] { p }); };
        Func<V2, V2, Bullet> enemyShot = (at, vel) => (Bullet)shoot.Invoke(g, new object[] { (byte)10, at, vel, 0f, 5f, 10f, 0, false, 0f });

        // Phase Shift: no dash, a ghost for 0.6 s that the client sees; shots pass through; no shooting; half speed.
        give(me, "Phase Shift");
        step(10);
        V2 start = me.Pos = new V2(600f, 450f);
        me.Hp = me.MaxHp;
        hostIn = new PlayerInput { AimAt = start + new V2(200f, 0f), Dodge = true };
        step(1);
        Check(Math.Abs(me.PhaseShiftT - Game.PhaseTime) < 0.05f && me.InvulnT >= Game.PhaseTime - 0.05f && g.DashT <= 0f,
            "Phase Shift: a press turns you to a ghost for 0.6 s instead of dashing");
        enemyShot(me.Pos + new V2(-30f, 0f), new V2(300f, 0f));
        hostIn = new PlayerInput { AimAt = start + new V2(200f, 0f), Fire = true };
        int shotsBefore = g.Bullets.Values.Count(b => b.Owner == me.Id);
        step(6);
        bool clientSees = cg.Players[1].PhaseShiftT > 0f;
        Check(me.Hp >= me.MaxHp - 0.01f, "a shot passes through the ghost");
        Check(g.Bullets.Values.Count(b => b.Owner == me.Id) == shotsBefore && !me.Firing, "the ghost can't shoot");
        Check(clientSees, "the client sees the ghost (PhaseShiftT is in the snapshot)");
        V2 before = me.Pos;
        hostIn = new PlayerInput { AimAt = start + new V2(200f, 0f), Move = new V2(1f, 0f) };
        step(6);
        float ghostStep = me.Pos.DistanceTo(before);
        step(40);
        before = me.Pos;
        step(6);
        float walkStep = me.Pos.DistanceTo(before);
        Console.WriteLine("  phase shift: ghost walks {0:0.0} px, then {1:0.0} px in 0.1 s", ghostStep, walkStep);
        Check(Math.Abs(ghostStep / walkStep - Game.PhaseSlow) < 0.1f, "the ghost walks at half speed");
        Check(me.PhaseShiftT <= 0f, "the ghost ends after 0.6 s");
        hostIn = new PlayerInput { Dodge = true };
        step(1);
        Check(me.PhaseShiftT <= 0f, "Phase Shift has a 1.6 s cooldown (no second ghost at 0.9 s)");
        step(50);
        hostIn = new PlayerInput { Dodge = true };
        step(1);
        Check(me.PhaseShiftT > 0f, "...and is ready again after it");

        // A client's own press reaches the host.
        give(ally, "Phase Shift");
        step(40);
        clientIn = new PlayerInput { Dodge = true };
        step(3);
        Check(ally.PhaseShiftT > 0.4f && ally.InvulnT > 0.4f, "a client's Phase Shift reaches the host (ghost and untouchable there)");
        step(60);

        // Bubble: 360°, slows shots, soaks 60 at your body, no perfect parry, full speed.
        give(me, "Bubble");
        step(60);  // (down long enough that a fresh raise would be a perfect parry with the shield)
        me.Pos = start;
        me.Hp = me.MaxHp;
        hostIn = new PlayerInput { AimAt = start + new V2(200f, 0f), Parry = true };
        step(1);
        Check(Game.BubbleOn(me) && Math.Abs(Game.ParryMax(me) - Game.BubbleSoak) < 0.01f, "Bubble: the Parry key raises a dome that soaks 60");
        var behind = enemyShot(start + new V2(-60f, 0f), new V2(300f, 0f));  // from behind, inside the dome
        var outside = enemyShot(start + new V2(0f, -200f), new V2(0f, 300f));
        V2 b0 = behind.Pos, o0 = outside.Pos;
        step(6);
        float inMove = behind.Pos.DistanceTo(b0), outMove = outside.Pos.DistanceTo(o0);
        Console.WriteLine("  bubble: a shot inside moves {0:0.0} px in 0.1 s, one outside {1:0.0} px", inMove, outMove);
        Check(Math.Abs(inMove / outMove - Game.BubbleSlow) < 0.05f, "shots inside the dome fly at a quarter speed");
        float hp0 = me.ParryHp;
        step(30);
        Check(me.Hp >= me.MaxHp - 0.01f && me.ParryHp < hp0 && !g.Bullets.ContainsKey(behind.Id), "a shot from behind that crawls to you hits the dome, not you");
        Check(!g.Bullets.Values.Any(b => b.Owner == me.Id && b.Kind == Defs.ParryNeedle), "no perfect parry: nothing is sent back");
        hostIn = new PlayerInput { AimAt = start + new V2(200f, 0f), Parry = true, Move = new V2(0f, 1f) };
        step(10);  // (up to speed)
        before = me.Pos;
        step(6);
        float bubbleStep = me.Pos.DistanceTo(before);
        Console.WriteLine("  bubble: walks {0:0.0} px in 0.1 s with the dome up (walking {1:0.0})", bubbleStep, walkStep);
        Check(Math.Abs(bubbleStep - walkStep) < 1f, "you move at full speed with the dome up");
        hostIn = new PlayerInput { AimAt = start + new V2(200f, 0f), Parry = true };
        for (int i = 0; i < 8 && me.ParryBroken <= 0f; i++)
        {
            enemyShot(me.Pos + new V2(0f, -30f), new V2(0f, 300f));
            step(30);
        }
        Check(me.ParryBroken > 0f && !Game.BubbleOn(me), "the dome breaks once it has soaked 60");
            // Step 3: weapons get no perfect-parry bonus by default; each comes back as a Rare card for that weapon (and leaves with Bubble).
        var bonus = new[] {
            new { Card = "Rime Counter", Weapon = WeaponId.FrostLance, Call = "PrimeRime" },
            new { Card = "Steadfast Faith", Weapon = WeaponId.Vowguard, Call = "ArmVgFaith" },
            new { Card = "Counter Hammer", Weapon = WeaponId.ArcKnuckles, Call = "ArmKnuckleCounter" },
            new { Card = "Star Thief", Weapon = WeaponId.FumaShuriken, Call = "FumaSteal" } };
        foreach (var x in bonus)
        {
            var u = Upgrades.All[Card(x.Card)];
            Check(u.Rarity == Rarity.Rare && u.Weapons != null && u.Weapons.Length == 1 && u.Weapons[0] == x.Weapon && u.ShieldCard && !Game.SwapAvailable(u, bubble),
                x.Card + " is a Rare card for its weapon only, and leaves the pool with Bubble");
            var p = ally;
            p.Taken.Clear();
            p.Weapon = Defs.WeaponOf(x.Weapon);
            recalc.Invoke(g, new object[] { p });
            p.Weapon = Defs.WeaponOf(x.Weapon);
            p.FumaStance = 1; p.FumaMinis = 0; p.FumaMiniFrom.Clear(); p.FlRime = false; p.VgFaith = 0; p.KnuckleArmed = false;
            Func<bool> got = () => p.FlRime || p.VgFaith > 0 || p.KnuckleArmed || p.FumaMinis > 0;
            var m = typeof(Game).GetMethod(x.Call, bf);
            object[] args = x.Call == "FumaSteal" ? new object[] { p, new Bullet { Kind = Defs.SmallShot } } : new object[] { p };
            m.Invoke(g, args);
            bool without = got();
            p.Taken.Add(Card(x.Card));
            recalc.Invoke(g, new object[] { p });
            p.Weapon = Defs.WeaponOf(x.Weapon);
            m.Invoke(g, args);
            Check(!without && got(), x.Card + ": a perfect parry gives the " + x.Weapon + " its bonus only with the card");
        }
}
}
