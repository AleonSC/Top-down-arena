using UnityEngine;

namespace Arena
{
    /// The Thug's Bull Rush and Rioter Toss in the 3D view (rules: Core/ThugPunch.cs, Core/ThugToss.cs):
    ///   - which clip it is in while it lifts, holds, throws, or sees stars (ThugMovePose, from MsThug),
    ///   - the Rioter: head first over its head, tumbling as he flies or is bowled over, then up off the floor (FigureTumble),
    ///   - the ring he'll land on (DrawThugRing: PrisonLook.cs's floor pass), orange while it follows you, red once it has stopped,
    ///   - FxKind.ThugSlam: the floor struck, and the plates knocked off it by a wall (TbDraw, in both passes of KtTrails), the dust behind a rush.
    public partial class ArenaApp
    {
        static readonly Rgba TbDust = new Rgba(0.62f, 0.58f, 0.52f), TbHot = new Rgba(1f, 0.86f, 0.6f);
        const float TbLies = 0.4f, TbRises = 0.55f;  // s a Rioter lies where he came down, then takes to get up

        /// Its clip for the stage it's in, over its idle and walk; false: none of these.
        bool ThugMovePose(FigureMesh m, Enemy e, float t, ref float rate)
        {
            bool crashed = Game.ThugCrashedOut(e);
            if (crashed || e.LarderStage == Game.ThugFumbled)
            {
                const float Back = 0.75f;
                float at = (crashed ? Game.CrashDaze : Game.FumbleDaze) - e.LarderT;
                if (at < Back)
                    FigurePose(m, "Crash", at / Back);
                else if (e.LarderT > 0.25f)
                    FigurePose(m, "Daze", at / 1.5f);
                rate = at < Back ? 45f : 9f;
                return true;
            }
            switch (e.LarderStage)
            {
                case Game.ThugHefting:
                    if (Game.HeftT(e) > 0f)
                        FigurePose(m, "Heft", Game.HeftT(e));
                    rate = 18f;
                    return true;
                case Game.ThugAloft:
                    FigurePose(m, "Aloft", t / 0.6f);
                    return true;
                case Game.ThugTossing:
                    FigurePose(m, "Toss", Game.TossT(e) * (Game.TossWind + Game.TossFlight + Game.TossRest) / 0.9f);
                    rate = 40f;
                    return true;
            }
            return false;
        }

        // --- The one thrown -----------------------------------------------------------------------------------------------------

        /// After a prisoner's FigureEase: held up or thrown by a Thug, or bowled over by one, he lies head first, tumbles, comes down and gets up.
        void FigureTumble(FigureMesh m, Enemy e, MsStep step, float t)
        {
            float dt = Mathf.Clamp(t - step.TumbleT, 0f, 0.1f);
            step.TumbleT = t;
            bool held = Game.HeldUp(e), up = held || Game.Airborne(e);
            if (up && !step.WasUp)
                step.Tumbles = held || ThugRushedBy(e);
            step.WasUp = up;
            if (!step.Tumbles)
                return;
            if (up)
            {
                step.Tip = Mathf.Min(1f, step.Tip + dt / (held ? 0.35f : 0.15f));
                step.Turn = held ? 0f : step.Turn + 9f * dt;
                step.DownT = 0f;
            }
            else
            {
                step.DownT += dt;
                step.Turn = Mathf.MoveTowards(step.Turn, Mathf.Ceil(step.Turn / MathX.Tau - 0.05f) * MathX.Tau, 16f * dt);  // (over onto his front)
                if (step.DownT > TbLies)
                    step.Tip = Mathf.Max(0f, step.Tip - dt / TbRises);
                if (step.Tip <= 0f)
                {
                    step.Tumbles = false;
                    step.Turn = 0f;
                    return;
                }
            }
            float k = step.Tip * step.Tip * (3f - 2f * step.Tip);
            float a = step.Turn * 0.5f + MathX.Pi * 0.25f * k, x = 0f, y = Mathf.Sin(a), w = Mathf.Cos(a);  // (about his own left: over forwards)
            for (int b = 0; b < m.Bones; b++)
            {
                int o = b * 4, s = b * 3;
                float qx = fgRot[o], qy = fgRot[o + 1], qz = fgRot[o + 2], qw = fgRot[o + 3];
                fgRot[o] = w * qx + y * qz;
                fgRot[o + 1] = w * qy + y * qw;
                fgRot[o + 2] = w * qz - y * qx;
                fgRot[o + 3] = w * qw - y * qy;
                if (b > 0)
                    TbTurn(y, w, ref fgSlide[s], ref fgSlide[s + 2]);
            }
            float z = 9f * k;  // he turns about his middle, and lies on the floor
            TbTurn(y, w, ref x, ref z);
            fgSlide[0] -= x;
            fgSlide[2] -= z + 11f * k;
        }

