using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The five cards any class can find, reworked (ShotCardMock.cs; Docs/CardAbilityRework.md): Blink `livewire doors`, Overdrive `redhot sidearms`, Shockwave `quake thunderclap`, Starburst `pinwheel pocketstar`, Turret `suitcase gundog`.
namespace Arena
{
    public static partial class HealMocks
    {
        static HealMock CardPlain(string id)
        {
            switch (id) { case "livewire": return LiveWire(); case "doors": return Doors(); case "redhot": return RedHot(); case "sidearms": return SideArms(); case "quake": return Quake(); case "thunderclap": return Thunderclap(); case "pinwheel": return Pinwheel(); case "pocketstar": return PocketStar(); case "suitcase": return Suitcase(); case "gundog": return GunDog(); }
            return null;
        }

        // --- Blink ------------------------------------------------------------------------------------------------------------------

        static HealMock LiveWire()
        {
            var h = Stage(2.3f, 3.1f, 100f); var m = h.M; const float Go = 0.36f, In_ = 0.56f; Vector3 end = V(214f, 8f); h.Hue = ArenaApp.CzVolt; h.Hue2 = ArenaApp.HqWhite; h.Gun = t => t < 0.1f || t > 0.98f; h.Gone = t => On(t, Go, In_);
            m.Base = t => t < In_ ? V(0f, 0f) : end; h.Aim = t => t < In_ ? 0f : Mathf.Lerp(0f, -MathX.Pi, S(t, 0.84f, 1.02f)); h.Red = (k, t) => 1.3f * S(t, 0.08f, Go) * (t < 0.5f ? 1f : 1f - S(t, In_, 1.2f));
            h.Me = P("0 " + Armed, ".1 g 0;h 6 13 26;l 6 -13 26;n 10;c 6;w 0", ".3 h 2 7 24;l 2 -7 24;n 34;c 13;u 0", Go + " h 4 5 40;l 4 -5 40;n 10;c 2;u 8", In_ + " h 20 7 4;l -12 -18 36;n 44;c 15;u 0;w -20;R -10 10 0;L 10 -9 0", ".76 h 20 7 4;l -12 -18 36;n 42;c 14;w -18", "1.0 " + Armed + ";g 1");
            Foes(h, 84f, -40f, 118f, 4f, 92f, 50f, 146f, -62f, 150f, 66f); h.FoeAim = (k, t) => Mathf.Lerp(MathX.Pi, 0f, S(t, 1.16f + 0.05f * k, 1.34f + 0.05f * k));
            h.Fire(0, 1, 1.12f, 2.3f, 0.15f); h.Fire(0, 4, 1.19f, 2.3f, 0.3f); Beat(h, Go, 0.03f, 3f); Beat(h, In_, 0.07f, 7f);
            var shots = Volley(9, V(0f, 0f), 130f, 210f, 0f, 1.1f, 5); Vector3[] kinks = { V(0f, 0f, 24f), V(46f, -24f, 46f), V(88f, 24f, 18f), V(124f, -26f, 52f), V(168f, 34f, 20f), V(214f, 8f, 20f) };
            Func<float, Vector3> way = u => { float x = Mathf.Clamp01(u) * 5f; int i = Mathf.Min(4, (int)x); return Vector3.Lerp(kinks[i], kinks[i + 1], x - i); };
            m.Say = Say(0f, "Gather", Go, "You are the lightning", In_, "Struck down behind them", 1.1f, "");
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, ch = S(t, 0.06f, Go); DrawShots(app, shots, t, glow, ArenaApp.CzVolt);
                if (t < Go) { app.HqGlow(V(0f, 0f, 24f), 34f * ch, ArenaApp.CzVolt, 0.5f * ch, glow); if (!glow) app.HqCrackle(V(0f, 0f, 24f), 20f + 8f * ch, ch, ArenaApp.CzVolt, 3, false); if (!glow) for (int i = 0; i < 5; i++) { float g = MathX.Tau * Rnd(i * 7 + (int)(ArenaApp.LkReal * 20f)); app.HqZap(V(0f, 0f, 24f), Polar(g, 46f * ch, 1f), 2.2f, ch, ArenaApp.CzVolt, 10 + i, glow); } }
                float a = ArenaApp.Age(Go), fade = t < In_ ? 1f : 1f - L(t, In_, In_ + 0.42f);
                if (a >= 0f && fade > 0f) { float head = L(t, Go, In_); for (int i = 0; i < 5; i++) { float u = Mathf.Clamp01(head * 5f - i); if (u <= 0f) break; Vector3 b = Vector3.Lerp(kinks[i], kinks[i + 1], u); app.HqZap(kinks[i], b, (glow ? 2.2f : 5.5f) * fade, fade * (glow ? 0.55f : 1f), ArenaApp.CzVolt, 30 + i, glow, 7f); if (!glow) app.HqZap(kinks[i], b, 4f * fade, fade * 0.9f, ArenaApp.CzViolet, 50 + i, false, 17f); if (!glow && u >= 1f) app.HqSparks(b, t - (Go + (i + 1) * (In_ - Go) / 5f), 0.4f, 9, 120f, 90f, ArenaApp.CzVolt, 60 + i); } if (t < In_) { app.HqGlow(way(head), 20f, ArenaApp.CzVolt, 0.8f, glow); if (!glow) app.HqCrackle(way(head), 16f, 1f, ArenaApp.HqWhite, 7, false); } }
                app.HqSlam(V(0f, 0f), 46f, a, ArenaApp.CzVolt, 11, glow, false); float b0 = ArenaApp.Age(In_); app.HqSlam(end, 84f, b0, ArenaApp.CzVolt, 17, glow);
                if (b0 >= 0f && b0 < 0.34f) { float k = 1f - b0 / 0.34f; app.HqZap(end + V(-16f, 0f, 190f), end + V(0f, 0f, 6f), (glow ? 3f : 7.5f) * k, k * (glow ? 0.6f : 1f), ArenaApp.CzVolt, 91, glow, 12f); if (!glow) for (int i = 0; i < 8; i++) { float g = i * MathX.Tau / 8f + 0.3f * Rnd(i); app.HqZap(end + V(0f, 0f, 3f), end + Polar(g, 74f, 2f), 2.8f, k, ArenaApp.CzVolt, 70 + i, false, 10f); } }
                if (!glow && b0 > 0f && b0 < 0.9f) app.HqCrackle(end + V(0f, 0f, 24f), 19f, 1f - b0 / 0.9f, ArenaApp.CzVolt, 5, false); if (!glow) app.HqSmoke(V(0f, 0f, 4f), a, 9);
            };
            return h;
        }

