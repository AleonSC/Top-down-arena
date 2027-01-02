using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    // The match's data types: states, effects and sounds, and the Player / Enemy / Bullet / Orb / Zone / Minion /
    // Effect classes the Game holds.
    public enum MatchState : byte { Idle, Fighting, Intermission, GameOver, Victory }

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
        FoamBreak,
        FoamSpray,
        FoamSputter,
        FoamStrap,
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
        MedkitBurst,
        MedkitFire,
        MedkitFireBig,
        MedkitPop,
        MedkitToss,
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

    public struct SoundCue
    {
        public Sfx Sfx;
        public bool Ally;  // your friend's shot: played quieter
        public float Quiet;  // 0..1, how much quieter for being far from you (0 = full volume; Game.QuietAt)

        /// The volume to play at, before the player's own sliders.
        public float Volume => (Ally ? 0.45f : 1f) * (1f - Quiet);

        public static implicit operator SoundCue(Sfx s) => new SoundCue { Sfx = s };
    }

    public class AbilitySlot
    {
        public AbilityId Id = AbilityId.None;
        public int Charges, MaxCharges = 1;
        public float Timer;  // time until the next charge comes back
    }

    public partial class Player  // (partial: the late Alts keep their fields beside their code, LateAlts.cs)
    {
        public int Id;
        public Role Role;
        public RoleDef Def;
        public Kit Kit;
        public bool Recruit;  // a Training recruit: no class look, no abilities, the Training Pistol (DrillGame.cs MakeRecruit)
        public WeaponDef Weapon;
        public AbilityId FirstAbility;
        public AbilityId WildcardAbility = AbilityId.None;  // a Wildcard ability: it sits on a 2nd–4th ability slot from the start (Game.Recalc)
        public Kit WildKit;                            // a Wildcard's ultimate comes from the class of its 1st ability
        public Kit UltKit => Role == Role.Wildcard ? WildKit : Kit;
        public byte UltPick;  // the key picked on the lobby's Ultimate row (LobbyEntry.Ult; 0 the default ultimate), sent in Msg.Start
        public float BaseHp;
        public string Name;
        public V2 Pos, Disp;
        public V2 Motion, MotionFrom;  // host only: how fast and which way they're moving, smoothed (Props.cs shoves crates with it; Variety.cs)
        public float Aim;
        public bool IsBot;       // a bot plays this player (a lobby bot, or F1's "Bot plays for you"); sent in Msg.Input and every snapshot, so cursor pickups skip it (Coins.cs)
        public V2 AimAt;         // the point they're aiming at (Implosion picks the enemy under it; sent with inputs)
        public bool Firing;
        public bool FiringSeen;  // holding fire, as everyone's screen knows it (for drawing beams; synced in snapshots)
        public float Hp, MaxHp;
        public float PortalT;   // your own game: just came out of a Rooms portal (Rooms.cs)
        public float Wound;     // health hits took that no heal brings back: WoundShare of each hit, up to WoundCap of max; carried across waves, cleared by a boss falling, a health shrine, the Medic's heal or a Rest (synced, saved)
        /// The most healing can bring you to: max health less the wound.
        public float HealCap => Math.Max(1f, MaxHp - Wound);
        public bool Downed;
        public string DownedBy;  // what downed them last (Msg.DownedBy; not in the snapshot): the DOWNED band names it (Game/DownedLooks.cs)
        public int MomentumStacks;  // the DPS role passive (Momentum.cs)
        public float MomentumT;
        public int MomentumKills;   // kills toward the next stack (synced)
        public float MomentumShow;  // display only: the look's eased level (MomentumLook.cs), not synced
        public float HealShow;      // display only: the healing aura's eased strength (HealingAuraLook.cs), not synced
        public float IronLost, IronWait;  // the Tank role passive (Ironhide.cs): shield taken off, seconds until it refills (replicated)
        public float IronCap;  // the most that shield holds now (Ironhide.cs: the host works it out each tick; replicated)
        public float Revive, FireCd, BarrierT, InvulnT, OverdriveT, AdrenalineT, SwiftT, Flash, LevelFlash;  // AdrenalineT: the Healer's Adrenaline Shot (Adrenaline.cs)
        public float HitGraceT;   // host: how much of InvulnT is only the grace after a hit (a dodge ends it): the Warden's cage still catches you through that (WardenCage.cs)
        public float TauntT;  // Roar: enemies target this player
        public float DashT;   // replicated: the Ninja's Healing Dash, seconds of sprint left (HealingDash.cs)
        public byte Sprint;   // replicated: the Dodge's held sprint, how much is left (255 fresh, 0 none; Dodge.cs); its owner's game sends it in Msg.Input
        public float SurgeT;  // replicated: Arcane Surge's faster firing, seconds left (the Elementalist's class card)
        public float GhostT;  // host: Ghost Step's damage cut after a dodge, seconds left (the Ninja's class card)
        public float DashHeal = 1f, DashRadius;  // host: the footprints it leaves heal this much more, and are this wide
        public V2 DashLast;   // host: where the last footprint went down
        public float AegisT, FrenzyT;  // Aeroaegis, Alpha Call
        public float LegionT;          // replicated: seconds of Legion's Blood Moon left (Legion.cs, Game/LegionLook.cs)
        public float ScentT;           // host: Alpha Call's Blood Scent, which makes the frenzy build with each bite (Legion's frenzy stays flat)
        public float UnbreakT;  // Knight: Unbreakable (replicated)
        public float CaltropT;  // Caltrop Run (CaltropRun.cs), replicated: seconds of the run left (the speed and the look)
        public int CaltropLeft; public float CaltropAcc; public V2 CaltropLast;  // host: caltrops still to drop, px moved toward the next, where you were last tick
        public bool GauntletDown;  // The Gauntlet (Gauntlet.cs), replicated: it lies on the floor at GauntletRest until it comes back
        public V2 GauntletRest;
        public const int WallPlates = 7;  // Shield Wall: plates across the arc, slot 3 is dead ahead
        public readonly byte[] WallPlate = new byte[WallPlates];  // Shield Wall (replicated): each plate's health, 0 = broken; the wall is up while any plate is left
        public bool WallUp { get { for (int i = 0; i < WallPlates; i++) if (WallPlate[i] > 0) return true; return false; } }
        public float VanishT;                         // Ninja: Vanish (replicated)
        public float GrappleCd;                       // host: the Grapple card's cooldown (Grapple.cs)
        public float GrappleSwingT;                   // host: seconds a Grapple swing may still run, untouchable (Grapple.cs; not sent)
        public byte MaelstromN;                          // the Maelstrom card: shots circling you (replicated; Maelstrom.cs)
        public float PhaseShiftT;                     // Phase Shift (the Dodge swap card): seconds of ghost left (replicated; MoveSwaps.cs)
        public int PlateN;                            // Ninja: Ceremonial Armor's plates up (replicated; CeremonialArmor.cs)
        public float PlateClock, PlateNewT, PlateMax; // ...their turning clock, the newest one's drop-in left, a full plate's health (replicated)
        public readonly float[] PlateHp = new float[Game.CerePlateMax];  // ...each plate's health (replicated as a byte of PlateMax)
        public bool PlateBurst;                       // host: mastered, a breaking plate bursts
        public int SbN;                               // Ninja: Senbon Seekers' needles held (replicated; SenbonSeekers.cs)
        public float SbClock, SbNewT;                 // ...their schooling clock, the last cast's flourish left (replicated)
        public bool SbCap;                            // ...mastered: holds 12 (replicated, for the key's cap)
        public float SbGapT, SbPw = 1f;               // host: until the next launch; the cast's power
        public V2 VanishFrom;                         // where enemies last saw you before you vanished (replicated since 158: the smoke bank is drawn there)
        public float OrbitT;                          // Ninja: Blade Fan's kunai still orbiting you, seconds left (replicated)
        public int OrbitN;                            // ...and how many there are (replicated)
        public float OrbitClock;                      // host: counts up while they orbit, for each enemy's 0.5 s between cuts
        public readonly Dictionary<int, float> OrbitCut = new Dictionary<int, float>();  // host: enemy id -> OrbitClock of its last cut
        public byte PackKills;                        // Wolf Whistle: kills towards the next wolf (replicated; WolfPack.cs)
        public bool PackStarted;                      // host: the Wolf Whistle's starting wolves came
        public int PackGiven;                         // host: how many starting wolves (extra projectiles and Barrage add to them) have come
        public int Orbiters;                          // Ice Shards: shards circling you, waiting for an enemy (replicated)
        public bool ShardSpin;                        // Ice Shards: Alt held, the orbit spinning as a contact ring (replicated; IceShards.cs)
        public float LaunchCd;                        // host: until the next one launches
        public int NeedleN;                           // Acupuncture Needles in you, each healing over time (replicated: drawn in your body)
        public float NeedleT;                         // until they fall out (replicated); each new one starts it again
        public float NeedleHps;                       // host: how much each needle heals a second
        public int NeedleBy;                          // host: who placed the last one
        public V2 KunaiMark;                          // Dragon Fang Kunai: where it bit last or stopped, to blink to (replicated)
        public float KunaiMarkT;                      //   for this much longer (replicated)
        public float FangBuffer;                      // host: a Dragon Fang click kept this much longer, to throw once one is ready (DragonFangKunai.cs)
        public int Light;                             // Lightbringer: its light gauge, hits landed toward a Radiant Noon (replicated; Lightbringer.cs)
        public int Combo;                             // Twin Blades, Censer and Bear Totem: the chain step last thrown, 1 to 5 (0: the next is the first), in the low 3 bits, and a count of steps thrown above them (replicated; your own game steps you forward when the count changes); ComboT: until the chain starts over (host)
        public float ComboT;
        public float BearRushT, BearRushWait;         // host: the Bear Totem's Bear Rush running (less damage taken) and its cooldown (BearTotem.cs)
        public float BearJoinT, BearJoinAim;          // host: how much longer the Bear does a move at your side, and which way
        public int BearJoinSide;                      //   on your right (1) or left (-1)
        public KnuckleMove KnuckleMove;               // Arc Knuckles (ArcKnuckles.cs): what they're doing (replicated)
        public byte KnuckleCount;                     //   and a count of moves (replicated: every screen starts the move when it changes)
        public byte KnuckleStep;                      //   the combo's next step, 0 the Jab to 5 the Meteor Hammer (replicated: the pips)
        public bool KnuckleAir;                       //   up in the air, from the Uppercut until the Hammer or KnuckleHang runs out (replicated: you can't walk or Dodge up there)
        public bool KnuckleHooked;                    //   a Chain Fist's catch is in front of you: the next press is the Haymaker (replicated)
        public bool KnuckleArmed;                     //   a perfect parry armed the Counter Hammer, the next press fires it (replicated)
        public int KnuckleTarget;                     //   the enemy a Chain Fist flies at or holds (replicated; 0 none)
        public byte KnuckleDashes;                    //   times a chain pulled you to a heavy one (replicated: your own game flies you there when it changes)
        public V2 KnuckleDashTo;                      //   where the last one ends (replicated: the host picked it)
        public byte KnuckleGrabKills;                 //   enemies that died while a Chain Fist of theirs had them (replicated: half its cooldown comes off when it changes)
        public int KnuckleGrab;                       //   host: who the Chain Fist caught, until you let go or it lands from a Haymaker (0 none)
        public float KnuckleAirT, KnuckleHookT, KnuckleArmedT;    //   host: how long each of those has left
        public float KnuckleIdleT, KnuckleBufT, KnuckleChainCd;   //   host: since the last move; a click waiting for the move in progress; until Chain Fist is ready
        public bool KnuckleLanded, KnuckleFireWas;                //   host: the last move's first blow landed; Fire down last tick (a click is its edge)
        public float FangCd;                          // Twin Blades: until Twin Fang can be thrown again, counted from the catch (host)
        public byte FangOut;                          // Twin Blades: Twin Fang's sabres (replicated; TwinBlades.cs): 0 in hand, 1 winding up, 2 following the cursor, 3 flying back
        public V2 FangAt;                             //   where the spinning pair is (replicated; Game/TwinBladesLook.cs draws them there)
        public bool LanceRush;                        // Lance: the Rush stance, not the Shield stance (replicated; Lance.cs)
        public float LanceHookCd, LanceVaultCd;       // Lance: until Hook & Haul, the Pole Vault, are ready again (host)
        public bool LancePrimed;                      // Lance: a hook landed, so the next press is the Breaching Thrust (replicated: the fourth pip glows; Lance.cs)
        public float SearCd;                         // Lightbringer: until Searing Dawn is ready again (host)
        public float MercyT;                          // a Lightbringer's ward (Mercy's shaft, a Radiant Noon) is on you for this long (replicated; Game/LightbringerLook.cs draws it)
        public byte Embers;                           // Censer: Embers lit by hits, spent by Lifeline (replicated; Censer.cs)
        public float CenserCd;                        // Censer: until Lifeline can be thrown again (host)
        public int CnHits, CnHitSweep;                // Censer, host: enemies this step has struck; the step that last struck somebody
        // The Katana (Katana.cs; Docs/KatanaCombo.md): the combo's next step (0-4 a quick slash, 5 Engetsu, 6 the Momentum Burst), the last move
        // (the same, or 7 the Hayate dash) and a count of them (your own game steps or plants you as it changes, and the pose follows it).
        public byte KatanaNext, KatanaStep, KatanaCount;  // (all replicated)
        public byte BoStance;                         // Bo Staff: 0 River, 1 Mountain (replicated; BoStaff.cs)
        public byte BoRiver, BoMountain;              // Bo Staff: each stance's place in its chain, the step the next press plays (replicated)
        public byte BoCode, BoCount;                  // Bo Staff: the last step's code (stance * 8 + step) and a count of steps (replicated: your game moves you)
        public float BoT = 99f, BoAim, BoSwitchCd, BoKickCd, BoGateCd;  // host only: since the last step and its aim, until the key switches again, until each way's move is ready
        public float KatanaIdle, KatanaDashCd;      // host (Katana): time since the last move (the combo starts over after a while); until the next dash
        public byte KusariMove, KusariStep;           // Kusarigama: what's playing (Game.KusariCut ... KusariDragnet, 0 none), and the string's last piece (replicated; Kusarigama.cs)
        public float KusariT, KusariRate = 1f, KusariAim;  //   how far into it (s at its own speed), how fast it plays, the way it was aimed (replicated)
        public float KusariFar;                       //   how far out the Slam lands, or how far the Chop leaps (replicated)
        public float KusariGap, KusariLock;           // host: seconds since the last piece was over (below 0 while it holds Fire); seconds before the next Dragnet
        public readonly System.Collections.Generic.List<Game.KusariCaught> KusariNet = new System.Collections.Generic.List<Game.KusariCaught>();  // host: who the Dragnet has
        // The Fuma Shuriken (FumaShuriken.cs; Docs/FumaRework.md). Replicated: the stance (0 Throw, 1 Orbit); its move (FumaMotion.cs; 0 none), when that
        // started, how fast it plays, its aim and where the star came into it from; the stars out; stolen stars; the clock all of that goes by; and the
        // circle's anchor (angle FumaAng0 at clock FumaClk0, turning FumaSpin radians a second, easing out from FumaR0 since FumaOutAt), so every screen
        // works out the same star from the clock alone; when the last shot was stolen.
        public byte FumaStance, FumaMove, FumaStars, FumaMinis;
        public float FumaClock, FumaAng0, FumaClk0, FumaSpin, FumaR0, FumaOutAt, FumaMoveAt, FumaRate = 1f, FumaLashAim, FumaFromA, FumaFromR, FumaMiniAt;
        public float FumaFastT, FumaRevCd, FumaSwitchCd, FumaReelCd, FumaFlingCd, FumaMult;  // host: Reversal's speed-up left, its cooldown; until the key switches again, Reel In and Fling Off are ready; the move's damage against its own
        public V2 FumaHome; public bool FumaHomed;  // host: where the star left the hand in this move
        public int FumaPass, FumaMarks;             // host: which of the move's passes it's in, and the enemies struck in it
        public readonly Dictionary<int, float> FumaCut = new Dictionary<int, float>();  // host: who (and, thrown, by which star: FumaSaw) -> FumaClock of the star's last cut
        public readonly List<int> FumaMiniFrom = new List<int>();  // host: who fired each stolen shot
        public byte StarStance;                       // the Shuriken's stance: 0 the skipping stars, 1 the Great Star (GreatStar.cs; replicated)
        public float StarSwitchCd, StarCatchCd;       // host: the stance switch's cooldown; the wait after the Great Star is caught
        public bool StarRiding;                       // on the Great Star, out on a route (every game works it out from the star: GreatStar.cs)
        public byte StarStep;                         // host: the last throw's place in the Shuriken's three (2: the two stars; Shuriken.cs)
        public float StarIdle = 9f;                   // host: s since it
        public float AmbushT;                         // host: Vanish's double-damage hit is ready for this long
        public float DebtT;                           // Hemomancer: Blood Debt's window, paid-in-full bonus included (replicated; BloodDebt.cs)
        public float Debt, DebtOwed;                  // Blood Debt: health still owed, and what the cast took (replicated, to draw the ledger)
        public float DebtRepay = 1f;                  // host: Blood Debt's repayment multiplier (mastery, Usury, power)
        public GadgetId Gadget = GadgetId.None;       // the gadget in your free hand (replicated; Gadgets.cs)
        public float GadgetLeft;                      // its seconds of use left (replicated)
        public bool GadgetOn;                         // switched on: using up GadgetLeft (replicated)
        public readonly GadgetId[] BagKind = { GadgetId.None, GadgetId.None, GadgetId.None, GadgetId.None };  // gadgets carried besides the one in hand (replicated; Gadgets.cs)
        public readonly float[] BagLeft = new float[4];  // each one's seconds of use left
        public byte GadgetUses;                       // the gadget in hand's uses left (the Lodestone, the Medkit, the throwables; replicated)
        public readonly byte[] BagUses = new byte[4];  // each bagged gadget's uses left
        public float GadgetCd;                        // host: until the next throwable charge can go
        public bool SprayOn;                          // Arterial Spray is gushing (replicated; ArterialSpray.cs)
        public float VeinPoolT;                       // Vein Rush: sunk in the pool, drawing the vein (replicated; VeinRush.cs)
        public float SprayT, SprayTick, SprayPower = 1f;  // host: how long it has run, until the next damage tick, mastery power
        public bool SprayMastered;                    // host: a mastered spray washes away enemy bullets
        public float BroodCd;                         // host: Brood Mother's next turret while hitting a boss (Combat.cs)
        public int BroodDue;                          // host: Brood Mother turrets to place behind you this tick
        public float BoltStore, BoltCd;               // host: Ricochet on hits that can't bounce, stored toward the next bounce bolt (Combat.cs)
        public float BloodReserve;                    // Sanguine Orb: heal reserve filled by hitting enemies (replicated, whole points)
        public float CoatT;                           // coated in a Sanguine Orb's healing blood: heals while it lasts (replicated)
        public int CoatBy;                            // host: who coated them
        public float CoatPower = 1f;                  // host: and how strongly (extra projectiles)
        public int Clot, ClotMax = 5;                 // Blood Lash: Clot stacks and the most it can hold (replicated)
        public float ClotT;                           // host: until the next Clot stack fades
        public readonly List<int> Chains = new List<int>();      // Blood Lash: the enemies chained (replicated; BloodLash.cs)
        public readonly List<byte> ChainLinks = new List<byte>(); // and the links on each (replicated)
        public readonly List<float> ChainT = new List<float>();  // host: until each chain's next link fades
        public float GrazeGap;                        // host: until the next graze can count (Graze.cs)
        public int Grazes;                            // grazes this run: the host's count for everyone, a client's for its own player (Graze.cs; the HUD flashes the ultimate on a new one)
        public int BsTarget;                          // Blood Brawler: the marked enemy (replicated; BloodBrawler.cs); BsT: the thread's time left (replicated)
        public float BsT;
        public float PuppetT, PuppetArc, PuppetCd;    // its Puppet Flail (BloodBrawlerPuppet.cs): s since the press (0: none) and the angle it starts from (replicated); cooldown (host)
        public int PuppetSrc, PuppetTurns;            // who is in the claws, and its rounds (0: too heavy to lift, hammered instead); replicated
        public V2 PuppetFrom, PuppetTo;               // where it was grabbed, and where it lands (replicated)
        public readonly Dictionary<int, float> PuppetHits = new Dictionary<int, float>();  // host: who it was swung into, and when
        public float HarvestClock, HarvestBlood, HarvestHold;  // Crimson Harvest (CrimsonHarvest.cs), all replicated: seconds since the cast, blood in the ball, and the hold's length (0 = no ball)
        public float GaleT, GaleAim;    // Gale Wall (GaleWall.cs), replicated: seconds the lens has left (0 = none), and the way it faces
        public V2 GalePos;            // ...where it was cast (replicated)
        public bool GaleWide;         // ...mastered: wider, holds more (replicated)
        public readonly List<int> GaleDots = new List<int>();  // ...each caught shot's place in it, two bytes (replicated; Game.GaleDot)
        public float GalePerShot;     // host: damage each caught shot adds (Momentum Bank)
        public float GlassT, GlassAim;  // Sanctum Glass (SanctumGlass.cs), replicated: seconds the pane has left (0 = none), and the way it faces
        public V2 GlassPos;           // ...its middle (replicated)
        public bool GlassWide;        // ...mastered: wider (replicated)
        public float GlassHealed, GlassCap;  // ...healing it has sent, and its cap (replicated: the cracks and the bar)
        public float WwAng;         // Water Ward (WaterWard.cs), replicated: how far the ring of drops has turned
        public readonly List<float> WwOff = new List<float>();   // ...each drop's place on the ring (replicated as a byte)
        public readonly List<float> WwFall = new List<float>();  // ...and its seconds still falling, 0 = landed (replicated as a byte)
        public bool WwWide;         // host: mastered, splashes and bursts reach farther
        public float RainClock;  // Sanguine Rain (SanguineRain.cs), replicated: seconds since the cast (0 = not raining)
        public float RainAcc;    // host: until the next heal tick
        public float IceT, IceHp, IceMax;  // Ice Armor (IceArmor.cs), replicated: time left (0 = off), what it can still soak, what it went on with
        public bool IceMastered;           // host: it ends in a burst that hurts
        public float IcePower = 1f;        // ...this strong (the cast's mastery)
        public float IceTickT;             // host: no crack for steady damage until IceT is down to this
        public float JuggT, JuggArmor, JuggMax;  // the Juggernaut Suit (JuggernautSuit.cs), replicated: time left (0 = off), armour left, armour it went on with
        public bool JuggMastered;                // host: worn with the capstone (bigger shards)
        public int JuggShards;                   // host: flak shards thrown this run (tests, stats)
        public float TankT, TankArmor, TankMax;  // A Literal Tank (LiteralTank.cs), replicated: time left (0 = off), armour left, armour it came with
        public float TankCd;                     // host: until the main gun can fire again
        public float RocketT;                    // Rocket Drop (RocketDrop.cs), replicated: the launcher's time left (0 = off)
        public float FoamT, FoamTank;            // Hazard Foam (HazardFoam.cs), replicated: the sprayer's time left (0 = off), foam left in its tank
        public float FoamGlobT;                  // host: until the next glob
        public bool FoamMastered;                // host: strapped on with the capstone (the foam lasts longer)
        public int FoamGlobs;                    // host: globs sprayed this run (tests)
        public float StdShieldHp, StdShieldMax;  // the Aegis Standard's shield and its most (AegisStandard.cs), replicated (0 = none)
        public float StdShieldHitT; public bool StdShieldIn;  // host: seconds since a hit (its regen waits), inside an Aegis Standard last tick
        public float RocketCd;                   // host: until the launcher fires again
        public bool RocketMastered;              // host: taken with the capstone (longer, bomblets)
        public int RocketShots;                  // host: rockets fired (tests)
        public bool TankMastered;                // host: driven with the capstone (wider blasts)
        public int TankShells, TankCrushes, TankWrecks;  // host: shells fired, enemies run over, tanks blown up this run (tests, stats)
        public float TitheClock;  // Vein Tithe (VeinTithe.cs), replicated: seconds since the cast (0 = not holding anyone)
        public readonly List<int> Tithed = new List<int>();  // Vein Tithe: the enemies held right now, in the order the tendrils reach them (replicated)
        public readonly Dictionary<int, float> TitheStrikes = new Dictionary<int, float>();  // host: when (by TitheClock) each one's artery strikes it
        public float TithePower = 1f;  // host: the cast's ability power, for the burst at its end
        public bool TitheSqueezed;  // host: the ending's sound is out
        public bool HarvestMastered;  // (host)
        public float CaltropPower = 1f; public bool CaltropMastered;  // host: Caltrop Run's cast
        public readonly float[] WallPlateHp = new float[WallPlates];  // host: Shield Wall plate health
        public float WallPlateMax;                                    // host: what each plate started with
        public bool WallReflect;                         // host: mastered Shield Wall
        public int SwingCount;  // host: Knight weapon state
        public byte Radiance;        // Quarterstaff: the Radiance gauge, 0 to 100 (replicated, lights the lantern and the pips behind you; Quarterstaff.cs)
        public bool StaffGather;     // Quarterstaff: Gathering Light is on (replicated: your own game roots you)
        public float StaffGatherT, StaffCarry;  // host: how long it has run; Radiance toward the next point (Pilgrim's Staff fills it in fractions)
        public int StaffHitSweep, StaffMended;  // host: the step that last struck somebody, and how many of its hits have healed
        public float TwinAimL, TwinAimR;  // Twin Rifle Auto: each gun's heading relative to your facing, radians, + toward your right (replicated; TwinRifleAuto.cs)
        public int TwinLock;         // Twin Rifle Auto: the enemy id both guns are locked on, 0 none (replicated)
        public float BotCd;          // host: Engineer: seconds until a broken robot can be summoned again (EngineerBots.cs)
        public bool BotFireWas;      // host: Engineer robot weapons: Fire was held last tick (a fresh click on an enemy sends the robot at it)
        public float BotSummonT;     // host: a robot was just summoned: no attack for this long (or until Fire is let go)
        public float MintCarry;      // host: the Mints' part-vectors not yet paid (BuffRooms.cs)
        public float DraftCarry;     // host: Engineer: Draftsman's part-vectors not yet paid
        // The Arcanist (Arcanist.cs). Replicated (SyncArcanist): the enemies Kinetic Grasp's knot holds and whether it's been thrown,
        // the Orbit Shards' guard (Alt held), Runic Array's time left (its rift). Host: how long the knot has been held.
        public readonly List<int> KgHeld = new List<int>();
        public bool KgThrown;
        public bool ShardGuard;
        public int ShardCaught;          // replicated: shots Shard Guard holds, fired back when Alt is let go (Refract, OrbitShards.cs)
        public float ArrayT, KgT;
        // Glyph Stylus (GlyphStylus.cs), host only (the glyphs carry what clients see): the Mend set is in the ring, the switch's
        // time left, and the wait before the stowed set starts reloading.
        public bool GlyphMend;
        public float GlyphSwap, GlyphWait;
        // Telekinetic Crush (TelekineticCrush.cs). Replicated: the grip is open, and the force meter (0-1). Host: the grip's zone and
        // velocity, how long it has been open, the time since it closed (recharge waits CrushDelay), the burnout lockout, its mastery.
        public bool CrushOn;
        public float CrushMeter = 1f;
        public int CrushZone;
        public V2 CrushVel;
        public float CrushT, CrushOff, CrushLockT;
        public float TwinAutoCd;     // host: Alt can't lock or let go again for this long
        public byte AmmoMove, AmmoSeq;   // Out of Ammo: the beat of Pin and Carve running (1-5: Cross Cut, Rifle Jab, Pincer, Carve, Boot; 0 none) and a count that rises with every beat started (replicated; OutOfAmmo.cs)
        public int AmmoGrab;             // Out of Ammo: the enemy between its rifles, 0 none (replicated)
        public bool AmmoLifts;           // host: they can lift it
        public float AmmoGrabT, AmmoRest;  // host: seconds since they shut on it; until Fire works again after the Mincer
        public byte SwatSeqL, SwatSeqR;  // Out of Ammo: counts that rise with each rifle's swat (replicated)
        public float SwatAngL, SwatAngR; // Out of Ammo: the world angle each rifle last swatted at (replicated)
        public float AmmoSpin;           // Out of Ammo: seconds of Alt's spin left, 0 none (replicated)
        public int AmmoCombo;            // host: the string's next beat, 0-4
        public float AmmoT, AmmoIdle, AmmoCd, AmmoSwatCdL, AmmoSwatCdR, AmmoTick;  // host: seconds into the beat, since the last one, Alt's cooldown, each rifle's swat recovery, the spin's tick
        public int AmmoHits;             // host: how many times this beat has landed
        public byte ScatShells;      // Scattergun: Skeet's shock grenades loaded, 0 to 3, refilling over time (replicated; Scattergun.cs)
        public float ScatAcc;        // host: ScatCharge's exact value (the byte would drop each tick's fraction at the slow reload)
        public byte ScatCharge;      // Scattergun: percent toward the next grenade (replicated)
        public byte ScatBlast, ScatSeq;  // Scattergun: Slamfire's last blast (1-6, 0 none yet) and a count that rises with each (replicated)
        public int ScatStep, ScatLoad;   // host: how far up Slamfire's pace is (0-5: the next blast's place in ScatGap), the shells thumbed in this reload
        public float ScatIdle;           // host: s since it last fired or lost a step
        public readonly HashSet<int> ScatSlammed = new HashSet<int>();  // host: who the last sixth blast has thrown
        public float FfeT;               // Flak Cannon: s left of Fire for Effect (replicated; FlakCannon.cs)
        public float FfeCd, SkipIdle = 9f; public bool SkipBack;  // host: ...its cooldown; Skip Shot: s since the last shell, and whether that was a backhand
        public float ScatCd;             // host: the Scattergun's Alt cools down (TankAlts.cs)
        public float NimbusStormCd, NimbusStormT, NimbusZapT;  // host: the Nimbus's Eye of the Storm cooling down, blowing, until its next bolt (Nimbus.cs)
        public float BoneFuseCd;             // host: the Bone Guard's Ossuary Fusion cooling down (BoneGuard.cs)
        public byte BoneCharge;              // Bone Guard: enemies hit toward the next Skeleton Guard (replicated: the ring under your feet; BoneGuard.cs)
                public byte RepelMeter;      // Air Cannon: the Undertow meter, 0 to 100, filled by blasts that hit (replicated; AirCannon.cs)
        public float RepelMeterF;    // host: the exact meter
        public byte RailHeat;        // Railgun: the heat meter, 0 to 100, filled by shots, emptied by Heat Dump (replicated; Railgun.cs)
        public float RailHeatF;      // host: the exact heat
        public float DumpCd;         // host: Heat Dump's cooldown
        public bool RepelPull;       // Air Cannon: the weapon-action key is held and the Undertow is pulling (replicated; you move at 75% and can't fire)
        public float RepelTickT;     // host: till the pull's next sting
        public float RepelHumT;      // host: till the pull's hum plays again
        public byte GreatStep;       // Greatsword: the move that played last, a Game.GreatMove (replicated; GreatswordChain.cs)
        public readonly System.Collections.Generic.List<int> Skewered = new System.Collections.Generic.List<int>();  // Greatsword: who is on the blade, enemy ids, nearest the hands first (replicated; GreatswordSkewer.cs)
        public float BlinkBoost = 1f; // host: Shadow Mark's extra on the hit after a Kunai blink
        public float LightCarry;     // host: Lightbringer light toward the next pip (Daybreak fills it in fractions)
        public float GreatGap;       // host: seconds since the last cut
        public int RapierTempo;      // Rapier: Tempo stacks, 0 to Game.RapierTempoMax: one per blow that hits somebody; each makes the moves quicker (replicated, drawn as diamonds behind you; Rapier.cs)
        public float RapierTempoF;   // host: the exact Tempo (it drains a little at a time)
        public float RapierHitAgo = 99f;  // host: seconds since a Rapier blow last hit an enemy (Tempo holds for RapierGrace, then drains)
        public byte RapierGraceLeft; // Rapier: how much of the grace period is left, 0 to 255 (replicated: the arc under the diamonds; 0 = draining)
        public byte RapierStance;    // Rapier: 0 Point, 1 Edge (replicated; Rapier.cs)
        public float RapierSwitchCd, PassataCd, RiposteCd;  // host: until the key changes stance again, and its Passata, Riposte, are ready again
        public byte RapierMove;      // host: the RpMove played last
        public int RapierPlayed, RapierHitPlay;  // host: moves so far; the move that last struck somebody
        public float MeleeBiteAt = -9f;  // host: Game.AnimT when a melee hit last sounded (MeleeHit.cs)
        public float MeleeGraceT;   // host: a melee swing just landed: bodies you're touching can't hurt you for a moment (Balance.MeleeContactGrace)
        public float BossContactT;  // host: a boss's body can only hurt you once a second
        public float StunT;         // stunned by the Warden's stun shot: can't move (replicated; your own game stops you)
        public float BashGraceT;    // host: until a Riot Shield can bash this player again (WardenFaction.cs)
        public float BleedT, BleedDps;  // host: a Rioter's bottle cut them: bleeds this much a second for this long (WardenFaction.cs)
        public float WarpT;         // beamed into the hub before a boss wave: can't move or shoot (replicated; BossBeam.cs)
        public float PvpStunImmuneT;  // host: PvP: no new stun from another player until this runs out (Pvp.cs)
        public float PvpSlowT, PvpSlowMult = 1f;  // PvP: slowed by another player's attack, this long, to this speed (replicated; Pvp.cs)
        public float SwallowT;      // inside the Devourer: hidden, can't fire or be hit from outside (replicated; your own game holds you in it)
        public float UltT;                     // ultimate time left (Fortress: its dome's time, too)
        public float RodT;                     // Lightning Rod: seconds of charge left (replicated; LightningRod.cs)
        public float EyeT, EyeAge, EyeWallR;  // Eye of Calm (EyeOfCalm.cs), replicated: time left (0 = off), seconds since the cast, the wall's full reach
        public float EyeTickT, EyeHumT, EyeHealed;  // host: the damage tick's clock, the hum's, HP healed this run (tests)
        public float CwT, CwLen, CwR;  // Conduit Web (ConduitWeb.cs), replicated: time left (0 = off), its length, the field's full reach
        public float CwPulseT, CwHealed;  // host: until the next pulse, HP healed this run (tests)
        public bool CwUp;  // host
        public int CwWired, CwPulses, CwMostWired;  // host: enemies wired, pulses, most wired at once this run (tests)
        public bool EyeUp, EyeMastered;  // host (EyeUp: it blows, so it gusts when it ends)
        public int EyeHits, EyeSwept, EyeFlung;  // host: damage hits landed, shots gone, enemies caught in the gust (tests)
        public float VortexT, VortexAge, VortexR;  // Vortex (Vortex.cs), replicated: time left (0 = off), seconds since the cast, its radius
        public float VortexTickT, VortexHumT;  // host: the damage tick's clock, the hum's
        public bool VortexUp, VortexMastered;  // host (VortexUp: it blows, so it flings when it ends)
        public float ArmT, ArmAge;    // Iron Armadillo (IronArmadillo.cs), replicated: time left (the curl included; 0 = off), seconds since the cast
        public float ArmSpd, ArmBashCd;  // host: its rolling speed (from how you move), until the next wall bash counts
        public V2 ArmLast;            // host: where you were last tick
        public bool ArmMastered;      // host
        public int ArmHits, ArmBashes, ArmRicochets, ArmSlams;  // host: counts (tests)
        public float BoltT, BoltAge;  // Living Bolt (LivingBolt.cs), replicated: time left (the channel included; 0 = off), seconds since the cast
        public float BoltLockT;       // host: until the next dash is taken
        public float GlvT, GlvAge, GlvPunch;  // Rock Gloves (RockGloves.cs), replicated: time left (the gather included; 0 = off), seconds since the cast, the punch number + its swing 0..1
        public float GlvCd, GlvSwingT = -1f;  // host: until the next punch is taken, the swing's clock (-1 = none)
        public int GlvStep, GlvJabs, GlvHays, GlvHits;  // host: punches thrown; jabs, Haymakers and enemy hits this run (tests)
        public bool GlvUp, GlvMastered;       // host (GlvUp: the fists are out, so they crumble when GlvT runs out)
        public float ExcT, ExcAge, ExcSwing;  // Excalibur (Excalibur.cs), replicated: time left (the draw and the end included; 0 = off), seconds since the cast, the swing number + its progress 0..1
        public float ExcSwingT = -1f, ExcRest;  // host: the swing's clock (-1 = none), how long since the last one ended
        public int ExcStep, ExcHits, ExcCuts;  // host: the last swing's number; enemy hits and shots cut this run (tests)
        public readonly int[] ExcSwung = new int[Game.ExcSwings];  // host: how many of each swing this run (tests)
        public readonly HashSet<int> ExcStruck = new HashSet<int>();  // host: who this swing has hit
        public bool ExcUp, ExcMastered, ExcTabled, ExcPlanted;  // host (ExcUp: the sword is out; its end's two moments gone by)
        public int BoltHits;          // replicated: enemies hit since the cast (it grows with them)
        public bool BoltUp, BoltMastered;  // host (BoltUp: on, so it ends with the slam)
        public float RvT, RvLen;  // Blood Ravager (BloodRavager.cs), replicated: seconds since the cast (0 = off), its length
        public float RvPw, RvLashCd;  // host: the ultimate's power at the cast, until the next lash is taken
        public RavagerGait RvGait;  // host: the legs' walk (where a foot lands, it stomps)
        public readonly List<Game.RavagerLash> RvLashes = new List<Game.RavagerLash>();  // host: the legs lashing now
        public int HorseId;                    // Trojan Horse (TrojanHorse.cs), replicated: the horse zone you ride in (0 = none)
        public float SallyT;                   // replicated: Sally Forth's damage boost left
        public float HorseCd;                  // host: time to your next arrow from the horse
        public int HorseBoards, HorseArrows;   // host: times you climbed in, arrows shot (tests, stats)
        public float BoilT, BoilLen;  // Blood Boil (BloodBoil.cs), replicated: seconds since the cast (0 = off), its length
        public int RvLashCount, RvLashHits, RvStomps, RvTrampled, RvRams;  // host: lashes, lash hits, steps landed, enemies stomped, rams (tests)
        public float RmT, RmAng, RmLen;  // Rodent Minigun (RodentMinigun.cs), replicated: seconds since the cast (0 = off), the portal's heading, its full-fire time
        public float RmAcc, RmPw;        // host: rodents owed to the next tick, the cast's mastery power
        public float HpcT;                     // Hundred Paper Cranes (HundredPaperCranes.cs), replicated: seconds since the cast (0 = off)
        public int HpcN;                       // ...cranes still in the ring (replicated while on)
        public int HpcGone, HpcHits;           // host: cranes released this cast; cranes that hit this run (tests)
        public float HpcDealt;                 // host: crane damage this run (tests)
        public float OmT, OmLen;               // Oni Mask (OniMask.cs), replicated: time left (0 = off), how long it will have lasted
        public bool OmCap;                     // host: this cast is mastered
        public int OmKills;                    // host: kills this cast (tests)
        public float OmAdded;                  // host: seconds kills added this run (tests)
        public float FpT, FpAge, FpStageT;  // Forbidden Path (ForbiddenPath.cs), replicated: beast time left (0 = off), seconds since the cast, seconds into the stage
        public byte FpStage;                // ...the combo stage running (0: none, 1 Pounce .. 5 Gate; replicated)
        public int FpTarget = -1;           // ...the locked enemy's id (-1: none; replicated)
        public V2 FpAt, FpFrom;             // ...the stage's anchor (the target where it started) and where you stood (replicated)
        public byte FpNext = 1;             // host: the stage the next Fire starts
        public float FpIdle;                // host: seconds since the last stage ended (the combo starts over after FpReset)
        public bool FpUp;                   // host
        public readonly int[] FpShades = new int[3];  // host: Shadow Rend's three targets (ids; -1: none)
        public int FpHits, FpKills, FpStages;  // host: combo hits, kills and stages this run (tests)
        public int RodentsFired;         // host: rodents fired this run (tests, stats)
        public int MammothTramples;      // host: enemies a Mammoth Fall trampled this run (tests)
        public int BoltDashes, BoltShocks, BoltSlammed, BoltSmallHits;  // host: hops, enemies shocked, slammed, hit by a small ball (tests)
        public int VortexHits, VortexSwept, VortexFlung;  // host: damage ticks landed, shots swept away, enemies flung (tests)
        public float ColT, ColAge, ColWind;    // Stone Colossus (StoneColossus.cs), replicated: time left (0 = off), seconds since the cast, the slam (0..1)
        public float ColSlamT = -1f, ColSlamCd, ColSlamAng, ColWalk;  // host: the slam's clock (-1 = none), its cooldown and heading; px walked toward the next step
        public V2 ColLast;                     // host: where you stood last tick (the steps)
        public int ColSide, ColStomps, ColSlams;  // host: the foot that came down last; stomps and slams this run (tests)
        public bool ColSlamHit, ColMastered, ColUp;  // host (ColUp: it stands, so it crumbles when ColT runs out)
        public float GolT, GolAge, GolCoats, GolPunch;  // Blood Golem (BloodGolem.cs), replicated: time left (0 = off), since the cast, armour in coats (the gather's count before it forms), the punch number + its swing 0..1
        public float GolArmor, GolPer, GolPunchCd, GolSwingT = -1f, GolLandT = -1f, GolClotCd, GolPaid;  // host: the armour, a coat's worth, the swing's cooldown, clock and time left till it lands, Hurl Clot's cooldown, coats paid for
        public int GolStep, GolNeed = -1, GolShown, GolBurst, GolRipped, GolPunches, GolSlams, GolKills;  // host: punches thrown, coats to pay, coats shown (the shedding), the last collapse's coats; counts for tests
        public bool GolUp, GolMastered;  // host (GolUp: on, so it collapses when it ends)
        public float SacT, SacAge;              // Sacrificial Ritual (SacrificialRitual.cs), replicated: time left (0 = off), seconds since the cast
        public V2 SacBody;                      // ...where your body lies (replicated while on)
        public int SacKills;                    // ...kills' worth stored so far (replicated while on)
        public float SacClawCd;                 // host: until the next scythe swing
        public bool SacUp, SacMastered;         // host (SacUp: on, so it returns you when it ends)
        public int SacClaws, SacReturns;        // host: swings and returns this run (tests)
        public float HbT;                       // Heartbeat (Heartbeat.cs), replicated: seconds since the cast (0 = off)
        public bool HbMastered;                 // host
        public int HbBeatCount, HbHits, HbOrbs; // host: beats, wave hits and blood orbs from its kills this run (tests)
        public float HbPaid;                    // host: health the beats have cost this run (tests)
        public float HsT;                       // Heart of the Swarm (HeartOfTheSwarm.cs), replicated: seconds since the cast (0 = off)
        public int BgBursts;                    // host: Blood Garden saplings of yours that burst into an orb (BloodGarden.cs; tests)
        public V2 HsPos;                        // ...the heart, following the cursor (replicated while on)
        public bool HsMastered;                 // host
        public int HsBeatCount, HsPulls;        // host: beats and enemy pulls this run (tests)
        public float HsHealed;                  // host: health the beats have healed this run (tests)
        public float BubT, BubR, BubCharge;      // Static Bubble (StaticBubble.cs), replicated: time left (0 = off), its size, its charge
        public float RushT, RushLen;           // ...Static Rush from its burst, replicated: time left, how long it was
        public float BubZapT;                   // host: until the next feed crackle
        public bool BubUp, BubMastered;          // host
        public int BubEaten, BubFed, BubBursts, BubFizzles, BubRushed;  // host: shots eaten, enemy touches, full bursts, smaller pops, Static Rushes given this run (tests)
        public float ApT, ApLinkT;            // Astral Projection (AstralProjection.cs), replicated: time left (0 = off); on a host, held up while a tether is on them
        public int ApHost;                     // ...the player the spirit rides (your own id: your body; replicated)
        public V2 ApPos;                       // ...the spirit (replicated)
        public float ApFireCd, ApSwapCd;       // host: until the next bolt, until the next switch
        public bool ApUp, ApMastered, ApParryWas;  // host (ApParryWas: the parry key was held last tick)
        public int ApBolts, ApSwaps;           // host: bolts and switches this run (tests)
        public float ApHealed;                 // host: HP healed this run (tests)
        public float PsT;                      // Possess (Possess.cs), replicated: time left (0 = off)
        public int PsEnemy;                    // ...the enemy you're in (replicated while PsT > 0)
        public V2 PsBody;                      // ...where your body stands as a statue (replicated while PsT > 0)
        public float PsFireCd, PsLinkCd;       // host: until the host's next attack, until the next Soul Siphon beam
        public bool PsUp;                      // host
        public int PsAttacks;                  // host: attacks made in a host this run (tests)
        public float PsHealed;                 // host: HP Soul Siphon healed this run (tests)
        public int PppPresses;                 // Pressure Point Press (PressurePointPress.cs), host: presses this run (tests)
        public int FsgCuts, FsgKills;          // Five Shadow Gong (FiveShadowGong.cs), host: cuts and kills this run (tests)
        public float SpT, SpAge, SpWind, SpAng;  // Spirit Avatar (SpiritAvatar.cs), replicated: time left (0 = off), seconds since the cast, the cleave (0 none, 0..1 wind-up, 1..2 sweep), its heading
        public float SpCastT = -1f, SpCd;      // host: the cleave's clock (-1 = none), its cooldown
        public int SpCleaves, SpSwallowed;     // host: cleaves and shots swallowed this run (tests)
        public bool SpMastered, SpUp;          // host (SpUp: it's out, so it bursts when SpT runs out)
        public readonly HashSet<int> SpHit = new HashSet<int>();  // host: enemies this cleave has struck
        public int RodArcs;                    // host: how many enemies each bolt arcs on to (2, 3 mastered)
        public byte HeliGuns;                  // Attack Helicopter: its guns (1, 2 mastered; 0 = not out), replicated (AttackHelicopter.cs)
        public int HeliTgt, HeliTgt2;          // Attack Helicopter: each gun's target's enemy id (0 = none), replicated
        public float HeliLock, HeliLock2, HeliCd, HeliCd2, HeliSpin;  // host: each gun's lock-on and next round, the barrels' spin-up
        public int HeliRounds;                 // host: rounds that hit (tests)
        public bool DogmaOn;                   // Dragon's Dogma: the dragon is out (replicated; DragonsDogma.cs)
        public V2 DogmaHead;                   // Dragon's Dogma: its head (replicated while it's out)
        public int DogmaTgt;                   // Dragon's Dogma: the enemy it's after (0 = none; replicated while it's out)
        public float DogmaAng, DogmaAge;       // host: its heading, seconds out
        public bool DogmaHealOn;               // host: mastered (each enemy devoured heals)
        public int DogmaEaten, DogmaBites;     // host: enemies devoured, big ones bitten (tests)
        public readonly System.Collections.Generic.List<V2> DogmaTrail = new System.Collections.Generic.List<V2>();  // every game: the points the head has passed (UpdateDogmaView)
        public V2 DogmaDisp;                   // every game: the head on screen
        public float DogmaSince, DogmaSink;    // every game: seconds since it came out; how far the body has drained back in
        public float DomeT;                    // Fortress: the dome's time left (replicated; Fortress.cs)
        public V2 DomePos;                     // Fortress: where the dome stands (replicated)
        public int EchoLeft;                   // Riot Repeater: balls still to fire on this trigger pull
        public float EchoT, EchoGap;
        // The Revolver (Revolver.cs). Replicated: the step (RevIdle, RevCharge, RevFan), the rounds loaded for
        // Fan the Hammer, the hammer (cocked, or the pull's time left), the fan's reload left and the Pistol Whip's cooldown left.
        public byte RevStep, RevCharge;
        public bool RevCocked = true;
        public float RevCockT, RevFanReload, RevWhipCd;
        public float RevHoldT;                   // host: how long Fire has been held (-1: wait for a release)
        public int RevFanLeft, RevFanCount;      // host: fan rounds still to go, and in this fan
        public float RevFanNext, RevFanAim, RevBotClick;  // host: until the next fan round; the fan's aim; a bot's next click
        public int GlUsed, GlShot;  // Grenade Launcher: rounds spent, shots fired (replicated; GrenadeLauncher.cs)
        public float GlReload, GlRainCd;  // Grenade Launcher: reload time left, until Danger Close is ready (replicated)
        public int SsMask, SsSide = Game.SsPerSide;  // Stonespear: the spears up (a bit a slot) and how many a side (replicated; Stonespear.cs)
        public float Cinder = Game.CinderMax;  // Wyvern Staff: the Cinder meter (replicated; WyvernStaff.cs)
        public float WyvSlamCd, WyvTick, WyvFoes;  // host: the Wyrm Slam cooling down, the breath's next tick, enemies in the gale (WyvernStaff.cs)
        public float RivetReadyAt;  // host: when the Rivet Gun's Rivet Fan is ready again, on the host clock (RivetGun.cs)
        public float BallLobReadyAt;  // host: when a ball weapon's Lob is ready again, on the host clock (BallLob.cs)
        public float BumbleCd;  // host: the Bumble Remote's Swarm Burst cooling down (BumbleRemote.cs)
        public float HoneyFill = Game.HoneyMax;  // Honeybee Staff: the honey meter (replicated; HoneybeeStaff.cs)
        public bool HoneyOn;                   // Honeybee Staff: spraying (replicated)
        public float HoneyWait, HoneyGlobT;    // host only: until the meter refills; until the next glob
        public bool HoneyHeld;                 // host only: Alt is held (a dry staff refills once it's let go)
        public bool BbBrace;                   // Bulwark Barrier: braced, the weapon-action key held (replicated: the slow, the wide guard, the look; BulwarkBarrier.cs)
        public float BbRam;                    // Bulwark Barrier: Ram soaked into the shield, 0-100 (replicated: the pips)
        public byte BbStored;                  // Bulwark Barrier: shots hanging in the shield's light, sent back by Repulse (replicated: the look)
        public byte HbStance;                  // Halberd: 0 Reaper, 1 Pike (replicated; Halberd.cs)
        public float HbSwitchCd, HbHookCd, HbWhirlCd;  // host: until the key changes stance again, and its Hook, Whirl, are ready again
        public byte HbMove;                    // host: the HbMove played last
        public int HbPlayed, HbHitSweep;       // host: moves so far; the cut that last struck somebody
        public bool BbHeld;                    // host: the weapon-action key is down (the Brace comes back up after a Repulse or a stun)
        public float BbMeleeT;                 // host: until a body leaning on the braced plate counts again (BulwarkMelee)
        public float BbLock, BbIdle, BbBlockT; // host: until the Brace can rise again, since it dropped (Ram drains after BbRamHold), until a block can sound again
        public float BbSwingT = 5f, BbSwingDur;  // host: since the last chain step and its length (the guard narrows while it plays)
        public float BbBlastT;                 // host: until Repulse, winding up, lands (0: none)
        public int FlStep;                     // Frost Lance: the chain's next step, 0-3 (host; FrostLance.cs)
        public float FlIdle;                   // Frost Lance: since the last step (host: FlComboReset starts the chain over)
        public bool FlRime;                    // Frost Lance: a perfect parry primed the Rime Counter (replicated: the glow)
        public float WinterfallReadyAt;        // Frost Lance: host: when it can be hurled again, on the host clock (Winterfall.cs)
        public float BlastTideCd;              // Blood Blast: Crimson Tide's cooldown (host; BloodBlast.cs)
        public byte BlastStep;                 // Blood Blast: the chain's last step, 1-5 (0: none yet; host; BloodBlast.cs)
        public byte WcStance;                  // Wind Clash: 0 Gust, 1 Whirl (replicated; WindClash.cs)
        public float WcDashCd, WcClapCd, WcSwitchCd;  // host: until Tailwind, Thunderclap and the key itself are ready again
        public byte WcMove;                    // host: the WcMove played last
        public int WcPlayed;                   // host: moves so far
        public int SsLock;                     // Stonespear: the enemy a volley is going at, 0 none (replicated: the lock ring)
        public float SsAge, SsCdT, SsWindT, SsVolleyT;  // host only: since the slam landed, until the next slam, the wind-up left, until the next volley spear
        public bool SsHad;                     // host only: spears were up last tick
        public V2 SsLockAt;                    // host only: where the volley was aimed
        public byte NunStance;                 // Nunchaku: 0 Storm, 1 Windmill (replicated: you walk slower, the wheels send shots back; Nunchaku.cs)
        public byte NunCode, NunCount;         // Nunchaku: the last step's code (stance * 8 + step) and a count of steps (replicated: your game moves you)
        public int NunSwats;                   // Nunchaku: shots deflected since the last volley, up to NunSwatCap (replicated: the pips)
        public float NunT = 99f, NunSwitchCd, NunRotorCd, NunFallCd;  // host only: since the last step, until the key switches again, until each way's move is ready
        public int NunVolley, NunVolleyK;      // host only: bolts of the volley still to go, and gone
        public float NunVolleyT;               // host only: until the next of them
        public readonly Dictionary<int, float> NunDiscHit = new Dictionary<int, float>();  // host only: each enemy a disc hit, and how long until it can again
        public float HamBatT, HamBatCd;        // Warhammer: Batter Up's wind-up still to go, and until the next (host; Warhammer.cs)
        public byte NodStance;                 // Nodachi: 0 Arashi (Storm), 1 Mamori (Guard) (replicated; Nodachi.cs)
        public byte NodStorm, NodGuard;        // Nodachi: each stance's place in its combo, the step the next press plays (replicated)
        public byte NodCode, NodCount;         // Nodachi: the last step's code (stance * 8 + step) and a count of steps (replicated: your game moves you)
        public float NodT = 99f, NodSwitchCd, NodEbbCd, NodSurgeCd;  // host only: since the last step, until the key switches again, until each way's move is ready
        public byte VgStance;                  // Vowguard: 0 Valor, 1 Sanctuary (replicated; Vowguard.cs)
        public byte VgAtV, VgAtS;              // Vowguard: each stance's place in its chain, the step the next press plays (replicated)
        public byte VgMoveId = (byte)VgMove.None, VgCount;  // Vowguard: the last step's move and a count of steps (replicated)
        public byte VgFaith;                   // Vowguard: Faith, 0-6, spent by finishers (replicated: the pips)
        public byte[] VgChain = VowguardMotion.DefaultPack;  // Vowguard: their chains (VowguardMotion.Pack), from the run's start on every machine
        public float VgT = 99f, VgDur, VgIdle, VgSwitchCd, VgBlockT;  // host only: the step's clock and length, since it ended, the key's and the block sound's cooldowns
        public float VgSlamCd, VgSnapCd;       // host only: until the switch's Slam, Snap, are ready again
        public readonly List<int> SsQueue = new List<int>();  // host only: the volley's slots still to go, in order
        public readonly List<int> ArcTags = new List<int>();  // Arc Lightning: the enemies tagged this draw, in order (replicated; ArcLightning.cs)
        public float ArcTagT, ArcIdleT, ForkCdT;  // host only: until the next tag, how long tags have sat with no draw, Forked Volley's cooldown
        public V2 ArcFrom;                     // host only: where the chain's next hop leaves from
        public readonly List<Game.ArcHit> ArcHits = new List<Game.ArcHit>();  // host only: chain and fork hits still to land
        public bool WasFiring, TapQueued;      // host: Fire last tick (a click is a new press); a click kept until it can be used (Revolver, Katana, ...)
        public float DrawT;                    // Mender's Bow: how long the current draw has been held (replicated; your own is local)
        public float BowRelease;               // Mender's Bow (host): a release waiting to fire, as its draw time; the shooter measures it
        public float BowShotDraw;              // Mender's Bow (host): the draw of the arrow being fired
        public bool BowFocus;                  // Mender's Bow (host): the release waiting to fire was timed in the Focus bar's zone (MendersBow.cs)
        public bool BowShotFocus;              // Mender's Bow (host): the arrow being fired is a Focus shot
        public float ScatterCd;                // host: the Mender's Bow's Scatter cools down for this long (MendersBow.cs)
        public bool Parrying;                  // holding the parry shield up (replicated)
        public float ParryHp = Game.ParryCapacity;  // damage the shield can still take (replicated)
        public float CounterT;                 // host: Counterstance fire-rate boost time left
        public float ParryBroken;              // seconds until a broken shield can be raised again (replicated)
        public float ParryHeld, ParryDown = 10f;  // host: how long it's been up / down
        public bool ParryPerfect;              // host: raised fresh, so the first moment reflects
        public float ParryBumpT;               // host: a melee hit on the shield counts once per bump
        public bool ParryActive => Parrying && ParryBroken <= 0f && !Downed && ApT <= 0f;  // (Astral Projection: the parry key switches teammate instead)
        public float BarrierHp, BarrierMax, AegisHp;  // damage the Barrier / Aegis can still soak (host)
        public bool BarrierReflect;                   // host: a mastered Barrier sends bullets back
        public V2 ShotsWas;                           // host: where they stood at the last tick's shots (Combat.Enters)
        public float BarrierFull, BarrierPower = 1f;  // host: how long this one lasts, its mastery power
        public bool BarrierBroke;                     // host: shattered this tick
        public float BarrierHeat;                     // how much of a full Payback the shots it stopped have heated it to, 0-1 (Barrier.cs; replicated)
        public float AegisReflectMult = 1f;           // host: a mastered Aegis reflects twice as hard
        public Dictionary<AbilityId, float> MasteryXp = new Dictionary<AbilityId, float>();  // ability mastery (Mastery.cs)
        public float BarrierFrac;                     // replicated BarrierHp / BarrierMax, for drawing
        public bool ShellOn;                   // Blood Shell is up (replicated; its wear is your health)
        public bool ShellMastered;  // host: a mastered shell erases bullets as it bursts
        public float ShellT, ShellPower = 1f;  // host: how long it has stood; mastery power
        public bool StandOn;                   // Last Stand: planted behind the barrier (replicated; its wear is your health)
        public float StandAim;                 // Last Stand (replicated): where the barrier faces; it turns slowly toward your aim
        public float StandT;                   // host: how long you have been planted
        public bool StandMastered;             // host: a mastered Last Stand takes 5% instead of 10%
        public float ShieldHp, ShieldT;        // Energy Ward
        public float GustT;                      // a Gust Gate's speed boost left (GustGate.cs); replicated, for the speed and the look
        public float GustCd;                     // host: time before another Gust Gate pass can boost
        public V2 GustLast; public bool GustSeen; // host: where this player stood at the last zone tick (and whether that was set), for Gust Gate's crossing test
        public float WardT, WardFrac, WardInvuln;  // Martyr's ward: going down while it lasts gets you straight back up (WardT replicated)
        public float CompanionCd;              // host: summoner companion timer

        public int Level = 1, PendingPicks, Rerolls = Game.StartingRerolls;
        public RelicId Relic = RelicId.None;   // the relic slot (Relics.cs, replicated)
        public float OverHp;                     // health past max from a health shrine: soaked by damage after shields, never decays, lost when downed (Shrines.cs, replicated)
        public ulong ShrinesUsed;                // the health shrines this player has used, a bit per shrine (Shrines.Bit; replicated and saved)
        public readonly byte[] Stash = new byte[Market.Count];  // Black Market buys not yet placed, by BuildKind (Market.cs, replicated)
        public readonly int[] Hand = new int[Expansion.HandMax];  // room cards held, Piece values, empty slots 0 at the end (Pieces.cs, replicated)
        public bool CardsDealt;  // host: this player has had the starting hand (Pieces.cs, not replicated)
        public int Vectors = Game.VectorStart;  // the one currency (Docs/OneCurrency.md): shops, services and building, no cap (ExpansionGame.cs, replicated)
        public int MapSpent;  // host: vectors this player spent on the map in play; half come back when it resets (MapReset.cs, saved, not on the wire)
        public readonly int[] Shelf = NewShelf();  // this player's shop: upgrade ids, the first Game.ShelfLen of them are live (replicated)
        public int ShelfSold;                  // bit per shelf slot: bought (replicated)
        public int ShelfLen;                   // cards on the shelf now (replicated; Game.MaxShelf at most)
        public int Restocks;                   // Add stock bought this visit (replicated; each costs more, no limit)
        static int[] NewShelf() { var a = new int[Game.MaxShelf]; for (int i = 0; i < a.Length; i++) a[i] = -1; return a; }
        public bool ShopDone;                  // clicked Done shopping (replicated)
        public bool ReviveToken;               // bought at the Bazaar: get back up once by yourself (replicated)
        public bool SecondWind;                // the Second Wind modifier: get back up once by yourself this boss cycle (replicated)
        public float TokenT;                   // host: how long you've been down with a token
        public float Xp;
        public int[] Offer;  // three upgrade ids while choosing, otherwise null
        public OfferKind Offering;   // what the current offer is (replicated; Docs/CardKinds.md step 3). The Offer* flags below read it
        public bool OfferLegendary => Offering == OfferKind.Legendary;  // the current offer is a boss reward
        public int PendingLegendary; // boss rewards still to pick (host keeps the queue below)
        public readonly List<EnemyType> LegendaryQueue = new List<EnemyType>();
        public int PendingMods;      // weapon mods still to pick (one per boss, after its legendary)
        public bool OfferMod => Offering == OfferKind.Mod;  // the current offer is the weapon mod list
        public int PendingCards;     // boss card picks still to make (Expanding arena, room cards on: one per boss, after its legendary; BossCards.cs)
        public bool OfferCards => Offering == OfferKind.BossCards || OfferWave;  // the current offer is a card pick (boss or wave): Offer holds BossCards codes, not upgrade ids
        public int WavePicks;        // how many of PendingCards are wave card picks (2 cards after each wave, taken after the boss's; Hand.cs)
        public bool OfferWave => Offering == OfferKind.WaveCards || OfferStart;  // the current card offer is a wave card pick (no reroll)
        public bool StartPick;       // host: the starting piece pick (one of two, the first build round) is still to make; it is one of PendingCards (Hand.cs)
        public bool OfferStart => Offering == OfferKind.StartCards;  // the current card offer is the starting piece pick (a wave pick too: no reroll; the picker rolls the cards in, HudPicker.cs)
        public int PendingMilestones;  // milestone picks still to take: one every 10 levels, and lucky ones from the Milestone Compass
        public bool OfferMilestone => Offering == OfferKind.Milestone;  // the current offer is from the milestone pool
        public int PrizePicks;       // challenge room prizes still to pick: rare or better (Challenges.cs)
        public bool OfferPrize => Offering == OfferKind.Prize;  // the current offer is a challenge room's prize
        public int StunShots;        // Stun Gun: bolts left while it's out (replicated; StunGun.cs)
        public float GuardCd;        // host: until the next Warden's Guard arrives
        public WeaponDef LobbyWeapon;  // the weapon picked in the lobby, kept while a Soldier Calling's weapon is in your hands (SoldierCallings.cs; every game)
        public bool SecondOut;         // replicated: a second-slot Calling's weapon is out (Swap weapon; SoldierCallings.cs)
        public float MountAim;         // replicated: where a Calling's shoulder mount points (SoldierCallings.cs)
        public byte MountSpin;         // replicated: the Shoulder Minigun's spin, 0-255
        public byte TetherTo;          // replicated: the player the Lifeline Tether's beam is on (0 none)
        public int CallingN;           // replicated (byte): shocks since the last full Defib charge; Siege shells towards Bombardment; the Railspike's spikes out; Breach and Clear's loaded slugs
        public float ChanceT;          // host: Second Chance's beam time on a downed ally; the Shoulder Minigun's non-stop fire (Bullet Storm)
        public float CallingCd, CallingT;  // host: until a fallen Calling spider comes back; the Calling capstone's timer (Callings.cs)
        public readonly EnemyType[] PactType = new EnemyType[2];  // host: Force Pact: the enemy type each pact slot holds (slot 1 is the mastered second thrall; ForcePact.cs)
        public readonly bool[] PactSet = new bool[2];
        public readonly float[] PactCd = new float[2];    // host: until the slot's thrall arrives
        public readonly V2[] PactAt = new V2[2];          // host: where a freshly bound thrall appears (it is bound where the enemy stood)
        public readonly bool[] PactBinding = new bool[2]; // host: the pact is still binding (PactAt), not respawning at your side
        public byte PactRez;         // replicated: how far along the soonest respawn is, 1..255 (0: none waiting; Game/ForcePactLook.cs)
        public float DroneCd, DroneBossCd, BomberCd;  // host: Hive Drones (next one back; next sting while hitting a boss) and Bomber Escort (QueenLoot.cs)
        public V2 LightPos, LightDisp;  // Searchlight: its pool (replicated), and where this screen draws it (Stun.cs)
        public bool RadiantOn;              // host: Radiant Orb: the ball is out of your hand (RadiantOrb.cs)
        public bool StaticOn;               // Static Shock: the cone is out (replicated; StaticShock.cs)
        public bool FtOn, FtBallOn;         // the Flamethrower and its variants: the stream is out; the ball is out (replicated; FlameStream.cs)
        public float FtLen, FtCool;  // ...the stream's length, until it relights after a ball (replicated)
        public V2 FtBallPos;                // ...where the ball is (replicated)
        public byte FtBall;                 // ...the ball's durability, 0-100 (replicated)
        public bool FtLive;                 // host: the stream weapon was in use this tick (TickFlameStream ran)
        public float FtHoldT, FtTapCd, FtBallDurF;  // host: Fire held so long, until a tap's wave can go again, the ball's durability unrounded
        public V2 FtBallVel;                // host: the ball's speed
        public V2[] FtChain;                // host: the stream's chain (each screen runs its own for the look)
        public readonly Dictionary<int, float> FtBallTouch = new Dictionary<int, float>();  // host: enemies the ball touched, until it can hurt each again
        public V2 FtBallDisp, FtBallDispVel;  // where this screen draws the ball
        public float OverchargeT;           // Overcharge from a Static Shock: time left (replicated)
        public byte TtDanceN;               // Twin Tessen: how many the Swallow Dance passes, 0 not dancing (replicated; TwinTessen.cs)
        public V2[] TtDance;                // ... where it began and where it goes past each of them (replicated while it's on)
        public int[] TtDanceOn;             // host: whom it passes there
        public float TtDanceT, TtDanceCd;   // host: how far into it; until it can go again (replicated)
        public float TtTailT;               // Tailwind from a Twin Tessen: time left (replicated; faster moving)
        public float CrSurgeT, CrSurgeMax;  // a Chakra Surge from Chakra Reserves: time left, and how long it was (replicated; ChakraReserves.cs)
        public byte TtBreeze;               // Twin Tessen: Breeze, 0-100 (replicated: the meter, a full bar sends the next Swallow Dance past two more)
        public float TtBreezeF;             // host: Breeze unrounded
        public byte HfMode, HfPhase, HfBpm = 60, HfBeats;  // Heart Flail: its move (Game.HfRest ...) and the part of it, beats a minute, beats so far (replicated; HeartFlail.cs)
        public float HfT, HfCd, HfZ;        // Heart Flail: time in the move, Open Heart's cooldown, how high the heart is (replicated)
        public int HfSide, HfHeld;          // Heart Flail: which way round it goes, +1 or -1; the enemy its chain has caught, 0 none (replicated)
        public V2 HfPos, HfVel;             // Heart Flail: where the heart is and how fast it goes (replicated)
        public float Armor;                 // ballistic armor from an Armor Drop's vest (0-ArmorCap): soaks damage, never regenerates, kept between waves (replicated; ArmorDrop.cs)
        public float ChitinHp;              // Hive Censer chitin: a barrier that wears off and takes hits first (replicated; HiveCenser.cs)
        public bool HiveOn;                 // Hive Censer: pouring (replicated)
        public V2 HivePour, HivePourDisp;   // ...where the insects come out (replicated), and where this screen draws it
        public float HivePourT, HiveCallT, HiveCallCd;  // host: the pour's stat clock; Hive Call's rush left and cooldown
        public V2 HiveCallAt;               // host: where Hive Call sends the swarms
        public float SupplyT;               // standing in an open Supply Drop: faster cooldowns, shooting and moving while > 0 (replicated; SupplyDrop.cs)
        public float ArcCd;                 // host: until the Arc Cannon can go again
        public V2 RadiantPos;               // host: ...and where it is
        public RunStats Run = new RunStats();
        public int ReviveBy;         // host: who is reviving this downed player (credited when it completes)
        public bool Ready;           // pressed Ready for the next wave (replicated by Msg.WaveReady; WaveReady.cs)
        public BreakStatus Break;    // what they're doing in the break (host-worked out, replicated by Msg.WaveReady; WaveReady.cs)
        public byte BreakUi;         // host: what their screen shows in the break (BreakUiBox, BreakUiBuild, BreakUiShop, BreakUiOut)
        public bool AutoReady = true;  // 'Auto-ready from now on': counts as ready as soon as their picks are done (replicated; the app sets it from the player's saved choice)
        public float LifestealPool;  // host: Royal Jelly heals at most 10 HP per second
        public readonly List<int> Taken = new List<int>();
        public Stats Stats = new Stats();
        // Which ability sits on the 2nd, 3rd and 4th slots (the player picks; host-authoritative, sent with the upgrades).
        public AbilityId[] CardAbilities = { AbilityId.None, AbilityId.None, AbilityId.None };
        public Dictionary<int, float> StatOverrides = new Dictionary<int, float>();  // dev menu: hand-edited stats (index into Game.StatFields)
        public bool DevGod;  // dev menu: takes no damage
        public PerkId[] Perks = Arena.Perks.Empty;  // the perks brought into the run (host; RiotGear.cs)
        public float RiotT;  // Riot Gear: seconds until the shield is back, 0 = ready (RiotGear.cs)
        public bool DeathsDoorUsed, FirstLightUsed;  // host: the once-a-run perks spent (BossPerks.cs; saved)
        public float HonourT;  // host: Point of Honour's damage after a perfect parry (BossPerks.cs)
        public int FlourishN;  // host: Flourish's hits in the current string (BossPerks2.cs)
        public float FlourishAt, StaticIdleT;  // host: Flourish's last hit (RunTime); Static Charge: seconds without firing (BossPerks2.cs)
        public readonly AbilitySlot[] Slots = { new AbilitySlot(), new AbilitySlot(), new AbilitySlot(), new AbilitySlot(), new AbilitySlot() };  // Upgrades.SlotCount
        public bool MetHeld;  // this machine only: your Meteor's key is down, at half speed (Meteor.cs)

        public float Speed => Def.Speed * Stats.SpeedMult * Game.MomentumMult(this) * Defs.KitSpeedMult(Kit) * (AdrenalineT > 0f ? Game.AdrenalineSpeed : 1f) * (OverchargeT > 0f ? Game.OverchargeMove : 1f) * (Game.Supplied(this) ? Game.SupplyMove : 1f) * Game.GustMult(GustT) * (DashT > 0f ? Game.HealDashSpeed : 1f) * (SwiftT > 0f ? Game.HolySwiftMult : 1f) * (CaltropT > 0f ? Game.CaltropSpeed : 1f) * (HarvestHold > 0f ? Game.HarvestSlow : 1f) * (RepelPull ? Game.RepelPullSelfSlow : 1f) * (MagGrab != 0 ? Game.MagSlow : 1f) * (NunStance == 1 ? Game.NunGuardSlow : 1f) * (NodStance == 1 && Weapon.Id == WeaponId.Nodachi ? Game.NodGuardSlow : 1f) * (VgStance == 1 && Weapon.Id == WeaponId.Vowguard ? Game.VgSanctSlow : 1f) * (JuggT > 0f ? Game.JuggSlow : 1f) * Game.ColSpeed(this) * Game.GolSpeed(this) * Game.SpSpeed(this) * Game.BoltSpeed(this) * Game.GlvSpeed(this) * Game.ExcSpeed(this) * Game.RodentSpeed(this) * Game.RavagerSpeed(this) * Game.BoilSpeedMult(this) * (TankT > 0f ? Game.TankSlow : 1f) * (Game.RocketOn(this) ? Game.RocketSlow : 1f) * (Game.FoamOn(this) ? Game.FoamSlow : 1f) * (TitheClock > 0f ? Game.TitheSlow : 1f) * (BbBrace ? Game.BraceSlow : 1f) * (ShardGuard ? Game.ShardGuardSlow : 1f) * (Game.EnergyDrinkOn(this) ? Game.EnergySpeed : 1f) * (PvpSlowT > 0f ? PvpSlowMult : 1f) * Game.FpSpeed(this) * Game.ApSpeed(this) * Game.SacSpeedOf(this) * Game.StaticRushSpeed(this) * Game.EyeSpeed(this) * (TtTailT > 0f ? Game.TtTailSpeed : 1f) * Game.CrMoveMult(this) * Game.OmSpeed(this) * Game.FfeSpeed(this) * (MetHeld ? Game.MeteorWalk : 1f);
        public float BarrierRadius => Game.BarrierRadius * Stats.BarrierRadiusMult;
        public float AuraRange => Game.AuraRange * Stats.AuraRangeMult;
    }

    public partial class Enemy
    {
        public int Id;
        public int GuardOf;     // host only: the placed room it guards, as its index in Expanded + 1 (0: none; BuffRooms.cs)
        public V2 KnockLeft;    // host only: a push still to travel, and how fast (Knock.cs)
        public float KnockSpeed, KnockFxAt = -10f;
        public bool Lured;  // host: a Decoy Dummy has it this tick: it runs there and holds its fire (DecoyDummy.cs)
        public float BarrierBumpAt = -10f;  // host: when (its T) it last bounced off a Barrier, or was in one, too heavy to hold (Barrier.cs)
        public float CoverTouchAt = -10f;   // host: when (its T) one too heavy to throw was last against a plate of Deployable Cover (DeployableCover.cs)
        public float WallGrabAt, WallFreeAt;  // host: when (hostClock) the hand of a Blood Wall throws it, and when one may go for it again (BloodWall.cs)
        public float FlameFreeAt;             // host: when (hostClock) a Flame Wall it's in may burn it again (FlameWall.cs)
        public int WallBy;                    // host: that wall's zone id, and the way it's thrown
        public V2 WallWay;
        public float BubFedAt = -10f;  // host: when it last fed a Static Bubble (its T; StaticBubble.cs)
        public int ImpactBy;    // host only: a Lance shove's owner id + 1 while it slides (0: none); fast enough, it hits what it meets (Lance.cs)
        public int ImpactLast = -1;  // host only: the enemy it last hit that way (each pair once)
        public V2 RoomAt;       // host only: its last spot inside a room of the map (KeepEnemiesInRooms, EnemyAI.cs)
        public bool HasRoomAt;
        public float LitT;      // host: seconds held in a Searchlight (below 0: just locked, resting) (Stun.cs)
        public EnemyType Type;
        public EnemyDef Def;
        public V2 Pos, Disp, Waypoint;
        public int DevSpawner;  // host only: the dev spawner that brought it in (Core/DevSpawners.cs), 0 none
        public int Home = -1;   // host only: the walled world's area it belongs to (Rooms.cs): a Gatekeeper room's mini-boss
        public V2 SpaceAt;         // host only: where it stood after the last enemy tick, and how long since something else moved it (a pull, a well, a shove: EnemySpacing.cs)
        public float PulledT;
        public bool Ferrying, FerryRun; // host only: this tick it may step on or off a floor that moves, and runs over it (Ferries.cs)
        public V2 SpaceV, SpreadV; // host only: this tick's steer away from enemies beside it, and round its player away from shooters beside it (EnemySpacing.cs)
        public float FarT;         // host only: how long it has been far from every player (Recycling.cs)
        public float Hp, MaxHp, Radius, Speed;
        public int Score;
        public float T, SpawnT, FireT, Ang, Strafe = 1f, RetargetT, Flash, T2;
        public float FlashHeat;  // every peer, drawing only: rises while it keeps getting hit, so a hit's white flash softens under sustained fire (Juice.cs HitFlashMix)
        public float Facing;    // direction it faces (shields, charges)
        public byte Phase;      // per-type state, e.g. charger wind-up / dash, boss shield
        public float PhaseT;
        public byte SeenPhase;  // every peer, drawing only: the Phase the swing look last saw, and how long ago it changed (Game.cs; Swordsman.cs)
        public float SeenT;
        public bool Elite;
        public bool HuntMiniBoss;  // a hunt map's miniboss (EnemyAI.cs: x HuntMiniBossSize), replicated so guests size it too
        public EnemyVariant Variant;  // a variant of its type that spawned in its place (EnemyVariants.cs; replicated)
        public byte Traits;           // an elite's traits (EliteTrait flags; Variety.cs; replicated)
        public int SquadId, SquadSlot;  // host: the squad it arrived with, and its place in it (Variety.cs)
        public float BubbleHp, BubbleMax, BubbleT;  // a bubble that soaks damage first: a Shielded elite's (host; drawn from BubbleFrac)
        public float BubbleFrac;      // replicated
        public float[] CellHp;        // host: a bubble's twelve cells, each holding a twelfth of its health; a hit wears down the cells on the side it came from (Variety.cs)
        public int Cells;             // replicated: bits 0-11 are the cells still up, bits 12-23 the ones worn down (drawn from Variety's look)
        public int CellsSeen;         // drawing only: the Cells this peer last saw, to flash the cells that changed
        public float[] CellHitT;      // drawing only: when each cell last took a hit
        public float[] CellDieT;      // drawing only: when each cell last broke
        public float BubbleBornT = -99f;  // drawing only: when this peer first saw the bubble go up (-98: seen without one, so the next bubble is new; -99: never seen without, so no growing in)
        public int LinkId;            // a Bound Wraith's partner (replicated, for the tether; ReaperFaction.cs); the player an iron ball is for (WardenBall.cs)
        public V2 BallVel;            // host: how an iron ball rolls (WardenBall.cs)
        public int MirrorCount;       // host: player shots that have hit it (Mirrored bounces every fourth)
        public float MarkT, MarkMult = 1f;  // Mark for Death (host); Marked is the replicated flag
        public float ChallengeT;            // replicated: seconds left of a Gauntlet's Challenge (Gauntlet.cs)
        public int ChallengeBy;             // replicated: who threw it
        public float PowerScale = 1f;       // host: a boss's extra health for a strong party (BuildPower.cs)
        public float ShootT, ShootRest, ShootWait;  // host: its turn to shoot, resting after one, and how long it's waited (Readability.cs)
        public bool Winding;                // about to fire a volley: it glows (replicated; Readability.cs)
        public V2 GasAt;                    // host: where a Gas Grenadier's winding-up lob will land, once locked (WardenFaction.cs)
        public bool GasLocked;              // host: GasAt is set for this wind-up
        public float FoamT;     // host: pressed against Hazard Foam just now (slowed; HazardFoam.cs)
        public float SlowT, SlowMult = 1f;  // the strongest slow and its time left (host; set with Game.Slow)
        public float SlowT2, SlowMult2 = 1f;  // the next-strongest slow, taken over when the strongest ends (Game.Slow)
        public float ImpTauntT; public int ImpTauntId;  // host: a Blood Ritual imp clawed it: it goes for that imp this long (BloodRitual.cs)
        public float WadeT, WadeMult = 1f;  // host: wading in a Bloodbath, for Heavy enemies and bosses, which the usual slow skips (Bloodbath.cs)
        public float BurnT, BurnDps;        // the Flamethrower's fire (host)
        public float BurnPool, PoolT;       // Incendiary Rounds: damage still to burn, and the time left to burn it in (host)
        public int BurnBy;
        public float BleedT, BleedDps;      // the shared bleed: claws, Sanguine Orb, the Needle Swarm, Vein Rush, Arterial Spray (host)
        public int BleedHits;               // the claw hits stacked on it, up to five (replicated, for the claw scars: Game/BearLooks.cs)
        public int BleedBy;
        public float CauterT;               // host: seconds before fire can cauterize it again (Cauterize.cs)
        public bool Burning, Chilled, Frozen, Bleeding;  // replicated, for drawing (Chilled = slowed but not frozen)
        public float WetT, WetArcCd;        // Tsunami: wet (slowed, and lightning arcs to it), and the pause before it can be arced again (host)
        public bool Wet;                    // replicated, for the drips (Game/TsunamiLook.cs)
        public float ChargedT, ChargePulseT;  // host: charged by lightning, and until a wet, charged one's next arc (Charged.cs)
        public int ChargedBy;
        public bool Charged;                // replicated, for the bolt icon and the arcs on its body
        public float BrittleT;              // host: Brittle (earth) seconds left: takes more damage; frozen, it shatters (Brittle.cs)
        public int BrittleBy;               // host: who made it brittle (the shatter is theirs)
        public bool Brittle;                // replicated, for the cracked-stone icon and the cracks on its body
        public float DazzleT;               // host: Dazzled (light) seconds left: its shots stray (Dazzled.cs)
        public bool Dazzled;                // replicated, for the sun icon and the glints round its head
        public float SteamCd;               // host: until it can turn to steam again (Steam.cs)
        public float IceSlowT, ChillGateT;  // host: slowed by ice (shown chilled, bosses too), and until steady ice can add a stack again (Chill.cs)
        public bool Slowed;                 // replicated: slowed by anything (Chill.cs ShowsSlowed; Chilled is ice only)
        public float WindCd, WindChillImmuneT;  // host: until wind can react with it again, and until wind can chill it again after a wind freeze (Wind.cs)
        public bool WasIced;                // host: frozen in real ice last tick (a freeze ending leaves it wet: Steam.cs)
        public float WetLeft, WetPeak;      // wet seconds left (replicated, in tenths) and the most seen since it began: the effect bar's fill (Game/EffectBar.cs)
        public byte FrostChill;             // Frost Lance: chill on it, 0-2 (3 freezes; replicated for the pips; FrostLance.cs)
        public float FrostChillT;           // host: until the chill wears off
        public float FrozenT;               // Glacial Tomb: can't move or shoot (host)
        public float IceT, IceMult = 1f;    // Blood Freeze: seconds left of its ice, and the damage multiplier while it lasts (host; BloodFreeze.cs)
        public int IceBy;                   // host: who froze it (its death while frozen heals them, FreezeKill)
        public float GraspT;                // Leech Tendrils: held, can't move or shoot (host)
        public int ReelBy;                  // host: Exsanguinate: the Hemomancer whose limb has hold of it (0: nobody; Exsanguinate.cs)
        public float ReelT, ReelHeal, ReelDmg;  // host: seconds since that cast, and what it drains
        public V2 ReelFrom;                 // host: where it was seized
        public float ReelPlace;             // host: its place round the caster (ExsPlace; 0: it can't be lifted)
        public bool ReelCap, ReelDrained;   // host: the cast was mastered (the drain slows it); it has been drained
        public float CageT;                 // host: held where it stands (can't move or shoot; tests pin enemies with it, PvP turns it into a stun)
        public float BoneMarkT;             // host: marked by a Bone Guard hit for this long (its skeletons go for it and hit it harder; BoneGuard.cs)
        public bool BoneMarked;             // replicated, for drawing the rune
        public float FsgSmokeT;              // host: in a Five Shadow Gong smoke cloud (it shoots slower; FiveShadowGong.cs)
        public float SmokeT;                 // host: jammed in a smoke cloud (no attacking; GrenadeLauncher.cs)
        public float DazeT, DazeImmuneT;    // host: dazed by a close-in hit (no attacking), and until it can be dazed again (Daze.cs)
        public float AirT, AirMax;          // replicated: thrown in the air by a heavy move, seconds left and in all (Launch.cs)
        public float AirFrom;               // how high it already was as it was thrown (drawing)
        public float LowT;                  // host: how long it's been pressed against a low wall, or on top of it (LowWalls.cs)
        public V2 LowDir;                   // host: the way it's climbing over one (zero: it isn't)
        public float AirRestT;              // host: just landed, can't be launched again yet
        public float StunT;                 // host: stunned (Daze.cs Stun): held like FrozenT, but shown as stars over its head, not ice
        public int PsBy;                    // host: the player possessing it (Possess.cs; 0: nobody): it follows them, has no AI and is no one's target
        public bool Dazed;                  // replicated, for the stars over its head
        public int CatMark;                 // host: the Sleepy Cat (zone id) whose meow marked it, 0 none (SleepyCat.cs)
        public float CatNapT;               // host: seconds left asleep after a Sleepy Cat's nap began (a Stun as long)
        public byte CatNap;                 // replicated: 0, 1 marked by a prowling cat, 2 + tenths left asleep (SleepyCat.cs)
        public float SigilT;                // replicated (in 1/60 s): a Grand Sigil's rune bind on it, seconds since the runes rose, 0 none (GrandSigil.cs)
        public float SigilImmuneT;          // host: until a Grand Sigil can bind it again
        public float DomainStored;          // replicated (whole points): hits taken while My Domain held it in stopped time, landing as it lets go (MyDomain.cs)
        public float RuinT;                 // Sigil of Ruin's mark (SigilOfRuin.cs), replicated in tenths: time left (0 = none)
        public float RuinStored;            // replicated (whole points): the share of its hits the mark has stored, bursting when it ends
        public float RuinShare;             // host: the share of each hit it stores (mastered: more)
        public int RuinBy;                  // host: the player who marked it
        public float DomainMult = 1f;       // host: what the stored hits are multiplied by when they land (MdRelease, mastered MdReleaseMastered)
        public int LastHitBy;
        public bool HeartKill;              // host: a Heartbeat wave killed it, so it drops a blood orb (Heartbeat.cs)
        public bool Dormant;                // replicated: asleep in an unseen room until it is seen or hit (DormantGroups.cs): no moving, shooting or counting for the wave
        public float WakeReach;             // host: asleep until a player is this close (a placed spawn's `SetSpawn.Wake`); 0 wakes with its room
        public int WakeGroup;               // host: the placed spawn it came from (they wake together)
        public bool Marked;
        public bool Risen;
        public float FrenzyT;   // host: a Shrieker's scream: 30% faster and set on you (Zombies.cs)
        public int GrabId;      // host: a Crawler holding this player (0: nobody)
        public float GrabHp;    //   and its health when it grabbed (25 damage since then frees you)      // host: a Zombie Infection zombie that got back up (no XP; won't rise again; Zombies.cs)
        public int TargetId, ParentId;
        public int CueSig = int.MinValue;  // host: the boss attack last announced with a sound
        public bool Spawning;  // replicated SpawnT > 0 on clients
        public BossFight Boss;      // a boss's fight (BossFight.cs; replicated by each boss's Sync), or null; one of these:
        public WardenState Warden { get { return Boss as WardenState; } set { Boss = value; } }        // Warden.cs
        public QueenState Queen { get { return Boss as QueenState; } set { Boss = value; } }           // the Hive Queen (Queen.cs)
        public SingState Sing { get { return Boss as SingState; } set { Boss = value; } }              // the Singularity (Singularity.cs)
        public HeraldState Herald { get { return Boss as HeraldState; } set { Boss = value; } }        // the Storm Herald (Herald.cs)
        public EclipseState Eclipse { get { return Boss as EclipseState; } set { Boss = value; } }     // Eclipse.cs
        public DevourState Devour { get { return Boss as DevourState; } set { Boss = value; } }        // the Devourer (Devourer.cs)
        public DuelState Duel { get { return Boss as DuelState; } set { Boss = value; } }              // the Duelist and the Court (Duelist.cs)
        public LichState Lich { get { return Boss as LichState; } set { Boss = value; } }              // Lich.cs
        public ColossusState Colossus { get { return Boss as ColossusState; } set { Boss = value; } }  // Colossus.cs
        public float ShedT;           // host: until the Air Cannon can knock another health orb out of it
        public int SweepMark;         // host: the last sweep in parts (`Swing.Sweep`) that hit it (once a sweep)
        public float ShieldHp, ShieldMax;  // host: a Shielder's shield, worn down by blocked hits and time (its Phase shows the cracks)
        public byte FpBrands;                // Forbidden Path's Blood Brands on it, up to Game.FpBrandMax (replicated; ForbiddenPath.cs)
        public float FpBrandT;               // host: the brands fade when this runs out
        public byte BlastStacks;             // Blood Blast stacks on it, up to Game.BlastStackMax: its blood heals BlastOwner when it dies (replicated, with the owner; BloodBlast.cs)
        public int BlastOwner, BlastPress;   // the player whose stacks they are (replicated); host: the last press that stacked it
        public int BleedStacks;              // bleed stacks on it from any source, up to five (KitWeapons.cs); a Needle Swarm cut that fills them bursts it (NeedleSwarm.cs NeedleBleed); replicated, drawn as drops
        public float Suppress;               // host: the Riot Repeater's suppression, 0 to SuppressMax (slows its shooting)
        public bool Suppressed;              // replicated, for drawing
        public float PoisonT, PoisonDps;     // host: Senbon Seekers' poison (stacking)
        public int NeedlesIn;                // Acupuncture Needles stuck in it (replicated, drawn; AcupunctureNeedles.cs)
        public float NeedleT;                // host: until they fall out
        public int NeedleBy;                 // host: whose they are
        public int PoisonBy;
        public bool Poisoned;                // replicated, for drawing
        public float VenomT, VenomDps, VenomReach, VenomFalloff;  // host: Poison Dart's venom, and how it spreads when this dies (PoisonDart.cs)
        public int VenomBy, VenomJumps;
        public bool Venomed;                 // replicated, for drawing
        public int SeededBy;                 // host: a Sprite Staff seed is stuck in it (killing it frees a sprite)
        public float SeededT;
    }

    public class Bullet
    {
        public int Id;
        public Sfx? SoundOverride;  // host: the sound it was spawned with when that isn't its kind's or weapon's own (an ability's shotSfx); sent in Msg.Spawn
        public byte Kind;
        public V2 Pos, Vel;
        public V2 Prev;           // host only: where it was before this tick's move (Combat.Enters), once HasPrev
        public bool HasPrev;
        public V2 From;           // where whoever fired it stood: from right behind a low wall it goes over (LowWalls.cs)
        public float AngVel, Life, Radius, Dmg;
        public float Life0;       // its lifetime when fired (for drawing it aging: the Flamethrower's flames)
        public float Charge;      // replicated: a Fireball, Waterball or Earthball's charge, 0 a tap to 1 full (its size: BallCharge.cs)
        public int Owner, Pierce, LastHit;
        public int PrevHit;       // host: the enemy hit before LastHit, so a piercing shot inside two overlapping enemies doesn't hit them by turns
        public List<int> Within;  // host: everyone a piercing shot has hit and not left yet (null until it pierces one): it hits each once as it passes, however many overlap
        public int Shooter;       // host only: the enemy that fired it, when known (0: not known); the Juggernaut Suit's flak goes back at it
        public bool FromWeapon;   // host only: fired by the player's gun (for accuracy)
        public bool Siphon;       // host only: a possessed enemy's shot: half its damage heals an ally (Possess.cs)
        public bool WeaponDmg;    // host only: its hits are the weapon's in the session recording (FromWeapon, or launched later by it: Ice Shards, hammer throws)
        public float Splash;      // host only: explosion radius on impact
        public int Beaten;        // host only: the players a Defib Cannon beat has reached, a bit each (DefibCannon.cs)
        public byte CallShot;     // host only: a Soldier Calling weapon's shot, its CallingId (stuns, shoves, bursts: SoldierCallings.cs)
        public bool Full;         // a full-charge Defib shock or Railspike (SoldierCallings.cs; sent in Msg.Spawn, protocol 599)
        public bool Nails;        // host only: a Railspike's spike that stays in who it hits (Railspike.cs)
        public int Hellfire;      // host only: a Calling demon's fireball with this many Hellfire cards: its burst leaves the ground burning (Callings.cs)
        public V2 FallOrigin;     // host only: a Double Barrel pellet: where it left the gun, for its damage falling off with distance (DoubleBarrel.cs)
        public bool PointBlank;   // host only: a Scattergun pellet (double damage and a shove up close)
        public bool Slam;         // host only: one of Slamfire's sixth blast (Scattergun.cs)
        public ShotLook Look;     // its shape: a dart (aimed), a crescent (curving) or round (sent with its spawn; Readability.cs)
        public Bullet Sent;       // host only: its entry in the spawn message still to go out (so its Look can be set after)
        public byte Stitch;       // host only: a round of the Burst SMG's third burst, 2 its last (BurstSmg.cs)
        public bool Grazed;       // host only: it already skimmed past a player (each shot grazes once; Graze.cs)
        public bool Suppressive;  // host only: a Riot Repeater ball, which slows how fast what it hits shoots
        public int Skips;         // host only: a Flak Cannon shell: how often it still skips after this burst (FlakCannon.cs)
        public float SkipStep, SkipShove;  // host only: ...how far apart, and how far each burst shoves (px)
        public bool SkipHit;      // host only: ...it has already counted as a hit
        public HashSet<int> Struck;  // host only: a Riot Repeater ball: whom it has hit, bounces and all (RiotRepeater.cs); a Defib Cannon beat's too (DefibCannon.cs)
        public bool Medicine;     // host only: an Acupuncture Needle: sticks in an enemy or a hurt teammate (AcupunctureNeedles.cs)
        public bool ShadowKunai;  // host only: a shadow kunai, which leaves a mark where it lands to blink to
        public bool Gilt;         // one of ours that has been through a Torii Gate: harder, and drawn gold (each screen works it out: ToriiGate.cs)
        public bool Pins;         // host only: a mastered Ballista bolt pins what it passes (Ballista.cs)
        public bool Bolts;        // host only: a piercing shot whose hits fling Ricochet's bounce bolts instead of it bouncing (Combat.cs)
        public bool FanRound;     // host only: a Revolver's Fan the Hammer round (harder on stunned enemies: Revolver.cs)
        public bool Breath;       // host only: a Double Barrel's dragon's breath pellet, which burns (DoubleBarrel.cs)
        public bool TwinRound;    // host only: a Twin Rifle round, whose hits load its Blowback (TwinBlowback.cs)
        public bool Crossfire;    // host only: a locked Twin Rifle Auto round, harder near Cross (where the streams meet)
        public V2 Cross;
        public float HealAlly;    // host only: heals an ally it passes through
        public int Burst;         // host only: mortar bombs burst into this many bullets when they land
        public float Course, FlySpeed;  // host only: a Sprite Staff sprite's heading under its flutter, and its cruising speed (SteerFirefly, SpriteStaff.cs)
        public int Hops;          // host only: a Sprite Staff firefly hops to this many more unseeded enemies when it lands (KitWeapons.cs)
        public int Chain;         // host only: lightning jumps to this many more enemies
        public int Shock;         // host only: electrifies the enemy it hits, which arcs to this many others round it (the Storm Hammer)
        public float SlowAmt;     // host only: frost slows enemies hit
        public float Ignite;      // host only: sets enemies hit burning for this much a second (Flamethrower)
        public float IgniteBonus; // host only: and this much longer than FlameBurnTime (Wildfire)
        public bool FromBoss;     // fired by a boss (only these wear blockers down; drawn with a dark core)
        public float Homing;      // Homing Rounds: turn rate toward the nearest enemy (host corrects clients)
        public int Bounces;       // host only: Ricochet bounces left
        public byte WallHops;     // host only: times it has bounced off a wall (the Wall Bounce relic, Relics.cs)
        public int Frags;         // host only: on hit, throws this many fragments (Frost Lance, Railgun, Fireball)
        public byte FragKind;
        public float FragDmg, FragSpeed, FragLife, FragSplash;
        public bool FragSideways; // fragments fly out to the sides (shatter, shrapnel) rather than all around (bomblets)
        public byte GlSkip;       // host only: a Grenade Launcher's skipping grenade: 1, and one more for each touch so far (TickGlSkips: GrenadeLauncher.cs; Splash is its owner's area multiplier)
        public Dictionary<int, float> SkipHurt;  // host only: ... what its touches have done to each enemy so far
        public bool GlNade;       // host only: a Grenade gadget's (it bursts with GlBlast: GrenadeLauncher.cs)
        public bool Incendiary;   // host only: an Incendiary gadget's bottle: it lands as burning ground (IncendiaryBurst: Gadgets.cs; Dmg is its damage multiplier)
        public bool Bomblet;      // host only: a lobbed bomblet: it pops where it lands (Burst marks it as landing)
        public bool Pulled;       // host only: bent by a gravity well (so the host sends its course)
        public bool StunBack;     // host only: a Warden's stun shot sent back by a perfect parry (stuns the Warden)
        public bool Tossed;       // host only: a Katana caltrop still in the air: it flies over enemies and lies where it lands (Katana.cs)
        public EnemyType? Source; // host only: the enemy that fired it (for the session record)
        public int ShooterId;     // host only: the id of the enemy that fired it (0: not known); Lightning Rod calls its bolt on it
        public V2 ShooterPos;     // host only: where that enemy stood when it fired (the bolt still lands there if it has died)
        public HashSet<int> Gusted; // host only: a Focus arrow: the enemies its wind has shoved (MendersBow.cs)
        public bool Senbon, SbHome;  // host only: a Senbon Seekers needle (SteerSenbon, poisons on a hit), flying back into the ring
        public float SbAge;       // host only: how long the needle (or paper crane) has steered (it turns harder)
        public bool Crane;        // host only: a Hundred Paper Cranes crane homing on HomeOn (SteerCrane; HundredPaperCranes.cs)
        public int HomeOn;        // host only: a Stonespear volley spear's or Runic Array blade's enemy it curves in on (SteerSpear; Pulled sends its course)
        public bool ArrayBlade;   // host only: a Runic Array blade curving in on HomeOn (SteerArrayBlade, RunicArray.cs)
    }

    /// A health pickup dropped by a dead enemy.
    public class Orb
    {
        public int Id;
        public int Owner;       // the player this copy is for (an enemy's or a crate's orb, Combat.cs SpawnOrbEach); 0: anyone's
        public bool Big, Tiny;  // Tiny: knocked loose by the Air Cannon
        public bool Blood;      // a blood orb: a Hemomancer's kill dropped it, for that Hemomancer only (Owner; Combat.cs DropBloodOrb)
        public bool Med;        // a medic orb: a Field Hospital's or a Supply Drop's
        public int Supply;      // host: the Supply Drop or Armor Drop zone that threw it (SupplyDrop.cs, ArmorDrop.cs; 0: none)
        public bool Vest;       // an Armor Drop's ballistic vest (ArmorDrop.cs): heals nothing, lies still, gives armor
        public int Hosp;        // host: the Field Hospital zone it lies in (FieldHospital.cs; 0: none): it only drifts to players inside
        public float MedHeal;   // host: what it heals
        public V2 Pos, Disp;
        public float Life;

        public float Radius => Vest ? Game.ArmorVestR : Big ? 11f : Med ? 8f : Blood ? 7f : Tiny ? 4f : 6f;
        public float Boost = 1f; // host: heals this much more (Undertow Pump's tiny orbs)
        public float Heal => Vest ? 0f : (Med ? MedHeal : Blood ? Game.BloodOrbHeal : Big ? Game.BigOrbHeal : Tiny ? Game.TinyOrbHeal : Game.OrbHeal) * Boost;
    }

    /// An area on the ground: Flame Wall, Blizzard, smoke, pools, wards, a meteor's warning and the like (ZoneKind).
    public class Zone
    {
        public int Id, Owner;
        public int RainStep;        // host: Danger Close's rounds up, then down, so far (GrenadeLauncher.cs)
        public bool Landed;         // host: a Proximity Shell or Gas Grenade has come down (its landing sound sent; TankAlts.cs)
        public ZoneKind Kind;
        public V2 Pos;
        public float Radius, T, Duration;
        public float DmgMult = 1f;  // host: owner's damage multiplier when cast
        public float HealMult = 1f; // host: the casting ability's mastery
        public float ExtraSlow;     // host: a mastered Blood Wall, Flame Wall or Smoke Bomb slows whoever it catches by this
        public int WallOpen;        // where a Blood Wall or Flame Wall can stand, a bit a piece (every game works it out: WallOpenAt, FlameOpenAt)
        public float ExtraRevive;   // host: mastered Healing Rain revives downed allies inside this much faster (1 = twice as fast)
        public bool Follow;         // host: mastered Soul Lantern moves with its owner
        public float DamageCut;     // host: allies inside take less damage (the Ninja's smoke)
        public bool Embers;         // host: a mastered Meteor leaves burning ground
        public bool Held;           // replicated: a Meteor still held over its caster's cursor (Meteor.cs)
        public float HeldT;         // host: for so long
        public float Aim;           // replicated: a Lumen Ward's cone points this way (follows its owner's aim) (radians; Pos is its apex, Radius its length); a Vein Trail: 1 when it will burst
        public bool Freezes;        // host: a mastered Lumen Ward freezes enemies outside its light (not bosses)
        public bool Consecrates;    // host: Hallowed Blade blesses the ground where it lands
        public float BlockHp;       // host: damage it can still soak (blocking zones)
        public float GuardFrac;     // replicated BlockHp fraction, for drawing (a Spirit Ward's soak)
        public bool Congealed;      // host: a Blood Pool that has set (GoreMortar.cs)
        public bool Bursts;         // host: a mastered Vein Rush trail that hasn't burst yet (VeinRush.cs)
        public float Soak, SoakMax, Soaked;  // host: a Spirit Ward's damage left to take for allies, its most, and what it has taken (SpiritWard.cs)
        public float TickT, HealBack;        // host: a Bloodbath's (a mastered Blood Totem's) time toward its next bleed (drain) tick, and the share of it that heals its owner (Bloodbath.cs)
        public byte[] Bones;        // replicated, a Bone Phalanx: each skeleton's health as a fraction of 255 (0 = broken); its length is how many (BonePhalanx.cs)
        public float Marched;       // replicated, a Bone Phalanx or a Stampede: px the line has walked from the gate; a Meteor: how far it has grown (0 to 1)
        public float[] BoneHp, SpearT;  // host, a Bone Phalanx: each skeleton's health and time to its next spear
        public float BoneMax;       // host, a Bone Phalanx: a skeleton's full health
        public V2 Origin;           // host, a Stampede: where its gate opened
        public float Heading;       // host, a Stampede: the way it charges out (Aim flips to face back on the return)
        public int Leg = -1;        // host, a Stampede: which charge it is on (0 out, 1 back)
        public float Bonk;          // host, a Decoy Dummy: what it deals swinging back at whoever hit it (DecoyDummy.cs)
        public HashSet<int> Passed;  // host, a Torii Gate: the players who have walked through it (ToriiGate.cs)
        public HashSet<int> Trampled, Slammed;  // host, a Stampede: enemy ids already hurt, and already slammed, on this charge
        public Dictionary<int, float> HitAt;  // host, a Mammoth Fall: when (its age) it last trampled each enemy (MammothFall.cs)
        public float Spool, GunCd; public int Side; public bool Quiet, Cap;  // host, a Deployable Turret (Cap also a mastered Blood Totem): Quiet folded away with no blast, Cap mastered; how far the barrels have spun up (0-1), time to its next round, which barrel fires next (DeployableTurret.cs)
        public V2 Origin2;          // replicated, a Tidal Tusker: where its second (mastered) stream ends; Origin the first's (TidalTusker.cs)
        public V2 OwnerAt;          // host, a Tidal Tusker: where its owner was last tick (the way they walk)
        public int Rider, BoltsLeft;  // replicated, a Ballista: who rides it (0 = nobody), bolts left (Ballista.cs); a Med Pylon: the teammate its laser heals (0 none; MedPylon.cs)
        public float BaReloadT;      // host, a Ballista: seconds between bolts (Windlass shortens it)
        public ZoneDef Def => Kits.Get(Kind);
    }

    /// A friendly unit: turrets, summoner companions and summoned creatures.
    public class Minion
    {
        public int Id, Owner;
        public MinionKind Kind;
        public V2 Pos, Disp;
        public float Aim;
        public float T = -1f, Duration;  // seconds left; -1 = a companion that stays
        public float Cd, Ang, HealRate;
        public V2 ShotsWas;              // host: where it stood at the last tick's shots (Combat.Enters)
        public float BlockHp, StaggerT;  // host: damage it can still soak; a staggered companion doesn't block
        public float GuardFrac = 1f;     // replicated: 0 while staggered or broken
        public bool Companion;
        public float Scale = 1f;         // replicated: Treant Rod's treant grows with extra projectiles
        public float Power = 1f;         // host: mastery of the ability that summoned it
        public float Hp, MaxHp, HurtT;   // host: a Warden's Guard's or thrall's health, and its contact-damage cooldown
        public bool Mastered;            // host: summoned by a mastered ability (Phoenix)
        public byte Pact = 255;          // replicated: the EnemyType a Thrall was; PactSlot (host) is its Force Pact slot
        public int PactSlot;
        public float Hold;               // host: Legion's pack circles its owner this many seconds before it is let loose
        public int Stacks;               // replicated: Alpha Call's Blood Scent stacks, 0 when not in it (2..5); a Honeybee Staff bee: 1 golden; a turret: which side of you it trots on (1, 2; 0 it stands); a thrown scythe: 0 dusk's, 1 dawn's
        public bool NoFrenzy;            // host: Legion's pack, which doesn't frenzy (the frenzy is for your other minions)
        public MinionDef Def => Kits.Get(Kind);
        public bool Sent;                // host: an Imp Caller imp sent out at something
        public bool Returning;           // host: one flying back to you (Apiary bees, soul imps, wyverns; Sent is still on)
        public int GoalEnemy;            // host: what it was sent at (0: just the point Goal)
        public V2 Goal, From;            // (From: where a thrown scythe left)
        public float SentT;              // host: how long it has been out
        public int Stings;               // host: a Hive Drone's stings left on this sortie (QueenLoot.cs)
        public int LinkTo;               // replicated: the player a Soul Lantern is linked to (SoulLantern.cs)
        public int Seat;                 // host: an Imp Caller imp's place behind you, from 1 (0: none yet) (ImpCaller.cs)
        public float Launch;             // host: a Bat Swarm bat circles its owner this long before it dives (BatSwarm in BatSwarm.cs)
        public int BiteN;                // host: a Bat Swarm bat's bites so far (every other one shows a slash)
        public int Head;                 // host: a Hydra's next head to spit (Hydra.cs)
        public V2 Vel;                   // host: a World Tree butterfly's velocity (WorldTree.cs)
        public float Wind;               // replicated: a Titan's slam, 0 at rest and 0..1 over its wind-up and follow-through (Titan.cs); a bee: 0..1 hatching, 1 flying, 1..2 bouncing off honey (HoneybeeStaff.cs)
        public float SlamT = -1f;        // host: a Titan's time into its slam, -1 when not slamming
        public bool Stood, SlamHit;      // host: a Titan has finished rising; its slam has landed
        public System.Collections.Generic.HashSet<int> Burrowed;  // host: the enemies a Burrower has already bitten (Earthquake.cs)
        public bool Capstone;            // host: a Burrower from a mastered Earthquake (freezes what it bites)
        public float SeedCd;             // host: a Treant Rod Treant's time to its next seed (TreantRod.cs)
        public int Alpha;                // host: a Bone Colossus's Skeleton Guards fused into it, 0 a normal minion (BoneGuard.cs)
        public float Ring;               // host: a Twin Scythe's circle round its owner, signed by which way it spins (ReaperLoot.cs)
        public float Feast, FeastT;      // host: a Calling demon's Soul Feast bonus and the time before it fades (Callings.cs)
        public int CrySlot, CryN, CryBullet;  // host, a Clot Crystal: its place round its owner of CryN, and the bullet it is going for (0: none) (ClotCrystals.cs)
        public float CryT;                // host, a Clot Crystal: time in its state (Stacks)
        public V2 CryFrom, CryTo;          // host, a Clot Crystal: where a jerk (or the melt) starts, and where the jerk ends
    }

    public class Effect
    {
        public FxKind Kind;
        public V2 Pos, Pos2;  // Pos2: the far end of a lightning bolt
        public Rgba Color;
        public float Radius, T, Dur;
        public bool Juiced;  // the screen's visual effects have seen it (Game/Juice.cs); never sent
        public bool Heard;   // its sound has played on this machine (Game/ArcLockSoundBank.cs); never sent
    }

    public struct PlayerInput
    {
        public V2 Move;       // desired direction, length <= 1
        public V2 AimAt;      // point in arena coordinates
        public bool Fire;
        public bool Ability;  // held states; Game detects the presses
        public bool AbilityQ;
        public bool AbilityE;
        public bool AbilityShift;
        public bool Ultimate;
        public bool Parry;     // held: raise the parry shield toward the cursor
        public bool Dodge;         // pressed: dodge (Ctrl or a double tap of a movement key; Dodge.cs); this machine only
        public bool DodgeHeld;     // held: the key that started the dodge is still down (keep holding to sprint; Dodge.cs); this machine only
        public bool SwapWeapon;    // pressed: a second-slot Calling's Swap weapon key (SoldierCallings.cs); this machine only
        public bool WeaponAction;  // held: your weapon's secondary (Dragon Fang blink, Twin Blades lunge, Shuriken recall, Bo Staff stance, Kusarigama Dragnet); this machine only
    }
}
