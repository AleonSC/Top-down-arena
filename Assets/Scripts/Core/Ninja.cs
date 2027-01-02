using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Ninja: quick and lightly protected (85% health, 12% faster), with thrown blades and fast melee for
    /// every role. Tanks misdirect (clones, smoke, Ceremonial Armor), healers keep the party up from close by (mist,
    /// swapping places, wards), and DPS strike from the shadows (Shadow Step, Vanish's ambush, Blade Fan).
    public partial class Game
    {
        // The Katana (Katana.cs; Docs/KatanaCombo.md): five quick slashes, Engetsu, the Momentum Burst; the Hayate dash on the weapon-action key.
        // Damage is x the weapon's.
        public static readonly float[] KatanaWaits = { 0.11f, 0.11f, 0.11f, 0.11f, 0.17f, 0.4f, 0.5f };  // each step holds the next one off this long
        public const float KatanaSlashArc = 90f, KatanaSlashMult = 0.5f, KatanaSlashTime = 0.08f, KatanaSlashAt = 0.035f, KatanaSlashShove = 3f;  // a quick slash: how long it takes, when it lands (its shove small, or nine a second would push them out of reach)
        public const float KatanaMoonStep = 30f, KatanaMoonStepTime = 0.12f, KatanaMoonReach = 130f, KatanaMoonMult = 1.4f, KatanaMoonTime = 0.2f, KatanaMoonAt = 0.16f, KatanaMoonShove = 40f;  // Engetsu: a step into a full-moon spin
        public const float KatanaBurstRadius = 150f, KatanaBurstPush = 120f, KatanaBurstMult = 1.2f, KatanaBurstStun = 0.6f, KatanaBurstAt = 0.18f, KatanaPlant = 0.3f;  // the Momentum Burst: when the blade goes in, how long you're planted
        public const int KatanaCaltropCount = 10, KatanaCaltropMax = 40;  // a Burst's (+2 a extra projectile), and the most you can have lying
        public const float KatanaToss = 0.25f, KatanaCaltropLife = 8f, KatanaCaltropMult = 0.2f, KatanaCaltropSlow = 0.5f;  // thrown 60-150 px out
        public const float KatanaDashLen = 120f, KatanaDashTime = 0.09f, KatanaDashWidth = 16f, KatanaDashMult = 0.5f, KatanaDashCd = 0.25f, KatanaDashKeep = 0.15f;  // the Hayate dash: its line's half width; a press this early is kept
        public const float KatanaIdleReset = 1f;    // the combo starts over after this long without a move
        public const float KatanaExtraMult = 0.6f;  // +1: Engetsu and the dash strike once more at this; also +2 caltrops and a 25% wider Burst
        public const float KatanaSlashHold = 0.012f, KatanaDashHold = 0.02f, KatanaMoonHold = 0.045f, KatanaHoldPer = 0.005f;  // your own hits' hit-pause: the picture holds this long; Engetsu's and the dash's this much more per extra enemy (up to 3 more)
        const float KunaiBonus = 0.5f;  // a kunai hits an enemy that isn't after you this much harder

        // --- Weapons ------------------------------------------------------------------

        /// A Ninja weapon's attack. `extra` is the number of extra projectiles; each weapon uses them its own way.
        void FireNinjaWeapon(Player p, float aim, V2 dir, V2 muzzle, float dmg, int extra)
        {
            p.SwingCount++;
            var w = p.Weapon;  // its Speed, Life, Damage, Reach and Grow (Defs)
            switch (w.Id)
            {
                case WeaponId.Kusarigama:
                    FireKusarigama(p, aim, p.AimAt, dmg, extra);  // its string of five (Kusarigama.cs)
                    break;
                case WeaponId.BoStaff:
                    FireBoStaff(p, aim, dmg, extra);  // the stance's next step (BoStaff.cs)
                    break;
                case WeaponId.FumaShuriken:
                    FireFuma(p, aim, dmg);  // the next step of its stance's chain (FumaOrbit.cs)
                    break;
                case WeaponId.AcupunctureNeedles:
                    break;  // its chain goes from TickPincushion, never from FireVolley (AcupunctureNeedles.cs)
                case WeaponId.SpiritFan:
                    break;  // its chain goes from FanTrigger, never from FireVolley (SpiritFan.cs)
                case WeaponId.Ofuda:
                    break;  // held, never fired: TickSerpent (Ofuda.cs)
                case WeaponId.Shuriken:
                    ThrowSkipStars(p, aim, muzzle, dmg, extra);  // Skipping Stars (SkipStars.cs); the Great Star stance never fires (GreatStar.cs)
                    break;
                case WeaponId.Nodachi:
                    FireNodachi(p, aim, dmg, extra);  // the next step of the stance you're in (Nodachi.cs)
                    break;
                case WeaponId.TwinTessen:
                    FireTessen(p, aim, dmg, extra);  // the next step of the Paper Crane (TwinTessen.cs)
                    break;
                case WeaponId.Nunchaku:
                    FireNunchaku(p, aim, dmg, extra);  // the next step of the stance you're in (Nunchaku.cs)
                    break;
                case WeaponId.Katana:
                    FireKatana(p, aim, dmg, extra);  // the combo's next step (Katana.cs)
                    break;
                case WeaponId.DragonFangKunai:
                    ThrowDragonFang(p, dir, muzzle, dmg);  // one huge kunai at a time, bouncing from enemy to enemy (DragonFang.cs)
                    break;
            }
        }

        /// How much harder a Ninja's direct hit lands: Kunai on enemies that aren't after you, and Vanish's
        /// ambush (the next hit after vanishing, used up by it). Only for shots and swings, not burns or zones.
        float NinjaHitMult(int owner, byte kind, Enemy e)
        {
            Player p;
            if (!Players.TryGetValue(owner, out p))
                return 1f;
            float m = 1f;
            if (kind == Defs.KunaiShot && e.TargetId != owner)
                m *= 1f + KunaiBonus;
            if (p.AmbushT > 0f)
            {
                m *= p.Stats.AmbushMult * p.BlinkBoost;
                p.AmbushT = 0f;
                p.BlinkBoost = 1f;
                BroadcastFx(FxKind.Spark, e.Pos, new Rgba(0.75f, 0.6f, 1f), 30f, 0.3f, Sfx.SwingHeavy);
            }
            return m;
        }

        // --- Abilities ------------------------------------------------------------------

        /// The Ninja: FireNinjaWeapon, NinjaAbility, TickNinjas. See KitDef (Classes.cs) for what each hook does.
        internal static readonly KitDef NinjaKit = new KitDef
        {
            Id = Kit.Ninja, Name = "Ninja", Icon = "class_ninja", HpMult = 0.85f, SpeedMult = 1.12f,
            DodgeCdMult = 0.7f, SprintBoostMult = 1.4f, SprintTimeMult = 1.4f,  // Dodge 0.77 s; sprint +70% over 3.1 s
            Blurb = "Thrown blades and quick melee with tricks and misdirection: stars that come back, stances, smoke and shadow clones. Fast (+12% move speed), with a quicker Dodge (30% shorter cooldown) and a faster, longer sprint (+70% for 3.1 s), but lightly protected (85% health): hit, slip away, hit again.",
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireNinjaWeapon(p, aim, dir, muzzle, dmg, extra),
            Ability = (g, p, id, target) => g.NinjaAbility(p, id, target),
            Tick = (g, dt) => g.TickNinjas(dt),
        };

        /// The Ninja's weapons (FireNinjaWeapon).
        /// Each entry's Kit, Role and Choice place it in the lobby (Defs.Weapons gathers every class's list).
        internal static readonly WeaponDef[] NinjaWeapons =
        {
            // Tank
            new WeaponDef { Id = WeaponId.Kusarigama, Range = (g, p, w, x) => KusariReachOf(p, w.Grow * x), BotAlt = KusarigamaBotAlt, Kit = Kit.Ninja, Role = Role.Tank, Choice = 0, Damage = 26f, Reach = 200f, Grow = 20f, Melee = true, ExtraDesc = "+20 px reach and +20% damage", Name = "Kusarigama", FireInterval = 0.55f,
                Desc = "Primary Fire: Two cuts, the sickle thrown out, the weight slammed down, then a leaping chop.\n\nAlternative Fire: Dragnet: haul everyone in front of you to your feet." },
            new WeaponDef { Id = WeaponId.BoStaff, Range = (g, p, w, x) => MeleeReach(p, BoRangeOf(p) + w.Grow * x), BotAlt = BoStaffBotAlt, Kit = Kit.Ninja, Role = Role.Tank, Choice = 1, Damage = 16f, Reach = 122f, Grow = 20f, Melee = true, ExtraDesc = "+20 px reach and +15% damage on every move", Name = "Bo Staff", FireInterval = 0.47f,
                Desc = "Primary Fire: A staff with two four-step combo stances: quick strikes all round you, or long heavy ones down a line.\n\nAlternative Fire: Switch stance with a strike: swing round the planted staff with both feet, or run them back behind it (5 s cooldown each way; in between, it only switches)." },
            new WeaponDef { Id = WeaponId.FumaShuriken, Range = (g, p, w, x) => FumaReach * FumaThrowFar(p), BotAlt = FumaShurikenBotAlt, Kit = Kit.Ninja, Role = Role.Tank, Choice = 2, Damage = 39f, BotRange = 280f, ExtraDesc = "+1 shuriken (up to 4): thrown out to the side, or on the same wire for +25% damage", Name = "Fuma Shuriken", FireInterval = 0.7f, Sound = Sfx.FumaThrow,
                Desc = "Primary Fire: A giant star thrown in a chain of four, cutting everything out and back.\n\nAlternative Fire: Change stance with a move: Reel In hauls them to your feet and puts the star on a wire round you; Fling Off throws them back out." },
            new WeaponDef { Id = WeaponId.Nodachi, BotAlt = NodachiBotAlt, Kit = Kit.Ninja, Role = Role.Tank, Choice = 3, Damage = 20f, Reach = 150f, Melee = true, BotRange = 140f, ExtraDesc = "+1 crack after Kabuto-wari's, 45 px farther down the line (60%)", Name = "Nodachi", FireInterval = 0.3f,
                Desc = "Primary Fire: A tall katana with two four-step combo stances: wide sweeps, or quick moves that block.\n\nAlternative Fire: Switch stance with a cut: hop back into guard, or dash through them into the storm (5 s cooldown each way; in between, it only switches)." },
            // Healer
            new WeaponDef { Id = WeaponId.AcupunctureNeedles, BotAlt = AcupunctureNeedlesBotAlt, Kit = Kit.Ninja, Role = Role.Healer, Choice = 0, Speed = 1300f, Life = 0.46f, Damage = 13f, ExtraDesc = "+1 needle on every throw", Name = "Acupuncture Needles", FireInterval = 0.43f, Sound = Sfx.NeedleFlick,
                Desc = "Primary Fire: Two needles and a leap that throws five more. They stick in enemies, and in hurt teammates to heal them. Then a palm thrust drives them all out: 6 damage each, or a 20 HP heal.\n\nAlternative Fire: Straw Doll: bind the enemies near your cursor to a doll and stab it. Giant needles drop on all of them: 3 x 16 damage, then 40 that throws them up. Heals the most hurt player for 25 (9 s cooldown)." },
            new WeaponDef { Id = WeaponId.SpiritFan, Range = (g, p, w, x) => FanReachOf(p), BotAlt = SpiritFanBotAlt, Kit = Kit.Ninja, Role = Role.Healer, Choice = 1, Damage = 18f, Reach = 250f, BotRange = 150f, ExtraDesc = "+15% damage and healing", Name = "Spirit Fan", FireInterval = FanBaseInterval, Sound = Sfx.FanDraw,
                Desc = "Primary Fire: Updraft, a chain of three: draw every enemy ahead of you into one clump, throw it up in a whirlwind, then leap and bring the fan down on it, a blast that heals allies in it.\n\nAlternative Fire: Great Fan: your fan grows huge and sweeps everything in front of you: enemies are thrown back, their bullets turn into your own darts, and allies heal 10 (8 s cooldown).",
                AreaDesc = "the whirlwind and the Downburst 25% bigger", BarrageDesc = "+15% damage and healing per stack" },
            new WeaponDef { Id = WeaponId.Ofuda, Range = (g, p, w, x) => SerpentReachOf(p), BotAlt = OfudaBotAlt, Kit = Kit.Ninja, Role = Role.Healer, Choice = 2, Speed = 380f, Damage = 11f, BotRange = 260f, ExtraDesc = "+8 charms and +15% damage", Name = "Ofuda", FireInterval = 0.25f, Sound = Sfx.SerpentPour,
                Desc = "Primary Fire: Paper Serpent: hold to pour out a ribbon of charms that follows your cursor. It cuts every enemy along it, heals the allies it coils round, and stops small bullets at the cost of a charm each.\n\nAlternative Fire: Torii Gate: a gate rises ahead for 4 s. Enemy bullets burn on it, your side's shots (and the serpent) come through 40% stronger, and allies who walk through heal and speed up (9 s cooldown).",
                AreaDesc = "the Paper Serpent cuts and heals 25% wider, and the Torii Gate is 25% wider", BarrageDesc = "+8 charms a stack" },
            new WeaponDef { Id = WeaponId.TwinTessen, Mods = WeaponMods.As(ModId.Homing, WeaponKind.Area), BotAlt = TwinTessenBotAlt, Kit = Kit.Ninja, Role = Role.Healer, Choice = 3, Damage = 10f, Reach = 168f, Melee = true, BotRange = 130f, ExtraDesc = "+15% damage, +2 cranes and +2 petals", Name = "Twin Tessen", FireInterval = 0.8f,
                Desc = "Primary Fire: The Paper Crane, a chain of five: a giant fan opens across everything ahead, silks draw it in close, a lotus throws it up, ten paper cranes come down on it, and a great crane goes through it all. It heals the allies it reaches, and petals fly to the most hurt.\n\nAlternative Fire: Swallow Dance: dash past up to four enemies, untouchable, and back. Your fans shut, and everyone near is cut at once; petals heal the most hurt player for 40 (6 s cooldown).",
                AreaDesc = "the Lotus and Swallow Dance reach 25% wider" },
            // DPS
            new WeaponDef { Id = WeaponId.Shuriken, Kit = Kit.Ninja, Role = Role.Dps, Choice = 0, Speed = 780f, Life = 0.7f, Damage = 24f, ExtraDesc = "every star skips twice more and hits 25% harder", Name = "Shuriken", FireInterval = 0.35f, Sound = Sfx.ShurikenThrow,
                Desc = "Primary Fire: A heavy star that skips from enemy to enemy. Every third throw is two that fly back to you.\n\nAlternative Fire: Switch to a huge star: draw a route and ride it there and back, cutting and throwing enemies aside." },
            new WeaponDef { Id = WeaponId.Katana, BotAlt = KatanaBotAlt, Kit = Kit.Ninja, Role = Role.Dps, Choice = 1, Damage = 20f, Reach = 100f, Melee = true, ExtraDesc = "+1: the full-moon spin and the dash strike once more (60%), two more caltrops and a wider Momentum Burst", Name = "Katana", FireInterval = 0.22f,
                Desc = "Primary Fire: Five quick slashes, a full-moon spin, then a ground slam that stuns and scatters caltrops. Parry to start the quick slashes again.\n\nAlternative Fire: A cutting dash, ready again almost at once." },
            new WeaponDef { Id = WeaponId.DragonFangKunai, Range = DragonFangRange, BotAlt = KunaiBotAlt, Kit = Kit.Ninja, Role = Role.Dps, Choice = 2, Speed = DragonFangSpeed, Life = 0.8f, Damage = 38f, BotRange = 420f, ExtraDesc = "+2 bites a throw (up to 12)", Name = "Dragon Fang Kunai", FireInterval = 0.3f, Sound = Sfx.ShotKunai,
                Desc = "Primary Fire: Huge kunai, two out at once, each with a fire dragon behind it. Dragon's Hunger cards let it bite up to 12 enemies in turn, 10% harder each bite, bouncing off walls to bite again; the 12th bite bursts.\n\nAlternative Fire: Blink to where it bit last, and your next hit lands double." },
            new WeaponDef { Id = WeaponId.Nunchaku, BotAlt = NunchakuBotAlt, Kit = Kit.Ninja, Role = Role.Dps, Choice = 3, Damage = 20f, Reach = 95f, Melee = true, ExtraDesc = "+1 wave after Thunderclap and Long Link, 40 px farther out (60%)", Name = "Nunchaku", FireInterval = 0.3f,
                Desc = "Primary Fire: A four-step combo for each stance. Storm hits fast and hard up close. Windmill spins both chucks as wheels that send shots back while you stand and while you attack.\n\nAlternative Fire: Change stance with a leap. Going back to Storm throws every shot you deflected out again." },
        };

        /// The Ninja's own upgrade cards: Rare upgrades of its 1st abilities (RequiresAbility), and cards for its weapons
        /// (Weapons) or the whole class (Kit). Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] NinjaCards =
        {
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ShadowClone, MaxStacks = 2, Name = "Mirror Image", Desc = "Shadow Clone lasts 2 s longer and its clones have 50% more health",
                Apply = s => { s.CloneBonusTime += 2f; s.CloneHpMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SmokeBomb, MaxStacks = 2, Name = "Thick Smoke", Desc = "Smoke Bomb is 40% bigger and lasts 2 s longer",
                Apply = s => { s.SmokeRadiusMult += 0.4f; s.SmokeBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SenbonSeekers, MaxStacks = 2, Name = "Hidden Needles", Desc = "Senbon Seekers' needles hit 30% harder, and their poison stacks 2 higher",
                Apply = s => { s.SbDmgMult += 0.3f; s.SbStackBonus += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.CeremonialArmor, MaxStacks = 2, Name = "Tempered Steel", Desc = "Ceremonial Armor's plates have 50% more health",
                Apply = s => s.PlateHpMult += 0.5f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BambooGrove, MaxStacks = 2, Name = "Rhizome", Desc = "Bamboo Grove reaches 30% farther and its bleed lasts 50% longer",
                Apply = s => { s.BgRadiusMult += 0.3f; s.BgBleedMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.HealingDash, MaxStacks = 2, Name = "Morning Dew", Desc = "Healing Dash's footprints heal 50% more and are 25% bigger",
                Apply = s => { s.MistHealMult += 0.5f; s.MistRadiusMult += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Substitution, MaxStacks = 2, Name = "Body Double", Desc = "Substitution's shield is 60% stronger and lasts 2 s longer",
                Apply = s => { s.SubShieldMult += 0.6f; s.SubBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ChakraReserves, MaxStacks = 2, Name = "Deep Reserves", Desc = "Chakra Reserves' Surge lasts 1.5 s longer and it heals 10 more",
                Apply = s => { s.CrBonusTime += Game.CrCardTime; s.CrBonusHeal += Game.CrCardHeal; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SpiritWard, MaxStacks = 2, Name = "Sacred Seal", Desc = "Spirit Ward is 40% bigger and lasts 3 s longer",
                Apply = s => { s.WardRadiusMult += 0.4f; s.WardBonusTime += 3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ShadowStep, MaxStacks = 2, Name = "Assassinate", Desc = "Shadow Step strikes 60% harder and reaches enemies 30% farther",
                Apply = s => { s.StepDmgMult += 0.6f; s.StepRangeMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Vanish, MaxStacks = 2, Name = "Unseen Blade", Desc = "Vanish lasts 1.5 s longer and your ambush hit deals one more times its damage",
                Apply = s => { s.VanishBonusTime += 1.5f; s.AmbushMult += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BladeFan, MaxStacks = 2, Name = "Storm of Steel", Desc = "Blade Fan throws 6 more kunai",
                Apply = s => s.FanExtraKunai += 6 },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SpiritAvatar, MaxStacks = 2, Name = "Kami Vessel", Desc = "Spirit Avatar lasts 2 s longer, and its Moon Cleave winds up 0.2 s faster",
                Apply = s => { s.SpBonusTime += Game.SpVesselTime; s.SpWindCut += Game.SpVesselWind; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ForbiddenPath, MaxStacks = 2, Name = "Forbidden Hunger", Desc = "Forbidden Path's combo hits 20% harder, and each kill heals twice as much",
                Apply = s => { s.FpDmgMult += Game.FpHungerDmg; s.FpKillHealMult += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.HundredPaperCranes, MaxStacks = 2, Name = "Thousand Folds", Desc = "Hundred Paper Cranes folds 20 more cranes, and they hit 15% harder",
                Apply = s => { s.HpcMore += Game.HpcFoldsMore; s.HpcDmgMult += Game.HpcFoldsDmg; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.AstralProjection, MaxStacks = 2, Name = "Astral Bond", Desc = "Astral Projection lasts 2 s longer, and its astral bolts hit 25% harder",
                Apply = s => { s.ApBonusTime += Game.ApBondTime; s.ApDmgMult += Game.ApBondDmg; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.PressurePointPress, MaxStacks = 2, Name = "Hundred Meridians", Desc = "Pressure Point Press marks 2 more enemies, and its presses hit 20% harder",
                Apply = s => { s.PppMore += Game.PppMeridianMore; s.PppDmgMult += Game.PppMeridianDmg; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.FiveShadowGong, MaxStacks = 2, Name = "Temple Bronze", Desc = "Five Shadow Gong's cuts hit 20% harder, and its smoke spreads 25% wider",
                Apply = s => { s.FsgDmgMult += Game.FsgBronzeDmg; s.FsgSmokeMult += Game.FsgBronzeSmoke; } },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Ninja, MaxStacks = 2, Name = "Ghost Step", Desc = "+6% move speed, and you take 30% less damage for 1 s after you dodge (1 s longer per extra copy)",
                Apply = s => { s.SpeedMult += 0.06f; s.GhostCut = 0.3f; s.GhostTime += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Kusarigama }, MaxStacks = 2, Name = "Heavy Weight", Desc = "The Kusarigama's Slam is 25% wider and stuns 0.4 s longer",
                Apply = s => { s.KusariSlamMult += 0.25f; s.KusariStunBonus += 0.4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BoStaff }, MaxStacks = 2, Name = "Iron Bo", Desc = "The Bo Staff's Pole Kick and Floodgate push 40% farther, and Whirlpool and Heaven Pillar hit 30% harder",
                Apply = s => { s.BoKnockMult += 0.4f; s.BoFinishMult += 0.3f; } },
            new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FumaShuriken }, MaxStacks = 1, Name = "Star Thief", Desc = "A perfect parry in the Fuma Shuriken's Orbit stance keeps the shot as a small star circling you (up to 5); they fly back at whoever fired them",
                Apply = s => s.StarThief = true },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FumaShuriken }, MaxStacks = 2, Name = "Long Loop", Desc = "The Fuma Shuriken's throws reach 20% farther, and its Orbit circle is 20% wider",
                Apply = s => { s.FumaLoopMult += 0.2f; s.FumaOrbitMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.AcupunctureNeedles }, MaxStacks = 2, Name = "Potent Dose", Desc = "The Acupuncture Needles and the Straw Doll heal 30% more, and the palm thrust drives needles out 30% harder",
                Apply = s => { s.DoseMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.SpiritFan }, MaxStacks = 2, Name = "Gale Fan", Desc = "The Spirit Fan's Draw and Great Fan reach 25% farther, and it heals 30% more",
                Apply = s => { s.FanReachMult += 0.25f; s.FanHealMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Ofuda }, MaxStacks = 2, Name = "Blessed Paper", Desc = "The Paper Serpent is 8 charms longer, the Torii Gate 25% wider, and both heal 30% more",
                Apply = s => { s.SerpentCharmBonus += 8; s.ToriiWidthMult += 0.25f; s.SerpentHealMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Shuriken }, MaxStacks = 2, Name = "Barbed Stars", Desc = "Every star skips once more, and its skips hit 40% harder",
                Apply = s => { s.StarSkips++; s.StarSkipMult += 0.4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Katana }, MaxStacks = 2, Name = "Honed Edge", Desc = "The Momentum Burst shoves 30% farther, and caltrops last 2 s longer",
                Apply = s => { s.BurstPushMult += 0.3f; s.CaltropBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.DragonFangKunai }, MaxStacks = 3, Name = "Dragon's Hunger", Desc = "The Dragon Fang Kunai bites 4 more enemies a throw (up to 12)",
                Apply = s => s.FangBites += Game.DragonFangHungerBites },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.DragonFangKunai }, MaxStacks = 2, Name = "Shadow Mark", Desc = "The hit after a Dragon Fang blink deals 40% more, and marks last 2 s longer",
                Apply = s => { s.KunaiBlinkMult += 0.4f; s.KunaiMarkBonus += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Nunchaku }, MaxStacks = 2, Name = "Iron Links", Desc = "The Windmill's wheels are 25% wider, and each shot thrown back out as you return to Storm deals 3 more",
                Apply = s => { s.NunDiscMult += 0.25f; s.NunSwatBonus += 3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Nodachi }, MaxStacks = 2, Name = "Tamahagane", Desc = "The Nodachi's sweeps, Kabuto-wari and Issen reach 15% farther, and Mamori's moves block shots in a 30° wider cone",
                Apply = s => { s.NodReachMult += 0.15f; s.NodConeBonus += 30f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TwinTessen }, MaxStacks = 2, Name = "Divine Wind", Desc = "The Twin Tessen's Swallow Dance passes two more enemies, and its petals heal 50% more",
                Apply = s => { s.TtDanceMore += 2; s.TtHealMult += 0.5f; } },
        };

        /// The Ninja's abilities and ultimates. Each one's entry is in its ability's own file, with its numbers and code. (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] NinjaAbilities =
        {
            ShadowCloneDef(),
            SmokeBombDef(),
            CeremonialArmorDef(),
            BambooGroveDef(),
            HealingDashDef(),
            SubstitutionDef(),
            SpiritWardDef(),
            ChakraReservesDef(),
            ShadowStepDef(),
            VanishDef(),
            BladeFanDef(),
            SenbonSeekersDef(),
            ThousandClonesDef(),
            BlossomStormDef(),
            DeathLotusDef(),
        };

        /// Ninja abilities and ultimates. Returns false if `id` isn't one.
        bool NinjaAbility(Player p, AbilityId id, V2 target)
        {
            var s = p.Stats;
            bool cap = castMastered;
            float pw = castPower;
            switch (id)
            {
                case AbilityId.ShadowClone:
                    CastShadowClone(p, cap, pw);  // ShadowClone.cs
                    return true;
                case AbilityId.SmokeBomb:
                    CastSmokeBomb(p, cap);  // SmokeBomb.cs
                    return true;
                case AbilityId.CeremonialArmor:  // Ceremonial Armor (CeremonialArmor.cs)
                    SummonCerePlate(p, pw, cap);
                    return true;
                case AbilityId.BambooGrove:  // Bamboo Grove (BambooGrove.cs)
                    CastBambooGrove(p, pw, cap);
                    return true;
                case AbilityId.SenbonSeekers:  // Senbon Seekers (SenbonSeekers.cs)
                    CastSenbon(p, pw, cap);
                    return true;
                case AbilityId.HealingDash:
                    CastHealingDash(p, cap, pw);  // HealingDash.cs
                    return true;
                case AbilityId.Substitution:
                    Substitute(p, target, SubShield * s.SubShieldMult * pw, SubShieldTime + s.SubBonusTime, cap);  // Substitution.cs
                    return true;
                case AbilityId.ChakraReserves:  // Chakra Reserves (ChakraReserves.cs)
                    CastChakraReserves(p, target, pw, cap);
                    return true;
                case AbilityId.SpiritWard:
                    CastSpiritWard(p, target, cap, pw);  // SpiritWard.cs
                    return true;
                case AbilityId.ShadowStep:
                    CastShadowStep(p, target);  // ShadowStep.cs
                    return true;
                case AbilityId.Vanish:
                    CastVanish(p, cap);  // Vanish.cs
                    return true;
                case AbilityId.BladeFan:
                    CastBladeFan(p, cap);  // BladeFan.cs
                    return true;

                // Ultimates
                case AbilityId.ThousandClones:
                    CastThousandClones(p, cap);  // ThousandClones.cs
                    return true;
                case AbilityId.BlossomStorm:
                    CastBlossomStorm(p, cap);  // BlossomStorm.cs
                    return true;
                case AbilityId.DeathLotus:
                    CastDeathLotus(p, target, cap);  // DeathLotus.cs
                    return true;
            }
            return false;
        }

        /// Host: move a player. Players move themselves, so their own game is told (the host's player directly).
        void MovePlayer(Player q, V2 pos)
        {
            q.Pos = pos;
            q.Disp = pos;
            var w = Proto.Begin(Msg.Teleport);
            w.Write(q.Id);
            w.Write(pos);
            session.Broadcast(Proto.End(w));
        }

        /// Where a teleport (Shadow Step, Blink) really lands: on the floor, never in a wall, pillar or crate (whose
        /// push-out could put you on its far side, off the map) or in the gaps between the Expanding map's rooms. Off
        /// the floor, the spot backs up toward where you stood until it's on it.
        V2 TeleportLanding(V2 from, V2 to, float r)
        {
            const int Steps = 16;
            for (int i = 0; i <= Steps; i++)
            {
                V2 at = ClampToArena(V2.Lerp(to, from, i / (float)Steps), r);
                if ((Props.Count > 0 || LayoutOn) && PushOutOfProps(at, r).FartherThan(at, 0.5f))
                    continue;
                if (RoomsOn && !CurrentWorld.Areas[CurrentWorld.AreaAt(at)].Contains(at))
                    continue;
                return at;
            }
            return from;
        }

        // --- Enemies and bullets --------------------------------------------------------

        readonly List<Minion> clones = new List<Minion>();

        /// Where an enemy aims: at the nearest Shadow Clone if there is one, and at the spot it last saw you if
        /// you've vanished.
        V2 NinjaTarget(Enemy e, Player target, V2 tpos)
        {
            Minion best = null;
            foreach (var m in clones)
                if (best == null || m.Pos.DistanceSq(e.Pos) < best.Pos.DistanceSq(e.Pos))
                    best = m;
            if (best != null)
                return best.Pos;
            if (target != null && target.VanishT > 0f)
                return target.VanishFrom;
            return tpos;
        }

        // --- Bo Staff, Twin Blades and the weapon-action key: weapons that move you ---------------------------------------------
        //
        // As with Lunge, the player's own game moves them (LocalWeaponDash) and tells the host (Msg.WeaponDash),
        // which does the damage (HostWeaponDash).

        // The Alt ids (the kind byte of Msg.WeaponDash) are all in WeaponAlt.cs.

        /// Senbon Seekers' poison ticking (SenbonSeekers.cs).
        void TickPoison(Enemy e, float dt)
        {
            if (e.PoisonT <= 0f)
                return;
            if ((e.PoisonT -= dt) <= 0f)
                e.PoisonDps = 0f;
            else if (e.SpawnT <= 0f)
                DotDamage(e, e.PoisonDps * dt, e.PoisonBy);
        }

        // --- Kunai: the shadow kunai ---------------------------------------------------------------

        public const float KunaiAmbush = 1.5f;  // after a blink, your next hit within this long lands double
        public const float KunaiMarkTime = 3f;  // the mark lasts this long; the weapon-action key blinks you to it

        /// A shadow kunai hit something or ran out: its mark is where you can blink to.
        void ShadowKunaiLanded(Bullet b, V2 at)
        {
            Player p;
            if (!b.ShadowKunai || !Players.TryGetValue(b.Owner, out p))
                return;
            p.KunaiMark = ClampToArena(at, p.Def.BodyR);
            p.KunaiMarkT = KunaiMarkTime + p.Stats.KunaiMarkBonus;  // (Shadow Mark: longer)
        }

        // Local: this machine's player's weapon dashes.
        float twinLocalCd, fumaSwitchLocalCd;
        bool wasWeaponAction;

        /// Your own game, every tick: weapon secondaries go on the weapon-action key (Keybinds, Left Alt by default;
        /// PlayerInput.WeaponAction). The Bo Staff changes stance with a move (BoStaff.cs); the Kusarigama throws its Dragnet (Kusarigama.cs); Twin Blades lunge when the combo is full; the Kunai blinks to its mark; the Shuriken
        /// stars come back.
        void LocalWeaponDash(Player me, V2 move, V2 aimAt, bool weaponAction, float dt)
        {
            twinLocalCd -= dt;
            bool pressed = weaponAction && !wasWeaponAction, released = !weaponAction && wasWeaponAction;
            wasWeaponAction = weaponAction;
            LocalKusariStep(me, dt);  // the Kusarigama's Cut, Backhand and Chop (Kusarigama.cs)
            LocalTwinStep(me, dt);  // the Twin Blades' steps forward (TwinBlades.cs)
            LocalBearStep(me);      // the Bear Totem's steps carry you in (BearClaws.cs)
            LocalGreatStep(me);     // the Greatsword's moves carry you (GreatswordChain.cs)
            LocalLightStep(me, dt);  // the Lightbringer's steps forward (Lightbringer.cs)
            if (LocalSearingDawn(me, aimAt, pressed))
                return;  // the Lightbringer's Searing Dawn (Lightbringer.cs)
            LocalLanceStep(me, dt);  // the Lance's steps forward (Lance.cs)
            if (LocalLanceAlt(me, aimAt, pressed))
                return;  // the Lance's stance change (Lance.cs)
            if (LocalHalberd(me, move, aimAt, pressed, dt))
                return;  // the Halberd's stance, by Hook or Whirl (Halberd.cs)
            if (LocalRapier(me, move, aimAt, pressed, dt))
                return;  // the Rapier's stance, by Passata or Riposte (Rapier.cs)
            LocalAmmoSteps(me, dt);  // (OutOfAmmo.cs)
            LocalStitchSteps(me, move, dt);  // the Burst SMG's steps in (BurstSmg.cs)
            if (LocalMagDump(me, aimAt, pressed, dt))
                return;  // its Mag Dump (MagDump.cs)
            LocalBagKick(me);  // the Riot Repeater's Beanbag shoves you back (RiotRepeater.cs)
            if (LocalBlowback(me, aimAt, pressed, dt))
                return;  // the Twin Rifle's Blowback, and its last burst's kick (TwinBlowback.cs, TwinRifle.cs)
            if (LocalDownpour(me, aimAt, pressed, dt))
                return;  // the Twin Pistols' Downpour (Downpour.cs)
            if (LocalRedLeap(me, dt))
                return;  // in the Gore Mortar's Red Leap (RedLeap.cs)
            if (LocalCallMove(me, dt))
                return;  // a Calling weapon's Alt that moves you (CallingAlts.cs)
            if (LocalBothBarrels(me, aimAt, pressed, dt))
                return;  // the Double Barrel's Both Barrels (BothBarrels.cs)
            if (LocalBulwark(me, aimAt, pressed, released, dt))
                return;  // the Bulwark Barrier's Brace, held, and its steps moving you (BulwarkBarrier.cs)
            LocalBloodLash(me, move, dt);
            if (LocalCenser(me, move, aimAt, pressed, dt))
                return;  // the Censer's Lifeline, and its steps in (Censer.cs)
            if (LocalArcFork(me, pressed, aimAt, dt))
                return;  // Arc Lightning's Forked Volley (ArcLock.cs)
            if (LocalNimbusStorm(me, aimAt, pressed, dt))
                return;  // the Nimbus's Eye of the Storm (Nimbus.cs)
            if (LocalWindClash(me, move, aimAt, pressed, dt))
                return;  // Wind Clash's stance, by Tailwind or Thunderclap (WindClash.cs)
            if (LocalWyvernSlam(me, aimAt, pressed && !me.Downed && me.StunT <= 0f, dt))
                return;  // the Wyvern Staff's Wyrm Slam (WyvernStaff.cs)
            if (LocalBumbleBurst(me, aimAt, pressed && !me.Downed && me.StunT <= 0f, dt))
                return;  // the Bumble Remote's Swarm Burst (BumbleRemote.cs)
            if (LocalRivetFan(me, aimAt, pressed && !me.Downed && me.StunT <= 0f, dt))
                return;  // the Rivet Gun's Rivet Fan (RivetGun.cs)
            if (LocalLateAlts(me, aimAt, weaponAction, pressed && !me.Downed && me.StunT <= 0f, released, dt))
                return;  // the Alts of the weapons that had none (LateAlts.cs)
            if (LocalBallLob(me, aimAt, weaponAction, dt))
                return;  // the balls' Lob, held to aim (BallLob.cs)
            if (SacOn(me))
                return;  // Sacrificial Ritual: the spirit has no Alt (SacrificialRitual.cs)
            if (LocalGolemClot(me, aimAt, pressed && !me.Downed, dt))
                return;  // Blood Golem: Alt is Hurl Clot, the weapon's own is put away (BloodGolem.cs)
            if (LocalTide(me, aimAt, pressed && !me.Downed && me.StunT <= 0f, dt))
                return;  // the Blood Blast's Crimson Tide (BloodBlast.cs)
            if (LocalBearRush(me, aimAt, pressed && !me.Downed && me.StunT <= 0f, dt))
                return;  // the Bear Totem's Bear Rush: a charge on all fours (BearClaws.cs)
            if (LocalWinterfall(me, aimAt, pressed && !me.Downed && me.StunT <= 0f, dt))
                return;  // the Frost Lance's Winterfall (Winterfall.cs)
            if (LocalHeatDump(me, aimAt, pressed && !me.Downed && me.StunT <= 0f, dt))
                return;  // the Railgun's Heat Dump (RailBeam.cs)
            if (LocalKatana(me, aimAt, pressed, dt))
                return;  // the Katana's dash and steps (Katana.cs)
            if (LocalArcKnuckles(me, aimAt, pressed, dt))
                return;  // the Arc Knuckles' Chain Fist, and its chain pulling you (ArcKnucklesChain.cs)
            if (LocalArcanistAlt(me, pressed, released, aimAt))
                return;  // the Orbit Shards' Shard Guard, held, and the Dancing Blades' recall (Arcanist.cs)
            if (LocalTessen(me, move, aimAt, pressed, dt))
                return;  // the Twin Tessen's Swallow Dance, and its steps in (TwinTessen.cs)
            if (LocalHeartThrow(me, pressed, aimAt))
                return;  // the Heart Flail's Open Heart (HeartFlail.cs)
            if (LocalHoneySpray(me, pressed, released, aimAt))
                return;  // the Honeybee Staff's honey spray, held (HoneybeeStaff.cs)
            if (LocalShardSpin(me, pressed, released, aimAt))
                return;  // Ice Shards' Shard Spin, held (IceShardSpin.cs)
            if (LocalNunchaku(me, move, aimAt, pressed, dt))
                return;  // the Nunchaku's stance switch and its steps' walks (Nunchaku.cs)
            if (LocalVowguard(me, aimAt, pressed, dt))
                return;  // the Vowguard's stance switch and its dashes (Vowguard.cs)
            if (LocalHammer(me, aimAt, pressed, dt))
                return;  // the Warhammer's Batter Up, and its steps moving you (Warhammer.cs)
            if (LocalBoStaff(me, aimAt, pressed, dt))
                return;  // the Bo Staff's stance switch, and the step that has hold of you (BoStaff.cs)
            if (LocalNodachi(me, aimAt, pressed, dt))
                return;  // the Nodachi's stance switch, and the way a step carries you (Nodachi.cs)
            if (me.Weapon.Id == WeaponId.Kusarigama)  // Dragnet (Kusarigama.cs)
            {
                if (!pressed)
                    return;
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.Dragnet, aimAt);
                else
                {
                    var ww = Proto.Begin(Msg.WeaponDash);
                    ww.Write(WeaponAlt.Dragnet);
                    ww.Write(aimAt);
                    session.SendToHost(Proto.End(ww));
                }
                return;
            }
            if (me.Weapon.Id == WeaponId.AirCannon && (pressed || released))  // the Air Cannon's Undertow: held, so both edges go to the host (AirCannon.cs)
            {
                byte pullKind = pressed ? WeaponAlt.PullOn : WeaponAlt.PullOff;
                if (IsHost)
                    HostWeaponDash(MyId, pullKind, aimAt);
                else
                {
                    var pw = Proto.Begin(Msg.WeaponDash);
                    pw.Write(pullKind);
                    pw.Write(aimAt);
                    session.SendToHost(Proto.End(pw));
                }
                return;
            }
            if ((me.Weapon.Id == WeaponId.TwinBlades || me.Weapon.Id == WeaponId.Greatsword) && pressed && fangLocalCd <= 0f && !me.Downed && me.StunT <= 0f)
            {
                fangLocalCd = me.Weapon.Id == WeaponId.Greatsword ? SkewerCooldown : FangCooldown;  // Twin Fang (TwinBlades.cs), or Skewer and Hurl (GreatswordSkewer.cs)
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.Strike, aimAt);
                else
                {
                    var fw = Proto.Begin(Msg.WeaponDash);
                    fw.Write(WeaponAlt.Strike);
                    fw.Write(aimAt);
                    session.SendToHost(Proto.End(fw));
                }
                return;
            }
            fumaSwitchLocalCd -= dt;
            fumaReelLocalCd = Math.Max(0f, fumaReelLocalCd - dt);
            fumaFlingLocalCd = Math.Max(0f, fumaFlingLocalCd - dt);
            if (me.Weapon.Id == WeaponId.FumaShuriken && pressed && fumaSwitchLocalCd <= 0f && !me.Downed && me.StunT <= 0f && !me.Parrying)
            {
                LocalFumaSwitch(me, aimAt);  // the Fuma Shuriken's stance switch (FumaOrbit.cs)
                return;
            }
            if (me.Downed || DashT > 0f || me.StunT > 0f)
            {
                LocalTankAlt(me, aimAt, false, dt);  // (just the cooldowns)
                LocalDangerClose(me, aimAt, false, dt);
                return;
            }
            if (LocalTankAlt(me, aimAt, pressed, dt))
                return;  // the Tank Soldier's Skeet, Fire for Effect and Beanbag (TankAlts.cs)
            if (LocalDangerClose(me, aimAt, pressed, dt))
                return;  // the Grenade Launcher's Danger Close (GrenadeLauncher.cs)
            starSwitchLocalCd -= dt;
            if (me.Weapon.Id == WeaponId.Shuriken && pressed && starSwitchLocalCd <= 0f)
            {
                starSwitchLocalCd = StarSwitchCd;  // the fan to the Great Star and back (GreatStar.cs)
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.Recall, me.Pos);  // no move: the Shuriken changes stance
                else
                {
                    var rw = Proto.Begin(Msg.WeaponDash);
                    rw.Write(WeaponAlt.Recall);
                    rw.Write(me.Pos);
                    session.SendToHost(Proto.End(rw));
                }
                return;
            }
            if (me.Weapon.Id == WeaponId.DragonFangKunai && pressed && me.KunaiMarkT > 0f)
            {
                // Blink to the shadow kunai's mark (like Blink, at once); the host readies a double-damage hit.
                V2 mark = me.KunaiMark;
                AddFx(FxKind.Ring, me.Pos, new Rgba(0.45f, 0.4f, 0.65f), 26f, 0.3f);
                me.Pos = mark;
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.Blink, mark);  // (it uses up the mark; on the host your player is the host's own)
                else
                {
                    var bw = Proto.Begin(Msg.WeaponDash);
                    bw.Write(WeaponAlt.Blink);
                    bw.Write(mark);
                    session.SendToHost(Proto.End(bw));
                }
                me.KunaiMarkT = 0f;  // used (the host's next snapshot agrees)
                return;
            }
            if (LocalStoneVolley(me, pressed, aimAt))
                return;  // the Stonespear's volley (Stonespear.cs)
            if (LocalEmbolus(me, move, aimAt, pressed, dt))
                return;  // the Embolus Spears' Great Embolus, and the Pinwheel's step in (EmbolusSpears.cs)
            if (LocalMaiden(me, pressed, aimAt))
                return;  // the Needle Swarm's Iron Maiden (NeedleSwarm.cs)
            if (LocalPuppet(me, pressed, aimAt))
                return;  // the Blood Brawler's Puppet Flail (BloodBrawlerPuppet.cs)
            if (LocalDeadWeight(me, pressed, aimAt, dt))
                return;  // the Implosion's Dead Weight (DeadWeight.cs)
            if (LocalPistolWhip(me, pressed, aimAt, dt))
                return;  // the Revolver's Pistol Whip (PistolWhip.cs)
            if (LocalScatter(me, pressed, aimAt, dt))
                return;  // the Mender's Bow's Scatter (BowFocus.cs)
            if (LocalToriiGate(me, pressed, aimAt, dt))
                return;  // the Ofuda's Torii Gate (ToriiGate.cs)
            if (LocalStrawDoll(me, pressed, aimAt, dt))
                return;  // the Acupuncture Needles' Straw Doll (StrawDoll.cs)
            if (LocalFlameBall(me, pressed, aimAt))
                return;  // the Flamethrower's (and its variants') ball (FlameStream.cs)
            if (LocalArcCannon(me, pressed, aimAt, dt))
                return;  // Static Shock's Arc Cannon (StaticShock.cs)
            if (LocalHiveCall(me, pressed, aimAt, dt))
                return;  // the Hive Censer's Hive Call (HiveCenser.cs)
            if (LocalHammerSlamReady(me, pressed, dt))
            {
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.HammerSlam, aimAt);  // no move: the hammer lands ahead of where you stand
                else
                {
                    var hw = Proto.Begin(Msg.WeaponDash);
                    hw.Write(WeaponAlt.HammerSlam);
                    hw.Write(aimAt);
                    session.SendToHost(Proto.End(hw));
                }
                return;
            }
            if (me.Weapon.Id == WeaponId.TwinRifleAuto && pressed && twinLocalCd <= 0f)
            {
                twinLocalCd = AutoLockCd;  // one press locks the enemy nearest your cursor, the next lets go (TwinAuto.cs)
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.Lock, aimAt);
                else
                {
                    var lw = Proto.Begin(Msg.WeaponDash);
                    lw.Write(WeaponAlt.Lock);
                    lw.Write(aimAt);
                    session.SendToHost(Proto.End(lw));
                }
                return;
            }
            if (me.Weapon.Id == WeaponId.OutOfAmmo && pressed && twinLocalCd <= 0f)
            {
                twinLocalCd = AutoLockCd;  // Alt: the spin (the host checks its cooldown; OutOfAmmo.cs)
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.Spin, aimAt);
                else
                {
                    var spw = Proto.Begin(Msg.WeaponDash);
                    spw.Write(WeaponAlt.Spin);
                    spw.Write(aimAt);
                    session.SendToHost(Proto.End(spw));
                }
                return;
            }
            LocalStaff(me, move, weaponAction, aimAt, dt);  // its steps in, and Gathering Light with full Radiance (Quarterstaff.cs)
        }

        /// Host: a player's weapon-action key did something (a blink, a recall, a shove, a jab, a guard or whirl going up or down, a Twin Fang).
        void HostWeaponDash(int id, int kind, V2 target)
        {
            Player p;
            if (!Players.TryGetValue(id, out p) || p.Downed || TankOn(p) || Riding(p) || RocketOn(p) || FoamOn(p))  // (in A Literal Tank or a Trojan Horse: no Alt, LiteralTank.cs)
                return;
            if (kind == WeaponAlt.ArmBash)
            {
                HostArmBash(p, target);  // an Iron Armadillo wall bash (IronArmadillo.cs)
                return;
            }
            if (ArmOn(p))
                return;  // (curled up: no Alt)
            if (kind == WeaponAlt.Grapple)
            {
                HostGrapple(p, target);  // the Grapple card on the Dodge key (Grapple.cs)
                return;
            }
            if (kind == WeaponAlt.GrappleLet)
            {
                HostGrappleLet(p);  // ...and the key let go: the swing ends (Grapple.cs)
                return;
            }
            if (kind == WeaponAlt.Ravager)
            {
                HostRavagerLash(p);  // a Blood Ravager lash (BloodRavager.cs)
                return;
            }
            if (kind == WeaponAlt.Clot)
            {
                HostClot(p, target);  // Blood Golem's Hurl Clot (BloodGolem.cs)
                return;
            }
            if (kind == WeaponAlt.Bolt)
            {
                HostBoltDash(p, target);  // a Living Bolt dash (LivingBolt.cs)
                return;
            }
            var w = p.Weapon;
            if (HostLateAlts(p, kind, target))
                return;  // the Alts of the weapons that had none (LateAlts.cs)
            if (HostArcanistDash(p, kind))
                return;  // Shard Guard and the blades' recall (Arcanist.cs)
            if (HostTessenDash(p, kind))
                return;  // the Twin Tessen's Swallow Dance (TwinTessen.cs)
            if (HostHeartDash(p, kind, target))
                return;  // the Heart Flail's Open Heart (HeartFlail.cs)
            if (HostHoneyDash(p, kind))
                return;  // the Honeybee Staff's spray (HoneybeeStaff.cs)
            if (HostShardSpinDash(p, kind))
                return;  // Ice Shards' Shard Spin (IceShardSpin.cs)
            if (kind == WeaponAlt.Dragnet)
            {
                HostDragnet(p, target);
                return;
            }
            if (kind == WeaponAlt.HbStance)
            {
                HostHbSwitch(p);  // the Halberd's Reaper to Pike and back (Halberd.cs)
                return;
            }
            if (kind == WeaponAlt.BraceOn || kind == WeaponAlt.BraceOff)
            {
                HostBrace(p, kind == WeaponAlt.BraceOn);  // the Bulwark Barrier's Brace (BulwarkBarrier.cs)
                return;
            }
            if (kind == WeaponAlt.ChainFist)
            {
                HostChainFist(p, target);  // (target: where they were aiming; ArcKnucklesChain.cs)
                return;
            }
            if (kind == WeaponAlt.FumaStance)
            {
                HostFumaSwitch(p);  // Reel In or Fling Off, into the other stance (FumaOrbit.cs)
                return;
            }
            if (kind == WeaponAlt.PullOn || kind == WeaponAlt.PullOff)
            {
                HostRepelPull(p, kind == WeaponAlt.PullOn);  // (AirCannon.cs)
                return;
            }
            if (kind == WeaponAlt.KatanaDash)
            {
                HostKatanaDash(p, target);  // the Hayate dash (Katana.cs)
                return;
            }
            if (kind == WeaponAlt.HammerSlam)
            {
                HostHammerSlam(p, target);  // (target: where they were aiming)
                return;
            }
            if (kind == WeaponAlt.Hook)
            {
                HostLanceAlt(p, target);  // (target: where they were aiming; Lance.cs)
                return;
            }
            if (kind == WeaponAlt.RapierStance)
            {
                HostRapierSwitch(p);  // the Rapier's Point to Edge and back (Rapier.cs)
                return;
            }
            if (kind == WeaponAlt.Lifeline)
            {
                HostLifeline(p, target);  // (target: where they were aiming)
                return;
            }
            if (kind == WeaponAlt.Strike)
            {
                if (p.Weapon.Id == WeaponId.Greatsword)
                    HostSkewer(p, target);  // GreatswordSkewer.cs
                else
                    HostTwinFang(p, target);  // (target: where they were aiming)
                return;
            }
            if (kind == WeaponAlt.SearingDawn)
            {
                HostSearingDawn(p);
                return;
            }
            if (kind == WeaponAlt.Double || kind == WeaponAlt.Effect || kind == WeaponAlt.Beanbag)
            {
                if (kind == WeaponAlt.Double) HostSkeet(p, target);  // the Tank Soldier's Alt fires (Scattergun.cs, FlakCannon.cs)
                else if (kind == WeaponAlt.Effect) HostFireForEffect(p);
                else HostBeanbag(p);  // RiotRepeater.cs
                return;
            }
            if (kind == WeaponAlt.Fork)
            {
                HostForkVolley(p, target);  // Arc Lightning's Forked Volley (ArcLock.cs)
                return;
            }
            if (kind == WeaponAlt.VgStance)
            {
                HostVgSwitch(p);  // the Vowguard's Valor to Sanctuary and back (Vowguard.cs)
                return;
            }
            if (kind == WeaponAlt.HamBatter)
            {
                HostHammerBat(p);  // the Warhammer's Batter Up (Warhammer.cs)
                return;
            }
            if (kind == WeaponAlt.NodStance)
            {
                HostNodSwitch(p);  // the Nodachi's Storm to Guard and back (Nodachi.cs)
                return;
            }
            if (kind == WeaponAlt.NunStance)
            {
                HostNunSwitch(p);  // the Nunchaku's Storm to Windmill and back (Nunchaku.cs)
                return;
            }
            if (kind == WeaponAlt.ToriiGate)
            {
                HostToriiGate(p, target);  // the Ofuda's Alt (ToriiGate.cs)
                return;
            }
            if (kind == WeaponAlt.StrawDoll)
            {
                HostStrawDoll(p, target);  // the Acupuncture Needles' Alt (StrawDoll.cs)
                return;
            }
            if (kind == WeaponAlt.HiveCall)
            {
                HostHiveCall(p, target);  // the Hive Censer's Alt (HiveCenser.cs)
                return;
            }
            if (kind == WeaponAlt.FlameWave)
            {
                HostFlameWave(p, target);  // a stream weapon's tap (FlameStream.cs)
                return;
            }
            if (kind == WeaponAlt.FlameBall)
            {
                HostFlameBall(p);  // a stream weapon's Alt (FlameStream.cs)
                return;
            }
            if (kind == WeaponAlt.ArcCannon)
            {
                HostArcCannon(p, target);  // Static Shock's Alt (StaticShock.cs)
                return;
            }
            if (kind == WeaponAlt.Downpour)
            {
                HostDownpour(p);  // the Twin Pistols' Alt (Downpour.cs)
                return;
            }
            if (kind == WeaponAlt.PistolWhip)
            {
                HostPistolWhip(p);  // the Revolver's Alt (PistolWhip.cs)
                return;
            }
            if (kind == WeaponAlt.Scatter)
            {
                HostScatter(p, target);  // the Mender's Bow's Alt (BowFocus.cs)
                return;
            }
            if (kind == WeaponAlt.Puppet)
            {
                HostPuppet(p, target);  // the Blood Brawler's Alt (BloodBrawlerPuppet.cs)
                return;
            }
            if (kind == WeaponAlt.DeadWeight)
            {
                HostDeadWeight(p, target);  // the Implosion's Alt (DeadWeight.cs)
                return;
            }
            if (kind == WeaponAlt.Embolus)
            {
                HostGreatEmbolus(p);  // the Embolus Spears' Alt (EmbolusSpears.cs)
                return;
            }
            if (kind == WeaponAlt.IronMaiden)
            {
                HostMaiden(p, target);  // the Needle Swarm's Alt (NeedleSwarm.cs)
                return;
            }
            if (kind == WeaponAlt.Volley)
            {
                HostStoneVolley(p, target);  // the Stonespear's Alt (Stonespear.cs)
                return;
            }
            if (kind == WeaponAlt.Storm)
            {
                HostNimbusStorm(p);  // the Nimbus's Alt (Nimbus.cs)
                return;
            }
            if (kind == WeaponAlt.HeatDump)
            {
                HostHeatDump(p, target);  // the Railgun's Alt (RailBeam.cs)
                return;
            }
            if (kind == WeaponAlt.Winterfall)
            {
                HostWinterfall(p, target);  // the Frost Lance's Alt (Winterfall.cs)
                return;
            }
            if (kind == WeaponAlt.Tide)
            {
                HostTide(p, target);  // the Blood Blast's Alt (BloodBlast.cs)
                return;
            }
            if (kind == WeaponAlt.BearRush)
            {
                HostBearRush(p, target);  // the Bear Totem's Alt (BearClaws.cs)
                return;
            }
            if (kind == WeaponAlt.WcStance)
            {
                HostWcSwitch(p);  // Wind Clash's Gust to Whirl and back (WindClash.cs)
                return;
            }
            if (kind == WeaponAlt.RivetFan)
            {
                HostRivetFan(p, target);  // the Rivet Gun's Alt (RivetGun.cs)
                return;
            }
            if (kind == WeaponAlt.BallLob)
            {
                HostBallLob(p, target);  // the balls' Lob (BallLob.cs)
                return;
            }
            if (kind == WeaponAlt.BumbleBurst)
            {
                HostBumbleBurst(p, target);  // the Bumble Remote's Alt (BumbleRemote.cs)
                return;
            }
            if (kind == WeaponAlt.WyvernSlam)
            {
                HostWyvernSlam(p, target);  // the Wyvern Staff's Alt (WyvernStaff.cs)
                return;
            }
            if (kind == WeaponAlt.DangerClose)
            {
                HostDangerClose(p, target);  // the Grenade Launcher's Alt (GrenadeLauncher.cs)
                return;
            }
            if (kind == WeaponAlt.BoneFuse)
            {
                HostBoneFuse(p, target);  // the Bone Guard's Alt (BoneGuard.cs)
                return;
            }
            if (kind == WeaponAlt.Both)
            {
                HostBothBarrels(p);  // the Double Barrel's Alt (BothBarrels.cs)
                return;
            }
            if (kind == WeaponAlt.Snap)
            {
                HostSnap(p);  // the Double Barrel's Fire, pressed right on the snap (DoubleBarrel.cs)
                return;
            }
            if (kind == WeaponAlt.Spin)
            {
                HostAmmoSpin(p);  // (OutOfAmmo.cs)
                return;
            }
            if (kind == WeaponAlt.Lock)
            {
                HostTwinAutoLock(p, target);  // (target: where they were aiming; TwinAuto.cs)
                return;
            }
            if (kind == WeaponAlt.Blowback)
            {
                HostBlowback(p, target);  // (target: where they were aiming; TwinBlowback.cs)
                return;
            }
            if (kind == WeaponAlt.Gather)
            {
                HostGather(p);  // Quarterstaff.cs
                return;
            }
            if (kind == WeaponAlt.BoStance)
            {
                HostBoSwitch(p, target);  // the Bo Staff's River to Mountain and back (BoStaff.cs)
                return;
            }
            if (kind == WeaponAlt.Recall)
            {
                if (w.Id == WeaponId.Shuriken)
                    HostStarSwitch(p);  // the skipping stars to the Great Star and back (GreatStar.cs)
                return;
            }
            if (kind == WeaponAlt.Blink)
            {
                if (w.Id != WeaponId.DragonFangKunai || p.KunaiMarkT <= 0f || p.KunaiMark.FartherThan(target, 40f))
                    return;
                p.KunaiMarkT = 0f;
                p.AmbushT = Math.Max(p.AmbushT, KunaiAmbush);  // the next hit lands double (NinjaHitMult)
                p.BlinkBoost = p.Stats.KunaiBlinkMult;      // Shadow Mark: and harder
                p.InvulnT = Math.Max(p.InvulnT, 0.2f);
                BroadcastFx(FxKind.Ring, target, new Rgba(0.45f, 0.4f, 0.65f), 30f, 0.3f, Sfx.NinjaBlink);
                return;
            }
        }

        /// Called by MoveBullets before it moves anything: gather the smoke, and turn chain shuriken around.
        void PrepareNinjaBullets(float dt)
        {
            GatherSmokes();  // SmokeBomb.cs
            TickGreatStars(dt);  // the Great Star under its rider (GreatStar.cs)
            TickSkipStars(dt);  // the Shuriken's stars from enemy to enemy (SkipStars.cs)
            TickDragonFangs(dt);  // the Dragon Fang Kunai's chain (DragonFang.cs)
            TickSlugs(dt);  // the Slug Breacher's slugs (ReturnToSender.cs)
            TickCaught(dt);  // (CatchersMitt.cs)
            TickPodFlights(dt);  // (MissileCircus.cs)
        }

        // --- Timed effects ---------------------------------------------------------------

        /// Host, every tick: Vanish runs down, Ceremonial Armor's plates turn and block, Blossom Storm heals
        /// and clears bullets, and Shadow Clones about to end burst.

        void TickNinjas(float dt)
        {
            TickMists(dt);
            foreach (var p in Players.Values)  // Acupuncture Needles heal; a Kunai mark fades
            {
                TickNeedlesInPlayer(p, dt);  // AcupunctureNeedles.cs
                p.KunaiMarkT = Math.Max(0f, p.KunaiMarkT - dt);
                TickKatana(p, dt);
                TickHammer(p, dt);  // the Warhammer's Batter Up (Warhammer.cs)
            }
            TickStrawDolls(dt);  // StrawDoll.cs: the stabs
            TickKusari(dt);  // Kusarigama.cs: the string's place, the move playing, the Dragnet's haul
            TickFuma(dt);    // FumaOrbit.cs: the Fuma Shuriken's moves and its circle
            clones.Clear();
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.ShadowClone || m.Kind == MinionKind.ShadowCloneWall)
                    clones.Add(m);
            TickCloneWalls(dt);  // ShadowClone.cs
            TickBambooGroves(dt);  // BambooGrove.cs: the wave, the stuns' bleeds
            foreach (var p in Players.Values)
            {
                p.VanishT = Math.Max(0f, p.VanishT - dt);
                TickOrbit(p, dt);
                p.AmbushT = Math.Max(0f, p.AmbushT - dt);
                if (p.Downed)
                    p.VanishT = p.AmbushT = 0f;
                TickCereArmor(p, dt);  // Ceremonial Armor's plates (CeremonialArmor.cs)
                TickSenbon(p, dt);  // Senbon Seekers' needles (SenbonSeekers.cs)
                TickBlossomStorm(p, dt);  // BlossomStorm.cs
            }
            BurstClones(dt);  // ThousandClones.cs
        }
    }
}
