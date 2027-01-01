using UnityEngine;

namespace Arena
{
    /// The Spirit Fan in the 3D view: Updraft and the Great Fan (rules: Core/SpiritFan.cs, Core/GreatFan.cs; what was picked: Docs/SpiritFanRework.md).
    ///   - The body's moves are NinjaMoves.cs's (NjFire: draw, lift, downburst) and NinjaAlts.cs's, begun as FxKind.FanStep and GreatFan come in.
    ///   - DrawFans: the air the fan drags behind it; the cone of wind hauled back to it; the scoop along the floor and the whirlwind (FanWhirl); the column of
    ///     air coming down and the print it leaves (FanDownburst); the ghost fan over your head, the wave it sends out (GreatFanSweep) and the darts it makes of
    ///     the shots it catches; a clap of light on whoever is hit (FanHit). The healed are OrbMoves.cs's (FxKind.OrbHeal).
    ///   - FanFeel: how your own feel.
    /// With Visual effects off: rings and cones on the floor, the darts, the ghost fan. The view from above (retired) gets flat ones.
    public partial class ArenaApp
    {
        static readonly Rgba SfCore = new Rgba(0.93f, 1f, 0.97f), SfHot = new Rgba(0.6f, 1f, 0.82f), SfMid = new Rgba(0.2f, 0.84f, 0.62f), SfDeep = new Rgba(0.04f, 0.42f, 0.36f), SfGold = new Rgba(1f, 0.85f, 0.46f),
            SfDust = new Rgba(0.55f, 0.66f, 0.62f), SfPaper = new Rgba(0.98f, 0.95f, 0.86f);
        readonly Vector3[] sfWay = new Vector3[16];  // the ribbon being laid (SfRib)

        // --- Feel ----------------------------------------------------------------------------------------------------------------

        float sfFeltAt = -9f;
        int sfFelt = -1;

        /// Juice's new-effects pass: your own swings landing; and a swing a parry took back is seen no more.
        void FanFeel(Effect fx, Player me)
        {
            if (fx.Kind == FxKind.FanStep)
            {
                int code = Mathf.RoundToInt(fx.Radius);
                if (code % 10 != Game.FanBroken)
                    return;
                foreach (var old in FxOf(FxKind.FanStep))
                    if (old != fx && Mathf.RoundToInt(old.Radius) / 10 == code / 10)
                        old.T = old.Dur;
                return;
            }
            bool burst = fx.Kind == FxKind.FanDownburst, sweep = fx.Kind == FxKind.GreatFanSweep;
            if (me == null || !burst && !sweep && fx.Kind != FxKind.FanHit)
                return;
            bool mine = (int)fx.Pos2.X == game.MyId;
            if (burst || sweep)
            {
                if (mine)
                    OrbBlow(0f, 11f);  // ClipFeel.cs
                else if (trauma < 0.3f && me.Pos.CloserThan(fx.Pos, 500f))
                    Shake(0.1f);
                return;
            }
            int step = Mathf.RoundToInt(fx.Pos2.Y);
            if (!mine || step == sfFelt && juiceClock - sfFeltAt < 0.35f)
                return;  // (one blow a swing, however many it hits)
            sfFelt = step; sfFeltAt = juiceClock;
            switch (step)
            {
                case Game.FanDraw: OrbBlow(0.02f, 2f); break;
                case Game.FanLift: OrbBlow(0.03f, 4f); break;
                default: ClipHold(0.09f); break;  // (the Downburst and the Great Fan rattle whether they hit or not)
            }
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of the Spirit Fans'.
        void DrawFans(float t)
        {
            if (!Ef3D)
            {
                DrawFansFlat();
                return;
            }
            foreach (var fx in FxOf(FxKind.FanStep))
            {
                int code = Mathf.RoundToInt(fx.Radius);
                if (fx.T >= fx.Dur || !game.Players.TryGetValue(code / 10, out var p))
                    continue;
                switch (code % 10)
                {
                    case Game.FanDraw: SfDrawn(fx, p); break;
                    case Game.FanLift: SfScoop(fx); break;
                    case Game.FanBurst: SfFall(fx, p); break;
                }
            }
            foreach (var fx in FxOf(FxKind.FanWhirl))
                if (fx.T < fx.Dur)
                    SfWhirl(fx, t);
            foreach (var fx in FxOf(FxKind.FanDownburst))
                SfBurst(fx.Pos, fx.Radius, fx.T, 5);
            foreach (var fx in FxOf(FxKind.GreatFanSweep))
                SfWave(fx);
            foreach (var p in game.Players.Values)
                if (p.Weapon != null && p.Weapon.Id == WeaponId.SpiritFan && !p.Downed && p.VanishT <= 0f)
                    SfHand(p);
            foreach (var fx in FxOf(FxKind.FanHit))
                SfClap(Orb3(fx.Pos, 22f), fx.Radius * (fx.Pos2.Y == Game.FanSteps ? 1.5f : 1f), fx.T, SfHot);
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.GustShot)
                {
                    float age = Mathf.Max(0f, b.Life0 - b.Life);
                    SfDart(Orb3(b.Pos, 24f), b.Vel.Normalized(), 1f - OrbLin(age, 0.7f * b.Life0, b.Life0));
                    if (fxOn)
                        SfClap(Orb3(b.Pos - b.Vel * age, 24f), 13f, age, SfGold);  // (an enemy's shot, until now)
                }
        }

