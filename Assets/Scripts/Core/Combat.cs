using System;
using System.Collections.Generic;

namespace Arena
{
    /// Combat (host): bullets, collisions, damage to players and enemies, on-hit and on-kill effects, orbs.
    public partial class Game
    {
        public const float RedShotGrace = 1.5f;  // a red aimed shot's hit grace, times the difficulty's Hit grace

        static string ShotSource(Bullet b) =>
            (b.Source.HasValue ? Defs.Get(b.Source.Value).Name : "Enemy") + (b.Kind == Defs.PierceShot ? " (aimed)" : "");

        void Damage(Player p, float amount, string source = "Other")
        {
            lastTaken = 0f;  // (Lightning Rod's grey number reads what got through; LightningRod.cs)
            if (p.DevGod)
                return;
            if (HangoutOn && p.WarpT > 0f)
                return;  // mid respawn beam in the Hangout (HangoutGame.cs)
            if (p.SwallowT > 0f && !stomach)
                return;  // inside the Devourer: nothing out here can reach you (Devourer.cs)
            if (InDome(p.Pos, -2f))
                return;  // inside Fortress's dome nothing hostile reaches you (Dome.cs)
            if (Riding(p))
                return;  // inside a Trojan Horse: it takes the hits (TrojanHorse.cs)
            if (ArmOn(p))
                return;  // curled up in Iron Armadillo: nothing gets through the shell (IronArmadillo.cs)
            if (ApOn(p))
                return;  // Astral Projection: the body can't be hurt, nor the spirit (AstralProjection.cs)
            if (PsRedirect(p, amount))
                return;  // Possess: the enemy you're in takes it (Possess.cs)
            if (SacOn(p))
                return;  // Sacrificial Ritual: the rite, the body and the spirit can't be hurt (SacrificialRitual.cs)
            if (InStaticBubble(p.Pos))
                return;  // inside a Static Bubble nothing hostile reaches you (StaticBubble.cs)
            if (InBladedRun(p.Id))
                return;  // mid-rush in Bladed Dive: nothing touches you, whatever checks InvulnT (BladedDive.cs)
            if (!tickDamage && RiotBlocks(p, source))
                return;  // Riot Gear took the hit (RiotGear.cs)
            CancelLodestone(p);  // a hit breaks a Lodestone cast (Gadgets.cs)
            amount *= EnemyDamageScale(Math.Max(1, Wave));  // the difficulty's enemy damage, growing each wave (Difficulty.cs)
            if (p.TauntT > 0f)
                amount *= Math.Max(0.2f, 1f - RoarReduction - p.Stats.RoarExtraReduction);
            amount *= RodMult(p);  // Lightning Rod's charge (LightningRod.cs)
            amount *= ColMult(p);  // Stone Colossus (StoneColossus.cs)
            amount *= SpMult(p);  // Spirit Avatar (SpiritAvatar.cs)
            amount *= p.Stats.DamageTaken;
            if (p.GhostT > 0f)
                amount *= 1f - p.Stats.GhostCut;  // Ghost Step: just after a dodge
            if (Has(RunMod.GlassCannon))
                amount *= Modifiers.GlassCannonTaken;
            float cut = 0f;
            foreach (var z in Zones.Values)
            {
                if (z.DamageCut > 0f && CutsAt(z, p.Pos))
                    cut = Math.Max(cut, z.DamageCut);
                if (InBath(z, p.Pos, 0f))
                    cut = Math.Max(cut, BathGuard);  // standing in anyone's Bloodbath (Bloodbath.cs)
            }
            amount *= 1f - cut;  // the Ninja's smoke
            if (p.AdrenalineT > 0f)
                amount *= 1f - AdrenalineCut;  // Adrenaline Shot
            if (p.UnbreakT > 0f)
                amount *= 1f - Math.Min(0.8f, CavGuard + p.Stats.UnbreakBonus);
            amount *= 1f - BellCut(p);  // braced under your Siege Bell (SiegeBell.cs)
            amount *= 1f - CereCut(p);  // the Ninja's Ceremonial Armor at full regalia (CeremonialArmor.cs)
            amount *= 1f - VgCover(p);  // Cover Ally (Vowguard.cs)
            amount *= 1f - NodArmor(p);  // the Nodachi's Storm wind-ups (Nodachi.cs)
            amount *= 1f - ClotCut(p);      // Blood Lash's Clot
            amount *= 1f - BearRushCut(p);  // the Bear Totem's Bear Rush (BearClaws.cs)
            amount = PackSoak(p, amount);  // the Wolf Whistle's pack takes a share (WolfPack.cs)
            amount = LeashSoak(p, amount);  // Martyr's Leash sends a share down the chains (BloodLash.cs)
            amount = BondSoak(p, amount);  // Blood Bond moves a share onto the Hemomancer (HemomancerAlts.cs)
            amount = WardSoak(p, amount);  // a Spirit Ward near you takes it first (Ninja.cs)
            amount = JuggSoak(p, amount);  // then the Juggernaut Suit's armour (Juggernaut.cs)
            amount = GolSoak(p, amount);  // then Blood Golem's coats (BloodGolem.cs)
            amount = TankSoak(p, amount);  // or A Literal Tank's (LiteralTank.cs)
            amount = TurretSoak(p, amount);  // the Deployable Turret you sit in takes the rest first (DeployableTurret.cs)
            amount = BallistaSoak(p, amount);  // the Ballista you ride takes a share (Ballista.cs)
            amount = ArmorSoak(p, amount);  // then an Armor Drop vest's ballistic armor (ArmorDrop.cs)
            amount = ChitinSoak(p, amount);  // Hive Censer chitin takes it before any shield (HiveCenser.cs)
            amount = StdShieldSoak(p, amount);  // an Aegis Standard's shield (KnightBanners.cs)
            if (p.ShieldHp > 0f)  // shields soak damage next (Guardian's Oath, Substitution, Blood Shell)
            {
                float soak = Math.Min(p.ShieldHp, amount);
                p.ShieldHp -= soak;
                amount -= soak;
                if (p.MercyT > 0f && soak > 0f)  // a Lightbringer's ward took it: the plate facing the shot flashes (Lightbringer.cs)
                    LightMark(p, 3, (RiotImpactPoint(p) - p.Pos).Angle, false);
            }
            amount = IronhideSoak(p, amount);  // then the Tank's Ironhide (Ironhide.cs)
            if (p.OverHp > 0f)  // then a health shrine's health past max (Shrines.cs)
            {
                float soak = Math.Min(p.OverHp, amount);
                p.OverHp -= soak;
                amount -= soak;
            }
            p.Run.DamageTaken += Math.Min(amount, Math.Max(0f, p.Hp));
            NoteTaken(p, Math.Min(amount, Math.Max(0f, p.Hp)), source);  // by what, and where (RunBreakdown.cs)
            DamageEvent?.Invoke(p, Math.Min(amount, Math.Max(0f, p.Hp)), source);
            lastTaken = Math.Max(0f, amount);
            NoteFightHit(p, Math.Min(amount, Math.Max(0f, p.Hp)), tickDamage);  // Flow halves; the boss grade (BossGrades.cs)
            if (!IsHemomancer(p))  // a Hemomancer never takes wounds (owner Nov 26): its health is its resource
                p.Wound = Math.Min(p.MaxHp * WoundCap, p.Wound + WoundShare * Math.Min(amount, Math.Max(0f, p.Hp)));  // a share no heal brings back until a boss falls or a shrine, Medic or Rest clears it (capped)
            p.Hp -= amount;
            p.InvulnT = p.HitGraceT = D(DiffKnob.HitGrace);
            p.Flash = 0.1f;
            if (p.Hp <= 0f && InLantern(p))
                p.Hp = 1f;  // a Soul Lantern keeps you standing
            if (p.Hp <= 0f && p.WardT > 0f)
            {
                // Martyr's ward: straight back up instead of going down.
                p.WardT = 0f;
                p.Hp = Math.Max(1f, p.MaxHp * p.WardFrac);
                p.InvulnT = Math.Max(p.InvulnT, p.WardInvuln);
                BroadcastFx(FxKind.MartyrCast, p.Pos, p.Pos, new Rgba(0.9f, 0.15f, 0.25f), 2f + 10f * p.Id, Math.Max(MartyrFxTime, p.WardInvuln), Sfx.MartyrWardBreak);  // the halo spends itself (Game/MartyrLook.cs)
            }
            DownIfDead(p, source);
        }

        /// A player at 0 health goes down (Damage).
        void DownIfDead(Player p, string source)
        {
            if (p.Hp > 0f || p.Downed)
                return;
            if (SacOn(p))
            {
                p.Hp = 1f;  // Sacrificial Ritual: you're already dead (SacrificialRitual.cs)
                return;
            }
            if (HangoutOn)
            {
                HangoutRespawn(p);  // nobody goes down in the Hangout: beamed back in, full (HangoutGame.cs)
                return;
            }
            if (UseBackup(p))  // the Backup relic (Relics.cs)
                return;
            if (DeathsDoorHolds(p))  // Death's Door, once a run (BossPerks.cs)
                return;
            p.Hp = 0f;
            p.OverHp = 0f;
            p.Downed = true;
            p.Run.Downs++;
            p.FightDowned = true;
            p.Flow = 0f;
            SendDownedBy(p, source);
            p.Revive = 0f;
            p.BarrierT = p.BarrierHeat = 0f;
            p.OverdriveT = 0f;
            p.AdrenalineT = 0f;
            p.OverchargeT = 0f;
            p.CrSurgeT = 0f;  // a Chakra Surge (ChakraReserves.cs)
            p.RushT = 0f;  // Static Rush (StaticBubble.cs)
            p.ChitinHp = 0f;
            p.HiveOn = false;
            p.GustT = 0f;
            p.Firing = false;
        }

        /// Host: tell every game what downed this player (Msg.DownedBy), so the DOWNED band can say it.
        void SendDownedBy(Player p, string source)
        {
            p.DownedBy = source ?? "Other";
            if (!session.HasPeers)
                return;
            var w = Proto.Begin(Msg.DownedBy);
            w.Write(p.Id);
            w.Write(p.DownedBy);
            session.Broadcast(Proto.End(w));
        }

        void RevivePlayer(Player p, float fraction, Player by = null)
        {
            if (by != null && by != p)
                by.Run.Revives++;
            p.Downed = false;
            p.Revive = 0f;
            p.Hp = Math.Max(p.Hp, Math.Min(p.HealCap, p.MaxHp * fraction));  // (not past the wound)
            p.InvulnT = 1.5f;
        }

        /// A shot spawned from another one (ricochets, fragments, bounce bolts): its speed, life and damage already carry
        /// the owner's Velocity Rounds, Overcharge and Homing Rounds' cost, so SpawnBullet doesn't apply them again.
        Bullet SpawnSecondary(byte kind, V2 pos, V2 vel, float life, float dmg, int owner, float homingTurn = 0f)
        {
            spawningSecondary = true;
            try { return SpawnBullet(kind, pos, vel, 0f, life, dmg, owner, false, homingTurn); }
            finally { spawningSecondary = false; }
        }

        bool spawningSecondary;  // (SpawnSecondary; a flag, not a parameter: tests call SpawnBullet by reflection with its exact arguments)

        Bullet SpawnBullet(byte kind, V2 pos, V2 vel, float angVel, float life, float dmg, int owner, bool fromBoss = false, float homingTurn = 0f)
        {
            bool secondary = spawningSecondary;
            Player p;
            float homing = homingTurn;
            bool stamp = false;
            bool modded = owner != 0 && Players.TryGetValue(owner, out p) && Moddable(kind);
            if (modded)
            {
                p = Players[owner];
                if (!secondary)
                {
                    vel *= p.Stats.ShotSpeedMult;  // Velocity Rounds
                    if (p.OverchargeT > 0f && !Lobbed(kind))
                    {
                        vel *= OverchargeShot;  // Overcharge: faster shots, same reach (StaticShock.cs)
                        life /= OverchargeShot;
                    }
                    dmg *= HomingCost(p);  // Homing Rounds trade damage for forgiveness
                }
                if (!AreaWeapon(p.Weapon.Id))  // area weapons get bigger areas instead (AreaMult)
                    homing = Math.Max(homing, p.Stats.Homing);
            }
            if (owner == 0 && Defs.IsEnemyShot(kind))
            {
                enemyShots++;
                stamp = true;  // (below: who fired it, for Lightning Rod)
                if (!Defs.Unblockable(kind) && InIncense(pos))
                    vel = vel.Rotated(Rand(-IncenseStray, IncenseStray));  // fired from inside the Censer's incense: it strays
                float dazzle = DazzleStrayOf(actingEnemy);
                if (dazzle > 0f && !Defs.Unblockable(kind))
                    vel = vel.Rotated(Rand(-dazzle, dazzle));  // its shooter is dazzled by light: it strays (Dazzled.cs)
            }
            var b = MakeBullet(nextBulletId++, kind, owner, pos, vel, angVel, life, fromBoss, homing);
            if (stamp)
            {
                b.ShooterId = actingEnemy != null ? actingEnemy.Id : 0;  // the enemy whose turn it is (TickEnemies); 0 for hazards and the like
                b.ShooterPos = actingEnemy != null ? actingEnemy.Pos : pos;
            }
            b.Dmg = casting && !firingWeapon ? dmg * castPower : dmg;
            if (owner != 0 && Players.TryGetValue(owner, out p))
            {
                if (modded)
                    b.Bounces = p.Stats.Ricochet;
                if (firingWeapon)
                {
                    b.FromWeapon = true;
                    p.Run.ShotsFired++;
                }
                b.Pierce = p.Stats.Pierce;
            }
            b.WeaponDmg = owner != 0 && (b.FromWeapon || dmgSrc == "weapon");
            var sent = new Bullet { Id = b.Id, Kind = kind, Owner = owner, Pos = pos, Vel = vel, AngVel = angVel, Life = life, FromBoss = fromBoss, Homing = homing, SoundOverride = b.SoundOverride };
            pendingSpawns.Add(sent);
            b.Sent = sent;  // a shape set after this (EnemyShot) goes out with it
            return b;
        }