        /// (x, z) turned about y by the half turn (sin, cos).
        static void TbTurn(float sin, float cos, ref float x, ref float z)
        {
            float c = 1f - 2f * sin * sin, s = 2f * sin * cos, was = x;
            x = c * x + s * z;
            z = c * z - s * was;
        }

        /// Is a charging Thug what has just thrown him up?
        bool ThugRushedBy(Enemy e)
        {
            foreach (var o in EnemiesOf(EnemyType.Thug))
                if (Game.ThugRushing(o) && o.Disp.CloserThan(e.Disp, 110f))
                    return true;
            return false;
        }

        // --- On the floor -------------------------------------------------------------------------------------------------------

        /// Where he'll come down: a ring that fills as he nears it.
        void DrawThugRing(Enemy e, float t)
        {
            bool locked;
            float w = game.TossRingT(e, out locked), R = Game.TossR;
            if (w < 0f)
                return;
            Rgba col = locked ? ChargeLockCol : PunchTell;
            float flick = locked ? 0.5f + 0.5f * Mathf.Sin(t * 34f + e.Id) : 0f;
            Circle(e.ThugSpot, R, col.WithAlpha(0.1f + 0.06f * flick), 44);
            Circle(e.ThugSpot, R * w, col.WithAlpha(0.16f + 0.14f * w), 44);
            Arc(e.ThugSpot, R, locked ? 3f : 2.4f, col.WithAlpha(0.6f + 0.35f * w), 48);
        }

        // --- Over it ------------------------------------------------------------------------------------------------------------

        static Vector3 TbAt(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));

