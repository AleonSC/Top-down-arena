using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The F1 dock's Rooms sheet (SPAWN > ROOMS…, devSheet 9): for the chosen player, click a piece card to put it straight into their hand
    /// (modifiers from the COMBAT / LOOT / ONE-WAY / RANDOM keys), or CLEAR HAND; and FORCE OPEN the shut rooms of the Expanding map
    /// (mystery doors free, arriving rooms now, duel rooms by ending the duel). Host only, in an Expanding run (Core/DevRooms.cs).
    public partial class ArenaApp
    {
        int devRoomPlayer;          // whose hand the cards go into (player id)
        int devRoomMods;            // the modifier keys lit (PieceMods bits)
        bool devRoomRandom;         // RANDOM: each card's modifiers rolled like a drop's instead
        string devRoomNote = "";
        readonly List<Player> devRoomPlayers = new List<Player>();     // (kept between GUI events: filled again each one)
        readonly List<PieceCard> devRoomCards = new List<PieceCard>();
        Rect[] devRoomCells = new Rect[0];
        static readonly System.Comparison<Player> ById = (a, b) => a.Id.CompareTo(b.Id);

        void DrawDockRooms(Rect r)
        {
            bool host = session.IsHost, grid = game.ExpandingOn;
            bool can = host && grid;
            var players = devRoomPlayers;
            players.Clear();
            players.AddRange(game.Players.Values);
            players.Sort(ById);
            Player who = null;
            foreach (var q in players)
                if (q.Id == devRoomPlayer) { who = q; break; }
            who = who ?? game.Me ?? (players.Count > 0 ? players[0] : null);
            if (who == null)
                return;
            devRoomPlayer = who.Id;
            string whoName = who.Id == game.MyId ? "you" : who.Name;
            var ev = Event.current;
            string hoverNote = "";
            var col = DkStack.Column(r, 8f);
            bool was = GUI.enabled;

            // Whose: one key per player (or just their name).
            var top = col.Next(30f);
            Ui.Label(new Rect(top.x, top.y, 46f, 30f), "FOR", 10, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            float px = top.x + 46f;
            if (players.Count > 1)
                for (int i = 0; i < players.Count; i++)
                {
                    var q = players[i];
                    float pw = Mathf.Min(170f, (top.xMax - px - 6f * (players.Count - 1)) / players.Count);
                    if (DkTintKey(new Rect(px, top.y, pw, 30f), q.Name + (q.Id == game.MyId ? " (you)" : ""), q.Def.Color.ToColor(), q.Id == who.Id, 12))
                        devRoomPlayer = q.Id;
                    px += pw + 6f;
                }
            else
                Ui.Label(new Rect(px, top.y, top.xMax - px, 30f), who.Name + "  ·  " + who.Def.Name, 13, CrtStyle.Body, TextAnchor.MiddleLeft, true);

            // Piece cards: the hand's count and CLEAR HAND, the modifier keys, then every card.
            var hh = col.Next(22f);
            int held = Game.HandCount(who);
            Ui.Label(hh, "ROOM CARDS", 10, CrtStyle.Head, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(hh.x + 96f, hh.y, hh.width - 240f, hh.height), "hand " + held + " / " + Expansion.HandMax + (held >= Expansion.HandMax ? "  ·  full" : ""),
                10, held >= Expansion.HandMax ? CrtStyle.Danger : CrtStyle.Desc, TextAnchor.MiddleLeft);
            GUI.enabled = was && can && held > 0;
            if (DkDangerKey(new Rect(hh.xMax - 130f, hh.y, 130f, hh.height), "CLEAR HAND", false, 10) && game.DevClearHand(who.Id))
                devRoomNote = "Emptied " + (who.Id == game.MyId ? "your" : who.Name + "'s") + " hand.";
            GUI.enabled = was;

            var mr = DkStack.Cells(col.Next(26f), 4, 6f);
            int lootKind = (int)ChestKind.Upgrade + 1;
            GUI.enabled = was && can;
            if (DkTintKey(mr[0], "COMBAT", PieceCombatInk.ToColor(), !devRoomRandom && PieceMods.Combat.Get(devRoomMods) != 0, 11))
                devRoomMods = PieceMods.Combat.Set(devRoomMods, PieceMods.Combat.Get(devRoomMods) != 0 ? 0 : 1);
            if (DkTintKey(mr[1], "LOOT", PieceLootInk.ToColor(), !devRoomRandom && PieceMods.Loot.Get(devRoomMods) != 0, 11))
                devRoomMods = PieceMods.Loot.Set(devRoomMods, PieceMods.Loot.Get(devRoomMods) != 0 ? 0 : lootKind);
            if (DkTintKey(mr[2], "ONE-WAY", CrtStyle.Ink, !devRoomRandom && PieceMods.OneWay.Get(devRoomMods) != 0, 11))
                devRoomMods = PieceMods.OneWay.Set(devRoomMods, PieceMods.OneWay.Get(devRoomMods) != 0 ? 0 : 1);
            if (DkTintKey(mr[3], "RANDOM", CrtStyle.Gold, devRoomRandom, 11))
                devRoomRandom = !devRoomRandom;
            GUI.enabled = was;
            for (int i = 0; i < 4; i++)
                if (can && mr[i].Contains(ev.mousePosition))
                    hoverNote = i == 0 ? "Combat: enemies and traps wait inside, asleep." : i == 1 ? "Loot: a guaranteed Upgrade chest inside."
                        : i == 2 ? "One-way: all its doors but one let you through one way only." : "Random: each card's modifiers rolled like a dropped card's (the other keys are ignored).";

            var cards = devRoomCards;
            cards.Clear();
            foreach (var s in Game.DevCardShapes)
                cards.Add(Expansion.MakePieceCardMods(s, devRoomRandom ? 0 : devRoomMods));
            foreach (var d in RoomCards.All)
                cards.Add(d.Card);
            cards.AddRange(Expansion.ServiceCards);
            const int perRow = 8;
            if (devRoomCells.Length != cards.Count) devRoomCells = new Rect[cards.Count];
            var cc = devRoomCells;
            for (int row = 0; row * perRow < cards.Count; row++)
            {
                var cells = DkStack.Cells(col.Next(74f), perRow, 6f);
                for (int k = 0; k < perRow && row * perRow + k < cards.Count; k++)
                    cc[row * perRow + k] = cells[k];
            }
            bool room = held < Expansion.HandMax;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                var cell = cc[i];
                bool live = can && room;
                Color ink = CardColor(card).ToColor();
                bool hover = live && cell.Contains(ev.mousePosition);
                Ui.Fill(cell, ink.WithAlpha(hover ? 0.18f : 0.05f));
                CrtKit.Frame(cell, hover ? 2f : 1f, ink.WithAlpha(hover ? 0.9f : 0.3f));
                DrawCardGlyph(card, new Rect(cell.x + 10f, cell.y + 6f, cell.width - 20f, cell.height - 28f), live ? ink : ink.WithAlpha(0.4f));
                string nm = Expansion.IsShapePieceCard(card) ? Expansion.PieceShapeName(Expansion.ShapeOfPieceCard(card)) : Expansion.CardName(card);
                Ui.Label(new Rect(cell.x + 2f, cell.yMax - 18f, cell.width - 4f, 15f), nm.ToUpperInvariant(), 10, live ? ink : ink.WithAlpha(0.5f), TextAnchor.MiddleCenter, true);
                if (hover)
                    hoverNote = "Put a " + (devRoomRandom && Expansion.IsShapePieceCard(card) ? nm + " (modifiers rolled)" : Expansion.CardName(card)) + " card in "
                        + (who.Id == game.MyId ? "your" : who.Name + "'s") + " hand: " + Expansion.CardBlurb(card);
                if (live && Ui.HitArea(cell))
                {
                    if (devRoomRandom && Expansion.IsShapePieceCard(card))
                        card = Expansion.MakePieceCardMods(Expansion.ShapeOfPieceCard(card), PieceMods.Roll(new DetRandom(Random.Range(1, int.MaxValue)), Mathf.Max(1, game.Wave), true));
                    devRoomNote = game.DevGiveCard(who.Id, card) ? "Gave " + whoName + " a " + Expansion.CardName(card) + " card." : "Couldn't give it.";
                }
            }

            // Force open: everything at once, or one kind; each key shows how many are shut now.
            col.Next(4f);
            Ui.Label(col.Next(16f), "FORCE OPEN", 10, CrtStyle.Head, TextAnchor.MiddleLeft, true);
            int doors = grid ? game.MysteryDoors.Count : 0, arriving = grid ? game.DevArrivingCount() : 0, duels = game.DevDuelsOn();
            var fr = DkStack.Cells(col.Next(34f), 4, 6f);
            GUI.enabled = was && can && doors + arriving + duels > 0;
            if (DkGoldKey(fr[0], "OPEN ALL", false, 12))
                devRoomNote = ForceNote(game.DevForceOpen(who.Id), "room");
            GUI.enabled = was && can && doors > 0;
            if (DkKey(fr[1], "MYSTERY DOORS  " + doors, false, 11))
                devRoomNote = ForceNote(game.DevOpenMysteryDoors(who.Id), "mystery door");
            GUI.enabled = was && can && arriving > 0;
            if (DkKey(fr[2], "ARRIVING  " + arriving, false, 11))
                devRoomNote = ForceNote(game.DevOpenArriving(), "arriving room");
            GUI.enabled = was && can && duels > 0;
            if (DkKey(fr[3], "DUELS  " + duels, false, 11))
                devRoomNote = ForceNote(game.DevEndDuels(), "duel room");
            GUI.enabled = was;
            string[] tips =
            {
                "Open every mystery door free, unseal every arriving room (the doors' own too) and end every mini-boss duel.",
                "Open every mystery door free, as " + whoName + " (its room rolled as usual; opened in a break it arrives sealed: ARRIVING opens it).",
                "Unseal the rooms bought this break now (in a break their sleepers stay asleep; in a wave they come out).",
                "End every mini-boss duel: the mini-boss goes and the door opens; whoever is inside stays put."
            };
            for (int i = 0; i < 4; i++)
                if (can && fr[i].Contains(ev.mousePosition))
                    hoverNote = tips[i];

            string idle = !host ? "Only the host can give cards or force rooms open." : !grid ? "Piece cards and shut rooms are for the Expanding arena."
                : "Click a card to put it in their hand, or FORCE OPEN the shut rooms (marks the run as a dev run).";
            string line = hoverNote.Length > 0 ? hoverNote : devRoomNote.Length > 0 && can ? devRoomNote : idle;
            Ui.Label(new Rect(r.x, r.yMax - 20f, r.width, 18f), line, 11, hoverNote.Length == 0 && devRoomNote.Length > 0 && can ? CrtStyle.Gold : CrtStyle.Desc);
        }

        static string ForceNote(int n, string what) => n == 0 ? "Nothing opened." : "Forced open " + n + " " + what + (n == 1 ? "" : "s") + ".";
    }
}
