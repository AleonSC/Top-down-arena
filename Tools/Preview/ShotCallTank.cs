using System; using System.Collections.Generic; using System.Linq; using Arena; using UnityEngine;
// The Calling weapons' reworks: the Tank's (ShotCallMock.cs is the stage, ShotCallMoves.cs the shared part).
namespace Arena
{
    public static partial class CallMoves
    {
        // ---- Siege Cannon B: Ten Pin, and Chain Shot ----
        static CallMock SiegeB()
        {
            const float s1 = 0.42f, v = 430f, s2 = 1.72f, wrap = 2.16f, tight = 2.42f, pull = 2.62f, clap = 3.0f; Vector3 end = V(108f, 0f);
            var m = new CallMock { Gun = "SiegeCannon", Tip = 38f, Len = 3.9f, Zoom = 2.4f, Look = t => V(140f, -8f) };
            m.Body = Body("h .22 -4 13 16,.36 -6 13 14,.42 10 9 15,.7 8 9 18,1.1 7 9 21,1.36 -2 14 24,1.6 -6 15 26,1.72 14 4 24,1.86 15 -2 24,2.1 13 -2 24,2.42 14 2 25,2.5 15 2 22,2.66 -8 14 30,2.8 -8 14 30,3.0 -2 12 24,3.3 7 9 21|b .22 10 -10,.36 12 -12,.42 0 -9,.7 0 0,1.1 0 0,1.36 62 4,1.6 74 4,1.72 0 0,1.86 -34 0,2.1 -30 0,2.42 0 4,2.5 0 -4,2.66 30 46,2.8 28 42,3.0 0 10,3.3 0 0"
                + "|n .22 22,.36 28,.42 20,.7 8,1.36 2,1.6 4,1.72 22,1.86 20,2.42 14,2.5 20,2.66 -18,2.8 -14,3.0 4,3.3 6|c .22 11,.36 14,.42 10,.7 4,1.36 4,1.6 7,1.72 9,2.1 6,2.42 9,2.5 12,2.66 6,2.8 7,3.3 3|w .22 34,.42 12,.7 24,1.36 50,1.6 62,1.72 4,1.86 -26,2.1 -22,2.42 18,2.66 44,2.8 40,3.3 24"
                + "|R .22 -13 9 0,.9 -13 9 0,1.1 -10 9 0,2.5 -10 9 0,2.62 -18 9 0,3.0 -18 9 0,3.3 -10 9 0|L .22 15 -9 0,.9 15 -9 0,1.1 10 -8 0,1.56 9 -8 5,1.68 16 -8 0,2.5 16 -8 0,2.62 14 -9 0,3.3 10 -8 0");
            m.Base = t => V(-10f * Out(t, s1, s1 + 0.3f) + 10f * S(t, 1.0f, 1.4f) - 20f * Out(t, pull - 0.06f, pull + 0.2f), 0f);
            var pins = Stand(m, 168f, 0f, 200f, -19f, 200f, 19f, 232f, -38f, 232f, 0f, 232f, 38f); m.Shoot(s1, 1.7f); m.Shoot(s2, 1.7f); Func<float, Vector3> ball = t => V(44f + v * (t - s1) - 40f * (t - s1) * (t - s1), 1.5f * Mathf.Sin(t * 9f), 12f + 16f * Mathf.Abs(Mathf.Sin((t - s1) * 9f)) * Mathf.Clamp01(1f - (t - s1) * 2.4f));
            var thrown = new[] { V(36f, 26f), V(44f, -58f), V(44f, 60f), V(40f, -30f), V(66f, -14f), V(40f, 34f) }; for (int i = 0; i < 6; i++) { float h = s1 + (pins[i].Stand.x - 56f) / v + (i == 3 || i == 5 ? 0.03f : 0f); m.Hurt(pins[i], h, thrown[i], 46f + 9f * N(i), 1.25f, i == 0 ? 0.07f : 0.015f, i == 0 ? 9f : 3f, 0.55f, 0.9f); }
            // the two balls on their chain go round whoever's left, wind them up in one heap, and come home with it
            Vector3 heap = V(258f, 2f); foreach (var f in pins) { int k = pins.IndexOf(f); Vector3 lie = f.At(1.6f), seat = heap + Dir(k * 1.05f, k == 0 ? 0f : 15f); var blows = f.Blows; var was = f.Stand; f.Walk = t => { if (t < wrap) return was; Vector3 over = lie - was; float u = In(t, wrap, tight), w = In(t, pull, clap); Vector3 p = Mix(lie, seat, u); p += (end - heap) * w; p.z = 30f * Hop(t, pull, clap); return p - over; }; m.Hits.Add(new BarMock.Hit { T = wrap + 0.03f * k, At = lie + V(0f, 0f, 24f), Size = 0.8f, Dir = Ang(heap - lie), Shake = 1.5f, Gold = true }); blows.Add(new BarMock.Blow { T = wrap + 0.03f * k, Dur = 0.1f, Hurts = true, Stun = 1f }); }
            m.Slam(pull, V(4f, 10f), 20f, 0.02f, 4f); m.Blast(clap, end, 74f, 96f, 52f, 0.13f, 14f, 104f, null, 1f);
            Func<int, float, Vector3> orb = (k, t) => { float sg = k == 0 ? 1f : -1f, u = L(t, s2, wrap); if (t < wrap) { Vector3 c = Mix(V(44f, 0f, 26f), heap + V(0f, 0f, 24f), u); return c + Dir(t * 17f + (k == 0 ? 0f : MathX.Pi), 8f + 62f * Out(t, s2, s2 + 0.25f)); } float q = L(t, wrap, tight), r = Mathf.Lerp(70f, 30f, q); Vector3 mid = heap + (end - heap) * In(t, pull, clap) + V(0f, 0f, 24f + 30f * Hop(t, pull, clap)); if (t > pull) r = Mathf.Lerp(34f, 10f, L(t, clap - 0.1f, clap)); return mid + Dir(wrap * 17f + 10f * q + (k == 0 ? 0f : MathX.Pi), r); };
            m.Fx = (x, t, glow) =>
            {
                if (On(t, s1, 1.5f)) { x.XwBall(ball(t), 13f, t * 26f, 0.5f * (1f - L(t, s1, 0.9f)), glow); if (!glow) x.XwTrail(s => { var q = ball(s); q.z = 5f; return q; }, t, s1, 1.2f, 0.5f, 10f, ArenaApp.XwSmokeC); x.XwSparks(Flat(ball(t)) + V(-8f, 0f, 3f), MathX.Pi, 0.6f, glow ? 0 : 8, 190f, MathX.Fmod(t, 0.1f), 0.12f, ArenaApp.XwAmber, (int)(t * 10f) * 7, 80f); }
                if (On(t, s2, clap))
                {
                    for (int k = 0; k < 2; k++) { int kk = k; x.XwStreak(s => orb(kk, s), t, s2, tight, 0.14f, 13f, ArenaApp.XwFire, glow); x.XwBall(orb(k, t), 10.5f, t * 24f, 0.7f, glow); }
                    if (!glow) { if (t < wrap) x.XwChain(orb(0, t), orb(1, t), 0f); else { Vector3 mid = Flat(orb(0, t) + orb(1, t)) * 0.5f; float z = Flat(orb(0, t)).magnitude > 0f ? (orb(0, t).z + orb(1, t).z) * 0.5f : 24f; for (int ring = 0; ring < 3; ring++) { float r = 31f - 4f * Hop(t, tight, pull) - 2f * ring; Vector3 was = Vector3.zero; for (int i = 0; i <= 10; i++) { Vector3 q = mid + Dir(i * MathX.Tau / 10f + ring, r) + V(0f, 0f, z - 12f + 11f * ring + 3f * Mathf.Sin(i + ring)); if (i > 0 && i / 10f <= L(t, wrap, tight) * 1.3f) x.XwChain(was, q, 0f); was = q; } } } }
                    if (t > tight - 0.12f) { Vector3 to = Flat(orb(0, t) + orb(1, t)) * 0.5f + V(-28f, 0f, (orb(0, t).z + orb(1, t).z) * 0.5f), from = ArenaApp.XwGun(t, 38f); float u = Out(t, tight - 0.12f, tight + 0.04f); if (!glow) x.XwChain(from, Mix(from, to, u), 12f * (1f - L(t, tight, pull))); }
                }
            };
            m.Floor = (x, t) => { if (t < s1) return; float a = 1f - L(t, 1.5f, 2.3f); for (float d = 50f; d < Mathf.Min(430f, ball(Mathf.Min(t, 1.5f)).x); d += 13f) { float hot = Mathf.Clamp01(1f - (t - s1 - (d - 44f) / v) * 1.6f); x.XwMark(V(d, 0f), V(d + 10f, 0f), 11f, ArenaApp.XwInk.WithAlpha(0.45f * a)); if (hot > 0f) x.XwMark(V(d, 0f), V(d + 10f, 0f), 4f, ArenaApp.XwFire.WithAlpha(0.8f * hot)); } };
            return m;
        }

