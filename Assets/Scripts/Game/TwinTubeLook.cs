using UnityEngine;

namespace Arena
{
    /// The Twin Rifle's launch tubes on its flat model (the view from above; the 3D view's are Views/Models/TwinRifleMoves.cs), and a thrown grenade in flight.
    ///   Loaded   a charge of Blowback in (a TwinBlasts rise): its tube's breech drops open, a shell slides in, it snaps shut with a spark and a green ring.
    ///   Blast    both rifles kick back and climb outward (OnTwinBlast; DpsGunPose), the breeches drop open and shut.
    ///   Grenade  nose first with a flickering flame off its tail (DrawRocketNade, for SoldierLooks.cs).
    public partial class ArenaApp
    {
        const float NadeKickTime = 0.2f, NadeSettle = 0.12f, NadeShellIn = 0.17f, NadeSnap = 0.2f;
        const float TwinBlastBlurPx = 3f, TwinBlastBlurTime = 0.14f;  // your own Blowback: the blur's offset each way and how long it fades
        static readonly Rgba NadeFlame = new Rgba(1f, 0.63f, 0.27f), NadeFlameCore = new Rgba(1f, 0.94f, 0.78f);

        // the pose the model reads: each gun's extra kick (back along the aim) and climb (turned outward), set by DpsGunPose
        float mNadeKick0, mNadeKick1, mNadeClimb0, mNadeClimb1;

        /// A gun's kick `age` seconds after its tube fired: 6 back and 0.17 rad outward, easing out over 0.2 s, then a small
        /// spring past rest.
        static void NadeKick(float age, out float kick, out float climb)
        {
            kick = climb = 0f;
            if (age < 0f || age >= NadeKickTime + NadeSettle)
                return;
            if (age < NadeKickTime)
            {
                float f = 1f - age / NadeKickTime;
                kick = 6f * f * f;
                climb = 0.17f * Mathf.Pow(f, 1.6f);
            }
            else
            {
                float k = Mathf.Sin(MathX.Pi * (age - NadeKickTime) / NadeSettle);
                kick = -1.2f * k;
                climb = -0.03f * k;
            }
        }

        /// How far the tube's breech is open (radians): after a launch (0.08 to 0.32 s) and while a shell goes in (0 to 0.2 s).
        float TubeOpen(DpsSeen s, int tube)
        {
            const float Open = 0.4f;
            float l = juiceClock - s.Launch[tube], r = juiceClock - s.Load[tube];
            if (l >= 0f && l < 0.32f)
                return l < 0.08f ? 0f : l < 0.14f ? Open * (l - 0.08f) / 0.06f : l < 0.28f ? Open : Open * (1f - (l - 0.28f) / 0.04f);
            if (r >= 0f && r < NadeSnap)
                return r < 0.06f ? Open * r / 0.06f : r < 0.18f ? Open : Open * (1f - (r - 0.18f) / 0.02f);
            return 0f;
        }

        /// A rectangle (x0,y0)-(x1,y1) of the gun's frame turned `open` about the tube's front (22, 4.6), its back end swinging out.
        void MTubeQuad(float open, float x0, float y0, float x1, float y1, Rgba c)
        {
            float cs = Mathf.Cos(-open), sn = Mathf.Sin(-open);
            float ax = x0 - 22f, bx = x1 - 22f, ay = y0 - 4.6f, by = y1 - 4.6f;
            MPoly(c, 22f + ax * cs - ay * sn, 4.6f + ax * sn + ay * cs, 22f + bx * cs - ay * sn, 4.6f + bx * sn + ay * cs,
                22f + bx * cs - by * sn, 4.6f + bx * sn + by * cs, 22f + ax * cs - by * sn, 4.6f + ax * sn + by * cs);
        }

        /// Blowback has just gone off (Juice's new-effects pass): both tubes kick, and your own holds, shakes and blurs the picture (LaunchBlur.cs).
        void OnTwinBlast(Effect fx)
        {
            int id = (int)fx.Pos2.X;
            var s = DpsOf(id);
            s.Launch[0] = s.Launch[1] = juiceClock;
            if (id != game.MyId || game.Me == null)
                return;
            Hold(0.07f, 0.2f);
            Shake(0.35f);
            ScreenBlur(V2.FromAngle(game.Me.Aim), TwinBlastBlurPx, TwinBlastBlurTime);
        }

        /// A Twin Rifle each frame: a tube that has just loaded drops its breech, takes a shell and snaps shut.
        void UpdateTwinTubes(Player p, DpsSeen s)
        {
            int mask = (Game.TwinTubeLoaded(p, 0) ? 1 : 0) | (Game.TwinTubeLoaded(p, 1) ? 2 : 0);
            if (s.Mask >= 0)
                for (int tube = 0; tube < 2; tube++)
                    if ((mask & ~s.Mask & (1 << tube)) != 0)
                    {
                        s.Load[tube] = juiceClock;
                        s.Snapped[tube] = false;
                    }
            s.Mask = mask;
            for (int tube = 0; tube < 2; tube++)
                if (!s.Snapped[tube] && juiceClock - s.Load[tube] >= NadeSnap)
                {
                    s.Snapped[tube] = true;
                    V2 at = GunMuzzleNow(p, tube, s.Mouth[tube].IsZero ? p.Disp : s.Mouth[tube]);
                    partZ = GunHeight(p, tube);
                    AddPart(new Part { Kind = PRing, Pos = at, Life = 0.35f, Max = 0.35f, Size = 15f, Col = TubeLit });
                    Sparks(at, NadeFlameCore, 4, 120f, 0.08f, 1.2f);
                    partZ = 0f;
                }
        }

        /// The grenade in flight, nose first, with its flame (SoldierLooks.cs DrawGrenadeFlight draws the landing ring first).
        void DrawRocketNade(Bullet b, float t)
        {
            V2 at = b.Pos, d = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized(), sd = d.Orthogonal();
            float r = b.Radius, fl = 7f + 5f * Mathf.Abs(Mathf.Sin(t * 47f + b.Id));
            V2 tail = at - d * (r * 0.8f);
            SetColor(NadeFlame.WithAlpha(0.85f));
            Tri(tail + sd * 2.6f, tail - sd * 2.6f, tail - d * fl);
            SetColor(NadeFlameCore);
            Tri(tail + sd * 1.2f, tail - sd * 1.2f, tail - d * (fl * 0.5f));
            if (ShotFlies("Grenade", b, ThrownFile))  // (the 3D view: Views/Models/ShotModels.cs)
            {
                ShotPart("Grenade", b, at, d.Angle, r * 0.19f, 0f, t * 9f, edge: MathX.Fmod(t, 0.15f) < 0.075f ? new Rgba(1f, 0.3f, 0.2f) : (Rgba?)null);
                return;
            }
            SetColor(NadeOlive);
            Quad(at + d * r + sd * (r * 0.55f), at + d * r - sd * (r * 0.55f), at - d * r - sd * (r * 0.55f), at - d * r + sd * (r * 0.55f));
            Circle(at + d * r, r * 0.55f, NadeOlive, 10);
            Line(at + sd * (r * 0.55f), at - sd * (r * 0.55f), 1.6f, new Rgba(0.17f, 0.2f, 0.12f));
            if (MathX.Fmod(t, 0.15f) < 0.075f)
                Circle(at + d * r, 2.2f, new Rgba(1f, 0.3f, 0.2f), 8);
        }
    }
}
