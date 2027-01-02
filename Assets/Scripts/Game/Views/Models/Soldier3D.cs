using UnityEngine;

namespace Arena
{
    /// The 3D Soldier (Docs/Views.md step 5, Dec 9): every Soldier role and its twelve guns as real 3D models in the camera views
    /// (3D, first person: a teammate), in place of the class figure (ClassFigure.cs) and its flat weapon. Built from the solids in
    /// Solids.cs in the body's frame (x along the aim, y right, z up; BodyR 18 units), drawn M3Scale the body like the Engineer:
    ///   body     boots and legs walking (M3Walk), hips, fatigues, a plate carrier and pouches, the role's pack (Tank: a plated
    ///            pack and a stripe in its colour; Healer: the med-pack's white cross; DPS: a slim pack and ammo pouches) and
    ///            shoulder pads (Tank: big plates), the helmet and its dark visor with the cyan slit (Tank: ear plates and a ridge;
    ///            Healer: the white cross and the green halo; DPS: twin lenses and two ribbons streaming back)
    ///   guns     S3Gun builds each in its own frame at the right hand (GBox/GTube; the Twin Rifles ride mechanical arms off the
    ///            shoulder pads, S3MechArm, the hands resting at the hips), with the flat look's poses: the Tank guns'
    ///            kick, pump, heat and lit rib (TankGunPose), the DPS guns' kick, the Railgun's coil charge and the SMG's spin
    ///            (DpsGunPose), the Twin Rifle's spread and the Twin Pistols' hands (TwinSpreadPose, TpHandPose; the solid Soldier's: TwinPistols3D.cs), the Revolver's
    ///            kick and cylinder (GunLook), the bow's draw (LiveDraw), Out of Ammo's bashes and knife (AmmoCompute)
    ///   left     the class figure keeps the Soldier's other weapons (the Callings' guns, Training pistol) and the
    ///            ultimates that hold their own (Rocket Drop, A Literal Tank once it has landed). Top-down is never touched.
    /// Preview: `MYKIT=Soldier,<Role>,<choice> VIEW=3d ZOOM=5 shot.sh x hud`.
    public partial class ArenaApp
    {
        // the gun's frame (body units): its grip and its forward and right directions on the floor
        Vector3 gO, gF, gS;

        static bool HasSoldier3D(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Scattergun: case WeaponId.FlakCannon: case WeaponId.RiotRepeater: case WeaponId.GrenadeLauncher:
                case WeaponId.AirCannon: case WeaponId.Revolver: case WeaponId.MendersBow: case WeaponId.TwinPistols:
                case WeaponId.TwinRifle: case WeaponId.TwinRifleAuto: case WeaponId.OutOfAmmo: case WeaponId.Railgun: case WeaponId.BurstSmg:
                case WeaponId.DoubleBarrel:
                    return true;
            }
            return false;
        }

