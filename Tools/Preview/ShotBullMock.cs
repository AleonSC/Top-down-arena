using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
// The Tank Soldier's Bulldoze rework acted out (bullmock.sh; Docs/BulldozeRework.md says what each option is): more of ShotBarrierMock.cs's moves, by the same real figure in the same
// arena. A mockup: nothing is played by the game's rules. "bull-today" is the game's own Bulldoze, drawn by its own code.
namespace Arena
{
    public static partial class BarMocks
    {
        static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static float Deg(float rad) => rad * Mathf.Rad2Deg;

        /// The feet running from `a` to `b`, a stride every `cyc` s, as keys for the pose: right, then left.
        static string[] Strides(float a, float b, float cyc, float far = 12f, float lift = 9f, float wide = 6f)
        {
            string r = "", l = "";
            for (float t = a; t <= b + 0.001f; t += cyc / 8f)
            {
                float g = (t - a) / cyc * MathX.Tau;
                r += "," + F(t) + " " + F(-far * Mathf.Cos(g)) + " " + F(wide) + " " + F(Mathf.Max(0f, lift * Mathf.Sin(g))); l += "," + F(t) + " " + F(far * Mathf.Cos(g)) + " " + F(-wide) + " " + F(Mathf.Max(0f, -lift * Mathf.Sin(g)));
            }
            return new[] { r, l };
        }

        /// When `way` first comes within `near` of `at`, from `a` to `b` (99: never).
        static float Meets(Func<float, Vector3> way, Vector3 at, float near, float a, float b) { for (float t = a; t < b; t += 0.004f) { Vector3 d = way(t) - at; d.z = 0f; if (d.magnitude <= near) return t; } return 99f; }

        static BarMock.Foe Foe(BarMock m, EnemyType type, Vector3 at, Func<float, Vector3> walk = null) { var f = new BarMock.Foe { Type = type, Stand = at, Walk = walk }; m.Foes.Add(f); return f; }
        static void Thrown(BarMock m, BarMock.Foe f, float t, Vector3 go, float up, float dur = 0.5f, float size = 1.1f, float stop = 0.03f, float shake = 4f, bool gold = true)
        {
            Vector3 p = f.At(t); f.Blows.Add(new BarMock.Blow { T = t, Dur = dur, Go = go, Up = up, Stun = 1f, Hurts = true }); m.Hits.Add(H(t, p.x - 6f, p.y, size, Ang(go), stop, shake, p.z + 26f, 'h', gold));
        }
        /// A shot from `from`, set off at `t`, stopped by what stands at `to(t)`, `R` in front of it.
        static void Stopped(BarMock m, float t, Vector3 from, Func<float, Vector3> to, float R, float until, float speed = 330f)
        {
            float meet = t; Vector3 mid; do { meet += 0.004f; mid = to(meet); mid.z = 0f; } while ((mid - from).magnitude - R > speed * (meet - t) && meet < until); if (meet >= until) return;
            Vector3 d = (mid - from).normalized, end = mid - d * R; float t1 = meet; m.Balls.Add(new BarMock.Ball { At = s => On(s, t, t1) ? Mix(from, end, L(s, t, t1)) + V(0f, 0f, 24f) : (Vector3?)null }); m.Hits.Add(H(t1, end.x, end.y, 0.6f, Ang(-d), 0f, 0.8f, 26f, 'b'));
        }

