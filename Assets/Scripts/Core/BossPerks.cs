using System;

namespace Arena
{
    /// The first perk of every boss after the Warden (Perks.cs, Docs/BossHuntsAndPerks.md), each unlocked by winning that
    /// boss's Boss Hunt. Every game knows every player's perks (the Start message), so the ones that change your own
    /// movement or the shots on your screen run on every game; the rest run on the host.
    ///   Sweet Tooth (Hive Queen): health orbs heal 30% more and drift to you from 1.5x as far (TickOrbs, Combat.cs).
    ///   Death's Door (Twin Reapers): once a run, going down leaves you at 1 HP, untouchable for 1.5 s (DownIfDead).
    ///   Time Dilation (Singularity): enemy shots within 60 px of you move 30% slower (MoveBullets).
    ///   Stoneset (Colossus): knockback, the Storm Herald's wind and a boss's shove move you 40% less (LocalControl).
    ///   Point of Honour (Duelist): a 25% longer perfect parry window; a perfect parry: +25% damage for 2 s (Parry.cs, HurtEnemy).
    ///   Soul Jar (Lich): a revive token at the start of a run (GivePerks).
    ///   Tailwind (Storm Herald): +10% move speed while not firing (LocalControl).
    ///   Hearty Appetite (Devourer): one more card in each level-up offer (OfferCtx, up to five).
    ///   First Light (Eclipse): the run's first level-up offer is rare or better (NextOffer).
    public partial class Game
    {
        /// Sweet Tooth: how far a health orb drifts to this player from (base: the orb's own range).
        static float OrbRangeFor(Player p, float range) => HasPerk(p, PerkId.SweetTooth) ? range * Perks.SweetToothRange : range;

        /// Sweet Tooth: the heal a health orb gives this player.
        static float OrbHealFor(Player p, float heal) => HasPerk(p, PerkId.SweetTooth) ? heal * Perks.SweetToothHeal : heal;

        /// Death's Door (host, in DownIfDead): true when it holds the player up instead of letting them go down.
        bool DeathsDoorHolds(Player p)
        {
            if (!HasPerk(p, PerkId.DeathsDoor) || p.DeathsDoorUsed)
                return false;
            p.DeathsDoorUsed = true;
            p.Hp = 1f;
            p.InvulnT = Math.Max(p.InvulnT, Perks.DeathsDoorInvuln);
            p.Flash = 0.2f;
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.75f, 0.55f, 1f), 70f, 0.6f, Sfx.Revive);
            DoLog(p.Name + ": Death's Door held");
            return true;
        }

        /// Time Dilation: players with it, gathered once a tick for MoveBullets (null: nobody has it).
        System.Collections.Generic.List<V2> dilators;

        void GatherDilators()
        {
            dilators?.Clear();
            foreach (var p in Players.Values)
                if (!p.Downed && HasPerk(p, PerkId.TimeDilation))
                    (dilators ?? (dilators = new System.Collections.Generic.List<V2>())).Add(p.Pos);
        }

        /// Time Dilation: how fast an enemy shot moves this tick (and ages: it keeps its reach).
        float DilationSpeed(Bullet b)
        {
            if (dilators == null || dilators.Count == 0 || !Defs.IsEnemyShot(b.Kind))
                return 1f;
            foreach (var at in dilators)
                if (b.Pos.CloserThan(at, Perks.TimeDilationR))
                    return Perks.TimeDilationSlow;
            return 1f;
        }

        /// Stoneset: how much a push moves this player.
        static float PushTaken(Player p) => HasPerk(p, PerkId.Stoneset) ? Perks.StonesetPush : 1f;

        /// Point of Honour: the extra perfect parry time (on top of the base window).
        static float HonourWindowBonus(Player p) => HasPerk(p, PerkId.PointOfHonour) ? PerfectParry * (Perks.HonourWindow - 1f) : 0f;

        /// Point of Honour (host): a perfect parry arms the damage boost.
        void HonourParried(Player p)
        {
            if (HasPerk(p, PerkId.PointOfHonour))
                p.HonourT = Perks.HonourTime;
        }

        /// Point of Honour: the attacker's damage multiplier (HurtEnemy).
        float HonourMult(int attacker)
        {
            Player p;
            return attacker > 0 && Players.TryGetValue(attacker, out p) && p.HonourT > 0f ? Perks.HonourMult : 1f;
        }

        /// Tailwind: the move speed multiplier for your own player this frame.
        static float TailwindFor(Player p, bool firing) => !firing && HasPerk(p, PerkId.Tailwind) ? Perks.TailwindSpeed : 1f;

        /// First Light (host, NextOffer): the run's first level-up offer, all rare or better. Null when it doesn't apply.
        int[] FirstLightOffer(Player p)
        {
            if (!HasPerk(p, PerkId.FirstLight) || p.FirstLightUsed)
                return null;
            p.FirstLightUsed = true;
            var c = OfferFor(p);
            return Upgrades.RollWeighted(rng, c, new[] { 0f, 0f, 55f, 45f }, Upgrades.OfferSize(c));
        }

        /// The once-a-run perks a player has spent, by name (saved with the seat).
        static System.Collections.Generic.List<string> SpentPerks(Player p)
        {
            var l = new System.Collections.Generic.List<string>();
            if (p.DeathsDoorUsed) l.Add(PerkId.DeathsDoor.ToString());
            if (p.FirstLightUsed) l.Add(PerkId.FirstLight.ToString());
            return l;
        }

        static void RestoreSpentPerks(Player p, System.Collections.Generic.List<string> spent)
        {
            p.DeathsDoorUsed = spent.Contains(PerkId.DeathsDoor.ToString());
            p.FirstLightUsed = spent.Contains(PerkId.FirstLight.ToString()) || p.Taken.Count > 0;  // (a save from before: past its first pick)
        }
    }
}
