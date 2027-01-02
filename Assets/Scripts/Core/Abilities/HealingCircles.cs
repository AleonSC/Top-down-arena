using System;

namespace Arena
{
    /// Which healing circles are healing a player right now, for the healing aura round them (Game/HealingAuraLook.cs). Read from what
    /// every screen already has (positions, zones, health), so nothing is sent for it. A new healing circle with a `ZoneDef.HealRate`
    /// counts by itself; one that heals in its own way gets a line in `CircleHeals`.
    public partial class Game
    {
        /// HP a second (roughly: a mastered or boosted zone heals more) the healing circles `q` stands in are giving them. 0 while they
        /// need nothing: at full health, or as full as a wound lets them be with no Healer's aura there to mend it. A Healer's own
        /// aura on themselves doesn't count: it never stops, and they're the middle of its circle already.
        public float CircleHealing(Player q)
        {
            if (q.Downed)
                return 0f;
            bool hurt = q.Hp < q.HealCap - 0.5f, wounded = q.Wound > 0.5f;
            if (!hurt && !wounded)
                return 0f;
            float sum = 0f;
            foreach (var p in Players.Values)
            {
                if (p.Downed)
                    continue;
                if (p != q && p.Role == Role.Healer)
                    sum += AuraHealAt(p, q.Pos);  // (it mends wounds too)
                if (hurt && EyeOn(p) && q.Pos.CloserThan(p.Pos, EyeRadius))
                    sum += EyeHeal;
            }
            if (hurt)
                foreach (var z in Zones.Values)
                    sum += CircleHeals(z, q);
            return sum;
        }

        /// HP a second this zone gives a player standing where `q` is.
        static float CircleHeals(Zone z, Player q)
        {
            if (z.T <= 0f)
                return 0f;
            switch (z.Kind)
            {
                case ZoneKind.LumenWard:  // a cone
                    float len, half;
                    bool on;
                    LumenShape(z, out len, out half, out on);
                    return on && InLumen(z, q.Pos, len, half) ? z.Def.HealRate : 0f;
                case ZoneKind.MendingWeb:  // a band between two walls
                    return WebReady(z) && WebDist(z, q.Pos) < WebBand + q.Def.BodyR * 0.5f ? WebHeal : 0f;
                case ZoneKind.PilgrimsStandard:
                    return InBanner(z, q.Pos) ? q.MaxHp * PilgrimHeal : 0f;
                case ZoneKind.SafeRoom:  // a cell, or the tent's ring
                    return InHospital(z, q.Pos) ? z.Def.HealRate : 0f;
                case ZoneKind.Sanctum:  // in pulses
                    return q.Pos.FartherThan(z.Pos, z.Radius) ? 0f : SanctumPulseHeal / SanctumPulseEvery;
                default:
                    return z.Def.HealRate <= 0f || HallowedSpent(z) || q.Pos.FartherThan(z.Pos, z.Radius) ? 0f : z.Def.HealRate;
            }
        }
    }
}
