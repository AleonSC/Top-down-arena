using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The cards' pictures (PhosphorArt.cs) on screen: the wide art panel on a card (the picker's, the shop's), a small
    /// icon in a list, and glowing lines in the world.
    public sealed partial class ArenaApp
    {
        /// Draws a card's art panel, a little terminal screen filling `area`: the picture of that name ("": none, a blank screen),
        /// about `size` px, in the card's colour, with a refresh band rolling down. Returns the panel's rect, on whole screen pixels.
        Rect DrawCardPanel(Rect area, string name, Color rc, float size, bool selected, float dim, float now)
        {
            var r = OnPixels(area);
            if (selected)
                Ui.Glow(r, rc, 0.4f);
            float fine = Mathf.Min(1f, 8f * 24f / (size * scale));  // (past 8 texels to a cell, on a 4K screen, it's stretched)
            Ui.Icon(r, PhosphorArt.Panel(name, rc, Mathf.RoundToInt(r.width * scale * fine), Mathf.RoundToInt(r.height * scale * fine), size * scale * fine / 24f), dim);
            if (!fxReduced)
            {
                float h = r.height * 0.5f, at = Mathf.Lerp(-h, r.height, Mathf.Repeat(now, 3.4f) / 3.4f);
                var old = GUI.color;
                GUI.BeginGroup(r);
                GUI.color = Ui.Faded(rc.WithAlpha((selected ? 0.2f : 0.12f) * dim));
                GUI.DrawTexture(new Rect(0f, at, r.width, h), CardArt.Band());
                GUI.EndGroup();
                GUI.color = old;
            }
            CrtKit.Frame(r, 2f, rc.WithAlpha((selected ? 1f : 0.6f) * dim));
            return r;
        }

        /// A rect moved and sized to whole screen pixels, so a texture baked at that size stays sharp.
        Rect OnPixels(Rect r)
        {
            float x = Mathf.Round(r.x * scale) / scale, y = Mathf.Round(r.y * scale) / scale;
            return new Rect(x, y, Mathf.Max(1f, Mathf.Round(r.width * scale)) / scale, Mathf.Max(1f, Mathf.Round(r.height * scale)) / scale);
        }

        /// A card's or ability's picture on its own in a square, in a colour. False if there's none of that name.
        bool DrawCardIcon(Rect r, string name, Color ink, float alpha = 1f)
        {
            if (!PhosphorArt.Has(name))
                return false;
            r = OnPixels(r);
            Ui.Icon(r, PhosphorArt.Icon(name, ink, Mathf.Min(256, Mathf.RoundToInt(r.width * scale))), alpha);
            return true;
        }

        /// An ability's picture in its card's colour (gold for one no card gives), else its AbilityDef.Icon.
        void DrawAbilityIcon(Rect r, AbilityId id, float alpha = 1f)
        {
            var a = Upgrades.Ability(id);
            if (!DrawCardIcon(r, a.Name, AbilityInk(a.Name), alpha) && a.Icon != null)
                Ui.Icon(r, PixelArt.Get(a.Icon), alpha);
        }

        static Dictionary<string, Color> cardInks;

        static Color AbilityInk(string name)
        {
            if (cardInks == null)
            {
                cardInks = new Dictionary<string, Color>();
                foreach (var u in Upgrades.All)
                    cardInks[u.Name] = Upgrades.ColorOf(u).ToColor();
            }
            Color c;
            return cardInks.TryGetValue(name, out c) ? c : CrtStyle.Gold;
        }

        /// A card's picture drawn with GL, size px across, in glowing lines, squeezed sideways by `squeeze` (a turning card).
        void DrawCardLines(string name, V2 c, float size, float squeeze, Rgba ink)
        {
            var lines = PhosphorArt.StrokesOf(name);
            if (lines == null)
                return;
            float px = size / 24f, wide = Mathf.Max(0.9f, 0.4f * px);
            Rgba glow = ink.WithAlpha(0.22f), core = ink.Mix(Rgba.White, 0.45f);
            for (int pass = 0; pass < 2; pass++)
                foreach (var k in lines)
                {
                    V2 a = c + new V2((k.X0 - 12f) * px * squeeze, (k.Y0 - 12f) * px), b = c + new V2((k.X1 - 12f) * px * squeeze, (k.Y1 - 12f) * px);
                    if ((b - a).LengthSq < 0.04f)
                        b = a + new V2(wide * 0.8f, 0f);  // (a dot)
                    if (pass == 0 && !k.Faint)
                        Line(a, b, wide * 3f, glow);
                    else if (pass == 1)
                        Line(a, b, wide * (k.Faint ? 0.8f : 1f), k.Faint ? core.WithAlpha(0.7f) : core);
                }
        }
    }
}
