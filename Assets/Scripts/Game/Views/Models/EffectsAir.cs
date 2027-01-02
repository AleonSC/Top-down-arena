using UnityEngine;

namespace Arena
{
    /// Effects off the floor in the 3D view (Docs/Views.md, "Effects"): swings, blasts, bolts, sparks and glows are drawn by their own looks as
    /// ever, and from EfBegin to EfEnd what those draw stands in the arena instead of lying on its floor (pvMode 6). Top-down is never touched.
    ///   Line, Arc    a round stroke facing the camera, lit along its top, at the height of its ends; a whole ring round something is a wave
    ///                standing on the floor (EfWave)
    ///   Circle       small or solid: a ball; big and see-through: a dome you are inside of (EfDome)
    ///   glows        GlowDisc, GradDisc, FanGradient: a soft ball of light or smoke facing the camera
    ///   the rest     (Tri, Quad, VTri, Polygon) level at that height, a blast's highest in its middle
    ///   dark, faint  shadows, scorches and craters stay on the floor; so does what a look draws after EfDown (cracks, runes, puddles, warnings)
    /// A look with a shape of its own builds it from the solids here: EfCrystal, EfShard, EfSweep, EfWave, EfPillar, EfFlame, EfBolt (all false or
    /// nothing outside the 3D view, where the flat look draws). Which effects stand how: EfShapeOf (EffectShapes.cs). Order: slices of the depth
    /// (EfSlice), so a swing's far side is behind you and its near side in front.
    /// See them all: Tools/Preview/fxaudit.py.
    public partial class ArenaApp
    {
        const int PvAir = 6;             // pvMode: an effect off the floor
        const float EfHand = 17f;        // px: the height hands and blades swing at
        const float EfSmall = 15f;       // a circle or a ring up to this big is a ball or a hoop facing you
        const float EfFaceMost = 72f;    // a soft disc up to this big faces you; bigger ones are light on the floor
        const float EfThin = 2.2f;       // px: a stroke under this is too thin for its two halves to tell apart
        const float EfSliceDeep = 20f;   // px of depth to a slice

        struct EfShape
        {
            public float Z, Dome;   // how high it stands; how much higher its middle (px, over Reach)
            public float Lean;      // a swing's tilt: px up a px to the right of the aim
            public bool Hoops;      // its rings are hoops at its height, not waves on the floor
            public bool Floor;      // it is a mark on the floor
            public bool Marks;      // its rings and discs are marks on the floor (a zone's reach, an aura); the rest stands
        }

        bool efIn;                  // from EfBegin to EfEnd
        V2 efO, efUp;               // the middle of the effect; its tilt (px up a px that way)
        float efZ, efDome, efReach;
        bool efHoops, efMarks;
        bool efFace;                // a picture facing the camera round efC, at efCz
        V2 efC, efCat;              // (where that is drawn and where it stands)
        float efCz;
        int efPlane;                // 1: standing on a line, 2: on a circle (EfWall, EfRim)
        V2 efAlong;
        float efBand, efTall;
        int efSlice = int.MinValue;
        static readonly Vector3 EfToLight = new Vector3(-0.42f, 0.3f, 0.86f);

        bool Ef3D => Pv3D && pvProject;

        /// What's drawn next is an effect round `o` in the air: at height `z`, `dome` higher in the middle of `reach`. Nothing in Top-down.
        void EfBegin(V2 o, float z = EfHand, float dome = 0f, float reach = 100f, bool hoops = false, bool marks = false)
        {
            if (!Ef3D)
                return;
            efIn = true;
            efO = o; efZ = z; efDome = dome; efReach = Mathf.Max(1f, reach); efHoops = hoops; efMarks = marks; efUp = V2.Zero;
            efPlane = 0;
            EfUp();
        }

        void EfBegin(V2 o, EfShape s, float reach, float aim)
        {
            if (!Ef3D || s.Floor)
                return;
            EfBegin(o, s.Z, s.Dome, reach, s.Hoops, s.Marks);
            if (s.Lean != 0f)
                efUp = V2.FromAngle(aim + MathX.Pi / 2f) * s.Lean;
        }

