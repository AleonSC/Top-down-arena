using System;

namespace Arena
{
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef AdrenalineDef() => new AbilityDef
        {
            Id = AbilityId.Adrenaline, Kit = Kit.Soldier, Role = Role.Healer, Choice = 1,
            Name = "Adrenaline Shot", Cooldown = AdrenalineCooldown, Desc = "A shot for you and a dart for every ally near: you all run faster, shoot faster and take less damage.",
            Capstone = "Reaches allies within 400 px, and lasts 2 s longer.",
            Bot = b => b.HaveTarget,
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef AdrenalineCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Adrenaline, MaxStacks = 2, Name = "Long Dose", Desc = "Adrenaline Shot lasts 3 s longer",
            Apply = s => s.AdrenalineBonusTime += 3f };

        const float AdrenalineCooldown = 14f, AdrenalineTime = 8f, AdrenalineMasteredTime = 2f;  // (mastered: this much longer)
        const float AdrenalineCut = 0.3f, AdrenalineFire = 1.4f;  // less damage taken, faster fire
        public const float AdrenalineSpeed = 1.3f, AdrenalineReach = 250f, AdrenalineReachMastered = 400f;

        /// The Healer Soldier's Adrenaline Shot ("Booster Shots", Docs/HealerSoldierRework.md): one into your own chest and a dart to every ally within
        /// AdrenalineReach px. Each gets AdrenalineTime seconds of faster movement (Player.Speed), faster fire (FireRate) and less damage taken
        /// (Combat.cs), all at once. Mastered, it reaches AdrenalineReachMastered px and lasts AdrenalineMasteredTime s longer. Nothing to enemies.
        /// Each one it reaches is sent as a FxKind.AdrenalineDart (from the caster, to player Pos2.X; Pos2.Y the caster), whose look is
        /// Game/Views/Models/BoosterMoves.cs's and, while it lasts, Game/AdrenalineLook.cs's.
        void Adrenaline(Player p, bool cap, float pw)
        {
            float time = (AdrenalineTime + (cap ? AdrenalineMasteredTime : 0f) + p.Stats.AdrenalineBonusTime) * pw, reach = cap ? AdrenalineReachMastered : AdrenalineReach;
            foreach (var q in Players.Values)
            {
                if (q.Downed || Jailed(q) || q != p && !q.Pos.WithinReach(p.Pos, reach))
                    continue;
                q.AdrenalineT = Math.Max(q.AdrenalineT, time);
                if (q != p)
                    castHits++;
                BroadcastFx(FxKind.AdrenalineDart, p.Pos, new V2(q.Id, p.Id), AdrenalineGold, reach, AdrenalineFxTime, Sfx.None);  // (its sounds: HealerSoldierMoves.cs)
            }
        }

        public static readonly Rgba AdrenalineGold = new Rgba(1f, 0.62f, 0.1f);
        public const float AdrenalineFxTime = 1f;
    }
}
