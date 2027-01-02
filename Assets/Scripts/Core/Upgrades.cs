using System;
using System.Linq;
using System.Collections.Generic;

namespace Arena
{
    /// How rare a card is. What it changes is its CardKind, where it comes from its CardSource (Docs/CardKinds.md).
    public enum Rarity : byte { Common, Uncommon, Rare, VeryRare, Legendary }

    /// What a card changes (Docs/CardKinds.md): a player upgrade changes numbers or abilities (damage, fire rate, HP,
    /// cooldowns, ability cards); a weapon mod changes how the weapon works (homing, multishot, ricochet, pierce, ...).
    public enum CardKind : byte { Player, WeaponMod }

    /// Where a card may come from (UpgradeDef.From; Upgrades.Sources gives the default). Every offer names its source.
    [Flags]
    public enum CardSource : byte
    {
        None = 0,
        LevelUp = 1,     // a level-up offer (and First Light's)
        Shop = 2,        // the Shop's shelf (its legendary slot too)
        ArmsDealer = 4,  // the Arms Dealer's wares
        Chest = 8,       // upgrade, legendary and Generic chests
        Boss = 16,       // a beaten boss's pick
        Milestone = 32,  // the milestone pick
        Prize = 64,      // a challenge room's prize
    }

    /// How a card is shown (colour, tag, list groups): its rarity, but a weapon mod below legendary and a milestone card
    /// have their own look. In this order: lists show the last first.
    public enum CardLook : byte { Common, Uncommon, Rare, VeryRare, Legendary, WeaponMod, Milestone }

    public enum AbilityId : byte
    {
        // In name order, one per line: Tools/Ids/ids.py (CI checks it; --fix sorts). Numbers follow from the order.
        Adrenaline,
        AegisStandard,  // the Tank Knight's fourth ultimate (KnightBanners.cs), key 3 of the lobby's Ultimate row
        Aeroaegis,
        Airstrike,
        AlphaCall,
        ArcaneTether,
        ArmorDrop,  // the Tank Soldier's fourth ultimate (ArmorDrop.cs), key 3 of the lobby's Ultimate row
        ArterialSpray,
        AstralProjection,  // the Healer Ninja's second ultimate (AstralProjection.cs), key 1 of the lobby's Ultimate row
        AttackHelicopter,  // the DPS Soldier's second ultimate (AttackHelicopter.cs), picked on the lobby's Ultimate row
        Ballista,  // the DPS Knight's third ultimate (Ballista.cs), key 2 of the lobby's Ultimate row
        BambooGrove,  // the Tank Ninja's 4th choice (BambooGrove.cs), the lobby's 4th choice
        Barrier,
        Bastion,
        BatSwarm,
        BladedDive,
        BladeFan,
        Blink,
        Blizzard,
        Bloodbath,  // the Tank Hemomancer's second ultimate (Bloodbath.cs), picked with LobbyEntry.Ult
        BloodBoil,  // the DPS Hemomancer's third ultimate (BloodBoil.cs), key 2 of the lobby's Ultimate row
        BloodDebt,
        BloodFreeze,
        BloodGarden,  // the Healer Hemomancer's fourth ultimate (BloodGarden.cs), key 3 of the lobby's Ultimate row
        BloodGift,
        BloodGolem,  // the Tank Hemomancer's third ultimate (BloodGolem.cs), key 2 of the lobby's Ultimate row
        BloodRavager,  // the DPS Hemomancer's second ultimate (BloodRavager.cs), key 1 of the lobby's Ultimate row
        BloodRitual,  // the Tank Hemomancer's fourth ultimate (BloodRitual.cs), key 3 of the lobby's Ultimate row
        BloodShell,
        BloodTotem,  // the Tank Hemomancer's 4th choice (BloodTotem.cs), the lobby's 4th choice
        BloodWall,
        BlossomStorm,
        BonePhalanx,  // the Tank Summoner's second ultimate (BonePhalanx.cs), picked on the lobby's Ultimate row
        BonePrison,  // the Lich's legendary: a 2nd, 3rd or 4th ability (LichLoot.cs)
        Breach,  // the Engineer's ultimate (Engineer.cs)
        BroodQueen,  // the DPS Summoner's fourth ultimate (BroodQueen.cs), key 3 of the lobby's Ultimate row
        Bulldoze,
        BulletRain,
        CaltropRun,  // Caltrop Run (CaltropRun.cs) took Caught Steel's place (and number)
        CannonCall,  // the DPS Knight's 4th choice (CannonCall.cs), the lobby's 4th choice
        CavalryCall,
        CeremonialArmor,
        ChakraReserves,  // the Healer Ninja's 4th choice (ChakraReserves.cs), the lobby's 4th choice
        ChaliceOfLife,  // the Healer Knight's fourth ultimate (ChaliceOfLife.cs), key 3 of the lobby's Ultimate row
        Claymore,  // Claymore (Claymore.cs) took Mark for Death's place (and number); Poison Dart (PoisonDart.cs) took Dash's place (and number); Medkit (Medkit.cs) took Soul Link's place (and number); Adrenaline (Adrenaline.cs) took Haven's; Airstrike (Airstrike.cs) the Cluster Grenade's
        ClotCrystals,  // the Healer Hemomancer's 4th choice (ClotCrystals.cs), the lobby's 4th choice
        ConduitWeb,  // the Healer Elementalist's fourth ultimate (ConduitWeb.cs), key 3 of the lobby's Ultimate row
        Consecrate,
        CrimsonHarvest,
        DeathLotus,
        DecoyDummy,  // the Healer Soldier's 4th choice (DecoyDummy.cs), the lobby's 4th choice
        DeployableCover,  // the Tank Soldier's 4th choice (DeployableCover.cs), the lobby's 4th choice
        DeployableTurret,  // the DPS Soldier's 4th choice (DeployableTurret.cs), the lobby's 4th choice
        DragonsDogma,  // the Tank Ninja's second ultimate (DragonsDogma.cs), picked on the lobby's Ultimate row
        DragPylon,  // the Engineer's 1st ability (Engineer.cs)
        Drawbridge,
        Earthquake,
        Excalibur,  // the DPS Knight's fourth ultimate (Excalibur.cs), key 3 of the lobby's Ultimate row
        Exsanguinate,
        EyeOfCalm,  // the Healer Elementalist's third ultimate (EyeOfCalm.cs), key 2 of the lobby's Ultimate row
        FieldHospital,  // the Healer Soldier's second ultimate (FieldHospital.cs), picked on the lobby's Ultimate row
        FiveShadowGong,  // the Tank Ninja's fourth ultimate (FiveShadowGong.cs), key 3 of the lobby's Ultimate row
        FlameWall,
        FlashFire,  // the DPS Elementalist's third ultimate (FlashFire.cs), key 2 of the lobby's Ultimate row
        Flood,  // the Tank Elementalist's 4th choice (Flood.cs), the lobby's 4th choice
        ForbiddenPath,  // the DPS Ninja's second ultimate (ForbiddenPath.cs), key 1 of the lobby's Ultimate row
        ForcePact,
        Fortress,  // Ultimates (F): one per role and class
        FrostNova,
        GaleWall,  // the Elementalist DPS's 4th choice (GaleWall.cs), the lobby's 4th choice
        Gauntlet,
        GlacialTomb,
        GolemWall,
        GrandSigil,
        GuardiansOath,
        GustGate,
        HallowedBlade,
        HazardFoam,  // the Healer Soldier's fourth ultimate (HazardFoam.cs), key 3 of the lobby's Ultimate row
        HealingDash,
        HealingRain,
        Heartbeat,  // the Healer Hemomancer's second ultimate (Heartbeat.cs), key 1 of the lobby's Ultimate row
        HeartOfTheSwarm,  // the Healer Hemomancer's third ultimate (HeartOfTheSwarm.cs), key 2 of the lobby's Ultimate row
        HolyLanceRain,  // the Healer Knight's third ultimate (HolyLanceRain.cs), key 2 of the lobby's Ultimate row
        HoneyRaid,  // the Healer Summoner's second ultimate (HoneyRaid.cs), key 1 of the lobby's Ultimate row
        HundredPaperCranes,  // the DPS Ninja's third ultimate (HundredPaperCranes.cs), key 2 of the lobby's Ultimate row
        Hydra,
        IronArmadillo,  // the Tank Summoner's third ultimate (IronArmadillo.cs), key 2 of the lobby's Ultimate row
        JuggernautSuit,  // the Tank Soldier's second ultimate (Juggernaut.cs), picked on the lobby's Ultimate row
        KineticGrasp,
        LandShark,  // the DPS Summoner's 4th choice (LandShark.cs), the lobby's 4th choice
        LastStand,
        LayOnHands,
        LeapSlam,
        Legion,
        Lifeline,
        LightningRod,  // the Tank Elementalist's second ultimate (LightningRod.cs), picked on the lobby's Ultimate row
        LiteralTank,  // the Tank Soldier's third ultimate (LiteralTank.cs), key 2 of the lobby's Ultimate row
        LivingBolt,  // the DPS Elementalist's second ultimate (LivingBolt.cs), key 1 of the lobby's Ultimate row
        LumenWard,
        MammothFall,  // the DPS Summoner's third ultimate (MammothFall.cs), key 2 of the lobby's Ultimate row
        Martyr,
        Medkit,
        MedPylon,
        MendingWeb,
        MendPulse,
        Meteor,
        MeteorCall,  // the Colossus's legendary: a 2nd, 3rd or 4th ability (ColossusLoot.cs)
        MyDomain,  // the Tank Arcanist's second ultimate (MyDomain.cs), key 1 of the lobby's Ultimate row
        OctopusFamiliar,  // the Healer Summoner's 4th choice (OctopusFamiliar.cs), the lobby's 4th choice
        OniMask,  // the DPS Ninja's fourth ultimate (OniMask.cs), key 3 of the lobby's Ultimate row
        OrbitalLaser,  // the DPS Soldier's third ultimate (OrbitalLaser.cs), key 2 of the lobby's Ultimate row
        Overdrive,
        PhaseStep,
        Phoenix,
        PilgrimsStandard,  // the Healer Knight's second ultimate (KnightBanners.cs), key 1
        PoisonDart,
        Possess,
        PressurePointPress,  // the Healer Ninja's third ultimate (PressurePointPress.cs), key 2 of the lobby's Ultimate row
        Roar,
        RocketDrop,  // the DPS Soldier's fourth ultimate (RocketDrop.cs), key 3 of the lobby's Ultimate row
        RockGloves,  // the DPS Elementalist's fourth ultimate (RockGloves.cs), key 3 of the lobby's Ultimate row
        RodCage,  // the Storm Herald's legendary: a 2nd, 3rd or 4th ability (HeraldLoot.cs)
        RodentMinigun,  // the DPS Summoner's second ultimate (RodentMinigun.cs), key 1 of the lobby's Ultimate row
        RoyalDive,  // the Hive Queen's legendary: a 2nd, 3rd or 4th ability (QueenLoot.cs)
        RunicArray,  // the Arcanist's 1st abilities and ultimates (Arcanist.cs)
        SacrificialRitual,  // the Tank Hemomancer's fourth ultimate (SacrificialRitual.cs), key 3 of the lobby's Ultimate row
        SafeRoom,  // the Tank and Healer Engineer's 1st abilities and ultimates (Engineer.cs, step 4)
        Salute,  // the Duelist's legendary: a 2nd, 3rd or 4th ability (DuelistLoot.cs)
        Sanctum,
        SanctumGlass,  // the Healer Knight's 4th choice (SanctumGlass.cs), the lobby's 4th choice
        SanctumSigil,
        SanguineRain,
        ScytheThrow,  // the Twin Reapers' legendary: a 2nd, 3rd or 4th ability (ReaperLoot.cs)
        SenbonSeekers,  // the DPS Ninja's 4th choice (SenbonSeekers.cs), the lobby's 4th choice
        ShadowClone,
        ShadowCloneMedics,  // the Healer Ninja's fourth ultimate (ShadowCloneMedics.cs), key 3 of the lobby's Ultimate row
        ShadowStep,
        ShieldWall,
        Shockwave,
        SiegeBell,  // the Tank Knight's 4th choice (SiegeBell.cs), the lobby's 4th choice
        SigilOfRuin,
        SleepyCat,  // the Healer Summoner's fourth ultimate (SleepyCat.cs), key 3 of the lobby's Ultimate row
        SmokeBomb,
        SoulLantern,
        SpiritAvatar,  // the Tank Ninja's third ultimate (SpiritAvatar.cs), key 2 of the lobby's Ultimate row
        SpiritWard,
        Stampede,  // the Tank Summoner's 4th choice (Stampede.cs), the lobby's 4th choice
        Starburst,
        StaticBubble,  // the Healer Elementalist's second ultimate (StaticBubble.cs), key 1 of the lobby's Ultimate row
        StoneColossus,  // the Tank Elementalist's third ultimate (StoneColossus.cs), key 2 of the lobby's Ultimate row
        StunGun,  // the Warden's legendary: a 2nd, 3rd or 4th ability (Stun.cs)
        Substitution,
        SupplyDrop,  // the Healer Soldier's third ultimate (SupplyDrop.cs), key 2 of the lobby's Ultimate row
        Swallow,  // the Devourer's legendary: a 2nd, 3rd or 4th ability (DevourerLoot.cs)
        TacticalVest,  // the DPS Soldier's 4th choice (TacticalVest.cs), the lobby's 4th choice
        TelekineticCrush,
        ThornBloom,  // the DPS Hemomancer's 4th choice (ThornBloom.cs), the lobby's 4th choice
        ThousandClones,
        TidalTusker,  // the Tank Summoner's fourth ultimate (TidalTusker.cs), key 3 of the lobby's Ultimate row
        Titan,
        TortoiseOracle,  // the Healer Summoner's third ultimate (TortoiseOracle.cs), key 2 of the lobby's Ultimate row
        Totality,  // the Eclipse's legendary: a 2nd, 3rd or 4th ability (EclipseLoot.cs)
        TrojanHorse,  // the Tank Knight's second ultimate (TrojanHorse.cs), key 1 of the lobby's Ultimate row
        Tsunami,  // Tsunami (Tsunami.cs) took Arcane Surge's place (and number); Gust Gate (GustGate.cs) took Energy Ward's
        Turret,
        Vanish,
        VectorWall,
        VeinRush,
        VeinTithe,
        Vortex,  // the Tank Elementalist's fourth ultimate (Vortex.cs), key 3 of the lobby's Ultimate row
        WarhornVolley,  // the DPS Knight's second ultimate (WarhornVolley.cs), picked on the lobby's Ultimate row
        WarStandard,  // the DPS Knight's third ultimate (KnightBanners.cs), key 2
        WaterWard,  // the Healer Elementalist's 4th choice (WaterWard.cs), the lobby's 4th choice
        WorldTree,
        None = 255,
    }