        /// Weapon mods apply to players' shots, but not to grenades (they land where you aim)
        /// or to Swarm Rounds' splinters.
        /// n shots in an even ring at a random turn, flying out from at (starting spawnOff out), each stamped with the
        /// enemy that fired it (source) and the enemy it mustn't hit first (lastHit).
        void SpawnRing(byte kind, V2 at, int n, float speed, float life, float dmg, int owner, float spawnOff = 0f, EnemyType? source = null, int lastHit = 0)
        {
            float offset = RandAngle();
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(offset + MathX.Tau * i / n);
                var s = SpawnBullet(kind, at + d * spawnOff, d * speed, 0f, life, dmg, owner);
                s.Source = source;
                s.LastHit = lastHit;
            }
        }

        /// A landed boulder (KitWeapons.cs), clot (Hemomancer.cs), rocket (RocketDrop.cs), tank shell (LiteralTank.cs) or
        /// flak shell (Weapons.cs, FlakCannon.cs) bursts, its damage credited to the weapon or the shot that threw it. False: none of those.
        bool LandShell(Bullet b)
        {
            switch (b.Kind)
            {
                case Defs.BoulderShot: case Defs.ClotShot: case Defs.RocketShell: case Defs.TankShell: case Defs.FlakShell: case Defs.SkipShell: break;
                default: return false;
            }
            string landSrc = CreditTo(BulletSrc(b));
            switch (b.Kind)
            {
                case Defs.BoulderShot: LandBoulder(b); break;
                case Defs.ClotShot: LandClot(b); break;
                case Defs.RocketShell: RocketBurst(b); break;
                case Defs.TankShell: TankShellBurst(b); break;
                case Defs.SkipShell: SkipBurst(b, b.Life > 0f); break;  // (FlakCannon.cs)
                default: FlakAirburst(b); break;
            }
            dmgSrc = landSrc;
            return true;
        }

        readonly Dictionary<EnemyDef, Dictionary<string, string>> hitNames = new Dictionary<EnemyDef, Dictionary<string, string>>();

        /// A damage source's name for an enemy's attack, "Riot Captain (shield charge)": built once per enemy and attack
        /// (`what`, without brackets), not on every hit.
        string HitBy(EnemyDef def, string what)
        {
            Dictionary<string, string> names;
            if (!hitNames.TryGetValue(def, out names))
                hitNames[def] = names = new Dictionary<string, string>();
            string name;
            if (!names.TryGetValue(what, out name))
                names[what] = name = def.Name + " (" + what + ")";
            return name;
        }

        /// Mid-rush in Bladed Dive (BladedDive.cs).
        bool InBladedRun(int playerId)
        {
            for (int i = 0; i < bladedRuns.Count; i++)
                if (bladedRuns[i].Owner == playerId)
                    return true;
            return false;
        }

        /// Shots thrown in an arc (grenades, boulders, Gore Mortar clots, medkits): they fly over what's below and land.
        static bool Lobbed(byte kind) => kind == Defs.GrenadeShot || kind == Defs.BoulderShot || kind == Defs.ClotShot || kind == Defs.MedkitShot || kind == Defs.HoneyGlob || kind == Defs.FoamGlob;

        static bool Moddable(byte kind) => !Defs.IsEnemyShot(kind) && kind != Defs.GrenadeShot && kind != Defs.SwarmShot && kind != Defs.MedkitShot && kind != Defs.TreantSeed && kind != Defs.RepulsedShot && kind != Defs.Caltrop && kind != Defs.HoneyGlob && kind != Defs.FoamGlob && kind != Defs.TankShell && kind != Defs.RocketShell && kind != Defs.HorseArrow && kind != Defs.RodentShot && kind != Defs.Senbon && kind != Defs.PaperCrane && kind != Defs.BallistaBolt && kind != Defs.Beanbag;

        Bullet MakeBullet(int id, byte kind, int owner, V2 pos, V2 vel, float angVel, float life, bool fromBoss = false, float homing = 0f, Sfx? sound = null)
        {
            var b = new Bullet { Id = id, Kind = kind, Owner = owner, Pos = pos, Vel = vel, AngVel = angVel, Life = life, Life0 = life, FromBoss = fromBoss, Homing = homing, Radius = Defs.BulletRadius(kind), From = ShotFrom(owner, pos) };
            Player shooter;
            if (owner != 0 && Moddable(kind) && Players.TryGetValue(owner, out shooter))
                b.Radius *= shooter.Stats.ShotSizeMult;  // Magnum Rounds (every game knows everyone's upgrades, so it's the same size everywhere)
            Bullets[id] = b;
            if (owner == MyId && owner != 0 && kind != Defs.GrenadeShot && kind != Defs.MedkitShot)
                NoteShot(b);
            if (owner == 0 && kind != Defs.BottleShot && !FogHides(pos))  // (unheard from an unseen room, RoomFog.cs); (a bottle has its own whoosh, RiotBrains.cs)
                Sounds.Add(new SoundCue { Sfx = Sfx.EnemyShot, Quiet = QuietAt(pos) });  // quieter from across the arena (MeleeSounds.cs)
            else
            {
                var s = sound ?? ShotSound(kind, owner);
                if (s != DefaultShotSound(kind, owner))
                    b.SoundOverride = s;  // (the host sends it with Msg.Spawn: clients don't know the cast it came from)
                Sounds.Add(new SoundCue { Sfx = s, Ally = owner != MyId });
            }
            return b;
        }

        /// Set around an ability's SpawnBullet calls: the sound its shots make (Sfx.None: silent; the cast has its own). Without it,
        /// a shot spawned while casting is silent, and any other player's shot plays their weapon's sound (WeaponDef.Sound).
        internal Sfx? shotSfx;

        Sfx ShotSound(byte kind, int owner)
        {
            if (shotSfx.HasValue)
                return shotSfx.Value;
            if (casting && !firingWeapon)
                return Sfx.None;  // an ability's shot, not the weapon's (Mastery.cs BeginCast)
            return DefaultShotSound(kind, owner);
        }

        /// The sound a shot of this kind makes without an ability's say (shotSfx): what a client plays unless Msg.Spawn says otherwise.
        Sfx DefaultShotSound(byte kind, int owner)
        {
            if (kind == Defs.TurretShot || kind == Defs.MinionShot)
                return Sfx.ShotTurret;
            if (kind == Defs.NovaShot)
                return Sfx.ShotNova;
            if (kind == Defs.TreantSeed)
                return Sfx.ShotSeed;
            if (kind == Defs.HorseArrow)
                return Sfx.ShotBow;  // a Trojan Horse's arrow (TrojanHorse.cs)
            if (kind == Defs.TankShell)
                return Sfx.LitTankCannon;  // A Literal Tank's main gun (LiteralTank.cs, LitTankSoundBank.cs)
            if (kind == Defs.RocketShell)
                return Sfx.KnuckleRocket;  // a Rocket Drop rocket's thruster (RocketDrop.cs)
            if (kind == Defs.RodentShot)
                return Sfx.RodentSqueak;  // a Rodent Minigun rodent (RodentMinigun.cs, RodentSoundBank.cs)
            if (kind == Defs.Senbon)
                return Sfx.SenbonSeekersLaunch;  // a Senbon Seekers needle leaving the ring (SenbonSeekers.cs)
            if (kind == Defs.PaperCrane)
                return Sfx.HundredCranesLaunch;  // a crane peeling off the ring (a soft paper flick, throttled; HundredPaperCranes.cs)
            if (kind == Defs.AstralBolt)
                return Sfx.AstralProjectionBolt;  // the spirit's bolt, not the put-away weapon's sound (AstralProjection.cs)
            Player p;
            if (!Players.TryGetValue(owner, out p))
                return Sfx.ShotRifle;
            if (kind == Defs.StarShot && p.Weapon.Id == WeaponId.FumaShuriken)
                return Sfx.None;  // the Fuma's stolen stars flung back: the volley's one FumaLash is enough (FumaOrbit.cs ReleaseFumaMinis)
            return p.Weapon.Sound;  // WeaponDef.Sound
        }

        readonly List<int> scratchIds = new List<int>();
        readonly List<Enemy> scratchDead = new List<Enemy>();  // Collide's dead enemies
        readonly List<int> scratchOrbsGone = new List<int>();  // TickOrbs

        readonly List<Bullet> landed = new List<Bullet>();

        void ExplodeGrenade(Bullet b)
        {
            if (b.Incendiary)
            {
                IncendiaryBurst(b);  // an Incendiary gadget (Gadgets.cs)
                return;
            }
            if (b.GlSkip > 0)
            {
                GlSkipLast(b);  // the Grenade Launcher's (GrenadeLauncher.cs)
                return;
            }
            if (b.GlNade)
            {
                GlBlast(b);  // a Grenade gadget's (GrenadeLauncher.cs)
                return;
            }
            foreach (var e in FoesInCircle(b.Pos, b.Splash, by: b.Owner))
                HurtEnemy(e, b.Dmg, b.Owner);
            SpawnRing(Defs.DpsShot, b.Pos, b.Burst, 520f, 0.45f, b.Dmg * 0.12f, b.Owner);
            BroadcastFx(FxKind.Boom, b.Pos, Defs.BulletColor(Defs.GrenadeShot), b.Splash, 0.35f, Sfx.Explode);
            PropBlast(b.Pos, b.Splash, b.Owner);  // sets barrels off (Props.cs)
            GateLockBlast(b.Pos, b.Splash, b.Owner);  // and cracks a Warden gate's lock (Warden.cs)
        }

