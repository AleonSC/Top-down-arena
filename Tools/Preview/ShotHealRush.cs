using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The Healer Soldier's Adrenaline Shot reworked, three ways (ShotHealMock.cs runs them; Docs/HealerSoldierRework.md): `needle`, `highfive`, `redline`.
namespace Arena
{
    public static partial class HealMocks
    {
        static HealMock Rush(string id)
        {
            var h = new HealMock(); var m = h.M; var A = m.Allies;
            if (id == "needle")
            {
                m.Len = 3.5f; m.Zoom = 3.1f; m.Look = new V2(44f, -4f); m.Base = t => V(60f * S(t, 0.5f, 0.77f) - 20f * S(t, 1.36f, 1.7f), -4f * S(t, 0.5f, 0.77f)); const float Ram = 0.77f, Kick = 1.4f, Spray = 1.86f, Self = 2.56f;
                float gA = Mathf.Atan2(-62f, -66f), gB = Mathf.Atan2(66f, -84f) - MathX.Tau; h.Aim = t => t < 1.5f ? 0f : gA * S(t, 1.5f, 1.8f) + (gB - gA) * S(t, 2.04f, 2.3f) + (-MathX.Tau - gB) * S(t, 2.62f, 2.86f);
                h.Me = C("h 0 9 12 21,.12 -4 15 40,.2 -5 13 47,.3 6 11 47,.42 10 9 40,.52 3 11 22,.68 0 11 21,.77 13 9 24,.84 14 9 24,.95 9 10 25,1.25 -3 12 26,1.34 4 11 25,1.44 1 12 29,1.62 2 11 24,1.84 1 10 25,1.9 4 10 24,2.3 10 9 25,2.42 8 14 42,2.5 10 14 46,2.56 9 11 27,2.66 9 11 27,2.8 -2 20 30,2.95 9 12 24"
                    + "|b 0 30 -60,.16 150 60,.24 200 70,.34 380 20,.44 700 10,.52 720 0,.77 720 0,1.3 720 4,1.44 720 12,1.62 720 16,1.84 720 22,2.3 720 18,2.42 720 -70,2.56 720 -86,2.7 720 -86,2.82 760 -10|g 0 0,.2 0,.3 1,2.64 1,2.74 0|l 0 11 -10 23,.3 8 -6 40,2.7 10 -8 24,2.9 2 -20 38,3.1 2 -19 36"
                    + "|c 0 2,.2 0,.52 8,.68 9,.77 10,1.2 8,1.34 4,1.46 2,1.84 7,2.3 6,2.45 0,2.56 7,2.72 9,2.84 -1,3 3|n 0 4,.2 -8,.52 16,.7 30,.77 36,.9 20,1.2 -14,1.36 -16,1.5 6,1.84 2,1.92 10,2.3 8,2.46 -10,2.56 26,2.72 20,2.84 -20,3.05 2|w 0 0,.2 20,.52 26,.77 -14,1.2 18,1.5 6,1.84 14,2.3 -6,2.5 0,2.9 -16|u 2.72 0,2.84 9,2.96 0"
                    + "|R 0 -7 7 0,.5 -9 9 0,.56 12 6 4,.62 -12 6 2,.68 12 5 6,.77 -16 9 0,1.28 -14 9 0,1.36 8 2 16,1.4 25 0 22,1.48 18 2 18,1.58 -4 9 0,2.5 -6 9 0,2.56 2 10 0,2.9 -7 8 0|L 0 7 -7 0,.5 9 -8 0,.56 -12 -6 2,.62 12 -6 5,.68 -12 -6 2,.77 14 -7 0,1.28 9 -7 0,1.6 8 -8 0,2.9 8 -8 0");
                var a1 = Mate(h, -26f, -66f, 0.6f); var a2 = Mate(h, -44f, 62f, 0.5f); Heal(a1, 1.95f, 0.2f); Heal(a2, 2.25f, 0.25f); h.MateAim = (k, t) => k == 0 ? 0.45f : -0.2f;
                var big = Foe(h, 0f, 0f, "0 150 -8 0,.7 104 -5 0,.77 104 -5 0,.84 112 -5 0,1.4 104 -5 6"); big.Type = EnemyType.Brute; m.Knock(big, Kick, V(66f, -4f), 34f, 0.5f, 1.2f); big.Stuns.Add(new Vector2(Ram, Kick)); var f1 = Foe(h, 0f, 0f, "0 196 -40 0,1.5 154 -26 0"); var f2 = Foe(h, 0f, 0f, "0 196 34 0,1.5 152 20 0"); var f3 = Foe(h, 0f, 0f, "0 160 84 0,2 130 66 0"); m.Knock(f1, 1.56f, V(26f, -40f), 50f); m.Knock(f2, 1.58f, V(30f, 38f), 46f);
                Beat(h, Ram, 0.13f, 9f); Beat(h, Kick, 0.07f, 6f); Beat(h, Self, 0.07f, 6f); h.Fire(1, 1, 2.1f, 3.4f, 0.13f); h.Fire(2, 3, 2.4f, 3.4f, 0.075f); h.Red = (k, t) => k == 0 ? S(t, Self, Self + 0.1f) : k == 1 ? S(t, 1.96f, 2.1f) : S(t, 2.26f, 2.4f);
                Func<float, float> fill = t => S(t, 0.86f, 1.3f) * (1f - 0.42f * L(t, Spray, 2.05f) - 0.42f * L(t, 2.2f, 2.4f) - 0.16f * L(t, Self, Self + 0.1f)); h.Held = (app, v, r, l) => { float t = ArenaApp.LkT; if (t > 0.14f && t < 2.78f) app.HqNeedle(v, r, fill(t), 1f); }; m.Say = t => t < 0.84f ? "One big needle" : t < 1.36f ? "Draws out their speed" : t < 1.84f ? "Boot" : t < 2.45f ? "Into both allies" : "The last of it: you";
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT; Vector3 b = big.At(t) + V(0f, 0f, 24f), tip = ArenaApp.HqHand(1, t, 0f) + V(44f, 0f, 2f); app.HqFlash(V(92f, -4f, 24f), ArenaApp.Age(Ram), 34f, V(1f, 0f), ArenaApp.HqRed, glow); if (!glow) app.HqSparks(V(90f, -4f, 24f), ArenaApp.Age(Ram), 0.4f, 14, 130f, 80f, ArenaApp.HqRed, 3);
                    if (!glow && On(t, 0.84f, 1.34f)) { for (int i = 0; i < 16; i++) { float u = Mathf.Repeat(t * 3.2f + i / 16f, 1f), g = i * 2.4f + t * 5f, r = 30f * (1f - u); Vector3 p = b + V(Mathf.Cos(g) * r * 0.5f, Mathf.Sin(g) * r, 22f * Mathf.Sin(g * 1.3f) * (1f - u)); app.HqStreak(Vector3.Lerp(p, tip, u * 0.6f), Vector3.Lerp(p, tip, u * 0.6f + 0.14f), 3.4f * (0.4f + u), ArenaApp.HqRed, 0.9f * Mathf.Sin(u * 3.1f)); } }
                    if (glow && On(t, 0.84f, 1.34f)) app.HqGlow(tip, 22f, ArenaApp.HqRed, 0.55f, true);
                    app.HqFlash(V(88f, -5f, 22f), ArenaApp.Age(Kick), 30f, V(1f, 0f), ArenaApp.HqYellow, glow); app.HqFlash(f1.At(1.56f) + V(0f, 0f, 18f), ArenaApp.Age(1.57f), 22f, V(1f, 0f), ArenaApp.HqYellow, glow); app.HqFlash(f2.At(1.58f) + V(0f, 0f, 18f), ArenaApp.Age(1.59f), 22f, V(1f, 0f), ArenaApp.HqYellow, glow);
                    for (int k = 0; k < 2; k++)
                    {
                        float t0 = k == 0 ? Spray : 2.2f, t1 = k == 0 ? 2.05f : 2.4f; if (t < t0 || t > t1 + 0.3f) continue; Vector3 e = A[k].At(t) + V(0f, 0f, 26f), aim = V(Mathf.Cos(h.Aim(t)), Mathf.Sin(h.Aim(t))), o = m.Base(t) + aim * 46f + V(0f, 0f, 38f); float cut = Mathf.Clamp01((t - t1) / 0.2f), go = Mathf.Clamp01((t - t0) / 0.1f);
                        app.HqJet(u => Vector3.Lerp(o, e, u) + V(0f, 0f, 16f * Mathf.Sin(u * 3.14f)) + V(Mathf.Sin(u * 17f - t * 40f), Mathf.Cos(u * 15f - t * 37f), 0f) * (2.5f * u), cut, go, 9f, ArenaApp.HqRed, ArenaApp.HqHot, glow); if (!glow && go >= 1f) { float q = Mathf.Floor(ArenaApp.LkReal / 0.05f) * 0.05f; for (int i = 0; i < 4; i++) if (t < t1 + 0.05f) app.HqSparks(e, ArenaApp.LkReal - q + i * 0.05f, 0.24f, 6, 90f, 70f, ArenaApp.HqRed, (int)(q * 200f) - i * 10, 0f, MathX.Pi, 2.6f); }
                        app.HqHealed(A[k].At(t), t - t0 - 0.1f, 5 + k, glow, 0.8f);
                    }
                    float s = ArenaApp.Age(Self); app.HqSlam(m.Base(t), 74f, s, ArenaApp.HqRed, 44, glow, false); app.HqRush(m.Base(t) + V(0f, 0f, 0f), S(t, Self, Self + 0.15f), 0, glow); app.HqRush(A[0].At(t), S(t, 1.98f, 2.1f), 1, glow); app.HqRush(A[1].At(t), S(t, 2.3f, 2.42f), 2, glow);
                };
                return h;
            }
            if (id == "highfive")
            {
                m.Len = 3.2f; m.Zoom = 3.1f; const float Jab = 0.28f, Five = 1.3f, Two = 2.06f; Vector3 dps = V(150f, -14f), tank = V(206f, 44f); m.Look = new V2(30f, -4f); m.Eye = t => V(104f * S(t, 0.45f, 1.45f) + 34f * S(t, 1.6f, 2.1f), 10f * S(t, 1.5f, 2.1f));
                m.Base = t => t < Five + 0.24f ? V(KtL(t, 0.5f, 0f, 0.62f, 16f, 0.95f, 92f, 1.3f, 132f), 10f * Mathf.Sin(L(t, 0.5f, 1.2f) * 6.28f) - 14f * S(t, 1.05f, 1.3f)) : Vector3.Lerp(V(132f, -14f), V(186f, 38f), S(t, 1.58f, 2.04f)); h.Aim = t => 0.77f * S(t, 1.5f, 1.66f) - 0.97f * S(t, 2.2f, 2.45f);
                h.Me = C("h 0 9 12 21,.1 12 14 38,.2 12 14 42,.28 7 12 15,.36 7 12 15,.44 -6 24 34,.5 -4 20 28" + Run(0.52f, 1.02f, 0.25f).Split('|').First(x => x.StartsWith("h")).Substring(1).Insert(0, ",").Replace(",  ", ",").Replace(", ", ",") + ",1.1 -4 14 34,1.2 2 13 55,1.3 15 7 60,1.38 16 7 59,1.5 6 15 34,1.62 -5 12 22,1.74 15 12 31,1.86 -6 14 28,1.98 -8 16 46,2.06 18 6 44,2.16 18 5 42,2.34 12 14 30,2.5 9 12 24"
                    + "|l 0 11 -10 23,.2 9 -12 26,.36 10 -14 20,.44 -6 -24 34,.5 -4 -20 28" + Run(0.52f, 1.02f, 0.25f).Split('|').First(x => x.StartsWith("l")).Substring(1).Insert(0, ",").Replace(",  ", ",").Replace(", ", ",") + ",1.1 2 -16 30,1.3 -6 -18 30,1.5 8 -18 32,1.62 14 -11 31,1.74 -5 -12 22,1.86 12 -14 30,2.06 -8 -18 28,2.34 11 -12 25|u 1.04 0,1.16 20,1.3 32,1.38 29,1.52 0,1.94 0,2.02 9,2.06 9,2.16 0"
                    + "|c 0 2,.2 0,.28 7,.38 9,.46 -1,.54 5,1.02 7,1.16 -1,1.3 -1,1.54 11,1.66 5,1.94 7,2.06 1,2.2 9,2.4 3|n 0 4,.2 -4,.28 20,.38 18,.46 -24,.56 20,1 22,1.14 -4,1.24 -12,1.3 16,1.5 24,1.66 20,1.94 10,2.06 24,2.3 6|w 0 0,.9 0,1.2 30,1.3 -24,1.5 0,1.96 26,2.06 -20,2.4 0|R 0 -7 7 0,.5 -9 8 0"
                    + Run(0.52f, 1.02f, 0.25f, false).Split('|').First(x => x.StartsWith("R")).Substring(1).Insert(0, ",").Replace(", ", ",") + ",1.16 10 6 14,1.3 -10 7 8,1.52 9 9 0,1.64 -14 6 3,1.76 12 6 1,1.88 -12 6 4,2.04 -10 8 2,2.2 -8 9 0|L 0 7 -7 0,.5 9 -8 0" + Run(0.52f, 1.02f, 0.25f, false).Split('|').First(x => x.StartsWith("L")).Substring(1).Insert(0, ",").Replace(", ", ",") + ",1.16 -12 -6 4,1.3 2 -7 14,1.52 -9 -9 0,1.64 12 -6 1,1.76 -13 -6 3,1.88 12 -6 1,2.04 10 -7 6,2.2 8 -9 0");
                var a2 = Mate(h, tank.x, tank.y, 0.4f, "h 0 9 9 24,1.7 9 9 24,1.94 0 16 48,2.06 15 7 46,2.16 15 7 44,2.4 9 9 24|l 0 20 -4 26,1.8 14 -12 26,2.2 14 -12 26,2.4 20 -4 26|g 0 1,1.7 1,1.8 0,2.3 0,2.42 1|b 0 -4 -2|n 0 6,1.94 -12,2.06 16,2.4 6|c 0 3,1.94 2,2.06 6,2.4 3|w 0 14,1.94 24,2.06 -10,2.4 14|R 0 -8 8 0|L 0 8 -7 0");
                var a1 = Mate(h, dps.x, dps.y, 0.4f, "h 0 9 9 24,.95 9 9 24,1.12 -2 14 38,1.2 2 12 54,1.3 14 7 60,1.38 14 7 58,1.56 12 12 30,1.7 9 9 24|l 0 20 -4 26,1 12 -14 26,1.3 -4 -18 30,1.7 20 -4 26|g 0 1,.95 1,1.05 0,1.6 0,1.72 1|b 0 -4 -2|n 0 6,1.1 14,1.22 -12,1.3 14,1.7 6|u 1.08 0,1.18 17,1.3 30,1.38 27,1.52 0|c 0 3,1.06 10,1.18 0,1.5 10,1.7 3|w 0 14,1.2 24,1.3 -20,1.7 14|R 0 -8 8 0,1.08 -8 8 0,1.22 -12 7 10,1.52 -8 9 0|L 0 8 -7 0,1.08 8 -7 0,1.22 2 -7 15,1.52 8 -8 0");
                Heal(a1, Five, 0.35f); Heal(a2, Two, 0.35f); h.MateAim = (k, t) => k == 1 ? MathX.Pi * (S(t, 0.9f, 1.08f) - S(t, 1.5f, 1.68f)) + 0.2f : 3.6f * (S(t, 1.62f, 1.84f) - S(t, 2.2f, 2.44f)) + 0.35f; h.MateGun = (k, t) => k == 0 ? !On(t, 1.72f, 2.38f) : !On(t, 0.98f, 1.66f);
                string[] ways = { "0 78 16 0,.7 44 12 0", "0 120 -10 0,.85 76 -6 0", "0 136 66 0,1.2 112 42 0", "0 132 -84 0,1.2 120 -62 0", "0 262 -40 0,2 238 -22 0", "0 286 22 0,2 252 22 0" }; foreach (var w in ways) Foe(h, 0f, 0f, w);
                m.Knock(m.Foes[0], 0.7f, V(-4f, 44f), 48f, 0.5f, 0.9f); m.Knock(m.Foes[1], 0.86f, V(10f, -46f), 48f, 0.5f, 0.9f); m.Knock(m.Foes[2], Five + 0.02f, V(-26f, 30f), 50f); m.Knock(m.Foes[3], Five + 0.02f, V(-14f, -26f), 50f); m.Knock(m.Foes[4], Two + 0.02f, V(34f, -24f), 46f); m.Knock(m.Foes[5], Two + 0.02f, V(36f, 4f), 46f);
                Beat(h, Jab, 0.07f, 4f); Beat(h, 0.7f, 0.03f, 4f); Beat(h, 0.86f, 0.03f, 4f); Beat(h, Five, 0.15f, 11f); Beat(h, Two, 0.12f, 10f); h.Fire(2, 3, 1.84f, 3.1f, 0.075f); h.Fire(1, 5, 2.5f, 3.1f, 0.13f); h.Red = (k, t) => k == 0 ? S(t, Jab, Jab + 0.1f) : k == 2 ? S(t, Five, Five + 0.06f) : S(t, Two, Two + 0.06f);
                h.Held = (app, v, r, l) => { float t = ArenaApp.LkT; if (t < 0.44f) app.HqShot(r, new Vector3(-0.1f, -0.1f, -1f), 1f - S(t, Jab, Jab + 0.07f)); }; h.Solids = app => { float t = ArenaApp.LkT; if (t > Jab && t < 1.3f) app.HqGhosts(0, 4, 0.045f, 0.5f * S(t, 0.5f, 0.6f)); else if (On(t, 1.6f, 2.1f)) app.HqGhosts(0, 4, 0.045f, 0.5f); }; m.Say = t => t < 0.5f ? "A jab in the thigh" : t < 1.24f ? "Through them" : t < 1.6f ? "High five!" : t < 2f ? "..." : "And another!";
                Vector3 c1 = V(141f, -14f, 78f), c2 = V(197f, 42f, 52f);
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT; app.HqSlam(V(0f, 0f), 66f, ArenaApp.Age(Jab), ArenaApp.HqRed, 12, glow, false); app.HqRush(m.Base(t), S(t, Jab, Jab + 0.1f), 0, glow); if (!glow && (On(t, 0.56f, 1.1f) || On(t, 1.62f, 2f))) app.HqSmokeTrail(m.Base, t);
                    app.HqFlash(V(48f, 12f, 20f), ArenaApp.Age(0.7f), 24f, V(0f, 1f), ArenaApp.HqRed, glow); app.HqFlash(V(78f, -6f, 20f), ArenaApp.Age(0.86f), 24f, V(0f, 1f), ArenaApp.HqRed, glow); app.HqClap(c1, V(1f, 0f), ArenaApp.Age(Five), 1f, glow); app.HqClap(c2, V(0.7f, 0.7f), ArenaApp.Age(Two), 1f, glow);
                    app.HqSlam(V(141f, -14f), 128f, ArenaApp.Age(Five) - 0.04f, ArenaApp.HqRed, 13, glow); app.HqSlam(V(197f, 42f), 118f, ArenaApp.Age(Two) - 0.04f, ArenaApp.HqRed, 17, glow); app.HqHealed(A[1].At(t), ArenaApp.Age(Five) - 0.1f, 3, glow, 0.9f); app.HqHealed(A[0].At(t), ArenaApp.Age(Two) - 0.1f, 4, glow, 0.9f);
                    app.HqRush(A[1].At(t) + V(0f, 0f, h.Mates[1].At(12, t, 0f)), S(t, Five + 0.1f, Five + 0.25f), 1, glow); app.HqRush(A[0].At(t), S(t, Two + 0.1f, Two + 0.25f), 2, glow);
                };
                return h;
            }
            if (id == "redline")
            {
                m.Len = 3.15f; m.Zoom = 3.2f; m.Look = new V2(14f, -4f); float[] dose = { 0.24f, 0.78f, 1.34f }, pulse = { 1.72f, 1.94f, 2.2f }, size = { 78f, 116f, 176f }; Vector3 P1 = V(44f, -34f), P2 = V(58f, 30f); float g1 = Mathf.Atan2(P1.y, P1.x), g2 = Mathf.Atan2(64f, 14f);
                m.Base = t => Vector3.Lerp(Vector3.Lerp(Vector3.zero, P1, S(t, 0.4f, 0.54f)), Vector3.Lerp(P2, V(10f, 0f), S(t, 1.12f, 1.28f)), S(t, 0.94f, 1.08f)); h.Aim = t => g1 * S(t, 0.3f, 0.42f) + (g2 - g1) * S(t, 0.7f, 0.94f) - g2 * S(t, 1.12f, 1.3f);
                h.Me = C("h 0 9 12 21,.08 12 14 34,.16 12 14 38,.24 7 11 15,.32 7 11 15,.4 -8 15 26,.47 -4 15 28,.54 25 3 30,.62 24 4 29,.7 12 16 40,.76 0 12 42,.78 -1 7 44,.86 -1 7 44,.94 4 22 32,1.08 6 20 30,1.2 10 16 30,1.28 16 14 40,1.34 9 2 32,1.5 9 2 32,1.58 2 20 38,1.72 -2 26 42,1.94 -2 27 42,2.2 2 27 45,2.5 2 24 36,2.8 9 12 22"
                    + "|l 0 11 -10 23,.24 10 -14 24,.4 12 -12 28,.54 -6 -15 26,.7 8 -14 26,.86 8 -14 24,1.02 12 -12 32,1.2 12 -12 26,1.34 12 -6 30,1.5 12 -5 30,1.58 2 -20 38,1.72 -2 -26 42,1.94 -2 -27 42,2.2 2 -27 45,2.5 2 -24 36,2.8 11 -10 23|u .96 0,1.02 9,1.1 0,1.5 0,1.72 13,1.94 17,2.18 23,2.3 0|p .96 0,1.03 -24,1.14 0"
                    + "|c 0 2,.24 8,.32 7,.44 7,.54 6,.66 3,.78 3,.86 5,.98 4,1.14 7,1.28 2,1.34 9,1.48 11,1.58 2,1.72 -1,2.18 -1,2.3 13,2.5 9,2.8 2|n 0 4,.24 20,.34 12,.44 18,.54 32,.66 2,.78 -6,.86 -10,.98 6,1.14 16,1.28 -10,1.34 24,1.48 32,1.58 -14,1.72 -30,1.94 -33,2.18 -40,2.3 34,2.5 24,2.8 4|w 0 0,.46 32,.54 -30,.7 0,1.08 -16,1.3 0"
                    + "|R 0 -7 7 0,.4 -10 8 0,.47 10 6 3,.54 -14 8 0,.7 -8 8 0,.94 -8 8 0,1 10 2 16,1.06 27 1 23,1.14 12 5 8,1.22 -8 8 0,1.52 -8 9 0,1.72 -6 6 2,2.18 -8 6 4,2.3 -9 12 0,2.8 -7 7 0|L 0 7 -7 0,.4 9 -8 0,.47 -11 -6 3,.54 15 -7 0,.7 8 -8 0,1.06 -4 -6 0,1.2 9 -8 0,1.52 8 -9 0,1.72 2 -6 5,2.18 0 -6 8,2.3 10 -11 0,2.8 7 -7 0");
                var a1 = Mate(h, -58f, -50f, 0.5f); var a2 = Mate(h, -62f, 50f, 0.4f); for (int i = 0; i < 3; i++) { Heal(a1, dose[i] + 0.34f, 0.1f); Heal(a2, dose[i] + 0.34f, 0.12f); } h.MateAim = (k, t) => k == 0 ? 0.35f : -0.3f;
                Foe(h, 0f, 0f, "0 104 -78 0,.5 66 -52 0"); Foe(h, 0f, 0f, "0 96 92 0,1 66 64 0"); Foe(h, 0f, 0f, "0 170 -10 0,1.9 92 -4 0"); Foe(h, 0f, 0f, "0 160 44 0,1.9 84 40 0"); Foe(h, 0f, 0f, "0 20 -124 0,1.9 12 -72 0"); m.Knock(m.Foes[0], 0.54f, V(36f, -28f), 46f, 0.5f, 0.9f); m.Knock(m.Foes[1], 1.06f, V(8f, 32f), 50f, 0.5f, 0.9f);
                for (int i = 2; i < 5; i++) { Vector3 o = m.Foes[i].At(1.9f).normalized; m.Knock(m.Foes[i], 1.97f, o * 14f, 18f, 0.2f, 0f); m.Knock(m.Foes[i], 2.24f, o * 56f, 56f, 0.55f, 0.8f); } m.Knock(m.Foes[0], 2.25f, V(24f, -16f), 40f); m.Knock(m.Foes[1], 2.25f, V(14f, 20f), 40f);
                Beat(h, dose[0], 0.05f, 3f); Beat(h, 0.54f, 0.08f, 6f); Beat(h, dose[1], 0.05f, 4f); Beat(h, 1.06f, 0.08f, 6f); Beat(h, dose[2], 0.14f, 8f); Beat(h, pulse[0], 0.02f, 5f); Beat(h, pulse[1], 0.03f, 8f); Beat(h, pulse[2], 0.1f, 14f); h.Fire(1, 2, 0.7f, 1.6f, 0.2f); h.Fire(1, 2, 1.75f, 3.05f, 0.12f); h.Fire(2, 3, 0.8f, 1.6f, 0.12f); h.Fire(2, 3, 1.76f, 3.05f, 0.07f);
                Func<float, float> heat = t => (S(t, dose[0], dose[0] + 0.1f) + S(t, dose[1], dose[1] + 0.1f) + S(t, dose[2], dose[2] + 0.1f)) / 3f; h.Red = (k, t) => heat(k == 0 ? t : t - 0.34f);
                h.Held = (app, v, r, l) => { float t = ArenaApp.LkT; for (int i = 0; i < 3; i++) if (On(t, dose[i] - 0.18f, dose[i] + 0.12f)) app.HqShot(r, i == 0 ? V(-0.1f, -0.1f, -1f) : i == 1 ? V(-0.15f, -1f, 0.1f) : V(-1f, -0.1f, 0f), 1f - S(t, dose[i], dose[i] + 0.06f)); };
                h.Solids = app => { float t = ArenaApp.LkT; if (On(t, 0.38f, 0.68f) || On(t, 0.92f, 1.32f)) app.HqGhosts(0, 4, 0.04f, 0.5f); }; m.Say = t => t < 0.72f ? "Dose one: thigh" : t < 1.3f ? "Dose two: neck" : t < 1.7f ? "Dose three: heart" : "Boom, boom, BOOM";
                m.Fx = (app, glow) =>
                {
                    float t = ArenaApp.LkT, hot = heat(t); Vector3 me = m.Base(t), chest = me + V(3f, 0f, 36f + h.Me.At(12, t, 0f)); app.HqRush(me, hot, 0, glow, false); app.HqRush(A[0].At(t), heat(t - 0.34f), 1, glow); app.HqRush(A[1].At(t), heat(t - 0.34f), 2, glow);
                    for (int i = 0; i < 3; i++) { Vector3 at = m.Base(dose[i]); app.HqFlash(at + V(6f, 0f, i == 0 ? 16f : i == 1 ? 46f : 34f), ArenaApp.Age(dose[i]), 16f + 8f * i, V(1f, 0f), ArenaApp.HqRed, glow); app.HqSlam(at, 46f + 12f * i, ArenaApp.Age(dose[i]), ArenaApp.HqRed, 50 + i, glow, false); for (int k = 0; k < 2; k++) { int K = k; app.HqOrb(at + V(0f, 0f, 34f), q => A[K].At(q), dose[i] + 0.03f, dose[i] + 0.36f, 60 + i * 2 + k, glow, ArenaApp.HqRed); } }
                    app.HqFlash(V(62f, -48f, 24f), ArenaApp.Age(0.54f), 30f, V(0.8f, -0.6f), ArenaApp.HqRed, glow); app.HqFlash(V(66f, 58f, 24f), ArenaApp.Age(1.06f), 30f, V(0.2f, 1f), ArenaApp.HqRed, glow);
                    float on = S(t, dose[2] + 0.1f, 1.72f) * (1f - S(t, 2.3f, 2.5f)); if (on > 0f) { float bt = 0f; foreach (float p in pulse) { float a = ArenaApp.Age(p); if (a >= 0f) bt = Mathf.Max(bt, 1f - a * 6f); } app.HqBeatHeart(chest, 8f * on * (1f + 0.9f * Mathf.Max(0f, bt)), on, glow); }
                    for (int i = 0; i < 3; i++) { float a = ArenaApp.Age(pulse[i]); app.HqSlam(me, size[i], a, ArenaApp.HqRed, 70 + i, glow, i == 2); if (!glow) app.HqSlam(me, size[i] * 0.7f, a - 0.05f, ArenaApp.HqHot, 75 + i, false, false); if (i == 2 && !glow) app.HqSparks(me + V(0f, 0f, 30f), a, 0.6f, 26, 200f, 90f, ArenaApp.HqRed, 9); }
                    if (!glow && t > dose[2]) app.HqSmoke(me + V(-4f, 0f, 48f), ArenaApp.Age(dose[2]), 21);
                };
                return h;
            }
            return null;
        }
        /// Through (t, v) pairs in straight lines.
        static float KtL(float t, params float[] k) { for (int i = 0; i + 3 < k.Length; i += 2) if (t < k[i + 2]) return Mathf.Lerp(k[i + 1], k[i + 3], Mathf.Clamp01((t - k[i]) / (k[i + 2] - k[i]))); return k[k.Length - 1]; }
    }

    public partial class ArenaApp
    {
        /// The person-sized syringe in both hands: `fill` of it red.
        internal void HqNeedle(float[] v, Vector3 r, float fill, float s)
        {
            Vector3 w = KtWay(v[KtBlade], v[KtBlade + 1]), side = Vector3.Cross(Vector3.forward, w); if (side.sqrMagnitude < 0.05f) side = Vector3.up; side = side.normalized; Vector3 up = Vector3.Cross(w, side), a = r + w * 1.5f, b = a + w * 27f; float pull = 18f * fill;
            MsLimb(r - w * (2f + pull), a + w * 2f, 1.1f, 1.1f, HqSteel, 8); MsLimb(r - w * (3.4f + pull), r - w * (1.8f + pull), 3.8f, 3.8f, HqWhite, 12); MsLimb(a, a + w * 1.8f, 7.2f, 7.2f, HqWhite, 14); MsBox(a + w * 0.9f, w, side, up, new Vector3(1f, 11f, 2f), 0.6f, HqWhite);
            MsLimb(a + w * 1.8f, b, 4.4f, 4.4f, new Rgba(0.2f, 0.26f, 0.3f), 12); if (fill > 0.02f) MsLimb(b - w * (25f * fill), b, 5.4f, 5.4f, HqRed, 12); for (int i = 0; i < 4; i++) { float g = i * MathX.Pi / 2f + 0.78f; Vector3 o = (side * Mathf.Cos(g) + up * Mathf.Sin(g)) * 6.1f; MsLimb(a + w * 1.5f + o, b + o, 0.6f, 0.6f, HqWhite, 5); } for (int i = 1; i < 5; i++) MsHoop2(a + w * (i * 5.4f), w, 6.1f, 0.6f, HqWhite, 14);
            MsLimb(b, b + w * 2f, 7f, 6f, HqWhite, 14); MsLimb(b + w * 2f, b + w * 6f, 4.2f, 2f, HqCross, 10); MsLimb(b + w * 6f, b + w * 27f, 1.3f, 0.2f, HqSteel, 7); HqPlus(a + w * 4f + up * 6.5f, up, w, 2.4f, HqCross);
        }
        /// An auto-injector in a fist, its needle out of the thumb's far end.
        internal void HqShot(Vector3 r, Vector3 w, float full) { w = w.normalized; MsLimb(r - w * 7f, r + w * 4f, 2f, 2f, HqWhite, 10); MsLimb(r - w * 6.4f, r - w * (6.4f - 6f * full), 2.25f, 2.25f, HqNow.Hue, 10); MsLimb(r + w * 4f, r + w * 6f, 2f, 1f, HqCross, 9); MsLimb(r + w * 6f, r + w * 12f, 0.6f, 0.2f, HqSteel, 6); MsLimb(r - w * 9.5f, r - w * 7f, 1.3f, 1.3f, HqYellow, 8); }
        public void HqStreak(Vector3 a, Vector3 b, float w, Rgba col, float k) { if (k <= 0.02f) return; Vector3 A = LkAt(a), B = LkAt(b); EfBegin(Hq2(A), a.z); EfStick(A, B, 0.4f, w, col.WithAlpha(0f), col.WithAlpha(k)); EfEnd(); }
        /// A jet of something from way(0) to way(1): `go` how far it has come, `cut` how much of its tail is gone.
        public void HqJet(Func<float, Vector3> way, float cut, float go, float w, Rgba col, Rgba hot, bool glow)
        {
            if (cut >= go) return; Vector3 p = LkAt(way(cut)); EfAir(28f); const int n = 20; for (int i = 1; i <= n; i++) { float u = Mathf.Lerp(cut, go, i / (float)n); Vector3 q = LkAt(way(u)); float r = w * (0.55f + 0.5f * u) * (0.85f + 0.3f * Mathf.Sin(u * 22f - LkReal * 46f)); if (glow) { if (i % 2 == 0) EfPuff(Hq2(q), q.z, r * 2f, col.WithAlpha(0.4f)); } else { EfStick(p, q, r, r, col.WithAlpha(0.85f), col.WithAlpha(0.85f)); EfStick(p, q, r * 0.45f, r * 0.45f, hot, hot); } p = q; } EfEnd();
        }
        /// Two palms meeting: a white star, rings standing across them, sparks.
        public void HqClap(Vector3 c, Vector3 way, float a, float k, bool glow, Rgba? tint = null)
        {
            if (a < 0f || a > 0.55f) return; Rgba c1 = tint ?? HqRed, c2 = tint.HasValue ? HqMint : HqHot; float u = a / 0.55f, f = 1f - u; HqFlash(c, a, 44f * k, way, c1, glow); V2 at = Hq2(LkAt(c)); EfBegin(at, c.z); if (glow) { EfPuff(at, c.z, 62f * k * (1f - u), c2.WithAlpha(0.7f * f)); EfEnd(); return; }
            for (int i = 0; i < 3; i++) { float v = Mathf.Clamp01((a - i * 0.05f) / 0.4f); if (v > 0f && v < 1f) HqHoop(LkAt(c), way, (16f + 84f * KnUp(v)) * k * (1f - 0.18f * i), 8f * (1f - v) + 0.6f, (i == 0 ? Rgba.White : i == 1 ? c1 : c2).WithAlpha(1f - v), 40); } EfEnd(); HqSparks(c, a, 0.5f, 26, 190f, 120f, HqYellow, 77);
        }
        internal void HqSmokeTrail(Func<float, Vector3> way, float t) { for (int i = 0; i < 7; i++) { float q = Mathf.Floor(t / 0.045f) * 0.045f - i * 0.045f, a = t - q; if (a > 0.32f) continue; Vector3 p = LkAt(way(q)); EfBegin(Hq2(p), 5f); EfPuff(Hq2(p) + new V2(0f, 6f * EfNoise((int)(q * 100f))), 4f + 14f * a, 5f + 22f * a, HqDust.WithAlpha(0.34f * (1f - a / 0.32f))); EfEnd(); } }
        /// The heart alight in their chest: seen through them.
        internal void HqBeatHeart(Vector3 c, float s, float k, bool glow)
        {
            Vector3 p = LkAt(c); EfBegin(Hq2(p) + new V2(0f, 14f), p.z); if (glow) { EfPuff(Hq2(p), p.z, s * 3.4f, HqRed.WithAlpha(0.65f * k)); EfEnd(); return; }
            for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + LkReal * 1.3f, l = s * (2.1f + 0.7f * HealMocks.Rnd(i * 3 + (int)(LkReal * 12f))); Vector3 d = RoFace(g); EfStick(p + d * s * 1.1f, p + d * l, 2.6f, 0.3f, HqHot.WithAlpha(0.8f * k), HqRed.WithAlpha(0f)); } Vector3 front = p + new Vector3(0f, 12f, 8f); HqHeart(front, s * 1.25f, HqRed.WithAlpha(k)); HqHeart(front + new Vector3(0f, 1f, 0.8f), s * 0.7f, HqHot.Mix(Rgba.White, 0.5f).WithAlpha(k)); EfEnd();
        }
    }
}
