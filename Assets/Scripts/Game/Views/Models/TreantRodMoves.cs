using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Treant Rod in the 3D view (Docs/TreantRodRework.md; rules and timing: Core/TreantRod.cs): your body's clips, the Treant's poses (planted, tearing loose,
    /// on its feet, punching, leaping), and the roots, all solid wood. Everything is drawn from the age of each move's own effect (FxKind.TreantStep).
    public partial class ArenaApp
    {
        static readonly Rgba TnGreen = new Rgba(0.56f, 0.98f, 0.5f), TnLeaf = new Rgba(0.36f, 0.72f, 0.32f), TnDirt = new Rgba(0.36f, 0.26f, 0.17f), TnDust = new Rgba(0.6f, 0.52f, 0.42f);

        static float TnS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float TnOut(float t, float a, float b) { float u = 1f - Mathf.Clamp01((t - a) / (b - a)); return 1f - u * u * u; }
        static float TnHump(float t, float a, float b, float c, float d) => TnS(t, a, b) * (1f - TnS(t, c, d));
        static Vector3 TnV(V2 p, float z = 0f) => new Vector3(p.X, p.Y, z);

        static TreantMove TnMoveOf(Effect fx) => (TreantMove)(Mathf.RoundToInt(fx.Radius) & 15);
        static int TnOwnerOf(Effect fx) => Mathf.RoundToInt(fx.Radius) / 16;
        static float TnSizeOf(Effect fx) => fx.Color.A * 200f;

        // --- Your body ------------------------------------------------------------------------------------------------------------

        static readonly KtClip TnLashClip = new KtClip("h 0 14 12 24,.1 4 15 45,.16 21 7 38,.2 25 4 25,.36 24 4 24,.52 12 11 32,.8 14 12 24|b 0 2 74,.1 8 126,.16 0 34,.2 -6 -10,.36 -6 -8,.52 6 70,.8 2 74|l 0 6 -13 21,.1 18 -9 32,.2 -5 -15 26,.36 -5 -16 27,.6 10 -12 24,.8 6 -13 21"
            + "|c 0 1.5,.1 0,.2 8,.36 7,.6 1.5|n 0 6,.1 -10,.2 34,.36 28,.6 2,.8 6|w 0 8,.1 30,.2 -28,.36 -24,.6 12,.8 8|R 0 -3 6,.1 -7 7,.2 13 6,.36 12 6,.6 -3 6|L 0 4 -6,.1 7 -7,.2 -9 -7,.36 -9 -7,.6 4 -6|e 0 0,.1 .9,.2 1,.4 .5,.56 0");
        static readonly KtClip TnSweepClip = new KtClip("h 0 14 12 24,.14 5 19 26,.2 12 18 24,.28 22 2 24,.36 13 -14 24,.48 9 -15 25,.72 12 4 27,.9 14 12 24|b 0 2 74,.14 96 14,.2 70 4,.28 0 0,.36 -76 0,.48 -96 8,.72 -20 50,.9 2 74|l 0 6 -13 21,.14 16 2 27,.28 4 -14 25,.48 -4 -14 23,.9 6 -13 21"
            + "|c 0 1.5,.14 7,.28 9,.48 7,.9 1.5|n 0 6,.14 4,.28 24,.48 18,.9 6|w 0 8,.14 46,.28 0,.38 -42,.5 -42,.9 8|s .12 5,.34 -6,.7 0|R 0 -3 6,.14 -8 9,.3 11 8,.52 10 8,.9 -3 6|L 0 4 -6,.14 9 -7,.3 -8 -8,.52 -8 -8,.9 4 -6|e 0 0,.1 .8,.18 1,.4 1,.56 0");
        /// The rod up in both hands and driven into the floor.
        static readonly KtClip TnFistClip = new KtClip("h 0 14 12 24,.3 10 6 50,.42 21 2 20,1.13 21 2 20,1.35 14 12 24|b 0 2 74,.3 0 88,.42 0 82,1.13 0 82,1.35 2 74|g 0 0,.08 1,1.13 1,1.35 0|l 0 6 -13 21,.3 10 -6 44,.42 18 -5 20,1.13 18 -5 20,1.35 6 -13 21|u 0 0,.3 7,.42 0"
            + "|c 0 1.5,.3 -2,.42 13,1.13 11,1.35 1.5|n 0 6,.3 -14,.42 32,1.13 26,1.35 6|w 0 8,.3 0,.42 0,1.13 0,1.35 8|B 0 0 0,.3 0 16,.42 0 -6,1.35 0 0|R 0 -3 6,.3 -4 7,.42 -9 9,1.13 -9 9,1.35 -3 6|L 0 4 -6,.3 5 -7,.42 11 -8,1.13 11 -8,1.35 4 -6|e 0 0,.3 .8,.42 1,1.13 .6,1.35 0");
        /// Uproot: a thump of the rod, and it's drawn up as the Treant comes loose.
        static readonly KtClip TnTearClip = new KtClip("h 0 14 12 24,.1 8 10 46,.2 20 3 20,.32 20 3 20,.46 9 14 46,.62 16 13 30,.9 14 12 24|b 0 2 74,.1 0 86,.2 0 82,.32 0 82,.46 6 96,.62 4 50,.9 2 74|g 0 0,.08 1,.32 1,.42 0|l 0 6 -13 21,.1 10 -7 42,.2 18 -5 20,.32 18 -5 20,.5 18 -12 44,.7 20 -10 34,.95 6 -13 21"
            + "|c 0 1.5,.1 -2,.2 13,.32 11,.48 0,.9 1.5|n 0 6,.1 -10,.2 30,.32 24,.48 -10,.9 6|w 0 8,.2 0,.48 20,.9 8|R 0 -3 6,.2 -8 8,.9 -3 6|L 0 4 -6,.2 9 -8,.9 4 -6|e .08 0,.18 1,.4 .5,.6 0|E .4 0,.5 1,.7 0");
        /// Uproot again: the rod swung over and pointed down where it's to land.
        static readonly KtClip TnPlantClip = new KtClip("h 0 14 12 24,.16 6 14 48,.34 23 4 34,.5 24 4 24,.75 23 5 25,1.05 14 12 24|b 0 2 74,.16 6 122,.34 0 40,.5 -4 -8,.75 -4 -4,1.05 2 74|l 0 6 -13 21,.16 18 -10 34,.4 -5 -15 26,.75 -4 -15 26,1.05 6 -13 21"
            + "|c 0 1.5,.16 0,.48 8,.75 7,1.05 1.5|n 0 6,.16 -10,.48 30,.75 24,1.05 6|w 0 8,.16 28,.48 -26,.75 -22,1.05 8|R 0 -3 6,.16 -7 7,.48 13 6,.75 12 6,1.05 -3 6|L 0 4 -6,.16 7 -7,.48 -9 -7,.75 -9 -7,1.05 4 -6|e .04 0,.14 1,.5 1,.8 0");

        /// JuiceNewEffects (SmSee): a step begun moves the body of whoever called it.
        void TnSee(Effect fx)
        {
            Player p;
            if (!game.Players.TryGetValue(TnOwnerOf(fx), out p) || p.Weapon.Id != WeaponId.TreantRod || !SmHas(p))
                return;
            KtClip clip = null;
            switch (TnMoveOf(fx))
            {
                case TreantMove.RootLash: clip = TnLashClip; break;
                case TreantMove.BrambleSweep: clip = TnSweepClip; break;
                case TreantMove.TreantsFist: clip = TnFistClip; break;
                case TreantMove.TearLoose: clip = TnTearClip; break;
                case TreantMove.Plant: clip = TnPlantClip; break;
            }
            SmBegin(SmBodyOf(p), clip, SmMove.Alt, 1f);
        }

        /// When a move lands, for the shake (-1: it has none).
        static float TnLands(TreantMove m)
        {
            switch (m)
            {
                case TreantMove.TreantsFist: return TreantMotion.FistHit;
                case TreantMove.TearLoose: return TreantMotion.TearHit;
                case TreantMove.Plant: return TreantMotion.PlantHit;
                default: return -1f;
            }
        }

        /// Each frame, from UpdateJuice: the heavy ones shake your screen as they land, `dt` the frame.
        void TnShake(float dt)
        {
            foreach (var fx in FxOf(FxKind.TreantStep))
            {
                float at = TnLands(TnMoveOf(fx));
                if (at > 0f && TnOwnerOf(fx) == game.MyId && fx.T >= at && fx.T - dt < at)
                    Shake(TnMoveOf(fx) == TreantMove.TearLoose ? 0.1f : 0.2f);
            }
        }

        // --- The Treant -------------------------------------------------------------------------------------------------------------

        struct TnPose
        {
            public float Raise, Slam, Lean, Up, Walk, WR, WL, Z, Turn, Toward;  // (WR, WL: how far its right and left hand are at HR and HL; Turn: how far it has turned to face Toward)
            public Vector3 HR, HL;
        }

        /// What a Treant is doing now, from its owner's moves and whether it's on its feet.
        TnPose TnPoseOf(Minion m, float t)
        {
            var q = new TnPose { Up = Game.TreantWalks(m) ? 1f : 0f };
            foreach (var fx in FxOf(FxKind.TreantStep))
            {
                if (TnOwnerOf(fx) != m.Owner || fx.T >= fx.Dur)
                    continue;
                float a = fx.T;
                switch (TnMoveOf(fx))
                {
                    case TreantMove.RootLash:
                        q.Raise = Mathf.Max(q.Raise, TnHump(a, 0.04f, 0.13f, 0.15f, 0.22f));
                        q.Slam = Mathf.Max(q.Slam, TnHump(a, 0.15f, 0.23f, 0.38f, 0.65f));
                        break;
                    case TreantMove.BrambleSweep:
                        q.Lean += 0.1f * TnHump(a, 0.16f, 0.3f, 0.45f, 0.7f);
                        break;
                    case TreantMove.TreantsFist:
                    {
                        float down = TnHump(a, 0.38f, 0.46f, 1.05f, 1.4f);
                        q.Raise = Mathf.Max(q.Raise, TnHump(a, 0.12f, 0.32f, 0.38f, 0.44f));
                        q.Slam = Mathf.Max(q.Slam, down);
                        q.Lean += 0.2f * down;
                        q.WR = Mathf.Max(q.WR, down);
                        q.HR = new Vector3(24f, 10f, -16f);
                        q.Turn = TnHump(a, 0.1f, 0.3f, 1.1f, 1.4f);
                        q.Toward = (fx.Pos2 - m.Disp).Angle;
                        break;
                    }
                    case TreantMove.TearLoose:
                        if (!Game.TreantWalks(m))
                            break;
                        q.Up = TnS(a, 0.3f, 0.5f);
                        q.Raise = Mathf.Max(q.Raise, TnHump(a, 0.06f, 0.32f, 0.5f, 0.66f));
                        q.Z += 12f * Mathf.Sin(MathX.Pi * Mathf.Clamp01((a - 0.34f) / 0.26f));
                        break;
                    case TreantMove.PunchRight: case TreantMove.PunchLeft:
                    {
                        bool right = TnMoveOf(fx) == TreantMove.PunchRight;
                        float hit = TreantMotion.PunchHit, back = TnHump(a, 0.02f, hit - 0.06f, hit - 0.03f, hit), on = TnHump(a, hit - 0.04f, hit, hit + 0.1f, hit + 0.28f);
                        Vector3 hand = Vector3.Lerp(new Vector3(-6f, right ? 26f : -26f, 38f), new Vector3(36f, right ? 4f : -2f, 30f), on);
                        if (right) { q.WR = Mathf.Max(back, on); q.HR = hand; }
                        else { q.WL = Mathf.Max(back, on); q.HL = hand; }
                        q.Lean += 0.18f * on - 0.14f * back;
                        q.Turn = 1f;
                        q.Toward = (fx.Pos2 - m.Disp).Angle + (right ? 0.35f : -0.35f) * on;
                        break;
                    }
                    case TreantMove.Plant:
                    {
                        float fly = Mathf.Clamp01((a - TreantMotion.LeapFrom) / (TreantMotion.PlantHit - TreantMotion.LeapFrom));
                        q.Up = 1f - TnS(a, TreantMotion.PlantHit - 0.04f, TreantMotion.PlantHit + 0.04f);
                        q.Raise = Mathf.Max(q.Raise, TnHump(a, 0.02f, 0.2f, TreantMotion.PlantHit - 0.1f, TreantMotion.PlantHit));
                        q.Slam = Mathf.Max(q.Slam, TnHump(a, TreantMotion.PlantHit - 0.08f, TreantMotion.PlantHit, 0.8f, 1.1f));
                        q.Z += 317f * fly * (1f - fly);
                        break;
                    }
                }
            }
            if (q.Up > 0f && q.Z <= 0f)
            {
                float pace = Mathf.Clamp01(MnOf(m, t).V.Length / 90f);
                q.Walk = pace > 0.15f ? t * 15f : 0f;
                q.Lean += 0.14f * pace;
            }
            q.Z += 9f * q.Up + (q.Walk > 0f ? 2.5f * Mathf.Abs(Mathf.Sin(q.Walk)) : 0f);
            return q;
        }

        /// A root it stands on, as a leg: under it, stepping as it walks.
        static BmBone TnFoot(TnPose q, int k, BmBone root)
        {
            if (q.Up <= 0f)
                return root;
            float step = q.Walk > 0f ? Mathf.Sin(q.Walk + k * MathX.Pi * 0.9f) : 0f;
            root.O += new Vector3(0f, 0f, 5f * Mathf.Max(0f, step) * q.Up);
            return root.Turn(Vector3.zero, (0.55f - 0.3f * Mathf.Max(0f, step)) * q.Up, 0.25f * step * q.Up);
        }

        /// Which way it looks: out at you while it's planted, where it's going on its feet, round to where its fist comes up.
        float TnFace(Minion m, float t)
        {
            var q = TnPoseOf(m, t);
            float face = MathX.Pi / 2f;
            face += MathX.WrapPi(MnOf(m, t).Face - face) * q.Up;
            return face + MathX.WrapPi(q.Toward - face) * q.Turn * (q.Up > 0f ? 1f : 0.7f);
        }

        // --- Wood --------------------------------------------------------------------------------------------------------------------

        static Vector3 Own(Vector3 v) => new Vector3(v.x, -v.y, v.z);  // (a figure's y is up the screen)

        /// A piece of wood standing at `px` (arena px, z up), built in its own frame: x its `face`, y up the screen at face 0.
        bool TnFigure(int id, Vector3 px, Rgba edge, float tall, System.Action build, float face = 0f)
        {
            V2 at = new V2(px.x, px.y);
            if (!PvModelBegin(at))
                return false;
            MsBegin(at, face, 1f, edge, tall);
            msGloss = 0.05f;
            build();
            MsEnd(910000 + id, face, 0);
            m3Bias = 0f;
            PvModelEnd();
            return true;
        }

        /// A root along `path` (0-1, arena px and z): bark that thins to `thin` of `thick0`, a light ridge, knots, thorns all round and, if `bud`, a leaf at its point. Built in
        /// pieces, so each stands at its own depth.
        void TnRoot(int id, Func<float, Vector3> path, float thick0, float thin, bool bud, int n)
        {
            const int piece = 6;
            float thick = thick0 * 1.55f;
            var p = new Vector3[n + 1];
            var wide = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                p[i] = path((float)i / n);
                wide[i] = 0.5f * thick * Mathf.Lerp(1f, thin, (float)i / n) * (i % 4 == 2 ? 1.22f : 1f) * (1f + 0.07f * EfNoise(id * 31 + i * 7));
            }
            for (int c = 0; c < n; c += piece)
            {
                int a = c, b = Mathf.Min(n, c + piece);
                Vector3 o = p[(a + b) / 2];
                o.z = 0f;
                TnFigure(id * 20 + c / piece, o, RootBarkHi, 30f, () =>
                {
                    for (int i = a; i < b; i++)
                        TnJoint(Own(p[i] - o), Own(p[i + 1] - o), wide[i], wide[i + 1], thick, i, id);
                    if (bud && b == n)
                        TnBud(Own(p[n] - o), Own(p[n] - p[n - 1]).normalized, thick);
                });
            }
        }

        /// One length of a root: bark, its light ridge, a thorn or a leaf.
        void TnJoint(Vector3 q, Vector3 r, float ra, float rb, float thick, int i, int id)
        {
            q.z = Mathf.Max(q.z, ra * 0.3f);
            r.z = Mathf.Max(r.z, rb * 0.3f);
            if ((r - q).magnitude < 0.05f)
                return;
            m3Bias = 0f;
            MsLimb(q, r, ra, rb, i % 4 == 2 ? RootBark.Mix(RootKnot, 0.35f) : RootBark, 8);
            Vector3 d = (r - q).normalized, side = Vector3.Cross(Vector3.forward, d).normalized, up = Vector3.Cross(d, side);
            m3Bias = 1f;
            MsLimb(q + up * (ra * 0.72f) + side * (ra * 0.3f), r + up * (rb * 0.72f) + side * (rb * 0.3f), ra * 0.34f, rb * 0.34f, RootBarkHi, 5);
            if (i % 2 == 1)
            {
                float g = i * 2.1f + id;
                Vector3 w = side * Mathf.Cos(g) + up * Mathf.Abs(Mathf.Sin(g));
                MsSpike(q + w * (ra * 0.7f), q + w * (ra + 3.2f + thick * 0.35f) + d * (thick * 0.4f), Mathf.Max(0.9f, ra * 0.42f), RootThorn, 5);
            }
            if (i % 5 == 3)
            {
                Vector3 w = (side * (i % 2 == 0 ? 1f : -1f) + up * 0.7f).normalized;
                MsBlob(q + w * (ra + 2.6f), d, w, Vector3.Cross(d, w), 2.1f, 3.8f, 0.8f, TnLeaf);
            }
        }

        /// A root's point: a thorn between two leaves.
        void TnBud(Vector3 e, Vector3 d, float thick)
        {
            if (d.sqrMagnitude < 0.5f)
                d = Vector3.right;
            Vector3 side = Vector3.Cross(Vector3.forward, d).normalized;
            m3Bias = 2f;
            MsSpike(e, e + d * (thick * 1.7f), thick * 0.36f, RootThorn, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 along = (d + side * (s * 0.7f)).normalized;
                MsBlob(e + side * (s * thick * 0.55f) - d, along, Vector3.Cross(Vector3.forward, along), Vector3.forward, thick * 0.85f, thick * 0.36f, 0.9f, TnLeaf.Mix(TnGreen, 0.3f));
            }
        }

        /// What a root grows from: three rootlets curling round your feet.
        void TnKnot(int id, Vector3 o, float aim, float k)
        {
            if (k < 0.05f)
                return;
            for (int i = 0; i < 3; i++)
            {
                float a = aim + i * 2.1f + 0.5f;
                TnRoot(id + i, s => o + new Vector3(Mathf.Cos(a + s * k * 1.9f), Mathf.Sin(a + s * k * 1.9f), 0f) * (17f + 5f * s) + new Vector3(0f, 0f, 2f + 5f * Mathf.Sin(MathX.Pi * s) * k), 4.6f, 0.3f, false, 6);
            }
        }

        /// The root between you and your Treant, half in the floor, out to `k` of the way.
        void TnTether(int id, V2 from, V2 to, float k)
        {
            V2 d = to - from;
            float len = d.Length;
            if (len < 46f || k < 0.03f)
                return;
            Vector3 a = TnV(from), dir = TnV(d / len), side = TnV((d / len).Orthogonal());
            TnRoot(id, s => a + dir * (18f + (len - 40f) * s * k) + side * (Mathf.Sin(s * 11f) * 5f * Mathf.Sin(MathX.Pi * s)) + new Vector3(0f, 0f, 0.5f + 3.4f * Mathf.Abs(Mathf.Sin(s * 8f + 0.4f))), 5.2f, 0.8f, false, Mathf.Clamp((int)(len / 11f), 6, 30));
        }

        /// The Treant's fist, up out of the floor.
        void TnFist(int id, Vector3 at, float k, float size, float face)
        {
            if (k < 0.03f)
                return;
            Rgba bark = RootBark.Darkened(0.16f), light = RootBark.Mix(RootBarkHi, 0.3f);
            float z = Mathf.Lerp(-46f, 30f, k) * size;
            TnFigure(6000 + id, at, RootBarkHi, 90f, () =>
            {
                m3Rise = 0f;
                MsO(0f, 0f, 20f, 20f);
                MsO(0f, 9f, 14f, 15f);
                MsO(1f, Mathf.Max(10f, z * 0.72f), 12f, 13f);
                MsO(1f, Mathf.Max(11f, z + 2f), 14f, 16f);
                MsLathe(bark, 16, 0, 0.1f);
                m3Bias = 1f;
                for (int i = 0; i < 6; i++)  // roots wound up the wrist
                {
                    float a = i * 1.05f;
                    MsLimb(new Vector3(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 16f, 4f), new Vector3(Mathf.Cos(a + 0.3f) * 12.6f, Mathf.Sin(a + 0.3f) * 13.6f, Mathf.Max(5f, z)), 2f, 1.4f, i % 2 == 0 ? RootBarkHi : RootKnot, 5);
                }
                if (z < 4f)
                    return;
                MsBlob(2f, 0f, z + 14f, 17f, 20f, 16f, bark);
                for (int i = 0; i < 4; i++)  // fingers, a knuckle and a thorn on each
                {
                    float y = -14.4f + 9.6f * i;
                    Vector3 a = new Vector3(2f, y, z + 29f), b = new Vector3(19f, y * 1.02f, z + 25f), c = new Vector3(21f, y * 0.98f, z + 10f);
                    m3Bias = 2f;
                    MsLimb(a, b, 5.6f, 5.4f, light, 8);
                    MsLimb(b, c, 5.4f, 4.6f, bark, 8);
                    m3Bias = 3f;
                    MsBlob(13f, y, z + 32.5f, 4.6f, 3.9f, 3.2f, RootBarkHi);
                    MsSpike(new Vector3(17f, y, z + 29f), new Vector3(27f, y * 1.1f, z + 37f), 2.8f, RootThorn, 5);
                }
                m3Bias = 4f;
                MsLimb(new Vector3(8f, 20f, z + 12f), new Vector3(24f, 9f, z + 15f), 5.6f, 4.8f, light, 8);  // the thumb
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.257f + 0.6f;
                    MsBlob(new Vector3(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 18f, z + 2f), Vector3.right, Vector3.up, Vector3.forward, 5.4f, 5.4f, 3.4f, i % 2 == 0 ? TnLeaf : TnLeaf.Mix(TnGreen, 0.35f));
                }
                m3Bias = 2f;
                for (int i = 0; i < 5; i++)  // the back of the hand
                {
                    float y = -14f + 7f * i;
                    MsLimb(new Vector3(-13f + 0.015f * y * y, y, z + 4f), new Vector3(-9f, y * 0.9f, z + 24f), 1.9f, 1.3f, i % 2 == 0 ? RootKnot : RootBarkHi, 5);
                }
            }, face);
        }

        /// A punch: its arm shot out, a knuckled fist of wood at its end.
        void TnPunch(int id, Vector3 from, Vector3 to, float k)
        {
            if (k < 0.06f)
                return;
            Vector3 d = (to - from) * k, e = from + d, o = e;
            o.z = 0f;
            TnRoot(id, s => from + d * s + new Vector3(0f, 0f, 7f * Mathf.Sin(MathX.Pi * s)), 6.6f, 1.15f, false, 6);
            TnFigure(8000 + id, o, RootBarkHi, 40f, () =>
            {
                MsBlob(0f, 0f, e.z, 11f, 13f, 11f, RootBark);
                for (int i = 0; i < 4; i++)
                {
                    float y = -9.3f + 6.2f * i;
                    Vector3 knuckle = new Vector3(11f, y, e.z + 6.5f);
                    m3Bias = 1f;
                    MsLimb(new Vector3(2f, y, e.z + 9f), knuckle, 3.6f, 3.4f, RootBarkHi, 7);
                    MsLimb(knuckle, new Vector3(11.5f, y, e.z - 4f), 3.4f, 3f, RootBark, 7);
                    m3Bias = 2f;
                    MsSpike(new Vector3(12f, y, e.z + 7f), new Vector3(20f, y * 1.1f, e.z + 10f), 2f, RootThorn, 5);
                }
            }, Mathf.Atan2(d.y, d.x));
        }

        /// Every root and fist of everyone's, each frame, with the minions.
        void TnRoots()
        {
            if (!In3D)
                return;
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.TreantRod && !p.Downed)
                    foreach (var m in game.Minions.Values)
                        if (m.Owner == p.Id && m.Kind == MinionKind.Treant && !Game.TreantWalks(m))
                            TnTether(p.Id * 200, p.Disp, m.Disp, TnTied(m));
            foreach (var fx in FxOf(FxKind.TreantStep))
            {
                if (fx.T >= fx.Dur)
                    continue;
                Player p;
                game.Players.TryGetValue(TnOwnerOf(fx), out p);
                int id = TnOwnerOf(fx) * 200;
                float t = fx.T;
                V2 dir = (fx.Pos2 - fx.Pos).Normalized(), side = dir.Orthogonal(), you = p != null ? p.Disp : fx.Pos;
                float reach = (fx.Pos2 - fx.Pos).Length;
                switch (TnMoveOf(fx))
                {
                    case TreantMove.RootLash:
                    {
                        float e = TnOut(t, 0.14f, 0.25f) * (1f - TnS(t, 0.4f, 0.66f)), wild = 1f - TnS(t, 0.2f, 0.42f);
                        if (e <= 0.02f)
                            break;
                        V2 off = you - fx.Pos;  // (rooted at your feet, its point where it was aimed)
                        TnRoot(id + 20, s => TnV(fx.Pos + off * (1f - s) + dir * (14f + (reach - 14f) * e * s) + side * (Mathf.Sin(s * 9f - t * 26f) * (4f + 9f * wild) * Mathf.Sin(MathX.Pi * Mathf.Min(1f, s * 1.1f))),
                            5f + 15f * Mathf.Sin(MathX.Pi * s) + 9f * wild * Mathf.Sin(s * 7f - t * 22f) * s), 7f * Mathf.Sqrt(Mathf.Max(0.5f, TnSizeOf(fx) / Game.RootHalfWidth)), 0.25f, true, 24);
                        TnKnot(id + 10, TnV(you), dir.Angle, e);
                        break;
                    }
                    case TreantMove.BrambleSweep:
                    {
                        float e = TnOut(t, 0.1f, 0.21f) * (1f - TnS(t, 0.46f, 0.68f)), aim = dir.Angle;
                        if (e <= 0.02f)
                            break;
                        TnRoot(id + 20, s => TnV(you + V2.FromAngle(aim + TreantMotion.SweepAt(t - 0.05f * s * s)) * (13f + (reach - 13f) * e * s), 6f + 11f * Mathf.Sin(MathX.Pi * 0.75f * s) + 2f * Mathf.Sin(s * 9f - t * 20f)), 8f, 0.3f, true, 18);
                        TnKnot(id + 10, TnV(you), aim, e);
                        break;
                    }
                    case TreantMove.TreantsFist:
                        TnFist(id, TnV(fx.Pos2), TnOut(t, TreantMotion.FistHit - 0.02f, TreantMotion.FistHit + 0.1f) * (1f - TnS(t, 1.08f, 1.36f)), Mathf.Clamp(TnSizeOf(fx) / Game.TreantFistRadius, 0.8f, 1.5f), dir.Angle + 0.95f * Mathf.Cos(dir.Angle));
                        break;
                    case TreantMove.PunchRight: case TreantMove.PunchLeft:
                    {
                        float k = TnOut(t, TreantMotion.PunchHit - 0.08f, TreantMotion.PunchHit) * (1f - TnS(t, TreantMotion.PunchHit + 0.1f, TreantMotion.PunchHit + 0.28f));
                        foreach (var m in game.Minions.Values)
                            if (k > 0f && m.Kind == MinionKind.Treant && m.Owner == TnOwnerOf(fx))
                            {
                                V2 w = (fx.Pos2 - m.Disp).Normalized(), arm = w.Orthogonal() * (TnMoveOf(fx) == TreantMove.PunchRight ? -10f : 10f);
                                TnPunch(id + 30, TnV(m.Disp + w * 8f + arm, 34f), TnV(m.Disp + w * ((Game.TreantPunchReach + 10f) * m.Scale), 24f), k);
                                break;
                            }
                        break;
                    }
                    case TreantMove.Plant:
                    {
                        float g = TnOut(t, TreantMotion.PlantHit + 0.02f, TreantMotion.PlantHit + 0.18f) * (1f - TnS(t, TreantMotion.PlantHit + Game.PlantRootT - 0.2f, TreantMotion.PlantHit + Game.PlantRootT + 0.15f)), far = TnSizeOf(fx) - 22f;
                        for (int i = 0; i < 9 && g > 0.01f; i++)
                        {
                            float an = i * MathX.Tau / 9f + 0.2f, q = i;
                            TnRoot(id + 40 + i, s => TnV(fx.Pos2 + V2.FromAngle(an + 0.22f * s * s) * (20f + far * g * s), 3f + 9f * Mathf.Abs(Mathf.Sin(s * 7f + q)) * (1f - s)), 6f, 0.25f, true, 9);
                        }
                        break;
                    }
                }
            }
        }

        /// How much of the healing root is out: it grows back once the Treant has planted itself.
        float TnTied(Minion m)
        {
            float k = 1f;
            foreach (var fx in FxOf(FxKind.TreantStep))
                if (TnOwnerOf(fx) == m.Owner && TnMoveOf(fx) == TreantMove.Plant)
                    k = Mathf.Min(k, TnS(fx.T, TreantMotion.PlantHit + 0.1f, TreantMotion.PlantHit + 0.4f));
            return k;
        }

        // --- The floor -------------------------------------------------------------------------------------------------------------

        void TnFloor()
        {
            if (!In3D)
                return;
            foreach (var fx in FxOf(FxKind.TreantStep))
            {
                float t = fx.T;
                V2 dir = (fx.Pos2 - fx.Pos).Normalized();
                switch (TnMoveOf(fx))
                {
                    case TreantMove.RootLash: TnScar(fx.Pos + dir * 14f, fx.Pos2 - dir * 8f, t - 0.18f, 15f, 0.4f); break;
                    case TreantMove.BrambleSweep:
                    {
                        float fade = 1f - Mathf.Clamp01((t - TreantMotion.SweepTo) / 0.45f), aim = dir.Angle, b = aim + TreantMotion.SweepAt(t), reach = (fx.Pos2 - fx.Pos).Length;
                        for (int i = 0; i < 4 && t > TreantMotion.SweepFrom && fade > 0f; i++)
                            Arc(fx.Pos, Mathf.Lerp(40f, reach, (i + 0.5f) / 4f), i == 3 ? 5f : 3f, (i == 3 ? TnGreen : TnDirt).WithAlpha((i == 3 ? 0.3f : 0.4f) * fade), 30, b, aim + TreantMotion.SweepA0 - b);
                        break;
                    }
                    case TreantMove.TreantsFist:
                        foreach (var m in game.Minions.Values)
                            if (m.Kind == MinionKind.Treant && m.Owner == TnOwnerOf(fx))
                                TnMole(m.Disp, fx.Pos2, t - 0.45f, TreantMotion.FistHit - 0.45f, 0.75f);
                        TnWarn(fx.Pos2, TnSizeOf(fx), (t - TreantMotion.FistDrive) / (TreantMotion.FistHit - TreantMotion.FistDrive));
                        TnHole(fx.Pos2, t - TreantMotion.FistHit, 34f, 0.9f);
                        break;
                    case TreantMove.TearLoose: TnHole(fx.Pos, t - TreantMotion.TearHit, 30f, 2f); break;
                    case TreantMove.Plant:
                        TnWarn(fx.Pos2, TnSizeOf(fx), (t - 0.12f) / (TreantMotion.PlantHit - 0.12f));
                        TnHole(fx.Pos2, t - TreantMotion.PlantHit, 44f, 1.5f);
                        break;
                }
            }
        }

        /// Earth turned up along a line.
        void TnScar(V2 a, V2 b, float age, float wide, float stay)
        {
            float fade = 1f - Mathf.Clamp01((age - stay) / 0.25f);
            if (age < 0f || fade <= 0f)
                return;
            V2 q = a + (b - a) * KnUp(age / 0.1f), d = (q - a).Normalized(), s = d.Orthogonal(), was = a;
            float len = (q - a).Length;
            Line(a, q, wide * 1.5f, TnGreen.WithAlpha(0.13f * fade));
            for (int i = 1; i <= 14; i++)
            {
                V2 n = a + d * (len * i / 14f) + s * (EfNoise(i * 7 + (int)wide) * wide * 0.2f);
                Line(was, n, wide * (0.34f + 0.1f * EfNoise(i * 3)), TnDirt.WithAlpha(0.75f * fade));
                Line(was, n, wide * 0.14f, new Rgba(0.08f, 0.05f, 0.03f, 0.7f * fade));
                was = n;
            }
        }

        /// The floor broken open round a spot.
        void TnHole(V2 c, float age, float r, float stay)
        {
            float fade = 1f - Mathf.Clamp01((age - stay) / 0.3f), g = KnUp(age / 0.08f);
            if (age < 0f || fade <= 0f)
                return;
            int seed = (int)(c.X * 3f + c.Y * 7f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i);
                V2 was = c;
                for (int k = 1; k <= 3; k++)
                {
                    V2 n = c + V2.FromAngle(a + 0.2f * EfNoise(seed + i * 9 + k)) * (r * 1.35f * g * (0.8f + 0.25f * EfNoise(seed + i * 5)) * k / 3f);
                    Line(was, n, r * 0.12f * (1.2f - 0.3f * k), new Rgba(0.05f, 0.04f, 0.03f, 0.75f * fade));
                    was = n;
                }
            }
            Circle(c, r * 0.72f * g, TnDirt.WithAlpha(0.8f * fade), 18);
            Circle(c, r * 0.46f * g, new Rgba(0.09f, 0.06f, 0.04f, 0.85f * fade), 16);
        }

        /// Where something is about to land, filling as it comes (`u` 0-1).
        void TnWarn(V2 c, float r, float u)
        {
            if (u < 0f || u >= 1f)
                return;
            Circle(c, r, TnGreen.WithAlpha(0.07f + 0.07f * u), 40);
            Arc(c, r, 2.6f, TnGreen.WithAlpha(0.5f + 0.4f * u), 48);
            Arc(c, r * u, 2f, TnGreen.WithAlpha(0.45f), 40);
        }

        /// Something running under the floor, there in `whole` s and gone after `stay`.
        void TnMole(V2 a, V2 b, float age, float whole, float stay)
        {
            float u = Mathf.Clamp01(age / whole), fade = 1f - Mathf.Clamp01((age - stay) / 0.3f);
            if (age < 0f || fade <= 0f)
                return;
            V2 d = b - a, s = d.Normalized().Orthogonal();
            int n = Mathf.Clamp((int)(d.Length / 9f), 4, 40);
            for (int i = 0; i <= n * u; i++)
            {
                float k = (float)i / n;
                V2 c = a + d * k + s * (4f * Mathf.Sin(k * 12f));
                Circle(c, 8f + 2f * EfNoise(i), TnDirt.WithAlpha(0.85f * fade), 9);
                Circle(c - new V2(1f, 2f), 4f, TnDust.WithAlpha(0.6f * fade), 7);
            }
        }

        // --- The air ---------------------------------------------------------------------------------------------------------------

        /// From KtTrails: `glow` the additive layers, else the covering ones.
        void TnDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.TreantStep))
            {
                float t = fx.T;
                V2 dir = (fx.Pos2 - fx.Pos).Normalized();
                int seed = (int)(fx.Pos.X + fx.Pos.Y * 3f);
                switch (TnMoveOf(fx))
                {
                    case TreantMove.RootLash:
                        TnBurst(TnV(fx.Pos2, 20f), t - 0.25f, 1.1f, 11, glow);
                        TnBurst(TnV(fx.Pos + dir * 16f, 4f), t - 0.14f, 0.8f, 5, glow);
                        break;
                    case TreantMove.BrambleSweep:
                        TnSwathe(fx.Pos, dir.Angle, (fx.Pos2 - fx.Pos).Length, t, glow);
                        TnBurst(TnV(fx.Pos + V2.FromAngle(dir.Angle - 0.9f) * ((fx.Pos2 - fx.Pos).Length - 11f), 14f), t - TreantMotion.SweepTo, 1f, 21, glow);
                        break;
                    case TreantMove.TreantsFist:
                        TnWave(TnV(fx.Pos + dir * 21f), t - TreantMotion.FistDrive, 34f, glow);
                        TnWave(TnV(fx.Pos2), t - TreantMotion.FistHit, TnSizeOf(fx) + 10f, glow);
                        TnBurst(TnV(fx.Pos2, 10f), t - TreantMotion.FistHit, 2.1f, 81, glow);
                        break;
                    case TreantMove.TearLoose:
                        TnWave(TnV(fx.Pos), t - TreantMotion.TearHit, Game.TearRadius, glow);
                        TnBurst(TnV(fx.Pos, 6f), t - TreantMotion.TearHit, 1.7f, 91, glow);
                        break;
                    case TreantMove.PunchRight: case TreantMove.PunchLeft:
                        TnBurst(TnV(fx.Pos + dir * (Game.TreantPunchReach + 14f), 24f), t - TreantMotion.PunchHit, 0.8f, seed, glow);
                        break;
                    case TreantMove.Plant:
                        TnWave(TnV(fx.Pos2), t - TreantMotion.PlantHit, TnSizeOf(fx) + 6f, glow);
                        TnBurst(TnV(fx.Pos2, 6f), t - TreantMotion.PlantHit, 2.2f, 95, glow);
                        break;
                }
            }
        }

        /// Leaves thrown out of a spot, fluttering down.
        void TnLeaves(Vector3 o, float a, int n, float k, int seed)
        {
            if (a < 0f || a > 1.1f)
                return;
            EfBegin(new V2(o.x, o.y), o.z);
            for (int i = 0; i < n; i++)
            {
                float v = a / (0.7f + 0.35f * Mathf.Abs(EfNoise(seed + i)));
                if (v >= 1f)
                    continue;
                float g = i * 2.4f + EfNoise(seed + i * 3), far = k * (26f + 30f * Mathf.Abs(EfNoise(seed + i * 5))) * KnUp(v), z = Mathf.Max(1.5f, o.z + k * 60f * v - 92f * v * v), turn = a * 9f + i;
                Vector3 p = new Vector3(o.x + Mathf.Cos(g) * far + 4f * Mathf.Sin(turn), o.y + Mathf.Sin(g) * far, z), d = new Vector3(Mathf.Cos(turn), 0.3f, Mathf.Sin(turn * 0.8f)).normalized * 4.2f;
                Rgba c = (i % 3 == 0 ? TnGreen : TnLeaf).WithAlpha(Mathf.Clamp01(3f * (1f - v)));
                EfBar(p - d, p, 0.6f, 4f, c, c);
                EfBar(p, p + d, 4f, 0.4f, c, c);
            }
            EfEnd();
        }

        /// The floor bursting: clods, dust and leaves, `a` s ago.
        void TnBurst(Vector3 o, float a, float k, int seed, bool glow)
        {
            if (a < 0f || a > 1.1f)
                return;
            V2 c = new V2(o.x, o.y);
            EfBegin(c, o.z);
            if (glow)
            {
                if (a < 0.2f)
                    EfPuff(c, o.z + 6f, 22f * k, TnGreen.WithAlpha(0.45f * (1f - a / 0.2f)));
                EfEnd();
                return;
            }
            for (int i = 0; i < 7; i++)
            {
                float v = a / (0.5f + 0.2f * Mathf.Abs(EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(i * 0.9f + seed) * (k * 24f * KnUp(v)), 4f + 16f * v * k, k * (7f + 9f * v), TnDust.WithAlpha(0.3f * (1f - v)));
            }
            for (int i = 0; i < (int)(8f * k); i++)
            {
                float v = a / (0.45f + 0.2f * Mathf.Abs(EfNoise(seed + i * 11)));
                if (v >= 1f)
                    continue;
                float far = k * (16f + 24f * Mathf.Abs(EfNoise(seed + i * 5))) * v, z = Mathf.Max(1f, o.z + k * 110f * v * (1f - v));
                EfBall(c + V2.FromAngle(i * 2.4f + seed) * far, z, (1.6f + 1.5f * Mathf.Abs(EfNoise(seed + i))) * (1f - 0.5f * v), i % 2 == 0 ? TnDirt : RootBark, 6);
            }
            EfEnd();
            TnLeaves(o, a, (int)(6f * k), k, seed);
        }

        /// A ring rolling out from a blow, `a` s ago.
        void TnWave(Vector3 o, float a, float r, bool glow)
        {
            float u = a / 0.42f, f = 1f - u;
            if (a < 0f || u >= 1f)
                return;
            V2 c = new V2(o.x, o.y);
            EfBegin(c, 6f);
            if (glow)
            {
                EfWave(c, r * KnUp(u), 20f * f + 2f, TnGreen.WithAlpha(0.45f * f));
                EfPuff(c, 8f, r * 0.6f, TnGreen.WithAlpha(0.35f * f * f));
            }
            else
            {
                EfWave(c, r * KnUp(u), 15f * f + 2f, TnGreen.WithAlpha(0.8f * f));
                EfWave(c, r * 0.96f * KnUp(u), 7f * f + 1f, Rgba.White.WithAlpha(0.75f * f));
            }
            EfEnd();
        }

        /// The air the sweep cuts.
        void TnSwathe(V2 c, float aim, float r, float now, bool glow)
        {
            const float from = TreantMotion.SweepFrom, to = TreantMotion.SweepTo + 0.03f;
            if (now < from || now > to + 0.12f)
                return;
            float end = Mathf.Min(now, to), fade = 1f - Mathf.Clamp01((now - to) / 0.12f);
            Vector3 was = Vector3.zero;
            EfBegin(c, 16f);
            for (int i = 0; i <= 12; i++)
            {
                float t = end - 0.009f * i, k = 1f - i / 12f;
                if (t < from)
                    break;
                Vector3 p = TnV(c + V2.FromAngle(aim + TreantMotion.SweepAt(t - 0.05f)) * r, 14f);
                Rgba ink = (glow ? TnGreen : TnGreen.Mix(Rgba.White, 0.4f)).WithAlpha((glow ? 0.3f : 0.6f) * k * fade);
                if (i > 0)
                    EfBar(was, p, (glow ? 18f : 7f) * k, (glow ? 18f : 7f) * k, ink, ink);
                was = p;
            }
            EfEnd();
        }
    }
}
