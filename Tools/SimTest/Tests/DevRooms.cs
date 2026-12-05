using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The F1 dock's room tools (Core/DevRooms.cs): piece cards straight into a hand, and FORCE OPEN (mystery doors free, arriving rooms now, duels ended).
static partial class Program
{
    static void DevRoomsTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.RoomsUp = true; }
        UseMap(new[] { g, cg }, GridMap(PieceShape.Mono));
        typeof(Game).GetField("expandSeed", flags).SetValue(g, 4242);
        var fp = g.Players[cg.MyId]; var cme = cg.Players[cg.MyId];

        // Cards: into the chosen player's hand, the friend sees it; only cards a Grid run plays; a full hand refuses; CLEAR HAND empties it.
        Array.Clear(fp.Hand, 0, fp.Hand.Length);
        var combatMono = Expansion.MakePieceCardMods(PieceShape.Mono, PieceMods.Combat.Set(0, 1));
        Check(g.DevGiveCard(fp.Id, combatMono) && fp.Hand[0] == (int)combatMono, "a card goes straight into the friend's hand, its modifiers kept");
        Check(g.DevGiveCard(fp.Id, PieceCard.Medic) && Game.HandCount(fp) == 2, "a service card too");
        Check(!g.DevGiveCard(fp.Id, PieceCard.Box) && Game.HandCount(fp) == 2, "an old room card (not a Grid card) is refused");
        Check(!cg.DevGiveCard(cme.Id, combatMono), "only the host can give cards");
        PollBoth(host, client);
        Check(cme.Hand[0] == (int)combatMono && cme.Hand[1] == (int)PieceCard.Medic, "the friend's game sees the cards");
        while (Game.HandCount(fp) < Expansion.HandMax)
            g.DevGiveCard(fp.Id, Expansion.MakePieceCard(PieceShape.TetT));
        Check(!g.DevGiveCard(fp.Id, combatMono) && Game.HandCount(fp) == Expansion.HandMax, "a full hand refuses another");
        Check(g.DevClearHand(fp.Id) && Game.HandCount(fp) == 0, "CLEAR HAND empties it");
        Check((bool)typeof(Game).GetField("devTouched", flags).GetValue(g), "it marks the run as a dev run");

        // FORCE OPEN in a break: every mystery door opens free, its rooms arrive sealed, then unseal; the friend sees the map.
        typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(g, null);
        g.State = MatchState.Intermission;
        PollBoth(host, client);
        int doors = g.MysteryDoors.Count, rooms0 = g.Expanded.Count;
        Check(doors >= 1, "doors rolled to open (" + doors + ")");
        fp.Vectors = cme.Vectors = 0;
        int opened = g.DevOpenMysteryDoors(fp.Id);
        Check(opened >= 1 && g.MysteryDoors.Count == 0 && g.Expanded.Count > rooms0 && fp.Vectors == 0, "every mystery door opens free (" + opened + " of " + doors + ", " + fp.Vectors + " vectors spent)");
        Check(g.Expanded.Skip(rooms0).All(r => r.Owner == fp.Id), "the rooms are the chosen player's");
        g.Expanded[g.Expanded.Count - 1] = WithArriving(g.Expanded[g.Expanded.Count - 1]);  // (one sealed for sure, a vendor's opens at once)
        typeof(Game).GetField("expWorld", flags).SetValue(g, null);
        Check(g.DevArrivingCount() >= 1, "rooms opened in the break arrive sealed (" + g.DevArrivingCount() + ")");
        int unsealed = g.DevOpenArriving();
        PollBoth(host, client);
        Check(unsealed >= 1 && g.DevArrivingCount() == 0 && g.CurrentWorld.Arrivals.Length == 0, "ARRIVING unseals them now (" + unsealed + ")");
        Check(cg.Expanded.Count == g.Expanded.Count && cg.DevArrivingCount() == 0 && cg.MysteryDoors.Count == 0, "the friend's map has the rooms open and no doors");
        Check(g.DevForceOpen(fp.Id) == 0, "nothing shut: OPEN ALL opens nothing");

        DevDuelOpenTest(dt);
    }

    static ExpansionRoom WithArriving(ExpansionRoom r) { r.Arriving = true; return r; }

    // DUELS: a locked mini-boss room opens; whoever is inside stays put.
    static void DevDuelOpenTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Action NoPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, NoPicks);
        var hall = Box(1600, 100, 800, 600);
        var r = Box(2400, 100, 600, 600);
        Check(hall.HasValue && r.HasValue, "the test rooms fit");
        var room = r.Value; room.Kind = RoomKind.Gatekeeper; room.Floating = true;
        foreach (var gg in new[] { g, cg })
        {
            gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
            gg.Expanded.Add(hall.Value);
            gg.Expanded.Add(room);
        }
        typeof(Game).GetMethod("PickRooms", flags).Invoke(g, null);
        Run(s, dt, 0.3f, null, NoPicks);
        var me = g.Players[1];
        me.Pos = me.Disp = g.CurrentWorld.Areas[2].Mid + new V2(0f, 100f);
        Run(s, dt, 0.8f, null, NoPicks);
        Check(g.AreaLocked(2) && g.DevDuelsOn() == 1 && cg.DevDuelsOn() == 1, "walking in starts a duel and locks the room (" + g.DevDuelsOn() + ")");
        V2 at = me.Pos;
        Check(g.DevEndDuels() == 1, "DUELS ends it");
        Run(s, dt, 0.4f, null, NoPicks);
        Check(!g.AreaLocked(2) && !cg.AreaLocked(2) && g.DevDuelsOn() == 0, "the room is open on both screens");
        Check(g.CurrentWorld.Areas[2].Contains(me.Pos) && (me.Pos - at).Length < 120f, "whoever was inside stays put (not put out of the door)");
        Run(s, dt, 1.0f, null, NoPicks);
        Check(g.DevDuelsOn() == 0 && !g.AreaLocked(2), "no new duel wakes while they're still inside");
        me.Pos = me.Disp = new V2(1800f, 400f);
        Run(s, dt, 0.4f, null, NoPicks);
        me.Pos = me.Disp = g.CurrentWorld.Areas[2].Mid + new V2(0f, 100f);
        Run(s, dt, 0.8f, null, NoPicks);
        Check(g.DevDuelsOn() == 1, "once they've left, walking back in wakes it again");
    }
}
