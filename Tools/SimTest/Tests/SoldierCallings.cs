using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Soldier's Callings (SoldierCallings.cs, Docs/Callings.md): the cards (9 Callings, 3 a role, 2 cards and a capstone
// each), each role offered only its own three, the level-5 guarantee; then in a game, on both screens: a Replace Calling
// swaps the weapon (Siege Cannon: its shells hurt and knock back), a second-slot Calling swaps with the key (Nano Sprayer:
// sent by the client, seen everywhere, heals allies in the mist), and the shoulder mounts work on their own (Flak Mount
// shoots down a bullet, Lifeline Tether heals the hurt ally, Shoulder Minigun hurts an enemy), and a Railspike charge.
static partial class Program
{
    static void SoldierCallingsTest(float dt)
    {
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);
        var sc = Upgrades.All.Where(u => Game.SoldierCalling(u.Calling)).ToList();
        Check(sc.Count(u => u.CallingTier == 1) == 9 && sc.Count(u => u.CallingTier == 2) == 18 && sc.Count(u => u.CallingTier == 3) == 9,
            "9 Soldier Callings, each with 2 cards and a capstone");
        foreach (Role r in new[] { Role.Tank, Role.Healer, Role.Dps })
            Check(sc.Count(u => u.CallingTier == 1 && u.Role == r && u.Kit == Kit.Soldier) == 3
                && sc.Where(u => u.CallingTier == 1 && u.Role == r).Select(u => Game.WayOf(u.Calling)).Distinct().Count() == 3,
                r + ": 3 Callings, one Replace, one second slot, one auto-fire");
        Check(Defs.Weapons.Where(w => w.Calling != CallingId.None).All(w => w.Kit == Kit.Soldier) && Defs.WeaponOf(WeaponId.SiegeCannon).Calling == CallingId.SiegeCannon,
            "the Calling weapons are registered, with no lobby place");
        for (int k = 0; k < Defs.KitCount; k++)
            foreach (Role r in new[] { Role.Tank, Role.Healer, Role.Dps })
                for (int i = 0; i < Defs.WeaponLimit(r, (Kit)k); i++)
                    if (Defs.Weapon(r, (Kit)k, i).Calling != CallingId.None)
                        Check(false, "a Calling weapon in a lobby place: " + Defs.Weapon(r, (Kit)k, i).Name);

        var none = new List<int>();
        Func<Role, Kit, WeaponId, List<int>, OfferCtx> ctx = (r, k, w, taken) => new OfferCtx(r, Upgrades.FirstAbility(r, k, 0), taken, w);
        var tank = ctx(Role.Tank, Kit.Soldier, WeaponId.Scattergun, none);
        Check(Upgrades.Available(U("Call the Siege Cannon"), tank) && Upgrades.Available(U("Call the Flak Mount"), tank)
            && !Upgrades.Available(U("Call the Railspike"), tank) && !Upgrades.Available(U("Call the Defib Cannon"), tank) && !Upgrades.Available(U("Call the Spider"), tank),
            "a Tank Soldier is offered the Tank Callings only");
        Check(!Upgrades.Available(U("Call the Siege Cannon"), ctx(Role.Tank, Kit.Summoner, WeaponId.GolemStaff, none)), "a Summoner isn't offered the Soldier's");
        var siege = new List<int> { U("Call the Siege Cannon") };
        Check(!Upgrades.Available(U("Call the Flak Mount"), ctx(Role.Tank, Kit.Soldier, WeaponId.SiegeCannon, siege))
            && Upgrades.Available(U("Bigger Bore"), ctx(Role.Tank, Kit.Soldier, WeaponId.SiegeCannon, siege))
            && !Upgrades.Available(U("Bombardment"), ctx(Role.Tank, Kit.Soldier, WeaponId.SiegeCannon, siege)),
            "after Call the Siege Cannon: no other Calling, its cards, not yet the capstone");
        int at5 = 0;
        for (int seed = 0; seed < 200; seed++)
            if (Upgrades.RollOffer(new Random(seed), ctx(Role.Dps, Kit.Soldier, WeaponId.TwinRifle, none), 5).Any(id => Upgrades.All[id].CallingTier == 1 && Upgrades.All[id].Role == Role.Dps))
                at5++;
        Check(at5 == 200, "every level-5 offer shows a DPS Soldier one of their Callings (" + at5 + "/200)");

