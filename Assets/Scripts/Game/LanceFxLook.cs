using UnityEngine;

namespace Arena
{
    /// The light of the Lance's moves in the 3D view (Docs/LanceRework.md): cold steel in the Shield stance, embers in the Rush stance. Drawn from the age of each
    /// move's own effect, where the move was begun (LanceLook.cs has the flat look, the hits and the pips; Views/Models/LanceMoves.cs the body).
    public partial class ArenaApp
    {
        static readonly Rgba LnEmber = new Rgba(1f, 0.66f, 0.28f), LnDust = new Rgba(0.62f, 0.58f, 0.52f), LnWhite = new Rgba(1f, 0.99f, 0.95f);
        static Rgba LnLight(LanceMove m) => m >= LanceMove.RunningThrust && !LanceMotion.Hooks(m) ? LnEmber : LnGlow;

        /// Everything of the Lance's in the air, from KtTrails: `glow` the additive layers, else the covering ones.
        void LnDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.LanceStep))
                if (fx.T < fx.Dur)
                    LnMoveAir(fx, LanceMoveOf(fx), glow);
            foreach (var fx in FxOf(FxKind.LanceHook))
                if (fx.T < fx.Dur)
                    LnHookAir(fx, glow);
            foreach (var fx in FxOf(FxKind.LanceImpact))
                if (fx.T < 0.34f)
                {
                    VgRing(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), fx.T, 34f, LnImp, glow);
                    VgRing(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), fx.T - 0.03f, 20f, LnImp, glow);
                }
        }

        void LnMoveAir(Effect fx, LanceMove m, bool glow)
        {
            V2 o = fx.Pos, to = fx.Pos2 - fx.Pos, dir = to.Normalized();
            float aim = to.Angle, reach = to.Length;
            Rgba col = LnLight(m);
            System.Func<float, float> since = own => fx.T - LanceMotion.At(m, own);
            game.Players.TryGetValue(LanceOwnerOf(fx), out var p);
            bool going = p != null && !p.Downed && LanceFxOf(p.Id) == fx && !p.Parrying;  // (a newer move has the lance)
            switch (m)
            {
                case LanceMove.RimJab:
                    LnStab(VgSpot(o, dir, 40f, 6f, 33f), VgSpot(o, dir, reach + 6f, 2f, 28f), since(0.13f), col, glow);
                    break;
                case LanceMove.ShieldBash:
                    LnBash(VgSpot(o, dir, 58f, -4f, 30f), aim, since(LanceMotion.BashHit), 42f, 126f, glow);
                    break;
                case LanceMove.BreachingThrust:
                    LnDrive(VgSpot(o, dir, 60f, 4f, 30f), VgSpot(o, dir, reach + 30f, 2f, 28f), since(LanceMotion.BreachHit), fx.Color.A * 100f / Game.BreachHalfWidth, col, glow);
                    VgWave(VgSpot(o, dir, 40f, 0f, 2f), since(LanceMotion.BreachHit), 62f, col, glow);
                    LnKick(o + dir * 40f, since(LanceMotion.BreachHit), 12, glow);
                    break;
                case LanceMove.RunningThrust:
                    LnStab(VgSpot(o, dir, 96f, 8f, 26f), VgSpot(o, dir, reach + 56f, 4f, 25f), since(0.17f), col, glow);
                    LnStreak(fx, m, going ? p.Disp : o, dir, glow);
                    break;
                case LanceMove.RideThrough:
                    LnStreak(fx, m, going ? p.Disp : o, dir, glow);
                    if (going)
                        LnBow(KmOf(p).Tip, aim, since(0.19f), LanceMotion.At(m, LanceMotion.RideTo - 0.19f), glow);
                    LnKick(o, since(0.14f), 8, glow);
                    LnKick(o + dir * 190f, since(0.5f), 10, glow);
                    break;
                case LanceMove.Timber:
                    LnRow(o + dir * 48f, o + dir * (reach + 26f), since(LanceMotion.TimberHit), glow);
                    VgWave(VgSpot(o, dir, 112f, 0f, 2f), since(LanceMotion.TimberHit), 54f, col, glow);
                    break;
                case LanceMove.PoleVault:
                    VgWave(VgSpot(o, dir, 126f, 4f, 2f), since(0.17f), 40f, LnGlow, glow);
                    LnKick(o + dir * 126f, since(0.17f), 7, glow);
                    VgRing(VgSpot(o, dir, 216f, 0f, 30f), since(0.66f), 40f, col, glow);
                    VgWave(VgSpot(o, dir, 216f, 0f, 2f), since(0.66f), 64f, col, glow);
                    LnKick(o + dir * 216f, since(0.66f), 9, glow);
                    if (going)
                        VgRing(new Vector3(p.Disp.X, p.Disp.Y, 34f + KmOf(p).K.Now[KtUp]), since(0.4f), 36f, col, glow);
                    break;
            }
        }

        void LnHookAir(Effect fx, bool glow)
        {
            V2 dir = (fx.Pos2 - fx.Pos).Normalized();
            const LanceMove m = LanceMove.HookHaul;
            float from = LanceMotion.At(m, LanceMotion.HookHit), to = LanceMotion.At(m, LanceMotion.HookHome);
            bool fly = LanceFlies(fx);
            V2 by = fly ? fx.Pos2 - dir * (Game.HookIn + Game.HookStand + 18f) : fx.Pos;  // (where the shield comes in)
            LnBash(VgSpot(by, dir, 54f, -4f, 30f), dir.Angle, fx.T - LanceMotion.At(m, LanceMotion.HookBash), fly ? 74f : 50f, fly ? 150f : 126f, glow);
            if (!game.Players.TryGetValue(LanceOwnerOf(fx), out var p) || p.Downed || p.Parrying || LanceFxOf(p.Id) != fx)
                return;
            VgRing(new Vector3(p.Disp.X, p.Disp.Y, 34f), fx.T - LanceMotion.At(m, 0.3f), 36f, LnGlow, glow);
            if (fly)
                LnHaulAir(fx, p, dir, fx.T - from, to - from, glow);
            if (fx.T < from || fx.T > to || !LanceHooked(fx))
                return;
            // the haul: a taut line of light down the lance to the one that's hooked
            float k = 1f - Mathf.Clamp01((fx.T - to + 0.08f) / 0.08f);
            Vector3 q = KmOf(p).Tip, h = Vector3.Lerp(new Vector3(p.Disp.X, p.Disp.Y, 27f), q, 0.12f);
            EfBegin(new V2(q.x, q.y), q.z);
            EfBar(h, q, (glow ? 10f : 2.2f) * k, (glow ? 14f : 3.4f) * k, LnGlow.WithAlpha((glow ? 0.2f : 0.5f) * k), (glow ? LnGlow : LnWhite).WithAlpha((glow ? 0.4f : 0.95f) * k));
            if (glow)
                EfPuff(new V2(q.x, q.y), q.z, 22f * k, LnGlow.WithAlpha(0.6f * k));
            EfEnd();
        }

        /// Hauled through the air by it: the point bites, rings where you go through, and your wake. `a`: s since it bit; you're there at `home`.
        void LnHaulAir(Effect fx, Player p, V2 dir, float a, float home, bool glow)
        {
            V2 side = dir.Orthogonal();
            VgRing(new Vector3(fx.Pos2.X, fx.Pos2.Y, 27f), a, 30f, LnGlow, glow);
            VgRing(new Vector3(fx.Pos2.X, fx.Pos2.Y, 27f), a - 0.04f, 18f, LnWhite, glow);
            if (a < 0f || a > home + 0.3f)
                return;
            float gone = (p.Disp - fx.Pos).Dot(dir), fade = 1f - Mathf.Clamp01((a - home) / 0.28f);
            EfBegin(p.Disp, 30f);
            for (int i = 0; i < 9; i++)  // the wake: streaks of air, longest down the middle
            {
                float q = i * MathX.Tau / 9f, r = 9f + 12f * Hash01(i * 3.7f), len = Mathf.Min(gone, (46f + 90f * Hash01(i * 7.1f)) * (0.4f + 0.6f * fade)), lag = 6f + 20f * Hash01(i * 1.9f);
                Vector3 o = new Vector3(side.X, side.Y, 0f) * (Mathf.Cos(q) * r) + new Vector3(0f, 0f, 36f + Mathf.Sin(q) * r);
                V2 head = p.Disp - dir * lag, tail = head - dir * len;
                if (len > 4f)
                    EfBar(new Vector3(tail.X, tail.Y, 0f) + o, new Vector3(head.X, head.Y, 0f) + o, 0.4f, (glow ? 9f : 3.2f) * fade, LnGlow.WithAlpha(0f), (glow ? LnGlow : LnWhite).WithAlpha((glow ? 0.35f : 0.85f) * fade));
            }
            EfEnd();
            float all = (fx.Pos2 - fx.Pos).Length - Game.HookIn - Game.HookStand - 18f;
            for (int i = 0; i < 3; i++)  // hoops, left standing where you went through them
            {
                float at = all * (0.2f + 0.27f * i), since = gone < at ? -1f : a - home * Mathf.Sqrt(0.25f + 0.27f * i), u = since / 0.3f;
                if (since < 0f || u >= 1f)
                    continue;
                V2 c = fx.Pos + dir * at;
                float r = 15f + 22f * KnUp(u), w = (glow ? 9f : 3.4f) * (1f - u) + 0.3f;
                EfBegin(c, 36f);
                Vector3 was = default(Vector3);
                for (int k = 0; k <= 22; k++)
                {
                    float q = k * MathX.Tau / 22f;
                    Vector3 to = new Vector3(c.X + side.X * Mathf.Cos(q) * r, c.Y + side.Y * Mathf.Cos(q) * r, Mathf.Max(1f, 36f + Mathf.Sin(q) * r));
                    if (k > 0)
                        EfBar(was, to, w, w, (glow ? LnGlow : LnWhite).WithAlpha((glow ? 0.35f : 0.9f) * (1f - u)), (glow ? LnGlow : LnWhite).WithAlpha((glow ? 0.35f : 0.9f) * (1f - u)));
                    was = to;
                }
                EfEnd();
            }
        }

        /// How far out of the hands the lance is while its point is in one too heavy to haul: to the point, less as you come in on it.
        static float LnFlySlide(Player p, Effect fx)
        {
            float bit = LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookHit), home = LanceMotion.At(LanceMove.HookHaul, LanceMotion.HookHome), far = (fx.Pos2 - fx.Pos).Length;
            return fx.T < bit ? LanceMotion.HookSlide(fx.T, far) : LanceMotion.HookSlide(bit, fx.Pos2.DistanceTo(p.Disp)) * (1f - Mathf.Clamp01((fx.T - home) / 0.08f));
        }

        /// A jab's light, out and gone.
        void LnStab(Vector3 from, Vector3 to, float a, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.18f)
                return;
            float fade = 1f - Mathf.Clamp01((a - 0.07f) / 0.11f);
            Vector3 q = Vector3.Lerp(from, to, KnUp(a / 0.04f));
            EfBegin(new V2(q.x, q.y), q.z);
            if (glow)
                EfBar(from, q, 4f, 18f * fade, col.WithAlpha(0f), col.WithAlpha(0.55f * fade));
            else
            {
                EfBar(from, q, 1f, 10f * fade, col.WithAlpha(0f), col.Mix(LnWhite, 0.6f).WithAlpha(0.95f * fade));
                EfBar(q, q + (q - from).normalized * 16f, 10f * fade, 0.3f, LnWhite.WithAlpha(fade), col.WithAlpha(0f));
            }
            EfEnd();
        }

        /// The shield's punch: a ring off it, and the shove thrown ahead in a fan.
        void LnBash(Vector3 at, float aim, float a, float ring, float r, bool glow)
        {
            VgRing(at, a, ring, LnGlow, glow);
            if (a < 0f || a > 0.3f)
                return;
            const float half = 0.62f;
            float u = a / 0.3f, left = 1f - u;
            V2 c = new V2(at.x, at.y) - V2.FromAngle(aim) * 16f;
            EfBegin(c, 10f);
            EfWave(c, r * (0.35f + 0.65f * KnUp(u)), (glow ? 26f : 15f) * left + 1f, (glow ? LnGlow : LnHot).WithAlpha((glow ? 0.5f : 0.9f) * left), 18, aim - half, 2f * half, 0.5f, 10f);
            EfWave(c, r * (0.2f + 0.5f * KnUp(u)), (glow ? 14f : 7f) * left + 1f, LnGlow.WithAlpha(0.7f * left), 18, aim - half, 2f * half, 0.5f, 10f);
            EfEnd();
        }

        /// The Breaching Thrust: a spearhead of light driven out along it, gone in a moment, and the air it broke.
        void LnDrive(Vector3 p, Vector3 e, float a, float wide, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.5f)
                return;
            float fade = 1f - Mathf.Clamp01((a - 0.1f) / 0.22f);
            Vector3 q = Vector3.Lerp(p, e, KnUp(a / 0.08f)), d = (e - p).normalized, s = new Vector3(-d.y, d.x, 0f).normalized;
            Rgba warm = col.Mix(LnWhite, 0.6f);
            if (fade > 0f)
            {
                for (int i = 0; i < 8; i++)
                {
                    float k0 = i / 8f, k1 = (i + 1) / 8f, w0 = (4f + 46f * k0) * fade * wide, w1 = (4f + 46f * k1) * fade * wide;
                    Vector3 a0 = Vector3.Lerp(p, q, k0), a1 = Vector3.Lerp(p, q, k1);
                    EfBegin(new V2(a1.x, a1.y), a1.z);
                    if (glow)
                        EfBar(a0, a1, w0, w1, col.WithAlpha(0.3f * k0 * fade), col.WithAlpha(0.3f * k1 * fade));
                    else
                    {
                        EfBar(a0, a1, w0 * 0.72f, w1 * 0.72f, col.WithAlpha(0.42f * k0 * fade), col.WithAlpha(0.42f * k1 * fade));
                        EfBar(a0, a1, w0 * 0.24f, w1 * 0.24f, LnWhite.WithAlpha(0.95f * k0 * fade), LnWhite.WithAlpha(0.95f * k1 * fade));
                    }
                    EfEnd();
                }
                EfBegin(new V2(q.x, q.y), q.z);
                if (glow)
                    EfPuff(new V2(q.x, q.y), q.z, 26f * fade, col.WithAlpha(0.6f * fade));
                else
                {
                    EfBar(q, q + d * 42f, 36f * fade, 0.3f, warm.WithAlpha(0.9f * fade), col.WithAlpha(0f));
                    EfBar(q, q + d * 34f, 12f * fade, 0.3f, LnWhite.WithAlpha(fade), LnWhite.WithAlpha(0.2f * fade));
                }
                EfEnd();
            }
            if (glow)
                return;
            for (int k = 0; k < 3; k++)
            {
                float v = (a - 0.02f - 0.03f * k) / 0.34f, rr = 12f + 30f * KnUp(v);
                if (v < 0f || v >= 1f)
                    continue;
                Vector3 m = Vector3.Lerp(p, e, 0.28f + 0.3f * k), was = Vector3.zero;
                EfBegin(new V2(m.x, m.y), m.z);
                for (int j = 0; j <= 20; j++)
                {
                    float g = j * MathX.Tau / 20f;
                    Vector3 n = m + s * (Mathf.Cos(g) * rr) + new Vector3(0f, 0f, Mathf.Max(1f - m.z, Mathf.Sin(g) * rr));
                    if (j > 0)
                        EfBar(was, n, 2.8f * (1f - v), 2.8f * (1f - v), warm.WithAlpha(1f - v), warm.WithAlpha(1f - v));
                    was = n;
                }
                EfEnd();
            }
        }

        /// The light a knight leaves running: three lines back along the way they have come.
        void LnStreak(Effect fx, LanceMove m, V2 at, V2 dir, bool glow)
        {
            float a = fx.T - LanceMotion.MoveFrom(m), run = LanceMotion.MoveTime(m), left = Mathf.Clamp01(a / 0.06f) * (1f - Mathf.Clamp01((a - run) / 0.12f));
            if (a < 0f || left <= 0.02f)
                return;
            float back = Mathf.Min(Mathf.Min(a, run) * LanceMotion.Of(m).Fwd / run, 95f) * left;
            for (int k = -1; k <= 1; k++)
                for (int i = 1; i <= 6; i++)
                {
                    float fade = (1f - i / 7f) * left, z = 18f + 13f * Mathf.Abs(k);
                    Vector3 p = VgSpot(at, dir, -8f - back * i / 6f, 9f * k, z), q = VgSpot(at, dir, -8f - back * (i - 1) / 6f, 9f * k, z);
                    Rgba c = (k == 0 ? LnWhite : LnEmber).WithAlpha((glow ? 0.3f : 0.75f) * fade);
                    float w = (glow ? 9f : 3.4f) * fade;
                    EfBegin(new V2(q.x, q.y), q.z);
                    EfBar(p, q, w, w, c, c);
                    EfEnd();
                }
        }

        /// The air pushed aside by the couched point, for `lasts` s.
        void LnBow(Vector3 w, float aim, float a, float lasts, bool glow)
        {
            float k = Mathf.Clamp01(a / 0.05f) * (1f - Mathf.Clamp01((a - lasts) / 0.08f));
            if (a < 0f || k <= 0.02f)
                return;
            V2 dir = V2.FromAngle(aim), c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            for (int side = -1; side <= 1; side += 2)
                for (int j = 0; j < 3; j++)
                {
                    Vector3 was = VgSpot(c, dir, 12f - 15f * j, 0f, w.z);
                    for (int i = 1; i <= 7; i++)
                    {
                        float u = i / 7f, f = (1f - u) * k * (1f - 0.28f * j);
                        Vector3 q = VgSpot(c, dir, 12f - 15f * j - 74f * u * (1f - 0.15f * j), side * (34f - 7f * j) * Mathf.Sqrt(u), w.z);
                        EfBar(was, q, (glow ? 15f : 5.5f) * f, (glow ? 13f : 4.5f) * f, (j == 0 ? LnWhite : LnEmber).WithAlpha((glow ? 0.35f : 0.95f) * f), LnEmber.WithAlpha((glow ? 0.3f : 0.8f) * f));
                        was = q;
                    }
                }
            if (glow)
                EfPuff(c, w.z, 30f * k, LnEmber.WithAlpha(0.6f * k));
            EfEnd();
        }

        /// What bursts up out of the floor along the line the lance was felled on.
        void LnRow(V2 a, V2 b, float age, bool glow)
        {
            const int n = 13;
            V2 d = (b - a).Normalized(), s = new V2(-d.Y, d.X);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, v = (age - 0.1f * u) / 0.5f, left = 1f - v;
                if (v < 0f || v > 1f)
                    continue;
                V2 c = V2.Lerp(a, b, u) + s * (8f * EfNoise(i * 11));
                float high = (34f + 26f * Mathf.Abs(EfNoise(i * 5))) * Mathf.Sin(MathX.Pi * Mathf.Min(1f, v * 1.15f));
                Vector3 foot = new Vector3(c.X, c.Y, 1f);
                EfBegin(c, 12f);
                if (glow)
                    EfBar(foot, foot + new Vector3(0f, 0f, high * 1.1f), 26f * left, 8f * left, LnEmber.WithAlpha(0.45f * left), LnEmber.WithAlpha(0f));
                else
                {
                    EfBar(foot, foot + new Vector3(0f, 6f * EfNoise(i), high), 11f * left + 1f, 0.6f, LnEmber.Mix(LnWhite, 0.6f).WithAlpha(left), LnEmber.WithAlpha(0f));
                    EfPuff(c, 6f + 16f * v, 8f + 9f * v, LnDust.WithAlpha(0.35f * left));
                    for (int k = -1; k <= 1; k += 2)
                        EfBall(c + s * (k * 30f * v), 3f + 90f * v * left + 5f * (k + 1), 2.6f * left, LnDust.WithAlpha(left), 5);
                }
                EfEnd();
            }
        }

        /// Dust kicked up off the floor.
        void LnKick(V2 c, float a, int n, bool glow)
        {
            if (glow || a < 0f || a > 0.6f)
                return;
            float u = a / 0.6f;
            EfBegin(c, 5f);
            for (int i = 0; i < n; i++)
                EfPuff(c + V2.FromAngle(i * MathX.Tau / n + 0.5f * EfNoise(i * 5 + n)) * ((16f + 30f * Mathf.Abs(EfNoise(i * 3))) * KnUp(u)), 4f + 16f * u, 6f + 10f * u, LnDust.WithAlpha(0.34f * (1f - u)));
            EfEnd();
        }

        /// The floor split along the line Timber was felled on, under everyone (next to DrawHammerFloor).
        void DrawLanceFloor()
        {
            if (!fxOn)
                return;
            foreach (var fx in FxOf(FxKind.LanceStep))
            {
                float age = fx.T - LanceMotion.At(LanceMove.Timber, LanceMotion.TimberHit), cool = Mathf.Clamp01((fx.Dur - fx.T) / 0.4f);
                if (fx.T >= fx.Dur || age < 0f || LanceMoveOf(fx) != LanceMove.Timber)
                    continue;
                V2 d = (fx.Pos2 - fx.Pos).Normalized(), s = new V2(-d.Y, d.X), a = fx.Pos + d * 48f, was = a;
                float len = (fx.Pos2 - fx.Pos).Length - 22f, aim = d.Angle;
                const int n = 18;
                for (int i = 1; i <= n && (float)i / n <= Mathf.Clamp01(age / 0.12f); i++)
                {
                    float thin = 1f - 0.5f * i / n;
                    V2 p = a + d * (len * i / n) + s * (7f * EfNoise(i * 7));
                    Line(was, p, 7f * thin, new Rgba(0.03f, 0.03f, 0.05f, 0.9f * cool));
                    if (age < 0.8f)
                        Line(was, p, 3.4f * thin, LnEmber.WithAlpha(1f - age / 0.8f));
                    if (i % 2 == 0)
                    {
                        V2 e = p + V2.FromAngle(aim + (i % 4 == 0 ? 1f : -1f) * (0.8f + 0.3f * EfNoise(i))) * (22f + 12f * EfNoise(i * 3));
                        Line(p, e, 3f, new Rgba(0.03f, 0.03f, 0.05f, 0.85f * cool));
                        if (age < 0.5f)
                            Line(p, e, 1.4f, LnEmber.WithAlpha(1f - age / 0.5f));
                    }
                    was = p;
                }
            }
        }

        /// How high one on the Hoist's point is (LiftOf).
        float LnLift(Enemy e)
        {
            foreach (var fx in FxOf(FxKind.LanceHoist))
                if (fx.T < fx.Dur && Mathf.RoundToInt(fx.Pos2.X) == e.Id)
                    return LanceMotion.HoistAt(fx.T + LanceMotion.At(LanceMove.Hoist, LanceMotion.HoistCatch)).Y;
            return 0f;
        }
    }
}
