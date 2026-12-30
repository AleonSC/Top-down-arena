using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Tank Soldier's Alt fires (Scattergun.cs, TankAlts.cs): Skeet, Proximity Shell, Beanbag (RiotRepeater.cs).
static partial class Program
{
    /// Skeet: three grenades; Alt tosses one up, its burst hurts and stuns, they load back over time and at once when the
    /// Scattergun is put away (the rest: Tests/Scattergun.cs). Proximity Shell: lands at the cursor, waits, bursts when an enemy steps on it, a cooldown.
    /// Beanbag: loaded, then fired; who it hits flies and bowls the others over, you slide back. The screens see all of it.
    static void TankAltTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.Scattergun, "the Tank Soldier's first weapon is the Scattergun");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f), aimAt = new V2(470f, 450f), foePos = aimAt;
        bool hold = true, place = true;
        var heard = new HashSet<Sfx>();  // what the other screen played
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                if (hold) me.Pos = from;
                queue.Clear();
                foreach (var e in g.Enemies.Values) { if (place) e.Pos = foePos; e.FireT = 99f; }
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aimAt, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                foreach (var c in client.Game.Sounds) heard.Add(c.Sfx);
                client.Game.Sounds.Clear();
            }
        };
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();

        // --- Skeet (more in Tests/Scattergun.cs)
        Check(me.ScatShells == Game.ScatShellMax && Game.ScatShellMax == 3, "the Scattergun starts with its three grenades");
        foePos = from + new V2(0f, 150f);
        g.Bullets.Clear();
        hold = false;
        me.Pos = from;
        var shockFoe = Dummy(foePos);
        float shockHp0 = shockFoe.Hp;
        aimAt = foePos;
        Step(dt * 2f, false, true);
        Check(g.Zones.Values.Any(z => z.Kind == ZoneKind.ShockGrenade && z.Owner == 1), "Alt tosses a grenade up");
        Check(me.ScatShells == Game.ScatShellMax - 1, "one grenade is spent");
        Check(client.Game.Players[1].ScatShells == Game.ScatShellMax - 1, "the other screen sees it");
        Check(shockFoe.Hp == shockHp0 && shockFoe.StunT <= 0f, "it hasn't gone off in flight");
        Step(Game.ScatFlight + 0.1f, false, false);
        Check(shockFoe.Hp < shockHp0, "the burst hurts the enemy");
        Check(shockFoe.StunT > 0f, "and stuns it");
        Step(Game.ScatShockLinger + 0.2f, false, false);
        Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.ShockGrenade), "the flash clears");
        Step(Game.ScatRegen + 0.2f, false, false);
        Check(me.ScatShells == Game.ScatShellMax, "a grenade loads back over time (" + me.ScatShells + ", charge " + me.ScatCharge + ", weapon " + me.Weapon.Id + ")");
        g.Enemies.Remove(shockFoe.Id);
        me.ScatShells = 0;
        Step(0.3f, false, true);
        Check(g.Bullets.Values.Count(b => b.Kind == Defs.TankShot && b.Owner == 1) == 0 && !g.Zones.Values.Any(z => z.Kind == ZoneKind.ShockGrenade), "Alt does nothing with no grenades loaded");
        Check(!heard.Contains(Sfx.ShotCannon), "Skeet has its own blast, not the Flak Cannon's");
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 1);
        Step(0.1f, false, false);
        Check(me.ScatShells == Game.ScatShellMax, "putting the Scattergun away refills it");

        var dummy = Dummy(foePos);

        // --- Fire for Effect
        Check(me.Weapon.Id == WeaponId.FlakCannon, "the second weapon is the Flak Cannon");
        aimAt = new V2(700f, 450f);
        foePos = aimAt;
        me.FireCd = 0f;
        g.Bullets.Clear();
        float hp0 = dummy.Hp;
        Step(dt * 2f, false, true);
        Check(me.FfeT > 0f, "Alt stands the gun up");
        Check(me.Speed < me.Def.Speed * 0.6f, "you walk slowly with it stood up");
        Step(Game.FfeShot[0] - 0.1f, true, false);
        Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.FlakRound) && !g.Bullets.Values.Any(b => b.Owner == 1), "nothing is up yet, and Fire waits");
        Check(client.Game.Players[1].FfeT > 0f, "the other screen sees it");
        Step(0.2f, false, false);
        var up = g.Zones.Values.Where(z => z.Kind == ZoneKind.FlakRound && z.Owner == 1).ToList();
        Check(up.Count == 1 && up[0].Pos.DistanceTo(aimAt) < 35f && client.Game.Zones.Values.Any(z => z.Kind == ZoneKind.FlakRound), "the first shell is on its way to the cursor, on both screens");
        Step(Game.FfeShot[2] - Game.FfeShot[0], false, false);
        up = g.Zones.Values.Where(z => z.Kind == ZoneKind.FlakRound).ToList();
        Check(up.Count == 3 && up.Max(z => z.Radius) > up.Min(z => z.Radius) * 1.2f && dummy.Hp == hp0, "three go up, the last a bigger one, none down yet");
        Step(1.1f, false, false);
        float shelled = hp0 - dummy.Hp, each = Game.FfeDamage * me.Stats.DmgMult;
        Console.WriteLine("  fire for effect: three shells took {0:0} ({1:0} each)", shelled, each);
        Check(shelled > 3f * each - 2f && shelled < 3f * each * 1.25f + 2f && dummy.StunT > 0f, "all three come down on who stands there, and stun (the first throws them up, so the others do up to 25% more)");
        Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.FlakRound) && me.FfeT == 0f, "then it's over");
        Step(dt * 2f, false, true);
        Step(0.2f, false, false);
        Check(me.FfeT == 0f, "a second press inside the cooldown does nothing");
        Step(Game.FfeWait, false, false);
        Step(dt * 2f, false, true);
        Step(Game.FfeShot[0] + 0.05f, false, false);
        me.InvulnT = 0f; me.StunT = 0.3f;
        Step(0.6f, false, false);
        Check(me.FfeT == 0f && g.Zones.Values.Count(z => z.Kind == ZoneKind.FlakRound) == 1, "a stun stops it, and the shell already up still comes down");
        me.StunT = 0f;  // (it runs down in Game.Update, which this test leaves out)
        Step(1f, false, false);
        Step(0.1f, true, false);
        Step(1f, false, false);

        // --- Beanbag
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 2);
        Check(me.Weapon.Id == WeaponId.RiotRepeater, "the third weapon is the Riot Repeater");
        g.Enemies.Clear(); g.Bullets.Clear();
        me.Pos = from;
        aimAt = from + new V2(300f, 0f);
        place = false;
        Func<EnemyType, V2, Enemy> Foe = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var hit = Foe(EnemyType.Grunt, from + new V2(130f, 0f));
        var pin = Foe(EnemyType.Grunt, from + new V2(230f, 6f));
        var away = Foe(EnemyType.Grunt, from + new V2(230f, 160f));
        V2 stood = hit.Pos, pinStood = pin.Pos;
        Step(dt * 2f, false, true);
        Check(me.BagT > 0f && !g.Bullets.Values.Any(b => b.Kind == Defs.Beanbag), "Alt loads a beanbag first");
        Step(Game.BagLoad - 0.1f, true, false);
        Check(client.Game.Players[1].BagT > 0f, "the other screen sees it");
        Check(!g.Bullets.Values.Any(b => b.Owner == 1), "Fire waits while it loads");
        Step(0.15f, false, false);
        Check(g.Bullets.Values.Any(b => b.Kind == Defs.Beanbag && b.Owner == 1) || hit.Hp < 1e6f, "then it fires");
        Step(0.9f, false, false);
        float took = 1e6f - hit.Hp, flew = hit.Pos.X - stood.X, slid = from.X - me.Pos.X;
        Console.WriteLine("  beanbag: {0:0} damage, flew {1:0} px, bowled one over for {2:0}, you slid {3:0} px", took, flew, 1e6f - pin.Hp, slid);
        Check(took >= Game.BagDamage * me.Stats.DmgMult - 1f && took < Game.BagDamage * me.Stats.DmgMult * 1.5f, "it hits for " + Game.BagDamage);
        Check(flew > Game.BagFar * 0.8f && flew < Game.BagFar * 1.3f, "and sends the enemy flying");
        Check(1e6f - pin.Hp >= Game.BagBowl * me.Stats.DmgMult - 1f && pin.Pos.DistanceTo(pinStood) > 15f, "which bowls over whoever is in its way");
        Check(away.Hp == 1e6f, "and nobody else");
        Check(Math.Abs(slid - Game.BagBack) < 8f, "the shot slides you back");
        Check(me.BagT == 0f, "and it's over");
        Step(dt * 2f, false, true);
        Step(0.3f, false, false);
        Check(me.BagT == 0f, "a second press inside the cooldown does nothing");

        // one it kills flies on and dies where it comes down; a mini-boss takes the damage and stays
        g.Enemies.Clear(); g.Bullets.Clear();
        me.Pos = from; me.BagCd = 0f;
        typeof(Game).GetField("bagLocalCd", flags).SetValue(g, 0f);
        var weak = Foe(EnemyType.Grunt, from + new V2(130f, 0f));
        weak.Hp = 20f;
        V2 last = weak.Pos;
        Step(dt * 2f, false, true);
        for (int f = 0; f < 90 && g.Enemies.ContainsKey(weak.Id); f++)
        {
            Step(dt, false, false);
            last = weak.Pos;
        }
        Check(!g.Enemies.ContainsKey(weak.Id) && last.X - (from.X + 130f) > Game.BagFar * 0.7f, "one it kills dies where it comes down (" + (last.X - from.X - 130f).ToString("0") + " px on)");
        g.Enemies.Clear(); g.Bullets.Clear();
        me.Pos = from; me.BagCd = 0f;
        typeof(Game).GetField("bagLocalCd", flags).SetValue(g, 0f);
        var heavy = Foe(EnemyType.Gnomon, from + new V2(130f, 0f));
        stood = heavy.Pos;
        Step(dt * 2f, false, true);
        Step(1.4f, false, false);
        Check(heavy.Hp < 1e6f && heavy.Pos.DistanceTo(stood) < 12f, "a mini-boss takes the damage and stays put (" + heavy.Pos.DistanceTo(stood).ToString("0") + " px)");
        // a stun stops the loading
        me.BagCd = 0f;
        typeof(Game).GetField("bagLocalCd", flags).SetValue(g, 0f);
        Step(dt * 2f, false, true);
        me.InvulnT = 0f; me.StunT = 0.3f;
        Step(1f, false, false);
        Check(me.BagT == 0f && !g.Bullets.Values.Any(b => b.Kind == Defs.Beanbag), "a stun stops the loading");
        foreach (var cue in new[] { Sfx.TankDouble, Sfx.TankShellLoad, Sfx.TankMineLaunch, Sfx.FlakPlant, Sfx.FlakFall, Sfx.FlakSkip, Sfx.RiotBagLoad, Sfx.RiotBag, Sfx.RiotBagHit })
            Check(heard.Contains(cue), "the other screen hears " + cue);
        host.Leave(""); client.Leave("");
    }
}
