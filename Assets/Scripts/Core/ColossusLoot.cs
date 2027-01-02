using System;

namespace Arena
{
    /// The Colossus's legendaries, each one of its own moves turned yours (Docs/BossLegendaries.md; the cards and hooks
    /// are in LateLoot.cs): Stone Sentinel (a small quarry golem at your back that blocks bullets and stomps rings
    /// like the Colossus's), Meteor Call (a 2nd, 3rd or 4th ability: its meteors at your cursor, each leaving a cave-in
    /// pillar that blocks enemy bullets) and Fault Line (your dodge ripples the floor and the line erupts, like its
    /// fissures).
    public partial class Game
    {
        // --- Stone Sentinel ------------------------------------------------------------------

        public const float SentinelFollow = 64f, SentinelWind = 0.6f, SentinelRing = 130f, SentinelRingPer = 20f, SentinelShove = 70f;
        public const float SentinelLook = 60f;  // it winds up only with an enemy this far outside its ring, or nearer
        static readonly float[] SentinelEvery = { 8f, 6f, 5f };

        /// Its stomp's reach at this many stacks.
        public static float SentinelReach(int stacks) => SentinelRing + SentinelRingPer * Math.Max(0, stacks - 1);

        public static float SentinelCycle(int stacks) => SentinelEvery[Math.Max(0, Math.Min(SentinelEvery.Length - 1, stacks - 1))];

        /// Host, from TickLateLoot: keep one sentinel with each player who has the card.
        void TickSentinels(Player p, float dt)
        {
            int want = p.Stats.Sentinel > 0 ? 1 : 0, have = 0;
            Minion surplus = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.StoneSentinel)
                {
                    have++;
                    surplus = m;
                }
            if (have > want && surplus != null)
                Minions.Remove(surplus.Id);  // a dev tool took the card away
            if (have >= want)
                return;
            var s = SpawnMinion(MinionKind.StoneSentinel, p, p.Pos - V2.FromAngle(p.Aim) * SentinelFollow, -1f, true);  // a companion: it stays between waves, dazed (not broken) when worn out
            s.Cd = SentinelCycle(p.Stats.Sentinel);
            s.Aim = p.Aim;
            BroadcastFx(FxKind.Boom, s.Pos, s.Def.Color, 40f, 0.35f, Sfx.ColossusRise);
        }

        /// Host, each tick for a sentinel: plod after its owner (behind them, away from their aim), and stomp every few
        /// seconds when something is near: a wind-up (Wind 0 to 1, replicated, for the look), then the ring.
        void MoveSentinel(Minion m, Player owner, float dt)
        {
            int stacks = Math.Max(1, owner.Stats.Sentinel);
            float reach = SentinelReach(stacks);
            bool winding = m.Wind > 0f;
            if (!winding)
            {
                V2 goal = owner.Pos - V2.FromAngle(owner.Aim) * SentinelFollow, to = goal - m.Pos;
                float speed = m.Def.Speed * (to.Length > 260f ? 2.5f : 1f);
                if (to.Length > 6f)
                {
                    m.Pos += to.LimitLength(speed * dt);
                    m.Aim += MathX.WrapPi(to.Angle - m.Aim) * Math.Min(1f, 8f * dt);
                }
                m.Pos = ClampToArena(m.Pos, m.Def.Radius);
            }
            if (m.StaggerT > 0f || owner.Downed || !Battle)
            {
                m.Wind = 0f;
                m.Cd = Math.Max(m.Cd, SentinelWind);
                return;
            }
            if (m.Cd > SentinelWind)
                return;
            if (!winding)
            {
                var near = NearestEnemy(m.Pos, reach + SentinelLook, by: owner.Id);
                if (near == null)
                {
                    m.Cd = SentinelWind;  // nothing to stomp: ready, waiting
                    return;
                }
                m.Aim = (near.Pos - m.Pos).Angle;
            }
            m.Wind = MathX.Clamp01(1f - m.Cd / SentinelWind);
            if (m.Cd > 0f)
                return;
            m.Wind = 0f;
            m.Cd = SentinelCycle(stacks);
            SentinelStomp(m, owner, reach);
        }

        void SentinelStomp(Minion m, Player owner, float reach)
        {
            foreach (var e in FoesInCircle(m.Pos, reach, by: owner.Id))
            {
                HurtEnemy(e, m.Def.Damage * owner.Stats.DmgMult, owner.Id);
                V2 away = (e.Pos - m.Pos).IsZero ? RandDir() : (e.Pos - m.Pos).Normalized();
                RockBack(e, away * SentinelShove);
                if (!Heavy(e))
                    e.Pos = ClampToArena(e.Pos + away * SentinelShove, e.Radius);
            }
            EraseEnemyBullets(m.Pos, reach);
            BroadcastFx(FxKind.Ring, m.Pos, m.Def.Color, reach, 0.45f, Sfx.ColossusStomp);
            BroadcastFx(FxKind.Boom, m.Pos, new Rgba(0.93f, 0.74f, 0.45f), 34f, 0.3f, Sfx.None);
        }

