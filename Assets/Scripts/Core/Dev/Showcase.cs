using System;
using System.Collections.Generic;

namespace Arena
{
    /// The lobby's loadout preview: a private, offline copy of the real game (nothing is sent anywhere) where
    /// your character uses the chosen weapon on a few target dummies, and casts an ability on a loop while
    /// the lobby asks for it. Because it runs the real game code, every weapon and ability looks exactly
    /// as it does in a run, and so do the dummies: Grunts that hold their spots but turn, wind up and fire like any other
    /// (TickEnemies, EnemyAI.cs); nobody in the preview can be hurt.
    public class Showcase
    {
        public const float AbilityEvery = 3.5f;  // seconds between demo casts (cooldowns are skipped)
        public const float TurretDemoFire = 4.5f;  // the Deployable Turret demo: seconds of fire before the next press steps out (DeployableTurret.cs)
        public const float UltimateEvery = 9f;   // ...and between ultimate casts (most last several seconds)
        const float FirstCast = 1.2f;            // the dummies are up by then (Mark for Death needs a target)

        readonly Session session = new Session();
        public const float FtLoop = 5f, FtHoldFor = 3.2f, FtTapEvery = 0.36f, FtLetGo = 3.6f;  // the stream weapons' loop (above)
        public bool AltFire;  // the lobby's ALT FIRE key: press the weapon's Alt on a loop (ShowcaseAlt.cs); with no trigger; off (MAIN FIRE) just the trigger. An ability or ultimate demo does neither.
        bool altShown;
        public bool Idle;  // the lobby's IDLE key: the character and the dummies stand still and hold fire
        public Game Game => session.Game;
        public Player Me => Game.Me;

        Role role;
        Kit kit;
        int weapon = -1;
        AbilityId ability = AbilityId.None;
        bool demoAbility, ultimate;
        float rodShotT;  // a Lightning Rod demo: until the next dummy's volley
        int rodShots;
        int ultPick;  // the Ultimate row's key (LobbyEntry.Ult)
        int oathClick;  // ticks into Guardian's Oath's pick (it clicks on the second)
        float t, castT;
        bool castHeld;
        float ultEvery = UltimateEvery;    // the Titan stays 17 s, so its demo waits for it to crumble
        bool allies, reviveDemo, prepped;  // teammates present; a downed one is part of the demo; they're hurt for the next cast
        int castCount, aimTicks;
        AbilityId shown = AbilityId.None;  // what the demo casts: the ability, or the ultimate
        ShowcaseAbility.Demo how = new ShowcaseAbility.Demo();  // ...and how it's played (ShowcaseAbility.cs)
        bool aimsAlly;                     // it's cast on a teammate
        float since = -1f;                 // s since the last cast (-1: none yet)
        const float PrepBefore = 0.9f;     // teammates get hurt this long before a cast, so the heal is seen

        static readonly Player probe = new Player { Hp = 100f, MaxHp = 100f };

        /// Does this ability act on teammates (heals, shields, buffs them)? Read from the bot's rule for it: it
        /// fires when an ally is hurt or down, but not when nobody is. Adrenaline Shot goes to everyone near.
        public static bool TargetsAlly(AbilityId id)
        {
            if (id == AbilityId.None)
                return false;
            if (id == AbilityId.Adrenaline)
                return true;
            var bot = Upgrades.Ability(id).Bot;
            if (bot == null)
                return false;
            var calm = new BotSense { Me = probe, Players = 3, HaveTarget = true, TargetD = 300f };
            var hurt = calm;
            hurt.AllyHurt = hurt.AllyDown = true;
            return !bot(calm) && bot(hurt);
        }

        /// Does its demo have stand-in teammates? Those that target them, and those whose line says so (ShowcaseAbility.cs).
        public static bool HasAllies(AbilityId id) => TargetsAlly(id) || ShowcaseAbility.Of(id).Allies;

