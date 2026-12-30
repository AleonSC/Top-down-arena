using UnityEngine;

namespace Arena
{
    /// The lobby loadout preview's enemies fire at you only for show (nothing in it can hurt you), so there their aimed shots, the
    /// lanes that warn of them and the ring round a shooter winding up are small, thin and faint: the weapon on show stays the thing
    /// you look at. In a run they keep their full looks (VarietyLook.cs, ShooterAimLook.cs). On while `foeQuiet` (DrawShowcaseScene).
    public partial class ArenaApp
    {
        bool foeQuiet;  // the lobby's loadout preview is being drawn
        const float FoeQuietShot = 0.6f, FoeQuietGlow = 0.35f;  // how much of an enemy shot, and of its glow, shows there

        static readonly Rgba FoeRed = new Rgba(1f, 0.2f, 0.24f), FoeWarm = new Rgba(1f, 0.78f, 0.72f);

        /// DrawShapedShot's dart: a slim finned bolt, one side lit, a warm core and a short thin trail.
        void DrawQuietDart(Bullet b, Rgba c)
        {
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized(), side = dir.Orthogonal(), at = b.Pos;
            float r = b.Radius * 0.68f;
            Rgba red = c.Mix(FoeRed, 0.6f), deep = red.Darkened(0.4f);
            TaperTrail(b, 13, r * 1.1f, red, 0.3f);
            V2 tip = at + dir * (r * 2.1f), rear = at - dir * (r * 0.7f), neck = at + dir * (r * 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                V2 o = side * s;
                SetColor(deep);  // a swept fin
                Tri(neck + o * (r * 0.5f), at + o * (r * 1.35f) - dir * (r * 1.6f), rear + o * (r * 0.25f));
                SetColor(s < 0 ? red.Mix(Rgba.White, 0.16f) : red);  // half the hull
                Tri(tip, at + o * (r * 0.8f) - dir * (r * 0.35f), rear);
            }
            SetColor(red.Mix(FoeWarm, 0.7f));  // the core
            Tri(at + dir * (r * 1.3f), at + side * (r * 0.3f) - dir * (r * 0.1f), at - side * (r * 0.3f) - dir * (r * 0.1f));
        }

        /// DrawAimLane's lane: a hairline that fades out, small chevrons running along the part filled so far (`p`, 0-1), a dot where it ends.
        void DrawQuietLane(V2 from, V2 dir, float reach, float p, Rgba c, float alpha)
        {
            const float gap = 24f;
            V2 side = new V2(-dir.Y, dir.X), tip = from + dir * reach;
            float fill = reach * SecEase(p);
            Rgba red = c.Mix(FoeRed, 0.75f), warm = red.Mix(FoeWarm, 0.5f);
            QuietStrip(from, tip, 0.45f, red.WithAlpha(0.3f * alpha), red.WithAlpha(0.05f * alpha));
            for (float d = MathX.Fmod(game.AnimT * 70f, gap); d < fill; d += gap)
            {
                float show = Mathf.Min(1f, Mathf.Min(d / 16f, (reach - d) / 30f));
                V2 at = from + dir * d, back = dir * 2.4f, thick = dir * 1.1f;
                for (int s = -1; s <= 1; s += 2)
                    Quad(at, at + thick, at + side * (3f * s) - back + thick, at + side * (3f * s) - back, warm.WithAlpha(0.42f * show * alpha));
            }
            Circle(tip, 1.6f, warm.WithAlpha((0.12f + 0.3f * p) * alpha), 10);
        }

        /// DrawWindRing's ring, `p` (0-1) of the wind-up gone: three thin arcs that turn and close in, brighter as the shot comes due.
        void DrawQuietWindRing(V2 pos, float r, float p, Rgba own)
        {
            float R = r + 4f + 5f * (1f - SecEase(p)), turn = game.AnimT * 1.3f;
            Rgba c = own.Mix(FoeRed, 0.6f).Mix(FoeWarm, 0.4f * p).WithAlpha(0.18f + 0.3f * p);
            for (int k = 0; k < 3; k++)
                QuietArc(pos, R, 1.4f, c, turn + k * MathX.Tau / 3f, 1.35f);
        }

        /// A strip `half` wide each way from `a` to `b`, its colour running from `ca` to `cb`.
        void QuietStrip(V2 a, V2 b, float half, Rgba ca, Rgba cb)
        {
            V2 n = (b - a).Normalized().Orthogonal() * half;
            VTri(a + n, ca, b + n, cb, b - n, cb);
            VTri(a + n, ca, b - n, cb, a - n, ca);
        }

        /// An arc that stays flat on the floor (Arc raises a thin one into a rim in the 3D view).
        void QuietArc(V2 c, float r, float width, Rgba col, float start, float sweep)
        {
            int n = Mathf.Max(3, SegsFor(c, r, sweep, 40));
            float lo = r - width / 2f, hi = r + width / 2f;
            for (int i = 0; i < n; i++)
            {
                V2 d0 = V2.FromAngle(start + sweep * i / n), d1 = V2.FromAngle(start + sweep * (i + 1) / n);
                Quad(c + d0 * lo, c + d0 * hi, c + d1 * hi, c + d1 * lo, col);
            }
        }
    }
}
