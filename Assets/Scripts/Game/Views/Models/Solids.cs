using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Real 3D models (Docs/Views.md): solids built in code (M3Box, M3Beam, M3Cyl, M3Tube: shaded boxes, beams and cylinders in a
    /// body's frame, from EngFrame's mO/mDir/mSide/mU), drawn far to near (M3Flush). One model, two cameras:
    ///   Top-down   an oblique view of the flat camera (M3P lifts a point up the screen by its height times M3Tilt), faces
    ///              turned to the screen kept, shaded by a light from the upper left
    ///   projected  (3D and first person, Projection/Projection.cs) the same solids at their real height (M3W), faces turned
    ///              to the camera kept, sorted by their distance from it and sent straight into the projection
    ///              (PvModelBegin / PvModelTri / PvModelEnd) instead of standing in the body's card
    /// Models so far: the Engineer with the rivet gun (Engineer3D.cs), the Soldier and its guns (Soldier3D.cs), every other class as a
    /// figure (ClassFigure.cs), props and pickups (PropModels.cs).
    public partial class ArenaApp
    {
        const float M3Tilt = 0.55f;  // Top-down: screen lift per unit of height

        struct M3Face { public int P0, N, C0; public Rgba Col; public bool Smooth; }  // Smooth: a colour a corner, from m3Vc[C0] (Sculpt.cs)
        struct M3Solid { public float Depth; public int Order, F0, FN; }
        readonly List<V2> m3Pts = new List<V2>(512);
        readonly List<M3Face> m3Faces = new List<M3Face>(192);
        readonly List<M3Solid> m3Solids = new List<M3Solid>(64);
        V2 m3Up, m3Down, m3Right;   // screen up, down and right as arena directions (the camera's turn)
        Vector3 m3L;                // the light: ground part in arena axes (x, y down), z up
        Vector3 pvLight;            // the camera view's, the same for all its models (GpuModels.cs)
        float m3Bias;               // added to the next solids' depth (a decal on a bigger solid)
        bool m3Pv;                  // this model goes through the projection (a camera view): its points in m3W, not m3Pts
        readonly List<Vector3> m3W = new List<Vector3>(512);  // (arena x, y; z up)

        void M3Begin()
        {
            m3Pts.Clear(); m3W.Clear(); m3Faces.Clear(); m3Solids.Clear(); m3Bias = 0f;
            gmOn = m3Leans = false;
            m3Pv = pvProject;
            if (m3Pv)  // (the light keeps to the camera: from its upper left, in front)
            {
                V2 toCam = new V2(-pvFwd.x, -pvFwd.y);
                toCam = toCam.Length > 1e-4f ? toCam / toCam.Length : new V2(0f, 1f);
                m3Down = toCam; m3Up = -toCam; m3Right = new V2(pvRight.x, pvRight.y);
            }
            else
            {
                m3Up = UnrotateView(new V2(0f, -1f)); m3Down = -m3Up; m3Right = UnrotateView(new V2(1f, 0f));
            }
            V2 lg = m3Right * -0.5f + m3Down * 0.35f;
            m3L = new Vector3(lg.X, lg.Y, 0.8f).normalized;
            if (m3Pv)
                pvLight = m3L;
        }

        /// A body point (x along the aim, y right, z up) on the screen, as an arena point.
        V2 M3P(Vector3 b) => mO + (mDir * b.x + mSide * b.y) * mU + m3Up * (b.z * mU * M3Tilt);

        /// A body point at its real place: arena x, y and its height (z up), for the camera views.
        Vector3 M3W(Vector3 b)
        {
            V2 g = (mDir * b.x + mSide * b.y) * mU;
            if (m3Leans)
            {
                Vector3 d = M3Leaned(new Vector3(g.X, g.Y, b.z * mU));
                return new Vector3(mO.X + d.x + m3LO.x, mO.Y + d.y + m3LO.y, d.z + m3LO.z + m3Rise);
            }
            return new Vector3(mO.X + g.X, mO.Y + g.Y, b.z * mU + m3Rise);
        }
        float m3Rise;  // how high the whole model is lifted, in the arena's units (a minion in the air)

        // The whole figure leaned, squashed or turned over about its feet (Bodies.cs): where the arena's x, its y and up go. Set after MsBegin, which clears it.
        bool m3Leans;
        Vector3 m3LX, m3LY, m3LZ, m3LO;  // (m3LO: where its feet go, for one turned about another place: DodgeLook.cs)

        void M3Lean(Vector3 x, Vector3 y, Vector3 z, Vector3 feet = default(Vector3))
        {
            m3Leans = true;
            m3LX = x; m3LY = y; m3LZ = z; m3LO = feet;
        }

        Vector3 M3Leaned(Vector3 d) => m3LX * d.x + m3LY * d.y + m3LZ * d.z;

        /// Where a leaned place was.
        Vector3 M3Unleaned(Vector3 d)
        {
            Vector3 yz = Vector3.Cross(m3LY, m3LZ), zx = Vector3.Cross(m3LZ, m3LX), xy = Vector3.Cross(m3LX, m3LY);
            float k = 1f / Vector3.Dot(m3LX, yz);
            return new Vector3(Vector3.Dot(yz, d) * k, Vector3.Dot(zx, d) * k, Vector3.Dot(xy, d) * k);
        }

        /// Toward the camera: how near a body point is (bigger is nearer).
        float M3Depth(Vector3 b)
        {
            if (m3Pv)
            {
                var w = M3W(b);
                return -PvToCam(w.x, w.y, w.z).z;
            }
            V2 g = (mDir * b.x + mSide * b.y) * mU;
            return (g.X * m3Down.X + g.Y * m3Down.Y) * M3Tilt + b.z * mU;
        }

        /// A body direction in arena axes (x, y down, z up).
        Vector3 M3N(Vector3 n)
        {
            V2 g = mDir * n.x + mSide * n.y;
            var d = new Vector3(g.X, g.Y, n.z);
            return m3Leans ? M3Leaned(d) : d;
        }

        /// One four-cornered face if it is turned to the camera: a, b, c, d around it in order, `n` its outward normal (body axes).
        void M3Face4(Vector3 n, Rgba col, bool lit, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            if (!M3FaceOpen(n, ref col, lit, a, 4))
                return;
            M3Corner(a); M3Corner(b); M3Corner(c); M3Corner(d);
        }

        /// A triangle face if it is turned to the camera.
        void M3Face4(Vector3 n, Rgba col, bool lit, Vector3 a, Vector3 b, Vector3 c)
        {
            if (!M3FaceOpen(n, ref col, lit, a, 3))
                return;
            M3Corner(a); M3Corner(b); M3Corner(c);
        }

        /// A face of any number of corners (the first `count` of `pts`; all by default) if it is turned to the camera.
        void M3Face4(Vector3 n, Rgba col, bool lit, Vector3[] pts, int count = -1)
        {
            if (count < 0)
                count = pts.Length;
            if (!M3FaceOpen(n, ref col, lit, pts[0], count))
                return;
            for (int i = 0; i < count; i++)
                M3Corner(pts[i]);
        }

        /// A face's start: false when it is turned away (nothing kept); else it is lit and its `count` corners follow (M3Corner).
        bool M3FaceOpen(Vector3 n, ref Rgba col, bool lit, Vector3 first, int count)
        {
            Vector3 w = M3N(n);
            if (m3Pv)
            {
                Vector3 at = M3W(first);
                if (w.x * (pvCam.x - at.x) + w.y * (pvCam.y - at.y) + w.z * (pvCam.z - at.z) <= 0f)
                    return false;
            }
            else if (w.x * m3Down.X * M3Tilt + w.y * m3Down.Y * M3Tilt + w.z <= 0.001f)
                return false;
            if (lit)
            {
                float d = Vector3.Dot(w.normalized, m3L);
                float s = Mathf.Clamp(0.52f + 0.62f * d, 0.42f, 1.04f);
                col = new Rgba(Mathf.Min(1f, col.R * s), Mathf.Min(1f, col.G * s), Mathf.Min(1f, col.B * s), col.A);
            }
            m3Faces.Add(new M3Face { P0 = m3Pv ? m3W.Count : m3Pts.Count, N = count, Col = col });
            return true;
        }

        void M3Corner(Vector3 p)
        {
            if (m3Pv)
                m3W.Add(M3W(p));
            else
                m3Pts.Add(M3P(p));
        }

        // M3Cyl's and M3Tube's rings (grown as needed: no garbage a frame)
        Vector3[] m3RingA = new Vector3[32], m3RingB = new Vector3[32];

        void M3Rings(int n)
        {
            if (m3RingA.Length < n)
            {
                m3RingA = new Vector3[n];
                m3RingB = new Vector3[n];
            }
        }

        void M3Open(out int f0)
        {
            f0 = m3Faces.Count;
            if (gmOn)
                GmOpen();
        }

        void M3Close(int f0, Vector3 centre)
        {
            if (gmOn)
            {
                GmClose(centre);
                return;
            }
            if (m3Faces.Count > f0)
                m3Solids.Add(new M3Solid { Depth = M3Depth(centre) + m3Bias * mU, Order = m3Solids.Count, F0 = f0, FN = m3Faces.Count - f0 });
        }

        /// A box on its own axes (unit, body frame) with half sizes h.
        void M3OBox(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 h, Rgba col, bool lit = true)
        {
            if (msCast)
            {
                msPlain = !lit;
                MsBox(c, ax, ay, az, h, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.4f, col);
                msPlain = false;
                return;
            }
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
            if (msCast)
            {
                MsO(x, z0, r0, r0); MsO(x, z0 + hgt, r1, r1);
                Vector3 keep = msFo;
                msFo += msFy * y;
                MsLathe(col, n, 0, 0f, 0f, 0f, lit);
                msFo = keep;
                return;
            }
            M3Open(out int f0);
            M3Rings(n);
            var bot = m3RingA; var top = m3RingB;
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
            M3Face4(Vector3.forward, col, lit, top, n);
            M3Face4(Vector3.back, col, lit, bot, n);
            M3Close(f0, new Vector3(x, y, z0 + hgt * 0.5f));
        }

        /// A tube or cone lying along a to b (a barrel, a drum): radii at a and b, `n` sides, turned by `phase` round its axis.
        void M3Tube(Vector3 a, Vector3 b, float r0, float r1, int n, Rgba col, bool lit = true, float phase = 0f)
        {
            Vector3 ax = b - a;
            float len = ax.magnitude;
            if (len < 1e-4f) return;
            ax /= len;
            Vector3 u = Vector3.Cross(ax, Vector3.forward);
            if (u.sqrMagnitude < 1e-4f) u = Vector3.Cross(ax, Vector3.right);
            u.Normalize();
            Vector3 v = Vector3.Cross(u, ax);
            if (msCast)
            {
                MsTube(a, b, ax, u, v, r0, r1, n, col, lit);
                return;
            }
            M3Open(out int f0);
            M3Rings(n);
            var e0 = m3RingA; var e1 = m3RingB;
            for (int i = 0; i < n; i++)
            {
                float ang = phase + MathX.Tau * i / n;
                Vector3 d = u * Mathf.Cos(ang) + v * Mathf.Sin(ang);
                e0[i] = a + d * r0; e1[i] = b + d * r1;
            }
            float slope = (r0 - r1) / len;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float am = phase + MathX.Tau * (i + 0.5f) / n;
                M3Face4(u * Mathf.Cos(am) + v * Mathf.Sin(am) + ax * slope, col, lit, e0[i], e0[j], e1[j], e1[i]);
            }
            M3Face4(ax, col, lit, e1, n);
            M3Face4(-ax, col, lit, e0, n);
            M3Close(f0, (a + b) * 0.5f);
        }

        /// What's drawn next is an upright sprite (a model's glow, facing the camera) at a body point, where it really is.
        void PvSpriteAtBody(Vector3 b)
        {
            Vector3 w = M3W(b);
            pvMode = 4;
            pvAnchor = new V2(w.x, w.y);
            pvLift = w.z;
            pvReach2 = 200f * 200f;
        }

        /// Draws the solids far to near.
        void M3Flush()
        {
            m3Solids.Sort((a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Order.CompareTo(b.Order));
            foreach (var s in m3Solids)
                for (int f = s.F0; f < s.F0 + s.FN; f++)
                {
                    var face = m3Faces[f];
                    if (face.Smooth)
                    {
                        for (int i = 1; i + 1 < face.N; i++)
                        {
                            Vector3 p = m3W[face.P0], q = m3W[face.P0 + i], w = m3W[face.P0 + i + 1];
                            glCur = m3Vc[face.C0]; PvVtx(PvToCam(p.x, p.y, p.z));
                            glCur = m3Vc[face.C0 + i]; PvVtx(PvToCam(q.x, q.y, q.z));
                            glCur = m3Vc[face.C0 + i + 1]; PvVtx(PvToCam(w.x, w.y, w.z));
                        }
                        continue;
                    }
                    SetColor(Mc(face.Col));
                    if (m3Pv)
                    {
                        for (int i = 1; i + 1 < face.N; i++)
                            PvModelTri(m3W[face.P0], m3W[face.P0 + i], m3W[face.P0 + i + 1]);
                        continue;
                    }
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
            if (id < 0 || !walks.TryGetValue(id, out var s) || !game.Players.TryGetValue(id, out var p))
                return;
            var w = s.Motion;
            amt = Mathf.Clamp01(w.Pace * HeroUnit(p) / FeelWalkRef);
            swing = w.Swing;
            msCycle = w.Cycle; msRound = w.Round;
            V2 dir = V2.FromAngle(w.Heading);
            mv = new V2(dir.X * mDir.X + dir.Y * mDir.Y, dir.X * mSide.X + dir.Y * mSide.Y);
        }

    }
}
