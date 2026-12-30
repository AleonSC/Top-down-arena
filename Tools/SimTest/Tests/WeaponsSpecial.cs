using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Arena;

// Weapons with their own rules: Flamethrower, Revolver reload, Mender's Bow, Bear Totem, the bullet budget
// and homing, the Radiant Orb's Keep It Up, and the weapon-upgrade fixes.
static partial class Program
{
    // The Flamethrower: a held stream that hits the first enemy along it hardest, the rest for a third, and sets them
    // burning, which goes on after you stop (FlameStream.cs; the stream's own suite is flamestream).
    static void FlamethrowerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Solo", Role.Tank, 0, 0, Kit.Elementalist);
        var g = host.Game;
        g.Bot = false;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        Check(me.Weapon.Id == WeaponId.Flamethrower, "the Elementalist Tank's first weapon is the Flamethrower");
        g.Enemies.Clear(); g.Bullets.Clear();
        Func<float, Enemy> dummy = x => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, new V2(x, 450f), 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; };
        var near = dummy(300f); var behind = dummy(345f); var far = dummy(520f);
        Action<float, bool> run = (secs, fire) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                foreach (var e in new[] { near, behind, far }) { e.Pos = new V2(e == near ? 300f : e == behind ? 345f : 520f, 450f); e.FrozenT = 1f; }
                me.Pos = new V2(200f, 450f);
                host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = fire, AimAt = new V2(900f, 450f) }); g.Update(dt);
            }
        };
        run(1f, true);
        float n1 = near.MaxHp - near.Hp, b1 = behind.MaxHp - behind.Hp, f1 = far.MaxHp - far.Hp;
        bool burning = near.BurnT > 0f && behind.BurnT > 0f;
        run(0.6f, false);
        float h0 = near.Hp;
        run(1f, false);
        float afterwards = h0 - near.Hp;
        Console.WriteLine("  flamethrower: 1 s on two enemies in a row: {0:0} and {1:0} (one out of reach: {2:0}); burning {3}; {4:0.0} more in the next second from the fire",
            n1, b1, f1, burning, afterwards);
        Check(n1 > 70f && b1 > 15f && n1 > b1 * 2f && f1 == 0f, "the Flamethrower's stream hits the first enemy hardest, carries on through it for less, and doesn't reach far");
        Check(burning && Math.Abs(afterwards - Game.FlameBurn) < 1.5f, "what it hits keeps burning (" + Game.FlameBurn + " a second) after you stop");
        host.Leave("");
    }

    // Revolver, played by the joining player the way people shoot it: clicking. Clicks alternate between firing and pulling
    // the hammer back, so it shoots as fast as you click (up to the hammer's pull); holding does nothing more; every shot is dead on.
    static void RevolverReloadTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, false, "Host", Role.Tank, 0);
        var client = new Session();
        client.Join("127.0.0.1", port, "Friend", Role.Healer, 1);  // Revolver
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var hp = host.Game.Players[client.Game.MyId];
        host.Game.DevSetGod(hp.Id, true);  // a quiet range: no enemies to down you or eat your rounds
        Action Quiet = () => host.Game.Enemies.Clear();
        var cme = client.Game.Players[client.Game.MyId];
        bool sawPull = false, sawUncocked = false;
        // Click (Fire down for `down` frames) every `every` frames for `frames` frames; the rounds fired.
        Func<int, int, int, bool, List<Bullet>> Click = (frames, every, down, parry) =>
        {
            var seen = new HashSet<int>(host.Game.Bullets.Keys);
            var shots = new List<Bullet>();
            for (int f = 0; f < frames; f++)
            {
                bool fire = every <= 0 || f % every < down;
                Quiet(); foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == client ? new PlayerInput { AimAt = hp.Pos + new V2(400f, 0f), Fire = fire, Parry = parry } : new PlayerInput()); }
                Nap(1);
                foreach (var b in host.Game.Bullets.Values) if (b.Owner == hp.Id && seen.Add(b.Id)) shots.Add(b);
                sawPull |= cme.RevCockT > 0f;
                sawUncocked |= !cme.RevCocked;
            }
            return shots;
        };
        Action<float> Idle = secs => Click((int)(secs * 60), 1000000, 0, false);

        Idle(1f);
        var slow = Click(12 * 24, 24, 3, false);  // 12 deliberate clicks, 0.4 s apart
        float worst = 0f;
        foreach (var b in slow) worst = Math.Max(worst, Math.Abs(b.Vel.Angle));
        Console.WriteLine("  revolver: 12 clicks fired {0} rounds ({1:0} damage each), worst {2:0.000} rad off aim", slow.Count, slow.Count > 0 ? slow[0].Dmg : 0f, worst);
        Check(slow.Count == 6, "clicks alternate: fire, pull the hammer, fire... (12 clicks, 6 shots)");
        Check(slow.Count > 0 && slow.All(b => Math.Abs(b.Dmg - Defs.WeaponOf(WeaponId.Revolver).Damage) < 0.01f) && worst < 0.001f, "every shot is a hard, perfectly aimed round");
        Check(sawPull && sawUncocked, "the other screen sees the hammer go down and come back");

        Idle(0.5f);
        var held = Click(120, 0, 0, false);  // hold for 2 s
        Console.WriteLine("  revolver: holding Fire for 2 s fired {0}", held.Count);
        Check(held.Count <= 1, "holding Fire doesn't keep shooting: every shot is a click");

        Idle(0.5f);
        var five = Click(120, 12, 3, false);  // five clicks a second for 2 s
        var twenty = Click(120, 3, 2, false);  // twenty a second
        Console.WriteLine("  revolver: 5 clicks/s fired {0} in 2 s; 20 clicks/s fired {1}", five.Count, twenty.Count);
        Check(five.Count >= 4 && five.Count <= 6, "clicking faster shoots faster (5 clicks a second: about 2.5 shots a second)");
        Check(twenty.Count > five.Count && twenty.Count <= 10, "up to the hammer's pull (about 4 shots a second)");

        Idle(0.5f);
        var shielded = Click(60, 6, 3, true);
        Check(shielded.Count == 0, "no shots behind the parry");

        host.Game.GrantUpgrade(hp.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Multishot"));
        Idle(1f);
        var multi = Click(48, 24, 3, false);
        Console.WriteLine("  revolver + Multishot: a shot pierces {0}", multi.Count > 0 ? multi[0].Pierce : -1);
        Check(multi.Count == 1 && multi[0].Pierce >= 1, "with Multishot the shot goes through one more enemy");
        host.Leave(""); client.Leave("");
    }

    static void BowTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, false, "Host", Role.Tank, 0);
        var client = new Session();
        client.Join("127.0.0.1", port, "Friend", Role.Healer, 2);  // Mender's Bow
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var hp = host.Game.Players[client.Game.MyId];
        var cme = client.Game.Players[client.Game.MyId];
        host.Game.DevSetGod(hp.Id, true);
        bool sawDrawOnHost = false;
        Func<Func<int, bool>, int, V2, List<Bullet>> Play = (fireAt, frames, move) =>
        {
            var seen = new HashSet<int>(host.Game.Bullets.Keys);
            var shots = new List<Bullet>();
            for (int f = 0; f < frames; f++)
            {
                host.Game.Enemies.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == client ? new PlayerInput { AimAt = cme.Pos + new V2(400f, 0f), Fire = fireAt(f), Move = move } : new PlayerInput()); }
                Nap(1);
                sawDrawOnHost |= hp.DrawT > 0.3f;
                foreach (var b in host.Game.Bullets.Values) if (b.Owner == hp.Id && seen.Add(b.Id)) shots.Add(b);
            }
            return shots;
        };
        Func<int, List<Bullet>> Draw = holdFrames => Play(f => f < holdFrames, holdFrames + 40, V2.Zero);
        Draw(0);
        var tap = Draw(2);
        var half = Draw(30);       // 0.5 s
        // The Focus bar: let go with the marker in the gold zone for a Focus shot, anywhere else for a plain full one.
        var cg = client.Game;
        Func<bool, List<Bullet>> Timed = inZone =>
        {
            bool let = false;
            return Play(f =>
            {
                if (!let && cg.BowFocusBar(cme, cme.DrawT) && cme.DrawT > cg.BowFull(cme) + 0.25f
                    && (inZone ? cg.BowInZone(cme, cme.DrawT) : Math.Abs(Game.BowMarker(cme.DrawT - cg.BowFull(cme)) - (cg.BowZone + Game.BowFocusZone / 2f)) > 0.3f))
                    let = true;
                return !let && f < 200;
            }, 240, V2.Zero);
        };
        bool barSeen = false;
        var focus = Timed(true);
        var full = Timed(false);
        var watch = Play(f => { barSeen |= cg.BowFocusBar(cme, cme.DrawT); return f < 120; }, 160, V2.Zero);  // held 2 s: no auto-fire meanwhile
        Func<List<Bullet>, string> D = bs => bs.Count == 0 ? "none" : string.Join("/", bs.ConvertAll(b => b.Dmg.ToString("0.#") + " p" + b.Pierce + " heal " + (b.HealAlly * b.Dmg / 9f).ToString("0.#")));
        Console.WriteLine("  bow: tap {0}; 0.5 s {1}; focus {2}; missed {3}; held 2 s {4}", D(tap), D(half), D(focus), D(full), D(watch));
        Check(tap.Count == 1 && Math.Abs(tap[0].Dmg - 8f) < 0.01f && tap[0].Pierce == 0, "a quick tap looses a weak arrow (8 damage)");
        Check(half.Count == 1 && half[0].Dmg > 15f && half[0].Dmg < 30f, "a half draw hits for something in between");
        Check(focus.Count == 1 && focus[0].Kind == Defs.FocusArrow && Math.Abs(focus[0].Dmg - Game.BowFocusDmg) < 0.01f && focus[0].Pierce >= 99
            && Math.Abs(focus[0].HealAlly * focus[0].Dmg / 9f - Game.BowFocusHeal) < 0.1f && focus[0].Vel.Length > 1100f,
            "let go in the Focus bar's zone: a Focus arrow (90 damage, through everything, heals an ally 30, fast)");
        Check(full.Count == 1 && full[0].Kind == Defs.ArrowShot && Math.Abs(full[0].Dmg - 40f) < 0.01f && full[0].Pierce == 2 && full[0].Vel.Length > 900f,
            "let go outside the zone: a plain full shot (40 damage, fast, pierces 2)");
        Check(full[0].Radius == 8f && focus[0].Radius == 12f, "a full arrow hits 8 px round, a Focus arrow 12 px (the size they are drawn)");
        Check(barSeen && watch.Count == 1, "holding at full draw keeps the bar up and never fires by itself");
        Check(Game.BowMarker(0f) == 0f && Math.Abs(Game.BowMarker(Game.BowFocusPeriod / 2f) - 1f) < 1e-4f && Math.Abs(Game.BowMarker(Game.BowFocusPeriod * 0.75f) - 0.5f) < 1e-4f,
            "the marker sweeps bottom to top and back every 1.3 s");
        Check(Math.Abs(cg.BowZone - (1f - Game.BowFocusZone)) < 1e-4f && !cg.BowInZone(cme, cg.BowFull(cme) + 0.01f) && cg.BowInZone(cme, cg.BowFull(cme) + Game.BowFocusPeriod / 2f),
            "the gold zone is always the far end of the meter: not as the marker sets out, yes at the turn");
        Check(sawDrawOnHost, "the host sees the joining player's draw (for the draw ring)");

        // Drawing slows you to 85% (each measured at full speed: walking takes Game.WalkStartTime to get there).
        Play(f => false, 8, new V2(1f, 0f));
        V2 a0 = cme.Pos; Play(f => false, 30, new V2(1f, 0f)); float walk = cme.Pos.DistanceTo(a0);
        Play(f => true, 8, new V2(-1f, 0f));
        V2 b0 = cme.Pos; Play(f => true, 30, new V2(-1f, 0f)); float drawWalk = cme.Pos.DistanceTo(b0);
        Play(f => false, 30, V2.Zero);
        Console.WriteLine("  bow: walked {0:0} px in 0.5 s, {1:0} px while drawing", walk, drawWalk);
        Check(drawWalk / walk > 0.8f && drawWalk / walk < 0.9f, "drawing slows you to 85% speed");

        // Spamming taps is capped (a 0.25 s recovery between shots), and weaker than drawing.
        var spam = Play(f => f % 6 < 2, 90, V2.Zero);
        Console.WriteLine("  bow: clicking 10x a second for 1.5 s loosed {0} arrows", spam.Count);
        Check(spam.Count >= 3 && spam.Count <= 6, "tap spam is limited by the recovery between shots");

        // Extra projectiles nock more arrows, but only on a full draw.
        host.Game.GrantUpgrade(hp.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Multishot"));
        host.Game.GrantUpgrade(hp.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Multishot"));
        Play(f => false, 40, V2.Zero);
        var multiTap = Draw(2);
        var multiFull = Draw(80);
        Console.WriteLine("  bow +2: tap {0} arrow(s); full draw {1} arrows ({2})", multiTap.Count, multiFull.Count, D(multiFull));
        Check(multiTap.Count == 1 && multiFull.Count == 3 && Math.Abs(multiFull[1].Dmg - 20f) < 0.01f, "with +2 extra projectiles a full draw looses 3 arrows (the extras at half damage); taps stay single");

        // A Focus arrow's wind shoves what's near its path (heavies half as far, bosses not at all).
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var g = host.Game;
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 home = cme.Pos;
        Func<EnemyType, V2, Enemy> Dummy = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Action<int, bool> Step = (frames, alt) =>
        {
            for (int f = 0; f < frames; f++)
            {
                queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == client ? new PlayerInput { AimAt = home + new V2(400f, 0f), WeaponAction = alt && f < 3 } : new PlayerInput()); }
                Nap(1);
            }
        };
        hp.Stats.DmgMult = 1f;
        g.Enemies.Clear(); g.Bullets.Clear();
        Step(10, false);
        home = hp.Pos;
        var onLine = Dummy(EnemyType.Grunt, home + new V2(200f, 0f));
        var near = Dummy(EnemyType.Grunt, home + new V2(300f, 40f));
        var far = Dummy(EnemyType.Grunt, home + new V2(300f, 120f));
        var heavyType = FirstEnemy(d => d.Heavy && !d.IsBoss && !d.Mini && d.Speed > 0f);
        var heavy = Dummy(heavyType, home + new V2(400f, -40f));
        V2[] was = { onLine.Pos, near.Pos, far.Pos, heavy.Pos };
        typeof(Game).GetMethod("FocusArrow", flags).Invoke(g, new object[] { hp, home + new V2(hp.Def.BodyR, 0f), 0f, 1f });
        Step(45, false);
        float[] moved = { onLine.Pos.DistanceTo(was[0]), near.Pos.DistanceTo(was[1]), far.Pos.DistanceTo(was[2]), heavy.Pos.DistanceTo(was[3]) };
        Console.WriteLine("  focus wind: on the line {0:0} px (hit {1:0}), 40 px off {2:0} px, 120 px off {3:0} px, heavy {4:0} px", moved[0], onLine.MaxHp - onLine.Hp, moved[1], moved[2], moved[3]);
        Check(onLine.Hp < onLine.MaxHp && near.Hp == near.MaxHp, "the Focus arrow hits what's on its line, its wind reaches wider");
        Check(moved[0] > 50f && moved[1] > 50f && far.Pos.DistanceTo(was[2]) < 1f && near.Pos.Y > was[1].Y && near.Pos.X > was[1].X,
            "its wind shoves enemies near its path on and away to their side, not ones farther off");
        Check(moved[3] > 20f && moved[3] < moved[1] * 0.7f, "a heavy is shoved about half as far");

        // Scatter: the client's Alt looses five arrows in a fan, each stopping in the first enemy; then it cools down.
        g.Enemies.Clear(); g.Bullets.Clear();
        Step(10, false);
        var front = Dummy(EnemyType.Grunt, home + new V2(150f, 0f));
        var behindIt = Dummy(EnemyType.Grunt, home + new V2(260f, 0f));
        var seenIds = new HashSet<int>();
        Func<int> NewScatter = () => { int n = 0; foreach (var b in g.Bullets.Values) if (b.Kind == Defs.ScatterArrow && b.Owner == hp.Id && seenIds.Add(b.Id)) n++; return n; };
        int volley = 0;
        for (int f = 0; f < 20; f++) { Step(1, f < 3); volley += NewScatter(); }
        Step(30, false);
        Console.WriteLine("  scatter: {0} arrows; front took {1:0}, the one behind it {2:0}", volley, front.MaxHp - front.Hp, behindIt.MaxHp - behindIt.Hp);
        Check(volley == Game.ScatterArrows, "Alt looses a Scatter of five arrows");
        Check(Math.Abs(front.MaxHp - front.Hp - Game.ScatterDmg) < 0.5f && behindIt.Hp == behindIt.MaxHp, "the middle arrow stops in the first enemy it meets (12 damage)");
        int again = 0;
        for (int f = 0; f < 20; f++) { Step(1, f < 3); again += NewScatter(); }
        Check(again == 0 && cg.ScatterCooldown > 0f, "pressed again too soon: nothing, and the cooldown shows");
        Step((int)(Game.ScatterCd / dt), false);
        int third = 0;
        for (int f = 0; f < 20; f++) { Step(1, f < 3); third += NewScatter(); }
        Check(third == Game.ScatterArrows, "after 3 s it looses again");
        host.Leave(""); client.Leave("");
    }

    // Bear Totem (the summoner Tank's weapon): heavy claws that make enemies bleed, and the Bear in the big moves.
    static void BearTotemTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 2, 0, Kit.Summoner);
        var client = JoinAs(port, false, "Dps", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Name == "Bear Totem" && me.Weapon.Melee && Math.Abs(g.WeaponRange(me) - Game.MeleeReach(me, Defs.WeaponOf(WeaponId.BearTotem).Reach)) < 0.01f,
            "Bear Totem is a melee weapon with " + (int)g.WeaponRange(me) + " px of reach");

        var keep = new HashSet<Enemy>();
        Func<V2, Enemy> Dummy = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; keep.Add(e); return e; };
        var front = Dummy(new V2(760f, 450f));
        var behind = Dummy(new V2(640f, 450f));
        int claws = 0, sides = 0;
        var seenFx = new HashSet<Effect>();
        Action<float, bool> Play = (secs, fire) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                me.Pos = new V2(700f, 450f);
                host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = fire, AimAt = new V2(900f, 450f) }); g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = new V2(800, 450) }); client.Game.Update(dt);
                foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
                foreach (var e in keep) { e.FrozenT = 1f; }
                front.Pos = new V2(760f, 450f); behind.Pos = new V2(640f, 450f);
                foreach (var m in g.Minions.Values) m.Pos = new V2(200f, 800f);  // keep the Bear out of it
                foreach (var fx in g.Effects) if (fx.Kind == FxKind.Claw && seenFx.Add(fx)) { claws++; sides += fx.Radius > 0f ? 1 : -1; }
            }
        };
        Play(0.3f, false);
        float hp0 = front.Hp, behind0 = behind.Hp;
        Play(1f / 60f, true);   // one attack
        Play(0.12f, false);
        float afterFirst = hp0 - front.Hp;
        Play(0.15f, false);
        float afterBoth = hp0 - front.Hp;
        Console.WriteLine("  bear totem: first swat {0:0.0}, after {1:0.0}, claw effects {2}, bleed {3:0.0}/s for {4:0.0} s", afterFirst, afterBoth, claws, front.BleedDps, front.BleedT);
        Check(claws == 1 && sides == -1 && afterFirst > 5f && Math.Abs(afterBoth - afterFirst) < 2f, "one press is one Swat: the right paw rakes across");
        Check(behind.Hp == behind0, "the claws only hit in front of you");
        Check(front.BleedT > 2.5f && front.BleedDps > 0f, "a claw hit makes the enemy bleed");
        Play(0.2f, false);
        Check(client.Game.Enemies.ContainsKey(front.Id) && client.Game.Enemies[front.Id].Bleeding, "other players see the bleeding");
        Check(front.BleedHits == 1 && client.Game.Enemies[front.Id].BleedHits == 1, "each claw hit is a stack, and other players see how many (" + front.BleedHits + " here, " + client.Game.Enemies[front.Id].BleedHits + " there)");
        float hp1 = front.Hp;
        Play(1f, false);
        float bled = hp1 - front.Hp;
        Play(3f, false);
        float hp2 = front.Hp;
        Play(1f, false);
        Check(bled > 1f && front.Hp == hp2 && front.BleedT <= 0f && !client.Game.Enemies[front.Id].Bleeding, "bleeding hurts over time (" + bled.ToString("0.0") + " in a second), then stops after 3 s");
        Check(front.BleedHits == 0 && client.Game.Enemies[front.Id].BleedHits == 0, "the stacks clear when the bleeding stops");
        // Fire: hold it from a fresh chain and watch the steps and their claws.
        int stepsSeen = 0, pairs = 0;
        claws = 0; sides = 0;
        for (int f = 0; f < 80; f++)
        {
            int before = claws, sideBefore = sides;
            Play(1f / 60f, true);
            stepsSeen |= 1 << Game.BearStepOf(me.Combo);
            if (claws - before == 2 && sides == sideBefore)
                pairs++;  // the Maul: both paws at once, from either side
        }
        Console.WriteLine("  bear chain: claw effects {0} in 1.33 s, steps seen {1}, mauls {2}", claws, Convert.ToString(stepsSeen, 2), pairs);
        Check(stepsSeen == 0b1110 && pairs == 1 && claws >= 4 && claws <= 5, "held Fire plays Swat, Swat, Maul (both paws come down at once)");
        Play(4f, true);
        float perHit = 14f * me.Stats.DmgMult * 0.3f, maulBleed = 34f * me.Stats.DmgMult * 0.3f;
        Check(front.BleedDps > perHit * 3f && front.BleedDps <= maulBleed * 5f + 0.01f, "bleed stacks with each hit, up to five hits' worth (" + front.BleedDps.ToString("0.0") + "/s)");
        Check(front.BleedHits >= 3 && front.BleedHits <= 5 && client.Game.Enemies[front.Id].BleedHits == front.BleedHits, "the stack count tops out at five and is the same on every screen (" + front.BleedHits + ")");
        Play(1.5f, false);  // the chain starts over

        // A Maul: pops light enemies up, once for its full blow; the Bear comes to your side and widens it, without hitting anything twice.
        var fireClaws = typeof(Game).GetMethod("FireBearClaws", flags);
        var bearOf = typeof(Game).GetMethod("BearOf", flags);
        Func<EnemyType, V2, V2, bool, float[]> maul = (type, at, bearAt, wide) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; keep.Add(e);
            var bear = (Minion)bearOf.Invoke(g, new object[] { me });
            me.Pos = new V2(700f, 450f); bear.Pos = bearAt;
            me.Combo = 2; me.ComboT = 1f;
            float hp = e.Hp, up = 0f, near = 1e9f;
            fireClaws.Invoke(g, new object[] { me, 0f, 1f, 0 });
            for (int f = 0; f < 26; f++)
            {
                me.Pos = new V2(700f, 450f); e.Pos = at; e.FrozenT = 1f; bear.Cd = 9f;
                front.Pos = new V2(760f, 450f); behind.Pos = new V2(200f, 100f);
                host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) }); g.Update(dt);
                foreach (var o in g.Enemies.Values) if (!keep.Contains(o)) o.Hp = 0f;
                up = Math.Max(up, e.AirT); near = Math.Min(near, bear.Pos.DistanceTo(me.Pos));
            }
            float took = hp - e.Hp;
            keep.Remove(e); e.Hp = 0f;
            Play(2f, false);
            return new[] { took, up, near };
        };
        float blow = 34f * me.Stats.DmgMult, tick = blow * 0.3f;  // (the bleed adds a little by the time it's read)
        var beside = new V2(690f, 390f); var away = new V2(1200f, 800f);
        var light = maul(EnemyType.Grunt, new V2(770f, 440f), beside, false);
        var heavy = maul(EnemyType.Gatekeeper, new V2(780f, 470f), beside, false);
        var outWith = maul(EnemyType.Grunt, new V2(755f, 340f), beside, true);
        var outAlone = maul(EnemyType.Grunt, new V2(755f, 340f), away, true);
        Console.WriteLine("  maul: a grunt takes {0:0.0} and is up {1:0.00} s, the Gatekeeper {2:0.0} and {3:0.00}; off to the Bear's side {4:0.0} with it, {5:0.0} without", light[0], light[1], heavy[0], heavy[1], outWith[0], outAlone[0]);
        Check(light[0] > blow * 0.95f && light[0] < blow + tick, "the Maul hits once for its full blow, with the Bear in it too");
        Check(light[1] > 0.4f && heavy[1] == 0f && heavy[0] > 20f, "it pops a light enemy up in the air; a heavy one stays down");
        Check(outWith[0] > 20f && outAlone[0] == 0f, "the Bear beside you slams too, so the Maul reaches farther to its side; one that's too far off doesn't come");

        // Bear Rush (Alt): tramples as you charge, the guard while it runs, the uppercut, and the cooldown.
        var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
        float fhp = front.Hp;
        claws = 0; sides = 0;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BearRush, new V2(900f, 450f) });
        Check(me.BearRushT > 0f && me.BearRushWait > 6f && Game.BearRushCut(me) > 0.25f && Game.BearStepOf(me.Combo) == Game.BearRushStep, "a Bear Rush starts: you take less damage while it runs, and every screen can see it");
        Play(1.2f, false);
        float ran = fhp - front.Hp;
        Console.WriteLine("  bear rush: claw effects {0}, damage {1:0}", claws, ran);
        Check(claws == Game.BearRushHits + 2 && ran > (Game.BearRushHits * Game.BearRushDmg + Game.BearRushFinDmg) * 0.9f, "six tramples, then the double uppercut (hit once)");
        Check(me.BearRushT <= 0f && Game.BearRushCut(me) == 0f, "the guard ends with it");
        claws = 0;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.BearRush, new V2(900f, 450f) });
        Play(1f, false);
        Check(claws == 0, "a Bear Rush waits for its cooldown");

        // For real, with the key: you cover the ground, the Bear keeps level and a light enemy is driven along and thrown up.
        Play(7f, false);
        foreach (var m in g.Minions.Values) m.Pos = new V2(400f, 400f);
        me.Pos = new V2(400f, 450f); front.Pos = behind.Pos = new V2(200f, 100f);
        var ball = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(480f, 450f), 0f, 0, false });
        ball.Hp = ball.MaxHp = 1e6f; ball.SpawnT = 0f; keep.Add(ball);
        float air = 0f, apart = 0f;
        for (int f = 0; f < 60; f++)
        {
            host.Poll(); g.FixedStep(dt, new PlayerInput { WeaponAction = f == 0, AimAt = me.Pos + new V2(200f, 0f) }); g.Update(dt);
            ball.FrozenT = 0.2f; air = Math.Max(air, ball.AirT);
            foreach (var o in g.Enemies.Values) if (!keep.Contains(o)) o.Hp = 0f;
            if (f > 12 && f < 38) apart = Math.Max(apart, ((Minion)bearOf.Invoke(g, new object[] { me })).Pos.DistanceTo(me.Pos));
        }
        Console.WriteLine("  bear rush run: you went {0:0} px, the Bear never over {1:0} px off, a grunt driven {2:0} px and up {3:0.00} s", me.Pos.X - 400f, apart, ball.Pos.X - 480f, air);
        Check(Math.Abs(me.Pos.X - 400f - Game.BearRushDist) < 25f && apart < 80f, "the charge carries you 260 px with the Bear at your side");
        Check(ball.Pos.X - 480f > 150f && air > 0.5f, "a light enemy is driven along in front of you, then thrown up");
        host.Leave(""); client.Leave("");
    }

    // The bullet budget caps enemy bullets on screen; Homing Rounds only fix near misses and cost damage.
    static void BudgetHomingTest(float dt)
    {
        var s = StartScripted(dt, 21, 6);
        s[0].Game.DevSetGod(1, true); s[0].Game.DevSetGod(2, true);
        Run(s, dt, 8, () => s[0].Game.State == MatchState.Fighting);
        int max = 0, budget = s[0].Game.ShotBudget;
        Run(s, dt, 20, () => s[0].Game.State != MatchState.Fighting, () =>
        {
            if (!s[0].Game.Enemies.Values.Any(e => e.Def.IsBoss))
                max = Math.Max(max, s[0].Game.Bullets.Values.Count(b => Defs.IsEnemyShot(b.Kind)));
        });
        Console.WriteLine("  wave 21: at most {0} enemy bullets on screen (budget {1}; it used to reach 800+)", max, budget);
        // (A volley is let through while the screen is under the budget, so it can run a little over it.)
        Check(budget > 70 && max <= budget * 1.5f, "enemy bullets stay near the bullet budget");
        // A room full of shooters: they fill the budget and stop there.
        var crowd = s[0].Game;
        var add = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int i = 0; i < 40; i++)
            add.Invoke(crowd, new object[] { EnemyType.SquallGunner, new V2(200f + 130f * (i % 10), 150f + 180f * (i / 10)), 0f, 0, false });
        s[0].Game.Bot = s[1].Game.Bot = false;
        max = 0;
        Run(s, dt, 12, null, () => max = Math.Max(max, crowd.Bullets.Values.Count(b => Defs.IsEnemyShot(b.Kind))));
        Console.WriteLine("  40 gunners: at most {0} bullets (budget {1})", max, budget);
        Check(max >= budget * 0.6f && max <= budget * 1.5f, "a room full of shooters stops at the budget");
        // Bursts and trails ask it too: 30 Embers want 225 sparks, 20 Volatile deaths and 20 Mortar bombs 380 shots.
        Action clear = () => { crowd.Enemies.Clear(); crowd.Bullets.Clear(); };
        var hold = new Action(() => { foreach (var e in crowd.Enemies.Values) { e.FireT = 99f; e.Hp = e.MaxHp; } });
        clear();
        for (int i = 0; i < 30; i++)
            add.Invoke(crowd, new object[] { EnemyType.Ember, new V2(300f + 100f * (i % 10), 200f + 250f * (i / 10)), 0f, 0, false });
        max = 0;
        Run(s, dt, 4, null, () => { hold(); max = Math.Max(max, crowd.Bullets.Values.Count(b => b.Kind == Defs.EmberSpark)); });
        Console.WriteLine("  30 Embers: at most {0} sparks (budget {1})", max, budget);
        Check(max >= budget * 0.6f && max <= budget, "a pack of Embers' trails stop at the budget");

        clear();
        var killed = typeof(Game).GetMethod("VarietyKilled", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var make = typeof(Game).GetMethod("SpawnBullet", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int i = 0; i < 20; i++)
        {
            var e = (Enemy)add.Invoke(crowd, new object[] { EnemyType.Grunt, new V2(300f + 60f * i, 300f), 0f, 0, false });
            e.Elite = true; e.Traits = (byte)EliteTrait.Volatile;
            killed.Invoke(crowd, new object[] { e });
            var bomb = (Bullet)make.Invoke(crowd, new object[] { Defs.MineShot, new V2(300f + 60f * i, 800f), V2.Zero, 0f, 0.8f, 1f, 0, false, 0f });
            bomb.Burst = 7;
        }
        crowd.Enemies.Clear();
        add.Invoke(crowd, new object[] { EnemyType.Grunt, new V2(1500f, 950f), 0f, 0, false });  // (or the wave would be over, and the bursts dropped)
        max = 0;
        Run(s, dt, 2, null, () =>
        {
            hold();
            max = Math.Max(max, crowd.Bullets.Values.Count(b => b.Kind == Defs.SmallShot && b.ShooterId == 0));
        });
        // Under the budget they're whole; past it each still throws a quarter (3 of 12, 2 of 7).
        Console.WriteLine("  20 Volatile bursts then 20 Mortar bombs: at most {0} shots of 380 (budget {1})", max, budget);
        Check(max >= budget && max <= budget + 20 * 3 + 20 * 2, "bursts shrink to a quarter once the screen is full");
        s[0].Leave(""); s[1].Leave("");

        s = StartScripted(dt, 3, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 6, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        Run(s, dt, 0.2f);
        var dummy = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(800f, 300f), 0f, 0, false });
        dummy.Hp = dummy.MaxHp = 1e6f;
        for (int k = 0; k < 3; k++) g.GrantUpgrade(2, Array.FindIndex(Upgrades.All, u => u.Name == "Homing Rounds"));
        Run(s, dt, 0.2f, null, () => { dummy.FrozenT = 1f; });
        // (3 stacks: 15% less damage.) A near miss (aimed 15 degrees off, 200 px away) bends in; a shot fired sideways doesn't hunt it down.
        var near = (Bullet)shoot.Invoke(g, new object[] { Defs.DpsShot, new V2(800f, 500f), V2.FromAngle(-MathX.Pi / 2f + 0.26f) * 600f, 0f, 1.5f, 10f, 2, false, 0f });
        var wide = (Bullet)shoot.Invoke(g, new object[] { Defs.DpsShot, new V2(800f, 500f), V2.FromAngle(0f) * 600f, 0f, 1.5f, 10f, 2, false, 0f });
        float wideAngle0 = wide.Vel.Angle, hpBefore = dummy.Hp;
        Run(s, dt, 0.6f, null, () => { dummy.FrozenT = 1f; });
        bool nearHit = dummy.Hp < hpBefore;
        float wideTurn = Math.Abs(wide.Vel.Angle - wideAngle0);
        Console.WriteLine("  homing x3: near miss hit {0}, sideways shot turned {1:0.00} rad, shot damage {2:0.0} of 10", nearHit, wideTurn, near.Dmg);
        Check(nearHit && wideTurn < 0.05f, "Homing Rounds fix near misses but don't hunt enemies off to the side");
        Check(Math.Abs(near.Dmg - 8.5f) < 0.01f, "Homing Rounds cost 5% damage per stack");

        // On area weapons Homing Rounds grow the area instead: a Flak Cannon's blast is 75% wider at 3 stacks and
        // doesn't bend; an Implosion's blast reaches an enemy past its usual 140 px; the card says so.
        var hp = g.Players[2];
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        hp.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.FlakCannon);
        g.Bullets.Clear();
        volley.Invoke(g, new object[] { hp, 0f, 0 });
        var ball = g.Bullets.Values.First(b => b.Owner == 2);
        Console.WriteLine("  homing x3 on a Flak Cannon: blast {0:0} px ({1:0} normally), turn {2:0}, damage {3:0.0}", ball.Splash, Game.FlakBurst, ball.Homing, ball.Dmg / hp.Stats.DmgMult);
        Check(Math.Abs(ball.Splash - Game.FlakBurst * 1.75f) < 0.01f && ball.Homing == 0f && Math.Abs(ball.Dmg / hp.Stats.DmgMult - hp.Weapon.Damage * 0.85f) < 0.05f,
            "on area weapons Homing Rounds widen the blast (25% a stack) instead of bending shots, for the same damage cost");
        // Cone weapons condense instead: Leech Tendrils, Chain Light and the Repulsion Cannon are 15% narrower and 10%
        // stronger a stack, so 3 stacks give 55% of the width and 130% of the damage. Tendrils: 70 -> 38.5 degrees, so
        // an enemy 30 degrees off your aim is grabbed normally but not with Homing.
        hp.Weapon = Defs.Weapon(Role.Tank, Kit.Hemomancer, 2);
        V2 at = hp.Pos + V2.FromAngle(30f * MathX.Pi / 180f) * 100f;
        Check(hp.Weapon.Name == "Leech Tendrils" && Math.Abs(Game.GraspArcFor(hp) - Game.GraspArc * 0.55f) < 0.001f
            && !Game.InGraspArc(hp.Pos, 0f, at, 5f, Game.GraspArcFor(hp)) && Game.InGraspArc(hp.Pos, 0f, at, 5f),
            "Leech Tendrils with Homing Rounds reach across a narrower arc (55% at 3 stacks)");
        {
            float crit0 = hp.Stats.CritChance; hp.Stats.CritChance = 0f;
            float homing = hp.Stats.Homing;
            V2 me0 = hp.Pos;
            Func<WeaponId, float, float> blast = (id, stacks) =>
            {
                hp.Weapon = Defs.Weapons.First(w => w.Id == id); hp.Stats.Homing = stacks;
                foreach (var e in g.Enemies.Values) e.Hp = 0f;
                g.Enemies.Clear();
                var t = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, me0 + new V2(150f, 0f), 0f, 0, false });
                t.SpawnT = 0f; t.Hp = t.MaxHp = 1e6f; hp.Pos = me0;
                volley.Invoke(g, new object[] { hp, 0f, 0 });
                return t.MaxHp - t.Hp;
            };
            float cl0 = blast(WeaponId.ChainLight, 0f), cl3 = blast(WeaponId.ChainLight, homing);
            float half3 = Game.LightConeHalfFor(hp, 1);
            float rp0 = blast(WeaponId.RepulsionCannon, 0f), rp3 = blast(WeaponId.RepulsionCannon, homing);
            hp.Stats.Homing = homing; hp.Stats.CritChance = crit0;
            string card = Upgrades.DescFor(Upgrades.All[Array.FindIndex(Upgrades.All, u => u.Name == "Homing Rounds")], Defs.Weapons.First(w => w.Id == WeaponId.ChainLight));
            Console.WriteLine("  homing x3, condensed cones: chain light {0:0.0} -> {1:0.0} ({2:0} degrees across), repulsion {3:0.0} -> {4:0.0}; card: {5}",
                cl0, cl3, 2f * half3 * 180f / MathX.Pi, rp0, rp3, card);
            Check(cl0 > 0f && Math.Abs(cl3 / cl0 - 1.3f) < 0.01f && Math.Abs(half3 - Game.LightConeHalf * 0.55f) < 0.001f && card.StartsWith("Chain Light: the cone of light 15% narrower"),
                "Chain Light with Homing Rounds is a narrower cone that hits 30% harder at 3 stacks, and the card says so");
            Check(rp0 > 0f && Math.Abs(rp3 / rp0 - 1.3f) < 0.01f, "the Repulsion Cannon with Homing Rounds is a narrower blast that hits 30% harder at 3 stacks");
        }
        hp.Weapon = Defs.Weapon(Role.Dps, Kit.Hemomancer, 1);
        var core = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(500f, 600f), 0f, 0, false });
        var far = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(500f + Game.ImplodeAreaR + 90f, 600f), 0f, 0, false });  // (past the blast's 140 px and the pull)
        core.SpawnT = far.SpawnT = 0f; core.Hp = core.MaxHp = far.Hp = far.MaxHp = 1e6f;
        hp.ClTarget = core.Id; hp.ClStage = 4; hp.AimAt = core.Pos;  // the 5th click, then the blast
        typeof(Game).GetMethod("FireImplosion", flags).Invoke(g, new object[] { hp, 1f, 0 });
        typeof(Game).GetMethod("TickImplosion", flags).Invoke(g, new object[] { Game.ImplodeFall + 0.05f });
        Check(far.Hp < far.MaxHp && Upgrades.DescFor(Upgrades.All[Array.FindIndex(Upgrades.All, u => u.Name == "Homing Rounds")], hp.Weapon).StartsWith("Implosion: the implosion"),
            "an Implosion with Homing Rounds blasts enemies past its usual 140 px, and the card says what Homing does for it");
        s[0].Leave(""); s[1].Leave("");
    }

    // Radiant Orb: Keep It Up. Serve and backhand each off two enemies and back through a hurt ally, then the spike at the cursor; presses are kept
    // while the ball is out, it starts over when left alone, a parry drops a swing, and your friend is sent every leg.
    static void RadiantOrbTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Elementalist, 0);
        var me = r.Me;
        var g = r.G;
        var friend = g.Players[2];
        Check(me.Weapon.Id == WeaponId.RadiantOrb, "the Elementalist Healer's first weapon is the Radiant Orb");
        V2 from = r.MePos;
        V2 aim = from + new V2(220f, 0f);
        var a = AltDummy(r, aim); var b = AltDummy(r, aim + new V2(60f, 110f)); var c = AltDummy(r, aim + new V2(0f, -300f));
        r.FriendPos = from + new V2(120f, 110f);
        AltPlay(r, 1.2f, false, aim);
        Func<Enemy, float> lost = e => e.MaxHp - e.Hp;
        Action heal = () => { a.Hp = a.MaxHp; b.Hp = b.MaxHp; c.Hp = c.MaxHp; friend.Hp = friend.MaxHp * 0.3f; };
        float unit = me.Weapon.Damage * me.Stats.DmgMult;
        Func<float, float, bool> about = (x, want) => x > want * 0.95f && x < want * 1.35f;

        // one press: the serve, and nothing after it
        heal();
        float f0 = friend.Hp;
        AltPlay(r, dt0, true, aim);
        AltPlay(r, 0.1f, false, aim);
        Check(ClientSees(r, FxKind.OrbSwing) && !me.RadiantOn, "a press starts the serve, and your friend sees the swing");
        AltPlay(r, 0.12f, false, aim);
        Check(me.RadiantOn && ClientSees(r, FxKind.OrbFlight), "the hand meets the ball and it's off, sent to your friend");
        AltPlay(r, 0.9f, false, aim);
        Console.WriteLine("  serve: {0:0.0} and {1:0.0} on two enemies, {2:0.0} on one far off; the friend healed {3:0.0}", lost(a), lost(b), lost(c), friend.Hp - f0);
        Check(about(lost(a), unit) && about(lost(b), unit) && lost(c) == 0f, "the serve hits the enemy at your cursor for 14 and bounces to one near it");
        Check(friend.Hp - f0 >= 11f && friend.Hp - f0 < 25f, "and comes back through a hurt ally for 12");
        Check(!me.RadiantOn, "and home to your hand; one press is one hit");

        // three quick presses: kept while the ball is out, and the chain goes on: backhand, spike
        heal(); f0 = friend.Hp;
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.3f, false, aim);  // the backhand's away
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.45f, false, aim);
        Console.WriteLine("  backhand: {0:0.0} and {1:0.0}", lost(a), lost(b));
        Check(about(lost(a), unit * 20f / 14f) && about(lost(b), unit * 20f / 14f), "the next press within a second is the backhand, for 20 each");
        AltPlay(r, 0.6f, false, aim);
        float spikeA = lost(a) - unit * 20f / 14f;
        Console.WriteLine("  spike: {0:0.0} more at the cursor; the friend healed {1:0.0} in all", spikeA, friend.Hp - f0);
        Check(spikeA > unit * 40f / 14f * 0.95f && spikeA < unit * 40f / 14f * 1.6f, "a press while the ball is out is kept: the spike, 40 at your cursor");

        // the spike's reach, and its healing
        AltPlay(r, 1.5f, false, aim); heal();
        r.FriendPos = aim + new V2(-60f, 60f);
        bool sawSpike = false;
        float inside = 0f;
        for (int f = 0; f < 60 * 4 && !sawSpike; f++)
        {
            float h0 = friend.Hp;
            AltPlay(r, dt0, true, aim);
            if (g.Effects.Any(fx => fx.Kind == FxKind.OrbSpike && fx.T < 0.03f)) { sawSpike = true; inside = friend.Hp - h0; }
        }
        Check(sawSpike && inside >= 19f, "Fire held runs the whole chain, and the spike heals an ally in it for 20 (" + inside.ToString("0.0") + ")");
        r.FriendPos = from + new V2(120f, 110f);

        // left alone it starts over; a parry drops a swing before it lands
        AltPlay(r, 2.5f, false, aim); heal();
        AltPlay(r, dt0, true, aim); AltPlay(r, 1.2f, false, aim); AltPlay(r, 1.2f, false, aim);
        Check(me.Orb.Step == Game.OrbServe, "left alone for a second, the chain starts over");
        heal();
        AltPlay(r, dt0, true, aim); AltPlay(r, 0.05f, false, aim);
        typeof(Game).GetMethod("ResetOrbSwing", NonPub).Invoke(g, new object[] { me });
        AltPlay(r, 1f, false, aim);
        Check(lost(a) == 0f && !me.RadiantOn && me.Orb.Step == Game.OrbServe, "a parry drops the swing: nothing leaves your hand, and the chain keeps its place");

        // nobody there: out to the cursor, no farther than its reach, and home
        foreach (var e in r.Keep.ToList()) r.At[e] = new V2(from.X, from.Y + 420f);
        float most = 0f;
        for (int f = 0; f < 70; f++) { AltPlay(r, dt0, f == 0, from + new V2(2000f, 0f)); if (me.RadiantOn) most = Math.Max(most, me.RadiantPos.DistanceTo(from)); }
        Check(most > 200f && most <= g.RadiantReach(me) + 0.5f && !me.RadiantOn, "with nobody to hit it goes to your cursor, within its reach (" + most.ToString("0") + " px), and comes home");

        // held on one enemy: about what the other Healers' weapons do
        foreach (var e in r.Keep) r.At[e] = e == a ? aim : new V2(from.X, from.Y + 420f);
        AltPlay(r, 2f, false, aim); heal(); friend.Hp = friend.MaxHp;
        AltPlay(r, 10f, true, aim);
        Console.WriteLine("  held on one enemy: {0:0} damage a second", lost(a) / 10f);
        Check(lost(a) / 10f > 36f && lost(a) / 10f < 56f, "held on one enemy it does about 45 a second");

        // put away with the ball out: it's gone
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 1);
        AltPlay(r, 0.1f, false, aim);
        Check(!me.RadiantOn && me.Orb.Step == Game.OrbServe, "put away, the ball is gone");
        r.Host.Leave(""); r.Client.Leave("");
    }

    // Upgrade fixes: Velocity Rounds no longer carry a Flak Cannon shell past the cursor, and Incendiary
    // Rounds add up over every hit (about +25% a stack on a fast weapon and a slow one alike).
    static void UpgradeFixesTest(float dt)
    {
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var volley = typeof(Game).GetMethod("FireVolley", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var host = new Session { AutoStart = 1, StartWave = 3 };
        host.Host(nextPort++, "A", Role.Tank, 0);
        host.StartMatch();
        var g = host.Game;
        for (int i = 0; i < 300 && !g.Running; i++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); }
        var me = g.Players[1];
        g.DevSetGod(1, true);
        Func<string, int> U = n => Array.FindIndex(Upgrades.All, u => u.Name == n);
        Action<string, int> build = (up, n) => { me.Taken.Clear(); for (int k = 0; k < n; k++) me.Taken.Add(U(up)); g.GrantUpgrade(1, U("Vitality")); };
        V2 from = new V2(400f, 450f);
        Action clear = () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; for (int f = 0; f < 3; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); } g.Bullets.Clear(); g.Zones.Clear(); g.Minions.Clear(); };
        Func<V2, Enemy> dummy = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; return e; };

        // Velocity Rounds: where a Flak shell bursts, aimed 250 px away.
        var landed = new List<string>();
        bool allAtCursor = true;
        foreach (var id in new[] { WeaponId.FlakCannon })
            foreach (int stacks in new[] { 0, 3 })
            {
                clear();
                build("Velocity Rounds", stacks);
                me.Weapon = Defs.Weapons.First(w => w.Id == id);
                me.Pos = from;
                me.AimAt = from + new V2(250f, 0f);
                volley.Invoke(g, new object[] { me, 0f, 0 });
                var b = g.Bullets.Values.First(x => x.Owner == 1);
                V2 last = b.Pos + b.Vel * b.Life;  // where its flight ends (it bursts or lands there)
                float dist = last.DistanceTo(me.AimAt);
                landed.Add(string.Format("{0} x{1}: {2:0} px from the cursor", me.Weapon.Name, stacks, dist));
                allAtCursor &= dist < 30f;
            }
        Console.WriteLine("  " + string.Join("; ", landed));
        Check(allAtCursor, "Velocity Rounds don't carry Flak Cannon shells past the cursor");

        // Incendiary Rounds on a fast weapon (Burst SMG) and a slow one (Revolver, as a Healer would): 6 s on one enemy.
        // (Kept out of stuns: on some seeds a wave enemy stuns you, and a stunned Revolver doesn't fire.)
        var gain = new List<float>();
        foreach (var id in new[] { WeaponId.BurstSmg, WeaponId.Revolver })
        {
            var dealt = new float[2];
            for (int pass = 0; pass < 2; pass++)
            {
                clear();
                build("Incendiary Rounds", pass);
                me.Weapon = Defs.Weapons.First(w => w.Id == id);
                var e = dummy(from + new V2(200f, 0f));
                for (int f = 0; f < 60 * 6; f++) { e.Pos = from + new V2(200f, 0f); e.FrozenT = 1f; me.Pos = from; me.StunT = 0f; host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = id != WeaponId.Revolver || f % 12 < 6, AimAt = e.Pos }); }
                for (int f = 0; f < 60 * 4; f++) { e.Pos = from + new V2(200f, 0f); e.FrozenT = 1f; me.Pos = from; host.Poll(); g.FixedStep(dt, new PlayerInput()); }  // let it burn out
                dealt[pass] = e.MaxHp - e.Hp;
            }
            gain.Add(dealt[1] / dealt[0] - 1f);
        }
        Console.WriteLine("  incendiary (1 stack): Burst SMG {0:+0}%, Revolver {1:+0}%", gain[0] * 100f, gain[1] * 100f);
        Check(gain.All(x => x > 0.35f && x < 0.45f), "Incendiary Rounds add 40% of every hit as burn, on fast and slow weapons alike");

        // Hits that aren't bullets (a cone, a blast) carry weapon mods too: Explosive Rounds used to be
        // dropped for them (their splashes were cleared before they were spent), and some never applied mods at all.
        var res = new List<string>();
        bool modsRide = true;
        foreach (var id in new[] { WeaponId.ChainLight, WeaponId.RepulsionCannon })
        {
            var dealt = new float[2];
            bool burned = false;
            for (int pass = 0; pass < 2; pass++)
            {
                clear();
                me.Taken.Clear();
                if (pass == 1) { me.Taken.Add(U("Explosive Rounds")); me.Taken.Add(U("Incendiary Rounds")); }
                g.GrantUpgrade(1, U("Vitality"));
                me.Weapon = Defs.Weapons.First(w => w.Id == id);
                V2 at = from + new V2(150f, 0f), side = at + new V2(10f, 28f);
                var a1 = dummy(at); var a2 = dummy(side);
                for (int f = 0; f < 60 * 6; f++)
                {
                    a1.Pos = at; a2.Pos = side; a1.FrozenT = a2.FrozenT = 1f; me.Pos = from;
                    host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = at });
                    burned |= pass == 1 && (a1.PoolT > 0f || a2.PoolT > 0f);
                }
                dealt[pass] = (a1.MaxHp - a1.Hp) + (a2.MaxHp - a2.Hp);
            }
            res.Add(string.Format("{0} {1:+0}%{2}", Defs.WeaponOf(id).Name, (dealt[1] / Math.Max(1f, dealt[0]) - 1f) * 100f, burned ? " burning" : " NOT burning"));
            modsRide &= burned && dealt[1] > dealt[0] * 1.03f;  // the Repulsion Cannon shoves enemies out of its own explosions, so it gains least
        }
        Console.WriteLine("  Explosive + Incendiary Rounds on non-bullet weapons: " + string.Join(", ", res));
        Check(modsRide, "weapon mods (Explosive, Incendiary) apply to Chain Light and Repulsion Cannon hits");

        // Ricochet on a weapon whose hits can't bounce (Chain Light's cone): a bounce bolt carries on to an enemy outside it.
        var outside = new float[2];
        for (int pass = 0; pass < 2; pass++)
        {
            clear();
            me.Taken.Clear();
            if (pass == 1) me.Taken.Add(U("Ricochet"));
            g.GrantUpgrade(1, U("Vitality"));
            me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.ChainLight);
            V2 at = from + new V2(150f, 0f), beside = at + new V2(0f, 200f);  // well outside the cone, within a bounce of the first
            var a1 = dummy(at); var a2 = dummy(beside);
            for (int f = 0; f < 60 * 3; f++)
            {
                a1.Pos = at; a2.Pos = beside; a1.FrozenT = a2.FrozenT = 1f; me.Pos = from;
                host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = at });
            }
            outside[pass] = a2.MaxHp - a2.Hp;
        }
        Console.WriteLine("  ricochet on Chain Light: the enemy outside the cone took {0:0.0} without, {1:0.0} with", outside[0], outside[1]);
        Check(outside[0] == 0f && outside[1] > 0f, "Ricochet flings bounce bolts off hits that can't bounce (Chain Light's cone)");

        // Piercing Rounds on weapons without bullets that run out of pierce: each stack reaches 10% farther.
        var longer = new List<string>();
        bool allLonger = true;
        foreach (var id in new[] { WeaponId.Flamethrower, WeaponId.FumaShuriken, WeaponId.RepulsionCannon, WeaponId.RadiantOrb,
            WeaponId.ChainLight, WeaponId.SpiritFan, WeaponId.Ofuda, WeaponId.ArcLightning, WeaponId.WispLantern, WeaponId.ImpCaller })
        {
            me.Weapon = Defs.Weapons.First(w => w.Id == id);
            build("Piercing Rounds", 0);
            float r0 = g.WeaponRange(me);
            build("Piercing Rounds", 2);
            float r2 = g.WeaponRange(me);
            // Some ranges count from your edge (body radius added), some from your centre: the reach itself is 1.3x either way.
            float ratio = Math.Abs((r2 - me.Def.BodyR) / (r0 - me.Def.BodyR) - 1.3f) < Math.Abs(r2 / r0 - 1.3f) ? (r2 - me.Def.BodyR) / (r0 - me.Def.BodyR) : r2 / r0;
            if (Math.Abs(ratio - 1.3f) > 0.01f) { allLonger = false; longer.Add(me.Weapon.Name + string.Format(" x{0:0.00}", ratio)); }
        }
        Console.WriteLine("  piercing (2 stacks): every reach x1.3 {0}{1}", allLonger, longer.Count > 0 ? " (off: " + string.Join(", ", longer) + ")" : "");
        Check(allLonger, "Piercing Rounds make weapons without piercing bullets reach 15% farther a stack");
        var reached = new float[2];
        for (int pass = 0; pass < 2; pass++)
        {
            clear();
            build("Piercing Rounds", pass * 2);
            me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.ChainLight);
            V2 at = from + new V2(Game.LightConeReach * 1.2f + Defs.Get(EnemyType.Brute).Radius, 0f);  // its edge 20% past the plain cone (the cone counts from your centre)
            var a1 = dummy(at);
            for (int f = 0; f < 60 * 2; f++) { a1.Pos = at; a1.FrozenT = 1f; me.Pos = from; host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = at }); }
            reached[pass] = a1.MaxHp - a1.Hp;
        }
        Console.WriteLine("  piercing on Chain Light: an enemy 20% past the plain cone took {0:0.0} without, {1:0.0} with 2 stacks", reached[0], reached[1]);
        Check(reached[0] == 0f && reached[1] > 0f, "with Piercing Rounds the Chain Light's cone reaches enemies past its plain length");

        // Multishot / Barrage per weapon (balance item I).
        // Frost Lance: each extra projectile is 20% more damage on every step of its chain (FrostLance.cs).
        var icicle = new float[2];
        for (int pass = 0; pass < 2; pass++)
        {
            clear();
            build("Multishot", pass);
            me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.FrostLance);
            me.FlStep = 0; me.FireCd = 0f;
            V2 at = from + new V2(80f, 0f);
            var a1 = dummy(at);
            me.Pos = from; me.AimAt = at;
            for (int f = 0; f < 12; f++) { a1.Pos = at; me.Pos = from; host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = f < 2, AimAt = at }); }
            icicle[pass] = a1.MaxHp - a1.Hp;
        }
        Console.WriteLine("  frost lance: one crescent {0:0.0}, with Multishot {1:0.0}", icicle[0], icicle[1]);
        Check(icicle[0] > 0f && Math.Abs(icicle[1] / icicle[0] - 1.2f) < 0.02f, "Multishot makes the Frost Lance hit 20% harder");

        // Radiant Orb: Multishot and Barrage each add a light orb, and they circle the orb while it's out.
        clear();
        me.Taken.Clear(); me.Taken.Add(U("Multishot")); me.Taken.Add(U("Barrage")); g.GrantUpgrade(1, U("Vitality"));
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.RadiantOrb);
        V2 orbAt = from + new V2(220f, 60f);
        for (int f = 0; f < 120; f++) { me.Pos = from; me.CompanionCd = Math.Min(me.CompanionCd, 0.05f); host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = orbAt }); }
        var lights = g.Minions.Values.Where(m => m.Owner == 1 && m.Kind == MinionKind.LightOrb).ToList();
        float farthest = 999f;
        for (int f = 0; f < 120; f++)  // (it moves: at the far end of its way they have caught up with it)
        {
            me.Pos = from; host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = orbAt });
            if (me.RadiantOn && lights.Count > 0) farthest = Math.Min(farthest, lights.Max(m => m.Pos.DistanceTo(me.RadiantPos)));
        }
        Console.WriteLine("  radiant orb + Multishot + Barrage: {0} light orbs, {1:0} px from the ball at their nearest (ring {2})", lights.Count, farthest, Game.LightOrbRing);
        Check(lights.Count == 2 && farthest < Game.LightOrbRing + 5f, "Radiant Orb: Multishot and Barrage each add a light orb, circling the orb while it's out");

        // Wolf Whistle: a dart that clips an enemy farther from your cursor than the prey doesn't move the pack off it.
        clear();
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.WolfWhistle);
        var dartHit = typeof(Game).GetMethod("WolfDartHit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var preyA = dummy(from + new V2(200f, 0f)); var preyB = dummy(from + new V2(260f, 80f));
        me.AimAt = preyA.Pos;
        dartHit.Invoke(g, new object[] { new Bullet { Kind = Defs.BoneShot, Owner = 1 }, preyA });
        dartHit.Invoke(g, new object[] { new Bullet { Kind = Defs.BoneShot, Owner = 1 }, preyB });
        bool kept = me.PreyId == preyA.Id;
        me.AimAt = preyB.Pos;
        dartHit.Invoke(g, new object[] { new Bullet { Kind = Defs.BoneShot, Owner = 1 }, preyB });
        bool moved = me.PreyId == preyB.Id;
        Console.WriteLine("  wolf whistle: a stray dart kept the prey {0}; aiming at the other and hitting it moved it {1}", kept, moved);
        Check(kept && moved, "Wolf Whistle: stray (fanned or piercing) darts don't pull the pack off the enemy you aim at");

        // Magnum Rounds: shots 15% bigger a stack, the same size on the client; area weapons' areas 15% wider.
        clear();
        build("Magnum Rounds", 0);  // (no stacks: the plain round)
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.Revolver);
        me.Pos = from; me.AimAt = from + new V2(300f, 0f);
        volley.Invoke(g, new object[] { me, 0f, 0 });
        float plain = g.Bullets.Values.First(x => x.Owner == 1).Radius;  // (the Revolver's round is bigger than its kind's plain size: compare like with like)
        g.Bullets.Clear();
        build("Magnum Rounds", 2);
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.Revolver);
        me.Pos = from; me.AimAt = from + new V2(300f, 0f);
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var round = g.Bullets.Values.First(x => x.Owner == 1);
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.FlakCannon);
        float area = Game.AreaMult(me);
        Console.WriteLine("  magnum rounds x2: a Revolver round {0:0.00} px (plain {1:0.00}); a Flak Cannon's area x{2:0.00}", round.Radius, plain, area);
        Check(Math.Abs(round.Radius / plain - 1.3f) < 0.01f && Math.Abs(area - 1.3f) < 0.01f, "Magnum Rounds make shots 15% bigger a stack, and area weapons' areas 15% wider");
        host.Leave("");
    }
}
