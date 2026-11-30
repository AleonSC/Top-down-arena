using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Warned red volleys (Core/RedVolley.cs): every boss's red aimed shots show a red lane RedWarnTime before they leave,
// along the lane they showed. The Warden has its own fan warning (suite `warden`); the Duelist's masquerade shot stays a guess.
static partial class Program
{
    static void RedVolleyTest(float dt)
    {
        int bossesFiring = 0, warned = 0, unwarned = 0, early = 0;
        var noWarn = new List<string>();
        for (int i = 0; i < Game.BossCycle.Length; i++)
        {
            var type = Game.BossCycle[i];
            if (type == EnemyType.Warden)
                continue;
            var s = StartBuffed(dt, 5 * (i + 1), 4);
            var g = s[0].Game;
            g.DevSetGod(1, true);
            g.DevSetGod(2, true);
            var seenFx = new HashSet<Effect>();
            var lanes = new List<(int id, float ang, float at)>();
            var had = new HashSet<int>(g.Bullets.Keys);
            float clock = 0f;
            int red = 0;
            Run(s, dt, 30f, () => red >= 12, () =>
            {
                clock += dt;
                foreach (var fx in g.Effects)
                    if (fx.Kind == FxKind.RedWarn && seenFx.Add(fx))
                        lanes.Add(((int)(fx.Radius + 0.5f), (fx.Pos2 - fx.Pos).Angle, clock - fx.T));
                foreach (var b in g.Bullets.Values)
                {
                    if (!had.Add(b.Id) || b.Kind != Defs.PierceShot || !g.Enemies.TryGetValue(b.Shooter, out var boss) || !boss.Def.IsBoss)
                        continue;
                    if (boss.Type == EnemyType.Duelist && boss.Duel != null && boss.Duel.Turn == DuelTurn.Masquerade)
                        continue;  // (the masquerade's real shot is a guess on purpose)
                    red++;
                    float ang = b.Vel.Angle;
                    var lane = lanes.Where(l => l.id == boss.Id && Math.Abs(MathX.WrapPi(l.ang - ang)) < 0.01f && clock - l.at < 0.6f).ToList();
                    if (lane.Count == 0) { unwarned++; noWarn.Add(Defs.Get(boss.Type).Name); }
                    else if (clock - lane.Max(l => l.at) < Game.RedWarnTime - 0.05f) early++;
                    else warned++;
                }
            });
            if (red > 0) bossesFiring++;
            Console.WriteLine("  {0,-16} red shots {1}", Defs.Get(type).Name, red);
            s[0].Leave(""); s[1].Leave("");
        }
        Console.WriteLine("  warned {0}, unwarned {1} ({2}), fired early {3}", warned, unwarned, string.Join(", ", noWarn.Distinct()), early);
        Check(bossesFiring >= 5 && warned > 0 && unwarned == 0 && early == 0,
            "every boss's red aimed shots show a red lane at least " + Game.RedWarnTime + " s before they leave, along that lane");
    }

    // Msg.DownedBy: what downed a player reaches every game, for the DOWNED band (Combat.cs SendDownedBy, Game/DownedLooks.cs).
    static void DownedByTest(float dt)
    {
        var s = StartBuffed(dt, 1, 0);
        var g = s[0].Game; var cg = s[1].Game;
        var friend = g.Players[2];
        typeof(Game).GetMethod("Damage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(g, new object[] { friend, friend.Hp + friend.MaxHp * 10f, "Storm Herald (aimed)" });
        Run(s, dt, 0.5f);
        Console.WriteLine("  downed {0}: host says '{1}', friend's game says '{2}'", friend.Downed, friend.DownedBy, cg.Players[2].DownedBy);
        Check(friend.Downed && cg.Players[2].DownedBy == "Storm Herald (aimed)", "going down sends what did it to every game (the DOWNED band names it)");
        s[0].Leave(""); s[1].Leave("");
    }

    // Open-arena spawns (EnemyAI.cs SpawnSpot): no regular enemy comes in closer than Rooms.SpawnClear to a player, where the arena has room.
    static void SafeSpawnTest(float dt)
    {
        var s = StartBuffed(dt, 1, 0);
        var g = s[0].Game;
        var spot = typeof(Game).GetMethod("SpawnSpot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        bool rooms = g.RoomsOn;
        float worst = float.MaxValue;
        foreach (var p in g.Players.Values)
            p.Pos = new V2((g.ArenaMin.X + g.ArenaMax.X) / 2f, g.ArenaMin.Y + 60f);  // both on the top edge, where a top-edge spawn would land on them
        for (int i = 0; i < 300; i++)
        {
            var args = new object[] { 16f, false, 0 };  // (mapRules false: the open arena's edges)
            var at = (V2)spot.Invoke(g, args);
            foreach (var p in g.Players.Values)
                worst = Math.Min(worst, p.Pos.DistanceTo(at));
        }
        Console.WriteLine("  open-arena spawns: nearest of 300 to a player on the edge {0:0} px (rooms on {1})", worst, rooms);
        Check(worst >= Rooms.SpawnClear, "an open-arena spawn keeps " + Rooms.SpawnClear + " px from every player");
        s[0].Leave(""); s[1].Leave("");
    }
}