        /// A Soldier in a camera view, as a 3D model; false: draw it as before (the figure or the card).
        bool PvSoldier3D(Player p, float r, float t, Rgba col)
        {
            if (pvProject && pvMode == 1 && !p.Recruit && !PacSkin && PvHeroes && DtGunner(p))
                return MsHeroOff(p.Disp, p.Def.BodyR) || DzSoldier(p, r, t, col, DtGunnerPose(p).Now, null, true);  // (on the Deployable Turret: DeployTurret3D.cs)
            if (pvProject && pvMode == 1 && p.Kit == Kit.Soldier && !p.Recruit && !PacSkin && PvHeroes && CwOn(p) && !DzOn(p) && !CvOn(p))
                return MsHeroOff(p.Disp, p.Def.BodyR) || CwSoldier(p, r, t, col);  // (a reworked Calling weapon: CallingMoves.cs)
            if (!pvProject || pvMode != 1 || p.Kit != Kit.Soldier || p.Weapon == null || !HasSoldier3D(p.Weapon.Id)
                || Game.RocketOn(p) || Game.FoamOn(p) && !(PvHeroes && HeroBlender) || Game.TankOn(p) && !(PvHeroes && HeroBlender && Game.TankSince(p) < Game.TankDrop) || p.Recruit || PacSkin)
                return false;
            int role = Mathf.Min((int)p.Role, 2);
            if (PvHeroes && MsHeroOff(p.Disp, p.Def.BodyR))
                return true;
            var id = p.Weapon.Id;
            bool ammo = id == WeaponId.OutOfAmmo;
            if (DzOn(p))
                return DzSoldier(p, r, t, col, DzOf(p).K.Now);  // (in one of Bulldoze's charges: BulldozeMoves.cs)
            if (CvOn(p))
                return DzSoldier(p, r, t, col, CvOf(p).K.Now);  // (raising or marching its Deployable Cover: RampartMoves.cs)
            if (MdcOn(p))
                return DzSoldier(p, r, t, col, MdcOf(p).K.Now, MdcOf(p));  // (in one of the Healer Soldier's four: HealerSoldierMoves.cs)
            if (ammo && OaOn(p))
                return OaSoldier(p, r, t, col);  // (its whole body: AmmoMoves.cs)
            if (id == WeaponId.TwinRifle && TgOn(p))
                return TgSoldier(p, r, t, col);  // (TwinRifleMoves.cs)
            if (id == WeaponId.TwinPistols && PmPouring(p))
                return PmSoldier(p, r, t, col);  // (Downpour: PistolMoves.cs)
            if (id == WeaponId.RiotRepeater && RrOn(p))
                return RrSoldier(p, r, t, col);  // (RiotMoves.cs)
            if (id == WeaponId.FlakCannon && FkOn(p))
                return FkSoldier(p, r, t, col);  // (FlakMoves.cs)
            if (id == WeaponId.DoubleBarrel && DqOn(p))
                return DqSoldier(p, r, t, col);  // (DoubleBarrelMoves.cs)
            if (ammo && !PvHeroes)
                return false;
            EngFrame(p.Disp - V2.FromAngle(p.Aim) * (TwinJolt(p) + RailJolt(p)), p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            float wk = (0.8f + 0.2f * mU) / mU, aim = p.Aim;
            if (ammo)
            {
                AmmoBody(p);  // the body turns and leans with the move (OutOfAmmoLook.cs)
                aim = mAim;
                AmmoFx(p, AmmoOf(p));
            }

            // the flat look's poses (they read the game, not the frame)
            TankGunPose(p, out float kick, out float pump, out float heat, out int lit);
            DpsGunPose(p, out float dKick);
            kick += dKick;
            if (id == WeaponId.GrenadeLauncher) kick += GlKick(p);
            float rvKick = 0f, rvSpin = 0f;
            if (id == WeaponId.Revolver) GunLook(p, out rvKick, out rvSpin);
            float rhx = 14f, rhy = 11f, lhx = 14f, lhy = -11f, twist = 0f, climbR = 0f, climbL = 0f;
            if (id == WeaponId.TwinRifle) TwinSpreadPose(p, wk, ref rhx, ref rhy, ref lhx, ref lhy, out twist, out climbR, out climbL);
            else if (id == WeaponId.TwinPistols) TpHandPose(p, wk, ref rhx, ref rhy, ref lhx, ref lhy);
            float headR = 0f, headL = 0f;
            if (id == WeaponId.TwinRifleAuto) TwinAutoPose(p, ref rhx, ref rhy, ref lhx, ref lhy, out headR, out headL);
            else if (ammo) AmmoGunPose(p, ref rhx, ref rhy, ref lhx, ref lhy, out headR, out headL);
            bool mech = id == WeaponId.TwinRifle || id == WeaponId.TwinRifleAuto || ammo;  // the guns ride mechanical arms off the shoulder pads

            if (!PvModelBegin(mO))
                return false;
            float unit = mU;
            bool sculpt = PvHeroes;  // (the 3D view: a sculpted body, SculptedPlayers.cs, its gun recast by the same kit)
            mU *= M3Scale;
            ModelPal K = ModelPals[(int)Kit.Soldier];
            Rgba RC = p.Def.Color;
            float ry = ModelBuild[role][1];
            float wide = role == 0 ? 1.12f : role == 1 ? 1f : 0.92f;
            if (sculpt)
            {
                MsBeginHere(mU, MsHeroEdge(RC));
                HeroLean(p);  // Bodies.cs
            }
            else
            {
                M3Begin();
                S3Body(p, role, K, RC, ry, wide, t);
            }
            msCast = sculpt;

            // the arms to the hands, the gun between them
            Vector3 rh, lh;
            bool onGun = false, bow = id == WeaponId.MendersBow;  // (both hands on one gun)
            float bowDraw3D = 0f, bowUp3D = 0f;
            float z = 18.5f, tilt = id == WeaponId.Railgun ? Mathf.Atan2(mRailClimb, 1f) : 0f;  // (a Railgun's shot throws it up)
            switch (id)
            {
                case WeaponId.TwinRifle: case WeaponId.TwinRifleAuto: case WeaponId.OutOfAmmo:
                    rh = new Vector3(rhx, rhy, 0f) / M3Scale; lh = new Vector3(lhx, lhy, 0f) / M3Scale; rh.z = lh.z = 21f; break;  // the guns' mounts (the muzzles where the streams start, whatever the model's scale)
                case WeaponId.TwinPistols:
                    rh = new Vector3(rhx * 0.8f, rhy * 0.7f, z + 1f); lh = new Vector3(lhx * 0.8f, lhy * 0.7f, z + 1f); break;
                case WeaponId.Revolver:
                    rh = new Vector3(15f - rvKick * 4f, 5f, 21f + rvKick * 2f); lh = new Vector3(1f, -(ry - 1f), 13.5f); break;
                case WeaponId.MendersBow:
                    bowDraw3D = BowDraw3D(p); bowUp3D = BowRaise(p, bowDraw3D);
                    BowHands(bowUp3D, bowDraw3D, out rh, out lh); break;  // (BowPose3D.cs)
                default:
                    rh = new Vector3(10f - kick * 0.6f, 4.5f, z); lh = rh + S3Tilt(S3Fore(id), tilt) - new Vector3(pump, 0f, 0f); onGun = true; break;
            }
            bool foam = Game.FoamOn(p);
            if (foam)
            {
                onGun = true; bow = ammo = mech = false;
            }
            Vector3 gunR = rh, gunL = lh;
            bool sd = SdTick(p, id, role, t, out SdPose aimed);  // (SoldierPose3D.cs)
            if (sd && !mech)
            {
                rh = gunR = sdPose.R / SdK;
                lh = gunL = onGun ? SdLeft(role, foam ? SdWandFore : S3Fore(id) - new Vector3(pump, 0f, 0f)) / SdK : sdPose.L / SdK;
                tilt = 0f;
            }
            S3MarkTips(p, id, sd && !mech ? aimed.R / SdK : gunR, sd && !mech ? aimed.L / SdK : gunL, twist, climbR, climbL, headR, headL);
            if (sd && scClip && id != WeaponId.TwinPistols)  // (Skeet's and Danger Close's point up, Stitch's climbs: ScatterMoves.cs, NadeMoves.cs, SmgMoves.cs)
            {
                SdFrame(aimed.R / SdK, aimed.Yaw, aimed.Pitch); MarkGunTip(p, 1, M3W(id == WeaponId.BurstSmg ? G(19f, 0f, 2.2f) : G(24f, 0f, 2.6f)));
                if (id == WeaponId.Scattergun)
                    ScOf(p).Hand = M3W(lh);
            }
            Vector3 free = Vector3.zero;  // (the others' free hand, throwing or calling)
            float turn = 0f, acting = sd || !sculpt ? 0f : SdGesture(p, bow, rh, lh, 0f, out free, out turn);
            int pose = MsHeroPose(gunR, gunL, true);
            if (sd)
                pose = pose * 31 + SdHash();
            else if (acting > 0f)
                pose = (sdMoveNow != null ? pose * 31 + SdHash() : pose) * 31 + Mathf.RoundToInt(acting * 16f) + 32 * (Mathf.RoundToInt(free.x) + 64 * (Mathf.RoundToInt(free.y) + 64 * Mathf.RoundToInt(free.z)));
            AmmoPose fight = ammo ? AmmoCompute(p, AmmoOf(p), 0f) : null;
            if (ammo)  // (the knife and the guns' headings move too)
                pose = pose * 31 + Mathf.RoundToInt(fight.KRX) + 64 * (Mathf.RoundToInt(fight.KRY) + 64 * (Mathf.RoundToInt(fight.KAk * 12f) + 64 * Mathf.RoundToInt((headR - headL) * 12f)));
            if (tilt != 0f)
                pose = pose * 31 + Mathf.RoundToInt(tilt * 60f);
            if (bow)  // (its rise and turn too)
                pose = pose * 31 + Mathf.RoundToInt(bowUp3D * 24f) + 32 * Mathf.RoundToInt(bowDraw3D * 24f);
            if (sculpt && MsHeroAgain(p.Id, aim, pose))  // (a small one: as it was a frame ago)
            {
                msCast = false;
                if (s3Glows.TryGetValue(p.Id, out var was))
                    S3Glow(was.At, was.Size, was.Col);
                PvModelEnd();
                return true;
            }
            if (mech)  // the soldier's own hands rest at the hips; Out of Ammo's hold the knife and a guard
            {
                rh = ammo ? AmmoHand3D(p, fight) : new Vector3(2.5f, ry - 0.5f, 14f);
                lh = ammo ? new Vector3(fight.KLX * AmmoReach3D, fight.KLY * AmmoReach3D, 21f) : new Vector3(2.5f, -(ry - 0.5f), 14f);
                S3MechArm(new Vector3(-0.5f, ry - 3.2f, 27.5f), gunR, 1f, TwinArmFold(1));
                S3MechArm(new Vector3(-0.5f, -(ry - 3.2f), 27.5f), gunL, -1f, TwinArmFold(0));
            }
            if (sd)
            {
                if (mech) { rh = sdPose.R / SdK; lh = sdPose.L / SdK; }
                SdHold(id);
            }
            else if (bow && sculpt)
            {
                heroRodL = heroRodR = -BowUp; heroElbowR = Vector3.Lerp(Vector3.zero, BowElbow, bowUp3D); heroTwist = BowTwist(bowUp3D) + turn; heroBrace = bowUp3D;
            }
            else
                rh = S3Reach(new Vector3(-0.5f, ry - 2f, 24.5f), rh);  // (a wide pose kept in an arm's length)
            float foreX = lh.x;
            lh = sd || bow && sculpt ? lh : onGun && sculpt ? S3OnGun(role, lh) : S3Reach(new Vector3(-0.5f, -(ry - 2f), 24.5f), lh);
            if (acting > 0f && sdMoveNow != null)  // (a move of the whole body: SoldierCasts.cs)
            {
                SdOwnTurn(bow ? heroTwist : Mathf.Clamp((lh.x - rh.x) * SdK * 0.018f, -0.3f, 0.3f), acting);
            }
            if (acting > 0f)
            {
                if (bow) rh = Vector3.Lerp(rh, free, acting); else lh = Vector3.Lerp(lh, free, acting);
            }
            if (tilt != 0f && onGun)
                lh.z += (lh.x - foreX) * Mathf.Tan(tilt);  // (slid back along the tilted gun)
            if (sculpt)  // (nor in its own body: HeroArms.cs)
            {
                Vector3 outR = rh * SdK, outL = lh * SdK;
                HaGun(WpBodyOf(p.Id), !onGun ? 0f : (sd ? Mathf.Clamp01(sdPose.On) : 1f) * (1f - Mathf.Clamp01(acting)), ref outR, ref outL);
                outR = outR / SdK - rh; outL = outL / SdK - lh;
                rh += outR; lh += outL;
                if (!mech)
                {
                    gunR += outR; gunL += outL; sdPose.R += outR * SdK; sdPose.L += outL * SdK;
                }
            }
            if (sculpt)
            {
                mU = unit * MsHeroU;
                MsHero(p, role, rh * (M3Scale / MsHeroU), lh * (M3Scale / MsHeroU), true, true, t);
                heroRodL = heroRodR = Vector3.right; heroElbowR = Vector3.zero; heroTwist = float.NaN; heroBrace = 0f;
                if (sdOn)
                    SdHeld(p);
                if (sdOn && scClip)
                    ScHeld(p, lh * SdK);
                if (foam)
                    SdSprayer(p, t);
                sdOn = false;
                mU = unit * M3Scale;
                msGloss = 0.7f;
                m3Bias = 0f;
            }
            for (int s = -1; s <= 1 && !sculpt; s += 2)
            {
                var sh = new Vector3(-0.5f, s * (ry - 2f), 24.5f);
                var hand = s > 0 ? rh : lh;
                var elbow = Vector3.Lerp(sh, hand, 0.5f) + new Vector3(-1.5f, s * 2.5f, -4f);
                M3Beam(sh, elbow, 2.6f, K.Sleeve);
                M3Beam(elbow, hand, 2.3f, K.Base);
            }
            float glow = -1f;
            Vector3 glowAt = new Vector3();
            Rgba glowCol = MWhite;
            bool autoAim = id == WeaponId.TwinRifleAuto || ammo, pistols = id == WeaponId.TwinPistols;
            if (foam) { }
            else if (!sculpt || !GnSoldier(p, id, rh, lh, gunR, gunL, autoAim ? headR : pistols ? -twist : mech ? -twist + climbR : 0f, autoAim ? headL : twist - climbL, t, pump, heat, lit, rvSpin, ref glow, ref glowAt, ref glowCol))
            switch (id)  // (its guns from Blender: GunsBlender.cs)
            {
                case WeaponId.TwinRifle:
                    S3Frame(gunR, -twist + climbR); S3TwinRifle(); S3Frame(gunL, twist - climbL); S3TwinRifle(); break;
                case WeaponId.TwinRifleAuto: case WeaponId.OutOfAmmo:
                    S3Frame(gunR, headR); S3TwinRifle(); S3Frame(gunL, headL); S3TwinRifle(); break;
                case WeaponId.TwinPistols:
                    S3Frame(rh, -twist); S3Pistol(); S3Frame(lh, twist); S3Pistol(); break;
                case WeaponId.MendersBow:
                    S3Frame(lh, 0f); S3Bow(p, rh, ref glow, ref glowAt); glowCol = Hx(0x9dffcf); break;
                default:
                    S3Frame(rh, 0f);
                    S3Gun(id, t, pump, heat, lit, rvSpin, ref glow, ref glowAt, ref glowCol);
                    break;
            }
            if (ammo)
                GnKnife(rh, fight.KAk, fight.Glow, ref glow, ref glowAt, ref glowCol);
            if (sculpt)
            {
                msCast = false;
                sdGun = false;
                MsEnd(MsHeroKey(p.Id, 0), aim, pose);
                s3Glows[p.Id] = new S3GlowAt { At = glowAt, Size = glow, Col = glowCol };
            }
            else
            {
                M3Box(rh.x, rh.y, rh.z, 2.4f, 2.4f, 2.4f, K.Glove);
                M3Box(lh.x, lh.y, lh.z, 2.4f, 2.4f, 2.4f, K.Glove);
                M3Flush();
            }

            S3Glow(glowAt, glow, glowCol);
            PvModelEnd();
            return true;
        }

        struct S3GlowAt { public Vector3 At; public float Size; public Rgba Col; }
        readonly System.Collections.Generic.Dictionary<int, S3GlowAt> s3Glows = new System.Collections.Generic.Dictionary<int, S3GlowAt>();  // by player, from when its figure was last built

        /// A glowing part (the Railgun's charge, the Air Cannon's mouth, a healing arrow), an upright sprite.
        void S3Glow(Vector3 at, float size, Rgba col)
        {
            if (size <= 0f)
                return;
            PvSpriteAtBody(at);
            Circle(pvAnchor, 4f * mU * size, Mc(col.WithAlpha(0.22f)), 12);
            Circle(pvAnchor, 1.4f * mU * size, Mc(MWhite.WithAlpha(0.85f)), 8);
        }

        /// The hand moved in to an arm's length from the shoulder.
        static Vector3 S3Reach(Vector3 shoulder, Vector3 hand)
        {
            const float arm = 19f;
            Vector3 d = hand - shoulder;
            return d.magnitude > arm ? shoulder + d.normalized * arm : hand;
        }

        /// Where the front hand closes on a two-handed gun, from its grip (body units: along it, to its right, up): its pump, foregrip or fore-end.
        static Vector3 S3Fore(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Scattergun: return new Vector3(12.5f, 0f, 0.4f);
                case WeaponId.FlakCannon: return new Vector3(9.6f, 0f, 8.6f);  // (its carry handle)
                case WeaponId.RiotRepeater: return new Vector3(11.4f, 0f, -1.4f);
                case WeaponId.GrenadeLauncher: return new Vector3(13.4f, 0f, -2.6f);
                case WeaponId.AirCannon: return new Vector3(7f, 0f, -3f);
                case WeaponId.Railgun: return new Vector3(15.6f, 0f, -1f);
                case WeaponId.BurstSmg: return new Vector3(11f, 0f, -2.4f);
                case WeaponId.DoubleBarrel: return new Vector3(12f, 0f, 0.2f);
            }
            return new Vector3(10f, 0f, 0f);
        }

