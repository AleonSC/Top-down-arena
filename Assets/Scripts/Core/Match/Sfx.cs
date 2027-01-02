using System;

namespace Arena
{
    // Every sound the match raises, by id.
    /// Sound cues raised by the game; the Unity layer plays them.
    public enum Sfx : ushort
    {
        // In name order, one per line: Tools/Ids/ids.py (CI checks it; --fix sorts). Numbers follow from the order.
        None,
        Ability,
        AdrenalineShot,
        AdrenalineThrow,
        AegisStandardPlant,  // Knight ability (KnightAbilitySoundBank.cs)
        AeroaegisCast,
        AeroaegisLift,
        AeroaegisTurn,
        AeroaegisWhirl,
        AirstrikeCall,
        AirstrikeJet,
        AlphaHowl,
        AmmoKnife,
        AmmoSpin,
        AmmoStab,
        ArcaneTetherPull,  // Arcane Tether (ArcanistAbilitySoundBank.cs): the cord cracking out and reeling the ally in.
        ArcCrack,
        ArcFizzle,
        ArcFork,
        ArcHop,
        ArcHum,
        ArcTag,  // Arc Lightning's lock-on (ArcLockSoundBank.cs): a tag, a hop, letting go, a Forked Volley bolt, a fizzle, and the charge hum (a loop). Never sent.
        ArmadilloBounce,
        ArmadilloCurl,
        ArmadilloRam,
        ArmadilloUncurl,
        ArmorCrack,
        ArmorDon,
        ArmorFlare,
        ArmorLand,
        ArmorVestsOut,
        ArrivalBurst,  // An arriving room's sealed doors bursting open as the wave starts (ArrivingRoomSoundBank.cs): the clamps let go, the plates slam into the wall, a deep boom. Played by every screen, never sent.
        ArrivalSeal,  // The arrival tour reaching a room you placed (ArrivingRoomSoundBank.cs): a heavy clamp locking and a low hum. Your own screen only, never sent.
        ArterialSprayClose,
        ArterialSprayGush,
        ArterialSprayOpen,
        AstralProjectionBolt,
        AstralProjectionOut,
        AstralProjectionReturn,
        AstralProjectionSwap,
        BallistaBreak,  // Knight ability (KnightAbilitySoundBank.cs)
        BallistaDrop,  // Knight ability (KnightAbilitySoundBank.cs)
        BallistaLand,  // Knight ability (KnightAbilitySoundBank.cs)
        BallistaLoose,  // Knight ability (KnightAbilitySoundBank.cs)
        BallistaMount,  // Knight ability (KnightAbilitySoundBank.cs)
        BambooGroveBlock,
        BambooGroveBurst,
        BarrierBlast,
        BarrierRaise,
        BastionRaise,  // Bastion (ArcanistAbilitySoundBank.cs): the ring of force tiles rising round you.
        BatSwarmCall,
        BayClack,  // The main menu's bay (MenuMachine.cs, version 2 of Docs/Mockups/menu-bay-doors.html): a flap click per header letter, a clamp, the doors' servo whine (and backwards) and the keys' tick. Never sent.
        BayClamp,
        BayServo,
        BayServoBack,
        BayTick,
        BearClaw,
        BearMaul,
        BearRise,
        BeeBounce,  // A bee bouncing off honey (the Honeybee Staff; ThrowWeaponSoundBank.cs).
        BeeHarvest,
        BeeHatch,
        BeeSplash,  // ... a golden one's sting bursting.
        BigExplode,
        BladedDiveCut,  // Knight ability (KnightAbilitySoundBank.cs)
        BladedDiveReset,  // Knight ability (KnightAbilitySoundBank.cs)
        BladedDiveRush,  // Knight ability (KnightAbilitySoundBank.cs)
        BladeRise,
        BlastBriar,
        BlastDrink,
        BlastHit,
        BlastHook,  // The Blood Blast (BloodBlastSoundBank.cs): the chain's five steps, a hit landing, Crimson Tide and its blood coming home, the Blood Vortex. Sent.
        BlastMoon,
        BlastReturn,
        BlastSaws,
        BlastTalons,
        BlastTide,
        Blink,
        BlinkCast,  // Blink card (ArcanistAbilitySoundBank.cs): the teleport.
        BlizzardCast,
        BloodbathDrain,
        BloodbathFlood,
        BloodbathGurgle,
        BloodBoilIgnite,
        BloodBoilSimmer,
        BloodBoilSteam,
        BloodDebtBorrow,
        BloodDebtCoin,
        BloodDebtForfeit,
        BloodDebtPaid,
        BloodFreezeWave,
        BloodGardenBloom,
        BloodGardenFling,
        BloodGardenSprout,
        BloodGiftShield,
        BloodGiftTransfuse,
        BloodGolemCollapse,
        BloodGolemFist,
        BloodGolemForm,
        BloodGolemGather,
        BloodGolemHurl,
        BloodGolemSlam,
        BloodGolemSplat,
        BloodRavagerBurst,
        BloodRavagerCollapse,
        BloodRavagerLash,
        BloodRavagerStep,
        BloodRitualClaw,
        BloodRitualImps,
        BloodRitualInscribe,
        BloodRitualPop,
        BloodRitualPortal,
        BloodShellBurst,
        BloodShellDrop,
        BloodShellForm,
        BloodShellHit,
        BloodShellWhirl,
        BloodTotemBurst,
        BloodTotemPlant,
        BloodWallCrash,
        BloodWallGrab,
        BloodWallRise,
        BloodWallSplat,
        BlossomStormCast,
        BlossomStormWind,
        BoFalls,  // The Bo Staff (BoStaffSoundBank.cs): each step (sent at the press, timed to its strikes), a strike landing, a switch with no move. Sent.
        BoGate,
        BoHit,
        BoKick,
        BoltCharge,
        BoltDash,
        BoltDischarge,
        BoMill,
        BoneClubCrush,
        BoneClubHit,
        BoneClubSmash,
        BoneClubSwing,
        BoneColossusSlam,
        BoneCrumble,
        BoneFuse,
        BoPillar,
        BoPool,
        BoRam,
        BoReap,
        BossBuzz,
        BossCage,
        BossCharge,
        BossChime,  // soft cues for bosses' abilities (BossSounds.cs)
        BossChomp,
        BossCrack,
        BossGong,
        BossLaser,
        BossLaserWarn,  // Bosses' own mechanics (SoundBank.cs recipes; wired in each boss's file).
        BossPulse,
        BossRumble,
        BossScythe,
        BossShift,
        BossSiren,
        BossSlam,
        BossSplat,
        BossThunder,
        BossWarp,
        BossWhoosh,
        BoSweep,
        BoTap,
        BothBarrels,  // the Double Barrel's Alt going off (DoubleBarrelSoundBank.cs)
        BoToMountain,
        BoToRiver,
        BrawlerCrash,
        BrawlerFinisher,
        BrawlerGrab,
        BrawlerJab,
        BreachCharge,  // Breach (ArcanistAbilitySoundBank.cs): the charge's arming beeps and the shaped blast through the wall.
        BroodQueenDrop,
        BroodQueenLand,
        BroodQueenSpit,
        BruteBash,
        BruteDie,
        BruteGrunt,
        BruteStep,
        BubbleBurst,
        BubbleCast,
        BubbleFeed,
        BubbleFizzle,
        BulldozeCharge,
        BullKick,
        BullSwing,
        BulwarkBrace,
        BulwarkFull,
        BulwarkRepulse,
        BulwarkSlam,
        BulwarkSoak,
        BulwarkSwing,
        BulwarkThrow,
        BumbleRise,
        BumbleSting,
        CaltropDrop,  // Knight ability (KnightAbilitySoundBank.cs)
        CaltropScatter,  // Knight ability (KnightAbilitySoundBank.cs)
        CannonCallFire,  // Knight ability (KnightAbilitySoundBank.cs)
        CannonCallLand,  // Knight ability (KnightAbilitySoundBank.cs)
        CannonCallReload,  // Knight ability (KnightAbilitySoundBank.cs)
        CatNap,  // Sleepy Cat (SleepyCatSoundBank.cs): the cat's yawn as it curls up, then a soft purr. Sent as the nap starts.
        CavalryCharge,  // Knight ability (KnightAbilitySoundBank.cs)
        CenserBell,
        CenserBless,
        CenserCatch,
        CenserHit,
        CenserHitHeavy,
        CenserLand,
        CenserRise,
        CenserSweep1,  // The Censer (CenserSoundBank.cs): the Sweep and Return Sweep, the Rising Swing (CenserRise), the Benediction's whirl, a hit landing (and a heavy one),; the blessing as a heal goes out, the Benediction's bell, Censer Cast thrown, its landing, and the head caught back. Sent by the host; the swings and hits use the Weapons volume.
        CenserSweep2,
        CenserThrow,
        CenserWhirl,
        CereBreak,
        CereSummon,  // Ceremonial Armor (CeremonialArmorSoundBank.cs): a plate summoned (a chime, the drop and the click into its slot, 0.55 s in), a plate shattering. Sent.
        ChainWheelCrack,
        ChainWheelSpin,
        ChakraReservesRefresh,
        ChakraReservesThread,
        ChaliceOfLifeCast,  // Knight ability (KnightAbilitySoundBank.cs)
        ChaliceSip,  // Knight ability (KnightAbilitySoundBank.cs)
        ChalkBite,  // The Spirit Chalk (SpiritChalk.cs, ChalkSoundBank.cs): a fox's bite; a crane or a fox drawn; the crane through someone; its mending; the tiger landing;
        ChalkDraw,  // Whale Breach's circle drawn; the tiger drawn and rearing up.
        ChalkHit,
        ChalkMend,
        ChalkPounce,
        ChalkRing,
        ChalkTiger,
        ChickCatch,
        ChickCross,
        ChickCut1,  // The Rubber Chicken skin's sound pack for the Twin Blades (ChickenSoundBank.cs), one for each Twin cue: picked by the host from
        ChickCut2,
        ChickDraw,
        ChickHit,
        ChickHitHeavy,
        ChickMoonfall,
        ChickSpin,
        ChickThrow,
        CircusLand,  // ... and one comes down
        CircusMark,  // the Rocket Pod's laser marks one (RocketPod.cs; GunWeaponSoundBank.cs)
        CircusUp,  // ... its rockets climb
        Clang,  // Knight swings, and a shield taking a hit
        ClaymoreBeep,
        ClaymorePlant,
        ClaymoreReady,
        CloneMedicsBlock,
        CloneMedicsCast,
        CloneMedicsPop,
        ClotCrystalsGrow,
        ClotCrystalsMelt,
        ClotCrystalsShatter,
        ClotCrystalsSnap,
        ColossusCrumble,
        ColossusRise,
        ColossusSlam,
        ColossusStomp,
        ConsecrateCross,  // Knight ability (KnightAbilitySoundBank.cs)
        CounterHit,  // A counter hit (CounterHits.cs; SkillSoundBank.cs): a hard crack and a rising ring. Sent; the Effects volume.
        CoverBreak,
        CoverDeploy,  // Deployable Cover (CoverSoundBank.cs): a row bursting up, marching on (sent with FxKind.CoverRise); a plate breaking, sinking away, a shot ringing off it (played by each screen from FxKind.CoverBreak/CoverFold/CoverHit, never sent)
        CoverFold,
        CoverMarch,
        CoverTing,
        CrimsonHarvestRip,
        CrimsonHarvestSplash,
        CrimsonHarvestThrob,
        CrimsonHarvestThrow,
        CrimsonMaw,  // The Crimson Maw (CrimsonMaw.cs, SanguineSoundBank.cs): the slam, the jaws rising, three bites and the spit, all in one.
        CrimsonMawClot,  // ...the clot landing on an ally.
        CrtLine,
        CrtPower,  // New run's CRT boot into the lobby (LobbyCrt.cs, PlayCrtEntryCues): power-on thump, a key per typed character, a beep per log line, the scan line's sweep, and the ready chime. Never sent.
        CrtReady,
        CrtSweep,
        CrtType,
        DancingBladeCross,
        DancingBladeCut,
        DartDive,  // The Transfusion Darts (TransfusionDarts.cs, DartSoundBank.cs): the ring comes down, the healing, torn out, five at once. DrawGather... are Full Draw's (FullDraw.cs).
        DartMend,
        DartTear,
        DartThrow,
        DartVolley,
        DeadWeightRise,  // The Implosion (SpellWeaponSoundBank.cs): a moon hooked, the three coming down and the blast, Dead Weight going up, and down. Sent.
        DeadWeightSlam,
        DecoyBonk,
        DecoyFold,
        DecoyPop,
        DecoySqueak,
        DecoyThrow,  // Decoy Dummy (DecoyDummySoundBank.cs): the throw and puff-up, a hit's rubber squeak, the pop and zip, the deflate. Played by each screen from the zone and FxKind.DecoyHit/DecoyPop/DecoyFold, never sent.
        DefibFull,
        DefibShot,
        DiskClick,
        DiskEject,
        DiskFly,
        DiskLift,  // Picking a profile disk (ProfileTransition.cs, DriveSlot.cs): the clamps unlatching, the disk's whoosh, its clack as it tips flat, the slide into; the drive slot (and the eject going back), the latch click, the drive reading, and a ready chime. Your own screen only, never sent.
        DiskRead,
        DiskReady,
        DiskSlide,
        DiskTip,
        DodgeSwish,  // The Dodge (DodgeSoundBank.cs, Cloth Swish of Docs/Mockups/dodge-sounds.html): a soft fabric rush as you dodge. Your own screen only; the Effects volume.
        DogmaBite,
        DogmaDevour,
        DogmaHome,
        DogmaRoar,  // Dragon's Dogma (DogmaSoundBank.cs): the cast's roar, a devour, a big one bitten, it coiling back in. Sent.
        DollBind,  // The Straw Doll (StrawDoll.cs, NeedleSoundBank.cs): bound, a stab, and nailed down. The needles: NeedleFan and NeedleFlick thrown, NeedlePalm, NeedleHeal.
        DollNail,
        DollStab,
        DoubleBarrelShot,
        DoubleBarrelSnap,  // the Double Barrel's reload snapped shut on time (DoubleBarrelSoundBank.cs)
        Downed,
        DragonBreath,  // a Double Barrel's dragon's breath shell going off (DoubleBarrelSoundBank.cs)
        DragPylonDeploy,  // Drag Pylon (ArcanistAbilitySoundBank.cs): the spike driven in and its gravity field humming up.
        DrawbridgeChains,  // Knight ability (KnightAbilitySoundBank.cs)
        DrawbridgeSlam,  // Knight ability (KnightAbilitySoundBank.cs)
        DrawDrink,
        DrawGather,
        DrawKick,
        DrawRam,
        DrawStab,
        DtBlast,
        DtDrop,  // Deployable Turret (DeployTurretSoundBank.cs): the drop, a heavy round, the barrels spinning up, the overheat, the blast, the early dismount. Played by each screen from the zone, never sent.
        DtHeat,
        DtLatch,
        DtShot,
        DtSpool,
        EarthballHurl,
        EmbolusBlast,  // The Embolus Spears (EmbolusSpears.cs, EmbolusSoundBank.cs): the Great one going off.
        EmbolusBurst,  // ... the Clot Rain's spears, all at once.
        EmbolusFuse,  // ... the two becoming one over the head, and growing.
        EmbolusHurl,  // ... the Great one thrown.
        EmbolusPierce,  // ... one going through an enemy.
        EmbolusRain,  // ... the rain coming down, all of it.
        EmbolusRecall,  // ... torn back to the hands.
        EmbolusSky,  // ... both hurled up.
        EmbolusThrow,  // ... one thrown.
        EmbolusWheel,  // ... both swung round on their cords.
        EnemyLaunch,
        EnemyShot,
        ExcaliburChop,  // Knight ability (KnightAbilitySoundBank.cs)
        ExcaliburDraw,  // Knight ability (KnightAbilitySoundBank.cs)
        ExcaliburFlood,  // Knight ability (KnightAbilitySoundBank.cs)
        ExcaliburLand,  // Knight ability (KnightAbilitySoundBank.cs)
        ExcaliburRaise,  // Knight ability (KnightAbilitySoundBank.cs)
        ExcaliburSwing,  // Knight ability (KnightAbilitySoundBank.cs)
        ExcaliburTable,  // Knight ability (KnightAbilitySoundBank.cs)
        ExcaliburTake,  // Knight ability (KnightAbilitySoundBank.cs)
        Explode,
        ExsanguinateDrain,
        ExsanguinateLash,
        ExsanguinateSlam,
        EyeCast,
        EyeHum,
        EyeRelease,
        FanDownburst,  // The Spirit Fan (FanSoundBank.cs): its chain's landing, its three swings; the Great Fan opening, and swept. Sent.
        FanDraw,
        FanLeap,
        FanLift,
        FlailCatch,
        FlailReel,
        FlailRupture,
        FlailSmash,
        FlailSpin,
        FlailSwing,
        FlailThrow,
        FlakFall,  // The Flak Cannon (FlakSoundBank.cs): a shell coming down, the gun stood on its butt, a skip's burst
        FlakPlant,
        FlakSkip,
        FlameWallCast,
        FlameWallFlare,
        FlameWallScorch,
        FlashFireCast,
        FloodCast,  // Flood (FloodSoundBank.cs): the stamp and splash, the water lapping, the pool draining. Played by each screen from the pool's clock, never sent.
        FloodDrain,
        FloodLap,
        ForbiddenPathBite,
        ForbiddenPathClaw,
        ForbiddenPathGate,
        ForbiddenPathShed,
        FortressRaise,
        Freeze,
        FrostBackhand,
        FrostBloom,
        FrostBreak,
        FrostCrescent,  // The Frost Lance (FrostSoundBank.cs): the chain's four steps (the quake's wind-up, then its stamp), a crystal bursting, a freeze, a shatter, a parry breaking the lance. Sent.
        FrostFan,
        FrostFreeze,
        FrostShatter,
        FrostSlam,
        FrostSlamWind,
        FtBallForm,  // a stream weapon's stream breaking off into a ball (FlameStreamSoundBank.cs)
        FtFireBurst,
        FtFireLoop,  // the Flamethrower's stream (a loop)
        FtFireWave,
        FtGaleBurst,
        FtGaleLoop,  // the Gale Gun's stream (a loop)
        FtGaleWave,
        FtWaterBurst,
        FtWaterLoop,  // the Water Gun's stream (a loop)
        FtWaterWave,
        FumaBurst,
        FumaCatch,
        FumaCyclone,
        FumaLash,
        FumaReel,
        FumaSlam,
        FumaThrow,
        GaleCast,  // Gale Wall (GaleWallSoundBank.cs): the cast, the field's hum (a loop), a catch, the full chime, the unleash. Played by each screen from what it sees, never sent.
        GaleCatch,
        GaleFull,
        GaleHum,
        GaleUnleash,
        GameOver,
        GateCrash,  // The boss gate corrupting the arena (BossGateSoundBank.cs): the hub going down, a burst of glitch, the hub back, the static (a loop). Played by each screen, never sent.
        GateGlitch,
        GateMend,
        GateStatic,
        GauntletCharge,  // Knight ability (KnightAbilitySoundBank.cs)
        GauntletImpact,  // Knight ability (KnightAbilitySoundBank.cs)
        GauntletReturn,  // Knight ability (KnightAbilitySoundBank.cs)
        GauntletSlap,  // Knight ability (KnightAbilitySoundBank.cs)
        GauntletThrow,  // Knight ability (KnightAbilitySoundBank.cs)
        GlacialTombCast,
        GlovesCrumble,
        GlovesGather,
        GlovesHaymaker,
        GlovesJab,
        GlyphBrand,
        GlyphScribe,
        GolemHurl,
        GolemRise,
        GolemWallCrumble,
        GolemWallRise,
        GoreBones,  // ...the bone bursting overhead and coming down.
        GoreHeartBeat,
        GoreHeartBurst,
        GoreHeartLand,
        GoreHeartOut,  // ...the heart torn out, landing, beating, bursting.
        GoreMortarLob,
        GoreRib,  // The Gore Mortar (GoreMortar.cs, GoreSoundBank.cs): a rib torn out for the second shell.
        GoreSplat,  // ...a glob bursting on them.
        GrandSigilBind,
        GrandSigilInscribe,  // Grand Sigil (ArcanistAbilitySoundBank.cs): the circle inscribed, a glyph binding an enemy, the frozen shots released.
        GrandSigilRelease,
        GrappleFire,  // Grapple (Grapple.cs; DodgeSoundBank.cs): the hook leaving, a short zip. Sent; the Effects volume.
        GrappleLatch,  // ...and catching: a metal clank. Sent.
        Graze,  // Graze (Graze.cs, GrazeSoundBank.cs): an enemy shot skimming past you. Played by your own screen, never sent.
        GreatCrash,
        GreatFanGrow,
        GreatFanSweep,
        GreatHit,
        GreatHitHeavy,
        GreatHurl,
        GreatSkewer,
        GreatStarCatch,
        GreatStarThrow,  // The Shuriken's Great Star (NinjaSoundBank.cs; GreatStar.cs): the throw, the catch. Sent.
        GreatSwing,  // The Greatsword (GreatswordSoundBank.cs): the guard going up, a bullet stopped on it, Temper full and the Rend. Sent by the host; the Rend uses the Weapons volume.
        GreatWrench,  // ... wrenched out of somebody too heavy to lift
        GrenadeSkip,  // Grenade Launcher: a skipping grenade going off as it touches the floor
        GrenadeThump,
        GrimoireArc,
        GrimoireBolt,
        GrimoireNova,
        GuardRise,
        GustGateBoost,
        GustGateCast,
        HalberdChop,
        HalberdDrag,
        HalberdRend,
        HalberdSweep,
        HalberdWheel,
        HallowedBladeCall,  // Knight ability (KnightAbilitySoundBank.cs)
        HallowedBladeLand,  // Knight ability (KnightAbilitySoundBank.cs)
        HallowedBladePulse,  // Knight ability (KnightAbilitySoundBank.cs)
        HammerHurl,
        HammerMill,
        HammerSlam,
        HammerSwing,
        HammerThunder,
        HealingDashMist,
        HealRainCast,
        HeartbeatFinal,
        HeartbeatPulse,
        HeartbeatWind,
        HeartlineBeat,  // Vein Tether (VeinTether.cs, Lamprey.cs, VeinSoundBank.cs): a heartbeat down the beam; what it built up bursting. Lamprey... are its Alt's.
        HeartlineBurst,
        HeartOfTheSwarmBeat,
        HeartOfTheSwarmForm,
        HeartOfTheSwarmMend,
        HeliRotor,  // The Attack Helicopter (HeliSoundBank.cs), played by each game itself from the look: the rotor's loop, a chaingun round,
        HeliShot,
        HeliSpin,
        Hit,
        HiveCenserCall,
        HiveCenserPour,
        HolyLanceLand,  // Knight ability (KnightAbilitySoundBank.cs)
        HolyLanceRainCall,  // Knight ability (KnightAbilitySoundBank.cs)
        HoneyRaidBuzz,
        HoneyRaidSet,
        HoneyRaidSplash,
        HoneySpray,
        HospitalOpen,
        HospitalPack,
        HospitalRaise,
        HospitalShrine,
        HoundBite,
        HoundHowl,
        HoundMend,
        HoundPounce,
        HoundRaise,
        HoundWhistle,
        HundredCranesCast,
        HundredCranesLaunch,
        HundredCranesScatter,
        Hurt,
        HydraRise,
        IceArmorBurst,  // Ice Armor (ElementalistAbilitySoundBank.cs): bursting off you, growing on, icicles shot into whoever struck you
        IceArmorOn,
        IceArmorStrike,
        IceShardsForm,
        IceShardsLaunch,
        IceSpinWhirl,  // Ice Shards' Shard Spin (IceSpinSoundBank.cs): a looping whirl, played locally, never sent.
        ImpBurst,  // The Imp Caller (ThrowWeaponSoundBank.cs): imps going off, one landing on a back, the finger snap; RingDance, RingDanceBat: the dance, a shot batted away.
        ImpLatch,
        ImpRise,
        ImpSend,
        ImpSnap,
        IronFistPunch,
        JuggFlakPing,
        JuggShed,
        JuggSuitOn,
        KatanaBurstSfx,  // The Katana's finisher (KatanaSoundBank.cs): the Momentum Burst's ground stab and shockwave, the caltrops thrown. Sent.
        KatanaCaltrops,
        KatanaChain1,
        KatanaChain2,
        KatanaChain3,
        KatanaChain4,
        KatanaChain5,
        KatanaHit,
        KatanaLunge,
        KatanaStrikeCut,
        KatanaSwipe1,  // The Katana (KatanaSoundBank.cs, the Steel set of Docs/Mockups/katana-sounds.html; Katana.cs). Sent by the host: the quick slashes, the Burst's wind-up, the dash (KatanaLunge), a cut landing (the first five use the Weapons volume), Engetsu (KatanaStrikeCut) and a chime per step.
        KatanaSwipe2,
        KatanaWindup,
        KineticGraspBurst,
        KineticGraspLift,  // Kinetic Grasp (ArcanistAbilitySoundBank.cs): the knot lifted, thrown, and bursting where it lands.
        KineticGraspThrow,
        KnuckleArm,
        KnuckleCounter,
        KnuckleGrab,  // Chain Fist (ArcKnucklesSoundBank.cs): it catches one. Sent.
        KnuckleHook,  // The Meteor Hammer going over. Sent.
        KnuckleImpact,  // A punch connecting (ArcKnucklesSoundBank.cs; sent with FxKind.KnuckleHit): a light knock, a heavy one.
        KnuckleImpactHeavy,
        KnuckleJab,  // The Arc Knuckles (ArcKnucklesSoundBank.cs, the Arc Coil look): a jab or cross; with the Uppercut, a hammer's slam, the Counter Hammer's, and the coils charging when a perfect parry arms it. Sent.
        KnuckleRocket,  // The Chain Fist firing off, and a Haymaker landing (KnuckleRocketHit). Sent.
        KnuckleRocketHit,
        KnuckleSlam,
        KnuckleThrow,  // The Haymaker's swing. Sent.
        KnuckleUpper,
        KusariCut,
        KusariSlam,
        KusariSnap,
        KusariThrow,
        LampreyGulp,
        LampreyLunge,
        LampreyPour,
        LanceBreach,
        LanceHaul,
        LanceHitHeavy,
        LanceHitSfx,
        LanceHookOut,
        LanceImpactSfx,
        LanceJab,  // The Lance (LanceSoundBank.cs, the Breach): a jab, the Wide Sweep, the Breaching Thrust (from the click: the wind-up, then the thrust), a hit landing (and the; Breaching Thrust's heavy one), an Impact (a shoved enemy into another) and a wall slam, Hook & Haul thrown and its haul. Sent by the host; the first four use the Weapons volume.
        LanceSweep,
        LanceWall,
        LandSharkBite,
        LandSharkSurface,
        LashCross,
        LashFlay,
        LashRip,
        LashSpine,
        LashThousand,
        LashUndertow,
        LashViper,
        LastStandEnd,  // Knight ability (KnightAbilitySoundBank.cs)
        LastStandPlant,  // Knight ability (KnightAbilitySoundBank.cs)
        LaunchBeam,
        LaunchHud,
        LaunchLand,
        LaunchRipple,
        LaunchSweep,  // A run launching (LaunchIntro.cs): your own screen only, never sent.
        LayOnHands,  // Knight ability (KnightAbilitySoundBank.cs)
        LeapSlamJump,  // Knight ability (KnightAbilitySoundBank.cs)
        LeapSlamLand,  // Knight ability (KnightAbilitySoundBank.cs)
        LeechDrive,  // Leech Tendrils (LeechTendrils.cs, SwallowWhole.cs, LeechSoundBank.cs): all of them driven into the floor (and the cannonball landing); the tendrils seizing; lashing out; one slammed down.
        LeechGrab,
        LeechLash,
        LeechSlam,
        LegionHowl,
        LevelUp,
        LifelineSurge,
        LightCut1,  // The Lightbringer (LightSoundBank.cs): Dawn and Mercy Cuts, Halo Turn (from the click), Noon (from the click: the swell up to the blow, then the chord) and a Radiant Noon; a cut landing, a shaft of sunlight falling, a heal and a ward on an ally, and Searing Dawn (from the key: the swell up to the burst).
        LightCut2,
        LightHalo,
        LightHeal,
        LightHit,
        LightNoon,
        LightOrbRise,
        LightRadiant,
        LightShaft,
        LightWard,
        LitTankCannon,
        LitTankEngine,  // A Literal Tank (LitTankSoundBank.cs): the engine's loop, the main gun, the drop's whistle (sent with the cast), the landing,; the last seconds' beep, the hatch. The rest are played by each screen from the look or the shell, never sent.
        LitTankFall,
        LitTankHatch,
        LitTankLand,
        LitTankWarn,
        LiveChainBlast,
        LiveChainBurn,
        LiveChainEnd,
        LiveChainLink,
        LiveChainRun,
        LiveChainThrow,
        LockUpBlast,  // Lock-Up (LockUp.cs, WispSoundBank.cs): blowing open, landing, thrown.
        LockUpShut,
        LockUpThrow,
        LumenWardCast,
        LungerDie,
        LungerLand,
        LungerLeap,
        LungerPad,  // their footsteps
        LungerTell,
        MaelstromCatch,  // the Maelstrom card (Maelstrom.cs; DodgeSoundBank.cs): a soft magnetic blip as a shot is caught. Sent.
        MaelstromFling,  // ...and the caught shots flung: a rising snap. Sent.
        MaidenBack,
        MaidenCage,
        MaidenShut,
        MammothRift,
        MammothSlam,
        MartyrRevive,
        MartyrWard,
        MartyrWardBreak,
        MedPylonDeploy,  // Med Pylon (ArcanistAbilitySoundBank.cs): the pylon planted, and its beam locking onto a teammate.
        MedPylonLock,
        MendingWebSpin,
        MendPulseBeat,
        MendPulseClose,
        MendPulseThump,
        MendPulseWave,
        MenuEject,
        MenuHover,  // A saved run's row being hovered (RunRowHover in MenuHolo.cs, look A of Docs/Mockups/menu-hover-sounds.html): a tape-head tick. Never sent.
        MenuKey,
        MenuPlay,  // The main menu and saved-runs screen in the holo look (MenuSoundBank.cs): played by your own screen, never sent.
        MenuQuit,
        Meow,  // Sleepy Cat (SleepyCatSoundBank.cs): one meow, three takes. Sent with each meow.
        MeteorDrop,  // Meteor (ElementalistAbilitySoundBank.cs, Meteor.cs): let go of; full grown; called and growing. Sent.
        MeteorFall,
        MeteorFull,
        MeteorGrow,
        MeteorImpact,
        MittCatch,  // the Flak Mount catching a bullet (FlakMount.cs; GunWeaponSoundBank.cs)
        MittThrow,  // ... throwing them all back
        MittWind,  // ... winding up
        MoonHook,
        MoonHowl,
        MoonsFall,
        MyDomainCast,  // My Domain (ArcanistAbilitySoundBank.cs): time stopping, a stored hit landing, time starting again.
        MyDomainHit,
        MyDomainRelease,
        NanoSpray,
        NeedleFan,
        NeedleFlick,
        NeedleHeal,
        NeedlePalm,
        NimbusBolt,
        NimbusRise,
        NinjaBlink,
        NinjaFanBurst,
        NinjaFanOpen,
        NinjaLotusCast,
        NinjaStepCast,
        NinjaStepStrike,
        NinjaVanish,
        NodBlock,  // The Nodachi (NodachiSoundBank.cs): each step (sent at the press, timed to its strikes), a cut landing, a shot blocked, a switch with no move. Sent.
        NodEbb,
        NodHikizuri,
        NodHit,
        NodIssen,
        NodKabuto,
        NodKasumi,
        NodKesagiri,
        NodSurge,
        NodSuriage,
        NodTatsumaki,
        NodToGuard,
        NodToStorm,
        NodTsuka,
        NovaBurst,  // Played by each screen from what it sees, never sent (they were a side enum each while this was a byte): the Nova and Turret; (SentryNovaSoundBank.cs), Bullet Rain (BulletRainSoundBank.cs), the Stonespear (StonespearSoundBank.cs), footsteps' two layers; (FootstepSoundBank.cs), the menus' hover tick and click, and a wall pushed out (SoundBank.cs).
        NunClap,  // The Nunchaku (NunchakuSoundBank.cs): each step (sent at the press, timed to its hits), a stick landing, the wheels spinning up, a shot deflected, the volley. Sent.
        NunCoil,
        NunCross,
        NunDrum,
        NunFall,
        NunGate,
        NunGuard,
        NunHit,
        NunLink,
        NunRotor,
        NunSaw,
        NunSnap,
        NunSwat,
        NunVolley,
        OathCharge,  // Knight ability (KnightAbilitySoundBank.cs)
        OathGrab,  // Knight ability (KnightAbilitySoundBank.cs)
        OathWard,  // Knight ability (KnightAbilitySoundBank.cs)
        OctopusBurst,
        OctopusPop,
        OctopusSlap,
        OneWayBump,  // A One-way piece's door bumped from the wrong side (OneWayDoorSoundBank.cs): played by your own screen when it holds you back, never sent.
        OniMaskFeed,
        OniMaskOff,
        OniMaskRoar,
        OracleGong,
        OrbBackhand,  // The Radiant Orb (RadiantOrb.cs, OrbSoundBank.cs): the backhand; off an enemy; through an ally; the serve; the smash; it landing.
        OrbBounce,
        OrbHeal,
        OrbitalLaser,  // Orbital Laser (OrbitalSoundBank.cs): the whole strike in one take (uplink chirp, lock-on beeps, charge whine, the impact, the beam's roar, the sizzle). Sent.
        OrbServe,
        OrbSmash,
        OrbSpike,
        OverdriveCast,  // Overdrive card (ArcanistAbilitySoundBank.cs): the engine revving up.
        PactBreak,
        PactChains,
        PactReturn,
        PaddleRub,  // the Defib Cannon's paddles rubbed together (DefibCannon.cs; GunWeaponSoundBank.cs)
        PaddleSlam,  // ... and into the floor
        PauseClose,
        PauseSettle,  // The pause menu's sounds (WindowAnim.cs): your own screen only, never sent.
        PerfectDodge,  // A perfect dodge (PerfectDodge.cs; SkillSoundBank.cs): a rushing swoop and a bright chime. Sent; the Effects volume.
        PerfectParry,  // A perfect parry (Parry.cs; ParrySoundBank.cs): a bright ping and the needle leaving. Sent; the Effects volume.
        PhalanxBoneBreak,
        PhalanxCrumble,
        PhalanxGate,
        PhaseShift,  // Phase Shift (MoveSwaps.cs; DodgeSoundBank.cs): a hollow glassy whoosh as you turn to a ghost. Your own screen only; the Effects volume.
        PhaseStepBlink,
        PhaseStepBurst,
        PhoenixCry,
        PhoenixPulse,
        PhoenixRebirth,
        Pick,
        PickAbsorb,
        PickCardLand,
        PickCardOut,
        PickRare,
        PickReturn,
        PickRise,  // The upgrade picker opening and closing (PickIntro.cs, PickOutro.cs): played on your own screen only, never sent.
        Pickup,
        PickupBig,
        PilgrimsStandardPlant,  // Knight ability (KnightAbilitySoundBank.cs)
        PillMortarBurst,
        PillMortarFire,
        PillMortarFireBig,
        PillMortarPop,
        PillMortarToss,
        PistolWhipSwing,
        PitFall,  // Pits (PitSoundBank.cs): a body falling into a pit (a whoosh down and a far-off thud), sent with FxKind.PitFall
        PitLand,  // ...your own landing back on safe ground (local)
        PitWind,  // ...the low wind up out of a pit near you: a loop, played locally, never sent
        PoisonDartPuff,
        PoisonDartSpread,
        PossessRelease,
        PossessShot,
        PossessTake,  // Possess (ArcanistAbilitySoundBank.cs): sliding into the enemy, its borrowed shots, snapping back to your body.
        PressurePointJab,
        PressurePointMark,
        PressurePointSeal,
        ProfSelect,  // The profile picker and the menu trading places (ProfileTransition.cs): your own screen only, never sent.
        QuakeBreach,
        QuakeBurrow,
        QuakeSink,
        QuakeStomp,
        QuarterstaffGather,
        QuarterstaffHalo,
        QuarterstaffSlam,
        QuarterstaffSwipe,
        RailspikeShot,
        RainCast,
        RainEnd,
        RainPatter,
        RapierFlourish,
        RapierGuard,
        RapierParry,
        RapierThrust,
        RedLeapBlast,
        RedLeapLand,
        RedLeapSwell,  // Its Red Leap (RedLeap.cs): he swells; the blast that throws him; him landing.
        Revive,
        RevolverShot,
        RiftOrbCollapse,
        RiftOrbLob,
        RingDance,
        RingDanceBat,
        RiotAttack,
        RiotBag,  // The Riot Repeater (RiotSoundBank.cs): the Beanbag shot, landing and its shell going in; a rubber ball shot (and the lever), bouncing on
        RiotBagHit,
        RiotBagLoad,
        RiotBall,
        RiotBounce,
        RiotDie,
        RiotHup,
        RiotShatter,
        RiotStep,
        RiotWhoosh,
        RiotYell,  // The Rioter (RioterSoundBank.cs, the Mob voice): the yell on coming within earshot, the hit, the bottle's wind-up, its; throw (sent), the bottle breaking, the death, a running step. Played by each screen from what it sees (MeleeSounds.cs), never sent but the throw.
        RivetFan,
        RivetShot,
        Roar,
        RoarBreath,  // the Tank Soldier's Roar (SoldierAbilitySoundBank.cs): the breath drawn in, then the iron lion's roar.
        RoarLion,
        RoarTaunt,
        RockBack,  // somebody too heavy to move rocking back from a push (RockBack.cs; SoundBank.cs)
        RocketCall,
        RocketLaunch,
        RocketPodLand,
        RocketPodShot,
        RocketTake,
        RocketTubeDrop,
        RodAbsorb,
        RodCast,
        RodentPortal,
        RodentSqueak,  // Rodent Minigun (RodentSoundBank.cs): a rodent squeaking out of the portal (each shot, quiet), the portal tearing open (sent with the cast).
        RodSpark,
        RodStrike,
        RopeSwing,  // ... its jump rope coming round
        RoyalDiveCrash,
        RoyalDiveLeap,  // Royal Dive card (ArcanistAbilitySoundBank.cs): the buzzing leap and the honey crash.
        RunContinue,
        RunDelArm,
        RunDelete,
        RunicArrayBlade,
        RunicArrayOpen,  // Runic Array (ArcanistAbilitySoundBank.cs): the rift opening and each blade it lets out.
        SacrificialRitualDeath,
        SacrificialRitualReturn,
        SacrificialRitualRite,
        SacrificialRitualScythe,
        SafeRoomLock,
        SafeRoomSeal,
        SafeRoomUnseal,
        SanctumCast,
        SanctumChime,
        SanctumFinale,
        SanctumGlassChime,  // Knight ability (KnightAbilitySoundBank.cs)
        SanctumGlassRaise,  // Knight ability (KnightAbilitySoundBank.cs)
        SanctumGlassShatter,  // Knight ability (KnightAbilitySoundBank.cs)
        SanctumSigilBurst,
        SanctumSigilCast,  // Sanctum Sigil (ArcanistAbilitySoundBank.cs): the runes rising round you and one bursting.
        SanguineRainEnd,
        SanguineRainPatter,
        SanguineRainSeed,
        SanguineRainSiphon,
        ScytheThrowCast,  // Scythe Throw card (ArcanistAbilitySoundBank.cs): the scythe whirling out, and caught.
        ScytheThrowCatch,
        SearingDawn,
        SenbonSeekersLaunch,
        SenbonSeekersReady,
        SerpentPour,
        SerpentRustle,
        SerpentScatter,
        ShadowCloneSeal,
        ShadowGongCut,
        ShadowGongDrop,
        ShadowGongSheathe,
        ShadowGongSmoke,
        ShadowGongStrike,
        ShardFling,
        ShardRise,
        ShieldWallBreak,  // Knight ability (KnightAbilitySoundBank.cs)
        ShieldWallRaise,  // Knight ability (KnightAbilitySoundBank.cs)
        Shockwave,
        ShockwaveCast,  // Shockwave card (ArcanistAbilitySoundBank.cs): the ground-shaking wave.
        ShotAssault,
        ShotBow,
        ShotCannon,
        ShotFireball,  // The Fireball (FireballSoundBank.cs, Deep Roar of Docs/Mockups/fireball-sounds.html): the launch roar (the weapon's Sound) and the burn when it ignites an enemy. Sent.
        ShotFireballBurn,
        ShotKunai,  // The Ninja DPS (NinjaSoundBank.cs, the Shinobi set of Docs/Mockups/ninja-dps-sounds.html): the Kunai's whoosh (named Shot so it uses the Weapons; volume), its blink, Shadow Step's smoke and its strike, Vanish, Blade Fan opening and flying out, and Death Lotus darkening the arena. Sent, so quieter for allies.
        ShotNova,
        ShotPistol,
        ShotRepulse,  // The Air Cannon's blast (SoundBank.cs; named Shot so it uses the Weapons volume).
        ShotRifle,
        ShotSeed,
        ShotSeedHit,
        ShotShotgun,
        ShotSmg,
        ShotSniper,
        ShotTurret,
        ShurikenCatch,
        ShurikenGrind,  // the ridden Great Star's edge on the floor, again and again while it goes (every game plays its own: GreatStar.cs)
        ShurikenSkip,
        ShurikenStance,
        ShurikenThrow,
        SiegeBat,  // the Siege Cannon's barrel batting someone away as its kick swings it round (SiegeCannon.cs)
        SiegeBell,  // Siege Bell (SiegeBellSoundBank.cs): the three tolls and the shockwave's thump in one take. Sent with the cast.
        SiegeShot,
        SigilOfRuinBurst,
        SigilOfRuinMark,
        SkeletonSlash,
        SlugBat,  // the stock batting the slug back out (the Slug Breacher; GunWeaponSoundBank.cs)
        SlugPing,  // its slug bouncing off somebody
        SlugShot,
        SmgBoot,  // the Burst SMG (SmgSoundBank.cs): Mag Dump's boot.
        SmgGrab,  // ... its grab.
        SmgPop,  // ... Stitch's last round popping an enemy.
        SmokeBombPop,
        SoulLanternLight,
        SoulLanternWisp,
        SpellArcane,
        SpellChainArc,
        SpellFire,
        SpellFrost,
        SpellHoly,
        SpellPullHum,
        SpellPullStart,  // The Air Cannon's Undertow (SoundBank.cs; AirCannon.cs): the inhale as the pull starts, a swirling hum repeated while it holds, and the; soft pop as it lets go. Sent by the host; named Spell so they use the Weapons volume.
        SpellPullStop,
        SpellZap,
        SpikeFan,  // ... and go out again
        SpikeRip,  // ... its Magnet: they all tear out
        SpikeStick,  // a Railspike's spike goes in (Railspike.cs; GunWeaponSoundBank.cs)
        SpiritAvatarCleave,
        SpiritAvatarRelease,
        SpiritAvatarRise,
        SpiritWardBreak,
        SpiritWardSeal,
        SpriteRise,
        SpriteShot,
        StampedeCharge,
        StampedeGate,
        StandardFold,  // Knight ability (KnightAbilitySoundBank.cs)
        StasisShot,
        StaticBuzz,
        StaticCrackle,
        StatueSet,  // the Nano Sprayer's swarm sets into crystal (NanoSprayer.cs; GunWeaponSoundBank.cs)
        StatueSnap,  // ... and shatters
        StepThump,
        StepTick,
        StoneHit,
        StoneSlam,
        StoneStick,
        StoneThrow,
        StoneWind,
        StunGunBolt,
        StunGunDraw,  // Stun Gun card (ArcanistAbilitySoundBank.cs): the gun drawn and charged, and each bolt.
        SubstitutionLog,
        Summon,
        Supernova,  // Supernova.cs: gathering, and going off
        SupernovaBlast,
        SupplyFlare,
        SupplyLand,
        SupplyPack,
        SwallowGulp,  // Swallow Whole: the lumps going down its throat; the leech winding up and lunging, from the press; them spat out.
        SwallowLunge,
        SwallowSpit,
        SwarmCut,
        SwarmerChomp,  // The melee rushers (MeleeSounds.cs, from Docs/Mockups/melee-enemy-sounds.html): made on every machine from the enemies' replicated state, never sent.
        SwarmerDie,
        SwarmerPatter,
        SwarmFly,
        SwingBramble,  // The Treant Rod's sweep, and the rod driven in for its fist (TreantSoundBank.cs)
        SwingHeavy,
        SwingLight,
        SwingRoot,  // The Treant Rod (TreantSoundBank.cs, from Docs/Mockups/treant-rod-sounds-seeds.html): the root lash's leaf rustle, the Treant's seed shot (Pod Pop) and a seed landing (Tick). Sent, so quieter for allies.
        TailFling,  // ... and flings them off
        TailRise,  // the Scorpion's arm goes up (ShoulderMinigun.cs; GunWeaponSoundBank.cs)
        TailStab,  // ... in, and drilling
        TankDouble,  // The Tank Soldier's Alt fires (TankAltSoundBank.cs): Double Barrel and a shell loading, the Proximity Shell fired, armed and going off, a gas canister fired and hissing. Sent; the three launches use the Weapons volume.
        TankGasHiss,
        TankGasLaunch,
        TankMineArm,
        TankMineBurst,
        TankMineLaunch,
        TankShellLoad,
        TelekineticCrushBlade,
        TelekineticCrushFling,
        TelekineticCrushGrip,  // Telekinetic Crush (ArcanistAbilitySoundBank.cs): the grip opening, the slam, the fling, its spectral blades.
        TelekineticCrushSlam,
        TessenCranes,
        TessenDash,
        TessenGreatCrane,
        TessenLotus,
        TessenShut,
        TessenUnfurl,
        TessenWhirl,
        ThornBloomBurst,
        ThornBloomPierce,
        ThornBloomTendril,
        ThousandClonesCast,
        Throw,
        TitanCrumble,
        TitanRise,
        TitanStand,
        TitanStomp,
        TitleEnter,
        TitleKey,  // The menu title typing out (MenuIntro.cs, look B of Docs/Mockups/menu-typing-sounds.html): a key per letter, the space bar, and Enter on the last. Never sent.
        TitleSpace,
        ToriiBurn,
        ToriiDrop,
        ToriiPass,
        TreantPunch,  // a walking Treant's fist landing; the ground breaking under its fist or its roots; it tearing itself loose (TreantSoundBank.cs)
        TreantRise,
        TreantSmash,
        TreantTear,
        TrojanHorseArrow,  // Knight ability (KnightAbilitySoundBank.cs)
        TrojanHorseBoard,  // Knight ability (KnightAbilitySoundBank.cs)
        TrojanHorseBreak,  // Knight ability (KnightAbilitySoundBank.cs)
        TrojanHorseHalt,  // Knight ability (KnightAbilitySoundBank.cs)
        TrojanHorseRoll,  // Knight ability (KnightAbilitySoundBank.cs)
        TrojanHorseSally,  // Knight ability (KnightAbilitySoundBank.cs)
        TsunamiCast,
        TsunamiReturn,
        TurretDeploy,
        TurretFold,
        TuskerStomp,
        TuskerTrumpet,
        TwinBlast,
        TwinBlastLoad,  // the Twin Rifle's Blowback (TwinRifleSoundBank.cs): the tubes going off into the floor, a charge loaded.
        TwinCatch,
        TwinCross,
        TwinCut1,  // The Twin Blades (TwinSoundBank.cs, the Crescent Waltz): Rise and Fall's two cuts, the Cross Draw, the two turns, the Moonfall, a cut landing (and a heavy one),; Twin Fang thrown, its burst where the sabres cross, and the catch. Sent by the host; all but the catch use the Weapons volume.
        TwinCut2,
        TwinDraw,
        TwinHit,
        TwinHitHeavy,
        TwinMoonfall,
        TwinPistolsShot,
        TwinSpin,
        TwinThrow,
        UiClick,
        UiHover,
        VectorBladeSlash,
        VectorWallRaise,  // Vector Wall (ArcanistAbilitySoundBank.cs): the force tiles snapping up in a row.
        VeinRushBurst,
        VeinRushCut,
        VeinRushPour,
        VeinRushSink,
        VeinTetherDrain,
        VeinTetherHum,
        VeinTitheBurst,
        VeinTitheCrush,
        VeinTitheSnap,
        VeinTitheSpread,
        VeinTitheThrob,
        VestExpire,
        VestStrip,
        Victory,
        VolleyBounce,
        VolleyBurst,
        VolleyReturn,
        VolleyServe,  // The Sanguine Orb (SanguineOrb.cs, SanguineSoundBank.cs): the throw; the smack back; the Spike's smack; off an enemy; it landing.
        VolleySmack,
        VortexCast,
        VortexHum,
        VortexRelease,
        VowBash,
        VowCharge,
        VowCleave,
        VowCut,
        VowDome,
        VowGuard,
        VowSlam,
        VowSpin,
        VowStep,
        VowThrust,
        WallHum,  // A player touching a wall (WallHumSoundBank.cs): a looping hum, played locally, never sent.
        Warhorn,  // Warhorn Volley (WarhornSoundBank.cs): the war horn and the whole volley after it (hiss, whistles, thuds, crackle) in one take. Sent.
        WarStandardPlant,  // Knight ability (KnightAbilitySoundBank.cs)
        WaterballBurst,
        WaterballLob,
        WaveClear,
        WaveStart,
        WebCast,
        WebPulse,
        WhaleDown,  // Whale Breach (SpiritChalk.cs, ChalkSoundBank.cs): the whale back down on them, and out of the water.
        WhaleUp,
        WindClap,
        WindCrescent,
        WindLance,
        WindPalm,
        WindPull,
        WindRing,
        WindTempest,
        WinterfallBack,
        WinterfallBurst,
        WinterfallLand,
        WinterfallThrow,  // The Frost Lance hurled, landing, bursting, on its way home (FrostSoundBank.cs). Sent.
        WireShock,  // the Live Wire's jolt (LifelineTether.cs; GunWeaponSoundBank.cs)
        WispDraw,  // The Wisp Lantern (WispLantern.cs, WispSoundBank.cs): the line drawing them out; one going into an enemy; one striking; a wisp sent; torn out.
        WispEnter,
        WispHit,
        WispRise,
        WispSend,
        WispTear,
        WolfBark,
        WolfMark,
        WolfNip,
        WolfPounce,
        WolfWhistleShot,
        WorldTreeButterfly,
        WorldTreeGrow,
        WwBurst,
        WwCast,
        WwSplash,  // Water Ward (WaterWardSoundBank.cs): a drop splashing on an enemy, a drop eating a shot and bursting into mist, the cast. Sent.
        WyvernBreath,
        WyvernRise,
        WyvernRoar,
        ZombieBurst,
        ZombieGrab,
        ZombieGroan,  // Zombie Infection (Zombies.cs; SoundBank.cs recipes): a groan now and then, getting back up, spit, a grab, a scream, a burst, a mend.
        ZombieMend,
        ZombieRise,
        ZombieShriek,
        ZombieSpit,
    }
}
