using System;

namespace Arena
{
    /// Spirit Ward (Healer Ninja): a ward at your cursor takes the damage for the allies near it, and heals back a share when it ends.
    /// Mastered: it follows you.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SpiritWardDef() => new AbilityDef
        {
            Id = AbilityId.SpiritWard, Kit = Kit.Ninja, Role = Role.Healer, Choice = 2,
            Name = "Spirit Ward", Cooldown = 18f, Desc = "Plant a talisman that absorbs damage for allies, then heals them.",
            Capstone = "The ward follows you.",
            Bot = b => b.AllyHurt,
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef SpiritWardCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SpiritWard, MaxStacks = 2, Name = "Sacred Seal", Desc = "Spirit Ward is 40% bigger and lasts 3 s longer",
            Apply = s => { s.WardRadiusMult += 0.4f; s.WardBonusTime += 3f; } };

        const float WardRadius = 140f, WardTime = 8f;
        public const float WardSoakMax = 150f, WardRepay = 0.25f;  // the damage it takes for allies; the share it heals back when it ends

        void CastSpiritWard(Player p, V2 target, bool cap, float pw)
        {
            var z = AddZone(ZoneKind.SpiritWard, p, ClampToArena(target, 10f), WardRadius * p.Stats.WardRadiusMult, WardTime + p.Stats.WardBonusTime);
            z.Follow = cap;
            if (cap)
                z.Pos = p.Pos;
            z.Soak = z.SoakMax = WardSoakMax * pw;
            BroadcastFx(FxKind.Ring, z.Pos, z.Def.Color, z.Radius, 0.45f, Sfx.SpiritWardSeal);
        }

        /// A Spirit Ward near this player takes the damage first, while it lasts; returns what's left.
        float WardSoak(Player p, float amount)
        {
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.SpiritWard || z.Soak <= 0f || amount <= 0f || p.Pos.FartherThan(z.Pos, z.Radius))
                    continue;
                float take = Math.Min(z.Soak, amount);
                z.Soak -= take;
                z.Soaked += take;
                amount -= take;
                if (z.Soak <= 0f)
                    z.T = Math.Min(z.T, 0.001f);  // spent: it breaks
            }
            return amount;
        }

        /// A Spirit Ward ends (broken or run out): a share of what it took heals the allies near it.
        void WardEnds(Zone z)
        {
            float heal = z.Soaked * WardRepay * z.HealMult;
            if (heal > 0f)
                foreach (var q in Players.Values)
                    if (!q.Downed && q.Pos.WithinReach(z.Pos, z.Radius))
                        Heal(q, heal, PlayerOrNull(z.Owner));
            BroadcastFx(FxKind.Ring, z.Pos, z.Def.Color, z.Radius, 0.45f, z.Soak <= 0f ? Sfx.SpiritWardBreak : Sfx.None);
        }
    }
}
