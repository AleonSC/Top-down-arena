using System;
using System.Collections.Generic;

namespace Arena
{
    /// My Domain: the Tank Arcanist's second ultimate (key 1 of the lobby's Ultimate row; Grand Sigil stays the default). A
    /// clock-face circle of MdRadius px opens round you, fixed where you cast, for MdTime s (mastered MdTimeMastered), and time
    /// stops inside it:
    ///   - enemies inside get no time at all: no moving, turning, shooting or winding up (TickEnemies scales the time it gives
    ///     them: `DomainEnemyTime`); bosses keep MdBossTime of theirs;
    ///   - enemy shots inside stop where they are and don't age (MoveBullets: `ArcShotSpeed` gives them 0);
    ///   - hits on an enemy held in stopped time are stored on it (`DomainStored`, replicated for the gold count over it) and land
    ///     at MdRelease times (mastered MdReleaseMastered) the moment it is let go: when the circle ends, or if it is pushed out;
    ///   - as it ends, every enemy shot still frozen inside crumbles to sand.
    /// It is one `ZoneKind.MyDomain` zone (Pos its middle, Radius the circle); every screen works the freeze out from the replicated
    /// zone. The circle opens over MdGrow s. Your team is untouched. Game/MyDomainLook.cs draws it.
    public partial class Game
    {
        public const float MdRadius = 300f, MdTime = 6f, MdTimeMastered = 8f, MdCooldown = 90f, MdGrow = 0.45f, MdBossTime = 0.25f;
        public const float MdRelease = 1.25f, MdReleaseMastered = 1.5f, MdEndFx = 0.8f, MdHitFx = 1f, MdSandFx = 0.9f;
        public const int MdSandMax = 60;  // sand effects sent as one ends (the rest just go)

        /// My Domain's entry: key 1 of the Tank Arcanist's Ultimate row. Upgrades.Abilities gathers it.
        internal static readonly AbilityDef[] DomainUltimates =
        {
            new AbilityDef
            {
                Id = AbilityId.MyDomain, Kit = Kit.Arcanist, Role = Role.Tank, Choice = AbilityDef.Ult, UltKey = 1,
                Name = "My Domain", Cooldown = MdCooldown,
                Desc = "Stop time in a huge circle around you for 6 s: enemies and their bullets freeze. Hits on frozen enemies are stored and land 25% harder when time starts again; the frozen bullets crumble.",
                Capstone = "It lasts 8 s, and stored hits land 50% harder.",
                Bot = b => b.HaveTarget && b.TargetD < MdRadius * 0.8f,
            },
        };

        /// Seconds since the cast.
        public static float MdAge(Zone z) => z.Duration - z.T;

        /// The circle's reach now: it opens over MdGrow s (easing out).
        public static float MdReach(Zone z)
        {
            float x = Math.Min(1f, MdAge(z) / MdGrow);
            return z.Radius * (1f - (1f - x) * (1f - x) * (1f - x));
        }

        /// Is this point inside this domain's stopped time?
        public static bool InDomain(Zone z, V2 pos) => z.Kind == ZoneKind.MyDomain && z.T > 0f && pos.WithinReach(z.Pos, MdReach(z));

        /// The domain holding this point, or null.
        public Zone DomainAt(V2 pos)
        {
            foreach (var z in Zones.Values)
                if (InDomain(z, pos))
                    return z;
            return null;
        }

        /// Is this enemy held in stopped time (inside a domain, not a boss)?
        public bool DomainHolds(Enemy e) => !e.Def.IsBoss && DomainAt(e.Pos) != null;

        /// The share of time an enemy gets (1 outside; 0 inside, bosses MdBossTime).
        float DomainEnemyTime(Enemy e)
        {
            if (Zones.Count == 0 || DomainAt(e.Pos) == null)
                return 1f;
            return e.Def.IsBoss ? MdBossTime : 0f;
        }

        void CastDomain(Player p, bool cap)
        {
            AddZone(ZoneKind.MyDomain, p, p.Pos, MdRadius, cap ? MdTimeMastered : MdTime);
            BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(ZoneKind.MyDomain).Color, MdRadius, 0.5f, Sfx.MyDomainCast);
        }

        /// HurtEnemy, as the hit would land: an enemy held in stopped time stores it instead. True: stored.
        bool DomainStores(Enemy e, float dmg)
        {
            if (e.Def.IsBoss)
                return false;
            var z = DomainAt(e.Pos);
            if (z == null)
                return false;
            e.DomainStored += dmg;
            e.DomainMult = z.Duration > MdTime + 0.01f ? MdReleaseMastered : MdRelease;
            e.Flash = 0.06f;
            return true;
        }

        /// Each tick, for each enemy (KitDef.TickEnemy): stored hits land once nothing holds it.
        void TickDomainHold(Enemy e)
        {
            if (e.DomainStored <= 0f || DomainHolds(e))
                return;
            float dmg = e.DomainStored * e.DomainMult;
            e.DomainStored = 0f;
            Player p;
            if (Players.TryGetValue(e.LastHitBy, out p))
            {
                float extra = dmg - dmg / e.DomainMult;  // (the stored hits were counted as they were stored: only the bonus is new)
                CreditDealt(p, Math.Min(extra, Math.Max(0f, e.Hp)));
                p.Run.BiggestHit = Math.Max(p.Run.BiggestHit, dmg);
            }
            e.Hp -= dmg;
            e.Flash = 0.12f;
            BroadcastFx(FxKind.DomainHit, e.Pos, Kits.Get(ZoneKind.MyDomain).Color, dmg, MdHitFx, Sfx.MyDomainHit);
        }

        /// TickZones, as a domain ends: the enemy shots frozen in it crumble (the stored hits land on the enemies' next tick).
        void EndDomain(Zone z)
        {
            var gone = new List<int>();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && b.Pos.WithinReach(z.Pos, z.Radius) && DomainAt(b.Pos) == null)
                    gone.Add(b.Id);
            for (int i = 0; i < gone.Count; i++)
            {
                if (i < MdSandMax)
                    BroadcastFx(FxKind.DomainSand, Bullets[gone[i]].Pos, Defs.BulletColor(Bullets[gone[i]].Kind), 5f, MdSandFx, Sfx.None);
                KillBullet(gone[i]);  // (the clients are told)
            }
            BroadcastFx(FxKind.DomainEnd, z.Pos, z.Def.Color, z.Radius, MdEndFx, Sfx.MyDomainRelease);
        }
    }
}
