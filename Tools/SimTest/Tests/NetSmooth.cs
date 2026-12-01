using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// A guest's enemies between snapshots (Core/NetSmooth.cs): smooth over a jittery link, where easing toward the newest
// snapshot stopped and jumped (rubber banding), and in step with the host's in a real game.
static partial class Program
{
    static void NetSmoothTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        int port = nextPort++;
        var h = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, true, "Host", Role.Tank);
        var a = JoinAs(port, true, "Guest", Role.Dps);
        WaitForGame(h, a, dt);

        // 1. A live game over the loopback: the guest draws each enemy close to where the host has it.
        Run(new[] { h, a }, dt, 6f, () => a.Game.Enemies.Count >= 3);
        Run(new[] { h, a }, dt, 1.5f);
        float worst = 0f;
        int shared = 0;
        foreach (var e in a.Game.Enemies.Values)
        {
            Enemy he;
            if (!h.Game.Enemies.TryGetValue(e.Id, out he) || e.Pos.FartherThan(he.Pos, 300f))
                continue;
            shared++;
            worst = Math.Max(worst, e.Disp.DistanceTo(he.Pos));
        }
        Console.WriteLine("  live: {0} enemies on both screens, the farthest drawn {1:0} px from the host's (delay {2:0} ms)", shared, worst, a.Game.NetDelay * 1000f);
        Check(shared > 0 && worst < 90f, "a guest draws enemies close to where the host has them (no enemy left behind or at the origin)");

        // 2. A jittery link, played by hand: an enemy walking at 200 px/s, a snapshot every 50 ms of host time, arriving
        //    80-200 ms later (now and then two at once). Drawn every 1/60 s, it should keep walking: no frame standing still,
        //    no jump. The old easing toward the newest snapshot is measured on the same arrivals for comparison.
        var g = a.Game;
        g.Enemies.Clear();
        var note = typeof(Game).GetMethod("NoteSnapClock", flags);
        var notePos = typeof(Game).GetMethod("NoteNetPos", BindingFlags.NonPublic | BindingFlags.Static);
        var smooth = typeof(Game).GetMethod("NetSmoothEnemies", flags);
        typeof(Game).GetField("netOffset", flags).SetValue(g, float.NaN);
        var e1 = new Enemy { Id = 900001, Type = EnemyType.Grunt, Def = Defs.Get(EnemyType.Grunt), Pos = new V2(100f, 300f), Disp = new V2(100f, 300f), Hp = 10f };
        g.Enemies[e1.Id] = e1;
        var rng = new Random(7);
        const float speed = 200f, gap = Game.NetSnapGap, frame = 1f / 60f;
        var arrivals = new List<KeyValuePair<float, float>>();  // (local arrival time, host clock)
        float hostT = 50f;
        for (int i = 0; i < 160; i++, hostT += gap)
        {
            float late = 0.08f + (float)rng.NextDouble() * 0.12f;
            if (i % 17 == 0)
                late += 0.06f;  // a stall: this one and the next arrive together
            float at = hostT - 50f + late;
            if (arrivals.Count > 0)
                at = Math.Max(at, arrivals[arrivals.Count - 1].Key);  // (TCP: in order; a late one holds back those after it)
            arrivals.Add(new KeyValuePair<float, float>(at, hostT));
        }
        float local = 0f;
        int next = 0, stillNew = 0, stillOld = 0, jumpNew = 0, jumpOld = 0, frames = 0;
        V2 old = e1.Pos, prevNew = e1.Disp, prevOld = old;
        for (int f = 0; local < 7.5f; f++)
        {
            local += frame;
            while (next < arrivals.Count && arrivals[next].Key <= local)
            {
                float clock = arrivals[next].Value;
                var pos = new V2(100f + (clock - 50f) * speed, 300f);
                note.Invoke(g, new object[] { clock });
                e1.Pos = pos;
                notePos.Invoke(null, new object[] { e1, pos, clock, false });
                next++;
            }
            smooth.Invoke(g, new object[] { frame });
            old = old.FartherThan(e1.Pos, 600f) ? e1.Pos : V2.Lerp(old, e1.Pos, 1f - (float)Math.Exp(-18.0 * frame));  // (the old easing, Game.cs)
            if (local > 1f && local < 7f)  // (after the start, before the last snapshot)
            {
                frames++;
                float stepNew = e1.Disp.X - prevNew.X, stepOld = old.X - prevOld.X, want = speed * frame;
                if (stepNew < want * 0.3f) stillNew++;
                if (stepOld < want * 0.3f) stillOld++;
                if (stepNew > want * 2.5f) jumpNew++;
                if (stepOld > want * 2.5f) jumpOld++;
            }
            prevNew = e1.Disp; prevOld = old;
        }
        Console.WriteLine("  jittery link, {0} frames: smoothed {1} still / {2} jumps, the old easing {3} still / {4} jumps (delay {5:0} ms)",
            frames, stillNew, jumpNew, stillOld, jumpOld, g.NetDelay * 1000f);
        Check(stillNew <= frames / 50 && jumpNew == 0, "over a jittery link a guest's enemy keeps walking: no frame standing still, no jump");
        Check(stillOld > stillNew * 4 + 10, "(the old easing did stop and start on the same link)");
        Check(g.NetDelay > Game.NetDelayMin && g.NetDelay <= Game.NetDelayMax, "the delay grew with the jitter, within its limits");

        // 3. A portal jump or a new enemy: drawn where it is at once, no slide across the map.
        var e2 = new Enemy { Id = 900002, Type = EnemyType.Grunt, Def = Defs.Get(EnemyType.Grunt), Pos = new V2(400f, 400f), Hp = 10f };
        g.Enemies[e2.Id] = e2;
        notePos.Invoke(null, new object[] { e2, e2.Pos, hostT, true });
        notePos.Invoke(null, new object[] { e1, new V2(3000f, 300f), hostT + gap, false });
        e1.Pos = new V2(3000f, 300f);
        smooth.Invoke(g, new object[] { frame });
        Check(e2.Disp.DistanceTo(e2.Pos) < 1f && e1.Disp.DistanceTo(e1.Pos) < 1f, "a new enemy and one through a portal are drawn where they are, not slid there");

        // 4. A paused host (its clock stands still), then play again: the timeline starts over, no long hold.
        float resume = hostT + gap - 30f;  // (the clock is far behind ours after the pause)
        note.Invoke(g, new object[] { resume });
        notePos.Invoke(null, new object[] { e1, new V2(3010f, 300f), resume, false });
        e1.Pos = new V2(3010f, 300f);
        for (int i = 0; i < 12; i++)
            smooth.Invoke(g, new object[] { frame });
        Check(e1.Disp.DistanceTo(e1.Pos) < 12f, "after a pause the guest's enemies pick up at once (the timeline resets)");
        h.Leave(""); a.Leave("");
    }
}
