using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Hand cards drawn anywhere (the build screen's palette, the inventory, the Builder Shop, the boss pick): a card's colour and
    /// its little drawing (a named room's or a vendor's picture over its cells, or a piece's cells).
    public partial class ArenaApp
    {
        /// A card's colour: a named room's own (RoomCards.cs), a floor piece in its floor's colour, a combat-only piece in red, a plain piece in grid teal, the Builder Shop and the service cards in their rooms' colours.
        static Rgba CardColor(PieceCard c) => RoomCards.Is(c) ? RoomCards.Of(c).Ink : Expansion.IsShapePieceCard(c) ? (Expansion.PieceCardFloor(c) != PathId.None ? KindInk(Arena.RoomKind.Floor, Expansion.PieceCardFloor(c)) : Expansion.PieceCardCombat(c) ? PieceCombatInk : Expansion.PieceCardLoot(c) ? PieceLootInk : GridInk) : KindInk(Expansion.CardRoomKind(c), PathId.None);

        /// The name of a room card's picture (Tools/CardArt/pics_rooms.py), or null if it has none (a shape card).
        static string RoomArt(PieceCard c) => RoomCards.Is(c) || Expansion.IsServiceCard(c) ? Expansion.CardName(c) : null;

        /// A card's room as tiles, fitted and centred in `r`.
        void DrawCardGlyph(PieceCard card, Rect r, Color ink)
        {
            if (card == PieceCard.None)
                return;
            string art = RoomArt(card);
            if (art != null)  // a named room or a vendor: its cells (one, or the mini-boss room's two), its picture over them
            {
                var room = Expansion.PieceShapeOrients(Expansion.PieceShapeOf(card))[0];
                var big = Expansion.PieceShapeSize(room);
                float c0 = Mathf.Min(r.width / big[0], r.height / big[1]), pic = Mathf.Min(r.width, r.height) * 0.86f;
                foreach (var c in room)
                {
                    var q = new Rect(r.center.x + (c[0] - big[0] / 2f) * c0 + 1f, r.center.y + (c[1] - big[1] / 2f) * c0 + 1f, c0 - 2f, c0 - 2f);
                    Ui.Fill(q, ink.WithAlpha(ink.a * 0.22f));
                    CrtKit.Frame(q, 1f, ink.WithAlpha(ink.a * 0.7f));
                }
                DrawCardIcon(new Rect(r.center.x - pic / 2f, r.center.y - pic / 2f, pic, pic), art, CardColor(card).ToColor(), ink.a);
                return;
            }
            if (Expansion.IsShapePieceCard(card))  // a piece: its cells (Docs/GridPieces.md)
            {
                var cells = Expansion.PieceShapeOrients(Expansion.ShapeOfPieceCard(card))[0];
                var size = Expansion.PieceShapeSize(cells);
                float u = Mathf.Min(r.width / Mathf.Max(2, size[0]), r.height / Mathf.Max(2, size[1]));
                float gx = r.center.x - size[0] * u / 2f, gy = r.center.y - size[1] * u / 2f;
                foreach (var c in cells)
                    Ui.Fill(new Rect(gx + c[0] * u + 1f, gy + c[1] * u + 1f, u - 2f, u - 2f), ink.WithAlpha(0.6f));
                return;
            }
            float side = Mathf.Min(r.width, r.height) * 0.6f;  // a retired utility card in an old save: one cell
            Ui.Fill(new Rect(r.center.x - side / 2f + 1f, r.center.y - side / 2f + 1f, side - 2f, side - 2f), ink.WithAlpha(0.55f));
        }
    }
}
