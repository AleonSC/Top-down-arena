using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the Bo Staff's moves throw up in the 3D view (Docs/BoStaffRework.md; the staff itself: BoStaffLook.cs; the moves: BoStaffPose.cs):
    ///   - the wake: both ends' own paths through the air (BoSee, told by WeaponBlender.cs where the staff was drawn), jade in River and amber in
    ///     Mountain, bright through a strike and faint outside it;
    ///   - in the air (BoDraw, both passes, from KtTrails) and on the floor (BoFloor, under everyone), by the move and its age.
    /// Nothing starts that a stance switch or the parry cut off (BoPress.Stop), and what was going on ends there.
    public partial class ArenaApp
    {
        struct BoAt { public Vector3 C, A, B; public float T, EA, EB, Reach; public int Stance; }
        readonly Dictionary<int, List<BoAt>> boPaths = new Dictionary<int, List<BoAt>>();
        const float BoWakeLife = 0.17f;

        static readonly Rgba BoFoam = new Rgba(0.86f, 1f, 0.9f), BoStone = new Rgba(0.42f, 0.38f, 0.33f), BoStoneLite = new Rgba(0.68f, 0.62f, 0.53f), BoDust = new Rgba(0.6f, 0.55f, 0.47f),
            BoGap = new Rgba(0.03f, 0.025f, 0.02f);

        /// The staff has just been drawn here (`at` its middle, along `x`, in the model's own space): one more point of its ends' wakes.
        void BoSee(Player p, WpItem w, Vector3 at, Vector3 x)
        {
            if (w.G == null || w.G.Name != "BoStaff" || PwLone || game == null)
                return;
            if (!boPaths.TryGetValue(p.Id, out var path))
                boPaths[p.Id] = path = new List<BoAt>();
            float now = KtClock;
            if (path.Count > 0 && path[path.Count - 1].T >= now)
                return;
            var b = BoSeen(p).Now;
            float len = BoNow(p).Len * BoHalfU, t = now - b.At, reach = 0f, on = b.M.Step == null ? 0f : 0.12f;
            foreach (var l in b.M.Lit)
                if (t >= l[0] && t <= l[1])
                {
                    on = 1f;
                    reach = Mathf.Max(reach, l[2] * b.Far);
                }
            var q = new BoAt { C = M3W(at), A = M3W(at + x * len), B = M3W(at - x * len), T = now, Reach = reach, Stance = t > 0.05f ? b.M.To : b.M.From };
            if (path.Count > 0)
            {
                var l = path[path.Count - 1];
                if (now - l.T > 0.15f || (q.C - l.C).magnitude > 260f)  // (moved by something else, or not drawn for a while)
                    path.Clear();
                else
                {
                    float dt = Mathf.Max(0.004f, now - l.T);
                    q.EA = on * Mathf.Clamp01(((q.A - l.A).magnitude / dt - 500f) / 800f);
                    q.EB = on * Mathf.Clamp01(((q.B - l.B).magnitude / dt - 500f) / 800f);
                }
            }
            path.Add(q);
            while (now - path[0].T > BoWakeLife)
                path.RemoveAt(0);
        }

        /// An end between two frames: its curve, kept as far from the staff's middle as it is (it goes a long way round in a frame).
        static Vector3 BoRound(bool a, BoAt q0, BoAt q1, BoAt q2, BoAt q3, float u, Vector3 mid)
        {
            Vector3 d1 = (a ? q1.A : q1.B) - q1.C, d2 = (a ? q2.A : q2.B) - q2.C;
            Vector3 q = NodCurve((a ? q0.A : q0.B) - q0.C, d1, d2, (a ? q3.A : q3.B) - q3.C, u);
            return mid + (q.sqrMagnitude < 1f ? q : q.normalized * Mathf.Lerp(d1.magnitude, d2.magnitude, u));
        }

        void BoWake(Player p, List<BoAt> path, bool glow)
        {
            const int Fine = 6;
            bool any = false;
            foreach (var c in path)
                any |= c.EA + c.EB > 0.01f && KtClock - c.T < BoWakeLife;
            if (!any)
                return;
            EfBegin(p.Disp);
            for (int end = 0; end < 2; end++)
                for (int i = 1; i < path.Count; i++)
                {
                    BoAt a = path[Mathf.Max(0, i - 2)], b = path[i - 1], c = path[i], d = path[Mathf.Min(path.Count - 1, i + 1)];
                    float e0 = end == 0 ? b.EA : b.EB, e1 = end == 0 ? c.EA : c.EB;
                    if (e0 + e1 < 0.02f)
                        continue;
                    Rgba body = BoLight[c.Stance], edge = BoPale[c.Stance], deep = body.Darkened(0.5f), rim = body.Mix(edge, 0.4f);
                    Vector3 p1 = end == 0 ? b.A : b.B, p0 = Vector3.Lerp(b.C, p1, 0.45f);
                    float ea = e0 * Mathf.Clamp01(1f - (KtClock - b.T) / BoWakeLife);
                    for (int k = 1; k <= Fine; k++)
                    {
                        float u = k / (float)Fine, e = Mathf.Lerp(e0, e1, u) * Mathf.Clamp01(1f - (KtClock - Mathf.Lerp(b.T, c.T, u)) / BoWakeLife);
                        Vector3 cc = NodCurve(a.C, b.C, c.C, d.C, u), q1 = BoRound(end == 0, a, b, c, d, u, cc), q0 = Vector3.Lerp(cc, q1, 0.45f);
                        EfSliceAt(new V2((p1.x + q1.x) * 0.5f, (p1.y + q1.y) * 0.5f));
                        Vector3 pm = Vector3.Lerp(p0, p1, 0.6f), qm = Vector3.Lerp(q0, q1, 0.6f);
                        if (glow)
                            TmStrip(pm, qm, q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), body.WithAlpha(0.5f * e), body.WithAlpha(0.5f * ea));
                        else
                        {
                            Vector3 pe = Vector3.Lerp(p0, p1, 0.88f), qe = Vector3.Lerp(q0, q1, 0.88f);
                            TmStrip(p0, q0, qm, pm, deep.WithAlpha(0f), deep.WithAlpha(0f), body.WithAlpha(0.34f * e), body.WithAlpha(0.34f * ea));
                            TmStrip(pm, qm, q1, p1, body.WithAlpha(0.34f * ea), body.WithAlpha(0.34f * e), rim.WithAlpha(0.8f * e), rim.WithAlpha(0.8f * ea));
                            TmStrip(pe, qe, q1, p1, edge.WithAlpha(0.15f * ea), edge.WithAlpha(0.15f * e), edge.WithAlpha(0.95f * e), edge.WithAlpha(0.95f * ea));
                            float far = end == 1 ? 0f : c.Reach - new V2(q1.x - p.Disp.X, q1.y - p.Disp.Y).Length;  // the air past the end, as far as it strikes
                            if (far > 4f)
                                TmStrip(p1, q1, q1 + (q1 - q0).normalized * far, p1 + (p1 - p0).normalized * far, body.WithAlpha(0.4f * ea), body.WithAlpha(0.4f * e), body.WithAlpha(0f), body.WithAlpha(0f));
                        }
                        p0 = q0; p1 = q1; ea = e;
                    }
                }
            EfEnd();
        }

        /// Seconds since this moment of the press; less than 0 before it, and for good when it was cut off before it.
        static float BoSince(BoPress n, float t, float moment) => n.Stop < moment ? -1f : t - moment;

        /// The Bo Staffs' wakes and what their moves throw in the air, from KtTrails: `glow` the additive pass, else the world's.
        void BoDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon.Id != WeaponId.BoStaff || p.Downed || !boViews.TryGetValue(p.Id, out var v))
                    continue;
                if (boPaths.TryGetValue(p.Id, out var path))
                    BoWake(p, path, glow);
                foreach (var n in v.Presses)
                {
                    float t = KtClock - n.At;
                    V2 o = n.O, f = V2.FromAngle(n.Aim);
                    switch (n.M.Code)
                    {
                        case 1: BoSkim(p.Disp, n.Aim, t, 0.15f, Mathf.Min(0.40f, n.Stop), glow); break;
                        case 2: BoMill(p.Disp, f, t, 0.10f, Mathf.Min(0.74f, n.Stop), glow); break;
                        case 3: BoDrawn(p.Disp, t, 0.14f, Mathf.Min(0.70f, n.Stop), BoSince(n, t, 0.76f), n.Far, glow); break;
                        case 4: BoGate(p.Disp, f, t, 0.18f, Mathf.Min(0.50f, n.Stop), glow); break;
                        case 8: BoRam(NodOn(o, f, 22f, 0f), f, BoSince(n, t, 0.155f), n.Far, glow); break;
                        case 9: NodDust(p.Disp, BoSince(n, t, 0.46f), 1f, glow); break;
                        case 10:
                            BoSlam(NodOn(o, f, 112f, 0f), 46f, BoSince(n, t, 0.2f), glow);
                            BoSlam(NodOn(o, f, 122f, 0f), 84f, BoSince(n, t, 0.62f), glow);
                            break;
                        case 11:
                            BoGrow(NodOn(o, f, 13f, 0f), t, 0.20f, Mathf.Min(0.56f, n.Stop), glow);
                            BoFallen(o, f, BoSince(n, t, 0.845f), n.Far, glow);
                            break;
                        case 12: BoWhirl(NodOn(o, f, BoMotion.Pole, 0f), n.Aim, t, 0.18f, 0.64f, Mathf.Min(0.64f, n.Stop), glow); break;
                    }
                }
            }
        }

        /// Under everyone (from the floor's pass): the Whirlpool's arms, the floor broken, the Floodgate's skids.
        void BoFloor()
        {
            if (!Ef3D || !fxOn)
                return;
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon.Id != WeaponId.BoStaff || !boViews.TryGetValue(p.Id, out var v))
                    continue;
                foreach (var n in v.Presses)
                {
                    float t = KtClock - n.At;
                    V2 o = n.O, f = V2.FromAngle(n.Aim);
                    switch (n.M.Code)
                    {
                        case 3: BoPool(p.Disp, t, 0.14f, Mathf.Min(0.70f, n.Stop), n.Far); break;
                        case 4: NodSkid(o, NodOn(o, f, 104f, 0f), f, BoSince(n, t, 0.2f)); break;
                        case 10:
                            BoScar(NodOn(o, f, 112f, 0f), 34f, BoSince(n, t, 0.2f));
                            BoScar(NodOn(o, f, 122f, 0f), 58f, BoSince(n, t, 0.62f));
                            break;
                        case 11: BoSplit(o, f, BoSince(n, t, 0.845f), n.Far); break;
                        case 12: BoScar(NodOn(o, f, BoMotion.Pole, 0f), 20f, BoSince(n, t, 0.12f)); break;
                    }
                }
            }
        }

        // --- What they throw up: from a place on the floor, `f` the way it goes, `a` the seconds since; or from `a` to `b` of the move, `t` into it ---

        /// The Ankle Reap: spray off the floor behind the low staff.
        void BoSkim(V2 o, float aim, float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.3f || glow)
                return;
            EfBegin(o, 4f);
            for (int i = 0; i < 26; i++)
            {
                float at = a + 0.25f * i / 26f, v = (t - at) / 0.32f;
                if (v < 0f || v >= 1f || at > b)
                    continue;
                V2 d = V2.FromAngle(aim + (20f - 360f * KtSoft(i / 26f)) * Mathf.Deg2Rad), s = new V2(d.Y, -d.X), q = o + d * (84f + 30f * EfNoise(i) + 26f * v) + s * (20f * v);
                EfPuff(q, 3f + 10f * v, 6f + 8f * v, BoDust.WithAlpha(0.32f * (1f - v)));
                if (i % 2 == 0)
                {
                    Vector3 w = Nv(q + d * 6f, 3f + 60f * v * (1f - v));
                    EfBar(w, w - new Vector3(d.X * 7f, d.Y * 7f, 3f), 2.4f * (1f - v), 0.4f, BoFoam.WithAlpha(1f - v), BoLight[0].WithAlpha(0f));
                }
            }
            EfEnd();
        }

        /// The Water Wheel: curls of light round its plane, drops thrown off its rim.
        void BoMill(V2 o, V2 f, float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.15f)
                return;
            float on = Mathf.Clamp01((t - a) / 0.08f) * Mathf.Clamp01((b + 0.15f - t) / 0.2f);
            Vector3 c = Nv(NodOn(o, f, 22f, 0f), 35f), e1 = new Vector3(-f.Y, f.X, 0f), e2 = new Vector3(-0.72f * f.X, -0.72f * f.Y, 0.7f);
            EfBegin(new V2(c.x, c.y), c.z);
            for (int k = 0; k < 4; k++)
            {
                const int N = 14;
                float g0 = -t * 26f + k * MathX.Tau / 4f, r = 60f - 11f * (k % 2), thick = glow ? 9f : 4f;
                Rgba col = (k % 2 == 0 ? BoLight[0] : BoFoam);
                Vector3 was = Vector3.zero;
                for (int i = 0; i <= N; i++)
                {
                    float w = i / (float)N, g = g0 + 1.5f * w;
                    Vector3 q = c + (e1 * Mathf.Cos(g) + e2 * Mathf.Sin(g)) * (r + 4f * w);
                    q.z = Mathf.Max(2f, q.z);
                    if (i > 0)
                        EfBar(was, q, thick * (1f - w + 1f / N), thick * (1f - w), col.WithAlpha((glow ? 0.28f : 0.7f) * on * (1f - w)), col.WithAlpha((glow ? 0.28f : 0.7f) * on * (1f - w)));
                    was = q;
                }
            }
            if (!glow)
                for (int i = 0; i < 20; i++)
                {
                    float at = t * 3.1f + i * 0.382f, v = Mathf.Repeat(at, 1f), g = i * 2.4f + Mathf.Floor(at) * 1.3f;
                    Vector3 d = e1 * Mathf.Cos(g) + e2 * Mathf.Sin(g), q = c + d * (62f + 40f * v) + new Vector3(0f, 0f, -14f * v * v);
                    if (q.z > 1f)
                        EfBar(q, q - d * 9f, 2.6f * (1f - v), 0.3f, BoFoam.WithAlpha(on * (1f - v)), BoLight[0].WithAlpha(0f));
                }
            EfEnd();
        }

        /// The Whirlpool: arms of light on the floor turning in to its feet.
        void BoPool(V2 o, float t, float a, float b, float far)
        {
            if (t < a || t > b + 0.12f)
                return;
            float on = Mathf.Clamp01((t - a) / 0.14f) * Mathf.Clamp01((b + 0.12f - t) / 0.16f);
            for (int k = 0; k < 5; k++)
            {
                const int N = 18;
                float g0 = -(t - a) * 9f + k * MathX.Tau / 5f;
                V2 was = V2.Zero;
                for (int i = 0; i <= N; i++)
                {
                    float w = i / (float)N, s = Mathf.Sin(MathX.Pi * w);
                    V2 q = o + V2.FromAngle(g0 + 2.1f * w) * (32f + 150f * far * w);
                    if (i > 0)
                    {
                        Line(was, q, 9f * s + 1f, BoLight[0].WithAlpha(0.22f * on * s));
                        Line(was, q, 2.6f * s + 0.4f, BoFoam.WithAlpha(0.75f * on * s));
                    }
                    was = q;
                }
            }
        }

        /// ... what it draws in off the floor; and `hit` s after its last turn began to land, the ring of it going out.
        void BoDrawn(V2 o, float t, float a, float b, float hit, float far, bool glow)
        {
            if (t > a && t < b)
            {
                float on = Mathf.Clamp01((t - a) / 0.1f) * Mathf.Clamp01((b - t) / 0.1f);
                EfBegin(o, 12f);
                for (int i = 0; i < 34; i++)
                {
                    float v = Mathf.Repeat((t - a) * 2.2f + i * 0.618f, 1f), r = 176f * far * (1f - v) + 26f * v, g = i * 2.4f - 2.6f * v, z = 5f + 26f * v * v;
                    EfBar(Nv(o + V2.FromAngle(g) * r, z), Nv(o + V2.FromAngle(g + 0.16f) * (r + 9f), z - 2f), glow ? 5f : 2.5f, 0.3f, (i % 3 == 0 ? BoFoam : BoLight[0]).WithAlpha((glow ? 0.25f : 0.85f) * on * v), BoLight[0].WithAlpha(0f));
                }
                EfEnd();
            }
            float u = hit / 0.34f, k = 1f - u;
            if (u < 0f || u >= 1f)
                return;
            EfBegin(o, 6f);
            EfWave(o, 60f + 100f * far * NodOut(u), (glow ? 30f : 22f) * k + 2f, BoLight[0].WithAlpha((glow ? 0.35f : 0.6f) * k));
            if (!glow)
                EfWave(o, 57f + 100f * far * NodOut(u), 9f * k + 1f, Rgba.White.WithAlpha(0.8f * k));
            EfEnd();
        }

        /// The Ram: what its end drives ahead of it.
        void BoRam(V2 o, V2 f, float a, float far, bool glow)
        {
            if (a < 0f || a > 0.3f)
                return;
            float u = a / 0.3f, k = 1f - u;
            Rgba gold = BoLight[1];
            V2 tip = NodOn(o, f, 134f, 0f), to = NodOn(o, f, 134f + (196f * far - 152f) * NodOut(a / 0.07f), 0f);
            EfBegin(tip, 25f);
            if (a < 0.13f)
                EfPuff(NodOn(tip, f, 12f, 0f), 25f, 34f * (1f - a / 0.16f), (glow ? gold : Rgba.White).WithAlpha(0.85f * (1f - a / 0.13f)));
            NodLens(Nv(NodOn(o, f, 40f, 0f), 25f), Nv(to, 25f), (glow ? 20f : 10f) * k, gold.WithAlpha((glow ? 0.45f : 0.75f) * k));
            if (!glow)
                NodLens(Nv(NodOn(o, f, 60f, 0f), 25f), Nv(to, 25f), 4f * k, Rgba.White.WithAlpha(k));
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f, y = 0.66f * Mathf.Cos(g);
                Vector3 d = new Vector3(0.75f * f.X - y * f.Y, 0.75f * f.Y + y * f.X, 0.66f * Mathf.Sin(g)), q = Nv(tip, 25f) + d * (16f + 52f * NodOut(u));
                EfBar(q, q - d * (22f * k), (glow ? 5f : 2.6f) * k, 0.3f, BoPale[1].WithAlpha((glow ? 0.4f : 0.95f) * k), gold.WithAlpha(0f));
            }
            for (int ring = 0; ring < 2; ring++)
            {
                float r = (18f + 17f * ring) * NodOut(u) + 4f, w = (glow ? 6f : 3f) * k;
                Rgba col = gold.WithAlpha((glow ? 0.3f : 0.85f) * k);
                Vector3 was = Vector3.zero;
                for (int i = 0; i <= 18; i++)
                {
                    float g = i * MathX.Tau / 18f;
                    Vector3 q = Nv(NodOn(tip, f, 18f - 24f * ring, Mathf.Cos(g) * r), 25f + Mathf.Sin(g) * r);
                    if (i > 0)
                        EfBar(was, q, w, w, col, col);
                    was = q;
                }
            }
            EfEnd();
        }

        /// The floor broken round where the staff lands.
        void BoScar(V2 c, float r, float a)
        {
            if (a < 0f || a > 0.8f)
                return;
            float g = NodOut(a / 0.08f), cool = Mathf.Clamp01((0.8f - a) / 0.5f), hot = Mathf.Clamp01(1f - a / 0.5f);
            for (int i = 0; i < 9; i++)
            {
                float w = i * MathX.Tau / 9f + 0.35f * EfNoise(i * 3), l = r * (0.75f + 0.3f * EfNoise(i * 7)) * g;
                V2 was = c;
                for (int k = 1; k <= 3; k++)
                {
                    V2 q = c + V2.FromAngle(w + 0.22f * EfNoise(i * 5 + k)) * (l * k / 3f);
                    Line(was, q, (5f - 1.3f * k) * Mathf.Min(1.2f, r / 60f) + 0.8f, BoGap.WithAlpha(0.88f * cool));
                    if (hot > 0f)
                        Line(was, q, 1.7f - 0.4f * k, BoLight[1].WithAlpha(0.95f * hot));
                    was = q;
                }
            }
        }

        void BoSlam(V2 c, float r, float a, bool glow)
        {
            if (a < 0f || a > 0.8f)
                return;
            float u = Mathf.Clamp01(a / 0.34f), k = 1f - u;
            EfBegin(c, 6f);
            if (k > 0f)
            {
                EfWave(c, r * NodOut(u), (glow ? 26f : 18f) * (0.3f + 0.7f * k) * Mathf.Min(1.2f, r / 80f), BoLight[1].WithAlpha((glow ? 0.4f : 0.7f) * k));
                if (!glow)
                    EfWave(c, r * 0.96f * NodOut(u), 7f * k + 1f, Rgba.White.WithAlpha(0.85f * k));
            }
            if (a < 0.11f)
                EfPuff(c, 9f, r * 0.34f * (1f - a / 0.14f), (glow ? BoLight[1] : Rgba.White).WithAlpha(0.85f * (1f - a / 0.11f)));
            if (!glow)
                for (int i = 0; i < (int)(8 + r / 9f); i++)
                {
                    float v = a / (0.5f + 0.14f * EfNoise(i));
                    if (v >= 1f)
                        continue;
                    V2 d = V2.FromAngle(i * 2.4f);
                    EfPuff(c + d * (r * (0.3f + 0.75f * NodOut(v))), 4f + 13f * v, 5f + 9f * v, BoDust.WithAlpha(0.3f * (1f - v)));
                    if (i % 2 == 0)
                        EfShard(Nv(c + d * (r * (0.2f + 0.7f * v)), Mathf.Max(1f, 3f + (76f + 30f * EfNoise(i * 7)) * 1.6f * v * (1f - v))), 3.6f, a * 9f + i, i % 4 == 0 ? BoStoneLite : BoStone);
                }
            EfEnd();
        }

        /// The Heaven Pillar growing: light gathering round its foot and running up it.
        void BoGrow(V2 c, float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.25f)
                return;
            float u = Mathf.Clamp01((t - a) / 0.36f), on = Mathf.Clamp01((t - a) / 0.08f) * Mathf.Clamp01((b + 0.25f - t) / 0.25f);
            EfBegin(c, 8f);
            EfPillar(c, (glow ? 54f : 30f) * (0.5f + 0.5f * u), 330f * NodOut(u * 1.3f), BoLight[1].WithAlpha((glow ? 0.34f : 0.3f) * on));
            for (int k = 0; k < 2; k++)
            {
                float w = Mathf.Repeat(u * 2f + 0.5f * k, 1f);
                EfWave(c, 74f * (1f - w) + 12f, 10f * w + 2f, BoLight[1].WithAlpha((glow ? 0.25f : 0.6f) * on * w));
            }
            if (!glow)
                for (int i = 0; i < 22; i++)
                {
                    float w = Mathf.Repeat(u * 2.2f + i * 0.382f, 1f), z = 4f + 250f * w * u;
                    V2 q = c + V2.FromAngle(i * 2.4f + 3f * w) * (26f * (1f - w) + 7f);
                    EfBar(Nv(q, z), Nv(q, z - 16f), 2.6f * (1f - w), 0.3f, BoPale[1].WithAlpha(on * (1f - 0.6f * w)), BoLight[1].WithAlpha(0f));
                }
            EfEnd();
        }

        /// ... and where it fell: the whole line of the floor.
        void BoSplit(V2 o, V2 f, float a, float far)
        {
            if (a < 0f || a > 0.78f)
                return;
            float g = NodOut(a / 0.05f), cool = Mathf.Clamp01((0.78f - a) / 0.35f), hot = Mathf.Clamp01(1f - a / 0.55f), end = 330f * far;
            V2 p = NodOn(o, f, 40f, 0f), q = NodOn(o, f, 40f + (end - 40f) * g, 0f);
            Line(p, q, 17f, BoGap.WithAlpha(0.7f * cool));
            if (hot > 0f)
                Line(p, q, 7f, BoLight[1].WithAlpha(0.8f * hot));
            for (int i = 0; 54f + 20f * i <= end * g; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, x = 54f + 20f * i;
                V2 k = NodOn(o, f, x, 7f * s), e = NodOn(o, f, x + 14f * EfNoise(i * 3), s * (31f + 14f * EfNoise(i * 5)));
                Line(k, e, 4.2f, BoGap.WithAlpha(0.85f * cool));
                if (hot > 0.1f)
                    Line(k, e, 1.6f, BoLight[1].WithAlpha(hot));
            }
        }

        void BoFallen(V2 o, V2 f, float a, float far, bool glow)
        {
            if (a < 0f || a > 1f)
                return;
            float end = 330f * far;
            for (int i = 0; 60f + 25f * i < end + 10f; i++)
            {
                V2 c = NodOn(o, f, 60f + 25f * i, 0f);
                EfBegin(c, 5f);
                if (a < 0.16f)
                    EfPuff(c, 10f, (i % 2 == 0 ? 24f : 15f) * (1f - a / 0.2f), (glow ? BoLight[1] : BoPale[1]).WithAlpha((glow ? 0.28f : 0.42f) * (1f - a / 0.16f)));
                if (!glow)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float v = a / (0.55f + 0.15f * EfNoise(i * 2 + s));
                        if (v >= 1f)
                            continue;
                        EfPuff(NodOn(c, f, 10f * EfNoise(i), s * (14f + 62f * NodOut(v))), 5f + 20f * v, 9f + 14f * v, BoDust.WithAlpha(0.34f * (1f - v)));
                        EfShard(Nv(NodOn(c, f, 6f * EfNoise(i * 3), s * (10f + 46f * v)), Mathf.Max(1f, 4f + (110f + 40f * EfNoise(i * 7 + s)) * 1.5f * v * (1f - v))), 4.6f + 1.4f * EfNoise(i), a * 9f + i, i % 3 == 0 ? BoStoneLite : BoStone);
                    }
                EfEnd();
            }
            float u = a / 0.3f, k = 1f - u;
            if (u >= 1f)
                return;
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s * (12f + 60f * NodOut(u)), z = 8f + 6f * k;
                EfBegin(NodOn(o, f, 0.59f * end, y), 8f);
                NodLens(Nv(NodOn(o, f, 45f, y), z), Nv(NodOn(o, f, end + 15f, y), z), (glow ? 20f : 9f) * k, BoLight[1].WithAlpha((glow ? 0.4f : 0.8f) * k));
                EfEnd();
            }
        }

        /// The Pole Kick: the air its feet go round in (`b` the end of its swing, `stop` where it was cut off).
        void BoWhirl(V2 c, float aim, float t, float a, float b, float stop, bool glow)
        {
            if (t < a || t > stop + 0.16f)
                return;
            const int N = 22;
            float s = BoMotion.Round(Mathf.Clamp01((Mathf.Min(t, stop) - a + 0.02f) / (b - a + 0.02f))), head = aim + MathX.Pi - MathX.Tau * s, span = Mathf.Min(3.4f, MathX.Tau * s + 0.1f);
            float on = Mathf.Clamp01((t - a) / 0.06f) * Mathf.Clamp01((stop + 0.16f - t) / 0.16f);
            Rgba gold = BoLight[1], pale = BoPale[1];
            EfBegin(c, 30f);
            for (int i = 0; i < N; i++)
            {
                float w0 = i / (float)N, w1 = (i + 1f) / N, f0 = on * (1f - w0) * (1f - w0), f1 = on * (1f - w1) * (1f - w1);
                V2 d0 = V2.FromAngle(head + span * w0), d1 = V2.FromAngle(head + span * w1);
                EfSliceAt(c + d0 * 80f);
                if (glow)
                {
                    TmStrip(Nv(c + d0 * 56f, 32f), Nv(c + d1 * 56f, 32f), Nv(c + d1 * 104f, 32f), Nv(c + d0 * 104f, 32f), gold.WithAlpha(0f), gold.WithAlpha(0f), gold.WithAlpha(0.45f * f1), gold.WithAlpha(0.45f * f0));
                    continue;
                }
                TmStrip(Nv(c + d0 * 50f, 32f), Nv(c + d1 * 50f, 32f), Nv(c + d1 * 98f, 32f), Nv(c + d0 * 98f, 32f), gold.WithAlpha(0f), gold.WithAlpha(0f), gold.WithAlpha(0.6f * f1), gold.WithAlpha(0.6f * f0));
                TmStrip(Nv(c + d0 * 90f, 32f), Nv(c + d1 * 90f, 32f), Nv(c + d1 * 102f, 32f), Nv(c + d0 * 102f, 32f), pale.WithAlpha(0f), pale.WithAlpha(0f), pale.WithAlpha(0.95f * f1), pale.WithAlpha(0.95f * f0));
            }
            EfEnd();
        }

        /// The Floodgate: the wave it pushes along, and on ahead when it stops.
        void BoGate(V2 o, V2 f, float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.3f)
                return;
            const int N = 20;
            float on = Mathf.Clamp01((t - a) / 0.05f) * Mathf.Clamp01((b + 0.3f - t) / 0.3f), x0 = 34f + 130f * NodOut((t - b) / 0.3f);
            V2 c = NodOn(o, f, x0, 0f);
            EfBegin(c, 16f);
            for (int k = 0; k < 3; k++)
            {
                float half = 74f + 7f * k, h = (46f - 10f * k) * on, al = (glow ? 0.34f : 0.8f) * on * (1f - 0.22f * k);
                Rgba col = k == 1 ? BoFoam : BoLight[0];
                Func<float, float, Vector3> at = (v, z) => Nv(NodOn(o, f, x0 + 11f * k - 24f * v * v + z * 0.35f + 1.6f * Mathf.Sin(t * 22f + v * 5f + k), v * half), z * (1f - 0.55f * v * v) + 2f);
                for (int i = 0; i < N; i++)
                {
                    float v0 = -1f + 2f * i / N, v1 = -1f + 2f * (i + 1f) / N;
                    Vector3 p0 = at(v0, 0f), p1 = at(v1, 0f), q0 = at(v0, h * 0.8f), q1 = at(v1, h * 0.8f);
                    EfSliceAt(new V2(p0.x, p0.y));
                    TmStrip(p0, p1, q1, q0, col.WithAlpha(0.1f * al), col.WithAlpha(0.1f * al), col.WithAlpha(al), col.WithAlpha(al));
                    if (!glow)
                        TmStrip(q0, q1, at(v1, h), at(v0, h), BoFoam.WithAlpha(0.9f * on), BoFoam.WithAlpha(0.9f * on), BoFoam.WithAlpha(0.2f * on), BoFoam.WithAlpha(0.2f * on));
                }
            }
            if (!glow)
                for (int i = 0; i < 18; i++)
                {
                    float w = t * 3.4f + i * 0.382f, v = Mathf.Repeat(w, 1f);
                    EfPuff(NodOn(c, f, 6f - 20f * v, 74f * EfNoise(i * 3 + (int)w)), 4f + 52f * v * (1f - v), 5f + 6f * v, BoFoam.WithAlpha(0.35f * on * (1f - v)));
                }
            EfEnd();
        }
    }
}
