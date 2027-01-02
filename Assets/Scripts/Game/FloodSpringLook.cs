using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Flood in the 3D view: the Wellspring (Docs/FloodRework.md; the rules and times: Core/Flood.cs; the other views, the sounds: FloodLook.cs; the cast: SpellClips.cs).
    ///   - The blow: a splash under the fists, cracks run out through the floor (WsCracks), pieces of it fly up (WsChunks).
    ///   - The jets (WsBurst) burst up through them as the water's front goes by, and one under everyone it throws up.
    ///   - The pool (WsWater): a lit, see-through surface WsDeep px over the floor, with foam on it (WsWeb); whoever wades stands in it. Five springs stay in it.
    ///   - It drains into the cracks, which shut on the last of it.
    /// Each flood is a VbShow in water (BloodBlastFxLook.cs), laid out by WsStart when the blow lands. DrawFlood draws the floor under it (WsFloor). Nothing is sent: it
    /// runs on a clock of its own, held to the zone's. A crowd gets plainer jets, and so do reduced effects.
    public partial class ArenaApp
    {
        sealed class WsPool
        {
            public Zone Z;
            public VbShow Show;
            public Vector3[] Jets;  // x, y from the middle; z: how high
            public float Seen;      // when its zone was last drawn
            public int Ups;
            public readonly HashSet<int> Up = new HashSet<int>();
        }

        readonly Dictionary<int, WsPool> wsPools = new Dictionary<int, WsPool>();
        readonly List<int> wsGone = new List<int>();

        static readonly Rgba WsMid = new Rgba(0.04f, 0.45f, 0.64f), WsFoam = new Rgba(0.93f, 1f, 1f), WsStone = new Rgba(0.30f, 0.32f, 0.38f);
        const float WsDeep = 8f;                          // px
        const int WsCrackN = 9, WsSprings = 5, WsMany = 6;  // (from WsMany enemies thrown on, plainer jets)
        static readonly int[] WsStay = { 0, 6, 8, 10, 3 };  // the jets that go on as springs

        /// The floor pass (DrawFlood).
        void WsFloor(Zone z)
        {
            float age = Game.FloodAge(z), now = KtClock;
            if (age < Game.FloodLead)
                return;
            int key = unchecked(z.Id + pwSalt);
            if (!wsPools.TryGetValue(key, out var ws) || ws.Z != z || Mathf.Abs(now - ws.Seen) > 1f)
            {
                wsGone.Clear();
                foreach (var k in wsPools)
                    if (k.Key == key || Mathf.Abs(now - k.Value.Seen) > 20f)
                        wsGone.Add(k.Key);
                foreach (int k in wsGone)
                {
                    wsPools[k].Show.End = -1f;
                    wsPools.Remove(k);
                }
                wsPools[key] = ws = new WsPool { Z = z };
                WsStart(ws, age);
            }
            ws.Seen = now;
            if (Mathf.Abs(now - ws.Show.At - age) > 0.12f)
                ws.Show.At = now - age;
            vbT = age = now - ws.Show.At;
            VbDye(true);
            WsUps(ws, age);
            WsCracks(z, age);
            float reach = z.Radius * Game.FloodOut(age, Game.FloodLife(z)), fill = WsFill(z, age);
            if (reach > 4f && fill > 0.01f)
            {
                const int n = 96;
                Rgba mid = VbFloorC.WithAlpha(0.86f * fill), rim = VbFloorC.Mix(WsMid, 0.25f).WithAlpha(0.6f * fill);
                V2 was = z.Pos + V2.FromAngle(0f) * WsEdge(z, age, reach, 0f);
                for (int i = 1; i <= n; i++)
                {
                    float g = MathX.Tau * i / n;
                    V2 to = z.Pos + V2.FromAngle(g) * WsEdge(z, age, reach, g);
                    VTri(was, rim, to, rim, z.Pos, mid);
                    was = to;
                }
                if (!FxCalm)
                    WsWeb(z, reach, fill, false);  // the light it lets down on the floor
            }
            VbDye(false);
        }

        /// Is its zone still there? (A wave's end takes it away at once.)
        bool WsUp(WsPool ws) => Mathf.Abs(KtClock - ws.Seen) < 0.25f;

        /// How much of its depth it has, 0 to 1.
        static float WsFill(Zone z, float age) => VbS(age - Game.FloodLead, 0.02f, 0.5f) * (1f - VbS(age - Game.FloodLife(z), 0.35f, Game.FloodDrain));

        static float WsCrackAt(Zone z, int i) => MathX.Tau * (i + 0.5f * VbRand(i + z.Id)) / WsCrackN;

        /// How far it reaches that way: a ragged shore that laps, drawn in between the cracks as it drains into them.
        static float WsEdge(Zone z, float age, float reach, float g)
        {
            float x = Mathf.Cos(g), y = Mathf.Sin(g), over = VbS(age - Game.FloodLife(z), 0f, 0.5f * Game.FloodDrain);
            float r = reach * (0.975f + 0.09f * (BwNoise(20f + z.Id % 40 + 2.6f * x, 20f + 2.6f * y) - 0.6f) + 0.05f * (BwNoise(30f + 7f * x, 30f + 7f * y + age * 0.5f) - 0.5f) + 0.008f * Mathf.Sin(age * 2.3f + 3f * g));
            if (over <= 0f)
                return r;
            float near = 9f;
            for (int i = 0; i < WsCrackN; i++)
                near = Mathf.Min(near, Mathf.Abs(Mathf.Repeat(g - WsCrackAt(z, i) + MathX.Pi, MathX.Tau) - MathX.Pi));
            return r * Mathf.Lerp(1f, 0.3f + 0.7f * Mathf.Exp(-near * near * 45f), over);
        }

        /// A jet under everyone it throws up.
        void WsUps(WsPool ws, float age)
        {
            float a = age - Game.FloodLead;
            if (a > Game.FloodGrow + 0.2f)
                return;
            float reach = Game.FloodReach(ws.Z);
            foreach (var e in game.Enemies.Values)
            {
                if (e.AirT <= 0f || ws.Up.Contains(e.Id) || !e.Disp.WithinReach(ws.Z.Pos, reach + e.Radius + 70f))
                    continue;
                ws.Up.Add(e.Id);
                if (ws.Ups++ >= 24)
                    continue;
                bool plain = ws.Ups > WsMany || FxCalm;
                V2 at = e.Disp;
                int id = e.Id;
                vbNew = ws.Show; vbPin = VbFree; vbReach = 1f;
                VbAdd(ws.Show.Air, age, age + 0.85f, glow => WsBurst(ws, at, 62f, 7.5f, (vbT - age) / 0.85f, id, plain, glow));
                VbSpurt(age, CbV(at, 8f), Vector3.forward, plain ? 2 : 6, 260f);
            }
        }

        /// The blow has landed: everything that follows from it.
        void WsStart(WsPool ws, float age)
        {
            var z = ws.Z;
            const float lead = Game.FloodLead;
            float R = z.Radius, life = Game.FloodLife(z), end = life + Game.FloodDrain;
            Vector3 c = CbV(z.Pos, 0f);
            var s = ws.Show = vbNew = new VbShow { Salt = pwSalt, At = KtClock - age, Seed = z.Id % 997, Here = VbFrame.Plain, Water = true };
            vbPin = VbFree; vbReach = 1f;
            vbShows.Add(s);
            if (pwSalt == 0 && game.Me != null && age < lead + 0.3f)
                Rattle(10f * Mathf.Clamp01(1.5f - game.Me.Pos.DistanceTo(z.Pos) / (R + 200f)), 0.26f);
            V2 near = new V2(-pvFwd.x, -pvFwd.y).Normalized();  // (toward the eye)
            ws.Jets = new Vector3[13];
            for (int i = 0; i < 13; i++)
            {
                bool inner = i < 5;
                int n = inner ? 5 : 8, k = inner ? i : i - 5;
                V2 at = V2.FromAngle(MathX.Tau * (k + (inner ? 0f : 0.5f) + 0.5f * (VbRand(i + 3) - 0.5f)) / n) * (R * (inner ? 0.42f : 0.78f) * (0.95f + 0.1f * VbRand(i + 9)));
                float high = 88f + 42f * VbRand(i + 20);
                if (at.Dot(near) > 0f && Mathf.Abs(at.Dot(near.Orthogonal())) < 62f)  // (one that would stand in front of you stays low)
                    high = Mathf.Min(high, 24f + 0.42f * at.Length);
                ws.Jets[i] = new Vector3(at.X, at.Y, high);
            }
            VbAddFlash(lead, c + VbV(0f, 0f, 8f), 62f);
            VbAddRipple(lead, c, 96f);
            VbSpray(lead, c + VbV(0f, 0f, 6f), 40, 190f, 230f);
            VbAdd(s.Air, lead, end, glow => { if (!glow && WsUp(ws)) WsWater(ws, vbT); });
            VbAdd(s.Air, lead, lead + 1.3f, glow => { if (!glow && WsUp(ws)) WsChunks(ws.Z.Pos, R, vbT - lead); });
            int crowd = 0;
            foreach (var e in game.Enemies.Values)
                if (e.SpawnT <= 0f && !e.Def.Heavy && e.Disp.WithinReach(z.Pos, R))
                    crowd++;
            for (int i = 0; i < 13; i++)
            {
                if (i >= 5 && i % 2 == 1 && (crowd > WsMany || FxCalm))  // (they bring their own)
                    continue;
                var j = ws.Jets[i];
                V2 at = z.Pos + new V2(j.x, j.y);
                float from = lead + 0.05f + 0.42f * new V2(j.x, j.y).Length / R, for_ = 1.05f + 0.25f * VbR(i, 1);
                int q = i;
                bool plain = crowd > WsMany && i >= 5 || FxCalm;
                VbAdd(s.Air, from, from + for_, glow => WsBurst(ws, at, j.z, 8f + 2.5f * VbRand(q + 40), (vbT - from) / for_, q, plain, glow));
                for (int k = 0; k < (plain ? 3 : 8); k++)  // rain off its head
                    VbDropAt(from + 0.25f + 0.5f * VbR(i * 9 + k, 2), CbV(at, j.z * 0.9f), CbV(V2.FromAngle(k * 2.4f + i) * (35f + 75f * VbR(i * 9 + k, 3)), 50f + 110f * VbR(i * 9 + k, 4)), 1.5f + 2.5f * VbR(i * 9 + k, 5) * VbR(i * 9 + k, 6));
            }
            VbAdd(s.Air, lead + 1.1f, life + 0.3f, glow =>
            {
                if (!WsUp(ws))
                    return;
                float on = VbS(vbT, lead + 1.1f, lead + 1.6f) * (1f - VbS(vbT, life - 0.1f, life + 0.3f));
                for (int i = 0; i < WsSprings; i++)  // the springs that stay
                {
                    var j = ws.Jets[WsStay[i]];
                    float ph = Mathf.Repeat(vbT / 1.7f + i * 0.6f, 1f) - 0.22f, gush = Mathf.Exp(-22f * ph * ph), high = (14f + 34f * gush) * on;
                    WsJet(ws.Z.Pos + new V2(j.x, j.y), Mathf.Min(high, 0.55f * j.z), (5f + 2.6f * gush) * on, 0.5f + 0.5f * gush, i, true, glow);
                }
            });
        }

        // --- The pool -----------------------------------------------------------------------------------------------------------------

        const int WsGn = 72, WsRn = 15;
        static readonly Vector3[,] wsP = new Vector3[WsGn + 1, WsRn + 1];
        static readonly float[,] wsK = new float[WsGn + 1, WsRn + 1], wsW = new float[WsGn + 1, WsRn + 1];  // foam on it; how near a crest
        static readonly Color[,] wsC = new Color[WsGn + 1, WsRn + 1];
        static readonly float[] wsE = new float[WsGn + 1];

        void WsWater(WsPool ws, float t)
        {
            var z = ws.Z;
            float a = t - Game.FloodLead, fill = WsFill(z, t), reach = z.Radius * Game.FloodOut(t, Game.FloodLife(z));
            if (reach < 6f || fill < 0.01f)
                return;
            float front = a < Game.FloodGrow + 0.35f ? VbS(a, 0.1f, 0.3f) * (1f - VbS(a, Game.FloodGrow, Game.FloodGrow + 0.35f)) : 0f;
            for (int i = 0; i <= WsGn; i++)
            {
                float g = MathX.Tau * (i % WsGn) / WsGn, edge = wsE[i] = WsEdge(z, t, reach, g);
                V2 dir = V2.FromAngle(g);
                for (int j = 0; j <= WsRn; j++)
                {
                    float d = edge * WsRing(j);
                    V2 p = dir * d;
                    float chop = BwNoise(20f + p.X * 0.045f, 20f + p.Y * 0.045f + t * 0.9f) - 0.5f, h = (WsDeep + 4f * chop) * fill, crest = 0f;
                    for (int k = 0; k < WsSprings; k++)  // rings out of each spring
                    {
                        var s = ws.Jets[WsStay[k]];
                        float q = (p - new V2(s.x, s.y)).Length;
                        if (q > 190f)
                            continue;
                        float w = Mathf.Sin(q * 0.2f - t * 8f + k) * Mathf.Exp(-q / 62f);
                        h += (3.4f * w + 7f * Mathf.Exp(-q * q / 130f)) * fill;
                        crest = Mathf.Max(crest, 0.8f * VbS(w, 0.35f, 0.9f));
                    }
                    h = Mathf.Max(0f, h * VbS(edge - d, 0f, 26f));
                    float lace = BwNoise(20f + p.X * 0.11f, 20f + p.Y * 0.11f - t * 0.8f), shore = 1f - VbS(edge - d, 3f, 20f), foam = Mathf.Max(shore * VbS(lace, 0.12f, 0.5f), 0.75f * crest * VbS(lace, 0.3f, 0.75f));
                    wsK[i, j] = Mathf.Max(foam, front * VbS(d, edge - 46f, edge - 8f) * VbS(lace, 0.25f, 0.7f));
                    wsW[i, j] = crest;
                    wsP[i, j] = CbV(z.Pos + p, h + 0.8f);
                }
            }
            Vector3 l = EfToLight.normalized, hv = (l - pvFwd).normalized;
            for (int i = 0; i <= WsGn; i++)
                for (int j = 0; j <= WsRn; j++)
                {
                    Vector3 n = Vector3.Cross(wsP[i, Math.Min(WsRn, j + 1)] - wsP[i, Math.Max(0, j - 1)], wsP[(i + 1) % WsGn, j] - wsP[(i + WsGn - 1) % WsGn, j]);
                    n = n.sqrMagnitude < 1e-3f ? Vector3.forward : n.normalized;
                    if (n.z < 0f) n = -n;
                    var q = wsP[i, j];
                    float ox = q.x - z.Pos.X, oy = q.y - z.Pos.Y;
                    n = (n + new Vector3(0.5f * (BwNoise(50f + ox * 0.09f, 50f + oy * 0.09f + t) - 0.5f), 0.5f * (BwNoise(80f + ox * 0.09f, 50f + oy * 0.09f - t) - 0.5f), 0f)).normalized;
                    float w = Mathf.Clamp01(Vector3.Dot(n, l)), s = Mathf.Clamp01(Vector3.Dot(n, hv)), foam = wsK[i, j], tall = VbS(q.z, WsDeep + 2f, WsDeep + 46f);
                    Rgba col = VbDeep.Mix(WsMid, Mathf.Clamp01(3.2f * (w - 0.62f) + 0.15f + 0.3f * tall)).Mix(VbHot, Mathf.Clamp01(0.75f * VbS(w, 0.9f, 1f) * VbS(q.z, WsDeep - 1f, WsDeep + 9f) + 0.35f * tall))
                        .Mix(WsFoam, Mathf.Clamp01((s < 0.94f ? 0f : 0.75f * Mathf.Pow(s, 70f)) + 0.9f * foam));
                    wsC[i, j] = EfInk(col.WithAlpha(Mathf.Clamp01(0.5f + 0.3f * tall + 0.45f * foam) * fill));
                }
            CbBegin(CbV(z.Pos, 10f), true);
            for (int i = 0; i < WsGn; i++)
                for (int j = 0; j < WsRn; j++)
                    CbPut(wsP[i, j], wsP[i + 1, j], wsP[i + 1, j + 1], wsP[i, j + 1], wsC[i, j], wsC[i + 1, j], wsC[i + 1, j + 1], wsC[i, j + 1]);
            CbEnd();
            if (a < 0.1f)
                return;
            WsWeb(z, reach, fill, true);
            WsWaders(z, t, reach, fill);
        }

        /// Where ring `j` of it lies, 0 to 1 of the way to the shore: closer together out there.
        static float WsRing(int j) => 1f - Mathf.Pow(1f - j / (float)WsRn, 1.35f);

        /// The top of the water as it was last laid out, `o` from its middle.
        static float WsTop(V2 o, out float crest)
        {
            float g = Mathf.Repeat(o.Angle / MathX.Tau, 1f) * WsGn, d = o.Length;
            int i = Mathf.Min(WsGn - 1, (int)g);
            float u = Mathf.Clamp01(d / Mathf.Max(1f, wsE[i])), k = (1f - Mathf.Pow(1f - u, 1f / 1.35f)) * WsRn;
            int j = Mathf.Min(WsRn - 1, (int)k);
            k -= j;
            crest = Mathf.Lerp(wsW[i, j], wsW[i, j + 1], k);
            return Mathf.Lerp(wsP[i, j].z, wsP[i, j + 1].z, k);
        }

        /// The lace of foam on top of it (`top`), and the light it throws on the floor below: a web of cells that drift.
        void WsWeb(Zone z, float reach, float fill, bool top)
        {
            float t = vbT, cell = Mathf.Max(top ? 31f : 37f, z.Radius / (top ? 6.5f : 5.2f));
            int m = Mathf.CeilToInt(reach / cell) + 1, parts = top ? 3 : 2;
            if (top)
                CbBegin(CbV(z.Pos, 10f), true);
            for (int i = -m; i <= m; i++)
                for (int j = -m; j <= m; j++)
                {
                    V2 p = WsKnot(i, j, cell, t, top);
                    if (p.Length > reach + cell)
                        continue;
                    for (int e = 0; e < 3; e++)
                    {
                        V2 q = e == 0 ? WsKnot(i + 1, j, cell, t, top) : e == 1 ? WsKnot(i + (j & 1), j + 1, cell, t, top) : WsKnot(i - 1 + (j & 1), j + 1, cell, t, top), mid = (p + q) * 0.5f;
                        float far = mid.Length, shore = WsEdge(z, t, reach, mid.Angle);
                        if (far > shore * 0.93f)
                            continue;
                        float n = BwNoise(20f + mid.X * 0.02f + t * 0.1f, 20f + mid.Y * 0.02f), ink = VbS(n, 0.28f, 0.75f) * (1f - VbS(far, shore * 0.78f, shore * 0.93f)) * fill, wide = 0.9f + 2.1f * n;
                        if (ink < 0.05f)
                            continue;
                        V2 o = (q - p).Orthogonal() * (0.16f * Mathf.Sin(i * 3f + j * 5f + e + t)), was = p;
                        for (int k = 1; k <= parts; k++)
                        {
                            float u = k / (float)parts;
                            V2 now = V2.Lerp(p, q, u) + o * (4f * u * (1f - u));
                            if (!top)
                                Line(z.Pos + was, z.Pos + now, wide * 2f, VbHot.WithAlpha(0.16f * ink));
                            else
                            {
                                V2 side = (now - was).Normalized().Orthogonal() * (wide * 0.5f);
                                float h0 = WsTop(was, out float c0) + 1.6f, h1 = WsTop(now, out float c1) + 1.6f;
                                Color a0 = EfInk(WsFoam.WithAlpha((0.34f + 0.4f * c0) * ink)), a1 = EfInk(WsFoam.WithAlpha((0.34f + 0.4f * c1) * ink));
                                CbPut(CbV(z.Pos + was - side, h0), CbV(z.Pos + was + side, h0), CbV(z.Pos + now + side, h1), CbV(z.Pos + now - side, h1), a0, a0, a1, a1);
                            }
                            was = now;
                        }
                    }
                }
            if (top)
                CbEnd();
        }

        static V2 WsKnot(int i, int j, float cell, float t, bool top)
        {
            float s = i * 7.3f + j * 13.7f + (top ? 0f : 3f);
            return new V2((i + 0.5f * (j & 1)) * cell + 9f * Mathf.Sin(t * 0.8f + s), j * cell * 0.87f + 9f * Mathf.Cos(t * 0.7f + s * 1.7f));
        }

        /// Everyone standing in it: a collar of foam where it meets them, and rings going out.
        void WsWaders(Zone z, float t, float reach, float fill)
        {
            int n = 0;
            foreach (var e in game.Enemies.Values)
                if (e.SpawnT <= 0f && e.Hp > 0f && e.AirT <= 0f && !AirOff(e.Disp, 40f, 40f))
                    WsWade(z, t, e.Disp, e.Radius, e.Id, fill, ++n > WsMany * 2 || FxCalm);
            foreach (var p in game.Players.Values)
                if (!p.Downed)
                    WsWade(z, t, p.Disp, p.Def.BodyR * 0.9f, p.Id, fill, false);
        }

        void WsWade(Zone z, float t, V2 p, float r, int id, float fill, bool plain)
        {
            V2 o = p - z.Pos;
            float d = o.Length;
            if (d > z.Radius * 1.1f || fill < 0.2f || d > wsE[Mathf.Min(WsGn - 1, (int)(Mathf.Repeat(o.Angle / MathX.Tau, 1f) * WsGn))] - 8f)
                return;
            float h = WsTop(o, out _) + 2f;
            EfBegin(p, h);
            for (int q = 0; q < (plain ? 1 : 2); q++)
            {
                float u = Mathf.Repeat(t * 0.8f + id * 0.29f + q * 0.5f, 1f);
                EfHoop(p, h, r * 0.9f + 26f * u, 2.2f * (1f - u) + 0.4f, WsFoam.WithAlpha(0.55f * (1f - u) * fill), plain ? 16 : 24);
            }
            EfEnd();
            for (int i = 0; i < (plain ? 0 : 9); i++)
            {
                float g = MathX.Tau * i / 9f + 0.3f * Mathf.Sin(t * 3f + i);
                VbBall(CbV(p + V2.FromAngle(g) * (r * 0.98f + 1.5f * Mathf.Sin(t * 6f + i * 2f)), h), (1.15f + 0.75f * Mathf.Sin(t * 5f + i * 1.7f + id)) * fill, WsFoam.Mix(VbHot, 0.35f * VbRand(i + id)));
            }
        }

        // --- The floor ----------------------------------------------------------------------------------------------------------------

        /// The cracks out from under your fists: lit from below, then under the water; they shut as the last of it goes down them.
        void WsCracks(Zone z, float age)
        {
            float a = age - Game.FloodLead, over = age - Game.FloodLife(z), x = 1f - Mathf.Clamp01(a * 1.15f / Game.FloodGrow), shut = VbS(over, 0.45f * Game.FloodDrain, Game.FloodDrain), k = (1f - 0.84f * x * x) * (1f - 0.75f * shut);
            float hot = Mathf.Max(1f - VbS(a, 0.3f, 1.1f), 0.35f + 0.45f * VbS(over, 0f, 0.4f)), R = z.Radius * 0.93f, wide = 1f - shut;
            if (wide <= 0.02f)
                return;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < WsCrackN; i++)
                {
                    float g0 = WsCrackAt(z, i);
                    V2 was = z.Pos;
                    for (int j = 1; j <= 11; j++)
                    {
                        float u = j / 11f;
                        if (u > k)
                            break;
                        V2 now = z.Pos + V2.FromAngle(g0 + 0.34f * (VbRand(i * 17 + j) - 0.5f) * (0.4f + 0.6f * u)) * (R * u);
                        WsCrack(was, now, (9f - 6.5f * u) * Mathf.Min(1f, 4f * (k - u) + 0.3f) * wide, pass, hot, wide);
                        if (j % 3 == i % 3 && j < 10)  // a branch
                        {
                            V2 tip = now + (now - was).Normalized().Rotated((VbRand(i * 5 + j) < 0.5f ? -1f : 1f) * 0.9f) * (30f * Mathf.Min(1f, 5f * (k - u)) * wide);
                            WsCrack(now, tip, (4.5f - 2f * u) * Mathf.Min(1f, 4f * (k - u) + 0.2f) * wide, pass, hot, wide);
                        }
                        was = now;
                    }
                }
        }

        void WsCrack(V2 a, V2 b, float w, int pass, float hot, float see) =>
            Line(a, b, pass == 0 ? w + 3f * see : pass == 1 ? w : w * 0.45f, pass == 0 ? VbBlack.WithAlpha(0.6f * see) : pass == 1 ? WsMid.WithAlpha(0.95f * Mathf.Max(0.5f, hot) * see) : WsFoam.WithAlpha(0.9f * hot * see));

        /// Pieces of the floor it throws up, `a` s since the blow.
        void WsChunks(V2 c, float R, float a)
        {
            int n = FxCalm ? 10 : 26;
            CbBegin(CbV(c, 20f), true);
            for (int i = 0; i < n; i++)
            {
                float far = Mathf.Sqrt((i + 0.5f) / n), x = a - 0.04f - 0.36f * far, v = 210f + 130f * VbRand(i + 60), up = v * x - 390f * x * x;
                if (x <= 0f || up < 0f)
                    continue;
                V2 d = V2.FromAngle(i * 2.4f);
                WsRock(CbV(c + d * (R * 0.85f * far + 46f * x), up + 3f), 2.4f + 3.8f * VbRand(i + 61) * VbRand(i + 64), x * (5f + 7f * VbRand(i + 62)) + i, i * 1.3f, i);
            }
            CbEnd();
        }

        static readonly Vector3[] wsRock = new Vector3[8];
        static readonly int[] WsFaces = { 0, 1, 3, 2, 4, 6, 7, 5, 0, 4, 5, 1, 2, 3, 7, 6, 0, 2, 6, 4, 1, 5, 7, 3 };

        /// A broken lump of the floor, no two alike, among the faces being put.
        void WsRock(Vector3 p, float r, float g, float h, int seed)
        {
            Vector3 x = new Vector3(Mathf.Cos(h), Mathf.Sin(h), 0f), y = new Vector3(-Mathf.Sin(h) * Mathf.Cos(g), Mathf.Cos(h) * Mathf.Cos(g), Mathf.Sin(g)), n = Vector3.Cross(x, y);
            for (int i = 0; i < 8; i++)
            {
                float kx = (i & 1) == 0 ? -1f : 1f, ky = (i & 2) == 0 ? -1f : 1f, kz = (i & 4) == 0 ? -1f : 1f, thin = kz > 0f ? 0.72f : 1f;  // (broken off below, so narrower there)
                wsRock[i] = p + x * (kx * thin * r * (0.75f + 0.95f * VbRand(seed * 8 + i))) + y * (ky * thin * r * (0.6f + 0.75f * VbRand(seed * 8 + i + 3))) + n * (kz * r * (0.4f + 0.45f * VbRand(seed * 8 + i + 5)));
            }
            for (int f = 0; f < 24; f += 4)
            {
                Vector3 a = wsRock[WsFaces[f]], b = wsRock[WsFaces[f + 1]], c = wsRock[WsFaces[f + 2]], d = wsRock[WsFaces[f + 3]], m = (a + b + c + d) * 0.25f, o = Vector3.Cross(c - a, d - b);
                if (Vector3.Dot(o, m - p) < 0f)
                    o = -o;
                if (o.sqrMagnitude < 1e-4f || Vector3.Dot(o, m - pvCam) > 0f)
                    continue;
                Color k = EfInk(WsStone.Mix(VbBlack, 0.55f - 0.6f * Mathf.Max(0f, Vector3.Dot(o.normalized, EfToLight.normalized))));
                CbPut(a, b, c, d, k, k, k, k);
            }
        }

        // --- Jets ---------------------------------------------------------------------------------------------------------------------

        /// One that bursts up and falls back, `u` 0 to 1 through it.
        void WsBurst(WsPool ws, V2 at, float high, float w, float u, int seed, bool plain, bool glow)
        {
            if (u <= 0f || u >= 1f || !WsUp(ws))
                return;
            float h = high * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.45f));
            WsJet(at, h, w * (1f - 0.45f * VbS(u, 0.35f, 1f)) * VbS(h, 0f, 20f), VbS(u, 0.08f, 0.35f), seed, plain, glow);
        }

        /// A jet `h` tall and `w` px thick: a flaring column streaked with white, dissolving into froth at its head (`open`: how far that has spread), which comes down as spray.
        void WsJet(V2 at, float h, float w, float open, int seed, bool plain, bool glow)
        {
            if (h < 3f || w < 0.6f || AirOff(at, 60f, h + 30f))
                return;
            float t = vbT;
            Vector3 foot = CbV(at, 1f), lean = new Vector3(5f * Mathf.Sin(seed * 2.1f + t * 3f), 5f * Mathf.Cos(seed * 1.3f + t * 2.6f), 0f);
            if (glow)
            {
                if (!plain)
                {
                    VbPuff(foot + VbV(0f, 0f, h * 0.5f), 0.45f * h + 10f, VbGlowC.WithAlpha(0.06f));
                    VbPuff(foot + lean + VbV(0f, 0f, h), 3.2f * w, WsFoam.WithAlpha(0.13f * open));  // mist
                }
                return;
            }
            Func<float, Vector3> line = v => foot + lean * (v * v) + VbV(1.6f * Mathf.Sin(v * 9f - t * 16f + seed), 1.6f * Mathf.Cos(v * 8f - t * 14f + seed), h * v);
            CbBegin(CbV(at, 20f), true);
            WsTube(line, v => w * (1.3f * Mathf.Pow(1f - v, 5f) + 0.52f + 0.75f * v * v * (0.4f + 0.6f * open) + 0.1f * Mathf.Sin(v * 15f - t * 26f + seed)), plain ? 7 : 11, plain ? 6 : 9, seed);
            Vector3 top = line(0.93f);
            CbEnd();
            for (int i = 0; i < (plain ? 10 : 30); i++)  // white water boiling in it and spat off it, big in the middle
            {
                float cyc = t * (1.8f + VbRand(i + seed)) + VbRand(i * 5 + seed), ph = cyc - Mathf.Floor(cyc), g = i * 2.4f + Mathf.Floor(cyc) * 1.3f, q = w * (0.25f + (i % 3 == 0 ? 2.5f : 1.15f) * ph);
                float fling = i % 3 == 0 ? 1f : 0f;
                VbBall(top + new Vector3(q * Mathf.Cos(g), q * Mathf.Sin(g), w * (-0.5f + (2.6f + 2.8f * fling) * ph * (1f - (0.95f - 0.1f * fling) * ph))), w * (0.46f - 0.26f * fling) * (0.55f + 0.7f * VbRand(i + seed + 2)) * (1f - 0.8f * ph * ph), WsFoam.Mix(VbHot, 0.45f * VbRand(i + 2)));
            }
            int drops = plain ? 6 : h > 50f ? 20 : 9;
            for (int i = 0; i < drops; i++)  // it comes down all round as threads of water
            {
                float cyc = t * (1.35f + 0.5f * VbRand(i + seed)) + VbRand(i * 3 + seed), ph = cyc - Mathf.Floor(cyc), g = i * 2.4f + Mathf.Floor(cyc) * 1.9f, far = (0.14f + 0.34f * VbRand(i + 11)) * h * open + w, up = (0.25f + 0.3f * VbRand(i + 17)) * h;
                Vector3 p = WsFall(top, g, far, up, h, ph);
                if (p.z <= WsDeep)
                    continue;
                float fat = 0.9f + 1.1f * VbRand(i + 5);
                VbBar(p, WsFall(top, g, far, up, h, Mathf.Max(0f, ph - 0.07f)), fat, fat * 0.2f, WsFoam.Mix(VbHot, 0.45f * VbRand(i + 9)), VbHot.WithAlpha(0.15f));
                VbBall(p, fat * 0.62f, WsFoam.Mix(VbHot, 0.45f * VbRand(i + 9)));
            }
            for (int i = 0; i < (plain ? 4 : 9); i++)  // froth at its foot
            {
                float cyc = t * 1.6f + VbRand(i * 3 + seed), ph = cyc - Mathf.Floor(cyc), g = i * 2.4f + Mathf.Floor(cyc) * 1.9f;
                VbBall(foot + new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (w * (1.5f + 1.5f * ph)) + VbV(0f, 0f, WsDeep * 0.9f + 9f * ph * (1f - ph)), (1.8f + 2f * VbRand(i + 6)) * (1f - 0.6f * ph), WsFoam.Mix(VbHot, 0.3f * VbRand(i)));
            }
        }

        static Vector3 WsFall(Vector3 top, float g, float far, float up, float h, float x) => top + new Vector3(Mathf.Cos(g) * far * x, Mathf.Sin(g) * far * x, up * 4f * x * (1f - x) - h * x * x);

        /// A column of water (CbTube's kind): ragged strands, white and clear, racing up it, its end fading away.
        void WsTube(Func<float, Vector3> at, Func<float, float> rad, int n, int sides, int seed)
        {
            for (int i = 0; i <= n; i++)
            {
                cbTp[i] = at(i / (float)n);
                cbTr[i] = Mathf.Max(0.05f, rad(i / (float)n));
            }
            Vector3 was = Vector3.zero;
            var unit = UnitCircle(sides);
            Rgba deep = VbDeep.Mix(WsMid, 0.45f), core = WsMid.Mix(VbHot, 0.35f);
            for (int i = 0; i <= n; i++)
            {
                Vector3 d = cbTp[Mathf.Min(n, i + 1)] - cbTp[Mathf.Max(0, i - 1)];
                d = d.sqrMagnitude < 1e-6f ? Vector3.forward : d.normalized;
                Vector3 q = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward) : was - d * Vector3.Dot(was, d);
                if (q.sqrMagnitude < 1e-6f)
                    q = Vector3.Cross(d, new Vector3(0f, 1f, 0.1f));
                was = q.normalized;
                Vector3 up = Vector3.Cross(d, was);
                float v = i / (float)n, k = 0.1f + 0.35f * v * v + 0.5f * Mathf.Pow(1f - v, 7f), see = 1f - VbS(v, 0.7f, 1f);
                for (int j = 0; j <= sides; j++)
                {
                    Vector3 o = was * unit[j].X + up * unit[j].Y;
                    int q0 = j % sides;
                    float run = Mathf.Sin(v * (5f + 4f * VbRand(seed + q0 * 3)) - vbT * (13f + 9f * VbRand(seed + q0 * 5)) + 6.3f * VbRand(seed + q0 * 7)), f = Mathf.Clamp01(k + (VbRand(seed + q0 * 11) < 0.45f ? 0.5f : 0f) + 0.35f * run);
                    cbTv[i, j] = cbTp[i] + o * (cbTr[i] * (0.9f + 0.3f * f));
                    cbTd[i, j] = o;
                    var ink = CbInk(o, deep.Mix(VbHot, 0.8f * f), core.Mix(WsFoam, f), 0.35f, 0.7f);
                    ink.a *= (0.8f + 0.2f * f) * see;
                    cbTc[i, j] = ink;
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 see = (cbTp[i] + cbTp[i + 1]) * 0.5f - pvCam;
                for (int j = 0; j < sides; j++)
                    if (Vector3.Dot(cbTd[i, j] + cbTd[i, j + 1] + cbTd[i + 1, j] + cbTd[i + 1, j + 1], see) < 0f)
                        CbPut(cbTv[i, j], cbTv[i, j + 1], cbTv[i + 1, j + 1], cbTv[i + 1, j], cbTc[i, j], cbTc[i, j + 1], cbTc[i + 1, j + 1], cbTc[i + 1, j]);
            }
        }
    }
}
