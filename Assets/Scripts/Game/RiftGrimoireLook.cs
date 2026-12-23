using UnityEngine;

namespace Arena
{
    /// The DPS Arcanist's Rift Orb and Grimoire looks (Core/RiftOrb.cs, Core/Grimoire.cs), in the Arcanist's violet and gold.
    ///   Rift Orb (DrawZone): in flight a dark core in a violet halo trailing motes; landed, a well: an ink pool, a tilted violet
    ///     accretion ring turning round a black core, streaks spiralling in, gold runes falling toward the middle, a time arc and
    ///     a gold pip for each enemy caught. Its collapse (FxKind.RiftCollapse): an in-rush of rings, a white flash and a gold
    ///     burst ring with runes flung out.
    ///   Grimoire (DrawMinion): an indigo tome open at your shoulder, the open page's glyph glowing over it (Bolt a dart, Chain
    ///     a zig-zag, Nova a ring), its pages flipping as a page is cast (Minion.Wind), a gold bookmark while a page is held.
    ///     Its Bolt (KitLook.Shot), Chain arc (FxKind.GrimoireArc) and Nova (FxKind.GrimoireNova).
    /// Preview: `ARCANIST=rift|grimoire ZOOM=1.8 Tools/Preview/shot.sh x hud 1 1 3` (Tools/Preview/ShotArcanist.cs).
    public partial class ArenaApp
    {
        static readonly Rgba RiftCore = new Rgba(0.05f, 0.03f, 0.1f), RiftWhite = new Rgba(1f, 0.97f, 1f);
        static readonly Rgba TomeCover = new Rgba(0.22f, 0.14f, 0.46f), TomeEdge = new Rgba(0.36f, 0.24f, 0.66f), TomePage = new Rgba(0.96f, 0.92f, 0.82f);

        // --- Rift Orb ------------------------------------------------------------------------

        void DrawRiftOrb(Zone z, float t)
        {
            V2 c = z.Pos;
            if (z.Radius <= Game.RiftFlyR + 1f)
            {
                DrawRiftOrbFlying(c, t, z.Id);
                return;
            }
            float R = z.Radius, life = z.Duration > 0f ? Mathf.Clamp01(z.T / z.Duration) : 1f;
            float open = Mathf.Clamp01((z.Duration - z.T) / 0.25f);  // it spreads open as it lands
            R *= 0.6f + 0.4f * open;
            float late = life < 0.2f ? (Mathf.Sin(t * 30f) > 0f ? 1f : 0.7f) : 1f;  // about to fizzle: it flickers
            Circle(c, R + 6f, ArcInk.WithAlpha(0.35f), 40);  // the ink pool
            GlowDisc(c, R * 1.5f, ArcViolet, 0.22f * late);
            for (int i = 0; i < 3; i++)  // ripples falling inward
            {
                float ph = Mathf.Repeat(t * 0.9f + i / 3f + z.Id * 0.13f, 1f);
                Arc(c, R * (1f - ph * 0.85f), 1.4f, ArcViolet.WithAlpha(0.4f * ph * late), 36);
            }
            for (int k = 0; k < 5; k++)  // streaks spiralling in
            {
                float a0 = -t * 2.8f + MathX.Tau * k / 5f + z.Id;
                V2 prev = c + V2.FromAngle(a0) * R;
                for (int s = 1; s <= 10; s++)
                {
                    float u = s / 10f;
                    V2 at = c + V2.FromAngle(a0 - u * 2.2f) * (R * (1f - 0.82f * u));
                    Line(prev, at, 1.8f * (1f - 0.5f * u), ArcLite.WithAlpha(0.32f * (0.3f + 0.7f * u) * late));
                    prev = at;
                }
            }
            // The tilted accretion ring: an ellipse turning round the core, its near side brighter.
            float tilt = 0.42f, spin = t * 3.2f + z.Id;
            V2 last = default(V2);
            for (int s = 0; s <= 40; s++)
            {
                float a = MathX.Tau * s / 40f;
                V2 at = c + new V2(Mathf.Cos(a) * R * 0.48f, Mathf.Sin(a) * R * 0.48f * tilt);
                if (s > 0)
                {
                    float near = 0.5f + 0.5f * Mathf.Sin(a);
                    Line(last, at, 2.6f, ArcDeep.Mix(ArcGold, 0.25f + 0.55f * near).WithAlpha(0.85f * late));
                }
                last = at;
            }
            for (int k = 0; k < 6; k++)  // motes riding the ring
            {
                float a = spin + MathX.Tau * k / 6f;
                Circle(c + new V2(Mathf.Cos(a) * R * 0.48f, Mathf.Sin(a) * R * 0.48f * tilt), 1.6f, ArcGold.WithAlpha(late), 6);
            }
            GlowDisc(c, R * 0.42f, ArcDeep, 0.6f);
            Circle(c, R * 0.2f, RiftCore, 20);  // the black core with a thin bright rim
            Arc(c, R * 0.2f, 1.4f, ArcLite.WithAlpha(0.9f * late), 20);
            for (int k = 0; k < 4; k++)  // gold runes falling toward the middle
            {
                float ph = Mathf.Repeat(t * 0.55f + k / 4f, 1f), a = MathX.Tau * k / 4f + t * 0.8f + z.Id;
                DrawRune(c + V2.FromAngle(a) * (R * (1f - 0.75f * ph)), 4.5f * (1f - 0.6f * ph), a + t * 2f, ArcGold.WithAlpha(0.85f * (1f - ph) * late));
            }
            Arc(c, R, 2.4f, ArcViolet.WithAlpha(0.8f * late), 48);  // the rim, and its time running out round it
            Arc(c, R + 7f, 2f, ArcGold.WithAlpha(0.75f), 48, -MathX.Pi / 2f, MathX.Tau * life);
            int caught = Mathf.Min((int)z.Aim, Game.RiftBurstPerMax);
            for (int k = 0; k < caught; k++)  // a gold pip for each enemy the collapse would count
            {
                V2 at = c + V2.FromAngle(-MathX.Pi / 2f + (k - (caught - 1) / 2f) * 0.22f) * (R + 15f);
                GlowDisc(at, 7f, ArcGold, 0.5f);
                Polygon(at, 3f, 4, MathX.Pi / 4f, ArcGold);
            }
        }

