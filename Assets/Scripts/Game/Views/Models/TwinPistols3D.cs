using UnityEngine;

namespace Arena
{
    /// How the 3D Soldier handles its Twin Pistols (Docs/SoldierAnims3D.md): SdTick (SoldierPose3D.cs) with a gun in each hand. In the figure's units.
    ///   lowered   standing by: both at its hips, muzzles down, the head looking about, now and then a twirl of one; running: the arms pump (TpLowered)
    ///   up        crouched behind both; each shot throws its own arm back and up while the other punches out, the shoulders rolling with them (TpMoves)
    ///   lasers    both arms out, turned in to where the beams meet, kicking together (TpAimed)
    ///   after     a fight, standing: both twirled as they come down; in a dodge: tucked in to the chest; a cast: the left one on the hip, its hand free
    /// Drawing only: rounds leave the barrels of TpAimed, wherever the arms are.
    public partial class ArenaApp
    {
        float sdSpinR, sdSpinL;  // how far round each pistol is in its twirl (radians, muzzle down first)

        const float TpSpinTime = 0.5f, TpSpinEvery = 5f;

        /// Both guns up; with Laser Sights on (`turn`: turned in to the beams' meeting) further out and lower behind them.
        static SdPose TpAimed(Player p, float turn)
        {
            bool laser = p.TpLaserT > 0f;
            float x = laser ? 26f : 21.5f, y = 12.5f, z = laser ? 31f : 29.5f;
            return new SdPose
            {
                Lean = laser ? 0.2f : 0.14f, Crouch = laser ? 4f : 2.8f, Back = laser ? 2f : 1.2f, Nod = laser ? 0.1f : 0.04f, Head = new Vector3(1f, 0f, -0.8f), Bob = 0.45f,
                R = new Vector3(x, y, z), L = new Vector3(x, -y, z), Yaw = -turn, YawL = turn,
            };
        }

        /// Nothing to shoot: at its hips, or out to its sides on the run.
        static SdPose TpLowered(bool run, float t)
        {
            if (run)
                return new SdPose { Lean = 0.24f, Crouch = 1f, R = new Vector3(7f, 13f, 22f), L = new Vector3(7f, -13f, 22f), Pitch = -0.35f, PitchL = -0.35f, Yaw = 0.1f, YawL = -0.1f, Bob = 1f, Sway = 1f };
            float scan = Mathf.Sin(t * MathX.Tau / 4.6f), rest = Mathf.Sin(t * MathX.Tau / 2.3f);
            return new SdPose
            {
                Twist = 0.08f * scan, Lean = 0.02f, Crouch = 0.5f, Look = 0.45f * Mathf.Clamp(scan * 1.6f, -1f, 1f), Bob = 1f, Sway = 0.6f,
                R = new Vector3(8f, 13f, 18f + 0.4f * rest), L = new Vector3(8f, -13f, 18f + 0.4f * rest), Pitch = -0.8f, PitchL = -0.8f, Yaw = 0.12f, YawL = -0.12f,
            };
        }

        /// How far back a gun is `age` s after its shot, 0 to 1.
        static float TpKickOf(float age) => age < 0f || age > 0.6f ? 0f : age < 0.025f ? age / 0.025f : Mathf.Exp(-(age - 0.025f) * 10f);

        /// What the arms do over the pose: the kicks, the pumping, the twirls, the roll, the left hand freed for a cast (`act` s into it; under 0: none).
        void TpMoves(Player p, SdBody b, ref SdPose q, bool up, bool run, float act)
        {
            if (act >= 0f)
            {
                float len = b.Move != null ? b.Move.Time : b.Call ? SdCallTime : SdThrowTime;
                sdAway = GlSmooth(Mathf.Clamp01(Mathf.Min(act / 0.05f, (len - act) / 0.16f)));
            }
            var seen = PwLone || !tpSeen.TryGetValue(p.Id, out var s) ? null : s;
            float kR = seen == null ? 0f : TpKickOf(juiceClock - seen.R), kL = seen == null ? 0f : TpKickOf(juiceClock - seen.L), d = kR - kL, both = Mathf.Min(kR, kL);
            if (kR > 0f || kL > 0f)
            {
                bool two = act < 0f;
                q.R += SdWay(q.Yaw, q.Pitch) * (-6.5f * kR + (two ? 3f * kL * (1f - kR) : 0f)) + new Vector3(0f, 0f, 2.8f * kR);
                q.Pitch += 0.5f * kR;
                if (two)
                {
                    q.L += SdWay(q.YawL, q.PitchL) * (-6.5f * kL + 3f * kR * (1f - kL)) + new Vector3(0f, 0f, 2.8f * kL);
                    q.PitchL += 0.5f * kL;
                }
                q.Twist += 0.3f * d; q.Tilt += 0.05f * d; q.Lean -= 0.16f * both; q.Back += 0.6f * Mathf.Max(kR, kL) + 1.8f * both; q.Crouch += 0.5f * Mathf.Max(kR, kL) + both;
            }

            // twirls: both as they come down after a fight, one now and then standing by
            bool idle = !up && !run && act < 0f;
            if (idle && b.WasUp)
            {
                b.SpinAt = KtClock + 0.06f; b.Spins = 3;
            }
            else if (idle && KtClock - b.SpinAt > TpSpinEvery)
            {
                b.Spins = b.SpinAt < 0f || b.Spins != 1 ? 1 : 2; b.SpinAt = KtClock;
            }
            else if (!idle)
                b.SpinAt = Mathf.Min(b.SpinAt, KtClock - TpSpinTime);  // (cut short)
            b.WasUp = up;
            float k = (KtClock - b.SpinAt) / TpSpinTime;
            if (k > 0f && k < 1f)
            {
                float round = -MathX.Tau * GlSmooth(k), lift = 4f * Mathf.Sin(MathX.Pi * k);
                if ((b.Spins & 1) != 0) { sdSpinR = round; q.R += new Vector3(0.6f * lift, 0f, lift); }
                if ((b.Spins & 2) != 0) { sdSpinL = round; q.L += new Vector3(0.6f * lift, 0f, lift); }
            }

            float tuck = DodgeTuck(p);
            if (tuck > 0f)
            {
                var r = SdShoulder(q, Mathf.Min((int)p.Role, 2), 1); var l = SdShoulder(q, Mathf.Min((int)p.Role, 2), -1);
                q.R = Vector3.Lerp(q.R, r + new Vector3(9f, -5f, -5f), tuck); q.L = Vector3.Lerp(q.L, l + new Vector3(9f, 5f, -8f), tuck);
                q.Yaw = Mathf.Lerp(q.Yaw, -0.7f, tuck); q.YawL = Mathf.Lerp(q.YawL, 0.7f, tuck); q.Pitch = Mathf.Lerp(q.Pitch, 0.8f, tuck); q.PitchL = Mathf.Lerp(q.PitchL, 0.8f, tuck);
            }
        }
    }
}
