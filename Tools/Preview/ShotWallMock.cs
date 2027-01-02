using System; using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine;
// The tank Hemomancer's Blood Wall reworked, two ways (Docs/BloodWallRework.md): `w-fall` Bloodfall, `w-thorns` Bramble Run. They play on the Blood Blast mockup's stage (ShotBlastMock.cs) with its
// blood (ShotBlastBlood.cs); blastmock.sh runs them by id. A mockup: no rules are played. The game has `w-fall` (BloodWall.cs, BloodWallLook.cs).
namespace Arena
{
    public static partial class BlastMocks
    {
        static bool wall; const float WallTurn = -0.62f, WallZoom = 2.35f; static readonly V2 WallLook = new V2(58f, -72f);
        static readonly Vector2[] WallFoes = { new Vector2(226f, -96f), new Vector2(252f, -44f), new Vector2(222f, 4f), new Vector2(256f, 48f), new Vector2(228f, 98f), new Vector2(286f, 12f) };
        /// Where the wall stands at `u` (0-1 along it), and its way towards the enemies there.
        sealed class Line_ { public Func<float, Vector3> At; public Vector3 Out(float u) { Vector3 d = At(Mathf.Min(1f, u + 0.01f)) - At(Mathf.Max(0f, u - 0.01f)); return V(d.y, -d.x).normalized; } }
        struct Touch { public int K; public float T, U; public Vector3 P; }

        /// The enemies walk at him; one that comes up against the wall is thrown back off it, gets up and tries again. `up`: does it stand at u by then. Gives every time one was hit.
        static List<Touch> Rush(Line_ w, Func<float, float, bool> up, float go, float end, float pace)
        {
            var all = new List<Touch>(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int k = 0; k < m.Foes.Count; k++)
            {
                Vector3 p = m.Foes[k].Stand, v = Vector3.zero; float air = -1f, rest = 0f, z = 0f; int n = 0; var s = new StringBuilder("h "); const float dt = 1f / 60f;
                for (int i = 0; i * dt < m.Len + 0.2f; i++)
                {
                    float t = i * dt; if (i % 2 == 0) { if (i > 0) s.Append(','); s.Append(string.Format(inv, "{0:0.000} {1:0.0} {2:0.0} {3:0.0}", t, p.x, p.y, z)); }
                    if (air >= 0f) { air += dt; float q = air / 0.42f; z = q < 1f ? 24f * 4f * q * (1f - q) : 0f; p += v * ((1f - Mathf.Min(1f, q)) * dt); if (q >= 1f) { air = -1f; rest = 0.3f + 0.25f * R(k, 60 + n); } continue; }
                    if (rest > 0f) { rest -= dt; continue; } if (t < go + 0.07f * k || t > end) continue;
                    p += V(-1f, 0f) * (pace * (0.85f + 0.3f * R(k, 61)) * dt) + V(0f, 5f * Mathf.Sin(t * 3f + k)) * dt;
                    float best = 1e9f, at = 0f; for (int j = 0; j <= 80; j++) { float u = j / 80f; if (!up(u, t)) continue; var d = w.At(u) - p; d.z = 0f; if (d.magnitude < best) { best = d.magnitude; at = u; } }
                    if (best > 27f) continue; all.Add(new Touch { K = k, T = t, U = at, P = p }); n++; air = 0f; v = (w.Out(at) + V(0f, 0.35f * N(k, 62 + n))).normalized * 235f;
                }
                m.Foes[k].Way = new ArenaApp.KtClip(s.ToString());
            }
            foreach (var c in all) { Hit(c.K, c.T, 0f, 1.05f, 0f, 2.4f); m.Foes[c.K].Struck.Add(c.T); stun.Add(V(c.K, c.T + 0.36f, c.T + 0.75f)); Spurt(c.T, c.P + V(-8f, 0f, 24f), w.Out(c.U) + V(0f, 0f, 0.7f), 12, 200f); }
            return all;
        }
        /// Their shots at him, every one stopped where it meets the wall: where (u, z) and when.
        static List<Vector4> Volleys(Line_ w, Func<float, float, bool> up, float from, float to, float every, float high)
        {
            var l = new List<Vector4>(); int i = 0; for (float t = from; t < to; t += every, i++)
            {
                int k = (i * 5 + 2) % m.Foes.Count; Vector3 a = m.Foes[k].At(t) + V(-12f, 0f, 24f), b = m.Base(t) + V(0f, 14f * N(i, 70), 24f), d = b - a; d.z = 0f; float len = d.magnitude; d = d / len; float best = 1e9f, at = 0f, far = 0f;
                for (int j = 0; j <= 160; j++) { float u = j / 160f; var q = w.At(u) - a; q.z = 0f; float along = Vector3.Dot(q, d), off = (q - d * along).magnitude; if (along > 6f && along < len && off < best) { best = off; at = u; far = along; } }
                if (best > 6f || a.z > 30f) continue; float hit = t + (far - 7f) / 250f; if (!up(at, hit - 0.05f)) continue; var p = a + d * (far - 7f); p.z = high;
                a.z = high; m.Shots.Add(new LightMock.Shot_ { From = t, To = hit, A = a, B = p }); l.Add(new Vector4(at, high, hit, i)); Spurt(hit, p, w.Out(at) + V(0f, 0f, 0.5f), 7, 130f); Flash(hit, p, 15f);
            }
            return l;
        }