    /// Everything about one ability except its cast code (which is in its class's file, next to its entry).
    public class AbilityDef
    {
        public const int CardOnly = -1, Ult = 3, Fourth = 4;  // Fourth: a class's 4th choice (the lobby's 4th choice, choice 3)

        public AbilityId Id;
        public Kit Kit;
        public Role Role;
        public int Choice = CardOnly;  // its place in the lobby: 1st ability choice 0-2 for Role and Kit, Fourth, Ult, or CardOnly (very rare cards only)
        public bool FillsGaps;         // a class still being built (the Engineer): stands in for the class's empty 1st ability (or Ultimate) places; the lobby shows them locked
        public int UltKey;             // an ultimate's key on the lobby's Ultimate row: 0 the default one, 1-3 the ones picked instead (LobbyEntry.Ult)
        public string Name, Desc;
        public string Icon;            // a pixel icon's key in Game/PixelArt.cs, only for an ability with no picture of its name (Tools/CardArt); null: none
        public string Capstone;        // what mastering it (level 5) adds
        public float Cooldown;
        public bool Instant;           // earns mastery XP by what it hits (0.5x for nothing, up to 1.5x); lasting ones earn the full amount
        public int ExtraCharges;       // charges beyond the first
        public bool CapstoneCharge;    // mastering it adds a charge
        public Func<BotSense, bool> Bot;  // when the smart bot uses it (BotBrain.cs); null: when a target is within 520 px
        public float HealthCost;   // the Hemomancer's abilities cost this much of your max health (it can't take you below the blood floor, HemoFloor)
        public bool CostsCurrent;  // ...or of your current health (Blood Gift)
    }

