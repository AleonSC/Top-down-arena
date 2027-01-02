using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Round things in the 3D view rounded by the graphics card (Docs/ViewGpu.md, step 4): a disc, a glow or a shot's lit ball is collected as one
    /// square, and View.shader works out its rim and its shading for each pixel, where it was 24 to 72 corners worked out here each frame. Only
    /// while the frame goes to the card (pvGpu); any other way, and where a hole in the floor cuts it, it's triangles as ever.
    ///
    /// A shot's spikes are kept too: what PvStampBegin .. PvStampEnd drew is put back for the next shot of the same size, colour and turn.
    public partial class ArenaApp
    {
        const float PvDiscLook = 8f;  // on top of a corner's look.w: it's a disc's (View.shader)
        const float PvDiscBall = 2f, PvDiscLight = 3f;  // in a disc's third number: a lit ball (RlOrbShade), a light on the floor (LightFall at FloorRings, LightingLook.cs)
        readonly List<int> dsAt = new List<int>(4096);          // the frame's corners that are a disc's (pvV)
        readonly List<Vector4> dsUv = new List<Vector4>(4096);  // ...where in it (1: its rim), how far out it turns, and how strong it is there (its middle: 1)

        /// Can the card round what's drawn next?
        bool PvRounds => pvProject && pvGpu && pvCut == PvCut.None && !levelOn && !glClipOn;

        /// A disc of radius r round `c` in the colour set now, drawn where it would be: as strong as that in the middle, `midA` of it `mid` of the
        /// way out, then fading to nothing at the rim (mid 1: cut off there). False: not here, draw it as triangles.
        bool PvDisc(V2 c, float r, float mid = 1f, float midA = 1f)
        {
            if (!PvRounds || r <= 0f)
                return false;
            if (pvMode == 4)  // (a sprite: it leaves out what's far from it)
            {
                float far = (c - pvAnchor).Length + r * 1.5f;
                if (far * far > pvReach2)
                    return false;
            }
            else if (pvMode != 0 && !(pvMode == PvAir && efFace) && !(pvMode == 5 && rlDiscOn))
                return false;
            Vector3 o = Px(c);
            return PvDiscAt(o, Px(new V2(c.X + r, c.Y)) - o, Px(new V2(c.X, c.Y + r)) - o, r, mid, midA);
        }

        /// The same round `o`, `x` and `y` out to its rim (the camera's space).
        bool PvDiscAt(Vector3 o, Vector3 x, Vector3 y, float r, float mid, float midA)
        {
            if (o.z < 2f * r + 20f)
                return false;  // (right at the camera)
            float k = 1f + 1f / Mathf.Max(0.5f, r * pvFocal / o.z);  // (a pixel wider, for its soft edge)
            x *= k; y *= k;
            Vector3 a = o - x - y, b = o + x - y, c = o + x + y, d = o - x + y;
            int at = pvV.Count;
            PvVtx(a); PvVtx(b); PvVtx(c);
            PvVtx(a); PvVtx(c); PvVtx(d);
            if (pvV.Count != at + 6)
                return true;
            for (int i = 0; i < 6; i++)
                dsAt.Add(at + i);
            var p = new Vector4(-k, -k, mid, midA);
            var q = new Vector4(k, k, mid, midA);
            dsUv.Add(p); dsUv.Add(new Vector4(k, -k, mid, midA)); dsUv.Add(q);
            dsUv.Add(p); dsUv.Add(q); dsUv.Add(new Vector4(-k, k, mid, midA));
            return true;
        }

        /// A light's fan (DrawLightFan) on the floor: a triangle for each ray, its bands worked out by the card (`floor`: FloorRings', else HazeRings'). False: not here.
        bool PvLightFan(LightFan f, Rgba col, float a, bool floor)
        {
            if (!PvRounds || pvMode != 0)
                return false;
            SetColor(col.WithAlpha(a));
            const float ring = 0.4f;
            float mid = floor ? PvDiscLight : ring, midA = floor ? 1f : LightFall(1f, ring, 1f), one = 1f / f.Reach;
            Vector3 o = Px(f.At), x = Px(new V2(f.At.X + 1f, f.At.Y)) - o, y = Px(new V2(f.At.X, f.At.Y + 1f)) - o;
            V2 d = V2.FromAngle(f.Ang[f.N - 1]) * f.Dist[f.N - 1];
            Vector3 was = o + x * d.X + y * d.Y;
            var at = new Vector4(0f, 0f, mid, midA);
            var wasAt = new Vector4(d.X * one, d.Y * one, mid, midA);
            for (int i = 0; i < f.N; i++)
            {
                d = V2.FromAngle(f.Ang[i]) * f.Dist[i];
                Vector3 now = o + x * d.X + y * d.Y;
                var nowAt = new Vector4(d.X * one, d.Y * one, mid, midA);
                int k = pvV.Count;
                PvVtx(o); PvVtx(was); PvVtx(now);
                dsAt.Add(k); dsAt.Add(k + 1); dsAt.Add(k + 2);
                dsUv.Add(at); dsUv.Add(wasAt); dsUv.Add(nowAt);
                was = now; wasAt = nowAt;
            }
            return true;
        }

        /// Circle while a shot is drawn (RlShotShape says the same of its triangles): its halo, its ball, or what's on the ball.
        bool RlShotDisc(V2 c, float r, Rgba col)
        {
            if (!PvRounds)
                return false;
            SetColor(col);  // (the shape before it goes in)
            if (rlSkip || r * r * Mathf.PI < 0.05f)
                return true;
            c += rlShift;
            float ink = glCur.r + glCur.g + glCur.b;
            if (rlSolids.Count == 0 && !rlOrb && glCur.a < 0.9f && ink < 0.13f)
                return false;  // (its shadow or a mark on the floor)
            bool solid = glCur.a >= rlSolidA && r < rlR * rlLong, ball = false;
            V2 on = c;
            if (rlOrb && (c - rlOrbC).Length + r <= rlOrbR * 1.12f && !(solid && r > rlOrbR * 0.6f))
                on = rlOrbC;
            else if (solid)
                ball = true;
            else if (r >= rlR * 4f)
                return false;
            Vector3 o = RlCardCam(c, on);
            if (!PvDiscAt(o, RlCardCam(new V2(c.X + r, c.Y), on) - o, RlCardCam(new V2(c.X, c.Y + r), on) - o, r, ball ? PvDiscBall : 1f, 1f))
                return false;
            if (ball)
            {
                if (!rlOrb || r > rlOrbR)
                {
                    rlOrbC = c;
                    rlOrbR = r;
                }
                rlOrb = true;
            }
            return true;
        }

        Vector3 RlCardCam(V2 p, V2 c)
        {
            var w = RlOnCard(p, c);
            return PvToCam(w.x, w.y, w.z);
        }

        // --- Stamps --------------------------------------------------------------------------------------------------------

        struct PvStampKey : System.IEquatable<PvStampKey>
        {
            public int Shape, Turn, Side;
            public float R;
            public Color Col;
            public bool Equals(PvStampKey o) => Shape == o.Shape && Turn == o.Turn && Side == o.Side && R == o.R && Col.Equals(o.Col);
            public override bool Equals(object o) => o is PvStampKey k && Equals(k);
            public override int GetHashCode() => ((Shape * 397 ^ Turn) * 397 ^ Side) * 397 ^ R.GetHashCode() ^ Col.GetHashCode();
        }

        sealed class PvStampKept { public Vector3[] P; public Color[] C; }  // P: from the shot's middle: to the camera's right, away from it along the floor, up

        const int PvStampTurns = 120, PvStampSides = 72;  // how finely a shot's own turn and where it is from the camera are told apart (3 and 5 degrees)
        const int PvStampMost = 4000;
        readonly Dictionary<PvStampKey, PvStampKept> pvStamps = new Dictionary<PvStampKey, PvStampKept>();
        PvStampKey pvStampNow;
        int pvStampFrom = -1;
        Vector3 pvStampO;

        /// A solid part of the shot being drawn, `shape` turned `rot` (the same again every `fold`-th of a turn), is next. True: it's in already, from
        /// when one like it was drawn. False: draw it turned `rot`, as that now says, then PvStampEnd.
        bool PvStamp(int shape, float r, Rgba col, int fold, ref float rot)
        {
            pvStampFrom = -1;
            if (!PvRounds || !rlOn || !rlShot || rlSkip)
                return rlSkip && rlOn;
            SetColor(col);
            float yaw = Mathf.Atan2(pvRight.y, pvRight.x), whole = MathX.Tau / fold, one = MathX.Tau / PvStampTurns;
            int turns = PvStampTurns / fold, turn = Mathf.RoundToInt(Mathf.Repeat(rot - yaw, whole) / one) % turns;
            rot = yaw + turn * one;
            Vector3 mid = PvToCam(rlAt.X + rlShift.X, rlAt.Y + rlShift.Y, rlZ0);
            float ahead = mid.y * pvUp.z + mid.z * pvFwd.z, flat = Mathf.Sqrt(Mathf.Max(0f, mid.y * mid.y + mid.z * mid.z - ahead * ahead));
            pvStampNow = new PvStampKey { Shape = shape, Turn = turn, Side = Mathf.RoundToInt(Mathf.Atan2(mid.x, flat) / (MathX.Tau / PvStampSides)), R = r, Col = glCur };
            // (across the floor from the camera, and up: how far each goes up the screen and into it)
            float fy = Mathf.Sqrt(pvUp.x * pvUp.x + pvUp.y * pvUp.y), fz = Mathf.Sqrt(pvFwd.x * pvFwd.x + pvFwd.y * pvFwd.y);
            if (!pvStamps.TryGetValue(pvStampNow, out var kept))
            {
                pvStampFrom = pvV.Count;
                pvStampO = mid;
                return false;
            }
            float uy = pvUp.z, uz = pvFwd.z;
            if (pvBad || pvMode == 2)
            {
                pvBad = false;
                return true;  // (none of it shows: PvVtx)
            }
            int from = pvV.Count / 3, n = kept.P.Length;
            for (int i = 0; i < n; i++)  // (as PvVtx, all of it at once: PvRounds says no hole in the floor cuts it)
            {
                Vector3 p = kept.P[i];
                pvV.Add(new Vector3(mid.x + p.x, mid.y + p.y * fy + p.z * uy, mid.z + p.y * fz + p.z * uz));
            }
            pvC.AddRange(kept.C);
            for (int i = 0; i < n; i += 3)
                pvGlowOf.Add(pvGlowNow);
            if (n > 0)
                PvRunTo(from, from + n / 3);
            return true;
        }

        void PvStampEnd()
        {
            if (pvStampFrom < 0)
                return;
            RlFlush();
            int from = pvStampFrom, n = pvV.Count - from;
            pvStampFrom = -1;
            if (pvStamps.Count >= PvStampMost)
                pvStamps.Clear();
            var kept = new PvStampKept { P = new Vector3[n], C = new Color[n] };
            float fy = Mathf.Sqrt(pvUp.x * pvUp.x + pvUp.y * pvUp.y), fz = Mathf.Sqrt(pvFwd.x * pvFwd.x + pvFwd.y * pvFwd.y);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = pvV[from + i] - pvStampO;
                kept.P[i] = new Vector3(v.x, v.y * fy + v.z * fz, v.y * pvUp.z + v.z * pvFwd.z);
                kept.C[i] = pvC[from + i];
            }
            pvStamps[pvStampNow] = kept;
        }
    }
}