        void MoveBullets(float dt)
        {
            scratchIds.Clear();
            landed.Clear();
            wells.Clear();
            foreach (var e in Enemies.Values)
                if ((e.Type == EnemyType.GravityWell || e.Type == EnemyType.SmallWell) && !IsSpawning(e))
                    wells.Add(e);  // the Singularity's corner wells and a Graviton's Small Wells (Infall.cs)
            bool wellsUp = wells.Count > 0;
            bool lensUp = PrepareLenses();  // the Singularity's Lenses (Infall.cs)
            V2 wind = HeraldWind(WindDrift);  // the Storm Herald's Gale bends every bullet (Herald.cs)
            PrepareNinjaBullets(dt);  // Smoke Bombs and Fuma Shuriken loops (Ninja.cs)
            GatherDilators();  // Time Dilation (BossPerks.cs)
            PrepareWyvGales();  // the Wyvern Staff's gales slow enemy shots (WyvernStaff.cs)
            PrepareOracles();  // a Tortoise Oracle's circle slows enemy shots (TortoiseOracle.cs)
            PrepareArcBullets();  // the Arcanist's Kinetic Field and Grand Sigil rims (Arcanist.cs)
            // Bullets leave a little past the arena's edges, or stop dead at Narrow Pass's walls.
            V2 lo = ArenaMin, hi = ArenaMax, margin = new V2(Walled ? 0f : 40f, Walled ? 0f : 40f);
            lo -= margin;
            hi += margin;
            bool domesUp = AnyDome();  // Fortress's dome (Dome.cs)
            bool held = ArenaHeld, cells = HoldingCells.Count > 0;  // the fight paused while everyone's in a Holding Cell (HoldingCell.cs)
            foreach (var b in Bullets.Values)
            {
                b.Prev = b.Pos;  // (Enters: did it come in from outside a blocker this tick)
                b.HasPrev = true;
                if (held && !InCellZone(b.Pos))
                    continue;  // shots in the arena hold still
                if (b.AngVel != 0f && b.Kind != Defs.FumaStar)  // a Fuma Shuriken's AngVel only says which way it loops (Ninja.cs)
                    b.Vel = b.Vel.Rotated(b.AngVel * dt);
                if (b.Homing > 0f)
                    Steer(b, dt);
                BendToMaelstroms(b, dt);  // the Maelstrom card (host only: Magnet.cs)
                if (b.Senbon)
                    SteerSenbon(b, dt);  // a Senbon Seekers needle (host only: SenbonSeekers.cs)
                else if (b.Crane)
                    SteerCrane(b, dt);  // a Hundred Paper Cranes crane (host only: HundredPaperCranes.cs)
                else if (b.ArrayBlade)
                    SteerArrayBlade(b, dt);  // a Runic Array blade (host only: Arcanist.cs)
                else if (b.Kind == Defs.FireflyShot)
                    SteerFirefly(b, dt);  // a Sprite Staff sprite fluttering to an enemy (host only: KitWeapons.cs)
                else if (b.HomeOn != 0)
                    SteerSpear(b, dt);  // a Stonespear volley spear (host only: Stonespear.cs)
                else if (b.Talisman)
                    SteerTalisman(b, dt);  // an Ofuda Healing Talisman late in its flight (host only: Ofuda.cs)
                else if (b.ReturnTo != 0)
                    SteerReturnNeedle(b, dt);  // a needle flying back to heal (host only: AcupunctureNeedles.cs)
                if (wellsUp && b.Owner != 0 && !Lobbed(b.Kind))
                    PullIntoWells(b, dt);
                if (lensUp && b.Owner != 0 && !Lobbed(b.Kind) && !Defs.IsEnemyShot(b.Kind))
                    BendRoundLenses(b, dt);  // round a Lens's face (Infall.cs)
                float arc = ArcShotSpeed(b);  // 0: frozen on a Grand Sigil's rim (it doesn't age either)
                float oracle = OracleShotSpeed(b);  // (a slowed shot ages as slowly, so it keeps its reach)
                oracle *= DilationSpeed(b);  // Time Dilation (BossPerks.cs): slower, and ages as slowly
                b.Pos += b.Vel * (dt * SmokeSpeed(b) * WyvGaleSpeed(b) * oracle * arc * BubbleShotSpeed(b) * FtWaveSpeedMult(b));  // (the Bubble: MoveSwaps.cs; a stream weapon's wave slows as it goes: FlameStream.cs)
                GrowFtWave(b);
                if (!wind.IsZero && !Lobbed(b.Kind) && arc > 0f)
                    b.Pos += wind * dt;
                if (arc > 0f)
                    b.Life -= dt * oracle;
                if (domesUp && Defs.IsEnemyShot(b.Kind) && InDome(b.Pos))
                {
                    scratchIds.Add(b.Id);  // an enemy shot touching a dome is gone
                    if (IsHost)
                        pendingRemoved.Add(b.Id);  // the guests are told: their copy flies a round trip ahead (LeadEnemyShot) and can miss the dome
                    continue;
                }
                bool gone = b.Pos.X < lo.X || b.Pos.Y < lo.Y || b.Pos.X > hi.X || b.Pos.Y > hi.Y;
                if (cells && gone && CellSlotAt(b.Pos, 0f) >= 0)
                    gone = false;  // inside a Holding Cell's bars
                if (gone && InTrapdoorRoom(b.Pos))
                    gone = b.Pos.X < Trapdoors.FloorMin.X || b.Pos.Y < Trapdoors.FloorMin.Y || b.Pos.X > Trapdoors.FloorMax.X || b.Pos.Y > Trapdoors.FloorMax.Y;  // in the trapdoor room: its walls (Trapdoors.cs)
                if (gone && InPocket(b.Pos))
                    gone = b.Pos.X < Challenges.PocketMin.X - margin.X || b.Pos.Y < Challenges.PocketMin.Y - margin.Y || b.Pos.X > Challenges.PocketMax.X + margin.X || b.Pos.Y > Challenges.PocketMax.Y + margin.Y;  // in a challenge's pocket arena (Challenges.cs)
                if (b.Life <= 0f || gone)
                {
                    scratchIds.Add(b.Id);
                    if (Walled && b.Life > 0f)
                        AddFx(FxKind.Ring, b.Pos.Clamp(lo, hi), Defs.BulletColor(b.Kind), 7f, 0.18f);  // a spark on the wall
                    if (b.Burst > 0 && (b.Life <= 0f || b.Kind == Defs.RocketShell || b.Kind == Defs.SkipShell))
                        landed.Add(b);  // (a rocket or a skipping shell bursts at the arena's edge too: RocketDrop.cs, FlakCannon.cs)
                    if (IsHost && b.Life <= 0f && IsBallShot(b.Kind))
                        ballEnds.Add(b);  // a ball's burst, splash or crumble (BallCharge.cs)
                    if (IsHost && b.Life <= 0f && b.Kind == Defs.WaterJet)
                        FtWaveEnd(b);  // a water wave splashes where it ends (FlameStream.cs)
                    if (b.ShadowKunai)
                        ShadowKunaiLanded(b, b.Pos);  // a shadow kunai that missed marks where it stopped (host only: clients don't know which it was)
                }
            }
            foreach (int id in scratchIds)
                Bullets.Remove(id);
            if (IsHost)
                SettleBalls();  // the balls that ended (BallCharge.cs)
            // Host only (Burst is never set on clients): landed mortar bombs and grenades explode.
            foreach (var b in landed)
            {
                if (b.Kind == Defs.MedkitShot)
                {
                    LandMedkit(b);  // Medkit.cs
                    continue;
                }
                if (b.Kind == Defs.HoneyGlob)
                {
                    LandHoney(b);  // a honey puddle (HoneybeeStaff.cs)
                    continue;
                }
                if (b.Kind == Defs.FoamGlob)
                {
                    LandFoam(b);  // a lump of foam (HazardFoam.cs)
                    continue;
                }
                if (LandShell(b))
                    continue;
                if (CallShotLanded(b))
                    continue;  // a Soldier Calling weapon's shell, rocket or slug (SoldierCallings.cs)  // boulders, clots, rocket and tank shells, flak: a burst credited to the shot
                if (b.Talisman)
                {
                    TalismanBurst(b, null);  // a Healing Talisman bursts where its flight ends (Ofuda.cs)
                    continue;
                }
                if (b.Kind == Defs.BlastOfudaShot)
                {
                    PlaceBlastOfuda(b, null);  // a Blast Ofuda that hit nothing lands, lit (Ofuda.cs)
                    continue;
                }
                if (b.Bomblet)
                {
                    foreach (var e in FoesInCircle(b.Pos, b.Splash, b.Pos, by: b.Owner))
                        HurtEnemy(e, b.Dmg, b.Owner);
                    BroadcastFx(FxKind.Boom, b.Pos, Defs.BulletColor(Defs.FlakShell), b.Splash, 0.25f, Sfx.None);
                    PropBlast(b.Pos, b.Splash, b.Owner);
                    GateLockBlast(b.Pos, b.Splash, b.Owner);
                    continue;
                }
                if (b.Owner != 0)
                {
                    ExplodeGrenade(b);
                    continue;
                }
                SpawnRing(Defs.SmallShot, b.Pos, BurstShots(b.Burst), 125f, 8f, Defs.BulletDamage(Defs.SmallShot), 0, source: b.Source);  // a mortar bomb's ring (was 150), smaller on a full screen (EnemyAI.cs)
                BroadcastFx(FxKind.Boom, b.Pos, Defs.BulletColor(Defs.MineShot), 30f, 0.3f, Sfx.Hit);
            }
        }

        readonly List<Bullet> splashes = new List<Bullet>();

        /// Homing Rounds (2 turn per stack) cost 2.5% damage per point of turn: 5% a stack (was 10%).
        public const float HomingDamageCost = 0.025f;

        /// Weapons whose damage lands in an area (blasts, pools, the Implosion, the Vein Tether beam, the Leech
        /// Tendrils' arc, Storm Hammer's lightning). On them Homing Rounds don't bend shots: each stack makes the area 25% bigger instead, for
        /// the same damage cost.
        public static bool AreaWeapon(WeaponId w) => Defs.WeaponOf(w).AreaDesc != null;  // WeaponDef.AreaDesc
        public const float HomingAreaPerStack = 0.25f;
        public static float AreaMult(Player p) => AreaWeapon(p.Weapon.Id)
            ? (ConeWeapon(p.Weapon.Id) ? ConeNarrow(p) : 1f + HomingAreaPerStack * p.Stats.Homing / 2f) * p.Stats.ShotSizeMult : 1f;  // Magnum Rounds widen areas too  // Homing Rounds give 2 turn a stack

        /// Cone weapons (Chain Light, Leech Tendrils, the Air Cannon): Homing Rounds condense the cone instead,
        /// 15% narrower and 10% stronger a stack, so a wide cone for crowds or a focused one is a choice.
        public const float HomingConeNarrow = 0.15f, HomingConeFocus = 0.1f;
        public static bool ConeWeapon(WeaponId w) => Defs.WeaponOf(w).Cone;  // WeaponDef.Cone
        public static float ConeNarrow(Player p) => 1f - HomingConeNarrow * p.Stats.Homing / 2f;  // how wide the cone is, against its usual width
        public static float ConeFocus(Player p) => 1f + HomingConeFocus * p.Stats.Homing / 2f;    // how hard it hits, against usual
        static float HomingCost(Player p) => 1f - HomingDamageCost * p.Stats.Homing;
        const float HomingRange = 260f, HomingCone = 0.7f;  // only enemies within 260 px and ~45 degrees of the shot's path

        /// Homing Rounds: bend toward the nearest enemy close ahead, so near misses connect but a shot
        /// fired the wrong way doesn't turn around to find someone. Clients steer the same way with the
        /// enemies they see, and the host sends the exact course 20 times a second.
        void Steer(Bullet b, float dt)
        {
            Enemy best = null;
            bool late = b.Kind == Defs.SanguineShot;  // a Sanguine Orb only homes at the last moment, but hard
            float bestD = late ? SanguineHomeRange * SanguineHomeRange : HomingRange * HomingRange, cone = late ? 0.3f : HomingCone;
            V2 dir = b.Vel.Normalized();
            foreach (var e in Enemies.Values)
            {
                if (e.Spawning || e.SpawnT > 0f || e.Id == b.LastHit || e.Def.Xp == 0)
                    continue;
                V2 to = e.Pos - b.Pos;
                float d = to.LengthSq;
                if (d < bestD && to.X * dir.X + to.Y * dir.Y > cone * (float)Math.Sqrt(d))
                {
                    best = e;
                    bestD = d;
                }
            }
            if (best == null)
                return;
            float want = (best.Pos - b.Pos).Angle, have = b.Vel.Angle;
            float diff = MathX.WrapPi(want - have);
            float turn = Math.Max(-b.Homing * dt, Math.Min(b.Homing * dt, diff));
            b.Vel = b.Vel.Rotated(turn);
        }

        readonly List<Enemy> wells = new List<Enemy>();

        /// The Singularity's gravity wells bend players' shots into themselves, harder the closer
        /// they pass. Clients bend them the same way; the host sends the exact course.
        void PullIntoWells(Bullet b, float dt)
        {
            foreach (var w in wells)
            {
                float d = b.Pos.DistanceTo(w.Pos), range = w.Type == EnemyType.SmallWell ? SmallWellBendRange : WellPullRange;
                if (d > range)
                    continue;
                float want = (w.Pos - b.Pos).Angle, have = b.Vel.Angle;
                float diff = MathX.WrapPi(want - have);
                float rate = (2.5f + 12f * (1f - d / range)) * dt;  // hard: a shot near a corner is lost
                b.Vel = b.Vel.Rotated(Math.Max(-rate, Math.Min(rate, diff)));
                b.Pulled = true;
                return;  // one well at a time
            }
        }

        bool HealAllyHit(Bullet b)
        {
            foreach (var p in Players.Values)
            {
                float r = p.Def.BodyR + b.Radius;
                if (p.Id == b.Owner || p.Downed || (p.Hp >= p.MaxHp && b.WardAlly <= 0f) || b.Pos.DistanceSq(p.Pos) >= r * r)
                    continue;
                if (b.WardAlly > 0f)
                {
                    Ward(p, b.WardAlly);  // Mercy Cut's crescent (Lightbringer.cs)
                    LightMark(p, 2, 0f, false);
                    BroadcastSound(Sfx.LightWard);
                    return true;
                }
                if (Heal(p, b.HealAlly * (b.Dmg / 9f) * BondHeal(b, p), PlayerOrNull(b.Owner)) > 0f && b.Kind == Defs.KnightWave)  // (BondHeal: Blood Bond, HemomancerAlts.cs)
                {
                    LightMark(p, 1, 0f, false);  // a Lightbringer crescent (the only healing sword wave)
                    BroadcastSound(Sfx.LightHeal);
                }
                TransfusionCost(b);  // Transfusion Darts cost their healer (Hemomancer.cs)
                return true;
            }
            return false;
        }