    /// Stats derived from the upgrades a player has picked (recomputed on every pick).
    public class Stats
    {
        public float DmgMult = 1f, FireRateMult = 1f, SpeedMult = 1f, CdMult = 1f, DamageTaken = 1f;
        public float BonusHp, Regen;
        public int ExtraShots, Pierce;
        public int Fan;  // Barrage: extra copies of every shot, fanned out to the sides
        public int[] UseBonus = new int[4];  // extra uses per ability: 1st, 2nd, 3rd, 4th (the Extra Use card)
        public float BarrierRadiusMult = 1f, BarrierBonusTime, BarrierCapacityMult = 1f;
        public float PulseHealMult = 1f, PulseRangeMult = 1f, AuraRangeMult = 1f, AuraHealMult = 1f;
        public float VenomMult = 1f, VenomReachBonus;  // Virulence (Poison Dart, PoisonDart.cs)
        public float RoarBonusTime, RoarExtraReduction, BulldozeMult = 1f;
        public float AdrenalineBonusTime, LinkHealMult = 1f;
        public float GrenadeRadiusMult = 1f, ClaymoreDmgMult = 1f;  // Airstrike: Bigger Boom; Claymore: Shaped Charge
        // Knight abilities
        public float WallCapMult = 1f, WallArcMult = 1f;
        public float SlamRadiusMult = 1f, SlamStunBonus;
        public float UnbreakBonus, CavalryDmgBonus;  // Cavalry Call: extra damage blocked while the guard is up, extra damage per lance
        public float HolyRangeMult = 1f, HolySwiftBonus, OathCut, LayMult = 1f;
        public float BladedDamage, BladedReach, GauntletRange = 1f, GauntletDamage = 1f, CaltropDamage; public int CaltropMore;  // the DPS Knight's cards: Coup de Grace, Iron Grip, Barbed Iron
        public float CannonDamage, CannonWide;  // Siege Powder (CannonCall.cs): +25% damage, +15% blast radius a stack
        public float FsgDmgMult = 1f, FsgSmokeMult = 1f;  // Temple Bronze (FiveShadowGong.cs): cuts +20%, smoke +25% wider a stack
        public float PppDmgMult = 1f; public int PppMore;  // Hundred Meridians (PressurePointPress.cs): +20% press damage, +2 targets a stack
        public float ApBonusTime, ApDmgMult = 1f;  // Astral Bond (AstralProjection.cs): +2 s, +25% bolt damage a stack
        public float HpcDmgMult = 1f; public int HpcMore;  // Thousand Folds (HundredPaperCranes.cs): +15% crane damage, +20 cranes a stack
        public float FpDmgMult = 1f, FpKillHealMult = 1f;  // Forbidden Hunger (ForbiddenPath.cs): +20% combo damage, kills heal twice as much, a stack
        public float SpBonusTime, SpWindCut;  // Kami Vessel (SpiritAvatar.cs): +2 s, a 0.2 s shorter cleave wind-up a stack
        public float ColBonusTime, ColSlamWide;  // Bedrock (StoneColossus.cs): +3 s, slams +25% wider a stack
        public int BaWindlass;  // Windlass stacks (Ballista.cs): +2 bolts and a 25% faster reload a stack
        public float VolleyDamage, VolleyWide;  // Bodkin Points (WarhornVolley.cs): +25% damage, +20% width a stack
        // Ninja abilities
        public float CloneBonusTime, CloneHpMult = 1f, SmokeRadiusMult = 1f, SmokeBonusTime, PlateHpMult = 1f;
        public float MistHealMult = 1f, MistRadiusMult = 1f, SubShieldMult = 1f, SubBonusTime, WardRadiusMult = 1f, WardBonusTime;
        public float StepDmgMult = 1f, StepRangeMult = 1f, VanishBonusTime, AmbushMult = 2f;
        public int FanExtraKunai;
        // Hemomancer abilities
        public float ShellBonus, WallLifeBonus, WallRampBonus, DrainMult = 1f, DrainRadiusMult = 1f;
        public float GiftMult = 1f, FreezeBonusTime, MartyrBonus, MartyrInvuln;
        public float SprayMult = 1f, SprayReach = 1f;          // Arterial Spray: High Pressure
        public float DebtRepay, DebtBonusTime;                 // Blood Debt: Usury
        public float RushReach = 1f, RushRefund;               // Vein Rush: Crimson Tide
        public float TbDmgMult = 1f; public int TbExtraJumps;    // Thorn Bloom: Thornwork
        public float BtReachMult = 1f, BtBonusTime;             // Blood Totem: Bloodroot
        public float CryHpMult = 1f, CryBonusTime;                // Clot Crystals: Hard Clot
        public float BgRadiusMult = 1f, BgBleedMult = 1f;        // Bamboo Grove: Rhizome
        public float BellRadiusMult = 1f, BellStunBonus;         // Siege Bell: Great Bell
        public float CrBonusTime, CrBonusHeal;                    // Chakra Reserves: Deep Reserves
        public float SbDmgMult = 1f, SbStackBonus;               // Senbon Seekers: Hidden Needles
        public float GlvDmgMult = 1f, GlvReachMult = 1f;         // Rock Gloves: Granite Knuckles
        public float FfRadiusMult = 1f, FfBurnMult = 1f;         // Flash Fire: Backdraft
        public bool ChalkWard;             // Warding Ink: the Spirit Chalk's drawings swallow the enemy bullets they meet
        // Elementalist abilities (Docs/UpgradePools.md step 5)
        public float AegisBonusTime, AegisReflectBonus;                    // Aeroaegis: Eye of the Storm
        public float NovaFreezeBonus, NovaRangeMult = 1f;                  // Frost Nova: Permafrost
        public float FlameWallBonusTime, FlameWallBurnMult = 1f;           // Flame Wall: Inferno
        public float RainRadiusMult = 1f, RainHealMult = 1f;               // Healing Rain: Monsoon
        public float GustLifeBonus, GustBoostBonus;                         // Gust Gate: Jet Stream
        public float LumenBonusTime, LumenHealMult = 1f;                   // Lumen Ward: Dawnlight
        public float MeteorDmgMult = 1f, MeteorRadiusMult = 1f;            // Meteor: Cataclysm
        public float BlizzardRadiusMult = 1f, BlizzardBonusTime;           // Blizzard: Whiteout
        public float GaleChargeMult = 1f;                                    // Gale Wall: Momentum Bank
        public float GlassCapMult = 1f;                                      // Sanctum Glass: Rose Window
        public float TsunamiWidthMult = 1f, WetBonusTime;                  // Tsunami: Riptide
        public float FloodRadiusMult = 1f, FloodBonusTime;                 // Flood: High Tide
        public float CoverHpMult = 1f; public int CoverExtra;              // Deployable Cover: Reinforced Plating
        public float DtDmgMult = 1f, DtBonusTime;                          // Deployable Turret: Overclocked Barrels
        public float DecoyHpMult = 1f;                                      // Decoy Dummy: Double-Ply
        public float WwDmgMult = 1f, WwWetBonus;                           // Water Ward: Deep Current
        // Summoner abilities
        public float StampedeDmgMult = 1f;                                 // Stampede: Thundering Herd
        public float LandSharkDmgMult = 1f;                                // Land Shark: Great White
        public float OctoHpMult = 1f, OctoDmgMult = 1f;                    // Octopus Familiar: Three Hearts
        public float RatShare, RatBleed;                                   // Rodent Minigun: Plague Rats (more rats, and they bleed what they bite)
        public float TuskReachMult = 1f, TuskWet;                            // Tidal Tusker: Deep Trunk (the stream reaches farther, soaks longer)
        public int BroodHatch;                                              // Brood Queen: Hatchery (a broodling's kill hatches this many more)
        public float MammothWaveMult = 1f, MammothStun;                    // Mammoth Fall: Ice Age (a wider shockwave, a longer stun)
        public float GolemHpMult = 1f;                                     // Golem Wall: Basalt Hide
        public float QuakeBonusTime, QuakeDmgMult = 1f;                    // Earthquake: Deep Tremor
        public float PactHpMult = 1f, PactReturnCut;                       // Force Pact: Kindred Bond
        public float WebLenBonus, WebLifeBonus;                            // Mending Web: Silk Choir
        public float PhoenixBonusTime, PhoenixReviveBonus;                 // Phoenix: Rebirth Flame
        public float BatDmgMult = 1f, BatBonusTime;                        // Bat Swarm: Blood Bats
        public float HydraSlow, HydraBonusTime;                            // Hydra: Venom Glands
        public float ScentBonusTime; public int ScentStartBonus;           // Alpha Call: Pack Leader
        public int MedkitExtraPills; public float MedkitHealBonus;          // Medkit: Field Surgeon (Soldier)
        // Class cards (Kit; Docs/UpgradePools.md step 6)
        public float OrbHealMult = 1f, BonusCdMult = 1f;                   // Soldier: Quartermaster (orbs you pick up; 2nd, 3rd or 4th cooldowns)
        public float SurgeRate;                                            // Elementalist: Arcane Surge (fire rate for SurgeTime after a 1st ability cast)
        public float MinionDmgMult = 1f, MinionToughMult = 1f;             // Summoner: Pack Bond
        // Callings (Callings.cs, Docs/Callings.md)
        public int Calling;                                                // the run's Calling (CallingId), 0: none yet
        public float WebBonusTime, WebBonusSlow, SpiderHpMult = 1f, SpiderRespawnCut; public bool SpiderQueen;  // Spider: Silk Snare, Thick Carapace, Spider Queen
        public float FairyDust, FairyHealMult = 1f, FairyLowMult = 1f; public bool FairyRing;                    // Fairy: Pixie Dust, Second Wind, Fairy Ring
        public float FeastPer; public int Hellfire; public bool InfernalPact;                                    // Demon: Soul Feast, Hellfire, Infernal Pact
        // The Soldier's Callings (SoldierCallings.cs)
        public float SiegeBlastMult = 1f, SiegeDmgMult = 1f, SiegeStun; public bool Bombardment;               // Siege Cannon: Bigger Bore, Aftershock, Bombardment
        public int SlugPierce; public float SlugDmgMult = 1f, SlugStun; public bool BreachClear;               // Slug Breacher: Door Kicker, Concussive, Breach and Clear
        public float FlakMountRate = 1f, FlakMountReach; public bool ReturnFire;                               // Flak Mount: Quick Traverse, Wide Arc, Return Fire
        public float DefibMult = 1f; public int DefibCut; public bool DefibClear;                              // Defib Cannon: Overvolt, Quick Paddles, Clear!
        public float NanoReachMult = 1f, NanoMult = 1f; public bool GrayGoo;                                   // Nano Sprayer: Dense Mist, Nanite Boost, Gray Goo
        public float TetherHealMult = 1f, TetherReach; public bool SecondChance;                               // Lifeline Tether: Strong Link, Long Line, Second Chance
        public float SpikeChargeMult = 1f, SpikeDmgMult = 1f; public bool Skewer;                              // Railspike: Capacitors, Tungsten Core, Skewer
        public int PodExtra; public float PodBlastMult = 1f, PodDmgMult = 1f; public bool PodCluster;          // Rocket Pod: Extra Tubes, Warheads, Cluster Payload
        public float MinigunRate = 1f, MinigunDmgMult = 1f, MinigunReach; public bool BulletStorm;            // Shoulder Minigun: Belt Feed, Tracer Rounds, Bullet Storm
        public float CutReachMult = 1f;                                    // Knight: Plate Armour (how far out swings cut bullets)
        public float GhostCut, GhostTime;                                  // Ninja: Ghost Step (less damage for GhostTime after a dodge)
        public float HealthCostMult = 1f;                                  // Hemomancer: Bloodthirst (health paid for abilities)
        // Knight weapon cards (Weapons; Docs/UpgradePools.md step 7)
        public float HammerAreaMult = 1f, HammerStunBonus;                 // Warhammer: Quake Hammer
        public float BbRamMult = 1f, BbBlastMult = 1f;                     // Bulwark Barrier: Iron Boss
        public float BreachKnockMult = 1f, ImpactMult = 1f;                // Lance: Breacher
        public float HalberdReachMult = 1f, HalberdSweepBonus;             // Halberd: Long Haft (sweep bonus in radians, each side)
        public float StaffHealBonus, StaffGainMult = 1f;                  // Quarterstaff: Pilgrim's Staff
        public float LightGainMult = 1f, SearHealMult = 1f;               // Lightbringer: Daybreak
        public float IncenseSizeMult = 1f, IncenseBonusTime;               // Censer: Thick Incense
        public float FangTimeMult = 1f, FangDmgMult = 1f;                  // Twin Blades: Whirling Sabres
        public float SkewerRangeMult = 1f, SkewerDmgMult = 1f;             // Greatsword: Lunar Arc (Skewer and Hurl)
        public int SkewerBonus; public float TempoHoldBonus;               // Rapier: Duelist's Edge
        public float KnuckleChainMult = 1f, KnuckleStunBonus;               // Arc Knuckles: Live Wire
        // Ninja weapon cards (Docs/UpgradePools.md step 8)
        public float KusariSlamMult = 1f, KusariStunBonus;                 // Kusarigama: Heavy Weight
        public float BoKnockMult = 1f, BoFinishMult = 1f;                 // Bo Staff: Iron Bo
        public float FumaLoopMult = 1f, FumaOrbitMult = 1f;                // Fuma Shuriken: Long Loop
        public float DoseMult = 1f;                                        // Acupuncture Needles: Potent Dose (healing, and the palm thrust)
        public float FanReachMult = 1f, FanHealMult = 1f;                  // Spirit Fan: Gale Fan
        public float SerpentHealMult = 1f, ToriiWidthMult = 1f; public int SerpentCharmBonus;  // Ofuda: Blessed Paper
        public int StarSkips;                                              // Shuriken: Barbed Stars (more skips, and how hard they hit)
        public float StarSkipMult = 1f;
        public float BurstPushMult = 1f, CaltropBonusTime;                 // Katana: Honed Edge
        public float KunaiBlinkMult = 1f, KunaiMarkBonus;                  // Kunai: Shadow Mark
        public int FangBites;                                              // Dragon Fang Kunai: Dragon's Hunger (more bites a throw)
        // Hemomancer weapon cards (Docs/UpgradePools.md step 9)
        public float LashReachMult = 1f, ClotCutBonus;                     // Blood Lash: Crimson Whip (and LashLinkBonus)
        public int LashLinkBonus;
        public float BlastHealBonus; public int BlastCapBonus;            // Blood Blast: Blood Harvest (BloodBlast.cs)
        public float PoolSizeMult = 1f, PoolBonusTime;                     // Gore Mortar: Deep Pool
        public float LeechDrainMult = 1f, LeechBlastBonus;                 // Leech Tendrils: Hungry Tendrils (healing, damage)
        public float TransfuseMult = 1f;                                   // Transfusion Darts: Generous Blood
        public float ReserveGainMult = 1f, CoatHealMult = 1f;              // Sanguine Orb: Rich Blood
        public float VeinStealBonus;                                       // Vein Tether: Lifeline
        public int HemoHitCut; public float HemoRadiusMult = 1f;           // the Needle Swarm: Hemophilia
        public float ImplodeReachMult = 1f, ImplodeDmgMult = 1f;           // Implosion: Event Horizon
        public int PuppetRounds;                                          // Blood Brawler: Puppeteer (BloodBrawlerPuppet.cs)
        // Summoner weapon cards (Docs/UpgradePools.md step 10)
        public float StaffGolemTough = 1f, BoulderSplashMult = 1f;         // Golem Staff: Granite Golem
        public int BoneSkelBonus; public float BoneSkelDmgMult = 1f;       // Bone Guard: Ossuary (more skeletons, harder hits)
        public float ClawReachMult = 1f, ClawBleedMult = 1f;               // Bear Totem: Deep Claws
        public float CrushGripMult = 1f, CrushSlamMult = 1f;               // Telekinetic Crush: Crushing Will
        public float RuinBonusTime, RuinSplashMult = 1f;                   // Sigil of Ruin: Deep Mark
        public float PhaseRuneMult = 1f, PhaseRuneWide = 1f;               // Phase Step: Unstable Rune
        public float GraspHitMult = 1f, GraspBurstMult = 1f;               // Kinetic Grasp: Heavy Knot
        public float ArcTetherReach = 1f, ArcTetherHeal = 1f;              // Arcane Tether: Soul Anchor
        public float PsBonusTime, PsSiphonMult = 1f;                       // Possess: Deep Possession
        public int FireflyHopBonus; public float StaffSpriteHealMult = 1f; // Sprite Staff: Wildfire Seeds
        public float RootReachMult = 1f, RootHealMult = 1f;                // Treant Rod: Deep Roots
        public float PounceMult = 1f, HowlStunBonus;                       // Wolf Whistle: Alpha Pack
        public int WispExtra;                                              // Wisp Lantern: Will-o'-Wisp
        public int ImpExtra; public float ImpRateMult = 1f;                // Imp Caller: Imp Horde
        // Soldier weapon cards (Docs/UpgradePools.md step 11)
        public float PointBlankReachMult = 1f, ScatterShoveMult = 1f;      // Scattergun: Point Blank
        public float FlakBurstMult = 1f, FfeCdCut;                         // Flak Cannon: Wide Burst
        public float SuppressMult = 1f; public int RubberBounceBonus;  // Riot Repeater: Crowd Control
        public float UndertowGainMult = 1f, ShedHealMult = 1f;             // Air Cannon: Undertow Pump
        public float RevolverCockMult = 1f, RevolverShotBonus;             // Revolver: Hot Lead (a faster hammer, a harder shot)
        public float BowDrawMult = 1f; public int BowPierceBonus;          // Mender's Bow: Steady Draw
        public int TwinBurstBonus; public float TwinReloadMult = 1f;       // Twin Rifle: Kill Zone (more bursts to a magazine, a shorter reload)
        public float CrossZoneMult = 1f, CrossBonus;                       // Twin Rifle Auto: Kill Zone
        public float RailTrailBonus, RailBurnMult = 1f;                    // Railgun: Supercharge
        public int SmgBurstBonus; public float SmgPaceMult = 1f;           // Burst SMG: Redline (rounds a burst, the string's gaps and pauses)
        public float DbReloadMult = 1f, DbFullMult = 1f;                   // Double Barrel: Quick Loader
        public int GlDrumBonus;                                             // Grenade Launcher: Heavy Drum (HE rounds a drum)
        public float GlRainMult = 1f;                                       // Grenade Launcher: Heavy Drum (Danger Close's size)
        // Elementalist weapon cards (Docs/UpgradePools.md step 12)
        public float FlameReachMult = 1f, FlameBurnMult = 1f;              // Flamethrower: Napalm
        public float IceReachMult = 1f, IceFreezeBonus;                    // Frost Lance: Glacier (reach, seconds more a freeze lasts)
        public int ShockJumpBonus; public float ShockArcMult = 1f;         // Storm Hammer: Stormcaller
        public float OrbSizeMult = 1f, OrbHealMult2 = 1f;                  // Radiant Orb: Sunstone
        public float LiveReachMult = 1f;                                  // Chain Light: Prism
        public int LiveLinkBonus;                                         // ... and the links it adds
        public float RainSizeMult = 1f, RainHealMult2 = 1f;                // Nimbus: Cloudburst
        public float FireballBurnMult = 1f, FireballBurnBonus;             // Fireball: Wildfire
        public float ArcChargeMult = 1f, ArcStunBonus;                     // Arc Lightning: Static Field
        public int OrbitExtra; public float LaunchRangeMult = 1f;          // Ice Shards: Frozen Halo
        public int SsSideBonus; public float SsSlamMult = 1f;              // Stonespear: Tectonic
        public int HarvestBonus; public float PuddleSizeMult = 1f;         // Honeybee Staff: Bigger Hive
        public float WyvernPower;                                          // Wyvern Staff: Stormwing
        public float EsBlastMult = 1f;                                     // Embolus Spears: Burst Vessels
        public float PylonSizeMult = 1f, PylonSlowBonus;                   // Drag Pylon: Wide Field
        public float NunDiscMult = 1f, NunSwatBonus;                       // Nunchaku: Iron Links (wider wheels, harder bolts in the volley)
        public float TtHealMult = 1f; public int TtDanceMore;             // Twin Tessen: Divine Wind (TwinTessen.cs)
        public float HfBpmMult = 1f, HfPulseMult = 1f;                     // Heart Flail: Pacemaker (HeartFlail.cs)
        public float NodReachMult = 1f, NodConeBonus;                      // Nodachi: Tamahagane
        public float WcReachMult = 1f, WcShoveMult = 1f;                 // Wind Clash: Gale Force
        public float SwatReachMult = 1f, SwatCdMult = 1f;                  // Out of Ammo: Gun Kata (Docs/UpgradePools.md step 13)

