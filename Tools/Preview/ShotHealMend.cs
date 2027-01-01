using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The Healer Soldier's Mend Pulse reworked, three ways (ShotHealMock.cs runs them; Docs/HealerSoldierRework.md): `paddles`, `vitals`, `wraps`.
namespace Arena
{
    public static partial class HealMocks
    {
        static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        static string N(float v) => v.ToString("0.###", Inv);
        /// An ally on their back until `up`, thrown about by each of `jolts`; then on their feet with a leap.
        internal static string Down(float up, params float[] jolts)
        {
            var p = new StringBuilder("p 0 -88"); var u = new StringBuilder("|u 0 -13.5"); var h = new StringBuilder("|h 0 2 23 27"); var l = new StringBuilder("|l 0 -3 -23 25");
            foreach (float j in jolts) { p.Append("," + N(j) + " -88," + N(j + 0.07f) + " -66," + N(j + 0.2f) + " -88"); u.Append("," + N(j) + " -13.5," + N(j + 0.07f) + " -2," + N(j + 0.2f) + " -13.5"); h.Append("," + N(j) + " 2 23 27," + N(j + 0.07f) + " 12 20 30," + N(j + 0.2f) + " 2 23 27"); l.Append("," + N(j) + " -3 -23 25," + N(j + 0.07f) + " 10 -20 30," + N(j + 0.2f) + " -3 -23 25"); }
            Func<float, string> T = a => "," + N(up + a) + " ";
            return p + T(0f) + "-88" + T(0.2f) + "-16" + T(0.34f) + "8" + T(0.55f) + "0" + u + T(0f) + "-13.5" + T(0.14f) + "4" + T(0.26f) + "13" + T(0.42f) + "0" + h + T(0f) + "2 23 27" + T(0.2f) + "10 18 50" + T(0.42f) + "12 15 46" + T(0.68f) + "9 9 24" + l + T(0f) + "-3 -23 25" + T(0.2f) + "8 -18 50" + T(0.42f) + "10 -14 45" + T(0.68f) + "20 -4 26"
                + "|n 0 -4" + T(0f) + "-4" + T(0.2f) + "-14" + T(0.45f) + "10" + T(0.7f) + "6|c 0 0" + T(0.3f) + "0" + T(0.44f) + "9" + T(0.68f) + "3|w 0 0" + T(0.4f) + "0" + T(0.68f) + "14|g 0 0" + T(0.5f) + "0" + T(0.68f) + "1|b 0 40 0" + T(0.4f) + "40 30" + T(0.66f) + "-4 -2|R 0 1 7 0" + T(0.2f) + "-9 7 6" + T(0.42f) + "-8 9 0|L 0 -1 -6 1" + T(0.2f) + "2 -6 9" + T(0.42f) + "8 -8 0";
        }

