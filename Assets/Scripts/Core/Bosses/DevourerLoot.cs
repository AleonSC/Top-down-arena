using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Devourer's legendaries, each one of its own hungers turned yours (Docs/BossLegendaries.md; the cards and hooks
    /// are in LateLoot.cs): Tunnel Worm (a little lamprey of its brood burrows after enemies and bursts up under them,
    /// like its burrow), Swallow (Swallow.cs: a 2nd, 3rd or 4th ability: its inhale, eating enemy shots, then spitting them back as
    /// one bile ball) and Jaws (every few hits on one enemy, its jaws snap shut on it; small ones are eaten whole).
    public partial class Game
    {
        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef TunnelWormMinion() => new MinionDef { Name = "Tunnel Worm", Radius = 12f, Sides = 8, Color = new Rgba(0.88f, 0.42f, 0.48f), Move = MinionMove.Static };  // tunnels and bursts by DevourerLoot.cs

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