        /// Does it only matter when a teammate is down (a revive)?
        static bool RevivesAlly(AbilityId id)
        {
            var bot = Upgrades.Ability(id).Bot;
            if (bot == null)
                return false;
            var calm = new BotSense { Me = probe, Players = 3, TargetD = 9999f };
            var down = calm;
            down.AllyDown = true;
            return !bot(calm) && bot(down);
        }

        /// Where your character stands; the dummies are straight ahead (up), Distance away.
        public static readonly V2 Home = new V2(Game.Width / 2f, Game.Height / 2f + 150f);
        public float Distance { get; private set; } = 250f;

        /// How far ahead the view should reach: the dummies' distance, growing to fit when a weapon
        /// shoves them further (the Lance), so the preview can zoom out to keep them in view.
        public float Extent { get; private set; } = 250f;

        /// Show this loadout. Anything new (weapon, role, class, the ability shown, or switching to the
        /// ultimate) restarts the scene, so nothing from the last demo plays on. demo: cast the ability every
        /// few seconds; ultimate: cast your ultimate (F) instead.
        public void Show(Role role, Kit kit, int weapon, AbilityId ability, bool demo, bool ultimate = false, int ultPick = 0)
        {
            if (!Game.Running || role != this.role || kit != this.kit || weapon != this.weapon || ability != this.ability || ultimate != this.ultimate || ultPick != this.ultPick || AltFire != altShown)
            {
                this.ultPick = ultPick;
                altShown = AltFire;
                this.role = role;
                this.kit = kit;
                this.weapon = weapon;
                this.ability = ability;
                this.ultimate = ultimate;
                shown = ultimate ? Upgrades.Ultimate(role, Upgrades.UltKitOf(role, kit, ultPick), ultPick) : ability;
                ultEvery = shown == AbilityId.DeployableTurret ? Game.DtDeploy + TurretDemoFire  // (the turret: drop, fire a while, then the press again steps out and it blows)
                    : shown == AbilityId.Titan ? Game.TitanTime + Game.TitanCrumble + 2f : shown == AbilityId.JuggernautSuit ? Game.JuggTime + 2f
                    : shown == AbilityId.StoneColossus ? Game.ColRise + Game.ColTime + Game.ColRollTime + 1.5f  // (it crumbles before the next)
                    : shown == AbilityId.SacrificialRitual ? Game.SacRite + Game.SacTime + 1.5f  // (the spirit is back in its body before the next)
                    : shown == AbilityId.BloodGolem ? Game.GolGather + Game.GolTime + Game.GolCollapseDur + 1f  // (it bursts before the next)
                    : shown == AbilityId.Excalibur ? Game.ExcDraw + Game.ExcTime + Game.ExcEnd + 2f  // (the lake has closed before the next)
                    : shown == AbilityId.RockGloves ? Game.GlvGather + Game.GlvTime + Game.ColRollTime + 1.5f  // (the shards land before the next)
                    : shown == AbilityId.LivingBolt ? Game.BoltChannel + Game.BoltTime + 1.5f  // (the slam's small balls are spent before the next)
                    : shown == AbilityId.BloodRavager ? Game.RvTime + 1.5f  // (the legs fold away before the next)
                    : shown == AbilityId.BloodBoil ? Game.BoilTime + 2f  // (the steam clears before the next)
                    : shown == AbilityId.OniMask ? Game.OmTime + 1.5f  // (the mask comes off before the next)
                    : shown == AbilityId.HundredPaperCranes ? Game.HpcEnd + 1.5f  // (the last cranes land before the next)
                    : shown == AbilityId.ForbiddenPath ? Game.FpShed + Game.FpTime + 1.5f  // (the beast sheds back before the next)
                    : shown == AbilityId.HoneyRaid ? Game.HrTotal + 1.5f  // (the pool dries up before the next)
                    : shown == AbilityId.SleepyCat ? Game.ScProwl + Game.ScNap + 1.5f  // (the cat wakes and goes before the next)
                    : shown == AbilityId.TortoiseOracle ? Game.ToTime + 1.5f  // (the circle fades before the next)
                    : shown == AbilityId.StaticBubble ? Game.BubTime + 1.5f  // (it pops before the next)
                    : shown == AbilityId.ConduitWeb ? Game.CwTime + 1.5f  // (the web fades before the next)
                    : shown == AbilityId.EyeOfCalm ? Game.EyeTime + 1.5f  // (the gust settles before the next)
                    : shown == AbilityId.Heartbeat ? Game.HbTotal + 1.5f  // (the stains dry before the next)
                    : shown == AbilityId.HeartOfTheSwarm ? Game.HsTotal + 1.5f  // (the heart fades before the next)
                    : shown == AbilityId.FiveShadowGong ? Game.FsgEndAt(Game.FsgPer) + Game.FsgSmokeLife + 0.5f  // (the smoke clears before the next)
                    : shown == AbilityId.PressurePointPress ? Game.PppEndAt(Game.PppMax) + 2f  // (the stuns wear off before the next)
                    : shown == AbilityId.ShadowCloneMedics ? Game.ScmTime + 1.5f  // (the clones vanish before the next)
                    : shown == AbilityId.AstralProjection ? Game.ApTime + 1.5f  // (the spirit snaps back before the next)
                    : shown == AbilityId.RodentMinigun ? Game.RmTotal(Game.RmFull) + 1.5f  // (the portal closes before the next)
                    : shown == AbilityId.MammothFall ? Game.MfTotal(Game.MfRampage) + 1.5f  // (it has run off before the next)
                    : shown == AbilityId.BroodQueen ? Game.BqTotal(Game.BqTime) + 1.5f  // (she has climbed away before the next)
                    : shown == AbilityId.SpiritAvatar ? Game.SpRise + Game.SpTime + 1.5f  // (it bursts before the next)
                    : shown == AbilityId.Vortex ? Game.VortexWindup + Game.VortexTime + 1.5f  // (the dummies walk home before the next)
                    : shown == AbilityId.AttackHelicopter ? Game.HeliTime + 2f  // (it flies away before the next)
                    : shown == AbilityId.OrbitalLaser ? Game.OrbFxDur + 1f  // (the arena is whole again before the next)
                    : shown == AbilityId.ChaliceOfLife ? Game.ChLife + Game.ChFade + 0.5f  // (it fades before the next)
                    : shown == AbilityId.HolyLanceRain ? Game.LrRain + Game.LrWarn + Game.LrGlowT + 1f  // (the glows fade before the next)
                    : shown == AbilityId.TidalTusker ? Game.TkTotal(Game.TkLife) + 1.5f  // (it stomps and fades before the next)
                    : shown == AbilityId.IronArmadillo ? Game.ArmCurl + Game.ArmRoll + 1.5f  // (it uncurls before the next)
                    : shown == AbilityId.LiteralTank ? Game.TankTime + 2f  // (the wreck clears before the next)
                    : shown == AbilityId.TrojanHorse ? Game.HorseTime + 2f  // (it springs open before the next)
                    : shown == AbilityId.SupplyDrop ? Game.SupplyCallIn + Game.SupplyOpen + Game.SupplyTime + Game.SupplyFold + 1f  // (the crate folds away before the next)
                    : shown == AbilityId.Ballista ? Game.BaFall + 9f  // (it climbs on and empties it, then the next)
                    : shown == AbilityId.RocketDrop ? Game.RocketCallIn + Game.RocketOpen + Game.RocketTime + 2f  // (it fires its rockets, then the next)
                    : shown == AbilityId.RescueHounds ? Game.RhTime + Game.RhLeave + 1.5f  // (the pack has run off before the next)
                    : shown == AbilityId.ArmorDrop ? Game.ArmorCallIn + Game.ArmorOpen + 4f  // (the vests lie out a while, then the next)
                    : shown == AbilityId.DragonsDogma ? Game.DogmaTime + 1.5f  // (it coils back in before the next)
                    : shown == AbilityId.Bloodbath ? Game.BathTime + 1.5f  // (a Bloodbath dries up before the next)
                    : shown == AbilityId.BloodGarden ? Game.BgFlyMax + Game.BgLife + 1.5f  // (the saplings wither before the next)
                    : shown == AbilityId.BloodRitual ? Game.RitInscribe + Game.RitOpen + Game.RitFlood + Game.RitClose + 1.5f  // (the imps fly home before the next)
                    : shown == AbilityId.BonePhalanx ? Game.PhalanxLife(Game.PhalanxCount) + 1.2f : UltimateEvery;  // (the line marches and crumbles before the next)
                how = demo ? ShowcaseAbility.Of(shown) : new ShowcaseAbility.Demo();
                if (ultimate && how.Every > 0f)
                    ultEvery = how.Every;
                aimsAlly = TargetsAlly(shown);
                since = -1f;
                allies = HasAllies(shown) || ShowcaseAlt.NeedsAlly(Defs.Weapon(role, kit, weapon).Id);
                reviveDemo = allies && (shown == AbilityId.MendPulse || RevivesAlly(shown));
                prepped = false;
                castCount = 0;
                aimTicks = 0;
                session.HostOffline(role, kit, weapon, 0, allies ? 2 : 0, 0, ultPick);
                Game.ShowcaseMode = true;
                Game.HostStart();
                Game.ShowcaseStart(ability);
                float reach = Game.WeaponRange(Me);
                Distance = Me.Weapon.Melee ? reach * 0.75f : Math.Min(reach * 0.8f, Math.Max(200f, Math.Min(320f, reach * 0.55f)));
                if (AltFire && ShowcaseAlt.Near(Me.Weapon.Id) > 0f)
                    Distance = ShowcaseAlt.Near(Me.Weapon.Id);
                else if (Me.Weapon.Id == WeaponId.TwinPistols)
                    Distance = Game.TpTossReach * 0.85f;  // (close enough for the one in the air to shoot them)
                if (how.Near > 0f)
                    Distance = how.Near;
                Game.ShowcaseDummies(Home, Distance);
                Extent = shown == AbilityId.Titan ? Math.Max(Distance, 340f)  // zoomed out for a 140 px titan
                    : shown == AbilityId.BonePhalanx ? Math.Max(Distance, Game.PhalanxAhead + Game.PhalanxMarch + 40f) : Math.Max(Distance, how.See);  // and for the whole march
                t = 0f;
                castT = FirstCast;
            }
            if (demo && !demoAbility)
                castT = Math.Min(castT, Math.Max(0.3f, FirstCast - t));
            demoAbility = demo;
        }

