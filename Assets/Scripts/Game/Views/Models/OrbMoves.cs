using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Radiant Orb's ball of light and its Supernova in the 3D view (rules: Core/RadiantOrb.cs, Core/Supernova.cs; what was picked: Docs/RadiantOrbRework.md).
    ///   - The body's swings are SpellClips.cs's (OrbServe, OrbBackhand, OrbSpike, OrbNova), begun by SpellMoves.cs as FxKind.OrbSwing comes in.
    ///   - Where the ball is (OrbTick, once a frame) comes from those swings and the newest FxKind.OrbFlight: in the hand, thrown up for the smash, or on a
    ///     leg of its way, after whoever it's going for as they are on this screen. What floats over the palm is away for as long (OrbAway).
    ///   - DrawOrbs: the ball and its trail, a clap of light at every touch, the ring your own Spike will fill, the Spike landing, the healed, the Supernova.
    /// With Visual effects off: the ball, and plain rings on the floor. The view from above (retired) gets flat ones.
    public partial class ArenaApp
    {
        static readonly Rgba OrbCore = new Rgba(1f, 1f, 0.9f), OrbHot = new Rgba(1f, 0.87f, 0.42f), OrbMid = new Rgba(1f, 0.68f, 0.18f), OrbDeep = new Rgba(1f, 0.42f, 0.08f), OrbMend = new Rgba(0.45f, 1f, 0.55f);
        static readonly float[] OrbBig = { 8f, 11.5f, 17.5f };  // its size, step by step
        static readonly float[] OrbMeets = { 0.24f, 0.23f, 0.43f };  // s into each swing's clip that the hand meets it (SpellClips.cs)
        const float OrbTrailLife = 0.16f, OrbWait = 0.12f, OrbCaught = 0.15f;  // s: its trail; how long it waits where a leg ended for the next to come in; sinking into the palm

        struct OrbWas { public Vector3 P; public float T; }

        sealed class OrbBall
        {
            public bool Out, Shown;    // off the palm; to be drawn
            public Vector3 At;
            public float R, Fade = 1f;
            public readonly List<OrbWas> Path = new List<OrbWas>();
        }
        readonly Dictionary<int, OrbBall> orbBalls = new Dictionary<int, OrbBall>();

        /// Whether `p`'s orb is anywhere but floating over its palm.
        bool OrbAway(Player p) => orbBalls.TryGetValue(p.Id, out var b) && b.Out;

        static float OrbSoft(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float OrbLin(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float OrbEase(float t, float a, float b) { float u = 1f - OrbLin(t, a, b); return 1f - u * u * u; }
        static float OrbRnd(int i) => Hash01(i * 7 + 3);
        static V2 OrbXY(Vector3 v) => new V2(v.x, v.y);
        static Vector3 Orb3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
        /// A way in the plane that faces the camera.
        static Vector3 OrbFace(float a) => new Vector3(Mathf.Cos(a), -0.6f * Mathf.Sin(a), 0.8f * Mathf.Sin(a));

        /// A point by the body: `x` ahead of it, `y` to its right, `z` up.
        static Vector3 OrbBy(Player p, float x, float y, float z)
        {
            KtAxes(p.Aim, out V2 dir, out V2 side);
            return Orb3(p.Disp + dir * x + side * y, z);
        }

        // --- Where it is ---------------------------------------------------------------------------------------------------------

        /// The ball in the hand, `u` of the way from a swing's start to the hand meeting it.
        static Vector3 OrbHeld(Player p, int step, float u)
        {
            float lob = 4f * u * (1f - u);
            switch (step)
            {
                case Game.OrbServe: return OrbBy(p, Mathf.Lerp(12f, 21f, u), Mathf.Lerp(6f, 4f, u), Mathf.Lerp(30f, 40f, u) + 16f * lob);
                case Game.OrbBackhand: return OrbBy(p, Mathf.Lerp(14f, 23f, u), Mathf.Lerp(6f, -9f, u), 28f + 14f * lob);
                default: return OrbBy(p, Mathf.Lerp(14f, 34f, u), Mathf.Lerp(6f, 0f, u), Mathf.Lerp(28f, 68f, u) + 12f * lob);
            }
        }

        static float OrbHigh(int at) => at == Game.OrbToAlly ? 34f : at == Game.OrbDown ? 8f : 25f;

        /// Where a leg is `t` s in; `swing`: the one coming up at its end, if it has begun.
        Vector3 OrbOnLeg(Player p, Effect leg, float t, Effect swing)
        {
            Game.OrbUnpack(leg.Radius, out _, out int step, out int from, out int kind);
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, leg.Dur - Game.OrbTail)), arc = kind == Game.OrbDown || from == Game.OrbFromHand ? 0f : kind == Game.OrbToAlly ? 22f : kind == Game.OrbToHand ? 28f : 12f;
            Vector3 a = from == Game.OrbFromHand ? OrbHeld(p, step, 1f) : Orb3(leg.Pos, OrbHigh(from)), b;
            if (kind == Game.OrbToHand)
                b = swing != null ? OrbHeld(p, (int)swing.Pos2.Y, Mathf.Clamp01(swing.T / Mathf.Max(0.01f, swing.Radius))) : OrbBy(p, 14f, 6f, 28f);
            else
            {
                V2 to = leg.Pos2;
                if (kind == Game.OrbToFoe)  // (as it is on this screen)
                {
                    float near = 50f;
                    foreach (var e in game.Enemies.Values)
                        if (e.Disp.DistanceTo(leg.Pos2) < near)
                        {
                            near = e.Disp.DistanceTo(leg.Pos2);
                            to = e.Disp;
                        }
                }
                b = Orb3(to, OrbHigh(kind));
            }
            return Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, arc * 4f * u * (1f - u));
        }

        /// The newest of `p`'s, by its packed Radius (a flight) or by thousands (a Supernova).
        Effect OrbNewest(FxKind kind, int owner)
        {
            Effect best = null;
            foreach (var fx in FxOf(kind))
                if (fx.Kind == kind && (int)fx.Radius / 1000 == owner && fx.T < fx.Dur && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// Once a frame, before the bodies.
        void OrbTick()
        {
            foreach (var p in game.Players.Values)
            {
                orbBalls.TryGetValue(p.Id, out var b);
                if (p.Weapon == null || p.Weapon.Id != WeaponId.RadiantOrb || p.Downed)
                {
                    if (b != null)
                        orbBalls.Remove(p.Id);
                    continue;
                }
                if (b == null)
                    orbBalls[p.Id] = b = new OrbBall();
                OrbPlace(p, b);
                b.Path.RemoveAll(w => juiceClock - w.T > OrbTrailLife || w.T > juiceClock);
                if (b.Shown && b.Fade >= 1f)
                    b.Path.Add(new OrbWas { P = b.At, T = juiceClock });
            }
        }

        void OrbPlace(Player p, OrbBall b)
        {
            Effect leg = OrbNewest(FxKind.OrbFlight, p.Id), nova = OrbNewest(FxKind.Supernova, p.Id), swing = CmFx(FxKind.OrbSwing, p, 0), blast = CmFx(FxKind.SupernovaBlast, p, 0);
            if (swing != null && ((int)swing.Pos2.Y == Game.OrbBroken || swing.T > swing.Radius + OrbWait || leg != null && leg.T <= swing.T - swing.Radius + 0.02f))
                swing = null;  // (over, or its ball is off already)
            if (nova != null && (leg == null || nova.T <= leg.T) && (swing == null || nova.T <= swing.T))
                leg = swing = null;
            b.Out = nova != null || blast != null && blast.T < 0.2f;
            b.Shown = false;
            b.Fade = 1f;
            int step = 0, kind = Game.OrbToHand;
            float left = -9f;
            if (leg != null)
            {
                Game.OrbUnpack(leg.Radius, out _, out step, out _, out kind);
                left = leg.Dur - Game.OrbTail - leg.T;
            }
            if (leg != null && (left > 0f || kind != Game.OrbToHand && kind != Game.OrbDown && left > -OrbWait))
            {
                b.At = OrbOnLeg(p, leg, leg.T, swing);
                b.Out = b.Shown = true;
            }
            else if (swing != null)
            {
                b.At = OrbHeld(p, (int)swing.Pos2.Y, Mathf.Clamp01(swing.T / Mathf.Max(0.01f, swing.Radius)));
                b.Out = b.Shown = true;
            }
            else if (leg != null && kind == Game.OrbToHand && left > -OrbCaught)  // (caught: what floats over the palm takes over)
            {
                b.At = OrbBy(p, 14f, 6f, 28f);
                b.Fade = 1f + left / OrbCaught;
                b.Shown = true;
            }
            else if (leg != null && kind == Game.OrbDown)
                b.Out = true;
            b.R = OrbBig[Mathf.Clamp(step, 0, 2)];
            if (swing != null)
                b.R = Mathf.Lerp(leg == null || step == Game.OrbSpike ? OrbBig[0] : b.R, OrbBig[Mathf.Clamp((int)swing.Pos2.Y, 0, 2)], OrbSoft(swing.T / Mathf.Max(0.01f, swing.Radius), 0.4f, 1f));
            b.R *= Game.RadiantSize(p) / Game.RadiantRadius * b.Fade;
        }

        // --- How your own feels --------------------------------------------------------------------------------------------------

        /// Juice's new-effects pass (EffectFeel).
        void OrbFeel(Effect fx, Player me)
        {
            if (me == null)
                return;
            if (fx.Kind == FxKind.OrbFlight)
            {
                Game.OrbUnpack(fx.Radius, out int owner, out int step, out int from, out _);
                if (owner != game.MyId || from != Game.OrbFromHand && from != Game.OrbToFoe)
                    return;
                bool hand = from == Game.OrbFromHand;
                Hold(hand && step == Game.OrbBackhand ? 0.04f : 0.03f, 0.06f);
                Shake(hand ? 0.05f + 0.03f * step : 0.05f);
            }
            else if (fx.Kind == FxKind.OrbSpike || fx.Kind == FxKind.SupernovaBlast)
            {
                bool nova = fx.Kind == FxKind.SupernovaBlast;
                if ((int)fx.Pos2.X == game.MyId)
                {
                    Hold(nova ? 0.09f : 0.08f, 0.1f);
                    Shake(nova ? 0.42f : 0.3f);
                }
                else if (trauma < 0.3f && me.Pos.DistanceTo(fx.Pos) < 500f)
                    Shake(nova ? 0.15f : 0.08f);
            }
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of the Radiant Orbs'.
        void DrawOrbs(float t)
        {
            if (!Ef3D)
            {
                DrawOrbsFlat();
                return;
            }
            foreach (var fx in FxOf(FxKind.OrbHeal))
                if (fx.T < fx.Dur)
                    OrbMended(game.Players.TryGetValue((int)fx.Pos2.X, out var q) && !q.Downed ? q.Disp : fx.Pos, fx.T, (int)fx.Pos2.X * 13);
            foreach (var fx in FxOf(FxKind.Supernova))
                if (fx.T < fx.Dur)
                    OrbGather(fx);
            foreach (var p in game.Players.Values)
            {
                if (!orbBalls.TryGetValue(p.Id, out var b) || p.Downed || p.VanishT > 0f)
                    continue;
                if (p.Id == game.MyId)
                    OrbMark(p);
                if (!b.Shown)
                    continue;
                if (fxOn)
                    OrbTrailOf(b);
                OrbSun(b.At, b.R, juiceClock + p.Id, 1f, b.R > 4f);
            }
            foreach (var fx in FxOf(FxKind.OrbFlight))
                if (fxOn && fx.T < 0.2f && game.Players.TryGetValue((int)fx.Radius / 1000, out var p))
                {
                    Game.OrbUnpack(fx.Radius, out _, out int step, out int from, out _);
                    float big = Game.RadiantSize(p) / Game.RadiantRadius;
                    OrbClap(from == Game.OrbFromHand ? OrbHeld(p, step, 1f) : Orb3(fx.Pos, OrbHigh(from)), (step == Game.OrbSpike ? 34f : step == Game.OrbBackhand ? 26f : 20f) * big, fx.T);
                }
            foreach (var fx in FxOf(FxKind.OrbSpike))
                OrbBurst(fx.Pos, fx.Radius, fx.T, 5, 120f);
            foreach (var fx in FxOf(FxKind.SupernovaBlast))
            {
                OrbBurst(fx.Pos, fx.Radius, fx.T, 11, 230f);
                if (!fxOn || fx.T >= 0.5f)
                    continue;
                float k = fx.T / 0.5f, wide = fx.Radius / Game.SupernovaRadius;
                OrbHoop(Orb3(fx.Pos, 40f), (40f + 160f * OrbEase(k, 0f, 1f)) * wide, 0.4f, 0.35f, 5f * (1f - k), OrbCore.WithAlpha(1f - k), 40);
                OrbHoop(Orb3(fx.Pos, 40f), (30f + 130f * OrbEase(k, 0f, 1f)) * wide, -0.6f, -0.45f, 4f * (1f - k), OrbHot.WithAlpha(1f - k), 40);
            }
        }

        /// The view from above: the ball, and rings.
        void DrawOrbsFlat()
        {
            foreach (var b in orbBalls.Values)
                if (b.Shown)
                {
                    Circle(OrbXY(b.At), b.R * 1.9f, OrbMid.WithAlpha(0.25f), 24);
                    Circle(OrbXY(b.At), b.R, OrbHot, 20);
                    Circle(OrbXY(b.At), b.R * 0.5f, OrbCore, 14);
                }
            foreach (var fx in FxOf(FxKind.Supernova))
                Arc(fx.Pos, fx.Radius % 1000f, 2.4f, OrbHot.WithAlpha(0.8f), 48);
            foreach (var kind in new[] { FxKind.OrbSpike, FxKind.SupernovaBlast })
                foreach (var fx in FxOf(kind))
                    if (fx.T < 0.5f)
                        Arc(fx.Pos, fx.Radius * OrbEase(fx.T, 0f, 0.32f), 5f, OrbHot.WithAlpha(1f - fx.T / 0.5f), 48);
        }

        /// Your own Spike: the ring it will fill, at your cursor until the smash, a second one closing on its middle.
        void OrbMark(Player p)
        {
            var swing = CmFx(FxKind.OrbSwing, p, 0);
            if (swing == null || (int)swing.Pos2.Y != Game.OrbSpike || swing.T > swing.Radius + Game.OrbSmash)
                return;
            V2 at = game.RadiantGoal(p, p.AimAt);
            var leg = OrbNewest(FxKind.OrbFlight, p.Id);
            if (leg != null && (int)leg.Radius % 10 == Game.OrbDown && leg.T < swing.T)
                at = leg.Pos2;
            float r = Game.OrbSpikeRadius(p), k = Mathf.Clamp01(swing.T / (swing.Radius + Game.OrbSmash));
            EfBegin(at);
            EfDown();
            Circle(at, r, OrbMid.WithAlpha(0.16f), 48);
            Arc(at, r, 2.4f, OrbHot.WithAlpha(0.9f), 56);
            Arc(at, r * (1f - k), 2.4f, OrbCore, 40);
            EfUp();
            EfEnd();
        }

        /// The Supernova gathering, from the shove to the point it goes off from.
        void OrbGather(Effect fx)
        {
            float t = fx.T, R = fx.Radius % 1000f, pull = OrbLin(t, 0.24f, 0.88f);
            if (t >= Game.SupernovaBoom)
                return;
            V2 c = fx.Pos, from = fx.Pos2 + (c - fx.Pos2).Normalized() * 24f;
            Vector3 p = Orb3(V2.Lerp(from, c, OrbEase(t, 0.02f, Game.SupernovaFly)), 34f + 8f * pull);
            float big = R / Game.SupernovaRadius, size = 15f * big * (1f + 0.5f * OrbSoft(t, 0.1f, 0.3f)) * (1f - 0.86f * OrbSoft(t, 0.55f, 0.9f));
            EfBegin(c);
            EfDown();
            if (pull > 0f)
            {
                Circle(c, R, OrbDeep.WithAlpha(0.14f * pull), 48);
                if (fxOn)
                    FanGradient(c, R * (1f - 0.55f * pull), new Rgba(0.1f, 0.03f, 0f, 0.6f * pull), OrbDeep.WithAlpha(0f), 40);  // (the light going out of the floor)
                for (int k = 0; k < 3; k++)
                {
                    float u = MathX.Fmod(t * 2.4f + k / 3f, 1f);
                    Arc(c, R * (1f - u), 2.5f, OrbHot.WithAlpha(0.8f * u * Mathf.Min(1f, pull * 5f)), 48);
                }
            }
            Arc(c, R, 2.4f, OrbHot.WithAlpha(0.9f * OrbLin(t, 0.06f, 0.2f)), 56);
            EfUp();
            EfEnd();
            if (fxOn && t < 0.3f)
                for (int i = 0; i < 6; i++)  // the streak it flew out on
                {
                    Vector3 a = Orb3(V2.Lerp(from, c, OrbEase(t - 0.02f * i, 0.02f, Game.SupernovaFly)), 34f), b = Orb3(V2.Lerp(from, c, OrbEase(t - 0.02f * (i + 1), 0.02f, Game.SupernovaFly)), 34f);
                    float f0 = 1f - (i + 1) / 6f, f1 = 1f - i / 6f;
                    if (OrbBehind(b, ref a, p, size * 0.95f))
                        EfStick(b, a, 18f * f0, 18f * f1, OrbWake(f0, 0.6f), OrbWake(f1, 0.6f));
                }
            if (fxOn && pull > 0f)
            {
                for (int i = 0; i < 34; i++)  // light dragged in, spiralling
                {
                    float u = MathX.Fmod(OrbRnd(i) + t * 1.9f, 1f);
                    EfStick(OrbDrawn(c, p.z, R, i, Mathf.Max(0f, u - 0.14f)), OrbDrawn(c, p.z, R, i, u), 0.5f, 3.4f * (0.4f + u), OrbMid.WithAlpha(0f), OrbHot.WithAlpha(Mathf.Min(1f, 4f * u) * Mathf.Min(1f, pull * 6f)));
                }
                for (int k = 0; k < 3; k++)
                    OrbHoop(p, (18f + 9f * k) * (1f - 0.5f * pull) + 6f, t * (5f + 3f * k), 0.4f + 0.5f * k + t * 2f, 2.2f, OrbHot.WithAlpha(0.9f * Mathf.Min(1f, pull * 6f)), 24, 0.8f);
            }
            OrbSun(p + new Vector3(t > 0.6f && !fxReduced ? 2.5f * Mathf.Sin(t * 130f) : 0f, 0f, 0f), Mathf.Max(3.5f, size), t * 2f, 1f, false);
            if (t > 0.78f)  // the glint before it goes
            {
                float k = OrbLin(t, 0.78f, Game.SupernovaBoom);
                Vector3 wide = OrbFace(0f) * (70f * k), tall = OrbFace(1.57f) * (44f * k);
                EfStick(p - wide, p + wide, 2.6f, 2.6f, OrbCore, OrbCore);
                EfStick(p - tall, p + tall, 2.6f, 2.6f, OrbCore, OrbCore);
            }
        }

        /// A thread of light `q` of its way into the Supernova.
        static Vector3 OrbDrawn(V2 c, float high, float R, int i, float q) =>
            Orb3(c + V2.FromAngle(OrbRnd(i + 40) * MathX.Tau + 2.2f * q) * (R * (1f - q)), Mathf.Lerp(4f + 60f * OrbRnd(i + 80), high, q));

        // --- Pieces --------------------------------------------------------------------------------------------------------------

        /// The ball: a small sun with a corona of rays and two turning hoops.
        void OrbSun(Vector3 p, float r, float t, float a, bool hoops)
        {
            if (r < 0.6f || a <= 0f)
                return;
            V2 c = OrbXY(p);
            float lit = 0.42f * a * Mathf.Clamp01(1.3f - p.z / 150f), wide = r * 4.2f + 16f;
            EfBegin(c);
            EfDown();
            FanGradient(c, wide, OrbMid.WithAlpha(lit), OrbMid.WithAlpha(0f), 32);  // its light on the floor
            EfUp();
            EfEnd();
            if (fxOn)
            {
                EfPuff(c, p.z, r * 2.5f, OrbMid.WithAlpha(0.34f * a));
                EfPuff(c, p.z, r * 1.6f, OrbHot.WithAlpha(0.6f * a));
                for (int i = 0; i < 12; i++)
                {
                    float an = i * MathX.Tau / 12f + t * 1.3f, len = r * (1.5f + (i % 2 == 0 ? 0.55f : 0.15f) + 0.18f * Mathf.Sin(t * 11f + i * 2f));
                    Vector3 d = OrbFace(an);
                    EfStick(p + d * (r * 0.8f), p + d * len, r * 0.34f, 0.4f, OrbHot.WithAlpha(a), OrbMid.WithAlpha(0.5f * a));
                }
            }
            OrbDisc(p, r * 1.05f, new Rgba(1f, 0.97f, 0.78f, a), OrbHot.WithAlpha(a), new Rgba(1f, 0.74f, 0.24f, a));
            if (hoops && fxOn)
                for (int k = 0; k < 2; k++)
                    OrbHoop(p, r * (1.75f + 0.3f * k), t * (2.6f - k * 4.4f), 0.5f + 0.35f * k, 1.7f, OrbCore.WithAlpha(0.85f * a), 22);
        }

        /// A ball that shines by itself: no shadow side, brightest in its middle.
        void OrbDisc(Vector3 p, float r, Rgba mid, Rgba body, Rgba rim)
        {
            EfSolidAt(OrbXY(p));
            Vector3 at = EfCam(p);
            Color a = EfInk(mid), b = EfInk(body), c = EfInk(rim);
            const int n = 20;
            for (int i = 0; i < n; i++)
            {
                V2 u = V2.FromAngle(i * MathX.Tau / n), v = V2.FromAngle((i + 1) * MathX.Tau / n);
                Vector3 u3 = new Vector3(u.X, u.Y, 0f) * r, v3 = new Vector3(v.X, v.Y, 0f) * r;
                EfTriCam(at, at + u3 * 0.45f, at + v3 * 0.45f, a, a, a);
                EfQuadCam(at + u3 * 0.45f, at + u3 * 0.8f, at + v3 * 0.8f, at + v3 * 0.45f, a, b, b, a);
                EfQuadCam(at + u3 * 0.8f, at + u3, at + v3, at + v3 * 0.8f, b, c, c, b);
            }
            EfSolidDone();
        }

        /// A hoop round `p`, tipped by `tip` (0 level), turned by `turn`; `part` of it.
        void OrbHoop(Vector3 p, float r, float turn, float tip, float w, Rgba col, int segs, float part = 1f)
        {
            V2 u = V2.FromAngle(turn), v = u.Orthogonal();
            float ct = Mathf.Cos(tip), st = Mathf.Sin(tip);
            Vector3 q = default(Vector3);
            for (int i = 0; i <= segs; i++)
            {
                float a = MathX.Tau * part * i / segs;
                V2 f = u * (Mathf.Cos(a) * r) + v * (Mathf.Sin(a) * r * ct);
                Vector3 n = p + new Vector3(f.X, f.Y, Mathf.Sin(a) * r * st);
                n.z = Mathf.Max(0.6f, n.z);
                if (i > 0)
                    EfStick(q, n, w, w, col, col);
                q = n;
            }
        }

        /// Where it has just been, and what it sheds.
        void OrbTrailOf(OrbBall b)
        {
            float w = b.R * 1.7f;
            for (int i = 1; i < b.Path.Count; i++)
            {
                float f0 = 1f - (juiceClock - b.Path[i - 1].T) / OrbTrailLife, f1 = 1f - (juiceClock - b.Path[i].T) / OrbTrailLife;
                Vector3 p0 = b.Path[i - 1].P, p1 = b.Path[i].P;
                if (f0 <= 0f || !OrbBehind(p0, ref p1, b.At, b.R * 0.95f))
                    continue;
                EfStick(p0, p1, w * f0, w * f1, OrbWake(f0, 0.6f), OrbWake(f1, 0.6f));
                EfStick(p0, p1, w * 0.45f * f0, w * 0.45f * f1, OrbHot.WithAlpha(0.8f * f0), OrbHot.WithAlpha(0.8f * f1));
                int seed = (int)(b.Path[i].T * 60f);
                V2 d = V2.FromAngle(OrbRnd(seed) * MathX.Tau);
                OrbMote(p1 + new Vector3(d.X, d.Y, OrbRnd(seed + 5) - 0.7f) * (5f + 20f * (1f - f1)), 2.3f * f1, f1);
            }
        }

        /// Its wake, `f` of the way from where it runs out to the ball.
        static Rgba OrbWake(float f, float a) => new Rgba(1f, Mathf.Lerp(OrbDeep.G, OrbHot.G, f), Mathf.Lerp(OrbDeep.B, OrbHot.B, f), a * f);

        /// A length of wake, stopped at the ball's edge so it never lies over it; false: none of it is left.
        static bool OrbBehind(Vector3 from, ref Vector3 to, Vector3 ball, float r)
        {
            if ((from - ball).magnitude <= r)
                return false;
            float d = (to - ball).magnitude, len = (to - from).magnitude;
            if (d < r)
                to = Vector3.Lerp(to, from, Mathf.Min(1f, (r - d) / Mathf.Max(0.1f, len)));
            return (to - from).sqrMagnitude > 0.2f;
        }

        void OrbMote(Vector3 p, float s, float a)
        {
            if (a <= 0f || s < 0.2f)
                return;
            p.z = Mathf.Max(1f, p.z);
            for (int k = 0; k < 2; k++)
            {
                Vector3 d = OrbFace(k * MathX.Pi / 2f + p.x) * (s * 1.7f);
                EfStick(p - d, p + d, s * 0.7f, s * 0.7f, OrbCore.WithAlpha(a), OrbHot.WithAlpha(a));
            }
        }

        /// A shaft of light: soft sides, and a round foot that fades into the floor.
        void OrbShaft(V2 at, float w, float h, Rgba col)
        {
            if (col.A <= 0.01f)
                return;
            EfSolidAt(at);
            const int n = 12;
            Color none = EfInk(col.WithAlpha(0f));
            Vector3 up = EfCam(Orb3(at, h)) - EfCam(Orb3(at, 0f));
            for (int i = 0; i < n; i++)
            {
                float a = -1f + 2f * i / n, b = -1f + 2f * (i + 1) / n, sa = Mathf.Sqrt(1f - a * a), sb = Mathf.Sqrt(1f - b * b);
                Color ca = EfInk(col.WithAlpha(col.A * sa * sa * sa)), cb = EfInk(col.WithAlpha(col.A * sb * sb * sb));
                Vector3 la = EfCam(Orb3(at + new V2(a * w * 0.5f, 0f), 1f)), lb = EfCam(Orb3(at + new V2(b * w * 0.5f, 0f), 1f));
                Vector3 fa = EfCam(Orb3(at + new V2(a * w * 0.5f, sa * w * 0.5f), 1f)), fb = EfCam(Orb3(at + new V2(b * w * 0.5f, sb * w * 0.5f), 1f));
                EfQuadCam(la, la + up, lb + up, lb, ca, none, none, cb);
                EfQuadCam(la, fa, fb, lb, ca, none, none, cb);
            }
            EfSolidDone();
        }

        /// Light going off on the floor, `R` px round, with a shaft `pillar` high.
        void OrbBurst(V2 at, float R, float age, int seed, float pillar)
        {
            if (age < 0f || age > 0.95f)
                return;
            float e = OrbEase(age, 0f, 0.32f), k = OrbLin(age, 0f, 0.42f), f = 1f - OrbLin(age, 0.1f, 0.95f);
            EfBegin(at);
            EfDown();
            FanGradient(at, R, OrbHot.WithAlpha(0.75f * f), OrbMid.WithAlpha(0.12f * f), 40);
            if (k < 1f)
                Arc(at, R * e, 6f * (1f - k) + 1.5f, OrbCore.WithAlpha(1f - k), 56);
            Arc(at, R, 2f, OrbHot.WithAlpha(0.8f * f), 56);
            EfUp();
            if (k < 1f && fxOn)
            {
                EfWave(at, R * e, 46f * (1f - k) + 5f, OrbHot.WithAlpha(0.9f * (1f - k)), 52);
                EfWave(at, R * 0.62f * e, 70f * (1f - k), OrbMid.WithAlpha(0.7f * (1f - k)), 44);
            }
            EfEnd();
            if (!fxOn)
                return;
            if (age < 0.22f)  // the flash
            {
                float q = age / 0.22f, big = OrbEase(q, 0f, 1f);
                EfDome(at, R * (0.35f + 0.6f * big), R * (0.3f + 0.45f * big), OrbHot.WithAlpha(0.65f * (1f - q)));
                EfPuff(at, 20f, R * 0.5f * (0.6f + 0.6f * q), OrbCore.WithAlpha(0.95f * (1f - q)));
            }
            for (int i = 0; i < 16 && k < 1f; i++)  // rays
            {
                float far = R * (0.75f + 0.5f * OrbRnd(i + seed + 80)), up = far * 0.55f * (0.15f + 0.75f * OrbRnd(i + seed + 40)), a = e * (0.2f + 0.75f * k);
                V2 d = V2.FromAngle((i + 0.7f * OrbRnd(i + seed)) * MathX.Tau / 16f);
                EfStick(Orb3(at + d * (far * a), 12f + up * a), Orb3(at + d * (far * e), 12f + up * e), 5f * (1f - k), 0.6f, OrbCore.WithAlpha(1f - k), OrbMid.WithAlpha(0.8f * (1f - k)));
            }
            for (int i = 0; i < 26; i++)  // motes flung out
            {
                float life = 0.45f + 0.5f * OrbRnd(i + seed + 57), u = age / life;
                if (u > 1f)
                    continue;
                V2 d = V2.FromAngle(OrbRnd(i + seed + 9) * MathX.Tau) * (R * (0.5f + 1.1f * OrbRnd(i + seed + 31)) * (1f - (1f - u) * (1f - u)));
                OrbMote(Orb3(at + d, 14f + 90f * OrbRnd(i + seed + 77) * u * (1.5f - u)), 2.8f * (1f - 0.6f * u), 1f - u);
            }
            if (age < 0.6f)
            {
                float q = 1f - OrbLin(age, 0.08f, 0.6f);
                OrbShaft(at, R * 1.1f * q + 6f, pillar, OrbHot.WithAlpha(0.6f * q));
                OrbShaft(at, R * 0.5f * q + 3f, pillar * 1.2f, OrbCore.WithAlpha(0.9f * q));
            }
        }

        /// Someone healed: a green ring climbing them, crosses rising.
        void OrbMended(V2 at, float age, int seed)
        {
            float k = age / Game.OrbHealTime, a = 1f - OrbLin(k, 0.5f, 1f);
            if (k >= 1f)
                return;
            EfBegin(at);
            EfDown();
            Circle(at, 26f, OrbMend.WithAlpha(0.28f * a), 24);
            Arc(at, 26f, 2.4f, OrbMend.WithAlpha(0.9f * a), 32);
            EfUp();
            EfEnd();
            if (!fxOn)
                return;
            EfWave(at, 23f, 30f, OrbMend.WithAlpha(0.45f * a), 26, 0f, MathX.Tau, 0f);
            OrbHoop(Orb3(at, 4f + 46f * OrbEase(k, 0f, 1f)), 21f, 0f, 0f, 2.2f, OrbMend.WithAlpha(a * (1f - k)), 22);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = Orb3(at + V2.FromAngle(OrbRnd(i + seed) * MathX.Tau) * (13f + 9f * OrbRnd(i + seed + 5)), 8f + (40f + 26f * OrbRnd(i + seed + 11)) * k);
                for (int j = 0; j < 2; j++)
                    EfStick(p - OrbFace(j * MathX.Pi / 2f) * 4.2f, p + OrbFace(j * MathX.Pi / 2f) * 4.2f, 2.6f, 2.6f, OrbMend.WithAlpha(a), OrbMend.WithAlpha(a));
            }
        }

        /// A clap of light where a hand meets the ball, or the ball somebody.
        void OrbClap(Vector3 p, float r, float age)
        {
            if (age >= 0.2f)
                return;
            float k = age / 0.2f, e = OrbEase(k, 0f, 1f);
            EfPuff(OrbXY(p), p.z, r * 0.9f * (1f - k), OrbHot.WithAlpha(0.95f));
            OrbHoop(p, r * (0.5f + 1.3f * e), 0f, MathX.Pi / 2f - 0.64f, 3f * (1f - k) + 0.4f, OrbHot.WithAlpha(1f - k), 20);
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = OrbFace(i * MathX.Tau / 9f + p.x);
                EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.9f * e)), 3f * (1f - k), 0.4f, OrbCore.WithAlpha(1f - k), OrbMid.WithAlpha(1f - k));
            }
        }
    }
}
