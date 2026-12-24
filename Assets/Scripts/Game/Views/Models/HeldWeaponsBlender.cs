using UnityEngine;

namespace Arena
{
    /// What a player's own hands hold (CharacterModels.cs, DrawHeld: guns, staffs, wands, knives), from Blender in the 3D view: its parts in
    /// the held weapon's frame (the grip at 0, x along the aim: MFrame), with the live cues of each look. WeaponBlender.cs draws them.
    /// Magic with nothing solid to it (a flame or an orb on the palm) keeps the look it has.
    public partial class ArenaApp
    {
        /// The held weapon of `p` from Blender; false: drawn as before.
        bool WpHeld(Player p, float t)
        {
            if (!WpReady || p.Weapon == null || HeroOf(p.Kit) == null || pvMode == 0 && !figOn)
                return false;
            if (wpItems.Count > 0 && wpP != p)
                WpFlush();
            int had = wpItems.Count;
            wpP = p; wpO = mO; wpOn = true;
            WpPlain();
            wpA = wpBodies.TryGetValue(p.Id, out var b) && b.Alpha > 0.01f ? Mathf.Clamp01(mAlpha / b.Alpha) : 1f;
            WpHeldParts(p, t);
            wpOn = false;
            WpPlain();
            bool none = wpNone;
            wpNone = false;
            return none || wpItems.Count > had;
        }

        bool wpNone;
        /// Its hands are empty just now (what they threw is out there).
        void WpNothing() => wpNone = true;

        /// An Engineer's robot tool from Blender (EngineerBotLook.cs), its hands where PvEngineerFigure has them; false: as before.
        bool WpTool(int tool, float ry, float t, float fire)
        {
            var p = figP;
            if (!WpReady || !figOn || p == null || HeroOf(p.Kit) == null || WpFind("RivetGun", Kit.Engineer) == null)
                return false;
            if (wpItems.Count > 0 && wpP != p)
                WpFlush();
            wpP = p; wpO = mO; wpOn = true;
            WpPlain();
            MFrame(0f, 0f, 0f, 1f, false);
            if (tool == 1)  // Iron Fist: punches out
            {
                float punch = fire > 0.6f ? 1f : fire / 0.6f;
                WpPut("IronFist", 13f + 12f * punch, 4f - 3f * punch);
                if (punch > 0.5f)
                    MArc(13f + 12f * punch, 4f - 3f * punch, 9f, -0.9f, 0.9f, 2f, FistAmber.WithAlpha(punch - 0.3f));
            }
            else if (tool == 2)  // Stasis Gun: its rings brighter while held
            {
                WpPut("StasisGun", 11f, 4.5f, 0f, -0.12f);
                wpHot = new Rgba(0f, 0f, 0f).Mix(StasisInk, 0.75f + 0.15f * Mathf.Sin(t * 6f)).Mix(Rgba.White, 0.6f * fire);
                WpPut("StasisGlow", 11f, 4.5f, 0f, -0.12f);
            }
            else if (tool == 4)  // the Bumblebee's remote
            {
                bool on = Mathf.Sin(t * (fire > 0f ? 26f : 6f)) > 0f;
                WpPut("BumbleRemote", 12.5f, 0f, 2f, 0f, 1f, 1f, 0f, 0.25f);
                wpHot = on ? BumPlate : Hx(0x6b5a2a);
                WpPut("BumbleLamp", 12.5f, 0f, 2f, 0f, 1f, 1f, 0f, 0.25f);
            }
            else  // Vector Blade: sweeps from one side to the other on a swipe
            {
                float swing = fire > 0f ? Mathf.Lerp(1.15f, -1.15f, MathX.Clamp01((1f - fire) * 4f)) : 0.75f;
                WpPut("VectorBlade", 12f, 6f, 0f, swing);
            }
            wpOn = false;
            WpPlain();
            return true;
        }

        /// A part at (x, y) of the held frame, `z` over the hand, turned by `ang` there.
        bool WpPut(string part, float x = 0f, float y = 0f, float z = 0f, float ang = 0f, float scale = 1f, float sx = 1f, float roll = 0f, float slope = 0f)
        {
            float a = mAng + (mMir ? -ang : ang), px = mWs * mU, keepZ = wpZ;
            V2 dir = mDir * Mathf.Cos(a) + mSide * Mathf.Sin(a);
            wpZ = keepZ + z * px; wpRoll = mMir ? -roll : roll; wpSlope = slope;
            bool on = WpAdd(part, MW(x, y), dir, px * scale, sx, mMir);
            wpZ = keepZ; wpRoll = wpSlope = 0f;
            return on;
        }

