using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// How fast a run brings new enemies (Approaches.cs lessons; owner Jan 2: wave 2 had bottles, Riot Shields and Guards at once): Quick Play's
// first ten waves teach the boss's faction one enemy at a time, as the Campaign's do, and a room's faction spots only hold enemies already met.
static partial class Program
{
    static void EnemyRampTest()
    {
        var np = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var build = typeof(Game).GetMethod("BuildWave", np);
        var singles = typeof(Game).GetField("spawnQueue", np);
        var squads = typeof(Game).GetField("squadQueue", np);
        var tooMany = new List<string>();
        var early = new List<string>();
        var unlisted = new List<string>();
        var roomEarly = new List<string>();
        int late = 0;
        foreach (bool quick in new[] { true, false })
            foreach (var f in Approaches.All)
            {
                if (!quick && f.Boss != EnemyType.Warden)
                    continue;  // (the Campaign's first ten waves are the Warden's)
                var met = new HashSet<EnemyType>();
                string line = "";
                for (int n = 1; n <= 10; n++)
                {
                    var drawn = new HashSet<EnemyType>();
                    var all = new List<EnemyType>();
                    var fresh = new List<EnemyType>();
                    Game g = null;
                    for (int r = 0; r < 8; r++)
                    {
                        Game.SeedForTests(900 * n + r);
                        g = new Session().Game;
                        g.Quick = quick;
                        g.QuickOrder = new[] { f.Boss, f.Boss };
                        g.LongRun = !quick;
                        g.Wave = quick ? n : (n + 1) / 2;
                        g.Leg = quick ? 0 : (n - 1) % 2;
                        build.Invoke(g, new object[] { g.Wave });
                        drawn.UnionWith((List<EnemyType>)singles.GetValue(g));
                        drawn.UnionWith(((List<SquadDef>)squads.GetValue(g)).SelectMany(q => q.Members));
                    }
                    g.FightTypes(g.Wave, quick ? 0 : n, all, fresh);
                    unlisted.AddRange(drawn.Where(t => !all.Contains(t)).Select(t => f.Boss + " " + n + ":" + t));
                    var added = drawn.Where(t => !met.Contains(t)).ToList();
                    met.UnionWith(drawn);
                    line += " " + n + ":" + string.Join("+", added);
                    // (Quick Play's wave 5 brings the set piece; waves 9 and 10 are the whole faction)
                    if (n != 5 && n < 9 && added.Count > 1)
                        tooMany.Add((quick ? "" : "Campaign ") + f.Boss + " " + n + ":" + string.Join("+", added));
                    if (n <= 4 && f.Boss == EnemyType.Warden && (drawn.Contains(EnemyType.RiotShield) || drawn.Contains(EnemyType.Turnkey) || drawn.Contains(EnemyType.Shiv)))
                        early.Add(n.ToString());

                    // A room placed after this wave: what its RANDOM and role spots turn into.
                    var roll = new DetRandom(77 + n);
                    var got = new HashSet<EnemyType>();
                    for (int k = 0; k < 60; k++)
                    {
                        EnemyType t;
                        g.SetSpawnPick(k % 2 == 0 ? SetSpawn.RandomAt(300, 300, 1) : SetSpawn.RoleAt((FactionRole)(k / 2 % FactionRoles.Count), 300, 300, 1), roll, out t);
                        got.Add(t);
                    }
                    roomEarly.AddRange(got.Where(t => !all.Contains(t) && !met.Contains(t)).Select(t => f.Boss + " " + n + ":" + t));
                    if (n == 1 && got.Count != 1)
                        roomEarly.Add(f.Boss + " 1: " + got.Count + " kinds");
                    if (n == 10)
                        late += got.Count;
                }
                Console.WriteLine("  {0,-9}{1,-13}{2}", quick ? "Quick" : "Campaign", f.Boss, line);
            }
        Check(tooMany.Count == 0, "no wave before the ninth brings two new enemies, but for the set piece's (" + string.Join(", ", tooMany) + ")");
        Check(early.Count == 0, "no Riot Shield, Turnkey or Shiv in the Warden's first four waves (" + string.Join(", ", early) + ")");
        Check(unlisted.Count == 0, "the next-wave list has everything those waves bring (" + string.Join(", ", unlisted.Take(8)) + ")");
        Check(roomEarly.Count == 0, "a room's RANDOM and role spots never bring an enemy before its wave: after wave 1 only the basic enemy (" + string.Join(", ", roomEarly.Take(8)) + ")");
        Check(late == 11 * FactionRoles.Count, "after wave 10 they hold every role again (" + late + " of " + 11 * FactionRoles.Count + ")");
        Check(Game.BottleFromWave == 6, "Rioters carry bottles from wave 6");

        // Quick Play past its first boss goes by reach, as before: no one-enemy waves late in a run.
        var later = new Session().Game;
        later.Quick = true;
        later.QuickOrder = new[] { EnemyType.HiveQueen, EnemyType.Warden };
        later.Wave = 11;
        Check(later.LessonNow(Approaches.For(EnemyType.Warden)) == null, "Quick Play's waves after the first boss have no lessons");
    }
}