        public void Step(float dt)
        {
            if (!Game.Running || Me == null)
                return;
            t += dt;
            Game.ShowcaseIdle = Idle;
            var me = Me;
            var input = new PlayerInput { AimAt = Home + new V2(0f, -Distance) };
            if (allies && demoAbility)
            {
                if (!prepped && castT <= PrepBefore)
                {
                    Game.ShowcaseHurtAllies(reviveDemo && (castCount % 2 == 0 || ultimate));
                    prepped = true;
                }
                Game.ShowcaseHoldAllies();
            }
            if (since >= 0f)
                since += dt;
            bool playing = demoAbility && !Idle && since >= 0f;  // the demo's own walk, aim and attack (ShowcaseAbility.cs)
            // Stroll around home (and walk back after a dash or leap), or go where the ability's demo goes.
            V2 stroll = (playing && how.Walk != null && (how.On == null || how.Seeks || how.On(me)) ? how.Walk(Game, me, since) : null) ?? Home + Game.Sway(t, 7, 26f);
            if (!Idle && me.Pos.FartherThan(stroll, 6f) && Game.DashT <= 0f)
                input.Move = (stroll - me.Pos).Normalized();
            // The bow draws and lets go; everything else just holds the trigger.
            bool firing = !Idle && (!demoAbility || playing && how.Weapon && since >= how.WeaponFrom);  // an ability or ultimate demo shows just that: no trigger, no Alt (but for one that makes the weapon better)
            input.Fire = firing && (!Game.ChargeWeapon(me.Weapon.Id) || MathX.Fmod(t, 1.3f) < 1.05f);
            if (me.Weapon.Id == WeaponId.Revolver)  // single-action: clicked, not held (a click fires, the next cocks it; Revolver.cs)
                input.Fire = firing && MathX.Fmod(t, 0.25f) < 0.12f;
            if (me.Weapon.Id == WeaponId.ChainLight)  // held until the chain is long, then let go so it goes off (ChainLight.cs)
                input.Fire = firing && MathX.Fmod(t, 3f) < 2.2f;
            if (me.Weapon.Id == WeaponId.Ofuda)  // the Paper Serpent, through the dummies and back (Ofuda.cs)
            {
                input.Fire = firing && MathX.Fmod(t, 4f) < 3.3f;
                input.AimAt = Home + new V2((float)Math.Sin(t * 1.9f) * Distance * 0.55f, -Distance * (0.95f + 0.25f * (float)Math.Cos(t * 1.3f)));
            }
            if (me.Weapon.Id == WeaponId.ImpCaller)  // thrown one after the other, then held for the snap (ImpCaller.cs)
                input.Fire = firing && (MathX.Fmod(t, 5f) < 3.2f ? MathX.Fmod(t, 0.6f) < 0.16f : MathX.Fmod(t, 5f) > 3.6f && MathX.Fmod(t, 5f) < 4.15f);
            if (me.Weapon.Id == WeaponId.SlugBreacher && Game.SlugAway(me))  // clicked as it comes home: batted (SlugBreacher.cs)
                input.Fire = firing && Game.SlugComing(me, 130f);
            if (AltFire)
                input.Fire = firing && ShowcaseAlt.FiresFirst(me.Weapon.Id, t);  // ALT FIRE: only the Alt, never the trigger (but where the Alt needs it)
            if (firing && Game.IsFlameStream(me.Weapon.Id))
            {
                // The Flamethrower and its variants (FlameStream.cs), on a 5 s loop. MAIN FIRE: the stream held and swept across
                // the dummies, then a run of taps (waves). ALT FIRE: the stream held, broken into a ball (ShowcaseAlt), the ball
                // dragged across the dummies, then let go to burst.
                float p = MathX.Fmod(t, FtLoop);
                input.Fire = AltFire ? p < FtLetGo : p < FtHoldFor || MathX.Fmod(p - FtHoldFor, FtTapEvery) < Game.FtBotTapDown;
                input.AimAt = Home + new V2((float)Math.Sin(t * 1.4f) * Distance * 0.45f, -Distance);
            }
            if (demoAbility && !Game.Seated(me) && Game.BallistaNear(me.Pos) != null)
                Game.UseBallista();  // the Ballista: climb on (Ballista.cs)
            if (demoAbility && Game.Seated(me))
                input.Fire = true;  // in the Deployable Turret: hold the trigger so it spools up and fires (DeployableTurret.cs)
            // ALT FIRE: weapons with an Alt press it on a loop (ShowcaseAlt.cs).
            input.WeaponAction = firing && AltFire && ShowcaseAlt.Held(Game, me, t, dt);
            if (input.WeaponAction && ShowcaseAlt.NeedsAlly(me.Weapon.Id))
                input.AimAt = Game.ShowcaseAllyPos(0);  // an Alt that helps teammates (ShowcaseAlt.NeedsAlly)
            if (playing && how.Aim != null)
                input.AimAt = how.Aim(Game, me, since) ?? input.AimAt;
            if (playing && how.On != null)  // what you've become, or hold: its own attack, never the weapon's before or after
                input.Fire = how.On(me) && (how.Click <= 0f || MathX.Fmod(since, how.Click) < how.Click * 0.5f);
            if (demoAbility && !ultimate && ability == AbilityId.BladedDive && castT <= 0.1f)
                Game.ShowcaseWoundDummies();  // Bladed Dive's demo kills them so its reset shows (BladedDive.cs); just before the cast, or your swings finish them first
            if (demoAbility)
            {
                castT -= dt;
                if (castHeld)
                    castHeld = Game.HeldMeteor(Game.MyId) is Zone met && met.HeldT < Game.MeteorFull + 0.15f;  // (a Meteor is held until it's full: Meteor.cs)
                else if (castT <= 0f)
                {
                    Game.ShowcaseRefill(ultimate ? Upgrades.UltSlot : 0);
                    castHeld = true;
                    castT = ultimate ? ultEvery : how.Every > 0f ? how.Every : AbilityEvery;
                    since = 0f;
                    prepped = false;
                    castCount++;
                    aimTicks = 4;  // (held abilities cast on release, so the cursor stays put a few ticks)
                }
                bool again = false;  // the key pressed again (the clothesline, the heart crushed...)
                if (how.Again != null)
                    foreach (float at in how.Again)
                        again |= since >= at && since - dt < at;
                if (ultimate)
                    input.Ultimate = castHeld || again;
                else
                    input.Ability = castHeld || again;
            }
            // Lightning Rod: the dummies fire at you faster while the charge is up, each hit calling a bolt on its shooter (LightningRod.cs).
            if (me.RodT > 0f && !Idle)
            {
                rodShotT -= dt;
                if (rodShotT <= 0f)
                {
                    rodShotT = Game.RodDemoShotEvery;
                    Game.ShowcaseDummyShot(rodShots++);
                }
            }
            else
                rodShotT = 0.2f;
            if (aimTicks > 0 && demoAbility && (how.Cast != null || aimsAlly))
            {
                input.AimAt = (how.Cast != null ? how.Cast(Game, me, since) : null) ?? Game.ShowcaseAllyPos(castCount % 2);  // the cursor on a teammate (Pill Mortar, Healing Rain...), alternating
                aimTicks--;
            }
            if (Game.InGreatStar(me))
            {
                bool draw;
                V2 aim = ShowcaseAlt.StarAim(t, Home + new V2(0f, -Distance), out draw);
                input.Fire = draw;
                if (draw || aimTicks == 0)
                    input.AimAt = aim;
            }
            if (Game.OathPickSlot >= 0 || Game.OctoPickSlot >= 0)  // (Mending Web skips its pick in the lobby: MendingWeb.cs)
            {
                // Guardian's Oath waits for a click on a teammate (GuardiansOath.cs): the cursor on one, Fire let go a tick, then pressed.
                input.AimAt = (how.Cast != null ? how.Cast(Game, me, since) : null) ?? Game.ShowcaseAllyPos(castCount % 2);
                input.Fire = oathClick++ % 2 == 1;
            }
            else
                oathClick = 0;
            if (playing && how.Do != null)
                how.Do(Game, me, since, dt, ref input);
            Game.FixedStep(dt, input);
            Game.Update(dt);
            float far = Distance;
            foreach (var e in Game.Enemies.Values)
                far = Math.Max(far, Home.DistanceTo(e.Pos) + e.Radius);
            if (far > Extent)
                Extent += (far - Extent) * Math.Min(1f, dt * 4f);
            // (Game.Sounds is left for the lobby to play muffled and clear: LobbyUi.ShowcaseFixedStep)
        }

