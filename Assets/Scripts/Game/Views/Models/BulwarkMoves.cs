using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Bulwark Barrier with the whole body, in the 3D view (rules: Core/BulwarkBarrier.cs; clips: KnightClips.cs, which say where the shield is and how it lies).
    ///   - BkShield: where it is now, in the figure's frame: in the hand, spiked into the floor (from the Spike until the Vault's kick lands, then it flies
    ///     after its bearer), or gone (thrown: DrawBulwarkThrowFx).
    ///   - BkHeld draws it, BkHands puts the figure's own hands on it.
    ///   - BkDraw, in both passes: the guard's light, the shots held in it, and every effect of the chain and of Repulse.
    public partial class ArenaApp
    {
        const float BkSize = 1.55f, BkGrip = 4.8f;  // the kite as big as its bearer's body; how far behind its middle the hands are
        const float BkPlantOut = 23f, BkPlantZ = 17f;  // px: where the Spike puts it
        static readonly Rgba BkPale = new Rgba(0.93f, 0.97f, 1f), BkInk = new Rgba(0.02f, 0.04f, 0.09f);

        sealed class BkBody
        {
            public float Clock = -9f, Guard, Brace, Ram, Held;  // the guard's light, how far braced, how full, the shots held in it
            public V2 At; public float Aim;                    // where it's spiked, and which way it faced
            public Effect By; public bool Planted;
            public float Loose, Hop, Turn;                     // how far it is from the hand (1: in the floor), on its way back up
            public bool Away;                                  // thrown
            public Vector3 ShR = new Vector3(0f, 11f, 31f), ShL = new Vector3(0f, -11f, 31f);  // its shoulders
        }
        readonly Dictionary<int, BkBody> bkBodies = new Dictionary<int, BkBody>();

        static bool BkHas(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.BulwarkBarrier && !p.Downed;

        BkBody BkOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!bkBodies.TryGetValue(key, out var b))
                bkBodies[key] = b = new BkBody();
            float now = KtClock, dt = now - b.Clock;
            if (dt == 0f)
                return b;
            bool cold = dt < 0f || dt > 0.3f;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            b.Clock = now;
            b.Away = BbThrown(p.Id, out _) != null;
            var st = p.Parrying ? null : BbLatest(FxKind.BulwarkStep, p.Id, 10);
            int step = st == null ? 0 : BbStepOf(st);
            float t = st == null ? 0f : st.T, want = 0f;
            b.Hop = b.Turn = 0f;
            if (step == 3)
            {
                float down = Game.BbHitAt[2];
                want = KtSoft((t - down + 0.03f) / 0.03f) * (1f - KtSoft((t - 0.42f) / 0.16f));
                if (want > 0f && b.By != st)
                {
                    BkPlant(b, p, st);
                    if (!PwLone && p == game.Me)
                        BbSpiked();  // ClipFeel.cs
                }
            }
            else if (step == 4)
            {
                float kick = Game.BbHitAt[3] + 0.05f, back = Mathf.Clamp01((t - kick) / 0.25f);
                if (b.By != st && !(b.Loose > 0.5f && b.Planted && b.At.CloserThan(p.Disp, 60f)))
                    BkPlant(b, p, st);  // (a late press: it's spiked again, there and then)
                b.By = st;
                want = 1f - KtSoft(back);
                b.Hop = 52f * Mathf.Sin(MathX.Pi * back); b.Turn = -354f * KtSoft(back) - 6f * back;
            }
            b.Planted = want > 0f;
            b.Loose = cold ? 0f : Mathf.MoveTowards(b.Loose, want, dt / (want > b.Loose ? 0.04f : 0.12f));
            bool busy = st != null && t < 0.5f && step < 5;
            b.Guard = Mathf.MoveTowards(b.Guard, b.Away || p.Parrying || p.StunT > 0f ? 0f : busy ? 0.45f : 1f, dt / 0.12f);
            b.Brace = Mathf.MoveTowards(b.Brace, p.BbBrace || step == Game.BbBlastStep && t < Game.BbBlastWind ? 1f : 0f, dt / 0.1f);
            b.Ram = Mathf.MoveTowards(b.Ram, Mathf.Clamp01(p.BbRam / Game.BbRamMax), dt / 0.3f);
            b.Held = p.BbStored < b.Held ? p.BbStored : Mathf.MoveTowards(b.Held, p.BbStored, dt / 0.05f);
            return b;
        }

        static void BkPlant(BkBody b, Player p, Effect st)
        {
            b.By = st; b.Aim = (st.Pos2 - st.Pos).Angle;
            b.At = p.Disp + V2.FromAngle(b.Aim) * BkPlantOut;
        }

        /// The way its face looks, and its top.
        static void BkAxes(float round, float up, float turn, out Vector3 face, out Vector3 top)
        {
            float r = round * Mathf.Deg2Rad, a = up * Mathf.Deg2Rad;
            face = new Vector3(Mathf.Cos(a) * Mathf.Cos(r), Mathf.Cos(a) * Mathf.Sin(r), Mathf.Sin(a));
            var t0 = new Vector3(-Mathf.Sin(a) * Mathf.Cos(r), -Mathf.Sin(a) * Mathf.Sin(r), Mathf.Cos(a));
            top = t0 * Mathf.Cos(turn * Mathf.Deg2Rad) + Vector3.Cross(face, t0) * Mathf.Sin(turn * Mathf.Deg2Rad);
        }

        static Vector3 BkArm(Vector3 sh, Vector3 at) => sh + Vector3.ClampMagnitude(at - sh, 27f);

        /// Where it is and how it lies, in the figure's frame; `held`: where the hand would have it.
        void BkShield(Player p, BkBody b, float[] v, out Vector3 at, out Vector3 face, out Vector3 top, out Vector3 held)
        {
            BkAxes(v[KtBlade], v[KtBlade + 1], v[KmRoll], out face, out top);
            held = at = BkArm(b.ShR, KtV(v, KtHand) - face * BkGrip) + face * BkGrip;  // (no further than its arm goes)
            if (b.Loose <= 0f)
                return;
            float u = p.Def.BodyR / 18f * MsHeroU;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            V2 d = b.At - p.Disp;
            var hips = new Vector3(0f, 0f, KtHips);
            Vector3 px = new Vector3(d.Dot(dir), d.Dot(side), BkPlantZ), o = KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
            BkAxes((b.Aim - p.Aim) * Mathf.Rad2Deg, -6f, b.Turn, out var f2, out var t2);
            f2 = KtUnturn(v, f2); t2 = KtUnturn(v, t2);
            at = Vector3.Lerp(at, o, b.Loose) + KtUnturn(v, new Vector3(0f, 0f, b.Hop / u));
            if (b.Turn != 0f)  // (tumbling home)
            {
                face = f2; top = t2;
                return;
            }
            face = Vector3.Lerp(face, f2, b.Loose).normalized;
            top = Vector3.Lerp(top, t2, b.Loose); top = (top - face * Vector3.Dot(top, face)).normalized;
        }

        /// From the player loop: the shield itself. False: not drawn here (Top-down).
        bool BkHeld(Player p)
        {
            if (!KmOn(p) || !WpPose(p.Disp, 1f, "BulwarkKite", p))
                return false;
            var b = BkOf(p);
            var k = KmOf(p);
            KtOf(p);
            if (b.Away)
            {
                WpDone();
                k.Seen = false;
                return true;
            }
            var v = k.K.Now;
            float u = p.Def.BodyR / 18f * MsHeroU;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            BkShield(p, b, v, out var at, out var face, out var top, out _);
            wpHot = Game.BbGlow.Mix(Game.BbGold, b.Ram).WithAlpha(0.25f + 0.75f * b.Ram);
            Vector3 x = Vector3.Cross(-top, face);
            KtPart("BulwarkKite", at, x, BkRoll(x, -top), 1f, u, dir, side, BkSize);
            wpHot = default(Rgba);
            WpDone();
            WpFlush();
            bool flat = Mathf.Abs(face.z) > 0.7f;  // (on edge, it cuts with its point)
            KmSample(p, k, KmSetOf(p), KtAt(v, p.Disp, p.Aim, u, at - top * (flat ? 24f : 19f)), KtAt(v, p.Disp, p.Aim, u, at + top * (flat ? 4f : 17f)));
            return true;
        }

        static float BkRoll(Vector3 x, Vector3 edge)
        {
            Vector3 y = KmAcross(x), z = Vector3.Cross(x, y);
            return Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y));
        }

        /// The figure's own hands on it: the right one its bearer, the left where the clip has it. True: they are placed.
        bool BkHands(Player p, ref Vector3 rh, ref Vector3 lh)
        {
            if (!BkHas(p) || !KmOn(p))
                return false;
            var b = BkOf(p);
            KtOf(p);
            if (wpBodies.TryGetValue(p.Id, out var body) && body.R.sqrMagnitude > 1f)
            {
                b.ShR = body.R; b.ShL = body.L;
            }
            var v = KmOf(p).K.Now;
            BkAxes(v[KtBlade], v[KtBlade + 1], v[KmRoll], out var face, out var top);
            var at = BkArm(b.ShR, KtV(v, KtHand) - face * BkGrip);
            Vector3 side = Vector3.Cross(top, face), free = BkArm(b.ShR, KtV(v, KtHand));
            float g = Mathf.Clamp01(v[KtGrip]), loose = b.Away ? 1f : Mathf.Clamp01(b.Loose * 5f);
            rh = Vector3.Lerp(at + side * (6f * g), free, loose);
            lh = Vector3.Lerp(BkArm(b.ShL, KtV(v, KtLeft)), BkArm(b.ShL, Vector3.Lerp(at - side * 6f, KtV(v, KtHand) - side * 12f, loose)), g);
            if (kcBodies.TryGetValue(unchecked(p.Id + pwSalt), out var cast) && cast.On != null)
                lh = Vector3.Lerp(lh, cast.Hand, cast.Left);
            return true;
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        /// KtTrails: everything the shield does in the air and on the floor; `glow`: the additive pass.
        void BkDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
                if (BkHas(p) && KmOn(p))
                {
                    var b = BkOf(p);
                    BkGuard(p, b, glow);
                    BkShots(p, b, glow);
                }
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur)
                    continue;
                V2 way = fx.Pos2 - fx.Pos;
                int seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
                switch (fx.Kind)
                {
                    case FxKind.BulwarkStep:
                        if (BbStepOf(fx) == 3 && fx.T > Game.BbHitAt[2] && BkStands(fx))
                        {
                            float len = way.Length; V2 dir = way.Normalized(), at = fx.Pos + dir * (BkPlantOut + 6f);
                            EfBegin(at, 6f);
                            BkLine(at, dir.Angle, Mathf.Max(60f, len - 24f), fx.T - Game.BbHitAt[2], seed, glow);
                            EfEnd();
                        }
                        break;
                    case FxKind.BulwarkRepulse:
                    {
                        V2 at = fx.Pos + way.Normalized() * 40f;
                        EfBegin(at, 22f);
                        BkCone(at, way.Angle, way.Length * (0.7f + 0.3f * Mathf.Repeat(fx.Radius, 1000f) / Game.BbRamMax), fx.T, seed, glow);
                        EfEnd();
                        break;
                    }
                    case FxKind.BulwarkBlock:
                    {
                        int kind = Mathf.RoundToInt(fx.Pos2.Y);
                        bool blow = kind >= 3;
                        EfBegin(fx.Pos, 24f);
                        if (blow)
                            BkHit(new Vector3(fx.Pos.X, fx.Pos.Y, 26f), fx.Radius, kind == 4 ? 1.6f : 0.95f, fx.T, seed, glow);
                        else
                        {
                            float dir = game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var by) ? (fx.Pos - by.Disp).Angle : 0f;
                            BkStop(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), dir, fx.T, seed, kind > 0, glow);
                            if (kind == 2)
                                BkHit(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), dir, 0.7f, fx.T, seed, glow);
                        }
                        EfEnd();
                        break;
                    }
                    case FxKind.BulwarkThrow:
                        BkLeg(fx, glow);
                        break;
                }
            }
        }

        /// A step the parry took back before it landed leaves nothing.
        bool BkStands(Effect fx) => !game.Players.TryGetValue(Mathf.FloorToInt(fx.Radius / 10f + 0.001f), out var p) || !p.Parrying || fx.T > Game.BbHitAt[2] + 0.1f;

        /// The guard: a low wall of light round what it covers; braced, wider and higher, gold as it fills.
        void BkGuard(Player p, BkBody b, bool glow)
        {
            float g = b.Guard, k = b.Brace;
            if (g <= 0.02f)
                return;
            Rgba col = Game.BbGlow.Mix(Game.BbGold, b.Ram);
            float half = Mathf.Lerp(Mathf.Lerp(Game.BbSwingHalf, Game.BbGuardHalf, Mathf.Clamp01((g - 0.45f) / 0.55f)), Game.BbBraceHalf, k), r = Mathf.Lerp(33f, 40f, k), a0 = p.Aim - half;
            EfBegin(p.Disp);
            EfWave(p.Disp, r, Mathf.Lerp(15f, 44f, k), col.WithAlpha((glow ? 0.12f : 0.2f) * g * (1f + 1.5f * k)), 36, a0, 2f * half, 0.12f);
            if (!glow)
            {
                EfWave(p.Disp, r, 3.4f, col.Mix(Rgba.White, 0.4f).WithAlpha(0.7f * g), 36, a0, 2f * half, 0f);
                if (k > 0.05f)
                    EfHoop(p.Disp, 44f, r + 5f, 1.5f, col.WithAlpha(0.6f * k), 30, a0, 2f * half);
            }
            EfEnd();
        }

        /// The shots it holds, hanging in its light until they're sent back (drawn in towards it as Repulse winds up).
        void BkShots(Player p, BkBody b, bool glow)
        {
            var st = BbLatest(FxKind.BulwarkStep, p.Id, 10);
            float drawn = st != null && BbStepOf(st) == Game.BbBlastStep ? KtSoft(st.T / Game.BbBlastWind) : 0f;
            for (int i = 0; i < Mathf.CeilToInt(b.Held); i++)
            {
                float on = Mathf.Clamp01(b.Held - i), r = 42f - 7f * drawn + 1.2f * Mathf.Sin(KtClock * 21f + i);
                BkBall(p.Disp + V2.FromAngle(p.Aim + Game.BbSlot(i)) * r, 24f + 9f * EfNoise(i * 7), V2.Zero, on, glow);
            }
        }

        void BkBall(V2 c, float z, V2 tail, float k, bool glow)
        {
            EfBegin(c, z);
            if (glow)
                EfPuff(c, z, 11f * k, Game.BbGold.WithAlpha(0.3f * k));
            else
            {
                if (!tail.IsZero)
                    EfBar(new Vector3(c.X, c.Y, z), new Vector3(c.X + tail.X, c.Y + tail.Y, z), 4.4f, 0.4f, Game.BbGold.WithAlpha(0.8f), Game.BbGold.WithAlpha(0f));
                EfBall(c, z, 5.4f * k, new Rgba(1f, 0.66f, 0.2f), 10);
                EfBall(c, z + 0.6f, 2.6f * k, Rgba.White.Mix(Game.BbGold, 0.35f), 8);
            }
            EfEnd();
        }

        /// The light behind the thrown shield, one leg of its way; caught, a ring.
        void BkLeg(Effect fx, bool glow)
        {
            float time = BbLegTime(fx);
            V2 to = BbLegEnd(fx, out var owner);
            if (fx.T >= time)
            {
                float q = (fx.T - time) / Game.BbThrowCatchFx;
                if (!BbHomeLeg(fx) || q >= 1f)
                    return;
                EfBegin(to, 26f);
                if (glow)
                    EfPuff(to, 26f, 22f + 16f * q, Game.BbGlow.WithAlpha(0.5f * (1f - q)));
                else
                    EfWave(to, 18f + 26f * KnUp(q), 12f * (1f - q) + 2f, Game.BbGlow.WithAlpha(0.7f * (1f - q)));
                EfEnd();
            }
            const int n = 12;
            const float step = 0.012f;
            EfBegin(Game.BbThrowAt(fx.Pos, to, fx.T, time), 26f);
            for (int i = 0; i < n; i++)
            {
                float t0 = fx.T - i * step, t1 = Mathf.Max(0f, t0 - step);
                if (t0 <= 0f)
                    break;
                if (t1 >= time)
                    continue;
                V2 a = Game.BbThrowAt(fx.Pos, to, t0, time), c = Game.BbThrowAt(fx.Pos, to, t1, time), w = c - a;
                if (w.LengthSq < 0.01f)
                    continue;
                w = w.Normalized().Orthogonal() * 18f;
                float za = BbLegZ(fx, t0), zc = BbLegZ(fx, t1), f0 = 1f - i / (float)n, f1 = 1f - (i + 1f) / n;
                for (int s = -1; s <= 1; s += 2)  // (thin in its middle, bright along both edges)
                {
                    Vector3 a0 = new Vector3(a.X, a.Y, za), c0 = new Vector3(c.X, c.Y, zc), a1 = new Vector3(a.X + w.X * s * f0, a.Y + w.Y * s * f0, za), c1 = new Vector3(c.X + w.X * s * f1, c.Y + w.Y * s * f1, zc);
                    Rgba col = Game.BbGlow;
                    TmStrip(a0, c0, c1, a1, col.WithAlpha(0.1f * f0), col.WithAlpha(0.1f * f1), col.WithAlpha((glow ? 0.35f : 0.6f) * f1), col.WithAlpha((glow ? 0.35f : 0.6f) * f0));
                    if (!glow)
                        TmStrip(Vector3.Lerp(a0, a1, 0.88f), Vector3.Lerp(c0, c1, 0.88f), c1, a1, BkPale.WithAlpha(0.2f * f0), BkPale.WithAlpha(0.2f * f1), BkPale.WithAlpha(0.9f * f1), BkPale.WithAlpha(0.9f * f0));
                }
            }
            EfEnd();
        }

        /// A blow: a white core, spikes the way it went, sparks off steel.
        void BkHit(Vector3 at, float dir, float k, float a, int seed, bool glow)
        {
            float life = 0.2f + 0.08f * k, u = a / life;
            V2 c = new V2(at.x, at.y);
            Vector3 way = new Vector3(Mathf.Cos(dir), Mathf.Sin(dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            if (a < 0.5f && !glow)
                for (int i = 0; i < 12; i++)
                {
                    float sp = 90f + 170f * Mathf.Abs(EfNoise(seed + i * 3)), vz = 60f + 90f * EfNoise(seed + i * 5), z = at.z + vz * a - 430f * a * a;
                    if (z < 1f)
                        continue;
                    V2 w = V2.FromAngle(dir + 1.1f * EfNoise(seed + i * 7)), q = c + w * (sp * a * k);
                    float back = 0.035f * sp * k, fall = (vz - 860f * a) * 0.035f;
                    EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - w.X * back, q.Y - w.Y * back, Mathf.Max(0.5f, z - fall)), 2f * (1f - a / 0.5f), 0.3f, BkPale.Mix(Game.BbSpark, Mathf.Clamp01(a * 6f)).WithAlpha(1f), Game.BbSpark.WithAlpha(0f));
                }
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), grow = KnUp(u * 1.4f);
            if (glow)
            {
                EfPuff(c, at.z, (15f + 24f * grow) * k, Game.BbGlow.WithAlpha(0.55f * fade));
                return;
            }
            EfPuff(c, at.z, (12f - 6f * u) * k, BkPale.WithAlpha(0.95f * fade));
            for (int i = 0; i < 8; i++)
            {
                float g = i * MathX.Tau / 8f + EfNoise(seed + i), w = 0.5f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * w * 1.2f).normalized;
                float l0 = (5f + 28f * grow) * k, l1 = l0 + (18f + 8f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = at + d * l0, q = at + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.2f * k * (1f - u), 0.4f, BkPale.WithAlpha(fade), Game.BbGlow.WithAlpha(fade));
            }
        }

        /// A shot stopped on the light: a ripple on it and a few sparks.
        void BkStop(Vector3 at, float dir, float a, int seed, bool soaked, bool glow)
        {
            float u = a / 0.24f;
            if (u >= 1f)
                return;
            V2 c = new V2(at.x, at.y);
            Rgba col = soaked ? Game.BbGold : Game.BbGlow;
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
                EfBar(was, q, 2.6f * (1f - u), 2.6f * (1f - u), BkPale.WithAlpha(1f - u), col.WithAlpha(1f - u));
                was = q;
            }
            EfPuff(c, at.z, 8f * (1f - u), BkPale.WithAlpha(1f - u));
        }

        /// Force let go of ahead: three walls of it one after another, wider as they go, and the floor's dust with them.
        void BkCone(V2 at, float dir, float r, float a, int seed, bool glow)
        {
            const float half = Game.BbBlastArc * 0.5f * Mathf.Deg2Rad;
            V2 o = at - V2.FromAngle(dir) * 30f;
            for (int i = 0; i < 3; i++)
            {
                float u = (a - 0.045f * i) / 0.34f;
                if (u <= 0f || u >= 1f)
                    continue;
                float g = 30f + r * KnUp(u), fade = 1f - u; Rgba col = i == 1 ? BkPale : i == 0 ? Game.BbGold : Game.BbGlow;
                EfWave(o, g, (46f - 9f * i) * (0.5f + 0.5f * fade), col.WithAlpha((glow ? 0.4f : 0.85f) * fade), 34, dir - half, 2f * half, 0.2f);
            }
            if (glow)
            {
                EfPuff(at, 24f, 60f, Game.BbGold.WithAlpha(0.7f * Mathf.Clamp01(1f - a / 0.2f)));
                return;
            }
            if (a < 0.14f)
                EfPuff(at, 24f, 26f * (1f - a / 0.14f) + 6f, BkPale.WithAlpha(1f - a / 0.14f));
            for (int i = 0; i < 16; i++)
            {
                float g = dir + half * EfNoise(seed + i * 3), u = a / 0.4f, sp = 0.65f + 0.35f * EfNoise(seed + i * 7);
                if (u >= 1f)
                    break;
                float d0 = 20f + r * sp * KnUp(u), d1 = d0 + 34f * (1f - u), z = 8f + 34f * Mathf.Abs(EfNoise(seed + i * 5));
                V2 p = o + V2.FromAngle(g) * d0, q = o + V2.FromAngle(g) * d1;
                EfBar(new Vector3(p.X, p.Y, z), new Vector3(q.X, q.Y, z), 0.4f, 2.8f * (1f - u), Game.BbGlow.WithAlpha(0f), (i % 3 == 0 ? Game.BbGold : BkPale).WithAlpha(1f - u));
            }
            for (int i = 0; i < 11; i++)
            {
                float v = Mathf.Clamp01(a / 0.7f);
                if (v < 1f)
                    EfPuff(o + V2.FromAngle(dir + half * (i / 5f - 1f)) * (24f + r * 0.85f * KnUp(v)), 5f + 14f * v, 12f + 20f * v, new Rgba(0.55f, 0.57f, 0.64f, 0.26f * (1f - v)));
            }
        }

        /// The floor split ahead of a planted shield: one long crack, slabs thrown up along it as it runs.
        void BkLine(V2 at, float dir, float len, float a, int seed, bool glow)
        {
            V2 d = V2.FromAngle(dir), s = new V2(-d.Y, d.X);
            float run = Mathf.Clamp01(a / 0.16f), cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            for (int i = 0; i < 9; i++)
            {
                float f = (i + 0.5f) / 9f, b = a - 0.16f * f;
                if (b < 0f)
                    continue;
                V2 c = at + d * (len * f) + s * (6f * EfNoise(seed + i));
                float v = b / 0.3f, tall = (30f + 22f * f) * Mathf.Sin(MathX.Pi * Mathf.Clamp01(v * 0.8f + 0.2f)), w = 10f + 16f * f;
                if (glow)
                {
                    if (v < 1f)
                        EfPuff(c, 8f, 18f + 14f * f, Game.BbGlow.WithAlpha(0.45f * (1f - v)));
                    continue;
                }
                if (v < 1f)
                {
                    EfSheet(c - s * w, c + d * 5f, 0f, tall, BkPale.WithAlpha(1f - v), Game.BbGlow.WithAlpha(0f), d * 7f);
                    EfSheet(c + d * 5f, c + s * w, 0f, tall, BkPale.WithAlpha(1f - v), Game.BbGlow.WithAlpha(0f), d * 7f);
                }
                if (b < 0.6f)
                    EfPuff(c + s * (14f * EfNoise(seed + i * 3)), 5f + 20f * b, 8f + 24f * b, new Rgba(0.55f, 0.57f, 0.64f, 0.3f * (1f - b / 0.6f)));
                for (int k = -1; k <= 1; k += 2)
                    BkSlab(c + s * (k * (5f + 45f * b)) + d * (22f * b), (150f * b - 350f * b * b) * (0.8f + 0.3f * EfNoise(seed + i * 11 + k)), 2.8f + 2f * f, seed + i * 5 + k, b);
            }
            if (glow)
                return;
            EfDown();
            for (int k = -1; k <= 1; k++)
                BkCrack(at + d * (len * 0.16f * Mathf.Abs(k)), dir + 0.24f * k, (len * (k == 0 ? 1f : 0.7f)) * run, 7, k == 0 ? 7f : 4f, seed + k * 13, a, cool);
            EfUp();
        }

        void BkSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), Game.BbGlow.WithAlpha(0.6f), 1f);
        }

        void BkCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.8f * k / n), BkInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / n), Game.BbGlow.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }
    }
}
