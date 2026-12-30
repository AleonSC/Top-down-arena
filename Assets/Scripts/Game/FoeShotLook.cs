using UnityEngine;

namespace Arena
{
    /// An aimed enemy shot (ShotLook.Dart: the Grunt's fan, the lobby preview's dummies), the lane that warns of it and the ring
    /// round a shooter winding up, in detail. Colours come from the shot or the enemy, so each still reads as its own.
    public partial class ArenaApp
    {
        internal static int foeShotLook = 1;  // 0 the old look, 1 Plasma, 2 Comet, 3 Blade

        static Rgba FoeDeep(Rgba c) => c.Mix(new Rgba(0.45f, 0f, 0.08f), 0.55f);
        static Rgba FoeHot(Rgba c) => c.Mix(new Rgba(1f, 0.93f, 0.82f), 0.75f);

        /// DrawShapedShot's dart.
        void DrawFoeDart(Bullet b, Rgba c)
        {
            float t = game.AnimT, r = b.Radius, flick = 0.5f + 0.5f * Mathf.Sin(t * 41f + b.Id * 1.9f);
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized(), side = dir.Orthogonal(), at = b.Pos;
            Rgba deep = FoeDeep(c), hot = FoeHot(c), red = c.Mix(new Rgba(1f, 0.16f, 0.16f), 0.5f);
            if (foeShotLook == 1)
            {
                TaperTrail(b, 20, r * 2.1f, red, 0.5f);
                TaperTrail(b, 11, r * 0.8f, hot, 0.85f);
                V2 tip = at + dir * (r * 2.1f), rear = at - dir * (r * 0.7f), neck = at + dir * (r * 0.2f);
                for (int s = -1; s <= 1; s += 2)
                {
                    V2 o = side * s;
                    SetColor(deep);  // a swept fin
                    Tri(neck + o * (r * 0.5f), at + o * (r * 1.45f) - dir * (r * 1.7f), rear + o * (r * 0.25f));
                    SetColor(s < 0 ? red.Mix(Rgba.White, 0.18f) : red);  // half the hull, one side lit
                    Tri(tip, at + o * (r * 0.85f) - dir * (r * 0.35f), rear);
                }
                SetColor(hot);  // the core showing through
                Tri(at + dir * (r * 1.35f), at + side * (r * 0.32f) - dir * (r * 0.1f), at - side * (r * 0.32f) - dir * (r * 0.1f));
                V2 end = rear - dir * (r * (1.5f + 0.9f * flick));  // the burner
                VTri(rear + side * (r * 0.5f), hot.WithAlpha(0.95f), end, red.WithAlpha(0f), rear - side * (r * 0.5f), hot.WithAlpha(0.95f));
            }
            else if (foeShotLook == 2)
            {
                TaperTrail(b, 26, r * 1.7f, red, 0.6f);
                float len = Mathf.Min(r * 6f, (b.Life0 - b.Life) * b.Vel.Length);
                for (int s = -1; s <= 1; s += 2)  // two strands winding round the tail
                    for (int k = 0; k < 16; k++)
                    {
                        float f0 = k / 16f, f1 = (k + 1) / 16f;
                        V2 p0 = at - dir * (len * f0) + side * (s * r * 0.85f * Mathf.Sin(f0 * 7f + t * 22f)), p1 = at - dir * (len * f1) + side * (s * r * 0.85f * Mathf.Sin(f1 * 7f + t * 22f));
                        V2 w = side * (r * 0.16f);
                        Rgba a0 = hot.WithAlpha(0.9f * (1f - f0)), a1 = hot.WithAlpha(0.9f * (1f - f1));
                        VTri(p0 + w, a0, p1 + w, a1, p0 - w, a0);
                        VTri(p1 + w, a1, p1 - w, a1, p0 - w, a0);
                    }
                Circle(at, r * 1.05f, red, 16);
                Circle(at + dir * (r * 0.25f), r * 0.55f, hot, 12);
                float turn = t * 9f + b.Id;
                for (int k = 0; k < 3; k++)  // sparks round the head
                    Circle(at + V2.FromAngle(turn + k * MathX.Tau / 3f) * (r * 1.55f), r * 0.2f, hot, 6);
            }
            else
            {
                TaperTrail(b, 14, r * 1.2f, red, 0.55f);
                for (int k = 2; k >= 0; k--)  // three blades one behind the other, the last ones fading
                {
                    V2 p = at + dir * (r * (1.9f - k * 1.15f));
                    float w = r * (1.15f - 0.18f * k), sweep = r * 1.35f, thick = r * 0.85f;
                    SetColor((k == 0 ? red : k == 1 ? red.Mix(deep, 0.45f) : deep).WithAlpha(1f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        V2 wing = p - dir * sweep + side * (s * w), inner = p - dir * thick;
                        Tri(p, wing, inner);
                    }
                }
                V2 nose = at + dir * (r * 1.95f);
                SetColor(hot);
                Tri(nose, nose - dir * (r * 0.8f) + side * (r * 0.28f), nose - dir * (r * 0.8f) - side * (r * 0.28f));
            }
        }

        /// The lane a shot will take, from `from` along `dir` for `reach`, `p` (0-1) of the wind-up gone; `alpha` dims a fan's outer ones.
        void DrawFoeLane(V2 from, V2 dir, float reach, float p, Rgba c, float alpha)
        {
            float t = game.AnimT, ease = SecEase(p), lit = p >= 0.9f ? 1f : 0f;
            V2 side = new V2(-dir.Y, dir.X), tip = from + dir * reach;
            Rgba red = c.Mix(new Rgba(1f, 0.16f, 0.2f), 0.75f), hot = red.Mix(Rgba.White, 0.55f + 0.3f * lit);
            float fill = reach * ease;
            V2 head = from + dir * fill;
            if (foeShotLook == 1)
            {
                const float hw = 5.5f;
                FoeStrip(from, tip, hw, red.WithAlpha(0.2f * alpha), red.WithAlpha(0.03f * alpha));
                FoeStrip(from, head, hw, red.WithAlpha(0.1f * alpha), red.WithAlpha((0.35f + 0.2f * lit) * alpha));
                for (int s = -1; s <= 1; s += 2)  // the rails, bright up to the fill
                {
                    V2 o = side * (s * hw);
                    FoeStrip(from + o, tip + o, 0.6f, red.WithAlpha(0.5f * alpha), red.WithAlpha(0.15f * alpha));
                    FoeStrip(from + o, head + o, 0.9f, red.WithAlpha(0.5f * alpha), hot.WithAlpha(0.95f * alpha));
                }
                const float gap = 19f;
                for (float d = MathX.Fmod(t * 90f, gap); d < reach - 5f; d += gap)  // chevrons running out along it
                {
                    float near = d < fill ? 1f : 0.28f, end = Mathf.Min(1f, Mathf.Min(d / 14f, (reach - d) / 20f));
                    FoeChevron(from + dir * d, dir, side, 3.6f, 1.7f, (d < fill ? hot : red).WithAlpha(near * end * 0.9f * alpha));
                }
                FoeChevron(head, dir, side, hw + 1.5f, 2.6f, hot.WithAlpha(alpha));  // the fill's front
                FoeLandMark(tip, dir, side, p, red, hot, alpha);
            }
            else if (foeShotLook == 2)
            {
                FoeStrip(from, tip, 7f, red.WithAlpha(0.13f * alpha), red.WithAlpha(0.02f * alpha));
                FoeStrip(from, tip, 0.8f, red.WithAlpha(0.75f * alpha), red.WithAlpha(0.35f * alpha));  // the sight's beam
                FoeStrip(from, head, 1.5f, red.WithAlpha(0.7f * alpha), hot.WithAlpha(alpha));
                for (int k = 1; k < 8; k++)  // a ruler's ticks, lit as the charge passes
                {
                    float d = reach * k / 8f, w = k % 2 == 0 ? 6.5f : 4f;
                    V2 m = from + dir * d;
                    Line(m - side * w, m + side * w, 1.2f, (d < fill ? hot : red).WithAlpha((d < fill ? 0.85f : 0.35f) * alpha));
                }
                GradDisc(head, 11f, hot.WithAlpha(0.7f * alpha), red.WithAlpha(0f), 14);  // the charge running along it
                Circle(head, 2.6f, hot.WithAlpha(alpha), 10);
                float R = 15f - 7f * ease, turn = dir.Angle + MathX.Pi * 0.25f + (1f - ease) * 2f;  // a square closing on where it goes
                for (int k = 0; k < 4; k++)
                    Arc(tip, R, 1.6f, hot.WithAlpha((0.4f + 0.55f * p) * alpha), 5, turn + k * MathX.Pi / 2f - 0.4f, 0.8f);
                Circle(tip, 1.8f, hot.WithAlpha(alpha), 8);
            }
            else
            {
                float w0 = 2.5f, w1 = 8f;  // widening like a blade's cut
                V2 a = from + side * w0, b = from - side * w0, d1 = tip + side * w1, d0 = tip - side * w1;
                Rgba low = red.WithAlpha(0.06f * alpha), far = red.WithAlpha(0.22f * alpha);
                VTri(a, low, d1, far, d0, far);
                VTri(a, low, d0, far, b, low);
                const int slabs = 9;
                for (int k = 0; k < slabs; k++)  // slats that light one after another
                {
                    float f0 = (k + 0.12f) / slabs, f1 = (k + 0.8f) / slabs, on = Mathf.Clamp01(ease * slabs - k);
                    float h0 = Mathf.Lerp(w0, w1, f0) - 1.4f, h1 = Mathf.Lerp(w0, w1, f1) - 1.4f, lean = 5f;
                    V2 m0 = from + dir * (reach * f0), m1 = from + dir * (reach * f1);
                    Rgba q = red.Mix(hot, on * (0.3f + 0.3f * lit)).WithAlpha((0.1f + 0.62f * on) * alpha);
                    Quad(m0 + side * h0 - dir * lean, m1 + side * h1 - dir * lean, m1, m0, q);
                    Quad(m0 - side * h0 - dir * lean, m1 - side * h1 - dir * lean, m1, m0, q);
                }
                Line(a, d1, 1.2f, hot.WithAlpha((0.3f + 0.5f * p) * alpha));
                Line(b, d0, 1.2f, hot.WithAlpha((0.3f + 0.5f * p) * alpha));
                FoeChevron(tip + dir * 4f, dir, side, w1 + 1f, 2.2f, hot.WithAlpha((0.35f + 0.65f * p) * alpha));
            }
        }

        /// A strip `half` wide each way from `a` to `b`, its colour running from `ca` to `cb`.
        void FoeStrip(V2 a, V2 b, float half, Rgba ca, Rgba cb)
        {
            V2 n = (b - a).Normalized().Orthogonal() * half;
            VTri(a + n, ca, b + n, cb, b - n, cb);
            VTri(a + n, ca, b - n, cb, a - n, ca);
        }

        void FoeChevron(V2 at, V2 dir, V2 side, float w, float thick, Rgba c)
        {
            V2 back = dir * (w * 0.75f), d = dir * thick;
            Quad(at, at + d, at + side * w - back + d, at + side * w - back, c);
            Quad(at, at + d, at - side * w - back + d, at - side * w - back, c);
        }

        /// Where the lane ends: corner brackets that close on a dot as the shot comes due.
        void FoeLandMark(V2 at, V2 dir, V2 side, float p, Rgba red, Rgba hot, float alpha)
        {
            float R = 13f - 5f * SecEase(p);
            Rgba c = red.Mix(hot, p).WithAlpha((0.35f + 0.6f * p) * alpha);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    V2 m = at + dir * (R * i) + side * (R * j);
                    Line(m, m - dir * (i * 5f), 1.7f, c);
                    Line(m, m - side * (j * 5f), 1.7f, c);
                }
            Circle(at, 1.6f + 1.4f * p, c, 10);
        }