        // Legendary weapon upgrades from bosses.
        public int Guards, Searchlight, SplitShots;  // Warden's Guard companions and Searchlight stacks (Stun.cs)
        public int HiveDrones, Bombers;
        public int Sentinel, FaultLine;         // the Colossus's Stone Sentinel and Fault Line stacks (ColossusLoot.cs)
        public int Masquerade, HangingBlades;   // the Duelist's Masquerade and Hanging Blades stacks (DuelistLoot.cs)
        public int WailingSpirits, GraveHands;  // the Lich's Wailing Spirits and Grave Hands stacks (LichLoot.cs)
        public int StormOrb, CalmEye;           // the Storm Herald's Storm Orb and Calm Eye stacks (HeraldLoot.cs)
        public int TunnelWorm, Jaws;            // the Devourer's Tunnel Worm and Jaws stacks (DevourerLoot.cs)
        public int Echo, Corona;                // the Eclipse's Echo and Corona stacks (EclipseLoot.cs)
        public int TwinScythes;                 // the Twin Reapers' Twin Scythes stacks (ReaperLoot.cs)
        public float ReapBelow, ReapBossBonus;  // Final Reap: reaps regular enemies below this health; more damage to bosses below 30% (ReaperLoot.cs)  // the Hive Queen's Hive Drones (how many) and Bomber Escort (bombers a launch) (QueenLoot.cs)
        public float Lifesteal, BroodChance, ExecuteBonus, CritChance, KillHeal, ImpactSplash, SlowOnHit, SlowedBonus;

        // Weapon mods, one picked after each boss (and its legendary).
        public float Homing;              // turn rate (radians per second) toward the nearest enemy
        public float HomingReach;         // Homing Rounds on a melee weapon: swings reach this much farther (a fraction; Knight.MeleeReach)
        public int Ricochet;              // bounces to another enemy on hit
        public float BurnFrac;            // a hit adds this much of its damage to the enemy's burn, burned off over 3 s
        public float CryoSlow, FreezeChance;
        public float ShockChance;
        public float ExplosiveRadius;
        public float ShotSpeedMult = 1f;
        public float ShotSizeMult = 1f;   // Magnum Rounds: your shots are bigger (and area weapons' areas wider)

        // Parry upgrades.
        public float ParryCapacityMult = 1f, ParryArcMult = 1f, PerfectBonus, ReflectMult = 1f, CounterFireRate, MirrorChance;
        public bool ParryNoSlow;
        public DodgeKind Dodge;  // a move swap card (MoveSwaps.cs): what the Dodge key does
        public ParryKind Parry;  // ...and the Parry key
        public bool RimeCounter, SteadfastFaith, CounterHammer, StarThief;  // weapons' perfect-parry cards (Docs/MoveSwaps.md step 3): Frost Lance, Vowguard, Arc Knuckles, Fuma Shuriken
        public float IronBonus, IronDelayCut, IronRegenMult = 1f;  // Ironhide cards (Ironhide.cs): Iron Plates, Quick Refit
        public bool SharedPlating;  // ...and Shared Plating

        // Milestone upgrades (offered every 10 levels; Upgrades.Milestones).
        public float XpMult = 1f;          // Scholar: XP earned
        public float ExtraPickChance;      // Second Helping: a level-up may give an extra pick
        public int OfferExtra;             // Wide Choice: more cards in every level-up offer
        public float RarityLuck;           // Fortune: rarer cards turn up more often
        public int BossRerolls;            // Reroll Cache: more rerolls after every boss
        public float MilestoneChance;      // Milestone Compass: a level-up may also offer a milestone pick
    }

    /// Who a card offer is for (Docs/UpgradePools.md step 2): every offer and Available take one, so no filter can be
    /// left out. In a run build it with Game.OfferFor(p); tests and build simulations use the constructor.
    public class OfferCtx
    {
        public readonly Role Role;
        public readonly int Kits;          // the classes whose cards you're offered, one bit per Kit (HasKit)
        public readonly AbilityId FirstAbility;
        public readonly List<int> Taken;
        public readonly WeaponId? Weapon;  // null: no weapon (weapon cards are never offered)
        public readonly bool Expanding;    // the Expanding arena (the vector cards)
        public readonly AbilityId Ult;     // your ultimate (F): cards for it (RequiresAbility) are offered too
        public bool FieldTraining;         // a Soldier's class passive (Soldier.cs): one more card in every level-up offer
        public bool HeartyAppetite;        // the Devourer's perk (BossPerks.cs): one more card in every level-up offer

        /// `kit` defaults to the class of the 1st ability. A Wildcard has no class of its own: it counts as the class
        /// of its 1st ability, of its weapon and of its second ability (`second`, on 2nd, 3rd or 4th), so any of those
        /// classes' cards can turn up (Docs/UpgradePools.md step 3).
        public OfferCtx(Role role, AbilityId roleAbility, List<int> taken, WeaponId? weapon = null, bool expanding = false, Kit? kit = null,
            AbilityId second = AbilityId.None, AbilityId ult = AbilityId.None)
        {
            Role = role; FirstAbility = roleAbility; Taken = taken; Weapon = weapon; Expanding = expanding; Ult = ult;
            if (role != Role.Wildcard)
                Kits = Bit(kit ?? KitOf(roleAbility));
            else
            {
                Kits = Bit(KitOf(roleAbility));
                if (weapon.HasValue && Defs.WeaponOf(weapon.Value) != null)
                    Kits |= Bit(Defs.WeaponOf(weapon.Value).Kit);
                if (second != AbilityId.None)
                    Kits |= Bit(KitOf(second));
            }
        }

        static int Bit(Kit k) => 1 << (int)k;
        static Kit KitOf(AbilityId a) => a != AbilityId.None ? Upgrades.Ability(a).Kit : Kit.Soldier;

        /// Are this class's cards offered here?
        public bool HasKit(Kit k) => (Kits & Bit(k)) != 0;

        /// A player's offers: their role, class (a Wildcard: its gear's classes), 1st ability, picks and weapon.
        public static OfferCtx Of(Player p, bool expanding) =>
            new OfferCtx(p.Role, p.FirstAbility, p.Taken, p.Weapon != null ? p.Weapon.Id : (WeaponId?)null, expanding, p.Kit, p.WildcardAbility, p.Slots[Upgrades.UltSlot].Id) { FieldTraining = Game.IsSoldier(p), HeartyAppetite = Game.HasPerk(p, PerkId.HeartyAppetite) };
    }

    public class UpgradeDef
    {
        public string Name, Desc;
        public int RerollsNow;  // picking it also gives this many rerolls on the spot (Reroll Cache)
        public int VectorsNow;  // ...and this many vectors (Architect; the Expanding arena)
        public bool NeedsExpanding;  // only offered in the Expanding arena (the vector cards)
        public bool FireRateCard;    // only fire rate (Quick Trigger, Hair Trigger): not offered for a weapon that ignores it (WeaponMods.IgnoresFireRate)
        public Rarity Rarity;
        public int MaxStacks = 99;
        public Role? Role;                          // only offered to this role
        public AbilityId Grants = AbilityId.None;   // very rare: a new 2nd, 3rd or 4th ability
        public AbilityId RequiresAbility = AbilityId.None;  // only offered if you have this ability (on any key)
        public WeaponId[] Weapons;                  // only offered if your weapon is one of these (Docs/UpgradePools.md step 3)
        public Kit? Kit;                            // only offered to this class (a Wildcard: any class its gear comes from)
        public bool ClassAbility;                   // very rare: one of your class's other 1st abilities, for 2nd, 3rd or 4th
        public int Weight = 1;                      // how many times it counts among the cards of its rarity
        public EnemyType? Boss;                     // legendary: the boss that awards it (ReaperOfDusk = the Twin Reapers)
        public bool Unoffered;                      // kept (old saves, dev tools) but never offered: the Queen's and the Twin Reapers' old cards (Swarm Rounds, Royal Jelly, Brood Mother; Executioner, Twin Fang, Soul Harvest)
        public bool PicksSlot;                      // the Extra Use card: you choose the ability (1st-4th) it goes on when you pick it
        public CallingId Calling;                   // a Calling (CallingTier 1) or one of its cards (2; 3 the capstone) (Callings.cs)
        public byte CallingTier;
        public bool ShieldCard;                     // only works with the plain parry shield: leaves the pool once you hold a Parry swap (MoveSwaps.cs)
        public Action<Stats> Apply;
        public CardKind Kind;                       // what it changes: a player upgrade (default) or a weapon mod (Docs/CardKinds.md)
        public CardSource From;                     // where it may come from; None: anywhere but the milestone pick (Upgrades.Sources)
        public ModId Mod;                           // the weapon mod it is (WeaponMods.cs); None for every other card
        public Dictionary<WeaponKind, KindEffect> ByKind;  // what it does instead for some kinds of weapon (WeaponMods.Kinds); a weapon's own Mods entry wins
    }

    public static class Upgrades
    {
        public const int SlotCount = 5;  // 0 = the 1st ability, 1 = the 2nd, 2 = the 3rd, 3 = the 4th, 4 = ultimate (F)
        public const int CardAbilitySlots = 3; // the 2nd, 3rd and 4th abilities, filled by very rare upgrade cards
        public const int UltSlot = 4;

        /// Every ability, indexed by AbilityId. Each class keeps its entries beside its cast code: Abilities.cs (Soldier and
        /// the card-only abilities), Minions.cs (Elementalist, Summoner), Ultimates.cs (their ultimates), Knight.cs, Ninja.cs,
        /// Hemomancer.cs, Stun.cs (the Warden's Stun Gun). An entry's Kit, Role and Choice place it in the lobby; the tables below are built from them.
        public static readonly AbilityDef[] Abilities = Registry(Concat(Classes.AbilityLists(),
            Game.ScmUltimates,  // (on its own line, as below)
            Game.OniUltimates,  // (on its own line, as below)
            Game.GardenUltimates,  // (on its own line, as below)
            Game.ChaliceUltimates,  // (on its own line, as below)
            Game.LateBossAbilities,  // the last six bosses' legendary abilities (LateLoot.cs)
            Game.OracleUltimates, Game.CatUltimates, Game.DomainUltimates,  // (on its own line, so parallel sessions appending to the line below don't clash)
            Game.UltimateAbilities, Game.WardenAbilities, Game.QueenAbilities, Game.ReaperAbilities, Game.SecondUltimates, Game.DogmaUltimates, Game.TankUltimates, Game.ColossusUltimates, Game.VortexUltimates, Game.BoltUltimates, Game.SpiritUltimates, Game.SupplyUltimates, Game.ArmorUltimates, Game.RocketUltimates, Game.OrbitalUltimates, Game.FireUltimates, Game.GloveUltimates, Game.RodentUltimates, Game.MammothUltimates, Game.BroodQueenUltimates, Game.TuskerUltimates, Game.HoneyUltimates, Game.RavagerUltimates, Game.BoilUltimates, Game.BallistaUltimates, Game.ExcaliburUltimates, Game.FpUltimates, Game.CraneUltimates, Game.AstralUltimates, Game.ArmUltimates, Game.StaticBubbleUltimates, Game.EyeUltimates, Game.ConduitUltimates, Game.HorseUltimates, Game.GolemUltimates, Game.SacrificeUltimates, Game.HeartbeatUltimates, Game.SwarmHeartUltimates, Game.BannerUltimates, Game.LanceRainUltimates, Game.GongUltimates, Game.PressUltimates, Game.FoamUltimates, Game.RitualUltimates));  // the classes' own, then the shared and boss-loot ones

        static readonly HashSet<int> spaceGaps = new HashSet<int>(), ultGaps = new HashSet<int>();  // (before the tables: LobbyTable fills them)

        /// Each role and class has its default ultimate (key 0 of the lobby's Ultimate row), and may have others on keys 1-3.
        static readonly AbilityId[] Ultimates = LobbyTable(true);

        /// The keys on the lobby's Ultimate row; key 0 is the default ultimate.
        public const int UltKeys = 4;