        /// A lobbed orb: a dark core in a violet halo, a ring of runes turning round it and a trail of motes.
        void DrawRiftOrbFlying(V2 c, float t, int id)
        {
            for (int k = 0; k < 5; k++)
            {
                float a = t * 5f + k * 1.3f + id;
                Circle(c + V2.FromAngle(a) * (8f + 6f * Mathf.Repeat(t * 2f + k * 0.2f, 1f)), 1.3f, ArcLite.WithAlpha(0.7f), 6);
            }
            GlowDisc(c, 26f, ArcViolet, 0.5f);
            Circle(c, 9f, ArcDeep, 16);
            Circle(c, 6f, RiftCore, 14);
            Arc(c, 9f, 1.6f, ArcLite, 16);
            for (int k = 0; k < 4; k++)
                DrawRune(c + V2.FromAngle(t * 4f + MathX.Tau * k / 4f) * 15f, 2.6f, t * 6f, ArcGold.WithAlpha(0.9f));
        }

        /// A Rift Orb collapsing (FxKind.RiftCollapse): rings rushing in, then a white flash and a gold burst flinging runes out.
        void DrawRiftCollapse(Effect fx, float f)
        {
            float R = fx.Radius, weak = fx.Pos2.Y < 1f ? 0.6f : 1f;
            if (f < 0.3f)
            {
                float u = f / 0.3f;
                for (int i = 0; i < 3; i++)
                    Arc(fx.Pos, R * (1f - u) * (1f - i * 0.18f), 2f, ArcViolet.WithAlpha((0.4f + 0.6f * u) * weak), 36);
                GlowDisc(fx.Pos, 20f + 10f * u, RiftCore, 0.8f);
                return;
            }
            float g = (f - 0.3f) / 0.7f, k = 1f - (1f - g) * (1f - g) * (1f - g), a = (1f - g) * weak, r = Mathf.Lerp(10f, R, k);
            float flash = 1f - Mathf.Clamp01(g * 3f);
            if (flash > 0f)
                SoftGlow(fx.Pos, r * 0.8f, RiftWhite.WithAlpha(0.85f * flash * weak));
            SoftGlow(fx.Pos, r * 1.6f, ArcViolet.WithAlpha(0.55f * a));
            Arc(fx.Pos, r, 6f * a + 2f, ArcGold.WithAlpha(0.2f * a), 44);
            Arc(fx.Pos, r, 2.5f * a + 0.6f, ArcGold.WithAlpha(a), 44);
            Arc(fx.Pos, r * 0.7f, 1.2f, ArcLite.WithAlpha(0.8f * a), 36);
            int n = 6 + Mathf.Min(5, (int)fx.Pos2.X) * 2;
            for (int s = 0; s < n; s++)
            {
                V2 d = V2.FromAngle(MathX.Tau * s / n + 0.2f);
                Line(fx.Pos + d * (r * 0.75f), fx.Pos + d * (r + 12f * a), 1.6f, ArcGold.WithAlpha(a));
            }
            for (int s = 0; s < 5; s++)
                DrawRune(fx.Pos + V2.FromAngle(MathX.Tau * s / 5f + g * 2f) * (r * 1.05f), 4.5f, g * 7f, ArcGold.WithAlpha(a));
        }