        // In a game: you a Tank Soldier, the client a Healer Soldier.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var spawnBullet = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var hostS = new Session { AutoStart = 2, StartWave = 3 };
        hostS.Host(port, "Gunner", Role.Tank, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Medic", Role.Healer, 0, 0, Kit.Soldier);
        WaitForGame(hostS, client, dt);
        var g = hostS.Game;
        Run(new[] { hostS, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        V2 mePos = new V2(500f, 450f), allyPos = new V2(600f, 450f);
        var mine = new HashSet<int>();
        var pinned = new Dictionary<Enemy, V2>();
        Func<V2, Enemy> make = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; mine.Add(e.Id); pinned[e] = at; return e;
        };
        bool fire = false, keepBullets = false;
        V2 aim = mePos + new V2(0f, -200f);
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var kv in pinned) { kv.Key.Pos = kv.Value; kv.Key.FireT = 99f; }
                if (!keepBullets)
                    foreach (var id in g.Bullets.Values.Where(b => b.Owner == 0).Select(b => b.Id).ToList()) g.Bullets.Remove(id);
                me.Pos = mePos; ally.Pos = allyPos; client.Game.Players[2].Pos = allyPos; me.InvulnT = 1f; ally.InvulnT = 1f;
                hostS.Poll(); client.Poll();
                client.Game.FixedStep(dt, new PlayerInput { AimAt = allyPos + new V2(-200f, 0f) }); client.Game.Update(dt);
                g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire }); g.Update(dt);
            }
        };

        // Replace: the Siege Cannon.
        var lobby = me.Weapon.Id;
        g.GrantUpgrade(me.Id, U("Call the Siege Cannon"));
        step(0.3f);
        Check(me.Weapon.Id == WeaponId.SiegeCannon && client.Game.Players[1].Weapon.Id == WeaponId.SiegeCannon && me.LobbyWeapon.Id == lobby,
            "Call the Siege Cannon: it replaces your weapon, on both screens");
        Check(me.Stats.SpeedMult < 0.95f, "carrying it slows you");
        var prey = make(mePos + new V2(0f, -180f));
        fire = true;
        step(2f);
        fire = false;
        Console.WriteLine("  siege: prey hurt {0:0}", prey.MaxHp - prey.Hp);
        Check(prey.Hp < prey.MaxHp - 40f, "Siege Cannon shells hurt what they hit");

        // Kickback (SiegeCannon.cs): the barrel swings round and bats who is close, once a shot; a heavy is hurt and stays.
        var near = make(mePos + new V2(-56f, 0f)); var far = make(mePos + new V2(-130f, 0f));
        step(1.3f); float prey0 = prey.Hp; fire = true; step(0.1f); fire = false; step(1f);
        Console.WriteLine("  kickback: behind you {0:0}, out of reach {1:0}, in front {2:0}", near.MaxHp - near.Hp, far.MaxHp - far.Hp, prey0 - prey.Hp);
        Check(Math.Abs(near.MaxHp - near.Hp - Game.KickDmg) < 0.5f && far.Hp == far.MaxHp, "Kickback bats somebody behind you once, and nobody out of reach");
        g.Enemies.Remove(near.Id); pinned.Remove(near); g.Enemies.Remove(far.Id); pinned.Remove(far);

        // Human Cannonball: it throws you to the cursor, lands as a blast, and its cooldown holds.
        V2 stood = mePos; var there = make(mePos + new V2(200f, -20f)); aim = mePos + new V2(200f, 0f);
        float landed = 0f; bool seen = false, safe = false;
        Action<float, bool> alt = (secs, press) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var kv in pinned) { kv.Key.Pos = kv.Value; kv.Key.FireT = 99f; }
                hostS.Poll(); client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = allyPos }); client.Game.Update(dt);
                g.FixedStep(dt, new PlayerInput { AimAt = aim, WeaponAction = press && f == 0 }); g.Update(dt);
                seen |= client.Game.Players[1].CallT > 0f; safe |= me.CallT > Game.BallFire && me.CallT < Game.BallLand && me.InvulnT > 0f;
                if (landed == 0f && there.Hp < there.MaxHp) landed = me.Pos.DistanceTo(stood);
            }
        };
        me.InvulnT = 0f;
        alt(0.6f, true);
        Check(me.Pos.DistanceTo(stood) < 2f && there.Hp == there.MaxHp, "Human Cannonball: in the barrel first");
        alt(1.6f, false);
        Console.WriteLine("  cannonball: thrown {0:0} px, hurt {1:0}", landed, there.MaxHp - there.Hp);
        Check(seen && safe && Math.Abs(landed - 200f) < 12f && Math.Abs(there.MaxHp - there.Hp - Game.BallDmg) < 1f && me.CallT == 0f, "...then it throws you to the cursor, untouchable, and you land as the shell (the other screen sees it)");
        float once = there.Hp;
        alt(2.2f, true);
        Check(there.Hp == once, "a second press inside the cooldown does nothing");
        g.Enemies.Remove(there.Id); pinned.Remove(there); aim = mePos + new V2(0f, -200f); step(0.2f);

        // Return to Sender (SlugBreacher.cs): the slug goes from one to the next and home; caught if you do nothing, batted out golden if you click as it comes.
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Slug Breacher"));
        typeof(Game).GetMethod("DoSwap", flags).Invoke(g, new object[] { me });
        g.Enemies.Remove(prey.Id); pinned.Remove(prey);
        var sa = make(mePos + new V2(0f, -150f)); var sb = make(mePos + new V2(110f, -190f)); var sc3 = make(mePos + new V2(60f, -60f)); var off = make(mePos + new V2(0f, 520f));
        step(0.5f);
        var back = new List<float>(); bool comes = false, comesC = false, gold = false;
        Action<float, bool> slug = (secs, bat) =>
        {
            for (float s = 0f; s < secs; s += dt)
            {
                comes |= g.SlugComing(me, 200f); comesC |= client.Game.SlugComing(client.Game.Players[1], 200f); gold |= client.Game.Bullets.Values.Any(b => b.Kind == Defs.SlugRound && b.Full);
                fire = s < 0.06f || bat && g.SlugComing(me, 110f);
                step(dt * 0.99f);
            }
            fire = false;
        };
        Func<Enemy, float> lost = e => { float h = e.MaxHp - e.Hp; e.Hp = e.MaxHp; return h; };
        slug(1.6f, false);
        float la = lost(sa), lb = lost(sb), lc = lost(sc3);
        Console.WriteLine("  slug: {0:0} {1:0} {2:0}, out of reach {3:0}", la, lb, lc, lost(off));
        Check(Math.Abs(la - 30f) < 1f && Math.Abs(lb - 30f) < 1f && Math.Abs(lc - 30f) < 1f && off.Hp == off.MaxHp, "the slug bounces through three, once each");
        Check(comes && comesC && !gold && !g.SlugAway(me), "...and comes home to be caught, on both screens");
        slug(1.6f, true);
        la = lost(sa); lb = lost(sb); lc = lost(sc3);
        Console.WriteLine("  batted: {0:0} {1:0} {2:0}", la, lb, lc);
        Check(gold && Math.Abs(la - 85f) < 1f, "clicked as it gets to you: batted back out, golden, 55 on what it hits");

        // Both Boots: a hop in, both barrels into the cone, and thrown back.
        V2 from0 = me.Pos; var close = make(mePos + new V2(0f, -110f)); aim = close.Pos; float ahead = 0f; step(3f);
        for (int f = 0; f < 1.3f / dt; f++)
        {
            foreach (var kv in pinned) { kv.Key.Pos = kv.Value; kv.Key.FireT = 99f; }
            hostS.Poll(); client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = allyPos }); client.Game.Update(dt);
            g.FixedStep(dt, new PlayerInput { AimAt = aim, WeaponAction = f == 0 }); g.Update(dt);
            ahead = Math.Max(ahead, me.Pos.DistanceTo(from0));
        }
        la = close.MaxHp - close.Hp;
        Console.WriteLine("  boots: {0:0} px in, {1:0} px behind after, hurt {2:0}", ahead, me.Pos.Y - from0.Y, la);
        Check(ahead > 50f && Math.Abs(me.Pos.Y - from0.Y - (Game.BootBack - Game.BootFar)) < 12f && la >= 80f && la <= 96.5f && off.Hp == off.MaxHp, "Both Boots: jumped in, all but a pellet or so point blank, thrown back");
        foreach (var e in new[] { sa, sb, sc3, off, close }) { g.Enemies.Remove(e.Id); pinned.Remove(e); }
        prey = make(mePos + new V2(0f, -180f)); aim = mePos + new V2(0f, -200f); step(0.2f);
        typeof(Game).GetMethod("DoSwap", flags).Invoke(g, new object[] { me });

        // Auto-fire: the Flak Mount catches bullets near you and throws them all back (the dev tool's way: the Calling swapped).
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Flak Mount"));
        step(0.2f);
        Check(me.Weapon.Id == lobby, "a mount Calling leaves your lobby weapon in your hands");
        keepBullets = true;
        var shot = (Bullet)spawnBullet.Invoke(g, new object[] { Defs.SmallShot, mePos + new V2(120f, 0f), new V2(0f, 0f), 0f, 5f, 5f, 0, false, 0f });
        step(1f);
        Check(!g.Bullets.ContainsKey(shot.Id) && me.CallingN == 1 && client.Game.Players[1].CallingN == 1, "the Flak Mount catches an enemy bullet near you (held on the client too)");
        for (int i = 1; i < Game.MittHolds; i++)
            spawnBullet.Invoke(g, new object[] { Defs.SmallShot, mePos + V2.FromAngle(i) * 120f, new V2(0f, 0f), 0f, 60f, 5f, 0, false, 0f });
        float preyHp = prey.Hp;
        step(Game.FlakMountEvery * (Game.MittHolds - 2));
        bool winding = false;
        int thrown = 0, seenThrown = 0;
        for (float t = 0f; t < Game.FlakMountEvery * 2f + Game.MittWind + 0.6f; t += 0.05f)
        {
            step(0.05f);
            winding |= me.CallingN == Game.MittHolds;
            int n = g.Bullets.Values.Count(b => b.Kind == Defs.CaughtShot);
            thrown = Math.Max(thrown, n); seenThrown = Math.Max(seenThrown, client.Game.Bullets.Values.Count(b => b.Kind == Defs.CaughtShot));
        }
        step(1.5f);
        keepBullets = false;
        Console.WriteLine("  mitt: full {0}, thrown {1} (client {2}), prey hurt {3:0}", winding, thrown, seenThrown, preyHp - prey.Hp);
        Check(winding && me.CallingN == 0 && thrown == Game.MittHolds && seenThrown == Game.MittHolds && preyHp - prey.Hp >= Game.MittHolds * Game.MittDmg - 0.5f, "full, it throws all 10 back and they all hit");

        // Auto-fire: the Lifeline Tether heals the hurt ally.
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Lifeline Tether"));
        ally.Hp = ally.MaxHp * 0.4f;
        step(0.2f);
        float before = ally.Hp;
        step(1.5f);
        Console.WriteLine("  tether: ally {0:0} -> {1:0}, on {2} (client sees {3})", before, ally.Hp, me.TetherTo, client.Game.Players[1].TetherTo);
        Check(ally.Hp > before + 5f && me.TetherTo == ally.Id && client.Game.Players[1].TetherTo == ally.Id, "the Lifeline Tether heals the hurt ally (its beam seen on the client)");

        // Live Wire (LifelineTether.cs): who the cable touches is shocked now and then; the ally at full health, it swings and trips who's near the line.
        ally.Hp = 1f; var onWire = make(mePos + new V2(50f, 0f)); var byWire = make(mePos + new V2(50f, 50f));
        step(1.5f);
        float shocked = onWire.MaxHp - onWire.Hp, missed = byWire.MaxHp - byWire.Hp;
        ally.Hp = ally.MaxHp; float w0 = onWire.Hp, w1 = byWire.Hp;
        step(Game.RopeTurn * Game.RopeTurns + 0.1f);
        Console.WriteLine("  live wire: shocked {0:0}, beside it {1:0}; rope {2:0} and {3:0}", shocked, missed, w0 - onWire.Hp, w1 - byWire.Hp);
        Check(shocked >= 20f && shocked <= 30f && missed == 0f && Math.Abs(w1 - byWire.Hp - Game.RopeDmg * Game.RopeTurns) < 1f, "the Live Wire shocks who it touches; with its ally at full health it's a jump rope that trips everyone near the line");
        g.Enemies.Remove(onWire.Id); g.Enemies.Remove(byWire.Id); pinned.Remove(onWire); pinned.Remove(byWire);

        // Auto-fire: the Shoulder Minigun.
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Shoulder Minigun"));
        float hp0 = prey.Hp;
        step(2f);
        Console.WriteLine("  minigun: spin {0}, prey hurt {1:0}", me.MountSpin, hp0 - prey.Hp);
        Check(me.MountSpin == 255 && prey.Hp < hp0 - 20f, "the Shoulder Minigun spins up and hurts the nearest enemy");
        // Scorpion (ShoulderMinigun.cs): who comes close is stung, drilled and flung, onto who stands where they land; not again for 5 s.
        var closeBy = make(me.Pos + new V2(-50f, 0f)); pinned.Remove(closeBy); closeBy.Speed = 0f;
        step(Game.TailRise + 0.1f); V2 heldAt = closeBy.Pos; step(Game.TailOut - Game.TailRise - 0.2f); bool kept = closeBy.Pos.DistanceTo(heldAt) < 1f && closeBy.Hp < closeBy.MaxHp - 30f;
        var under = make(me.Pos + new V2(-200f, 20f));
        step(0.2f); float stung = closeBy.MaxHp - closeBy.Hp; step(Game.TailAir + 0.05f); float fell = under.MaxHp - under.Hp, flew = closeBy.Pos.DistanceTo(me.Pos);
        closeBy.Pos = me.Pos + new V2(-50f, 0f); step(1f); bool restsNow = me.TailT == 0f && closeBy.Pos.DistanceTo(me.Pos) < 60f;
        Console.WriteLine("  scorpion: stung {0:0}, flung to {1:0} px, landed for {2:0}", stung, flew, fell);
        Check(kept && stung >= 48f && stung <= 56f && flew > 150f && fell >= Game.TailLandDmg && restsNow, "the Scorpion stings who comes close, drills, and flings them onto the others; then it rests");
        g.Enemies.Remove(closeBy.Id); g.Enemies.Remove(under.Id); pinned.Remove(under);

        // Replace with a charge: the Railspike.
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Railspike"));
        step(0.2f);
        hp0 = prey.Hp;
        me.BowRelease = 3f;  // a full charge let go
        step(0.5f);
        Console.WriteLine("  railspike: prey hurt {0:0}", hp0 - prey.Hp);
        Check(me.Weapon.Id == WeaponId.Railspike && prey.Hp < hp0 - Game.SpikeMax * 0.8f, "a full Railspike charge hits hard");
        // Nailed Down (Railspike.cs): spikes stay in who they hit; the Magnet tears them out, drags them, and sends them out again.
        me.Nails.Clear(); g.Enemies.Remove(prey.Id);
        var sn = make(mePos + new V2(220f, 0f)); var past = make(mePos + new V2(300f, 0f)); sn.Speed = 0f; aim = sn.Pos;
        step(1f); me.BowRelease = 3f; step(0.6f); me.BowRelease = 0.2f; step(0.6f);
        bool stays = me.Nails.Count == 2 && me.Nails[0].In == sn.Id && past.Hp == past.MaxHp && client.Game.Players[1].CallingN == 2;
        var inWay = make(mePos + new V2(130f, 14f));
        pinned.Remove(sn); hp0 = sn.Hp; float way0 = inWay.Hp, dist0 = sn.Pos.DistanceTo(mePos);
        typeof(Game).GetField("callLocalCd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g, 0f); me.CallAt = 0f;
        g.FixedStep(dt, new PlayerInput { AimAt = aim, WeaponAction = true });
        step(Game.NailRip + 0.5f); float torn = hp0 - sn.Hp, hitWay = way0 - inWay.Hp, dragged = dist0 - sn.Pos.DistanceTo(mePos); hp0 = sn.Hp; step(0.5f);
        Console.WriteLine("  nailed down: {0} out; torn out {1:0}, in the way {2:0}, dragged {3:0} px, fan {4:0} (past {5:0})", stays, torn, hitWay, dragged, hp0 - sn.Hp, past.MaxHp - past.Hp);
        Check(stays && torn >= Game.NailDmg * 2f - 1f && hitWay >= Game.NailDmg - 1f && dragged > 30f && hp0 - sn.Hp >= Game.NailDmg - 1f && me.CallingN == 0, "Railspike spikes stay in the first enemy; the Magnet tears them out, drags them home and fans them out again");
        foreach (var e in new[] { sn, past, inWay }) { g.Enemies.Remove(e.Id); pinned.Remove(e); }
        typeof(Game).GetField("callLocalCd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g, 0f); me.CallAt = 0f;

        // Missile Circus (RocketPod.cs): a salvo splits, a rocket for each; the Alt's come down on every mark, wherever it has gone.
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Rocket Pod"));
        if (me.Weapon.Id != WeaponId.RocketPod) typeof(Game).GetMethod("DoSwap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(g, new object[] { me });
        var pods = new[] { make(mePos + new V2(230f, -90f)), make(mePos + new V2(250f, 0f)), make(mePos + new V2(230f, 90f)) }; aim = pods[1].Pos;
        step(1.2f); fire = true; step(0.1f); fire = false; step(1.2f);
        int split = pods.Count(e => e.MaxHp - e.Hp >= 20f);
        pinned[pods[1]] = mePos + new V2(300f, 60f); step(0.1f); var was = pods.Select(e => e.Hp).ToArray();
        g.FixedStep(dt, new PlayerInput { AimAt = aim, WeaponAction = true });
        step(0.5f); pinned[pods[1]] = mePos + new V2(330f, -40f); step(0.5f); bool upYet = pods[1].Hp == was[1]; step(1.3f);
        Console.WriteLine("  missile circus: salvo hit {0} of 3; marks took {1}", split, string.Join(" ", pods.Select((e, i) => (was[i] - e.Hp).ToString("0")).ToArray()));
        Check(me.Weapon.Id == WeaponId.RocketPod && split == 3 && upYet && pods.Select((e, i) => was[i] - e.Hp).All(x => x >= 40f), "the Rocket Pod's salvo splits among them; Missile Circus lands three on each mark, wherever it has gone");
        foreach (var e in pods) { g.Enemies.Remove(e.Id); pinned.Remove(e); }
        typeof(Game).GetField("callLocalCd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(g, 0f); me.CallAt = 0f;

        // Heartbeat (DefibCannon.cs): through a packed line, each once, the ally in it healed; CLEAR! throws out and heals.
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Defib Cannon"));
        sa = make(mePos + new V2(200f, 0f)); sb = make(mePos + new V2(212f, 0f)); sc3 = make(mePos + new V2(224f, 0f)); aim = mePos + new V2(300f, 0f);
        step(1f);
        ally.Hp = ally.MaxHp * 0.2f; before = ally.Hp; me.CallingN = 0;
        fire = true; step(0.1f); fire = false; step(0.7f);
        la = sa.MaxHp - sa.Hp; lb = sb.MaxHp - sb.Hp; lc = sc3.MaxHp - sc3.Hp;
        Console.WriteLine("  heartbeat: {0:0} {1:0} {2:0}, ally +{3:0}", la, lb, lc, ally.Hp - before);
        Check(la > 20f && Math.Abs(la - lb) < 0.1f && Math.Abs(la - lc) < 0.1f && ally.Hp > before + 5f, "a heartbeat hurts three packed enemies once each and heals the ally in the line");
        step(1f); ally.Hp = ally.MaxHp * 0.2f; before = ally.Hp;
        close = make(mePos + new V2(-90f, 0f)); pinned.Remove(close); hp0 = close.Hp;
        g.FixedStep(dt, new PlayerInput { AimAt = aim, WeaponAction = true });
        step(Game.ClearSlam - 0.1f); bool early = close.Hp < hp0; step(0.5f);
        Console.WriteLine("  clear: hurt {0:0}, thrown to {1:0} px, ally +{2:0}, client's clock {3:0.00}", hp0 - close.Hp, close.Pos.DistanceTo(mePos), ally.Hp - before, client.Game.Players[1].CallT);
        Check(!early && hp0 - close.Hp > 45f && close.Pos.DistanceTo(mePos) > 130f && ally.Hp > before + 15f && client.Game.Players[1].CallT > Game.ClearSlam, "CLEAR!: on the slam it hurts and throws out who is close, and heals the ally (the move seen on the client)");

        // Locusts (NanoSprayer.cs): the swarm clings on after you let go; Statue holds them, shatters, and shields the ally.
        foreach (var e in new[] { sa, sb, sc3, close }) { g.Enemies.Remove(e.Id); pinned.Remove(e); }
        me.Taken.RemoveAll(id => Upgrades.All[id].Calling != CallingId.None);
        g.GrantUpgrade(me.Id, U("Call the Nano Sprayer"));
        typeof(Game).GetMethod("DoSwap", flags).Invoke(g, new object[] { me });
        sa = make(mePos + new V2(150f, 20f)); step(1f);
        fire = true; step(1f); fire = false; step(0.1f);
        la = sa.MaxHp - sa.Hp; step(2f); lb = sa.MaxHp - sa.Hp;
        Console.WriteLine("  locusts: {0:0} in 1 s, {1:0} with the clinging", la, lb);
        Check(la > 12f && la < 26f && lb - la > 12f && lb - la < 26f, "the swarm bites about 18 a second, and clings on for 1.2 s after");
        me.CallAt = 0f; typeof(Game).GetField("callLocalCd", flags).SetValue(g, 0f);  // (one Calling a run, one cooldown: here it is still on from CLEAR!)
        ally.Hp = ally.MaxHp * 0.2f; ally.ShieldHp = 0f; before = ally.Hp; hp0 = sa.Hp;
        g.FixedStep(dt, new PlayerInput { AimAt = aim, WeaponAction = true });
        step(Game.StatueSet + 0.1f); bool held = sa.StunT > 0.5f && sa.Hp == hp0; step(Game.StatueHome - Game.StatueSet);
        Console.WriteLine("  statue: held {0}, hurt {1:0}, ally +{2:0}, shield {3:0}", held, hp0 - sa.Hp, ally.Hp - before, ally.ShieldHp);
        Check(held && Math.Abs(hp0 - sa.Hp - Game.StatueDmg) < 1f && ally.Hp > before + 15f && ally.ShieldHp > 10f, "Statue: held in crystal, shattered for 45, the shards heal and shield the ally");

        // Second slot: the client's Nano Sprayer, swapped with the key from the client's game.
        g.GrantUpgrade(ally.Id, U("Call the Nano Sprayer"));
        step(0.3f);
        var cAlly = client.Game.Players[2];
        Check(ally.Weapon.Id != WeaponId.NanoSprayer && cAlly.Weapon.Id != WeaponId.NanoSprayer, "a second-slot Calling keeps your lobby weapon out at first");
        client.Game.FixedStep(dt, new PlayerInput { AimAt = allyPos + new V2(-200f, 0f), SwapWeapon = true });
        step(0.3f);
        Check(ally.SecondOut && ally.Weapon.Id == WeaponId.NanoSprayer && cAlly.Weapon.Id == WeaponId.NanoSprayer && client.Game.Players[2].Weapon.Id == WeaponId.NanoSprayer,
            "Swap weapon (sent by the client): the Nano Sprayer is out, on both screens");
        client.Game.FixedStep(dt, new PlayerInput { AimAt = allyPos + new V2(-200f, 0f), SwapWeapon = true });
        step(0.3f);
        Check(!ally.SecondOut && ally.Weapon.Id == ally.LobbyWeapon.Id, "Swap weapon again: back to the lobby weapon");
        hostS.Leave(""); client.Leave("");
    }
}