        /// A role and class's default ultimate. A Wildcard gets the DPS ones (pass the class it picked its ultimate from, UltKitOf).
        public static AbilityId Ultimate(Role r, Kit kit) => Ultimates[(int)(r == Role.Wildcard ? Role.Dps : r) * Defs.KitCount + (int)kit];

        /// The ultimate on key `choice` of the Ultimate row (LobbyEntry.Ult): the default one for 0 or a key with nothing on it yet.
        /// A Wildcard's choice is kit * UltKeys + key (any class's DPS ultimates; WildUlt), so only its key part is used here.
        public static AbilityId Ultimate(Role r, Kit kit, int choice)
        {
            if (r == Role.Wildcard)
                choice %= UltKeys;
            var alt = choice > 0 ? AltUltimate(r, kit, choice) : AbilityId.None;
            return alt != AbilityId.None ? alt : Ultimate(r, kit);
        }

        /// A Wildcard's Ultimate pick: the class it comes from times UltKeys, plus the key on that class's DPS Ultimate row.
        public static int WildUlt(Kit kit, int key) => (int)kit * UltKeys + key;

        /// Whose ultimates an Ultimate pick is from: a Wildcard's class is in the pick (WildUlt), anyone else's is their own.
        public static Kit UltKitOf(Role r, Kit kit, int choice) =>
            r == Role.Wildcard ? (Kit)Math.Max(0, Math.Min(Defs.KitCount - 1, choice / UltKeys)) : kit;

        /// The ultimate on key 1-3 of this role and class's Ultimate row, or None while that key is locked (a Wildcard: the DPS row).
        public static AbilityId AltUltimate(Role r, Kit kit, int key)
        {
            if (r == Role.Wildcard)
                r = Role.Dps;
            if (key <= 0 || key >= UltKeys)
                return AbilityId.None;
            foreach (var a in Abilities)
                if (a.Choice == AbilityDef.Ult && a.UltKey == key && a.Role == r && a.Kit == kit)
                    return a.Id;
            return AbilityId.None;
        }

        /// Keeps an Ultimate row pick to a key that has an ultimate for this role and class (else 0). A Wildcard's pick keeps
        /// its class (0-5) and a key that class's DPS row has (WildUlt).
        public static int ClampUlt(Role r, Kit kit, int choice)
        {
            if (r == Role.Wildcard)
            {
                if (choice < 0 || choice >= Defs.KitCount * UltKeys)
                    return 0;
                var wk = (Kit)(choice / UltKeys);
                return WildUlt(wk, ClampUlt(Role.Dps, wk, choice % UltKeys));
            }
            return choice > 0 && choice < UltKeys && AltUltimate(r, kit, choice) != AbilityId.None ? choice : 0;
        }

        /// The three 1st abilities for each role and kit, picked in the lobby.
        static readonly AbilityId[] FirstAbilities = LobbyTable(false);

        public static AbilityId FirstAbility(Role r, Kit kit, int choice)
        {
            if (r == Role.Wildcard)  // choice = kit * 3 + choice: any class's DPS 1st ability
            {
                choice = choice >= 0 && choice < Defs.WildcardChoices ? choice : 0;
                return FirstAbilities[((int)Role.Dps * Defs.KitCount + choice / FirstAbilityChoices) * FirstAbilityChoices + choice % FirstAbilityChoices];
            }
            if (choice == FirstAbilityChoices && r != Role.Wildcard && (int)r < 3 && (int)kit < Defs.KitCount && FourthAbilities[(int)r * Defs.KitCount + (int)kit] != AbilityId.None)
                return FourthAbilities[(int)r * Defs.KitCount + (int)kit];
            return FirstAbilities[((int)r * Defs.KitCount + (int)kit) * FirstAbilityChoices + (choice >= 0 && choice < FirstAbilityChoices ? choice : 0)];
        }

        public const int FirstAbilityChoices = 3;

        /// A class's 4th choice (AbilityDef.Fourth; the Tank Elementalist's Flood, the DPS Elementalist's Gale Wall), None where it has none.
        static readonly AbilityId[] FourthAbilities = FourthTable();

        /// How many 1st abilities this role and class can pick in the lobby: three, or four where it has a 4th.
        public static int AbilityLimit(Role r, Kit kit) =>
            r != Role.Wildcard && (int)r < 3 && (int)kit < Defs.KitCount && FourthAbilities[(int)r * Defs.KitCount + (int)kit] != AbilityId.None
                ? FirstAbilityChoices + 1 : FirstAbilityChoices;

        static AbilityId[] FourthTable()
        {
            var table = new AbilityId[3 * Defs.KitCount];
            for (int i = 0; i < table.Length; i++)
                table[i] = AbilityId.None;
            foreach (var a in Abilities)
            {
                if (a.Choice != AbilityDef.Fourth)
                    continue;
                int i = (int)a.Role * Defs.KitCount + (int)a.Kit;
                if (table[i] != AbilityId.None)
                    throw new InvalidOperationException(a.Id + " and " + table[i] + " are both 4th abilities of one class");
                table[i] = a.Id;
            }
            return table;
        }

        public static AbilityDef Ability(AbilityId id) => Abilities[(int)id];

        static AbilityDef[][] Concat(AbilityDef[][] first, params AbilityDef[][] more)
        {
            var all = new AbilityDef[first.Length + more.Length][];
            first.CopyTo(all, 0);
            more.CopyTo(all, first.Length);
            return all;
        }

        static AbilityDef[] Registry(params AbilityDef[][] lists)
        {
            var all = new AbilityDef[Enum.GetValues(typeof(AbilityId)).Length - 1];  // every id but None
            foreach (var list in lists)
                foreach (var a in list)
                {
                    if (all[(int)a.Id] != null)
                        throw new InvalidOperationException("Two AbilityDefs for " + a.Id);
                    all[(int)a.Id] = a;
                }
            for (int i = 0; i < all.Length; i++)
                if (all[i] == null)
                    throw new InvalidOperationException("No AbilityDef for " + (AbilityId)i);
            return all;
        }

        /// The lobby's ultimates (one per role and class) or 1st ability choices (FirstAbilityChoices per role and class),
        /// from where each entry says it goes. Every place must be filled exactly once.
        /// True when this 1st ability place has no ability of its own yet (a class still being built): the lobby shows it locked.
        public static bool AbilityGap(Role r, Kit kit, int choice) =>
            (int)r < 3 && (int)kit < Defs.KitCount && choice >= 0 && choice < FirstAbilityChoices && spaceGaps.Contains(((int)r * Defs.KitCount + (int)kit) * FirstAbilityChoices + choice);

        /// True when this role and class has no ultimate of its own yet.
        public static bool UltGap(Role r, Kit kit) => (int)r < 3 && (int)kit < Defs.KitCount && ultGaps.Contains((int)r * Defs.KitCount + (int)kit);

        static AbilityId[] LobbyTable(bool ultimates)
        {
            int per = ultimates ? 1 : FirstAbilityChoices;
            var table = new AbilityId[3 * Defs.KitCount * per];
            for (int i = 0; i < table.Length; i++)
                table[i] = AbilityId.None;
            foreach (var a in Abilities)
            {
                if (a.Choice == AbilityDef.CardOnly || a.Choice == AbilityDef.Fourth || ultimates != (a.Choice == AbilityDef.Ult) || a.UltKey != 0)
                    continue;  // (the other keys of the Ultimate row are found by AltUltimate)
                int i = ((int)a.Role * Defs.KitCount + (int)a.Kit) * per + (ultimates ? 0 : a.Choice);
                if (table[i] != AbilityId.None)
                    throw new InvalidOperationException(a.Id + " and " + table[i] + " are in the same lobby place");
                table[i] = a.Id;
            }
            for (int i = 0; i < table.Length; i++)
                if (table[i] == AbilityId.None)
                {
                    int kit = i / per % Defs.KitCount, role = i / per / Defs.KitCount;
                    for (int pass = 0; pass < 2 && table[i] == AbilityId.None; pass++)  // its own role's stand-in first
                        foreach (var a in Abilities)
                            if (table[i] == AbilityId.None && a.FillsGaps && (int)a.Kit == kit && (a.Choice == AbilityDef.Ult) == ultimates && (pass == 1 || (int)a.Role == role))
                                table[i] = a.Id;
                    if (table[i] != AbilityId.None)
                        (ultimates ? ultGaps : spaceGaps).Add(i);
                }
            int empty = Array.IndexOf(table, AbilityId.None);
            if (empty >= 0)
                throw new InvalidOperationException("No " + (Role)(empty / per / Defs.KitCount) + " " + (ultimates ? "ultimate" : "1st ability (Choice " + empty % per + ")")
                    + " for Kit." + (Kit)(empty / per % Defs.KitCount) + ": add it to that class's AbilityDef list");
            return table;
        }


