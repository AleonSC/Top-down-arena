using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Arena;

// Enemies: early melee rushers, waves 11-13, Spinners, and waves 25-50.
static partial class Program
{
    // Early waves are melee rushers and shooters take over. From wave 13 the late recipe (WaveRecipe.cs) brings lone melee back on
    // purpose, as its Hunters: Brutes and Lungers (and Swarmer packs), no more than that job's share of the wave.
    static void MeleeTest(float dt)
    {
        Check(Game.MeleeShare(1) == 1f && Math.Abs(Game.MeleeShare(7) - 0.5f) < 0.01f && Game.MeleeShare(13) == 0f && Game.MeleeShare(30) == 0f,
            "melee share: all of wave 1, half by wave 7, none from wave 13");
        foreach (int wave in new[] { 1, 7, 14 })
        {
            var s = StartTeam(dt, wave);
            var types = new HashSet<EnemyType>();
            int melee = 0, ranged = 0, hunters = 0, strays = 0;
            bool leapSeen = false;
            var counted = new HashSet<int>();
            Run(s, dt, 25, () => s[0].Game.Wave > wave, () =>
            {
                foreach (var e in s[1].Game.Enemies.Values)
                {
                    types.Add(e.Type);
                    if (counted.Add(e.Id))
                    {
                        if (e.Def.Melee) melee++; else ranged++;
                        Enemy he;
                        if (e.Def.Melee && e.Type != EnemyType.Shard && e.Type != EnemyType.Swarmer && Approaches.Of(e.Type) == null && s[0].Game.Enemies.TryGetValue(e.Id, out he) && he.SquadId == 0)
                        {
                            if (e.Type == EnemyType.Brute || e.Type == EnemyType.Lunger) hunters++; else strays++;
                        }
                    }
                    leapSeen |= e.Type == EnemyType.Lunger && e.Phase == 2;
                }
            });
            var names = new List<string>();
            foreach (var t in types) names.Add(t.ToString());
            Console.WriteLine("  wave {0}: {1} melee, {2} shooters ({3})", wave, melee, ranged, string.Join(", ", names.ToArray()));
            if (wave == 1)
                Check(melee > 0 && ranged == 0, "wave 1 is all melee");
            else if (wave == 7)
                Check(melee > 0 && ranged > 0, "wave 7 mixes melee and shooters");
            else
                Check(strays == 0 && ranged > 0 && hunters <= Math.Ceiling(Game.JobShares[(int)EnemyJob.Hunter] * (melee + ranged)),
                    "from wave 13 melee comes in squads, packs or as the recipe's lone Brutes and Lungers (" + hunters + " of " + (melee + ranged) + ")");
            s[0].Leave(""); s[1].Leave("");
        }

        // A brute walks into a player and hurts them; melee enemies never fire.
        {
            var s = StartScripted(dt, 4, 0);
            s[0].Game.Bot = s[1].Game.Bot = false;
            Run(s, dt, 6, () => s[0].Game.State == MatchState.Fighting);
            // Waves are random, so make sure there is a brute to walk into.
            var spawnBrute = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            spawnBrute.Invoke(s[0].Game, new object[] { EnemyType.Brute, new V2(300f, 120f), 0.5f, 0, false });
            Run(s, dt, 20, () => { foreach (var e in s[0].Game.Enemies.Values) if (e.Type == EnemyType.Brute && e.SpawnT <= 0f) return true; return false; });
            Enemy brute = null;
            foreach (var e in s[0].Game.Enemies.Values)
                if (e.Type == EnemyType.Brute && e.SpawnT <= 0f)
                    brute = e;
            var p = s[0].Game.Players[1];
            float before = p.Run.DamageTaken;  // health alone hides hits (the test player regenerates fast)
            int meleeShots = 0;
            Run(s, dt, 5, null, () =>
            {
                if (brute != null && s[0].Game.Enemies.ContainsKey(brute.Id))
                    p.Pos = brute.Pos + new V2(brute.Radius, 0f);
                // A melee enemy's fire timer is parked at 99 s the first time it comes up, so it never fires
                foreach (var e in s[0].Game.Enemies.Values)
                    // (it ticks down at most ~2.5 s per second, and is re-parked if it ever runs out)
                    if (e.Def.Melee && e.T > 3f && e.SpawnT <= 0f && e.FireT < 99f - e.T * 2.5f)
                        meleeShots++;
            });
            Console.WriteLine("  brute contact: found {0}, damage taken {1:0}", brute != null, p.Run.DamageTaken - before);
            Check(brute != null && p.Run.DamageTaken - before >= 24f, "melee enemies hurt you when they touch you");
            Check(meleeShots == 0, "melee enemies don't shoot");
            s[0].Leave(""); s[1].Leave("");
        }

        // Lungers wind up and leap (seen on the client).
        {
            var s = StartScripted(dt, 6, 0);
            s[0].Game.Bot = s[1].Game.Bot = false;  // hold fire so the lungers reach us
            Run(s, dt, 6, () => s[0].Game.State == MatchState.Fighting);
            // Waves are random, so make sure there are lungers to watch.
            var spawn = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int k = 0; k < 3; k++)
                spawn.Invoke(s[0].Game, new object[] { EnemyType.Lunger, new V2(300f + k * 400f, 120f), 0.5f, 0, false });
            bool windup = false, leap = false;
            Run(s, dt, 40, () => windup && leap, () =>
            {
                foreach (var e in s[1].Game.Enemies.Values)
                    if (e.Type == EnemyType.Lunger)
                    {
                        windup |= e.Phase == 1;
                        leap |= e.Phase == 2;
                    }
                foreach (var p in s[0].Game.Players.Values)
                    p.InvulnT = 1f;
            });
            Check(windup && leap, "lungers telegraph, then leap (seen on client)");
            s[0].Leave(""); s[1].Leave("");
        }
    }

    // Waves 11-13: the new enemy types and elites show up on the client, in sync. Which types a run's waves bring is a weighted
    // draw, so one run can miss one: up to three runs, each on its own seed, until they've brought them all.
    static void LateGameEnemies(float dt)
    {
        var wanted = new[] { EnemyType.Sniper, EnemyType.Spinner, EnemyType.Mortar, EnemyType.Shielder };  // (the basic faction's shooters: BasicFaction.cs)
        var seen = new HashSet<EnemyType>();
        bool eliteSeen = false;
        int ghosts = 0;
        for (int run = 0; run < 3 && (run == 0 || !eliteSeen || !wanted.All(seen.Contains)); run++)
        {
            Game.SeedForTests(1101 + run);
            var s = StartTeam(dt, 11, damage: 6);
            int frame = 0;
            Run(s, dt, 120, () => s[0].Game.Wave >= 16 || s[0].Game.State == MatchState.GameOver, () =>
            {
                foreach (var e in s[1].Game.Enemies.Values)
                {
                    seen.Add(e.Type);
                    eliteSeen |= e.Elite;
                }
                if (++frame % 60 == 0)
                {
                    for (int k = 0; k < 5; k++) { Nap(2); s[1].Poll(); }
                    ghosts += Ghosts(s);
                }
            });
            Console.WriteLine("  run {0} reached wave {1}; the client has seen: {2}; elite seen: {3}", run + 1, s[0].Game.Wave, string.Join(", ", seen), eliteSeen);
            s[0].Leave("");
            s[1].Leave("");
        }
        foreach (var t in wanted)
            Check(seen.Contains(t), "new enemy shows up on the client: " + t);
        Check(eliteSeen, "elite enemies appear from wave 12");
        Check(ghosts == 0, "late-game waves stay in sync (mortar bursts, splits)");
    }

    // Spinners spray in bursts with breathers in between (they used to spray nonstop).
    static void SpinnerTest(float dt)
    {
        var s = StartScripted(dt, 6, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 6, () => s[0].Game.State == MatchState.Fighting);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var spinner = (Enemy)spawn.Invoke(s[0].Game, new object[] { EnemyType.Spinner, new V2(800f, 300f), 0.3f, 0, false });
        var seen = new HashSet<int>();
        var shotTimes = new List<float>();
        float t = 0f;
        bool clientBursting = false, clientResting = false;
        Run(s, dt, 10, null, () =>
        {
            t += dt;
            foreach (var e in s[0].Game.Enemies.Values)
                if (e != spinner) e.Hp = 0f;  // only the spinner's bullets
            foreach (var p in s[0].Game.Players.Values) p.InvulnT = 1f;
            foreach (var b in s[0].Game.Bullets.Values)
                if (b.Source == EnemyType.Spinner && seen.Add(b.Id))
                    shotTimes.Add(t);
            var ce = Find(s[1], EnemyType.Spinner);
            if (ce != null && !s[1].Game.IsSpawning(ce))
            {
                clientBursting |= ce.Phase == 1;
                clientResting |= ce.Phase == 0;
            }
        });
        float longestGap = 0f;
        int bursts = shotTimes.Count > 0 ? 1 : 0;
        for (int i = 1; i < shotTimes.Count; i++)
        {
            float gap = shotTimes[i] - shotTimes[i - 1];
            longestGap = Math.Max(longestGap, gap);
            if (gap > 1f) bursts++;
        }
        float perSecond = shotTimes.Count / 10f;
        Console.WriteLine("  spinner: {0} bullets in 10 s ({1:0.0}/s, was ~27/s+), {2} bursts, longest gap {3:0.0}s, client saw burst {4} / rest {5}",
            shotTimes.Count, perSecond, bursts, longestGap, clientBursting, clientResting);
        Check(bursts >= 2 && longestGap > 1.5f && perSecond < 20f, "Spinners fire in bursts with pauses between");
        Check(clientBursting && clientResting, "clients see when a Spinner is bursting");
        s[0].Leave(""); s[1].Leave("");
    }

    // Shielders' shields wear down: blocked hits crack them and they crumble on their own, then shatter.
    static void ShielderTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var s = StartScripted(dt, 9, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 6, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var me = g.Players[1];
        Action Others = () => { foreach (var e in g.Enemies.Values) if (e.Type != EnemyType.Shielder) e.Hp = 0f; foreach (var p in g.Players.Values) p.InvulnT = 1f; };

        // Shoot its shield from the front: it cracks, then shatters, and then shots get through.
        var sh = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Shielder, new V2(800f, 300f), 0.1f, 0, false });
        me.Pos = new V2(800f, 600f);
        var phases = new List<byte>();
        float hpBefore = 0f; bool clientBroken = false;
        Run(s, dt, 8f, () => sh.Phase >= Game.ShieldBroken, () =>
        {
            Others();
            me.Pos = new V2(800f, 600f);
            sh.Pos = new V2(800f, 300f);
            if (phases.Count == 0 || phases[phases.Count - 1] != sh.Phase) phases.Add(sh.Phase);
            hpBefore = sh.Hp;
            shoot.Invoke(g, new object[] { Defs.DpsShot, sh.Pos + new V2(0f, 60f), new V2(0f, -900f), 0f, 1f, 12f, 1, false, 0f });
        });
        Run(s, dt, 0.3f, null, () => { Others(); me.Pos = new V2(800f, 600f); sh.Pos = new V2(800f, 300f); });
        var ce = Find(s[1], EnemyType.Shielder);
        clientBroken = ce != null && ce.Phase >= Game.ShieldBroken;
        float hpAt = sh.Hp;
        Run(s, dt, 1f, null, () =>
        {
            Others(); me.Pos = new V2(800f, 600f); sh.Pos = new V2(800f, 300f);
            shoot.Invoke(g, new object[] { Defs.DpsShot, sh.Pos + new V2(0f, 60f), new V2(0f, -900f), 0f, 1f, 12f, 1, false, 0f });
        });
        Console.WriteLine("  shielder: shield steps {0}, health while blocking {1:0} -> after it broke {2:0}, client saw it break {3}",
            string.Join(">", phases), hpBefore, sh.Hp, clientBroken);
        Check(phases.Count >= 4 && phases[0] == 0 && sh.Phase >= Game.ShieldBroken && clientBroken, "blocked shots crack a Shielder's shield until it shatters (seen on client)");
        Check(sh.Hp < hpAt, "once the shield is gone, shots from the front hurt it");

        // Left alone, a shield crumbles by itself.
        sh.Hp = 0f;
        var sh2 = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Shielder, new V2(800f, 300f), 0.1f, 0, false });
        Run(s, dt, 10f, null, () => { Others(); me.Pos = new V2(200f, 800f); });
        Console.WriteLine("  shielder left alone 10 s: shield step {0}", sh2.Phase);
        Check(sh2.Phase >= 1 && sh2.Phase < Game.ShieldBroken, "a Shielder's shield cracks over time on its own");
        s[0].Leave(""); s[1].Leave("");
    }

    /// Waves 25-50: the six new bosses' mechanics, victory and endless mode.
    static void LateWaves(float dt)
    {
        foreach (int wave in new[] { 25, 30, 35, 40, 45, 50 })
        {
            var s = StartTeam(dt, wave, damage: 20);
            Run(s, dt, 10, () => BossAlive(s[0]));
            EnemyType boss = EnemyType.Grunt;
            foreach (var e in s[0].Game.Enemies.Values)
                if (e.Def.IsBoss)
                    boss = e.Type;
            bool mechanic = false, devourerHealed = false;
            float hungryHp = -1f;
            byte eclipsePhase = 0;
            int ghosts = 0, frame = 0;
            var ghostKinds = new List<string>();  // bullets the client has and the host doesn't, for the log
            // The Eclipse's five phases are checked one by one in its own test (eclipse); here the simple bots (they walk
            // in circles, so they can't hide from its flashes or keep to the light) can't be killed, and it starts at 30%
            // so the fight fits the time limit, still changing phase through the Umbra, Last Light and Totality.
            var eclipse = Find(s[0], EnemyType.Eclipse);
            if (eclipse != null)
            {
                eclipse.Hp = eclipse.MaxHp * 0.3f;
                foreach (var p in s[0].Game.Players.Values)
                    s[0].Game.DevSetGod(p.Id, true);
            }
            // The Duelist's own test (duelist, in features) checks its phases; here the simple bots lose to it at wave 30 (a run on main showed a
            // game over in Nov 2026), so they can't be killed either: this checks its decoys reach the client and it can be beaten.
            if (Find(s[0], EnemyType.Duelist) != null)
                foreach (var p in s[0].Game.Players.Values)
                    s[0].Game.DevSetGod(p.Id, true);
            // The Devourer likewise: since Deployable Turret replaced Artillery Assault as the DPS Soldier's default ultimate, the simple
            // bots die to it or run out of time (Nov 2026); its own test (devourer) checks the phases, this that it can be beaten.
            if (Find(s[0], EnemyType.Devourer) != null)
                foreach (var p in s[0].Game.Players.Values)
                    s[0].Game.DevSetGod(p.Id, true);
            // The Lich and the Storm Herald too (owner, Nov 2026): one fight from a fixed start is a coin flip for the simple bots that any
            // change to the game can turn (the Tank Soldier's Barrier holding enemies out did); their own tests (lich, herald) check the phases.
            if (Find(s[0], EnemyType.Lich) != null || Find(s[0], EnemyType.StormHerald) != null)
                foreach (var p in s[0].Game.Players.Values)
                    s[0].Game.DevSetGod(p.Id, true);
            // No time limit to speak of (owner, Nov 2026: the fights only have to be passable): 3600 s is just a cap so a stuck fight
            // still ends the test. The simple bots are slow against the long ones (the Devourer took ~330 s on a fast seed).
            Run(s, dt, 3600, () => !BossAlive(s[0]) && s[0].Game.State != MatchState.Fighting || s[0].Game.State == MatchState.GameOver, () =>
            {
                var cb = Find(s[1], boss);
                switch (boss)
                {
                    case EnemyType.Colossus: mechanic |= cb?.Colossus != null && cb.Colossus.Rings.Count > 0; break;  // its stomp rings (Colossus.cs)
                    case EnemyType.Duelist: mechanic |= Find(s[1], EnemyType.Decoy) != null; break;
                    case EnemyType.Lich:
                    {
                        var ph = Find(s[0], EnemyType.Phylactery);
                        if (cb != null && cb.Phase == 1 && ph != null)
                        {
                            mechanic = true;
                            ph.Hp = 0f;  // the bots only shoot the nearest enemy, so break it for them
                        }
                        break;
                    }
                    case EnemyType.StormHerald: mechanic |= s[1].Game.Hazards.Count > 0; break;
                    case EnemyType.Devourer:
                    {
                        var hb = Find(s[0], EnemyType.Devourer);
                        if (hb != null && Game.Hungry(hb))
                        {
                            mechanic = true;
                            if (hungryHp < 0f)
                                hungryHp = hb.Hp;
                            else if (hb.Hp > hungryHp + 1f)
                                devourerHealed = true;
                        }
                        else
                        {
                            hungryHp = -1f;
                            // Hungry is its third turn and only its first phase has it: whether the bots had cut it past that phase by then was luck (on
                            // main too, Jan 2027), so it can't leave the phase until it has been seen to heal from their shots.
                            if (hb != null && !devourerHealed)
                                hb.Hp = Math.Max(hb.Hp, hb.MaxHp * 0.9f);
                        }
                        break;
                    }
                    case EnemyType.Eclipse:
                        if (cb != null)
                            eclipsePhase = Math.Max(eclipsePhase, cb.Phase);
                        mechanic = eclipsePhase >= 2;  // reached the Umbra (Eclipse.cs: Phase is its phase)
                        break;
                }
                if (++frame % 60 == 0)
                    for (int k = 0; k < 5; k++) { Nap(2); s[1].Poll(); }
                if (frame % 10 == 0)
                {
                    int g = Ghosts(s);
                    if (g > 0)
                        foreach (var b in s[1].Game.Bullets.Values)
                            if (IsGhost(s, b))
                                ghostKinds.Add(b.Kind + (b.Source != EnemyType.Grunt ? " from " + b.Source : "") + " life " + b.Life.ToString("0.00") + " at frame " + frame);
                    ghosts += g;
                }
            });
            bool dead = !BossAlive(s[0]) && s[0].Game.State != MatchState.GameOver;
            string name = Defs.Get(boss).Name;
            Console.WriteLine("  wave {0}: {1} defeated {2}, mechanic seen {3}, state {4}, ghost bullets {5}{6}", wave, name, dead, mechanic, s[0].Game.State, ghosts,
                ghostKinds.Count > 0 ? " (" + string.Join("; ", ghostKinds.Take(6)) + ")" : "");
            Check(dead && mechanic && ghosts == 0 && (boss != EnemyType.Devourer || devourerHealed),
                "wave " + wave + " boss " + name + " works (its mechanic shows on the client) and can be beaten");
            if (wave == 50)
            {
                Run(s, dt, 1);
                Check(s[0].Game.State == MatchState.Victory && s[1].Game.State == MatchState.Victory, "beating The Eclipse at wave 50 wins the game on both screens");
                s[0].Game.ContinueEndless();
                Run(s, dt, Game.AutoReadyCountdown + 8f, () => s[1].Game.Wave > 50 && s[1].Game.State == MatchState.Fighting);
                Check(s[1].Game.Endless && s[1].Game.Wave == 51, "endless mode carries on past wave 50");
                s[0].Leave(""); s[1].Leave("");
                continue;
            }
            s[0].Leave(""); s[1].Leave("");
        }
    }
}