        /// The view from above: cones, rings, darts.
        void DrawFansFlat()
        {
            foreach (var fx in FxOf(FxKind.FanStep))
            {
                int code = Mathf.RoundToInt(fx.Radius);
                if (code % 10 == Game.FanDraw && fx.T < 0.45f && game.Players.TryGetValue(code / 10, out var p))
                    TtCone(fx.Pos, (fx.Pos2 - fx.Pos).Angle, Game.FanDrawHalf, Game.FanReachOf(p) * (1f - fx.T), SfHot.WithAlpha(0.2f * (1f - fx.T / 0.45f)));
            }
            foreach (var fx in FxOf(FxKind.FanWhirl))
                for (int k = 0; k < 4; k++)
                    Arc(fx.Pos, 20f + 11f * k, 3f, SfHot.WithAlpha(0.7f * (1f - fx.T / fx.Dur)), 24, fx.T * (15f - 2f * k) + k, 3.6f);
            foreach (var fx in FxOf(FxKind.FanDownburst))
                if (fx.T < 0.5f)
                    Arc(fx.Pos, fx.Radius * OrbEase(fx.T, 0f, 0.32f), 5f, SfHot.WithAlpha(1f - fx.T / 0.5f), 48);
            foreach (var fx in FxOf(FxKind.GreatFanSweep))
                Arc(fx.Pos, fx.Radius * OrbEase(fx.T, 0f, 0.4f), 8f, SfHot.WithAlpha(1f - Mathf.Clamp01(fx.T / 0.5f)), 40, fx.Pos2.Y - Game.GreatFanHalf, 2f * Game.GreatFanHalf);
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.GustShot)
                {
                    V2 d = b.Vel.Normalized();
                    Line(b.Pos - d * 22f, b.Pos + d * 8f, 4f, SfHot);
                }
        }

        // --- Updraft -------------------------------------------------------------------------------------------------------------

        /// The Draw: the air of a whole cone runs back to the fan.
        void SfDrawn(Effect fx, Player p)
        {
            float d = OrbLin(fx.T, 0.1f, 0.42f);
            if (d <= 0f || d >= 1f)
                return;
            V2 o = fx.Pos;
            float f = Mathf.Sin(MathX.Pi * Mathf.Pow(d, 0.7f)), far = Game.FanReachOf(p) + 10f, half = Game.FanDrawHalf, aim = (fx.Pos2 - o).Angle;
            EfBegin(o);
            EfDown();
            for (int i = 0; i < 12; i++)
                VTri(o + V2.FromAngle(aim) * 16f, SfHot.WithAlpha(0.3f * f), o + V2.FromAngle(aim - half + 2f * half * i / 12f) * far, SfMid.WithAlpha(0.04f * f), o + V2.FromAngle(aim - half + 2f * half * (i + 1) / 12f) * far, SfMid.WithAlpha(0.04f * f));
            for (int s = -1; s <= 1; s += 2)
                Line(o + V2.FromAngle(aim + half * s) * 30f, o + V2.FromAngle(aim + half * s) * far, 2f, SfHot.WithAlpha(0.5f * f));
            EfUp();
            if (fxOn)
                for (int j = 0; j < 3; j++)
                    EfWave(o, Mathf.Lerp(far, 44f, OrbLin(d, 0.1f * j, 0.75f + 0.1f * j)), 30f, SfHot.WithAlpha(0.6f * f), 26, aim - half, 2f * half, -0.5f);
            EfEnd();
            if (!fxOn)
                return;
            int n = fxReduced ? 10 : 26;
            for (int i = 0; i < n; i++)
            {
                float a = half * (-0.97f + 1.94f * OrbRnd(i)), z = 5f + 52f * OrbRnd(i + 30), late = 0.3f * OrbRnd(i + 60), u = OrbLin(d, late, late + 0.7f), bend = (OrbRnd(i + 90) - 0.5f) * 50f, out0 = far * (0.97f - 0.23f * OrbRnd(i + 12));
                float from = Mathf.Max(0f, u - 0.3f);
                for (int k = 0; k <= 7; k++)
                {
                    float q = Mathf.Lerp(from, u, k / 7f);
                    V2 w = V2.FromAngle(aim + a * (1f - 0.35f * q));
                    sfWay[k] = Orb3(o + w * Mathf.Lerp(out0, 24f, q) + w.Orthogonal() * (bend * Mathf.Sin(MathX.Pi * q)), Mathf.Lerp(z, 32f, q));
                }
                SfRib(7, 5f, Mathf.Min(1f, 5f * (1f - u)), SfHot, u - from);
            }
        }

