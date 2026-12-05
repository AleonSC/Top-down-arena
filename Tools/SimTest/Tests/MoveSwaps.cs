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

        var s = StartScripted(dt, 1, 0);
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
        // A snapshot the host built before it saw the press doesn't end the ghost on the client's own screen.
        cg.Me.PhaseShiftT = Game.PhaseTime;  // (as the client's StartPhase leaves it)
        for (int f = 0; f < 6; f++) { s[0].Poll(); g.FixedStep(dt, hostIn); g.Update(dt); }
        s[1].Poll();
        Console.WriteLine("  client's own ghost after a stale snapshot: {0:0.00} s (host has {1:0.00})", cg.Me.PhaseShiftT, ally.PhaseShiftT);
        Check(cg.Me.PhaseShiftT > 0.4f && ally.PhaseShiftT <= 0f, "a snapshot from before the host saw the press doesn't end the client's own ghost");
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

// Grapple (Grapple.cs, Docs/MoveSwaps.md step 4): the Dodge key fires a hook; a light enemy is yanked in and stunned; held on a
// heavy enemy or a wall you swing on the rope, untouchable, and letting go flings you off; nothing in range does nothing; a tap
// that lets go early doesn't swing; a client's press works the same.
static partial class Program
{
    static void GrappleTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        Func<string, int> Card = name => Array.FindIndex(Upgrades.All, u => u.Name == name);
        var grapple = Upgrades.All[Card("Grapple")];
        Check(grapple.Rarity == Rarity.VeryRare && !Game.SwapAvailable(grapple, new System.Collections.Generic.List<int> { Card("Phase Shift") })
            && !Game.SwapAvailable(Upgrades.All[Card("Phase Shift")], new System.Collections.Generic.List<int> { Card("Grapple") })
            && Game.SwapAvailable(Upgrades.All[Card("Bubble")], new System.Collections.Generic.List<int> { Card("Grapple") }),
            "Grapple is a Very Rare Dodge swap: it and Phase Shift exclude each other, Bubble stays");

        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var cg = s[1].Game;
        var me = g.Players[1];
        var ally = g.Players[2];
        g.GrantUpgrade(1, Card("Grapple"));
        g.GrantUpgrade(2, Card("Grapple"));
        var keep = new System.Collections.Generic.HashSet<int>();
        PlayerInput hostIn = new PlayerInput(), clientIn = new PlayerInput();
        bool heard = false;
        Action<int> step = frames =>
        {
            for (int f = 0; f < frames; f++)
            {
                foreach (var e in g.Enemies.Values) if (!keep.Contains(e.Id)) e.Pos = new V2(-600f, -600f); else e.FireT = 99f;
                s[0].Poll(); g.FixedStep(dt, hostIn); g.Update(dt);
                s[1].Poll(); cg.FixedStep(dt, clientIn); cg.Update(dt);
                foreach (var c in g.Sounds) heard |= c.Sfx == Sfx.GrappleLatch;
                hostIn.Dodge = clientIn.Dodge = false;
            }
        };
        Func<EnemyType, V2, Enemy> foe = (type, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Hp = e.MaxHp = 5000f; e.Speed = 0f; e.FireT = 99f;
            keep.Add(e.Id);
            return e;
        };
        V2 mid = (g.ArenaMin + g.ArenaMax) * 0.5f;
        step(30);

        // A light enemy: yanked to you, hurt and stunned.
        me.Pos = mid;
        var grunt = foe(EnemyType.Grunt, mid + new V2(220f, 0f));
        hostIn = new PlayerInput { AimAt = grunt.Pos, Dodge = true };
        step(1);
        hostIn.AimAt = grunt.Pos;
        step(30);
        float gap = grunt.Pos.DistanceTo(me.Pos);
        Console.WriteLine("  grapple: grunt {0:0} px away after the yank, frozen {1:0.00} s, hurt {2:0}", gap, grunt.FrozenT, grunt.MaxHp - grunt.Hp);
        Check(gap < 60f && grunt.FrozenT > 0f && grunt.Hp < grunt.MaxHp && heard, "a light enemy is yanked to you, hurt and stunned (the hook clanks)");
        
        keep.Remove(grunt.Id); grunt.Hp = 0f;
        step(140);

