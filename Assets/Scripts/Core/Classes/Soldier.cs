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
            OnKill = (g, e) => g.SoldierCallingKill(e),  // Gray Goo (NanoSprayer.cs)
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
            ScattergunDef(),
            FlakCannonDef(),
            RiotRepeaterDef(),
            GrenadeLauncherDef(),
            // Healer
            AirCannonDef(),
            RevolverDef(),
            MendersBowDef(),
            BurstSmgDef(),
            // DPS
            TwinRifleDef(),
            RailgunDef(),
            TwinPistolsDef(),
            DoubleBarrelDef(),
            TwinRifleAutoDef(),
            OutOfAmmoDef(),
        };

        /// The Soldier's own upgrade cards. One for an ability or weapon is in that one's file (`XCard`); the class's own is written here.
        /// Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] SoldierCards =
        {
            BarrierCard(),
            RoarCard(),
            BulldozeCard(),
            DeployableCoverCard(),
            DeployableTurretCard(),
            DecoyDummyCard(),
            MendPulseCard(),
            AdrenalineCard(),
            PoisonDartCard(),
            AirstrikeCard(),
            ClaymoreCard(),
            PillMortarCard(),
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Soldier, MaxStacks = 2, Name = "Quartermaster", Desc = "Health orbs you pick up heal 30% more, and your 2nd, 3rd and 4th abilities recharge 10% faster",
                Apply = s => { s.OrbHealMult += 0.3f; s.BonusCdMult *= 0.9f; } },
            ScattergunCard(),
            FlakCannonCard(),
            RiotRepeaterCard(),
            AirCannonCard(),
            RevolverCard(),
            MendersBowCard(),
            TwinRifleCard(),
            RailgunCard(),
            BurstSmgCard(),
            DoubleBarrelCard(),
            GrenadeLauncherCard(),
            OutOfAmmoCard(),
        };

        /// The Soldier's abilities, and the ones only very rare cards give (Shockwave, Overdrive, Blink, Starburst, Turret). Each one's entry is in its ability's own file, with its numbers and code. (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] SoldierAbilities =
        {
            BarrierDef(),
            MendPulseDef(),
            PoisonDartDef(),
            ShockwaveDef(),
            OverdriveDef(),
            BlinkDef(),
            StarburstDef(),
            TurretDef(),
            RoarDef(),
            BulldozeDef(),
            DeployableCoverDef(),
            AdrenalineDef(),
            PillMortarDef(),
            DecoyDummyDef(),
            AirstrikeDef(),
            ClaymoreDef(),
            TacticalVestDef(),
            DeployableTurretDef(),
        };
    }
}
