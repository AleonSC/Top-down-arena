using System;
using UnityEngine;

namespace Arena
{
    /// The ball weapons' Alt, the Lob (Core/BallLob.cs; Docs/FireballThrow.md, "Cursor"):
    ///   aiming   a dashed circle running out as you hold, how far you can throw; the burst's size at your cursor, a ghost of the
    ///            ball bobbing over it under a thin dome, darts running up the arc to it; the ball held up over your shoulder
    ///   flying   (ZoneKind.BallLob) the ball over its arc, trailing two twined strands, a ring closing on the spot below
    ///   landing  (DrawBallBlast; a charged ball's own burst too) fire rolling up into smoke in a ring of flames, a crown of
    ///            water, or crystals of rock breaking up out of the floor
    public partial class ArenaApp
    {
        /// Your Lob while you hold Alt.
        void DrawLobAim(Player p, float t)
        {
            byte kind = Game.BallShotOf(p.Weapon.Id);
            Rgba core = BoCore(kind), hot = BoHot(kind), mid = BoMid(kind);
            V2 home = p.Disp, land = game.BallLobSpot, to = land - home, dir = to.Length > 1f ? to.Normalized() : V2.FromAngle(p.Aim);
            float held = game.BallLobAimT, on = Mathf.Clamp01(held / 0.1f), pulse = 0.5f + 0.5f * Mathf.Sin(t * 14f), R = Game.BallLobR * Game.AreaMult(p), reach = Game.BallLobReach(held);
            int more = game.ExtraShots(p);
            for (int k = 0; k <= more; k++)
            {
                V2 at = more == 0 ? land : home + V2.FromAngle(Game.Fanned(dir.Angle, k, more + 1, Game.BallLobFan)) * to.Length;
                Circle(at, R, mid.WithAlpha(0.16f * on), 40);
                Arc(at, R, 2.5f, hot.WithAlpha(0.95f * on), 48);
                IndWall(at, R, 15f, mid.WithAlpha(0.45f * on));
                for (int i = 0; i < 4; i++)
                {
                    V2 d = V2.FromAngle(t * 1.6f + i * MathX.Pi / 2f);
                    Line(at + d * (R * 0.72f), at + d * (R * 0.92f), 3f, core.WithAlpha(0.9f * on));
                }
            }
            Circle(home, reach, mid.WithAlpha(0.05f), 64);
            for (int i = 0; i < 72; i++)  // how far you can throw
                Arc(home, reach, 2.2f, hot.WithAlpha(0.6f), 3, i * MathX.Tau / 72f + t * 0.1f, 0.055f);
            float dist = to.Length, rise = LobRise(dist);
            V2 hand = home + dir * 16f;
            for (int i = 0; i < 12; i++)  // darts running up the arc
            {
                float u = MathX.Fmod((i + t * 14f) / 12f, 1f);
                if (u > 0.95f)
                    continue;
                V2 m = V2.Lerp(hand, land, u);
                Circle(m, 2f, new Rgba(0f, 0f, 0f, 0.25f), 6);
                if (Ef3D)
                    EfStick(LobAt(hand, land, rise, u), LobAt(hand, land, rise, Mathf.Min(1f, u + 0.05f)), 7f, 0.8f, hot.WithAlpha(0.95f), core);
                else
                    Line(m, V2.Lerp(hand, land, Mathf.Min(1f, u + 0.04f)), 3f, hot.WithAlpha(0.9f));
            }
            for (int i = 0; i < 4; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Pi / 2f);
                Line(land + d * 5f, land + d * 12f, 2.2f, Rgba.White);
            }
            if (!Ef3D)
            {
                BoFlat(kind, home + dir * 26f, 9f + 4f * on, 0.5f, t, dir, 1);
                return;
            }
            EfDome(land, R, R * 0.43f, mid.WithAlpha(0.28f + 0.14f * pulse));
            float bob = 30f + 4f * Mathf.Sin(t * 9f);
            BoBall(kind, Bo3(land, bob), 6f, dir, t, 0.5f, 3);
            EfStick(Bo3(land, 2f), Bo3(land, bob - 8f), 0.5f, 6f, hot.WithAlpha(0.9f), hot.WithAlpha(0.2f));
            BoBall(kind, Bo3(home + dir * 4f, 42f), 9f + 4f * on, dir, t, Mathf.Clamp01((dist - Game.BallLobMin) / (Game.BallLobMax - Game.BallLobMin)), 1);
        }

        static float LobRise(float dist) => 46f + 0.17f * dist;
        static Vector3 LobAt(V2 hand, V2 land, float rise, float u) => Bo3(V2.Lerp(hand, land, u), EfArcUp(u, 30f, rise));