        // A heavy enemy: hold the key and you swing round it (it stays put, hurt); let go and you fly off.
        me.Pos = mid;
        var brute = foe(EnemyType.RiotCaptain, mid + new V2(0f, 240f));
        V2 bruteAt = brute.Pos;
        float bruteHp = brute.Hp;
        hostIn = new PlayerInput { AimAt = brute.Pos, Dodge = true, DodgeHeld = true };
        step(1);
        hostIn = new PlayerInput { AimAt = brute.Pos, DodgeHeld = true, Move = new V2(1f, 0f) };
        float far = 0f, near = 1e9f, swept = 0f;
        V2 last = me.Pos;
        for (int i = 0; i < 70; i++)
        {
            step(1);
            if (g.SwingOn) { far = Math.Max(far, me.Pos.DistanceTo(brute.Pos)); near = Math.Min(near, me.Pos.DistanceTo(brute.Pos)); swept += me.Pos.DistanceTo(last); }
            last = me.Pos;
        }
        Console.WriteLine("  grapple: swung {0:0} px round the Riot Captain, {1:0}-{2:0} px from it; it moved {3:0} px, hurt {4:0}", swept, near, far, brute.Pos.DistanceTo(bruteAt), bruteHp - brute.Hp);
        Check(g.SwingOn && swept > 150f && far < 250f && near > brute.Radius + me.Def.BodyR && brute.Pos.DistanceTo(bruteAt) < 5f && brute.Hp < bruteHp,
            "a heavy enemy: you swing round it on the rope (it stays put and is hurt)");
        hostIn = new PlayerInput { AimAt = brute.Pos };
        step(30);
        Check(!g.SwingOn && me.GrappleSwingT <= 0f, "letting go ends the swing");
        keep.Remove(brute.Id); brute.Hp = 0f;
        step(160);

        // Nothing in range: nothing moves.
        me.Pos = mid;
        hostIn = new PlayerInput { AimAt = mid + new V2(-100f, -100f), Dodge = true, DodgeHeld = true };
        step(1);
        hostIn = new PlayerInput { AimAt = mid + new V2(-100f, -100f), DodgeHeld = true };
        step(30);
        Check(me.Pos.DistanceTo(mid) < 2f && !g.Swinging, "a hook that catches nothing comes back and leaves you where you were");
        int dodges0 = g.Dodges;
        hostIn = new PlayerInput { AimAt = mid + new V2(-100f, -100f), Dodge = true };
        step(1);
        Check(g.Dodges > dodges0, "a miss costs no cooldown: the hook fires again as soon as it's back");
        hostIn = new PlayerInput();
        step(160);

        // A wall (the arena's edge), 300 px off: hold and pump up along the swing, untouchable, the rope never stretching; let go
        // and you fly on well past the hook's old 320 px pull.
        V2 nearEdge = new V2(g.ArenaMax.X - 300f, mid.Y + 150f);
        me.Pos = nearEdge;
        hostIn = new PlayerInput { AimAt = nearEdge + new V2(400f, 0f), Dodge = true, DodgeHeld = true };
        step(1);
        hostIn = new PlayerInput { AimAt = nearEdge + new V2(400f, 0f), DodgeHeld = true, Move = new V2(0f, -1f) };
        float invul = 1f, stretch = 0f, top = 0f, rope0 = -1f;
        V2 prev = me.Pos;
        for (int i = 0; i < 36; i++)  // (let go heading up, before the swing turns you into the wall)
        {
            step(1);
            if (!g.SwingOn) { prev = me.Pos; continue; }
            float d = me.Pos.DistanceTo(g.SwingAnchor);
            if (rope0 < 0f) rope0 = d;
            stretch = Math.Max(stretch, d - rope0);
            invul = Math.Min(invul, me.InvulnT);
            top = Math.Max(top, me.Pos.DistanceTo(prev) / dt);
            prev = me.Pos;
        }
        bool swung = g.SwingOn;
        V2 letAt = me.Pos;
        hostIn = new PlayerInput { Move = V2.Zero };
        step(1);
        bool letFx = false;
        foreach (var fx in g.Effects) { int o, k, t; Game.GrappleDecode(fx.Radius, out o, out k, out t); letFx |= fx.Kind == FxKind.GrappleHook && k == Game.GrappleLet; }
        float flown = 0f;
        for (int i = 0; i < 150; i++) { V2 was = me.Pos; step(1); if (me.Pos.CloserThan(was, 60f)) flown += me.Pos.DistanceTo(was); }  // (path length: the open arena wraps you round)
        float total = flown + letAt.DistanceTo(nearEdge);
        Console.WriteLine("  grapple: swung on the wall up to {0:0} px/s, rope stretched {1:0.0} px, untouchable throughout ({2:0.00} s left at worst); flew {3:0} px after letting go, {4:0} px from the start",
            top, stretch, invul, flown, total);
        Check(swung && top > 500f && stretch < 2f && invul > 0f, "a wall: you swing on the rope, untouchable, faster as you pump and it reels in");
        Check(letFx && flown > 250f && total > 350f && me.GrappleSwingT <= 0f, "letting go flings you off with the swing's speed (further than the old pull), the rope lets go everywhere");

