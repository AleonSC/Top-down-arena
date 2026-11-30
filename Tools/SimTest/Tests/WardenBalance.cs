using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Warden's Campaign approach as a duo of Good bots plays it: each shown wave 1-10 (the track's waves count twice in
// the Campaign, so this keys by Game.ShownWave), its fighting time, the damage taken as a share of max health, downs, and
// the top sources of that damage (RunBreakdown.Taken). Stops at the Warden fight. Run: run.sh 1 1 wardenbal [runs] [first seed]
partial class Program
{
    class WardenWave
    {
        public float Length, Taken;
        public int Downs, Runs;
        public readonly Dictionary<string, float> From = new Dictionary<string, float>();
    }

    static void WardenBalanceReport(float dt, int runs, int seed0)
    {
        var all = new Dictionary<int, WardenWave>();
        var endings = new List<string>();
        bool keepLong = Game.LongRunDefault, keepQuick = Session.QuickDefault;
        Game.LongRunDefault = true;  // the Campaign's 100 waves (a report doesn't get a test's defaults: Program.Seeded)
        Session.QuickDefault = false;  // ...and not Quick Play, a new profile's default mode
        for (int r = 0; r < runs; r++)
        {
            int seed = seed0 + r;
            Game.SeedForTests(seed);
            var host = new Session { AutoStart = 2, StartWave = 1 };
            int port = nextPort++;
            host.Host(port, "A", Role.Tank, 0);
            host.Diff.Set(DiffKnob.Campaign, 1f);  // (the test runner turns the campaign buildup off; the lessons are part of it)
            var c = new Session();
            c.Join("127.0.0.1", port, "B", Role.Dps, 0);
            WaitForGame(host, c, dt);
            var g = host.Game;
            foreach (var ses in new[] { host, c }) { ses.Game.Bot = true; ses.Game.BotLevel = BotSkill.Good; ses.Game.BotRerolls = false; }  // (after the start: a bot host before it plays the old run)
            int shown = -1;
            var taken0 = new Dictionary<int, float>();
            var downs0 = new Dictionary<int, int>();
            var src0 = new Dictionary<string, float>();
            WardenWave cur = null;
            float idle = 0f;
            Action close = () =>
            {
                if (cur == null) return;
                cur.Taken += g.Players.Values.Average(p => 100f * (p.Run.DamageTaken - taken0[p.Id]) / Math.Max(1f, p.MaxHp));
                cur.Downs += g.Players.Values.Sum(p => p.Run.Downs - downs0[p.Id]);
                foreach (var kv in Sources(g))
                {
                    float before;
                    src0.TryGetValue(kv.Key, out before);
                    float d = (kv.Value - before) / g.Players.Count;
                    if (d > 0.5f) { float had; cur.From.TryGetValue(kv.Key, out had); cur.From[kv.Key] = had + d; }
                }
                cur.Runs++;
                cur = null;
            };
            int f;
            for (f = 0; f < 60 * 60 * 40 && g.State != MatchState.GameOver && g.State != MatchState.Victory && !g.BossNow && !g.BossSlot && g.ShownWave <= 10; f++)
            {
                Step(host, dt); Step(c, dt);
                foreach (var p in g.Players.Values) { p.PendingMods = p.PendingCards = 0; }
                idle = g.State == MatchState.Fighting && g.Foes() == 0 ? idle + dt : 0f;
                if (idle > 20f)  // (bots stuck on a crate going for a chest: take it for them, as ArenaBalance does)
                {
                    foreach (var pr in g.Props.Values.Where(pr => pr.Kind == PropKind.Chest).ToList()) g.Props.Remove(pr.Id);
                    g.Loots.Clear();
                    idle = 0f;
                }
                bool fighting = g.State == MatchState.Fighting && !g.InRoom;
                if (fighting && g.ShownWave != shown)
                {
                    close();
                    shown = g.ShownWave;
                    if (!all.TryGetValue(shown, out cur)) cur = all[shown] = new WardenWave();
                    foreach (var p in g.Players.Values) { taken0[p.Id] = p.Run.DamageTaken; downs0[p.Id] = p.Run.Downs; }
                    src0 = Sources(g);
                }
                if (fighting && cur != null)
                    cur.Length += dt;
            }
            close();
            endings.Add("seed " + seed + ": " +  (g.BossNow || g.BossSlot ? "reached the Warden" : g.State + " at wave " + g.ShownWave));
            host.Leave(""); c.Leave("");
        }
        Game.LongRunDefault = keepLong;
        Session.QuickDefault = keepQuick;
        Console.WriteLine("  Good bot duo, the Campaign's waves 1-10 (" + string.Join("; ", endings) + ")");
        Console.WriteLine("  wave | length s | dmg taken % max HP | downs | top damage sources (% max HP)");
        foreach (var kv in all.OrderBy(k => k.Key))
        {
            var w = kv.Value;
            int n = Math.Max(1, w.Runs);
            var top = w.From.OrderByDescending(x => x.Value).Take(3).Select(x => x.Key + " " + (x.Value / n).ToString("0"));
            Console.WriteLine("  {0,4} | {1,8:0} | {2,18:0} | {3,5} | {4}", kv.Key, w.Length / n, w.Taken / n, w.Downs, string.Join(", ", top));
        }
    }

    /// Damage taken by source, summed over the players, as a share of each one's max health (RunBreakdown.Taken).
    static Dictionary<string, float> Sources(Game g)
    {
        var d = new Dictionary<string, float>();
        foreach (var p in g.Players.Values)
            foreach (var kv in p.Run.Br.Taken)
            {
                float had;
                d.TryGetValue(kv.Key, out had);
                d[kv.Key] = had + 100f * kv.Value / Math.Max(1f, p.MaxHp);
            }
        return d;
    }
}