        static HealMock Doors()
        {
            var h = Stage(2.3f, 3.1f, 100f); var m = h.M; const float Kick = 0.24f, Dive = 0.44f, Mid = 0.6f, Land = 0.86f, Shut = 0.98f; h.Hue = ArenaApp.CzViolet; h.Gun = t => t < 0.08f || t > 1.14f; Vector3 d0 = V(34f, 0f), d1 = V(196f, 6f);
            m.Base = t => t < Mid ? V(40f * S(t, 0.36f, Mid), 0f) : V(Mathf.Lerp(192f, 246f, Out(t, Mid, 1.02f)), 6f); h.Aim = t => Mathf.Lerp(0f, -MathX.Pi, S(t, 1.0f, 1.18f)); h.Gone = t => On(t, Mid - 0.03f, Mid + 0.01f);
            h.Me = P("0 " + Armed, ".08 g 0;h 9 12 21;l 11 -10 23;w 0", "0.15 L 8 -4 18;R -9 7 0;n -14;c 3;h 2 15 27;l 4 -15 27", Kick + " L 27 -3 24;n -24;c 4", ".36 L 9 -6 0;n 16;c 9;h -8 13 20;l -8 -13 20", Dive + " n 34;c 4;u 8;p 20;h 22 7 34;l 22 -7 34;R -14 7 6;L -12 -6 6", "0.56 u 20;p 74;h 27 5 40;l 27 -5 40;R -12 5 -2;L -11 -5 -2", "0.64 u 20;p 84", ".74 u 9;p 190;c 14;n 40;h 12 7 16;l 12 -7 16;R 2 7 6;L 2 -7 6", Land + " u 0;p 346;c 15;n 34", ".94 p 360;c 9;n 20;R -8 9 0;L 9 -8 0", "1.16 " + Armed.Replace("p 0", "p 360"));
            Foes(h, 92f, -52f, 116f, 2f, 96f, 56f, 148f, -66f, 146f, 62f); h.FoeAim = (k, t) => Mathf.Lerp(MathX.Pi, 0f, S(t, 1.3f + 0.05f * k, 1.48f + 0.05f * k)); h.Fire(0, 1, 1.24f, 2.3f, 0.15f); h.Fire(0, 4, 1.31f, 2.3f, 0.3f);
            Beat(h, Kick, 0.05f, 4f); Beat(h, Shut, 0.05f, 5f); var shots = Volley(8, V(0f, 0f), 120f, 200f, 0f, 1.1f, 9); for (int i = 0; i < shots.Count; i++) { var s = shots[i]; float hit = (s.A.x - 42f) / -s.D.x; if (Mathf.Abs(s.At(hit).y) < 26f && hit < Shut && hit > Kick) s.End = hit; shots[i] = s; }
            m.Say = Say(0f, "", 0.14f, "Kick a door open", Dive, "In one, out the other", Shut, "Slam", 1.2f, "");
            h.Solids = app => { float t = ArenaApp.LkT; if (t < Kick - 0.1f || t > Shut) return; float up = Spring(t, Kick - 0.1f, 13f), open = Mathf.Min(Out(t, Kick, Kick + 0.14f), 1f - In(t, Shut - 0.12f, Shut)); app.CzDoor(1, d0, -0.55f, up, open); app.CzDoor(2, d1, MathX.Pi + 0.55f, Spring(t, Kick, 13f), open); };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; DrawShots(app, shots, t, glow, ArenaApp.CzViolet); app.HqFlash(d0 + V(-4f, 0f, 24f), ArenaApp.Age(Kick), 20f, V(1f, 0f), ArenaApp.CzLilac, glow);
                if (On(t, Kick, Shut)) { float o = Mathf.Min(Out(t, Kick, Kick + 0.14f), 1f - In(t, Shut - 0.12f, Shut)); foreach (var d in new[] { d0, d1 }) { float way = d.x > 100f ? 1f : -1f; app.HqGlow(d + V(0f, 0f, 28f), 34f * o, ArenaApp.CzViolet, 0.6f * o, glow); app.CzSpill(d, way, o, glow); } if (!glow && t > Mid) app.HqStreak(d1 + V(0f, 0f, 26f), m.Base(t) + V(0f, 0f, 24f), 16f, ArenaApp.CzLilac, 0.5f * (1f - L(t, Mid, 0.9f))); }
                for (int i = 0; i < 2; i++) { Vector3 d = i == 0 ? d0 : d1; float a = ArenaApp.Age(Shut); app.HqFlash(d + V(0f, 0f, 28f), a, 30f, V(1f, 0f), ArenaApp.CzViolet, glow); if (!glow) { app.CzShards(d + V(0f, 0f, 28f), a, 15, 60f, ArenaApp.CzLilac, 20 + i * 9); app.HqSparks(d + V(0f, 0f, 30f), a, 0.5f, 14, 120f, 110f, ArenaApp.CzViolet, 5 + i); } }
                app.HqPuff(V(222f, 6f), ArenaApp.Age(Land - 0.06f), 30f, 4, glow);
            };
            return h;
        }

        // --- Overdrive --------------------------------------------------------------------------------------------------------------

        static void Spree(HealMock h, float from, float to, float every, bool both) { int[] order = { 1, 1, 1, 0, 0, 0, 2, 2, 2, 2, 1, 1, 3, 3, 3, 4, 4, 4, 2, 2 }; int i = 0; for (float t = from; t <= to; t += every, i++) h.Fires.Add(new HealMock.Shot_ { Who = 0, Foe = order[i / 2 % order.Length], T = t }); }
        static Func<float, float> Follow(HealMock h) => t => { float want = 0f, w = 0f; foreach (var f in h.Fires) { float k = Mathf.Exp(-Mathf.Pow((t - f.T) / 0.09f, 2f)); Vector3 p = h.M.Foes[f.Foe].Stand - h.M.Base(t); want += Mathf.Atan2(p.y, p.x) * k; w += k; } return w < 0.01f ? 0f : want / Mathf.Max(w, 0.35f); };

        static HealMock RedHot()
        {
            var h = Stage(3.2f, 3.3f, 74f, -12f); var m = h.M; float[] rack = { 0.3f, 0.5f, 0.7f }; const float Go = 0.92f, End = 2.84f; h.Hue = ArenaApp.CzLava; h.Hue2 = ArenaApp.HqPale;
            h.Me = P("0 " + Armed, ".2 h 8 9 34;b 0 26;g 0;l 19 1 42;n -6;c 2;w 4;R -11 9 0;L 9 -9 0", ".3 l 6 2 36;n 4", ".4 l 19 1 43;n -7", ".5 l 6 2 36;n 6", ".6 l 19 1 44;n -9", ".7 l 5 2 36;n 9;c 5", ".8 h 7 9 30;b 0 10;l 16 -3 32;n 0", Go + " h 11 8 26;b 0 0;g 1;n 17;c 9;w 12;R -15 11 0;L 12 -10 0", "1.9 n 14;c 8", End + " n 15;c 8;b 0 0;h 11 8 26;g 1", "3.0 h 8 9 33;b 0 44;g 0;l 11 -10 24;n -6;c 3", "3.2 h 8 9 33;b 0 44");
            Foes(h, 150f, -56f, 176f, -10f, 156f, 44f, 206f, -40f, 204f, 26f); foreach (var f in m.Foes) f.Struck.Clear(); h.Fire(0, 1, 0.02f, 0.14f, 0.12f); Spree(h, Go, End, 0.05f, false); h.Aim = Follow(h); var hits = h.Fires.Where(f => f.T >= Go).ToList();
            foreach (var f in hits) { m.Foes[f.Foe].Struck.Add(f.T + 0.13f); Beat(h, f.T, 0f, 1.6f); } foreach (float r in rack) Beat(h, r, 0.02f, 3f); Beat(h, Go, 0.04f, 6f); for (int i = 0; i < 5; i++) { var last = hits.Where(f => f.Foe == i).Select(f => f.T).DefaultIfEmpty(0f).Max(); if (last > 0f) m.Knock(m.Foes[i], last + 0.14f, V(34f, m.Foes[i].Stand.y * 0.15f), 26f, 0.4f, 0.8f); }
            Func<float, float> heat = t => (S(t, 0.28f, 0.34f) + S(t, 0.48f, 0.54f) + S(t, 0.68f, 0.74f)) / 3f * (1f - 0.55f * S(t, End, 3.2f)); h.Red = (k, t) => 0.55f * heat(t) * (1f - S(t, End, 3.1f));
            m.Say = Say(0f, "", 0.24f, "Rack it. Rack it. Rack it.", Go, "Twice the fire, red hot", End, "Let it smoke"); h.Held = (app, v, r, l) => app.CzHeat(v, r, heat(ArenaApp.LkT));
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; Vector3 muz = ArenaApp.HqHand(1, t, 24f), grip = ArenaApp.HqHand(1, t, 12f); foreach (float r in rack) { app.HqFlash(grip, ArenaApp.Age(r), 13f + 12f * (r - 0.2f), V(0f, 1f, 0.3f), ArenaApp.CzLava, glow); if (!glow) app.HqSparks(grip, ArenaApp.Age(r), 0.4f, 10, 90f, 120f, ArenaApp.CzLava, (int)(r * 90f)); }
                app.HqPower(V(0f, 0f), ArenaApp.Age(Go), 5, glow); app.HqFlames(V(0f, 0f), heat(t) * S(t, 0.7f, Go) * (1f - S(t, End, 3.1f)) * (glow ? 0.15f : 0.5f), 8, glow); app.HqGlow(muz, 10f * heat(t), ArenaApp.CzLava, 0.5f * heat(t), glow);
                foreach (var f in hits) { float a = t - f.T; if (a >= 0f && a < 0.07f) app.CzMuzzle(ArenaApp.HqHand(1, f.T, 26f), h.Aim(f.T), 1f - a / 0.07f, (int)(f.T * 300f), ArenaApp.CzLava, glow); }
                if (glow) return; app.CzCases(q => ArenaApp.HqHand(1, q, 8f), 1f, Go, End, 0.05f); app.HqSmoke(muz + V(0f, 0f, 2f), ArenaApp.Age(End), 2); app.HqSmoke(grip + V(0f, 0f, 4f), ArenaApp.Age(End + 0.05f), 8);
            };
            return h;
        }

        static HealMock SideArms()
        {
            var h = Stage(3.1f, 3.3f, 74f, -12f); var m = h.M; const float Out_ = 0.42f, Go = 0.78f, End = 2.8f; h.Hue = ArenaApp.CzVolt;
            h.Me = P("0 " + Armed, ".16 g 0;h 4 9 27;l 4 -9 27;n 26;c 9;w 0;b 0 20", ".3 n 32;c 11;h 4 7 25;l 4 -7 25", Out_ + " h 4 24 40;l 4 -24 40;n -20;c 0;b 60 20", ".6 h 5 22 38;l 5 -22 38;n -12;c 2", Go + " " + Armed, End + " n 12;c 6;g 1", "3.0 n 2;c 3;b -4 20");
            Foes(h, 150f, -56f, 176f, -10f, 156f, 44f, 206f, -40f, 204f, 26f); h.Fire(0, 1, 0.02f, 0.05f, 0.12f); Spree(h, Go, End, 0.11f, true); h.Aim = Follow(h); var mine = h.Fires.Where(f => f.T >= Go).ToList(); var side = new List<Vector3>(); int n = 0; for (float t = Go + 0.04f; t < End; t += 0.055f, n++) side.Add(V(t, n & 1, new[] { 3, 4, 0, 2, 1 }[n / 6 % 5]));
            foreach (var f in side) m.Foes[(int)f.z].Struck.Add(f.x + 0.13f); foreach (var f in mine) Beat(h, f.T, 0f, 1.4f); Beat(h, Out_, 0.06f, 5f); for (int i = 0; i < 5; i++) { var last = side.Where(f => (int)f.z == i).Select(f => f.x).DefaultIfEmpty(0f).Max(); if (last > 0f) m.Knock(m.Foes[i], last + 0.14f, V(34f, m.Foes[i].Stand.y * 0.15f), 26f, 0.4f, 0.8f); }
            Func<float, float> on = t => Spring(t, Out_, 11f) * (1f - S(t, End + 0.04f, End + 0.24f)); Func<float, int, float> aim = (t, s) => { float a = h.Aim(t), w = 0.3f; foreach (var f in side) if ((int)f.y == (s > 0 ? 1 : 0)) { float k = Mathf.Exp(-Mathf.Pow((t - f.x) / 0.08f, 2f)); Vector3 p = m.Foes[(int)f.z].Stand; a += Mathf.Atan2(p.y - s * 26f, p.x) * k; w += k; } return (a - h.Aim(t)) / w; };
            Func<float, int, float> kick = (t, s) => { float k = 0f; foreach (var f in side) if ((int)f.y == (s > 0 ? 1 : 0) && t >= f.x) k = Mathf.Max(k, Mathf.Exp(-(t - f.x) * 28f)); return k; };
            h.Solids = app => { float t = ArenaApp.LkT, o = on(t); if (o > 0.03f) app.HqThing(95, V(0f, 0f), h.Aim(t), 0.72f, 70f, () => { for (int s = -1; s <= 1; s += 2) app.CzSideGun(s, o, aim(t, s) - h.Aim(t), kick(t, s)); }, 1f, 0f, ArenaApp.HqWhite); };
            m.Say = Say(0f, "", 0.16f, "Two more arms", Go, "Two more guns: twice the fire", End, "");
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; Func<float, int, Vector3> muz = (q, s) => { float a = h.Aim(q); return V(Mathf.Cos(a) * 31f - Mathf.Sin(a) * s * 26f, Mathf.Sin(a) * 31f + Mathf.Cos(a) * s * 26f, 50f); };
                app.HqFlash(V(-4f, 0f, 36f), ArenaApp.Age(Out_), 34f, V(1f, 0f), ArenaApp.CzVolt, glow); app.CzWave(V(0f, 0f), ArenaApp.Age(Out_), 60f, 0.36f, 16f, ArenaApp.CzVolt, 1f, glow); if (!glow) app.HqSparks(V(-4f, 0f, 38f), ArenaApp.Age(Out_), 0.5f, 18, 130f, 120f, ArenaApp.CzVolt, 3);
                if (on(t) > 0.1f) for (int s = -1; s <= 1; s += 2) app.HqGlow(muz(t, s) - V(18f, 0f, 4f), 14f, ArenaApp.CzVolt, 0.2f * on(t), glow);
                foreach (var f in side) { int s = f.y > 0.5f ? 1 : -1; Vector3 a = muz(f.x, s), b = m.Foes[(int)f.z].At(f.x) + V(0f, 0f, 18f); app.HqTracer(a, b, f.x, ArenaApp.CzVolt, glow); float q = t - f.x; if (q >= 0f && q < 0.06f) app.CzMuzzle(a, Mathf.Atan2(b.y - a.y, b.x - a.x), 1f - q / 0.06f, (int)(f.x * 300f), ArenaApp.CzVolt, glow); float hit = q - (b - a).magnitude / 1100f; if (hit >= 0f && hit < 0.16f) app.HqFlash(b, hit, 9f, V(1f, 0f), ArenaApp.CzVolt, glow); }
                foreach (var f in mine) { float a = t - f.T; if (a >= 0f && a < 0.06f) app.CzMuzzle(ArenaApp.HqHand(1, f.T, 26f), h.Aim(f.T), 0.8f * (1f - a / 0.06f), (int)(f.T * 300f), ArenaApp.HqGold, glow); } if (!glow) app.CzCases(q => ArenaApp.HqHand(1, q, 8f), 1f, Go, End, 0.11f);
            };
            return h;
        }

        // --- Shockwave --------------------------------------------------------------------------------------------------------------

        static void Crowd(HealMock h) => Foes(h, 74f, -18f, 62f, 44f, 8f, 78f, -56f, 52f, -76f, -12f, -30f, -74f, 34f, -78f, 122f, 24f, 110f, -66f);

        static HealMock Quake()
        {
            var h = Stage(1.95f, 2.9f, 4f, -14f); var m = h.M; const float Hit_ = 0.66f, R = 176f; h.Gun = t => t < 0.08f || t > 1.5f; h.FoeAim = (k, t) => { Vector3 p = m.Foes[k].Stand; return Mathf.Atan2(-p.y, -p.x); };
            h.Me = P("0 " + Armed, ".08 g 0;h 9 12 21;l 11 -10 23;w 0", ".2 h -9 15 18;l -6 -15 20;n 30;c 14", ".3 h 4 14 46;l 8 -14 40;n -4;c -1;u 12", ".46 h -7 12 60;l 14 -12 42;n -26;c 4;u 50;w 22;R -14 7 14;L -4 -7 10", ".56 h -9 11 60;u 50;n -28;w 26", Hit_ + " h 19 3 1;l -13 -18 34;n 54;c 16;u 0;w -24;R -12 11 0;L 9 -12 0", "1.1 h 19 3 1;l -13 -18 34;n 52;c 16;w -22", "1.34 h 10 12 22;l 8 -12 24;n 12;c 6;w 0", "1.56 " + Armed);
            Crowd(h); Beat(h, 0.3f, 0f, 2f); Beat(h, Hit_, 0.12f, 14f); Func<float, float> front = a => R * (1f - Mathf.Pow(1f - Mathf.Clamp01(a / 0.5f), 2.2f)); m.Throw(Hit_ + 0.01f, V(14f, 0f), R, 96f, 62f, 0.62f, 0.8f); foreach (var f in m.Foes) { float d = f.Stand.magnitude; for (int i = 0; i < f.Blows.Count; i++) { var b = f.Blows[i]; b.T = Hit_ + 0.34f * Mathf.Pow(d / R, 1.5f); f.Blows[i] = b; } }
            var shots = new List<Shots_>(); for (int i = 0; i < 22; i++) { float g = i * 2.4f; shots.Add(new Shots_ { A = Polar(g, 150f + 60f * Rnd(i), 20f), D = Polar(g + MathX.Pi, 92f + 30f * Rnd(i * 5)) }); } for (int i = 0; i < shots.Count; i++) { var s = shots[i]; s.End = 99f; for (float a = 0f; a < 0.6f; a += 0.01f) if (s.At(Hit_ + a).magnitude < front(a)) { s.End = Hit_ + a; break; } shots[i] = s; }
            m.Say = Say(0f, "", 0.2f, "Up", Hit_, "The floor goes out from under them", 1.5f, "");
            h.Solids = app => { float a = ArenaApp.Age(Hit_); if (a < 0f || a > 0.95f) return; for (int k = 0; k < 4; k++) { float r = 34f + 40f * k, at = 0f; while (front(at) < r && at < 0.5f) at += 0.01f; float u = (a - at) / 0.36f; if (u > 0f && u < 1f) app.CzSlabs(60 + k, V(14f, 0f), r, Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.6f)) * (1f - 0.12f * k), 9 + 5 * k, 17f, ArenaApp.CzLava); } };
            m.Fx = (app, glow) => { float t = ArenaApp.LkT, a = ArenaApp.Age(Hit_); DrawShots(app, shots, t, glow, ArenaApp.HqGold); app.HqPuff(V(0f, 0f), ArenaApp.Age(0.28f), 34f, 3, glow); if (!glow && On(t, 0.56f, Hit_ + 0.06f)) app.HqStreak(V(-8f, 0f, 90f), ArenaApp.HqHand(1, t, 4f), 20f, ArenaApp.HqGold, 0.8f); app.HqSlam(V(14f, 0f), R, a, ArenaApp.CzLava, 31, glow); app.CzWave(V(14f, 0f), a - 0.05f, R * 0.8f, 0.5f, 26f, ArenaApp.HqGold, 0.8f, glow); if (!glow) { app.HqSparks(V(14f, 0f, 3f), a, 0.7f, 30, 190f, 190f, ArenaApp.CzLava, 9); for (int i = 0; i < 9; i++) app.HqPuff(m.Foes[i].Stand, a - 0.3f * m.Foes[i].Stand.magnitude / R, 20f, i * 7, false); } };
            return h;
        }

        static HealMock Thunderclap()
        {
            var h = Stage(1.9f, 2.9f, 4f, -14f); var m = h.M; const float Hit_ = 0.66f, R = 176f; h.Gun = t => t < 0.08f || t > 1.4f; h.FoeAim = (k, t) => { Vector3 p = m.Foes[k].Stand; return Mathf.Atan2(-p.y, -p.x); };
            h.Me = P("0 " + Armed, ".08 g 0;h 9 12 21;l 11 -10 23;w 0", ".26 h -6 27 38;l -6 -27 38;n -16;c 1;R -9 11 0;L 9 -10 0", ".56 h -12 27 44;l -12 -27 44;n -24;c 3;u 2", Hit_ + " h 22 1.5 32;l 22 -1.5 32;n 30;c 12;u 0", ".96 h 22 1.5 32;l 22 -1.5 32;n 28;c 11", "1.2 h 10 13 24;l 10 -13 24;n 6;c 4", "1.42 " + Armed);
            Crowd(h); Beat(h, Hit_, 0.14f, 12f); foreach (var f in m.Foes) { Vector3 d = f.Stand.normalized; f.Blows.Add(new LightMock.Blow { T = 0.3f, Dur = 0.36f, Go = -d * 12f }); m.Knock(f, Hit_ + 0.12f * f.Stand.magnitude / R, d * (150f - 0.5f * f.Stand.magnitude), 12f, 0.7f, 0.7f); }
            var shots = new List<Shots_>(); for (int i = 0; i < 26; i++) { float g = i * 2.4f; var s = new Shots_ { A = Polar(g, 160f + 70f * Rnd(i), 20f), D = Polar(g + MathX.Pi, 120f + 30f * Rnd(i * 5)) }; s.End = Hit_ + 0.16f * Mathf.Min(1f, s.At(Hit_).magnitude / R); shots.Add(s); }
            m.Say = Say(0f, "", 0.2f, "Breathe in", Hit_, "Clap", 1.4f, ""); Vector3 c = V(21f, 0f, 30f);
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, a = ArenaApp.Age(Hit_), ch = S(t, 0.2f, 0.58f); DrawShots(app, shots, t, glow, ArenaApp.CzVolt);
                if (t < Hit_ && ch > 0f) { if (!glow) for (int i = 0; i < 26; i++) { float u = Mathf.Repeat(ArenaApp.LkReal * 1.9f + Rnd(i * 3), 1f), g = i * 2.4f + 0.7f * u, r = Mathf.Lerp(150f, 24f, u * u); app.HqStreak(Polar(g - 0.1f, r + 26f * u + 8f, 10f + 30f * Rnd(i * 5)), Polar(g, r, 12f + 28f * Rnd(i * 5)), 3.4f, ArenaApp.HqWhite, 0.55f * ch * Mathf.Sin(u * MathX.Pi)); } for (int s = -1; s <= 1; s += 2) { app.HqGlow(ArenaApp.HqHand(s, t, 4f), 9f * ch, ArenaApp.CzVolt, 0.7f * ch, glow); if (!glow) app.HqCrackle(ArenaApp.HqHand(s, t, 4f), 8f, ch, ArenaApp.CzVolt, 4 + s, false); } }
                app.HqClap(c, V(1f, 0f), a, 1.25f, glow, ArenaApp.CzVolt); if (a < 0f) return; app.CzDome(V(0f, 0f), a, R, 0.46f, ArenaApp.CzVolt, glow); app.CzWave(V(0f, 0f), a, R, 0.4f, 46f, ArenaApp.CzVolt, 1f, glow); app.CzWave(V(0f, 0f), a - 0.07f, R * 0.8f, 0.42f, 26f, ArenaApp.HqWhite, 0.8f, glow); app.HqSlam(V(0f, 0f), R * 0.8f, a, ArenaApp.CzVolt, 4, glow, false);
                if (!glow) for (int i = 0; i < 18; i++) { float g = i * MathX.Tau / 18f + 0.2f * Rnd(i), q = Out(a, 0f, 0.5f) * R * 0.95f; app.HqStreak(Polar(g, q * 0.66f, 9f), Polar(g, q, 9f), 5f, ArenaApp.HqWhite, 0.7f * (1f - L(a, 0.1f, 0.5f))); }
            };
            return h;
        }

        // --- Starburst --------------------------------------------------------------------------------------------------------------

        static HealMock Pinwheel()
        {
            var h = Stage(2.05f, 2.9f, 4f, -16f); var m = h.M; const float A0 = 0.36f, A1 = 1.16f; h.Hue = ArenaApp.CzLilac; h.Gun = t => t < 1.9f || true; h.FoeAim = (k, t) => { Vector3 p = m.Foes[k].Stand; return Mathf.Atan2(-p.y, -p.x); };
            h.Me = P("0 " + Armed, ".18 g 0;h 6 18 20;l 4 -18 22;n 24;c 13;w -30;b 20 0", ".34 h 5 24 31;l 5 -24 31;n 0;c 0;w 0;u 20;b 78 2;y 0;R -5 6 4;L 5 -6 9", "0.5 u 30;y 200", "1.0 u 30;y 950;h 5 25 31;l 5 -25 31", A1 + " u 18;y 1080", "1.3 u 0;c 14;n 24;h 12 15 18;l 8 -18 16;b 20 -6;R -10 10 0;L 11 -10 0", "1.56 c 10;n 16", "1.86 h 9 9 24;b -4 -2;g 1;l 20 -4 26;n 6;c 3;w 14;R -8 8 0;L 8 -7 0");
            Crowd(h); var fly = new List<Vector3>(); for (int i = 0; i < 24; i++) { float u = i / 24f, t = A0 + 0.04f + (A1 - A0 - 0.12f) * u; fly.Add(V(t, u * MathX.Tau * 2f + (i & 1) * MathX.Pi, 0f)); } const float Speed = 300f;
            foreach (var f in m.Foes) { float best = 99f; Vector3 dir = Vector3.zero; foreach (var s in fly) { Vector3 d = Polar(s.y, 1f); float al = Vector3.Dot(f.Stand, d), off = (f.Stand - d * al).magnitude; if (al > 0f && off < 24f && s.x + al / Speed < best) { best = s.x + al / Speed; dir = d; } } if (best < 9f) { m.Knock(f, best, dir * 46f, 30f, 0.45f, 0.7f); Beat(h, best, 0f, 2.5f); } }
            Beat(h, 1.3f, 0.04f, 5f); m.Say = Say(0f, "", 0.16f, "Spin", A0, "Stars off both hands", 1.3f, "");
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, on = S(t, 0.3f, 0.42f) * (1f - S(t, A1, 1.3f)); app.HqPuff(V(0f, 0f), ArenaApp.Age(0.3f), 30f, 3, glow); app.HqPuff(V(0f, 0f), ArenaApp.Age(1.3f), 36f, 5, glow); app.CzWave(V(0f, 0f), ArenaApp.Age(1.3f), 62f, 0.34f, 14f, ArenaApp.CzLilac, 0.8f, glow);
                if (on > 0.02f) { float y = h.Me.At(9, t, 0f) * Mathf.Deg2Rad; for (int k = 0; k < 2; k++) { int K = k; app.CzStroke(u => Polar(y + K * MathX.Pi + MathX.Pi * 0.5f - 2.4f * (1f - u), 31f, h.Me.At(12, t, 0f) + 31f), 11f, k == 0 ? ArenaApp.CzLilac : ArenaApp.CzViolet, glow ? 0.35f * on : on, glow); } app.HqGlow(V(0f, 0f, 50f), 26f, ArenaApp.CzViolet, 0.12f * on, glow); }
                int i = 0; foreach (var s in fly) { float a = t - s.x; i++; if (a < 0f) continue; Vector3 d = Polar(s.y, 1f), p = d * (26f + Speed * a) + V(0f, 0f, Mathf.Lerp(54f, 20f, S(a, 0f, 0.22f))); float k = 1f - S(a, 0.6f, 0.78f); if (k > 0f) app.CzStar(p, 6.5f, t * 14f + i, d, k, i % 2 == 0 ? ArenaApp.CzLilac : ArenaApp.CzViolet, glow); if (!glow && a < 0.1f) app.HqFlash(d * 30f + V(0f, 0f, 52f), a, 9f, d, ArenaApp.CzLilac, false); }
                foreach (var f in m.Foes) foreach (float b in f.Struck) { app.HqFlash(f.At(b) + V(0f, 0f, 22f), ArenaApp.Age(b), 20f, f.Stand, ArenaApp.CzLilac, glow); if (!glow) app.HqSparks(f.At(b) + V(0f, 0f, 22f), ArenaApp.Age(b), 0.45f, 9, 120f, 100f, ArenaApp.CzLilac, (int)f.Stand.x); }
            };
            return h;
        }

        static HealMock PocketStar()
        {
            var h = Stage(2.1f, 2.8f, 4f, -24f); var m = h.M; const float Toss = 0.3f, Pop_ = 0.96f; h.Hue = ArenaApp.CzLilac; h.Gun = t => t < 0.06f || t > 1.66f; h.FoeAim = (k, t) => { Vector3 p = m.Foes[k].Stand; return Mathf.Atan2(-p.y, -p.x); };
            h.Me = P("0 " + Armed, ".06 g 0;h 9 12 21;l 11 -10 23;w 0", ".18 h 13 4 15;l 13 -4 15;n 24;c 12", Toss + " h 8 6 58;l 8 -6 58;n -14;c -1;u 4", ".5 h 2 15 58;l 2 -15 58;n -14;u 0;c 3", ".86 h 2 17 60;l 2 -17 60;n -18;c 2", Pop_ + " h 14 20 8;l 14 -20 8;n 42;c 15", "1.3 h 12 19 10;l 12 -19 10;n 36;c 13", "1.5 h 9 12 23;l 10 -12 23;n 8;c 5", "1.7 " + Armed);
            Crowd(h); Beat(h, Pop_, 0.14f, 13f); Vector3 top = V(4f, 0f, 104f); const float Fall = 0.16f; foreach (var f in m.Foes) { Vector3 d = f.Stand.normalized; m.Knock(f, Pop_ + Fall + 0.06f * f.Stand.magnitude / 120f, d * 64f, 42f, 0.52f, 0.8f); }
            m.Say = Say(0f, "", 0.1f, "Toss up a star", 0.5f, "It swells", Pop_, "And bursts on everyone round you", 1.6f, "");
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT, a = ArenaApp.Age(Pop_); if (t < Pop_ && t > 0.14f) { Vector3 hand = (ArenaApp.HqHand(1, Mathf.Min(t, Toss), 4f) + ArenaApp.HqHand(-1, Mathf.Min(t, Toss), 4f)) * 0.5f, p = Vector3.Lerp(hand, top, Out(t, Toss, 0.56f)); float s = 5f + 21f * S(t, 0.42f, 0.9f) + 2f * Mathf.Sin(ArenaApp.LkReal * 40f) * S(t, 0.6f, 0.9f); s *= 1f - 0.5f * In(t, 0.88f, Pop_); app.CzSun(p, s, t, ArenaApp.CzLilac, ArenaApp.CzViolet, 1f, glow); if (!glow) for (int i = 0; i < 12; i++) { float u = Mathf.Repeat(ArenaApp.LkReal * 1.8f + Rnd(i), 1f), g = i * 2.4f, r = 70f * (1f - u); app.HqStreak(p + Polar(g, r + 12f, 20f * (Rnd(i * 3) - 0.5f) * 2f), p + Polar(g, r, 14f * (Rnd(i * 3) - 0.5f) * 2f), 2.8f, ArenaApp.CzLilac, 0.7f * S(t, 0.42f, 0.7f) * u); } app.CzShade(V(4f, 0f), 54f * S(t, 0.4f, 0.9f), ArenaApp.CzViolet, glow ? 0f : 0.16f); }
                if (a < 0f) return; app.HqFlash(top, a, 66f, V(0f, 0.5f, 0.8f), ArenaApp.CzLilac, glow); app.CzSun(top, 30f * (1f - L(a, 0f, 0.2f)), t, ArenaApp.HqWhite, ArenaApp.CzLilac, 1f - L(a, 0f, 0.2f), glow);
                for (int i = 0; i < 24; i++) { float g = i * MathX.Tau / 24f + 0.1f; Vector3 d = Polar(g, 1f), f0 = d * (44f + 10f * (i & 1)) + V(4f, 0f, 14f); float fall = L(t, Pop_, Pop_ + Fall), run = t - Pop_ - Fall; Vector3 p = run < 0f ? Vector3.Lerp(top, f0, fall) : f0 + d * (330f * run); float k = 1f - S(run, 0.34f, 0.5f); if (k > 0f) app.CzStar(p, 7.5f, t * 15f + i, run < 0f ? (f0 - top).normalized : d, k, (i & 1) == 0 ? ArenaApp.CzLilac : ArenaApp.CzViolet, glow); if (run < 0.12f && !glow) app.HqStreak(top, p, 6f, ArenaApp.CzLilac, 0.7f * (1f - L(run, 0f, 0.12f))); if (!glow && i % 3 == 0) app.HqSparks(f0 - V(0f, 0f, 10f), ArenaApp.Age(Pop_ + Fall), 0.4f, 5, 100f, 90f, ArenaApp.CzLilac, i); }
                app.CzWave(V(4f, 0f), ArenaApp.Age(Pop_ + Fall), 170f, 0.42f, 30f, ArenaApp.CzViolet, 1f, glow); app.HqSlam(V(4f, 0f), 120f, ArenaApp.Age(Pop_ + Fall), ArenaApp.CzViolet, 23, glow, false);
            };
            return h;
        }

        // --- Turret -----------------------------------------------------------------------------------------------------------------

        static HealMock Suitcase()
        {
            var h = Stage(3.2f, 3.1f, 84f, -14f); var m = h.M; const float Drop = 0.34f, Kick = 0.66f, Up = 0.84f; Vector3 at = V(46f, 0f); h.Hue = ArenaApp.CzVolt; h.Gun = t => t < 0.02f || t > 1.34f; m.Base = t => V(-34f * S(t, 1.0f, 1.3f), 30f * S(t, 1.0f, 1.3f));
            h.Me = P("0 " + Armed + ";g 0;h -3 14 13;b 0 0", ".14 h -12 13 20;n -6;w 26;c 4", Drop + " h 23 6 12;n 30;w -20;c 9;l -4 -15 26", ".46 h 9 12 21;l 9 -12 24;n 4;c 3;w 0;R -9 8 0;L 8 -7 0", ".56 R -12 7 12;n -12;c 3;h 0 18 30;l 6 -17 30", Kick + " R 27 4 15;n -22;c 4;h -6 18 26;l 10 -18 32", ".8 R 6 7 0;n 4;c 4", "1.0 R -7 8 0;h 9 13 24;l 10 -12 24", "1.36 " + Armed);
            Foes(h, 176f, -58f, 200f, -14f, 182f, 36f, 232f, -40f, 226f, 14f, 216f, 62f); Beat(h, Drop, 0.02f, 3f); Beat(h, Kick, 0.07f, 6f); Beat(h, Up + 0.1f, 0.03f, 5f); h.Aim = t => 0.1f * S(t, 1.1f, 1.4f) * -1f;
            var fire = new List<Vector3>(); int n = 0; int[] order = { 1, 2, 0, 4, 3, 5 }; for (float t = 1.3f; t < 3.1f; t += 0.07f, n++) fire.Add(V(t, n & 1, order[n / 4 % 6])); foreach (var f in fire) { m.Foes[(int)f.z].Struck.Add(f.x + 0.1f); Beat(h, f.x, 0f, 1.2f); } for (int i = 0; i < 6; i++) { float last = fire.Where(f => (int)f.z == i).Select(f => f.x).DefaultIfEmpty(0f).Max(); if (last > 0f) m.Knock(m.Foes[i], last + 0.12f, V(40f, m.Foes[i].Stand.y * 0.2f), 28f, 0.42f, 1f); }
            Func<float, float> aim = t => { float a = 0f, w = 0.05f; foreach (var f in fire) { float k = Mathf.Exp(-Mathf.Pow((t - f.x) / 0.08f, 2f)); Vector3 d = m.Foes[(int)f.z].Stand - at; a += k * Mathf.Atan2(d.y, d.x); w += k; } return a / w; }; h.Fire(0, 0, 1.6f, 3.1f, 0.22f);
            m.Say = Say(0f, "A suitcase", Kick, "Boot it open", 1.2f, "It does the rest");
            h.Solids = app =>
            {
                float t = ArenaApp.LkT; if (t < Kick) { Vector3 p = t < Drop ? ArenaApp.HqHand(1, t, 3f) - V(0f, 0f, 15f) : at; if (t >= Drop) p = at + V(0f, 0f, 9f * Mathf.Abs(Mathf.Sin((t - Drop) * 18f)) * Mathf.Exp(-(t - Drop) * 14f)); app.CzCase(p, t < Drop ? 0.12f : MathX.Pi / 2f * S(t, Drop - 0.1f, Drop), 0f); return; }
                float a = ArenaApp.Age(Kick), open = Spring(t, Kick + 0.1f, 11f), hop = Mathf.Max(0f, 150f * a - 420f * a * a) * (t < Up + 0.1f ? 1f : 0f); Vector3 o = at + V(0f, 0f, hop); app.CzCase(o, MathX.Pi / 2f, open); float up = Spring(t, Up, 10f); if (up > 0.05f) { Vector3 last = Vector3.zero; float shot = 9f; int barrel = 0; foreach (var f in fire) if (t >= f.x) { shot = t - f.x; barrel = (int)f.y; } app.CzSentry(70, o + V(0f, 0f, 9f), aim(t), 1.3f * Mathf.Min(1.1f, up), up, shot, barrel); }
            };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; app.HqPuff(at, ArenaApp.Age(Drop), 24f, 2, glow); app.HqFlash(at + V(-10f, 0f, 12f), ArenaApp.Age(Kick), 24f, V(1f, 0f), ArenaApp.HqYellow, glow); app.CzWave(at, ArenaApp.Age(Up + 0.1f), 60f, 0.34f, 14f, ArenaApp.CzVolt, 1f, glow); if (!glow) app.HqSparks(at + V(0f, 0f, 14f), ArenaApp.Age(Kick), 0.5f, 16, 120f, 130f, ArenaApp.HqYellow, 6); app.HqPuff(at, ArenaApp.Age(Up + 0.08f), 40f, 7, glow);
                foreach (var f in fire) { float g = aim(f.x); Vector3 d = Polar(g, 1f), sd = V(-d.y, d.x), a = at + d * 32f + sd * ((f.y > 0.5f ? -1f : 1f) * 5.6f) + V(0f, 0f, 41f), b = m.Foes[(int)f.z].At(f.x) + V(0f, 0f, 18f); app.HqTracer(a, b, f.x, ArenaApp.CzVolt, glow); float q = t - f.x; if (q >= 0f && q < 0.06f) app.CzMuzzle(a, g, 1.2f * (1f - q / 0.06f), (int)(f.x * 300f), ArenaApp.CzVolt, glow); float hit = q - (b - a).magnitude / 1100f; if (hit >= 0f && hit < 0.16f) app.HqFlash(b, hit, 11f, d, ArenaApp.CzVolt, glow); }
                if (!glow) app.CzCases(q => at + V(4f, 0f, 38f), 1f, 1.3f, 3.1f, 0.07f);
            };
            return h;
        }

        static HealMock GunDog()
        {
            var h = Stage(3.5f, 3.1f, 60f, -12f); var m = h.M; const float Land = 0.5f, Up = 0.66f; h.Hue = ArenaApp.CzVolt; h.Gun = t => t < 0.04f || t > 1.0f; m.Eye = t => V(40f * S(t, 1.3f, 2.6f), 0f);
            Func<float, Vector3> walk = t => V(96f * S(t, 1.24f, 2.5f), -20f * S(t, 1.24f, 2.5f)); m.Base = walk; Func<float, Vector3> dog = t => Vector3.Lerp(V(6f, 56f), V(118f, 44f), S(t, 1.34f, 2.5f)) + V(0f, 0f, t < Land ? 190f * (1f - In(t, 0.24f, Land)) : 0f);
            h.Me = P("0 " + Armed, ".06 g 0;h 9 12 21;l 11 -10 23;w 0;n 2", ".18 l 9 -3 41;h 9 3 40;n -6", ".36 l 9 -3 41;h 9 3 40;n -4", ".54 l 8 -13 25;h 6 20 18;n 14;c 6;w 22", ".86 h 8 20 14;n 16;c 7;w 24", "1.04 " + Armed, "1.24 n 14;c 5", "2.5 n 14;c 5", "2.6 n 7;c 4"); var feet = C(Run(1.26f, 2.5f, 0.3f, false)); for (int c = 17; c < 23; c++) { h.Me.T[c] = feet.T[c]; h.Me.V[c] = feet.V[c]; }
            Foes(h, 214f, -58f, 236f, -18f, 232f, 30f, 262f, -44f, 260f, 8f, 246f, 62f); Beat(h, Land, 0.08f, 8f); Beat(h, Up, 0f, 2f);
            var fire = new List<Vector3>(); int n = 0; int[] order = { 2, 5, 4, 1, 3, 0 }; for (float t = 1.5f; t < 3.4f; t += 0.075f, n++) { if (n % 8 > 5) continue; fire.Add(V(t, n & 1, order[n / 8 % 6])); } foreach (var f in fire) { m.Foes[(int)f.z].Struck.Add(f.x + 0.1f); Beat(h, f.x, 0f, 1f); } for (int i = 0; i < 6; i++) { float last = fire.Where(f => (int)f.z == i).Select(f => f.x).DefaultIfEmpty(0f).Max(); if (last > 0f) m.Knock(m.Foes[i], last + 0.12f, V(40f, m.Foes[i].Stand.y * 0.2f), 28f, 0.42f, 1f); }
            h.Fire(0, 1, 1.5f, 3.4f, 0.17f); h.Aim = t => t < 0.9f ? 0f : 0.02f; Func<float, float> aim = t => { float a = 0f, w = 0.05f; foreach (var f in fire) { float k = Mathf.Exp(-Mathf.Pow((t - f.x) / 0.1f, 2f)); Vector3 d = m.Foes[(int)f.z].Stand - dog(f.x); a += k * Mathf.Atan2(d.y, d.x); w += k; } return a / w; };
            m.Say = Say(0f, "Whistle", Land, "Good boy", 1.3f, "A turret that keeps up with you");
            h.Solids = app => { float t = ArenaApp.LkT; if (t < 0.24f) return; float shot = 9f; int b = 0; foreach (var f in fire) if (t >= f.x) { shot = t - f.x; b = (int)f.y; } float run = S(t, 1.34f, 1.5f) * (1f - S(t, 2.4f, 2.6f)); app.CzDog(dog(t), 0.5f * (1f - S(t, 0.9f, 1.3f)) * -1f, aim(t), Spring(t, Up, 9f), run, t, shot, b, On(t, 0.84f, 1.12f) ? 1f : 0f); };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; Vector3 d0 = dog(Land); if (On(t, 0.24f, Land)) { app.HqGlow(dog(t) + V(0f, 0f, 40f), 22f, ArenaApp.CzVolt, 0.8f, glow); if (!glow) app.HqStreak(dog(t) + V(0f, 0f, 120f), dog(t) + V(0f, 0f, 16f), 20f, ArenaApp.CzVolt, 0.8f); } if (!glow && On(t, 0.16f, 0.4f)) app.CzNotes(V(10f, 0f, 52f), t - 0.16f);
                app.HqSlam(d0, 62f, ArenaApp.Age(Land), ArenaApp.CzVolt, 8, glow); app.CzWave(d0, ArenaApp.Age(Land), 70f, 0.36f, 18f, ArenaApp.CzVolt, 1f, glow); if (!glow && On(t, 1.34f, 2.6f)) app.HqSmokeTrail(q => dog(Mathf.Max(1.34f, q)) - V(8f, 0f), t);
                foreach (var f in fire) { float g = aim(f.x); Vector3 d = Polar(g, 1f), sd = V(-d.y, d.x), a = dog(f.x) + d * 29f + sd * ((f.y > 0.5f ? -1f : 1f) * 5f) + V(0f, 0f, 38f), b = m.Foes[(int)f.z].At(f.x) + V(0f, 0f, 18f); app.HqTracer(a, b, f.x, ArenaApp.CzVolt, glow); float q = t - f.x; if (q >= 0f && q < 0.06f) app.CzMuzzle(a, g, 1.1f * (1f - q / 0.06f), (int)(f.x * 300f), ArenaApp.CzVolt, glow); float hit = q - (b - a).magnitude / 1100f; if (hit >= 0f && hit < 0.16f) app.HqFlash(b, hit, 11f, d, ArenaApp.CzVolt, glow); }
            };
            return h;
        }
    }

    public partial class ArenaApp
    {
        /// A door of light in a steel frame, standing across the way: `up` how far it has come, `open` how far its leaf has swung.
        internal void CzDoor(int id, Vector3 at, float face, float up, float open) => HqThing(80 + id, at, face, 1f, 64f, () =>
        {
            float k = Mathf.Clamp(up, 0.03f, 1.1f), H = 31f * k; Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; Rgba frame = new Rgba(0.24f, 0.2f, 0.34f); for (int s = -1; s <= 1; s += 2) { MsBox(new Vector3(0f, s * 21f, H), X, Y, Z, new Vector3(3.4f, 2.6f, H), 0.6f, frame); MsBox(new Vector3(-3f, s * 21f, H), X, Y, Z, new Vector3(0.9f, 0.9f, H * 0.94f), 0.2f, CzViolet.Mix(Rgba.White, 0.3f)); } MsBox(new Vector3(0f, 0f, 2f * H), X, Y, Z, new Vector3(4f, 24f, 2.8f), 0.7f, frame); MsBox(new Vector3(0f, 0f, 0.8f), X, Y, Z, new Vector3(4.6f, 23f, 0.9f), 0.3f, frame);
            bmHot = default(Rgba); MsBox(new Vector3(1.6f, 0f, H), X, Y, Z, new Vector3(0.5f, 18.6f, H * 0.97f), 0.1f, CzViolet.Mix(Rgba.White, 0.35f + 0.1f * Mathf.Sin(LkReal * 30f))); float g = 2f * open; Vector3 w = new Vector3(-Mathf.Sin(g), -Mathf.Cos(g), 0f), n = new Vector3(Mathf.Cos(g), -Mathf.Sin(g), 0f), c = new Vector3(-2f, 18.6f, H) + w * 18.4f; MsBox(c, n, w, Z, new Vector3(1.3f, 18f, H * 0.95f), 0.5f, new Rgba(0.42f, 0.3f, 0.62f)); for (int i = -1; i <= 1; i += 2) MsBox(c + Z * (i * H * 0.45f) - n * 1.2f, n, w, Z, new Vector3(0.5f, 12f, H * 0.32f), 0.3f, new Rgba(0.56f, 0.42f, 0.8f)); MsBlob(c + w * 14f - n * 2f, n, w, Z, 1.7f, 1.7f, 1.7f, HqYellow);
        }, 1f, 0f, CzLilac);
        /// The light a door lets out over the floor.
        internal void CzSpill(Vector3 px, float way, float k, bool glow) { if (glow || k < 0.02f) return; Vector3 c = LkAt(px); EfBegin(Hq2(c), 2f); for (int i = -4; i <= 4; i++) EfStick(c + new Vector3(0f, i * 4f, 1f), c + new Vector3(way * 62f * k, i * 9f, 1f), 6f, 15f, CzLilac.WithAlpha(0.26f * k), CzViolet.WithAlpha(0f)); EfEnd(); }
        /// Broken panes flung out of `px`, turning.
        internal void CzShards(Vector3 px, float a, int n, float reach, Rgba col, int seed) { if (a < 0f || a > 0.7f) return; Vector3 c = LkAt(px); float o = 1f - Mathf.Exp(-6f * a), al = 1f - a / 0.7f; EfAir(28f); for (int i = 0; i < n; i++) { float g = i * 2.4f + EfNoise(seed + i), r = reach * (0.5f + 0.5f * HealMocks.Rnd(seed + i * 3)) * o, z = c.z + 26f * EfNoise(seed + i * 5) + 60f * a - 190f * a * a; Vector3 p = new Vector3(c.x + Mathf.Cos(g) * r, c.y + Mathf.Sin(g) * r, Mathf.Max(1f, z)), d = new Vector3(Mathf.Cos(a * 9f + i), Mathf.Sin(a * 7f + i * 2f), Mathf.Sin(a * 11f + i)).normalized * (3.5f + 4f * HealMocks.Rnd(seed + i * 7)); EfStick(p - d, p + d, 0.6f, 5f, Rgba.White.WithAlpha(al), col.WithAlpha(al)); } EfEnd(); }
        /// Fire out of a muzzle.
        internal void CzMuzzle(Vector3 px, float aim, float k, int seed, Rgba col, bool glow) { Vector3 p = LkAt(px), d = new Vector3(Mathf.Cos(aim), Mathf.Sin(aim), 0f); EfBegin(Hq2(p), p.z); if (glow) { EfPuff(Hq2(p), p.z, 13f * k, col.WithAlpha(0.6f * k)); EfEnd(); return; } for (int i = 0; i < 5; i++) { float g = aim + 0.9f * EfNoise(seed + i * 3) * (i == 0 ? 0f : 1f); Vector3 q = p + new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.35f * EfNoise(seed + i * 5)) * (i == 0 ? 24f : 13f) * k; EfStick(p, q, (i == 0 ? 8f : 5f) * k, 0.4f, Rgba.White.Mix(col, 0.25f), col.WithAlpha(0f)); } EfBall(Hq2(p), p.z, 3.2f * k, Rgba.White, 8); EfEnd(); }
        /// The gun in its hands glowing with heat.
        internal void CzHeat(float[] v, Vector3 r, float k) { if (k < 0.03f) return; Vector3 w = KtWay(v[KtBlade], v[KtBlade + 1]); msGloss = 0.2f; for (int i = 0; i < 5; i++) { float u = i / 4f; Vector3 c = r + w * (13f + 12f * u); MsLimb(c, c + w * 2f, 2.2f, 2.2f, CzLava.Mix(HqPale, k * (0.3f + 0.6f * u)).WithAlpha(1f), 9); } }
        /// An arm of light out of its back with a gun of light in it, `s` its side.
        internal void CzSideGun(int s, float o, float aim, float kick)
        {
            Rgba c = CzVolt, c2 = Rgba.White.Mix(CzVolt, 0.35f); msGloss = 0.3f; Vector3 root = new Vector3(-6f, s * 6f, 38f), elbow = Vector3.Lerp(root, new Vector3(-13f, s * 24f, 55f), o), hand = Vector3.Lerp(root, new Vector3(5f - 4f * kick, s * 27f, 51f), o), w = new Vector3(Mathf.Cos(aim), Mathf.Sin(aim), 0.05f * kick - 0.06f).normalized, u = Vector3.forward, sd = Vector3.Cross(u, w);
            MsLimb(root, elbow, 2.6f, 2.4f, c, 9); MsBlob(elbow, w, sd, u, 3f, 3f, 3f, c2); MsLimb(elbow, hand, 2.4f, 2.1f, c, 9); MsBlob(hand, w, sd, u, 3f, 3f, 3f, c2); float q = Mathf.Clamp01(o); MsBox(hand + w * 6f * q + u * 2f, w, sd, u, new Vector3(9f, 1.9f, 2.8f) * q, 0.5f, c); MsLimb(hand + w * 13f * q + u * 2.6f, hand + w * 25f * q + u * 2.6f, 1.6f * q, 1.6f * q, c2, 9); MsBox(hand + w * 4f * q - u * 4f, w, sd, u, new Vector3(1.8f, 1.3f, 4f) * q, 0.4f, c2); MsBox(hand - w * 7f * q + u * 1f, w, sd, u, new Vector3(4f, 1.4f, 2f) * q, 0.4f, c);
        }
        /// A dome of pressed air swelling out of `px`.
        internal void CzDome(Vector3 px, float a, float r, float life, Rgba col, bool glow) { if (glow || a < 0f || a > life) return; Vector3 c = LkAt(px); float u = a / life, q = r * (0.15f + 0.85f * KnUp(u)), f = (1f - u) * (1f - u); EfBegin(Hq2(c), 30f); for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f; Vector3 was = Vector3.zero; for (int k = 0; k <= 9; k++) { float e = k / 9f * MathX.Pi * 0.5f; Vector3 p = new Vector3(c.x + Mathf.Cos(g) * Mathf.Cos(e) * q, c.y + Mathf.Sin(g) * Mathf.Cos(e) * q, 1f + Mathf.Sin(e) * q * 0.62f); if (k > 0) EfStick(was, p, 3f * f + 0.3f, 3f * f + 0.3f, Rgba.White.Mix(col, 0.5f).WithAlpha(0.55f * f), Rgba.White.Mix(col, 0.5f).WithAlpha(0.55f * f)); was = p; } } for (int k = 1; k <= 3; k++) { float e = k * 0.36f; RoHoop(new Vector3(c.x, c.y, Mathf.Sin(e) * q * 0.62f), Mathf.Cos(e) * q, 0f, 0f, 4f * f + 0.4f, col.WithAlpha(0.7f * f), 44); } EfEnd(); }
        /// A star of light in flight: four points turning, a tail.
        internal void CzStar(Vector3 px, float s, float turn, Vector3 go, float k, Rgba col, bool glow) { Vector3 p = LkAt(px); EfBegin(Hq2(p), p.z); if (glow) { EfPuff(Hq2(p), p.z, s * 2.6f, col.WithAlpha(0.55f * k)); EfEnd(); return; } EfStick(p - go.normalized * s * 5.5f, p, 0.4f, s * 1.1f, col.WithAlpha(0f), col.WithAlpha(0.75f * k)); for (int i = 0; i < 4; i++) { Vector3 d = RoFace(turn + i * MathX.Pi * 0.5f); EfStick(p, p + d * s * 2f, s * 0.95f, 0.3f, Rgba.White.Mix(col, 0.25f).WithAlpha(k), col.WithAlpha(k)); } RoDisc(p, s * 0.72f, Rgba.White, Rgba.White.Mix(col, 0.25f), col); EfEnd(); }
        /// A small sun: its body, its rays turning.
        internal void CzSun(Vector3 px, float r, float t, Rgba body, Rgba rays, float k, bool glow) { if (r < 1f || k < 0.03f) return; Vector3 p = LkAt(px); EfBegin(Hq2(p), p.z); if (glow) { EfPuff(Hq2(p), p.z, r * 2.6f, rays.WithAlpha(0.7f * k)); EfEnd(); return; } for (int j = 0; j < 2; j++) for (int i = 0; i < 8; i++) { Vector3 d = RoFace((j == 0 ? t * 2.2f : -t * 1.5f) + (i + 0.5f * j) * MathX.Tau / 8f); float l = r * (j == 0 ? 2.1f : 1.55f) * (0.85f + 0.2f * Mathf.Sin(t * 13f + i * 2f)); EfStick(p + d * r * 0.6f, p + d * l, r * 0.5f, 0.3f, (j == 0 ? rays : body).WithAlpha(0.85f * k), rays.WithAlpha(0f)); } RoDisc(p, r, Rgba.White, body, rays); EfEnd(); }
        /// The turret's suitcase: shut (0) to laid open flat (1).
        internal void CzCase(Vector3 at, float face, float open) => HqThing(90, at, face, 1f, 34f, () =>
        {
            Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; Rgba skin = new Rgba(0.16f, 0.3f, 0.36f); if (open < 0.02f) { MsBox(new Vector3(0f, 0f, 10f), X, Y, Z, new Vector3(15f, 4.6f, 10f), 1.2f, skin); for (int s = -1; s <= 1; s += 2) { MsBox(new Vector3(s * 9f, 0f, 10f), X, Y, Z, new Vector3(1.4f, 4.9f, 10.3f), 0.4f, CzSteel); MsBox(new Vector3(s * 5f, 4.8f, 17f), X, Y, Z, new Vector3(1.8f, 0.6f, 1.8f), 0.3f, CzBrass); } MsLimb(new Vector3(-5f, 0f, 20f), new Vector3(-5f, 0f, 23.5f), 0.9f, 0.9f, HqIron, 7); MsLimb(new Vector3(5f, 0f, 20f), new Vector3(5f, 0f, 23.5f), 0.9f, 0.9f, HqIron, 7); MsLimb(new Vector3(-6f, 0f, 23.5f), new Vector3(6f, 0f, 23.5f), 1.4f, 1.4f, HqIron, 8); return; }
            float g = Mathf.Clamp(open, 0f, 1.15f) * MathX.Pi * 0.5f; for (int s = -1; s <= 1; s += 2) { Vector3 z = new Vector3(0f, s * Mathf.Sin(g), Mathf.Cos(g)), y = new Vector3(0f, s * Mathf.Cos(g), -Mathf.Sin(g)), c = new Vector3(0f, s * 1f, 2.4f) + z * 10f; MsBox(c, X, y, z, new Vector3(15f, 2.3f, 10f), 0.9f, skin); MsBox(c - y * 2f, X, y, z, new Vector3(13f, 0.7f, 8.4f), 0.3f, CzVolt.Mix(HqIron, 0.45f)); for (int i = -1; i <= 1; i += 2) MsBox(c + X * (i * 9f), X, y, z, new Vector3(1.4f, 2.6f, 10.3f), 0.4f, CzSteel); }
        }, 1f, 0f, CzVolt);
        void CzSentryUp(float open, float shot, int barrel) { msGunOpen = Mathf.Clamp01(open); msGunHead = 1f; msGunEye = Mathf.Clamp01(open * 1.4f - 0.3f); msGunAng = 0f; msGunShot = shot; msGunBarrel = barrel; msGunKick = 3.4f * Mathf.Exp(-shot * 22f); msGunWarn = false; }
        /// The card's own sentry, as the game has it, at `s` its size.
        internal void CzSentry(int id, Vector3 at, float aim, float s, float open, float shot, int barrel) => HqThing(id, at, aim, s, 46f, () => { CzSentryUp(open, shot, barrel); BmSentry(new Minion { Id = 0 }); }, 1f, 0f, CzVolt);
        /// The same gun on four legs: `up` how far it has stood, `run` its trot, `wag` its tail.
        internal void CzDog(Vector3 at, float face, float aim, float up, float run, float t, float shot, int barrel, float wag) => HqThing(91, at, face, 1.1f, 50f, () =>
        {
            Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; float k = Mathf.Clamp(up, 0.05f, 1.15f), bob = 1.6f * run * Mathf.Abs(Mathf.Sin(t * 15f)), hz = 5f + 12f * k + bob, tip = 0.05f * run * Mathf.Sin(t * 15f); Rgba plate = new Rgba(0.3f, 0.4f, 0.47f), dark = HqIron;
            Vector3 x = new Vector3(Mathf.Cos(tip), 0f, Mathf.Sin(tip)), z = new Vector3(-Mathf.Sin(tip), 0f, Mathf.Cos(tip)), c = new Vector3(0f, 0f, hz); MsBox(c, x, Y, z, new Vector3(13f, 6f, 4.6f), 1.8f, plate); MsBox(c + z * 3f, x, Y, z, new Vector3(9f, 4f, 2.6f), 0.8f, HqWhite.Mix(plate, 0.3f)); for (int s = -1; s <= 1; s += 2) MsBox(c + Y * (s * 6f), x, Y, z, new Vector3(9f, 0.7f, 1f), 0.2f, CzVolt);
            for (int i = 0; i < 4; i++) { float fx = i < 2 ? 1f : -1f, s = (i & 1) == 0 ? 1f : -1f, ph = t * 15f + (i == 0 || i == 3 ? 0f : MathX.Pi), sw = run * Mathf.Sin(ph), lift = run * Mathf.Max(0f, Mathf.Cos(ph)) * 5f; Vector3 hip = c + x * (fx * 10f) + Y * (s * 6.4f), foot = new Vector3(fx * (11f + 5f * (1f - k)) + 7f * sw, s * (8f + 5f * (1f - k)), 1.6f + lift), knee = (hip + foot) * 0.5f + new Vector3(-fx * 5f - 2f, s * 2f, 2f); MsLimb(hip, knee, 2.6f, 2.1f, dark, 9); MsLimb(knee, foot, 2f, 1.4f, CzSteel, 9); MsBlob(knee, X, Y, Z, 2.5f, 2.5f, 2.5f, CzVolt); MsBlob(foot, X, Y, Z, 2.9f, 2.3f, 1.6f, dark); }
            float tg = 0.9f * Mathf.Sin(t * 30f) * (0.35f + wag); Vector3 tb = c - x * 12.5f + z * 2f; MsLimb(tb, tb + new Vector3(-7f, 7f * tg, 8f), 1.2f, 0.5f, CzVolt, 7); if (up < 0.1f || !BmAb("Sentry")) return; float a = aim - face, cock = wag * 0.3f * Mathf.Sin(t * 9f); var head = BmBone.Along(c + x * 6f + z * 9.5f - new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (2f * Mathf.Exp(-shot * 24f)), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.02f), new Vector3(0f, cock, 1f)); MsLimb(c + x * 6f, head.O, 3f, 2.6f, dark, 9); BmHang("head", head, 0f, 1.05f); bmHot = Game.SentryColor; BmHang("eye", head, 0f, 1.05f); bmHot = default(Rgba);
            for (int b = 0; b < 2; b++) { var gun = head; gun.O = head.At(new Vector3(4.6f - (b == barrel ? 3f * Mathf.Exp(-shot * 24f) : 0f), b == 0 ? 4.4f : -4.4f, -2.4f)); BmHang("barrel", gun, 0f, 1.05f); } for (int s = -1; s <= 1; s += 2) { Vector3 e = head.At(new Vector3(-2f, s * 5f, 5f)); MsSpike(e, e + head.Way(new Vector3(-3f - 3f * run, s * 2.4f, 7f - 2f * run)), 2.4f, plate, 7); }
        }, 1f, 0f, CzVolt);
        /// A whistle: two notes going up.
        internal void CzNotes(Vector3 px, float a) { Vector3 c = LkAt(px); EfBegin(Hq2(c), c.z); for (int i = 0; i < 2; i++) { float q = a - 0.08f * i; if (q < 0f || q > 0.3f) continue; float f = 1f - q / 0.3f; for (int k = 0; k < 3; k++) { Vector3 o = c + new Vector3(16f + 60f * q, -10f + 20f * i, 4f + 20f * q); Vector3 d = RoFace(-0.5f + 0.5f * k); EfStick(o + d * 7f, o + d * 15f, 2.6f * f, 0.8f, Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(0.3f * f)); } } EfEnd(); }
    }
}
