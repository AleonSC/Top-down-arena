using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The "room kit gained" popup (Docs/RoomModifiers.md): when the team's kits (Game.RoomTokens) grow, a card drops in
    /// under the top of the HUD in the kit's colour: a little room glyph (a path's tiled floor, or the shop's coin), the
    /// kit's name, what it does, and the team's kits as pips with the new one lit. A chime plays; it drains over
    /// KitToastTime and fades. Several at once stack (at most 3). Client-side: it watches the synced list, so no message.
    /// Preview: KITTOAST=shop,FrozenLake,... [KITAGE=<s>] (Tools/Preview/ShotRoomKit.cs).
    public partial class ArenaApp
    {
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
