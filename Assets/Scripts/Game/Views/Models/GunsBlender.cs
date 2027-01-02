using UnityEngine;

namespace Arena
{
    /// The Soldier's and the Engineer's guns made in Blender (Tools/Blender/weapon_soldier.py, weapon_engineer.py), in the frame their solid ones
    /// have (S3Frame: Soldier3D.cs), inside the body's own batch: the same poses, the pump, the drum, the coils and the spinning barrels on their
    /// own. WeaponBlender.cs has the rest of the weapons.
    public partial class ArenaApp
    {
        /// A gun's part at (x, y, z) from the hand in its frame; `roll`: turned about its bore; `pitch`: its muzzle up.
        void GnPut(string part, float x = 0f, float y = 0f, float z = 0f, float roll = 0f, float sx = 1f, float pitch = 0f, bool mirror = false)
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            const float k = M3Scale / MsHeroU;
            float unit = mU;
            mU = unit / M3Scale * MsHeroU;
            WpDraw(new WpItem { G = g, Sx = sx, Roll = roll, Tint = wpTint, Hot = wpHot, Mirror = mirror }, G(x, y, z) * k, gF + gU * pitch, k);
            mU = unit;
        }

        /// The Soldier's gun `id` from Blender; false: as before. `glow` asks for a glowing sprite, as S3Gun's does.
        bool GnSoldier(Player p, WeaponId id, Vector3 rh, Vector3 lh, Vector3 gunR, Vector3 gunL, float yawR, float yawL, float t, float pump, float heat, int lit, float spin, ref float glow, ref Vector3 glowAt, ref Rgba glowCol)
        {
            if (!HeroBlender || WpFind("Scattergun", Kit.Soldier) == null)
                return false;
            WpPlain();
            if (sdGun) SdFrame(rh, sdPose.Yaw, sdPose.Pitch); else S3Frame(rh, yawR);
            switch (id)
            {
                case WeaponId.TwinRifle: case WeaponId.TwinRifleAuto: case WeaponId.OutOfAmmo:
                {
                    // (the reload: both rifles tip up, hold, and snap down)
                    float rl = Game.TwinReloadAt(p), up = rl <= 0f ? 0f : 0.75f * Mathf.Clamp01(Mathf.Min(rl / 0.18f, (1f - rl) / 0.14f));
                    S3Frame(gunR, yawR); GnPut("TwinRifle", 0f, 0f, 0f, 0f, 1f, up);
                    S3Frame(gunL, yawL); GnPut("TwinRifle", 0f, 0f, 0f, 0f, 1f, up);
                    break;
                }
                case WeaponId.TwinPistols:
                    if (pmToss == 1) SdFrame(pmAt / SdK, pmYaw, PmTilt); else if (sdGun) SdFrame(rh, sdPose.Yaw, sdPose.Pitch + sdSpinR);  // (one in the air: PistolMoves.cs)
                    GnPut("Pistol");
                    if (pmToss == 0) SdFrame(pmAt / SdK, pmYaw, PmTilt); else if (sdAway > 0.4f) SdFrame(new Vector3(0.5f, -8.6f, 14.5f), 0f, -1.35f); else if (sdGun) SdFrame(lh, sdPose.YawL, sdPose.PitchL + sdSpinL); else S3Frame(lh, yawL);  // (put away on its hip: TwinPistols3D.cs)
                    GnPut("Pistol");
                    break;
                case WeaponId.MendersBow:
                    S3Frame(lh, 0f);
                    GnBow(gunR, ref glow, ref glowAt);
                    glowCol = Hx(0x9dffcf);
                    break;
                case WeaponId.Scattergun:
                    GnPut("ScattergunPump", 13.5f - pump);
                    if (heat > 0.02f) wpHot = new Rgba(1f, 0.45f, 0.12f, 0.6f * heat);  // (hotter with every blast of Slamfire: ScatterMoves.cs)
                    GnPut("Scattergun");
                    break;
                case WeaponId.FlakCannon:
                    GnPut("FlakCannon");
                    wpHot = Hx(0xff9d3a).Mix(new Rgba(1f, 0.95f, 0.75f), heat * 0.7f).WithAlpha(0.25f + 0.75f * heat);
                    wpTint = Rgba.White.Mix(new Rgba(0.45f, 0.35f, 0.3f), 1f - Mathf.Clamp01(heat * 2f));
                    GnPut("FlakBand", 9.4f); GnPut("FlakBand", 16.4f);
                    if (heat > 0.1f) { glow = 0.6f + heat; glowAt = G(26.5f, 0f, 2.4f); glowCol = new Rgba(1f, 0.48f, 0.24f); }
                    break;
                case WeaponId.RiotRepeater:
                    GnPut("RiotRepeater");
                    if (lit >= 0) GnPut("RiotRib", 5.4f + 2.4f * lit);
                    break;
                case WeaponId.GrenadeLauncher:
                {
                    float out1 = sdGun ? sdOpen : 0f;  // (loading: the drum swung out to its left)
                    GnPut("GrenadeLauncher"); GnPut("GrenadeDrum", 7.5f, -5f * out1, 2f - 1.5f * out1, spin + t * 0.4f + 5f * out1);
                    break;
                }
                case WeaponId.AirCannon:
                {
                    var suck = UndertowOf(p);  // (its Alt: the bell opens to an intake, UndertowModel.cs)
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * Mathf.Lerp(6f, 20f, suck.On));
                    var light = Hx(0x9dffcf).Mix(PullViolet, suck.On);
                    float charge = AcCharge(p), open = Mathf.Max(suck.On, AcVanes(p));  // (and to its charge: AirCannonMoves.cs)
                    light = light.Mix(MWhite, 0.45f * charge);
                    GnPut("AirCannon");
                    GnSuction(suck, open, t, light.WithAlpha(1f));
                    wpHot = light.Mix(MWhite, Mathf.Max(0.4f * pulse, charge)).WithAlpha(1f);
                    GnPut("AirCannonGlow");
                    glow = (0.8f + 0.3f * pulse + 1.1f * charge) * (1f - 0.6f * suck.On); glowAt = G(15f, 0f, 2.2f); glowCol = light;
                    break;
                }
                case WeaponId.Revolver:
                    GnPut("Revolver"); GnPut("RevolverCylinder", 4.3f, 0f, 1.6f, spin);
                    break;
                case WeaponId.Railgun:
                {
                    float ch = Mathf.Clamp01(mCharge);
                    var coil = Hx(0x52c9ff);
                    float climb = sdGun ? 0f : mRailClimb, slam = mDAge < RailKick ? 3f * mRailShotC * Sq(1f - mDAge / RailKick) : 0f;  // (the shot throws the muzzle up and the coils back)
                    GnPut("Railgun", 0f, 0f, 0f, 0f, 1f, climb);
                    wpHot = Hx(0xbff3ff).Mix(MWhite, ch).WithAlpha(1f);
                    GnPut("RailgunCore", 0f, 0f, 0f, 0f, 1f, climb);
                    for (int i = 0; i < 3; i++)
                    {
                        float on = Mathf.Clamp01(ch * 3f - i);
                        wpHot = new Rgba(0f, 0f, 0f).Mix(coil.Mix(MWhite, on * 0.7f), 0.45f + 0.55f * on);
                        float cx = 10.4f + i * 7f + 1.2f * on - slam;  // (each runs forward as it lights)
                        Vector3 ring = S3Tilt(new Vector3(cx, 0f, 0f), Mathf.Atan2(climb, 1f));
                        GnPut("RailgunCoil", ring.x, 0f, ring.z, 0f, 1f, climb);
                    }
                    glow = 0.5f + ch; glowAt = G(33f, 0f, 2.4f + 33f * climb); glowCol = coil;
                    break;
                }
                case WeaponId.BurstSmg:
                    GnPut("BurstSmg"); GnPut("SmgBarrels", 14.8f, 0f, 2.2f, mSpinPhase + t * 0.5f);
                    break;
                case WeaponId.DoubleBarrel:
                    if (sdGun && sdOpen > 0.01f) SdBroken(); else GnPut("DoubleBarrel");
                    break;
                default:
                    return false;
            }
            WpPlain();
            return true;
        }

        /// Out of Ammo's knife in the hand at `rh`, its blade along `yaw`: gold through a cut.
        void GnKnife(Vector3 rh, float yaw, bool hot, ref float glow, ref Vector3 glowAt, ref Rgba glowCol)
        {
            WpPlain();
            S3Frame(rh, yaw);
            GnPut("AmmoKnife");
            if (hot)
            {
                wpTint = new Rgba(1.5f, 1.15f, 0.5f);
                glow = 1.1f; glowAt = G(11f, 0f, 0.5f); glowCol = MGold;
            }
            GnPut("AmmoKnifeBlade");
            WpPlain();
        }

        /// A Twin Rifle's mechanical arm, from the shoulder pad to its mount: two segments, a joint at each end (S3MechArm).
        bool GnMechArm(Vector3 pad, Vector3 mount, float side, float fold)
        {
            if (!HeroBlender || WpFind("MechArm", Kit.Soldier) == null)
                return false;
            WpPlain();
            Vector3 elbow = Vector3.Lerp(pad, mount, 0.4f) + new Vector3(-1.5f - fold, side * (4.5f + fold * 0.8f), 7f), on = mount + new Vector3(0f, 0f, 1.5f);
            GnLimb(pad, elbow); GnLimb(elbow, on);
            S3Frame(pad, 0f); GnPut("MechJoint", 0f, 0f, 0f, 0f, 1f, 0f);
            S3Frame(elbow, Mathf.Atan2(on.y - pad.y, on.x - pad.x)); GnPut("MechJoint");
            S3Frame(mount, 0f); GnPut("MechMount");
            return true;
        }

        void GnLimb(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float flat = Mathf.Max(0.01f, Mathf.Sqrt(d.x * d.x + d.y * d.y));
            S3Frame(a, Mathf.Atan2(d.y, d.x));
            GnPut("MechArm", 0f, 0f, 0f, 0f, d.magnitude / 10f, d.z / flat);
        }

        /// The Mender's Bow flat in the left hand (its frame; BowPose3D.cs), its limbs drawn back by the string, which the right hand has at `rh`.
        void GnBow(Vector3 rh, ref float glow, ref Vector3 glowAt)
        {
            const float k = M3Scale / MsHeroU;
            Vector3 hand = gO;
            float draw = Mathf.Clamp01(((rh - hand).magnitude - 5f * BowSize3D) / 12f);
            float unit = mU;
            mU = unit / M3Scale * MsHeroU;
            GnBowPart("BowGrip", hand * k, Vector3.right, BowUp, k * BowSize3D, 1f);
            wpWave = draw;
            for (int s = -1; s <= 1; s += 2)
            {
                bmWarp = gnBend ?? (gnBend = GnBend);
                GnBowPart("BowLimb", hand * k, Vector3.right, BowUp * s, k * BowSize3D, 1f);
                Vector3 tip = (hand + (V3(-5.3f - 3.4f * draw, 0f, 0f) + BowUp * (s * (19f - 1.8f * draw))) * BowSize3D) * k, d = rh * k - tip;
                GnBowPart("BowString", tip, d.normalized, Vector3.right, k, d.magnitude / (10f * k));
            }
            if (draw > 0.2f)  // an arrow on the string
            {
                Vector3 tip = hand + V3(4f, 0f, 0f), d = tip - rh;
                GnBowPart("BowArrow", tip * k, d.normalized, Vector3.forward, k, Mathf.Clamp(d.magnitude / 19f, 0.6f, 1.3f));
                glow = 0.7f; glowAt = tip;
            }
            mU = unit;
        }

        void GnBowPart(string part, Vector3 at, Vector3 x, Vector3 z, float scale, float sx)
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            var warp = bmWarp;
            BmPlace(at, x, z);
            bmWarp = warp;
            bmScale = scale;
            bmTint = Rgba.White; bmHot = default(Rgba);
            var drawn = g.M.Part(part, BmLevel);
            Rgba tint = mTintCol;
            float tintA = mTintA;
            CfWarmUp(drawn, sx);  // (Overdrive: red hot; CardPlainMoves.cs)
            BmDraw(drawn, sx, 0f);
            mTintCol = tint; mTintA = tintA;
            bmHot = default(Rgba);
            bmWarp = null;
        }

        System.Func<Vector3, float, Vector3> gnBend;
        /// A limb bent back the more the nearer its tip.
        Vector3 GnBend(Vector3 v, float w)
        {
            v.x -= wpWave * 3.4f * w * w;
            v.z -= wpWave * 1.8f * w * w;
            return v;
        }
    }
}