        bool foamNow;  // (Collide: any Hazard Foam up this tick)

        void Collide()
        {
            scratchIds.Clear();
            // splashes and splits are NOT cleared here: hits outside the bullet loop (beams, orbs, sent wisps, chains,
            // melee) queue Explosive / Collapse / Swarm Rounds into them too, and they're spent below with the rest.
            frags.Clear();
            reflects.Clear();
            ricochets.Clear();
            hops.Clear();
            ResolveSwings();  // Knight melee hits land first, through the same on-hit effects as bullets
            string was = CreditTo("weapon");  // (the Hemomancer weapons below)
            ResolveBeams();   // then Vein Tether's beam ticks (Hemomancer.cs)
            ResolveGrasps();  // Leech Tendrils' holds
            dmgSrc = was;
            FindColCover();       // the Colossus's plates and pillars (Colossus.cs)
            FindQuarryCover();    // rubble piles and dropped slabs (QuarryFaction.cs)
            FindEclipseMoon();    // the Eclipse's moon (Eclipse.cs)
            FindMoonwards();      // Moonwards' moons (Penumbral.cs)
            foamNow = FoamUp();   // Hazard Foam's lumps (HazardFoam.cs)
            foreach (var b in Bullets.Values)
            {
                if (Lobbed(b.Kind) || b.Kind == Defs.FlakShell || b.Tossed)
                    continue;  // grenades, boulders, Gore Mortar clots, medkits, flak shells and tossed caltrops fly over enemies and land or burst where you aimed
                if (b.Kind == Defs.SkipShell)
                {
                    if (WorldStops(b))
                        skipStops.Add(b);  // it bursts on a wall; enemies, only where it comes down (FlakCannon.cs)
                    continue;
                }
                if (WorldStops(b))
                {
                    scratchIds.Add(b.Id);
                    if (b.Kind == Defs.RocketShell && b.Burst > 0)
                        RocketHits(b);  // a rocket bursts on the wall (RocketDrop.cs)
                }
                else if (!Defs.IsEnemyShot(b.Kind))
                    PlayerShotHits(b);
                else
                    EnemyShotHits(b);
            }
            RemoveStoppedShots();
            StopSkips();  // FlakCannon.cs
            SpendTalismans();  // Ofuda.cs
            SendReflects();
            SpawnRicochets();
            foreach (var hb in hops)
                FireflyHop(hb);  // KitWeapons.cs
            SpawnFragsAndBolts();
            SpendSplitsAndSplashes();
            KillDeadEnemies();
        }

        /// Level walls, props, rubble, the Colossus's cover and the moons: true if one stops this shot.
        bool WorldStops(Bullet b)
        {
            if (LayoutOn && SolidStops(b) && !WallBounce(b))
                return true;  // a wall or pillar stops every shot (LayoutRules.cs)
            if (LowWallStops(b))
                return true;  // a low wall stops a straight shot not fired from right behind it (LowWalls.cs)
            if (Props.Count > 0 && PropStops(b))
                return true;  // a crate takes an enemy shot; a barrel any shot (Props.cs)
            if (foamNow && FoamStops(b))
                return true;  // Hazard Foam stops every shot, both ways (HazardFoam.cs)
            if (quarryCover && QuarryCoverStops(b))
                return true;  // a rubble pile or a dropped slab stops shots both ways (QuarryFaction.cs)
            if (colCover != null && ColossusCoverStops(b))
                return true;  // cover stops shots both ways
            if (moonwards && MoonwardStops(b))
                return true;  // a Moonward's moon soaks players' shots (Penumbral.cs)
            if (moonEclipse != null && MoonStops(b))
                return true;  // the Eclipse's moon soaks players' shots
            return false;
        }

        /// A player's shot: Warden gate locks, healing an ally, or the first enemy it touches.
        void PlayerShotHits(Bullet b)
        {
            if (GateLockHit(b) || CellLockHit(b) || CageHit(b))
            {
                scratchIds.Add(b.Id);  // a Warden gate's gold lock, or a Holding Cell's padlock, takes it (Warden.cs, HoldingCell.cs)
                return;
            }
            if (b.Talisman || b.Kind == Defs.BlastOfudaShot)
            {
                if (b.Talisman ? TalismanTouches(b) : BlastOfudaTouches(b))
                    scratchIds.Add(b.Id);  // the Ofuda's charms: a talisman bursts on a teammate or an enemy, a Blast Ofuda sticks (Ofuda.cs)
                return;
            }
            if (b.Medicine)
            {
                if (NeedleTouches(b))
                    scratchIds.Add(b.Id);  // an Acupuncture Needle sticks in a hurt teammate; it flies through enemies (AcupunctureNeedles.cs)
                return;
            }
            if ((b.HealAlly > 0f || b.WardAlly > 0f) && HealAllyHit(b) || b.Kind == Defs.SanguineShot && CoatAlly(b))  // RefractThroughAlly: KitWeapons.cs; CoatAlly: Hemomancer.cs
            {
                scratchIds.Add(b.Id);
                return;
            }
            foreach (var e in AllFoes(by: b.Owner))  // (with PvP on, the other players too: Pvp.cs)
            {
                if (e.Id == b.LastHit || e.Id == b.PrevHit || DevourUnder(e) || GutwormUnder(e) || HeldUp(e) || FangBit(b, e))
                    continue;  // (the Devourer underground: shots pass over it; a Dragon Fang over what it has bitten: DragonFang.cs)
                float r = e.Radius + b.Radius;
                if (b.Pos.DistanceSq(e.Pos) < r * r)
                {
                    ShotHitsEnemy(b, e);
                    break;
                }
            }
        }

        /// A player's shot touching enemy e: a shield or mirror sends it back, else it hurts and its on-hit effects run.
        void ShotHitsEnemy(Bullet b, Enemy e)
        {
            if (b.Kind == Defs.RocketShell && b.Burst > 0)
            {
                RocketHits(b);  // a rocket bursts on the first enemy it touches, shield or not (RocketDrop.cs)
                scratchIds.Add(b.Id);
                return;
            }
            if (BlocksShot(e, b.Pos))
            {
                var guard = BrainOf(e.Type)?.Guard;
                if (guard != null)
                    guard.Shot(this, e, b);  // a shield's own: a Comb Shield leaks, a Parrier sends it back, a Grounder charges (its brain)
                else
                {
                    DuelGuardBounce(e, b);  // the Duelist's guard sends it back (Duelist.cs)
                    WearShield(e, b.Dmg);  // the shield takes it, and wears
                }
                scratchIds.Add(b.Id);
                return;
            }
            if (MirrorBounces(e, b))
            {
                scratchIds.Add(b.Id);  // a Mirrored elite sends it back (Variety.cs)
                return;
            }
            if (b.FromWeapon && b.LastHit == 0)
            {
                Player shooter;
                if (Players.TryGetValue(b.Owner, out shooter))
                {
                    shooter.Run.ShotsHit++;
                }
            }
            if (b.Kind == Defs.SanguineShot)
            {
                StartBloodCoat(b, e);  // it circles in and its hit lands when it has covered the enemy (Hemomancer.cs)
                scratchIds.Add(b.Id);
                return;
            }
            if (b.StunBack && e.Type == EnemyType.Warden)
                StunWarden(e);  // its own stun shot, parried back (Warden.cs)
            float hit = b.Dmg * NinjaHitMult(b.Owner, b.Kind, e) * PointBlankMult(b, e) * CrossfireMult(b, e) * RangeMult(b) * FanStunBonus(b, e);  // Kunai and ambush bonuses (Ninja.cs); the Scattergun up close and the Twin Rifle Auto's crossfire (Weapons.cs)
            dmgSrc = BulletSrc(b);  // (what the session recording credits the hit to)
            HurtEnemy(e, hit, b.Owner);
            dmgSrc = null;
            if (b.Breath)
                DragonBreathHit(b, e);  // the Double Barrel's shells loaded on the snap burn (DoubleBarrel.cs)
            if (b.TwinRound)
                TwinRifleHit(b, e);  // Twin Rifle hits load its Blowback (TwinBlowback.cs)
            foreach (var onHit in Classes.HitHooks)  // each class's KitDef.OnShotHit (BloodShotHit: Hemomancer shots drain, pool and drop orbs)
                onHit(this, b, e, hit);
            OnBulletHit(b, e);
            b.PrevHit = b.LastHit;
            b.LastHit = e.Id;
            if (b.Frags > 0)
                frags.Add(new Bullet { Pos = b.Pos, Vel = b.Vel, Owner = b.Owner, LastHit = e.Id, Frags = b.Frags, FragKind = b.FragKind,
                    FragDmg = b.FragDmg, FragSpeed = b.FragSpeed, FragLife = b.FragLife, FragSplash = b.FragSplash, FragSideways = b.FragSideways });
            if (b.Splash > 0f)
                splashes.Add(b);
            if (b.Pierce > 0)
                b.Pierce--;
            else
            {
                scratchIds.Add(b.Id);
                if (b.Bounces > 0 && !b.Bolts)  // a piercing shot flung bounce bolts instead
                    ricochets.Add(b);
                if (b.Hops > 0)
                    hops.Add(b);
            }
        }

        /// An enemy shot: summons, walls and wards first, then each player's shields, then the player.
        void EnemyShotHits(Bullet b)
        {
            if (b.Kind == Defs.HollowShot)
                return;  // a Duelist decoy's shot: harmless, it passes through everything (Duelist.cs)
            if (!Defs.Unblockable(b.Kind) && BlockedBySummons(b) || GuardStopsBullet(b))  // GuardStopsBullet: Stun.cs
            {
                scratchIds.Add(b.Id);
                return;
            }
            if (CloneMedicStops(b))
            {
                scratchIds.Add(b.Id);  // a Shadow Clone Medic steps into a shot aimed at its player, red aimed shots too (ShadowCloneMedics.cs)
                return;
            }
            if (PhalanxStops(b))
            {
                scratchIds.Add(b.Id);  // a Bone Phalanx's shields: everything from the front stops, red aimed shots too (BonePhalanx.cs)
                return;
            }
            if (VgDomeStops(b))
            {
                scratchIds.Add(b.Id);  // an Aegis Dome: enemy shots stop at its rim (Vowguard.cs)
                return;
            }
            if (BridgeStops(b))
            {
                scratchIds.Add(b.Id);  // a Drawbridge's rail: everything stops there, red aimed shots too (Drawbridge.cs)
                return;
            }
            if (GaleStops(b))
            {
                scratchIds.Add(b.Id);  // a Gale Wall: everything stops in its lens, red aimed shots too, and charges it (GaleWall.cs)
                return;
            }
            if (GlassStops(b))
            {
                scratchIds.Add(b.Id);  // a Sanctum Glass: every enemy shot that touches it turns into a healing mote (SanctumGlass.cs)
                return;
            }
            if (WardStops(b))
            {
                scratchIds.Add(b.Id);  // a Water Ward drop eats it and bursts into mist (WaterWard.cs)
                return;
            }
            if (WallStops(b))
            {
                scratchIds.Add(b.Id);  // a Blood Wall: everything stops there, red aimed shots too (BloodWall.cs)
                return;
            }
            if (GroveStops(b))
            {
                scratchIds.Add(b.Id);  // a Bamboo Grove's fence: enemy shots stop on it (BambooGrove.cs)
                return;
            }
            if (CoverStops(b))
            {
                scratchIds.Add(b.Id);  // a Deployable Cover: every enemy shot stops on its plates and wears it (DeployableCover.cs)
                return;
            }
            if (HorseStops(b))
            {
                scratchIds.Add(b.Id);  // a Trojan Horse: every enemy shot that touches it stops there and wears it (TrojanHorse.cs)
                return;
            }
            if (TuskerStops(b))
            {
                scratchIds.Add(b.Id);  // a Tidal Tusker: enemy shots that reach the elephant stop there and wear it (TidalTusker.cs)
                return;
            }
            if (DecoyStops(b))
            {
                scratchIds.Add(b.Id);  // a Decoy Dummy: every enemy shot that touches it stops there and wears it (DecoyDummy.cs)
                return;
            }
            foreach (var p in Players.Values)
            {
                if (p.Downed || p.SwallowT > 0f || SacOn(p))
                    continue;  // (inside the Devourer, out of reach; Sacrificial Ritual: shots pass through, SacrificialRitual.cs)
                if (PsOn(p))
                {
                    if (PsShotHits(p, b))
                        break;  // Possess: the enemy you're in, or your statue (Possess.cs)
                    continue;
                }
                if (ShieldsStop(p, b))
                    break;
                float r = p.Def.HitR + b.Radius;
                DodgedShot(p, b, r);  // a perfect dodge (PerfectDodge.cs)
                if (b.Pos.DistanceSq(p.Pos) < r * r)
                {
                    ShotHitsPlayer(p, b);
                    break;
                }
                TryGraze(p, b, r);  // skimmed past: charges their ultimate (Graze.cs)
            }
        }

