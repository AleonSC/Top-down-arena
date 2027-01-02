using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The test team (Docs/TestTeam.md): three smart Soldier bots that play the fight instead of a script.
//   Tank:   Scattergun, Barrier, Fortress
//   DPS:    Twin Pistols, Poison Dart, Attack Helicopter
//   Healer: Mender's Bow, Adrenaline Shot, Lifeline
// No perks, no buffs, no difficulty changes. They take level-up cards as they play, and a run started late gets the
// cards a team typically has by then (BossLab.TypicalPicks). God mode only when a test asks for it.
static partial class Program
{
    /// One seat of the test team: role, then the lobby's weapon, 1st ability and Ultimate-row keys (Soldier).
    struct TeamSeat { public Role Role; public int Weapon, Ability, Ult; public string Name; }

    static readonly TeamSeat[] TeamSeats =
    {
        new TeamSeat { Role = Role.Tank, Weapon = 0, Ability = 0, Ult = 0, Name = "Tank" },     // Scattergun, Barrier, Fortress
        new TeamSeat { Role = Role.Dps, Weapon = 2, Ability = 0, Ult = 1, Name = "DPS" },       // Twin Pistols, Poison Dart, Attack Helicopter
        new TeamSeat { Role = Role.Healer, Weapon = 2, Ability = 1, Ult = 0, Name = "Healer" }, // Mender's Bow, Adrenaline Shot, Lifeline
    };

    /// Host sessions of test teams: Step leaves their Fortress domes standing (they're part of the play).
    static readonly HashSet<Session> teamHosts = new HashSet<Session>();

    /// Start a run at `wave` (a multiple of 5 starts at its boss) with the test team: s[0] hosts the Tank (player 1),
    /// s[1] the DPS (2), s[2] the Healer (3). `damage`: Hollow Points stacks (+20% damage each), only for a test that
    /// needs fights to end fast (a boss beaten within its time). `setup` runs on the host before anyone joins (difficulty knobs, mode).
    static Session[] StartTeam(float dt, int wave, Action<Session> setup = null, bool god = false, int damage = 0, BotSkill skill = BotSkill.Good, int seed = 1)
    {
        int port = nextPort++;
        var all = new Session[TeamSeats.Length];
        for (int i = 0; i < all.Length; i++)
        {
            var seat = TeamSeats[i];
            var s = i == 0 ? new Session { AutoStart = TeamSeats.Length, StartWave = wave % 5 == 0 ? -wave : wave } : new Session();
            s.Game.Bot = true;
            s.Game.BotLevel = skill;
            s.Game.BotRerolls = false;
            if (i == 0)
            {
                if (!s.Host(port, seat.Name, seat.Role, seat.Weapon, seat.Ability, Kit.Soldier, 0, seat.Ult))
                    Console.WriteLine("  HOST FAILED on port " + port + ": " + s.Status);
                s.Diff.Set(DiffKnob.Campaign, 0f);  // (the usual random waves, as StartScripted)
                s.Diff.Set(DiffKnob.EnemySpeed, 1f);
                setup?.Invoke(s);
                teamHosts.Add(s);
            }
            else
                s.Join("127.0.0.1", port, seat.Name, seat.Role, seat.Weapon, seat.Ability, Kit.Soldier, 0, seat.Ult);
            all[i] = s;
        }
        for (int i = 0; i < 400 && all.Any(x => x.Screen != AppScreen.Game); i++)
        {
            foreach (var x in all) Step(x, dt);
            Nap(2);
        }
        var g = all[0].Game;
        var rng = new Random(seed);
        int picks = BossLab.TypicalPicks(wave);
        foreach (var p in g.Players.Values.OrderBy(p => p.Id))
        {
            for (int k = 0; k < picks; k++)
            {
                var offer = Upgrades.RollOffer(rng, g.OfferFor(p), 1 + k);
                if (offer != null && offer.Length > 0)
                    g.GrantUpgrade(p.Id, offer[rng.Next(offer.Length)]);
            }
            if (god)
                g.DevSetGod(p.Id, true);
            if (damage > 0)
            {
                int hollow = Array.FindIndex(Upgrades.All, u => u.Name == "Hollow Points");
                for (int k = 0; k < damage; k++) g.GrantUpgrade(p.Id, hollow);
                g.DevSetStat(p.Id, Array.FindIndex(Game.StatFields, f => f.Name == "DmgMult"), 1f + 0.2f * damage);
            }
            g.DevHeal(p.Id);
        }
        return all;
    }

    /// End a test team's run (every session leaves).
    static void EndTeam(Session[] s)
    {
        teamHosts.Remove(s[0]);
        foreach (var x in s.Reverse())
            x.Leave("");
    }

