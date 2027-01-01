using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The second round of two Healer Soldier reworks, simpler (ShotHealMock.cs runs them; Docs/HealerSoldierRework.md). Adrenaline Shot, which only boosts players: `boosters`, `heartbeat`, `mainline`.
// Decoy Dummy, put down for enemies to flock to: `popup`, `siren`, `wobbler`.
namespace Arena
{
    public static partial class HealMocks
    {
        internal const string Arms = "h 0 9 9 24|b 0 -4 -2|g 0 1|l 0 20 -4 26|w 0 14";
        /// Feet through stretches of (from, to, the time a stride takes), standing between them.
        static string Feet(params float[] k)
        {
            var s = new[] { new StringBuilder("|R 0 -8 8 0"), new StringBuilder("|L 0 8 -7 0") };
            for (int i = 0; i < k.Length; i += 3) { int n = 0; for (float t = k[i] + 0.03f; t < k[i + 1]; t += k[i + 2] / 4f, n++) for (int j = 0; j < 2; j++) { int f = (n + 2 * j) & 3; s[j].Append("," + N(t) + " " + (f == 0 ? "13" : f == 1 ? "-1" : f == 2 ? "-15" : "1") + (j == 0 ? " 4 " : " -4 ") + (f == 2 ? "5" : f == 3 ? "11" : "0")); } s[0].Append("," + N(k[i + 1] + 0.08f) + " -8 8 0"); s[1].Append("," + N(k[i + 1] + 0.08f) + " 8 -7 0"); }
            return s[0].ToString() + s[1];
        }
        static Vector3 Legs(float t, params Vector3[] k) { Vector3 p = V(k[0].x, k[0].y); for (int i = 1; i < k.Length; i += 2) p = Vector3.Lerp(p, V(k[i + 1].x, k[i + 1].y), S(t, k[i].x, k[i].y)); return p; }

        // --- Adrenaline Shot: the team slow, then quick -----------------------------------------------------------------------------

