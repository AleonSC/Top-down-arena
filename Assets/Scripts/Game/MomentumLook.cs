using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The DPS passive's stacks (Momentum.cs) as a slipstream: one streak of light per stack circles the body, each at its own height,
    /// and unwinds into a long trail behind you as you run (a streak is where its head was over the last moments, so the trails
    /// follow the way you came). Each kill grows the next streak a third; all of them spin faster and reach further back with each stack, and
    /// at 5 their hearts burn white. The shown level eases toward the stacks plus the kills toward the next one (Player.MomentumShow).
    /// They gutter in the last second before the stacks age out, then thin away. Drawn with the player's auras (DrawPlayerAuras).
    public partial class ArenaApp
    {
        static readonly Rgba SlipEmber = new Rgba(1f, 0.42f, 0.16f), SlipHeat = new Rgba(1f, 0.62f, 0.3f), SlipWhite = new Rgba(1f, 0.93f, 0.84f);
        const int SlipJoints = 20;      // pieces to a streak
        const int SlipKept = 64;        // places kept of the way you came
        const float SlipGap = 1f / 90f; // seconds between them, at least (0.7 s of the way in all: more than the longest streak)
        const float SlipJump = 90f;     // px in one frame: you were moved, not running (a teleport), so the way starts anew

        class SlipView
        {
            public float Spin;  // how far round the streaks are (kept as a sum: the speed changes with the level)
            public readonly V2[] At = new V2[SlipKept];
            public readonly float[] T = new float[SlipKept];
            public int Next, Count;
            public V2 Last;
        }

        readonly Dictionary<int, SlipView> slipViews = new Dictionary<int, SlipView>();
        static readonly Vector3[] slipP = new Vector3[SlipJoints + 1], slipCam = new Vector3[SlipJoints + 1], slipSide = new Vector3[SlipJoints + 1];
        static readonly float[] slipW = new float[SlipJoints + 1];
        static readonly Rgba[] slipC = new Rgba[SlipJoints + 1];

        void DrawMomentum(Player p, float t)
        {
            // Ease the shown level toward the real one (stacks plus kills toward the next), so a streak grows with each
            // kill and they thin away when the stacks fade, never jumping a size.
            float goal = p.Downed ? 0f : Game.MomentumLevel(p);
            float rate = goal > p.MomentumShow ? 3f : 2f;
            p.MomentumShow += (goal - p.MomentumShow) * (1f - Mathf.Exp(-Time.deltaTime * rate));
            if (p.MomentumShow < 0.01f)
            {
                slipViews.Remove(p.Id);
                return;
            }
            float n = p.MomentumShow;  // 0 to MomentumMax, fractional
            float fade = Mathf.Clamp01(n * 1.5f);  // the first kill fades it in rather than popping
            if (p.MomentumT < 1f && goal > 0f)  // a soft gutter in the last second
                fade *= (0.55f + 0.45f * p.MomentumT) * (0.85f + 0.15f * Mathf.Sin(t * 22f));
            float turn = 4.5f + 0.7f * n;  // radians a second
            var v = SlipViewOf(p, t);
            v.Spin = MathX.Fmod(v.Spin + Time.deltaTime * turn, MathX.Tau);

            bool was = pvGlowNow;
            pvGlowNow = true;  // (3D: it adds its light)
            for (int i = 0; i < Game.MomentumMax; i++)
            {
                float s = Mathf.Clamp01(n - i);  // how far this streak has grown
                if (s <= 0.01f)
                    break;
                float start = v.Spin + i * 2f * MathX.Tau / Game.MomentumMax;  // (every other fifth: two streaks already sit across from each other)
                float span = 0.12f + 0.2f * s + 0.03f * n;  // seconds back to its tail
                float reach = p.Def.BodyR + 9f + 1.2f * i, z = 7f + 6f * i;
                for (int k = 0; k <= SlipJoints; k++)
                {
                    float u = (float)k / SlipJoints, ago = u * span, a = start - ago * turn, f = 1f - u;
                    V2 at = SlipWhere(v, p.Disp, t, ago) + V2.FromAngle(a) * (reach * (1f - 0.25f * u));
                    slipP[k] = new Vector3(at.X, at.Y, Mathf.Max(2f, z + 3f * Mathf.Sin(a + i)));
                    slipW[k] = (0.3f + 2.7f * f) * Mathf.Clamp01((k + 0.3f) / 3f);  // a pointed head, a long thin tail
                    slipC[k] = SlipHeat.Mix(SlipEmber, Mathf.Clamp01(u * 1.8f)).WithAlpha(Mathf.Pow(f, 1.3f) * fade * (0.4f + 0.6f * s));
                }
                SlipStreak(0.7f + 0.3f * Mathf.Clamp01(n - 4f));
            }
            pvGlowNow = was;
        }

        SlipView SlipViewOf(Player p, float t)
        {
            SlipView v;
            if (!slipViews.TryGetValue(p.Id, out v))
                slipViews[p.Id] = v = new SlipView { Spin = p.Id * 1.7f, Last = p.Disp };
            int newest = (v.Next + SlipKept - 1) % SlipKept;
            if (!p.Disp.CloserThan(v.Last, SlipJump) || v.Count > 0 && t < v.T[newest])
                v.Count = 0;
            v.Last = p.Disp;
            if (v.Count == 0 || t - v.T[newest] >= SlipGap)
            {
                v.At[v.Next] = p.Disp;
                v.T[v.Next] = t;
                v.Next = (v.Next + 1) % SlipKept;
                v.Count = Mathf.Min(SlipKept, v.Count + 1);
            }
            return v;
        }

        /// Where this screen drew the player `ago` seconds ago (the oldest place kept, past that).
        static V2 SlipWhere(SlipView v, V2 now, float t, float ago)
        {
            float want = t - ago, lt = t;
            V2 last = now;
            for (int i = 1; i <= v.Count; i++)
            {
                int j = (v.Next - i + SlipKept) % SlipKept;
                if (v.T[j] <= want)
                    return last + (v.At[j] - last) * Mathf.Clamp01((lt - want) / Mathf.Max(1e-4f, lt - v.T[j]));
                last = v.At[j];
                lt = v.T[j];
            }
            return last;
        }

        /// The streak along slipP: a wide ember glow, its own colour, and a thin white heart `hot` strong, each soft at its edges.
        void SlipStreak(float hot)
        {
            if (!Ef3D)  // (from above: plain strokes)
            {
                for (int i = 1; i <= SlipJoints; i++)
                {
                    V2 a = new V2(slipP[i - 1].x, slipP[i - 1].y), b = new V2(slipP[i].x, slipP[i].y);
                    float w = (slipW[i - 1] + slipW[i]) * 0.5f;
                    Rgba c = slipC[i];
                    Line(a, b, w * 2.6f, c.WithAlpha(c.A * 0.2f));
                    Line(a, b, w * 0.9f, c.Mix(SlipWhite, hot * c.A).WithAlpha(c.A * 0.9f));
                }
                return;
            }
            for (int i = 0; i <= SlipJoints; i++)  // each joint's way across, shared by the pieces on both sides of it, so there is no seam
            {
                slipCam[i] = EfCam(slipP[i]);
                Vector3 a = EfAcross(slipP[Mathf.Max(1, i)] - slipP[Mathf.Max(1, i) - 1]), b = i < SlipJoints ? EfAcross(slipP[i + 1] - slipP[i]) : a;
                slipSide[i] = (a + b).normalized * (slipW[i] * 0.5f);
            }
            for (int i = 1; i <= SlipJoints; i++)
            {
                EfSolidAt(new V2((slipP[i - 1].x + slipP[i].x) * 0.5f, (slipP[i - 1].y + slipP[i].y) * 0.5f));
                SlipPiece(i, 4.5f, 0.3f, 0f);
                SlipPiece(i, 1.9f, 0.9f, 0f);
                if (i <= SlipJoints * 2 / 3)  // (its tail is too faint for one)
                    SlipPiece(i, 0.9f, 0.9f * hot, 1f);
                EfSolidDone();
            }
        }

        void SlipPiece(int i, float wide, float alpha, float white)
        {
            Vector3 p = slipCam[i - 1], q = slipCam[i], hp = slipSide[i - 1] * wide, hq = slipSide[i] * wide;
            Rgba cp = slipC[i - 1].Mix(SlipWhite, white), cq = slipC[i].Mix(SlipWhite, white);
            Color mp = EfInk(cp.WithAlpha(slipC[i - 1].A * alpha)), mq = EfInk(cq.WithAlpha(slipC[i].A * alpha)), ep = EfInk(cp.WithAlpha(0f)), eq = EfInk(cq.WithAlpha(0f));
            EfQuadCam(p + hp, q + hq, q, p, ep, eq, mq, mp);
            EfQuadCam(p, q, q - hq, p - hp, mp, mq, eq, ep);
        }
    }
}
