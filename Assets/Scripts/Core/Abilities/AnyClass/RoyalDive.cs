using System;
using System.Collections.Generic;

namespace Arena
{
    /// Royal Dive (the Hive Queen's legendary ability, a 2nd, 3rd or 4th key): you leap and crash down at your cursor, leaving a honey pool.
    /// Mastered: a wider pool that lasts longer.
    public partial class Game
    {
        /// Its entry (QueenAbilities, QueenLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef RoyalDiveDef() => new AbilityDef
        {
            Id = AbilityId.RoyalDive,
            Name = "Royal Dive", Cooldown = 12f,
            Desc = "Leap and crash down at your cursor, leaving a honey pool.",
            Capstone = "A wider honey pool (150 px) that lasts 6 s.",
            Bot = b => b.HaveTarget && b.TargetD > 120f && b.TargetD < 380f || b.BotDanger > 2.5f,
        };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef HoneyPoolZone() => new ZoneDef { Name = "Honey Pool", Color = new Rgba(1f, 0.75f, 0.2f), HealRate = 6f, Slow = 0.4f };  // Royal Dive's landing

        public const float RoyalDiveRange = 380f, RoyalDiveTime = 0.6f, RoyalDiveRadius = 110f, RoyalDiveDamage = 120f, RoyalDiveKnock = 100f;
        public const float DivePool = 100f, DivePoolTime = 4f, DivePoolMastered = 150f, DivePoolMasteredTime = 6f;

        class Dive
        {
            public int Owner;
            public V2 Pos;
            public float T, Power;
            public bool Mastered;
        }

        readonly List<Dive> dives = new List<Dive>();

        /// Cast (CastAbility): the player's own game carries them to the landing (LocalControl, like Leap Slam);
        /// they can't be hit on the way, and the host lands the crash when they come down.
        void StartRoyalDive(Player p, V2 target, float power, bool mastered)
        {
            p.InvulnT = Math.Max(p.InvulnT, RoyalDiveTime + 0.1f);
            dives.Add(new Dive { Owner = p.Id, Pos = target, T = RoyalDiveTime, Power = power, Mastered = mastered });
            BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(ZoneKind.HoneyPool).Color, 40f, 0.3f, Sfx.RoyalDiveLeap);
        }

        /// Host, every tick (with the Knights' timers): dives land.
        void TickDives(float dt)
        {
            for (int i = dives.Count - 1; i >= 0; i--)
            {
                var dv = dives[i];
                dv.T -= dt;
                if (dv.T > 0f)
                    continue;
                dives.RemoveAt(i);
                Player p;
                if (!Players.TryGetValue(dv.Owner, out p))
                    continue;
                foreach (var e in FoesInCircle(dv.Pos, RoyalDiveRadius, by: p.Id))
                {
                    HurtEnemy(e, RoyalDiveDamage * p.Stats.DmgMult * dv.Power, p.Id);
                    V2 away = (e.Pos - dv.Pos).IsZero ? RandDir() : (e.Pos - dv.Pos).Normalized();
                    RockBack(e, away * RoyalDiveKnock);
                    if (!Heavy(e))
                        e.Pos = ClampToArena(e.Pos + away * RoyalDiveKnock, e.Radius);
                }
                EraseEnemyBullets(dv.Pos, RoyalDiveRadius);
                AddZone(ZoneKind.HoneyPool, p, dv.Pos, dv.Mastered ? DivePoolMastered : DivePool, dv.Mastered ? DivePoolMasteredTime : DivePoolTime);
                CardFx(CardPart.DiveHit, p.Id, dv.Pos, new V2(RoyalDiveRadius, 0f), Kits.Get(ZoneKind.HoneyPool).Color, 1.6f, Sfx.RoyalDiveCrash);  // (CardMoves.cs)
            }
        }
    }
}
