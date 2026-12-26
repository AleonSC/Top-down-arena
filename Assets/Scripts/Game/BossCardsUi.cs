using UnityEngine;

namespace Arena
{
    /// The boss card pick in the upgrade picker (Docs/ArmsDealer.md step 3; BossCards.cs): five trophy cards in the picker's CRT look, each a
    /// room card (its room drawn as tiles, a service card with its icon) or a Floor kit (the floor kit icon in its path's colour), what it is
    /// for, and where it goes (your hand, the team's kits). One you can't take (a full hand, full kits) is dimmed. Preview: `bosscards`.
    public partial class ArenaApp
    {
        static readonly Color BossCardsTheme = new Color(0.45f, 0.85f, 1f);  // the cards' blue

        /// A code's colour: a card in its card colour (PieceCardsUi.CardColor), a kit in its path's accent.
        static Color BossCardColor(int code) => BossCards.IsKit(code) ? Paths.Get(BossCards.FloorOf(code)).Accent.ToColor() : CardColor(BossCards.CardOf(code)).ToColor();

        static Rgba BossCardRgba(int code) { var c = BossCardColor(code); return new Rgba(c.r, c.g, c.b); }

        static string BossCardChip(int code)
        {
            if (BossCards.IsKit(code)) return "FLOOR KIT";
            var c = BossCards.CardOf(code);
            var d = RoomCards.Of(c);
            if (d != null)
                return d.Buff == BuffRoomId.None || d.Buff == BuffRoomId.LootRoom ? "LOOT ROOM" : "BUFF ROOM";
            return Expansion.IsServiceCard(c) ? "SERVICE ROOM" : c == PieceCard.BuilderShop ? "UTILITY ROOM" : "PIECE CARD";
        }

        /// What taking it changes: your hand, or the team's kits.
        System.Collections.Generic.List<string> BossCardParts(Player me, int code)
        {
            if (BossCards.IsKit(code))
                return new System.Collections.Generic.List<string> { "Team kits  " + game.RoomTokens.Count + " → " + (game.RoomTokens.Count + 1) + " / " + Expansion.MaxTokens };
            int held = Game.HandCount(me);
            var room = RoomCards.Of(BossCards.CardOf(code));
            int n = room != null && room.Buff != BuffRoomId.None && room.Buff != BuffRoomId.LootRoom ? game.BuffCount(room.Buff) : 0;
            if (n > 0)  // a copy of one that's on: the stack it makes
                return new System.Collections.Generic.List<string> { "×" + n + " → ×" + (n + 1) + "   " + RoomCards.TotalGives(room.Buff, n + 1), "Your hand  " + held + " → " + (held + 1) + " / " + Expansion.HandMax };
            return new System.Collections.Generic.List<string> { "Your hand  " + held + " → " + (held + 1) + " / " + Expansion.HandMax };
        }

        /// The biggest name size (30 down to 16) whose line fits the card.
        static int BossCardNameSize(string name, float width)
        {
            int size = 30;
            while (size > 16 && CrtUi.TitleWidth(name, size) > width)
                size--;
            return size;
        }

        /// The biggest blurb size (13 down to 10) whose wrapped lines fit above the card's strip.
        static int BossCardBlurbSize(string desc, Rect r)
        {
            int size = 13;
            while (size > 10 && Ui.TextHeight(desc, size, r.width) > r.height)
                size--;
            return size;
        }

