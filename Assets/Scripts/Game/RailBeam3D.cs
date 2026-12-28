using System;
using UnityEngine;

namespace Arena
{
    /// The Railgun's shot in the 3D view (Core/RailBeam.cs has the rules, RailBeamLook.cs the look from above and the heat).
    ///   charge   accelerator rings open one after another ahead of the rails and spin, light spirals in to a ball at their end, grit
    ///            lifts off the floor round your feet and arcs jump down to it; gold in the perfect window (DrawRailCharge)
    ///   shot     the head of the beam races out (RailTravel a stretch), a white-hot core in a double helix that unwinds as it dies,
    ///            shock rings bursting off it one after another, bolts and embers dropping to the floor (RailBeam3D)
    ///   ends     a flare out of the muzzle and a wave over the floor; where it strikes, rings flat on the wall, arcs crawling
    ///            over it and splinters thrown off it, more of them where it ricochets (RailMuzzle3D, RailStrike3D)
    ///   path     what stays charged: a thin twisting line over a glowing strip of floor, arcing down to it, for as long as it hurts
    /// The gun's own kick, climb and coils: DpsGunLooks.cs RailgunPose, GunsBlender.cs. FxCalm: no grit, embers or splinters.
    /// Preview: `RAILGUN=<s> VIEW=3d shot.sh x hud`.
    public partial class ArenaApp
    {
        const float RailTravel = 0.045f;  // s the head of the beam takes over a stretch (looks only: it hits at once)
        const float RailRingGap = 105f;   // px between its shock rings

        static float RailEase(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }

        /// A ring (or a part of one) round `c` in the plane of `x` and `y`, never under the floor.
        void RailHoop(Vector3 c, Vector3 x, Vector3 y, float r, float width, Rgba col, int segs, float start = 0f, float sweep = MathX.Tau)
        {
            if (col.A <= 0.01f)
                return;
            Vector3 p = Vector3.zero;
            for (int i = 0; i <= segs; i++)
            {
                float a = start + sweep * i / segs;
                Vector3 q = c + x * (Mathf.Cos(a) * r) + y * (Mathf.Sin(a) * r);
                q.z = Mathf.Max(1f, q.z);
                if (i > 0)
                    EfStick(p, q, width, width, col, col);
                p = q;
            }
        }

        // --- The charge ---------------------------------------------------------------------------------------------------

