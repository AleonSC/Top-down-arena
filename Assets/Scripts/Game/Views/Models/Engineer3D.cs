using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The 3D Engineer (prototype, Nov 29): the Hi-vis Engineer holding the rivet gun as a real 3D figure built from code: shaded
    /// boxes, beams and cylinders in the player's frame, seen by the arena's top-down camera tilted a little (M3Tilt), so the
    /// figure stands up off the floor and shows its front and sides. Drawn in the same GL pass as everything else (no meshes, no
    /// Unity camera), so zoom, camera turns, the movement squash, hit flash, i-frame alpha and Tools/Preview all still work.
    ///   frame    body coordinates in Tank units: x along the aim, y to the right, z up (BodyR = 18); M3P puts a point on the
    ///            floor (MW's frame) and lifts it up the screen by its height times M3Tilt (an oblique view: the floor keeps its shape)
    ///   solids   each box, beam or cylinder keeps only the faces turned to the camera, shaded by their normal (light from the
    ///            upper left, in front); solids are drawn far to near by their centre (painter's order: they are convex)
    ///   legs     walk with the movement (MoveFeel's step phase), along the move direction whatever the aim
    ///   when     Model3D (PlayerPrefs `model_3d`, on by default; the dev dock's View panel switches it) and the Rivet Gun (Core/RivetGun.cs, the DPS's 4th weapon) or any non-robot weapon is held;
    ///            the robot tools (EngineerBotLook.cs) keep the flat model for now
    /// Preview: `shot.sh x englook` with ENGSHEET=2 (flat vs 3D at three aims), or ENGINEER=real in the arena.
    public partial class ArenaApp
    {
        const float M3Tilt = 0.55f;  // screen lift per unit of height
        const float M3Scale = 1.4f;  // the 3D figure drawn this much bigger than the body circle (the hit circle stays BodyR)

        static bool model3DLoaded, model3D = true;
        /// The 3D Engineer is on (dev dock → View). Tools/Preview sets it through the field.
        internal static bool Model3D
        {
            get
            {
                if (!model3DLoaded)
                {
                    model3DLoaded = true;
                    model3D = PlayerPrefs.GetInt("model_3d", 1) != 0;
                }
                return model3D;
            }
            set
            {
                model3DLoaded = true;
                model3D = value;
                PlayerPrefs.SetInt("model_3d", value ? 1 : 0);
            }
        }

        struct M3Face { public int P0, N; public Rgba Col; }
        struct M3Solid { public float Depth; public int Order, F0, FN; }
        readonly List<V2> m3Pts = new List<V2>(512);
        readonly List<M3Face> m3Faces = new List<M3Face>(192);
        readonly List<M3Solid> m3Solids = new List<M3Solid>(64);
        V2 m3Up, m3Down, m3Right;   // screen up, down and right as arena directions (the camera's turn)
        Vector3 m3L;                // the light: ground part in arena axes (x, y down), z up
        float m3Bias;               // added to the next solids' depth (a decal on a bigger solid)

        void M3Begin()
        {
            m3Pts.Clear(); m3Faces.Clear(); m3Solids.Clear(); m3Bias = 0f;
            m3Up = UnrotateView(new V2(0f, -1f)); m3Down = -m3Up; m3Right = UnrotateView(new V2(1f, 0f));
            V2 lg = m3Right * -0.5f + m3Down * 0.35f;
            m3L = new Vector3(lg.X, lg.Y, 0.8f).normalized;
        }

        /// A body point (x along the aim, y right, z up) on the screen, as an arena point.
        V2 M3P(Vector3 b) => mO + (mDir * b.x + mSide * b.y) * mU + m3Up * (b.z * mU * M3Tilt);

        /// Toward the camera: how near a body point is (bigger is nearer).
        float M3Depth(Vector3 b)
        {
            V2 g = (mDir * b.x + mSide * b.y) * mU;
            return (g.X * m3Down.X + g.Y * m3Down.Y) * M3Tilt + b.z * mU;
        }

        /// A body direction in arena axes (x, y down, z up).
        Vector3 M3N(Vector3 n)
        {
            V2 g = mDir * n.x + mSide * n.y;
            return new Vector3(g.X, g.Y, n.z);
        }

        /// One face if it is turned to the camera: `pts` around it in order, `n` its outward normal (body axes).
        void M3Face4(Vector3 n, Rgba col, bool lit, params Vector3[] pts)
        {
            Vector3 w = M3N(n);
            if (w.x * m3Down.X * M3Tilt + w.y * m3Down.Y * M3Tilt + w.z <= 0.001f)
                return;
            if (lit)
            {
                float d = Vector3.Dot(w.normalized, m3L);
                float s = Mathf.Clamp(0.52f + 0.62f * d, 0.42f, 1.04f);
                col = new Rgba(Mathf.Min(1f, col.R * s), Mathf.Min(1f, col.G * s), Mathf.Min(1f, col.B * s), col.A);
            }
            m3Faces.Add(new M3Face { P0 = m3Pts.Count, N = pts.Length, Col = col });
            foreach (var p in pts)
                m3Pts.Add(M3P(p));
        }

        void M3Open(out int f0) => f0 = m3Faces.Count;

        void M3Close(int f0, Vector3 centre)
        {
            if (m3Faces.Count > f0)
                m3Solids.Add(new M3Solid { Depth = M3Depth(centre) + m3Bias * mU, Order = m3Solids.Count, F0 = f0, FN = m3Faces.Count - f0 });
        }

        /// A box on its own axes (unit, body frame) with half sizes h.
        void M3OBox(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 h, Rgba col, bool lit = true)
        {
            M3Open(out int f0);
            Vector3 X = ax * h.x, Y = ay * h.y, Z = az * h.z;
            for (int s = -1; s <= 1; s += 2)
            {
                M3Face4(ax * s, col, lit, c + X * s - Y - Z, c + X * s + Y - Z, c + X * s + Y + Z, c + X * s - Y + Z);
                M3Face4(ay * s, col, lit, c + Y * s - X - Z, c + Y * s + X - Z, c + Y * s + X + Z, c + Y * s - X + Z);
                M3Face4(az * s, col, lit, c + Z * s - X - Y, c + Z * s + X - Y, c + Z * s + X + Y, c + Z * s - X + Y);
            }
            M3Close(f0, c);
        }

        /// A box on the body's axes: centre and half sizes.
        void M3Box(float x, float y, float z, float hx, float hy, float hz, Rgba col, bool lit = true) =>
            M3OBox(new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, new Vector3(hx, hy, hz), col, lit);

        /// A square beam from a to b (an arm), half thickness h.
        void M3Beam(Vector3 a, Vector3 b, float h, Rgba col)
        {
            Vector3 ax = b - a;
            float len = ax.magnitude;
            if (len < 1e-4f) return;
            ax /= len;
            Vector3 ay = Vector3.Cross(Vector3.forward, ax);
            if (ay.sqrMagnitude < 1e-4f) ay = Vector3.up;
            ay.Normalize();
            Vector3 az = Vector3.Cross(ax, ay);
            M3OBox((a + b) * 0.5f, ax, ay, az, new Vector3(len * 0.5f + h * 0.6f, h, h), col);
        }

        /// A standing cylinder or cone (axis z): its base centre, radii at the bottom and top, height, sides.
        void M3Cyl(float x, float y, float z0, float r0, float r1, float hgt, int n, Rgba col, bool lit = true)
        {
            M3Open(out int f0);
            var bot = new Vector3[n]; var top = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = MathX.Tau * i / n, c = Mathf.Cos(a), s = Mathf.Sin(a);
                bot[i] = new Vector3(x + c * r0, y + s * r0, z0);
                top[i] = new Vector3(x + c * r1, y + s * r1, z0 + hgt);
            }
            float slope = (r0 - r1) / Mathf.Max(0.01f, hgt);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float am = MathX.Tau * (i + 0.5f) / n;
                M3Face4(new Vector3(Mathf.Cos(am), Mathf.Sin(am), slope), col, lit, bot[i], bot[j], top[j], top[i]);
            }
            M3Face4(Vector3.forward, col, lit, top);
            M3Face4(Vector3.back, col, lit, bot);
            M3Close(f0, new Vector3(x, y, z0 + hgt * 0.5f));
        }

        /// Draws the solids far to near.
        void M3Flush()
        {
            m3Solids.Sort((a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Order.CompareTo(b.Order));
            foreach (var s in m3Solids)
                for (int f = s.F0; f < s.F0 + s.FN; f++)
                {
                    var face = m3Faces[f];
                    SetColor(Mc(face.Col));
                    V2 a = m3Pts[face.P0];
                    for (int i = 1; i + 1 < face.N; i++)
                        Tri(a, m3Pts[face.P0 + i], m3Pts[face.P0 + i + 1]);
                }
            m3Solids.Clear();
        }

        /// The walk: the legs' swing (-1..1) and how strongly (0..1), and the move direction in the body frame.
        void M3Walk(int id, out float swing, out float amt, out V2 mv)
        {
            swing = 0f; amt = 0f; mv = new V2(1f, 0f);
            FeelState s;
            if (id < 0 || !feel.TryGetValue(id, out s) || s.Speed < 8f)
                return;
            amt = Mathf.Clamp01(s.Speed / FeelWalkRef);
            swing = Mathf.Sin((s.StepPhase + (s.Foot > 0 ? 1f : 0f)) * Mathf.PI);
            mv = new V2(s.Dir.X * mDir.X + s.Dir.Y * mDir.Y, s.Dir.X * mSide.X + s.Dir.Y * mSide.Y);
        }

        /// The Hi-vis Engineer with the rivet gun, in 3D. `fire` 0-1 is the gun's kick; `id` the player (for the walk; -1 stands).
        internal void DrawEngineer3D(V2 at, float aim, float bodyR, float t, float fire = 0f, float alpha = 1f, float white = 0f, int role = 2, int id = -1)
        {
            var P = EngPals[0];
            var K = P.K;
            Rgba RC = Defs.Get((Role)role).Color;
            EngFrame(at, aim, bodyR, t, alpha, white);
            mU *= M3Scale;
            float ry = ModelBuild[role][1], hx = ModelBuild[role][3];
            M3Begin();

            // the shadow, cast a little right of the feet, and the headlamp's beam on the floor
            SetColor(Mc(new Rgba(0f, 0f, 0f, 0.3f)));
            V2 sc = mO + m3Right * (2.5f * mU), prev = V2.Zero;
            for (int i = 0; i <= 16; i++)
            {
                float a = MathX.Tau * i / 16f;
                V2 p = sc + (mDir * (Mathf.Cos(a) * 11f) + mSide * (Mathf.Sin(a) * (ry + 1.5f))) * mU;
                if (i > 0) Tri(sc, prev, p);
                prev = p;
            }
            MPoly(new Rgba(1f, 0.95f, 0.7f, 0.08f), hx + 8f, 0f, hx + 34f, -9f, hx + 34f, 9f);

            // legs and boots, swinging along the move
            M3Walk(id, out float swing, out float amt, out V2 mv);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 4.5f * amt;
                float ox = mv.X * k, oy = mv.Y * k, lift = Mathf.Max(0f, swing * s) * 2f * amt;
                M3Box(ox * 0.5f, s * 4.4f + oy * 0.5f, 7.5f, 3f, 2.8f, 4.5f, K.Dark);
                M3Box(ox + 1f, s * 4.4f + oy, 1.8f + lift, 4.2f, 3.1f, 1.8f, Hx(0x3a2a1c));
            }

            // the hips and the coveralls
            M3Box(-0.5f, 0f, 12.5f, 5f, 8f, 2.2f, K.Dark);
            M3Box(-0.5f, 0f, 20f, 5.5f, ry - 2.5f, 6f, K.Base);

            // the safety vest: orange panels front, sides and back, silver tape across them
            m3Bias = 0.3f;
            Rgba tape = Hx(0xdfe6ee);
            for (int s = -1; s <= 1; s += 2)
            {
                M3Box(5.3f, s * 6f, 20.5f, 0.5f, 2.6f, 5.6f, P.Accent);
                M3Box(-1.5f, s * (ry - 2.2f), 20.5f, 3.2f, 0.5f, 5.6f, P.Accent);
            }
            M3Box(-6.3f, 0f, 20.5f, 0.5f, ry - 4f, 5.6f, P.Accent);
            m3Bias = 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                M3Box(5.7f, s * 6f, 18f, 0.3f, 2.6f, 0.8f, tape);
                M3Box(-1.5f, s * (ry - 1.8f), 18f, 3.2f, 0.3f, 0.8f, tape);
            }
            M3Box(-6.7f, 0f, 18f, 0.3f, ry - 4f, 0.8f, tape);
            m3Bias = 0f;

            // the tool pack on the back, the spool of cyan cable on top, reflectors in its corners
            M3Box(-9.2f, 0f, 20f, 2.6f, 6.5f, 5.5f, K.Dark);
            M3Box(-11.9f, -5f, 16f, 0.3f, 1.2f, 1f, P.Accent); M3Box(-11.9f, 5f, 16f, 0.3f, 1.2f, 1f, P.Accent);
            M3Cyl(-9.2f, 0f, 25.5f, 4.4f, 4.4f, 2.2f, 12, K.Dark);
            M3Cyl(-9.2f, 0f, 25.6f, 3.3f, 3.3f, 2.3f, 12, EngCyan, false);
            M3Cyl(-9.2f, 0f, 25.7f, 1.4f, 1.4f, 2.5f, 8, EngSteel);

            // the role's shoulder pads
            for (int s = -1; s <= 1; s += 2)
                M3Box(-0.5f, s * (ry - 3f), 26.6f, 4.4f, 3.2f, 1.1f, RC);

            // the arms on the rivet gun (grip and foregrip), the gun itself
            float kick = fire * 3f;
            var rh = new Vector3(12f - kick, 5f, 18.5f);
            var lh = new Vector3(20f - kick, 2.5f, 19.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                var sh = new Vector3(-0.5f, s * (ry - 2f), 24.5f);
                var hand = s > 0 ? rh : lh;
                var elbow = Vector3.Lerp(sh, hand, 0.5f) + new Vector3(-1f, s * 2.5f, -4f);
                M3Beam(sh, elbow, 2.5f, K.Sleeve);
                M3Beam(elbow, hand, 2.2f, K.Base);
            }
            var g = rh;  // the gun's grip
            Rgba gunDark = Hx(0x1c2129), gunBody = Hx(0x5d6878);
            M3Box(g.x - 0.3f, g.y, g.z - 2.8f, 1.6f, 1.4f, 2.8f, gunDark);              // the pistol grip
            M3Box(g.x + 4f, g.y, g.z + 2f, 8.5f, 2.6f, 2.6f, gunBody);                   // the body
            M3Box(g.x + 5.5f, g.y, g.z + 5.6f, 4.5f, 2f, 1f, gunDark);                    // the rivet hopper
            m3Bias = 0.4f;
            for (int i = 0; i < 4; i++) M3Box(g.x + 2.4f + i * 2.1f, g.y, g.z + 6.9f, 0.7f, 0.7f, 0.4f, EngSteel);
            for (int s = -1; s <= 1; s += 2)
            {
                M3Box(g.x + 3f, g.y + s * 2.75f, g.z + 2f, 0.4f, 0.2f, 2.2f, EngCyan, false);
                M3Box(g.x + 6f, g.y + s * 2.75f, g.z + 2f, 0.4f, 0.2f, 2.2f, EngCyan, false);
            }
            m3Bias = 0f;
            M3Box(g.x + 15f, g.y, g.z + 2f, 2.6f, 2.2f, 2.2f, gunDark);                   // the nose
            var emit = new Vector3(g.x + 17.8f, g.y, g.z + 2f);
            M3Box(emit.x, emit.y, emit.z, 0.3f, 1.5f, 1.5f, EngCyan, false);              // the emitter
            M3Box(rh.x, rh.y, rh.z, 2.4f, 2.4f, 2.4f, K.Glove);                           // the gloves
            M3Box(lh.x, lh.y, lh.z, 2.4f, 2.4f, 2.4f, K.Glove);

            // the head: collar, face, eyes, the hard hat (brim, shell, ridge) and its headlamp
            M3Box(hx - 1f, 0f, 27.4f, 3.6f, 4.4f, 1f, K.Dark);
            M3Box(hx, 0f, 31.6f, 4.2f, 4.2f, 4f, Hx(0xd9a27a));
            m3Bias = 0.3f;
            for (int s = -1; s <= 1; s += 2) M3Box(hx + 4.3f, s * 1.8f, 32.2f, 0.15f, 0.7f, 0.9f, Hx(0x20242a), false);
            m3Bias = 0f;
            M3Cyl(hx + 0.8f, 0f, 34.6f, 6.8f, 6.8f, 0.9f, 16, P.HatDark);
            M3Cyl(hx, 0f, 35.4f, 5.4f, 3.6f, 4f, 16, P.Hat);
            M3Box(hx, 0f, 39.3f, 3.8f, 0.9f, 0.5f, P.HatDark);
            M3Box(hx + 5.2f, 0f, 36.6f, 0.9f, 1.6f, 1.2f, Hx(0x2a2f36));
            m3Bias = 0.3f;
            M3Box(hx + 6.2f, 0f, 36.6f, 0.15f, 1.1f, 0.8f, Hx(0xfff4c2), false);
            m3Bias = 0f;

            M3Flush();

            // over it all: the emitter's glow, and the shot leaving it
            V2 e = M3P(emit), d = M3P(emit + Vector3.right) - e;
            d = d.Length > 1e-4f ? d / d.Length : mDir;
            float glow = 0.6f + 0.4f * Mathf.Sin(t * 5f) + fire;
            Circle(e, 3.4f * mU, Mc(EngCyan.WithAlpha(0.18f * glow)), 12);
            Circle(e, 1.2f * mU, Mc(MWhite), 6);
            if (fire > 0f)
            {
                Circle(e + d * 3f * mU, 4.5f * fire * mU, Mc(MWhite.WithAlpha(0.7f * fire)), 10);
                Line(e + d * 1.5f * mU, e + d * 11f * mU, 2.4f * fire * mU, Mc(EngCyan.WithAlpha(fire)));
            }
        }
    }
}
