using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the Blood Lash does in the 3D view (Docs/BloodLashRework.md; its rules: Core/BloodLash.cs), both passes (BlDraw, from KtTrails; BlFloor: on the floor):
    ///   - a move's own marks (BlEvents, LashMoves.cs): the tip's cracks, cuts left in the air, thorns, a wave of blood, dust, the floor split, a pool.
    ///   - FxKind.LashHit: blood off an enemy struck; the last of Thousand Lashes drives thorns up round it.
    ///   - FxKind.LashRip: a chain torn out of an enemy, its blood on the way to whose it was.
    /// Nothing with Visual effects off. The whip itself and the sheet it leaves: LashMoves.cs. The chains: BloodLashLook.cs.
    public partial class ArenaApp
    {
        static readonly Rgba BlWet = new Rgba(0.82f, 0.05f, 0.11f), BlDeep = new Rgba(0.36f, 0.012f, 0.05f), BlPink = new Rgba(1f, 0.5f, 0.5f), BlWhite = new Rgba(1f, 0.84f, 0.8f), BlGlow = new Rgba(1f, 0.1f, 0.14f),
            BlMist = new Rgba(0.5f, 0.05f, 0.09f), BlStone = new Rgba(0.42f, 0.3f, 0.32f), BlCrust = new Rgba(0.1f, 0.005f, 0.02f);

        enum BlMarkKind { Crack, Cut, Thorns, Ring, Dust, Rift, Pool }

        sealed class BlMark
        {
            public BlMarkKind Kind;
            public Vector3 A, B, Bow;      // px, z up
            public Vector3[] Points;       // Thorns: where each stands
            public V2 Way;                 // ... which way they lean
            public float Size, Each, Stay, Born, Life;
            public int Seed;
        }
        readonly List<BlMark> blMarks = new List<BlMark>();
        int blSeed;

        BlMark BlMarkAt(BlMarkKind kind, Vector3 at, float size, float life)
        {
            var m = new BlMark { Kind = kind, A = at, Size = size, Life = life, Born = KtClock, Seed = (blSeed += 131) };
            if (fxOn && blMarks.Count < 120)
                blMarks.Add(m);
            return m;
        }

        void BlCrackAt(Vector3 at, float size) => BlMarkAt(BlMarkKind.Crack, at, size, 0.36f);

        void BlThornsAt(Vector3[] at, float high, float stay, float each, V2 way)
        {
            var m = BlMarkAt(BlMarkKind.Thorns, at[0], high, stay + 0.25f + each * at.Length);
            m.Points = at; m.Stay = stay; m.Each = each; m.Way = way;
        }

        /// One of two cuts across each other, high on one side to low on the other.
        void BlCross(Func<float, float, float, Vector3> at, float side, float size)
        {
            var m = BlMarkAt(BlMarkKind.Cut, at(108f, -side * 62f * size, 72f), 15f * size, 0.34f);
            m.B = at(154f, side * 62f * size, 6f);
            m.Bow = at(40f * size, 0f, 0f) - at(0f, 0f, 0f);
        }

        static readonly float[] BlSlitWays = { 0.5f, -0.6f, 0.1f, 1f, -1.1f, 0.7f, -0.2f, 1.3f, -0.8f, 0.3f };

        /// Thousand Lashes: a short one of its own for each.
        void BlSlit(Func<float, float, float, Vector3> at, int i)
        {
            float g = BlSlitWays[i % BlSlitWays.Length], x = 128f + 14f * (i % 3 - 1), y = 20f * EfNoise(i * 11), s = i % 2 == 1 ? -62f : 62f;
            var m = BlMarkAt(BlMarkKind.Cut, at(x, y - Mathf.Cos(g) * s, 28f - Mathf.Sin(g) * 0.6f * s), 9f, 0.24f);
            m.B = at(x, y + Mathf.Cos(g) * s, 28f + Mathf.Sin(g) * 0.6f * s);
            m.Bow = at(26f, 0f, 0f) - at(0f, 0f, 0f);
        }

        /// KtTrails: all of it.
        void BlDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var p in game.Players.Values)
                if (p.Weapon != null && p.Weapon.Id == WeaponId.BloodLash && HmOn(p) && !FormHides(p))
                    BlSheet(HmBodyOf(p).Whip, glow);
            float now = KtClock;
            for (int i = blMarks.Count - 1; i >= 0; i--)
            {
                var m = blMarks[i];
                float a = now - m.Born;
                if (a < 0f || a > m.Life)
                {
                    blMarks.RemoveAt(i);
                    continue;
                }
                switch (m.Kind)
                {
                    case BlMarkKind.Crack: BlCrack(m.A, m.Size, a, m.Seed, glow); break;
                    case BlMarkKind.Cut: BlCut(m, a, glow); break;
                    case BlMarkKind.Thorns: BlThorns(m.Points, null, m.Way, m.Size, m.Stay, m.Each, a, m.Seed, glow); break;
                    case BlMarkKind.Ring: BlRing(m.A, m.Size, a, m.Seed, glow); break;
                    case BlMarkKind.Dust: if (!glow) BlDust(m.A, a, m.Seed); break;
                }
            }
            foreach (var fx in FxOf(FxKind.LashHit))
                if (fx.Kind == FxKind.LashHit && fx.T < fx.Dur)
                    BlStruck(fx, glow);
            foreach (var fx in FxOf(FxKind.LashRip))
                if (fx.Kind == FxKind.LashRip && fx.T < fx.Dur)
                    BlRipped(fx, glow);
        }

        /// The floor pass, under everyone (DrawArenaContents).
        void BlFloor()
        {
            if (!Pv3D || !fxOn)
                return;
            float now = KtClock;
            foreach (var m in blMarks)
            {
                float a = now - m.Born;
                if (a < 0f || a > m.Life)
                    continue;
                if (m.Kind == BlMarkKind.Pool)
                    BlPool(new V2(m.A.x, m.A.y), m.Size, a, m.Life - 0.4f, m.Seed);
                else if (m.Kind == BlMarkKind.Rift)
                    BlRift(new V2(m.A.x, m.A.y), new V2(m.B.x, m.B.y), a, m.Seed);
            }
        }

        // --- On an enemy ---

        /// FxKind.LashHit: Pos2 = (whose, the move + LashHitMore but for the first), Radius = which way.
        void BlStruck(Effect fx, bool glow)
        {
            int code = Mathf.RoundToInt(fx.Pos2.Y), move = code % Game.LashHitMore, seed = (int)(fx.Pos.X * 3f + fx.Pos.Y * 7f) + code;
            float size = move == (int)LashMove.ThousandLashes ? 0.8f : move == (int)LashMove.Viper ? 0.9f : move == (int)LashMove.SpineSplitter ? 1.2f : move == Game.LashHitFinale ? 1.4f : 1f;
            BlHit(new Vector3(fx.Pos.X, fx.Pos.Y, 26f), fx.Radius, size, fx.T, seed, glow);
            if (move == Game.LashHitFinale)
                BlThorns(BlAround(fx.Pos, 13f, 5), fx.Pos, V2.Zero, 42f, 0.3f, 0.012f, fx.T - 0.03f, seed, glow);
        }

        /// FxKind.LashRip: Pos2 = (whose, how many links), Radius = the enemy.
        void BlRipped(Effect fx, bool glow)
        {
            V2 at = game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Radius), out var e) ? e.Disp : fx.Pos;
            float links = Mathf.Max(1f, fx.Pos2.Y), size = 0.7f + 0.14f * links;
            int seed = Mathf.RoundToInt(fx.Radius) * 31;
            if (!glow)
                BlSpill(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), size, fx.T, seed);
            BlThorns(BlAround(fx.Pos, 12f, 5), fx.Pos, V2.Zero, 30f + 5f * links, 0.24f, 0.01f, fx.T, seed, glow);
            if (!game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                return;
            Vector3 hand = HmOn(p) && p.Weapon.Id == WeaponId.BloodLash ? HmBodyOf(p).Whip.Now.At : new Vector3(p.Disp.X, p.Disp.Y, 30f);
            BlSiphon(new Vector3(at.X, at.Y, 24f), hand, fx.T, seed, Mathf.RoundToInt(5f + 2f * links), glow);
        }

        readonly Vector3[] blRound = new Vector3[5];
        Vector3[] BlAround(V2 c, float r, int n)
        {
            for (int i = 0; i < n; i++)
                blRound[i] = new Vector3(c.X + Mathf.Cos(i * 1.257f) * r, c.Y + Mathf.Sin(i * 1.257f) * r, 0f);
            return blRound;
        }

        // --- The blood ---

        static V2 BlFlat(Vector3 w) => new V2(w.x, w.y);

        /// A drop flung from `at`, `s` s later (a streak behind it); nothing once it has landed.
        void BlDrop(Vector3 at, Vector3 go, float s, float size, float fade)
        {
            Vector3 p = at + go * s + new Vector3(0f, 0f, -330f * s * s), v = go + new Vector3(0f, 0f, -660f * s);
            if (p.z < 1f || fade <= 0f)
                return;
            Vector3 q = p - v.normalized * Mathf.Min(0.03f * v.magnitude, 15f);
            q.z = Mathf.Max(0.8f, q.z);
            EfBar(p, q, size * fade, size * 0.25f * fade, BlWet, BlDeep);
        }

        static Vector3 BlFling(float way, float speed, float up) => new Vector3(Mathf.Cos(way) * speed, Mathf.Sin(way) * speed, up);

        /// The lash landing on one: a slash of light across it and blood the way it went.
        void BlHit(Vector3 w, float dir, float size, float a, int s, bool glow)
        {
            if (a > 0.5f)
                return;
            V2 c = BlFlat(w);
            float u = Mathf.Clamp01(a / 0.2f), fade = 1f - u;
            EfBegin(c, w.z);
            if (glow)
            {
                if (u < 1f)
                    EfPuff(c, w.z, (16f + 18f * u) * size, BlGlow.WithAlpha(0.6f * fade * fade));
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfPuff(c, w.z, (11f - 7f * u) * size, BlWhite.WithAlpha(0.95f * fade));
                Vector3 slash = new Vector3(-Mathf.Sin(dir), Mathf.Cos(dir), EfNoise(s) * 0.9f).normalized * ((18f + 26f * KnUp(u)) * size);
                EfBar(w, w + slash, 5f * fade * size, 0.3f, BlWhite.WithAlpha(fade), BlPink.WithAlpha(0f));
                EfBar(w, w - slash, 5f * fade * size, 0.3f, BlWhite.WithAlpha(fade), BlPink.WithAlpha(0f));
            }
            for (int i = 0; i < 15; i++)
                BlDrop(w, BlFling(dir + 0.95f * EfNoise(s + i * 7), (70f + 130f * Mathf.Abs(EfNoise(s + i * 3))) * size, 70f + 90f * EfNoise(s + i * 5)), a, (2.3f + 1.6f * EfNoise(s + i * 11)) * size, 1f - a / 0.5f);
            float v = a / 0.45f;
            for (int i = 0; i < 4 && v < 1f; i++)
                EfPuff(c + V2.FromAngle(dir + 0.7f * EfNoise(s + i * 13)) * ((8f + 26f * KnUp(v)) * size), w.z + 5f * EfNoise(s + i), (5f + 9f * v) * size, BlMist.WithAlpha(0.34f * (1f - v)));
            EfEnd();
        }

        /// The tip going faster than sound: a flash, a star, a ring thrown off it on edge, blood off its end.
        void BlCrack(Vector3 w, float size, float a, int s, bool glow)
        {
            V2 c = BlFlat(w);
            float u = Mathf.Clamp01(a / 0.24f), fade = 1f - u;
            EfBegin(c, w.z);
            if (glow)
            {
                EfPuff(c, w.z, (20f + 30f * u) * size, BlGlow.Mix(BlWhite, 0.4f).WithAlpha(0.75f * fade * fade));
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfPuff(c, w.z, 12f * size * fade, Rgba.White.WithAlpha(fade));
                for (int i = 0; i < 9; i++)
                {
                    float g = i * MathX.Tau / 9f + s, l0 = (4f + 20f * KnUp(u)) * size, l1 = l0 + (14f + 9f * EfNoise(s + i * 3)) * size * fade;
                    Vector3 d = new Vector3(Mathf.Cos(g) * 0.35f, Mathf.Cos(g), Mathf.Sin(g)).normalized;
                    EfBar(w + d * l0, w + d * l1, 3.2f * fade * size, 0.3f, Rgba.White.WithAlpha(fade), BlPink.WithAlpha(0f));
                }
                Vector3 was = Vector3.zero;
                float r = (6f + 40f * KnUp(u)) * size;
                for (int i = 0; i <= 26; i++)
                {
                    float g = i * MathX.Tau / 26f;
                    Vector3 q = w + new Vector3(Mathf.Cos(g) * r * 0.3f, Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.8f);
                    q.z = Mathf.Max(1f, q.z);
                    if (i > 0)
                        EfBar(was, q, 3.4f * fade * size, 3.4f * fade * size, BlPink.WithAlpha(0.85f * fade), BlPink.WithAlpha(0.85f * fade));
                    was = q;
                }
            }
            for (int i = 0; i < 10; i++)
                BlDrop(w, BlFling(1.2f * EfNoise(s + i * 7) + s, 90f + 120f * Mathf.Abs(EfNoise(s + i * 3)), 60f + 70f * EfNoise(s + i * 5)) * size, a, 2.5f * size, 1f - a / 0.36f);
            EfEnd();
        }

        /// A gout of it, every way.
        void BlSpill(Vector3 w, float size, float a, int s)
        {
            if (a > 0.7f)
                return;
            V2 c = BlFlat(w);
            EfBegin(c, w.z);
            for (int i = 0; i < 20; i++)
                BlDrop(w, BlFling(i * 2.4f, (60f + 110f * Mathf.Abs(EfNoise(s + i * 3))) * size, (110f + 70f * EfNoise(s + i * 5)) * Mathf.Sqrt(size)), a, (3f + 1.8f * EfNoise(s + i * 11)) * Mathf.Sqrt(size), 1f - a / 0.75f);
            float v = a / 0.55f;
            for (int i = 0; i < 5 && v < 1f; i++)
                EfPuff(c + V2.FromAngle(i * 1.26f + s) * (22f * size * KnUp(v)), w.z + 10f * v, (7f + 12f * v) * size, BlMist.WithAlpha(0.3f * (1f - v)));
            EfEnd();
        }

        /// A wave of blood running out over the floor, its crest breaking into drops.
        void BlRing(Vector3 w, float r, float a, int s, bool glow)
        {
            V2 c = BlFlat(w);
            float life = 0.34f + 0.0011f * r, u = Mathf.Clamp01(a / life), fade = 1f - u, rr = r * KnUp(u), h = Mathf.Min(1f, 0.45f + r / 150f);
            EfBegin(c, 6f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfWave(c, rr, 24f * fade * h + 2f, BlGlow.WithAlpha(0.45f * fade), 56);
                    EfPuff(c, 8f, r * 0.42f, BlGlow.WithAlpha(0.45f * fade * fade));
                }
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfWave(c, rr * 0.94f, (30f * fade + 4f) * h, BlDeep.WithAlpha(0.95f * fade), 56);
                EfWave(c, rr, (22f * fade + 3f) * h, BlWet.WithAlpha(0.95f * fade), 56);
                EfWave(c, rr * 1.01f, (7f * fade + 1f) * h, BlPink.WithAlpha(0.9f * fade), 56);
                int n = Mathf.Clamp((int)(r / 6f), 12, 30);
                for (int i = 0; i < n; i++)
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / n + 0.16f * EfNoise(s + i)), p = c + d * rr, q = c + d * (rr + 9f * h + 8f * u);
                    float z = (16f + 13f * EfNoise(s + i * 3)) * h * (0.35f + Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.3f)));
                    EfBar(new Vector3(p.X, p.Y, 2f), new Vector3(q.X, q.Y, Mathf.Max(3f, z)), 6f * h * fade, 0.8f, BlWet, BlPink);
                    if (i % 2 == 0)
                        EfBall(q + d * (5f * u), Mathf.Max(3f, z + 4f), 2.3f * h * fade, BlWet, 6);
                }
            }
            for (int i = 0; i < 14; i++)
            {
                float v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(s + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(i * MathX.Tau / 14f + 0.4f * EfNoise(s + i * 5)) * (r * 0.66f * (0.25f + 0.8f * KnUp(v))), 4f + 15f * v, 6f + 12f * v, (i % 2 == 0 ? BlMist : BlStone).WithAlpha(0.26f * (1f - v)));
            }
            EfEnd();
        }

        /// Thorns of set blood driven up out of the floor one after another, leaning `way`, or (`mid`) out from there; then they crumble.
        void BlThorns(Vector3[] at, V2? mid, V2 way, float high, float stay, float each, float age, int s, bool glow)
        {
            for (int i = 0; i < at.Length; i++)
            {
                float a = age - each * i;
                if (a < 0f || a > stay + 0.2f)
                    continue;
                float gone = Mathf.Clamp01((a - stay) / 0.2f), h = high * (0.72f + 0.34f * EfNoise(i * 7 + s)) * KnUp(a / 0.07f) * (1f - gone);
                if (h < 2f)
                    continue;
                V2 c = BlFlat(at[i]), lean = mid.HasValue ? (c - mid.Value).Normalized() * 0.42f : way * 0.24f + way.Orthogonal() * (0.22f * EfNoise(i * 5)), across = mid.HasValue ? lean.Orthogonal() : way.Orthogonal() * 0.5f;
                EfBegin(c, 10f);
                if (glow)
                {
                    EfPuff(c, h * 0.35f, h * 0.35f, BlGlow.WithAlpha(0.3f * (1f - gone) * (a < 0.15f ? 1f : 0.45f)));
                    EfEnd();
                    continue;
                }
                for (int k = -1; k <= 1; k++)
                {
                    float big = k == 0 ? 1f : 0.56f;
                    V2 f = c + across * (k * 11f), top = f + lean * (h * big) + across * (k * 3f);
                    EfCrystal(new Vector3(f.X, f.Y, -2f), new Vector3(top.X, top.Y, h * big), (5.6f * big + 0.5f) * (1f - 0.5f * gone), BlDeep, k == 0 ? BlWet : BlWet.Mix(BlDeep, 0.3f), 0.3f, 0.85f, 0.95f);
                }
                for (int k = 0; k < 4 && a < 0.4f; k++)
                    BlDrop(new Vector3(c.X, c.Y, 4f), BlFling(k * 1.57f + i, 50f, 120f + 30f * EfNoise(i + k * 3)), a, 2.3f, 1f - a / 0.4f);
                EfEnd();
            }
        }

        /// A cut left hanging in the air, closing as it fades.
        void BlCut(BlMark m, float a, bool glow)
        {
            float u = a / m.Life, grow = Mathf.Clamp01(a / 0.035f), thin = Mathf.Pow(1f - u, 1.3f);
            const int n = 18;
            EfBegin(BlFlat((m.A + m.B) * 0.5f), 30f);
            Vector3 was = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n;
                if (f > grow)
                    break;
                Vector3 q = Vector3.Lerp(m.A, m.B, f) + m.Bow * Mathf.Sin(MathX.Pi * f);
                q.z = Mathf.Max(2f, q.z);
                float w = m.Size * Mathf.Sin(MathX.Pi * Mathf.Clamp(f, 0.03f, 0.97f)) * thin;
                if (i > 0 && glow)
                    EfBar(was, q, w * 2.4f, w * 2.4f, BlGlow.WithAlpha(0.3f * thin), BlGlow.WithAlpha(0.3f * thin));
                else if (i > 0)
                {
                    EfBar(was, q, w * 1.5f, w * 1.5f, BlDeep.WithAlpha(0.9f * thin), BlDeep.WithAlpha(0.9f * thin));
                    EfBar(was, q, w, w, BlWet.WithAlpha(thin), BlWet.WithAlpha(thin));
                    EfBar(was, q, w * 0.34f, w * 0.34f, BlWhite.WithAlpha(thin), BlWhite.WithAlpha(thin));
                }
                was = q;
            }
            EfEnd();
        }

        /// Blood leaving one of them for whoever had it on a chain: `n` runs of it, one after another.
        void BlSiphon(Vector3 p, Vector3 q, float age, int seed, int n, bool glow)
        {
            Vector3 side = new Vector3(-(q - p).y, (q - p).x, 0f).normalized * (seed % 2 == 0 ? 22f : -22f);
            Func<float, Vector3> at = x => Vector3.Lerp(p, q, x) + (side + new Vector3(0f, 0f, 26f)) * Mathf.Sin(MathX.Pi * x);
            EfBegin(BlFlat((p + q) * 0.5f), 30f);
            for (int i = 0; i < n; i++)
            {
                float u = (age - 0.024f * i) / 0.36f;
                if (u < 0f || u > 1f)
                    continue;
                float e = u * u * (3f - 2f * u), s = 4.6f * (1f - i / (n + 3f));
                Vector3 w = at(e), z = at(Mathf.Max(0f, e - 0.07f));
                if (!glow)
                {
                    EfBar(w, z, s, s * 0.5f, BlWet, BlDeep);
                    if (i == 0)
                        EfBall(BlFlat(w), w.z, 3.6f, BlPink, 8);
                }
                else if (i % 3 == 0)
                    EfPuff(BlFlat(w), w.z, 9f, BlGlow.WithAlpha(0.4f));
            }
            EfEnd();
        }

        /// Undertow: the lash scraping along the floor.
        void BlDust(Vector3 w, float a, int s)
        {
            float v = a / 0.5f;
            if (v >= 1f)
                return;
            V2 c = BlFlat(w);
            EfBegin(c, 4f);
            EfPuff(c, 4f + 12f * v, 6f + 10f * v, BlStone.WithAlpha(0.3f * (1f - v)));
            for (int k = 0; k < 4; k++)
                BlDrop(new Vector3(c.X, c.Y, 3f), BlFling(s * 1.7f + k * 1.6f, 55f, 80f + 30f * EfNoise(s + k * 7)), a, 2.2f, 1f - v);
            EfEnd();
        }

        // --- On the floor ---

        /// A splash of blood lying there, its lobes and a shine, drying away.
        void BlPool(V2 c, float r, float a, float life, int s)
        {
            float grow = KnUp(a / 0.16f), dry = Mathf.Clamp01(1f - (a - life) / 0.4f);
            for (int pass = 0; pass < 2; pass++)
            {
                Rgba col = pass == 0 ? new Rgba(0.12f, 0.005f, 0.02f, 0.9f * dry) : new Rgba(0.42f, 0.02f, 0.06f, 0.95f * dry);
                float k = pass == 0 ? 1f : 0.88f;
                Circle(c, r * 0.56f * k * grow, col, 30);
                for (int i = 0; i < 13; i++)
                {
                    float far = r * (0.52f + 0.4f * Mathf.Abs(EfNoise(s + i * 3))) * grow, w = r * (0.15f + 0.09f * EfNoise(s + i * 5)) * k;
                    V2 d = V2.FromAngle(i * MathX.Tau / 13f + 0.3f * EfNoise(s + i));
                    Line(c, c + d * far, w * 1.5f, col);
                    Circle(c + d * far, w, col, 12);
                    if (i % 2 == 0)
                        Circle(c + d * (far * 1.28f), w * 0.4f, col, 8);
                }
            }
            Circle(c + new V2(-r * 0.16f, -r * 0.14f), r * 0.2f * grow, new Rgba(0.75f, 0.1f, 0.15f, 0.55f * dry), 18);
        }

        /// The floor split along the lash, blood standing in the crack.
        void BlRift(V2 p, V2 q, float age, int s)
        {
            V2 d = (q - p).Normalized(), n = new V2(-d.Y, d.X), was = p;
            float cool = Mathf.Clamp01(1f - (age - 0.75f) / 0.45f), grow = Mathf.Clamp01(age / 0.07f);
            const int parts = 15;
            for (int i = 1; i <= parts && i <= parts * grow + 0.01f; i++)
            {
                V2 at = p + (q - p) * (i / (float)parts) + n * (i == parts ? 0f : 6f * EfNoise(s + i * 7));
                float w = 15f * (1f - 0.7f * i / parts);
                Line(was, at, w + 7f, BlCrust.WithAlpha(0.85f * cool));
                Line(was, at, w, new Rgba(0.5f, 0.02f, 0.07f, cool));
                Line(was, at, w * 0.3f, BlPink.WithAlpha(0.8f * cool * Mathf.Clamp01(1f - age / 0.6f)));
                if (i % 2 == 0)
                {
                    V2 e = at + (n * (i % 4 == 0 ? 1f : -1f) + d * 0.6f) * (20f + 6f * EfNoise(s + i));
                    Line(at, e, 4f, BlCrust.WithAlpha(0.85f * cool));
                    Line(at, e, 1.8f, new Rgba(0.6f, 0.03f, 0.08f, cool));
                }
                was = at;
            }
        }

        // --- Without the figure's moves (Visual effects off, or the view from above) ---

        /// FxKind.LashStep: where the move reaches, for as long as it strikes.
        void DrawLashStepFx(Effect fx)
        {
            int code = Mathf.RoundToInt(fx.Radius);
            var m = BloodLashMotion.Of(code % 10);
            if (m == null || In3D && fxOn || !game.Players.TryGetValue(code / 10, out var p))
                return;
            float far = (fx.Pos2 - fx.Pos).Length / m.Reach, s = StepShown(fx, m.Len, Game.LashFxTail);
            V2 dir = V2.FromAngle(p.Aim);
            Rgba col = BlWet.WithAlpha(0.8f);
            if (m.To > 0f)
            {
                if (s < m.From || s > m.To + 0.06f)
                    return;
                float a = p.Aim + m.Bearing(Mathf.Min(s, m.To));
                Line(p.Disp + V2.FromAngle(a) * 18f, p.Disp + V2.FromAngle(a) * (m.Reach * far), 4f, col);
                return;
            }
            if (m.Id == LashMove.ThousandLashes && Mathf.Abs(s - BloodLashMotion.FinaleAt - 0.06f) < 0.08f)
            {
                IndRing(p.Disp + dir * (BloodLashMotion.FinaleAhead * far), BloodLashMotion.FinaleR * far, 3f, BlDeep, 3f, col, 1f, 40);
                return;
            }
            float[] times = m.Cracks;
            int n = times != null ? times.Length : m.Id == LashMove.Viper ? BloodLashMotion.Bites : BloodLashMotion.Lashes;
            for (int i = 0; i < n; i++)
            {
                float at = times != null ? times[i] : m.Id == LashMove.Viper ? BloodLashMotion.BiteAt + BloodLashMotion.BiteEvery * i : BloodLashMotion.LashesAt + BloodLashMotion.LashesEvery * i;
                if (s < at - 0.02f || s > at + 0.06f)
                    continue;
                float off = m.Wide > 0f ? 0f : 0.35f * (i % 2 == 0 ? -1f : 1f);
                Line(p.Disp + dir * 18f, p.Disp + V2.FromAngle(p.Aim + off) * (m.Reach * far), 4f, col);
            }
        }
    }
}
