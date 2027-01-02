using System;
using System.Collections.Generic;

namespace Arena
{
    /// Blood Totem, the Tank Hemomancer's 4th choice (`AbilityId.BloodTotem`, `AbilityDef.Fourth`: the lobby's 4th ability key;
    /// Heartgrip, Docs/BloodTotemRework.md). 6% of your max health raises a giant hand of blood with a heart in its grip at your
    /// cursor (up to 420 px away). For 14 s smaller hands come up out of the floor and hold every enemy within 180 px: they move at
    /// 40% speed, bosses at 70%. You keep up to 3 totems; a 4th bursts the oldest. Each enemy is held by one totem only (the
    /// nearest that reaches it), so totems don't stack. Mastered: the hands also drain 6 health a second from what they hold.
    /// Bloodroot (Rare card): 20% more reach and 3 s longer, a stack.
    ///
    /// Each totem is a `ZoneKind.BloodTotem` zone (replicated like any zone: Pos, Radius = its reach, T and Duration), so no
    /// snapshot field is needed. Who is held is worked out the same way on every screen from the zones and the enemies
    /// (`TotemGrips`): the host slows what it finds, the look (Game/HeartgripLook.cs) draws the hands on each.
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BloodTotemDef() => new AbilityDef
        {
            Id = AbilityId.BloodTotem, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (BloodTotem.cs)
            Name = "Blood Totem", Cooldown = BtCooldown, HealthCost = BtCost, Desc = "Raise a giant hand of blood at your cursor; smaller hands grab and slow every enemy near it. Up to 3 at once.",
            Capstone = "The hands also drain 6 health a second.",
            Bot = b => b.HaveTarget && b.TargetD < 300f && b.NearEnemies >= 2 && b.Me.Hp > b.Me.MaxHp * 0.4f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef BloodTotemCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BloodTotem, MaxStacks = 2, Name = "Bloodroot", Desc = "Blood Totem's hands reach 20% farther, and each totem stands 3 s longer",
            Apply = s => { s.BtReachMult += 0.2f; s.BtBonusTime += 3f; } };

        public const float BtCost = 0.06f, BtCooldown = 2f;
        public const float BtReach = 180f;          // how far from it its hands come up
        public const float BtLife = 14f;            // how long a totem stands
        public const float BtThrow = 420f;          // the farthest from you a totem can go
        public const int BtMax = 3;                 // totems you can have up at once
        public const float BtSlow = 0.6f, BtBossSlow = 0.3f;  // how much its hands slow an enemy, a boss
        public const float BtDrain = 6f, BtDrainTick = 0.5f;  // mastered: health a second the hands drain, dealt every half second
        public const float BtRise = 0.25f;          // it holds nobody before this (the look: the giant hand breaks out of the floor)

        /// One held: the totem zone and the enemy it holds.
        public struct TotemGrip
        {
            public Zone Totem;
            public Enemy Enemy;
            public float Dist;
        }

        readonly List<TotemGrip> totemGrips = new List<TotemGrip>();
        readonly List<Zone> totemScratch = new List<Zone>();

        /// A totem's reach for this player (Bloodroot: +20% a stack).
        public static float BtReachOf(Player p) => BtReach * p.Stats.BtReachMult;

        /// Has this totem risen far enough to grip? (Its age from the replicated T and Duration.)
        public static bool TotemUp(Zone z) => z.Duration - z.T >= BtRise;

        /// Who each totem holds, the same on every screen: everyone in reach, each by the nearest risen totem that reaches it.
        /// Fills `into` (cleared first): totem by totem, the nearest first.
        public void TotemGrips(List<TotemGrip> into)
        {
            into.Clear();
            totemScratch.Clear();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.BloodTotem && z.T > 0f && TotemUp(z))
                    totemScratch.Add(z);
            if (totemScratch.Count == 0)
                return;
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e))
                    continue;
                Zone best = null;
                float bd = float.MaxValue;
                foreach (var z in totemScratch)
                {
                    float d = e.Pos.DistanceTo(z.Pos);
                    if (d <= z.Radius + e.Radius * 0.5f && d < bd)
                    {
                        bd = d;
                        best = z;
                    }
                }
                if (best != null)
                    into.Add(new TotemGrip { Totem = best, Enemy = e, Dist = bd });
            }
            into.Sort((a, b) => a.Totem.Id != b.Totem.Id ? a.Totem.Id.CompareTo(b.Totem.Id)
                : a.Dist != b.Dist ? a.Dist.CompareTo(b.Dist) : a.Enemy.Id.CompareTo(b.Enemy.Id));
        }

        /// Host: Blood Totem cast (the health is paid by the ability's HealthCost).
        void CastBloodTotem(Player p, V2 target, float power, bool mastered)
        {
            V2 d = target - p.Pos;
            if (d.Length > BtThrow)
                d = d * (BtThrow / d.Length);
            V2 at = ClampToArena(p.Pos + d, 24f);
            Zone oldest = null;
            int mine = 0;
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.BloodTotem && z.Owner == p.Id)
                {
                    mine++;
                    if (oldest == null || z.Id < oldest.Id)
                        oldest = z;
                }
            var blood = Kits.Get(ZoneKind.BloodTotem).Color;
            if (mine >= BtMax && oldest != null)  // a 4th bursts the oldest
            {
                Zones.Remove(oldest.Id);
                BroadcastFx(FxKind.Boom, oldest.Pos, blood, 46f, 0.45f, Sfx.BloodTotemBurst);
            }
            var t = AddZone(ZoneKind.BloodTotem, p, at, BtReachOf(p), BtLife + p.Stats.BtBonusTime);
            t.Cap = mastered;
            t.TickT = BtDrainTick;
            BroadcastFx(FxKind.Ring, at, blood, 40f, 0.35f, Sfx.BloodTotemPlant);
        }

        /// Host, every tick: the hands slow what they hold (mastered: and drain it).
        void TickBloodTotems(float dt)
        {
            TotemGrips(totemGrips);
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.BloodTotem && z.Cap)
                    z.TickT -= dt;
            foreach (var g in totemGrips)
            {
                var e = g.Enemy;
                Slow(e, 0.3f, 1f - (e.Def.IsBoss ? BtBossSlow : BtSlow));
                if (g.Totem.Cap && g.Totem.TickT <= 0f)
                    HurtEnemy(e, BtDrain * BtDrainTick * g.Totem.DmgMult, g.Totem.Owner);
            }
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.BloodTotem && z.Cap && z.TickT <= 0f)
                    z.TickT += BtDrainTick;
        }
    }
}
