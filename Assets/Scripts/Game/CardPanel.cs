using UnityEngine;

namespace Arena
{
    /// The art panel on an upgrade card (the picker's, the shop's): its picture (CardPictures) over a scene glowing in the
    /// picture's own colour, with motes drifting up (cold colours: down, like snow) and rays turning behind the rarest.
    public sealed partial class ArenaApp
    {
        /// Draws a card's panel in the middle of `area`, the picture about `size` px. Both sit on whole screen pixels, an
        /// art pixel a whole number of them, so the pixels stay even at every resolution. Returns the panel's rect.
        Rect DrawCardPanel(Rect area, UpgradeDef u, Color rc, float size, bool selected, float dim, int seed, float now)
        {
            float px = Mathf.Max(1f, Mathf.Round(size * scale / 24f)) / scale;  // one art pixel
            int w = Mathf.FloorToInt(area.width / px + 0.01f), h = Mathf.FloorToInt(area.height / px + 0.01f);
            w -= w & 1;  // (even, as the picture is: it sits in the middle on the same grid)
            h -= h & 1;
            var r = new Rect(Mathf.Round((area.center.x - w * px / 2f) * scale) / scale, Mathf.Round((area.center.y - h * px / 2f) * scale) / scale, w * px, h * px);
            if (selected)
                Ui.Glow(r, rc, 0.4f);
            Color c = CardArt.Theme(u, rc);
            bool rays = u.Rarity >= Rarity.VeryRare;
            Ui.Icon(r, CardArt.Scene(c, w, h, rays, rays && !fxReduced ? (int)(now * 5f) % CardArt.SceneFrames : 0), dim);
            Color mote = Color.Lerp(c, Color.white, 0.45f);
            bool falls = c.b > c.g && c.r < 0.6f || c.g > 0.7f && c.b > 0.85f;
            for (int i = 0; i < w / 4; i++)
            {
                float life = Mathf.Repeat((fxReduced ? 0f : now * (0.16f + 0.05f * (i % 3))) + i * 0.37f, 1f);
                int mx = 1 + (int)(Mathf.Repeat(i * 0.618f + 0.11f * seed, 1f) * (w - 2)), my = 1 + (int)((falls ? life : 1f - life) * (h - 2));
                Ui.Fill(new Rect(r.x + mx * px, r.y + my * px, px, px), mote.WithAlpha(0.6f * dim * Mathf.Sin(life * Mathf.PI)));
            }
            Ui.Icon(new Rect(r.x + (w / 2 - 12) * px, r.y + (h / 2 - 12) * px, 24f * px, 24f * px), PixelArt.ForUpgrade(u), dim);
            CrtKit.Frame(r, 2f, rc.WithAlpha((selected ? 1f : 0.6f) * dim));
            return r;
        }
    }
}
