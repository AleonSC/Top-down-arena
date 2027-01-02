using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the Storm Hammer does in the 3D view (Docs/StormHammerRework.md; its rules: Core/StormHammer.cs), all from effects, both passes (ShDraw, from KtTrails;
    /// `glow`: the additive one).
    ///   - FxKind.HammerFly: the hammer itself in the air, the storm it drags, the light between two bounces, and for Skyfall the clouds, the mark on the floor and the
    ///     bolt that hauls it home. It leaves from where the hand has it and comes back to where the hand is (StormMoves.cs).
    ///   - FxKind.HammerHit: a crack of light on an enemy, a bolt out of the sky (Hurl, after the Slam), and threads of it that stay on them.
    ///   - FxKind.HammerThrow: the Slam's three charging bolts. FxKind.HammerSlam: a landing (the crater: ShCraters, under everyone).
    public partial class ArenaApp
    {
        static readonly Rgba ShDeep = new Rgba(0.22f, 0.42f, 0.95f), ShDust = new Rgba(0.46f, 0.52f, 0.64f), ShStone = new Rgba(0.3f, 0.34f, 0.42f), ShCore = new Rgba(0.95f, 0.98f, 1f);
        const float ShFlies = 1.9f, ShFalls = 2.6f, ShOver = 26f;  // the hammer's size in the air, and coming down; px off the floor as it strikes

        /// What the screen remembers of a flight (or of the Slam's wind-up): where the hammer left the hand, which way and how it goes.
        sealed class ShSeen
        {
            public Vector3 From;
            public float Aim, Up = 50f;    // its owner's aim; how far up the hammer pointed (degrees)
            public bool Flat;              // it spins flat (Ricochet), not end over end
            public readonly Vector3[] Bolts = new Vector3[StormHammerMotion.SlamBolts];
            public int Struck;             // how many of them have
        }
        readonly Dictionary<Effect, ShSeen> shSeen = new Dictionary<Effect, ShSeen>();
        readonly List<Effect> shGone = new List<Effect>();
        const int ShFull = 7;  // blows at once drawn in full; a crowd's others have fewer pieces each (settled when one lands, so none changes as it fades)
        readonly Dictionary<Effect, bool> shHits = new Dictionary<Effect, bool>();

        bool ShLean(Effect fx)
        {
            if (shHits.TryGetValue(fx, out bool lean))
                return lean;
            int n = 0;
            foreach (var o in shHits)
                if (!o.Value && o.Key.T < 0.35f)
                    n++;
            return shHits[fx] = n >= ShFull;
        }

        ShSeen ShSee(Effect fx, Player p)
        {
            if (shSeen.TryGetValue(fx, out var s))
                return s;
            shSeen[fx] = s = new ShSeen { From = EfV(fx.Pos, ShOver) };
            if (p == null)
                return s;
            s.Aim = p.Aim;
            s.From = ShHand(p);
            if (KmOn(p) && !ExkOn(p))
                s.Up = KmOf(p).Held[KtBlade + 1];
            ShPlaying(p, out var m);
            s.Flat = m != null && m.Id == HammerMove.Ricochet;
            return s;
        }

        static float ShSoft(float t, float a, float b)
        {
            float u = Mathf.Clamp01((t - a) / (b - a));
            return u * u * (3f - 2f * u);
        }

        /// KtTrails: all of it.
        void ShDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.HammerFly))
                if (fx.Kind == FxKind.HammerFly && fx.T < fx.Dur)
                    ShFlight(fx, glow);
            if (fxOn)
            {
                foreach (var fx in FxOf(FxKind.HammerThrow))
                    if (fx.Kind == FxKind.HammerThrow && ShMoveOf(fx) == (int)HammerMove.Slam && fx.T < 1.2f)
                        ShCharge(fx, glow);
                foreach (var fx in FxOf(FxKind.HammerSlam))
                    if (fx.Kind == FxKind.HammerSlam && fx.T < 1.1f)
                        ShLanding(fx, glow);
                foreach (var fx in FxOf(FxKind.HammerHit))
                    if (fx.Kind == FxKind.HammerHit && fx.T < fx.Dur)
                        ShStruck(fx, glow);
            }
            if (glow || shSeen.Count + shHits.Count == 0)
                return;
            shGone.Clear();
            foreach (var fx in shSeen.Keys)
                if (fx.T >= fx.Dur)
                    shGone.Add(fx);
            foreach (var fx in shHits.Keys)
                if (fx.T >= fx.Dur)
                    shGone.Add(fx);
            foreach (var fx in shGone)
            {
                shSeen.Remove(fx);
                shHits.Remove(fx);
            }
        }

        // --- The hammer in the air -------------------------------------------------------------------------------------------------

        struct ShAir { public Effect Fx; public ShSeen Seen; public Player P; public HammerLeg Leg; public Vector3 Home; public float HomeUp; }

        /// Where its middle is, `u` of the way.
        Vector3 ShAt(ShAir f, float u)
        {
            Vector3 a = EfV(f.Fx.Pos, ShOver), b = EfV(f.Fx.Pos2, ShOver);
            switch (f.Leg)
            {
                case HammerLeg.Out: return Vector3.Lerp(f.Seen.From, b, u);
                case HammerLeg.Hop:
                {
                    var q = Vector3.Lerp(a, b, u);
                    if ((b - a).magnitude < 24f)  // (the same enemy again: up, and back down on it)
                        q.z += 46f * Mathf.Sin(MathX.Pi * u);
                    return q;
                }
                case HammerLeg.Loop:
                {
                    V2 o = f.P != null ? f.P.Disp : f.Fx.Pos, way = f.Fx.Pos2 - f.Fx.Pos;
                    float far = way.Length / StormHammerMotion.LoopFar;
                    V2 dir = way.Normalized(), side = new V2(-dir.Y, dir.X), q = StormHammerMotion.Loop(u) * far;
                    return Vector3.Lerp(Vector3.Lerp(f.Seen.From, EfV(o + dir * q.X + side * q.Y, 28f), ShSoft(u, 0f, 0.16f)), f.Home, ShSoft(u, 0.86f, 1f));
                }
                case HammerLeg.Back:
                {
                    float w = Mathf.Lerp(u * u, u, 0.45f);
                    return Vector3.Lerp(a, f.Home, w) + new Vector3(0f, 0f, (f.Seen.Flat ? 66f : 47f) * Mathf.Sin(MathX.Pi * w));
                }
                case HammerLeg.Pull:
                {
                    float w = ShSoft(u, 0f, 1f);
                    return Vector3.Lerp(EfV(f.Fx.Pos, 54f), f.Home, w) + new Vector3(0f, 0f, 34f * Mathf.Sin(MathX.Pi * w));
                }
                default:  // (Fall)
                {
                    float s = StormHammerMotion.FallLeave + u * (StormHammerMotion.FallPull - StormHammerMotion.FallLeave), up = (s - StormHammerMotion.FallLeave) / StormHammerMotion.FallUp,
                        down = Mathf.Clamp01((s - StormHammerMotion.FallLand + StormHammerMotion.FallDrop) / StormHammerMotion.FallDrop);
                    if (up < 1f)
                    {
                        V2 dir = (f.Fx.Pos2 - f.Fx.Pos).Normalized();
                        return f.Seen.From + new Vector3(dir.X * 20f * up, dir.Y * 20f * up, 520f * up);
                    }
                    return EfV(f.Fx.Pos2, 54f + 480f * (1f - down));
                }
            }
        }

        /// How it lies there: its haft along `x`, the face that strikes along `y`.
        void ShLies(ShAir f, float u, out Vector3 x, out Vector3 y)
        {
            bool falls = f.Leg == HammerLeg.Fall && u * (StormHammerMotion.FallPull - StormHammerMotion.FallLeave) > StormHammerMotion.FallUp;
            if (falls)  // (head down)
            {
                x = new Vector3(0.1f, 0.04f, -1f).normalized; y = new Vector3(0f, 1f, 0f);
                return;
            }
            float from, to, turns;
            bool flat = f.Leg == HammerLeg.Loop || f.Leg == HammerLeg.Hop || f.Seen.Flat && f.Leg == HammerLeg.Out;
            switch (f.Leg)
            {
                case HammerLeg.Out: from = f.Seen.Flat ? -24f : f.Seen.Up; to = f.Seen.Flat ? 0f : 20f; turns = f.Seen.Flat ? 1f : 2f; break;
                case HammerLeg.Loop: from = 30f; to = 0f; turns = 4f; break;
                case HammerLeg.Hop: from = to = 0f; turns = 1f; break;
                case HammerLeg.Back: from = 20f; to = f.HomeUp; turns = f.Seen.Flat ? -1f : -2f; break;
                case HammerLeg.Pull: from = 90f; to = f.HomeUp; turns = 2f; break;
                default: from = f.Seen.Up; to = 0f; turns = 2f; break;
            }
            float g = (Mathf.Lerp(from, to, u) - 360f * turns * u) * Mathf.Deg2Rad;
            if (flat)
            {
                g += f.Seen.Aim;
                float c0 = Mathf.Cos(g), s0 = Mathf.Sin(g);
                x = new Vector3(c0, s0, 0.06f).normalized; y = new Vector3(-s0, c0, 0f);
                return;
            }
            Vector3 go = ShAt(f, Mathf.Min(1f, u + 0.02f)) - ShAt(f, Mathf.Max(0f, u - 0.02f)), aim = new Vector3(Mathf.Cos(f.Seen.Aim), Mathf.Sin(f.Seen.Aim), 0f);
            go.z = 0f;
            go = go.magnitude < 0.5f ? aim : go.normalized;
            if (Vector3.Dot(go, aim) < 0f)
                go = -go;
            Vector3 side = new Vector3(-go.y, go.x, 0f);
            x = (go * Mathf.Cos(g) + new Vector3(0f, 0f, Mathf.Sin(g)) + side * 0.12f).normalized; y = Vector3.Cross(x, side).normalized;
        }

        void ShFlight(Effect fx, bool glow)
        {
            float time = Mathf.Max(0.02f, fx.Dur - Game.HammerFlyTail), u = fx.T / time;
            game.Players.TryGetValue(ShOwnerOf(fx), out var p);
            var f = new ShAir { Fx = fx, P = p, Seen = ShSee(fx, p), Leg = (HammerLeg)ShMoveOf(fx), Home = p != null ? ShHand(p) : EfV(fx.Pos2, 34f), HomeUp = 40f };
            if (p != null && KmOn(p) && !ExkOn(p))
                f.HomeUp = KmOf(p).Held[KtBlade + 1];
            bool falls = f.Leg == HammerLeg.Fall, high = false;
            float s = StormHammerMotion.FallLeave + u * (StormHammerMotion.FallPull - StormHammerMotion.FallLeave);  // (Skyfall's own time)
            if (falls)
                high = s > StormHammerMotion.FallLeave + StormHammerMotion.FallUp && s < StormHammerMotion.FallLand - StormHammerMotion.FallDrop;  // (up in the clouds)
            if (u < 1f && !high)
            {
                ShLies(f, u, out var x, out var y);
                float size = falls && s > 0.6f ? ShFalls : f.Leg == HammerLeg.Pull ? Mathf.Lerp(ShFalls, ShHeld, ShSoft(u, 0f, 0.5f)) : f.Leg == HammerLeg.Back ? Mathf.Lerp(ShFlies, ShHeld, u) : ShFlies;
                ShFlying(ShAt(f, u), x, y, size, p, glow);
                if (fxOn && !falls && f.Leg != HammerLeg.Pull)
                    for (int e = -1; e <= 1; e += 2)  // the two ends of it, round and round
                    {
                        Vector3 w = ShAt(f, u) + x * (e * 15f * size);
                        for (int i = 1; i <= 6; i++)
                        {
                            float v = u - 0.007f * i / time;
                            if (v < 0f)
                                break;
                            ShLies(f, v, out var x2, out _);
                            Vector3 q = ShAt(f, v) + x2 * (e * 15f * size);
                            ShRim(w, q, 1f - i / 7f, glow);
                            w = q;
                        }
                    }
            }
            if (!fxOn)
                return;
            if (!high && !(falls && s >= StormHammerMotion.FallLand))  // the storm behind it: a flight's stays a moment after the next has begun
            {
                Vector3 was = Vector3.zero;
                bool on = false;
                for (int i = 0; i <= 9; i++)
                {
                    float v = (fx.T - 0.011f * i) / time;
                    if (v < 0f)
                        break;
                    if (v > 1f || falls && v * (StormHammerMotion.FallPull - StormHammerMotion.FallLeave) < StormHammerMotion.FallUp && s > 0.6f)
                        continue;
                    Vector3 q = ShAt(f, v);
                    if (on)
                        ShTrail(was, q, 1f - i / 10f, i, glow);
                    was = q; on = true;
                }
            }
            if (f.Leg == HammerLeg.Hop && (fx.Pos2 - fx.Pos).Length > 24f)  // the light from one to the next
            {
                float a = fx.T - time + 0.03f;
                if (a >= 0f && a < 0.3f)
                    ShBolt(EfV(fx.Pos, 24f), EfV(fx.Pos2, 24f), 3.2f, 9f, 1f - a / 0.3f, ShSeed(fx) + (int)(a * 24f) * 53, glow);
            }
            if (!falls)
                return;
            ShCloud(fx.Pos2, 96f, Mathf.Clamp01((s - 0.4f) / 0.2f) * Mathf.Clamp01((1.1f - s) / 0.25f), glow);
            if (!glow && s >= 0.42f && s < StormHammerMotion.FallLand)
                ShMark(fx.Pos2, 104f * (p != null ? Game.AreaMult(p) : 1f), (s - 0.42f) / (StormHammerMotion.FallLand - 0.42f));
            float pull = s - StormHammerMotion.FallPull + 0.1f;  // the bolt it comes home along
            if (pull >= 0f && pull < 0.22f)
                ShBolt(EfV(fx.Pos2, 50f), p != null ? ShAlong(p, 0f) : f.Home, 2.6f, 9f, 1f - pull / 0.22f, ShSeed(fx) + (int)(pull * 24f) * 53, glow);
        }

        static int ShSeed(Effect fx) => (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f + fx.Pos2.X * 3f) % 997;

        /// The hammer by itself, its middle at `at`.
        void ShFlying(Vector3 at, Vector3 x, Vector3 y, float size, Player p, bool glow)
        {
            V2 flat = new V2(x.x, x.y);
            if (!glow)
            {
                Rgba? edge = null;
                if (p != null)
                    edge = MsHeroEdge(p.Def.Color);
                wpHot = default(Rgba);
                WpLoose("StormHammer", EfFlat(at), flat.Angle, at.z, 1f, size, HammerRoll(new HammerHold { X = x, Y = y }), x.z / Mathf.Max(0.01f, flat.Length), "StormRunes", 0f, edge, HammerRunes(0.55f));
            }
            if (at.z > 220f || !fxOn)
                return;
            Vector3 h = at + x * (16f * size);
            EfBegin(EfFlat(h), h.z);
            if (glow)
                EfPuff(EfFlat(h), h.z, 15f * size, HammerBlue.WithAlpha(0.3f));
            else
            {
                int f = (int)(game.AnimT * 26f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 d = new Vector3(EfNoise(f * 7 + i), EfNoise(f * 11 + i), EfNoise(f * 13 + i)).normalized;
                    EfBolt(h + d * (7f * size), h + d * (17f * size), 1.1f, 4f, HammerBlue.WithAlpha(0.35f), ShCore, f * 31 + i, 3);
                }
            }
            EfEnd();
        }

        static V2 EfFlat(Vector3 v) => new V2(v.x, v.y);

        /// The storm it drags: cloud and a thread of light.
        void ShTrail(Vector3 p, Vector3 q, float k, int i, bool glow)
        {
            if (q.z > 260f)
                return;
            EfBegin(EfFlat(q), q.z);
            if (glow)
                EfBar(p, q, 17f * k, 15f * k, HammerBlue.WithAlpha(0.3f * k), HammerBlue.WithAlpha(0.26f * k));
            else
            {
                EfBar(p, q, 9f * k, 8f * k, ShDeep.WithAlpha(0.5f * k), ShDeep.WithAlpha(0.4f * k));
                EfBar(p, q, 3f * k, 2.6f * k, HammerHot.WithAlpha(0.9f * k), HammerHot.WithAlpha(0.8f * k));
                if (i % 2 == 0)
                    EfPuff(EfFlat(q), q.z, 7f + 1.6f * i, new Rgba(0.27f, 0.35f, 0.59f, 0.26f * k));
            }
            EfEnd();
        }

        void ShRim(Vector3 p, Vector3 q, float k, bool glow)
        {
            float w = (glow ? 9f : 4f) * k;
            Rgba c = (glow ? HammerBlue : HammerHot).WithAlpha((glow ? 0.25f : 0.6f) * k);
            EfBegin(EfFlat(q), q.z);
            EfBar(p, q, w, w, c, c);
            EfEnd();
        }

        // --- What it does ----------------------------------------------------------------------------------------------------------

        void ShBolt(Vector3 p, Vector3 q, float wide, float jag, float k, int seed, bool glow)
        {
            EfBegin(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f), 24f);
            EfBolt(p, q, (glow ? wide * 2f : wide) * k, jag, HammerBlue.WithAlpha((glow ? 0.2f : 0.4f) * k), glow ? HammerBlue.WithAlpha(0.35f * k) : ShCore.WithAlpha(k), seed,
                Mathf.Clamp(Mathf.RoundToInt((q - p).magnitude / 13f), 3, 16));
            EfEnd();
        }

        /// FxKind.HammerHit: on the enemy for as long as it's there, else where it was struck.
        void ShStruck(Effect fx, bool glow)
        {
            int kind = Mathf.RoundToInt(fx.Pos2.Y) % 100 % Game.HammerHitMore, seed = ShSeed(fx);
            bool bolt = kind == Game.HammerHitBolt, hurl = kind == (int)HammerMove.Hurl, lean = ShLean(fx);
            float a = fx.T, lift = 0f;
            V2 on = fx.Pos;
            if (game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var e))
            {
                on = e.Disp; lift = LiftOf(e);
            }
            if (!bolt && a < 0.5f)
            {
                oaCol = HammerBlue;
                EfBegin(fx.Pos, ShOver);
                OaHit(EfV(fx.Pos - V2.FromAngle(fx.Radius) * 5f, ShOver), fx.Radius, hurl ? 1.25f : kind == (int)HammerMove.Ricochet ? 0.85f : 1f, a, seed, glow, lean);
                EfEnd();
            }
            if (bolt || kind == (int)HammerMove.Crescent || kind == (int)HammerMove.Ricochet)
                ShFlash(EfV(fx.Pos, 24f), bolt ? 30f : 23f, a, seed, glow, lean);
            if (bolt || hurl)
                ShSky(EfV(fx.Pos, 0f), hurl ? 46f : 34f, a, seed, glow, lean);
            if (!glow && a < 0.55f)
                ShThreads(EfV(on, lift), a, seed, lean ? 1 : 2);
        }

        /// An enemy left charged: threads jumping over it.
        void ShThreads(Vector3 w, float a, int seed, int many)
        {
            int f = (int)(a * 22f);
            if (f % 3 == 2)
                return;
            float fade = 1f - a / 0.55f;
            EfBegin(EfFlat(w), w.z + 20f);
            for (int i = 0; i < many; i++)
            {
                float g = EfNoise(f * 17 + i * 5 + seed) * 3.1f, h = g + 1.3f;
                EfBolt(w + new Vector3(Mathf.Cos(g) * 13f, Mathf.Sin(g) * 13f, 10f + 10f * i), w + new Vector3(Mathf.Cos(h) * 13f, Mathf.Sin(h) * 13f, 30f + 8f * i), 1.1f, 5f,
                    HammerBlue.WithAlpha(0.35f * fade), ShCore.WithAlpha(fade), f * 37 + i + seed * 3, 4);
            }
            EfEnd();
        }

        /// A crack of light where it lands on one of them.
        void ShFlash(Vector3 w, float r, float a, int seed, bool glow, bool lean)
        {
            if (a > 0.26f)
                return;
            float u = a / 0.26f, fade = 1f - u;
            int f = (int)(a * 30f);
            EfBegin(EfFlat(w), w.z);
            if (glow)
                EfPuff(EfFlat(w), w.z, r * (0.7f + 0.5f * u), HammerBlue.WithAlpha(0.5f * fade));
            else
                for (int i = 0, n = lean ? 3 : 5; i < n; i++)
                {
                    float g = i * MathX.Tau / n + seed * 0.7f;
                    Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.5f * EfNoise(i * 3 + f));
                    EfBolt(w + d * (r * 0.2f), w + d * (r * (0.6f + 0.8f * u)), 1.9f * fade, 5f, HammerBlue.WithAlpha(0.4f * fade), ShCore.WithAlpha(fade), f * 29 + i + seed, 4);
                }
            EfEnd();
        }

        /// A bolt out of the sky.
        void ShSky(Vector3 w, float r, float a, int seed, bool glow, bool lean = false)
        {
            if (a < 0f || a > 0.34f)
                return;
            float fade = 1f - a / 0.34f;
            int f = (int)(a * 20f), joints = lean ? 11 : 14;
            V2 c = EfFlat(w);
            Vector3 top = w + new Vector3(26f, -18f, 430f);
            EfBegin(c, w.z + 30f);
            if (glow)
            {
                EfBolt(top, w, 9f * fade, 16f, HammerBlue.WithAlpha(0.2f * fade), HammerBlue.WithAlpha(0.3f * fade), seed + f, joints);
                EfPuff(c, w.z + 6f, r * 1.1f, HammerBlue.WithAlpha(0.45f * fade));
                EfEnd();
                return;
            }
            float u = KnUp(Mathf.Clamp01(a / 0.26f));
            EfBolt(top, w, 4.2f * fade, 16f, HammerBlue.WithAlpha(0.45f * fade), ShCore.WithAlpha(fade), seed + f, joints);
            if (!lean)
                EfBolt(top + new Vector3(30f, 20f, 0f), w, 1.8f * fade, 20f, HammerBlue.WithAlpha(0.3f * fade), ShCore.WithAlpha(0.8f * fade), seed * 3 + f, 14);
            EfWave(c, r * u, 10f * fade + 1f, HammerBlue.WithAlpha(0.9f * fade));
            if (!lean)
                EfWave(c, r * 0.9f * u, 4f * fade + 1f, ShCore.WithAlpha(0.9f * fade));
            EfEnd();
        }

        /// A column of it, thick enough to stand in.
        void ShColumn(V2 c, float r, float a, bool glow)
        {
            const float life = 0.42f;
            if (a < 0f || a > life)
                return;
            float u = a / life, thin = (1f - u) * (1f - u);
            int f = (int)(a * 24f);
            Vector3 bot = EfV(c, 2f), top = EfV(c, 460f);
            EfBegin(c, 40f);
            if (glow)
            {
                EfBar(bot, top, r * 1.5f * thin, r * thin, HammerBlue.WithAlpha(0.3f * thin), HammerBlue.WithAlpha(0f));
                EfPuff(c, 10f, r * 1.2f, HammerBlue.WithAlpha(0.5f * thin));
                EfEnd();
                return;
            }
            EfBar(bot, top, r * 1.15f * thin, r * 0.8f * thin, ShDeep.WithAlpha(0.45f * thin), ShDeep.WithAlpha(0f));
            EfBar(bot, top, r * 0.5f * thin, r * 0.3f * thin, HammerHot.WithAlpha(0.8f * thin), HammerHot.WithAlpha(0f));
            EfBar(bot, top, r * 0.2f * thin, r * 0.14f * thin, Rgba.White.WithAlpha(thin), Rgba.White.WithAlpha(0.2f * thin));
            for (int i = 0; i < 4; i++)
            {
                float g = i * MathX.Pi / 2f + f;
                Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (r * 0.6f);
                EfBolt(top + o, bot + o * 1.3f, 2.2f * (1f - u), 14f, HammerBlue.WithAlpha(0.4f * (1f - u)), ShCore.WithAlpha(1f - u), f * 41 + i, 12);
            }
            EfEnd();
        }

        /// The shockwave: a low wall of light running out, threads crawling on it, dust and stone behind.
        void ShWave(V2 c, float r, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.95f)
                return;
            float life = 0.34f + 0.0009f * r, u = Mathf.Clamp01(a / life), fade = 1f - u, rr = r * KnUp(u);
            EfBegin(c, 6f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfWave(c, rr, 20f * fade + 2f, HammerBlue.WithAlpha(0.4f * fade), 56);
                    EfPuff(c, 8f, r * 0.45f, HammerBlue.WithAlpha(0.45f * fade * fade));
                }
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfWave(c, rr, 20f * fade + 3f, HammerBlue.WithAlpha(0.8f * fade), 56);
                EfWave(c, rr * 0.965f, 8f * fade + 1f, ShCore.WithAlpha(0.95f * fade), 56);
                EfWave(c, rr * 0.6f, 8f * fade + 1f, ShDeep.WithAlpha(0.6f * fade), 44);
                int f = (int)(a * 28f), n = Mathf.Clamp((int)(r / 9f), 8, 26);
                for (int i = 0; i < n; i++)
                {
                    float g = i * MathX.Tau / n + 0.3f * EfNoise(seed + f * 7 + i);
                    V2 p = c + V2.FromAngle(g) * (rr * 0.98f), q = c + V2.FromAngle(g + 0.16f) * (rr * (i % 2 == 0 ? 1.1f : 0.84f));
                    EfBolt(EfV(p, 5f), EfV(q, 4f + 14f * fade), 1.5f * fade, 5f, HammerBlue.WithAlpha(0.35f * fade), ShCore.WithAlpha(fade), seed + f * 3 + i, 4);
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float g = i * MathX.Tau / 16f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (r * 0.62f * (0.3f + 0.75f * KnUp(v))), 4f + 15f * v, 6f + 11f * v, ShDust.WithAlpha(0.26f * (1f - v)));
            }
            for (int i = 0; i < 14; i++)
            {
                float g = i * 2.4f + seed, v = a / (0.5f + 0.15f * EfNoise(seed + i * 3));
                if (v < 1f)
                    EfBall(c + V2.FromAngle(g) * (Mathf.Min(r, 130f) * (0.2f + 0.7f * v)), 3f + (56f + 30f * EfNoise(seed + i * 7)) * 4f * v * (1f - v), 2.8f * (1f - 0.5f * v), i % 4 == 0 ? HammerHot : ShStone, 6);
            }
            EfEnd();
        }

        /// Clouds overhead, flickering; `k`: how much of them.
        void ShCloud(V2 c, float r, float k, bool glow)
        {
            if (glow || k <= 0.01f)
                return;
            float now = game.AnimT;
            int f = (int)(now * 18f);
            bool lit = EfNoise(f * 7) > 0.2f;
            EfBegin(c, 190f);
            for (int i = 0; i < 11; i++)
                EfPuff(c + V2.FromAngle(i * 2.4f + now * 0.6f) * (r * (0.2f + 0.07f * i)), 186f + 7f * EfNoise(i * 3), r * 0.4f, (lit && i % 3 == f % 3 ? new Rgba(0.5f, 0.65f, 0.95f) : new Rgba(0.2f, 0.25f, 0.38f)).WithAlpha(0.3f * k));
            if (lit)
            {
                V2 g = V2.FromAngle(f * 1.7f) * r;
                EfBolt(EfV(c + g * 0.7f, 184f), EfV(c - g * 0.5f, 180f), 1.6f * k, 12f, HammerBlue.WithAlpha(0.35f * k), ShCore.WithAlpha(k), f * 13, 9);
            }
            EfEnd();
        }

        /// Where it will come down, closing in.
        void ShMark(V2 c, float r, float u)
        {
            EfBegin(c, 3f);
            EfWave(c, r, 2.5f, HammerBlue.WithAlpha(0.35f + 0.4f * u), 56);
            EfWave(c, r * (1f - 0.85f * u), 4f, HammerHot.WithAlpha(0.3f + 0.5f * u), 48);
            EfEnd();
        }

        /// The Slam's wind-up: clouds over its head, and a bolt into the hammer three times.
        void ShCharge(Effect fx, bool glow)
        {
            if (!game.Players.TryGetValue(ShOwnerOf(fx), out var p))
                return;
            var seen = ShSee(fx, p);
            bool playing = ShPlaying(p, out _) == fx;
            if (playing)
                ShCloud(p.Disp + V2.FromAngle(p.Aim) * 10f, 120f, Mathf.Clamp01((fx.T - 0.06f) / 0.2f) * Mathf.Clamp01((1f - fx.T) / 0.25f), glow);
            for (int i = 0; i < StormHammerMotion.SlamBolts; i++)
            {
                float a = fx.T - StormHammerMotion.SlamFirst - StormHammerMotion.SlamEvery * i;
                if (a < 0f)
                    return;
                if (seen.Struck <= i)
                {
                    if (!playing)
                        return;
                    seen.Struck = i + 1;
                    seen.Bolts[i] = ShHead(p);
                    if (p.Id == game.MyId)
                        Rattle(3f + 2f * i);
                }
                ShSky(seen.Bolts[i], 22f + 8f * i, a, 211 * (i + 1), glow);
                ShWave(p.Disp, 46f + 12f * i, a, 97 * (i + 1), glow);
            }
        }

        /// FxKind.HammerSlam: the Slam's blow, and Skyfall's.
        void ShLanding(Effect fx, bool glow)
        {
            float a = fx.T;
            int seed = ShSeed(fx);
            if (Game.HammerFell(fx))
            {
                float k = fx.Radius / Game.SkyfallRadius;
                ShColumn(fx.Pos, 62f, a, glow);
                ShWave(fx.Pos, 118f * k, a, seed, glow);
                return;
            }
            float far = fx.Radius / Game.HammerSlamRadius;
            ShColumn(fx.Pos, 48f, a, glow);
            ShWave(fx.Pos, 290f * far, a, seed, glow);
            ShWave(fx.Pos, 200f * far, a - 0.07f, seed + 31, glow);
        }

        /// Under everyone: the floor scorched (its ripple: GroundRippleLook.cs).
        void ShCrater(Effect fx)
        {
            float a = fx.T, life = fx.Dur - 0.3f, r = Game.HammerFell(fx) ? 84f : 120f;
            if (a > life)
                return;
            float cool = Mathf.Clamp01((life - a) / 0.6f), grow = Mathf.Clamp01(a / 0.08f);
            Circle(fx.Pos, r * 0.36f * grow, new Rgba(0.03f, 0.04f, 0.08f, 0.6f * cool), 24);
        }
    }
}
