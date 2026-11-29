using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The bot benchmark (Docs/BotAi.md): smart bots fight every boss in Quick Play fights with fixed seeds, and one table
// says how well they did, so a bot change can be measured against the last run (same arguments, same seeds).
// run.sh 1 1 botbench [runs] [wave] [skill 1-3] [team: trio | mix | seats...]
//   trio (default): T/S/0 D/S/0 H/M/1.   mix: every run a different class in each seat (all eight classes come round).
static partial class Program
{
    static void BotBenchReport(string[] args)
    {
        int runs = Arg(args, 3, 4);
        int wave = Arg(args, 4, 20);
        var skill = (BotSkill)Arg(args, 5, 2);
        string only = args.FirstOrDefault(a => a.StartsWith("only="));  // only=<boss name start>: one boss (quick checks)
        args = args.Where(a => !a.StartsWith("only=")).ToArray();
        string team = args.Length > 6 ? args[6] : "trio";
        var kits = Classes.All.Select(c => c.Name).ToArray();
        Func<int, string[]> seatsFor = run =>
        {
            if (team == "mix")
                return new[] { "T/" + kits[run % kits.Length] + "/0", "D/" + kits[(run + 3) % kits.Length] + "/0", "H/" + kits[(run + 5) % kits.Length] + "/0" };
            if (team == "trio")
                return new[] { "T/S/0", "D/S/0", "H/M/1" };
            return args.Skip(6).ToArray();
        };
        Console.WriteLine("  Bot benchmark: {0} bots, Quick Play fights after wave {1}, {2} run(s) a boss, team {3}", skill, wave, runs, team == "mix" || team == "trio" ? team : string.Join(" ", seatsFor(0)));
        Console.WriteLine("  {0,-16} {1,6} {2,7} {3,6} {4,6} {5,7} {6,6} {7,6} {8,6} {9,6} {10,5} {11,5}  {12}", "boss", "won", "fight", "HP%", "downs", "taken", "dps", "dodge", "parry", "alt", "fire", "@boss", "hurt most by");
        int wonAll = 0, fights = 0, downsAll = 0;
        float leftAll = 0f, takenAll = 0f, timeAll = 0f;
        foreach (var boss in Defs.Bosses)
        {
            if (only != null && !Defs.Get(boss).Name.Replace("The ", "").StartsWith(only.Substring(5), StringComparison.OrdinalIgnoreCase))
                continue;
            int won = 0, downs = 0, dodges = 0, parries = 0, alts = 0;
            float up = 0f, fire = 0f, bossFire = 0f;
            float time = 0f, left = 0f, taken = 0f, dps = 0f;
            var from = new Dictionary<string, float>();
            for (int run = 0; run < runs; run++)
            {
                var lab = LabFight(wave, skill, seatsFor(run), 3000 + run * 11 + (int)boss, boss);
                if (lab.Outcome == LabOutcome.Won) won++;
                time += lab.FightTime;
                left += lab.BossHpFrac;
                dps += lab.TeamBossDps;
                foreach (var st in lab.Stats.Values)
                {
                    downs += st.Downs;
                    taken += st.DamageTaken;
                    foreach (var kv in st.TakenFrom)
                    {
                        float had; from.TryGetValue(kv.Key, out had); from[kv.Key] = had + kv.Value;
                    }
                }
                foreach (var g in new[] { lab.Host.Game }.Concat(lab.Clients.Select(c => c.Game)))
                {
                    dodges += g.BotDodges; parries += g.BotParries; alts += g.BotAltPresses;
                    up += g.BotUpT; fire += g.BotFireT; bossFire += g.BotBossFireT;
                }
                lab.Stop();
            }
            string worst = string.Join(", ", from.OrderByDescending(kv => kv.Value).Take(2).Select(kv => kv.Key + " " + (int)(kv.Value / Math.Max(1f, taken) * 100f) + "%"));
            Console.WriteLine("  {0,-16} {1,6} {2,6:0}s {3,5:0}% {4,6:0.0} {5,7:0} {6,6:0} {7,6:0} {8,6:0} {9,6:0} {10,4:0}% {11,4:0}%  {12}", Defs.Get(boss).Name, won + "/" + runs, time / runs, left / runs * 100f,
                (float)downs / runs, taken / runs, dps / runs, (float)dodges / runs, (float)parries / runs, (float)alts / runs, fire / Math.Max(1f, up) * 100f, bossFire / Math.Max(1f, up) * 100f, worst);
            wonAll += won; fights += runs; downsAll += downs; leftAll += left; takenAll += taken; timeAll += time;
        }
        // The one line to compare: wins first, then boss health left, then downs.
        Console.WriteLine("  SCORE: won {0}/{1} ({2:0}%), boss HP left {3:0.0}%, downs/fight {4:0.00}, taken/fight {5:0}, fight {6:0}s",
            wonAll, fights, 100f * wonAll / Math.Max(1, fights), leftAll / Math.Max(1, fights) * 100f, (float)downsAll / Math.Max(1, fights), takenAll / Math.Max(1, fights), timeAll / Math.Max(1, fights));
    }

    /// The weapons whose Alt the smart bot never presses (WeaponDef.BotAlt null), for Docs/BotAi.md step 2.
    static void BotAltsReport()
    {
        var none = Defs.Weapons.Where(w => w != null && w.BotAlt == null).Select(w => w.Id + " (" + w.Name + ")").ToList();
        Console.WriteLine("  {0} weapons with no bot Alt rule:", none.Count);
        foreach (var n in none)
            Console.WriteLine("    " + n);
    }
}