        // Let go before it catches: no swing.
        hostIn = new PlayerInput();
        step(160);
        me.Pos = nearEdge;
        hostIn = new PlayerInput { AimAt = nearEdge + new V2(400f, 0f), Dodge = true, DodgeHeld = true };
        step(1);
        hostIn = new PlayerInput { AimAt = nearEdge + new V2(400f, 0f) };
        step(40);
        Check(!g.Swinging && me.Pos.DistanceTo(nearEdge) < 2f && me.GrappleSwingT <= 0f, "a tap that lets go before the hook bites doesn't swing");
        step(160);

        // A client's press: it swings on its own screen and the host holds it untouchable until it lets go.
        V2 cStart = new V2(g.ArenaMin.X + 300f, mid.Y + 120f);
        ally.Pos = cg.Me.Pos = cStart;
        step(2);
        clientIn = new PlayerInput { AimAt = cStart + new V2(-400f, 0f), Dodge = true, DodgeHeld = true };
        step(1);
        clientIn = new PlayerInput { AimAt = cStart + new V2(-400f, 0f), DodgeHeld = true, Move = new V2(0f, -1f) };
        bool cSwung = false, hostHeld = false;
        for (int i = 0; i < 45; i++) { step(1); cSwung |= cg.SwingOn; hostHeld |= ally.GrappleSwingT > 0f && ally.InvulnT > 0f; }
        V2 cLet = cg.Me.Pos;
        clientIn = new PlayerInput();
        step(60);
        Console.WriteLine("  grapple (client): swung {0}, held untouchable by the host {1}, {2:0} px from the start, flew {3:0} px after letting go", cSwung, hostHeld, cg.Me.Pos.DistanceTo(cStart), cg.Me.Pos.DistanceTo(cLet));
        Check(cSwung && hostHeld && ally.GrappleSwingT <= 0f && cg.Me.Pos.DistanceTo(cLet) > 150f, "a client's Grapple swings it too, and the host lets go with it");
    }
}