        /// The ring round a shooter winding up, `p` (0-1) of it gone.
        void DrawFoeWindRing(V2 pos, float r, float p, float t, Rgba own)
        {
            float ease = SecEase(p), R = r + 5f + 9f * (1f - ease);
            Rgba red = own.Mix(new Rgba(1f, 0.16f, 0.2f), 0.6f), hot = red.Mix(Rgba.White, 0.4f + 0.5f * p);
            FanGradient(pos, R + 8f, red.WithAlpha(0.3f * p), red.WithAlpha(0f), 24);
            if (foeShotLook == 1)
            {
                float turn = t * 1.6f + 2.4f * ease;
                for (int k = 0; k < 4; k++)  // four plates closing in as they turn, a tooth on each
                {
                    float a = turn + k * MathX.Pi / 2f;
                    FlatArc(pos, R, 3f, hot.WithAlpha(0.95f), a - 0.55f, 1.1f);
                    V2 d = V2.FromAngle(a), s = d.Orthogonal();
                    SetColor(hot);
                    Tri(pos + d * (R - 7f), pos + d * (R - 1.5f) + s * 3.4f, pos + d * (R - 1.5f) - s * 3.4f);
                }
                FlatArc(pos, R + 5f, 1.1f, red.WithAlpha(0.6f), 0f, MathX.Tau);
            }
            else if (foeShotLook == 2)
            {
                FlatArc(pos, r + 6f, 1.2f, red.WithAlpha(0.45f), 0f, MathX.Tau);
                FlatArc(pos, r + 6f, 3f, hot.WithAlpha(0.95f), -MathX.Pi / 2f, MathX.Tau * ease);  // a clock filling
                for (int k = 0; k < 12; k++)
                {
                    V2 d = V2.FromAngle(MathX.Tau * k / 12f - MathX.Pi / 2f);
                    Line(pos + d * (r + 10f), pos + d * (r + (k % 3 == 0 ? 15f : 12.5f)), 1.4f, (k / 12f < ease ? hot : red).WithAlpha(k / 12f < ease ? 0.95f : 0.4f));
                }
            }
            else
            {
                for (int k = 0; k < 8; k++)  // blades round it turning in
                {
                    float a = MathX.Tau * k / 8f - t * 1.4f;
                    V2 d = V2.FromAngle(a), s = d.Orthogonal();
                    SetColor((k % 2 == 0 ? hot : red).WithAlpha(0.95f));
                    Tri(pos + d * (R + 5f) + s * 1f, pos + d * (R - 1f) + s * 6f, pos + d * (R - 2f) - s * 4f);
                }
                FlatArc(pos, R - 4f, 1.3f, hot.WithAlpha(0.75f), 0f, MathX.Tau);
            }
        }

        /// An arc that stays flat on the floor (Arc raises a thin one into a rim in the 3D view).
        void FlatArc(V2 c, float r, float width, Rgba col, float start, float sweep)
        {
            int n = Mathf.Max(3, SegsFor(c, r, sweep, 40));
            for (int i = 0; i < n; i++)
            {
                V2 d0 = V2.FromAngle(start + sweep * i / n), d1 = V2.FromAngle(start + sweep * (i + 1) / n);
                float lo = r - width / 2f, hi = r + width / 2f;
                Quad(c + d0 * lo, c + d0 * hi, c + d1 * hi, c + d1 * lo, col);
            }
        }
    }
}
