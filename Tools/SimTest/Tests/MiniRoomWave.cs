using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The mini-boss room's wave (ExpansionGame.cs MiniRoomWave, owner Dec 1): in a Campaign on the Expanding arena, the boss cycle's
// sealed mini-boss room turns up on its fifth wave, not from the start.
static partial class Program
{
    static void MiniRoomWaveTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Game.LongRunDefault = true;
        try
        {
            int port = nextPort++;
            var host = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, false, "Host", Role.Tank);
            host.Diff.Set(DiffKnob.Campaign, 1f);
            host.Diff.Set(DiffKnob.ArenaExpanding, 1f);
            var client = JoinAs(port, false, "Friend", Role.Dps);
            var s = new[] { host, client };
            WaitForGame(host, client, dt);
            var g = host.Game;
            g.DevSetGod(1, true); g.DevSetGod(2, true);
            g.WaitingRooms = true;  // (off since Dec 26: a mini-boss room is a card now, RoomCards.cs)
            var spawnQ = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
            var squadQ = (List<SquadDef>)typeof(Game).GetField("squadQueue", flags).GetValue(g);
            Func<bool> hasMini = () => g.Expanded.Any(r => r.Kind == RoomKind.Gatekeeper);
            var firstSeen = new Dictionary<int, bool>();
            Run(s, dt, 200f, () => g.ShownWave > 6 || g.BossSlot, () =>
            {
                foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; }
                if (g.State == MatchState.Fighting && !g.InRoom)
                {
                    if (!firstSeen.ContainsKey(g.ShownWave))
                        firstSeen[g.ShownWave] = hasMini();
                    spawnQ.Clear(); squadQ.Clear();
                    foreach (var e in g.Enemies.Values) e.Hp = 0f;
                }
            });
            Console.WriteLine("  Expanding {0}; mini-boss room by wave: {1}", g.ExpandingOn, string.Join(" ", firstSeen.OrderBy(k => k.Key).Select(k => k.Key + ":" + (k.Value ? "yes" : "no"))));
            Check(g.ExpandingOn && Enumerable.Range(1, 6).All(firstSeen.ContainsKey), "a Campaign on the Expanding arena played waves 1-6");
            Check(Enumerable.Range(1, 4).All(w => !firstSeen[w]), "no mini-boss room on waves 1-4");
            Check(firstSeen[5] && firstSeen[6], "the mini-boss room turns up on wave 5 and stays");
        }
        finally { Game.LongRunDefault = false; }
    }
}