        // --- Grimoire ------------------------------------------------------------------------

        /// The floating tome: a violet-bound book open toward your aim, the open page's glyph glowing over it.
        void DrawGrimoire(Minion m, float t)
        {
            V2 c = m.Disp;
            int page = Game.GrimoirePage(m);
            bool held = Game.GrimoireHeld(m);
            float bob = Mathf.Sin(t * 2.4f + m.Id) * 0.06f;
            V2 f = new V2(1f, 0f).Rotated(bob), n = new V2(-f.Y, f.X);  // the book lies flat, facing the camera, rocking gently
            GlowDisc(c, 30f, held ? ArcGold : ArcViolet, held ? 0.45f : 0.3f);
            if (MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedFamiliars.cs)
                return;
            // The covers, open: two slanted halves meeting at the spine.
            float w = 13f, h = 15f;
            V2 spine = c + n * 1f;
            SetColor(TomeEdge);
            Quad(spine - n * h, spine - f * (w + 1.5f) - n * (h - 1f), spine - f * (w + 1.5f) + n * (h + 1f), spine + n * h);
            Quad(spine - n * h, spine + f * (w + 1.5f) - n * (h - 1f), spine + f * (w + 1.5f) + n * (h + 1f), spine + n * h);
            SetColor(TomeCover);
            Quad(spine - n * (h - 1f), spine - f * w - n * (h - 2f), spine - f * w + n * (h - 0.5f), spine + n * (h - 1f));
            Quad(spine - n * (h - 1f), spine + f * w - n * (h - 2f), spine + f * w + n * (h - 0.5f), spine + n * (h - 1f));
            // The pages, cream, with lines of script.
            SetColor(TomePage);
            Quad(spine - n * (h - 2.5f), spine - f * (w - 1.5f) - n * (h - 3f), spine - f * (w - 1.5f) + n * (h - 2f), spine + n * (h - 2.5f));
            Quad(spine - n * (h - 2.5f), spine + f * (w - 1.5f) - n * (h - 3f), spine + f * (w - 1.5f) + n * (h - 2f), spine + n * (h - 2.5f));
            for (int l = 0; l < 4; l++)
            {
                float y = -h + 6f + l * 5.5f;
                Line(spine - f * 10f + n * y, spine - f * 2.5f + n * y, 0.9f, ArcDeep.WithAlpha(0.55f));
                Line(spine + f * 2.5f + n * y, spine + f * 10f + n * y, 0.9f, ArcDeep.WithAlpha(0.55f));
            }
            Line(spine - n * (h - 1f), spine + n * (h - 1f), 1.4f, ArcGold.WithAlpha(0.9f));  // the gilt spine
            if (m.Wind > 0.02f)  // a page turning over: a sheet sweeping from right to left
            {
                float u = 1f - m.Wind, x = Mathf.Cos(u * MathX.Pi) * (w - 1.5f);
                SetColor(RiftWhite.WithAlpha(0.95f));
                Quad(spine - n * (h - 2.5f), spine + f * x - n * (h - 3f + 1.5f * Mathf.Sin(u * MathX.Pi)), spine + f * x + n * (h - 2f), spine + n * (h - 2.5f));
                GlowDisc(c, 18f, ArcGold, 0.5f * m.Wind);
            }
            if (held)  // a gold ribbon hanging out of the spine
            {
                Line(spine + n * (h - 1f), spine + n * (h + 7f) + f * 2f, 2f, ArcGold);
                SetColor(ArcGold);
                Tri(spine + n * (h + 7f) + f * 0.5f, spine + n * (h + 10f) - f * 1f, spine + n * (h + 10f) + f * 3.5f);
            }
            V2 away = new V2(0f, 1f);  // the open page's glyph floats on the book's far side from you
            Player owner;
            if (game != null && game.Players.TryGetValue(m.Owner, out owner) && owner.Disp.FartherThan(c, 2f))
                away = (c - owner.Disp).Normalized();
            V2 g = c + away * (h + 13f + 1.5f * Mathf.Sin(t * 3f));
            DrawGrimoireGlyph(g, page, t, held ? ArcGold : ArcLite);
        }