        static void WallMoves()
        {
            if (Moves.ContainsKey("w-fall")) return;
            Moves["w-fall"] = new Move { Name = "Bloodfall", Len = 5.9f, Do = t => {
                    float tear = t + 0.24f, up = t + 0.5f, end = t + 4.5f; var w = new Line_ { At = u => { float q = 2f * u - 1f; return V(104f - 42f * q * q, 156f * q); } };
                    Func<float, float, float> tall = (u, x) => { float q = Mathf.Abs(2f * u - 1f), g = Spring((x - up - 0.2f * q) / 0.3f) * (1f - Mathf.Pow(Mathf.Clamp01((x - end - 0.12f * (1f - q)) / 0.26f), 2f)); return 84f * g * (1f - 0.5f * q * q) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(q, 5f)), 0.6f); };
                    Func<float, float, bool> there = (u, x) => x > up + 0.1f + 0.2f * Mathf.Abs(2f * u - 1f) && x < end; var hits = Rush(w, there, t + 0.3f, end - 0.1f, 92f); var rings = Volleys(w, there, t + 0.45f, end - 0.4f, 0.08f, 30f);
                    foreach (var c in hits) rings.Add(new Vector4(c.U, 26f, c.T - 0.05f, 2f));
                    Pay(tear); floor.Add(app => app.WmWound(w.At, tear, tear + 0.16f, end + 0.5f)); Shake(tear + 0.06f, 4f, 0.04f); Shake(up + 0.03f, 12f, 0.07f);
                    for (int i = 0; i < 90; i++) { float u = R(i, 80), q = Mathf.Abs(2f * u - 1f); Drop(up + 0.2f * q + 0.1f * R(i, 81), w.At(u) + V(0f, 0f, 20f), w.Out(u) * (110f * N(i, 82)) + V(0f, 0f, 190f + 210f * R(i, 83)), 1.4f + 3.2f * R(i, 84) * R(i, 85)); }
                    for (int i = 0; i < 9; i++) { float u = (i + 0.5f) / 9f; Crown(up + 0.2f * Mathf.Abs(2f * u - 1f), w.At(u), 13f, 30f); }
                    Fx(up, end + 0.42f, (app, glow, x) => app.WmCurtain(w.At, w.Out, tall, rings, x, glow));
                    foreach (var c in hits) { var c_ = c; Fx(c.T - 0.14f, c.T + 0.5f, (app, glow, x) => app.WmGrab(w.At(c_.U), c_.P + V(0f, 0f, 27f), x - c_.T, c_.K, glow)); }
                    float fell = end + 0.24f; Shake(fell, 9f, 0.05f); for (int i = 0; i < 11; i++) { float u = (i + 0.5f) / 11f; Crown(fell + 0.03f * R(i, 86), w.At(u), 18f, 34f); } floor.Add(app => app.WmSpill(w.At, 24f, fell, t + 5.9f)); for (int i = 0; i < 70; i++) { float u = R(i, 90); Drop(fell, w.At(u) + V(0f, 0f, 8f), w.Out(u) * (170f * N(i, 91)) + V(0f, 0f, 60f + 150f * R(i, 92)), 1.4f + 2.8f * R(i, 93) * R(i, 94)); } },
                Body = "h .12 15 -8 20,.2 19 -12 13,.28 18 12 11,.36 9 27 14,.44 10 24 13,.56 12 18 44,.66 8 17 56,1.1 9 18 54,1.35 11 18 40,1.6 13 12 23|l .12 17 9 20,.2 20 13 13,.28 18 -12 11,.36 9 -27 14,.44 10 -24 13,.56 12 -18 44,.66 8 -17 56,1.1 9 -18 54,1.35 11 -18 40,1.6 14 -11 25"
                     + "|b .2 40 -40,.28 0 -50,.36 -60 -40,.56 0 60,.66 20 80,1.1 20 80,1.6 0 10|B .2 -40 -40,.28 0 -50,.36 60 -40,.56 0 60,.66 -20 80,1.1 -20 80,1.6 0 10|n .12 24,.2 38,.36 42,.44 44,.58 -6,.68 -18,1.1 -14,1.6 12|c .12 7,.2 11,.36 11.5,.46 12,.6 1,.7 0,1.1 1,1.6 4|w .2 0,1.3 0,1.6 8|u .48 0,.6 6,.72 0|R .12 -9 9 0,.44 -10 10 0,1.2 -10 10 0,1.5 -6 7 0|L .12 10 -8 0,.44 11 -9 0,1.2 11 -9 0,1.5 7 -6 0"
                     + "|g .1 .6,.24 1,.5 1,.9 .6,1.3 0|e .18 0,.21 1,.38 1,.5 .6,1.1 .6,1.3 0|E .18 0,.21 1,.38 1,.5 .6,1.1 .6,1.3 0" };

