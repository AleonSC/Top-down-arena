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
            new WeaponDef { Id = WeaponId.GolemStaff, Charge = true, BotAlt = GolemStaffBotAlt, Range = (g, p, w, x) => BoulderDistance(g.LiveDraw(p)) * p.Stats.ShotSpeedMult, Kit = Kit.Summoner, Role = Role.Tank, Choice = 0, Damage = 40f, BotRange = 380f, ExtraDesc = "+1 Golem (up to 3)", Name = "Golem Staff", FireInterval = 0.5f, Sound = Sfx.GolemHurl, Desc = "Primary Fire: Hold to heave a boulder that crushes where it lands; a stone Golem fights beside you.\n\nAlternative Fire: Rally, your Golem leaps to your cursor and slams, taunting enemies round it.",
                Companion = MinionKind.Golem, CompanionCount = 1,
                AreaDesc = "the boulder crushes 25% wider" },
            new WeaponDef { Id = WeaponId.BoneGuard, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireBoneClub(p, aim, dmg, extra), BotAlt = BoneGuardBotAlt, Kit = Kit.Summoner, Role = Role.Tank, Choice = 1, Damage = 12f, Reach = 60f, Melee = true, ExtraDesc = "+1 Skeleton Guard at most", Name = "Bone Guard", FireInterval = 0.32f, Sound = Sfx.None,
                Desc = "Primary Fire: A femur club: sweep, backhand, then a crushing shove. Hits mark enemies for your skeletons; every 6 hits raise a Skeleton Guard (up to 3).\n\nAlternative Fire: Fuse your skeletons into a Bone Colossus, or feed it new ones.",
                Companion = MinionKind.SkeletonGuard, CompanionCount = 0 },  // (raised by hits, not topped up: BoneGuard.cs)
            new WeaponDef { Id = WeaponId.BearTotem, BotAlt = BearTotemBotAlt, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireBearClaws(p, aim, dmg, extra), Kit = Kit.Summoner, Role = Role.Tank, Choice = 2, Damage = 11f, Reach = 85f, Grow = 15f, Melee = true, ExtraDesc = "+15 px reach, 25% more bleed, and your Bear's bites hit enemies around its target", Name = "Bear Totem", FireInterval = 0.45f,
                Desc = "Primary Fire: two heavy swats, then a Maul: you and your Bear slam down together and pop enemies into the air. Every hit bleeds. The Bear mauls nearby enemies.\n\nAlternative Fire: Bear Rush, a charge on all fours beside your Bear that drives enemies along, then throws them up.",
                Companion = MinionKind.Bear, CompanionCount = 1 },
            new WeaponDef { Id = WeaponId.WyvernStaff, Range = (g, p, w, x) => BreathReach, BotAlt = WyvernStaffBotAlt, Kit = Kit.Summoner, Role = Role.Tank, Choice = 3, Damage = 22f, BotRange = 300f, ExtraDesc = "+25% breath damage, and a 10% bigger gale and slam", Name = "Wyvern Staff", FireInterval = 0.1f,
                Desc = "Primary Fire: A Wyvern slows and shoves enemies under it; hold to make it breathe fire.\n\nAlternative Fire: Wyrm Slam: a stunning dive.",
                Companion = MinionKind.Wyvern, CompanionCount = 1,
                Sound = Sfx.WyvernRoar, AreaDesc = "the gale and the slam are 15% wider" },
            // Healer
            new WeaponDef { Id = WeaponId.SpriteStaff, BotAlt = SpriteStaffBotAlt, Range = (g, p, w, x) => p.Def.BodyR + w.Speed * w.Life * (1f + w.Grow * x) * p.Stats.ShotSpeedMult * FlutterGain, Kit = Kit.Summoner, Role = Role.Healer, Choice = 0, Speed = 540f, Life = 1.25f, Damage = 7f, ExtraDesc = "+1 Sprite", Name = "Sprite Staff", FireInterval = 0.5f, Sound = Sfx.SpriteShot,
                Desc = "Primary Fire: A sprite flutters to an enemy like a butterfly, seeds it and hops on; sprites heal whoever is hurt.\n\nAlternative Fire: Bloom, every seeded enemy pops at once, each freeing a healing sprite.",
                Companion = MinionKind.Sprite, CompanionCount = 2 },
            new WeaponDef { Id = WeaponId.TreantRod, BotAlt = TreantRodBotAlt, Range = TreantRodRange, Kit = Kit.Summoner, Role = Role.Healer, Choice = 1, Damage = 15f, Reach = 250f, BotRange = 210f, ExtraDesc = "Your Treant grows 30% bigger: blocks more, hits harder and reaches farther", Name = "Treant Rod", FireInterval = 0.55f,
                Desc = "Primary Fire: A chain of three: a root lash, a wide sweep, then your Treant's fist comes up at your cursor. Your Treant blocks bullets and heals along its root.\n\nAlternative Fire: Uproot, your Treant tears loose and fights on foot. Again: it leaps to your cursor and plants itself, rooting enemies and healing allies.",
                Sound = Sfx.SwingRoot, AreaDesc = "the lash and the fist are 25% wider",
                Companion = MinionKind.Treant, CompanionCount = 1 },
            new WeaponDef { Id = WeaponId.SpiritChalk, BotAlt = SpiritChalkBotAlt, Range = (g, p, w, x) => ChalkReach(p), Kit = Kit.Summoner, Role = Role.Healer, Choice = 2, Damage = 14f, Reach = 450f, BotRange = 300f, ExtraDesc = "the fox bites once more, and the crane and the tiger hit 15% harder", Name = "Spirit Chalk", FireInterval = 0.56f,
                Desc = "Primary Fire: Three drawings that get up off the floor. A crane flies through your enemies and round to heal whoever is most hurt, a fox bounds from enemy to enemy, then a tiger pounces on your cursor and throws them up.\n\nAlternative Fire: Whale Breach, the floor at your cursor turns to water and a whale leaps out under your enemies, then lands on them. Its spray falls as healing rain.",
                Sound = Sfx.None, AreaDesc = "the tiger and the whale land 25% wider, the crane and the fox look 50% farther for their next enemy" },
            new WeaponDef { Id = WeaponId.HiveCenser, Range = (g, p, w, x) => HiveReach, BotAlt = HiveCenserBotAlt, Kit = Kit.Summoner, Role = Role.Healer, Choice = 3, Damage = 18f, Reach = Game.HiveReach, BotRange = 380f, ExtraDesc = "+1 swarm and 20% more insects", Name = "Hive Censer", FireInterval = 0.1f,
                Desc = "Primary Fire: Hold to pour insects from your cursor. They gather into swarms that wrap enemies (damage and slow) and shell allies in chitin, a barrier that wears off and is topped up near a swarm.\n\nAlternative Fire: Hive Call: every swarm rushes to your cursor.",
                Sound = Sfx.None },
            // DPS
            new WeaponDef { Id = WeaponId.WolfWhistle, Charge = true, Range = (g, p, w, x) => WhistleReach(p), BotAlt = WolfWhistleBotAlt, Kit = Kit.Summoner, Role = Role.Dps, Choice = 0, Damage = 61f, BotRange = 260f, ExtraDesc = "+1 starting wolf", Name = "Wolf Whistle", FireInterval = 0.55f, Sound = Sfx.WolfWhistleShot,
                Desc = "Primary Fire: Hold and sweep your whistle over enemies to mark them (up to 5, or all on one), let go and your wolves leap at every mark. Kills grow the pack.\n\nAlternative Fire: Moon Howl, everyone close is stunned and the pack hunts by itself for 5 s, biting 50% harder.",
                AreaDesc = "the whistle's cone 25% wider", BarrageDesc = "+1 wolf a stack, and room for it: one more in the pack and one more mark at once",
                Companion = MinionKind.Wolf, CompanionCount = 1 },
            new WeaponDef { Id = WeaponId.WispLantern, BotAlt = WispLanternBotAlt, Range = (g, p, w, x) => WispReach * PierceReach(p), Kit = Kit.Summoner, Role = Role.Dps, Choice = 1, Damage = 30f, BotRange = 300f, ExtraDesc = "+1 Wisp, and it joins every step", Name = "Wisp Lantern", FireInterval = WispBaseInterval,
                Desc = "Primary Fire: Five steps: a wisp through two enemies, two crossing, then one and two more that go into enemies and burn them, and all torn out at once, hauling them toward you.\n\nAlternative Fire: Lock-Up, the lantern drops on a crowd as a cage, burns it with the wisps inside, then blows open.",
                Companion = MinionKind.Wisp, CompanionCount = 3,
                Sound = Sfx.WispSend, Mods = WeaponMods.Say(ModId.Homing, "wisps pick an enemy 50% farther from your cursor per stack, and one sent at empty ground turns onto an enemy near it. 5% less damage per stack"), BarrageDesc = "+1 wisp per stack, and it joins every step" },
            new WeaponDef { Id = WeaponId.ImpCaller, Charge = true, BotAlt = ImpCallerBotAlt, BotAltHold = true, Range = (g, p, w, x) => ImpReach * PierceReach(p), Kit = Kit.Summoner, Role = Role.Dps, Choice = 2, BotRange = 380f, ExtraDesc = "+1 Imp, and they arrive 50% faster", Name = "Imp Caller", FireInterval = 0.35f,
                Desc = "Primary Fire: Clingers. Tap to throw an imp on an enemy's back: it bites and sends them staggering. Hold to snap your fingers: every clinging imp explodes, harder the more share an enemy.\n\nAlternative Fire: Ring Dance. Hold: your waiting imps dance around you and bat shots away. Let go: each flies at an enemy and explodes.",
                Companion = MinionKind.Imp, CompanionCount = 5, CompanionRespawn = 1f,
                Mods = WeaponMods.Say(ModId.Homing, "imps pick an enemy 50% farther from your cursor per stack, and one sent at empty ground turns onto an enemy near it. 5% less damage per stack") },
            new WeaponDef { Id = WeaponId.HoneybeeStaff, Range = (g, p, w, x) => HatchReach, BotAlt = HoneybeeStaffBotAlt, BotAltHold = true, Kit = Kit.Summoner, Role = Role.Dps, Choice = 3, Damage = 21f, BotRange = 360f, ExtraDesc = "+1 bee a click, and 2 more can be out", Name = "Honeybee Staff", FireInterval = 0.4f,
                Desc = "Primary Fire: Click to send out two bees from your cursor; each stings the nearest enemy. Click on your honey and they bounce off it golden: they sting harder, splash everyone near and leave more honey.\n\nAlternative Fire: Spray slowing honey; enemies that die in it burst into bees.",
                Mods = WeaponMods.Say(ModId.Homing, "bees look for enemies 25% farther out per stack"),
                BarrageDesc = "each click hatches one more bee (full damage)" },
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

        /// The Summoner's 1st abilities (its ultimates are in Ultimates.cs). (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] SummonerAbilities =
        {
            new AbilityDef
            {
                Id = AbilityId.GolemWall, Kit = Kit.Summoner, Role = Role.Tank, Choice = 0,
                Name = "Golem Wall", Cooldown = 13f, Desc = "Raise three golems that block every enemy bullet.",
                Capstone = "Raises five golems.",
                Bot = b => b.Danger,
            },
            new AbilityDef
            {
                Id = AbilityId.Earthquake, Kit = Kit.Summoner, Role = Role.Tank, Choice = 1, Instant = true,
                Name = "Earthquake", Cooldown = 10f, Desc = "Slam the ground, then a Burrower tunnels through enemies.",
                Capstone = "Also freezes everything it hurts for 1 s (not bosses).",
                Bot = b => b.Danger || b.HaveTarget && b.TargetD < 230f,
            },
            new AbilityDef
            {
                Id = AbilityId.ForcePact, Kit = Kit.Summoner, Role = Role.Tank, Choice = 2,
                Name = "Force Pact", Cooldown = 12f, Desc = "Make a regular enemy fight for you.",
                Capstone = "A second thrall: the pact keeps the last two types you chose.",
                Bot = b => b.HaveTarget,  // it takes whatever is nearest the cursor, so any target will do
            },
            new AbilityDef
            {
                Id = AbilityId.Stampede, Kit = Kit.Summoner, Role = Role.Tank, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (Stampede.cs)
                Name = "Stampede", Cooldown = StampedeCooldown, Desc = "A line of spirit beasts tramples everything ahead.",
                Capstone = "9 beasts, and the herd turns and charges back.",
                Bot = b => b.HaveTarget && b.TargetD < 380f,
            },
            new AbilityDef
            {
                Id = AbilityId.MendingWeb, Kit = Kit.Summoner, Role = Role.Healer, Choice = 0, ExtraCharges = Game.WebCharges - 1,  // (MendingWeb.cs)
                Name = "Mending Web", Cooldown = Game.WebCooldown,
                Desc = "Click a wall, then another: a spirit spider strings a web between them. Allies in it heal, enemies are slowed and poisoned.",
                Capstone = "Webs heal and poison 40% more.",
                Bot = b => b.AllyHurt || b.HaveTarget,
            },
            new AbilityDef
            {
                Id = AbilityId.Phoenix, Kit = Kit.Summoner, Role = Role.Healer, Choice = 1,
                Name = "Phoenix", Cooldown = 22f, Desc = "A phoenix follows your cursor, shooting and healing, and revives anyone who goes down.",
                Capstone = "Revives at full health, and the phoenix keeps fighting.",
                Bot = b => b.AllyHurt && b.HaveTarget,
            },
            new AbilityDef
            {
                Id = AbilityId.SoulLantern, Kit = Kit.Summoner, Role = Role.Healer, Choice = 2,
                Name = "Soul Lantern", Cooldown = 18f, Desc = "A lantern links to an ally, healing them and burning nearby enemies.",
                Capstone = "Lasts 9 s, and the linked player can't go down.",
                Bot = b => b.AllyHurt && b.HaveTarget,
            },
            new AbilityDef
            {
                Id = AbilityId.OctopusFamiliar, Kit = Kit.Summoner, Role = Role.Healer, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (OctopusFamiliar.cs)
                Name = "Octopus Familiar", Cooldown = Game.OctoCooldown, Desc = "Click a player: a spirit octopus guards them for 60 s, slapping up to 8 enemies near them at once and healing them a little each slap.",
                Capstone = "The octopus has 380 health and slaps for 22.",
                Bot = b => b.AllyThreatened || b.AllyHurt && b.HaveTarget,
            },
            new AbilityDef
            {
                Id = AbilityId.BatSwarm, Kit = Kit.Summoner, Role = Role.Dps, Choice = 0,
                Name = "Bat Swarm", Cooldown = 12f, Desc = "Release bats that hunt enemies.",
                Capstone = "Releases 14 bats.",
            },
            new AbilityDef
            {
                Id = AbilityId.Hydra, Kit = Kit.Summoner, Role = Role.Dps, Choice = 1,
                Name = "Hydra", Cooldown = 18f, Desc = "A three-headed hydra spits venom at enemies.",
                Capstone = "A fourth head.",
                Bot = b => b.HaveTarget,
            },
            new AbilityDef
            {
                Id = AbilityId.AlphaCall, Kit = Kit.Summoner, Role = Role.Dps, Choice = 2,
                Name = "Alpha Call", Cooldown = 14f, Desc = "Your minions bite faster, then lunge for triple damage.",
                Capstone = "Also summons 3 wolves for 6 s.",
            },
            new AbilityDef
            {
                Id = AbilityId.LandShark, Kit = Kit.Summoner, Role = Role.Dps, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (LandShark.cs)
                Name = "Land Shark", Cooldown = LandSharkCooldown, Desc = "A puddle opens at your cursor and a shark leaps out, biting everything in it.",
                Capstone = "A 30% wider puddle, and the bite hits for 160.",
                Bot = b => b.HaveTarget && b.TargetD < LandSharkRange,
            },
        };
    }
}
