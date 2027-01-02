using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Engineer (Docs/Engineer.md): a builder who works in vectors. The DPS's 2nd weapon, the Bumble Remote, is BumbleRemote.cs. Each role's weapon summons a robot Engineer
    /// (EngineerBots.cs: Iron Fist, Vector Blade, Stasis Gun) and stands in for the class's other lobby places (WeaponDef.FillsGaps).
    ///   Drag Pylon (DPS 1st ability): a pylon at the cursor whose field slows enemies inside; it stays until the next one, which folds it up.
    ///   Draftsman (passive): +25% vectors from every gain.
    ///   Breach (DPS ultimate): a hammer smashes the wall you aim at: a blast by the wall, and in the Expanding arena a free random room
    ///     behind it with one thing in it (vectors, gold or an ambush). No wall in reach: the blast and the loot land where you aim.
    ///   Tank: Vector Wall (1st ability: a 5-tile wall across your aim at the cursor that stops enemy shots for 8 s), Bastion
    ///     (ultimate: a ring of walls round you for 10 s with four gaps).
    ///   Healer: Med Pylon (1st ability: a pylon that holds a heal laser on one teammate in its line of sight, any distance), Safe Room (ultimate: placed like the Field Hospital,
    ///     FieldHospital.cs: a lit door opens a cell for a minute, outside a Grid run a tent at the cursor; it heals everyone inside,
    ///     cuts their damage taken and holds 3 Medkit gadgets).
    public partial class Game
    {
        internal static readonly KitDef EngineerKit = new KitDef
        {
            Id = Kit.Engineer, Name = "Engineer", Icon = "class_engineer", HpMult = 1f, SpeedMult = 0.95f,
            Blurb = "A builder who works in vectors: robots, walls, pylons and breaches drawn in cyan ink. Draftsman: +25% vectors. One robot weapon, ability and ultimate per role for now (the DPS also has the Bumble Remote). Full health, a little slower (95%).",
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => { },  // the robot weapons: the summon and the basic attacks are TickBotWeapon's (EngineerBots.cs)
            Ability = (g, p, id, target) => g.EngineerAbility(p, id, target),
            Tick = (g, dt) => g.TickEngineer(dt),
        };

        // --- Numbers ---
        public const float DraftsmanMult = 1.25f;

        /// Class cards (Upgrades.All gathers them): the Drag Pylon's.
        internal static readonly UpgradeDef[] EngineerCards =
        {
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.DragPylon, MaxStacks = 2, Name = "Wide Field", Desc = "Drag Pylon's field is 25% wider and slows 10% more",
                Apply = s => { s.PylonSizeMult += 0.25f; s.PylonSlowBonus += 0.1f; } },
        };

        /// Draftsman, the Engineer's passive: +25% vectors from every gain (part-vectors carried to the next one).
        int Draftsman(Player p, int n)
        {
            if (n <= 0 || p.Kit != Kit.Engineer)
                return n;
            float more = n * (DraftsmanMult - 1f) + p.DraftCarry;
            int whole = (int)Math.Floor(more);
            p.DraftCarry = more - whole;
            return n + whole;
        }

        internal static readonly WeaponDef[] EngineerWeapons =
        {
            // each role's one weapon: a robot Engineer of the role, and a basic attack (EngineerBots.cs); it fills the class's other lobby places
            new WeaponDef { Id = WeaponId.IronFist, Kit = Kit.Engineer, FillsGaps = true, Role = Role.Tank, Choice = 0, Melee = true, Reach = 95f, Grow = 15f, Damage = 10f,
                FireInterval = 0.7f, BotRange = 80f, Name = "Iron Fist", Sound = Sfx.IronFistPunch, BotAlt = IronFistBotAlt,
                Desc = "Primary Fire: Summon a heavy Tank Bot that draws enemies and shoots nails. With the bot out, shove enemies away with a robotic fist.\n\nAlternative Fire: Ram, the Tank Bot charges to your cursor, hitting and shoving aside every enemy in its path, then taunts the enemies round it for 3 s (8 s cooldown).",
                ExtraDesc = "the fist's arc reaches 15 px further" },
            new WeaponDef { Id = WeaponId.StasisGun, Range = (g, p, w, x) => StasisReach * p.Stats.ShotSpeedMult, Kit = Kit.Engineer, FillsGaps = true, Role = Role.Healer, Choice = 0, Reach = StasisReach, Damage = 14f,
                FireInterval = 0.1f, BotRange = 250f, Name = "Stasis Gun", Sound = Sfx.StasisShot, BotAlt = StasisGunBotAlt,
                Desc = "Primary Fire: Summon a Medic Bot that shoots rivets and heals nearby allies. With the bot out, hold to freeze enemies in place at your cursor.\n\nAlternative Fire: Triage, the Medic Bot dashes to the most hurt ally near it, you included, and heals them 40 at once (8 s cooldown).",
                ExtraDesc = "the stasis field is 8 px wider" },
            new WeaponDef { Id = WeaponId.VectorBlade, Kit = Kit.Engineer, FillsGaps = true, Role = Role.Dps, Choice = 0, Melee = true, Reach = 88f, Grow = 12f, Damage = 24f,
                FireInterval = 0.4f, BotRange = 75f, Name = "Vector Blade", Sound = Sfx.VectorBladeSlash, BotAlt = VectorBladeBotAlt,
                Desc = "Primary Fire: Summon a fast Assault Bot with a rapid rivet gun. With the bot out, swipe a cyan blade in front of you.\n\nAlternative Fire: Overdrive, the Assault Bot fires twice as fast for 3 s (10 s cooldown).",
                ExtraDesc = "the swipe reaches 12 px further" },
            new WeaponDef { Id = WeaponId.BumbleRemote, Range = (g, p, w, x) => BumbleLeash, BotAlt = BumbleRemoteBotAlt, Kit = Kit.Engineer, Role = Role.Dps, Choice = 1, Damage = 7f, FireInterval = BumbleAuto, BotRange = 260f,
                Name = "Bumble Remote", Sound = Sfx.BumbleSting, Companion = MinionKind.BumbleBot, CompanionCount = 1,
                Desc = "You can't attack: a giant robot bee follows your cursor and fights for you. Enemies still go for you.\n\nPrimary Fire: Hold to double its stinger rate.\n\nAlternative Fire: Swarm Burst: it dives to your cursor, blasts enemies away and releases a swarm of bees.",
                ExtraDesc = "one more stinger a shot and one more bee in the Swarm Burst" },
            new WeaponDef { Id = WeaponId.RivetGun, Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireRivetGun(p, aim, muzzle, dmg, extra), BotAlt = RivetGunBotAlt, Kit = Kit.Engineer, Role = Role.Dps, Choice = 3, Speed = 900f, Life = 0.55f, Damage = 9f, FireInterval = 0.16f, BotRange = 420f,
                Name = "Rivet Gun", Sound = Sfx.RivetShot, ExtraDesc = "+1 rivet a shot, and one more in the Rivet Fan",
                Desc = "Primary Fire: Drive a steady stream of rivets.\n\nAlternative Fire: Rivet Fan: fire " + RivetFanCount + " rivets in a wide fan at once (" + (int)RivetFanCd + " s cooldown)." },
        };

        /// Its abilities. Each entry is in its ability's own file, with its numbers and code.
        internal static readonly AbilityDef[] EngineerAbilities =
        {
            DragPylonDef(),
            VectorWallDef(),
            BastionDef(),
            MedPylonDef(),
            SafeRoomDef(),
            BreachDef(),
        };

        bool EngineerAbility(Player p, AbilityId id, V2 target)
        {
            switch (id)
            {
                case AbilityId.DragPylon:
                    CastDragPylon(p, target, castMastered);  // DragPylon.cs
                    return true;
                case AbilityId.Breach:
                    CastBreach(p, target, castMastered);  // Breach.cs
                    return true;
                case AbilityId.MedPylon:
                    CastPylon(p, target, castMastered, ZoneKind.MedPylon);  // MedPylon.cs
                    return true;
                case AbilityId.VectorWall:
                    CastVectorWall(p, target, castMastered);  // VectorWall.cs
                    return true;
                case AbilityId.Bastion:
                    CastBastion(p, castMastered);  // Bastion.cs
                    return true;
                case AbilityId.SafeRoom:
                    CastSafeRoom(p, target, castMastered);  // SafeRoom.cs
                    return true;
            }
            return false;
        }

        /// Host, every tick: each Engineer's robot is kept up (EngineerBots.cs); the Drag Pylons slow.
        void TickEngineer(float dt)
        {
            foreach (var p in Players.Values)
            {
                KeepBots(p, dt);  // the robots (EngineerBots.cs)
                TickBumbleDive(p, dt);  // the Bumble Bot's Swarm Burst dive (BumbleRemote.cs)
                if (p.Weapon.Id != WeaponId.StasisGun || p.Downed || !p.Firing)
                    EndStasis(p);
            }
            TickBreachLoot();  // Breach.cs
            foreach (var z in Zones.Values)
            {
                if (z.Kind == ZoneKind.MedPylon)
                    TickMedBeam(z, dt);  // MedPylon.cs
                else if (z.Kind == ZoneKind.DragPylon)
                    TickDragPylon(z);  // DragPylon.cs
            }
        }

        /// Where an enemy goes (EnemyAI): an enemy close to an Engineer's robot (EngineerBots.cs) goes for it instead.
        V2 RobotTarget(Enemy e, V2 tpos)
        {
            V2 taunted;
            if (NeTauntTarget(e, out taunted))
                return taunted;  // Ram's taunt (NinjaEngineerAlts.cs)
            Minion best = null;
            float bestD = float.MaxValue;
            foreach (var m in Minions.Values)
                if (IsBot(m.Kind) && m.SentT >= BotBuild)
                {
                    float dd = m.Pos.DistanceSq(e.Pos), taunt = BotTaunt(m.Kind);
                    if (dd < taunt * taunt && dd < bestD && dd < tpos.DistanceSq(e.Pos))
                    {
                        bestD = dd;
                        best = m;
                    }
                }
            return best != null ? best.Pos : tpos;
        }

        /// True when `at` is on the floor of the world (inside one of its areas).
        bool OnFloor(V2 at)
        {
            var w = CurrentWorld;
            foreach (var a in w.Areas)
                if (a.Contains(at))
                    return true;
            return false;
        }
    }
}