        /// The Lift, from the fan: wind scooped along the floor to where they stand, and up.
        void SfScoop(Effect fx)
        {
            if (!fxOn || fx.T < 0.06f || fx.T > 0.38f)
                return;
            float u = OrbLin(fx.T, 0.08f, 0.22f), f = 1f - OrbLin(fx.T, 0.22f, 0.38f);
            V2 dir = (fx.Pos2 - fx.Pos).Normalized(), side = dir.Orthogonal();
            for (int i = 0; i < 9; i++)
            {
                float y = (i - 4) * 6f;
                V2 a = fx.Pos + dir * 18f + side * (y * 0.5f), b = fx.Pos2 + side * (y * 1.3f);
                for (int k = 0; k <= 9; k++)
                {
                    float q = u * k / 9f;
                    sfWay[k] = Orb3(V2.Lerp(a, b, q), 4f + 44f * q * q * q + 5f * OrbRnd(i));
                }
                SfRib(9, 6f, f, SfHot, u);
            }
        }

        static float SfWide(float u, float t) => 15f + 34f * u * u + 6f * Mathf.Sin(u * 5f - t * 9f);

        /// The whirlwind they turn in, until it's brought down.
        void SfWhirl(Effect fx, float clock)
        {
            V2 c = fx.Pos;
            float t = fx.T, on = OrbSoft(t, -0.05f, 0.1f) * (1f - OrbLin(t, fx.Dur - 0.12f, fx.Dur)), wide = fx.Radius / 80f;
            foreach (var down in FxOf(FxKind.FanDownburst))
                if (down.Pos2.X == fx.Pos2.X && down.T < t)
                    on *= 1f - OrbLin(down.T, 0f, 0.05f);
            if (on <= 0.01f)
                return;
            EfBegin(c);
            EfDown();
            FanGradient(c, 66f * wide, SfMid.WithAlpha(0.4f * on), SfDeep.WithAlpha(0f), 36);
            for (int k = 0; k < 5; k++)
                Arc(c, (20f + 9f * k) * wide, 3f - 0.35f * k, SfHot.WithAlpha((0.9f - 0.14f * k) * on), 30, t * (15f - 1.6f * k) + k * 1.9f, 3.6f);
            EfUp();
            EfEnd();
            if (!fxOn)
                return;
            float high = 128f * OrbEase(t, -0.02f, 0.22f);
            for (int k = 0; k < 9; k++)
            {
                float a = k * MathX.Tau / 9f, lo = MathX.Fmod(OrbRnd(k) + t * 1.5f, 1f) * 1.3f - 0.3f, u0 = Mathf.Max(0f, lo), u1 = Mathf.Min(1f, lo + 0.5f);
                for (int i = 0; i <= 11; i++)
                {
                    float u = Mathf.Lerp(u0, u1, i / 11f);
                    sfWay[i] = SfSpin(c, wide, high, u, a + u * 7.5f + t * 15f, SfWide(u, t), t);
                }
                SfRib(11, 8f, on, k % 3 == 0 ? SfGold : SfHot, u1 - u0);
            }
            for (int k = 0; k < 5; k++)
            {
                float u = MathX.Fmod(k / 5f + t * 1.7f, 1f);
                OrbHoop(SfSpin(c, wide, high, u, 0f, 0f, t), SfWide(u, t) * wide, t * 15f + k, 0.12f, 2.6f, SfCore.WithAlpha(0.7f * on * Mathf.Sin(MathX.Pi * u)), 24, 0.7f);
            }
            for (int i = 0; i < (fxReduced ? 5 : 14); i++)
            {
                float u = MathX.Fmod(OrbRnd(i) + t * 0.9f, 1f), a = OrbRnd(i + 20) * MathX.Tau + t * 13f;
                SfLeaf(SfSpin(c, wide, high, u, a, SfWide(u, t) + 10f, t), a * 1.3f + i, 4.6f, on * Mathf.Sin(MathX.Pi * u), i % 3 == 0 ? SfGold : SfMid);
                SfPuff(c + V2.FromAngle(a * 0.8f + 1f) * ((26f + 16f * OrbRnd(i + 5)) * wide), 5f, 11f, 0.16f * on);
            }
        }