        /// The glyph of a page: Bolt a dart, Chain arc a zig-zag, Nova a ring of four points.
        void DrawGrimoireGlyph(V2 at, int page, float t, Rgba col)
        {
            GlowDisc(at, 11f, col, 0.35f);
            switch (page)
            {
                case Game.GrBolt:
                    Line(at - new V2(6f, -3f), at + new V2(6f, -3f), 1.8f, col);
                    SetColor(col);
                    Tri(at + new V2(8f, -4f), at + new V2(3f, -6.5f), at + new V2(4f, -0.5f));
                    break;
                case Game.GrArc:
                    Line(at + new V2(-6f, -4f), at + new V2(-1f, 1f), 1.8f, col);
                    Line(at + new V2(-1f, 1f), at + new V2(1f, -3f), 1.8f, col);
                    Line(at + new V2(1f, -3f), at + new V2(6f, 4f), 1.8f, col);
                    break;
                default:
                    Arc(at, 4.5f, 1.6f, col, 16);
                    for (int k = 0; k < 4; k++)
                    {
                        V2 d = V2.FromAngle(t * 1.5f + MathX.Tau * k / 4f);
                        Line(at + d * 6.5f, at + d * 9f, 1.5f, col);
                    }
                    break;
            }
        }

        /// The Bolt page's shot: a violet dart of light with a gold tip and a fading wake.
        void DrawGrimoireBolt(Bullet b, float t)
        {
            V2 f = b.Vel.LengthSq > 1f ? b.Vel.Normalized() : V2.FromAngle(0f), n = new V2(-f.Y, f.X);
            for (int k = 5; k >= 1; k--)
            {
                float w = 1f - k / 6f;
                Line(b.Pos - f * (5f + 5f * k), b.Pos - f * (5f * k), 4f * w, ArcViolet.WithAlpha(0.5f * w));
            }
            GlowDisc(b.Pos, 14f, ArcViolet, 0.55f);
            SetColor(ArcLite);
            Tri(b.Pos + f * 9f, b.Pos - f * 5f + n * 3.2f, b.Pos - f * 5f - n * 3.2f);
            Circle(b.Pos + f * 4f, 2f, ArcGold, 8);
            DrawRune(b.Pos - f * 9f, 2.2f, t * 9f, ArcGold.WithAlpha(0.7f));
        }

        /// A Chain arc jump (FxKind.GrimoireArc): a jagged violet bolt with a pale core and a rune flashing where it lands.
        void DrawGrimoireArc(Effect fx, float f)
        {
            float a = 1f - f;
            V2 d = fx.Pos2 - fx.Pos;
            float len = d.Length;
            if (len < 1f)
                return;
            V2 u = d / len, n = new V2(-u.Y, u.X);
            int segs = Mathf.Max(3, (int)(len / 26f));
            V2 prev = fx.Pos;
            for (int s = 1; s <= segs; s++)
            {
                float k = s / (float)segs;
                float wob = Mathf.Abs(Mathf.Sin(s * 12.9898f + fx.Radius * 3.1f + Mathf.Floor(f * 12f) * 7.3f));  // re-jags a few times as it fades
                float jag = s == segs ? 0f : (s % 2 == 0 ? 1f : -1f) * (0.4f + 0.6f * wob) * (5f + len * 0.03f);
                V2 at = fx.Pos + d * k + n * jag;
                Line(prev, at, 5f, ArcViolet.WithAlpha(0.3f * a));
                Line(prev, at, 1.6f, ArcLite.WithAlpha(a));
                prev = at;
            }
            GlowDisc(fx.Pos2, 16f, ArcViolet, 0.6f * a);
            DrawRune(fx.Pos2, 5f + 3f * f, f * 4f, ArcGold.WithAlpha(a));
        }

        /// The Nova (FxKind.GrimoireNova): a ring of violet light racing out to its reach, gold glyph marks riding it.
        void DrawGrimoireNova(Effect fx, float f)
        {
            float k = 1f - (1f - f) * (1f - f), a = 1f - f, r = Mathf.Lerp(12f, fx.Radius, k);
            SoftGlow(fx.Pos, r * 1.2f, ArcViolet.WithAlpha(0.35f * a));
            Arc(fx.Pos, r, 7f * a + 2f, ArcViolet.WithAlpha(0.25f * a), 44);
            Arc(fx.Pos, r, 2.2f * a + 0.6f, ArcLite.WithAlpha(a), 44);
            for (int s = 0; s < 8; s++)
                DrawRune(fx.Pos + V2.FromAngle(MathX.Tau * s / 8f + f) * r, 3.5f, f * 5f, ArcGold.WithAlpha(a));
        }
    }
}