        /// The front hand of a gun held along x, slid back along it to where the sculpted figure's left arm gets (its shoulders turned into the
        /// aim: BmHero), so it never leaves the gun.
        static Vector3 S3OnGun(int role, Vector3 hand)
        {
            const float k = MsHeroU / M3Scale, arm = 27.5f * k;
            Vector3 sh = new Vector3(10.4f * HeroWide[role] * 0.295f, -10.4f * HeroWide[role] * 0.955f, 31.5f) * k;
            float dy = hand.y - sh.y, dz = hand.z - sh.z;
            hand.x = Mathf.Min(hand.x, sh.x + Mathf.Sqrt(Mathf.Max(0f, arm * arm - dy * dy - dz * dz)));
            return hand;
        }

        // ---- the body ----

        void S3Body(Player p, int role, ModelPal K, Rgba RC, float ry, float wide, float t)
        {
            float w = Mathf.Sin(t * 3f) * 1.4f;
            Rgba boot = Hx(0x23261f), strap = K.Dark.Mix(Hx(0x101410), 0.3f);

            // legs and boots, swinging along the move; knee pads
            M3Walk(p.Id, out float swing, out float amt, out V2 mv);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 4.5f * amt;
                float ox = mv.X * k, oy = mv.Y * k, lift = Mathf.Max(0f, swing * s) * 2f * amt;
                M3Box(ox * 0.5f, s * 4.6f * wide + oy * 0.5f, 7.5f, 3.1f, 2.9f, 4.6f, K.Sleeve);
                m3Bias = 0.3f;
                M3Box(ox * 0.5f + 3.2f, s * 4.6f * wide + oy * 0.5f, 7.8f, 0.6f, 2.2f, 1.6f, K.Dark);
                m3Bias = 0f;
                M3Box(ox + 1f, s * 4.6f * wide + oy, 1.8f + lift, 4.4f, 3.2f, 1.8f, boot);
            }