        /// Player p's parry, Shield Wall, Last Stand, Bulwark, Blood Shell, Aeroaegis, barrier: true if one stopped the shot.
        bool ShieldsStop(Player p, Bullet b)
        {
            bool blockable = !Defs.Unblockable(b.Kind);
            if (ArmStops(p, b))
                return true;  // Iron Armadillo: shots ricochet off the shell (IronArmadillo.cs)
            if (BubbleStops(p, b))
                return true;
            if (MaelstromCatches(p, b))
                return true;  // the Maelstrom: caught, it circles you (Maelstrom.cs)  // the Bubble: a shot that crawls through the dome to you hits it instead (MoveSwaps.cs)
            if (p.ParryActive && p.Stats.Parry == ParryKind.Shield && InParryArc(p, b.Pos, b.Radius))
            {
                // The parry stops anything in front of it, even shots barriers can't.
                scratchIds.Add(b.Id);
                MagmaParried(b);  // (no lava at your feet: QuarryFaction.cs)
                bool perfect = PerfectNow(p);
                if (perfect)
                    OpenUp(ShooterOf(b));  // the shooter is left open (PerfectDodge.cs)
                bool sentBack = ParryHit(p, b.Dmg, b.Pos);
                if (b.Kind == Defs.BottleShot)
                    return true;  // a bottle just smashes on the shield: never sent back (it shatters as it goes)
                if (sentBack &&!(perfect && FumaSteal(p, b)))  // perfect parry (a needle) or Mirror Guard (an arcane bolt): sent back; the Fuma's Orbit stance keeps it (FumaOrbit.cs)
                    reflects.Add(new Bullet { Pos = b.Pos, Vel = b.Vel, Owner = p.Id, Dmg = p.Stats.ReflectMult, StunBack = b.Kind == Defs.StunShot || b.Kind == Defs.TaserBolt || b.Kind == Defs.StingBolt, Kind = perfect ? Defs.ParryNeedle : Defs.ArcaneShot });
                return true;
            }
            if (p.WallUp && WallCovers(p, b.Pos, b.Radius, out int plate))
            {
                scratchIds.Add(b.Id);  // Shield Wall: stops everything from the front, red aimed shots included
                if (p.WallReflect)
                    reflects.Add(new Bullet { Pos = b.Pos, Vel = b.Vel, Owner = p.Id });
                WearWall(p, plate, b.Dmg, b.Pos);  // every shot wears a plate, not only a boss's
                return true;
            }
            if (p.StandOn && StandBlocks(p, b))
            {
                scratchIds.Add(b.Id);  // Last Stand: stops everything from the front, red aimed shots too, and you take a tenth of it (LastStand.cs)
                StandHit(p, b);
                return true;
            }
            if (VgBlocks(p, b))
            {
                scratchIds.Add(b.Id);  // the Vowguard's shield: small shots at its front stop (Vowguard.cs)
                VgBlockHit(p, b);
                return true;
            }
            if (BulwarkBlocks(p, b))
            {
                scratchIds.Add(b.Id);  // the Bulwark Barrier: everything at your front half stops, red aimed shots too (BulwarkBarrier.cs)
                BulwarkHit(p, b);
                return true;
            }
            if (p.ShellOn && Enters(b, p, ShellRadius))
            {
                scratchIds.Add(b.Id);  // Blood Shell: stops everything, red aimed shots too, and bills its owner (BloodShell.cs)
                ShellHit(p, b);
                return true;
            }
            if (blockable && NsBlocks(p, b))
            {
                scratchIds.Add(b.Id);  // the Needle Swarm: a needle in the ring takes the shot and breaks (NeedleSwarm.cs)
                NsBlockHit(p, b);
                return true;
            }
            if (blockable && p.AegisT > 0f && Enters(b, p, AegisRadius))
            {
                reflects.Add(new Bullet { Pos = b.Pos, Vel = b.Vel, Owner = p.Id, Dmg = p.AegisReflectMult, Kind = Defs.ArcaneShot });  // Aeroaegis
                scratchIds.Add(b.Id);
                p.AegisHp -= BlockerWear(b);
                if (p.AegisHp <= 0f)
                    p.AegisT = 0f;
                return true;
            }
            if (blockable && p.BarrierT > 0f && Enters(b, p, p.BarrierRadius))
            {
                scratchIds.Add(b.Id);
                if (p.BarrierReflect)
                    reflects.Add(new Bullet { Pos = b.Pos, Vel = b.Vel, Owner = p.Id });
                p.BarrierHp -= BlockerWear(b);
                BarrierHot(p, b.Dmg * EnemyDamageScale(Math.Max(1, Wave)));  // (Barrier.cs)
                if (p.BarrierHp <= 0f)
                    p.BarrierBroke = true;  // shattered: it goes off on its next tick (not here, in the middle of the shots)
                return true;
            }
            return false;
        }

        /// An enemy shot touching player p: it hurts unless they're invulnerable; a Lightning Rod grounds it; stun shots stun.
        void ShotHitsPlayer(Player p, Bullet b)
        {
            // Invulnerable players (dash, recent hit) let bullets pass through, unless a Lightning Rod grounds them:
            // then it's used up and calls its bolt whether it hurt or not (LightningRod.cs).
            bool grounded = p.RodT > 0f;
            if (grounded && p.InvulnT > 0f)
            {
                scratchIds.Add(b.Id);
                RodShot(p, b, 0f);
            }
            else if (p.InvulnT <= 0f)
            {
                if (JuggOn(p))
                    JuggShot(p, b);  // the suit's armour takes it and throws flak back (Juggernaut.cs)
                else
                {
                    Damage(p, b.Dmg, ShotSource(b));
                    if (b.Kind == Defs.PierceShot && lastTaken > 0f)
                        p.InvulnT = p.HitGraceT = Math.Max(p.InvulnT, D(DiffKnob.HitGrace) * RedShotGrace);  // a red shot's hit: longer grace, so a second red shot of the volley can't follow it straight in
                }
                scratchIds.Add(b.Id);
                if (grounded)
                    RodShot(p, b, p.DevGod ? b.Dmg * EnemyDamageScale(Math.Max(1, Wave)) * (1f - RodCut) : lastTaken);  // (the preview's god mode takes nothing: show what it would have)
                if (b.Kind == Defs.BottleShot && !p.Downed && lastTaken > 0f)
                    BleedCut(p);  // the glass cuts: a short bleed (WardenFaction.cs)
                if (NetInAir != null)
                    return;  // (nothing stuns you while the Warden's net is on its way: WardenNet.cs)
                if (b.Kind == Defs.StunShot && !p.Downed)
                {
                    p.StunT = StunTime;  // the Warden's stun shot: stuck for 1 s (Warden.cs)
                    BroadcastFx(FxKind.Spark, p.Pos, Defs.BulletColor(Defs.StunShot), 30f, 0.35f, Sfx.SpellZap);
                }
                else if ((b.Kind == Defs.TaserBolt || b.Kind == Defs.StingBolt) && !p.Downed)
                {
                    p.StunT = StunTime;  // a Taser Guard's Fork Bolt, a Stinger's dart: the same stun (WardenFaction.cs)
                    BroadcastFx(FxKind.TaserHit, p.Pos, p.Pos + b.Vel.Normalized(), Defs.BulletColor(b.Kind), 1f, 0.7f, Sfx.SpellZap);
                }
            }
        }

        /// Shots stopped this step go, with their removal effects.
        void RemoveStoppedShots()
        {
            foreach (int id in scratchIds)
            {
                Bullet b;
                if (!Bullets.TryGetValue(id, out b))
                    continue;
                RemovedFx(b);
                KillBullet(id);
            }
        }

        /// Parried and reflected shots go back as needles or arcane bolts.
        void SendReflects()
        {
            foreach (var rb in reflects)
            {
                Player owner;
                if (!Players.TryGetValue(rb.Owner, out owner))
                    continue;
                var warden = rb.StunBack ? TheWarden() : null;
                V2 back = warden != null ? (warden.Pos - rb.Pos).Normalized() : -rb.Vel.Normalized();  // a parried stun shot goes straight back at the Warden
                // A perfect parry's shot goes back as a fast white needle (Parry.cs); Mirror Guard and Aeroaegis keep the arcane bolt.
                bool needle = rb.Kind == Defs.ParryNeedle;
                var shot = SpawnBullet(needle ? Defs.ParryNeedle : Defs.ArcaneShot, rb.Pos, back * (needle ? NeedleSpeed : 520f), 0f, (warden != null ? 2.5f : 1f) * (needle ? 520f / NeedleSpeed : 1f),
                    12f * owner.Stats.DmgMult * (rb.Dmg > 0f ? rb.Dmg : 1f), rb.Owner);
                shot.StunBack = rb.StunBack;
            }
        }

        /// Ricochet: the bullet carries on toward the nearest other enemy.
        void SpawnRicochets()
        {
            foreach (var rb in ricochets)
            {
                if (rb.Struck != null)
                {
                    RubberBounce(rb);  // a Riot Repeater ball has its own way of bouncing (RiotRepeater.cs)
                    continue;
                }
                Enemy next = BounceTarget(rb.Pos, rb.LastHit);
                if (next == null)
                    continue;
                float speed = Math.Max(400f, rb.Vel.Length);
                V2 dir = (next.Pos - rb.Pos).Normalized();
                var nb = SpawnSecondary(rb.Kind, rb.Pos, dir * speed, 0.8f, rb.Dmg * RicochetMult, rb.Owner, rb.Homing);
                nb.LastHit = rb.LastHit;
                nb.Pierce = 0;
                nb.Bounces = rb.Bounces - 1;
                nb.Splash = rb.Splash;
                nb.Chain = rb.Chain;
                nb.Shock = rb.Shock;
                nb.SlowAmt = rb.SlowAmt;
            }
        }

        /// Fragments from Frost Lance, Railgun and Fireball hits, and bounce bolts.
        void SpawnFragsAndBolts()
        {
            foreach (var f in frags)
            {
                float baseAng = f.Vel.Angle, offset = RandAngle();
                for (int i = 0; i < f.Frags; i++)
                {
                    float a = f.FragSideways
                        ? baseAng + (i % 2 == 0 ? 1f : -1f) * (MathX.Pi / 2f - 0.25f * (i / 2))  // pairs out to either side, fanning forward
                        : offset + MathX.Tau * i / f.Frags;
                    V2 d = V2.FromAngle(a);
                    var nb = SpawnSecondary(f.FragKind, f.Pos + d * 6f, d * f.FragSpeed, f.FragLife, f.FragDmg, f.Owner);
                    nb.LastHit = f.LastHit;
                    nb.Splash = f.FragSplash;
                    if (f.FragKind == Defs.GrenadeShot)  // lobbed bomblets: they fly over enemies and pop where they land
                    {
                        nb.Bomblet = true;
                        nb.Burst = 1;
                    }
                }
            }

            // Bounce bolts (Ricochet on hits that can't bounce): from the enemy hit to the nearest other one.
            foreach (var bb in bolts)
            {
                Enemy next = BounceTarget(bb.Pos, bb.LastHit);
                if (next == null)
                    continue;
                V2 dir = (next.Pos - bb.Pos).Normalized();
                // A fresh bolt still flies with Velocity Rounds and Overcharge; its damage already carries Homing Rounds' cost.
                float speed = 650f, life = 0.8f;
                Player owner;
                if (Players.TryGetValue(bb.Owner, out owner))
                {
                    speed *= owner.Stats.ShotSpeedMult;
                    if (owner.OverchargeT > 0f)
                    {
                        speed *= OverchargeShot;
                        life /= OverchargeShot;
                    }
                }
                var nb = SpawnSecondary(Defs.BoltShot, bb.Pos, dir * speed, life, bb.Dmg, bb.Owner);
                nb.LastHit = bb.LastHit;
                nb.Pierce = 0;
                nb.Bounces = bb.Bounces;  // more stacks: it bounces on as an ordinary ricochet
            }
            bolts.Clear();
        }

