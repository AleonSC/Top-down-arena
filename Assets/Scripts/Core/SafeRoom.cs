namespace Arena
{
    /// Safe Room (Healer Engineer's ultimate): placed like the Field Hospital, and mostly its code (FieldHospital.cs): a lit door opens a cell for a
    /// minute, outside a Grid run a tent at the cursor; it heals everyone inside, cuts their damage taken and holds Medkit gadgets.
    public partial class Game
    {
        /// Its entry (EngineerAbilities, Engineer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SafeRoomDef() => new AbilityDef
        {
            Id = AbilityId.SafeRoom, Kit = Kit.Engineer, Role = Role.Healer, Choice = AbilityDef.Ult, FillsGaps = true,
            Name = "Safe Room", Cooldown = 80f,
            Desc = "Open a safe room behind a door for a minute: it heals and protects everyone inside, with 3 Medkits on the floor.",
            Capstone = "It cuts damage taken by 45%.",
        };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef SafeRoomZone() => new ZoneDef { Name = "Safe Room", Color = new Rgba(1f, 0.71f, 0.28f), HealRate = 20f };  // the Healer Engineer's ultimate (FieldHospital.cs, placed like the Field Hospital): Pos the cell's middle (or the tent's), Radius half the cell, Aim the way to its door (NaN: a tent); heals and cuts damage inside (Zone.DamageCut)  // the Engineer's 1st ability (Engineer.cs): slows enemies inside by its own tick; stays until the next one  // the Tank Soldier's Deployable Cover (DeployableCover.cs): Pos its middle, Aim the way it faces, GuardFrac its health left; blocks by CoverStops, not as a circle

        public const float SafeRoomCut = 0.3f, SafeRoomCutMastered = 0.45f;  // (its life, cell and tent are the Field Hospital's: HospLife, HospTentRadius)
        public const int SafeRoomKits = 3;  // Medkit gadgets on its floor

        void CastSafeRoom(Player p, V2 target, bool cap) => CastHospital(p, target, cap, ZoneKind.SafeRoom);
    }
}