            // hips and belt, the fatigues, the plate carrier front and back
            M3Box(-0.5f, 0f, 12.5f, 5f * wide, 8f * wide, 2.2f, K.Dark);
            M3Box(-0.5f, 0f, 19.5f, 5.6f * wide, ry - 2.5f, 6.2f, K.Base);
            m3Bias = 0.3f;
            M3Box(-0.5f, 0f, 14.4f, 5.8f * wide, ry - 2.3f, 0.8f, strap);
            float plate = role == 0 ? 1.4f : 0.8f;
            M3Box(5.1f * wide + plate * 0.5f, 0f, 20.5f, plate, ry - 4.5f, 5f, K.Dark);
            if (role == 0)
                M3Box(5.1f * wide + plate + 0.25f, 0f, 22.5f, 0.3f, ry - 5.5f, 0.9f, RC, false);  // the Tank's stripe across the chest
            m3Bias = 0.6f;
            int pouches = role == 2 ? 3 : 2;
            for (int i = 0; i < pouches; i++)
            {
                float y = (i - (pouches - 1) * 0.5f) * 3.6f;
                M3Box(5.6f * wide + plate + 0.6f, y, 17.2f, 0.9f, 1.5f, 1.8f, K.Sleeve);
            }
            m3Bias = 0f;

