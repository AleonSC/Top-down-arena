using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Storm Herald's legendaries, each one of its own storms turned yours (Docs/BossLegendaries.md; the cards and
    /// hooks are in LateLoot.cs): Storm Orb (its ball lightning drifts to the biggest crowd near you, zapping, and
    /// splits your shots that pass through it), Rod Cage (a 2nd, 3rd or 4th ability: its lightning rods, planted by you,
    /// arcing to each other) and Calm Eye (stand still and the storm's eye settles on you, striking enemies round it).
    public partial class Game
    {
        // --- Storm Orb -----------------------------------------------------------------------

        public const float OrbLeash = 350f, OrbCrowd = 120f, OrbZapReach = 90f, OrbZapEvery = 0.5f, OrbZap = 14f, OrbZapPer = 7f;
        public const float OrbCatch = 24f, OrbArcReach = 220f, OrbArc = 10f, OrbHome = 70f;
        public const int OrbArcs = 2;
        static readonly Rgba OrbBlue = new Rgba(0.63f, 0.82f, 1f);

        readonly HashSet<int> orbSplit = new HashSet<int>();  // host: shots that have already split in an orb
        readonly List<int> orbGone = new List<int>();

        /// Host, from TickLateLoot: keep one orb with each player who has the card.
        void TickStormOrbs(Player p)
        {
            int want = p.Stats.StormOrb > 0 ? 1 : 0, have = 0;
            Minion surplus = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.StormOrb)
                {
                    have++;
                    surplus = m;
                }
            if (have > want && surplus != null)
                Minions.Remove(surplus.Id);
            if (have >= want)
                return;
            var o = SpawnMinion(MinionKind.StormOrb, p, p.Pos + V2.FromAngle(p.Aim) * OrbHome, -1f, true);
            o.Cd = OrbZapEvery;
        }

        /// Host, each tick for an orb: drift to the biggest crowd within OrbLeash of its owner (or hover by them), zap
        /// the nearest enemy within OrbZapReach, and split your shots that pass through it.
        void MoveStormOrb(Minion m, Player owner, float dt)
        {
            int stacks = Math.Max(1, owner.Stats.StormOrb);
            Enemy best = null;
            int bestN = 0;
            foreach (var e in AllFoes(by: owner.Id))
            {
                if (e.Pos.FartherThan(owner.Pos, OrbLeash))
                    continue;
                int n = 0;
                foreach (var o in AllFoes(by: owner.Id))
                    if (o.Pos.CloserThan(e.Pos, OrbCrowd))
                        n++;
                if (n > bestN)
                {
                    bestN = n;
                    best = e;
                }
            }
            V2 goal = best != null ? best.Pos : owner.Pos + V2.FromAngle(owner.Aim) * OrbHome;
            m.Pos += (goal - m.Pos).LimitLength(m.Def.Speed * dt * (m.Pos.FartherThan(owner.Pos, OrbLeash + 60f) ? 3f : 1f));
            m.Pos = ClampToArena(m.Pos, m.Def.Radius);
            if (m.Cd <= 0f && !owner.Downed && Battle)
            {
                var z = NearestEnemy(m.Pos, OrbZapReach, by: owner.Id);
                if (z != null)
                {
                    m.Cd = OrbZapEvery;
                    LateHurt(z, (OrbZap + OrbZapPer * (stacks - 1)) * owner.Stats.DmgMult, owner.Id);
                    BroadcastFx(FxKind.LootStreak, m.Pos, z.Pos, OrbBlue, 3f, 0.18f, Sfx.None);
                }
            }
            if (owner.Downed)
                return;
            foreach (var b in Bullets.Values)
            {
                if (b.Owner != owner.Id || Defs.IsEnemyShot(b.Kind) || orbSplit.Contains(b.Id) || b.Pos.FartherThan(m.Pos, OrbCatch + b.Radius))
                    continue;
                orbSplit.Add(b.Id);
                SplitInOrb(m, owner, OrbArcs + stacks - 1);
            }
        }

        readonly List<Enemy> orbPicks = new List<Enemy>();

        /// A shot passed through the orb: it arcs to the `n` nearest enemies within OrbArcReach (one arc each).
        void SplitInOrb(Minion m, Player owner, int n)
        {
            orbPicks.Clear();
            foreach (var e in AllFoes(by: owner.Id))
                if (e.Pos.CloserThan(m.Pos, OrbArcReach))
                    orbPicks.Add(e);
            orbPicks.Sort((a, b) => a.Pos.DistanceSq(m.Pos).CompareTo(b.Pos.DistanceSq(m.Pos)));
            for (int i = 0; i < n && i < orbPicks.Count; i++)
            {
                LateHurt(orbPicks[i], OrbArc * owner.Stats.DmgMult, owner.Id);
                BroadcastFx(FxKind.LootStreak, m.Pos, orbPicks[i].Pos, new Rgba(0.9f, 0.95f, 1f), 2.5f, 0.15f, i == 0 ? Sfx.StaticCrackle : Sfx.None);
            }
        }

        /// Host, every tick: forget split shots that are gone.
        void PruneOrbSplits()
        {
            if (orbSplit.Count < 64)
                return;
            orbGone.Clear();
            foreach (int id in orbSplit)
                if (!Bullets.ContainsKey(id))
                    orbGone.Add(id);
            foreach (int id in orbGone)
                orbSplit.Remove(id);
        }

        // --- Rod Cage ------------------------------------------------------------------------

        public const float RodRange = 400f, RodLife = 12f, RodR = 14f, RodLink = 360f, FenceHalfW = 12f, FenceEvery = 0.4f, FenceDamage = 25f, RodZapReach = 80f;
        public const int RodCap = 3;

        /// Cast (CastAbility): a rod at the cursor (the oldest of yours goes past RodCap).
        void PlantRod(Player p, V2 target, bool mastered)
        {
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(RodRange), RodR);
            Zone oldest = null;
            int have = 0;
            foreach (var z in Zones.Values)
                if (z.Owner == p.Id && z.Kind == ZoneKind.LightningRod && z.T > 0f)
                {
                    have++;
                    if (oldest == null || z.Id < oldest.Id)
                        oldest = z;
                }
            if (have >= RodCap && oldest != null)
                oldest.T = 0f;
            var rod = AddZone(ZoneKind.LightningRod, p, at, RodR, RodLife);
            rod.Cap = mastered;
            rod.TickT = FenceEvery;
            BroadcastFx(FxKind.LootStreak, at - new V2(0f, 300f), at, OrbBlue, 5f, 0.25f, Sfx.StaticCrackle);
        }

        /// Is `b` a rod `a` fences with? (Both are their owner's, up, and within RodLink.) Every game asks it alike.
        public static bool RodsLinked(Zone a, Zone b) => a != b && a.Kind == ZoneKind.LightningRod && b.Kind == ZoneKind.LightningRod && a.Owner == b.Owner
            && a.T > 0f && b.T > 0f && a.Pos.CloserThan(b.Pos, RodLink);

        /// Host, from TickLateZone: every FenceEvery s a rod hurts what touches its fences to the rods after it (each
        /// fence is the older rod's), and, mastered, what is near it.
        void TickRod(Zone z, float dt)
        {
            z.TickT -= dt;
            if (z.TickT > 0f)
                return;
            z.TickT = FenceEvery;
            float dmg = FenceDamage * z.DmgMult;
            foreach (var o in Zones.Values)
            {
                if (o.Id <= z.Id || !RodsLinked(z, o))
                    continue;
                foreach (var e in AllFoes(by: z.Owner))
                    if (e.Pos.DistanceToSegment(z.Pos, o.Pos) <= FenceHalfW + e.Radius)
                        HurtEnemy(e, dmg, z.Owner);
            }
            if (z.Cap)
                foreach (var e in FoesInCircle(z.Pos, RodZapReach, by: z.Owner))
                {
                    HurtEnemy(e, dmg, z.Owner);
                    BroadcastFx(FxKind.LootStreak, z.Pos - new V2(0f, 30f), e.Pos, OrbBlue, 2.5f, 0.15f, Sfx.None);
                }
        }

        // --- Calm Eye ------------------------------------------------------------------------

        public const float CalmSettle = 1f, CalmDrift = 10f, CalmReach = 260f, CalmEvery = 0.5f, CalmDamage = 30f, CalmPer = 15f, CalmR = 46f;

        class EyeWatch
        {
            public V2 Anchor;
            public float Still, Cd;
            public Zone Eye;
        }

        readonly Dictionary<int, EyeWatch> eyes = new Dictionary<int, EyeWatch>();

        /// Host, from TickLateLoot: a player who stays within CalmDrift of one spot for CalmSettle s gets the eye (a zone
        /// on them, so every game draws it); while it's on, a strike every CalmEvery s on a random enemy within CalmReach.
        void TickCalmEye(Player p, float dt)
        {
            EyeWatch w;
            if (p.Stats.CalmEye <= 0)
            {
                if (eyes.TryGetValue(p.Id, out w))
                {
                    if (w.Eye != null)
                        w.Eye.T = 0f;
                    eyes.Remove(p.Id);
                }
                return;
            }
            if (!eyes.TryGetValue(p.Id, out w))
                eyes[p.Id] = w = new EyeWatch { Anchor = p.Pos };
            if (p.Pos.FartherThan(w.Anchor, CalmDrift) || p.Downed)
            {
                w.Anchor = p.Pos;
                w.Still = 0f;
                if (w.Eye != null)
                {
                    w.Eye.T = 0f;  // moved: the eye breaks
                    w.Eye = null;
                }
                return;
            }
            w.Still += dt;
            if (w.Still < CalmSettle)
                return;
            if (w.Eye == null || !Zones.ContainsKey(w.Eye.Id) || w.Eye.T <= 0f)
            {
                w.Eye = AddZone(ZoneKind.CalmEye, p, p.Pos, CalmR, 3600f);
                w.Eye.Follow = true;
                w.Cd = 0.2f;
                BroadcastFx(FxKind.Ring, p.Pos, OrbBlue, CalmReach, 0.5f, Sfx.StaticCrackle);
            }
            w.Eye.T = 3600f;  // it lasts while you stay
            w.Cd -= dt;
            if (w.Cd > 0f || !Battle)
                return;
            orbPicks.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (e.Pos.CloserThan(p.Pos, CalmReach))
                    orbPicks.Add(e);
            if (orbPicks.Count == 0)
                return;
            w.Cd = CalmEvery;
            var hit = orbPicks[rng.Next(orbPicks.Count)];
            LateHurt(hit, (CalmDamage + CalmPer * (p.Stats.CalmEye - 1)) * p.Stats.DmgMult, p.Id);
            BroadcastFx(FxKind.LootStreak, hit.Pos - new V2(0f, 320f), hit.Pos, new Rgba(0.9f, 0.95f, 1f), 6f, 0.25f, Sfx.StaticCrackle);
            BroadcastFx(FxKind.Ring, hit.Pos, OrbBlue, hit.Radius + 20f, 0.25f, Sfx.None);
        }
    }
}
