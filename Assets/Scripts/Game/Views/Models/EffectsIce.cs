using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Ice in the 3D view (EffectsAir.cs has the solids): crystals breaking out of the floor (the Frost Lance, Frost Nova, Absolute Zero, a Glacial
    /// Tomb) and the block a frozen enemy stands in. Frozen enemies' looks are put off to DrawFrozen3D: an enemy's own drawing is one standing
    /// picture or model, and the ice goes round it. Top-down draws its flat ones as ever.
    public partial class ArenaApp
    {
        struct EfFrozen { public Enemy E; public V2 Pos; public float R; }

        readonly List<EfFrozen> efFrozen = new List<EfFrozen>();

        /// Crystals breaking out of the floor at `at`, the tallest `h` high, leaning along `ang`. False outside the 3D view.
        bool EfIceSpike(V2 at, float h, float ang, float a, int seed, Rgba low, Rgba col)
        {
            if (!Ef3D)
                return false;
            if (h <= 0.5f || a <= 0.01f)
                return true;
            low = low.WithAlpha(a); col = col.WithAlpha(a);
            for (int i = 0; i < 3; i++)
            {
                float n = EfNoise(seed * 5 + i), up = i == 0 ? h : h * (0.52f + 0.1f * n), lean = (i == 0 ? 0.34f : 0.5f) + 0.1f * n;
                V2 d = V2.FromAngle(ang + (i == 0 ? 0.1f * n : i == 1 ? 1.05f : -1f)), f = at + (i == 0 ? V2.Zero : d * (h * 0.14f));
                EfCrystal(EfV(f, pvAloft - 2f), EfV(f + d * (up * lean), pvAloft + up), up * 0.17f + 1.2f, low, col, 0.55f + 0.08f * n);
            }
            return true;
        }

        /// An enemy with ice round it (or breaking off it) is drawn: its ice waits for DrawFrozen3D. False outside the 3D view.
        bool EfFreeze(Enemy e, V2 pos, float r)
        {
            if (!Ef3D)
                return false;
            if (elemDraw != null)  // (a mockup draws its own ice)
                return true;
            if (e.Frozen && !LeapCaged(e) || e.FrostChill > 0 || bfStates.Count > 0 || tombStates.Count > 0)
                efFrozen.Add(new EfFrozen { E = e, Pos = pos, R = r });
            return true;
        }

        void DrawFrozen3D(float t)
        {
            elemOver?.Invoke(this, t);
            foreach (var f in efFrozen)
            {
                PvAloft(LiftOf(f.E));  // (thrown in the air, ice and all: LaunchLook.cs)
                EfBegin(f.Pos, EfHand);
                if (f.E.Frozen && !LeapCaged(f.E) && !(fxOn && (DrawBloodIce(f.E, f.Pos, f.R, t) || DrawTombSpires(f.E, f.Pos, f.R, t))))
                {
                    float left = 1f - (t - EfFrozenSince(f.E, t)) / NovaFreeze;
                    EfIceBlock(f.Pos, f.R, f.E.Id, Mathf.Clamp01((t - EfFrozenSince(f.E, t)) / 0.16f), 1f, IceColor);
                    if (left > 0f && left < 1f)
                        IceTimer(f.Pos, f.R + 14f, left, NovaPale);
                }
                DrawBloodShatter(f.E, f.Pos, f.R, t);
                DrawTombShatter(f.E, f.Pos, f.R, t);
                EfDown();
                DrawFrostChill(f.E, f.Pos, f.R);  // the Frost Lance's chill and its pips, on the floor
                EfUp();
                EfEnd();
                PvAloft(0f);
            }
            efFrozen.Clear();
        }

        /// How long a freeze has left: a ring on the floor round it, running out.
        void IceTimer(V2 pos, float r, float left, Rgba col)
        {
            EfDown();
            Arc(pos, r, 2.2f, col.WithAlpha(0.9f), 32, -MathX.Pi / 2f, MathX.Tau * left);
            EfUp();
        }

        float EfFrozenSince(Enemy e, float t)
        {
            frozenSeen.TryGetValue(e.Id, out var seen);
            float start = t - seen.y > 0.5f || seen.x <= 0f ? t : seen.x;
            frozenSeen[e.Id] = new Vector2(start, t);
            return start;
        }

        /// The block of ice round a frozen body: a rough see-through pillar, its far side behind the body, its near side over it, with crystals
        /// about its foot. `grow` 0-1 as it forms, `a` how clear it is.
        void EfIceBlock(V2 at, float r, int seed, float grow, float a, Rgba col)
        {
            const int sides = 7, rings = 4;
            grow = Mathf.Clamp01(grow);
            float wide = Mathf.Clamp(r * 1.25f + 4f, 14f, 110f), tall = Mathf.Clamp(r * 2.7f + 12f, 34f, 190f) * EaseOut3(grow);
            var p = new Vector3[rings + 1, sides + 1];
            for (int k = 0; k <= rings; k++)
            {
                float u = (float)k / rings, w = wide * (k == 0 ? 1.12f : k == 1 ? 1f : k == 2 ? 0.94f : k == 3 ? 0.72f : 0.2f);
                for (int i = 0; i <= sides; i++)
                {
                    int s = i % sides;
                    V2 d = V2.FromAngle(MathX.Tau * s / sides + seed * 0.7f);
                    p[k, i] = EfV(at + d * (w * (1f + 0.1f * EfNoise(seed * 31 + s * 5 + k * 17))), pvAloft + tall * u * (k == 0 || k == rings ? 1f : 1f + 0.09f * EfNoise(seed * 13 + s * 11 + k * 3)));
                }
            }
            Vector3 mid = EfV(at, pvAloft + tall * 0.45f);
            Rgba low = col.Mix(new Rgba(0.2f, 0.5f, 0.85f), 0.45f), high = col.Mix(Rgba.White, 0.35f);
            for (int side = 0; side < 2; side++)  // the far side first, behind the body
            {
                bool back = side == 0;
                float see = a * (back ? 0.5f : 0.34f);
                EfSliceAt(at + new V2(pvFwd.x, pvFwd.y) * (back ? wide + EfSliceDeep : -wide - EfSliceDeep));
                for (int k = 0; k < rings; k++)
                {
                    Rgba c0 = low.Mix(high, (float)k / rings).WithAlpha(see), c1 = low.Mix(high, (k + 1f) / rings).WithAlpha(see);
                    for (int i = 0; i < sides; i++)
                    {
                        EfFacet(p[k, i], p[k, i + 1], p[k + 1, i + 1], mid, c0, c0, c1, 0.9f, back);
                        EfFacet(p[k, i], p[k + 1, i + 1], p[k + 1, i], mid, c0, c1, c1, 0.9f, back);
                    }
                }
                if (back)
                    continue;
                Rgba edge = Rgba.White.WithAlpha(0.6f * a), dim = Rgba.White.WithAlpha(0.22f * a);
                for (int i = 0; i < sides; i++)  // the near edges, white
                {
                    V2 d = new V2(p[1, i].x, p[1, i].y) - at;
                    if (d.X * pvFwd.x + d.Y * pvFwd.y > 0f)
                        continue;
                    for (int k = 0; k < rings; k++)
                        IceEdge(p[k, i], p[k + 1, i], 1.4f, k == rings - 1 ? edge : dim);
                    IceEdge(p[3, i], p[3, i + 1], 1.3f, edge);
                    IceEdge(p[1, i], p[1, i + 1], 1.1f, dim);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                float an = seed * 0.9f + i * MathX.Tau / 5f;
                EfIceSpike(at + V2.FromAngle(an) * (wide * 1.02f), (r * 0.7f + 6f) * (1f + 0.3f * EfNoise(seed + i * 9)) * grow, an, 0.92f * a, seed + i, low, high);
            }
        }

        /// An edge of the ice, in the slice being drawn.
        void IceEdge(Vector3 a, Vector3 b, float w, Rgba c)
        {
            Vector3 pa = EfCam(a), pb = EfCam(b), h = EfAcross(b - a) * (w * 0.5f);
            Color ink = EfInk(c);
            EfQuadCam(pa + h, pb + h, pb - h, pa - h, ink, ink, ink, ink);
        }
    }
}
