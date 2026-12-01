using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The late Alts of Hemomancer (Assets/Scripts/Core/HemomancerAlts.cs): Gore Mortar Burst Pool, Leech Tendrils Reel, Transfusion Darts Blood Bond, Sanguine Orb Outpour, Vein Tether Snap.
// Each: its effect in numbers, the cooldown blocking a second press, nothing with another weapon, nothing (and no cooldown) without what
// it needs, and the other screen seeing it (FxKind.HemoAlt, the pool gone).
static partial class Program
{
    static void HemomancerAltsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
        var addZone = typeof(Game).GetMethod("AddZone", flags);
        var damage = typeof(Game).GetMethod("Damage", flags);
        var healAlly = typeof(Game).GetMethod("HealAllyHit", flags);
        var clockF = typeof(Game).GetField("hostClock", flags);

        int port = nextPort++;
        var hostS = new Session { AutoStart = 2, StartWave = 3 };
        hostS.Host(port, "Bleeder", Role.Tank, 1, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Healer, 0, 0, Kit.Knight);
        WaitForGame(hostS, client, dt);
        var g = hostS.Game;
        Run(new[] { hostS, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        Func<float> clock = () => (float)clockF.GetValue(g);

        V2 home = new V2(600f, 450f), aim = home + new V2(200f, 0f);
        V2 allyAt = home + new V2(-600f, 300f);
        var mine = new HashSet<int>();
        var hold = new Dictionary<int, V2>();
        bool fire = false;
        Func<EnemyType, V2, bool, Enemy> make = (type, at, pin) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; e.Pos = at; mine.Add(e.Id);
            if (pin) hold[e.Id] = at;
            return e;
        };
        Action<float, bool> step = (secs, press) =>
        {
            for (int f = press ? -1 : 0; f < Math.Max(1, (int)Math.Round(secs / dt)); f++)  // (a press starts with a frame let go)
            {
                foreach (var id in g.Enemies.Keys.Where(k => !mine.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Speed = 0f; if (hold.ContainsKey(e.Id)) e.Pos = hold[e.Id]; }
                me.Pos = home; ally.Pos = allyAt; me.InvulnT = 1f; ally.InvulnT = 1f;
                hostS.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { Fire = fire, WeaponAction = press && f == 0, AimAt = aim });
                g.Update(dt); client.Game.Update(dt);
            }
        };
        Action reset = () =>
        {
            mine.Clear(); hold.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); fire = false;
            foreach (var z in g.Zones.Values.ToList()) g.Zones.Remove(z.Id);
            make(EnemyType.Grunt, home + new V2(-500f, -380f), true);  // an enemy far off keeps the wave going
            me.Grasp.Clear(); me.GraspCharge.Clear(); me.GraspCd = 0f;
            me.Hp = me.MaxHp; ally.Hp = ally.MaxHp; ally.ShieldHp = 0f; me.Downed = ally.Downed = false;
            me.BondT = 0f; me.BondTo = 0; me.BloodReserve = 0f; me.SnapLog.Clear();
            me.HmPoolAt = me.HmReelAt = me.HmBondAt = me.HmOutpourAt = me.HmSnapAt = 0f;
            step(dt, false);
        };
        Action<byte, V2> alt = (kind, at) => dash.Invoke(g, new object[] { 1, (int)kind, at });
        Func<Game, int, int> fxOf = (gm, what) => gm.Effects.Count(x => x.Kind == FxKind.HemoAlt && Game.HaWhat(x) == what && Game.HaOwner(x) == 1);
        Func<WeaponId, WeaponDef> weapon = id => Defs.Weapons.First(w => w.Id == id);
        float mult = me.Stats.DmgMult;
        Func<float, float, float, bool> near = (got, want, tol) => got >= want * (1f - tol) && got <= want * (1f + tol);
        // HurtEnemy adds the Hemomancer's Blood Price (15%, more the more health is missing): what a hit of `x` really does.
        float price = 1f + Game.BloodMight;