        public void Stop() => session.Leave("");

        /// The lobby's REPLAY key: the next Show starts the scene over.
        public void Restart() => weapon = -1;
    }

    /// The Game side of the loadout preview (Showcase): target dummies instead of waves.
    public partial class Game
    {
        public bool ShowcaseMode;
        public bool ShowcaseIdle;  // the dummies hold their spots and their fire (the lobby's IDLE key)
        readonly List<V2> dummySpots = new List<V2>();
        readonly List<int> dummyIds = new List<int>();
        readonly List<float> dummyRespawn = new List<float>();
        const float DummyHp = 260f, DummyRespawn = 1f, DummyReturn = 320f, DummyLured = 130f;
        const float DummyFirst = 0.7f, DummyApart = 0.6f;  // the preview: a dummy's first volley comes this long after it stands up, each one's this much after the last one's (a third of a Grunt's 1.8 s)
        float showT;  // the preview's clock: the dummies and teammates drift around their spots with it

        /// A slow figure-eight-ish wander around a spot (radius px), each one out of step with the others by `k`.
        public static V2 Sway(float t, int k, float radius) =>
            new V2((float)Math.Sin(t * 0.9f + k * 2.1f), (float)Math.Sin(t * 1.3f + k * 1.7f + 1f)) * radius;