        /// Anyone's Railgun being charged.
        void DrawRailCharge(Player p, float t)
        {
            if (!fxOn || !Ef3D || p.Downed || p.DrawT <= 0f || !GunTipOf(p, 1, out V2 at, out float z))
                return;
            float c = game.BowCharge(p, p.DrawT);
            if (c < 0.03f)
                return;
            bool perfect = game.BowPerfect(p, p.DrawT);
            Rgba col = perfect ? Rgba.Gold : RailCyan, hot = col.Mix(Rgba.White, 0.6f);
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            Vector3 tip = EfV(at, z), f = EfV(dir, 0f), x = EfV(side, 0f), y = Vector3.forward;

            // the light it throws on the floor, closing in on your feet
            float pull = 1f - Mathf.Repeat(t * (1f + c), 1f);
            Arc(p.Disp, 20f + 46f * pull, 1.6f, col.WithAlpha(0.4f * c * (1f - pull)), 28);
            Arc(p.Disp, 26f, 1.2f, col.WithAlpha(0.28f * c), 28, -t * 2f, MathX.Tau * 0.7f);

            // three accelerator rings, one more each third of the charge, each in three spinning pieces
            for (int i = 0; i < 3; i++)
            {
                float on = RailEase(c * 3f - i);
                if (on <= 0.02f)
                    continue;
                Vector3 o = tip + f * (7f + 13f * i);
                float r = (7f + 3.5f * i) * (1.8f - 0.8f * on) * (1f + 0.05f * Mathf.Sin(t * 31f + i)), turn = t * (4f + 7f * c) * (i % 2 == 0 ? 1f : -1f);
                for (int k = 0; k < 3; k++)
                {
                    float a = turn + k * MathX.Tau / 3f;
                    RailHoop(o, x, y, r, 4.5f, col.WithAlpha(0.22f * on), 5, a, 1.6f);
                    RailHoop(o, x, y, r, 1.7f, hot.WithAlpha(0.95f * on), 5, a, 1.6f);
                }
            }

            // light spiralling in to the ball at the rails' end
            int motes = FxCalm ? 5 : 8 + (int)(8f * c);
            for (int i = 0; i < motes; i++)
            {
                float u = Mathf.Repeat(t * (1.3f + 1.2f * c) + i * 0.618f, 1f), v = Mathf.Min(1f, u + 0.09f), a = i * 2.4f + u * 3.5f, b = a + 0.32f;
                float r0 = 34f * (1f - u) * (1f - u), r1 = 34f * (1f - v) * (1f - v);
                Vector3 m = tip + f * (34f * (1f - u)) + x * (Mathf.Cos(a) * r0) + y * (Mathf.Sin(a) * r0 * 0.7f);
                Vector3 n = tip + f * (34f * (1f - v)) + x * (Mathf.Cos(b) * r1) + y * (Mathf.Sin(b) * r1 * 0.7f);
                EfStick(m, n, 0.6f, 1.8f, col.WithAlpha(0f), hot.WithAlpha(0.9f * c * Mathf.Min(1f, u * 5f)));
            }
            float ball = (1.5f + 4f * c) * (1f + 0.12f * Mathf.Sin(t * 43f));
            EfPuff(at, z, ball * 3.4f, col.WithAlpha(0.35f + 0.25f * c));
            EfBall(at, z, ball, hot.Mix(Rgba.White, 0.5f), 10);

            if (c > 0.45f)  // arcs off the ball to the floor
            {
                int beat = Mathf.FloorToInt(t * 16f), arcs = perfect || c >= 1f ? 3 : 1;
                for (int i = 0; i < arcs; i++)
                {
                    int seed = beat * 31 + i * 97 + p.Id * 7;
                    V2 foot = at + dir * (10f + 16f * EfNoise(seed)) + side * (26f * EfNoise(seed + 3));
                    EfBolt(tip, EfV(foot, 1f), 0.8f, 4f, col.WithAlpha(0.35f), Rgba.White.WithAlpha(0.85f), seed, 5);
                    Circle(foot, 4f, col.WithAlpha(0.35f), 8);
                }
            }
            if (c > 0.3f && !FxCalm)  // grit lifting off the floor
                for (int i = 0; i < 9; i++)
                {
                    float up = Mathf.Repeat(t * 0.55f + i * 0.37f, 1f), a = i * 2.4f + t * 0.5f, k = Mathf.Clamp01((c - 0.3f) / 0.5f);
                    V2 g = p.Disp + V2.FromAngle(a) * (20f + 13f * Hash01(i * 3.7f));
                    EfShard(EfV(g, 2f + 26f * k * up), 1.4f + 1.3f * Hash01(i * 9.1f), t * 3f + i, CoilOff.Mix(col, 0.35f).WithAlpha(k * Mathf.Min(1f, (1f - up) * 3f)));
                }
        }

        // --- The shot -----------------------------------------------------------------------------------------------------

        /// Which way the surface at a stretch's end faces: between this stretch and the one that leaves it, or straight back.
        V2 RailFacing(Effect fx, V2 dir, out bool bounced)
        {
            foreach (var o in game.Effects)
                if (o != fx && o.Kind == FxKind.RailBeam && Mathf.Abs(o.T - fx.T) < 0.05f && o.Pos.DistanceTo(fx.Pos2) < 4f)
                {
                    V2 n = (o.Pos2 - o.Pos).Normalized() - dir;
                    bounced = n.LengthSq > 0.001f;
                    return bounced ? n.Normalized() : -dir;
                }
            bounced = false;
            return -dir;
        }

