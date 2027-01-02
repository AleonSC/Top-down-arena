using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Blood Golem in the 3D view (Core/Abilities/Hemomancer/BloodGolem.cs; Docs/BloodGolemRework.md): a giant that rises waist-high out of a pool of blood
    /// which goes where you go. Its model is Blender's `BloodGolem`; its poses are clips in KatanaMoves.cs's letters, in the model's units.
    ///   - The body (`BglOf`) keeps its own clock from what the snapshot says: when it rose (GolAge), its last punch (GolPunch), its last throw (its FxKind.GolemFx)
    ///     and the coats it has lost (GolCoats). `BglFigure` draws it in place of the player's model.
    ///   - `BglFloor`, under everyone: the pool and its whirl, what the wave leaves, the flood it ends as.
    ///   - `BglDraw`, both passes (from KtTrails): the blood drawn in, the rise, the coats circling the pool's rim as drops, what the punches drag along, the wave,
    ///     the thrown fist's wake and crown, the end. `BglThings`: that fist, in the air.
    /// What lands where comes from FxKind.GolemFx, sent as it lands; the blood itself is drawn by BloodBlastForge.cs, SanguineMoves.cs and ImplosionBlood.cs.
    public partial class ArenaApp
    {
        const float BglUnit = 2.5f, BglPool = 84f, BglRim = 92f;  // px a unit of the model; its pool; where the drops circle
        const float BglIn = 0.07f;                                // s from one pose into the next move's
        static readonly Vector3 BglLeaves = new Vector3(62f, 30f, 92f);  // where the thrown fist starts, from the effect's place

        const string BglGuard = "h 0 16 31 20|l 0 16 -31 20|n 0 4";
        static readonly KtClip bglIdle = new KtClip(BglGuard),
            bglRise = new KtClip("h 0 14 30 8,0.3 10 36 24,0.45 2 42 46,0.62 2 42 48,0.85 16 31 20|l 0 14 -30 8,0.3 10 -36 24,0.45 2 -42 46,0.62 2 -42 48,0.85 16 -31 20|n 0 40,0.3 20,0.45 -16,0.62 -15,0.85 4|u 0 -66,0.27 -18,0.45 4,0.6 0"),
            bglHook = new KtClip("h 0 4 32 30,0.06 -20 37 44,0.1 -16 40 42,0.16 30 14 24,0.22 26 -22 20,0.36 14 -16 20,0.6 16 31 20|l 0 16 -30 20,0.1 14 -32 22,0.22 2 -36 26,0.36 -4 -37 30,0.6 16 -31 20"
                + "|n 0 2,0.09 -6,0.16 16,0.24 12,0.6 4|w 0 10,0.06 44,0.1 44,0.16 -12,0.23 -44,0.36 -38,0.6 0|s 0 0,0.09 8,0.17 -8,0.4 0"),
            bglBack = new KtClip("l 0 -8 -37 34,0.07 -18 -39 42,0.1 -14 -39 42,0.16 30 -14 26,0.21 28 20 22,0.32 20 18 20,0.6 16 -31 20|h 0 14 -4 20,0.1 8 30 26,0.2 4 36 24,0.6 16 31 20"
                + "|n 0 2,0.08 -6,0.16 16,0.24 12,0.6 4|w 0 -36,0.06 -46,0.1 -44,0.16 12,0.22 44,0.32 36,0.6 0|s 0 0,0.08 -8,0.17 8,0.4 0"),
            bglSlam = new KtClip("h 0 14 26 26,0.14 -4 14 74,0.2 -6 13 75,0.28 38 11 6,0.46 36 12 6,0.8 16 31 20|l 0 14 -18 26,0.14 -4 -14 74,0.2 -6 -13 75,0.28 38 -11 6,0.46 36 -12 6,0.8 16 -31 20"
                + "|n 0 0,0.14 -20,0.2 -22,0.28 38,0.46 34,0.8 4|w 0 10,0.12 0|u 0 0,0.1 0,0.2 5,0.28 -4,0.55 0"),
            bglThrow = new KtClip("h 0 -10 32 42,0.06 -24 30 52,0.12 30 20 40,0.18 40 12 26,0.34 24 24 20,0.6 16 31 20|l 0 18 -28 26,0.07 24 -24 32,0.13 2 -36 22,0.6 16 -31 20"
                + "|n 0 -2,0.07 -12,0.12 24,0.22 24,0.6 4|w 0 20,0.07 46,0.12 -18,0.22 -34,0.6 0"),
            bglEnd = new KtClip("h 0 2 42 52|l 0 2 -42 52|n 0 -18|u 0 6");

        sealed class BglBody
        {
            public float Clock = -9f, Age, Born, ClipAt = -9f, FromAt = -9f, ThrowAt = -9f, PunchAt = -9f, CoatAt = -9f, Size = 1f, Last;
            public int No, Coats;
            public KtClip Clip;  // null: standing
            public readonly float[] Now = new float[KtN], From = new float[KtN];
        }

        readonly Dictionary<int, BglBody> bglBodies = new Dictionary<int, BglBody>();
        Effect bglEnded;  // the last end that shook the screen

        static KtClip BglClip(int no) => Game.GolIsSlam(no) ? bglSlam : no % 3 == 1 ? bglHook : bglBack;
        static float BglLand(int no) => Game.GolIsSlam(no) ? Game.GolSlamLand : Game.GolFistLand;

        /// Its body now: run on to this frame.
        BglBody BglOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt), no = Game.GolPunchNo(p), coats = Mathf.Clamp(Mathf.CeilToInt(p.GolCoats - 0.001f), 0, Game.GolCoatsMax);
            float now = fxOn || PwLone ? KtClock : game.AnimT, born = now - (p.GolAge - Game.GolGather);
            if (bglBodies.TryGetValue(key, out var b) && b.Clock == now)
                return b;
            bool fresh = b == null || now - b.Clock > 0.5f || now < b.Clock || p.GolAge < b.Age - 0.1f;  // (cast again)
            if (fresh)
            {
                b = bglBodies[key] = new BglBody { Born = born, Coats = coats, Last = now };
                BglRiseAt(b, now - born);
            }
            else
                b.Last = b.Clock;
            b.Clock = now; b.Age = p.GolAge;
            bool mine = p.Id == game.MyId && pwSalt == 0 && !FxCalm;
            if (no != b.No)
            {
                b.No = no;
                float ran = (p.GolPunch - no) * Game.GolSwing(no);
                if (no > 0 && (ran > 0f || !fresh))
                {
                    b.PunchAt = now - ran;
                    BglTurn(b, BglClip(no), b.PunchAt);
                }
            }
            foreach (var fx in FxOf(FxKind.GolemFx))
                if (Game.GolFxKind(fx) == (int)Game.GolFxClot && Game.GolFxIs(fx, p) && fx.T < 0.4f && now - fx.T > b.ThrowAt + 0.5f)
                {
                    b.ThrowAt = now - fx.T;
                    BglTurn(b, bglThrow, b.ThrowAt);
                }
            if (coats < b.Coats && now - b.ThrowAt > 0.2f)
            {
                b.CoatAt = now;
                if (mine)
                    Rattle(2f);
            }
            b.Coats = coats;
            if (b.Clip != null && now - b.ClipAt > b.Clip.End)
                BglTurn(b, null, now);
            float t = now - b.ClipAt, k = VbS(now, b.FromAt, b.FromAt + (b.Clip == null ? 0.16f : BglIn)), end = b.Clip == null ? VbS(0.5f - p.GolT, 0f, 0.35f) : 0f, since = now - b.Born;
            var clip = b.Clip ?? bglIdle;
            var walk = b.Clip == null ? WalkOf(p) : null;
            float amt = walk == null ? 0f : Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef), breath = Mathf.Sin(now * 2.6f + p.Id), sway = Mathf.Sin(now * 1.3f + p.Id);
            V2 way = walk == null ? V2.Zero : V2.FromAngle(walk.Heading - p.Aim);
            for (int i = 0; i < KtN; i++)
            {
                float v = clip.At(i, t, 0f);
                if (b.Clip == null)
                    v += i == KtHand + 2 ? 1.6f * breath : i == KtLeft + 2 ? 1.6f * Mathf.Sin(now * 2.6f + p.Id + 0.8f) : i == KtLean ? 10f * amt * way.X : i == KtSide ? 1.6f * sway + 7f * amt * way.Y : i == KtTwist ? 3f * sway : 0f;
                v = Mathf.Lerp(v, bglEnd.At(i, 0f, v), end);
                b.Now[i] = Mathf.Lerp(b.From[i], v, k);
            }
            if (since < bglRise.End)  // it still comes up out of the pool, whatever its arms do
                b.Now[KtUp] = Mathf.Min(b.Now[KtUp], 0f) + bglRise.At(KtUp, since, 0f);
            b.Size = fresh ? 1f : Mathf.Lerp(b.Size, 0.86f + 0.14f * p.GolCoats / Game.GolCoatsMax, 1f - Mathf.Exp(-6f * (now - b.Last)));
            if (mine && !fresh)
            {
                float land = b.PunchAt + BglLand(b.No), leaves = b.ThrowAt + Game.GolClotLeaves;
                if (land > b.Last && land <= now)
                    Rattle(Game.GolIsSlam(b.No) ? 12f : 4f, 0.22f);
                if (leaves > b.Last && leaves <= now)
                    Rattle(3f);
            }
            return b;
        }

        static void BglRiseAt(BglBody b, float since)
        {
            b.Clip = since < bglRise.End ? bglRise : null;
            b.ClipAt = b.Born;
        }

        /// Into another move (null: back to standing) from the pose it has.
        static void BglTurn(BglBody b, KtClip clip, float at)
        {
            Array.Copy(b.Now, b.From, KtN);
            b.Clip = clip;
            b.ClipAt = at;
            b.FromAt = b.Last;
        }

        // --- The figure -----------------------------------------------------------------------------------------------------------

        /// Its chest: turned about its waist.
        static BmBone BglChest(float[] v, float now) =>
            BmBone.Root.Turn(V3(0f, 0f, 12f), v[KtLean] * Mathf.Deg2Rad, v[KtTwist] * Mathf.Deg2Rad, v[KtSide] * Mathf.Deg2Rad, V3(0f, 0f, Mathf.Max(0f, v[KtUp]) + 0.5f * Mathf.Sin(now * 2.6f)));

        /// The giant, in place of the player's model.
        void BglFigure(Player p, V2 at, float alpha)
        {
            var b = BglOf(p);
            float now = b.Clock, since = now - b.Born, u = BglUnit * b.Size, calm = FxCalm ? 0.4f : 1f;
            float white = calm * Mathf.Max(0.45f * Mathf.Clamp01(1f - since / 0.2f), 0.3f * Mathf.Clamp01(1f - (now - b.CoatAt) / 0.12f));
            int mode = pvMode;
            if (MsThingBegin(FormThings + p.Id * 16 + 1, at, p.Aim, u, GolLit, 64f, (int)(now * 60f) & 0xfffff, alpha, white, Mathf.Min(0f, b.Now[KtUp]) * u))
            {
                if (BmAb("BloodGolem"))
                    BglPose(b, now);
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        void BglPose(BglBody b, float now)
        {
            var v = b.Now;
            var body = BglChest(v, now);
            float beat = 1f + 0.2f * Mathf.Max(0f, Mathf.Sin(now * 9f));
            BmHang("body", body);
            BmHang("head", body.Turn(V3(1f, 0f, 43f), -0.7f * v[KtLean] * Mathf.Deg2Rad, -0.55f * v[KtTwist] * Mathf.Deg2Rad, 0.05f * Mathf.Sin(now * 3.1f)), 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                int k = s > 0 ? KtHand : KtLeft;
                Vector3 from = body.At(V3(-0.5f, s * 21f, 35.5f)), hand = V3(v[k], v[k + 1], v[k + 2]);
                float back = s > 0 ? BglArm(b, now) : 1f;
                if (back < 0.99f)
                    hand = Vector3.Lerp(from, hand, Mathf.Lerp(0.45f, 1f, back));  // (the stump, and the arm pouring back out of it)
                if (back < 0.05f)
                    continue;
                AbReach("upper", "fore", 17f, 17f, from, hand - (hand - from).normalized * 3f, V3(-0.7f, s, 0.1f), s > 0, 1.55f, out BmBone end);
                BmHang("fist", end, 0f, 1.12f * Mathf.Clamp(back, 0.05f, 1.2f));
                float drip = Mathf.Repeat(now * 0.9f + s * 0.3f, 1f);
                BmHang("drop", BmAt(V3(hand.x - 3f, hand.y, Mathf.Max(1f, hand.z - 11f - drip * 12f))), 0f, 1.2f - 0.9f * drip);
            }
            bmHot = AbWhite.WithAlpha(0.6f * (beat - 1f) / 0.2f);
            BmHang("heart", new BmBone { O = body.At(V3(12.6f, 0f, 30.5f)), X = body.X, Y = body.Y, Z = body.Z }, 1f, beat);
            bmHot = default(Rgba);
        }

        /// How much of its right arm is there: gone as it throws the fist, and grown again by the time it hits with it.
        static float BglArm(BglBody b, float now)
        {
            float a = now - b.ThrowAt - Game.GolClotLeaves;
            if (a < 0f || a > 1.4f)
                return 1f;
            float back = VbSpring((a - 0.1f) / 0.36f);
            return b.PunchAt > b.ThrowAt && (b.No % 3 == 1 || Game.GolIsSlam(b.No)) ? Mathf.Max(back, VbS(now, b.PunchAt, b.PunchAt + BglLand(b.No))) : back;
        }

        // --- What it throws -------------------------------------------------------------------------------------------------------

        /// The thrown fist's way, `u` 0 to 1.
        static Vector3 BglFly(Effect fx, float u)
        {
            V2 d = fx.Pos2 - fx.Pos, f = d.IsZero ? new V2(1f, 0f) : d.Normalized();
            KtAxes(f.Angle, out f, out V2 s);
            V2 a = fx.Pos + f * Mathf.Min(BglLeaves.x, d.Length * 0.6f) + s * BglLeaves.y;
            return Vector3.Lerp(new Vector3(a.X, a.Y, BglLeaves.z), new Vector3(fx.Pos2.X, fx.Pos2.Y, 6f), u) + new Vector3(0f, 0f, 80f * Mathf.Clamp(d.Length / 300f, 0.3f, 1f) * Mathf.Sin(MathX.Pi * u));
        }

        static float BglFlown(float t) => Mathf.Clamp01((t - Game.GolClotLeaves) / (Game.GolClotFlight - Game.GolClotLeaves));

        /// Its fists in the air, over the arena (WorldRenderer.cs).
        void BglThings()
        {
            if (!Ef3D || !fxOn)
                return;
            foreach (var fx in FxOf(FxKind.GolemFx))
            {
                if (Game.GolFxKind(fx) != (int)Game.GolFxClot || fx.T < Game.GolClotLeaves || fx.T >= Game.GolClotFlight)
                    continue;
                float u = BglFlown(fx.T);
                Vector3 q = BglFly(fx, u), way = (BglFly(fx, Mathf.Min(1f, u + 0.03f)) - BglFly(fx, Mathf.Max(0f, u - 0.03f))).normalized;
                int mode = pvMode;
                PvFloor();
                if (MsThingBegin(FormThings + 0x200000 + ((int)(fx.Pos.X * 7f + fx.Pos2.Y * 3f) & 0xffff), VbXY(q), 0f, BglUnit, GolLit, 60f, (int)(fx.T * 120f), 1f, 0f, q.z))
                {
                    if (BmAb("BloodGolem"))
                    {
                        var f = BmBone.Along(Vector3.zero, new Vector3(way.x, way.y, way.z), V3(0f, 0f, 1f)).Turn(Vector3.zero, 0f, 0f, u * 9f);
                        BmHang("fist", f, 0f, 1.5f);
                        BmHang("fore", BmBone.Along(f.At(V3(-15f, 0f, 0f)), f.X, f.Z));
                    }
                    MsThingEnd();
                }
                pvMode = mode;
            }
        }

        // --- The blood ------------------------------------------------------------------------------------------------------------

        /// What's drawn next is laid out round `o`, x the way `aim`, `t` s into it.
        void BglFrame(V2 o, float aim, float t)
        {
            vbIn.O = o;
            KtAxes(aim, out vbIn.F, out vbIn.S);
            vbFar = 1f;
            vbT = t;
        }

        static float BglWay(Effect fx) => (fx.Pos2 - fx.Pos).IsZero ? 0f : (fx.Pos2 - fx.Pos).Angle;
        static Vector3 BglV(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static Vector3 BglRound(float g, float r, float z = 0f) => new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        /// How much of it there is to burst, by the coats it had left.
        static float BglLeft(Effect fx) => fx.Pos2.X < 0.5f ? 0.4f : 0.6f + 0.4f * Mathf.Clamp01(fx.Pos2.X / Game.GolCoatsMax);

        /// Under everyone (DrawArenaContents).
        void BglFloor()
        {
            if (!Pv3D)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!Game.GolOn(p))
                    continue;
                if (!fxOn)  // (Visual effects off: a plain pool, with its coats' marks)
                {
                    if (Game.GolStanding(p) && AbMade("BloodGolem"))
                    {
                        Circle(p.Disp, BglPool, VbFloorC, 32);
                        GolemCoatMarks(p.Disp, BglPool - 8f, p.GolCoats, 1f);
                    }
                    continue;
                }
                BglFrame(p.Disp, 0f, p.GolAge);
                float size = Game.GolStanding(p) ? BglOf(p).Size : 1f;
                VbPool(Vector3.zero, (BglPool + 3f * Mathf.Sin(p.GolAge * 2f)) * size, 0.1f, 999f);
                BglWhirl(p.Disp, BglRim * size * KnUp(p.GolAge / 1.2f), p.GolAge);
            }
            if (!fxOn)
                return;
            foreach (var fx in FxOf(FxKind.GolemFx))
            {
                int kind = Game.GolFxKind(fx);
                if (kind == (int)Game.GolFxSlam)
                {
                    BglFrame(fx.Pos, BglWay(fx), fx.T);
                    for (int i = 0; i < 3; i++)
                        VbPool(BglV(62f + 34f * i, 9f * Mathf.Sin(i * 2.1f)), 40f - 4f * i, 0.03f + 0.06f * i, 1.55f + 0.12f * i);
                    GrRing(VbXY(VbW(BglV(Game.GolSlamAhead, 0f))), Game.GolSlamRadius, fx.T);
                }
                else if (kind == (int)Game.GolFxCollapse)
                {
                    float k = BglLeft(fx);
                    BglFrame(fx.Pos, 0f, fx.T);
                    VbPool(Vector3.zero, 190f * k, 0.03f, Game.GolCollapseDur);
                    if (fx.Pos2.X > 0.5f)
                        GrRing(fx.Pos, Game.GolBurstRadius, fx.T);
                }
            }
            VbPlain();
        }

        /// The pool turning: bright lines wound in to it.
        void BglWhirl(V2 o, float r, float t)
        {
            if (r < 4f)
                return;
            for (int i = 0; i < 9; i++)
            {
                V2 was = o;
                for (int k = 0; k <= 9; k++)
                {
                    float u = k / 9f, g = i * MathX.Tau / 9f + 2.2f * u - t * 1.9f;
                    V2 q = o + V2.FromAngle(g) * (r * (0.98f - 0.66f * u));
                    if (k > 0)
                        Line(was, q, 0.8f + 3f * Mathf.Sin(MathX.Pi * u), (i % 3 == 0 ? VbHot : VbMid).WithAlpha(0.6f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u + 0.05f))));
                    was = q;
                }
            }
        }

        /// KtTrails: all of it, the world's pass (what covers), then the glow's (what shines).
        void BglDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!Game.GolOn(p))
                    continue;
                if (!Game.GolStanding(p))  // the blood drawn in under you
                {
                    BglFrame(p.Disp, 0f, p.GolAge);
                    VbDraw(BglV(0f, 0f, 8f), 120f, Mathf.Clamp01(p.GolAge / Game.GolGather), glow);
                    BglCoats(p, 1f, Mathf.Clamp((int)p.GolCoats, 0, Game.GolCoatsMax), glow);
                    continue;
                }
                var b = BglOf(p);
                BglCoats(p, b.Size, b.Coats, glow);
                if (!glow && b.No > 0 && b.Clock - b.PunchAt < 0.5f)  // what its fists drag with them
                {
                    BglFrame(p.Disp, p.Aim, b.Clock - b.PunchAt);
                    float land = BglLand(b.No), u = BglUnit * b.Size;
                    bool slam = Game.GolIsSlam(b.No);
                    for (int s = -1; s <= 1; s += 2)
                        if (slam || s > 0 == (b.No % 3 == 1))
                            BglSwing(BglClip(b.No), s, u, slam ? land - 0.1f : land - 0.07f, slam ? land : land + 0.07f, slam ? 9f : 19f);
                }
            }
            foreach (var fx in FxOf(FxKind.GolemFx))
                BglFx(fx, glow);
            VbPlain();
        }

        /// What a fist drags along from `a` to `b` s, before it gathers back into it.
        void BglSwing(KtClip c, int s, float u, float a, float b, float r)
        {
            int k = s > 0 ? KtHand : KtLeft;
            Vector3 from = V3(0f, s * 20f, 34f);
            BglWake(q =>
            {
                q = Mathf.Min(q, b);
                Vector3 m = V3(c.At(k, q, 0f), c.At(k + 1, q, 0f), c.At(k + 2, q, 0f));
                m = (m - (m - from).normalized * 2f) * u;
                m.z = Mathf.Max(3f, m.z);
                return m;
            }, vbT, a, 0.15f, r * (1f - VbS(vbT, b, b + 0.15f)));
        }

        /// Wet blood behind something that moves, along its way over the last `len` s (from `t0`): up to `r` px thick, drawn out to a thread behind and closing in on it in front, drops falling out of it.
        void BglWake(Func<float, Vector3> way, float t, float t0, float len, float r)
        {
            float from = Mathf.Max(t0, t - len);
            if (t - from < 0.01f || r < 1f || (way(t) - way(from)).sqrMagnitude < 16f)
                return;
            VbTube(u => way(Mathf.Lerp(from, t, u)), u => r * (0.06f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(MathX.Pi * Mathf.Pow(u, 1.9f))), 1.3f)) * (1f + 0.16f * Mathf.Sin(u * 21f - t * 30f)), 20, 10, VbDeep, VbMid, u => 0.15f + 0.5f * (1f - u));
            EfAir();
            for (int i = 0; i < 12; i++)
            {
                float u = VbRand(i + 3), age = (1f - u) * (t - from);
                Vector3 p = way(Mathf.Lerp(from, t, u)) + new Vector3(VbRand(i) - 0.5f, VbRand(i + 31) - 0.5f, VbRand(i + 57) - 0.5f) * (r * (0.9f + 9f * age)) - new Vector3(0f, 0f, 160f * age * age);
                VbBall(p, (1.6f + 2.6f * VbRand(i + 80)) * (0.5f + 0.5f * u), VbMid);
            }
            EfEnd();
        }

        /// Its coats: as many drops circling the pool's rim.
        void BglCoats(Player p, float size, int n, bool glow)
        {
            float now = KtClock;
            for (int i = 0; i < n; i++)
            {
                float g = -MathX.Pi / 2f + i * MathX.Tau / Game.GolCoatsMax + 0.35f * now;
                V2 c = p.Disp + V2.FromAngle(g) * (BglRim * size);
                float z = 9f + 3f * Mathf.Sin(now * 3f + i);
                EfBegin(c, z);
                if (glow)
                    EfPuff(c, z, 13f, VbGlowC.WithAlpha(0.35f));
                else
                {
                    EfBall(c, z, 5.6f, VbMid, 12);
                    EfStick(new Vector3(c.X, c.Y, z + 3f), new Vector3(c.X, c.Y, z + 12f), 6.4f, 0.3f, VbMid, VbMid);
                    EfBall(c + new V2(-1.2f, -1f), z + 2.4f, 1.7f, VbPale, 8);
                }
                EfEnd();
            }
        }

        /// What it puts in the arena, an effect at a time.
        void BglFx(Effect fx, bool glow)
        {
            int kind = Game.GolFxKind(fx), seed = (int)Mathf.Abs(fx.Pos.X * 3f + fx.Pos.Y * 7f) % 997;
            float t = fx.T, way = BglWay(fx);
            BglFrame(fx.Pos, way, t);
            switch (kind)
            {
                case (int)Game.GolFxRip:  // a stack torn off an enemy, into the pool
                    if (!glow)
                        ImStream(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), new Vector3(fx.Pos2.X, fx.Pos2.Y, 6f), t, seed, 6.5f, KnUp(t / 0.24f), 1f - VbS(t, Game.GolRipDur - 0.25f, Game.GolRipDur), 30f);
                    break;
                case (int)Game.GolFxForm:  // it comes up
                    VbCrown(Vector3.zero, 74f, 92f, 0f, glow);
                    VbCrown(Vector3.zero, 44f, 130f, 0.05f, glow);
                    BglFlash(BglV(0f, 0f, 20f), 80f, 0.01f, glow);
                    for (int i = 0; i < 9; i++)
                        BglJet(BglRound(i * MathX.Tau / 9f, 52f), BglRound(i * MathX.Tau / 9f, 40f), 70f + 40f * VbRand(i), 9f, 0.02f + 0.02f * (i % 4), 0.5f, glow);
                    break;
                case (int)Game.GolFxHook:
                case (int)Game.GolFxBack:
                {
                    float side = kind == (int)Game.GolFxHook ? -1f : 1f;  // which way it sweeps
                    for (int i = 0; i < 7; i++)
                    {
                        float g = side * (-0.85f + 0.28f * i);
                        BglJet(BglRound(g, 112f), BglRound(g, 30f) + BglV(0f, side * 26f), 46f + 26f * VbRand(i + seed), 8f, 0.018f * i, 0.42f, glow);
                    }
                    BglFlash(BglV(96f, 0f, 34f), 44f, 0f, glow);
                    if (!glow)
                        SvSpray(VbW(BglV(90f, 0f, 40f)), way + side * 0.8f, 1.1f, 230f, t, 22, seed, 3.6f);
                    break;
                }
                case (int)Game.GolFxSlam:  // both fists down, and the pool goes out as a wave, as far as the blow reaches
                {
                    float far = Game.GolSlamAhead + Game.GolSlamRadius;
                    Vector3 at = BglV(92f, 0f);
                    BglFlash(at + BglV(0f, 0f, 10f), 90f, 0f, glow);
                    VbCrown(at, 62f, 84f, 0f, glow);
                    if (!glow)
                    {
                        ImHit(VbW(at + BglV(0f, 0f, 14f)), 60f, t, seed);
                        SvSpray(VbW(at), way, 2.4f, 260f, t, 30, seed, 4.2f);
                    }
                    float v = Mathf.Clamp01((t - 0.02f) / 0.66f);
                    if (v > 0f && v < 1f)
                        VbTide(BglV(Mathf.Lerp(at.x - 20f, far - 6f, 1f - (1f - v) * (1f - v)), 0f), 86f * KnUp(v / 0.2f) * (1f - VbS(v, 0.62f, 1f)), 116f * KnUp(v / 0.3f), 0.25f + 0.9f * v, t, glow);
                    VbCrown(BglV(far - 6f, -46f), 28f, 38f, 0.48f, glow);
                    VbCrown(BglV(far, 40f), 28f, 38f, 0.52f, glow);
                    break;
                }
                case (int)Game.GolFxClot:  // its own fist, thrown
                    if (glow)
                        break;
                    VbPlain();
                    BglWake(q => BglFly(fx, BglFlown(q)), t, Game.GolClotLeaves, 0.2f, 17f * (1f - VbS(t, Game.GolClotFlight, Game.GolClotFlight + 0.12f)));
                    SvSpray(BglFly(fx, 0f), way + 0.2f, 1.6f, 150f, t - Game.GolClotLeaves, 18, seed, 3.6f);
                    break;
                case (int)Game.GolFxLand:  // ... and down
                    BglFrame(fx.Pos, 0f, t);
                    if (!glow)
                        SvBurst(fx.Pos, Game.GolClotRadius, t, seed, 0.8f);
                    VbCrown(Vector3.zero, 54f, 96f, 0f, glow);
                    BglFlash(BglV(0f, 0f, 14f), 70f, 0f, glow);
                    break;
                case (int)Game.GolFxShed:  // a hit that took a coat
                    BglFlash(BglV(26f, 0f, 70f), 26f, 0f, glow);
                    if (!glow)
                        SvSpray(VbW(BglV(26f, 0f, 70f)), way, 1.3f, 120f, t, 16, seed, 3.4f);
                    break;
                case (int)Game.GolFxCollapse:  // it lets go of itself
                {
                    float k = BglLeft(fx);
                    BglFrame(fx.Pos, 0f, t);
                    if (!glow && fx.Pos2.X > 0.5f)
                        ImBlast(fx.Pos, Game.GolBurstRadius, t, seed, 92f * k, 0.9f);
                    VbCrown(Vector3.zero, 96f * k, 130f * k, 0f, glow);
                    VbCrown(Vector3.zero, 160f * k, 70f * k, 0.08f, glow);
                    BglFlash(BglV(0f, 0f, 40f), 130f * k, 0f, glow);
                    if (!glow)
                        SvSpray(new Vector3(fx.Pos.X, fx.Pos.Y, 50f), 0f, MathX.Pi, 240f * k, t, 30, seed, 4f);
                    if (fx != bglEnded && t < 0.1f && !FxCalm && pwSalt == 0 && game.Me != null && Game.GolFxIs(fx, game.Me))
                    {
                        bglEnded = fx;
                        Rattle(14f * k, 0.26f);
                    }
                    break;
                }
            }
        }

        void BglFlash(Vector3 at, float r, float t, bool glow)
        {
            if (!FxCalm)
                VbFlash(at, r, t, glow);
        }

        void BglJet(Vector3 at, Vector3 lean, float h, float w, float t, float life, bool glow)
        {
            EfAir();
            VbGeyser(at, lean, h, w, t, life, glow);
            EfEnd();
        }
    }
}