            // the pack on the back
            if (role == 0)
            {
                M3Box(-9.6f, 0f, 20f, 3.4f, 7.6f, 6.6f, K.Dark);
                m3Bias = 0.3f;
                M3Box(-13.1f, 0f, 20f, 0.3f, 6.4f, 5.4f, K.Base);
                M3Box(-13.5f, 0f, 20f, 0.3f, 1.4f, 6f, RC, false);
                m3Bias = 0f;
                M3Box(-9.6f, 0f, 27.4f, 3f, 6.8f, 0.8f, K.Sleeve);  // the bedroll's strap plate on top
            }
            else if (role == 1)
            {
                M3Box(-9f, 0f, 20f, 3f, 6.4f, 5.6f, K.Base);
                m3Bias = 0.3f;
                M3Box(-12.1f, 0f, 20f, 0.3f, 3.6f, 1.1f, MWhite, false);
                M3Box(-12.1f, 0f, 20f, 0.3f, 1.1f, 3.6f, MWhite, false);
                m3Bias = 0f;
            }
            else
            {
                M3Box(-8.4f, 0f, 20f, 2.4f, 5.4f, 5.4f, K.Base);
                m3Bias = 0.3f;
                M3Box(-10.9f, 0f, 20f, 0.3f, 0.7f, 4.6f, RC, false);
                m3Bias = 0f;
                for (int s = -1; s <= 1; s += 2)
                    M3Box(-6.5f, s * (ry - 1.5f), 15.5f, 2.4f, 1.3f, 1.8f, Hx(0x333b44));
            }
            if (p.Weapon.Id == WeaponId.MendersBow)  // the quiver over the shoulder, fletchings out of its top
            {
                M3Tube(new Vector3(-11f, 3.5f, 13f), new Vector3(-12.5f, 6.5f, 30f), 2.4f, 2.6f, 8, Hx(0x59603f));
                for (int i = 0; i < 3; i++)
                    M3Box(-12.6f + i * 0.6f, 5.4f + i * 1.1f, 31.5f, 0.4f, 0.4f, 1.8f, i == 1 ? Hx(0x9dffcf) : MWhite, false);
            }

            // shoulder pads in the role's colour (the Tank's are big plates over dark ones)
            for (int s = -1; s <= 1; s += 2)
            {
                if (role == 0)
                {
                    M3Box(-0.5f, s * (ry - 2.6f), 26.2f, 5.2f, 4.2f, 1.2f, K.Dark);
                    M3Box(-0.5f, s * (ry - 2.4f), 27.4f, 4.6f, 3.8f, 0.8f, RC);
                }
                else
                    M3Box(-0.5f, s * (ry - 3f), 26.6f, role == 1 ? 4.2f : 3.6f, 3f, 1.1f, RC);
            }

