using System;

namespace Arena
{
    /// Martyr (Healer Hemomancer): stands the downed ally nearest your cursor back up; with nobody down it wards the most hurt one (you, alone)
    /// against going down. Mastered: nothing can hurt you for a moment. Look: Game/MartyrLook.cs.
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef MartyrDef() => new AbilityDef
        {
            Id = AbilityId.Martyr, Kit = Kit.Hemomancer, Role = Role.Healer, Choice = 2,
            Name = "Martyr", Cooldown = 16f, HealthCost = 0.4f, Desc = "Pay health to revive a downed ally, or ward the most hurt one.",
            Capstone = "You're invulnerable for 2 s after the sacrifice.",
            Bot = b => b.AllyDown || b.Players == 1 && b.Danger && b.Me.WardT <= 0f && b.Me.Hp > b.Me.MaxHp * 0.5f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef MartyrCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Martyr, MaxStacks = 2, Name = "Saint's Blood", Desc = "Martyr revives with 25% more health and leaves them invulnerable 1 s longer",
            Apply = s => { s.MartyrBonus += 0.25f; s.MartyrInvuln += 1f; } };

        const float MartyrRevive = 0.5f;  // the share of their health they get up with
        const float MartyrSafe = 1.5f, MartyrSelfSafe = 2f;  // s they can't be hurt; and you, mastered
        public const float MartyrWardTime = 12f;  // also the halo's twelve beads, one a second (Game/MartyrLook.cs)
        public const float MartyrFxTime = 1.4f;  // how long a MartyrCast effect plays (beads, burst, spent ward)

        void CastMartyr(Player p, V2 target, bool cap, float pw, Rgba blood)
        {
            Player down = null, hurt = null;
            foreach (var q in Players.Values)
            {
                if (q == p)
                    continue;
                if (q.Downed && (down == null || q.Pos.DistanceSq(target) < down.Pos.DistanceSq(target)))
                    down = q;
                if (!q.Downed && MoreHurt(q, hurt))
                    hurt = q;
            }
            if (down != null)
            {
                RevivePlayer(down, Math.Min(1f, (MartyrRevive + p.Stats.MartyrBonus) * pw), p);
                down.InvulnT = Math.Max(down.InvulnT, MartyrSafe + p.Stats.MartyrInvuln);
                castHits += 3;
                BroadcastFx(FxKind.MartyrCast, p.Pos, down.Pos, blood, 1f + 10f * down.Id, Math.Max(MartyrFxTime, MartyrSafe + p.Stats.MartyrInvuln), Sfx.MartyrRevive);  // Game/MartyrLook.cs (the shimmer lasts the invulnerability)
            }
            else
            {
                // Nobody down: ward the most hurt ally (or yourself, alone) against going down.
                var ward = hurt ?? p;
                ward.WardT = MartyrWardTime;
                ward.WardFrac = Math.Min(1f, (MartyrRevive + p.Stats.MartyrBonus) * pw);
                ward.WardInvuln = MartyrSafe + p.Stats.MartyrInvuln;
                castHits += 2;
                BroadcastFx(FxKind.MartyrCast, p.Pos, ward.Pos, blood, 0f + 10f * ward.Id, MartyrFxTime, Sfx.MartyrWard);
            }
            if (cap)
                p.InvulnT = Math.Max(p.InvulnT, MartyrSelfSafe);
        }
    }
}
