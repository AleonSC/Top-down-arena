using System;
using System.Collections.Generic;

namespace Arena
{
    /// Scythe Throw (the Twin Reapers' legendary ability, a 2nd, 3rd or 4th key): two giant scythes on loops that cross; catching them takes
    /// time off the cooldown. Mastered: more off, and they cut harder.
    public partial class Game
    {
        /// Its entry (ReaperAbilities, ReaperLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ScytheThrowDef() => new AbilityDef
        {
            Id = AbilityId.ScytheThrow,
            Name = "Scythe Throw", Cooldown = 9f,
            Desc = "Throw two giant scythes on loops that cross; catch them to cool down faster.",
            Capstone = "Catching them takes 60% off, and they cut 50% harder.",
            Bot = b => b.HaveTarget && b.TargetD < 380f,
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef ThrownScytheMinion() => new MinionDef { Name = "Thrown Scythe", Radius = 22f, Sides = 3, Color = new Rgba(0.85f, 0.75f, 1f), Move = MinionMove.Static,
            Damage = 45f };  // thrown by ReaperLoot.cs

        public const float ThrowRange = 380f, ThrowWide = 46f, ThrowLife = 3f, ThrowCatch = 0.4f, ThrowCatchMastered = 0.6f;
        public const float ThrowReach = 36f;  // a spinning blade's reach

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
    }
}
