using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Arcanist (Docs/Arcanist.md): telekinesis, runes and enchantments. One weapon, 1st ability and ultimate per role so far
    /// (WeaponDef.FillsGaps / AbilityDef.FillsGaps stand in for its other lobby places, like the Engineer's).
    ///   Kinetic Field (passive): enemy shots within FieldRadius of an Arcanist fly at FieldSlow speed (every game, ArcShotSpeed).
    ///   Tank: Orbit Shards (MinionKind.OrbitShard companions circle you cutting small shots; Fire flings one at the cursor and back;
    ///     Alt held: Shard Guard, they pull in tight and stop every blockable shot, you move slower), Kinetic Grasp (1st: lift the
    ///     biggest enemy near the cursor and hold it in front of you as a shield; press again, or wait, to throw it), Grand Sigil
    ///     (ultimate: a rune circle that binds and taunts enemies inside and freezes enemy shots at its rim; as it ends they fly
    ///     back out as spectral blades).
    ///   Healer: Glyph Stylus (two sets of orbiting glyphs, Harm and Mend, sent to stick to enemies or allies; Alt switches the set,
    ///     GlyphStylus.cs), Arcane Tether (1st: pull the ally nearest
    ///     your cursor to your side, untouchable on the way, healed), Sanctum Sigil (ultimate: a healing circle that follows you, six
    ///     runes on its rim each bursting on the first enemy that touches it).
    ///   DPS: Dancing Blades (MinionKind.DancingBlade companions hover behind you; Fire launches one to slash at the cursor, Alt recalls
    ///     them all; weapon 2 the Rift Orb, RiftOrb.cs; weapon 3 the Grimoire, Grimoire.cs), Telekinetic Crush (1st, a toggle on a meter: a grip at the cursor that
    ///     carries enemies; let go to slam or fling them; TelekineticCrush.cs), Runic Array (ultimate:
    ///     a rune rift opens behind you and pours spectral blades on its own, each curving in on an enemy near your cursor).
    public partial class Game
    {
        internal static readonly KitDef ArcanistKit = new KitDef
        {
            Id = Kit.Arcanist, Name = "Arcanist", Icon = "class_arcanist", HpMult = 0.9f, SpeedMult = 1f,
            Blurb = "A mage of telekinesis, runes and enchantments: shards and blades that fly at your will, enemies lifted and thrown, sigils on the floor. Kinetic Field: enemy shots slow down near you. One weapon, ability and ultimate per role for now. 90% health.",
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireArcanist(p, aim, muzzle, dmg, extra),
            Ability = (g, p, id, target) => g.ArcanistAbility(p, id, target),
            Tick = (g, dt) => g.TickArcanist(dt),
            TickEnemy = (g, e, dt) => { g.TickSigilBind(e, dt); g.TickDomainHold(e); g.TickRuin(e, dt); },  // (My Domain's stored hits: MyDomain.cs; Sigil of Ruin: SigilOfRuin.cs)
            OnKill = (g, e) => g.RuinOnKill(e),  // a Sigil of Ruin mark bursts on the ones around (SigilOfRuin.cs)
        };

        // --- Numbers ---
        public const float FieldRadius = 90f, FieldSlow = 0.75f;                     // Kinetic Field

        internal static readonly WeaponDef[] ArcanistWeapons =
        {
            OrbitShardsDef(),
            GlyphStylusDef(),
            DancingBladesDef(),
            RiftOrbDef(),
            GrimoireDef(),
        };

        /// Its abilities. Each entry is in its ability's own file, with its numbers and code.
        internal static readonly AbilityDef[] ArcanistAbilities =
        {
            KineticGraspDef(),
            GrandSigilDef(),
            ArcaneTetherDef(),
            PossessDef(),
            SanctumSigilDef(),
            TelekineticCrushDef(),
            SigilOfRuinDef(),
            PhaseStepDef(),
            RunicArrayDef(),
        };

        /// The Arcanist's own upgrade cards: Rare upgrades of its 1st abilities (RequiresAbility). Upgrades.All gathers every
        /// class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] ArcanistCards =
        {
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.KineticGrasp, MaxStacks = 2, Name = "Heavy Knot", Desc = "Kinetic Grasp's thrown knot hits 30% harder and bursts 25% wider",
                Apply = s => { s.GraspHitMult += 0.3f; s.GraspBurstMult += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ArcaneTether, MaxStacks = 2, Name = "Soul Anchor", Desc = "Arcane Tether reaches 25% farther and heals 40% more",
                Apply = s => { s.ArcTetherReach += 0.25f; s.ArcTetherHeal += 0.4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Possess, MaxStacks = 2, Name = "Deep Possession", Desc = "Possess lasts 1.5 s longer and its siphon heals 30% more",
                Apply = s => { s.PsBonusTime += 1.5f; s.PsSiphonMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.TelekineticCrush, MaxStacks = 2, Name = "Crushing Will", Desc = "Telekinetic Crush's grip is 20% wider and its slam hits 30% harder",
                Apply = s => { s.CrushGripMult += 0.2f; s.CrushSlamMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SigilOfRuin, MaxStacks = 2, Name = "Deep Mark", Desc = "Sigil of Ruin's mark lasts 2 s longer and its burst reaches 30% wider",
                Apply = s => { s.RuinBonusTime += 2f; s.RuinSplashMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.PhaseStep, MaxStacks = 2, Name = "Unstable Rune", Desc = "Phase Step's rune blows up 40% harder and 25% wider",
                Apply = s => { s.PhaseRuneMult += 0.4f; s.PhaseRuneWide += 0.25f; } },
        };

        // --- Firing ---------------------------------------------------------------------

        void FireArcanist(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            switch (w.Id)
            {
                case WeaponId.OrbitShards:
                    if (!p.ShardGuard)
                        for (int i = 0; i <= extra; i++)
                            SendArcane(p, MinionKind.OrbitShard, ShardReach);  // one a click, plus one per extra projectile
                    break;
                case WeaponId.GlyphStylus:
                    SendGlyph(p);  // one glyph a click (extra projectiles add glyphs to each set: GlyphStylus.cs)
                    break;
                case WeaponId.DancingBlades:
                    SendArcane(p, MinionKind.DancingBlade, BladeReach);
                    break;
                case WeaponId.RiftOrb:
                    FireRiftOrb(p, muzzle);  // RiftOrb.cs (extra projectiles: more orbs out at once)
                    break;
                case WeaponId.Grimoire:
                    FireGrimoire(p, aim, muzzle, dmg, extra);  // Grimoire.cs
                    break;
            }
        }

        /// A waiting shard or blade (the one most in front of you) goes out at your cursor.
        void SendArcane(Player p, MinionKind kind, float reach)
        {
            Minion pick = null;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == kind && m.Companion && !m.Sent && (pick == null || AngleTo(p.Pos, m.Pos, p.Aim) < AngleTo(p.Pos, pick.Pos, p.Aim)))
                    pick = m;
            if (pick == null)
                return;
            V2 at = ClampToArena(p.Pos + (p.AimAt - p.Pos).LimitLength(reach * PierceReach(p)), 10f);  // Piercing Rounds send it farther
            var e = kind == MinionKind.DancingBlade ? NearestEnemy(at, BladePick, by: p.Id) : null;
            shardHome.Remove(pick.Id);
            pick.Goal = at;
            pick.GoalEnemy = e != null ? e.Id : 0;
            pick.Sent = true;
            pick.Returning = false;
            pick.SentT = 0f;
            pick.Cd = 0f;
            ArcHits(pick).Clear();
            p.Run.ShotsFired++;
            if (kind == MinionKind.OrbitShard)
                BroadcastSound(Sfx.ShardFling);  // (SpellWeaponSoundBank.cs)
        }

        readonly Dictionary<int, HashSet<int>> arcHits = new Dictionary<int, HashSet<int>>();  // shard or blade -> enemies it cut on this leg

        HashSet<int> ArcHits(Minion m)
        {
            HashSet<int> set;
            if (!arcHits.TryGetValue(m.Id, out set))
                arcHits[m.Id] = set = new HashSet<int>();
            return set;
        }

        // --- The shards and blades (from TickMinions) --------------------------------------

        /// The i-th of a player's companions of `kind` (by id) and how many there are.
        void ArcSlot(Minion m, out int i, out int n)
        {
            i = 0;
            n = 0;
            foreach (var o in Minions.Values)
                if (o.Owner == m.Owner && o.Kind == m.Kind && o.Companion)
                {
                    n++;
                    if (o.Id < m.Id)
                        i++;
                }
        }

        /// Host, each tick for an Orbit Shard or Dancing Blade (instead of the usual moves).
        void MoveArcane(Minion m, Player owner, float dt)
        {
            bool blade = m.Kind == MinionKind.DancingBlade;
            int i, n;
            ArcSlot(m, out i, out n);
            V2 slot;
            if (blade)
                slot = owner.Pos + V2.FromAngle(owner.Aim + MathX.Pi + (i - (n - 1) / 2f) * 0.55f) * BladeHover;
            else
            {
                PrismRun lr;
                if (prisms.TryGetValue(owner.Id, out lr))
                {
                    MovePrismShard(m, owner, lr, i, n, dt);
                    return;
                }
                bool guard = owner.ShardGuard;
                m.Ang = arcClock * (guard ? OsGuardSpin : OsSpin) + MathX.Tau * i / Math.Max(1, n);
                slot = owner.Pos + V2.FromAngle(m.Ang) * (guard ? OsGuardOrbit : OsOrbit);
            }
            if (owner.Downed && m.Sent)
                m.Returning = true;
            if (!m.Sent)
            {
                m.Pos += (slot - m.Pos).LimitLength(1400f * dt);
                m.Aim = blade ? owner.Aim : m.Ang + MathX.Pi / 2f;
                m.Wind = 0f;
                if (!blade && !owner.Downed)
                    CutSmallBullets(m.Pos, ShardCut);  // an orbiting shard cuts small shots
                return;
            }
            m.SentT += dt;
            var hits = ArcHits(m);
            var w = owner.Weapon;
            float dmg = w.Damage * owner.Stats.DmgMult * HomingCost(owner);
            if (m.Returning && !blade)
            {
                MoveShardHome(m, slot, hits, dmg, owner, dt);
                return;
            }
            if (m.Returning)
            {
                V2 back = slot - m.Pos;
                float step = (blade ? BladeBack : ShardBack) * dt;
                m.Aim = back.Angle;
                m.Wind = 0.5f;
                if (back.Length <= step + 4f)
                {
                    m.Pos = slot;
                    m.Sent = m.Returning = false;
                    hits.Clear();
                    return;
                }
                m.Pos += back.Normalized() * step;
                ArcCut(m, owner, hits, blade ? dmg * BladePassMult : dmg, blade ? BladeSlashR * 0.6f : ShardHitR);
                return;
            }
            Enemy prey = null;
            if (blade && m.GoalEnemy != 0 && (!TryFoe(m.GoalEnemy, out prey) || !Targetable(prey)))
            {
                prey = null;
                m.GoalEnemy = 0;
            }
            if (blade && m.Cd > 0f)  // dancing on the spot (on its enemy, if it still has one)
            {
                if (prey != null)
                    m.Goal = prey.Pos;
                m.Pos += (m.Goal - m.Pos).LimitLength(BladeOut * dt);
                m.Wind = 1f;  // (its Aim stays the way it came in: the look's Crossing Cuts turn from it, BladeDanceAt)
                m.Cd -= dt;
                if (Math.Floor((m.Cd + dt) / BladeSlashEvery) != Math.Floor(m.Cd / BladeSlashEvery) || m.Cd <= 0f)
                    BladeSlash(m, owner, dmg);
                if (m.Cd <= 0f)
                {
                    m.Returning = true;
                    hits.Clear();
                }
                return;
            }
            V2 goal = prey != null ? prey.Pos : m.Goal;
            V2 to = goal - m.Pos;
            float speed = blade ? BladeOut : ShardOut;
            m.Aim = to.Angle;
            m.Wind = 0.5f;
            bool arrived = to.Length <= speed * dt + (prey != null ? prey.Radius : 2f) || m.SentT > 1.5f;
            m.Pos += to.LimitLength(speed * dt);
            ArcCut(m, owner, hits, blade ? dmg * BladePassMult : dmg, blade ? BladeSlashR * 0.6f : ShardHitR);
            if (!arrived)
                return;
            if (blade)
            {
                m.Cd = BladeSlashTime;  // start dancing: a slash every BladeSlashEvery, the last as it ends
                m.Goal = goal;
            }
            else
            {
                m.Returning = true;
                hits.Clear();  // the way back cuts everything again
            }
        }

        /// A shard or blade in flight cuts each enemy it passes once a leg (the weapon's hit: its mods ride it).
        void ArcCut(Minion m, Player owner, HashSet<int> hits, float dmg, float reach)
        {
            if (owner.Downed)
                return;
            V2 dir = V2.FromAngle(m.Aim);
            foreach (var e in AllFoes(by: owner.Id))
                if (!hits.Contains(e.Id) && e.Pos.CloserThan(m.Pos, e.Radius + reach))
                {
                    hits.Add(e.Id);
                    WeaponHurt(e, dmg, owner.Id);
                    ModHit(e, owner.Id, dmg, Defs.ArcaneShot, dir);
                    owner.Run.ShotsHit++;
                    BroadcastFx(FxKind.Spark, e.Pos, m.Def.Color, e.Radius + 8f, 0.2f, Sfx.None);
                }
        }

        // --- Alt: Shard Guard and the blades' recall (Msg.WeaponDash) ------------------------

        /// Your own game: the Orbit Shards' Alt is held (both edges go to the host); the Dancing Blades' is a tap.
        bool LocalArcanistAlt(Player me, bool pressed, bool released, V2 aimAt)
        {
            byte kind;
            if (me.Weapon.Id == WeaponId.OrbitShards)
            {
                if (!pressed && !released)
                    return true;
                kind = pressed ? WeaponAlt.ShardOn : WeaponAlt.ShardOff;
            }
            else if (me.Weapon.Id == WeaponId.DancingBlades || me.Weapon.Id == WeaponId.GlyphStylus || me.Weapon.Id == WeaponId.RiftOrb || me.Weapon.Id == WeaponId.Grimoire)
            {
                if (!pressed)
                    return true;
                kind = me.Weapon.Id == WeaponId.GlyphStylus ? WeaponAlt.GlyphSwap : me.Weapon.Id == WeaponId.RiftOrb ? WeaponAlt.RiftCollapse
                    : me.Weapon.Id == WeaponId.Grimoire ? WeaponAlt.GrimoireHold : WeaponAlt.BladeRecall;
            }
            else
                return false;
            if (IsHost)
                HostWeaponDash(MyId, kind, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(kind);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// From HostWeaponDash: the Arcanist's kinds.
        bool HostArcanistDash(Player p, int kind)
        {
            if (kind == WeaponAlt.ShardOn || kind == WeaponAlt.ShardOff)
            {
                bool was = p.ShardGuard;
                p.ShardGuard = kind == WeaponAlt.ShardOn && p.Weapon.Id == WeaponId.OrbitShards && !p.Downed && !prisms.ContainsKey(p.Id);
                if (p.ShardGuard && !was)
                    guardSince[p.Id] = arcClock;  // (its ring and sound wait for ShardTap: a tap is a lance, TickArcanist)
                if (was && !p.ShardGuard)
                {
                    float since;
                    bool tap = guardSince.TryGetValue(p.Id, out since) && arcClock - since < ShardTap;
                    guardSince.Remove(p.Id);
                    Refract(p);
                    if (tap)
                        CastPrism(p);
                }
                return true;
            }
            if (kind == WeaponAlt.RiftCollapse)
            {
                if (p.Weapon.Id == WeaponId.RiftOrb && !p.Downed)
                    CollapseRifts(p);  // RiftOrb.cs
                return true;
            }
            if (kind == WeaponAlt.GrimoireHold)
            {
                if (p.Weapon.Id == WeaponId.Grimoire)
                    ToggleGrimoireHold(p);  // Grimoire.cs
                return true;
            }
            if (kind == WeaponAlt.GlyphSwap)
            {
                SwapGlyphs(p);  // GlyphStylus.cs
                return true;
            }
            if (kind == WeaponAlt.BladeRecall)
            {
                bool any = false;
                foreach (var m in Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.DancingBlade && m.Sent && !m.Returning)
                    {
                        m.Returning = true;
                        m.Cd = 0f;
                        ArcHits(m).Clear();
                        any = true;
                    }
                if (any)
                    BroadcastSound(Sfx.DancingBladeCross);
                return true;
            }
            return false;
        }

        // --- Refract and Prism Lance (Alt let go) ------------------------------------------------

        static float SegDistance(V2 p, V2 a, V2 b)
        {
            V2 ab = b - a;
            float len = ab.LengthSq;
            float t = len > 0f ? Math.Max(0f, Math.Min(1f, ((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y) / len)) : 0f;
            return (p - (a + ab * t)).Length;
        }

        // --- Abilities ----------------------------------------------------------------------

        bool ArcanistAbility(Player p, AbilityId id, V2 target)
        {
            switch (id)
            {
                case AbilityId.KineticGrasp:
                    CastGrasp(p, target);  // KineticGrasp.cs
                    return true;
                case AbilityId.GrandSigil:
                    CastGrandSigil(p);  // GrandSigil.cs
                    return true;
                case AbilityId.ArcaneTether:
                    CastTether(p, target);  // ArcaneTether.cs
                    return true;
                case AbilityId.Possess:
                    CastPossess(p, target);  // Possess.cs
                    return true;
                case AbilityId.SanctumSigil:
                    CastSanctumSigil(p);  // SanctumSigil.cs
                    return true;
                case AbilityId.SigilOfRuin:
                    CastRuin(p, target);  // SigilOfRuin.cs
                    return true;
                case AbilityId.PhaseStep:
                    CastPhaseStep(p, target);  // PhaseStep.cs (target: where you landed)
                    return true;
                case AbilityId.TelekineticCrush:
                    OpenCrush(p, target);  // TelekineticCrush.cs: a toggle on a meter
                    return true;
                case AbilityId.RunicArray:
                    CastRunicArray(p);  // RunicArray.cs
                    return true;
            }
            return false;
        }

        readonly List<int> graspCut = new List<int>();

        // Kinetic Field and the sigil's rim, on every game (MoveBullets)

        readonly List<Zone> arcSigils = new List<Zone>(), arcDomains = new List<Zone>();
        readonly List<Player> arcFields = new List<Player>();

        void PrepareArcBullets()
        {
            arcSigils.Clear();
            arcDomains.Clear();
            arcFields.Clear();
            PrepareBubbles();  // (MoveSwaps.cs)
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.GrandSigil)
                    arcSigils.Add(z);
                else if (z.Kind == ZoneKind.MyDomain)
                    arcDomains.Add(z);  // My Domain (MyDomain.cs)
            foreach (var p in Players.Values)
                if (p.Kit == Kit.Arcanist && !p.Downed)
                    arcFields.Add(p);
        }

        /// An enemy shot's speed share here: 0 frozen on a Grand Sigil's rim or in My Domain, FieldSlow near an Arcanist (Kinetic
        /// Field), else 1.
        float ArcShotSpeed(Bullet b)
        {
            if ((arcSigils.Count == 0 && arcFields.Count == 0 && arcDomains.Count == 0) || !Defs.IsEnemyShot(b.Kind))
                return 1f;
            foreach (var z in arcDomains)
                if (InDomain(z, b.Pos))
                    return 0f;
            foreach (var z in arcSigils)
                if (OnSigilRim(z, b.Pos))
                    return 0f;
            foreach (var p in arcFields)
                if (b.Pos.CloserThan(p.Pos, FieldRadius))
                    return FieldSlow;
            return 1f;
        }

        // --- Host, every tick ------------------------------------------------------------------

        float arcClock;

        void TickArcanist(float dt)
        {
            arcClock += dt;
            TickPhaseRunes(dt);  // Phase Step's runes (PhaseStep.cs)
            TickGrimoire(dt);  // a Nova's later rings (Grimoire.cs)
            foreach (var p in Players.Values)
            {
                if (p.ArrayT > 0f)
                    p.ArrayT = Math.Max(0f, p.ArrayT - dt);
                TickArray(p, dt);
                if (p.ShardGuard && (p.Weapon.Id != WeaponId.OrbitShards || p.Downed || p.StunT > 0f))
                {
                    p.ShardGuard = false;
                    p.ShardCaught = 0;  // (knocked out of it: the caught shots are lost)
                    guardSince.Remove(p.Id);
                }
                if (p.ShardGuard)
                {
                    float since;
                    if (guardSince.TryGetValue(p.Id, out since) && since >= 0f && arcClock - since >= ShardTap)
                    {
                        guardSince[p.Id] = -1f;  // held: it's a guard (its ring and sound now)
                        BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(MinionKind.OrbitShard).Color, ShardGuardR, 0.25f, Sfx.SpellArcane);
                    }
                    graspCut.Clear();
                    foreach (var b in Bullets.Values)  // Shard Guard: every blockable shot that reaches the ring stops (Refract keeps up to RefractMax)
                        if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.CloserThan(p.Pos, ShardGuardR + b.Radius))
                            graspCut.Add(b.Id);
                    foreach (int id in graspCut)
                        KillBullet(id);
                    p.ShardCaught = Math.Min(RefractMax, p.ShardCaught + graspCut.Count);
                }
                else if (p.ShardCaught > 0 && p.Weapon.Id != WeaponId.OrbitShards)
                    p.ShardCaught = 0;
                TickPrism(p, dt);
                TickGlyphs(p, dt);  // GlyphStylus.cs
            }
            TickGrasps(dt);
            TickCrush(dt);  // TelekineticCrush.cs
            TickTethers(dt);  // ArcaneTether.cs
            foreach (var z in Zones.Values)
                switch (z.Kind)
                {
                    case ZoneKind.GrandSigil:
                        TickGrandSigil(z);
                        break;
                    case ZoneKind.SanctumSigil:
                        TickSanctumRunes(z);
                        break;
                    case ZoneKind.RiftOrb:
                        TickRiftOrb(z, dt);  // RiftOrb.cs
                        break;
                }
        }

        /// TickZones: an Arcanist zone has just ended.
        void ArcZoneEnds(Zone z)
        {
            if (z.Kind == ZoneKind.GrandSigil)
                ReleaseSigil(z);
            else if (z.Kind == ZoneKind.MyDomain)
                EndDomain(z);  // MyDomain.cs
            else if (z.Kind == ZoneKind.RiftOrb && !z.Quiet)
                CollapseRift(z, RiftFizzle);  // its time ran out: a weaker collapse (RiftOrb.cs)
        }

        // --- Network: the player's Arcanist fields (SyncPlayer) ---------------------------------

        void SyncArcanist(NetSync s, Player p)
        {
            int held = p.KgHeld.Count;  // Kinetic Grasp's knot: what it holds, and whether it's in flight
            s.Byte(ref held);
            if (s.Reading)
                while (p.KgHeld.Count > held)
                    p.KgHeld.RemoveAt(p.KgHeld.Count - 1);
            for (int k = 0; k < held; k++)
            {
                int id = k < p.KgHeld.Count ? p.KgHeld[k] : 0;
                s.Int(ref id);
                if (k < p.KgHeld.Count)
                    p.KgHeld[k] = id;
                else
                    p.KgHeld.Add(id);
            }
            s.Bool(ref p.KgThrown);
            s.Bool(ref p.ShardGuard);
            s.Byte(ref p.ShardCaught);  // Refract: the shots the guard holds (the look rides them round its ring)
            s.Float(ref p.ArrayT);
            s.Bool(ref p.CrushOn);  // Telekinetic Crush (TelekineticCrush.cs)
            s.Float(ref p.CrushMeter);
        }
    }
}
