using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Fireball, Waterball and Earthball's primary (Core/BallCharge.cs; Docs/FireballThrow.md, "Orbit"):
    ///   at rest    three small balls of the element circle you
    ///   a tap      the next one whips round you and away, your body swinging left, then right; it rekindles in its place
    ///   a hold     all three spiral into the ball growing at your hand
    ///   full       it flies with twining strands behind it and the three circling it
    /// The 3D view draws them here, after the arena's contents (DrawBalls); Top-down keeps the flat balls (BallChargeLook.cs) and
    /// circles them round you. The Alt: BallLobLook.cs. The fire: Views/Models/EffectFlames.cs.
    public partial class ArenaApp
    {
        const float BoOrbit = 32f, BoWhip = 0.12f;  // px out the balls circle; s a tapped one takes from there to its own path

        /// What this screen remembers of a player's three balls.
        sealed class BallRig
        {
            public readonly float[] Lit = { -9f, -9f, -9f };  // when each was last thrown
            public int Next;
            public bool Left;
            public float CastT = -9f, Big, Hold;  // the last throw: when, how big a one (0 a tap); how far wound up now
            public V2 CastDir = new V2(1f, 0f);
        }
        /// A ball in flight that left one of the three places.
        sealed class BallTrip { public V2 From; public float Born, FromZ; public bool Big; public int Frame; }

        readonly Dictionary<int, BallRig> ballRigs = new Dictionary<int, BallRig>();
        readonly Dictionary<int, BallTrip> ballTrips = new Dictionary<int, BallTrip>();
        readonly List<int> ballGone = new List<int>();
        Game ballGame;
        float ballLast;

        // --- the elements ---

        static Rgba BoCore(byte k) => k == Defs.FireballShot ? new Rgba(1f, 0.97f, 0.82f) : k == Defs.WaterballShot ? new Rgba(0.93f, 0.99f, 1f) : new Rgba(1f, 0.85f, 0.5f);
        static Rgba BoHot(byte k) => k == Defs.FireballShot ? new Rgba(1f, 0.8f, 0.32f) : k == Defs.WaterballShot ? new Rgba(0.5f, 0.86f, 1f) : new Rgba(1f, 0.62f, 0.24f);
        static Rgba BoMid(byte k) => k == Defs.FireballShot ? new Rgba(1f, 0.5f, 0.12f) : k == Defs.WaterballShot ? new Rgba(0.2f, 0.6f, 0.98f) : new Rgba(0.72f, 0.5f, 0.3f);
        static Rgba BoEdge(byte k) => k == Defs.FireballShot ? new Rgba(0.95f, 0.2f, 0.06f) : k == Defs.WaterballShot ? new Rgba(0.1f, 0.33f, 0.85f) : new Rgba(0.42f, 0.29f, 0.17f);
        static float BoH(int i) => Hash01(i * 7 + 3);
        static float BoOut(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }
        static Vector3 Bo3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
        static V2 BoXY(Vector3 v) => new V2(v.x, v.y);
        /// `c` along your aim, `s` across it, `z` up, from `o`.
        static Vector3 BoOff(Vector3 o, V2 dir, float c, float s, float z) => new Vector3(o.x + dir.X * c - dir.Y * s, o.y + dir.Y * c + dir.X * s, Mathf.Max(0.5f, o.z + z));

        /// A ribbon of the element along a path (0 its head, 1 its tail): fire flickers, the others taper to nothing. `core`: the hot strand down the middle.
        void BoRibbon(byte kind, Func<float, Vector3> at, int n, float w, bool core, float a, float t)
        {
            if (kind == Defs.FireballShot)
            {
                EfTrail(at, n, w, core ? 1f : 0.72f, a, t);
                return;
            }
            Rgba head = core ? BoCore(kind) : BoHot(kind), tail = core ? BoHot(kind) : BoEdge(kind);
            Vector3 p = at(0f);
            for (int i = 1; i <= n; i++)
            {
                float u0 = (i - 1f) / n, u1 = i / (float)n;
                Vector3 q = at(u1);
                EfStick(p, q, w * (1f - u0) + 0.4f, w * (1f - u1) + 0.4f, head.Mix(tail, u0).WithAlpha(a * (1f - u0 * u0)), head.Mix(tail, u1).WithAlpha(a * (1f - u1 * u1)));
                p = q;
            }
        }

        static readonly int[] BoIco = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        const float BoG = 0.5257f, BoP = 0.8507f;
        static readonly Vector3[] BoIcoV = { new Vector3(-BoG, BoP, 0), new Vector3(BoG, BoP, 0), new Vector3(-BoG, -BoP, 0), new Vector3(BoG, -BoP, 0), new Vector3(0, -BoG, BoP), new Vector3(0, BoG, BoP), new Vector3(0, -BoG, -BoP), new Vector3(0, BoG, -BoP), new Vector3(BoP, 0, -BoG), new Vector3(BoP, 0, BoG), new Vector3(-BoP, 0, -BoG), new Vector3(-BoP, 0, BoG) };
        readonly Vector3[] boRock = new Vector3[12];

        /// A tumbling rock: twenty uneven faces, some of its edges molten (`hot` 0-1).
        void BoRock(Vector3 c, float r, V2 dir, float spin, float hot, int seed)
        {
            float cs = Mathf.Cos(spin), sn = Mathf.Sin(spin);
            for (int i = 0; i < 12; i++)  // turned about the way across, as something rolling along `dir`
            {
                Vector3 q = BoIcoV[i] * (r * (0.86f + 0.3f * BoH(seed * 13 + i)));
                float f = q.x * cs + q.z * sn;
                boRock[i] = c + new Vector3(dir.X * f - dir.Y * q.y, dir.Y * f + dir.X * q.y, -q.x * sn + q.z * cs);
            }
            EfSolidAt(BoXY(c));
            for (int i = 0; i < 60; i += 3)
                EfFacet(boRock[BoIco[i]], boRock[BoIco[i + 1]], boRock[BoIco[i + 2]], c, new Rgba(0.6f, 0.43f, 0.27f).Mix(new Rgba(0.42f, 0.29f, 0.17f), BoH(seed + i)), 0.35f);
            EfSolidDone();
            if (hot <= 0.02f)
                return;
            for (int i = 0; i < 60; i += 6)
            {
                Vector3 a = boRock[BoIco[i]], b = boRock[BoIco[i + 1]];
                if (Vector3.Dot((a + b) * 0.5f - c, -pvFwd) >= r * 0.15f)
                    EfStick(a, b, r * 0.13f, r * 0.13f, new Rgba(1f, 0.55f, 0.16f, hot), new Rgba(1f, 0.82f, 0.4f, hot));
            }
        }

        /// The element's ball at `p`, going `dir`.
        void BoBall(byte kind, Vector3 p, float r, V2 dir, float t, float charge, int seed)
        {
            if (r < 0.5f)
                return;
            Circle(BoXY(p), r * 0.9f, new Rgba(0f, 0f, 0f, 0.3f), 14);
            if (kind == Defs.FireballShot)
            {
                EfFireball(p, r, new Vector3(-dir.X, -dir.Y, 0.45f) * (r * 1.9f), charge, t, seed);
                return;
            }
            if (kind == Defs.EarthballShot)
            {
                EfPuff(BoXY(p), p.z, r * 1.7f, BoHot(kind).WithAlpha(0.22f * charge));
                BoRock(p, r, dir, t * 9f + seed, 0.25f + 0.75f * charge, seed);
                return;
            }
            Rgba core = BoCore(kind);
            float w = 1f + 0.07f * Mathf.Sin(t * 19f + seed);
            EfPuff(BoXY(p), p.z, r * 1.7f, BoMid(kind).WithAlpha(0.3f));
            BoDot(p, r * w, BoMid(kind));
            BoDot(p + pvUp * (r * 0.2f), r * 0.66f * w, BoHot(kind).WithAlpha(0.75f));
            for (int i = 0; i < 3; i++)
            {
                float a = t * 7f + i * 2.09f + seed;
                EfStick(p + BoSpin(a) * (r * 0.78f), p + BoSpin(a + 0.8f) * (r * 0.7f), r * 0.16f, 0.5f, core.WithAlpha(0.8f), core.WithAlpha(0.1f));
            }
            BoDot(p + pvUp * (r * 0.45f) - pvRight * (r * 0.4f), r * 0.2f, core);
        }

        void BoDot(Vector3 p, float r, Rgba c) => EfBall(BoXY(p), p.z, r, c, r < 5f ? 8 : 14);

        /// That way round on the screen.
        Vector3 BoSpin(float a) => pvRight * Mathf.Cos(a) + pvUp * Mathf.Sin(a);

        /// Bits shed behind something flying: embers, drops or grit.
        void BoShed(byte kind, Vector3 p, V2 dir, float r, float len, float t, int n, int seed)
        {
            if (FxCalm)
                return;
            for (int i = 0; i < n; i++)
            {
                float u = MathX.Fmod(BoH(seed + i * 5) + t * (1.6f + BoH(i)), 1f);
                Vector3 at = BoOff(p, dir, -(r * 0.6f + len * u), (BoH(seed + i * 3) - 0.5f) * 2f * r * (0.6f + 1.2f * u),
                    (BoH(i + seed) - 0.4f) * r * 1.4f + (kind == Defs.FireballShot ? 16f * u : -14f * u * u));
                BoDot(at, (kind == Defs.EarthballShot ? 2.4f : 1.7f) * (1f - u * 0.7f), (kind == Defs.EarthballShot ? BoMid(kind) : BoHot(kind).Mix(BoMid(kind), u)).WithAlpha(1f - u * 0.6f));
            }
        }

        /// A hoop standing across the way `dir` points.
        void BoHoop(Vector3 c, V2 dir, float r, float w, Rgba col)
        {
            Vector3 p = BoOff(c, dir, 0f, r, 0f);
            for (int i = 1; i <= 20; i++)
            {
                float a = MathX.Tau * i / 20f;
                Vector3 q = BoOff(c, dir, 0f, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                EfStick(p, q, w, w, col, col);
                p = q;
            }
        }

        /// The burst of light a throw leaves at the hand `a` s in, and the sweep of the arm (`left`: which one).
        void BoCast(byte kind, V2 home, V2 dir, float a, bool left, float big)
        {
            if (a < 0f || a > 0.28f)
                return;
            float k = a / 0.28f, e = BoOut(k), side = left ? -1f : 1f, a1 = dir.Angle + side * (1.7f - 2.3f * e), a0 = a1 + side * 1.5f * (1f - k * 0.5f);
            Vector3 m = BoHand(home, dir, 4f);
            Rgba core = BoCore(kind), hot = BoHot(kind);
            EfSweep(home, 17f, 27f + 12f * big, Mathf.Min(a0, a1), Mathf.Max(a0, a1), 15f, 20f, BoMid(kind).WithAlpha(0.65f * (1f - k)), core.WithAlpha(0.95f * (1f - k)), 3f);
            BoHoop(BoOff(m, dir, 14f * e, 0f, 0f), dir, (7f + 15f * e) * (1f + big), 3.2f * (1f - k) + 0.6f, hot.WithAlpha(1f - k));
            EfPuff(BoXY(m), m.z, (15f + 10f * big) * (1f - k * 0.5f), core.WithAlpha(0.8f * (1f - k)));
            for (int i = -3; i <= 3; i++)
            {
                V2 d = dir.Rotated(i * 0.22f);
                float l = (20f + 14f * BoH(i + 9)) * (1f + big);
                EfStick(BoOff(m, d, l * e * 0.5f, 0f, 0f), BoOff(m, d, l * (0.5f + e), 0f, 1f), 3f * (1f - k), 0.4f, hot.WithAlpha(1f - k), BoEdge(kind).WithAlpha(0f));
            }
        }

        static Vector3 BoHand(V2 home, V2 dir, float r) => Bo3(home + dir * (18f + r), 20f);
        static float BoSlotAngle(int i, float t) => t * 3.4f + i * MathX.Tau / 3f;
        static float BoSlotZ(int i, float t) => 22f + 4f * Mathf.Sin(t * 4f + i * 2f);
        static Vector3 BoSlot(V2 home, int i, float t) => Bo3(home + V2.FromAngle(BoSlotAngle(i, t)) * BoOrbit, BoSlotZ(i, t));
        /// A ball shot as drawn: a full one a little under its hit size, which its flames fill out.
        static float BoShotR(float r) => r <= 9f ? r : 9f + (r - 9f) * 0.72f;

        // --- what each screen keeps ---

        BallRig BallRigOf(int id)
        {
            if (!ballRigs.TryGetValue(id, out var r))
                ballRigs[id] = r = new BallRig();
            return r;
        }

        /// Notice the balls thrown since the last frame, and forget those gone.
        void BallsSeen(float t)
        {
            if (ballGame != game || t < ballLast)
            {
                ballGame = game;
                ballRigs.Clear();
                ballTrips.Clear();
            }
            ballLast = t;
            foreach (var b in game.Bullets.Values)
            {
                if (!Game.IsBallShot(b.Kind) || b.Owner == 0)
                    continue;
                if (ballTrips.TryGetValue(b.Id, out var trip))
                {
                    trip.Frame = DrawnFrame;
                    continue;
                }
                float age = b.Life0 - b.Life;
                ballTrips[b.Id] = trip = new BallTrip { Born = t - age, Big = b.Charge > 0.2f, Frame = DrawnFrame };
                if (age > 0.25f || !game.Players.TryGetValue(b.Owner, out var p))
                {
                    trip.Born = -9f;  // (seen late: it just flies)
                    continue;
                }
                var rig = BallRigOf(p.Id);
                if (t - rig.CastT > 0.05f)
                    rig.Left = !rig.Left;
                rig.CastT = t; rig.CastDir = b.Vel.Normalized(); rig.Big = b.Charge;
                if (trip.Big)
                    for (int i = 0; i < 3; i++)
                        rig.Lit[i] = t + 0.15f;
                else
                {
                    int i = rig.Next;
                    rig.Next = (i + 1) % 3;
                    rig.Lit[i] = t;
                    trip.From = V2.FromAngle(BoSlotAngle(i, t)) * BoOrbit;
                    trip.FromZ = BoSlotZ(i, t);
                }
            }
            ballGone.Clear();
            foreach (var kv in ballTrips)
                if (kv.Value.Frame != DrawnFrame)
                    ballGone.Add(kv.Key);
            foreach (int id in ballGone)
                ballTrips.Remove(id);
        }

        /// How far the body turns off its aim with a ball weapon's throws: wound up to one side, through to the other (WorldRenderer.cs turns it).
        float BallTurn(Player p)
        {
            if (!Game.IsBall(p.Weapon.Id) || p.Downed || !ballRigs.TryGetValue(p.Id, out var rig) || ballGame != game || CmHas(p) && WpReady)
                return 0f;  // (in the 3D view its whole body throws: Views/Models/SpellMoves.cs)
            float a = ballLast - rig.CastT, side = rig.Left ? 1f : -1f, big = rig.Big > 0.2f ? 1f : 0f;
            if (rig.Hold > 0f)
                return 0.5f * rig.Hold;
            if (a < 0f || a > 0.4f)
                return 0f;
            return big > 0f ? Mathf.Lerp(-0.7f, 0f, a / 0.4f) : a < 0.25f ? side * -0.75f * Mathf.Sin(a / 0.25f * MathX.Pi) : 0f;
        }

        // --- drawing ---

        /// Everything of the ball weapons in the air (DrawArenaOver): the three round each player, what they're charging or aiming, the shots, the lobs, the bursts.
        void DrawBalls(float t)
        {
            BallsSeen(t);
            foreach (var p in game.Players.Values)
                if (Game.IsBall(p.Weapon.Id) && !p.Downed && !PvHidesMe(p) && !Game.BoltOn(p))  // (Living Bolt: put away)
                {
                    var rig = BallRigOf(p.Id);
                    bool aiming = p.Id == game.MyId && game.BallLobAimT >= 0f;
                    float c = game.BowCharge(p, p.DrawT);
                    rig.Hold = aiming ? Mathf.Clamp01(game.BallLobAimT / 0.1f) : p.DrawT >= Game.BowMinDraw ? Mathf.Clamp01((p.DrawT - Game.BowMinDraw) / 0.15f) : 0f;
                    if (Ef3D)
                    {
                        BoCast(Game.BallShotOf(p.Weapon.Id), p.Disp, rig.CastDir, t - rig.CastT, rig.Left, rig.Big > 0.2f ? rig.Big : 0f);
                        DrawBallOrbit(p, rig, c, t);
                    }
                    else
                        DrawBallOrbitFlat(p, rig, t);
                    if (aiming)
                        DrawLobAim(p, t);
                }
            if (Ef3D)
                foreach (var b in game.Bullets.Values)
                    if (Game.IsBallShot(b.Kind) && ballTrips.TryGetValue(b.Id, out var trip))
                        DrawBallFlight(b, trip, t);
            DrawBallLobs(t);
            PvFloor();
        }

        /// The three balls round a player, and the ball they wind into while you hold.
        void DrawBallOrbit(Player p, BallRig rig, float c, float t)
        {
            byte kind = Game.BallShotOf(p.Weapon.Id);
            V2 home = p.Disp, aim = V2.FromAngle(p.Aim);
            Rgba hot = BoHot(kind);
            float fade = p.VanishT > 0f ? 0.25f : 1f;
            bool holding = p.DrawT >= Game.BowMinDraw;
            float wound = holding ? BoOut((p.DrawT - Game.BowMinDraw) / Mathf.Max(0.01f, game.BowFull(p)) * 1.8f) : 0f;
            float r = BoShotR(Defs.BulletRadius(kind) * p.Stats.ShotSizeMult * Game.BallScale(c));
            Arc(home, BoOrbit, 1.5f, hot.WithAlpha(0.28f * fade), 40);
            if (fade < 1f)
                return;  // (Vanish: they'd give you away)
            for (int i = 0; i < 3; i++)
            {
                float grow = BoOut((t - rig.Lit[i]) / 0.3f);
                if (grow <= 0.02f)
                    continue;
                Vector3 at = BoSlot(home, i, t);
                if (wound > 0f)
                {
                    float a = t * (3.4f + 9f * c) + i * 2.09f, w = r + 8f;
                    Vector3 hand = BoHand(home, aim, 14f);
                    at = Vector3.Lerp(at, BoOff(hand, aim, 0f, Mathf.Cos(a) * w, Mathf.Sin(a) * w * 0.8f), wound);
                    if (wound > 0.8f)
                        BoRibbon(kind, u => BoOff(hand, aim, 0f, Mathf.Cos(a - u * 1.3f) * w, Mathf.Sin(a - u * 1.3f) * w * 0.8f), 7, 9f, false, 0.85f, t);
                }
                else
                {
                    int k = i;
                    BoRibbon(kind, u => BoSlot(home, k, t - u * 0.22f), 8, 8f * grow, false, 0.7f, t);
                }
                BoBall(kind, at, 7.5f * grow, V2.FromAngle(BoSlotAngle(i, t) + MathX.Pi * 0.5f), t, c * wound, i * 3);
            }
            if (!holding)
                return;
            Vector3 h = BoHand(home, aim, r);
            h.z = 20f + r * 0.3f;
            if (!FxCalm)
                for (int i = 0; i < 14; i++)  // what streams into it
                {
                    float u = MathX.Fmod(BoH(i) + t * 1.9f, 1f), a = BoH(i + 40) * MathX.Tau + u * 2.2f, w = (1f - u) * (34f + r);
                    EfStick(h + BoSpin(a) * (w + r * 0.6f), h + BoSpin(a - 0.35f) * (w * 1.18f + r * 0.7f), 2.8f * u + 0.6f, 0.4f, hot.WithAlpha(u), BoMid(kind).WithAlpha(0f));
                }
            BoBall(kind, h, r, aim, t, c, 1);
            IndRing(home, p.Def.BodyR + 11f, 3f, new Rgba(0.81f, 0.88f, 1f, 0.15f), 3f, c >= 1f ? new Rgba(1f, 0.8f, 0.35f) : BoMid(kind), c, 32);
            float full = (p.DrawT - game.BowFull(p)) / 0.2f;
            if (full >= 0f && full < 1f)  // the flash at full
            {
                EfPuff(BoXY(h), h.z, r * 2f, new Rgba(1f, 1f, 1f, 0.8f * (1f - full)));
                BoHoop(h, aim, r + 30f * full, 3f, Rgba.White.WithAlpha(1f - full));
            }
        }

        /// A ball shot: whipped off its circle and away, a big one with its strands and the three round it.
        void DrawBallFlight(Bullet b, BallTrip trip, float t)
        {
            byte kind = b.Kind;
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized();
            float age = trip.Born < 0f ? 9f : t - trip.Born, r = BoShotR(b.Radius), z = PvShotLift + r * 0.25f, speed = b.Vel.Length;
            int seed = b.Id % 97;
            if (!trip.Big)
            {
                V2 home = game.Players.TryGetValue(b.Owner, out var p) ? p.Disp : b.Pos;
                float a0 = trip.From.Angle, turn = MathX.Fmod(dir.Angle - a0 + 2f * MathX.Tau, MathX.Tau);
                Func<float, Vector3> way = q =>
                {
                    Vector3 on = Bo3(b.Pos - dir * (speed * (age - Mathf.Max(0f, q))), z);
                    if (q >= BoWhip || trip.Born < 0f)
                        return on;
                    float u = Mathf.Clamp01(q / BoWhip);
                    return Vector3.Lerp(Bo3(home + V2.FromAngle(a0 + turn * u) * Mathf.Lerp(BoOrbit, 27f, u), Mathf.Lerp(trip.FromZ, z, u)), on, u * u);
                };
                BoRibbon(kind, u => way(age - u * 0.13f), 16, r * 1.3f, false, 0.9f, t);
                BoRibbon(kind, u => way(age - u * 0.08f), 10, r * 0.6f, true, 1f, t);
                BoBall(kind, way(age), r, dir, t, 0f, seed);
                if (age > BoWhip)
                    BoShed(kind, Bo3(b.Pos, z), dir, r, Mathf.Min(60f, speed * age), t, 6, seed);
                return;
            }
            float c = b.Charge, len = Mathf.Min(speed * age, r * 8f);
            Vector3 at = Bo3(b.Pos, z);
            if (len > 3f)
            {
                BoRibbon(kind, u => BoOff(at, dir, -len * 0.8f * u, 0f, Mathf.Sin(t * 16f - u * 7f) * r * 0.15f), 10, r * 1.7f, false, 0.75f, t);
                BoRibbon(kind, u => BoOff(at, dir, -len * 0.5f * u, 0f, 0f), 6, r * 0.9f, true, 0.8f, t);
                int strands = c > 0.5f ? 3 : 2;
                for (int k = 0; k < strands; k++)
                {
                    float a0 = t * 18f + k * MathX.Tau / strands;
                    BoRibbon(kind, u => BoOff(at, dir, -len * u, Mathf.Cos(a0 - u * 9f) * r * (0.95f + 0.5f * u), Mathf.Sin(a0 - u * 9f) * r * (0.95f + 0.5f * u)), 22, r * 0.34f, true, 0.95f, t);
                }
            }
            BoBall(kind, at, r, dir, t, c, seed);
            BoShed(kind, at, dir, r, len, t, (int)(6 + 16 * c), seed);
            for (int i = 0; i < 3; i++)  // the three still circling it
            {
                float a0 = t * 12f + i * 2.09f, w = r + 14f * c;
                Func<float, Vector3> o = u => BoOff(at, dir, -34f * u, Mathf.Cos(a0 - u * 2.4f) * w, Mathf.Sin(a0 - u * 2.4f) * w * 0.63f);
                BoRibbon(kind, o, 10, 8f, false, 1f, t);
                BoBall(kind, o(0f), 4f + 3f * c, dir, t, 0.6f, i);
            }
        }

        /// Top-down: the three as flat balls round you (what you charge is DrawBallCharge's).
        void DrawBallOrbitFlat(Player p, BallRig rig, float t)
        {
            if (p.VanishT > 0f || p.DrawT >= Game.BowMinDraw)
                return;
            byte kind = Game.BallShotOf(p.Weapon.Id);
            Arc(p.Disp, BoOrbit, 1.5f, BoHot(kind).WithAlpha(0.28f), 40);
            for (int i = 0; i < 3; i++)
                BoFlat(kind, p.Disp + V2.FromAngle(BoSlotAngle(i, t)) * BoOrbit, 6.5f * BoOut((t - rig.Lit[i]) / 0.3f), 0f, t, V2.FromAngle(BoSlotAngle(i, t) + MathX.Pi * 0.5f), i);
        }

        /// A flat ball of the element (Top-down).
        void BoFlat(byte kind, V2 at, float r, float charge, float t, V2 dir, int seed)
        {
            if (r < 1f)
                return;
            if (kind == Defs.FireballShot)
                DrawFireBall(at, r, charge, t, dir, true, seed);
            else if (kind == Defs.WaterballShot)
                DrawWaterBall(at, r, charge, t, dir, true, seed);
            else
                DrawEarthBall(at, r, charge, t, t * 5f + seed, true, seed);
        }
    }
}
