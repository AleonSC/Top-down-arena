using System;
using System.Collections.Generic;

namespace Arena
{
    /// Ultimates (F): one per role and class, on a long cooldown (host only). Each has its own file; this one lists the Soldier's, Elementalist's
    /// and Summoner's, hands a cast to the right one and holds EraseEnemyBullets, which many abilities share.
    public partial class Game
    {
        /// Returns how many it erased; during a cast, every 5 count as a hit for mastery.
        readonly List<int> eraseScratch = new List<int>();  // (EraseEnemyBullets runs every tick during Blade Fan and Blossom Storm)

        int EraseEnemyBullets(V2 center, float range)
        {
            var erase = eraseScratch;
            erase.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && b.Pos.CloserThan(center, range))
                    erase.Add(b.Id);
            foreach (int bid in erase)
            {
                KillBullet(bid);
            }
            if (casting)
                castHits += (erase.Count + 4) / 5;
            return erase.Count;
        }

        /// The Soldier, Elementalist and Summoner ultimates. Their cooldowns aren't shortened by cooldown upgrades. Each one's entry is in its ability's own file, with its numbers and code. (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] UltimateAbilities =
        {
            FortressDef(),
            JuggernautSuitDef(),
            GlacialTombDef(),
            TitanDef(),
            BonePhalanxDef(),
            LifelineDef(),
            FieldHospitalDef(),
            SanctumDef(),
            WorldTreeDef(),
            AttackHelicopterDef(),
            BulletRainDef(),
            LegionDef(),
        };

