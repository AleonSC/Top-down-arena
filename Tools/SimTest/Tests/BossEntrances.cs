using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

static partial class Program
{
    /// Each boss's entrance (Core/BossEntrances.cs): alone, can't be hurt, at its own length, seen by a client; the Reapers a beat apart.
    static void BossEntrancesTest(float dt)
    {
        var hit = typeof(Game).GetMethod("HurtEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var seen = new HashSet<EnemyType>();
        for (int wave = 5; wave <= 50; wave += 5)
        {
            var s = StartScripted(dt, wave, 0);
            var g = s[0].Game; var cg = s[1].Game;
            g.Bot = false; cg.Bot = false;
            Run(s, dt, 15f, () => g.Enemies.Values.Any(e => e.Def.IsBoss));
            var boss = g.Enemies.Values.FirstOrDefault(e => e.Def.IsBoss);
            Check(boss != null, "wave " + wave + "'s boss comes");
            if (boss == null)
                continue;
            seen.Add(boss.Type);
            float whole = Game.EntranceTime(boss.Type), held = 0f, twinAt = -1f;
            bool alone = true, clientSaw = false, clientSize = true, hurt = false, moved = false;
            V2 at = boss.Pos;
            Run(s, dt, 6f, () => boss.SpawnT <= 0f, () =>
            {
                held += dt;
                if (boss.SpawnT <= 0f)
                    return;
                foreach (var e in g.Enemies.Values)
                {
                    if (e != boss && Game.IsTwin(e.Type) && twinAt < 0f)
                        twinAt = held;
                    alone &= e == boss || Game.IsTwin(e.Type);
                }
                hit.Invoke(g, new object[] { boss, 50f, 1 });
                g.Bullets.Clear();
                hurt |= boss.Hp < boss.MaxHp; moved |= boss.Pos.DistanceTo(at) > 1f;
                Enemy c;
                if (cg.Enemies.TryGetValue(boss.Id, out c) && c.Type == boss.Type)
                {
                    clientSaw |= cg.IsSpawning(c); clientSize &= Math.Abs(c.Radius - boss.Radius) < 0.5f;
                }
            });
            float now = boss.Radius;
            Run(s, dt, 0.2f);
            string who = boss.Def.Name + ": ";
            Check(Math.Abs(held - whole) < 0.15f, who + "its entrance lasts " + whole + " s (" + held.ToString("0.00") + ")");
            Check(alone, who + "nothing else comes in during it");
            Check(!hurt && !moved, who + "it can't be hurt, and stands still");
            Check(clientSaw && clientSize, who + "a client sees it coming in, as big as on the host");
            Check(boss.Type == EnemyType.Singularity || Math.Abs(boss.Radius - now) < 0.5f, who + "as big at the end of it as when it starts to fight");
            if (boss.Type == EnemyType.ReaperOfDusk)
                Check(twinAt > 0f && Math.Abs(twinAt - Game.TwinBeat) < 0.15f, "the second Reaper comes a beat after the first (" + twinAt.ToString("0.00") + " s)");
            foreach (var x in s)
                x.Leave("");
        }
        Check(seen.Count >= 10, "all ten bosses seen: " + string.Join(", ", seen));
        Check(Game.BeamBackDelay + Game.BeamMoveAt > 3.3f, "nobody is beamed back before the longest fall is over");
    }
}