        static BarMock Bull(string id)
        {
            BarMock m;
            switch (id)
            {
                // ---- Today: 262 px in a third of a second, and everyone beside the line is nudged aside ----
                case "bull-today":
                    {
                        Func<float, Vector3> way = t => V(-120f + 750f * Mathf.Clamp(t - TodayAt, 0f, 0.35f), 0f);
                        m = new BarMock { Len = 2.0f, Zoom = 2.3f, Turn = 0.3f, Look = t => V(20f, 0f), Base = way, Cast = AbilityId.Bulldoze };
                        foreach (var at in new[] { V(-20f, -10f), V(36f, 16f), V(70f, -18f), V(112f, 10f), V(190f, -50f), V(196f, 44f) }) Foe(m, EnemyType.Grunt, at);
                        foreach (var f in m.Foes.Take(4)) { float s = f.Stand.y < 0f ? -1f : 1f; f.Blows.Add(new BarMock.Blow { T = TodayAt + 0.02f, Dur = 0.3f, Go = V(0f, 70f * s), Stun = 0.3f, Hurts = true }); }
                        return m;
                    }

                // ---- Dozer Blade: a steel blade unfolds off the gun; they pile up on it, and it heaves the whole heap ----
                case "blade":
                    {
                        const float drop = 0.3f, go = 0.5f, stop = 1.5f, heave = 1.74f; Func<float, float> run = t => L(t, go, stop); Func<float, Vector3> way = t => { float u = run(t); return V(-150f + 300f * (0.45f * u * u * (2f - u) + 0.55f * u), 0f); };
                        var st = Strides(go, stop - 0.05f, 0.27f, 13f, 9f, 7f);
                        m = new BarMock
                        {
                            Len = 3.3f, Zoom = 2.35f, Turn = 0.5f, Look = t => V(way(t).x * 0.55f + 34f + 40f * S(t, heave, heave + 0.5f), 0f), Base = way,
                            Body = C("h 0 9 12 21,.16 4 10 40,.3 15 11 22,.5 15 11 25,1.5 16 11 25,1.66 10 11 15,1.76 16 10 44,2.1 15 10 42,2.5 12 11 26,3.1 9 12 21|b 0 -14 -14,.16 -70 10,.3 -90 0,2.1 -90 0,2.5 -60 0,3.1 -14 -14|g 0 0,.14 1,2.2 1,2.5 0|l 0 11 -10 23,3.1 11 -10 23"
                                + "|n 0 4,.16 -12,.3 20,.5 30,1.45 34,1.58 20,1.66 40,1.76 -16,2.1 -10,2.5 6,3.1 4|c 0 2,.16 0,.3 10,.5 8,1.45 8,1.58 11,1.66 15,1.76 1,1.9 5,2.5 4,3.1 2|w 0 0,3.1 0|u 0 0,1.68 0,1.77 7,1.86 0"
                                + "|R 0 -7 7 0,.2 -7 8 0,.3 -13 8 0" + st[0] + ",1.58 -15 9 0,1.7 -14 9 0,1.78 -8 10 4,1.87 -8 10 0,2.6 -8 9 0,3.1 -7 7 0|L 0 7 -7 0,.18 6 -7 6,.3 12 -8 0" + st[1] + ",1.58 11 -9 0,1.7 11 -9 0,1.78 8 -10 4,1.87 9 -10 0,2.6 8 -9 0,3.1 7 -7 0"),
                        };
                        var st0 = new[] { V(-58f, -16f), V(-34f, 20f), V(-4f, -38f), V(22f, 4f), V(48f, 42f), V(74f, -14f), V(96f, 22f) }; var slot = new[] { V(58f, -14f), V(58f, 17f), V(60f, -42f), V(72f, 2f), V(61f, 44f), V(66f, -18f, 21f), V(67f, 16f, 23f) };
                        for (int i = 0; i < 7; i++)
                        {
                            Vector3 s0 = st0[i], sl = slot[i]; float tc = go; while (way(tc).x + sl.x < s0.x && tc < stop) tc += 0.004f; float at = tc, ph = i * 1.9f;
                            var f = Foe(m, i == 3 ? EnemyType.Brute : EnemyType.Grunt, s0, t => t < at ? s0 : Mix(s0, way(t) + sl + V(0f, 0f, 1.6f * Mathf.Abs(Mathf.Sin(t * 31f + ph)) * (1f - S(t, stop, stop + 0.1f))), S(t, at, at + 0.11f)) + V(0f, 0f, (sl.z > 0f ? 16f : 7f) * Hop(t, at, at + 0.2f)));
                            f.Blows.Add(new BarMock.Blow { T = at, Dur = 0.1f, Stun = 1.6f, Hurts = true }); m.Hits.Add(H(at, s0.x - 6f, s0.y, i == 3 ? 1.5f : 1f, 0f, i == 3 ? 0.05f : 0.025f, i == 3 ? 7f : 4f, 24f, 'h', true));
                            Vector3 away = V(104f + 22f * ((i * 2) % 3), sl.y * 1.35f); f.Blows.Add(new BarMock.Blow { T = heave + 0.01f * i, Dur = 0.62f, Go = away, Up = 50f - sl.z * 0.5f, Stun = 1.2f, Hurts = true });
                            Vector3 l = way(heave) + sl + away; m.Hits.Add(H(heave + 0.01f * i + 0.56f, l.x, l.y, i == 3 ? 52f : 30f, 0f, 0f, i == 3 ? 5f : 1.5f, 0f, 's', true));
                        }
                        m.Hits.Add(H(drop, -104f, 0f, 46f, 0f, 0.05f, 6f, 0f, 's')); Vector3 e = way(heave); m.Hits.Add(H(heave, e.x + 50f, 0f, 1.9f, 0f, 0.11f, 13f, 30f, 'h', true)); m.Hits.Add(H(heave + 0.002f, e.x + 40f, 0f, 120f, 0f, 0f, 0f, 0f, 'w', true));
                        for (int i = 0; i < 13; i++) Stopped(m, 0.2f + 0.09f * i, V(300f - 8f * (i % 4), -70f + 22f * ((i * 3) % 7)), t => way(t) + V(40f, 0f) + V(0f, 22f * ((i * 3) % 7) - 70f) * 0.6f, 14f, stop);
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; Vector3 w = way(t); float fold = S(t, 2.35f, 2.7f), tip = 1.25f * Out(t, heave - 0.03f, heave + 0.1f) * (1f - S(t, 2.1f, 2.35f)) - 0.18f * S(t, stop, heave - 0.06f) * (t < heave - 0.03f ? 1f : 0f), fall = L(t, 0.13f, drop);
                            a.BdTrack(way, t, go, 46f, 52f, glow); a.BdDust(way, t, go, stop + 0.2f, 44f, glow); a.BdRubble(way, t, go, stop + 0.1f, 74f, 50f, glow);
                            if (t > 0.13f && fold < 1f) a.BdBlade(w + V(40f, 0f, 70f * (1f - fall * fall) + 10f * Hop(t, heave - 0.03f, heave + 0.3f)), 0f, Out(t, 0.3f, 0.46f) * (1f - S(t, 2.35f, 2.55f)), tip, Mathf.Max(t < drop ? 0f : 0.7f * (1f - L(t, drop, drop + 0.15f)), 0.5f * (1f - L(t, heave, heave + 0.35f)) * (t >= heave ? 1f : 0f)), 0.6f * run(t) * (1f - S(t, heave, heave + 0.5f)), Mathf.Clamp01(fall * 4f) * (1f - fold), t > drop, glow);
                            if (On(t, go, stop)) a.BdRush(way, t, go, 60f, glow);
                        };
                        return m;
                    }

                // ---- Runaway: hold and steer; each one it hits makes it faster and hotter; let go and it skids, and the heat goes on ahead ----
                case "runaway":
                    {
                        const float go = 0.22f, let = 1.84f, end = 2.12f; Func<float, Vector3> road = u => V(-190f + 372f * u, 62f * Mathf.Sin(u * 7.4f + 0.3f) * (1f - 0.35f * u) - 18f);
                        Func<float, float> run = t => { float u = L(t, go, let); return 0.45f * u + 0.55f * u * u; }; Vector3 last = road(1f), ahead = (road(1f) - road(0.985f)).normalized; Func<float, Vector3> way = t => t < let ? road(run(t)) : last + ahead * (56f * Out(t, let, end + 0.1f));
                        Func<float, float> head = t => { Vector3 d = way(Mathf.Min(t, let - 0.02f) + 0.012f) - way(Mathf.Min(t, let - 0.02f) - 0.012f); return d.magnitude < 0.01f ? Ang(road(0.02f) - road(0f)) : Ang(d); };
                        float fin = Deg(Ang(ahead)); string y = "|y 0 " + F(Deg(head(go + 0.02f))); for (float t = go + 0.06f; t < let - 0.02f; t += 0.06f) y += "," + F(t) + " " + F(Deg(head(t))); y += "," + F(let) + " " + F(fin) + "," + F(let + 0.16f) + " " + F(fin + 78f) + "," + F(end) + " " + F(fin + 82f) + ",2.24 " + F(fin) + ",3.1 " + F(fin);
                        var s1 = Strides(go, 0.94f, 0.24f, 12f, 8f); var s2 = Strides(0.94f, let - 0.06f, 0.17f, 15f, 11f);
                        m = new BarMock
                        {
                            Len = 3.2f, Zoom = 2.25f, Turn = 0f, Look = t => V(way(t).x * 0.62f + 30f, way(t).y * 0.3f), Base = way,
                            Body = C("h 0 9 12 21,.16 -4 15 22,.3 -6 15 20,1.84 -8 16 22,2.0 0 18 30,2.12 -6 17 28,2.22 22 6 28,2.5 20 7 27,3.1 9 12 21|b 0 -14 -14,.3 30 -36,1.84 24 -42,2.0 70 10,2.12 80 10,2.22 0 0,2.5 0 4,3.1 -14 -14|g 0 0,2.14 0,2.22 1,2.5 1,2.7 0|l 0 11 -10 23,.16 10 2 24,.3 15 0 27,1.84 16 0 28,2.0 2 -24 20,2.12 4 -25 18,2.22 20 -6 28,3.1 11 -10 23"
                                + "|n 0 4,.16 -4,.3 34,1.84 46,1.98 6,2.12 12,2.22 26,2.5 16,3.1 4|c 0 2,.16 9,.3 7,1.84 9,1.98 15,2.12 15,2.22 7,2.5 6,3.1 2|w 0 0,.16 20,.3 46,1.84 54,2.0 0,3.1 0|s 0 0,1.84 0,1.98 -24,2.12 -20,2.22 0" + y
                                + "|R 0 -7 7 0" + s1[0] + s2[0] + ",1.9 -12 10 0,2.1 -12 11 0,2.24 -13 8 0,2.6 -11 8 0,3.1 -7 7 0|L 0 7 -7 0" + s1[1] + s2[1] + ",1.9 16 -12 0,2.1 16 -12 0,2.24 11 -8 0,2.6 10 -8 0,3.1 7 -7 0"),
                        };
                        var us = new[] { 0.13f, 0.27f, 0.4f, 0.52f, 0.64f, 0.75f, 0.86f }; var hits = new List<float>();
                        for (int i = 0; i < us.Length; i++) { Vector3 p = road(us[i]), d = (road(us[i] + 0.01f) - road(us[i] - 0.01f)).normalized, side = V(-d.y, d.x) * (i % 2 == 0 ? 1f : -1f); var f = Foe(m, i == 4 ? EnemyType.Brute : EnemyType.Grunt, p + side * 5f); float t = Meets(way, f.Stand, 24f, go, let); hits.Add(t); float k = i / 6f; Thrown(m, f, t, d * (26f + 20f * k) + side * (62f + 34f * k), 26f + 30f * k, 0.5f, 0.9f + 0.9f * k, 0.018f + 0.022f * k, 3f + 5f * k, i > 1); }
                        Vector3 mouth = way(end + 0.1f); const float blast = 2.2f; foreach (float g in new[] { -0.42f, -0.14f, 0.16f, 0.44f, 0.02f }) { Vector3 p = mouth + Dir(Ang(ahead) + g, g == 0.02f ? 62f : 102f); var f = Foe(m, EnemyType.Grunt, p); Thrown(m, f, blast + (g == 0.02f ? 0.02f : 0.07f), Dir(Ang(ahead) + g * 1.3f, 84f), 40f, 0.55f, 1.3f, 0f, 2f); }
                        m.Hits.Add(H(let + 0.02f, last.x, last.y, 40f, 0f, 0f, 4f, 0f, 's')); m.Hits.Add(H(blast, mouth.x + ahead.x * 30f, mouth.y + ahead.y * 30f, 2.6f, Ang(ahead), 0.12f, 14f, 28f, 'h', true)); m.Hits.Add(H(blast + 0.002f, mouth.x, mouth.y, 70f, 0f, 0f, 0f, 0f, 's', true));
                        for (int i = 0; i < 9; i++) Stopped(m, 0.3f + 0.16f * i, V(250f, -110f + 31f * ((i * 3) % 7)), way, 34f, let);
                        Func<float, float> heat = t => { float h = 0f; foreach (float x in hits) h += 0.145f * L(t, x, x + 0.08f); return h * (1f - L(t, blast, blast + 0.1f)); };
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT, h = heat(t); a.BdTrack(way, t, go, 0f, 11f, glow); a.BdDust(way, t, go, end + 0.06f, 16f, glow); a.BdBurn(way, t, hits[3], end, glow);
                            if (On(t, go + 0.05f, blast)) { float on = S(t, go + 0.05f, go + 0.2f) * (1f - S(t, blast - 0.03f, blast)); a.BdBow(way(t), t < let ? head(t) : Ang(ahead), h, on * (1f - S(t, let, let + 0.16f)), glow); a.BdHeels(way, t, go, h, on, glow); }
                            if (t >= blast) a.BdBlast(mouth, Ang(ahead), ArenaApp.ZbReal - m.Real(blast), 190f, 0.72f, glow);
                        };
                        return m;
                    }

