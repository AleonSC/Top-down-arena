using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only, ELEMMOCK=<1-3>, ShotElem.cs): new looks for the elemental statuses on an enemy in the 3D view, built from the
    /// effects' own solids (EffectSolids.cs).
    ///   1 Living:   the element itself: fire climbing the body, frost, a block of ice, water running off, bolts, a stone crust, a burst of light
    ///   2 Hologram: the element as data: cubes, square rings, circuit traces, a wire cage, a scan running up the body
    ///   3 Sigil:    a ring in the element's colour on the floor that runs out with the status, its emblem circling the body
    /// The game draws them through ArenaApp.elemDraw and elemOver (ElementStatusLook.cs), which ShotElem.cs points here.
    public partial class ArenaApp
    {
        internal static int elemStyle;
        internal static readonly Dictionary<int, int> ElemMockOf = new Dictionary<int, int>();
        struct EmOn { public Enemy E; public V2 Pos; public float R; public int Kind; }
        static readonly List<EmOn> emOn = new List<EmOn>();

        static readonly Rgba[] EmCol = { Hx(0xff6a1a), Hx(0x9fdcff), Hx(0x6fc4ff), Hx(0x2f8fe8), Hx(0xffe04a), Hx(0xe0913c), Hx(0xfff0b0) };
        static readonly Rgba[] EmHot = { Hx(0xffe27a), Hx(0xf2fbff), Hx(0xe6f7ff), Hx(0xa8e6ff), Hx(0xffffff), Hx(0xffc46a), Hx(0xffffff) };
        static readonly float[] EmTint = { 0.38f, 0.42f, 0.7f, 0.42f, 0.22f, 0.45f, 0.35f };

        internal static Rgba ElemMockUnder(ArenaApp a, Enemy e, V2 pos, float r, Rgba col, float t)
        {
            if (!ElemMockOf.TryGetValue(e.Id, out int k))
                return col;
            emOn.Add(new EmOn { E = e, Pos = pos, R = r, Kind = k });
            float w = EmTint[k];
            if (k == 0) w += 0.12f * Mathf.Sin(t * 15f);
            if (k == 4) w += Mathf.Sin(t * 37f) > 0.6f ? 0.35f : 0f;
            return col.Mix(EmCol[k], w);
        }

        internal static void ElemMockOver(ArenaApp a, float t)
        {
            foreach (var o in emOn)
            {
                a.EfBegin(o.Pos);
                if (elemStyle == 1) a.EmLiving(o.Pos, o.R, o.Kind, o.E.Id, t);
                else if (elemStyle == 2) a.EmHolo(o.Pos, o.R, o.Kind, o.E.Id, t);
                else a.EmSigil(o.Pos, o.R, o.Kind, o.E.Id, t);
                a.EfEnd();
            }
            emOn.Clear();
        }

        static float EmRnd(int i) => 0.5f + 0.5f * EfNoise(i * 37 + 11);

        static float EmFrac(float x) => x - Mathf.Floor(x);

        // a soft pool of light on the floor
        void EmPool(V2 p, float r, Rgba c, float a)
        {
            EfDown();
            GlowDisc(p, r * 1.15f, c, a * 1.2f);
            EfUp();
        }

        // ---- 1 Living ----

        void EmLiving(V2 p, float r, int kind, int id, float t)
        {
            float H = r * 1.95f;
            Rgba c = EmCol[kind], hot = EmHot[kind];
            switch (kind)
            {
                case 0:  // fire climbing the body, embers, a scorched floor
                    EfDown(); Circle(p, r * 1.25f, new Rgba(0.05f, 0.02f, 0.01f, 0.6f), 28); EfUp();
                    EmPool(p, r * 2.6f, c, 0.5f + 0.1f * Mathf.Sin(t * 13f));
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i * MathX.Tau / 11f + 0.3f, k = 0.8f + 0.3f * Mathf.Sin(t * 7f + i * 2.1f);
                        V2 at = p + V2.FromAngle(a) * (r * 1.12f);
                        EfFlame(at, 0f, r * 0.85f, H * 1.05f * k, c.WithAlpha(0.8f), Hx(0xc81e08).WithAlpha(0.55f), t, i + id);
                        EfFlame(at, 0f, r * 0.46f, H * 0.6f * k, hot.WithAlpha(0.95f), c.WithAlpha(0.7f), t, i + id + 0.5f);
                    }
                    for (int i = 0; i < 4; i++)  // off its shoulders and head
                    {
                        V2 at = p + new V2((i - 1.5f) * r * 0.55f, r * 0.1f);
                        EfFlame(at, H * (0.6f + (i == 1 || i == 2 ? 0.22f : 0f)), r * 0.7f, H * 0.7f * (0.8f + 0.2f * Mathf.Sin(t * 9f + i)), hot.Mix(c, 0.45f).WithAlpha(0.85f), Hx(0xe03a0a).WithAlpha(0.6f), t, i * 3 + id);
                    }
                    for (int i = 0; i < 12; i++)
                    {
                        float f = EmFrac(t * 0.8f + EmRnd(i)), a = i * 2.4f + f * 1.5f;
                        EfBall(p + V2.FromAngle(a) * (r * (0.5f + 0.5f * f)), H * (0.4f + 1.2f * f), 1.5f * (1f - f) + 0.5f, hot.Mix(c, f).WithAlpha(1f - f * f), 6);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float f = EmFrac(t * 0.45f + i / 3f);
                        EfPuff(p + new V2(5f * Mathf.Sin(t + i * 2f), -2f), H * (1.1f + 0.7f * f), r * (0.35f + 0.5f * f), new Rgba(0.16f, 0.13f, 0.12f, 0.35f * (1f - f)));
                    }
                    break;
                case 1:  // frost on the floor, small crystals at its feet, cold mist, snow
                    EmPool(p, r * 2.1f, c, 0.45f);
                    EmFrost(p, r * 1.9f, id, hot, 0.65f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * MathX.Tau / 6f + id * 0.7f;
                        EfIceSpike(p + V2.FromAngle(a) * (r * 1.1f), r * (0.55f + 0.25f * EfNoise(i * 7 + id)), a, 0.9f, i + id, Hx(0x5fa8d8), hot);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 0.9f + t * 0.35f;
                        EfPuff(p + V2.FromAngle(a) * (r * 1.15f), r * (0.35f + 0.15f * Mathf.Sin(t * 1.3f + i)), r * 0.55f, c.WithAlpha(0.2f));
                    }
                    for (int i = 0; i < 12; i++)
                    {
                        float f = EmFrac(t * 0.4f + EmRnd(i)), a = i * 2.4f + t * 0.6f;
                        EfBall(p + V2.FromAngle(a) * (r * (0.7f + 0.6f * EmFrac(i * 0.37f))), H * 1.35f * (1f - f), 1.25f, hot.WithAlpha(0.95f * Mathf.Sin(f * MathX.Pi)), 6);
                    }
                    break;
                case 2:  // a rough block of ice, long crystals bursting out round it
                    EmPool(p, r * 2.6f, c, 0.5f);
                    EmFrost(p, r * 2.4f, id, hot, 0.8f);
                    EfIceBlock(p, r * 1.05f, id, 1f, 1f, c);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * MathX.Tau / 9f + id * 0.4f, n = EfNoise(i * 11 + id);
                        EfIceSpike(p + V2.FromAngle(a) * (r * 1.45f), r * (Mathf.Sin(a) > 0.2f ? 0.75f : 1.2f) * (1f + 0.35f * n), a, 0.95f, i * 3 + id, Hx(0x3f8fd0), Rgba.White);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float f = EmFrac(t * 0.7f + i * 0.27f);
                        EmStar(p + new V2((i - 1.5f) * r * 0.6f, r * 0.8f), H * (0.35f + 0.2f * i), r * 0.45f * Mathf.Sin(f * MathX.Pi), Rgba.White);
                    }
                    break;
                case 3:  // a puddle with rings spreading, water running off it, splashes at its feet
                    EfDown();
                    Circle(p + new V2(0f, 1f), r * 1.75f, Hx(0x0d3f78, 0.75f), 40);
                    Circle(p, r * 1.62f, Hx(0x1f6fc0, 0.6f), 40);
                    Arc(p, r * 1.62f, 1.6f, hot.WithAlpha(0.65f), 30, 3.5f, 2f);
                    for (int i = 0; i < 3; i++)
                    {
                        float f = EmFrac(t * 0.8f + i / 3f);
                        Arc(p, r * (0.8f + 0.85f * f), 1.5f, hot.WithAlpha(0.8f * (1f - f)), 36);
                    }
                    EfUp();
                    for (int i = 0; i < 12; i++)  // drops running down it, long as they fall
                    {
                        float a = i * MathX.Tau / 12f + 0.2f, f = EmFrac(t * 1.3f + i * 0.47f), z = H * 0.95f * (1f - f * f);
                        V2 at = p + V2.FromAngle(a) * (r * (0.75f + 0.25f * f));
                        EfStick(EfV(at, z + 4f + 9f * f), EfV(at, z), 0.6f, 2.8f, hot.WithAlpha(0.3f), hot.Mix(c, 0.35f).WithAlpha(0.95f));
                        EfBall(at, Mathf.Max(1.2f, z), 1.9f, hot.Mix(c, 0.25f), 8);
                    }
                    for (int i = 0; i < 9; i++)  // splashes
                    {
                        float a = i * MathX.Tau / 9f + 0.5f, f = EmFrac(t * 1.6f + (i % 3) * 0.33f);
                        EfBall(p + V2.FromAngle(a) * (r * (1.1f + 0.5f * f)), EfArcUp(f, 0f, r * 0.55f), 1.7f * (1f - 0.5f * f), hot.WithAlpha(1f - f * 0.7f), 6);
                    }
                    break;
                case 4:  // bolts crawling over it and biting the floor, sparks
                {
                    int hop = Mathf.FloorToInt(t * 11f) * 31 + id;
                    EmPool(p, r * 2.3f, c, 0.38f + 0.2f * Mathf.Abs(EfNoise(hop)));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = 3.14f * EfNoise(hop + i * 17), b = a + 1.6f + 0.6f * EfNoise(hop + i * 5);
                        EfBolt(EfV(p + V2.FromAngle(a) * (r * 0.95f), H * (0.15f + 0.18f * i)), EfV(p + V2.FromAngle(b) * (r * 0.95f), H * (0.35f + 0.15f * i)), 1.5f, r * 0.24f, c.WithAlpha(0.4f), Rgba.White, hop + i, 6);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float a = 3.14f * EfNoise(hop + i * 41 + 3);
                        V2 f = p + V2.FromAngle(a) * (r * 1.95f);
                        EfBolt(EfV(p + V2.FromAngle(a) * (r * 0.6f), H * 0.6f), EfV(f, 1f), 1.6f, r * 0.22f, c.WithAlpha(0.45f), Rgba.White, hop + i * 7, 6);
                        EfPuff(f, 3f, r * 0.3f, c.WithAlpha(0.4f));
                    }
                    for (int i = 0; i < 9; i++)
                    {
                        float f = EmFrac(t * 1.9f + i * 0.37f), a = i * 2.4f;
                        V2 d = V2.FromAngle(a);
                        float z = EfArcUp(f, H * 0.5f, r * 0.5f);
                        EfStick(EfV(p + d * (r * (0.8f + f)), z), EfV(p + d * (r * (0.95f + f)), z - 2.5f), 1.1f, 0.5f, Rgba.White.WithAlpha(1f - f), c.WithAlpha(1f - f));
                    }
                    break;
                }
                case 5:  // stone crusting over it, split by glowing seams; the floor cracked, chips falling
                    EmCracks(p, r * 2f, id, c, hot, t);
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i * 2.4f + id, z = H * (0.14f + 0.075f * i), n = EfNoise(i * 13 + id), rr = r * (0.88f - 0.25f * i / 11f);
                        V2 d = V2.FromAngle(a), at = p + d * rr;
                        var tip = EfV(at + d * (r * 0.38f), z + r * (0.28f + 0.1f * n));
                        EfCrystal(EfV(at - d * (r * 0.1f), z - r * 0.18f), tip, r * (0.27f + 0.06f * n), Hx(0x4a3a2c), Hx(0x9a7f62), 0.5f, 0.9f, 0.5f, 5);
                        if (i % 2 == 0)
                            EfStick(EfV(at + d * (r * 0.2f), z - r * 0.2f), tip, 1.4f, 0.8f, hot.WithAlpha(0.75f + 0.25f * Mathf.Sin(t * 4f + i)), c);
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float f = EmFrac(t * 0.9f + EmRnd(i)), a = i * 2.1f + 1f;
                        EfShard(EfV(p + V2.FromAngle(a) * (r * (0.9f + 0.6f * f)), EfArcUp(f, H * 0.6f, r * 0.3f) + 1f), r * 0.17f, t * 4f + i, Hx(0xa88c6c), 0.7f);
                    }
                    for (int i = 0; i < 5; i++)
                        EfPuff(p + V2.FromAngle(i * 1.26f + t * 0.2f) * (r * 1.2f), r * 0.25f, r * 0.45f, Hx(0x8a7258, 0.22f));
                    break;
                default:  // blinding light in its face: a turning burst, a halo, motes
                    EmPool(p, r * 2.5f, c, 0.5f);
                    EfPillar(p, r * 2.4f, H * 1.9f, c.WithAlpha(0.28f));
                    EfPuff(p, H * 0.95f, r * 1.1f, c.WithAlpha(0.55f));
                    EmBurst(p + new V2(0f, r * 0.7f), H * 0.85f, r * 1.9f, t * 0.8f, c, Rgba.White, 0.9f + 0.1f * Mathf.Sin(t * 11f));
                                        for (int i = 0; i < 6; i++)
                    {
                        float a = t * 1.6f + i * MathX.Tau / 6f, f = EmFrac(t * 1.4f + i * 0.31f);
                        EmStar(p + V2.FromAngle(a) * (r * 1.35f), H * (0.45f + 0.25f * Mathf.Sin(i * 2f + t)), r * 0.42f * Mathf.Sin(f * MathX.Pi), hot);
                    }
                    break;
            }
        }

        // frost growing over the floor: branching feathers
        void EmFrost(V2 p, float R, int id, Rgba c, float a)
        {
            EfDown();
            for (int i = 0; i < 10; i++)
            {
                float an = i * MathX.Tau / 10f + id * 0.31f, len = R * (0.8f + 0.2f * EfNoise(i * 3 + id));
                V2 d = V2.FromAngle(an);
                Line(p + d * (R * 0.3f), p + d * len, 1.3f, c.WithAlpha(a));
                for (int k = 0; k < 3; k++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        V2 at = p + d * (len * (0.5f + 0.17f * k));
                        Line(at, at + V2.FromAngle(an + s * 0.9f) * (len * (0.24f - 0.05f * k)), 0.9f, c.WithAlpha(a * 0.8f));
                    }
            }
            EfUp();
        }

        void EmCracks(V2 p, float R, int id, Rgba c, Rgba hot, float t)
        {
            EmPool(p, R * 0.95f, c, 0.3f);
            EfDown();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 7; i++)
                {
                    float a = i * MathX.Tau / 7f + 0.35f * EfNoise(i * 5 + id);
                    V2 q = p + V2.FromAngle(a) * (R * 0.35f);
                    for (int k = 1; k <= 3; k++)
                    {
                        V2 n = p + V2.FromAngle(a + 0.22f * EfNoise(i * 19 + k * 7 + id)) * (R * (0.35f + 0.22f * k));
                        float w = 4.4f - k;
                        Line(q, n, pass == 0 ? w + 1.6f : w * 0.45f, pass == 0 ? new Rgba(0.06f, 0.04f, 0.03f, 0.9f) : hot.Mix(c, 0.3f + 0.3f * Mathf.Sin(t * 3f + i)).WithAlpha(0.95f));
                        q = n;
                    }
                }
            EfUp();
        }

        // a four-point star facing you
        void EmStar(V2 at, float z, float s, Rgba c)
        {
            if (s < 0.4f)
                return;
            EfCard(at, z);
            Line(at - new V2(s, 0f), at + new V2(s, 0f), 1.2f, c.WithAlpha(0.8f));
            Line(at - new V2(0f, s * 1.4f), at + new V2(0f, s * 1.4f), 1.2f, c.WithAlpha(0.8f));
            Circle(at, s * 0.24f, Rgba.White, 8);
            EfCardEnd();
        }

        // a burst of rays facing you
        void EmBurst(V2 at, float z, float R, float rot, Rgba c, Rgba core, float k)
        {
            EfCard(at, z);
            for (int i = 0; i < 12; i++)
            {
                float a = rot + i * MathX.Tau / 12f, len = R * k * (i % 2 == 0 ? 1f : 0.62f);
                V2 d = V2.FromAngle(a), s = d.Orthogonal() * (R * 0.055f);
                VTri(at + s, core.WithAlpha(0.85f), at - s, core.WithAlpha(0.85f), at + d * len, c.WithAlpha(0f));
            }
            Circle(at, R * 0.16f, core, 16);
            EfCardEnd();
        }

        // ---- 2 Hologram ----

        void EmCube(V2 at, float z, float s, Rgba c, Rgba rim)
        {
            if (s < 0.4f)
                return;
            V2 x = new V2(s, 0f), y = new V2(0f, s);
            EfBlock(at - x + y, at + x + y, at + x - y, at - x - y, z, z + s * 2f, V2.Zero, V2.Zero, c, rim, true, true);
        }

        void EmSquare(V2 p, float s, float w, Rgba c)  // on the floor
        {
            V2 a = p + new V2(-s, -s), b = p + new V2(s, -s), d = p + new V2(s, s), e = p + new V2(-s, s);
            Line(a, b, w, c); Line(b, d, w, c); Line(d, e, w, c); Line(e, a, w, c);
        }

        void EmBracket(V2 p, float s, Rgba c)  // the corners of the target square, on the floor
        {
            EfDown();
            Quad(p + new V2(-s, -s), p + new V2(s, -s), p + new V2(s, s), p + new V2(-s, s), c.WithAlpha(0.16f));
            for (int i = 0; i < 4; i++)
            {
                V2 k = new V2(i % 2 == 0 ? -1f : 1f, i < 2 ? -1f : 1f), at = p + new V2(k.X * s, k.Y * s);
                Line(at, at - new V2(k.X * s * 0.5f, 0f), 2.4f, c);
                Line(at, at - new V2(0f, k.Y * s * 0.5f), 2.4f, c);
            }
            EfUp();
        }

        void EmScan(V2 p, float r, float H, Rgba c, float t, int id)  // a square scan running up it
        {
            float f = EmFrac(t * 0.6f + id * 0.23f), z = H * 1.15f * f, a = 0.9f * Mathf.Sin(f * MathX.Pi), s = r * 1.15f;
            V2 A = p + new V2(-s, -s), B = p + new V2(s, -s), C = p + new V2(s, s), D = p + new V2(-s, s);
            EfStick(EfV(A, z), EfV(B, z), 1.4f, 1.4f, c.WithAlpha(a), c.WithAlpha(a)); EfStick(EfV(B, z), EfV(C, z), 1.4f, 1.4f, c.WithAlpha(a), c.WithAlpha(a));
            EfStick(EfV(C, z), EfV(D, z), 1.4f, 1.4f, c.WithAlpha(a), c.WithAlpha(a)); EfStick(EfV(D, z), EfV(A, z), 1.4f, 1.4f, c.WithAlpha(a), c.WithAlpha(a));
            EfSheet(D, C, Mathf.Max(0f, z - 9f), z, c.WithAlpha(0f), c.WithAlpha(a * 0.35f));
        }

        void EmHolo(V2 p, float r, int kind, int id, float t)
        {
            float H = r * 1.95f;
            Rgba c = EmCol[kind], hot = EmHot[kind];
            float step = Mathf.Floor(t * 12f) / 12f;  // it moves in steps, like the rest of the hologram
            EmBracket(p, r * 1.45f, c);
            EmScan(p, r, H, hot, t, id);
            switch (kind)
            {
                case 0:  // cubes of fire rising, big and yellow at the foot, small and red above
                    for (int i = 0; i < 42; i++)
                    {
                        float f = EmFrac(step * 0.75f + EmRnd(i)), a = i * 2.4f, rr = r * (1.1f - 0.6f * f);
                        EmCube(p + V2.FromAngle(a) * rr, H * 1.45f * f, r * 0.17f * (1f - f * 0.7f), hot.Mix(c, Mathf.Clamp01(f * 2f)).Mix(Hx(0xb01508), Mathf.Clamp01(f * 2f - 0.9f)).WithAlpha(0.95f), hot.WithAlpha(0.8f * (1f - f)));
                    }
                    break;
                case 1:  // flat flakes of data falling, frost tiles on the floor
                    EmTiles(p, r, id, c, hot, 0.3f, 0.15f, 0.1f);
                    for (int i = 0; i < 16; i++)
                    {
                        float f = EmFrac(step * 0.4f + EmRnd(i)), a = i * 2.4f;
                        V2 at = p + V2.FromAngle(a) * (r * (0.7f + 0.55f * EmFrac(i * 0.37f)));
                        float z = H * 1.4f * (1f - f), s = r * 0.2f, al = Mathf.Sin(f * MathX.Pi);
                        EfCard(at, z);
                        Line(at - new V2(s, 0f), at + new V2(s, 0f), 1.8f, hot.WithAlpha(al)); Line(at - new V2(0f, s), at + new V2(0f, s), 1.8f, hot.WithAlpha(al));
                        EfCardEnd();
                    }
                    break;
                case 2:  // a cage of hard light, ice blocks stacked at its corners
                {
                    float s = r * 1.3f, top = H * 1.2f;
                    var q = new[] { p + new V2(-s, -s), p + new V2(s, -s), p + new V2(s, s), p + new V2(-s, s) };
                    for (int i = 0; i < 4; i++)
                    {
                        V2 A = q[i], B = q[(i + 1) % 4];
                        EfSheet(A, B, 0f, top, c.WithAlpha(0.5f), c.WithAlpha(0.2f));
                        for (int k = 0; k <= 4; k++) EfStick(EfV(A, top * k / 4f), EfV(B, top * k / 4f), k % 4 == 0 ? 2f : 0.8f, k % 4 == 0 ? 2f : 0.8f, hot.WithAlpha(k % 4 == 0 ? 1f : 0.45f), hot.WithAlpha(k % 4 == 0 ? 1f : 0.45f));
                        for (int k = 0; k < 4; k++) { V2 m = A + (B - A) * (k / 4f); EfStick(EfV(m, 0f), EfV(m, top), k == 0 ? 2.2f : 0.8f, k == 0 ? 2.2f : 0.8f, hot.WithAlpha(k == 0 ? 1f : 0.45f), hot.WithAlpha(k == 0 ? 1f : 0.45f)); }
                        EmCube(A, 0f, r * 0.36f, c.Mix(Rgba.White, 0.25f), hot); EmCube(A + new V2(r * 0.15f, 0f), r * 0.72f, r * 0.2f, c.Mix(Rgba.White, 0.5f), hot);
                    }
                    break;
                }
                case 3:  // square ripples, columns of drops falling
                    EfDown();
                    for (int i = 0; i < 3; i++) { float f = EmFrac(step * 0.8f + i / 3f); EmSquare(p, r * (0.6f + 1.4f * f), 2f, hot.WithAlpha(0.9f * (1f - f))); }
                    EfUp();
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * MathX.Tau / 14f, f = EmFrac(step * 1.1f + i * 0.47f);
                        V2 at = p + V2.FromAngle(a) * (r * 1.02f);
                        for (int k = 0; k < 3; k++)
                            EmCube(at, Mathf.Max(0f, H * 1.05f * (1f - f) + k * r * 0.26f), r * (0.13f - 0.03f * k), hot.Mix(c, 0.3f + 0.3f * k).WithAlpha(1f - 0.25f * k), Rgba.White.WithAlpha(k == 0 ? 0.8f : 0f));
                    }
                    break;
                case 4:  // circuit traces: right-angled bolts over the floor and up the body
                {
                    int hop = Mathf.FloorToInt(t * 8f) * 31 + id;
                    EfDown();
                    for (int i = 0; i < 8; i++)
                    {
                        bool on = EfNoise(hop + i * 13) > -0.3f;
                        V2 d = i < 4 ? new V2(i % 2 == 0 ? 1f : -1f, 0f) : new V2(0f, i % 2 == 0 ? 1f : -1f), s = d.Orthogonal() * (i % 4 < 2 ? 1f : -1f);
                        V2 a = p + d * (r * 0.8f) + s * (r * 0.35f), b = a + d * (r * 0.5f), e = b + s * (r * 0.45f), g = e + d * (r * 0.75f);
                        Rgba k = on ? hot : c.WithAlpha(0.4f);
                        Line(a, b, 2f, k); Line(b, e, 2f, k); Line(e, g, 2f, k);
                        Circle(g, 3.2f, k, 8);
                    }
                    EfUp();
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -r * 0.9f + r * 0.6f * i, z = 0f; V2 at = p + new V2(x, r * 1.05f);
                        for (int k = 0; k < 5; k++)
                        {
                            float z2 = z + H * 0.2f; V2 n = p + new V2(x + r * 0.26f * EfNoise(hop + i * 23 + k * 5), r * 1.05f);
                            EfStick(EfV(at, z), EfV(at, z2), 5f, 5f, c.WithAlpha(0.35f), c.WithAlpha(0.35f)); EfStick(EfV(at, z), EfV(at, z2), 1.9f, 1.9f, Rgba.White, Rgba.White);
                            EfStick(EfV(at, z2), EfV(n, z2), 5f, 5f, c.WithAlpha(0.35f), c.WithAlpha(0.35f)); EfStick(EfV(at, z2), EfV(n, z2), 1.9f, 1.9f, Rgba.White, Rgba.White);
                            at = n; z = z2;
                        }
                    }
                    break;
                }
                case 5:  // the floor's tiles knocked out of place, cubes of it breaking off
                    EmTiles(p, r, id, Hx(0x6b5744), hot, 1f, 0.7f, -0.1f);
                    for (int i = 0; i < 16; i++)
                    {
                        float f = EmFrac(step * 0.5f + EmRnd(i)), a = i * 2.4f;
                        EmCube(p + V2.FromAngle(a) * (r * (0.75f + 0.75f * f)), EfArcUp(f, H * (0.25f + 0.65f * EmFrac(i * 0.29f)), 4f), r * (0.15f - 0.07f * f), Hx(0x8a7056), hot.WithAlpha(1f - f));
                    }
                    break;
                default:  // white-out: bars of static across it, a square burst
                    EfPuff(p, H * 0.8f, r * 1.2f, c.WithAlpha(0.45f));
                    for (int i = 0; i < 9; i++)
                    {
                        int n = Mathf.FloorToInt(t * 12f) * 7 + i * 13 + id;
                        float z = H * (0.15f + 0.12f * i), w = r * (0.8f + 0.6f * Mathf.Abs(EfNoise(n))), off = r * 0.5f * EfNoise(n + 3);
                        V2 at = p + new V2(off, r * 0.95f);
                        EfStick(EfV(at - new V2(w, 0f), z), EfV(at + new V2(w, 0f), z), 2.6f, 2.6f, hot.WithAlpha(0.85f), c.WithAlpha(0.5f));
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * MathX.Tau / 8f, f = EmFrac(step * 1.2f + (i % 2) * 0.5f);
                        EmCube(p + V2.FromAngle(a) * (r * (0.7f + 1.1f * f)), H * 0.85f, r * 0.15f * (1f - f * 0.6f), hot.WithAlpha(1f - f), Rgba.White.WithAlpha(1f - f));
                    }
                    break;
            }
        }

        // tiles round its feet, some raised
        void EmTiles(V2 p, float r, int id, Rgba c, Rgba rim, float a, float up, float least)
        {
            float s = r * 0.42f;
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                {
                    float n = EfNoise(x * 7 + y * 31 + id * 3);
                    if (Mathf.Abs(x) + Mathf.Abs(y) > 3 || Mathf.Abs(x) + Mathf.Abs(y) < 2 || n < least)
                        continue;
                    V2 at = p + new V2(x * s * 1.8f, y * s * 1.8f), X = new V2(s * 0.82f, 0f), Y = new V2(0f, s * 0.82f), tilt = new V2(n * 2f, 0f);
                    EfBlock(at - X + Y, at + X + Y, at + X - Y, at - X - Y, 0f, 1.5f + up * r * 0.35f * (0.4f + n), tilt, tilt, c.WithAlpha(a), rim.WithAlpha(0.85f), true, true);
                }
        }

        // ---- 3 Sigil ----

        void EmSigil(V2 p, float r, int kind, int id, float t)
        {
            float H = r * 2.1f, R = r * 1.65f, left = 0.72f, spin = t * 0.9f + id;
            Rgba c = EmCol[kind], hot = EmHot[kind];
            EmPool(p, R * 1.1f, c, 0.4f);
            EfDown();
            Arc(p, R, 4.4f, new Rgba(0f, 0f, 0f, 0.55f), 48);
            Arc(p, R, 2.8f, c, 48, -MathX.Pi / 2f, MathX.Tau * left);  // what's left of it
            Arc(p, R * 0.82f, 1f, c.WithAlpha(0.6f), 40);
            for (int i = 0; i < 3; i++)  // the element's mark, three times round the ring
                EmMark(p + V2.FromAngle(spin * 0.4f + i * MathX.Tau / 3f) * (R * 0.82f), r * 0.3f, kind, hot);
            EfUp();
            EfWave(p, R, H * (kind == 2 ? 0.6f : 0.4f), c.WithAlpha(0.4f), 40, -MathX.Pi / 2f, MathX.Tau * left, 0.1f);
            int n = kind == 2 ? 6 : kind == 4 ? 3 : 4;
            Vector3 was = Vector3.zero, first = Vector3.zero;
            for (int i = 0; i < n; i++)  // its emblems, circling
            {
                float a = (kind == 2 ? id * 0.5f : t * 1.9f) + i * MathX.Tau / n, z = H * 0.42f + 3f * Mathf.Sin(t * 2.4f + i * 1.7f);
                V2 at = p + V2.FromAngle(a) * (r * 1.3f);
                switch (kind)
                {
                    case 0:
                        EfPuff(at, z + r * 0.2f, r * 0.5f, c.WithAlpha(0.45f));
                        EfFlame(at, z - r * 0.25f, r * 0.62f, r * 1.25f, c, Hx(0xd02a08), t, i); EfFlame(at, z - r * 0.2f, r * 0.34f, r * 0.7f, hot, c, t, i + 0.4f);
                        for (int k = 1; k < 4; k++) EfBall(p + V2.FromAngle(a - 0.17f * k) * (r * 1.3f), z + k, r * 0.14f * (1f - k * 0.22f), c.WithAlpha(0.9f - 0.2f * k), 8);
                        break;
                    case 1: EmFlake(at, z + r * 0.2f, r * 0.42f, t + i, hot); break;
                    case 2:
                        EfCrystal(EfV(at, 0f), EfV(p + V2.FromAngle(a) * (r * 1.1f), H * (Mathf.Sin(a) > 0.2f ? 0.6f : 1.05f)), r * 0.3f, Hx(0x2f86d8).WithAlpha(0.85f), Hx(0xa8e2ff).WithAlpha(0.85f)); break;
                    case 3:
                        EfBall(at, z + r * 0.2f, r * 0.33f, c.Mix(hot, 0.2f), 14); EfBall(at + new V2(-r * 0.09f, 0f), z + r * 0.34f, r * 0.09f, Rgba.White, 6);
                        for (int k = 1; k < 5; k++) EfBall(p + V2.FromAngle(a - 0.13f - 0.14f * k) * (r * 1.3f), z + r * 0.2f - k * 0.6f, r * 0.2f * (1f - k * 0.18f), c.Mix(hot, 0.4f).WithAlpha(0.95f - 0.12f * k), 8);
                        break;
                    case 4:
                        EfPuff(at, z + r * 0.2f, r * 0.5f, c.WithAlpha(0.6f)); EfBall(at, z + r * 0.2f, r * 0.2f, hot, 10);
                        var now = EfV(at, z + r * 0.2f);
                        int hop = Mathf.FloorToInt(t * 11f) * 31 + i;
                        if (i > 0) EfBolt(was, now, 1.4f, r * 0.2f, c.WithAlpha(0.45f), Rgba.White, hop, 6); else first = now;
                        if (i == n - 1) EfBolt(now, first, 1.4f, r * 0.2f, c.WithAlpha(0.45f), Rgba.White, hop + 5, 6);
                        was = now;
                        break;
                    case 5:
                        EfShard(EfV(at, z + r * 0.2f), r * 0.5f, t * 1.3f + i, Hx(0x9a7c5c), 0.72f, 0.7f);
                        EfPuff(at, z + r * 0.2f, r * 0.4f, c.WithAlpha(0.3f)); break;
                    default: EfPuff(at, z + r * 0.2f, r * 0.45f, c.WithAlpha(0.5f)); EmStar(at, z + r * 0.2f, r * (0.45f + 0.12f * Mathf.Sin(t * 8f + i * 2f)), hot); break;
                }
            }
        }

        void EmFlake(V2 at, float z, float s, float rot, Rgba c)
        {
            EfPuff(at, z, s, c.WithAlpha(0.35f));
            EfCard(at, z);
            for (int i = 0; i < 3; i++)
            {
                float a = rot * 0.7f + i * MathX.Pi / 3f;
                V2 d = V2.FromAngle(a);
                Line(at - d * s, at + d * s, 1.5f, c);
                for (int e = -1; e <= 1; e += 2)
                    for (int k = -1; k <= 1; k += 2)
                        Line(at + d * (e * s * 0.55f), at + d * (e * s * 0.55f) + V2.FromAngle(a + (e < 0 ? MathX.Pi : 0f) + k * 0.8f) * (s * 0.4f), 1.1f, c);
            }
            EfCardEnd();
        }

        void EmMark(V2 at, float s, int kind, Rgba c)  // on the floor
        {
            Circle(at, s * 1.25f, new Rgba(0.03f, 0.04f, 0.07f, 0.95f), 16);
            Arc(at, s * 1.25f, 1.2f, c, 16);
            switch (kind)
            {
                case 0: SetColor(c); Tri(at + new V2(0f, -s), at + new V2(s * 0.65f, s * 0.6f), at + new V2(-s * 0.65f, s * 0.6f)); break;
                case 1: case 2: for (int i = 0; i < 3; i++) { V2 d = V2.FromAngle(i * MathX.Pi / 3f + 0.52f) * (s * 0.85f); Line(at - d, at + d, 1.3f, c); } break;
                case 3: Circle(at + new V2(0f, s * 0.2f), s * 0.5f, c, 12); SetColor(c); Tri(at + new V2(0f, -s), at + new V2(s * 0.45f, 0f), at + new V2(-s * 0.45f, 0f)); break;
                case 4: Line(at + new V2(s * 0.3f, -s * 0.8f), at + new V2(-s * 0.3f, s * 0.1f), 1.7f, c); Line(at + new V2(-s * 0.3f, s * 0.1f), at + new V2(s * 0.3f, -s * 0.1f), 1.7f, c); Line(at + new V2(s * 0.3f, -s * 0.1f), at + new V2(-s * 0.3f, s * 0.8f), 1.7f, c); break;
                case 5: Polygon(at, s * 0.8f, 6, 0.3f, c); break;
                default: for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(i * MathX.Pi / 4f) * (s * 0.85f); Line(at - d, at + d, 1.1f, c); } break;
            }
        }
    }
}