        /// A zone or an aura round `o`: its rings and pools stay on the floor, the rest of it stands up.
        void EfZone(V2 o, float z = EfHand) => EfBegin(o, z, 0f, 100f, false, true);

        /// A wall drawn from above as a band along a line: `band` px to each side of the line through `o` that way. It stands up on that line: what's
        /// drawn across the band goes up it, from z0 at its near side to `tall` above that.
        void EfWall(V2 o, V2 along, float band, float tall, float z0 = 1f)
        {
            EfBegin(o, z0);
            if (!efIn)
                return;
            efPlane = 1; efAlong = along; efBand = Mathf.Max(0.5f, band); efTall = tall;
        }

        /// The same for a band along a circle round `o`: it stands up on that circle, its outer edge its top.
        void EfRim(V2 o, float r, float band, float tall, float z0 = 1f)
        {
            EfBegin(o, z0, 0f, r, true);
            if (!efIn)
                return;
            efPlane = 2; efBand = Mathf.Max(0.5f, band); efTall = tall;
        }

        /// A run of looks over the arena (threads, streams, drops): each at `z` over its own spot, until EfEnd.
        void EfAir(float z = EfHand) => EfBegin(Game.ArenaMid, z, 0f, 100f, false, true);

        void EfEnd()
        {
            if (!efIn)
                return;
            efIn = efFace = false;
            efPlane = 0;
            PvFloor();
        }

        /// Inside an effect: what's drawn next lies on the floor (a crack, a rune, a puddle), until EfUp.
        void EfDown()
        {
            if (efIn && pvMode == PvAir)
                PvFloor();
        }

        /// Back in the air, at the effect's height (or at `z` from here on).
        void EfUp(float z = -1f)
        {
            if (!efIn)
                return;
            if (z >= 0f)
                efZ = z;
            pvMode = PvAir;
            efSlice = int.MinValue;
        }

        /// Inside an effect: what's drawn next climbs from `za` over `a` to `zb` over `b` (a string to something in the air), until EfLevel.
        void EfSlope(V2 a, float za, V2 b, float zb)
        {
            V2 d = b - a;
            efUp = d.LengthSq < 1f ? V2.Zero : d * ((zb - za) / d.LengthSq);
            efZ = za - (a - efO).Dot(efUp);
        }

        /// Level again, `z` off the floor.
        void EfLevel(float z)
        {
            efUp = V2.Zero;
            efZ = z;
        }

        /// How high the effect stands over a point of the floor.
        float EfHeight(V2 p)
        {
            V2 d = p - efO;
            if (efPlane != 0)
                return Mathf.Max(0.5f, efZ + ((efPlane == 1 ? d.Dot(efAlong.Orthogonal()) : d.Length - efReach) + efBand) / (2f * efBand) * efTall);
            float z = efZ + d.Dot(efUp);
            if (efDome > 0f)
            {
                float k = 1f - d.LengthSq / (efReach * efReach);
                if (k > 0f)
                    z += efDome * Mathf.Sqrt(k);
            }
            return z < 1.5f ? 1.5f : z;
        }

        /// Where on the floor it stands over.
        V2 EfFoot(V2 p)
        {
            if (efPlane == 0)
                return p;
            V2 d = p - efO;
            if (efPlane == 1)
                return efO + efAlong * d.Dot(efAlong);
            float l = d.Length;
            return l < 0.01f ? p : efO + d * (efReach / l);
        }

        /// PvPx for an effect.
        Vector3 EfPx(V2 p)
        {
            if (!efFace)
                return EfCam(EfV(p));
            float x = p.X - efC.X, y = efC.Y - p.Y;
            return PvToCam(efCat.X + pvRight.x * x + pvUp.x * y, efCat.Y + pvRight.y * x + pvUp.y * y, efCz + pvUp.z * y);
        }