        void WpHeldParts(Player p, float t)
        {
            switch (p.Weapon.Id)
            {
                // the Soldier's Callings
                case WeaponId.SiegeCannon: WpPut("SiegeCannon"); break;
                case WeaponId.SlugBreacher: WpPut("SlugBreacher"); break;
                case WeaponId.NanoSprayer: WpPut("NanoSprayer"); break;
                case WeaponId.RocketPod: WpPut("RocketPod"); break;
                case WeaponId.DefibCannon:
                {
                    float lit = Mathf.Clamp01((float)p.CallingN / Mathf.Max(1, Game.DefibEveryOf(p) - 1));
                    WpPut("DefibCannon");
                    for (int i = 0; i < 3; i++)  // the coils fill as it charges
                    {
                        float on = Mathf.Clamp01(lit * 3f - i);
                        wpHot = new Rgba(0f, 0f, 0f).Mix(on >= 1f && lit >= 0.99f ? Rgba.White.Mix(DefibCyan, 0.5f + 0.5f * Mathf.Sin(t * 40f)) : DefibCyan, 0.35f + 0.65f * on);
                        WpPut("DefibCoil", 8f + i * 5f);
                    }
                    break;
                }
                case WeaponId.Railspike:
                {
                    float c = p.Id == game.MyId ? game.LiveDraw(p) : 0f;
                    WpPut("Railspike"); WpPut("RailspikeSpike", 16f + 9f * c);
                    break;
                }
                case WeaponId.Revolver:
                    GunLook(p, out float kick, out float spin);
                    WpPut("Revolver", -4f * kick, 0f, 1.5f * kick); WpPut("RevolverCylinder", 4.3f - 4f * kick, 0f, 1.6f + 1.5f * kick, 0f, 1f, 1f, spin);
                    break;
                case WeaponId.TwinPistols: WpPut("Pistol"); break;

                // the Elementalist
                case WeaponId.Flamethrower:
                    WpPut("Flamethrower");
                    WpPut("FlamePilot", 26.5f, 0f, 2.4f, 0f, 1f, 1f + 0.18f * Mathf.Sin(t * 20f), t * 9f);
                    FtMarkNozzle(p, 28f, 0f);
                    break;
                case WeaponId.WaterGun:
                    WpPut("WaterGun");
                    FtMarkNozzle(p, 28f, 0f);
                    break;
                case WeaponId.GaleGun:
                    WpPut("GaleGun"); WpPut("GaleFan", 2f, 0f, 3.8f, t * 22f);
                    FtMarkNozzle(p, 29f, 0f);
                    break;
                case WeaponId.StormHammer:
                {
                    var q = HammerPoseOf(p);
                    float ang = fxOn ? q.Ang : 0f, k = fxOn ? q.Scale : 1f;
                    wpA *= fxOn ? q.Vis : 1f;
                    if (wpA < 0.02f)
                        break;
                    WpPut("StormHammer", 0f, 0f, 24f * (k - 1f), ang, k);
                    wpHot = HammerBlue.Mix(Rgba.White, 0.3f + 0.5f * q.Charge * (0.6f + 0.4f * Mathf.Sin(t * 40f))).WithAlpha(1f);
                    WpPut("StormRunes", 0f, 0f, 24f * (k - 1f), ang, k);
                    break;
                }
                case WeaponId.RadiantOrb:
                    WpPut("OrbSun", 12f, 0f, 2f, t * 0.9f); WpPut("OrbRing", 12f, 0f, 2f, t * 1.4f, 1f, 1f, 0.55f + 0.2f * Mathf.Sin(t * 1.1f));
                    break;
                case WeaponId.Fireball:
                    WpPut("OrbFire", 12f, 0f, 2f, t * 4f, 1f + 0.05f * Mathf.Sin(t * 17f));
                    break;
                case WeaponId.Waterball:
                    WpPut("OrbWater", 12f, 0f, 2f, t * 2.6f, 1f + 0.03f * Mathf.Sin(t * 6f), 1f, 0.25f * Mathf.Sin(t * 1.7f));
                    break;
                case WeaponId.Earthball:
                    WpPut("OrbEarth", 12f, 0f, 1f, t * 0.4f);
                    wpHot = new Rgba(1f, 0.66f, 0.25f).Mix(Rgba.White, 0.25f + 0.25f * Mathf.Sin(t * 5f));
                    WpPut("EarthCracks", 12f, 0f, 1f, t * 0.4f);
                    wpHot = default(Rgba);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = t * 2f + i * 2.09f;
                        WpPut("EarthChip", 12f + Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, 1f + 1.5f * Mathf.Sin(t * 3f + i), a * 1.7f);
                    }
                    break;
                case WeaponId.WindClash: WpPut("OrbWind", 9f, 0f, 1f, t * 7f); break;
                case WeaponId.StaticShock:
                {
                    int strike = Mathf.FloorToInt(t * 18f);  // re-struck 18 times a second
                    WpPut("OrbSpark", 9f, 0f, 1f, RodHash(strike * 5 + p.Id * 31) * MathX.Tau, 0.85f + 0.3f * RodHash(strike * 7), 1f, RodHash(strike * 3) * MathX.Tau);
                    break;
                }
                case WeaponId.ChainLight:
                    WpPut("ChainRod"); WpPut("RodArc", 0f, 0f, 0.4f * Mathf.Sin(t * 30f), 0f, 1f, 1f + 0.03f * Mathf.Sin(t * 37f));
                    break;
                case WeaponId.ArcLightning:
                    WpPut("ArcFork"); WpPut("ForkArc", 0f, 0f, 0.5f * Mathf.Sin(t * 35f), 0f, 1f, 1f + 0.04f * Mathf.Sin(t * 41f));
                    break;
                case WeaponId.Nimbus:
                    WpPut("NimbusWand"); WpPut("NimbusCloud", 22f, 0f, 2f + 0.8f * Mathf.Sin(t * 2.2f), 0f, 1f + 0.03f * Mathf.Sin(t * 3f));
                    if (Mathf.Sin(t * 9f) > 0.55f)
                        WpPut("NimbusBolt", 22f, 0f, 2f);
                    break;
                case WeaponId.IceShards:
                    WpPut("IceRing", 12f);
                    for (int i = 0; i < 3; i++)  // three ice shards circling
                    {
                        float a = t * 2f + i * 2.09f;
                        WpPut("IceShard", 12f + Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, Mathf.Sin(t * 3f + i * 2f), a + 1.57f, 1f, 1f, t * 3f);
                    }
                    break;

                // the Ninja
                case WeaponId.FumaShuriken:
                    if (p.FumaStance == 0 && !FumaReturning(p))  // (circling you or on its way back it's drawn in the world: FumaLook.cs)
                        WpPut("Fuma", 12f, 0f, 1f, t * 2f, 0.5f);
                    else
                        WpNothing();
                    break;
                case WeaponId.AcupunctureNeedles:
                    WpPut("BloodNeedle", -1f, 3f, 0.6f, 0.11f);
                    for (int i = -1; i <= 1; i++) WpPut("AcuNeedle", 0f, 0f, 0.8f, i * 0.3f);
                    break;
                case WeaponId.SpiritFan: WpPut("SpiritFan", 0f, 0f, 1f, 0.06f * Mathf.Sin(t * 2f)); break;
                case WeaponId.Ofuda:
                    WpPut("Ofuda", 4f, 0f, 1f, Mathf.Sin(t * 3f) * 0.1f - mAng);
                    WpPut("Ofuda", 14f, -10.5f + Mathf.Sin(t * 2f), 3f + Mathf.Sin(t * 1.6f), -mAng + 0.3f, 0.62f, 1f, 0.3f);
                    WpPut("Ofuda", 18f, 11.5f + Mathf.Sin(t * 2.4f), 3f + Mathf.Sin(t * 1.9f + 1f), -mAng - 0.25f, 0.62f, 1f, -0.3f);
                    break;
                case WeaponId.Shuriken:
                    if (GreatStarHeld(p))  // the Great Star stance: the huge star over your shoulder (GreatStarLook.cs)
                        WpPut("GreatStar", 2f, -15f, 4f, t * 1.6f, 0.75f);
                    else if (!Game.InGreatStar(p))
                        WpPut("Shuriken", 6f, 0f, 1f, t * 4f, 0.65f);
                    else
                        WpNothing();
                    break;
                case WeaponId.DragonFangKunai:
                {
                    float k = KunaiInHand(p);  // gone as it's thrown, flicked back into the hand when the next is ready (DragonFangLook.cs)
                    if (k <= 0f)
                        WpNothing();
                    else
                        WpPut("Kunai", 0f, 0f, 0f, k < 1f ? -(1f - EaseOut3(k)) * 1.4f : 0f, k < 1f ? 0.5f + 0.5f * EaseOut3(k) : 1f);
                    break;
                }
                case WeaponId.TwinTessen:
                {
                    float half = Mathf.Clamp(mHeldTube == 1 ? ttOpenR : ttOpenL, 0.12f, 1.25f) * 75f * Mathf.Deg2Rad;
                    const int leaves = 9;
                    for (int i = 0; i < leaves; i++)  // its leaves slide open over each other
                        WpPut("TessenLeaf", 0f, 0f, 0.14f * i, Mathf.Lerp(-half, half, (i + 0.5f) / leaves), 1.05f);
                    WpPut("TessenGuard", 0f, 0f, 0f, -half, 1.05f); WpPut("TessenGuard", 0f, 0f, 1f, half, 1.05f);
                    break;
                }

                case WeaponId.Stonespear: WpPut("StoneChunk", 10f, 0f, 1f, 0.2f * Mathf.Sin(t * 0.9f), 0.95f); break;
            }
        }
    }
}