        public void ShowcaseStart(AbilityId ability)
        {
            State = MatchState.Fighting;
            lastState = State;
            if (Me != null)
                Me.Pos = Me.Disp = Showcase.Home;
            ShowcaseSetAbility(ability);
            DevSetGod(MyId, true);
            // Stand-in teammates (Showcase.TargetsAlly): either side of you, apart so they can't revive each other.
            int k = 0;
            foreach (var p in Players.Values)
                if (p.Id != MyId)
                {
                    p.Pos = p.Disp = AllySpot(k++);
                    DevSetGod(p.Id, true);
                }
        }

        /// The Wolf Whistle's preview: wolves join until the pack has `count` (kills would take 10 each).
        public void ShowcaseWolves(Player me, int count)
        {
            if (me.Weapon.Id != WeaponId.WolfWhistle)
                return;
            while (PackOf(me).Count < count)
                AddWolf(me);
        }

        /// The Bone Guard's preview: skeletons rise until there are `count` to fuse (hits would take 6 each).
        public void ShowcaseSkeletons(Player me, int count)
        {
            if (me.Weapon.Id != WeaponId.BoneGuard)
                return;
            for (int have = SkeletonsOf(me); have < count; have++)
                RaiseSkeleton(me, have);
        }

        static V2 AllySpot(int k) => Showcase.Home + new V2(k == 0 ? -130f : 130f, 35f);
        V2 AllyNow(int k) => AllySpot(k) + Sway(showT, k + 3, 28f);

