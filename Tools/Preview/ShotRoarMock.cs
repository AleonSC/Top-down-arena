using System; using System.Collections.Generic; using System.Linq; using Arena; using UnityEngine;
// The Tank Soldier's Roar reworked, acted out: five options and today's (Docs/RoarRework.md). A mockup, as the Barrier's: played and drawn by ShotBarrierMock.cs (its moves, hits, shots
// and figure); here are the options themselves (RoarMocks: ids "roar-<id>") and what they're drawn with (Rz...). Run by roarmock.sh. Nothing of it is in the game.
namespace Arena
{
    public static partial class BarMocks
    {
        // Breath drawn in, curled over it (to 0.34), and out with everything (Yell): chest out, arms thrown back
        const string InL = "l 0 11 -10 23,.16 12 -6 24,.32 11 -4 25", InH = "h 0 9 12 21,.16 9 6 22,.32 9 4 23", InB = "b 0 -14 -14,.16 -50 20,.32 -58 30", InN = "n 0 4,.16 22,.34 38", InC = "c 0 2,.16 7,.34 12", InW = "w 0 0", InU = "u 0 0", InR = "R 0 -7 7 0,.34 -8 9 0", InF = "L 0 7 -7 0,.34 7 -9 0";
        const float Yell = 0.42f;
        const string OutL = ",.42 -3 -29 36,1.0 -2 -28 35", OutH = ",.42 -3 29 34,1.0 -2 28 33", OutB = ",.42 62 34,1.0 60 30", OutN = ",.42 -24,.5 -18,1.0 -20", OutC = ",.42 2,.5 6,1.0 6", OutU = ",.36 0,.43 5,.5 0", OutR = ",.42 -8 13 0", OutF = ",.42 7 -13 0";

        /// Where enemy `f` faces: `first` till `t0`, then `then` (it turns in 0.14 s).
        static float Face(BarMock.Foe f, float t, Vector3 first, Vector3 then, float t0)
        {
            Vector3 p = f.At(t); float a = Ang(first - p), b = Ang(then - p); return a + Wrap(b - a) * S(t, t0, t0 + 0.14f);
        }
        /// A shot from `from` at `t` into the tank (at the middle): a spark on its armour.
        static void AtTank(BarMock m, float t, Vector3 from, float r = 13f, float speed = 330f)
        {
            Vector3 d = -from; d.z = 0f; float far = d.magnitude; d /= far; float meet = t + (far - r) / speed; if (meet > m.Len) return;
            m.Balls.Add(new BarMock.Ball { At = s => On(s, t, meet) ? from + d * (speed * (s - t)) + V(0f, 0f, 24f) : (Vector3?)null }); Vector3 at = -d * r; m.Hits.Add(H(meet, at.x, at.y, 0.45f, Ang(-d), 0f, 0.4f, 26f, 'h', true));
        }
        /// A shot at the ally before the roar, which goes by.
        static void AtAlly(BarMock m, float t, Vector3 from, Vector3 ally)
        {
            Vector3 d = ally - from; d.z = 0f; float far = d.magnitude; d /= far; m.Balls.Add(new BarMock.Ball { At = s => On(s, t, t + (far - 12f) / 330f) ? from + d * (330f * (s - t)) + V(0f, 0f, 24f) : (Vector3?)null });
        }
        static BarMock.Hit Gold(float t, Vector3 at, float size, float dir, float stop = 0f, float shake = 0f, char kind = 'h') => H(t, at.x, at.y, size, dir, stop, shake, kind == 'h' ? 27f : 0f, kind, true);

