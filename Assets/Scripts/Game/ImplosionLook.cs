using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The reworked Implosion's look (proposal; previews `IMPLOSION=<s>` in Tools/Preview/ShotImplosion.cs):
    /// clicks build Collapse on an enemy (a blood thread from the hand, a five-part sigil, blood drawn out of it and orbiting,
    /// cracks, a dark core at the 4th), the 5th click implodes it (the world darkens, it falls into a point, then a white
    /// flash, two shockwaves and shards), and the Alt, Hemorrhage, bursts its blood out as thorns. Nothing in the game feeds
    /// these lists yet: the preview fills them; the weapon will from the snapshot.
    public partial class ArenaApp
    {
        /// One enemy's Collapse as this screen sees it.
        internal sealed class CollapseSeen
        {
            public int Stage;           // 0-4 clicks landed
            public float Since;         // seconds since the last click
            public float Hold = 1.5f;   // how long the stacks hold before they start to drop
        }

        internal sealed class ImplosionSeen { public V2 At; public float R, Age; }
        internal sealed class HemorrhageSeen { public int EnemyId; public V2 At; public float BodyR, Age, Seed; public int Spikes; }

        internal readonly Dictionary<int, CollapseSeen> collapseSeen = new Dictionary<int, CollapseSeen>();
        internal readonly List<ImplosionSeen> implosionsSeen = new List<ImplosionSeen>();
        internal readonly List<HemorrhageSeen> hemorrhagesSeen = new List<HemorrhageSeen>();

        internal const float ImplodeCollapse = 0.45f, ImplodeTotal = 1.05f;  // falling in, then the blast
        internal const float HemoSwell = 0.08f, HemoGrow = 0.07f, HemoHold = 0.4f, HemoTotal = 0.78f;
        internal const float HemoReach = 160f;

        static readonly Rgba CollapsePale = new Rgba(1f, 0.78f, 0.82f);
        static readonly Rgba CollapseHot = new Rgba(1f, 0.24f, 0.34f);
        static readonly Rgba Void = new Rgba(0.02f, 0f, 0.02f);

        static float CollapseEase(float x) { x = MathX.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
        static float Hash(int i, float seed) { float v = Mathf.Sin(i * 12.9898f + seed * 78.233f) * 43758.547f; return v - Mathf.Floor(v); }

        /// Under the enemies: the darkening, the event horizon and its spiral arms, the 4th stage's core, Hemorrhage's thorns.
        void DrawCollapseUnder(float t)
        {
            foreach (var kv in collapseSeen)
            {
                if (kv.Value.Stage < 4 || !game.Enemies.TryGetValue(kv.Key, out var e))
                    continue;
                float r = e.Def.Radius;
                SoftDot(e.Disp, r * 2.6f, Void, 0.75f);
                Arc(e.Disp, r * 1.9f + 1.5f * Mathf.Sin(t * 30f), 1.2f, CollapseHot.WithAlpha(0.35f), 28);
            }
            foreach (var im in implosionsSeen)
            {
                if (im.Age >= ImplodeCollapse)
                    continue;
                float k = im.Age / ImplodeCollapse, ease = CollapseEase(k);
                SoftDot(im.At, 330f, Void, 0.25f + 0.5f * Mathf.Min(1f, k * 3f));  // the world darkens round it
                float R = MathX.Lerp(im.R + 40f, 14f, ease);
                SoftDot(im.At, R * 1.5f, new Rgba(0.25f, 0f, 0.06f), 0.7f);
                for (int a = 0; a < 6; a++)  // spiral arms winding in
                {
                    V2 prev = im.At;
                    for (int s = 0; s <= 18; s++)
                    {
                        float u = s / 18f, ang = a * MathX.Tau / 6f + t * 6f + u * 3.2f, rr = R * 1.5f * (1f - u) + 4f;
                        V2 q = im.At + V2.FromAngle(ang) * rr;
                        if (s > 0)
                            Line(prev, q, 2f * (1f - u) + 0.6f, CollapseHot.WithAlpha((0.25f + 0.35f * k) * (1f - u * 0.6f)));
                        prev = q;
                    }
                }
                GlowArc(im.At, R, 2f + 3f * k, CollapseHot.WithAlpha(0.45f + 0.55f * k), 40);
            }
            foreach (var h in hemorrhagesSeen)
                DrawHemorrhageThorns(h);
        }

        /// Over the enemies: threads, sigils, orbiting blood, cracks, the collapse's core and the blast.
        void DrawCollapseOver(float t)
        {
            var me = game.Me;
            foreach (var kv in collapseSeen)
            {
                var c = kv.Value;
                if (c.Stage <= 0 || !game.Enemies.TryGetValue(kv.Key, out var e))
                    continue;
                if (me != null && !me.Downed)
                    DrawCollapseThread(me.Disp + V2.FromAngle(me.Aim) * (me.Def.BodyR + 8f), e.Disp, c, t, kv.Key);
                DrawCollapseSigil(e.Disp, e.Def.Radius, c, t, kv.Key);
            }
            foreach (var im in implosionsSeen)
                DrawImplosionCore(im, t);
            foreach (var h in hemorrhagesSeen)
                if (h.Age < HemoSwell + 0.25f)  // the burst at the body
                {
                    float k = MathX.Clamp01((h.Age - HemoSwell) / 0.25f);
                    if (h.Age < HemoSwell)
                        GlowArc(h.At, h.BodyR + 6f * (h.Age / HemoSwell), 3f, CollapseHot.WithAlpha(0.9f), 24);
                    else
                    {
                        Arc(h.At, h.BodyR + 70f * CollapseEase(k), 6f * (1f - k) + 1f, CollapseHot.WithAlpha(1f - k), 32);
                        GlowDisc(h.At, h.BodyR * 2f, BloodRed, 0.8f * (1f - k));
                    }
                }
        }

        /// The blood thread from the open hand: it bows and writhes, thicker each click, flaring for a moment on a click,
        /// with drops riding it back to the hand.
        void DrawCollapseThread(V2 hand, V2 at, CollapseSeen c, float t, int seed)
        {
            V2 d = at - hand;
            float len = d.Length;
            if (len < 8f)
                return;
            V2 dir = d / len, side = dir.Orthogonal();
            float flare = MathX.Clamp01(1f - c.Since / 0.3f);
            float bow = Mathf.Sin(t * 3f + seed) * 18f;
            float w = 1.2f + c.Stage * 0.7f + 3f * flare;
            Rgba col = BloodRed.WithAlpha(0.35f + 0.1f * c.Stage + 0.5f * flare);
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
            for (int k = 0; k < 2 + c.Stage; k++)
            {
                float u = MathX.Fmod(t * 1.6f + k / (2f + c.Stage), 1f), back = 1f - u;
                float wob = Mathf.Sin(back * MathX.Pi) * bow;
                DrawDrop(hand + dir * (len * back) + side * wob, 1.6f + 0.3f * c.Stage, -dir, CollapseHot.WithAlpha(0.9f * Mathf.Sin(u * MathX.Pi)));
            }
        }

        /// The Collapse sigil: five arcs round the enemy, lit one per click and spinning faster each, a gold ring for the time
        /// the stacks hold, blood drawn out of it orbiting in tighter, a red glow and cracks through its body.
        void DrawCollapseSigil(V2 at, float r, CollapseSeen c, float t, int seed)
        {
            int st = c.Stage;
            float spin = t * (0.6f + st * 1.4f) + seed;
            float R = r + 15f;
            float squeeze = MathX.Clamp01(1f - c.Since / 0.25f);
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
            float left = MathX.Clamp01(1f - c.Since / c.Hold);
            Arc(at, R + 8f, 1.6f, Rgba.Gold.WithAlpha(0.6f), 40, -MathX.Pi / 2f, MathX.Tau * left);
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
        void DrawHemorrhageThorns(HemorrhageSeen h)
        {
            float a = h.Age - HemoSwell;
            if (a <= 0f)
                return;
            float grow = CollapseEase(a / HemoGrow), fade = h.Age > HemoSwell + HemoGrow + HemoHold ? MathX.Clamp01(1f - (h.Age - HemoSwell - HemoGrow - HemoHold) / (HemoTotal - HemoSwell - HemoGrow - HemoHold)) : 1f;
            for (int i = 0; i < h.Spikes; i++)
            {
                float ang = h.Seed + i * MathX.Tau / h.Spikes + (Hash(i, h.Seed) - 0.5f) * 0.24f;
                float len = HemoReach * (i % 2 == 1 ? 0.8f : 1f) * (0.85f + 0.15f * Hash(i + 9, h.Seed)) * grow * fade;
                if (len < 3f)
                    continue;
                V2 dir = V2.FromAngle(ang), side = dir.Orthogonal();
                float w = 7f + 2f * Hash(i + 3, h.Seed);
                V2 b = h.At + dir * (h.BodyR * 0.4f), tip = b + dir * len, bend = side * (w * 0.5f);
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
        void DrawImplosionCore(ImplosionSeen im, float t)
        {
            if (im.Age < ImplodeCollapse)
            {
                float k = im.Age / ImplodeCollapse, ease = CollapseEase(k);
                // blood motes spiralling in
                for (int i = 0; i < 28; i++)
                {
                    float u = MathX.Fmod(k * 1.7f + Hash(i, 3f), 1f);
                    float ang = Hash(i, 7f) * MathX.Tau + u * 3f, rr = (230f * Hash(i, 5f) + 60f) * (1f - u * u);
                    V2 p = im.At + V2.FromAngle(ang) * rr, toward = (im.At - p).Normalized();
                    DrawDrop(p, 1.4f + 1.4f * Hash(i, 2f), toward, (i % 4 == 0 ? CollapsePale : CollapseHot).WithAlpha(Mathf.Sin(u * MathX.Pi)));
                }
                // the body falling in: a shrinking dark shape with a red rim, swallowing the enemy drawn under it
                float s = MathX.Lerp(1f, 0.1f, ease), br = 22f * s;
                SoftDot(im.At, 40f, Void, 0.9f * Mathf.Min(1f, k * 4f));
                Polygon(im.At, br, 6, k * 2.5f, new Rgba(0.16f, 0.02f, 0.05f));
                GlowArc(im.At, br, 2f, CollapseHot, 6);
                Circle(im.At, 3f + 7f * k, Void, 16);
                Arc(im.At, 3f + 7f * k, 1.5f, CollapsePale.WithAlpha(k), 16);
                return;
            }
            float g = (im.Age - ImplodeCollapse) / (ImplodeTotal - ImplodeCollapse), e = CollapseEase(g);
            if (g < 0.35f)
                GlowDisc(im.At, 90f + 220f * (g / 0.35f), Rgba.White, (1f - g / 0.35f) * 0.95f);
            Arc(im.At, 10f + (im.R + 30f) * CollapseEase(g / 0.6f), 10f * (1f - Mathf.Min(1f, g / 0.6f)) + 0.5f, Rgba.White.WithAlpha(Mathf.Max(0f, 1f - g / 0.6f)), 48);
            Arc(im.At, 10f + im.R * 1.7f * e, 4f * (1f - g) + 0.5f, CollapseHot.WithAlpha(1f - g), 48);
            if (g < 0.4f)
                Arc(im.At, MathX.Lerp(im.R * 1.2f, 12f, g / 0.4f), 3f, Rgba.Gold.WithAlpha(1f - g / 0.4f), 40);
            for (int i = 0; i < 32; i++)
            {
                V2 dir = V2.FromAngle(Hash(i, 11f) * MathX.Tau);
                float d = 20f + (180f + 200f * Hash(i, 13f)) * e, l = 22f * (1f - g) + 2f;
                Rgba col = i % 4 == 0 ? Rgba.White : i % 4 == 1 ? Rgba.Gold : i % 4 == 2 ? CollapseHot : BloodRed;
                Line(im.At + dir * d, im.At + dir * (d + l), 3.2f * (1f - g) + 0.8f, col.WithAlpha(1f - g * g));
            }
            Circle(im.At, 10f * (1f - g), Void.WithAlpha(1f - g), 16);
        }
    }
}
