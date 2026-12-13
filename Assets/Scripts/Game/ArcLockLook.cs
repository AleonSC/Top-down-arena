using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Arc Lightning's lock-on chain in the Static Brand look (the "Arc Lightning Lock-On" artifact, look 2), ported from the mockup's
    /// numbers at the game's own scale (the mockup was drawn 1:1). Core/ArcLock.cs has the rules.
    ///   Holding: the cone fills with a violet glow from your feet, its edges dashed and crawling, a scan line sweeping across it;
    ///     the staff glows brighter and spits more static with every tag. Each tagged enemy wears a brand: a violet crackle round it,
    ///     a diamond rune on it and a thin live wire back to your staff, so you can see who's locked after they wander off.
    ///   Letting go: a cyan bolt jumps hop to hop down the chain (FxKind.ArcLink), white-hot for 0.12 s, then fading over 0.6 s, each
    ///     landing in a white flash; stunned enemies crackle. Forked Volley's bolts (FxKind.ArcFork) curve out to alternate sides
    ///     and grow into their targets in 0.08 s.
    /// Bolts are three strokes, as in the mockup: a wide faint glow, a coloured body and a white core. With Visual effects on it's
    /// all drawn in the additive glow pass (DrawArcLightningGlow); off, the same strokes in the world pass without the soft glows.
    public partial class ArenaApp
    {
        static readonly Rgba LockViolet = new Rgba(0.69f, 0.486f, 1f), LockCyan = new Rgba(0.47f, 0.86f, 1f);
        static readonly List<V2> lockPts = new List<V2>(48);
        bool lockGlow;  // drawing in the glow pass (soft glows on)

        static float LockRand(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / 16777216f;
        }

        static uint LockSeed(int a, int b) => (uint)(a * 73856093 ^ b * 19349663) | 1u;

        /// A jagged run from a to b into lockPts: each middle point thrown sideways by up to amp, most in the middle (the mockup's jag).
        static void LockJag(V2 a, V2 b, int n, float amp, ref uint s)
        {
            lockPts.Clear();
            lockPts.Add(a);
            V2 nrm = (b - a).Normalized().Orthogonal();
            for (int i = 1; i < n; i++)
            {
                float f = (float)i / n;
                lockPts.Add(a + (b - a) * f + nrm * ((LockRand(ref s) * 2f - 1f) * amp * Mathf.Sin(Mathf.PI * f)));
            }
            lockPts.Add(b);
        }

        /// The mockup's bolt: a wide faint stroke, the body in its colour, a white core (count: how many of lockPts to draw).
        void LockBolt(float w, Rgba col, float a, bool core, int count = -1)
        {
            if (a <= 0.01f)
                return;
            int n = count < 0 ? lockPts.Count : Mathf.Min(count, lockPts.Count);
            for (int pass = lockGlow ? 0 : 1; pass < (core ? 3 : 2); pass++)
            {
                float width = pass == 0 ? w * 4.5f : pass == 1 ? w * 1.8f : Mathf.Max(0.8f, w * 0.6f);
                Rgba c = pass == 0 ? col.WithAlpha(0.16f * a) : pass == 1 ? col.WithAlpha(0.6f * a) : Rgba.White.WithAlpha(0.9f * a);
                for (int i = 0; i + 1 < n; i++)
                    Line(lockPts[i], lockPts[i + 1], width, c);
            }
        }

        void LockGlowDisc(V2 c, float r, Rgba col, float a)
        {
            if (lockGlow)
                GlowDisc(c, r, col, a);
        }

        void LockDashes(V2 a, V2 b, float t, Rgba col)
        {
            float len = (b - a).Length;
            if (len < 1f)
                return;
            V2 d = (b - a) / len;
            for (float x = -MathX.Fmod(t * 30f, 13f); x < len; x += 13f)
            {
                float x0 = Mathf.Max(0f, x), x1 = Mathf.Min(len, x + 6f);
                if (x1 > x0)
                    Line(a + d * x0, a + d * x1, 1.2f, col);
            }
        }

        /// The glow pass (Juice.cs DrawGlowPass): every Arc Lightning draw being held and every chain and fork bolt.
        void DrawArcLightningGlow()
        {
            lockGlow = true;
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.ArcLightning && p.DrawT > 0f && !p.Downed)
                    DrawArcLockCharge(p, p.Id == game.MyId, game.AnimT);
            foreach (var fx in game.Effects)
                DrawArcLockFx(fx);
        }

        /// The world pass with Visual effects off (WorldRenderer and WorldEffects call these).
        void DrawArcLockFlatCharge(Player p, bool mine, float t)
        {
            if (fxOn)
                return;
            lockGlow = false;
            DrawArcLockCharge(p, mine, t);
        }

        void DrawArcLockFlatFx(Effect fx)
        {
            if (fxOn)
                return;
            lockGlow = false;
            DrawArcLockFx(fx);
        }

        /// The cone, the staff, and the brands and wires on everything tagged.
        void DrawArcLockCharge(Player p, bool mine, float t)
        {
            if (ArcMock > 0)
            {
                DrawArcJump(p, mine, t);
                return;
            }
            float k = mine ? 1f : 0.4f;  // an ally's cone is quieter
            int n = p.ArcTags.Count, max = Game.ArcTagMax(p);
            float fill = Mathf.Clamp01(p.DrawT / Mathf.Max(0.1f, game.BowFull(p)));
            float half = Game.ArcHalf(p), reach = Game.ArcReach(p), aim = p.Aim;
            V2 o = p.Disp;
            // The cone: a glow from your feet out to its rim, dashed edges crawling outwards, and the scan line.
            FanGradient(o, reach, LockViolet.WithAlpha((0.16f + 0.08f * fill) * k), LockViolet.WithAlpha(0.02f * k), 28, aim - half, 2f * half);
            var edge = LockViolet.WithAlpha(0.55f * k);
            LockDashes(o + V2.FromAngle(aim - half) * 14f, o + V2.FromAngle(aim - half) * reach, t, edge);
            LockDashes(o + V2.FromAngle(aim + half) * 14f, o + V2.FromAngle(aim + half) * reach, t, edge);
            int rim = 40;
            for (int i = 0; i < rim; i += 2)
            {
                float a0 = aim - half + 2f * half * i / rim, a1 = aim - half + 2f * half * (i + 1) / rim;
                Line(o + V2.FromAngle(a0) * reach, o + V2.FromAngle(a1) * reach, 1.2f, edge);
            }
            float scan = aim + half * 0.92f * Mathf.Sin(t * 7f);
            Line(o, o + V2.FromAngle(scan) * reach, 2f, LockViolet.WithAlpha(0.28f * k));
            // The staff: brighter and noisier with every tag.
            V2 tip = o + V2.FromAngle(aim) * (p.Def.BodyR + 12f);
            LockGlowDisc(tip, 12f + n * 2.4f, LockViolet, 0.4f + 0.04f * n);
            uint s = LockSeed(p.Id, (int)(t * 18f));
            for (int i = 0; i < 1 + n / 3; i++)
            {
                float a = LockRand(ref s) * MathX.Tau, l = 8f + n * 1.5f;
                LockJag(tip, tip + V2.FromAngle(a) * l, 3, 3f, ref s);
                LockBolt(0.7f, LockViolet, 0.8f, true);
            }
            // The brands and their live wires.
            for (int i = 0; i < n; i++)
            {
                Enemy e;
                if (!game.Enemies.TryGetValue(p.ArcTags[i], out e) || e.Hp <= 0f)
                    continue;
                V2 c = e.Disp;
                float len = (c - tip).Length;
                uint ws = LockSeed(i * 7 + p.Id, (int)(t * 14f));
                LockJag(tip, c, Mathf.Max(6, (int)(len / 24f)), 7f, ref ws);
                LockBolt(0.6f, LockViolet, 0.4f * (mine ? 1f : 0.6f), false);
                DrawLockBrand(e, i, t);
            }
            if (mine && n >= max)
                LockGlowDisc(tip, 30f, Rgba.White, 0.25f + 0.15f * Mathf.Sin(t * 20f));  // full: the staff flickers white
        }

        /// Mockup (the "Arc Lightning: jumping shock" pick page, Tools/Preview ARCMOCK=1-3): no cone on screen; the shock jumps enemy
        /// to enemy (Game.ArcJumpPick). 1, Spark rider: one floating shock rides the chain, growing a pip a stack, a faint trail behind.
        /// 2, Stacked marks: no lines; each enemy hit wears a floating bolt mark that's bigger the later it was hit, and only the jump
        /// under way shows. 3, Live chain: a thick crackling chain from your staff through every tag, brighter as it grows, its head a
        /// spark, and two short cone stubs at your feet.
        public static int ArcMock;

        static V2 JumpHover(Enemy e, float t, int i) => e.Disp + new V2(0f, -(e.Radius + 7f) + 1.5f * Mathf.Sin(t * 5f + i));

        /// A jagged arc from a to b into lockPts, lifted `lift` px up at its middle.
        static void LockArch(V2 a, V2 b, float lift, int n, float amp, ref uint s)
        {
            lockPts.Clear();
            V2 ctrl = (a + b) * 0.5f + new V2(0f, -lift);
            V2 nrm = (b - a).Normalized().Orthogonal();
            for (int k = 0; k <= n; k++)
            {
                float u = (float)k / n;
                V2 q = a * ((1f - u) * (1f - u)) + ctrl * (2f * (1f - u) * u) + b * (u * u);
                float j = k > 0 && k < n ? (LockRand(ref s) * 2f - 1f) * amp * Mathf.Sin(Mathf.PI * u) : 0f;
                lockPts.Add(q + nrm * j);
            }
        }

        static float ArchLift(V2 a, V2 b) => Mathf.Min(40f, 8f + (b - a).Length * 0.18f);

        static V2 ArchAt(V2 a, V2 b, float lift, float u)
        {
            V2 ctrl = (a + b) * 0.5f + new V2(0f, -lift);
            return a * ((1f - u) * (1f - u)) + ctrl * (2f * (1f - u) * u) + b * (u * u);
        }

        static Rgba StackCol(float f) => new Rgba(Mathf.Lerp(LockViolet.R, LockCyan.R, f), Mathf.Lerp(LockViolet.G, LockCyan.G, f), Mathf.Lerp(LockViolet.B, LockCyan.B, f));

        /// A floating bolt mark: a zigzag glyph `h` tall.
        void BoltGlyph(V2 c, float h, Rgba col, float a)
        {
            float w = h * 0.38f;
            V2 p0 = c + new V2(w * 0.5f, -h * 0.5f), p1 = c + new V2(-w * 0.4f, h * 0.05f), p2 = c + new V2(w * 0.4f, -h * 0.05f), p3 = c + new V2(-w * 0.5f, h * 0.5f);
            float th = Mathf.Max(1.6f, h * 0.16f);
            LockGlowDisc(c, h * 1.1f, col, 0.5f * a);
            Line(p0, p1, th * 1.9f, col.WithAlpha(0.7f * a)); Line(p1, p2, th * 1.9f, col.WithAlpha(0.7f * a)); Line(p2, p3, th * 1.9f, col.WithAlpha(0.7f * a));
            Line(p0, p1, th, Rgba.White.WithAlpha(0.95f * a)); Line(p1, p2, th, Rgba.White.WithAlpha(0.95f * a)); Line(p2, p3, th, Rgba.White.WithAlpha(0.95f * a));
        }

        void DrawArcJump(Player p, bool mine, float t)
        {
            float k = mine ? 1f : 0.5f;
            int n = p.ArcTags.Count, max = Game.ArcTagMax(p);
            float half = Game.ArcHalf(p), aim = p.Aim, fill = Mathf.Clamp01(n / (float)max);
            V2 o = p.Disp, tip = o + V2.FromAngle(aim) * (p.Def.BodyR + 12f);
            Rgba col = StackCol(fill);
            // The staff hums a little.
            LockGlowDisc(tip, 10f, LockViolet, 0.35f);
            uint ss = LockSeed(p.Id, (int)(t * 18f));
            LockJag(tip, tip + V2.FromAngle(LockRand(ref ss) * MathX.Tau) * 8f, 3, 2.5f, ref ss);
            LockBolt(0.6f, LockViolet, 0.7f, true);
            var hov = new List<V2>(n);
            var bodies = new List<Enemy>(n);
            for (int i = 0; i < n; i++)
            {
                Enemy e;
                if (!game.Enemies.TryGetValue(p.ArcTags[i], out e) || e.Hp <= 0f)
                    continue;
                hov.Add(JumpHover(e, t, i));
                bodies.Add(e);
            }
            int m = hov.Count;
            float travel = 1f;  // the jump under way (the newest tag's first 0.16 s)
            foreach (var fx in FxOf(FxKind.ArcTag))
                if (fx.Kind == FxKind.ArcTag && (int)fx.Pos2.X == p.Id && (int)fx.Radius == n - 1 && fx.T < 0.16f)
                    travel = Mathf.Min(travel, fx.T / 0.16f);
            V2 prev = m >= 2 ? hov[m - 2] : tip;

            if (ArcMock == 1)  // Spark rider
            {
                for (int i = 0; i < m; i++)
                {
                    V2 a = i == 0 ? tip : hov[i - 1], b = hov[i];
                    uint ws = LockSeed(i * 7 + p.Id, (int)(t * 12f));
                    bool newest = i == m - 1 && travel < 1f;
                    LockArch(a, b, ArchLift(a, b), Mathf.Max(6, (int)((b - a).Length / 16f)), 5f, ref ws);
                    LockBolt(newest ? 1.4f : 0.8f, newest ? LockCyan : LockViolet, newest ? k : (0.35f + 0.35f * (i + 1) / m) * k, newest);
                    if (i < m - 1)
                        LockGlowDisc(b, 8f, LockViolet, 0.5f * k);
                }
                V2 at = m == 0 ? tip + V2.FromAngle(aim) * 10f : travel < 1f ? ArchAt(prev, hov[m - 1], ArchLift(prev, hov[m - 1]), Mathf.SmoothStep(0f, 1f, travel)) : hov[m - 1];
                float r = 5f + 1.3f * n;
                LockGlowDisc(at, 18f + 3.5f * n, col, (0.55f + 0.04f * n) * k);
                uint os = LockSeed(p.Id * 3, (int)(t * 20f));
                for (int i = 0; i < 4 + n / 2; i++)
                {
                    float a = LockRand(ref os) * MathX.Tau, l = r + 5f + n + LockRand(ref os) * 6f;
                    LockJag(at + V2.FromAngle(a) * (r * 0.6f), at + V2.FromAngle(a) * l, 3, 2.5f, ref os);
                    LockBolt(0.8f, col, 0.95f * k, true);
                }
                Circle(at, r, col.WithAlpha(0.9f * k), 16);
                Circle(at, r * 0.55f, Rgba.White.WithAlpha(k), 12);
                for (int i = 0; i < n; i++)
                {
                    float a = t * 3.2f + i * MathX.Tau / Mathf.Max(1, n);
                    Circle(at + new V2(Mathf.Cos(a), Mathf.Sin(a) * 0.55f) * (r + 8f), 2.2f, col.WithAlpha(k), 6);
                }
                if (n >= max)
                    LockGlowDisc(at, 32f, Rgba.White, 0.3f + 0.15f * Mathf.Sin(t * 20f));
            }
            else if (ArcMock == 2)  // Stacked marks
            {
                for (int i = 0; i < m; i++)
                {
                    bool newest = i == m - 1 && travel < 1f;
                    float h = 13f + 2f * i, pop = newest ? Mathf.SmoothStep(0f, 1f, travel) : 1f;
                    BoltGlyph(hov[i], h * (0.4f + 0.6f * pop) * (i == m - 1 ? 1f + 0.12f * Mathf.Sin(t * 14f) : 1f), StackCol((i + 1f) / max), k);
                    for (int d = 0; d <= i && d < 12; d++)  // its place in the chain: a row of dots under the mark
                        Circle(hov[i] + new V2((d - i * 0.5f) * 4f, h * 0.5f + 5f), 1.3f, StackCol((i + 1f) / max).WithAlpha(0.9f * k), 5);
                }
                if (m > 0 && travel < 1f)  // the jump under way, and only that
                {
                    uint ws = LockSeed(m * 7 + p.Id, (int)(t * 30f));
                    V2 b = hov[m - 1];
                    LockArch(prev, b, ArchLift(prev, b), Mathf.Max(6, (int)((b - prev).Length / 14f)), 6f, ref ws);
                    LockBolt(1.6f, LockCyan, k * (1f - 0.5f * travel), true, Mathf.CeilToInt(lockPts.Count * Mathf.Clamp01(travel * 1.6f)));
                }
                if (n >= max)
                    for (int i = 0; i < m; i++)
                        LockGlowDisc(hov[i], 20f, Rgba.White, 0.25f + 0.15f * Mathf.Sin(t * 20f + i));
            }
            else  // Live chain
            {
                for (int sgn = -1; sgn <= 1; sgn += 2)
                    LockDashes(o + V2.FromAngle(aim + sgn * half) * (p.Def.BodyR + 8f), o + V2.FromAngle(aim + sgn * half) * (p.Def.BodyR + 80f), t, LockViolet.WithAlpha(0.85f * k));
                float w = 1.0f + 0.12f * n;
                for (int i = 0; i < m; i++)
                {
                    V2 a = i == 0 ? tip : bodies[i - 1].Disp, b = bodies[i].Disp;
                    bool newest = i == m - 1 && travel < 1f;
                    uint ws = LockSeed(i * 7 + p.Id, (int)(t * 22f));
                    float len = (b - a).Length;
                    LockJag(a, b, Mathf.Max(4, (int)(len / 14f)), Mathf.Min(10f, len / 7f), ref ws);
                    int grown = newest ? Mathf.CeilToInt(lockPts.Count * Mathf.Clamp01(travel * 1.6f)) : -1;
                    LockBolt(w, StackCol((i + 1f) / max), (0.6f + 0.4f * fill) * k, true, grown);
                    uint cs = LockSeed(bodies[i].Id, (int)(t * 16f));
                    for (int c = 0; c < 2; c++)
                    {
                        float an = LockRand(ref cs) * MathX.Tau, r = bodies[i].Radius + 3f;
                        LockJag(b + V2.FromAngle(an) * r, b + V2.FromAngle(an + 1f) * r, 3, 3f, ref cs);
                        LockBolt(0.8f, LockViolet, 0.9f * k, true);
                    }
                }
                if (m > 0)
                {
                    V2 head = bodies[m - 1].Disp;
                    LockGlowDisc(head, 22f + 2f * n, col, 0.7f * k);
                    Circle(head, 3f + 0.3f * n, Rgba.White.WithAlpha(k), 10);
                }
                if (n >= max)
                    LockGlowDisc(tip, 30f, Rgba.White, 0.25f + 0.15f * Mathf.Sin(t * 20f));
            }
        }

        /// A brand: a crackle round the enemy, a diamond rune on it, and the flash of being tagged.
        void DrawLockBrand(Enemy e, int i, float t)
        {
            V2 c = e.Disp;
            float r = e.Radius + 4f;
            uint s = LockSeed(e.Id * 13 + i, (int)(t * 16f));
            for (int k = 0; k < 4; k++)
            {
                float a = LockRand(ref s) * MathX.Tau;
                LockJag(c + V2.FromAngle(a) * r, c + V2.FromAngle(a + 1f) * r, 4, 4f, ref s);
                LockBolt(0.9f, LockViolet, 0.9f, true);
            }
            var rune = LockViolet.WithAlpha(0.9f);
            V2 up = c + new V2(0f, -5f), rt = c + new V2(4f, 0f), dn = c + new V2(0f, 5f), lf = c + new V2(-4f, 0f);
            Line(up, rt, 1.5f, rune); Line(rt, dn, 1.5f, rune); Line(dn, lf, 1.5f, rune); Line(lf, up, 1.5f, rune);
            foreach (var fx in FxOf(FxKind.ArcTag))
                if (fx.Kind == FxKind.ArcTag && (int)fx.Pos2.Y == e.Id && fx.T < 0.15f)
                    LockGlowDisc(c, 26f, LockViolet, 0.8f * (1f - fx.T / 0.15f));
        }

        /// A chain hop, a fizzle or a Forked Volley bolt.
        void DrawArcLockFx(Effect fx)
        {
            if (fx.Kind == FxKind.ArcLink)
                DrawLockLink(fx);
            else if (fx.Kind == FxKind.ArcFork)
                DrawLockFork(fx);
        }

        void DrawLockLink(Effect fx)
        {
            float d = fx.T;
            V2 from = fx.Pos, to = fx.Pos2;
            if (fx.Radius < 0f)  // a fizzle: nothing tagged
            {
                float f = Mathf.Clamp01(d / 0.3f);
                uint fs = LockSeed((int)from.X, (int)from.Y);
                for (int k = 0; k < 5; k++)
                {
                    float a = LockRand(ref fs) * MathX.Tau, l = 6f + 14f * f;
                    LockJag(from + V2.FromAngle(a) * (l * 0.4f), from + V2.FromAngle(a) * l, 3, 2f, ref fs);
                    LockBolt(0.7f, LockViolet, 1f - f, false);
                }
                LockGlowDisc(from, 14f, LockViolet, 0.5f * (1f - f));
                return;
            }
            float a0 = d < 0.12f ? 1f : Mathf.Max(0f, 1f - (d - 0.12f) / 0.6f);
            float len = (to - from).Length;
            uint s = LockSeed((int)fx.Radius * 31 + (int)to.X, (int)(game.AnimT * 20f) + (int)to.Y);
            LockJag(from, to, Mathf.Max(3, Mathf.RoundToInt(len / 18f)), Mathf.Min(16f, len / 6f), ref s);
            LockBolt(d < 0.12f ? 2.2f : 1.2f, LockCyan, a0, d < 0.3f);
            if (d < 0.15f)
                LockGlowDisc(to, 26f, Rgba.White, 0.7f * (1f - d / 0.15f));
            if (fx.Radius < 0.5f && d < 0.1f)
                LockGlowDisc(from, 40f, Rgba.White, 0.5f * (1f - d / 0.1f));  // the release, at the staff
            if (d < Game.ArcStun)  // the stun: violet crackle round whoever it hit (bosses aren't stunned)
                foreach (var e in game.Enemies.Values)
                {
                    if (e.Def.IsBoss || e.Hp <= 0f || e.Pos.DistanceTo(to) > e.Radius)
                        continue;
                    uint cs = LockSeed(e.Id, (int)(game.AnimT * 16f));
                    for (int k = 0; k < 2; k++)
                    {
                        float a = LockRand(ref cs) * MathX.Tau, r = e.Radius + 3f;
                        LockJag(e.Disp + V2.FromAngle(a) * r, e.Disp + V2.FromAngle(a + 1f) * r, 3, 4f, ref cs);
                        LockBolt(0.7f, LockViolet, 0.9f, true);
                    }
                    break;
                }
        }

        void DrawLockFork(Effect fx)
        {
            float d = fx.T;
            if (d > 0.4f)
                return;
            V2 from = fx.Pos, to = fx.Pos2, mid = (from + to) * 0.5f, dir = to - from;
            float len = dir.Length;
            if (len < 1f)
                return;
            V2 ctrl = mid + (dir / len).Orthogonal() * fx.Radius;
            uint s = LockSeed((int)fx.Radius + (int)to.X * 3, (int)(game.AnimT * 25f));
            lockPts.Clear();
            for (int k = 0; k <= 12; k++)
            {
                float u = k / 12f, j = k > 0 && k < 12 ? (LockRand(ref s) - 0.5f) * 8f : 0f;
                V2 q = from * ((1f - u) * (1f - u)) + ctrl * (2f * (1f - u) * u) + to * (u * u);
                lockPts.Add(q + new V2(j, j));
            }
            int grown = Mathf.CeilToInt(Mathf.Clamp01(d / 0.08f) * 12f) + 1;
            float a = d < 0.12f ? 1f : 1f - (d - 0.12f) / 0.28f;
            bool middle = Mathf.Abs(fx.Radius) < Game.ForkBend * 0.5f;
            LockBolt(1.4f, middle ? LockCyan : LockViolet, a, true, grown);
            if (d > 0.08f)
                LockGlowDisc(to, 18f, Rgba.White, 0.6f * a);
        }
    }

    public partial class ArenaApp
    {
        /// Every frame (sound on whatever Visual effects say): the lock-on chain's one-shots from the effects as they arrive, and the hum
        /// while your own draw is held.
        void TickArcLockSounds()
        {
            float now = Time.unscaledTime;
            foreach (var fx in game.Effects)
            {
                if (fx.Heard)
                    continue;
                fx.Heard = true;
                if (fx.Kind == FxKind.ArcTag)
                    sounds.PlayArcTag(now, (int)fx.Radius, (int)fx.Pos2.X == game.MyId);
                else if (fx.Kind == FxKind.ArcLink || fx.Kind == FxKind.ArcFork)
                {
                    var me = game.Me;
                    bool mine = me != null && fx.Pos.DistanceTo(me.Pos) < me.Def.BodyR + 40f;  // it left from your staff
                    if (fx.Kind == FxKind.ArcFork)
                        sounds.PlayArcFork(now, fx.Radius < -1f ? 0 : fx.Radius > 1f ? 2 : 1, mine);
                    else if (fx.Radius < 0f)
                        sounds.PlayArcFizzle(now, mine);
                    else
                        sounds.PlayArcHop(now, (int)fx.Radius, mine || fx.Radius > 0.5f);  // (later hops are far from anyone's staff: full volume)
                }
            }
            var p = game.Me;
            bool humming = p != null && p.Weapon != null && p.Weapon.Id == WeaponId.ArcLightning && p.DrawT > 0f && !p.Downed;
            sounds.SetArcHum(humming ? 1f : 0f, humming ? p.ArcTags.Count : 0);
        }
    }
}
