using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The circle of wireframe on the floor round you in the 3D view (Docs/Views.md "The sector crashes"), as wide as a wall in front of you opens to
    /// its wireframe (PvGlitch in Resources/Shaders/View.cginc), so the two make one bubble that goes where you go. Only yours, only on your screen.
    public partial class ArenaApp
    {
        const float ArRoundR = 58f, ArRoundRow = 5f;   // (as wide as the walls open: PvGlitch in View.cginc)
        readonly List<PvRect> arRoundOn = new List<PvRect>();  // the floors round you, as they're drawn this frame
        V2 arRoundFirst, arRoundStep, arRoundAt, arRoundWay;   // a corner of the squares you stand on, and their size; where you were; which way you go
        float arRoundUp, arRoundWalk;  // 0..1: it is there; you're walking

        /// A floor is being drawn: kept if it reaches the circle.
        void ArRoundFloor(V2 lo, V2 hi, V2 first)
        {
            var me = game.Me;
            if (me == null)
                return;
            V2 p = me.Disp;
            if (p.X + ArRoundR < lo.X || p.X - ArRoundR > hi.X || p.Y + ArRoundR < lo.Y || p.Y - ArRoundR > hi.Y)
                return;
            arRoundOn.Add(new PvRect(lo.X, lo.Y, hi.X, hi.Y));
            if (p.X >= lo.X && p.X <= hi.X && p.Y >= lo.Y && p.Y <= hi.Y) { arRoundFirst = first; arRoundStep = new V2(FloorStep, FloorStepY); }
        }

        /// The floor round you as its wireframe, over the floor and under all that lies on it. It stands still while you do; as you walk its rows slip and its rim breaks up.
        void ArRound()
        {
            var me = game.Me;
            if (me != null && arRoundOn.Count > 0 && !game.ShowcaseMode)
                ArRoundDraw(me);
            arRoundOn.Clear();
        }

        void ArRoundDraw(Player me)
        {
            float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.1f);
            V2 at = me.Disp, moved = at - arRoundAt;
            arRoundAt = at;
            bool jumped = moved.Length > 120f;
            arRoundUp = me.Downed ? Mathf.Max(0f, arRoundUp - dt * 4f) : jumped ? 0.2f : Mathf.Min(1f, arRoundUp + dt * 4f);
            arRoundWalk += ((jumped || arCalm ? 0f : Mathf.Clamp01(moved.Length / dt / 200f)) - arRoundWalk) * Mathf.Clamp01(dt * 9f);
            if (moved.Length > 0.05f && !jumped)
                arRoundWay = (arRoundWay + (moved.Normalized() - arRoundWay) * Mathf.Clamp01(dt * 10f));
            if (arRoundUp <= 0f)
                return;
            float r = ArRoundR * (0.55f + 0.45f * ArSmooth(0f, 1f, arRoundUp)), sx = arRoundStep.X * 0.5f, sy = arRoundStep.Y * 0.5f, beat = Mathf.Floor(Time.time * 14f);
            Color dark = new Color(0.03f, 0.055f, 0.08f, 0.6f * arRoundUp), line = ArGlass.WithAlpha(0.32f * arRoundUp), thin = ArGlass.WithAlpha(0.12f * arRoundUp);
            int n = Mathf.CeilToInt(2f * r / ArRoundRow);
            for (int i = 0; i < n; i++)
            {
                float d0 = -r + 2f * r * i / n, d1 = -r + 2f * r * (i + 1) / n, h0 = Mathf.Sqrt(Mathf.Max(0f, r * r - d0 * d0)), h1 = Mathf.Sqrt(Mathf.Max(0f, r * r - d1 * d1));
                float d = ArDice(i * 17f, beat, 151), slip = d < 0.13f * arRoundWalk ? (ArDice(i * 5f, beat, 153) - 0.5f) * 34f : 0f;
                float y0 = at.Y + d0, y1 = at.Y + d1, x = at.X + slip;
                ArRoundBit(x - h0, x + h0, x - h1, x + h1, y0, y1, dark);
                bool was = ArGlow();
                float hm = (h0 + h1) * 0.5f;
                for (int k = Mathf.CeilToInt((at.X - hm - arRoundFirst.X) / sx); arRoundFirst.X + k * sx < at.X + hm; k++)
                {
                    float gx = arRoundFirst.X + k * sx + slip;
                    ArRoundBit(gx - 0.6f, gx + 0.6f, gx - 0.6f, gx + 0.6f, y0, y1, line);
                }
                float up0 = (y0 - arRoundFirst.Y) / sy * sx, up1 = (y1 - arRoundFirst.Y) / sy * sx, upm = (up0 + up1) * 0.5f;  // (the squares' diagonals: x + up is a whole number of squares along)
                for (int k = Mathf.CeilToInt((at.X - hm - arRoundFirst.X + upm) / sx); arRoundFirst.X + k * sx - upm < at.X + hm; k++)
                {
                    float gx = arRoundFirst.X + k * sx + slip;
                    ArRoundBit(gx - up0 - 0.6f, gx - up0 + 0.6f, gx - up1 - 0.6f, gx - up1 + 0.6f, y0, y1, thin);
                }
                float gy = arRoundFirst.Y + Mathf.Ceil((y0 - arRoundFirst.Y) / sy) * sy;
                if (gy < y1)
                    ArRoundBit(x - hm, x + hm, x - hm, x + hm, gy - 0.6f, gy + 0.6f, line);
                if (slip != 0f)
                {
                    float s = Mathf.Sign(slip);  // (its two colours part where it slipped)
                    ArRoundBit(x + s * hm - 7f, x + s * hm + 7f, x + s * hm - 7f, x + s * hm + 7f, y0, y1, (d < 0.06f ? ArFringe : ArGlass).WithAlpha(0.32f * arRoundUp));
                }
                pvGlowNow = was;
            }
            if (arRoundWalk > 0.05f)
                ArRoundRim(at - arRoundWay * (5f * arRoundWalk), r, ArFringe.WithAlpha(0.32f * arRoundWalk * arRoundUp), beat, 0.35f);
            ArRoundRim(at, r, ArGlass.WithAlpha(0.6f * arRoundUp), beat, 0.22f * arRoundWalk);
        }

        /// A row of the circle, x0..x1 at y0 and x2..x3 at y1, where there is floor.
        void ArRoundBit(float x0, float x1, float x2, float x3, float y0, float y1, Color c)
        {
            foreach (var f in arRoundOn)
            {
                float a = Mathf.Max(y0, f.Y0), b = Mathf.Min(y1, f.Y1);
                if (b <= a || Mathf.Max(x1, x3) <= f.X0 || Mathf.Min(x0, x2) >= f.X1)
                    continue;
                ArTri2(PvToCam(Mathf.Clamp(x2, f.X0, f.X1), b, 0f), PvToCam(Mathf.Clamp(x3, f.X0, f.X1), b, 0f), PvToCam(Mathf.Clamp(x1, f.X0, f.X1), a, 0f), PvToCam(Mathf.Clamp(x0, f.X0, f.X1), a, 0f), c);
            }
        }

        /// Its rim; `gone`: how much of it is missing.
        void ArRoundRim(V2 at, float r, Color c, float beat, float gone)
        {
            const int n = 48;
            bool was = ArGlow();
            for (int i = 0; i < n; i++)
            {
                if (ArDice(i / 3 * 13f, beat, 157) < gone)
                    continue;
                V2 a = V2.FromAngle(MathX.Tau * i / n), b = V2.FromAngle(MathX.Tau * (i + 1) / n), m = at + (a + b) * (0.5f * r);
                bool on = false;
                foreach (var f in arRoundOn)
                    on |= m.X >= f.X0 && m.X <= f.X1 && m.Y >= f.Y0 && m.Y <= f.Y1;
                if (!on)
                    continue;
                V2 a0 = at + a * (r - 0.9f), b0 = at + b * (r - 0.9f), a1 = at + a * (r + 0.9f), b1 = at + b * (r + 0.9f);
                ArTri2(PvToCam(a0.X, a0.Y, 0f), PvToCam(b0.X, b0.Y, 0f), PvToCam(b1.X, b1.Y, 0f), PvToCam(a1.X, a1.Y, 0f), c);
            }
            pvGlowNow = was;
        }
    }
}
