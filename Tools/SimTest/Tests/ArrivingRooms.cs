using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Arriving rooms (Core/ArrivingRooms.cs, Docs/GridPieces.md): a shape piece placed in a build break is walled shut till the next wave starts,
// then bursts open on every game and its sleepers wake (on a boss wave they keep sleeping). Pieces placed mid-wave and service cards open at once.
static partial class Program
{
    static void ArrivingRoomsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; p.InvulnT = 1f; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg })
        {
            gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
            gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true;
        }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == 2, noPicks);
        var open = typeof(Game).GetMethod("OpenArrivingRooms", flags);
        float chance = DormantGroups.CellChance;
        DormantGroups.CellChance = 1f;
        try
        {
            // Mid-wave a piece opens at once (as before).
            var friend = g.Players[2];
            friend.Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Mono, 0);
            var pm = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).Last();
            cg.PlayPieceCard(0, pm.Orient, pm.X, pm.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count > 2, noPicks);
            Check(g.Expanded.Count == 3 && !g.Expanded[2].Arriving && g.CurrentWorld.Arrivals.Length == 0, "a piece placed mid-wave opens at once");

            // In the break: a Combat domino goes up sealed.
            Action brk = () => { noPicks(); g.State = MatchState.Intermission; g.StateTimer = 30f; g.ExpandOpen = true; };
            brk();
            Run(s, dt, 0.3f, () => cg.State == MatchState.Intermission, brk);
            friend.Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Domino, PieceMods.Combat.Set(0, 1));
            var pd = Expansion.PlacementsFor(g.Expanded, PieceShape.Domino).First();
            int n0 = g.Expanded.Count;
            var before = new HashSet<int>(g.Enemies.Keys);
            cg.PlayPieceCard(0, pd.Orient, pd.X, pd.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count > n0, brk);
            var mine = Enumerable.Range(n0, g.Expanded.Count - n0).ToList();
            var w = g.CurrentWorld;
            Check(mine.Count >= 1 && mine.All(i => g.Expanded[i].Arriving && cg.Expanded[i].Arriving), "a piece placed in the break is arriving, on both games");
            Check(w.Arrivals.Length >= 1 && mine.All(i => w.Areas[i + 1].Arriving), "its doors onto the map are sealed (" + w.Arrivals.Length + ")");
            Check(w.Doors.All(d => w.Areas[d.A].Arriving == w.Areas[d.B].Arriving), "no open door leads into it");
            var mid = w.Areas[n0 + 1].Mid;
            Check(Expansion.WalkDistance(w, w.Areas[0].Mid, mid) == float.MaxValue, "nobody can walk in");
            Check(cg.CurrentWorld.Arrivals.Length == w.Arrivals.Length, "the friend's map is sealed the same");
            var sleepers = g.Enemies.Values.Where(e => !before.Contains(e.Id) && e.Dormant).ToList();
            Check(sleepers.Count > 0, "its sleepers are planted (" + sleepers.Count + ")");
            Run(s, dt, 1f, null, brk);
            Check(sleepers.All(e => e.Dormant), "they stay asleep through the break");
            var coverBefore = w.Cover.Select(c => c.Pos).ToList();

            // The wave starts: the room bursts open and its sleepers pour out.
            open.Invoke(g, new object[] { false });
            Run(s, dt, 0.6f, () => !cg.AnyArriving, noPicks);
            var w2 = g.CurrentWorld;
            Check(!g.AnyArriving && !cg.AnyArriving && w2.Arrivals.Length == 0, "the wave start opens it on both games");
            Check(Expansion.WalkDistance(w2, w2.Areas[0].Mid, mid) < float.MaxValue, "it can be walked into");
            Check(w2.Cover.Select(c => c.Pos).SequenceEqual(coverBefore), "its cover doesn't move as it opens");
            Check(sleepers.All(e => !e.Dormant), "its sleepers wake");
            Check(g.ArrivalOpenings == 1 && cg.ArrivalOpenings == 1 && cg.ArrivalBursts.Count == w.Arrivals.Length, "every game plays the burst at each sealed door");

            // Before a boss wave the room opens quietly: its sleepers keep sleeping.
            brk();
            friend.Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Mono, PieceMods.Combat.Set(0, 1));
            var pq = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).Last();
            int n1 = g.Expanded.Count;
            before = new HashSet<int>(g.Enemies.Keys);
            cg.PlayPieceCard(0, pq.Orient, pq.X, pq.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count > n1, brk);
            var quiet = g.Enemies.Values.Where(e => !before.Contains(e.Id) && e.Dormant).ToList();
            Check(g.AnyArriving && quiet.Count > 0, "a second piece arrives with its sleepers");
            open.Invoke(g, new object[] { true });
            Check(!g.AnyArriving && quiet.All(e => e.Dormant), "a boss wave opens it but its sleepers keep sleeping");

            // A service card opens at once.
            brk();
            friend.Hand[0] = (int)PieceCard.Medic;
            var ps = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            int n2 = g.Expanded.Count;
            cg.PlayPieceCard(0, ps.Orient, ps.X, ps.Y);
            Run(s, dt, 1f, () => g.Expanded.Count > n2, brk);
            Check(g.Expanded.Count > n2 && !g.AnyArriving, "a service card's room opens at once");
        }
        finally
        {
            DormantGroups.CellChance = chance;
        }
        host.Leave(""); client.Leave("");
    }
}
