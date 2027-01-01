using System; using System.Collections.Generic; using System.Linq; using Arena; using UnityEngine;
// The Deployable Cover's rework acted out (Docs/CoverRework.md): ids for barriermock.sh, played by ShotBarrierMock.cs. A mockup: no game rules, no damage.
// "covtoday" is the game's own cover, drawn by its own code; the rest are built from the same steel (the "Cover" model's parts) in the cover's place.
namespace Arena
{
    public static partial class BarMocks
    {
        /// A wall of steel: its middle on the floor, the way it faces, how far it has toppled forward (degrees), half its width, how many panels high.
        public sealed class Steel { public int Id; public Vector3 At; public float Aim, Tip, Half = 41f, Up = 1f, Arm = 1f, Led = 1f, Dmg, Flash, Hot; public int Rows = 1; public Rgba Lamp = new Rgba(0.67f, 0.84f, 1f); }
        const float Land = 0.4f;

        const string ThL = "l 0 11 -10 23,.12 -12 -15 37,.2 17 -8 43,.3 21 -5 26,.5 17 -4 33", ThH = "h 0 9 12 21,.12 8 14 21,.2 2 15 22,.5 5 14 22", ThB = "b 0 -14 -14,.2 4 -4,.5 6 8", ThN = "n 0 4,.12 -12,.2 20,.32 15,.5 10", ThC = "c 0 2,.12 6,.2 9,.5 5",
            ThW = "w 0 0,.12 -38,.2 28,.5 26", ThU = "u 0 0,.12 3,.2 0", ThR = "R 0 -7 7 0,.12 -9 8 0,.2 -11 8 0", ThF = "L 0 7 -7 0,.1 4 -7 7,.2 11 -8 0";

        /// Steps from `a` to `b`: keys for a foot, `off` of a step late.
        static string Feet(float a, float b, float step, float y, float off, float reach = 8f)
        {
            var s = ""; var inv = System.Globalization.CultureInfo.InvariantCulture; int n = 0;
            for (float t = a + off * step; t + step <= b + 0.001f; t += step, n++) s += string.Format(inv, ",{0:0.###} {1} {2} 0,{3:0.###} {4} {2} 0,{5:0.###} 0 {2} 6", t, reach, y, t + step * 0.55f, -reach, t + step * 0.78f);
            return s;
        }
        /// A shot, ours or theirs, until `stop` says where it is stopped (rung off steel) or it has gone `reach`.
        static float Fly(BarMock m, float t0, Vector3 from, Vector3 to, bool ours, float speed, float reach, Func<Vector3, float, bool> stop, bool mark = true)
        {
            Vector3 d = to - from; d.z = 0f; if (!ours) reach = Mathf.Min(reach, d.magnitude); d = d.normalized; from.z = 24f; float t1 = t0 + reach / speed; bool met = false;
            for (float t = t0; t < t1; t += 1f / 300f) if (stop != null && stop(from + d * (speed * (t - t0)), t)) { t1 = t; met = true; break; }
            m.Balls.Add(new BarMock.Ball { Ours = ours, At = s => On(s, t0, t1) ? from + d * (speed * (s - t0)) : (Vector3?)null });
            if (met && mark) { Vector3 at = from + d * (speed * (t1 - t0)); m.Hits.Add(H(t1, at.x, at.y, 0.6f, Ang(-d), 0f, 0.4f, 24f, 'b', true)); }
            return t1;
        }
        static Func<Vector3, float, bool> Face(Func<float, Vector3> at, float half, float from, float to) => (p, t) => t > from && t < to && Mathf.Abs(p.x - at(t).x) < 8f && Mathf.Abs(p.y - at(t).y) < half + 4f;
        static float Rung(BarMock m, float t, Vector3 at, float half) { float f = 0f; foreach (var h in m.Hits) if (h.Kind == 'b') { float a = t - h.T; if (a >= 0f && a < 0.1f && Mathf.Abs(h.At.x - at.x) < 24f && Mathf.Abs(h.At.y - at.y) < half + 6f) f = Mathf.Max(f, 0.5f * (1f - a / 0.1f)); } return f; }
        static BarMock.Blow B(float t, Vector3 go, float up, float stun = 0.8f, float dur = 0.5f) => new BarMock.Blow { T = t, Dur = dur, Go = go, Up = up, Stun = stun, Hurts = true };
        static readonly Rgba CvGold = new Rgba(1f, 0.74f, 0.22f), CvBlue = new Rgba(0.67f, 0.84f, 1f);