        static HealMock Boost(string id)
        {
            if (id != "boosters" && id != "heartbeat" && id != "mainline") return null;
            var h = new HealMock(); var m = h.M; var A = m.Allies; if (id == "boosters") { h.Hue = ArenaApp.HqGold; h.Hue2 = ArenaApp.HqPale; } m.Len = 3.5f; m.Zoom = 3.5f; m.Look = new V2(64f, -12f); m.Eye = t => V(62f * S(t, 1.4f, 2.8f), 0f); bool b1 = id == "boosters", b2 = id == "heartbeat";
            float own = b1 ? 0.78f : b2 ? 1.02f : 1.06f; float[] on = { own, b1 ? 0.52f : b2 ? 1.12f : 0.98f, b1 ? 0.54f : b2 ? 1.14f : 1.02f }; const float Go1 = 1.34f, Go2 = 2.28f; float[] y = { 0f, -70f, 66f };
            Func<int, float, Vector3> way = (k, t) => Legs(t, V(k == 0 ? -34f : 2f - 6f * k, y[k]), V(Go1 + 0.05f * k, Go1 + 0.42f + 0.05f * k), V(k == 0 ? 20f : 62f - 8f * k, y[k] * 0.94f + (k == 0 ? 4f : 0f)), V(Go2 + 0.05f * k, Go2 + 0.38f + 0.05f * k), V(k == 0 ? 78f : 128f - 12f * k, y[k] * 0.86f + (k == 0 ? -4f : 0f)));
            m.Base = t => way(0, t) - way(0, 0f); h.Gun = t => t > Go1 - 0.02f; string feet = Feet(Go1, Go1 + 0.44f, 0.2f, Go2, Go2 + 0.4f, 0.19f), run = ",1.34 16 9 27,1.44 14 10 26,1.76 22 4 30,2.26 22 4 30,2.34 14 10 26,2.7 23 4 30";
            string tail = "|b 0 0 0,1.3 0 30,1.5 0 0|n 0 4{0},1.3 8,1.42 30,1.7 20,1.84 6,2.26 6,2.38 32,2.62 20,2.78 7|c 0 2{1},1.3 6,1.76 4,1.9 7,2.26 7,2.7 5,2.84 8" + feet;
            if (b1) h.Me = C("h 0 9 12 21,.14 9 -9 33,.3 7 -12 34,.38 6 25 36,.48 4 26 34,.6 10 14 24,.68 20 14 42,.78 9 3 32,.94 9 3 32,1.06 4 25 40,1.24 4 24 38" + run + "|l 0 11 -10 23,.14 9 9 31,.3 7 12 32,.38 6 -25 36,.48 4 -26 34,.62 11 -12 24,.78 12 -12 28,.94 11 -12 28,1.06 4 -25 40,1.24 4 -24 38,1.4 8 -14 26" + string.Format(tail, ",.14 14,.3 20,.38 -12,.48 -8,.64 4,.78 26,.94 30,1.06 -26,1.22 -20", ",.14 7,.3 9,.38 1,.6 3,.78 9,.94 10,1.06 0,1.22 1") + "|u 1 0,1.1 6,1.24 0");
            else if (b2) h.Me = C("h 0 9 12 21,.14 20 15 42,.28 21 14 44,.38 9 3 32,.56 9 3 32,.72 8 8 31,.88 9 2 30,1 9 2 29,1.06 2 27 42,1.26 3 26 40" + run + "|l 0 11 -10 23,.3 12 -13 28,.5 11 -12 26,.72 8 -6 31,.88 9 -2 30,1 9 -2 29,1.06 2 -27 42,1.26 3 -26 40,1.42 8 -14 26" + string.Format(tail, ",.2 -6,.38 26,.56 20,.7 8,.88 26,1 34,1.06 -30,1.24 -22", ",.24 1,.38 9,.56 8,.7 4,.88 11,1 14,1.06 -1,1.24 1") + "|u 1 0,1.1 9,1.26 0");
            else h.Me = C("h 0 9 12 21,.14 4 12 16,.26 4 12 18,.42 5 10 58,.52 5 10 60,1 5 10 60,1.1 7 12 44,1.24 9 12 30" + run + "|l 0 11 -10 23,.2 12 -12 26,.42 3 -4 58,.52 3 -3 60,1 3 -3 60,1.1 6 -18 42,1.26 8 -14 28" + string.Format(tail, ",.16 16,.42 -14,.5 -6,1 -4,1.1 14,1.22 -6", ",.18 7,.42 0,.5 5,1 4,1.1 8,1.22 2") + "|u .3 0,.42 4,.5 0");
            for (int k = 1; k <= 2; k++) { int K = k; var a = Mate(h, 0f, 0f, -1f, Arms + "|s 0 0," + N(on[k] - 0.02f) + " 0," + N(on[k] + 0.05f) + (k == 1 ? " -10," : " 10,") + N(on[k] + 0.24f) + " 0|n 0 9," + N(on[k]) + " 10," + N(on[k] + 0.1f) + " -16," + N(on[k] + 0.3f) + " -12,1.3 6,1.44 28,1.72 16,1.86 7,2.3 7,2.42 30,2.66 16,2.8 7|c 0 5," + N(on[k]) + " 6," + N(on[k] + 0.12f) + " 0," + N(on[k] + 0.32f) + " 1,1.5 6" + Feet(Go1 + 0.05f * k, Go1 + 0.44f + 0.05f * k, 0.2f, Go2 + 0.05f * k, Go2 + 0.4f + 0.05f * k, 0.19f)); a.Moves = t => way(K, t) - way(0, 0f); }
            Foe(h, 0f, 0f, "0 212 -74 0,1.4 200 -70 0,3.4 252 -62 0"); Foe(h, 0f, 0f, "0 244 -28 0,1.4 230 -24 0,3.4 280 -22 0"); Foe(h, 0f, 0f, "0 220 20 0,1.4 208 18 0,3.4 256 16 0"); Foe(h, 0f, 0f, "0 250 66 0,1.4 234 60 0,3.4 284 54 0"); h.MateAim = (k, t) => k == 0 ? 0.02f : -0.06f;
            h.Fire(1, 0, 0.1f, 1.25f, 0.5f); h.Fire(2, 3, 0.05f, 1.25f, 0.34f); h.Fire(1, 0, 1.74f, 2.26f, 0.16f); h.Fire(1, 1, 2.66f, 3.45f, 0.15f); h.Fire(2, 3, 1.5f, 2.3f, 0.07f); h.Fire(2, 3, 2.5f, 3.45f, 0.065f); h.Fire(0, 2, 1.8f, 2.24f, 0.13f); h.Fire(0, 2, 2.72f, 3.45f, 0.12f);
            foreach (float t in on) Beat(h, t, 0.03f, 3f); float beat0 = own, Every = 0.36f; Func<float, float> thump = t => t < beat0 ? 0f : Mathf.Exp(-7f * Mathf.Repeat(t - beat0, Every)); Func<int, float, float> lit = (k, t) => S(t, on[k], on[k] + 0.08f); h.Red = (k, t) => lit(k, t) * (b2 ? 0.45f + 0.85f * thump(t) : 0.75f + 0.5f * Mathf.Exp(-5f * Mathf.Max(0f, t - on[k])));
            h.Solids = app =>
            {
                float t = ArenaApp.LkT; if (On(t, Go1, Go1 + 0.62f) || On(t, Go2, Go2 + 0.6f)) for (int k = 0; k < 3; k++) app.HqGhosts(k, 4, 0.038f, 0.5f);
                if (b1) for (int k = 1; k <= 2; k++) { float t0 = 0.36f; if (t < t0 || t > on[k] + 0.5f) continue; float u = L(t, t0, on[k]), side = k == 1 ? 1f : -1f; Vector3 a = ArenaApp.HqHand(k == 1 ? -1 : 1, t0, 4f), b = A[k - 1].At(t) + V(0f, side * 7f, 31f), p = Vector3.Lerp(a, b, u) + V(0f, 0f, 46f * u * (1f - u)); app.HqDart(40 + k, p, V(0.1f, -side, -0.12f), u < 1f ? (1f - u) * 13f : 0f, 1f - S(t, on[k], on[k] + 0.22f)); }
            };
            h.Held = (app, v, r, l) => { float t = ArenaApp.LkT; if (b1) { if (On(t, 0.1f, 0.36f)) { app.HqShot(r, V(0.1f, -1f, 0.3f), 1f); app.HqShot(l, V(0.1f, 1f, 0.3f), 1f); } if (On(t, 0.6f, 0.98f)) app.HqShot(r, V(-1f, -0.1f, 0f), 1f - S(t, 0.78f, 0.9f)); } else if (b2) { if (On(t, 0.1f, 0.62f)) app.HqShot(r, V(-1f, -0.1f, 0f), 1f - S(t, 0.38f, 0.5f)); } else if (On(t, 0.16f, 1.12f)) app.HqBag((r + l) * 0.5f + V(0f, 0f, 1f), 1f - 0.7f * L(t, 0.5f, 1f), t > 0.5f ? 0.14f * Mathf.Sin(ArenaApp.LkReal * 30f) : 0f); };
            m.Say = t => t < on.Min() ? (b1 ? "Three shots: one each" : b2 ? "One shot to the heart" : "Hang the bag") : t < own && b1 ? "One each" : t < Go1 ? (b2 ? "The beat rolls out to everyone near" : "Everyone's up") : t < Go2 ? "Faster, tougher, quicker on the trigger" : "For 8 seconds";
            if (b2) m.Say = t => t < 0.6f ? "One shot to the heart" : t < 1f ? "ba-dum" : t < Go1 ? "The beat rolls out to your team" : t < Go2 ? "Every heart beats with yours" : "For 8 seconds";
            else if (!b1) m.Say = t => t < 0.5f ? "Hang the bag" : t < 1.1f ? "A line to everyone near" : t < Go2 ? "Hot blood" : "For 8 seconds";
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; Func<int, Vector3> at = k => k == 0 ? m.Base(t) : A[k - 1].At(t);
                for (int k = 0; k < 3; k++) { float a = ArenaApp.Age(on[k]); app.HqPower(at(k), a, 30 + k * 7, glow); if (b1) app.HqFlames(at(k), lit(k, t), 3 + k * 5, glow); else if (b2) app.HqTune(at(k), lit(k, t), thump(t), t < beat0 ? 1f : Mathf.Repeat(t - beat0, Every) / Every, glow); else app.HqCoils(at(k), lit(k, t), k * 2.1f, glow); }
                if (b1) app.HqFlash(ArenaApp.HqHand(1, own, 2f), ArenaApp.Age(own), 18f, V(1f, 0f), ArenaApp.HqGold, glow); if (!b1 && !b2 && !glow) for (int k = 0; k < 3; k++) if (t > on[k]) app.HqSmoke(at(k) + V(-5f, 0f, 44f), ArenaApp.Age(on[k]), 21 + k);
                Vector3 me = at(0);
                if (b2)
                {
                    app.HqFlash(V(8f, 0f, 30f), ArenaApp.Age(0.38f), 20f, V(1f, 0f), ArenaApp.HqRed, glow); float s = S(t, 0.4f, 0.56f) * (1f - S(t, 1.1f, 1.3f)), q = 0f; foreach (float p in new[] { 0.58f, 0.72f, own }) if (t >= p) q = Mathf.Max(q, Mathf.Exp(-9f * (t - p))); app.HqBeatHeart(me + V(3f, 0f, 36f), (6f + 6f * S(t, 0.8f, 1.04f)) * s * (1f + 0.7f * q), s, glow);
                    app.HqRing(Vector3.zero, ArenaApp.Age(0.58f), 34f, 0.3f, 0.6f, glow); app.HqRing(Vector3.zero, ArenaApp.Age(0.72f), 34f, 0.3f, 0.6f, glow); app.HqRing(Vector3.zero, ArenaApp.Age(own), 150f, 0.55f, 1f, glow); app.HqRing(Vector3.zero, ArenaApp.Age(own + 0.07f), 128f, 0.5f, 0.6f, glow);
                }
                if (!b1 && !b2 && t > 0.5f)
                {
                    Vector3 bag = ArenaApp.HqHand(1, 0.6f, 0f) + V(0f, -4f, 2f); for (int k = 1; k <= 2; k++) { int K = k; Vector3 to = at(k), side = V(18f, 0f); Func<float, Vector3> line = u => { if (u < 0.55f) { float w = u / 0.55f; return Vector3.Lerp(bag, to + V(18f, 0f, 6f), w) + V(0f, 0f, 30f * Mathf.Sin(w * MathX.Pi)) + V(9f * Mathf.Sin(w * 9f + t * 8f) * w * (1f - w) * 3f, 0f); } float c = (u - 0.55f) / 0.45f, g = c * MathX.Tau * 1.75f; return to + V(Mathf.Cos(g) * (18f - 9f * c), Mathf.Sin(g) * (18f - 9f * c), 6f + 34f * c); }; app.HqJet(line, S(t, 0.94f, 1.22f), L(t, 0.5f, on[k]), 5.4f, ArenaApp.HqRed, ArenaApp.HqHot, glow); }
                    Func<float, Vector3> mine = u => { float g = 1.2f + u * MathX.Tau * 1.6f; return me + V(Mathf.Cos(g) * 17f, Mathf.Sin(g) * 17f, 66f - 46f * u); }; app.HqJet(mine, S(t, 0.98f, 1.24f), L(t, 0.66f, own), 4.6f, ArenaApp.HqRed, ArenaApp.HqHot, glow);
                }
            };
            return h;
        }

