using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The "room kit gained" popup (Docs/RoomModifiers.md): when the team's kits (Game.RoomTokens) grow, a card drops in
    /// under the top of the HUD in the kit's colour: a little room glyph (a path's tiled floor, or the shop's coin), the
    /// kit's name, what it does, and the team's kits as pips with the new one lit. A chime plays; it drains over
    /// KitToastTime and fades. Several at once stack (at most 3). Client-side: it watches the synced list, so no message.
    /// Preview: KITTOAST=shop,FrozenLake,... [KITAGE=<s>] (Tools/Preview/ShotRoomKit.cs).
    /// Spending one flashes the room it changed (KitSpentTime): in the world (DrawKitSpentRoom: a wash in the new kind's
    /// colour, a scan line, a bright rim, its new name rising off it), and on the Room kits map and the build map
    /// (DrawKitSpentOnMap). Also client-side: a plain room's kind changing in the synced map. Preview KITSPENT=<room>[,<s>].
    public partial class ArenaApp
    {
        public const float KitSpentTime = 1.6f;  // seconds a changed room flashes
        readonly Dictionary<int, float> kitSpent = new Dictionary<int, float>();  // room index (into Game.Expanded) -> Time.unscaledTime it changed
        readonly List<ExpansionRoom> kitRoomsWas = new List<ExpansionRoom>();
        Game kitRoomsGame;
        int kitRoomsFrame = -1;
        internal float kitSpentAgeOverride = -1f;  // Tools/Preview: a fixed age

        /// Once a frame: a room that was plain and is now a shop or a floor, same box, was just given a kit.
        void WatchKitRooms()
        {
            if (kitRoomsFrame == Time.frameCount || kitSpentAgeOverride >= 0f)
                return;
            kitRoomsFrame = Time.frameCount;
            var rooms = game.Expanded;
            float now = Time.unscaledTime;
            if (kitRoomsGame != game)
            {
                kitRoomsGame = game;
                kitSpent.Clear();
            }
            else
                for (int i = 0; i < rooms.Count && i < kitRoomsWas.Count; i++)
                {
                    ExpansionRoom o = kitRoomsWas[i], n = rooms[i];
                    if (o.X == n.X && o.Y == n.Y && o.W == n.W && o.H == n.H && o.Kind == RoomKind.Combat && (n.Kind == RoomKind.Shop || n.Kind == RoomKind.Floor))
                        kitSpent[i] = now;
                }
            kitRoomsWas.Clear();
            kitRoomsWas.AddRange(rooms);
        }

        /// Tools/Preview: room i just took a kit, age seconds ago.
        internal void PreviewKitSpent(int room, float age)
        {
            kitRoomsGame = game;
            kitRoomsWas.Clear();
            kitRoomsWas.AddRange(game.Expanded);
            kitSpentAgeOverride = age;
            kitSpent.Clear();
            kitSpent[room] = Time.unscaledTime;
        }

        /// How far through its flash area i's room is (0 to 1), or -1 if it isn't flashing.
        float KitSpentK(int area)
        {
            WatchKitRooms();
            float born;
            if (area < 1 || !kitSpent.TryGetValue(area - 1, out born))
                return -1f;
            float age = kitSpentAgeOverride >= 0f ? kitSpentAgeOverride : Time.unscaledTime - born;
            if (age >= KitSpentTime)
            {
                if (kitSpentAgeOverride < 0f)
                    kitSpent.Remove(area - 1);
                return -1f;
            }
            return Mathf.Clamp01(age / KitSpentTime);
        }

        static Rgba KitRoomInk(RoomArea a) => a.Kind == RoomKind.Shop ? ShopInk : Paths.Get(a.Floor).Accent;

        /// DrawRoomsFloor: one box of a room that just took a kit (area i).
        void DrawKitSpentRoom(World wd, int i, RoomArea a)
        {
            float k = KitSpentK(i);
            if (k < 0f)
                return;
            var ink = KitRoomInk(a);
            float flash = (1f - k) * (1f - k);
            FillRect(a.Min.X, a.Min.Y, a.Size.X, a.Size.Y, ink.WithAlpha(0.3f * flash));
            if (!FxCalm)
            {
                float y = a.Min.Y + a.Size.Y * Mathf.Clamp01(k * 1.4f);  // the scan line: the new floor rolls in top to bottom
                float sa = Mathf.Clamp01(1f - k * 1.4f);
                Line(new V2(a.Min.X, y), new V2(a.Max.X, y), 9f, ink.WithAlpha(0.25f * sa));
                Line(new V2(a.Min.X, y), new V2(a.Max.X, y), 3f, Rgba.White.WithAlpha(0.9f * sa));
            }
            var rim = ink.WithAlpha(0.95f * flash + 0.1f);
            foreach (var seg in wd.Rim(i, 10f))
                Line(seg[0], seg[1], 3f + 3f * flash, rim);
        }

        /// The HUD: a room that just took a kit says what it became, rising off its middle.
        void DrawKitSpentLabels()
        {
            if (!game.ExpandingOn && kitSpentAgeOverride < 0f)
                return;
            var wd = game.CurrentWorld;
            for (int i = 1; i < wd.Areas.Length; i++)
            {
                float k = KitSpentK(i);
                var a = wd.Areas[i];
                if (k < 0f || i - 1 >= game.Expanded.Count || Expansion.HeadOf(game.Expanded, i - 1) != i - 1)
                    continue;  // (one label for a room of several boxes)
                V2 at = ToUi(a.Mid);
                float al = Mathf.Clamp01(k / 0.1f) * Mathf.Clamp01((1f - k) / 0.3f);
                float rise = FxCalm ? 0f : 26f * k;
                var ink = KitRoomInk(a).ToColor();
                string name = a.Kind == RoomKind.Shop ? "SHOP" : Paths.Get(a.Floor).Name.ToUpperInvariant() + " FLOOR";
                Ui.Shadowed(new Rect(at.X - 200f, at.Y - 30f - rise, 400f, 30f), name, 24, ink.WithAlpha(al));
                Ui.Label(new Rect(at.X - 200f, at.Y - 2f - rise, 400f, 18f), "ROOM KIT SPENT", 11, new Color(1f, 1f, 1f, 0.75f * al), TextAnchor.MiddleCenter, true);
            }
        }

        /// The Room kits map and the build map (ExpansionUi.cs), inside their GL pass: area i, just changed, flashes.
        void DrawKitSpentOnMap(World wd, int i, System.Func<V2, V2> M)
        {
            float k = KitSpentK(i);
            if (k < 0f)
                return;
            var a = wd.Areas[i];
            var ink = KitRoomInk(a);
            float flash = (1f - k) * (1f - k);
            V2 p0 = M(a.Min), p1 = M(a.Max);
            RoomMapRect(p0.X, p0.Y, p1.X - p0.X, p1.Y - p0.Y, ink.WithAlpha(0.55f * flash));
            RimFrame(wd, i, M, 2.5f, ink.WithAlpha(0.4f + 0.6f * flash));
            if (!FxCalm)  // a ring of its outline pushing out
            {
                float g = 4f + 14f * k;
                RoomMapFrame(p0.X - g, p0.Y - g, p1.X - p0.X + 2f * g, p1.Y - p0.Y + 2f * g, 2f, ink.WithAlpha(0.8f * (1f - k)));
            }
        }

        public const float KitToastTime = 4.5f;  // seconds a kit's popup stays up
        const float KitToastW = 460f, KitToastH = 78f, KitToastY = 176f;  // (under the boss gate's toast)

        sealed class KitToast { public RoomToken Kit; public float Born; public int Held, Slot; }
        readonly List<KitToast> kitToasts = new List<KitToast>();
        Game kitsGame;          // the game the count below belongs to
        int kitsSeen;           // kits held last frame
        float kitsSince;        // Time.unscaledTime the count was first seen (a join's first sync isn't a gain)
        internal float kitToastAgeOverride = -1f;  // Tools/Preview: a fixed age for every popup

        static Rgba KitInk(RoomToken k) => k.Kind == RoomKind.Shop ? ShopInk : Paths.Get(k.Floor).Accent;

        /// Tools/Preview: show these kits' popups as just gained.
        internal void PreviewKitToasts(List<RoomToken> kits, float age)
        {
            kitsGame = game;
            kitsSeen = game.RoomTokens.Count;
            kitsSince = -10f;
            kitToastAgeOverride = age;
            kitToasts.Clear();
            for (int i = 0; i < kits.Count; i++)
                kitToasts.Add(new KitToast { Kit = kits[i], Born = Time.unscaledTime, Held = kitsSeen - kits.Count + i + 1, Slot = kitsSeen - kits.Count + i });
        }

        /// Spots new kits in the synced list and queues their popups.
        void WatchKits()
        {
            var kits = game.RoomTokens;
            float now = Time.unscaledTime;
            if (kitsGame != game || !game.ExpandingOn)
            {
                kitsGame = game;
                kitsSeen = kits.Count;
                kitsSince = now;
                kitToasts.Clear();
                return;
            }
            if (kits.Count > kitsSeen && now - kitsSince > 2f)
            {
                for (int i = kitsSeen; i < kits.Count; i++)
                    kitToasts.Add(new KitToast { Kit = kits[i], Born = now + (i - kitsSeen) * 0.35f, Held = i + 1, Slot = i });
                sounds.Play(Sfx.PickRare, 0.6f, now);
            }
            kitsSeen = kits.Count;
        }

        /// The HUD (Hud.cs): the popups, newest at the top.
        void DrawKitToasts()
        {
            if (kitToastAgeOverride < 0f)
                WatchKits();
            float now = Time.unscaledTime;
            kitToasts.RemoveAll(k => kitToastAgeOverride < 0f && now - k.Born > KitToastTime);
            int shown = 0;
            for (int i = kitToasts.Count - 1; i >= 0 && shown < 3; i--)
            {
                var k = kitToasts[i];
                float age = kitToastAgeOverride >= 0f ? kitToastAgeOverride : now - k.Born;
                if (age < 0f)
                    continue;  // (a second kit at once waits its turn)
                DrawKitToast(k, age, KitToastY + shown * (KitToastH + 8f));
                shown++;
            }
        }

        void DrawKitToast(KitToast k, float age, float y)
        {
            bool calm = FxCalm;
            float inT = Mathf.Clamp01(age / 0.3f), ease = 1f - (1f - inT) * (1f - inT) * (1f - inT);
            float a = inT * Mathf.Clamp01((KitToastTime - age) / 0.6f);
            var ink = KitInk(k.Kit).ToColor();
            var r = new Rect(W / 2f - KitToastW / 2f, y - (calm ? 0f : 18f * (1f - ease)), KitToastW, KitToastH);
            var was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);

            DkHud(r, ink);
            Ui.Fill(new Rect(r.x, r.y, r.width, r.height), ink.WithAlpha(0.06f));
            float life = Mathf.Clamp01(1f - age / KitToastTime);  // the timer: a bar along the top that drains
            Ui.Fill(new Rect(r.x, r.y, r.width, 3f), ink.WithAlpha(0.25f));
            Ui.Fill(new Rect(r.x, r.y, r.width * life, 3f), ink);
            if (!calm && age < 0.7f)  // the arrival: a bright band sweeps across
            {
                float sx = r.x + (r.width + 80f) * (age / 0.7f) - 80f;
                float x0 = Mathf.Max(r.x, sx), x1 = Mathf.Min(r.xMax, sx + 60f);
                if (x1 > x0)
                    Ui.Fill(new Rect(x0, r.y + 3f, x1 - x0, r.height - 3f), new Color(1f, 1f, 1f, 0.12f * (1f - age / 0.7f)));
            }

            var icon = new Rect(r.x + 12f, r.y + 12f, 56f, 56f);
            DrawKitGlyph(k.Kit, icon, ink, age, calm);

            float tx = icon.xMax + 14f, tw = r.xMax - tx - 12f;
            HudCrt(new Rect(tx, r.y + 7f, tw, 16f), "ROOM KIT GAINED", 12, ink);
            HudCrt(new Rect(tx, r.y + 22f, tw, 30f), k.Kit.Name.ToUpperInvariant(), 24, Color.white);
            string what = k.Kit.Kind == RoomKind.Shop ? "Turns a room into a shop" : "Gives a room " + Paths.Get(k.Kit.Floor).Name + " ground";
            Ui.Label(new Rect(tx, r.y + 52f, tw, 18f), what + "  ·  spend it in a building round", 11, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft);

            // the team's kits as pips, top right; the new one lit and pulsing
            const float pip = 9f, gap = 4f;
            float px = r.xMax - 12f - Expansion.MaxTokens * (pip + gap) + gap;
            for (int i = 0; i < Expansion.MaxTokens; i++)
            {
                var pr = new Rect(px + i * (pip + gap), r.y + 10f, pip, pip);
                bool held = i < k.Held, fresh = i == k.Slot;
                float pulse = calm ? 1f : 0.65f + 0.35f * Mathf.Sin(age * 9f);
                if (fresh)
                    Ui.Fill(new Rect(pr.x - 2f, pr.y - 2f, pip + 4f, pip + 4f), ink.WithAlpha(0.35f * pulse));
                Ui.Fill(pr, held ? (fresh ? Color.white : ink.WithAlpha(0.8f)) : ink.WithAlpha(0.12f));
                if (!held)
                    CrtKit.Frame(pr, 1f, ink.WithAlpha(0.4f));
            }
            Ui.Label(new Rect(px - 60f, r.y + 6f, 54f, 16f), k.Held + " / " + Expansion.MaxTokens, 11, ink.WithAlpha(0.85f), TextAnchor.MiddleRight, true);

            GUI.color = was;
        }

        /// A little room from above: walls with a door gap at the bottom, and inside a path's floor tiles or the shop's coin.
        void DrawKitGlyph(RoomToken kit, Rect r, Color ink, float age, bool calm)
        {
            Ui.Fill(r, new Color(0f, 0f, 0f, 0.4f));
            if (kit.Kind == RoomKind.Shop)
            {
                Ui.Fill(r, ink.WithAlpha(0.1f));
                float bob = calm ? 0f : Mathf.Sin(age * 4f) * 1.5f;
                var c = new Rect(r.center.x - 15f, r.center.y - 16f + bob, 30f, 30f);
                Ui.Dot(new Rect(c.x - 4f, c.y - 4f, c.width + 8f, c.height + 8f), ink.WithAlpha(0.2f));
                Ui.Dot(c, ink);
                Ui.Dot(new Rect(c.x + 4f, c.y + 4f, c.width - 8f, c.height - 8f), new Color(ink.r * 0.75f, ink.g * 0.75f, ink.b * 0.75f), true);
                Ui.Label(c, "$", 18, new Color(0.25f, 0.17f, 0f), TextAnchor.MiddleCenter, true);
            }
            else
            {
                const int n = 4;
                float cell = (r.width - 8f) / n;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        float lit = calm ? 0f : Mathf.Clamp01(1f - Mathf.Abs(age * 6f - (i + j)) / 1.5f);  // tiles light in a diagonal wave
                        Ui.Fill(new Rect(r.x + 4f + i * cell + 1f, r.y + 4f + j * cell + 1f, cell - 2f, cell - 2f),
                            ink.WithAlpha(((i + j) % 2 == 0 ? 0.6f : 0.32f) + 0.4f * lit));
                    }
            }
            CrtKit.Frame(r, 2f, ink);
            Ui.Fill(new Rect(r.center.x - 8f, r.yMax - 2f, 16f, 2f), CrtStyle.Bg);  // the door
        }
    }
}