            // the head: collar, the helmet (brim and dome), the dark visor and its cyan slit
            float hx = ModelBuild[role][3];
            Rgba visor = Hx(0x10161c), slit = Hx(0x7bd0ff);
            M3Box(hx - 1f, 0f, 27.6f, 3.8f, 4.6f, 1.1f, K.Dark);
            M3Box(hx, 0f, 31.4f, 4.2f, 4.4f, 3.6f, K.Dark);
            m3Bias = 0.3f;
            M3Box(hx + 4.4f, 0f, 31.8f, 0.5f, 3.8f, 2.3f, visor, false);
            m3Bias = 0.6f;
            if (role == 2)
                for (int s = -1; s <= 1; s += 2) M3Box(hx + 4.9f, s * 1.9f, 32f, 0.2f, 1.2f, 1.1f, slit, false);
            else
                M3Box(hx + 4.9f, 0f, 32.2f, 0.2f, 3f, 0.45f, slit, false);
            m3Bias = 0f;
            M3Cyl(hx - 0.3f, 0f, 34.2f, 6.2f, 6.2f, 1.1f, 16, K.Dark);
            M3Cyl(hx - 0.3f, 0f, 35.2f, 5.6f, 3.4f, 4.4f, 16, K.Base);
            if (role == 0)
            {
                for (int s = -1; s <= 1; s += 2) M3Box(hx - 0.5f, s * 5.2f, 32.2f, 2.8f, 0.8f, 2.6f, K.Dark);  // ear plates
                M3Box(hx - 0.5f, 0f, 39.7f, 4.2f, 0.9f, 0.5f, RC, false);  // the ridge
            }
            else if (role == 1)
            {
                M3Box(hx - 0.3f, 0f, 39.7f, 2.4f, 0.7f, 0.2f, MWhite, false);
                M3Box(hx - 0.3f, 0f, 39.7f, 0.7f, 2.4f, 0.2f, MWhite, false);
                S3Halo(hx - 0.3f, 42.5f, 6.4f, new Rgba(0.35f, 1f, 0.55f, 0.8f), t);
            }
            else
            {
                for (int s = -1; s <= 1; s += 2)  // two ribbons streaming back from the helmet, swaying
                {
                    var a = new Vector3(hx - 5f, s * 2f, 35.6f);
                    var b = new Vector3(hx - 11f - w, s * 3.2f, 32.5f);
                    var c = new Vector3(hx - 16f - w * 1.5f, s * 4f, 29f + w * 0.5f);
                    M3Beam(a, b, 0.7f, RC);
                    M3Beam(b, c, 0.6f, RC);
                }
            }
        }

        /// The healer's halo: a ring of glowing segments over the helmet.
        void S3Halo(float x, float z, float rad, Rgba col, float t)
        {
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a0 = MathX.Tau * i / n + t * 0.6f, a1 = a0 + MathX.Tau / n * 0.7f;
                var a = new Vector3(x + Mathf.Cos(a0) * rad, Mathf.Sin(a0) * rad, z);
                var b = new Vector3(x + Mathf.Cos(a1) * rad, Mathf.Sin(a1) * rad, z);
                Vector3 d = b - a, ax = d.normalized, ay = Vector3.Cross(Vector3.forward, ax);
                M3OBox((a + b) * 0.5f, ax, ay, Vector3.forward, new Vector3(d.magnitude * 0.5f, 0.45f, 0.35f), col, false);
            }
        }

        // ---- the guns: each in its own frame (x forward from the grip, y right, z up) ----

        void S3Frame(Vector3 grip, float yaw)
        {
            gO = grip;
            gF = new Vector3(Mathf.Cos(yaw), Mathf.Sin(yaw), 0f);
            gS = new Vector3(-gF.y, gF.x, 0f);
            gU = Vector3.forward;
        }

        Vector3 G(float x, float y, float z) => gO + gF * x + gS * y + gU * z;

        void GBox(float x, float y, float z, float hx, float hy, float hz, Rgba col, bool lit = true) =>
            M3OBox(G(x, y, z), gF, gS, Vector3.forward, new Vector3(hx, hy, hz), col, lit);

        void GTube(float x0, float x1, float y, float z, float r0, float r1, int n, Rgba col, bool lit = true, float phase = 0f) =>
            M3Tube(G(x0, y, z), G(x1, y, z), r0, r1, n, col, lit, phase);

        /// Where each gun's barrel ends (GunMuzzle.cs: its shots leave from there): the ends of S3Gun's barrels, in the frames PvSoldier3D holds them in.
        void S3MarkTips(Player p, WeaponId id, Vector3 rh, Vector3 lh, float twist, float climbR, float climbL, float headR, float headL)
        {
            switch (id)
            {
                case WeaponId.TwinRifle: S3Tip(p, 1, rh, -twist + climbR, 20f, 0f, 2f); S3Tip(p, 0, lh, twist - climbL, 20f, 0f, 2f); break;
                case WeaponId.TwinRifleAuto: case WeaponId.OutOfAmmo: S3Tip(p, 1, rh, headR, 20f, 0f, 2f); S3Tip(p, 0, lh, headL, 20f, 0f, 2f); break;
                case WeaponId.TwinPistols: S3Tip(p, 1, rh, -twist, 8f, 0f, 1.8f); S3Tip(p, 0, lh, twist, 8f, 0f, 1.8f); break;
                case WeaponId.DoubleBarrel: S3Tip(p, 1, rh, 0f, 24f, 1.3f, 2.4f); S3Tip(p, 0, rh, 0f, 24f, -1.3f, 2.4f); break;
                case WeaponId.MendersBow: S3Tip(p, 1, lh, 0f, 4f, 0f, 0f); break;  // (the arrow's head on the string)
                case WeaponId.Scattergun: S3Tip(p, 1, rh, 0f, 24f, 0f, 2.6f); break;
                case WeaponId.FlakCannon: S3Tip(p, 1, rh, 0f, 26f, 0f, 2.4f); break;
                case WeaponId.RiotRepeater: S3Tip(p, 1, rh, 0f, 25f, 0f, 1.8f); break;
                case WeaponId.GrenadeLauncher: S3Tip(p, 1, rh, 0f, 22f, 0f, 2.6f); break;
                case WeaponId.AirCannon: S3Tip(p, 1, rh, 0f, 18f, 0f, 2.2f); break;
                case WeaponId.Revolver: S3Tip(p, 1, rh, 0f, 15f, 0f, 2.2f); break;
                case WeaponId.Railgun: S3Tip(p, 1, rh, 0f, 32f, 0f, 2.4f); break;
                case WeaponId.BurstSmg: S3Tip(p, 1, rh, 0f, 19f, 0f, 2.2f); break;
            }
        }

        /// A point of a gun's frame once its muzzle is tilted `up` (radians) about the grip.
        static Vector3 S3Tilt(Vector3 v, float up)
        {
            float c = Mathf.Cos(up), s = Mathf.Sin(up);
            return new Vector3(v.x * c - v.z * s, v.y, v.x * s + v.z * c);
        }

        void S3Tip(Player p, int gun, Vector3 grip, float yaw, float x, float y, float z)
        {
            S3Frame(grip, yaw);
            MarkGunTip(p, gun, M3W(G(x, y, z)));
        }

        /// A two-handed gun or the Revolver at the right hand. `glow` > 0 asks for a glowing sprite at glowAt (its size).
        void S3Gun(WeaponId id, float t, float pump, float heat, int lit, float spin, ref float glow, ref Vector3 glowAt, ref Rgba glowCol)
        {
            Rgba dark = MDark, gun = Hx(0x55606e), black = Hx(0x1b2026);
            GBox(0f, 0f, -2.6f, 1.4f, 1.2f, 2.6f, black);  // the pistol grip under the hand
            switch (id)
            {
                case WeaponId.Scattergun:
                    GBox(-7f, 0f, 1.4f, 5.5f, 1.4f, 2f, MWood);
                    GBox(3f, 0f, 1.8f, 5f, 2f, 2.4f, dark);
                    for (int s = -1; s <= 1; s += 2) GTube(7f, 24f, s * 1.1f, 2.6f, 1.1f, 1.1f, 8, MSteel);
                    GTube(10f - pump, 17f - pump, 0f, 0.6f, 1.9f, 1.9f, 8, MWood);  // the pump
                    break;
                case WeaponId.FlakCannon:
                {
                    var band = Hx(0xff9d3a).Mix(new Rgba(1f, 0.95f, 0.75f), heat * 0.7f);
                    GBox(-3f, 0f, 2f, 5f, 2.6f, 3f, dark);
                    GTube(2f, 22f, 0f, 2.4f, 4f, 4.6f, 12, gun);
                    GTube(21f, 26f, 0f, 2.4f, 4.6f, 6.4f, 12, gun);  // the flared muzzle
                    GTube(9f, 10.2f, 0f, 2.4f, 4.5f, 4.5f, 12, band, heat < 0.1f);
                    GTube(16f, 17.2f, 0f, 2.4f, 4.7f, 4.7f, 12, band, heat < 0.1f);
                    GTube(4f, 8f, -5f, -0.5f, 3.4f, 3.4f, 10, Hx(0x3b4350));  // the drum on the left
                    if (heat > 0.1f) { glow = 0.6f + heat; glowAt = G(26.5f, 0f, 2.4f); glowCol = new Rgba(1f, 0.48f, 0.24f); }
                    break;
                }
                case WeaponId.RiotRepeater:
                    GBox(-6f, 0f, 1.4f, 4f, 1.3f, 1.8f, MWood);
                    GBox(8f, 0f, 1.8f, 10f, 1.8f, 2.2f, dark);
                    GBox(9f, 0f, 2.2f, 6f, 3f, 3f, Hx(0x4c5a68));  // the shroud
                    m3Bias = 0.4f;
                    for (int i = 0; i < 4; i++)
                        GBox(5.4f + i * 2.4f, 0f, 5.3f, 0.45f, 2.6f, 0.2f, i == lit ? Hx(0x7bd8ff) : black, i != lit);
                    m3Bias = 0f;
                    GTube(18f, 25f, 0f, 1.8f, 1.1f, 1.1f, 8, MSteel);
                    GBox(6f, 0f, -2f, 1.6f, 1.2f, 2.6f, black);  // the magazine
                    break;
                case WeaponId.GrenadeLauncher:
                {
                    GBox(-7f, 0f, 1.2f, 5f, 1.4f, 2f, MWood);
                    GBox(1f, 0f, 2f, 3.5f, 2f, 2.6f, dark);
                    GTube(4f, 11f, 0f, 2f, 5.2f, 5.2f, 12, Hx(0x2a2f36), true, spin);  // the drum
                    for (int i = 0; i < 6; i++)
                    {
                        float a = MathX.Tau * i / 6f + t * 0.4f;
                        GTube(10.4f, 11.3f, Mathf.Cos(a) * 3.2f, 2f + Mathf.Sin(a) * 3.2f, 1.3f, 1.3f, 6, Hx(0xd8532e), false);  // the shells' caps
                    }
                    GTube(3.6f, 4.2f, 0f, 2f, 5.6f, 5.6f, 12, MGold);
                    GTube(11f, 22f, 0f, 2.6f, 2.4f, 2.4f, 10, gun);
                    GBox(13f, 0f, -0.8f, 2.6f, 1.2f, 1.2f, black);  // the foregrip
                    break;
                }
                case WeaponId.AirCannon:
                {
                    GBox(-1f, 0f, 2f, 4f, 2f, 2.6f, dark);
                    GTube(3f, 9f, 0f, 2.2f, 2.8f, 3.4f, 10, Hx(0x3d6b5a));
                    GTube(9f, 18f, 0f, 2.2f, 3.4f, 8.5f, 14, Hx(0x3d6b5a));  // the horn
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = 11f + i * 2.4f, rr = 4f + i * 1.45f;
                        GTube(x, x + 0.5f, 0f, 2.2f, rr + 0.3f, rr + 0.3f, 14, Hx(0x9dffcf).Mix(MWhite, i == (int)(t * 4f) % 3 ? 0.5f : 0f), false);
                    }
                    glow = 0.8f + 0.3f * pulse; glowAt = G(15f, 0f, 2.2f); glowCol = Hx(0x9dffcf);
                    break;
                }
                case WeaponId.Revolver:
                    GBox(-1f, 0f, -2.2f, 1.6f, 1.1f, 2.6f, MWood);
                    GBox(3f, 0f, 1.6f, 3.4f, 1.2f, 1.8f, dark);
                    GTube(2.4f, 6.4f, 0f, 1.6f, 2.4f, 2.4f, 8, Hx(0x6a7685), true, spin);  // the cylinder
                    GTube(6f, 15f, 0f, 2.2f, 1.1f, 1.1f, 8, MSteel);
                    GBox(14.4f, 0f, 3.6f, 0.4f, 0.3f, 0.5f, MSteel);  // the front sight
                    GBox(-0.6f, 0f, 3.6f, 0.8f, 0.5f, 0.7f, MSteel);  // the hammer
                    break;
                case WeaponId.Railgun:
                {
                    float ch = Mathf.Clamp01(mCharge);
                    var coil = Hx(0x52c9ff);
                    GBox(-5f, 0f, 1.6f, 4.5f, 1.6f, 2.2f, dark);
                    GBox(4f, 0f, 2f, 5f, 2.2f, 2.6f, Hx(0x2a2f36));
                    for (int s = -1; s <= 1; s += 2) GBox(19f, s * 2.4f, 2.4f, 13f, 0.7f, 1.4f, MSteel);  // the rails
                    GBox(19f, 0f, 2.4f, 12.5f, 0.35f, 0.35f, Hx(0xbff3ff).Mix(MWhite, ch), false);  // the core between them
                    for (int i = 0; i < 3; i++)
                    {
                        float on = Mathf.Clamp01(ch * 3f - i);
                        GTube(10f + i * 7f, 11.6f + i * 7f, 0f, 2.4f, 4f, 4f, 10, coil.Mix(MWhite, on * 0.6f), on < 0.05f);
                    }
                    glow = 0.5f + ch; glowAt = G(32f, 0f, 2.4f); glowCol = coil;
                    break;
                }
                case WeaponId.BurstSmg:
                {
                    GBox(-3f, 0f, 1.4f, 3f, 1.3f, 1.8f, dark);
                    GBox(4f, 0f, 2f, 5f, 2f, 2.6f, Hx(0x4a5560));
                    GBox(4f, 0f, -2.5f, 1.4f, 1.1f, 3f, Hx(0x22272e));  // the magazine
                    float ph = mSpinPhase + t * 0.5f;
                    GTube(9f, 10f, 0f, 2.2f, 2.6f, 2.6f, 10, dark);
                    for (int i = 0; i < 3; i++)  // three barrels turning round the axis
                    {
                        float a = ph + MathX.Tau * i / 3f;
                        GTube(9.5f, 19f, Mathf.Cos(a) * 1.4f, 2.2f + Mathf.Sin(a) * 1.4f, 0.7f, 0.7f, 6, MSteel);
                    }
                    GTube(17f, 18f, 0f, 2.2f, 2.4f, 2.4f, 10, dark);
                    break;
                }
                case WeaponId.DoubleBarrel:
                    GBox(-7f, 0f, 1f, 5.5f, 1.4f, 2f, MWood);
                    GBox(2f, 0f, 1.8f, 3.6f, 2.2f, 2.4f, MSteel.Mix(MDark, 0.6f));
                    for (int s = -1; s <= 1; s += 2) GTube(5f, 24f, s * 1.3f, 2.4f, 1.3f, 1.3f, 8, Hx(0x2a2f36));
                    GBox(12f, 0f, 0.6f, 4f, 2f, 1f, MWood);  // the fore-end
                    GBox(23.4f, 0f, 2.4f, 0.4f, 2.6f, 1.4f, MGold);  // the muzzle band
                    break;
            }
        }

        /// A mechanical arm from the shoulder pad to a Twin Rifle's mount: a servo on the pad, an upper arm raised and out, an
        /// elbow joint with a cyan light, a forearm with a piston down to the mount; the elbow folds with the gun's kick.
        void S3MechArm(Vector3 pad, Vector3 mount, float side, float fold)
        {
            if (msCast && GnMechArm(pad, mount, side, fold))
                return;
            Rgba metal = Hx(0x3a4250), steel = MSteel.Mix(MDark, 0.35f), light = Hx(0x7bd0ff);
            Vector3 up = mount - pad;
            Vector3 elbow = Vector3.Lerp(pad, mount, 0.4f) + new Vector3(-1.5f - fold, side * (4.5f + fold * 0.8f), 7f);
            Vector3 jointAx = new Vector3(-up.y, up.x, 0f).normalized * 1.6f;  // the joints turn across the arm
            M3Tube(pad - new Vector3(0f, side * 1.8f, 0f), pad + new Vector3(0f, side * 1.8f, 0f), 2.4f, 2.4f, 10, metal);  // the servo
            M3Beam(pad, elbow, 1.6f, metal);
            M3Tube(elbow - jointAx, elbow + jointAx, 1.9f, 1.9f, 10, steel);
            m3Bias = 0.3f;
            M3Box(elbow.x, elbow.y, elbow.z + 1.9f, 0.5f, 0.5f, 0.2f, light, false);
            m3Bias = 0f;
            M3Beam(elbow, mount + new Vector3(0f, 0f, 1.5f), 1.3f, metal);
            Vector3 mid = Vector3.Lerp(elbow, mount, 0.5f) + new Vector3(0f, side * 1.4f, -1.2f);
            M3Beam(Vector3.Lerp(elbow, mount, 0.15f) + new Vector3(0f, side * 1.2f, -1f), mid, 0.6f, steel);  // the piston
            M3Box(mount.x, mount.y, mount.z + 1.2f, 1.6f, 1.6f, 1.2f, metal);  // the mount clamp
        }

        /// One of the Twin Rifles, on its mount.
        void S3TwinRifle()
        {
            GBox(-6f, 0f, 1.2f, 4f, 1.1f, 1.6f, MWood);
            GBox(4f, 0f, 1.6f, 6f, 1.5f, 2f, MDark);
            GTube(10f, 20f, 0f, 2f, 0.9f, 0.9f, 8, MSteel);
            GBox(4f, 0f, 4.4f, 3f, 0.9f, 0.9f, Hx(0x7bd0ff), false);  // the scope
        }

        /// One of the Twin Pistols, at the hand.
        void S3Pistol()
        {
            GBox(0f, 0f, -2.2f, 1.2f, 1f, 2.2f, Hx(0x1b2026));
            GBox(3.4f, 0f, 1.2f, 4.4f, 1.1f, 1.3f, MDark);
            GBox(3.6f, 0f, 2.8f, 4.6f, 1f, 0.6f, MSteel);  // the slide
            GBox(7.6f, 0f, 3.5f, 0.3f, 0.25f, 0.3f, Hx(0xff5a5a), false);  // the laser's lens
        }

        /// The Mender's Bow held flat in the left hand (BowPose3D.cs), the string to the right hand, an arrow nocked while drawn.
        void S3Bow(Player p, Vector3 rh, ref float glow, ref Vector3 glowAt)
        {
            const int segs = 5;
            const float half = 19f * BowSize3D;
            Vector3 top = new Vector3(), bot = new Vector3();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 prev = G(0f, 0f, 0f);
                for (int i = 1; i <= segs; i++)  // each limb curves back to its tip
                {
                    float k = (float)i / segs, h = half * k;
                    Vector3 pt = G(-5.5f * BowSize3D * k * k, s * h * BowUp.y, s * h * BowUp.z);
                    M3Beam(prev, pt, 1.1f - 0.4f * k, MWood);
                    prev = pt;
                }
                M3Box(prev.x, prev.y, prev.z, 0.8f, 0.8f, 0.8f, MGold);
                if (s < 0) bot = prev; else top = prev;
            }
            M3Beam(gO - BowUp * 3f, gO + BowUp * 3f, 1.3f, Hx(0x3a2a1c));  // the grip wrap
            Rgba str = new Rgba(1f, 1f, 1f, 0.9f);
            M3Beam(top, rh, 0.25f, str);
            M3Beam(bot, rh, 0.25f, str);
            if ((rh - gO).magnitude > 5f * BowSize3D + 2f)  // drawn: an arrow on the string
            {
                Vector3 tip = G(4f, 0f, 0f);
                M3Beam(rh, tip, 0.35f, MBone);
                M3Box(tip.x, tip.y, tip.z, 0.7f, 0.7f, 0.7f, Hx(0x9dffcf), false);
                glow = 0.7f; glowAt = tip;
            }
        }
    }
}