        /// What's drawn next goes in the slice of the depth `at` is in.
        void EfSliceAt(V2 at)
        {
            float d = (at.X - efO.X) * pvFwd.x + (at.Y - efO.Y) * pvFwd.y;
            int k = Mathf.FloorToInt(d / EfSliceDeep);
            if (k == efSlice)
                return;
            efSlice = k;
            PvGroupAt((efO.X - pvCam.x) * pvFwd.x + (efO.Y - pvCam.y) * pvFwd.y + (k + 0.5f) * EfSliceDeep);
        }

        /// A mark on the floor: a shadow, a scorch, a crater.
        bool EfDark(Rgba c) => !pvGlowNow && c.A < 0.9f && Mathf.Max(c.R, Mathf.Max(c.G, c.B)) < 0.16f;

        /// A round soft shape of radius r round `c` starts: it faces the camera (true: efFace off after it). A big or dark one lies on the floor.
        bool EfDiscBegin(V2 c, float r, Rgba ink)
        {
            if (pvMode != PvAir || efFace || r > EfFaceMost || EfDark(ink) || efMarks && r > EfSmall && (c - efO).LengthSq < 16f)
                return false;
            EfFaceAt(c, Mathf.Max(EfHeight(c), r * 0.35f));
            return true;
        }

        void EfFaceAt(V2 c, float z)
        {
            efFace = true;
            efC = c;
            efCat = EfFoot(c);
            EfSliceAt(efCat);
            efCz = z;
        }

        /// A small picture (a snowflake, a cross, a heart) round `c` faces the camera until EfCardEnd.
        bool EfCard(V2 c, float z = -1f)
        {
            if (pvMode != PvAir || efFace)
                return false;
            EfFaceAt(c, z >= 0f ? z : EfHeight(c));
            return true;
        }

        void EfCardEnd(bool on = true)
        {
            if (on)
                efFace = false;
        }

        // --- The primitives (WorldRenderer.cs, Juice.cs call these while pvMode is PvAir; false: draw it as ever) --------

        /// A soft glow in the air: false outside an effect.
        bool EfGlow(V2 c, float r, Rgba col)
        {
            if (pvMode != PvAir || efFace)
                return false;
            EfPuff(EfFoot(c), Mathf.Max(EfHeight(c), r * 0.35f), r * 0.8f, col);
            return true;
        }

        /// A ring round a body: at height `z` in the 3D view, on the floor as ever in Top-down.
        void EfHoop(V2 c, float z, float r, float width, Rgba col, int segs, float start = 0f, float sweep = MathX.Tau)
        {
            if (efIn)  // (inside an effect: a hoop of its own, then as it was)
            {
                float z0 = efZ;
                bool hoops = efHoops, marks = efMarks, down = pvMode != PvAir;
                efHoops = true; efMarks = false;
                EfUp(z);
                Arc(c, r, width, col, segs, start, sweep);
                efHoops = hoops; efMarks = marks;
                EfUp(z0);
                if (down)
                    EfDown();
                return;
            }
            EfBegin(c, z, 0f, r, true);
            Arc(c, r, width, col, segs, start, sweep);
            EfEnd();
        }

        bool EfOnFloor(Rgba c, bool mark = false)
        {
            if (!mark && !EfDark(c))
                return false;
            PvFloor();
            return true;
        }

        /// A stroke from a to b as a round bar facing the camera.
        bool EfLine(V2 a, V2 b, float width, Rgba c)
        {
            if (efFace)
                return false;
            if (EfOnFloor(c))
            {
                Line(a, b, width, c);
                EfUp();
                return true;
            }
            EfBar(EfV(a), EfV(b), width, width, c, c);
            return true;
        }

        Vector3 EfV(V2 p)
        {
            V2 f = EfFoot(p);
            return new Vector3(f.X, f.Y, EfHeight(p));
        }

        static Vector3 EfV(V2 p, float z) => new Vector3(p.X, p.Y, z);