    /// The team is set up as asked: three Soldiers with the chosen weapons, abilities and ultimates, on every game.
    static void TeamSetupTest(float dt)
    {
        var s = StartTeam(dt, 6);  // (a wave whose shooters put the Tank in danger: a good DPS clears wave 3 before its Barrier is ever needed)
        var g = s[0].Game;
        Func<int, string> kit = id =>
        {
            Player p; if (!g.Players.TryGetValue(id, out p)) return "-";
            return p.Kit + " " + p.Role + ": " + p.Weapon.Id + ", " + p.Slots[0].Id + ", " + p.Slots[Upgrades.UltSlot].Id;
        };
        Console.WriteLine("  team: " + string.Join(" | ", new[] { 1, 2, 3 }.Select(kit)));
        Func<Game, int, Role, WeaponId, AbilityId, AbilityId, bool> has = (gm, id, role, w, a, u) =>
        {
            Player p;
            return gm.Players.TryGetValue(id, out p) && p.Kit == Kit.Soldier && p.Role == role && p.Weapon.Id == w && p.Slots[0].Id == a && p.Slots[Upgrades.UltSlot].Id == u;
        };
        foreach (var x in s)
        {
            var gm = x.Game;
            Check(gm.Players.Count == 3
                && has(gm, 1, Role.Tank, WeaponId.Scattergun, AbilityId.Barrier, AbilityId.Fortress)
                && has(gm, 2, Role.Dps, WeaponId.TwinPistols, AbilityId.PoisonDart, AbilityId.AttackHelicopter)
                && has(gm, 3, Role.Healer, WeaponId.MendersBow, AbilityId.Adrenaline, AbilityId.Lifeline),
                "test team on " + (x.IsHost ? "the host" : "a client") + ": Tank (Scattergun, Barrier, Fortress), DPS (Twin Pistols, Poison Dart, Attack Helicopter), Healer (Mender's Bow, Adrenaline Shot, Lifeline)");
        }
        Check(g.Players.Values.All(p => p.Perks == null || p.Perks.Length == 0), "test team: no perks");
        // They play: a minute of wave 6 and everyone has shot, cast their ability, and the Healer has healed.
        Run(s, dt, 60f);
        // The Tank keeps its Barrier for danger, and a calm minute may bring none: they play on (at most a minute more) until everyone has cast.
        Run(s, dt, 60f, () => g.Players.Values.All(p => p.Run.AbilitiesUsed > 0));
        var ps = g.Players.Values.OrderBy(p => p.Id).ToList();
        Console.WriteLine("  after 60-120 s: kills {0}, abilities {1}, healing {2:0}, downs {3}, levels {4}", ps.Sum(p => p.Run.Kills), string.Join("/", ps.Select(p => p.Run.AbilitiesUsed)),
            ps[2].Run.HealingDone, string.Join("/", ps.Select(p => p.Run.Downs)), string.Join("/", ps.Select(p => p.Level)));
        Check(ps.All(p => p.Run.AbilitiesUsed > 0), "test team: every bot casts its ability");
        Check(ps.Any(p => p.Taken.Count > 0) || ps.All(p => p.Level == 1), "test team: bots take their level-up cards");
        EndTeam(s);
    }

    /// The test team against every boss: a report of how each fight goes (outcome, time, boss health left, downs).
    static void TeamBossesReport(float dt)
    {
        foreach (int wave in BossLab.BossWaves)
        {
            var s = StartTeam(dt, wave);
            var g = s[0].Game;
            string boss = "";
            float fight = 0f, maxHp = 0f, hp = 0f;
            bool seen = false, won = false;
            Run(s, dt, 300f, () =>
            {
                float h = 0f, m = 0f;
                foreach (var e in g.Enemies.Values) if (e.Def.IsBoss) { h += Math.Max(0f, e.Hp); m += e.MaxHp; if (boss == "") boss = e.Def.Name; }
                if (m > 0f) { seen = true; maxHp = Math.Max(maxHp, m); hp = h; }
                if (seen) fight += 1f / 60f;
                won = seen && (m == 0f || g.State == MatchState.Intermission);
                if (won) hp = 0f;
                return g.State == MatchState.GameOver || won;
            });
            var ps = g.Players.Values.OrderBy(p => p.Id).ToList();
            string outcome = g.State == MatchState.GameOver ? "LOST" : won ? "won" : "timeout";
            Console.WriteLine("  wave {0,2} {1,-16} {2,-7} {3,5:0}s  boss hp left {4,3:0}%  downs {5}  taken {7}  abilities {6}", wave, boss, outcome, fight,
                maxHp > 0f ? 100f * hp / maxHp : 100f, string.Join("/", ps.Select(p => p.Run.Downs)), string.Join("/", ps.Select(p => p.Run.AbilitiesUsed)),
                string.Join("/", ps.Select(p => p.Run.DamageTaken.ToString("0"))));
            EndTeam(s);
        }
    }
}