        void DrawBossCardTrophy(Player me, int index, int code, Rect slot, bool selected, bool behind, bool hover, float now)
        {
            if (me.OfferStart && IntroElapsed < IntroRevealed(me, index))
            {
                DrawStartRolling(me, index, slot, now);  // the starting piece pick: still rolling
                return;
            }
            Color rc = BossCardColor(code);
            bool usable = game.BossCardUsable(me, code);
            float lift = selected ? -16f : behind ? 8f : hover ? -4f : 0f;
            float bob = behind ? 0f : Mathf.Sin(now * 1.85f + index * 2.1f) * 2.5f;
            var r = new Rect(slot.x, slot.y + lift + bob, slot.width, slot.height);
            DrawCrtCardFrame(r, rc, selected, hover, behind, now);

            string chip = BossCardChip(code);
            float cw = 22f + chip.Length * 7.2f;
            DkTag(new Rect(r.center.x - cw / 2f, r.y + 14f, cw, 20f), chip, rc, 10, selected);
            var tile = new Rect(r.center.x - 52f, r.y + 42f, 104f, 104f);
            DrawCrtTile(tile, rc, selected);
            if (BossCards.IsKit(code))
                Ui.Icon(new Rect(tile.center.x - 38f, tile.center.y - 38f, 76f, 76f), PixelArt.Get("floorkit"), rc);
            else
                DrawCardGlyph(BossCards.CardOf(code), new Rect(tile.x + 12f, tile.y + 12f, tile.width - 24f, tile.height - 24f), Color.Lerp(rc, Color.white, selected ? 0.35f : 0.1f));

            string name = BossCards.IsKit(code) ? Paths.Get(BossCards.FloorOf(code)).Name : Expansion.CardName(BossCards.CardOf(code));
            Color nameLow = selected ? Color.Lerp(rc, Color.white, 0.25f) : CrtStyle.CardSub;
            CrtUi.Title(new Rect(r.x + 8f, r.y + 148f, r.width - 16f, 36f), name, BossCardNameSize(name, r.width - 28f), Color.Lerp(nameLow, Color.white, 0.6f), TextAnchor.MiddleCenter, fxReduced);
            string desc = BossCards.Blurb(code);
            var descRect = new Rect(r.x + 14f, r.y + 188f, r.width - 28f, r.yMax - 104f - (r.y + 188f));  // down to the strip
            var room = BossCards.IsKit(code) ? null : RoomCards.Of(BossCards.CardOf(code));
            if (room != null)  // a named room: what it gives, what it costs, how big it is
            {
                float gh = Ui.TextHeight(room.Gives, 14, descRect.width);
                Ui.Label(new Rect(descRect.x, descRect.y, descRect.width, gh + 2f), room.Gives, 14, Color.white, TextAnchor.UpperCenter, true, true);
                float ch = Ui.TextHeight(room.Costs, 12, descRect.width);
                Ui.Label(new Rect(descRect.x, descRect.y + gh + 6f, descRect.width, ch + 2f), room.Costs, 12, CrtStyle.Blocked, TextAnchor.UpperCenter, false, true);
                int cells = Expansion.PieceShapeCells(room.Shape);
                string foot = cells + (cells == 1 ? " CELL" : " CELLS") + (room.Guarded ? "  ·  GUARDED" : "");
                if (descRect.y + gh + ch + 28f <= descRect.yMax)
                    Ui.Label(new Rect(descRect.x, descRect.y + gh + ch + 13f, descRect.width, 14f), foot, 9, CrtStyle.Muted, TextAnchor.MiddleCenter, true);
            }
            else
                Ui.Label(descRect, desc, BossCardBlurbSize(desc, descRect), selected ? Color.white : CrtStyle.Body, TextAnchor.UpperCenter, false, true);

            // Where it goes, or why it can't be taken.
            if (usable)
            {
                float oldA = Ui.Alpha;
                if (!selected)
                    Ui.Alpha *= 0.7f;
                DrawPickStrip(new Rect(r.x + 15.4f, r.yMax - 100f, r.width - 30.8f, 56f), 12, true, BossCardParts(me, code), -1, false);
                Ui.Alpha = oldA;
            }
            else
                Ui.Label(new Rect(r.x + 8f, r.yMax - 84f, r.width - 16f, 20f), BossCards.IsKit(code) ? "TEAM KITS FULL" : "YOUR HAND IS FULL", 13, CrtStyle.Blocked, TextAnchor.MiddleCenter, true);

            string keyText = (index + 1).ToString();
            DrawKeyCap(new Rect(r.center.x - (12f + keyText.Length * 6.5f) / 2f, r.yMax - 40f, 0f, 18f), keyText, selected ? rc : new Color(1f, 1f, 1f, 0.6f));
            for (float dx = 0f; dx < r.width - 20f; dx += 8f)
                Ui.Fill(new Rect(r.x + 10f + dx, r.yMax - 12f, 5f, 2f), rc.WithAlpha(selected ? 0.95f : hover ? 0.8f : 0.5f));
            if (!usable)
                Ui.Fill(r, CrtStyle.FeatherShade.WithAlpha(0.55f));
            else if (behind)
                Ui.Fill(r, CrtStyle.FeatherShade.WithAlpha(0.32f));
            float flash = me.OfferStart ? Seg(IntroElapsed, IntroRevealed(me, index), IntroRevealed(me, index) + StartFlash) : 1f;
            if (flash < 1f)  // the starting pick's lock: a flash in the card's colour (the ring is DrawPickIntroOver's)
                Ui.Fill(r, Color.Lerp(rc, Color.white, 0.6f).WithAlpha(0.6f * (1f - flash) * (1f - flash)));
        }