        /// FxKind.RailBeam standing in the arena: one stretch of the beam (DrawRailBeamFx).
        void RailBeam3D(Effect fx, RailFrom from)
        {
            V2 run = fx.Pos2 - from.At;
            float len = run.Length, age = fx.T - (from.Second ? RailTravel : 0f);
            if (len < 1f || age < 0f)
                return;
            V2 dir = run / len, side = dir.Orthogonal();
            float w = fx.Radius, c = Mathf.Clamp01((fx.Color.A - 0.5f) * 2f), flash = Game.RailBeamFx, seed = from.At.X * 0.37f + from.At.Y * 0.11f;
            Rgba col = fx.Color.WithAlpha(1f), hot = col.Mix(Rgba.White, 0.6f);
            Vector3 a = EfV(from.At, from.Z), f = EfV(dir, 0f), x = EfV(side, 0f), y = Vector3.forward;
            float lit = len * Mathf.Clamp01(age / RailTravel);

            if (fx.Dur > flash + 0.01f)
                RailPath3D(a, f, x, lit, w, col, Mathf.Clamp01((fx.Dur - fx.T) / 0.4f), age, (int)seed);
            if (age >= flash)
                return;

            float q = 1f - age / flash, e = q * q, wide = w * (0.45f + 0.85f * e);
            EfDown();  // the light it throws on the floor
            RailBand(from.At, from.At + dir * lit, side, w * 1.5f + 26f, col.WithAlpha(0.42f * e));
            EfUp();

            // the core in its sheath, then the double helix unwinding round it
            RailGlow(a, a + f * lit, wide * 2.2f + 16f, col.WithAlpha(0.5f * e));
            RailRod(a, a + f * lit, wide * 1.25f + 2f, col.WithAlpha(0.6f * e));
            RailRod(a, a + f * lit, wide * 0.75f + 1f, hot.Mix(Rgba.White, 0.6f).WithAlpha(Mathf.Min(1f, 1.5f * q)));
            float coil = w * 0.5f + 5f + (6f + 14f * c) * RailEase(1f - q), turn = age * 11f;
            RailHelix(a, f, x, lit, coil, 105f, turn, 1.4f + 1.6f * c, hot.WithAlpha(0.95f * q));
            RailHelix(a, f, x, lit, coil, 105f, turn + MathX.Pi, 1.4f + 1.6f * c, col.WithAlpha(0.95f * q));

            if (lit < len)  // its head, racing out
            {
                Vector3 head = a + f * lit;
                EfStick(head, head + f * (30f + 40f * c), wide * 1.1f, 0.3f, Rgba.White, col.WithAlpha(0f));
                EfPuff(from.At + dir * lit, from.Z, 14f + 20f * c, hot.WithAlpha(0.7f));
            }

            // shock rings bursting off it, the nearest to the gun first
            int rings = Mathf.Clamp((int)(len / RailRingGap), 1, 14);
            for (int i = 0; i < rings && c > 0.12f; i++)
            {
                float u = (i + 0.6f) / rings, k = (age - (RailTravel + 0.1f) * u) / (0.18f + 0.1f * c);
                if (k <= 0f || k >= 1f)
                    continue;
                float r = w * 0.6f + 5f + (10f + 26f * c) * RailEase(k);
                RailHoop(a + f * (len * u), x, y, r, 0.8f + (1.5f + 2.5f * c) * (1f - k), hot.WithAlpha(0.85f * (1f - k)), 16);
            }

            // bolts down to the floor, and embers falling off it
            int bolts = (int)(c * Mathf.Min(8f, len / 90f)), beat = Mathf.FloorToInt(age * 26f);
            for (int i = 0; i < bolts; i++)
            {
                int s = (int)seed + beat * 53 + i * 101;
                float u = (i + 0.5f + 0.4f * EfNoise(s)) / bolts * len;
                if (u > lit)
                    continue;
                Vector3 o = a + f * u;
                V2 foot = from.At + dir * (u + 22f * EfNoise(s + 1)) + side * ((18f + 34f * c) * EfNoise(s + 2));
                EfBolt(o, EfV(foot, 1f), 1.1f, 5f, col.WithAlpha(0.35f * q), Rgba.White.WithAlpha(0.9f * q), s, 5);
            }
            if (!FxCalm)
            {
                int embers = (int)(Mathf.Min(34f, len / 26f) * (0.3f + 0.7f * c));
                for (int i = 0; i < embers; i++)
                {
                    float h = Hash01(seed + i * 3.3f), g = Hash01(seed + i * 7.9f), u = len * (i + h) / embers;
                    if (u > lit)
                        continue;
                    Vector3 v = f * (90f + 160f * g) + x * ((h - 0.5f) * 210f) + y * (30f + 90f * g), m = a + f * u + v * age - y * (330f * age * age);
                    if (m.z > 1f)
                        EfStick(m, m - (v - y * (660f * age)) * 0.03f, 1.8f, 0.4f, hot.WithAlpha(q), col.WithAlpha(0f));
                }
            }

            if (from.First)
                RailMuzzle3D(from, f, x, c, col, hot, age);
            if (age >= RailTravel)
                RailStrike3D(fx, dir, from.Z, c, w, col, hot, age - RailTravel, seed);
        }