        /// A point on the whirlwind, `u` of the way up it, `r` out at `a`; its top sways.
        static Vector3 SfSpin(V2 c, float wide, float high, float u, float a, float r, float t) =>
            Orb3(c + new V2(7f * Mathf.Sin(t * 6f + u * 3f) * u, 0f) + V2.FromAngle(a) * (r * wide), 2f + high * u);

        /// The Downburst on its way: where it'll land, a column of air, and the fan's shape on top of it.
        void SfFall(Effect fx, Player p)
        {
            float land = Game.FanLands[Game.FanBurst], t = fx.T, fall = OrbLin(t, land - 0.12f, land), f = 1f - OrbLin(t, land, land + 0.16f), R = Game.FanBurstRadius(p), al = f * OrbLin(t, 0f, 0.1f);
            if (f <= 0f)
                return;
            V2 c = fx.Pos2;
            EfBegin(c);
            EfDown();
            Arc(c, R, 2.4f, SfHot.WithAlpha(0.9f * al), 52);
            Arc(c, R * (1f - 0.9f * OrbLin(t, 0f, land)), 2f, SfCore.WithAlpha(al), 44);
            EfUp();
            EfEnd();
            if (!fxOn || fall <= 0f)
                return;
            float z = Mathf.Lerp(150f, 4f, fall * fall);
            for (int i = 0; i < 22; i++)
            {
                V2 at = c + V2.FromAngle(OrbRnd(i) * MathX.Tau) * (0.8f * R * Mathf.Sqrt(OrbRnd(i + 30)));
                EfStick(Orb3(at, z), Orb3(at, z + 30f + 60f * OrbRnd(i + 50)), 4.4f, 0.4f, SfCore.WithAlpha(0.9f * f), SfHot.WithAlpha(0f));
            }
            SfFan(Orb3(c, z + 8f), new Vector3(0.1f, 1f, 0f), new Vector3(-1f, 0.1f, 0f), 0.945f * R, MathX.Pi * 0.999f, 0.75f * f * OrbLin(fall, 0f, 0.3f), 24);
        }

