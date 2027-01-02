using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Arc Lightning's lock-on chain (Core/ArcLightning.cs has the rules).
    ///   Holding: the spark rider (the "Arc Lightning: jumping shock" pick page): no cone on screen; a floating shock jumps to each
    ///     enemy as it's tagged and rides over the newest, growing a pip a stack, a faint trail behind it the release's path.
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

        /// The spark rider: no cone on screen. A floating shock rides over the last enemy tagged, growing a pip a stack and turning
        /// violet to cyan; each new tag it jumps there on a low arc, and a faint trail behind it is the path the release will run.
        void DrawArcLockCharge(Player p, bool mine, float t)
        {
            float k = mine ? 1f : 0.5f;  // an ally's is quieter
            int n = p.ArcTags.Count, max = Game.ArcTagMax(p);
            float aim = p.Aim, fill = Mathf.Clamp01(n / (float)max);
            V2 tip = p.Disp + V2.FromAngle(aim) * (p.Def.BodyR + 12f);
            Rgba col = StackCol(fill);
            // The staff hums; the shock is out on the enemies.
            LockGlowDisc(tip, 10f, LockViolet, 0.35f);
            uint ss = LockSeed(p.Id, (int)(t * 18f));
            LockJag(tip, tip + V2.FromAngle(LockRand(ref ss) * MathX.Tau) * 8f, 3, 2.5f, ref ss);
            LockBolt(0.6f, LockViolet, 0.7f, true);
            riderHov.Clear();
            for (int i = 0; i < n; i++)
            {
                Enemy e;
                if (game.Enemies.TryGetValue(p.ArcTags[i], out e) && e.Hp > 0f)
                    riderHov.Add(e.Disp + new V2(0f, -(e.Radius + 7f) + 1.5f * Mathf.Sin(t * 5f + i)));
            }
            int m = riderHov.Count;
            float travel = 1f;  // the jump under way (the newest tag's first RiderJump s)
            foreach (var fx in FxOf(FxKind.ArcTag))
                if (fx.Kind == FxKind.ArcTag && (int)fx.Pos2.X == p.Id && (int)fx.Radius == n - 1 && fx.T < RiderJump)
                    travel = Mathf.Min(travel, fx.T / RiderJump);
            // The trail: staff to the first, then hop to hop; the jump under way bright cyan.
            for (int i = 0; i < m; i++)
            {
                V2 a = i == 0 ? tip : riderHov[i - 1], b = riderHov[i];
                uint ws = LockSeed(i * 7 + p.Id, (int)(t * 12f));
                bool newest = i == m - 1 && travel < 1f;
                LockArch(a, b, ArchLift(a, b), Mathf.Max(6, (int)((b - a).Length / 16f)), 5f, ref ws);
                LockBolt(newest ? 1.4f : 0.8f, newest ? LockCyan : LockViolet, newest ? k : (0.35f + 0.35f * (i + 1) / m) * k, newest);
                if (i < m - 1)
                    LockGlowDisc(b, 8f, LockViolet, 0.5f * k);  // the spark it left behind
            }
            // The shock: at the staff until the first tag, then riding the chain.
            V2 prev = m >= 2 ? riderHov[m - 2] : tip;
            V2 at = m == 0 ? tip + V2.FromAngle(aim) * 10f
                : travel < 1f ? ArchAt(prev, riderHov[m - 1], ArchLift(prev, riderHov[m - 1]), Mathf.SmoothStep(0f, 1f, travel))
                : riderHov[m - 1];
            float r = 5f + 1.3f * n;
            LockGlowDisc(at, 18f + 3.5f * n, col, (0.55f + 0.04f * n) * k);
            uint os = LockSeed(p.Id * 3, (int)(t * 20f));
            for (int i = 0; i < 4 + n / 2; i++)  // its crackle
            {
                float a = LockRand(ref os) * MathX.Tau, l = r + 5f + n + LockRand(ref os) * 6f;
                LockJag(at + V2.FromAngle(a) * (r * 0.6f), at + V2.FromAngle(a) * l, 3, 2.5f, ref os);
                LockBolt(0.8f, col, 0.95f * k, true);
            }
            Circle(at, r, col.WithAlpha(0.9f * k), 16);
            Circle(at, r * 0.55f, Rgba.White.WithAlpha(k), 12);
            for (int i = 0; i < n; i++)  // a pip per stack, orbiting
            {
                float a = t * 3.2f + i * MathX.Tau / Mathf.Max(1, n);
                Circle(at + new V2(Mathf.Cos(a), Mathf.Sin(a) * 0.55f) * (r + 8f), 2.2f, col.WithAlpha(k), 6);
            }
            if (mine && n >= max)
                LockGlowDisc(at, 32f, Rgba.White, 0.3f + 0.15f * Mathf.Sin(t * 20f));  // full: it flickers white
        }

        const float RiderJump = 0.16f;  // how long the shock takes to jump to a new tag
        static readonly List<V2> riderHov = new List<V2>(16);

        /// A jagged arc from a to b into lockPts, lifted `lift` px up at its middle.
        static void LockArch(V2 a, V2 b, float lift, int n, float amp, ref uint s)
        {
            lockPts.Clear();
            V2 nrm = (b - a).Normalized().Orthogonal();
            for (int k = 0; k <= n; k++)
            {
                float u = (float)k / n;
                float j = k > 0 && k < n ? (LockRand(ref s) * 2f - 1f) * amp * Mathf.Sin(Mathf.PI * u) : 0f;
                lockPts.Add(ArchAt(a, b, lift, u) + nrm * j);
            }
        }

        static float ArchLift(V2 a, V2 b) => Mathf.Min(40f, 8f + (b - a).Length * 0.18f);

        static V2 ArchAt(V2 a, V2 b, float lift, float u)
        {
            V2 ctrl = (a + b) * 0.5f + new V2(0f, -lift);
            return a * ((1f - u) * (1f - u)) + ctrl * (2f * (1f - u) * u) + b * (u * u);
        }

        static Rgba StackCol(float f) => new Rgba(Mathf.Lerp(LockViolet.R, LockCyan.R, f), Mathf.Lerp(LockViolet.G, LockCyan.G, f), Mathf.Lerp(LockViolet.B, LockCyan.B, f));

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