        // --- Gore Mortar: Burst Pool --------------------------------------------------------------------
        reset();
        me.Weapon = weapon(WeaponId.GoreMortar);
        alt(WeaponAlt.BurstPool, aim);
        Check(me.HmPoolAt == 0f && fxOf(g, Game.HaPool) == 0, "Burst Pool with no pool out does nothing and spends no cooldown");
        V2 spot = home + new V2(250f, 0f);
        addZone.Invoke(g, new object[] { ZoneKind.BloodPool, me, spot + new V2(0f, 200f), 130f, 4f });  // an older pool
        var newest = (Zone)addZone.Invoke(g, new object[] { ZoneKind.BloodPool, me, spot, 130f, 4f });
        var in1 = make(EnemyType.Grunt, spot + new V2(40f, 0f), true);
        var in2 = make(EnemyType.Grunt, spot + new V2(-60f, 50f), true);
        var outside = make(EnemyType.Grunt, spot + new V2(0f, -260f), true);
        in1.TargetId = in2.TargetId = 2;
        step(0.1f, false);
        float h1 = in1.Hp, h2 = in2.Hp, ho = outside.Hp;
        alt(WeaponAlt.BurstPool, aim);
        float d1 = h1 - in1.Hp, d2 = h2 - in2.Hp;
        Console.WriteLine("  burst pool: {0:0.0} and {1:0.0} to the two in the pool, {2:0.0} outside", d1, d2, ho - outside.Hp);
        Check(near(d1, Game.BurstPoolDmg * mult * price, 0.05f) && near(d2, d1, 0.01f) && outside.Hp == ho, "the newest pool erupts: 50 to every enemy in it, none outside");
        Check(in1.TargetId == 1 && in2.TargetId == 1 && in1.RetargetT >= Game.BurstPoolTaunt - 0.05f, "it taunts them onto you for 2 s");
        Check(!g.Zones.ContainsKey(newest.Id) && g.Zones.Values.Count(z => z.Kind == ZoneKind.BloodPool) == 1, "the pool is used up (the older one stays)");
        Check(Math.Abs(me.HmPoolAt - clock() - Game.BurstPoolCd) < 0.05f, "a 5 s cooldown");
        step(0.1f, false);
        Check(fxOf(client.Game, Game.HaPool) == 1 && !client.Game.Zones.ContainsKey(newest.Id), "the other screen sees the eruption, and the pool gone");
        h1 = in1.Hp;
        alt(WeaponAlt.BurstPool, aim);
        Check(in1.Hp == h1 && g.Zones.Values.Count(z => z.Kind == ZoneKind.BloodPool) == 1, "the cooldown blocks a second press");
        me.HmPoolAt = 0f;
        me.Weapon = weapon(WeaponId.LeechTendrils);
        alt(WeaponAlt.BurstPool, aim);
        Check(g.Zones.Values.Count(z => z.Kind == ZoneKind.BloodPool) == 1 && me.HmPoolAt == 0f, "with another weapon it does nothing");

        // --- Leech Tendrils: Reel ------------------------------------------------------------------------
        reset();
        me.Weapon = weapon(WeaponId.LeechTendrils);
        alt(WeaponAlt.Reel, aim);
        Check(me.HmReelAt == 0f && fxOf(g, Game.HaReel) == 0, "Reel with nothing held does nothing and spends no cooldown");
        var light = make(EnemyType.Grunt, home + new V2(150f, 30f), false);
        var heavy = make(EnemyType.Gatekeeper, home + new V2(150f, -90f), true);
        V2 heavyAt = heavy.Pos;
        me.Grasp.Add(light.Id); me.GraspCharge.Add(0.5f);   // held 2.5 s: the full 40
        me.Grasp.Add(heavy.Id); me.GraspCharge.Add(0.1f);   // held 0.5 s: 10 + 10
        float hl = light.Hp, hh = heavy.Hp;
        alt(WeaponAlt.Reel, aim);
        float dl = hl - light.Hp, dh = hh - heavy.Hp;
        Check(me.Grasp.Count == 0 && me.GraspCd > 0f, "then the tendrils let go (and need their moment)");
        step(0.35f, false);
        float gap = light.Pos.DistanceTo(home);
        Console.WriteLine("  reel: {0:0.0} to one held 2.5 s, now {1:0} px from you; {2:0.0} to a heavy held 0.5 s, moved {3:0.0} px", dl, gap, dh, heavy.Pos.DistanceTo(heavyAt));
        Check(gap <= Game.ReelTo + 2f && gap >= Game.ReelTo - 6f, "a held enemy is yanked to 50 px from you");
        Check(heavy.Pos.DistanceTo(heavyAt) < 1f, "a heavy one stays put");
        Check(near(dl, Game.ReelMax * mult * price, 0.05f), "hit for 10 + 20 a second held, up to 40 (" + dl.ToString("0.0") + ")");
        Check(near(dh, (Game.ReelBase + Game.ReelPerSec * 0.5f) * mult * price, 0.05f), "half a second held: 20 (" + dh.ToString("0.0") + ")");
        Check(Math.Abs(me.HmReelAt - clock() - Game.ReelCd) < 0.5f, "a 6 s cooldown");
        Check(fxOf(client.Game, Game.HaReel) == 2, "the other screen sees a tendril yank each");
        me.Grasp.Add(light.Id); me.GraspCharge.Add(0.5f);
        hl = light.Hp;
        alt(WeaponAlt.Reel, aim);
        Check(light.Hp == hl && me.Grasp.Count == 1, "the cooldown blocks a second press");
        me.HmReelAt = 0f;
        me.Weapon = weapon(WeaponId.GoreMortar);
        alt(WeaponAlt.Reel, aim);
        Check(light.Hp == hl && me.HmReelAt == 0f, "with another weapon it does nothing");