        /// Swarm Rounds splinters, and flak and Collapse Rounds splashes (60% damage near the impact).
        void SpendSplitsAndSplashes()
        {
            foreach (var sp in splits)
            {
                Enemy hit;
                if (TryFoe(sp.LastHit, out hit) && hit.Hp > 0f && BounceTarget(sp.Pos, sp.LastHit, SwarmAloneReach) == null)
                {
                    HurtEnemy(hit, sp.Dmg * sp.Pierce * SwarmAloneShare, sp.Owner);  // alone (a boss): the splinters bite the enemy hit
                    continue;
                }
                SpawnRing(Defs.SwarmShot, sp.Pos, sp.Pierce, 520f, 0.35f, sp.Dmg, sp.Owner, 6f, lastHit: sp.LastHit);
            }

            // Flak shells (and Collapse Rounds) hurt everything near the impact, at 60% damage.
            foreach (var b in splashes)
            {
                foreach (var e in FoesInCircle(b.Pos, b.Splash, b.Pos, by: b.Owner))
                    if (e.Id != b.LastHit)
                        HurtEnemy(e, b.Dmg * 0.6f, b.Owner);
                bool loud = b.Kind == Defs.FlakShell || b.Kind == Defs.TankShell;  // (A Literal Tank's shells: LiteralTank.cs)
                if (loud || !SplashFxNearby(b))
                    BroadcastFx(FxKind.Boom, b.Pos, Defs.BulletColor(b.Kind), b.Splash, b.Kind == Defs.TankShell ? 0.7f : 0.3f, loud ? Sfx.Explode : Sfx.None);
                PropBlast(b.Pos, b.Splash, b.Owner);
                if (b.Hellfire > 0)
                    HellfireGround(b);  // a Calling demon's fireball (Callings.cs)
                CallShotBurst(b);  // a Siege Cannon shell's knockback (SoldierCallings.cs)
            }
            splits.Clear();
            splashes.Clear();
        }

        /// Every enemy at 0 health dies: its kill effects, rewards and drops.
        void KillDeadEnemies()
        {
            var dead = scratchDead;
            dead.Clear();
            foreach (var e in Enemies.Values)
                if (e.Hp <= 0f)
                    dead.Add(e);
            foreach (var e in dead)
                if (StillIn(e))  // (a boss's death can clear its adds first: those go without a kill or reward)
                    EnemyDied(e);
        }

        /// One enemy's death: kill hooks, records, healing, score, XP, gold, vectors, orbs and its death effect.
        void EnemyDied(Enemy e)
        {
            if (TurretStandInDown(e))
                return;  // a room turret's stand-in: the turret is wrecked, no kill or reward (RoomTurretStandIn.cs)
            if (IronBallDown(e))
                return;  // the Warden's iron ball shot apart: no kill or reward (WardenBall.cs)
            GuardDown(e);  // one of a placed room's guards; the last one turns it on (BuffRooms.cs)
            PortalSealed(e);  // a spawn portal shot closed: the rest of its burst is cancelled (SpawnPortals.cs)
            DecoyShatter(e);  // a Duelist's masquerade decoy shot down bursts into a ring (Duelist.cs)
            MummerDied(e);    // a Mummer's copies vanish with it; a copy shot down just puffs (CourtFaction.cs)
            NonShooterDeath(e);  // a Floor Mine (NonShooters.cs, Turnkey.cs)
            CameraDown(e);  // a Security Camera's last backup and its wreck (SecurityCamera.cs)
            SeededKill(e);  // a Sprite Staff seed in it frees a sprite (KitWeapons.cs)
            SpreadVenom(e);  // Poison Dart's venom jumps to the enemies around it (PoisonDart.cs)
            ReturnNeedles(e);  // Bloodletting needles in it fly back to heal (AcupunctureNeedles.cs)
            HoneyHarvest(e);  // dying in honey bursts into bees (HoneybeeStaff.cs)
            foreach (var onKill in Classes.KillHooks)  // each class's KitDef.OnKill
                onKill(this, e);
            bool bossReward = OnEnemyKilled(e);
            if (bossReward)
            {
                GradeBoss();  // BossGrades.cs
                BossRecord(e);  // everyone's profile (RunSaves.cs)
                SoulTitheBoss();  // Soul Tithe (BossPerks2.cs)
            }
            KillEffects(e);
            var killer = PlayerOrNull(e.LastHitBy);
            if (killer != null && e.Def.Xp > 0)
            {
                killer.Run.Kills++;
                NoteKill(killer, e.Type);
                if (e.Elite)
                    killer.Run.EliteKills++;
                if (e.Def.IsBoss)
                    killer.Run.BossKills++;
            }
            if (HasTrait(e, EliteTrait.CoreCarrier))
                DropCores(e);  // CoreDrops.cs
            if (killer != null && e.Def.Xp > 0 && (OnPathOf(PathId.BloodMoon) || FloorAt(killer.Pos) == PathId.BloodMoon))
                Heal(killer, Paths.BloodMoonHeal(Wave), null, "Blood Moon");  // Blood Moon: the hunt keeps you alive
            else if (killer != null && e.Def.Xp > 0 && Has(RunMod.Bloodlust))
                Heal(killer, Paths.BloodMoonHeal(Wave), null, "Bloodlust");
            Score += (int)Math.Round(e.Score * (e.Elite ? 3 : 1) * PathBonus * FloorBonusAt(e.Pos) * FlowMult(killer));  // (Flow.cs)
            FlowKilled(killer, e);
            GrantXp(KillXp(e) * (e.Elite ? EliteXp : 1f) * DifficultyXpScale(e) * PathBonus * FloorBonusAt(e.Pos) * ZombieXpScale(e));  // (Zombie Infection splits it over the horde)
            MaybeRise(e, killer);  // Zombies.cs
            if (ExpandingOn)
                DropCoins(e);  // Coins.cs: gold lies on the ground as coins that never despawn
            else if (OnPathOf(PathId.Bazaar) || ServiceRooms)
                GrantKillVectors(e);  // Shop.cs
            MomentumKill(killer, e);  // DPS role passive (Momentum.cs)
            OniKill(killer, e);  // an Oni Mask kill adds time (OniMask.cs)
            if (e.Def.Xp > 0)
                PackKill(killer);  // the Wolf Whistle's pack grows (WolfPack.cs)
            DropOrbs(e, bossReward);
            DeathFx(e, e.Pos);
            Enemies.Remove(e.Id);
        }

        float tickDt = 1f / 60f;

        /// Blockers hold for their full duration against regular waves; only bosses' bullets wear them down.
        static float BlockerWear(Bullet b) => b.FromBoss ? b.Dmg : 0f;

        /// Did this bullet just come in from outside the circle? Bullets that started inside
        /// (fired from within a barrier or wall) pass through, so a blocker can't smother a shooter.
        bool Enters(Bullet b, V2 center, float radius) => Enters(b, center, center, radius);

        /// Round a player, who carries the circle along: walking at a shot takes the circle past it between two ticks, and it came in all the same.
        bool Enters(Bullet b, Player p, float radius) => Enters(b, p.Pos, p.ShotsWas, radius);

        /// `was`: where the circle stood at the last tick's shots (Player.ShotsWas, Minion.ShotsWas).
        bool Enters(Bullet b, V2 center, V2 was, float radius)
        {
            float r = radius + b.Radius;
            if (b.Pos.DistanceSq(center) >= r * r)
                return false;
            V2 before = b.HasPrev ? b.Prev : b.Pos - b.Vel * tickDt;  // its real last spot: slowed (parry slow, smoke) or frozen shots move less than Vel (fired this tick: a guess)
            if (!b.HasPrev || was.FartherThan(center, BlockerStep))
                was = center;  // (a blink, or only just here: shots it lands on were inside)
            return before.DistanceSq(was) >= r * r;
        }

        const float BlockerStep = 60f;  // px: further than this in one tick is no walk or dash

        /// A boss that takes no damage right now (making its entrance, changing phase, the Queen up in a dive, the Lich guarded...);
        /// the Singularity's split is checked on its own (SingImmune), since its shards pass hits to the core.
        bool BossImmune(Enemy e) =>
            e.Def.IsBoss && e.SpawnT > 0f || WardenImmune(e) || QueenImmune(e) || ReaperImmune(e) || ColossusImmune(e) || LichImmune(e) || DuelImmune(e) || HeraldImmune(e) || DevourImmune(e) || EclipseImmune(e);

        /// All damage to enemies goes through here so marks and other modifiers apply.
        void HurtEnemy(Enemy e, float dmg, int attacker)
        {
            if (DrillShieldsHit(e, attacker))
                return;  // another player's drill target (DrillGame.cs)
            if (e.Stand != null)
            {
                PvpHurt(e.Stand, dmg * PvpHitMult(e, e.Stand, attacker), attacker);  // a player's stand-in: PvP (Pvp.cs)
                return;
            }
            if (e.Dormant)
                WakeHit(e);  // a sleeping group hit from the doorway wakes (DormantGroups.cs)
            if (SoulBound(e))
                return;  // immune until its twin is brought down to match
            if (ShardPassesHit(e, dmg, attacker))
                return;  // a Singularity shard: the core takes it (Singularity.cs)
            if (BossImmune(e) || (SingImmune(e) && !shardPass) || GutwormUnder(e) || HeldUp(e))
                return;  // a boss changing phase, the Queen up in a dive, the Singularity split, the Lich guarded, a Rioter over a Thug's head (ThugToss.cs)
            if (ColossusDazed(e))
                dmg *= ColDazeMult;  // it charged into a plate (Colossus.cs)
            if (ColossusBreakHit(e, dmg))
                return;  // staggered: the hit fills its Break meter instead (Colossus.cs)
            if (!DualReaperHit(e, ref dmg))
                return;  // the Dual Reaper's shield took it (Reapers.cs); otherwise its armor, or its open window
            if (DuelOpen(e))
                dmg *= DuelOpenMult;  // a parried salute left the Duelist open (Duelist.cs)
            if (EclipseExposed(e))
                dmg *= TotalityMult;  // the Eclipse's Totality (Eclipse.cs)
            if (NovaLit(e))
                dmg *= NovaLitMult;  // a Nova with its fuse lit (Penumbral.cs)
            if (HookIsOpen(e))
                dmg *= HookOpenMult;  // a Hook Thrower that just missed (NonShooters.cs)
            if (RiotShieldBroken(e))
                dmg *= RiotBrokenMult;  // its shield's gone (WardenFaction.cs)
            if (SoldierCharging(e))
                dmg *= SoldierArmor;  // a charging Soldier's armour (HiveBees.cs)
            dmg *= ThugHitMult(e);  // a Thug: braced for its charge, dazed on a wall, tougher the more it's hurt (ThugPunch.cs)
            if (e.Type == EnemyType.RiotCaptain && e.Phase == CapDazed)
                dmg *= CaptainDazedMult;  // ran into a wall (RiotCaptain.cs)
            if (WardenExposed(e))
                dmg *= ExposedMult;  // blinded by its own searchlight (Warden.cs)
            if (WardenShieldBroken(e))
                dmg *= RiotBrokenMult;  // its riot shield's broken this riot turn (Warden.cs)
            if (attacker > 0 && Has(RunMod.GlassCannon))
                dmg *= Modifiers.GlassCannonDealt;
            dmg *= SallyMult(attacker);  // Sally Forth, out of a Trojan Horse (TrojanHorse.cs)
            dmg *= HonourMult(attacker);  // Point of Honour, after a perfect parry (BossPerks.cs)
            Player perkHolder = attacker > 0 && !staticArcing ? PlayerOrNull(attacker) : null;
            dmg *= FlourishMult(perkHolder);  // Flourish: every third hit (BossPerks2.cs)
            dmg *= WarDmgMult(attacker);  // standing at a War Standard (KnightBanners.cs)
            dmg *= OniDmgMult(attacker);  // wearing an Oni Mask (OniMask.cs)
            if (casting)
            {
                dmg *= castPower;
                castHits++;
            }
            if (e.MarkT > 0f)
                dmg *= e.MarkMult;
            dmg *= BrittleDmgMult(e);  // cracked by earth (Brittle.cs)
            dmg *= OpenedMult(e);  // left open by a perfect parry (PerfectDodge.cs)
            dmg *= AirMult(e, attacker);  // thrown in the air (Launch.cs)
            if (e.IceT > 0f && IceFrozen(e))
                dmg *= e.IceMult;  // the mastered Blood Freeze (BloodFreeze.cs)
            if (attacker > 0)
                dmg *= LitMult(e);  // in a Searchlight (Stun.cs)
            if (Hungry(e))
            {
                e.Hp = Math.Min(e.MaxHp, e.Hp + dmg * 0.5f);  // the Devourer feeds on your shots
                return;
            }
            if (!DevourHit(e, ref dmg, attacker))
                return;  // into the Devourer's Maw: it fed on that (Devourer.cs)
            if (!PriestHit(e, ref dmg))
                return;  // into a Maw Priest's maw: it fed on that (LarderFaction.cs)
            dmg = SoakBubble(e, dmg, attacker);  // a Shielded elite's bubble takes it first (Variety.cs)
            if (dmg <= 0f)
            {
                e.Flash = 0.06f;
                return;
            }
            Player p;
            if (Players.TryGetValue(attacker, out p))
            {
                var s = p.Stats;
                if (IsHunted(p))
                    dmg *= Modifiers.HuntedDamage;  // Hunted: the quarry hits twice as hard (Modifiers.cs)
                dmg *= BloodDamageMult(p);   // Blood Price
                dmg *= TitheOutput(p);       // Vein Tithe: 40% less while you hold the arena (VeinTithe.cs)
                dmg *= LateDamageMult(p);    // Totality (LateLoot.cs)
                if (s.ExecuteBonus > 0f && e.Hp < e.MaxHp * ExecuteBelow)
                    dmg *= 1f + s.ExecuteBonus;
                if (s.SlowedBonus > 0f && e.SlowT > 0f && e.SlowMult < 1f)  // Graviton Rounds: slowed enemies take more
                    dmg *= 1f + s.SlowedBonus;
                LateLootHit(p, e);  // the last six bosses' on-hit legendaries (LateLoot.cs)
                if (DroneCount(p) > 0 && e.Def.IsBoss)
                    DroneOnBossHit(p, e);  // Hive Drones: a sting every few seconds while you hit a boss (QueenLoot.cs)
                if (s.BroodChance > 0f && e.Def.IsBoss && p.BroodCd <= 0f)  // Brood Mother: hitting a boss brings turrets
                {
                    p.BroodCd = BroodBossEvery;
                    p.BroodDue = 1;  // spawned in TickPlayers (this can run inside the minion loop); one whatever the stacks: turrets don't scale with your weapon
                }
                if (s.ReapBossBonus > 0f && e.Def.IsBoss && e.Hp < e.MaxHp * FinalReapBossBelow)
                    dmg *= 1f + s.ReapBossBonus;  // Final Reap: a boss near its end (ReaperLoot.cs)
                if (s.CritChance > 0f && rng.NextDouble() < s.CritChance)
                    dmg *= 2f;
                if (s.Lifesteal > 0f && !p.Downed)
                {
                    float heal = Math.Min(s.Lifesteal, p.LifestealPool);
                    p.LifestealPool -= heal;
                    p.Hp = Math.Max(p.Hp, Math.Min(p.HealCap, p.Hp + heal));
                }
                if (s.SlowOnHit > 0f)
                {
                    Slow(e, 2f, 1f - s.SlowOnHit);
                }
                dmg += CounterHit(p, e);  // it was winding up (CounterHits.cs)
                e.LastHitBy = attacker;
                CreditDealt(p, Math.Min(dmg, Math.Max(0f, e.Hp)));
                if (e.Def.IsBoss)
                    p.Run.BossDamage += Math.Min(dmg, Math.Max(0f, e.Hp));
                p.Run.BiggestHit = Math.Max(p.Run.BiggestHit, dmg);
                BloodLifesteal(p, e, Math.Min(dmg, Math.Max(0f, e.Hp)));
            }
            if (WardenArmorTakes(e, ref dmg))
            {
                e.Flash = 0.06f;
                return;  // the Warden's last-stand armor took it all (Warden.cs)
            }
            if (DomainStores(e, dmg))
                return;  // held in My Domain's stopped time: stored, landing as it lets go (MyDomain.cs)
            RuinStore(e, dmg);  // Sigil of Ruin's mark stores its share (SigilOfRuin.cs)
            if (e.Type == EnemyType.SecurityCamera)
                dmg = CameraHit(e);  // every hit is one of its six (SecurityCamera.cs)
            ReapingHit(p, e, dmg);  // Reaping: a finishing blow on a low enemy (BossPerks2.cs)
            e.Hp -= dmg;
            e.Flash = 0.06f;
            StaticChargeHit(perkHolder, e, dmg);  // Static Charge: a rested hit arcs on (BossPerks2.cs)
            if (p != null && p.Stats.ReapBelow > 0f)
                FinalReap(p, e);  // a phantom scythe finishes it off (ReaperLoot.cs)
        }