        /// Every upgrade card; a card's id is its place here. The general cards, then the class ability cards, the
        /// milestone pool and the vector cards, then each class's own cards (Game.SoldierCards ... Game.HemomancerCards,
        /// beside that class's abilities). Ids are positions, so adding a card anywhere just bumps Session.ProtocolVersion
        /// (saves name their cards; Docs/UpgradePools.md step 4).
        public static readonly UpgradeDef[] All = Gather(new[]
        {
            // Common: small stat boosts
            new UpgradeDef { Rarity = Rarity.Common, Name = "Sharpened Rounds", Desc = "+10% damage", Apply = s => s.DmgMult += 0.1f },
            new UpgradeDef { Rarity = Rarity.Common, Name = "Quick Trigger", Desc = "+10% fire rate", FireRateCard = true, Apply = s => s.FireRateMult += 0.1f },
            new UpgradeDef { Rarity = Rarity.Common, MaxStacks = 4, Name = "Magnum Rounds", Desc = "Your shots are 15% bigger (area weapons: 15% wider areas)", Apply = s => s.ShotSizeMult += 0.15f },
            new UpgradeDef { Rarity = Rarity.Common, Name = "Light Boots", Desc = "+6% move speed", Apply = s => s.SpeedMult += 0.06f },
            new UpgradeDef { Rarity = Rarity.Common, Name = "Vitality", Desc = "+15 max HP", Apply = s => s.BonusHp += 15f },
            new UpgradeDef { Rarity = Rarity.Common, Name = "Mending", Desc = "Regenerate 1 HP per second", Apply = s => s.Regen += 1f },
            new UpgradeDef { Rarity = Rarity.Common, Name = "Focus", Desc = "-6% ability cooldowns", Apply = s => s.CdMult *= 0.94f },
            new UpgradeDef { Rarity = Rarity.Common, MaxStacks = 4, Name = "Reinforced Guard", Desc = "Your parry shield takes 25% more before it breaks", Apply = s => s.ParryCapacityMult += 0.25f },

            // Uncommon: larger stat boosts
            new UpgradeDef { Rarity = Rarity.Uncommon, Name = "Hollow Points", Desc = "+20% damage", Apply = s => s.DmgMult += 0.2f },
            new UpgradeDef { Rarity = Rarity.Uncommon, Name = "Hair Trigger", Desc = "+20% fire rate", FireRateCard = true, Apply = s => s.FireRateMult += 0.2f },
            new UpgradeDef { Rarity = Rarity.Uncommon, Name = "Sprinter", Desc = "+12% move speed", Apply = s => s.SpeedMult += 0.12f },
            new UpgradeDef { Rarity = Rarity.Uncommon, Name = "Fortitude", Desc = "+40 max HP", Apply = s => s.BonusHp += 40f },
            new UpgradeDef { Rarity = Rarity.Uncommon, Name = "Regeneration", Desc = "Regenerate 3 HP per second", Apply = s => s.Regen += 3f },
            new UpgradeDef { Rarity = Rarity.Uncommon, Name = "Clarity", Desc = "-15% ability cooldowns", Apply = s => s.CdMult *= 0.85f },
            new UpgradeDef { Rarity = Rarity.Uncommon, Name = "Thick Skin", Desc = "Take 10% less damage", MaxStacks = 3, Apply = s => s.DamageTaken *= 0.9f },
            new UpgradeDef { Rarity = Rarity.Uncommon, Role = Role.Tank, MaxStacks = 4, Name = "Iron Plates", Desc = "Ironhide holds 15 more (half that with Shared Plating)",
                Apply = s => s.IronBonus += Game.IronPlatesBonus },
            new UpgradeDef { Rarity = Rarity.Uncommon, Role = Role.Tank, MaxStacks = 3, Name = "Quick Refit", Desc = "Ironhide starts refilling 0.5 s sooner and refills 25% faster",
                Apply = s => { s.IronDelayCut += Game.IronRefitCut; s.IronRegenMult += Game.IronRefitRegen; } },
            new UpgradeDef { ShieldCard = true, Rarity = Rarity.Uncommon, MaxStacks = 2, Name = "Wide Guard", Desc = "Your parry shield covers a 30% wider arc", Apply = s => s.ParryArcMult += 0.3f },

            // Rare: ability upgrades and weapon mods
            new UpgradeDef { Rarity = Rarity.Rare, MaxStacks = UseSlots, PicksSlot = true, Name = "Extra Use", Desc = "+1 use for one ability: you choose which (1st, 2nd, 3rd or 4th)" },
            new UpgradeDef { Rarity = Rarity.Rare, Unoffered = true, Name = "Extra Use: 1st Ability", Desc = "Your 1st ability gets +1 use", Apply = s => s.UseBonus[0]++ },
            new UpgradeDef { Rarity = Rarity.Rare, Unoffered = true, Name = "Extra Use: 2nd Ability", Desc = "Your 2nd ability gets +1 use", Apply = s => s.UseBonus[1]++ },
            new UpgradeDef { Rarity = Rarity.Rare, Unoffered = true, Name = "Extra Use: 3rd Ability", Desc = "Your 3rd ability gets +1 use", Apply = s => s.UseBonus[2]++ },
            new UpgradeDef { Rarity = Rarity.Rare, Unoffered = true, Name = "Extra Use: 4th Ability", Desc = "Your 4th ability gets +1 use", Apply = s => s.UseBonus[3]++ },
            new UpgradeDef { Rarity = Rarity.Rare, Role = Role.Healer, MaxStacks = 2, Name = "Sanctuary", Desc = "Aura reaches 40% farther and heals allies twice as fast; it heals you +1 HP/s",
                Apply = s => { s.AuraRangeMult += 0.4f; s.AuraHealMult += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Role = Role.Tank, MaxStacks = 1, Name = "Shared Plating", Desc = "Halve your Ironhide (Iron Plates count half from now on); every other player gets a 25 shield that works like Ironhide and never changes",
                Apply = s => s.SharedPlating = true },
            new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Rare, MaxStacks = 3, Name = "Multishot", Desc = "+1 projectile: upgrades your weapon in its own way", Apply = s => s.ExtraShots += 1 },
            new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Rare, MaxStacks = 3, Name = "Barrage", Desc = "Every shot also fires a copy fanned out to the side, at 60% damage. Stack it into a wall of bullets",
                Apply = s => s.Fan += 1, ByKind = WeaponMods.Kinds(WeaponKind.Melee, new KindEffect { Desc = "Every swing also throws a sword wave, fanned out to the side. Stack it into a wall of steel" }) },
            new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Rare, MaxStacks = 2, Name = "Piercing Rounds", Desc = "Shots pass through two more enemies. Weapons whose shots already pass through everything, or that have none, reach 15% farther instead", Apply = s => s.Pierce += 2,
                ByKind = WeaponMods.Kinds(WeaponKind.Melee, new KindEffect { Desc = "Your swings reach 15% farther per stack, and sword waves pass through more enemies" }) },
            new UpgradeDef { ShieldCard = true, Rarity = Rarity.Rare, MaxStacks = 2, Name = "Riposte", Desc = "Perfect-parry window is 0.12 s longer and reflected shots deal double damage",
                Apply = s => { s.PerfectBonus += 0.12f; s.ReflectMult += 1f; } },
            new UpgradeDef { ShieldCard = true, Rarity = Rarity.Rare, MaxStacks = 2, Name = "Counterstance", Desc = "A perfect parry gives +50% fire rate for 2.5 s",
                Apply = s => s.CounterFireRate += 0.5f },
            new UpgradeDef { ShieldCard = true, Rarity = Rarity.Rare, MaxStacks = 1, Name = "Light Guard", Desc = "You don't slow down while parrying", Apply = s => s.ParryNoSlow = true },

            // Very rare: a new 2nd, 3rd or 4th ability
            new UpgradeDef { Rarity = Rarity.VeryRare, Grants = AbilityId.Shockwave, Name = "Shockwave", Desc = "New ability: leap up and punch the floor. The shockwave runs out from you, erasing enemy bullets and shoving enemies back; nothing touches you in the air" },
            new UpgradeDef { Rarity = Rarity.VeryRare, Grants = AbilityId.Overdrive, Name = "Overdrive", Desc = "New ability: work your weapon up until it's red hot: double fire rate for 5 seconds" },
            new UpgradeDef { Rarity = Rarity.VeryRare, Grants = AbilityId.Blink, Name = "Blink", Desc = "New ability: turn into lightning and strike down at your cursor" },
            new UpgradeDef { Rarity = Rarity.VeryRare, Grants = AbilityId.Starburst, Name = "Starburst", Desc = "New ability: spin twice on the spot, throwing 24 heavy stars all round you" },
            new UpgradeDef { Rarity = Rarity.VeryRare, MaxStacks = 1, Name = "Phase Shift", Desc = "Your Dodge becomes Phase Shift: no dash, you turn to a ghost where you stand for 0.6 s. Shots and blows pass through you; you walk at half speed and can't shoot. 1.6 s cooldown",
                Apply = s => s.Dodge = DodgeKind.PhaseShift },
            new UpgradeDef { Rarity = Rarity.VeryRare, MaxStacks = 1, Name = "Grapple", Desc = "Your Dodge becomes a Grapple: fire a hook along your aim (420 px). Hold it on a wall, pillar, crate, heavy enemy or boss to swing round it, untouchable, reeling in; a move key along the swing speeds it up. Let go to fly off with all that speed. A light enemy is yanked to you and stunned. 2.2 s cooldown, from letting go; a miss costs none",
                Apply = s => s.Dodge = DodgeKind.Grapple },
            new UpgradeDef { Rarity = Rarity.VeryRare, MaxStacks = 1, Name = "Maelstrom", Desc = "Your Parry becomes a Maelstrom: while you hold it, enemy shots near you bend in and circle you (up to 8). Let go and they're flung along your aim as needles, 50% harder. No perfect parry; it doesn't stop blows",
                Apply = s => s.Parry = ParryKind.Maelstrom },
            new UpgradeDef { Rarity = Rarity.VeryRare, MaxStacks = 1, Name = "Bubble", Desc = "Your Parry becomes the Bubble: a dome all round you. Enemy shots inside it crawl at a quarter speed, melee enemies are pushed out, and it soaks 60 before it breaks. No perfect parry; you move at full speed",
                Apply = s => s.Parry = ParryKind.Bubble },
            new UpgradeDef { Rarity = Rarity.VeryRare, Grants = AbilityId.Turret, Name = "Turret", Desc = "New ability: whistle for a turret on four legs. It keeps at your side and shoots for 10 seconds" },

