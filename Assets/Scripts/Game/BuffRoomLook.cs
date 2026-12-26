using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// How a guarded room looks (Core/BuffRooms.cs, Docs/BuffRooms.md): a buff room's floor (its icon under the machine, four conduits to its walls),
    /// a ring of red lamps round the middle, one a guard, that go to the room's colour as the guards fall; then the turn-on: a wave of light
    /// across the floor, the conduits filling, the card at the top of the screen (DrawRoomOnCard). The machines are Views/Models/RoomMachines.cs.
    /// With them the tag under a room's middle (what it is, how many guards are left) and the HUD's row of the rooms you have on.
    /// Preview: BUFFROOM=<card>[:<state>] (Tools/Preview/ShotBuffRooms.cs).
    public partial class ArenaApp
    {
        const float RoomOnTime = 1.6f, RoomCardTime = 4.2f;
        static readonly Rgba GuardRed = new Rgba(1f, 0.26f, 0.28f);

        readonly Dictionary<long, int> roomGuardsMost = new Dictionary<long, int>();  // a room's most guards seen, so its ring keeps its size

        /// A room's colour: a named room's own, else its kind's.
        static Rgba AreaInk(RoomArea a)
        {
            var d = RoomCards.Of(a.Card);
            return d != null ? d.Ink : KindInk(a.Kind, a.Floor);
        }

        static Rgba RoomInk(ExpansionRoom r)
        {
            var d = r.Floating ? null : RoomCards.OfRoom(r);
            return d != null ? d.Ink : KindInk(r.Kind, r.Floor);
        }

        /// Seconds since this room turned on (99: long ago); below 0: it's off.
        float RoomOnAge(ExpansionRoom r) => !r.On ? -1f : game.BuffOnAt.TryGetValue(Game.RoomKey(r), out float at) ? Mathf.Max(0f, game.AnimT - at) : 99f;

        /// A buff room's floor and machine, or a relic room's guard ring (room i of the world, Expanded[i - 1]).
        void DrawGuardedRoom(World wd, int i, RoomArea a)
        {
            var r = game.Expanded[i - 1];
            var def = RoomCards.Of(a.Card);
            if (def == null || !Expansion.Guarded(r))
                return;
            float t = game.AnimT, age = RoomOnAge(r), on = age < 0f ? 0f : Mathf.Clamp01(age / RoomOnTime);
            var ink = def.Ink;
            var dim = new Rgba(0.42f, 0.46f, 0.54f);
            var lit = dim.Mix(ink, 0.35f + 0.65f * on);
            bool buff = r.Kind == RoomKind.Buff;
            V2 c = buff ? a.Spot : a.Mid;
            if (buff)
            {
                FillRect(a.Min.X, a.Min.Y, a.Size.X, a.Size.Y, ink.WithAlpha(0.02f + 0.05f * on));
                float reach = on * (a.Size.X + a.Size.Y) * 0.5f;
                for (int k = 0; k < 4; k++)  // the conduits, from the machine out to each wall: dead, then filling and pulsing
                {
                    V2 d = k == 0 ? new V2(1f, 0f) : k == 1 ? new V2(-1f, 0f) : k == 2 ? new V2(0f, 1f) : new V2(0f, -1f), n = new V2(-d.Y, d.X);
                    float len = k == 0 ? a.Max.X - c.X : k == 1 ? c.X - a.Min.X : k == 2 ? a.Max.Y - c.Y : c.Y - a.Min.Y;
                    const float from = 108f;
                    len -= 24f;
                    if (len <= from)
                        continue;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Line(c + d * from + n * (7f * s), c + d * len + n * (7f * s), 2f, dim.WithAlpha(0.28f));
                        if (on > 0f)
                            Line(c + d * from + n * (7f * s), c + d * Mathf.Min(len, Mathf.Max(from, reach)) + n * (7f * s), 2.5f, ink.WithAlpha(0.65f));
                    }
                    if (on >= 1f)
                        for (float at = from + Mathf.Repeat(t * 130f, 90f); at < len - 16f; at += 90f)
                            Line(c + d * at, c + d * (at + 16f), 6f, ink.Mix(Rgba.White, 0.35f).WithAlpha(0.8f * Mathf.Clamp01((len - at) / 80f)));
                }
                Circle(c, 100f, new Rgba(0.02f, 0.03f, 0.05f, 0.55f), 40);
                Arc(c, 100f, 2f, lit.WithAlpha(0.35f + 0.35f * on), 48);
                if (on > 0f)
                {
                    Circle(c, 92f, ink.WithAlpha((0.1f + 0.04f * Mathf.Sin(t * 2.4f)) * on), 40);
                    for (int k = 0; k < 6; k++)  // dashes turning round it
                        Arc(c, 74f, 3f, ink.WithAlpha(0.6f * on), 8, t * 0.6f + k * MathX.Tau / 6f, 0.55f);
                }
            }
            DrawGuardLamps(c, buff ? 88f : 112f, r, i - 1, ink, t);
            if (age >= 0f && age < RoomOnTime)  // it turns on: a wave of light out to the walls
            {
                float k = age / RoomOnTime, far = Mathf.Max(a.Size.X, a.Size.Y) * 0.72f;
                FillRect(a.Min.X, a.Min.Y, a.Size.X, a.Size.Y, ink.WithAlpha(0.32f * (1f - k) * (1f - k)));
                for (int w = 0; w < 3; w++)
                {
                    float q = k * 1.25f - w * 0.1f;
                    if (q > 0f && q < 1f)
                        Arc(c, 60f + (far - 60f) * (1f - (1f - q) * (1f - q)), 9f - 2.5f * w, ink.Mix(Rgba.White, 0.5f - 0.2f * w).WithAlpha((1f - q) * 0.9f), 56);
                }
            }
            if (buff && on > 0f)  // lit along its walls while it's on
                foreach (var seg in wd.Rim(i, 26f))
                    RimLineCut(wd, seg[0], seg[1], 3f, ink.WithAlpha(0.45f * on));
            if (!buff)
                return;
            if (Pv3D && msOn)
            {
                DrawRoomMachine(i, c, (BuffRoomId)r.Mini, on, t, ink);
                return;
            }
            Polygon(c, 46f, 8, MathX.Tau / 16f, new Rgba(0.04f, 0.048f, 0.065f));  // (from above: its picture on a plate)
            Arc(c, 44f, 3f, lit.WithAlpha(0.8f), 8, MathX.Tau / 16f);
            DrawCardLines(RoomArt(a.Card), c, 60f, 1f, ink);
        }

        /// The ring of lamps round a guarded room's middle: one a guard, red while it stands, in the room's colour once it's down.
        void DrawGuardLamps(V2 c, float radius, ExpansionRoom r, int index, Rgba ink, float t)
        {
            long key = Game.RoomKey(r);
            int left = game.GuardsLeft(index);
            if (r.On)
            {
                roomGuardsMost.Remove(key);
                return;
            }
            int most = Mathf.Max(left, roomGuardsMost.TryGetValue(key, out int m) ? m : 0);
            if (most == 0)
                return;
            roomGuardsMost[key] = most;
            float step = MathX.Tau / most, pulse = 0.6f + 0.4f * Mathf.Sin(t * 4f);
            for (int k = 0; k < most; k++)
            {
                bool down = k >= left;
                var col = down ? ink.Mix(Rgba.White, 0.25f).WithAlpha(0.95f) : GuardRed.WithAlpha(0.45f + 0.5f * pulse);
                Arc(c, radius, down ? 7f : 5f, col, 5, -MathX.Tau / 4f + k * step + step * 0.12f, step * 0.76f);
            }
        }

        // --- The HUD ---------------------------------------------------------------------------------------------------------

        /// In a guarded room: its name and how many guards are left, under its middle; by a machine that's on: what it gives and costs you.
        void DrawGuardedRoomTag()
        {
            var me = game.Me;
            if (me == null || me.Downed || !game.ExpandingOn)
                return;
            var wd = game.CurrentWorld;
            for (int i = 1; i < wd.Areas.Length && i <= game.Expanded.Count; i++)
            {
                var a = wd.Areas[i];
                var r = game.Expanded[i - 1];
                if (!Expansion.Guarded(r) || !a.Contains(me.Pos, 30f) || r.Arriving)
                    continue;
                var def = RoomCards.Of(a.Card);
                bool buff = r.Kind == RoomKind.Buff;
                V2 c = buff ? a.Spot : a.Mid;
                if (def == null || r.On && (!buff || r.Mini == (byte)BuffRoomId.LootRoom || game.AnimT - game.BuffOnLastAt < RoomCardTime || me.Pos.DistanceTo(c) > 270f))
                    return;
                var ink = def.Ink.ToColor();
                bool over = me.Pos.Y > c.Y;  // (on the side of the machine you aren't on, so it doesn't cover you)
                V2 q = ToUi(c + new V2(0f, over ? (buff ? -118f : -140f) : buff ? 112f : 130f));
                if (r.On)
                {
                    float pw = 28f + Mathf.Max(Ui.TextWidth(def.Gives, 11, false), Ui.TextWidth(def.Costs, 11, false));
                    var p = new Rect(q.X - pw / 2f, over ? q.Y - 88f : q.Y, pw, 62f);
                    Ui.Fill(p, CrtStyle.DeepShade.WithAlpha(0.9f));
                    DkBox(p, ink, 0.7f);
                    Ui.Label(new Rect(p.x, p.y + 4f, p.width, 18f), def.Name.ToUpperInvariant(), 12, ink, TextAnchor.MiddleCenter, true);
                    Ui.Label(new Rect(p.x + 6f, p.y + 22f, p.width - 12f, 17f), def.Gives, 11, Color.white, TextAnchor.MiddleCenter);
                    Ui.Label(new Rect(p.x + 6f, p.y + 39f, p.width - 12f, 17f), def.Costs, 11, CrtStyle.Blocked, TextAnchor.MiddleCenter);
                    return;
                }
                int left = game.GuardsLeft(i - 1);
                if (left == 0)
                    return;
                string text = left + (left == 1 ? " GUARD LEFT" : " GUARDS LEFT");
                float w = 34f + Mathf.Max(def.Name.Length * 8f, text.Length * 7.4f);
                var b = new Rect(q.X - w / 2f, over ? q.Y - 66f : q.Y, w, 40f);
                Ui.Fill(b, CrtStyle.DeepShade.WithAlpha(0.85f));
                DkBox(b, ink, 0.6f);
                Ui.Label(new Rect(b.x, b.y + 3f, b.width, 18f), def.Name.ToUpperInvariant(), 12, ink, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(b.x, b.y + 20f, b.width, 16f), text, 11, CrtStyle.HudDanger, TextAnchor.MiddleCenter, true);
                return;
            }
        }

        /// A buff room turned on: a card at the top of the screen, its icon, its name, and what the whole stack of them gives and costs now.
        void DrawRoomOnCard()
        {
            float age = game.AnimT - game.BuffOnLastAt;
            if (age < 0f || age > RoomCardTime || !game.ExpandingOn)
                return;
            var def = RoomCards.Of((PieceCard)((int)PieceCard.Foundry + (int)game.BuffOnLast - 1));
            if (def == null)
                return;
            int n = Mathf.Max(1, game.BuffCount(def.Buff));
            bool loot = def.Buff == BuffRoomId.LootRoom;
            float a = Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01((RoomCardTime - age) / 0.5f), open = FxCalm ? 1f : 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 0.35f), 3f);
            float keep = Ui.Alpha;
            Ui.Alpha = keep * a;
            var ink = def.Ink.ToColor();
            float w = 400f * Mathf.Max(0.2f, open);
            var r = new Rect(W / 2f - w / 2f, 138f, w, 74f);
            Ui.Fill(r, CrtStyle.DeepShade.WithAlpha(0.92f));
            DkBox(r, ink, 1f);
            if (open > 0.85f)
            {
                var tile = new Rect(r.x + 11f, r.y + 11f, 52f, 52f);
                Ui.Fill(tile, ink.WithAlpha(0.16f));
                CrtKit.Frame(tile, 1f, ink.WithAlpha(0.8f));
                DrawCardIcon(new Rect(tile.x + 3f, tile.y + 3f, 46f, 46f), RoomArt(def.Card), ink);
                float x = tile.xMax + 14f, tw = r.xMax - x - 12f;
                Ui.Label(new Rect(x, r.y + 8f, tw, 24f), def.Name.ToUpperInvariant() + (loot ? " CLEARED" : " ONLINE"), 18, ink, TextAnchor.MiddleLeft, true);
                if (n > 1 && !loot)
                    DkTag(new Rect(r.xMax - 56f, r.y + 11f, 44f, 19f), "× " + n, ink, 11);
                Ui.Label(new Rect(x, r.y + 32f, tw, 17f), loot ? "Three chests are yours" : RoomCards.TotalGives(def.Buff, n), 12, Color.white, TextAnchor.MiddleLeft, true);
                if (!loot)
                    Ui.Label(new Rect(x, r.y + 49f, tw, 16f), RoomCards.TotalCosts(def.Buff, n), 11, CrtStyle.Blocked, TextAnchor.MiddleLeft);
            }
            if (age < 0.5f)
                Ui.Fill(r, Color.Lerp(ink, Color.white, 0.6f).WithAlpha(0.5f * (1f - age / 0.5f)));
            Ui.Alpha = keep;
        }

        /// The corner HUD's ROOMS row (HudModes.cs): the buff rooms that are on, an icon a kind with its count, right to left. False: none.
        bool MiniRooms(Rect row, float a)
        {
            float x = row.xMax;
            for (int i = RoomCards.All.Length - 1; i >= 0; i--)
            {
                var d = RoomCards.All[i];
                int n = LastingBuffs(d);
                if (n == 0)
                    continue;
                if (x == row.xMax)
                {
                    MiniBack(row, a, 3f);
                    MiniText(new Rect(row.x, row.y, 60f, 16f), "ROOMS", 16, MiniDim, a);
                }
                var ink = d.Ink.ToColor();
                if (n > 1)
                {
                    x -= 8f;
                    MiniText(new Rect(x - 2f, row.y, 12f, 16f), CountText(n), 16, ink, a);
                }
                x -= 17f;
                float flash = game.BuffOnLast == d.Buff ? Mathf.Clamp01(1f - (game.AnimT - game.BuffOnLastAt) / 3f) : 0f;  // (the one that just turned on)
                if (flash > 0f)
                    Ui.Fill(new Rect(x - 1f, row.y - 1f, 18f, 18f), ink.WithAlpha(0.45f * flash * a));
                DrawCardIcon(new Rect(x, row.y, 16f, 16f), RoomArt(d.Card), ink, a);
                x -= 7f;
            }
            return x < row.xMax;
        }

        /// How many of this room are on, if it's one that lasts (a Loot Room pays once).
        int LastingBuffs(RoomCardDef d) => d.Buff == BuffRoomId.None || d.Buff == BuffRoomId.LootRoom ? 0 : game.BuffCount(d.Buff);

        static readonly string[] countTexts = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };  // (a frame builds no strings)
        static string CountText(int n) => n < countTexts.Length ? countTexts[n] : "9+";

        /// The maps, after their GL pass: each named room's picture in its middle, at most `most` px, dimmed while its guards stand.
        void DrawRoomMapIcons(System.Func<V2, V2> M, Rect map, float most)
        {
            if (Event.current.type != EventType.Repaint || !game.ExpandingOn)
                return;
            var wd = game.CurrentWorld;
            for (int i = 1; i < wd.Areas.Length && i <= game.Expanded.Count; i++)
            {
                var a = wd.Areas[i];
                if (a.Card == PieceCard.None)
                    continue;
                V2 p0 = M(a.Min), p1 = M(a.Max);
                float px = Mathf.Min(most, Mathf.Min(p1.X - p0.X, p1.Y - p0.Y) * 0.62f);
                var mid = new Vector2((p0.X + p1.X) / 2f, (p0.Y + p1.Y) / 2f);
                if (px < 6f || mid.x - px / 2f < map.x || mid.x + px / 2f > map.xMax || mid.y - px / 2f < map.y || mid.y + px / 2f > map.yMax)
                    continue;
                var r = game.Expanded[i - 1];
                DrawRoomMapIcon(a.Card, mid, px, Expansion.Guarded(r) && !r.On ? 0.4f : 1f);
            }
        }

        /// A named room's icon in the middle of its box on a map (`px`: its size).
        void DrawRoomMapIcon(PieceCard card, Vector2 mid, float px, float alpha = 1f)
        {
            string art = RoomArt(card);
            px = Mathf.Floor(px / 2f) * 2f;  // (a zooming map: only a few sizes to bake)
            if (art != null)
                DrawCardIcon(new Rect(mid.x - px / 2f, mid.y - px / 2f, px, px), art, CardColor(card).ToColor(), alpha);
        }
    }
}