        /// A round bar in pieces, so bodies stand in front of it and behind it.
        void RailRod(Vector3 a, Vector3 b, float width, Rgba col)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / RailPiece), 1, 24);
            for (int i = 0; i < n; i++)
                EfStick(Vector3.Lerp(a, b, i / (float)n), Vector3.Lerp(a, b, (i + 1f) / n), width, width, col, col);
        }

        /// The soft light round a rod: clear at its edges, `half` px to each side.
        void RailGlow(Vector3 a, Vector3 b, float half, Rgba col)
        {
            float len = (b - a).magnitude;
            if (len < 1f || col.A <= 0.01f)
                return;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / RailPiece), 1, 24);
            Vector3 up = EfAcross(b - a) * half;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)n), q = Vector3.Lerp(a, b, (i + 1f) / n);
                EfSolidAt(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f));
                Color mid = EfInk(col), edge = EfInk(col.WithAlpha(0f));
                Vector3 cp = EfCam(p), cq = EfCam(q);
                EfQuadCam(cp + up, cq + up, cq, cp, edge, edge, mid, mid);
                EfQuadCam(cp, cq, cq - up, cp - up, mid, mid, edge, edge);
                EfSolidDone();
            }
        }

        /// A strand winding round the beam's line, a turn every `pitch` px.
        void RailHelix(Vector3 a, Vector3 f, Vector3 x, float len, float r, float pitch, float turn, float width, Rgba col)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 11f), 2, 130);
            Vector3 p = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float u = len * i / n, ang = u / pitch * MathX.Tau - turn;
                Vector3 q = a + f * u + x * (Mathf.Cos(ang) * r) + Vector3.forward * (Mathf.Sin(ang) * r);
                q.z = Mathf.Max(1f, q.z);
                if (i > 0)
                {
                    float near = 0.65f + 0.35f * Mathf.Sin(ang);  // (its far, low side fainter)
                    EfStick(p, q, width, width, col.WithAlpha(col.A * near), col.WithAlpha(col.A * near));
                }
                p = q;
            }
        }

        /// The flare out of the muzzle and the wave it sends over the floor.
        void RailMuzzle3D(RailFrom from, Vector3 f, Vector3 x, float c, Rgba col, Rgba hot, float age)
        {
            float k = age / (0.16f + 0.16f * c);
            if (k >= 1f)
                return;
            float go = RailEase(k), fade = 1f - k;
            Vector3 tip = EfV(from.At, from.Z), y = Vector3.forward;
            EfWave(from.At, 14f + (40f + 60f * c) * go, (6f + 12f * c) * fade, col.WithAlpha(0.6f * fade), 32);
            for (int i = 0; i < 3; i++)  // the accelerator rings, blown open
                RailHoop(tip + f * (7f + 13f * i + 12f * go), x, y, 7f + 3.5f * i + (8f + (18f - 4f * i) * c) * go, 1f + 3f * fade, hot.WithAlpha(0.9f * fade), 16);
            for (int i = 0; i < 8; i++)  // a star of flares, long ahead and short to the sides
            {
                float a = i * MathX.Tau / 8f + 0.3f;
                Vector3 way = f * (i % 2 == 0 ? 1.1f : 0.35f) + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * 0.75f;
                Vector3 end = tip + way * ((26f + 48f * c) * (0.5f + 0.5f * go));
                end.z = Mathf.Max(1f, end.z);
                EfStick(tip, end, (4f + 7f * c) * fade, 0.3f, Rgba.White.WithAlpha(0.9f * fade), col.WithAlpha(0f));
            }
            EfPuff(from.At, from.Z, 16f + 26f * c, col.WithAlpha(0.6f * fade * fade));
            EfBall(from.At, from.Z, (5f + 9f * c) * fade, Rgba.White.WithAlpha(fade), 12);
        }

        /// Where a stretch ends: rings flat on what it struck, arcs crawling over it, splinters thrown back off it.
        void RailStrike3D(Effect fx, V2 dir, float z, float c, float w, Rgba col, Rgba hot, float age, float seed)
        {
            float left = Game.RailBeamFx - RailTravel, k = age / left;
            if (k >= 1f)
                return;
            V2 n = RailFacing(fx, dir, out bool bounced);
            float size = bounced ? 1f : 0.7f, fade = 1f - k, go = RailEase(k);
            V2 at = fx.Pos2 + n * 2f;
            Vector3 o = EfV(at, z), nn = EfV(n, 0f), x = EfV(n.Orthogonal(), 0f), y = Vector3.forward;
            for (int i = 0; i < 2; i++)
            {
                float r = (8f + w * 0.4f + (22f + 34f * c) * go * (i == 0 ? 1f : 0.55f)) * size;
                RailHoop(o + nn * (i * 9f * go), x, y, r, 0.8f + 3.2f * fade, (i == 0 ? hot : col).WithAlpha(0.9f * fade), 20);
            }
            int beat = Mathf.FloorToInt(age * 24f), arcs = 2 + (int)(4f * c * size);
            for (int i = 0; i < arcs; i++)
            {
                int s = (int)seed + beat * 41 + i * 67;
                float a = i * MathX.Tau / arcs + EfNoise(s), r = (24f + 36f * c) * size * (0.7f + 0.3f * EfNoise(s + 1));
                Vector3 end = o + x * (Mathf.Cos(a) * r) + y * (Mathf.Sin(a) * r);
                end.z = Mathf.Max(1f, end.z);
                EfBolt(o, end, 1f, 5f, col.WithAlpha(0.35f * fade), Rgba.White.WithAlpha(0.9f * fade), s, 5);
            }
            int bits = FxCalm ? 0 : (int)((6f + 16f * c) * size);
            for (int i = 0; i < bits; i++)
            {
                float h = Hash01(seed + i * 5.1f), g = Hash01(seed + i * 8.7f), a = (h - 0.5f) * 2.6f;
                Vector3 v = (nn * Mathf.Cos(a) + x * Mathf.Sin(a)) * (110f + 260f * g) + y * (60f + 150f * Hash01(seed + i * 2.3f));
                Vector3 m = o + v * age - y * (420f * age * age);
                if (m.z < 1f)
                    continue;
                if (i % 3 == 0)
                    EfShard(m, 2.4f + 2.2f * g, age * 18f + i, col.Mix(Rgba.White, 0.3f).WithAlpha(Mathf.Min(1f, fade * 2f)));
                else
                    EfStick(m, m - (v - y * (840f * age)) * 0.035f, 2f, 0.4f, Rgba.White.WithAlpha(fade), col.WithAlpha(0f));
            }
            EfPuff(at, z, (18f + 26f * c) * size, col.WithAlpha(0.6f * fade * fade));
            EfBall(at, z, (4f + w * 0.45f) * fade * size, Rgba.White.WithAlpha(fade), 12);
        }

        /// The charged path, as wide as it hurts, for as long as it does.
        void RailPath3D(Vector3 a, Vector3 f, Vector3 x, float len, float w, Rgba col, float fade, float age, int seed)
        {
            if (fade <= 0f || len < 1f)
                return;
            float half = Mathf.Max(6f, w * 0.5f + 4f);
            V2 p = new V2(a.x, a.y), dir = new V2(f.x, f.y);
            EfDown();
            RailBand(p, p + dir * len, dir.Orthogonal(), half * 1.6f, col.WithAlpha(0.24f * fade));
            EfUp();
            RailGlow(a, a + f * len, 9f, col.WithAlpha(0.3f * fade));
            RailRod(a, a + f * len, 1.5f, col.Mix(Rgba.White, 0.5f).WithAlpha((0.6f + 0.2f * Mathf.Sin(age * 37f)) * fade));
            RailHelix(a, f, x, len, half * 0.75f, 70f, age * 6f, 1.1f, col.WithAlpha(0.6f * fade));
            int n = Mathf.Clamp((int)(len / 100f), 1, 14), beat = Mathf.FloorToInt(age * 13f);
            for (int i = 0; i < n; i++)  // an arc down to the floor here and there
            {
                int s = seed + beat * 59 + i * 83;
                if (EfNoise(s) < 0.35f)
                    continue;
                float u = len * (i + 0.5f + 0.45f * EfNoise(s + 1)) / n;
                Vector3 o = a + f * u, foot = o + f * (14f * EfNoise(s + 2)) + x * (half * EfNoise(s + 3));
                foot.z = 1f;
                EfBolt(o, foot, 0.8f, 3f, col.WithAlpha(0.3f * fade), Rgba.White.WithAlpha(0.75f * fade), s, 4);
            }
        }
    }
}
