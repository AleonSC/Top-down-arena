using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Lich's legendaries, each one of its own spells turned yours (Docs/BossLegendaries.md; the cards and hooks are
    /// in LateLoot.cs): Wailing Spirits (your kills raise its spirits; they circle you and dive at what you hit), Bone
    /// Prison (a 2nd, 3rd or 4th ability: its ring of rib bones, round enemies this time, firing inward) and Grave Hands
    /// (your kills leave graves; the dead hands in them grab the next enemy to walk over one).
    public partial class Game
    {
        // --- Wailing Spirits -----------------------------------------------------------------

        public const float WailOrbit = 46f, WailSpin = 2.2f, WailSpeed = 560f, WailDamage = 35f, WailEvery = 0.4f, WailGiveUp = 2f;
        public const int WailCap = 3, WailCapPer = 2;

        readonly Dictionary<int, float> wailCd = new Dictionary<int, float>();  // host: each player's time to their next dive

        public static int WailMax(int stacks) => stacks <= 0 ? 0 : WailCap + WailCapPer * (stacks - 1);

        /// KillEffects: a kill raises a spirit where it fell, if you have room for one.
        void RaiseSpirit(Player p, Enemy dead)
        {
            int have = 0;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.WailSpirit)
                    have++;
            if (have >= WailMax(p.Stats.WailingSpirits))
                return;
            var s = SpawnMinion(MinionKind.WailSpirit, p, dead.Pos, -1f, true);
            s.Ang = (dead.Pos - p.Pos).Angle;
            BroadcastFx(FxKind.Ring, dead.Pos, s.Def.Color, 18f, 0.3f, Sfx.None);
        }

        /// LateLootHit: hitting an enemy sends the circling spirit nearest it diving at it, one every WailEvery s.
        void SpiritOnHit(Player p, Enemy e)
        {
            float cd;
            if (wailCd.TryGetValue(p.Id, out cd) && cd > 0f)
                return;
            Minion pick = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.WailSpirit && !m.Sent
                    && (pick == null || m.Pos.DistanceSq(e.Pos) < pick.Pos.DistanceSq(e.Pos)))
                    pick = m;
            if (pick == null)
                return;
            wailCd[p.Id] = WailEvery;
            pick.Sent = true;
            pick.GoalEnemy = e.Id;
            pick.SentT = 0f;
            pick.Wind = 1f;  // diving (replicated: the look stretches it out)
        }

        void TickWailCooldowns(float dt)
        {
            if (wailCd.Count == 0)
                return;
            foreach (var id in new List<int>(wailCd.Keys))
                wailCd[id] -= dt;
        }

        /// Host, each tick for a spirit: circle its owner, or dive at what it was sent at and wail into it (it's spent).
        void MoveSpirit(Minion m, Player owner, float dt, out bool gone)
        {
            gone = false;
            float step = WailSpeed * dt;
            if (!m.Sent)
            {
                m.Ang += WailSpin * dt;
                V2 slot = owner.Pos + V2.FromAngle(m.Ang) * WailOrbit;
                m.Pos += (slot - m.Pos).LimitLength(step);
                m.Aim = m.Ang + MathX.Pi / 2f;
                return;
            }
            m.SentT += dt;
            Enemy e;
            if (!TryFoe(m.GoalEnemy, out e) || !Targetable(e) || m.SentT > WailGiveUp)
            {
                m.Sent = false;  // its prey is gone: back to circling
                m.Wind = 0f;
                return;
            }
            V2 to = e.Pos - m.Pos;
            m.Aim = to.Angle;
            if (to.Length > e.Radius + step)
            {
                m.Pos += to.Normalized() * step;
                return;
            }
            LateHurt(e, WailDamage * owner.Stats.DmgMult, owner.Id);
            BroadcastFx(FxKind.Ring, e.Pos, m.Def.Color, e.Radius + 14f, 0.3f, Sfx.None);
            gone = true;
        }

        // --- Bone Prison ---------------------------------------------------------------------

        public const float BoneCastRange = 420f, BoneTime = 4f, BoneTimeMastered = 6f, BoneRise = 0.6f, BoneEvery = 0.5f, BoneSpike = 15f, BoneMasteredMult = 1.5f;
        public const float BoneGapHalf = MathX.Tau / (PrisonSpikes + 1f);  // the gap between the gateposts (the Lich's: PrisonSpikeAngle)

        /// Cast (CastAbility): the prison rises round the cursor (Pos; Radius the Lich's PrisonR), its gap facing you (Aim).
        void CastBonePrison(Player p, V2 target, bool mastered)
        {
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(BoneCastRange), PrisonR * 0.5f);
            var z = AddZone(ZoneKind.BonePrison, p, at, PrisonR, mastered ? BoneTimeMastered : BoneTime);
            z.Aim = (p.Pos - at).IsZero ? 0f : (p.Pos - at).Angle;
            z.Cap = mastered;
            z.TickT = BoneRise;
            BroadcastFx(FxKind.Ring, at, BonePrisonCol, PrisonR, 0.4f, Sfx.None);
        }

        static readonly Rgba BonePrisonCol = new Rgba(0.91f, 0.89f, 0.8f);

        /// Host, from TickLateZone: regular enemies inside can't get out past the bones (only through the gap), and once
        /// the bones are up they fire inward every BoneEvery s at everything inside.
        void TickBonePrison(Zone z, float dt)
        {
            float inner = z.Radius - 6f;
            foreach (var e in Enemies.Values)
            {
                if (e.Hp <= 0f || Heavy(e) || IsSpawning(e))
                    continue;
                V2 off = e.Pos - z.Pos;
                float d = off.Length;
                if (d >= z.Radius + e.Radius || d <= inner - e.Radius)
                    continue;
                if (Math.Abs(MathX.WrapPi(off.Angle - z.Aim)) < BoneGapHalf)
                    continue;  // in the gap: free to go
                if (d < z.Radius)  // inside, at the bones: held in
                    e.Pos = z.Pos + (off.IsZero ? V2.FromAngle(z.Aim + MathX.Pi) : off / d) * (inner - e.Radius);
            }
            z.TickT -= dt;
            if (z.TickT > 0f)
                return;
            z.TickT = BoneEvery;
            float dmg = BoneSpike * z.DmgMult * (z.Cap ? BoneMasteredMult : 1f);
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
            {
                HurtEnemy(e, dmg, z.Owner);
                BroadcastFx(FxKind.Spark, e.Pos, BonePrisonCol, e.Radius + 6f, 0.15f, Sfx.None);
            }
        }

        // --- Grave Hands ---------------------------------------------------------------------

        public const float GraveTime = 10f, GraveR = 18f, GraveDamage = 20f, GraveHold = 1.5f, GraveHoldPer = 0.5f;
        public const int GraveCap = 6;

        /// KillEffects: a grave where it fell (the oldest of yours goes past GraveCap).
        void DigGrave(Player p, Enemy dead)
        {
            Zone oldest = null;
            int have = 0;
            foreach (var z in Zones.Values)
                if (z.Owner == p.Id && z.Kind == ZoneKind.GraveHands && z.T > 0f)
                {
                    have++;
                    if (oldest == null || z.Id < oldest.Id)
                        oldest = z;
                }
            if (have >= GraveCap && oldest != null)
                oldest.T = 0f;
            var g = AddZone(ZoneKind.GraveHands, p, dead.Pos, GraveR, GraveTime);
            g.Aim = (float)rng.NextDouble() * 0.5f - 0.25f;  // its headstone's lean (the look)
        }

        /// Host, from TickLateZone: the first enemy to step on a grave is grabbed (rooted; not bosses) and hurt; the
        /// grave is spent.
        void TickGraveHands(Zone z)
        {
            if (z.Duration - z.T < 0.3f)
                return;  // (just dug: not under the enemy that died on it a moment ago)
            Player p;
            int stacks = Players.TryGetValue(z.Owner, out p) ? Math.Max(1, p.Stats.GraveHands) : 1;
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
            {
                HurtEnemy(e, GraveDamage * z.DmgMult, z.Owner);
                if (!Heavy(e))
                    Hold(e, GraveHold + GraveHoldPer * (stacks - 1));
                BroadcastFx(FxKind.Boom, z.Pos, new Rgba(0.43f, 1f, 0.69f), z.Radius + 14f, 0.35f, Sfx.None);
                z.T = 0f;
                return;
            }
        }
    }
}