        /// It lands: rings, dust, streaks, and the print of an open fan on the floor.
        void SfBurst(V2 at, float R, float age, int seed)
        {
            if (age > 0.95f)
                return;
            float e = OrbEase(age, 0f, 0.32f), k = OrbLin(age, 0f, 0.42f), f = 1f - OrbLin(age, 0.12f, 0.95f);
            EfBegin(at);
            EfDown();
            FanGradient(at, R * Mathf.Min(1f, e * 1.3f), SfHot.WithAlpha(0.55f * f), SfMid.WithAlpha(0.1f * f), 44);
            const int N = 24;
            for (int i = 0; i < N; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / N), d1 = V2.FromAngle((i + 1) * MathX.Tau / N);
                float r = R * e;
                if (i % 2 == 0)
                    VQuad(at + d * (r * 0.3f), SfCore.WithAlpha(0.3f * f), at + d1 * (r * 0.3f), SfCore.WithAlpha(0.3f * f), at + d1 * (r * 0.94f), SfHot.WithAlpha(0.26f * f), at + d * (r * 0.94f), SfHot.WithAlpha(0.26f * f));
                Line(at + d * (r * 0.3f), at + d * (r * 0.97f), 1.6f, SfCore.WithAlpha(0.75f * f));
            }
            Arc(at, R * 0.3f * e, 2.4f, SfGold.WithAlpha(0.9f * f), 40);
            Arc(at, R * 0.72f * e, 1.4f, SfCore.WithAlpha(0.6f * f), 48);
            Arc(at, R * e, 3f, SfGold.WithAlpha(0.9f * f), 56);
            EfUp();
            if (k < 1f && fxOn)
            {
                EfWave(at, R * e, 44f * (1f - k) + 4f, SfHot.WithAlpha(0.85f * (1f - k)), 52, 0f, MathX.Tau, 0.7f);
                EfWave(at, R * 0.6f * e, 62f * (1f - k), SfMid.WithAlpha(0.55f * (1f - k)), 44, 0f, MathX.Tau, 0.5f);
            }
            EfEnd();
            if (!fxOn)
                return;
            for (int i = 0; i < 18; i++)
            {
                float v = OrbLin(age, 0f, 0.55f + 0.3f * OrbRnd(i + seed + 3));
                SfPuff(at + V2.FromAngle((i + 0.6f * OrbRnd(i + seed)) * MathX.Tau / 18f) * (R * (0.45f + 0.75f * OrbEase(v, 0f, 1f))), 5f + 16f * v, 8f + 15f * v, 0.34f * (1f - v));
            }
            if (k < 1f)
                for (int i = 0; i < 16; i++)
                {
                    float far = R * (0.8f + 0.5f * OrbRnd(i + seed + 80)), a = e * (0.15f + 0.75f * k);
                    V2 d = V2.FromAngle((i + 0.7f * OrbRnd(i + seed + 9)) * MathX.Tau / 16f), s = d.Orthogonal();
                    for (int j = 0; j <= 5; j++)
                    {
                        float u = Mathf.Lerp(a, e, j / 5f);
                        sfWay[j] = Orb3(at + d * (far * u) + s * (22f * u * u), 6f + 20f * OrbRnd(i + seed + 40) * u);
                    }
                    SfRib(5, 5f * (1f - k), 1f - k, SfHot, e - a);
                }
        }

        // --- The Great Fan ---------------------------------------------------------------------------------------------------------

        /// What a Ninja's own fan is doing: the ghost of it over their head, and the air it drags.
        void SfHand(Player p)
        {
            var b = NjOf(p);
            if (b.Kind != 1 || b.Clip == null)
                return;
            float t = KtClock - b.At;
            if (b.Alt && t < 1.25f)
            {
                var fx = CmFx(FxKind.GreatFan, p, 0);
                SfGhost(p, b.Clip, t, fx == null ? 1f : fx.Radius / Game.GreatFanReach);
            }
            if (fxOn && t > 0.02f && t < b.Clip.End)
                SfSwish(p, b.Clip, t);
        }

        void SfGhost(Player p, KtClip c, float t, float big)
        {
            float al = OrbLin(t, 0.12f, 0.2f) * (1f - OrbLin(t, 0.94f, 1.2f)), R = (26f + 104f * OrbEase(t, 0.18f, 0.42f)) * big, open = OrbEase(t, 0.16f, 0.44f);
            if (al <= 0.01f)
                return;
            if (fxOn)
                for (int g = 3; g >= 1 && t > 0.56f && t < 0.9f; g--)  // where it was a moment ago
                {
                    float was = t - 0.016f * g;
                    Vector3 o1 = SfInHand(p, c, was, 0f), a1 = (SfInHand(p, c, was, 1f) - o1).normalized;
                    SfFan(o1, a1, SfAcross(a1, 1f), R * 0.98f, open, 0.16f * al * (4 - g) / 3f, 10);
                }
            Vector3 o = SfInHand(p, c, t, 0f), along = (SfInHand(p, c, t, 1f) - o).normalized, side = SfAcross(along, OrbSoft(t, 0.46f, 0.6f));
            KtAxes(p.Aim, out V2 dir, out V2 right);
            if (t < 0.46f)  // growing: stood up over the head, its face to the camera
            {
                V2 back = dir * 0.1f - right * 0.25f;
                along = Vector3.Lerp(along, new Vector3(back.X, back.Y, 1f).normalized, 0.7f).normalized;
                side = new Vector3(1f, 0f, -along.x / Mathf.Max(0.2f, along.z)).normalized;
            }
            SfFan(o, along, side, R, 1.02f * open + 0.04f, al, 14);
            V2 under = OrbXY(o);
            EfBegin(under);
            EfDown();
            FanGradient(under, 90f * big, SfMid.WithAlpha(0.35f * al), SfMid.WithAlpha(0f), 32);
            EfUp();
            EfEnd();
            if (!fxOn)
                return;
            if (t < 0.56f)
                for (int i = 0; i < 16; i++)  // the air drawn up into it
                {
                    float u = MathX.Fmod(OrbRnd(i) + t * 2f, 1f), from = Mathf.Max(0f, u - 0.25f), an = OrbRnd(i + 20) * MathX.Tau;
                    for (int k = 0; k <= 6; k++)
                    {
                        float q = Mathf.Lerp(from, u, k / 6f);
                        sfWay[k] = Orb3(p.Disp + V2.FromAngle(an + 2f * q) * (92f * (1f - q)), 6f + 90f * q * OrbRnd(i + 40));
                    }
                    SfRib(6, 4f, al * (1f - u), SfHot, u - from);
                }
            SfClap(Orb3(p.Disp + right * 10f, 110f), 34f, t - 0.44f, SfGold);
        }

        /// Across the ghost fan, which points `along`: nearly upright as it's raised, laid over (`lay` 1) for the sweep.
        static Vector3 SfAcross(Vector3 along, float lay)
        {
            var m = new Vector3(-along.y, along.x, 0f);
            m = m.sqrMagnitude < 0.01f ? new Vector3(0f, 1f, 0f) : m.normalized;
            Vector3 tall = Vector3.Cross(along, m).normalized;
            if (tall.z < 0f)
                tall = -tall;
            return (m * Mathf.Lerp(0.95f, 0.62f, lay) + tall * Mathf.Lerp(0.3f, 0.78f, lay)).normalized;
        }

        /// The sweep's wave of wind, out over everything in front.
        void SfWave(Effect fx)
        {
            float k = OrbLin(fx.T, 0f, 0.55f), half = Game.GreatFanHalf, aim = fx.Pos2.Y, start = aim - half, big = fx.Radius / Game.GreatFanReach;
            if (k >= 1f)
                return;
            V2 o = fx.Pos;
            float f = 1f - k * k, r = (30f + 235f * OrbEase(k, 0f, 0.8f)) * big;
            EfBegin(o);
            EfDown();
            for (int i = 0; i < 20; i++)
            {
                V2 d = V2.FromAngle(start + 2f * half * i / 20f), d1 = V2.FromAngle(start + 2f * half * (i + 1) / 20f);
                VQuad(o + d * (r * 0.4f), SfMid.WithAlpha(0f), o + d1 * (r * 0.4f), SfMid.WithAlpha(0f), o + d1 * r, SfHot.WithAlpha(0.42f * f), o + d * r, SfHot.WithAlpha(0.42f * f));
            }
            EfUp();
            if (fxOn)
            {
                EfWave(o, r, 74f * f, SfHot.WithAlpha(0.9f * f), 48, start, 2f * half, 0.8f);
                EfWave(o, r * 0.82f, 52f * f, SfMid.WithAlpha(0.65f * f), 42, start, 2f * half, 0.8f);
                EfWave(o, r * 0.6f, 34f * f, SfHot.WithAlpha(0.4f * f), 36, start, 2f * half, 0.8f);
            }
            EfEnd();
            if (!fxOn)
                return;
            int n = fxReduced ? 14 : 40;
            for (int i = 0; i < n; i++)
            {
                float a = start + 2f * half * (i + OrbRnd(i)) / n, sp = 0.72f + 0.34f * OrbRnd(i + 7), z = 6f + 62f * OrbRnd(i + 14), u = OrbEase(k, 0f, 0.85f) * sp, from = Mathf.Max(0f, u - 0.34f);
                V2 d = V2.FromAngle(a), s = d.Orthogonal();
                for (int j = 0; j <= 7; j++)
                {
                    float q = Mathf.Lerp(from, u, j / 7f);
                    sfWay[j] = Orb3(o + d * ((24f + 250f * q) * big) - s * (17f * Mathf.Sin(q * 4f + i)), z * (0.5f + 0.7f * q));
                }
                SfRib(7, i % 4 == 0 ? 8f : 4.6f, f, i % 5 == 0 ? SfGold : SfHot, u - from);
                if (i % 2 != 0)
                    continue;
                V2 at = o + d * ((20f + 250f * OrbEase(k, 0f, 1f) * sp) * big);
                SfLeaf(Orb3(at, z + 20f * Mathf.Sin(k * 5f + i)), i + fx.T * 12f, 5f, f, i % 4 == 0 ? SfGold : SfMid);
                SfPuff(at, 7f + 12f * k, 12f + 14f * k, 0.24f * f);
            }
        }

        /// This player's newest swing, or null.
        Effect SfStepFx(int id)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.FanStep))
                if (fx.T < fx.Dur && Mathf.RoundToInt(fx.Radius) / 10 == id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        // --- Pieces --------------------------------------------------------------------------------------------------------------

        /// Where along the fan in hand (0 its pivot, 1 its edge) a point is, `t` s into that move.
        static Vector3 SfInHand(Player p, KtClip c, float t, float along)
        {
            float u = HeroUnit(p);
            Vector3 h = new Vector3(c.At(KtHand, t, 13f), c.At(KtHand + 1, t, 15f), c.At(KtHand + 2, t, 33f)) + KtWay(c.At(KtBlade, t, 0f), c.At(KtBlade + 1, t, 0f)) * (17f * along);
            V2 o = new V2(h.x, h.y).Rotated(c.At(KtYaw, t, 0f) * Mathf.Deg2Rad) * u;
            KtAxes(p.Aim, out V2 dir, out V2 right);
            return Orb3(p.Disp + dir * o.X + right * o.Y, Mathf.Max(1f, (h.z + c.At(KtUp, t, 0f)) * u));
        }

        /// The air it drags behind it when it's swung hard.
        void SfSwish(Player p, KtClip c, float t)
        {
            const int N = 12;
            const float Len = 0.1f;
            for (int i = 0; i < N; i++)
            {
                float a = t - Len * i / N, b = t - Len * (i + 1f) / N;
                if (b < 0f)
                    break;
                Vector3 p0 = SfInHand(p, c, a, 1.25f), p1 = SfInHand(p, c, b, 1.25f);
                float al = Mathf.Clamp01(((p0 - p1).magnitude / (Len / N) - 260f) / 500f);
                if (al <= 0.02f)
                    continue;
                float f0 = (1f - i / (float)N) * al, f1 = (1f - (i + 1f) / N) * al;
                EfSolidAt(OrbXY(p0));
                EfQuadCam(EfCam(SfInHand(p, c, a, 0.35f)), EfCam(p0), EfCam(p1), EfCam(SfInHand(p, c, b, 0.35f)), EfInk(SfMid.WithAlpha(0f)), EfInk(SfHot.WithAlpha(0.75f * f0)), EfInk(SfHot.WithAlpha(0.75f * f1)), EfInk(SfMid.WithAlpha(0f)));
                EfSolidDone();
                EfStick(p0, p1, 3.4f * f0, 3.4f * f1, SfCore.WithAlpha(f0), SfCore.WithAlpha(f1));
            }
        }

        /// A ribbon of wind along sfWay[0..n]: thin ends, a bright heart. `len`: how much of its way it covers (0: none yet).
        void SfRib(int n, float w, float al, Rgba col, float len)
        {
            if (al <= 0.01f || len < 0.001f)
                return;
            for (int i = 1; i <= n; i++)
            {
                Vector3 q = sfWay[i - 1], p = sfWay[i];
                float s0 = Mathf.Sin(MathX.Pi * Mathf.Pow((i - 1f) / n, 1.5f)), s1 = Mathf.Sin(MathX.Pi * Mathf.Pow(i / (float)n, 1.5f));
                EfStick(q, p, w * s0 + 0.3f, w * s1 + 0.3f, col.WithAlpha(0.55f * al * s0), col.WithAlpha(0.55f * al * s1));
                EfStick(q, p, w * 0.36f * s0 + 0.2f, w * 0.36f * s1 + 0.2f, SfCore.WithAlpha(0.95f * al * s0), SfCore.WithAlpha(0.95f * al * s1));
            }
        }

        /// A leaf: two thin halves, turning.
        void SfLeaf(Vector3 p, float way, float s, float a, Rgba col)
        {
            if (a <= 0.01f)
                return;
            p.z = Mathf.Max(1f, p.z);
            Vector3 d = OrbFace(way) * s, n = OrbFace(way + MathX.Pi / 2f) * (s * 0.34f);
            Color c = EfInk(col.WithAlpha(a)), e = EfInk(SfCore.WithAlpha(a));
            EfSolidAt(OrbXY(p));
            EfTriCam(EfCam(p - d), EfCam(p + n), EfCam(p + d), c, e, c);
            EfTriCam(EfCam(p - d), EfCam(p - n), EfCam(p + d), c, c, e);
            EfSolidDone();
        }

        void SfPuff(V2 c, float z, float r, float a)
        {
            if (a > 0.01f)
                EfPuff(c, z, r, SfDust.WithAlpha(a));
        }

        /// A hit: a clap of light and the air thrown off it.
        void SfClap(Vector3 p, float r, float age, Rgba col)
        {
            if (!fxOn || age < 0f || age > 0.2f)
                return;
            float k = age / 0.2f;
            EfPuff(OrbXY(p), p.z, r * 0.8f * (1f - k), col.WithAlpha(0.9f));
            OrbHoop(p, r * (0.4f + 1.1f * OrbEase(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 2.8f * (1f - k) + 0.4f, SfCore.WithAlpha(1f - k), 18);
            for (int i = 0; i < 7; i++)
            {
                Vector3 d = OrbFace(i * MathX.Tau / 7f + p.x);
                EfStick(p + d * (r * (0.5f + 1.1f * k)), p + d * (r * (0.8f + 1.7f * OrbEase(k, 0f, 1f))), 2.8f * (1f - k), 0.4f, SfCore.WithAlpha(1f - k), col.WithAlpha(1f - k));
            }
        }

        /// A shot that's yours now: a dart of wind.
        void SfDart(Vector3 p, V2 d, float a)
        {
            if (a <= 0.01f)
                return;
            var w = new Vector3(d.X, d.Y, 0f);
            EfStick(p - w * 40f, p, 0.5f, 7f, SfMid.WithAlpha(0f), SfHot.WithAlpha(0.7f * a));
            EfStick(p - w * 22f, p + w * 5f, 0.5f, 4f, SfHot.WithAlpha(0f), SfCore.WithAlpha(a));
            EfStick(p + w * 4f, p + w * 13f, 6f, 0.4f, SfCore.WithAlpha(a), SfHot.WithAlpha(a));
            EfPuff(OrbXY(p), p.z, 9f, SfHot.WithAlpha(0.4f * a));
        }

        /// The fan, big: `n` pleats of spirit paper round `o`, out along `along` and `side`, open `half` radians each way, a sun painted on it.
        void SfFan(Vector3 o, Vector3 along, Vector3 side, float R, float half, float al, int n)
        {
            if (al <= 0.01f || R < 1f)
                return;
            Vector3 up = Vector3.Cross(along, side).normalized;
            Rgba lite = SfPaper.Mix(SfHot, 0.5f), dark = SfHot.Mix(SfMid, 0.5f), rim = SfGold.WithAlpha(al), rib = SfDeep.WithAlpha(al);
            for (int i = 0; i < n; i++)
            {
                Vector3 d0 = SfPleat(along, side, up, half, i, n), d1 = SfPleat(along, side, up, half, i + 1, n);
                Rgba c = i % 2 == 0 ? lite : dark;
                float m = (i + 0.5f) / n * 2f - 1f, sun = 0.05f - m * m * 0.55f;
                Color a0 = EfInk(c.Mix(SfMid, 0.45f).WithAlpha(0.585f * al)), a1 = EfInk(c.WithAlpha(0.78f * al));
                EfSolidAt(OrbXY(o + (d0 + d1) * (0.35f * R)));
                EfQuadCam(SfOn(o, d0, 0.3f * R), SfOn(o, d1, 0.3f * R), SfOn(o, d1, R), SfOn(o, d0, R), a0, a0, a1, a1);
                if (sun > 0f)
                {
                    float h = Mathf.Sqrt(sun) * 1.05f;
                    Color s = EfInk(SfGold.WithAlpha(0.8f * al));
                    EfQuadCam(SfOn(o, d0, (0.68f - h) * R), SfOn(o, d1, (0.68f - h) * R), SfOn(o, d1, (0.68f + h) * R), SfOn(o, d0, (0.68f + h) * R), s, s, s, s);
                }
                EfSolidDone();
                EfStick(SfUpOff(o + d0 * R), SfUpOff(o + d1 * R), R * 0.035f, R * 0.035f, rim, rim);
                EfStick(SfUpOff(o + d0 * (0.3f * R)), SfUpOff(o + d1 * (0.3f * R)), R * 0.02f, R * 0.02f, rib, rib);
            }
            for (int i = 0; i <= n; i += 2)
            {
                bool end = i == 0 || i == n;
                EfStick(o, SfUpOff(o + SfPleat(along, side, up, half, i, n) * (0.99f * R)), R * (end ? 0.045f : 0.022f), R * 0.014f, rib, (end ? SfDeep : SfMid).WithAlpha(0.9f * al));
            }
            EfBall(OrbXY(o), o.z, R * 0.04f, rim, 8);
        }

        /// The fold between two pleats, a way out from the pivot.
        static Vector3 SfPleat(Vector3 along, Vector3 side, Vector3 up, float half, int i, int n)
        {
            float a = -half + 2f * half * i / n;
            return along * Mathf.Cos(a) + side * Mathf.Sin(a) + up * (i % 2 == 0 ? 0.035f : -0.035f);
        }

        static Vector3 SfUpOff(Vector3 p) { p.z = Mathf.Max(0.6f, p.z); return p; }

        Vector3 SfOn(Vector3 o, Vector3 d, float r) => EfCam(SfUpOff(o + d * r));
    }
}
