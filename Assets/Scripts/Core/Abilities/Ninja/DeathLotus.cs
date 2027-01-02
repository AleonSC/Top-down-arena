using System;
using System.Collections.Generic;

namespace Arena
{
    /// Death Lotus (DPS Ninja's ultimate): a flurry of cuts on the enemies nearest your cursor; nothing can hurt you for a second.
    /// Mastered: it strikes more of them.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef DeathLotusDef() => new AbilityDef
        {
            Id = AbilityId.DeathLotus, Kit = Kit.Ninja, Role = Role.Dps, Choice = AbilityDef.Ult,
            Name = "Death Lotus", Cooldown = 65f, Desc = "A flurry of cuts on up to 8 enemies near your cursor.",
            Capstone = "Strikes up to 14 enemies.",
        };

        const int LotusMarks = 8, LotusMarksMastered = 14;
        const float LotusRange = 350f, LotusDamage = 100f;
        const float LotusStagger = 0.11f, LotusStaggerCap = 0.07f, LotusStain = 2.2f;  // (drawing: s between the cuts, and how long the stain stays)
        public static readonly Rgba LotusCrimson = new Rgba(1f, 0.18f, 0.42f);

        void CastDeathLotus(Player p, V2 target, bool cap)
        {
            var marks = new List<Enemy>();
            foreach (var e in AllFoes(by: p.Id))
                if (e.SpawnT <= 0f && e.Pos.CloserThan(target, LotusRange))
                    marks.Add(e);
            marks.Sort((a, b) => a.Pos.DistanceSq(target).CompareTo(b.Pos.DistanceSq(target)));
            int most = cap ? LotusMarksMastered : LotusMarks;
            if (marks.Count > most)
                marks.RemoveRange(most, marks.Count - most);
            float gap = cap ? LotusStaggerCap : LotusStagger;  // the cuts show one after another; the damage lands now
            BroadcastFx(FxKind.DeathLotus, p.Pos, new V2(-1f, p.Id), LotusCrimson, marks.Count, marks.Count * gap + 1.5f, Sfx.NinjaLotusCast);
            for (int i = 0; i < marks.Count; i++)
            {
                var e = marks[i];
                float dmg = LotusDamage * p.Stats.DmgMult;
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.KnightSlash, (e.Pos - p.Pos).Normalized());
                BroadcastFx(FxKind.DeathLotus, e.Pos, new V2(i * gap, p.Id), LotusCrimson, e.Radius, i * gap + LotusStain, Sfx.None);
            }
            p.InvulnT = Math.Max(p.InvulnT, 1f);
        }
    }
}
