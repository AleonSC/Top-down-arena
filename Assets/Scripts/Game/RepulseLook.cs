using System;
using UnityEngine;

namespace Arena
{
    /// The Repulsion Cannon as a cannon blast (Docs/Mockups/repulsion-cannon.html, look D), with Visual effects on: smoke
    /// billowing through the cone, a crisp shock ring and sparks (no muzzle flash), and your own shot's quick pan of the view (Juice.cs).
    /// In the 3D view it is a blast with a height of its own (DrawRepulseBlast3D); its light is in LightingLook.cs.
    /// Also the Undertow (Alt pull) current and its meter. Drawing only; the cone, shove, orbs and pull are in Repulsion.cs.
    public partial class ArenaApp
    {
        /// FxKind.Repulse. f is how far through the effect's life it is (Game.RepulseFxTime).
        void DrawRepulseBlast(Effect fx, float f)
        {
            V2 c = fx.Pos, mid = fx.Pos2 - fx.Pos;
            float aim = mid.Angle, reach = mid.Length, half = fx.Radius;
            float t = f * Game.RepulseFxTime;  // seconds since the shot
            if (Ef3D)
            {
                DrawRepulseBlast3D(c, aim, reach, half, t, fx.Color);
                return;
            }
            uint seed = (uint)((int)fx.Pos.X * 73856093 ^ (int)fx.Pos.Y * 19349663 ^ (int)(aim * 1000f) * 83492791) | 1u;
            Func<float> rnd = () => { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFFFF) / 16777216f; };
            var smoke = new Rgba(0.8f, 0.92f, 0.98f);
            // Smoke: soft puffs thrown out through the cone, growing as they thin.
            for (int i = 0; i < 26; i++)
            {
                float a = aim + (rnd() * 2f - 1f) * half * 0.92f, sp = 0.6f + rnd() * 0.55f, born = rnd() * 0.06f, life = 0.4f + rnd() * 0.2f, size = rnd();
                float u = (t - born) / life;
                if (u <= 0f || u >= 1f)
                    continue;
                float d = 14f + (reach - 40f) * (1f - Mathf.Pow(1f - u, 3f)) * sp, rad = 12f + 22f * u + 8f * size, al = 0.3f * (1f - u);
                V2 at = c + V2.FromAngle(a) * d;
                Circle(at, rad, smoke.WithAlpha(al * 0.35f), 14);  // soft: three stacked discs
                Circle(at, rad * 0.7f, smoke.WithAlpha(al * 0.4f), 14);
                Circle(at, rad * 0.4f, smoke.WithAlpha(al * 0.5f), 12);
            }
            // The shock ring: thin and crisp.
            float g = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.16f), 3f), ringFade = 1f - Mathf.Clamp01((t - 0.1f) / 0.2f);
            if (ringFade > 0f)
            {
                float rr = 24f + (reach - 24f) * g;
                Arc(c, rr, 9f, fx.Color.WithAlpha(0.22f * ringFade), 16, aim - half, 2f * half);
                Arc(c, rr, 3f, new Rgba(0.92f, 0.99f, 1f, 0.9f * ringFade), 16, aim - half, 2f * half);
            }
            // Sparks, with trails.
            for (int i = 0; i < 20; i++)
            {
                float a = aim + (rnd() * 2f - 1f) * half, sp = 0.5f + rnd() * 0.5f, u = t / (0.2f + rnd() * 0.15f), tail = 16f + 16f * rnd();
                if (u >= 1f)
                    continue;
                float d = 20f + (reach + 10f) * (1f - Mathf.Pow(1f - u, 3f)) * sp;
                Line(c + V2.FromAngle(a) * Mathf.Max(0f, d - tail), c + V2.FromAngle(a) * d, 1.6f, Rgba.White.WithAlpha(1f - u));
            }
        }

        const float RepulseTall = 0.27f;  // the 3D blast's height over the gun, over how far out it is (~85 px tall at the end of its reach)

        /// The blast in the 3D view: a wall of air bursts out of the gun's bell and swells as it goes, its foot sweeping exactly the floor the cone hits,
        /// two rings chasing it; behind it smoke rolls at every height, grit is torn off the floor and sparks fly up and drop.
        void DrawRepulseBlast3D(V2 c, float aim, float reach, float half, float t, Rgba col)
        {
            V2 dir = V2.FromAngle(aim), right = new V2(-dir.Y, dir.X);
            float along = 34f, across = 0f, gz = PvShotLift, near = 200f;
            foreach (var p in game.Players.Values)  // (the effect doesn't say whose it is: the nearest cannon's bell)
            {
                GunTip k;
                float d = p.Disp.DistanceTo(c);
                if (d >= near || p.Weapon == null || p.Weapon.Id != WeaponId.RepulsionCannon || gunGame != game || !gunTips.TryGetValue(p.Id * 2 + 1, out k) || k.Gun != p.Weapon.Id)
                    continue;
                near = d; along = k.Along; across = k.Across; gz = k.Z;
            }
            V2 off = right * across;  // the bell is held to the right: the blast eases over to the cone's own middle
            uint seed = (uint)((int)c.X * 73856093 ^ (int)c.Y * 19349663 ^ (int)(aim * 1000f) * 83492791) | 1u;
            var pale = new Rgba(0.92f, 0.99f, 1f);
            int few = fxReduced ? 2 : 1;

            // The light it throws on the floor.
            float wash = 1f - Mathf.Clamp01(t / 0.2f);
            if (wash > 0f)
            {
                EfDown();
                FanGradient(c, RepulseOut(t, along, reach), col.WithAlpha(0.05f * wash), col.WithAlpha(0.3f * wash), 20, aim - half, 2f * half);
                EfUp();
            }

            // Smoke, thrown out at every height, swelling and rising as it thins.
            for (int i = 0; i < 30; i++)
            {
                float side = XorRand(ref seed) * 2f - 1f, up = XorRand(ref seed), sp = 0.45f + XorRand(ref seed) * 0.6f, born = XorRand(ref seed) * 0.07f, life = 0.36f + XorRand(ref seed) * 0.17f, size = XorRand(ref seed);
                float u = (t - born) / life;
                if (i % few != 0 || u <= 0f || u >= 1f)
                    continue;
                float d = along + (reach - 30f - along) * EaseOut3(u) * sp, rad = 7f + 17f * EaseOut3(u) + 8f * size * u;
                float z = Mathf.Max(rad * 0.55f, gz + (up * 1.3f - 0.4f) * RepulseTall * d + 16f * u * u);
                EfPuff(RepulseAt(c, off, aim + side * half * 0.85f, d), z, rad, new Rgba(0.7f + 0.12f * up, 0.84f + 0.08f * up, 0.92f + 0.05f * up, 0.27f * (1f - u) * Mathf.Min(1f, u * 8f)));
            }

            // Grit torn off the floor as the wall passes over it.
            for (int i = 0; i < 18; i++)
            {
                float a = aim + (XorRand(ref seed) * 2f - 1f) * half * 0.95f, far = 0.25f + 0.65f * XorRand(ref seed), hop = 14f + 26f * XorRand(ref seed), size = 2f + 2.4f * XorRand(ref seed), spin = XorRand(ref seed) * 6f;
                float u = (t - 0.1f * far) / 0.4f;
                if (i % few != 0 || u <= 0f || u >= 1f)
                    continue;
                V2 at = RepulseAt(c, off, a, reach * far + 46f * EaseOut3(u));
                EfDown();
                Circle(at, size * 1.1f, new Rgba(0f, 0f, 0f, 0.3f * (1f - u)), 6);
                EfUp();
                EfShard(EfV(at, EfArcUp(u, 1f, hop)), size, spin + u * 9f, new Rgba(0.5f, 0.62f, 0.68f, Mathf.Min(1f, 3f * (1f - u))), 0.6f, 0.4f);
            }

            // The wall itself, and the rings after it.
            float fade = 1f - Mathf.Clamp01((t - 0.09f) / 0.2f);
            if (fade > 0f)
                RepulseWall(c, off, aim, half, RepulseOut(t, along, reach), gz, col, pale, fade);
            for (int k = 1; k <= 2; k++)
            {
                float s = t - 0.045f * k, on = 1f - Mathf.Clamp01((s - 0.03f) / 0.16f);
                if (s > 0f && on > 0f)
                    RepulseRing(c, off, aim, half * 0.92f, RepulseOut(s, along, reach * (1f - 0.17f * k)), gz, 3.4f - 0.7f * k, col.Mix(Rgba.White, 0.35f).WithAlpha((0.75f - 0.2f * k) * on));
            }

            // Sparks: out of the bell every way the cone goes, up and down too, falling as they die.
            for (int i = 0; i < 22; i++)
            {
                float a = aim + (XorRand(ref seed) * 2f - 1f) * half, climb = XorRand(ref seed) * 1.2f - 0.2f, sp = 0.5f + XorRand(ref seed) * 0.5f, life = 0.2f + XorRand(ref seed) * 0.17f;
                float u = t / life, v = u - 0.16f;
                if (i % few != 0 || u >= 1f)
                    continue;
                EfStick(RepulseSpark(c, off, a, along, reach * sp, climb, gz, Mathf.Max(0f, v)), RepulseSpark(c, off, a, along, reach * sp, climb, gz, u), 0.6f, 2.2f, col.WithAlpha(0.2f * (1f - u)), pale.WithAlpha(1f - u * u));
            }
        }

        /// How far out the front is `t` seconds after the shot.
        static float RepulseOut(float t, float from, float reach) => from + (reach - from) * EaseOut3(Mathf.Clamp01(t / 0.16f));

        /// `d` px out at angle `a`: from the bell (`off` to the side of the body) over to the cone the hit is.
        static V2 RepulseAt(V2 c, V2 off, float a, float d) => c + V2.FromAngle(a) * d + off * Mathf.Max(0f, 1f - d / 150f);

        static Vector3 RepulseSpark(V2 c, V2 off, float a, float from, float far, float climb, float gz, float u)
        {
            float d = from + (far - from) * EaseOut3(u);
            return EfV(RepulseAt(c, off, a, d), Mathf.Max(1f, gz + climb * RepulseTall * d - 34f * u * u));
        }

        /// A spot on the front `rr` px out: `x` across it (-1 to 1), `v` from its foot (0) to its top (1). A lens of air: closed at both sides, cut off by
        /// the floor, its top hanging back.
        Vector3 RepulseSkin(V2 c, V2 off, float aim, float half, float rr, float gz, float x, float v)
        {
            float tall = 5f + RepulseTall * rr, s = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)), lo = Mathf.Max(0.5f, gz - tall * s), z = Mathf.Lerp(lo, gz + tall * s, v), k = (z - gz) / tall;
            return EfV(RepulseAt(c, off, aim + x * half, rr * (1f - 0.07f * k * k)), z);
        }

        void RepulseWall(V2 c, V2 off, float aim, float half, float rr, float gz, Rgba col, Rgba pale, float fade)
        {
            const int cols = 22, rows = 5;
            for (int i = 0; i < cols; i++)
            {
                float x0 = -Mathf.Cos(MathX.Pi * i / cols), x1 = -Mathf.Cos(MathX.Pi * (i + 1) / cols);  // (closer together at its sides, where it curves in)
                Vector3 mid = RepulseSkin(c, off, aim, half, rr, gz, (x0 + x1) * 0.5f, 0f);
                EfSolidAt(new V2(mid.x, mid.y));
                Vector3 p = EfCam(RepulseSkin(c, off, aim, half, rr, gz, x0, 0f)), q = EfCam(RepulseSkin(c, off, aim, half, rr, gz, x1, 0f));
                Color a0 = RepulseInk(x0, 0f, col, pale, fade), b0 = RepulseInk(x1, 0f, col, pale, fade);
                for (int j = 1; j <= rows; j++)
                {
                    float v = (float)j / rows;
                    Vector3 r = EfCam(RepulseSkin(c, off, aim, half, rr, gz, x0, v)), s = EfCam(RepulseSkin(c, off, aim, half, rr, gz, x1, v));
                    Color a1 = RepulseInk(x0, v, col, pale, fade), b1 = RepulseInk(x1, v, col, pale, fade);
                    EfQuadCam(p, q, s, r, a0, b0, b1, a1);
                    p = r; q = s; a0 = a1; b0 = b1;
                }
                EfSolidDone();
            }
            RepulseRing(c, off, aim, half, rr, gz, 7f, col.WithAlpha(0.2f * fade));  // (a glow round the crisp edge)
            RepulseRing(c, off, aim, half, rr, gz, 2.4f, pale.WithAlpha(0.9f * fade));
        }

        /// The wall's colour: clear in its middle, thick toward its edges.
        static Color RepulseInk(float x, float v, Rgba col, Rgba pale, float fade)
        {
            float w = v * 2f - 1f, e = Mathf.Clamp01(Mathf.Max(x * x, w * w));
            return EfInk(col.Mix(pale, 0.5f * e).WithAlpha((0.1f + 0.42f * e * e) * fade));
        }

        /// The outline of a front `rr` px out: up over its top and back along its foot.
        void RepulseRing(V2 c, V2 off, float aim, float half, float rr, float gz, float w, Rgba ink)
        {
            const int n = 22;
            for (int e = 0; e <= 1; e++)
            {
                Vector3 p = RepulseSkin(c, off, aim, half, rr, gz, -1f, e);
                for (int i = 1; i <= n; i++)
                {
                    Vector3 q = RepulseSkin(c, off, aim, half, rr, gz, -Mathf.Cos(MathX.Pi * i / n), e);
                    EfStick(p, q, w, w, ink, ink);
                    p = q;
                }
            }
        }

        static readonly Rgba PullViolet = new Rgba(0.77f, 0.61f, 1f), PullDeep = new Rgba(0.62f, 0.4f, 1f), PullPale = new Rgba(0.94f, 0.89f, 1f);

        /// The Undertow (Repulsion.cs; Docs/Mockups/repulsion-pull.html, option B): while the pull is held, a violet current
        /// fills its cone, flow lines crawl in toward the muzzle, the muzzle throbs, and every enemy caught gets a violet rim.
        void DrawRepelPull(Player p)
        {
            if (!fxOn || p.Downed || !p.RepelPull)
                return;
            float t = Time.unscaledTime, reach = game.RepelPullReachOf(p), half = game.RepelPullHalfOf(p), aim = p.Aim;
            V2 c = p.Disp, muzzle = c + V2.FromAngle(aim) * (p.Def.BodyR + 12f);
            FanGradient(c, reach, PullViolet.WithAlpha(0.16f), PullViolet.WithAlpha(0.03f), 20, aim - half, 2f * half);
            Arc(c, reach, 1.6f, PullViolet.WithAlpha(0.45f), 24, aim - half, 2f * half);
            IndCone(c, aim, half, 34f, reach, 16f, PullViolet.WithAlpha(0.3f));  // (the 3D view: its edges standing, the lines in the air)
            float gz = 0f;
            if (Ef3D)
                GunTipOf(p, 1, out muzzle, out gz);
            if (Ef3D && gz <= 0f)
            {
                muzzle = c + V2.FromAngle(aim) * (p.Def.BodyR + 12f);
                gz = PvShotLift;
            }
            for (int i = 0; i < 14; i++)  // flow lines: three dashes a lane, crawling inward and swaying
            {
                float lane = (i / 13f - 0.5f) * 2f * half * 0.9f;
                for (int j = 0; j < 3; j++)
                {
                    float u = (t * 1.4f + j / 3f + i * 0.13f) % 1f, d = reach * (1f - u) + 28f;
                    float a1 = aim + lane + Mathf.Sin(u * 6f + i) * 0.08f, a2 = aim + lane + Mathf.Sin((u + 0.06f) * 6f + i) * 0.08f;
                    if (Ef3D)  // (sucked in from all heights to the gun's mouth)
                    {
                        Rgba flow = PullViolet.WithAlpha(0.7f * Mathf.Sin(MathX.Pi * u));
                        float far = gz + 14f * Mathf.Sin(i * 2.4f), e0 = Mathf.Max(24f, d - 26f);
                        EfStick(EfV(c + V2.FromAngle(a1) * d, Mathf.Lerp(gz, far, d / reach)), EfV(c + V2.FromAngle(a2) * e0, Mathf.Lerp(gz, far, e0 / reach)), 2.6f, 1.2f, flow, flow);
                    }
                    else
                        Line(c + V2.FromAngle(a1) * d, c + V2.FromAngle(a2) * Mathf.Max(24f, d - 26f), 2f, PullViolet.WithAlpha(0.7f * Mathf.Sin(MathX.Pi * u)));
                }
            }
            float throb = 0.7f + 0.3f * Mathf.Sin(t * 20f);
            if (Ef3D)
            {
                EfPuff(muzzle, gz, 14f, PullViolet.WithAlpha(0.35f * throb));
                EfBall(muzzle, gz, 5f, PullPale.WithAlpha(0.8f * throb), 10);
            }
            else
            {
                Circle(muzzle, 14f, PullViolet.WithAlpha(0.3f * throb), 14);
                Circle(muzzle, 6f, PullPale.WithAlpha(0.7f * throb), 10);
            }
            foreach (var e in game.Enemies.Values)  // the caught
            {
                if (e.Hp <= 0f || e.Def.IsBoss || e.Def.Heavy)
                    continue;
                V2 rel = e.Disp - c;
                float d = rel.Length;
                if (d < 1f || d - e.Radius > reach)
                    continue;
                float off = Mathf.Abs(MathX.WrapPi(rel.Angle - aim));
                if (off > half + (float)Math.Asin(Math.Min(1f, e.Radius / d)))
                    continue;
                if (Ef3D)
                    IndHold(e.Disp, e.Radius + 5f, 2f, PullViolet.WithAlpha(0.8f), 8, -t * 3f, 3, 1.3f);
                else
                    Arc(e.Disp, e.Radius + 4f, 2f, PullViolet.WithAlpha(0.8f), 18);
            }
        }

        /// The Undertow meter: a curved gauge behind you, violet as it fills, with a notch where a pull can start; it glows
        /// when full and drains as you pull.
        void DrawRepelMeter(Player p)
        {
            if (!fxOn || p.Downed || p.RepelMeter == 0 && !p.RepelPull)
                return;
            float fill = Mathf.Clamp01(p.RepelMeter / Game.RepelMeterMax);
            bool ready = p.RepelMeter >= Game.RepelPullMin, full = p.RepelMeter >= Game.RepelMeterMax;
            IndGauge(p, fill, PullViolet.WithAlpha(0.16f), ready ? PullDeep : PullDeep.WithAlpha(0.45f), full || p.RepelPull ? fill : 0f,
                PullViolet.WithAlpha(0.18f + 0.1f * Mathf.Sin(Time.unscaledTime * 7f)), Game.RepelPullMin / (float)Game.RepelMeterMax, PullPale.WithAlpha(0.6f));
        }
}
}
