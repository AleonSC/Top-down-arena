using System;
using System.Collections.Generic;

namespace Arena
{
    /// The legendaries of the last six bosses (Docs/BossLegendaries.md): each one of that boss's own moves switched to
    /// your side, like the Warden's (Stun.cs), the Hive Queen's (QueenLoot.cs) and the Twin Reapers' (ReaperLoot.cs).
    /// This file holds their cards, their abilities and the hooks the rest of the game calls (one line each); the moves
    /// themselves are in each boss's loot file: ColossusLoot.cs, ...
    public partial class Game
    {
        /// The cards, in Campaign order, three a boss. (Upgrades.All appends them.)
        internal static readonly UpgradeDef[] LateBossCards =
        {
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Colossus, MaxStacks = 3, Name = "Stone Sentinel",
                Desc = "A small quarry golem walks behind you and blocks bullets. Every 8 s it stomps: a ring that hurts (35), shoves enemies back and wipes enemy bullets in it. More stacks: stomps every 6 s, then 5 s, and a wider ring",
                Apply = s => s.Sentinel += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Colossus, Grants = AbilityId.MeteorCall, Name = "Meteor Call",
                Desc = "New ability: call down three of the Colossus's meteors at your cursor, one after another. Each crushes what's under it (70) and leaves a cave-in pillar that blocks enemy bullets for 6 s" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Colossus, MaxStacks = 3, Name = "Fault Line",
                Desc = "Your dodge cracks the floor along its path. Half a second later the crack erupts: 40 damage to every enemy on it and a short stun. +20 damage per stack",
                Apply = s => s.FaultLine += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Duelist, MaxStacks = 3, Name = "Masquerade",
                Desc = "Your dodge leaves a masked double where you started for 3 s: enemies near it go for it instead of you, and it throws blades at them (12 every 0.4 s). More stacks: one more double at a time, and +1 s",
                Apply = s => s.Masquerade += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Duelist, Grants = AbilityId.Salute, Name = "Salute",
                Desc = "New ability: the Duelist's salute strike. Dash through the enemy under your cursor (untouchable): 150 to it and 40 to everything you pass" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Duelist, MaxStacks = 3, Name = "Hanging Blades",
                Desc = "Your dodge leaves a blade hanging where it started. 1.2 s later it fires out both ways across your path, cutting through everything (30 each). +15 damage per stack",
                Apply = s => s.HangingBlades += 1 },
        };

        /// Their abilities (2nd, 3rd or 4th keys only). (Upgrades.Abilities gathers them.)
        internal static readonly AbilityDef[] LateBossAbilities =
        {
            new AbilityDef
            {
                Id = AbilityId.MeteorCall,
                Name = "Meteor Call", Icon = "meteorcall", Cooldown = 16f,
                Desc = "Three meteors at your cursor; each leaves a pillar that blocks bullets.",
                Capstone = "Five meteors.",
                Bot = b => b.HaveTarget && b.TargetD < MeteorCallRange,
            },
            new AbilityDef
            {
                Id = AbilityId.Salute,
                Name = "Salute", Icon = "salute", Cooldown = 10f,
                Desc = "Dash through the enemy under your cursor, cutting it (150) and all you pass.",
                Capstone = "+50% damage, and half the cooldown back when it kills.",
                Bot = b => b.HaveTarget && b.TargetD > 80f && b.TargetD < SaluteRange,
            },
        };

        // --- Hooks ---------------------------------------------------------------------------

        /// Host, from TickMinions before the minions move: keep everyone's companions up, and the pending dodges.
        void TickLateLoot(float dt)
        {
            TickLateDodges(dt);
            TickSalutes(dt);  // DuelistLoot.cs
            foreach (var p in Players.Values)
                TickSentinels(p, dt);  // ColossusLoot.cs
        }

        /// Host, from the minion loop: moves a minion of these cards. True when it was one (`gone`: remove it).
        bool MoveLateMinion(Minion m, Player owner, float dt, out bool gone)
        {
            gone = false;
            switch (m.Kind)
            {
                case MinionKind.StoneSentinel:
                    MoveSentinel(m, owner, dt);  // ColossusLoot.cs
                    return true;
                case MinionKind.MaskDouble:
                    MoveDouble(m, owner, dt);  // DuelistLoot.cs
                    return true;
            }
            return false;
        }

        /// Host, from TickZones: ticks a zone of these cards. True when it was one (the shared zone code skips it).
        bool TickLateZone(Zone z, float dt)
        {
            switch (z.Kind)
            {
                case ZoneKind.MeteorCall:
                case ZoneKind.FaultLine:
                case ZoneKind.HangingBlade:
                    return true;  // nothing to do until it ends
                case ZoneKind.CaveIn:
                    if (z.BlockHp <= 0f)
                        z.T = 0f;  // worn through: it crumbles
                    return true;
            }
            return false;
        }

        /// Host, from TickZones as a zone runs out.
        void LateZoneEnds(Zone z)
        {
            switch (z.Kind)
            {
                case ZoneKind.MeteorCall:
                    MeteorLands(z);  // ColossusLoot.cs
                    break;
                case ZoneKind.FaultLine:
                    FaultErupts(z);
                    break;
                case ZoneKind.HangingBlade:
                    BladeFires(z);  // DuelistLoot.cs
                    break;
                case ZoneKind.CaveIn:
                    BroadcastFx(FxKind.Boom, z.Pos, z.Def.Color, z.Radius + 10f, 0.35f, Sfx.None);
                    break;
            }
        }

        // --- Dodges --------------------------------------------------------------------------

        public const float LateDodgeSettle = DodgeTime + 0.06f;  // a dodge's way is read from where you are this long after it

        class LateDodge
        {
            public int Owner;
            public V2 From;
            public float T;
        }

        readonly List<LateDodge> lateDodges = new List<LateDodge>();

        /// Host, from LocalDodge (its own player) and OnDodge (a client's): a dodge started at `from`. Its end is read
        /// once it has run (TickLateDodges), as the host only sees where the player gets to.
        void LateLootDodge(Player p, V2 from)
        {
            if (p.Stats.FaultLine <= 0 && p.Stats.Masquerade <= 0 && p.Stats.HangingBlades <= 0)
                return;
            lateDodges.Add(new LateDodge { Owner = p.Id, From = from, T = LateDodgeSettle });
        }

        void TickLateDodges(float dt)
        {
            for (int i = lateDodges.Count - 1; i >= 0; i--)
            {
                var d = lateDodges[i];
                d.T -= dt;
                if (d.T > 0f)
                    continue;
                lateDodges.RemoveAt(i);
                Player p;
                if (!Players.TryGetValue(d.Owner, out p))
                    continue;
                V2 way = p.Pos - d.From;
                if (way.Length < 30f)  // it barely moved (a wall, a stun): the dodge's usual way, back from the aim
                    way = -V2.FromAngle(p.Aim) * DodgeDist;
                DodgeRan(p, d.From, way);
            }
        }

        /// A dodge has run from `from` along `way`.
        void DodgeRan(Player p, V2 from, V2 way)
        {
            if (p.Stats.FaultLine > 0)
                CrackFault(p, from, way);  // ColossusLoot.cs
            if (p.Stats.Masquerade > 0)
                LeaveDouble(p, from);  // DuelistLoot.cs
            if (p.Stats.HangingBlades > 0)
                HangBlade(p, from, way);
        }
    }
}
