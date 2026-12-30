using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Shots leave the gun in the 3D view: Core starts a round on the body's edge, on its centre line, which from above is under the
    /// barrel; in 3D the gun is held out to the right at chest height, so the round is drawn leaving its barrel instead. Drawing
    /// only (hits, damage and the network never see it). Top-down has it for the Scattergun, Flak Cannon and Riot Repeater alone (MarkFlatTip).
    ///   tips     each gun marks where its barrel ends as it is drawn (MarkGunTip: Soldier3D.cs, Engineer3D.cs, the Callings' guns in
    ///            CharacterModels.cs), kept relative to the body and its aim; GunTipOf is where that is now
    ///   rounds   the first time a gun's own round (LeavesGun) is seen it takes the way from its real start to the tip (GunShotOf) and
    ///            eases off it over its first GunEase px: ShotShown and GunRise, for the round (DrawStandingShot), its glow, trail and light
    ///   flashes  a shot's sparks, smoke, rings and brass start at the tip (ShotMuzzle), at its height (Part.Z, from partZ): PvStandPart
    ///            lifts each one off the floor; a casing falls to it
    ///   foes     the basic faction's rounds leave their guns the same way: a Grunt's three barrels, a Sniper's rifle, the Spinner's ring, a
    ///            Shielder's gun, the Mortar's tube (its bomb hops out of it: FoeHop) (FoeShotOf, BasicBlender.cs)
    ///   beam     the Railgun's beam runs at the rails' height from their end (RailBeamLook.cs)
    /// Preview: `SCATFIRE=<seconds since the shot> FIREW=<weapon> VIEW=3d ZOOM=4 shot.sh x hud`.
    public partial class ArenaApp
    {
        const float GunEase = 140f;      // px a round flies before it is back on its real path (and the way to the tip as well)
        const float GunShotFresh = 0.15f;  // s: a round first seen older than this never left a gun on this screen
        const float GunRingMost = 1.5f;  // a shot's ring stands up in 3D: at most this many times the gun's height
        const float GunTipReach = 90f;   // px: a round that starts further than this from the tip came from something else

        struct GunTip { public WeaponId Gun; public float Along, Across, Z; public bool Flat; public EnemyType Foe; }  // along the aim, to its right, off the floor (px); Flat: Top-down's; Foe: whose (FoeShotOf)

        struct GunShotSeen { public V2 Tip, Off; public float Z, Ease, Born; public EnemyType Foe; }  // Off: from the round's real start to the tip; Ease: seconds until it is off it, from Born (its age then)
        readonly List<int> gunShotGone = new List<int>();

        /// What is known of one game's guns. The lobby draws two in a frame (its own figures and the preview's), so each keeps its own.
        class GunBook
        {
            public Game Of;
            public readonly Dictionary<int, GunTip> Tips = new Dictionary<int, GunTip>();  // by player id * 3 + gun (0: a second one, on the left; 1: the right hand's; 2: the Grenade Launcher's as it fires, tilted up)
            public readonly Dictionary<int, GunShotSeen> Shots = new Dictionary<int, GunShotSeen>();  // by bullet id
            public readonly Dictionary<int, FoeGun> Foes = new Dictionary<int, FoeGun>();  // by enemy id (BasicBlender.cs)
        }
        readonly List<GunBook> gunBooks = new List<GunBook>();  // the last used first
        const int GunBooksMost = 4;

        V2 shotShift;  // the round being drawn: how far off its real place it is drawn now (DrawStandingShot)
        float partZ;  // over 0: particles added now start this far off the floor in the 3D view (AddPart, Juice.cs)

        bool In3D => viewNow == ViewMode.ThreeD;

        /// The book of the game being drawn.
        GunBook Guns
        {
            get
            {
                int i = 0;
                while (i < gunBooks.Count && gunBooks[i].Of != game)
                    i++;
                if (i == 0 && gunBooks.Count > 0)
                    return gunBooks[0];
                var book = i < gunBooks.Count ? gunBooks[i] : new GunBook { Of = game };
                if (i < gunBooks.Count)
                    gunBooks.RemoveAt(i);
                else if (gunBooks.Count == GunBooksMost)
                    gunBooks.RemoveAt(GunBooksMost - 1);  // (an old preview, the last run)
                gunBooks.Insert(0, book);
                return book;
            }
        }

        /// The gun just drawn ends at `w` (arena x, y; z up).
        void MarkGunTip(Player p, int gun, Vector3 w)
        {
            if (!In3D || DodgeK(p, out _, out _))
                return;  // (upside down in a roll: its shots keep to where the barrel was)
            PutGunTip(p, gun, w, false);
        }

        /// Top-down: the flat gun just drawn ends at `at`.
        void MarkFlatTip(Player p, V2 at)
        {
            if (viewNow == ViewMode.TopDown)
                PutGunTip(p, 1, new Vector3(at.X, at.Y, 0f), true);
        }

        void PutGunTip(Player p, int gun, Vector3 w, bool flat)
        {
            V2 d = new V2(w.x, w.y) - p.Disp, f = V2.FromAngle(p.Aim);
            Guns.Tips[p.Id * 3 + gun] = new GunTip { Gun = p.Weapon.Id, Along = d.Dot(f), Across = f.X * d.Y - f.Y * d.X, Z = w.z, Flat = flat };
        }

        /// Where `p`'s gun ends and how high that is (0 in Top-down); false: its end isn't marked in this view, not drawn yet, or poking through a wall.
        bool GunTipOf(Player p, int gun, out V2 at, out float z)
        {
            at = V2.Zero;
            z = 0f;
            GunTip k;
            if (p.Weapon == null || !Guns.Tips.TryGetValue(p.Id * 3 + gun, out k) || k.Gun != p.Weapon.Id || (k.Flat ? viewNow != ViewMode.TopDown : !In3D))
                return false;
            V2 f = V2.FromAngle(p.Aim);
            at = p.Disp + f * k.Along + new V2(-f.Y, f.X) * k.Across;
            z = k.Z;
            return !PvLightBlocked(p.Disp, at);  // (Views/Projection: no wall between them)
        }

        /// The tip of a drawn gun: the 3D model's, else `flat`, where the flat model drew it.
        V2 GunMuzzleNow(Player p, int gun, V2 flat)
        {
            V2 at;
            float z;
            return GunTipOf(p, gun, out at, out z) ? at : flat;
        }

        /// How high `p` holds its gun in the 3D view (0 anywhere else): partZ for smoke, steam and brass off the gun.
        float GunHeight(Player p, int gun = 1)
        {
            V2 at;
            float z;
            return GunTipOf(p, gun, out at, out z) ? z : 0f;
        }

        /// A gun in each hand (or two barrels side by side): its rounds start to each side of the aim.
        static bool TwoGuns(WeaponId id) => Game.IsTwinRifle(id) || id == WeaponId.TwinPistols || id == WeaponId.DoubleBarrel;

        /// Is a round of this kind fired out of this weapon's barrel (or off its bow)? The Grenade Launcher's have their own way
        /// out (GlLaunchOff), as they do from above.
        static bool LeavesGun(WeaponId gun, byte kind)
        {
            switch (gun)
            {
                case WeaponId.Scattergun: return kind == Defs.TankShot;
                case WeaponId.RiotRepeater: return kind == Defs.RubberBall || kind == Defs.Beanbag;
                case WeaponId.FlakCannon: return kind == Defs.FlakShell;
                case WeaponId.Revolver: case WeaponId.BurstSmg: return kind == Defs.HealerShot;
                case WeaponId.MendersBow: return kind == Defs.ArrowShot || kind == Defs.FocusArrow || kind == Defs.ScatterArrow;
                case WeaponId.TwinRifle: case WeaponId.TwinRifleAuto: case WeaponId.TwinPistols: case WeaponId.DoubleBarrel: case WeaponId.RivetGun: return kind == Defs.DpsShot;
                case WeaponId.Railgun: return kind == Defs.RailShot;
                case WeaponId.SiegeCannon: return kind == Defs.SiegeShell;
                case WeaponId.SlugBreacher: return kind == Defs.SlugRound;
                case WeaponId.DefibCannon: return kind == Defs.DefibBolt;
                case WeaponId.Railspike: return kind == Defs.RailSpikeShot;
                case WeaponId.RocketPod: return kind == Defs.PodRocket;
            }
            return false;
        }

        /// Its rounds are first drawn right at the barrel's end, however far they have flown by the frame that shows them (big, slow
        /// rounds: a step ahead of the gun shows).
        static bool StartsAtTip(WeaponId id) => id == WeaponId.FlakCannon || id == WeaponId.RiotRepeater;

        /// A round that left a drawn gun; false: draw it where it is.
        bool GunShotOf(Bullet b, out GunShotSeen g)
        {
            g = default(GunShotSeen);
            if (!In3D && viewNow != ViewMode.TopDown)
                return false;
            var gunShots = Guns.Shots;
            if (gunShots.TryGetValue(b.Id, out g))
                return true;
            float age = b.Life0 - b.Life, speed = b.Vel.Length, z;
            if (age > GunShotFresh || speed < 1f)
                return false;
            V2 from = b.Pos - b.Vel * Mathf.Max(0f, age), tip;
            bool atTip = false;
            var whose = default(EnemyType);
            if (b.Owner <= 0)
            {
                if (!In3D || !FoeShotOf(b, from, out GunTip foe, out tip))  // (the basic faction's guns: BasicBlender.cs; other enemies' start at their edge)
                    return false;
                z = foe.Z;
                whose = foe.Foe;
            }
            else
            {
                Player p;
                if (!game.Players.TryGetValue(b.Owner, out p) || p.Weapon == null || !LeavesGun(p.Weapon.Id, b.Kind) || RrBounced(p, b, from))
                    return false;
                V2 f = V2.FromAngle(p.Aim), d = from - p.Pos;
                if (b.Vel.Dot(f) <= 0f || !GunTipOf(p, TwoGuns(p.Weapon.Id) && f.X * d.Y - f.Y * d.X < 0f ? 0 : 1, out tip, out z) || tip.DistanceTo(from) > GunTipReach)
                    return false;
                atTip = StartsAtTip(p.Weapon.Id);
            }
            if (gunShots.Count > 256)  // forget the rounds that are gone
            {
                gunShotGone.Clear();
                foreach (int id in gunShots.Keys)
                    if (!game.Bullets.ContainsKey(id))
                        gunShotGone.Add(id);
                foreach (int id in gunShotGone)
                    gunShots.Remove(id);
            }
            V2 off = tip - (atTip ? b.Pos : from);
            g = new GunShotSeen { Tip = tip, Off = off, Z = z, Ease = (GunEase + off.Length) / speed, Born = atTip ? age : 0f, Foe = whose };
            gunShots[b.Id] = g;
            return true;
        }

        /// How much of its way from the tip a round still has (1 as it leaves, 0 once it is on its real path).
        static float GunShotLeft(Bullet b, GunShotSeen g)
        {
            float k = Mathf.Clamp01((b.Life0 - b.Life - g.Born) / g.Ease);
            return 1f - k * k * (3f - 2f * k);
        }

        /// Where a round is drawn: its real place, plus what is left of the way from the gun that fired it.
        V2 ShotShown(Bullet b)
        {
            GunShotSeen g;
            return GunShotOf(b, out g) ? b.Pos + g.Off * GunShotLeft(b, g) : b.Pos;
        }

        /// How much higher than `z` (its height once clear of the gun) a round still flies: it leaves at the barrel's height.
        float GunRise(Bullet b, float z)
        {
            GunShotSeen g;
            if (!In3D || !GunShotOf(b, out g))
                return 0f;
            float left = GunShotLeft(b, g);
            return (g.Z - z) * left + FoeHop(b, left) + SgRise(b);  // (SgRise: the Burst SMG's, SmgMoves.cs)
        }

        /// The height a gun's round is drawn at in the 3D view (0: not one, or another view).
        float GunShotZ(Bullet b)
        {
            GunShotSeen g;
            if (!In3D || !GunShotOf(b, out g))
                return 0f;
            float z = GunShotArc(b, out float arc) ? Mathf.Max(3f, b.Radius) + arc : PvShotLift;
            float left = GunShotLeft(b, g);
            return z + (g.Z - (z - arc)) * left + FoeHop(b, left) + SgRise(b);
        }

        /// A Flak shell flies up an arc (the look lifts it, PvShotUp); any other round flies level.
        bool GunShotArc(Bullet b, out float arc)
        {
            bool lobbed = b.Kind == Defs.FlakShell && Juicy;
            arc = lobbed ? FlakLift(b) : 0f;
            return lobbed;
        }

        /// Where a shot just seen left: the barrel's tip in the 3D view, else where it is (its start, near enough).
        V2 ShotMuzzle(Bullet b)
        {
            GunShotSeen g;
            return GunShotOf(b, out g) ? g.Tip : b.Pos;
        }

        /// One shot in the world: stood up in a camera view, a gun's on its way from the barrel.
        void DrawStandingShot(Bullet b, float t, bool big)
        {
            V2 real = b.Pos;
            b.Pos = ShotShown(b);
            shotShift = b.Pos - real;
            try
            {
                PvStandShot(b);  // (Views/Projection)
                if (big)
                    DrawBigShot(b, t);
                else
                    DrawSmallShot(b, t);
                PvFloor();
            }
            finally
            {
                b.Pos = real;
                shotShift = V2.Zero;
            }
        }

        /// The glow pass's glow for a shot; a gun's in the 3D view hangs in the air round it, facing you.
        void StandingShotGlow(Bullet b)
        {
            GunShotSeen g;
            V2 real = b.Pos, at = ShotShown(b);
            if (!Pv3D || !GunShotOf(b, out g))
            {
                b.Pos = at;  // (Top-down: on its way from the barrel too)
                try { ShotGlow(b); }  // ShotLooks.cs
                finally { b.Pos = real; }
                return;
            }
            PvStandSprite(at, 0f, GunShotZ(b));
            GunShotArc(b, out float arc);
            b.Pos = at + new V2(0f, arc);  // (ShotGlow draws a lobbed one that much higher up the screen)
            try { ShotGlow(b); }
            finally { b.Pos = real; }
            PvFloor();
        }

        /// A particle is drawn next: one thrown off a gun (Part.Z) hangs at the gun's height in the 3D view, facing you, or flat when
        /// it points somewhere (a muzzle flash, a bow's ring) unless it's its `glow`; a casing drops to the floor. The rest lie on the floor.
        void PvStandPart(ref Part p, bool glow)
        {
            if (!Pv3D)
                return;
            if (p.Z <= 0f)  // (off a body or a blast: up and down again, EffectShapes.cs)
            {
                float up = EfPartZ(ref p);
                if (up <= 0f)
                {
                    if (pvMode != 0)
                        PvFloor();
                    return;
                }
                if (!efIn)
                    EfBegin(game.Me != null ? game.Me.Disp : p.Pos, up);
                EfUp(up);
                return;
            }
            float z = p.Z;
            switch (p.Kind)
            {
                case PCasing:
                {
                    float fallen = 1f - p.Life / p.Max;
                    z = Mathf.Max(1.5f, z * (1f - 2.4f * fallen * fallen));
                    break;
                }
                case PRing:  // (upright: no bigger than the gun is high, or it would sink into the floor)
                    p.Size = Mathf.Min(p.Size, z * GunRingMost);
                    break;
                case PMuzzle: case PSnap: case PStreak: case PBowCrescent: case PBowFan: case PBowWind:
                    if (glow)
                        break;
                    PvRaise(p.Pos, z, 400f);
                    return;
            }
            PvStandSprite(p.Pos, 0f, z);
        }
    }
}
