using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Round things in the 3D view rounded by the graphics card (Docs/ViewGpu.md, step 4): a disc, a glow or a shot's lit ball is collected as one
    /// square, and View.shader works out its rim and its shading for each pixel, where it was 24 to 72 corners worked out here each frame. Only
    /// while the frame goes to the card (pvGpu); any other way, and where a hole in the floor cuts it, it's triangles as ever.
    ///
    /// A whole enemy shot is one square too (PvShotCard): its glow, a boss's spinning spikes, its ball and heart, and so is an orb of the Colossus's rings (PvOrbCard).
    public partial class ArenaApp
    {
        const float PvDiscLook = 8f;  // on top of a corner's look.w: it's a disc's (View.shader)
        const float PvDiscBall = 2f, PvDiscLight = 3f;  // in a disc's third number: a lit ball (RlOrbShade), a light on the floor (LightFall at FloorRings, LightingLook.cs)
        readonly List<int> dsAt = new List<int>(4096);          // the frame's corners that are a disc's (pvV)
        readonly List<Vector4> dsUv = new List<Vector4>(4096);  // ...where in it (1: its rim), how far out it turns, and how strong it is there (its middle: 1)

        /// Can the card round what's drawn next?
        bool PvRounds => PvRoundsTurned && !levelOn;
        bool PvRoundsTurned => pvProject && pvGpu && pvCut == PvCut.None && !glClipOn;  // (or kept level over a turned body: a card's discs, PvCardDisc)

        /// PvDisc on a body's card (an icon over a head): all of it has to be on the card's upright part, or on one side of it where it lies flat (PvPx).
        bool PvCardDisc(V2 c, float r)
        {
            if (!PvRoundsTurned || pvMode != 1 || rlOn || r <= 0f)
                return false;
            V2 at = (levelOn ? levelAt + UnrotateView(c - levelAt) : c) - pvAnchor;
            float far = at.Length + r * 1.5f, hl = Mathf.Sqrt(pvFwd.x * pvFwd.x + pvFwd.y * pvFwd.y), along = hl > 1e-4f ? (at.X * pvFwd.x + at.Y * pvFwd.y) / hl : 0f;
            if (hl <= 1e-4f || far * far > pvReach2 || Mathf.Abs(Mathf.Abs(along) - pvBend) < r * 1.1f || Mathf.Abs(along) < pvBend && r > pvBend)
                return false;
            Vector3 o = Px(c);
            return PvDiscAt(o, Px(new V2(c.X + r, c.Y)) - o, Px(new V2(c.X, c.Y + r)) - o, r, 1f, 1f);
        }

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
            else if (pvMode != 0 && pvMode != 3 && !(pvMode == PvAir && efFace) && !(pvMode == 5 && rlDiscOn))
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
            return PvSquare(o, x * k, y * k, k, mid, midA);
        }

        const float PvBandLook = -1f, PvBodyLook = -3f, PvHexLook = -4f;  // in a square's third number: a ring (its inner rim under that), a body's shadow, a hexagon (how strong its edge is under that)

        /// A flat ring on the floor (or facing the camera, a small one in an effect) from r0 to r1 round `c`, `c0` at its inner rim running to `c1` at its outer: one colour, only its strength changes. False: not here, draw it as triangles.
        bool PvBand(V2 c, float r0, float r1, Rgba c0, Rgba c1)
        {
            if (!PvRounds || pvMode != 0 && pvMode != 3 && !(pvMode == PvAir && efFace) || rlOn || r1 <= 0f || c0.R != c1.R || c0.G != c1.G || c0.B != c1.B)
                return false;
            float most = Mathf.Max(c0.A, c1.A);
            if (most <= 0f)
                return true;
            Vector3 o = Px(c);
            if (o.z < 2f * r1 + 20f)
                return false;  // (right at the camera)
            SetColor(c1.WithAlpha(most));
            float k = 1f + 1f / Mathf.Max(0.5f, r1 * pvFocal / o.z);
            return PvSquare(o, (Px(new V2(c.X + r1, c.Y)) - o) * k, (Px(new V2(c.X, c.Y + r1)) - o) * k, k, PvBandLook - Mathf.Clamp01(r0 / r1), c1.A >= c0.A ? c0.A / most : 2f + c1.A / most);
        }

        const float PvPuffLook = -5.5f, PvBallLook = -6.5f, PvSkullLook = -7f, PvFadeLook = -9f;  // ...a puff, a lit ball, a skull (how far its jaw is open under that), a disc fading to another colour

        /// A whole puff (EfPuff), its body and the lit top of it, R out to its edge round `o` (the camera's space). False: as its two discs.
        bool PvPuff(Vector3 o, float R, Rgba col)
        {
            if (!PvRounds || o.z < 2f * R + 20f)
                return false;
            SetColor(col);
            return PvSquare(o, new Vector3(R, 0f, 0f), new Vector3(0f, R, 0f), 1f, PvPuffLook, 0f);
        }

        /// A solid ball (EfBall), light at its upper left. False: as triangles.
        bool PvBall(Vector3 o, float r, Rgba col)
        {
            if (!PvRounds || r <= 0f || o.z < 2f * r + 20f)
                return false;
            SetColor(col);
            float k = 1f + 1f / Mathf.Max(0.5f, r * pvFocal / o.z);
            return PvSquare(o, new Vector3(r * k, 0f, 0f), new Vector3(0f, r * k, 0f), k, pvGlowNow ? 1f : PvBallLook, pvGlowNow ? 1f : 0f);
        }

        /// A skull of gas (VnSkull): `x` and `y` its own right and up, as long as it's half wide. False (or tinted: its colours are the shader's own): as triangles.
        bool PvSkull(Vector3 o, Vector3 x, Vector3 y, float open, float a)
        {
            const float k = 1.7f;
            if (!PvRounds || o.z < 4f * x.magnitude + 20f)
                return false;
            Rgba lime = VenomLime.WithAlpha(a);
            SetColor(lime);
            return glCur.Equals(lime.ToColor()) && PvSquare(o, x * k, y * k, k, PvSkullLook - 0.9f * Mathf.Clamp01(open), 0f);
        }

        /// An oval round `c`, `x` and `y` out to its rim, going from `inner` to nothing there, its colour to `outer`'s. False: as triangles.
        bool PvFade(V2 c, V2 x, V2 y, Rgba inner, Rgba outer)
        {
            if (!PvRounds || rlOn || pvMode != 0 && pvMode != 3 && !(pvMode == PvAir && efFace))
                return false;
            Vector3 o = Px(c);
            if (o.z < 2f * Mathf.Max(x.Length, y.Length) + 20f)
                return false;
            SetColor(outer.WithAlpha(1f));
            Color to = glCur;
            SetColor(inner);
            return PvSquare(o, Px(c + x) - o, Px(c + y) - o, 1f, PvFadeLook, Mathf.Round(Mathf.Clamp01(to.r) * 31f) * 1024f + Mathf.Round(Mathf.Clamp01(to.g) * 31f) * 32f + Mathf.Round(Mathf.Clamp01(to.b) * 31f));
        }

        /// A body's shadow (PvBodyShadow): an oval round `mid`, `along` and `across` out to where it's gone. False: as triangles.
        bool PvBodyOval(V2 mid, V2 along, V2 across, Rgba dark)
        {
            if (!PvRounds || pvMode != 0 || rlOn)
                return false;
            Vector3 o = Px(mid);
            if (o.z < 2f * along.Length + 20f)
                return false;
            SetColor(dark);
            return PvSquare(o, Px(mid + along) - o, Px(mid + across) - o, 1f, PvBodyLook, 0f);
        }

        /// A hexagon on the floor, its corners r from `c` (the first to the right): filled, and a thin line along its edge (1 wide at r 28, halfway from the fill to white), `edge` strong. False: as triangles.
        bool PvHex(V2 c, float r, Rgba fill, float edge)
        {
            if (!PvRounds || pvMode != 0 || rlOn)
                return false;
            Vector3 o = Px(c);
            if (o.z < 2f * r + 20f)
                return false;
            SetColor(fill);
            float k = 1.02f + 1f / Mathf.Max(0.5f, r * pvFocal / o.z);
            return PvSquare(o, (Px(new V2(c.X + r, c.Y)) - o) * k, (Px(new V2(c.X, c.Y + r)) - o) * k, k, PvHexLook - Mathf.Clamp01(edge), 0f);
        }

        /// A square for the card to draw on, `x` and `y` its half sides: k there, and what it is (View.shader, Frag).
        bool PvSquare(Vector3 o, Vector3 x, Vector3 y, float k, float mid, float midA)
        {
            Vector3 a = o - x - y, b = o + x - y, c = o + x + y, d = o - x + y;
            int at = pvV.Count;
            if (!PvFour(a, b, c, d, glCur, glCur, glCur, glCur))
                return true;
            for (int i = 0; i < 4; i++)
                dsAt.Add(at + i);
            var p = new Vector4(-k, -k, mid, midA);
            var q = new Vector4(k, k, mid, midA);
            dsUv.Add(p); dsUv.Add(new Vector4(k, -k, mid, midA)); dsUv.Add(q);
            dsUv.Add(new Vector4(-k, k, mid, midA));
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
            if (!f.Shadowed && o.z > f.Reach + 20f)  // (nothing in its way: one square)
                return PvSquare(o, x * f.Reach, y * f.Reach, 1f, mid, midA);
            V2 d = V2.FromAngle(f.Ang[f.N - 1]) * f.Dist[f.N - 1];
            Vector3 was = o + x * d.X + y * d.Y;
            int at = pvV.Count, tri = pvT.Count / 3;
            pvV.Add(o); pvC.Add(glCur); dsAt.Add(at); dsUv.Add(new Vector4(0f, 0f, mid, midA));
            pvV.Add(was); pvC.Add(glCur); dsAt.Add(at + 1); dsUv.Add(new Vector4(d.X * one, d.Y * one, mid, midA));
            for (int i = 0; i < f.N; i++)
            {
                d = V2.FromAngle(f.Ang[i]) * f.Dist[i];
                int k = pvV.Count;
                pvV.Add(o + x * d.X + y * d.Y); pvC.Add(glCur); dsAt.Add(k); dsUv.Add(new Vector4(d.X * one, d.Y * one, mid, midA));
                pvT.Add(at); pvT.Add(k - 1); pvT.Add(k);
                pvGlowOf.Add(pvGlowNow);
            }
            PvRunOn(tri, f.N, at);
            pvWeld = pvV.Count;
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

        // --- Whole shots --------------------------------------------------------------------------------------------------

        const float PvShotLook = 4f, PvOrbLook = 1000f;  // in a square's third number: a whole shot, its radius on top; a boss's orb, how far its glow goes on top

        /// A round enemy shot of radius r on one square, all of it worked out by the card (View.shader, Shot): a boss's (`turn`: its spikes') or any other's (-1). False: draw it in parts.
        bool PvShotCard(V2 at, float r, float turn, Rgba c)
        {
            if (!PvRounds || !rlOn || !rlShot)
                return false;
            SetColor(c);
            if (!glCur.Equals(c.ToColor()) || glCur.a < 1f)  // (faint or tinted: its other colours are the shader's own)
                return false;
            at += rlShift;
            return rlSkip || PvShotSquare(RlCardCam(at, at), r, turn);
        }

        /// It, in the colour set now, round `o` (the camera's space).
        bool PvShotSquare(Vector3 o, float r, float turn)
        {
            float half = (r + 5f) * 1.04f + 0.5f;  // (round its glow, and the spikes seen from any side)
            half += half / Mathf.Max(0.5f, half * pvFocal / Mathf.Max(1f, o.z));
            return o.z >= 2f * half + 20f && PvSquare(o, new Vector3(half, 0f, 0f), new Vector3(0f, -half, 0f), half, PvShotLook + r, turn < 0f ? -1f : Mathf.Repeat(turn, MathX.Tau));
        }

        /// A boss's plain shot, its shadow and all, straight onto its squares: a boss fills the room with them (DrawStandingShot has it otherwise). False: draw it that way.
        bool PvBossShot(Bullet b, float t)
        {
            if (!b.FromBoss || b.Kind < Defs.SmallShot || b.Kind > Defs.FastShot || !Pv3D || !PvRounds || pvMode != 0 || pvEye || PacSkin || foeQuiet)
                return false;
            Rgba c = ShotColor(b.Kind, b.Owner);
            SetColor(c);
            if (!glCur.Equals(c.ToColor()) || glCur.a < 1f)
                return false;
            V2 at = ShotShown(b);
            float r = Mathf.Max(3f, b.Radius), deep = (at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y;
            Vector3 o = PvToCam(at.X, at.Y, PvShotLift + GunRise(b, PvShotLift));
            if (o.z < 2f * (r + 8f) + 20f)
                return false;  // (right at the camera)
            float span = r + 60f;
            if (Mathf.Abs(o.x) - span > pvCx / pvFocal * (o.z + span) || Mathf.Abs(o.y) - span > pvCy / pvFocal * (o.z + span))
                return true;  // (off the screen)
            Circle(at, r * 0.9f, new Rgba(0f, 0f, 0f, 0.32f), 8);
            PvGroupAt(deep);
            pvMode = 5; pvModelNow = true;
            SetColor(c);
            PvShotSquare(o, b.Radius, t * 5f + b.Id);
            pvModelNow = false;
            PvFloor();
            return true;
        }

        /// An orb of a boss's ring on the floor, on one square (View.shader, Orb): its ball of radius r, its hot rim, its dark core, a faint glow out to `glow` of it. False: draw it in parts.
        bool PvOrbCard(V2 at, float r, float glow, Rgba body, Rgba rim)
        {
            if (!PvRounds || pvMode != 0)
                return false;
            SetColor(body);
            if (!glCur.Equals(body.ToColor()) || glCur.a < 1f)
                return false;
            Vector3 o = Px(at);
            float far = r * glow, k = glow * (1f + 1f / Mathf.Max(0.5f, far * pvFocal / Mathf.Max(1f, o.z)));
            return o.z >= 2f * far + 20f && PvSquare(o, (Px(new V2(at.X + r, at.Y)) - o) * k, (Px(new V2(at.X, at.Y + r)) - o) * k, k, PvOrbLook + glow, ArPack(rim.R, rim.G, rim.B));
        }
    }
}
