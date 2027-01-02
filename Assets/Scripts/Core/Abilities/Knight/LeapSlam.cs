using System;
using System.Collections.Generic;

namespace Arena
{
    /// Leap Slam (Tank Knight): you leap to your cursor and land hard: what is there is hurt and stunned (bosses only hurt).
    /// Mastered: the landing erases enemy bullets. Look: Game/LeapSlamLook.cs.
    public partial class Game
    {
        /// Its entry (KnightAbilities, Knight.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef LeapSlamDef() => new AbilityDef
        {
            Id = AbilityId.LeapSlam, Kit = Kit.Knight, Role = Role.Tank, Choice = 1,
            Name = "Leap Slam", Cooldown = 9f, Desc = "Leap to your cursor untouchable, then slam and stun.",
            Capstone = "The landing also erases enemy bullets within 160 px.",
            Bot = b => b.HaveTarget && b.TargetD > 140f && b.TargetD < 340f || b.BotDanger > 2.5f,
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef LeapSlamCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.LeapSlam, MaxStacks = 2, Name = "Earthshaker", Desc = "Leap Slam hits 40% wider and stuns for 1 s longer",
            Apply = s => { s.SlamRadiusMult += 0.4f; s.SlamStunBonus += 1f; } };

        const float LeapRange = 320f, SlamRadius = 130f, SlamDamage = 50f;
        const float LeapStun = 1f, LeapClear = 160f;  // s; px, mastered
        public const float LeapTime = 0.45f, LeapFxTail = 0.5f;  // the leap's length, and how long its look outlasts the stun (Game/LeapSlamLook.cs)
        public static readonly Rgba LeapBoomColor = new Rgba(0.6f, 0.78f, 1f);  // the landing's Boom: the Bulwark look draws its own impact

        class Slam
        {
            public int Owner;
            public V2 Pos;
            public float T, Power, Radius, Stun;
            public bool Mastered;
        }

        readonly List<Slam> slams = new List<Slam>();

        void CastLeapSlam(Player p, V2 target, bool cap, float pw)
        {
            // The player's own game moves them (LocalControl); the slam lands where they come down.
            p.InvulnT = Math.Max(p.InvulnT, LeapTime + 0.1f);
            slams.Add(new Slam { Owner = p.Id, Pos = target, T = LeapTime, Power = pw, Mastered = cap,
                Radius = SlamRadius * p.Stats.SlamRadiusMult, Stun = LeapStun + p.Stats.SlamStunBonus });
            // The Bulwark look (Game/LeapSlamLook.cs) covers the whole leap, landing and stun from this one effect.
            BroadcastFx(FxKind.LeapSlam, p.Pos, target, LeapBoomColor.WithAlpha(cap ? 1f : 0.5f), p.Id * 1000f + SlamRadius * p.Stats.SlamRadiusMult, LeapTime + LeapFxTail + LeapStun + p.Stats.SlamStunBonus, Sfx.LeapSlamJump);
        }

        /// Host, every tick (TickKnights): the slams land.
        void TickSlams(float dt)
        {
            for (int i = slams.Count - 1; i >= 0; i--)
            {
                var sl = slams[i];
                sl.T -= dt;
                if (sl.T > 0f)
                    continue;
                slams.RemoveAt(i);
                Player p;
                if (!Players.TryGetValue(sl.Owner, out p) || p.Downed)
                    continue;  // (downed mid-leap: no landing)
                foreach (var e in FoesInCircle(sl.Pos, sl.Radius, by: p.Id))
                {
                    HurtEnemy(e, SlamDamage * p.Stats.DmgMult * sl.Power, p.Id);
                    if (!e.Def.IsBoss)
                    {
                        Hold(e, sl.Stun);
                    }
                }
                if (sl.Mastered)
                    EraseEnemyBullets(sl.Pos, LeapClear);
                BroadcastFx(FxKind.Boom, sl.Pos, LeapBoomColor, sl.Radius, 0.4f, Sfx.LeapSlamLand);
            }
        }
    }
}
