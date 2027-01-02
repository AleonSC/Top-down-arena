using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Elementalist's class definition: its weapons, ability cards and abilities (their casts are in KitAbility,
    /// Minions.cs; their weapons fire in KitWeapons.cs).
    public partial class Game
    {
        /// The Elementalist (Kit.Elementalist): weapons in FireKitWeapon (KitWeapons.cs), abilities in KitAbility (Minions.cs). See KitDef (Classes.cs) for what each hook does.
        internal static readonly KitDef ElementalistKit = new KitDef
        {
            Id = Kit.Elementalist, Name = "Elementalist", Icon = "class_elementalist", HpMult = 0.85f,
            Blurb = "Spells of fire, frost, lightning, water, wind, earth and light. Elements combine: soaked enemies conduct lightning, earth cracks enemies so they take more damage (and frozen ones shatter), light dazzles them so their shots go wide. Big area damage, at 85% health.",
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireKitWeapon(p, aim, dir, muzzle, dmg, extra),
        };

        /// The Elementalist's weapons (Kit.Elementalist; fired in FireKitWeapon).
        /// Each entry's Kit, Role and Choice place it in the lobby (Defs.Weapons gathers every class's list).
        internal static readonly WeaponDef[] ElementalistWeapons =
        {
            // Tank
            FlamethrowerDef(),
            FrostLanceDef(),
            WindClashDef(),
            StormHammerDef(),
            // Healer
            RadiantOrbDef(),
            ChainLightDef(),
            NimbusDef(),
            StaticShockDef(),
            // DPS
            FireballDef(),
            ArcLightningDef(),
            IceShardsDef(),
            StonespearDef(),
            // The Flamethrower's variants (Variants.cs; ElementGuns.cs)
            WaterGunDef(),
            GaleGunDef(),
            // The Fireball's variants (Variants.cs; ElementBalls.cs)
            WaterballDef(),
            EarthballDef(),
        };

        /// The Elementalist's own upgrade cards: Rare upgrades of its 1st abilities (RequiresAbility), and cards for its weapons
        /// (Weapons) or the whole class (Kit). Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] ElementalistCards =
        {
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Aeroaegis, MaxStacks = 2, Name = "Eye of the Storm", Desc = "Aeroaegis's vortex lasts 1.5 s longer and the bullets it reflects hit 50% harder",
                Apply = s => { s.AegisBonusTime += 1.5f; s.AegisReflectBonus += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Flood, MaxStacks = 2, Name = "High Tide", Desc = "Flood spreads 25% wider and lasts 2 s longer",
                Apply = s => { s.FloodRadiusMult += 0.25f; s.FloodBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.FrostNova, MaxStacks = 2, Name = "Permafrost", Desc = "Frost Nova freezes 1 s longer and reaches 30% farther",
                Apply = s => { s.NovaFreezeBonus += 1f; s.NovaRangeMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.FlameWall, MaxStacks = 2, Name = "Inferno", Desc = "Flame Wall stands 2 s longer and burns 50% hotter",
                Apply = s => { s.FlameWallBonusTime += 2f; s.FlameWallBurnMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.HealingRain, MaxStacks = 2, Name = "Monsoon", Desc = "Healing Rain is 40% wider and heals 40% more",
                Apply = s => { s.RainRadiusMult += 0.4f; s.RainHealMult += 0.4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.GustGate, MaxStacks = 2, Name = "Jet Stream", Desc = "Gust Gate's ring lasts 3 s longer, and its speed boost 1 s longer",
                Apply = s => { s.GustLifeBonus += 3f; s.GustBoostBonus += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.LumenWard, MaxStacks = 2, Name = "Dawnlight", Desc = "Lumen Ward shines 2 s longer and heals 30% more",
                Apply = s => { s.LumenBonusTime += 2f; s.LumenHealMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Meteor, MaxStacks = 2, Name = "Cataclysm", Desc = "Meteor hits 50% harder and 30% wider",
                Apply = s => { s.MeteorDmgMult += 0.5f; s.MeteorRadiusMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Blizzard, MaxStacks = 2, Name = "Whiteout", Desc = "Blizzard is 40% bigger and lasts 2 s longer",
                Apply = s => { s.BlizzardRadiusMult += 0.4f; s.BlizzardBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.GaleWall, MaxStacks = 2, Name = "Momentum Bank", Desc = "Each shot Gale Wall catches adds 40% more damage to its blast",
                Apply = s => s.GaleChargeMult += 0.4f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.WaterWard, MaxStacks = 2, Name = "Deep Current", Desc = "Water Ward's splashes hit 40% harder, and its drops keep enemies wet 2 s longer",
                Apply = s => { s.WwDmgMult += 0.4f; s.WwWetBonus += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Tsunami, MaxStacks = 2, Name = "Riptide", Desc = "Tsunami's wave is 40% wider and enemies stay wet 4 s longer",
                Apply = s => { s.TsunamiWidthMult += 0.4f; s.WetBonusTime += 4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Elementalist, MaxStacks = 2, Name = "Arcane Surge", Desc = "Casting your 1st ability makes your weapon fire 25% faster for 3 s",
                Apply = s => { s.SurgeRate += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Flamethrower }, MaxStacks = 2, Name = "Napalm", Desc = "The Flamethrower's stream reaches 15% farther, and its burn is 40% hotter",
                Apply = s => { s.FlameReachMult += 0.15f; s.FlameBurnMult += 0.4f; } },
            new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FrostLance }, MaxStacks = 1, Name = "Rime Counter", Desc = "A perfect parry primes the Frost Lance's Rime Counter: the next step skips its wind-up and adds one more chill",
                Apply = s => s.RimeCounter = true },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FrostLance }, MaxStacks = 2, Name = "Glacier", Desc = "The Frost Lance reaches 20% farther, and its freezes last 0.6 s longer",
                Apply = s => { s.IceReachMult += 0.2f; s.IceFreezeBonus += 0.6f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.StormHammer }, MaxStacks = 2, Name = "Forked Thunder", Desc = "The Storm Hammer's lightning arcs to 1 more enemy, Ricochet bounces once more, and its arcs hit 40% harder",
                Apply = s => { s.ShockJumpBonus += 1; s.ShockArcMult += 0.4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.RadiantOrb }, MaxStacks = 2, Name = "Sunstone", Desc = "The Radiant Orb, its spike and Supernova are 30% bigger, and it heals 30% more",
                Apply = s => { s.OrbSizeMult += 0.3f; s.OrbHealMult2 += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ChainLight }, MaxStacks = 2, Name = "Prism", Desc = "Chain Light locks on from 20% farther, and its chain grows 1 link longer",
                Apply = s => { s.LiveReachMult += 0.2f; s.LiveLinkBonus += 1; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Nimbus }, MaxStacks = 2, Name = "Cloudburst", Desc = "The Nimbus's rain circle is 30% wider and heals 30% more",
                Apply = s => { s.RainSizeMult += 0.3f; s.RainHealMult2 += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Fireball }, MaxStacks = 2, Name = "Wildfire", Desc = "The Fireball's burn is 50% hotter and lasts 1 s longer",
                Apply = s => { s.FireballBurnMult += 0.5f; s.FireballBurnBonus += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ArcLightning }, MaxStacks = 2, Name = "Static Field", Desc = "Arc Lightning tags enemies 25% faster, and its stun lasts 0.2 s longer",
                Apply = s => { s.ArcChargeMult *= 0.75f; s.ArcStunBonus += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.IceShards }, MaxStacks = 2, Name = "Frozen Halo", Desc = "Ice Shards' orbit holds 2 more shards, and they launch at enemies 25% farther out",
                Apply = s => { s.OrbitExtra += 2; s.LaunchRangeMult += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Stonespear }, MaxStacks = 2, Name = "Tectonic", Desc = "The Stonespear raises one more spear a side, and its slam reaches 20% farther",
                Apply = s => { s.SsSideBonus += 1; s.SsSlamMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.WindClash }, MaxStacks = 2, Name = "Gale Force", Desc = "Wind Clash's moves reach 20% farther, and shove 30% harder",
                Apply = s => { s.WcReachMult += 0.2f; s.WcShoveMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.FlashFire, MaxStacks = 2, Name = "Backdraft", Desc = "Flash Fire reaches 20% farther, and what it leaves burning burns 50% hotter",
                Apply = s => { s.FfRadiusMult += 0.2f; s.FfBurnMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.RockGloves, MaxStacks = 2, Name = "Granite Knuckles", Desc = "Rock Gloves' punches hit 20% harder and reach 15% farther",
                Apply = s => { s.GlvDmgMult += Game.GlvKnucklesDmg; s.GlvReachMult += Game.GlvKnucklesReach; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.StoneColossus, MaxStacks = 2, Name = "Bedrock", Desc = "Stone Colossus lasts 3 s longer, and its slams reach 25% wider",
                Apply = s => { s.ColBonusTime += Game.ColBedrockTime; s.ColSlamWide += Game.ColBedrockWide; } },
        };

        /// The Elementalist's 1st abilities (its ultimates are in Ultimates.cs). Each one's entry is in its ability's own file, with its numbers and code. (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] ElementalistAbilities =
        {
            AeroaegisDef(),
            FrostNovaDef(),
            FlameWallDef(),
            FloodDef(),
            HealingRainDef(),
            GustGateDef(),
            LumenWardDef(),
            WaterWardDef(),
            MeteorDef(),
            BlizzardDef(),
            TsunamiDef(),
            GaleWallDef(),
        };
    }
}
