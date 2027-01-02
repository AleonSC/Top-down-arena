using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Duelist's legendaries, each one of its own techniques turned yours (Docs/BossLegendaries.md; the cards and
    /// hooks are in LateLoot.cs): Masquerade (a dodge leaves a masked double, like its decoys, that draws enemies and
    /// throws blades), Salute (Salute.cs: a 2nd, 3rd or 4th ability: its salute strike, a dash through the enemy under your
    /// cursor) and Hanging Blades (a dodge leaves a blade hanging in the air that fires out sideways, like the ones it
    /// leaves where it dashed).
    public partial class Game
    {
        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef MaskedDoubleMinion() => new MinionDef { Name = "Masked Double", Radius = 13f, Sides = 8, Color = new Rgba(0.71f, 0.61f, 1f), Move = MinionMove.Static,
            Interval = 0.4f, Damage = 12f, Range = 360f, BlockRadius = 16f, BlockCapacity = 80f };  // throws blades by DuelistLoot.cs; breaks when worn out

        // --- Masquerade ----------------------------------------------------------------------

        public const float MaskTime = 3f, MaskPer = 1f, MaskPull = 400f, DoubleShotSpeed = 620f;

        /// A dodge ran (LateLoot.cs DodgeRan): a double where it started, the oldest going if there are too many.
        void LeaveDouble(Player p, V2 from)
        {
            int stacks = Math.Max(1, p.Stats.Masquerade), have = 0;
            Minion oldest = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.MaskedDouble)
                {
                    have++;
                    if (oldest == null || m.Id < oldest.Id)
                        oldest = m;
                }
            if (have >= stacks && oldest != null)
            {
                Minions.Remove(oldest.Id);
                BroadcastFx(FxKind.Ring, oldest.Pos, oldest.Def.Color, 22f, 0.3f, Sfx.None);
            }
            var d = SpawnMinion(MinionKind.MaskedDouble, p, from, MaskTime + MaskPer * (stacks - 1));
            d.Aim = p.Aim;
            d.Cd = 0.15f;
            BroadcastFx(FxKind.Ring, from, d.Def.Color, 26f, 0.3f, Sfx.None);
        }

        /// Host, each tick for a double: it stands where it was left, facing and throwing a blade at the nearest enemy.
        void MoveDouble(Minion m, Player owner, float dt)
        {
            var e = NearestEnemy(m.Pos, m.Def.Range, by: owner.Id);
            if (e == null)
                return;
            m.Aim = (e.Pos - m.Pos).Angle;
            if (m.Cd > 0f || !Battle)
                return;
            m.Cd = m.Def.Interval;
            V2 dir = V2.FromAngle(m.Aim);
            SpawnBullet(Defs.KunaiShot, m.Pos + dir * m.Def.Radius, dir * DoubleShotSpeed, 0f, m.Def.Range / DoubleShotSpeed, m.Def.Damage * owner.Stats.DmgMult, m.Owner);
        }

        /// Host, from TickEnemies: a regular enemy within MaskPull of a double goes for it (the nearest one) instead.
        V2 MaskTarget(Enemy e, V2 tpos)
        {
            if (e.Def.IsBoss || e.Def.Mini)
                return tpos;
            Minion best = null;
            float bestD = MaskPull * MaskPull;
            foreach (var m in Minions.Values)
            {
                if (m.Kind != MinionKind.MaskedDouble)
                    continue;
                float d = m.Pos.DistanceSq(e.Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = m;
                }
            }
            return best != null ? best.Pos : tpos;
        }

        // --- Hanging Blades ------------------------------------------------------------------

        public const float BladeHang = 1.2f, HangReach = 260f, BladeHalfW = 14f, BladeDamage = 30f, BladePer = 15f;

        /// A dodge ran: a blade hangs where it started (Pos), across the dodge's way (Aim), until it fires.
        void HangBlade(Player p, V2 from, V2 way)
        {
            var z = AddZone(ZoneKind.HangingBlade, p, from, HangReach, BladeHang);
            z.Aim = way.Angle;
        }

        /// TickZones, as a blade's wait runs out: it fires both ways across the dodge, through everything.
        void BladeFires(Zone z)
        {
            Player p;
            int stacks = Players.TryGetValue(z.Owner, out p) ? Math.Max(1, p.Stats.HangingBlades) : 1;
            float dmg = (BladeDamage + BladePer * (stacks - 1)) * z.DmgMult;
            V2 side = V2.FromAngle(z.Aim + MathX.Pi / 2f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                V2 a = z.Pos, b = ClampToArena(z.Pos + side * (sd * z.Radius), 4f);
                foreach (var e in AllFoes(by: z.Owner))
                    if (e.Pos.DistanceToSegment(a, b) <= BladeHalfW + e.Radius)
                        HurtEnemy(e, dmg, z.Owner);
                BroadcastFx(FxKind.LootStreak, a, b, new Rgba(0.8f, 0.85f, 1f), 6f, 0.3f, sd < 0 ? Sfx.SwingLight : Sfx.None);
            }
        }
    }
}