        // ---- Slug Breacher A: Battering Ram, and Knock Knock ----
        static CallMock SlugA()
        {
            const float s1 = 0.34f, pile = 0.78f, pump = 1.02f, rush = 1.5f, slap = 1.78f, boom = 2.5f, shot = 3.02f; Vector3 door = V(146f, 0f, 0f);
            var m = new CallMock { Gun = "SlugBreacher", Tip = 32f, Len = 3.8f, Zoom = 2.5f, Look = t => V(118f + 20f * S(t, 1.5f, 2f), -8f) };
            m.Body = Body("h .2 4 10 23,.34 7 9 22,.6 7 9 24,.84 6 9 26,1.2 7 9 21,1.44 6 10 18,1.5 4 12 18,1.72 2 15 20,1.78 -2 16 18,1.92 -2 15 18,2.1 2 12 14,2.5 2 12 14,2.7 4 11 16,2.9 7 9 21|b .6 0 6,.84 0 14,1.2 0 0,1.44 0 -8,1.72 30 -20,1.92 40 -20,2.1 150 10,2.56 150 10,2.84 0 0|g .6 1,.84 1,.92 .55,1.02 .5,1.12 1,1.4 1,1.52 0,2.72 0,2.86 1|l 1.4 14 -6 25,1.6 2 -18 34,1.7 2 -17 36,1.78 26 -3 34,1.9 26 -3 34,2.02 10 -12 30,2.14 6 -9 47,2.5 6 -9 47,2.72 12 -8 26"
                + "|n .2 12,.84 -2,1.02 4,1.44 22,1.72 10,1.78 26,1.9 24,2.1 40,2.5 46,2.72 12,2.9 8|c .2 6,.84 3,1.44 8,1.78 7,1.92 8,2.1 17,2.5 18,2.72 8,2.95 4|w .2 28,.84 24,1.44 10,1.7 -40,1.78 44,1.92 40,2.1 0,2.5 0,2.9 24|y 1.94 0,2.1 168,2.56 172,2.74 360,3.8 360|R .3 -10 9 0,1.48 -10 9 0,1.56 2 8 7,1.64 12 8 0,1.72 -4 8 4,1.8 -12 9 0,2.0 -12 9 0,2.12 -8 9 0,2.6 -8 9 0,2.9 -10 9 0|L 1.44 10 -8 0,1.52 -8 -8 4,1.6 0 -8 7,1.7 14 -8 0,1.92 14 -8 0,2.12 8 -9 0,2.9 10 -8 0");
            m.Base = t => V(98f * S(t, 1.46f, 1.78f) - 34f * Out(t, 1.94f, 2.16f), 0f);
            var f = Stand(m, 150f, -3f, 196f, 5f, 236f, -4f); m.Shoot(s1, 1.35f); m.Shoot(shot, 1.35f); float[] met = { 0.44f, 0.5f, 0.56f }; Func<float, float> ram = t => t < 0.44f ? 40f + 1080f * (t - s1) : Mathf.Lerp(148f, 292f, Out(t, 0.44f, pile));
            // the first one it meets is carried into the next, and the next
            for (int k = 0; k < 3; k++) { int kk = k; Vector3 st = f[k].Stand; f[k].Walk = t => { if (t < met[kk]) return st; float x = Mathf.Max(st.x, ram(Mathf.Min(t, pile)) + 9f + 15f * kk); return V(x, st.y * (1f - 0.5f * L(t, met[kk], pile)), 5f * Hop(t, met[kk], pile)); }; m.Hits.Add(new BarMock.Hit { T = met[k], At = V(st.x - 6f, st.y, 24f), Size = 1.2f + 0.25f * k, Stop = 0.035f, Shake = 4f + 2f * k, Gold = true }); f[k].Blows.Add(new BarMock.Blow { T = met[k], Dur = 0.1f, Stun = 1.2f, Hurts = true }); }
            m.Blast(pile, V(286f, 0f), 54f, 34f, 46f, 0.07f, 9f, 62f);
            // Knock Knock: whoever gets the charge, and everyone behind the door that it makes
            var g = Stand(m, 158f, 2f, 204f, -34f, 210f, 32f, 250f, -6f); for (int k = 3; k < 7; k++) { Vector3 st = g[k].Stand, far = st + V(150f, 0f); int kk = k; g[k].Walk = t => Mix(far, st, S(t, 0.9f, 1.72f)); }
            m.Hurt(g[3], slap, V(4f, 0f), 6f, 1f, 0.05f, 5f, 0.2f, 0.9f, 30f); m.Hits.Add(new BarMock.Hit { T = boom, At = door, Size = 0f, Stop = 0.13f, Shake = 15f, Kind = 'n' }); m.Booms.Add(new CallMock.Boom { T = boom, At = V(158f, 0f), R = 62f, Hang = 1f, Fire = true }); Func<float, float> wall = t => 150f + 230f * Out(t, boom, boom + 0.5f);
            for (int k = 3; k < 7; k++) m.Hurt(g[k], boom + 0.02f + (g[k].Stand.x - 158f) / 900f, V(118f - 0.3f * (g[k].Stand.x - 158f), g[k].Stand.y * 0.9f), 52f, 1.4f, 0f, 2f, 0.6f, 0.9f);
            Func<float, float> slug = t => 104f + 1080f * (t - shot);
            m.Fx = (x, t, glow) =>
            {
                if (On(t, s1, pile)) { Func<float, Vector3> at = s => V(ram(s), 0f, 23f); x.XwStreak(at, t, s1, pile, 0.12f, 16f, ArenaApp.XwBlue, glow); x.XwSlug(at(t), V(1f, 0f), 1.45f, ArenaApp.XwBlue, glow); if (t > 0.44f) { if (!glow) { x.XwIn(at(t)); Vector3 c = ArenaApp.Xw(at(t)); for (int s = -1; s <= 1; s += 2) x.XwBar(at(t) + V(20f, 0f), at(t) + V(-34f, 30f * s, 4f), 5f, 0.4f, ArenaApp.XwW.WithAlpha(0.9f), ArenaApp.XwBlue.WithAlpha(0f)); x.XwOut2(); } for (int i = 0; i < 2 && !glow; i++) x.XwSparks(V(ram(t), 0f, 4f), MathX.Pi, 0.8f, 7, 200f, MathX.Fmod(t + i * 0.05f, 0.1f), 0.11f, ArenaApp.XwAmber, (int)(t * 10f) + i * 50, 60f); } }
                if (t > pump && !glow) x.XwCase(V(8f, 10f, 30f), t - pump, 5);
                // the charge: a frame that sticks to it, blinking faster, and then the door it makes
                if (On(t, slap, boom)) { float bl = Mathf.Pow(L(t, slap, boom), 2f) * 26f, on = MathX.Fmod(bl + 0.2f, 1f) < 0.5f ? 1f : 0.15f; Vector3 c = g[3].At(t) + V(-13f, 0f, 27f); if (!glow) { x.XwBox(c, V(1f, 0f), V(0f, 1f), V(2f, 10f, 13f), ArenaApp.XwSteel); x.XwBox(c + V(-1.5f, 0f), V(1f, 0f), V(0f, 1f), V(1.4f, 6.5f, 9.5f), ArenaApp.XwDark); x.XwPuff(c + V(-5f, 0f), 5f, ArenaApp.XwRed.WithAlpha(on)); } x.XwLight(c + V(-5f, 0f), 30f, ArenaApp.XwRed, 0.75f * on, glow); }
                if (t >= boom) { float u = L(t, boom, boom + 0.55f), fade = 1f - u * u, w = 46f + 54f * Out(t, boom, boom + 0.35f), h = 66f + 34f * Out(t, boom, boom + 0.35f), px = wall(t); if (fade > 0f) { x.XwDoor(V(px, 0f), w, h, fade, glow); if (!glow) for (int i = 0; i < 3; i++) x.XwDoor(V(px - 26f * (i + 1), 0f), w * (0.96f - 0.05f * i), h * (0.97f - 0.04f * i), fade * (0.35f - 0.1f * i), false); } if (!glow) for (int i = 0; i < 12; i++) { float a = t - boom, r = N(i * 5); Vector3 d = V(150f + 190f * r, 260f * (N(i) - 0.5f)), q = V(160f, 0f, 26f) + d * a + V(0f, 0f, (110f + 120f * N(i + 9)) * a - 330f * a * a); if (q.z > 1f && a < 0.8f) x.XwBox(q, Dir(a * 9f + i) + V(0f, 0f, Mathf.Sin(a * 8f + i)), V(0f, 1f, 0.3f), V(5f + 5f * r, 3f, 1.4f), ArenaApp.XwSteel); } }
                if (t >= shot && slug(t) < 470f) { Func<float, Vector3> at = s => V(slug(s), 0f, 23f); x.XwStreak(at, t, shot, 9f, 0.12f, 15f, ArenaApp.XwBlue, glow); x.XwSlug(at(t), V(1f, 0f), 1.3f, ArenaApp.XwBlue, glow); }
            };
            m.Floor = (x, t) => { if (t > 0.44f) { float a = 1f - L(t, 1.6f, 2.4f); x.XwMark(V(148f, 0f), V(ram(Mathf.Min(t, pile)), 0f), 13f, ArenaApp.XwInk.WithAlpha(0.5f * a)); x.XwMark(V(148f, 0f), V(ram(Mathf.Min(t, pile)), 0f), 4f, ArenaApp.XwBlue.WithAlpha(0.7f * (1f - L(t, pile, pile + 0.5f)))); } if (t > boom) { float u = 1f - L(t, boom + 0.1f, boom + 1f); x.XwMark(V(160f, 0f), V(wall(t), 0f), 92f, ArenaApp.XwFire.WithAlpha(0.28f * u)); x.XwMark(V(160f, 0f), V(wall(t), 0f), 40f, ArenaApp.XwAmber.WithAlpha(0.3f * u)); } };
            return m;
        }