        List<Player> ShowcaseAllies()
        {
            var list = new List<Player>();
            foreach (var p in Players.Values)
                if (p.Id != MyId)
                    list.Add(p);
            return list;
        }

        public V2 ShowcaseAllyPos(int k)
        {
            var a = ShowcaseAllies();
            return k < a.Count ? a[k].Pos : Showcase.Home;
        }

        /// Hurt the teammates (35% health) so a heal shows; with `down`, the second one is knocked down for a revive.
        public void ShowcaseHurtAllies(bool down)
        {
            var a = ShowcaseAllies();
            for (int k = 0; k < a.Count; k++)
            {
                var p = a[k];
                if (p.Downed)
                    RevivePlayer(p, 0.1f);
                p.Hp = p.MaxHp * 0.35f;
                if (down && k == 1)
                {
                    p.Hp = 0f;
                    p.Downed = true;
                    p.Revive = 0f;
                }
            }
        }

        /// Keep the teammates where they stand, and nobody walks over to revive them on their own.
        public void ShowcaseHoldAllies()
        {
            int k = 0;
            foreach (var p in ShowcaseAllies())
            {
                p.Pos = p.Disp = p.Downed ? AllySpot(k) : AllyNow(k);  // (a downed one stays put)
                k++;
                if (p.Downed)
                    p.Revive = 0f;
            }
        }

