using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Twin Reapers' legendaries, each one of their own tricks turned yours (like the Warden's in Stun.cs and the
    /// Queen's in QueenLoot.cs): Twin Scythes (their scythes circle you in opposite directions, cutting enemies and
    /// small bullets), Final Reap (a phantom scythe finishes off what you've nearly killed; bosses near the end take
    /// more) and Scythe Throw (a 2nd, 3rd or 4th ability: a giant scythe out to your cursor and back; catch it for a
    /// shorter cooldown). Plan and numbers: Docs/ReaperLoot.md.
    public partial class Game
    {
        // --- Twin Scythes ------------------------------------------------------------------

        public const float ScytheInner = 60f, ScytheOuter = 100f, ScytheMiddle = 80f, ScytheSpin = 2.4f, ScytheFastSpin = 1.4f;
        public const float ScytheBlade = 16f, ScytheEvery = 0.5f;  // how close an enemy's edge must come to the blade; how soon one scythe can cut the same enemy again
        public const float ScytheSweepReach = 240f, ScytheSweepEvery = 1.6f, ScytheSweepFast = 1.1f, ScytheSweepSpeed = 700f;  // each scythe reaps out at an enemy this near, this often (2nd stack: faster)

        float scytheClock;                                                       // host: seconds, for the cut cooldowns
        readonly Dictionary<long, float> scytheCuts = new Dictionary<long, float>();  // (scythe, enemy) -> when it last cut it

        /// Host, from TickMinions (before the minions move): keep each player's scythes up: two, a third at three stacks.
        void TickTwinScythes(Player p, float dt)
        {
            int want = p.Stats.TwinScythes <= 0 ? 0 : p.Stats.TwinScythes >= 3 ? 3 : 2, have = 0;
            Minion surplus = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.TwinScythe)
                {
                    have++;
                    surplus = m;
                }
            if (have > want && surplus != null)
                Minions.Remove(surplus.Id);  // a dev tool took the card away
            for (int i = have; i < want; i++)
            {
                // Dusk close and turning one way, Dawn wider and turning the other; a third between them.
                float ring = i == 0 ? ScytheInner : i == 1 ? -ScytheOuter : ScytheMiddle;
                var m = SpawnMinion(MinionKind.TwinScythe, p, p.Pos + V2.FromAngle(MathX.Pi * i) * Math.Abs(ring), -1f, true);
                m.Ring = ring;
                m.Ang = MathX.Pi * i;
            }
        }

        /// Host, each tick for a scythe (instead of its usual moves): circle its owner cutting what it passes, and
        /// every ScytheSweepEvery seconds reap out at the nearest enemy within ScytheSweepReach (their reaps), then fly
        /// back to its circle.
        void MoveScythe(Minion m, Player owner, float dt)
        {
            float spin = ScytheSpin * (owner.Stats.TwinScythes >= 2 ? ScytheFastSpin : 1f) * Math.Sign(m.Ring == 0f ? 1f : m.Ring);
            m.Ang += spin * dt * ScytheInner / Math.Max(ScytheInner, Math.Abs(m.Ring)) * 1.3f;  // the wide one turns a little slower, so their blades move alike
            V2 slot = owner.Pos + V2.FromAngle(m.Ang) * Math.Abs(m.Ring);
            float step = ScytheSweepSpeed * dt;
            m.Cd -= dt;
            if (!m.Sent && m.Cd <= 0f && !owner.Downed)
            {
                var prey = NearestEnemy(owner.Pos, ScytheSweepReach, by: owner.Id);
                if (prey != null)
                {
                    m.Sent = true;
                    m.Returning = false;
                    m.GoalEnemy = prey.Id;
                    m.SentT = 0f;
                }
            }
            if (m.Sent)
            {
                m.SentT += dt;
                Enemy prey;
                bool alive = TryFoe(m.GoalEnemy, out prey) && Targetable(prey);
                V2 goal = !m.Returning && alive ? prey.Pos : slot;
                V2 to = goal - m.Pos;
                m.Aim = to.Angle;
                if (!m.Returning && (!alive || m.SentT > 1.2f))
                    m.Returning = true;
                else if (!m.Returning && to.Length <= prey.Radius + ScytheBlade + step)
                {
                    m.Returning = true;  // the reap lands (the cut below), then back
                    m.Pos = prey.Pos - to.Normalized() * (prey.Radius + ScytheBlade * 0.5f);
                }
                else if (m.Returning && to.Length <= step + 2f)
                {
                    m.Pos = slot;
                    m.Sent = m.Returning = false;
                    m.Cd = owner.Stats.TwinScythes >= 2 ? ScytheSweepFast : ScytheSweepEvery;
                }
                else
                    m.Pos += to.Normalized() * step;
            }
            else
            {
                m.Pos += (slot - m.Pos).LimitLength(step);
                m.Aim = m.Ang + Math.Sign(spin) * MathX.Pi / 2f;  // the blade leads
            }
            if (owner.Downed)
                return;
            foreach (var e in FoesInCircle(m.Pos, ScytheBlade, by: owner.Id))
            {
                long key = ((long)m.Id << 32) | (uint)e.Id;
                float last;
                if (scytheCuts.TryGetValue(key, out last) && scytheClock - last < ScytheEvery)
                    continue;
                scytheCuts[key] = scytheClock;
                HurtEnemy(e, m.Def.Damage * owner.Stats.DmgMult, owner.Id);
                BroadcastFx(FxKind.Spark, e.Pos + (m.Pos - e.Pos).Normalized() * e.Radius, m.Def.Color, 12f, 0.15f, Sfx.None);
            }
            CutSmallBullets(m.Pos, ScytheBlade);
        }

        /// Small enemy bullets (the ones a Knight's swing can cut) within reach of a point are cut out of the air.
        void CutSmallBullets(V2 at, float reach)
        {
            scytheCut.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && (b.Kind == Defs.SmallShot || b.Kind == Defs.FastShot)
                    && b.Pos.CloserThan(at, reach + b.Radius))
                    scytheCut.Add(b.Id);
            foreach (int id in scytheCut)
            {
                KillBullet(id);  // and gone on every game
            }
        }

        readonly List<int> scytheCut = new List<int>();

        /// Host, every tick: the scythes' clock, and old cut records cleared now and then.
        void TickScytheClock(float dt)
        {
            scytheClock += dt;
            if (scytheCuts.Count > 400)
            {
                var old = new List<long>();
                foreach (var kv in scytheCuts)
                    if (scytheClock - kv.Value > ScytheEvery)
                        old.Add(kv.Key);
                foreach (var k in old)
                    scytheCuts.Remove(k);
            }
        }

        // --- Final Reap --------------------------------------------------------------------

        public const float FinalReapHeal = 3f, FinalReapBossBelow = 0.4f;

        /// HurtEnemy, after the hit: a regular enemy your hit left below your reap line is reaped outright.
        void FinalReap(Player p, Enemy e)
        {
            if (e.Hp <= 0f || e.Def.IsBoss || e.Def.Xp <= 0 || e.Hp >= e.MaxHp * p.Stats.ReapBelow)
                return;
            CreditDealt(p, e.Hp);
            e.Hp = 0f;
            e.LastHitBy = p.Id;
            if (!p.Downed)
                Heal(p, FinalReapHeal, p);
            BroadcastFx(FxKind.Slash, e.Pos + new V2(-e.Radius - 14f, -e.Radius - 14f), e.Pos + new V2(e.Radius + 14f, e.Radius + 14f), new Rgba(0.85f, 0.75f, 1f), 0.12f, 0.25f, Sfx.SwingLight);
        }

        // --- Scythe Throw ------------------------------------------------------------------

        public const float ThrowRange = 380f, ThrowWide = 46f, ThrowLife = 3f, ThrowCatch = 0.4f, ThrowCatchMastered = 0.6f;
        public const float ThrowReach = 36f;  // a spinning blade's reach

        /// Scythe Throw, from the Twin Reapers' legendary card (2nd, 3rd or 4th only). (Upgrades.Abilities gathers it.)
        internal static readonly AbilityDef[] ReaperAbilities =
        {
            new AbilityDef
            {
                Id = AbilityId.ScytheThrow,
                Name = "Scythe Throw", Cooldown = 9f,
                Desc = "Throw two giant scythes on loops that cross; catch them to cool down faster.",
                Capstone = "Catching them takes 60% off, and they cut 50% harder.",
                Bot = b => b.HaveTarget && b.TargetD < 380f,
            },
        };

        readonly Dictionary<int, HashSet<int>> throwHits = new Dictionary<int, HashSet<int>>();  // thrown scythe -> enemies it cut

        /// Cast (CastAbility): both Reapers' scythes leave you toward the cursor, on loops that cross there.
        void ThrowScythe(Player p, V2 target, float power, bool mastered)
        {
            V2 goal = ClampToArena(p.Pos + (target - p.Pos).LimitLength(ThrowRange), 20f);
            for (int i = 0; i < 2; i++)
            {
                var m = SpawnMinion(MinionKind.ThrownScythe, p, p.Pos, ThrowLife);
                m.Goal = goal;
                m.From = p.Pos;
                m.Power = power * (mastered ? 1.5f : 1f);
                m.Mastered = mastered;
                m.Stacks = i;
                m.Sent = true;
                m.SentT = 0f;
                m.Aim = (goal - p.Pos).Angle;
                throwHits[m.Id] = new HashSet<int>();
            }
            Sounds.Add(new SoundCue { Sfx = Sfx.ScytheThrowCast, Ally = p.Id != MyId });
        }

        /// A scythe's loop, `u` of the way round (0 to 1): out on its own side, across at the far end, home on the other. From `from` to `home`, by `goal`.
        public static V2 ScytheLoop(V2 from, V2 goal, V2 home, float u, int side)
        {
            float back = Math.Max(0f, 2f * u - 1f);
            back = back * back * (3f - 2f * back);
            V2 at = from + (home - from) * back, way = goal - at;
            V2 across = way.Length > 1f ? way.Normalized().Orthogonal() : V2.Zero;
            return at + way * (float)Math.Sin(MathX.Pi * u) + across * (ThrowWide * (side == 0 ? 1f : -1f) * (float)Math.Sin(MathX.Tau * u));
        }

        /// How long the round trip takes, for how far it goes.
        public static float ScytheTime(float reach) => 0.55f + 0.6f * reach / ThrowRange;

        /// Host, each tick for a thrown scythe: round its loop and back to its owner. True once it's caught (it's removed then); it also
        /// cuts what it passes, once per enemy, so the two of them cut it twice.
        bool MoveThrownScythe(Minion m, Player owner, float dt)
        {
            m.SentT += dt;
            m.Ang += 18f * dt;  // spinning
            float u = m.SentT / ScytheTime((m.Goal - m.From).Length);
            if (u >= 1f)
            {
                throwHits.Remove(m.Id);
                if (m.Stacks == 0)  // (one catch for the two)
                {
                    CutCooldown(owner, AbilityId.ScytheThrow, m.Mastered ? ThrowCatchMastered : ThrowCatch);
                    BroadcastFx(FxKind.Ring, owner.Pos, m.Def.Color, 30f, 0.25f, Sfx.ScytheThrowCatch);
                }
                return true;
            }
            m.Returning = u > 0.5f;
            m.Pos = ScytheLoop(m.From, m.Goal, owner.Pos, u, m.Stacks);
            HashSet<int> cut;
            if (!throwHits.TryGetValue(m.Id, out cut))
                throwHits[m.Id] = cut = new HashSet<int>();
            foreach (var e in AllFoes(by: owner.Id))
                if (!cut.Contains(e.Id) && e.Pos.CloserThan(m.Pos, e.Radius + ThrowReach))
                {
                    cut.Add(e.Id);
                    HurtEnemy(e, m.Def.Damage * owner.Stats.DmgMult * m.Power, owner.Id);
                    BroadcastFx(FxKind.Spark, e.Pos, m.Def.Color, e.Radius + 8f, 0.2f, Sfx.None);
                }
            CutSmallBullets(m.Pos, ThrowReach);
            return false;
        }

        /// Take a share off one of a player's ability cooldowns, on the host's copy and on that player's own game
        /// (which runs its own cooldowns).
        void CutCooldown(Player p, AbilityId id, float share)
        {
            ApplyCooldownCut(p, id, share);
            var w = Proto.Begin(Msg.CooldownCut);
            w.Write(p.Id);
            w.Write((byte)id);
            w.Write(share);
            session.Broadcast(Proto.End(w));
        }

        /// Send one ability slot as the host has it to that player's own game, which runs its own cooldowns: for a change
        /// made on the host only (a refund, a cooldown restarted late). Solo and the host's own slots need nothing.
        void SendSlot(Player p, int slot)
        {
            if (!IsHost || p.Id == MyId || slot < 0 || slot >= p.Slots.Length)
                return;
            var s = p.Slots[slot];
            var w = Proto.Begin(Msg.SlotSet);
            w.Write(p.Id);
            w.Write((byte)slot);
            w.Write((byte)Math.Max(0, Math.Min(255, s.Charges)));
            w.Write(s.Timer);
            session.Broadcast(Proto.End(w));
        }

        void ApplySlotSet(int slot, int charges, float timer)
        {
            if (Me == null || slot < 0 || slot >= Me.Slots.Length)
                return;
            var s = Me.Slots[slot];
            s.Charges = Math.Min(s.MaxCharges, charges);
            s.Timer = Math.Max(0f, timer);
        }

        void ApplyCooldownCut(Player p, AbilityId id, float share)
        {
            foreach (var s in p.Slots)
                if (s.Id == id && share >= 1f)  // a whole share: back to full charges (Chakra Reserves, ChakraReserves.cs)
                {
                    s.Charges = s.MaxCharges;
                    s.Timer = 0f;
                }
                else if (s.Id == id && s.Timer > 0f)
                    s.Timer *= 1f - share;
        }
    }
}
