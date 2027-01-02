using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Air Cannon fired and charged, in the 3D view (rules: Core/AirCannon.cs; its blast: AirCannonLook.cs; its Alt: UndertowModel.cs).
    ///   - Charging (AcCharge): the cannon is hauled back to the hip as the body sinks and leans behind it, its vanes opening and its bell filling with light, air drawn in.
    ///   - The shot (AcSee, from FxKind.Repulse): the whole body drives the cannon forward, then it's thrown back, muzzle up, and brought down again; the fuller the
    ///     charge, the harder and the longer.
    /// The poses go on top of SoldierPose3D.cs's (SdTick); drawing only.
    public partial class ArenaApp
    {
        sealed class AcSeen { public float At = -99f, C; public float Draw, Clock = -9f; }  // its last shot (juiceClock) and that one's charge; how far it's charged, as drawn
        readonly Dictionary<int, AcSeen> acSeen = new Dictionary<int, AcSeen>();
        static readonly Rgba AcMint = new Rgba(0.62f, 1f, 0.81f);

        /// A blast's charge, from its colour's alpha (0.5 a tap, 1 full).
        static float AcPower(Effect fx) => Mathf.Clamp01(fx.Color.A * 2f - 1f);

        AcSeen AcOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!acSeen.TryGetValue(key, out var s))
                acSeen[key] = s = new AcSeen();
            return s;
        }

        /// A new FxKind.Repulse: the Air Cannon nearest to where it began has fired.
        void AcSee(Effect fx)
        {
            Player by = null;
            float near = 60f;
            foreach (var p in game.Players.Values)
            {
                float d = p.Pos.DistanceTo(fx.Pos);
                if (d < near && p.Weapon != null && p.Weapon.Id == WeaponId.AirCannon)
                {
                    near = d; by = p;
                }
            }
            if (by == null)
                return;
            var s = AcOf(by);
            s.At = juiceClock; s.C = AcPower(fx);
        }

        /// How far its Air Cannon is charged, 0 to 1, as drawn (let go, it falls back over a moment).
        float AcCharge(Player p)
        {
            if (PwLone || p.Weapon == null || p.Weapon.Id != WeaponId.AirCannon)
                return 0f;
            var s = AcOf(p);
            float now = KtClock, dt = now - s.Clock;
            if (dt == 0f)
                return s.Draw;
            float to = p.DrawT > 0f && !p.Downed ? game.BowCharge(p, p.DrawT) : 0f;
            s.Draw = dt < 0f || dt > 0.3f ? to : Mathf.MoveTowards(s.Draw, to, dt / (to > s.Draw ? 0.08f : 0.12f));
            s.Clock = now;
            return s.Draw;
        }

        /// How far the vanes round its bell are open, 0 to 1: with the charge, and blown wide by a shot.
        float AcVanes(Player p)
        {
            float c = AcCharge(p), t = PwLone ? 99f : juiceClock - AcOf(p).At;
            return t < 0f || t > 0.4f ? c : Mathf.Max(c, Mathf.Lerp(0.55f, 1f, AcOf(p).C) * (1f - GlSmooth(Mathf.Clamp01((t - 0.08f) / 0.32f))));
        }

        // --- The poses --------------------------------------------------------------------------------------------------------

        /// The cannon has no stock: it's held under the right arm, out far enough that the left hand gets to its grip past the chest.
        static SdPose AcAimed() => new SdPose { Twist = 0.5f, Lean = 0.06f, Crouch = 1.6f, Back = 0.6f, Nod = 0.05f, Tilt = 0.04f, Bob = 0.45f, On = 1f, R = new Vector3(13.5f, 7.5f, 23f) };

        static SdPose AcLowered(bool run, float t) => run
            ? new SdPose { Twist = 0.2f, Lean = 0.2f, Crouch = 0.4f, Nod = -0.04f, Bob = 1f, Sway = 1f, On = 1f, R = new Vector3(14.5f, 6f, 21f), Yaw = -0.45f, Pitch = 0.3f }
            : new SdPose { Twist = 0.32f, Lean = 0.02f, Crouch = 0.3f, Nod = 0.02f, Look = 0.5f * Mathf.Clamp(Mathf.Sin(t * MathX.Tau / 4f) * 1.6f, -1f, 1f), Bob = 1f, Sway = 1f, On = 1f, R = new Vector3(18f, 4.2f, 21f), Yaw = -0.35f, Pitch = -0.3f };

        static float AcRise(float t, float from, float to) => GlSmooth(Mathf.Clamp01((t - from) / (to - from)));

        /// Its charge and its last shot on top of the pose `q`.
        void AcMove(Player p, ref SdPose q)
        {
            float c = GlSmooth(AcCharge(p));
            if (c > 0f)  // hauled back, the body sinking and leaning behind it
            {
                q.R += new Vector3(-3.2f, 1.6f, -2.4f) * c;
                q.Pitch += 0.05f * c; q.Twist += 0.24f * c; q.Lean -= 0.1f * c; q.Crouch += 3.4f * c; q.Back += 2.4f * c; q.Nod += 0.1f * c;
            }
            var s = AcOf(p);
            float age = PwLone ? 99f : juiceClock - s.At, slow = Mathf.Lerp(1f, 1.45f, s.C), t = age / slow;
            if (t < 0f || t > 0.5f)
                return;
            float hard = Mathf.Lerp(0.8f, 1.7f, s.C);
            float drive = AcRise(t, 0f, 0.035f) * (1f - AcRise(t, 0.035f, 0.1f)), kick = AcRise(t, 0.035f, 0.1f) * (1f - AcRise(t, 0.14f, 0.5f));
            q.R += SdWay(q.Yaw, q.Pitch) * ((3.4f * drive - 3.6f * kick) * hard) + new Vector3(0f, 0f, 1.9f * kick * hard);
            q.Pitch += (0.36f * kick - 0.05f * drive) * hard;
            q.Twist += (0.2f * kick - 0.16f * drive) * hard; q.Lean += (0.13f * drive - 0.2f * kick) * hard;
            q.Back += (2.2f * kick - 1.2f * drive) * hard; q.Crouch += (1.5f * kick + 0.8f * drive) * hard; q.Nod += 0.1f * kick * hard;
        }

        // --- The charge's light ---------------------------------------------------------------------------------------------------

        /// Anyone's Air Cannon being charged: a ring that fills round you, and air drawn into the bell.
        void DrawAirCharge(Player p, float t)
        {
            if (p.Downed || p.DrawT <= 0f)
                return;
            float c = game.BowCharge(p, p.DrawT);
            if (c <= 0f)
                return;
            bool full = c >= 1f;
            PvFloor();
            IndRing(p.Disp, p.Def.BodyR + 21f, 2.5f, new Rgba(1f, 1f, 1f, 0.12f), full ? 4f : 2.5f, (full ? Rgba.Gold : AcMint).WithAlpha(0.85f), Mathf.Max(0.02f, c), 36);
            DrawBowFullPop(p);  // (a gold ring as it comes to full: GunBowLooks.cs)
            if (!fxOn || !Ef3D || !GunTipOf(p, 1, out V2 at, out float z))
                return;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            Rgba hot = AcMint.Mix(Rgba.White, 0.5f);
            int n = fxReduced ? 6 : 14;
            EfBegin(at, z);
            for (int i = 0; i < n; i++)
            {
                float v = Mathf.Repeat(t * (1.5f + 0.4f * Mathf.Abs(EfNoise(i * 7 + 1))) + i * 0.618f, 1f), ang = i * 2.4f + v * 2.2f, u = 1f - v * v, u1 = Mathf.Min(1f, u + 0.2f);
                float a = c * Mathf.Min(1f, v * 4f);
                EfStick(AcIn(at, z, dir, side, ang, u), AcIn(at, z, dir, side, ang - 0.25f, u1), 2f, 0.5f, hot.WithAlpha(0.75f * a), AcMint.WithAlpha(0f));
            }
            EfPuff(at, z, 9f + 13f * c, AcMint.WithAlpha(0.3f * c));
            EfPuff(at, z, 3f + 5f * c, (full ? Rgba.Gold.Mix(Rgba.White, 0.4f) : hot).WithAlpha(0.7f * c));
            EfEnd();
        }

        /// A spot on the way into the bell: `u` 1 far out, 0 in its mouth.
        static Vector3 AcIn(V2 at, float z, V2 dir, V2 side, float ang, float u)
        {
            float wide = 5f + 24f * u;
            V2 q = at + dir * (46f * u) + side * (wide * Mathf.Cos(ang));
            return EfV(q, Mathf.Max(1.5f, z + wide * 0.8f * Mathf.Sin(ang)));
        }
    }
}