// Maelstrom (Maelstrom.cs, Docs/MoveSwaps.md step 5): hold the Parry key and enemy shots near you bend in and circle you (up to
// 8, red aimed shots not); let go and they fly along your aim as needles, 1.5x; the key rests 0.8 s; the client sees the count.
static partial class Program
{
    static void MaelstromTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        Func<string, int> Card = name => Array.FindIndex(Upgrades.All, u => u.Name == name);
        var card = Upgrades.All[Card("Maelstrom")];
        Check(card.Rarity == Rarity.VeryRare && !Game.SwapAvailable(card, new System.Collections.Generic.List<int> { Card("Bubble") })
            && !Game.SwapAvailable(Upgrades.All[Card("Bubble")], new System.Collections.Generic.List<int> { Card("Maelstrom") })
            && Game.SwapAvailable(card, new System.Collections.Generic.List<int> { Card("Grapple") }),
            "Maelstrom is a Very Rare Parry swap: it and Bubble exclude each other, a Dodge swap doesn't");

        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var cg = s[1].Game;
        var me = g.Players[1];
        g.GrantUpgrade(1, Card("Maelstrom"));
        PlayerInput hostIn = new PlayerInput();
        Action<int> step = frames =>
        {
            for (int f = 0; f < frames; f++)
            {
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Speed = 0f; e.Pos = new V2(-600f, -600f); }
                s[0].Poll(); g.FixedStep(dt, hostIn); g.Update(dt);
                s[1].Poll(); cg.FixedStep(dt, new PlayerInput()); cg.Update(dt);
            }
        };
        Func<byte, V2, V2, Bullet> shot = (kind, at, vel) => (Bullet)shoot.Invoke(g, new object[] { kind, at, vel, 0f, 5f, 10f, 0, false, 0f });
        V2 mid = (g.ArenaMin + g.ArenaMax) * 0.5f;
        step(20);
        me.Pos = mid; me.Hp = me.MaxHp;
        V2 aim = mid + new V2(300f, 0f);
        hostIn = new PlayerInput { AimAt = aim, Parry = true };
        step(2);

        // A shot passing 70 px off you bends in and is caught.
        shot(10, mid + new V2(-100f, -70f), new V2(300f, 0f));
        step(40);
        Console.WriteLine("  maelstrom: {0} caught after a near miss, hp {1:0}/{2:0}", me.MaelstromN, me.Hp, me.MaxHp);
        Check(me.MaelstromN == 1 && me.Hp >= me.MaxHp - 0.01f, "a shot passing near you bends in and is caught, circling you");
        Check(cg.Players[1].MaelstromN == 1, "the client sees the shot circling (MaelstromN is in the snapshot)");

        // A red aimed shot isn't caught.
        shot(Defs.PierceShot, mid + new V2(-80f, 0f), new V2(300f, 0f));
        step(30);
        Check(me.MaelstromN == 1 && me.Hp < me.MaxHp, "a red aimed shot goes through and hits you");
        me.Hp = me.MaxHp;
        me.InvulnT = 0f;

        // Up to 8: the rest hit you.
        for (int i = 0; i < 10; i++)
            shot(10, mid + V2.FromAngle(i * 0.6f) * 90f, -V2.FromAngle(i * 0.6f) * 200f);
        step(40);
        Console.WriteLine("  maelstrom: {0} circling after 10 more, hp {1:0}/{2:0}", me.MaelstromN, me.Hp, me.MaxHp);
        Check(me.MaelstromN == Game.MaelstromCap && me.Hp < me.MaxHp, "it holds 8; shots past that hit you");

        // Let go: they fly along your aim as needles, and the key rests.
        int before = g.Bullets.Values.Count(b => b.Owner == me.Id && b.Kind == Defs.ParryNeedle);
        hostIn = new PlayerInput { AimAt = aim };
        step(2);
        var flung = g.Bullets.Values.Where(b => b.Owner == me.Id && b.Kind == Defs.ParryNeedle).ToList();
        bool along = flung.All(b => Math.Abs(MathX.WrapPi(b.Vel.Angle - 0f)) < 0.4f);
        Console.WriteLine("  maelstrom: let go, {0} needles flung, {1:0} damage each, rest {2:0.00} s", flung.Count - before, flung.Count > 0 ? flung[0].Dmg : 0f, me.ParryBroken);
        Check(me.MaelstromN == 0 && flung.Count - before == Game.MaelstromCap && along, "letting go flings every caught shot along your aim");
        Check(flung.Count > 0 && flung[0].Dmg >= 12f * Game.MaelstromMult * me.Stats.DmgMult * 0.99f && me.ParryBroken > 0f, "each hits 1.5x a parried needle, and the key rests");
    }
}

// The smart bot with a move swap card (BotMoveSwaps.cs, Docs/MoveSwaps.md step 6): a Phase Shift bot turns to a ghost under a
// wall of shots; a Grapple bot hooks a light enemy (never in a hurry); a Bubble bot raises the dome under fire; a Maelstrom
// bot collects shots and flings them back.
static partial class Program
{
    static void BotMoveSwapsTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        Func<string, int> Card = name => Array.FindIndex(Upgrades.All, u => u.Name == name);
        V2 center = new V2(Game.Width / 2f, Game.Height / 2f);
        Func<string, (Session[] s, Game g, Player bot)> setup = card =>
        {
            var t = BotWeaponSetup(dt, BotSkill.Expert, Role.Dps, 0);
            t.g.GrantUpgrade(1, Card(card));
            return t;
        };
        Action<Game, Player> wall = (g, bot) =>
        {
            for (int k = -5; k <= 5; k++)
                shoot.Invoke(g, new object[] { Defs.SmallShot, bot.Pos + new V2(450f, k * 20f), new V2(-560f, 0f), 0f, 2f, 10f, -1, false, 0f });
        };

