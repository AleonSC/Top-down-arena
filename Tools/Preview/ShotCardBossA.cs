using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The boss cards reworked, the first four (ShotCardMock.cs; Docs/CardAbilityRework.md): the Warden's Stun Gun `taser cuffs`, the Hive Queen's Royal Dive `sting swarm`, the Reapers' Scythe Throw `moon pair`, the Colossus's Meteor Call `fists haul`.
namespace Arena
{
    public static partial class HealMocks
    {
        static HealMock CardBossA(string id)
        {
            switch (id) { case "taser": return Taser(); case "cuffs": return Cuffs(); case "sting": return Sting(); case "swarm": return Swarm(); case "moon": return Moon(); case "pair": return Pair(); case "fists": return Fists(); case "haul": return Haul(); }
            return null;
        }
        static Vector3 Lob(Vector3 a, Vector3 b, float u, float high) => Vector3.Lerp(a, b, u) + V(0f, 0f, high * 4f * u * (1f - u));

        // --- Stun Gun ---------------------------------------------------------------------------------------------------------------

        static readonly string Shooter = "h 15 8 31;b 0 0;g 0;l 2 -17 34;n 6;c 5;w 16;s 0;u 0;p 0;y 0;R -11 9 0;L 10 -8 0";
        static float Kick(float t, IEnumerable<float> at) { float k = 0f; foreach (float a in at) if (t >= a) k = Mathf.Max(k, Mathf.Exp(-(t - a) * 20f)); return k; }

        static HealMock Taser()
        {
            var h = Stage(2.75f, 3.1f, 84f, -8f); var m = h.M; const float Go = 0.26f, Gap = 0.1f, Live = 1.06f, Dead = 2.06f; h.Hue = ArenaApp.CzVolt; h.Gun = t => false;
            Foes(h, 128f, -58f, 160f, -24f, 132f, 6f, 168f, 30f, 126f, 62f, 196f, 4f); int[] order = { 0, 1, 2, 5, 3, 4 }; Func<int, float> shot = i => Go + Gap * i; var all = Enumerable.Range(0, 6).Select(shot).ToArray(); Func<int, Vector3> at = i => m.Foes[order[i]].Stand + V(-6f, 0f, 22f);
            var way = new float[6]; for (int i = 0; i < 6; i++) way[i] = Mathf.Atan2(at(i).y, at(i).x); h.Aim = t => { float a = way[0] * S(t, 0.08f, Go - 0.04f); for (int i = 1; i < 6; i++) a = Mathf.Lerp(a, way[i], S(t, shot(i) - 0.07f, shot(i) - 0.01f)); return a * (1f - S(t, 0.84f, 1f)); };
            h.Me = P("0 " + Shooter, "0.8 " + Shooter, "0.96 h 4 9 30;n -8;c 2;w 8", Live + " h 2 8 36;l 4 -8 35;n -18;c 8;w 4;R -14 10 0;L 12 -9 0", (Dead - 0.1f).ToString("0.00") + " h 0 8 37;l 2 -8 36;n -21;c 9;w 4", "2.2 h 15 8 30;l 4 -16 30;n 4;c 4;w 14", "2.5 " + Shooter);
            foreach (float s in all) Beat(h, s, 0f, 2.6f); Beat(h, Live, 0.09f, 9f); Beat(h, Live + 0.34f, 0f, 5f); Beat(h, Live + 0.64f, 0f, 5f); foreach (var f in m.Foes) { f.Stuns.Add(new Vector2(Live, 2.9f)); for (float q = Live; q < Dead; q += 0.15f) f.Struck.Add(q); }
            m.Say = Say(0f, "", Go, "Six barbs, six wires", Live, "Throw the switch", Dead, "");
            Func<float, Vector3> tip = t => ArenaApp.HqHand(1, t, 3f) + V(Mathf.Cos(h.Aim(t)), Mathf.Sin(h.Aim(t))) * 27f + V(0f, 0f, 3f);
            h.Solids = app => { float t = ArenaApp.LkT, k = Kick(t, all); app.CzTaser(96, ArenaApp.HqHand(1, t, 3f) - V(5f * k, 0f), h.Aim(t), -0.5f * k, S(t, Live - 0.05f, Live) * (1f - S(t, Dead, Dead + 0.2f))); };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, live = S(t, Live - 0.02f, Live + 0.04f) * (1f - S(t, Dead - 0.1f, Dead)); Vector3 o = tip(t);
                for (int i = 0; i < 6; i++)
                {
                    float a = t - shot(i); if (a < 0f) continue; Vector3 b = at(i), from = tip(shot(i)); float u = Mathf.Clamp01(a / 0.13f), fall = L(t, Dead, Dead + 0.3f); Vector3 e = Vector3.Lerp(from, b, u); if (a < 0.07f) app.CzMuzzle(from, way[i], 0.9f * (1f - a / 0.07f), i * 7, ArenaApp.CzVolt, glow);
                    float tight = S(t, Live - 0.22f, Live); if (fall < 1f) app.CzWire(o, e - V(0f, 0f, 18f * fall), 16f * (u < 1f ? 0.3f : 1f - 0.8f * tight) + 22f * fall, live, 20 + i * 9, 1f - fall, glow); app.HqFlash(b, a - 0.13f, 13f, V(1f, 0f), ArenaApp.CzVolt, glow);
                    if (live > 0f) { if (!glow) { app.HqCrackle(b, 15f, live * 0.8f, ArenaApp.CzVolt, 40 + i, false); if (((int)(ArenaApp.LkReal * 9f) + i) % 2 == 0) app.HqZap(b, m.Foes[order[i]].Stand + Polar(MathX.Tau * Rnd(i * 3 + (int)(ArenaApp.LkReal * 18f)), 34f, 1f), 2.4f, live, ArenaApp.CzVolt, 60 + i, false); } app.HqGlow(b, 15f, ArenaApp.CzVolt, 0.3f * live * (0.75f + 0.25f * Mathf.Sin(ArenaApp.LkReal * 50f + i)), glow); }
                    app.HqFlash(b, ArenaApp.Age(Live) - 0.02f * i, 14f, V(1f, 0f), ArenaApp.CzVolt, glow); if (!glow) { app.HqSparks(b, ArenaApp.Age(Live), 0.5f, 9, 110f, 130f, ArenaApp.CzVolt, i * 5); app.HqSparks(b, ArenaApp.Age(Live + 0.34f), 0.45f, 8, 100f, 120f, ArenaApp.HqYellow, i * 7); app.HqSparks(b, ArenaApp.Age(Live + 0.64f), 0.45f, 8, 100f, 120f, ArenaApp.CzVolt, i * 11); app.HqSmoke(m.Foes[order[i]].Stand + V(0f, 0f, 30f), ArenaApp.Age(Dead), i); }
                }
                if (live > 0f) { app.HqGlow(o, 15f, ArenaApp.CzVolt, 0.8f * live, glow); if (!glow) app.HqCrackle(o, 9f, live, ArenaApp.CzVolt, 3, false); }
            };
            return h;
        }