                // ---- Spear: the first big one is picked up and carried through the rest, then driven into the floor ----
                case "spear":
                    {
                        const float go = 0.22f, grab = 0.5f, leap = 1.12f, slam = 1.56f; Func<float, Vector3> way = t => t < grab ? V(-170f + 92f * In(t, go - 0.06f, grab) * 0.4f + 92f * 0.6f * L(t, go, grab), 0f) : t < leap ? V(-78f + 196f * L(t, grab, leap), 0f) : V(118f + 74f * L(t, leap, slam), 0f);
                        var s1 = Strides(go, leap - 0.05f, 0.22f, 14f, 10f);
                        m = new BarMock
                        {
                            Len = 3.0f, Zoom = 2.45f, Turn = 0.28f, Look = t => V(way(t).x * 0.6f + 26f, 0f), Base = way,
                            Body = C("h 0 9 12 21,.18 -6 15 22,.5 -7 17 21,1.0 -6 17 24,1.2 2 18 46,1.4 2 16 50,1.56 -4 17 20,1.9 -3 17 20,2.5 9 12 21|b 0 -14 -14,.2 36 -30,1.0 36 -24,1.2 40 50,1.4 40 60,1.56 50 -14,1.9 46 -14,2.5 -14 -14|l 0 11 -10 23,.18 4 -14 20,.44 12 -13 22,.52 19 -4 30,1.0 19 -4 31,1.2 12 -6 52,1.4 9 -6 55,1.56 20 -4 9,1.9 20 -4 9,2.5 11 -10 23"
                                + "|n 0 4,.2 26,.44 46,.52 30,1.0 30,1.12 42,1.24 -14,1.4 -24,1.56 50,1.9 44,2.5 4|c 0 2,.16 9,.4 9,.52 10,1.0 9,1.1 15,1.22 2,1.4 2,1.56 14,1.9 14,2.5 2|w 0 0,.44 34,.52 20,1.0 20,1.3 -8,1.56 18,1.9 16,2.5 0|u 0 0,1.1 0,1.34 44,1.42 42,1.56 0|p 0 0,1.1 0,1.36 -14,1.56 10,1.9 6,2.4 0"
                                + "|R 0 -7 7 0" + s1[0] + ",1.14 -10 7 0,1.3 -14 8 -4,1.44 -10 10 4,1.56 -13 9 0,1.9 -13 9 0,2.5 -7 7 0|L 0 7 -7 0" + s1[1] + ",1.14 9 -7 0,1.3 8 -8 10,1.44 8 -9 12,1.56 11 -9 0,1.9 11 -9 0,2.5 7 -7 0"),
                        };
                        Func<float, float> up = t => t < leap ? 0f : 46f * Hop(t, leap, slam); Vector3 stand = V(-52f, 0f), floor = way(slam) + V(30f, 0f);
                        var big = Foe(m, EnemyType.Brute, stand, t => t < grab ? stand : t < leap ? Mix(stand, way(t) + V(25f, -3f, 17f), S(t, grab, grab + 0.1f)) : t < slam ? Mix(way(t) + V(25f, -3f, 17f), way(t) + V(Mathf.Lerp(25f, 30f, L(t, leap, slam)), -2f), In(t, leap + 0.2f, slam)) + V(0f, 0f, Mathf.Min(40f, up(t))) : floor);
                        big.Blows.Add(new BarMock.Blow { T = grab, Dur = 0.1f, Stun = 1.2f, Hurts = true }); m.Hits.Add(H(grab, -60f, -2f, 1.9f, 0f, 0.1f, 10f, 30f, 'h', true));
                        int n = 0; foreach (var at in new[] { V(-4f, -13f), V(20f, 14f), V(50f, -12f), V(78f, 12f), V(104f, -10f) }) { var f = Foe(m, EnemyType.Grunt, at); float t = Meets(x => way(x) + V(40f, 0f), at, 16f, grab, leap + 0.1f), s = at.y < 0f ? -1f : 1f; Thrown(m, f, t, V(34f + 6f * n, 88f * s), 34f + 4f * n, 0.5f, 1.1f, 0.022f, 4f + n, true); n++; }
                        foreach (var at in new[] { V(70f, -20f), V(78f, 26f), V(44f, 56f), V(36f, -58f), V(12f, -66f) }) { Vector3 p = floor + at; var f = Foe(m, EnemyType.Grunt, p); Thrown(m, f, slam + 0.03f + 0.0006f * at.magnitude, at.normalized * 78f, 44f, 0.55f, 1f, 0f, 0f); }
                        big.Blows.Add(new BarMock.Blow { T = slam, Dur = 0.4f, Up = 14f, Stun = 1.4f, Hurts = true }); m.Hits.Add(H(slam, floor.x, 0f, 132f, 0f, 0.14f, 16f, 0f, 's', true)); m.Hits.Add(H(slam + 0.001f, floor.x - 4f, 0f, 2.4f, 0f, 0f, 0f, 20f, 'h', true)); m.Hits.Add(H(slam + 0.002f, floor.x, 0f, 170f, 0f, 0f, 0f, 0f, 'w', true));
                        for (int i = 0; i < 8; i++) Stopped(m, 0.28f + 0.1f * i, V(290f, -60f + 20f * ((i * 3) % 7)), t => way(t) + V(22f, 0f), 20f, leap);
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; a.BdTrack(way, t, go, 0f, 11f, glow, leap); a.BdDust(way, t, go, leap, 18f, glow); if (On(t, go + 0.06f, leap + 0.04f)) { float on = S(t, go + 0.06f, grab) * (1f - S(t, leap - 0.06f, leap + 0.04f)); a.BdBow(way(t) + V(t < grab ? 0f : 26f * S(t, grab, grab + 0.1f), 0f), 0f, t < grab ? 0.1f : 0.5f, on, glow); a.BdRush(way, t, go, 30f, glow); }
                            if (On(t, leap, slam + 0.12f)) a.BdComet(s => way(s) + V(26f, -2f, 26f + up(s)), t, leap + 0.16f, slam, glow);
                            if (t > slam) a.BdCrater(floor, 62f, ArenaApp.ZbReal - m.Real(slam), m.Len - slam, glow);
                        };
                        return m;
                    }