        // ---- Slug Breacher B: Return to Sender, and Both Boots ----
        static CallMock SlugB()
        {
            const float s1 = 0.3f, bat = 1.02f, hop = 2.02f, kick = 2.36f; var way = new[] { V(40f, 8f, 23f), V(132f, -52f, 24f), V(236f, 26f, 24f), V(128f, 62f, 24f), V(30f, 6f, 25f) }; float[] when = { s1, 0.42f, 0.56f, 0.72f, bat };
            var m = new CallMock { Gun = "SlugBreacher", Tip = 32f, Len = 3.55f, Zoom = 2.5f, Look = t => V(122f, -8f) };
            m.Body = Body("h .3 7 9 22,.5 7 9 23,.66 2 12 28,.86 -7 15 34,.94 -8 15 34,1.02 15 5 26,1.12 15 -9 26,1.34 8 -12 28,1.6 7 9 21,1.86 4 10 18,2.02 6 8 30,2.3 4 7 26,2.36 0 8 24,2.55 -2 10 26,2.72 8 12 10,2.95 7 9 21|b .5 0 0,.66 40 20,.86 120 34,.94 124 34,1.02 6 0,1.12 -74 -4,1.34 -96 10,1.6 0 0,1.86 0 -6,2.02 0 24,2.3 0 6,2.36 0 4,2.72 20 -24,2.95 0 0|e .92 0,.97 1,1.14 1,1.24 0"
                + "|n .3 8,.66 2,.86 -6,.94 -8,1.02 18,1.12 20,1.34 12,1.6 6,1.86 22,2.02 -4,2.3 -40,2.36 -52,2.55 -30,2.72 30,2.95 6|c .3 4,.86 8,1.02 7,1.6 3,1.86 13,2.0 0,2.6 0,2.72 14,2.95 3|w .5 26,.86 62,.94 66,1.02 -6,1.12 -50,1.34 -44,1.6 24,2.0 8,2.6 8,2.95 24|u 1.92 0,2.1 16,2.3 24,2.36 24,2.55 14,2.7 0|y .94 0,1.14 -30,1.5 0"
                + "|R .7 -10 9 0,.86 -14 9 0,.96 -12 9 3,1.06 2 11 0,1.5 2 11 0,1.66 -10 9 0,1.9 -10 9 0,2.1 -2 7 6,2.28 4 5 18,2.36 27 6 26,2.5 24 6 22,2.7 -8 9 0|L .7 10 -8 0,1.9 10 -8 0,2.1 4 -6 8,2.28 7 -5 18,2.36 28 -5 25,2.5 25 -5 21,2.7 11 -9 0");
            m.Base = t => V(48f * S(t, 1.94f, kick) - 52f * Out(t, kick, 2.76f), 0f);
            var f = Stand(m, 140f, -58f, 246f, 30f, 122f, 72f, 176f, 4f, 228f, -14f, 286f, -4f); m.Shoot(s1, 1.3f); Func<float, Vector3> pin = t => { for (int i = 0; i < 4; i++) if (t < when[i + 1]) return Mix(way[i], way[i + 1], L(t, when[i], when[i + 1])); return V(34f + 1250f * (t - bat), 4f - 20f * (t - bat), 24f); };
            m.Hurt(f[0], when[1], V(16f, -30f), 22f, 1.2f, 0.035f, 4f); m.Hurt(f[1], when[2], V(24f, 20f), 24f, 1.4f, 0.04f, 5f); m.Hurt(f[2], when[3], V(-6f, 32f), 26f, 1.6f, 0.045f, 6f);
            m.Hits.Add(new BarMock.Hit { T = bat, At = V(34f, 5f, 26f), Size = 2f, Stop = 0.12f, Shake = 11f, Gold = true }); m.Hurt(f[3], bat + 0.115f, V(34f, 32f), 46f, 1.6f, 0.02f, 5f); m.Hurt(f[4], bat + 0.155f, V(34f, -42f), 46f, 1.6f, 0.02f, 5f); m.Blast(bat + 0.2f, V(284f, -2f), 66f, 44f, 48f, 0.07f, 11f, 80f);
            var g = Stand(m, 104f, 2f, 118f, -38f, 120f, 42f, 158f, -12f); for (int k = 6; k < 10; k++) { Vector3 st = g[k].Stand; g[k].Walk = t => Mix(st + V(0f, st.y < 0f ? -190f : 190f) + V(60f, 0f), st, S(t, 1.05f, 1.95f)); }
            for (int k = 6; k < 10; k++) m.Hurt(g[k], kick + (k == 6 ? 0f : 0.02f + 0.02f * k - 0.12f), V(150f - 8f * k, g[k].Stand.y * 1.5f), 46f, k == 6 ? 2.2f : 1.3f, k == 6 ? 0.14f : 0f, k == 6 ? 14f : 2f, 0.62f, 0.9f); m.Kicks.Add(new CallMock.Kick { T = kick + 0.001f, K = 2.6f, Col = ArenaApp.XwAmber });
            m.Slam(2.72f, V(0f, 0f), 30f, 0f, 3f, false);
            m.Fx = (x, t, glow) =>
            {
                float heat = t < bat ? 0.2f * (when.Count(w => t >= w) - 1) : 1f; Rgba hot = ArenaApp.XwBlue.Mix(ArenaApp.XwAmber, heat).Mix(ArenaApp.XwFire, t < bat ? 0f : 0.5f);
                if (On(t, s1, bat + 0.2f)) { float b = 0.1f + 0.1f * heat; x.XwStreak(pin, t, s1, bat + 0.2f, b, 13f + 12f * heat, hot, glow, 14); Vector3 d = (pin(t + 0.004f) - pin(t - 0.004f)).normalized; x.XwSlug(pin(t), d, 1.2f + 0.45f * heat, hot, glow); }
                for (int i = 1; i < 4; i++) if (t >= when[i]) x.XwRipple(way[i], when[i], 24f + 12f * i, hot, glow);
                if (t >= bat) x.XwRipple(V(34f, 5f, 26f), bat, 74f, ArenaApp.XwAmber, glow);
                if (On(t, 0.9f, 1.3f)) for (int i = 0; i < 14; i++) { float a = t - i * 0.009f, b = a - 0.009f; if (b < 0.92f || a > 1.16f) continue; float k = 1f - i / 14f; x.XwSlice(ArenaApp.XwGun(a, 6f), ArenaApp.XwGun(a, 34f), ArenaApp.XwGun(b, 6f), ArenaApp.XwGun(b, 34f), ArenaApp.XwAmber, k, glow); }
                if (t >= kick) { float u = L(t, kick, kick + 0.36f); if (u < 1f) for (int i = -3; i <= 3; i++) { float a = i * 0.13f, r = 50f + 190f * Out(t, kick, kick + 0.36f); Vector3 o = V(58f, 2f, 24f), q = o + Dir(a, r); x.XwStreak(s => o + Dir(a, 50f + 190f * Out(s, kick, kick + 0.36f)), t, kick, kick + 0.36f, 0.09f, 9f, ArenaApp.XwFire, glow); if (i % 2 == 0) x.XwSlug(q, Dir(a), 0.9f, ArenaApp.XwAmber, glow); } x.XwRipple(V(92f, 2f, 26f), kick, 92f, ArenaApp.XwW, glow); }
            };
            m.Floor = (x, t) => { if (t < kick) return; float u = 1f - L(t, kick, kick + 0.7f); for (int i = -2; i <= 2; i++) x.XwMark(V(70f, 0f), V(70f, 0f) + Dir(i * 0.16f, 170f * Out(t, kick, kick + 0.3f)), 15f, ArenaApp.XwFire.WithAlpha(0.22f * u)); }; return m;
        }

