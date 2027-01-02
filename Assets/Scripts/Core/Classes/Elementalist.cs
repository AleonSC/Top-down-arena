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

        /// The Elementalist's own upgrade cards. One for an ability or weapon is in that one's file (`XCard`); the class's own is written here.
        /// Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] ElementalistCards =
        {
            AeroaegisCard(),
            FloodCard(),
            FrostNovaCard(),
            FlameWallCard(),
            HealingRainCard(),
            GustGateCard(),
            LumenWardCard(),
            MeteorCard(),
            BlizzardCard(),
            GaleWallCard(),
            WaterWardCard(),
            TsunamiCard(),
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Elementalist, MaxStacks = 2, Name = "Arcane Surge", Desc = "Casting your 1st ability makes your weapon fire 25% faster for 3 s",
                Apply = s => { s.SurgeRate += 0.25f; } },
            FlamethrowerCard(),
            FrostLanceCard(),
            FrostLanceCard2(),
            StormHammerCard(),
            RadiantOrbCard(),
            ChainLightCard(),
            NimbusCard(),
            FireballCard(),
            ArcLightningCard(),
            IceShardsCard(),
            StonespearCard(),
            WindClashCard(),
            FlashFireCard(),
            RockGlovesCard(),
            StoneColossusCard(),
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