        // --- Meteor Call ---------------------------------------------------------------------

        public const float MeteorCallRange = 420f, MeteorCallR = 70f, MeteorCallDamage = 70f, MeteorFirstFall = 0.62f, MeteorNextFall = 0.45f, MeteorNextMastered = 0.3f;
        public const float MeteorSpread = 95f, CaveInR = 24f, CaveInTime = 6f;
        public const int MeteorCount = 3, MeteorCountMastered = 5;

        /// Cast (CastAbility): you punch the floor, and stone fists punch up out of it, the first at the cursor and the rest round it; the floor
        /// shows where at once (the zone), and each comes up as its time runs out (MeteorLands). Zone Aim = the fist's turn.
        void CastMeteorCall(Player p, V2 target, bool mastered)
        {
            V2 mid = ClampToArena(p.Pos + (target - p.Pos).LimitLength(MeteorCallRange), MeteorCallR * 0.5f);
            int n = mastered ? MeteorCountMastered : MeteorCount;
            float turn = (float)rng.NextDouble() * MathX.Tau;
            for (int i = 0; i < n; i++)
            {
                V2 at = i == 0 ? mid : ClampToArena(mid + V2.FromAngle(turn + MathX.Tau * i / (n - 1)) * MeteorSpread * (0.8f + 0.3f * (float)rng.NextDouble()), MeteorCallR * 0.5f);
                var z = AddZone(ZoneKind.MeteorCall, p, at, MeteorCallR, MeteorFirstFall + (mastered ? MeteorNextMastered : MeteorNextFall) * i);
                z.Aim = ((float)rng.NextDouble() - 0.5f);
            }
        }

        /// TickZones, as its time runs out: the fist punches up through everyone over it and stays as a pillar.
        void MeteorLands(Zone z)
        {
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
                HurtEnemy(e, MeteorCallDamage * z.DmgMult, z.Owner);
            BroadcastFx(FxKind.Boom, z.Pos, new Rgba(1f, 0.6f, 0.3f), z.Radius, 0.45f, Sfx.MeteorImpact);
            Player p;
            if (Players.TryGetValue(z.Owner, out p))
            {
                var pillar = AddZone(ZoneKind.CaveInPillar, p, z.Pos, CaveInR, CaveInTime);
                pillar.Aim = z.Pos.X * 0.1f;  // its turn (the look)
            }
        }

        // --- Fault Line ----------------------------------------------------------------------

        public const float FaultWait = 0.5f, FaultDamage = 40f, FaultPer = 20f, FaultHalfW = 22f, FaultStun = 0.3f, FaultMin = 60f, FaultMax = 200f;

        /// A dodge ran from `from` along `way` (LateLoot.cs DodgeRan): the crack opens along it (Pos its start, Aim its
        /// way, Radius its length).
        void CrackFault(Player p, V2 from, V2 way)
        {
            float len = Math.Max(FaultMin, Math.Min(FaultMax, way.Length));
            var z = AddZone(ZoneKind.FaultLine, p, from, len, FaultWait);
            z.Aim = way.Angle;
            Sounds.Add(new SoundCue { Sfx = Sfx.BossCrack, Ally = p.Id != MyId });
        }

        /// The far end of a crack.
        public static V2 FaultEnd(Zone z) => z.Pos + V2.FromAngle(z.Aim) * z.Radius;

        /// TickZones, as a crack's wait runs out: it erupts, hurting and stunning everything on it.
        void FaultErupts(Zone z)
        {
            Player p;
            int stacks = Players.TryGetValue(z.Owner, out p) ? Math.Max(1, p.Stats.FaultLine) : 1;
            V2 a = z.Pos, b = FaultEnd(z);
            float dmg = (FaultDamage + FaultPer * (stacks - 1)) * z.DmgMult;
            foreach (var e in AllFoes(by: z.Owner))
            {
                if (e.Pos.DistanceToSegment(a, b) > FaultHalfW + e.Radius)
                    continue;
                HurtEnemy(e, dmg, z.Owner);
                if (!e.Def.IsBoss)
                    Stun(e, FaultStun);
            }
            BroadcastFx(FxKind.LootStreak, a, b, new Rgba(1f, 0.55f, 0.22f), 14f, 0.4f, Sfx.QuakeStomp);
            BroadcastFx(FxKind.Boom, V2.Lerp(a, b, 0.5f), new Rgba(1f, 0.48f, 0.23f), z.Radius * 0.45f, 0.3f, Sfx.None);
        }
    }
}
