using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Summoner's class definition: its weapons, ability cards and abilities (their casts are in KitAbility,
    /// Minions.cs; their weapons fire in KitWeapons.cs).
    public partial class Game
    {
        /// The Summoner: weapons in FireKitWeapon, abilities in KitAbility (both here). See KitDef (Classes.cs) for what each hook does.
        internal static readonly KitDef SummonerKit = new KitDef
        {
            Id = Kit.Summoner, Name = "Summoner", Icon = "class_summoner", HpMult = 0.9f,
            Blurb = "Fights through minions. Your weapon brings its own creatures (wolves, wisps, imps, bees) that hunt, bite and soak hits, and they stay with you between waves. Point them at what matters. 90% health.",
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireKitWeapon(p, aim, dir, muzzle, dmg, extra),  // the Bear Totem has its own case
            OnKill = (g, e) => g.CallingKill(e),  // Soul Feast (Callings.cs)
        };

        /// The Summoner's weapons (fired in FireKitWeapon; the Bear Totem in FireBearClaws).
        /// Each entry's Kit, Role and Choice place it in the lobby (Defs.Weapons gathers every class's list).
        internal static readonly WeaponDef[] SummonerWeapons =
        {
            // Tank
            GolemStaffDef(),
            BoneGuardDef(),  // (raised by hits, not topped up: BoneGuard.cs)
            BearTotemDef(),
            WyvernStaffDef(),
            // Healer
            SpriteStaffDef(),
            TreantRodDef(),
            SpiritChalkDef(),
            HiveCenserDef(),
            // DPS
            WolfWhistleDef(),
            WispLanternDef(),
            ImpCallerDef(),
            HoneybeeStaffDef(),
        };

        /// The Summoner's own upgrade cards: Rare upgrades of its 1st abilities (RequiresAbility), and cards for its weapons
        /// (Weapons) or the whole class (Kit). Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] SummonerCards =
        {
            new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.SpiritChalk }, MaxStacks = 1, Name = "Warding Ink", Desc = "Spirit Chalk's drawings swallow the enemy bullets they meet, and its whale every one over its water",
                Apply = s => s.ChalkWard = true },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SoulLantern, MaxStacks = 2, Name = "Kindred Spirits", Desc = "Soul Lantern heals twice as fast", Apply = s => s.LinkHealMult += 1f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.GolemWall, MaxStacks = 2, Name = "Basalt Hide", Desc = "Golem Wall's golems have 50% more health",
                Apply = s => { s.GolemHpMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Earthquake, MaxStacks = 2, Name = "Deep Tremor", Desc = "Earthquake's Burrower tunnels 1.5 s longer and hits 50% harder",
                Apply = s => { s.QuakeBonusTime += 1.5f; s.QuakeDmgMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ForcePact, MaxStacks = 2, Name = "Kindred Bond", Desc = "Force Pact's ally has 50% more health and comes back 5 s sooner",
                Apply = s => { s.PactHpMult += 0.5f; s.PactReturnCut += 5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Stampede, MaxStacks = 2, Name = "Thundering Herd", Desc = "Stampede tramples and slams 50% harder",
                Apply = s => s.StampedeDmgMult += 0.5f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.RodentMinigun, MaxStacks = 2, Name = "Plague Rats", Desc = "Rodent Minigun fires nearly twice as many rats, and every rat makes what it bites bleed",
                Apply = s => { s.RatShare += Game.RmPlagueShare; s.RatBleed += Game.RmPlagueBleed; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.MammothFall, MaxStacks = 2, Name = "Ice Age", Desc = "Mammoth Fall's shockwave reaches 25% farther and stuns 0.5 s longer",
                Apply = s => { s.MammothWaveMult += Game.MfIceAgeWave; s.MammothStun += Game.MfIceAgeStun; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BroodQueen, MaxStacks = 2, Name = "Hatchery", Desc = "A broodling's kill hatches 1 more broodling where the enemy fell (+1 a stack)",
                Apply = s => s.BroodHatch++ },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.TidalTusker, MaxStacks = 2, Name = "Deep Trunk", Desc = "Tidal Tusker's stream reaches 25% farther and keeps enemies wet 1 s longer",
                Apply = s => { s.TuskReachMult += Game.TkDeepReach; s.TuskWet += Game.TkDeepWet; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.LandShark, MaxStacks = 2, Name = "Great White", Desc = "Land Shark bites 40% harder",
                Apply = s => s.LandSharkDmgMult += 0.4f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.OctopusFamiliar, MaxStacks = 2, Name = "Three Hearts", Desc = "Octopus Familiar has 50% more health and slaps 25% harder",
                Apply = s => { s.OctoHpMult += 0.5f; s.OctoDmgMult += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.MendingWeb, MaxStacks = 2, Name = "Silk Choir", Desc = "Mending Web reaches 140 px farther between walls and lasts 3 s longer",
                Apply = s => { s.WebLenBonus += Game.WebChoirLen; s.WebLifeBonus += Game.WebChoirLife; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Phoenix, MaxStacks = 2, Name = "Rebirth Flame", Desc = "The phoenix stays 4 s longer, and whoever it revives gets 25% more health",
                Apply = s => { s.PhoenixBonusTime += 4f; s.PhoenixReviveBonus += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BatSwarm, MaxStacks = 2, Name = "Blood Bats", Desc = "Bat Swarm's bats bite 25% harder and hunt 1 s longer",
                Apply = s => { s.BatDmgMult += 0.25f; s.BatBonusTime += 1f; } },  // (was 40% and 2 s: two stacks kept the bats out all the time)
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Hydra, MaxStacks = 2, Name = "Venom Glands", Desc = "The hydra's venom slows its target 30% for 1.5 s, and the hydra stays 2 s longer",
                Apply = s => { s.HydraSlow = Math.Min(0.6f, s.HydraSlow + 0.3f); s.HydraBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.AlphaCall, MaxStacks = 2, Name = "Pack Leader", Desc = "Alpha Call's Blood Scent lasts 3 s longer and your minions start it with 1 more stack",
                Apply = s => { s.ScentBonusTime += 3f; s.ScentStartBonus += 1; } },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, MaxStacks = 2, Name = "Pack Bond", Desc = "Every minion of yours (weapon and ability) hits 15% harder and takes 25% more before it breaks or falls",
                Apply = s => { s.MinionDmgMult += 0.15f; s.MinionToughMult += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.GolemStaff }, MaxStacks = 2, Name = "Granite Golem", Desc = "The Golem Staff's Golem takes 40% more before it breaks, and the boulder crushes 20% wider",
                Apply = s => { s.StaffGolemTough += 0.4f; s.BoulderSplashMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BoneGuard }, MaxStacks = 2, Name = "Ossuary", Desc = "The Bone Guard keeps one more Skeleton Guard, and its skeletons and Colossus hit 20% harder",
                Apply = s => { s.BoneSkelBonus += 1; s.BoneSkelDmgMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BearTotem }, MaxStacks = 2, Name = "Deep Claws", Desc = "The Bear Totem's claws reach 15% farther, and their bleed is 30% stronger",
                Apply = s => { s.ClawReachMult += 0.15f; s.ClawBleedMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.SpriteStaff }, MaxStacks = 2, Name = "Wildfire Seeds", Desc = "The Sprite Staff's firefly hops to 1 more enemy, and its sprites heal 20% more",
                Apply = s => { s.FireflyHopBonus += 1; s.StaffSpriteHealMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TreantRod }, MaxStacks = 2, Name = "Deep Roots", Desc = "The Treant Rod's root reaches 20% farther, and its healing is 30% stronger",
                Apply = s => { s.RootReachMult += 0.2f; s.RootHealMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.WolfWhistle }, MaxStacks = 2, Name = "Alpha Pack", Desc = "Wolf Whistle pounces hit 30% harder, and Moon Howl stuns 0.3 s longer",
                Apply = s => { s.PounceMult += 0.3f; s.HowlStunBonus += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.WispLantern }, MaxStacks = 2, Name = "Will-o'-Wisp", Desc = "One more wisp orbits you and joins every step",
                Apply = s => { s.WispExtra += 1; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ImpCaller }, MaxStacks = 2, Name = "Imp Horde", Desc = "Hold 1 more imp, and they come 20% faster",
                Apply = s => { s.ImpExtra += 1; s.ImpRateMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.HoneybeeStaff }, MaxStacks = 2, Name = "Bigger Hive", Desc = "An enemy dying in the Honeybee Staff's honey bursts into one more bee, and its puddles spread 20% wider",
                Apply = s => { s.HarvestBonus += 1; s.PuddleSizeMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.WyvernStaff }, MaxStacks = 2, Name = "Stormwing", Desc = "The Wyvern's gale shoves and slows 25% harder, and the Wyrm Slam is 25 px wider",
                Apply = s => { s.WyvernPower += 0.25f; } },
            // Callings (Callings.cs, Docs/Callings.md): tier 1 the Calling (summons the minion), tier 2 its cards, tier 3 the capstone
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Spider, CallingTier = 1, MaxStacks = 1, Name = "Call the Spider",
                Desc = "Calling: a spider fights by your side for the rest of the run, leaping on enemies near you; its bites web them, 40% slower. Spider cards replace the other Callings",
                Apply = s => s.Calling = (int)CallingId.Spider },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Fairy, CallingTier = 1, MaxStacks = 1, Name = "Call the Fairy",
                Desc = "Calling: a fairy tends the most hurt ally for the rest of the run, healing them; nothing can hit it. Fairy cards replace the other Callings",
                Apply = s => s.Calling = (int)CallingId.Fairy },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Demon, CallingTier = 1, MaxStacks = 1, Name = "Call the Demon",
                Desc = "Calling: a demon hovers at your shoulder for the rest of the run, hurling fireballs that burst. Demon cards replace the other Callings",
                Apply = s => s.Calling = (int)CallingId.Demon },

            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Spider, CallingTier = 2, MaxStacks = 2, Name = "Silk Snare", Desc = "Your spider's webs hold 1 s longer and slow 15% more",
                Apply = s => { s.WebBonusTime += 1f; s.WebBonusSlow += 0.15f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Spider, CallingTier = 2, MaxStacks = 2, Name = "Thick Carapace", Desc = "Your spider has 50% more health and comes back 2 s sooner",
                Apply = s => { s.SpiderHpMult += 0.5f; s.SpiderRespawnCut += 2f; } },
            new UpgradeDef { Rarity = Rarity.VeryRare, Kit = Arena.Kit.Summoner, Calling = CallingId.Spider, CallingTier = 3, MaxStacks = 1, Name = "Spider Queen", Desc = "Every 6 s your spider lays 3 spiderlings that each leap on an enemy and bite it once",
                Apply = s => s.SpiderQueen = true },

            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Fairy, CallingTier = 2, MaxStacks = 2, Name = "Pixie Dust", Desc = "Your fairy's dust burns enemies near the ally it tends, 10 damage a second",
                Apply = s => s.FairyDust += 10f },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Fairy, CallingTier = 2, MaxStacks = 2, Name = "Second Wind", Desc = "Your fairy heals 30% more, and 50% more again an ally under 30% health",
                Apply = s => { s.FairyHealMult += 0.3f; s.FairyLowMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.VeryRare, Kit = Arena.Kit.Summoner, Calling = CallingId.Fairy, CallingTier = 3, MaxStacks = 1, Name = "Fairy Ring", Desc = "Once every 45 s your fairy flies to an ally who is down and stands them up at 40% health",
                Apply = s => s.FairyRing = true },

            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Demon, CallingTier = 2, MaxStacks = 2, Name = "Soul Feast", Desc = "Each kill near your demon makes it 5% stronger, up to 40%; the hunger fades 6 s after its last kill",
                Apply = s => s.FeastPer += 0.05f },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Summoner, Calling = CallingId.Demon, CallingTier = 2, MaxStacks = 2, Name = "Hellfire", Desc = "Your demon's fireballs leave the ground burning for 2 s",
                Apply = s => s.Hellfire += 1 },
            new UpgradeDef { Rarity = Rarity.VeryRare, Kit = Arena.Kit.Summoner, Calling = CallingId.Demon, CallingTier = 3, MaxStacks = 1, Name = "Infernal Pact", Desc = "Every 12 s your demon goes berserk for 4 s: it throws twice as fast and its fireballs burst 50% wider",
                Apply = s => s.InfernalPact = true },
        };

        /// The Summoner's 1st abilities (its ultimates are in Ultimates.cs). Each one's entry is in its ability's own file, with its numbers and code. (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] SummonerAbilities =
        {
            GolemWallDef(),
            EarthquakeDef(),
            ForcePactDef(),
            StampedeDef(),
            MendingWebDef(),
            PhoenixDef(),
            SoulLanternDef(),
            OctopusFamiliarDef(),
            BatSwarmDef(),
            HydraDef(),
            AlphaCallDef(),
            LandSharkDef(),
        };
    }
}
