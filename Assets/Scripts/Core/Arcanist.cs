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
        public const float OsOrbit = 44f, OsGuardOrbit = 30f, OsSpin = 2.6f, OsGuardSpin = 6f, ShardCut = 11f;
        public const float ShardOut = 800f, ShardBack = 900f, ShardReach = 360f, ShardHitR = 12f;
        public const float ShardGuardSlow = 0.55f, ShardGuardR = 46f;                // Shard Guard: your speed; the ring that stops shots
        public const float ShardTap = 0.2f;                                          // Alt let go sooner than this: a tap (Prism Lance), not a guard
        public const int RefractMax = 12;                                            // Refract: shots the guard holds, fired back when Alt is let go
        public const float RefractDmg = 10f;
        public const float PrismForm = 0.18f, PrismDrive = 0.3f, PrismHold = 0.12f;  // Prism Lance: forming, driving out, a beat at the end
        public const float PrismReach = 300f, PrismDmg = 30f, PrismCd = 5f, PrismBase = 36f, PrismGap = 16f, PrismHitR = 14f;
        public const float BladeOut = 950f, BladeBack = 1000f, BladeReach = 380f, BladeHover = 30f, BladeSlashR = 42f;
        public const float BladeSlashTime = 1f, BladeSlashEvery = 0.25f, BladePassMult = 0.5f, BladePick = 70f;
        // (Glyph Stylus's numbers: GlyphStylus.cs)
        // (Telekinetic Crush's numbers: TelekineticCrush.cs)

        internal static readonly WeaponDef[] ArcanistWeapons =
        {
            new WeaponDef { Id = WeaponId.OrbitShards, BotAlt = OrbitShardsBotAlt, BotAltHold = true, Range = (g, p, w, x) => ShardReach * PierceReach(p), Kit = Kit.Arcanist, FillsGaps = true, Role = Role.Tank, Choice = 0, Speed = ShardOut, Life = ShardReach / ShardOut,
                Damage = 18f, FireInterval = 0.3f, BotRange = 260f, Companion = MinionKind.OrbitShard, CompanionCount = 4, Name = "Orbit Shards", Sound = Sfx.ShardFling,
                Desc = "Primary Fire: Fling one of four orbiting shards that cuts everything it passes, out and back.\n\nAlternative Fire: Hold to pull the shards in tight and catch every bullet, but you move slower; let go to fire the caught bullets back. Tap to drive the shards forward as one piercing lance.",
                ExtraDesc = "+1 shard, and one more flung with each click" },
            new WeaponDef { Id = WeaponId.GlyphStylus, Range = (g, p, w, x) => GlyphReach, Kit = Kit.Arcanist, FillsGaps = true, Role = Role.Healer, Choice = 0,
                Speed = GlyphSpeed, Life = GlyphReach / GlyphSpeed, Damage = 6f,  // Damage: a Harm glyph's burn each second (GlyphStylus.cs)
                FireInterval = 0.22f, BotRange = 380f, Companion = MinionKind.Glyph, CompanionCount = GlyphSet, Name = "Glyph Stylus", Sound = Sfx.GlyphScribe,
                Desc = "Primary Fire: Send one of the glyphs circling you at your cursor. Harm glyphs stick to an enemy and burn it, then seal in a burst; Mend glyphs stick to an ally and heal them.\n\nAlternative Fire: Switch between the Harm and Mend glyphs. Each set has its own five glyphs and only reloads while it is put away.",
                ExtraDesc = "+1 glyph in each set" },
            new WeaponDef { Id = WeaponId.DancingBlades, BotAlt = DancingBladesBotAlt, Range = (g, p, w, x) => BladeReach * PierceReach(p), Kit = Kit.Arcanist, FillsGaps = true, Role = Role.Dps, Choice = 0, Speed = BladeOut, Life = BladeReach / BladeOut,
                Damage = 10f, FireInterval = 0.3f, BotRange = 300f, Companion = MinionKind.DancingBlade, CompanionCount = 3, Name = "Dancing Blades", Sound = Sfx.DancingBladeCut,
                Desc = "Primary Fire: Launch a floating sword that cuts, dances on the enemy, then returns.\n\nAlternative Fire: Call every sword home at once, cutting on the way.",
                ExtraDesc = "+1 blade" },
            new WeaponDef { Id = WeaponId.RiftOrb, BotAlt = RiftOrbBotAlt, Range = (g, p, w, x) => RiftReach * PierceReach(p), Kit = Kit.Arcanist, Role = Role.Dps, Choice = 1, Speed = RiftFly, Life = RiftReach / RiftFly,
                Damage = 20f, FireInterval = 0.8f, BotRange = 320f, Name = "Rift Orb", Sound = Sfx.RiftOrbLob,  // Damage: the well's grind each second (RiftOrb.cs)
                Desc = "Primary Fire: Lob an orb that opens a rift where it lands, pulling enemies in and grinding them for 4 s. Two can be out at once.\n\nAlternative Fire: Collapse every orb at once, harder for each enemy caught inside.",
                ExtraDesc = "+1 orb out at once, and every orb 20% stronger" },
            new WeaponDef { Id = WeaponId.Grimoire, BotAlt = GrimoireBotAlt, Range = (g, p, w, x) => GrBoltSpeed * GrBoltLife, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 2, Speed = GrBoltSpeed, Life = GrBoltLife,
                Damage = 40f, FireInterval = 0.25f, BotRange = 360f, Companion = MinionKind.Grimoire, CompanionCount = 1, Name = "Grimoire", Sound = Sfx.GrimoireBolt,  // Damage: the Bolt page (Grimoire.cs)
                Desc = "Primary Fire: Cast the open page of your spellbook, then turn to the next: a piercing Bolt, a Chain arc that jumps between enemies, then a Nova round you.\n\nAlternative Fire: Hold the open page so every cast repeats it, at 60% damage; again to let go.",
                ExtraDesc = "Bolt +1 bolt, Chain +1 jump, Nova +1 ring" },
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

        class HomeRun { public V2 From; public float Side, T, Dur; }
        readonly Dictionary<int, HomeRun> shardHome = new Dictionary<int, HomeRun>();  // host: a shard on its curved way home

        public const float ShardCurve = 70f, ShardCurveShare = 0.35f;  // the way home bows out sideways this far (at most this share of the trip)

        /// A shard flying home: a boomerang curve from where it turned to its place in the orbit (which moves with you), slow at the turn
        /// and the catch, bowing out to one side (alternate shards the other way). It cuts what it passes, as on the way out.
        void MoveShardHome(Minion m, V2 slot, HashSet<int> hits, float dmg, Player owner, float dt)
        {
            HomeRun run;
            if (!shardHome.TryGetValue(m.Id, out run))
            {
                float d = (slot - m.Pos).Length;
                shardHome[m.Id] = run = new HomeRun
                {
                    From = m.Pos,
                    Dur = Math.Max(0.18f, Math.Min(0.6f, d / ShardBack * 1.25f)),
                    Side = (m.Id % 2 == 0 ? 1f : -1f) * Math.Min(ShardCurve, d * ShardCurveShare),
                };
            }
            run.T += dt;
            float u = Math.Min(1f, run.T / run.Dur);
            V2 was = m.Pos;
            m.Pos = ShardHomeAt(run.From, slot, run.Side, u);
            m.Wind = 0.5f;
            if ((m.Pos - was).LengthSq > 0.01f)
                m.Aim = (m.Pos - was).Angle;
            if (u >= 1f)
            {
                shardHome.Remove(m.Id);
                m.Pos = slot;
                m.Sent = m.Returning = false;
                hits.Clear();
                return;
            }
            ArcCut(m, owner, hits, dmg, ShardHitR);
        }

        /// Where a shard is `u` (0..1) along its curved way home from `from` to `to`, bowed `side` px to its left.
        public static V2 ShardHomeAt(V2 from, V2 to, float side, float u)
        {
            float e = (1f - (float)Math.Cos(Math.PI * u)) * 0.5f;
            V2 d = to - from;
            float len = d.Length;
            V2 perp = len > 0.01f ? new V2(-d.Y, d.X) / len : new V2(0f, 0f);
            V2 c = (from + to) * 0.5f + perp * side * 2f;  // (a quadratic's middle reaches half its control's offset: `side` at the peak)
            return from * ((1f - e) * (1f - e)) + c * (2f * e * (1f - e)) + to * (e * e);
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

        /// A dancing blade's slash: everything within BladeSlashR.
        void BladeSlash(Minion m, Player owner, float dmg)
        {
            if (owner.Downed)
                return;
            bool any = false;
            foreach (var e in FoesInCircle(m.Pos, BladeSlashR, by: owner.Id))
            {
                WeaponHurt(e, dmg, owner.Id);
                ModHit(e, owner.Id, dmg, Defs.ArcaneShot, (e.Pos - m.Pos).Normalized());
                any = true;
            }
            if (any)
                owner.Run.ShotsHit++;
            BroadcastFx(FxKind.Spark, m.Pos, m.Def.Color, BladeSlashR * 0.5f, 0.18f, any ? Sfx.DancingBladeCut : Sfx.None);  // the cut itself is the look's
        }

        /// The Dancing Blades' dance, Crossing Cuts (drawn by ArcanistLook.cs DrawArcBlade; the host only times the slashes): where a
        /// blade is `u` (0..1) into its dance round `at`, having come in heading `d0`, and which way it points. Five curved cuts through
        /// the middle, each turned BladeCutTurn from the last: the arrival's at u = 0, then one on each slash tick (u = 0.25 ... 1). Each
        /// ends on the rim (BladeSlashR), where the blade flips round for the next; through the middle it goes about as fast as it flew in.
        public static V2 BladeDanceAt(V2 at, float d0, float u, out float heading)
        {
            float w = u * 4f;
            int k = (int)Math.Floor(w + 0.5f);
            float s = w - k + 0.5f;  // 0..1 along cut k, its middle on the tick
            V2 pos = BladeCut(at, d0, k, BladeEase(s), out heading);
            const float flip = 0.18f;  // the flip at each end of a cut, as a share of it on either side
            if (s < flip || s > 1f - flip)
            {
                int j = s < flip ? k : k + 1;  // the cut it flips into
                float x = s < flip ? 0.5f + s / (2f * flip) : (s - (1f - flip)) / (2f * flip), hOut, hIn;
                BladeCut(at, d0, j - 1, 1f, out hOut);
                BladeCut(at, d0, j, 0f, out hIn);
                heading = hOut + MathX.WrapPi(hIn - hOut) * x * x * (3f - 2f * x);
            }
            return pos;
        }

        public const float BladeCutTurn = MathX.Pi - 0.55f;  // ~148°: four cuts draw a star

        /// Cut k of the dance at `e` (0..1) along it: a curve from the rim through `at` to the rim a turn on, heading d0 + k * BladeCutTurn in the middle.
        static V2 BladeCut(V2 at, float d0, int k, float e, out float heading)
        {
            float a0 = d0 - MathX.Pi / 2f - BladeCutTurn / 2f + k * BladeCutTurn;
            V2 s = at + V2.FromAngle(a0) * BladeSlashR, end = at + V2.FromAngle(a0 + BladeCutTurn) * BladeSlashR;
            V2 c = at * 2f - (s + end) * 0.5f;  // so the middle of the curve is `at`
            heading = ((c - s) * (2f * (1f - e)) + (end - c) * (2f * e)).Angle;
            return s * ((1f - e) * (1f - e)) + c * (2f * e * (1f - e)) + end * (e * e);
        }

        static float BladeEase(float s) => s < 0.5f ? 4f * s * s * s : 1f - (float)Math.Pow(2f - 2f * s, 3) / 2f;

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

        /// WeaponDef.BotAlt: Shard Guard held while a spray of small shots comes in (it stops them), let go once it thins
        /// out or after a few seconds, which sends what it caught back out as Refract's blades.
        static bool OrbitShardsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.botAltWas)
                return g.botAltHoldT < 2.5f && v.Incoming >= 1;
            return !late && g.Tap(v.Incoming >= 2, 1f);  // (2: spread-out enemies seldom line up 3 shots at once, EnemySpacing.cs)
        }

        /// WeaponDef.BotAlt: call the blades home when things turn dangerous and they're all out (the host's blades; a
        /// guest's game doesn't know which are out, so it leaves them to come back on their own).
        static bool DancingBladesBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || g.BotDanger < 2f)
                return false;
            int home = 0, outward = 0;
            foreach (var m in g.Minions.Values)
                if (m.Owner == v.Me.Id && m.Kind == MinionKind.DancingBlade)
                {
                    if (m.Sent && !m.Returning) outward++;
                    else if (!m.Sent) home++;
                }
            return g.Tap(outward > 0 && home == 0, 2f);
        }

        // --- Refract and Prism Lance (Alt let go) ------------------------------------------------

        readonly Dictionary<int, float> guardSince = new Dictionary<int, float>();  // host: when Alt went down (-1 once held past ShardTap)
        readonly Dictionary<int, float> prismReady = new Dictionary<int, float>();  // host: arcClock when a player's next lance is ready

        class PrismRun { public float T; public V2 Origin, Dir; public readonly HashSet<int> Hits = new HashSet<int>(); }
        readonly Dictionary<int, PrismRun> prisms = new Dictionary<int, PrismRun>();

        /// Refract: the shots Shard Guard caught fly back out from its ring as spectral blades, each curving in on one of the
        /// three enemies nearest you in turn (Runic Array's homing, SteerArrayBlade); with no enemy near they fly out round your aim.
        void Refract(Player p)
        {
            int n = p.ShardCaught;
            p.ShardCaught = 0;
            if (n <= 0 || p.Downed)
                return;
            arrayMarks.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.CloserThan(p.Pos, 520f + e.Radius))
                    arrayMarks.Add(e);
            arrayMarks.Sort((x, y) => x.Pos.DistanceTo(p.Pos).CompareTo(y.Pos.DistanceTo(p.Pos)));
            int marks = Math.Min(3, arrayMarks.Count);
            float dmg = RefractDmg * p.Stats.DmgMult;
            for (int k = 0; k < n; k++)
            {
                float a = RefractAngle(arcClock, k, n);
                V2 from = p.Pos + V2.FromAngle(a) * ShardGuardR;
                if (marks == 0)
                {
                    SpawnBullet(Defs.SpectralBlade, from, V2.FromAngle(p.Aim + (k - (n - 1) / 2f) * 0.12f) * ArrayTop, 0f, ArrayShotLife * 0.6f, dmg, p.Id);
                    continue;
                }
                var b = SpawnBullet(Defs.SpectralBlade, from, V2.FromAngle(a) * ArrayLaunch, 0f, ArrayShotLife, dmg, p.Id);
                b.HomeOn = arrayMarks[k % marks].Id;
                b.Homing = 0f;
                b.ArrayBlade = true;
                b.Pulled = true;  // the host sends its course
            }
            BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(MinionKind.OrbitShard).Color, ShardGuardR + 30f, 0.3f, Sfx.SpellArcane);
        }

        /// Where the k-th of n caught shots rides on Shard Guard's ring (the look draws them here too; `clock` any running time).
        public static float RefractAngle(float clock, int k, int n) => clock * 1.1f + MathX.Tau * k / Math.Max(1, n);

        /// Prism Lance (Alt tapped): every shard forms a spear along your aim, drives PrismReach out as one, cutting every enemy on
        /// the line once for PrismDmg and small shots, then they fly home. Not while one is out, and not again for PrismCd.
        void CastPrism(Player p)
        {
            float ready;
            if (p.Downed || p.Weapon.Id != WeaponId.OrbitShards || prisms.ContainsKey(p.Id) || (prismReady.TryGetValue(p.Id, out ready) && arcClock < ready))
                return;
            var run = new PrismRun { Origin = p.Pos, Dir = V2.FromAngle(p.Aim) };
            prisms[p.Id] = run;
            prismReady[p.Id] = arcClock + PrismCd;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.OrbitShard && m.Companion)
                {
                    m.Sent = true;  // (so Fire can't fling one meanwhile)
                    m.Returning = false;
                    m.SentT = 0f;
                    ArcHits(m).Clear();
                }
            p.Run.ShotsFired++;
            BroadcastSound(Sfx.SpellArcane);
        }

        /// How far a lance has driven out at time `t` into it.
        static float PrismOff(float t, float reach) => t < PrismForm ? 0f : reach * (1f - (float)Math.Pow(1f - Math.Min(1f, (t - PrismForm) / PrismDrive), 4));

        /// Where the i-th of n shards sits in a lance (i = 0 the head).
        static V2 PrismPoint(V2 origin, V2 dir, float off, int i, int n) => origin + dir * (PrismBase + off + (n - 1 - i) * PrismGap);

        /// Host, from TickArcanist: a player's lance forms on them (following their aim), drives out, then lets the shards go home.
        void TickPrism(Player p, float dt)
        {
            PrismRun run;
            if (!prisms.TryGetValue(p.Id, out run))
                return;
            run.T += dt;
            if (run.T < PrismForm)
            {
                run.Origin = p.Pos;
                run.Dir = V2.FromAngle(p.Aim);
            }
            bool end = p.Downed || p.Weapon.Id != WeaponId.OrbitShards || run.T >= PrismForm + PrismDrive + PrismHold;
            if (!end && run.T >= PrismForm)
            {
                if (run.T - dt < PrismForm)
                    BroadcastFx(FxKind.Ring, run.Origin + run.Dir * PrismBase, Kits.Get(MinionKind.OrbitShard).Color, 30f, 0.25f, Sfx.SpellArcane);
                int n = 0;
                foreach (var m in Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.OrbitShard && m.Companion)
                        n++;
                float off = PrismOff(run.T, PrismReach * PierceReach(p));
                V2 tail = PrismPoint(run.Origin, run.Dir, off, Math.Max(0, n - 1), Math.Max(1, n)) - run.Dir * 8f;
                V2 head = PrismPoint(run.Origin, run.Dir, off, 0, Math.Max(1, n)) + run.Dir * 12f;
                float dmg = PrismDmg * p.Stats.DmgMult;
                foreach (var e in AllFoes(by: p.Id))
                    if (!run.Hits.Contains(e.Id) && Targetable(e) && SegDistance(e.Pos, tail, head) < e.Radius + PrismHitR)
                    {
                        run.Hits.Add(e.Id);
                        WeaponHurt(e, dmg, p.Id);
                        ModHit(e, p.Id, dmg, Defs.ArcaneShot, run.Dir);
                        p.Run.ShotsHit++;
                        BroadcastFx(FxKind.Spark, e.Pos, Kits.Get(MinionKind.OrbitShard).Color, e.Radius + 10f, 0.2f, Sfx.None);
                    }
                for (int k = 0; k <= 4; k++)
                    CutSmallBullets(tail + (head - tail) * (k / 4f), ShardCut);
            }
            if (!end)
                return;
            prisms.Remove(p.Id);
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.OrbitShard && m.Companion && m.Sent)
                {
                    m.Returning = true;
                    ArcHits(m).Clear();
                }
        }

        /// A shard in a lance: it flies into its place in the spear while it forms, then rides it out (Wind 0.8: the look's beam).
        void MovePrismShard(Minion m, Player owner, PrismRun run, int i, int n, float dt)
        {
            float off = PrismOff(run.T, PrismReach * PierceReach(owner));
            V2 at = ClampToArena(PrismPoint(run.Origin, run.Dir, off, i, n), 10f);
            if (run.T < PrismForm)
                m.Pos += (at - m.Pos).LimitLength(1400f * dt);
            else
                m.Pos = at;
            m.Aim = run.Dir.Angle;
            m.Wind = 0.8f;
        }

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
