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
        public const float GraspPick = 70f, GraspRange = 450f, GraspCarry = 700f, GraspSoak = 10f, GraspShell = 6f, GraspSpin = 1.3f, GraspSpinThrown = 6f;
        public const float GraspThrow = 700f, GraspThrowRange = 380f, GraspHit = 35f, GraspKnock = 140f, GraspStun = 0.6f;
        public const float GraspBurst = 60f, GraspBurstMastered = 90f, GraspBurstFx = 0.55f;
        public const int GraspMax = 4, GraspMaxMastered = 5;
        public const float SigilRadius = 200f, SigilTime = 8f, SigilBand = 24f, SigilSlow = 0.5f, SigilBossSlow = 0.8f;
        public const float SigilRise = 0.35f, SigilCircle = 0.8f, SigilHold = 2.5f, SigilBreak = 0.35f, SigilRebind = 3f;  // a rune bind's steps (SigilT)
        public const float SigilSnap = SigilRise + SigilCircle, SigilEnd = SigilSnap + SigilHold + SigilBreak;
        public const float SigilShotSpeed = 650f, SigilShotLife = 0.7f, SigilShotDmg = 14f;
        public const int SigilShotMax = 80;
        public const float TetherRange = 480f, TetherHeal = 30f;
        public const float SanctumRadius = 170f, SanctumTime = 8f, SanctumRuneR = 22f, SanctumBurst = 70f, SanctumBurstDmg = 50f, SanctumSpin = 0.9f;
        public const int SanctumRunes = 6;
        // (Telekinetic Crush's numbers: TelekineticCrush.cs)
        public const float ArrayTime = 6f, ArrayOpen = 0.45f, ArrayEvery = 0.1f, ArrayLock = 130f, ArrayShotDmg = 8f;
        public const float ArrayLaunch = 380f, ArrayTop = 1000f, ArrayShotLife = 1.6f, ArrayBehind = 50f, ArrayLift = 22f, ArrayRiftH = 46f;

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

        internal static readonly AbilityDef[] ArcanistAbilities =
        {
            new AbilityDef
            {
                Id = AbilityId.KineticGrasp, Kit = Kit.Arcanist, Role = Role.Tank, Choice = 0, FillsGaps = true,
                Name = "Kinetic Grasp", Icon = "kineticgrasp", Cooldown = 12f,
                Desc = "Lift up to 4 enemies at your cursor into a knot that shields you until they die or you throw it; it bursts where it lands.",
                Capstone = "Lifts 5, and the burst reaches 90 px.",
                Bot = b => b.HaveTarget && b.TargetD < GraspRange,
            },
            new AbilityDef
            {
                Id = AbilityId.GrandSigil, Kit = Kit.Arcanist, Role = Role.Tank, Choice = AbilityDef.Ult, FillsGaps = true,
                Name = "Grand Sigil", Cooldown = 75f,
                Desc = "A rune circle around you slows enemies, binds each one inside in a rune glyph for 2.5 s (no moving or shooting) and freezes their bullets, then fires them back.",
                Capstone = "It lasts 12 s.",
            },
            new AbilityDef
            {
                Id = AbilityId.ArcaneTether, Kit = Kit.Arcanist, Role = Role.Healer, Choice = 0, FillsGaps = true,
                Name = "Arcane Tether", Icon = "arcanetether", Cooldown = 12f,
                Desc = "Pull the ally nearest your cursor to your side, safe and healed.",
                Capstone = "It heals twice as much.",
                Bot = b => b.AllyDown || b.AllyThreatened,
            },
            new AbilityDef
            {
                Id = AbilityId.Possess, Kit = Kit.Arcanist, Role = Role.Healer, Choice = 1,
                Name = "Possess", Icon = "possess", Cooldown = 14f,
                Desc = "Take over the regular enemy nearest your cursor for 5 s and fight with its attack; half its damage heals your most-hurt ally. Your body is left behind as a statue, and enemies ignore you both.",
                Capstone = "It lasts 7 s.",
                Bot = b => b.HaveTarget && b.TargetD < PsReach,
            },
            new AbilityDef
            {
                Id = AbilityId.SanctumSigil, Kit = Kit.Arcanist, Role = Role.Healer, Choice = AbilityDef.Ult, FillsGaps = true,
                Name = "Sanctum Sigil", Cooldown = 80f,
                Desc = "A healing circle follows you and its runes burst on enemies.",
                Capstone = "It lasts 12 s.",
            },
            new AbilityDef
            {
                Id = AbilityId.TelekineticCrush, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 0, FillsGaps = true,
                Name = "Telekinetic Crush", Icon = "telekineticcrush", Cooldown = 8.5f,  // (the meter's refill, empty to full: TelekineticCrush.cs)
                Desc = "Toggle a grip at your cursor that lifts enemies and drags them round, on a force meter. Let go to slam them together, or fling them into walls.",
                Capstone = "The grip is 40% wider.",
                Bot = b => b.HaveTarget && b.TargetD < CrushLeash,
            },
            new AbilityDef
            {
                Id = AbilityId.SigilOfRuin, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 1,
                Name = "Sigil of Ruin", Icon = "sigilofruin", Cooldown = 14f,
                Desc = "Mark the enemy nearest your cursor for 5 s. It stores 40% of the damage it takes, then bursts for that much, and half to the enemies around it.",
                Capstone = "It stores 55%.",
                Bot = b => b.HaveTarget && b.TargetD < RuinReach,
            },
            new AbilityDef
            {
                Id = AbilityId.PhaseStep, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 2, ExtraCharges = 1, CapstoneCharge = true,
                Name = "Phase Step", Icon = "phasestep", Cooldown = 8f,
                Desc = "Blink toward your cursor, untouchable on the way. A rune left where you stood blows up a moment later.",
                Capstone = "A 3rd charge.",
                Bot = b => b.BotDanger > 2.5f,
            },
            new AbilityDef
            {
                Id = AbilityId.RunicArray, Kit = Kit.Arcanist, Role = Role.Dps, Choice = AbilityDef.Ult, FillsGaps = true,
                Name = "Runic Array", Cooldown = 65f,
                Desc = "Open a rune rift behind you that pours homing blades at enemies near your cursor.",
                Capstone = "It lasts 9 s.",
            },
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

        /// The middle of Runic Array's rift: behind `pos` facing `aim`, lifted a little (the look draws it here too).
        public static V2 ArrayRift(V2 pos, float aim) => pos - V2.FromAngle(aim) * ArrayBehind + new V2(0f, -ArrayLift);

        class ArrayRun { public float Since, Next; public int N; }
        readonly Dictionary<int, ArrayRun> arrayRuns = new Dictionary<int, ArrayRun>();

        /// Host, from TickArcanist: after ArrayOpen the rift lets out a blade every ArrayEvery, each to the next enemy near the
        /// cursor in turn (nearest first); with none there it flies straight at the cursor.
        void TickArray(Player p, float dt)
        {
            ArrayRun run;
            if (p.ArrayT <= 0f || p.Downed)
            {
                arrayRuns.Remove(p.Id);
                return;
            }
            if (!arrayRuns.TryGetValue(p.Id, out run))
                arrayRuns[p.Id] = run = new ArrayRun { Next = ArrayOpen };
            run.Since += dt;
            while (run.Since >= run.Next && p.ArrayT > 0.25f)
            {
                run.Next += ArrayEvery;
                ArrayBlade(p, run.N++);
            }
        }

        readonly List<Enemy> arrayMarks = new List<Enemy>();

        void ArrayBlade(Player p, int n)
        {
            arrayMarks.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.CloserThan(p.AimAt, ArrayLock + e.Radius))
                    arrayMarks.Add(e);
            arrayMarks.Sort((x, y) => x.Pos.DistanceTo(p.AimAt).CompareTo(y.Pos.DistanceTo(p.AimAt)));
            float side = n % 2 == 0 ? -1f : 1f;
            V2 rift = ArrayRift(p.Pos, p.Aim);
            V2 from = rift + new V2(0f, ((n * 7) % 9 / 4f - 1f) * ArrayRiftH * 0.7f);  // up and down the rift's height
            V2 f = V2.FromAngle(p.Aim), s = new V2(-f.Y, f.X) * side;
            float dmg = ArrayShotDmg * p.Stats.DmgMult;
            if (arrayMarks.Count == 0)
            {
                V2 to = p.AimAt - from;
                shotSfx = Sfx.RunicArrayBlade;
                SpawnBullet(Defs.SpectralBlade, from, (to.Length > 1f ? to.Normalized() : f) * ArrayTop, 0f, ArrayShotLife * 0.6f, dmg, p.Id);
                shotSfx = null;
                return;
            }
            shotSfx = Sfx.RunicArrayBlade;
            var b = SpawnBullet(Defs.SpectralBlade, from, (f * 0.4f + s).Normalized() * ArrayLaunch, 0f, ArrayShotLife, dmg, p.Id);
            shotSfx = null;
            b.HomeOn = arrayMarks[n % arrayMarks.Count].Id;
            b.Homing = 0f;
            b.ArrayBlade = true;
            b.Pulled = true;  // the host sends its course
        }

        /// Host, from MoveBullets: a rift blade curves in on its enemy, turning harder and speeding up as it goes. If that one
        /// dies first it takes the nearest other within ArrayLock x 2; with none it flies on straight.
        void SteerArrayBlade(Bullet b, float dt)
        {
            Enemy e;
            if (!TryFoe(b.HomeOn, out e) || !Targetable(e))
            {
                e = null;
                float bestD = ArrayLock * 2f;
                foreach (var o in AllFoes(by: b.Owner))
                {
                    float d = o.Pos.DistanceTo(b.Pos);
                    if (Targetable(o) && d < bestD)
                    {
                        bestD = d;
                        e = o;
                    }
                }
                b.HomeOn = e != null ? e.Id : 0;
                if (e == null)
                {
                    b.ArrayBlade = false;
                    return;
                }
            }
            float age = b.Life0 - b.Life;
            float have = b.Vel.Angle, diff = MathX.WrapPi((e.Pos - b.Pos).Angle - have);
            float speed = Math.Min(ArrayTop, b.Vel.Length + dt * 1500f);
            b.Vel = V2.FromAngle(have + diff * Math.Min(1f, dt * (3f + age * 16f))) * speed;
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
                    CastGrasp(p, target);
                    return true;
                case AbilityId.GrandSigil:
                    CastGrandSigil(p);
                    return true;
                case AbilityId.ArcaneTether:
                    CastTether(p, target);
                    return true;
                case AbilityId.Possess:
                    CastPossess(p, target);  // Possess.cs
                    return true;
                case AbilityId.SanctumSigil:
                {
                    var z = AddZone(ZoneKind.SanctumSigil, p, p.Pos, SanctumRadius, castMastered ? 12f : SanctumTime);
                    z.Follow = true;
                    z.Aim = (1 << SanctumRunes) - 1;  // every rune up
                    BroadcastFx(FxKind.Ring, p.Pos, z.Def.Color, SanctumRadius, 0.5f, Sfx.SanctumSigilCast);
                    return true;
                }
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
                    p.ArrayT = castMastered ? 9f : ArrayTime;
                    arrayRuns.Remove(p.Id);  // (a fresh rift opens again)
                    BroadcastFx(FxKind.Ring, ArrayRift(p.Pos, p.Aim), new Rgba(0.78f, 0.62f, 1f), ArrayRiftH + 20f, 0.4f, Sfx.RunicArrayOpen);
                    return true;
            }
            return false;
        }

        // Kinetic Grasp: up to GraspMax enemies near the cursor packed into one knot in front of you. The knot blocks enemy
        // shots until you throw it or everything in it dies; thrown, it bursts where it lands (mockup: look A of
        // Docs/Mockups/kinetic-grasp-rework.html).

        class GraspRun { public int Owner; public readonly List<int> Held = new List<int>(); public float Power = 1f, Flown, Spin; public bool Mastered, Flying; public V2 Dir, At; }
        readonly List<GraspRun> graspRuns = new List<GraspRun>();
        readonly List<Enemy> graspPick = new List<Enemy>();

        /// Kinetic Grasp pressed again while it holds a knot: throw it (no cooldown spent).
        public bool GraspRelease(Player p, int slot) => p.KgHeld.Count > 0 && !p.KgThrown && p.Slots[slot].Id == AbilityId.KineticGrasp;

        /// How far a held enemy sits from the knot's middle, with n held, the biggest of radius maxR.
        public static float KnotSpread(int n, float maxR) => n <= 1 ? 0f : maxR * 0.85f / (float)Math.Sin(MathX.Pi / n);  // (neighbours just touching)
        /// The knot's shell: enemy shots that reach it are stopped.
        public static float KnotRadius(int n, float maxR) => KnotSpread(n, maxR) + maxR + GraspShell;
        /// Where the knot hangs: in front of you along your aim, clear of your body.
        public static V2 GraspHoldPoint(Player p, float knotR) => p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + knotR + 10f);
        /// Where held enemy k of n sits round the knot's middle.
        public static V2 KnotSlot(V2 at, int k, int n, float spin, float spread) => n <= 1 ? at : at + V2.FromAngle(spin + MathX.Tau * k / n) * spread;

        /// A held foe by id: an enemy, or in PvP a player's stand-in (TryFoe, Pvp.cs). Only call for ids still in the knot.
        Enemy KnotFoe(int id)
        {
            Enemy e;
            TryFoe(id, out e);
            return e;
        }

        float KnotMaxR(GraspRun r)
        {
            float m = 0f;
            foreach (int id in r.Held)
            {
                Enemy e;
                if (TryFoe(id, out e))
                    m = Math.Max(m, e.Radius);
            }
            return m;
        }

        void CastGrasp(Player p, V2 target)
        {
            graspPick.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && !e.Def.IsBoss && !e.Elite && e.Pos.CloserThan(target, GraspPick + e.Radius) && e.Pos.CloserThan(p.Pos, GraspRange + e.Radius)
                    && !graspRuns.Exists(r => r.Held.Contains(e.Id)))
                    graspPick.Add(e);
            if (graspPick.Count == 0)
            {
                CutCooldown(p, AbilityId.KineticGrasp, 0.8f);  // nothing to lift: most of it back
                BroadcastFx(FxKind.Ring, target, Kits.Get(MinionKind.OrbitShard).Color, 30f, 0.3f, Sfx.None);
                return;
            }
            graspPick.Sort((x, y) => x.Pos.DistanceSq(target).CompareTo(y.Pos.DistanceSq(target)));  // nearest the cursor first
            int max = castMastered ? GraspMaxMastered : GraspMax;
            graspRuns.RemoveAll(r => r.Owner == p.Id && !r.Flying);
            var run = new GraspRun { Owner = p.Id, Power = castPower, Mastered = castMastered, At = GraspHoldPoint(p, 0f) };
            p.KgHeld.Clear();
            for (int k = 0; k < graspPick.Count && k < max; k++)
            {
                run.Held.Add(graspPick[k].Id);
                p.KgHeld.Add(graspPick[k].Id);
            }
            graspRuns.Add(run);
            p.KgT = 0f;
            p.KgThrown = false;
            BroadcastFx(FxKind.Ring, target, Kits.Get(MinionKind.OrbitShard).Color, GraspPick, 0.35f, Sfx.KineticGraspLift);  // the pick ring snaps shut
            foreach (int id in run.Held)
                BroadcastFx(FxKind.Link, p.Pos, KnotFoe(id).Pos, Kits.Get(MinionKind.OrbitShard).Color, 0f, 0.35f, Sfx.None);
        }

        /// Throw the knot Kinetic Grasp holds, along your aim. The cooldown starts now (TickSlots waited while it was held).
        void ThrowGrasp(Player p)
        {
            foreach (var r in graspRuns)
                if (r.Owner == p.Id && !r.Flying)
                {
                    r.Flying = true;
                    r.Dir = V2.FromAngle(p.Aim);
                    p.KgThrown = true;
                    BroadcastSound(Sfx.KineticGraspThrow);
                }
        }

        /// The knot is gone (it burst, emptied or was dropped): nothing held, and the cooldown runs.
        void EndGrasp(GraspRun r, Player p)
        {
            graspRuns.Remove(r);
            if (p != null && !graspRuns.Exists(o => o.Owner == p.Id))
            {
                p.KgHeld.Clear();
                p.KgThrown = false;
            }
        }

        void TickGrasps(float dt)
        {
            for (int i = graspRuns.Count - 1; i >= 0; i--)
            {
                var r = graspRuns[i];
                Player p;
                bool ownerOk = Players.TryGetValue(r.Owner, out p);
                r.Held.RemoveAll(id => { Enemy x; return !TryFoe(id, out x) || x.Hp <= 0f; });  // the dead drop out; the rest close up
                if (ownerOk)
                    p.KgHeld.RemoveAll(id => !r.Held.Contains(id));
                if (!ownerOk || r.Held.Count == 0 || (!r.Flying && p.Downed))
                {
                    EndGrasp(r, ownerOk ? p : null);
                    continue;
                }
                int n = r.Held.Count;
                float maxR = KnotMaxR(r), spread = KnotSpread(n, maxR), knotR = KnotRadius(n, maxR);
                r.Spin += dt * (r.Flying ? GraspSpinThrown : GraspSpin);
                bool wall = false;
                if (!r.Flying)
                {
                    p.KgT += dt;
                    r.At = GraspHoldPoint(p, knotR);
                }
                else
                {
                    float step = GraspThrow * dt;
                    r.Flown += step;
                    V2 want = r.At + r.Dir * step, kept = ClampToArena(want, knotR * 0.6f);
                    wall = kept.DistanceTo(want) > 0.5f;
                    r.At = kept;
                }
                for (int k = 0; k < n; k++)
                {
                    var e = KnotFoe(r.Held[k]);
                    Stun(e, 0.2f);  // held or flying: it can't move or shoot
                    e.KnockLeft = V2.Zero;
                    V2 slot = KnotSlot(r.At, k, n, r.Spin, spread);
                    if (KnuckleCarry(e, e.Pos + (slot - e.Pos).LimitLength((r.Flying ? GraspThrow * 1.5f : GraspCarry) * dt)) && r.Flying)
                        wall = true;
                }
                if (!r.Flying)
                {
                    graspCut.Clear();
                    foreach (var b in Bullets.Values)  // the knot's shell stops the shots that reach it
                        if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.CloserThan(r.At, knotR + b.Radius))
                            graspCut.Add(b.Id);
                    foreach (int id in graspCut)
                    {
                        V2 at = Bullets[id].Pos;
                        KillBullet(id);
                        Enemy near = null;
                        foreach (int h in r.Held)  // the held enemy nearest the shot takes it
                        {
                            var he = KnotFoe(h);
                            if (near == null || he.Pos.DistanceSq(at) < near.Pos.DistanceSq(at))
                                near = he;
                        }
                        HurtEnemy(near, GraspSoak * p.Stats.DmgMult, p.Id);
                        BroadcastFx(FxKind.Spark, r.At + (at - r.At).Normalized() * knotR, Kits.Get(MinionKind.OrbitShard).Color, 14f, 0.2f, Sfx.None);
                    }
                    continue;
                }
                Enemy into = null;
                foreach (var o in AllFoes(by: p.Id))
                    if (!r.Held.Contains(o.Id) && Targetable(o) && o.Pos.WithinReach(r.At, o.Radius + knotR * 0.8f))
                    {
                        into = o;
                        break;
                    }
                if (into == null && !wall && r.Flown < GraspThrowRange)
                    continue;
                BurstGrasp(r, p, knotR);
                EndGrasp(r, p);
            }
        }

        /// The thrown knot lands: each held enemy and everything within the burst is hurt, knocked out from the middle and stunned.
        void BurstGrasp(GraspRun r, Player p, float knotR)
        {
            float dmg = GraspHit * p.Stats.DmgMult * p.Stats.GraspHitMult * r.Power, reach = (r.Mastered ? GraspBurstMastered : GraspBurst) * p.Stats.GraspBurstMult;  // (Heavy Knot: harder, wider)
            foreach (var e in AllFoes(by: p.Id))
            {
                bool held = r.Held.Contains(e.Id);
                if (!held && (!Targetable(e) || !e.Pos.WithinReach(r.At, reach + e.Radius)))
                    continue;
                HurtEnemy(e, dmg, p.Id);
                if (held)
                {
                    e.FrozenT = 0f;
                    e.StunT = 0f;
                }
                V2 out_ = e.Pos - r.At;
                if (!e.Def.IsBoss)
                {
                    if (!Heavy(e) || held)
                        KnockEnemy(e, (out_.LengthSq > 1f ? out_.Normalized() : r.Dir) * GraspKnock);
                    Stun(e, GraspStun);
                }
            }
            BroadcastFx(FxKind.GraspBurst, r.At, Kits.Get(MinionKind.OrbitShard).Color, reach, GraspBurstFx, Sfx.KineticGraspBurst);
        }

        readonly List<int> graspCut = new List<int>();

        // Grand Sigil

        void CastGrandSigil(Player p)
        {
            var z = AddZone(ZoneKind.GrandSigil, p, p.Pos, SigilRadius, castMastered ? 12f : SigilTime);
            foreach (var e in AllFoes(by: p.Id))
                if (e.Pos.CloserThan(z.Pos, z.Radius + e.Radius))
                    StartSigilBind(e);
            BroadcastFx(FxKind.Ring, p.Pos, z.Def.Color, SigilRadius, 0.6f, Sfx.GrandSigilInscribe);
        }

        /// Runes rise round `e` (inside a Grand Sigil): they circle it SigilCircle s (slowed), then bind it SigilHold s (no moving or
        /// shooting; it still takes damage), then break. Not bosses, nor one freed less than SigilRebind s ago.
        void StartSigilBind(Enemy e)
        {
            if (e.SigilT > 0f || e.SigilImmuneT > 0f || e.Def.IsBoss || !Targetable(e))
                return;
            e.SigilT = SigilStarted;
        }

        const float SigilStarted = 0.0001f;  // (SigilT 0 is none)

        /// Is `e` held by a Grand Sigil's glyph now?
        public static bool SigilBound(Enemy e) => e.SigilT >= SigilSnap && e.SigilT < SigilSnap + SigilHold;

        /// Each tick, for each enemy (KitDef.TickEnemy): a rune bind's steps.
        void TickSigilBind(Enemy e, float dt)
        {
            e.SigilImmuneT = Math.Max(0f, e.SigilImmuneT - dt);
            if (e.SigilT <= 0f)
                return;
            float was = e.SigilT;
            e.SigilT += dt;
            if (e.SigilT < SigilSnap)
                Slow(e, 0.1f, SigilSlow);  // rising and circling
            else if (was < SigilSnap)
            {
                Stun(e, SigilHold);  // the glyph snaps shut (no daze stars: GameNet hides them while SigilBound)
                e.Winding = false;
                BroadcastFx(FxKind.Ring, e.Pos, Kits.Get(ZoneKind.GrandSigil).Color, e.Radius + 24f, 0.25f, Sfx.GrandSigilBind);
            }
            if (e.SigilT >= SigilEnd)
            {
                e.SigilT = 0f;
                e.SigilImmuneT = SigilRebind;
            }
        }

        /// Is `at` on a Grand Sigil's rim (where enemy shots freeze)?
        static bool OnSigilRim(Zone z, V2 at)
        {
            float d = at.DistanceTo(z.Pos);
            return d >= z.Radius - SigilBand && d <= z.Radius + 8f;
        }

        /// TickZones, as a Grand Sigil ends: its frozen shots fly back out as spectral blades.
        void ReleaseSigil(Zone z)
        {
            Player owner;
            if (!Players.TryGetValue(z.Owner, out owner))
                return;
            graspCut.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && OnSigilRim(z, b.Pos) && graspCut.Count < SigilShotMax)
                    graspCut.Add(b.Id);
            var spots = new List<V2>();
            foreach (int id in graspCut)
            {
                Bullet b;
                if (Bullets.TryGetValue(id, out b))
                    spots.Add(b.Pos);
                KillBullet(id);
            }
            shotSfx = Sfx.None;  // (the release is one sound)
            foreach (var at in spots)
            {
                V2 out1 = at - z.Pos;
                var s = SpawnBullet(Defs.SpectralBlade, at, (out1.Length > 1f ? out1.Normalized() : V2.FromAngle(RandAngle())) * SigilShotSpeed, 0f, SigilShotLife, SigilShotDmg * z.DmgMult, owner.Id);
                s.Pierce += 1;
            }
            shotSfx = null;
            BroadcastFx(FxKind.Ring, z.Pos, z.Def.Color, z.Radius + 30f, 0.45f, Sfx.GrandSigilRelease);
        }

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

        // Arcane Tether

        class TetherRun { public int Ally; public V2 Dest; public float T; }
        readonly List<TetherRun> tethers = new List<TetherRun>();

        void CastTether(Player p, V2 target)
        {
            Player ally = null;
            foreach (var q in Players.Values)
                if (q.Id != p.Id && q.Pos.WithinReach(p.Pos, TetherRange * p.Stats.ArcTetherReach + q.Def.BodyR) && (ally == null || q.Pos.DistanceSq(target) < ally.Pos.DistanceSq(target)))
                    ally = q;
            if (ally == null)
            {
                CutCooldown(p, AbilityId.ArcaneTether, 0.8f);  // nobody to pull: most of it back
                return;
            }
            V2 from = ally.Pos - p.Pos;
            V2 dir = from.Length > 1f ? from.Normalized() : V2.FromAngle(p.Aim);
            V2 dest = ClampToArena(p.Pos + dir * (p.Def.BodyR + ally.Def.BodyR + 6f), ally.Def.BodyR);
            V2 path = dest - ally.Pos;
            float dist = path.Length, time = dist / KnockSpeed;
            if (dist > 1f)
            {
                if (ally.Downed)
                    tethers.Add(new TetherRun { Ally = ally.Id, Dest = dest, T = time + 0.1f });  // a downed ally can't be knocked: carried
                else
                    KnockPlayer(ally, path / dist, dist);
            }
            ally.InvulnT = Math.Max(ally.InvulnT, time + 0.4f);
            Heal(ally, TetherHeal * castPower * (castMastered ? 2f : 1f) * p.Stats.ArcTetherHeal, p);  // (Soul Anchor: more)
            BroadcastFx(FxKind.Link, p.Pos, ally.Pos, Kits.Get(ZoneKind.SanctumSigil).Color, 0f, time + 0.25f, Sfx.ArcaneTetherPull);
            BroadcastFx(FxKind.Ring, dest, Kits.Get(ZoneKind.SanctumSigil).Color, 36f, 0.35f, Sfx.None);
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
            for (int i = tethers.Count - 1; i >= 0; i--)
            {
                var r = tethers[i];
                Player ally;
                r.T -= dt;
                if (!Players.TryGetValue(r.Ally, out ally) || r.T <= 0f)
                {
                    tethers.RemoveAt(i);
                    continue;
                }
                float step = Math.Min(KnockSpeed * dt, ally.Pos.DistanceTo(r.Dest));
                if (step > 0.01f)
                    MovePlayer(ally, ally.Pos + (r.Dest - ally.Pos).Normalized() * step);
            }
            foreach (var z in Zones.Values)
                switch (z.Kind)
                {
                    case ZoneKind.GrandSigil:
                    {
                        Player owner = PlayerOrNull(z.Owner);
                        foreach (var e in AllFoes(by: z.Owner))
                            if (Targetable(e) && e.Pos.CloserThan(z.Pos, z.Radius + e.Radius))
                            {
                                StartSigilBind(e);  // stepped in: runes rise round it
                                Slow(e, 0.25f, e.Def.IsBoss ? SigilBossSlow : SigilSlow);
                                if (owner != null && !owner.Downed)
                                    TauntEnemy(owner, e, 0.4f);
                            }
                        break;
                    }
                    case ZoneKind.SanctumSigil:
                        TickSanctumRunes(z);
                        break;
                    case ZoneKind.RiftOrb:
                        TickRiftOrb(z, dt);  // RiftOrb.cs
                        break;
                }
        }

        /// Where the k-th of a Sanctum Sigil's runes is (the look draws them here too).
        public static V2 SanctumRune(Zone z, int k) => z.Pos + V2.FromAngle((z.Duration - z.T) * SanctumSpin + MathX.Tau * k / SanctumRunes) * z.Radius;

        void TickSanctumRunes(Zone z)
        {
            int left = (int)z.Aim;
            for (int k = 0; k < SanctumRunes; k++)
            {
                if ((left & (1 << k)) == 0)
                    continue;
                V2 at = SanctumRune(z, k);
                Enemy touch = null;
                foreach (var e in AllFoes(by: z.Owner))
                    if (Targetable(e) && e.Pos.CloserThan(at, e.Radius + SanctumRuneR))
                    {
                        touch = e;
                        break;
                    }
                if (touch == null)
                    continue;
                left &= ~(1 << k);
                foreach (var e in FoesInCircle(at, SanctumBurst, by: z.Owner))
                {
                    HurtEnemy(e, SanctumBurstDmg * z.DmgMult, z.Owner);
                    if (!Heavy(e))
                    {
                        V2 away = e.Pos - at;
                        KnockEnemy(e, (away.Length > 1f ? away.Normalized() : (at - z.Pos).Normalized()) * 60f);
                    }
                }
                BroadcastFx(FxKind.Boom, at, z.Def.Color, SanctumBurst, 0.35f, Sfx.SanctumSigilBurst);
            }
            z.Aim = left;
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
