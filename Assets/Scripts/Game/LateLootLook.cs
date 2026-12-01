namespace Arena
{
    /// Where the last six bosses' legendaries (Core/LateLoot.cs) are drawn from: one line in WorldEnemies.cs for their
    /// minions and one for their zones; each boss's looks are in its own file (ColossusLootLook.cs, ...).
    public partial class ArenaApp
    {
        /// A minion of these cards: drawn, true; anything else, false.
        bool DrawLateMinion(Minion m, float t)
        {
            switch (m.Kind)
            {
                case MinionKind.StoneSentinel:
                    DrawStoneSentinel(m, t);  // ColossusLootLook.cs
                    return true;
            }
            return false;
        }

        /// A zone of these cards (no timer ring: each shows its own time): drawn, true; anything else, false.
        bool DrawLateZone(Zone z, float t)
        {
            switch (z.Kind)
            {
                case ZoneKind.MeteorCall:
                    DrawMeteorCall(z, t);  // ColossusLootLook.cs
                    return true;
                case ZoneKind.CaveIn:
                    DrawCaveIn(z, t);
                    return true;
                case ZoneKind.FaultLine:
                    DrawFaultLine(z, t);
                    return true;
            }
            return false;
        }
    }
}
