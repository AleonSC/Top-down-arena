using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Exsanguinate, the Gallows (rules and times: Core/Abilities/Hemomancer/Exsanguinate.cs; what was picked: Docs/ExsanguinateRework.md), from the age of
    /// each FxKind.Exsanguinate:
    ///   - The body's move is HemoClips.cs's (HmMove.Exsanguinate), begun as the cast's name comes up (HmCasts).
    ///   - ExsTick, once a frame: whoever is held is put where the host has worked out that they hang (Game.ExsAt), how high (ExsHolds, for LiftOf) and which
    ///     way up (ExsLean, for EnemyLean); and how your own blows feel.
    ///   - DrawExsanguinate: limbs of blood out of the caster's back (the Leech Tendrils' LtTube), wound round their ankles; what is wrung out of them runs
    ///     down onto the caster; the slam, and the limbs coming apart. What can't be lifted is held round its chest and squeezed.
    /// With Visual effects off: the limbs and plain rings. The view from above (retired) gets lines.
    public partial class ArenaApp
    {
        const float ExsGrabBy = 0.13f, ExsApart = 1.52f, ExsRise = 0.25f;  // s: the farthest is seized this long after they burst out; the limbs have come apart; on its feet again from this long after the slam
        const int ExsLimbs = 6, ExsCrowd = 12;  // limbs out of its back, at least; with more than so many, each is drawn plainer

        struct ExsTip { public V2 Way; public float Z, Turn; }  // (tipped toward Way, radians: pi is upside down)

        /// One limb, or (Cast) the whole of it.
        sealed class ExsSeen
        {
            public Effect Fx;
            public Player P;
            public int Id;
            public bool Cast, Live, There, Landed;
            public int Beat;
            public float R = 14f, Cut = -1f, Lost = -1f;  // its size; when the caster went down, and when whoever it held was gone
            public V2 At, Spot;  // where that is now; where it was slammed down
            public ExsTip Tip;
            public bool Lifts => Fx.Radius > 0f;
            public float T => Fx.T;
            public float Hit => Game.ExsOut + ExsGrabBy * Mathf.Min(1f, Fx.Pos.DistanceTo(Began) / 220f);
            public V2 Began;  // the caster as it began
        }
        readonly List<ExsSeen> exsSeen = new List<ExsSeen>();
        readonly Dictionary<int, ExsTip> exsHeld = new Dictionary<int, ExsTip>();

        /// How high a limb has it.
        bool ExsHolds(Enemy e, out float z)
        {
            bool held = exsHeld.TryGetValue(e.Id, out var s);
            z = s.Z;
            return held;
        }

        /// EnemyLean: on its side, or upside down.
        bool ExsLean(Enemy e)
        {
            if (!exsHeld.TryGetValue(e.Id, out var s) || Mathf.Abs(s.Turn) < 0.01f)
                return false;
            float c = Mathf.Cos(s.Turn), k = Mathf.Sin(s.Turn);
            V2 w = s.Way;
            Vector3 along = new Vector3(w.X * c, w.Y * c, -k), across = new Vector3(-w.Y, w.X, 0f);
            M3Lean(along * w.X - across * w.Y, along * w.Y + across * w.X, new Vector3(w.X * k, w.Y * k, c));
            return true;
        }

        /// Once a frame, before the bodies.
        void ExsTick()
        {
            exsHeld.Clear();
            foreach (var s in exsSeen)
                s.Live = false;
            foreach (var fx in FxOf(FxKind.Exsanguinate))
            {
                if (fx.T >= fx.Dur || !game.Players.TryGetValue((int)fx.Pos2.Y, out var p))
                    continue;
                ExsSeen run = null;
                foreach (var s in exsSeen)
                    if (s.Fx == fx)
                        run = s;
                if (run == null)
                    exsSeen.Add(run = new ExsSeen { Fx = fx, Id = (int)fx.Pos2.X, Cast = fx.Pos2.X < 0f, At = fx.Pos, Began = p.Disp });
                run.P = p;
                run.Live = true;
                if (run.Cut < 0f && p.Downed && fx.T < Game.ExsLand)
                    run.Cut = fx.T;
            }
            exsSeen.RemoveAll(s => !s.Live);
            foreach (var s in exsSeen)
                if (s.Cast)
                    ExsFeel(s);
                else
                    ExsCarry(s);
        }

        /// Whoever this limb has hold of: where, how high, which way up.
        void ExsCarry(ExsSeen s)
        {
            float t = s.T;
            s.There = game.Enemies.TryGetValue(s.Id, out var e) && e.Hp > 0f;
            if (!s.There)
            {
                if (s.Lost < 0f)
                    s.Lost = t;
                return;
            }
            s.R = e.Radius;
            if (s.Cut >= 0f)
            {
                s.At = e.Disp;
                s.Tip = new ExsTip { Z = LiftOf(e) };
                return;
            }
            V2 o = (s.Fx.Pos - s.Began).Normalized();
            if (o.IsZero)
                o = V2.FromAngle(s.P.Aim);
            float calm = FxCalm ? 0f : 1f, hit = s.Hit;
            if (!s.Lifts)
            {
                float k = OrbSoft(t, hit, Game.ExsHeave + 0.08f) * (1f - OrbSoft(t, Game.ExsDrop, Game.ExsDrop + 0.15f));
                s.At = e.Disp;
                s.Tip = new ExsTip();
                if (k > 0f && !e.Def.IsBoss)  // pulled off its balance
                    exsHeld[e.Id] = s.Tip = new ExsTip { Way = (s.P.Disp - e.Disp).Normalized(), Z = LiftOf(e), Turn = k * (0.3f + 0.03f * calm * Mathf.Sin(t * 55f)) };
                return;
            }
            float up = Game.ExsLand + Game.ExsDown;
            if (t < hit || t >= up)
            {
                s.At = e.Disp;
                s.Tip = new ExsTip { Z = LiftOf(e) };
                return;
            }
            V2 way = Game.ExsWay(s.Fx.Radius);
            var tip = new ExsTip { Way = t < Game.ExsHeave + 0.15f ? o : way };
            if (t < Game.ExsLand)
            {
                float over = Mathf.Lerp(0.35f * OrbSoft(t, hit, hit + 0.08f), MathX.Pi, OrbSoft(t, Game.ExsHeave, Game.ExsUp)), hung = OrbSoft(t, Game.ExsUp, Game.ExsUp + 0.1f) * (1f - OrbLin(t, Game.ExsDrop, Game.ExsLand));
                s.At = game.ExsAt(s.P.Disp, t <= Game.ExsHeave ? e.Disp : s.Fx.Pos, e.Radius, s.Fx.Radius, t, out tip.Z);
                tip.Turn = Mathf.Lerp(over, 1.5f, OrbSoft(t, Game.ExsDrop, Game.ExsLand)) + 0.2f * calm * hung * Mathf.Sin(t * 15f + s.Id);
                s.Spot = s.At;
                e.Disp = s.At;
            }
            else  // it bounces, lies there, and gets up
            {
                if (!s.Landed)
                {
                    s.Landed = true;
                    s.Spot = game.ExsAt(s.P.Disp, s.Fx.Pos, e.Radius, s.Fx.Radius, Game.ExsLand, out _);
                }
                float a = t - Game.ExsLand;
                if (a < 0.15f && e.KnockLeft.IsZero)
                    e.Disp = s.Spot;  // (till the host's word on where it lies is in)
                s.At = e.Disp;
                tip.Z = Mathf.Max(Game.AirHeight(e), 15f * Mathf.Sin(MathX.Pi * OrbLin(a, 0f, 0.24f)));
                tip.Turn = 1.5f * (1f - OrbSoft(a, ExsRise, Game.ExsDown));
            }
            exsHeld[e.Id] = s.Tip = tip;
        }

        /// How many limbs of `cast` have hold of somebody.
        int ExsCaught(ExsSeen cast)
        {
            int n = 0;
            foreach (var s in exsSeen)
                if (!s.Cast && ExsOf(cast, s))
                    n++;
            return n;
        }

        static bool ExsOf(ExsSeen cast, ExsSeen limb) => limb.P == cast.P && Mathf.Abs(limb.T - cast.T) < 0.03f;

        static readonly float[] ExsBeats = { Game.ExsOut, Game.ExsHeave, Game.ExsDrain, Game.ExsLand }, ExsBeatHold = { 0f, 0.04f, 0f, 0.09f }, ExsBeatPx = { 4f, 5f, 3f, 14f };

        /// Each blow as it lands: the picture held and shaken for your own; bodies and props knocked about by any slam.
        void ExsFeel(ExsSeen s)
        {
            while (s.Beat < ExsBeats.Length && s.T >= ExsBeats[s.Beat])
            {
                int b = s.Beat++;
                if (s.Cut >= 0f || s.T - ExsBeats[b] > 0.2f || b > 0 && ExsCaught(s) == 0)
                    continue;
                bool slam = b == ExsBeats.Length - 1;
                if (slam && In3D)
                    blasts.Add(new BlastSeen { At = s.P.Disp, R = 112f, T = juiceClock });  // BodyBlows.cs
                if (s.P.Id == game.MyId)
                    OrbBlow(ExsBeatHold[b], ExsBeatPx[b]);  // ClipFeel.cs
                else if (slam && trauma < 0.3f && game.Me != null && game.Me.Pos.CloserThan(s.P.Disp, 500f))
                    Shake(0.08f);
            }
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver.
        void DrawExsanguinate()
        {
            foreach (var s in exsSeen)
                if (s.Cast && s.P.VanishT <= 0f)
                    if (Ef3D)
                        ExsGallows(s);
                    else
                        ExsFlat(s);
        }

        /// The view from above: lines to whoever is held, and rings.
        void ExsFlat(ExsSeen c)
        {
            float t = c.T;
            V2 you = c.P.Disp;
            if (t > Game.ExsOut && t < Game.ExsLand && c.Cut < 0f)
                foreach (var s in exsSeen)
                    if (!s.Cast && ExsOf(c, s) && s.There)
                        Line(you, V2.Lerp(you, s.At - new V2(0f, s.Tip.Z), OrbEase(t, Game.ExsOut, s.Hit)), 5f, LtWet);
            if (t < 0.4f)
                Arc(you, Mathf.Max(4f, c.Fx.Radius * OrbEase(t, 0f, 0.4f)), 4f, LtHot.WithAlpha(1f - t / 0.4f), 48);
            float a = t - Game.ExsLand;
            if (a > 0f && a < 0.4f && c.Cut < 0f && ExsCaught(c) > 0)
                Arc(you, 100f * OrbEase(a, 0f, 0.3f), 5f, LtHot.WithAlpha(1f - a / 0.4f), 48);
        }

        void ExsGallows(ExsSeen c)
        {
            float t = c.T;
            V2 you = c.P.Disp, ahead = V2.FromAngle(c.P.Aim);
            Vector3 back = Orb3(you - ahead * 7f, 30f + HeroAloft(c.P));
            int n = ExsCaught(c);
            bool cut = c.Cut >= 0f;
            float apart = cut ? OrbLin(t, c.Cut, c.Cut + 0.25f) : n == 0 ? OrbSoft(t, 0.62f, 0.9f) : OrbSoft(t, Game.ExsLand, ExsApart);
            float wring = cut || n == 0 ? 0f : OrbSoft(t, 0.84f, 0.92f) * (1f - OrbLin(t, 1.1f, Game.ExsDrop)), pool = cut || n == 0 ? 0f : OrbEase(t, 0.84f, 1.15f);
            if (pool > 0f)
                LtPuddle(you, 88f * pool * (1f - 0.4f * OrbSoft(t, 1.3f, 1.8f)), t, 1f - OrbSoft(t, 1.5f, 1.95f), 3);
            if (fxOn && !cut)
            {
                if (t > 0.08f && t < Game.ExsOut)
                    LtGlow(you, 54f, LtHot.WithAlpha(0.5f * OrbLin(t, 0.08f, 0.28f)));
                if (t > Game.ExsOut)
                    LtPop(back + new Vector3(0f, 0f, 8f), 34f, t - Game.ExsOut, 2);
                if (wring > 0f)
                    LtGlow(you, 80f, LtHot.WithAlpha(0.45f * wring));
            }
            if (t > Game.ExsOut && apart < 1f && !c.P.Downed)
            {
                int i = 0;
                foreach (var s in exsSeen)
                    if (!s.Cast && ExsOf(c, s))
                        ExsLimb(s, back, i++, 0, n, wring, apart);
                if (n == 0)
                    for (; i < ExsLimbs; i++)
                        ExsGrope(c, back, i, apart);
                else if (n < ExsLimbs)  // more of them round whoever there is
                    for (int more = 1; i < ExsLimbs; more++)
                        foreach (var s in exsSeen)
                            if (!s.Cast && i < ExsLimbs && ExsOf(c, s))
                                ExsLimb(s, back, i++, more, n, wring, apart);
            }
            if (cut || n == 0)
                return;
            if (fxOn)
                foreach (var s in exsSeen)
                    if (!s.Cast && s.Lifts && s.There && ExsOf(c, s))
                    {
                        if (wring > 0f)
                            ExsWrung(s, you, n, wring);
                        if (t > Game.ExsLand && n <= ExsCrowd)
                            LtPop(Orb3(s.At, 8f), 20f, t - Game.ExsLand, s.Id + 30);
                    }
            if (t > Game.ExsDrain)
                OrbMended(you, t - Game.ExsDrain, 3);  // (OrbMoves.cs)
            float land = t - Game.ExsLand;
            if (land < 0f)
                return;
            LtSlam(you, 112f, land, 21, t, 1.2f);
            if (fxOn)
                LtPop(Orb3(you, 34f), 40f, land, 4);
        }

        /// One limb: out of its back to `s`, over and down to its ankles, or round the chest of what it can't lift. `more`: another round the same one.
        void ExsLimb(ExsSeen s, Vector3 back, int i, int more, int n, float wring, float apart)
        {
            float t = s.T, hit = s.Hit + 0.03f * more, reach = OrbEase(t, Game.ExsOut, hit);
            if (s.Lost >= 0f)
                apart = Mathf.Max(apart, OrbLin(t, s.Lost, s.Lost + 0.25f));  // (it died in its grip)
            if (reach <= 0f || apart >= 1f)
                return;
            bool lifts = s.Lifts, plain = n > ExsCrowd;
            float rise = lifts ? OrbSoft(t, Game.ExsHeave, Game.ExsUp) : 0f, fall = OrbLin(t, Game.ExsDrop, Game.ExsLand), squeeze = lifts ? 0f : OrbSoft(t, Game.ExsHeave, Game.ExsHeave + 0.1f), big = lifts ? 1f : Mathf.Clamp(s.R / 20f, 1.2f, 2.2f);
            V2 o = (s.At - OrbXY(back)).Normalized(), e = lifts ? V2.Lerp(o, Game.ExsWay(s.Fx.Radius), rise) : o, aside = e.Orthogonal() * (more == 0 ? 0f : (more % 2 == 0 ? -1f : 1f) * 26f);
            Vector3 hold = Orb3(s.At - (lifts ? V2.Zero : o * (s.R * 0.6f)), s.Tip.Z + (lifts ? 4f : 16f + 0.5f * s.R + 9f * more)), tip = Vector3.Lerp(back, hold, reach);
            float far = (tip - back).magnitude, peak = Mathf.Lerp(0.3f * far + 12f, 96f, rise) * (1f - 0.55f * fall) * (1f - 0.6f * squeeze);
            Vector3 down = Vector3.Lerp(new Vector3(e.X * 0.45f * far, e.Y * 0.45f * far, lifts ? -0.15f * far : 0f), new Vector3(e.X * 40f, e.Y * 40f, -44f), rise);
            var way = LtBez(back, new Vector3(e.X * (14f + 0.15f * far) + aside.X, e.Y * (14f + 0.15f * far) + aside.Y, peak), tip, down + new Vector3(aside.X, aside.Y, 0f), 5f * (1f - 0.7f * rise), t * 12f + i * 2f);
            float flow = t * 2.6f + i * 0.37f, wet = Mathf.Max(wring, squeeze * (1f - fall));
            LtTube(way, u => Mathf.Lerp(6.4f, 3.1f, u) * big * (more == 0 ? 1f : 0.75f) * (1f + 0.8f * wet * (LtGulp(u, 1f - MathX.Fmod(flow, 1f), 0.09f) + LtGulp(u, 1f - MathX.Fmod(flow + 0.5f, 1f), 0.09f))) * (1f - apart),
                (int)Mathf.Clamp(far / (plain ? 8f : 4.5f), plain ? 10f : 16f, plain ? 20f : 44f), 1f, 0.25f * wet, 0.8f, plain ? 7 : 10);
            if (reach < 1f)
                LtMaw(tip, tip - back, 9f * big, 0.9f);
            if (fxOn && more == 0 && !plain && t > hit)
                LtPop(Orb3(s.At, 12f), 17f, t - hit, s.Id);
            float wound = OrbSoft(t, hit, hit + 0.08f);
            if (wound <= 0.05f || t >= Game.ExsLand || !s.There)
                return;
            float round = lifts ? Mathf.Max(7.5f, s.R * 0.5f) : s.R * 1.1f, z0 = lifts ? 2f + 5f * more : 10f + 0.4f * s.R + 9f * more, turn = e.Angle, c = Mathf.Cos(s.Tip.Turn);
            V2 at = s.At, axis = s.Tip.Way * Mathf.Sin(s.Tip.Turn);
            LtTube(u =>
            {
                float g = u * 2f * MathX.Tau * wound + turn, h = z0 + 9f * u;
                return new Vector3(at.X + Mathf.Cos(g) * round + axis.X * h, at.Y + Mathf.Sin(g) * round + axis.Y * h, s.Tip.Z + h * c);
            }, u => 2.6f * big * (1f - 0.4f * u) * (1f - apart), plain ? 14 : 24, 1f, 0.2f, plain ? 0f : 0.7f, plain ? 6 : 8);
        }

        /// Nobody in reach: a limb strikes out, finds nothing and draws back.
        void ExsGrope(ExsSeen c, Vector3 back, int i, float apart)
        {
            float t = c.T, at = Game.ExsOut + 0.1f + 0.05f * OrbRnd(i), strike = OrbEase(t, Game.ExsOut, at + 0.06f) * (1f - 0.8f * OrbSoft(t, 0.56f, 0.85f));
            V2 d = V2.FromAngle(c.P.Aim + (i + 0.5f) * MathX.Tau / ExsLimbs + 0.35f * Mathf.Sin(t * 7f + i * 2f));
            float far = c.Fx.Radius * (0.55f + 0.2f * OrbRnd(i + 7)) * strike;
            Vector3 tip = Orb3(c.P.Disp + d * (10f + far), Mathf.Lerp(40f, 10f, OrbSoft(t, at - 0.08f, at + 0.06f)));
            LtTube(LtBez(back, new Vector3(d.X * 20f, d.Y * 20f, 0.3f * far + 24f), tip, new Vector3(d.X * 0.4f * far, d.Y * 0.4f * far, -16f), 7f, t * 14f + i * 2f), u => Mathf.Lerp(6.4f, 2.6f, u) * (1f - apart), 24, 1f, 0f, 0.8f);
            LtMaw(tip, tip - back, 8f * (1f - apart), 0.8f);
        }

        /// What is wrung out of one hanging there: a stream onto the caster, one to the floor, and drops.
        void ExsWrung(ExsSeen s, V2 you, int n, float a)
        {
            float t = s.T, tall = 26f + s.R;
            int k = s.Id;
            V2 way = Game.ExsWay(s.Fx.Radius), over = s.Tip.Way * (Mathf.Sin(s.Tip.Turn) * tall);
            Vector3 head = new Vector3(s.At.X + over.X, s.At.Y + over.Y, Mathf.Max(20f, s.Tip.Z + Mathf.Cos(s.Tip.Turn) * tall));
            for (int i = 0; i < (n > ExsCrowd ? 1 : 2); i++)
            {
                int j = i;
                V2 to = you + way * (i == 0 ? 9f : 50f);
                float end = i == 0 ? 46f : 2f;
                LtTube(u => new Vector3(Mathf.Lerp(head.x, to.X, u), Mathf.Lerp(head.y, to.Y, u), Mathf.Lerp(head.z, end, u * u) + (j == 0 ? 15f * Mathf.Sin(MathX.Pi * u) : 0f)),
                    u => (j == 0 ? 2.5f : 1.9f) * a * (1f + 0.35f * Mathf.Sin(u * 20f - t * 46f)), 12, 0.95f, 0.45f, 0f, 6);
            }
            for (int i = 0; i < (n > ExsCrowd ? 2 : 5); i++)
            {
                float v = MathX.Fmod(t * 3.1f + OrbRnd(i + k * 11), 1f), z = head.z * (1f - v * v);
                V2 q = OrbXY(head) + V2.FromAngle(OrbRnd(i + k * 5) * MathX.Tau) * (11f * OrbRnd(i + k * 3));
                EfStick(Orb3(q, z), Orb3(q, z + 11f), 2.6f, 0.4f, LtWet.WithAlpha(a), LtWet.WithAlpha(0f));
            }
        }
    }
}