        // ---- Flak Mount A: Umbrella ----
        static CallMock FlakA()
        {
            const float up = 2.0f, open = 2.5f; var m = new CallMock { Mount = "flak", Len = 4.05f, Zoom = 2.45f, Look = t => V(112f, -12f) };
            m.Base = t => V(Path(t, 0f, 0f, 1.5f, 0f, 1.84f, -8f, 2.28f, -8f, 3.2f, 20f, 4.1f, 20f), Path(t, 0f, 38f, 0.85f, -44f, 1.84f, 22f, 2.28f, 22f, 3.15f, -40f, 4.1f, 6f));
            m.March = t => 1f - S(t, 1.74f, 1.86f) + S(t, 2.26f, 2.38f); m.Body = Body("w 1.7 24,1.92 40,2.0 2,2.2 12,2.5 24|n 1.7 6,1.92 12,2.02 -16,2.25 -8,2.5 6|c 1.7 3,1.92 11,1.97 8,2.05 15,2.3 9,2.5 3|p 1.9 0,2.03 -7,2.3 0|u 1.97 0,2.0 0,2.5 0|h 1.7 7 9 21,1.92 4 11 17,2.02 8 10 16,2.5 7 9 21|b 1.7 0 0,1.92 8 -22,2.25 8 -16,2.5 0 0|R 1.84 -14 12 0,2.28 -16 12 0|L 1.84 15 -12 0,2.28 15 -12 0");
            var f = Stand(m, 196f, -62f, 228f, -10f, 200f, 50f, 262f, -44f, 268f, 32f, 232f, 84f); Vector3 heart = V(232f, 8f, 0f); foreach (var s in new[] { new[] { 0.42f, 1f }, new[] { 0.95f, 2f }, new[] { 1.5f, 0f }, new[] { 2.62f, 2f }, new[] { 3.56f, 1f } }) Volley(m, f[(int)s[1]], s[0], ArenaApp.XwBlue); m.Aim = AimAt(m, f, 0.42f, 1f, 0.95f, 2f, 1.5f, 0f, 2.62f, 2f, 3.56f, 1f);
            // shots on their way in, each met in the air by one of its own
            var pops = new List<KeyValuePair<float, Vector3>>(); var from = new List<Vector3>(); var left = new List<float>(); for (int i = 0; i < 11; i++) { float pop = 0.22f + 0.155f * i; Vector3 a = f[i * 2 % 6].Stand + V(-10f, 0f, 24f), d = (m.Base(pop) + V(0f, 0f, 24f) - a).normalized; float far = 76f + 52f * N(i * 3); from.Add(a); left.Add(pop - far / 210f); pops.Add(new KeyValuePair<float, Vector3>(pop, a + d * far)); }
            for (int i = 0; i < 11; i++) { int near = -1; for (int k = 0; k < 6; k++) if ((Flat(pops[i].Value) - f[k].Stand).magnitude < 92f && near < 0) near = k; if (near >= 0 && i % 2 == 0) m.Hurt(f[near], pops[i].Key + 0.03f, Flat(f[near].Stand - pops[i].Value).normalized * 9f, 9f, 0.7f, 0f, 1f, 0.25f, 0.3f); }
            Func<int, Vector3> to = i => i < 0 ? V(1f, -0.2f, 0.05f) : (pops[i].Value - m.Base(pops[i].Key) - V(0f, 11f, 44f)).normalized; for (int i = 0; i < 11; i++) m.Jolt(pops[i].Key - 0.05f, 0.42f, i % 2 == 0 ? 1f : 0.6f); m.Jolt(up, 1.5f);
            m.MountWay = t => { int i = 0; while (i < 11 && t > pops[i].Key) i++; Vector3 w = i > 10 ? to(10) : Mix(to(i - 1), to(i), Out(t, i == 0 ? 0f : pops[i - 1].Key + 0.02f, pops[i].Key - 0.06f)).normalized; if (t > 1.86f) w = Mix(w, V(0.42f, 0.02f, 1f), S(t, 1.86f, up - 0.03f)).normalized; if (t > 2.35f) w = Mix(w, V(1f, 0.1f * Mathf.Sin(t * 5f), 0.1f), S(t, 2.35f, 2.7f)).normalized; return w; }; m.MountOff = t => m.MountWay(t) * (-1.8f * Mathf.Min(1f, m.Heat(t)));
            m.Heat = t => { float h = 0f; for (int i = 0; i < 11; i++) { float a = t - pops[i].Key + 0.06f; if (a > 0f && a < 0.13f) h = 1f - a / 0.13f; } float b = t - up; return b > 0f && b < 0.3f ? 1.6f * (1f - b / 0.3f) : h; };
            Vector3 top = V(196f, 4f, 150f); Func<float, Vector3> star = t => Mix(m.Base(up) + V(6f, 10f, 60f), top, Out(t, up, open)); var drops = new List<Vector3>(); for (int i = 0; i < 14; i++) drops.Add(heart + Dir(i * 2.4f, i == 0 ? 0f : 22f + 21f * Mathf.Sqrt(i)));
            for (int i = 0; i < 14; i++) m.Blast(open + 0.38f + 0.035f * i, drops[i], i == 0 ? 40f : 26f, i < 3 ? 10f : 7f, 26f, i == 0 ? 0.05f : 0f, i == 0 ? 8f : 3.5f, 36f, null, 0.7f); m.Hits.Add(new BarMock.Hit { T = up, Size = 0f, Shake = 5f, Kind = 'n', Stop = 0.03f });
            m.Fx = (x, t, glow) =>
            {
                for (int i = 0; i < 11; i++) { float pop = pops[i].Key; Vector3 at = pops[i].Value; Func<float, Vector3> fly = s => Mix(from[i], at, L(s, left[i], pop)); if (On(t, left[i], pop)) x.XwShot(fly(t), (at - from[i]).normalized, ArenaApp.XwRed, glow); if (t >= pop - 0.05f) { Vector3 tip = ArenaApp.XwMount(pop - 0.04f, 17f); if (t < pop) x.XwBeam(Mix(tip, at, L(t, pop - 0.05f, pop) * 0.6f), Mix(tip, at, L(t, pop - 0.05f, pop)), 2.6f, ArenaApp.XwAmber, 1f, glow); if (t < pop + 0.1f) x.XwLight(tip, 26f, ArenaApp.XwAmber, 0.8f * (1f - L(t, pop - 0.05f, pop + 0.06f)), glow); x.XwFlakPop(at, 25f, pop, i, glow); } if (!glow && t > pop) { x.XwBrass(ArenaApp.XwMount(pop, 0f), t - pop, i); x.XwBrass(ArenaApp.XwMount(pop, 0f), t - pop - 0.03f, i + 40); } }
                if (t >= up) x.XwBlow(ArenaApp.XwMount(up, 17f), V(0.42f, 0f, 1f), 1.6f, ArenaApp.XwAmber, t - up, 5, glow); if (On(t, up, open)) { if (!glow) x.XwTrail(star, t, up, open, 0.5f, 9f, ArenaApp.XwSmokeC); x.XwStreak(star, t, up, open, 0.12f, 12f, ArenaApp.XwAmber, glow); x.XwLight(star(t), 30f, ArenaApp.XwAmber, 0.9f, glow); }
                if (t >= open) { x.XwFlakPop(top, 46f, open, 77, glow); float u = L(t, open, open + 0.3f); for (int i = 0; i < 14; i++) { float land = open + 0.38f + 0.035f * i; Vector3 b = drops[i], a = top; Func<float, Vector3> fall = s => { float q = L(s, open, land); return Mix(a, b, 1f - (1f - q) * (1f - q)) * 1f + V(0f, 0f, 0f) + V(0f, 0f, (a.z * (1f - q * q) + 34f * 4f * q * (1f - q) * 0.5f) - Mix(a, b, 1f - (1f - q) * (1f - q)).z); }; if (t < land) { x.XwStreak(fall, t, open, land, 0.15f, 8f, ArenaApp.XwFire, glow, 8); if (!glow) x.XwTrail(fall, t, open, land, 0.22f, 5f, ArenaApp.XwSmokeC, 0.22f); x.XwLight(fall(t), 12f, ArenaApp.XwAmber, 0.8f, glow); } } }
            };
            m.Floor = (x, t) => { if (t < open) return; for (int i = 0; i < 14; i++) { float land = open + 0.38f + 0.035f * i, u = L(t, open, open + 0.1f); if (t < land) { x.XwRing(drops[i], 26f - 14f * L(t, open, land), 1.5f, ArenaApp.XwAmber.WithAlpha(0.6f * u)); } } }; return m;
        }