            // Legendary: unique weapon upgrades, only from killing bosses (three per boss).
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Warden, MaxStacks = 3, Name = "Warden's Guard",
                Desc = "One of the Warden's riot guards switches sides: it follows you and fights for you with its baton (+1 guard per stack). If it falls, another arrives 15 s later",
                Apply = s => s.Guards += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Warden, Grants = AbilityId.StunGun, Name = "Stun Gun",
                Desc = "New ability: draw a stun gun with 6 barbs on wires. Stop shooting and every enemy wired up is stunned at once. The cooldown starts once they're all fired" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Warden, MaxStacks = 3, Name = "Searchlight",
                Desc = "A searchlight follows your cursor: enemies in it take 25% more damage from everyone, and one held in it for 2 s is stunned for 1 s. More stacks: a wider light, then +40%",
                Apply = s => s.Searchlight += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.HiveQueen, MaxStacks = 3, Name = "Hive Drones",
                Desc = "Two of the Queen's drones switch sides: they circle you and block bullets. After each of your kills one flies out to sting the nearest enemy (3 x 20), then comes home and heals you 4; while you hit a boss, one goes every 3 s. Each stack adds a drone, and another flies out each time",
                Apply = s => s.HiveDrones += s.HiveDrones == 0 ? 2 : 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.HiveQueen, Grants = AbilityId.RoyalDive, Name = "Royal Dive",
                Desc = "New ability: the Queen's dive. Leap (untouchable) and crash down at your cursor, hurting and knocking back everything there, and leave a honey pool that slows enemies and heals allies" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.HiveQueen, MaxStacks = 3, Name = "Bomber Escort",
                Desc = "Every 5 s one of the Queen's bombers flies from you to the toughest enemy within 400 px and bursts on it (55 damage within 70 px). +1 bomber per stack",
                Apply = s => s.Bombers += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Unoffered = true, MaxStacks = 3, Name = "Swarm Rounds", Desc = "Your shots split into 3 smaller shots when they hit. With nothing else near, the swarm bites the enemy hit instead",
                Apply = s => s.SplitShots += 3 },
            new UpgradeDef { Rarity = Rarity.Legendary, Unoffered = true, MaxStacks = 3, Name = "Royal Jelly", Desc = "Every hit heals you 1 HP (up to 10 HP per second)",
                Apply = s => s.Lifesteal += 1f },
            new UpgradeDef { Rarity = Rarity.Legendary, Unoffered = true, MaxStacks = 3, Name = "Brood Mother", Desc = "40% of your kills spawn a mini-turret for 6 seconds, and hitting a boss spawns one every 8 seconds. More stacks, more turrets from kills",
                Apply = s => s.BroodChance += 0.4f },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.ReaperOfDusk, MaxStacks = 3, Name = "Twin Scythes",
                Desc = "Two of the Reapers' scythes circle you in opposite directions, cutting enemies they pass (11) and slicing small enemy bullets out of the air. Every 1.6 s each reaps out at the nearest enemy within 240 px and flies back. 2nd stack: faster (every 1.1 s); 3rd: a third scythe",
                Apply = s => s.TwinScythes += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.ReaperOfDusk, MaxStacks = 3, Name = "Final Reap",
                Desc = "When your hit leaves an enemy below 25% health, a phantom scythe reaps it and heals you 3 (not bosses). Your hits on a boss below 40% health deal double damage. More stacks: reap below 30%, then 35%; bosses x2.5, then x3",
                Apply = s => { s.ReapBelow += s.ReapBelow == 0f ? 0.25f : 0.05f; s.ReapBossBonus += s.ReapBossBonus == 0f ? 1f : 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.ReaperOfDusk, Grants = AbilityId.ScytheThrow, Name = "Scythe Throw",
                Desc = "New ability: throw both Reapers' scythes, one to each side. Their loops cross at your cursor, each cuts everything on its way, and catching them takes 40% off the cooldown" },
            new UpgradeDef { Rarity = Rarity.Legendary, Unoffered = true, MaxStacks = 3, Name = "Executioner", Desc = "Double damage to enemies below 50% health",
                Apply = s => s.ExecuteBonus += 1f },
            new UpgradeDef { Rarity = Rarity.Legendary, Unoffered = true, MaxStacks = 3, Name = "Twin Fang", Desc = "40% chance for each hit to deal double damage",
                Apply = s => s.CritChance += 0.4f },
            new UpgradeDef { Rarity = Rarity.Legendary, Unoffered = true, MaxStacks = 3, Name = "Soul Harvest", Desc = "Every kill heals you 5 HP",
                Apply = s => s.KillHeal += 5f },
            new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Legendary, Boss = EnemyType.Singularity, MaxStacks = 3, Name = "Collapse Rounds", Desc = "Shots implode on impact, hurting enemies nearby (and the enemy hit, at half)",
                Apply = s => s.ImpactSplash += 45f },
            new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Legendary, Boss = EnemyType.Singularity, MaxStacks = 3, Name = "Graviton Rounds", Desc = "Enemies you hit are slowed by 40% for 2 seconds, and slowed enemies take 15% more damage from you",
                Apply = s => { s.SlowOnHit = Math.Min(0.7f, s.SlowOnHit + 0.4f); s.SlowedBonus += 0.15f; } },
            new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Legendary, Boss = EnemyType.Singularity, MaxStacks = 3, Name = "Dark Matter", Desc = "Shots pierce 1 more enemy and deal 25% more damage",
                Apply = s => { s.Pierce += 1; s.DmgMult += 0.25f; } },  // (was 35%: the best card everywhere, Nov 30 balance audit)

        }, WeaponMods.Cards(), ClassAbilityCards(), Milestones(), VectorCards(), Game.SoldierCards, Game.ElementalistCards, Game.SummonerCards,
            Game.KnightCards, Game.NinjaCards, Game.HemomancerCards, Game.EngineerCards, Game.SoldierCallingCards, Game.ArcanistCards,
            Game.LateBossCards);  // the last six bosses' legendaries (LateLoot.cs)

        /// Every weapon mod (below legendary) this place offers that you can still take, to choose from; null if none.
        /// The after-boss pick (Offers.BossMod, the default) offers none since Dec 2.
        public static int[] ModOffer(OfferCtx c, OfferSpec spec = null)
        {
            spec = spec ?? Offers.BossMod;
            var ids = new List<int>();
            for (int id = 0; id < All.Length; id++)
                if (All[id].Kind == CardKind.WeaponMod && All[id].Rarity < Rarity.Legendary && Offerable(id, c, spec))
                    ids.Add(id);
            return ids.Count > 0 ? ids.ToArray() : null;
        }

        /// The three legendaries for a boss (topped up from other bosses' if you've maxed some out).
        public static int[] LegendaryOffer(Random rng, EnemyType boss, OfferCtx c, OfferSpec spec = null)
        {
            spec = spec ?? Offers.BossLegendary;
            var own = new List<int>();
            var others = new List<int>();
            for (int id = 0; id < All.Length; id++)
            {
                if (All[id].Rarity != Rarity.Legendary || !Offerable(id, c, spec))
                    continue;
                if (All[id].Boss == boss)
                    own.Add(id);
                else
                    others.Add(id);
            }
            while (own.Count < 3 && others.Count > 0)
            {
                int k = rng.Next(others.Count);
                own.Add(others[k]);
                others.RemoveAt(k);
            }
            while (own.Count < 3)
                own.Add(own.Count > 0 ? own[0] : 0);  // everything maxed: unreachable in practice
            return new[] { own[0], own[1], own[2] };
        }

        /// The card text for this weapon: Multishot and Barrage in its own words, the weapon mods (and other cards with a
        /// ByKind row) as WeaponMods says.
        public static string DescFor(UpgradeDef u, WeaponDef weapon) => KeyText.Fill(DescForStock(u, weapon));

        static string DescForStock(UpgradeDef u, WeaponDef weapon)
        {
            if (weapon == null)
                return u.Desc;
            if (u.Name == "Multishot" && weapon.ExtraDesc != null)
                return weapon.Name + ": " + weapon.ExtraDesc;
            if (u.Name == "Barrage" && weapon.BarrageDesc != null)
                return weapon.Name + ": " + weapon.BarrageDesc;
            return WeaponMods.DescFor(u, weapon) ?? u.Desc;  // the weapon's own words, then its kind's (WeaponMods.cs)
        }

        public static Rgba RarityColor(Rarity r) => LookColor((CardLook)r);

        /// The colour of a look: a rarity's, the weapon mods' teal or the milestones' gold.
        public static Rgba LookColor(CardLook l)
        {
            switch (l)
            {
                case CardLook.Uncommon: return new Rgba(0.35f, 0.9f, 0.4f);
                case CardLook.Rare: return new Rgba(0.35f, 0.6f, 1f);
                case CardLook.VeryRare: return new Rgba(0.8f, 0.4f, 1f);
                case CardLook.Legendary: return new Rgba(1f, 0.6f, 0.15f);
                case CardLook.WeaponMod: return new Rgba(0.25f, 0.95f, 0.85f);
                case CardLook.Milestone: return Rgba.Gold;
                default: return new Rgba(0.85f, 0.85f, 0.9f);
            }
        }

        public static string LookName(CardLook l) => l == CardLook.VeryRare ? "VERY RARE" : l == CardLook.WeaponMod ? "WEAPON MOD" : l.ToString().ToUpperInvariant();

        /// How this card is shown: a milestone card gold, a weapon mod (below legendary) teal, else its rarity.
        public static CardLook Look(UpgradeDef u) =>
            IsMilestone(u) ? CardLook.Milestone : u.Kind == CardKind.WeaponMod && u.Rarity < Rarity.Legendary ? CardLook.WeaponMod : (CardLook)u.Rarity;

        public static Rgba ColorOf(UpgradeDef u) => LookColor(Look(u));

        /// The card's tag: "RARE", "WEAPON MOD", "MILESTONE", ...
        public static string TagOf(UpgradeDef u) => LookName(Look(u));

        public static bool IsWeaponMod(UpgradeDef u) => u.Kind == CardKind.WeaponMod;

        /// A milestone pool card (offered by the milestone pick only).
        public static bool IsMilestone(UpgradeDef u) => Sources(u) == CardSource.Milestone;

        /// Every source but the milestone pick, which offers only the cards given it (UpgradeDef.From).
        public const CardSource AnySource = CardSource.LevelUp | CardSource.Shop | CardSource.ArmsDealer | CardSource.Chest | CardSource.Boss | CardSource.Prize;

        /// Where this card may come from: its From, else any source but the milestone pick. What each place offers
        /// (which kinds, which odds) is its OfferSpec (Offers in OfferSpecs.cs).
        public static CardSource Sources(UpgradeDef u) => u.From != CardSource.None ? u.From : AnySource;

        public static bool Comes(UpgradeDef u, CardSource from) => (Sources(u) & from) != 0;

        /// Can this place offer this card to this player: it wants the card, and they can take it.
        public static bool Offerable(int id, OfferCtx c, OfferSpec spec) => spec.Wants(All[id]) && Available(id, c);

        /// Who a card is limited to, for the dev tools: "Knight", "Spirit Chalk", "Knight · 2 weapons", or "".
        public static string FilterNote(UpgradeDef u)
        {
            string kit = u.Kit.HasValue ? u.Kit.Value.ToString() : "";
            string weapons = u.Weapons == null ? "" : u.Weapons.Length == 1 && Defs.WeaponOf(u.Weapons[0]) != null
                ? Defs.WeaponOf(u.Weapons[0]).Name : u.Weapons.Length + " weapons";
            return kit.Length > 0 && weapons.Length > 0 ? kit + " · " + weapons : kit + weapons;
        }

        public static int Count(List<int> taken, int id)
        {
            int n = 0;
            foreach (int t in taken)
                if (t == id)
                    n++;
            return n;
        }

        /// The very rare class ability cards: for every role and class, a card for each of its 1st abilities. A
        /// player is offered the two they didn't pick (see Available).
        static UpgradeDef[] ClassAbilityCards()
        {
            var all = new List<UpgradeDef>();
            foreach (var id in FirstAbilities.Concat(FourthAbilities.Where(f => f != AbilityId.None)).Distinct())  // (a stand-in fills several places: one card)
            {
                var a = Ability(id);
                all.Add(new UpgradeDef
                {
                    Rarity = Rarity.VeryRare, Grants = id, ClassAbility = true, Weight = 3, Name = a.Name, Desc = a.Desc,
                });
            }
            return all.ToArray();
        }

        /// The Expanding arena's vector cards (Docs/VectorBuilding.md).
        static UpgradeDef[] VectorCards() => new[]
        {
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 3, NeedsExpanding = true, Name = "Architect", Desc = "Gain 20 vectors now (the Expanding arena)", VectorsNow = 20, Apply = s => { } },
        };

        /// The milestone pool and the Milestone Compass.
        static UpgradeDef[] Milestones() => new[]
        {
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 5, Name = "Scholar", Desc = "Gain 15% more XP per stack", Apply = s => s.XpMult += 0.15f },
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 5, Name = "Second Helping", Desc = "10% chance a level-up gives an extra pick", Apply = s => s.ExtraPickChance += 0.1f },
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 2, Name = "Wide Choice", Desc = "+1 card in every level-up offer (max 2)", Apply = s => s.OfferExtra += 1 },
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 4, Name = "Reroll Cache", Desc = "Gain 3 rerolls now, and 1 more after every boss", RerollsNow = 3, Apply = s => s.BossRerolls += 1 },
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 5, Name = "Fortune", Desc = "Rarer cards turn up 8% more often", Apply = s => s.RarityLuck += 0.08f },
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 5, Name = "Iron Constitution", Desc = "+25 max HP", Apply = s => s.BonusHp += 25f },
            new UpgradeDef { Rarity = Rarity.VeryRare, From = CardSource.Milestone, MaxStacks = 5, Name = "Quickening", Desc = "-4% ability cooldowns", Apply = s => s.CdMult *= 0.96f },
            // A normal very rare card: milestone offers can turn up between the milestone levels.
            new UpgradeDef { Rarity = Rarity.VeryRare, MaxStacks = 3, Name = "Milestone Compass", Desc = "Each level-up has a 5% chance to also offer a milestone pick", Apply = s => s.MilestoneChance += 0.05f },
        };

        /// Joins the card lists into Upgrades.All. Saves find cards by name, so every name must be unique.
        static UpgradeDef[] Gather(params UpgradeDef[][] lists)
        {
            var all = new List<UpgradeDef>();
            var names = new HashSet<string>();
            foreach (var list in lists)
                foreach (var u in list)
                {
                    if (!names.Add(u.Name))
                        throw new InvalidOperationException("Two upgrade cards are named " + u.Name + ": saves find cards by name");
                    all.Add(u);
                }
            return all.ToArray();
        }

        /// A milestone pick: up to three cards from the milestone pool (not the ones you've maxed out), or null if none are left.
        public static int[] MilestoneOffer(Random rng, OfferCtx c)
        {
            var spec = Offers.Milestone;
            var ids = new List<int>();
            for (int id = 0; id < All.Length; id++)
                if (Offerable(id, c, spec))
                    ids.Add(id);
            if (ids.Count == 0)
                return null;
            var offer = new List<int>();
            while (offer.Count < spec.Count && ids.Count > 0)
            {
                int k = rng.Next(ids.Count);
                offer.Add(ids[k]);
                ids.RemoveAt(k);
            }
            return offer.ToArray();
        }

        /// Which role-and-class slot (an index, not a Kit) a Space ability belongs to (each belongs to exactly one), or -1.
        static int SlotOf(AbilityId id)
        {
            int i = -1;
            for (int k = 0; k < FirstAbilities.Length && i < 0; k++)
                if (FirstAbilities[k] == id && !spaceGaps.Contains(k))
                    i = k;  // (its own place, not one it stands in for)
            if (i < 0 && id != AbilityId.None)
                return Array.IndexOf(FourthAbilities, id);  // a 4th ability: the same role-and-class index
            return i < 0 ? -1 : i / FirstAbilityChoices;
        }

        /// Do you have this ability: as your 1st ability, or from a card that put it on the 2nd, 3rd or 4th?
        public static bool HasAbility(AbilityId id, AbilityId roleAbility, List<int> taken)
        {
            if (id == roleAbility)
                return true;
            foreach (int t in taken)
                if (All[t].Grants == id)
                    return true;
            return false;
        }

        public const int UseSlots = 4;  // the 1st, 2nd, 3rd and 4th abilities

        /// The card behind an Extra Use pick on this ability (0 the 1st ability, 1 the 2nd, 2 the 3rd, 3 the 4th).
        public static int UseCard(int slot)
        {
            string n = "Extra Use: " + (slot == 0 ? "1st" : slot == 1 ? "2nd" : slot == 2 ? "3rd" : "4th") + " Ability";
            return Array.FindIndex(All, x => x.Name == n);
        }

        /// How many Extra Use picks these cards hold.
        public static int UsesTaken(List<int> taken)
        {
            int n = 0;
            for (int k = 0; k < UseSlots; k++)
                n += Count(taken, UseCard(k));
            return n;
        }

        /// Can this upgrade be offered to a player with these picks and role?
        public static bool Available(int id, OfferCtx c)
        {
            Role role = c.Role;
            AbilityId roleAbility = c.FirstAbility;
            List<int> taken = c.Taken;
            var u = All[id];
            if (u.Unoffered)
                return false;
            if (!Game.SwapAvailable(u, taken))
                return false;  // one swap per move; shield cards leave with a Parry swap (MoveSwaps.cs)
            if (u.NeedsExpanding && !c.Expanding)
                return false;  // the vector cards are for the Expanding arena
            if (u.Weapons != null && (!c.Weapon.HasValue || Array.IndexOf(u.Weapons, c.Weapon.Value) < 0))
                return false;
            if (c.Weapon.HasValue && WeaponMods.Off(u, Defs.WeaponOf(c.Weapon.Value)))
                return false;  // it would do nothing for your weapon (WeaponMods.cs)
            if (u.FireRateCard && c.Weapon.HasValue && WeaponMods.IgnoresFireRate.Contains(c.Weapon.Value))
                return false;  // a held weapon with no fire rate to speed up
            if (u.Kit.HasValue && !c.HasKit(u.Kit.Value))
                return false;
            if (u.Role.HasValue && u.Role.Value != role)
                return false;
            if (u.RequiresAbility != AbilityId.None && u.RequiresAbility != c.Ult && !HasAbility(u.RequiresAbility, roleAbility, taken))
                return false;
            if (u.Calling != CallingId.None)
            {
                var have = CallingOf(taken);
                if (u.CallingTier == 1 ? have != CallingId.None : have != u.Calling)
                    return false;  // one Calling a run; its cards only once you have it
                if (u.CallingTier == 3 && !CallingCardsHeld(u.Calling, taken))
                    return false;  // the capstone: once both tier 2 cards are held
            }
            if (u.ClassAbility && (u.Grants == roleAbility || SlotOf(u.Grants) != SlotOf(roleAbility)))
                return false;  // only your own class's other two 1st abilities
            if (u.PicksSlot && UsesTaken(taken) >= UseSlots)
                return false;  // one per key
            if (Count(taken, id) >= (u.Grants != AbilityId.None ? 1 : u.MaxStacks))
                return false;  // each 2nd–4th ability can only be owned once
            int grants = 0;
            foreach (int t in taken)
                if (All[t].Grants != AbilityId.None)
                    grants++;
            int own = role == Role.Wildcard ? 1 : 0;  // a Wildcard ability already sits on one of the 2nd–4th ability slots
            if (u.Grants != AbilityId.None && grants + own >= CardAbilitySlots)
                return false;
            return true;
        }

        /// One upgrade of this rarity this player could take (falling back to lower rarities), or -1. (Chests, Props.cs.)
        public static int RandomOfRarity(Random rng, Rarity want, OfferCtx c, OfferSpec spec = null)
        {
            spec = spec ?? Offers.Chest;
            var candidates = new List<int>();
            for (int r = (int)want; r >= 0; r--)
            {
                candidates.Clear();
                for (int id = 0; id < All.Length; id++)
                    if ((int)All[id].Rarity == r && Offerable(id, c, spec))
                        for (int k = 0; k < WeightOf(id, c); k++)
                            candidates.Add(id);
                if (candidates.Count > 0)
                    return candidates[rng.Next(candidates.Count)];
            }
            return -1;
        }

        /// A challenge room's prize: three cards, each rare or very rare (Challenges.cs).
        public static int[] PrizeOffer(Random rng, OfferCtx c) => Offer(rng, c, Offers.Prize, 0);

        /// Roll three different upgrades. Higher levels make rare cards a bit likelier.
        public static int[] RollOffer(Random rng, OfferCtx c, int level) => Offer(rng, c, Offers.LevelUp, level);

        /// One place's offer (OfferSpec): its odds (or the level-up odds: higher levels make rare cards a bit likelier, and
        /// Fortune more), its size (or the level-up size), different cards of the kinds it wants; then the build-card slot
        /// and the level-5 Calling where it has them.
        public static int[] Offer(Random rng, OfferCtx c, OfferSpec spec, int level)
        {
            var st = Compute(c.Taken);  // Fortune (rarer cards) and Wide Choice (more cards) are milestone upgrades
            float[] odds = spec.Odds;
            if (odds == null)
            {
                float veryRare = Math.Min(10f, 3f + level * 0.5f) * (1f + st.RarityLuck);
                float rare = Math.Min(22f, 11f + level * 0.8f) * (1f + st.RarityLuck);
                odds = new[] { 55f, 28f * (1f + st.RarityLuck), rare, veryRare };
            }
            var offer = RollWeighted(rng, c, odds, spec.Count > 0 ? spec.Count : OfferSize(c, st), spec);
            if (!spec.BuildSlot)
                return offer;
            return WithBuildCard(rng, c, level == Game.CallingGuaranteeLevel ? WithCalling(rng, c, offer, spec) : offer, spec);  // (a Calling is a build card itself)
        }

        /// How many cards a level-up offer shows: three, plus Wide Choice, Field Training (Soldier.cs) and Hearty Appetite (BossPerks.cs), five at most.
        public static int OfferSize(OfferCtx c, Stats st = null) =>
            3 + Math.Min(2, (st ?? Compute(c.Taken)).OfferExtra + (c.FieldTraining ? Game.FieldTrainingCards : 0) + (c.HeartyAppetite ? 1 : 0));

        /// A card for your build (your class, weapon or abilities), not one every class shares.
        public static bool BuildCard(UpgradeDef u) =>
            u.Kit.HasValue || u.Weapons != null || u.RequiresAbility != AbilityId.None || u.ClassAbility || u.CallingTier > 0;

        /// The build-card slot (Nov 30 gameplay audit: 72-83% of offered cards were the shared stat cards): an offer with no
        /// card for your build swaps its commonest card for a build card of that rarity, or the nearest one that has one (lower
        /// first). Most build cards are Rare, so the slot often brings one rarer card; Fortune and the level odds still roll the rest.
        static int[] WithBuildCard(Random rng, OfferCtx c, int[] offer, OfferSpec spec)
        {
            if (offer.Length == 0)
                return offer;
            int slot = 0;
            for (int i = 0; i < offer.Length; i++)
            {
                if (BuildCard(All[offer[i]]))
                    return offer;
                if (All[offer[i]].Rarity < All[offer[slot]].Rarity)
                    slot = i;
            }
            var want = All[offer[slot]].Rarity;
            if (want > Rarity.VeryRare)
                return offer;
            var pool = new List<int>();
            foreach (int step in new[] { 0, -1, -2, -3, 1, 2, 3 })
            {
                int r = (int)want + step;
                if (r < 0 || r > (int)Rarity.VeryRare)
                    continue;
                for (int id = 0; id < All.Length; id++)
                    if ((int)All[id].Rarity == r && BuildCard(All[id]) && Array.IndexOf(offer, id) < 0 && Offerable(id, c, spec))
                        for (int k = 0; k < WeightOf(id, c); k++)
                            pool.Add(id);
                if (pool.Count > 0)
                    break;
            }
            if (pool.Count > 0)
                offer[slot] = pool[rng.Next(pool.Count)];
            return offer;
        }

        /// The Calling guarantee (Docs/Callings.md): a level-5 offer to someone with Summoner cards and no Calling yet
        /// shows one, in place of its last card.
        static int[] WithCalling(Random rng, OfferCtx c, int[] offer, OfferSpec spec)
        {
            if (offer.Length == 0 || CallingOf(c.Taken) != CallingId.None)
                return offer;
            foreach (int id in offer)
                if (All[id].CallingTier == 1)
                    return offer;
            var callings = new List<int>();
            for (int id = 0; id < All.Length; id++)
                if (All[id].CallingTier == 1 && Offerable(id, c, spec))
                    for (int k = 0; k < WeightOf(id, c); k++)
                        callings.Add(id);
            if (callings.Count > 0)
                offer[offer.Length - 1] = callings[rng.Next(callings.Count)];
            return offer;
        }

        /// How many times a card counts in its rarity's draw: its Weight, doubled for a Calling that suits your role.
        static int WeightOf(int id, OfferCtx c)
        {
            var u = All[id];
            return u.Weight * (u.CallingTier == 1 && Game.CallingRole(u.Calling) == c.Role ? 2 : 1);
        }

        /// The run's Calling, from the cards taken (None: not yet).
        public static CallingId CallingOf(List<int> taken)
        {
            foreach (int t in taken)
                if (All[t].CallingTier == 1)
                    return All[t].Calling;
            return CallingId.None;
        }

        /// Does this player hold every tier 2 card of this Calling (the capstone's condition)?
        static bool CallingCardsHeld(CallingId calling, List<int> taken)
        {
            for (int id = 0; id < All.Length; id++)
                if (All[id].Calling == calling && All[id].CallingTier == 2 && !taken.Contains(id))
                    return false;
            return true;
        }

        internal static int[] RollWeighted(Random rng, OfferCtx c, float[] weights, int count, OfferSpec spec = null)  // (internal: the contentfuzz odds test, Upgrades tests)
        {
            spec = spec ?? Offers.LevelUp;
            var offer = new int[count];
            var used = new List<int>();
            for (int i = 0; i < offer.Length; i++)
            {
                float roll = (float)rng.NextDouble() * (weights[0] + weights[1] + weights[2] + weights[3]);
                int rarity = 0;
                while (rarity < 3 && roll >= weights[rarity])
                {
                    roll -= weights[rarity];
                    rarity++;
                }
                int pick = -1;
                // Try the rolled rarity first, then fall back to lower (and finally any) rarities.
                for (int r = rarity; r >= -3 && pick < 0; r--)
                {
                    int want = r >= 0 ? r : -r;
                    var candidates = new List<int>();
                    for (int id = 0; id < All.Length; id++)
                        if ((int)All[id].Rarity == want && !used.Contains(id) && Offerable(id, c, spec))
                            for (int k = 0; k < WeightOf(id, c); k++)  // class ability cards count triple
                                candidates.Add(id);
                    if (candidates.Count > 0)
                        pick = candidates[rng.Next(candidates.Count)];
                }
                offer[i] = pick;
                used.Add(pick);
            }
            return Array.IndexOf(offer, -1) < 0 ? offer : Array.FindAll(offer, id => id >= 0);  // every pool spent: fewer cards, never a -1 (HostPick would index All[-1])
        }

        /// Your stats from your picks; with your weapon, each card gives what it does for that weapon (WeaponMods.ApplyFor).
        public static Stats Compute(List<int> taken, WeaponDef weapon = null)
        {
            var s = new Stats();
            var copies = new Dictionary<int, int>();
            foreach (int id in taken)
            {
                var apply = WeaponMods.ApplyFor(All[id], weapon);
                if (apply == null)
                    continue;
                int n;
                copies.TryGetValue(id, out n);
                copies[id] = ++n;
                float f = CopyStrength(All[id], n);
                if (f >= 0.999f)
                {
                    apply(s);
                    continue;
                }
                // Diminishing returns: this copy moves every number it touches only f of the way.
                var before = new float[statFloats.Length];
                for (int i = 0; i < statFloats.Length; i++)
                    before[i] = (float)statFloats[i].GetValue(s);
                apply(s);
                for (int i = 0; i < statFloats.Length; i++)
                {
                    float after = (float)statFloats[i].GetValue(s);
                    if (after != before[i])
                        statFloats[i].SetValue(s, before[i] + (after - before[i]) * f);
                }
            }
            return s;
        }

        static readonly System.Reflection.FieldInfo[] statFloats = Array.FindAll(typeof(Stats).GetFields(), fi => fi.FieldType == typeof(float));

        /// Diminishing returns (Docs/PowerStacking.md, owner Nov 2026): the cards you can take any number of times (the
        /// plain stat cards: no MaxStacks) give each extra copy a bit less: copy n is worth 1 / (1 + DiminishStep x (n - 1))
        /// of the first (100%, 80%, 67%, 57%, 50%, ...). Fourteen Hair Triggers come to +128% fire rate, not +280%.
        /// Cards with a stack limit are already held in check and keep full strength.
        public const float DiminishStep = 0.25f;

        public static bool Diminishes(UpgradeDef u) => u.MaxStacks >= 99 && u.Apply != null;

        public static float CopyStrength(UpgradeDef u, int copy) => Diminishes(u) && copy > 1 ? 1f / (1f + DiminishStep * (copy - 1)) : 1f;

        /// "Copy 3: 67% strength" for an offer of a card you already have (empty for a first copy or a capped card).
        public static string CopyNote(UpgradeDef u, List<int> taken)
        {
            int idx = Array.IndexOf(All, u), have = 0;
            foreach (int t in taken)
                if (t == idx)
                    have++;
            if (have == 0 || !Diminishes(u))
                return "";
            return "Copy " + (have + 1) + ": " + Math.Round(CopyStrength(u, have + 1) * 100f) + "% strength";
        }
    }
}
