using System;
using UnityEngine;

namespace Arena
{
    /// The Repulsion Cannon as a cannon blast (Docs/Mockups/repulsion-cannon.html, look D), with Visual effects on: smoke
    /// billowing through the cone, a crisp shock ring and sparks (no muzzle flash), and your own shot's quick pan of the view (Juice.cs).
    /// Also the Undertow (Alt pull) current and its meter. Drawing only; the cone, shove, orbs and pull are in Repulsion.cs.
    public partial class ArenaApp
    {
        /// FxKind.Repulse. f is how far through the effect's life it is (Game.RepulseFxTime).
        void DrawRepulseBlast(Effect fx, float f)
        {
            V2 c = fx.Pos, mid = fx.Pos2 - fx.Pos;
            float aim = mid.Angle, reach = mid.Length, half = fx.Radius;
            float t = f * Game.RepulseFxTime;  // seconds since the shot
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
