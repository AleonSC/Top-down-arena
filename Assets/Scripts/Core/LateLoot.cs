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
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Lich, MaxStacks = 3, Name = "Wailing Spirits",
                Desc = "Your kills raise the Lich's wailing spirits: they circle you (up to 3), and when you hit an enemy one dives at it (35). More stacks: +2 spirits",
                Apply = s => s.WailingSpirits += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Lich, Grants = AbilityId.BonePrison, Name = "Bone Prison",
                Desc = "New ability: raise the Lich's ring of bones round your cursor for 4 s. Enemies inside can only get out through the gap facing you, and the bones fire inward every 0.5 s (15)" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Lich, MaxStacks = 3, Name = "Grave Hands",
                Desc = "Your kills leave graves for 10 s. The next enemy to step on one is grabbed by dead hands: 20 damage and held in place for 1.5 s (bosses aren't held). +0.5 s per stack",
                Apply = s => s.GraveHands += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.StormHerald, MaxStacks = 3, Name = "Storm Orb",
                Desc = "A ball of the Herald's lightning drifts to the biggest crowd near you, zapping an enemy every 0.5 s (14). Your shots that pass through it arc to the 2 nearest enemies (10 each). More stacks: +7 zap damage and +1 arc",
                Apply = s => s.StormOrb += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.StormHerald, Grants = AbilityId.RodCage, Name = "Rod Cage",
                Desc = "New ability (3 charges): plant one of the Herald's lightning rods at your cursor for 12 s. Your rods arc to each other: enemies touching the lightning between them take 25 every 0.4 s" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.StormHerald, MaxStacks = 3, Name = "Calm Eye",
                Desc = "Stand still for 1 s and the eye of the storm settles on you: while you stay, lightning strikes an enemy within 260 px every 0.5 s (30). Moving breaks it. +15 damage per stack",
                Apply = s => s.CalmEye += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Devourer, MaxStacks = 3, Name = "Tunnel Worm",
                Desc = "A little lamprey of the Devourer's brood burrows after you. Every 4 s it tunnels to the nearest enemy and bursts up under it: 45 to everything there, tossing small enemies (stunned 0.5 s). It can't be hit underground. More stacks: every 3 s, then 2.5 s",
                Apply = s => s.TunnelWorm += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Devourer, Grants = AbilityId.Swallow, Name = "Swallow",
                Desc = "New ability: the Devourer's inhale. For 0.8 s you eat every enemy bullet in a cone ahead of you, then spit them all back as one bile ball (12 per bullet eaten, 30 to 360) that bursts on what it hits" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Devourer, MaxStacks = 3, Name = "Jaws",
                Desc = "Every 5th hit on the same enemy, the Devourer's jaws snap shut on it: 60 damage. A small enemy (120 health or less) is eaten whole, healing you 5. More stacks: every 4th hit, then every 3rd",
                Apply = s => s.Jaws += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Eclipse, MaxStacks = 3, Name = "Echo",
                Desc = "A little eclipse follows you. Every 12 s it casts its echoes of the other bosses in turn: the Colossus's stomp, the Lich's soul sweep, the Herald's strikes, the Singularity's pull. More stacks: every 10 s, then 8 s",
                Apply = s => s.Echo += 1 },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Eclipse, Grants = AbilityId.Totality, Name = "Totality",
                Desc = "New ability: the Eclipse's totality. For 4 s the dark falls round you: enemies lose track of you, and your hits deal 50% more" },
            new UpgradeDef { Rarity = Rarity.Legendary, Boss = EnemyType.Eclipse, MaxStacks = 3, Name = "Corona",
                Desc = "The Eclipse's ring of light circles you 70 px out: enemies in it burn (20 a second), and small enemy bullets that cross it burn away. More stacks: +10 a second and a ring 15 px wider",
                Apply = s => s.Corona += 1 },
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
            new AbilityDef
            {
                Id = AbilityId.BonePrison,
                Name = "Bone Prison", Icon = "boneprison", Cooldown = 14f,
                Desc = "A ring of bones at your cursor: enemies inside are held and stabbed.",
                Capstone = "Lasts 6 s, and the bones hit 50% harder.",
                Bot = b => b.HaveTarget && b.TargetD < BoneCastRange,
            },
            new AbilityDef
            {
                Id = AbilityId.RodCage,
                Name = "Rod Cage", Icon = "rodcage", Cooldown = 5f, ExtraCharges = 2,
                Desc = "Plant a lightning rod; your rods arc to each other, hurting what's between.",
                Capstone = "Rods also zap enemies within 80 px of them.",
                Bot = b => b.HaveTarget && b.TargetD < RodRange,
            },
            new AbilityDef
            {
                Id = AbilityId.Swallow,
                Name = "Swallow", Icon = "swallow", Cooldown = 14f,
                Desc = "Eat the enemy bullets ahead of you, then spit them back as one bile ball.",
                Capstone = "18 damage per bullet eaten.",
                Bot = b => b.BotDanger > 2f,
            },
            new AbilityDef
            {
                Id = AbilityId.Totality,
                Name = "Totality", Icon = "totality", Cooldown = 25f,
                Desc = "The dark falls round you: enemies lose you, and your hits deal +50%.",
                Capstone = "It lasts 6 s.",
                Bot = b => b.BotDanger > 2.5f || b.HaveTarget && b.TargetD < 300f,
            },
        };

        // --- Hooks ---------------------------------------------------------------------------

        /// Host, from TickMinions before the minions move: keep everyone's companions up, and the pending dodges.
        void TickLateLoot(float dt)
        {
            TickLateDodges(dt);
            TickSalutes(dt);  // DuelistLoot.cs
            TickWailCooldowns(dt);  // LichLoot.cs
            TickSwallows(dt);  // DevourerLoot.cs
            TickJaws();
            TickTotality();  // EclipseLoot.cs
            PruneOrbSplits();  // HeraldLoot.cs
            foreach (var p in Players.Values)
            {
                TickSentinels(p, dt);  // ColossusLoot.cs
                TickStormOrbs(p);  // HeraldLoot.cs
                TickCalmEye(p, dt);
                TickTunnelWorms(p);  // DevourerLoot.cs
                TickEchoes(p);  // EclipseLoot.cs
                TickCorona(p, dt);
            }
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
                case MinionKind.MaskedDouble:
                    MoveDouble(m, owner, dt);  // DuelistLoot.cs
                    return true;
                case MinionKind.WailingSpirit:
                    MoveSpirit(m, owner, dt, out gone);  // LichLoot.cs
                    return true;
                case MinionKind.StormOrb:
                    MoveStormOrb(m, owner, dt);  // HeraldLoot.cs
                    return true;
                case MinionKind.TunnelWorm:
                    MoveTunnelWorm(m, owner, dt);  // DevourerLoot.cs
                    return true;
                case MinionKind.BileBall:
                    gone = MoveBileBall(m, owner, dt);
                    return true;
                case MinionKind.Echo:
                    MoveEcho(m, owner, dt);  // EclipseLoot.cs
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
                case ZoneKind.CaveInPillar:
                    if (z.BlockHp <= 0f)
                        z.T = 0f;  // worn through: it crumbles
                    return true;
                case ZoneKind.BonePrison:
                    TickBonePrison(z, dt);  // LichLoot.cs
                    return true;
                case ZoneKind.Grave:
                    TickGraveHands(z);
                    return true;
                case ZoneKind.LightningRod:
                    TickRod(z, dt);  // HeraldLoot.cs
                    return true;
                case ZoneKind.CalmEye:
                    return true;  // kept on its player by TickCalmEye
                case ZoneKind.Swallow:
                    return true;  // kept on its player by TickSwallows (DevourerLoot.cs)
                case ZoneKind.Totality:
                    return true;  // on its player (EclipseLoot.cs)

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
                case ZoneKind.CaveInPillar:
                    BroadcastFx(FxKind.Boom, z.Pos, z.Def.Color, z.Radius + 10f, 0.35f, Sfx.None);
                    break;
            }
        }

        bool lateHurting;  // host: one of these cards' own hits is landing (so it doesn't set off LateLootHit again)

        /// HurtEnemy from one of these cards, without setting off the on-hit cards.
        void LateHurt(Enemy e, float dmg, int owner)
        {
            lateHurting = true;
            try { HurtEnemy(e, dmg, owner); }
            finally { lateHurting = false; }
        }

        /// Host, from HurtEnemy (a player's hit, before it lands): the on-hit cards. Field changes only: it can run
        /// inside any loop.
        void LateLootHit(Player p, Enemy e)
        {
            if (lateHurting)
                return;
            if (p.Stats.WailingSpirits > 0)
                SpiritOnHit(p, e);  // LichLoot.cs
            if (p.Stats.Jaws > 0)
                JawsOnHit(p, e);  // DevourerLoot.cs
        }

        /// Host, from HurtEnemy (a player's hit): what these cards multiply it by.
        float LateDamageMult(Player p) => TotalityHit(p);  // EclipseLoot.cs

        /// Host, from KillEffects (the death sweep): the on-kill cards.
        void LateLootKill(Player p, Enemy dead)
        {
            if (p.Stats.WailingSpirits > 0)
                RaiseSpirit(p, dead);  // LichLoot.cs
            if (p.Stats.GraveHands > 0)
                DigGrave(p, dead);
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
