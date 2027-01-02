using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The boss cards reworked, the other five (ShotCardMock.cs; Docs/CardAbilityRework.md): the Duelist's Salute `encore curtain`, the Lich's Bone Prison `ribcage grip`, the Storm Herald's Rod Cage `javelins strikes`, the Devourer's Swallow `maw belly`, the Eclipse's Totality `blacksun nightcloak`.
namespace Arena
{
    public static partial class HealMocks
    {
        static HealMock CardBossB(string id)
        {
            switch (id) { case "encore": return Encore(); case "curtain": return Curtain(); case "ribcage": return RibCage(); case "grip": return Grip(); case "javelins": return Rods(false); case "strikes": return Rods(true); case "maw": return Maw(); case "belly": return Belly(); case "blacksun": return BlackSun(); case "nightcloak": return NightCloak(); }
            return null;
        }

        // --- Salute -----------------------------------------------------------------------------------------------------------------

        const string Fence0 = "h 12 9 22;b 0 12;g 0;l -6 -14 30;n 2;c 3;w 20;s 0;u 0;p 0;y 0;R 8 4 0;L -9 -4 0", Salute_ = "h 9 3 37;b 0 88;l -8 -10 24;n -4;c 0;w 4;R 3 4 0;L -3 -4 0", Lunge_ = "h 27 3 31;b 0 0;l -18 -10 36;n 30;c 13;w -20;R 20 4 0;L -19 -6 0";

        static HealMock Encore()
        {
            var h = Stage(2.5f, 3.1f, 92f, -10f); var m = h.M; const float Go = 0.6f, Last = 1.24f; Vector3 T = V(104f, 0f); h.Hue = ArenaApp.CzViolet; h.Hue2 = ArenaApp.CzLilac; h.Gun = t => false; var big = Foe(h, T.x, T.y); big.Type = EnemyType.Brute; Foes(h, 76f, 24f, 134f, -24f, 128f, 30f, 82f, -30f);
            h.Me = P("0 " + Fence0, ".16 " + Salute_, ".44 " + Salute_, (Last - 0.14f).ToString("0.00") + " h 2 9 27;b 0 4;l 6 -12 34;n -6;c 9;w 30;R 6 5 0;L -14 -6 0", Last + " " + Lunge_, "1.5 h 27 3 31;n 30;c 13", "1.8 h 14 14 20;b -30 -30;l -4 -14 28;n 6;c 4;w 10;R 6 5 0;L -8 -5 0", "2.1 " + Salute_, "2.5 " + Salute_);
            m.Base = t => V(Mathf.Lerp(0f, 190f, S(t, Last - 0.02f, Last + 0.1f)), 0f); var dbl = new List<Vector4>(); for (int i = 0; i < 5; i++) { float g = new[] { 0.62f, -0.62f, 2.2f, -2.2f, 1.35f }[i] + MathX.Pi; dbl.Add(new Vector4(g, Go + 0.1f * i, 0f, 0f)); } const float R = 82f;
            foreach (var d in dbl) { Beat(h, d.y + 0.07f, 0.02f, 5f); foreach (var f in m.Foes) f.Struck.Add(d.y + 0.07f); } Beat(h, Last + 0.03f, 0.13f, 12f); foreach (var f in m.Foes) m.Knock(f, Last + 0.05f, f == big ? V(34f, 0f) : (f.Stand - T).normalized * 46f + V(16f, 0f), f == big ? 34f : 50f, 0.55f, 0.8f); m.Say = Say(0f, "", 0.1f, "Salute", 0.34f, "Five more of you", Go, "En garde", Last, "And you last", 1.8f, "");
            Func<int, float, Vector3> where = (i, t) => T + Polar(dbl[i].x, Mathf.Lerp(R, -R, S(t, dbl[i].y, dbl[i].y + 0.13f)));
            h.Solids = app =>
            {
                float t = ArenaApp.LkT; app.CzRapier(170, t, 1f); for (int i = 0; i < 5; i++) { float a = t - dbl[i].y, k = S(t, 0.26f + 0.03f * i, 0.4f + 0.03f * i) * (1f - S(a, 0.24f, 0.46f)); if (k > 0.03f) { int I = i; app.CzDouble(i, where(i, t), dbl[i].x + MathX.Pi, a < -0.02f ? 0.4f : Last + 0.1f, 0.8f * k, () => app.CzRapier(171 + I, ArenaApp.LkT, 0.8f * k)); } }
                if (On(t, Last - 0.02f, Last + 0.14f)) app.HqGhosts(0, 4, 0.02f, 0.5f);
            };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, z = 24f; Vector3 c = T + V(0f, 0f, z); if (!glow && On(t, 0.14f, 0.5f)) app.HqStreak(V(9f, 2f, 30f), V(9f, 2f, 30f + 50f * S(t, 0.14f, 0.3f)), 3f, ArenaApp.CzLilac, 0.8f * (1f - S(t, 0.3f, 0.5f)));
                for (int i = 0; i < 5; i++) { float a = t - dbl[i].y; Vector3 p0 = where(i, 0f) + V(0f, 0f, 4f); app.HqFlash(p0 + V(0f, 0f, 16f), t - 0.28f - 0.03f * i, 18f, V(0f, 0f, 1f), ArenaApp.CzViolet, glow); if (a < 0f) continue; if (!glow && a < 0.3f) app.HqStreak(T + Polar(dbl[i].x, R, z), T + Polar(dbl[i].x, Mathf.Lerp(R, -R - 30f, S(a, 0f, 0.13f)), z), 11f * (1f - a / 0.3f), ArenaApp.CzViolet, 1f - a / 0.3f); app.CzCut(c, a - 0.06f, 130f, 0.5f + i * 1.9f, 8f, i % 2 == 0 ? ArenaApp.CzLilac : ArenaApp.CzViolet, glow); if (!glow) app.HqSparks(c, a - 0.06f, 0.4f, 10, 150f, 110f, ArenaApp.CzLilac, i * 9, dbl[i].x + MathX.Pi, 0.9f); }
                float b = t - Last; if (b < 0f) return; if (!glow && b < 0.4f) { app.HqStreak(V(10f, 0f, z), V(Mathf.Lerp(10f, 230f, S(b, 0f, 0.12f)), 0f, z), 18f * (1f - b / 0.4f), ArenaApp.CzLilac, 1f - b / 0.4f); app.HqStreak(V(30f, 0f, z), V(Mathf.Lerp(10f, 236f, S(b, 0f, 0.12f)), 0f, z), 7f * (1f - b / 0.4f), ArenaApp.HqWhite, 1f - b / 0.4f); } app.HqFlash(c, b - 0.04f, 54f, V(1f, 0f), ArenaApp.CzViolet, glow); for (int i = 0; i < 6; i++) app.CzCut(c, b - 0.04f, 170f, i * MathX.Pi / 6f + 0.2f, 8f, i % 2 == 0 ? ArenaApp.HqWhite : ArenaApp.CzViolet, glow); app.CzWave(T, b - 0.04f, 84f, 0.4f, 20f, ArenaApp.CzViolet, 1f, glow); if (!glow) { app.HqSparks(c, b - 0.04f, 0.6f, 26, 190f, 150f, ArenaApp.CzLilac, 3); app.HqSmokeTrail(m.Base, t); }
            };
            return h;
        }