        public void ShowcaseSetAbility(AbilityId ability)
        {
            var me = Me;
            if (me == null)
                return;
            me.FirstAbility = ability;
            Recalc(me);
        }

        /// Where the k-th dummy (0-2, left to right) stands now, or its spot while it's away.
        public V2 ShowcaseDummySpot(int k)
        {
            Enemy e;
            if (k < 0 || k >= dummySpots.Count)
                return Showcase.Home + new V2(0f, -200f);
            return Enemies.TryGetValue(dummyIds[k], out e) ? e.Pos : dummySpots[k];
        }

        /// The chalices `me` hasn't drunk from yet (ChaliceOfLife.cs).
        public IEnumerable<V2> ShowcaseChalices(Player me)
        {
            foreach (var c in chalices)
                if (!c.Drank.Contains(me.Id))
                    yield return c.At;
        }

        /// The gadgets on the floor, while `me` holds none (TacticalVest.cs).
        public IEnumerable<V2> ShowcaseGadgets(Player me)
        {
            if (me.Gadget == GadgetId.None)
                foreach (var g in Gadgets.Values)
                    if (!g.Flying)
                        yield return g.Pos;
        }

        /// Three dummies in a shallow arc, `distance` straight up from `home`.
        public void ShowcaseDummies(V2 home, float distance)
        {
            dummySpots.Clear();
            dummyIds.Clear();
            dummyRespawn.Clear();
            for (int k = -1; k <= 1; k++)
            {
                dummySpots.Add(home + V2.FromAngle(-MathX.Pi / 2f + k * 0.42f) * distance);
                dummyIds.Add(0);
                dummyRespawn.Add(0.2f + 0.15f * (k + 1));
            }
        }