        // Explosive and Collapse Rounds blow up on every hit: a fast weapon on a boss would stack a dozen blasts a second
        // on one spot (a white blob, and an effect message each). The damage always lands; the blast is only shown
        // if no blast of the same kind has been shown that near in the last SplashFxGap ticks.
        public const int SplashFxGap = 8;              // ticks (about 0.13 s)
        public const float SplashFxNear = 0.6f;        // of the splash's radius
        struct SplashSeen { public V2 Pos; public int Tick; public byte Kind; }
        readonly List<SplashSeen> splashSeen = new List<SplashSeen>();

        bool SplashFxNearby(Bullet b)
        {
            for (int i = splashSeen.Count - 1; i >= 0; i--)
            {
                var r = splashSeen[i];
                if (tick - r.Tick > SplashFxGap || tick < r.Tick)
                    splashSeen.RemoveAt(i);
                else if (r.Kind == b.Kind && r.Pos.CloserThan(b.Pos, b.Splash * SplashFxNear))
                    return true;
            }
            splashSeen.Add(new SplashSeen { Pos = b.Pos, Tick = tick, Kind = b.Kind });
            return false;
        }

        // Swarm Rounds splits and Aegis reflections, queued while the bullet loop runs.
        readonly List<Bullet> splits = new List<Bullet>();
        readonly List<Bullet> frags = new List<Bullet>();
        readonly List<Bullet> reflects = new List<Bullet>();
        readonly List<Bullet> ricochets = new List<Bullet>();
        readonly List<Bullet> hops = new List<Bullet>();  // Sprite Staff fireflies that landed and may hop on (KitWeapons.cs)

        /// Host: a bullet is gone (stopped, cut, popped): off the field here, and the clients are told.
        void KillBullet(int id)
        {
            Bullets.Remove(id);
            pendingRemoved.Add(id);
        }

        /// A hit that isn't a bullet (a swing, a burst, a beam, a minion's bite) going through OnBulletHit as if it were one,
        /// so weapon mods and legendaries apply: a stand-in shot of this kind, at the enemy, flying along vel. (The damage
        /// itself is dealt by the caller, with HurtEnemy.)
        void ModHit(Enemy e, int owner, float dmg, byte kind, V2 vel, float slow = 0f) =>
            OnBulletHit(new Bullet { Pos = e.Pos, Vel = vel, Owner = owner, Dmg = dmg, Kind = kind, SlowAmt = slow }, e);

        /// Legendary on-hit effects that spawn things (run after the collision loop).
        void OnBulletHit(Bullet b, Enemy e)
        {
            if (b.Chain > 0)
                ChainLightning(e, b.Dmg * 0.6f, b.Chain, b.Owner, ChainReach * (b.Owner != 0 && Players.ContainsKey(b.Owner) ? AreaMult(Players[b.Owner]) : 1f));
            StunBoltHit(b, e);  // Stun.cs
            PsShotHit(b);  // a possessed enemy's shot: Soul Siphon (Possess.cs)
            CallShotHit(b, e);  // a Soldier Calling weapon's shot (SoldierCallings.cs)
            BeanbagHit(b, e);  // the Riot Repeater's Beanbag throws it (RiotRepeater.cs)
            WolfDartHit(b, e);  // the Wolf Whistle's darts mark the pack's prey (KitWeapons.cs)
            SuppressHit(b, e);  // Riot Repeater balls slow its shooting (Weapons.cs)
            StitchHit(b, e);  // the Burst SMG's third burst lifts who it hits, its last round pops them (BurstSmg.cs)
            BloodNeedleHit(b, e);  // a Bloodletting needle sticks and bleeds it (AcupunctureNeedles.cs)
            SenbonHit(b, e);    // a Senbon Seekers needle poisons it (SenbonSeekers.cs)
            CraneHit(b, e);     // a paper crane unfolds (HundredPaperCranes.cs)
            ShadowKunaiLanded(b, e.Pos);  // a shadow kunai marks where it hit (Ninja.cs)
            DragonFangBite(b, e);  // the Dragon Fang Kunai bites and goes on to the next (DragonFang.cs)
            StarStuck(b, e);    // a Shuriken star sticks in it (Ninja.cs)
            SeedHit(b, e);      // Sprite Staff seeds and fireflies stick (KitWeapons.cs)
            ElementBallHit(b, e);  // the Waterball soaks, the Earthball stuns (ElementBalls.cs)
            if (b.Kind == Defs.StoneSpear)
                Embrittle(e, b.Owner);  // an earth spear cracks it (Brittle.cs)
            ElementGunHit(b, e);   // the Water Gun splashes wet, the Gale Gun slices and slows (ElementGuns.cs)
            RodentHit(b, e);       // a Rodent Minigun rat shoves, and with Plague Rats bleeds (RodentMinigun.cs)
            if (b.Shock > 0)
                Electrify(e, b.Dmg, b.Shock, b.Owner);  // the Storm Hammer (KitWeapons.cs)
            if (b.Kind == Defs.HammerShot)
                HammerStrikeFx(e.Pos);  // a bolt from the sky where it landed (StormHammer.cs)
            if (b.Ignite > 0f)  // the Flamethrower and the Fireball: burning, the strongest fire on it counts
            {
                e.BurnT = Math.Max(e.BurnT, FlameBurnTime + b.IgniteBonus);
                e.BurnDps = Math.Max(e.BurnDps, b.Ignite);
                e.BurnBy = b.Owner;
                Cauterize(e, b.Owner);  // fire on a bleed (Cauterize.cs)
                if (b.Kind == Defs.FireballShot)
                    Sounds.Add(new SoundCue { Sfx = Sfx.ShotFireballBurn, Ally = b.Owner != MyId });
            }
            if (b.SlowAmt > 0f && !e.Def.IsBoss)
            {
                Slow(e, 1.5f, 1f - b.SlowAmt);
            }
            Player p;
            if (!Players.TryGetValue(b.Owner, out p))
                return;
            if (b.Kind == Defs.ArcaneShot && p.Weapon.Id == WeaponId.IceShards && !Heavy(e))
                Chill(e, 1, IceShardChillTime, 1f - IceShardSlow, gated: true);  // an ice shard: slowed and chilled, a stack a second (Chill.cs)
            if (p.Stats.SplitShots > 0 && b.Kind != Defs.SwarmShot && b.Kind != Defs.RodentShot && b.Kind != Defs.Senbon && b.Kind != Defs.PaperCrane)
                splits.Add(new Bullet { Pos = b.Pos, Owner = b.Owner, Dmg = b.Dmg * 0.4f, Pierce = p.Stats.SplitShots, LastHit = e.Id });
            if (p.Stats.ImpactSplash > 0f && b.Kind != Defs.SwarmShot && b.Kind != Defs.RodentShot && b.Kind != Defs.Senbon && b.Kind != Defs.PaperCrane)
            {
                splashes.Add(new Bullet { Pos = b.Pos, Owner = b.Owner, Kind = Defs.NovaShot, Splash = p.Stats.ImpactSplash, Dmg = b.Dmg * 0.67f, LastHit = e.Id });
                HurtEnemy(e, b.Dmg * 0.67f * 0.6f * CollapseCore, b.Owner);  // the enemy shot is in the implosion too, at half its damage
            }
            if (!Moddable(b.Kind))
                return;

            // Weapon mods.
            var s = p.Stats;
            if (s.ExplosiveRadius > 0f)
                splashes.Add(new Bullet { Pos = b.Pos, Owner = b.Owner, Kind = Defs.FireShot, Splash = s.ExplosiveRadius, Dmg = b.Dmg * 0.5f, LastHit = e.Id });
            if (s.BurnFrac > 0f)
            {
                e.BurnPool += b.Dmg * s.BurnFrac;  // every hit adds to the fire, so fast and slow weapons gain alike
                e.PoolT = IncendiaryTime;
                e.BurnBy = b.Owner;
                Cauterize(e, b.Owner);
            }
            if (s.CryoSlow > 0f && !Heavy(e))
            {
                Chill(e, 1, 2f, 1f - s.CryoSlow, gated: true);  // ice: slowed and chilled, a stack a second at most (Chill.cs)
                if (!e.Def.IsBoss && rng.NextDouble() < s.FreezeChance)
                {
                    Chill(e, 1, 1f, 0.1f);  // a deep chill: nearly still, and a stack past the gate
                    BroadcastFx(FxKind.Spark, e.Pos, Defs.BulletColor(Defs.FrostShot), e.Radius + 12f, 0.35f, Sfx.None);
                }
            }
            if (s.ShockChance > 0f && rng.NextDouble() < s.ShockChance)
                ChainLightning(e, b.Dmg * 0.6f, 2, b.Owner);
            if (s.Ricochet > 0 && !CanBounce(b))
            {
                // Ricochet on a hit that can't bounce (a swing, beam, cone, burst, sent wisp, or a shot that pierces
                // everything): the damage is stored, and a few times a second a bounce bolt carries 75% of it on.
                p.BoltStore += b.Dmg;
                if (p.BoltCd <= 0f)
                {
                    bolts.Add(new Bullet { Pos = e.Pos, Owner = b.Owner, Dmg = p.BoltStore * RicochetMult, LastHit = e.Id, Bounces = s.Ricochet - 1 });
                    p.BoltStore = 0f;
                    p.BoltCd = BoltEvery;
                }
            }
        }