        /// KtTrails: `glow`: the additive pass.
        void TbDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.ThugSlam))
            {
                if (fx.Kind != FxKind.ThugSlam)
                    continue;
                int kind = Mathf.RoundToInt(fx.Pos2.X), seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
                bool wall = kind >= Game.SlamWall;
                TbSlam(fx.Pos, fx.Radius, fx.T, seed, glow, wall);
                if (wall)
                    TbSparks(fx.Pos, 30f, fx.T, fx.Pos2.Y, glow);
                if (kind == Game.SlamWallPlates && !glow)
                    TbPlates(fx.Pos + V2.FromAngle(fx.Pos2.Y) * 14f, fx.T, fx.Pos2.Y);
            }
            if (glow)
                return;
            foreach (var e in EnemiesOf(EnemyType.Thug))
            {
                if (Game.ThugRushing(e))
                    TbRun(e, game.AnimT);
                Enemy r;
                if (e.LarderStage == Game.ThugTossing && game.Enemies.TryGetValue(e.ThugHeld, out r) && Game.Airborne(r))
                    TbTrail(e, r);
            }
        }

        /// The dust he drags through the air.
        void TbTrail(Enemy e, Enemy r)
        {
            V2 vel = (e.ThugSpot - r.Disp) / Mathf.Max(0.05f, r.AirT);
            for (int i = 1; i <= 6; i++)
            {
                float ago = i * 0.03f;
                if (r.AirT + ago > r.AirMax)
                    break;
                V2 at = r.Disp - vel * ago;
                float z = Game.AirHeightAt(r, r.AirT + ago) + 8f;
                EfBegin(at, z);
                EfPuff(at, z, 13f - i * 1.3f, TbDust.WithAlpha(0.32f - i * 0.045f));
                EfEnd();
            }
        }

        /// The floor struck: cracks, a wave, dust; `big`: lumps of it up too.
        void TbSlam(V2 at, float R, float a, int seed, bool glow, bool big)
        {
            if (a > Game.SlamFx)
                return;
            float w = Mathf.Clamp01(1f - a / 0.4f), grow = KnUp(a / 0.32f), fade = Mathf.Clamp01((Game.SlamFx - a) / 0.7f);
            EfBegin(at, 6f);
            if (glow)
            {
                if (w > 0f)
                {
                    EfWave(at, R * grow, 22f * w, PunchTell.WithAlpha(0.4f * w));
                    EfPuff(at, 8f, R * 0.5f, PunchTell.WithAlpha(0.45f * w * w));
                }
                EfEnd();
                return;
            }
            EfDown();
            int n = big ? 11 : 7;
            Circle(at, R * 0.3f * KnUp(a / 0.08f), new Rgba(0.05f, 0.05f, 0.07f, 0.45f * fade), 26);
            for (int i = 0; i < n; i++)
            {
                float way = i * MathX.Tau / n + 0.3f * EfNoise(seed + i);
                V2 p = at;
                for (int k = 1; k <= 4; k++)
                {
                    V2 q = at + V2.FromAngle(way + 0.2f * EfNoise(seed + i * 9 + k)) * (R * (0.75f + 0.2f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f) * k / 4f);
                    Line(p, q, (big ? 4.6f : 3f) * (1f - 0.2f * k), new Rgba(0.04f, 0.04f, 0.06f, 0.85f * fade));
                    if (a < 0.5f)
                        Line(p, q, 1.6f, PunchTell.WithAlpha(1f - a / 0.5f));
                    p = q;
                }
            }
            EfUp();
            if (w > 0f)
            {
                EfWave(at, R * (0.25f + 0.75f * grow), (big ? 30f : 18f) * w, TbHot.WithAlpha(0.75f * w), 48);
                EfHoop(at, 3f, R * grow, 4f * w, Rgba.White.WithAlpha(w), 48);
            }
            float s = Mathf.Clamp01(a / 0.85f);
            for (int i = 0; s < 1f && i < n + 3; i++)
            {
                V2 q = at + V2.FromAngle(i * MathX.Tau / (n + 3) + 0.4f * EfNoise(seed + i * 3)) * (R * (0.35f + 0.65f * KnUp(s)));
                EfPuff(q, 6f + 14f * s, (big ? 13f : 8f) * (1f + s), TbDust.WithAlpha(0.4f * (1f - s)));
            }
            for (int i = 0; big && i < 12; i++)
            {
                float v = R * (0.7f + 0.5f * EfNoise(seed + i)), z = 4f + (120f + 50f * EfNoise(i * 7)) * a - 330f * a * a;
                if (z >= 0f)
                    EfBall(at + V2.FromAngle(i * 2.4f + seed) * (R * 0.2f + v * a), z, 4.4f + 1.6f * EfNoise(i * 3), new Rgba(0.34f, 0.35f, 0.42f), 5);
            }
            EfEnd();
        }

        /// A burst of short hot sticks off a blow.
        void TbSparks(V2 at, float z, float a, float way, bool glow)
        {
            const float Life = 0.22f;
            if (a > Life)
                return;
            float u = a / Life, f = 1f - u;
            EfBegin(at, z);
            if (glow)
                EfPuff(at, z, 30f * f, TbHot.WithAlpha(0.6f * f));
            else
                for (int i = 0; i < 9; i++)
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 9f + way);
                    EfStick(TbAt(at + d * (8f + 26f * KnUp(u)), z + 6f * (i % 3 - 1)), TbAt(at + d * (14f + 38f * KnUp(u)), z + 12f * (i % 3 - 1)), 3.6f * f, 0.4f, Rgba.White, TbHot.WithAlpha(0.3f));
                }
            EfEnd();
        }

        /// Its shoulder plates, knocked off the way `way`: they tumble, land and lie there a moment.
        void TbPlates(V2 at, float a, float way)
        {
            float fade = Mathf.Clamp01((Game.SlamPlatesFx - a) / 0.4f);
            for (int i = 0; i < 6; i++)
            {
                V2 d = V2.FromAngle(way + (i - 2.5f) * 0.42f);
                float land = 0.62f + 0.05f * i, u = Mathf.Min(a, land) / land, left = 1f - u;
                V2 p = at + d * ((46f + 9f * (i % 3)) * KnUp(u));
                float z = 3f + left * 34f + 90f * u * left, size = 8.5f - 1.6f * (i % 3), tilt = left * 0.9f;
                V2.Axes(way + i * 1.3f + 9f * u, out V2 f, out V2 n);
                Vector3 c = TbAt(p, z), x = new Vector3(f.X, f.Y, tilt) * size;
                float wide = new Vector3(n.X, n.Y, -tilt * 0.6f).magnitude * size * 0.7f;
                EfBegin(p, z);
                EfStick(c - x, c + x, wide * 1.7f, wide * 1.2f, MsSteel.Mix(MsBoot, 0.45f).WithAlpha(fade), ThugPlate.Mix(MsBoot, 0.25f).WithAlpha(fade));
                EfStick(c - x * 0.8f, c + x * 0.8f, 2f, 2f, Rgba.White.WithAlpha(0.3f * fade), Rgba.White.WithAlpha(0.15f * fade));
                EfEnd();
            }
        }

        /// The rush: the dust off its feet, the air streaking past it.
        void TbRun(Enemy e, float t)
        {
            V2.Axes(e.Facing, out V2 f, out V2 side);
            EfBegin(e.Disp, 20f);
            for (int i = 0; i < 8; i++)
            {
                float u = Mathf.Repeat(t * 5f + i / 8f, 1f);
                EfPuff(e.Disp - f * (18f + 90f * u) + side * (12f * EfNoise(i * 5)), 5f + 12f * u, 9f + 10f * u, TbDust.WithAlpha(0.42f * (1f - u)));
            }
            for (int i = 0; i < 7; i++)
            {
                float u = Mathf.Repeat(t * 6f + i * 0.37f, 1f), z = 12f + 6f * (i % 4);
                V2 p = e.Disp + side * ((i - 3f) * 7f) + f * (18f - 70f * u);
                EfStick(TbAt(p, z), TbAt(p - f * 46f, z), 2.2f, 0.3f, Rgba.White.WithAlpha(0.5f * (1f - u)), Rgba.White.WithAlpha(0f));
            }
            EfEnd();
        }
    }
}