        static BarMock CovMake(string id) { var m = CovBuild(id); if (m != null) m.Turn = 0.5f; return m; }
        static BarMock CovBuild(string id)
        {
            BarMock m; const float X = 64f;
            switch (id)
            {
                // ---- Today: it's thrown, it stands, it stops shots ----
                case "covtoday":
                    {
                        Func<float, Vector3> wall = t => V(X, 0f); const float cast = 0.3f; Zone z = null;
                        m = new BarMock { Game = true, Len = 3.6f, Zoom = 2.8f, Look = t => new V2(112f, 0f) }; Stand(m, 236f, -56f, 262f, 2f, 240f, 60f); m.Foes.Add(new BarMock.Foe { Walk = t => V(Mathf.Lerp(250f, X + 18f, L(t, 0.6f, 2.4f)), 16f) });
                        for (int i = 0; i < 20; i++) Fly(m, 0.5f + 0.15f * i, m.Foes[i % 3].Stand, V(0f, (i * 7 % 5 - 2) * 9f), false, 320f, 400f, Face(wall, 41f, cast + Game.CoverSolid, 9f));
                        m.Each = (g, me, t) =>
                        {
                            float up = t - cast; if (up < 0f) return;
                            if (z == null) { z = new Zone { Id = 77, Kind = ZoneKind.Cover, Owner = me.Id, Radius = 41f, Duration = Game.CoverLife, SoakMax = 400f, GuardFrac = 1f }; }
                            z.Pos = ArenaApp.ZbHome + XY(V(X, 0f)); z.Aim = ArenaApp.ZbTurn; z.T = z.Duration - up; z.BlockHp = 400f - 11f * m.Hits.Count(h => h.T < t); z.GuardFrac = z.BlockHp / 400f; ArenaApp.ZcAge = up; g.Zones[z.Id] = z;
                            if (up < Game.CalloutTime) g.Effects.Add(new Effect { Kind = FxKind.Callout, Pos = me.Pos, Pos2 = new V2(me.Id, (float)AbilityId.DeployableCover), Color = new Rgba(1f, 1f, 1f), T = up, Dur = Game.CalloutTime });
                            foreach (var h in m.Hits) if (t >= h.T && t < h.T + 0.22f) g.Effects.Add(new Effect { Kind = FxKind.CoverHit, Pos = ArenaApp.ZbHome + XY(h.At), Pos2 = z.Pos + V2.FromAngle(z.Aim), Color = new Rgba(0.8f, 0.9f, 1f), Radius = 5f, T = t - h.T, Dur = 0.22f });
                        };
                        return m;
                    }

                // ---- Breach Kick: pressed again beside it, it's booted across the room, through everyone in the way, and stands there ----
                case "kick":
                    {
                        const float boot = 1.52f, stop = 2.12f, far = 318f;
                        Func<float, Vector3> wall = t => V(X - 4f * S(t, boot - 0.02f, boot) + (far - X) * (t < boot ? 0f : Mathf.Pow(L(t, boot, stop), 0.72f)), 0f);
                        m = new BarMock
                        {
                            Len = 3.1f, Zoom = 2.65f, Look = t => new V2(Mathf.Lerp(96f, 196f, S(t, 1.45f, 2.1f)), 0f), Base = t => V(26f * S(t, 1.12f, 1.44f), 0f),
                            Body = C(ThL + ",1.1 17 -4 33,1.34 -4 -15 30,1.5 -9 -17 36,1.62 -10 -16 36,1.9 9 -8 27,2.6 11 -10 23|" + ThH + ",1.1 5 14 22,1.34 4 17 26,1.5 -2 20 30,1.62 -2 19 30,1.9 7 14 23,2.6 9 12 21|" + ThB + ",1.1 6 8,1.34 -10 30,1.52 -14 46,1.66 -14 44,1.95 0 0,2.6 -14 -14|" + ThN + ",1.1 12,1.34 8,1.5 -26,1.62 -28,1.84 16,2.1 8,2.6 4"
                                + "|" + ThC + ",1.1 6,1.34 11,1.5 2,1.62 2,1.82 11,2.1 5,2.6 2|" + ThW + ",1.1 22,1.34 30,1.5 -24,1.64 -26,1.9 0,2.6 0|" + ThU + ",1.34 0,1.48 7,1.56 7,1.74 0|" + ThR + ",1.1 -11 8 0,1.22 2 8 6,1.3 4 8 0,1.36 -9 8 4,1.44 9 6 24,1.52 31 2 25,1.6 30 2 24,1.74 15 7 5,1.82 15 8 0,2.4 12 8 0,2.6 -7 7 0"
                                + "|" + ThF + ",1.16 11 -8 0,1.3 -6 -8 0,1.36 4 -8 6,1.44 4 -7 0,2.4 -5 -8 0,2.6 7 -7 0"),
                        };
                        var at = new[] { V(150f, -20f), V(176f, 18f), V(208f, -30f), V(224f, 8f), V(262f, 30f), V(270f, -12f) };
                        for (int k = 0; k < at.Length; k++)
                        {
                            Vector3 p = at[k]; float met = boot; while (wall(met).x + 17f < p.x && met < stop) met += 0.002f; int n = k;
                            m.Foes.Add(new BarMock.Foe { Stand = p, Walk = t => V(t < met ? p.x : Mathf.Max(p.x, wall(Mathf.Min(t, stop)).x + 17f + 4f * (n % 3)), p.y, On(t, met, stop) ? 5f + 5f * Mathf.Abs(Mathf.Sin(t * 26f + n)) : 0f) });
                            m.Hits.Add(H(met, p.x - 10f, p.y, 1.25f, 0f, k < 2 ? 0.03f : 0.012f, 4f, 25f, 'h', true)); var f = m.Foes[k]; f.Blows.Add(B(met, V(0f, 0f), 14f, 1.4f, 0.24f));
                            f.Blows.Add(B(stop + 0.01f, V(58f + 20f * (k % 3), p.y * 2.3f + (k % 2 == 0 ? 14f : -14f)), 40f + 6f * (k % 3), 1f, 0.6f));
                        }
                        m.Foes.Add(new BarMock.Foe { Stand = V(424f, -52f) }); m.Foes.Add(new BarMock.Foe { Stand = V(430f, 56f) });
                        for (int i = 0; i < 13; i++) { var f = m.Foes[new[] { 2, 3, 6, 5, 7 }[i % 5]]; Fly(m, 0.3f + 0.085f * i, f.Stand, V(0f, (i * 7 % 5 - 2) * 8f), false, 340f, 420f, Face(wall, 41f, 0.56f, 9f)); }
                        for (int i = 0; i < 5; i++) { var f = m.Foes[6 + i % 2]; Fly(m, 2.2f + 0.14f * i, f.Stand, V(30f, 0f), false, 340f, 330f, Face(wall, 41f, 0.56f, 9f)); }
                        m.Hits.Add(H(boot, X - 8f, 0f, 2.2f, 0f, 0.11f, 11f, 22f, 'h', true)); m.Hits.Add(H(boot + 0.001f, 40f, 0f, 62f, 0f, 0f, 0f, 0f, 'w', true));
                        m.Hits.Add(H(stop, far, 0f, 84f, 0f, 0.07f, 11f, 0f, 's', true)); m.Hits.Add(H(stop + 0.001f, far + 6f, 0f, 1.9f, 0f, 0f, 0f, 24f, 'h', true));
                        m.Things = a => { float t = ArenaApp.ZbT; a.ZcToss(V(18f, -8f, 42f), V(X, 0f), t, 0.2f, Land); if (t >= Land) { Vector3 w = wall(t); a.ZcWall(new Steel { Id = 1, At = w + V(0f, 0f, On(t, boot, stop) ? 1.6f * Mathf.Abs(Mathf.Sin(t * 60f)) : 0f), Tip = t < boot ? 0f : t < stop ? -13f * Out(t, boot, boot + 0.08f) : Mathf.Lerp(-13f, 0f, Out(t, stop, stop + 0.1f)) + 9f * Hop(t, stop + 0.02f, stop + 0.24f), Arm = 1f, Dmg = 0.24f * L(t, 0.5f, 1.5f) + 0.26f * L(t, boot, stop), Flash = Mathf.Max(Rung(m, t, w, 41f), t > boot ? 1f - L(t, boot, boot + 0.12f) : 0f), Hot = On(t, boot, 3f) ? 0.7f * (1f - S(t, stop, stop + 0.5f)) : 0f }, t - Land); } };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; a.ZcLanding(V(X, 0f), 41f, t - Land, glow); if (t > boot) { a.ZcSkid(wall, 41f, t, boot, stop, glow); } };
                        return m;
                    }

                // ---- Rampart: the floor bursts up into a row of plates, throwing whoever stands there; each press marches it on ----
                case "rampart":
                    {
                        const int N = 7; var rows = new[] { 0.3f, 1.3f, 2.14f }; var xs = new[] { 92f, 176f, 260f }; const float lag = 0.05f;
                        Func<int, int, Vector3> spot = (r, i) => { float y = (i - 3) * 44f; return V(xs[r] - 0.0016f * y * y, y); }; Func<int, int, float> when = (r, i) => rows[r] + lag * Mathf.Abs(i - 3) + 0.03f;
                       
                        m = new BarMock
                        {
                            Len = 3.3f, Zoom = 2.5f, Look = t => new V2(118f + 50f * S(t, 1.2f, 2.2f), 0f),
                            Body = C("l 0 11 -10 23,.14 2 -14 52,.2 4 -13 52,.3 20 -7 9,.5 20 -7 9,.74 15 -6 29,1.06 14 -8 28,1.18 -6 -18 30,1.3 24 -10 44,1.5 22 -8 40,1.7 15 -6 30,1.92 12 -8 28,2.02 -6 -18 30,2.14 25 -10 46,2.4 22 -8 40,2.9 11 -10 23|h 0 9 12 21,.14 5 15 23,.3 0 17 22,.5 0 17 22,.74 5 14 22,1.18 8 13 22,1.3 0 16 22,1.7 5 14 22,2.02 8 13 22,2.14 0 16 22,2.9 9 12 21"
                                + "|b 0 -14 -14,.3 32 -20,.5 32 -20,.74 6 6,1.18 -10 0,1.3 20 -8,1.7 6 6,2.02 -10 0,2.14 20 -8,2.9 -14 -14|n 0 4,.14 -16,.3 44,.5 40,.74 12,1.18 4,1.3 20,1.5 16,1.7 11,2.02 2,2.14 22,2.4 16,2.9 4|c 0 2,.14 0,.3 14,.5 14,.74 6,1.18 9,1.3 6,1.7 6,2.02 9,2.14 6,2.9 2"
                                + "|w 0 0,.14 -26,.3 32,.5 28,.74 20,1.18 -36,1.3 26,1.7 18,2.02 -38,2.14 28,2.4 22,2.9 0|u 0 0,.17 11,.22 10,.3 0|R 0 -7 7 0,.14 -7 7 3,.3 -14 8 0,.62 -14 8 0,.74 -10 8 0,2.9 -7 7 0|L 0 7 -7 0,.14 6 -7 4,.3 12 -9 0,1.1 12 -9 0,1.2 11 -9 8,1.3 14 -9 0,1.94 14 -9 0,2.04 12 -9 8,2.14 15 -9 0,2.9 7 -7 0"),
                        };
                        var seats = new[] { V(96f, -4f), V(82f, 52f), V(74f, -96f), V(170f, 30f), V(166f, -50f), V(252f, -8f), V(246f, 74f), V(262f, -70f), V(300f, 20f) };
                        foreach (var p in seats) m.Foes.Add(new BarMock.Foe { Stand = p });
                        for (int r = 0; r < 3; r++)
                        {
                            m.Hits.Add(r == 0 ? H(rows[0], 20f, -7f, 62f, 0f, 0.05f, 8f, 0f, 's', true) : H(rows[r], 22f, -6f, 40f, 0f, 0.03f, 4f, 0f, 'w', true));
                            for (int k = 0; k < m.Foes.Count; k++)
                            {
                                var f = m.Foes[k]; Vector3 p = f.At(rows[r]); int i = Mathf.Clamp(Mathf.RoundToInt(p.y / 44f) + 3, 0, N - 1); Vector3 w = spot(r, i); if (p.x - w.x > 46f || p.x - w.x < -84f || Mathf.Abs(p.y - w.y) > 30f) continue;
                                float t = when(r, i) + 0.02f; f.Blows.Add(B(t, V(w.x + 74f + 30f * EfN(k * 7 + r) - p.x, 20f * EfN(k * 3 + r)), 52f + 8f * EfN(k * 5 + r), 1f, 0.62f)); m.Hits.Add(H(t, p.x - 4f, p.y, 1.3f, 0f, 0.018f, 3.4f, 24f, 'h', true));
                            }
                        }
                        Func<int, float, int> row = (i, t) => t >= when(2, i) ? 2 : t >= when(1, i) ? 1 : 0;
                        Func<Vector3, float, bool> stopped = (p, t) => { for (int i = 0; i < N; i++) { if (t < when(0, i)) continue; Vector3 w = spot(row(i, t), i); if (Mathf.Abs(p.x - w.x) < 8f && Mathf.Abs(p.y - w.y) < 23f) return true; } return false; };
                        for (int i = 0; i < 26; i++) { var f = m.Foes[new[] { 8, 5, 7, 6 }[i % 4]]; float t = 0.2f + 0.095f * i; if (f.At(t).z > 1f || f.Stunned(t)) f = m.Foes[8]; if (f.Stunned(t)) continue; Fly(m, t, f.At(t), V(0f, (i * 7 % 5 - 2) * 9f), false, 330f, 420f, stopped); }
                        m.Things = a =>
                        {
                            float t = ArenaApp.ZbT;
                            for (int i = 0; i < N; i++) for (int r = 0; r < 3; r++)
                            {
                                float a0 = t - when(r, i), a1 = r < 2 ? t - when(r + 1, i) + 0.05f : -1f; if (a0 < 0f || a1 > 0.16f) continue; Vector3 w = spot(r, i); float up = ArenaApp.ZcSpring(L(a0, 0f, 0.17f)) * (1f - In(a1, 0f, 0.16f));
                                a.ZcWall(new Steel { Id = 10 + r * 8 + i, At = w, Aim = 0.0032f * w.y, Half = 21f, Up = up, Arm = 0f, Tip = -6f, Led = L(a0, 0.1f, 0.2f), Flash = Mathf.Max(Rung(m, t, w, 21f), 0.8f * (1f - L(a0, 0f, 0.16f))), Lamp = CvGold, Dmg = 0.12f * r }, 9f);
                            }
                        };
                        m.Fx = (a, glow) =>
                        {
                            float t = ArenaApp.ZbT; for (int r = 0; r < 3; r++) { if (t < rows[r] - 0.02f) continue; for (int i = 0; i < N; i++) { Vector3 w = spot(r, i); a.ZcRunner(r == 0 ? V(20f, -7f) : spot(r - 1, i), w, t - rows[r] + 0.03f, when(r, i) - rows[r] + 0.05f, r * 50 + i * 7, glow); a.ZcBurst(w, 21f, t - when(r, i), r * 31 + i * 5, glow); } }
                        };
                        return m;
                    }

                // ---- Firing Line: shots from behind it go through its rail and come out as heavy burning bolts ----
                case "nest":
                    {
                        const float Half = 78f, lit = 0.86f; Func<float, Vector3> wall = t => V(X, 0f); var al = new[] { V(-22f, -58f), V(-26f, 56f) }; const float big = 2.56f;
                        m = new BarMock
                        {
                            Len = 3.5f, Zoom = 2.6f, Look = t => new V2(134f, 0f),
                            Body = C(ThL + ",.9 17 -4 33,2.2 17 -4 33,2.3 10 4 27,2.44 9 5 26,2.56 17 -3 31,2.62 11 -2 34,2.9 17 -4 33,3.4 17 -4 33|" + ThH + ",.9 5 14 25,1.0 5 14 26,1.04 1 14 27,1.14 5 14 26,1.5 5 14 26,1.54 1 14 27,1.64 5 14 26,2.0 5 14 26,2.04 1 14 27,2.14 5 14 26,2.44 4 14 24,2.56 5 14 26,2.6 -5 15 29,2.84 4 14 26,3.4 5 14 24|" + ThB + ",.9 2 2,1.0 1 0,1.04 1 12,1.14 1 0,1.5 1 0,1.54 1 12,1.64 1 0,2.0 1 0,2.04 1 12,2.14 1 0,2.44 2 8,2.56 1 0,2.6 1 24,2.84 1 2,3.4 4 4"
                                + "|" + ThN + ",.9 13,1.0 13,1.04 7,1.14 13,1.5 13,1.54 7,1.64 13,2.0 13,2.04 7,2.14 13,2.44 19,2.56 16,2.6 -6,2.84 10,3.4 8|" + ThC + ",.9 7,2.3 9,2.44 13,2.56 8,2.84 6,3.4 5|" + ThW + ",.9 26,3.4 26|" + ThU + ",3.4 0|" + ThR + ",.9 -13 8 0,2.56 -13 8 0,2.64 -19 9 0,3.4 -13 8 0|" + ThF + ",.9 10 -8 0,3.4 10 -8 0"),
                        };
                        m.Allies.AddRange(al); var seats = new[] { V(214f, -66f), V(226f, 4f), V(210f, 62f), V(262f, -40f), V(270f, 34f), V(300f, -4f), V(304f, 74f), V(300f, -84f) }; foreach (var p in seats) m.Foes.Add(new BarMock.Foe { Stand = p });
                        for (int i = 0; i < 22; i++) { var f = m.Foes[i % 8]; float t = 0.25f + 0.1f * i; Fly(m, t, f.Stand, i % 3 == 0 ? V(0f, 0f) : al[i % 2], false, 330f, 420f, Face(wall, Half, 0.56f, 9f)); }
                        var bolts = new List<Vector4>(); var ways = new List<Vector3>();
                        Action<float, Vector3, float, float> shoot = (t, from, g, size) =>
                        {
                            Vector3 d = Dir(g), p0 = from + d * 30f; float run = (X - p0.x) / d.x, pass = Fly(m, t, p0, p0 + d * 50f, true, 620f, run, null); Vector3 p = p0 + d * run; bolts.Add(new Vector4(pass, p.x, p.y, size)); ways.Add(d);
                            for (int s = 0; s < 1; s++) foreach (var f in m.Foes) { Vector3 q = f.At(pass + 0.15f) - p; float along = q.x * d.x + q.y * d.y, off = Mathf.Abs(q.x * d.y - q.y * d.x); if (along < 0f || off > 13f + 10f * (size - 1f)) continue; float hit = pass + along / 900f; f.Blows.Add(B(hit, d * (size > 1.5f ? 74f : 9f), size > 1.5f ? 44f : 9f, size > 1.5f ? 1f : 0.3f, size > 1.5f ? 0.55f : 0.25f)); m.Hits.Add(H(hit, p.x + d.x * (along - 7f), p.y + d.y * (along - 7f), size > 1.5f ? 1.6f : 0.95f, g, size > 1.5f ? 0.02f : 0f, size > 1.5f ? 5f : 1.2f, 25f, 'h', true)); }
                        };
                        foreach (float t in new[] { 1.02f, 1.52f, 2.02f }) for (int i = -1; i <= 1; i++) shoot(t + 0.002f * Mathf.Abs(i), V(0f, 6f), 0.17f * i, 1f);
                        for (int i = 0; i < 11; i++) { int k = i % 2; shoot(0.94f + 0.14f * i, al[k], (k == 0 ? 0.06f : -0.06f) + 0.09f * (i % 3 - 1), 0.85f); }
                        for (int i = -2; i <= 2; i++) shoot(big + 0.001f * Mathf.Abs(i), V(0f, 6f), 0.15f * i, 1.75f); m.Hits.Add(H(big, 34f, 6f, 1.6f, 0f, 0.08f, 11f, 28f, 'h', true));
                        bolts = bolts.ToList(); Func<float, float> heat = t => Mathf.Clamp01(0.12f * bolts.Count(b => b.x < t && b.w < 2f) / 2.4f) * (1f - S(t, big + 0.1f, big + 0.6f));
                        m.Things = a => { float t = ArenaApp.ZbT; a.ZcToss(V(18f, -8f, 42f), V(X, 0f), t, 0.2f, Land); if (t >= Land) a.ZcWall(new Steel { Id = 1, At = V(X, 0f), Half = Half, Dmg = 0.2f * L(t, 0.6f, 3f), Flash = Rung(m, t, V(X, 0f), Half) * 0.5f, Lamp = CvBlue.Mix(CvGold, S(t, lit - 0.1f, lit)), Hot = 0.65f * heat(t) }, t - Land); };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; a.ZcLanding(V(X, 0f), Half, t - Land, glow); a.ZcRail(V(X, 0f), Half, S(t, lit - 0.12f, lit + 0.08f), heat(t), t, bolts, glow); for (int i = 0; i < bolts.Count; i++) a.ZcBolt(bolts[i], ways[i], t, glow); };
                        return m;
                    }

