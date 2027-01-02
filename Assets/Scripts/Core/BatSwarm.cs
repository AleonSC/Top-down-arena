using System;

namespace Arena
{
    /// Bat Swarm (DPS Summoner): bats circle you, then peel off one by one after the nearest enemies and bite (a bat's damage and speed:
    /// BatMinion below; the chase and the bite are every chasing minion's, Minions.cs). Mastered: more bats. Look: Game/BatLook.cs.
    public partial class Game
    {
        /// Its entry (SummonerAbilities, Summoner.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BatSwarmDef() => new AbilityDef
        {
            Id = AbilityId.BatSwarm, Kit = Kit.Summoner, Role = Role.Dps, Choice = 0,
            Name = "Bat Swarm", Cooldown = 12f, Desc = "Release bats that hunt enemies.",
            Capstone = "Releases 14 bats.",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef BatSwarmCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BatSwarm, MaxStacks = 2, Name = "Blood Bats", Desc = "Bat Swarm's bats bite 25% harder and hunt 1 s longer",
            Apply = s => { s.BatDmgMult += 0.25f; s.BatBonusTime += 1f; } };  // (was 40% and 2 s: two stacks kept the bats out all the time)

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef BatMinion() => new MinionDef { Name = "Bat", Radius = 6f, Sides = 3, Color = new Rgba(0.55f, 0.4f, 0.7f), Move = MinionMove.Chase, Speed = 320f,
            Attack = MinionAttack.Bite, Interval = 0.4f, Damage = 1.5f };  // (was 6: a DPS Summoner with Bat Swarm out-damaged the others x14 by wave 30, Nov 30 balance audit)

        const int BatCount = 8, BatCountMastered = 14;
        const float BatTime = 6f;
        const float BatGuardTime = 0.6f, BatPeelSpan = 0.6f, BatRingNear = 34f, BatRingGrow = 18f;  // they circle you 0.6 s, then each peels off in turn over 0.6 s

        void CastBatSwarm(Player p, bool cap)
        {
            int bats = cap ? BatCountMastered : BatCount;
            foreach (var old in Minions.Values)
                if (old.Owner == p.Id && old.Kind == MinionKind.Bat && old.T > 0.5f)
                    old.T = 0.5f;  // a new swarm sends the last one home (overlapping swarms doubled the bats: Nov 30 balance audit)
            for (int i = 0; i < bats; i++)
            {
                var bat = SpawnMinion(MinionKind.Bat, p, p.Pos + V2.FromAngle(MathX.Tau * i / bats) * 15f, BatTime + p.Stats.BatBonusTime);
                bat.Power *= p.Stats.BatDmgMult;  // Blood Bats
                bat.Ang = MathX.Tau * i / bats;
                bat.Launch = BatGuardTime + i * (BatPeelSpan / bats);  // they circle you first, then peel off one by one
            }
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.7f, 0.5f, 0.95f), 120f, 0.5f, Sfx.BatSwarmCall);  // the bell toll
        }

        /// Host, each tick for a bat still circling its owner (TickMinions).
        void BatCircles(Minion m, Player owner, float dt)
        {
            m.Launch -= dt;
            V2 before = m.Pos;
            m.Ang += 6f * dt;
            float ring = BatRingNear + Math.Min((m.Duration - m.T) * 40f, BatRingGrow);
            m.Pos = owner.Pos + V2.FromAngle(m.Ang) * ring;
            m.Aim = (m.Pos - before).Angle;
        }
    }
}