        public const float SwarmAloneReach = 180f, SwarmAloneShare = 0.17f;  // Swarm Rounds: with no other enemy this near, the splinters bite the enemy hit for this share of their damage
        public const float CollapseCore = 0.5f;                        // Collapse Rounds: the enemy shot takes this share of the implosion (others take it all)
        public const float ExecuteBelow = 0.5f;                       // Executioner: double damage below this health (was 35%)
        public const float BroodTurretTime = 6f, BroodBossEvery = 8f;  // Brood Mother: a turret's life (was 4 s); one turret this often while you hit a boss

        public const float RicochetMult = 0.4f, RicochetReach = 300f, BoltEvery = 0.25f;  // a bounce's share of the hit (was 75% before the Oct 2026 balance pass); how far it looks; bounce bolts at most this often
        readonly List<Bullet> bolts = new List<Bullet>();

        /// A flying bullet that bounces on its own when it's spent (Ricochet's usual way). Stand-in bullets for
        /// swings, beams, cones and bursts can't, and nor can shots that pierce everything, grenades or boulders.
        bool CanBounce(Bullet b)
        {
            Bullet live;
            return b.Id != 0 && Bullets.TryGetValue(b.Id, out live) && live == b && b.Pierce < 50 && !b.Bolts && b.Burst == 0
                && b.Kind != Defs.BoulderShot && b.Kind != Defs.ClotShot && b.Kind != Defs.FumaStar && b.Kind != Defs.GreatStar;
        }

        /// The nearest enemy a bounce can go to from `pos`, other than the one it just hit.
        Enemy BounceTarget(V2 pos, int lastHit, float reach = RicochetReach)
        {
            Enemy next = null;
            float bestD = reach * reach;
            foreach (var e in Enemies.Values)
            {
                if (e.Id == lastHit || !Targetable(e) || e.Def.Xp == 0)
                    continue;
                float d = e.Pos.DistanceSq(pos);
                if (d < bestD)
                {
                    next = e;
                    bestD = d;
                }
            }
            return next;
        }

        public const float IncendiaryTime = 3f;  // Incendiary Rounds' pool burns off evenly over this long after the last hit

        /// Fire, credited to whoever lit it: the Flamethrower's burn, and Incendiary Rounds' pool.
        void TickBurn(Enemy e, float dt)
        {
            bool safe = Hungry(e) || e.SpawnT > 0f || SoulBound(e);
            if (e.PoolT > 0f)
            {
                float burn = e.BurnPool * Math.Min(1f, dt / e.PoolT);
                e.PoolT -= dt;
                e.BurnPool -= burn;
                if (e.PoolT <= 0f)
                    e.BurnPool = 0f;
                if (!safe)
                    DotDamage(e, burn, e.BurnBy);
            }
            if (e.BurnT <= 0f)
                return;
            e.BurnT -= dt;
            if (e.BurnT <= 0f)
                e.BurnDps = 0f;
            if (!safe)
                DotDamage(e, e.BurnDps * dt, e.BurnBy);
        }

        /// Damage over time (burning, bleeding), credited to whoever caused it.
        void DotDamage(Enemy e, float dmg, int by)
        {
            if (e.Stand != null)
            {
                PvpHurt(e.Stand, dmg, by, true);  // a player's stand-in: PvP (Pvp.cs)
                return;
            }
            // The same immunities as a hit: a boss changing phase or guarded takes none, and bubbles soak it first.
            if (SoulBound(e) || Hungry(e) || BossImmune(e) || SingImmune(e))
                return;
            dmg = SoakBubble(e, dmg, -1);
            if (dmg <= 0f)
                return;
            Player p;
            if (Players.TryGetValue(by, out p))
            {
                CreditDealt(p, Math.Min(dmg, Math.Max(0f, e.Hp)));
                if (e.Def.IsBoss)
                    p.Run.BossDamage += Math.Min(dmg, Math.Max(0f, e.Hp));
                e.LastHitBy = by;
            }
            e.Hp -= dmg;
        }

        /// Legendary on-kill effects for whoever landed the last hit.
        void KillEffects(Enemy e)
        {
            Player p;
            if (!Players.TryGetValue(e.LastHitBy, out p))
                return;
            var s = p.Stats;
            if (s.KillHeal > 0f && !p.Downed)
            {
                p.Hp = Math.Max(p.Hp, Math.Min(p.HealCap, p.Hp + s.KillHeal));
            }
            DroneOnKill(p, e);  // Hive Drones (QueenLoot.cs)
            LateLootKill(p, e);  // the last six bosses' on-kill legendaries (LateLoot.cs)
            for (float c = s.BroodChance; c > 0f; c -= 1f)  // over 100% (three stacks): a sure turret, and a chance at another
                if (rng.NextDouble() < c)
                    SpawnMinion(MinionKind.Turret, p, e.Pos, BroodTurretTime);
        }

        void DropOrbs(Enemy e, bool bossReward)
        {
            if (e.Def.Xp == 0)
                return;  // decoys and phylacteries
            DropBloodOrb(e, bossReward);
            if (e.Elite)
            {
                SpawnOrbEach(e.Pos, rng.NextDouble() < 0.25);  // elites always drop something
                return;
            }
            if (bossReward)
            {
                // Bosses always drop a large orb and a few small ones around it.
                SpawnOrbEach(e.Pos, true);
                for (int i = 0; i < 4; i++)
                    SpawnOrbEach(e.Pos + V2.FromAngle(MathX.Tau * i / 4f) * 40f, false);
                return;
            }
            if (Has(RunMod.Famine) || Has(RunMod.Bloodlust) || OnPathOf(PathId.BloodMoon) || FloorAt(e.Pos) == PathId.BloodMoon)
                return;  // run modifier / Blood Moon: no health orbs (bosses still drop theirs)
            double roll = rng.NextDouble();
            if (roll < BigOrbChance)
                SpawnOrbEach(e.Pos, true);
            else if (roll < BigOrbChance + D(DiffKnob.OrbChance))
                SpawnOrbEach(e.Pos, false);
        }

        /// Host: a Hemomancer's kill sometimes drops a blood orb, a small health orb that only that Hemomancer sees and drinks
        /// (Owner, owner Nov 26: it replaces the class's lifesteal). Not on a boss's own reward, and not where health orbs are off (Famine, Bloodlust, Blood Moon). A Heartbeat wave's
        /// kill always drops one (Heartbeat.cs).
        void DropBloodOrb(Enemy e, bool bossReward)
        {
            var killer = PlayerOrNull(e.LastHitBy);
            bool heart = e.HeartKill;
            if (killer == null || killer.Kit != Kit.Hemomancer && !heart || bossReward)
                return;
            if (Has(RunMod.Famine) || Has(RunMod.Bloodlust) || OnPathOf(PathId.BloodMoon) || FloorAt(e.Pos) == PathId.BloodMoon)
                return;
            if (!heart && rng.NextDouble() >= BloodOrbChance)
                return;
            if (heart)
                killer.HbOrbs++;
            var o = SpawnOrb(e.Pos + new V2(0f, -10f), false, owner: killer.Id);
            o.Blood = true;
            o.Life = BloodOrbLife;
        }

        Orb SpawnOrb(V2 pos, bool big, bool tiny = false, float boost = 1f, int owner = 0)
        {
            var o = new Orb { Id = nextOrbId++, Big = big, Tiny = tiny, Pos = ClampToArena(pos, 12f), Life = OrbLifetime, Boost = boost, Owner = owner };
            o.Disp = o.Pos;
            Orbs[o.Id] = o;
            return o;
        }

        /// Host: an enemy's (or a crate's) health orb, a full copy for each player (Docs/RoundFlow.md step 3; Coins.cs LootOwners).
        /// Each copy sits a few px apart so two players' copies don't look like one. The Healer's own orbs and the arena's stay shared.
        void SpawnOrbEach(V2 pos, bool big)
        {
            var owners = LootOwners();
            for (int i = 0; i < owners.Count; i++)
                SpawnOrb(owners.Count > 1 ? pos + V2.FromAngle(MathX.Tau * i / owners.Count) * 6f : pos, big, owner: owners[i]);
        }

        /// Orbs drift toward the nearest hurt player in range and heal whoever touches them.
        /// Players at full health leave them for their ally.
        void TickOrbs(float dt)
        {
            var gone = scratchOrbsGone;
            gone.Clear();
            foreach (var o in Orbs.Values)
            {
                o.Life -= dt;
                if (o.Life <= 0f || o.Owner != 0 && !Players.ContainsKey(o.Owner))
                {
                    gone.Add(o.Id);
                    continue;
                }
                if (o.Vest)
                {
                    if (TickVest(o))  // an Armor Drop's vest: lies still, worn by the first player over it (ArmorDrop.cs)
                        gone.Add(o.Id);
                    continue;
                }
                Player nearest = null;
                foreach (var p in Players.Values)
                    if (!p.Downed && CanTake(p, o.Owner) && (p.Hp < p.HealCap || !o.Med && SecondCourseRoom(p)) && p.Pos.CloserThan(o.Pos, OrbRangeFor(p, o.Blood ? BloodOrbRange : OrbMagnetRange)) && HospLets(o, p) &&
                        (nearest == null || p.Pos.DistanceSq(o.Pos) < nearest.Pos.DistanceSq(o.Pos)))
                        nearest = p;
                if (nearest == null && o.Med)
                    foreach (var p in Players.Values)  // a medkit's orb also picks a downed ally back up (Medkit.cs)
                        if (p.Downed && p.Pos.CloserThan(o.Pos, p.Def.BodyR + o.Radius + 6f))
                        {
                            RevivePlayer(p, 0.2f);
                            BroadcastFx(FxKind.Ring, o.Pos, new Rgba(0.4f, 1f, 0.5f), 50f, 0.35f, Sfx.PickupBig);
                            gone.Add(o.Id);
                            break;
                        }
                if (nearest == null)
                    continue;
                V2 to = nearest.Pos - o.Pos;
                o.Pos += to.LimitLength(300f * dt);
                if (to.Length < nearest.Def.BodyR + o.Radius)
                {
                    float orbHeal = OrbHealFor(nearest, o.Heal * nearest.Stats.OrbHealMult);  // Quartermaster; Sweet Tooth (BossPerks.cs)
                    float hpBefore = nearest.Hp;
                    nearest.Hp = Math.Max(nearest.Hp, Math.Min(nearest.HealCap, nearest.Hp + orbHeal));
                    SecondCourseOverflow(nearest, orbHeal, hpBefore);  // Second Course: the overflow becomes overhealth (BossPerks2.cs)
                    PickupFx(nearest, FxKind.Ring, o.Pos, o.Blood ? new Rgba(0.9f, 0.12f, 0.2f) : new Rgba(0.4f, 1f, 0.5f), o.Big || o.Blood ? 40f : 25f, 0.35f, o.Big ? Sfx.PickupBig : Sfx.Pickup);
                    gone.Add(o.Id);
                }
            }
            foreach (int id in gone)
                Orbs.Remove(id);
        }

        void RemovedFx(Bullet b)
        {
            AddFx(FxKind.Spark, b.Pos, Defs.BulletColor(b.Kind), 10f, 0.15f);
            if (b.Kind == Defs.TreantSeed)
                Sounds.Add(new SoundCue { Sfx = Sfx.ShotSeedHit, Ally = b.Owner != MyId });
            else if (!Defs.IsEnemyShot(b.Kind))
                Sounds.Add(Sfx.Hit);
        }

        void DeathFx(Enemy e, V2 pos)
        {
            AddFx(FxKind.Boom, pos, e.Def.Color, e.Radius * 2.2f, 0.4f);
            Sounds.Add(e.Def.IsBoss ? Sfx.BigExplode : Sfx.Explode);
        }

        /// Host: clears every enemy shot here and on every client.
        void HostClearEnemyBullets()
        {
            ClearEnemyBullets();
            session.Broadcast(Proto.End(Proto.Begin(Msg.ClearEnemyBullets)));
        }

        void ClearEnemyBullets()
        {
            Patches.Clear();  // a wave was cleared: the path's fire and pools go too (Paths.cs)
            scratchIds.Clear();
            int pops = 0;
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind))
                {
                    scratchIds.Add(b.Id);
                    if (pops++ < 160)  // each one pops as it goes (on every game; nothing sent)
                        AddFx(FxKind.Spark, b.Pos, Defs.BulletColor(b.Kind), b.Radius + 6f, 0.3f);
                }
            foreach (int id in scratchIds)
                Bullets.Remove(id);
            // Host: shots fired earlier this tick haven't gone out yet, and their Msg.Spawn is sent at the end of the tick,
            // after the clear message. Sent, they'd turn up on the clients after the clear and never go (ghost bullets),
            // so they're dropped from the queue too.
            pendingSpawns.RemoveAll(b => !Bullets.ContainsKey(b.Id));
        }
    }
}