        static HealMock Curtain()
        {
            var h = Stage(2.7f, 3f, 100f, -10f); var m = h.M; const float Go = 0.52f, Snap = 1.34f; h.Hue = ArenaApp.CzViolet; h.Hue2 = ArenaApp.CzLilac; h.Gun = t => false; Foes(h, 62f, -12f, 88f, 14f, 112f, -16f, 138f, 12f, 164f, -10f);
            h.Me = P("0 " + Fence0, ".14 " + Salute_, ".34 " + Salute_, ".46 h 0 10 26;b 0 4;l 8 -12 34;n -8;c 11;w 34;R 6 5 0;L -14 -6 0", Go + " " + Lunge_, ".8 h 27 3 31;b 0 0;n 30;c 13;l -18 -10 36", "1.0 h 10 16 26;b -60 -40;l -6 -12 30;n 0;c 2;w 10;R 4 5 0;L -6 -5 0", "1.22 h 8 20 30;b -80 30;l 6 -4 26;n 34;c 6;w 0;R 8 4 0;L -7 -5 0", Snap + " h 2 24 32;b -100 20;l 8 -3 25;n 42;c 7", "2.0 h 2 24 32;b -100 20;l 8 -3 25;n 40;c 7", "2.3 " + Salute_, "2.7 " + Salute_);
            m.Base = t => V(222f * S(t, Go - 0.03f, Go + 0.12f), 0f); Beat(h, Go + 0.04f, 0.02f, 4f); Beat(h, Snap, 0.16f, 14f); foreach (var f in m.Foes) { f.Stuns.Add(new Vector2(Go + 0.02f, Snap)); m.Knock(f, Snap + 0.02f, V(10f, f.Stand.y > 0f ? 42f : -42f), 52f, 0.56f, 0.8f); } h.FoeAim = (k, t) => MathX.Pi + 0.5f * S(t, 0.8f, 1f) * (k % 2 == 0 ? 1f : -1f);
            m.Say = Say(0f, "", 0.1f, "Salute", Go, "One step", 0.84f, "...", 1.06f, "A bow", Snap, "And every cut lands at once", 2.3f, ""); var rose = new[] { ArenaApp.CzRose, new Rgba(0.85f, 0.1f, 0.25f), ArenaApp.CzLilac, new Rgba(1f, 0.6f, 0.7f) };
            h.Solids = app => { float t = ArenaApp.LkT; app.CzRapier(170, t, 1f); if (On(t, Go - 0.03f, Go + 0.2f)) app.HqGhosts(0, 5, 0.022f, 0.55f); };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, a = ArenaApp.Age(Go), b = ArenaApp.Age(Snap), z = 24f; if (a < 0f) return; float line = t < Snap ? 1f : 1f - L(b, 0f, 0.3f), head = Mathf.Lerp(6f, 244f, S(a, 0f, 0.13f)); if (line > 0f && !glow) { app.HqStreak(V(4f, 0f, z), V(head, 0f, z), 3.2f + 11f * Mathf.Exp(-9f * a), ArenaApp.CzViolet, 0.9f * line); app.HqStreak(V(4f, 0f, z), V(head, 0f, z), 1.6f + 4f * Mathf.Exp(-9f * a), ArenaApp.HqWhite, line); }
                if (b < 0f) { if (!glow) { app.HqConfetti(V(40f, 0f, 20f), a - 0.05f, 46f, 34f, 12, 5, 1.5f, rose); app.HqConfetti(V(130f, 0f, 20f), a - 0.1f, 46f, 34f, 12, 9, 1.5f, rose); } if (glow) for (int i = 0; i < 6; i++) app.HqGlow(V(40f * i + 20f, 0f, z), 11f, ArenaApp.CzViolet, 0.25f, true); return; }
                for (int i = 0; i < 5; i++) { Vector3 c = m.Foes[i].Stand + V(0f, 0f, z); float q = b - 0.018f * i; for (int k = 0; k < 4; k++) app.CzCut(c, q - 0.012f * k, 96f - 8f * k, 0.5f + i * 1.3f + k * 0.8f, glow ? 2.6f : 7.5f, k == 0 ? ArenaApp.HqWhite : k == 2 ? ArenaApp.CzRose : ArenaApp.CzViolet, glow); app.HqFlash(c, q, 15f, V(1f, 0f), ArenaApp.CzRose, glow); if (!glow) { app.HqSparks(c, q, 0.5f, 10, 140f, 130f, ArenaApp.CzLilac, i * 7); app.HqConfetti(c, q, 74f, 66f, 22, i * 31, 1.4f, rose); } }
            };
            return h;
        }

        // --- Bone Prison ------------------------------------------------------------------------------------------------------------

        static void Mob(HealMock h, Vector3 T, float close, params float[] when) { foreach (var p in new[] { V(-46f, -24f), V(-30f, 38f), V(8f, -48f), V(44f, 30f), V(50f, -22f), V(4f, 8f), V(12f, 60f) }) { var f = Foe(h, T.x + p.x, T.y + p.y); foreach (float w in when) { f.Struck.Add(w); f.Blows.Add(new LightMock.Blow { T = w, Dur = 0.2f, Go = -p * close, Up = 7f }); } f.Stuns.Add(new Vector2(when[0], 3.2f)); } }

        static HealMock RibCage()
        {
            var h = Stage(2.75f, 2.8f, 92f, -24f); var m = h.M; const float Up = 0.5f, Shut = 1.02f; float[] sq = { Shut, 1.42f, 1.82f, 2.2f }; Vector3 T = V(132f, 0f); h.Hue = ArenaApp.CzSoul; h.Gun = t => t < 0.05f; Mob(h, T, 0.13f, sq); const float R = 92f;
            h.Me = P("0 " + Armed, ".1 g 0;h 9 12 21;l 11 -10 23;w 0", ".3 h 16 10 4;l 16 -10 4;n 42;c 16", Up + " h 16 10 5;l 16 -10 5;n 40;c 16", ".82 h 14 17 48;l 14 -17 48;n -6;c 1", Shut + " h 17 3 36;l 17 -3 36;n 12;c 7;R -12 8 0;L 10 -8 0", "1.3 h 16 5 38;l 16 -5 38;n 6;c 5", "1.42 h 16 2 34;l 16 -2 34;n 14;c 8", "1.7 h 16 5 38;l 16 -5 38;n 6;c 5", "1.82 h 16 2 34;l 16 -2 34;n 14;c 8", "2.08 h 16 5 38;l 16 -5 38;n 6;c 5", "2.2 h 16 1 33;l 16 -1 33;n 17;c 9", "2.75 h 16 2 34;l 16 -2 34;n 14;c 8");
            Beat(h, Up, 0f, 6f); foreach (float s in sq) Beat(h, s, s == Shut ? 0.1f : 0.03f, s == Shut ? 12f : 7f); m.Say = Say(0f, "", 0.16f, "Under the floor", Up, "Something enormous", Shut, "Shut", 1.42f, "And squeeze");
            Func<float, float> tight = t => { float k = 0f; foreach (float s in sq) if (t >= s) k = Mathf.Max(k, Mathf.Exp(-(t - s) * 7f)); return k; };
            h.Solids = app => { float t = ArenaApp.LkT; if (t < Up) return; for (int i = 0; i < 12; i++) { float g = (i + 0.5f) * MathX.Tau / 12f, late = 0.018f * ((i * 5) % 12); app.CzRib(180 + i, T + Polar(g, R * (1f - 0.1f * S(t, Shut - 0.16f, Shut))), g + MathX.Pi, 2.35f, Mathf.Min(1.1f, Spring(t, Up + late, 9f)), -0.5f + 0.98f * In(t, Shut - 0.2f, Shut) + 0.12f * tight(t), t < Shut ? 0.2f : 0.35f + 0.65f * tight(t)); } };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, a = ArenaApp.Age(Up); if (a < 0f) { if (!glow && t > 0.26f) { app.CzRingMark(T, R, L(t, 0.26f, Up), ArenaApp.CzSoul, false); app.HqSlam(V(13f, 0f), 34f, ArenaApp.Age(0.28f), ArenaApp.CzSoul, 3, false, false); } return; }
                if (!glow) for (int i = 0; i < 12; i++) app.HqPuff(T + Polar((i + 0.5f) * MathX.Tau / 12f, R), a - 0.02f * (i % 5), 26f, i, false); app.HqSlam(T, R * 1.1f, a, ArenaApp.CzSoul, 71, glow); if (!glow) app.CzShade(T, R * S(t, Up, Shut), new Rgba(0f, 0.12f, 0.09f), 0.34f);
                for (int i = 0; i < 4; i++) { float s = ArenaApp.Age(sq[i]); app.CzWaveIn(T, s, R, 0.3f, ArenaApp.CzSoul, glow); app.HqFlash(T + V(0f, 0f, i == 0 ? 70f : 24f), s, i == 0 ? 50f : 30f, V(0f, 0.5f, 0.9f), ArenaApp.CzSoul, glow); if (!glow) app.HqSparks(T + V(0f, 0f, i == 0 ? 76f : 30f), s, 0.5f, 18, 130f, 90f, i == 0 ? ArenaApp.CzBone : ArenaApp.CzSoul, i * 7); } if (t > Shut) app.CzSouls(T, t, 60f, 1f, glow);
            };
            return h;
        }

        static HealMock Grip()
        {
            var h = Stage(2.75f, 2.8f, 92f, -26f); var m = h.M; const float Up = 0.46f, Shut = 1.06f; float[] sq = { Shut, 1.46f, 1.86f, 2.24f }; Vector3 T = V(136f, 0f); h.Hue = ArenaApp.CzSoul; h.Gun = t => t < 0.05f; Mob(h, T, 0.15f, sq);
            h.Me = P("0 " + Armed, ".1 g 0;h 9 12 21;l 9 -10 22;w 0", ".3 h 6 14 10;l 10 -12 24;n 26;c 12;w 18", Up + " h 20 9 22;l -4 -14 26;n 12;c 9;w -4;R -12 9 0;L 12 -8 0", ".84 h 21 8 42;n 0;c 4", Shut + " h 15 6 34;l -6 -13 28;n 8;c 8;w -12", "1.34 h 18 7 37;n 2;c 5", "1.46 h 14 6 32;n 9;c 8", "1.74 h 18 7 37;n 2;c 5", "1.86 h 14 6 32;n 9;c 8", "2.12 h 18 7 37;n 2;c 5", "2.24 h 12 6 30;n 12;c 10", "2.75 h 13 6 31;n 10;c 9");
            Beat(h, Up, 0.02f, 7f); foreach (float s in sq) Beat(h, s, s == Shut ? 0.11f : 0.03f, s == Shut ? 13f : 7f); m.Say = Say(0f, "", 0.16f, "Reach down", Up, "A hand bigger than yours", Shut, "Make a fist", 1.46f, "Tighter"); Func<float, float> tight = t => { float k = 0f; foreach (float s in sq) if (t >= s) k = Mathf.Max(k, Mathf.Exp(-(t - s) * 7f)); return k; };
            h.Solids = app => { float t = ArenaApp.LkT; if (t >= Up) app.CzBoneHand(196, T, Mathf.Min(1.08f, Spring(t, Up, 7f)), 0.06f + 0.1f * Mathf.Sin(t * 9f) * (1f - S(t, 0.8f, Shut)) + 0.72f * In(t, Shut - 0.22f, Shut) + 0.2f * tight(t), t < Shut ? 0.25f : 0.3f + 0.7f * tight(t)); };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, a = ArenaApp.Age(Up); app.HqGlow(ArenaApp.HqHand(1, t, 4f), 11f * S(t, 0.2f, Up), ArenaApp.CzSoul, 0.5f, glow); if (a < 0f) { if (!glow && t > 0.24f) app.CzRingMark(T, 92f, L(t, 0.24f, Up), ArenaApp.CzSoul, false); return; }
                app.HqSlam(T, 104f, a, ArenaApp.CzSoul, 73, glow); if (!glow) { app.HqPuff(T, a, 90f, 4, false); for (int i = 0; i < 5; i++) app.HqPuff(T + Polar(i * 1.26f, 62f), a, 40f, i, false); app.CzShade(T, 92f * S(t, Up, Shut), new Rgba(0f, 0.12f, 0.09f), 0.34f); }
                for (int i = 0; i < 4; i++) { float s = ArenaApp.Age(sq[i]); app.CzWaveIn(T, s, 90f, 0.3f, ArenaApp.CzSoul, glow); app.HqFlash(T + V(0f, 0f, 34f), s, i == 0 ? 56f : 34f, V(0f, 0.5f, 0.9f), ArenaApp.CzSoul, glow); app.HqFlash(ArenaApp.HqHand(1, sq[i], 4f), s, 15f, V(1f, 0f), ArenaApp.CzSoul, glow); if (!glow) app.HqSparks(T + V(0f, 0f, 40f), s, 0.5f, 18, 140f, 100f, i == 0 ? ArenaApp.CzBone : ArenaApp.CzSoul, i * 7); } if (t > Shut) app.CzSouls(T, t, 50f, 1f, glow);
            };
            return h;
        }

        // --- Rod Cage ---------------------------------------------------------------------------------------------------------------

        static HealMock Rods(bool sky)
        {
            var h = Stage(2.85f, 2.8f, 92f, -18f); var m = h.M; Vector3[] at = { V(72f, -66f), V(80f, 72f), V(206f, 0f) }; float[] land = { 0.5f, 0.92f, 1.34f }; h.Hue = ArenaApp.CzVolt; h.Gun = t => false; float Live = land[2] + 0.06f; Vector3 T = (at[0] + at[1] + at[2]) * 0.3333f; const float Fly = 0.17f;
            foreach (var p in new[] { V(-22f, -20f), V(-12f, 30f), V(16f, -24f), V(30f, 12f), V(2f, 4f), V(54f, -4f) }) { var f = Foe(h, T.x + p.x, T.y + p.y); for (float q = Live; q < 2.8f; q += 0.4f) { f.Struck.Add(q); f.Struck.Add(q + 0.1f); } f.Stuns.Add(new Vector2(Live, 3.2f)); } var way = at.Select(p => Mathf.Atan2(p.y, p.x)).ToArray(); h.Aim = t => way[0] * S(t, 0.1f, 0.26f) + (way[1] - way[0]) * S(t, 0.56f, 0.7f) + (way[2] - way[1]) * S(t, 0.98f, 1.12f);
            var k = new List<string> { "0 " + Loose + ";h 9 12 21;l 11 -10 23;n 4;c 2;R -7 7 0;L 7 -7 0" }; var inv = System.Globalization.CultureInfo.InvariantCulture; Func<float, string> s_ = x => x.ToString("0.00", inv) + " ";
            for (int i = 0; i < 3; i++) { float go = land[i] - (sky ? 0f : Fly); if (sky) { k.Add(s_(go - 0.14f) + "h 4 9 64;l 4 -14 24;n -14;c -1;w 12;R -8 8 0;L 8 -7 0"); k.Add(s_(go) + "h 20 7 22;l -8 -16 32;n 26;c 11;w -18;R -12 9 0;L 12 -8 0"); k.Add(s_(go + 0.14f) + "h 18 8 22;n 20;c 9"); } else { k.Add(s_(go - 0.12f) + "h -16 12 42;l 18 -8 38;n -18;c 5;w 34;R -12 8 0;L 13 -8 0"); k.Add(s_(go) + "h 23 3 40;l -12 -16 26;n 24;c 9;w -26;R -15 9 0;L 15 -8 0"); k.Add(s_(go + 0.12f) + "h 18 4 22;n 20;c 9"); } Beat(h, land[i], i == 2 ? 0.1f : 0.05f, i == 2 ? 13f : 8f); }
            k.Add(s_(Live + 0.2f) + "h 10 14 24;l 10 -14 24;n 4;c 4;w 0;R -8 8 0;L 8 -7 0"); k.Add("2.85 h 9 13 22;l 10 -12 23;n 4;c 3"); h.Me = P(k.ToArray()); for (float q = Live + 0.4f; q < 2.8f; q += 0.4f) Beat(h, q, 0f, 4f); m.Say = Say(0f, sky ? "Call it down" : "Throw one", land[1] - 0.2f, sky ? "And again" : "And another", land[2] - 0.2f, "Third one", Live, sky ? "Walls of lightning" : "The fence is live");
            Func<float, int, Vector3> rod = (t, i) => Lob(ArenaApp.HqHand(1, land[i] - Fly, 4f), at[i] + V(0f, 0f, 4f), L(t, land[i] - Fly, land[i]), 26f);
            h.Solids = app =>
            {
                float t = ArenaApp.LkT; for (int i = 0; i < 3; i++)
                {
                    float a = t - land[i]; if (a >= 0f) { app.CzRod(200 + i, at[i] - V(0f, 0f, sky ? 54f * (1f - Mathf.Min(1.05f, Spring(t, land[i], 14f))) : 0f), V(0.22f * Mathf.Exp(-a * 7f) * Mathf.Sin(a * 46f), 0f, 1f), 1.25f, t + i); continue; }
                    if (sky) continue; if (a > -Fly) { Vector3 p = rod(t, i), d = rod(t + 0.01f, i) - rod(t - 0.01f, i); app.CzRod(200 + i, p - d.normalized * 20f, -d, 1.1f, t + i); } else if (a > -Fly - 0.2f) { Vector3 p = ArenaApp.HqHand(1, t, 4f); app.CzRod(200 + i, p + Polar(h.Aim(t), 24f, -4f), V(-Mathf.Cos(h.Aim(t)), -Mathf.Sin(h.Aim(t)), 0.16f), 1.1f * S(a, -Fly - 0.2f, -Fly - 0.1f), t + i); }
                }
            };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; for (int i = 0; i < 3; i++)
                {
                    float a = t - land[i]; if (a < 0f) { if (a > -0.3f) app.CzRingMark(at[i], 26f, 1f + a / 0.3f, ArenaApp.CzVolt, glow); if (!sky && a > -Fly && !glow) app.HqStreak(rod(t - 0.07f, i), rod(t, i), 14f, ArenaApp.CzVolt, 0.8f); continue; }
                    app.HqSlam(at[i], 56f, a, ArenaApp.CzVolt, 90 + i, glow); app.HqFlash(at[i] + V(0f, 0f, 50f), a, 30f, V(0f, 0.4f, 0.9f), ArenaApp.CzVolt, glow); if (a < (sky ? 0.42f : 0.16f)) { float f = 1f - a / (sky ? 0.42f : 0.16f); app.HqZap(at[i] + V(-20f, 0f, 260f), at[i] + V(0f, 0f, 48f), (glow ? 3f : sky ? 9f : 4f) * f, (glow ? 0.6f : 1f) * f, ArenaApp.CzVolt, 110 + i, glow, sky ? 15f : 9f); if (sky && !glow) { app.HqZap(at[i] + V(30f, 0f, 250f), at[i] + V(0f, 0f, 48f), 4f * f, f, ArenaApp.CzViolet, 120 + i, false, 18f); } }
                    app.HqGlow(at[i] + V(0f, 0f, 48f), 13f, ArenaApp.CzVolt, 0.5f, glow); if (!glow && Rnd(i + (int)(ArenaApp.LkReal * 14f)) > 0.45f) app.HqCrackle(at[i] + V(0f, 0f, 48f), 10f, 0.9f, ArenaApp.CzVolt, i, false);
                }
                for (int i = 0; i < 3; i++) { int j = (i + 1) % 3; float a = t - Mathf.Max(land[i], land[j]); if (a < 0f) continue; float on = Mathf.Min(1f, a / 0.08f), beat = 0.7f + 0.3f * Mathf.Exp(-5f * Mathf.Repeat(Mathf.Max(0f, t - Live), 0.4f)); app.CzFence(at[i], at[j], sky ? 62f : 44f, on * beat, sky, 130 + i * 11, glow); }
                float l = ArenaApp.Age(Live); if (l < 0f) return; float p_ = Mathf.Exp(-6f * Mathf.Repeat(l, 0.4f)); if (!glow) app.CzTri(at[0], at[1], at[2], ArenaApp.CzVolt, 0.1f + 0.2f * p_); app.HqFlash(T + V(0f, 0f, 20f), l, 34f, V(0f, 0.4f, 0.9f), ArenaApp.CzVolt, glow);
                int n = (int)(l / 0.4f); for (int i = 0; i < m.Foes.Count; i++) { float q = l - 0.4f * n; Vector3 c = m.Foes[i].Stand + V(0f, 0f, 22f); if (q < 0.16f && (i + n) % 2 == 0) app.HqZap(at.OrderBy(o => (o - m.Foes[i].Stand).sqrMagnitude).First() + V(0f, 0f, 48f), c, (glow ? 0.8f : 2.8f) * (1f - q / 0.16f), (glow ? 0.3f : 1f) * (1f - q / 0.16f), ArenaApp.CzVolt, 160 + i, glow, 7f); app.HqFlash(c, q, 11f, V(1f, 0f), ArenaApp.CzVolt, glow); if (!glow) { app.HqSparks(c, q, 0.35f, 6, 90f, 90f, ArenaApp.CzVolt, i + n * 5); if (q < 0.26f) app.HqCrackle(c, 11f, 0.8f * (1f - q / 0.26f), ArenaApp.CzVolt, 40 + i, false); } }
            };
            return h;
        }

        // --- Swallow ----------------------------------------------------------------------------------------------------------------

        static List<Shots_> Rain(int n, float from, float to, Func<float, Vector3> mouth) { var l = new List<Shots_>(); for (int i = 0; i < n; i++) { float g = (Rnd(i * 3) - 0.5f) * 3.6f, end = Mathf.Lerp(from, to, (i + 0.5f) / n); l.Add(new Shots_ { A = V(0f, 0f) + Polar(g, 130f + 90f * Rnd(i * 7), 22f), D = V(0f, 0f), End = end }); } return l; }
        static Vector3 Gulped(Shots_ s, float t, float pull, Vector3 mouth) { float g = Mathf.Atan2(s.A.y, s.A.x), r = s.A.magnitude, u = In(t, s.End - pull, s.End); Vector3 drift = Polar(g, r - 60f * (t - s.End), 22f); return Vector3.Lerp(drift, mouth + Polar(g + 5f * u, (1f - u) * 34f, 0f), u * u * 0.6f + 0.4f * u); }
        static void Spat(HealMock h, Vector3 at, float when) { foreach (var p in new[] { V(-34f, -28f), V(-20f, 34f), V(14f, -44f), V(38f, 18f), V(4f, 2f), V(26f, 54f) }) Foe(h, at.x + p.x, at.y + p.y); h.M.Throw(when, at, 90f, 76f, 54f, 0.56f, 0.8f); }

        static HealMock Maw()
        {
            var h = Stage(2.65f, 2.9f, 80f, -14f); var m = h.M; const float Open = 0.2f, Shut = 1.16f, Spit = 1.42f, Hit_ = 1.7f; Vector3 T = V(166f, 0f), mouth = V(26f, 0f, 31f); h.Hue = ArenaApp.CzBile; h.Gun = t => t < 0.04f || t > 2.1f; Spat(h, T, Hit_); var rain = Rain(16, 0.44f, Shut - 0.04f, null);
            h.Me = P("0 " + Armed, ".1 g 0;h 9 12 21;l 11 -10 23;w 0", ".24 h 10 20 38;l 10 -20 38;n -12;c 4;R -12 9 0;L 11 -8 0", "1.1 h 7 22 40;l 7 -22 40;n -18;c 6", Shut + " h 15 4 32;l 15 -4 32;n 10;c 7", "1.32 h 2 9 30;l 2 -9 30;n -18;c 9", Spit + " h 24 9 34;l 24 -9 34;n 24;c 8", "1.7 h 20 10 32;l 20 -10 32;n 16;c 8", "1.95 h 9 12 23;l 10 -12 23;n 6;c 4", "2.14 " + Armed);
            Beat(h, Shut, 0.05f, 7f); Beat(h, Spit, 0.03f, 6f); Beat(h, Hit_, 0.1f, 13f); m.Say = Say(0f, "", 0.16f, "Every shot in the room", Shut, "Gulp", Spit, "And back", 2.1f, ""); Func<float, float> full = t => { int n = 0; foreach (var s in rain) if (t >= s.End) n++; return n / (float)rain.Count; };
            h.Solids = app => { float t = ArenaApp.LkT, k = Mathf.Min(1.1f, Spring(t, Open - 0.06f, 10f)) * (1f - S(t, Spit + 0.14f, Spit + 0.34f)), gape = On(t, Shut, Spit) ? 0f : 1f; gape = t < Shut ? 1f : t < Spit ? 1f - S(t, Shut - 0.02f, Shut + 0.05f) : S(t, Spit - 0.03f, Spit + 0.03f); if (k > 0.04f && t > Open - 0.06f) app.CzMaw(210, mouth - V(6f * Mathf.Exp(-9f * Mathf.Abs(t - Spit)) * (t > Spit ? 1f : 0f), 0f), 1.5f * k * (1f + 0.1f * full(t) * (t < Spit ? 1f : 0f)), 0.45f + 0.55f * gape, t); if (On(t, Spit, Hit_)) app.CzBile_(211, Lob(mouth, T + V(0f, 0f, 14f), L(t, Spit, Hit_), 30f), 1.7f, t); };
            m.Fx = (app, glow) => { float t = ArenaApp.LkT; app.CzSuck(mouth, S(t, Open, 0.34f) * (1f - S(t, Shut - 0.06f, Shut)), 170f, ArenaApp.CzBile, glow); foreach (var s in rain) if (t < s.End) app.CzOrb(Gulped(s, t, 0.34f, mouth), t < s.End - 0.34f ? V(-1f, 0f) : mouth - Gulped(s, t, 0.34f, mouth), glow); else app.HqFlash(mouth + V(4f, 0f), t - s.End, 12f, V(1f, 0f), ArenaApp.CzBile, glow); app.HqGlow(mouth, 20f, ArenaApp.CzBile, (0.15f + 0.45f * full(t)) * (1f - S(t, Spit, Spit + 0.2f)), glow); app.HqFlash(mouth + V(4f, 0f), ArenaApp.Age(Spit), 38f, V(1f, 0f), ArenaApp.CzBile, glow); app.CzSplash(T, ArenaApp.Age(Hit_), 90f, glow); if (On(t, Spit, Hit_) && !glow) app.CzStroke(q => Lob(mouth, T + V(0f, 0f, 14f), L(t - 0.12f * (1f - q), Spit, Hit_), 30f), 17f, ArenaApp.CzBile, 0.8f, false); };
            return h;
        }

        static HealMock Belly()
        {
            var h = Stage(2.65f, 2.9f, 80f, -14f); var m = h.M; const float Open = 0.2f, Shut = 1.16f, Spit = 1.5f, Hit_ = 1.78f; Vector3 T = V(166f, 0f), mouth = V(9f, 0f, 35f); h.Hue = ArenaApp.CzBile; h.Gun = t => t < 0.04f || t > 2.3f; Spat(h, T, Hit_); var rain = Rain(16, 0.44f, Shut - 0.04f, null); m.Base = t => V(-44f * Out(t, Spit, 1.86f), 0f);
            h.Me = P("0 " + Armed, ".1 g 0;h 9 12 21;l 11 -10 23;w 0", ".24 h 4 20 32;l 4 -20 32;n -14;c 4;R -10 10 0;L 10 -10 0", "1.1 h 2 24 30;l 2 -24 30;n -20;c 3;R -9 13 0;L 9 -13 0", Shut + " h 14 15 26;l 14 -15 26;n -8;c 7", "1.3 h 14 16 24;l 14 -16 24;n -14;c 9;u 0", "1.42 h -4 18 32;l -4 -18 32;n -28;c 6", Spit + " h -12 16 20;l -12 -16 20;n 36;c 9;u 4", "1.66 n 8;u 9;R 8 8 2;L 9 -8 4;h 10 18 34;l 10 -18 34;c 6", "1.86 u 0;n 20;c 12;R 12 9 0;L 9 -9 0;h 8 14 22;l 8 -14 22", "2.1 h 9 12 23;l 10 -12 23;n 6;c 4;R -8 8 0;L 8 -7 0", "2.32 " + Armed);
            Beat(h, Shut, 0.04f, 5f); Beat(h, Spit, 0.06f, 9f); Beat(h, Hit_, 0.1f, 13f); m.Say = Say(0f, "", 0.16f, "Open wide", Shut, "Uh oh", Spit, "Better out than in", 2.3f, ""); Func<float, float> full = t => { float n = 0f; foreach (var s in rain) if (t >= s.End) n += Mathf.Min(1f, Spring(t, s.End, 14f)); return n / rain.Count; };
            h.Solids = app => { float t = ArenaApp.LkT, k = full(t) * (1f - Out(t, Spit, Spit + 0.16f)); if (t > 0.44f && k > 0.02f) app.CzBelly(212, m.Base(t) + V(2f, 2f), 5f + 9f * k, k, t, t > Shut ? 1f : 0.4f); if (On(t, Spit, Hit_)) app.CzBile_(211, Lob(mouth, T + V(0f, 0f, 14f), L(t, Spit, Hit_), 34f), 1.8f, t); };
            m.Fx = (app, glow) => { float t = ArenaApp.LkT; app.CzSuck(mouth, S(t, Open, 0.34f) * (1f - S(t, Shut - 0.06f, Shut)), 160f, ArenaApp.CzBile, glow); foreach (var s in rain) if (t < s.End) app.CzOrb(Gulped(s, t, 0.34f, mouth), t < s.End - 0.34f ? V(-1f, 0f) : mouth - Gulped(s, t, 0.34f, mouth), glow); else app.HqFlash(mouth, t - s.End, 8f, V(1f, 0f), ArenaApp.CzBile, glow); float k = full(t) * (1f - S(t, Spit, Spit + 0.1f)); app.HqGlow(V(13f, 0f, 19f), 15f * k, ArenaApp.CzBile, 0.35f * k, glow); app.HqFlash(mouth + V(8f, 0f), ArenaApp.Age(Spit), 42f, V(1f, 0f), ArenaApp.CzBile, glow); if (!glow) { app.HqSparks(mouth + V(8f, 0f), ArenaApp.Age(Spit), 0.5f, 22, 220f, 90f, ArenaApp.CzBile, 5, 0f, 0.5f, 3.2f); app.HqSmokeTrail(m.Base, t > Spit ? t : 0f); } app.CzSplash(T, ArenaApp.Age(Hit_), 90f, glow); if (On(t, Spit, Hit_) && !glow) app.CzStroke(q => Lob(mouth, T + V(0f, 0f, 14f), L(t - 0.12f * (1f - q), Spit, Hit_), 34f), 17f, ArenaApp.CzBile, 0.8f, false); };
            return h;
        }

        // --- Totality ---------------------------------------------------------------------------------------------------------------

        static void Lost(HealMock h, float from) { h.FoeAim = (k, t) => { Vector3 p = h.M.Foes[k].Stand; float a = Mathf.Atan2(-p.y, -p.x), w = S(t, from, from + 0.3f); return a + w * ((k % 2 == 0 ? 1f : -1f) * 1.1f + 1.3f * Mathf.Sin(t * 2.6f + k * 2.1f)); }; }
        static void Hail(HealMock h, List<Vector3> fire, float from, float to, float every, int[] order, int burst, float kick) { int n = 0; for (float t = from; t < to; t += every, n++) fire.Add(V(t, order[n / burst % order.Length], 0f)); foreach (var f in fire) { h.M.Foes[(int)f.y].Struck.Add(f.x + 0.1f); Beat(h, f.x, 0f, 1.5f); h.OwnShots = true; h.Fires.Add(new HealMock.Shot_ { Who = 0, Foe = (int)f.y, T = f.x }); } for (int i = 0; i < h.M.Foes.Count; i++) { float last = fire.Where(f => (int)f.y == i).Select(f => f.x).DefaultIfEmpty(0f).Max(); if (last > 0f) h.M.Knock(h.M.Foes[i], last + 0.12f, h.M.Foes[i].Stand.normalized * kick, 32f, 0.45f, 1f); } }
        static void DrawHail(HealMock h, ArenaApp app, List<Vector3> fire, Rgba col, bool glow) { float t = ArenaApp.LkT; foreach (var f in fire) { float q = t - f.x; if (q < 0f || q > 0.5f) continue; float g = h.Aim(f.x); Vector3 a = ArenaApp.HqHand(1, f.x, 26f), b = h.M.Foes[(int)f.y].At(f.x) + V(0f, 0f, 20f); app.HqTracer(a, b, f.x, col, glow); if (q < 0.07f) app.CzMuzzle(a, g, 1.1f * (1f - q / 0.07f), (int)(f.x * 300f), col, glow); app.HqFlash(b, q - (b - a).magnitude / 1100f, 15f, V(1f, 0f), col, glow); } }

        static HealMock BlackSun()
        {
            var h = Stage(3.1f, 2.7f, 62f, -40f); var m = h.M; const float Up = 0.56f, Fire_ = 1.3f; h.Hue = ArenaApp.CzNight; h.Gun = t => t < 0.06f || t > 1.06f; Foes(h, 104f, -52f, 132f, -6f, 110f, 48f, 176f, -42f, 172f, 34f, 64f, 84f, 58f, -92f); Lost(h, Up); var fire = new List<Vector3>(); Hail(h, fire, Fire_, 3f, 0.085f, new[] { 1, 0, 2, 4, 3 }, 4, 46f); h.Aim = Follow(h); h.Red = (k, t) => 1.9f * S(t, Up, Up + 0.3f); Vector3 sun = V(26f, -40f, 128f);
            h.Me = P("0 " + Armed, ".1 g 0;h 9 12 20;l 11 -10 20;w 0", ".28 h 12 6 14;l 12 -6 14;n 26;c 12", Up + " h 4 13 64;l 4 -13 64;n -14;c -1;R -7 7 0;L 7 -7 0", ".84 h 2 18 62;l 2 -18 62;n -16;c 0", "1.1 " + Armed, "3.1 " + Armed); Beat(h, Up, 0.08f, 9f); m.Say = Say(0f, "", 0.2f, "Hold up the dark", Up, "Totality: nobody can see you", Fire_, "And you hit half as hard again"); m.Say = Say(0f, "", 0.2f, "Put out the sun", Up, "Nobody can see you", Fire_, "And everything hits harder");
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, k = Mathf.Min(1.08f, Spring(t, Up - 0.02f, 8f)), rise = Out(t, 0.28f, Up + 0.1f); if (!glow) app.CzShade(V(40f, 0f), 420f * Out(t, Up, Up + 0.5f), ArenaApp.CzNight, 0.52f); if (t < 0.28f) return; Vector3 hand = (ArenaApp.HqHand(1, t, 4f) + ArenaApp.HqHand(-1, t, 4f)) * 0.5f, p = Vector3.Lerp(hand, sun, S(t, 0.4f, Up + 0.24f));
                app.CzBlackSun(p, 5f + 31f * S(t, 0.36f, Up + 0.1f) * k, t, S(t, 0.28f, 0.4f), glow); app.CzWave(V(0f, 0f), ArenaApp.Age(Up), 300f, 0.6f, 34f, ArenaApp.CzCrimson, 0.8f, glow); app.HqFlash(p, ArenaApp.Age(Up), 60f, V(0f, 0.5f, 0.8f), ArenaApp.CzCrimson, glow); if (t > Up) app.CzAura(m.Base(t), S(t, Up, Up + 0.3f), t, ArenaApp.CzCrimson, glow); for (int i = 0; i < m.Foes.Count; i++) app.CzAsk(m.Foes[i].At(t) + V(0f, 0f, 62f), t - Up - 0.2f - 0.07f * i, 1.5f, glow); DrawHail(h, app, fire, ArenaApp.CzCrimson, glow);
            };
            return h;
        }

        static HealMock NightCloak()
        {
            var h = Stage(3.3f, 2.8f, 78f, -16f); var m = h.M; const float Up = 0.56f, Fire_ = 1.96f; h.Hue = ArenaApp.CzNight; h.Gun = t => t < 0.06f || t > 1.0f; Foes(h, 92f, -34f, 100f, 36f, 140f, -62f, 148f, 64f, 158f, -14f); Lost(h, Up); m.Base = t => V(214f * S(t, 0.98f, 1.86f), 4f * Mathf.Sin(3f * S(t, 0.98f, 1.86f))); h.Red = (k, t) => 2.4f * S(t, 0.3f, Up); var fire = new List<Vector3>(); Hail(h, fire, Fire_, 3.2f, 0.085f, new[] { 4, 0, 1, 2, 3 }, 3, 0f);
            h.Aim = t => t < 1.7f ? 0f : Mathf.Lerp(0f, -MathX.Pi, S(t, 1.72f, 1.92f)) + S(t, 1.92f, 1.96f) * Turned(h, t); h.Me = P("0 " + Armed, ".1 g 0;h 9 12 20;l 11 -10 20;w 0", ".3 h 18 18 16;l 18 -18 16;n 20;c 10", Up + " h 7 -7 34;l 7 7 32;n 10;c 6", ".8 h 7 -7 34;l 7 7 32;n 6;c 4", "1.0 " + Armed, "3.3 " + Armed); var feet = C(Run(1.0f, 1.86f, 0.3f, false)); for (int c = 17; c < 23; c++) { h.Me.T[c] = feet.T[c]; h.Me.V[c] = feet.V[c]; }
            Beat(h, Up, 0.06f, 7f); m.Say = Say(0f, "", 0.16f, "Gather up the dark", Up, "And wear it", 1f, "Straight past them", Fire_, "Boo"); h.Solids = app => { float t = ArenaApp.LkT, k = Mathf.Min(1.06f, Spring(t, 0.4f, 9f)); if (t > 0.4f) app.CzCloak(214, m.Base(t), h.Aim(t), k, t, S(t, 1f, 1.1f) * (1f - S(t, 1.76f, 1.9f))); };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, dark = S(t, 0.16f, Up); if (!glow) app.CzShade(V(60f, 0f), 400f, ArenaApp.CzNight, 0.34f * dark); if (On(t, 0.14f, Up + 0.16f) && !glow) for (int i = 0; i < 9; i++) { float u = S(t, 0.14f + 0.012f * i, Up + 0.02f * (i % 3)), g = i * MathX.Tau / 9f; if (u >= 1f) continue; app.CzStroke(q => { float w = Mathf.Clamp01(u - 0.34f * (1f - q)), r = 190f * (1f - w) * (1f - w) + 8f; return Polar(g + 3.4f * w, r, 3f + 30f * w * w); }, 15f, i % 3 == 0 ? ArenaApp.CzViolet : ArenaApp.CzNight, 0.9f, false, 18, i % 3 == 0 ? 0.3f : 0f); }
                app.CzWave(V(0f, 0f), ArenaApp.Age(Up), 90f, 0.4f, 22f, ArenaApp.CzViolet, 1f, glow); app.HqFlash(V(0f, 0f, 26f), ArenaApp.Age(Up), 36f, V(0f, 0.5f, 0.8f), ArenaApp.CzViolet, glow); app.CzCrescent(m.Base(t) + V(0f, 0f, 74f), 13f * Mathf.Min(1.1f, Spring(t, Up, 9f)), glow); for (int i = 0; i < m.Foes.Count; i++) app.CzAsk(m.Foes[i].At(t) + V(0f, 0f, 62f), t - Up - 0.2f - 0.08f * i, 1.15f, glow); if (!glow && On(t, 1f, 1.95f)) app.CzWisps(q => m.Base(Mathf.Max(0.98f, q)), t); DrawHail(h, app, fire, ArenaApp.CzViolet, glow);
            };
            return h;
        }
        static float Turned(HealMock h, float t) { float want = 0f, w = 0f; Vector3 b = h.M.Base(t); foreach (var f in h.Fires) { float k = Mathf.Exp(-Mathf.Pow((t - f.T) / 0.09f, 2f)); Vector3 p = h.M.Foes[f.Foe].Stand - b; want += (MathX.Pi - Mathf.Abs(Mathf.Atan2(p.y, p.x))) * (p.y > 0f ? -1f : 1f) * k; w += k; } return w < 0.01f ? 0f : want / Mathf.Max(w, 0.35f); }
    }

    public partial class ArenaApp
    {
        /// The Duelist's rapier in its right hand, as the clip has it at `t`.
        internal void CzRapier(int id, float t, float alpha)
        {
            var v = new float[KtN]; for (int k = 0; k < KtN; k++) v[k] = HqNow.Me.At(k, t, 0f); Vector3 d = KtTurn(v, KtWay(v[KtBlade], v[KtBlade + 1]) * 10f) - KtTurn(v, Vector3.zero); HqThing(id, HqHand(1, t, 2f), HqNow.Aim(t), 0.84f, 60f, () => { if (BmAb("Duelist")) BmHang("rapier", BmBone.Along(Vector3.zero, d, Mathf.Abs(d.normalized.z) > 0.9f ? Vector3.right : Vector3.forward)); }, alpha, 0f, CzLilac);
        }
        /// One great rib out of the floor: `k` how far up, `lean` how far in, `hot` the soul in its tip.
        internal void CzRib(int id, Vector3 at, float face, float s, float k, float lean, float hot) => HqThing(id, at, face, s, 46f, () => { if (!BmAb("PrisonRib")) return; BmHang("mound", BmBone.Root, 0f, 0.6f + 0.4f * Mathf.Min(1f, k)); var b = BmBone.Root.Turn(Vector3.zero, lean); b.O = new Vector3(0f, 0f, -34f * (1f - Mathf.Min(1.1f, k))); BmHang((id & 1) == 0 ? "rib" : "rib", (id & 1) == 0 ? b : b.Mirror()); bmHot = CzSoul; BmHang("tip", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, b.At(new Vector3(15.4f, (id & 1) == 0 ? 5f : -5f, 38.4f))), 0.5f, 0.35f + 0.75f * hot); bmHot = default(Rgba); }, 1f, 0f, CzBone.Mix(CzSoul, 0.35f));
        /// A skeleton's hand coming out of the floor round them, palm up: `up` how far, `curl` how far it has closed, `hot` the soul in its joints.
        internal void CzBoneHand(int id, Vector3 at, float up, float curl, float hot) => HqThing(id, at, 0f, 1f, 130f, () =>
        {
            msGloss = 0.35f; Vector3 Z = Vector3.forward; float sink = -110f * (1f - up); Rgba joint = CzBone.Mix(CzSoul, 0.25f + 0.6f * hot), dark = CzBone.Darkened(0.25f); for (int i = 0; i < 14; i++) { float g = i * 2.4f, r = 84f + 12f * EfNoise(i), s = 5f + 4f * HealMocks.Rnd(i * 3); MsBlob(new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 1f), Vector3.right, Vector3.up, Z, s * 1.2f, s, s * 0.8f * Mathf.Min(1f, up), new Rgba(0.2f, 0.21f, 0.25f)); }
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4; float g = thumb ? 2.75f : -1.28f + 0.72f * f, late = thumb ? 0.1f : 0.05f * f, c = Mathf.Clamp(curl - late * (1f - curl), 0f, 1.1f); Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), p = o * (thumb ? 70f : 74f) + Z * (sink + 2f); float e = (thumb ? 78f : 66f) + 26f * c; float[] len = thumb ? new[] { 34f, 28f, 0f } : new[] { 40f, 30f, 22f }, rad = { 6.6f, 5.4f, 4.3f };
                for (int k = 0; k < 3; k++) { if (len[k] <= 0f) break; float a = e * Mathf.Deg2Rad; Vector3 d = o * Mathf.Cos(a) + Z * Mathf.Sin(a), q = p + d * len[k], m = (p + q) * 0.5f; MsBlob(p, d, Vector3.Cross(Z, o), Vector3.Cross(d, Vector3.Cross(Z, o)), rad[k] * 1.25f, rad[k] * 1.45f, rad[k] * 1.3f, k == 0 ? dark : joint); MsLimb(p, m, rad[k] * 1.1f, rad[k] * 0.62f, CzBone, 10); MsLimb(m, q, rad[k] * 0.62f, rad[k] * 0.95f, CzBone, 10); p = q; e += (thumb ? 26f : 20f) + (thumb ? 46f : 50f) * c; if (k == 2 || thumb && k == 1) { float b = e * Mathf.Deg2Rad; Vector3 n = o * Mathf.Cos(b) + Z * Mathf.Sin(b); MsBlob(p, n, Vector3.Cross(Z, o), Vector3.Cross(n, Vector3.Cross(Z, o)), 4.4f, 4.8f, 4.4f, joint); MsSpike(p, p + n * 15f, 4f, new Rgba(0.28f, 0.26f, 0.22f), 8); } }
            }
        }, 1f, 0f, CzBone.Mix(CzSoul, 0.35f));
        /// A ring closing in over the floor.
        internal void CzWaveIn(Vector3 px, float a, float r, float life, Rgba col, bool glow) { if (a < 0f || a >= life) return; float u = a / life, q = r * (1f - KnUp(u)) + 6f; V2 c = Hq2(LkAt(px)); EfBegin(c, 4f); EfWave(c, q, 15f * (1f - u) + 3f, col.WithAlpha((glow ? 0.35f : 0.85f) * Mathf.Sin(MathX.Pi * Mathf.Min(1f, u + 0.2f)))); EfEnd(); }
        /// Lost souls going up out of a place.
        internal void CzSouls(Vector3 px, float t, float r, float k, bool glow) { for (int i = 0; i < 8; i++) { float u = Mathf.Repeat(t * 0.8f + HealMocks.Rnd(i * 3), 1f), g = i * 2.4f; Vector3 p = px + new Vector3(Mathf.Cos(g) * r * (0.4f + 0.6f * HealMocks.Rnd(i)), Mathf.Sin(g) * r * (0.4f + 0.6f * HealMocks.Rnd(i)), 10f + 80f * u); float al = Mathf.Sin(u * MathX.Pi) * k; if (glow) HqGlow(p, 7f, CzSoul, 0.4f * al, true); else HqStreak(p - new Vector3(4f * Mathf.Sin(u * 9f + i), 0f, 17f), p, 5f, CzSoul, 0.7f * al); } }
        /// The Herald's rod, its foot at `at`, standing along `up`.
        internal void CzRod(int id, Vector3 at, Vector3 up, float s, float t) { if (s < 0.04f) return; HqThing(id, at, 0f, s, 52f, () => { if (!BmAb("StormRod")) return; Vector3 z = up.normalized; var b = BmBone.Along(Vector3.zero, Vector3.Cross(Mathf.Abs(z.y) > 0.9f ? Vector3.right : Vector3.up, z), z); BmHang("body", b); var orb = b; orb.O = b.At(new Vector3(0f, 0f, 37.4f)); BmHang("orb", orb, 0f, 1f + 0.16f * Mathf.Sin(t * 19f)); }, 1f, 0f, CzVolt); }
        /// Lightning strung between two rods; `wall`: a whole curtain of it.
        internal void CzFence(Vector3 a, Vector3 b, float high, float k, bool wall, int seed, bool glow)
        {
            Vector3 z = Vector3.forward; if (glow) { for (int i = 1; i < 6; i++) HqGlow(Vector3.Lerp(a, b, i / 6f) + z * high * 0.5f, wall ? 12f : 8f, CzVolt, 0.16f * k, true); return; }
            if (wall) { EfAir(20f); const int n = 26; for (int i = 0; i <= n; i++) { Vector3 p = LkAt(Vector3.Lerp(a, b, i / (float)n)); float w = (b - a).magnitude / n * 0.62f, top = high * (0.86f + 0.16f * Mathf.Sin(i * 1.3f + LkReal * 11f)); EfStick(p + z * 1f, p + z * top, w, w, CzVolt.WithAlpha(0.3f * k), CzViolet.WithAlpha(0.05f * k)); if ((i + (int)(LkReal * 20f)) % 5 == 0) EfStick(p + z * 1f, p + z * top * 1.1f, 1.8f, 0.5f, Rgba.White.WithAlpha(0.8f * k), CzVolt.WithAlpha(0f)); } EfEnd(); }
            int rows = wall ? 2 : 3; for (int r = 0; r < rows; r++) { Vector3 up = z * (high * (r + 0.35f) / rows); Vector3 mid = Vector3.Lerp(a, b, 0.5f); HqZap(a + up, mid + up, (r == rows - 1 ? 2.4f : 1.5f), k * (r % 2 == 0 ? 1f : 0.75f), r % 2 == 0 ? CzVolt : CzViolet, seed + r * 2, false, wall ? 6f : 4f); HqZap(mid + up, b + up, (r == rows - 1 ? 2.4f : 1.5f), k * (r % 2 == 0 ? 1f : 0.75f), r % 2 == 0 ? CzVolt : CzViolet, seed + r * 2 + 1, false, wall ? 6f : 4f); }
        }
        /// Three corners of the floor lit.
        internal void CzTri(Vector3 a, Vector3 b, Vector3 c, Rgba col, float k) { V2 A = Hq2(LkAt(a)), B = Hq2(LkAt(b)), C = Hq2(LkAt(c)); EfBegin((A + B + C) * 0.33333f, 2f); EfDown(); Tri3(A, B, C, col.WithAlpha(k)); EfUp(); EfEnd(); }
        /// The Devourer's mouth open in the air: its rings of teeth turn against each other.
        internal void CzMaw(int id, Vector3 at, float s, float gape, float t) => HqThing(id, at, 0.5f, s, 46f, () => { if (!BmAb("Devourer")) return; var b = BmBone.Root.Turn(Vector3.zero, 0.05f * Mathf.Sin(t * 13f), 0f, 0.06f * Mathf.Sin(t * 9f)); BmHang("maw", b, 0f, 0.92f + 0.08f * gape); bmHot = CzBile; BmHang("throat", b, 0f, 1f); bmHot = default(Rgba); for (int i = 0; i < 3; i++) BmHang("teeth" + i, b.Turn(Vector3.zero, 0f, 0f, (i % 2 == 0 ? 5f : -6f) * t), 0.2f, gape * (1f + 0.05f * Mathf.Sin(t * 21f + i))); for (int i = 0; i < 6; i++) { float g = i * MathX.Tau / 6f; Vector3 o = new Vector3(0f, Mathf.Cos(g), Mathf.Sin(g)); MsSpike(o * 19f - Vector3.right * 5f, o * (27f + 2f * Mathf.Sin(t * 9f + i)) - Vector3.right * 15f, 3f, new Rgba(0.34f, 0.16f, 0.24f), 7); } }, 1f, 0f, CzBile);
        /// What it all comes back as.
        internal void CzBile_(int id, Vector3 at, float s, float t) => HqThing(id, at, 0f, s, 30f, () => { if (!BmAb("BileBall")) return; BmHang("ball", BmBone.Root.Turn(Vector3.zero, t * 11f, 0f, t * 3f), 0f, 1f + 0.07f * Mathf.Sin(t * 30f)); for (int i = 0; i < 5; i++) { float g = i * 1.3f + t * 9f; BmHang("drip", BmBone.Root.Turn(Vector3.zero, 0f, g * 0.1f, 0f, new Vector3(-12f - 4f * i, 4f * Mathf.Cos(g), 4f * Mathf.Sin(g))), 0f, 1.2f - 0.16f * i); } }, 1f, 0f, CzBile);
        /// Air drawn into `px` from ahead and round about.
        internal void CzSuck(Vector3 px, float k, float r, Rgba col, bool glow) { if (k < 0.03f || glow) return; for (int i = 0; i < 30; i++) { float u = Mathf.Repeat(LkReal * 2.1f + HealMocks.Rnd(i * 3), 1f), g = (HealMocks.Rnd(i * 5) - 0.5f) * 3.2f, q = r * (1f - u * u), tw = 1.3f * u; Func<float, Vector3> at = w => { float d = r * (1f - w * w); return px + new Vector3(Mathf.Cos(g) * d, Mathf.Sin(g) * d * (0.9f - 0.3f * w) + 16f * (1f - w) * Mathf.Sin(7f * w + i), (HealMocks.Rnd(i * 7) - 0.4f) * 30f * (1f - w)); }; HqStreak(at(Mathf.Max(0f, u - 0.16f)), at(u), 4.4f, i % 3 == 0 ? col : HqWhite, 0.62f * k * Mathf.Sin(u * MathX.Pi)); } }
        /// It bursting over the floor.
        internal void CzSplash(Vector3 px, float a, float r, bool glow) { if (a < 0f) return; HqSlam(px, r, a, CzBile, 97, glow); HqFlash(px + new Vector3(0f, 0f, 18f), a, 56f, new Vector3(0f, 0.4f, 0.9f), CzBile, glow); HqCloud(px, a, r * 0.8f, CzBile, 7, glow); if (glow) return; float al = 1f - Mathf.Clamp01((a - 0.5f) / 0.6f); V2 c = Hq2(LkAt(px)); EfBegin(c, 2f); EfDown(); for (int i = 0; i < 15; i++) { float g = i * 2.4f, d = r * (i == 0 ? 0f : 0.3f + 0.6f * HealMocks.Rnd(i * 3)) * KnUp(Mathf.Min(1f, a / 0.16f)), s = (i == 0 ? 30f : 5f + 11f * HealMocks.Rnd(i * 5)) * Mathf.Min(1f, a / 0.1f); Circle(c + V2.FromAngle(g) * d, s, CzBile.Mix(HqInk, 0.35f).WithAlpha(0.8f * al), 20); Circle(c + V2.FromAngle(g) * d + new V2(-s * 0.2f, -s * 0.2f), s * 0.6f, CzBile.WithAlpha(0.7f * al), 16); } EfUp(); EfEnd(); HqSparks(px + new Vector3(0f, 0f, 10f), a, 0.7f, 30, 190f, 210f, CzBile, 5, 0f, MathX.Pi, 4f); }
        /// Its belly, as round as what it has swallowed: `k` how full.
        internal void CzBelly(int id, Vector3 at, float r, float k, float t, float wobble) => HqThing(id, at, 0f, 1f, 50f, () => { msGloss = 0.3f; float w = 0.07f * wobble * Mathf.Sin(t * 24f), R = r * (1f + 0.5f * w); Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward, c = new Vector3(2f + R * 0.72f, R * 0.45f, Mathf.Max(R * 0.9f, 13f)); Rgba skin = new Rgba(0.33f, 0.4f, 0.2f), lit = skin.Mix(CzBile, 0.55f * k); MsBlob(c, X, Y, Z, R * (1f - w), R * (1f + w) * 1.02f, R * 0.96f, lit); MsHoop2(c - Z * R * 0.2f, Z, R * 1.0f, 1.7f, new Rgba(0.16f, 0.13f, 0.1f), 22); MsBox(c - Z * R * 0.2f + X * R * 1.02f, X, Y, Z, new Vector3(1.4f, 3.6f, 3f), 0.5f, CzBrass); for (int i = 0; i < 3; i++) MsBlob(c + (X * 0.9f + Z * (0.18f + 0.3f * i)).normalized * R * 0.99f, X, Y, Z, 1.5f, 1.5f, 1.5f, HqIron); }, 1f, 0f, CzBile);
        /// A black sun and its ring of fire.
        internal void CzBlackSun(Vector3 px, float r, float t, float k, bool glow)
        {
            if (r < 1f || k < 0.03f) return; Vector3 p = LkAt(px); EfBegin(Hq2(p), p.z); if (glow) { for (int i = 0; i < 14; i++) { Vector3 q = p + RoFace(i * MathX.Tau / 14f) * r * 1.5f; EfPuff(Hq2(q), q.z, r * 0.52f, (i % 2 == 0 ? CzCrimson : CzLava).WithAlpha(0.3f * k)); } EfEnd(); return; }
            for (int j = 0; j < 2; j++) for (int i = 0; i < 20; i++) { float g = i * MathX.Tau / 20f + (j == 0 ? 0.35f : -0.25f) * t + 0.16f * j, l = r * (1.3f + (j == 0 ? 0.75f : 0.35f) * HealMocks.Rnd(i * 3 + j) + 0.14f * Mathf.Sin(t * 9f + i * 2f)); Vector3 d = RoFace(g), d1 = RoFace(g + 0.24f); EfStick(p + d * r * 0.95f, p + d1 * l, r * 0.26f, 0.3f, (j == 0 ? CzCrimson : CzLava).WithAlpha(0.8f * k), CzCrimson.WithAlpha(0f)); }
            RoDisc(p, r * 1.15f, HqPale.WithAlpha(k), HqPale.WithAlpha(k), CzLava.WithAlpha(k)); RoDisc(p, r * 1.03f, CzNight, CzNight, CzNight); EfBall(Hq2(p + RoFace(0.8f) * r * 1.07f), (p + RoFace(0.8f) * r * 1.07f).z, r * 0.1f * (1f + 0.3f * Mathf.Sin(t * 7f)), Rgba.White.WithAlpha(k), 10); EfEnd();
        }
        /// A shade standing off it like smoke, its rim lit.
        internal void CzAura(Vector3 px, float k, float t, Rgba col, bool glow) { V2 c = Hq2(LkAt(px)); EfBegin(c, 20f); if (glow) { EfPuff(c, 20f, 20f, col.WithAlpha(0.22f * k)); EfEnd(); return; } for (int i = 0; i < 16; i++) { float u = Mathf.Repeat(t * 1.3f + HealMocks.Rnd(i * 3), 1f), g = i * 2.4f, r = 12f + 5f * u; Vector3 p = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, 6f + 50f * u); EfStick(p, p + new Vector3(-5f * u, 0f, 15f), 4.4f * (1f - u), 0.4f, (i % 4 == 0 ? col : CzNight).WithAlpha(0.75f * k * Mathf.Sin(u * MathX.Pi)), CzNight.WithAlpha(0f)); } EfEnd(); }
        /// Somebody who has lost it: a question mark.
        internal void CzAsk(Vector3 px, float a, float life, bool glow) { if (glow || a < 0f || a > life) return; float s = Mathf.Min(1.1f, 1f - Mathf.Exp(-a * 14f) * Mathf.Cos(a * 26f)), al = 1f - Mathf.Clamp01((a - life + 0.2f) / 0.2f); Vector3 c = LkAt(px) + new Vector3(0f, 0f, 2f * Mathf.Sin(a * 6f)), R = RoFace(0f), U = RoFace(MathX.Pi * 0.5f); float[] q = { -4.6f, 4.5f, -3.6f, 8.2f, 0f, 9.8f, 3.8f, 8.4f, 4.6f, 5f, 2.6f, 1.8f, 0.2f, -0.6f, 0f, -3.6f }; EfBegin(Hq2(c), c.z); for (int pass = 0; pass < 2; pass++) { Rgba col = pass == 0 ? HqInk.WithAlpha(0.8f * al) : HqYellow.WithAlpha(al); float w = pass == 0 ? 6.4f : 3.6f; for (int i = 0; i + 3 < q.Length; i += 2) EfStick(c + (R * q[i] + U * q[i + 1]) * s, c + (R * q[i + 2] + U * q[i + 3]) * s, w * s, w * s, col, col); EfBall(Hq2(c - U * 8f * s), (c - U * 8f * s).z, w * 0.62f * s, col, 9); } EfEnd(); }
        /// A cloak of night round it, hood up, two eyes in it; `run` how it streams behind.
        internal void CzCloak(int id, Vector3 at, float face, float k, float t, float run) => HqThing(id, at, face, 1f, 56f, () =>
        {
            msGloss = 0.15f; Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; Rgba cloth = new Rgba(0.1f, 0.07f, 0.2f), lining = new Rgba(0.3f, 0.16f, 0.5f); const int n = 15; for (int i = 0; i < n; i++) { float g = 0.62f + (MathX.Tau - 1.24f) * i / (n - 1f), back = 0.5f - 0.5f * Mathf.Cos(g); Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), a = o * 6.5f + Z * 31f - X * 2f, b = o * (12f + 2f * k) * k + Z * 17f - X * (3f + 9f * run * back), c = o * (17f + 1.6f * Mathf.Sin(t * 7f + i * 1.7f)) * k + Z * (2.5f + 7f * run * back + 1.4f * Mathf.Sin(t * 9f + i)) - X * (4f + 30f * run * back); MsLimb(a, b, 2.6f, 3.9f, i % 4 == 2 ? cloth.Mix(lining, 0.4f) : cloth, 7); MsLimb(b, c, 3.9f, 3.2f, cloth, 7); MsSpike(c, c - Z * 2f + o * 3f - X * 7f * run * back, 3.2f, lining, 6); }
            MsBlob(new Vector3(-1.4f, 0f, 37f), X, Y, Z, 8.8f * k, 8.2f * k, 8.8f * k, cloth); MsSpike(new Vector3(-5f, 0f, 41f), new Vector3(-16f - 5f * run, 0f, 43f + 3f * (1f - run)), 5f * k, cloth, 8); MsBlob(new Vector3(3.4f, 0f, 36.4f), X, Y, Z, 5f * k, 5.6f * k, 6.2f * k, CzNight); for (int s = -1; s <= 1; s += 2) MsBlob(new Vector3(8.2f, s * 2.4f, 37.4f), X, Y, Z, 0.9f, 1.5f, 0.9f, CzLilac.Mix(Rgba.White, 0.5f)); MsBlob(new Vector3(7f, 0f, 29f), X, Y, Z, 1.8f, 1.8f, 1.8f, CzLilac);
        }, 1f, 0f, CzViolet);
        /// The dark coming off it as it goes.
        internal void CzWisps(Func<float, Vector3> way, float t) { for (int i = 0; i < 9; i++) { float q = Mathf.Floor(t / 0.05f) * 0.05f - i * 0.05f, a = t - q; if (a > 0.5f) continue; Vector3 p = LkAt(way(q)); EfBegin(Hq2(p), 8f); EfPuff(Hq2(p) + new V2(0f, 8f * EfNoise((int)(q * 100f))), 8f + 20f * a, 9f + 14f * a, (i % 3 == 0 ? CzViolet : CzNight).WithAlpha(0.5f * (1f - a / 0.5f))); EfEnd(); } }
        /// A thin moon over it.
        internal void CzCrescent(Vector3 px, float r, bool glow) { if (r < 1f) return; Vector3 p = LkAt(px); EfBegin(Hq2(p), p.z); if (glow) { EfPuff(Hq2(p), p.z, r * 1.7f, CzLilac.WithAlpha(0.3f)); EfEnd(); return; } Vector3 was = Vector3.zero; for (int i = 0; i <= 18; i++) { float u = i / 18f, g = 1.1f + 4.1f * u; Vector3 q = p + RoFace(g) * r; float w = r * 0.5f * Mathf.Sin(u * MathX.Pi) + 0.3f; if (i > 0) { EfStick(was, q, w, w, CzLilac, CzLilac); EfStick(was, q, w * 0.55f, w * 0.55f, Rgba.White, Rgba.White); } was = q; } EfEnd(); }
    }
}
