using UnityEngine;

namespace Arena
{
    /// How the 3D Soldier carries itself and its gun (Docs/SoldierAnims3D.md), as the owner picked: patrol carry standing by, port arms on the run, the
    /// rifleman's stance to shoot, the duellist's with the Revolver, eyes down to load, a throw, a call on the radio and the other abilities' own moves
    /// (SoldierCasts.cs). The Twin Pistols have their own way with each of these (TwinPistols3D.cs); the Mender's Bow and Out of Ammo keep their own poses (Soldier3D.cs) but for a cast (SdGesture). A pose (SdPose) is the gun's place and lie, the free hand and
    /// the body round them, in the figure's units (x ahead, y to its right, z off the floor), eased from one to the next (SdTick).
    /// Drawing only: rounds still leave the barrel of the aimed pose (S3MarkTips), whatever the gun is doing.
    public partial class ArenaApp
    {
        struct SdPose
        {
            public Vector3 R, L, Head;                 // the gun's grip; the left hand when it's free; the head, moved
            public float Yaw, Pitch, On;               // the gun: turned to its right, its muzzle up; how far the left hand is on it
            public float Twist, Lean, Crouch, Back;    // the chest turned (left shoulder ahead), bent forward; the hips lower, further back
            public float Nod, Tilt, Look;              // the head down, on its right shoulder, turned to its right
            public float Sway, Bob;                    // how much the gun goes with the running body; how much of its bob the body keeps
            public float YawL, PitchL;                 // the left one of the Twin Pistols, as Yaw and Pitch
            public float Feet, Palm;                   // how far the feet are in the move's own places; the way the left palm looks (under 0, or no move: a fist)

            public static SdPose Lerp(SdPose a, SdPose b, float k) => new SdPose
            {
                R = Vector3.Lerp(a.R, b.R, k), L = Vector3.Lerp(a.L, b.L, k), Head = Vector3.Lerp(a.Head, b.Head, k),
                Yaw = Mathf.Lerp(a.Yaw, b.Yaw, k), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, k), On = Mathf.Lerp(a.On, b.On, k),
                Twist = Mathf.Lerp(a.Twist, b.Twist, k), Lean = Mathf.Lerp(a.Lean, b.Lean, k), Crouch = Mathf.Lerp(a.Crouch, b.Crouch, k), Back = Mathf.Lerp(a.Back, b.Back, k),
                Nod = Mathf.Lerp(a.Nod, b.Nod, k), Tilt = Mathf.Lerp(a.Tilt, b.Tilt, k), Look = Mathf.Lerp(a.Look, b.Look, k), Sway = Mathf.Lerp(a.Sway, b.Sway, k), Bob = Mathf.Lerp(a.Bob, b.Bob, k),
                YawL = Mathf.Lerp(a.YawL, b.YawL, k), PitchL = Mathf.Lerp(a.PitchL, b.PitchL, k), Feet = Mathf.Lerp(a.Feet, b.Feet, k), Palm = b.Palm,
            };
        }

