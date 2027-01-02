using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Blood Ravager in the 3D view: the Blood Widow (Docs/BloodRavagerRework.md; the rules and the walk: Core/BloodRavager.cs; without its model, without Visual effects, and flat: BloodRavagerLook.cs).
    ///   - The cast: a pool whirls open under him and a giant spider of blood and bone heaves up out of it with him in it to the waist, a leg at a time (RavagerGait.OutAt, StandAt).
    ///   - It walks on this screen's own RavagerGait, fed the drawn position; standing, its front pair rears up, cocked.
    ///   - A lash (FxKind.RavagerLash): a leg rears and is driven right through the enemy, then swings back. The blow lands with the game's (RvLashTime * RvLashHitAt).
    ///   - What it runs over it bites: its fangs shut and the enemy is thrown up.
    ///   - The end: its legs curl up under it like a dead spider's, the heart in it races, it bursts, and he drops out of it.
    /// RwOf keeps what each one is at, once a frame. The floor: RwFloor; the model: RwUnder (Tools/Blender/stones.py, `BloodWidow`); the blood and the light: RwDraw (KatanaMoves.cs);
    /// his body: RwPose (HemoMoves.cs); how high he is carried: RwAloft (LeapSlamLook.cs). With Visual effects off: BloodRavagerLook.cs.
    public partial class ArenaApp
    {
        const int RwThings = 150000000;  // (their ids for MsThingBegin: + a player's)
        const float RwHigh = 36f,        // how high he sits in it
            RwFall = 0.3f,               // the end: how long it curls before it bursts
            RwGone = 2f,                 // and when the last of it is off the floor
            RwBack = 0.19f, RwLashLen = 0.36f,  // a lash: when the leg draws back, and when it stands again
            RwFem = 46f, RwTib = 44f, RwTar = 42f, RwLong = 172f;  // its bones, and as far as a leg can stretch
        enum RwKind { Cast, Plant, Step, Stab, Pierce, Ram, Burst }

        sealed class RwLeg
        {
            public float LashAt = -9f;
            public Vector3 Tip, From, Hip;  // where its point is; where that and its hip were as the lash began
            public V2 At;                   // the enemy
            public int Foe;
            public bool Hit = true;
        }

        sealed class RwFx
        {
            public RwKind Kind;
            public Vector3 At;
            public float Way, T0, R;
            public int Seed;
            public Func<float, Vector3> Path;  // (a stab's)
        }

        sealed class RwBody
        {
            public float Born, Ended = -1f, Clock = -9f, Sway, Bob, Bite = -9f, LashR = -9f, LashL = -9f;
            public bool On, Burst;
            public readonly RavagerGait Gait = new RavagerGait();
            public readonly RwLeg[] Legs = new RwLeg[RavagerGait.Legs];
            public readonly List<RwFx> Fx = new List<RwFx>();
            public readonly Dictionary<int, float> Rammed = new Dictionary<int, float>();
            public readonly HashSet<Effect> Seen = new HashSet<Effect>();
            public float Age => Clock - Born;
            public float End => Ended < 0f ? -1f : Clock - Ended;  // s since it ended; -1 while it's out
            public float Fast => Mathf.Clamp01(Gait.Vel.Length / 430f);
        }

        readonly Dictionary<int, RwBody> rwBodies = new Dictionary<int, RwBody>();
        readonly Dictionary<int, float> rwHops = new Dictionary<int, float>();  // (an enemy's id: when it was thrown up)

        static readonly Vector2[] RwHips = { new Vector2(17f, 15f), new Vector2(7f, 18f), new Vector2(-4f, 18f), new Vector2(-14f, 15f) };
        static readonly float[] RwWebs = { 0.62f, 1f };

        /// He rises with it and shouts it out of the floor, then rides with his hands over its back.
        static readonly KtClip RwRise = new KtClip("h 0 13 9 24,.08 10 5 14,.14 11 6 14,.26 -2 27 48,.5 0 29 49,.8 13 20 30|l 0 13 -9 24,.08 10 -5 14,.14 11 -6 14,.26 -2 -27 48,.5 0 -29 49,.8 13 -20 30|n 0 14,.1 40,.15 42,.27 -22,.5 -18,.8 8|c 0 4,.1 9,.15 9,.27 0,.8 0|w 0 0|s 0 0"),
            RwDrop = new KtClip("h 0 12 22 30,.2 8 27 40,.34 6 24 46,.46 21 9 8,.7 20 10 9,1.05 13 12 24|l 0 12 -22 30,.2 8 -27 40,.34 6 -24 46,.46 2 -24 30,.7 0 -22 28,1.05 14 -11 25|n 0 10,.2 -14,.34 -10,.46 46,.7 40,1.05 12|c 0 0,.34 0,.46 13,.7 12,1.05 4|w 0 0|s 0 0|R 0 -6 7 0,.4 -10 8 0,.7 -10 8 0,1.05 -6 7 0|L 0 7 -6 0,.4 10 -8 0,.7 10 -8 0,1.05 7 -6 0");

        bool RwOn => Ef3D && fxOn && AbMade("BloodWidow");  // (Visual effects off stops its clock, KtClock)

        // --- Its clock -------------------------------------------------------------------------------------------------------------------

        /// This player's spider, brought to this frame; null: there's none, nor anything left of one.
        RwBody RwOf(Player p)
        {
            bool on = Game.RavagerOn(p);
            int id = unchecked(p.Id + pwSalt);  // (a menu preview's are its own)
            if (!rwBodies.TryGetValue(id, out var b))
            {
                if (!on)
                    return null;
                rwBodies[id] = b = new RwBody();
                for (int i = 0; i < b.Legs.Length; i++)
                    b.Legs[i] = new RwLeg();
            }
            float now = KtClock;
            if (b.Clock == now)
                return b;
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f);
            b.Clock = now;
            if (on && !b.On)
            {
                b.Born = now - p.RvT; b.Ended = -1f; b.Burst = false; b.Bite = b.LashL = b.LashR = -9f; b.Sway = b.Bob = 0f;
                b.Gait.Reset(p.Disp, p.Aim, p.RvT);
                foreach (var l in b.Legs)
                {
                    l.LashAt = -9f;
                    l.Hit = true;
                }
                if (p.RvT < 0.4f)
                    RwAdd(b, RwKind.Cast, V3(p.Disp.X, p.Disp.Y, 0f), 0f, 1f);
            }
            if (!on && b.On)
                b.Ended = now;
            b.On = on;
            if (b.End > RwGone)
            {
                rwBodies.Remove(id);
                return null;
            }
            if (on)
                RwWalk(p, b, dt);
            RwLashes(p, b);
            if (on && b.Gait.Vel.Length > Game.RvRamSpeed)
                RwRams(p, b);
            if (b.End >= RwFall && !b.Burst)
            {
                b.Burst = true;
                RwAdd(b, RwKind.Burst, V3(p.Disp.X, p.Disp.Y, 0f), 0f, 1f);
                RwShake(p, 9f, 0.25f);
            }
            for (int i = 0; i < b.Legs.Length; i++)
            {
                Vector3 hip = RwHip(p, b, i), tip = RwTip(p, b, i), d = tip - hip;
                b.Legs[i].Tip = d.magnitude > RwLong ? hip + d * (RwLong / d.magnitude) : tip;
            }
            for (int i = b.Fx.Count - 1; i >= 0; i--)
                if (now - b.Fx[i].T0 > (b.Fx[i].Kind == RwKind.Burst || b.Fx[i].Kind == RwKind.Cast ? 2f : b.Fx[i].Kind == RwKind.Step ? 1.1f : 1.4f))
                    b.Fx.RemoveAt(i);
            return b;
        }

        void RwWalk(Player p, RwBody b, float dt)
        {
            var g = b.Gait;
            for (int i = 0; i < b.Legs.Length; i++)
                g.Busy[i] = b.Clock - b.Legs[i].LashAt < RwLashLen;
            g.Age = b.Age - dt;  // (the picture's clock, a slow frame or not)
            g.Update(p.Disp, p.Aim, dt);
            b.Sway = Mathf.Lerp(b.Sway, g.Turned, 0.12f);
            b.Bob = Mathf.Lerp(b.Bob, g.Stepping ? 1f : 0f, 0.3f);
            for (int i = 0; i < b.Legs.Length; i++)
                if ((g.Landed & (1 << i)) != 0)
                {
                    bool first = b.Age < RavagerGait.StandAt(i) + 0.05f;
                    RwAdd(b, first ? RwKind.Plant : RwKind.Step, V3(g.Foot[i].X, g.Foot[i].Y, 0f), g.Vel.Angle, first || g.Vel.Length > 120f ? 1f : 0.6f);
                }
        }

        /// The game's lashes: a leg each, and the blow when it lands.
        void RwLashes(Player p, RwBody b)
        {
            float now = b.Clock;
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.RavagerLash || Mathf.RoundToInt(fx.Radius) != p.Id || !b.Seen.Add(fx))
                    continue;
                int i = Mathf.RoundToInt(fx.Pos2.X), foe = Mathf.RoundToInt(fx.Pos2.Y);
                if (i < 0 || i >= b.Legs.Length || !game.Enemies.TryGetValue(foe, out var e))
                    continue;
                var l = b.Legs[i];
                l.Foe = foe; l.LashAt = now - fx.T; l.Hit = false; l.At = e.Disp;
                l.Hip = RwHip(p, b, i);
                l.From = b.Age < RavagerGait.OutAt(i) ? l.Hip : l.Tip;
                if (MathX.WrapPi((e.Disp - p.Disp).Angle - p.Aim) > 0f) b.LashR = now;
                else b.LashL = now;
                var stab = new RwFx { Kind = RwKind.Stab, T0 = l.LashAt, Path = a => RwWay(l, a) };
                b.Fx.Add(stab);
            }
            foreach (var l in b.Legs)
            {
                if (now - l.LashAt < RwBack && game.Enemies.TryGetValue(l.Foe, out var e))
                    l.At = V2.Lerp(l.At, e.Disp, 0.5f);
                if (l.Hit || now - l.LashAt < Game.RvLashTime * Game.RvLashHitAt)
                    continue;
                l.Hit = true;
                RwAdd(b, RwKind.Pierce, V3(l.At.X, l.At.Y, 18f), (l.At - p.Disp).Angle, 1f);
                RwThrow(l.Foe);
                RwShake(p, 2.4f, 0.12f);
            }
        }

        void RwRams(Player p, RwBody b)
        {
            foreach (var e in game.Enemies.Values)
            {
                if (e.Hp <= 0f || e.SpawnT > 0f || Game.IsHidden(e) || e.Disp.FartherOrAt(p.Disp, p.Def.BodyR + e.Radius + 12f) || b.Rammed.TryGetValue(e.Id, out float was) && b.Clock - was < Game.RvRamGap)
                    continue;
                b.Rammed[e.Id] = b.Bite = b.Clock;
                RwAdd(b, RwKind.Ram, V3(e.Disp.X, e.Disp.Y, 18f), (e.Disp - p.Disp + b.Gait.Vel * 0.12f).Angle, 1f);
                RwThrow(e.Id);
                RwShake(p, 3f, 0.14f);
            }
        }

        static void RwAdd(RwBody b, RwKind kind, Vector3 at, float way, float r) =>
            b.Fx.Add(new RwFx { Kind = kind, At = at, Way = way, R = r, T0 = b.Clock, Seed = (int)(Mathf.Abs(at.x * 3f + at.y * 7f + b.Clock * 131f)) % 9973 });

        /// (Only the one who rides it feels it.)
        void RwShake(Player p, float px, float life)
        {
            if (p.Id == game.MyId && pwSalt == 0)
                Rattle(px, life);
        }

        void RwThrow(int foe)
        {
            if (rwHops.Count > 64)
                rwHops.Clear();
            rwHops[foe] = KtClock;
        }

        /// How high an enemy it has just run through or bitten is thrown (LiftOf, LaunchLook.cs).
        float RwLift(Enemy e)
        {
            if (rwHops.Count == 0 || e.Def.IsBoss || !rwHops.TryGetValue(e.Id, out float at))
                return 0f;
            float u = (KtClock - at) / 0.24f;
            return u < 0f || u >= 1f ? 0f : (e.Def.Heavy ? 4f : 15f) * Mathf.Sin(MathX.Pi * u);
        }

        // --- Where it all is -------------------------------------------------------------------------------------------------------------

        /// How high he is carried (HeroAloft, LeapSlamLook.cs).
        float RwAloft(Player p)
        {
            if (!RwOn)
                return 0f;
            var b = RwOf(p);
            if (b == null)
                return 0f;
            float end = b.End, late = end - RwFall;
            if (end < 0f)
                return Mathf.Max(0f, RwHigh * VbSpring((b.Age - 0.16f) / 0.3f) + 1.2f * Mathf.Sin(b.Clock * 2.4f) - 2f * b.Bob);
            return late < 0f ? RwHigh - 21f * OrbSoft(end, 0f, RwFall) : Mathf.Max(0f, 15f + 110f * late - 620f * late * late);
        }

        /// He sits in it: no ring at his feet.
        bool RwRides(Player p) => RwOn && Game.RavagerOn(p) && p.RvT > 0.15f;

        BmBone RwTrunk(RwBody b)
        {
            float end = b.End, wave = 1.2f * Mathf.Sin(b.Clock * 2.4f);
            float z = end >= 0f ? Mathf.Lerp(RwHigh, 17f, OrbSoft(end, 0f, RwFall)) : Mathf.Lerp(2f, RwHigh, VbSpring((b.Age - 0.1f) / 0.3f)) - 3f * b.Bob + wave;
            return BmBone.Root.Turn(Vector3.zero, 0.10f * b.Fast - 0.25f * (1f - OrbSoft(b.Age, 0.1f, 0.5f)), b.Gait.Face, Mathf.Clamp(0.05f * b.Sway, -0.2f, 0.2f), V3(0f, 0f, z));
        }

        Vector3 RwHip(Player p, RwBody b, int i) => V3(p.Disp.X, p.Disp.Y, 0f) + RwTrunk(b).At(V3(RwHips[i / 2].x, i % 2 == 0 ? -RwHips[i / 2].y : RwHips[i / 2].y, 0f));

        /// Where a lashing leg's point is, `a` s into it: reared up over its hip, then driven through the enemy and out behind.
        static Vector3 RwWay(RwLeg l, float a)
        {
            Vector3 e = V3(l.At.X, l.At.Y, 17f), d = e - l.Hip;
            d.z = 0f;
            float far = d.magnitude;
            d = far < 0.01f ? V3(1f, 0f, 0f) : d / far;
            Vector3 up = l.Hip + d * (0.35f * far) + V3(0f, 0f, 62f), hit = e + d * 15f - V3(0f, 0f, 5f);
            return a < 0.04f ? Vector3.Lerp(l.From, up, OrbEase(a, 0f, 0.04f))
                : a < 0.08f ? Vector3.Lerp(up, hit, Mathf.Pow((a - 0.04f) / 0.04f, 1.6f))
                : hit + d * (4f * Mathf.Sin((a - 0.08f) * 70f) * Mathf.Exp(-(a - 0.08f) * 22f));
        }

        Vector3 RwTip(Player p, RwBody b, int i)
        {
            var g = b.Gait;
            var l = b.Legs[i];
            V2 o = V2.FromAngle(g.Face + RavagerGait.LegAng[i]);
            Vector3 mid = V3(p.Disp.X, p.Disp.Y, 0f), outw = V3(o.X, o.Y, 0f), foot = V3(g.Foot[i].X, g.Foot[i].Y, g.StepT[i] < 1f ? 24f * Mathf.Sin(g.StepT[i] * MathX.Pi) : 0f);
            if (b.End >= 0f)  // curled up under it
                return Vector3.Lerp(foot, mid + outw * 20f + V3(0f, 0f, 30f), OrbSoft(b.End, 0.02f * (i / 2), RwFall - 0.04f));
            float a = b.Clock - l.LashAt;
            if (a < RwBack)
                return RwWay(l, a);
            Vector3 rest = foot;
            if (!g.Down[i])  // out of the pool, high over it, and down
            {
                float u = OrbLin(b.Age, RavagerGait.OutAt(i), RavagerGait.StandAt(i));
                Vector3 high = mid + outw * 74f + V3(0f, 0f, 92f);
                rest = u < 0.6f ? Vector3.Lerp(mid + outw * 14f, high, OrbEase(u, 0f, 0.6f)) : Vector3.Lerp(high, foot, Mathf.Pow((u - 0.6f) / 0.4f, 1.7f));
            }
            else if (i < 2)  // standing, the front pair is up, cocked
            {
                float still = (1f - Mathf.Clamp01(g.Vel.Length / 90f)) * OrbSoft(b.Age, 0.8f, 1f);
                rest = Vector3.Lerp(foot, mid + outw * 72f + V3(0f, 0f, 62f + 5f * Mathf.Sin(b.Clock * 5f + i * 2f)), still);
            }
            if (a >= RwLashLen)
                return rest;
            float k = OrbSoft(a, RwBack, RwLashLen);
            return Vector3.Lerp(RwWay(l, RwBack), rest, k) + V3(0f, 0f, 34f * Mathf.Sin(MathX.Pi * k));
        }

        // --- The model -------------------------------------------------------------------------------------------------------------------

        /// A bone `at` a place on another, turned.
        static BmBone RwAt(BmBone on, Vector3 at, float pitch, float yaw = 0f)
        {
            var q = on.Turn(Vector3.zero, pitch, yaw);
            q.O = on.At(at);
            return q;
        }

        /// DrawRavagerUnder (BloodRavagerLook.cs): the spider; true when it's what stands here.
        bool RwUnder(Player p)
        {
            if (!RwOn)
                return false;
            var b = RwOf(p);
            if (b == null || b.End >= RwFall || b.Age < 0.06f)
                return true;
            int mode = pvMode;
            if (MsThingBegin(RwThings + p.Id, p.Disp, 0f, 1f, Game.RvBloodHi, 240f, (int)(b.Clock * 60f) & 0xfffff))
            {
                if (BmAb("BloodWidow"))
                    RwSpider(p, b);
                bmHot = default(Rgba);
                MsThingEnd();
            }
            FormDone(p.Disp, mode);
            return true;
        }

        void RwSpider(Player p, RwBody b)
        {
            float age = b.Age, end = b.End, size = Mathf.Lerp(0.25f, 1f, OrbEase(age, 0.08f, 0.34f)), dying = end < 0f ? 0f : OrbSoft(end, 0.05f, RwFall);
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(b.Clock * (end >= 0f ? 30f : 7.5f))), 3f);
            var body = RwTrunk(b);
            Rgba cold = end < 0f ? default(Rgba) : AbWhite.WithAlpha(0.55f * OrbSoft(end, 0.14f, RwFall));
            bmHot = cold;
            BmHang("body", body, 0f, size);
            bmHot = end >= 0f ? cold : AbWhite.WithAlpha(0.28f * beat);  // the heart in it
            BmHang("abd", RwAt(body, V3(-19f, 0f, 2f) * size, 0.24f + 0.07f * Mathf.Sin(b.Clock * 3f) + 0.05f * b.Bob - 0.06f * b.Fast, Mathf.Clamp(-0.10f * b.Sway, -0.4f, 0.4f)), 0f, size * (1f + 0.035f * beat + 0.16f * dying));
            bmHot = cold;
            float bite = b.Clock - b.Bite, open = bite > 0.3f ? 0.25f + 0.25f * Mathf.Sin(b.Clock * 6f) : bite < 0.06f ? OrbEase(bite, 0f, 0.06f) : 1f - OrbSoft(bite, 0.06f, 0.13f);
            for (int s = -1; s <= 1; s += 2)
            {
                var f = RwAt(body, V3(30f, s * 4.6f, -3f) * size, -0.9f * open + 0.15f, s * 0.35f * open);
                BmHang("fang", s > 0 ? f : f.Mirror(), 0f, size);
            }
            Vector3 at = V3(p.Disp.X, p.Disp.Y, 0f);
            for (int i = 0; i < b.Legs.Length; i++)
            {
                float a = b.Clock - b.Legs[i].LashAt;
                if (age < RavagerGait.OutAt(i) && a >= RwLashLen)
                    continue;
                Vector3 hip = RwHip(p, b, i) - at, tip = b.Legs[i].Tip - at, o = tip - hip;
                o.z = 0f;
                o = o.sqrMagnitude < 1f ? V3(1f, 0f, 0f) : o.normalized;
                // its last joint: near upright when it stands, along the blow when it lashes, folded in when it dies
                float reach = end >= 0f || a > RwLashLen ? 0f : a < 0.08f ? OrbSoft(a, 0.02f, 0.08f) : 1f - OrbSoft(a, 0.2f, RwLashLen), dead = end < 0f ? 0f : OrbSoft(end, 0f, RwFall);
                Vector3 stand = V3(o.x * 0.3f, o.y * 0.3f, -1f).normalized, along = (tip - hip - V3(0f, 0f, 14f)).normalized, curl = V3(o.x * -0.8f, o.y * -0.8f, -0.5f).normalized;
                Vector3 ankle = tip - Vector3.Lerp(Vector3.Lerp(stand, along, reach), curl, dead).normalized * RwTar, bend = V3(o.x * 0.35f, o.y * 0.35f, 1f);
                float s = Mathf.Max(1f, (ankle - hip).magnitude / (RwFem + RwTib - 2f));
                Vector3 knee = BmKnee(hip, ankle, RwFem * s, RwTib * s, bend);
                bmHot = a < 0.14f ? AbWhite.WithAlpha(0.45f * (1f - a / 0.14f)) : cold;
                BmHang("fem", BmBone.Along(hip, knee - hip, bend), 0f, 1f, s);
                BmHang("tib", BmBone.Along(knee, ankle - knee, bend), 0f, 1f, s);
                BmHang("tar", BmBone.Along(ankle, tip - ankle, V3(o.x, o.y, 0.4f)));
            }
        }

        // --- His body --------------------------------------------------------------------------------------------------------------------

        /// HmTick (HemoMoves.cs), last: his hands lead its legs; thrown out of it at the end, he lands on a knee.
        void RwPose(Player p, HmBody body, float[] v)
        {
            if (!RwOn)
                return;
            var b = RwOf(p);
            if (b == null || b.End > 1.05f)
                return;
            float now = b.Clock, end = b.End, t = end < 0f ? b.Age : end, on = end < 0f ? 1f : 1f - OrbSoft(end, 0.85f, 1.05f), calm = end < 0f ? OrbSoft(b.Age, 0.6f, 0.9f) : 0f;
            var c = end < 0f ? RwRise : RwDrop;
            for (int k = 0; k < KtN; k++)
            {
                if (c.T[k] == null)
                    continue;
                float to = c.At(k, t, v[k]);
                bool right = k >= KtHand && k < KtHand + 3, left = k >= KtLeft && k < KtLeft + 3;
                if (right || left)  // thrown out on his side as a leg goes
                {
                    int q = right ? k - KtHand : k - KtLeft;
                    float s = right ? 1f : -1f, a = now - (right ? b.LashR : b.LashL), go = a < 0.05f ? OrbEase(a, 0f, 0.05f) : 1f - OrbSoft(a, 0.1f, 0.3f);
                    to += calm * (q == 2 ? 2.2f * Mathf.Sin(now * 3.1f + s) : q == 1 ? 1.5f * Mathf.Sin(now * 2.3f + s * 2f) : -10f * b.Fast);
                    to = Mathf.Lerp(to, q == 0 ? 25f : q == 1 ? s * 8f : 32f, go * calm);
                }
                if (k == KtTwist)
                    to += calm * 18f * (OrbSoft(now - b.LashR, 0.05f, 0.3f) - OrbSoft(now - b.LashL, 0.05f, 0.3f));
                if (k == KtLean)
                    to += calm * 12f * b.Fast;
                v[k] = Mathf.Lerp(v[k], to, on);
            }
            if (end >= 0f)
                body.Feet = 1f;
        }

        // --- The blood -------------------------------------------------------------------------------------------------------------------

        /// DrawRavagerStains (BloodRavagerLook.cs): the pools, the prints, its shadow, and your own web.
        bool RwFloor()
        {
            if (!RwOn)
                return false;
            foreach (var p in game.Players.Values)
            {
                var b = RwOf(p);
                if (b == null)
                    continue;
                foreach (var f in b.Fx)
                    RwPool(f, b.Clock - f.T0);
                float show = b.On ? OrbSoft(b.Age, 0.5f, 0.9f) : 1f - OrbSoft(b.End, 0f, 0.2f);
                VbPlain();
                if (show <= 0.01f)
                    continue;
                EfBegin(p.Disp);
                EfDown();
                Ellipse(p.Disp, 46f, 40f, new Rgba(0f, 0f, 0f, 0.38f * show));
                for (int i = 0; i < b.Legs.Length; i++)
                    if (b.Gait.Down[i])
                        Ellipse(new V2(b.Legs[i].Tip.x, b.Legs[i].Tip.y), 9f - 0.05f * b.Legs[i].Tip.z, 5f - 0.03f * b.Legs[i].Tip.z, new Rgba(0f, 0f, 0f, 0.4f * show));
                if (p.Id == game.MyId)
                    RwWeb(p, b, show);
                EfUp();
                EfEnd();
            }
            return true;
        }

        void RwPool(RwFx f, float a)
        {
            var c = new V2(f.At.x, f.At.y);
            switch (f.Kind)
            {
                case RwKind.Step: ImSplat(c, 9f * f.R + 3f * OrbEase(a, 0f, 0.1f), 0.75f * (1f - OrbSoft(a, 0.4f, 1.1f)), f.Seed); break;
                case RwKind.Plant: BglFrame(c, 0f, a); VbPool(Vector3.zero, 17f, 0.01f, 1.3f); break;
                case RwKind.Pierce: BglFrame(c, f.Way, a); VbPool(BglV(16f, 0f), 26f, 0.02f, 1.3f); break;
                case RwKind.Ram: BglFrame(c, f.Way, a); VbPool(BglV(20f, 0f), 22f, 0.02f, 1.1f); break;
                case RwKind.Cast: BglFrame(c, 0f, a); VbPool(Vector3.zero, 78f, 0.01f, 1.5f); BglWhirl(c, 92f * OrbEase(a, 0f, 0.2f) * (1f - OrbSoft(a, 0.8f, 1.4f)), a * 2.2f); break;
                case RwKind.Burst: BglFrame(c, 0f, a); VbPool(Vector3.zero, 105f, 0.01f, 1.7f); break;
            }
        }

        /// A web of blood as far as a lash reaches, and a mark on it for each of the three that can go at once.
        void RwWeb(Player p, RwBody b, float show)
        {
            const int spokes = 16;
            float R = Game.RvLashR;
            for (int i = 0; i < spokes; i++)
            {
                V2 d0 = V2.FromAngle(i * MathX.Tau / spokes), d1 = V2.FromAngle((i + 1) * MathX.Tau / spokes), dm = V2.FromAngle((i + 0.5f) * MathX.Tau / spokes);
                if (i % 2 == 0)
                    Line(p.Disp + d0 * 52f, p.Disp + d0 * R, 1f, Game.RvBloodHi.WithAlpha(0.13f * show));
                foreach (float k in RwWebs)
                {
                    V2 m = p.Disp + dm * (R * k * 0.945f);
                    Rgba h = Game.RvBloodHi.WithAlpha((k < 1f ? 0.18f : 0.42f) * show);
                    Line(p.Disp + d0 * (R * k), m, 1.3f, h);
                    Line(m, p.Disp + d1 * (R * k), 1.3f, h);
                }
            }
            int busy = 0;
            foreach (var l in b.Legs)
                if (b.Clock - l.LashAt < Game.RvLashTime)
                    busy++;
            for (int k = 0; k < Game.RvLashMax; k++)
            {
                V2 at = p.Disp + V2.FromAngle(p.Aim + (k - 1) * 0.085f) * (R + 2f);
                Polygon(at, 5f, 4, p.Aim, new Rgba(0.1f, 0f, 0.02f, show));
                Polygon(at, 3.6f, 4, p.Aim, (k < busy ? Game.RvBloodHi : new Rgba(0.25f, 0.03f, 0.07f)).WithAlpha(show));
            }
        }

        /// KatanaMoves.cs, over the bodies: the blood it throws up, then (glow) its light.
        void RwDraw(bool glow)
        {
            if (rwBodies.Count == 0 || !RwOn)
                return;
            foreach (var p in game.Players.Values)
            {
                var b = RwOf(p);
                if (b == null)
                    continue;
                foreach (var f in b.Fx)
                    RwOne(f, b.Clock - f.T0, glow);
                if (!glow && b.End < RwFall)
                    foreach (var l in b.Legs)
                        RwString(l, b.Clock - l.LashAt);
                if (glow && b.On)  // the hourglass on its back
                {
                    Vector3 h = V3(p.Disp.X, p.Disp.Y, 0f) + RwAt(RwTrunk(b), V3(-19f, 0f, 2f), 0.24f).At(V3(-33f, 0f, 30f));
                    EfBegin(VbXY(h), h.z);
                    EfPuff(VbXY(h), h.z, 30f, VbGlowC.WithAlpha((0.14f + 0.2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(b.Clock * 7.5f)), 3f)) * OrbSoft(b.Age, 0.3f, 0.5f)));
                    EfEnd();
                }
            }
            VbPlain();
        }

        /// What strings off a point drawn back out of somebody.
        void RwString(RwLeg l, float a)
        {
            if (a < RwBack || a > 0.34f)
                return;
            float k = 1f - OrbLin(a, RwBack, 0.34f);
            Vector3 q = l.Tip, e = V3(l.At.X, l.At.Y, 18f);
            VbPlain();
            EfAir();
            VbTube(u => Vector3.Lerp(e, q, u) - V3(0f, 0f, 26f * (1f - k) * Mathf.Sin(MathX.Pi * u)), u => 3.4f * k * (0.35f + 0.65f * Mathf.Abs(2f * u - 1f)), 14, 7, VbDeep, VbMid);
            EfEnd();
        }

        void RwOne(RwFx f, float a, bool glow)
        {
            var c = new V2(f.At.x, f.At.y);
            if (f.Kind == RwKind.Stab)
            {
                VbPlain();
                vbT = a;
                if (!glow && a < 0.2f)
                    BglWake(f.Path, Mathf.Min(a, 0.085f + 0.001f * a), 0.03f, 0.05f, 5.5f * (1f - OrbSoft(a, 0.09f, 0.2f)));
                return;
            }
            BglFrame(c, f.Kind == RwKind.Pierce || f.Kind == RwKind.Ram ? f.Way : 0f, a);
            switch (f.Kind)
            {
                case RwKind.Pierce:  // driven through: it comes out behind them
                    BglFlash(BglV(0f, 0f, 18f), 46f, 0f, glow);
                    VbCrown(BglV(10f, 0f), 24f, 30f, 0f, glow);
                    for (int i = 0; i < 3; i++)
                        BglJet(BglV(10f, (i - 1) * 7f, 8f), BglV(46f + 12f * i, (i - 1) * 20f), 20f + 12f * (i % 2), 8f, 0f, 0.34f, glow);
                    if (!glow)
                        SvSpray(V3(c.X, c.Y, 20f), f.Way, 0.5f, 210f, a, 12, f.Seed, 3f);
                    break;
                case RwKind.Ram:
                    BglFlash(BglV(0f, 0f, 18f), 52f, 0f, glow);
                    VbCrown(BglV(6f, 0f), 30f, 26f, 0f, glow);
                    if (!glow)
                        SvSpray(V3(c.X, c.Y, 18f), f.Way, 0.9f, 230f, a, 12, f.Seed, 3f);
                    break;
                case RwKind.Step:
                    if (a < 0.3f)
                        BglJet(Vector3.zero, BglV(-7f * Mathf.Cos(f.Way), -7f * Mathf.Sin(f.Way)), 15f * f.R, 6f, 0f, 0.28f, glow);
                    if (!glow)
                        SvSpray(V3(c.X, c.Y, 2f), f.Way + MathX.Pi, 1f, 90f * f.R, a, 3, f.Seed, 2f);
                    break;
                case RwKind.Plant:
                    VbCrown(Vector3.zero, 20f, 28f, 0f, glow);
                    BglFlash(BglV(0f, 0f, 6f), 30f, 0f, glow);
                    if (!glow)
                        SvSpray(V3(c.X, c.Y, 3f), 0f, 3.1f, 110f, a, 7, f.Seed, 2.4f);
                    break;
                case RwKind.Cast:
                    VbDraw(BglV(0f, 0f, 10f), 110f, Mathf.Clamp01(a / 0.12f), glow);
                    VbCrown(Vector3.zero, 62f, 74f, 0.1f, glow);
                    VbCrown(Vector3.zero, 36f, 104f, 0.15f, glow);
                    BglFlash(BglV(0f, 0f, 20f), 90f, 0.1f, glow);
                    for (int i = 0; i < 8; i++)
                        BglJet(BglRound(i * MathX.Tau / 8f + 0.3f, 40f), BglRound(i * MathX.Tau / 8f + 0.3f, 46f), 50f + 36f * VbRand(i), 9f, 0.1f + 0.02f * (i % 4), 0.5f, glow);
                    break;
                case RwKind.Burst:
                    BglFlash(BglV(0f, 0f, 26f), 110f, 0f, glow);
                    VbCrown(Vector3.zero, 82f, 78f, 0f, glow);
                    VbCrown(Vector3.zero, 46f, 112f, 0.03f, glow);
                    for (int i = 0; i < 10; i++)
                        BglJet(BglRound(i * MathX.Tau / 10f, 30f), BglRound(i * MathX.Tau / 10f, 74f), 52f + 44f * VbRand(i + 3), 10f, 0.01f * (i % 3), 0.55f, glow);
                    if (!glow)
                        SvSpray(V3(c.X, c.Y, 34f), 0f, 3.14f, 260f, a, 34, f.Seed, 3.8f);
                    break;
            }
        }
    }
}
