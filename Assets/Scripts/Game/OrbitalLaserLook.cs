using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Orbital Laser (Core/OrbitalLaser.cs), drawn from the FxKind.OrbitalLaser effect's age alone (Pos = the point, Pos2 = where the beam ends
    /// up, Radius = the caster's id, Color.A = the radius / 1000), so every screen draws the same strike.
    ///   DrawOrbitalGround (in the effects pass, on the floor): the red lock-on circle, the timer ring the six lasers close in on, the three-step countdown
    ///   DrawOrbitalSky (over the arena's contents): the spotting line, then six red lasers winding in from the rim to the point; the pilot beam; then a
    ///     column of light as wide as the circle, its foot on the floor, light pouring and winding down it, arcs, and pixels of the floor torn loose and
    ///     drawn up it; the shockwave; embers over what burns
    ///   DrawOrbitalFlash (over the screen): the dark before the strike, and the flash
    ///   DrawOrbitalGlow (the glow pass), OrbitalLight (LightingLook.cs: it lights the walls and everyone near)
    /// What it leaves, the corrupted circle, is Views/Arena/OrbitalCorrupt.cs; the ring that runs out from it is GroundRippleLook.cs.
    /// The impact shakes the screen, and the beam a little while it lasts (Juice.cs's Shake/Hold, which Reduced effects turn off; the flash is dimmer then too).
    public partial class ArenaApp
    {
        static readonly Rgba OrbRed = new Rgba(1f, 0.32f, 0.38f), OrbGold = Rgba.Gold, OrbWhite = new Rgba(1f, 1f, 1f);
        static readonly Rgba OrbCyan = new Rgba(0.62f, 0.88f, 1f), OrbBlue = new Rgba(0.3f, 0.55f, 1f), OrbMolten = new Rgba(1f, 0.55f, 0.2f);
        static readonly Rgba OrbInk = new Rgba(0f, 0f, 0f);
        const float OrbSkyUp = 1500f;  // how far up the column reaches (well past the top of the screen)
        const int OrbLasers = 6, OrbEmbers = 26, OrbPixels = 46;
        readonly HashSet<Effect> orbShook = new HashSet<Effect>();  // strikes whose impact already shook this screen

        static float OrbR(Effect fx) => fx.Color.A > 0.05f ? fx.Color.A * 1000f : Game.OrbRadius;
        static int OrbSeed(Effect fx) => ((int)(fx.Pos.X * 7.1f) ^ (int)(fx.Pos.Y * 13.3f)) & 0xffff;
        static V2 OrbLerp(V2 a, V2 b, float k) => a + (b - a) * k;

        /// How far through the lock-on (0 at OrbLockT, 1 at the strike).
        static float OrbLock(float age) => Mathf.Clamp01((age - Game.OrbLockT) / (Game.OrbHitT - Game.OrbLockT));

        /// The circle growing in, and the ring the lasers close in on (gone at the strike).
        static float OrbGrown(float age, float r) => r * CavEaseOut((age - Game.OrbLockT) / 0.35f);
        static float OrbTimer(float age, float r) => Mathf.Max(4f, OrbGrown(age, r) * (1f - OrbLock(age)));

        /// The beam's strength while it fires: a fast rise, a hold, gone at the very end; and how wide it is: it closes to a thread as it stops.
        static float OrbBeamEnv(float age)
        {
            float bt = (age - Game.OrbHitT) / Game.OrbBeamT;
            return bt < 0f || bt > 1f ? 0f : Mathf.Min(1f, bt / 0.05f) * Mathf.Min(1f, (1f - bt) / 0.06f);
        }
        static float OrbBeamWide(float age)
        {
            float bt = (age - Game.OrbHitT) / Game.OrbBeamT;
            return (0.35f + 0.65f * CavEaseOut(bt / 0.12f)) * (1f - 0.96f * ArSmooth(0.8f, 0.97f, bt));
        }

        /// What it left still burning: 1 as the beam lands down to 0 when it stops.
        static float OrbHeat(float age) => age < Game.OrbHitT ? 0f : 1f - Mathf.Clamp01((age - Game.OrbHitT) / (Game.OrbScorchEndT - Game.OrbHitT));

        /// A ring from r0 to r1, its colour running from c0 (inside) to c1 (outside): r0 near 0 makes a soft disc.
        void OrbBand(V2 c, float r0, float r1, Rgba c0, Rgba c1, int segs)
        {
            for (int i = 0; i < segs; i++)
            {
                V2 d0 = V2.FromAngle(MathX.Tau * i / segs), d1 = V2.FromAngle(MathX.Tau * (i + 1) / segs);
                VQuad(c + d0 * r0, c0, c + d0 * r1, c1, c + d1 * r1, c1, c + d1 * r0, c0);
            }
        }

        // --- The lock-on, on the floor ------------------------------------------------------------------------------------------------------

        void DrawOrbitalGround(Effect fx)
        {
            float age = fx.T, r = OrbR(fx), t = game.AnimT;
            if (age < Game.OrbLockT || age >= Game.OrbHitT)
                return;  // (after it: OrbitalCorrupt.cs)
            V2 c = fx.Pos;
            float lk = OrbLock(age), rr = OrbGrown(age, r), ring = OrbTimer(age, r), pulse = 0.5f + 0.5f * Mathf.Sin(t * 14f);
            // The danger circle: a red wash, clear in its middle, and its rim.
            OrbBand(c, rr * 0.45f, rr, OrbRed.WithAlpha(0.02f), OrbRed.WithAlpha(0.17f + 0.07f * pulse), 48);
            IndRim(c, rr, 3f, OrbRed.WithAlpha(0.8f + 0.2f * pulse), 64, 5f);  // (Views/Models/Indicators.cs)
            // The timer: the ring the lasers ride in on, what they've swept glowing behind them.
            OrbBand(c, ring, Mathf.Min(rr, ring + 46f), OrbRed.WithAlpha(0.26f), OrbRed.WithAlpha(0f), 48);
            IndRim(c, ring, 1.6f, new Rgba(1f, 0.7f, 0.7f, 0.7f), 48, 3f);
            for (int i = 0; i < OrbLasers; i++)
            {
                V2 was = OrbLaserAt(fx, i, age);
                for (int k = 1; k <= 7; k++)  // its burn on the floor
                {
                    V2 at = OrbLaserAt(fx, i, Mathf.Max(Game.OrbLockT, age - k * 0.022f));
                    Line(was, at, 3.4f - k * 0.35f, OrbRed.Mix(OrbGold, 0.35f).WithAlpha(0.9f * (1f - k / 8f)));
                    was = at;
                }
            }
            // The countdown: three arcs outside the rim, one going out each third of the lock-on; the last one left blinks.
            int left = Mathf.CeilToInt((1f - lk) * 3f);
            for (int i = 0; i < left; i++)
            {
                bool blink = i == left - 1 && Mathf.Sin(t * 30f) < 0f;
                IndRim(c, rr + 26f, 4.5f, OrbGold.WithAlpha(blink ? 0.35f : 0.95f), 20, 8f, -MathX.Tau / 4f + i * MathX.Tau / 3f + 0.12f, MathX.Tau / 3f - 0.24f);
            }
            // The point: four gold ticks round it.
            for (int i = 0; i < 4; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 4f);
                Line(c + d * 14f, c + d * 34f, 2.2f, OrbGold.WithAlpha(0.9f));
            }
        }

        /// Where one of the six lasers touches the floor: on the timer ring, turning faster and faster as it closes.
        static V2 OrbLaserAt(Effect fx, int i, float age)
        {
            float lk = OrbLock(age);
            return fx.Pos + V2.FromAngle(i * MathX.Tau / OrbLasers + 0.5f + 1.1f * lk + 4.2f * lk * lk * lk) * OrbTimer(age, OrbR(fx));
        }

        // --- The strike ---------------------------------------------------------------------------------------------------------------------

        void DrawOrbitalSky()
        {
            int live = 0;
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.OrbitalLaser)
                {
                    DrawOrbitalSkyFx(fx);
                    live++;
                }
            if (orbShook.Count > live)
                orbShook.RemoveWhere(e => !game.Effects.Contains(e));
        }

        void DrawOrbitalSkyFx(Effect fx)
        {
            float age = fx.T, r = OrbR(fx), t = game.AnimT;
            int seed = OrbSeed(fx);
            if (age < Game.OrbHitT)
            {
                OrbLockOn(fx, age, r, t);
                return;
            }
            if (orbShook.Add(fx) && age < Game.OrbHitT + 0.5f)
            {
                Shake(0.6f);
                Hold(0.07f, 0.3f);
            }
            float env = OrbBeamEnv(age);
            if (env > 0f)
            {
                V2 c = Game.OrbCentre(fx.Pos, fx.Pos2, age);
                float wide = r * OrbBeamWide(age) * (1f + 0.02f * Mathf.Sin(t * 60f));
                if (Ef3D)
                    OrbBeam3D(c, r, wide, env, age - Game.OrbHitT, t, seed);
                else
                    OrbBeamFlat(c, r, wide, env, t, seed);
            }
            OrbShock(fx, age, r);
            OrbLoose(fx, age, r, seed);
        }

        /// Before it: the spotting line, the marks, the lasers and the pilot beam.
        void OrbLockOn(Effect fx, float age, float r, float t)
        {
            V2 pos = fx.Pos;
            float lk = OrbLock(age), u = CavEaseOut(age / Game.OrbLockT);
            if (!Ef3D && lk > 0f)
                Circle(pos, 2600f, OrbInk.WithAlpha(0.38f * lk * lk), 48);  // the world round it goes dark (the 3D view: DrawOrbitalFlash)
            // The spotting line from the satellite.
            OrbRay(pos, 2.5f, OrbRed, 0.85f * (1f - ArSmooth(0.1f, 0.4f, lk)), u);
            if (u >= 1f && age < Game.OrbChargeT)
                Circle(pos, 5f + 1.5f * Mathf.Sin(t * 20f), OrbRed, 10);
            if (age <= Game.OrbLockT)
                return;
            // Marked: gold corners on every enemy inside the circle.
            foreach (var e in game.Enemies.Values)
            {
                if (game.IsSpawning(e) || !e.Disp.CloserThan(pos, r + e.Radius))
                    continue;
                float m = e.Radius + 7f, s = 6f;
                EfZone(e.Disp);
                EfStand(e.Disp, 20f);  // (3D: round its body)
                var col = OrbGold.WithAlpha(Mathf.Clamp01((age - Game.OrbLockT) * 4f));
                for (int q = 0; q < 4; q++)
                {
                    float sx = q == 0 || q == 3 ? -1f : 1f, sy = q < 2 ? -1f : 1f;
                    V2 corner = e.Disp + new V2(sx * m, sy * m);
                    Line(corner, corner - new V2(0f, sy * s), 2f, col);
                    Line(corner, corner - new V2(sx * s, 0f), 2f, col);
                }
                EfStandEnd();
                EfEnd();
            }
            // Spinning gold brackets on the rim.
            float rr = OrbGrown(age, r) + 13f;
            for (int i = 0; i < 4; i++)
                IndRim(pos, rr, 3.4f, OrbGold, 8, 5f, t * 1.6f + i * MathX.Tau / 4f - 0.25f, 0.5f);
            // The six lasers, whiter as they meet.
            float on = Mathf.Clamp01((age - Game.OrbLockT) / 0.18f);
            for (int i = 0; i < OrbLasers; i++)
                OrbRay(OrbLaserAt(fx, i, age), 2.2f + 1.6f * lk, OrbRed.Mix(OrbWhite, 0.6f * lk * lk), 0.8f * on, 1f);
            // The pilot beam: a thin white line thickening into the impact.
            if (age > Game.OrbChargeT)
            {
                float q = (age - Game.OrbChargeT) / (Game.OrbHitT - Game.OrbChargeT);
                OrbRay(pos, 2f + 12f * q * q, OrbCyan, 0.45f + 0.5f * q, 1f);
                Circle(pos, 10f + 22f * q, OrbWhite.WithAlpha(0.5f * q), 16);
            }
        }

        /// A thin beam from the sky onto a point of the floor, `down` of the way there: a white-hot thread in its own light.
        void OrbRay(V2 at, float width, Rgba col, float a, float down)
        {
            if (a <= 0.01f)
                return;
            if (!Ef3D)
            {
                V2 top = at + new V2(0f, -OrbSkyUp), low = OrbLerp(top, at, down);
                Line(top, low, width * 2.6f, col.WithAlpha(a * 0.25f));
                Line(top, low, width, col.WithAlpha(a));
                return;
            }
            EfZone(at);
            bool was = ArGlow();
            Vector3 hi = EfV(at, OrbSkyUp), lo = EfV(at, OrbSkyUp * (1f - down));
            EfStick(lo, hi, width * 4.5f, width * 4.5f, col.WithAlpha(a * 0.2f), col.WithAlpha(a * 0.1f));
            EfStick(lo, hi, width, width, col.WithAlpha(a), col.WithAlpha(a * 0.6f));
            EfStick(lo, hi, width * 0.45f, width * 0.45f, OrbWhite.WithAlpha(a), OrbWhite.WithAlpha(a * 0.5f));
            if (down >= 1f)
                EfPuff(at, 5f, width * 5f, col.Mix(OrbWhite, 0.3f).WithAlpha(a * 0.8f));
            pvGlowNow = was;
            EfEnd();
        }

        /// The column in the 3D view, all of it light: `wide` is how wide it is now, `r` the circle's.
        void OrbBeam3D(V2 c, float r, float wide, float env, float bt, float t, int seed)
        {
            V2 side = new V2(pvRight.x, pvRight.y).Normalized(), near = new V2(-pvFwd.x, -pvFwd.y).Normalized();
            // The floor under it, white hot.
            {
                bool lit = ArGlow();
                OrbBand(c, 1f, wide * 0.55f, OrbCyan.WithAlpha(0.6f * env), OrbBlue.WithAlpha(0.22f * env), 48);
                OrbBand(c, wide * 0.55f, wide, OrbBlue.WithAlpha(0.22f * env), OrbBlue.WithAlpha(0.3f * env), 48);
                OrbBand(c, wide, wide * 1.3f + 20f, OrbBlue.WithAlpha(0.55f * env), OrbBlue.WithAlpha(0f), 48);
                pvGlowNow = lit;
            }
            EfZone(c);
            bool was = ArGlow();
            // From its heart out: the core, its light, and the shell round it all, brighter toward its sides.
            OrbTube(c, side, near, wide * 0.16f, OrbWhite.WithAlpha(0.8f * env), OrbCyan.WithAlpha(0.25f * env), 0f, 0.45f);
            OrbTube(c, side, near, wide * 0.36f, OrbCyan.WithAlpha(0.42f * env), OrbBlue.WithAlpha(0.3f * env), 0f, 0.2f);
            OrbTube(c, side, near, wide * 0.68f, OrbBlue.WithAlpha(0.14f * env), OrbBlue.WithAlpha(0.4f * env), 0.3f, 0.86f);
            // Light winding down round it.
            const int steps = 22;
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = default(Vector3);
                for (int j = 0; j <= steps; j++)
                {
                    float f = (float)j / steps, z = 3f + 330f * f;
                    V2 d = V2.FromAngle(k * MathX.Tau / 3f + z * 0.0125f + t * 8f);
                    Vector3 b = EfV(c + d * (wide * 1.02f), z);
                    if (j > 0)
                    {
                        float a0 = 1f - (j - 1f) / steps, a1 = 1f - f;
                        EfBar(a, b, 2f + 9f * a0, 2f + 9f * a1, OrbCyan.WithAlpha(0.6f * env * a0 * a0), OrbCyan.WithAlpha(0.6f * env * a1 * a1));
                    }
                    a = b;
                }
            }
            OrbTube(c, side, near, wide, OrbBlue.WithAlpha(0.12f * env), OrbBlue.Mix(OrbCyan, 0.5f).WithAlpha(0.55f * env), 1f, 0.92f);
            // Light pouring down its shell.
            for (int i = 0; i < 26; i++)
            {
                float h1 = CavHash(seed + i * 7 + 1), h2 = CavHash(seed + i * 3 + 5), z = 1100f * (1f - (t * (1.6f + 1.2f * h1) + h2) % 1f), tall = 120f + 220f * h1;
                float at = (0.04f + 0.92f * CavHash(seed + i * 11 + 2)) * Mathf.PI, half = 0.012f + 0.02f * h2;
                OrbStreak(c, side, near, wide * (0.75f + 0.27f * h2), at - half, at + half, z, z + tall, OrbWhite.Mix(OrbCyan, h1).WithAlpha(0.5f * env));
            }
            // Its foot splashing out over the floor.
            float lick = 0.8f + 0.2f * Mathf.Sin(t * 37f);
            EfWave(c, wide, 46f * lick, OrbCyan.WithAlpha(0.6f * env), 56, 0f, MathX.Tau, 0.7f);
            EfWave(c, wide * 0.97f, 110f * lick, OrbBlue.WithAlpha(0.3f * env), 56, 0f, MathX.Tau, 0.25f);
            // Arcs jumping from it to the floor round it, new ones all the time.
            if (bt < Game.OrbBeamT * 0.85f)
                for (int i = 0; i < 6; i++)
                {
                    int n = seed + i * 31 + Mathf.FloorToInt(t * 15f + i * 0.4f) * 101;
                    V2 d = V2.FromAngle(CavHash(n) * MathX.Tau), e = V2.FromAngle(CavHash(n) * MathX.Tau + 0.3f * EfNoise(n + 3));
                    EfBolt(EfV(c + d * wide, 40f + 170f * CavHash(n + 1)), EfV(c + e * (r * (1.15f + 0.35f * CavHash(n + 2))), 1f), 1.8f, 13f, OrbBlue.WithAlpha(0.5f * env), OrbWhite.WithAlpha(0.95f * env), n, 6);
                }
            pvGlowNow = was;
            EfEnd();
        }

        /// The near half of a tube of light standing on the floor round `c`: `mid` its colour where it faces you, `rim` at its sides (it fades from
        /// `hold` of the way out to its edge),
        /// `front` how far toward you it is drawn (0: at its middle, 1: at its near side).
        void OrbTube(V2 c, V2 side, V2 near, float r, Rgba mid, Rgba rim, float front, float hold)
        {
            const int n = 26;
            if (r < 0.5f)
                return;
            EfSolidAt(c + near * (r * front));
            Vector3 p0 = default(Vector3), p1 = p0;
            Color c0 = default(Color), c1 = c0;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * i / n, x = Mathf.Cos(a), ax = Mathf.Abs(x), k = ax * ax * ax, gone = 1f - ArSmooth(hold, 1f, ax);
                V2 at = c + side * (x * r) + near * (Mathf.Sin(a) * r);
                var col = mid.Mix(rim, k).WithAlpha((mid.A + (rim.A - mid.A) * k) * gone);
                Vector3 q0 = EfCam(EfV(at, 0f)), q1 = EfCam(EfV(at, OrbSkyUp));
                Color d0 = EfInk(col), d1 = EfInk(col.WithAlpha(col.A * 0.75f));
                if (i > 0)
                    EfQuadCam(p0, q0, q1, p1, c0, d0, d1, c1);
                p0 = q0; p1 = q1; c0 = d0; c1 = d1;
            }
            EfSolidDone();
        }

        /// A streak on such a tube between two angles, `z0` to `z1` up: bright at its foot, gone at its top.
        void OrbStreak(V2 c, V2 side, V2 near, float r, float a0, float a1, float z0, float z1, Rgba col)
        {
            V2 p = c + side * (Mathf.Cos(a0) * r) + near * (Mathf.Sin(a0) * r), q = c + side * (Mathf.Cos(a1) * r) + near * (Mathf.Sin(a1) * r);
            z0 = Mathf.Max(0f, z0);
            EfSolidAt(c + near * r);
            Color low = EfInk(col), high = EfInk(col.WithAlpha(0f));
            EfQuadCam(EfCam(EfV(p, z0)), EfCam(EfV(q, z0)), EfCam(EfV(q, z1)), EfCam(EfV(p, z1)), low, low, high, high);
            EfSolidDone();
        }

        /// The column from above: up the screen, as everything from the sky is there.
        void OrbBeamFlat(V2 c, float r, float wide, float env, float t, int seed)
        {
            V2 top = c + new V2(0f, -OrbSkyUp);
            OrbBand(c, 1f, r * 1.3f, OrbWhite.WithAlpha(0.8f * env), OrbBlue.WithAlpha(0f), 40);
            OrbColumn(c, top, wide, OrbBlue, 0.4f * env);
            OrbColumn(c, top, wide * 0.7f, OrbCyan, 0.6f * env);
            OrbColumn(c, top, wide * 0.42f, new Rgba(0.92f, 0.98f, 1f), 0.9f * env);
            OrbColumn(c, top, wide * 0.2f, OrbWhite, env);
            for (int i = 0; i < 22; i++)  // light pouring down it
            {
                float h1 = CavHash(seed + i * 7 + 1), h2 = CavHash(seed + i * 3 + 5), f = (t * (1.3f + h1) + h2) % 1f;
                V2 at = OrbLerp(top, c, f) + new V2((CavHash(seed + i * 11 + 2) - 0.5f) * 1.5f * wide * (0.55f + 0.45f * f), 0f);
                Line(at, at + new V2(0f, -(70f + 110f * h1)), 2f + 2f * h2, OrbWhite.Mix(OrbCyan, h1).WithAlpha(0.4f * env));
            }
        }

        /// One layer of it: a trapezoid from the sky (narrower) down to the ground, bright down its middle, clear at its sides, with a round foot.
        void OrbColumn(V2 c, V2 top, float half, Rgba col, float a)
        {
            if (half < 1f || a <= 0f)
                return;
            Rgba mid = col.WithAlpha(a), clear = col.WithAlpha(0f);
            V2 x = new V2(1f, 0f), tx = x * (half * 0.55f), bx = x * half;
            VQuad(top - tx, clear, top, mid, c, mid, c - bx, clear);
            VQuad(top, mid, top + tx, clear, c + bx, clear, c, mid);
            OrbBand(c, 1f, half, mid, clear, 32);
        }

        /// The shockwave rolling out from the point, over the floor's own ring (GroundRippleLook.cs).
        void OrbShock(Effect fx, float age, float r)
        {
            float sw = (age - Game.OrbHitT) / 0.7f, on = 1f - sw;
            if (sw >= 1f)
                return;
            float at = r * GrPast * sw * (1.5f - 0.5f * sw);
            if (Ef3D)
            {
                bool was = ArGlow();
                EfWave(fx.Pos, at, 95f * on + 6f, OrbCyan.WithAlpha(0.75f * on), 56, 0f, MathX.Tau, 0.6f);
                pvGlowNow = was;
                return;
            }
            Arc(fx.Pos, at, 18f * on + 2f, OrbCyan.Mix(OrbWhite, 0.5f).WithAlpha(on), 64);
            Arc(fx.Pos, at * 1.12f, 4f, OrbCyan.WithAlpha(0.6f * on), 64);
        }

        /// Pixels of the floor torn loose: drawn up the beam while it fires, then embers off what burns.
        void OrbLoose(Effect fx, float age, float r, int seed)
        {
            float bt = age - Game.OrbHitT;
            if (bt < Game.OrbBeamT + 0.7f)
            {
                V2 c = Game.OrbCentre(fx.Pos, fx.Pos2, age);
                Rgba ink = Ink.WithAlpha(1f);
                for (int i = 0; i < OrbPixels; i++)
                {
                    float h1 = CavHash(seed + i * 7 + 1), life = bt * (0.9f + 0.6f * h1) + CavHash(seed + i * 3 + 5) - 0.35f, n = Mathf.Floor(life), u = life - n;
                    if (life < 0f || bt - u / (0.9f + 0.6f * h1) > Game.OrbBeamT * 0.85f)
                        continue;  // (none starts once it stops)
                    int k = seed + i * 19 + (int)n * 57;
                    V2 d = V2.FromAngle(CavHash(k) * MathX.Tau + 1.6f * u * u), at = c + d * (r * (0.35f + 0.65f * Mathf.Sqrt(CavHash(k + 1))) * (1f - 0.35f * u * u));
                    OrbPixel(at, 2f + 430f * u * u, (7f + 6f * h1) * (1f - 0.65f * u), ink.Mix(OrbWhite, 0.25f + 0.6f * u), Mathf.Min(1f, (1f - u) * 3f));
                }
            }
            float heat = OrbHeat(age);
            if (bt < Game.OrbBeamT * 0.8f || heat <= 0f)
                return;
            for (int i = 0; i < OrbEmbers; i++)
            {
                float h1 = CavHash(seed + i * 5 + 7), life = bt * (0.35f + 0.25f * h1) + h1 * 3f, n = Mathf.Floor(life), u = life - n;
                int k = seed + i * 23 + (int)n * 41;
                V2 at = fx.Pos2 + V2.FromAngle(CavHash(k) * MathX.Tau) * (r * 0.92f * Mathf.Sqrt(CavHash(k + 1))) + new V2(Mathf.Sin(bt * 3f + i) * 4f, 0f);
                OrbPixel(at, 3f + 62f * u, 2.6f + 2.4f * h1, OcHeat(OrbMolten, 0.5f + 0.4f * (1f - u)), Mathf.Min(1f, heat * 2f) * (1f - u) * Mathf.Min(1f, u * 8f));
            }
        }

        /// A little cube of light `z` off the floor, `s` px across: three of its sides, each its own shade (from above: a square, its height up the screen).
        void OrbPixel(V2 at, float z, float s, Rgba col, float a)
        {
            if (a <= 0.02f || s < 0.5f)
                return;
            float h = s * 0.5f;
            if (!Ef3D)
            {
                FillRect(at.X - h, at.Y - h - z * 0.55f, s, s, col.WithAlpha(a));
                return;
            }
            EfSolidAt(at);
            V2 toCam = new V2(pvCam.x - at.X, pvCam.y - at.Y);
            float ex = toCam.X > 0f ? h : -h, ey = toCam.Y > 0f ? h : -h;
            PvWallQuad(new V2(at.X - h, at.Y + ey), new V2(at.X + h, at.Y + ey), z, z + s, EfInk(EfShade(col, 0.62f).WithAlpha(a)));
            PvWallQuad(new V2(at.X + ex, at.Y - h), new V2(at.X + ex, at.Y + h), z, z + s, EfInk(EfShade(col, 0.42f).WithAlpha(a)));
            ArFlat(at.X - h, at.Y - h, at.X + h, at.Y + h, z + s, EfInk(col.WithAlpha(a)));
            EfSolidDone();
        }

        // --- Light --------------------------------------------------------------------------------------------------------------------------

        /// Over the whole screen (the 3D view; from above it lies round the strike): dark as it charges, a flash as it lands. Less the further off it is.
        void DrawOrbitalFlash(float w, float h)
        {
            foreach (var fx in FxOf(FxKind.OrbitalLaser))
            {
                float age = fx.T;
                if (age > Game.OrbHitT + 0.4f)
                    continue;
                var me = game.Me;
                float by = me == null ? 1f : 1f - ArSmooth(700f, 1700f, me.Disp.DistanceTo(fx.Pos));
                if (age < Game.OrbHitT)
                {
                    float lk = OrbLock(age);
                    if (Pv3D && lk > 0f)
                        FillRect(0f, 0f, w, h, new Rgba(0.01f, 0.01f, 0.04f, 0.4f * lk * lk * by));
                    continue;
                }
                float fl = Mathf.Clamp01(1f - (age - Game.OrbHitT) / 0.32f);
                if (fl > 0f && by > 0f)
                    FillRect(0f, 0f, w, h, new Rgba(0.86f, 0.95f, 1f, (fxReduced ? 0.15f : 0.62f) * fl * fl * by));
            }
        }

        /// The light it throws on the floor, the walls and everyone near (EffectLight, LightingLook.cs).
        void OrbitalLight(Effect fx)
        {
            float age = fx.T, r = OrbR(fx), env = OrbBeamEnv(age), heat = OrbHeat(age);
            if (age < Game.OrbHitT)
            {
                if (age > Game.OrbLockT)
                    AddLight(fx.Pos, r * 1.2f, 0.16f + 0.2f * OrbLock(age), OrbRed);
                return;
            }
            if (env > 0f)
                AddLight(Game.OrbCentre(fx.Pos, fx.Pos2, age), r * 3f, 0.85f * env, OrbCyan);
            else if (heat > 0f)
                AddLight(fx.Pos2, r * 1.35f, 0.32f * heat, OrbMolten);
        }

        void DrawOrbitalGlow()
        {
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.OrbitalLaser)
                    continue;
                float age = fx.T, r = OrbR(fx);
                if (age < Game.OrbHitT)
                {
                    if (age > Game.OrbLockT)
                    {
                        GlowDisc(fx.Pos, 34f, OrbRed, 0.4f);
                        for (int i = 0; i < OrbLasers; i++)
                            GlowDisc(OrbLaserAt(fx, i, age), 26f, OrbRed, 0.55f);
                    }
                    if (age > Game.OrbChargeT)
                    {
                        float q = (age - Game.OrbChargeT) / (Game.OrbHitT - Game.OrbChargeT);
                        GlowDisc(fx.Pos, 40f + 70f * q, OrbWhite, 0.6f * q);
                    }
                    continue;
                }
                float env = OrbBeamEnv(age), heat = OrbHeat(age);
                if (env > 0f)
                    GlowDisc(Game.OrbCentre(fx.Pos, fx.Pos2, age), r * 1.9f, OrbCyan, (Ef3D ? 0.22f : 0.8f) * env);
                if (heat > 0f)
                    GlowDisc(fx.Pos2, r * 1.05f, OrbMolten, 0.34f * heat);
            }
        }
    }
}
