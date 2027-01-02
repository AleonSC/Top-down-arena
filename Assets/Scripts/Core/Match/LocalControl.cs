using System;
using System.IO;

namespace Arena
{
    // Your own player, run on your machine each tick: movement, dashes, aiming, firing and ability keys, and the arena's edges.
    public partial class Game
    {
        readonly bool[] heldScratch = new bool[5];  // LocalControl's ability keys this tick

        /// Set by the front end each frame: your controls are held (a run launching: you can't move, dash, shoot, parry or
        /// use abilities until the fight starts; LaunchIntro.cs). Your own game only.
        public bool HoldControls;

        void LocalControl(float dt, PlayerInput input)
        {
            var me = Me;
            if (me == null)
                return;
            if (!IsHost)
                TickSlots(me, dt);  // the host ticks everyone's slots in TickPlayers
            V2 move = input.Move.LimitLength(1f);
            V2 aimAt = input.AimAt;
            V2 before = me.Pos;
            me.Aim = (aimAt - me.Pos).Angle;
            bool parry = input.Parry || HoldParry, weaponAction = input.WeaponAction;  // (the smart bot sets its own: BotBrain.cs)
            bool dodgePress = input.Dodge, dodgeHeld = input.DodgeHeld;  // (and its own dodge: BotDodge.cs)
            me.Parrying = parry && !me.Downed;
            bool firing = input.Fire && !me.Downed && !me.ParryActive && !Phased(me);  // can't shoot behind the shield (or as a Phase Shift ghost)
            var held = heldScratch;  // (one array, filled each tick)
            held[0] = input.Ability; held[1] = input.AbilityQ; held[2] = input.AbilityE; held[3] = input.AbilityShift; held[4] = input.Ultimate;

            botFerrying = botFerryRun = false;  // (BotSteer sets them: Ferries.cs)
            if (Bot && BotLevel != BotSkill.Off)
            {
                botT += dt;
                SmartBot(me, dt, ref move, ref aimAt, ref firing, held, ref weaponAction, ref parry, ref dodgePress, ref dodgeHeld);  // BotBrain.cs
                me.Parrying = parry && !me.Downed;
                if (me.ParryActive || Phased(me))
                    firing = false;
            }
            else if (Bot)
            {
                botT += dt;
                move = V2.FromAngle(botT * 0.9f + MyId);
                Enemy nearest = null;
                foreach (var e in Enemies.Values)
                    if (!SoulBound(e) && (nearest == null || e.Pos.DistanceSq(me.Pos) < nearest.Pos.DistanceSq(me.Pos)))
                        nearest = e;
                if (nearest != null)
                {
                    aimAt = nearest.Pos;
                    me.Aim = (aimAt - me.Pos).Angle;
                }
                firing = !me.Downed && (me.Weapon.Id == WeaponId.ImpCaller ? BotImpFire(me, nearest != null) : !ChargeWeapon(me.Weapon.Id) || MathX.Fmod(botT, 1.2f) < 1f);  // charge weapons: charge, then let go
                for (int i = 0; i < held.Length; i++)
                    held[i] = MathX.Fmod(botT + i * 1.3f, 4f) < 0.1f;
            }
            if (input.SwapWeapon || Bot && HasSecondSlot(me) && MathX.Fmod(botT, 9f) < dt)
                LocalSwap(me);  // a second-slot Calling: the other weapon (SoldierCallings.cs; a bot swaps now and then)
            if (Bot && HoldingCells.Count > 0)
                CellBot(me, ref move, ref aimAt, ref firing, held);  // in a Holding Cell, or a teammate in one (HoldingCell.cs)
            if (Bot)
                CageBot(me, ref move, ref aimAt, ref firing, held);  // the Warden's cage, the same (WardenCage.cs)
            if (Bot)
            {
                // Both bots: level-up picks (reroll once per pick while rerolls last, then take the best-scored card: BotPicks.cs) and the Bazaar.
                if (me.Offer != null && MathX.Fmod(botT, 0.5f) < dt)
                {
                    if (BotRerolls && me.Rerolls > 0 && botRerolledAt != me.Taken.Count)
                    {
                        botRerolledAt = me.Taken.Count;
                        RerollOffer();
                    }
                    else
                        PickUpgrade(me.OfferCards ? BotBossCard(me) : BotPickUpgrade(me));  // BotPicks.cs
                }
                else if (me.Offer == null && ShopOpen && !me.ShopDone && MathX.Fmod(botT, 0.5f) < dt)
                    BotShop(me);  // Shop.cs
                BotGate(me, ref move);      // into the boss gate (BossGate.cs)
                BotHorse(me, ref move, dt); // climb into a Trojan Horse (TrojanHorse.cs)
                BotMysteryDoor(me, ref move);  // open a mystery door it can pay for, between waves (MysteryDoors.cs)
                BotVendorWalk(me, ref move);   // to the vendor room it wants, between waves (BotShopping.cs)
                BotPlaceTurret(me);            // and a bought Turret goes down in the build break
                if (BotLevel != BotSkill.Off)
                    BotGadget(me);             // the gadget in its hand (BotGadgets.cs)
                BotTreasure(me, ref move);  // open the chest and take your item (Props.cs)
                BotRoom(me, ref move);      // a portal, a zone, the crystal, the altar (Challenges.cs)
            }

            if (HoldControls || PitFallT > 0f)  // (or down in a pit: Pits.cs)
            {
                move = V2.Zero;
                firing = false;
                if (PitFallT > 0f)
                    parry = weaponAction = dodgePress = dodgeHeld = false;
                me.Parrying = false;
                for (int i = 0; i < held.Length; i++)
                    held[i] = false;
                DashT = 0f;
                iceVel = V2.Zero;
            }
            if (KatanaStriking && DashT <= 0f)
            {
                move = V2.Zero;  // the Katana's Momentum Burst: planted for a moment (Katana.cs)
                firing = false;
            }
            if (TideHasMe && !HoldControls)
            {
                move = iceVel = V2.Zero;  // on the Crimson Tide: it carries you, the way you sent it (BloodBlast.cs)
                firing = parry = dodgePress = dodgeHeld = me.Parrying = false;
                me.Aim = tideLocalAim;
            }
            if (KnuckleHangs(me) && !HoldControls)
            {
                move = iceVel = V2.Zero;  // up in the air off the Arc Knuckles' Uppercut: over the one spot (ArcKnuckles.cs)
                dodgePress = dodgeHeld = false;
            }
            if (BellRooted(me))
                move = V2.Zero;  // braced under your Siege Bell while it rings (SiegeBell.cs)
            if (Riding(me))
            {
                move = V2.Zero;  // inside a Trojan Horse: it carries you (TrojanHorse.cs)
                DashT = 0f;
            }
            if (Seated(me))
            {
                move = V2.Zero;  // sitting in your Deployable Turret: rooted, and it fires instead of your weapon (DeployableTurret.cs)
                DashT = 0f;
                var ba = BallistaOf(me);
                if (ba != null)
                    me.Pos = BaSeat(ba);  // on a Ballista: in its seat, behind the bow (Ballista.cs)
            }
            if (me.Weapon.Id == WeaponId.Quarterstaff && me.StaffGather && DashT <= 0f)
                move = V2.Zero;  // the Quarterstaff's Gathering Light: rooted until it's let go (Quarterstaff.cs)
            bool oathClick = LocalOathPick(me, aimAt, input.Fire && !Bot, ref firing);  // Guardian's Oath: Fire picks the ally instead of shooting (GuardiansOath.cs)
            bool hospClick = LocalHospPick(me, aimAt, input.Fire && !Bot, ref firing);  // Field Hospital and Safe Room: Fire picks the door instead of shooting (FieldHospital.cs)
            bool octoClick = LocalOctoPick(me, aimAt, input.Fire && !Bot, ref firing);  // Octopus Familiar: Fire picks the player instead of shooting (OctopusFamiliar.cs)
            bool webClick = LocalWebPick(me, aimAt, input.Fire && !Bot, ref firing);  // Mending Web: Fire sets the anchors instead of shooting (MendingWeb.cs)
            bool aimClick = LocalAimPick(me, input.Fire && !Bot, input.Parry && !Bot, ref firing, ref parry);  // a ghost up: Fire casts it, Parry cancels it (AimPick.cs)
            if (!parry)
                me.Parrying = false;  // (the shield stays down while aiming, and under the right click that cancelled)
            if (LocalVeinDraw(me, aimAt, parry && !Bot, dt))  // Vein Rush: sunk in the pool, drawing the vein: rooted (VeinRush.cs)
            {
                move = V2.Zero;
                firing = false;
                parry = weaponAction = dodgePress = dodgeHeld = false;
                me.Parrying = false;
                DashT = 0f;
            }
            if (TickBullLocal(me, dt))  // in one of Bulldoze's charges: the gun is for hitting with (Bulldoze.cs)
                firing = false;
            if (BoltOn(me))
                weaponAction = false;  // ball lightning has no hands for the weapon's Alt (LivingBolt.cs)
            LocalVeinCarry(me, dt);  // Vein Rush let go: you pour along the line you drew (VeinRush.cs)
            LocalTideRide(me, dt);  // the Crimson Tide carries you (BloodBlast.cs)
            LocalTessenCarry(me, dt);  // the Swallow Dance: past each of them and home (TwinTessen.cs)
            LocalStarRide(me, weaponAction, dodgePress, dt);  // the Great Star: you ride it along the route you drew (GreatStar.cs)
            LocalCling(me, ref move, dt);  // on somebody too heavy to move, or leaping off them (Cling.cs)
            float bowRelease = LocalBow(me, firing && !Riding(me) && ballLobT < 0f, dt);  // (in a Trojan Horse: arrows, no charge: TrojanHorse.cs)
            LocalFlameTap(me, firing && !Riding(me), aimAt, dt);  // a stream weapon's tap sends a wave (FlameStream.cs)
            if (DashT <= 0f)
                dashWait = 0f;
            if (me.Downed)
                DashT = 0f;
            else if (DashT > 0f && dashWait > 0f)
                dashWait -= dt;
            else if (DashT > 0f)
            {
                DashT -= dt;
                me.Pos += DashDir * dashSpeed * dt;
                bool iceDash = OnPathOf(PathId.FrozenLake) || FloorAt(me.Pos) == PathId.FrozenLake;
                iceVel = iceDash ? DashDir * me.Speed * Paths.IceTopSpeed : V2.Zero;  // on ice you slide out of a dash; elsewhere a dash ends where it lands
            }
            else if (LocalSwing(me, move, dodgeHeld, dt))
            {
                // the Grapple card's swing or the glide after it moved you (Grapple.cs)
            }
            else if (LocalBoCarry(me, dt))
            {
                // the Bo Staff's Floodgate runs you ahead, its Pole Kick holds you at the pole (BoStaff.cs)
            }
            else if (ArmOn(me))
                LocalArmRoll(me, move, aimAt, firing && !HoldControls, dt);  // Iron Armadillo: rolling, not walking (IronArmadillo.cs)
            else
            {
                V2 want = move * me.Speed * SprintMult * (me.ParryActive && !me.Stats.ParryNoSlow && !Bubbled(me) ? ParrySlow : 1f) * (Phased(me) ? PhaseSlow : 1f) * (bowDraw >= 0f ? BowDrawSlow : 1f) * HoneySlowAt(me.Pos) * IronBallSlow(me) * CrowdSlow(me) * RelicSpeedAt(me) * TailwindFor(me, firing);  // CrowdSlow: Rioters piled on you (RiotBrains.cs)
                if (OnPathOf(PathId.FrozenLake) || FloorAt(me.Pos) == PathId.FrozenLake)
                {
                    // Frozen Lake (Paths.cs): speed builds toward where you're heading and carries on when you let go.
                    iceVel += (want * Paths.IceTopSpeed - iceVel) * Math.Min(1f, Paths.IceGrip * dt);
                    me.Pos += iceVel * dt;
                }
                else
                {
                    // A little weight (Balance.cs): speed builds fast (WalkStartTime), a turn round is quick (WalkStopTime), and letting
                    // go glides to a stop (WalkCoastTime).
                    // (Not for the test bot: its dodging plans with instant speed, so it would dodge worse and fights would drag.)
                    bool braking = want.IsZero || want.Dot(iceVel) < 0f;
                    float top = Math.Max(me.Speed, want.Length);
                    if (Bot || me.Speed <= 0f)  // (rooted, as by Astral Projection or Forbidden Path's combo: stop dead, or the run you had would carry on all through it)
                        iceVel = want;
                    else
                        iceVel += (want - iceVel).LimitLength(top * dt / (want.IsZero ? WalkCoastTime : braking ? WalkStopTime : WalkStartTime));
                    me.Pos += iceVel * dt;
                }
            }
            if (!ArmOn(me))
                LocalArmRoll(me, move, aimAt, false, dt);  // (resets the roll)
            else
                firing = false;  // curled up: Fire revs the roll, the weapon is away
            if (me.Downed)
                iceVel = V2.Zero;
            if (PullStrength > 0f && !me.Downed && DashT <= 0f)
                me.Pos += (PullCenter - me.Pos).Normalized() * PullStrength * dt;
            if (!me.Downed && DashT <= 0f)
                me.Pos += WellDriftAt(me.Pos) * dt;  // the Singularity's corner wells (Singularity.cs)
            if (!me.Downed && DashT <= 0f)
                me.Pos += HeraldWind(WindPush) * (dt * PushTaken(me));  // the Storm Herald's Gale (Herald.cs; Stoneset: BossPerks.cs)
            if (!me.Downed && DashT <= 0f)
                me.Pos += DevourPull(me.Pos) * dt;  // the Devourer breathing in (Devourer.cs)
            if ((me.StunT > 0f || me.StandOn || me.WarpT > 0f) && !me.Downed)
            {
                me.Pos = before;  // stunned by the Warden, or planted behind Last Stand: stuck where you are
                DashT = 0f;
            }
            WardenGatePush(me, before);  // the Warden's gates shove you back (Warden.cs)
            WardenCageHold(me);          // locked in his cage (WardenCage.cs)
            ColossusPush(me, before);    // the Colossus's stomp rings, plates and pillars (Colossus.cs)
            StomperPush(me);             // a Stomper's small rings (QuarryFaction.cs)
            if (IsHost && Props.Count > 0 && !me.Downed)
                ShoveProps(me.Pos, me.Def.HitR + PropPad, PushSpeed(me), dt, 0f, V2.Zero);  // leaning on a crate or barrel slides it (Props.cs)
            if (LayoutOn && !me.Downed)
            {
                V2 free = me.Pos;
                me.Pos = OneWayStep(before, me.Pos, me.Def.HitR + PropPad);  // a One-way piece's doors: no dashing through the wrong way (OneWayDoors.cs)
                if (me.Pos.FartherThan(free, 0.25f))
                {
                    OneWayPushes++;  // (your screen plays the bump: OneWayDoorLook.cs)
                    OneWayPushAt = me.Pos;
                }
            }
            if ((Props.Count > 0 || LayoutOn) && !me.Downed)
            {
                V2 kickWant = me.Pos;
                me.Pos = PushOutOfProps(me.Pos, me.Def.HitR + PropPad);  // crates, barrels and a closed chest are solid (Props.cs)
                WallKick(me, kickWant);  // a Dodge into it stops and refunds (Dodge.cs)
                LowWallLocal(me, before, dt);  // a low wall holds a walker; a dash goes over it (LowWalls.cs)
            }
            if (!me.Downed && FoamUp())
                me.Pos = PushOutOfFoam(me.Pos, me.Def.HitR + PropPad);  // Hazard Foam is solid to allies too (HazardFoam.cs)
            // Touching a boss shoves you back out (its body doesn't hurt: TickEnemies).
            if (!me.Downed && shoveT <= 0f && !SacSpirit(me) && !RidingStar && !TessenDancing && !Hanging && !LeapingOff)  // (the blood spirit passes through: SacrificialRitual.cs; so do the Great Star's rider and a Swallow Dance; who hangs on it: Cling.cs)
                foreach (var e in Enemies.Values)
                    if (e.Def.IsBoss && !IsSpawning(e) && !QueenAirborne(e) && !DevourUnder(e) && !DevourSwallowing(e) && me.Pos.CloserThan(e.Pos, e.Radius + me.Def.HitR + 2f))
                    {
                        V2 away = me.Pos - e.Pos;
                        shoveDir = away.IsZero ? V2.FromAngle(me.Aim + MathX.Pi) : away.Normalized();
                        shoveT = BossShoveTime;
                        break;
                    }
            if (shoveT > 0f)
            {
                shoveT -= dt;
                me.Pos += shoveDir * BossShoveSpeed * (dt * PushTaken(me));  // (Stoneset: BossPerks.cs)
            }
            LocalDecoyHop(me, dt);  // back from the Decoy Dummy you put down (DecoyDummy.cs)
            ApplyKnock(me, dt);  // a Riot Shield's bash (WardenFaction.cs)
            if (PinSwallowed(me))  // inside the Devourer you go where it goes (Devourer.cs)
            {
                DashT = 0f;
                shoveT = 0f;
                knockLeft = 0f;
            }
            else
            {
                PitLocal(me, before, dt);  // over a pit: drop in, climb out on the rim (Pits.cs)
                TrapdoorLocal(me, before, dt);  // onto a trapdoor: down to the trapdoor room; its portal back up (Trapdoors.cs)
            }
            var myHorse = HorseOf(me);
            if (myHorse != null)
            {
                me.Pos = myHorse.Pos;  // inside a Trojan Horse: you go where it goes (TrojanHorse.cs)
                DashT = 0f;
                shoveT = 0f;
                knockLeft = 0f;
            }

            LocalMeteor(me, held, dt);  // the Meteor you hold over your cursor: the key up drops it (Meteor.cs)
            for (int slot = 0; slot < held.Length; slot++)
            {
                bool pressed = held[slot] && !abilityWasDown[slot];
                abilityWasDown[slot] = held[slot];
                LocalCoverKey(me, slot, ref pressed, dt);  // Deployable Cover: a press too soon waits (DeployableCover.cs)
                LocalBullKey(me, slot, ref pressed);  // Bulldoze: a press too soon waits for the charge to end (Bulldoze.cs)
                if (AimPickSlot == slot)
                {
                    if (pressed)
                    {
                        AimPickSlot = -1;  // the key again: put the ghost away, nothing spent (AimPick.cs)
                        continue;
                    }
                    pressed = aimClick;  // the click is the cast, at the cursor
                    if (pressed)
                        AimPickSlot = -1;
                }
                else if (pressed && !me.Downed && AimPicks(me, slot))
                {
                    StartAimPick(me, slot);  // up comes the ghost: click to cast, the key again, right click or Esc to cancel
                    continue;
                }
                else if (OathPickSlot == slot)
                {
                    if (pressed)
                    {
                        OathPickSlot = -1;  // the key again: never mind
                        continue;
                    }
                    pressed = oathClick;  // the click on an ally is the cast
                }
                else if (HospPickSlot == slot)
                {
                    if (pressed)
                    {
                        HospPickSlot = -1;  // the key again: never mind
                        continue;
                    }
                    pressed = hospClick;  // the click on a lit door is the cast
                }
                else if (OctoPickSlot == slot)
                {
                    if (pressed)
                    {
                        OctoPickSlot = -1;  // the key again: never mind
                        continue;
                    }
                    pressed = octoClick;  // the click on a player is the cast
                }
                else if (VeinDrawSlot == slot)
                {
                    if (pressed)
                        ReleaseVein(me);  // the key again: pour along the vein (VeinRush.cs)
                    continue;
                }
                else if (pressed && !Bot && !ShowcaseMode && me.Slots[slot].Id == AbilityId.VeinRush)
                {
                    if (CanOpenVein(me, slot))
                        OpenVein(me, slot);  // into the pool: draw the vein, press again to rush (nothing spent yet)
                    continue;
                }
                else if (WebPickSlot == slot)
                {
                    if (pressed)
                    {
                        WebPickSlot = -1;  // the key again: never mind
                        WebFirst = null;
                        continue;
                    }
                    pressed = webClick;  // the click on the second wall is the cast
                }
                else if (pressed && !Bot && !ShowcaseMode && me.Slots[slot].Id == AbilityId.MendingWeb && !me.Downed)
                {
                    if (me.Slots[slot].Charges > 0)
                    {
                        WebPickSlot = slot;  // now click a wall, then another
                        WebFirst = null;
                    }
                    continue;
                }
                else if (pressed && !Bot && me.Slots[slot].Id == AbilityId.OctopusFamiliar && !me.Downed && Players.Count > 1)
                {
                    if (me.Slots[slot].Charges > 0)
                        OctoPickSlot = slot;  // now click a player (alone: cast on you at once)
                    continue;
                }
                else if (pressed && !Bot && HospPicks(me.Slots[slot].Id) && !me.Downed && HospOnGrid)
                {
                    if (me.Slots[slot].Charges > 0 && AnyHospSpot(me))
                        HospPickSlot = slot;  // now click a lit door (no free door in reach: nothing happens, nothing spent)
                    continue;
                }
                else if (pressed && !Bot && me.Slots[slot].Id == AbilityId.GuardiansOath && !me.Downed)
                {
                    if (me.Slots[slot].Charges > 0 && OathTarget(me, aimAt, OathRangeFor(me)) != null)
                        OathPickSlot = slot;  // now click the ally to grab (nobody in reach: nothing happens, no cooldown spent)
                    continue;
                }
                if (!pressed || me.Downed || State == MatchState.GameOver)
                    continue;
                if (me.Slots[slot].Id == AbilityId.WaterWard && WwFull(me))
                    continue;  // every drop already out: don't waste the cooldown (WaterWard.cs)
                if (me.Slots[slot].Id == AbilityId.CeremonialArmor && me.PlateN >= CerePlateMax)
                    continue;  // Ceremonial Armor with all 10 plates up: don't waste the cooldown
                if (me.Slots[slot].Id == AbilityId.SenbonSeekers && SbFull(me))
                    continue;  // Senbon Seekers holding all its needles (SenbonSeekers.cs)
                if ((me.StandOn || Seated(me)) && MovesYou(me.Slots[slot].Id))
                    continue;
                if (TankOn(me) || ArmOn(me) || Riding(me))
                    continue;  // curled up in Iron Armadillo (IronArmadillo.cs), or in A Literal Tank: no abilities (LiteralTank.cs)  // planted: nothing that would carry you off (LastStand.cs)
                bool orbitOut = OrbitRelease(me, slot);  // Blade Fan pressed again: the host throws the kunai (BladeFan.cs)
                bool harvestOut = HarvestPress(me, slot);  // Crimson Harvest pressed again: the host throws the ball (CrimsonHarvest.cs)
                bool standOut = StandRelease(me, slot);  // Last Stand pressed again: the host brings it down (LastStand.cs)
                bool shellOut = ShellRelease(me, slot);  // Blood Shell pressed again: the host brings it down (BloodShell.cs)
                bool boltOut = BoltPress(me, slot);  // Living Bolt pressed again: the host brings it down (LivingBolt.cs)
                bool rainOut = RainPress(me, slot);  // Sanguine Rain pressed again: the host cancels it (SanguineRain.cs)
                bool boilOut = BoilPress(me, slot);  // Blood Boil pressed again: the host ends it (BloodBoil.cs)
                bool titheOut = TithePress(me, slot);  // Vein Tithe pressed again: the host crushes the heart (VeinTithe.cs)
                bool bathOut = BathPress(me, slot);  // Bloodbath pressed again: the host ends the channel (Bloodbath.cs)
                bool bannerOut = BannerPress(me, slot);  // a Knight banner pressed again: the host lifts it (KnightBanners.cs)
                bool sprayOut = SprayRelease(me, slot);  // Arterial Spray pressed again: the host closes the vein (ArterialSpray.cs)
                bool galeOut = GalePress(me, slot);  // Gale Wall pressed again: the host unleashes it (GaleWall.cs)
                bool bullOut = BullPress(me, slot);  // Bulldoze pressed again: its next charge (Bulldoze.cs)
                bool coverOut = me.Slots[slot].Id == AbilityId.DeployableCover && CoverToMarch(me) != null;  // Deployable Cover pressed again: the row marches on (DeployableCover.cs)
                if (me.Slots[slot].Id == AbilityId.DeployableCover && !coverOut && CoverRoom(me.Pos, me.Aim) == 0)
                    continue;  // right up against a wall: no room for a plate, nothing spent
                bool barrierOut = BarrierPress(me, slot);  // Barrier pressed again: the host sets it off (Barrier.cs)
                bool turretOut = TurretPress(me, slot);  // Deployable Turret pressed again: the host lets you out (DeployableTurret.cs)
                bool graspOut = GraspRelease(me, slot);  // Kinetic Grasp pressed again: the host throws the knot (KineticGrasp.cs)
                bool crushOut = CrushRelease(me, slot);  // Telekinetic Crush pressed again: the host lets go (TelekineticCrush.cs)
                bool psOut = PsRelease(me, slot);  // Possess pressed again: the host lets your spirit go (Possess.cs)
                if (!psOut && !boltOut && !bullOut && !coverOut && !barrierOut && !bannerOut && !graspOut && !crushOut && !turretOut && !galeOut && !orbitOut && !standOut && !harvestOut && !rainOut && !boilOut && !titheOut && !bathOut && !shellOut && !sprayOut && !Consume(me, slot, false))
                    continue;
                V2 target = aimAt, castFrom = me.Pos;  // (where you stood, for the Shadow Step's look)
                switch (me.Slots[slot].Id)
                {
                    case AbilityId.LeapSlam:
                    {
                        // Leap to the cursor (up to 320 px); the host lands the slam there.
                        target = ClampToArena(me.Pos + (aimAt - me.Pos).LimitLength(LeapRange), me.Def.BodyR);
                        float dist = target.DistanceTo(me.Pos);
                        DashDir = dist > 1f ? (target - me.Pos) / dist : V2.Zero;
                        DashT = LeapTime;
                        dashSpeed = dist / LeapTime;
                        break;
                    }
                    case AbilityId.GuardiansOath:
                        target = LocalOathCharge(me, aimAt, Bot ? OathTarget(me, aimAt, OathRangeFor(me)) : OathPickTarget(me, aimAt));  // GuardiansOath.cs: charge to the ally you clicked
                        OathPickSlot = -1;
                        break;
                    case AbilityId.OctopusFamiliar:
                    {
                        var q = Bot || OctoPickSlot < 0 ? null : OctoPickTarget(me, aimAt);
                        target = q != null ? q.Pos : Bot ? aimAt : me.Pos;  // OctopusFamiliar.cs: the player you clicked (alone: you)
                        OctoPickSlot = -1;
                        break;
                    }
                    case AbilityId.MendingWeb:
                        if (WebPickSlot >= 0 && WebFirst.HasValue)
                        {
                            castFrom = WebFirst.Value.At;  // MendingWeb.cs: the first anchor rides in the cast-from, the second is the target
                            target = webSecond.At;
                        }
                        WebPickSlot = -1;
                        WebFirst = null;
                        break;
                    case AbilityId.DecoyDummy:
                        decoyHopT = DecoyFly;  // (DecoyDummy.cs)
                        decoyHopDir = V2.FromAngle(me.Aim + MathX.Pi);
                        break;
                    case AbilityId.DeployableCover:
                        target = LocalCover(me, ref castFrom);  // a new row, or one of yours marching on (DeployableCover.cs)
                        break;
                    case AbilityId.FieldHospital:
                    case AbilityId.SafeRoom:  // (the Healer Engineer's: the same pick)
                    {
                        var spot = Bot || HospPickSlot < 0 ? (HospSpot?)null : HospPickTarget(me, aimAt);
                        target = spot.HasValue ? spot.Value.Door : Bot ? HospBotTarget(me) : aimAt;  // FieldHospital.cs: the door you clicked (outside a Grid run: the tent goes at the cursor)
                        HospPickSlot = -1;
                        break;
                    }
                    case AbilityId.Salute:
                    {
                        // The Duelist's salute strike: carried through the enemy under the cursor; the host cuts the line (Salute.cs).
                        target = SaluteEnd(me.Pos, aimAt, me.Def.BodyR);
                        float dist = target.DistanceTo(me.Pos);
                        DashDir = dist > 1f ? (target - me.Pos) / dist : V2.Zero;
                        DashT = SaluteTime;
                        dashWait = SaluteWind;
                        dashSpeed = dist / SaluteTime;
                        break;
                    }
                    case AbilityId.RoyalDive:
                    {
                        // The Hive Queen's dive: carried to the cursor (up to 380 px); the host lands the crash there.
                        target = ClampToArena(me.Pos + (aimAt - me.Pos).LimitLength(RoyalDiveRange), me.Def.BodyR);
                        float dist = target.DistanceTo(me.Pos);
                        DashDir = dist > 1f ? (target - me.Pos) / dist : V2.Zero;
                        DashT = RoyalDiveTime;
                        dashSpeed = dist / RoyalDiveTime;
                        break;
                    }
                    case AbilityId.VeinRush:
                    {
                        // Vein Rush for a bot (or the loadout preview): straight at the cursor (up to 280 px); a player draws the line instead (VeinRush.cs).
                        target = VeinRushLanding(me, aimAt);
                        float dist = target.DistanceTo(me.Pos);
                        DashDir = dist > 1f ? (target - me.Pos) / dist : V2.Zero;
                        DashT = dist / VeinRushSpeed;
                        dashSpeed = VeinRushSpeed;
                        break;
                    }
                    case AbilityId.Bulldoze:
                        target = LocalBull(me, slot);  // where the charge ends (Bulldoze.cs)
                        break;
                    case AbilityId.Airstrike:
                        target = ClampToArena(aimAt, AirEdgeInset);  // the flare lands anywhere in the arena (Airstrike.cs)
                        break;
                    case AbilityId.Meteor:
                        target = MeteorSpot(me, aimAt);
                        HoldMeteor(me, slot);  // Meteor.cs: until the key comes up
                        break;
                    case AbilityId.ShadowStep:
                        target = ShadowStepLanding(me, aimAt);  // ShadowStep.cs: behind the enemy nearest your cursor
                        AddFx(FxKind.Ring, me.Pos, new Rgba(0.45f, 0.4f, 0.65f), 26f, 0.3f);
                        me.Pos = target;
                        DashT = 0f;
                        break;
                    case AbilityId.Blink:
                        target = TeleportLanding(me.Pos, me.Pos + (aimAt - me.Pos).LimitLength(BlinkRange), me.Def.BodyR);  // (Ninja.cs)
                        me.Pos = target;
                        DashT = 0f;
                        break;
                    case AbilityId.PhaseStep:
                        target = PhaseLanding(me, aimAt);  // PhaseStep.cs
                        me.Pos = target;
                        DashT = 0f;
                        break;
                }
                if (IsHost)
                {
                    StepFrom = castFrom;
                    HostAbility(MyId, slot, target, true);
                    StepFrom = null;
                }
                else
                {
                    var w = Proto.Begin(Msg.Ability);
                    w.Write((byte)slot);
                    w.Write(target);
                    w.Write(castFrom);  // (only the Shadow Step reads it)
                    session.SendToHost(Proto.End(w));
                }
            }

            LocalDodge(me, move, dodgePress, dodgeHeld, dt);  // the tiny dash with invulnerability (Dodge.cs)
            me.Sprint = (byte)Math.Round(SprintFade * 255f);  // for everyone else's wake (sent in Msg.Input, then the snapshot)
            LocalWeaponDash(me, move, aimAt, weaponAction && !me.ParryActive && !TankOn(me) && !ArmOn(me) && !Riding(me) && !RocketOn(me) && !FoamOn(me), dt);  // weapon secondaries on their own key (Ninja.cs)
            if (LocalLivingBolt(me, firing && !HoldControls, aimAt, dt))
                firing = false;  // ball lightning: Fire is its ricochet (LivingBolt.cs)
            if (LocalRavager(me, firing && !HoldControls, dt))
                firing = false;  // the blood legs are out: Fire lashes (BloodRavager.cs)
            LocalSnap(me, firing && !HoldControls, dt);  // the Double Barrel: Fire pressed as it snaps shut (DoubleBarrel.cs)
            if (LocalGreatStar(me, firing && !HoldControls, aimAt, dt))
                firing = false;  // the Great Star stance: Fire draws the route and throws instead (GreatStar.cs)
            V2 edgeWant = RoomsHold(before, me.Pos, me.Def.BodyR);  // (a room locks behind you: Rooms.cs)
            me.Pos = KeepInArena(edgeWant, me.Def.BodyR);
            if (Walled)
                WallKick(me, edgeWant);  // a Dodge into the arena's wall stops and refunds (Dodge.cs)
            me.Pos = KeepInMarshalCircles(before, me.Pos, me.Def.BodyR);  // a Marshal's circle holds you (CourtFaction.cs)
            me.Pos = RoomsPortal(me.Pos, ref me.PortalT, dt, me.Def.BodyR);  // wraparound portals (Rooms.cs)
            if (me.Pos.FartherThan(before, 600f))
            {
                me.Disp = me.Pos;
                steerMem.Remove(-me.Id);  // (the bot's route: fresh from the far side)
            }
            me.FiringSeen = firing;
            me.AimAt = aimAt;
            me.IsBot = Bot;
            if (IsHost)
            {
                me.Firing = firing;
                if (bowRelease > 0f)
                {
                    me.BowRelease = bowRelease;
                    me.BowFocus = bowFocusOut;  // timed in the Focus bar's zone (MendersBow.cs)
                }
            }
            else
            {
                if (inputBuf == null || inputWriter == null)
                {
                    inputBuf = new MemoryStream();
                    inputWriter = new NetWriter(inputBuf);
                }
                inputBuf.SetLength(0);
                var w = inputWriter;  // reused: no new stream and array 60 times a second
                w.Write((byte)Msg.Input);
                w.Write(me.Pos);
                w.Write(me.Aim);
                w.Write(me.AimAt);
                w.Write(firing);
                w.Write(me.Parrying);
                w.Write(me.DrawT);
                w.Write(bowRelease);
                w.Write(bowFocusOut);  // the release was a Focus shot (MendersBow.cs)
                w.Write(me.Sprint);  // the Dodge's sprint, for the others' wake (Dodge.cs)
                w.Write(Bot);
                w.Write(snapClockSeen);  // the last snapshot we applied: the host holds snapshots back while we're behind (GameNet.cs SnapshotBehind)
                w.Flush();
                session.SendToHost(inputBuf.GetBuffer(), (int)inputBuf.Length);
            }
        }

        bool AnyTarget()
        {
            foreach (var e in Enemies.Values)
                if (!IsSpawning(e))
                    return true;
            return false;
        }

        V2 ClampToArena(V2 pos, float r)
        {
            if (InPocket(pos))
                return ClampToPocket(pos, r);  // in a challenge's pocket arena: its walls (Challenges.cs)
            if (InTrapdoorRoom(pos))
                return Trapdoors.ClampIn(pos, r);  // in the trapdoor room: its walls (Trapdoors.cs)
            int cell = CellSlotAt(pos, CellZone);
            if (cell >= 0)
                return ClampToCell(cell, pos, r);  // in a Holding Cell: its bars are the walls (HoldingCell.cs)
            return pos.Clamp(ArenaMin + new V2(r, r), ArenaMax - new V2(r, r));
        }

        /// Players wrap around: walking off one edge brings you in on the opposite side.
        public static V2 WrapArena(V2 pos) => new V2(MathX.Fmod(pos.X, Width), MathX.Fmod(pos.Y, Height));
    }
}