        static BarMock Roar(string id)
        {
            BarMock m; float tau = MathX.Tau; var mate = V(-96f, 78f); Vector3 o = V(0f, 0f);
            switch (id)
            {
                // ---- Today: a wave, then plates and dashes round it for 5 s ----
                case "roar-today":
                    m = new BarMock { Len = 4.0f, Zoom = 2.35f, Look = t => new V2(10f, -8f) }; m.Allies.Add(mate);
                    Stand(m, 150f, -70f, 190f, 20f, 130f, 92f, -150f, -40f, -60f, -112f, 40f, 130f); m.Turn = (k, t) => Face(m.Foes[k], t, mate, o, TodayAt + 0.12f + 0.03f * k);
                    for (int i = 0; i < 14; i++) AtTank(m, 0.75f + 0.2f * i, m.Foes[(i * 5) % 6].Stand); AtAlly(m, 0.02f, m.Foes[2].Stand, mate); AtAlly(m, 0.1f, m.Foes[3].Stand, mate);
                    return m;

                // ---- Iron Lion: the roar is a lion's, out of it and over it, at the cursor ----
                case "roar-lion":
                    {
                        const float aim = 0.3f, shut = 1.5f; Vector3 way = Dir(aim), side = V(-way.y, way.x);
                        m = new BarMock
                        {
                            Len = 2.9f, Zoom = 2.45f, Aim = aim, Look = t => new V2(84f, -16f),
                            Body = C(InL + OutL + ",1.5 -2 -28 35,1.75 12 -14 24,2.6 11 -10 23|" + InH + OutH + ",1.5 -2 28 33,1.75 8 14 21,2.6 9 12 21|" + InB + OutB + ",1.5 60 30,1.75 -6 -10,2.6 -14 -14|" + InN + OutN + ",1.5 -20,1.62 26,1.9 12,2.6 4|" + InC + OutC + ",1.5 6,1.62 10,2.0 4,2.6 2|" + InW + "|" + InU + OutU + "|" + InR + OutR + ",1.5 -8 13 0,2.2 -7 7 0|" + InF + OutF + ",1.5 7 -13 0,2.2 7 -7 0"),
                        };
                        m.Allies.Add(V(-64f, 104f)); var al = m.Allies[0];
                        foreach (var q in new[] { V(118f, -34f), V(128f, 30f), V(172f, -4f), V(188f, 62f), V(182f, -72f), V(236f, 22f) }) m.Foes.Add(new BarMock.Foe { Stand = way * q.x + side * q.y }); Stand(m, -142f, 10f);
                        m.Turn = (k, t) => Face(m.Foes[k], t, al, o, Yell + 0.05f * k); m.Hits.Add(Gold(Yell, o, 70f, 0f, 0.07f, 9f, 's'));
                        for (int k = 0; k < 6; k++)
                        {
                            var f = m.Foes[k]; Vector3 p = f.Stand, d = p.normalized; float hit = Yell + 0.05f + p.magnitude / 720f; f.Blows.Add(new BarMock.Blow { T = hit, Dur = 1.0f, Go = (d * 0.6f + way * 0.5f) * (150f - 0.25f * p.magnitude), Up = 26f + 7f * (k % 3), Stun = 1.5f, Hurts = true }); m.Hits.Add(Gold(hit, p, 1.2f, Ang(d), k < 2 ? 0.03f : 0f, 4f));
                            foreach (float again in new[] { 0.34f, 0.62f }) { f.Blows.Add(new BarMock.Blow { T = hit + again, Dur = 0.3f, Hurts = true }); m.Hits.Add(Gold(hit + again, f.At(hit + again), 0.6f, aim, 0f, 1.5f)); }
                        }
                        for (int i = 0; i < 12; i++)  // their shots, burnt up in it
                        {
                            Vector3 from = m.Foes[i % 6].Stand, d = -from.normalized; float t0 = 0.02f + 0.06f * i, far = from.magnitude; if (t0 > Yell) break; float end = t0; while (end < 2f && 50f + Mathf.Max(0f, end - Yell) * 620f < far - 330f * (end - t0) || end < Yell) end += 0.004f; Vector3 at = from + d * (330f * (end - t0)); if (330f * (end - t0) > far - 20f) continue;
                            m.Balls.Add(new BarMock.Ball { At = s => On(s, t0, end) ? from + d * (330f * (s - t0)) + V(0f, 0f, 24f) : (Vector3?)null }); m.Hits.Add(Gold(end, at, 0.7f, aim, 0f, 1f));
                        }
                        for (int i = 0; i < 3; i++) AtTank(m, 1.9f + 0.16f * i, m.Foes[6].Stand);
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; a.RzBreath(o, 120f, S(t, 0.08f, 0.3f) * (1f - S(t, 0.34f, Yell)), glow); float on = S(t, 0.26f, Yell + 0.02f), gone = S(t, shut, shut + 0.4f), jaw = -0.02f + 0.14f * S(t, 0.26f, 0.36f) + 0.98f * Out(t, Yell - 0.06f, Yell + 0.1f) - 1.09f * In(t, shut - 0.14f, shut);
                            a.RzBlast(o + way * 46f, aim, t - Yell, shut - Yell, glow); a.RzMarks(m, t, k => Yell + 0.34f + 0.05f * k, glow);
                            if (on > 0f && gone < 1f) a.RzLion(o + way * (8f + 30f * on) + V(0f, 0f, 30f + 62f * on + 26f * gone), aim, 0.34f * Out(t, Yell - 0.03f, Yell + 0.1f) * (1f - S(t, shut - 0.1f, shut + 0.05f)) - 0.3f * (1f - S(t, 0.3f, Yell)) * on, (22f + 30f * on) * (1f + 0.07f * Hop(t, Yell, Yell + 0.3f) + 0.2f * gone), jaw, On(t, Yell, shut - 0.1f) ? 1f : 0f, Mathf.Min(1f, on * 1.6f) * (1f - gone), glow);
                        };
                        return m;
                    }

                // ---- Chain Gang: the taunt is chains: they can't go, and a heave brings them all in under its boot ----
                case "roar-chains":
                    {
                        const float heave = 1.86f, land = 2.1f, stomp = 2.4f;
                        m = new BarMock
                        {
                            Len = 3.5f, Zoom = 2.5f, Look = t => new V2(16f, -6f),
                            Body = C(InL + OutL + ",.85 16 -7 30,1.1 15 -6 28,1.55 15 -5 27,1.72 26 -4 26,1.86 27 -3 27,2.0 -8 -14 24,2.1 -9 -14 26,2.26 4 -18 44,2.4 14 -16 18,2.6 13 -14 19,3.1 11 -10 23|" + InH + OutH.Replace(",1.0 -2 28 33", "") + ",.85 15 5 28,1.1 14 5 26,1.55 14 5 25,1.72 25 5 24,1.86 26 5 25,2.0 -8 6 22,2.1 -9 6 24,2.26 2 18 40,2.4 8 17 17,2.6 8 16 18,3.1 9 12 21"
                                + "|" + InB + ",.42 62 34,.85 20 50,1.86 20 46,2.0 30 60,2.26 40 50,2.4 30 -14,3.1 -14 -14|" + InN + ",.42 -24,.6 -18,.85 2,1.1 -10,1.3 -6,1.5 -12,1.7 24,1.86 28,2.0 -30,2.1 -26,2.26 -8,2.4 40,2.6 32,3.1 4|" + InC + ",.42 2,.6 6,.85 8,1.55 10,1.72 7,1.86 7,2.0 12,2.12 9,2.26 3,2.4 15,2.6 12,3.1 2|" + InW + ",1.0 0,1.3 8,1.55 -6,1.8 0,2.0 24,2.1 26,2.26 0,3.1 0"
                                + "|" + InU + OutU + ",2.1 0,2.27 26,2.33 24,2.4 0|" + InR + OutR + ",.85 -11 9 0,2.12 -11 9 0,2.26 -5 7 7,2.4 -10 9 0,3.1 -7 7 0|" + InF + OutF + ",.85 11 -9 0,2.12 11 -9 0,2.24 8 -7 16,2.4 11 -8 0,3.1 7 -7 0"),
                        };
                        m.Allies.Add(mate); var seat = new[] { V(150f, -78f), V(196f, 6f), V(150f, 78f), V(44f, 118f), V(-142f, -22f), V(-70f, -112f), V(58f, -118f), V(112f, 24f) };
                        for (int k = 0; k < 8; k++)
                        {
                            var s0 = seat[k]; Vector3 d = s0.normalized; float caught = Yell + 0.02f + s0.magnitude / 760f, ph = 1.7f * k; Vector3 pile = Dir(Ang(s0), 36f + 9f * (k % 2));
                            m.Foes.Add(new BarMock.Foe { Walk = t => { Vector3 p = s0 + d * (20f * S(t, caught + 0.25f, 1.2f) * (0.6f + 0.4f * Mathf.Sin(t * 11f + ph))) - d * (8f * Hop(t, caught, caught + 0.24f)) + V(-d.y, d.x) * (7f * Mathf.Sin(t * 5f + ph) * S(t, caught + 0.2f, 1.1f) * (1f - S(t, 1.6f, heave))); float u = S(t, heave, land); p = Mix(p, pile, u); p.z = 50f * Mathf.Sin(MathX.Pi * u) * (0.8f + 0.1f * (k0(ph) % 3)); return p; } });
                            var f = m.Foes[k]; f.Blows.Add(new BarMock.Blow { T = caught, Dur = 0.2f, Hurts = true, Stun = 0.1f }); m.Hits.Add(Gold(caught, s0, 0.8f, Ang(d), 0f, 2f)); m.Hits.Add(Gold(land + 0.008f * k, pile, 0.9f, Ang(d) + MathX.Pi, 0f, 3f));
                            f.Blows.Add(new BarMock.Blow { T = stomp + 0.012f * (k % 3), Dur = 0.75f, Go = d * (88f + 9f * (k % 3)), Up = 52f + 8f * (k % 3), Stun = 1.2f, Hurts = true }); m.Hits.Add(Gold(stomp + 0.01f, pile, 1.3f, Ang(d), 0f, 0f));
                        }
                        m.Turn = (k, t) => Face(m.Foes[k], t, mate, o, Yell + seat[k].magnitude / 760f); m.Hits.Add(Gold(Yell, o, 62f, 0f, 0.06f, 8f, 's')); m.Hits.Add(Gold(stomp, o, 126f, 0f, 0.12f, 14f, 's')); m.Hits.Add(Gold(stomp + 0.002f, o, 190f, 0f, 0f, 0f, 'w')); m.Hits.Add(H(heave, 20f, 0f, 0.01f, 0f, 0.05f, 6f, 20f, 'h', true));
                        for (int i = 0; i < 9; i++) AtTank(m, 0.82f + 0.09f * i, seat[(i * 3) % 8]);
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; a.RzBreath(o, 110f, S(t, 0.08f, 0.3f) * (1f - S(t, 0.34f, Yell)), glow); a.RzShout(o, t - Yell, 210f, glow); a.RzMarks(m, t, k => Yell + seat[k].magnitude / 760f, glow, 0.8f); if (t < Yell || t > stomp + 0.5f) return;
                            Vector3 hand = ZbHand(m, t); float tug = Mathf.Max(Hop(t, heave - 0.1f, heave + 0.14f), 0.25f * S(t, 1.0f, 1.3f) * (1f - S(t, heave, land)));
                            for (int k = 0; k < 8; k++)
                            {
                                Vector3 p = m.Foes[k].At(Mathf.Min(t, stomp)), from = Mix(V(4f, 0f, 30f), hand, S(t, 0.7f, 0.9f)); float caught = Yell + 0.02f + seat[k].magnitude / 760f, run = L(t, Yell, caught); Vector3 to = p + V(0f, 0f, 14f); Vector3 tip = Mix(from, to, run); float off = S(t, stomp, stomp + 0.12f);
                                a.RzChain(from, tip, 8.5f, Mathf.Lerp(26f * (1f - S(t, caught, caught + 0.3f)), 20f, S(t, land - 0.1f, land)) * (1f - 0.7f * tug), run < 1f ? 9f * (1f - run) : 2.2f * (1f - tug), 1f - S(t, caught, caught + 0.5f) + tug, 1f - off, glow, k); if (run < 1f) a.RzHook(tip, (to - from).normalized, 1f, glow); else a.RzCollar(to, 11.5f, 1f - S(t, caught, caught + 0.5f) + tug, 1f - off, glow);
                            }
                            a.RzBits(o, t - stomp, 22, glow);
                        };
                        return m;
                    }

                // ---- War Drum: three beats on its chest, and the floor is the drum ----
                case "roar-drum":
                    {
                        const float b1 = 0.42f, b2 = 0.98f, b3 = 1.72f; const float v = 430f;
                        m = new BarMock
                        {
                            Len = 3.0f, Zoom = 2.3f, Look = t => new V2(12f, -6f),
                            Body = C("l 0 11 -10 23,.3 12 -25 34,.36 12 -25 34,.42 10 -3 29,.52 12 -8 29,.84 9 -8 28,1.3 11 -16 28,1.54 -6 -30 42,1.64 -6 -30 43,1.72 10 -4 28,1.8 8 -14 30,1.92 -4 -29 35,2.3 -3 -28 34,2.8 11 -10 23|h 0 9 12 21,.3 9 13 22,.42 8 13 22,.84 12 25 34,.92 12 25 34,.98 10 4 29,1.1 11 9 28,1.3 11 16 28,1.54 -6 30 42,1.64 -6 30 43,1.72 10 5 28,1.8 8 14 30,1.92 -4 29 34,2.3 -3 28 33,2.8 9 12 21"
                                + "|b 0 -14 -14,.3 -14 30,.84 20 74,.98 -40 76,1.3 10 70,1.54 50 60,1.72 -40 72,1.92 62 34,2.3 60 30,2.8 -14 -14|n 0 4,.3 -12,.42 12,.55 2,.84 -14,.98 14,1.12 2,1.35 14,1.54 -22,1.64 -26,1.72 16,1.92 -24,2.3 -20,2.8 4|c 0 2,.3 3,.42 9,.55 5,.84 3,.98 10,1.12 5,1.4 9,1.6 1,1.74 15,1.92 5,2.3 6,2.8 2|w 0 0,.3 -22,.42 16,.6 0,.84 22,.98 -16,1.15 0,2.8 0|u 0 0,1.5 0,1.63 12,1.72 0,2.8 0|" + "R 0 -7 7 0,.34 -8 11 0,.84 -8 11 5,.96 -8 12 0,1.5 -8 12 0,1.62 -8 13 8,1.72 -8 14 0,2.3 -8 14 0,2.8 -7 7 0|L 0 7 -7 0,.3 7 -10 5,.4 7 -11 0,1.5 7 -11 0,1.62 7 -13 8,1.72 7 -14 0,2.3 7 -14 0,2.8 7 -7 0"),
                        };
                        m.Allies.Add(mate); Stand(m, 168f, -66f, 206f, 16f, 160f, 84f, 30f, 142f, -176f, -26f, -96f, -116f, 62f, -128f, 236f, -52f, 96f, 40f); var seat = m.Foes.Select(f => f.Stand).ToArray();
                        m.Turn = (k, t) => Face(m.Foes[k], t, mate, o, b1 + seat[k].magnitude / v);
                        for (int k = 0; k < m.Foes.Count; k++)
                        {
                            var f = m.Foes[k]; Vector3 d = seat[k].normalized; float l = seat[k].magnitude, h1 = b1 + l / v, h2 = b2 + l / v, near = Mathf.Max(64f, l * 0.48f), h3 = b3 + near / (v * 1.25f);
                            f.Blows.Add(new BarMock.Blow { T = h1, Dur = 0.3f, Go = -d * (0.16f * (l - near)), Up = 20f, Stun = 0.2f }); f.Blows.Add(new BarMock.Blow { T = h2, Dur = 0.42f, Go = -d * (0.84f * (l - near)), Up = 34f, Stun = 0.3f, Hurts = true }); f.Blows.Add(new BarMock.Blow { T = h3, Dur = 0.8f, Go = d * 128f, Up = 62f + 6f * (k % 3), Stun = 1.2f, Hurts = true });
                            m.Hits.Add(Gold(h2, seat[k] - d * 10f, 0.7f, Ang(-d), 0f, 1f)); m.Hits.Add(Gold(h3, d * near, 1.4f, Ang(d), 0f, 3f));
                        }
                        m.Hits.Add(H(b1, 9f, -3f, 0.9f, 0f, 0.04f, 6f, 30f, 'h', true)); m.Hits.Add(H(b2, 9f, 4f, 1.1f, 0f, 0.05f, 8f, 30f, 'h', true)); m.Hits.Add(H(b3, 10f, 0f, 1.7f, 0f, 0.12f, 15f, 30f, 'h', true)); m.Hits.Add(Gold(b3 + 0.001f, o, 104f, 0f, 0f, 0f, 's'));
                        for (int i = 0; i < 5; i++) AtTank(m, 1.0f + 0.1f * i, seat[i] * 0.8f);
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; a.RzQuake(o, (t - b1) * v, 250f, 11f, 1, glow); a.RzQuake(o, (t - b2) * v, 265f, 17f, 2, glow); a.RzQuake(o, (t - b3) * v * 1.25f, 290f, 34f, 3, glow); a.RzQuake(o, (t - b3 - 0.1f) * v * 1.25f, 240f, 20f, 4, glow);
                            a.RzBreath(o, 130f, S(t, 1.3f, 1.55f) * (1f - S(t, 1.62f, b3)), glow); foreach (var b in new[] { b1, b2, b3 }) a.RzShout(o, t - b, b == b3 ? 190f : 80f, glow); a.RzMarks(m, t, k => b1 + seat[k].magnitude / v, glow, 0.9f);
                        };
                        return m;
                    }

