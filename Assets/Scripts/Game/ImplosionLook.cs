using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Implosion's look (Core/Implosion.cs; preview `IMPLOSION=<s>` in Tools/Preview/ShotImplosion.cs): clicks build Collapse on an
    /// enemy (a blood thread from the hand, a five-part sigil, blood drawn out of it and orbiting, cracks, a dark core at the 4th; from
    /// the replicated Player.ClTarget/ClStage/ClT), the 5th click implodes it (FxKind.ImplosionBlast: the world darkens, it falls into a
    /// point, then a white flash, two shockwaves and shards), and the Alt, Hemorrhage, bursts its blood out as thorns (FxKind.Hemorrhage,
    /// the thorns' angles from Game.HemoSpikeAngle, as the host cut with).
    public partial class ArenaApp
    {
        const float ImplodeCollapse = Game.ImplodeFall;  // falling in, then the blast
        const float HemoSwell = 0.08f, HemoGrow = 0.07f, HemoHold = 0.4f, HemoTotal = Game.HemoFxTime;

        static readonly Rgba CollapsePale = new Rgba(1f, 0.78f, 0.82f);
        static readonly Rgba CollapseHot = new Rgba(1f, 0.24f, 0.34f);
        static readonly Rgba Void = new Rgba(0.02f, 0f, 0.02f);

        static float CollapseEase(float x) { x = MathX.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
        static float Hash(int i, float seed) => Game.HemoHash(i, seed);

        /// Under the enemies: the darkening, the event horizon and its spiral arms, the 4th stage's core, Hemorrhage's thorns.
        void DrawCollapseUnder(float t)
        {
            foreach (var pl in game.Players.Values)
            {
                if (pl.ClStage < 4 || !game.Enemies.TryGetValue(pl.ClTarget, out var e))
                    continue;
                float r = e.Def.Radius;
                SoftDot(e.Disp, r * 2.6f, Void, 0.75f);
                Arc(e.Disp, r * 1.9f + 1.5f * Mathf.Sin(t * 30f), 1.2f, CollapseHot.WithAlpha(0.35f), 28);
            }
            foreach (var im in FxOf(FxKind.ImplosionBlast))
            {
                if (im.Kind != FxKind.ImplosionBlast || im.T >= ImplodeCollapse)
                    continue;
                float k = im.T / ImplodeCollapse, ease = CollapseEase(k);
                SoftDot(im.Pos, 330f, Void, 0.25f + 0.5f * Mathf.Min(1f, k * 3f));  // the world darkens round it
                float R = MathX.Lerp(im.Radius + 40f, 14f, ease);
                SoftDot(im.Pos, R * 1.5f, new Rgba(0.25f, 0f, 0.06f), 0.7f);
                EfZone(im.Pos);
                for (int a = 0; a < 6; a++)  // spiral arms winding in
                {
                    V2 prev = im.Pos;
                    for (int s = 0; s <= 18; s++)
                    {
                        float u = s / 18f, ang = a * MathX.Tau / 6f + t * 6f + u * 3.2f, rr = R * 1.5f * (1f - u) + 4f;
                        V2 q = im.Pos + V2.FromAngle(ang) * rr;
                        EfUp(4f + 30f * u * u);  // (3D: up into its heart)
                        if (s > 0)
                            Line(prev, q, 2f * (1f - u) + 0.6f, CollapseHot.WithAlpha((0.25f + 0.35f * k) * (1f - u * 0.6f)));
                        prev = q;
                    }
                }
                if (Ef3D)
                    EfHoop(im.Pos, 18f, R, 2f + 3f * k, CollapseHot.WithAlpha(0.45f + 0.55f * k), 40);
                EfEnd();
                GlowArc(im.Pos, R, 2f + 3f * k, CollapseHot.WithAlpha(0.45f + 0.55f * k), 40);
            }
            foreach (var h in FxOf(FxKind.Hemorrhage))
                if (h.Kind == FxKind.Hemorrhage)
                    DrawHemorrhageThorns(h);
        }

        /// Over the enemies: threads, sigils, orbiting blood, cracks, the collapse's core and the blast.
        void DrawCollapseOver(float t)
        {
            foreach (var pl in game.Players.Values)
            {
                if (pl.ClStage <= 0 || pl.Downed || !game.Enemies.TryGetValue(pl.ClTarget, out var e))
                    continue;
                V2 hand = HmFrom(pl, 1, pl.Disp + V2.FromAngle(pl.Aim) * (pl.Def.BodyR + 8f), out float z);
                EfSlope(hand, z, e.Disp, EfHand);
                DrawCollapseThread(hand, e.Disp, pl.ClStage, pl.ClT, t, e.Id);
                EfLevel(EfHand);
                DrawCollapseSigil(e.Disp, e.Def.Radius, pl.ClStage, pl.ClT, t, e.Id);
            }
            foreach (var im in FxOf(FxKind.ImplosionBlast))
                if (im.Kind == FxKind.ImplosionBlast)
                    DrawImplosionCore(im, t);
            foreach (var h in FxOf(FxKind.Hemorrhage))
                if (h.Kind == FxKind.Hemorrhage && h.T < HemoSwell + 0.25f)  // the burst at the body
                {
                    float k = MathX.Clamp01((h.T - HemoSwell) / 0.25f);
                    if (h.T < HemoSwell)
                        GlowArc(h.Pos, h.Radius + 6f * (h.T / HemoSwell), 3f, CollapseHot.WithAlpha(0.9f), 24);
                    else
                    {
                        Arc(h.Pos, h.Radius + 70f * CollapseEase(k), 6f * (1f - k) + 1f, CollapseHot.WithAlpha(1f - k), 32);
                        GlowDisc(h.Pos, h.Radius * 2f, BloodRed, 0.8f * (1f - k));
                    }
                }
        }

        /// The blood thread from the open hand: it bows and writhes, thicker each click, flaring for a moment on a click,
        /// with drops riding it back to the hand.
        void DrawCollapseThread(V2 hand, V2 at, int stage, float since, float t, int seed)
        {
            V2 d = at - hand;
            float len = d.Length;
            if (len < 8f)
                return;
            V2 dir = d / len, side = dir.Orthogonal();
            float flare = MathX.Clamp01(1f - since / 0.3f);
            float bow = Mathf.Sin(t * 3f + seed) * 18f;
            float w = 1.2f + stage * 0.7f + 3f * flare;
            Rgba col = BloodRed.WithAlpha(0.35f + 0.1f * stage + 0.5f * flare);
            V2 prev = hand;
            const int segs = 22;
            for (int i = 1; i <= segs; i++)
            {
                float u = i / (float)segs;
                float wob = Mathf.Sin(u * MathX.Pi) * (bow + Mathf.Sin(u * 14f + t * 16f + seed) * (2f + 4f * flare));
                V2 q = hand + dir * (len * u) + side * wob;
                if (flare > 0f)
                    Line(prev, q, w + 6f, BloodRed.WithAlpha(0.18f * flare));
                Line(prev, q, w, col);
                if (flare > 0f)
                    Line(prev, q, w * 0.35f, CollapsePale.WithAlpha(0.9f * flare));
                prev = q;
            }
            for (int k = 0; k < 2 + stage; k++)
            {
                float u = MathX.Fmod(t * 1.6f + k / (2f + stage), 1f), back = 1f - u;
                float wob = Mathf.Sin(back * MathX.Pi) * bow;
                DrawDrop(hand + dir * (len * back) + side * wob, 1.6f + 0.3f * stage, -dir, CollapseHot.WithAlpha(0.9f * Mathf.Sin(u * MathX.Pi)));
            }
        }

        /// The Collapse sigil: five arcs round the enemy, lit one per click and spinning faster each, a gold ring for the time
        /// the stacks hold, blood drawn out of it orbiting in tighter, a red glow and cracks through its body.
        void DrawCollapseSigil(V2 at, float r, int stage, float since, float t, int seed)
        {
            int st = stage;
            float spin = t * (0.6f + st * 1.4f) + seed;
            float R = r + 15f;
            float squeeze = MathX.Clamp01(1f - since / 0.25f);
            // glow and cracks over the body
            SoftDot(at, r * 1.1f, CollapseHot, 0.12f + 0.12f * st + 0.3f * squeeze);
            for (int i = 0; i < st + (st >= 3 ? 2 : 0); i++)
            {
                float a = i * 2.3f + seed;
                V2 m = at + V2.FromAngle(a) * (r * 0.5f), tip = at + V2.FromAngle(a + 0.4f) * (r * 0.92f);
                Line(at, m, 1.4f, CollapseHot.WithAlpha(0.75f));
                Line(m, tip, 1.1f, CollapseHot.WithAlpha(0.6f));
            }
            // the hold
            float left = MathX.Clamp01(1f - since / Game.ClHold);
            IndClock(at, R + 8f, 1.6f, Rgba.Gold.WithAlpha(0.6f), left, 40);
            // the five arcs
            const float gap = 0.13f;
            for (int i = 0; i < 5; i++)
            {
                bool on = i < st, ready = st == 4 && i == 4;
                float a0 = spin + i * MathX.Tau / 5f + gap, sweep = MathX.Tau / 5f - 2f * gap;
                Rgba col = ready ? Rgba.Gold.WithAlpha(0.55f + 0.45f * Mathf.Sin(t * 14f)) : on ? CollapseHot : new Rgba(0.55f, 0.24f, 0.32f, 0.35f);
                if (on)
                {
                    Arc(at, R, 9f + 4f * squeeze, BloodRed.WithAlpha(0.18f), 8, a0, sweep);
                    Arc(at, R, 3.5f, col, 8, a0, sweep);
                }
                else
                    Arc(at, R, ready ? 3f : 1.6f, col, 8, a0, sweep);
                V2 mid = V2.FromAngle(a0 + sweep / 2f);
                Line(at + mid * (R - 5f), at + mid * (R + 5f), on ? 2f : 1.2f, col);
            }
            if (st >= 3)  // a dashed inner ring turning the other way
                for (int i = 0; i < 16; i += 2)
                    Arc(at, R - 8f, 1.3f, CollapsePale.WithAlpha(0.5f), 3, -spin * 1.7f + i * MathX.Tau / 16f, MathX.Tau / 32f);
            // orbiting blood
            int n = st * 6;
            float orbit = r + 32f - st * 4f;
            for (int i = 0; i < n; i++)
            {
                float h = Hash(i, seed), sp = 2f + h * 1.4f + st * 0.8f;
                float a = h * MathX.Tau + t * sp;
                float rr = orbit + (Hash(i + 50, seed) - 0.5f) * 10f;
                V2 p = at + new V2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * 0.9f);
                V2 tangent = new V2(-Mathf.Sin(a), Mathf.Cos(a));
                float s = 1.5f + h * 1.3f + st * 0.25f;
                Line(p, p - tangent * (s * 5f), s * 0.9f, BloodRed.WithAlpha(0.45f));
                DrawDrop(p, s, tangent, CollapseHot);
            }
        }

        /// Hemorrhage's thorns: each grows out of the enemy in a blink, holds, and sinks back.
        void DrawHemorrhageThorns(Effect h)
        {
            float a = h.T - HemoSwell;
            if (a <= 0f)
                return;
            float grow = CollapseEase(a / HemoGrow), fade = h.T > HemoSwell + HemoGrow + HemoHold ? MathX.Clamp01(1f - (h.T - HemoSwell - HemoGrow - HemoHold) / (HemoTotal - HemoSwell - HemoGrow - HemoHold)) : 1f;
            int spikes = Mathf.RoundToInt(h.Pos2.X);
            float seed = h.Pos2.Y;
            for (int i = 0; i < spikes; i++)
            {
                float ang = Game.HemoSpikeAngle(i, spikes, seed);
                float len = Game.HemoReach * Game.HemoSpikeLength(i, seed) * grow * fade;
                if (len < 3f)
                    continue;
                V2 dir = V2.FromAngle(ang), side = dir.Orthogonal();
                float w = 7f + 2f * Hash(i + 3, seed);
                if (Ef3D)  // (thorns of clotted blood, up and out of the body)
                {
                    V2 foot = h.Pos + dir * (h.Radius * 0.3f);
                    EfCrystal(EfV(foot, 12f), EfV(foot + dir * len, 14f + len * (0.16f + 0.3f * Hash(i + 9, seed))), w * 0.85f, BloodDark, BloodRed, 0.3f, 0.8f, 0.45f);
                    continue;
                }
                V2 b = h.Pos + dir * (h.Radius * 0.4f), tip = b + dir * len, bend = side * (w * 0.5f);
                V2 midL = b + dir * (len * 0.5f) + side * (w * 0.55f) + bend, midR = b + dir * (len * 0.5f) - side * (w * 0.45f) + bend;
                SoftLine(b, tip, w * 3.2f, BloodRed.WithAlpha(0.22f));
                Rgba baseCol = BloodDark, midCol = BloodRed, tipCol = new Rgba(1f, 0.6f, 0.66f);
                VTri(b + side * w, baseCol, midL, midCol, b, baseCol);
                VTri(b, baseCol, midL, midCol, midR, midCol);
                VTri(b, baseCol, midR, midCol, b - side * w, baseCol);
                VTri(midL, midCol, tip, tipCol, midR, midCol);
                Line(V2.Lerp(b, midL, 0.5f), tip, 1.1f, CollapsePale.WithAlpha(0.55f));  // the glint down one edge
            }
        }

        /// The collapse's point and, after it, the blast: a white flash, a white ring, a red ring past it, a gold one
        /// snapping back in, and shards flying out.
        void DrawImplosionCore(Effect im, float t)
        {
            if (im.T < ImplodeCollapse)
            {
                float k = im.T / ImplodeCollapse, ease = CollapseEase(k);
                // blood motes spiralling in
                for (int i = 0; i < 28; i++)
                {
                    float u = MathX.Fmod(k * 1.7f + Hash(i, 3f), 1f);
                    float ang = Hash(i, 7f) * MathX.Tau + u * 3f, rr = (230f * Hash(i, 5f) + 60f) * (1f - u * u);
                    V2 p = im.Pos + V2.FromAngle(ang) * rr, toward = (im.Pos - p).Normalized();
                    DrawDrop(p, 1.4f + 1.4f * Hash(i, 2f), toward, (i % 4 == 0 ? CollapsePale : CollapseHot).WithAlpha(Mathf.Sin(u * MathX.Pi)));
                }
                // the body falling in: a shrinking dark shape with a red rim, swallowing the enemy drawn under it
                float s = MathX.Lerp(1f, 0.1f, ease), br = 22f * s;
                SoftDot(im.Pos, 40f, Void, 0.9f * Mathf.Min(1f, k * 4f));
                Polygon(im.Pos, br, 6, k * 2.5f, new Rgba(0.16f, 0.02f, 0.05f));
                GlowArc(im.Pos, br, 2f, CollapseHot, 6);
                Circle(im.Pos, 3f + 7f * k, Void, 16);
                Arc(im.Pos, 3f + 7f * k, 1.5f, CollapsePale.WithAlpha(k), 16);
                return;
            }
            float g = (im.T - ImplodeCollapse) / (Game.ImplodeFxTime - ImplodeCollapse), e = CollapseEase(g);
            if (g < 0.35f)
                GlowDisc(im.Pos, 90f + 220f * (g / 0.35f), Rgba.White, (1f - g / 0.35f) * 0.95f);
            Arc(im.Pos, 10f + (im.Radius + 30f) * CollapseEase(g / 0.6f), 10f * (1f - Mathf.Min(1f, g / 0.6f)) + 0.5f, Rgba.White.WithAlpha(Mathf.Max(0f, 1f - g / 0.6f)), 48);
            Arc(im.Pos, 10f + im.Radius * 1.7f * e, 4f * (1f - g) + 0.5f, CollapseHot.WithAlpha(1f - g), 48);
            if (g < 0.4f)
                Arc(im.Pos, MathX.Lerp(im.Radius * 1.2f, 12f, g / 0.4f), 3f, Rgba.Gold.WithAlpha(1f - g / 0.4f), 40);
            for (int i = 0; i < 32; i++)
            {
                V2 dir = V2.FromAngle(Hash(i, 11f) * MathX.Tau);
                float d = 20f + (180f + 200f * Hash(i, 13f)) * e, l = 22f * (1f - g) + 2f;
                Rgba col = i % 4 == 0 ? Rgba.White : i % 4 == 1 ? Rgba.Gold : i % 4 == 2 ? CollapseHot : BloodRed;
                Line(im.Pos + dir * d, im.Pos + dir * (d + l), 3.2f * (1f - g) + 0.8f, col.WithAlpha(1f - g * g));
            }
            Circle(im.Pos, 10f * (1f - g), Void.WithAlpha(1f - g), 16);
        }
    }
}