        /// A starting-pick card still rolling: face down in the screen's ink, a reel of piece shapes spinning down its tile
        /// (StartRollPos: fast and blurred, easing to a stop) that lands on the card's own piece just as it is revealed, the
        /// tile warming to the card's colour as it slows; "? ? ?" for its name.
        void DrawStartRolling(Player me, int index, Rect slot, float now)
        {
            Color rc = CrtStyle.Ink;
            int code = me.Offer != null && index < me.Offer.Length ? me.Offer[index] : 0;
            var r = new Rect(slot.x, slot.y + Mathf.Sin(now * 1.85f + index * 2.1f) * 2.5f, slot.width, slot.height);
            DrawCrtCardFrame(r, rc, false, false, false, now);
            const string chip = "ROLLING";
            float cw = 22f + chip.Length * 7.2f;
            DkTag(new Rect(r.center.x - cw / 2f, r.y + 14f, cw, 20f), chip, rc, 10, false);
            var tile = new Rect(r.center.x - 52f, r.y + 42f, 104f, 104f);
            DrawCrtTile(tile, rc, false);

            float pos = StartRollPos(me, index, IntroElapsed), speed = StartRollSpeed(me, index, IntroElapsed);
            float u = pos / StartRollTicks, warm = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.55f) / 0.45f));
            Color ink = Color.Lerp(rc, Color.Lerp(BossCardColor(code), Color.white, 0.1f), warm);
            var glyph = new Rect(tile.x + 12f, tile.y + 12f, tile.width - 24f, tile.height - 24f);  // where the revealed card draws its piece
            var clip = new Rect(tile.x + 3f, tile.y + 3f, tile.width - 6f, tile.height - 6f);
            GUI.BeginGroup(clip);
            var g = new Rect(glyph.x - clip.x, glyph.y - clip.y, glyph.width, glyph.height);
            int first = Mathf.FloorToInt(pos) - 1;
            bool rooms = !BossCards.IsKit(code) && !Expansion.IsShapePieceCard(BossCards.CardOf(code));
            for (int k = Mathf.Max(0, first); k <= Mathf.Min(StartRollTicks, first + 3); k++)
            {
                float blur = Mathf.Clamp01((speed - 4f) / 30f);  // a faint smear above each shape while it spins fast
                for (int ghost = blur > 0f ? 2 : 0; ghost >= 0; ghost--)
                    if (rooms)
                        DrawRollReelRoom(StartRollRoom(code, k), g, k - (pos - ghost * speed * 0.012f), warm, ghost == 0 ? 1f : blur * (0.35f / ghost));
                    else
                        DrawRollReelItem(StartRollShape(code, index, k), g, k - (pos - ghost * speed * 0.012f), ink, ghost == 0 ? 1f : blur * (0.35f / ghost));
            }
            GUI.EndGroup();
            // the reel's window: darker at the top and bottom edges
            for (int band = 0; band < 4; band++)
            {
                float a = 0.22f - band * 0.05f;
                Ui.Fill(new Rect(clip.x, clip.y + band * 4f, clip.width, 4f), new Color(0.01f, 0.012f, 0.03f, a));
                Ui.Fill(new Rect(clip.x, clip.yMax - (band + 1) * 4f, clip.width, 4f), new Color(0.01f, 0.012f, 0.03f, a));
            }
            float sweep = (now * 1.6f + index * 0.37f) % 1f;
            Ui.Fill(new Rect(tile.x + 4f, tile.y + 4f + sweep * (tile.height - 10f), tile.width - 8f, 2f), Color.Lerp(rc, Color.white, 0.5f).WithAlpha(0.55f * (1f - warm)));
            CrtUi.Title(new Rect(r.x + 8f, r.y + 148f, r.width - 16f, 36f), "? ? ?", 30, Color.Lerp(rc, Color.white, 0.55f), TextAnchor.MiddleCenter, fxReduced);
            Ui.Label(new Rect(r.x + 14f, r.y + 188f, r.width - 28f, 60f), "Your starting room: one of two, rolled for you.", 13, CrtStyle.Dim, TextAnchor.UpperCenter, false, true);
            for (float dx = 0f; dx < r.width - 20f; dx += 8f)
                Ui.Fill(new Rect(r.x + 10f + dx, r.yMax - 12f, 5f, 2f), rc.WithAlpha(0.35f));
        }

        /// The room at step k of a card's reel: the last is the card's own, the ones before it step back through the named rooms three at a time
        /// (so neighbours always differ); a vendor's reel ends on its card from the same ring.
        static PieceCard StartRollRoom(int code, int k)
        {
            int n = RoomCards.All.Length, back = StartRollTicks - k;
            var card = BossCards.IsKit(code) ? PieceCard.None : BossCards.CardOf(code);
            if (back <= 0)
                return card;
            int last = RoomCards.Is(card) ? (int)card - (int)PieceCard.Foundry : 0;
            return RoomCards.All[(((last - back * 3) % n) + n) % n].Card;
        }

        /// One room on the reel, `d` rooms from the middle: squashed and faded like a shape (DrawRollReelItem), so at d = 0 it is exactly the
        /// revealed card's picture; `warm`: how far its colour has come up from the screen's ink.
        static void DrawRollReelRoom(PieceCard card, Rect g, float d, float warm, float alpha)
        {
            float ang = d * 0.95f;
            if (Mathf.Abs(ang) >= Mathf.PI / 2f || alpha <= 0.01f)
                return;
            float squash = Mathf.Cos(ang), cy = g.center.y - Mathf.Sin(ang) * g.height * 0.78f;
            var ink = Color.Lerp(CrtStyle.Ink, Color.Lerp(CardColor(card).ToColor(), Color.white, 0.1f), warm).WithAlpha(alpha * Mathf.Pow(squash, 1.5f));
            string key = PixelArt.RoomKey(card);
            if (key == null)  // (a vendor: its own glyph, once it stops)
            {
                DrawCardGlyph(card, new Rect(g.x, cy - g.height * squash / 2f, g.width, g.height * squash), ink);
                return;
            }
            float h = g.height * squash, pic = Mathf.Min(g.width, g.height) * 0.86f;
            var tile = new Rect(g.x, cy - h / 2f, g.width, h);
            Ui.Fill(tile, ink.WithAlpha(ink.a * 0.22f));
            CrtKit.Frame(tile, 1f, ink.WithAlpha(ink.a * 0.7f));
            Ui.Icon(new Rect(g.center.x - pic / 2f, cy - pic * squash / 2f, pic, pic * squash), PixelArt.Get(key), new Color(1f, 1f, 1f, ink.a));
        }

        /// The shape at step k of card index's reel: the last (StartRollTicks) is the card's own piece, the ones before it
        /// step back through the shapes two at a time (so neighbours always differ), each card from a different start.
        static PieceShape StartRollShape(int code, int index, int k)
        {
            const int n = (int)PieceShape.TetL + 1;
            var card = BossCards.IsKit(code) ? PieceCard.None : BossCards.CardOf(code);
            int last = Expansion.IsShapePieceCard(card) ? (int)Expansion.ShapeOfPieceCard(card) : index * 4 % n;
            return (PieceShape)((((last - (StartRollTicks - k) * 2) % n) + n) % n);
        }

        /// One shape on the reel, d shapes from the middle (plus: above, still to come): on a drum, so it squashes and fades towards the
        /// window's edges; drawn like DrawCardGlyph, so at d = 0 it is exactly the revealed card's piece.
        static void DrawRollReelItem(PieceShape shape, Rect g, float d, Color ink, float alpha)
        {
            float ang = d * 0.95f;  // radians a shape apart on the drum
            if (Mathf.Abs(ang) >= Mathf.PI / 2f || alpha <= 0.01f)
                return;
            float squash = Mathf.Cos(ang), cy = g.center.y - Mathf.Sin(ang) * g.height * 0.78f;
            var cells = Expansion.PieceShapeOrients(shape)[0];
            var size = Expansion.PieceShapeSize(cells);
            float u = Mathf.Min(g.width / Mathf.Max(2, size[0]), g.height / Mathf.Max(2, size[1])), uy = u * squash;
            float gx = g.center.x - size[0] * u / 2f, gy = cy - size[1] * uy / 2f;
            var c = ink.WithAlpha(0.6f * alpha * Mathf.Pow(squash, 1.5f));
            foreach (var cell in cells)
                Ui.Fill(new Rect(gx + cell[0] * u + 1f, gy + cell[1] * uy + squash, u - 2f, Mathf.Max(0.5f, uy - 2f * squash)), c);
        }
    }
}