        void Ultimate(Player p, AbilityId id, V2 target)
        {
            bool cap = castMastered;
            switch (id)
            {
                case AbilityId.Fortress:
                    CastFortress(p, cap);  // Fortress.cs (Tank: Soldier)
                    break;

                case AbilityId.JuggernautSuit:  // Tank: Soldier, the second ultimate (JuggernautSuit.cs)
                    CastJugg(p, cap);
                    break;

                case AbilityId.LiteralTank:  // Tank: Soldier, the third ultimate (LiteralTank.cs)
                    CastTank(p, cap);
                    break;

                case AbilityId.TrojanHorse:  // Tank: Knight, the second ultimate (TrojanHorse.cs)
                    CastHorse(p, cap);
                    break;

                case AbilityId.IronArmadillo:  // Tank: Summoner, the third ultimate (IronArmadillo.cs)
                    CastArmadillo(p, cap);
                    break;

                case AbilityId.TidalTusker:  // Tank: Summoner, the fourth ultimate (TidalTusker.cs)
                    CastTusker(p, cap);
                    break;

                case AbilityId.GlacialTomb:
                    CastGlacialTomb(p, cap);  // GlacialTomb.cs (Tank: Elementalist)
                    break;

                case AbilityId.LightningRod:  // Tank: Elementalist, the second ultimate (LightningRod.cs)
                    CastLightningRod(p, cap);
                    break;

                case AbilityId.StoneColossus:  // Tank: Elementalist, the third ultimate (StoneColossus.cs)
                    CastColossus(p, cap);
                    break;

                case AbilityId.SpiritAvatar:  // Tank: Ninja, the third ultimate (SpiritAvatar.cs)
                    CastSpirit(p, cap);
                    break;

                case AbilityId.Vortex:  // Tank: Elementalist, the fourth ultimate (Vortex.cs)
                    CastVortex(p, cap);
                    break;

                case AbilityId.RodentMinigun:  // DPS: Summoner, the second ultimate
                    CastRodentMinigun(p, cap, castPower);  // RodentMinigun.cs
                    break;
                case AbilityId.MammothFall:  // DPS: Summoner, the third ultimate
                    CastMammothFall(p, target, cap);  // MammothFall.cs
                    break;
                case AbilityId.BroodQueen:  // DPS: Summoner, the fourth ultimate
                    CastBroodQueen(p, target, cap);  // BroodQueen.cs
                    break;
                case AbilityId.BloodRavager:  // DPS: Hemomancer, the second ultimate (BloodRavager.cs)
                    CastRavager(p, cap, castPower);
                    break;
                case AbilityId.BloodBoil:  // DPS: Hemomancer, the third ultimate (BloodBoil.cs)
                    CastBoil(p);
                    break;
                case AbilityId.ForbiddenPath:  // DPS: Ninja, the second ultimate (ForbiddenPath.cs)
                    CastForbiddenPath(p, cap);
                    break;
                case AbilityId.SleepyCat:  // Healer: Summoner, the fourth ultimate (SleepyCat.cs)
                    CastSleepyCat(p, cap);
                    break;
                case AbilityId.HoneyRaid:  // Healer: Summoner, the second ultimate (HoneyRaid.cs)
                    CastHoneyRaid(p, target, cap);
                    break;
                case AbilityId.MyDomain:  // Tank: Arcanist, the second ultimate (MyDomain.cs)
                    CastDomain(p, cap);
                    break;
                case AbilityId.TortoiseOracle:  // Healer: Summoner, the third ultimate (TortoiseOracle.cs)
                    CastOracle(p, target, cap);
                    break;
                case AbilityId.StaticBubble:  // Healer: Elementalist, the second ultimate (StaticBubble.cs)
                    CastStaticBubble(p, cap);
                    break;
                case AbilityId.EyeOfCalm:  // Healer: Elementalist, the third ultimate (EyeOfCalm.cs)
                    CastEye(p, cap);
                    break;
                case AbilityId.ConduitWeb:  // Healer: Elementalist, the fourth ultimate (ConduitWeb.cs)
                    CastConduitWeb(p, cap);
                    break;
                case AbilityId.Heartbeat:  // Healer: Hemomancer, the second ultimate (Heartbeat.cs)
                    CastHeartbeat(p, cap);
                    break;
                case AbilityId.HeartOfTheSwarm:  // Healer: Hemomancer, the third ultimate (HeartOfTheSwarm.cs)
                    CastSwarmHeart(p, cap);
                    break;
                case AbilityId.FiveShadowGong:  // Tank: Ninja, the fourth ultimate (FiveShadowGong.cs)
                    CastShadowGong(p, cap);
                    break;
                case AbilityId.OniMask:  // DPS: Ninja, the fourth ultimate (OniMask.cs)
                    CastOniMask(p, cap);
                    break;
                case AbilityId.HundredPaperCranes:  // DPS: Ninja, the third ultimate (HundredPaperCranes.cs)
                    CastCranes(p, cap);
                    break;
                case AbilityId.PressurePointPress:  // Healer: Ninja, the third ultimate (PressurePointPress.cs)
                    CastPressurePoint(p, cap);
                    break;
                case AbilityId.AstralProjection:  // Healer: Ninja, the second ultimate (AstralProjection.cs)
                    CastAstral(p, cap);
                    break;
                case AbilityId.ShadowCloneMedics:  // Healer: Ninja, the fourth ultimate (ShadowCloneMedics.cs)
                    CastCloneMedics(p, cap);
                    break;
                case AbilityId.LivingBolt:  // DPS: Elementalist, the second ultimate (LivingBolt.cs)
                    CastLivingBolt(p, cap);
                    break;
                case AbilityId.FlashFire:  // DPS: Elementalist, the third ultimate (FlashFire.cs)
                    CastFlashFire(p, cap);
                    break;
                case AbilityId.RockGloves:  // DPS: Elementalist, the fourth ultimate (RockGloves.cs)
                    CastRockGloves(p, cap);
                    break;

                case AbilityId.DragonsDogma:  // Tank: Ninja, the second ultimate (DragonsDogma.cs)
                    CastDogma(p, cap);
                    break;

                case AbilityId.Titan:  // Tank: Summoner
                    CastTitan(p, cap);  // Titan.cs
                    break;

                case AbilityId.BonePhalanx:  // Tank: Summoner, the second ultimate
                    CastPhalanx(p, target, cap);  // BonePhalanx.cs
                    break;

                case AbilityId.Lifeline:
                    CastLifeline(p, cap);  // Lifeline.cs (Healer: Soldier)
                    break;

                case AbilityId.FieldHospital:  // Healer: Soldier, the second ultimate (FieldHospital.cs)
                    CastHospital(p, target, cap);
                    break;

                case AbilityId.SupplyDrop:  // Healer: Soldier, the third ultimate (SupplyDrop.cs)
                    CastSupplyDrop(p, target, cap);
                    break;

                case AbilityId.ArmorDrop:  // Tank: Soldier, the fourth ultimate (ArmorDrop.cs)
                    CastArmorDrop(p, target, cap);
                    break;

                case AbilityId.Sanctum:
                    CastSanctum(p, cap);  // Sanctum.cs (Healer: Elementalist)
                    break;

                case AbilityId.WorldTree:
                    CastWorldTree(p, cap);  // WorldTree.cs (Healer: Summoner)
                    break;

                case AbilityId.AttackHelicopter:  // DPS: Soldier, the second ultimate (AttackHelicopter.cs)
                    CastHeli(p, cap);
                    break;

                case AbilityId.RocketDrop:  // DPS: Soldier, the fourth ultimate (RocketDrop.cs)
                    CastRocketDrop(p, target, cap);
                    break;

                case AbilityId.RescueHounds:  // Healer: Soldier, the fourth ultimate (RescueHounds.cs)
                    CastRescueHounds(p, cap);
                    break;

                case AbilityId.OrbitalLaser:  // DPS: Soldier, the third ultimate (OrbitalLaser.cs)
                    CastOrbital(p, target, cap);
                    break;

                case AbilityId.BulletRain:
                    CastBulletRain(p, target, cap);  // BulletRain.cs (DPS: Elementalist)
                    break;

                case AbilityId.Legion:
                    CastLegion(p, cap);  // Legion.cs (DPS: Summoner)
                    break;
            }
        }
    }
}