        /// Bladed Dive's demo: the dummies are worn down just before the cast, so the dive kills them and the cooldown resets.
        public void ShowcaseWoundDummies()
        {
            foreach (int id in dummyIds)
            {
                Enemy e;
                if (id != 0 && Enemies.TryGetValue(id, out e) && e.Hp > e.MaxHp * 0.2f)
                    e.Hp = e.MaxHp * 0.2f;
            }
        }

        /// The demo cast (the 1st ability, or the Ultimate) comes off cooldown straight away.
        public void ShowcaseRefill(int slot = 0)
        {
            var me = Me;
            if (me == null)
                return;
            me.Slots[slot].Charges = me.Slots[slot].MaxCharges;
            me.Slots[slot].Timer = 0f;
        }

        /// Instead of waves: keep the dummies standing (a dead one comes back a moment later).
        void TickShowcase(float dt)
        {
            State = MatchState.Fighting;
            TickDummies(dt);
            foreach (int id in dummyIds)
            {
                Enemy e;
                if (id != 0 && Enemies.TryGetValue(id, out e))
                    e.ShootT = ShooterTurn;  // no resting between turns (Readability.cs): the three of them keep it up
            }
            JuggShowcaseShots(dummyIds, dt);  // the Juggernaut Suit's flak needs shots to throw back (JuggernautSuit.cs)
            scratchOrbsGone.Clear();
            foreach (var o in Orbs.Values)
                if (!o.Med && !o.Vest && !o.Blood)  // (an ability's own stay: health packs, vests, blood orbs)
                    scratchOrbsGone.Add(o.Id);
            foreach (int id in scratchOrbsGone)
                Orbs.Remove(id);
            Remaining = Enemies.Count;
        }

        /// The target dummies (the preview's and the Hangout's): knocked-back ones walk home, a dead one comes back after a second.
        void TickDummies(float dt)
        {
            showT += dt;
            for (int i = 0; i < dummySpots.Count; i++)
            {
                Enemy alive;
                if (dummyIds[i] != 0 && Enemies.TryGetValue(dummyIds[i], out alive))
                {
                    // Knocked back (Lance, Bulldoze...): walk back to its spot.
                    V2 goal = dummySpots[i] + (ShowcaseIdle ? V2.Zero : Sway(showT, i, 22f));
                    bool lured = ShowcaseMode && alive.Lured;  // (the preview: to a Decoy Dummy near them, to beat it)
                    if (lured)
                        goal = DecoyTarget(alive, goal);
                    V2 back = goal - alive.Pos;
                    float step = (lured ? DummyLured : DummyReturn) * dt;
                    alive.Pos = back.Length <= step ? goal : alive.Pos + back.Normalized() * step;
                    if (lured)
                        DecoyContact(alive, ContactDamage);
                    continue;
                }
                dummyIds[i] = 0;
                if ((dummyRespawn[i] -= dt) > 0f)
                    continue;
                var e = SpawnEnemyAt(EnemyType.Grunt, dummySpots[i], 0.5f, 0);
                e.MaxHp = e.Hp = DummyHp;
                if (ShowcaseMode)  // it shoots (TickEnemies): facing you from the start, the three of them in turn
                {
                    e.FireT = DummyFirst + DummyApart * i;
                    if (Me != null)
                        e.Facing = (Me.Pos - e.Pos).Angle;
                }
                dummyIds[i] = e.Id;
                dummyRespawn[i] = DummyRespawn;
            }
        }
    }
}
