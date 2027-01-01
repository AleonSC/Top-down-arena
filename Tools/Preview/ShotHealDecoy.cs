using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The Healer Soldier's Decoy Dummy reworked, three ways (ShotHealMock.cs runs them; Docs/HealerSoldierRework.md): `tubeman`, `swell`, `surprise`.
namespace Arena
{
    public static partial class HealMocks
    {
        /// A thing that springs: 0 before `t0`, past 1 and back to it.
        static float Spring(float t, float t0, float fast = 9f) { float a = t - t0; return a <= 0f ? 0f : 1f - Mathf.Exp(-a * fast) * Mathf.Cos(a * fast * 2.1f); }
        static Func<int, float, float> Facing(HealMock h, Vector3 at) => (k, t) => { Vector3 d = at - h.M.Foes[k].At(t); return Mathf.Atan2(d.y, d.x); };

        static HealMock Decoy(string id)
        {
            var h = new HealMock(); var m = h.M; var A = m.Allies;
            if (id == "tubeman")
            {
                m.Len = 3.6f; m.Zoom = 2.9f; m.Look = new V2(70f, -22f); Vector3 at = V(76f, 2f); float[] slap = { 1.2f, 1.56f, 1.92f }; const float Up = 0.56f, Slam = 2.52f;
                var mh = new StringBuilder("h 0 9 12 21,.1 -8 14 30,.18 -6 13 40,.28 22 7 30,.4 16 10 26,.6 10 13 28"); var ml = new StringBuilder("|l 0 11 -10 23,.18 12 -14 30,.28 2 -16 24,.6 10 -13 28"); var ms = new StringBuilder("|s .6 0"); var mu = new StringBuilder("|u .6 0"); int n = 0; for (float t = 0.78f; t < 2.1f; t += 0.17f, n++) { bool r = (n & 1) == 0; mh.Append("," + N(t) + (r ? " 4 20 57" : " 8 24 32")); ml.Append("," + N(t) + (r ? " 8 -24 32" : " 4 -20 57")); ms.Append("," + N(t) + (r ? " -13" : " 13")); mu.Append("," + N(t - 0.07f) + " 0," + N(t) + " 5"); }
                h.Me = C(mh + ",2.24 2 13 58,2.38 -4 9 60,2.52 21 7 10,2.72 20 8 12,2.95 8 13 30,3.12 -2 15 20,3.5 -2 15 20" + ml + ",2.24 2 -13 58,2.38 -4 -9 60,2.52 21 -7 10,2.72 20 -8 12,2.95 8 -13 30,3.12 -2 -15 20,3.5 -2 -15 20" + ms + ",2.24 0" + mu + ",2.2 0,2.28 0,2.4 15,2.52 0|c 0 2,.18 5,.28 7,.5 2,.8 4,2.2 9,2.36 -1,2.52 13,2.72 11,2.95 2|n 0 4,.18 -8,.28 24,.5 4,2.2 6,2.38 -20,2.52 46,2.72 38,2.95 0|w 0 0,.18 26,.28 -22,.5 0|R 0 -7 7 0,2.26 -7 9 0,2.4 -14 8 10,2.52 9 11 0,2.95 -6 9 0|L 0 7 -7 0,.26 13 -7 0,.7 7 -9 0,2.26 7 -9 0,2.4 -5 -7 8,2.52 -10 -10 0,2.95 7 -9 0");
                Mate(h, -34f, -56f, 0.7f); Mate(h, -56f, 56f, 0.7f); h.MateAim = (k, t) => k == 0 ? 0.28f : -0.3f; h.Fire(1, 0, 1.3f, 2.3f, 0.2f); h.Fire(2, 1, 1.3f, 2.3f, 0.1f);
                foreach (var w in new[] { "0 176 -44 0,1.15 108 -22 0,2.45 120 -6 0", "0 182 56 0,1.5 100 30 0,2.45 128 16 0", "0 50 -116 0,1.86 60 -40 0", "0 218 -4 0,1.3 156 -6 0,2.45 148 -4 0", "0 232 28 0,1.5 178 14 0,2.45 170 8 0" }) Foe(h, 0f, 0f, w); h.FoeAim = Facing(h, at);
                m.Knock(m.Foes[0], slap[0], V(40f, -26f), 44f, 0.45f, 0.4f); m.Knock(m.Foes[1], slap[1], V(34f, 30f), 46f, 0.45f, 0.3f); m.Knock(m.Foes[2], slap[2], V(-34f, -34f), 50f, 0.5f, 1.2f); m.Foes[0].Way = C("h 0 176 -44 0,1.15 108 -22 0,1.7 108 -22 0,2.45 82 24 0"); m.Foes[1].Way = C("h 0 182 56 0,1.5 100 30 0,2 100 30 0,2.45 96 -16 0"); foreach (int k in new[] { 0, 1, 3, 4 }) m.Knock(m.Foes[k], Slam + 0.01f * k, V(10f, (k & 1) == 0 ? -46f : 46f), 50f, 0.55f, 0.9f);
                for (int i = 0; i < 4; i++) Shoot(h, 0.95f + 0.34f * i, V(154f + 6f * i, i % 2 == 0 ? -6f : 16f, 20f), at + V(8f, 0f, 30f + 9f * i)); foreach (float s in slap) Beat(h, s, 0.045f, 5f); Beat(h, Up, 0.02f, 3f); Beat(h, Slam, 0.14f, 14f); m.Say = t => t < Up ? "Throw the fan" : t < 1.15f ? "Everyone looks at it" : t < 2.1f ? "It slaps whoever comes close" : t < Slam ? "Press again" : "Timber";
                Func<float, float> fall = t => 1.53f * In(t, 2.3f, Slam) * (1f - S(t, 2.78f, 3.02f)) - 0.34f * S(t, 2.1f, 2.28f) * (1f - S(t, 2.3f, 2.4f)); Func<float, float> fill = t => Spring(t, Up, 8f) * (1f - S(t, 3.08f, 3.5f)); Func<float, float> stiff = t => S(t, 2.08f, 2.26f) * (1f - S(t, 2.76f, 2.9f));
                h.Solids = app => { float t = ArenaApp.LkT; if (t < 0.28f) { if (t > 0.05f) app.HqFan(ArenaApp.HqHand(1, t, 4f) + V(0f, 0f, -6f), 0f, 0.8f); return; } if (t < 0.52f) { float u = L(t, 0.28f, 0.52f); app.HqFan(Vector3.Lerp(ArenaApp.HqHand(1, 0.28f, 4f), at, u) + V(0f, 0f, 110f * u * (1f - u)), u * 9f, 0.8f + 0.4f * u); return; } float hit = 0f; int arm = 0; for (int i = 0; i < 3; i++) if (On(t, slap[i] - 0.17f, slap[i] + 0.16f)) { hit = L(t, slap[i] - 0.17f, slap[i] + 0.06f); arm = i == 1 ? -1 : 1; } app.HqTubeMan(at, fill(t), fall(t), stiff(t), hit, arm, t); };
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT; app.HqPuff(at, ArenaApp.Age(0.52f), 34f, 1, glow); app.HqPuff(at, ArenaApp.Age(Up + 0.05f), 48f, 2, glow); if (!glow) { app.HqConfetti(at + V(0f, 0f, 40f), ArenaApp.Age(Up + 0.06f), 54f, 60f, 22, 3); if (On(t, 0.66f, 2.2f)) app.HqTaunt(at, t, 120f); } Vector3[] hitAt = { V(108f, -22f, 26f), V(100f, 30f, 24f), V(60f, -40f, 26f) }; for (int i = 0; i < 3; i++) { app.HqFlash(hitAt[i], ArenaApp.Age(slap[i]), 32f, hitAt[i] - at, ArenaApp.HqYellow, glow); if (!glow) app.HqSparks(hitAt[i], ArenaApp.Age(slap[i]), 0.35f, 10, 140f, 70f, ArenaApp.HqYellow, 10 + i); }
                    float b = ArenaApp.Age(Slam); for (int i = 0; i < 4; i++) { Vector3 p = at + V(22f + 32f * i, 0f); app.HqSlam(p, 62f + 14f * i, b - 0.018f * i, i == 3 ? ArenaApp.HqYellow : ArenaApp.HqGreen, 20 + i, glow, i % 2 == 1); } app.HqFlash(at + V(104f, 0f, 8f), b, 50f, V(1f, 0f), ArenaApp.HqWhite, glow); if (!glow) { app.HqConfetti(at + V(60f, 0f, 8f), b, 100f, 56f, 34, 30, 1.2f); app.HqSparks(at + V(70f, 0f, 6f), b, 0.5f, 22, 210f, 110f, ArenaApp.HqYellow, 31); } app.HqPuff(at, ArenaApp.Age(3.15f), 30f, 6, glow);
                };
                return h;
            }
            if (id == "swell")
            {
                m.Len = 3.45f; m.Zoom = 2.9f; m.Look = new V2(62f, -14f); Vector3 at = V(84f, 0f); float[] hit = { 0.92f, 1.14f, 1.34f, 1.52f, 1.68f, 1.82f, 1.94f }; const float Shot = 2.42f, Pop = 2.5f; Func<float, float> size = t => { float s = Spring(t, 0.5f, 10f); foreach (float x in hit) s += 0.24f * Spring(t, x, 11f); return s + 0.12f * L(t, 2f, Pop); };
                h.Me = C("h 0 9 12 21,.1 -9 14 30,.19 -7 13 42,.28 23 7 34,.42 15 11 24,.62 9 12 26,.95 9 12 26,1.06 12 9 34,1.5 11 9 34,1.72 0 15 22,1.8 -2 14 18,1.92 10 12 28,2.12 16 9 36,2.26 25 3 36,2.42 25 3 36,2.46 20 4 41,2.62 16 7 36,2.74 9 4 42,2.95 9 4 42,3.15 9 12 24|b 0 30 -50,1.8 30 -80,1.92 20 -40,2 20 120,2.08 20 280,2.18 10 360,2.3 0 360,2.42 0 360,2.46 0 392,2.62 0 366,2.76 -20 438,2.96 -20 438,3.15 0 350"
                    + "|l 0 11 -10 23,.19 12 -14 32,.28 0 -16 24,.62 11 -11 27,1.06 12 -9 34,1.5 11 -9 34,1.8 10 -13 28,2.2 -4 -16 27,2.62 -2 -16 26,3.15 11 -11 24|c 0 2,.19 5,.28 7,.5 2,1 3,1.1 7,1.6 8,1.8 4,2.26 6,2.5 7,2.7 2|n 0 4,.19 -8,.28 26,.5 4,1 6,1.1 14,1.6 16,1.8 0,2.26 10,2.46 -6,2.7 -2|w 0 0,.19 28,.28 -24,.5 0,1.8 12,2.26 -30,2.5 -24,2.75 6|R 0 -7 7 0,2.2 -11 8 0,3 -8 8 0|L 0 7 -7 0,.26 13 -7 0,.7 8 -8 0,2.2 12 -7 0,3 7 -8 0|s 1.06 0,1.2 5,1.36 -5,1.5 4,1.66 0");
                h.Gun = t => t > 1.8f; var a1 = Mate(h, -22f, -64f, 0.35f); var a2 = Mate(h, -52f, 52f, 0.35f); Heal(a1, 3f, 0.5f); Heal(a2, 3.04f, 0.5f); h.MateAim = (k, t) => k == 0 ? 0.35f : -0.35f;
                string[] ways = { "0 190 -30 0,.86 118 -12 0,.92 106 -8 6,1 120 -12 0,1.28 122 -12 0,1.34 110 -8 8,1.44 126 -12 0,1.76 128 -12 0,1.82 118 -8 8,1.94 134 -12 0", "0 186 46 0,1.08 112 26 0,1.14 102 18 7,1.24 116 28 0,1.62 118 30 0,1.68 108 22 8,1.8 122 32 0", "0 104 -130 0,1.46 86 -44 0,1.52 84 -34 7,1.64 86 -50 0,1.88 88 -52 0,1.94 86 -44 8,2.06 88 -58 0", "0 232 -8 0,.7 186 -6 0", "0 226 34 0,.8 180 34 0" }; foreach (var w in ways) Foe(h, 0f, 0f, w); h.FoeAim = Facing(h, at);
                for (int i = 0; i < 5; i++) { float t0 = 0.72f + 0.25f * i; Shoot(h, t0, m.Foes[3 + (i & 1)].At(t0) + V(-8f, 0f, 20f), at + V(12f, 0f, 24f + 6f * i)); } foreach (float x in hit) Beat(h, x, 0.02f, 3f); Beat(h, Shot, 0.03f, 4f); Beat(h, Pop, 0.17f, 16f); m.Throw(Pop + 0.01f, at, 185f, 88f, 72f, 0.62f, 0.5f); m.Say = t => t < 0.7f ? "The same dummy" : t < 2f ? "Every hit pumps it up" : t < Pop ? "One shot" : "POP";
                h.Solids = app =>
                {
                    float t = ArenaApp.LkT; if (t < 0.28f) { if (t > 0.05f) app.HqCan(ArenaApp.HqHand(1, t, 4f), t * 6f); return; } if (t < 0.5f) { float u = L(t, 0.28f, 0.5f); app.HqCan(Vector3.Lerp(ArenaApp.HqHand(1, 0.28f, 4f), at, u) + V(0f, 0f, 120f * u * (1f - u)), u * 16f); return; } if (t >= Pop) return;
                    float s = size(t), near = 0f, tense = L(t, 1.9f, Pop), shake = (0.02f + 0.05f * tense) * Mathf.Sin(ArenaApp.LkReal * 62f); foreach (float x in hit) { float a = t - x; if (a > 0f) near = Mathf.Max(near, Mathf.Exp(-a * 12f)); } float fat = Mathf.Max(0f, s - 1f); app.HqDummy(36, at + V(0f, 0f, 0f), Mathf.Max(0.05f, 0.9f + 0.42f * fat) * Mathf.Min(1f, s), 1f + 0.42f * fat + 0.2f * near + shake, 1f + 0.05f * fat - 0.16f * near - shake, Mathf.Sin(t * 11f) * (0.5f + near), 0.55f * near + 0.3f * tense * (0.5f + 0.5f * Mathf.Sin(ArenaApp.LkReal * 40f)), Rgba.White.Mix(ArenaApp.HqHot, 0.55f * Mathf.Clamp01(fat / 1.7f)));
                };
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT; app.HqPuff(at, ArenaApp.Age(0.5f), 40f, 1, glow); if (!glow) { app.HqConfetti(at + V(0f, 0f, 20f), ArenaApp.Age(0.52f), 46f, 46f, 18, 2, 1f); if (On(t, 0.6f, 2.4f)) app.HqTaunt(at, t, 120f); } for (int i = 0; i < hit.Length; i++) { float a = ArenaApp.Age(hit[i]); app.HqFlash(at + V(16f + 3f * i, i % 2 == 0 ? -10f : 12f, 24f), a, 20f, V(1f, 0f), ArenaApp.HqYellow, glow); app.HqAir(at + V(0f, 0f, 30f), a, 30f + 9f * i, glow); }
                    if (!glow && t > 1.95f && t < Pop) for (int i = 0; i < 7; i++) { float g = i * 0.9f + ArenaApp.LkReal * 1.5f; Vector3 c = at + V(0f, 0f, 52f), d = V(Mathf.Cos(g), 0.5f * Mathf.Sin(g), 0.8f * Mathf.Sin(g)); app.HqStreak(c + d * (70f + 8f * Mathf.Sin(ArenaApp.LkReal * 30f + i)), c + d * 54f, 4f, ArenaApp.HqRed, L(t, 1.95f, 2.1f)); }
                    app.HqTracer(ArenaApp.HqHand(1, Shot, 15f), at + V(-20f, 0f, 44f), Shot, ArenaApp.HqGreen, glow); float b = ArenaApp.Age(Pop); app.HqSlam(at, 205f, b, ArenaApp.HqYellow, 20, glow); if (!glow) app.HqSlam(at, 140f, b - 0.05f, ArenaApp.HqGreen, 21, false, false); app.HqClap(at + V(0f, 0f, 48f), V(0f, 0.6f, 0.8f), b, 1.5f, glow, ArenaApp.HqYellow);
                    if (!glow) { app.HqConfetti(at + V(0f, 0f, 40f), b, 170f, 120f, 110, 22, 1.5f); app.HqSparks(at + V(0f, 0f, 40f), b, 0.6f, 34, 260f, 150f, ArenaApp.HqYellow, 23); app.HqVinyl(at + V(0f, 0f, 44f), b); } for (int i = 0; i < 8; i++) { int k = i % 3; app.HqOrb(at + V(0f, 0f, 40f), q => k == 0 ? V(0f, 0f) : A[k - 1].At(q), Pop + 0.015f * i, Pop + 0.46f + 0.03f * i, 40 + i, glow); } for (int k = 0; k < 2; k++) app.HqHealed(A[k].At(t), ArenaApp.Age(3f + 0.04f * k), 5 + k, glow); app.HqHealed(V(0f, 0f), ArenaApp.Age(2.97f), 7, glow);
                };
                return h;
            }
            if (id == "surprise")
            {
                m.Len = 3.3f; m.Zoom = 3.1f; m.Look = new V2(16f, -12f); const float In_ = 0.34f, Out_ = 1.86f; float[] hit = { 0.86f, 1.02f, 1.16f, 1.3f, 1.44f, 1.56f };
                h.Me = C("h 0 9 12 21,.12 3 24 46,.24 10 3 30,.34 8 2 20,1.84 6 4 30,1.92 4 22 52,2 3 25 42,2.3 3 25 42,2.44 2 25 44,2.56 4 18 56,3 4 18 57,3.2 6 17 50|l 0 11 -10 23,.12 3 -24 46,.24 10 -3 30,.34 8 -2 20,1.84 6 -4 30,1.92 4 -22 52,2 3 -25 42,2.3 3 -25 42,2.44 2 -25 44,2.56 4 -18 56,3 4 -18 57,3.2 6 -17 50|c 0 2,.12 0,.3 15,1.84 15,1.94 0,2.36 0,2.46 12,2.62 2|n 0 4,.12 -10,.3 32,1.84 30,1.94 -14,2.3 -6,2.46 18,2.62 -12|u .1 0,.16 5,.24 0,1.84 0,1.98 30,2.16 36,2.3 26,2.44 0"
                    + "|y 1.84 0,2.44 1440|R 0 -7 7 0,1.84 -6 7 0,1.98 -4 8 10,2.3 -3 9 6,2.44 -10 11 0|L 0 7 -7 0,1.84 6 -7 0,1.98 8 -7 16,2.3 7 -8 10,2.44 11 -10 0");
                h.Gone = t => t > In_ && t < Out_; var a1 = Mate(h, -96f, -48f, 0.35f); var a2 = Mate(h, 104f, 62f, 0.3f); Heal(a1, 2.5f, 0.5f); Heal(a2, 2.52f, 0.55f); h.MateAim = (k, t) => k == 0 ? 0.42f : -2.6f; h.Fire(1, 0, 0.9f, 1.75f, 0.2f); h.Fire(2, 1, 0.95f, 1.75f, 0.1f);
                float[] g = { -0.3f, 0.75f, 2.1f, 3.3f, -1.75f }; for (int i = 0; i < 5; i++) { float c = Mathf.Cos(g[i]), s = Mathf.Sin(g[i]) * 0.9f; var w = new StringBuilder(string.Format(Inv, "0 {0} {1} 0,.34 {2} {3} 0,{4} {5} {6} 0", N(c * 150f), N(s * 150f), N(c * 112f), N(s * 112f), N(0.78f + 0.05f * i), N(c * 50f), N(s * 50f))); for (int k = 0; k < 2; k++) { float q = 0.86f + 0.07f * i + 0.42f * k; w.Append("," + N(q) + " " + N(c * 37f) + " " + N(s * 37f) + " 9," + N(q + 0.12f) + " " + N(c * 50f) + " " + N(s * 50f) + " 0," + N(q + 0.26f) + " " + N(c * 50f) + " " + N(s * 50f) + " 0"); } Foe(h, 0f, 0f, w.ToString()); } h.FoeAim = Facing(h, Vector3.zero);
                foreach (float x in hit) Beat(h, x, 0.012f, 2f); Beat(h, In_, 0.03f, 3f); Beat(h, Out_, 0.16f, 15f); m.Throw(Out_ + 0.01f, Vector3.zero, 130f, 92f, 76f, 0.62f, 0.7f); m.Say = t => t < In_ ? "Nothing to see here" : t < 1.7f ? "They beat up the dummy. You're in it" : t < Out_ ? "..." : "SURPRISE";
                h.Held = (app, v, r, l) => { float t = ArenaApp.LkT; if (t > 1.8f) { app.HqPopper(r, V(0.1f, 1f, 0.45f)); app.HqPopper(l, V(0.1f, -1f, 0.45f)); } };
                h.Solids = app => { float t = ArenaApp.LkT; if (t < 0.28f || t >= Out_) return; float s = Spring(t, 0.28f, 11f), near = 0f, tense = L(t, 1.62f, Out_); foreach (float x in hit) { float a = t - x; if (a > 0f) near = Mathf.Max(near, Mathf.Exp(-a * 13f)); } float shake = 0.09f * tense * Mathf.Sin(ArenaApp.LkReal * 66f); app.HqDummy(37, Vector3.zero, 1.12f * Mathf.Max(0.05f, s), 1f + 0.16f * near + 0.3f * tense + shake, 1f - 0.15f * near + 0.1f * tense - shake, Mathf.Sin(t * 13f) * (0.4f + near), 0.5f * near + 0.45f * tense * (0.5f + 0.5f * Mathf.Sin(ArenaApp.LkReal * 44f))); };
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT; app.HqPuff(Vector3.zero, ArenaApp.Age(0.28f), 46f, 1, glow); if (!glow) { app.HqConfetti(V(0f, 0f, 20f), ArenaApp.Age(0.3f), 46f, 46f, 20, 2, 1f); if (On(t, 0.4f, 1.8f)) app.HqTaunt(Vector3.zero, t, 110f); } for (int i = 0; i < hit.Length; i++) { float c = g[i % 5]; app.HqFlash(V(Mathf.Cos(c) * 18f, Mathf.Sin(c) * 18f, 24f), ArenaApp.Age(hit[i]), 18f, V(Mathf.Cos(c), Mathf.Sin(c)), ArenaApp.HqYellow, glow); }
                    float b = ArenaApp.Age(Out_); app.HqSlam(Vector3.zero, 165f, b, ArenaApp.HqYellow, 20, glow); app.HqClap(V(0f, 0f, 34f), V(0f, 0.6f, 0.8f), b, 1.2f, glow, ArenaApp.HqYellow); if (glow) { if (b >= 0f && b < 0.6f) app.HqGlow(V(0f, 0f, 40f), 40f, ArenaApp.HqYellow, 0.5f * (1f - b / 0.6f), true); } else
                    {
                        app.HqConfetti(V(0f, 0f, 30f), b, 120f, 90f, 60, 21, 1.4f); app.HqSparks(V(0f, 0f, 30f), b, 0.55f, 26, 220f, 150f, ArenaApp.HqYellow, 22); app.HqVinyl(V(0f, 0f, 26f), b);
                        for (int i = 0; i < 9; i++) { float q = 1.94f + 0.05f * i, a = ArenaApp.Age(q); if (a < 0f) break; for (int s = -1; s <= 1; s += 2) { Vector3 p = ArenaApp.HqHand(s, q, 0f); float dir = Mathf.Atan2(p.y, p.x); app.HqSpray(p, dir, a, 50 + i * 2 + s); } } for (int i = 0; i < 2; i++) { var w = new Vector3[2]; } app.HqStreamers(t, 1.92f, 2.44f);
                        app.HqConfetti(V(0f, 0f, 120f), ArenaApp.Age(2.1f), 190f, 40f, 90, 23, 1.6f);
                    }
                    for (int i = 0; i < 6; i++) { int k = i % 2; app.HqOrb(V(0f, 0f, 46f), q => A[k].At(q), 1.95f + 0.05f * i, 2.44f + 0.05f * i, 60 + i, glow); } for (int k = 0; k < 2; k++) { app.HqHealed(A[k].At(t), ArenaApp.Age(2.5f + 0.03f * k), 7 + k, glow, 1.2f); if (!glow) app.HqSwirl(A[k].At(t), ArenaApp.Age(2.5f), 1f); } app.HqPuff(Vector3.zero, ArenaApp.Age(2.44f), 34f, 9, glow);
                };
                return h;
            }
            return null;
        }
    }

    public partial class ArenaApp
    {
        public void HqCan(Vector3 at, float turn) => HqThing(33, at, 0f, 1.5f, 20f, () => { if (BmAb("DecoyDummy")) BmHang("canister", BmBone.Root.Turn(Vector3.zero, turn, 0.4f * turn)); });
        static readonly Rgba HqTube1 = new Rgba(0.3f, 0.78f, 0.44f);
        void HqFanBox() { MsBox(new Vector3(0f, 0f, 7f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(11f, 11f, 7f), 2f, HqWhite); MsLimb(new Vector3(0f, 0f, 13f), new Vector3(0f, 0f, 16.5f), 9.6f, 9f, HqIron, 16); MsHoop2(new Vector3(0f, 0f, 16.4f), Vector3.forward, 9.4f, 1.3f, HqYellow, 18); HqPlus(new Vector3(0f, -11.2f, 7f), -Vector3.up, Vector3.forward, 4.4f, HqCross); HqPlus(new Vector3(11.2f, 0f, 7f), Vector3.right, Vector3.forward, 4.4f, HqCross); }
        public void HqFan(Vector3 at, float turn, float s) => HqThing(34, at, turn, s, 22f, HqFanBox);
        /// The inflatable tube man over its fan: `fill` how blown up, `fall` how far he has tipped ahead (rad), `stiff` 0 flailing to 1 rigid, `hit` a slap on its way with arm `arm`.
        internal void HqTubeMan(Vector3 at, float fill, float fall, float stiff, float hit, int arm, float t) => HqThing(35, at, 0f, 1.12f, 130f, () =>
        {
            HqFanBox(); if (fill < 0.04f) return; float H = 96f * Mathf.Min(1.12f, fill), loose = 1f - stiff, limp = Mathf.Clamp01(1f - fill); Vector3 dir = new Vector3(Mathf.Sin(fall), 0f, Mathf.Cos(fall)), side = new Vector3(Mathf.Cos(fall), 0f, -Mathf.Sin(fall)), foot = new Vector3(0f, 0f, 15f); float lash = hit > 0f ? Mathf.Sin(hit * MathX.Pi) : 0f;
            Func<float, Vector3> way = q => { float w = loose * q * (1.1f - 0.1f * q); Vector3 p = foot + dir * (H * q) + side * (w * (17f * Mathf.Sin(t * 8.4f - q * 4.2f) + 7f * Mathf.Sin(t * 15f - q * 7f))) + Vector3.up * (w * (5f * Mathf.Sin(t * 6.7f + 1f - q * 3.8f) + arm * 16f * lash)); p.z = Mathf.Max(p.z - 40f * limp * q * q, 8f); return p; };
            float fat = 1f + 0.45f * stiff; Func<float, float> rad = q => (9.2f - 1.2f * q + 0.5f * Mathf.Sin(q * 30f)) * fat * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(fill)) * (q > 0.97f ? 0.72f : 1f); HqTube(way, rad, HqTube1, 20, 14);
            Vector3 top = way(1f), ax = (top - way(0.93f)).normalized, chest = way(0.56f); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f; Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f); MsLimb(top + o * 3f, top + ax * (9f + 2f * Mathf.Sin(t * 24f + i * 2f)) + o * (8f + 3f * Mathf.Sin(t * 19f + i)), 1.5f, 0.5f, i % 3 == 0 ? HqYellow : i % 3 == 1 ? HqCross : DecoyVinylDark, 5); }
            // (y here is to its left; his face and the cross look at the camera, or up when he's down)
            Vector3 f = (new Vector3(0f, -0.85f, 0.45f) + new Vector3(0f, 0.4f, 0.6f) * Mathf.Clamp01(fall)).normalized, head = way(0.86f), hx = (way(0.9f) - way(0.82f)).normalized, hr = Vector3.Cross(hx, f).normalized; f = Vector3.Cross(hr, hx).normalized; float r = rad(0.86f);
            for (int s = -1; s <= 1; s += 2) { Vector3 e = head + f * (r * 0.9f) + hr * (s * 4.3f) + hx * 3.6f; MsBlob(e, hr, f, hx, 4.4f, 2.4f, 5f, HqWhite); MsBlob(e + f * 1.5f + hr * (1f * Mathf.Sin(t * 17f + s)) + hx * (1f * Mathf.Cos(t * 13f)), hr, f, hx, 2.1f, 1.3f, 2.3f, HqIron); }
            Func<float, Vector3> grin = q => { float g = MathX.Pi * (0.12f + 0.76f * q); return head + f * (r * 0.98f) - hr * (Mathf.Cos(g) * 5.4f) - hx * (Mathf.Sin(g) * 5f - 0.5f); }; HqTube(grin, q => 1.1f, HqIron, 9, 6);
            Vector3 cx = (way(0.6f) - way(0.52f)).normalized, cr = Vector3.Cross(cx, new Vector3(0f, -0.85f, 0.45f)).normalized, cf = Vector3.Cross(cr, cx).normalized; MsLimb(chest + cf * (rad(0.56f) * 0.8f), chest + cf * (rad(0.56f) * 1.04f), 7.6f, 7.6f, HqWhite, 16); HqPlus(chest + cf * (rad(0.56f) * 1.06f), cf, cx, 5f, HqCross);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = way(0.7f); float L = 50f * Mathf.Min(1f, fill) * (1f + 0.25f * (arm == s ? lash : 0f)); Vector3 outw = new Vector3(0.25f * s, s, 0f).normalized; int S = s; bool mine = arm == s && hit > 0f; float wind = mine ? Mathf.Lerp(1.5f, -0.75f, Mathf.Clamp01(hit * 1.25f)) : 0f;
                Func<float, Vector3> a = q => { float up = mine ? wind : 0.55f + 0.75f * Mathf.Sin(t * 10.5f + S * 1.4f) + 0.9f * q * Mathf.Sin(t * 13f - q * 4.5f + S); up = Mathf.Lerp(up, 1.35f, stiff); Vector3 o = Vector3.Lerp(outw, dir * 0.2f + outw, stiff); Vector3 d = o.normalized * Mathf.Cos(up) + (stiff > 0.5f ? dir : Vector3.forward) * Mathf.Sin(up) + side * (mine ? 0.55f * q * lash : 0.35f * loose * Mathf.Sin(t * 9f - q * 5f + S)); Vector3 p = root + d.normalized * (L * q); p.z = Mathf.Max(p.z - 30f * limp * q, 4f); return p; };
                HqTube(a, q => (4.6f - 0.9f * q + (q > 0.86f ? 1.6f : 0f)) * fat * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(fill)), DecoyVinyl, 14, 10); Vector3 hand = a(1f), hd = (hand - a(0.9f)).normalized; for (int i = -1; i <= 1; i++) { Vector3 w = Vector3.Cross(hd, Vector3.forward).normalized; MsLimb(hand, hand + hd * 7f + w * (i * 4f) + new Vector3(0f, 0f, 1.5f * Mathf.Sin(t * 30f + i)), 1.6f, 0.7f, HqYellow, 5); }
            }
        }, 1f, 0f, HqMint);
        /// A party popper in a fist.
        internal void HqPopper(Vector3 h, Vector3 w) { w = w.normalized; MsLimb(h - w * 5f, h + w * 8f, 1.2f, 4.6f, HqCross, 12); MsHoop2(h + w * 2f, w, 3f, 0.9f, HqYellow, 12); MsHoop2(h + w * 7.6f, w, 4.7f, 1f, HqYellow, 12); }
        /// Rings closing in on what draws them, and a mark over it.
        public void HqTaunt(Vector3 px, float t, float r) { V2 c = Hq2(LkAt(px)); EfBegin(c, 3f); EfDown(); for (int i = 0; i < 2; i++) { float u = Mathf.Repeat(t * 1.1f + i * 0.5f, 1f), q = r * (1f - 0.8f * u); for (int k = 0; k < 12; k++) Arc(c, q, 3f * u + 1f, HqYellow.WithAlpha(0.6f * Mathf.Sin(u * MathX.Pi)), 5, k * MathX.Tau / 12f + t * 0.8f, MathX.Tau / 20f); } EfUp(); EfEnd(); }
        /// Air pumped into it: a soft ring swelling.
        public void HqAir(Vector3 px, float a, float r, bool glow) { if (glow || a < 0f || a > 0.3f) return; float u = a / 0.3f; EfBegin(Hq2(LkAt(px)), px.z); HqHoop(LkAt(px), new Vector3(0f, 0.5f, 0.6f), r * (0.8f + 0.5f * KnUp(u)), 2.6f * (1f - u) + 0.4f, Rgba.White.WithAlpha(0.42f * (1f - u))); EfEnd(); }
        /// The burst skin: rags of it whirling out, and the helmet going up.
        public void HqVinyl(Vector3 px, float a)
        {
            if (a < 0f || a > 1.1f) return; Vector3 c = LkAt(px); EfAir(30f); for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f + 0.3f * EfNoise(i * 3), sp = 190f + 70f * EfNoise(i * 5), o = (1f - Mathf.Exp(-3f * a)) / 3f, z = c.z + (150f + 60f * EfNoise(i * 7)) * a - 330f * a * a; if (z < 1f) z = 1f; Vector3 p = new Vector3(c.x + Mathf.Cos(g) * sp * o, c.y + Mathf.Sin(g) * sp * o, z), d = new Vector3(Mathf.Cos(a * 13f + i), Mathf.Sin(a * 11f + i), 0.6f * Mathf.Sin(a * 15f + i)).normalized; float al = 1f - Mathf.Clamp01((a - 0.7f) / 0.4f); Rgba k = (i % 3 == 0 ? DecoyVinylDark : DecoyVinyl).WithAlpha(al); EfStick(p - d * 7f, p + d * 7f, 9f, 3f, k, EfShade(k, 0.7f)); } EfEnd();
        }
        /// A popper's blast: paper in a cone.
        internal void HqSpray(Vector3 px, float dir, float a, int seed) { if (a < 0f || a > 0.8f) return; Vector3 c = LkAt(px); EfAir(30f); float o = (1f - Mathf.Exp(-5f * a)) / 5f; for (int i = 0; i < 9; i++) { float g = dir + 0.4f * EfNoise(seed + i * 3), sp = 420f + 160f * EfNoise(seed + i * 5), z = Mathf.Max(1.5f, c.z + (90f + 60f * EfNoise(seed + i * 7)) * a - 190f * a * a), s = 3.6f, h = a * 14f + i; Vector3 p = new Vector3(c.x + Mathf.Cos(g) * sp * o, c.y + Mathf.Sin(g) * sp * o, z), d = new Vector3(Mathf.Cos(h), Mathf.Sin(h * 0.8f), Mathf.Sin(h * 1.3f)).normalized; Rgba k = DecoyConfetti[(i + seed) % DecoyConfetti.Length].WithAlpha(1f - Mathf.Clamp01((a - 0.5f) / 0.3f)); EfStick(p - d * s, p + d * s, 3.4f, 3.4f, k, EfShade(k, 0.75f)); } EfEnd(); }
        /// Two paper streamers whirled round by the poppers.
        internal void HqStreamers(float t, float t0, float t1)
        {
            if (t < t0 || t > t1 + 0.4f) return; float gone = Mathf.Clamp01((t - t1) / 0.4f); for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 2; j++) { EfAir(40f); Vector3 was = Vector3.zero; for (int i = 0; i <= 26; i++) { float q = t - i * 0.0065f; if (q < t0) break; Vector3 h = HqHand(s, Mathf.Min(q, t1), 8f), o = new Vector3(h.x, h.y, 0f); Vector3 p = LkAt(h + o.normalized * (i * (2.2f + 1.2f * j)) + new Vector3(0f, 0f, 6f * Mathf.Sin(i * 0.9f + t * 20f) - 0.5f * i * j)); if (i > 0) { Rgba c = (j == 0 ? s > 0 ? HqYellow : HqGreen : s > 0 ? HqCross : HqWhite).WithAlpha((1f - i / 28f) * (1f - gone)); EfStick(was, p, 5f, 5f, c, EfShade(c, 0.85f)); } was = p; } EfEnd(); }
        }
    }
}