        // Phase Shift: walls of shots it can't walk out of, the parry broken: it turns to a ghost.
        {
            var (s, g, bot) = setup("Phase Shift");
            bot.Pos = center;
            int phases = 0;
            Action step = () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; g.Players[2].Pos = new V2(60f, 60f); bot.ParryBroken = 1f; if (bot.PhaseShiftT > Game.PhaseTime - 0.02f) phases++; };
            for (float t = 0f; t < 8f; t += dt)
            {
                if (MathX.Fmod(t, 2f) < dt)
                    for (int k = -12; k <= 12; k++)  // too tall to walk out of
                        shoot.Invoke(g, new object[] { Defs.SmallShot, bot.Pos + new V2(450f, k * 18f), new V2(-560f, 0f), 0f, 2f, 10f, -1, false, 0f });
                Run(s, dt, dt, null, step);
            }
            Console.WriteLine("  bot phase shift: {0} ghosts, {1} dodges counted", phases, g.BotDodges);
            Check(phases >= 2, "a Phase Shift bot turns to a ghost under walls of shots");
        }

        // Grapple: a grunt 220 px off, calm: it hooks it in.
        {
            var (s, g, bot) = setup("Grapple");
            bot.Pos = center;
            Run(s, dt, 0.5f, null, () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; });
            var grunt = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, center + new V2(220f, 0f), 0f, 0, false });
            grunt.SpawnT = 0f; grunt.Hp = grunt.MaxHp = 5000f; grunt.Speed = 0f;
            int d0 = g.BotDodges;
            float closest = 999f;
            Run(s, dt, 4f, null, () =>
            {
                foreach (var e in g.Enemies.Values) if (e != grunt) e.Hp = 0f;
                grunt.FireT = 99f;
                g.Players[2].Pos = new V2(60f, 60f);
                closest = Math.Min(closest, grunt.Pos.DistanceTo(bot.Pos));
            });
            Console.WriteLine("  bot grapple: {0} hooks, the grunt came within {1:0} px", g.BotDodges - d0, closest);
            Check(g.BotDodges > d0 && closest < 70f, "a Grapple bot hooks a light enemy in");
        }

        // Bubble: under walls of shots it raises the dome and comes out unhurt by most of them.
        {
            var (s, g, bot) = setup("Bubble");
            bot.Pos = center;
            int up = 0;
            Action step = () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; g.Players[2].Pos = new V2(60f, 60f); if (Game.BubbleOn(bot)) up++; };
            for (float t = 0f; t < 5f; t += dt)
            {
                if (MathX.Fmod(t, 1.5f) < dt)
                    wall(g, bot);
                Run(s, dt, dt, null, step);
            }
            Console.WriteLine("  bot bubble: dome up {0:0.0} s of 5", up * dt);
            Check(up > 0, "a Bubble bot raises the dome under fire");
        }

        // Maelstrom: shots come at it from an enemy's side: it catches them and lets go toward the enemy.
        {
            var (s, g, bot) = setup("Maelstrom");
            bot.Pos = center;
            var grunt = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, center + new V2(-350f, 0f), 0f, 0, false });
            grunt.SpawnT = 0f; grunt.Hp = grunt.MaxHp = 5000f; grunt.Speed = 0f;
            int caught = 0, flung = 0;
            var seen = new System.Collections.Generic.HashSet<int>();
            Action step = () =>
            {
                foreach (var e in g.Enemies.Values) if (e != grunt) e.Hp = 0f;
                grunt.FireT = 99f;
                g.Players[2].Pos = new V2(60f, 60f);
                caught = Math.Max(caught, bot.MaelstromN);
                foreach (var b in g.Bullets.Values) if (b.Owner == bot.Id && b.Kind == Defs.ParryNeedle && seen.Add(b.Id)) flung++;
            };
            for (float t = 0f; t < 5f; t += dt)
            {
                if (MathX.Fmod(t, 0.25f) < dt && t < 2f)
                    shoot.Invoke(g, new object[] { Defs.SmallShot, center + new V2(-300f, (t * 40f) % 60f - 30f), new V2(400f, 0f), 0f, 2f, 10f, -1, false, 0f });
                Run(s, dt, dt, null, step);
            }
            Console.WriteLine("  bot maelstrom: up to {0} circling, {1} flung, grunt took {2:0}", caught, flung, grunt.MaxHp - grunt.Hp);
            Check(caught >= 3 && flung >= 3, "a Maelstrom bot catches shots and flings them back");
        }
    }
}
