using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Spirit Chalk's ink (Docs/Mockups/totem-staff-rework.html, concept 5): a glowing line of pale ink with a bright head where
    /// it is being drawn; a closed loop turns gold and fills faintly; enemies held in by one wear a ring. Drawing only; what the
    /// ink does is in Chalk.cs (the host sends the dots in every snapshot).
    public partial class ArenaApp
    {
        static readonly Rgba InkCore = new Rgba(0.82f, 0.93f, 1f), InkGlow = new Rgba(0.45f, 0.7f, 1f), InkSealed = new Rgba(1f, 0.9f, 0.6f);
        readonly Dictionary<int, List<V2>> inkRings = new Dictionary<int, List<V2>>();
        static readonly Rgba FireOut = new Rgba(1f, 0.32f, 0.05f), FireMid = new Rgba(1f, 0.62f, 0.12f), FireIn = new Rgba(1f, 0.93f, 0.55f);

        struct InkVert { public V2 P; public float Fade; public bool Sealed; }
        readonly List<InkVert> inkRun = new List<InkVert>(), inkSmooth = new List<InkVert>();
        readonly Dictionary<int, int> inkLast = new Dictionary<int, int>();

        void DrawInk(float t)
        {
            var ink = game.Ink;
            if (ink.Count == 0)
                return;
            inkRings.Clear();
            inkLast.Clear();
            for (int k = 0; k < ink.Count; k++)
            {
                var d = ink[k];
                inkLast[d.Owner] = k;  // the newest dot of each drawer: the line their chalk is still on
                if (d.Pen == 0)
                    continue;
                List<V2> ring;
                if (!inkRings.TryGetValue(d.Pen, out ring))
                    inkRings[d.Pen] = ring = new List<V2>();
                ring.Add(d.Pos);
            }
            // A loop's inside, faintly, so you can see what it holds.
            foreach (var kv in inkRings)
            {
                var ring = kv.Value;
                if (ring.Count < 3)
                    continue;
                V2 c = V2.Zero;
                foreach (var q in ring)
                    c += q;
                c = c / ring.Count;
                SetColor(InkSealed.WithAlpha(0.09f + 0.03f * Mathf.Sin(t * 4f)));
                for (int k = 0; k < ring.Count; k++)
                    Tri(c, ring[k], ring[(k + 1) % ring.Count]);
            }
            // Each stroke is one smooth ribbon through its dots (a run of the same owner and stroke), growing out to the live chalk tip.
            int i = 0;
            while (i < ink.Count)
            {
                inkRun.Clear();
                int owner = ink[i].Owner, stroke = ink[i].Stroke, j = i;
                while (j < ink.Count && ink[j].Owner == owner && ink[j].Stroke == stroke && (j == i || ink[j - 1].Pos.DistanceTo(ink[j].Pos) < 40f))
                {
                    var d = ink[j];
                    inkRun.Add(new InkVert { P = d.Pos, Fade = Mathf.Min(Mathf.Clamp01(d.T / 0.8f), 0.12f + 0.88f * Mathf.Pow(Mathf.Clamp01(d.T / Game.ChalkLife), 2f)) * (0.93f + 0.07f * Mathf.Sin(t * 7f + d.Pos.X * 0.05f)), Sealed = d.Pen != 0 });
                    j++;
                }
                V2 tip;
                bool live = inkLast.ContainsKey(owner) && inkLast[owner] == j - 1 && game.InkTipDisp.TryGetValue(owner, out tip);
                if (live)
                {
                    game.InkTipDisp.TryGetValue(owner, out tip);
                    if (tip.DistanceTo(inkRun[inkRun.Count - 1].P) > 0.5f && tip.DistanceTo(inkRun[inkRun.Count - 1].P) < 60f)
                        inkRun.Add(new InkVert { P = tip, Fade = 1f, Sealed = false });
                }
                else if (inkRun.Count >= 3 && ink[i].Pen != 0 && ink[i].Pen == ink[j - 1].Pen && ink[i].Pos.DistanceTo(ink[j - 1].Pos) < 40f)
                    inkRun.Add(inkRun[0]);  // a sealed loop closes on itself
                Player who;
                game.Players.TryGetValue(owner, out who);
                DrawInkRun(inkRun, Game.ChalkDotR * 2f * (who != null ? Game.AreaMult(who) : 1f));
                i = j;
            }
            foreach (var kv in inkRings)
            {
                float since;
                if (kv.Value.Count >= 3 && game.InkLitAt.TryGetValue(kv.Key, out since))
                    DrawLitRing(kv.Value, t - since, t);
            }
            // Dust (look C, Docs/Mockups/chalk-fade.html): the older a dot, the more grains lift off it and drift. Stateless: each grain's
            // phase comes from the dot's position and the clock, so there is nothing to keep in sync.
            if (fxOn && !fxReduced)
                foreach (var d in ink)
                {
                    float f = Mathf.Clamp01(d.T / Game.ChalkLife);
                    if (f > 0.97f || d.T <= 0f)
                        continue;
                    float seed = d.Pos.X * 0.37f + d.Pos.Y * 1.13f;
                    for (int g = 0; g < 2; g++)
                    {
                        if (Hash01(seed + g * 5.3f) > (1f - f) * 0.9f)
                            continue;
                        float age = Mathf.Repeat(t * 0.7f + Hash01(seed + g * 9.1f), 1f);
                        V2 at = d.Pos + new V2(Hash01(seed + g) * 10f - 5f + age * (14f + Hash01(seed + 2f) * 18f), Hash01(seed + 4f + g) * 10f - 5f - age * (10f + Hash01(seed + 6f) * 18f));
                        Circle(at, 1.3f, new Rgba(0.8f, 0.9f, 1f, 0.7f * (1f - age)), 6);
                    }
                }
            // The chalk itself, where a line is being drawn.
            foreach (var kv in game.InkTipDisp)
            {
                Circle(kv.Value, 11f, new Rgba(0.85f, 0.95f, 1f, 0.28f), 14);
                Circle(kv.Value, 4f, Rgba.White, 10);
            }
        }

        /// One stroke as a ribbon: a soft glow, a body, and a bright thread, joined with no seams (one strip, colour per vertex).
        void DrawInkRun(List<InkVert> run, float width)
        {
            if (run.Count == 0)
                return;
            if (run.Count == 1)
            {
                var only = run[0];
                Circle(only.P, width * 0.5f + 5f, (only.Sealed ? InkSealed : InkGlow).WithAlpha(0.12f * only.Fade), 14);
                Circle(only.P, width * 0.35f, (only.Sealed ? InkSealed : InkCore).WithAlpha(0.6f * only.Fade), 12);
                return;
            }
            // Curve through the dots (Catmull-Rom, three steps a gap) so a circle is a circle and not a polygon.
            inkSmooth.Clear();
            int n = run.Count;
            for (int k = 0; k < n - 1; k++)
            {
                V2 p0 = run[Mathf.Max(k - 1, 0)].P, p1 = run[k].P, p2 = run[k + 1].P, p3 = run[Mathf.Min(k + 2, n - 1)].P;
                for (int step = 0; step < 3; step++)
                {
                    float u = step / 3f, u2 = u * u, u3 = u2 * u;
                    V2 at = (p1 * 2f + (p2 - p0) * u + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * u2 + (p1 * 3f - p0 - p2 * 3f + p3) * u3) * 0.5f;
                    inkSmooth.Add(new InkVert { P = at, Fade = Mathf.Lerp(run[k].Fade, run[k + 1].Fade, u), Sealed = u < 0.5f ? run[k].Sealed : run[k + 1].Sealed });
                }
            }
            inkSmooth.Add(run[n - 1]);
            InkRibbon(inkSmooth, width * 0.5f + 6f, InkGlow, new Rgba(1f, 0.78f, 0.35f), 0.17f, true);
            InkRibbon(inkSmooth, width * 0.36f, InkCore, InkSealed, 0.6f, false);
            InkRibbon(inkSmooth, 1.1f, Rgba.White, Rgba.White, 0.9f, false);
            var a = inkSmooth[0]; var z = inkSmooth[inkSmooth.Count - 1];
            Circle(a.P, width * 0.36f, (a.Sealed ? InkSealed : InkCore).WithAlpha(0.6f * a.Fade), 10);
            Circle(z.P, width * 0.36f, (z.Sealed ? InkSealed : InkCore).WithAlpha(0.6f * z.Fade), 10);
        }

        static V2 InkTangent(List<InkVert> v, int j)
        {
            V2 d = v[Mathf.Min(j + 1, v.Count - 1)].P - v[Mathf.Max(j - 1, 0)].P;
            return d.Length < 0.001f ? new V2(1f, 0f) : d.Normalized();
        }

        /// A strip along the run, `half` either side. soft: bright in the middle and clear at the edges (the glow).
        void InkRibbon(List<InkVert> v, float half, Rgba pale, Rgba gold, float alpha, bool soft)
        {
            for (int j = 0; j + 1 < v.Count; j++)
            {
                V2 a = v[j].P, b = v[j + 1].P, na = InkTangent(v, j).Orthogonal() * half, nb = InkTangent(v, j + 1).Orthogonal() * half;
                Rgba ca = (v[j].Sealed ? gold : pale).WithAlpha(alpha * v[j].Fade), cb = (v[j + 1].Sealed ? gold : pale).WithAlpha(alpha * v[j + 1].Fade);
                if (soft)
                {
                    Rgba ea = ca.WithAlpha(0f), eb = cb.WithAlpha(0f);
                    VTri(a, ca, a + na, ea, b, cb); VTri(a + na, ea, b + nb, eb, b, cb);
                    VTri(a, ca, a - na, ea, b, cb); VTri(a - na, ea, b - nb, eb, b, cb);
                }
                else
                {
                    VTri(a + na, ca, a - na, ca, b + nb, cb);
                    VTri(a - na, ca, b - nb, cb, b + nb, cb);
                }
            }
        }

        /// A loop set alight: an orange wash inside, and an ember glow with a flame every other dot round its ring. It flares up over 0.25 s.
        void DrawLitRing(List<V2> ring, float age, float t)
        {
            float ramp = Mathf.Clamp01(age / 0.25f);
            int n = ring.Count;
            V2 c = V2.Zero;
            foreach (var q in ring)
                c += q;
            c = c / n;
            SetColor(FireOut.WithAlpha(0.1f * ramp));
            for (int k = 0; k < n; k++)
                Tri(c, ring[k], ring[(k + 1) % n]);
            for (int k = 0; k < n; k++)
            {
                V2 p = ring[k];
                Circle(p, 13f, FireOut.WithAlpha(0.3f * ramp), 10);
                Circle(p, 6f, FireMid.WithAlpha(0.7f * ramp), 8);
                if (k % 2 == 0)
                    DrawFlame(p, ((p - c).Normalized() * 0.25f + new V2(0f, -1f)).Normalized(), 19f + 8f * Hash01(k * 1.7f), 5f, k * 2.3f, t, ramp);
            }
        }

        /// One flame tongue: red outside, orange, a pale core; it sways and flickers.
        void DrawFlame(V2 b, V2 up, float h, float w, float seed, float t, float a)
        {
            if (a <= 0.01f)
                return;
            float fl = 0.75f + 0.25f * Mathf.Sin(t * 11f + seed * 2f);
            bool own = EfUpright(b);  // (the 3D view: it stands)
            V2 side = up.Orthogonal();
            V2 tip = b + up * h * fl + side * Mathf.Sin(t * 8f + seed) * w * 0.5f;
            VTri(b - side * w, FireOut.WithAlpha(0.8f * a), b + side * w, FireOut.WithAlpha(0.8f * a), tip, FireOut.WithAlpha(0f));
            V2 tip2 = b + (tip - b) * 0.62f, tip3 = b + (tip - b) * 0.34f;
            VTri(b - side * w * 0.55f, FireMid.WithAlpha(0.95f * a), b + side * w * 0.55f, FireMid.WithAlpha(0.95f * a), tip2, FireMid.WithAlpha(0f));
            VTri(b - side * w * 0.3f, FireIn.WithAlpha(a), b + side * w * 0.3f, FireIn.WithAlpha(a), tip3, FireIn.WithAlpha(0f));
            EfUprightDone(own);
        }

        /// A ring of flames round an enemy burning inside a loop.
        void DrawPennedFire(Enemy e, float t)
        {
            float r = e.Radius;
            Circle(e.Disp, r + 14f, FireOut.WithAlpha(0.16f), 18);
            Circle(e.Disp, r + 5f, FireMid.WithAlpha(0.18f), 16);
            for (int k = 0; k < 6; k++)
            {
                V2 u = V2.FromAngle(k * MathX.Tau / 6f + e.Id * 1.7f);
                DrawFlame(e.Disp + u * (r * 0.7f), (u * 0.35f + new V2(0f, -1f)).Normalized(), (r + 8f) * 1.35f, 5.5f, e.Id * 1.7f + k * 3.1f, t, 1f);
            }
        }

        /// A ring and four turning ticks round each enemy a loop is holding.
        void DrawPennedMarks(float t)
        {
            foreach (var e in game.Enemies.Values)
            {
                if (!e.Penned || e.Hp <= 0f)
                    continue;
                float r = e.Radius + 8f;
                if (e.Burning)
                    DrawPennedFire(e, t);
                Arc(e.Disp, r, 2f, InkSealed.WithAlpha(0.8f), 24);
                for (int k = 0; k < 4; k++)
                {
                    float a = t * 1.5f + k * MathX.Pi / 2f;
                    V2 u = V2.FromAngle(a);
                    Line(e.Disp + u * (r - 3f), e.Disp + u * (r + 4f), 2f, InkSealed.WithAlpha(0.9f));
                }
            }
        }
    }
}
