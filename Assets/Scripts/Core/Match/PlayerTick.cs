using System;
using System.IO;

namespace Arena
{
    // The host's tick of every player: timers, healing, buffs, downs and revives.
    public partial class Game
    {
        void TickPlayers(float dt)
        {
            foreach (var p in Players.Values)
            {
                TrackMotion(p, dt);  // Variety.cs
                TickSlots(p, dt);
                TickGraze(p, dt);  // Graze.cs
                TickFlow(p, dt);  // Flow.cs
                if (p.BarrierT > 0f && ((p.BarrierT -= dt) <= 0f || p.BarrierBroke))
                    BarrierGoesOff(p);  // out of time, or shattered (Barrier.cs)
                TickBull(p, dt);  // Bulldoze's charges (Bulldoze.cs)
                p.InvulnT = Math.Max(0f, p.InvulnT - dt);
                p.HitGraceT = Math.Max(0f, p.HitGraceT - dt);
                p.PhaseShiftT = Math.Max(0f, p.PhaseShiftT - dt);  // Phase Shift (MoveSwaps.cs)
                TickRiot(p, dt);
                p.OverdriveT = Math.Max(0f, p.OverdriveT - dt);
                p.AdrenalineT = Math.Max(0f, p.AdrenalineT - dt);
                p.OverchargeT = Math.Max(0f, p.OverchargeT - dt);  // StaticShock.cs
                p.CrSurgeT = Math.Max(0f, p.CrSurgeT - dt);  // a Chakra Surge (ChakraReserves.cs)
                p.RushT = Math.Max(0f, p.RushT - dt);  // Static Rush (StaticBubble.cs)
                p.SupplyT = Math.Max(0f, p.SupplyT - dt);  // SupplyDrop.cs
                TickGustTimers(p, dt);  // GustGate.cs
                p.SurgeT = Math.Max(0f, p.SurgeT - dt);  // Arcane Surge
                p.GhostT = Math.Max(0f, p.GhostT - dt);  // Ghost Step
                TickMomentum(p, dt);  // Momentum.cs
                TickIronhide(p, dt);  // Ironhide.cs
                p.SwiftT = Math.Max(0f, p.SwiftT - dt);
                p.DashT = Math.Max(0f, p.DashT - dt);
                p.VeinPoolT = Math.Max(0f, p.VeinPoolT - dt);  // Vein Rush's pool (VeinRush.cs)
                p.TauntT = Math.Max(0f, p.TauntT - dt);
                TickAegis(p, dt);  // Aeroaegis.cs
                p.FrenzyT = Math.Max(0f, p.FrenzyT - dt);
                p.LegionT = Math.Max(0f, p.LegionT - dt);
                p.ScentT = Math.Max(0f, p.ScentT - dt);
                p.BoltCd -= dt;  // Ricochet's bounce bolts (Combat.cs)
                p.BroodCd -= dt;  // Brood Mother's boss turrets
                for (int i = 0; i < p.BroodDue; i++)
                    SpawnMinion(MinionKind.Turret, p, ClampToArena(p.Pos + V2.FromAngle(p.Aim + MathX.Pi + (i - (p.BroodDue - 1) / 2f) * 0.8f) * 40f, 13f), BroodTurretTime);
                p.BroodDue = 0;
                p.UltT = p.Downed ? 0f : Math.Max(0f, p.UltT - dt);
                p.DomeT = Math.Max(0f, p.DomeT - dt);  // Fortress's dome stands on even if its owner goes down (Fortress.cs)
                TickParry(p, dt);
                TickStaticCharge(p, dt);  // Static Charge (BossPerks2.cs)
                TickBloodShell(p, dt);  // BloodShell.cs
                p.ShieldT = Math.Max(0f, p.ShieldT - dt);
                p.WardT = Math.Max(0f, p.WardT - dt);
                if (p.ShieldT <= 0f)
                    p.ShieldHp = 0f;
                p.LifestealPool = Math.Min(10f, p.LifestealPool + 10f * dt);
                if (p.Downed)
                    p.TauntT = 0f;
                p.FireCd -= dt;
                if (p.Weapon.Id != WeaponId.TwinRifleAuto)
                    p.TwinLock = 0;  // (TwinRifleAuto.cs)
                if (p.Weapon.Id != WeaponId.OutOfAmmo && (p.AmmoMove != 0 || p.AmmoSpin > 0f || p.AmmoGrab != 0))
                    StopAmmo(p);  // (OutOfAmmo.cs)
                if ((p.Weapon.Id != WeaponId.Scattergun || p.Downed) && p.ScatBlast != 0)
                    ResetScattergun(p);  // (Scattergun.cs)
                if ((p.Weapon.Id != WeaponId.HoneybeeStaff || p.Downed) && p.HoneyOn)
                    ClearHoneybee(p);  // (HoneybeeStaff.cs)
                if (p.Weapon.Id == WeaponId.HoneybeeStaff && !p.Downed)
                    TickHoneybee(p, dt);  // the honey spray and its meter; Fire is the usual trigger below (HoneybeeStaff.cs)
                if ((p.Weapon.Id != WeaponId.WyvernStaff || p.Downed) && p.WyvTick != 0f)
                    ClearWyvernStaff(p);  // (WyvernStaff.cs)
                if ((p.Weapon.Id != WeaponId.Stonespear || p.Downed) && (p.SsMask != 0 || p.SsWindT > 0f || p.SsQueue.Count > 0))
                    ClearStonespear(p);  // (Stonespear.cs)
                if ((p.Weapon.Id != WeaponId.EmbolusSpears || p.Downed) && esRuns.Count > 0)
                    ClearEmbolus(p);  // (EmbolusSpears.cs)
                if ((p.Weapon.Id != WeaponId.NeedleSwarm || p.Downed) && NsAny(p))
                    ClearNeedleSwarm(p);  // (NeedleSwarm.cs)
                if ((p.Weapon.Id != WeaponId.BloodBlast || p.Downed) && p.BlastStep != 0)
                    ClearBloodBlast(p);  // (BloodBlast.cs)
                if ((p.Weapon.Id != WeaponId.FrostLance || p.Downed) && (p.FlStep != 0 || p.FlRime))
                    ClearFrostLance(p);  // (FrostLance.cs)
                TickArcLock(p, dt);  // Arc Lightning's tags, chain and Forked Volley (ArcLightning.cs)
                if ((p.Weapon.Id != WeaponId.BurstSmg || p.Downed) && p.SmgBurst != 0)
                    ResetBurstSmg(p);  // (BurstSmg.cs)
                TickRapier(p, dt);  // the Rapier's Tempo, its switch's cooldowns and what its move has due (Rapier.cs)
                TickNunchaku(p, dt);  // the Nunchaku's step clock, its wheels sending shots back and the volley (Nunchaku.cs)
                TickBoStaff(p, dt);  // the Bo Staff's step clock, the Whirlpool's pull, the Floodgate's front (BoStaff.cs)
                TickNodachi(p, dt);  // the Nodachi's step clock and the Guard's cone (Nodachi.cs)
                TickTwinPistols(p, dt);  // the gun in the air, Downpour and its cooldown (TwinPistols.cs)
                TickTessen(p, dt);  // the Twin Tessen's Swallow Dance and its cooldown, Tailwind (TwinTessen.cs)
                TickHeartFlail(p, dt);  // the Heart Flail's swing, spin, thrown heart and beat (HeartFlail.cs)
                p.DumpCd = Math.Max(0f, p.DumpCd - dt);  // the Railgun's Heat Dump (Railgun.cs)
                if (p.Weapon.Id != WeaponId.StaticShock && p.StaticOn)
                    ClearStaticShock(p);  // (StaticShock.cs)
                if ((!IsFlameStream(p.Weapon.Id) || p.Downed || !p.FtLive) && (p.FtOn || p.FtBallOn))
                    ClearFlameStream(p);  // (FlameStream.cs: put away, down, or the weapon not in use last tick)
                p.FtLive = false;
                TickHiveCall(p, dt);  // Hive Call's clocks (HiveCenser.cs)
                if (p.Weapon.Id != WeaponId.HiveCenser && p.HiveOn)
                    ClearHivePour(p);
                if (p.Weapon.Id == WeaponId.HiveCenser)
                    TickHivePour(p, dt);  // held, not fired: insects pour from the cursor (HiveCenser.cs)
                if (p.Weapon.Id == WeaponId.StaticShock)
                {
                    string ssSrc = CreditTo("weapon");
                    TickStaticShock(p, dt);  // held, not fired (StaticShock.cs); it stops when you're down
                    dmgSrc = ssSrc;
                }
                if (p.Weapon.Id == WeaponId.RadiantOrb)
                {
                    string orbSrc = CreditTo("weapon");
                    TickRadiantOrb(p, dt);  // the ball in flight; Fire swings at it below (RadiantOrb.cs)
                    dmgSrc = orbSrc;
                }
                else if (p.RadiantOn || p.Orb.Swing >= 0 || p.Orb.Step != 0)
                    ClearRadiantOrb(p);
                if (p.Weapon.Id == WeaponId.SanguineOrb)
                {
                    string bvSrc = CreditTo("weapon");
                    TickBloodVolley(p, dt);  // the ball of blood in flight; Fire smacks it below (SanguineOrb.cs)
                    dmgSrc = bvSrc;
                }
                else if (p.Volley.Busy)
                    ClearBloodVolley(p);
                if (p.Weapon.Id == WeaponId.LeechTendrils)
                {
                    string ltSrc = CreditTo("weapon");
                    TickThresher(p, dt);  // whoever its tendrils are swinging; Fire starts it below (LeechTendrils.cs)
                    dmgSrc = ltSrc;
                }
                else if (p.Thresh.On)
                    DropThresh(p);
                TickHeartline(p);  // whom its Vein Tether is in, and the burst when it lets go (VeinTether.cs)
                if (p.Weapon.Id == WeaponId.SpiritFan && !p.Downed)
                {
                    string fanSrc = CreditTo("weapon");
                    TickSpiritFan(p, dt);  // the swing under way; Fire swings below (SpiritFan.cs)
                    dmgSrc = fanSrc;
                }
                else if (p.Fan.Busy)
                    ClearSpiritFan(p);
                if ((p.Pin.Swing >= 0 || p.Pin.Step != 0) && (p.Downed || p.Weapon.Id != WeaponId.AcupunctureNeedles))
                    ClearPincushion(p);  // AcupunctureNeedles.cs
                if ((p.Thirst.Swing >= 0 || p.Thirst.Step != 0 || p.Thirst.In.Count > 0) && (p.Downed || p.Weapon.Id != WeaponId.TransfusionDarts))
                    ClearThirstyDarts(p);  // TransfusionDarts.cs
                if (p.Weapon.Id == WeaponId.WispLantern)
                {
                    string wispSrc = CreditTo("weapon");
                    TickWispLantern(p, dt);  // the wisps out; Fire sends them below (WispLantern.cs)
                    dmgSrc = wispSrc;
                }
                else if (p.Wisps.Busy)
                    ClearWisps(p);
                KeepChainLight(p);  // (ChainLight.cs)
                KeepSerpent(p);  // (Ofuda.cs)
                if (p.Downed || p.SwallowT > 0f || p.WarpT > 0f)
                    continue;  // (nothing to shoot from inside the Devourer, or mid beam-in)
                if (Seated(p))
                {
                    // sitting in a Deployable Turret or riding a Ballista: it fires (TickDeployTurret, TickBallista), not your weapon
                }
                else if (Riding(p))
                    TickHorseBow(p, dt);  // in a Trojan Horse: arrows out of its slits, not your weapon (TrojanHorse.cs)
                else if (TankOn(p))
                    TickTankGun(p, dt);
                else if (RocketOn(p))
                    TickRocketGun(p, dt);  // Rocket Drop: the launcher, not your weapon (RocketDrop.cs)
                else if (FoamOn(p))
                    TickFoamGun(p, dt);  // Hazard Foam: the sprayer, not your weapon (HazardFoam.cs)
                else if (ArmOn(p))
                {
                    // curled up in Iron Armadillo: the weapon is away, Fire revs the roll (IronArmadillo.cs)
                }  // in A Literal Tank: its main gun, not your weapon (LiteralTank.cs)
                else if (BoltOn(p))
                {
                    // ball lightning: the weapon is put away, Fire is the ricochet (sent by the player's own game: LivingBolt.cs)
                }
                else if (RavagerOn(p))
                {
                    // the blood legs are out: the weapon is put away, Fire lashes (sent by the player's own game: BloodRavager.cs)
                }
                else if (CatOn(p))
                {
                    // Sleepy Cat is prowling: the weapon is put away, a click meows (TickSleepyCat, SleepyCat.cs)
                }
                else if (PsOn(p))
                    PsTrigger(p);  // Possess: the weapon is put away, Fire is the enemy's attack (Possess.cs)
                else if (ApOn(p))
                    AstralTrigger(p);  // Astral Projection: the weapon is put away, Fire shoots from the spirit (AstralProjection.cs)
                else if (FpOn(p))
                    FpTrigger(p);  // Forbidden Path: the weapon is put away, Fire runs the combo (ForbiddenPath.cs)
                else if (RodentOn(p))
                {
                    // the Rodent Minigun's portal is open: the weapon is put away (RodentMinigun.cs)
                }
                else if (ColOn(p))
                    ColossusTrigger(p);  // the golem: Fire slams, the weapon is put away (StoneColossus.cs)
                else if (GlvOn(p))
                    GloveTrigger(p);  // Rock Gloves: Fire punches, the weapon is put away (RockGloves.cs)
                else if (ExcOn(p))
                    ExcaliburTrigger(p);  // Excalibur: Fire swings the giant sword, the weapon is put away (Excalibur.cs)
                else if (SacOn(p))
                    SacTrigger(p);  // Sacrificial Ritual: Fire swings the spirit's scythe, the weapon is put away (SacrificialRitual.cs)
                else if (GolOn(p))
                    GolemTrigger(p);  // Blood Golem: Fire punches, the weapon is put away (BloodGolem.cs)
                else if (SpOn(p))
                    SpiritTrigger(p);  // Spirit Avatar: Fire is the Moon Cleave, the weapon is put away (SpiritAvatar.cs)
                else if (p.StunShots > 0)
                    TickStunGun(p);  // the Stun Gun is out instead of your weapon (StunGun.cs)
                else if (p.Weapon.Id == WeaponId.Revolver)
                    RevolverTrigger(p, dt);  // a single-action gun, hold for Fan the Hammer (Revolver.cs)
                else if (p.Weapon.Id == WeaponId.Scattergun)
                    TickScattergun(p, dt);  // held, each blast sooner than the last (Scattergun.cs)
                else if (p.Weapon.Id == WeaponId.DoubleBarrel)
                    TickDoubleBarrel(p, dt);  // two shells, a break-open reload, the snap (DoubleBarrel.cs)
                else if (p.Weapon.Id == WeaponId.TwinRifle)
                    TickTwinRifleFire(p, dt);  // One-Two: the bursts, the reload (TwinRifle.cs)
                else if (p.Weapon.Id == WeaponId.BurstSmg)
                    TickBurstSmg(p, dt);  // Stitch (BurstSmg.cs)
                else if (p.Weapon.Id == WeaponId.HeartFlail)
                    HfTrigger(p, dt);  // a click swings, held spins; never a volley (HeartFlail.cs)
                else if (p.Weapon.Id == WeaponId.GrenadeLauncher)
                    TickGrenadeLauncher(p, dt);  // the drum and its reload (GrenadeLauncher.cs)
                else if (p.Weapon.Id == WeaponId.Stonespear)
                    TickStonespear(p, dt);  // the slam, the hovering spears, the volley (Stonespear.cs)
                else if (p.Weapon.Id == WeaponId.WindClash)
                    TickWindClash(p, dt);  // (WindClash.cs)
                else if (IsFlameStream(p.Weapon.Id))
                {
                    string ftSrc = CreditTo("weapon");
                    TickFlameStream(p, dt);  // the stream, its taps' cooldown and the ball; Fire is held, never a volley (FlameStream.cs)
                    dmgSrc = ftSrc;
                }
                else if (p.Weapon.Id == WeaponId.WyvernStaff)
                    TickWyvernStaff(p, dt);  // the gale, the Cinder meter, the breath; Fire is held, never a volley (WyvernStaff.cs)
                else if (p.Weapon.Id == WeaponId.FrostLance)
                    TickFrostLance(p, dt);  // the four-step chain (FrostLance.cs)
                else if (p.Weapon.Id == WeaponId.RadiantOrb)
                    OrbTrigger(p);  // Keep It Up: serve, backhand, spike (RadiantOrb.cs)
                else if (p.Weapon.Id == WeaponId.SanguineOrb)
                    VolleyTrigger(p);  // Blood Volley: serve, return, spike (SanguineOrb.cs)
                else if (p.Weapon.Id == WeaponId.LeechTendrils)
                    ThreshTrigger(p);  // the Thresher: seize, slam, slam, drive (LeechTendrils.cs)
                else if (p.Weapon.Id == WeaponId.SpiritFan)
                    FanTrigger(p);  // Updraft: draw, lift, downburst (SpiritFan.cs)
                else if (p.Weapon.Id == WeaponId.AcupunctureNeedles)
                    TickPincushion(p, dt);  // two throws, the leap, the palm thrust (AcupunctureNeedles.cs)
                else if (p.Weapon.Id == WeaponId.TransfusionDarts)
                    TickThirstyDarts(p, dt);  // two throws, the run-up, the tear (TransfusionDarts.cs)
                else if (p.Weapon.Id == WeaponId.WispLantern)
                    WispTrigger(p);  // the five steps: flick, cross, haunt, haunt, tear out (WispLantern.cs)
                else if (p.Weapon.Id == WeaponId.ChainLight)
                    TickLiveChain(p, dt);  // the chain, held, and the Chain Wheel (ChainLight.cs, ChainWheel.cs)
                else if (p.Weapon.Id == WeaponId.Ofuda)
                    TickSerpent(p, dt);  // the Paper Serpent, held (Ofuda.cs)
                else if (p.Weapon.Id == WeaponId.NeedleSwarm)
                    TickNeedleSwarm(p, dt);  // the siphon, the flock and the cage; Fire is held, never a volley (NeedleSwarm.cs)
                else if (p.Weapon.Id == WeaponId.EmbolusSpears)
                    TickEmbolus(p);  // the trigger: Crosscast, Clot Rain, Pinwheel (EmbolusSpears.cs)
                else if (ChargeWeapon(p.Weapon.Id))
                    TickBow(p);  // the bow fires when you let go
                else if (p.Weapon.Id == WeaponId.Katana || p.Weapon.Id == WeaponId.BoStaff || p.Weapon.Id == WeaponId.Nodachi || p.Weapon.Id == WeaponId.Warhammer)
                    TickKatanaFire(p);  // the Katana's combo, or the Bo Staff's, with the next one queued if you tap ahead (Katana.cs)
                else if (p.Weapon.Id == WeaponId.OutOfAmmo)
                    TickOutOfAmmo(p, dt);  // Pin and Carve while Fire is held, the swats and Alt's Mincer, never a volley (OutOfAmmo.cs)
                else if (IsBotWeapon(p.Weapon.Id))
                    TickBotWeapon(p, dt);  // summon the robot, send it, the basic attack (EngineerBots.cs)
                else if (p.Weapon.Id == WeaponId.BumbleRemote)
                    TickBumbleRemote(p, dt);  // you never shoot: the Bumble Bot reads Fire (BumbleRemote.cs)
                else if (p.Weapon.Id == WeaponId.TwinRifleAuto)
                    TickTwinAuto(p, dt);  // the guns aim and fire on their own, no trigger (TwinRifleAuto.cs)
                else if (p.Weapon.Id == WeaponId.ArcKnuckles)
                    TickKnuckleFire(p, dt);  // a click is a move, held runs on (ArcKnuckles.cs)
                else if (p.Weapon.Id != WeaponId.StaticShock && !IsFlameStream(p.Weapon.Id) && p.Weapon.Id != WeaponId.HiveCenser && !InGreatStar(p) && (FangBuffered(p, dt) || p.Firing) && !p.ParryActive && !p.RepelPull && p.FireCd <= 0f && State != MatchState.GameOver && ImplodeReady(p))
                {
                    p.FireCd = p.Weapon.FireInterval / FireRate(p);
                    FirePlayer(p);
                }
                // Riot Repeater: the balls right behind the first.
                if (p.EchoLeft > 0)
                {
                    if (p.ParryActive)
                        p.EchoLeft = 0;
                    for (p.EchoT -= dt; p.EchoLeft > 0 && p.EchoT <= 0f; p.EchoT += p.EchoGap)
                    {
                        p.EchoLeft--;
                        FireFanned(p, p.Aim, 0);
                    }
                }
                if (!OnPathOf(PathId.BloodMoon) && FloorAt(p.Pos) != PathId.BloodMoon && !Has(RunMod.Bloodlust))  // Blood Moon (Paths.cs) and Bloodlust: no regeneration
                {
                    p.Hp = Math.Max(p.Hp, Math.Min(p.HealCap, p.Hp + (PassiveRegen + p.Stats.Regen) * dt));
                }
                if (p.Role == Role.Healer)
                {
                    // The aura heals you too: 1 HP/s, +1 per Sanctuary (its heal multiplier is 1 + stacks).
                    if (!Has(RunMod.Bloodlust))
                        Heal(p, AuraSelfHeal * p.Stats.AuraHealMult * dt, p, AuraSource);
                    foreach (var q in Players.Values)
                        if (q != p && q.Pos.CloserThan(p.Pos, p.AuraRange))
                            Heal(q, AuraHealAt(p, q.Pos) * dt, p, AuraSource);
                    // ...and slowly mends wounds, the Healer's own too (Nov 30 gameplay audit: wounds made the Healer matter less late in a boss's stretch).
                    foreach (var q in Players.Values)
                        if (q.Wound > 0f && !q.Downed && (q == p || q.Pos.CloserThan(p.Pos, p.AuraRange)))
                            q.Wound = Math.Max(0f, q.Wound - q.MaxHp * AuraMend * p.Stats.AuraHealMult * dt);
                }
            }

            TickZones(dt);

            // Standing next to a downed ally slowly brings them back.
            foreach (var p in Players.Values)
            {
                TickReviveToken(p, dt);  // Shop.cs
                if (!p.Downed)
                    continue;
                Player helper = null;
                foreach (var q in Players.Values)
                    if (q != p && !q.Downed && q.Pos.CloserThan(p.Pos, ReviveRange))
                        helper = q;
                if (helper != null)
                {
                    p.Revive += dt / D(DiffKnob.ReviveTime);
                    p.ReviveBy = helper.Id;
                }
                else if (p.ReviveBy == 0)
                    p.Revive = Math.Max(0f, p.Revive - dt * 0.25f);
                // A zone with a revive boost (ExtraRevive: the Censer's cloud, a ward) can finish the revive on its own (it sets ReviveBy to its owner).
                if (p.Revive >= 1f)
                    RevivePlayer(p, 0.35f, PlayerOrNull(p.ReviveBy));
                p.ReviveBy = 0;
            }
        }
    }
}
