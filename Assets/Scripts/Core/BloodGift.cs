using System;

namespace Arena
{
    /// Blood Gift (Healer Hemomancer): the health it costs you (castPaid) goes to the most hurt ally, doubled. Alone, it shields you.
    /// Mastered: allies near them get half.
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BloodGiftDef() => new AbilityDef
        {
            Id = AbilityId.BloodGift, Kit = Kit.Hemomancer, Role = Role.Healer, Choice = 0,
            Name = "Blood Gift", Cooldown = 8f, HealthCost = 0.25f, CostsCurrent = true, Desc = "Pay health to heal the most hurt ally twice as much.",
            Capstone = "Also heals everyone else within 200 px of them for half as much.",
            Bot = b => b.AllyHurt && b.Me.Hp > b.Me.MaxHp * 0.5f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef BloodGiftCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BloodGift, MaxStacks = 2, Name = "Lifeblood", Desc = "Blood Gift gives 50% more",
            Apply = s => s.GiftMult += 0.5f };

        const float GiftMult = 2f;  // healing per point of health paid
        const float GiftShieldTime = 5f;
        const float GiftSplash = 200f, GiftSplashShare = 0.5f;  // mastered

        void CastBloodGift(Player p, bool cap, float pw, Rgba blood)
        {
            Player ally = null;
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && MoreHurt(q, ally))
                    ally = q;
            float gift = castPaid * GiftMult * p.Stats.GiftMult;
            if (ally == null)
            {
                // Alone: it becomes a shield for you.
                p.ShieldHp = Math.Max(p.ShieldHp, gift * pw);
                p.ShieldT = Math.Max(p.ShieldT, GiftShieldTime);
                BroadcastFx(FxKind.BloodShell, p.Pos, new V2(p.Id, 0f), blood, p.Def.BodyR, 0.45f, Sfx.BloodGiftShield);
                return;
            }
            Heal(ally, gift, p);
            if (cap)
                foreach (var q in Players.Values)
                    if (q != ally && !q.Downed && q.Pos.CloserThan(ally.Pos, GiftSplash))
                        Heal(q, gift * GiftSplashShare, p);
            BroadcastFx(FxKind.Drain, p.Pos, ally.Pos, blood, 10f, 0.5f, Sfx.BloodGiftTransfuse);  // your blood flowing into them
            BroadcastFx(FxKind.Ring, ally.Pos, blood, 50f, 0.4f, Sfx.None);
        }
    }
}
