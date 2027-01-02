using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Sanguine Orb's ball of blood and its Crimson Maw in the 3D view (rules: Core/SanguineOrb.cs, Core/CrimsonMaw.cs; what was picked: Docs/SanguineOrbRework.md).
    ///   - The body's swings are HemoClips.cs's (VolleyServe, VolleyReturn, VolleySpike, CrimsonMaw), begun by SvSee as their effects come in (HmSee).
    ///   - Where the ball is (SvTick, once a frame) comes from those swings and the newest FxKind.VolleyHop: on a leg of its way, after whoever it's going for as
    ///     they are on this screen, or tossed up for the palm. The orb it holds is put away for as long (SvAway).
    ///   - DrawVolleys: the ball, the blood it streams and drinks, the smacks, the Spike's burst, blood on its way to the hurt, and the Maw's jaws.
    /// With Visual effects off: the ball, the jaws, and plain rings on the floor. The view from above (retired) gets flat ones.
    public partial class ArenaApp
    {
        static readonly Rgba SvShine = new Rgba(1f, 0.86f, 0.86f), SvHot = new Rgba(1f, 0.3f, 0.34f), SvMid = new Rgba(0.84f, 0.05f, 0.12f), SvDeep = new Rgba(0.4f, 0.012f, 0.06f), SvInk = new Rgba(0.13f, 0f, 0.03f),
            SvRose = new Rgba(1f, 0.55f, 0.66f), SvBone = new Rgba(1f, 0.95f, 0.86f);
        static readonly float[] SvBig = { 8f, 10.5f, 13f, 15f, 15f, 18f, 21f, 24f, 25f };  // its size, hop by hop
        static readonly float[] SvMeets = { 0.16f, 0.27f, 0.46f };  // s into each swing's clip that the palm meets it (HemoClips.cs)
        const float SvPathLife = 0.5f, SvTrailLen = 0.13f, SvWait = 0.12f, SvGatherFrom = 0.08f, SvGathered = 0.42f;  // s: its trail; how long it waits where a leg ended; the orb gathering in the hand again after a Spike
        const float SvMawBack = 1.9f, SvMawBacked = 2.26f;  // ...and after a Maw

        sealed class SvBall
        {
            public bool Away, Shown, Flat;  // the orb in its hand put away; to be drawn; on its way down (no trail left over)
            public Vector3 At;
            public float R, Since = 9f, Gather = -1f;  // since it last touched something; how far the orb in its hand is gathered again (-1: it is)
            public readonly List<OrbWas> Path = new List<OrbWas>();
        }
        readonly Dictionary<int, SvBall> svBalls = new Dictionary<int, SvBall>();

        /// Whether the orb `p` holds is put away: it's in the air, or not back yet.
        bool SvAway(Player p) => svBalls.TryGetValue(p.Id, out var b) && b.Away;

        // --- Where it is ---------------------------------------------------------------------------------------------------------

        /// The ball between the hand and the palm meeting it, `u` of the way there.
        static Vector3 SvHeld(Player p, int step, float u)
        {
            float lob = 4f * u * (1f - u);
            switch (step)
            {
                case Game.BvServe: return OrbBy(p, Mathf.Lerp(14f, 27f, u), Mathf.Lerp(6f, 4f, u), Mathf.Lerp(30f, 33f, u) + 10f * lob);
                case Game.BvReturn: return OrbBy(p, Mathf.Lerp(14f, 27f, u), Mathf.Lerp(6f, 8f, u), Mathf.Lerp(28f, 34f, u) + 14f * lob);
                default: return OrbBy(p, Mathf.Lerp(14f, 34f, u), 6f, Mathf.Lerp(28f, 98f, u) + 20f * lob);
            }
        }

        static float SvHigh(int at) => at == Game.BvDown ? 12f : 26f;

        Vector3 SvOnLeg(Player p, Effect leg, Effect swing)
        {
            Game.BvUnpack(leg.Radius, out _, out int hop, out int from, out int kind);
            float dur = Mathf.Max(0.01f, leg.Dur - Game.BvTail), u = Mathf.Clamp01(leg.T / dur);
            float arc = kind == Game.BvDown ? 0f : kind == Game.BvToHand ? Mathf.Clamp(130f * dur, 22f, 80f) : from == Game.BvFromHand ? 7f : 14f;
            Vector3 a = from == Game.BvFromHand ? SvHeld(p, hop / (Game.BvHops + 1), 1f) : Orb3(leg.Pos, SvHigh(from)), b;
            if (kind == Game.BvToHand)
                b = swing != null ? SvHeld(p, (int)swing.Pos2.Y, Mathf.Clamp01(swing.T / Mathf.Max(0.01f, swing.Radius))) : OrbBy(p, 14f, 6f, 28f);
            else
            {
                V2 to = leg.Pos2;
                float near = 50f;
                if (kind == Game.BvToFoe)  // (as it is on this screen)
                    foreach (var e in game.Enemies.Values)
                        if (e.Disp.DistanceTo(leg.Pos2) < near)
                        {
                            near = e.Disp.DistanceTo(leg.Pos2);
                            to = e.Disp;
                        }
                b = Orb3(to, SvHigh(kind));
            }
            return Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, arc * 4f * u * (1f - u));
        }

        /// Once a frame, before the bodies.
        void SvTick()
        {
            foreach (var p in game.Players.Values)
            {
                svBalls.TryGetValue(p.Id, out var b);
                if (p.Weapon == null || p.Weapon.Id != WeaponId.SanguineOrb || p.Downed)
                {
                    if (b != null)
                        svBalls.Remove(p.Id);
                    continue;
                }
                if (b == null)
                    svBalls[p.Id] = b = new SvBall();
                SvPlace(p, b);
                b.Path.RemoveAll(w => juiceClock - w.T > SvPathLife || w.T > juiceClock);
                if (b.Shown)
                    b.Path.Add(new OrbWas { P = b.At, T = juiceClock });
                else if (!b.Away)
                    b.Path.Clear();
                SvMawFeel(p);
            }
        }

        void SvPlace(Player p, SvBall b)
        {
            Effect leg = OrbNewest(FxKind.VolleyHop, p.Id), swing = CmFx(FxKind.VolleySwing, p, 0), burst = CmFx(FxKind.VolleyBurst, p, 0), maw = CmFx(FxKind.CrimsonMaw, p, 1);
            if (swing != null && ((int)swing.Pos2.Y == Game.BvBroken || swing.T > swing.Radius + SvWait || leg != null && leg.T <= swing.T - swing.Radius + 0.02f))
                swing = null;  // (over, or its ball is off already)
            b.Away = b.Shown = b.Flat = false;
            b.Gather = -1f;
            b.Since = 9f;
            if (maw != null && (leg == null || maw.T <= leg.T) && (swing == null || maw.T <= swing.T))
            {
                b.Away = maw.T > 0.05f && maw.T < SvMawBacked;
                b.Gather = b.Away && maw.T > SvMawBack ? (maw.T - SvMawBack) / (SvMawBacked - SvMawBack) : -1f;
                return;
            }
            int hop = 0, kind = Game.BvToHand;
            float left = -9f;
            if (leg != null)
            {
                Game.BvUnpack(leg.Radius, out _, out hop, out _, out kind);
                left = leg.Dur - Game.BvTail - leg.T;
                b.Since = leg.T;
            }
            if (leg != null && (left > 0f || kind != Game.BvToHand && kind != Game.BvDown && left > -SvWait))
            {
                b.At = SvOnLeg(p, leg, swing);
                b.Away = b.Shown = true;
                b.Flat = kind == Game.BvDown;
                float was = SvBig[Mathf.Clamp(hop - 1, 0, 8)];
                b.R = Mathf.Lerp(was, SvBig[Mathf.Clamp(hop, 0, 8)], OrbEase(leg.T, 0f, 0.1f));
            }
            else if (swing != null && (int)swing.Pos2.Y != Game.BvServe)  // (the Serve is thrown out of its hand)
            {
                int step = (int)swing.Pos2.Y;
                b.At = SvHeld(p, step, Mathf.Clamp01(swing.T / Mathf.Max(0.01f, swing.Radius)));
                b.Away = b.Shown = true;
                b.R = SvBig[step == Game.BvReturn ? 3 : 7];
            }
            else if (burst != null && burst.T < SvGathered && swing == null)
            {
                b.Away = true;
                b.Gather = burst.T < SvGatherFrom ? 0f : (burst.T - SvGatherFrom) / (SvGathered - SvGatherFrom);
            }
        }

        // --- The body ------------------------------------------------------------------------------------------------------------

        /// HmSee: a swing or a Maw begun (so far in that the palm meets the ball when the host's does).
        void SvSee(Effect fx)
        {
            if (fx.Kind == FxKind.CrimsonMaw)
            {
                HmPlay(BlbOwner((int)fx.Radius), HmMove.CrimsonMaw, fx.T);
                return;
            }
            var p = BlbOwner((int)fx.Pos2.X);
            int step = (int)fx.Pos2.Y;
            if (step == Game.BvBroken)
            {
                HmPlay(p, HmMove.None);  // (dropped for a parry)
                return;
            }
            float pace = Mathf.Max(1f, Game.BvWind[step] / Mathf.Max(0.03f, fx.Radius));
            HmPlay(p, HmMove.VolleyServe + step, SvMeets[step] / pace - fx.Radius + fx.T, pace);
        }

        // --- How your own feels --------------------------------------------------------------------------------------------------

        /// Juice's new-effects pass (EffectFeel).
        void SvFeel(Effect fx, Player me)
        {
            if (me == null)
                return;
            if (fx.Kind == FxKind.VolleyHop)
            {
                Game.BvUnpack(fx.Radius, out int owner, out int hop, out int from, out _);
                if (owner != game.MyId)
                    return;
                if (from == Game.BvToFoe)
                    Rattle(hop <= Game.BvHops ? 1.2f : 1.8f);
                else if (from == Game.BvFromHand && hop > 0)
                    OrbBlow(hop == Game.BvLastHop ? 0.05f : 0.04f, 4f);  // ClipFeel.cs
            }
            else if (fx.Kind == FxKind.VolleyBurst)
            {
                if ((int)fx.Pos2.X == game.MyId)
                    OrbBlow(0.09f, 12f);
                else if (trauma < 0.3f && me.Pos.DistanceTo(fx.Pos) < 500f)
                    Shake(0.08f);
            }
        }

        static readonly float[] SvMawAt = { Game.CrimsonMawSlam, 0.56f, Game.CrimsonMawBites[0], Game.CrimsonMawBites[1], Game.CrimsonMawBites[2], Game.CrimsonMawSpit }, SvMawHold = { 0.04f, 0f, 0.07f, 0.05f, 0.08f, 0f }, SvMawPx = { 5f, 4f, 9f, 7f, 10f, 5f };
        Effect svMaw;
        int svMawBeat;

        /// Your own Maw: the slam, the jaws coming up, each bite, the spit.
        void SvMawFeel(Player p)
        {
            if (p.Id != game.MyId)
                return;
            var fx = CmFx(FxKind.CrimsonMaw, p, 1);
            if (fx != svMaw)
            {
                svMaw = fx;
                svMawBeat = 0;
            }
            if (fx == null)
                return;
            while (svMawBeat < SvMawAt.Length && fx.T >= SvMawAt[svMawBeat])
            {
                OrbBlow(SvMawHold[svMawBeat], SvMawPx[svMawBeat]);
                svMawBeat++;
            }
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of the Sanguine Orbs'.
        void DrawVolleys()
        {
            if (!Ef3D)
            {
                DrawVolleysFlat();
                return;
            }
            foreach (var fx in FxOf(FxKind.CrimsonMaw))
                if (fx.T < fx.Dur)
                    SvMaw(fx);
            foreach (var fx in FxOf(FxKind.VolleyBurst))
                SvBurst(fx.Pos, fx.Radius, fx.T, 5);
            foreach (var p in game.Players.Values)
            {
                if (!svBalls.TryGetValue(p.Id, out var b) || p.Downed || p.VanishT > 0f)
                    continue;
                if (p.Id == game.MyId)
                    SvMark(p);
                if (b.Gather >= 0f)
                    SvGather(p, b.Gather);
                if (fxOn && b.Path.Count > 1)
                    SvTrailOf(b);
                if (!b.Shown)
                    continue;
                float squash = 1f - OrbLin(b.Since, 0f, 0.07f);
                Vector3 go = b.Path.Count > 1 ? b.At - b.Path[b.Path.Count - 2].P : default(Vector3);
                SvShade(b.At, b.R);
                SvBlob(b.At, b.R * (1f + 0.22f * squash), juiceClock + p.Id, 1f, go, Mathf.Clamp01(go.magnitude / 20f) * 0.42f * (1f - squash));
            }
            if (fxOn)
                foreach (var fx in FxOf(FxKind.VolleyHop))
                    SvTouch(fx);
            foreach (var fx in FxOf(FxKind.VolleyGift))
                SvGiven(fx);
        }

        /// The view from above: the ball, and rings.
        void DrawVolleysFlat()
        {
            foreach (var b in svBalls.Values)
                if (b.Shown)
                {
                    Circle(OrbXY(b.At), b.R + 2f, SvInk, 20);
                    Circle(OrbXY(b.At), b.R, SvMid, 20);
                }
            foreach (var fx in FxOf(FxKind.VolleyBurst))
                if (fx.T < 0.5f)
                    Arc(fx.Pos, fx.Radius * OrbEase(fx.T, 0f, 0.3f), 5f, SvHot.WithAlpha(1f - fx.T / 0.5f), 48);
            foreach (var fx in FxOf(FxKind.VolleyGift))
                if (game.Players.TryGetValue((int)fx.Pos2.X, out var q) && fx.T < Game.BvGiftTime)
                    Circle(V2.Lerp(fx.Pos, q.Disp, fx.T / Game.BvGiftTime), 5f, SvHot, 12);
            foreach (var fx in FxOf(FxKind.CrimsonMaw))
                if (fx.T > Game.CrimsonMawSlam && fx.T < Game.CrimsonMawSpit + 0.2f)
                {
                    float r = SvMawR(fx);
                    Circle(fx.Pos2, r, SvDeep.WithAlpha(0.5f), 40);
                    Arc(fx.Pos2, r * (0.6f + 0.4f * Mathf.Cos(SvBite(fx.T))), 5f, SvBone, 40);
                }
        }

        /// Its shadow on the floor.
        void SvShade(Vector3 p, float r)
        {
            EfBegin(OrbXY(p));
            EfDown();
            Circle(OrbXY(p), r * 0.9f, new Rgba(0.05f, 0f, 0.01f, 0.4f * (1f - OrbLin(p.z, 40f, 140f))), 20);
            EfUp();
            EfEnd();
        }

        /// Your own Spike: the ring it will burst in, at your cursor until it's down.
        void SvMark(Player p)
        {
            var swing = CmFx(FxKind.VolleySwing, p, 0);
            if (swing == null || (int)swing.Pos2.Y != Game.BvSpike || swing.T > swing.Radius + Game.BvSmash)
                return;
            V2 at = game.VolleyGoal(p, p.AimAt);
            var leg = OrbNewest(FxKind.VolleyHop, p.Id);
            if (leg != null && (int)leg.Radius % 10 == Game.BvDown && leg.T < swing.T)
                at = leg.Pos2;
            float k = Mathf.Clamp01(swing.T / (swing.Radius + Game.BvSmash));
            EfBegin(at);
            EfDown();
            ZnWarnDisc(at, Game.VolleyBurstRadius(p), k, ZnLate(k), game.AnimT, 1f, -1, SvHot);  // (ZoneLook.cs)
            EfUp();
            EfEnd();
        }

        /// The palm, or the ball on somebody: a clap, and what it drinks of them.
        void SvTouch(Effect fx)
        {
            Game.BvUnpack(fx.Radius, out int owner, out int hop, out int from, out _);
            if (from == Game.BvToSpot || !game.Players.TryGetValue(owner, out var p))
                return;
            int seed = hop * 31 + owner;
            bool hand = from == Game.BvFromHand;
            Vector3 at = hand ? SvHeld(p, hop / (Game.BvHops + 1), 1f) : Orb3(fx.Pos, SvHigh(from));
            SvHit(at, hand ? hop == Game.BvLastHop ? 40f : 24f : 20f + 0.4f * SvBig[Mathf.Clamp(hop, 0, 8)], fx.T, seed, (fx.Pos2 - fx.Pos).Angle);
            if (hand && hop > 0 && fx.T < 0.26f)  // the smack of its palm
            {
                float k = fx.T / 0.26f;
                for (int j = 0; j < 2; j++)
                    OrbHoop(at, 20f + 16f * j + 62f * OrbEase(k, 0f, 1f), p.Aim + 1.57f, 1.2f, 4f * (1f - k), (j == 0 ? SvShine : SvHot).WithAlpha(1f - k), 30);
            }
            if (hand || fx.T >= 0.2f || !svBalls.TryGetValue(owner, out var b) || !b.Shown)
                return;
            Vector3 to = b.At;
            for (int j = 0; j < 3; j++)
            {
                Vector3 a = Orb3(fx.Pos, 20f + 8f * j);
                float bow = (j - 1) * 7f;
                SvRib(u => Vector3.Lerp(a, to, u) + new Vector3(0f, 0f, bow * Mathf.Sin(MathX.Pi * u)), 0f, 1f, 6, 4.4f * (1f - fx.T / 0.2f), 1f, SvMid);
            }
        }

        /// Blood on its way to someone hurt, and them healed by it.
        void SvGiven(Effect fx)
        {
            if (!game.Players.TryGetValue((int)fx.Pos2.X, out var q) || q.Downed)
                return;
            int kind = (int)fx.Pos2.Y, seed = q.Id * 17;
            float t = fx.T;
            if (fxOn && kind == 0)
                for (int i = 0; i < 3; i++)
                {
                    V2 off = V2.FromAngle(OrbRnd(seed + i) * MathX.Tau) * 20f;
                    SvStrand(Orb3(fx.Pos + off, 30f), q.Disp, t, 0.03f * i, Game.BvGiftTime - 0.06f + 0.03f * i, 52f, 60 + i + seed, 5.4f);
                }
            else if (fxOn && kind == 2)
                SvStrand(Orb3(fx.Pos, 84f), q.Disp, t, 0f, Game.BvGiftTime, 50f, 140 + seed, 5.5f);
            else if (t < Game.BvGiftTime)  // the clot the Maw spits
            {
                Vector3 from = Orb3(fx.Pos, 84f), to = Orb3(q.Disp, 26f);
                Func<float, Vector3> way = s =>
                {
                    float u = Mathf.Clamp01(s / Game.BvGiftTime);
                    return Vector3.Lerp(from, to, u) + new Vector3(0f, 0f, 62f * Mathf.Sin(MathX.Pi * u));
                };
                Vector3 at = way(t);
                if (fxOn)
                    SvTrail(way, t, 0f, 20f, 1f);
                SvBlob(at, 14f, t, 1f, way(t + 0.01f) - at, 0.5f);
                if (fxOn)
                    EfPuff(OrbXY(at), at.z, 24f, OrbMend.WithAlpha(0.5f));
            }
            float since = t - Game.BvGiftTime;
            if (since < 0f)
                return;
            if (fxOn && kind == 1)
                SvHit(Orb3(q.Disp, 28f), 30f, since, 55 + seed);
            OrbMended(q.Disp, since, seed);  // (OrbMoves.cs)
        }

        /// The orb gathers again over its palm.
        void SvGather(Player p, float u)
        {
            if (!HmPosed(p))
                return;
            Vector3 h = HmHand(p, HmBodyOf(p), 1, 12f);
            for (int i = 0; i < 8 && fxOn; i++)
            {
                float a = i * 0.785f + u * 4f, r = 26f * (1f - u);
                EfStick(h + OrbFace(a - 0.5f) * (r * 1.25f), h + OrbFace(a) * r, 0.5f, 3f, SvDeep.WithAlpha(u), SvMid.WithAlpha(u));
            }
            SvBlob(h, 7f * u, juiceClock);
        }

        // --- The Crimson Maw -------------------------------------------------------------------------------------------------------

        float SvMawR(Effect fx) => game.Players.TryGetValue((int)fx.Radius, out var p) ? Game.CrimsonMawRadius(p) : Game.CrimsonMawR;

        static readonly float[] SvBiteT = { 0.5f, 0.72f, 0.76f, 0.83f, 0.9f, 1.02f, 1.09f, 1.15f, 1.27f, 1.35f, 1.54f, 1.61f, 1.8f }, SvBiteA = { 0.1f, 0.28f, 0.2f, 1.57f, 1.57f, 0.72f, 1.57f, 1.57f, 0.62f, 1.57f, 1.57f, 0.5f, 0.3f };

        /// How far its jaws are shut, `t` s after the press: 0 flat on the floor, pi/2 tooth to tooth.
        static float SvBite(float t)
        {
            for (int i = 1; i < SvBiteT.Length; i++)
                if (t < SvBiteT[i])
                    return Mathf.Lerp(SvBiteA[i - 1], SvBiteA[i], OrbLin(t, SvBiteT[i - 1], SvBiteT[i]));
            return SvBiteA[SvBiteA.Length - 1];
        }

        void SvMaw(Effect fx)
        {
            float t = fx.T, big = SvMawR(fx) / Game.CrimsonMawR, R = 86f * big;
            V2 c = fx.Pos2, from = fx.Pos + (c - fx.Pos).Normalized() * 24f;
            float pool = OrbEase(t, 0.3f, 0.52f) * (1f - OrbLin(t, 1.9f, 2.35f)), up = OrbEase(t, 0.52f, 0.68f) * (1f - OrbSoft(t, 1.66f, 1.88f)), bite = SvBite(t);
            if (t > 0.05f && t < Game.CrimsonMawSlam && game.Players.TryGetValue((int)fx.Radius, out var p) && HmPosed(p))  // held up in both hands
            {
                var body = HmBodyOf(p);
                SvBlob((HmHand(p, body, 1, 7f) + HmHand(p, body, -1, 7f)) * 0.5f + new Vector3(0f, 0f, 5f), 7f + 8f * OrbLin(t, 0.05f, 0.18f), t, 1f, new Vector3(0f, 0f, 1f), 0.5f * OrbLin(t, 0.18f, 0.25f), 1.6f);
            }
            if (fxOn)
                SvHit(Orb3(from, 8f), 30f, t - Game.CrimsonMawSlam, 3);
            if (t > Game.CrimsonMawSlam && t < 0.7f)  // it runs along the floor to them
            {
                V2 to = c - (c - from).Normalized() * 20f, side = (to - from).Normalized().Orthogonal();
                for (int i = -2; i <= 2; i++)
                {
                    int k = i;
                    SvRib(q => Orb3(V2.Lerp(from, to, q) + side * (k * 15f * Mathf.Sin(q * 2.6f) + 5f * Mathf.Sin(q * 9f + k * 2f)), 1.6f), 0f, OrbEase(t, Game.CrimsonMawSlam, 0.48f), 12, 9f, 1f - OrbLin(t, 0.5f, 0.7f), SvDeep.Mix(SvMid, 0.6f), false);
                }
            }
            SvPool(c, 98f * big * pool, Mathf.Min(1f, pool * 3f), 8, t * 2f);
            if (up > 0.01f)
                SvJaws(c, R * (1f + 0.06f * Mathf.Sin(MathX.Pi * OrbLin(t, 1.36f, 1.54f)) * (1f + 0.3f * Mathf.Sin(t * 60f))), R, up, bite);
            for (int k = 0; k < Game.CrimsonMawBites.Length; k++)
            {
                float a = t - Game.CrimsonMawBites[k];
                if (a < 0f || a > 0.5f)
                    continue;
                float w = a / 0.3f;
                if (w < 1f)
                {
                    EfBegin(c);
                    EfWave(c, R + 50f * OrbEase(w, 0f, 1f), 26f * (1f - w), SvHot.WithAlpha(0.8f * (1f - w)), 50, 0f, MathX.Tau, 0.5f);
                    EfEnd();
                }
                if (!fxOn)
                    continue;
                SvHit(Orb3(c, 74f * big), 46f * big, a, 83 + 26 * k);
                for (int i = 0; i < 2; i++)
                    SvSpray(Orb3(c, 70f * big), i * MathX.Pi + 0.5f, 1.4f, 150f, a, 9, 41 + 13 * k + i * 20, 3.2f);
            }
            if (fxOn && t > 0.5f && t < 0.9f)  // the floor breaking as it comes up
                for (int i = 0; i < 18; i++)
                    SvSpray(Orb3(c + V2.FromAngle(i * 0.349f) * (84f * big), 3f), i * 0.349f, 0.4f, 120f, t - 0.54f, 1, i * 3, 3.6f);
            if (t <= Game.CrimsonMawSpit)
                return;
            SvBurst(c, Game.CrimsonMawR * big, t - Game.CrimsonMawSpit - 0.04f, 29, 0.8f);
            if (fxOn)
                SvHit(Orb3(c, 80f * big), 54f * big, t - Game.CrimsonMawSpit, 31);
        }

        /// A point of a jaw's shell (`side` -1 or 1): `th` along its rim, `ps` up from the floor.
        static Vector3 SvJawAt(V2 c, float fat, float R, float up, int side, float th, float ps) => new Vector3(c.X + side * fat * Mathf.Sin(th) * Mathf.Cos(ps), c.Y - 0.86f * fat * Mathf.Cos(th),
            Mathf.Max(0.6f, 1.06f * fat * Mathf.Sin(th) * Mathf.Sin(ps) - (1f - up) * R * 0.9f * Mathf.Sin(th)));

        static Color SvJawInk(int side, float th, float ps)
        {
            var n = new Vector3(side * Mathf.Sin(th) * Mathf.Cos(ps), -0.86f * Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ps)).normalized;
            float w = Mathf.Max(0f, Vector3.Dot(n, EfToLight)), vein = 0.5f + 0.5f * Mathf.Sin(th * 15f + 3f * Mathf.Sin(ps * 5f));
            return EfInk(SvDeep.Mix(SvMid, 0.15f + 0.75f * w).Mix(SvInk, 0.3f * vein).Mix(SvShine, 0.6f * Mathf.Pow(w, 8f)).WithAlpha(0.95f));
        }

        /// Two shells of blood hinged on the floor, `bite` shut, with teeth along their rims; `up` of the way out of the floor.
        void SvJaws(V2 c, float fat, float R, float up, float bite)
        {
            const int along = 16, high = 5, teeth = 9;
            const float rim = MathX.Pi - 0.06f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < along; i++)
                {
                    float t0 = 0.03f + rim * i / along, t1 = 0.03f + rim * (i + 1) / along;
                    EfSolidAt(OrbXY(SvJawAt(c, fat, R, up, side, (t0 + t1) * 0.5f, bite * 0.6f)));
                    for (int j = 0; j < high; j++)
                    {
                        float p0 = bite * j / high, p1 = bite * (j + 1f) / high;
                        EfQuadCam(EfCam(SvJawAt(c, fat, R, up, side, t0, p0)), EfCam(SvJawAt(c, fat, R, up, side, t1, p0)), EfCam(SvJawAt(c, fat, R, up, side, t1, p1)), EfCam(SvJawAt(c, fat, R, up, side, t0, p1)),
                            SvJawInk(side, t0, p0), SvJawInk(side, t1, p0), SvJawInk(side, t1, p1), SvJawInk(side, t0, p1));
                    }
                    EfSolidDone();
                }
                int s = side;
                SvRib(u => SvJawAt(c, fat, R, up, s, 0.03f + rim * u, bite), 0f, 1f, 20, 8.5f * up, 1f, SvHot, false);  // the gum
                float shut = OrbLin(bite, 1.2f, 1.57f), sb = Mathf.Sin(bite), cb = Mathf.Cos(bite);
                for (int i = 0; i < teeth; i++)
                {
                    float th = 0.28f + (MathX.Pi - 0.56f) * (i + (side > 0 ? 0.5f : 0f)) / (teeth - 0.5f), len = (10f + 17f * Mathf.Sin(th)) * up * (i % 2 == 0 ? 1f : 0.74f) * (R / 86f);
                    var o = new Vector3(side * Mathf.Sin(th) * cb, -Mathf.Cos(th), Mathf.Sin(th) * sb);
                    Vector3 root = SvJawAt(c, fat, R, up, side, th, bite) + o * (5f * shut) + new Vector3(side * 5f * shut, 0f, 0f);
                    Vector3 d = new Vector3(-side * sb, 0f, cb) + new Vector3(-side * 0.28f * cb, 0f, -0.34f * sb) * (1f - shut) + o * (0.16f * shut);
                    EfCrystal(root - d * 2f, root + d * len, 4.6f * up, SvBone.Mix(SvHot, 0.35f), SvBone, 0.2f, 0.9f, 0.5f, 6);
                }
            }
        }

        // --- Pieces --------------------------------------------------------------------------------------------------------------

        static readonly float[] SvRings = { 0f, 0.3f, 0.55f, 0.75f, 0.89f, 0.96f, 1.03f };
        static readonly Vector3[] SvDirs = new Vector3[41 * 7];
        static readonly Color[] SvInks = new Color[41 * 7];

        /// A ball of blood that wobbles, dark at its edge with a thin light round it, wet on top; drawn out along `go` by `pull`.
        void SvBlob(Vector3 p, float r, float t, float al = 1f, Vector3 go = default(Vector3), float pull = 0f, float wob = 1f)
        {
            if (r < 0.5f || al <= 0.01f)
                return;
            p.z = Mathf.Max(p.z, 0.5f);
            V2 c = OrbXY(p);
            if (fxOn)
                EfPuff(c, p.z, r * 1.75f, SvMid.WithAlpha(0.34f * al));
            EfSolidAt(c);
            Vector3 at = EfCam(p), ax = new Vector3(1f, 0f, 0f);
            if (pull > 0f && go.sqrMagnitude > 0.01f)
            {
                ax = EfCam(p + go.normalized) - at;
                ax.z = 0f;
                pull *= Mathf.Min(1f, ax.magnitude * 1.3f);
                ax = ax.sqrMagnitude < 0.0001f ? new Vector3(1f, 0f, 0f) : ax.normalized;
            }
            Vector3 ay = new Vector3(-ax.y, ax.x, 0f);
            int n = r > 20f ? 40 : 26, rings = SvRings.Length;
            for (int i = 0; i <= n; i++)
            {
                float a = i * MathX.Tau / n, ca = Mathf.Cos(a), sa = Mathf.Sin(a), w0 = wob * (0.045f * Mathf.Sin(3f * a + t * 9f) + 0.035f * Mathf.Sin(5f * a - t * 7f) + 0.02f * Mathf.Sin(8f * a + t * 13f));
                for (int j = 0; j < rings; j++)
                {
                    float q = SvRings[j], w = (1f + w0 * q) * q, x = ca * w, y = sa * w;
                    Vector3 d = ax * (x * (1f + (x < 0f ? 1.5f : 0.35f) * pull)) + ay * (y * (1f - 0.35f * pull * (1f + (x < 0f ? -x * 0.6f : 0f))));
                    float z = Mathf.Sqrt(Mathf.Max(0f, 1f - q * q)), lit = -0.42f * d.x + 0.58f * d.y + 0.7f * z, und = Mathf.Max(0f, -d.y * 0.8f + 0.3f * d.x) * q;
                    Rgba k = lit > 0.62f ? SvMid.Mix(SvHot, Mathf.Min(1f, (lit - 0.62f) / 0.38f) * 0.85f) : SvDeep.Mix(SvMid, Mathf.Clamp01((lit + 0.25f) / 0.87f));
                    k = k.Mix(SvHot, 0.55f * und * und);
                    if (q > 0.93f)
                        k = k.Mix(SvRose, q > 1f ? 0.9f : 0.5f);
                    else if (q > 0.85f)
                        k = k.Mix(SvInk, 0.45f);
                    SvDirs[i * rings + j] = d * r;
                    SvInks[i * rings + j] = EfInk(k.WithAlpha(al));
                }
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j + 1 < rings; j++)
                {
                    int a = i * rings + j, b = a + rings;
                    if (j == 0)
                        EfTriCam(at, at + SvDirs[a + 1], at + SvDirs[b + 1], SvInks[a], SvInks[a + 1], SvInks[b + 1]);
                    else
                        EfQuadCam(at + SvDirs[a], at + SvDirs[a + 1], at + SvDirs[b + 1], at + SvDirs[b], SvInks[a], SvInks[a + 1], SvInks[b + 1], SvInks[b]);
                }
            SvWet(at, r, -0.36f, 0.46f, 0.3f, 0.17f, 0.95f * al);
            SvWet(at, r, -0.62f, 0.12f, 0.09f, 0.07f, 0.7f * al);
            SvWet(at, r, 0.42f, -0.55f, 0.24f, 0.08f, 0.4f * al);
            EfSolidDone();
        }

        /// A light lying on the blob.
        void SvWet(Vector3 at, float r, float x, float y, float w, float h, float a)
        {
            Vector3 m = at + new Vector3(x * r, y * r, 0f), was = default(Vector3);
            Color a0 = EfInk(Rgba.White.WithAlpha(a)), a1 = EfInk(SvShine.WithAlpha(0.75f * a)), a2 = EfInk(SvShine.WithAlpha(0f));
            for (int i = 0; i <= 14; i++)
            {
                float g = i * MathX.Tau / 14f, cg = Mathf.Cos(g) * w, sg = Mathf.Sin(g) * h;
                var e = new Vector3((cg * 0.82f - sg * 0.57f) * r, (cg * 0.57f + sg * 0.82f) * r, 0f);
                if (i > 0)
                {
                    EfTriCam(m, m + was * 0.6f, m + e * 0.6f, a0, a1, a1);
                    EfQuadCam(m + was * 0.6f, m + was, m + e, m + e * 0.6f, a1, a2, a2, a1);
                }
                was = e;
            }
        }

        /// A strand of blood along a way from `a` to `b` of it: a dark skin, a red body, a wet line along its top.
        void SvRib(Func<float, Vector3> way, float a, float b, int n, float w, float al, Rgba col, bool taper = true)
        {
            if (al <= 0.01f || b - a < 0.001f || w < 0.15f)
                return;
            Vector3 q = way(a);
            q.z = Mathf.Max(0.6f, q.z);
            Rgba skin = col.Mix(SvInk, 0.72f).WithAlpha(0.85f * al), wet = col.Mix(SvShine, 0.75f).WithAlpha(al), body = col.WithAlpha(al);
            float s0 = taper ? 0.02f : 1f;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, s1 = taper ? Mathf.Max(0.02f, Mathf.Sin(MathX.Pi * Mathf.Pow(u, 1.4f))) : 1f;
                Vector3 p = way(Mathf.Lerp(a, b, u)), up = new Vector3(0f, 0f, w * 0.2f);
                p.z = Mathf.Max(0.6f, p.z);
                EfStick(q, p, w * s0 + 1.3f, w * s1 + 1.3f, skin, skin);
                EfStick(q, p, w * s0, w * s1, body, body);
                EfStick(q + up * s0, p + up * s1, w * 0.3f * s0, w * 0.3f * s1, wet, wet);
                q = p;
                s0 = s1;
            }
        }

        /// Life on its way to someone, from `a` to `b` s: a strand of blood that turns to health.
        void SvStrand(Vector3 from, V2 to, float t, float a, float b, float high, int seed, float w)
        {
            float u = OrbLin(t, a, b);
            if (u <= 0f || t > b + 0.12f)
                return;
            Vector3 e = Orb3(to, 28f);
            V2 side = (OrbXY(e) - OrbXY(from)).Normalized().Orthogonal() * ((OrbRnd(seed) - 0.5f) * 44f);
            Func<float, Vector3> way = q =>
            {
                float s = Mathf.Sin(MathX.Pi * q);
                return Vector3.Lerp(from, e, q) + new Vector3(side.X * s, side.Y * s, high * s + 2.5f * Mathf.Sin(q * 14f - t * 20f) * s);
            };
            float lo = Mathf.Max(0f, u * 1.35f - 0.5f), hi = Mathf.Min(1f, u * 1.35f);
            const int n = 5;
            for (int i = 0; i < n; i++)
            {
                float x0 = Mathf.Lerp(lo, hi, i / (float)n), x1 = Mathf.Lerp(lo, hi, (i + 1f) / n);
                SvRib(way, x0, x1, 3, w * Mathf.Sin(MathX.Pi * (0.12f + 0.76f * (i + 0.5f) / n)), 1f, SvMid.Mix(OrbMend, OrbSoft((x0 + x1) * 0.5f, 0.35f, 0.9f)), false);
            }
            Vector3 h = way(hi);
            Rgba c = SvHot.Mix(OrbMend, OrbSoft(hi, 0.35f, 0.9f));
            EfPuff(OrbXY(h), h.z, 10f, c.WithAlpha(0.6f * (1f - OrbLin(t, b, b + 0.12f))));
            EfBall(OrbXY(h), h.z, 3.8f * (1f - OrbLin(t, b, b + 0.1f)), c, 10);
        }

        /// Drops thrown from a place: each on its own arc, and a spot where it lands.
        void SvSpray(Vector3 from, float way, float spread, float speed, float age, int n, int seed, float size = 2.6f)
        {
            if (age < 0f || age > 1.1f)
                return;
            const float g = 300f;
            for (int i = 0; i < n; i++)
            {
                float sp = speed * (0.35f + 0.85f * OrbRnd(i * 3 + seed + 1)), vz = speed * (0.35f + 0.9f * OrbRnd(i * 3 + seed + 2)) * 0.8f, s = size * (0.55f + 0.9f * OrbRnd(i + seed + 51));
                float land = (vz + Mathf.Sqrt(vz * vz + 2f * g * Mathf.Max(0f, from.z))) / g, was = Mathf.Max(0f, age - 0.035f);
                V2 o = OrbXY(from), d = V2.FromAngle(way + spread * (OrbRnd(i * 3 + seed) - 0.5f) * 2f) * sp;
                if (age < land)
                {
                    Vector3 p = Orb3(o + d * age, from.z + vz * age - g * age * age * 0.5f);
                    EfStick(Orb3(o + d * was, from.z + vz * was - g * was * was * 0.5f), p, s * 0.5f, s * 1.5f, SvDeep, SvMid);
                    EfBall(OrbXY(p), p.z, s * 0.8f, SvMid.Mix(SvHot, 0.3f), 8);
                    continue;
                }
                float f = 1f - OrbLin(age, land, land + 0.5f);
                if (f <= 0f)
                    continue;
                V2 c = o + d * land;
                EfBegin(c);
                EfDown();
                Circle(c, s * (1.2f + 0.9f * OrbEase(age, land, land + 0.12f)), SvDeep.WithAlpha(0.8f * f), 10);
                EfUp();
                EfEnd();
            }
        }

        static float SvPoolEdge(float a, int seed, float t) => 0.86f + 0.075f * Mathf.Sin(a * 3f + seed) + 0.055f * Mathf.Sin(a * 7f + seed * 2f) + 0.045f * Mathf.Sin(a * 11f + seed * 3f + t * 2f);

        /// A pool on the floor: an uneven edge, spots round it, wet.
        void SvPool(V2 c, float R, float al, int seed, float t)
        {
            if (al <= 0.01f || R < 1f)
                return;
            const int n = 48;
            Rgba mid = SvDeep.Mix(SvMid, 0.35f).WithAlpha(0.95f * al), lit = SvMid.WithAlpha(0.95f * al), deep = SvDeep.WithAlpha(0.9f * al);
            EfBegin(c);
            EfDown();
            V2 p = V2.FromAngle(0f) * (R * SvPoolEdge(0f, seed, t));
            for (int i = 1; i <= n; i++)
            {
                float a = i * MathX.Tau / n;
                V2 q = V2.FromAngle(a) * (R * SvPoolEdge(a, seed, t));
                VTri(c, SvDeep.WithAlpha(0.95f * al), c + p * 0.86f, mid, c + q * 0.86f, mid);
                VQuad(c + p * 0.86f, lit, c + q * 0.86f, lit, c + q, deep, c + p, deep);
                Line(c + p, c + q, 1.6f, SvHot.WithAlpha(0.85f * al));
                p = q;
            }
            for (int i = 0; i < 4 && fxOn; i++)
                Arc(c, R * (0.22f + 0.17f * i), 1.7f, SvRose.WithAlpha((0.5f - 0.08f * i) * al), 24, seed + i * 1.9f + t * (0.9f - 0.2f * i), 1.3f);
            for (int i = 0; i < 9 && fxOn; i++)
                Circle(c + V2.FromAngle(i * 0.7f + seed) * (R * (1.04f + 0.22f * OrbRnd(i + seed))), R * (0.02f + 0.04f * OrbRnd(i + seed + 9)), SvDeep.WithAlpha(0.9f * al), 10);
            EfUp();
            EfEnd();
        }

        /// A wet clap where the ball meets somebody, or a hand it.
        void SvHit(Vector3 p, float r, float age, int seed, float way = 0f)
        {
            if (age < 0f)
                return;
            if (age < 0.2f)
            {
                float k = age / 0.2f, e = OrbEase(k, 0f, 1f);
                EfPuff(OrbXY(p), p.z, r * 1.05f * (1f - k), SvHot.WithAlpha(0.95f));
                EfPuff(OrbXY(p), p.z, r * 0.55f * (1f - k), SvShine.WithAlpha(0.95f));
                OrbHoop(p, r * (0.4f + 1.2f * e), 0f, MathX.Pi / 2f - 0.64f, 2.8f * (1f - k) + 0.4f, SvRose.WithAlpha(1f - k), 18);
                for (int i = 0; i < 9; i++)
                {
                    Vector3 d = OrbFace(i * MathX.Tau / 9f + p.x);
                    EfStick(p + d * (r * (0.4f + 1.1f * k)), p + d * (r * (0.8f + 1.8f * e)), 3.6f * (1f - k), 0.4f, SvShine.WithAlpha(1f - k), SvMid.WithAlpha(1f - k));
                }
            }
            SvSpray(p, way, 1.5f, 95f, age, 7, seed, 2.2f);
        }

        static readonly float[] SvCrownV = { 0f, 0.3f, 0.66f, 1f };
        readonly Vector3[] svCrown = new Vector3[17 * 8 * 4 + 4];

        /// A sheet of blood thrown up round a place, its top pulled out into points that let drops go.
        void SvCrown(V2 at, float R, float age, int seed)
        {
            if (age < 0f || age > 0.52f)
                return;
            const int pts = 17, per = 8, n = pts * per;
            float c = age / 0.52f, rise = Mathf.Sin(MathX.Pi * Mathf.Pow(c, 0.6f)), r0 = R * (0.34f + 0.52f * OrbEase(age, 0f, 0.34f)), al = 1f - OrbLin(c, 0.82f, 1f);
            for (int i = 0; i <= n; i++)
            {
                int q = i % n, k = q / per;
                float f = (q % per) / (float)per, w = Mathf.Abs(f * 2f - 1f), tongue = 0.35f + 1.1f * OrbRnd((f < 0.5f ? k : (k + 1) % pts) * 3 + seed);
                float h = R * 0.6f * rise * (0.24f + 0.1f * Mathf.Sin(q * 0.37f + seed) + 0.7f * w * w * w * tongue);
                V2 d = V2.FromAngle(i * MathX.Tau / n + 0.05f * Mathf.Sin(q * 1.3f + seed));
                for (int j = 0; j < 4; j++)
                {
                    float u = SvCrownV[j];
                    svCrown[i * 4 + j] = Orb3(at + d * (r0 + h * (0.16f * u + 0.5f * u * u * (0.5f + c))), h * u * (1.12f - 0.12f * u));
                }
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 4, b = a + 4;
                V2 d = (OrbXY(svCrown[a + 1]) - at).Normalized();
                float lit = Mathf.Clamp01(0.5f - 0.35f * d.X - 0.3f * d.Y), all = al * (d.Y > 0f ? 0.9f : 1f);
                EfSolidAt(OrbXY(svCrown[a + 1]));
                Color under = EfInk(SvDeep.Mix(SvInk, 0.3f).WithAlpha(all));
                for (int j = 0; j < 3; j++)
                {
                    Color over = EfInk((j == 0 ? SvDeep.Mix(SvMid, 0.15f + 0.6f * lit) : j == 1 ? SvDeep.Mix(SvMid, 0.5f + 0.5f * lit) : SvMid.Mix(SvHot, 0.15f + 0.6f * lit)).WithAlpha(all));
                    EfQuadCam(EfCam(svCrown[a + j]), EfCam(svCrown[b + j]), EfCam(svCrown[b + j + 1]), EfCam(svCrown[a + j + 1]), under, under, over, over);
                    under = over;
                }
                EfSolidDone();
                float rim = 2.6f * (1f - 0.5f * c);
                EfStick(svCrown[a + 3], svCrown[b + 3], rim, rim, SvRose.WithAlpha(0.9f * al), SvRose.WithAlpha(0.9f * al));
                if (i % per != 0)
                    continue;
                Vector3 tip = svCrown[a + 3], on = tip + (tip - svCrown[a + 2]) * (0.35f + 0.9f * c);
                EfStick(tip, on, 3.6f * (1f - c), 1.6f * (1f - c), SvMid.WithAlpha(al), SvHot.WithAlpha(al));
                EfBall(OrbXY(on), on.z, 3.6f * (1f - 0.4f * c), SvMid.Mix(SvHot, 0.4f).WithAlpha(al), 9);
            }
        }

        /// Blood coming down hard: a flash, a crown of tongues thrown up round it, two waves, drops, and the pool it leaves for `stay` s.
        void SvBurst(V2 at, float R, float age, int seed, float stay = 0.9f)
        {
            if (age < 0f || age > stay + 0.3f)
                return;
            float e = OrbEase(age, 0f, 0.3f), k = OrbLin(age, 0f, 0.5f);
            SvPool(at, R * 0.8f * e, 1f - OrbLin(age, stay * 0.55f, stay + 0.25f), seed, age);
            EfBegin(at);
            EfDown();
            FanGradient(at, R * 1.35f * e, SvHot.WithAlpha(0.5f * (1f - k)), SvMid.WithAlpha(0f), 40);
            if (k < 1f)
                Arc(at, R * e, 5f * (1f - k) + 1f, SvHot.WithAlpha(1f - k), 52);
            EfUp();
            if (k < 1f && fxOn)
            {
                EfWave(at, R * 1.05f * e, 42f * (1f - k) + 2f, SvMid.WithAlpha(0.95f * (1f - k)), 54, 0f, MathX.Tau, 0.55f);
                EfWave(at, R * 0.66f * e, 74f * (1f - k), SvHot.WithAlpha(0.6f * (1f - k)), 46, 0f, MathX.Tau, 0.3f);
            }
            EfEnd();
            if (!fxOn)
                return;
            if (age < 0.16f)  // the flash
            {
                float q = age / 0.16f;
                EfPuff(at, 22f, R * 0.75f * (0.5f + 0.6f * q), SvShine.WithAlpha(0.95f * (1f - q)));
                EfDome(at, R * (0.3f + 0.6f * q), R * (0.25f + 0.5f * q), SvHot.WithAlpha(0.75f * (1f - q)));
            }
            SvCrown(at, R, age, seed);
            SvCrown(at, R * 0.55f, age - 0.05f, seed + 5);
            for (int i = 0; i < 4; i++)
                SvSpray(Orb3(at, 16f), i * MathX.Pi / 2f + 0.3f, 0.8f, R * 2f, age, 8, seed + 17 * i, 3.4f);
        }

        /// Blood streaming off something that flies, along its way since `t0`, and drops falling out of it.
        void SvTrail(Func<float, Vector3> way, float t, float t0, float w, float al, float len = SvTrailLen)
        {
            if (t <= t0)
                return;
            const int n = 10;
            Vector3 p = way(Mathf.Max(t0, t - len));
            for (int i = 0; i < n; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1f) / n;
                Vector3 q = way(Mathf.Max(t0, t - len * (1f - u1)));
                if ((p - q).sqrMagnitude >= 0.2f)
                {
                    EfStick(p, q, w * u0 * u0 + 1.4f, w * u1 * u1 + 1.4f, SvInk.WithAlpha(0.6f * al * u0), SvInk.WithAlpha(0.6f * al * u1));
                    EfStick(p, q, w * u0 * u0, w * u1 * u1, SvMid.WithAlpha(0.9f * al * u0), SvMid.WithAlpha(0.9f * al * u1));
                    EfStick(p, q, w * 0.3f * u0, w * 0.3f * u1, SvRose.WithAlpha(0.8f * al * u0), SvRose.WithAlpha(0.8f * al * u1));
                }
                p = q;
            }
            for (int i = 0; i < 14; i++)
            {
                float step = Mathf.Floor((t - 0.5f * OrbRnd(i + 70)) / 0.05f) * 0.05f, age = t - step;
                if (step < t0 || age >= 0.5f)
                    continue;
                int seed = i + Mathf.RoundToInt(step * 20f);
                Vector3 d = way(step) + new Vector3((OrbRnd(seed + 20) - 0.5f) * 14f, (OrbRnd(seed + 40) - 0.5f) * 14f, -150f * age * age);
                if (d.z > 1f)
                    EfBall(OrbXY(d), d.z, 2.4f * (1f - age), SvMid, 8);
            }
        }

        void SvTrailOf(SvBall b)
        {
            var path = b.Path;
            Func<float, Vector3> way = t =>
            {
                int i = path.Count - 1;
                while (i > 0 && path[i - 1].T >= t)
                    i--;
                return i == 0 ? path[0].P : Vector3.Lerp(path[i - 1].P, path[i].P, OrbLin(t, path[i - 1].T, path[i].T));
            };
            SvTrail(way, juiceClock, path[0].T, b.Shown ? b.R * 0.95f : 0f, b.Shown ? 1f : 0f, b.Flat ? 0.07f : SvTrailLen);
        }
    }
}
