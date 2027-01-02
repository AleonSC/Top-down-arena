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

        public const float SafeRoomCut = 0.3f, SafeRoomCutMastered = 0.45f;  // (its life, cell and tent are the Field Hospital's: HospLife, HospTentRadius)
        public const int SafeRoomKits = 3;  // Medkit gadgets on its floor

        void CastSafeRoom(Player p, V2 target, bool cap) => CastHospital(p, target, cap, ZoneKind.SafeRoom);
    }
}