                // ---- Timber: twice as tall; pressed again, you put your shoulder into it and it comes down on them ----
                case "timber":
                    {
                        const float shove = 1.62f, down = 2.06f, Half = 62f, tall = 92f; Func<float, Vector3> wall = t => V(X, 0f);
                        Func<float, float> tip = t => t < shove ? 2f * Mathf.Sin(t * 9f) * L(t, 1f, 1.4f) * 0.4f : t < down ? 90f * Mathf.Pow(L(t, shove, down), 2.1f) : 90f - 7f * Hop(t, down, down + 0.16f);
                        m = new BarMock
                        {
                            Len = 3.2f, Zoom = 2.8f, Look = t => new V2(Mathf.Lerp(100f, 118f, S(t, 1.5f, 2.1f)), -6f), Base = t => V(-20f * S(t, 1.12f, 1.36f) + 58f * In(t, 1.36f, shove), 0f),
                            Body = C(ThL + ",1.1 17 -4 33,1.34 2 -13 26,1.5 4 -12 27,1.62 13 -7 30,1.78 24 -9 34,1.95 25 -9 33,2.2 15 -8 27,2.8 11 -10 23|" + ThH + ",1.1 5 14 22,1.34 2 17 22,1.62 -4 18 23,1.95 -2 18 24,2.2 6 14 22,2.8 9 12 21|" + ThB + ",1.1 6 8,1.34 -24 20,1.62 -50 24,1.95 -46 24,2.2 -10 0,2.8 -14 -14|" + ThN + ",1.1 10,1.34 20,1.5 30,1.62 36,1.78 40,1.95 36,2.06 22,2.14 8,2.4 6,2.8 4"
                                + "|" + ThC + ",1.1 5,1.34 11,1.5 8,1.62 9,1.95 11,2.2 5,2.8 2|" + ThW + ",1.1 22,1.34 20,1.5 44,1.62 62,1.8 30,1.95 20,2.2 4,2.8 0|" + ThU + ",1.36 0,1.44 4,1.52 0|" + ThR + ",1.12 -11 8 0,1.22 -14 8 5,1.34 -14 8 0,1.42 4 8 8,1.5 14 8 0,1.62 -10 8 0,1.95 -16 9 0,2.4 -10 8 0,2.8 -7 7 0"
                                + "|" + ThF + ",1.12 11 -8 0,1.34 8 -8 0,1.48 -8 -8 3,1.56 6 -8 7,1.62 16 -9 0,1.95 12 -9 0,2.8 7 -7 0"),
                        };
                        var seats = new[] { V(88f, -34f), V(92f, 6f), V(86f, 42f), V(118f, -16f), V(122f, 28f), V(142f, 0f) }; var far = new[] { V(210f, -60f), V(240f, 20f), V(220f, 70f), V(250f, -40f), V(262f, 50f), V(280f, 0f) };
                        for (int k = 0; k < 6; k++) { Vector3 a0 = far[k], b0 = seats[k]; int n = k; m.Foes.Add(new BarMock.Foe { Walk = t => Mix(a0, b0, L(t, 0.3f, 1.42f + 0.02f * n)) + V(t > 1.46f && t < shove ? 2f * Mathf.Sin(t * 40f + n) : 0f, 0f) }); }
                        Stand(m, 286f, -74f, 292f, 84f); for (int k = 0; k < 6; k++) { float d = seats[k].x - X; m.Foes[k].Gone = t => t > shove + 0.1f && t < down + 0.02f && d / Mathf.Tan(Mathf.Min(89.9f, tip(t)) * Mathf.Deg2Rad) < 27f; }
                        for (int i = 0; i < 9; i++) { var f = m.Foes[i % 3 == 0 ? i % 6 : 6 + i % 2]; float t = 0.15f + 0.08f * i; Fly(m, t, f.At(t), V(0f, (i * 7 % 5 - 2) * 9f), false, 330f, 420f, Face(wall, Half, 0.56f, shove + 0.1f)); }
                        for (int k = 0; k < 6; k++) { var f = m.Foes[k]; Vector3 p = f.At(down); float s = Mathf.Abs(p.y) < 12f ? (k % 2 == 0 ? 1f : -1f) : Mathf.Sign(p.y); f.Blows.Add(B(down + 0.02f, V(64f + 9f * (k % 3), s * (78f - Mathf.Abs(p.y) + 8f * (k % 2))), 44f + 7f * (k % 3), 1.2f, 0.62f)); m.Hits.Add(H(down + 0.012f, p.x + 10f, p.y, 1.5f, s * 0.9f, 0f, 0f, 20f, 'h', true)); }
                        foreach (var f in m.Foes.Skip(6)) f.Blows.Add(B(down + 0.16f, V(38f, 0f), 18f, 0.8f, 0.4f));
                        m.Hits.Add(H(shove, X - 8f, 0f, 1.6f, 0f, 0.07f, 6f, 30f, 'h', true)); m.Hits.Add(H(down, X + 52f, 0f, 118f, 0f, 0.13f, 16f, 0f, 's', true)); m.Hits.Add(H(down + 0.002f, X + 48f, 0f, 190f, 0f, 0f, 0f, 0f, 'w', true));
                        m.Things = a => { float t = ArenaApp.ZbT; a.ZcToss(V(18f, -8f, 42f), V(X, 0f), t, 0.2f, Land); if (t >= Land) a.ZcWall(new Steel { Id = 1, At = V(X, 0f), Half = Half, Rows = 3, Tip = tip(t), Arm = 1f - L(t, shove, shove + 0.1f), Dmg = 0.3f * L(t, 0.6f, 1.6f) + 0.3f * L(t, down, down + 0.05f), Flash = Mathf.Max(Rung(m, t, V(X, 0f), Half), t > down ? 0.9f * (1f - L(t, down, down + 0.14f)) : 0f) }, t - Land); };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; a.ZcLanding(V(X, 0f), Half, t - Land, glow); a.ZcFall(V(X, 0f), Half, tall, tip(t), L(t, shove, down), t - down, glow); };
                        return m;
                    }