        static HealMock Mend(string id)
        {
            var h = new HealMock(); var m = h.M; var A = m.Allies;
            if (id == "paddles")
            {
                m.Len = 3.15f; m.Zoom = 3.3f; m.Look = new V2(36f, -4f); m.Base = t => V(16f * S(t, 0.8f, 1.06f) + 14f * S(t, 1.8f, 2.08f), 0f);
                Func<float, float, string[]> rub = (a, b) => { var r = new StringBuilder(); var l = new StringBuilder(); int i = 0; for (float t = a; t <= b + 0.001f; t += 0.055f, i++) { float s = (i & 1) * 2 - 1, k = 1f + 0.5f * (t - a) / (b - a); r.Append("," + N(t) + " " + N(18f + 1.5f * s * k) + " 4.6 " + N(30f + 4f * s * k)); l.Append("," + N(t) + " " + N(18f - 1.5f * s * k) + " -4.6 " + N(30f - 4f * s * k)); } return new[] { r.ToString(), l.ToString() }; };
                var q = rub(0.4f, 0.73f); var z = rub(1.42f, 1.75f);
                h.Me = C("h 0 9 12 21,.1 -7 15 24,.22 -8 13 27" + q[0] + ",.84 6 12 48,.97 0 9 58,1.07 20 7 4,1.22 20 7 3.5" + z[0] + ",1.86 4 14 50,2 -2 10 60,2.1 21 7 4,2.36 21 7 3.5,2.6 12 22 34,2.74 16 9 43,2.95 16 9 42,3.1 10 13 24"
                    + "|l 0 11 -10 23,.12 -7 -14 24,.24 -8 -13 27" + q[1] + ",.84 6 -12 48,.97 0 -9 58,1.07 20 -7 4,1.22 20 -7 3.5" + z[1] + ",1.86 4 -14 50,2 -2 -10 60,2.1 21 -7 4,2.36 21 -7 3.5,2.6 12 -22 34,2.74 11 -14 26,2.95 11 -13 25,3.1 11 -11 24"
                    + "|u .76 0,.93 25,1 22,1.07 0,1.78 0,1.98 42,2.03 37,2.1 0|c 0 2,.2 5,.38 4,.74 9,.84 -1,1.07 14,1.22 12,1.42 5,1.76 11,1.88 -1,2.1 15,2.36 13,2.6 1,3.1 2|n 0 4,.2 -6,.4 12,.74 18,.95 -20,1.07 48,1.22 42,1.42 12,1.76 20,1.98 -28,2.1 52,2.36 46,2.6 -12,2.74 8,3.1 4"
                    + "|w 0 0,.12 10,.24 -10,.4 0|R 0 -7 7 0,.36 4 9 0,.76 4 9 0,.93 -14 7 12,1.07 8 11 0,1.76 8 11 0,1.96 -16 8 16,2.1 10 12 0,2.45 10 12 0,2.62 -7 8 0|L 0 7 -7 0,.36 7 -9 0,.76 7 -9 0,.93 -6 -7 8,1.07 -10 -10 0,1.76 -10 -10 0,1.96 -4 -8 9,2.1 -12 -11 0,2.45 -12 -11 0,2.62 7 -8 0");
                var a1 = Mate(h, -52f, -58f, 0.3f); var a2 = Mate(h, 46f, -74f, 0.02f, Down(2.12f, 1.1f)); Heal(a1, 1.12f, 0.3f); Heal(a1, 2.14f, 0.4f); Heal(a2, 2.16f, 0.5f); h.MateAim = (k, t) => k == 0 ? 0.35f : 0.5f; h.MateGun = (k, t) => k == 0 || t > 2.62f;
                Foe(h, 0f, 0f, "0 134 -30 0,1 98 -22 0,1.3 98 -22 0,2.1 88 -16 0"); Foe(h, 0f, 0f, "0 140 52 0,1 96 42 0,1.3 96 42 0,2.1 76 36 0"); Foe(h, 0f, 0f, "0 -40 110 0,1 -18 74 0,1.3 -18 74 0,2.1 -6 58 0"); Foe(h, 0f, 0f, "0 172 10 0,1 134 8 0,2.1 118 8 0");
                Vector3 s1 = V(38f, 0f), s2 = V(53f, 0f); Beat(h, 1.07f, 0.09f, 7f); Beat(h, 2.1f, 0.14f, 13f); foreach (var f in m.Foes) m.Knock(f, 1.1f, V(6f, 4f), 15f, 0.25f, 0.2f); m.Throw(2.12f, s2, 185f, 74f, 52f, 0.55f, 0.7f);
                Func<Vector3, float> ahead = p => 1f;
                h.Held = (app, v, r, l) => app.HqPaddles(r, l, ArenaApp.LkT); m.Say = t => t < 1.05f ? "Rub the paddles" : t < 2.08f ? "First shock: heals" : "Second shock: revives, throws";
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT; float ch = Mathf.Max(S(t, 0.4f, 0.74f) * (1f - S(t, 1.04f, 1.08f)), (0.3f + 0.7f * S(t, 1.42f, 1.78f)) * S(t, 1.3f, 1.45f) * (1f - S(t, 2.08f, 2.12f))); int f = (int)(ArenaApp.LkReal * 30f);
                    if (ch > 0f)
                    {
                        Vector3 R = ArenaApp.HqHand(1, t, 5f), L = ArenaApp.HqHand(-1, t, 5f), mid = (R + L) * 0.5f; float big = t > 1.3f ? 1.5f : 1f; app.HqZap(R, L, 2.4f * big, ch, ArenaApp.HqVolt, 1, false, 6f); app.HqZap(R, L, 1.7f * big, ch * 0.8f, ArenaApp.HqVolt, 2, false, 13f); app.HqGlow(mid, 7f * big * (0.8f + 0.3f * Rnd(f)), ArenaApp.HqVolt, 0.35f * ch, glow);
                        for (int i = 0; i < (big > 1f ? 4 : 2); i++) { float g = MathX.Tau * Rnd(f * 3 + i * 17); app.HqZap(mid, m.Base(t) + V(Mathf.Cos(g) * 34f * big, Mathf.Sin(g) * 34f * big, 1f), 1.9f, ch * 0.9f, ArenaApp.HqVolt, 5 + i, false, 8f); }
                        if (On(t, 0.4f, 0.75f) || On(t, 1.42f, 1.77f)) for (int i = 0; i < 4; i++) { float b = Mathf.Floor(ArenaApp.LkReal / 0.055f) * 0.055f - i * 0.055f; if (!glow) app.HqSparks(mid, ArenaApp.LkReal - b, 0.26f, 6, 90f, 60f, ArenaApp.HqYellow, (int)(b * 400f), 0f, MathX.Pi, 1.9f); }
                    }
                    for (int n = 0; n < 2; n++)
                    {
                        float a = ArenaApp.Age(n == 0 ? 1.07f : 2.1f); if (a < 0f) continue; Vector3 at = n == 0 ? s1 : s2; float R = n == 0 ? 120f : 190f, last = n == 0 ? 0.34f : 0.5f, k = 1f - Mathf.Clamp01(a / last);
                        app.HqSlam(at, R, a, n == 0 ? ArenaApp.HqVolt : ArenaApp.HqVolt.Mix(ArenaApp.HqGreen, 0.35f), 40 + n, glow); if (n == 1 && !glow) app.HqSlam(at, R * 0.62f, a - 0.07f, ArenaApp.HqGreen, 47, false, false); if (!glow) app.HqSparks(at + V(0f, 0f, 4f), a, 0.55f, n == 0 ? 16 : 28, 190f, 130f, ArenaApp.HqYellow, 90 + n);
                        if (k > 0f)
                        {
                            if (!glow) for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.5f * Rnd(i * 3 + f / 2), r = R * (0.55f + 0.4f * Rnd(i * 7 + f / 2)) * Mathf.Clamp01(a / 0.07f); app.HqZap(at + V(0f, 0f, 4f), at + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 3f), 2.6f, k * 0.9f, ArenaApp.HqVolt, 20 + i, glow, 11f); }
                            foreach (var e in m.Foes) { Vector3 p = e.At(t) + V(0f, 0f, 16f); if (a < 0.2f && !glow) app.HqZap(at + V(0f, 0f, 6f), p, 4.5f, k, ArenaApp.HqVolt, (int)(e.At(0f).x), glow, 12f); app.HqCrackle(p, 17f, k, ArenaApp.HqVolt, (int)e.At(0f).x, false); }
                            for (int i = 0; i < 2; i++) { Vector3 p = A[i].At(t) + V(0f, 0f, i == 1 && n == 0 ? 6f : 20f); if (a < 0.24f) app.HqZap(at + V(0f, 0f, 6f), p, 6f, k, ArenaApp.HqGreen, 60 + i, glow, 12f); app.HqCrackle(p, 19f, k, ArenaApp.HqGreen, 70 + i, false); }
                        }
                        if (n == 0) { app.HqHealed(A[0].At(t), a - 0.05f, 3, glow, 0.9f); } else { app.HqHealed(A[0].At(t), a - 0.04f, 4, glow, 1.2f); app.HqHealed(A[1].At(t), a - 0.04f, 5, glow, 1.5f); }
                    }
                    if (t > 2.72f && !glow) for (int s = -1; s <= 1; s += 2) app.HqSmoke(ArenaApp.HqHand(s, t, 6f), ArenaApp.Age(2.72f), 11 + s);
                };
                return h;
            }
            if (id == "vitals")
            {
                m.Len = 3.1f; m.Zoom = 3f; m.Look = new V2(2f, -4f); const float Lo = 0.66f, Hi = 2.02f; float[] at = { 0.07f, 0.17f, 0.33f, 0.45f, 0.575f, 0.72f, 0.9f }; bool[] good = { false, false, true, false, true, false, false };
                Func<float, Vector3> loop = s => { float g = MathX.Tau * s; return V(108f * Mathf.Cos(g), 68f * Mathf.Sin(g)); }; Func<float, float> head = t => L(t, Lo, Hi); Func<int, float> beat = i => Lo + (Hi - Lo) * at[i];
                h.Aim = t => t < Lo ? 0f : t > Hi ? 0f : MathX.Tau * head(t) - 0f;
                var mh = new StringBuilder("h 0 9 12 21,.1 16 15 30,.19 7 2 31,.27 17 14 32,.35 7 2 31,.46 4 17 46,.52 2 15 50,.62 22 4 2,.72 22 4 2"); var mu = new StringBuilder("|u .42 0,.5 7,.62 0"); var mc = new StringBuilder("|c 0 2,.19 4,.27 2,.35 5,.48 0,.62 15,.72 13,.82 5"); var ml = new StringBuilder("|l 0 11 -10 23,.3 -4 -15 24,.5 6 -18 36,.62 -8 -18 28,.82 -6 -19 30"); var mn = new StringBuilder("|n 0 4,.19 -4,.35 -6,.5 -12,.62 50,.72 42,.84 8");
                for (int i = 0; i < at.Length; i++) { float b = beat(i); if (b < 0.82f) continue; mh.Append("," + N(b - 0.07f) + " 20 7 20," + N(b) + " 20 7 50," + N(b + 0.06f) + " 21 7 40"); mu.Append("," + N(b - 0.06f) + " 0," + N(b + 0.01f) + " 6," + N(b + 0.08f) + " 0"); mc.Append("," + N(b - 0.07f) + " 7," + N(b) + " 1"); ml.Append("," + N(b - 0.06f) + " -6 -19 27," + N(b) + " -4 -19 36"); mn.Append("," + N(b - 0.07f) + " 12," + N(b) + " -6"); }
                var step = new StringBuilder("|R 0 -7 7 0,.35 -7 8 0,.5 -12 8 4,.62 -14 10 0,.8 -8 9 0"); var stepL = new StringBuilder("|L 0 7 -7 0,.35 7 -8 0,.5 8 -8 7,.62 13 -9 0,.8 8 -9 0"); for (int i = 0; i < 6; i++) { float b = 0.9f + i * 0.19f; step.Append("," + N(b) + " -6 11 5," + N(b + 0.08f) + " -8 9 0"); stepL.Append("," + N(b + 0.09f) + " 6 -11 5," + N(b + 0.17f) + " 8 -9 0"); }
                h.Me = C(mh + ",2.1 2 24 32,2.24 6 13 54,2.34 17 3 32,2.5 17 3 31,2.75 12 14 24,3.1 9 12 21" + ml + ",2.1 2 -24 32,2.24 6 -13 54,2.34 17 -3 32,2.5 17 -3 31,2.75 12 -13 24,3.1 11 -10 23" + mu + ",2.12 0,2.24 16,2.34 0" + mc + ",2.12 8,2.24 -1,2.34 11,2.5 9,2.8 2" + mn + ",2.1 2,2.24 -16,2.34 26,2.5 20,2.8 4" + step + ",2.1 -7 9 0,2.24 -10 8 6,2.34 -8 11 0" + stepL + ",2.1 7 -9 0,2.24 -2 -8 6,2.34 8 -11 0");
                var foes = new List<LightMock.Foe>(); for (int i = 0; i < at.Length; i++) if (!good[i]) { Vector3 p = loop(at[i]), q = p * 1.22f; var f = Foe(h, 0f, 0f, string.Format(Inv, "0 {0} {1} 0,{2} {3} {4} 0", q.x, q.y, beat(i), p.x, p.y)); foes.Add(f); Vector3 o = p.normalized; m.Knock(f, beat(i) + 0.01f, o * 14f, 40f, 0.5f, 0.9f); Beat(h, beat(i) + 0.005f, 0.035f, 4f); m.Knock(f, 2.35f, o * 24f, 30f, 0.45f, 0.5f); }
                Vector3 p1 = loop(at[2]), p2 = loop(at[4]); var a1 = Mate(h, p1.x, p1.y, 0.25f); var a2 = Mate(h, p2.x, p2.y, 0.02f, Down(beat(4) + 0.02f)); Heal(a1, beat(2), 0.35f); Heal(a2, beat(4), 0.4f); Heal(a1, 2.35f, 0.3f); Heal(a2, 2.35f, 0.35f); h.MateAim = (k, t) => k == 0 ? 1.2f : 3.3f; h.MateGun = (k, t) => k == 0 || t > beat(4) + 0.5f;
                Beat(h, 0.62f, 0.05f, 5f); Beat(h, 2.34f, 0.1f, 10f); h.Gun = t => false; m.Say = t => t < 0.6f ? "Two thumps, and the line is off" : t < 2.1f ? "Every beat heals or hits" : "Back to the start: all of it at once";
                m.Fx = (app, glow) => app.HqEcg(loop, at, good, beat, head(ArenaApp.LkT), Lo, Hi, 2.34f, V(23f, 4f), A, glow);
                return h;
            }
            if (id == "wraps")
            {
                m.Len = 3f; m.Zoom = 3.2f; m.Look = new V2(62f, 0f); const float Go = 0.66f, There = 0.94f, Wound = 1.48f, Yank = 1.66f;
                h.Me = C("h 0 9 12 21,.12 -3 15 20,.22 2 17 24,.34 -4 24 30,.6 6 25 31,.66 17 18 32,.76 24 12 29,.95 19 15 27,1.2 21 12 28,1.48 22 -5 27,1.56 23 -6 26,1.66 -7 22 34,1.9 -8 21 32,2.15 4 17 27,2.4 13 5 25,2.5 13 1 28,2.6 13 5 25,3 9 12 21"
                    + "|l 0 11 -10 23,.12 -3 -14 20,.22 2 -17 24,.34 -4 -24 30,.6 6 -25 31,.66 17 -18 32,.76 24 -12 29,.95 19 -15 27,1.2 21 -12 28,1.48 22 5 30,1.56 23 6 31,1.66 -7 -22 34,1.9 -8 -21 32,2.15 4 -17 27,2.4 13 -5 27,2.5 13 -1 24,2.6 13 -5 27,3 11 -10 23"
                    + "|y 0 0,.26 0,.34 -30,.44 90,.55 240,.66 360|u .26 0,.44 12,.58 9,.66 0,1.56 0,1.62 4,1.7 0|c 0 2,.24 9,.4 0,.66 9,.8 5,1.3 6,1.56 11,1.66 8,1.9 9,2.2 2|n 0 4,.24 16,.44 -4,.66 30,.8 18,1.3 20,1.56 34,1.66 -32,1.9 -28,2.2 4"
                    + "|R 0 -7 7 0,.26 -8 9 0,.45 -12 10 8,.66 -12 11 0,1.56 -10 10 0,1.66 -14 11 0,2 -14 11 0,2.2 -7 7 0|L 0 7 -7 0,.26 8 -9 0,.45 4 -10 11,.66 13 -9 0,1.56 12 -9 0,1.61 14 -9 7,1.68 15 -10 0,2 15 -10 0,2.2 7 -7 0");
                Vector3[] to = { V(128f, -70f), V(114f, 62f) }; var a1 = Mate(h, to[0].x, to[0].y, 0.25f); var a2 = Mate(h, to[1].x, to[1].y, 0.02f, Down(Yank + 0.02f)); Heal(a1, There + 0.1f, 0.2f); Heal(a1, Yank + 0.05f, 0.5f); Heal(a2, Yank + 0.05f, 0.55f);
                h.MateAim = (k, t) => (k == 0 ? 0.6f : 0.2f) - MathX.Tau * 2f * Out(t, Yank, Yank + 0.75f) * (k == 0 ? 1f : -1f); h.MateGun = (k, t) => k == 0 || t > Yank + 0.52f;
                float[] foeAt = { 0.42f, 0.68f, 0.42f, 0.7f }; for (int i = 0; i < 4; i++) { Vector3 p = to[i / 2] * foeAt[i], n = V(-p.y, p.x).normalized * (i < 2 ? -1f : 1f); var f = Foe(h, 0f, 0f, string.Format(Inv, "0 {0} {1} 0,1.3 {2} {3} 0", p.x + 46f + n.x * 22f, p.y + n.y * 22f, p.x, p.y)); m.Knock(f, Yank + 0.015f * (i & 1), V(-34f, 0f) + n * 30f, 66f, 0.62f, 0.9f); }
                var extra = Foe(h, 0f, 0f, "0 190 8 0,1.6 128 6 0"); m.Knock(extra, Yank + 0.03f, V(50f, 0f), 30f, 0.5f, 0.6f); Beat(h, Yank, 0.13f, 11f); Beat(h, Go, 0.03f, 2f); m.Say = t => t < There ? "Two rolls out" : t < Yank - 0.06f ? "Round and round" : "Yank!";
                Func<int, float, Vector3> roll = (k, t) => { Vector3 from = V(20f, k == 0 ? -12f : 12f, 32f), a = to[k] + V(0f, 0f, 24f); if (t < There) { float u = L(t, Go, There); return Vector3.Lerp(from, a, u) + V(0f, 0f, 34f * u * (1f - u)); } float w = (t - There) / (Wound - There), g = Mathf.Atan2(-a.y, -a.x) + (k == 0 ? 1f : -1f) * (MathX.Tau * 2.5f * w + 1f); return a + V(Mathf.Cos(g), Mathf.Sin(g)) * (20f * Mathf.Min(1f, 0.3f + w * 3f)) + V(0f, 0f, 14f * Mathf.Cos(w * 9f)); };
                h.Solids = app => { float t = ArenaApp.LkT; if (t > 0.12f && t < Go) for (int s = -1; s <= 1; s += 2) app.HqRoll(20 + s, ArenaApp.HqHand(s, t, 4f), t * 9f, 1f); else if (t >= Go && t < Wound) for (int k = 0; k < 2; k++) app.HqRoll(k == 0 ? 19 : 21, roll(k, t), t * 26f, 1.25f); };
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT, a = ArenaApp.Age(Yank); if (t > 0.3f && t < Go) for (int s = -1; s <= 1; s += 2) { int S_ = s; app.HqRibbon(u => ArenaApp.HqHand(S_, t - 0.11f * u, 5f), 10, 7f, 0f, 0.85f, glow); }
                    if (t >= Go && t < Yank + 0.34f) for (int k = 0; k < 2; k++)
                    {
                        int K = k; Vector3 H = ArenaApp.HqHand(k == 0 ? (t > 1.34f && t < Yank ? 1 : -1) : (t > 1.34f && t < Yank ? -1 : 1), t, 4f), e = t < There ? roll(k, t) : to[k] + V(0f, 0f, 25f); float taut = t < Yank ? 0.5f * S(t, 1.3f, Yank) : 1f, off = Mathf.Clamp01((t - Yank - 0.12f) / 0.22f); Vector3 d = e - H, n = V(-d.y, d.x).normalized;
                        app.HqRibbon(u => { float v = u * (1f - off); Vector3 p = Vector3.Lerp(H, e, v); float loose = (1f - taut) * Mathf.Sin(v * MathX.Pi); return p + n * (loose * 13f * Mathf.Sin(v * 11f - t * 15f)) + V(0f, 0f, loose * 10f * Mathf.Cos(v * 9f - t * 13f) + off * 20f * v * Mathf.Sin(v * 14f + t * 30f)); }, 22, 8.5f, (1f - taut) * 5f, 1f, glow);
                        if (t > There) { float w = Mathf.Min(1f, (t - There) / (Wound - There)), un = 1f - Mathf.Clamp01((t - Yank) / 0.3f); if (un > 0f) app.HqRibbon(u => { float g = Mathf.Atan2(-to[K].y, -to[K].x) + (K == 0 ? 1f : -1f) * MathX.Tau * 2.5f * w * u * un - t * 4f * (1f - un), r = 15f + 9f * (1f - un) + 3f * Mathf.Sin(u * 20f); return to[K] + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r, Mathf.Lerp(38f, 12f, u) * (K == 1 && t < Yank ? 0.45f : 1f) + 20f * (1f - un)); }, 34, 7f, 0f, un, glow); }
                    }
                    if (a >= 0f)
                    {
                        app.HqSlam(V(0f, 0f), 95f, a, ArenaApp.HqGreen, 61, glow); for (int k = 0; k < 2; k++)
                        {
                            Vector3 p = A[k].At(t); app.HqHealed(p, a - 0.02f, 7 + k, glow, 1.35f); if (!glow) { app.HqConfetti(p + V(0f, 0f, 26f), a - 0.06f, 62f, 46f, 26, 70 + k * 40, 1.25f, ArenaApp.HqScraps); app.HqSwirl(p, a, k == 0 ? 1f : -1f); }
                            for (int i = 0; i < 2; i++) { Vector3 q = to[k] * foeAt[k * 2 + i] + V(0f, 0f, 20f); app.HqFlash(q, a, 30f, V(-1f, 0f), ArenaApp.HqCloth, glow); if (!glow) app.HqSparks(q, a, 0.4f, 9, 130f, 80f, ArenaApp.HqMint, 30 + i + k * 5); }
                        }
                    }
                };
                return h;
            }
            return null;
        }
    }

    public partial class ArenaApp
    {
        public static readonly Rgba[] HqScraps = { new Rgba(0.96f, 0.94f, 0.87f), new Rgba(0.96f, 0.94f, 0.87f), new Rgba(0.45f, 1f, 0.6f), new Rgba(0.9f, 0.2f, 0.22f) };
        public static float Age(float t) => LkAge(t);
        public void HqGlow(Vector3 px, float r, Rgba col, float k, bool glow) { if (k <= 0.02f) return; V2 at = Hq2(LkAt(px)); EfBegin(at, Mathf.Max(3f, px.z)); EfPuff(at, px.z, r * (glow ? 1.7f : 1f), (glow ? col : Rgba.White.Mix(col, 0.35f)).WithAlpha(k * (glow ? 0.8f : 1f))); EfEnd(); }
        /// Lightning crawling over somebody.
        public void HqCrackle(Vector3 px, float r, float k, Rgba col, int seed, bool glow)
        {
            int f = (int)(LkReal * 24f) * 13 + seed; for (int i = 0; i < 3; i++) { float a = MathX.Tau * HealMocks.Rnd(f + i * 7), b = a + 1.3f + 1.4f * HealMocks.Rnd(f + i * 11); HqZap(px + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, r * 0.9f * EfNoise(f + i * 3)), px + new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, r * EfNoise(f + i * 5)), 2.3f, k, col, seed + i, glow, 6f); }
        }
        public void HqSmoke(Vector3 px, float a, int seed) { if (a < 0f) return; EfBegin(Hq2(LkAt(px)), px.z); for (int i = 0; i < 5; i++) { float u = Mathf.Repeat(a * 1.5f + i / 5f, 1f); if (a * 1.5f < u) continue; EfPuff(Hq2(LkAt(px)) + new V2(5f * EfNoise(seed + i) * u + 6f * u, 0f), px.z + 26f * u, 3f + 6f * u, HqDust.Mix(Rgba.White, 0.4f).WithAlpha(0.45f * (1f - u))); } EfEnd(); }
        /// A blow landing: a white heart, a ring standing across `way`, a star of rays.
        public void HqFlash(Vector3 px, float a, float r, Vector3 way, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.3f) return; V2 at = Hq2(LkAt(px)); Vector3 c = LkAt(px); float u = a / 0.3f, f = 1f - u; EfBegin(at, px.z);
            if (glow) { EfPuff(at, px.z, r * 1.2f, col.WithAlpha(0.7f * f * f)); EfEnd(); return; }
            if (a < 0.1f) EfPuff(at, px.z, r * 0.6f * (1f - a / 0.14f), Rgba.White); HqHoop(c, way, r * (0.35f + 0.75f * KnUp(u)), 4.5f * f + 0.6f, col.WithAlpha(f));
            for (int i = 0; i < 8; i++) { float g = i * MathX.Tau / 8f + 0.4f + px.x; Vector3 d = RoFace(g); float b = r * (0.3f + 0.9f * KnUp(u)); EfStick(c + d * b * 0.7f, c + d * (b + r * 0.45f * f), 4f * f, 0.4f, Rgba.White.Mix(col, u).WithAlpha(f), col.WithAlpha(0f)); } EfEnd();
        }
        /// Two threads of light winding up round somebody.
        public void HqSwirl(Vector3 px, float a, float way)
        {
            if (a < 0f || a > 0.8f) return; V2 at = Hq2(LkAt(px)); float u = a / 0.8f; EfBegin(at, 30f); for (int k = 0; k < 2; k++) { Vector3 was = Vector3.zero; for (int i = 0; i <= 18; i++) { float q = i / 18f, z = 62f * Mathf.Max(0f, u * 1.5f - 0.5f * q), g = way * (a * 13f - q * 3.4f) + k * MathX.Pi, r = 21f + 5f * u; Vector3 p = new Vector3(at.X + Mathf.Cos(g) * r, at.Y + Mathf.Sin(g) * r, 3f + z); if (i > 0) EfStick(was, p, 3.6f * (1f - q) + 0.4f, 3.6f * (1f - q) + 0.2f, HqMint.Mix(HqGreen, q).WithAlpha((1f - q) * (1f - u * u)), HqGreen.WithAlpha((1f - q) * (1f - u * u))); was = p; } } EfEnd();
        }

        // --- Shock Paddles ---
        internal void HqPaddles(Vector3 r, Vector3 l, float t)
        {
            float on = HealMocks.S(t, 0.14f, 0.24f); Vector3 pack = new Vector3(-10.5f, 0f, 33f); MsBox(pack, Vector3.right, Vector3.up, Vector3.forward, new Vector3(4f, 7.5f, 8f), 1.4f, HqWhite); MsBox(pack + new Vector3(-0.6f, 0f, -4.5f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(4f, 7.9f, 1.6f), 0.6f, HqGreen); HqPlus(pack + new Vector3(-4.2f, 0f, 1.8f), -Vector3.right, Vector3.forward, 3.4f, HqCross); if (on <= 0f) return;
            float down = Mathf.Max(HealMocks.S(t, 0.76f, 0.86f) * (1f - HealMocks.S(t, 1.24f, 1.4f)), HealMocks.S(t, 1.78f, 1.88f) * (1f - HealMocks.S(t, 2.4f, 2.6f)));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? r : l, d = Vector3.Lerp(new Vector3(0.25f, -s, 0f), new Vector3(0.45f, 0f, -1f), down).normalized, u = Vector3.Cross(d, Vector3.right).normalized; if (u.sqrMagnitude < 0.5f) u = Vector3.forward; Vector3 w = Vector3.Cross(u, d);
                MsLimb(h - w * 3.4f, h + w * 3.4f, 1.7f, 1.7f, HqIron, 8); MsLimb(h, h + d * 3f, 2.2f, 2.8f, HqYellow, 8); MsBox(h + d * 4f, d, u, w, new Vector3(1.3f, 5.2f, 5.2f), 1f, HqYellow); MsBox(h + d * 5.6f, d, u, w, new Vector3(0.7f, 4.4f, 4.4f), 0.5f, HqSteel);
                Vector3 a = pack + new Vector3(0f, s * 6f, -5f), b = h - d * 1.5f, mid = (a + b) * 0.5f + new Vector3(-4f, s * 9f, -9f); HqTube(q => Vector3.Lerp(Vector3.Lerp(a, mid, q), Vector3.Lerp(mid, b, q), q) + new Vector3(Mathf.Cos(q * 40f), Mathf.Sin(q * 40f), 0f) * (1.1f * Mathf.Sin(q * MathX.Pi)), q => 0.85f, HqIron, 18, 5);
            }
        }

        // --- Heart Monitor ---
        /// The line: it runs round the loop from his fist, leaps at each beat, and flares all at once when it's home at `end`.
        internal void HqEcg(Func<float, Vector3> loop, float[] at, bool[] good, Func<int, float> beat, float head, float lo, float hi, float end, Vector3 fist, List<LightMock.Ally> A, bool glow)
        {
            float t = LkT, fl = LkAge(end), punch = LkAge(0.62f); for (int i = 0; i < 2; i++) { float b = LkAge(i == 0 ? 0.19f : 0.35f); if (b >= 0f && b < 0.3f) { V2 c0 = Hq2(LkAt(Vector3.zero)); EfBegin(c0, 32f); if (glow) EfPuff(c0, 32f, 30f * (1f - b / 0.3f), HqGreen.WithAlpha(0.6f)); else HqHoop(LkAt(new Vector3(9f, 0f, 32f)), Vector3.right, 8f + 26f * KnUp(b / 0.3f), 4f * (1f - b / 0.3f) + 0.4f, HqMint.WithAlpha(1f - b / 0.3f)); EfEnd(); } }
            HqSlam(fist, 58f, punch, HqGreen, 31, glow); if (head <= 0f) return; float fade = fl < 0f ? 1f : Mathf.Clamp01(1f - (fl - 0.1f) / 0.55f), up = fl < 0f ? 0f : Mathf.Clamp01(fl / 0.07f) * (1f - Mathf.Clamp01((fl - 0.07f) / 0.5f)); const int n = 230; V2 mid = LkHome;
            Func<float, float> high = s => { float z = 3f; for (int i = 0; i < at.Length; i++) { float d = (s - at[i]) * 620f; if (Mathf.Abs(d) > 46f) continue; float ag = LkAge(beat(i)), k = ag < 0f ? 0f : Mathf.Max(0.34f, 1.15f - ag * 1.9f); k = Mathf.Max(k, up); z += k * (72f * Mathf.Max(0f, 1f - Mathf.Abs(d) / 6.5f) + 15f * Mathf.Exp(-(d - 27f) * (d - 27f) / 60f) + 8f * Mathf.Exp(-(d + 24f) * (d + 24f) / 40f) - 3f * Mathf.Exp(-(Mathf.Abs(d) - 10f) * (Mathf.Abs(d) - 10f) / 8f)); } return Mathf.Max(0.8f, z); };
            EfBegin(mid, 10f); EfDown(); if (!glow && fl >= 0f && fl < 0.6f) { float u = fl / 0.6f; for (int i = 0; i < 40; i++) { Vector3 a = loop(i / 40f), b = loop((i + 1) / 40f); a = LkAt(a); b = LkAt(b); Vector3 o = LkAt(Vector3.zero); EfSolidAt(Hq2(a)); TmStrip(a, b, o, o, HqGreen.WithAlpha(0.45f * (1f - u)), HqGreen.WithAlpha(0.45f * (1f - u)), HqGreen.WithAlpha(0.1f * (1f - u)), HqGreen.WithAlpha(0.1f * (1f - u))); EfSolidDone(); } } EfUp();
            Vector3 p = Vector3.zero; float pz = 0f; int last = Mathf.FloorToInt(head * n);
            for (int i = 0; i <= last; i++)
            {
                float s = i / (float)n, near = Mathf.Exp(-(head - s) * 9f), a = (0.55f + 0.45f * near) * fade, z = high(s); Vector3 f = LkAt(loop(s)); f.z = 0.6f; Vector3 q = f + new Vector3(0f, 0f, z); Rgba edge = HqGreen.Mix(Rgba.White, Mathf.Max(0.8f * near, up));
                if (i > 0)
                {
                    EfSolidAt(Hq2(f)); Vector3 pf = new Vector3(p.x, p.y, 0.6f), lift = new Vector3(0f, 0f, 46f * up); Rgba wall = HqGreen.WithAlpha((glow ? 0.25f : 0.16f + 0.4f * Mathf.Clamp01(z / 30f)) * a), none = HqGreen.WithAlpha(0.04f * a);
                    TmStrip(p, q, f, pf, wall, wall, none, none); if (up > 0.02f) TmStrip(pf, f, q + lift, p + lift, HqGreen.WithAlpha(0.7f * up), HqGreen.WithAlpha(0.7f * up), HqGreen.WithAlpha(0f), HqGreen.WithAlpha(0f)); EfSolidDone();
                    float w = 3f + 2.2f * near + 3f * up; if (!glow) { EfStick(p, q, w + 2.6f, w + 2.6f, HqGreen.WithAlpha(0.45f * a), HqGreen.WithAlpha(0.45f * a)); EfStick(p, q, w * 0.6f, w * 0.6f, edge.WithAlpha(a), edge.WithAlpha(a)); } else if (i % 5 == 0) EfPuff(Hq2(q), q.z, 9f + 8f * near, HqGreen.WithAlpha(0.3f * a));
                }
                p = q; pz = z;
            }
            if (fl < 0f && !glow) { Vector3 a0 = LkAt(fist), b0 = LkAt(loop(0f)); a0.z = b0.z = 2f; float cut = Mathf.Clamp01(1f - (LkAge(0.66f) - 0.3f) / 0.5f); EfStick(a0, b0, 5f, 5f, HqGreen.WithAlpha(0.5f * cut), HqGreen.WithAlpha(0.6f * cut)); EfStick(a0, b0, 2f, 2f, HqMint.WithAlpha(cut), HqMint.WithAlpha(cut)); } if (fl < 0f) { V2 h2 = Hq2(p); EfPuff(h2, pz + 1f, glow ? 20f : 7f, glow ? HqGreen.WithAlpha(0.9f) : Rgba.White); if (!glow) EfBall(h2, pz + 1f, 4f, Rgba.White); } EfEnd();
            if (!glow && fl < 0f) for (int i = 0; i < 5; i++) { float q0 = Mathf.Floor(LkReal / 0.05f) * 0.05f - i * 0.05f, s = Mathf.Clamp01((t - (LkReal - q0) - lo) / (hi - lo)); HqSparks(loop(s) + new Vector3(0f, 0f, high(s)), LkReal - q0, 0.25f, 4, 60f, 60f, HqGreen, (int)(q0 * 300f), 0f, MathX.Pi, 1.8f); }
            for (int i = 0, k = 0, e = 0; i < at.Length; i++)
            {
                float a = LkAge(beat(i)); Vector3 c = loop(at[i]); if (good[i]) { HqHealed(A[k].At(t), a, 20 + i, glow, 1.35f); HqHealed(A[k].At(t), fl, 30 + i, glow, 1.5f); k++; if (!glow) HqSwirl(A[k - 1].At(t), a, 1f); continue; }
                if (a >= 0f && a < 0.32f) { float u = a / 0.32f; EfBegin(Hq2(LkAt(c)), 20f); if (glow) EfPuff(Hq2(LkAt(c)), 26f, 36f * (1f - u), HqGreen.WithAlpha(0.7f)); else { Vector3 b = LkAt(c); EfStick(b, b + new Vector3(0f, 0f, 104f), 17f * (1f - u), 0.6f, Rgba.White.Mix(HqGreen, 0.25f + u * 0.6f).WithAlpha(1f - u * u), HqGreen.WithAlpha(0f)); EfWave(Hq2(b), 8f + 30f * KnUp(u), 18f * (1f - u) + 1f, HqGreen.WithAlpha(0.8f * (1f - u))); } EfEnd(); if (!glow) HqSparks(c + new Vector3(0f, 0f, 20f), a, 0.4f, 12, 120f, 120f, HqMint, 50 + i); }
                HqFlash(LkNow.Foes[e++].At(t) + new Vector3(0f, 0f, 18f), fl, 24f, Vector3.right, HqMint, glow);
            }
            if (fl >= 0f) { HqSlam(Vector3.zero, 128f, fl, HqGreen, 37, glow, false); V2 c = Hq2(LkAt(Vector3.zero)); float u = fl / 0.7f; if (u < 1f) { EfBegin(c, 70f); if (glow) EfPuff(c, 78f, 40f * (1f - u), HqGreen.WithAlpha(0.7f)); else HqHeart(new Vector3(c.X, c.Y, 76f + 12f * u), 11f * (0.4f + 0.6f * KnUp(fl / 0.12f)) * (1f + 0.3f * Mathf.Max(0f, Mathf.Sin(fl * 19f))), HqGreen.WithAlpha(1f - u * u * u)); EfEnd(); } }
        }

        // --- Field Dressing ---
        public void HqRoll(int id, Vector3 at, float turn, float s) => HqThing(id, at, 0f, s, 14f, () => { Vector3 ax = new Vector3(0.25f, 0.1f, 1f).normalized; MsLimb(ax * -4.4f, ax * 4.4f, 6.4f, 6.4f, HqCloth, 14); MsLimb(ax * -4.7f, ax * 4.7f, 2.3f, 2.3f, HqIron.Mix(HqCloth, 0.3f), 8); for (int i = 0; i < 3; i++) { Vector3 d = new Vector3(Mathf.Cos(turn + i * 2.1f), Mathf.Sin(turn + i * 2.1f), 0f); HqPlus(d * 6.3f, d, ax, 2.9f, HqCross); } }, 1f, 0f, HqCloth);
        /// A band of bandage along a way (px from where it all began), standing on edge, `wind` its turns; a red cross every so often.
        public void HqRibbon(Func<float, Vector3> way, int n, float w, float wind, float a, bool glow)
        {
            if (glow || a <= 0.02f) return; Vector3 p = LkAt(way(0f)), e0 = Vector3.forward; EfAir(20f); float run = 0f;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n; Vector3 q = LkAt(way(u)), d = q - p; if (d.sqrMagnitude < 0.01f) continue; Vector3 s = Vector3.Cross(d.normalized, Vector3.forward).normalized; float g = wind * u + 0.25f; Vector3 e = (Vector3.forward * Mathf.Cos(g) + s * Mathf.Sin(g)) * (w * 0.5f); if (i == 1) e0 = e;
                float k0 = 0.78f + 0.22f * Mathf.Abs(Mathf.Cos(g)); Rgba hi = EfShade(HqCloth, k0).WithAlpha(a), lowc = EfShade(HqCloth, k0 * 0.8f).WithAlpha(a); EfSolidAt(Hq2(q)); TmStrip(p + e0, q + e, q - e, p - e0, hi, hi, lowc, lowc); EfSolidDone(); EfStick(p + e0, q + e, 0.9f, 0.9f, Rgba.White.WithAlpha(a), Rgba.White.WithAlpha(a)); EfStick(p - e0, q - e, 0.9f, 0.9f, EfShade(HqCloth, 0.55f).WithAlpha(a), EfShade(HqCloth, 0.55f).WithAlpha(a));
                run += d.magnitude; if (run > 19f) { run = 0f; Vector3 c = (p + q) * 0.5f, f = d.normalized; EfStick(c - f * 2.6f, c + f * 2.6f, 1.9f, 1.9f, HqCross.WithAlpha(a), HqCross.WithAlpha(a)); EfStick(c - e.normalized * 2.6f, c + e.normalized * 2.6f, 1.9f, 1.9f, HqCross.WithAlpha(a), HqCross.WithAlpha(a)); } p = q; e0 = e;
            }
            EfEnd();
        }
    }
}
