using System;

namespace Arena
{
    /// Alpha Call (DPS Summoner): your minions frenzy, and with Blood Scent each bite makes the biter faster, up to a lunge for triple damage.
    /// Mastered: three wolves come too.
    public partial class Game
    {
        /// Its entry (SummonerAbilities, Summoner.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef AlphaCallDef() => new AbilityDef
        {
            Id = AbilityId.AlphaCall, Kit = Kit.Summoner, Role = Role.Dps, Choice = 2,
            Name = "Alpha Call", Cooldown = 14f, Desc = "Your minions bite faster, then lunge for triple damage.",
            Capstone = "Also summons 3 wolves for 6 s.",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef AlphaCallCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.AlphaCall, MaxStacks = 2, Name = "Pack Leader", Desc = "Alpha Call's Blood Scent lasts 3 s longer and your minions start it with 1 more stack",
            Apply = s => { s.ScentBonusTime += 3f; s.ScentStartBonus += 1; } };

        const float AlphaTime = 6f, AlphaWolfTime = 6f;
        const int AlphaWolves = 3;  // mastered
        // Alpha Call's Blood Scent: stacks per minion, and what each one adds to its speed and attack rate (2 stacks is about the old flat frenzy)
        public const int ScentStart = 2, ScentMax = 5;
        public const float ScentSpeedPer = 0.16f, ScentRatePer = 0.25f, ScentLunge = 3f;

        /// Where Blood Scent's stacks start for this owner (Pack Leader adds to it), below a lunge.
        static int ScentStartFor(Player owner) => Math.Min(ScentMax - 1, ScentStart + owner.Stats.ScentStartBonus);

        void CastAlphaCall(Player p, bool cap, float pw)
        {
            p.FrenzyT = AlphaTime * pw + p.Stats.ScentBonusTime;  // Pack Leader: longer
            p.ScentT = AlphaTime * pw + p.Stats.ScentBonusTime;  // Blood Scent: the minions' stacks build while it runs (ScentStart..ScentMax)
            if (cap)
                for (int i = 0; i < AlphaWolves; i++)
                    SpawnMinion(MinionKind.Wolf, p, p.Pos + V2.FromAngle(MathX.Tau * i / AlphaWolves) * 30f, AlphaWolfTime);
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(1f, 0.5f, 0.3f), 120f, 0.4f, Sfx.AlphaHowl);
        }

        /// Host, as a minion bites `e` under Blood Scent (TickMinions): a stack more, or at a full stack the lunge.
        void ScentBite(Minion m, Player owner, Enemy e, float dmg)
        {
            if (m.Stacks >= ScentMax)  // a full stack lunges: triple damage in all, then back to 2
            {
                HurtEnemy(e, dmg * (ScentLunge - 1f), m.Owner);
                m.Stacks = ScentStartFor(owner);
                BroadcastFx(FxKind.Ring, e.Pos, new Rgba(0.95f, 0.15f, 0.2f), 48f, 0.35f, Sfx.None);
            }
            else
                m.Stacks++;
        }
    }
}
