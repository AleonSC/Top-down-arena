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
            if (had == 0 && wpItems.Count > 0 && !SmPlace(p) && WpStanceOf(p, out var st, out float share))
            {
                V2 g = MW(0f, 0f) - wpO;
                bool cast = CmStance(p, out _);  // (SpellMoves.cs: what floats over a palm turns as it likes, so it's carried by the hand's own frame)
                V2 way = mDir * Mathf.Cos(mAng) + mSide * Mathf.Sin(mAng);
                WpTurn(st, new Vector3(g.X, g.Y, cast ? 0f : wpItems[0].At.z), cast ? new Vector3(way.X, way.Y, 0f) : wpItems[0].X, mAim, mU * MsHeroU, false, share);  // (ReadyStance.cs)
                float size = cast ? CmFloat(p) : 1f;
                if (size < 1f)
                    CmShrink(had, WpStancePx(st.R, mAim, mU * MsHeroU), size);
            }
            else if (wpItems.Count > had && HmOn(p))
                HmCarry(p, had);  // (HemoMoves.cs)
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

        /// A bee circling (x, y): its place on the circle, `r` wide, `ahead` the way it flies.
        void WpBee(float x, float y, float z, float a, float r, bool ahead, float scale) =>
            WpPut("Bee", x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z, a + (ahead ? 1.57f : -1.57f), scale, 1f, ahead ? 0.3f : -0.3f);

        /// The Bear Totem from Blender (BearLooks.cs): a fur gauntlet and three claws on each hand, reaching as they rake, and the carved
        /// bear on the back; false: drawn as before.
        bool WpBear(Player p, BearPose left, BearPose right, float glow)
        {
            if (!WpReady || HeroOf(p.Kit) == null || pvMode == 0 && !figOn || WpFind("BearPaw", Kit.Summoner) == null)
                return false;
            if (wpItems.Count > 0 && wpP != p)
                WpFlush();
            wpP = p; wpO = mO; wpOn = true;
            WpPlain();
            wpA = wpBodies.TryGetValue(p.Id, out var b) && b.Alpha > 0.01f ? Mathf.Clamp01(mAlpha / b.Alpha) : 1f;
            MFrame(0f, 0f, 0f, 1f, false);
            wpTint = Rgba.White.Mix(new Rgba(1.35f, 1.2f, 0.95f), glow);
            WpPut("BearMask", -10.5f, 0f, 7f);
            wpTint = Rgba.White;
            for (int h = 0; h < 2; h++)
            {
                var pose = h == 0 ? left : right;
                float phi = pose.Phi, cs = Mathf.Cos(phi), sn = Mathf.Sin(phi), hx = cs * BearHandRadius * 0.8f, hy = sn * BearHandRadius * 0.8f;
                WpArm(h == 0 ? -1 : 1, MW(hx, hy), mDir * cs + mSide * sn);
                wpTint = BearPawTint;
                WpPut("BearPaw", hx, hy, 0f, phi, BearBig);
                wpTint = BearHorn;
                for (int n = 0; n < BearClawN; n++)
                {
                    float k = (n - (BearClawN - 1) * 0.5f) * 1.2f;
                    float a = pose.Swing ? pose.Off + BearTipAngle(pose.Side, pose.Half, pose.F, k) : phi + k * 0.1f, r = Mathf.Lerp(45f, BearTipRadius(pose.Reach, k), pose.Ext);
                    float bx = hx + cs * 7f - sn * k * 4f, by = hy + sn * 7f + cs * k * 4f, dx = Mathf.Cos(a) * r - bx, dy = Mathf.Sin(a) * r - by, wide = 1.9f + 0.4f * pose.Ext;
                    WpPut("BearClaw", bx, by, 1f, Mathf.Atan2(dy, dx), wide, Mathf.Sqrt(dx * dx + dy * dy) / (10.4f * wide), -pose.Side * 1.1f * pose.Ext);
                }
            }
            wpOn = false;
            WpPlain();
            return true;
        }

        void WpHeldParts(Player p, float t)
        {
            float work = SmLit(p, ref t);  // (a Summoner's weapon at work: its light grows and what circles it quickens, SummonerMoves.cs)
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
                    Rgba runes = HammerRunes(q, t);
                    if (HammerMoves(p, out _))  // (StormHammerLook.cs)
                    {
                        if (HammerPlanted(q, HammerCrater(q)))
                        {
                            WpNothing();
                            break;
                        }
                        var h = HammerHeld(p, q);
                        float u = HammerUnit(p);
                        V2 dir = V2.FromAngle(mAim), side = new V2(-dir.Y, dir.X);
                        KtPart("StormHammer", h.R + h.X * h.Slide, h.X, HammerRoll(h), 1f, u, dir, side, h.Size, wpA);
                        wpHot = runes;
                        KtPart("StormRunes", h.R + h.X * h.Slide, h.X, HammerRoll(h), 1f, u, dir, side, h.Size, wpA);
                        break;
                    }
                    WpPut("StormHammer", 0f, 0f, 24f * (k - 1f), ang, k);
                    wpHot = runes;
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


                // the Hemomancer
                case WeaponId.HeartFlail: WpPut("HeartGrip"); break;  // (its heart and chain: HeartFlailLook.cs)
                case WeaponId.TransfusionDarts: WpPut("Transfuser"); break;
                case WeaponId.GoreMortar:
                {
                    float fall = MathX.Fmod(t * 0.9f, 1f);
                    WpPut("GoreMortar"); WpPut("GoreClot", 17.5f, 0f, 0f, 0f, 0.95f + 0.07f * Mathf.Sin(t * 5f), 1f, t * 0.8f);
                    WpPut("BloodDrop", 20f, 0f, -5f - 9f * fall, 0f, 0.8f * (1f - 0.5f * fall), 1f, 0f, 6f);
                    break;
                }
                case WeaponId.LeechTendrils:
                    WpPut("LeechMaw");
                    for (int k = -1; k <= 1; k++)  // three tendrils feeling their way forward, a mouth on each
                    {
                        float px = 4.5f, py = k * 1.4f, pz = 0f;
                        for (int i = 1; i <= 7; i++)
                        {
                            float x = 4.5f + i * 3.3f, y = k * (1.4f + i * 1.5f) + Mathf.Sin(t * 7f + i * 1.1f + k * 2f) * 1.6f * i / 7f, z = Mathf.Sin(t * 5f + i * 0.9f + k * 1.7f) * 1.6f * i / 7f;
                            float len = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py)), wide = 1.15f - 0.06f * i, a = Mathf.Atan2(y - py, x - px);
                            if (i < 7)
                                WpPut("LeechSeg", px, py, pz, a, wide, len / (5f * wide), 0f, (z - pz) / len);
                            else
                                WpPut("LeechHead", px, py, pz, a, 0.9f, 1f, 0f, (z - pz) / len);
                            px = x; py = y; pz = z;
                        }
                    }
                    break;
                case WeaponId.SanguineOrb:
                    WpPut("BloodOrb", 12f, 0f, 2f, t * 1.4f, 1f + 0.03f * Mathf.Sin(t * 4f));
                    for (int i = 0; i < 3; i++)
                    {
                        float a = -t * 2f + i * 2.09f;
                        WpPut("BloodDrop", 12f + Mathf.Cos(a) * 10.5f, Mathf.Sin(a) * 10.5f, 2f + 2f * Mathf.Sin(a * 2f + i), a + 1.57f, 0.8f);
                    }
                    DrawBloodReserve(p, t);
                    break;
                case WeaponId.VeinTether:
                    WpPut("TetherClaw"); WpPut("TetherCore", 7f, 0f, 0.6f, 0f, 1f + 0.1f * Mathf.Max(0f, Mathf.Sin(t * 6f)));
                    break;
                case WeaponId.NeedleSwarm:
                    WpPut("SwarmCore", 9f, 0f, 1f, t * 1.5f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = t * 5f + i * MathX.Tau / 5f;
                        WpPut("SwarmNeedle", 9f + Mathf.Cos(a) * 7f, Mathf.Sin(a) * 7f, 1f + 2.4f * Mathf.Sin(a + i * 2f), a + 1.57f, 0.9f);
                    }
                    break;
                case WeaponId.Implosion:
                {
                    float keep = wpA;
                    WpPut("ImplodeCore", 13f, 0f, 2f, -t * 2.4f);
                    for (int i = 0; i < 3; i++)  // rings of blood drawn into the void
                    {
                        float r = 1f - MathX.Fmod(t * 0.7f + i / 3f, 1f);
                        wpA = keep * Mathf.Clamp01((1f - r) * 3f);
                        WpPut("ImplodeRing", 13f, 0f, 2f + (i - 1) * 1.5f * r, t * (1.4f + i), 0.35f + 1.15f * r, 1f, (i - 1) * 0.4f);
                    }
                    wpA = keep;
                    break;
                }
                case WeaponId.BloodBrawler:
                    WpPut("BrawlPalm");
                    for (int i = 0; i < 4; i++)  // clawed fingers, closing with the move (BloodBrawlerLook.cs)
                    {
                        float long_ = (i == 1 || i == 2 ? 1f : 0.86f) * (1f - 0.35f * bsCurl), y = -3.6f + 2.4f * i, a = (-0.45f + 0.3f * i) * bsSpread, drip = MathX.Fmod(t * 0.85f + i * 0.27f, 1f);
                        WpPut("BrawlFinger", 6.4f - 0.6f * bsCurl, y, 0.3f - bsCurl, a, 1.05f, long_, 0f, -2.6f * bsCurl);
                        WpPut("GrabDrop", 6.4f + 11f * long_ * Mathf.Cos(a), y + 11f * long_ * Mathf.Sin(a), -2f - 9f * drip, 0f, 1f - 0.5f * drip, 1f, 0f, 6f);
                    }
                    WpPut("BrawlFinger", 1.8f, -3.6f, -0.2f, -1.15f * bsSpread, 0.95f, 0.75f * (1f - 0.35f * bsCurl), 0f, -1.4f * bsCurl);
                    break;
                case WeaponId.EmbolusSpears:
                {
                    float g = EsHeldGrow(p, mHeldTube);
                    if (g > 0.01f)
                        WpPut("Embolus", -8f + 8f * g, 0f, 0f, 0f, g);
                    else  // an empty hand: blood beading on the palm
                        WpPut("BloodDrop", 2f, 0f, 3f, 0f, 0.8f + 0.4f * Mathf.Sin(t * 10f + mHeldTube), 1f, 0f, 5f);
                    break;
                }

                // the Summoner
                case WeaponId.HiveCenser:
                    WpPut("HiveCenser");
                    for (int i = 0; i < 5; i++)
                        WpBee(15f, 0f, -8f + (3f + 2f * work) * Mathf.Sin(t * 2.3f + i * 1.9f), t * (2.4f + i * 0.5f) * (i % 2 == 0 ? 1f : -1f) + i * 1.3f, 7.5f + 3.5f * work + 1.5f * Mathf.Sin(t * 4f + i), i % 2 == 0, 0.8f + 0.25f * work);
                    break;
                case WeaponId.HoneybeeStaff:
                {
                    float fall = MathX.Fmod(t * 0.9f, 1f);
                    WpPut("HoneybeeStaff");
                    wpTint = Rgba.White.Mix(new Rgba(1.5f, 1.3f, 0.9f), p.HoneyOn ? 0.6f + 0.3f * Mathf.Sin(t * 30f) : 0f);
                    WpPut("StaffHoney");
                    wpTint = Rgba.White;
                    WpPut("HoneyDrop", 18f, 1f, -7f - 8f * fall, 0f, 1f - 0.5f * fall, 1f, 0f, 6f);
                    WpBee(20f, 0f, 3f, t * 3.4f, 10f + 3f * work, true, 1f);
                    WpBee(20f, 0f, -1f, -t * 2.6f + 2f, 9f + 3f * work, false, 0.85f);
                    break;
                }
                case WeaponId.GolemStaff:
                {
                    float draw = SmDrawn(p), near = 1f - 0.45f * draw;  // (the boulder gathers as it's drawn)
                    WpPut("GolemStaff");
                    wpTint = Rgba.White.Mix(new Rgba(1.7f, 1.3f, 0.9f), Mathf.Max(work * 0.7f, draw));
                    WpPut("GolemCore", 31f, 0f, 0f, 0f, 1f + 0.08f * Mathf.Sin(t * 3f) + 0.25f * work + 0.4f * draw, 1f, t * 0.8f);
                    wpTint = Rgba.White;
                    for (int i = 0; i < 3 + Mathf.RoundToInt(3f * draw); i++)
                    {
                        float a = t * (1.1f + 0.35f * (i / 3)) + i * 2.09f, wide = near * (1f + 0.35f * work * (1f - draw));
                        WpPut("GolemChip", 31f + 3f * Mathf.Sin(t + i), Mathf.Cos(a) * 11f * wide, Mathf.Sin(a) * 9f * wide, a, 1f, 1f, t + i);
                    }
                }
                    break;
                case WeaponId.BoneGuard: WpPut("FemurClub"); WpPut("FemurRunes"); break;
                case WeaponId.WyvernStaff:
                {
                    float cinder = Mathf.Clamp01(p.Cinder / Game.CinderMax);
                    WpPut("WyvernStaff");
                    wpHot = (p.Firing ? Hx(0xff7a3d).Mix(Rgba.White, 0.3f + 0.2f * Mathf.Sin(t * 30f)) : Hx(0x5fe0cf).Mix(Hx(0xffb05a), cinder * 0.5f)).WithAlpha(0.8f);
                    WpPut("WyvernGem", 32f, 0f, -0.5f, 0f, 1.05f + (p.Firing ? 0.12f : 0.05f) * Mathf.Sin(t * (p.Firing ? 30f : 3f)), 1f, t * 1.2f);
                    wpHot = default(Rgba);
                    for (int i = 0; i < 4 && p.Firing; i++)  // flame licking off the gem
                        WpPut("WyvernFire", 34f, (i - 1.5f) * 1.6f, -0.5f, 0.15f * Mathf.Sin(t * 18f + i * 1.7f), 0.7f + 0.3f * Mathf.Sin(t * 14f + i * 1.7f), 1f, t * 9f + i);
                    break;
                }
                case WeaponId.SpriteStaff:
                    WpPut("SpriteStaff");
                    wpTint = Rgba.White.Mix(new Rgba(1.2f, 1.6f, 1.2f), work);
                    WpPut("SpriteCore", 28f, 0f, 0f, t * 1.2f, 1f + 0.08f * Mathf.Sin(t * 4f) + 0.35f * work, 1f, t * 0.7f);
                    wpTint = Rgba.White;
                    for (int i = 0; i < 2; i++)
                    {
                        float a = t * 3f + i * MathX.Pi;
                        WpPut("Sprite", 28f + Mathf.Cos(a) * (10f + 5f * work), Mathf.Sin(a) * (10f + 5f * work), 2f + 2f * Mathf.Sin(t * 5f + i * 2f), a + 1.57f);
                    }
                    break;
                case WeaponId.TreantRod:
                    WpPut("TreantRod");
                    wpTint = Rgba.White.Mix(new Rgba(1.3f, 1.6f, 1.2f), work);
                    WpPut("TreantBud", 29f, 0.3f, 0f, 0f, 1f + 0.1f * Mathf.Sin(t * 3f) + 0.5f * work, 1f, t * 0.6f);  // (it swells before the root goes out)
                    wpTint = Rgba.White;
                    break;
                case WeaponId.SpiritChalk:
                    WpPut("SpiritChalk"); WpPut("ChalkTip", 20.5f, 0f, 0f, 0f, 1f + 0.08f * Mathf.Sin(t * 6f) + 0.5f * work, 1f, t * 2.5f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = t * 3f + i * 2.1f;
                        WpPut("SpiritMote", 23f + 2f * Mathf.Sin(t * 2f + i), Mathf.Cos(a) * (6f + 4f * work), Mathf.Sin(a) * (5f + 3f * work), a);
                    }
                    break;
                case WeaponId.WolfWhistle: WpPut("WolfWhistle"); break;
                case WeaponId.WispLantern:
                    if (WispThrown(p))  // (Lock-Up: the lantern itself is out there, WispMoves.cs)
                    {
                        WpPut("WispStick");
                        break;
                    }
                    WpPut("WispLantern");
                    wpTint = Rgba.White.Mix(new Rgba(1.4f, 1.6f, 1.8f), work);
                    WpPut("WispFlame", 15f, 0f, -7f, t * 1.5f, 0.95f + 0.08f * Mathf.Sin(t * 9f) + 0.5f * work);
                    wpTint = Rgba.White;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = t * 2.5f + i * 2.09f;
                        WpPut("Wisp", 15f + Mathf.Cos(a) * (11f + 4f * work), Mathf.Sin(a) * (11f + 4f * work), -4f + 3f * Mathf.Sin(t * 3f + i * 2f), a + 1.57f);
                    }
                    break;
                case WeaponId.ImpCaller:
                    WpPut("ImpCaller");
                    for (int i = 0; i < 2; i++)
                        WpPut("ImpFlame", 11f + Mathf.Sin(t * 4f + i) * 1.5f + 3f * work, (i == 0 ? -8f : 8f) * (1f - 0.35f * work), 1f + 2f * Mathf.Sin(t * 3f + i * 2f), t * 3f, 0.9f + 0.15f * Mathf.Sin(t * 11f + i * 3f) + 0.7f * work);
                    break;

                // the Arcanist
                case WeaponId.OrbitShards:
                case WeaponId.DancingBlades:
                {
                    Rgba c = p.Weapon.Id == WeaponId.DancingBlades ? ArcGold : ArcViolet;
                    WpPut("AstrolabeRing", 9f, 0f, 3f, t * 0.9f); WpPut("AstrolabeTilt", 9f, 0f, 3f, -t * 1.3f, 1f, 1f, 0.35f * Mathf.Sin(t * 1.1f));
                    wpHot = c.WithAlpha(0.75f);
                    WpPut("ArcRune", 9f, 0f, 3f, t * 1.8f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = -t * 1.3f + i * MathX.Tau / 3f;
                        WpPut("ArcMote", 9f + Mathf.Cos(a) * 12.5f, Mathf.Sin(a) * 12.5f, 3f + 2.5f * Mathf.Sin(t * 2f + i * 2f), a);
                    }
                    break;
                }
                case WeaponId.RiftOrb:  // the orb to throw, over the palm: its ring rocking round it, runes riding outside
                {
                    float bob = 5f + Mathf.Sin(t * 2f);
                    wpHot = ArcLite.WithAlpha(0.8f);
                    WpPut("RiftCore", 10f, 0f, bob, -t * 1.6f);
                    wpHot = ArcGold.WithAlpha(0.6f);
                    WpPut("RiftRing", 10f, 0f, bob, t * 0.9f, 1f, 1f, 0.42f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = t * 2f + i * MathX.Tau / 4f;
                        WpPut("RiftRune", 10f + Mathf.Cos(a) * 12.5f, Mathf.Sin(a) * 12.5f, bob + 2f * Mathf.Sin(t * 2.4f + i * 1.6f), a + t * 3f, 1f, 1f, 0.5f);
                    }
                    break;
                }
                case WeaponId.Grimoire:  // loose pages turning over the palm round the open page's sign, which faces you (the book: MsTome)
                {
                    int page = Game.GrimoirePage(game != null ? game.GrimoireOf(p) : null);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = t * 0.9f + i * MathX.Tau / 3f;
                        WpPut("SpellPage", 10f + Mathf.Cos(a) * 9f, Mathf.Sin(a) * 9f, 5f + 1.4f * Mathf.Sin(t * 1.7f + i * 2f), a, 1f, 1f, 0.12f * Mathf.Sin(t * 1.3f + i), 0.22f);
                    }
                    wpHot = ArcLite.WithAlpha(0.8f);
                    V2 at = MW(10f, 0f);
                    float you = Mathf.Atan2(pvCam.y - at.Y, pvCam.x - at.X) - mAim - mAng;
                    WpPut(page == Game.GrBolt ? "SpellBolt" : page == Game.GrArc ? "SpellArc" : "SpellNova", 10f, 0f, 16f + Mathf.Sin(t * 2f), you, 1.35f);
                    break;
                }
                case WeaponId.GlyphStylus:
                {
                    GlyphModeMend(p, out bool mend);
                    WpPut("GlyphStylus");
                    wpHot = GlyphHot(mend).WithAlpha(0.8f);
                    WpPut("StylusNib");
                    wpHot = GlyphCol(mend).WithAlpha(1f);
                    WpPut("StylusRing", 24f, 0f, 0f, 0f, 1f + 0.12f * Mathf.Sin(t * 6f), 1f, t * 2.4f);
                    break;
                }

                case WeaponId.Stonespear: WpPut("StoneChunk", 10f, 0f, 1f, 0.2f * Mathf.Sin(t * 0.9f), 0.95f); break;
            }
        }
    }
}