            const float Go = 0.34f, Stop_ = 2.3f; var feet = HealMocks.Run(0f, Stop_ - Go, 0.26f, false).Split('|').Where(x => x.Length > 1).ToArray(); var ci = System.Globalization.CultureInfo.InvariantCulture;
            Func<string, string> later = s => string.Join(",", s.Substring(1).Trim().Split(',').Select(k => { var q = k.Trim().Split(' '); q[0] = (float.Parse(q[0], ci) + Go).ToString("0.000", ci); return string.Join(" ", q); }).ToArray());
            Moves["w-thorns"] = new Move { Name = "Bramble Run", Len = 5.9f, Do = t => {
                    float go = t + Go, stop = t + Stop_, end = t + 4.55f; var w = new Line_ { At = u => V(62f + 30f * Mathf.Sin(u * 3.3f) - 12f * u, -152f + 304f * u) }; Func<float, float> run = x => { float u = Mathf.Clamp01((x - go) / (stop - go)); return u < 0.1f ? 5f * u * u : 0.05f + (u - 0.1f) * 0.95f / 0.9f; };
                    m.Base = x => w.At(run(x)) + V(0f, 0f); Func<float, float> when = u => { float a = go, b = stop; for (int i = 0; i < 18; i++) { float c = (a + b) * 0.5f; if (run(c) < u) a = c; else b = c; } return a; };
                    var born = Enumerable.Range(0, 81).Select(j => when(Mathf.Min(1f, j / 80f + 0.06f))).ToArray(); Func<float, float> at = u => born[Mathf.Clamp(Mathf.RoundToInt(u * 80f), 0, 80)];
                    Func<float, float, bool> there = (u, x) => u < 0.95f && x > at(u) && x < end; var hits = Rush(w, there, t + 0.1f, end - 0.1f, 104f); Volleys(w, there, t + 0.6f, end - 0.4f, 0.08f, 28f);
                    for (int i = 0; i < 34; i++) health.Add(new Vector2(go + (stop - go) * i / 34f, -0.0052f)); Spurt(go - 0.12f, Hand(go - 0.12f, 1), V(0f, 0f, 1f), 14, 120f);
                    floor.Add(app => app.WmWound(u => w.At(u * Mathf.Max(0.01f, run(Mathf.Min(ArenaApp.LkT, stop)))), go, go + 0.05f, end + 0.6f)); Shake(go, 4f); Shake(stop + 0.14f, 10f, 0.07f);
                    for (int i = 0; i < 26; i++) { float u = (i + 0.4f) / 27f, x = at(u); Geyser(x - 0.03f, w.At(u), w.Out(u) * (16f * N(i, 95)), 46f + 26f * R(i, 96), 7f); if (i % 2 == 0) { Crown(x, w.At(u), 11f, 22f); Shake(x, 1.8f); } Spurt(x, w.At(u) + V(0f, 0f, 8f), V(0f, 0f, 1f), 5, 210f); }
                    Fx(go, end + 0.5f, (app, glow, x) => app.WmBramble(w.At, w.Out, at, x, stop + 0.14f, end, glow));
                    foreach (var c in hits) { var c_ = c; Fx(c.T - 0.07f, c.T + 0.5f, (app, glow, x) => app.WmLance(w.At(c_.U), c_.P + V(0f, 0f, 30f), x - c_.T, c_.K, glow)); }
                    for (int i = 0; i < 110; i++) { float u = 0.95f * R(i, 97); Drop(end + 0.3f * R(i, 98), w.At(u) + w.Out(u) * (14f * N(i, 99)) + V(0f, 0f, 10f + 56f * R(i, 100)), V(40f * N(i, 101), 40f * N(i, 102), 40f * R(i, 103)), 1.4f + 2.6f * R(i, 104) * R(i, 105)); } floor.Add(app => app.WmSpill(u => w.At(0.95f * u), 19f, end + 0.12f, t + 5.9f)); },
                Body = "h .12 12 8 34,.2 8 12 36,.3 2 18 15,.34 -6 19 9,.9 -8 19 8,1.5 -6 20 8,2.1 -8 19 8,2.3 -4 18 12,2.38 10 16 44,2.46 17 9 36,2.54 18 7 26,2.9 17 8 27,3.3 13 12 23|l .12 15 4 33,.2 16 -6 30,.34 15 -12 32,.9 12 -13 28,1.5 16 -12 32,2.1 12 -13 28,2.38 12 -14 30,3.3 14 -11 25|b .2 40 60,.3 120 -40,.34 160 -50,2.3 160 -50,2.4 30 70,2.54 0 20,3.3 0 10"
                     + "|y .1 0,.3 82,.6 64,1.2 84,1.8 98,2.24 104,2.42 20,2.54 0|w .2 -10,.34 24,2.2 24,2.4 -20,2.54 14,3.3 8|n .2 -4,.34 24,.5 28,2.16 26,2.3 -6,2.54 24,2.9 20,3.3 12|c .2 2,.34 7,2.16 6.5,2.3 9,2.54 8,3.3 4|s .34 8,2.2 8,2.5 0"
                     + "|R .1 -6 7 0,.3 -8 7 0," + later(feet[0]).Split(new[] { ',' }, 2)[1] + "," + (Stop_ + 0.14f).ToString("0.00", ci) + " -11 9 0,3.1 -11 9 0,3.3 -6 7 0|L .1 7 -6 0,.3 8 -6 0," + later(feet[1]).Split(new[] { ',' }, 2)[1] + "," + (Stop_ + 0.14f).ToString("0.00", ci) + " 12 -8 0,3.1 12 -8 0,3.3 7 -6 0|g .1 .8,.3 1,2.3 1,2.5 .6,3 0|e .16 0,.2 1,2.5 1,2.7 0" };
            foreach (var k in new[] { "w-fall", "w-thorns" }) Shows[k] = k;
        }
    }

    public partial class ArenaApp
    {
        static float WmNoise(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v); Func<int, int, float> h = (a, b) => BzRand((a & 255) * 57 + (b & 255) * 131 + 11); return Mathf.Lerp(Mathf.Lerp(h(i, j), h(i + 1, j), u), Mathf.Lerp(h(i, j + 1), h(i + 1, j + 1), u), v); }

        /// The floor torn open along a line from its middle out, blood welling in it until `end`.
        public void WmWound(Func<float, Vector3> at, float a, float b, float end)
        {
            if (LkT < a || LkT > end) return; float open = KnUp(Mathf.Clamp01((LkT - a) / Mathf.Max(0.01f, b - a))), thin = 1f - BzS(LkT, end - 0.4f, end); const int N = 46;
            for (int layer = 0; layer < 4; layer++) for (int i = 0; i < N; i++)
            {
                float u0 = 0.5f + (i / (float)N - 0.5f) * open, u1 = 0.5f + ((i + 1f) / N - 0.5f) * open, q = Mathf.Abs(2f * (i + 0.5f) / N - 1f), w = (17f + 9f * BzRand(i + 300)) * Mathf.Sqrt(1f - q * q * 0.96f) * thin; V2 p = Lk2(BzW(at(u0))), e = Lk2(BzW(at(u1))), n = (e - p).Orthogonal().Normalized();
                p += n * (5f * (BzRand(i + 320) - 0.5f)); e += n * (5f * (BzRand(i + 321) - 0.5f)); Line(p, e, layer == 0 ? w + 9f * thin : layer == 1 ? w : layer == 2 ? w * 0.6f : w * 0.2f, layer == 0 ? new Rgba(0.05f, 0.01f, 0.02f) : layer == 1 ? BzFloorC : layer == 2 ? BzFloorC.Mix(BzMid, 0.5f) : BzHot.WithAlpha(0.7f));
                if (layer == 0) for (int s = -1; s <= 1; s += 2) { if (BzRand(i * 7 + s + 360) > 0.3f) continue; float l = 12f + 30f * BzRand(i * 3 + s + 340) * BzRand(i * 5 + s + 350); V2 o = p + n * (s * l * thin) + (e - p).Normalized() * (l * 1.5f * (BzRand(i * 11 + s + 370) - 0.5f)); Line(p, o, 4f * thin, new Rgba(0.05f, 0.01f, 0.02f)); Line(p, o, 1.7f * thin, BzMid); }
            }
        }

        /// What's left of it on the floor: one pool along the line, spreading, then drying up from its edge.
        public void WmSpill(Func<float, Vector3> at, float wide, float a, float b)
        {
            if (LkT < a || LkT > b) return; float k = KnUp(Mathf.Clamp01((LkT - a) / 0.22f)) * (1f - BzS(LkT, b - 0.6f, b)); for (int layer = 0; layer < 3; layer++) for (int i = 0; i < 44; i++) { Vector3 f = at((i + 0.5f) / 44f); V2 o = Lk2(BzW(f)) + new V2(13f * (BzRand(i + 900) - 0.5f), 13f * (BzRand(i + 950) - 0.5f)); float w = wide * (0.55f + 0.6f * BzRand(i + 1000)) * k; if (layer == 0) Circle(o, w + 3.5f * k, BzFloorC.Mix(BzBlack, 0.5f), 18); else if (layer == 1) Circle(o, w, BzFloorC.Mix(BzMid, 0.18f), 18); else if (i % 3 == 0) Line(o + new V2(-w * 0.45f, -w * 0.3f), o + new V2(w * 0.2f, -w * 0.48f), 1.8f * k, BzHot.Mix(BzPale, 0.3f).WithAlpha(0.45f)); }
        }

        /// Bloodfall: a fall of blood that runs upward, `tall(u, t)` px high; a ring runs through it from everything that hits it (u, z, when).
        public void WmCurtain(Func<float, Vector3> at, Func<float, Vector3> way, Func<float, float, float> tall, List<Vector4> hits, float t, bool glow)
        {
            if (glow) { for (int i = 1; i < 12; i++) { float u = i / 12f, h = tall(u, t); if (h > 8f) BzPuff(at(u) + new Vector3(0f, 0f, h * 0.55f), 30f, BzGlowC.WithAlpha(0.05f)); } foreach (var h in hits) { float a = t - h.z; if (a > 0f && a < 0.2f) BzPuff(at(h.x) + new Vector3(0f, 0f, h.y), 20f, BzGlowC.WithAlpha(0.5f * (1f - a / 0.2f))); } return; }
            const int U = 120, VN = 14; var pos = new Vector3[2, U + 1, VN + 1]; var tone = new float[U + 1, VN + 1]; var ring = new float[U + 1, VN + 1]; var foot = new Vector3[U + 1]; var high = new float[U + 1]; var outs = new Vector3[U + 1]; var live = hits.Where(h => t > h.z && t < h.z + 0.75f).ToList();
            for (int i = 0; i <= U; i++) { float u = i / (float)U; foot[i] = at(u); outs[i] = way(u); high[i] = tall(u, t); float jet = WmNoise(u * 26f, t * 4f), fing = WmNoise(u * 62f + 40f, t * 8f); high[i] *= 0.6f + 0.34f * jet + 0.55f * fing * fing * fing; }
            for (int i = 0; i <= U; i++) for (int j = 0; j <= VN; j++)
            {
                float u = i / (float)U, v = j / (float)VN, z = high[i] * v, off = (4.5f * Mathf.Sin(u * 34f + v * 4f - t * 6f) + 7f * (WmNoise(u * 20f, v * 2.4f - t * 3.2f) - 0.5f)) * (0.3f + 0.7f * v) + 20f * v * v * v, r = 0f;
                foreach (var h in live) { float a = t - h.z; var d = foot[i] - at(h.x); float dist = Mathf.Sqrt(d.x * d.x + d.y * d.y + (z - h.y) * (z - h.y)), e = (dist - 130f * a) / 4.5f; r += (h.w == 2f ? 1f : 0.6f) * Mathf.Exp(-e * e) * Mathf.Exp(-6f * a); } ring[i, j] = Mathf.Min(1f, r); off -= 7f * ring[i, j];
                float thick = (6.5f + 7f * (1f - v) * (1f - v)) * Mathf.Min(1f, high[i] / 40f) * (1f - 0.75f * v * v); for (int s = 0; s < 2; s++) pos[s, i, j] = foot[i] + outs[i] * (off + (s == 0 ? -thick : thick)) + new Vector3(0f, 0f, z);
                float bend = u + 0.006f * Mathf.Sin(v * 6f - t * 4f), streak = WmNoise(bend * 58f, v * 1.5f - t * 3.6f), fine = WmNoise(bend * 117f + 9f, v * 2.4f - t * 5.4f); tone[i, j] = 0.5f * streak + 0.5f * fine;
            }
            Vector3 o = BzW(at(0.5f)); EfBegin(Lk2(o), 10f);
            var order = Enumerable.Range(0, U).OrderBy(i => -Vector3.Dot(BzW((foot[i] + foot[i + 1]) * 0.5f), pvFwd)).ToArray();
            foreach (int i in order)
            {
                if (high[i] < 3f && high[i + 1] < 3f) continue; Vector3 side = LightMocks.Spin(outs[i], LightMocks.Turn); int near = Vector3.Dot(side, BzW(foot[i]) - pvCam) < 0f ? 1 : 0; EfSliceAt(Lk2(BzW((foot[i] + foot[i + 1]) * 0.5f)));
                for (int s_ = 0; s_ < 2; s_++)
                {
                    int s = s_ == 0 ? 1 - near : near; for (int j = 0; j < VN; j++)
                    {
                        Vector3 a = BzW(pos[s, i, j]), b = BzW(pos[s, i + 1, j]), c = BzW(pos[s, i + 1, j + 1]), d = BzW(pos[s, i, j + 1]); if (s_ == 0 && j < VN - 3) continue;
                        Func<int, int, Color> ink = (x, y) =>
                        {
                            int x0 = Math.Max(0, x - 1), x1 = Math.Min(U, x + 1), y0 = Math.Max(0, y - 1), y1 = Math.Min(VN, y + 1); Vector3 n = Vector3.Cross(BzW(pos[s, x1, y]) - BzW(pos[s, x0, y]), BzW(pos[s, x, y1]) - BzW(pos[s, x, y0])).normalized; if (Vector3.Dot(n, a - pvCam) > 0f) n = n * -1f;
                            float k = tone[x, y], v = y / (float)VN, rr = ring[x, y]; n = (n + side * (0.9f * (k - 0.5f)) + new Vector3(0.5f * (tone[x1, y] - tone[x0, y]), 0f, 0.3f * v)).normalized;
                            Rgba col = BzMid.Mix(BzDeep, Mathf.Clamp01(1.45f - 2f * k + 0.4f * (1f - v))).Mix(BzHot, Mathf.Clamp01(3.4f * (k - 0.64f)) * 0.9f + 0.4f * BzS(v, 0.82f, 1f)).Mix(BzPale, 0.7f * rr + Mathf.Clamp01(5f * (k - 0.82f))); return BzInk(n, BzDeep, col, 0.95f - 0.55f * BzS(v, 0.75f, 1f) * (1f - k), 0.45f * BzS(k, 0.62f, 0.85f));
                        };
                        EfQuadCam(EfCam(BzUpOf(a)), EfCam(BzUpOf(b)), EfCam(BzUpOf(c)), EfCam(BzUpOf(d)), ink(i, j), ink(i + 1, j), ink(i + 1, j + 1), ink(i, j + 1));
                    }
                }
            }
            EfEnd();
            for (int i = 0; i < 13; i++)  // the thick ropes of it that run up its face
            {
                float u0 = (i + 0.5f) / 13f + 0.02f * Mathf.Sin(t * 1.3f + i * 2f), h = tall(Mathf.Clamp01(u0), t) * (0.72f + 0.3f * BzRand(i + 500)); if (h < 12f) continue; int q = i; Vector3 f = at(u0), w = way(u0); float s = Vector3.Dot(LightMocks.Spin(w, LightMocks.Turn), BzW(f) - pvCam) < 0f ? 1f : -1f; var g = (at(Mathf.Min(1f, u0 + 0.01f)) - at(Mathf.Max(0f, u0 - 0.01f))).normalized;
                BzTube(v => f + w * (s * (12f - 6f * v) + 20f * v * v * v) + g * (5f * Mathf.Sin(v * 5f - t * 5f + q * 1.7f)) + new Vector3(0f, 0f, h * v), v => (2.8f + 1.4f * Mathf.Sin(v * 11f - t * 15f + q)) * (1f - 0.75f * v), 14, 6, BzDeep, BzMid, 1f, 1f);
            }
            for (int i = 0; i < 64; i++)  // what it throws off its crest, and the froth at its foot
            {
                float cyc = t * (1.5f + 0.8f * BzRand(i + 600)) + BzRand(i + 601) * 7f, ph = cyc - Mathf.Floor(cyc); int n = Mathf.FloorToInt(cyc) * 64 + i; float u = BzRand(n + 700), h = tall(u, t); if (h < 20f) continue; float s = BzRand(n + 701) < 0.6f ? 1f : -1f;
                if (i < 42) { Vector3 p = at(u) + way(u) * (18f + s * 30f * ph) + new Vector3(0f, 0f, h * 1.02f + 62f * ph - 125f * ph * ph); BzBall(p, (1.5f + 2.6f * BzRand(n + 702) * BzRand(n + 703)) * (1f - 0.5f * ph), i % 3 == 0 ? BzHot : BzMid); } else BzBall(at(u) + way(u) * (s * (13f + 12f * ph)) + new Vector3(0f, 0f, 3f + 34f * ph * (1f - ph)), (2f + 3f * BzRand(n + 704)) * (1f - 0.6f * ph), BzMid.Mix(BzHot, 0.4f));
            }
        }

        /// A hand of blood out of the wall: it seizes whoever came up against it and throws them off. `a` s since it struck.
        public void WmGrab(Vector3 foot, Vector3 to, float a, int seed, bool glow)
        {
            float reach = BzS(a, -0.14f, 0f) * (1f - BzS(a, 0.22f, 0.5f)); if (reach < 0.05f) return; Vector3 d = to - foot; d.z = 0f; d = d.normalized; Vector3 from = foot + new Vector3(0f, 0f, 40f) - d * 4f, palm = from + d * ((30f + 30f * BzS(a, 0f, 0.14f)) * reach) + new Vector3(0f, 0f, 12f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(reach)) - 10f * reach), g = new Vector3(-d.y, d.x, 0f); if (glow) { BzPuff(palm, 24f, BzGlowC.WithAlpha(0.3f * reach)); return; }
            BzTube(u => Vector3.Lerp(from, palm, u) + new Vector3(0f, 0f, 9f * Mathf.Sin(u * MathX.Pi)) + g * (4f * Mathf.Sin(u * 6f + seed)), u => 10f - 4.5f * Mathf.Sin(u * 2.6f) + 0.8f * Mathf.Sin(u * 21f), 12, 8, BzDeep, BzMid, 1f, 1f); BzBall(palm, 8.5f, BzMid); float shut = BzS(a, -0.05f, 0.05f) * (1f - BzS(a, 0.1f, 0.18f));
            for (int i = 0; i < 5; i++) { float s = (i - 2f) / 2f; bool thumb = i == 4; Vector3 w = (d * (thumb ? 0.5f : 1f) + g * (thumb ? 1f : 0.75f * s) + new Vector3(0f, 0f, thumb ? -0.35f : 0.55f - 0.2f * Mathf.Abs(s))).normalized, c = d * 0.5f - g * s * 0.8f + new Vector3(0f, 0f, -1.1f); float l = (thumb ? 18f : 26f - 3f * Mathf.Abs(s)) * reach; BzTube(u => palm + w * (4f + l * u) + c * (l * u * u * (0.25f + 0.7f * shut)), u => 4.2f * (1f - 0.85f * u) + 0.2f, 8, 6, BzDeep, BzMid, 1f, 1f, null, u => BzS(u, 0.55f, 0.9f)); }
        }

        /// Bramble Run: thorns as tall as a man burst out of the wound behind him, `born(u)` when; veins wind through them. It hardens at `set`, and melts from `end` on.
        public void WmBramble(Func<float, Vector3> at, Func<float, Vector3> way, Func<float, float> born, float t, float set, float end, bool glow)
        {
            const int N = 30; float head = 0f; for (int j = 0; j <= 80; j++) if (t > born(j / 80f) - 0.05f) head = j / 80f; if (head < 0.02f) return; float gone = BzS(t, end + 0.1f, end + 0.48f), beat = Mathf.Repeat(t * 1.5f, 1f), flare = t > set ? Mathf.Exp(-3f * (t - set)) : 0f, front = (t - set) * 2.6f; head = Mathf.Min(head, 0.97f);
            Func<float, float> pulse = u => { float d = (head - u) - beat * 1.3f; float q = Mathf.Exp(-130f * d * d); if (t > set && front < 1.4f) { float f = (head - u) - front; q += 1.6f * Mathf.Exp(-90f * f * f); } return Mathf.Min(1f, q) * (1f - gone); };
            if (glow) { for (int i = 0; i < 16; i++) { float u = head * (i + 0.5f) / 16f; BzPuff(at(u) + new Vector3(0f, 0f, 30f), 26f, BzGlowC.WithAlpha((0.07f + 0.3f * pulse(u) + 0.1f * flare) * (1f - gone))); } return; }
            for (int s = 0; s < 3; s++) { int q = s; BzTube(v => { float u = head * v, k = u * 27f + q * MathX.Tau / 3f; return at(u) + way(u) * (9f * Mathf.Sin(k)) + new Vector3(0f, 0f, (15f + 10f * Mathf.Cos(k)) * (1f - gone) * BzS(t, born(u) - 0.06f, born(u) + 0.12f) - 12f * gone); }, v => (7.4f + 3.4f * pulse(head * v)) * (1f - 0.6f * gone), Mathf.Max(8, (int)(70f * head)), 7, BzDeep, s == 0 ? BzMid : BzMid.Mix(BzDeep, 0.22f * s), 1f, 1f, v => 0.2f + 0.2f * Mathf.Sin(v * head * 150f)); }
            for (int i = 0; i < N; i++)
            {
                float u = (i + 0.4f) / N, x = born(u); if (u > head || t < x) continue; float k = Spring_((t - x) / 0.16f) * (1f - BzS(t, end + 0.3f * BzRand(i + 800), end + 0.16f + 0.3f * BzRand(i + 800))); if (k < 0.03f) continue; bool big = i % 2 == 0; Vector3 w = way(u), g = new Vector3(-w.y, w.x, 0f); float p = pulse(u), h = (big ? 74f : 52f) * (0.85f + 0.34f * BzRand(i + 810)) * k, lean = big ? 20f + 12f * BzRand(i + 820) : -14f - 9f * BzRand(i + 821), slant = 20f * (BzRand(i + 830) - 0.5f) * 2f; Vector3 f = at(u) - w * (lean * 0.3f) - new Vector3(0f, 0f, 3f);
                Func<float, Vector3> line = v => f + w * (lean * (1.5f * v * v - 0.25f * v)) + g * (slant * v) + new Vector3(0f, 0f, h * v * (1.12f - 0.12f * v)); float fat = (big ? 9.6f : 7.2f) * Mathf.Min(1f, k); BzTube(line, v => fat * Mathf.Pow(1f - v, 0.68f) * (1f + 0.07f * Mathf.Sin(v * 24f)) + 0.15f, 13, 8, BzDeep, BzMid.Mix(BzHot, 0.7f * p), 1f, 1f, v => 0.6f * (1f - v) * (1f - v) * (1f - p), v => 0.9f * BzS(v, 0.5f, 0.92f));
                if (big) for (int j = 0; j < 2; j++) { Vector3 q = line(0.34f + 0.2f * j), e = (w * (j == 0 ? 1f : -0.9f) + g * (slant > 0f ? -0.5f : 0.5f) + new Vector3(0f, 0f, 0.8f)).normalized; float l = 19f * k; BzTube(v => q + e * (l * v) + new Vector3(0f, 0f, 4f * v * v), v => 3.5f * (1f - v) + 0.15f, 5, 6, BzDeep, BzMid, 1f, 1f, null, v => BzS(v, 0.4f, 0.9f)); }
                if (i % 3 == 1 && u + 0.12f < head) { float a = Mathf.Clamp01((t - born(u + 0.11f)) / 0.25f) * (1f - gone); if (a > 0.05f) { float sd = i % 2 == 0 ? 1f : -1f; BzTube(v => { float z = u + 0.11f * v * a; return at(z) + way(z) * (sd * 13f * Mathf.Cos(v * 3.1f)) + new Vector3(0f, 0f, 8f + 40f * Mathf.Sin(MathX.Pi * v)); }, v => 3.6f + 0.6f * Mathf.Sin(v * 20f), 14, 6, BzDeep, BzMid.Mix(BzHot, 0.5f * p)); } }
            }
        }
        static float Spring_(float u) => u <= 0f ? 0f : u < 1f ? 1.2f * (1f - (1f - u) * (1f - u) * (1f - u)) : 1f + 0.2f * Mathf.Exp(-4f * (u - 1f)) * Mathf.Cos(5f * (u - 1f));

        /// Three thorns run out of the wall into whoever came up against it. `a` s since they struck.
        public void WmLance(Vector3 foot, Vector3 to, float a, int seed, bool glow)
        {
            float k = BzS(a, -0.07f, 0f) * (1f - BzS(a, 0.3f, 0.48f)); if (k < 0.04f) return; if (glow) { BzPuff(to, 22f, BzGlowC.WithAlpha(0.35f * k * (1f - BzS(a, 0f, 0.25f)))); return; } Vector3 d = to - foot; d.z = 0f; d = d.normalized; Vector3 g = new Vector3(-d.y, d.x, 0f);
            for (int i = -1; i <= 1; i++) { int s = i; Vector3 f = foot + g * (13f * i) + new Vector3(0f, 0f, 8f), e = to + d * (i == 0 ? 16f : 6f) + g * (5f * i) + new Vector3(0f, 0f, i == 0 ? 8f : -6f); BzTube(v => Vector3.Lerp(f, e, v * k) + new Vector3(0f, 0f, 13f * Mathf.Sin(MathX.Pi * v * k)) + g * (s * 9f * Mathf.Sin(MathX.Pi * v)), v => (i == 0 ? 7.4f : 5f) * Mathf.Pow(1f - v, 0.7f) + 0.15f, 11, 7, BzDeep, BzMid, 1f, 1f, null, v => BzS(v, 0.5f, 0.9f)); }
        }
    }
}
