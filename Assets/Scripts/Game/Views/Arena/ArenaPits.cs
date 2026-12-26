using UnityEngine;

namespace Arena
{
    /// A pit's walls in a boss's own arena (ArenaKit.cs), drawn by the 3D view's shaft (ThreeD/ThreeDPits.cs): the theme's masonry in panels down from the
    /// lip (`ArTheme.Shaft`), lit as his walls are, under the floor's own cut edge (the slab that lies there, its picture folded over). Deeper it breaks up into
    /// the hologram, block by block (ArPutBlock).
    public partial class ArenaApp
    {
        int arLays;  // how often the arena has been laid (ArLay): a pit's walls are laid anew after it

        abstract partial class ArTheme
        {
            public string[] Shaft;        // a pit's walls, one picked for each place (none: its crust)
            public float ShaftLow = 0f, ShaftHigh = 1f;  // the part of that picture that's masonry (a wall's own top and foot left out)
            public Color ShaftTint = Color.white;
            public virtual string ShaftAt(float x, float y, int row) => Shaft == null ? Crust : ArOneOf(Shaft, x + row * 31f, y - row * 17f, 71);
        }

        void ArLayShaft(PitShaft s)
        {
            s.Laid = arLays;
            foreach (var f in s.Faces)
            {
                bool alongX = Mathf.Abs(f.Face.Y) > 0.5f;
                float at = alongX ? f.P.X : f.P.Y, end = alongX ? f.Q.X : f.Q.Y, way = end > at ? 1f : -1f, lat = alongX ? ArLatX : ArLatY;
                float n = Mathf.Floor((at - lat) * way / ArPanel + 0.02f), u0 = (at - lat) * way / ArPanel - n, u1 = u0 + (end - at) * way / ArPanel;  // (its place in the panel there)
                float mid = lat + (n + 0.5f) * ArPanel * way, line = alongX ? f.P.Y : f.P.X, mx = alongX ? mid : line, my = alongX ? line : mid;
                u0 = Mathf.Clamp01(u0); u1 = Mathf.Clamp01(u1);
                var face = new Vector3(f.Face.X, f.Face.Y, 0f);
                V2 m = (f.P + f.Q) * 0.5f;
                f.Wall = new ArPiece { Mid = new Vector3(m.X, m.Y, -36f), R = 60f, Out = f.Face, P = f.P, Q = f.Q };
                f.Slab = new ArPiece { Mid = new Vector3(m.X, m.Y, 0f), R = 20f, Out = f.Face, P = f.P, Q = f.Q };
                bool crust = arNow.Shaft == null && arNow.Crust != null;
                float c0 = 0f, c1 = 0f, over = ArPanel * arNow.CrustOver;
                if (crust)
                    c0 = ArPart((at - lat) * way, (end - at) * way, over, out c1);
                for (int k = 0; k + 1 < PitRows.Length; k++)
                {
                    float z0 = PitRows[k], z1 = PitRows[k + 1];
                    int row = (int)(z0 / ArPanel);
                    float v0, v1, a0 = u0, a1 = u1;  // (v: up the picture)
                    if (crust)
                    {
                        v0 = ArPart(z0, z1 - z0, over, out v1);
                        (v0, v1) = (1f - v1, 1f - v0);
                        a0 = c0; a1 = c1;
                    }
                    else
                    {
                        v1 = Mathf.Lerp(arNow.ShaftHigh, arNow.ShaftLow, z0 / ArPanel - row);
                        v0 = Mathf.Lerp(arNow.ShaftHigh, arNow.ShaftLow, z1 / ArPanel - row);
                    }
                    f.Wall.Quads.Add(ArOf(arNow.ShaftAt(mx, my, row), new Vector3(f.P.X, f.P.Y, -z1), new Vector3(f.Q.X, f.Q.Y, -z1), new Vector3(f.Q.X, f.Q.Y, -z0), new Vector3(f.P.X, f.P.Y, -z0), face, arNow.ShaftTint, a0, v0, a1, v1));
                }
                // the floor's cut edge: the slab beside it, a strip of its picture folded over
                bool ground = arNow.Ground != null;
                float gover = ArPanel * arNow.GroundOver, g0 = u0, g1 = u1;
                if (ground)
                    g0 = ArPart(at * way, (end - at) * way, gover, out g1);
                string pic = ground ? arNow.Ground : ArOneOf(arNow.Slabs, mx - f.Face.X * 36f, my - f.Face.Y * 36f, 1);
                float s0 = 0.45f, s1 = s0 + PitSlab / (ground ? gover : ArPanel);
                f.Slab.Quads.Add(ArOf(pic, new Vector3(f.P.X, f.P.Y, -PitSlab), new Vector3(f.Q.X, f.Q.Y, -PitSlab), new Vector3(f.Q.X, f.Q.Y, 0f), new Vector3(f.P.X, f.P.Y, 0f), face, new Color(1.9f, 1.9f, 1.9f, 1f), g0, s0, g1, s1));
            }
        }

        /// A stretch of it, whole, `down` as far as it stays so.
        void ArPutShaft(PitFace f, float down)
        {
            if (!f.Wall.Lit)
            {
                ArLightPiece(f.Wall);
                ArLightPiece(f.Slab);
            }
            for (int k = 0; k < f.Wall.Quads.Count && PitRows[k] < down; k++)
                ArPut(PitRows[k + 1] <= down ? f.Wall.Quads[k] : ArBandOf(f.Wall.Quads[k], (PitRows[k + 1] - down) / (PitRows[k + 1] - PitRows[k]), 1f, 0f));
            ArPut(f.Slab.Quads[0]);
        }

        /// Blocks of it: a..b along a stretch `len` long, z0..z1 down (in one of PitRows), slid `off` along the wall.
        void ArPutBlock(PitFace f, float a, float b, float len, float z0, float z1, float off)
        {
            if (!f.Wall.Lit)
                ArLightPiece(f.Wall);
            int k = 0;
            while (k + 2 < PitRows.Length && PitRows[k + 1] <= z0 + 0.1f)
                k++;
            float high = PitRows[k + 1] - PitRows[k];
            var q = ArBandOf(f.Wall.Quads[k], (PitRows[k + 1] - z1) / high, (PitRows[k + 1] - z0) / high, off);
            ArPut(a > 0f || b < len ? ArStretchOf(q, a / len, b / len) : q);
        }

        /// A quad's stretch u0..u1 of the way along it.
        static ArQuad ArStretchOf(in ArQuad q, float u0, float u1)
        {
            var r = q;
            r.A = Vector3.Lerp(q.A, q.B, u0); r.B = Vector3.Lerp(q.A, q.B, u1); r.D = Vector3.Lerp(q.D, q.C, u0); r.C = Vector3.Lerp(q.D, q.C, u1);
            r.La = Color.Lerp(q.La, q.Lb, u0); r.Lb = Color.Lerp(q.La, q.Lb, u1); r.Ld = Color.Lerp(q.Ld, q.Lc, u0); r.Lc = Color.Lerp(q.Ld, q.Lc, u1);
            r.Ga = ArBetween(q.Ga, q.Gb, u0); r.Gb = ArBetween(q.Ga, q.Gb, u1); r.Gd = ArBetween(q.Gd, q.Gc, u0); r.Gc = ArBetween(q.Gd, q.Gc, u1);
            r.U0 = Mathf.Lerp(q.U0, q.U1, u0); r.U1 = Mathf.Lerp(q.U0, q.U1, u1);
            return r;
        }
    }
}
