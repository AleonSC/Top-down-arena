using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Out of Ammo with the whole body, in the 3D view (rules: Core/OutOfAmmo.cs; what was picked: Docs/OutOfAmmoRework.md). Its own arms work the knife, two mechanical
    /// arms on its shoulders the rifles, twirled round and used as clubs when they whirl.
    ///   - The moves are KatanaMoves.cs's pose clips, two to a move: OaBody the body and the knife, OaGuns the rifles (h where the right arm's mount is, b the way the
    ///     rifle's far end points, c how it's held: 0 by the grip, 1 by the barrel, e its light; l B n E the left one's). Pin and Carve is one clip through all five
    ///     beats (AmmoMotion.From says where each begins), the Mincer another.
    ///   - From the Pincer to the Boot the rifles' ends go where the enemy is, and it stands where they hold it (OaCarry). A swat sends one out to the shot.
    ///   - OaDraw, in both passes: the light behind the knife and the rifles, the blows (FxKind.AmmoHit), the shots batted away (AmmoSwat), the Mincer's end (AmmoWave).
    public partial class ArenaApp
    {
        const float OaGunSize = 1.2f, OaLife = 0.17f;  // the rifles a little bigger than the Twin Rifle's: they are what it hits with; how long their light hangs
        const float OaSwatTime = 0.24f, OaSwatOut = 56f, OaLiftZ = 15f;  // px: how far out a shot is met, how high the held one is
        static readonly Rgba OaCyan = new Rgba(0.25f, 0.88f, 0.91f), OaGold = new Rgba(1f, 0.76f, 0.24f), OaSpark = new Rgba(1f, 0.8f, 0.42f), OaPale = new Rgba(0.96f, 0.98f, 1f);
        Rgba oaCol = new Rgba(0.25f, 0.88f, 0.91f);  // the blow being drawn: a rifle's or the knife's

        // The guard: knife ahead, the off hand up, the rifles out at its sides on their arms
        const string OaH0 = "17 9 23", OaB0 = "-14 12", OaL0 = "15 -9 25", OaR0 = "-8 8 0", OaF0 = "8 -7 0";
        const string OaGr = "9 21 27", OaBr = "14 12", OaGl = "9 -21 27", OaBl = "-14 12";

        /// 0 the guard, 1 Pin and Carve, 2 the Mincer.
        static readonly string[] OaBody =
        {
            "h 0 " + OaH0 + "|b 0 " + OaB0 + "|l 0 " + OaL0 + "|c 0 5|n 0 10|R 0 " + OaR0 + "|L 0 " + OaF0,
            "h 0 " + OaH0 + ",.05 14 13 27,.11 0 19 37,.18 26 5 29,.24 12 -13 23,.34 10 -10 24,.44 -2 13 27,.6 14 12 26,.78 4 18 34,.86 27 3 32,.92 13 -13 27,.98 27 0 33,1.04 12 17 38,1.1 27 2 29,1.16 13 -13 24,1.22 27 1 34,1.28 8 19 40,1.36 12 14 32,1.46 4 17 30,1.54 -6 17 26,1.72 6 14 26,1.95 " + OaH0
                + "|b 0 " + OaB0 + ",.05 40 24,.11 118 40,.18 8 2,.24 -96 -12,.34 -80 -4,.44 30 10,.6 -10 20,.78 95 30,.86 0 4,.92 -88 -10,.98 0 6,1.04 88 30,1.1 0 0,1.16 -88 -16,1.22 0 10,1.28 100 36,1.36 30 20,1.54 60 -10,1.95 " + OaB0
                + "|e 0 0,.12 0,.14 1,.25 1,.3 0,.81 0,.83 1,1.27 1,1.31 0|l 0 " + OaL0 + ",.11 18 -8 28,.24 -6 -17 24,.34 14 -9 27,.44 -4 -17 25,.6 14 -10 28,.86 0 -17 24,1.28 2 -17 25,1.42 16 -12 32,1.54 12 -20 36,1.72 14 -12 28,1.95 " + OaL0
                + "|c 0 5,.11 6,.18 8,.3 7,.36 8,.44 7,.6 6,.78 8,.86 9,1.28 9,1.42 4,1.54 4,1.7 9,1.95 5|n 0 10,.11 0,.18 26,.28 22,.36 6,.44 30,.5 26,.62 8,.78 6,.86 20,1.28 18,1.42 -6,1.54 -30,1.62 -26,1.74 18,1.95 10"
                + "|w 0 0,.11 50,.18 0,.25 -48,.35 40,.44 -38,.52 -34,.64 0,.78 44,.86 6,.92 -34,.98 0,1.04 36,1.1 2,1.16 -34,1.22 0,1.28 40,1.42 20,1.54 -18,1.75 0,1.95 0"
                + "|R 0 " + OaR0 + ",.12 -10 9 0,.18 12 8 0,.3 12 8 0,.38 -10 9 0,.78 -10 9 0,.88 -8 9 0,1.36 -8 9 0,1.45 8 5 20,1.54 36 2 24,1.6 34 2 23,1.7 16 7 6,1.76 12 8 0,1.85 0 8 4,1.95 " + OaR0
                + "|L 0 " + OaF0 + ",.12 9 -8 0,.36 -4 -8 3,.44 16 -8 0,.78 14 -8 0,.88 12 -8 0,1.4 4 -6 0,1.62 4 -6 0,1.75 -8 -8 0,1.95 " + OaF0,
            "h 0 " + OaH0 + ",.16 6 20 26,.24 10 22 26,1.36 10 22 26,1.5 0 27 34,1.8 2 26 32,2.15 " + OaH0 + "|b 0 " + OaB0 + ",.16 80 5,1.36 84 0,1.5 95 20,1.8 90 16,2.15 " + OaB0 + "|e 0 0,.22 0,.3 .8,1.34 .8,1.42 0|l 0 " + OaL0 + ",.16 6 -21 26,1.36 6 -23 26,1.5 0 -27 34,1.8 2 -26 32,2.15 " + OaL0
                + "|y 0 0,.12 0,.22 24,.36 -60,1.36 -1330,1.48 -1440,3 -1440|c 0 5,.2 11,.36 7,1.2 6,1.36 10,1.48 13,1.7 11,2.15 5|n 0 10,.2 14,.36 8,1.36 10,1.48 -8,1.7 -4,2.15 10|w 0 0,.2 30,.36 -10,1.36 -10,1.48 0,2 0|s 0 0,.36 0,.6 7,.85 -7,1.1 7,1.36 0"
                + "|R 0 " + OaR0 + ",.3 -3 9 0,.45 0 9 5,.6 -3 9 0,.75 0 9 5,.9 -3 9 0,1.05 0 9 5,1.2 -3 9 0,1.36 0 9 7,1.48 -8 14 0,1.8 -8 14 0,2.15 " + OaR0 + "|L 0 " + OaF0 + ",.3 3 -9 5,.45 3 -9 0,.6 0 -9 5,.75 3 -9 0,.9 0 -9 5,1.05 3 -9 0,1.2 0 -9 5,1.36 3 -9 0,1.48 10 -13 0,1.8 10 -13 0,2.15 " + OaF0,
        };
        static readonly string[] OaGuns =
        {
            "h 0 " + OaGr + "|b 0 " + OaBr + "|l 0 " + OaGl + "|B 0 " + OaBl,
            "c 0 0|n 0 0|h 0 " + OaGr + ",.22 6 24 28,.34 -16 22 29,.385 4 18 28,.44 38 7 28,.5 36 8 28,.62 20 34 28,1.4 16 30 30,1.56 0 32 32,1.75 6 24 29,1.95 " + OaGr + "|b 0 " + OaBr + ",.34 10 4,.44 -5 0,.5 -5 2,.62 12 6,1.4 10 10,1.56 60 24,1.95 " + OaBr
                + "|l 0 " + OaGl + ",.44 -4 -24 29,.62 20 -34 28,1.4 16 -30 30,1.56 0 -32 32,1.75 6 -24 29,1.95 " + OaGl + "|B 0 " + OaBl + ",.44 -30 20,.62 -12 6,1.4 -10 10,1.56 -60 24,1.95 " + OaBl + "|e 0 0,.37 0,.39 1,.45 1,.5 0,.68 0,.69 1,.74 1,.78 0|E 0 0,.68 0,.69 1,.74 1,.78 0",
            "c 0 0,.06 0,.2 1,1.85 1,2.1 0|n 0 0,.06 0,.2 1,1.85 1,2.1 0|h 0 " + OaGr + ",.2 2 28 30,.36 4 34 28,1.36 4 34 28,1.48 6 34 40,1.8 6 32 38,2.15 " + OaGr + "|b 0 " + OaBr + ",.2 60 20,.36 90 6,.7 90 -8,1.0 90 8,1.36 90 0,1.48 74 26,1.8 70 24,2.15 " + OaBr
                + "|l 0 " + OaGl + ",.2 2 -28 30,.36 4 -34 28,1.36 4 -34 28,1.48 6 -34 40,1.8 6 -32 38,2.15 " + OaGl + "|B 0 " + OaBl + ",.2 -60 20,.36 -90 -6,.7 -90 8,1.0 -90 -8,1.36 -90 0,1.48 -74 26,1.8 -70 24,2.15 " + OaBl + "|e 0 0,.24 0,.32 1,1.46 1,1.52 0|E 0 0,.24 0,.32 1,1.46 1,1.52 0",
        };
        static readonly KtClip[] oaBodyClips = new KtClip[OaBody.Length], oaGunClips = new KtClip[OaGuns.Length];
        static KtClip OaBodyClip(int i) => oaBodyClips[i] ?? (oaBodyClips[i] = new KtClip(OaBody[i]));
        static KtClip OaGunClip(int i) => oaGunClips[i] ?? (oaGunClips[i] = new KtClip(OaGuns[i]));
        const float OaPinEnd = 1.95f, OaMinceFrom = 0.12f, OaMinceEnd = 2.15f;  // s into the clips: back in the guard; where the Mincer's begins

        // --- A player's pose now -----------------------------------------------------------------------------------------------

        sealed class OaState
        {
            public readonly KtBody K = new KtBody { Loose = 1f, Walks = true, Legs = 99f };
            public readonly float[] Guns = new float[KtN], GunsFrom = new float[KtN];
            public readonly List<KtPath>[] Path = { new List<KtPath>(), new List<KtPath>(), new List<KtPath>() };  // the knife, the right rifle, the left
            public int Clip, Beat, Seq = -1, SwatL, SwatR;
            public float At, Start, Rate = 1f;   // the clip's clock
            public float SwatAtL = -9f, SwatAtR = -9f, Spin;
            public Vector3 Grip = new Vector3(58f, 0f, 23f);  // px ahead of it and to its right: what the rifles shut on
            public float GripR = 14f;
            public float Clock = -9f;
        }
        readonly Dictionary<int, OaState> oaStates = new Dictionary<int, OaState>();

        bool OaOn(Player p) => In3D && WpReady && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.OutOfAmmo && !p.Downed && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        static float OaTime(OaState s, float now) => s.Start + (now - s.At) * s.Rate;

        /// Move `clip` from `start` s into it, out of the pose it's in.
        static void OaGo(OaState s, int clip, float start, float rate, float now)
        {
            System.Array.Copy(s.K.Now, s.K.From, KtN); System.Array.Copy(s.Guns, s.GunsFrom, KtN);
            foreach (int k in KtRound)
                s.K.From[k] -= 360f * Mathf.Round(s.K.From[k] / 360f);
            s.Clip = clip; s.Start = start; s.Rate = rate; s.At = now; s.K.At = now; s.K.Stepped = clip > 0;
        }

        OaState OaOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!oaStates.TryGetValue(key, out var s))
                oaStates[key] = s = new OaState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            var b = s.K;
            b.Weapon = p.Weapon.Id;
            bool cold = s.Seq < 0 || now - s.Clock > 0.3f || now < s.Clock;
            if (cold)
            {
                s.Seq = p.AmmoSeq; s.SwatL = p.SwatSeqL; s.SwatR = p.SwatSeqR; s.Spin = 0f; s.SwatAtL = s.SwatAtR = now - 9f;
                s.Clock = b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim; b.LegsOn = 0f;
                foreach (var path in s.Path) path.Clear();
                OaGo(s, 0, 0f, 1f, now - 9f);
                OaShown(p, s, now);
            }
            float was = s.Clock, dt = Mathf.Clamp(now - was, 0f, 0.05f);
            if (p.AmmoSpin > 0f && s.Spin <= 0f)
                OaGo(s, 2, OaMinceFrom + Game.AmmoSpinTime - p.AmmoSpin, 1f, now);
            else if (p.AmmoSeq != s.Seq && p.AmmoMove > 0)
            {
                int m = p.AmmoMove - 1;
                float from = AmmoMotion.From[m], rate = PwLone ? 1f : game.FireRate(p);
                if (s.Clip == 1 && m > 0 && Mathf.Abs(OaTime(s, now) - from) < 0.12f)
                    s.Rate = rate * Mathf.Clamp(1f + (from - OaTime(s, now)) * 4f, 0.7f, 1.4f);  // (it's there already: on through the clip, a little faster or slower)
                else
                    OaGo(s, 1, from, rate, Mathf.Max(was, now - 0.02f));
                s.Beat = m;
            }
            else if (s.Clip == 1 && (p.AmmoMove == 0 && s.Beat < 4 && OaTime(s, now) > AmmoMotion.From[s.Beat] + AmmoMotion.Total[s.Beat] || p.Parrying || p.StunT > 0f)
                || s.Clip == 1 && OaTime(s, now) > OaPinEnd || s.Clip == 2 && (OaTime(s, now) > OaMinceEnd || p.AmmoSpin <= 0f && OaTime(s, now) < OaMinceFrom + Game.AmmoSpinTime - 0.25f))
                OaGo(s, 0, 0f, 1f, now);  // (let go of, or cut short)
            s.Spin = p.AmmoSpin; s.Seq = p.AmmoSeq;
            if (p.SwatSeqL != s.SwatL) { s.SwatL = p.SwatSeqL; s.SwatAtL = now; }
            if (p.SwatSeqR != s.SwatR) { s.SwatR = p.SwatSeqR; s.SwatAtR = now; }
            OaReach(p, s, dt);
            b.LegsOn = Mathf.MoveTowards(b.LegsOn, s.Clip > 0 ? 1f : 0f, dt / 0.1f);
            b.Loose = 1f - b.LegsOn;

            // From the last frame to this one in small steps, for the light behind the knife and the rifles
            float u = p.Def.BodyR / 18f * MsHeroU, turn = MathX.WrapPi(p.Aim - b.Aim);
            int n = s.Clip > 0 || now - Mathf.Max(s.SwatAtL, s.SwatAtR) < OaSwatTime ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.003f), 1, 12) : 1;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f), aim = b.Aim + turn * f;
                OaShown(p, s, t);
                V2 at = b.Disp + (p.Disp - b.Disp) * f;
                Vector3 hand = KtV(b.Now, KtHand), way = KtWay(b.Now[KtBlade], b.Now[KtBlade + 1]);
                OaLeave(s.Path[0], b.Now, at, aim, u, hand + way * 6f, hand + way * 38f, b.Now[KtCut], t);
                for (int g = 1; g >= -1; g -= 2)
                {
                    OaGun(p, s, t, g, u, out var mount, out var end, out float club, out float lit);
                    OaLeave(s.Path[g > 0 ? 1 : 2], b.Now, at, aim, u, mount + end * 8f, mount + end * (OaFar(club) + 5f), lit, t);
                }
            }
            s.Clock = b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            foreach (var path in s.Path)
                while (path.Count > 0 && now - path[0].T > OaLife)
                    path.RemoveAt(0);
            return s;
        }

        static void OaLeave(List<KtPath> path, float[] v, V2 at, float aim, float u, Vector3 from, Vector3 to, float lit, float t)
        {
            if (lit <= 0.02f && (path.Count == 0 || path[path.Count - 1].E <= 0f))
                return;
            path.Add(new KtPath { In = KtAt(v, at, aim, u, from), Tip = KtAt(v, at, aim, u, to), T = t, E = Mathf.Max(0f, lit) });
        }

        /// The body and the rifles at `t`: the move's, out of the last pose.
        static void OaShown(Player p, OaState s, float t)
        {
            KtClip body = OaBodyClip(s.Clip), guns = OaGunClip(s.Clip);
            float at = OaTime(s, t), into = KtSoft((t - s.At) / (s.Clip == 0 ? 0.22f : 0.07f)), calm = Mathf.Sin(t * 2.4f);
            var v = s.K.Now;
            for (int k = 0; k < KtN; k++)
            {
                v[k] = Mathf.Lerp(s.K.From[k], body.At(k, at, 0f), into);
                s.Guns[k] = Mathf.Lerp(s.GunsFrom[k], guns.At(k, at, 0f), into);
            }
            v[KtHand + 2] += 0.4f * calm * into; v[KtLeft + 2] += 0.4f * calm * into; v[KtCrouch] += 0.35f * calm * into;
        }

        static float OaS(float t, float a, float b) => KtSoft((t - a) / (b - a));

        /// How shut the rifles are on whoever is between them, `t` s into Pin and Carve.
        static float OaShut(float t) => OaS(t, 0.6f, 0.68f) * (1f - OaS(t, 1.4f, 1.5f));

        /// Where the rifles shut: on the one they hold, before that on the one they are about to, or on nothing.
        void OaReach(Player p, OaState s, float dt)
        {
            float t = OaTime(s, KtClock);
            if (s.Clip != 1 || t < 0.5f || t > 1.55f)
                return;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            Enemy on = null;
            if (p.AmmoGrab != 0)
                game.Enemies.TryGetValue(p.AmmoGrab, out on);
            else if (t < 0.8f)
            {
                float near = 105f;
                foreach (var e in game.Enemies.Values)
                {
                    V2 d = e.Disp - p.Disp;
                    float gap = d.Length - e.Radius;
                    if (e.Hp > 0f && gap < near && d.Dot(dir) > 0.6f * d.Length)
                    {
                        near = gap;
                        on = e;
                    }
                }
            }
            Vector3 to = new Vector3(56f, 0f, 24f);
            float wide = 5f;
            if (on != null)
            {
                V2 d = on.Disp - p.Disp;
                to = new Vector3(d.Dot(dir) + 2f, d.Dot(side), 23f + (p.AmmoGrab != 0 && OaLifts(on) ? OaLiftZ * OaUp(t) : 0f));
                wide = on.Radius * 0.72f;
            }
            float k = t < 0.62f ? 1f : 1f - Mathf.Exp(-28f * dt);
            s.Grip = Vector3.Lerp(s.Grip, to, k); s.GripR = Mathf.Lerp(s.GripR, wide, k);
        }

        static float OaFar(float club) => (club < 0.5f ? 20.5f : 28f) * SdK * OaGunSize;  // from the mount to the rifle's far end

        /// A rifle at `t` (`g` 1 the right): its mount, the way its far end points, both in the figure's frame, how it's held and its light.
        static void OaGun(Player p, OaState s, float t, int g, float u, out Vector3 at, out Vector3 way, out float club, out float lit)
        {
            var c = s.Guns; var v = s.K.Now;
            at = KtV(c, g > 0 ? KtHand : KtLeft) + new Vector3(0f, 0f, 0.5f * Mathf.Sin(t * 2.4f + g));
            way = g > 0 ? KtWay(c[KtBlade], c[KtBlade + 1]) : KtWay(c[TmBlade], c[TmBlade + 1]);
            club = g > 0 ? c[KtCrouch] : c[KtLean]; lit = g > 0 ? c[KtCut] : c[TmCut];
            float when = OaTime(s, t);
            if (s.Clip == 1 && when > 0.6f && when < 1.5f)
            {
                float open = s.GripR + 26f * (1f - OaS(when, 0.66f, 0.74f));
                OaFix(v, s.Grip + new Vector3(0f, g * open, 0f), -24f * g, 4f, OaShut(when), club, u, ref at, ref way);
            }
            float q = (t - (g > 0 ? s.SwatAtR : s.SwatAtL)) / OaSwatTime;
            if (q <= 0f || q >= 1f || s.Clip == 2 || s.Clip == 1 && when > 0.6f && when < 1.5f)
                return;
            float w = Mathf.Sin(q * MathX.Pi), round = MathX.WrapPi((g > 0 ? p.SwatAngR : p.SwatAngL) - p.Aim) + (0.9f - 1.8f * q) * -g;  // (out to the shot and through it)
            KtAxes(0f, out V2 ahead, out V2 right);
            V2 d = V2.FromAngle(round);
            float x = d.Dot(ahead), y = d.Dot(right);
            OaFix(v, new Vector3(x, y, 0f) * OaSwatOut + new Vector3(0f, 0f, 24f), Mathf.Atan2(y, x) * Mathf.Rad2Deg, 0f, Mathf.Clamp01(1.5f * w), club, u, ref at, ref way);
            lit = Mathf.Max(lit, w);
        }

        /// A rifle's far end at `tip` (px from its feet: ahead, right, up), pointing `round` and `up`, as far as `w` has it.
        static void OaFix(float[] v, Vector3 tip, float round, float up, float w, float club, float u, ref Vector3 at, ref Vector3 way)
        {
            if (w <= 0f)
                return;
            Vector3 d = KtUnturn(v, KtWay(round, up)), hips = new Vector3(0f, 0f, KtHips), to = KtUnturn(v, tip / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips - d * OaFar(club);
            at = Vector3.Lerp(at, to, w); way = Vector3.Lerp(way, d, w);
            way = way.sqrMagnitude < 0.01f ? d : way.normalized;
        }

        // --- Who they hold -------------------------------------------------------------------------------------------------------

        struct OaPinned { public int Id; public float Z; }
        readonly List<OaPinned> oaHeld = new List<OaPinned>();

        static bool OaLifts(Enemy e) => !e.Def.IsBoss && !e.Def.Heavy && e.Def.Speed > 0f && e.Stand == null;

        static float OaUp(float t) => OaS(t, 0.76f, 0.88f) * (1f - OaS(t, 1.46f, 1.54f));

        /// UpdateJuice, once the poses are in: who's between the rifles is where they have it now, shaken by each cut.
        void OaCarry()
        {
            oaHeld.Clear();
            foreach (var p in game.Players.Values)
            {
                if (p.AmmoGrab == 0 || !OaOn(p) || !game.Enemies.TryGetValue(p.AmmoGrab, out var e) || e.Hp <= 0f || !OaLifts(e))
                    continue;
                var s = OaOf(p);
                float t = OaTime(s, KtClock);
                if (s.Clip != 1 || t < 0.7f || t > 1.6f)
                    continue;
                V2 to = p.Disp + V2.FromAngle(p.Aim) * (Game.AmmoHoldOut + e.Radius);
                e.Disp += (to - e.Disp) * OaS(t, 0.72f, 0.86f);
                if (t > 0.86f && t < 1.3f)
                    e.Disp += V2.FromAngle(p.Aim).Orthogonal() * (1.6f * Mathf.Sin(t * 70f));
                oaHeld.Add(new OaPinned { Id = e.Id, Z = OaLiftZ * OaUp(t) });
            }
        }

        /// Is it held between someone's rifles?
        bool OaPins(Enemy e)
        {
            foreach (var h in oaHeld)
                if (h.Id == e.Id)
                    return true;
            return false;
        }

        /// How high the rifles have it (LiftOf).
        float OaLift(Enemy e)
        {
            if (Pv3D)
                foreach (var h in oaHeld)
                    if (h.Id == e.Id)
                        return h.Z;
            return 0f;
        }

        // --- The figure ----------------------------------------------------------------------------------------------------------

        void OaPart(string part, Vector3 at, Vector3 x, Vector3 z, float scale, float sx, Rgba hot = default(Rgba))
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            BmPlace(at, x, z);
            bmScale = scale; bmTint = Rgba.White; bmHot = hot;
            BmDraw(g.M.Part(part, BmLevel), sx, 0f);
            bmHot = default(Rgba);
        }

        /// A rifle arm: a shoulder, an elbow and the mount; stretched out it's a lattice of short links.
        void OaArm(Vector3 pad, Vector3 mount, Vector3 way, int s)
        {
            Vector3 d = mount - pad, dir = d.normalized;
            float len = d.magnitude;
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 24f));
            Vector3 was = pad, bend = new Vector3(-0.5f, s * 0.75f, 0.75f);
            bend = (bend - dir * Vector3.Dot(bend, dir)).normalized;
            float k = SdK * (n > 2 ? 1.12f : 1f), slack = n == 2 ? Mathf.Sqrt(Mathf.Max(9f, 23f * 23f - len * len * 0.25f)) : 5.5f;
            OaPart("MechJoint", pad, Vector3.right, Vector3.forward, SdK * 1.1f, 1f);
            for (int i = 1; i <= n; i++)
            {
                Vector3 q = i == n ? mount : pad + d * ((n == 2 ? 0.46f : (float)i / n)) + bend * (n == 2 ? slack : i % 2 == 1 ? slack : -slack);
                Vector3 l = q - was;
                OaPart("MechArm", was, l, bend, k, l.magnitude / (10f * k));
                OaPart("MechJoint", q, l, bend, k * (i == n ? 0.9f : 1f), 1f);
                was = q;
            }
            OaPart("MechMount", mount, way, Vector3.forward, SdK * OaGunSize, 1f);
        }

        /// The whole Soldier: the figure in its pose, the arms and rifles, the knife (PvSoldier3D).
        bool OaSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var s = OaOf(p);
            var v = s.K.Now;
            int role = Mathf.Min((int)p.Role, 2);
            Vector3 blade = KtWay(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            }
            float acting = SdGesture(p, false, rh / SdK, lh / SdK, 0f, out var free, out _);  // (its free hand throws and calls: SoldierPose3D.cs)
            if (acting > 0f)
            {
                if (sdMoveNow != null)
                    SdOwnTurn(v[KtTwist] * Mathf.Deg2Rad, acting);
                lh = Vector3.Lerp(lh, free * SdK, acting);
            }
            mU = unit * MsHeroU;
            heroRodR = blade; heroRodL = new Vector3(0.3f, 0f, 0.95f); heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero;
            HaGun(body, 0f, ref rh, ref lh);  // (nor in its own body: HeroArms.cs)
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            if (sdOn)
                SdHeld(p);
            sdOn = false; sdMoveNow = null;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            const float size = SdK * OaGunSize;
            for (int g = 1; g >= -1; g -= 2)
            {
                OaGun(p, s, KtClock, g, u, out var at, out var way, out float club, out float lit);
                OaArm((g > 0 ? body.R : body.L) + new Vector3(-3f, g * 1.5f, 4.5f), at, way, g);
                Vector3 side = Vector3.Cross(Vector3.forward, way);
                side = side.sqrMagnitude < 0.02f ? Vector3.up : side.normalized;
                Vector3 up = Vector3.Cross(way, side);
                float a = club * MathX.Pi;  // (twirled round to be held by the barrel)
                Vector3 x = way * Mathf.Cos(a) + up * Mathf.Sin(a), z = up * Mathf.Cos(a) - way * Mathf.Sin(a);
                OaPart("TwinRifle", at - x * (17f * size * Mathf.Clamp01(club)), x, z, size, 1f, lit > 0.05f ? OaCyan.WithAlpha(0.35f * Mathf.Min(1f, lit)) : default(Rgba));
            }
            Vector3 flat = Vector3.Cross(blade, Vector3.up);
            if (flat.sqrMagnitude < 0.05f)
                flat = Vector3.forward;
            float cut = v[KtCut];
            OaPart("AmmoKnife", rh, blade, flat, SdK * 1.25f, 1f);
            OaPart("AmmoKnifeBlade", rh, blade, flat, SdK * 1.25f, 1f, cut > 0.05f ? OaGold.WithAlpha(0.75f * Mathf.Min(1f, cut)) : default(Rgba));
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        /// KtTrails: everything of Out of Ammo's in the air; `glow`: the additive pass.
        void OaDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
                if (OaOn(p))
                {
                    var s = OaOf(p);
                    for (int i = 0; i < 3; i++)
                        OaTrail(p, s.Path[i], i == 0, glow);
                }
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur || fx.Kind != FxKind.AmmoHit && fx.Kind != FxKind.AmmoSwat && fx.Kind != FxKind.AmmoWave)
                    continue;
                int seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, code = Mathf.RoundToInt(fx.Pos2.Y);
                EfBegin(fx.Pos, 24f);
                if (fx.Kind == FxKind.AmmoWave)
                {
                    oaCol = OaCyan;
                    OaWave(fx.Pos, fx.Radius + 8f, fx.T, glow);
                }
                else if (fx.Kind == FxKind.AmmoSwat)
                {
                    OaStop(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), fx.Radius, fx.T, seed, glow);
                    OaBatted(fx, glow);
                }
                else
                {
                    oaCol = code == 2 || code == AmmoMotion.Pincer || code == Game.AmmoFxSpin && seed % 2 == 0 ? OaCyan : OaGold;
                    float size = code == Game.AmmoFxBag ? 2.4f : code == AmmoMotion.Boot ? 1.7f : code == 2 ? 1.1f : code == 1 ? 0.95f : code == Game.AmmoFxBowl ? 1f : 0.8f;
                    OaHit(new Vector3(fx.Pos.X, fx.Pos.Y, code == AmmoMotion.Carve ? 36f : 24f), fx.Radius, size, fx.T, seed, glow);
                }
                EfEnd();
            }
        }

        /// A shot on its way out, the rifles' colour now.
        void OaBatted(Effect fx, bool glow)
        {
            float q = fx.T / fx.Dur, left = 1f - q * q;
            V2 c = fx.Pos + (fx.Pos2 - fx.Pos) * q, back = (fx.Pos2 - fx.Pos).Normalized() * -14f;
            if (glow)
            {
                EfPuff(c, 24f, 13f * left, OaCyan.WithAlpha(0.5f * left));
                return;
            }
            EfBar(new Vector3(c.X, c.Y, 24f), new Vector3(c.X + back.X, c.Y + back.Y, 24f), 4.4f * left, 0.4f, OaCyan.WithAlpha(0.8f * left), OaCyan.WithAlpha(0f));
            EfBall(c, 24f, 5.4f * left, OaCyan, 10);
            EfBall(c, 24.6f, 2.6f * left, Rgba.White.Mix(OaCyan, 0.35f), 8);
        }

        /// What the knife or a rifle left in the air.
        void OaTrail(Player p, List<KtPath> path, bool knife, bool glow)
        {
            if (path.Count < 2)
                return;
            EfBegin(p.Disp);
            Rgba col = knife ? OaGold : OaCyan, deep = knife ? new Rgba(0.6f, 0.22f, 0.04f) : new Rgba(0.05f, 0.25f, 0.45f);
            for (int i = 1; i < path.Count; i++)
            {
                KtPath a = path[i - 1], b = path[i];
                float x = a.E * Mathf.Clamp01(1f - (KtClock - a.T) / OaLife), y = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / OaLife);
                if (x + y < 0.01f || (b.Tip - a.Tip).sqrMagnitude < 0.01f)
                    continue;
                KtSlice(a, b);
                if (glow)
                {
                    TmStrip(Vector3.Lerp(a.In, a.Tip, 0.4f), Vector3.Lerp(b.In, b.Tip, 0.4f), b.Tip, a.Tip, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(0.35f * y), col.WithAlpha(0.35f * x));
                    continue;
                }
                TmStrip(a.In, b.In, b.Tip, a.Tip, deep.WithAlpha(0.04f * x), deep.WithAlpha(0.04f * y), col.WithAlpha(0.6f * y), col.WithAlpha(0.6f * x));
                TmStrip(Vector3.Lerp(a.In, a.Tip, 0.9f), Vector3.Lerp(b.In, b.Tip, 0.9f), b.Tip, a.Tip, OaPale.WithAlpha(0.2f * x), OaPale.WithAlpha(0.2f * y), OaPale.WithAlpha(0.95f * y), OaPale.WithAlpha(0.95f * x));
            }
            EfEnd();
        }

        /// A blow: a white core, spikes the way it went, sparks off steel.
        /// `lean`: one of a crowd struck at once, half the pieces.
        void OaHit(Vector3 at, float dir, float k, float a, int seed, bool glow, bool lean = false)
        {
            float life = 0.2f + 0.08f * k, u = a / life;
            V2 c = new V2(at.x, at.y);
            Vector3 way = new Vector3(Mathf.Cos(dir), Mathf.Sin(dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            if (a < 0.5f && !glow)
                for (int i = 0, n = lean ? 6 : 12; i < n; i++)
                {
                    float sp = 90f + 170f * Mathf.Abs(EfNoise(seed + i * 3)), vz = 60f + 90f * EfNoise(seed + i * 5), z = at.z + vz * a - 430f * a * a;
                    if (z < 1f)
                        continue;
                    V2 w = V2.FromAngle(dir + 1.1f * EfNoise(seed + i * 7)), q = c + w * (sp * a * k);
                    float back = 0.035f * sp * k, fall = (vz - 860f * a) * 0.035f;
                    EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - w.X * back, q.Y - w.Y * back, Mathf.Max(0.5f, z - fall)), 2f * (1f - a / 0.5f), 0.3f, OaPale.Mix(OaSpark, Mathf.Clamp01(a * 6f)).WithAlpha(1f), OaSpark.WithAlpha(0f));
                }
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), grow = KnUp(u * 1.4f);
            if (glow)
            {
                EfPuff(c, at.z, (15f + 24f * grow) * k, oaCol.WithAlpha(0.55f * fade));
                return;
            }
            EfPuff(c, at.z, (12f - 6f * u) * k, OaPale.WithAlpha(0.95f * fade));
            for (int i = 0, n = lean ? 5 : 8; i < n; i++)
            {
                float g = i * MathX.Tau / n + EfNoise(seed + i), w = 0.5f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * w * 1.2f).normalized;
                float l0 = (5f + 28f * grow) * k, l1 = l0 + (18f + 8f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = at + d * l0, q = at + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.2f * k * (1f - u), 0.4f, OaPale.WithAlpha(fade), oaCol.WithAlpha(fade));
            }
        }

        /// A shot stopped on the light: a ripple on it and a few sparks.
        void OaStop(Vector3 at, float dir, float a, int seed, bool glow)
        {
            float u = a / 0.24f;
            if (u >= 1f)
                return;
            V2 c = new V2(at.x, at.y);
            Rgba col = OaCyan;
            if (glow)
            {
                EfPuff(c, at.z, 10f + 14f * u, col.WithAlpha(0.7f * (1f - u)));
                return;
            }
            Vector3 across = new Vector3(-Mathf.Sin(dir), Mathf.Cos(dir), 0f), up = Vector3.forward;
            float r = 4f + 15f * KnUp(u);
            Vector3 was = at + across * r;
            for (int i = 1; i <= 14; i++)
            {
                float g = i * MathX.Tau / 14f; Vector3 q = at + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * r;
                EfBar(was, q, 2.6f * (1f - u), 2.6f * (1f - u), OaPale.WithAlpha(1f - u), col.WithAlpha(1f - u));
                was = q;
            }
            EfPuff(c, at.z, 8f * (1f - u), OaPale.WithAlpha(1f - u));
        }

        /// The end of a spin: a ring of air, and the floor left whole.
        void OaWave(V2 at, float r, float a, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.4f), grow = KnUp(u), fade = 1f - u;
            if (u >= 1f)
                return;
            for (int i = 0; i < (glow ? 1 : 3); i++)
                EfWave(at, r * grow * (1f - 0.16f * i), (glow ? 30f : 20f - 6f * i) * fade + 2f, (i == 1 ? OaPale : i == 2 ? OaGold : oaCol).WithAlpha((glow ? 0.45f : 0.85f - 0.2f * i) * fade));
        }
    }
}
