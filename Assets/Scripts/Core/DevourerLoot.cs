using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Devourer's legendaries, each one of its own hungers turned yours (Docs/BossLegendaries.md; the cards and hooks
    /// are in LateLoot.cs): Tunnel Worm (a little lamprey of its brood burrows after enemies and bursts up under them,
    /// like its burrow), Swallow (a 2nd, 3rd or 4th ability: its inhale, eating enemy shots, then spitting them back as
    /// one bile ball) and Jaws (every few hits on one enemy, its jaws snap shut on it; small ones are eaten whole).
    public partial class Game
    {
        // --- Tunnel Worm ---------------------------------------------------------------------

        public const float WormSpeed = 380f, WormReach = 400f, WormBurstR = 50f, WormBurst = 45f, WormToss = 0.5f, WormUp = 0.5f, WormHome = 60f;
        static readonly float[] WormEvery = { 4f, 3f, 2.5f };

        public static float WormCycle(int stacks) => WormEvery[Math.Max(0, Math.Min(WormEvery.Length - 1, stacks - 1))];

        /// Host, from TickLateLoot: keep one worm with each player who has the card.
        void TickTunnelWorms(Player p)
        {
            int want = p.Stats.TunnelWorm > 0 ? 1 : 0, have = 0;
            Minion surplus = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.TunnelWorm)
                {
                    have++;
                    surplus = m;
                }
            if (have > want && surplus != null)
                Minions.Remove(surplus.Id);
            if (have >= want)
                return;
            var w = SpawnMinion(MinionKind.TunnelWorm, p, p.Pos, -1f, true);
            w.Cd = 1f;
        }

        /// Host, each tick for a worm: underground (Wind 0) it trails its owner, then, every few seconds, tunnels to the
        /// nearest enemy within WormReach and bursts up under it (Wind rising to 1 and back over WormUp s, replicated).
        void MoveTunnelWorm(Minion m, Player owner, float dt)
        {
            int stacks = Math.Max(1, owner.Stats.TunnelWorm);
            if (m.SentT > 0f)  // surfacing, then back under
            {
                m.SentT -= dt;
                m.Wind = MathX.Clamp01((float)Math.Sin(Math.PI * MathX.Clamp01(1f - m.SentT / WormUp)));
                if (m.SentT <= 0f)
                {
                    m.Wind = 0f;
                    m.Sent = false;
                }
                return;
            }
            Enemy prey = null;
            if (m.Sent && (!TryFoe(m.GoalEnemy, out prey) || !Targetable(prey)))
            {
                m.Sent = false;
                prey = null;
            }
            if (!m.Sent && m.Cd <= 0f && !owner.Downed && Battle)
            {
                prey = NearestEnemy(owner.Pos, WormReach, by: owner.Id);
                if (prey != null)
                {
                    m.Sent = true;
                    m.GoalEnemy = prey.Id;
                }
            }
            V2 goal = m.Sent && prey != null ? prey.Pos : owner.Pos - V2.FromAngle(owner.Aim) * WormHome;
            V2 to = goal - m.Pos;
            if (to.Length > 2f)
                m.Aim = to.Angle;
            m.Pos += to.LimitLength(WormSpeed * dt * (m.Sent ? 1f : 0.7f));
            m.Pos = ClampToArena(m.Pos, m.Def.Radius);
            if (!m.Sent || prey == null || to.Length > prey.Radius * 0.5f + 6f)
                return;
            m.SentT = WormUp;  // it bursts up
            m.Cd = WormCycle(stacks);
            foreach (var e in FoesInCircle(m.Pos, WormBurstR, by: owner.Id))
            {
                LateHurt(e, WormBurst * owner.Stats.DmgMult, owner.Id);
                if (!Heavy(e))
                    Stun(e, WormToss);
            }
            BroadcastFx(FxKind.Boom, m.Pos, new Rgba(0.85f, 0.64f, 0.35f), WormBurstR, 0.35f, Sfx.QuakeBreach);
        }

        // --- Swallow -------------------------------------------------------------------------

        public const float InhaleCardTime = 0.8f, InhaleCardReach = 200f, InhaleCardHalf = 0.61f, InhaleCardPer = 12f, InhaleCardPerMastered = 18f;
        public const float InhaleCardMin = 30f, InhaleCardMax = 360f, BileSpeed = 520f, BileRange = 420f, BileBurstR = 90f;

        class SwallowRun
        {
            public int Owner, Eaten;
            public float T;
            public bool Mastered;
            public Zone Cone;
        }

        readonly List<SwallowRun> swallows = new List<SwallowRun>();
        readonly List<int> swallowed = new List<int>();

        /// Cast (CastAbility): the inhale starts (a cone zone on you, Aim your aim, so every game draws it).
        void StartSwallow(Player p, bool mastered)
        {
            var cone = AddZone(ZoneKind.SwallowCone, p, p.Pos, InhaleCardReach, InhaleCardTime);
            cone.Follow = true;
            cone.Aim = p.Aim;
            swallows.Add(new SwallowRun { Owner = p.Id, T = InhaleCardTime, Mastered = mastered, Cone = cone });
            Sounds.Add(new SoundCue { Sfx = Sfx.Summon, Ally = p.Id != MyId });
        }

        /// Host, from TickLateLoot: each inhale eats the enemy shots in its cone; when it ends, it spits them back.
        void TickSwallows(float dt)
        {
            for (int i = swallows.Count - 1; i >= 0; i--)
            {
                var s = swallows[i];
                Player p;
                if (!Players.TryGetValue(s.Owner, out p))
                {
                    swallows.RemoveAt(i);
                    continue;
                }
                s.Cone.Aim = p.Aim;
                swallowed.Clear();
                foreach (var b in Bullets.Values)
                    if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.CloserThan(p.Pos, InhaleCardReach + b.Radius)
                        && Math.Abs(MathX.WrapPi((b.Pos - p.Pos).Angle - p.Aim)) <= InhaleCardHalf)
                        swallowed.Add(b.Id);
                int shown = 0;
                foreach (int id in swallowed)
                {
                    Bullet b;
                    if (shown < 3 && Bullets.TryGetValue(id, out b))
                    {
                        BroadcastFx(FxKind.LootStreak, b.Pos, p.Pos + V2.FromAngle(p.Aim) * p.Def.BodyR, new Rgba(0.78f, 0.88f, 0.35f), 3f, 0.15f, Sfx.None);
                        shown++;
                    }
                    KillBullet(id);
                    s.Eaten++;
                }
                s.T -= dt;
                if (s.T > 0f)
                    continue;
                swallows.RemoveAt(i);
                s.Cone.T = 0f;
                float dmg = Math.Max(InhaleCardMin, Math.Min(InhaleCardMax, s.Eaten * (s.Mastered ? InhaleCardPerMastered : InhaleCardPer)));
                var ball = SpawnMinion(MinionKind.BileBall, p, p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + 8f), BileRange / BileSpeed);
                ball.Aim = p.Aim;
                ball.Power = dmg * p.Stats.DmgMult;
                ball.Scale = 1f + Math.Min(1.5f, s.Eaten / 12f);  // bigger the more it ate (replicated: the look)
                BroadcastFx(FxKind.Ring, ball.Pos, new Rgba(0.78f, 0.88f, 0.35f), 30f, 0.25f, Sfx.Explode);
            }
        }

        /// Host, each tick for a bile ball: on along its way; it bursts on the first enemy it touches, or where it runs out.
        /// True once it has burst (it's removed).
        bool MoveBileBall(Minion m, Player owner, float dt)
        {
            m.Pos += V2.FromAngle(m.Aim) * BileSpeed * dt;
            bool hit = false;
            foreach (var e in AllFoes(by: owner.Id))
                if (e.Pos.CloserThan(m.Pos, e.Radius + m.Def.Radius * m.Scale))
                {
                    hit = true;
                    break;
                }
            if (!hit && m.T > dt * 1.5f && InArena(m.Pos))
                return false;
            foreach (var e in FoesInCircle(m.Pos, BileBurstR, by: owner.Id))
                LateHurt(e, m.Power, owner.Id);
            BroadcastFx(FxKind.Boom, m.Pos, new Rgba(0.78f, 0.88f, 0.35f), BileBurstR, 0.4f, Sfx.BigExplode);
            return true;
        }

        bool InArena(V2 at) => ClampToArena(at, 1f).DistanceSq(at) < 1f;

        // --- Jaws ----------------------------------------------------------------------------

        public const float JawsDamage = 60f, JawsSmall = 120f, JawsHeal = 5f;
        public const int JawsEvery = 5;

        readonly Dictionary<long, int> jawsCount = new Dictionary<long, int>();  // host: (player, enemy) -> hits since the last snap

        /// The hits between snaps at this many stacks: 5, 4, 3.
        public static int JawsHits(int stacks) => Math.Max(2, JawsEvery - Math.Max(0, stacks - 1));

        /// LateLootHit: count the hit; every JawsHits-th on the same enemy, its jaws snap shut on it.
        void JawsOnHit(Player p, Enemy e)
        {
            long key = ((long)p.Id << 32) | (uint)e.Id;
            int n;
            jawsCount.TryGetValue(key, out n);
            if (++n < JawsHits(p.Stats.Jaws))
            {
                jawsCount[key] = n;
                return;
            }
            jawsCount[key] = 0;
            if (jawsCount.Count > 500)
                jawsCount.Clear();
            bool small = !e.Def.IsBoss && !e.Def.Mini && !e.Elite && e.MaxHp <= JawsSmall;
            pendingJaws.Add(new PendingJaws { Owner = p.Id, Enemy = e.Id, Whole = small });
        }

        struct PendingJaws
        {
            public int Owner, Enemy;
            public bool Whole;
        }

        readonly List<PendingJaws> pendingJaws = new List<PendingJaws>();  // snaps land after the hit that set them off (LateLootHit runs inside HurtEnemy)

        void TickJaws()
        {
            for (int i = 0; i < pendingJaws.Count; i++)
            {
                var j = pendingJaws[i];
                Player p;
                Enemy e;
                if (!Players.TryGetValue(j.Owner, out p) || !TryFoe(j.Enemy, out e) || e.Hp <= 0f)
                    continue;
                float r = e.Radius + 10f;
                LateHurt(e, j.Whole ? e.Hp + 1f : JawsDamage * p.Stats.DmgMult, p.Id);
                if (j.Whole && !p.Downed)
                    Heal(p, JawsHeal, p);
                var tooth = new Rgba(0.96f, 0.9f, 0.82f);
                BroadcastFx(FxKind.LootStreak, e.Pos + new V2(r, -r * 0.6f), e.Pos + new V2(-r, -r * 0.6f), tooth, -9f, 0.4f, Sfx.SwingHeavy);  // two rows of teeth closing (LateLootLook.cs DrawLootTeeth)
                BroadcastFx(FxKind.LootStreak, e.Pos + new V2(-r, r * 0.6f), e.Pos + new V2(r, r * 0.6f), tooth, -9f, 0.4f, Sfx.None);
                BroadcastFx(FxKind.Boom, e.Pos, new Rgba(1f, 0.35f, 0.48f), r, 0.25f, Sfx.None);
            }
            pendingJaws.Clear();
        }
    }
}
