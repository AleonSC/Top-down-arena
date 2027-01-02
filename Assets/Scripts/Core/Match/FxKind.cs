namespace Arena
{
    // Every effect the match raises, by id.
    public enum FxKind : ushort  // (2 bytes on the wire since protocol 590: past 256 kinds)
    {
        // In name order, one per line: Tools/Ids/ids.py (CI checks it; --fix sorts). Numbers follow from the order.
        AdrenalineDart,
        AeroaegisCast,  // Aeroaegis goes up (Pos who it's round, Pos2.X their id, half more if it's mastered, Pos2.Y how long it stands, Radius today's ring; Game/AeroaegisFxLook.cs)
        AeroaegisTurn,  // it sends a shot back (Pos where, Pos2.X the id of who it's round, Pos2.Y the way it goes, Radius how hard: 1 as ever)
        Airstrike,
        AmmoHit,
        AmmoSwat,
        AmmoWave,
        ArcBall,  // ArcBall: the Arc Cannon's ball rolling from Pos to Pos2 (Radius = the owner's id, Dur = its flight); ArcBurst: its burst (Radius = the burst's size); Overcharge: a teammate charged up (Pos2 = (their id, the giver's id), Radius = their size; Core/StaticShock.cs, Game/StaticShockLook.cs)
        ArcBurst,
        ArcFork,
        ArcLink,
        ArcTag,
        BallBurst,  // a Fireball, Waterball or Earthball ending (Pos = where, Pos2 = (its shot kind, its charge), Radius = the burst's reach, or the ball's size when it only burns out; Core/BallCharge.cs, Game/BallChargeLook.cs)
        BallLobBurst,  // a lobbed Fireball, Waterball or Earthball landing (Pos2.X = its shot kind, Radius = its reach; Core/BallLob.cs, Game/BallLobLook.cs)
        BambooGrove,  // BambooGrove: the Tank Ninja's Bamboo Grove for its life (Pos = the middle, Pos2 = (the caster's id, the fence's life), Radius = its radius; Core/BambooGrove.cs, Game/BambooGroveLook.cs)
        BarrierBlast,  // a Tank Soldier's Barrier going off (Pos = its middle, Pos2 = (the owner's id, its heat 0-1), Radius = the blast's reach; Core/Barrier.cs, Game/BarrierLook.cs)
        BarrierPush,  // an enemy bounced off a Tank Soldier's Barrier (Pos = where it touched, Pos2 = the bubble's centre, Radius = its radius; Core/Barrier.cs, Game/BarrierLook.cs)
        BathHeal,
        BeeBounce,  // a bee of the Honeybee Staff's touching your honey: golden from here (Pos = where, Pos2 = (the bee, its owner), Radius = the way it goes; HoneybeeStaff.cs)
        BeeSting,  // a bee stings (Pos = where it died, or the middle of who a golden one stung, Pos2 = (the enemy, a golden bee's owner or 0), Radius = the way it flew; HoneybeeStaff.cs)
        BlastCut,
        BlastDrink,
        BlastHit,
        BlastReturn,
        BlastTide,
        Bleed,
        BloodFreeze,
        BloodMoons,  // the Implosion's fourth press (Pos = the enemy, Pos2 = (whose, its id), Radius = the blast's reach): its moons fall into it, and at Game.ImplodeFall it goes off (Core/Implosion.cs, Game/ImplosionLook.cs)
        BloodSeed,  // a Blood Garden seed flying from Pos to Pos2 over Dur (BloodGarden.cs, Game/BloodGardenLook.cs)
        BloodShell,
        BoilEnd,  // BoilEnd: Blood Boil ending, a burst of steam off the Hemomancer (Pos = where, Pos2.X = their id; Core/BloodBoil.cs, Game/BloodBoilLook.cs)
        Bolt,
        BoneCrumble,  // a Skeleton Guard or the Bone Colossus falling apart (Pos = it, Pos2 = Pos + its facing, Radius = its Scale; Core/BoneGuard.cs, Game/BoneGuardLook.cs)
        BoneFuse,  // Ossuary Fusion: Radius 0 a skeleton's bones flying from Pos to Pos2; 1 the Colossus fed at Pos, 2 it forms there (Core/BoneGuard.cs)
        BoneRise,  // a Skeleton Guard clawing up out of the floor at Pos (Core/BoneGuard.cs)
        BoneSlam,  // the Bone Colossus's fist landing at Pos (Pos2 - Pos its facing, Radius the slam's; Core/BoneGuard.cs)
        BoneSwing,  // one Bone Guard combo step (Pos = the swinger, Pos2 = Pos + aim * reach, Radius = id * 10 + step; Core/BoneGuard.cs)
        Boom,
        BossBeam,
        BoStep,  // BoStep: one Bo Staff step, drawn from its age (Pos = the Ninja, Pos2 = along the aim as far as it strikes, Radius = their id * 100 + the code: stance * 8 + step; Core/BoStaff.cs, Game/BoStaffPose.cs)
        BothBarrels,  // the Double Barrel's Both Barrels going off (Pos = the muzzles, Pos2 = the end of its cone, Radius = their id; BothBarrels.cs)
        BotOverdrive,  // the Assault Bot's Overdrive started (Pos = the robot, Radius = its body)
        BotRam,  // the Tank Bot's Ram ended (Pos = where it set off, Pos2 = where it stopped, Radius = the taunt's reach)
        BotTriage,  // the Medic Bot's Triage landed (Pos = where it set off, Pos2 = where it healed, Radius = the healed player's id)
        BreachSmash,
        BridgeSpark,
        BsBlow,  // BsBlow: a Blood Brawler move on an enemy, sent at the press and drawn from its age (Pos = the enemy, Pos2 = (its id, the Hemomancer's id), Radius = the step 1-7 (+10 an echo), the Puppet Flail's grab 30, bash 21, hammer 32 or crater 31, Dur = Game.BsFxDur over Fire Rate; the hits land at Game.BfMoves' HitAt; Core/BloodBrawler.cs, Game/BloodBrawlerLook.cs);
        BullCharge,  // one of Bulldoze's three charges setting off, drawn from its age (Pos = where from, Pos2 = where to, Radius = the owner's id * 10 + which, 1-3; Core/Bulldoze.cs, Game/Views/Models/BulldozeMoves.cs)
        BullHit,  // ...somebody hit by one (Pos = where, Pos2 = (the owner's id, which), Radius = the way they're thrown)
        BulwarkBlock,
        BulwarkRepulse,
        BulwarkStep,
        BulwarkThrow,  // BulwarkThrow: a thrown Bulwark Barrier in flight, one leg of it, drawn from its age (Pos = where it sets off, Pos2 = where to, Radius = the thrower's id * 10, + 1 on the way home, Dur = the flight + Game.BbThrowCatchFx; Core/BulwarkBarrier.cs, Game/BulwarkBarrierLook.cs);
        BumbleBurst,
        BurrowSnap,
        Calling,  // a Calling weapon's rework: a moment of it (CallingAlts.cs, Call* codes)
        Callout,
        CaltropBreak,
        CaltropHit,
        CaltropRun,
        CameraWreck,  // a shot-down Security Camera's smoking wreck (SecurityCamera.cs, Game/SecurityCameraLook.cs)
        CannonCall,  // CannonCall: one ball of the DPS Knight's Cannon Call, sent at the cast (Pos = where the knight stood, Pos2 = where it lands, Radius = their id * 1000 + the blast radius, Color.A = the landing time / 4 s, Dur = the landing + Game.CcCraterT; Core/CannonCall.cs, Game/CannonCallLook.cs)
        CardMove,  // a card ability's own look (CardMoves.cs): Pos, Pos2 = its ends, Radius = whose * 16 + the CardPart
        Cauterize,
        CavalryCall,
        CenserHit,
        CenserLifeline,
        CenserStep,
        CereBlock,
        CereBreak,
        ChainCrack,  // Chain Light (ChainLight.cs, ChainWheel.cs; Game/Views/Models/ChainMoves.cs): the Chain Wheel cracked down, the wheel (Pos2 = whose, and 1 when broken off), and below a link going off, one joining, the light on its way down (Radius: LiveUnpack).
        ChainWheel,
        ChakraThread,  // ChakraThread: Chakra Reserves' thread and lotus (Pos = the caster, Pos2 = the teammate, Radius = their id + 0.5 when it refreshed their cooldowns, Dur = Game.CrFxDur; Core/ChakraReserves.cs, Game/ChakraReservesLook.cs)
        ChaliceOfLife,  // Chalice of Life standing where it dropped (ChaliceOfLife.cs, ChaliceOfLifeLook.cs)
        ChaliceSip,  // a player drinking from a Chalice of Life (it also counts the sips for the liquid level)
        ChalkLeg,  // the Spirit Chalk: a length of a crane's or a fox's way (Pos to Pos2, Radius = Game.ChalkLegOf, Dur = how long it takes; Core/SpiritChalk.cs, Game/Views/Models/ChalkMoves.cs)
        ChalkStep,  // ...a press: what's drawn (Pos = where, Pos2 = where it's meant to go, Radius = Game.ChalkStepId, the colour's alpha its size / 400)
        Claw,
        ClaymoreBlast,  // ClaymoreBlast: a Claymore going off (Pos = the mine, Pos2 = one px along its facing, Radius = the blast's reach; Core/Claymore.cs, Game/ClaymoreLook.cs)
        CloneMedicPuff,  // Shadow Clone Medics' smoke (ShadowCloneMedics.cs): Radius 0 a clone steps out, 1 it goes, 2 a shot it stopped
        ClotShatter,  // a Clot Crystal breaking (Pos its spot, Pos2 (its owner's id, 0), Radius its size; Core/ClotCrystals.cs, Game/ClotCrystalsLook.cs)
        CounterHit,  // CounterHit: a hit on an enemy winding up, its attack cancelled (Pos = the enemy, Pos2 = the player, Radius = its size; Core/CounterHits.cs, Game/SkillLook.cs)
        CoverBreak,
        CoverFold,
        CoverHit,
        CoverRise,  // a row of Deployable Cover setting off, drawn from its age (Pos = its middle, Pos2 = a px on the way it faces, Radius = whose, its marches so far and its plates: Game.CoverRiseOwner; Core/DeployableCover.cs, Game/Views/Models/RampartMoves.cs)
        CoverToss,  // ...somebody hit by a plate coming up (Pos = where, Pos2.X = the owner's id, Radius = the way they're thrown)
        CrimsonMaw,  // the Sanguine Orb's Alt from its press (Pos = the Hemomancer, Pos2 = where the jaws rise, Radius = whose; Core/CrimsonMaw.cs, Game/Views/Models/SanguineMoves.cs)
        DartDive,  // Thirsty Darts: one torn out, up in the ring and down on somebody (Pos = where it was, Pos2 = (the thrower's id * 100 + which, whom: an enemy's id, Game.StandBase - a player's, 0 nobody), Radius = its body's size)
        DartGive,  // ...Full Draw's blood running through the air to who it heals (Pos = from, Pos2.X = their id)
        DartHeal,  // ...a player healed by them or by Full Draw (Pos2.X = their id)
        DartIn,  // ...one sticks in somebody and fills (Pos = them, Pos2 = (whom, the way it came from), Radius = the thrower's id * 100 + which; Core/TransfusionDarts.cs, Game/Views/Models/DartMoves.cs)
        DartLand,  // ...they come down on an enemy (Pos = it, Pos2 = (the thrower's id, its id), Radius = its size)
        DartSwing,  // ...a move of the chain begins (Pos2 = (id, Game.DartRight... or DartBroken: the last one's taken back), Radius = s until it lands)
        DartTear,  // ...all of them torn out into the ring (Pos = its middle, Pos2 = (id, how many; 0: they only fall out), Radius = the pace)
        DeadWeight,  // its Alt, from the press (Pos = where, Pos2.X = whose, Radius = its size; Core/DeadWeight.cs, Game/DeadWeightLook.cs)
        DeathLotus,
        Debris,
        DebtCoin,
        DebtSettle,
        DecoyBonk,
        DecoyFold,
        DecoyHit,
        DecoyPop,
        DiveHit,
        DiveReset,
        DiveRush,
        DollBind,  // the Straw Doll: an enemy bound to it (Pos = it, Pos2 = (whose doll, its id), Radius = its size; Core/StrawDoll.cs, Game/Views/Models/NeedleMoves.cs)
        DollStab,  // ...a stab (Pos = the player, for the last one the doll on the floor; Pos2 = (their id, which), Radius = their aim)
        DollWisp,  // ...healing on its way (Pos = from, Pos2 = (to whose id, which wisp))
        DomainEnd,  // DomainEnd: My Domain ending, the clock snapping shut (Radius = its reach; Core/MyDomain.cs, Game/MyDomainLook.cs)
        DomainHit,  // DomainHit: an enemy's stored hits landing as My Domain ends (Radius = the damage, Pos = the enemy)
        DomainSand,  // DomainSand: a frozen enemy shot crumbling to sand as My Domain ends
        DragonBite,
        DragonBreath,  // a Double Barrel shell loaded on the snap going off (Pos = the muzzle, Pos2 = where its fire ends, Radius = their id; DoubleBarrel.cs)
        DragonFangBite,  // a Dragon Fang Kunai bite: Pos the enemy, Pos2 (bullet id, bites so far; 0: it fades), Radius the flash (DragonFangKunai.cs, Game/DragonFangLook.cs)
        Drain,
        DrawDrink,  // Full Draw: an enemy it drinks from (Pos = it, Pos2 = (whose, its id), Radius = its size)
        DrawRam,  // ...the barrel rammed out (Pos = the player, Pos2 = (their id, the way), Radius = how far)
        EmbolusBlast,  // the Embolus Spears' Clot Rain or Great Embolus going off (Pos2 = (whose, the EsPart), Radius = its reach; EmbolusSpears.cs)
        EmbolusCast,  // something leaves their hands: a Crosscast spear, the rain, the wheel, the Great one (Pos = the player, Radius, alpha and Pos2: Game.EsCastOf, EsCastCode)
        EmbolusHit,  // an enemy struck by one (Pos = where, Pos2 = (the enemy, id * 100 + the EsPart or Game.EsBurstHit, + Game.EsMore past the first), Radius = the way it went)
        EmbolusMove,  // a move begins (Pos = the player, Pos2 = along the aim, Radius = id * 10 + its EsMove, or Game.EsDropped, EsCrumbled)
        Excalibur,  // Excalibur: the DPS Knight's giant sword (Radius = Game.ExcFxWave/ExcFxJudge: a shockwave from Pos to Pos2 at its full reach; ExcFxBurst: the sword bursting at Pos; ExcFxDraw: the shaft of light, Pos2.X = the caster's id; Core/Excalibur.cs, Game/ExcaliburLook.cs)
        Exsanguinate,
        EyeGust,  // EyeGust: an Eye of Calm's final gust (Pos = the caster, Pos2 = (their id, 1 mastered / 0), Radius = the wall's reach; Core/EyeOfCalm.cs, Game/EyeOfCalmLook.cs)
        FanDownburst,  // the Spirit Fan's Downburst landing (Pos = where, Pos2.X = whose, Radius = its reach; Core/SpiritFan.cs, Game/Views/Models/FanMoves.cs)
        FanHit,  // an enemy the Spirit Fan hit (Pos = where, Pos2 = (whose, the step: Game.FanDraw.. or FanSteps for the Great Fan), Radius = its size)
        FanStep,  // a swing of its chain (Pos = the Ninja, Pos2 = where it goes, Radius = id * 10 + the step: Game.FanDraw.., FanBroken takes the last one back)
        FanWhirl,  // the whirlwind its Lift throws them up in (Pos = where, Pos2.X = whose, Radius = its reach)
        FistShove,
        FlakBurst,  // a Flak Cannon shell going off (Pos where, Pos2 (whose, Game.FlakSkip.. which kind), Radius its reach; Core/FlakCannon.cs, Game/Views/Models/FlakMoves.cs)
        FlameWallHit,  // a shot burnt up in a Flame Wall, or an enemy come through it (FlameWall.cs)
        FlashFire,  // FlashFire: the DPS Elementalist's Flash Fire for its life (Pos = the middle, Pos2 = (the caster's id, the fire's life), Radius = its radius; Core/FlashFire.cs, Game/FlashFireLook.cs)
        ForbiddenPath,
        FrostBreak,
        FrostBurst,
        FrostStep,
        FtBurst,  // a stream weapon's ball bursting (Pos = where, Pos2 = (its WeaponId, the owner's id), Radius = the burst's reach; Core/FlameStream.cs, Game/FlameStreamLook.cs)
        FullDraw,  // the Transfusion Darts' Alt (Pos = the player, Pos2 = (their id, whom it stabs; 0: dropped), Radius = that one's size; Core/FullDraw.cs, Game/Views/Models/DartMoves.cs)
        FumaBlow,  // the Fuma Shuriken strikes the ground, or bursts (Pos = where, Pos2 = (id, Game.FumaSlam...), Radius = its reach; Core/FumaShuriken.cs)
        FumaHaul,  // one Reel In is hauling in: from Pos to Pos2 (Radius = the owner's id)
        FumaHit,  // an enemy a Fuma Shuriken move struck (Pos2 = (id, the move, + 20 past the first), Radius = the way it went)
        GaleBlast,
        GaleCatch,
        GasLob,
        GauntletBack,
        GauntletBowl,
        GauntletCharge,
        GauntletImpact,
        GauntletThrow,
        GlassMote,
        GlassShatter,
        GolemFx,  // Blood Golem (Radius = the kind, Game.GolFxShed to GolFxRip, and whose: Game.GolFxKind, GolFxIs): shed, hook, backhand, Slam, form (Pos = the golem, Pos2 = Pos + the way), the gather's start, the collapse (Pos2 = (coats left, the Hemomancer's id)), Hurl Clot in flight (Pos = from, Pos2 = where it lands) and landing (Pos), a stack torn off (Pos = the enemy, Pos2 = the golem); Core/BloodGolem.cs, Game/Views/Models/BloodGolemMoves.cs, Game/BloodGolemLook.cs
        GolemRally,
        GongCut,
        GongShow,  // GongShow: Five Shadow Gong's gong for the whole cast (Pos = the gong, Pos2 = where the Ninja stood, Radius = their id, Dur = the cast + the gong's fade); GongCut: a shadow appearing (Pos = Pos2) or cutting from Pos to Pos2, lasting until the shadows vanish (Radius = the Ninja's id * 10 + the shadow); GongSplit: an enemy cut at the sheathe (Pos = it, Pos2 = Pos + the cut's way, Radius = its size, Color = its colour; Core/FiveShadowGong.cs, Game/FiveShadowGongLook.cs)
        GongSplit,
        GrappleHook,  // the Grapple card's rope and hook (Grapple.cs; GrappleLook.cs): Pos where it left, Pos2 where it catches, Radius owner id x 10 + what it caught
        GraspBurst,  // Kinetic Grasp's thrown knot landing (Radius = the burst's reach; Core/KineticGrasp.cs, Game/ArcanistLook.cs)
        Graze,
        GreatFan,  // the Spirit Fan's Alt from its press (Pos = the Ninja, Pos2.X = whose, Radius = its reach; Core/GreatFan.cs, Game/Views/Models/FanMoves.cs)
        GreatFanSweep,  // ...and swept (Pos2 = (whose, the aim))
        GreatHit,
        GrimoireArc,  // the Grimoire's Chain arc jumping from Pos to Pos2 (Radius = which jump, 0 first; Core/Grimoire.cs, Game/RiftGrimoireLook.cs)
        GrimoireNova,  // the Grimoire's Nova ring round Pos (Radius = its reach; Core/Grimoire.cs, Game/RiftGrimoireLook.cs)
        HalberdHaul,  // one Hook is hauling in: from Pos to Pos2 (Radius = the owner's id; Core/Halberd.cs)
        HalberdHit,  // an enemy the Halberd struck (Pos = where, Pos2 = (id, the move or Game.HbHit...), Radius = the way it went)
        HalberdRend,  // a segment of Ground Rend's crack, Pos to Pos2 (Radius = the owner's id + its delay)
        HalberdStep,  // a Halberd move, drawn from its age (Pos = the player, Pos2 = along the aim at the reach, Radius = id * 100 + its HbMove)
        HammerFly,  // the Storm Hammer in the air, from Pos to Pos2 (Radius = id * 10 + its HammerLeg, Dur = its time + Game.HammerFlyTail; Core/StormHammer.cs, Game/StormFxLook.cs)
        HammerHit,  // an enemy it struck (Pos = where, Pos2 = (the enemy, id * 100 + the HammerMove or Game.HammerHit...), Radius = the way it went)
        HammerSlam,  // its Charged Slam or Skyfall landing (Pos = where, Pos2 = the player, Radius = the reach; Game.HammerFell: which)
        HammerSwing,  // a Warhammer step, drawn from its age (Pos = the player, Pos2 = along the aim at the reach, Radius = id * 10 + step: 1 Sweep, 2 Upswing, 3 Slam, 4 Batter Up; Core/Warhammer.cs, Game/Views/Models/HammerMoves.cs)
        HammerSwingHit,  // an enemy it struck (Pos = where, Pos2 = (id, step; 5 one the ball ran into), Radius = the way it went)
        HammerThrow,  // a Storm Hammer move, drawn from its age (Pos = the player, Pos2 = along the aim, Radius = id * 10 + its HammerMove)
        HarvestThrow,
        HeartBurst,
        HeartDrops,
        Heartline,  // Vein Tether's Fire (Core/VeinTether.cs, Game/Views/Models/VeinMoves.cs): Pos2 = (whose, a beat to this many steps or Game.HlFxBurst + a burst of this many), Pos = the enemy, Radius = its id (a beat) or how far (a burst)
        HeartPulse,
        HeatDump,
        HiveCall,  // HiveCall: the Hive Censer's Alt calling every swarm of a player to a spot (Pos = the spot, Pos2.X = their id, Radius = the ring's size, Dur = Game.HiveCallTime; Core/HiveCenser.cs, Game/HiveCenserLook.cs)
        HolyCross,
        HolyLanceRain,  // Holy Lance Rain's circle round the caster (HolyLanceRain.cs, HolyLanceRainLook.cs)
        HolyLanceSpear,  // one spear of Holy Lance Rain: its warning, fall, impact and healing glow
        HoneyHarvest,
        IceArmorBurst,  // Ice Armor ending (Pos = where, Pos2.X = the player's id, Radius = how far the mastered burst reaches, else 0; Core/IceArmor.cs, Game/Views/Models/IceArmorLook.cs)
        IceArmorHit,  // a hit it took (Pos2 = (the player's id, 1: up close, so icicles shoot back), Radius = the way it came from)
        IceArmorOn,  // ...cast (Pos2.X = the player's id)
        ImpBurst,  // an imp, or a few on one enemy, going off (Pos2 = (how many, whose back), Radius = its reach; Core/ImpCaller.cs, Game/ImpCallerLook.cs); ImpSnap: the finger snap that lights them (Pos2.X = the player's id)
        Implode,
        ImpSnap,
        IronLion,  // the Tank Soldier's Roar (Pos = where it stood, Pos2 = (the player's id, its way), Radius = 0: the breath drawn in; else the roar, and its reach; Core/Roar.cs, Game/Views/Models/IronLion.cs)
        Jab,
        JuggShard,
        KatanaBurst,
        KatanaCut,
        KatanaDash,
        KatanaHitCue,
        KatanaSweep,
        Knock,
        KnuckleArc,
        KnuckleHit,
        KnuckleSlam,
        KusariHit,
        Lamprey,  // Vein Tether's Alt (Core/Lamprey.cs, Game/Views/Models/VeinMoves.cs): Pos2 = (whose, what: Game.LampreyFxStart...), Pos = the Hemomancer, the end of the line, the one swallowed or where it pours, Radius = the line's half width, the one's id or the pour's reach
        LanceHit,
        LanceHoist,  // one on the Hoist's point (Lance.cs): Pos where it was caught, Pos2 its id and its knight's; its height is LanceMotion.HoistAt
        LanceHook,
        LanceImpact,
        LanceSpark,
        LanceStep,
        LashHit,
        LashMark,
        LashRip,
        LashStep,
        LeapSlam,
        Lifeline,
        LightMark,
        LightShaft,
        LightStep,
        Link,
        LiveBlast,
        LiveLink,
        LiveRun,
        LivingBolt,  // one Living Bolt hop (Pos = from, Pos2 = to, Radius = the player's id, Dur = Game.BoltDashFx; Core/LivingBolt.cs, Game/LivingBoltLook.cs)
        LivingBoltSlam,  // its end (Pos = where, Pos2 = the player's id and how many small balls, Radius = the slam's reach, Dur = Game.BoltSlamFx)
        LockUp,  // the Wisp Lantern's Alt thrown (Pos = where it lands, Pos2 = the thrower, Radius = owner * 1000 + its reach; Core/LockUp.cs)
        LockUpBlast,  // ...blowing open (Pos2.X = whose, Radius = its reach)
        LockUpShut,  // ...landing (Pos2.X = whose)
        LootStreak,  // the last six bosses' legendaries (LateLoot.cs): a bright cut from Pos to Pos2, Radius its width, in Color (LateLootLook.cs)
        LowWallSmash,  // LowWallSmash: a Heavy or a boss going through a low wall (Pos = its middle, Pos2 = half its width and height; Core/LowWalls.cs, Game/LowWallLook.cs)
        MartyrCast,
        MedPill,
        MedPillLand,
        MeleeHit,  // MeleeHit: a swing of a melee weapon with no hit cue of its own hit something; draws nothing (Pos = the attacker, Pos2 = (their id, its weight 0-100 or -1 a whirl's), Radius = enemies hit; Core/MeleeHit.cs, Game/Juice.cs)
        Meteor,
        MoonHowl,  // ...its Alt (Pos2.X = whose, Radius = how far it stuns, Dur: until the moon has gone)
        MortarShell,  // ...a shell leaving (Pos to Pos2, Radius = Game.GoreUnpack's, the colour's alpha its size / 400; lands GoreMotion.Flight later)
        MortarWind,  // the Gore Mortar (Core/GoreMortar.cs, Game/Views/Models/GoreMoves.cs): a press (Pos = the player, Pos2 = (their id, GoreMotion's step), Radius = s until it goes off)
        MountTracer,  // a Soldier Calling's shoulder mount firing (Pos = the mount, Pos2 = where; SoldierCallings.cs, Game/SoldierCallingsLook.cs)
        NadeBlast,  // a Grenade Launcher's blast (Pos2.X its owner, Pos2.Y which: Game.NadeSkip, NadeLast, NadeRain, NadeRainLast; Radius its reach; Game/Views/Models/NadeMoves.cs)
        NeedleBurst,  // the Acupuncture Needles' palm thrust driving them out of an enemy (Pos = it, Pos2 = the thrust, Radius = how many * 1000 + its size; Core/AcupunctureNeedles.cs, Game/Views/Models/NeedleMoves.cs)
        NeedleHeal,  // someone healed by that palm thrust, or by the Straw Doll (Pos = them, Pos2.X = their id)
        NeedlePalm,  // the palm thrust itself (Pos = the player, Pos2 = (their id, its aim), Radius = its reach)
        NeedleSwarm,  // the DPS Hemomancer's Needle Swarm (Pos2 = (the owner's id, what: Game.NsFxBreak ... NsFxBack)): a shot broke a needle (Pos = where, Radius = the shot's size, Color = its colour), the Iron Maiden's cage and its two blows (Pos = its middle, Radius = its size), an enemy cut (Pos = it, Radius = the way the needles went); Core/NeedleSwarm.cs, Game/Views/Models/SwarmMoves.cs
        NimbusStorm,
        NimbusStrike,
        NodStep,  // NodStep: one Nodachi step, drawn from its age (Pos = the Ninja, Pos2 = along the aim, Radius = their id * 100 + the code: stance * 8 + step; Core/Nodachi.cs, Game/NodachiLook.cs);
        Nova,
        NunStep,
        NunSwat,  // NunStep: one Nunchaku step, drawn from its age (Pos = the Ninja, Pos2 = along the aim, Radius = their id * 100 + the code: stance * 8 + step; Core/Nunchaku.cs, Game/NunchakuFxLook.cs); NunSwat: a wheel turning a shot round (Radius = whose)
        OctoInk,
        OctoSlap,  // OctoSlap: an Octopus Familiar arm reaching out (Pos = the octopus, Pos2 = the enemy, Radius = the arm, Dur = Game.OctoStrike); OctoInk: its ink (Radius 0 the splash it pops out of, 1 the burst as it goes; Core/OctopusFamiliar.cs, Game/OctopusFamiliarLook.cs)
        OniMask,  // OniMask: an Oni Mask moment (Radius = Game.OmFx*; Core/OniMask.cs, Game/OniMaskLook.cs)
        OrbFlight,  // the Radiant Orb: one leg of the ball's way (Pos, Pos2 = from and to, Radius = Game.OrbPack, Dur = its flight + Game.OrbTail; Core/RadiantOrb.cs, Game/Views/Models/OrbMoves.cs)
        OrbHeal,  // ...someone it healed (Pos = them, Pos2.X = their id)
        OrbitalLaser,  // OrbitalLaser: the DPS Soldier's Orbital Laser, sent once at the cast (Pos = the point, Pos2 = where the beam ends up, Radius = the caster's id, Color.A = the circle's radius / 1000, Dur = Game.OrbFxDur; Core/OrbitalLaser.cs, Game/OrbitalLaserLook.cs)
        OrbSpike,  // ...the Spike landing (Pos = where, Pos2.X = whose, Radius = its reach)
        OrbSwing,  // ...a swing starting (Pos = the player, Pos2 = (their id, the step, Game.OrbBroken = dropped), Radius = s until the hand meets the ball)
        Overcharge,
        PactBind,
        PactDissolve,
        PactRise,
        PactSnap,
        PaperCrane,  // PaperCrane: a Hundred Paper Cranes moment (Radius = Game.HpcFx*; Core/HundredPaperCranes.cs, Game/HundredPaperCranesLook.cs)
        PerfectDodge,  // PerfectDodge: a hit just missed a dodge (Pos = the spot they left, Pos2 = (player id, aim)); that player's own game takes its reward off it (Core/PerfectDodge.cs, Game/SkillLook.cs)
        PerfectParry,
        PhalanxBreak,
        PhalanxJab,
        PhalanxSpark,
        PhaseRune,
        PinSwing,  // the Acupuncture Needles: a move of the chain starting (Pos = the player, Pos2 = (their id, the step, Game.PinBroken = dropped), Radius = s until it lands; Core/AcupunctureNeedles.cs, Game/Views/Models/NeedleMoves.cs)
        PistolWhip,
        PitFall,  // PitFall: a body falling into a pit (Pos = where it fell, Pos2 = where it lands back, Radius = its size, Color = its colour with A 1 a player (drops back in from above), 0.9 a player through a trapdoor (rises where it lands), 0.5 an enemy (dies); Core/Pits.cs, Game/PitLook.cs)
        PortalSeal,
        PressurePoint,  // PressurePoint: a Pressure Point Press moment (Radius = Game.PppFx*; Core/PressurePointPress.cs, Game/PressurePointPressLook.cs)
        PulseBeat,
        PulseClose,
        PulseFist,
        RailBeam,  // RailBeam: one stretch of a Railgun beam (Pos = from, Pos2 = to, Radius = its width, Color = gold for a perfect shot, A = 0.5 + charge / 2, Dur = the flash or the charged path after it); HeatDump: the Railgun's Heat Dump (Pos = the shooter, Pos2 = the cone's far middle, Radius = the heat dumped; Core/Railgun.cs, Game/RailBeamLook.cs)
        RainRelease,
        RapierHit,  // an enemy the Rapier struck (Pos = where, Pos2 = (id, the RpMove * 10 + which of its hits, + Game.RapierHitMore past the first), Radius = the way it went; Core/Rapier.cs)
        RapierMark,  // one the Rapier's Passata went past (Pos = where, Pos2 = (the cut's way, s until it opens), Radius = the enemy's id)
        RapierStep,  // a Rapier move, drawn from its age (Pos = the player, Pos2 = along the aim at the reach, Radius = id * 100 + its RpMove)
        RapierWave,  // a crescent of its Flourish, flying from Pos to Pos2 (Radius = which of the move's hits it is)
        RavagerLash,
        RedLeap,  // ...its Alt (Core/RedLeap.cs): a part of it (Pos to Pos2, Radius = whose x 16 + Game.RedLeapOff.., the colour's alpha its size / 400)
        RedWarn,  // a boss's red volley lane before it fires (Pos = the boss then, Pos2 = the far end, Radius = the boss's id; Core/RedVolley.cs, Game/RedVolleyLook.cs)
        Repulse,
        RiftCollapse,  // a Rift Orb collapsing at Pos (Radius = the burst's reach, Pos2.X = how many it caught; Core/RiftOrb.cs, Game/RiftGrimoireLook.cs)
        Ring,
        RingDanceEnd,  // RingDanceEnd: the imps let go of each other's hands (Pos2 = (the player's id, how many))
        RiotBlock,
        RockBack,  // somebody too heavy to move pushed or pulled (RockBack.cs: Pos them, Pos2 (the way, their id), Radius how hard 0-1)
        RocketBlast,
        RodArc,
        RodBolt,
        RodGround,
        RootSnare,
        RuinBurst,
        SacScythe,
        ScatterSlam,  // Slamfire's sixth blast throwing an enemy (Pos where, Pos2.X the shooter, Radius the way it went)
        SearingDawn,
        SeedBloom,
        Sentry,
        ShadowStep,
        Shatter,
        ShellHit,
        ShellPop,
        Shockwave,
        SiegeBell,  // SiegeBell: the Tank Knight's Siege Bell for its life (Pos = the bell, Pos2 = (the caster's id, the stun), Radius = the shockwave's reach; Core/SiegeBell.cs, Game/SiegeBellLook.cs)
        Skeet,  // the Scattergun's Alt: the grenade shot out of the air (Pos the muzzle, Pos2 under the grenade, Radius the shooter * 10; Core/Scattergun.cs)
        Slash,
        SmgPop,  // the Burst SMG's: Stitch's last round, Mag Dump's grab and boot (Pos where, Pos2 the shooter and which: Game.SmgFxStitch..., Radius the way it went)
        Spark,
        SpawnGate,  // a single enemy's gate (Pos = where it opens, Pos2 = Pos + the way it faces x 100, Radius = its size, Color = the enemy's colour, Dur = SpawnGates.OpenTime + CloseTime; Core/SpawnGates.cs, Game/SpawnGateLook.cs)
        SpiderWeb,  // a Calling spider's bite webs an enemy (Callings.cs, Game/CallingsLook.cs)
        SpiritInk,  // SpiritInk: Spirit Avatar's ink (Pos2.X = Game.SpFxStroke the cleave's stroke (Pos = the Ninja, Pos2.Y = its heading, Radius = its reach), SpFxRise, SpFxRelease (Radius = the burst), SpFxSwallow a shot swallowed (Pos = where, Radius = its size); Pos2.Y = the Ninja's id except for the stroke; Core/SpiritAvatar.cs, Game/SpiritAvatarLook.cs)
        SquadWarn,  // SquadWarn: a squad's warning over where it forms up (Pos = its middle, Pos2 = a point the way it faces, Radius = its spread, Dur = its spawn-in; Core/SpawnRules.cs, Game/SquadWarnLook.cs)
        StaffGather,  // StaffGather: the Quarterstaff's Gathering Light, drawn from its age (Pos = the caster, Pos2 = one px along their aim, Radius = their id; Core/Quarterstaff.cs, Game/Views/Models/StaffMoves.cs)
        StaffHit,  // StaffHit: an enemy the Quarterstaff struck (Pos = where, Pos2 = (id, its QuarterstaffMotion move, + Game.StaffHitMore past the first), Radius = the way it went)
        StaffMote,  // StaffMote: the Quarterstaff's light on its way to an ally it healed (Pos = where from, Pos2 = (the ally's id, 1 to 3: how big a heal), Radius = the Knight's id)
        StaffStep,  // StaffStep: one Quarterstaff chain step (Pos = the swinger, Pos2 = Pos + aim * the reach, Radius = id * 10 + step; Core/Quarterstaff.cs, Game/Views/Models/StaffMoves.cs)
        StandHit,
        StarCatch,  // a Shuriken star back in the hand (Pos the Ninja, Pos2 (whose, Game.StarCatchSmall..), Radius the way it came; Core/Shuriken.cs, Game/Views/Models/StarMoves.cs)
        StarHit,  // a Shuriken star or the ridden Great Star cutting someone (Pos where, Pos2 (whose, Game.StarHitFirst.. which), Radius the way it went)
        StaticBurst,  // StaticBurst: a Static Bubble going off (Pos = the caster, Pos2 = (their id, 1 full / 0 a smaller pop), Radius = the blast's reach; Core/StaticBubble.cs, Game/StaticBubbleLook.cs)
        StoneSlam,
        StrawDoll,  // the Straw Doll out (DollBind; Pos = the player, Pos2 = (their id, 1 = dropped), Radius = how many are bound)
        Strike,
        Supernova,  // the Radiant Orb's Alt gathering (Pos = where, Pos2 = the caster, Radius = owner * 1000 + its reach; Core/Supernova.cs)
        SupernovaBlast,  // ...and going off (Pos2.X = whose, Radius = its reach)
        SwallowWhole,  // Leech Tendrils' Alt (Core/SwallowWhole.cs, Game/Views/Models/LeechMoves.cs): Pos2 = (whose, what: Game.SwallowFxStart...), Pos = the Hemomancer, the spot or the one swallowed, Radius = the spot's reach or the one swallowed's id
        Target,
        TaserHit,
        TessenCrane,  // one of the Twin Tessen's Thousand Cranes (Pos = where it's bound, Pos2 = (the enemy's id or -1, which crane), Radius = the owner, Dur = when it lands + Game.TtCraneTail)
        TessenPetals,
        TessenStep,  // a Twin Tessen step (Pos = the player, Pos2 = 100 px ahead at its reach, Radius = owner * 10 + the step; Core/TwinTessenMotion.cs)
        ThornBloom,  // ThornBloom: the burst of needles out of a Hemomancer (Pos = them, Pos2 = (their id, the aim the ring starts from), Radius = needles); ThornNeedle: one needle (Pos = from, Pos2 = where it stops, Radius = 1 it struck an enemy, Dur = flight + Game.TbNeedleTail); ThornTendril: one jump of a tendril (Pos = from, Pos2 = to, Radius = the jump from 0, Color.A = its start delay / 4 s, Game.TbTendrilDelay; Core/ThornBloom.cs, Game/ThornBloomLook.cs)
        ThornNeedle,
        ThornTendril,
        Thresh,  // Leech Tendrils' Thresher (Core/LeechTendrils.cs, Game/Views/Models/LeechMoves.cs): Pos2 = (whose, what: Game.ThreshFxStart...), Pos = the Hemomancer, the one seized or the spot, Radius = the one seized's id or the spot's reach
        ThugSlam,  // a Thug's throw or charge ending (Pos = where, Pos2 = (Game.SlamLand a Rioter thrown down / SlamDrop dropped / SlamWall it ran into a wall / SlamWallPlates and its plates broke, the way it sprays), Radius = its reach; Core/ThugToss.cs, Game/Views/Models/ThugMoves.cs)
        TitanSlam,
        TitheBurst,
        TitheCrush,
        TitheSnap,
        ToriiPass,  // a player walks through a Torii Gate (Pos = where, Pos2 = (their id, the gate's); Core/ToriiGate.cs)
        TreantStep,
        TrojanEnd,  // TrojanEnd: a Trojan Horse coming down (Pos = the horse, Pos2 = one px along its heading, Radius = 1 it broke / 0 Sally Forth, Dur = the planks' tumble; Core/TrojanHorse.cs, Game/TrojanHorseLook.cs)
        Tsunami,
        TwinBlast,  // the Twin Rifle's Blowback going off: Radius its reach, Pos2.X whose (Core/TwinBlowback.cs, Game/Views/Models/TwinRifleMoves.cs)
        TwinFang,
        TwinHit,
        TwinStep,
        VeinCut,
        VeinRush,
        VenomDart,
        VenomSpread,
        VgStep,  // VgStep: one Vowguard step, drawn from its age (Pos = the knight, Pos2 = along the aim, Radius = their id * 100 + the VgMove, Dur = the move + Game.VgFxTail; Core/Vowguard.cs, Game/VowguardLook.cs)
        VgToss,  // VgToss: a leg of the thrown shield (Pos = from, Pos2 = to, Radius = their id * 10 + the phase, Dur = the flight)
        VgWall,  // VgWall: Rampart's wall of light for its life (Pos = its centre, Pos2 = along its aim at WallR, Radius = their id)
        VolleyBurst,  // ...the Spike landing (Pos = where, Pos2.X = whose, Radius = its reach)
        VolleyGift,  // ...blood on its way to someone (Pos = from, Pos2 = (their id, 0 the Spike's, 1 the Crimson Maw's clot, 2 its strand back to you), Radius = their size)
        VolleyHop,  // ...a leg of the ball's way (Pos to Pos2, Radius = Game.BvUnpack's, Dur = the flight + Game.BvTail)
        VolleySwing,  // the Sanguine Orb's Blood Volley (Core/SanguineOrb.cs, Game/Views/Models/SanguineMoves.cs): a swing starting (Pos = the player, Pos2 = (their id, the step, Game.BvBroken = dropped), Radius = s until the palm meets the ball)
        VortexWisp,  // VortexWisp: an enemy shot swept away by a Vortex (Pos = where, Pos2 = the storm's middle, Radius = the shot's size, Color = its colour; Core/Vortex.cs, Game/VortexLook.cs)
        WallGrab,
        WallSplash,
        WarhornVolley,  // WarhornVolley: the DPS Knight's Warhorn Volley, sent once at the cast (Pos = where they stood, Pos2 = the lane's far end, Radius = their id, Color.A = the lane's half width / 1000, Dur = Game.VolFxDur; Core/WarhornVolley.cs, Game/WarhornVolleyLook.cs);
        WindCatch,
        WindHit,  // an enemy Wind Clash struck (Pos = where, Pos2 = (id, the move, + Game.WcHitMore: not the first), Radius = the way it went)
        WindStep,  // a Wind Clash move, drawn from its age (Pos = the player, Pos2 = along the aim, Game.WcUnit px x its size, Radius = id * 100 + its WcMove)
        WinterfallBack,  // the hurled Frost Lance spinning home (Pos = where it stood, Pos2.X = its owner, Radius = its reach; Core/Winterfall.cs)
        WispFlight,  // the Wisp Lantern: a wisp out and back (Pos, Pos2 = the enemies it goes through, Radius = Game.WispPack, its flag: there are two; Dur = the whole way; Core/WispLantern.cs, Game/Views/Models/WispMoves.cs)
        WispHaunt,  // ...one going into an enemy and staying (Pos = them, Pos2 = (their id, s on the way), Radius = Game.WispPack, its flag: on from another enemy)
        WispHome,  // ...one coming home from an enemy (Pos = there, Pos2 = its owner, Radius = Game.WispPack, its flag: torn out; Dur = the way)
        WispStep,  // ...a step of the chain starting (Pos = the player, Pos2 = (their id, the step, Game.WispBroken = dropped), Radius = how fast)
        WispTear,  // ...a burst as they're torn out (Pos2 = (whose, 1 on the first of them), Radius = its reach)
        WolfCall,  // the Wolf Whistle blown: the marks are called (Pos2 = (whose, aim), Radius = how many)
        WolfMark,  // ...a mark on an enemy as you whistle (Pos2 = (whose, the enemy), Radius = how many are on)
        WolfPounce,  // ...one wolf's leap (Pos = from, Pos2 = (the enemy, how long it's in the air), Radius = the wolf's id x 2, +1 when it hunts by itself)
        WwBurst,
        WwSplash,
        WyvernSlam,
    }
}
