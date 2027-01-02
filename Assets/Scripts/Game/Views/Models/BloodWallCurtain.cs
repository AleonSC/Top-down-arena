using System;
using UnityEngine;

namespace Arena
{
    /// What a Blood Wall is made of in the 3D view (what comes when: BloodWallLook.cs), all in the arena's own px, z up:
    ///   BwWound    the floor torn open along its line, blood welling in it
    ///   BwCurtain  the blood running up out of it: two faces of a sheet, streaked, thinning at its crest, ropes of it up its face, froth at its foot
    ///   BwHands    the hands that come out of it: a wet arm and a clawed hand (the model "BloodWall": Tools/Blender/stones.py), posed as they seize and throw
    ///   BwSpill    the pool it leaves
    public partial class ArenaApp
    {
        const int BwU = 104, BwV = 13;
        static readonly Vector3[,,] bwPos = new Vector3[2, BwU + 1, BwV + 1];
        static readonly Vector3[,] bwSeen = new Vector3[BwU + 1, BwV + 1];
        static readonly Color[,] bwInk = new Color[BwU + 1, BwV + 1];
        static readonly float[,] bwTone = new float[BwU + 1, BwV + 1], bwRing = new float[BwU + 1, BwV + 1];
        static readonly Vector3[] bwFoot = new Vector3[BwU + 1], bwOut = new Vector3[BwU + 1];
        static readonly float[] bwHigh = new float[BwU + 1], bwDeep = new float[BwU];
        static readonly int[] bwOrder = new int[BwU];
        static readonly float[] bwCells = BwMakeCells();

        static float[] BwMakeCells()
        {
            var c = new float[4096];
            for (int i = 0; i < c.Length; i++)
                c[i] = VbRand(i * 3 + 11);
            return c;
        }

        /// Smooth noise, 0 to 1.
        static float BwNoise(float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = x - i, v = y - j;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
            int a = (j & 63) * 64, b = (j + 1 & 63) * 64, p = i & 63, q = i + 1 & 63;
            return Mathf.Lerp(Mathf.Lerp(bwCells[a + p], bwCells[a + q], u), Mathf.Lerp(bwCells[b + p], bwCells[b + q], u), v);
        }

        // --- On the floor ---------------------------------------------------------------------------------------------------------

        /// Torn open from its middle out from `a` to `b` s, closing as it ends: a ragged edge each side, dark at its lips, and cracks running off it.
        void BwWound(BwVis v, float a, float b, float end)
        {
            const int n = 72;
            float open = KnUp((vbT - a) / (b - a)), thin = 1f - VbS(vbT, end - 0.4f, end);
            if (thin <= 0f)
                return;
            for (int i = 2; i < n - 2; i++)  // the cracks
            {
                float q = 2f * i / n - 1f, u = 0.5f + 0.5f * q, l = (10f + 34f * VbRand(i * 3 + 340) * VbRand(i * 5 + 350)) * thin * Mathf.Clamp01((open - Mathf.Abs(q)) * 6f);
                if (VbRand(i * 7 + 360) > 0.42f || l < 2f || !BwOpen(v, u))
                    continue;
                V2 p = Game.WallAt(v.Z, u), o = Game.WallOut(v.Z, u) * (i % 2 == 0 ? 1f : -1f), g = o.Orthogonal(), to = p + o * (7f + l * 0.55f) + g * (l * (VbRand(i + 370) - 0.5f)), tip = to + o * (l * 0.45f) + g * (l * 0.8f * (VbRand(i + 380) - 0.5f));
                for (int layer = 0; layer < 2; layer++)
                {
                    float w = layer == 0 ? 3.4f : 1.3f;
                    var c = layer == 0 ? BwBurnt : VbMid;
                    Quad(p - g * w, p + g * w, to + g * (w * 0.6f), to - g * (w * 0.6f), c);
                    SetColor(c);
                    Tri(to - g * (w * 0.6f), to + g * (w * 0.6f), tip);
                }
            }
            for (int layer = 0; layer < 4; layer++)
            {
                var col = layer == 0 ? BwBurnt : layer == 1 ? VbFloorC : layer == 2 ? VbFloorC.Mix(VbMid, 0.5f) : VbHot.WithAlpha(0.7f);
                V2 in0 = V2.Zero, out0 = V2.Zero;
                for (int i = 0; i <= n; i++)
                {
                    float q = (2f * i / n - 1f) * open, u = 0.5f + 0.5f * q, k = Mathf.Sqrt(Mathf.Max(0f, 1f - q * q / (open * open + 1e-4f))) * thin, wave = 4f * (BwNoise(i * 0.35f, 3f) - 0.5f) * k;
                    float wide = (layer == 0 ? 12f : layer == 1 ? 9f : layer == 2 ? 5.2f : 1.5f) * k, rag = layer < 2 ? 6f : 2.4f;
                    V2 p = Game.WallAt(v.Z, u), o = Game.WallOut(v.Z, u);
                    V2 near = p - o * (wide + k * rag * (VbRand(i + 320) - 0.4f) - wave), far = p + o * (wide + k * rag * (VbRand(i + 420) - 0.4f) + wave);
                    if (i > 0 && BwOpen(v, u))
                        Quad(in0, out0, far, near, col);
                    in0 = near; out0 = far;
                }
            }
        }
        static readonly Rgba BwBurnt = new Rgba(0.05f, 0.01f, 0.02f);

