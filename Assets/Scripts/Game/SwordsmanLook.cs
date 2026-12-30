using UnityEngine;

namespace Arena
{
    /// The sword cut (Core/Swordsman.cs; today the Acolyte's sickle), drawn as in Docs/Mockups/swordsman.html: a body with a
    /// cloak, steel pauldrons and a crested helmet, and a tapered blade. On the floor, its cone: a curved band from the hand
    /// to the tip that is exactly what the blade covers. It fills red as the wind-up runs, then the bright wedge shows where
    /// the cut has passed.
    /// Timed from the age of the phase this peer sees (Enemy.SeenT), since PhaseT only arrives with each snapshot.
    public partial class ArenaApp
    {
        static readonly Rgba SwordCream = new Rgba(1f, 0.95f, 0.85f);
        static readonly Rgba SteelLight = new Rgba(0.82f, 0.86f, 0.89f), SteelDark = new Rgba(0.35f, 0.4f, 0.44f);

        static float SmoothStep(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        /// The blade's angle relative to where it faces, in the phase this peer sees.
        static float SwordRel(Enemy e)
        {
            const float rest = 0.8f;
            float H = Game.SwordHalfOf(e.Type);
            switch (e.Phase)
            {
                case 1: return Mathf.Lerp(rest, -H, SmoothStep(e.SeenT / Game.SwordWindOf(e.Type)));
                case 2: return Mathf.Lerp(-H, H, Mathf.Clamp01(e.SeenT / Game.SwordCut));
                case 3: return Mathf.Lerp(H, rest, SmoothStep(e.SeenT / Game.SwordRecoverOf(e.Type)));
            }
            return rest;
        }

        static V2 SwordPt(V2 pos, V2 fwd, V2 side, float s, float x, float y) { return pos + fwd * (x * s) + side * (y * s); }

        /// A curved band between two radii and two angles.
        void SwordBand(V2 pos, float r0, float r1, float a0, float sweep, Rgba c)
        {
            if (r1 - r0 < 0.5f || sweep <= 0f)
                return;
            Arc(pos, (r0 + r1) * 0.5f, r1 - r0, c, Mathf.Max(6, (int)(sweep * 14f)), a0, sweep);
        }

        /// Under everyone: the slice it cuts. Faint while it walks, filling over the wind-up; as it cuts, what the blade has already passed turns cream.
        void DrawSwordsmanZone(Enemy e, V2 pos, float t)
        {
            if (menuPreview && pvProject)
                return;  // (a menu's figure in 3D: only itself, sized to fit)
            float R = Game.SwordReachOf(e.Type), I = Game.SwordInnerOf(e.Type), H = Game.SwordHalfOf(e.Type), f = e.Facing;
            if (e.Phase == 1)
            {
                float fill = SmoothStep(e.SeenT / Game.SwordWindOf(e.Type));
                ZnWarnSector(pos, f, H, I, R, fill, ZnLate(fill), t);
                return;
            }
            ZnSector(pos, f, H, I, R, 16f);
            if (e.Phase == 2)
            {
                float swept = Mathf.Clamp01(e.SeenT / Game.SwordCut);
                ZnBed(ZnHot, 1.3f);
                ZnFill(0f, swept, 0f, 1f, SwordCream.WithAlpha(0.06f), SwordCream.WithAlpha(0.45f));
                ZnRim(3f, SwordCream);
                return;
            }
            float rest = e.Phase == 3 ? 0.4f + 0.6f * Mathf.Clamp01(e.SeenT / Game.SwordRecoverOf(e.Type)) : 1f;
            ZnBed(ZnAmber, 0.5f * rest);
            ZnRim(1.6f, ZnAmber.WithAlpha(0.4f * rest));
        }

        /// The body, in place of the usual polygon. col is already tinted by status and the hit flash.
        void DrawSwordsmanBody(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            if (e.Type == EnemyType.Acolyte)
            {
                DrawAcolyteBody(e, pos, r, col, SwordRel(e), t);  // a hooded cultist with a sickle (ReaperCultLook.cs)
                return;
            }
            float f = e.Facing, s = r / 15f, R = Game.SwordReachOf(e.Type), I = Game.SwordInnerOf(e.Type);
            V2.Axes(f, out V2 fwd, out V2 side);

            // the cloak trailing behind
            Rgba cloak = col.Darkened(0.5f);
            SetColor(cloak);
            Tri(SwordPt(pos, fwd, side, s, -6f, -13f), SwordPt(pos, fwd, side, s, -31f, -4f), SwordPt(pos, fwd, side, s, -31f, 4f));
            Tri(SwordPt(pos, fwd, side, s, -6f, -13f), SwordPt(pos, fwd, side, s, -31f, 4f), SwordPt(pos, fwd, side, s, -6f, 13f));
            Circle(pos, r, col.Darkened(0.45f), 24);
            Circle(pos, r - 1.8f, col, 24);

            // the sword arm and the blade: the tip sits exactly on the cone's rim
            float a = f + SwordRel(e);
            V2 dir = V2.FromAngle(a), perp = dir.Orthogonal(), hand = pos + dir * I;
            Line(SwordPt(pos, fwd, side, s, 0f, 11f), hand, 7f * s, col.Darkened(0.4f));
            float g0 = I + 5f, bw = 4.6f;
            V2 bl = pos + dir * g0 + perp * bw, br = pos + dir * g0 - perp * bw;
            V2 sl = pos + dir * (R - 16f) + perp * bw * 0.9f, sr = pos + dir * (R - 16f) - perp * bw * 0.9f, tip = pos + dir * R;
            if (e.Phase == 2)
                Line(pos + dir * g0, tip, 12f, SwordCream.WithAlpha(0.25f));
            SetColor(SteelLight);
            Tri(bl, sl, sr);
            Tri(bl, sr, br);
            Tri(sl, tip, sr);
            Line(pos + dir * (g0 + 4f), pos + dir * (R - 22f), 1.5f, SteelDark.WithAlpha(0.7f));
            Line(pos + dir * (I - 6f), pos + dir * g0, 4.5f, new Rgba(0.23f, 0.14f, 0.09f));
            Line(pos + dir * g0 + perp * 9f, pos + dir * g0 - perp * 9f, 4f, new Rgba(0.82f, 0.66f, 0.3f));
            Circle(hand, 4f, new Rgba(0.6f, 0.65f, 0.68f), 8);

            // pauldrons and a crested helmet
            Circle(SwordPt(pos, fwd, side, s, 0f, -13f), 7f * s, SteelDark, 12);
            Circle(SwordPt(pos, fwd, side, s, 0f, -13f), 5.6f * s, SteelLight, 12);
            Circle(SwordPt(pos, fwd, side, s, 0f, 13f), 7f * s, SteelDark, 12);
            Circle(SwordPt(pos, fwd, side, s, 0f, 13f), 5.6f * s, SteelLight, 12);
            Circle(pos, 9.5f * s, SteelDark, 16);
            Circle(pos, 8.2f * s, new Rgba(0.78f, 0.83f, 0.86f), 16);
            Line(SwordPt(pos, fwd, side, s, -9f, 0f), SwordPt(pos, fwd, side, s, 6f, 0f), 3.5f * s, new Rgba(0.75f, 0.22f, 0.2f));
            Line(SwordPt(pos, fwd, side, s, 7f, -3.5f), SwordPt(pos, fwd, side, s, 7f, 3.5f), 2.5f * s, new Rgba(0.1f, 0.07f, 0.06f));
        }
    }
}
