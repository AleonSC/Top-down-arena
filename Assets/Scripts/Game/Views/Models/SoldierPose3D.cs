using UnityEngine;

namespace Arena
{
    /// MOCKUPS, all off in the game (Docs/SoldierAnims3D.md): how the Soldier carries itself and its gun in the 3D view, for the owner to pick from.
    /// Each sd... switch is a moment, 0 today's, set by Tools/Preview/soldier.sh. A pose (SdPose) is the gun's place and lie, the free hand and the
    /// body round them, in the figure's units (x ahead, y to its right, z off the floor), eased from one to the next (SdTick).
    /// Drawing only: rounds still leave the barrel of the aimed pose (S3MarkTips), whatever the gun is doing.
    public partial class ArenaApp
    {
#pragma warning disable 0649, 0414  // Tools/Preview sets them
        static int sdReady, sdRun, sdAim, sdKick, sdGait, sdSide, sdTwin, sdLoad, sdAct;
        static float sdActAt = -9f;  // the last throw or call (juiceClock)
#pragma warning restore 0649, 0414
        static bool SdOn => sdReady + sdRun + sdAim + sdKick + sdGait + sdSide + sdTwin + sdLoad + sdAct > 0;

        struct SdPose
        {
            public Vector3 R, L, Head, Elbow;          // the gun's grip; the left hand when it's free; the head, moved; the way its left elbow points (zero: down and out)
            public float Yaw, Pitch, On;               // the gun: turned to its right, its muzzle up; how far the left hand is on it
            public float Twist, Lean, Crouch, Back;    // the chest turned (left shoulder ahead), bent forward; the hips lower, further back
            public float Nod, Tilt, Look;              // the head down, on its right shoulder, turned to its right
            public float Sway, Bob;                    // how much the gun goes with the running body; how much of its bob the body keeps

            public static SdPose Lerp(SdPose a, SdPose b, float k) => new SdPose
            {
                R = Vector3.Lerp(a.R, b.R, k), L = Vector3.Lerp(a.L, b.L, k), Head = Vector3.Lerp(a.Head, b.Head, k), Elbow = b.Elbow,
                Yaw = Mathf.Lerp(a.Yaw, b.Yaw, k), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, k), On = Mathf.Lerp(a.On, b.On, k),
                Twist = Mathf.Lerp(a.Twist, b.Twist, k), Lean = Mathf.Lerp(a.Lean, b.Lean, k), Crouch = Mathf.Lerp(a.Crouch, b.Crouch, k), Back = Mathf.Lerp(a.Back, b.Back, k),
                Nod = Mathf.Lerp(a.Nod, b.Nod, k), Tilt = Mathf.Lerp(a.Tilt, b.Tilt, k), Look = Mathf.Lerp(a.Look, b.Look, k), Sway = Mathf.Lerp(a.Sway, b.Sway, k), Bob = Mathf.Lerp(a.Bob, b.Bob, k),
            };
        }

        sealed class SdBody { public SdPose Now; public float Clock = -9f; }
        readonly System.Collections.Generic.Dictionary<int, SdBody> sdBodies = new System.Collections.Generic.Dictionary<int, SdBody>();
        SdPose sdPose;      // the one being drawn
        bool sdOn, sdGun;   // the figure being drawn has one; its gun lies as the pose says
        float sdOpen;       // loading: the Double Barrel's barrels, broken open (radians); how far the Grenade Launcher's drum is out
        float sdPitchL;     // the left pistol's muzzle up
        Vector3 gU = Vector3.forward;  // the gun's frame: its up

        const float SdK = M3Scale / MsHeroU;  // the guns' units in the figure's

