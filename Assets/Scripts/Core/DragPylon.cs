namespace Arena
{
    /// Drag Pylon (DPS Engineer): a pylon at the cursor whose field slows enemies inside; it stays until the next one, which folds it up.
    /// Mastered: a wider field. (The Med Pylon is planted the same way: CastPylon.)
    public partial class Game
    {
        /// Its entry (EngineerAbilities, Engineer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef DragPylonDef() => new AbilityDef
        {
            Id = AbilityId.DragPylon, Kit = Kit.Engineer, Role = Role.Dps, Choice = 0, FillsGaps = true,
            Name = "Drag Pylon", Cooldown = 6f,
            Desc = "Plant a pylon whose field slows enemies.",
            Capstone = "Its field is 40% wider.",
            Bot = b => b.Danger,
        };

        /// Its upgrade card (EngineerCards, Engineer.cs).
        static UpgradeDef DragPylonCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.DragPylon, MaxStacks = 2, Name = "Wide Field", Desc = "Drag Pylon's field is 25% wider and slows 10% more",
            Apply = s => { s.PylonSizeMult += 0.25f; s.PylonSlowBonus += 0.1f; } };

        public const float PylonRadius = 130f, PylonSlow = 0.55f, PylonBossSlow = 0.8f, PylonReach = 320f, PylonLinger = 0.6f;  // (the slows: the share of their speed they keep)
        const float PylonSizeMastered = 1.4f;

        void CastDragPylon(Player p, V2 target, bool cap) => CastPylon(p, target, cap, ZoneKind.DragPylon);

        /// A Drag Pylon or a Med Pylon: one of each kind per player (the next folds the old one up).
        void CastPylon(Player p, V2 target, bool cap, ZoneKind kind)
        {
            foreach (var z in Zones.Values)
                if (z.Owner == p.Id && z.Kind == kind)
                    z.T = 0.01f;  // the old one folds up
            V2 to = target - p.Pos;
            if (to.Length > PylonReach)
                target = p.Pos + to.Normalized() * PylonReach;
            bool med = kind == ZoneKind.MedPylon;
            var made = AddZone(kind, p, ClampToArena(target, 10f), med ? 0f : PylonRadius * (cap ? PylonSizeMastered : 1f) * p.Stats.PylonSizeMult, 100000f);  // (a Med Pylon has no field)
            if (med && cap)
                made.HealMult *= MedBeamCapMult;
            BroadcastFx(FxKind.Ring, target, Kits.Get(kind).Color, 40f, 0.35f, med ? Sfx.MedPylonDeploy : Sfx.DragPylonDeploy);
        }

        /// Host, each tick for a Drag Pylon (TickEngineer): it slows what's in its field.
        void TickDragPylon(Zone z)
        {
            Player owner;
            float bonus = Players.TryGetValue(z.Owner, out owner) ? owner.Stats.PylonSlowBonus : 0f;
            foreach (var e in Enemies.Values)
                if (e.SpawnT <= 0f && e.Pos.CloserThan(z.Pos, z.Radius + e.Radius * 0.5f))
                    Slow(e, PylonLinger, e.Def.IsBoss ? PylonBossSlow - bonus * 0.5f : PylonSlow - bonus);
        }
    }
}
