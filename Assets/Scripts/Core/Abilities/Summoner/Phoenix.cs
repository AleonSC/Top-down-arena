using System;

namespace Arena
{
    /// The Summoner Healer's Phoenix (host): it glides after its owner's cursor, circling the point, and every
    /// PhoenixPulse seconds (from the cast) heals everyone standing within PhoenixPulseRange for PhoenixPulseHeal of their
    /// max health. It still shoots, and still trades itself to revive a downed ally (Minions.cs). Look: Game/PhoenixLook.cs,
    /// which times its rings from the same clock (Duration - T), so no extra state goes over the network.
    public partial class Game
    {
        /// Its entry (SummonerAbilities, Summoner.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef PhoenixDef() => new AbilityDef
        {
            Id = AbilityId.Phoenix, Kit = Kit.Summoner, Role = Role.Healer, Choice = 1,
            Name = "Phoenix", Cooldown = 22f, Desc = "A phoenix follows your cursor, shooting and healing, and revives anyone who goes down.",
            Capstone = "Revives at full health, and the phoenix keeps fighting.",
            Bot = b => b.AllyHurt && b.HaveTarget,
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef PhoenixCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Phoenix, MaxStacks = 2, Name = "Rebirth Flame", Desc = "The phoenix stays 4 s longer, and whoever it revives gets 25% more health",
            Apply = s => { s.PhoenixBonusTime += 4f; s.PhoenixReviveBonus += 0.25f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef PhoenixMinion() => new MinionDef { Name = "Phoenix", Radius = 12f, Sides = 5, Color = new Rgba(1f, 0.6f, 0.2f), Move = MinionMove.Orbit, Speed = 1.8f, OrbitRadius = 70f,
            Attack = MinionAttack.Shoot, Interval = 0.35f, Damage = 12f, Range = 450f };

        const float PhoenixTime = 10f;
        public const float PhoenixPulse = 2f, PhoenixPulseRange = 220f, PhoenixPulseHeal = 0.08f;
        const float PhoenixSpeed = 320f, PhoenixCircle = 45f, PhoenixTurn = 2.4f;

        void PhoenixFlies(Minion m, Player owner, float dt)
        {
            m.Ang += PhoenixTurn * dt;
            V2 goal = owner.AimAt + V2.FromAngle(m.Ang) * PhoenixCircle;
            V2 step = (goal - m.Pos).LimitLength(PhoenixSpeed * dt);
            m.Pos += step;
            if (step.Length > 0.05f)
                m.Aim = step.Angle;
            if (m.Duration <= 0f || m.T < 0f)
                return;
            float age = m.Duration - m.T, before = age - dt;
            if (before < dt * 0.5f || Math.Floor(age / PhoenixPulse) != Math.Floor(before / PhoenixPulse))
            {
                foreach (var q in Players.Values)
                    if (!q.Downed && q.Hp > 0f && q.Pos.CloserThan(m.Pos, PhoenixPulseRange))
                        Heal(q, q.MaxHp * PhoenixPulseHeal, owner);
                if (before >= dt * 0.5f)
                    BroadcastSound(Sfx.PhoenixPulse);  // (not on the cast: PhoenixCry)
            }
        }

        void CastPhoenix(Player p)
        {
            SpawnMinion(MinionKind.Phoenix, p, p.Pos, PhoenixTime + p.Stats.PhoenixBonusTime);  // Rebirth Flame
            Sounds.Add(Sfx.PhoenixCry);
        }
    }
}
