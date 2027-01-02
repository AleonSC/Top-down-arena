using System;

namespace Arena
{
    /// Substitution (Healer Ninja): you swap places with an ally and shield them.
    /// Mastered: neither of you can be hurt for a second.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SubstitutionDef() => new AbilityDef
        {
            Id = AbilityId.Substitution, Kit = Kit.Ninja, Role = Role.Healer, Choice = 1,
            Name = "Substitution", Cooldown = 12f, Desc = "Swap places with an ally and shield them.",
            Capstone = "You and your ally are both invulnerable for 1 s after the swap.",
            Bot = b => b.AllyDown || b.AllyHurt && b.Danger,
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef SubstitutionCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Substitution, MaxStacks = 2, Name = "Body Double", Desc = "Substitution's shield is 60% stronger and lasts 2 s longer",
            Apply = s => { s.SubShieldMult += 0.6f; s.SubBonusTime += 2f; } };

        const float SubShield = 60f, SubShieldTime = 6f;

        /// Substitution: swap places with the ally nearest the cursor and shield them (alone: slip toward the
        /// cursor and shield yourself). Each player's own game moves them, so the host tells them where to go.
        void Substitute(Player p, V2 target, float shield, float time, bool mastered)
        {
            Player ally = null;
            foreach (var q in Players.Values)
                if (q.Id != p.Id && !q.Downed && (ally == null || q.Pos.DistanceSq(target) < ally.Pos.DistanceSq(target)))
                    ally = q;
            V2 mine = p.Pos;
            var guard = ally ?? p;
            if (ally != null)
            {
                MovePlayer(p, ally.Pos);
                MovePlayer(ally, mine);
            }
            else
                MovePlayer(p, ClampToArena(p.Pos + (target - p.Pos).LimitLength(BlinkRange), p.Def.BodyR));
            guard.ShieldHp = Math.Max(guard.ShieldHp, shield);
            guard.ShieldT = time;
            if (mastered)
            {
                p.InvulnT = Math.Max(p.InvulnT, 1f);
                guard.InvulnT = Math.Max(guard.InvulnT, 1f);
            }
            castHits++;
            BroadcastFx(FxKind.Ring, mine, new Rgba(0.55f, 1f, 0.8f), 35f, 0.35f, Sfx.SubstitutionLog);
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.55f, 1f, 0.8f), 35f, 0.35f, Sfx.None);
        }
    }
}