        /// The balls in the air, then the bursts.
        void DrawBallLobs(float t)
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.BallLob)
                    DrawBallLob(z, t);
            if (!Ef3D)
                return;  // (Top-down: DrawBallBurst's flat one)
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.BallLobBurst || fx.Kind == FxKind.BallBurst && fx.Radius > 40f)
                    DrawBallBlast((byte)fx.Pos2.X, fx.Pos, fx.Radius, fx.T, t);
        }

        void DrawBallLob(Zone z, float t)
        {
            byte kind = (byte)z.Side;
            Rgba core = BoCore(kind), hot = BoHot(kind), mid = BoMid(kind);
            float f = Game.BallLobK(z);
            V2 way = z.Pos - z.Origin, dir = way.Length > 1f ? way.Normalized() : new V2(1f, 0f), hand = z.Origin + dir * 16f, land = z.Pos, under = V2.Lerp(hand, land, f);
            float rise = LobRise(way.Length);
            Circle(land, z.Radius, mid.WithAlpha(0.12f + 0.12f * f), 40);
            Arc(land, z.Radius, 2.5f, hot.WithAlpha(0.9f), 48);
            Arc(land, z.Radius * (1f - f), 2.5f, core, 40);  // closing as it comes down
            Circle(under, 10f, new Rgba(0f, 0f, 0f, 0.4f), 14);
            if (!Ef3D)
            {
                float up = 4f * f * (1f - f);
                BoFlat(kind, under + new V2(0f, -rise * 0.5f * up), 13f * (1f + 0.4f * up), 0.6f, t, dir, z.Id);
                return;
            }
            BoCast(kind, z.Origin, dir, f * z.Duration, false, 0.5f);
            BoRibbon(kind, u => LobAt(hand, land, rise, Mathf.Max(0f, f - u * 0.34f)), 16, 17f, false, 0.85f, t);
            BoRibbon(kind, u => LobAt(hand, land, rise, Mathf.Max(0f, f - u * 0.2f)), 10, 8f, true, 1f, t);
            for (int k = 0; k < 2; k++)
            {
                float a0 = k * MathX.Pi;
                BoRibbon(kind, u =>
                {
                    float q = Mathf.Max(0f, f - u * 0.36f), a = q * 32f + a0;
                    return BoOff(LobAt(hand, land, rise, q), dir, 0f, Mathf.Cos(a) * 13f, Mathf.Sin(a) * 13f);
                }, 18, 4f, true, 0.9f, t);
            }
            BoBall(kind, LobAt(hand, land, rise, f), 14f, dir, t, 1f, z.Id % 97);
        }

        /// The burst `a` s after it lands, `R` px out.
        void DrawBallBlast(byte kind, V2 at, float R, float a, float t)
        {
            if (a < 0f || a > Game.BallLobFxTime)
                return;
            Rgba core = BoCore(kind), hot = BoHot(kind), mid = BoMid(kind);
            float e = BoOut(a / 0.22f), fade = Mathf.Clamp01(1f - (a - 0.25f) / 0.6f), w = Mathf.Clamp01(1f - a / 0.42f);
            Circle(at, R * e * 0.92f, (kind == Defs.WaterballShot ? new Rgba(0.1f, 0.35f, 0.7f) : new Rgba(0.04f, 0.03f, 0.03f)).WithAlpha(0.5f * fade), 36);
            Arc(at, R, 2f, hot.WithAlpha(0.8f * fade), 44);
            if (w > 0f)
            {
                EfWave(at, R * e, 34f * w + 4f, hot.WithAlpha(0.9f * w), 44);
                EfDome(at, R * e * 0.95f, R * 0.62f * e, mid.WithAlpha(0.5f * w));
            }
            if (a < 0.16f)
            {
                EfPuff(at, 24f, R * (0.7f + 2f * a), core.WithAlpha(0.95f * (1f - a / 0.16f)));
                EfPillar(at, R * 0.9f, 120f, hot.WithAlpha(0.6f * (1f - a / 0.16f)));
            }
            for (int i = 0; i < (FxCalm ? 8 : 26); i++)  // what it throws
            {
                V2 d = V2.FromAngle(i * 2.4f + BoH(i));
                float v = 60f + 170f * BoH(i + 11), up = 90f + 190f * BoH(i + 23), z = 10f + up * a - 330f * a * a, was = Mathf.Max(0f, a - 0.05f);
                if (z < 0f)
                    continue;
                Vector3 p = Bo3(at + d * (v * a), z);
                if (kind == Defs.EarthballShot && i % 2 == 0)
                    BoRock(p, 3f + 4f * BoH(i + 5), d, a * 14f + i, 0.6f, i);
                else
                    EfStick(p, Bo3(at + d * (v * was), 10f + up * was - 330f * was * was), kind == Defs.WaterballShot ? 5f : 3.4f, 0.6f, core.Mix(mid, a).WithAlpha(Mathf.Clamp01(1.3f - a)), mid.WithAlpha(0.1f));
            }
            if (kind == Defs.FireballShot)
                BlastFire(at, R, a, t);
            else if (kind == Defs.WaterballShot)
                BlastWater(at, R, a, e, fade);
            else
                BlastEarth(at, R, a, t);
        }

        void BlastFire(V2 at, float R, float a, float t)
        {
            float size = R / 70f;
            for (int i = 0; i < 20; i++)  // the ring of fire standing up as it bursts, dying down unevenly
            {
                float ang = i * MathX.Tau / 20f + 0.2f * BoH(i), born = 0.02f + 0.05f * BoH(i + 4), die = 0.5f + 0.45f * BoH(i + 8);
                float k = BoOut((a - born) / 0.12f) * Mathf.Clamp01((die - a) / 0.35f);
                if (k <= 0.02f)
                    continue;
                V2 d = V2.FromAngle(ang);
                EfFire(at + d * (R * (i % 3 == 2 ? 0.45f : 0.86f) * BoOut(a / 0.16f)), 0f, (22f + 8f * BoH(i + 3)) * (0.5f + 0.5f * k) * size, (40f + 34f * BoH(i + 5)) * k * size,
                    Mathf.Clamp01(k * 1.6f), t, i, d.X * 0.18f * (1f - a));
            }
            for (int i = 0; i < 13; i++)  // the fireball rolling up into smoke
            {
                float s = Mathf.Clamp01((a - 0.05f * BoH(i + 30)) / (0.62f + 0.3f * BoH(i + 31)));
                if (s <= 0f || s >= 1f)
                    continue;
                float o = i == 0 ? 0f : 0.25f + 0.35f * BoH(i + 32);
                EfBillow(Bo3(at + V2.FromAngle(i * 2.4f) * (R * o * (0.4f + 0.6f * BoOut(s * 2f))), (16f + (34f + 40f * BoH(i + 33)) * (1f - (1f - s) * (1f - s))) * size),
                    (13f + 11f * BoH(i + 34)) * (0.6f + 0.6f * BoOut(s * 1.6f)) * size, 1.05f - 2.3f * s, Mathf.Clamp01((1f - s) * 2.2f) * (0.95f - 0.5f * Mathf.Clamp01(s * 2.5f - 0.6f)), t, i);
            }
        }

        void BlastWater(V2 at, float R, float a, float e, float fade)
        {
            byte kind = Defs.WaterballShot;
            Rgba core = BoCore(kind), hot = BoHot(kind), mid = BoMid(kind);
            float u = Mathf.Clamp01(a / 0.55f);
            for (int i = 0; i < 18; i++)  // the crown
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 18f);
                float h = 240f * u * (1f - u) * (0.7f + 0.5f * BoH(i));
                if (h < 2f)
                    continue;
                V2 foot = at + d * (R * (0.35f + 0.5f * e));
                Vector3 lo = Bo3(foot, 1f), top = Bo3(foot + d * (16f * e), h), neck = Vector3.Lerp(lo, top, 0.6f);
                EfStick(lo, neck, 17f, 8f, mid.WithAlpha(0.55f), hot.WithAlpha(0.8f));
                EfStick(neck, top, 8f, 3f, hot.WithAlpha(0.8f), core);
                BoDot(top, 2.5f + 2.5f * BoH(i + 6), core);
            }
            for (int k = 0; k < 3; k++)
            {
                float q = a - 0.12f * k;
                if (q > 0f)
                    Arc(at, R * Mathf.Min(1f, q * 1.8f), 2f, core.WithAlpha(0.6f * fade * (1f - Mathf.Min(1f, q * 1.2f))), 40);
            }
        }

        void BlastEarth(V2 at, float R, float a, float t)
        {
            Rgba hot = BoHot(Defs.EarthballShot), edge = BoEdge(Defs.EarthballShot);
            for (int i = 0; i < 15; i++)  // crystals of rock breaking up out of the floor
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 15f * 2f + BoH(i) * 0.3f);
                float q = i % 3 == 0 ? 0.35f : 0.78f, k = BoOut((a - q * 0.08f) / 0.09f) * Mathf.Clamp01((0.95f - a) / 0.3f), h = (24f + 26f * BoH(i + 3)) * k;
                if (h < 1f)
                    continue;
                V2 foot = at + d * (R * q);
                EfCrystal(Bo3(foot, 0f), Bo3(foot + d * (h * 0.35f), h), 7f, new Rgba(0.36f, 0.24f, 0.14f), new Rgba(0.75f, 0.54f, 0.34f), 0.4f, 1f, 0.3f);
                EfFlame(foot, 0f, 7f * k, 9f * k, hot.WithAlpha(0.7f), edge.WithAlpha(0.2f), t, i);
            }
            float s = Mathf.Clamp01(a / 0.9f);
            for (int i = 0; i < 9; i++)  // dust
                EfPuff(at + V2.FromAngle(i * 0.7f) * (R * (0.4f + 0.7f * BoOut(s))), 8f + 14f * s, 13f + 14f * s, new Rgba(0.66f, 0.54f, 0.38f, 0.5f * (1f - s)));
        }
    }
}