        // ---- Flak Mount B: Return to Sender's shoulder gun: Catcher's Mitt ----
        static CallMock FlakB()
        {
            const float let = 2.3f; const int n = 14; var m = new CallMock { Mount = "mitt", Len = 3.85f, Zoom = 2.45f, Look = t => V(108f, -12f) }; m.March = t => 1f - S(t, 1.8f, 1.92f) + S(t, 2.78f, 2.9f);
            m.Base = t => V(Path(t, 0f, 8f, 0.4f, 8f, 1.84f, -20f, 2.18f, -24f, 2.36f, 12f, 2.85f, 14f, 3.9f, 26f), Path(t, 0f, 30f, 0.8f, -34f, 1.84f, 8f, 2.85f, 6f, 3.9f, -26f));
            // a pitcher's wind-up: turned right round on the back foot, the front knee up, then the long step into the throw and right over it
            m.Body = Body("w 1.8 24,2.12 74,2.2 78,2.33 -34,2.5 -42,2.9 24|n 1.8 6,2.1 -12,2.2 -16,2.34 32,2.5 38,2.72 20,2.9 6|c 1.8 3,2.0 7,2.14 1,2.24 5,2.34 12,2.55 10,2.9 3|s 1.9 0,2.16 9,2.34 -12,2.6 -8,2.9 0|h 1.8 7 9 21,2.12 -2 14 25,2.2 -4 15 26,2.34 12 7 17,2.6 10 9 15,2.9 7 9 21|b 1.8 0 0,2.15 34 22,2.34 -12 -18,2.6 -10 -20,2.9 0 0|g 1.84 1,1.94 0,2.74 0,2.9 1|l 1.84 13 -10 25,2.04 12 -12 40,2.18 20 -7 46,2.32 4 -18 24,2.5 -10 -15 20,2.72 4 -14 24,2.9 13 -10 25"
                + "|R 1.84 -10 9 0,2.24 -10 9 0,2.36 -16 9 0,2.5 -18 9 11,2.62 -12 10 9,2.78 -4 9 0|L 1.84 9 -8 0,2.02 8 -6 12,2.14 12 -3 23,2.22 15 -5 18,2.33 24 -8 0,2.7 22 -8 0,2.86 10 -8 0");
            var f = Stand(m, 196f, -60f, 226f, -8f, 200f, 52f, 264f, -42f, 266f, 30f, 236f, 84f); Func<float, float> caught0 = t => 0.4f + 0.105f * Mathf.Max(0f, Mathf.Floor((t - 0.4f) / 0.105f)); Func<float, Vector3> hub = t => ArenaApp.XwMount(t, 0f) + V(-4f, 0f, 22f) + (m.Base(t - 0.14f) - m.Base(t)) * 0.9f * (1f - S(t, 1.84f, 2.1f));
            foreach (var s in new[] { new[] { 0.5f, 1f }, new[] { 0.98f, 0f }, new[] { 1.5f, 2f }, new[] { 3.2f, 1f }, new[] { 3.62f, 4f } }) Volley(m, f[(int)s[1]], s[0], ArenaApp.XwBlue); m.Aim = t => 0f; var aim0 = AimAt(m, f, 0.5f, 1f, 0.98f, 0f, 1.5f, 2f, 3.2f, 1f, 3.62f, 4f); m.Aim = t => aim0(t) * (1f - S(t, 1.7f, 1.9f) + S(t, 2.8f, 3f));
            m.MountOff = t => t < 1.84f ? V(-1.5f, 0f, 0f) * (1f - L(t, caught0(t), caught0(t) + 0.1f)) : Mix(Mix(V(0f, 0f), V(-15f, 5f, 3f), S(t, 1.84f, 2.16f)), V(15f, -3f, 1f), S(t, 2.2f, let + 0.02f)) * (1f - S(t, 2.5f, 2.9f)) + V(0f, 0f, 20f * Hop(t, 2.19f, let + 0.03f));
            var start = new List<Vector3>(); var go = new List<float>(); var caught = new List<float>(); for (int i = 0; i < n; i++) { float c = 0.4f + 0.105f * i; start.Add(f[i * 2 % 6].Stand + V(-10f, 0f, 24f)); caught.Add(c); go.Add(c - 0.85f); }
            Func<int, float, Vector3> ring = (i, t) => { float wound = S(t, let - 0.35f, let), a = i * MathX.Tau / n + 5f * t + 5f * (t - 0.4f) * (t - 0.4f) * 0.55f, r = Mathf.Lerp(27f, 17f, wound); return hub(t) + V(Mathf.Cos(a) * r * 0.42f, Mathf.Sin(a) * r, Mathf.Sin(a + 0.6f) * 9f + 6f * Mathf.Cos(a)); };
            Func<int, float, Vector3> at = (i, t) => { float c = caught[i]; if (t >= c) return ring(i, t); float bend = c - 0.32f; Vector3 a = start[i], aim = m.Base(bend) + V(6f, 0f, 24f); Vector3 b = a + (aim - a) * (0.62f); if (t < bend) return Mix(a, b, L(t, go[i], bend)); float u = L(t, bend, c); Vector3 v = (b - a) / (bend - go[i]) * 0.2f; return Mix(Mix(b, b + v, u), Mix(b + v, ring(i, c), u), u * u) + V(0f, 0f, 12f * Hop(t, bend, c)); };
            for (int i = 0; i < n; i++) { int k = i % 6; float hit = let + 0.16f + 0.035f * i + 0.0004f * f[k].Stand.x; Vector3 push = Flat(f[k].Stand).normalized; m.Hurt(f[k], hit, push * (i < 6 ? 30f : 15f), i < 6 ? 34f : 20f, i < 6 ? 1.3f : 1f, 0f, 2.6f, 0.4f, 0.8f); }
            for (int i = 0; i < n; i++) m.Jolt(caught[i], 0.3f + 0.035f * i, i % 2 == 0 ? 1f : 0.7f); m.Hits.Add(new BarMock.Hit { T = let, Size = 0f, Stop = 0.09f, Shake = 10f, Kind = 'n' }); m.MountWay = t => V(1f, 0f, 0.15f) + V(0f, 0f, 0.5f) * (1f - S(t, let - 0.3f, let)); m.Spin = t => t * 6f + t * t * 3f; m.Heat = t => t < let ? L(t, 0.4f, let) : 1f - L(t, let, let + 0.5f);
            m.Fx = (x, t, glow) =>
            {
                int have = caught.Count(c => t >= c); Vector3 h = hub(t); float full = have / (float)n; for (int i = 0; i < n; i++) { if (t < go[i] || t < 0f) continue; if (t < let) { bool mine = t >= caught[i]; Rgba col = ArenaApp.XwRed.Mix(ArenaApp.XwBlue, S(t, caught[i] - 0.12f, caught[i] + 0.1f)); int ii = i; if (t > caught[i] - 0.34f) x.XwStreak(s => at(ii, s), t, go[i], let, mine ? 0.1f : 0.14f, 7f, col, glow, 7); x.XwShot(at(i, t), V(-1f, 0f), col, glow); if (On(t, caught[i], caught[i] + 0.25f)) x.XwRipple(at(i, caught[i]), caught[i], 18f, ArenaApp.XwBlue, glow); } }
                if (t < let && have > 0) { x.XwLight(h, 30f + 26f * full, ArenaApp.XwBlue, 0.25f + 0.45f * full, glow); if (t > let - 0.4f) for (int i = 0; i < 4; i++) x.XwZap(h, ring(i * 3, t), 1.4f, ArenaApp.XwBlue, S(t, let - 0.4f, let), i, glow, 4f); }
                if (t >= let) { x.XwBlow(ArenaApp.XwMount(let, 12f), V(1f, 0f, 0.1f), 3f, ArenaApp.XwBlue, t - let, 31, glow); x.XwRipple(h, let, 70f, ArenaApp.XwBlue, glow); for (int i = 0; i < n; i++) { int k = i % 6; float t0 = let + 0.02f + 0.02f * i, t1 = let + 0.16f + 0.035f * i + 0.0004f * f[k].Stand.x; Vector3 a = hub(let) + V(14f, 0f), b = f[k].At(t1 - 0.01f) + V(0f, 0f, 24f); float side = (i % 2 == 0 ? 1f : -1f) * (16f + 26f * N(i)); Func<float, Vector3> fly = s => { float u = L(s, t0, t1); return Mix(a, b, u) + V(0f, side * 4f * u * (1f - u) * 0.9f, 10f * 4f * u * (1f - u)); }; if (On(t, t0, t1 + 0.1f)) { x.XwStreak(fly, t, t0, t1, 0.12f, 11f, ArenaApp.XwBlue, glow, 10); if (t < t1) x.XwShot(fly(t), (b - a).normalized, ArenaApp.XwBlue, glow, 1.3f); } } }
            };
            m.Floor = (x, t) => { if (t < let) { float full = L(t, 0.4f, let); x.XwGlowFloor(m.Base(t), 30f + 46f * full, ArenaApp.XwBlue.WithAlpha(0.3f * full)); } }; return m;
        }
    }
    public partial class ArenaApp
    {
        public void XwOut2() => EfEnd();
        /// A chain of iron links from a to b, `sag` px down in its middle.
        public void XwChain(Vector3 a, Vector3 b, float sag) { float len = (b - a).magnitude; int n = Mathf.Max(1, (int)(len / 7f)); for (int i = 0; i < n; i++) { float u = (i + 0.08f) / n, v = (i + 0.92f) / n; Vector3 p = Vector3.Lerp(a, b, u), q = Vector3.Lerp(a, b, v); p.z -= sag * 4f * u * (1f - u); q.z -= sag * 4f * v * (1f - v); p.z = Mathf.Max(2f, p.z); q.z = Mathf.Max(2f, q.z); float w = i % 2 == 0 ? 5f : 3f; XwBar(p, q, w, w, i % 2 == 0 ? XwSteelHi : XwSteel, i % 2 == 0 ? XwSteelHi : XwSteel); } }
        /// An empty case out of a gun's side.
        public void XwCase(Vector3 o, float a, int seed, float k = 1f) { if (a < 0f || a > 1.1f) return; Vector3 w = Xw(o); FkCase(w, new V2(1f, 0f), a + (1f - k) * 0.1f, seed); }
        /// An enemy's shot (or one of yours): a ball with a tail.
        public void XwShot(Vector3 p, Vector3 d, Rgba col, bool glow, float k = 1f) { if (glow) { XwLight(p, 13f * k, col, 0.55f, true); return; } XwBar(p, p - d * (15f * k), 4.4f * k, 0.4f, col.WithAlpha(0.8f), col.WithAlpha(0f)); XwIn(p); Vector3 w = Xw(p); EfBall(new V2(w.x, w.y), w.z, 5.2f * k, col, 10); EfBall(new V2(w.x, w.y), w.z + 0.8f, 2.6f * k, XwW.Mix(col, 0.25f), 8); EfEnd(); }
        /// A ring of air in the plane that faces the camera, from t0: a blow you can see.
        public void XwRipple(Vector3 at, float t0, float r, Rgba col, bool glow) { float a = XwReal - XwNow.Real(t0), u = a / 0.3f; if (XwT < t0 || u < 0f || u >= 1f) return; if (glow) { XwLight(at, r * 0.8f, col, 0.6f * (1f - u), true); return; } float q = r * KnUp(u); Vector3 c = Xw(at), was = c + RoFace(0f) * q; for (int i = 1; i <= 26; i++) { Vector3 n = c + RoFace(i * MathX.Tau / 26f) * q; if (n.z > 0.5f && was.z > 0.5f) { EfStick(was, n, 6f * (1f - u), 6f * (1f - u), col.WithAlpha(0.8f * (1f - u)), col.WithAlpha(0.8f * (1f - u))); EfStick(was, n, 2.4f * (1f - u), 2.4f * (1f - u), XwW.WithAlpha(1f - u), XwW.WithAlpha(1f - u)); } was = n; } }
        /// A doorway of fire standing across its way.
        public void XwDoor(Vector3 foot, float w, float h, float al, bool glow)
        {
            Vector3 l = foot + new Vector3(0f, -w * 0.5f, 1f), r = foot + new Vector3(0f, w * 0.5f, 1f), lu = l + new Vector3(0f, 0f, h), ru = r + new Vector3(0f, 0f, h); if (glow) { RailGlow(Xw(l), Xw(lu), 22f, XwFire.WithAlpha(0.5f * al)); RailGlow(Xw(r), Xw(ru), 22f, XwFire.WithAlpha(0.5f * al)); RailGlow(Xw(lu), Xw(ru), 22f, XwFire.WithAlpha(0.5f * al)); return; }
            Vector3 a = Xw(l), b = Xw(r); EfSheet(new V2(a.x, a.y), new V2(b.x, b.y), 1f, h, XwAmber.WithAlpha(0.42f * al), XwFire.WithAlpha(0.16f * al)); foreach (var e in new[] { new[] { l, lu }, new[] { r, ru }, new[] { lu, ru } }) { XwBar(e[0], e[1], 9f, 9f, XwFire.WithAlpha(0.85f * al), XwFire.WithAlpha(0.85f * al)); XwBar(e[0], e[1], 4f, 4f, XwW.WithAlpha(al), XwW.WithAlpha(al)); }
        }
        /// Flak: a small burst in the air, its smoke left hanging.
        public void XwFlakPop(Vector3 at, float r, float t0, int seed, bool glow)
        {
            float a = XwReal - XwNow.Real(t0); if (XwT < t0 || a > 1.1f) return; float u = Mathf.Clamp01(a / 0.26f); if (glow) { if (u < 1f) XwLight(at, r * 1.5f, XwFire, 0.8f * (1f - u), true); return; }
            Vector3 w = Xw(at); float gone = Mathf.Clamp01(1f - a / 1f); for (int i = 0; i < 6; i++) { float g = i * 2.4f + seed, o = r * 0.42f * (0.4f + 0.6f * KnUp(a / 0.2f)) * (i == 0 ? 0f : 1f); EfBillow(new Vector3(w.x + Mathf.Cos(g) * o, w.y + Mathf.Sin(g) * o * 0.6f, Mathf.Max(3f, w.z + Mathf.Sin(g) * o * 0.8f + 8f * a)), r * 0.36f * (0.7f + 0.3f * KnUp(a / 0.2f)) * (1f + 0.3f * a), Mathf.Clamp01(1f - a / 0.24f), 0.75f * gone, KtClock, seed + i * 1.7f); }
            XwIn(at); if (a < 0.07f) EfPuff(new V2(w.x, w.y), w.z, r * 0.8f * (1f - a / 0.09f), XwW); for (int i = 0; i < 12 && u < 1f; i++) { float g = i * 2.39996f + seed; Vector3 d = RoFace(g), p = w + d * (r * (0.3f + 1.1f * KnUp(u))), q = w + d * (r * (0.3f + 1.1f * KnUp(u)) - r * 0.5f * (1f - u)); if (p.z > 1f) EfBar(p, q, 2.6f * (1f - u) + 0.3f, 0.3f, XwW.WithAlpha(1f - u), XwFire.WithAlpha(0f)); } EfEnd();
        }
    }
}
