using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the Nodachi's moves throw up in the 3D view (Docs/NodachiRework.md; the blade itself: NodachiLook.cs; the body: Views/Models/NinjaMoves.cs):
    ///   - the wake: the blade's own path through the air (NodSee, told by WeaponBlender.cs where it was drawn), vermilion in the Storm and jade in
    ///     the Guard, bright through a strike and faint outside it; sparks where the point runs on the floor;
    ///   - in the air (NodDraw, both passes, from KtTrails), by the step and its age: Kasumi-zuki's line of light, Tatsumaki's wind, Kabuto-wari's
    ///     slabs, Suriage's fan, Issen's held breath and line, Ebb's dust and Surge's rush of air;
    ///   - on the floor (NodFloor, under everyone): Kabuto-wari's crack (one more for each extra projectile), Ebb's and Surge's skids.
    /// Nothing starts that a stance switch or the parry cut off (NodStopAt).
    public partial class ArenaApp
    {
        struct NodCut { public Vector3 In, Tip; public float T, E, Reach; public int Stance; }
        sealed class NodWay { public readonly List<NodCut> Cuts = new List<NodCut>(); }
        readonly Dictionary<int, NodWay> nodWays = new Dictionary<int, NodWay>();
        const float NodWakeLife = 0.2f, NodWakeDim = 0.16f;

        static readonly Rgba NodStone = new Rgba(0.3f, 0.31f, 0.36f), NodStoneDark = new Rgba(0.13f, 0.13f, 0.17f), NodStoneLite = new Rgba(0.6f, 0.62f, 0.7f),
            NodDirt = new Rgba(0.5f, 0.52f, 0.6f), NodGap = new Rgba(0.02f, 0.02f, 0.03f);

        /// When a step's wake shines: through its strikes, or through the cut they come from.
        static void NodLit(int code, NodachiMotion.Step s, out float from, out float to)
        {
            if (code == 3) { from = 0.5f; to = 0.66f; return; }    // Kabuto-wari: the chop
            if (code == 11) { from = 0.42f; to = 0.53f; return; }  // Issen: the cut nobody sees
            from = 9f; to = 0f;
            foreach (var g in s.Segs)
                if (g.K != NodachiMotion.Kind.Hop && g.K != NodachiMotion.Kind.Walk)
                {
                    from = Mathf.Min(from, g.T0 - 0.03f);
                    to = Mathf.Max(to, g.T1 + 0.05f);
                }
        }

        /// The blade has just been drawn here (`at`, along `x`, in the model's own space): one more point of its wake.
        void NodSee(Player p, WpItem w, Vector3 at, Vector3 x)
        {
            if (w.G == null || w.G.Name != "NodachiBlade")
                return;
            if (!nodWays.TryGetValue(p.Id, out var way))
                nodWays[p.Id] = way = new NodWay();
            var cuts = way.Cuts;
            float now = KtClock, u = w.Px / mU;
            if (cuts.Count > 0 && cuts[cuts.Count - 1].T >= now)
                return;
            Vector3 tip = M3W(at + x * (99f * w.Sx * u)), root = M3W(at + x * (22f * w.Sx * u));
            float e = 0f, reach = 0f;
            int stance = p.NodStance;
            if (cuts.Count > 0)
            {
                var l = cuts[cuts.Count - 1];
                float far = (tip - l.Tip).magnitude;
                if (far > 260f || now - l.T > 0.15f)  // (moved by something else, or not drawn for a while)
                    cuts.Clear();
                else
                    e = Mathf.Clamp01((far / Mathf.Max(0.004f, now - l.T) - 650f) / 900f);
            }
            var fx = NodFxOf(p.Id);
            int code = fx != null ? Mathf.RoundToInt(fx.Radius) % 100 : 0;
            var s = fx != null ? NodachiMotion.StepOf(code) : null;
            if (s != null && fx.T < s.Dur && NodachiMotion.StanceOf(code) == stance)
            {
                NodLit(code, s, out float from, out float to);
                if (fx.T < from || fx.T > to)
                    e *= NodWakeDim;
                foreach (var g in s.Segs)
                    if (g.K == NodachiMotion.Kind.Arc)
                        reach = Mathf.Max(reach, g.Reach * p.Stats.NodReachMult);
            }
            else
                e = 0f;  // (turning about with it at the ready leaves nothing)
            cuts.Add(new NodCut { In = root, Tip = tip, T = now, E = e, Stance = stance, Reach = reach });
            while (now - cuts[0].T > NodWakeLife)
                cuts.RemoveAt(0);
        }

        static Vector3 NodCurve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * u2 + (b * 3f - a - c * 3f + d) * u3) * 0.5f;
        }

        void NodWake(Player p, List<NodCut> cuts, bool glow)
        {
            const int Fine = 5;
            bool any = false;
            foreach (var c in cuts)
                any |= c.E > 0.01f && KtClock - c.T < NodWakeLife;
            if (!any)
                return;
            EfBegin(p.Disp);
            for (int i = 1; i < cuts.Count; i++)
            {
                NodCut a = cuts[Mathf.Max(0, i - 2)], b = cuts[i - 1], c = cuts[i], d = cuts[Mathf.Min(cuts.Count - 1, i + 1)];
                if (b.E + c.E < 0.02f)
                    continue;
                Rgba edge = c.Stance == 0 ? new Rgba(1f, 0.95f, 0.92f) : new Rgba(0.92f, 1f, 0.97f), body = c.Stance == 0 ? Game.NodVermilion : Game.NodJade, deep = body.Darkened(0.45f), rim = body.Mix(edge, 0.45f);
                Vector3 p0 = b.In, p1 = b.Tip;
                float ea = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / NodWakeLife);
                for (int k = 1; k <= Fine; k++)
                {
                    float u = k / (float)Fine, e = Mathf.Lerp(b.E, c.E, u) * Mathf.Clamp01(1f - (KtClock - Mathf.Lerp(b.T, c.T, u)) / NodWakeLife);
                    Vector3 q0 = NodCurve(a.In, b.In, c.In, d.In, u), q1 = NodCurve(a.Tip, b.Tip, c.Tip, d.Tip, u);
                    EfSliceAt(new V2((p1.x + q1.x) * 0.5f, (p1.y + q1.y) * 0.5f));
                    // (it thins toward the edge as it goes)
                    Vector3 pm = Vector3.Lerp(p0, p1, 1f - 0.38f * ea), qm = Vector3.Lerp(q0, q1, 1f - 0.38f * e);
                    if (glow)
                        TmStrip(pm, qm, q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), body.WithAlpha(0.55f * e), body.WithAlpha(0.55f * ea));
                    else
                    {
                        Vector3 pi = Vector3.Lerp(p0, p1, 1f - 0.88f * ea), qi = Vector3.Lerp(q0, q1, 1f - 0.88f * e), pe = Vector3.Lerp(p0, p1, 1f - 0.1f * ea), qe = Vector3.Lerp(q0, q1, 1f - 0.1f * e);
                        TmStrip(pi, qi, qm, pm, deep.WithAlpha(0f), deep.WithAlpha(0f), body.WithAlpha(0.42f * e), body.WithAlpha(0.42f * ea));
                        TmStrip(pm, qm, q1, p1, body.WithAlpha(0.42f * ea), body.WithAlpha(0.42f * e), rim.WithAlpha(0.85f * e), rim.WithAlpha(0.85f * ea));
                        TmStrip(pe, qe, q1, p1, edge.WithAlpha(0.2f * ea), edge.WithAlpha(0.2f * e), edge.WithAlpha(0.98f * e), edge.WithAlpha(0.98f * ea));
                        float far = Mathf.Max(0f, c.Reach - 128f);  // the air past the point, as far as it cuts
                        if (far > 4f)
                            TmStrip(p1, q1, q1 + (q1 - q0).normalized * far, p1 + (p1 - p0).normalized * far, body.WithAlpha(0.3f * ea), body.WithAlpha(0.3f * e), body.WithAlpha(0f), body.WithAlpha(0f));
                    }
                    p0 = q0; p1 = q1; ea = e;
                }
            }
            for (int i = 1; i < cuts.Count; i++)  // the point on the floor: sparks
            {
                NodCut b = cuts[i - 1], c = cuts[i];
                float age = KtClock - c.T;
                V2 go = new V2(c.Tip.x - b.Tip.x, c.Tip.y - b.Tip.y);
                if (c.Tip.z > 9f || go.Length < 4f || c.Reach <= 0f)
                    continue;
                int seed = (int)(c.T * 977f);
                for (int k = 0; k < 4; k++)
                {
                    float v = age / (0.1f + 0.1f * Mathf.Abs(EfNoise(seed + k)));
                    if (v >= 1f)
                        continue;
                    V2 dir = V2.FromAngle(go.Angle + 0.7f * EfNoise(seed + k * 3));
                    Vector3 s = new Vector3(c.Tip.x + dir.X * 46f * v, c.Tip.y + dir.Y * 46f * v, 2f + 46f * v * (1.1f - v) * (1f + EfNoise(seed + k * 7)));
                    EfBar(s, s - new Vector3(dir.X * 9f, dir.Y * 9f, 5f * (1f - 2f * v)), glow ? 3.4f : 1.7f, 0.3f, new Rgba(1f, 0.82f, 0.45f, 1f - v), new Rgba(1f, 0.5f, 0.25f, 0f));
                }
            }
            EfEnd();
        }

        /// How old this step's effect was when the stance changed under it or the parry went up (99: it wasn't cut off).
        float NodStopAt(Effect fx, Player p)
        {
            if (nodViews.TryGetValue(p.Id, out var v) && v.Cut == fx)
                return v.CutAt;
            float at = 99f;
            foreach (var o in FxOf(FxKind.NodStep))
            {
                int code = Mathf.RoundToInt(o.Radius);
                if (o.Kind == FxKind.NodStep && o.T < fx.T && code / 100 == p.Id && NodachiMotion.IsChange(code % 100))
                    at = Mathf.Min(at, fx.T - o.T);
            }
            return at;
        }

        /// Seconds since this moment of the step; less than 0 before it, and for good when the step was cut off before it.
        static float NodSince(Effect fx, float moment, float stop) => stop < moment ? -1f : fx.T - moment;

        /// The Nodachi's wakes and what its steps throw in the air, from KtTrails: `glow` the additive pass, else the world's.
        void NodDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Nodachi && !p.Downed && nodWays.TryGetValue(p.Id, out var way))
                    NodWake(p, way.Cuts, glow);
            foreach (var fx in FxOf(FxKind.NodStep))
            {
                int code = Mathf.RoundToInt(fx.Radius);
                if (fx.Kind != FxKind.NodStep || !game.Players.TryGetValue(code / 100, out var p))
                    continue;
                NodStepAir(fx, p, code % 100, glow);
            }
        }

        void NodStepAir(Effect fx, Player p, int code, bool glow)
        {
            V2 o = fx.Pos, f = (fx.Pos2 - fx.Pos).Normalized();
            float stop = NodStopAt(fx, p), far = p.Stats.NodReachMult;
            switch (code)
            {
                case 2: if (stop > 90f) NodGale(p.Disp, fx.T, glow); break;
                case 3: NodSplit(NodOn(o, f, 90f, 0f), f, NodSince(fx, 0.6f, stop), far, glow); break;
                case 4: NodRush(o, f, fx.T, glow); break;
                case 8: NodThrustLight(p.Disp, f, NodachiMotion.Guard[0].Segs[0], fx.T, stop, glow); break;
                case 9: NodFan(o, f, NodSince(fx, 0.14f, stop), glow); break;
                case 11:
                    if (fx.T < stop)
                        NodBreath(p.Disp, fx.T, glow);
                    NodLine(NodOn(o, f, 30f, 0f), f, NodSince(fx, 0.455f, stop), stop < NodachiMotion.Guard[3].Segs[1].T0, far, glow);
                    break;
                case 12: NodDust(NodOn(o, f, -110f, 0f), fx.T - 0.22f, 1f, glow); break;
            }
        }

        /// Under everyone (from the floor's pass): the crack and the skids.
        void NodFloor()
        {
            if (!Ef3D)
                return;
            foreach (var fx in FxOf(FxKind.NodStep))
            {
                int code = Mathf.RoundToInt(fx.Radius);
                if (fx.Kind != FxKind.NodStep || !game.Players.TryGetValue(code / 100, out var p))
                    continue;
                V2 o = fx.Pos, f = (fx.Pos2 - fx.Pos).Normalized();
                switch (code % 100)
                {
                    case 3:
                    {
                        var s = NodachiMotion.Storm[3];
                        float a = NodSince(fx, 0.6f, NodStopAt(fx, p)), far = p.Stats.NodReachMult;
                        int extra = Mathf.Max(0, Mathf.RoundToInt((fx.Dur - s.Dur - s.Tail) / Game.NodAftershockDelay));
                        V2 at = NodOn(o, f, 90f, 0f);
                        NodCrack(at, f, a, 38f, 270f * far, 13f, 0);
                        for (int k = 1; k <= extra && a >= 0f; k++)
                            NodCrack(at, f, a - Game.NodAftershockDelay * k, (270f + Game.NodAftershockOut * (k - 1)) * far, (270f + Game.NodAftershockOut * k) * far, 9f, k);
                        break;
                    }
                    case 4: NodSkid(o, NodOn(o, f, 140f, 0f), f, fx.T - 0.04f); break;
                    case 12: NodSkid(NodOn(o, f, -52f, 0f), NodOn(o, f, -110f, 0f), f, fx.T - 0.16f); break;
                }
            }
        }

        // --- What they throw up: from a place on the floor, `f` the way it goes, `a` the seconds since ------------------------------------

        static float NodOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
        static Vector3 Nv(V2 p, float z) => new Vector3(p.X, p.Y, z);
        /// `x` along `f` from `o`, `y` to its right.
        static V2 NodOn(V2 o, V2 f, float x, float y) => new V2(o.X + f.X * x - f.Y * y, o.Y + f.Y * x + f.X * y);

        /// A stroke thick in its middle, gone at both ends.
        void NodLens(Vector3 a, Vector3 b, float w, Rgba col)
        {
            const int N = 10;
            for (int i = 0; i < N; i++)
            {
                float u = i / (float)N, v = (i + 1) / (float)N;
                EfBar(Vector3.Lerp(a, b, u), Vector3.Lerp(a, b, v), w * Mathf.Sin(MathX.Pi * (0.06f + 0.94f * u)), w * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.06f + 0.94f * v)), col, col);
            }
        }

        void NodThrustLight(V2 o, V2 f, NodachiMotion.Seg g, float t, float stop, bool glow)
        {
            float hit = NodachiMotion.HitAt(g), a = t - hit + 0.02f;
            if (a < 0f || a > 0.16f || stop < hit)
                return;
            float u = a / 0.16f;
            V2 c = NodOn(o, f, 50f, 0f);
            Vector3 p = Nv(c, 25f), q = Nv(NodOn(o, f, g.Reach + 14f * u, 0f), 25f);
            EfBegin(c, 25f);
            NodLens(p, q, (glow ? 15f : 8f) * (1f - u), Game.NodJade.WithAlpha((glow ? 0.5f : 0.75f) * (1f - u)));
            if (!glow)
                NodLens(p, q, 3.2f * (1f - u), Rgba.White.WithAlpha(0.95f * (1f - u)));
            EfEnd();
        }

        void NodDust(V2 c, float a, float k, bool glow)
        {
            if (a < 0f || a > 0.5f || glow)
                return;
            EfBegin(c, 5f);
            for (int i = 0; i < 10; i++)
            {
                float v = a / (0.36f + 0.1f * EfNoise(i));
                if (v >= 1f)
                    continue;
                EfPuff(c + V2.FromAngle(i * MathX.Tau / 10f + 0.3f * EfNoise(i * 5)) * (k * (10f + 34f * NodOut(v))), 4f + 9f * v, k * (5f + 8f * v), NodDirt.WithAlpha(0.34f * (1f - v)));
            }
            EfEnd();
        }

        /// Tatsumaki: the wind it drags round with it.
        void NodGale(V2 c, float t, bool glow)
        {
            if (t < 0.2f || t > 0.95f)
                return;
            float u = (t - 0.2f) / 0.75f, on = Mathf.Clamp01(u * 5f) * Mathf.Clamp01((1f - u) * 2.4f), w = glow ? 7f : 3.6f;
            const int N = 16;
            EfBegin(c, 8f);
            for (int k = 0; k < 3; k++)
            {
                float a0 = -t * (15f - k * 2f) + k * 2.1f, r = 62f + 34f * k, z = 8f + 15f * k;
                Rgba col = k == 1 ? Game.NodVermilion : Game.NodSteel;
                Vector3 was = Vector3.zero;
                for (int i = 0; i <= N; i++)
                {
                    float v = i / (float)N;
                    Vector3 q = Nv(c + V2.FromAngle(a0 + 2.1f * v) * (r + 7f * v), z + 7f * v);
                    if (i > 0)
                        EfBar(was, q, w * (1f - v), w * (1f - v - 1f / N), col.WithAlpha((glow ? 0.25f : 0.6f) * on * (1f - v)), col.WithAlpha((glow ? 0.25f : 0.6f) * on * (1f - v)));
                    was = q;
                }
            }
            if (!glow)
                for (int i = 0; i < 12; i++)
                {
                    float v = Mathf.Repeat(t * 1.9f + i * 0.383f, 1f);
                    EfPuff(c + V2.FromAngle(-t * 9f + i * 1.7f) * (44f + 74f * v), 4f + 16f * v, 5f + 7f * v, NodDirt.WithAlpha(0.3f * on * (1f - v)));
                }
            EfEnd();
        }

        /// Kabuto-wari's crack: down the line from where it lands, hot at first.
        void NodCrack(V2 o, V2 f, float a, float from, float to, float wide, int seed)
        {
            if (a < 0f || a > 1.3f)
                return;
            float grow = NodOut(a / 0.16f), cool = Mathf.Clamp01((1.3f - a) / 0.5f), hot = Mathf.Clamp01(1f - a / 0.7f);
            int n = Mathf.Max(3, Mathf.RoundToInt((to - from) / 21f));
            V2 was = NodOn(o, f, from, 0f);
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n;
                if (u > grow + 0.02f)
                    break;
                float x = Mathf.Lerp(from, to, u), w = wide * (1.1f - u);
                V2 p = NodOn(o, f, x, 9f * EfNoise(i * 7 + 2 + seed * 31) * (i % 2 == 0 ? 1f : -1f));
                Line(was, p, w, NodGap.WithAlpha(0.92f * cool));
                if (hot > 0f)
                    Line(was, p, w * 0.42f, Game.NodVermilion.WithAlpha(0.95f * hot));
                if (i % 2 == 0)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        V2 b = p + NodOn(default(V2), f, 13f + 7f * EfNoise(i), s * (22f + 9f * EfNoise(i * 3))) * (1.15f - 0.5f * u);
                        Line(p, b, 4f * (1.1f - u), NodGap.WithAlpha(0.85f * cool));
                        if (hot > 0.2f)
                            Line(p, b, 1.5f * (1.1f - u), Game.NodVermilion.WithAlpha(0.8f * hot));
                    }
                was = p;
            }
        }

        /// ... and the slabs standing up along it, the light in it.
        void NodSplit(V2 o, V2 f, float a, float far, bool glow)
        {
            if (a < 0f || a > 1.1f)
                return;
            if (a < 0.2f)
            {
                V2 c = NodOn(o, f, 112f, 0f);
                EfBegin(c, 8f);
                EfPuff(c, 10f, 54f * (1f - a / 0.24f), (glow ? Game.NodVermilion : Rgba.White).WithAlpha(0.8f * (1f - a / 0.2f)));
                EfEnd();
            }
            for (int i = 0; i < 20; i++)
            {
                int k = i / 2, s = i % 2 == 0 ? 1 : -1;
                float b = a - 0.014f * k, up = b < 0f ? 0f : NodOut(b / 0.1f) * (1f - Mathf.Clamp01((b - 0.45f) / 0.45f));
                if (up <= 0.01f)
                    continue;
                float h = (30f + 13f * EfNoise(i * 3)) * (1.15f - 0.05f * k) * up, hot = Mathf.Clamp01(1f - b / 0.5f);
                V2 at = NodOn(o, f, (52f + 23f * k) * far + 4f * EfNoise(i), s * (9f + 4f * EfNoise(i * 7)));
                EfBegin(at, 4f);
                if (glow)
                    EfPuff(at, 6f, 15f, Game.NodVermilion.WithAlpha(0.3f * hot));
                else
                    EfCrystal(Nv(at, -3f), Nv(NodOn(at, f, (7f + 5f * EfNoise(i * 5)) * up, s * (11f + 6f * EfNoise(i * 11)) * up), h), 8.5f - 0.35f * k, NodStoneDark.Mix(Game.NodVermilion, 0.4f * hot),
                        NodStone.Mix(NodStoneLite, 0.3f), 0.55f, 0.9f, 0.25f, 5);
                EfEnd();
            }
            if (glow)
                return;
            for (int i = 0; i < 26; i++)
            {
                float v = a / (0.5f + 0.2f * EfNoise(i));
                if (v >= 1f)
                    continue;
                V2 at = NodOn(o, f, (50f + 210f * Mathf.Repeat(i * 0.618f, 1f)) * far + 20f * v, EfNoise(i * 3) * (12f + 52f * v));
                float z = 4f + (70f + 30f * EfNoise(i * 9)) * v - 84f * v * v;
                EfBegin(at, z);
                if (i % 3 == 0)
                    EfPuff(at, 8f + 12f * v, 8f + 12f * v, NodDirt.WithAlpha(0.3f * (1f - v)));
                else if (z > 0f)
                    EfShard(Nv(at, z), 3.4f + EfNoise(i * 5), a * 9f + i, NodStone.WithAlpha(1f));
                EfEnd();
            }
        }

        /// Suriage: a fan of light where the shots turn.
        void NodFan(V2 o, V2 f, float a, bool glow)
        {
            if (a < 0f || a > 0.26f)
                return;
            float u = a / 0.26f, r = 92f + 34f * NodOut(u);
            Rgba col = (glow ? Game.NodJade : Game.NodJade.Mix(Rgba.White, 0.5f)).WithAlpha(1f - u);
            EfBegin(o, 26f);
            for (int i = 0; i < 9; i++)
            {
                float span = (16f + 22f * Mathf.Sin(MathX.Pi * (i + 0.5f) / 9f)) * (1f - 0.4f * u);
                V2 d = V2.FromAngle(f.Angle - 0.72f + 0.18f * i);
                NodLens(Nv(o + d * r, 26f), Nv(o + d * (r + span), 26f), (glow ? 6f : 3f) * (1f - u), col);
            }
            EfEnd();
        }

        /// Issen: the held breath, light drawn in to the hip.
        void NodBreath(V2 hip, float t, bool glow)
        {
            if (t <= 0.1f || t >= 0.45f)
                return;
            float u = (t - 0.1f) / 0.35f;
            EfBegin(hip, 20f);
            for (int i = 0; i < 12; i++)
            {
                float v = Mathf.Repeat(u * 1.6f + i * 0.382f, 1f), z = 22f + 20f * EfNoise(i) * (1f - v);
                V2 d = V2.FromAngle(i * 2.4f);
                EfBar(Nv(hip + d * (74f * (1f - v)), z), Nv(hip + d * (74f * (1f - v) + 13f), z), glow ? 4f : 2f, 0.3f, Game.NodJade.WithAlpha(v * u), Game.NodJade.WithAlpha(0f));
            }
            EfEnd();
        }

        /// ... the line, and the line opening as it lands (`held`: it never does).
        void NodLine(V2 o, V2 f, float a, bool held, float far, bool glow)
        {
            const float Lands = 0.19f;
            if (a < 0f || a > 0.75f || held && a >= Lands)
                return;
            float open = Mathf.Clamp01((a - Lands) / 0.5f), w = a < 0.05f ? 16f - 200f * a : a < Lands ? 4.5f : 24f * (1f - open) * (1f - open);
            Vector3 p = Nv(NodOn(o, f, 18f, 0f), 24f), e = Nv(NodOn(o, f, 345f * far, 0f), 24f);
            EfBegin(NodOn(o, f, 165f, 0f), 24f);
            NodLens(p, e, (glow ? 2.6f : 1.5f) * w, Game.NodJade.WithAlpha((glow ? 0.45f : 0.7f) * (1f - open)));
            if (!glow)
                NodLens(p, e, w * 0.7f, Rgba.White.WithAlpha(1f - open));
            if (a >= Lands)
                for (int i = 0; i < 30; i++)
                {
                    float v = open * (1.2f + 0.5f * EfNoise(i));
                    if (v >= 1f)
                        continue;
                    V2 at = NodOn(o, f, (30f + 300f * Mathf.Repeat(i * 0.618f, 1f)) * far + 26f * v, EfNoise(i * 3) * 46f * NodOut(v));
                    float z = 24f + 30f * EfNoise(i * 7) * v - 10f * v * v;
                    if (glow)
                        EfPuff(at, z, 6f * (1f - v), Game.NodJade.WithAlpha(0.5f * (1f - v)));
                    else
                        EfShard(Nv(at, Mathf.Max(1f, z)), 4.6f * (1f - 0.6f * v), v * 7f + i, Game.NodJade.Mix(Rgba.White, 0.35f).WithAlpha(1f - v));
                }
            EfEnd();
        }

        /// Two feet sliding from `a` to `b`.
        void NodSkid(V2 a, V2 b, V2 f, float t)
        {
            if (t < 0f || t > 0.8f)
                return;
            float fade = 1f - t / 0.8f;
            V2 to = V2.Lerp(a, b, NodOut(t / 0.12f));
            for (int s = -1; s <= 1; s += 2)
                Line(NodOn(a, f, 0f, 8f * s), NodOn(to, f, 0f, 8f * s), 4f * fade + 0.5f, NodInk.WithAlpha(0.5f * fade));
        }

        /// Surge: the air it goes through.
        void NodRush(V2 o, V2 f, float t, bool glow)
        {
            if (t < 0f || t > 0.42f)
                return;
            float go = NodOut(t / 0.24f), fade = 1f - Mathf.Clamp01((t - 0.14f) / 0.28f);
            EfBegin(NodOn(o, f, 75f, 0f), 20f);
            for (int i = 0; i < 9; i++)
            {
                float y = 26f * EfNoise(i * 3 + 1), z = 10f + 34f * Mathf.Repeat(i * 0.41f, 1f);
                float x1 = 150f * go - 8f - 20f * Mathf.Repeat(i * 0.618f, 1f), x0 = x1 - (60f + 40f * Mathf.Repeat(i * 0.77f, 1f)) * go;
                EfBar(Nv(NodOn(o, f, x1, y), z), Nv(NodOn(o, f, x0, y), z), glow ? 5f : 2.6f, 0.3f, (i % 3 == 0 ? Game.NodVermilion : Game.NodSteel).WithAlpha((glow ? 0.35f : 0.8f) * fade), Game.NodSteel.WithAlpha(0f));
            }
            EfEnd();
            NodDust(o, t, 0.9f, glow);
        }
    }
}