        // --- Transfusion Darts: Blood Bond -------------------------------------------------------------------
        reset();
        me.Weapon = weapon(WeaponId.TransfusionDarts);
        allyAt = home + new V2(450f, 0f);
        step(dt, false);
        alt(WeaponAlt.BloodBond, allyAt);
        Check(me.BondT == 0f && me.HmBondAt == 0f, "Blood Bond with no ally within 400 px does nothing and spends no cooldown");
        allyAt = home + new V2(250f, 60f);
        step(dt, false);
        alt(WeaponAlt.BloodBond, allyAt + new V2(30f, 0f));
        Check(me.BondTo == 2 && Math.Abs(me.BondT - Game.BondTime) < 0.05f && Math.Abs(me.HmBondAt - clock() - Game.BondCd) < 0.05f, "it tethers you to the ally near the cursor for 5 s (12 s cooldown)");
        step(0.1f, false);
        Check(fxOf(client.Game, Game.HaBond) == 1, "the other screen sees the tether");
        float ma = me.Hp, aa = ally.Hp;
        damage.Invoke(g, new object[] { ally, 40f, "Test" });
        float tookA = aa - ally.Hp, tookMe = ma - me.Hp;
        Console.WriteLine("  blood bond: a hit on the ally: {0:0.0} to them, {1:0.0} to you", tookA, tookMe);
        Check(tookMe > 5f && near(tookMe, tookA, 0.02f), "half the damage they take moves onto you");
        me.Hp = Game.HealthFloor(me) + 1f;
        ally.Hp = ally.MaxHp;
        aa = ally.Hp;
        damage.Invoke(g, new object[] { ally, 40f, "Test" });
        Check(me.Hp >= Game.HealthFloor(me) - 0.01f && aa - ally.Hp > tookA * 1.5f, "never past your blood floor: what you can't pay stays on them");
        me.Hp = me.MaxHp;
        Func<float> dartHeal = () =>
        {
            ally.Hp = ally.MaxHp * 0.3f;
            float a0 = ally.Hp;
            var dart = new Bullet { Kind = Defs.TransfuseShot, Owner = 1, Pos = ally.Pos, Dmg = 9f, HealAlly = Game.TransfuseHeal };
            healAlly.Invoke(g, new object[] { dart });
            return ally.Hp - a0;
        };
        float bonded = dartHeal();
        alt(WeaponAlt.BloodBond, allyAt);  // (the cooldown: nothing changes)
        Check(me.BondT > Game.BondTime - 0.5f && Math.Abs(me.HmBondAt - clock() - Game.BondCd) < 0.5f, "the cooldown blocks a second press");
        step(Game.BondTime + 0.1f, false);
        float plain = dartHeal();
        Console.WriteLine("  blood bond: a dart heals {0:0.0} bonded, {1:0.0} after", bonded, plain);
        Check(me.BondT == 0f && near(bonded, plain * Game.BondHealMult, 0.02f), "your darts heal them double while bonded; it ends after 5 s");
        ma = me.Hp; ally.Hp = ally.MaxHp;
        damage.Invoke(g, new object[] { ally, 40f, "Test" });
        Check(me.Hp == ma, "after it, their hits stay theirs");
        me.HmBondAt = 0f;
        me.Weapon = weapon(WeaponId.SanguineOrb);
        alt(WeaponAlt.BloodBond, allyAt);
        Check(me.BondT == 0f && me.HmBondAt == 0f, "with another weapon it does nothing");

