using UnityEngine;

namespace Arena
{
    /// Shots and chest cards as solids in the 3D view (Docs/Views.md, Dec 22), by the relief engine (Relief.cs) while their own look
    /// draws them. Top-down and first person are never touched.
    ///   shots   PvShotAt (from PvStandShot, WorldRenderer.cs): a round shape is a lit ball with its halo and core facing the camera;
    ///           any other shape (an arrow, a blade, a crescent) a solid as thick as it is wide, round the shot's height; trails
    ///           and glows lie flat at that height; a lobbed shot (PvShotUp) really flies up its arc, its shadow on the floor
    ///   cards   PvSlab: a chest card as an upright slab turning on its axis, its face or back drawn on the side you see
    public partial class ArenaApp
    {
        bool rlOrb;           // the shot has a ball
        V2 rlOrbC;            // its middle and radius
        float rlOrbR;
        bool rlDiscOn;        // a round gradient (GradDisc, GlowDisc) of a shot: it faces the camera round rlDiscC
        V2 rlDiscC;

        float pvShotRise;     // a lobbed shot flies this much higher still: it is leaving a gun held up off the floor (GunMuzzle.cs)

        /// A shot (or a thing that hangs in the air like one) of radius r at `at` is drawn next, `lift` off the floor; `alpha`: how faded it is.
        void PvShotAt(V2 at, float r, float alpha = 1f, float lift = PvShotLift)
        {
            if (!Pv3D)
                return;
            r = Mathf.Max(3f, r);
            pvShotRise = 0f;
            PvReliefEnd();
            pvMode = 0;
            Circle(at, r * 0.9f, new Rgba(0f, 0f, 0f, 0.32f * alpha), 8);  // its shadow
            PvReliefBegin(at, r, lift, 1f, 6f);
            rlLong = 40f;  // (a long thin round is still a solid)
            rlShot = true;
            rlOrb = false;
            rlSolidA = RlSolidAlpha * Mathf.Max(0.05f, alpha * glAlpha);
        }

        /// The shot's look draws it `lift` higher up the screen to show it in the air (its shadow is drawn already): it goes up there.
        void PvShotUp(float lift)
        {
            if (!rlOn || !rlShot)
                return;
            RlFlush();
            rlZ0 = rlFlatZ = Mathf.Max(rlR, lift + rlR) + pvShotRise;
            rlShift = new V2(0f, lift);
        }

        /// A round gradient round `c` starts (false: nothing to end).
        bool RlDiscBegin(V2 c)
        {
            if (!rlOn || !rlShot || rlDiscOn)
                return false;
            rlDiscC = c + rlShift;
            rlDiscOn = true;
            return true;
        }

        Vector3 RlOnDisc(V2 p) => RlOnCard(p, rlDiscC);

        /// A corner of a drawing round `c` on the plane that faces the camera there, at the shot's height.
        Vector3 RlOnCard(V2 p, V2 c)
        {
            float x = p.X - c.X, y = c.Y - p.Y;
            return new Vector3(c.X + pvRight.x * x + pvUp.x * y, c.Y + pvRight.y * x + pvUp.y * y, rlZ0 + pvUp.z * y);
        }

        void RlCardVtx(V2 p, V2 c)
        {
            var w = RlOnCard(p, c);
            PvVtx(PvToCam(w.x, w.y, w.z));
        }

