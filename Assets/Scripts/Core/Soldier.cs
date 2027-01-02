using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Soldier's class definition: its weapons, ability cards and abilities, with the ones only very rare cards
    /// give (its weapons fire in FireVolley, Weapons.cs; its abilities in CastAbility, Abilities.cs).
    public partial class Game
    {
        /// The Soldier: its weapons fire in FireVolley's own cases, its abilities in CastAbility (Abilities.cs). See KitDef (Classes.cs) for what each hook does.
        internal static readonly KitDef SoldierKit = new KitDef
        {
            Id = Kit.Soldier, Name = "Soldier", Icon = "class_soldier",
            OnKill = (g, e) => g.SoldierCallingKill(e),  // Gray Goo (SoldierCallings.cs)
            Blurb = "Guns and gear. Straightforward firearms with an Alt trick each (a point-blank shell, a proximity mine, a grenade volley) and field kit for abilities. Field Training: every level-up offer shows 1 more card, and each wave gives a free reroll (up to 3 held). Full health and normal speed: the steady pick.",
        };

        /// Field Training (owner Nov 27), the Soldier's class passive: +FieldTrainingCards in every level-up offer (Upgrades.RollOffer,
        /// within Wide Choice's cap of 5) and +1 reroll as each wave starts while you hold fewer than FieldTrainingRerollCap (TickWaves).
        public const int FieldTrainingCards = 1, FieldTrainingRerollCap = 3;

        /// A real Soldier: its class, not a Wildcard (whose gear counts as Soldier when it has no class of its own).
        public static bool IsSoldier(Player p) => p.Kit == Kit.Soldier && p.Role != Role.Wildcard;

        /// Field Training's reroll: called by the host as each wave starts.
        void FieldTrainingRerolls()
        {
            foreach (var p in Players.Values)
                if (IsSoldier(p) && p.Rerolls < FieldTrainingRerollCap)
                    p.Rerolls++;
        }

        /// The Soldier's weapons (fired in FireVolley below).
        /// Each entry's Kit, Role and Choice place it in the lobby (Defs.Weapons gathers every class's list).
        internal static readonly WeaponDef[] SoldierWeapons =
        {
            // Tank
            new WeaponDef { Id = WeaponId.Scattergun, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireScattergun(p, aim, muzzle, dmg, extra), BotAlt = ScattergunBotAlt, Kit = Kit.Soldier, Role = Role.Tank, Choice = 0, Speed = 520f, Life = 0.5f, Damage = 4.5f, BotRange = 210f, ExtraDesc = "+2 pellets (the sixth blast +4) and a 15% tighter cone", Name = "Scattergun", FireInterval = 0.45f,
                Desc = "Primary Fire: Slamfire. Hold it: each blast comes sooner than the last, and the sixth throws them back. Brutal up close.\n\nAlternative Fire: Skeet. Toss up a shock grenade and shoot it over their heads: lightning stuns everyone under it.",
                Sound = Sfx.ShotShotgun },
            new WeaponDef { Id = WeaponId.FlakCannon, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireSkipShot(p, dir, muzzle, dmg, extra), BotAlt = FlakCannonBotAlt, Range = (g, p, w, x) => SkipReach(p, x), Kit = Kit.Soldier, Role = Role.Tank, Choice = 1, Speed = SkipSpeed, Life = SkipGap / SkipSpeed, Damage = 26f, BotRange = 210f, ExtraDesc = "Shells skip once more and burst 10% wider", Name = "Flak Cannon", FireInterval = 0.8f,
                Desc = "Primary Fire: Skip Shot. The shell skims the floor and bursts at every skip, destroying enemy bullets.\n\nAlternative Fire: Fire for Effect. Stand the gun up and drop three shells down it: they land at your cursor a second later.",
                Sound = Sfx.ShotCannon, AreaDesc = "bursts 25% wider" },
            new WeaponDef { Id = WeaponId.RiotRepeater, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireRiot(p, aim, muzzle, dmg), BotAlt = RiotRepeaterBotAlt, Kit = Kit.Soldier, Role = Role.Tank, Choice = 2, Speed = 640f, Life = 0.75f, Damage = 36f, ExtraDesc = "+1 rubber ball right behind the first, then a longer pause", Name = "Riot Repeater", FireInterval = 0.6f,
                Desc = "Primary Fire: Rubber balls that bounce to two more enemies. Whoever they hit shoots slower.\n\nAlternative Fire: Load a beanbag that sends an enemy flying into the others.",
                Sound = Sfx.RiotBall },
            new WeaponDef { Id = WeaponId.GrenadeLauncher, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.LaunchGrenade(p, aim, dmg, extra), BotAlt = GrenadeLauncherBotAlt, Kit = Kit.Soldier, Role = Role.Tank, Choice = 3, Speed = 900f, Life = 0.42f, Damage = 40f, BotRange = 340f, ExtraDesc = "+1 grenade a shot, fanned out", Name = "Grenade Launcher", FireInterval = Game.GlGap,
                Desc = "Primary Fire: Skip a grenade along the floor. It goes off at every touch; the last one throws them up.\n\nAlternative Fire: Danger Close. Fire six straight up; they land on your cursor.",
                Sound = Sfx.GrenadeThump, AreaDesc = "blasts 25% wider" },
            // Healer
            new WeaponDef { Id = WeaponId.AirCannon, Cone = true, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireAirCannon(p, aim, dmg, extra), Range = (g, p, w, x) => p.Def.BodyR + w.Reach * AreaMult(p) * PierceReach(p), BotAlt = AirCannonBotAlt, BotAltHold = true, Kit = Kit.Soldier, Role = Role.Healer, Choice = 0, Damage = 9f, Reach = 240f, ExtraDesc = "+20° wider blast, +2 damage and a harder push", Name = "Air Cannon", FireInterval = 0.7f,
                Desc = "Primary Fire: Blasts enemies away in a cone and knocks health orbs loose.\n\nAlternative Fire: Hold to pull enemies in.",
                Mods = WeaponMods.Say(ModId.Homing, "the blast 15% narrower, and 10% stronger (damage and push) per stack, instead of bending shots"), Sound = Sfx.ShotRepulse },
            new WeaponDef { Id = WeaponId.Revolver, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireRevolver(p, dir, muzzle, dmg, extra), BotAlt = RevolverBotAlt, Kit = Kit.Soldier, Role = Role.Healer, Choice = 1, Speed = 700f, Life = 1.1f, Damage = 50f, ExtraDesc = "The shot goes through one more enemy, and Fan the Hammer fires 2 more rounds", Name = "Revolver", FireInterval = 0.5f, Desc = "Primary Fire: Click to fire a hard, aimed shot, click again to pull the hammer back: it shoots as fast as you click. Hold to load Fan the Hammer one round at a time (up to 6), let go to fan them all in a cone (harder on stunned enemies).\n\nAlternative Fire: Pistol Whip: swing the gun across the arc in front of you, stunning everything it hits for 1 s and cutting small shots (2 s cooldown).",
                Sound = Sfx.RevolverShot },
            new WeaponDef { Id = WeaponId.MendersBow, Charge = true, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireMendersBow(p, aim, muzzle, dmg, extra), Range = (g, p, w, x) => p.Def.BodyR + MathX.Lerp(500f, 900f, g.LiveDraw(p)) * p.Stats.ShotSpeedMult, BotAlt = MendersBowBotAlt, Kit = Kit.Soldier, Role = Role.Healer, Choice = 2, BotRange = 390f, ExtraDesc = "+1 arrow nocked: a full draw also looses an extra arrow (half damage) in a tight fan", Name = "Mender's Bow", FireInterval = 0.9f, Desc = "Primary Fire: Hold to draw, release to fire a piercing arrow that heals allies it passes.\n\nAlternative Fire: Loose five small arrows in a fan that heal allies they pass.",
                Sound = Sfx.ShotBow },
            new WeaponDef { Id = WeaponId.BurstSmg, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireBurstSmg(p, aim, muzzle, dmg, extra), BotAlt = BurstSmgBotAlt, Kit = Kit.Soldier, Role = Role.Healer, Choice = 3, Speed = 760f, Life = 0.8f, Damage = 8f, BotRange = 280f, ExtraDesc = "+1 bullet per shot (half damage), with a wider spray", Name = "Burst SMG", FireInterval = 0.105f,
                Desc = "Primary Fire: Hold for three bursts. The third sews one enemy up into the air and pops a health orb out.\n\nAlternative Fire: Grab an enemy, empty the magazine into it and boot it into the rest, for three orbs.",
                Sound = Sfx.ShotSmg },
            // DPS
            new WeaponDef { Id = WeaponId.TwinRifle, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireTwinRifle(p, aim, muzzle, dmg, extra), Range = (g, p, w, x) => p.Def.BodyR + TwinMuzzleOut + w.Speed * w.Life * (1f + w.Grow * x) * p.Stats.ShotSpeedMult, BotAlt = TwinRifleBotAlt, Kit = Kit.Soldier, Role = Role.Dps, Choice = 0, Speed = 820f, Life = 0.7f, Damage = 10f, ExtraDesc = "+1 round a burst, 6 more in the last", Name = "Twin Rifle", FireInterval = TwinPunch / TwinBurst,
                Desc = "Primary Fire: Hold to punch out bursts, right rifle, left rifle. After eight, both empty together and reload.\n\nAlternative Fire: Blast the floor and flip backward, still firing. Every 60 hits load one, two at most.",
                Sound = Sfx.ShotAssault },
            new WeaponDef { Id = WeaponId.Railgun, Charge = true, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireRailgun(p, muzzle, dir, dmg, extra), Range = (g, p, w, x) => g.RailFirstReach(p), BotAlt = RailgunBotAlt, Kit = Kit.Soldier, Role = Role.Dps, Choice = 1, Speed = 1600f, Life = 0.7f, Damage = 120f, BotRange = 460f, ExtraDesc = "25% more damage", Name = "Railgun", FireInterval = 0.7f,
                Desc = "Primary Fire: Hold to charge a beam that ricochets once off a wall.\n\nAlternative Fire: Dump the gun's heat as a cone of fire.",
                Sound = Sfx.ShotSniper },
            new WeaponDef { Id = WeaponId.TwinPistols, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireTwinPistols(p, aim, dmg, extra), BotAlt = TwinPistolsBotAlt, Kit = Kit.Soldier, Role = Role.Dps, Choice = 2, Speed = 780f, Life = 0.8f, Damage = 14f, BotRange = 380f, ExtraDesc = "+1 round a shot, fanned a little, 5 more from the gun in the air, 7 more in Downpour", Name = "Twin Pistols", FireInterval = TpTurn / TpShots,
                Desc = "Primary Fire: Juggler. One gun shoots while the other spins in the air, shooting whoever is close.\n\nAlternative Fire: Downpour. Leap over them, both guns straight down.",
                Sound = Sfx.TwinPistolsShot },
            new WeaponDef { Id = WeaponId.DoubleBarrel, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireDoubleBarrel(p, aim, dmg, extra), BotAlt = DoubleBarrelBotAlt, Kit = Kit.Soldier, Role = Role.Dps, Choice = 3, Speed = 900f, Life = 0.5f, Damage = 10f, BotRange = 200f, ExtraDesc = "+4 pellets a barrel, and Both Barrels hits 25% harder", Name = "Double Barrel", FireInterval = 0.32f,
                Desc = "Primary Fire: A two-shell shotgun, strongest up close. Press again right as it snaps shut to load two shells that burn.\n\nAlternative Fire: Fire both barrels at once. Everyone in front is thrown back and you slide away.",
                Sound = Sfx.DoubleBarrelShot },
            new WeaponDef { Id = WeaponId.TwinRifleAuto, Fire = (g, p, aim, dir, muzzle, dmg, extra) => { for (int gun = 0; gun < 2; gun++) g.AutoShoot(p, gun, null, false, extra); }, Range = (g, p, w, x) => p.Def.BodyR + AutoShoulder + w.Speed * w.Life * (1f + w.Grow * x) * p.Stats.ShotSpeedMult, BotAlt = TwinRifleAutoBotAlt, Kit = Kit.Soldier, Role = Role.Dps, Choice = 4, Speed = 820f, Life = 0.5f, Damage = 7f, ExtraDesc = "+1 round per gun, fanned a little", Name = "Twin Rifle Auto", Variant = true, FireInterval = 0.125f,
                Desc = "Primary Fire: Two rifles that aim and fire on their own at the nearest enemies.\n\nAlternative Fire: Lock both onto the enemy nearest your cursor.",
                Sound = Sfx.ShotAssault },
            new WeaponDef { Id = WeaponId.OutOfAmmo, Fire = (g, p, aim, dir, muzzle, dmg, extra) => { if (p.AmmoMove == 0) g.AmmoStart(p); }, Range = (g, p, w, x) => p.Def.BodyR + AmmoReach, BotAlt = OutOfAmmoBotAlt, Kit = Kit.Soldier, Role = Role.Dps, Choice = 5, Damage = 12f, Reach = 80f, Name = "Out of Ammo", Variant = true, FireInterval = 0.5f, ExtraDesc = "+50% damage on every strike and spin tick",
                Desc = "Primary Fire: Cut, pin an enemy between your empty rifles, carve it and kick it into the rest. Each rifle swats bullets by itself.\n\nAlternative Fire: Spin through them, swatting every bullet, and throw them out.",
                Sound = Sfx.SwingLight },
        };

        /// The Soldier's own upgrade cards: Rare upgrades of its 1st abilities (RequiresAbility), and cards for its weapons
        /// (Weapons) or the whole class (Kit). Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] SoldierCards =
        {
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Barrier, MaxStacks = 2, Name = "Bastion", Desc = "Barrier is 40% bigger, lasts 1.5 s longer, soaks 50% more and can blow harder",
                Apply = s => { s.BarrierRadiusMult += 0.4f; s.BarrierBonusTime += 1.5f; s.BarrierCapacityMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Roar, MaxStacks = 2, Name = "Bellow", Desc = "Roar lasts 2 s longer and blocks 15% more damage",
                Apply = s => { s.RoarBonusTime += 2f; s.RoarExtraReduction += 0.15f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Bulldoze, MaxStacks = 2, Name = "Juggernaut", Desc = "Bulldoze deals double damage", Apply = s => s.BulldozeMult += 1f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.DeployableCover, MaxStacks = 2, Name = "Reinforced Plating", Desc = "Deployable Cover's plates take 40% more damage, and one more row can stand at once",
                Apply = s => { s.CoverHpMult += 0.4f; s.CoverExtra += 1; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.DeployableTurret, MaxStacks = 2, Name = "Overclocked Barrels", Desc = "Deployable Turret rounds hit 25% harder, and it fires 2 s longer",
                Apply = s => { s.DtDmgMult += 0.25f; s.DtBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.DecoyDummy, MaxStacks = 2, Name = "Double-Ply", Desc = "Decoy Dummy has 50% more health",
                Apply = s => s.DecoyHpMult += 0.5f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.MendPulse, MaxStacks = 2, Name = "Greater Mending", Desc = "Mend Pulse heals 60% more and reaches 25% farther",
                Apply = s => { s.PulseHealMult += 0.6f; s.PulseRangeMult += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Adrenaline, MaxStacks = 2, Name = "Long Dose", Desc = "Adrenaline Shot lasts 3 s longer",
                Apply = s => s.AdrenalineBonusTime += 3f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.PoisonDart, MaxStacks = 2, Name = "Virulence", Desc = "Poison Dart's venom deals 30% more damage and spreads 60 px further",
                Apply = s => { s.VenomMult *= 1.3f; s.VenomReachBonus += 60f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Airstrike, MaxStacks = 2, Name = "Bigger Boom", Desc = "Airstrike's bombs blast 50% wider",
                Apply = s => s.GrenadeRadiusMult += 0.5f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Claymore, MaxStacks = 2, Name = "Shaped Charge", Desc = "Claymore's blast deals 40% more damage",
                Apply = s => s.ClaymoreDmgMult += 0.4f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Medkit, MaxStacks = 2, Name = "Field Surgeon", Desc = "Medkit fires 1 more pill, and each pill heals 10 more",
                Apply = s => { s.MedkitExtraPills += 1; s.MedkitHealBonus += 10f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Soldier, MaxStacks = 2, Name = "Quartermaster", Desc = "Health orbs you pick up heal 30% more, and your 2nd, 3rd and 4th abilities recharge 10% faster",
                Apply = s => { s.OrbHealMult += 0.3f; s.BonusCdMult *= 0.9f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Scattergun }, MaxStacks = 2, Name = "Point Blank", Desc = "The Scattergun's close-range double damage reaches 30% farther, and its shove is 30% harder",
                Apply = s => { s.PointBlankReachMult += 0.3f; s.ScatterShoveMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FlakCannon }, MaxStacks = 2, Name = "Wide Burst", Desc = "Flak bursts are 25% wider, and Fire for Effect recharges 1 s sooner",
                Apply = s => { s.FlakBurstMult += 0.25f; s.FfeCdCut += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.RiotRepeater }, MaxStacks = 2, Name = "Crowd Control", Desc = "Riot Repeater suppression builds 50% faster, and its rubber balls bounce to 1 more enemy",
                Apply = s => { s.SuppressMult += 0.5f; s.RubberBounceBonus += 1; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.AirCannon }, MaxStacks = 2, Name = "Undertow Pump", Desc = "The Undertow meter fills 30% faster, and the health orbs the Air Cannon knocks loose heal 30% more",
                Apply = s => { s.UndertowGainMult += 0.3f; s.ShedHealMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Revolver }, MaxStacks = 2, Name = "Hot Lead", Desc = "The Revolver's hammer comes back 25% faster (Fan the Hammer reloads faster too), and its shot hits 25% harder",
                Apply = s => { s.RevolverCockMult *= 0.75f; s.RevolverShotBonus += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.MendersBow }, MaxStacks = 2, Name = "Steady Draw", Desc = "The Mender's Bow reaches a full draw 20% sooner, and its arrows pierce 1 more",
                Apply = s => { s.BowDrawMult *= 0.8f; s.BowPierceBonus += 1; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TwinRifle, WeaponId.TwinRifleAuto }, MaxStacks = 2, Name = "Kill Zone", Desc = "The Twin Rifle fires 2 more bursts before it reloads, and reloads 30% faster; the Twin Rifle Auto's crossfire hits for 0.25x more",
                Apply = s => { s.TwinBurstBonus += 2; s.TwinReloadMult *= 0.7f; s.CrossZoneMult += 0.4f; s.CrossBonus += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Railgun }, MaxStacks = 2, Name = "Supercharge", Desc = "The Railgun's charged path lasts 0.5 s longer and burns 40% harder",
                Apply = s => { s.RailTrailBonus += 0.5f; s.RailBurnMult += 0.4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BurstSmg }, MaxStacks = 2, Name = "Redline", Desc = "The Burst SMG fires 2 more rounds a burst, and its bursts come 20% faster",
                Apply = s => { s.SmgBurstBonus += 2; s.SmgPaceMult /= 1.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.DoubleBarrel }, MaxStacks = 2, Name = "Quick Loader", Desc = "The Double Barrel reloads 25% faster, and its pellets keep full damage 30% farther",
                Apply = s => { s.DbReloadMult *= 0.75f; s.DbFullMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.GrenadeLauncher }, MaxStacks = 2, Name = "Heavy Drum", Desc = "The Grenade Launcher holds 2 more grenades a drum, and Danger Close is 20% wider",
                Apply = s => { s.GlDrumBonus += 2; s.GlRainMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.OutOfAmmo }, MaxStacks = 2, Name = "Gun Kata", Desc = "Out of Ammo's rifle arms swat bullets 25% farther out and recover 30% faster",
                Apply = s => { s.SwatReachMult += 0.25f; s.SwatCdMult *= 0.7f; } },
        };

        /// The Soldier's abilities, and the ones only very rare cards give (Shockwave, Overdrive, Blink, Starburst, Turret). (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] SoldierAbilities =
        {
            new AbilityDef
            {
                Id = AbilityId.Barrier, Kit = Kit.Soldier, Role = Role.Tank, Choice = 0,
                Name = "Barrier", Cooldown = 12f, Desc = "A ring of plates that stops bullets and keeps enemies out. Press again to blow it outward: the more it stopped, the harder it hits.",
                Capstone = "Bullets that hit the barrier are reflected back as your own.",
                Bot = b => b.Danger,
            },
            new AbilityDef
            {
                Id = AbilityId.MendPulse, Kit = Kit.Soldier, Role = Role.Healer, Choice = 0,
                Name = "Mend Pulse", Cooldown = 10f, Desc = "A heartbeat line runs round you: each beat heals an ally or hits an enemy. When it closes, it heals everyone inside and revives the downed.",
                Capstone = "As it closes, it also erases enemy bullets inside.",
                Bot = b => b.AllyHurt,
            },
            new AbilityDef
            {
                Id = AbilityId.PoisonDart, Kit = Kit.Soldier, Role = Role.Dps, Choice = 0,
                Name = "Poison Dart", Cooldown = 8f, Desc = "Poison the nearest enemy; the poison spreads when it dies.",
                Capstone = "Spreads to 5 enemies at a time, at full strength.",
                Bot = b => b.HaveTarget && b.TargetD < 700f,
            },
            new AbilityDef
            {
                Id = AbilityId.Shockwave, Instant = true,
                Name = "Shockwave", Cooldown = 14f, Desc = "Leap and punch the floor: the shockwave erases bullets and shoves enemies back.",
                Capstone = "The wave runs out 300 px.",
                Bot = b => b.Danger,
            },
            new AbilityDef
            {
                Id = AbilityId.Overdrive,
                Name = "Overdrive", Cooldown = 18f, Desc = "Your weapon goes red hot: double fire rate for a few seconds.",
                Capstone = "+1 extra projectile while it lasts.",
            },
            new AbilityDef
            {
                Id = AbilityId.Blink,
                Name = "Blink", Cooldown = 7f, Desc = "Strike down at your cursor as lightning.",
                Capstone = "Erases enemy bullets where you leave and where you land.",
                Bot = b => b.BotDanger > 2.5f,
            },
            new AbilityDef
            {
                Id = AbilityId.Starburst, Instant = true,
                Name = "Starburst", Cooldown = 9f, Desc = "Spin, throwing heavy stars all round you.",
                Capstone = "Fires 48 shots instead of 24.",
                Bot = b => b.Danger || b.HaveTarget && b.TargetD < 230f,
            },
            new AbilityDef
            {
                Id = AbilityId.Turret,
                Name = "Turret", Cooldown = 20f, Desc = "A turret on four legs keeps at your side and shoots for a while.",
                Capstone = "Two turrets, one each side.",
            },
            new AbilityDef
            {
                Id = AbilityId.Roar, Kit = Kit.Soldier, Role = Role.Tank, Choice = 1, Instant = true,
                Name = "Roar", Cooldown = 14f, Desc = "Every enemy targets you, and you take less damage. Then a lion of hot iron roars at your cursor: it burns up shots, blows enemies back and stuns them.",
                Capstone = "Also knocks enemies within 250 px back and slows them for 2 s.",
                Bot = b => b.HaveTarget && (b.Players > 1 && (b.AllyThreatened || b.Me.Hp < b.Me.MaxHp * 0.5f)  // draw the enemies off a teammate in trouble,
                    || b.TargetD < 260f && b.NearEnemies >= 3),  // or blow a crowd off itself
            },
            new AbilityDef
            {
                Id = AbilityId.Bulldoze, Kit = Kit.Soldier, Role = Role.Tank, Choice = 2,
                Name = "Bulldoze", Cooldown = 10f, Desc = "Charge through them with your shoulder. Press again for a clothesline, and again for a dropkick that shakes the floor.",
                Capstone = "Erases enemy bullets along each charge.",
            },
            new AbilityDef
            {
                Id = AbilityId.DeployableCover, Kit = Kit.Soldier, Role = Role.Tank, Choice = AbilityDef.Fourth, ExtraCharges = 1,  // the lobby's 4th choice (DeployableCover.cs)
                Name = "Deployable Cover", Cooldown = CoverCooldown, Desc = "Punch the floor: a row of steel plates bursts up, throws enemies and stops their bullets. Press again to march it on, twice.",
                Capstone = "Each plate takes 180 damage, and each charge comes back 25% sooner.",
                Bot = b => b.Danger || b.NearEnemies >= 3,
            },
            new AbilityDef
            {
                Id = AbilityId.Adrenaline, Kit = Kit.Soldier, Role = Role.Healer, Choice = 1,
                Name = "Adrenaline Shot", Cooldown = AdrenalineCooldown, Desc = "A shot for you and a dart for every ally near: you all run faster, shoot faster and take less damage.",
                Capstone = "Reaches allies within 400 px, and lasts 2 s longer.",
                Bot = b => b.HaveTarget,
            },
            new AbilityDef
            {
                Id = AbilityId.Medkit, Kit = Kit.Soldier, Role = Role.Healer, Choice = 2,
                Name = "Deployable Medkit", Cooldown = MedkitCooldown, Desc = "The case opens into a mortar. It fires pills that heal allies, pick up the downed or hit enemies, then a giant one at your cursor.",
                Capstone = "Fires 5 pills before the giant one.",
                Bot = b => b.AllyHurt,
            },
            new AbilityDef
            {
                Id = AbilityId.DecoyDummy, Kit = Kit.Soldier, Role = Role.Healer, Choice = AbilityDef.Fourth, ExtraCharges = DecoyCharges - 1,  // the lobby's 4th choice (DecoyDummy.cs)
                Name = "Decoy Dummy", Cooldown = DecoyCooldown, Desc = "Put down an inflatable soldier. Enemies near it run over and beat it up, and it swings back at them.",
                Capstone = "Dummies have 50% more health and hit back twice as hard.",
                Bot = b => b.Danger || b.NearEnemies >= 3,
            },
            new AbilityDef
            {
                Id = AbilityId.Airstrike, Kit = Kit.Soldier, Role = Role.Dps, Choice = 1,
                Name = "Airstrike", Cooldown = 16f, Desc = "Call a jet to carpet a line with bombs.",
                Capstone = "A second wall lands 160 px further out, half a second later.",
            },
            new AbilityDef
            {
                Id = AbilityId.Claymore, Kit = Kit.Soldier, Role = Role.Dps, Choice = 2, ExtraCharges = ClaymoreCharges - 1,  // (Claymore.cs)
                Name = "Claymore", Cooldown = ClaymoreCooldown, Desc = "Plant a mine at your cursor; the first enemy to step into the cone in front of it sets off a wide blast.",
                Capstone = "Each claymore re-arms once after its first blast: it goes off twice.",
                Bot = b => b.HaveTarget && b.TargetD < 420f,
            },
            new AbilityDef
            {
                Id = AbilityId.TacticalVest, Kit = Kit.Soldier, Role = Role.Dps, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (TacticalVest.cs)
                Name = "Tactical Vest", Cooldown = VestCooldown, Desc = "Pop 3 random gadgets off your vest onto the floor to grab and use.",
                Capstone = "Pops 4 gadgets, and they stay on the floor until you grab them.",
                Bot = b => b.HaveTarget && b.TargetD < 600f,
            },
            new AbilityDef
            {
                Id = AbilityId.DeployableTurret, Kit = Kit.Soldier, Role = Role.Dps, Choice = AbilityDef.Ult,  // the default ultimate, key 0 of the lobby's Ultimate row (DeployableTurret.cs)
                Name = "Deployable Turret", Cooldown = DtCooldown, Desc = "Climb into a heavy turret that spools up to a fast piercing fire.",
                Capstone = "Fires 26 s, rounds pierce 4, and the blast does double.",
                Bot = b => b.HaveTarget && b.NearEnemies >= 3 && b.TargetD < 480f,
            },
        };
    }
}