        static HealMock Cuffs()
        {
            var h = Stage(2.7f, 3.1f, 84f, -8f); var m = h.M; const float Go = 0.28f, Gap = 0.13f, Fly = 0.26f, Snap = 1.3f; h.Hue = ArenaApp.CzVolt; h.Gun = t => false;
            Foes(h, 118f, -58f, 158f, -28f, 124f, 4f, 172f, 26f, 128f, 60f, 200f, -8f); int[] order = { 0, 1, 2, 5, 3, 4 }; Func<int, float> shot = i => Go + Gap * i; var all = Enumerable.Range(0, 6).Select(shot).ToArray(); Func<int, Vector3> foot = i => m.Foes[order[i]].Stand; var way = new float[6]; for (int i = 0; i < 6; i++) way[i] = Mathf.Atan2(foot(i).y, foot(i).x);
            h.Aim = t => { float a = way[0] * S(t, 0.08f, Go - 0.04f); for (int i = 1; i < 6; i++) a = Mathf.Lerp(a, way[i], S(t, shot(i) - 0.09f, shot(i) - 0.01f)); return a * (1f - S(t, 1.1f, 1.25f)); };
            h.Me = P("0 " + Shooter, "0.98 " + Shooter, "1.12 h 11 8 32;l 7 -14 42;n -8;c 1;w -6", Snap + " h 11 8 30;l 17 -4 14;n 20;c 9;w -14", "1.7 l 16 -4 15;n 16;c 8", "2.0 " + Shooter); foreach (float s in all) Beat(h, s, 0f, 2.2f); Beat(h, Snap, 0.09f, 10f);
            for (int i = 0; i < 6; i++) { var f = m.Foes[order[i]]; f.Stuns.Add(new Vector2(shot(i) + Fly, 2.9f)); f.Struck.Add(shot(i) + Fly); f.Struck.Add(Snap); } m.Say = Say(0f, "", Go, "Cuffs, not bullets", Snap, "Down", 2f, "");
            h.Solids = app =>
            {
                float t = ArenaApp.LkT, k = Kick(t, all); app.CzTaser(96, ArenaApp.HqHand(1, t, 3f) - V(5f * k, 0f), h.Aim(t), -0.5f * k, 0.4f * k);
                for (int i = 0; i < 6; i++) { float a = t - shot(i); if (a < 0f) continue; Vector3 from = ArenaApp.HqHand(1, shot(i), 3f) + Polar(way[i], 27f, 3f), to = foot(i) + V(0f, 0f, 21f); float u = Mathf.Clamp01(a / Fly), shut = Spring(t, shot(i) + Fly, 15f); app.CzCuff(100 + i * 2, Lob(from, to, u, 10f), u < 1f ? t * 26f : 0f, u < 1f ? 9f + 11f * u : Mathf.Lerp(20f, 11.5f, shut), u < 1f ? 0.5f * Mathf.Sin(t * 22f) : 0f, u < 1f ? 0f : Mathf.Min(1f, shut), S(t, Snap - 0.08f, Snap)); }
            };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, s = ArenaApp.Age(Snap);
                for (int i = 0; i < 6; i++)
                {
                    float a = t - shot(i), g = a - Fly; if (a < 0f) continue; Vector3 from = ArenaApp.HqHand(1, shot(i), 3f) + Polar(way[i], 27f, 3f), c = foot(i) + V(0f, 0f, 21f); if (a < 0.07f) app.CzMuzzle(from, way[i], 0.9f * (1f - a / 0.07f), i * 7, ArenaApp.CzVolt, glow);
                    if (g < 0f) { float u = a / Fly; app.HqGlow(Lob(from, c, u, 10f), 13f, ArenaApp.CzVolt, 0.5f, glow); if (!glow) app.HqStreak(Lob(from, c, Mathf.Max(0f, u - 0.35f), 10f), Lob(from, c, u, 10f), 12f, ArenaApp.CzVolt, 0.55f); continue; }
                    app.HqFlash(c, g, 22f, V(0f, 0.3f, 1f), ArenaApp.CzVolt, glow); if (!glow) app.HqSparks(c, g, 0.4f, 10, 110f, 90f, ArenaApp.CzVolt, i * 3); float on = 0.35f + 0.65f * Mathf.Exp(-4f * g) + (s > 0f ? Mathf.Exp(-3f * s) : 0f); app.HqGlow(c, 12f, ArenaApp.CzVolt, 0.35f * Mathf.Min(1f, on), glow);
                    if (!glow && Rnd(i * 5 + (int)(ArenaApp.LkReal * 15f)) < on) app.HqCrackle(c, 14f, Mathf.Min(1f, on), ArenaApp.CzVolt, 30 + i, false); app.HqSlam(foot(i), 40f, s - 0.015f * i, ArenaApp.CzVolt, 60 + i, glow); if (s > 0f && s < 0.2f) app.HqZap(c + V(0f, 0f, 90f), foot(i), (glow ? 2f : 6f) * (1f - s / 0.2f), (1f - s / 0.2f) * (glow ? 0.5f : 1f), ArenaApp.CzVolt, 80 + i, glow);
                }
            };
            return h;
        }

        // --- Royal Dive -------------------------------------------------------------------------------------------------------------

        static void Hive(HealMock h, Vector3 at) { foreach (var p in new[] { V(-44f, -34f), V(-22f, 46f), V(26f, -62f), V(52f, 30f), V(64f, -20f), V(10f, 74f), V(4f, -6f) }) Foe(h, at.x + p.x, at.y + p.y); }

        static HealMock Sting()
        {
            var h = Stage(2.75f, 2.9f, 74f, -26f); var m = h.M; const float Up = 0.3f, Dive = 0.84f, Hit_ = 1.0f, R = 110f; Vector3 at = V(132f, 0f); h.Hue = ArenaApp.CzHoney; h.Hue2 = ArenaApp.HqPale; h.Gun = t => t < 0.05f || t > 1.9f; Hive(h, at);
            m.Base = t => t < Dive ? V(at.x * 0.94f * S(t, Up, Dive - 0.06f), 0f) : Vector3.Lerp(V(at.x * 0.94f, 0f), at, S(t, Dive, Hit_)); Func<float, float> high = t => t < Dive ? 96f * Out(t, Up, 0.72f) : 96f * (1f - In(t, Dive, Hit_)) + 26f * (1f - S(t, 1.34f, 1.5f)) * S(t, Dive, Hit_);
            Func<float, string> u_ = t => (high(t) / 0.6933f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); var k = new List<string> { "0 " + Armed, ".08 g 0;h 9 12 21;l 11 -10 23;w 0", ".24 h -8 16 20;l -8 -16 20;n 26;c 15;u 0", Up + " h -4 22 30;l -4 -22 30;n 8;c 2;u 0;R -9 6 0;L 8 -7 0" };
            for (float t = 0.36f; t < 0.83f; t += 0.06f) k.Add(t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " u " + u_(t) + (t < 0.4f ? ";h -2 22 40;l -2 -22 40;n 4;c 0;R -8 6 -4;L -3 -6 -2" : t > 0.75f ? ";h 4 9 56;l 4 -9 56;n -14;c 6;R -2 4 8;L 1 -4 8" : "")); k.Add(Dive + " u " + u_(Dive) + ";h 2 5 58;l 2 -5 58;n 0;c 0;R 0 3 -6;L 0 -3 -6"); k.Add("0.92 u " + u_(0.92f)); k.Add(Hit_ + " u " + u_(Hit_) + ";h 2 14 44;l 2 -14 44;n 10;c 10"); k.Add("1.3 u " + u_(1.3f) + ";n 8;c 8;R -5 7 0;L 5 -7 0;h 6 18 28;l 6 -18 28"); k.Add("1.5 u 0;c 11;n 18"); k.Add("1.7 h 9 12 23;l 10 -12 23;n 6;c 4"); k.Add("1.92 " + Armed); h.Me = P(k.ToArray());
            Beat(h, Up, 0f, 3f); Beat(h, Hit_, 0.13f, 14f); m.Throw(Hit_ + 0.01f, at, R, 84f, 54f, 0.56f, 0.8f); m.Say = Say(0f, "", 0.14f, "Her wings", Dive, "Her sting", 1.3f, "Honey to wade through", 2.3f, "");
            h.Solids = app => { float t = ArenaApp.LkT; if (On(t, Dive - 0.12f, 1.52f)) { float s = Spring(t, Dive - 0.12f, 12f) * (1f - S(t, 1.36f, 1.5f)); app.CzSting(110, m.Base(t) + V(0f, 0f, high(t) + 4f), Mathf.Max(0.05f, s)); } app.CzCrown(111, at, ArenaApp.Age(Hit_), 58f); };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, a = ArenaApp.Age(Hit_), w = Spring(t, 0.16f, 11f) * (1f - S(t, 1.2f, 1.45f)); Vector3 b = m.Base(t) + V(-4f, 0f, high(t) + 32f); if (w > 0.03f) app.CzWings(b, Mathf.Min(1.1f, w), On(t, Dive - 0.05f, Hit_ + 0.05f) ? 1f : 0f, t, ArenaApp.CzHoney, glow);
                app.HqPuff(V(0f, 0f), ArenaApp.Age(Up), 44f, 3, glow); app.CzWave(V(0f, 0f), ArenaApp.Age(Up), 60f, 0.34f, 14f, ArenaApp.CzHoney, 0.8f, glow); if (On(t, Dive, Hit_ + 0.02f) && !glow) for (int i = -2; i <= 2; i++) app.HqStreak(V(at.x + i * 7f - 6f, 0f, 150f - 10f * Mathf.Abs(i)), V(at.x + i * 4f, 0f, high(t) + 20f), 9f - 2f * Mathf.Abs(i), ArenaApp.CzHoney, 0.8f); if (t < Hit_ && t > Up) app.CzRingMark(at, R, L(t, Up, Hit_), ArenaApp.CzHoney, glow);
                app.HqSlam(at, R, a, ArenaApp.CzHoney, 41, glow); app.HqFlash(at + V(0f, 0f, 14f), a, 50f, V(0f, 0.4f, 0.9f), ArenaApp.HqPale, glow); app.CzPool(at, 92f * Out(t, Hit_ + 0.05f, 1.5f), S(t, Hit_, 1.2f), t, glow); if (!glow) app.CzDrops(at, a, 26, 120f, 9);
            };
            return h;
        }

        static HealMock Swarm()
        {
            var h = Stage(2.85f, 2.9f, 74f, -26f); var m = h.M; const float Up = 0.5f, Dive = 0.98f, Hit_ = 1.16f, R = 110f; Vector3 at = V(132f, 0f); h.Hue = ArenaApp.CzHoney; h.Hue2 = ArenaApp.HqPale; h.Gun = t => t < 0.05f || t > 2.0f; Hive(h, at);
            m.Base = t => t < Dive ? V(at.x * 0.72f * S(t, Up, Dive), 0f) : Vector3.Lerp(V(at.x * 0.72f, 0f), at, In(t, Dive, Hit_)); Func<float, float> high = t => t < Dive ? 84f * S(t, Up - 0.06f, Dive - 0.06f) : 84f * (1f - In(t, Dive, Hit_)); var inv = System.Globalization.CultureInfo.InvariantCulture;
            var k = new List<string> { "0 " + Armed, ".1 g 0;h 9 10 42;l 7 -9 30;w 0;n -4;c 2;u 0", ".3 h 4 16 62;l 4 -16 62;n -8;c 0", Up.ToString(inv) + " h 2 14 64;l 2 -14 64;n 0;c 0;u 1;R -6 5 0;L 5 -5 0" }; for (float t = 0.56f; t < 0.97f; t += 0.06f) k.Add(t.ToString("0.00", inv) + " u " + (high(t) / 0.6933f).ToString("0.0", inv) + (t < 0.6f ? ";R -7 4 -7;L 0 -4 -6" : t < 0.84f ? ";R 2 4 -7;L -7 -4 -6" : "")); k.Add(Dive.ToString(inv) + " u " + (high(Dive) / 0.6933f).ToString("0.0", inv) + ";p 0;h 4 10 58;l 4 -10 58"); k.Add("1.05 p 70;h 24 5 40;l 24 -5 40;R -12 4 0;L -12 -4 0;u " + (high(1.05f) / 0.6933f).ToString("0.0", inv)); k.Add(Hit_.ToString(inv) + " p 30;u 0;h 20 7 6;l -10 -18 34;n 44;c 15;R -11 10 0;L 9 -10 0"); k.Add("1.24 p 0"); k.Add("1.6 h 20 7 5;l -10 -18 34;n 42;c 15"); k.Add("1.84 h 9 12 23;l 10 -12 23;n 6;c 4"); k.Add("2.04 " + Armed); h.Me = P(k.ToArray());
            Beat(h, Hit_, 0.12f, 13f); m.Throw(Hit_ + 0.01f, at, R, 84f, 54f, 0.56f, 0.8f); m.Say = Say(0f, "", 0.1f, "Call the hive", Up, "They carry you up", Dive, "And throw you", Hit_, "", 1.4f, "Honey to wade through", 2.4f, "");
            h.Solids = app =>
            {
                float t = ArenaApp.LkT; app.CzCrown(111, at, ArenaApp.Age(Hit_), 52f); for (int i = 0; i < 20; i++)
                {
                    float g = i * 2.4f + t * (7f + 2f * Rnd(i)), r = 13f + 17f * Rnd(i * 3); Vector3 round = m.Base(t) + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.8f, high(t) + 42f + 28f * Rnd(i * 5) + 4f * Mathf.Sin(t * 9f + i)), p; float face = g + MathX.Pi * 0.5f, tilt = 0f; float go = g, far = 0f;
                    if (t < Up) { float u = Out(t, 0.1f + 0.012f * i, 0.46f); Vector3 from = V(-130f + 30f * Rnd(i), 260f * (Rnd(i * 7) - 0.5f), 130f + 50f * Rnd(i * 2)); p = Vector3.Lerp(from, round, u); if (u < 0.9f) face = Mathf.Atan2(round.y - from.y, round.x - from.x); if (t < 0.1f + 0.012f * i) continue; }
                    else if (t < Hit_) { float u = S(t, Dive, Hit_); p = Vector3.Lerp(round, m.Base(t) + V(-26f - 30f * Rnd(i), 20f * (Rnd(i * 3) - 0.5f) * 2f, high(t) + 44f + 22f * Rnd(i * 5)), u); if (u > 0.1f) { face = 0f; tilt = 0.9f; } }
                    else { far = ArenaApp.Age(Hit_); float q = 1f - Mathf.Exp(-3.2f * far); go = i * MathX.Tau / 20f + 0.3f * Rnd(i); p = at + Polar(go + 0.5f * far, 12f + 150f * q, 16f + 30f * q * Rnd(i * 5) + 120f * Mathf.Max(0f, far - 0.7f) * (0.6f + Rnd(i))); face = go + 0.5f * far; if (far > 1.25f) continue; }
                    app.CzBee(120 + i, p, face, tilt, 0.78f + 0.3f * Rnd(i * 11), t + i * 0.13f);
                }
            };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, a = ArenaApp.Age(Hit_); if (On(t, Dive, Hit_ + 0.02f)) { Vector3 b = m.Base(t) + V(0f, 0f, high(t) + 22f); app.HqGlow(b, 24f, ArenaApp.CzHoney, 0.5f, glow); if (!glow) for (int i = -2; i <= 2; i++) app.HqStreak(b + V(-60f, i * 9f, 52f), b + V(4f, i * 4f, 0f), 10f - 2f * Mathf.Abs(i), ArenaApp.CzHoney, 0.8f); } if (t < Hit_ && t > Up) app.CzRingMark(at, R, L(t, Up, Hit_), ArenaApp.CzHoney, glow); if (On(t, Up, Up + 0.5f)) app.HqPuff(V(0f, 0f), ArenaApp.Age(Up), 34f, 3, glow);
                app.HqSlam(at, R, a, ArenaApp.CzHoney, 41, glow); app.HqFlash(at + V(0f, 0f, 14f), a, 50f, V(0f, 0.4f, 0.9f), ArenaApp.HqPale, glow); app.CzPool(at, 92f * Out(t, Hit_ + 0.05f, Hit_ + 0.5f), S(t, Hit_, Hit_ + 0.2f), t, glow); if (!glow) app.CzDrops(at, a, 26, 120f, 9);
            };
            return h;
        }

        // --- Scythe Throw -----------------------------------------------------------------------------------------------------------

        static HealMock Moon()
        {
            var h = Stage(2.75f, 2.9f, 86f, -10f); var m = h.M; const float Go = 0.72f, Far_ = 1.24f, Back = 1.82f; h.Hue = ArenaApp.CzLilac; h.Gun = t => t > 2.55f; Rgba pale = new Rgba(1f, 0.86f, 0.5f); Foes(h, 92f, -20f, 124f, 24f, 158f, -28f, 176f, 14f, 206f, -8f, 140f, -62f);
            h.Me = P("0 " + Loose + ";h 8 12 30;l 6 -14 24;n 4;c 3;R -8 8 0;L 8 -7 0", ".16 h 2 9 60;l 2 -12 30;n -6;c 2", ".3 h 2 7 62;l -6 -18 30;n -4;c 3;y 0", ".5 y 200;h 2 7 62;c 4", ".62 y 330;h -14 20 44;n -14;c 6;w 30", Go + " y 360;h 23 3 30;l -12 -18 32;n 32;c 12;w -28;R -15 10 0;L 14 -8 0", "1.0 h 22 2 28;n 26;c 10", "1.3 h 16 8 40;n 4;c 4;w -4;l 2 -16 26", "1.74 h 20 10 44;n 6;c 4;y 360", Back + " h 14 14 42;n -10;c 6;w 24", "2.04 y 560;h 4 8 58;n -4;c 2;w 10", "2.26 y 720;h 12 16 12;l -12 -17 34;n 34;c 14;w 0;R -14 9 0;L 13 -8 0", "2.52 h 11 15 13;l -8 -16 32;n 30;c 13", "2.72 " + Armed.Replace("y 0", "y 720"));
            Func<float, float> u_ = t => t < Far_ ? Out(t, Go, Far_) : 1f - In(t, Far_, Back) * 1f; Func<float, Vector3> fly = t => V(18f + 198f * u_(t), (t < Far_ ? -20f : 22f) * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u_(t))), 26f); Func<float, float> spin = t => t * 19f;
            foreach (var f in m.Foes) { float best = 9f; for (int pass = 0; pass < 2; pass++) { float a = pass == 0 ? Go : Far_ + 0.05f, b = pass == 0 ? Far_ : Back; for (float t = a; t < b; t += 0.01f) if ((fly(t) - f.Stand - V(0f, 0f, 26f)).magnitude < 46f) { if (pass == 0) { best = t; f.Struck.Add(t); Beat(h, t, 0.035f, 5f); } else { m.Knock(f, t, V(-20f, f.Stand.y > 0f ? 26f : -26f), 44f, 0.5f, 0.8f); Beat(h, t, 0.03f, 5f); } break; } } }
            Beat(h, Go, 0.03f, 5f); Beat(h, Back, 0.05f, 6f); m.Say = Say(0f, "", 0.1f, "A scythe as wide as the moon", Go, "Out", Far_, "And home", Back, "");
            h.Solids = app => { float t = ArenaApp.LkT; float grow = Spring(t, 0.08f, 10f); if (t < 0.1f || t > 2.5f) return; if (On(t, Go, Back)) app.CzScythe(130, fly(t), spin(t), 1.45f, "gold", 0f); else { Vector3 p = ArenaApp.HqHand(1, t, 3f); float y = t < Go ? 8f * MathX.Tau * Mathf.Pow(L(t, 0.14f, Go), 1.6f) * 0.4f : t < 2.26f ? spin(Back) + 12f * (t - Back) : spin(Back) + 12f * (2.26f - Back); app.CzScythe(130, p, y, Mathf.Min(1.1f, grow) * (t < Go ? 1.45f : Mathf.Lerp(1.45f, 1f, S(t, Back, 2.2f))) * (1f - S(t, 2.36f, 2.5f)), "gold", 0f); } };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; bool out_ = On(t, Go, Back + 0.04f); if (out_) { Vector3 p = fly(Mathf.Min(t, Back)); for (int j = 0; j < 2; j++) { int J = j; app.CzStroke(q => p + Polar(spin(t) - 2.5f * (1f - q) + J * MathX.Pi, 46f - 12f * J, 4f), 17f - 6f * j, pale, glow ? 0.5f : 0.95f, glow); } app.CzShade(p, 52f, pale, glow ? 0f : 0.16f); app.HqGlow(p, 32f, pale, 0.22f, glow); app.CzStroke(q => fly(Mathf.Max(Go, t - 0.24f * (1f - q))) - V(0f, 0f, 14f), 10f, pale, 0.4f, glow); }
                else if (On(t, 0.3f, Go)) { float y = 8f * MathX.Tau * Mathf.Pow(L(t, 0.14f, Go), 1.6f) * 0.4f; Vector3 p = ArenaApp.HqHand(1, t, 3f); app.CzStroke(q => p + Polar(y - 2.2f * (1f - q) * S(t, 0.3f, 0.5f), 48f, 4f), 13f, pale, (glow ? 0.35f : 0.8f) * S(t, 0.3f, 0.5f), glow); } else if (On(t, Back, 2.26f)) { Vector3 p = ArenaApp.HqHand(1, t, 3f); app.CzStroke(q => p + Polar(spin(Back) + 12f * (t - Back) - 2.2f * (1f - q), 40f, 3f), 11f, pale, glow ? 0.3f : 0.7f, glow); }
                foreach (var f in m.Foes) foreach (float s in f.Struck) { app.CzCut(f.At(s) + V(0f, 0f, 22f), ArenaApp.Age(s), 74f, 0.5f + f.Stand.y * 0.02f + s, 7f, pale, glow); if (!glow) app.HqSparks(f.At(s) + V(0f, 0f, 22f), ArenaApp.Age(s), 0.45f, 12, 150f, 90f, pale, (int)(s * 90f), t < Far_ ? 0f : MathX.Pi, 1.4f); } app.HqFlash(ArenaApp.HqHand(1, Back, 3f), ArenaApp.Age(Back), 24f, V(1f, 0f), pale, glow); if (!glow) app.HqPuff(V(0f, 0f), ArenaApp.Age(Go), 30f, 2, false);
            };
            return h;
        }

        static HealMock Pair()
        {
            var h = Stage(2.6f, 2.9f, 86f, -10f); var m = h.M; const float Go = 0.5f, Back = 1.78f; h.Gun = t => t > 2.4f; h.Hue = ArenaApp.CzRose; Foes(h, 76f, -44f, 84f, 46f, 118f, 0f, 146f, -48f, 152f, 46f, 196f, 0f, 176f, -18f);
            h.Me = P("0 " + Loose + ";h 8 12 30;l 8 -12 30;n 4;c 3;R -8 8 0;L 8 -7 0", ".18 h 20 -6 32;l 20 6 30;n 20;c 9;w 0", ".34 h 16 -12 36;l 16 12 34;n 26;c 12", Go + " h 4 25 34;l 4 -25 34;n -16;c 5;u 4", ".8 h 6 24 36;l 6 -24 36;n -8;c 4;u 0", "1.5 h 10 20 40;l 10 -20 40;n 4;c 4", Back + " h 3 23 42;l 3 -23 42;n -12;c 3", "1.96 h 18 -5 34;l 18 5 32;n 16;c 9;R -13 9 0;L 12 -9 0", "2.3 h 17 -5 34;l 17 5 32;n 14;c 8", "2.56 " + Armed);
            Func<float, int, Vector3> fly = (t, s) => { float u = L(t, Go, Back), x = Mathf.Sin(MathX.Pi * u), v = Mathf.Sin(MathX.Tau * u); return V(4f + 206f * x, s * (22f * (1f - 2f * Mathf.Min(1f, 4f * u) + Mathf.Min(1f, 4f * u)) + 64f * v * (u < 0.5f ? 1f : 1f)), 26f); }; Func<float, float> spin = t => t * 21f;
            foreach (var f in m.Foes) { var times = new List<float>(); foreach (int s in new[] { -1, 1 }) { float next = 0f; for (float t = Go; t < Back; t += 0.01f) if (t > next && (fly(t, s) - f.Stand - V(0f, 0f, 26f)).magnitude < 34f) { times.Add(t); next = t + 0.3f; } } times.Sort(); for (int i = 0; i < times.Count; i++) { if (i == times.Count - 1) m.Knock(f, times[i], V(18f, f.Stand.y > 4f ? 30f : f.Stand.y < -4f ? -30f : 0f), 46f, 0.5f, 0.8f); else f.Struck.Add(times[i]); Beat(h, times[i], 0.02f, 4f); } }
            float cross = (Go + Back) * 0.5f; Beat(h, cross, 0.06f, 8f); Beat(h, Back, 0.05f, 5f); m.Say = Say(0f, "", 0.12f, "One of dusk, one of dawn", Go, "Two loops that cross", Back, "");
            h.Solids = app => { float t = ArenaApp.LkT, g = Mathf.Min(1.1f, Spring(t, 0.06f, 11f)) * (1f - S(t, 2.2f, 2.34f)); if (t < 0.08f || g < 0.04f) return; for (int s = -1; s <= 1; s += 2) { bool air = On(t, Go, Back); app.CzScythe(132 + s, air ? fly(t, s) : ArenaApp.HqHand(s, t, 3f), air ? s * spin(t) : (t < Go ? s * 0.9f - s * 2.4f * S(t, 0.34f, Go) : s * (spin(Back) * 0f + 1.2f) - s * 1.4f * S(t, Back, 1.96f)), 1.02f * g, s > 0 ? "dusk" : "dawn", 0f); } };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; if (On(t, Go, Back + 0.02f)) for (int s = -1; s <= 1; s += 2) { int K = s; Rgba c = s > 0 ? ArenaApp.CzRose : ArenaApp.CzBlue; Vector3 p = fly(Mathf.Min(t, Back), s); app.CzStroke(q => fly(Mathf.Clamp(t - 0.34f * (1f - q), Go, Back), K) - V(0f, 0f, 6f), 15f, c, glow ? 0.45f : 0.75f, glow); app.CzStroke(q => p + Polar(K * (spin(t) - 2.6f * (1f - q)), 33f, 4f), 12f, c, glow ? 0.4f : 0.95f, glow); app.HqGlow(p, 24f, c, 0.25f, glow); }
                foreach (var f in m.Foes) foreach (float s in f.Struck) { Rgba c = (int)(s * 50f) % 2 == 0 ? ArenaApp.CzRose : ArenaApp.CzBlue; app.CzCut(f.At(s) + V(0f, 0f, 22f), ArenaApp.Age(s), 66f, s * 9f, 6.5f, c, glow); if (!glow) app.HqSparks(f.At(s) + V(0f, 0f, 22f), ArenaApp.Age(s), 0.4f, 9, 130f, 90f, c, (int)(s * 90f)); }
                Vector3 x = fly(cross, 1) * 0.5f + fly(cross, -1) * 0.5f; float a = ArenaApp.Age(cross); app.HqFlash(x, a, 44f, V(1f, 0f), ArenaApp.CzLilac, glow); app.CzCut(x, a, 150f, 0.8f, 10f, ArenaApp.CzRose, glow); app.CzCut(x, a, 150f, -0.8f, 10f, ArenaApp.CzBlue, glow); if (!glow) app.HqSparks(x, a, 0.6f, 26, 190f, 140f, ArenaApp.CzLilac, 6); for (int s = -1; s <= 1; s += 2) app.HqFlash(ArenaApp.HqHand(s, Back, 3f), ArenaApp.Age(Back), 18f, V(0f, 1f), s > 0 ? ArenaApp.CzRose : ArenaApp.CzBlue, glow);
            };
            return h;
        }

        // --- Meteor Call ------------------------------------------------------------------------------------------------------------

        static HealMock Fists()
        {
            var h = Stage(2.85f, 2.8f, 86f, -28f); var m = h.M; float[] hit = { 0.62f, 1.08f, 1.56f }; Vector3[] at = { V(96f, -58f), V(108f, 52f), V(182f, -6f) }; h.Hue = ArenaApp.CzLava; h.Gun = t => t < 0.05f || t > 2.3f; const float R = 70f;
            h.Me = P("0 " + Armed, ".1 g 0;h 9 12 21;l 11 -10 23;w 0", ".4 h -2 16 64;l 12 -14 26;n -16;c 1;w 26", hit[0] + " h 18 7 3;l -10 -18 32;n 44;c 15;w -24;R -12 11 0;L 9 -12 0", ".76 h 17 7 4;n 40;c 15", ".94 l -2 -16 64;h 12 14 26;n -16;c 1;w -26", hit[1] + " l 18 -7 3;h -10 18 32;n 44;c 15;w 24;R -11 11 0;L 10 -12 0", "1.2 l 17 -7 4;n 40;c 15", "1.4 h -4 11 68;l -4 -11 68;n -24;c -1;w 0;u 10", hit[2] + " h 19 6 2;l 19 -6 2;n 54;c 16;u 0", "1.9 h 18 6 3;l 18 -6 3;n 50;c 16", "2.16 h 9 12 23;l 10 -12 23;n 8;c 4", "2.34 " + Armed);
            foreach (var p in at) { foreach (var o in new[] { V(-16f, -26f), V(20f, 18f), V(-22f, 22f) }) Foe(h, p.x + o.x, p.y + o.y); } for (int i = 0; i < 3; i++) { Beat(h, hit[i], 0.1f, 12f); for (int k = 0; k < 3; k++) { Vector3 o = (m.Foes[i * 3 + k].Stand - at[i]).normalized; m.Knock(m.Foes[i * 3 + k], hit[i], o * 40f, 92f, 0.72f, 0.8f); } }
            m.Say = Say(0f, "", 0.2f, "You punch the floor", hit[0], "The floor punches back", hit[2], "Three fists, three pillars", 2.5f, ""); Func<float, int, float> high = (t, i) => Mathf.Min(1.1f, Spring(t, hit[i] - 0.02f, 15f));
            h.Solids = app => { float t = ArenaApp.LkT; for (int i = 0; i < 3; i++) if (t > hit[i] - 0.02f) { float a = t - hit[i]; app.CzStoneFist(140 + i, at[i], i == 2 ? 1.7f : 1.35f, high(t, i), 0.5f * i - 0.5f, a < 0f ? 1f : Mathf.Exp(-a * 1.3f)); } };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; for (int i = 0; i < 3; i++)
                {
                    float a = t - hit[i]; if (a < 0f && a > -0.4f) { app.CzRingMark(at[i], R, 1f + a / 0.4f, ArenaApp.CzLava, glow); app.HqGlow(at[i] + V(0f, 0f, 6f), 34f * (1f + a / 0.4f), ArenaApp.CzLava, 0.5f, glow); }
                    app.HqSlam(at[i], R * (i == 2 ? 1.35f : 1.1f), a, ArenaApp.CzLava, 50 + i * 7, glow); app.HqFlash(at[i] + V(0f, 0f, 10f), a, 46f, V(0f, 0.3f, 0.9f), ArenaApp.CzLava, glow); if (!glow) { app.HqSparks(at[i] + V(0f, 0f, 6f), a, 0.7f, 22, 170f, 190f, ArenaApp.CzLava, i * 9); app.HqPuff(at[i], a, 64f, i, false); }
                    Vector3 me = i == 0 ? V(13f, 5f) : i == 1 ? V(13f, -5f) : V(14f, 0f); app.HqSlam(me, i == 2 ? 44f : 30f, a, ArenaApp.CzLava, 80 + i, glow); float s0 = L(t, hit[i], hit[i] + 0.12f); if (!glow && a >= 0f && a < 0.3f) app.HqZap(me + V(0f, 0f, 2f), Vector3.Lerp(me, at[i], s0) + V(0f, 0f, 2f), 4f * (1f - a / 0.3f), 1f - a / 0.3f, ArenaApp.CzLava, 90 + i, false);
                }
            };
            return h;
        }

        static HealMock Haul()
        {
            var h = Stage(2.9f, 2.55f, 92f, -52f); var m = h.M; const float Cast = 0.34f, Pull = 0.98f; float[] hit = { 1.42f, 1.6f, 1.8f }; Vector3[] at = { V(100f, -58f), V(120f, 54f), V(186f, -8f) }; h.Hue = ArenaApp.CzLava; h.Gun = t => t < 0.05f || t > 2.4f; const float R = 70f;
            h.Me = P("0 " + Armed, ".1 g 0;h 9 12 21;l 11 -10 23;w 0", ".22 h -6 17 18;l -6 -17 18;n 22;c 11", Cast + " h 10 10 64;l 10 -10 64;n -8;c -1;u 3", ".56 h 13 8 60;l 13 -8 60;n 4;c 3;u 0", ".78 h 15 8 56;l 15 -8 56;n 12;c 10;R -15 9 0;L 15 -8 0", Pull + " h 13 8 52;l 13 -8 52;n 8;c 9", "1.12 h -8 14 18;l 2 -12 12;n 42;c 15;w 18;y 0", "1.4 h -14 16 14;l -4 -14 9;n 48;c 16;w 24", "1.9 h -12 16 15;l -3 -14 10;n 44;c 15;w 22", "2.2 h 9 12 23;l 10 -12 23;n 8;c 4;w 0", "2.42 " + Armed);
            foreach (var p in at) { foreach (var o in new[] { V(-16f, -26f), V(20f, 18f), V(-22f, 22f) }) Foe(h, p.x + o.x, p.y + o.y); } Beat(h, Cast, 0f, 3f); Beat(h, 0.6f, 0.03f, 4f); Beat(h, Pull, 0.03f, 5f); for (int i = 0; i < 3; i++) { Beat(h, hit[i], 0.09f, 12f); for (int k = 0; k < 3; k++) { Vector3 o = (m.Foes[i * 3 + k].Stand - at[i]).normalized; m.Knock(m.Foes[i * 3 + k], hit[i], o * 42f, 52f, 0.55f, 0.8f); } }
            Vector3[] sky = { V(64f, -84f, 250f), V(96f, 20f, 270f), V(190f, -34f, 260f) }; Func<float, int, Vector3> rock = (t, i) => Vector3.Lerp(sky[i], at[i] + V(0f, 0f, 14f), Mathf.Pow(L(t, Pull, hit[i]), 1.7f));
            m.Say = Say(0f, "", 0.2f, "Hook the sky", 0.56f, "Heave", hit[0], "Three meteors, three pillars", 2.4f, "");
            h.Solids = app =>
            {
                float t = ArenaApp.LkT; for (int i = 0; i < 3; i++)
                {
                    if (t < hit[i]) { Vector3 hand = ArenaApp.HqHand(i == 1 ? -1 : 1, t, 3f), to = rock(t, i); if (t > Cast && t < hit[i]) { float u = L(t, Cast, 0.56f), loose = (1f - S(t, 0.56f, 0.66f)) * 16f; app.CzChain(150 + i, hand, Vector3.Lerp(hand, to, u), loose * Mathf.Sin(t * 30f + i), t > Pull ? 1f : 0.5f); } if (t > Pull - 0.05f) app.CzMeteor(160 + i, to, i == 2 ? 1.5f : 1.2f, sky[i] - at[i], t); }
                    else { float a = t - hit[i]; app.CzPillar(160 + i, at[i], i == 2 ? 1.1f : 0.95f, Mathf.Min(1.06f, Spring(t, hit[i] - 0.03f, 14f)), Mathf.Exp(-a * 1.6f)); }
                }
            };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; for (int i = 0; i < 3; i++)
                {
                    float a = t - hit[i]; if (a < 0f && t > 0.6f) app.CzRingMark(at[i], R, L(t, 0.6f, hit[i]), ArenaApp.CzLava, glow); if (a < 0f && t > Pull) { Vector3 p = rock(t, i); app.HqGlow(p, 40f, ArenaApp.CzLava, 0.55f, glow); } if (t > Cast && a < 0f) { Vector3 hand = ArenaApp.HqHand(i == 1 ? -1 : 1, t, 3f); app.HqGlow(hand, 11f, ArenaApp.CzLava, 0.6f, glow); }
                    app.HqSlam(at[i], R * (i == 2 ? 1.35f : 1.1f), a, ArenaApp.CzLava, 50 + i * 7, glow); app.HqFlash(at[i] + V(0f, 0f, 14f), a, 52f, V(0f, 0.3f, 0.9f), ArenaApp.CzLava, glow); if (!glow) { app.HqSparks(at[i] + V(0f, 0f, 8f), a, 0.7f, 24, 180f, 200f, ArenaApp.CzLava, i * 9); app.HqPuff(at[i], a, 64f, i, false); }
                }
                app.HqPuff(V(0f, 0f), ArenaApp.Age(Pull + 0.1f), 40f, 5, glow); if (!glow) app.HqSparks(V(0f, 0f, 30f), ArenaApp.Age(Pull), 0.4f, 12, 110f, 120f, ArenaApp.CzLava, 2);
            };
            return h;
        }
    }

    public partial class ArenaApp
    {
        /// The Warden's stun gun, held at `at`: `up` its kick, `on` how hot its coils are.
        internal void CzTaser(int id, Vector3 at, float aim, float up, float on) => HqThing(id, at, aim, 0.95f, 30f, () =>
        {
            if (!BmAb("Warden")) return; var b = BmBone.Root.Turn(Vector3.zero, up); BmHang("gun", b); Rgba c = CzVolt.Mix(Rgba.White, 0.4f * on); for (int i = 0; i < 3; i++) MsHoop2(b.At(new Vector3(18f + 5f * i, 0.6f, 1.2f)), b.X, 3.9f, 0.9f + 0.4f * on, c, 12);
            for (int s = -1; s <= 1; s += 2) MsSpike(b.At(new Vector3(31f, s * 2.2f, 1f)), b.At(new Vector3(38f, s * 2.8f, 1f)), 1.1f, HqYellow, 6);
        }, 1f, 0f, CzVolt);
        /// A wire with a barb at its end, hanging `sag` low; `live`: the current in it.
        internal void CzWire(Vector3 a, Vector3 b, float sag, float live, int seed, float k, bool glow)
        {
            Func<float, Vector3> way = u => Vector3.Lerp(a, b, u) - new Vector3(0f, 0f, sag * 4f * u * (1f - u)); if (glow) { if (live > 0f) { EfAir(26f); for (int i = 1; i < 8; i++) { Vector3 p = LkAt(way(i / 8f)); EfPuff(Hq2(p), Mathf.Max(2f, p.z), 9f, CzVolt.WithAlpha(0.35f * live)); } EfEnd(); } return; }
            EfAir(24f); Vector3 was = LkAt(a); for (int i = 1; i <= 12; i++) { Vector3 q = LkAt(way(i / 12f)); q.z = Mathf.Max(1f, q.z); EfStick(was, q, 1.5f, 1.5f, CzSteel.Mix(Rgba.White, 0.35f).WithAlpha(k), CzSteel.Mix(Rgba.White, 0.35f).WithAlpha(k)); was = q; } Vector3 e = LkAt(b); RoDisc(e, 2.6f, Rgba.White.WithAlpha(k), HqYellow.WithAlpha(k), HqGold.WithAlpha(k)); EfEnd();
            if (live > 0f) for (int i = 0; i < 4; i++) { HqZap(way(i / 4f), way((i + 1) / 4f), 2.7f, live, CzVolt, seed + i, false, 3.4f); if (i % 2 == 0) { float u = Mathf.Repeat(LkReal * 4f + i * 0.3f + seed, 1f); HqGlow(way(u), 6f, CzVolt, 0.9f * live, false); } }
        }
        /// A hoop of light with a lock on it: `shut` how far it has closed (its chains out to the floor), `down` pulled to it.
        internal void CzCuff(int id, Vector3 at, float turn, float r, float tip, float shut, float down) => HqThing(id, at - new Vector3(0f, 0f, 4f * down), turn, 1f, 30f, () =>
        {
            Vector3 ax = new Vector3(Mathf.Sin(tip), 0f, Mathf.Cos(tip)); msGloss = 0.8f; MsHoop2(Vector3.zero, ax, r, 1.6f, CzSteel, 20); MsHoop2(ax * 1.9f, ax, r * 1.01f, 0.9f, CzVolt.Mix(Rgba.White, 0.4f), 20); for (int i = 0; i < 2; i++) { float s = i == 0 ? 1f : -1f; MsBox(new Vector3(s * r, 0f, 0f), Vector3.right, Vector3.up, ax, new Vector3(2.6f, 3.4f, 3f), 0.7f, i == 0 ? HqYellow : HqIron); }
            if (shut < 0.2f) return; for (int i = 0; i < 3; i++) { float g = i * MathX.Tau / 3f + 0.5f; Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), a = o * r, b = o * (r + 15f * shut) - new Vector3(0f, 0f, at.z * shut - 4f * down); for (int k = 0; k < 5; k++) { Vector3 p = Vector3.Lerp(a, b, k / 5f), q = Vector3.Lerp(a, b, (k + 0.8f) / 5f); MsLimb(p, q, k % 2 == 0 ? 1.5f : 0.9f, k % 2 == 0 ? 1.5f : 0.9f, k % 2 == 0 ? CzSteel : CzVolt, 6); } MsSpike(b + o * 1f + Vector3.forward * 3f, b - Vector3.forward * 1f, 2.6f, HqIron, 6); }
        }, 1f, 0f, CzVolt);
        /// A great banded sting under it, point down.
        internal void CzSting(int id, Vector3 at, float k) => HqThing(id, at, 0f, k, 90f, () => { msGloss = 0.8f; Rgba dark = new Rgba(0.2f, 0.12f, 0.06f); float[] r = { 6f, 11f, 12.5f, 11.5f, 9.5f, 7f, 4.8f }; for (int i = 0; i < 6; i++) MsLimb(new Vector3(0f, 0f, 26f - i * 8f), new Vector3(0f, 0f, 18f - i * 8f), r[i], r[i + 1], i % 2 == 0 ? CzHoney : dark, 16); MsSpike(new Vector3(0f, 0f, -21f), new Vector3(0f, 0f, -50f), 4.7f, HqPale, 12); }, 1f, 0f, HqPale);
        /// Four wings of light beating behind it: `fold` laid back along the dive.
        internal void CzWings(Vector3 px, float k, float fold, float t, Rgba col, bool glow)
        {
            Vector3 c = LkAt(px); EfBegin(Hq2(c), c.z); if (glow) { for (int s = -1; s <= 1; s += 2) EfPuff(Hq2(c) + new V2(s * 28f * k, 0f), c.z + 10f, 24f * k, col.WithAlpha(0.28f * k)); EfEnd(); return; }
            for (int s = -1; s <= 1; s += 2) for (int w = 0; w < 2; w++)
            {
                float beat = (1f - fold) * 0.3f * Mathf.Sin(t * 42f + w * 0.9f), up = Mathf.Lerp(0.62f - 0.75f * w + beat, 1.3f - 0.25f * w, fold), len = (w == 0 ? 62f : 42f) * k; Vector3 d = RoFace(s > 0 ? up : MathX.Pi - up), e = RoFace(s > 0 ? up - MathX.Pi * 0.5f : MathX.Pi * 1.5f - up); Vector3 lead = c, trail = c;
                for (int i = 1; i <= 9; i++) { float u = i / 9f, wide = (w == 0 ? 20f : 15f) * k * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.75f)) + 0.5f; Vector3 a = c + d * (len * u), b = a + e * wide; EfStick((a + b) * 0.5f, (lead + trail) * 0.5f, wide * 0.62f, wide * 0.6f, col.Mix(Rgba.White, 0.45f).WithAlpha(0.34f * k), col.Mix(Rgba.White, 0.3f).WithAlpha(0.34f * k)); EfStick(lead, a, 2.2f * k, 2.2f * k, Rgba.White.WithAlpha(0.95f * k), Rgba.White.WithAlpha(0.95f * k)); EfStick(trail, b, 1.1f, 1.1f, col.WithAlpha(0.9f * k), col.WithAlpha(0.9f * k)); if (i % 2 == 0) EfStick(a, b, 0.9f, 0.9f, col.WithAlpha(0.8f * k), col.WithAlpha(0.8f * k)); lead = a; trail = b; }
            }
            EfEnd();
        }
        /// Where something will land: `u` how near it is.
        internal void CzRingMark(Vector3 px, float r, float u, Rgba col, bool glow) { if (glow) return; V2 c = Hq2(LkAt(px)); u = Mathf.Clamp01(u); EfBegin(c, 2f); EfDown(); Circle(c, r, col.WithAlpha(0.06f + 0.12f * u), 48); Arc(c, r, 2.4f, col.WithAlpha(0.9f * Mathf.Min(1f, u * 4f)), 52); Arc(c, r * (1f - u) + 4f, 1.8f, col.WithAlpha(0.8f), 44); for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(i * MathX.Pi * 0.5f + LkT * 2f); Line(c + d * (r * 0.86f), c + d * (r * 1.1f), 3f, col.WithAlpha(0.9f * Mathf.Min(1f, u * 4f))); } EfUp(); EfEnd(); }
        /// A crown of honey thrown up by something falling in it.
        internal void CzCrown(int id, Vector3 px, float a, float r) { if (a < 0f || a > 0.62f) return; float u = a / 0.62f, up = Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.55f)), q = r * (0.45f + 0.75f * KnUp(u)); HqThing(id, px, 0f, 1f, r * 1.6f, () => { msGloss = 1f; for (int i = 0; i < 18; i++) { float g = i * MathX.Tau / 18f, tall = r * (0.55f + 0.4f * HealMocks.Rnd(i * 3)) * up, w = 5.4f * (1f - 0.55f * u); Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), b = o * q, m = o * (q * 1.08f) + Vector3.forward * tall * 0.6f, e = o * (q * 1.24f) + Vector3.forward * tall; Rgba c = CzHoney.Mix(HqPale, 0.25f * HealMocks.Rnd(i)); MsLimb(b, m, w * 1.5f, w * 0.9f, c, 7); MsLimb(m, e, w * 0.9f, w * 0.5f, c, 7); MsBlob(e, Vector3.right, Vector3.up, Vector3.forward, w, w, w * 1.15f, HqPale.Mix(CzHoney, 0.4f)); } }, 1f, 0f, CzHoney); }
        /// A pool of honey over the floor, its comb showing through.
        internal void CzPool(Vector3 px, float r, float k, float t, bool glow)
        {
            if (k <= 0.02f || r < 4f) return; V2 c = Hq2(LkAt(px)); EfBegin(c, 2f); EfDown(); if (glow) { Circle(c, r * 0.9f, CzHoney.WithAlpha(0.1f * k), 40); EfUp(); EfEnd(); return; } Rgba deep = new Rgba(0.78f, 0.42f, 0.04f);
            Func<float, float, float> rim = (g, q) => q * (1f + 0.055f * Mathf.Sin(g * 5f + 0.8f * t) + 0.04f * Mathf.Sin(g * 9f - 1.1f * t + 1f)); for (int j = 0; j < 3; j++) { float q = r * (1f - 0.07f * j); Rgba col = j == 0 ? deep.WithAlpha(0.85f * k) : j == 1 ? CzHoney.WithAlpha(0.6f * k) : CzHoney.Mix(HqPale, 0.25f).WithAlpha(0.35f * k); for (int i = 0; i < 46; i++) { float g0 = i * MathX.Tau / 46f, g1 = (i + 1) * MathX.Tau / 46f; Tri3(c, c + V2.FromAngle(g0) * rim(g0, q), c + V2.FromAngle(g1) * rim(g1, q), col); } }
            float hx = 15f; for (int iy = -7; iy <= 7; iy++) for (int ix = -7; ix <= 7; ix++) { V2 h = c + new V2((ix + 0.5f * (iy & 1)) * hx * 1.732f, iy * hx * 1.5f); float d = (h - c).Length; if (d > r * 0.84f) continue; float al = 0.5f * k * (1f - d / r); for (int s = 0; s < 3; s++) { V2 p = h + V2.FromAngle(MathX.Pi / 6f + s * MathX.Pi / 3f) * hx, q = h + V2.FromAngle(MathX.Pi / 6f + (s + 1) * MathX.Pi / 3f) * hx; Line(p, q, 1.6f, deep.WithAlpha(al)); } }
            for (int i = 0; i < 9; i++) { float g = i * 2.4f, d = r * (0.25f + 0.6f * HealMocks.Rnd(i * 7)), b = Mathf.Repeat(t * 0.9f + HealMocks.Rnd(i), 1f); V2 p = c + V2.FromAngle(g) * d; Arc(p, 2f + 4f * b, 1.3f, HqPale.WithAlpha(0.9f * k * (1f - b)), 14); } Arc(c + new V2(-r * 0.04f, -r * 0.03f), r * 0.8f, 2.4f, Rgba.White.WithAlpha(0.22f * k), 44); EfUp(); EfEnd();
        }
        /// Drops of honey thrown out, falling back.
        internal void CzDrops(Vector3 px, float a, int n, float reach, int seed) { if (a < 0f || a > 0.8f) return; Vector3 c = LkAt(px); EfAir(30f); for (int i = 0; i < n; i++) { float g = i * 2.4f + EfNoise(seed + i), sp = reach * (0.4f + 0.8f * HealMocks.Rnd(seed + i * 3)), vz = 150f + 120f * HealMocks.Rnd(seed + i * 5), z = 6f + vz * a - 420f * a * a; if (z < 1f) continue; V2 p = Hq2(c) + V2.FromAngle(g) * (16f + sp * a * 1.5f); float w = 2.4f + 2.6f * HealMocks.Rnd(seed + i * 7); Vector3 q = new Vector3(p.X, p.Y, z), v = new Vector3(Mathf.Cos(g) * sp * 1.5f, Mathf.Sin(g) * sp * 1.5f, vz - 840f * a).normalized; EfStick(q - v * w * 2.6f, q, 0.4f, w * 1.5f, CzHoney.WithAlpha(0.9f), CzHoney.WithAlpha(0.95f)); RoDisc(q, w, HqPale, CzHoney, CzHoney); } EfEnd(); }
        /// A bee of the hive's, its wings a blur.
        internal void CzBee(int id, Vector3 at, float face, float tilt, float s, float t) => HqThing(id, at, face, s, 24f, () => { if (!BmAb("Bee")) return; var b = BmBone.Root.Turn(Vector3.zero, tilt + 0.12f * Mathf.Sin(t * 8f), 0f, 0.2f * Mathf.Sin(t * 6f)); BmHang("body", b); for (int q = -1; q <= 1; q += 2) { float f = 0.5f + 0.75f * Mathf.Sin(t * 70f); Vector3 o = new Vector3(0f, q * Mathf.Cos(f), Mathf.Sin(f)); BmHang("wingF", BmBone.Along(b.At(new Vector3(2f, q * 2f, 4.6f)), b.Way(o + new Vector3(0.25f, 0f, 0f)), b.Way(Vector3.forward)), 0.3f, 1.25f); BmHang("wingH", BmBone.Along(b.At(new Vector3(-1f, q * 2f, 4.4f)), b.Way(o - new Vector3(0.3f, 0f, 0f)), b.Way(Vector3.forward)), 0.3f, 1.25f); } }, 1f, 0f, CzHoney);
        /// One of the Reapers' scythes lying flat, turned round its own middle by `turn`.
        internal void CzScythe(int id, Vector3 at, float turn, float s, string part, float tilt) { if (s < 0.04f) return; HqThing(id, at, turn, s, 30f, () => { if (BmAb("Scythes")) { var b = BmBone.Root.Turn(Vector3.zero, tilt); b.O = b.X * 19f; BmHang(part, b); } }, 1f, 0f, part == "gold" ? HqPale : part == "dusk" ? CzRose : CzBlue); }
        /// A fist of stone punched up out of the floor at `at`: `up` how far, `hot` its cracks.
        internal void CzStoneFist(int id, Vector3 at, float s, float up, float turn, float hot) => HqThing(id, at, turn, s, 74f, () => { if (!BmAb("RockGlove")) return; bmHot = CzLava.WithAlpha(0.8f * hot); var b = BmBone.Along(new Vector3(0f, 0f, 31f - 66f * (1f - up)), new Vector3(0.16f, 0f, 1f), new Vector3(1f, 0f, -0.16f)); BmHang("fist", b); bmHot = default(Rgba); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f, r = 24f + 5f * HealMocks.Rnd(i * 3); BmHang("shard", BmBone.Root.Turn(Vector3.zero, g, g * 2f, 0f, new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 1f)), 0f, 0.5f + 0.35f * HealMocks.Rnd(i)); } }, 1f, 0f, CzLava.Mix(HqPale, 0.4f));
        /// The Colossus's meteor, burning back along `back`.
        internal void CzMeteor(int id, Vector3 at, float s, Vector3 back, float t) => HqThing(id, at, 0f, s, 90f, () => { if (!BmAb("Meteor")) return; bmHot = AbMagma.WithAlpha(0.35f + 0.25f * Mathf.Sin(t * 20f)); BmHang("rock", BmBone.Root.Turn(Vector3.zero, t * 3.1f + id, id * 1.7f, t * 1.9f)); bmHot = default(Rgba); BmHang("fire", BmBone.Along(Vector3.zero, back, Vector3.right).Turn(Vector3.zero, 0f, 0f, t * 4f + id), 0f, 1f + 0.05f * Mathf.Sin(t * 31f), 1f + 0.16f * Mathf.Sin(t * 23f + id)); }, 1f, 0f, CzLava.Mix(HqPale, 0.4f));
        /// The pillar it leaves standing: `up` how far out of the floor.
        internal void CzPillar(int id, Vector3 at, float s, float up, float hot) => HqThing(id, at, 0.6f * id, s, 74f, () => { if (!BmAb("CaveIn")) return; var b = BmBone.Root; b.O = new Vector3(0f, 0f, -52f * (1f - up)); BmHang("rubble", BmBone.Root); for (int i = 0; i < 3; i++) BmHang("drum" + i, b); bmHot = CzLava.WithAlpha(0.3f + 0.7f * hot); BmHang("crack", b, 0.5f); bmHot = default(Rgba); }, 1f, 0f, CzLava.Mix(HqPale, 0.3f));
        /// A chain of hot links from `a` to `b`, `bow` how far it swings aside.
        internal void CzChain(int id, Vector3 a, Vector3 b, float bow, float hot)
        {
            Vector3 d = b - a; float len = d.magnitude; if (len < 8f) return; HqThing(id, a, 0f, 1f, Mathf.Max(30f, d.z + 10f), () => { msGloss = 0.8f; int n = Mathf.Min(44, (int)(len / 9f)); Vector3 way = d / len, side = Vector3.Cross(way, Vector3.forward).normalized, up = Vector3.Cross(side, way); for (int i = 0; i < n; i++) { float u = (i + 0.5f) / n; Vector3 c = d * u + side * (bow * Mathf.Sin(u * MathX.Pi)), q = i % 2 == 0 ? side : up; float h = len / n * 0.62f; Rgba col = CzLava.Mix(HqIron, 0.75f - 0.55f * hot + 0.25f * Mathf.Sin(u * 20f - LkReal * 18f)); for (int s = -1; s <= 1; s += 2) MsLimb(c - way * h + q * (s * 1.4f), c + way * h + q * (s * 1.4f), 1.15f, 1.15f, col, 5); } }, 1f, 0f, CzLava);
        }
    }
}