        /// A round bar from `a` to `b` (arena x, y; z up), `wa` and `wb` thick at its ends, facing the camera: its upper half lighter.
        /// `soft`: shaded straight across from its lighter side to its darker one, for half the corners (the light round a bolt's core).
        void EfBar(Vector3 a, Vector3 b, float wa, float wb, Rgba ca, Rgba cb, bool soft = false)
        {
            float len = (b - a).magnitude;
            if (len < 0.05f)
                return;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 70f), 1, 8);
            Vector3 pa = PvToCam(a.x, a.y, a.z), pb = PvToCam(b.x, b.y, b.z);
            Vector3 up = EfAcross(b - a);
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n, v = (i + 1f) / n;
                Vector3 m = Vector3.Lerp(a, b, (u + v) * 0.5f);
                EfSliceAt(new V2(m.x, m.y));
                Vector3 p = Vector3.Lerp(pa, pb, u), q = Vector3.Lerp(pa, pb, v);
                Vector3 hp = up * (Mathf.Lerp(wa, wb, u) * 0.5f), hq = up * (Mathf.Lerp(wa, wb, v) * 0.5f);
                Rgba cp = ca.Mix(cb, u).WithAlpha(ca.A + (cb.A - ca.A) * u), cq = ca.Mix(cb, v).WithAlpha(ca.A + (cb.A - ca.A) * v);
                EfStroke(p, q, hp, hq, cp, cq, soft);
            }
        }

        /// A piece of a bar in the camera's space, `hp` and `hq` across it at its ends: two halves, the one toward the light lighter.
        /// A thin one (EfThin) or a `soft` one is a single piece, as light on the whole.
        void EfStroke(Vector3 p, Vector3 q, Vector3 hp, Vector3 hq, Rgba cp, Rgba cq, bool soft = false)
        {
            if (pvGlowNow || cp.A + cq.A < 0.5f)
            {
                Color a0 = EfInk(cp), b0 = EfInk(cq);
                EfQuadCam(p + hp, q + hq, q - hq, p - hp, a0, b0, b0, a0);
                return;
            }
            float kp = EfTurned(hp), kq = EfTurned(hq);
            if (soft || Mathf.Max(hp.sqrMagnitude, hq.sqrMagnitude) < EfThin * EfThin * 0.25f)
            {
                kp *= 0.5f; kq *= 0.5f;
                EfQuadCam(p + hp, q + hq, q - hq, p - hp, EfInk(EfSide(cp, kp)), EfInk(EfSide(cq, kq)), EfInk(EfSide(cq, -kq)), EfInk(EfSide(cp, -kp)));
                return;
            }
            Color am = EfInk(cp), bm = EfInk(cq);
            EfQuadCam(p + hp, q + hq, q, p, EfInk(EfSide(cp, kp)), EfInk(EfSide(cq, kq)), bm, am);
            EfQuadCam(p, q, q - hq, p - hp, am, bm, EfInk(EfSide(cq, -kq)), EfInk(EfSide(cp, -kp)));
        }

        /// How far that way across the screen is toward the light, -1 to 1.
        static float EfTurned(Vector3 h) => (h.x * -0.45f + h.y * 0.89f) / Mathf.Max(1e-4f, h.magnitude);

        static Rgba EfSide(Rgba c, float k) => k > 0f ? c.Mix(Rgba.White, 0.32f * k) : EfShade(c, 1f + 0.42f * k);

        static Rgba EfShade(Rgba c, float k) => new Rgba(c.R * k, c.G * k, c.B * k, c.A);

        /// A colour as SetColor would leave it (the Glow setting, a run's end greying, ...).
        static Color EfInk(Rgba c)
        {
            SetColor(c);
            return glCur;
        }

        void EfQuadCam(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            glCur = ca; PvVtx(a); glCur = cb; PvVtx(b); glCur = cc; PvVtx(c);
            glCur = ca; PvVtx(a); glCur = cc; PvVtx(c); glCur = cd; PvVtx(d);
        }

        void EfTriCam(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            glCur = ca; PvVtx(a); glCur = cb; PvVtx(b); glCur = cc; PvVtx(c);
        }

        Vector3 EfCam(Vector3 w) => PvToCam(w.x, w.y, w.z);

        bool EfArc(V2 c, float r, float width, Rgba col, int segs, float start, float sweep)
        {
            if (efFace)
                return false;
            if (EfOnFloor(col, efMarks && r > EfSmall && (sweep > 6f || (c - efO).LengthSq < 16f)))
            {
                Arc(c, r, width, col, segs, start, sweep);
                EfUp();
                return true;
            }
            if (r <= EfSmall)
            {
                EfFaceAt(c, Mathf.Max(EfHeight(c), r * 0.6f));
                Arc(c, r, width, col, segs, start, sweep);
                efFace = false;
                return true;
            }
            if (!efHoops && Mathf.Abs(sweep) > MathX.Tau * 0.97f)
            {
                EfWave(c, r, Mathf.Clamp(5f + width * 2.2f, 7f, 26f) * Mathf.Min(1f, r / 45f), col.WithAlpha(col.A * 0.7f), segs);
                PvFloor();
                arcFlat = true;  // (the wave stands on it already)
                Arc(c, r, width, col.WithAlpha(col.A * 0.8f), segs, start, sweep);
                arcFlat = false;
                EfUp();
                return true;
            }
            segs = Mathf.Max(3, SegsFor(c, r, sweep, Mathf.Min(segs, 64)));
            Vector3 p = Vector3.zero, h = Vector3.zero;
            for (int i = 0; i <= segs; i++)
            {
                V2 d = V2.FromAngle(start + sweep * i / segs), at = c + d * r;
                Vector3 q = EfCam(EfV(at)), g = EfAcross(new Vector3(-d.Y, d.X, 0f)) * (width * 0.5f);
                if (i > 0)
                {
                    EfSliceAt(EfFoot(at));
                    EfStroke(p, q, h, g, col, col);
                }
                p = q; h = g;
            }
            return true;
        }

        /// The way across a line that runs along `along` (arena, z up), in the camera's plane.
        Vector3 EfAcross(Vector3 along)
        {
            float x = Vector3.Dot(along, pvRight), y = Vector3.Dot(along, pvUp), l = Mathf.Sqrt(x * x + y * y);
            return l < 1e-3f ? new Vector3(0f, 1f, 0f) : new Vector3(-y / l, x / l, 0f);
        }

        bool EfCircle(V2 c, float r, Rgba col, int segs)
        {
            if (efFace)
                return false;
            bool mid = (c - efO).LengthSq < 16f;
            if (EfOnFloor(col, efMarks && r > EfSmall && (mid || r > 40f)))
            {
                Circle(c, r, col, segs);
                EfUp();
                return true;
            }
            if (col.A < 0.6f && r > 2.5f && (r <= EfSmall || !mid && r < 46f))
            {
                EfPuff(EfFoot(c), Mathf.Max(EfHeight(c), r * 0.7f), r, col);
                return true;
            }
            if (r > EfSmall && (col.A < 0.6f || r > 40f))
            {
                EfDome(c, r, Mathf.Min(r * 0.55f, 80f), col);
                return true;
            }
            EfBall(EfFoot(c), Mathf.Max(EfHeight(c), r * 0.6f), r, col, segs);
            return true;
        }

        bool efStandWas;

        /// What's drawn next, up to EfStandEnd, is a side-on picture standing on the floor at `ground` and facing the camera: up the screen is up
        /// (a blade of grass, a flame, a falling drop, all drawn over the spot they stand on).
        void EfStand(V2 ground, float z = 0f)
        {
            if (!efIn)
                return;
            efStandWas = pvMode == PvAir;
            pvMode = PvAir;
            EfFaceAt(ground, z);
        }

        /// The same for a flame drawn on the floor or in an effect, whichever it is in: true if it stands because of this.
        bool EfUpright(V2 ground)
        {
            if (!Ef3D || efFace || pvMode != 0 && pvMode != PvAir)
                return false;
            efUpOwn = EfOwn(ground);
            EfStand(ground);
            return true;
        }

        void EfUprightDone(bool on)
        {
            if (!on)
                return;
            EfStandEnd();
            EfOwnDone(efUpOwn);
        }

        bool efUpOwn;

        void EfStandEnd()
        {
            if (!efIn)
                return;
            efFace = false;
            if (!efStandWas)
                PvFloor();
        }
    }
}