                // ---- Mine Flail: it's on tracks with a drum of chains in front; it rolls on by itself and beats up what it meets ----
                case "flail":
                    {
                        const float go = 0.8f, rev = 2.5f, end = 2.95f; Func<float, float> run = t => 62f * Mathf.Max(0f, Mathf.Min(t, rev) - go) * S(t, go - 0.3f, go + 0.3f) + 118f * S(t, rev, end); Func<float, Vector3> wall = t => V(X + run(t), 0f); Func<float, float> spin = t => 9f * Mathf.Max(0f, t - go + 0.15f) * 1.6f + 22f * Mathf.Max(0f, t - rev + 0.2f);
                        var inv = System.Globalization.CultureInfo.InvariantCulture; Func<float, Vector3> walk = t => V(62f * Mathf.Max(0f, Mathf.Min(t, rev) - go) * S(t, go - 0.3f, go + 0.3f) + 20f * S(t, rev, end), 0f);
                        string fire = "", kick = ""; var shots = new[] { 1.12f, 1.62f, 2.12f }; foreach (float s in shots) { fire += string.Format(inv, ",{0:0.00} 5 14 26,{1:0.00} 1 14 28,{2:0.00} 5 14 26", s - 0.03f, s + 0.02f, s + 0.14f); kick += string.Format(inv, ",{0:0.00} 1 1,{1:0.00} 1 14,{2:0.00} 1 1", s - 0.03f, s + 0.02f, s + 0.14f); }
                        m = new BarMock
                        {
                            Len = 3.7f, Zoom = 2.65f, Look = t => new V2(108f + run(t) * 0.76f, 0f), Base = walk,
                            Body = C(ThL + ",.9 17 -4 33,2.3 17 -4 33,2.44 2 -14 46,2.54 24 -6 36,2.9 20 -6 32,3.5 11 -10 23|" + ThH + fire + ",2.44 4 15 22,3.5 9 12 21|" + ThB + kick + ",2.44 10 14,3.5 -14 -14|" + ThN + ",.9 9,2.3 9,2.44 -8,2.54 18,2.9 10,3.5 4|" + ThC + ",.9 6,2.9 6,3.5 2|" + ThW + ",.9 24,2.3 24,2.44 -16,2.54 26,2.9 16,3.5 0|" + ThU + ",3.5 0"
                                + "|" + ThR + Feet(0.8f, 2.8f, 0.44f, 8f, 0f, 9f) + ",3.0 -9 8 0|" + ThF + Feet(0.8f, 2.6f, 0.44f, -8f, 0.5f, 9f) + ",2.95 9 -8 0"),
                        };
                        m.Allies.Add(V(-34f, -40f)); m.Allies.Add(V(-38f, 42f)); m.AllyGo = walk;
                        var seats = new[] { V(150f, -16f), V(172f, 24f), V(206f, -32f), V(214f, 6f), V(258f, 30f), V(276f, -20f), V(300f, 8f) }; foreach (var p in seats) { Vector3 q = p; m.Foes.Add(new BarMock.Foe { Stand = p, Walk = t => q - V(16f * L(t, 0.4f, 1.5f), 0f) }); }
                        var last = new float[seats.Length]; var times = new int[seats.Length];
                        for (float t = go; t < end; t += 1f / 240f) for (int k = 0; k < seats.Length; k++) { var f = m.Foes[k]; Vector3 p = f.At(t); if (t - last[k] < 0.3f || p.z > 12f || p.x > wall(t).x + 44f || p.x < wall(t).x - 20f || Mathf.Abs(p.y) > 50f) continue; bool wild = t > rev; last[k] = t; times[k]++; f.Blows.Add(B(t, V(wild ? 104f : 46f, p.y * 0.25f), wild ? 58f : 34f, 0.5f, wild ? 0.6f : 0.42f)); m.Hits.Add(H(t, p.x - 6f, p.y, wild ? 1.6f : 1.15f, 0.2f, wild ? 0.03f : 0.015f, wild ? 7f : 3f, 22f, 'h', true)); }
                        m.Foes.Add(new BarMock.Foe { Stand = V(430f, -62f) }); m.Foes.Add(new BarMock.Foe { Stand = V(436f, 66f) }); m.Foes.Add(new BarMock.Foe { Stand = V(470f, 4f) });
                        for (int i = 0; i < 24; i++) { var f = m.Foes[seats.Length + i % 3]; float t = 0.25f + 0.11f * i; Fly(m, t, f.At(t), walk(t) + V(0f, (i * 7 % 5 - 2) * 11f), false, 330f, 420f, Face(wall, 46f, 0.56f, 9f)); }
                        foreach (float s in shots) for (int i = -1; i <= 1; i++) Fly(m, s, walk(s) + V(30f, 6f), walk(s) + V(130f, 6f + 16f * i), true, 620f, 260f, null, false);
                        for (int i = 0; i < 10; i++) { float t = 1f + 0.17f * i; Vector3 p = m.Allies[i % 2] + walk(t) + V(26f, 0f); Fly(m, t, p, p + V(100f, i % 2 == 0 ? 8f : -8f), true, 620f, 260f, null, false); }
                        m.Hits.Add(H(end, X + run(end) + 20f, 0f, 74f, 0f, 0.05f, 9f, 0f, 's', true));
                        m.Things = a => { float t = ArenaApp.ZbT; a.ZcToss(V(18f, -8f, 42f), V(X, 0f), t, 0.2f, Land); if (t >= Land) a.ZcWall(new Steel { Id = 1, At = wall(t) + V(0f, 0f, 7f * L(t, 0.5f, 0.66f) + (On(t, go, end) ? 0.5f * Mathf.Sin(t * 70f) : 0f)), Half = 46f, Arm = 0.75f, Tip = -5f * S(t, rev, rev + 0.1f) * (1f - S(t, end, end + 0.1f)), Dmg = 0.35f * L(t, 0.6f, 3f), Flash = Rung(m, t, wall(t), 46f), Lamp = CvBlue.Mix(CvGold, S(t, rev - 0.2f, rev)), Hot = 0.3f * S(t, rev, end) * (1f - S(t, end, end + 0.4f)) }, t - Land, L(t, 0.54f, 0.72f), spin(t), run(t), t < end ? S(t, go - 0.2f, go) : 1f - S(t, end, end + 0.4f)); };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; a.ZcLanding(V(X, 0f), 46f, t - Land, glow); a.ZcThresh(wall, 46f, t, go, end + 0.1f, rev, glow); };
                        return m;
                    }
            }
            return null;
        }
        static float EfN(int i) => Mathf.Sin(i * 127.1f + 3.3f);
    }

    public partial class ArenaApp
    {
        public static float ZcAge;
        static readonly Rgba ZcSteel = new Rgba(0.557f, 0.596f, 0.639f), ZcIron = new Rgba(0.19f, 0.215f, 0.25f), ZcHazard = new Rgba(0.95f, 0.7f, 0.2f), ZcSmoke = new Rgba(0.56f, 0.56f, 0.6f);
        public static float ZcSpring(float u) => u <= 0f ? 0f : CoverBack(u);
        static V2 ZcAt(Vector3 v) => ZbHome + BarMocks.XY(v);
        int zcPose;

        /// From DrawCover (the zone pass): the mockup's things. False: the game's own cover is drawn.
        bool ZcThings() { if (ZbNow == null || ZbNow.Things == null) return false; ZbNow.Things(this); return true; }

        /// The canister on its way from the hand to where it lands.
        public void ZcToss(Vector3 a, Vector3 b, float t, float t0, float t1)
        {
            if (t < t0 - 0.16f || t >= t1) return; float u = Mathf.Clamp01((t - t0) / (t1 - t0)); Vector3 p = Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, 46f * Mathf.Sin(MathX.Pi * u));
            if (t < t0) p = ZbLeft(ZbNow, t) + new Vector3(0f, 0f, 3f);
            if (!MsThingBegin(901, ZcAt(p), t * 9f, 1f, CoverLed, 30f, ++zcPose, 1f, 0f, p.z)) return;
            var q = BmBone.Root.Turn(Vector3.zero, t * 15f); msGloss = 0.7f;
            MsBox(q.O, q.X, q.Y, q.Z, new Vector3(8.5f, 5f, 4.4f), 1.4f, ZcSteel); MsBox(q.O, q.X, q.Y, q.Z, new Vector3(2f, 5.6f, 5f), 0.8f, ZcHazard);
            for (int s = -1; s <= 1; s += 2) MsBox(q.At(new Vector3(s * 7.6f, 0f, 0f)), q.X, q.Y, q.Z, new Vector3(1.6f, 5.6f, 5f), 0.8f, ZcIron);
            MsThingEnd();
        }

        /// A steel wall out of the cover's own parts; `age` since it landed (its panels spring up, its arms swing back). With `kit` on, tracks and the drum too.
        public void ZcWall(BarMocks.Steel w, float age, float kit = 0f, float spin = 0f, float gone = 0f, float whirl = 0f)
        {
            float wall = CoverBack(CoverPh(age, 0f, 0.18f)), arm = w.Arm * CoverBack(CoverPh(age, 0.12f, 0.32f)), led = w.Led * CoverPh(age, 0.3f, 0.42f); if (wall < 0.03f || w.Up < 0.02f) return;
            if (!MsThingBegin(910 + w.Id, ZcAt(w.At), w.Aim + ZbTurn, 1f, w.Lamp, 60f + w.Half + 30f * w.Rows, ++zcPose, 1f, Mathf.Clamp01(w.Flash) * 0.7f, w.At.z)) return;
            if (BmAb("Cover"))
            {
                const float H = 30f; float half = w.Half * Mathf.Min(1.05f, wall), tip = w.Tip * Mathf.Deg2Rad; int n = Mathf.Max(1, Mathf.RoundToInt(w.Half / 10.25f)); float pw = half / n, wide = pw / (Game.CoverHalf / 4f);
                var root = BmBone.Root.Turn(new Vector3(w.Tip > 0f ? 4f : -4f, 0f, 0f), tip); root.O += new Vector3(0f, 0f, (Mathf.Min(1f, w.Up) - 1f) * H * w.Rows);
                Rgba hot = new Rgba(1f, 0.5f, 0.16f); bmTint = Rgba.White.Mix(new Rgba(1f, 0.62f, 0.36f), 0.75f * w.Hot); bmHot = w.Lamp.Mix(hot, w.Hot);
                for (int r = 0; r < w.Rows; r++)
                {
                    float rise = w.Rows == 1 ? 1f : CoverBack(CoverPh(age, 0.1f * r, 0.1f * r + 0.16f)); if (rise < 0.05f) continue; float z0 = r * H - (1f - rise) * H * 0.9f;
                    for (int i = 0; i < n; i++)
                    {
                        int k = (i * 3 + r * 2 + w.Id) & 3; bool bent = w.Dmg > 0.34f + 0.16f * k; Vector3 at = root.At(new Vector3(0f, -half + pw * (2 * i + 1), z0));
                        AbPut(bent ? "bent" : "panel", at, root.X, root.Y * wide, root.Z); if (!bent && w.Dmg * 7f > k + 0.6f) AbPut("crack", at, root.X, root.Y * (i % 2 == 0 ? wide : -wide), root.Z);
                    }
                    for (int s = -1; s <= 1; s += 2) { var post = root; post.O = root.At(new Vector3(-1f, s * (half - 0.4f), z0)); BmHang("post", post); }
                }
                if (arm > 0.06f) for (int s = -1; s <= 1; s += 2)
                {
                    var a = root; a.O = root.At(new Vector3(-4f, s * (half - Game.CoverArmW * 0.5f), 0f)); BmHang("arm", a, 0f, 1f, arm * (Game.CoverArm - 4f) / 31f);
                    if (arm > 0.6f) { a.O = root.At(new Vector3(0f, s * half * 0.42f, 0f)); BmHang("strut", a, 0f, 1f, Mathf.Min(1.1f, arm) * (w.Rows > 1 ? 1.5f : 1f)); }
                }
                bmHot = w.Lamp.Mix(ZcIron, 1f - led); for (int r = 0; r < w.Rows; r++) for (int s = -1; s <= 1; s += 2) { if (w.Half < 50f && s > 0) break; var l = root; l.O = root.At(new Vector3(0f, w.Half < 50f ? 0f : s * half * 0.5f, r * H)); l.Y = root.Y * Mathf.Min(1f, w.Half / (w.Half < 50f ? 41f : 82f)); AbPut("led", l.O, l.X, l.Y, l.Z); }
                bmTint = Rgba.White; bmHot = default(Rgba);
                if (w.Rows > 1)  // braces across its face and a hazard cap on top
                {
                    msGloss = 0.6f; float top = H * w.Rows * Mathf.Min(1f, CoverPh(age, 0.1f, 0.36f));
                    for (int s = -1; s <= 1; s += 2) MsLimb(root.At(new Vector3(10f, s * half * 0.9f, 5f)), root.At(new Vector3(10f, -s * half * 0.9f, top - 5f)), 1.9f, 1.9f, ZcIron, 7);
                    MsBox(root.At(new Vector3(0f, 0f, top + 1.6f)), root.X, root.Y, root.Z, new Vector3(5f, half, 2.2f), 1f, ZcIron);
                    for (int i = 0; i < n; i += 2) MsBox(root.At(new Vector3(0f, -half + pw * (2 * i + 1), top + 1.9f)), root.X, root.Y, root.Z, new Vector3(5.3f, pw * 0.7f, 2.3f), 0.8f, ZcHazard);
                }
                if (kit > 0.02f) ZcFlail(root, w, half, kit, spin, gone, whirl);
            }
            MsThingEnd();
        }

        /// Two tracks under it and, out in front on two arms, a drum of chains with iron balls.
        void ZcFlail(BmBone root, BarMocks.Steel w, float half, float kit, float spin, float gone, float whirl)
        {
            msGloss = 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s * (half - 9f); Vector3 c = root.At(new Vector3(-9f, y, -1.5f));
                MsBox(c, root.X, root.Y, root.Z, new Vector3(20f * kit, 5.4f, 5f), 3f, ZcIron);
                for (int i = 0; i < 11; i++) { float u = Mathf.Repeat(i * 3.7f - gone * 0.999f, 40.7f) - 20f; if (Mathf.Abs(u) < 19f * kit) MsBox(c + root.X * -u + root.Z * 5f, root.X, root.Y, root.Z, new Vector3(0.9f, 5.9f, 1f), 0.3f, ZcSteel); }
                for (int i = -1; i <= 1; i++) MsLimb(c + root.X * (i * 12f * kit) + root.Y * (s * 4.6f), c + root.X * (i * 12f * kit) + root.Y * (s * 6.4f), 3.9f, 3.9f, ZcSteel, 10);
                Vector3 hub = root.At(new Vector3(6f + 24f * kit, s * (half + 2f), 15f)); MsLimb(root.At(new Vector3(0f, s * (half + 2f), 9f)), hub, 3f, 2.5f, ZcHazard, 8); MsBlob(hub, root.X, root.Y, root.Z, 5f, 2.4f, 5f, ZcIron);
            }
            Vector3 ax = root.At(new Vector3(6f + 24f * kit, 0f, 15f)); MsLimb(ax - root.Y * half, ax + root.Y * half, 4f, 4f, ZcIron, 10);
            const int n = 9; for (int i = 0; i < n; i++)
            {
                float y = (i - (n - 1) * 0.5f) * (half * 2f - 12f) / (n - 1); MsLimb(ax + root.Y * (y - 1.6f), ax + root.Y * (y + 1.6f), 5.2f, 5.2f, ZcHazard, 10);
                for (int q = 0; q < 2; q++)
                {
                    float g = spin * 2f + i * 2.4f + q * MathX.Pi, loose = 1f - whirl; Vector3 was = ax + root.Y * y;
                    for (int j = 1; j <= 4; j++) { float h = g - 0.16f * j * whirl, r = 4f + 4f * j * kit; Vector3 d = root.X * Mathf.Cos(h) - root.Z * Mathf.Sin(h); d = Vector3.Lerp(d, new Vector3(0f, 0f, -1f), loose).normalized; Vector3 p = ax + root.Y * (y + 0.6f * (j % 2)) + d * Mathf.Min(r, loose > 0.5f ? 13f : 99f); MsLimb(was, p, 1.15f, 1.15f, j % 2 == 0 ? ZcSteel : ZcIron, 6); was = p; }
                    MsBlob(was, root.X, root.Y, root.Z, 3.1f, 3.1f, 3.1f, ZcSteel.Mix(ZcIron, 0.55f));
                }
            }
        }

        // --- Light, dust and sparks ------------------------------------------------------------------------------------------

        void ZcPuffs(Vector3 at, float half, float a, float life, int n, int seed, float size, float push = 0f)
        {
            float u = a / life; if (u < 0f || u >= 1f) return;
            for (int i = 0; i < n; i++) { float y = half * EfNoise(seed + i * 3), o = KnUp(u), x = (EfNoise(seed + i * 5) * 22f + push) * o; EfPuff(ZcAt(at + new Vector3(x, y * (1f + 0.35f * o), 0f)), 4f + 12f * o, size * (0.5f + 0.8f * o) * (0.8f + 0.3f * EfNoise(seed + i * 7)), ZcSmoke.WithAlpha(0.34f * (1f - u))); }
        }
        void ZcSparks(Vector3 at, float dir, float wide, float a, float life, int n, int seed, float speed)
        {
            if (a < 0f || a >= life) return;
            for (int i = 0; i < n; i++)
            {
                float g = dir + wide * EfNoise(seed + i * 3), sp = speed * (0.65f + 0.45f * EfNoise(seed + i * 5)), vz = speed * (0.55f + 0.4f * EfNoise(seed + i * 7)), z = at.z + vz * a - 420f * a * a; if (z < 0.6f) continue;
                Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), p = at + d * (sp * a), q = p - d * (sp * 0.035f); V2 P = ZcAt(p), Q = ZcAt(q); float u = a / life;
                EfBar(new Vector3(P.X, P.Y, z), new Vector3(Q.X, Q.Y, Mathf.Max(0.5f, z - (vz - 840f * a) * 0.035f)), 2f * (1f - u), 0.3f, OaPale.Mix(ZbGold, Mathf.Clamp01(u * 1.6f)), ZbGold.WithAlpha(0f));
            }
        }
        /// It lands and stakes itself down.
        public void ZcLanding(Vector3 at, float half, float a, bool glow)
        {
            if (a < 0f || a > 0.7f) return; V2 c = ZcAt(at); EfBegin(c, 8f); float u = Mathf.Clamp01(a / 0.34f);
            if (glow) { EfPuff(c, 10f, 46f, CoverLed.WithAlpha(0.5f * (1f - u))); for (int s = -1; s <= 1; s += 2) if (a > 0.3f && a < 0.5f) EfPuff(ZcAt(at + new Vector3(-26f, s * (half - 5f), 0f)), 5f, 15f, ZbGold.WithAlpha(0.8f * (1f - (a - 0.3f) / 0.2f))); }
            else { if (u < 1f) EfWave(c, (half + 26f) * KnUp(u), 15f * (1f - u) + 2f, OaPale.WithAlpha(0.6f * (1f - u))); ZcPuffs(at, half, a, 0.6f, 14, 3, 15f); ZcSparks(at + new Vector3(0f, 0f, 6f), 0f, 3.1f, a, 0.4f, 12, 9, 120f); for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) ZcSparks(at + new Vector3(-28f * k, s * (half - 5f), 3f), s * 1.57f, 1.4f, a - 0.3f, 0.3f, 8, 21 + k * 5 + s, 90f); }
            EfEnd();
        }
        /// Kicked: two lit grooves in the floor, sparks off its feet, dust rolling behind, the air it pushes.
        public void ZcSkid(Func<float, Vector3> way, float half, float t, float t0, float t1, bool glow)
        {
            float cool = 1f - Mathf.Clamp01((t - t1) / 0.8f); Vector3 a = way(t0), b = way(Mathf.Min(t, t1)); float fast = 1f - Mathf.Clamp01((t - t0) / (t1 - t0)); V2 c = ZcAt(b);
            if (glow) { EfBegin(c, 6f); if (t < t1) { EfPuff(c, 10f, half * 1.1f, ZbGold.WithAlpha(0.4f * (0.35f + fast))); } for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 7; i++) EfPuff(ZcAt(Vector3.Lerp(a, b, i / 6f) + new Vector3(0f, s * (half - 4f), 0f)), 2f, 12f, ZbGold.WithAlpha(0.3f * cool * (0.3f + 0.7f * i / 6f))); EfEnd(); return; }
            EfBegin(c, 4f); EfDown();
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) for (int i = 0; i < 12; i++)
            {
                float y = s * (half - 2f - 7f * k); Vector3 p = Vector3.Lerp(a, b, i / 12f), q = Vector3.Lerp(a, b, (i + 1) / 12f); p.y += y + 0.9f * EfNoise(i + k * 9); q.y += y + 0.9f * EfNoise(i + 1 + k * 9);
                Line(ZcAt(p), ZcAt(q), k == 0 ? 5f : 3f, ZbInk.WithAlpha(0.75f * Mathf.Min(1f, cool * 2f))); Line(ZcAt(p), ZcAt(q), k == 0 ? 2f : 1.1f, new Rgba(1f, 0.55f, 0.16f).Mix(OaPale, i / 14f).WithAlpha(cool * cool * (0.25f + 0.75f * i / 12f)));
            }
            EfUp(); EfEnd();
            for (int i = 0; i < 30; i++) { float born = t0 + (t1 - t0) * i / 30f, age = t - born; if (age < 0f || age > 0.55f) continue; Vector3 p = way(born); float u = age / 0.55f, y = half * EfNoise(i * 3); EfPuff(ZcAt(p + new Vector3(-10f - 26f * KnUp(u), y, 0f)), 4f + 16f * u, 7f + 16f * u, ZcSmoke.WithAlpha(0.32f * (1f - u))); }
            EfBegin(c, 10f);
            for (int i = 0; i < 16; i++) { float born = t0 + (t1 - t0) * i / 16f; Vector3 p = way(born); for (int s = -1; s <= 1; s += 2) ZcSparks(p + new Vector3(0f, s * (half - 3f), 2f), MathX.Pi, 0.7f, t - born, 0.34f, 4, i * 11 + s, 170f); }
            if (t < t1) for (int k = 0; k < 2; k++) { float r = half * (1.0f + 0.2f * k); EfWave(ZcAt(b + new Vector3(-half * 0.55f, 0f, 0f)), r, 30f, OaPale.WithAlpha((0.5f - 0.2f * k) * fast), 20, ZbTurn - 0.95f, 1.9f, 0.5f); }
            EfEnd();
        }
        /// The crack that runs under the floor to where the next plate comes up.
        public void ZcRunner(Vector3 a, Vector3 b, float age, float life, int seed, bool glow)
        {
            if (age < 0f || age > life + 0.5f) return; float u = Mathf.Clamp01(age / life), cool = 1f - Mathf.Clamp01((age - life) / 0.5f); V2 c = ZcAt(Vector3.Lerp(a, b, u));
            EfBegin(c, 4f); if (glow) { EfPuff(c, 4f, 13f, ZbGold.WithAlpha(0.55f * cool)); EfEnd(); return; }
            EfDown(); Vector3 d = (b - a) / 6f, n = new Vector3(-d.y, d.x, 0f).normalized; Vector3 was = a;
            for (int i = 1; i <= 6; i++) { if (i / 6f > u + 0.17f) break; Vector3 q = a + d * i + n * (i < 6 ? 5f * EfNoise(seed + i) : 0f); Line(ZcAt(was), ZcAt(q), 5f, ZbInk.WithAlpha(0.85f * cool)); Line(ZcAt(was), ZcAt(q), 2.2f, ZbGold.Mix(OaPale, 0.4f).WithAlpha(cool)); was = q; }
            EfUp(); EfEnd();
        }
        /// A plate breaks out of the floor: slabs, dust, a flash along its foot, and the slot it came through.
        public void ZcBurst(Vector3 at, float half, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.9f) return; V2 c = ZcAt(at); float u = Mathf.Clamp01(a / 0.3f); oaCol = ZbGold; EfBegin(c, 6f);
            if (glow) { EfPuff(c, 8f, 32f, ZbGold.WithAlpha(0.65f * (1f - u))); EfEnd(); return; }
            EfDown(); for (int i = 0; i < 6; i++) { float g = i * MathX.Tau / 6f + 0.5f * EfNoise(seed + i); ZbCrack(c, g, half * (1f + 0.25f * EfNoise(seed + i * 3)) * KnUp(a / 0.08f), 3, 3.4f, seed + i * 7, a, 1f - Mathf.Clamp01((a - 0.5f) / 0.4f)); } EfUp();
            ZcPuffs(at, half, a, 0.55f, 6, seed, 14f, 8f); ZcSparks(at + new Vector3(3f, 0f, 4f), 0f, 1.3f, a, 0.4f, 9, seed, 150f);
            for (int i = 0; i < 6; i++) { float g = EfNoise(seed + i * 13) * 1.4f, sp = 60f + 40f * EfNoise(seed + i * 17); ZbSlab(ZcAt(at + new Vector3(4f + Mathf.Cos(g) * sp * a, half * EfNoise(seed + i * 19) + Mathf.Sin(g) * sp * a, 0f)), 170f * (0.8f + 0.3f * EfNoise(seed + i * 23)) * a - 340f * a * a, 3f + 1.4f * EfNoise(seed + i * 29), seed + i, a); }
            EfEnd();
        }
        /// The rail over the wall: a pane of light between its posts, rippling where a shot has gone through.
        public void ZcRail(Vector3 at, float half, float on, float heat, float t, List<Vector4> through, bool glow)
        {
            if (on <= 0.01f) return; Rgba col = ZbGold.Mix(new Rgba(1f, 0.5f, 0.2f), heat); V2 c = ZcAt(at); float top = 31f + 21f * on; Func<float, float, Vector3> p = (y, z) => { V2 q = ZcAt(at + new Vector3(0f, y, 0f)); return new Vector3(q.X, q.Y, z); };
            EfBegin(c, 42f);
            if (glow) { for (int i = -3; i <= 3; i++) EfPuff(ZcAt(at + new Vector3(0f, half * i / 3.4f, 0f)), 42f, 24f, col.WithAlpha((0.16f + 0.25f * heat) * on)); foreach (var b in through) { float a = t - b.x; if (a >= 0f && a < 0.16f) EfPuff(ZcAt(new Vector3(b.y, b.z, 0f)), 30f, 17f * b.w, col.WithAlpha(0.36f * (1f - a / 0.16f))); } EfEnd(); return; }
            for (int i = 0; i < 12; i++) { float y0 = Mathf.Lerp(-half, half, i / 12f) + 1.2f, y1 = Mathf.Lerp(-half, half, (i + 1) / 12f) - 1.2f, k = 0.15f + 0.1f * Mathf.Sin(t * 9f + i * 1.7f) + 0.2f * heat; foreach (var b in through) { float a = t - b.x, d = Mathf.Abs((y0 + y1) * 0.5f - b.z); if (a > 0f && a < 0.3f) k += 0.8f * Mathf.Clamp01(1f - Mathf.Abs(d - 190f * a) / 15f) * (1f - a / 0.3f); } k *= on; TmStrip(p(y0, 31f), p(y1, 31f), p(y1, top), p(y0, top), col.WithAlpha(k), col.WithAlpha(k), col.WithAlpha(k * 0.35f), col.WithAlpha(k * 0.35f)); }
            EfBar(p(-half, top), p(half, top), 2.8f, 2.8f, OaPale.WithAlpha(on), OaPale.WithAlpha(on)); EfBar(p(-half, 31.5f), p(half, 31.5f), 2f, 2f, col.WithAlpha(on), col.WithAlpha(on)); for (int s = -1; s <= 1; s += 2) EfBar(p(s * half, 24f), p(s * half, top + 2f), 3.6f, 3.6f, col.WithAlpha(on), OaPale.WithAlpha(on));
            foreach (var b in through) { float a = t - b.x; if (a < 0f || a > 0.26f) continue; float u = a / 0.26f; for (int k = 0; k < 2; k++) { float r = (7f + 20f * KnUp(u) - 6f * k) * b.w; Vector3 was = Vector3.zero; if (r > 1f) for (int i = 0; i <= 16; i++) { float g = i * MathX.Tau / 16f; V2 q = ZcAt(new Vector3(b.y + 3f + 12f * u, b.z + Mathf.Cos(g) * r, 0f)); var w = new Vector3(q.X, q.Y, Mathf.Max(1f, 27f + Mathf.Sin(g) * r)); if (i > 0) EfBar(was, w, 2.6f * (1f - u), 2.6f * (1f - u), (k == 0 ? OaPale : col).WithAlpha(1f - u), (k == 0 ? OaPale : col).WithAlpha(1f - u)); was = w; } } }
            EfEnd();
        }
        /// What comes out of the rail: x when, y z from where, w how big.
        public void ZcBolt(Vector4 b, Vector3 d, float t, bool glow)
        {
            float a = t - b.x, go = 900f * a; if (a < 0f || go > 330f) return; float k = b.w, tail = Mathf.Min(go, 62f * k), fade = 1f - Mathf.Clamp01((go - 250f) / 80f); Vector3 p0 = new Vector3(b.y, b.z, 0f); V2 h = ZcAt(p0 + d * go), e = ZcAt(p0 + d * (go - tail)); Vector3 H = new Vector3(h.X, h.Y, 27f), E = new Vector3(e.X, e.Y, 27f); Rgba hot = new Rgba(1f, 0.5f, 0.14f);
            EfBegin(h, 27f); if (glow) { EfPuff(h, 27f, 11f * k, hot.WithAlpha(0.42f * fade)); EfPuff(new V2((h.X + e.X) * 0.5f, (h.Y + e.Y) * 0.5f), 27f, 8f * k, hot.WithAlpha(0.2f * fade)); EfEnd(); return; }
            EfBar(H, E, 11f * k, 1f, hot.WithAlpha(0.75f * fade), hot.WithAlpha(0f)); EfBar(H, Vector3.Lerp(H, E, 0.75f), 6.5f * k, 0.6f, ZbGold.WithAlpha(fade), ZbGold.WithAlpha(0f)); EfBar(H, Vector3.Lerp(H, E, 0.45f), 3.4f * k, 0.4f, Rgba.White.WithAlpha(fade), OaPale.WithAlpha(0f)); EfBall(h, 27f, 5f * k, ZbGold.Mix(Rgba.White, 0.5f).WithAlpha(fade), 10);
            for (int i = 0; i < 5; i++) { float u = Mathf.Repeat(EfNoise(i * 7 + (int)(b.x * 99f)) + t * 6f, 1f); Vector3 q = Vector3.Lerp(H, E, u); float s = 5f * k * u; EfBall(new V2(q.x, q.y + s * EfNoise(i * 3)), 27f + s * EfNoise(i * 5), 1.6f * (1f - u) * k, hot.WithAlpha(fade * (1f - u)), 6); }
            EfEnd();
        }
        /// Its shadow running out over the floor as it comes down, the air it beats, and the dust rolling out from under it.
        public void ZcFall(Vector3 at, float half, float tall, float tip, float u, float a, bool glow)
        {
            if (u <= 0f) return; V2 c = ZcAt(at + new Vector3(tall * 0.5f, 0f, 0f)); EfBegin(c, 6f); if (glow) { if (a > 0f && a < 0.3f) EfPuff(c, 8f, 90f, ZbGold.WithAlpha(0.6f * (1f - a / 0.3f))); EfEnd(); return; }
            if (a < 0f) { EfDown(); float r = tall * Mathf.Sin(Mathf.Min(90f, tip) * Mathf.Deg2Rad); V2 p = ZcAt(at + new Vector3(0f, -half, 0f)), q = ZcAt(at + new Vector3(0f, half, 0f)), s = ZcAt(at + new Vector3(r, half, 0f)), w = ZcAt(at + new Vector3(r, -half, 0f)); Quad(p, q, s, w, new Rgba(0f, 0f, 0f, 0.42f)); Line(w, s, 2.4f, new Rgba(1f, 0.55f, 0.2f, 0.9f * u)); EfUp(); EfEnd(); return; }
            for (int i = 0; i < 26; i++) { float v = a / 0.9f; if (v >= 1f) break; float o = KnUp(v), e = i / 26f * 3f; Vector3 edge, d; if (e < 1f) { edge = new Vector3(tall * e, -half, 0f); d = new Vector3(0.2f, -1f, 0f); } else if (e < 2f) { edge = new Vector3(tall, half * (2f * (e - 1f) - 1f), 0f); d = new Vector3(1f, (e - 1.5f), 0f); } else { edge = new Vector3(tall * (3f - e), half, 0f); d = new Vector3(0.2f, 1f, 0f); } EfPuff(ZcAt(at + edge + d * (58f * o * (0.8f + 0.4f * EfNoise(i * 3)))), 5f + 18f * o, 11f + 17f * o, ZcSmoke.WithAlpha(0.42f * (1f - v))); }
            for (int i = 0; i < 9; i++) ZcSparks(at + new Vector3(tall * (0.2f + 0.1f * i), (i % 2 == 0 ? 1f : -1f) * half, 4f), (i % 2 == 0 ? 1f : -1f) * 1.4f, 0.9f, a, 0.5f, 5, i * 13, 190f); EfEnd();
        }
        /// The chains at work: blurred discs of light round the drum, sparks and dust off the floor, two churned tracks behind.
        public void ZcThresh(Func<float, Vector3> way, float half, float t, float t0, float t1, float rev, bool glow)
        {
            if (t < t0) return; float on = Mathf.Clamp01((t - t0) / 0.25f) * (1f - Mathf.Clamp01((t - t1) / 0.3f)), wild = Mathf.Clamp01((t - rev) / 0.12f); Vector3 w = way(t), drum = w + new Vector3(30f, 0f, 22f); V2 c = ZcAt(drum); Rgba col = OaPale.Mix(ZbGold, 0.35f + 0.5f * wild);
            EfBegin(c, 14f); if (glow) { for (int i = -2; i <= 2; i++) EfPuff(ZcAt(drum + new Vector3(4f, i * half * 0.42f, 0f)), 10f, 17f + 12f * wild, ZbGold.WithAlpha((0.18f + 0.45f * wild) * on)); EfEnd(); return; }
            EfEnd(); EfBegin(ZcAt(way(t0)), 4f); EfDown(); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 46; i++) { float x = way(t0).x - 24f + i * 6f; if (x > w.x - 22f) break; float y = s * (half - 9f); Line(ZcAt(new Vector3(x, y - 5f, 0f)), ZcAt(new Vector3(x + 2f, y + 5f, 0f)), 2.2f, ZbInk.WithAlpha(0.5f)); } EfUp(); EfEnd();
            EfBegin(c, 14f);
            for (int i = 0; i < 9; i++) { float y = (i - 4) * (half * 2f - 12f) / 8f, r = 21f + 2f * wild; for (int q = 0; q < 2; q++) { float g0 = t * (29f + 44f * wild) + i * 2.4f + q * MathX.Pi; Vector3 was = Vector3.zero; for (int j = 0; j <= 7; j++) { float g = g0 - j * 0.2f; V2 h = ZcAt(w + new Vector3(30f + Mathf.Cos(g) * r, y, 0f)); var p = new Vector3(h.X, h.Y, Mathf.Max(0.8f, 22f - Mathf.Sin(g) * r)); if (j > 0) EfBar(was, p, 3f * (1f - (j - 1) / 7f), 3f * (1f - j / 7f), col.WithAlpha(0.7f * on * (1f - (j - 1) / 7f)), col.WithAlpha(0.7f * on * (1f - j / 7f))); was = p; } } }
            for (int i = 0; i < 60; i++) { float born = t0 + i * 0.05f; if (born > t || born > t1) break; Vector3 p = way(born); float y = half * 0.95f * EfNoise(i * 3); ZcSparks(p + new Vector3(34f, y, 1.5f), 0f, 0.9f, t - born, 0.32f, born > rev ? 9 : 5, i * 7, born > rev ? 200f : 130f); float u = (t - born) / 0.5f; if (u < 1f) EfPuff(ZcAt(p + new Vector3(34f + 12f * u, half * EfNoise(i * 11), 0f)), 3f + 12f * u, 6f + 11f * u, ZcSmoke.WithAlpha(0.3f * (1f - u))); }
            EfEnd();
        }
    }
}