        sealed class SdBody
        {
            public SdPose Now;
            public float Clock = -9f, ActAt = -9f;  // ActAt: when its last throw or call began (KtClock: a menu's figure has a clock of its own)
            public bool Call;                       // that was a call on the radio
            public SdMove Move;                     // that was a move of its own (SoldierCasts.cs); null: a throw or a call
            public Effect Cast;                     // the callout it was read from
            public float SpinAt = -9f;              // the Twin Pistols: when they last began a twirl (KtClock)
            public int Spins;                       // which: 1 the right one, 2 the left, 3 both
            public bool WasUp;                      // they were up a frame ago
        }
        readonly System.Collections.Generic.Dictionary<int, SdBody> sdBodies = new System.Collections.Generic.Dictionary<int, SdBody>();
        SdPose sdPose;      // the one being drawn
        bool scClip;        // the Scattergun's, the Grenade Launcher's, the Burst SMG's or the Twin Pistols' own moves have it (ScatterMoves.cs, NadeMoves.cs, SmgMoves.cs, PistolMoves.cs)
        bool sdFoam;        // Hazard Foam's sprayer in its hands, in place of its gun
        bool sdOn, sdGun;   // the figure being drawn has one; its gun lies as the pose says
        float sdOpen;       // loading: the Double Barrel's barrels, broken open (radians); how far the Grenade Launcher's drum is out
        float sdVanes;      // the Air Cannon: how far the vanes round its bell are open (AcVanes)
        float sdAway;       // the Twin Pistols: how far the left one is put away, for a throw or a call (0 to 1)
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
            if (p.Weapon.Id == WeaponId.AirCannon) at = Mathf.Max(at, AcOf(p).At);
            return at;
        }

        /// How long ago that was, s. (A lone figure in a menu never fired.)
        float SdShotAge(Player p) => PwLone ? 99f : juiceClock - SdShotAt(p);

        /// Where along its reload it is, 0 to 1; -1: it isn't.
        static float SdLoadAt(Player p)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.GrenadeLauncher: return GlReloadAt(p);
                case WeaponId.DoubleBarrel: return Game.DbReloadU(p);
                case WeaponId.TwinRifle: return p.TwinReload > 0f ? Game.TwinReloadAt(p) : -1f;
                case WeaponId.Revolver: return p.RevFanReload > 0f ? 1f - Mathf.Clamp01(p.RevFanReload / Game.RevFanReload) : -1f;  // (after a fan)
            }
            return -1f;
        }

        static bool SdFiring(Player p) => p.Firing || p.FiringSeen || p.DrawT > 0f || p.RepelPull;  // (or pulling with the Air Cannon)

        /// How hard its gun kicks.
        float SdHard(Player p)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.Scattergun: return ScHard(p);
                case WeaponId.FlakCannon: return 1f;
                case WeaponId.DoubleBarrel: return 1.15f;
                case WeaponId.Railgun: return 0.5f + 0.8f * mRailShotC;
                case WeaponId.Revolver: return 0.9f;
                case WeaponId.GrenadeLauncher: return 0.6f;
                case WeaponId.AirCannon: return 0f;  // (its own: AcMove)
                case WeaponId.RiotRepeater: return 0.34f;
                case WeaponId.BurstSmg: return scClip ? 0f : 0.2f;  // (the clip's kick is its own: SgPose)
            }
            return 0.2f;
        }

        // --- The poses ----------------------------------------------------------------------------------------------------

        /// Aiming, the rifleman: side on, the cheek on the stock.
        static SdPose SdAimed(WeaponId id, int role)
        {
            if (id == WeaponId.AirCannon)
                return AcAimed();  // (AirCannonMoves.cs)
            var q = new SdPose { Twist = 0.66f, Lean = 0.04f, Crouch = 0.8f, Back = 0.6f, Nod = 0.12f, Tilt = 0.2f, Head = new Vector3(1.6f, 2.4f, -1.8f), Bob = 0.45f };
            if (SdStock(id) > 0f)
                return SdShouldered(q, id, role, new Vector3(3.4f, -1.4f, -1.2f));
            // (a cannon: under the arm, on the hip)
            q.Twist = 0.55f; q.Tilt = 0.04f; q.Nod = 0.05f; q.Head = Vector3.zero;
            q.R = new Vector3(7f, 13.5f, 21f); q.On = 1f;
            return q;
        }

        /// Standing by, the patrol carry: the gun slung low across the body, the head looking about.
        static SdPose SdPatrol(WeaponId id, int role, float t)
        {
            float scan = Mathf.Sin(t * MathX.Tau / 4f), rest = Mathf.Sin(t * MathX.Tau / 2f);
            var q = new SdPose { Twist = 0.12f, Lean = 0.02f, Crouch = 0.3f, Nod = 0.02f, Look = 0.5f * Mathf.Clamp(scan * 1.6f, -1f, 1f), Bob = 1f, Sway = 1f, Yaw = -0.92f, Pitch = -0.62f + 0.02f * rest };
            if (SdStock(id) > 0f)
                return SdShouldered(q, id, role, new Vector3(5.6f, -1.5f, -0.6f));
            q.R = new Vector3(8f, 12f, 20f); q.On = 1f; q.Yaw = -0.5f; q.Pitch = -0.4f;
            return q;
        }

        /// Running with nothing to shoot, port arms: across the chest, the muzzle up past its left shoulder.
        static SdPose SdPortArms(WeaponId id)
        {
            var q = new SdPose { Twist = 0.05f, Lean = 0.2f, Crouch = 0.4f, Nod = -0.04f, Bob = 1f, Sway = 1f, On = 1f, R = new Vector3(12.5f, 8f, 19.5f), Yaw = -1.12f, Pitch = 0.72f };
            if (SdStock(id) <= 0f)
            {
                q.R = new Vector3(8f, 11f, 20f); q.Yaw = -0.7f; q.Pitch = 0.5f;
            }
            return q;
        }

        /// The Revolver, the duellist: its side to them, the arm straight, the other hand behind it. `up`: aimed, else lowered.
        static SdPose SdRevolver(bool up, bool run) =>
            up ? new SdPose { Twist = -1.05f, Lean = 0.02f, Crouch = 0.6f, Nod = 0.02f, Tilt = 0.02f, R = new Vector3(34f, 3.5f, 33f), L = new Vector3(-9f, -5f, 19f), Bob = 0.5f }
            : run ? new SdPose { Twist = -0.15f, Lean = 0.2f, R = new Vector3(7f, 12f, 31f), Pitch = 1.15f, L = new Vector3(9f, -9f, 23f), Bob = 1f, Sway = 1f }
            : new SdPose { Twist = -0.45f, R = new Vector3(7f, 12.5f, 16.5f), Pitch = -0.95f, L = new Vector3(-8f, -6f, 19f), Bob = 1f, Sway = 0.6f };

        /// The Twin Rifle's own hands, its guns on their mechanical arms: a fist on each control grip.
        static SdPose SdMounted(bool up, bool run)
        {
            var q = up ? new SdPose { Lean = 0.12f, Crouch = 3.2f, Back = 1.6f, Bob = 0.5f } : run ? new SdPose { Lean = 0.26f, Crouch = 1f, Bob = 1f, Sway = 1f } : new SdPose { Lean = 0.02f, Crouch = 0.6f, Bob = 1f, Sway = 0.6f };
            float lift = up ? 23f : 21f;
            q.R = new Vector3(14f, 8f, lift); q.L = new Vector3(14f, -8f, lift);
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

        /// Loading (`k` 0 to 1), eyes on it: the gun tucked in low, the left hand from it to a pouch and back.
        static SdPose SdLoading(WeaponId id, float k)
        {
            float into = Mathf.Clamp01(Mathf.Min((k - 0.02f) / 0.12f, (0.98f - k) / 0.12f));
            if (SdMech(id))  // (its guns tip up on their arms: the fists haul them back)
            {
                var m = SdMounted(true, false);
                m.R += new Vector3(-5f, -1f, 3f) * into; m.L += new Vector3(-5f, 1f, 3f) * into; m.Lean -= 0.12f * into; m.Nod = 0.16f * into;
                return m;
            }
            bool rev = id == WeaponId.Revolver;
            var q = new SdPose { Twist = 0.28f, Lean = 0.12f, Crouch = 2f, Nod = 0.42f, Look = -0.1f, R = new Vector3(11f, 8.5f, 22f), Yaw = -0.4f, Pitch = 0.02f, Bob = 0.7f, Sway = 0.4f };
            if (rev)
            {
                q.Twist = 0f; q.R = new Vector3(15f, 4f, 25f); q.Yaw = -0.5f; q.Pitch = 0.5f;
            }
            Vector3 way = SdWay(q.Yaw, q.Pitch), fore = q.R + way * (rev ? 6f : 14f), breech = q.R + way * (rev ? 5f : 6f) + new Vector3(0f, -1.5f, rev ? 2.5f : 5f), pouch = new Vector3(4.5f, -9f, 17f);
            q.L = SdPath(k, SdLoadTimes, new[] { fore, fore + new Vector3(0f, 0f, -3f), pouch, breech, breech + new Vector3(0f, 0f, -1f), fore });
            q.On = rev ? 0f : 1f - into;
            return q;
        }

        // --- Throws and calls -----------------------------------------------------------------------------------------------

        const float SdThrowTime = 0.5f, SdCallTime = 1.1f;
        static readonly float[] SdThrowTimes = { 0f, 0.14f, 0.3f, 0.46f, 0.7f, 1f };  // (what it throws has already left: a short wind-up)
        static readonly Vector3[] SdThrowPlaces = { new Vector3(-8f, -11f, 41f), new Vector3(-8f, -11f, 41f), new Vector3(16f, -7f, 42f), new Vector3(21f, -1f, 30f), new Vector3(15f, 3f, 20f), new Vector3(14f, -1f, 22f) };

        /// Its abilities thrown by hand, and the ones called in.
        static bool SdThrown(AbilityId a) => a == AbilityId.Airstrike || a == AbilityId.SupplyDrop || a == AbilityId.ArmorDrop || a == AbilityId.Medkit || a == AbilityId.DecoyDummy || a == AbilityId.DeployableCover;
        static bool SdCalled(AbilityId a) => a == AbilityId.AttackHelicopter || a == AbilityId.OrbitalLaser || a == AbilityId.RocketDrop;

        /// The body of `p`, its newest ability seen (by its callout, as everyone's screen gets it).
        SdBody SdBodyOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!sdBodies.TryGetValue(key, out var b))
                sdBodies[key] = b = new SdBody();
            var cast = PwLone || game == null ? null : CalloutOf(p);
            if (cast != null && cast != b.Cast && cast.T < 0.15f)
            {
                var a = (AbilityId)(int)cast.Pos2.Y;
                bool own = (a == AbilityId.Bulldoze || a == AbilityId.DeployableCover || a == AbilityId.MendPulse || a == AbilityId.Adrenaline || a == AbilityId.Medkit || a == AbilityId.DecoyDummy)
                    && fxOn && DzGun(p.Weapon.Id);  // (BulldozeMoves.cs, RampartMoves.cs, HealerSoldierMoves.cs)
                var move = own ? null : SdMoveOf(a, cast);
                if (SdThrown(a) && !own || SdCalled(a) || move != null)
                {
                    b.ActAt = KtClock - cast.T; b.Call = SdCalled(a); b.Move = move;
                }
            }
            b.Cast = cast ?? b.Cast;
            CshSoldierBody(p, b);  // behind its parry shield (ParryShields.cs)
            CfTaserSoldier(p, b);  // the Stun Gun held out (CardBossMoves.cs)
            return b;
        }

        /// How far through its throw or call it is, s; -1: neither.
        float SdActOf(SdBody b)
        {
            float t = KtClock - b.ActAt;
            return t >= 0f && t < (b.Move != null ? b.Move.Time : b.Call ? SdCallTime : SdThrowTime) ? t : -1f;
        }

        /// The left hand `t` into a throw, overarm, or a call, at its ear; and how far the chest is turned with it.
        static Vector3 SdActHand(bool call, float t, out float twist)
        {
            float k = t / SdThrowTime;
            twist = call ? 0.2f : k < SdThrowTimes[1] ? -0.55f : Mathf.Lerp(-0.55f, 0.75f, GlSmooth(Mathf.Clamp01((k - SdThrowTimes[1]) / 0.2f)));
            return call ? new Vector3(2.4f, -8.2f, 41f) : SdPath(k, SdThrowTimes, SdThrowPlaces);
        }

        /// A throw or a call: the gun low in the right hand alone, or still up in it if it's `firing` (`aimed`).
        static SdPose SdActing(SdPose aimed, WeaponId id, int role, bool call, float t, bool firing)
        {
            Vector3 hand = SdActHand(call, t, out float twist);
            SdPose q;
            if (SdMech(id))
            {
                q = aimed; q.Twist = twist * 0.7f;
            }
            else if (firing)
            {
                q = aimed;
                q.Twist = Mathf.Lerp(aimed.Twist, twist, 0.45f);
                if (SdStock(id) > 0f)
                    q = SdShouldered(q, id, role, new Vector3(3.4f, -1.4f, -1.2f));
            }
            else
            {
                q = new SdPose { Twist = twist, Bob = 1f, Sway = 0.8f, Yaw = 0.05f, Pitch = -0.5f };
                q.Lean = call ? 0.05f : t < SdThrowTime * SdThrowTimes[1] ? -0.12f : 0.24f; q.Crouch = call ? 1.8f : 2.2f;
                q.R = SdShoulder(q, role, 1) + new Vector3(7f, 1f, -12f);
            }
            if (call)
            {
                q.Nod = 0.14f; q.Tilt = -0.16f;
            }
            q.L = hand; q.On = 0f;
            return q;
        }

        /// A weapon with a pose of its own: how far its free hand (the left; with the bow the `right`) is into a throw or a call, 0 to 1, and `hand`, where
        /// that has it (the solid Soldier's units). `twist`: the chest's turn with it, for the bow. In a move of its own (SoldierCasts.cs) sdPose has the
        /// whole body, eased in and out of its weapon's pose (hands `rh` and `lh`, the right gun turned `yaw`), all but its Twist (SdOwnTurn).
        float SdGesture(Player p, bool right, Vector3 rh, Vector3 lh, float yaw, out Vector3 hand, out float twist)
        {
            hand = Vector3.zero; twist = 0f;
            var b = SdBodyOf(p);
            float t = SdActOf(b);
            if (!HeroBlender || t < 0f || right && p.DrawT > 0f)
                return 0f;
            float len = b.Move != null ? b.Move.Time : b.Call ? SdCallTime : SdThrowTime, on = GlSmooth(Mathf.Clamp01(Mathf.Min(t / 0.05f, (len - t) / 0.16f)));
            if (b.Move != null)
            {
                var id = p.Weapon.Id;
                var q = SdMoving(b.Move, t, new SdPose { R = rh * SdK, Yaw = yaw }, id, Mathf.Min((int)p.Role, 2), SdFiring(p) || id == WeaponId.OutOfAmmo);
                sdMoveNow = b.Move; sdMoveT = t; sdMirror = right;
                SdAfoot(ref q, p);
                if (right)
                {
                    q.L.y = -q.L.y; q.Twist = -q.Twist; q.Look = -q.Look; q.Tilt = -q.Tilt;
                }
                hand = q.L / SdK;
                q.L = Vector3.Lerp((right ? rh : lh) * SdK, q.L, on); q.R = Vector3.Lerp(rh * SdK, q.R, on); q.Yaw = Mathf.Lerp(yaw, q.Yaw, on); q.Pitch *= on;
                q.Lean *= on; q.Crouch *= on; q.Back *= on; q.Nod *= on; q.Look *= on; q.Tilt *= on; q.Feet *= on; q.Bob = Mathf.Lerp(1f, q.Bob, on); q.Sway = Mathf.Lerp(1f, q.Sway, on);
                sdPose = q;
                return on;
            }
            hand = SdActHand(b.Call, t, out twist) / SdK;
            if (right)
            {
                hand.y = -hand.y; twist = -twist;
            }
            twist *= on;
            return on;
        }

        /// The body in that move, its chest turned from its `own` as far as the move has it (`acting`, 0 to 1).
        void SdOwnTurn(float own, float acting)
        {
            sdOn = true;
            heroTwist = sdPose.Twist = Mathf.Lerp(own, sdPose.Twist, acting);
        }

        /// Casting on the move, its legs go on running: no kneeling, less of a bow.
        void SdAfoot(ref SdPose q, Player p)
        {
            var walk = WalkOf(p);
            if (walk == null)
                return;
            float go = Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef), rise = go * Mathf.Max(0f, q.Crouch - 2.5f);
            q.L.z += rise; q.R.z += rise; q.Crouch -= rise;
            q.Lean = Mathf.Lerp(q.Lean, Mathf.Clamp(q.Lean, -0.2f, 0.4f), go);
        }

        // --- Each frame ----------------------------------------------------------------------------------------------------

        /// The pose of the Soldier about to be drawn; false: its weapon has its own. `aimed`: the pose its rounds leave from.
        bool SdTick(Player p, WeaponId id, int role, float t, out SdPose aimed)
        {
            aimed = default(SdPose);
            bool foam = Game.FoamOn(p), two = foam || SdTwo(id), rev = !foam && id == WeaponId.Revolver, mech = !foam && SdMech(id), pair = !foam && id == WeaponId.TwinPistols;
            sdMoveNow = null; sdMirror = false; scClip = false; scFeet = 0f; pmToss = -1; sdFoam = foam; sdAway = sdSpinR = sdSpinL = 0f;
            if (!HeroBlender || !(two || rev || mech || pair))
                return false;
            var b = SdBodyOf(p);
            var walk = WalkOf(p);
            float shot = SdShotAge(p), load = SdLoadAt(p), act = SdActOf(b);
            bool firing = SdFiring(p), up = shot < 0.7f || firing, run = walk != null && walk.Going > 0.5f;
            if (rev && (firing || shot < 0.25f))
                load = -1f;  // (it still shoots while its hammer is being seen to)
            aimed = pair ? TpAimed() : rev ? SdRevolver(true, false) : mech ? SdMounted(true, false) : SdAimed(id, role);
            if (foam)
                aimed = SdFoaming(true, false, t);
            sdMoveNow = act >= 0f ? b.Move : null; sdMoveT = act;
            float when = 0f;
            bool smg = id == WeaponId.BurstSmg;
            var clip = foam || act >= 0f ? null : pair ? PmClipOf(p, out when) : smg ? SgClipOf(p, out when) : ScClipOf(p, out when) ?? NmClipOf(p, out when);  // Stitch or Mag Dump (SmgMoves.cs), Slamfire or Skeet (ScatterMoves.cs), Skipping Stones or Danger Close (NadeMoves.cs), Juggler (PistolMoves.cs)
            scClip = clip != null;
            if (pair)
                PmStand(p, scClip);
            else if (smg)
                SgStand(p, scClip);
            else
                ScStand(p, scClip);
            if (scClip)
                aimed = pair ? PmPose(clip, when) : smg ? SgPose(p, clip, when) : ScPose(p, clip, when);
            SdPose to = scClip ? aimed : foam ? SdFoaming(p.Firing && p.FoamTank > 0f, run, t) : sdMoveNow != null ? SdMoving(sdMoveNow, act, aimed, id, role, up && load < 0f && firing) : act >= 0f ? SdActing(aimed, id, role, b.Call, act, up && load < 0f)
                : load >= 0f ? SdLoading(id, load)
                : up ? aimed
                : pair ? TpLowered(run, t) : rev ? SdRevolver(false, run) : mech ? SdMounted(false, run) : id == WeaponId.AirCannon ? AcLowered(run, t) : run ? SdPortArms(id) : SdPatrol(id, role, t);

            float dt = KtClock - b.Clock;
            b.Now = dt > 0.3f || dt < 0f ? to : SdPose.Lerp(b.Now, to, 1f - Mathf.Exp(-dt * (sdMoveNow != null || scClip ? 46f : act >= 0f ? 34f : load >= 0f ? 18f : !up ? 10f : shot < 0.15f ? 60f : 30f)));  // (snapped up for a first shot)
            b.Clock = KtClock;

            var q = b.Now;
            if (sdMoveNow != null)
                SdAfoot(ref q, p);
            // with the running body: up and down, side to side, its shoulders against its hips
            if (walk != null && q.Sway > 0f)
            {
                float amt = Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef) * q.Sway, s = walk.Swing * amt, z = (walk.Rise * 2.4f - 0.7f) * amt;
                q.R += new Vector3(0.8f * s, 1.5f * s, z); q.L += new Vector3(-0.8f * s, 1.5f * s, z);
                q.Yaw += 0.09f * s; q.Pitch += 0.06f * (walk.Rise - 0.5f) * amt;
                if (!two && !up && act < 0f)
                {
                    float pump = pair ? 8f : 5f;
                    q.R.x -= pump * s; q.L.x += pump * s;  // (the arms pump)
                    if (pair)  // (the guns swing with them)
                    {
                        q.Pitch += 0.3f * s; q.PitchL += 0.06f * (walk.Rise - 0.5f) * amt - 0.3f * s; q.YawL += 0.09f * s;
                    }
                }
            }
            if (pair)
            {
                TpMoves(p, b, ref q, up, run, act);  // (TwinPistols3D.cs)
                PmToss(p);  // (one of them in the air: PistolMoves.cs)
            }
            if (id == WeaponId.AirCannon && !foam && act < 0f)
                AcMove(p, ref q);  // its charge and its kick (AirCannonMoves.cs)
            // the kick, all of it thrown back; the gun turns about its butt
            float tip = 0f, stock = SdStock(id) * SdK;
            if (shot >= 0f && shot < 1f && !mech && !foam && !pair)
            {
                float k = (shot < 0.025f ? shot / 0.025f : Mathf.Exp(-(shot - 0.025f) * 7.5f)) * SdHard(p);
                q.R += SdWay(q.Yaw, q.Pitch) * (-4.2f * k) + new Vector3(0f, 0f, stock > 0f ? 0f : 2.2f * k);
                tip += (rev ? 0.5f : 0.34f) * k;
                q.Twist += 0.3f * k; q.Lean -= 0.26f * k; q.Back += 3f * k; q.Crouch += 1.6f * k; q.Nod += 0.12f * k;
            }
            if (tip != 0f)
            {
                q.R += (SdWay(q.Yaw, q.Pitch + tip) - SdWay(q.Yaw, q.Pitch)) * stock;
                q.Pitch += tip;
            }
            sdOpen = load < 0f || foam ? 0f : id == WeaponId.DoubleBarrel ? 0.62f * DbOpenOf(DbReloadAt(p)) : id == WeaponId.GrenadeLauncher ? Mathf.Clamp01(Mathf.Min((load - 0.12f) / 0.12f, (0.86f - load) / 0.1f)) : 0f;
            sdVanes = id == WeaponId.AirCannon ? AcVanes(p) : 0f;
            sdPose = q;
            return true;
        }

        /// Its guns ride on mechanical arms, its own hands on their controls. (Not Out of Ammo's: they hold a knife.)
        static bool SdMech(WeaponId id) => id == WeaponId.TwinRifle || id == WeaponId.TwinRifleAuto;

        /// Its gun takes both hands.
        static bool SdTwo(WeaponId id) => SdStock(id) > 0f || id == WeaponId.FlakCannon || id == WeaponId.AirCannon;

        /// A gun's frame at `grip` (its own units), lying as the pose has it.
        void SdFrame(Vector3 grip, float yaw, float pitch)
        {
            gO = grip;
            gF = SdWay(yaw, pitch);
            gS = new Vector3(-Mathf.Sin(yaw), Mathf.Cos(yaw), 0f);
            gU = Vector3.Cross(gF, gS);
        }

        /// The body and the fists about to be drawn, as the pose has them.
        void SdHold(WeaponId id)
        {
            bool mech = !sdFoam && SdMech(id);
            sdOn = true; sdGun = !mech;
            heroTwist = sdPose.Twist;
            Vector3 way = SdWay(sdPose.Yaw, sdPose.Pitch);
            if (mech)
            {
                heroRodR = heroRodL = V3(0.3f, 0f, 0.95f);  // (upright grips)
                return;
            }
            Vector3 open = V3(0.3f, 0f, 0.95f);  // (a hand whose pistol is in the air)
            heroRodR = pmToss == 1 ? open : way;
            heroRodL = pmToss == 0 ? open : id == WeaponId.TwinPistols && !sdFoam && sdAway < 0.4f ? SdWay(sdPose.YawL, sdPose.PitchL) : (id == WeaponId.Revolver || id == WeaponId.TwinPistols) && !sdFoam ? Vector3.right : Vector3.Lerp(V3(0.2f, 0f, 1f), way, sdPose.On).normalized;
        }

        /// What's worth building the figure again for.
        int SdHash()
        {
            var q = sdPose;
            int h = Mathf.RoundToInt(q.Twist * 40f);
            foreach (float v in new[] { q.Pitch * 40f, q.Yaw * 40f, q.Lean * 60f, q.Crouch * 3f, q.Nod * 40f, q.Look * 40f, q.L.x, q.L.y, q.L.z, q.R.x, q.R.y, q.R.z, q.Feet * 20f, q.Palm * 4f, sdOpen * 20f, sdVanes * 24f, q.YawL * 40f, q.PitchL * 40f, sdSpinR * 12f, sdSpinL * 12f, sdAway > 0.4f ? 1f : 0f, pmToss, pmToss < 0 ? 0f : pmYaw * 20f, pmToss < 0 ? 0f : pmAt.z * 2f, sdMoveNow != null && sdMoveNow.Prop != SdProp.None && sdMoveT < sdMoveNow.PropTo ? 1f : 0f })
                h = h * 31 + Mathf.RoundToInt(v);
            return h;
        }

        /// Shooting on the move, whatever the gun: short, low, quick steps that keep it steady (WalkMotion.Glide).
        bool SdGlides(Player p) =>
            In3D && HeroBlender && p.Kit == Kit.Soldier && p.Weapon != null && p.Weapon.Id != WeaponId.OutOfAmmo && HasSoldier3D(p.Weapon.Id) && (SdFiring(p) || SdShotAge(p) < 0.7f);

        /// Where the feet stand: a step apart, the left one ahead; wider with a gun up. False: its weapon has its own.
        bool SdStance(Player p, WalkMotion w)
        {
            if (!HeroBlender || p.Kit != Kit.Soldier || p.Weapon == null)
                return false;
            var id = p.Weapon.Id;
            bool rev = id == WeaponId.Revolver, mech = SdMech(id), pair = id == WeaponId.TwinPistols;
            if (!(rev || mech || pair || SdTwo(id)))
                return false;
            if (SdShotAge(p) < 1.3f || SdFiring(p) || SdLoadAt(p) >= 0f)
            {
                w.Stand[0] = rev ? new V2(-7.5f, -3.5f) : mech || pair ? new V2(6f, -7.4f) : new V2(6.8f, -4.6f); w.Stand[1] = rev ? new V2(7.5f, 2.5f) : mech || pair ? new V2(-6f, 8f) : new V2(-7f, 6.6f);
                w.Turn[0] = rev ? -1.1f : 0.1f; w.Turn[1] = rev ? -0.05f : mech || pair ? 0.45f : 0.85f;
            }
            else
            {
                bool easy = SdTwo(id);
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