        // --- Decoy Dummy: put it down, they come ------------------------------------------------------------------------------------

        static HealMock Flock(string id)
        {
            if (id != "popup" && id != "siren" && id != "wobbler") return null;
            var h = new HealMock(); var m = h.M; bool pops = id == "popup", siren = id == "siren", wob = id == "wobbler"; m.Len = 4f; m.Zoom = 3.3f; m.Look = new V2(36f, -12f); Vector3 at = V(38f, 2f); const float Down = 0.4f, Up = 0.56f, See = 0.74f, Pop = 3.1f; const float R = 41f;
            m.Base = t => V(-52f * S(t, 0.56f, 0.86f), 0f); h.Gun = t => t > 1.1f;
            h.Me = C("h 0 9 12 21,.12 6 14 20,.24 20 6 16,.36 23 3 3,.46 23 3 3,.58 12 13 26,.72 8 20 32,.9 9 12 24,1.08 -2 14 18,1.2 14 10 28,1.36 22 4 31|b 0 0 0,1.1 0 -40,1.36 0 0|l 0 11 -10 23,.24 14 -8 18,.36 20 -6 6,.46 20 -6 6,.58 12 -13 26,.72 8 -20 32,.9 11 -11 24,1.36 10 -13 26|c 0 2,.2 8,.36 16,.46 16,.58 3,.84 2,.9 8,1.08 3,1.4 5|n 0 4,.2 26,.36 46,.46 46,.58 2,.72 -6,.92 12,1.08 4,1.4 6|u .54 0,.7 12,.86 0|w 0 0,1.36 -10|R 0 -7 7 0,.24 -10 8 0,.5 -10 8 0,.68 2 8 5,.86 -7 9 0|L 0 7 -7 0,.24 11 -7 0,.5 11 -7 0,.68 6 -8 7,.86 9 -8 0");
            Mate(h, -74f, -56f, 0.45f); Mate(h, -84f, 54f, 0.35f); h.MateAim = (k, t) => k == 0 ? 0.34f * S(t, 1f, 1.3f) + 0.1f : -0.3f * S(t, 1f, 1.3f) - 0.1f; h.Fire(1, 0, 1.5f, 3.8f, 0.4f); h.Fire(2, 4, 1.45f, 3.8f, 0.17f); h.Fire(0, 1, 1.5f, 3.8f, 0.42f);
            Vector3[] from = { V(150f, -58f), V(186f, -18f), V(196f, 30f), V(150f, 66f), V(222f, 2f), V(208f, 74f) }; float[] g = { -1.35f, -0.35f, 0.5f, 1.15f, -2.3f, 2.5f }, size = { 1f, 1f, 1f, 1f, 1f, 1f }; var hits = new List<Vector2>();
            for (int i = 0; i < 6; i++)
            {
                Vector3 w = Vector3.Lerp(from[i], V(-70f, from[i].y * 0.6f), 0.14f), s = at + V(Mathf.Cos(g[i]) * R, Mathf.Sin(g[i]) * R * 0.95f), d = (at - s).normalized; var c = new StringBuilder(); Action<float, Vector3, float> key = (t, p, z) => c.Append((c.Length > 0 ? "," : "") + N(t) + " " + N(p.x) + " " + N(p.y) + " " + N(z)); float see = See + 0.03f * i, come = 1.2f + 0.085f * i; Vector3 off = Vector3.zero;
                key(0f, from[i], 0f); key(see, w, 0f); key(see + 0.07f, w, 8f); key(see + 0.15f, w, 0f); if (i >= 4) { Vector3 by = at + V(Mathf.Cos(g[i] * 0.5f) * 66f, Mathf.Sin(g[i] * 0.5f) * 66f); key(Mathf.Lerp(see + 0.15f, come + 0.2f, 0.62f), by, 0f); come += 0.2f; } key(come, s, 0f);
                var f = new LightMock.Foe(); m.Foes.Add(f); float end = pops ? Pop - 0.05f : 3.9f; int n = 0;
                for (float q = come + 0.12f; q < end - 0.1f; q += wob ? 1.05f + 0.06f * i : 0.5f + 0.03f * i, n++)
                {
                    key(q - 0.1f, s - d * 3f - off, 0f); key(q, s + d * 11f - off, 5f); hits.Add(new Vector2(q, g[i])); key(q + 0.13f, s - off, 0f);
                    if (wob && q + 0.42f < 3.7f) { Vector3 go = -d * 30f; m.Knock(f, q + 0.42f, go, 24f, 0.3f, 0f); f.Stuns.Add(new Vector2(q + 0.44f, q + 0.8f)); key(q + 0.78f, s - off, 0f); off += go; key(q + 0.96f, s - off, 0f); }
                }
                f.Way = C("h " + c);
            }
            h.FoeAim = (k, t) => { Vector3 p = m.Foes[k].At(t), d = at - p; float to = Mathf.Atan2(d.y, d.x), was = MathX.Pi; if (to < 0f) to += MathX.Tau; return Mathf.Lerp(was, to, S(t, See + 0.03f * k, See + 0.03f * k + 0.12f)); };
            foreach (var x in hits) Beat(h, x.x, 0f, 1f); Beat(h, Down, 0.02f, 2f); Beat(h, Up + 0.06f, 0.02f, 3f); if (pops) { Beat(h, Pop, 0.07f, 6f); m.Throw(Pop + 0.01f, at, 95f, 46f, 34f, 0.42f, 0.5f); } float[] horn = { 1.72f, 2.52f, 3.32f }; if (siren) foreach (float t in horn) { Beat(h, t, 0.02f, 3f); foreach (var f in m.Foes) f.Struck.Add(t + 0.06f); }
            m.Say = t => t < Up ? "Put it down" : t < 1.2f ? "They all want it" : pops ? (t < Pop ? "And leave you alone" : "Pop") : siren ? (t < 1.7f ? "And leave you alone" : "Every honk stings") : t < 1.8f ? "And leave you alone" : "It swings back";
            h.Solids = app =>
            {
                float t = ArenaApp.LkT; if (t < Down) { if (t > 0.1f) app.HqCan(ArenaApp.HqHand(1, t, 4f), 0f); return; } if (t < Up) { app.HqCan(at + V(0f, 0f, 5f), 0.25f * Mathf.Sin(ArenaApp.LkReal * 70f) * L(t, Down, Up)); return; } if (pops && t >= Pop) return;
                float near = 0f; Vector3 tilt = Vector3.zero; foreach (var x in hits) { float a = t - x.x; if (a < 0f || a > 1.6f) continue; near = Mathf.Max(near, Mathf.Exp(-a * 11f)); tilt -= V(Mathf.Cos(x.y), Mathf.Sin(x.y)) * ((wob ? 0.62f : 0.2f) * Mathf.Exp(-(wob ? 2.6f : 5f) * a) * Mathf.Sin((wob ? 8.4f : 15f) * a)); } foreach (float x in horn) if (siren && t > x) near = Mathf.Max(near, 1.1f * Mathf.Exp(-(t - x) * 7f));
                float s = Spring(t, Up, 9f), tense = pops ? L(t, Pop - 0.3f, Pop) : 0f, sh = 0.07f * tense * Mathf.Sin(ArenaApp.LkReal * 64f); app.HqDecoy2(at, Mathf.Max(0.05f, s), 1f + 0.16f * near + 0.2f * tense + sh, 1f - 0.17f * near + 0.05f * tense - sh, Mathf.Sin(t * 7f) * 0.5f, Vector3.ClampMagnitude(tilt, 0.85f), wob, siren, t, 0.22f * near);
            };
            m.Fx = (app, glow) =>
            {
                float t = ArenaApp.LkT; app.HqPuff(at, ArenaApp.Age(Up), 38f, 1, glow); if (!glow) { app.HqConfetti(at + V(0f, 0f, 24f), ArenaApp.Age(Up + 0.02f), 40f, 44f, 14, 2, 1f); if (!siren && On(t, 0.66f, pops ? Pop : 9f)) app.HqTaunt(at, t, 130f * (1f - 0.35f * S(t, 1.4f, 2f))); for (int k = 0; k < 6; k++) app.HqBang(m.Foes[k].At(t) + V(0f, 0f, 52f), ArenaApp.Age(See + 0.03f * k)); }
                for (int i = 0; i < hits.Count; i++) { Vector3 d = V(Mathf.Cos(hits[i].y), Mathf.Sin(hits[i].y)); app.HqFlash(at + d * 20f + V(0f, 0f, 24f), ArenaApp.Age(hits[i].x), 11f, d, ArenaApp.HqWhite, glow); if (wob && hits[i].x + 0.42f < 3.7f) { app.HqFlash(at + d * 36f + V(0f, 0f, 32f), ArenaApp.Age(hits[i].x + 0.42f), 24f, d, ArenaApp.HqYellow, glow); if (!glow) app.HqSparks(at + d * 36f + V(0f, 0f, 30f), ArenaApp.Age(hits[i].x + 0.42f), 0.35f, 8, 110f, 70f, ArenaApp.HqYellow, 40 + i); } }
                if (siren && t > Up + 0.1f) { float s = S(t, Up + 0.1f, Up + 0.3f); app.HqBeams(at, 62f, t * 4.4f, 150f, s, glow); foreach (float x in horn) { float a = ArenaApp.Age(x); for (int i = 0; i < 3; i++) app.HqHonk(at, a - 0.07f * i, 82f, i, glow); if (glow) continue; foreach (var f in m.Foes) app.HqSparks(f.At(x) + V(0f, 0f, 26f), ArenaApp.Age(x + 0.06f), 0.3f, 6, 90f, 60f, ArenaApp.HqYellow, 7); } }
                if (pops) { float b = ArenaApp.Age(Pop); app.HqSlam(at, 92f, b, ArenaApp.HqYellow, 20, glow, false); app.HqFlash(at + V(0f, 0f, 30f), b, 40f, V(0f, 0.6f, 0.8f), ArenaApp.HqWhite, glow); if (!glow) { app.HqConfetti(at + V(0f, 0f, 30f), b, 88f, 74f, 56, 22, 1.4f); app.HqVinyl(at + V(0f, 0f, 30f), b); } }
            };
            return h;
        }
    }

    public partial class ArenaApp
    {
        /// An auto-injector in the air or stuck in somebody: `spin` its tumbling, `full` how much is left in it.
        internal void HqDart(int id, Vector3 at, Vector3 way, float spin, float full) => HqThing(id, at, 0f, 1.25f, 20f, () => { Vector3 w = way.normalized, u = Vector3.forward; HqShot(-w * 11f, (w * Mathf.Cos(spin) + u * Mathf.Sin(spin)).normalized, full); });
        /// A bag of blood held up: `full` of it.
        internal void HqBag(Vector3 c, float full, float squeeze)
        {
            Vector3 top = c + new Vector3(0f, 0f, 1f), x = Vector3.right, y = Vector3.up, z = Vector3.forward; float w = 1f + squeeze; MsBlob(top + z * 12f, x, y, z, 12f * w, 4.4f, 13.5f, new Rgba(0.96f, 0.6f, 0.6f)); if (full > 0.03f) MsBlob(top + z * (12f - 6f * (1f - full)), x, y, z, 11.4f * w, 5f, 12.8f * (0.35f + 0.65f * full), HqCross);
            MsLimb(top + new Vector3(-10f, 0f, 24.5f), top + new Vector3(10f, 0f, 24.5f), 1.5f, 1.5f, HqWhite, 7); MsLimb(top - z * 3f, top, 1.6f, 1.6f, HqWhite, 7); for (int s = -1; s <= 1; s += 2) { MsBox(top + new Vector3(0f, s * 4.9f, 12f), y * s, x, z, new Vector3(0.5f, 5f, 5f), 0.4f, HqWhite); HqPlus(top + new Vector3(0f, s * 5.6f, 12f), y * s, z, 3.6f, HqCross); }
        }
        /// The boost going in: a shaft of red light, a ring over the floor, two coils of light up round them, embers.
        internal void HqPower(Vector3 px, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.8f) return; V2 at = Hq2(LkAt(px)); Rgba Hue = HqNow.Hue, Hue2 = HqNow.Hue2; float u = a / 0.8f, f = 1f - u; if (glow) { EfBegin(at, 26f); EfPuff(at, 28f, 46f, Hue.WithAlpha(0.6f * f * f)); EfEnd(); return; }
            RoShaft(at, 34f * (0.5f + 0.5f * f), 120f, Hue.WithAlpha(0.5f * f * f)); EfBegin(at, 30f); if (a < 0.36f) { float v = a / 0.36f; EfWave(at, 12f + 46f * KnUp(v), 22f * (1f - v) + 2f, Hue.WithAlpha(0.9f * (1f - v))); EfWave(at, 8f + 34f * KnUp(v), 12f * (1f - v) + 2f, Rgba.White.WithAlpha(0.8f * (1f - v))); }
            for (int k = 0; k < 2; k++) { Vector3 was = Vector3.zero; for (int i = 0; i <= 18; i++) { float q = i / 18f, z = Mathf.Min(62f, 88f * Mathf.Max(0f, u * 1.5f - 0.5f * q)), g = a * 15f - q * 3.6f + k * MathX.Pi, r = 20f; Vector3 p = new Vector3(at.X + Mathf.Cos(g) * r, at.Y + Mathf.Sin(g) * r, 3f + z); if (i > 0) { float w = 4.6f * (1f - q) + 0.4f; EfStick(was, p, w, w, Hue2.Mix(Hue, q).WithAlpha((1f - q) * (1f - u) * (1f - u * u)), Hue.WithAlpha((1f - q) * (1f - u) * (1f - u * u))); } was = p; } } EfEnd(); HqSparks(px + new Vector3(0f, 0f, 18f), a, 0.6f, 16, 90f, 190f, Hue2, seed);
        }
        /// Red fire standing off somebody, its tongues licking up past the head.
        internal void HqFlames(Vector3 px, float on, int seed, bool glow)
        {
            if (on < 0.02f) return; Rgba Hue = HqNow.Hue, Hue2 = HqNow.Hue2; V2 at = Hq2(LkAt(px)); float t = LkReal; EfBegin(at, 26f); if (glow) { EfPuff(at, 22f, 30f, Hue.WithAlpha(0.42f * on)); EfPuff(at, 46f, 20f, Hue2.WithAlpha(0.22f * on)); EfEnd(); return; }
            for (int i = 0; i < 34; i++)
            {
                float u = Mathf.Repeat(t * (1.7f + 0.4f * HealMocks.Rnd(seed + i * 3)) + HealMocks.Rnd(seed + i * 7), 1f), g = i * 2.4f + 0.5f * t, r = 17f - 9f * u * u, z = 3f + 58f * u, sway = 3f * Mathf.Sin(t * 9f + i); float w = 4.6f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.18f + u)) * on; if (w < 0.3f) continue;
                Vector3 p = new Vector3(at.X + Mathf.Cos(g) * r + sway * u, at.Y + Mathf.Sin(g) * r, z), q = p + new Vector3(sway * 0.5f, 0f, 15f * (1f - 0.4f * u)); Rgba c = (u < 0.35f ? HqPale.Mix(Hue2, u / 0.35f) : Hue2.Mix(Hue, (u - 0.35f) / 0.65f)).WithAlpha(0.62f * on * (1f - u * u)); Vector3 n = p - new Vector3(0f, 0f, 6f * (1f - 0.5f * u)); EfStick(n, p, 0.4f, w, Hue2.WithAlpha(0f), c); EfStick(p, q, w, 0.3f, c, Hue.WithAlpha(0f));
            }
            float beat = Mathf.Repeat(t + seed * 0.07f, 0.5f) / 0.5f; EfWave(at, 14f + 16f * beat, 6f * (1f - beat) + 1f, Hue.WithAlpha(0.6f * (1f - beat) * on), 26); EfEnd();
        }
        /// Everybody's heart on one beat: `thump` 1 on it, `u` how far to the next.
        internal void HqTune(Vector3 px, float on, float thump, float u, bool glow)
        {
            if (on < 0.02f) return; V2 at = Hq2(LkAt(px)); EfBegin(at, 26f); if (glow) { EfPuff(at, 28f, 24f + 16f * thump, HqRed.WithAlpha((0.2f + 0.45f * thump) * on)); EfEnd(); return; }
            EfWave(at, 15f + 34f * KnUp(u), 16f * (1f - u) + 2f, HqRed.WithAlpha(0.95f * (1f - u) * on), 30); EfWave(at, 13f + 20f * KnUp(u), 7f * (1f - u) + 1f, HqHot.WithAlpha(0.7f * (1f - u) * on), 30);
            for (int i = 0; i < 10; i++) { float g = i * MathX.Tau / 10f, r = 15f + 26f * KnUp(u), z = 10f + 34f * u + 8f * HealMocks.Rnd(i); Vector3 p = new Vector3(at.X + Mathf.Cos(g) * r, at.Y + Mathf.Sin(g) * r, z); EfStick(p, p + new Vector3(0f, 0f, 9f), 2.4f * (1f - u), 0.3f, HqHot.WithAlpha(on * (1f - u)), HqRed.WithAlpha(0f)); } HqHeart(new Vector3(at.X, at.Y, 80f), 6.4f * (1f + 0.55f * thump), HqRed.Mix(Rgba.White, 0.35f * thump).WithAlpha(on)); EfEnd();
        }
        /// Hot blood: two bands of red light always winding round them, heat off the floor.
        internal void HqCoils(Vector3 px, float on, float turn, bool glow)
        {
            if (on < 0.02f) return; V2 at = Hq2(LkAt(px)); float t = LkReal; EfBegin(at, 26f); if (glow) { EfPuff(at, 26f, 28f, HqRed.WithAlpha(0.4f * on)); EfEnd(); return; }
            for (int k = 0; k < 2; k++) { Vector3 was = Vector3.zero; for (int i = 0; i <= 22; i++) { float q = i / 22f, g = t * 7.5f - q * 5.2f + k * MathX.Pi + turn, r = 19f + 1.5f * Mathf.Sin(t * 5f + k), z = 26f + 17f * Mathf.Sin(t * 2.6f - q * 2.4f + k * 2.2f); Vector3 p = new Vector3(at.X + Mathf.Cos(g) * r, at.Y + Mathf.Sin(g) * r, z); if (i > 0) { float w = 5f * (1f - q) + 0.5f; EfStick(was, p, w, w, HqRed.WithAlpha(on * (1f - q)), HqRed.WithAlpha(on * (1f - q))); EfStick(was, p, w * 0.4f, w * 0.4f, HqHot.WithAlpha(on * (1f - q)), HqHot.WithAlpha(on * (1f - q))); } was = p; } }
            float beat = Mathf.Repeat(t + turn, 0.5f) / 0.5f; EfWave(at, 14f + 16f * beat, 7f * (1f - beat) + 1f, HqRed.WithAlpha(0.7f * (1f - beat) * on), 26); EfEnd();
        }
        /// A soft red ring rolling out over the floor to `r`.
        internal void HqRing(Vector3 px, float a, float r, float life, float k, bool glow)
        {
            if (a < 0f || a >= life) return; V2 c = Hq2(LkAt(px)); float u = a / life, f = 1f - u, q = 10f + (r - 10f) * (1f - (1f - u) * (1f - u)); EfBegin(c, 5f); if (glow) { EfWave(c, q, 26f * f + 6f, HqRed.WithAlpha(0.45f * f * k)); EfEnd(); return; }
            EfDown(); Circle(c, q, HqRed.WithAlpha(0.12f * f * k), 48); EfUp(); EfWave(c, q, 24f * f + 4f, HqRed.WithAlpha(0.9f * f * k)); EfWave(c, q * 0.96f, 10f * f + 2f, HqHot.Mix(Rgba.White, 0.4f).WithAlpha(0.9f * f * k)); EfEnd();
        }
        /// An enemy's seen it.
        internal void HqBang(Vector3 px, float a) { if (a < 0f || a > 0.55f) return; float s = Mathf.Min(1f, a / 0.06f) * (1f + 0.4f * Mathf.Exp(-a * 14f)), al = 1f - Mathf.Clamp01((a - 0.4f) / 0.15f); Vector3 c = LkAt(px); Rgba col = HqYellow.WithAlpha(al); EfBegin(Hq2(c), c.z); EfStick(c + new Vector3(0f, 0f, 5f * s), c + new Vector3(0f, 0f, 19f * s), 3f * s, 6f * s, col, col); EfBall(Hq2(c), c.z, 2.6f * s, col, 8); EfEnd(); }
        /// The blow-up soldier tipped along `tilt` (arena directions, rad), on a weighted foot (`round`) or with a horn and a light on its helmet (`siren`).
        internal void HqDecoy2(Vector3 at, float s, float sx, float sy, float sway, Vector3 tilt, bool round, bool siren, float t, float white)
        {
            V2 o = LkHome + LightMocks.XY(at); float cam = new V2(pvCam.x - o.X, pvCam.y - o.Y).Angle;
            HqThing(38, at, cam, 1.16f * s, 70f, () =>
            {
                if (!BmAb("DecoyDummy")) return; float p = tilt.magnitude, g = p > 0.001f ? Mathf.Atan2(tilt.y, tilt.x) - cam : 0f, cp = Mathf.Cos(p), sp = Mathf.Sin(p); Vector3 w = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), ax = new Vector3(-w.y, w.x, 0f); Func<Vector3, Vector3> tip = v => { float a = Vector3.Dot(v, w); return ax * Vector3.Dot(v, ax) + w * (a * cp + v.z * sp) + Vector3.forward * (v.z * cp - a * sp); };
                float lift = round ? 6f : 0f; var b = BmBone.Root; b.X = tip(Vector3.right); b.Y = tip(Vector3.up); b.Z = tip(Vector3.forward); b.O = b.Z * lift + new Vector3(0f, 0f, round ? 4f * (1f - cp) : 0f);
                AbPut("body", b.O, b.X * sx, b.Y * sx, b.Z * sy + b.Y * (0.06f * sway)); var head = b.Turn(new Vector3(0f, 0f, 28f), -0.26f, 0f, -0.16f * sway, new Vector3(0f, sway * 2.6f, 28f * (sy - 1f))); BmHang("head", head, 0.3f, 0.5f + 0.5f * sx);
                if (round) { MsBlob(b.O + b.Z * 1f, b.X, b.Y, b.Z, 19f * sx, 19f * sx, 9f, HqTube1); MsHoop2(b.O + b.Z * 4.5f, b.Z, 17.5f * sx, 1.5f, HqYellow, 22); }
                if (siren) { Vector3 top = head.At(new Vector3(0f, 0f, 52f)); float k = 1f + 0.5f * white; MsLimb(top - head.Z * 4f, top + head.Z * 1f, 6f, 5.6f, HqIron, 14); MsBlob(top + head.Z * 2f, head.X, head.Y, head.Z, 5f, 5f, 5.4f, HqRed); for (int q = -1; q <= 1; q += 2) { Vector3 d = (head.Y * q + head.X * 0.35f + head.Z * 0.12f).normalized, m = head.At(new Vector3(0f, q * 12f, 42f)); MsLimb(m - d * 3f, m + d * 2f, 3f, 3f, HqIron, 9); MsLimb(m + d * 1f, m + d * 12f, 2.4f, 7.4f * k, HqYellow, 14); MsHoop2(m + d * 12f, d, 7.4f * k, 1.1f, HqWhite, 16); } }
            }, 1f, white, round ? HqTube1 : DecoyVinyl.Mix(Rgba.White, 0.3f));
        }
        /// Two beams of a beacon `z` up, sweeping the floor.
        internal void HqBeams(Vector3 px, float z, float turn, float r, float k, bool glow)
        {
            Vector3 c = LkAt(px + new Vector3(0f, 0f, z)); EfBegin(Hq2(c), z); EfPuff(Hq2(c), z + 6f, glow ? 20f : 9f, HqRed.WithAlpha((glow ? 0.7f : 0.8f) * k));
            for (int s = 0; s < 2; s++) { float g = turn + s * MathX.Pi; for (int i = -3; i <= 3; i++) { float q = g + i * 0.07f, dim = 1f - Mathf.Abs(i) / 4f; Vector3 e = LkAt(px + new Vector3(Mathf.Cos(q) * r, Mathf.Sin(q) * r, 2f)); Rgba col = s == 0 ? HqRed : HqYellow; EfStick(c, e, 2f, 15f, col.WithAlpha((glow ? 0.16f : 0.24f) * dim * k), col.WithAlpha(0f)); } } EfEnd();
        }
        /// One ring of a honk.
        internal void HqHonk(Vector3 px, float a, float r, int i, bool glow) { if (a < 0f || a > 0.4f) return; V2 c = Hq2(LkAt(px)); float u = a / 0.4f, f = 1f - u; EfBegin(c, 30f); EfUp(26f); EfWave(c, 14f + (r - 14f) * KnUp(u), (glow ? 14f : 7f) * f + 1.5f, (i == 0 ? HqWhite : HqYellow).WithAlpha((glow ? 0.3f : 0.9f) * f), 36); EfEnd(); }
    }
}