        /// One finished shape of a shot (from RlFlush): middle c, long axis ax, half sizes A by B, its area.
        void RlShotShape(int n, V2 c, V2 ax, float A, float B, float area, bool fan, V2 hub, bool solid)
        {
            bool dark = glCur.a < 0.9f && glCur.r + glCur.g + glCur.b < 0.05f;
            if (dark && !rlOrb && rlSolids.Count == 0)  // the drawing's own shadow
            {
                RlLid(n, 0.4f);
                return;
            }
            bool round = fan && B > A * 0.7f;
            if (rlOrb && (c - rlOrbC).Length + A <= rlOrbR * 1.12f && !(round && solid && A > rlOrbR * 0.6f))  // a core, a glint, a crack: on the ball's face
            {
                for (int i = 0; i < n * 3; i++)
                    RlCardVtx(rlTri[i], rlOrbC);
                return;
            }
            if (round && (solid || A < rlR * 4f))
            {
                if (solid)
                    RlOrbShade(n, hub, A);
                else  // a halo
                    for (int i = 0; i < n * 3; i++)
                        RlCardVtx(rlTri[i], hub);
                return;
            }
            if (!solid)
            {
                RlLid(n, rlZ0);
                return;
            }
            float under;
            int level = RlUnder(c, out under);
            if (level >= 0)
            {
                var last = rlSolids[rlSolids.Count - 1];
                if ((c - last.C).Length < last.B * 0.4f + 0.4f && A < last.A * 1.03f && B < last.B * 1.03f)  // the fill of its outline, a stripe along it
                {
                    RlLid(n, under + 0.05f);
                    return;
                }
            }
            float h = Mathf.Clamp(B * (B < 1.5f ? 1.7f : 1f), 0.8f, rlR * 1.3f);
            if (n > 2)
                h = Mathf.Max(0.8f, Mathf.Min(h, area / (A * 6f)));  // (a ring, a crescent, a star: as thick as its band)
            if (level >= 0)
                h = Mathf.Min(h, 1.2f);
            float z0 = level >= 0 ? under + 0.05f : rlZ0 - h * 0.5f;
            RlRaise(n, z0, z0 + h, false, hub, false);
            if (rlSolids.Count < 24)
                rlSolids.Add(new RlSolid { C = c, Ax = ax, A = A, B = B, Base = z0, Top = z0 + h, Bev = 0f, Level = level + 1, Round = n > 4, Ball = false });
        }

        /// A disc as a lit ball: it faces the camera (a ball looks round from anywhere), light at its upper left, dark at its far rim.
        void RlOrbShade(int n, V2 hub, float r)
        {
            Color own = glCur, hot = Color.Lerp(own, new Color(1f, 1f, 1f, own.a), 0.35f);
            V2 lit = hub + new V2(-0.32f, -0.38f) * r;
            for (int i = 0; i < n; i++)
            {
                V2 a = rlTri[i * 3 + 1], b = rlTri[i * 3 + 2];
                Color ca = RlOrbRim(own, a - hub, r), cb = RlOrbRim(own, b - hub, r);
                glCur = hot; RlCardVtx(lit, hub);
                glCur = ca; RlCardVtx(a, hub);
                glCur = cb; RlCardVtx(b, hub);
            }
            glCur = own;
            if (!rlOrb || r > rlOrbR)
            {
                rlOrbC = hub;
                rlOrbR = r;
            }
            rlOrb = true;
        }

        static Color RlOrbRim(Color c, V2 d, float r) => RlShade(c, 0.86f - 0.26f * (d.X * 0.64f + d.Y * 0.77f) / Mathf.Max(0.1f, r));

        // --- Chest cards ---------------------------------------------------------------------------------------------------

        /// What's drawn next round `drawn` lies on an upright plane over the floor point `at`, `lift` up: across is `right`, `z` toward `face`.
        void PvPlate(V2 at, V2 drawn, float r, float lift, V2 right, V2 face, float z)
        {
            if (!Pv3D)
                return;
            PvReliefBegin(at, r, z, 1f, 6f);
            rlUp = true;
            rlPlain = true;
            rlFoot = lift;
            rlRight = right;
            rlFace = face;
            rlShift = at - drawn;
            rlL = new V2(-0.5f, -0.85f);
        }

        /// The same plane, facing the camera (a card's rays and halo behind it).
        void PvPlateFacing(V2 at, V2 drawn, float r, float lift, float z)
        {
            if (!Pv3D)
                return;
            V2 right = new V2(pvRight.x, pvRight.y).Normalized();
            PvPlate(at, drawn, r, lift, right, new V2(-right.Y, right.X), z);
        }

        /// A card turned `turn` radians from facing you: its slab in `rim`; what's drawn next lies on the side toward you. True: its face.
        bool PvSlab(V2 at, V2 drawn, float lift, float turn, float hw, float hh, Rgba rim)
        {
            const float half = 2.6f;
            V2 across = new V2(pvRight.x, pvRight.y).Normalized(), toMe = new V2(-across.Y, across.X);
            V2 right = across * Mathf.Cos(turn) + toMe * Mathf.Sin(turn), face = new V2(-right.Y, right.X);
            bool front = (pvCam.x - at.X) * face.X + (pvCam.y - at.Y) * face.Y >= 0f;
            if (!front) { right = -right; face = -face; }
            PvPlate(at, drawn, hh, lift, right, face, -half);
            rlPlain = false;
            rlTall = half * 2f;
            rlLong = 30f;
            FillRect(drawn.X - hw, drawn.Y - hh, hw * 2f, hh * 2f, rim);
            PvPlate(at, drawn, hh, lift, right, face, half + 0.1f);
            return front;
        }
    }
}
