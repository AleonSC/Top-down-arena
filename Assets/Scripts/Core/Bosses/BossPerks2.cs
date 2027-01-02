using System;

namespace Arena
{
    /// Every boss's second perk (Perks.cs, Docs/BossHuntsAndPerks.md), each unlocked by winning that boss's Boss Hunt on Hard
    /// or Nightmare (the Warden's is Contraband). Host-side unless noted.
    ///   Hive Swarm (Hive Queen): one Hive Drone all run, the legendary's (QueenLoot.cs DroneCount).
    ///   Reaping (Twin Reapers): a kill on an enemy below 15% health: -0.5 s on your 1st ability's cooldown (HurtEnemy).
    ///   Escape Velocity (Singularity): dodges go 25% farther (your own game: LocalDodge).
    ///   Landslide (Colossus): a dodge shoves the regular enemies near where it started (LocalDodge for the host, OnDodge).
    ///   Flourish (Duelist): every 3rd hit in a string (each within 2 s) does +50% (HurtEnemy).
    ///   Soul Tithe (Lich): +1 reroll for every boss the party beats (EnemyDied).
    ///   Static Charge (Storm Herald): after 1 s without firing, the next hit arcs to the 2 nearest enemies for half (HurtEnemy).
    ///   Second Course (Devourer): an orb's heal past max becomes overhealth, up to 20% of max (TickOrbs).
    ///   Afterglow (Eclipse): abilities cool down twice as fast while a boss can't be hurt (TickCooldowns).
    public partial class Game
    {
        /// Hive Swarm: the Hive Drones a player keeps up (the legendary's stacks, plus one).
        static int DroneCount(Player p) => p.Stats.HiveDrones + (HasPerk(p, PerkId.HiveSwarm) ? 1 : 0);

        /// Reaping (HurtEnemy, before the hit lands): a killing hit on an enemy already below 15% cuts the 1st ability's cooldown.
        void ReapingHit(Player p, Enemy e, float dmg)
        {
            if (p == null || !HasPerk(p, PerkId.Reaping) || e.Hp <= 0f || e.Hp > e.MaxHp * Perks.ReapingBelow || dmg < e.Hp)
                return;
            var s = p.Slots[0];
            if (s.Id != AbilityId.None && s.Charges < s.MaxCharges)
            {
                s.Timer = Math.Max(0f, s.Timer - Perks.ReapingRefund);
                SendSlot(p, 0);  // (ReaperLoot.cs: a guest's own game runs its cooldowns)
            }
        }

        /// Escape Velocity: how far your dodge carries you.
        static float DodgeDistFor(Player p) => HasPerk(p, PerkId.EscapeVelocity) ? DodgeDist * Perks.EscapeDodge : DodgeDist;

        /// Landslide (host): a player dodged from `from`; shove the regular enemies near it away.
        void LandslideDodge(Player p, V2 from)
        {
            if (!HasPerk(p, PerkId.Landslide))
                return;
            bool any = false;
            foreach (var e in Enemies.Values)
            {
                if (e.Hp <= 0f || IsSpawning(e) || !e.Pos.CloserThan(from, Perks.LandslideR + e.Radius))
                    continue;
                V2 away = e.Pos - from;
                away = (away.IsZero ? V2.FromAngle(p.Aim) : away.Normalized()) * Perks.LandslidePush;
                RockBack(e, away);  // (Heavies do both)
                if (!e.Def.IsBoss)
                    KnockEnemy(e, away);
                any = true;
            }
            BroadcastFx(FxKind.Ring, from, new Rgba(0.72f, 0.6f, 0.45f), Perks.LandslideR, 0.3f, any ? Sfx.Hit : Sfx.None);
        }

        /// Flourish (HurtEnemy): the damage multiplier for this hit of the attacker's string.
        float FlourishMult(Player p)
        {
            if (p == null || !HasPerk(p, PerkId.Flourish))
                return 1f;
            if (RunTime - p.FlourishAt > Perks.FlourishGap || RunTime < p.FlourishAt)
                p.FlourishN = 0;
            p.FlourishAt = RunTime;
            if (++p.FlourishN < Perks.FlourishEvery)
                return 1f;
            p.FlourishN = 0;
            return Perks.FlourishMult;
        }

        /// Soul Tithe (EnemyDied, a boss beaten): a reroll for everyone holding it.
        void SoulTitheBoss()
        {
            foreach (var p in Players.Values)
                if (HasPerk(p, PerkId.SoulTithe))
                {
                    p.Rerolls++;
                    DoLog(p.Name + ": Soul Tithe, +1 reroll");
                }
        }

        bool staticArcing;  // set while Static Charge's arcs land (they don't charge or arc again)

        /// Static Charge (TickPlayers, host): counts the time without firing.
        static void TickStaticCharge(Player p, float dt)
        {
            if (!HasPerk(p, PerkId.StaticCharge))
                return;
            p.StaticIdleT = p.Firing || p.FiringSeen ? 0f : p.StaticIdleT + dt;
        }

        /// Static Charge (HurtEnemy, after the hit landed): a charged hit arcs to the 2 nearest other enemies for half its damage.
        void StaticChargeHit(Player p, Enemy e, float dmg)
        {
            if (staticArcing || p == null || !HasPerk(p, PerkId.StaticCharge) || p.StaticIdleT < Perks.StaticIdle)
                return;
            p.StaticIdleT = 0f;
            var hit = new System.Collections.Generic.List<Enemy>();
            for (int j = 0; j < Perks.StaticJumps; j++)
            {
                Enemy best = null;
                foreach (var o in Enemies.Values)
                    if (o != e && o.Hp > 0f && !hit.Contains(o) && !IsSpawning(o) && o.Pos.CloserThan(e.Pos, Perks.StaticReach)
                        && (best == null || o.Pos.DistanceSq(e.Pos) < best.Pos.DistanceSq(e.Pos)))
                        best = o;
                if (best == null)
                    break;
                hit.Add(best);
            }
            staticArcing = true;
            try
            {
                foreach (var o in hit)
                {
                    BroadcastFx(FxKind.GrimoireArc, e.Pos, o.Pos, new Rgba(0.55f, 0.85f, 1f), 0f, 0.22f, Sfx.GrimoireArc);
                    HurtEnemy(o, dmg * Perks.StaticShare, p.Id);
                }
            }
            finally { staticArcing = false; }
        }

        /// Second Course (TickOrbs): this player can take an orb at full health while their overhealth has room.
        static bool SecondCourseRoom(Player p) => HasPerk(p, PerkId.SecondCourse) && p.OverHp < p.MaxHp * Perks.SecondCourseCap;

        /// Second Course (TickOrbs): the part of an orb's heal past max health becomes overhealth.
        static void SecondCourseOverflow(Player p, float heal, float hpBefore)
        {
            if (!HasPerk(p, PerkId.SecondCourse))
                return;
            float over = hpBefore + heal - p.HealCap;
            if (over > 0f)
                p.OverHp = Math.Max(p.OverHp, Math.Min(p.MaxHp * Perks.SecondCourseCap, p.OverHp + over));
        }

        /// Afterglow (TickCooldowns): how fast this player's abilities cool down now.
        float AfterglowRate(Player p)
        {
            if (!HasPerk(p, PerkId.Afterglow))
                return 1f;
            foreach (var e in Enemies.Values)
                if (e.Def.IsBoss && BossImmune(e))
                    return Perks.AfterglowRate;
            return 1f;
        }
    }
}
