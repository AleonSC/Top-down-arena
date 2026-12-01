using UnityEngine;

namespace Arena
{
    /// Where the last six bosses' legendaries (Core/LateLoot.cs) are drawn from: one line in WorldEnemies.cs for their
    /// minions and one for their zones; each boss's looks are in its own file (ColossusLootLook.cs, ...).
    public partial class ArenaApp
    {
        /// FxKind.LootStreak: a cut of light from Pos to Pos2 (Salute's dash, Hanging Blades' shots, ...): a wide soft
        /// band, a hot white core, and a glint running along it, all thinning and fading as it goes (f: 0 to 1).
        void DrawLootStreak(Effect fx, float f, float t)
        {
            float k = 1f - f, w = fx.Radius * (0.4f + 0.6f * k);
            V2 a = fx.Pos, b = fx.Pos2;
            Line(a, b, w * 2.6f, fx.Color.WithAlpha(0.18f * k));
            Line(a, b, w, fx.Color.WithAlpha(0.85f * k));
            Line(a, b, w * 0.35f, new Rgba(1f, 1f, 1f, 0.95f * k));
            V2 glint = V2.Lerp(a, b, Mathf.Clamp01(f * 2.2f));
            Circle(glint, w * 1.3f, new Rgba(1f, 1f, 1f, 0.7f * k), 10);
        }

        /// A minion of these cards: drawn, true; anything else, false.
        bool DrawLateMinion(Minion m, float t)
        {
            switch (m.Kind)
            {
                case MinionKind.StoneSentinel:
                    DrawStoneSentinel(m, t);  // ColossusLootLook.cs
                    return true;
                case MinionKind.MaskDouble:
                    DrawMaskDouble(m, t);  // DuelistLootLook.cs
                    return true;
                case MinionKind.WailSpirit:
                    DrawWailSpirit(m, t);  // LichLootLook.cs
                    return true;
                case MinionKind.StormOrb:
                    DrawStormOrb(m, t);  // HeraldLootLook.cs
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
                case ZoneKind.HangingBlade:
                    DrawHangingBlade(z, t);  // DuelistLootLook.cs
                    return true;
                case ZoneKind.BonePrison:
                    DrawBonePrisonZone(z, t);  // LichLootLook.cs
                    return true;
                case ZoneKind.GraveHands:
                    DrawGraveZone(z, t);
                    return true;
                case ZoneKind.StormRod:
                    DrawStormRod(z, t);  // HeraldLootLook.cs
                    return true;
                case ZoneKind.CalmEye:
                    DrawCalmEye(z, t);
                    return true;
            }
            return false;
        }
    }
}