        // --- Sanguine Orb: Outpour -------------------------------------------------------------------------
        reset();
        me.Weapon = weapon(WeaponId.SanguineOrb);
        allyAt = home + new V2(100f, 40f);
        step(dt, false);
        me.BloodReserve = 8f;
        alt(WeaponAlt.Outpour, aim);
        Check(me.BloodReserve == 8f && me.HmOutpourAt == 0f, "Outpour under 10 in the reserve does nothing and spends no cooldown");
        me.BloodReserve = 60f;
        me.Hp = me.MaxHp - 100f; ally.Hp = ally.MaxHp - 100f;
        float m0 = me.Hp, a0p = ally.Hp;
        step(dt, true);  // the real key path, on your own game
        float hm = me.Hp - m0, ha = ally.Hp - a0p;
        Console.WriteLine("  outpour: reserve 60: you +{0:0.0}, the ally 108 px off +{1:0.0}; ring {2:0.00}", hm, ha, g.HemomancerAltCd(WeaponId.SanguineOrb));
        Check(me.BloodReserve == 0f && near(hm, 60f, 0.05f) && near(ha, 60f, 0.05f), "the whole reserve pours out: you and an ally in 150 px heal by its amount");
        Check(g.HemomancerAltCd(WeaponId.SanguineOrb) > 0.95f && Math.Abs(me.HmOutpourAt - clock() - Game.OutpourCd) < 0.1f, "an 8 s cooldown, shown on your ring");
        step(0.1f, false);
        Check(fxOf(client.Game, Game.HaOutpour) == 1, "the other screen sees the pulse");
        me.BloodReserve = 60f;
        alt(WeaponAlt.Outpour, aim);
        Check(me.BloodReserve == 60f, "the cooldown blocks a second press");
        me.HmOutpourAt = 0f;
        allyAt = home + new V2(400f, 0f);
        step(dt, false);
        ally.Hp = ally.MaxHp - 100f; a0p = ally.Hp;
        alt(WeaponAlt.Outpour, aim);
        Check(me.BloodReserve == 0f && ally.Hp == a0p, "an ally 400 px off is out of the pulse");
        me.HmOutpourAt = 0f; me.BloodReserve = 60f;
        me.Weapon = weapon(WeaponId.VeinTether);
        alt(WeaponAlt.Outpour, aim);
        Check(me.BloodReserve == 60f && me.HmOutpourAt == 0f, "with another weapon it does nothing");

        // --- Vein Tether: Snap --------------------------------------------------------------------------------
        reset();
        me.Weapon = weapon(WeaponId.VeinTether);
        allyAt = home + new V2(-700f, 300f);  // out of the beam's heal split
        var prey = make(EnemyType.Grunt, home + new V2(180f, 0f), true);
        fire = true;
        var hist = new List<float>();
        for (int i = 0; i < (int)(3f / dt); i++) { me.Hp = me.MaxHp * 0.5f; step(dt, false); hist.Add(prey.Hp); }  // (held at half health: the same Blood Price throughout)
        float beamLast2 = hist[hist.Count - 1 - (int)Math.Round(Game.SnapWindow / dt)] - hist[hist.Count - 1];
        me.Hp = me.MaxHp * 0.5f;
        float hp0 = prey.Hp, mh0 = me.Hp;
        alt(WeaponAlt.VeinSnap, aim);
        float snapDmg = hp0 - prey.Hp, healed = me.Hp - mh0;
        Console.WriteLine("  snap: the beam dealt {0:0.0} in the last 2 s; the snap {1:0.0}, healing you {2:0.0}", beamLast2, snapDmg, healed);
        Check(beamLast2 > 20f && near(snapDmg, beamLast2, 0.1f), "the beam's last 2 s land again at once on its target");
        Check(healed > snapDmg * 0.2f, "healing as the beam does (its 40% drain)");
        Check(me.FireCd >= Game.SnapLock - 0.01f && me.SnapLog.Count == 0 && Math.Abs(me.HmSnapAt - clock() - Game.SnapCd) < 0.05f, "the beam breaks for 0.5 s (6 s cooldown)");
        hp0 = prey.Hp;
        step(0.35f, false);
        Check(prey.Hp == hp0 && fxOf(client.Game, Game.HaSnap) == 1, "the beam stays off a moment, and the other screen sees the snap");
        step(0.4f, false);
        Check(prey.Hp < hp0, "then it fires again");
        hp0 = prey.Hp;
        fire = false;
        step(0.1f, false);
        hp0 = prey.Hp;
        alt(WeaponAlt.VeinSnap, aim);
        Check(prey.Hp == hp0, "the cooldown blocks a second press");
        me.HmSnapAt = 0f;
        me.Weapon = weapon(WeaponId.TransfusionDarts);
        alt(WeaponAlt.VeinSnap, aim);
        Check(me.HmSnapAt == 0f, "with another weapon it does nothing");

        hostS.Leave(""); client.Leave("");
    }
}