                // ---- Furrow: the barrel dug into the floor; it tears up a trench with a wall of slabs on both sides, which stay ----
                case "furrow":
                    {
                        const float dig = 0.3f, go = 0.36f, stop = 1.2f, rip = 1.42f; Func<float, Vector3> way = t => V(-176f + 292f * (0.3f * S(t, go, stop) + 0.7f * L(t, go, stop)), 0f);
                        var s1 = Strides(go, stop - 0.04f, 0.25f, 13f, 8f, 7f); var turnA = -0.34f;
                        m = new BarMock
                        {
                            Len = 3.7f, Zoom = 2.25f, Turn = turnA, Look = t => V(way(t).x * 0.45f + 14f, 0f), Base = way,
                            Body = C("h 0 9 12 21,.16 4 10 46,.3 13 6 20,1.2 13 6 20,1.32 11 7 15,1.44 16 4 38,1.7 15 5 36,2.0 13 7 27,3.5 13 7 27|b 0 -14 -14,.16 -10 50,.3 0 -50,1.32 0 -56,1.44 0 56,1.7 0 50,2.0 0 2,3.5 0 2|g 0 0,.14 1,3.5 1|l 0 11 -10 23"
                                + "|n 0 4,.16 -14,.3 40,1.2 40,1.32 46,1.44 -18,1.7 -12,2.0 12,3.5 12|c 0 2,.16 0,.3 11,1.2 10,1.32 15,1.44 2,1.6 6,2.0 6,3.5 6|w 0 0,2.0 0,2.2 10,3.5 10|u 0 0,1.38 0,1.46 6,1.56 0"
                                + "|R 0 -7 7 0,.2 -7 8 0,.3 -12 8 0" + s1[0] + ",1.3 -14 9 0,1.46 -9 10 3,1.56 -10 10 0,3.5 -10 9 0|L 0 7 -7 0,.2 8 -7 7,.3 11 -8 0" + s1[1] + ",1.3 11 -9 0,1.46 9 -10 3,1.56 9 -9 0,3.5 9 -8 0"),
                        };
                        var sl = new List<ArenaApp.BdSlabAt>(); for (int i = 0; i < 9; i++) for (int s = -1; s <= 1; s += 2) { float x = -150f + 31f * i + (s > 0 ? 9f : 0f); float t = Meets(way, V(x - 20f, 0f), 5f, go, stop + 0.2f); if (t > 90f) t = stop; sl.Add(new ArenaApp.BdSlabAt { At = V(x, s * (43f + 4f * Mathf.Sin(i * 2.3f + s))), T = t, Turn = s * 0.16f * Mathf.Sin(i * 3.1f), Lean = s * (0.2f + 0.08f * Mathf.Sin(i * 1.7f)), W = 31f + 4f * Mathf.Sin(i * 5f), Hgt = 37f + 7f * Mathf.Sin(i * 2.9f + s), Seed = i * 7 + s }); }
                        Vector3 e = way(stop); for (int i = -1; i <= 1; i++) sl.Add(new ArenaApp.BdSlabAt { At = e + V(66f - 9f * Mathf.Abs(i), 31f * i), T = rip + 0.02f * Mathf.Abs(i), Turn = MathX.Pi * 0.5f - 0.35f * i, Lean = -0.2f, W = 33f, Hgt = i == 0 ? 54f : 45f, Seed = 90 + i, Front = true });
                        m.Hits.Add(H(dig, -142f, 0f, 48f, 0f, 0.05f, 7f, 0f, 's')); foreach (var at in new[] { V(-92f, -6f), V(-56f, 8f), V(-22f, -10f), V(18f, 6f), V(56f, -8f), V(84f, 10f) }) { var f = Foe(m, at.x == 18f ? EnemyType.Brute : EnemyType.Grunt, at); float t = Meets(x => way(x) + V(26f, 0f), at, 14f, go, stop + 0.1f); if (t > 90f) t = stop; Thrown(m, f, t, V(26f, at.y < 0f ? -104f : 104f), 46f, 0.5f, 1.2f, 0.022f, 5f, true); }
                        foreach (var at in new[] { V(72f, 0f), V(88f, -26f), V(90f, 28f) }) { var f = Foe(m, EnemyType.Grunt, e + at); Thrown(m, f, rip + 0.02f, V(92f, at.y * 1.4f), 54f, 0.6f, 1.2f, 0f, 2f); } m.Hits.Add(H(rip, e.x + 50f, 0f, 74f, 0f, 0.1f, 13f, 0f, 's', true)); m.Hits.Add(H(rip + 0.002f, e.x + 40f, 0f, 2f, 0f, 0f, 0f, 20f, 'h', true));
                        foreach (var at in new[] { V(-96f, -150f), V(-10f, -164f), V(-70f, 158f), V(30f, 150f) }) Foe(m, EnemyType.Grunt, at);  // (who shoots at it, and meets stone)
                        for (int i = 0; i < 26; i++) { var from = m.Foes[m.Foes.Count - 4 + i % 4].Stand; float t = 1.05f + 0.095f * i; var s = sl[Mathf.Clamp(((int)((from.x + 30f * ((i * 3) % 5) + 130f) / 31f)) * 2 + (from.y > 0f ? 1 : 0), 0, 17)]; Stopped(m, t, from, x => s.At, 7f, m.Len - 0.1f); }
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; a.BdTrench(way, t, go, 30f, 3.1f, glow); a.BdDust(way, t, go, stop, 30f, glow); foreach (var s in sl) a.BdSlab(s, t, m.Hits, glow); if (On(t, dig, stop + 0.1f)) a.BdPlough(way(t) + V(31f, 0f), t, glow);
                        };
                        return m;
                    }

                // ---- Three Downs: three short charges, a press each, a new way each: shoulder, clothesline, dropkick ----
                case "downs":
                    {
                        var P = new[] { V(-170f, 34f), V(-46f, -44f), V(70f, 40f), V(214f, -26f) }; var T0 = new[] { 0.24f, 0.78f, 1.34f }; var T1 = new[] { 0.48f, 1.04f, 1.76f }; var G = new float[3]; for (int i = 0; i < 3; i++) G[i] = Ang(P[i + 1] - P[i]);
                        Func<float, Vector3> way = t => t < T0[1] ? Mix(P[0], P[1], Out(t, T0[0], T1[0] + 0.05f)) : t < T0[2] ? Mix(P[1], P[2], Out(t, T0[1], T1[1] + 0.05f)) : Mix(P[2], P[3], L(t, T0[2], T1[2]));
                        float a0 = Deg(G[0]), a1 = Deg(G[1]), a2 = Deg(G[2]);
                        m = new BarMock
                        {
                            Len = 2.9f, Zoom = 2.3f, Turn = 0f, Look = t => V(way(t).x * 0.55f + 20f, way(t).y * 0.2f), Base = way,
                            Body = C("y 0 " + F(a0) + ",.6 " + F(a0) + ",.74 " + F(a1 - 40f) + ",.78 " + F(a1 - 50f) + ",.98 " + F(a1 + 290f) + ",1.1 " + F(a1 + 360f) + ",1.3 " + F(a2 + 360f) + ",2.8 " + F(a2 + 360f)
                                + "|h 0 9 12 21,.18 -5 15 22,.5 -6 16 21,.66 -8 16 27,.78 -9 18 32,.86 10 22 32,1.0 14 22 32,1.12 11 14 24,1.3 2 15 21,1.46 -4 18 40,1.7 -4 18 42,1.84 2 16 18,2.1 4 15 20,2.7 9 12 21|b 0 -14 -14,.2 30 -36,.5 30 -36,.66 90 4,.78 96 4,.86 80 0,1.04 74 0,1.14 10 -10,1.3 24 -20,1.46 60 30,1.7 60 34,1.84 40 -20,2.7 -14 -14|l 0 11 -10 23,.18 9 2 24,.3 15 0 27,.5 15 0 27,.66 10 -10 26,.78 6 -14 28,.9 2 -25 33,1.04 4 -23 31,1.2 12 -8 26,1.3 2 -14 18,1.46 0 -24 38,1.7 0 -24 40,1.84 18 -12 9,2.1 16 -12 14,2.7 11 -10 23"
                                + "|n 0 4,.16 2,.28 44,.48 40,.56 14,.74 18,.84 8,1.04 10,1.2 14,1.32 34,1.44 0,1.7 0,1.84 40,2.1 30,2.7 4|c 0 2,.16 10,.28 9,.48 11,.6 7,.74 12,.84 5,1.04 9,1.2 6,1.32 16,1.44 0,1.7 0,1.84 15,2.1 11,2.7 2|w 0 0,.16 14,.28 52,.5 46,.66 20,.78 34,.9 -14,1.1 -6,1.3 0,2.7 0|u 0 0,1.34 0,1.5 20,1.66 18,1.8 0|p 0 0,1.34 0,1.48 -74,1.66 -80,1.8 0"
                                + "|R 0 -7 7 0,.18 -11 7 0,.28 -14 7 3,.36 10 7 6,.46 13 8 0,.6 -8 8 0,.78 -9 9 0,.88 -4 10 5,1.02 -8 10 0,1.3 -10 8 0,1.36 -11 8 0,1.48 8 5 -8,1.7 9 5 -9,1.82 -10 11 0,2.1 -10 10 0,2.7 -7 7 0|L 0 7 -7 0,.18 8 -7 0,.28 13 -7 4,.36 -10 -7 4,.46 -12 -8 0,.6 9 -8 0,.78 10 -9 0,.88 6 -10 0,1.02 9 -10 0,1.3 10 -8 0,1.36 10 -8 5,1.48 10 -4 -8,1.7 11 -4 -9,1.82 11 -11 0,2.1 10 -10 0,2.7 7 -7 0"),
                        };
                        Action<int, float, float, float, bool> put = (k, u, off, push, brute) => { Vector3 d = Dir(G[k]), s = V(-d.y, d.x), at = Mix(P[k], P[k + 1], u) + s * off; var f = Foe(m, brute ? EnemyType.Brute : EnemyType.Grunt, at); float t = Meets(x => way(x), at, k == 1 ? 46f : k == 2 ? 42f : 28f, T0[k], T1[k] + 0.05f); if (t > 90f) t = T1[k]; Thrown(m, f, t, (k == 2 ? d * 1.5f : d * 0.7f) * push + s * (Mathf.Sign(off) * push * (k == 2 ? 0.45f : 0.9f)), 26f + 10f * k, 0.5f, 1f + 0.25f * k + (brute ? 0.5f : 0f), 0.02f + 0.012f * k + (brute ? 0.05f : 0f), 4f + 2f * k, k > 0); };
                        put(0, 0.42f, 4f, 60f, false); put(0, 0.72f, -8f, 62f, false); put(0, 1.02f, 6f, 66f, false); put(1, 0.34f, -30f, 60f, false); put(1, 0.6f, 32f, 66f, false); put(1, 0.84f, -24f, 70f, false); put(1, 1.1f, 20f, 64f, false); put(2, 0.62f, -5f, 76f, false); put(2, 0.9f, 4f, 78f, true);
                        for (int i = 0; i < 2; i++) m.Hits.Add(H(T1[i] + 0.03f, P[i + 1].x, P[i + 1].y, 54f + 14f * i, 0f, 0f, 3f, 0f, 'w', i > 0)); m.Hits.Add(H(T1[2] + 0.02f, P[3].x, P[3].y, 96f, 0f, 0.09f, 12f, 0f, 's', true)); m.Hits.Add(H(T1[2] + 0.022f, P[3].x, P[3].y, 130f, 0f, 0f, 0f, 0f, 'w', true));
                        foreach (var at in new[] { V(46f, 50f), V(20f, 74f), V(62f, -34f) }) { var f = Foe(m, EnemyType.Grunt, P[3] + at); Thrown(m, f, T1[2] + 0.07f, at.normalized * 66f, 34f, 0.5f, 0.9f, 0f, 0f); }
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; for (int k = 0; k < 3; k++) { a.BdLane(P[k], P[k + 1], t - T0[k], T1[k] - T0[k], k, glow); a.BdDust(way, t, T0[k], T1[k], 16f, glow); if (On(t, T0[k], T1[k] + 0.06f) && k != 1) a.BdBow(way(t) + V(0f, 0f, k == 2 ? 8f : 0f), G[k], 0.15f + 0.4f * k, S(t, T0[k], T0[k] + 0.06f) * (1f - S(t, T1[k] - 0.04f, T1[k] + 0.06f)), glow); }
                            a.BdWhirl(way, t, T0[1], T1[1] + 0.06f, (a1 - 50f) * Mathf.Deg2Rad + 1.5f, MathX.Tau * 0.95f, glow); a.BdPips(way(t), T0, t, glow);
                        };
                        return m;
                    }
            }
            return null;
        }
    }

    public partial class ArenaApp
    {
        static readonly Rgba BdYellow = new Rgba(1f, 0.76f, 0.1f), BdBlack = new Rgba(0.09f, 0.09f, 0.1f), BdSteel = new Rgba(0.5f, 0.55f, 0.63f), BdStone = new Rgba(0.44f, 0.47f, 0.56f), BdDirt = new Rgba(0.6f, 0.58f, 0.56f);

        static Vector3 BdW(Vector3 px) { V2 q = BarMocks.XY(px); return new Vector3(ZbHome.X + q.X, ZbHome.Y + q.Y, Mathf.Max(0.4f, px.z)); }
        static V2 BdF(Vector3 px) => ZbHome + BarMocks.XY(px);
        static Vector3 BdD(float g) => new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f);
        static float BdS(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        void BdQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 mid, Rgba low, Rgba high, float shine = 0.4f) { EfFacet(a, b, c, mid, low, low, high, shine); EfFacet(a, c, d, mid, low, high, high, shine); }

        static readonly Vector2[] BdCurve = { new Vector2(12f, 0.5f), new Vector2(5f, 7f), new Vector2(1f, 17f), new Vector2(0.5f, 28f), new Vector2(4f, 37f), new Vector2(10f, 45f) };

        /// The dozer blade standing at `p`, its face along `g`: a middle and two wings that swing out (`open`), a curved face, hazard stripes along its top, a bright cutting edge,
        /// two arms back to the gun (`held`). `tip` how far it's tipped back, `flash` white, `heat` its edge glowing.
        public void BdBlade(Vector3 p, float g, float open, float tip, float flash, float heat, float a, bool held, bool glow)
        {
            if (a <= 0.02f) return;
            Vector3 fwd = BdD(g), side = new Vector3(-fwd.y, fwd.x, 0f); Rgba lamp = ZbCyan.Mix(ZbGold, heat); V2 at = BdF(p); float mz = p.z + 20f;
            if (glow)
            {
                EfBegin(at, mz); for (int s = -1; s <= 1; s++) { Vector3 q = p + side * (s * 44f * open) + new Vector3(0f, 0f, 8f); EfPuff(BdF(q), q.z, 22f + 12f * flash, lamp.WithAlpha((0.1f + 0.22f * heat + 0.22f * flash) * a)); } EfEnd(); return;
            }
            float ct = Mathf.Cos(tip), stp = Mathf.Sin(tip), th = Mathf.Lerp(-2.7f, 0.36f, open);
            // a point of it: section (-1 left wing, 0 middle, 1 right wing), how far along that (0 to 1), its profile (x ahead, z up)
            Func<int, float, Vector2, Vector3> on = (sec, al, c) =>
            {
                float x = c.x * ct - c.y * stp, z = c.y * ct + c.x * stp; Vector3 dir, nrm, o;
                if (sec == 0) { dir = side * 54f; nrm = fwd; o = side * -27f; } else { dir = (side * (sec * Mathf.Cos(th)) + fwd * Mathf.Sin(th)) * 33f; nrm = fwd * Mathf.Cos(th) - side * (sec * Mathf.Sin(th)); o = side * (27f * sec); }
                return BdW(p + o + dir * al + nrm * x + new Vector3(0f, 0f, z));
            };
            Vector2 back = new Vector2(-5f, 0f); var order = new[] { -1, 0, 1 }; Array.Sort(order, (i, j) => on(i, 0.5f, BdCurve[2]).y.CompareTo(on(j, 0.5f, BdCurve[2]).y));
            EfBegin(at, mz); EfSolidAt(at);
            foreach (int sec in order)
            {
                int cols = sec == 0 ? 6 : 4; Vector3 behind = on(sec, 0.5f, new Vector2(-80f, 22f)), before = on(sec, 0.5f, new Vector2(90f, 22f)), heart = on(sec, 0.5f, new Vector2(-2f, 22f));
                for (int pass = 0; pass < 2; pass++)  // the back with its ribs, then the face (each only where it shows)
                    for (int i = 0; i < cols; i++)
                        for (int k = 0; k < 5; k++)
                        {
                            float u0 = i / (float)cols, u1 = (i + 1f) / cols; Vector2 c0 = BdCurve[k], c1 = BdCurve[k + 1]; if (pass == 0) { c0 += back; c1 += back; }
                            Rgba lo = pass == 0 ? (i % 2 == 0 ? EfShade(BdYellow, 0.62f) : EfShade(BdYellow, 0.5f)) : k == 0 ? new Rgba(0.86f, 0.9f, 0.97f).Mix(lamp, 0.5f * heat) : EfShade(BdYellow, 0.72f + 0.07f * k), hi = pass == 0 ? EfShade(lo, 1.1f) : k == 0 ? BdSteel : EfShade(BdYellow, 0.8f + 0.07f * k);
                            if (k == 4) { lo = i % 2 == 0 ? BdBlack : BdYellow; hi = lo; }
                            lo = lo.Mix(Rgba.White, 0.8f * flash).WithAlpha(a); hi = hi.Mix(Rgba.White, 0.8f * flash).WithAlpha(a);
                            float sk = k == 4 ? 0.5f / cols : 0f;  // (the stripes lean)
                            BdQuad(on(sec, u0, c0), on(sec, u1, c0), on(sec, Mathf.Min(1f, u1 + sk), c1), on(sec, Mathf.Min(1f, u0 + sk), c1), pass == 0 ? before : behind, lo, hi);
                        }
                for (int k = 0; k < 5; k++) for (int s = 0; s <= 1; s++) BdQuad(on(sec, s, BdCurve[k]), on(sec, s, BdCurve[k] + back), on(sec, s, BdCurve[k + 1] + back), on(sec, s, BdCurve[k + 1]), heart, EfShade(BdYellow, 0.55f).WithAlpha(a), EfShade(BdYellow, 0.65f).WithAlpha(a));
                BdQuad(on(sec, 0f, BdCurve[5]), on(sec, 1f, BdCurve[5]), on(sec, 1f, BdCurve[5] + back), on(sec, 0f, BdCurve[5] + back), heart, BdYellow.WithAlpha(a), BdYellow.Mix(Rgba.White, 0.3f).WithAlpha(a));
            }
            EfSolidDone();
            foreach (int sec in order)
            {
                Rgba rim = new Rgba(1f, 0.93f, 0.7f).WithAlpha(0.9f * a), edge = lamp.Mix(Rgba.White, 0.5f).WithAlpha(a); EfBar(on(sec, 0f, BdCurve[5]), on(sec, 1f, BdCurve[5]), 1.5f, 1.5f, rim, rim); EfBar(on(sec, 0f, BdCurve[0]), on(sec, 1f, BdCurve[0]), 2.4f, 2.4f, edge, edge);
                if (sec != 0 && open > 0.6f) { Vector3 l = on(sec, 0.9f, BdCurve[5] + new Vector2(-2f, 4f)); V2 lc = new V2(l.x, l.y); EfPuff(lc, l.z, 9f, ZbGold.WithAlpha(0.35f * a)); EfBall(lc, l.z, 3f, new Rgba(1f, 0.95f, 0.75f).WithAlpha(a), 8); }
            }
            if (held) for (int s = -1; s <= 1; s += 2) { Vector3 h0 = BdW(p - fwd * 23f + side * (11f * s) + new Vector3(0f, 0f, 27f)), h1 = on(0, 0.5f + 0.3f * s, new Vector2(-4f, 15f)); EfBar(h0, h1, 5f, 6f, BdBlack.WithAlpha(a), BdBlack.WithAlpha(a)); EfBar(h0, h1, 2.4f, 3f, BdSteel.WithAlpha(a), BdSteel.Mix(Rgba.White, 0.3f).WithAlpha(a)); }
            EfEnd();
        }

        /// What's scraped into the floor behind it: `off` ahead of it the edge, `w` to each side; its rims glow while they're fresh.
        public void BdTrack(Func<float, Vector3> way, float t, float t0, float off, float w, bool glow, float t1 = 99f)
        {
            if (glow || t < t0) return; t = Mathf.Min(t, t1); float now = ZbT; Vector3 was = way(t0); const int n = 42; EfBegin(BdF(way(t))); EfDown();
            for (int i = 1; i <= n; i++)
            {
                float s = Mathf.Lerp(t0, t, i / (float)n); Vector3 q = way(s), d = q - was; d.z = 0f; if (d.magnitude < 0.4f) continue; Vector3 f = d.normalized, sd = new Vector3(-f.y, f.x, 0f); float age = now - s, cool = Mathf.Clamp01(1f - age / 0.5f), a = Mathf.Clamp01(1f - (age - 1.2f) / 1.4f);
                for (int k = -1; k <= 1; k += 2) { V2 p0 = BdF(was + f * off + sd * (w * k)), p1 = BdF(q + f * off + sd * (w * k)); Line(p0, p1, off > 0f ? 5f : 7f, ZbInk.WithAlpha(0.6f * a)); if (cool > 0f) Line(p0, p1, 2.4f, ZbGold.Mix(Rgba.White, cool * 0.5f).WithAlpha(cool)); }
                if (off > 0f) for (int k = -3; k <= 3; k++) { float y = w * (k / 3.6f + 0.06f * EfNoise(k * 7)); Line(BdF(was + f * off + sd * y), BdF(q + f * off + sd * y), 2f + 1.5f * Mathf.Abs(EfNoise(k * 3)), ZbInk.WithAlpha(0.3f * a)); }
                was = q;
            }
            EfUp(); EfEnd();
        }

        /// The dust it kicks up, `wide` to each side of its way.
        public void BdDust(Func<float, Vector3> way, float t, float t0, float t1, float wide, bool glow)
        {
            if (glow) return; int i = 0;
            for (float s = t0; s < Mathf.Min(t, t1); s += 0.018f, i++)
            {
                float age = t - s, u = age / (0.55f + 0.2f * EfNoise(i * 3)); if (u >= 1f) continue; Vector3 d = way(s + 0.01f) - way(s - 0.01f); d.z = 0f; if (d.magnitude < 0.3f) continue; d = d.normalized; Vector3 sd = new Vector3(-d.y, d.x, 0f) * (i % 2 == 0 ? 1f : -1f);
                Vector3 q = way(s) - d * (8f - 20f * u) + sd * (wide * (0.8f + 0.35f * EfNoise(i * 5)) + 26f * KnUp(u)); EfPuff(BdF(q), 4f + 20f * u * (0.7f + 0.4f * EfNoise(i * 11)), 6f + 15f * u, BdDirt.WithAlpha(0.34f * (1f - u) * Mathf.Clamp01(u * 8f)));
            }
        }

        /// Broken floor rolling along in front of it and spilling off its ends.
        public void BdRubble(Func<float, Vector3> way, float t, float t0, float t1, float off, float w, bool glow)
        {
            if (glow || t < t0) return;
            for (int i = 0; i < 34; i++)
            {
                float born = Mathf.Lerp(t0, t1, (i + 0.5f) / 34f), age = t - born; if (age < 0f || age > 0.62f) continue; float y = w * EfNoise(i * 13 + 5); Vector3 q = way(born) + new Vector3(off - 14f + (150f + 80f * EfNoise(i * 3)) * age, y * (1f + 1.1f * age), 0f); float z = (120f + 50f * EfNoise(i * 7)) * age - 330f * age * age; if (z < 0f) continue;
                V2 c = BdF(q); EfBegin(c, z + 3f); EfRock(c, 2.6f + 2.4f * Mathf.Abs(EfNoise(i * 17)), i * 5 + (int)(age * 14f), new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.3f, 0.32f, 0.39f), new Rgba(0.6f, 0.64f, 0.74f), ZbGold.WithAlpha(0.35f), 1f); EfEnd();
            }
        }

        /// Streaks of speed beside it.
        public void BdRush(Func<float, Vector3> way, float t, float t0, float wide, bool glow)
        {
            if (glow) return; Vector3 d = way(t + 0.01f) - way(t - 0.01f); d.z = 0f; if (d.magnitude < 0.5f) return; float v = Mathf.Min(1f, d.magnitude / 6f); d = d.normalized; Vector3 sd = new Vector3(-d.y, d.x, 0f); Vector3 o = way(t); EfBegin(BdF(o), 26f);
            for (int i = 0; i < 14; i++) { float u = Mathf.Repeat(EfNoise(i * 5) * 3f + ZbReal * 4.2f, 1f), y = wide * EfNoise(i * 11), z = 8f + 40f * Mathf.Abs(EfNoise(i * 7)); Vector3 q = o + d * (22f - 110f * u) + sd * y + new Vector3(0f, 0f, z); EfBar(BdW(q), BdW(q - d * (34f * v)), 1.8f * (1f - u), 0.3f, OaPale.WithAlpha(0.7f * (1f - u) * Mathf.Clamp01(u * 6f)), ZbCyan.WithAlpha(0f)); }
            EfEnd();
        }

        /// The air piled up in front of it: a shell of light swept back round it, bluer or whiter hot.
        public void BdBow(Vector3 p, float g, float heat, float on, bool glow)
        {
            if (on <= 0.02f) return; Vector3 f = BdD(g), s = new Vector3(-f.y, f.x, 0f), o = p + f * (30f + 5f * heat) + new Vector3(0f, 0f, 24f); Rgba col = ZbLamp(heat), hot = OaPale.Mix(col, 0.3f); float len = 56f + 44f * heat, r = 31f + 7f * heat; V2 c = BdF(o);
            EfBegin(c, 24f);
            if (glow) { EfPuff(c, 24f, 26f + 16f * heat, col.WithAlpha((0.26f + 0.16f * heat) * on)); EfEnd(); return; }
            const int rings = 8, segs = 20; Func<int, int, Vector3> at = (i, j) => { float u = i / (float)rings, a = j * MathX.Tau / segs, wob = 1f + 0.05f * Mathf.Sin(j * 3f + ZbReal * 40f) * u; Vector3 q = o - f * (len * u * u) + (s * Mathf.Cos(a) + new Vector3(0f, 0f, 0.86f) * Mathf.Sin(a)) * (r * Mathf.Sqrt(u) * wob); q.z = Mathf.Max(0.6f, q.z); return BdW(q); };
            for (int i = 0; i < rings; i++)
            {
                float u0 = i / (float)rings, u1 = (i + 1f) / rings; Rgba c0 = hot.Mix(col, u0).WithAlpha(on * 0.55f * (1f - u0) * (1f - u0)), c1 = hot.Mix(col, u1).WithAlpha(on * 0.55f * (1f - u1) * (1f - u1));
                for (int j = 0; j < segs; j++) TmStrip(at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j), c0, c0, c1, c1);
            }
            for (int j = 0; j < segs; j += 2) { float w = (1.6f + 1.4f * heat) * on; for (int i = 1; i < 6; i++) { float k = 1f - i / 6f; EfBar(at(i, j), at(i + 1, j), w * k, w * (k - 0.16f), hot.WithAlpha(0.8f * k * on), col.WithAlpha(0.7f * (k - 0.16f) * on)); } }
            EfEnd();
        }

        /// Fire off its heels and shoulders, longer the hotter it runs.
        public void BdHeels(Func<float, Vector3> way, float t, float t0, float heat, float on, bool glow)
        {
            if (heat < 0.12f) return; float back = 0.07f + 0.16f * heat;
            for (int k = 0; k < 4; k++) { float s = k % 2 == 0 ? 1f : -1f, z = k < 2 ? 9f : 33f; EfTrail(u => { float w = Mathf.Max(t0, t - back * u); Vector3 d = way(w + 0.01f) - way(w - 0.01f); d = d.normalized; return BdW(way(w) + new Vector3(-d.y, d.x, 0f) * (s * (k < 2 ? 9f : 13f) * (1f + 0.5f * u)) + new Vector3(0f, 0f, z + 7f * u)); }, 12, (10f + 16f * heat) * (glow ? 1.5f : 1f), Mathf.Lerp(0.45f, 1f, heat), on * (glow ? 0.35f : 0.9f) * Mathf.Clamp01(heat * 2.5f), ZbReal + k); }
        }

        /// The floor left burning where it ran hot.
        public void BdBurn(Func<float, Vector3> way, float t, float t0, float t1, bool glow)
        {
            int i = 0; for (float s = t0; s < Mathf.Min(t - 0.03f, t1); s += 0.045f, i++) { float a = Mathf.Clamp01((t - s) * 7f) * Mathf.Clamp01(1f - (t - s - 0.7f) / 0.7f); if (a <= 0f) continue; Vector3 q = way(s); V2 c = BdF(q + new Vector3(0f, 8f * EfNoise(i * 7), 0f)); if (glow) { EfPuff(c, 8f, 16f, new Rgba(1f, 0.45f, 0.1f, 0.3f * a)); continue; } EfBegin(c, 8f); EfFire(c, 0.5f, 13f + 4f * EfNoise(i), (20f + 7f * EfNoise(i * 3)) * a, 0.95f * a, ZbReal, i * 1.7f); EfEnd(); }
        }

        /// The heat let go: a fan of fire bursting out ahead of it.
        public void BdBlast(Vector3 p, float g, float a, float far, float half, bool glow)
        {
            float u = a / 0.62f; if (u < 0f || u > 2f) return; float grow = KnUp(u * 1.3f); V2 c = BdF(p); float world = BarMocks.Turned(g);
            if (u < 1f) { EfBegin(c, 14f); for (int i = 0; i < 3; i++) EfWave(c, far * grow * (1f - 0.17f * i), (46f - 11f * i) * (1f - u) + 3f, (i == 0 ? ZbGold : i == 1 ? OaPale : new Rgba(1f, 0.45f, 0.12f)).WithAlpha((glow ? 0.35f : 0.85f) * (1f - u)), 30, world - half, 2f * half, 0.45f); EfEnd(); }
            if (u < 1f) for (int i = 0; i < 9; i++) { float h = g + half * (i - 4f) / 4.4f, reach = far * grow * (0.8f + 0.2f * EfNoise(i * 7)), tail = far * KnUp((u - 0.16f) * 1.3f) * 0.8f; EfTrail(k => BdW(p + BdD(h) * Mathf.Lerp(reach, tail, k) + new Vector3(0f, 0f, 9f + 9f * Mathf.Sin(k * 3f))), 10, glow ? 34f : 24f, 1f - 0.4f * u, (glow ? 0.3f : 0.95f) * (1f - u), ZbReal + i * 1.3f); }
            for (int i = 0; i < 46; i++)
            {
                float r = 0.12f + 0.88f * Mathf.Abs(EfNoise(i * 7)), life = Mathf.Clamp01(a / (0.24f + 0.5f * Mathf.Abs(EfNoise(i * 3)) * r)); if (life >= 1f) continue; Vector3 q = p + BdD(g + half * 0.9f * EfNoise(i * 5)) * (24f + far * 0.86f * r * KnUp(a * 3.4f)) + new Vector3(0f, 0f, 10f + 26f * life * r); Vector3 w = BdW(q);
                if (glow) EfPuff(new V2(w.x, w.y), w.z, 22f * (1f - life), new Rgba(1f, 0.5f, 0.12f, 0.35f * (1f - life))); else EfBillow(w, 4f + 15f * Mathf.Sin(MathX.Pi * Mathf.Sqrt(life)), 1.05f - 1.05f * life, 0.9f * (1f - life * life), ZbReal, i * 2.3f);
            }
        }

        /// The fall: light streaming off it on the way down.
        public void BdComet(Func<float, Vector3> at, float t, float t0, float t1, bool glow)
        {
            float a = t < t1 ? BdS((t - t0) / 0.08f) : 1f - (t - t1) / 0.12f; if (t < t0 || a <= 0f) return; float e = Mathf.Min(t, t1); EfTrail(u => BdW(at(Mathf.Max(t0, e - 0.16f * u))), 12, glow ? 54f : 40f, 0.95f, (glow ? 0.35f : 0.85f) * a, ZbReal); if (!glow) EfTrail(u => BdW(at(Mathf.Max(t0, e - 0.1f * u))), 10, 18f, 1f, a, ZbReal + 2f);
        }

        /// What the slam leaves: slabs of the floor standing up round a dark bowl.
        public void BdCrater(Vector3 p, float r, float a, float life, bool glow)
        {
            V2 c = BdF(p); float up = KnUp(a / 0.12f), fade = Mathf.Clamp01((life - a) / 0.4f), hot = Mathf.Clamp01(1f - a / 0.9f); if (glow) { EfPuff(c, 4f, r * 0.9f, ZbGold.WithAlpha(0.5f * hot)); return; }
            EfBegin(c); EfDown(); FanGradient(c, r * up, new Rgba(0.02f, 0.02f, 0.04f, 0.85f * fade), new Rgba(0.02f, 0.02f, 0.04f, 0f), 30); FanGradient(c, r * 0.55f * up, new Rgba(1f, 0.5f, 0.15f, 0.7f * hot), new Rgba(1f, 0.4f, 0.1f, 0f), 24); EfUp(); EfEnd();
            for (int i = 0; i < 13; i++) { float g = i * MathX.Tau / 13f + 0.16f * EfNoise(i * 3); BdStone1(p + BdD(g) * (r * (0.86f + 0.12f * EfNoise(i * 7))), g + MathX.Pi * 0.5f, -0.75f + 0.2f * EfNoise(i), 21f + 5f * EfNoise(i * 5), (21f + 9f * EfNoise(i * 9)) * up * fade, 6f, i, hot, 0f); }
        }

        /// A slab of the floor, its top broken: `g` the way it runs, `lean` how far it tips to its right, `w` long, `h` high, `th` thick.
        void BdStone1(Vector3 p, float g, float lean, float w, float h, float th, int seed, float hot, float flash)
        {
            if (h < 1.5f) return; Vector3 x = BdD(g), n0 = new Vector3(-x.y, x.x, 0f), up = new Vector3(0f, 0f, Mathf.Cos(lean)) + n0 * Mathf.Sin(lean), n = n0 * Mathf.Cos(lean) - new Vector3(0f, 0f, Mathf.Sin(lean)); var f = new Vector3[5]; var b = new Vector3[5];
            float[] px = { -0.5f, 0.5f, 0.46f + 0.05f * EfNoise(seed * 3), 0.08f * EfNoise(seed * 5), -0.46f }, pz = { 0f, 0f, 0.72f + 0.14f * EfNoise(seed * 7), 1f, 0.78f + 0.14f * EfNoise(seed * 11) };
            for (int i = 0; i < 5; i++) { Vector3 q = p + x * (px[i] * w) + up * (pz[i] * h); f[i] = BdW(q + n * (th * 0.5f)); b[i] = BdW(q - n * (th * 0.5f)); }
            Vector3 mid = BdW(p + up * (h * 0.45f)); V2 c = BdF(p); Rgba top = BdStone.Mix(Rgba.White, 0.7f * flash + 0.08f * EfNoise(seed)), low = EfShade(BdStone, 0.5f).Mix(ZbGold, 0.55f * hot).Mix(Rgba.White, 0.5f * flash);
            EfBegin(c, Mathf.Max(4f, h * 0.5f)); EfSolidAt(c); for (int s = 0; s < 2; s++) { var v = s == 0 ? f : b; EfFacet(v[0], v[1], v[2], mid, low, low, top, 0.3f); EfFacet(v[0], v[2], v[3], mid, low, top, top, 0.3f); EfFacet(v[0], v[3], v[4], mid, low, top, top, 0.3f); }
            for (int i = 1; i < 5; i++) { int j = (i + 1) % 5; Rgba k = i == 2 || i == 3 ? EfShade(BdStone, 1.25f) : EfShade(BdStone, 0.7f); BdQuad(f[i], f[j], b[j], b[i], mid, k, k, 0.3f); } EfSolidDone();
            bool near = Vector3.Dot(f[3] - b[3], mid - pvCam) < 0f; var e = near ? f : b; for (int i = 2; i < 4; i++) EfBar(e[i], e[i + 1], 1.3f, 1.3f, new Rgba(0.8f, 0.86f, 0.96f, 0.85f), new Rgba(0.8f, 0.86f, 0.96f, 0.85f)); if (hot > 0.02f) EfBar(e[0], e[1], 3f, 3f, ZbGold.WithAlpha(hot), ZbGold.WithAlpha(hot));
            EfEnd();
        }

        public struct BdSlabAt { public Vector3 At; public float T, Turn, Lean, W, Hgt; public int Seed; public bool Front; }

        /// One slab of the wall: bursting up as it goes by, then standing; it shows a shot that stops on it.
        public void BdSlab(BdSlabAt s, float t, List<BarMock.Hit> hits, bool glow)
        {
            float a = t - s.T; if (a < 0f) return; float u = Mathf.Clamp01(a / 0.16f), up = u < 1f ? KnUp(u) * 1.16f : 1f + 0.16f * Mathf.Max(0f, 1f - (a - 0.16f) / 0.1f), hot = Mathf.Clamp01(1f - a / 0.7f), flash = 0f; foreach (var h in hits) if (h.Kind == 'b' && t >= h.T && t < h.T + 0.12f && (new Vector2(h.At.x - s.At.x, h.At.y - s.At.y)).magnitude < 15f) flash = Mathf.Max(flash, 1f - (t - h.T) / 0.12f);
            if (glow) { if (hot > 0f) EfPuff(BdF(s.At), 6f, 20f, ZbGold.WithAlpha(0.4f * hot)); return; }
            BdStone1(s.At, s.Turn, s.Lean * (0.3f + 0.7f * u), s.W, s.Hgt * up, 9f, s.Seed + 200, hot, 0.5f * flash);
            for (int i = 0; i < 4; i++) { float z = (130f + 50f * EfNoise(s.Seed + i * 5)) * a - 340f * a * a; if (z < 0f) break; Vector3 q = s.At + new Vector3(70f * EfNoise(s.Seed * 3 + i) * a, (s.At.y < 0f ? -1f : 1f) * (30f + 60f * i) * a, 0f); V2 c = BdF(q); EfBegin(c, z + 3f); EfRock(c, 2.2f + 0.8f * i, s.Seed + i + (int)(a * 15f), new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.3f, 0.32f, 0.39f), new Rgba(0.6f, 0.64f, 0.74f), ZbGold.WithAlpha(0.5f), 1f); EfEnd(); }
        }

        /// The trench itself: a ragged dark cut, molten down its middle while it's fresh.
        public void BdTrench(Func<float, Vector3> way, float t, float t0, float off, float life, bool glow)
        {
            if (t < t0) return; const int n = 46; V2 mid = BdF(way(t)); EfBegin(mid); EfDown(); Vector3 a0 = way(t0) + new Vector3(off - 22f, 0f, 0f), b0 = way(t) + new Vector3(off, 0f, 0f); float whole = 320f; int cnt = Mathf.Max(1, (int)(n * (b0.x - a0.x) / whole));
            for (int i = 0; i < cnt; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1f) / n, x0 = a0.x + whole * u0, x1 = a0.x + whole * u1, age = 0f; for (float s = t0; s < t; s += 0.03f) if (way(s).x + off >= x1) { age = t - s; break; }
                float w0 = 15f + 5f * EfNoise(i * 3), w1 = 15f + 5f * EfNoise(i * 3 + 3), hot = Mathf.Clamp01(1f - age / 1.3f); V2 l0 = BdF(new Vector3(x0, -w0, 0f)), r0 = BdF(new Vector3(x0, w0, 0f)), l1 = BdF(new Vector3(x1, -w1, 0f)), r1 = BdF(new Vector3(x1, w1, 0f)), m0 = BdF(new Vector3(x0, 4f * EfNoise(i * 9), 0f)), m1 = BdF(new Vector3(x1, 4f * EfNoise(i * 9 + 9), 0f));
                if (!glow) { SetColor(new Rgba(0.03f, 0.03f, 0.05f, 0.9f)); Quad(l0, l1, r1, r0); Line(l0, l1, 2f, new Rgba(0.55f, 0.6f, 0.7f, 0.6f)); Line(r0, r1, 2f, new Rgba(0.55f, 0.6f, 0.7f, 0.35f)); }
                Line(m0, m1, glow ? 20f : 13f, new Rgba(1f, 0.42f, 0.1f, (glow ? 0.35f : 0.75f) * hot + (glow ? 0f : 0.1f))); if (!glow) Line(m0, m1, 5f, new Rgba(1f, 0.9f, 0.6f, hot * hot));
            }
            EfUp(); EfEnd();
        }

        /// Where the barrel goes in: sparks and stone thrown back off it.
        public void BdPlough(Vector3 p, float t, bool glow)
        {
            V2 c = BdF(p); EfBegin(c, 6f); if (glow) { EfPuff(c, 6f, 30f, ZbGold.WithAlpha(0.6f)); EfEnd(); return; } EfPuff(c, 5f, 11f, OaPale.WithAlpha(0.9f));
            for (int i = 0; i < 26; i++) { float u = Mathf.Repeat(EfNoise(i * 5) * 2f + ZbReal * 3.6f, 1f), a = u * 0.34f, g = MathX.Pi + 1.9f * EfNoise(i * 7), sp = 130f + 90f * EfNoise(i * 3), vz = 130f + 70f * EfNoise(i * 11); Func<float, Vector3> q = s => p + BdD(g) * (sp * s) + new Vector3(0f, 0f, 4f + vz * s - 380f * s * s); EfBar(BdW(q(a)), BdW(q(Mathf.Max(0f, a - 0.035f))), 2.4f * (1f - u), 0.4f, OaPale.WithAlpha(1f - u), ZbGold.WithAlpha(0f)); }
            EfEnd();
        }

        /// A charge's own lane on the floor, its arrows running down it.
        public void BdLane(Vector3 a, Vector3 b, float t, float dur, int k, bool glow)
        {
            float on = Mathf.Clamp01((t + 0.1f) / 0.1f) * (1f - Mathf.Clamp01((t - dur) / 0.5f)); if (on <= 0f) return; Rgba col = ZbLamp(0.3f * k); Vector3 d = (b - a).normalized, s = new Vector3(-d.y, d.x, 0f); float len = (b - a).magnitude, w = 26f; EfBegin(BdF((a + b) * 0.5f)); EfDown();
            if (!glow) { SetColor(col.WithAlpha(0.1f * on)); Quad(BdF(a + s * w), BdF(b + s * w), BdF(b - s * w), BdF(a - s * w)); for (int i = -1; i <= 1; i += 2) Line(BdF(a + s * (w * i)), BdF(b + s * (w * i)), 2f, col.WithAlpha(0.7f * on)); }
            for (float x = 14f; x < len; x += 24f) { float lit = Mathf.Clamp01(1f - Mathf.Abs(x / len - t / dur) * 2.4f); Vector3 q = a + d * x; for (int i = -1; i <= 1; i += 2) Line(BdF(q + s * (13f * i) - d * 10f), BdF(q), glow ? 7f : 4f, col.Mix(Rgba.White, 0.6f * lit).WithAlpha((glow ? 0.25f * lit : 0.35f + 0.6f * lit) * on)); }
            EfUp(); EfEnd();
        }

        /// The gun swung right round it at chest height.
        public void BdWhirl(Func<float, Vector3> way, float t, float t0, float t1, float g0, float sweep, bool glow)
        {
            float gone = Mathf.Clamp01((t - t1) / 0.16f); if (t < t0 || gone >= 1f) return; float u = Mathf.Clamp01((t - t0) / (t1 - t0 - 0.06f)); const int n = 30; Vector3 o = way(Mathf.Min(t, t1)) + new Vector3(0f, 0f, 30f); EfBegin(BdF(o), 30f);
            for (int i = 0; i < n; i++) { float a = u - 0.62f * i / n, b = u - 0.62f * (i + 1f) / n; if (b < 0f) break; float fa = (1f - i / (float)n) * (1f - gone), fb = (1f - (i + 1f) / n) * (1f - gone); Vector3 p = BdD(g0 + sweep * a), q = BdD(g0 + sweep * b); Rgba c = ZbLamp(0.3f); TmStrip(BdW(o + p * 22f), BdW(o + q * 22f), BdW(o + q * 54f), BdW(o + p * 54f), c.WithAlpha(0f), c.WithAlpha(0f), c.WithAlpha((glow ? 0.3f : 0.75f) * fb), c.WithAlpha((glow ? 0.3f : 0.75f) * fa)); if (!glow) TmStrip(BdW(o + p * 50f), BdW(o + q * 50f), BdW(o + q * 54f), BdW(o + p * 54f), OaPale.WithAlpha(0.3f * fa), OaPale.WithAlpha(0.3f * fb), OaPale.WithAlpha(fb), OaPale.WithAlpha(fa)); }
            EfEnd();
        }

        /// The charges it has left: three lights over its head, one going out a press.
        public void BdPips(Vector3 p, float[] at, float t, bool glow)
        {
            float on = 1f - Mathf.Clamp01((t - at[2] - 0.1f) / 0.15f); if (on <= 0f) return;
            for (int i = 0; i < 3; i++) { bool left = t < at[i]; float pop = left ? 0f : 1f - Mathf.Clamp01((t - at[i]) / 0.18f); if (!left && pop <= 0f) continue; Vector3 q = BdW(p + new Vector3(0f, 0f, 72f)); V2 c = new V2(q.x + 12f * (i - 1), q.y); Rgba col = ZbLamp(0.3f * i); if (glow) EfPuff(c, 72f, 8f + 14f * pop, col.WithAlpha(0.5f * on)); else EfBall(c, 72f, 3.6f * (1f + pop), col.Mix(Rgba.White, 0.3f + 0.6f * pop).WithAlpha(on * (left ? 1f : pop)), 10); }
        }
    }
}