        /// One pool along the line from `a` s, spreading, then drying up from its edge till `b`.
        void BwSpill(BwVis v, float a, float b)
        {
            float k = KnUp((vbT - a) / 0.22f) * (1f - VbS(vbT, b - 0.6f, b));
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < 44; i++)
                {
                    float u = (i + 0.5f) / 44f, w = 24f * (0.55f + 0.6f * VbRand(i + 1000)) * k;
                    if (!BwOpen(v, u) || w < 0.5f)
                        continue;
                    V2 o = Game.WallAt(v.Z, u) + new V2(13f * (VbRand(i + 900) - 0.5f), 13f * (VbRand(i + 950) - 0.5f));
                    if (layer == 0)
                        Circle(o, w + 3.5f * k, VbFloorC.Mix(VbBlack, 0.5f), 18);
                    else if (layer == 1)
                        Circle(o, w, VbFloorC.Mix(VbMid, 0.18f), 18);
                    else if (i % 3 == 0)
                        Line(o + new V2(-w * 0.45f, -w * 0.3f), o + new V2(w * 0.2f, -w * 0.48f), 1.8f * k, VbHot.Mix(VbPale, 0.3f).WithAlpha(0.45f));
                }
        }

        // --- The curtain -----------------------------------------------------------------------------------------------------------

        /// How solid it is drawn: thinner while it stands between the camera and an enemy, thinner still between the camera and you.
        float BwSolid(BwVis v)
        {
            float want = 1f;
            if (game.Me != null && !game.Me.Downed && BwHides(v, game.Me.Disp))
                want = 0.45f;
            else
                foreach (var e in game.Enemies.Values)
                    if (e.Hp > 0f && BwHides(v, e.Disp))
                    {
                        want = 0.64f;
                        break;
                    }
            return v.See += (want - v.See) * Mathf.Min(1f, 6f * Time.deltaTime);
        }

        /// Whether it stands between the camera and somebody at `at`.
        bool BwHides(BwVis v, V2 at)
        {
            if (at.DistanceSq(v.Z.Pos) > 90000f)
                return false;
            V2 back = new V2(-pvFwd.x, -pvFwd.y).Normalized();
            float from = Game.WallGap(v.Z, at, out _);
            for (float d = 15f; d < 90f; d += 15f)
                if (Game.WallGap(v.Z, at + back * d, out float u) * from < 0f && u > 0.02f && u < 0.98f)
                    return true;
            return false;
        }

