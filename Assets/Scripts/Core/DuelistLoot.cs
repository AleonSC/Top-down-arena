using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Duelist's legendaries, each one of its own techniques turned yours (Docs/BossLegendaries.md; the cards and
    /// hooks are in LateLoot.cs): Masquerade (a dodge leaves a masked double, like its decoys, that draws enemies and
    /// throws blades), Salute (a 2nd, 3rd or 4th ability: its salute strike, a dash through the enemy under your
    /// cursor) and Hanging Blades (a dodge leaves a blade hanging in the air that fires out sideways, like the ones it
    /// leaves where it dashed).
    public partial class Game
    {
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

        // --- Salute --------------------------------------------------------------------------

        public const float SaluteRange = 450f, SalutePick = 90f, SalutePast = 34f, SaluteTime = 0.24f, SaluteReach = 26f;
        public const float SaluteDamage = 150f, SaluteDouble = 15f, SaluteWind = 0.34f, SaluteFxTime = 1.6f, SalutePass = 40f, SaluteMastered = 1.5f, SaluteRefund = 0.5f;
        public const int SaluteDoubles = 5;  // each strikes the mark for SaluteDouble; you finish with the rest of SaluteDamage

        /// Where a Salute dash ends from `from` aimed at `aimAt`: just past the enemy nearest the cursor (within
        /// SalutePick of it), or at the cursor (up to SaluteRange). Your own game and the host work it out alike.
        public V2 SaluteEnd(V2 from, V2 aimAt, float bodyR)
        {
            V2 aim = from + (aimAt - from).LimitLength(SaluteRange);
            Enemy pick = null;
            float best = SalutePick * SalutePick;
            foreach (var e in Enemies.Values)
            {
                if (e.Hp <= 0f || IsSpawning(e))
                    continue;
                float d = e.Pos.DistanceSq(aim);
                if (d < best)
                {
                    best = d;
                    pick = e;
                }
            }
            V2 end = aim;
            if (pick != null)
            {
                V2 way = pick.Pos - from;
                end = pick.Pos + (way.IsZero ? V2.FromAngle(0f) : way.Normalized()) * (pick.Radius + SalutePast);
                end = from + (end - from).LimitLength(SaluteRange + SalutePast);
            }
            return ClampToArena(end, bodyR);
        }

        class SaluteRun
        {
            public int Owner, Mark, Struck;
            public V2 From, To;
            public float Age, Power;
            public bool Mastered, Paid;  // (Paid: the kill has given its cooldown back)
        }

        readonly List<SaluteRun> salutes = new List<SaluteRun>();

        /// When double `i` strikes, from the cast.
        public static float SaluteStrike(int i) => 0.05f + 0.06f * i;

        /// Cast (CastAbility): you salute, your doubles strike the mark one after the other, and then your own game carries you through it
        /// (LocalControl, like Royal Dive). You can't be hit all the while.
        void StartSalute(Player p, V2 target, float power, bool mastered)
        {
            V2 from = p.Pos;
            Enemy mark = SaluteMarkOn(p, from, target);
            p.InvulnT = Math.Max(p.InvulnT, SaluteWind + SaluteTime + 0.15f);
            salutes.Add(new SaluteRun { Owner = p.Id, Mark = mark != null ? mark.Id : 0, From = from, To = target, Power = power, Mastered = mastered });
            CardFx(CardPart.SaluteMark, p.Id, mark != null ? mark.Pos : target, new V2(mark != null ? mark.Id : 0, 0f), new Rgba(0.68f, 0.45f, 1f), SaluteFxTime);  // (CardMoves.cs)
            BroadcastFx(FxKind.Ring, from, new Rgba(1f, 0.84f, 0.42f), 34f, 0.3f, Sfx.SwingHeavy);
        }

        /// Who the dash from `from` to `to` is meant for: the one on its way nearest its end.
        Enemy SaluteMarkOn(Player p, V2 from, V2 to)
        {
            Enemy mark = null;
            foreach (var e in AllFoes(by: p.Id))
                if (e.Pos.DistanceToSegment(from, to) <= SaluteReach + e.Radius && (mark == null || e.Pos.DistanceSq(to) < mark.Pos.DistanceSq(to)))
                    mark = e;
            return mark;
        }

        /// Host, from TickLateLoot: the doubles strike, then you arrive.
        void TickSalutes(float dt)
        {
            for (int i = salutes.Count - 1; i >= 0; i--)
            {
                var s = salutes[i];
                s.Age += dt;
                Player p;
                if (!Players.TryGetValue(s.Owner, out p))
                {
                    salutes.RemoveAt(i);
                    continue;
                }
                Enemy mark;
                if (!Enemies.TryGetValue(s.Mark, out mark) || mark.Hp <= 0f)
                    mark = null;
                float mult = p.Stats.DmgMult * s.Power * (s.Mastered ? SaluteMastered : 1f);
                bool killed = false;
                string was = CreditTo("ability:" + Upgrades.Ability(AbilityId.Salute).Name);  // (the session recording)
                for (; s.Struck < SaluteDoubles && SaluteStrike(s.Struck) <= s.Age; s.Struck++)
                    if (mark != null)
                    {
                        HurtEnemy(mark, SaluteDouble * mult, p.Id);
                        killed = mark.Hp <= 0f;
                        if (killed)
                            mark = null;
                    }
                if (s.Age >= SaluteWind + SaluteTime)
                {
                    salutes.RemoveAt(i);
                    mark = mark ?? (killed ? null : SaluteMarkOn(p, s.From, s.To));
                    foreach (var e in AllFoes(by: p.Id))
                    {
                        if (e != mark && e.Pos.DistanceToSegment(s.From, s.To) > SaluteReach + e.Radius)
                            continue;
                        HurtEnemy(e, (e == mark ? SaluteDamage - SaluteDoubles * SaluteDouble : SalutePass) * mult, p.Id);
                        killed |= e == mark && e.Hp <= 0f;
                    }
                    BroadcastFx(FxKind.LootStreak, s.From, s.To, new Rgba(1f, 0.84f, 0.42f), 9f, 0.35f, Sfx.SwingLight);
                    if (mark != null)
                        BroadcastFx(FxKind.Spark, mark.Pos, new Rgba(1f, 0.96f, 0.8f), mark.Radius + 16f, 0.25f, Sfx.None);
                }
                dmgSrc = was;
                if (killed && s.Mastered && !s.Paid)
                {
                    s.Paid = true;
                    CutCooldown(p, AbilityId.Salute, SaluteRefund);  // ReaperLoot.cs
                }
            }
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