                // ---- Shout Down: every shot in the air stops dead at the first shout, and goes home at the second ----
                case "roar-shout":
                    {
                        const float back = 1.66f, R = 235f;
                        m = new BarMock
                        {
                            Len = 2.9f, Zoom = 2.35f, Look = t => new V2(14f, -6f),
                            Body = C(InL + ",.42 24 -22 38,.5 22 -21 37,1.1 23 -21 38,1.3 8 -8 27,1.54 4 -10 30,1.58 4 -10 30,1.66 30 -6 35,1.8 27 -7 33,2.1 27 -7 33,2.6 11 -10 23|" + InH + ",.42 10 27 32,.5 9 26 31,1.1 9 26 32,1.3 8 8 24,1.58 2 12 24,1.66 -4 24 24,2.1 -3 23 24,2.6 9 12 21|" + InB + ",.42 50 50,1.1 50 50,1.3 -40 24,1.58 -30 20,1.66 50 20,2.1 46 16,2.6 -14 -14"
                                + "|" + InN + ",.42 -16,.5 -10,1.1 -12,1.3 26,1.56 36,1.66 18,1.8 14,2.1 12,2.6 4|" + InC + ",.42 3,.5 7,1.1 7,1.3 9,1.56 13,1.66 9,1.8 8,2.6 2|" + InW + ",.42 0,1.3 -12,1.56 -28,1.66 30,1.8 26,2.1 24,2.6 0|" + InU + OutU + "|" + InR + OutR + ",1.56 -8 12 0,1.66 -13 9 0,2.1 -13 9 0,2.6 -7 7 0|" + InF + OutF + ",1.5 7 -12 0,1.58 9 -9 7,1.66 17 -8 0,2.1 17 -8 0,2.6 7 -7 0"),
                        };
                        m.Allies.Add(mate); Stand(m, 196f, -84f, 232f, 4f, 188f, 92f, 20f, 152f, -204f, -44f, -84f, -142f, 84f, -146f); var seat = m.Foes.Select(f => f.Stand).ToArray(); m.Turn = (k, t) => Face(m.Foes[k], t, mate, o, 0.12f + 0.02f * k);
                        var held = new List<Vector3>(); var when = new List<float>(); var struck = new bool[seat.Length];
                        for (int i = 0; i < 46; i++)
                        {
                            int k = (i * 3) % seat.Length; Vector3 from = seat[k], aim = Dir(2.4f * i, 15f + 9f * (i % 3)); Vector3 d = (aim - from); float far = d.magnitude; d /= far; float t0 = -0.42f + 0.034f * i, stop = t0; const float sp = 250f;
                            while (stop < 1.4f && (stop < Yell || (from + d * (sp * (stop - t0))).magnitude > (stop - Yell) * 900f)) stop += 0.004f;  // (the shout goes out at 900 px a second)
                            float gone = sp * (stop - t0); if (gone > far - 34f || gone < 14f) continue; Vector3 at = from + d * gone; float ph = i * 1.9f, go = back + 0.02f + at.magnitude / 1300f, home = go + gone / 620f; Vector3 end = from;
                            held.Add(at); when.Add(stop); m.Balls.Add(new BarMock.Ball { At = s => On(s, t0, stop) ? from + d * (sp * (s - t0)) + V(0f, 0f, 24f) : (Vector3?)null });
                            m.Balls.Add(new BarMock.Ball { Ours = true, At = s => On(s, stop, go) ? at + V(1.3f * Mathf.Sin(s * 83f + ph), 1.3f * Mathf.Sin(s * 71f + ph), 24f + 8f * S(s, stop, stop + 0.4f) + 2f * Mathf.Sin(s * 6f + ph)) : On(s, go, home) ? Mix(at, end, L(s, go, home)) + V(0f, 0f, Mathf.Lerp(32f, 26f, L(s, go, home))) : (Vector3?)null });
                            m.Hits.Add(Gold(home, end, 0.95f, Ang(-d), 0f, 2f)); m.Foes[k].Blows.Add(new BarMock.Blow { T = home, Dur = 0.4f, Go = -d * (struck[k] ? 9f : 24f), Up = struck[k] ? 5f : 24f, Stun = 1f, Hurts = true }); struck[k] = true;
                        }
                        m.Hits.Add(Gold(Yell, o, 66f, 0f, 0.06f, 8f, 's')); m.Hits.Add(Gold(back, o, 80f, 0f, 0.09f, 11f, 's')); m.Hits.Add(Gold(back + 0.002f, o, R + 20f, 0f, 0f, 0f, 'w'));
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; a.RzBreath(o, 120f, Mathf.Max(S(t, 0.08f, 0.3f) * (1f - S(t, 0.34f, Yell)), S(t, 1.2f, 1.45f) * (1f - S(t, 1.56f, back))), glow); a.RzShout(o, t - Yell, R, glow); a.RzShout(o, t - back, R + 40f, glow); a.RzMarks(m, t, k => 0.1f + 0.03f * k, glow, 0.9f);
                            a.RzHum(o, R, t, S(t, Yell, Yell + 0.25f) * (1f - S(t, back, back + 0.1f)), glow); for (int i = 0; i < held.Count; i++) if (On(t, when[i], back + 0.05f)) a.RzHeld(held[i] + V(0f, 0f, 24f + 8f * S(t, when[i], when[i] + 0.4f)), t - when[i], S(t, 1.3f, back), i, glow);
                        };
                        return m;
                    }

                // ---- Echo: whoever hears it roars too, on and on through them, and the echoes come home as armour ----
                default:
                    {
                        if (id != "roar-echo") throw new Exception("no such move: " + id);
                        m = new BarMock
                        {
                            Len = 3.5f, Zoom = 2.3f, Look = t => new V2(50f, -2f),
                            Body = C(InL + OutL + ",1.25 -2 -28 35,1.5 18 -12 33,2.05 18 -12 33,2.25 10 -6 27,2.4 -2 -26 30,2.6 1 -24 29,3.1 11 -10 23|" + InH + OutH + ",1.25 -2 28 33,1.5 6 15 22,2.05 6 15 22,2.25 10 6 25,2.4 -2 26 28,2.6 1 24 27,3.1 9 12 21|" + InB + OutB + ",1.5 -6 0,2.05 -6 0,2.25 -50 40,2.4 60 30,2.6 56 26,3.1 -14 -14|" + InN + OutN + ",1.25 -20,1.5 6,2.05 4,2.25 24,2.4 -18,2.6 -12,3.1 4|" + InC + OutC + ",1.5 4,2.05 4,2.25 10,2.4 3,2.6 5,3.1 2|" + InW + "|" + InU + OutU + "|" + InR + OutR + ",3.1 -7 7 0|" + InF + OutF + ",3.1 7 -7 0"),
                        };
                        m.Allies.Add(V(-96f, 92f)); var al = m.Allies[0]; Stand(m, 92f, -18f, 84f, 46f, 152f, -52f, 158f, 20f, 146f, 84f, 216f, -18f, 222f, 56f, 214f, -88f, -84f, -44f, -140f, -84f, 20f, -96f); int n = m.Foes.Count;
                        var at = new float[n]; var from = new int[n]; for (int k = 0; k < n; k++) { at[k] = m.Foes[k].Stand.magnitude < 112f ? Yell + m.Foes[k].Stand.magnitude / 600f : 99f; from[k] = -1; }
                        const float wait = 0.13f, er = 92f;  // (each that's hit roars 0.13 s on, 92 px round)
                        for (int pass = 0; pass < n; pass++) for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) { float d = (m.Foes[a].Stand - m.Foes[b].Stand).magnitude; if (a != b && d < er && at[a] < 90f && at[a] + wait + d / 560f < at[b] - 0.001f) { at[b] = at[a] + wait + d / 560f; from[b] = a; } }
                        var order = Enumerable.Range(0, n).OrderBy(k => at[k]).ToArray(); int seats = Mathf.Min(8, n); const float call = 1.55f, rest = 2.02f;
                        m.Turn = (k, t) => Face(m.Foes[k], t, al, o, at[k] + 0.1f);
                        for (int k = 0; k < n; k++)
                        {
                            var f = m.Foes[k]; Vector3 src = from[k] < 0 ? o : m.Foes[from[k]].Stand, d = (f.Stand - src).normalized; f.Blows.Add(new BarMock.Blow { T = at[k], Dur = 0.35f, Go = d * 12f, Up = 20f, Stun = 1.2f, Hurts = true }); m.Hits.Add(Gold(at[k], f.Stand, 0.9f, Ang(d), 0f, 2f)); m.Hits.Add(Gold(at[k] + wait, f.Stand + d * 8f, er, 0f, 0f, 3.5f, 'w'));
                            for (int b = 0; b < n; b++) if (b != k && at[b] > at[k] + wait + 0.02f == false && (m.Foes[b].Stand - f.Stand).magnitude < er && at[b] < at[k] + wait) { float again = at[k] + wait + (m.Foes[b].Stand - f.Stand).magnitude / 560f; m.Foes[b].Blows.Add(new BarMock.Blow { T = again, Dur = 0.25f, Up = 8f, Hurts = true }); m.Hits.Add(Gold(again, m.Foes[b].Stand, 0.55f, Ang(m.Foes[b].Stand - f.Stand), 0f, 1f)); }
                        }
                        m.Hits.Add(Gold(Yell, o, 74f, 0f, 0.07f, 9f, 's')); m.Hits.Add(Gold(Yell + 0.002f, o, 122f, 0f, 0f, 0f, 'w'));
                        for (int i = 0; i < seats; i++) m.Hits.Add(H(rest + 0.03f * i, Mathf.Cos((i + 0.5f) * tau / seats) * 32f, Mathf.Sin((i + 0.5f) * tau / seats) * 32f, 0.6f, (i + 0.5f) * tau / seats, 0f, 2f, 28f, 'h', true)); m.Hits.Add(Gold(2.4f, o, 84f, 0f, 0.07f, 8f, 'w'));
                        for (int i = 0; i < 10; i++) AtTank(m, 1.95f + 0.1f * i, m.Foes[(i * 4) % n].Stand, 36f, 380f);
                        Func<int, float, Vector3> fly = (i, t) => { Vector3 a = m.Foes[order[i]].At(call), e = Dir((i + 0.5f) * tau / seats, 32f); float u = L(t, call + 0.02f * i, rest + 0.03f * i); u = u * u * (1.6f - 0.6f * u); Vector3 q = Mix(a, e, u) + V(0f, 0f, 26f + 54f * Mathf.Sin(MathX.Pi * u)); Vector3 w = (e - a).normalized; return q + V(-w.y, w.x) * (34f * Mathf.Sin(MathX.Pi * u) * (i % 2 == 0 ? 1f : -1f)); };
                        m.Plates = t =>
                        {
                            var ps = new List<BarMock.Plate>();
                            for (int i = 0; i < seats; i++) { float t0 = rest + 0.03f * i; if (t < t0) continue; float g = (i + 0.5f) * tau / seats + 0.9f * Mathf.Max(0f, t - 2.5f), pop = Out(t, t0, t0 + 0.14f); var p = Ring(o, g, 41f - 11f * pop + 6f * Hop(t, 2.38f, 2.62f), 19f, 25f * (0.6f + 0.4f * pop), 11f, 0.3f); p.Heat = 0.55f; p.Flash = Mathf.Max(1f - L(t, t0, t0 + 0.25f), 0.8f * Hop(t, 2.38f, 2.62f)); ps.Add(p); }
                            return ps;
                        };
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; a.RzBreath(o, 110f, S(t, 0.08f, 0.3f) * (1f - S(t, 0.34f, Yell)), glow); a.RzShout(o, t - Yell, 122f, glow); a.RzMarks(m, t, k => at[k], glow, 0.9f); a.RzShout(o, t - 2.4f, 70f, glow);
                            for (int k = 0; k < n; k++) { a.RzShout(m.Foes[k].At(t), t - at[k] - wait, er, glow, 0.72f); if (from[k] >= 0) a.RzSpan(m.Foes[from[k]].Stand, m.Foes[k].Stand, t - at[from[k]] - wait, at[k] - at[from[k]] - wait, glow); }
                            for (int i = 0; i < seats; i++) if (On(t, call - 0.25f, rest + 0.03f * i)) a.RzEcho(s => fly(i, s), t, call + 0.02f * i, S(t, call - 0.25f, call), glow);
                        };
                        return m;
                    }
            }
        }
        static int k0(float ph) => Mathf.RoundToInt(ph / 1.7f);
    }

    public partial class ArenaApp
    {
        static readonly Rgba RzDeep = new Rgba(0.42f, 0.06f, 0.03f), RzRed = new Rgba(0.95f, 0.2f, 0.07f), RzEmber = new Rgba(1f, 0.47f, 0.13f), RzGold = new Rgba(1f, 0.76f, 0.3f), RzPale = new Rgba(1f, 0.95f, 0.8f);
        static V2 RzAt(Vector3 p) => new V2(ZbHome.X + p.x, ZbHome.Y + p.y);
        static Vector3 RzIn(Vector3 p) => new Vector3(ZbHome.X + p.x, ZbHome.Y + p.y, Mathf.Max(0.6f, p.z));

        /// A hoop of sound in the air, square to `way`: a bright band and, `skirt` px long, what it drags behind it.
        void RzHoop(Vector3 mid, Vector3 way, float r, float w, Rgba col, float wob = 0f, float seed = 0f, int n = 30, float skirt = 0f)
        {
            Vector3 x = new Vector3(-way.y, way.x, 0f), y; x = x.magnitude < 0.01f ? new Vector3(1f, 0f, 0f) : x.normalized; y = Vector3.Cross(way, x).normalized; Color lit = EfInk(col), none = EfInk(col.WithAlpha(0f)), half = EfInk(col.WithAlpha(col.A * 0.45f)); Vector3[] was = null;
            for (int i = 0; i <= n; i++)
            {
                float g = i * MathX.Tau / n, q = r * (1f + wob * Mathf.Sin(g * 9f + seed)); Vector3 d = x * Mathf.Cos(g) + y * Mathf.Sin(g); Func<float, float, Vector3> at = (rr, b) => { Vector3 p = mid + d * rr - way * b; p.z = Mathf.Max(1f, p.z); return EfCam(p); }; var now = new[] { at(q - w * 0.5f, 0f), at(q + w * 0.5f, 0f), at(q, w * 0.5f), at(q, -w * 0.5f), at(q * 0.86f, skirt) };
                if (was != null) { EfQuadCam(was[0], now[0], now[1], was[1], lit, lit, lit, lit); EfQuadCam(was[2], now[2], now[3], was[3], lit, lit, lit, lit); if (skirt > 0f) EfQuadCam(was[1], now[1], now[4], was[4], half, half, none, none); }
                was = now;
            }
        }

        /// The breath before it: air and dust run in to its chest.
        public void RzBreath(Vector3 at, float r, float on, bool glow)
        {
            if (on <= 0.02f) return; V2 c = RzAt(at); EfBegin(c, 26f);
            if (glow) EfPuff(c, 30f, 30f * on, RzEmber.WithAlpha(0.6f * on));
            else
            {
                for (int i = 0; i < 30; i++) { float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 5) + ZbReal * 3.2f, 1f), g = EfNoise(i * 11) * MathX.Pi + 0.9f * u, l0 = 8f + r * (1f - u), l1 = l0 + 22f * (1f - 0.5f * u), z = 28f + 24f * EfNoise(i * 7) * (1f - u); V2 d = V2.FromAngle(g), e = V2.FromAngle(g - 0.16f); EfBar(new Vector3(c.X + d.X * l0, c.Y + d.Y * l0, z), new Vector3(c.X + e.X * l1, c.Y + e.Y * l1, z), 2.8f, 0.4f, RzPale.WithAlpha(u * on), RzEmber.WithAlpha(0f)); }
                for (int i = 0; i < 2; i++) { float u = Mathf.Repeat(ZbReal * 3.2f + 0.5f * i, 1f); EfWave(c, r * (1f - u) + 10f, 12f * u, RzEmber.WithAlpha(0.5f * u * on)); }
            }
            EfEnd();
        }

        /// A shout going out every way: a bubble of air, hoops in it, a wall of sound on the floor, streaks.
        public void RzShout(Vector3 at, float a, float r, bool glow, float k = 1f)
        {
            float life = 0.34f + r / 900f, u = a / life; if (a < 0f || u >= 1f) return; V2 c = RzAt(at); float fade = (1f - u) * (1f - u), grow = KnUp(u); EfBegin(c, 28f);
            if (glow) { EfPuff(c, 30f, r * (0.3f + 0.45f * grow), RzEmber.WithAlpha(0.6f * fade * k)); EfWave(c, r * grow, 34f * k, RzEmber.WithAlpha(0.4f * fade), 48); EfEnd(); return; }
            EfDome(c, r * grow * 0.96f, r * grow * 0.5f, RzEmber.WithAlpha(0.3f * fade * k));
            for (int i = 0; i < 3; i++) { float v = Mathf.Clamp01((a - 0.045f * i) / life), g = KnUp(v), f = 1f - v; if (v <= 0f) continue; EfWave(c, r * g, (44f - 11f * i) * k * f + 3f, (i == 0 ? RzEmber : i == 1 ? RzPale : RzRed).WithAlpha((0.95f - 0.2f * i) * f), 52, 0f, MathX.Tau, 0.5f); }
            for (int i = 0; i < 26; i++) { float g = i * MathX.Tau / 26f + 0.2f * EfNoise(i * 3), s = 0.75f + 0.3f * EfNoise(i * 7), l1 = r * grow * s, l0 = Mathf.Max(8f, l1 - 46f * k * (1f - u)), z = 26f + 20f * EfNoise(i * 13) * k; V2 d = V2.FromAngle(g); EfBar(new Vector3(c.X + d.X * l0, c.Y + d.Y * l0, z), new Vector3(c.X + d.X * l1, c.Y + d.Y * l1, z + 10f * u), 0.4f, 3.2f * k, RzGold.WithAlpha(0f), RzPale.WithAlpha(fade)); }
            EfEnd();
        }

        /// Each that hears it: a red "!" over it, popping up.
        public void RzMarks(BarMock m, float t, Func<int, float> when, bool glow, float last = 1f)
        {
            for (int k = 0; k < m.Foes.Count; k++)
            {
                float a = t - when(k); if (a < 0f || a > last) continue; float pop = KnUp(a / 0.12f) * (1f + 0.35f * Mathf.Max(0f, 1f - a / 0.22f)), al = 1f - Mathf.Clamp01((a - last + 0.2f) / 0.2f); Vector3 p = RzIn(m.Foes[k].At(t)); V2 c = new V2(p.x, p.y); float z = p.z + 52f + 4f * Mathf.Sin(a * 9f); EfBegin(c, z);
                if (glow) EfPuff(c, z + 8f, 13f * pop, RzRed.WithAlpha(0.55f * al));
                else { Vector3 lo = new Vector3(p.x, p.y, z + 2f), hi = new Vector3(p.x, p.y, z + 2f + 19f * pop); EfBar(lo, hi, 5f * pop, 9f * pop, RzDeep.WithAlpha(al), RzDeep.WithAlpha(al)); EfBar(lo + new Vector3(0f, 0f, 1f), hi - new Vector3(0f, 0f, 1.2f), 2.8f * pop, 6.4f * pop, RzEmber.WithAlpha(al), RzGold.WithAlpha(al)); EfBall(c, z - 4f, 4f * pop, RzDeep.WithAlpha(al), 9); EfBall(c, z - 4f, 2.8f * pop, RzGold.WithAlpha(al), 9); }
                EfEnd();
            }
        }

        // --- Iron Lion ---------------------------------------------------------------------------------------------------------

        struct RzTri { public Vector3 A, B, C; public Color Ca, Cb, Cc; public float D; }
        readonly List<RzTri> rzTris = new List<RzTri>();
        void RzAdd(Vector3 a, Vector3 b, Vector3 c, Rgba ca, Rgba cb, Rgba cc, Vector3 mid, float shine, bool both = false)
        {
            Vector3 n = Vector3.Cross(b - a, c - a); if (n.magnitude < 1e-4f) return; n = n.normalized; if (Vector3.Dot(n, a - mid) < 0f) n = -n; if (Vector3.Dot(n, a - pvCam) > 0f) { if (!both) return; n = -n; }
            Vector3 g = (a + b + c) * (1f / 3f) - pvCam; rzTris.Add(new RzTri { A = a, B = b, C = c, Ca = EfInk(EfLit(ca, n, shine)), Cb = EfInk(EfLit(cb, n, shine)), Cc = EfInk(EfLit(cc, n, shine)), D = Vector3.Dot(g, pvFwd) });
        }

        /// A lion's head of hot iron and embers: `s` px to its half, `jaw` (radians) open, its mane streaming back (`blow`: in its own roar).
        public void RzLion(Vector3 at, float yaw, float pitch, float s, float jaw, float blow, float al, bool glow)
        {
            Vector3 o = RzIn(at); V2 c = new V2(o.x, o.y); float t = ZbReal; o += new Vector3(EfNoise((int)(t * 60f)), EfNoise((int)(t * 60f) + 9), EfNoise((int)(t * 60f) + 21)) * (1.5f * blow);
            Vector3 F = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(pitch), Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch)), Y = new Vector3(-Mathf.Sin(yaw), Mathf.Cos(yaw), 0f), U = Vector3.Cross(F, Y);
            Func<float, float, float, Vector3> P = (x, y, z) => o + (F * x + Y * y + U * z) * s;
            if (glow)
            {
                EfBegin(c, o.z); EfPuff(c, o.z, s * 1.9f, RzRed.WithAlpha(0.26f * al)); Vector3 th = P(0.8f, 0f, -0.25f); EfPuff(new V2(th.x, th.y), th.z, s * (0.3f + 0.22f * blow), RzEmber.WithAlpha((0.3f + 0.3f * blow) * al)); for (int e = -1; e <= 1; e += 2) { Vector3 q = P(0.5f, e * 0.48f, 0.47f); EfPuff(new V2(q.x, q.y), q.z, s * 0.15f, RzGold.WithAlpha(0.6f * al)); } EfEnd(); return;
            }
            rzTris.Clear(); Vector3 mid = P(0.15f, 0f, 0.15f); Rgba hide = new Rgba(0.86f, 0.42f, 0.14f, al), lite = new Rgba(1f, 0.68f, 0.3f, al), dark = new Rgba(0.5f, 0.16f, 0.06f, al), ink = new Rgba(0.13f, 0.03f, 0.03f, al), eye = new Rgba(1f, 0.97f, 0.66f, al), hot = RzEmber.Mix(RzPale, 0.55f * blow).WithAlpha(al), bone = new Rgba(1f, 0.96f, 0.86f, al);
            // the mane: four rows of tufts, the back ones longest and darkest
            for (int row = 0; row < 4; row++)
            {
                int n = 15 + row; float x0 = 0.22f - 0.3f * row, r0 = 0.66f + 0.1f * row, len = 0.62f + 0.2f * row; Rgba root = (row == 0 ? hide : row == 1 ? new Rgba(0.8f, 0.3f, 0.09f) : row == 2 ? new Rgba(0.6f, 0.17f, 0.06f) : RzDeep).WithAlpha(al), tip = (row == 0 ? RzGold : row == 1 ? RzEmber : row == 2 ? RzRed : new Rgba(0.75f, 0.12f, 0.05f)).WithAlpha(al);
                for (int i = 0; i < n; i++)
                {
                    float g = (i + 0.5f * (row % 2)) * MathX.Tau / n, cy = Mathf.Cos(g), cz = Mathf.Sin(g), wave = 0.13f * Mathf.Sin(t * (9f + 15f * blow) + i * 1.9f + row * 1.3f), L1 = len * (0.9f + 0.22f * EfNoise(i * 7 + row * 31)) * (1f + 0.14f * blow), half = 0.19f + 0.03f * row, back = 0.45f + 0.16f * row + 0.55f * blow;
                    Vector3 foot = P(x0, cy * r0, 0.16f + cz * r0 * 0.94f), dir = (F * -back + Y * (cy + wave * cz) + U * (cz - wave * cy + 0.12f)).normalized, across = (Y * -cz + U * cy), top = foot + dir * (L1 * s) - F * (0.1f * s * blow), sh = foot + dir * (L1 * s * 0.45f); Vector3 ridge = sh + F * (0.13f * s), in_ = foot - dir * s;
                    RzAdd(foot - across * (half * 0.7f * s), sh - across * (half * s), ridge, root, root, root.Mix(tip, 0.45f), in_, 0.2f, true); RzAdd(foot + across * (half * 0.7f * s), sh + across * (half * s), ridge, root, root, root.Mix(tip, 0.45f), in_, 0.2f, true); RzAdd(foot - across * (half * 0.7f * s), foot + across * (half * 0.7f * s), ridge, root, root, root, in_, 0.1f, true);
                    RzAdd(sh - across * (half * s), top, ridge, root, tip, root.Mix(tip, 0.45f), in_, 0.25f, true); RzAdd(sh + across * (half * s), top, ridge, root, tip, root.Mix(tip, 0.45f), in_, 0.25f, true);
                }
            }
            float cj = Mathf.Cos(jaw), sj = Mathf.Sin(jaw);
            for (int e = -1; e <= 1; e += 2)
            {
                Func<float, float, float, Vector3> p = (x, y, z) => P(x, y * e, z), j = (x, y, z) => { float dx = x - 0.02f, dz = z + 0.2f; return P(0.02f + dx * cj + dz * sj, y * e, -0.2f - dx * sj + dz * cj); };
                Vector3 C0 = p(-0.6f, 0f, 0.98f), B0 = p(0.26f, 0f, 0.84f), N0 = p(0.9f, 0f, 0.5f), N1 = p(1.24f, 0f, 0.4f), N2 = p(1.27f, 0f, 0.16f), L0 = p(1.18f, 0f, -0.06f), C1 = p(-0.6f, 0.62f, 0.8f), T1 = p(0.04f, 0.7f, 0.62f), B1 = p(0.42f, 0.4f, 0.8f), K1 = p(0.1f, 0.82f, 0.08f), E0 = p(0.58f, 0.25f, 0.56f), E1 = p(0.34f, 0.62f, 0.48f), E2 = p(0.55f, 0.47f, 0.36f), M1 = p(0.9f, 0.25f, 0.43f), M2 = p(1.02f, 0.45f, 0.1f), L2 = p(0.3f, 0.6f, -0.2f), L1 = p(1.04f, 0.37f, -0.13f), N3 = p(1.2f, 0.19f, 0.36f), J1 = p(-0.6f, 0.78f, 0f), H0 = p(-0.25f, 0f, -0.02f);
                Action<Vector3, Vector3, Vector3, Rgba> T = (a, b, d, k) => RzAdd(a, b, d, k, k, k, mid, 0.35f);
                T(C0, C1, B1, hide); T(C0, B1, B0, lite); T(C1, T1, B1, hide); T(B0, B1, E0, lite); T(B0, E0, M1, lite); T(B0, M1, N0, hide); T(N0, M1, N3, lite); T(N0, N3, N1, hide); T(B1, T1, E1, lite); T(B1, E1, E0, dark); T(E0, E2, M1, hide); T(E2, M2, M1, lite); T(E1, K1, E2, hide); T(E2, K1, M2, hide); T(T1, K1, E1, hide); T(C1, J1, T1, dark); T(T1, J1, K1, dark); T(K1, L2, M2, hide); T(M2, L2, L1, dark); T(M1, M2, N3, lite); T(N3, M2, L1, lite); T(N3, L1, L0, hide); T(J1, L2, K1, dark);
                RzAdd(N1, N3, N2, ink, ink, ink, mid, 0.5f); RzAdd(N3, L0, N2, ink, ink, ink, mid, 0.3f);
                { Vector3 n = Vector3.Cross(E1 - E0, E2 - E0).normalized; if (Vector3.Dot(n, E0 - mid) < 0f) n = -n; Vector3 k = n * (0.02f * s); RzAdd(E0, E1, E2, ink, ink, ink, mid, 0f); Vector3 g = (E0 + E1 + E2) * (1f / 3f) + k; var q = rzTris.Count; RzAdd(Vector3.Lerp(g, E0 + k, 0.8f), Vector3.Lerp(g, E1 + k, 0.8f), Vector3.Lerp(g, E2 + k, 0.62f), eye, eye, eye, mid, 0f); if (rzTris.Count > q) { var w = rzTris[q]; w.Ca = w.Cb = w.Cc = EfInk(eye); w.D -= 2f; rzTris[q] = w; } }
                // the throat, lit from inside; the roof, the tongue, the lower jaw
                RzAdd(L0, L1, H0, RzRed.WithAlpha(al), RzRed.WithAlpha(al), hot, mid, 0f, true); RzAdd(L1, L2, H0, RzRed.WithAlpha(al), RzDeep.WithAlpha(al), hot, mid, 0f, true);
                Vector3 JH = j(0f, 0.6f, -0.2f), JC = j(0.95f, 0.3f, -0.2f), JT = j(1.08f, 0f, -0.18f), CH = j(0.98f, 0f, -0.52f), JB = j(0.1f, 0.48f, -0.58f), CS = j(0.9f, 0.24f, -0.48f), B2 = j(0.1f, 0f, -0.64f), H1 = j(0f, 0f, -0.3f), TG = j(0.9f, 0f, -0.2f), TS = j(0.5f, 0.26f, -0.22f), jm = j(0.5f, 0f, -0.38f);
                Action<Vector3, Vector3, Vector3, Rgba> J = (a, b, d, k) => RzAdd(a, b, d, k, k, k, jm, 0.3f); J(JH, JB, CS, dark); J(JH, CS, JC, hide); J(JC, CS, CH, lite); J(JC, CH, JT, lite); J(JB, CS, CH, dark); J(JB, CH, B2, dark);
                RzAdd(JT, JC, H1, RzRed.WithAlpha(al), RzDeep.WithAlpha(al), hot, j(0.5f, 0f, -0.6f), 0f, true); RzAdd(JC, JH, H1, RzDeep.WithAlpha(al), RzDeep.WithAlpha(al), hot, j(0.5f, 0f, -0.6f), 0f, true); RzAdd(H1, TS, TG, hot, RzRed.WithAlpha(al), RzEmber.WithAlpha(al), j(0.5f, 0f, -0.6f), 0.2f, true); RzAdd(JH, L2, H1, RzDeep.WithAlpha(al), RzDeep.WithAlpha(al), hot, mid, 0f, true); RzAdd(L2, H0, H1, RzDeep.WithAlpha(al), hot, hot, mid, 0f, true);
                Action<Vector3, Vector3, float> fang = (foot, top, w) => { Vector3 ax = (top - foot), x = Vector3.Cross(ax, F).normalized * (w * s), y = Vector3.Cross(ax, x).normalized * (w * s); Vector3 m = foot + ax * 0.3f; for (int i = 0; i < 4; i++) { float g0 = i * MathX.Tau / 4f, g1 = g0 + MathX.Tau / 4f; RzAdd(foot + x * Mathf.Cos(g0) + y * Mathf.Sin(g0), foot + x * Mathf.Cos(g1) + y * Mathf.Sin(g1), top, bone, bone, Rgba.White.WithAlpha(al), m, 0.6f); } };
                fang(p(1.02f, 0.3f, -0.08f), p(1.06f, 0.29f, -0.56f), 0.085f); fang(p(1.13f, 0.1f, -0.06f), p(1.15f, 0.1f, -0.22f), 0.05f); fang(j(0.96f, 0.22f, -0.2f), j(0.98f, 0.22f, 0.2f), 0.075f); fang(j(1.03f, 0.08f, -0.18f), j(1.05f, 0.08f, -0.05f), 0.045f); for (int i = 0; i < 3; i++) { fang(p(0.82f - 0.19f * i, 0.42f + 0.05f * i, -0.13f), p(0.82f - 0.19f * i, 0.4f + 0.05f * i, -0.34f), 0.06f); fang(j(0.74f - 0.19f * i, 0.36f + 0.06f * i, -0.2f), j(0.74f - 0.19f * i, 0.35f + 0.06f * i, -0.03f), 0.055f); }
                Vector3 e0 = p(-0.34f, 0.44f, 0.9f), e1 = p(-0.3f, 0.78f, 0.7f), e2 = p(-0.5f - 0.18f * blow, 0.82f, 1.24f), e3 = p(-0.55f, 0.62f, 0.8f); RzAdd(e0, e1, e2, dark, dark, hide, mid, 0.1f, true); RzAdd(e0, e3, e2, hide, hide, lite, mid, 0.3f, true); RzAdd(e1, e3, e2, hide, hide, lite, mid, 0.3f, true);
            }
            rzTris.Sort((a, b) => b.D.CompareTo(a.D)); EfBegin(c, o.z); EfSolidAt(c); foreach (var q in rzTris) EfTriCam(EfCam(q.A), EfCam(q.B), EfCam(q.C), q.Ca, q.Cb, q.Cc); EfSolidDone();
            for (int i = 0; i < 34; i++) { float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 3) + t * (1.1f + 1.3f * blow), 1f), g = EfNoise(i * 11) * MathX.Pi; Vector3 q = P(-0.5f - (1.1f + 1.3f * blow) * u, Mathf.Cos(g) * (0.9f + 0.5f * u), 0.2f + Mathf.Sin(g) * (0.9f + 0.4f * u) + 0.35f * u); EfBall(new V2(q.x, q.y), q.z, 2.6f * (1f - u) * s / 50f, RzGold.Mix(RzRed, u).WithAlpha(al * (1f - u)), 6); }
            EfEnd();
        }

        /// What comes out of its mouth: hoops of sound growing down the cone, walls of it over the floor, fire in them, the floor torn.
        public void RzBlast(Vector3 from, float aim, float a, float lasts, bool glow)
        {
            if (a < 0f || a > lasts + 0.5f) return; Vector3 o = RzIn(from), way = new Vector3(Mathf.Cos(aim), Mathf.Sin(aim), 0f); V2 c = new V2(o.x, o.y); const float far = 330f, half = 0.6f; float end = 1f - Mathf.Clamp01((a - lasts) / 0.5f), reach = Mathf.Min(far, a * 720f); int n = 11;
            for (int i = 0; i < n + 6; i++)
            {
                float s = a - 0.085f * i; if (s < 0f || 0.085f * i > lasts - 0.1f) continue; float r = 720f * s, u = r / far; if (u >= 1f) continue; float f = Mathf.Min(1f, u * 7f) * (1f - u * u); V2 q = c + V2.FromAngle(aim) * r; EfBegin(q, 40f);
                if (glow) { EfWave(c, r + 10f, 52f, RzEmber.WithAlpha(0.28f * f), 20, aim - half, 2f * half); EfEnd(); continue; }
                EfWave(c, r + 12f, 30f + 44f * u, (i % 2 == 0 ? RzEmber : RzGold).WithAlpha(0.72f * f), 26, aim - half * (0.75f + 0.25f * u), 2f * half * (0.75f + 0.25f * u), 0.55f); EfWave(c, r + 8f, 12f + 10f * u, RzPale.WithAlpha(0.8f * f), 26, aim - half * 0.9f, 1.8f * half, 0.4f);
                RzHoop(new Vector3(q.X, q.Y, Mathf.Lerp(74f, 48f, u)), way, 15f + 62f * u, 5.5f, RzPale.Mix(RzEmber, u).WithAlpha(0.95f * f), 0.05f, s * 60f, 40, 26f + 30f * u); EfEnd();
            }
            EfBegin(c + V2.FromAngle(aim) * 120f, 30f);
            if (!glow)
            {
                EfDown(); for (int i = 0; i < 7; i++) { float g = aim + half * 0.92f * (i - 3f) / 3f, l = Mathf.Max(0f, reach - 40f - 24f * Mathf.Abs(EfNoise(i * 7))); if (l > 10f) ZbRip(c + V2.FromAngle(g) * 26f, g, l, 8, 7f, i * 13 + 5, end); } EfUp();
                if (a < lasts + 0.15f) for (int i = 0; i < 46; i++) { float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 3) + a * 2.3f, 1f); if (u * far > reach || a - u * far / 720f > lasts) continue; float g = aim + half * 0.95f * EfNoise(i * 17), z = Mathf.Lerp(62f, 34f, u) + (10f + 34f * u) * EfNoise(i * 23); V2 d = V2.FromAngle(g), p = c + d * (u * far), q = c + d * (u * far + 30f); EfBar(new Vector3(p.X, p.Y, Mathf.Max(3f, z)), new Vector3(q.X, q.Y, Mathf.Max(3f, z)), 0.5f, 4f * (1f - 0.6f * u), RzEmber.WithAlpha(0f), (i % 3 == 0 ? RzPale : RzGold).WithAlpha(1f - u * u)); }
                for (int i = 0; i < 18; i++) { float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 5) + a * 1.2f, 1f); if (u * far > reach) continue; V2 q = c + V2.FromAngle(aim + half * EfNoise(i * 19)) * (u * far); EfPuff(q, 6f + 20f * u, 9f + 20f * u, new Rgba(0.58f, 0.5f, 0.46f, 0.26f * (1f - u) * end)); }
                for (int i = 0; i < 16; i++) { float s = a - 0.05f * i; if (s < 0f || s > 0.7f) continue; V2 q = c + V2.FromAngle(aim + half * 0.9f * EfNoise(i * 29)) * (60f + 330f * s); ZbChunk(q, 110f * s - 190f * s * s, 3.4f + 1.4f * EfNoise(i), i); }
            }
            EfEnd();
        }
        /// A furrow: torn floor, embers in it cooling with `cool`.
        void ZbRip(V2 at, float g, float len, int n, float wide, int seed, float cool)
        {
            V2 was = at; for (int k = 1; k <= n; k++) { V2 q = at + V2.FromAngle(g + 0.045f * EfNoise(seed + k)) * (len * k / n); float w = wide * (1f - 0.7f * k / n); Line(was, q, w, ZbInk.WithAlpha(0.8f * Mathf.Min(1f, cool * 2f))); Line(was, q, w * 0.42f, RzEmber.WithAlpha(0.95f * cool)); was = q; }
        }
        void ZbChunk(V2 at, float z, float size, int seed) { if (z < 0f) return; EfUp(z + 3f); EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), RzEmber.WithAlpha(0.6f), 1f); }

        // --- Chain Gang --------------------------------------------------------------------------------------------------------

        /// An iron chain: links flat and edge on in turn, hanging by `sag`, shaking by `buzz`, red hot by `hot`.
        public void RzChain(Vector3 a, Vector3 b, float size, float sag, float buzz, float hot, float al, bool glow, int seed)
        {
            a = RzIn(a); b = RzIn(b); Vector3 d = b - a; float len = d.magnitude + sag * 0.7f; if (al <= 0.02f || len < 6f) return; Vector3 side = new Vector3(-d.y, d.x, 0f).normalized; float t = ZbReal; hot = Mathf.Clamp01(hot);
            Func<float, Vector3> way = u => { float m = Mathf.Sin(MathX.Pi * u); Vector3 p = a + d * u + side * (buzz * m * Mathf.Sin(u * 15f - t * 57f + seed)); p.z = Mathf.Max(2.5f, p.z - sag * m + 0.8f * buzz * m * Mathf.Sin(u * 12f + t * 49f + seed)); return p; };
            V2 c = new V2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f); EfBegin(c, (a.z + b.z) * 0.5f);
            if (glow) { if (hot > 0.05f) { Vector3 q = way(0f); for (int i = 1; i <= 8; i++) { Vector3 p = way(i / 8f); EfBar(q, p, size * 2f, size * 2f, RzEmber.WithAlpha(0.5f * hot * al), RzEmber.WithAlpha(0.5f * hot * al)); q = p; } } EfEnd(); return; }
            EfDown(); { Vector3 q = way(0f); for (int i = 1; i <= 8; i++) { Vector3 p = way(i / 8f); Line(new V2(q.x, q.y + 2f), new V2(p.x, p.y + 2f), size * 0.8f, new Rgba(0f, 0f, 0f, 0.3f * al)); q = p; } } EfUp();
            float pitch = size * 1.5f; int n = Mathf.Max(1, Mathf.CeilToInt(len / pitch)); Rgba edge = new Rgba(0.13f, 0.14f, 0.18f).Mix(RzRed, 0.8f * hot).WithAlpha(al), steel = new Rgba(0.62f, 0.67f, 0.78f).Mix(RzGold, 0.9f * hot).WithAlpha(al); float L = size * 1.02f, th = size * 0.36f, e = 0.5f * pitch / len;
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n; Vector3 m = way(u), v = (way(Mathf.Min(1f, u + e)) - way(Mathf.Max(0f, u - e))).normalized; Rgba k = pass == 0 ? edge : steel; float w = pass == 0 ? th * 1.7f : th * 0.85f;
                if (i % 2 != 0) { EfBar(m - v * (L * (pass == 0 ? 1.05f : 0.95f)), m + v * (L * (pass == 0 ? 1.05f : 0.95f)), w * 1.25f, w * 1.25f, k, k); continue; }
                Vector3 x = Vector3.Cross(v, pvFwd).normalized, s = x * (size * 0.5f), h = x * (size * 0.24f), mm = v * (L * 0.55f), end = v * L;
                for (int z = -1; z <= 1; z += 2) { EfBar(m - mm + s * z, m + mm + s * z, w, w, k, k); EfBar(m + mm + s * z, m + end + h * z, w, w, k, k); EfBar(m - mm + s * z, m - end + h * z, w, w, k, k); EfBar(m + end * z - h, m + end * z + h, w, w, k, k); }
            }
            EfEnd();
        }
        /// The hook at its head, flying.
        public void RzHook(Vector3 at, Vector3 way, float al, bool glow)
        {
            Vector3 p = RzIn(at), x = new Vector3(-way.y, way.x, 0f).normalized; V2 c = new V2(p.x, p.y); EfBegin(c, p.z); if (glow) EfPuff(c, p.z, 16f, RzEmber.WithAlpha(0.7f * al)); else { EfCrystal(p - way * 8f, p + way * 17f, 5.5f, new Rgba(0.3f, 0.33f, 0.4f), new Rgba(0.85f, 0.88f, 0.95f)); for (int s = -1; s <= 1; s += 2) EfCrystal(p + way * 7f, p - way * 7f + x * (s * 13f), 3.4f, new Rgba(0.3f, 0.33f, 0.4f), new Rgba(0.85f, 0.88f, 0.95f)); } EfEnd();
        }
        /// An iron band shut round one of them.
        public void RzCollar(Vector3 at, float r, float hot, float al, bool glow)
        {
            if (al <= 0.02f) return; Vector3 p = RzIn(at); V2 c = new V2(p.x, p.y); hot = Mathf.Clamp01(hot); EfBegin(c, p.z); if (glow) { EfPuff(c, p.z, r * 1.4f, RzEmber.WithAlpha(0.5f * hot * al)); EfEnd(); return; }
            for (int pass = 0; pass < 2; pass++) { Vector3 was = Vector3.zero; Rgba k = (pass == 0 ? new Rgba(0.13f, 0.14f, 0.18f).Mix(RzRed, 0.8f * hot) : new Rgba(0.66f, 0.71f, 0.82f).Mix(RzGold, 0.9f * hot)).WithAlpha(al); for (int i = 0; i <= 18; i++) { float g = i * MathX.Tau / 18f; Vector3 q = p + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 0f); if (i > 0) EfBar(was, q, pass == 0 ? 7f : 3.6f, pass == 0 ? 7f : 3.6f, k, k); was = q; } } EfEnd();
        }
        /// The links, burst and flying.
        public void RzBits(Vector3 at, float a, int n, bool glow)
        {
            if (a < 0f || a > 0.8f || glow) return; V2 c = RzAt(at); EfBegin(c, 20f);
            for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + EfNoise(i), sp = 120f + 130f * Mathf.Abs(EfNoise(i * 3)), z = 14f + (170f + 60f * EfNoise(i * 5)) * a - 420f * a * a; if (z < 2f) continue; V2 q = c + V2.FromAngle(g) * (20f + sp * a); float w = a * 17f + i; Vector3 m = new Vector3(q.X, q.Y, z), d = new Vector3(Mathf.Cos(w), 0.4f * Mathf.Sin(w * 0.7f), Mathf.Sin(w)) * 7f; EfBar(m - d, m + d, 7f, 7f, new Rgba(0.13f, 0.14f, 0.18f), new Rgba(0.13f, 0.14f, 0.18f)); EfBar(m - d * 0.9f, m + d * 0.9f, 3.6f, 3.6f, new Rgba(0.7f, 0.75f, 0.86f).Mix(RzGold, 1f - a), new Rgba(0.7f, 0.75f, 0.86f).Mix(RzGold, 1f - a)); } EfEnd();
        }

        // --- War Drum ----------------------------------------------------------------------------------------------------------

        /// The floor's own wave at `r` px: slabs of it thrown up in a ring and dropped again, embers under them.
        public void RzQuake(Vector3 at, float r, float far, float high, int seed, bool glow)
        {
            if (r < 20f || r > far + 46f) return; V2 c = RzAt(at); float f = 1f - Mathf.Clamp01((r - far * 0.55f) / (far * 0.5f));
            if (glow) { EfWave(c, Mathf.Min(far, r), high * 1.6f, RzEmber.WithAlpha(0.45f * f), 48); return; }
            EfBegin(c); EfDown(); Arc(c, Mathf.Min(far, r), 9f, RzEmber.WithAlpha(0.8f * f), 64); Arc(c, Mathf.Max(4f, r - 16f), 18f, ZbInk.WithAlpha(0.5f * f), 64); EfUp(); EfEnd(); if (r < far) EfWave(c, r + 8f, high * 1.1f, RzGold.WithAlpha(0.75f * f), 52, 0f, MathX.Tau, 0.5f);
            for (int ring = Mathf.Max(1, Mathf.FloorToInt((r - 56f) / 21f)); ring * 21f + 8f <= Mathf.Min(r, far); ring++)  // (each ring of slabs stays where it is: the wave runs through them)
            {
                float rr = ring * 21f + 8f, u = Mathf.Clamp01((r - rr) / 52f), up = high * Mathf.Sin(MathX.Pi * u) * (0.55f + 0.45f * f); if (up < 0.6f) continue; int n = Mathf.Max(6, Mathf.RoundToInt(MathX.Tau * rr / 25f));
                for (int i = 0; i < n; i++) { float g = (i + 0.5f * (ring % 2)) * MathX.Tau / n + 0.05f * EfNoise(i + ring * 31), h = up * (0.75f + 0.4f * EfNoise(i * 7 + ring * 13 + seed)); RzSlab(c + V2.FromAngle(g) * (rr + 3f * EfNoise(i * 3 + ring)), g, 9.4f + 1.6f * EfNoise(i * 5 + ring), 8.6f, h, (0.55f - 1.0f * u) * Mathf.Min(1f, high / 20f), i * 3 + ring); }
            }
            for (int i = 0; i < 20; i++) { float g = i * MathX.Tau / 20f + 0.3f * EfNoise(i + seed); EfPuff(c + V2.FromAngle(g) * (r - 14f), 7f, 11f + high * 0.3f, new Rgba(0.56f, 0.54f, 0.56f, 0.24f * f)); }
        }
        /// One slab, `h` px up and tipped by `tip` away from the middle.
        void RzSlab(V2 at, float g, float wide, float deep, float h, float tip, int seed)
        {
            Vector3 o = new Vector3(at.X, at.Y, h), d = new Vector3(Mathf.Cos(g) * Mathf.Cos(tip), Mathf.Sin(g) * Mathf.Cos(tip), Mathf.Sin(tip)), s = new Vector3(-Mathf.Sin(g), Mathf.Cos(g), 0f), n = Vector3.Cross(d, s), low = new Vector3(0f, 0f, 0f); float k = 0.9f + 0.16f * EfNoise(seed * 7); Rgba top = new Rgba(0.4f * k, 0.43f * k, 0.5f * k), side = new Rgba(0.24f, 0.25f, 0.31f), under = RzEmber.Mix(RzDeep, 0.35f);
            Vector3[] q = { o + d * deep + s * wide, o + d * deep - s * wide, o - d * deep - s * wide, o - d * deep + s * wide }; Vector3 mid = o - n * 4f; float th = 8f; EfBegin(at, h); EfSolidAt(at);
            for (int i = 0; i < 4; i++) { Vector3 a = q[i], b = q[(i + 1) % 4], a1 = a - n * th, b1 = b - n * th; a1.z = Mathf.Max(0.3f, a1.z); b1.z = Mathf.Max(0.3f, b1.z); EfFacet(a, b, b1, mid, side, side, under, 0.1f); EfFacet(a, b1, a1, mid, side, under, under, 0.1f); }
            EfFacet(q[0], q[1], q[2], mid, top, 0.25f); EfFacet(q[0], q[2], q[3], mid, top, 0.25f); EfSolidDone(); EfEnd();
        }

        // --- Shout Down --------------------------------------------------------------------------------------------------------

        /// The note it holds: ripples standing in the floor and the air, trembling.
        public void RzHum(Vector3 at, float r, float t, float on, bool glow)
        {
            if (on <= 0.02f) return; V2 c = RzAt(at); if (glow) { EfWave(c, r, 20f, RzEmber.WithAlpha(0.3f * on), 48); return; }
            EfBegin(c); EfDown(); FanGradient(c, r, RzEmber.WithAlpha(0.03f * on), RzEmber.WithAlpha(0.16f * on), 48); for (int i = 1; i <= 7; i++) Arc(c, r * i / 7f + 2.5f * Mathf.Sin(t * 74f + i * 2.1f), 2.4f, (i % 2 == 0 ? RzGold : RzEmber).WithAlpha((0.28f + 0.2f * Mathf.Sin(t * 41f + i)) * on), 64); EfUp(); EfEnd();
            EfWave(c, r + 2f * Mathf.Sin(t * 74f), 26f, RzEmber.WithAlpha(0.6f * on), 52, 0f, MathX.Tau, -0.1f); EfDome(c, r, r * 0.42f, RzEmber.WithAlpha(0.1f * on));
        }
        /// A shot stopped in the air: rings of sound round it, squeezing as the second shout comes.
        public void RzHeld(Vector3 at, float a, float squeeze, int seed, bool glow)
        {
            Vector3 p = RzIn(at); V2 c = new V2(p.x, p.y); float pop = 1f - Mathf.Clamp01(a / 0.2f); EfBegin(c, p.z); if (glow) EfPuff(c, p.z, 13f + 16f * pop + 8f * squeeze, RzGold.WithAlpha(0.35f + 0.5f * Mathf.Max(pop, squeeze)));
            else for (int i = 0; i < 2; i++) { float w = ZbReal * (i == 0 ? 7f : -5f) + seed; Vector3 n = new Vector3(Mathf.Cos(w) * 0.6f, Mathf.Sin(w) * 0.6f, 0.8f); RzHoop(p, n, (9f + 3f * i) * (1f - 0.3f * squeeze) + 13f * pop, 1.7f + squeeze, (i == 0 ? RzGold : RzPale).WithAlpha(0.9f), 0f, 0f, 12); }
            EfEnd();
        }

        // --- Echo --------------------------------------------------------------------------------------------------------------

        /// One's roar running on to the next: a few curved fronts between them.
        public void RzSpan(Vector3 a, Vector3 b, float age, float takes, bool glow)
        {
            float u = age / Mathf.Max(0.05f, takes); if (u < 0f || u > 1.6f || glow) return; Vector3 d = b - a; d.z = 0f; float len = d.magnitude, g = Mathf.Atan2(d.y, d.x); V2 c = RzAt(a); for (int i = 0; i < 4; i++) { float v = u - 0.16f * i; if (v > 0.1f && v < 1f) EfWave(c, len * v, 34f, RzPale.WithAlpha(0.85f * (1f - 0.5f * v)), 10, g - 0.3f, 0.6f, 0.3f, 8f); }
        }
        /// An echo on its way home: a ring of it on edge, its tail behind.
        public void RzEcho(Func<float, Vector3> way, float t, float from, float on, bool glow)
        {
            Vector3 p = RzIn(way(t)); V2 c = new V2(p.x, p.y); EfBegin(c, p.z); if (glow) EfPuff(c, p.z, 24f * on, RzEmber.WithAlpha(0.7f * on));
            else { Vector3 was = p; for (int i = 1; i <= 9; i++) { float s = t - 0.016f * i; if (s < from) break; Vector3 q = RzIn(way(s)); EfBar(was, q, 9f * (1f - (i - 1) / 9f), 9f * (1f - i / 9f), RzGold.Mix(RzRed, i / 9f).WithAlpha(1f - (i - 1) / 9f), RzGold.Mix(RzRed, i / 9f).WithAlpha(1f - i / 9f)); was = q; } EfBall(c, p.z, 7f * on, RzGold, 12); EfBall(c, p.z + 1f, 4f * on, RzPale, 10); float w = ZbReal * 13f; RzHoop(p, new Vector3(Mathf.Cos(w) * 0.7f, Mathf.Sin(w) * 0.7f, 0.7f), 13f * on, 2.2f, RzPale, 0f, 0f, 14); }
            EfEnd();
        }
    }
}
