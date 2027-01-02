using System;
using System.Collections.Generic;

namespace Arena
{
    /// Salute (the Duelist's legendary ability, a 2nd, 3rd or 4th key): five doubles strike the enemy under your cursor, then you dash through it.
    /// Mastered: harder, and half the cooldown back when it kills.
    public partial class Game
    {
        /// Its entry (LateBossAbilities, LateLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SaluteDef() => new AbilityDef
        {
            Id = AbilityId.Salute,
            Name = "Salute", Cooldown = 10f,
            Desc = "Five doubles strike the enemy under your cursor, then you dash through it (150 in all).",
            Capstone = "+50% damage, and half the cooldown back when it kills.",
            Bot = b => b.HaveTarget && b.TargetD > 80f && b.TargetD < SaluteRange,
        };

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
    }
}