        void BwCurtain(BwVis v, bool glow)
        {
            var z = v.Z;
            float t = vbT;
            if (glow)
            {
                for (int i = 1; i < 12; i++)
                {
                    float u = i / 12f, h = BwHigh(v, u, t);
                    if (h > 8f)
                        VbPuff(BwAt(z, u, h * 0.55f), 30f, VbGlowC.WithAlpha(0.05f));
                }
                foreach (var r in v.Rings)
                {
                    float a = t - r.T;
                    if (a > 0f && a < 0.2f)
                        VbPuff(BwAt(z, r.U, r.Z), 20f, VbGlowC.WithAlpha(0.5f * (1f - a / 0.2f)));
                }
                return;
            }
            for (int i = v.Rings.Count - 1; i >= 0; i--)
                if (t > v.Rings[i].T + 0.75f)
                    v.Rings.RemoveAt(i);
            int nu = FxCalm ? 52 : BwU, nv = FxCalm ? 8 : BwV;
            float solid = BwSolid(v), stir = FxCalm ? 0.35f : 1f;
            for (int i = 0; i <= nu; i++)
            {
                float u = i / (float)nu, jet = BwNoise(u * 26f, t * 4f * stir), fing = BwNoise(u * 62f + 40f, t * 8f * stir);
                bwFoot[i] = BwAt(z, u); bwOut[i] = BwOut(z, u);
                bwHigh[i] = BwHigh(v, u, t) * (0.6f + 0.34f * jet + 0.55f * fing * fing * fing);
            }
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu, w = j / (float)nv, high = bwHigh[i] * w, ring = 0f;
                    float off = (4.5f * Mathf.Sin(u * 34f + w * 4f - t * 6f * stir) + 7f * (BwNoise(u * 20f, w * 2.4f - t * 3.2f * stir) - 0.5f)) * (0.3f + 0.7f * w) + 20f * w * w * w;
                    foreach (var r in v.Rings)
                    {
                        float a = t - r.T;
                        if (a < 0f)
                            continue;
                        V2 d = new V2((u - r.U) * 2f * Game.WallSide, high - r.Z);
                        float e = (d.Length - 130f * a) / 4.5f;
                        if (e * e < 9f)
                            ring += r.Hard * Mathf.Exp(-e * e - 6f * a);
                    }
                    bwRing[i, j] = ring = Mathf.Min(1f, ring);
                    off -= 7f * ring;
                    float thick = (6.5f + 7f * (1f - w) * (1f - w)) * Mathf.Min(1f, bwHigh[i] / 40f) * (1f - 0.75f * w * w);
                    Vector3 up = bwFoot[i] + new Vector3(0f, 0f, high);
                    bwPos[0, i, j] = up + bwOut[i] * (off - thick);
                    bwPos[1, i, j] = up + bwOut[i] * (off + thick);
                    float bend = u + 0.006f * Mathf.Sin(w * 6f - t * 4f * stir);
                    bwTone[i, j] = 0.5f * BwNoise(bend * 58f, w * 1.5f - t * 3.6f * stir) + 0.5f * BwNoise(bend * 117f + 9f, w * 2.4f - t * 5.4f * stir);
                }
            for (int i = 0; i < nu; i++)
            {
                bwOrder[i] = i;
                bwDeep[i] = -Vector3.Dot((bwFoot[i] + bwFoot[i + 1]) * 0.5f, pvFwd);
            }
            Array.Sort(bwDeep, bwOrder, 0, nu);
            EfBegin(Game.WallAt(z, 0.5f), 10f);
            for (int far = 1; far >= 0; far--)  // the face turned away (only its crest shows over the near one), then the near one
            {
                for (int i = 0; i <= nu; i++)
                {
                    int s = BwNear(i) ^ far;
                    for (int j = far == 1 ? nv - 3 : 0; j <= nv; j++)
                    {
                        bwSeen[i, j] = EfCam(VbOver(bwPos[s, i, j]));
                        bwInk[i, j] = BwInkAt(s, i, j, nu, nv, solid);
                    }
                }
                for (int o = 0; o < nu; o++)
                {
                    int i = bwOrder[o];
                    if (bwHigh[i] < 3f && bwHigh[i + 1] < 3f || BwNear(i) != BwNear(i + 1))
                        continue;
                    EfSliceAt(VbXY((bwFoot[i] + bwFoot[i + 1]) * 0.5f));
                    for (int j = far == 1 ? nv - 3 : 0; j < nv; j++)
                        EfQuadCam(bwSeen[i, j], bwSeen[i + 1, j], bwSeen[i + 1, j + 1], bwSeen[i, j + 1], bwInk[i, j], bwInk[i + 1, j], bwInk[i + 1, j + 1], bwInk[i, j + 1]);
                }
            }
            EfEnd();
            BwRopes(v, t * stir, solid);
        }

        /// Which of its faces is turned to the camera there.
        int BwNear(int i) => Vector3.Dot(bwOut[i], bwFoot[i] - pvCam) < 0f ? 1 : 0;

        Color BwInkAt(int s, int i, int j, int nu, int nv, float solid)
        {
            int i0 = Math.Max(0, i - 1), i1 = Math.Min(nu, i + 1), j0 = Math.Max(0, j - 1), j1 = Math.Min(nv, j + 1);
            Vector3 p = bwPos[s, i, j], n = Vector3.Cross(bwPos[s, i1, j] - bwPos[s, i0, j], bwPos[s, i, j1] - bwPos[s, i, j0]).normalized;
            if (Vector3.Dot(n, p - pvCam) > 0f)
                n = n * -1f;
            float k = bwTone[i, j], w = j / (float)nv;
            n = (n + bwOut[i] * (0.9f * (k - 0.5f)) + new Vector3(0.5f * (bwTone[i1, j] - bwTone[i0, j]), 0f, 0.3f * w)).normalized;
            Rgba col = VbMid.Mix(VbDeep, Mathf.Clamp01(1.45f - 2f * k + 0.4f * (1f - w))).Mix(VbHot, Mathf.Clamp01(3.4f * (k - 0.64f)) * 0.9f + 0.4f * VbS(w, 0.82f, 1f))
                .Mix(VbPale, Mathf.Clamp01(0.7f * bwRing[i, j] + Mathf.Clamp01(5f * (k - 0.82f))));
            var ink = VbInk(n, VbDeep, col, 0.45f * VbS(k, 0.62f, 0.85f));
            ink.a *= (0.95f - 0.55f * VbS(w, 0.75f, 1f) * (1f - k)) * solid;
            return ink;
        }

        /// The thick ropes of it that run up its face, what it throws off its crest and the froth at its foot.
        void BwRopes(BwVis v, float t, float solid)
        {
            var z = v.Z;
            for (int i = 0; i < 13 && solid > 0.55f; i++)
            {
                float u = Mathf.Clamp01((i + 0.5f) / 13f + 0.02f * Mathf.Sin(t * 1.3f + i * 2f)), h = BwHigh(v, u, vbT) * (0.72f + 0.3f * VbRand(i + 500));
                if (h < 12f)
                    continue;
                int q = i;
                Vector3 f = BwAt(z, u), w = BwOut(z, u), g = new Vector3(-w.y, w.x, 0f);
                float s = Vector3.Dot(w, f - pvCam) < 0f ? 1f : -1f;
                VbTube(x => f + w * (s * (12f - 6f * x) + 20f * x * x * x) + g * (5f * Mathf.Sin(x * 5f - t * 5f + q * 1.7f)) + new Vector3(0f, 0f, h * x), x => (2.8f + 1.4f * Mathf.Sin(x * 11f - t * 15f + q)) * (1f - 0.75f * x), 12, 6, VbDeep, VbMid);
            }
            for (int i = 0; i < (FxCalm ? 16 : 60); i++)
            {
                float cyc = t * (1.5f + 0.8f * VbRand(i + 600)) + VbRand(i + 601) * 7f, ph = cyc - Mathf.Floor(cyc);
                int n = Mathf.FloorToInt(cyc) * 64 + i;
                float u = VbRand(n + 700), h = BwHigh(v, u, vbT), s = VbRand(n + 701) < 0.6f ? 1f : -1f;
                if (h < 20f)
                    continue;
                if (i % 3 != 0)
                    VbBall(BwAt(z, u, h * 1.02f + 62f * ph - 125f * ph * ph) + BwOut(z, u) * (18f + s * 30f * ph), (1.5f + 2.6f * VbRand(n + 702) * VbRand(n + 703)) * (1f - 0.5f * ph), i % 2 == 0 ? VbHot : VbMid);
                else
                    VbBall(BwAt(z, u, 3f + 34f * ph * (1f - ph)) + BwOut(z, u) * (s * (13f + 12f * ph)), (2f + 3f * VbRand(n + 704)) * (1f - 0.6f * ph), VbMid.Mix(VbHot, 0.4f));
            }
        }

        // --- Its hands --------------------------------------------------------------------------------------------------------------

        void BwHands(BwVis v, bool glow)
        {
            for (int i = v.Hands.Count - 1; i >= 0; i--)
            {
                float a = vbT - v.Hands[i].T;
                if (a > 0.6f)
                    v.Hands.RemoveAt(i);
                else
                    BwHandOut(v, v.Hands[i], i, a, glow);
            }
        }

        /// One of them, `a` s since it had them (below 0: on its way): out over them, shut on them, flung open as it throws them off, and back in.
        void BwHandOut(BwVis v, BwHand h, int i, float a, bool glow)
        {
            float reach = VbS(a, -Game.WallGrab, 0f) * (1f - VbS(a, 0.26f, 0.56f)), shut = VbS(a, -0.05f, 0.04f) * (1f - VbS(a, 0.08f, 0.17f)), fling = VbS(a, 0.05f, 0.17f);
            if (reach < 0.04f)
                return;
            float big = 1f, tall = 24f;
            V2 at = h.At;
            if (game.Enemies.TryGetValue(h.Foe, out var e))
            {
                big = Mathf.Clamp(e.Radius / 15f, 0.9f, 1.7f);
                tall *= big;
            }
            V2 foot = Game.WallAt(v.Z, h.U), way = (at - foot).Normalized();
            float gap = Mathf.Max(14f, (at - foot).Length), face = way.Angle;
            var d = new Vector3(way.X, way.Y, 0f);
            var from = new Vector3(foot.X, foot.Y, 34f * big) - d * 3f;
            // (its wrist: over the wall's foot, then with them as it throws)
            Vector3 wrist = from + d * ((gap - 12f * big + 30f * fling) * reach) + new Vector3(0f, 0f, (tall - 34f * big + 16f) * reach + 12f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(reach)) * (1f - fling));
            if (glow)
            {
                VbPuff(wrist + d * 14f, 24f * big, VbGlowC.WithAlpha(0.3f * reach));
                return;
            }
            var side = new Vector3(-d.y, d.x, 0f);
            VbTube(u => Vector3.Lerp(from, wrist, u) + new Vector3(0f, 0f, 11f * Mathf.Sin(u * MathX.Pi)) + side * (3.5f * Mathf.Sin(u * 6f + i) * Mathf.Sin(u * MathX.Pi)),
                u => (10f - 4.2f * Mathf.Sin(u * 2.4f) + 0.7f * Mathf.Sin(u * 21f - a * 30f)) * big * (0.35f + 0.65f * reach), 12, 9, VbDeep, VbMid);
            int mode = pvMode;
            float size = 0.82f * big * (0.4f + 0.6f * reach);
            if (MsThingBegin(FormThings + 830000 + (v.Z.Id & 255) * 16 + i, new V2(wrist.x, wrist.y), face, size, VbMid.Mix(VbHot, 0.35f), 44f, FormPose(a + 1f), 1f, 0f, wrist.z))
            {
                if (BmAb("BloodWall"))
                    BmBloodHand(shut, fling, h.U < 0.5f ? 1f : -1f);
                MsThingEnd();
            }
            FormDone(new V2(wrist.x, wrist.y), mode);
        }

        /// The hand, from its wrist: open and clawed, `shut` on them, palm up and out as it has flung them. `thumb`: the side its thumb's on.
        void BmBloodHand(float shut, float fling, float thumb)
        {
            BmBone hand = BmAt(Vector3.zero, Mathf.Lerp(0.5f, -0.35f, fling), 0f, 0.15f * thumb);
            if (thumb < 0f)
                hand = hand.Mirror();
            BmHang("palm", hand);
            float curl = Mathf.Lerp(Mathf.Lerp(0.05f, 0.75f, shut), -0.18f, fling), wide = Mathf.Lerp(Mathf.Lerp(0.07f, 0.015f, shut), 0.085f, fling);
            for (int f = 0; f < 4; f++)
            {
                float y = f == 0 ? -7.2f : f == 1 ? -2.5f : f == 2 ? 2.4f : 7f, l = f == 0 ? 0.84f : f == 3 ? 0.94f : 1.05f;
                BmFinger(hand, V3(15f, y, 1.6f - 0.03f * y * y), y * wide, curl * (1f + 0.08f * f), l, true);
            }
            BmFinger(hand, V3(6.4f, 9.6f, -2.2f), Mathf.Lerp(0.95f, 0.3f, shut), 0.35f + curl * 0.8f, 0.9f, false);
        }

        /// A finger from `at` in the hand, `aside` off straight ahead, bent by `curl` at each joint; the thumb has one bone fewer.
        void BmFinger(BmBone hand, Vector3 at, float aside, float curl, float size, bool three)
        {
            float bend = curl;
            Vector3 p = at;
            for (int k = three ? 0 : 1; k < 3; k++)
            {
                var d = new Vector3(Mathf.Cos(aside) * Mathf.Cos(bend), Mathf.Sin(aside) * Mathf.Cos(bend), -Mathf.Sin(bend));
                var z = new Vector3(Mathf.Cos(aside) * Mathf.Sin(bend), Mathf.Sin(aside) * Mathf.Sin(bend), Mathf.Cos(bend));
                BmHang(k == 0 ? "knuckle" : k == 1 ? "joint" : "claw", BmBone.Along(hand.At(p), hand.Way(d), hand.Way(z)), 0f, size);
                p += d * ((k == 0 ? 10.5f : 8.5f) * size);
                bend += curl * 0.9f + 0.12f;
            }
        }
    }
}