        /// How far a gun's butt is behind its grip (its own units); under 7 it has none to shoulder.
        static float SdStock(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Scattergun: return 12.6f;
                case WeaponId.DoubleBarrel: case WeaponId.GrenadeLauncher: return 12.8f;
                case WeaponId.RiotRepeater: return 11.2f;
                case WeaponId.Railgun: return 11.2f;
                case WeaponId.BurstSmg: return 8.6f;
            }
            return 0f;
        }

        static Vector3 SdWay(float yaw, float pitch) => new Vector3(Mathf.Cos(yaw) * Mathf.Cos(pitch), Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch));

        /// A shoulder (1 right, -1 left) of a body posed like that.
        static Vector3 SdShoulder(SdPose q, int role, int s)
        {
            float wide = 10.4f * HeroWide[role], up = 13f;
            return new Vector3(-Mathf.Sin(q.Twist) * s * wide + Mathf.Sin(q.Lean * 1.35f) * up - q.Back, Mathf.Cos(q.Twist) * s * wide, 18.5f + Mathf.Cos(q.Lean * 1.35f) * up - q.Crouch);
        }

        /// The pose with its gun's butt in the right shoulder, `by` from its joint.
        static SdPose SdShouldered(SdPose q, WeaponId id, int role, Vector3 by)
        {
            q.R = SdShoulder(q, role, 1) + by + SdWay(q.Yaw, q.Pitch) * (SdStock(id) * SdK);
            q.On = 1f;
            return q;
        }

        /// When it last fired (juiceClock), whatever the gun.
        float SdShotAt(Player p)
        {
            float at = -99f;
            if (tankSeen.TryGetValue(p.Id, out var a)) at = Mathf.Max(at, a.T);
            if (dpsSeen.TryGetValue(p.Id, out var b)) at = Mathf.Max(at, Mathf.Max(b.T, Mathf.Max(b.Bar[0], b.Bar[1])));
            if (gunSeen.TryGetValue(p.Id, out var c)) at = Mathf.Max(at, c.T);
            if (tpSeen.TryGetValue(p.Id, out var d)) at = Mathf.Max(at, Mathf.Max(d.L, d.R));
            if (p.Weapon.Id == WeaponId.GrenadeLauncher) at = Mathf.Max(at, GlOf(p.Id).ShotAt);
            return at;
        }

        /// Where along its reload it is, 0 to 1; -1: it isn't.
        static float SdLoadAt(Player p)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.GrenadeLauncher: return GlReloadAt(p);
                case WeaponId.DoubleBarrel: { float t = DbReloadAt(p); return t < 0f ? -1f : Mathf.Clamp01(t / Game.DbReloadTime); }
            }
            return -1f;
        }

        /// How hard its gun kicks.
        float SdHard(Player p)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.Scattergun: case WeaponId.FlakCannon: return 1f;
                case WeaponId.DoubleBarrel: return 1.15f;
                case WeaponId.Railgun: return 0.5f + 0.8f * mRailShotC;
                case WeaponId.Revolver: return 0.9f;
                case WeaponId.GrenadeLauncher: return 0.7f;
                case WeaponId.RiotRepeater: return 0.34f;
                case WeaponId.TwinPistols: return 0.4f;
            }
            return 0.2f;
        }

        // --- The poses ----------------------------------------------------------------------------------------------------

        /// Aiming: 1 the rifleman (side on, cheek on the stock), 2 the combat crouch (square, low, leaning in).
        static SdPose SdAimed(WeaponId id, int role, int look)
        {
            var q = look == 2 ? new SdPose { Twist = 0.24f, Lean = 0.27f, Crouch = 5f, Back = 2.6f, Nod = -0.02f, Tilt = 0.12f, Head = new Vector3(1.4f, 1.6f, -2.6f) }
                              : new SdPose { Twist = 0.66f, Lean = 0.04f, Crouch = 0.8f, Back = 0.6f, Nod = 0.12f, Tilt = 0.2f, Head = new Vector3(1.6f, 2.4f, -1.8f) };
            q.Bob = 0.45f;
            if (SdStock(id) > 0f)
                return SdShouldered(q, id, role, look == 2 ? new Vector3(1.6f, -2.4f, -1.2f) : new Vector3(3.4f, -1.4f, -1.2f));
            // (a cannon: under the arm, on the hip, the legs wide)
            q.Twist = 0.55f; q.Tilt = 0.04f; q.Nod = 0.05f; q.Head = Vector3.zero;
            q.R = new Vector3(7f, 13.5f, 21.5f - q.Crouch * 0.6f); q.On = 1f;
            return q;
        }

        /// Standing by: 1 low ready (the stock still in the shoulder, the muzzle at the floor ahead), 2 patrol (the gun slung low across the body).
        static SdPose SdReadied(WeaponId id, int role, int look, float t)
        {
            float scan = Mathf.Sin(t * MathX.Tau / 4f), rest = Mathf.Sin(t * MathX.Tau / 2f);
            if (look == 2)
            {
                var q = new SdPose { Twist = 0.12f, Lean = 0.02f, Crouch = 0.3f, Nod = 0.02f, Look = 0.5f * Mathf.Clamp(scan * 1.6f, -1f, 1f), Bob = 1f, Sway = 1f, Yaw = -0.92f, Pitch = -0.62f + 0.02f * rest };
                if (SdStock(id) > 0f)
                    return SdShouldered(q, id, role, new Vector3(5.6f, -1.5f, -0.6f));
                q.R = new Vector3(8f, 12f, 20f); q.On = 1f; q.Yaw = -0.5f; q.Pitch = -0.4f;
                return q;
            }
            var r = new SdPose { Twist = 0.45f, Lean = 0.06f, Crouch = 1.2f, Nod = 0.02f, Look = 0.32f * Mathf.Clamp(scan * 1.6f, -1f, 1f), Bob = 1f, Sway = 0.8f, Yaw = -0.16f, Pitch = -0.6f + 0.02f * rest };
            if (SdStock(id) > 0f)
                return SdShouldered(r, id, role, new Vector3(4.4f, -1.4f, -0.6f));
            r.R = new Vector3(8f, 13f, 19.5f); r.On = 1f; r.Yaw = -0.1f; r.Pitch = -0.35f;
            return r;
        }

        /// Running with nothing to shoot: 1 port arms (across the chest, the muzzle up past its left shoulder), 2 the low sprint (bent over it).
        static SdPose SdRunning(WeaponId id, int role, int look)
        {
            if (look == 2)
            {
                var q = new SdPose { Twist = 0.1f, Lean = 0.34f, Crouch = 2.6f, Back = 1.5f, Nod = -0.12f, Bob = 1f, Sway = 1f, Yaw = -0.95f, Pitch = -0.42f };
                if (SdStock(id) > 0f)
                    return SdShouldered(q, id, role, new Vector3(3.6f, -0.6f, -3f));
                q.R = new Vector3(10f, 12f, 18f); q.On = 1f; q.Yaw = -0.6f; q.Pitch = -0.3f;
                return q;
            }
            var r = new SdPose { Twist = 0.05f, Lean = 0.2f, Crouch = 0.4f, Nod = -0.04f, Bob = 1f, Sway = 1f, On = 1f, R = new Vector3(12.5f, 8f, 19.5f), Yaw = -1.12f, Pitch = 0.72f };
            if (SdStock(id) <= 0f)
            {
                r.R = new Vector3(8f, 11f, 20f); r.Yaw = -0.7f; r.Pitch = 0.5f;
            }
            return r;
        }

        /// The Revolver: 1 in both hands, 2 the duellist (its side to them, the arm straight, the other hand behind it). `up`: 0 lowered, 1 aimed.
        static SdPose SdRevolver(int look, bool up, bool run)
        {
            if (look == 2)
                return up ? new SdPose { Twist = -1.05f, Lean = 0.02f, Crouch = 0.6f, Nod = 0.02f, Tilt = 0.02f, R = new Vector3(34f, 3.5f, 33f), L = new Vector3(-9f, -5f, 19f), Bob = 0.5f }
                    : run ? new SdPose { Twist = -0.15f, Lean = 0.2f, R = new Vector3(7f, 12f, 31f), Pitch = 1.15f, L = new Vector3(9f, -9f, 23f), Bob = 1f, Sway = 1f }
                    : new SdPose { Twist = -0.45f, R = new Vector3(7f, 12.5f, 16.5f), Pitch = -0.95f, L = new Vector3(-8f, -6f, 19f), Bob = 1f, Sway = 0.6f };
            return up ? new SdPose { Twist = 0.12f, Lean = 0.12f, Crouch = 2f, Nod = 0.06f, R = new Vector3(20.5f, 1f, 32f), L = new Vector3(20f, -1.8f, 29.4f), Bob = 0.5f }
                : run ? new SdPose { Twist = 0.05f, Lean = 0.22f, R = new Vector3(11f, 6f, 29f), Yaw = -0.3f, Pitch = 1f, L = new Vector3(11f, 2.4f, 26.4f), Bob = 1f, Sway = 1f }
                : new SdPose { Twist = 0.1f, Lean = 0.04f, Crouch = 1f, R = new Vector3(15f, 2f, 21.5f), Pitch = -0.75f, L = new Vector3(14f, -1.4f, 20f), Bob = 1f, Sway = 0.6f };
        }

        /// The Twin Pistols, a place for each: 1 close and low (elbows bent, crouched), 2 punched out in turn (side on, one ahead of the other).
        static SdPose SdPistols(int look, bool up, bool run, float firedR, float firedL, float y)
        {
            if (!up)
                return run ? new SdPose { Lean = 0.26f, Crouch = 1f, R = new Vector3(6f, 12.5f, 25f), L = new Vector3(6f, -12.5f, 25f), Pitch = -0.5f, Bob = 1f, Sway = 1f }
                    : new SdPose { Lean = 0.04f, Crouch = 1f, R = new Vector3(9f, 11f, 18.5f), L = new Vector3(9f, -11f, 18.5f), Pitch = -0.75f, Bob = 1f, Sway = 0.5f };
            if (look == 2)
            {
                float r = Mathf.Exp(-9f * firedR), l = Mathf.Exp(-9f * firedL), d = Mathf.Clamp(l - r, -1f, 1f);  // (the arm that just fired is back, the other out)
                return new SdPose { Twist = -0.6f * d, Lean = 0.12f, Crouch = 2.6f, Back = 1f, R = new Vector3(18.5f + 7f * d, y * 0.8f, 30f), L = new Vector3(18.5f - 7f * d, -y * 0.8f, 30f), Bob = 0.5f };
            }
            return new SdPose { Lean = 0.2f, Crouch = 3.4f, Back = 1.6f, Nod = -0.02f, Head = new Vector3(1f, 0f, -1f), R = new Vector3(15.5f, y * 0.72f, 27f), L = new Vector3(15.5f, -y * 0.72f, 27f), Bob = 0.45f };
        }

        /// The Twin Rifle's own hands, its guns on their mechanical arms: 1 on a control grip each, 2 on its straps.
        static SdPose SdMounted(int look, bool up, bool run)
        {
            var q = up ? new SdPose { Lean = 0.12f, Crouch = 3.2f, Back = 1.6f, Bob = 0.5f } : run ? new SdPose { Lean = 0.26f, Crouch = 1f, Bob = 1f, Sway = 1f } : new SdPose { Lean = 0.02f, Crouch = 0.6f, Bob = 1f, Sway = 0.6f };
            float lift = up ? 2f : 0f;
            if (look == 2) { q.R = new Vector3(8.6f, 5.6f, 27.5f); q.L = new Vector3(8.6f, -5.6f, 27.5f); }
            else { q.R = new Vector3(14f, 8f, 21f + lift); q.L = new Vector3(14f, -8f, 21f + lift); }
            return q;
        }

        /// A hand's way through its places at their times (0 to 1).
        static Vector3 SdPath(float k, float[] at, Vector3[] to)
        {
            for (int i = 1; i < at.Length; i++)
                if (k < at[i])
                    return Vector3.Lerp(to[i - 1], to[i], GlSmooth((k - at[i - 1]) / (at[i] - at[i - 1])));
            return to[to.Length - 1];
        }
        static readonly float[] SdLoadTimes = { 0f, 0.2f, 0.4f, 0.62f, 0.8f, 1f };
        static readonly float[] SdThrowTimes = { 0f, 0.16f, 0.36f, 0.5f, 0.7f, 1f };

        /// Loading (`k` 0 to 1): 1 eyes on it (the gun tucked in low, the head down), 2 eyes up (the muzzle by the helmet).
        static SdPose SdLoading(SdPose from, WeaponId id, int look, float k)
        {
            var q = look == 2 ? new SdPose { Twist = 0.3f, Lean = 0.04f, Crouch = 1.8f, R = new Vector3(12.5f, 7.5f, 27f), Yaw = -0.35f, Pitch = 0.62f, Bob = 0.7f, Sway = 0.4f }
                              : new SdPose { Twist = 0.28f, Lean = 0.12f, Crouch = 2f, Nod = 0.42f, Look = -0.1f, R = new Vector3(11f, 8.5f, 22f), Yaw = -0.4f, Pitch = 0.02f, Bob = 0.7f, Sway = 0.4f };
            Vector3 way = SdWay(q.Yaw, q.Pitch), fore = q.R + way * 14f, breech = q.R + way * 6f + new Vector3(0f, -1.5f, 5f), pouch = new Vector3(4.5f, -9f, 17f);
            q.L = SdPath(k, SdLoadTimes, new[] { fore, fore + new Vector3(0f, 0f, -3f), pouch, breech, breech + new Vector3(0f, 0f, -1f), fore });
            q.On = 1f - Mathf.Clamp01(Mathf.Min((k - 0.02f) / 0.12f, (0.98f - k) / 0.12f));
            return q;
        }

        // --- Each frame ----------------------------------------------------------------------------------------------------

        /// The pose of the Soldier about to be drawn; false: today's. `y`: how far out its rounds have each pistol; `aimed`: the pose its rounds leave from.
        bool SdTick(Player p, WeaponId id, int role, float t, float y, out SdPose aimed)
        {
            aimed = default(SdPose);
            bool two = SdStock(id) > 0f || id == WeaponId.FlakCannon || id == WeaponId.RepulsionCannon, rev = id == WeaponId.Revolver, pist = id == WeaponId.TwinPistols, mech = id == WeaponId.TwinRifle || id == WeaponId.TwinRifleAuto;
            if (!SdOn || !HeroBlender || !(two && sdAim > 0 || (rev || pist) && sdSide > 0 || mech && sdTwin > 0))
                return false;
            float shot = juiceClock - SdShotAt(p), load = SdLoadAt(p), act = juiceClock - sdActAt;
            var walk = WalkOf(p);
            bool up = shot < 0.7f || p.DrawT > 0f, run = walk != null && walk.Going > 0.5f;
            float fr = pist ? TpOf(p.Id).R : 0f, fl = pist ? TpOf(p.Id).L : 0f;
            aimed = rev ? SdRevolver(sdSide, true, false) : pist ? SdPistols(sdSide, true, false, 9f, 9f, y) : mech ? SdMounted(sdTwin, true, false) : SdAimed(id, role, sdAim);
            SdPose to = up ? pist ? SdPistols(sdSide, true, false, juiceClock - fr, juiceClock - fl, y) : aimed
                : rev ? SdRevolver(sdSide, false, run) : pist ? SdPistols(sdSide, false, run, 9f, 9f, y) : mech ? SdMounted(sdTwin, false, run)
                : run ? sdRun > 0 ? SdRunning(id, role, sdRun) : aimed : sdReady > 0 ? SdReadied(id, role, sdReady, t) : aimed;
            if (two && load >= 0f && sdLoad > 0)
                to = SdLoading(aimed, id, sdLoad, load);
            bool acting = sdAct > 0 && act >= 0f && act < (sdAct == 1 ? 0.6f : 1.1f);
            if (acting)
                to = SdActing(to, id, role, act);

            if (!sdBodies.TryGetValue(p.Id, out var b))
                sdBodies[p.Id] = b = new SdBody();
            float dt = juiceClock - b.Clock;
            if (dt > 0.3f || dt < 0f)
                b.Now = to;
            else
                b.Now = SdPose.Lerp(b.Now, to, 1f - Mathf.Exp(-dt * (acting ? 34f : up ? 30f : load >= 0f ? 18f : 10f)));
            b.Clock = juiceClock;

            var q = b.Now;
            // with the running body: up and down, side to side, its shoulders against its hips
            if (walk != null && q.Sway > 0f)
            {
                float amt = Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef) * q.Sway, s = walk.Swing * amt, z = (walk.Rise * 2.4f - 0.7f) * amt;
                q.R += new Vector3(0.8f * s, 1.5f * s, z); q.L += new Vector3(-0.8f * s, 1.5f * s, z);
                q.Yaw += 0.09f * s; q.Pitch += 0.06f * (walk.Rise - 0.5f) * amt;
                if (!two && !up)
                {
                    q.R.x -= 5f * s * (rev && sdSide == 1 ? 0f : 1f); q.L.x += 5f * s * (rev && sdSide == 1 ? 0f : 1f);  // (the arms pump)
                }
            }
            // the kick: 1 the shoulder takes it, 2 all of it does; the gun turns about its butt
            float tip = 0f, stock = SdStock(id) * SdK;
            sdPitchL = q.Pitch;
            if (id == WeaponId.GrenadeLauncher && load < 0f && up) tip += GlTiltUp(p) * (sdKick == 0 ? 1f : 0.6f);
            if (id == WeaponId.Railgun && sdKick == 0) tip += Mathf.Atan2(mRailClimb, 1f);
            if (sdKick > 0 && shot >= 0f && shot < 1f && !mech)
            {
                float hard = SdHard(p), k = (shot < 0.025f ? shot / 0.025f : Mathf.Exp(-(shot - 0.025f) * (sdKick == 2 ? 7.5f : 13f))) * hard, big = sdKick == 2 ? 1f : 0.42f;
                bool left = pist && fl > fr;
                Vector3 back = SdWay(q.Yaw, q.Pitch) * (-4.2f * k * (0.5f + 0.5f * big));
                if (left) q.L += back + new Vector3(0f, 0f, 2.2f * k * big); else q.R += back + new Vector3(0f, 0f, stock > 0f ? 0f : 2.2f * k * big);
                if (rev && sdSide == 1) q.L += back + new Vector3(0f, 0f, 2.2f * k * big);
                if (left) sdPitchL += 0.3f * k * big; else tip += (pist ? 0.3f : rev ? 0.5f : 0.34f) * k * big;
                q.Twist += (left ? -0.3f : 0.3f) * k * big; q.Lean -= 0.26f * k * big; q.Back += 3f * k * big; q.Crouch += 1.6f * k * big; q.Nod += 0.12f * k * big;
            }
            if (tip != 0f)
            {
                q.R += (SdWay(q.Yaw, q.Pitch + tip) - SdWay(q.Yaw, q.Pitch)) * stock;
                q.Pitch += tip;
            }
            sdOpen = load < 0f || sdLoad == 0 ? 0f : id == WeaponId.DoubleBarrel ? 0.62f * DbOpenOf(DbReloadAt(p)) : id == WeaponId.GrenadeLauncher ? Mathf.Clamp01(Mathf.Min((load - 0.12f) / 0.12f, (0.86f - load) / 0.1f)) : 0f;
            sdPose = q;
            return true;
        }

        /// 1 a grenade thrown overarm with the left hand, 2 a call on the radio at its ear.
        static SdPose SdActing(SdPose to, WeaponId id, int role, float t)
        {
            var q = SdReadied(id, role, 1, 0f);
            q.On = 0f; q.Look = 0f;
            if (sdAct == 2)
            {
                q.Twist = 0.2f; q.Nod = 0.14f; q.Tilt = -0.16f; q.Lean = 0.05f; q.Crouch = 1.8f;
                q.L = new Vector3(2.4f, -8.2f, 41f);
                q = SdRegrip(q, id, role);
                return q;
            }
            float k = t / 0.6f;
            q.Twist = k < 0.16f ? -0.55f : k < 0.36f ? Mathf.Lerp(-0.55f, 0.75f, GlSmooth((k - 0.16f) / 0.2f)) : 0.75f;
            q.Lean = k < 0.16f ? -0.12f : 0.24f; q.Crouch = 2.2f;
            q.L = SdPath(k, SdThrowTimes, new[] { new Vector3(-3f, -12f, 34f), new Vector3(-8f, -11f, 41f), new Vector3(16f, -7f, 42f), new Vector3(21f, -1f, 30f), new Vector3(15f, 3f, 20f), new Vector3(14f, -1f, 22f) });
            return SdRegrip(q, id, role);
        }

        /// The gun in the right hand alone, low at its side.
        static SdPose SdRegrip(SdPose q, WeaponId id, int role)
        {
            q.R = SdShoulder(q, role, 1) + new Vector3(7f, 1f, -12f);
            q.Yaw = 0.05f; q.Pitch = -0.5f; q.On = 0f;
            return q;
        }

        /// A gun's frame at `grip` (its own units), lying as the pose has it.
        void SdFrame(Vector3 grip, float yaw, float pitch)
        {
            gO = grip;
            gF = SdWay(yaw, pitch);
            gS = new Vector3(-Mathf.Sin(yaw), Mathf.Cos(yaw), 0f);
            gU = Vector3.Cross(gF, gS);
        }

        /// The body and the fists about to be drawn, as the pose has them.
        void SdHold(WeaponId id, bool two)
        {
            bool mech = id == WeaponId.TwinRifle || id == WeaponId.TwinRifleAuto;
            sdOn = true; sdGun = !mech;
            heroTwist = sdPose.Twist;
            Vector3 way = SdWay(sdPose.Yaw, sdPose.Pitch);
            if (mech)
            {
                heroRodR = heroRodL = sdTwin == 2 ? Vector3.forward : V3(0.3f, 0f, 0.95f);  // (upright grips)
                return;
            }
            heroRodR = way;
            heroRodL = id == WeaponId.TwinPistols ? SdWay(-sdPose.Yaw, sdPitchL) : id == WeaponId.Revolver ? sdSide == 1 ? way : Vector3.right : Vector3.Lerp(V3(0.2f, 0f, 1f), way, sdPose.On).normalized;
            heroElbowL = sdPose.Elbow;
        }

        /// What's worth building the figure again for.
        int SdHash()
        {
            var q = sdPose;
            int h = Mathf.RoundToInt(q.Twist * 40f);
            foreach (float v in new[] { q.Pitch * 40f, q.Yaw * 40f, q.Lean * 60f, q.Crouch * 3f, q.Nod * 40f, q.Look * 40f, q.L.x, q.L.y, q.L.z, sdPitchL * 40f, sdOpen * 20f })
                h = h * 31 + Mathf.RoundToInt(v);
            return h;
        }

        /// Where the feet stand: a step apart, the left one ahead; wider with a gun up. False: today's.
        bool SdStance(Player p, WalkMotion w)
        {
            if (!SdOn || p.Kit != Kit.Soldier || p.Weapon == null || p.Weapon.Id == WeaponId.MendersBow || !HasSoldier3D(p.Weapon.Id))
                return false;
            var id = p.Weapon.Id;
            bool rev = id == WeaponId.Revolver, one = rev || id == WeaponId.TwinPistols || id == WeaponId.TwinRifle || id == WeaponId.TwinRifleAuto;
            bool up = juiceClock - SdShotAt(p) < 1.3f || p.DrawT > 0f || SdLoadAt(p) >= 0f;
            w.Glide = Mathf.MoveTowards(w.Glide, sdGait > 0 && juiceClock - SdShotAt(p) < 0.7f ? 1f : 0f, Time.deltaTime / 0.15f);
            if (rev && sdSide == 2 && up)
            {
                w.Stand[0] = new V2(-7.5f, -3.5f); w.Stand[1] = new V2(7.5f, 2.5f); w.Turn[0] = -1.1f; w.Turn[1] = -0.05f;
                return true;
            }
            int look = one ? 2 : sdAim;
            if (up)
            {
                w.Stand[0] = look == 2 ? new V2(6f, -7.4f) : new V2(6.8f, -4.6f); w.Stand[1] = look == 2 ? new V2(-6f, 8f) : new V2(-7f, 6.6f);
                w.Turn[0] = 0.1f; w.Turn[1] = look == 2 ? 0.45f : 0.85f;
            }
            else
            {
                bool easy = sdReady == 2 && !one;
                w.Stand[0] = easy ? new V2(1.8f, -5.8f) : new V2(3.8f, -5.8f); w.Stand[1] = easy ? new V2(-2.4f, 6.2f) : new V2(-4f, 6.6f);
                w.Turn[0] = -0.05f; w.Turn[1] = 0.4f;
            }
            return true;
        }

        /// The left hand on the gun's fore-end (`fore`: from its grip, in its frame), slid back along it to where the arm reaches; or free.
        Vector3 SdLeft(int role, Vector3 fore)
        {
            Vector3 way = SdWay(sdPose.Yaw, sdPose.Pitch), side = new Vector3(-Mathf.Sin(sdPose.Yaw), Mathf.Cos(sdPose.Yaw), 0f), up = Vector3.Cross(way, side);
            Vector3 on = WpReach(SdShoulder(sdPose, role, -1), sdPose.R + (way * fore.x + side * fore.y + up * fore.z) * SdK, way);
            return Vector3.Lerp(sdPose.L, on, sdPose.On);
        }

        System.Func<Vector3, float, Vector3> sdHinge;
        System.Func<Vector3, Vector3> sdHingeWay;

        /// The Double Barrel broken open: all of it ahead of the hinge tips down about it.
        void SdBroken()
        {
            const float k = SdK;
            float unit = mU;
            mU = unit / M3Scale * MsHeroU;
            bmWarp = sdHinge ?? (sdHinge = SdHinge); bmWarpWay = sdHingeWay ?? (sdHingeWay = SdHingeWay);
            GnBowPart("DoubleBarrel", gO * k, gF, gU, k, 1f);
            bmWarpWay = null;
            mU = unit;
        }

        bool sdAhead;  // the corner just placed is ahead of the hinge

        Vector3 SdHinge(Vector3 v, float w)
        {
            const float hx = 6.2f, hz = 0.4f;
            sdAhead = v.x >= hx - 1.3f;
            if (!sdAhead)
                return v;
            float c = Mathf.Cos(sdOpen), s = Mathf.Sin(sdOpen), x = v.x - hx, z = v.z - hz;
            return new Vector3(hx + x * c + z * s, v.y, hz + z * c - x * s);
        }

        Vector3 SdHingeWay(Vector3 d)
        {
            if (!sdAhead)
                return d;
            float c = Mathf.Cos(sdOpen), s = Mathf.Sin(sdOpen);
            return new Vector3(d.x * c + d.z * s, d.y, d.z * c - d.x * s);
        }
    }
}
