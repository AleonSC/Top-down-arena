using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// The arena in GL immediate mode: the frame (OnPostRender, DrawWorld, DrawArenaContents), player auras, the
    /// parry shield, orbs and links, the aim line, and the GL primitives everything is built from. The rest is split
    /// by what's drawn: WorldShots.cs, WorldEffects.cs, WorldEnemies.cs (with minions and zones), WorldPlayers.cs.
    public partial class ArenaApp
    {
        // --- World drawing (GL immediate mode, arena coordinates) -------------

        /// An unlit vertex-colour material for GL drawing (Unity's Hidden/Internal-Colored): alpha-blended over `dst`, no culling,
        /// no depth. The world uses OneMinusSrcAlpha; the glow pass One, which adds light (Juice.cs `GlowMaterial`).
        static Material ColoredMaterial(BlendMode dst)
        {
            var m = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);  // (the shader's blend and depth properties are floats)
            m.SetFloat("_DstBlend", (float)dst);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_ZTest", (float)CompareFunction.Always);
            return m;
        }

        void OnPostRender()
        {
            if (glMaterial == null)
                glMaterial = ColoredMaterial(BlendMode.OneMinusSrcAlpha);
            UpdateLayout();
            PwDrawPanes();  // the menus' 3D previews, each into a picture of its own (Views/ThreeD/PreviewPane.cs)
            bool world = game.Running && session.Screen == AppScreen.Game;  // (Practice runs behind the lobby, drawn in its window: HangoutUi.cs)
            if (world)
                BloomBegin();  // (into a picture of its own: BloomLook.cs)
            Gl.Use(glMaterial);
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            Gl.Begin();
            try
            {
                drawScale = world ? scale * WorldToUi : scale;
                if (world)
                    DrawWorld();
                else if (LobbyCrtLeaving)
                    DrawCrtLeaveBackdrop(Time.time);  // squashed with the screen, the lobby's then the menu's (LobbyCrtLeave.cs)
                else
                    DrawMenuBackground(Time.time);
            }
            finally  // an error mid-draw must still pop, or every frame's push piles up into Unity's "Matrix stack full depth reached"
            {
                Gl.End();
                GL.PopMatrix();
                BloomEnd();  // onto the screen, with its glow
            }
        }

        void DrawWorld()
        {
            UpdateJuice();  // visual effects catch up with this frame (Juice.cs)
            StepFlameStreamLook();  // each stream's chain on this screen (FlameStreamLook.cs)
            UpdateDownedLooks();  // who went down or stood back up (DownedLooks.cs)
            if (ReplayHeldFrame())
                return;  // hit-pause: last frame again
            FillLookBuckets();  // each effect kind's and enemy type's list, once a frame (FxOf, EnemiesOf)
            try { DrawWorldFrame(); }
            finally { lookBucketsLive = flOn = false; }
        }

        void DrawWorldFrame()
        {
            BeginJuiceFrame();
            float t = game.AnimT;
            // Behind the arena: the background this player picked in the lobby, dimmed so the fight stays easy to read.
            float worldScale = drawScale;
            drawScale = worldScale / WorldToUi;  // the backgrounds draw in UI canvas coordinates
            float keepSx = shakeX, keepSy = shakeY, keepPunch = punchK;
            shakeX = shakeY = punchK = 0f;  // the backdrop stays put: shakes and a charge camera's zoom out would bare the screen's edges
            DrawMenuBackground(Time.time);
            shakeX = keepSx; shakeY = keepSy; punchK = keepPunch;
            drawScale = worldScale;
            BeginEndingWorld();  // a run ending: the camera eased in on the blow, the colour draining (RunEnding.cs)
            BeginLeanFrame();    // the camera lean: the arena slides, the backdrop doesn't (CameraLean.cs)
            ViewBeginWorld();      // a projected view (first person): the arena drawn through its camera from here (Views/ViewMode.cs)
            ArPick();              // the 3D view: the coming boss's own arena, if it has one (Views/Arena/ArenaKit.cs)
            FillArenaBackdrop(new Rgba(0.05f, 0.06f, 0.09f, ArenaBgDim));
            if (Pv3D)
                TdFloorBeyond();  // the grid running on past the arena's edge (Views/ThreeD/ThreeDFloor.cs)
            DrawDressBackdrop(t);  // floor dressing 6: the city below, past the floor's edge (FloorDressLook.cs)
            bool infected = ZombieArena;  // Zombie Infection: the arena goes dark green (ZombieLook.cs)
            if (infected)
                FillRect(0, 0, AW, AH, ZombieFloor);
            DrawPathArena(t);  // a divergent path's floor (PathsUi.cs)
            DrawRoomFloor(t);  // a challenge room's ground (ChallengeLook.cs)
            WallInk();  // the coming boss's colour for the floor, walls and crates (LayoutLook.cs)
            DrawDressUnder(t);  // floor dressing 3: machinery under the floor (FloorDressLook.cs)
            var grid = infected ? ZombieGrid : new Rgba(1f, 1f, 1f).Mix(Ink, 0.75f).WithAlpha((0.035f + FloorTintAmt * 0.5f) * FloorGridAmt);
            if (game.RoomsOn)
            {
                DrawRoomsFloor(grid);  // the side rooms and hallways: the grid across the whole world (RoomsLook.cs)
                DrawTrapdoorRoom(grid);  // the trapdoor room off the map, when the camera is there (TrapdoorLook.cs)
            }
            else if (game.BossArenaOn)  // a boss's own arena: the grid across its box, on the world's 50 px lines (BossArenaGame.cs)
                DrawFloorGrid(game.ArenaMin, game.ArenaMax, new V2(Mathf.Ceil(game.ArenaMin.X / FloorStep) * FloorStep, Mathf.Ceil(game.ArenaMin.Y / FloorStep) * FloorStep), grid);
            else  // the Pressure grid: bends round the players, ripples from blasts (FloorGridLook.cs)
                DrawFloorGrid(V2.Zero, new V2(AW, AH), V2.Zero, grid);
            if (arNow != null && !arFloorDone)
                ArFloorPaint();
            var border = infected ? ZombieBorder : new Rgba(0.3f, 0.35f, 0.5f, 0.6f);
            if (!game.RoomsOn && !game.BossArenaOn && !ArOwn)  // (the rooms' walls, or a boss arena's rim, stand where the border was)
            {
                Line(new V2(2, 2), new V2(AW - 2, 2), 3f, border);
                Line(new V2(2, AH - 2), new V2(AW - 2, AH - 2), 3f, border);
                Line(new V2(2, 2), new V2(2, AH - 2), 3f, border);
                Line(new V2(AW - 2, 2), new V2(AW - 2, AH - 2), 3f, border);
            }
            DrawDressFloor(t);  // floor dressing 1, 2, 5: paint, fixtures, light pools (FloorDressLook.cs)
            if (Pv3D)
                PvWallShadows();  // on the bare floor (Views/Projection/CastShadows.cs)
            DrawMapFold();  // the Campaign's map reset: the old rooms fold into the hub (MapResetLook.cs)
            DrawLabHeat();  // the Boss Lab's heatmap on the floor (BossLabLook.cs)

            DrawJuiceFloor();  // scorch marks and shot trails (Juice.cs)
            DrawLighting(t);  // shots, blasts and fire lighting the floor, their shadows cast (LightingLook.cs)
            FlBegin(t);       // and, in the 3D view, the figures (Views/Models/FigureLight.cs)
            BlurFromHere();  // a launch's blur smears what's drawn from here on, not the floor (LaunchBlur.cs)
            DrawArenaContents(t, true);
            DrawJuiceParts();  // shards, rings and sparks
            DrawArenaOver(t);  // what stands or flies over the arena's contents (also in Practice and the loadout preview)
            DrawEngineerMock(t);  // Tools/Preview only: the Engineer mockup (EngineerLook.cs)
            GlowPass();        // the additive glow
            DrawCellDoorsOver(t);  // the Turnkey's Cell Doors, cut into the walls (CellDoorLook.cs)
            DrawEnemyShots(t);  // enemy bullets on top of every effect, spark and glow, so a busy fight never hides what you must dodge
            DrawEndingWorld();  // a run ending: the victory's rays and sparks (RunEnding.cs)
            DrawArenaRules(t);  // Narrow Pass's walls and Fogbound's mist (PathsUi.cs)
            DrawBlurCopies();  // a launch's blur: the world so far, smeared (LaunchBlur.cs)
            if (ViewOverlaysInWorld)  // (3D: on the floor, through the camera, Views/ViewMode.cs)
                DrawPlayerOverlays(t, MouseArena(), aimLine);
            ViewEndWorld();  // a projected view: the walls raised, everything drawn far to near (Views/ViewMode.cs)
            bool zoomed = camZoomOn;
            camZoomOn = false;  // the screen overlays below fill the screen, unzoomed (CameraZoom.cs)
            DrawMood(AW, AH);  // tint, red corners when hurt or low
            DrawOrbitalFlash(AW, AH);  // an Orbital Laser: the dark before it strikes, and its flash (OrbitalLaserLook.cs)

            EndEndingWorld();  // the camera and colours back; the ending's vignette and flash (RunEnding.cs)
            if (game.State == MatchState.GameOver || game.State == MatchState.Victory)
                FillRect(0, 0, AW, AH, new Rgba(0f, 0f, 0f, 0.45f * EndBg));
            camZoomOn = zoomed;

            if (!ViewOwnsAim && !ViewOverlaysInWorld)  // (first person: none of it; 3D: drawn above, Views/ViewMode.cs)
                DrawPlayerOverlays(t, MouseArena(), aimLine);  // the aim line, and each weapon's pips, meters and charges
            DrawLabWorld(t);  // the Boss Lab: each bot's plan (BossLabLook.cs)

            // Crosshair
            V2 m = ViewCrosshair();  // (first person: the middle of the screen, Views/ViewMode.cs)
            StepCursor(m, t, Keybinds.Held(KeyAction.Fire) && !fireBlocked);
            if (!cursorWantPointer)  // (over a menu or the end screen the pointer is drawn on top of the UI instead: DrawMenuCursor)
                DrawLookMorph(CursorLook(), m, t, cursorFire, cursorMorph, cursorHist);  // CursorLooks.cs: the pointer turning into your crosshair as a run starts
            EndJuiceFrame();
            EndRecording();
        }

        /// Over the arena's contents: your aim line toward `cursor` (when `aim`), and each weapon's pips, meters, charges
        /// and lasers. Shared by the run (DrawWorld), Practice (HangoutUi.cs) and the loadout preview (LobbyUi.cs).
        void DrawPlayerOverlays(float t, V2 cursor, bool aim)
        {
            IndFlush();  // (the 3D view: rings and pips asked for while a body was being raised, Views/Models/Indicators.cs)
            if (aim && game.Me != null && !game.Me.Downed && !game.Me.ParryActive && !LaunchHides(game.Me) && !(game.Me.Weapon.Id == WeaponId.MendersBow && game.Me.DrawT > 0f))  // (a drawn bow has its own: BowJawsLook.cs)
                DrawAimLine(game.Me, cursor, t);
            if (game.Me != null && !game.Me.Downed && game.Me.Weapon.Id == WeaponId.Revolver && game.Me.StunShots == 0)
                DrawRevolverPips(game.Me, t);
            if (game.Me != null && !game.Me.Downed && game.Me.Weapon.Id == WeaponId.TwinPistols)
                DrawPourReady(game.Me);  // Downpour coming back, over your head (TwinPistolsLook.cs)
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Rapier)
                    DrawRapierPips(p);  // MeleeLooks.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Quarterstaff)
                    DrawStaffPips(p);  // QuarterstaffLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.TwinRifle)
                {
                    DrawTwinBlastPips(p);  // DpsGunLooks.cs
                    DrawTwinReload(p);
                }
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.DoubleBarrel)
                    DrawDoubleBarrelMarks(p);  // Views/Models/DoubleBarrelMoves.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.TwinRifleAuto)
                    DrawTwinAutoLock(p, t);  // TwinAutoLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.OutOfAmmo)
                    DrawAmmoSmears(p, t);  // OutOfAmmoLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Scattergun || p.Weapon.Id == WeaponId.FlakCannon || p.Weapon.Id == WeaponId.RiotRepeater || p.Weapon.Id == WeaponId.BoneGuard || p.Weapon.Id == WeaponId.Nimbus || p.Weapon.Id == WeaponId.BumbleRemote)
                    DrawTankAltPips(p);  // TankAltLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.GrenadeLauncher)
                    DrawGlPips(p);  // GrenadeLauncherLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.WolfWhistle)
                    DrawPackPips(p);  // WolfLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.BoneGuard)
                    DrawBoneHud(p);  // the skeleton charge and squad (BoneGuardLook.cs)
            if (game.Me != null && !game.Me.Downed && game.Me.ArrayT > 0f)
                DrawArrayLock(game.Me, cursor, t);  // Runic Array's lock ring (ArcanistLook.cs)
            if (game.Me != null && game.Me.Kit == Kit.Arcanist)
                DrawGraspPick(game.Me, cursor, t);  // Kinetic Grasp's pick ring (ArcanistLook.cs)
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.HoneybeeStaff)
                    DrawHoneyMeter(p);  // HoneybeeLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.WyvernStaff)
                    DrawCinderMeter(p);  // WyvernStaffLook.cs
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Railgun)
                {
                    DrawRailAim(p);   // RailBeamLook.cs: your charge's beam and bounce
                    DrawRailCharge(p, t);  // RailBeam3D.cs: the rings, the ball and the arcs
                    DrawRailHeat(p);  // the heat gauge
                }
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.AirCannon)
                {
                    DrawRepelPull(p);  // AirCannonLook.cs: the Undertow's current and meter
                    DrawRepelMeter(p);
                    DrawAirCharge(p, t);  // Views/Models/AirCannonMoves.cs
                }
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Greatsword)
                    DrawGreatPips(p);
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Kusarigama)
                {
                    PvReliefWeapon(p);
                    DrawKusarigama(p);  // KusarigamaLook.cs
                    PvFloor();
                }
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.HeartFlail)
                {
                    DrawHeartWake(p);
                    PvReliefWeapon(p);
                    DrawHeartFlail(p, t);  // the heart, its chain and beat (HeartFlailLook.cs)
                    PvFloor();
                }
            DrawFumaWorld(t);  // the Fuma Shuriken's stars (FumaLook.cs)
            foreach (var p in game.Players.Values)
            {
                if (p.DrawT > 0f && !p.Downed)
                    PvReliefWeapon(p);
                if (p.Weapon.Id == WeaponId.MendersBow && p.DrawT > 0f && !p.Downed)
                    DrawBowDraw(p, p.Id == game.MyId, t);
                else if (p.Weapon.Id == WeaponId.GolemStaff && p.DrawT > 0f && !p.Downed)
                    DrawBoulderCharge(p, p.Id == game.MyId, t);
                else if (p.Weapon.Id == WeaponId.ArcLightning && p.DrawT > 0f && !p.Downed)
                    DrawArcLockFlatCharge(p, p.Id == game.MyId, t);  // (Visual effects off; on, the glow pass has it: ArcLockLook.cs)
                else if (Game.IsBall(p.Weapon.Id) && p.DrawT > 0f && !p.Downed)
                    DrawBallCharge(p, p.Id == game.MyId, t);  // the Fireball and its variants (BallChargeLook.cs)
            }
            PvFloor();
            IndFlush();
            DrawBowFocusUi(t);  // your Mender's Bow: its jaws (the Focus meter) and Scatter's cooldown (BowFocusLook.cs)
        }

        /// What stands or flies over the arena's contents, after DrawArenaContents: the run, the Practice window (HangoutUi.cs)
        /// and the lobby's loadout preview all draw it, or these never show there.
        void DrawArenaOver(float t)
        {
            DrawBalls(t);      // the Fireball, Waterball and Earthball: round you, thrown, lobbed, bursting (BallOrbitLook.cs, BallLobLook.cs)
            DrawFrostGarden(t);  // the Frost Lance's planted crystals (FrostLanceLook.cs)
            DrawWinterfalls(t);  // the Frost Lance hurled: in the air, standing, on its way home (WinterfallLook.cs)
            DrawChains();      // Chain Light's chain and its Chain Wheel (Views/Models/ChainMoves.cs)
            DrawSerpentsFlat();  // the Ofuda's Paper Serpent, from above (Views/Models/SerpentMoves.cs)
            DrawOrbs(t);       // the Radiant Orb's ball, its Spike and Supernova (Views/Models/OrbMoves.cs)
            DrawLeeches();     // the Leech Tendrils' Thresher and Swallow Whole (Views/Models/LeechMoves.cs)
            DrawExsanguinate();  // Exsanguinate's limbs of blood, and its slam (ExsanguinateLook.cs)
            DrawVeins();       // the Vein Tether's Heartline and its Lamprey (Views/Models/VeinMoves.cs)
            DrawVolleys();     // the Sanguine Orb's ball, its Spike and Crimson Maw (Views/Models/SanguineMoves.cs)
            DrawGore();        // the Gore Mortar's shells and its Red Leap (Views/Models/GoreMoves.cs)
            DrawHoneyBees();   // the Honeybee Staff's bees, their stings and bursts, its globs (Views/Models/HoneyBeeMoves.cs)
            DrawFans(t);       // the Spirit Fan's wind, its Great Fan and the darts that makes (Views/Models/FanMoves.cs)
            DrawDarts(t);      // the Transfusion Darts in the air, in bodies and in their ring, Full Draw (Views/Models/DartMoves.cs)
            DrawNeedles(t);    // the Acupuncture Needles in the air and in bodies, the palm thrust, the Straw Doll (Views/Models/NeedleMoves.cs)
            DrawSwarms(t);     // the Needle Swarm: its ring, Murmuration and the Iron Maiden (Views/Models/SwarmMoves.cs)
            DrawWisps(t);      // the Wisp Lantern's wisps sent out, and its Lock-Up (Views/Models/WispMoves.cs)
            DrawBloodMoons(t);  // the Implosion's Blood Moons and its Dead Weight (ImplosionLook.cs, DeadWeightLook.cs)
            DrawChalk();       // the Spirit Chalk's Living Drawings and its Whale Breach (Views/Models/ChalkMoves.cs)
            DrawWolfWhistles(t);  // the Wolf Whistle's cone, marks and leaps, and Moon Howl (Views/Models/WolfWhistleMoves.cs)
            DrawSmgMoves();    // the Burst SMG's seams, pops and Mag Dump (Views/Models/SmgMoves.cs)
            GfWrenches();      // the Greatsword stuck in somebody, and out of them (Views/Models/GreatswordWrench.cs)
            DsThings();         // the DPS Soldier's Poison Dart in the air (Views/Models/DpsSoldierFx.cs)
            MdcThings();        // the Healer Soldier's pills and injectors in the air (Views/Models/HealerSoldierMoves.cs)
            CfThings();         // the cards' taser, sting, maw and honey crown (Views/Models/CardBossMoves.cs)
            BglThings();       // the fist a Blood Golem threw (Views/Models/BloodGolemMoves.cs)
            ThdThings();       // Lightning Rod's copper rods (Views/Models/Thunderhead.cs)
            CrpThings();       // Sacrificial Ritual's bodies, candles and thorns (Views/Models/CrimsonReaper.cs)
            OhSolids();         // the Vein Tithe's heart and its barbed arteries (Views/Models/OpenHeartMoves.cs)
            DrawHelis(t);      // the Attack Helicopter, flying over the arena's contents (AttackHelicopterLook.cs)
            DrawDeployTurrets(t);  // the DPS Soldier's Deployable Turret and its rounds (DeployTurretLook.cs)
            DrawLandSharks(t);  // the DPS Summoner's Land Shark mid-leap (LandSharkLook.cs)
            DrawSleepyCats(t);  // the Healer Summoner's Sleepy Cat, running or napping (SleepyCatLook.cs)
            DrawHoneyRaids(t);  // the Healer Summoner's Honey Raid: the giant bee and its falling glob (HoneyRaidLook.cs)
            DrawMammoths(t);  // the DPS Summoner's Mammoth Fall: forming, diving, rampaging, leaving (MammothFallLook.cs)
            DrawTuskers(t);  // the Tank Summoner's Tidal Tusker: the elephant and its streams (TidalTuskerLook.cs)
            DrawWarhornSky();  // Warhorn Volley's horn and the arrows in the air (WarhornVolleyLook.cs)
            DrawCannonSky();  // Cannon Call's flare and the iron balls dropping in (CannonCallLook.cs)
            EfAir();
            DrawMountTracers();  // the Flak Mount's tracers (SoldierCallingsLook.cs)
            EfEnd();
            DrawOrbitalSky();  // Orbital Laser's lock-on, beam, shockwave and flash (OrbitalLaserLook.cs)
            DrawLanceRainSky();  // Holy Lance Rain's spears dropping in and their flash (HolyLanceRainLook.cs)
            DrawDragonsDogma();  // Dragon's Dogma, the Tank Ninja's spirit dragon (DragonsDogmaLook.cs)
            DrawShadowGongs(t);  // Five Shadow Gong: the gong, the shadows, their cuts and the splits (FiveShadowGongLook.cs)
            EfAir();
            DrawRavagerDrops();  // Blood Ravager's drops (BloodRavagerLook.cs)
            DrawBoilOver();  // Blood Boil's bubbles and steam (BloodBoilLook.cs)
            DrawHeartbeatOver();  // Heartbeat's flung drops and the heart on the chest (HeartbeatLook.cs)
            DrawSwarmHeartOver(t);  // Heart of the Swarm's giant heart (HeartOfTheSwarmLook.cs)
            EfEnd();
            DrawRodentAfter(t);  // the Rodent Minigun's rodents scampering off and its cheese crumbs (RodentMinigunLook.cs)
        }

        /// Everything on the arena floor: players, bullets, enemies, minions, zones and effects. Also draws the
        /// lobby's loadout preview (a Showcase game swapped in as `game`).
        /// enemyShotsLater: the run leaves enemy bullets out here and draws them over the effects and the glow
        /// (DrawEnemyShots); the lobby preview draws everything here.
        void DrawArenaContents(float t, bool enemyShotsLater = false)
        {
            TtSlide(true);  // a Swallow Dance, from one to the next (TwinTessenLook.cs)
            BoSlide(true);  // a Bo Staff's lunge and its way round the pole (BoStaffLook.cs)
            DrawRankTrails(t);  // a rank reward drawn under everyone (RankTrails.cs)
            DrawRavagerStains(t);  // Blood Ravager's footprints (BloodRavagerLook.cs)
            DrawBoilFloor(t);  // Blood Boil's boiling puddles (BloodBoilLook.cs)
            DrawHeartbeatFloor(t);  // Heartbeat's stains (HeartbeatLook.cs)
            DrawTuskerFloor(t);  // Tidal Tusker's puddles and shadow (TidalTuskerLook.cs)
            foreach (var p in game.Players.Values)
                if (!PvHidesMe(p))  // (first person: your own auras would fill the screen, Views/Projection)
                    DrawPlayerAuras(p, t);
            DrawOrbitalCorrupt();  // the circle an Orbital Laser corrupted, and it mending (Views/Arena/OrbitalCorrupt.cs)
            DrawGroundRipples();  // the floor rippling out from a weapon's slam, under every boss's warnings (GroundRippleLook.cs)
            DrawStaffFloor(t);  // the Quarterstaff's circle and rings (QuarterstaffLook.cs)
            foreach (var b in game.Bullets.Values)
                if (b.Kind < Defs.SmallShot)
                    DrawStandingShot(b, t, true);  // (Views/Models/GunMuzzle.cs)
            DrawPathPatches(t);  // a hazard path's fire and pools (PathsUi.cs)
            DrawWardenYard(t);   // the Warden's searchlight, gates and doors (WardenLook.cs)
            DrawHoldingCells(t);  // the Warden's Holding Cells and their padlocks (HoldingCellLook.cs)
            DrawPlayerSearchlights(t);
            DrawLateLootPlayers(t);  // the last six bosses' legendaries on their players: Corona (LateLootLook.cs)
            DrawQueenFloor(t);   // the Hive Queen's wax cells, dive shadow and spray (QueenLook.cs)
            DrawReaperFloor(t);  // the Reapers' holes, lasers and reap marks (ReaperLook.cs)
            DrawHeraldFloor(t);  // the Storm Herald's rain, wind and dark sky (HeraldLook.cs)
            DrawDuelFloor(t);    // the Duelist's circle, warning lines and hanging blades (DuelistLook.cs)
            DrawColossusFloor(t);  // the Colossus's rings, shadows, fissures, plates and pillars (ColossusLook.cs)
            DrawQuarryFloor(t);    // Stompers' rings (QuarryLook.cs)
            DrawLarderFloor(t);    // the Butcher's chop, the Gulper's cone (LarderLook.cs)
            DrawFoeZones(t);       // the enemies' warnings that have no floor pass of their own (ZoneLook.cs)
            DrawDrillZones(t);     // Training's tells (DrillUi.cs)
            DrawGuardFloor(t);     // the Guard's zones: its swings, smash and bat (GuardLook.cs)
            DrawThugFloor(t);      // the Thug's punch wedge (PrisonLook.cs)
            DrawEclipseFloor(t);   // the Eclipse's shadow, sunspots, flares, rings and echoes (EclipseLook.cs)
            DrawVarietyFloor(t);   // the factions' beams and lines, aim lanes (VarietyLook.cs)
            DrawDevourerFloor(t);  // the Devourer's cones, lunge lines, ripple, jaws and teeth (DevourerLook.cs)
            DrawStageShiftFloor(t);  // a boss changing phase: sirens or wax, and the arena pulsing (StageShiftLook.cs)
            DrawLaunchWorld(t);      // a run launching: the ripple's ring, the players' pillars of light (LaunchIntro.cs)
            DrawRecallWorld(t);      // back to the lobby: everyone beamed out (Recall.cs)
            DrawChallengeWorld(t);   // a challenge room's portal, crystal, zones and altar (ChallengeLook.cs)
            DrawBossGate(t);         // the boss gate in the hub before a boss (BossGateLook.cs)
            DrawTombFloor(t);        // the Glacial Tomb's frost lattice and mandala (GlacialTombLook.cs)
            DrawBloodFreezeFloor(t); // Blood Freeze's frost, rune circle and wave (BloodFreezeLook.cs)
            DrawBambooGroveFloor(t); // Bamboo Grove's wash, front and shadows (BambooGroveLook.cs)
            DrawSiegeBellFloor(t);  // Siege Bell's reach ring, tolls and shockwave (SiegeBellLook.cs)
            DrawFlashFireFloor(t);   // Flash Fire's kindle, rolling ring, scorched band and embers (FlashFireLook.cs)
            DrawShockwaveFloor();    // the Shockwave ability's scorch (ShockwaveLook.cs)
            DrawTitanFloor();        // the Titan golem's rubble (TitanLook.cs)
            DrawSpiritFloor();       // Spirit Avatar's ink strokes and stains (SpiritAvatarLook.cs)
            DrawForbiddenFloor(t);   // Forbidden Path's rakes, claw marks and black sun (ForbiddenPathLook.cs)
            DrawLanceFloor();        // the floor split where the Lance's Timber fell (LanceFxLook.cs)
            DrawFumaFloor();         // the grooves the Fuma Shuriken cuts in the floor (FumaLook.cs)
            DrawHammerFloor();       // the Warhammer slam's crater, under the enemies (MeleeLooks.cs)
            ZpFloor();               // Living Bolt's light, burns and the slam's ring (Views/Models/BallLightning.cs)
            TnFloor();               // what the Treant Rod's roots turn up (Views/Models/TreantRodMoves.cs)
            BglFloor();              // the Blood Golem's pool, its wave's and the flood it ends as (Views/Models/BloodGolemMoves.cs)
            ThdFloor();              // Lightning Rod's light and burns (Views/Models/Thunderhead.cs)
            CrpFloor();              // Sacrificial Ritual's star and its ring of time (Views/Models/CrimsonReaper.cs)
            BshFloor();              // the Blood Shell's wet ring and arteries (BloodShellFxLook.cs)
            HcFloor();               // Aeroaegis's edge, the air sweeping round in it and its time left (AeroaegisFxLook.cs)
            VbFloor();               // the Blood Blast's pools, grooves and the ripples it sends out (BloodBlastFxLook.cs)
            TtFloor();               // the Lotus's pond, the Silk Whirl, where the great crane went (TwinTessenFxLook.cs)
            BoFloor();               // the Whirlpool, the floor the Bo Staff breaks (BoStaffFxLook.cs)
            NodFloor();              // Kabuto-wari's ripple and the Nodachi's skids (NodachiFxLook.cs)
            NunFloor();              // the Nunchaku's ripples and scores (NunchakuFxLook.cs)
            LbFloor();               // the ripples under the Lightbringer's shafts and column (LightbringerFxLook.cs)
            ExkFloor();              // Excalibur's pools, craters and cuts (Views/Models/ExcaliburMoves.cs)
            DrawEmbolusFloor();      // the Embolus Spears' pools, the rain's marks, the Great one's trench (EmbolusLook.cs)
            DrawStormSlamFloor();    // the Storm Hammer's craters (StormFxLook.cs)
            OhFloor();               // the blood a Vein Tithe spills (Views/Models/OpenHeartMoves.cs)
            BlFloor();               // the floor the Blood Lash splits, and its pools (BloodLashFxLook.cs)
            DrawSprayStains(t);      // Arterial Spray's spatter (ArterialSprayLook.cs)
            DrawClotStains(t);       // the Gore Mortar's drops on the floor (GoreMortarLook.cs)
            foreach (var z in game.Zones.Values)
            {
                PvZoneBegin(z);  // (the 3D view: a deployable stands up off the floor, Views/Models/ReliefThings.cs)
                DrawZone(z, t);
                PvTallEnd();
            }
            DrawHazardFoam(t);  // Hazard Foam's lumps, all together so they merge (HazardFoamLook.cs)
            DrawHiveFloor(t);  // the Hive Censer's refill rings and reach; its insects fly here (HiveCenserLook.cs)
            foreach (var h in game.Hazards.Values)
                DrawHazard(h, t);
            DrawPits(t);  // a cell's pits (the Cell Editor's PIT), gold-and-black rims (PitLook.cs)
            DrawMovingFloors(t);  // moving floors over the pits: platforms, retracting, crumbling (MovingFloorLook.cs)
            DrawRoomFogVeil(t);  // unseen rooms under a dark veil, under their walls (RoomFogLook.cs)
            DrawLayout(t);  // the floor plan's walls, pillars and edge gates (LayoutLook.cs)
            DrawLowWalls();  // low walls, half as tall (LowWallLook.cs)
            DrawShiftWalls(t);  // shifting walls at their pose now, and their GHOST outlines (ShiftingWallLook.cs)
            DrawDoorDetails(t);  // wired doors' hinges and edges (WiringLook.cs)
            DrawWallTouch(t);  // a wall crackling where a player touches it (WallTouchLook.cs)
            DrawWallPortals(t);  // the Expanding arena's wall portals, over their walls (RoomsLook.cs)
            DrawGates();     // the Expanding arena's shutter gates: a red laser grid when shut (GateLook.cs)
            DrawMysteryDoors();  // sealed mystery doors (MysteryDoorLook.cs)
            DrawArrivals(t);  // arriving rooms' blast doors, their bursts and the tour's brackets (ArrivingRoomLook.cs)
            DrawHospitals(t);  // Field Hospitals' laser gates, and the pick's lit doors (FieldHospitalLook.cs)
            DrawBreaches();  // the Expanding arena's breaches: a red hologram barrier in each (BreachLook.cs)
            DrawTourFlash();  // the breach warning's flash on the breach the camera is on (BreachTour.cs)
            DrawProps(t);  // crates, barrels and the chest (PropsLook.cs)
            DrawMapTurrets();  // the Black Market's turrets (MapTurretLook.cs)
            DrawWirePlates(t);  // pressure plates (WiringLook.cs)
            DrawRoomTraps(t);  // a room's spike plates, slow fields and turrets (RoomTrapLook.cs)
            DrawMysteryInside();  // a mystery room just opened: its outline tracing in, its inside built tile by tile (MysteryDoorLook.cs)
            DrawKnightDpsUnder(t);  // the Gauntlet's rings and dust, the Drawbridge's slam (KnightDpsLook.cs)
            EfAir();
            DrawAirTrails();  // the air behind fast movers, under every body (AirTrailLooks.cs)
            EfEnd();
            foreach (var p in game.Players.Values)
                DrawPlayerLinks(p, t);
            foreach (var p in game.Players.Values)
                DrawPactTimer(p, t);  // ForcePactLook.cs
            TnRoots();  // the Treant Rod's roots and fists (Views/Models/TreantRodMoves.cs)
            foreach (var minion in game.Minions.Values)
            {
                PvStandMinion(minion);  // (a camera view: stood up, Views/Models/Relief.cs)
                DrawMinion(minion, t);
                PvFloor();
            }
            DrawImpRings(t);  // the Ring Dance's ring of fire (ImpCallerLook.cs)
            SweepCloneWalls();  // CloneWallLook.cs
            SweepGolemWalls(t);  // GolemWallLook.cs
            DrawFrenzyMinions(t);  // Alpha Call's frenzied minions (AbilityLooks.cs)
            foreach (var o in game.Orbs.Values)
                if (game.MinePickup(o.Owner) && !game.FogHides(o.Pos))  // (teammates' copies of a drop aren't shown: Core/Coins.cs)
                {
                    if (o.Vest || o.Med ? !MsPickupStand(o, t) : !PvPickupModel(o.Disp, o.Id, 9f, 2, t, o.Blood, o.Big, o.Life))  // (a camera view: a turning gem, Views/Models/PropModels.cs)
                    {
                        PvStandPickup(o.Disp, o.Id, 9f);  // (first person: stood up, bobbing, Views/Projection)
                        DrawOrb(o, t);
                    }
                    PvFloor();
                }
            foreach (var c in game.Coins.Values)
            {
                if (!game.MinePickup(c.Owner) || game.FogHidesStill(c.Pos))  // (in an unseen room: hidden, RoomFog.cs)
                    continue;
                if (!PvPickupModel(c.Disp, c.Id, c.Radius, 1, t))  // (a camera view: a turning cube, Views/Models/PropModels.cs)
                {
                    PvStandPickup(c.Disp, c.Id, c.Radius);  // (first person, Views/Projection)
                    DrawVectorPickup(c, t);  // VectorPickupLook.cs (every floor pickup is vectors: Docs/OneCurrency.md)
                }
                PvFloor();
            }
            DrawVectorBursts(t);  // a Stash's cache or a vector pickup flying into whoever took it (VectorGainLook.cs)
            DrawGadgets(t);  // the Magnet on the floor or thrown (GadgetLook.cs)
            DrawDevSpawners(t);  // the F1 dock's enemy spawners (DevSpawnerLook.cs)
            DrawDevCellPick(t);  // the cell Dev Kit DELETE CELL would cut (DevCellUi.cs)
            DrawCellEdGhost(t);  // the Cell Editor mode: the room being placed, or the one REMOVE would take (CellEditorModeUi.cs)
            DrawHangoutSpawners(t);  // the Hangout's spawners round the edges (HangoutSpawnerLook.cs)
            DrawReaperTether(t);
            DrawSingularityHazards(t);
            DrawHeraldHazards(t);  // rods, arcs, the Conductor and the spokes (HeraldLook.cs)
            DrawEclipseMoon(t);    // EclipseLook.cs
            DrawLichScene(t);  // LichLook.cs
            PruneDarts();  // Poison Dart's stuck darts (PoisonDartLook.cs)
            DrawBambooGroveBack(t);  // Bamboo Grove's far stalks, behind the enemies (BambooGroveLook.cs)
            DrawFlashFireBack(t);  // Flash Fire's far flames, behind the enemies (FlashFireLook.cs)
            DrawDevourerUnder(t);  // the Devourer under the floor, its back out of it (the 3D view: DevourMoves.cs)
            DrawBossShowsUnder(t);  // a boss coming or falling: the floor under it (BossShowIn.cs, BossShowOut.cs)
            if (Pv3D && pwSalt == 0)
                FoeReady();  // the next fight's models, read ahead (Views/Models/FoeReady.cs)
            segTol = CrowdTol();
            foreach (var e in game.Enemies.Values)
                if (!Game.IsHidden(e) && !Game.DevourUnder(e) && !Game.GutwormUnder(e) && !(game.DrillTargetOf(e, out int drillOwner) && drillOwner != game.MyId) && !game.FogHidesEnemy(e))  // (room fog: hidden in an unseen room unless a player is close, RoomFog.cs); the Devourer or a Gutworm underground is just its ripple (DevourerLook.cs, LarderLook.cs)
                {
                    if (MysteryWarp(e.Disp, e.Id, e.Def.Radius))  // (a mystery room just opened: its enemies warp in last, MysteryDoorLook.cs)
                        continue;
                    V2 stands = HopBegin(e, t);  // (hovering out of a squad's hatch: FloorShaftLook.cs)
                    PvAloft(LiftOf(e));  // (the 3D view: thrown in the air, LaunchLook.cs)
                    PvStandEnemy(e);  // (a camera view: stood up, shown through walls in 3D, Views/Projection)
                    DrawEnemy(e, t);
                    PvEnemyDone();
                    PvAloft(0f);
                    HopEnd(e, stands);
                }
            segTol = SegTol;
            arcLow = 1f;
            DrawThrown(t);  // (the 3D view: the ones a melee kill knocked flying, Bodies.cs)
            DrawFallen(t);  // (and those falling down a pit: Views/ThreeD/ThreeDFalls.cs)
            DrawStatuses3D(t);  // (the 3D view: the elements on enemies with a status, Views/Models/EffectsStatus.cs)
            DrawFrozen3D(t);  // (the 3D view: the ice round frozen enemies, Views/Models/EffectsIce.cs)
            DrawBossFalls(t);  // bosses still falling (BossShow.cs)
            DrawBossShowsOver(t);  // and the air round one coming or falling
            DrawDormantMarks(t);  // sleeping groups in unseen rooms: drifting z's (RoomFogLook.cs)
            DrawDevPaths(t);  // F1 PATHS: each enemy's route (DevPathsLook.cs)
            DrawFogBlobs(t);  // enemies in unseen rooms: a blob of light per type, sized by how many (FogBlobLook.cs)
            DrawBambooGroveFront(t);  // Bamboo Grove's near stalks, in front of the enemies (BambooGroveLook.cs)
            DrawSiegeBellOver(t);  // Siege Bell's bell and its stun marks (SiegeBellLook.cs)
            DrawBloodTotemsOver(t);  // Blood Totems and their hands on the enemies they hold (HeartgripLook.cs; BloodTotemLook.cs)
            DrawFlashFireFront(t);  // Flash Fire's near flames, in front of the enemies (FlashFireLook.cs)
            EfAir();
            DrawSprayOver(t);  // Arterial Spray's soaked enemies and drops in flight (ArterialSprayLook.cs)
            DrawBloodbathOver(t);  // enemies wading in a Bloodbath: tinted, bleeding drops (BloodbathLook.cs)
            EfEnd();
            DrawHiveOver(t);  // the Hive Censer: wrapped enemies darkened, plain insects (HiveCenserLook.cs)
            DrawGlSmokeOver(t);  // smoke clouds over the enemies, jammed ones greyed (GrenadeLauncherLook.cs)
            DrawWardenOver(t);  // the Warden blinded or stunned (WardenLook.cs)
            EfAir();
            DrawVeinBeams(t);  // the Vein Tether from above (HemomancerLook.cs)
            DrawFlameStreams(t);  // the Flamethrower's (and its variants') streams, balls and particles (FlameStreamLook.cs)
            DrawImplodeMark(t);
            EfEnd();
            EfAir();
            DrawTauntMarks(t);  // enemies a taunt has turned on its caster (AbilityLooks.cs)
            EfEnd();
            DrawKnightDpsOver(t);  // the Drawbridge falling, the Gauntlet's crests (KnightDpsLook.cs)
            EfAir();
            DrawArcBladesOver(t);  // the Dancing Blades' dance, over what they cut (ArcanistLook.cs)
            DrawGlyphsOver(t);  // the Glyph Stylus's stuck glyphs and their brands (GlyphStylusLook.cs)
            DrawSigilBindsOver(t);  // the Grand Sigil's rune binds (ArcanistLook.cs)
            DrawRuinOver(t);  // Sigil of Ruin's marks (SigilOfRuinLook.cs)
            EfEnd();
            DrawDomainOver(t);  // My Domain: held enemies and frozen shots, under the players (MyDomainLook.cs)
            DrawColossusAir(t);  // what the Colossus threw, in flight (ColossusLook.cs)
            DrawDevourerAir(t);  // the floor the Devourer broke, and what it threw (the 3D view: DevourMoves.cs)
            DrawClotAir(t);      // the Gore Mortar's drops falling (GoreMortarLook.cs)
            DrawBulletRainAir(t);  // Bullet Rain's rounds falling, landing rings and sparks (BulletRainLook.cs)
            DrawGadgetAim(t);  // GadgetLook.cs: the throw's arc while the Gadget key is held
            DrawLoot(t);  // your chest item, spinning in its beam (PropsLook.cs)
            foreach (var p in game.Players.Values)
            {
                if (p.SwallowT > 0f && !p.Downed)
                    continue;  // inside the Devourer (DevourerLook.cs shows them in its mouth)
                if (DrawFallingPlayer(p, t))
                    continue;  // (the 3D view: down a pit, Views/ThreeD/ThreeDFalls.cs)
                if (LaunchHides(p))
                    continue;  // not landed yet, beamed out or mid Shadow Step: the held weapons and their arms go with the body (LaunchIntro.cs, Recall.cs)
                PvAloft(HeroAloft(p));  // (the 3D view: leaping)
                PvStandPlayer(p);  // first person: stood up, or your view model (Views/Projection)
                DrawPlayerWrapped(p, t);
                DrawHeldGadget(p, t);  // GadgetLook.cs
                DrawHeld(p, t);  // the weapon at the ready or mid-swing
                PvFloor();
                PvAloft(0f);
            }
            DrawWardenNet(t);  // the Warden's net, thrown and wrapped round someone, over the bodies (WardenNetLook.cs)
            foreach (var b in game.Bullets.Values)
                if (b.Kind >= Defs.SmallShot && !(enemyShotsLater && Defs.IsEnemyShot(b.Kind)))
                    DrawStandingShot(b, t, false);
            DrawQueenSwarm(t);  // QueenLook.cs
            DrawKnightDpsTop(t);  // Caught Steel's shards, the Gauntlet lying where it hit (KnightDpsLook.cs)
            KtTrails(false);  // the Katana's trails (Views/Models/KatanaMoves.cs)
            GfFloor();  // the Greatsword's grooves (Views/Models/GreatswordMoves.cs)
            DrawForbiddenTop(t);  // Forbidden Path's lock brackets and Blood Brands (ForbiddenPathLook.cs)
            DrawAstralTop(t);  // Astral Projection's spirits (AstralProjectionLook.cs)
            DrawPossessTop(t);  // Possess: the aura, time ring and runes round the enemy a player is in (PossessLook.cs)
            DrawStonespearLeftovers(t);  // spent Stonespear spears and their dust (StonespearLook.cs)
            foreach (var fx in game.Effects)
            {
                DrawEffect(fx, t);
                WpFlush();  // (the 3D view: a swing's weapon and arms, Views/Models/WeaponBlender.cs)
            }
            KmTrails(false);  // the Knight's weapons' wakes (Views/Models/KnightMoves.cs)
            BoSlide(false);
            TtSlide(false);
        }

        // --- Per-frame buckets: the looks ask for their own kind instead of each filtering the whole list ---------------

        List<Effect>[] fxBuckets;
        List<Enemy>[] enemyBuckets;
        bool lookBucketsLive;  // true while DrawWorld draws: the buckets match the game this frame
        readonly List<Effect>[] fxScratch = NewLists<Effect>(8);
        readonly List<Enemy>[] enemyScratch = NewLists<Enemy>(8);
        int fxScratchAt, enemyScratchAt;

        static List<T>[] NewLists<T>(int n)
        {
            var a = new List<T>[n];
            for (int i = 0; i < n; i++)
                a[i] = new List<T>();
            return a;
        }

        static int EnumSize(Type t)
        {
            int max = 0;
            foreach (var v in Enum.GetValues(t))
                max = Math.Max(max, Convert.ToInt32(v));
            return max + 1;
        }

        /// Sorts this frame's effects by FxKind and enemies by EnemyType, in their list order (the lists are kept and reused).
        void FillLookBuckets()
        {
            if (fxBuckets == null)
            {
                fxBuckets = NewLists<Effect>(EnumSize(typeof(FxKind)));
                enemyBuckets = NewLists<Enemy>(EnumSize(typeof(EnemyType)));
            }
            foreach (var l in fxBuckets)
                l.Clear();
            foreach (var l in enemyBuckets)
                l.Clear();
            foreach (var fx in game.Effects)
                fxBuckets[(int)fx.Kind].Add(fx);
            foreach (var e in game.Enemies.Values)
                enemyBuckets[(int)e.Type].Add(e);
            lookBucketsLive = true;
        }

        /// This frame's effects of one kind, in game.Effects order. Outside DrawWorld (the HUD, tools) it filters the
        /// list there and then, into one of a few reused lists.
        List<Effect> FxOf(FxKind kind)
        {
            if (lookBucketsLive)
                return fxBuckets[(int)kind];
            var l = fxScratch[fxScratchAt++ & 7];
            l.Clear();
            foreach (var fx in game.Effects)
                if (fx.Kind == kind)
                    l.Add(fx);
            return l;
        }

        /// This frame's enemies of one type, in game.Enemies order (as FxOf).
        List<Enemy> EnemiesOf(EnemyType type)
        {
            if (lookBucketsLive)
                return enemyBuckets[(int)type];
            var l = enemyScratch[enemyScratchAt++ & 7];
            l.Clear();
            foreach (var e in game.Enemies.Values)
                if (e.Type == type)
                    l.Add(e);
            return l;
        }

        /// Enemy bullets, drawn last in the arena (after effects, sparks and the additive glow; before Fogbound's mist and
        /// the mood tint): whatever the players' weapons are doing, the shots you have to dodge stay on top.
        void DrawEnemyShots(float t)
        {
            foreach (var b in game.Bullets.Values)
                if (b.Kind >= Defs.SmallShot && Defs.IsEnemyShot(b.Kind) && !PvBossShot(b, t))
                    DrawStandingShot(b, t, false);
        }

        /// Under a player: the healer's aura, Barrier, buffs, the parry shield and ultimates' looks.
        void DrawPlayerAuras(Player p, float t)
        {
            if (LaunchHides(p))
                return;  // not landed yet (LaunchIntro.cs)
            if (p.Downed)
                return;
            EfZone(p.Disp);
            LookOf(p.Kit).Auras?.Invoke(this, p, t);  // the class's own auras (ClassLooks.cs)
            EfEnd();
            DrawBuffTimers(p, t);  // a shrinking arc under them for each timed buff (AbilityLooks.cs)
            DrawBannerAura(p, t);  // the Knight banners on the allies in them (KnightBannersLook.cs)
            DrawRocketAura(p, t);  // Rocket Drop's time ring, the ∞ chip and your blast reach (RocketDropLook.cs)
            EfZone(p.Disp);
            DrawSoldierCallingUnder(p, t);  // the Nano Sprayer's mist, the Lifeline Tether's beam, Defib pips (SoldierCallingsLook.cs)
            EfEnd();
            DrawFoamAura(p, t);    // Hazard Foam's time ring, tank bar and where your foam lands (HazardFoamLook.cs)
            EfZone(p.Disp);
            DrawRodAura(p, t);     // Lightning Rod's charge (LightningRodLook.cs)
            EfEnd();
            DrawConduitWeb(p, t);  // Conduit Web's time ring, and the plain web with Visual effects off (ConduitWebLook.cs)
            DrawEyeOfCalm(p, t);   // Eye of Calm's hurricane (EyeOfCalmLook.cs)
            DrawVortex(p, t);      // the Vortex ultimate's storm (VortexLook.cs)
            EfZone(p.Disp);
            DrawLivingBoltAura(p, t);  // Living Bolt with the effects off (LivingBoltLook.cs)
            EfEnd();
            DrawRockGlovesUnder(p, t);  // Rock Gloves' ripples, fist shadows, time ring and Haymaker pips (RockGlovesLook.cs)
            DrawExcaliburUnder(p, t);  // Excalibur's pool of light, time ring and swing pips (ExcaliburLook.cs)
            DrawRodentPortal(p, t);  // the Rodent Minigun's portal (RodentMinigunLook.cs)
            EfZone(p.Disp);
            DrawRavagerUnder(p, t);  // Blood Ravager's glow, reach ring and back legs (BloodRavagerLook.cs)
            EfEnd();
            DrawBoilUnder(p, t);  // Blood Boil's glow, heat rings and time arc (BloodBoilLook.cs)
            DrawForbiddenAura(p, t);  // Forbidden Path's time ring, lock chain, Spiral trail and Gate runes (ForbiddenPathLook.cs)
            DrawHeartbeatUnder(p, t);  // Heartbeat's veins, waves, reach ring and pips (HeartbeatLook.cs)
            DrawSacrificeUnder(p, t);  // Sacrificial Ritual's sigil, spikes, body, cord, time ring and pips (SacrificialRitualLook.cs)
            EfZone(p.Disp);
            DrawSwarmHeartUnder(p, t);  // Heart of the Swarm's reach, beat arc, tether, tendrils, rings and heal veins (HeartOfTheSwarmLook.cs)
            EfEnd();
            DrawStaticBubble(p, t);  // Static Bubble round its caster, Static Rush on anyone (StaticBubbleLook.cs)
            EfZone(p.Disp);
            DrawPossessUnder(p, t);  // Possess's tether from the statue to the enemy you're in (PossessLook.cs)
            EfEnd();
            EfZone(p.Disp);
            DrawAstralUnder(p, t);  // Astral Projection's ward, silver cord, tether ring and beam (AstralProjectionLook.cs)
            EfEnd();
            DrawStonespearUnder(p, t);  // the hovering spears' shadows (StonespearLook.cs)
            EfZone(p.Disp);
            DrawTessenUnder(p, t);  // the Twin Tessen's Tailwind and Breeze arc (TwinTessenLook.cs)
            EfEnd();
            EfZone(p.Disp);
            DrawChitin(p, t);  // Hive Censer chitin (HiveCenserLook.cs)
            EfEnd();
            DrawStaticShockUnder(p, t);  // Overcharge's gold ring; the plain cone (StaticShockLook.cs)
            if (p.CoatT > 0f)
            {
                EfZone(p.Disp);
                DrawHealingCoat(p, t);  // a Sanguine Orb's healing blood (HemomancerLook.cs)
                EfEnd();
            }
            if (p.NeedleN > 0 && !Ef3D)
            {
                EfZone(p.Disp);
                DrawNeedlesInPlayer(p, t);  // Acupuncture Needles in you, healing (AcupunctureLook.cs; the 3D view's: NeedleMoves.cs)
                EfEnd();
            }
            if (p.Weapon.Id == WeaponId.Katana)  // where you are in the combo (KatanaLook.cs)
                DrawKatanaHud(p, t);
            if (p.Weapon.Id == WeaponId.BoStaff)  // both stances' places in their chains (BoStaffLook.cs)
                DrawBoStaffPips(p, t);
            DrawStarRide(p, t);  // the Great Star's ink going and its furrow as they ride it (Views/Models/StarMoves.cs)
            if (p.Id == game.MyId && Game.InGreatStar(p))
                DrawGreatStarRoute(p, t);  // the Great Star's ink route as you draw it (GreatStarLook.cs)
            if (p.Id == game.MyId && game.VeinDrawSlot >= 0)
                DrawVeinDraw(p, t);  // the vein you're drawing (VeinRushLook.cs)
            DrawVeinLineOther(p, t);  // a teammate's vein as they draw it (VeinRushLook.cs)
            if (p.Id == game.MyId && game.OathPickSlot >= 0)
                DrawOathPick(p, t);  // Guardian's Oath waiting for you to click the ally to grab (GuardiansOathLook.cs)
            if (p.Id == game.MyId && game.OctoPickSlot >= 0)
                DrawOctoPick(p, t);  // Octopus Familiar waiting for you to click a player (OctopusFamiliarLook.cs)
            if (p.Id == game.MyId && game.AimPickSlot >= 0)
                DrawAimPick(p, t);  // an ability's ghost at the cursor, waiting for the click (AimPickLook.cs)
            if (p.Id == game.MyId && game.WebPickSlot >= 0)
                DrawWebPick(p, t);  // Mending Web waiting for you to click two walls (MendingWebLook.cs)
            if (p.Weapon.Id == WeaponId.DragonFangKunai && p.KunaiMarkT > 0f)  // the shadow kunai's mark: blink there with a double-tap
            {
                var shade = new Rgba(0.55f, 0.45f, 0.85f);
                V2 m = p.KunaiMark;
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 8f);
                Arc(m, 12f + 3f * pulse, 1.5f, shade.WithAlpha(0.7f), 16);
                Line(m + new V2(-6f, -6f), m + new V2(5f, 5f), 3f, shade);  // the knife, stuck in the ground
                Line(m + new V2(-8f, -3f), m + new V2(-3f, -8f), 2f, shade.WithAlpha(0.8f));
            }
            if (p.Weapon.Id == WeaponId.IceShards && p.Orbiters > 0)  // Ice Shards waiting in orbit, or spinning (IceShardSpinLook.cs)
            {
                EfZone(p.Disp);
                DrawIceOrbit(p, t);
                EfEnd();
            }
            if (p.Weapon.Id == WeaponId.Lightbringer && p.Light > 0)  // the light gauge: pips filling round you, a halo once it's full
            {
                bool full = p.Light >= Game.LightMax;
                float r = p.Def.BodyR + 9f;
                var c = new Rgba(1f, 0.95f, 0.65f, full ? 0.7f + 0.3f * Mathf.Sin(t * 10f) : 0.75f);
                for (int i = 0; i < p.Light; i++)
                    Circle(p.Disp + V2.FromAngle(-MathX.Pi / 2f + MathX.Tau * i / Game.LightMax) * r, full ? 2.6f : 2f, c, 6);
                if (full)
                    Arc(p.Disp, r + 5f, 2f, c.WithAlpha(0.5f), 24);
            }
            if (p.Weapon.Id == WeaponId.TreantRod)  // the root from you to your Treant (RootLook.cs: the same bark as the lash)
                foreach (var m in game.Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.Treant && !Game.TreantWalks(m))  // (gone while it's on its feet)
                    {
                        V2 to = m.Disp - p.Disp;
                        float len = to.Length;
                        if (len < 4f)
                            break;
                        if (!In3D)  // (solid wood there: TnTether)
                            DrawRoot(p.Disp, to / len, len, 5f, 4f, -t * 2f, 0.95f, true, false);
                        Line(p.Disp, m.Disp, Game.VineWidth * 2f, RootBark.WithAlpha(0.07f));  // how wide it mends and stings
                        break;
                    }
            if (p.Role == Role.Healer)
                DrawHealerAura(p, t);  // HealerAuraLook.cs
            DrawHealingAura(p, t);  // round anyone a healing circle is healing (HealingAuraLook.cs)
            if (fxOn)
                DrawBulwark(p, t);  // eight armour plates (BarrierLook.cs)
            else if (p.BarrierT > 0f)
            {
                // Fades as it soaks damage; flickers when nearly broken or about to expire.
                float strength = MathX.Clamp01(p.BarrierFrac);
                bool failing = p.BarrierT < 1f || strength < 0.25f;
                float a = !failing || MathX.Fmod(t, 0.2f) < 0.1f ? 0.3f + 0.5f * strength : 0.15f;
                Circle(p.Disp, p.BarrierRadius, new Rgba(0.4f, 0.7f, 1f, 0.04f + 0.1f * strength), 64);
                Arc(p.Disp, p.BarrierRadius, 1.5f + 2.5f * strength, new Rgba(0.5f, 0.8f, 1f).Mix(BpLamp(p.BarrierHeat), p.BarrierHeat).WithAlpha(a), 64);
            }
            if (p.OverdriveT > 0f && !CfLook)
                EfHoop(p.Disp, 14f + 10f * Mathf.Sin(t * 5f), p.Def.BodyR + 7f + 2f * Mathf.Sin(t * 20f), 2.5f, new Rgba(1f, 0.4f, 0.3f, 0.8f), 32);
            if (p.SwiftT > 0f)
            {
                EfZone(p.Disp);
                DrawSwiftness(p, t);  // cyan ring and speed streaks (HolyCrossLook.cs)
                EfEnd();
            }
            if (p.MomentumStacks > 0 || p.MomentumKills > 0 || p.MomentumShow > 0.01f)
                DrawMomentum(p, t);  // a streak of light circling you per stack, trailing behind as you run (MomentumLook.cs)
            if (p.AdrenalineT > 0f)
            {
                EfZone(p.Disp);
                DrawAdrenaline(p, t);  // a gold ring (AdrenalineLook.cs; its fire: BoosterMoves.cs)
                EfEnd();
            }
            if (p.AegisT > 0f && !HcOn)  // Aeroaegis: the gust shell (AeroaegisLook.cs; in the 3D view: AeroaegisFxLook.cs)
                DrawAeroaegis(p, t);
            if (p.WardT > 0f && !p.Downed)  // Martyr's ward: a halo of twelve beads, one a second (MartyrLook.cs)
            {
                EfZone(p.Disp);
                DrawMartyrHalo(p, t);
                EfEnd();
            }
            EfZone(p.Disp);
            DrawGustBoost(p, t);  // a Gust Gate boost: speed lines and a swirl (GustGateLook.cs)
            EfEnd();
            if (p.ShellOn && !BshShown(p))  // Blood Shell: the bubble (BloodShellLook.cs; in the 3D view: BloodShellFxLook.cs)
                DrawBloodShell(p, t);
            if (p.ShieldHp > 0f && p.Kit == Kit.Hemomancer)  // Blood Gift alone: plates of blood (HemomancerLook.cs)
            {
                EfZone(p.Disp);
                DrawBloodShellOn(p, t);
                EfEnd();
            }
            else if (p.ShieldHp > 0f && p.MercyT <= 0f)  // a shield, the plain ring (a Lightbringer's ward draws its own plates)
                EfHoop(p.Disp, 15f, p.Def.BodyR + 5f, 3f, new Rgba(0.5f, 0.7f, 1f, 0.4f + 0.5f * Mathf.Min(1f, p.ShieldHp / 60f)), 32);
            if (Game.Armored(p))  // an Armor Drop vest's armor: a steel half-shell (ArmorDropLook.cs)
            {
                EfZone(p.Disp);
                DrawArmorShell(p, t);
                EfEnd();
            }
            if (p.OverHp > 0f && !p.Downed)  // a health shrine's health past max: a gold ring with turning ticks (ShrineLook.cs)
                DrawOverHealth(p, t);
            if (p.LegionT > 0f)  // Legion: the blood moon (LegionLook.cs)
                DrawBloodMoon(p, t);
            if (p.FrenzyT > 0f)  // Alpha Call
                EfHoop(p.Disp, 14f, p.Def.BodyR + 9f, 2f, new Rgba(1f, 0.5f, 0.3f, 0.7f), 16, t * 6f, MathX.Pi);
            if (p.ParryActive && Game.InMaelstrom(p))
                DrawMaelstrom(p, t);  // the Maelstrom swap card (MoveSwapsLook.cs)
            else if (p.ParryActive && Game.Bubbled(p))
                DrawBubble(p, t);  // the Bubble swap card (MoveSwapsLook.cs)
            else if (DrawClassShield(p))
            {
                // the class's own shield, up, going down or broken (ParryShields.cs)
            }
            else if (p.ParryActive)
                DrawParryShield(p, t);
            else if (p.ParryBroken > 0f && !p.Downed && !Game.InMaelstrom(p))  // broken: cracked pieces until it's back
                for (int k = 0; k < 3; k++)
                    Arc(p.Disp, p.Def.BodyR + 9f, 2f, new Rgba(1f, 0.45f, 0.45f, 0.35f), 4, p.Aim - 0.8f + k * 0.6f, 0.35f);
            else if (p.Id == game.MyId && p.ParryHp < Game.ParryMax(p) && p.Stats.Parry == ParryKind.Shield)  // lowered and refilling: your own gauge, faintly
                DrawParryGauge(p, t, 0.4f);
            if (p.DomeT > 0f)  // Fortress: the dome (DomeLook.cs)
                DrawFortressDome(p, t);
            EfZone(p.Disp);
            DrawRiotGear(p, t);  // Riot Gear's plate (RiotGearLook.cs)
            EfEnd();
            DrawVanishSmoke(p, t);  // Vanish (NinjaLooks.cs)
            EfZone(p.Disp);
            DrawOniUnder(p, t);  // Oni Mask's flame aura and afterimages (OniMaskLook.cs)
            EfEnd();
            DrawCeremonialFloor(p, t);  // Ceremonial Armor's aura, rings and sigil (CeremonialArmorLook.cs)
            EfZone(p.Disp);
            DrawSpiritBack(p, t);  // Spirit Avatar's ink body, seal, mask and the cleave's floor arc, under the model (SpiritAvatarLook.cs)
            EfEnd();
            if (p.CrSurgeT > 0f)  // a Chakra Surge: its ring and jade wake (ChakraReservesLook.cs)
            {
                EfZone(p.Disp);
                DrawChakraSurge(p, t);
                EfEnd();
            }
            if (p.DashT > 0f)  // Healing Dash's sprint: speed lines and a mint wake (NinjaLooks.cs)
            {
                EfZone(p.Disp);
                DrawDashWake(p, t);
                EfEnd();
            }
            else if (!p.StarRiding && (p.Id == game.MyId ? game.SprintT > 0f : p.Sprint > 0))  // the Dodge's held sprint (NinjaLooks.cs)
            {
                EfZone(p.Disp);
                DrawSprintWake(p, t, p.Id == game.MyId ? game.SprintFade : p.Sprint / 255f);
                EfEnd();
            }
            if (p.Chains.Count > 0)  // the Blood Lash's chains (BloodLashLook.cs)
                DrawLashChains(p, t);
            if (p.Weapon.Id == WeaponId.BloodBrawler)  // the Blood Brawler's fists, strings, mark and grip (BloodBrawlerLook.cs)
            {
                EfZone(p.Disp);
                DrawBsFists(p, t);
                EfEnd();
            }
            if (p.TitheClock > 0f && !MsThings)  // Vein Tithe from above: heart, arteries, cuffs (VeinTitheLook.cs; in the 3D view: OpenHeartMoves.cs)
            {
                EfZone(p.Disp);
                DrawTithe(p, t);
                EfEnd();
            }
            if (p.RainClock > 0f)  // Sanguine Rain: siphon, seeds, rings, tether (SanguineRainLook.cs)
            {
                EfZone(p.Disp);
                DrawRain(p, t);
                EfEnd();
            }
            if (p.GaleT > 0f)  // Gale Wall's lens and the shots hung in it (GaleWallLook.cs)
                DrawGaleWall(p, t);
            if (p.GlassT > 0f)  // Sanctum Glass's pane (SanctumGlassLook.cs)
                DrawSanctumGlass(p, t);
            if (p.HarvestHold > 0f)  // Crimson Harvest's ball and tendrils (CrimsonHarvestLook.cs)
            {
                EfZone(p.Disp);
                DrawHarvest(p, t);
                EfEnd();
            }
            if (p.OrbitT > 0f)  // Blade Fan's circling kunai (NinjaLooks.cs)
            {
                EfZone(p.Disp);
                DrawBladeOrbit(p, t);
                EfEnd();
            }
            EfZone(p.Disp);
            DrawWaterWard(p, t);  // Water Ward's circling drops (WaterWardLook.cs; returns at once without any)
            EfEnd();
        }

        /// The parry shield: an arc toward the cursor, with its durability gauge around the outside.
        void DrawParryShield(Player p, float t)
        {
            float rr = p.Def.BodyR + Game.ParryReachOf(p) * 0.55f;
            var sc = new Rgba(0.55f, 0.9f, 1f);
            float from = p.Aim - Game.ParryArc(p), span = Game.ParryArc(p) * 2f;
            if (Ef3D)  // (it stands: Views/Models/EffectSolids.cs)
            {
                EfShield(p.Disp, rr + 2f, from, span, 4f, 38f, sc.WithAlpha(0.4f), sc.Mix(Rgba.White, 0.6f).WithAlpha(0.95f));
                DrawParryGauge(p, t, 1f);
                return;
            }
            Arc(p.Disp, rr, 14f, sc.WithAlpha(0.45f), 20, from, span);                          // the shield's face
            Arc(p.Disp, rr + 7f, 4f, sc.Mix(Rgba.White, 0.6f).WithAlpha(0.95f), 20, from, span);  // bright rim
            for (int k = 0; k <= 1; k++)  // end caps
                Circle(p.Disp + V2.FromAngle(from + span * k) * (rr + 2f), 4f, sc.Mix(Rgba.White, 0.4f), 8);
            DrawParryGauge(p, t, 1f);
        }

        /// The parry's durability: a thin blue bar just outside the shield's rim that shrinks toward your aim
        /// as it wears, blinking red when nearly broken. Faint (alpha below 1) while the shield is lowered.
        void DrawParryGauge(Player p, float t, float alpha)
        {
            float hp = Mathf.Clamp01(p.ParryHp / Game.ParryMax(p));
            float rad = p.Def.BodyR + Game.ParryReachOf(p) * 0.55f + 12.5f, half = Game.ParryArc(p);
            var gc = new Rgba(0.37f, 0.71f, 1f);
            var warn = new Rgba(1f, 0.42f, 0.42f);
            if (Ef3D)  // (a low rail at the shield's foot: Views/Models/Indicators.cs)
            {
                bool worn = hp < 0.35f && alpha >= 1f;
                Rgba on = (worn ? (MathX.Fmod(t, 0.2f) < 0.1f ? warn : gc.Mix(warn, 0.35f)) : gc).WithAlpha(0.95f * alpha);
                IndBand(p.Disp, rad, 2f, p.Aim - half, half * 2f, 1.5f, 4.5f, gc.WithAlpha(0.22f * alpha), gc.WithAlpha(0.35f * alpha));
                IndBand(p.Disp, rad, 3f, p.Aim - half * hp, half * 2f * hp, 1.5f, 8f, on, on.Mix(Rgba.White, 0.5f).WithAlpha(on.A));
                return;
            }
            Arc(p.Disp, rad, 4f, new Rgba(0.02f, 0.03f, 0.07f, 0.55f * alpha), 20, p.Aim - half, half * 2f);  // dark backing
            Arc(p.Disp, rad, 2.5f, gc.WithAlpha(0.18f * alpha), 20, p.Aim - half, half * 2f);                // empty track
            if (hp <= 0f)
                return;
            bool low = hp < 0.35f && alpha >= 1f;
            Rgba c = low ? (MathX.Fmod(t, 0.2f) < 0.1f ? warn : gc.Mix(warn, 0.35f)) : gc;
            Arc(p.Disp, rad, 2.5f, c.WithAlpha(0.95f * alpha), 20, p.Aim - half * hp, half * 2f * hp);
        }

        /// Players' big shots (kinds below Defs.SmallShot), drawn under enemies.
        void DrawBigShot(Bullet b, float t)
        {
            float keep = glAlpha;
            glAlpha = keep * TeammateShotAlpha(b);  // WorldShots.cs
            DrawBigShotLook(b, t);
            glAlpha = keep;
        }

        void DrawBigShotLook(Bullet b, float t)
        {
            DrawShotMods(b, t);
            if (DrawAbilityShot(b, t))
                return;  // Nova's comets, the turret's tracers (SentryNovaLook.cs)
            if (DrawWeaponShot(b, t))
                return;  // its weapon's new look (ShotLooks.cs)
            if (b.Kind == Defs.GrenadeShot)  // spinning grenade with a blinking fuse
            {
                if (fxOn)
                {
                    DrawGrenadeFlight(b, t);  // SoldierLooks.cs
                    return;
                }
                Polygon(b.Pos, b.Radius, 6, t * 12f, Defs.BulletColor(b.Kind));
                if (MathX.Fmod(t, 0.15f) < 0.075f)
                    Circle(b.Pos, 3f, new Rgba(1f, 0.3f, 0.2f), 8);
                return;
            }
            var shotCol = ShotColor(b.Kind, b.Owner);
            if (b.Kind == Defs.FireShot || b.Kind == Defs.HolyShot || b.Kind == Defs.ArcaneShot)
                Circle(b.Pos, b.Radius * (1.8f + 0.3f * Mathf.Sin(t * 30f + b.Id)), shotCol.WithAlpha(0.25f), 12);
            if (b.Kind == Defs.RailShot)
                Line(b.Pos - b.Vel * 0.03f, b.Pos, 3f, Defs.BulletColor(b.Kind).WithAlpha(0.6f));
            Circle(b.Pos, b.Radius, shotCol.WithAlpha(0.8f), 10);
        }

        /// An incoming lightning strike: a circle filling until it hits, ZoneLook.cs (or a Lich's dead hand, LichLook.cs).
        void DrawHazard(Hazard h, float t)
        {
            if (h.Kind == Game.HazardHand)
            {
                DrawDeadHand(h, t);
                return;
            }
            float f = 1f - MathX.Clamp01(h.T / Mathf.Max(0.01f, h.Duration));
            ZnWarnDisc(h.Pos, h.Radius, f, ZnLate(f), t);
        }

        /// Roar's ring.
        void DrawPlayerLinks(Player p, float t)
        {
            if (LaunchHides(p))
                return;
            if (p.TauntT > 0f && !p.Downed && fxOn)  // Roar: plates, a draining rim and tethers (TankLooks.cs)
                DrawRoarSustain(p, t);
            else if (p.TauntT > 0f && !p.Downed)  // Roar
                Arc(p.Disp, p.Def.BodyR + 12f + 3f * Mathf.Sin(t * 16f), 3f, new Rgba(1f, 0.4f, 0.25f, 0.85f), 32);
        }

        /// A health orb: a green disc with a white cross; big ones get a gold ring.
        void DrawOrb(Orb o, float t)
        {
            if (o.Vest)
            {
                DrawVest(o, t);  // an Armor Drop's ballistic vest (ArmorDropLook.cs)
                return;
            }
            if (o.Med)
            {
                DrawMedOrb(o, t);  // HealerKitLooks.cs
                return;
            }
            // Blink during the last 3 seconds before the orb disappears.
            if (o.Life < 3f && MathX.Fmod(t, 0.25f) < 0.1f)
                return;
            DrawPlainOrb(o, t);  // OrbLook.cs
        }

        /// What a player holds, over the body: each weapon at the ready or mid-swing, and what an ability puts round it. The run, and the
        /// menus' 3D previews (Views/ThreeD/PreviewFigures.cs).
        void DrawHeld(Player p, float t)
        {
            bool form = FormHides(p), holoP = form || PvHoloShown(p);  // a hologram holds its own weapon (Views/Models/Holo3D.cs); what a player turned into, none (SculptedForms.cs)
            bool held = !holoP && !Game.ExcOn(p) && !CrpPutAway(p);  // Excalibur puts the weapon away (ExcaliburLook.cs draws the giant sword), and so does Sacrificial Ritual
            if (held)
            {
                PvReliefWeapon(p);  // (a camera view: solid, at chest height, Views/Models/Relief.cs)
                DrawHalberdIdle(p, t);  // the Halberd held at the ready (HalberdLook.cs)
                DrawRapierIdle(p, t);  // the Rapier in its hand (RapierLook.cs)
                DrawKatanaIdle(p, t);  // the Katana held at the ready (KatanaLook.cs)
                DrawGreatsword(p);  // the Greatsword, at the ready or mid-move (GreatswordLook.cs)
                DrawQuarterstaff(p, t);  // the Quarterstaff held and swung (QuarterstaffLook.cs)
                DrawBoStaff(p, t);  // the Bo Staff in its hands, at the ready or mid-move (BoStaffLook.cs)
                DrawMeleeHeldIdle(p);  // the Kusarigama and Blood Lash held at the ready (MeleeLooks.cs)
                DrawTwinIdle(p, t);  // the Twin Blades' sabres held at the ready (TwinBladesLook.cs)
                DrawKnuckleIdle(p, t);  // the Arc Knuckles up in a guard (ArcKnucklesLook.cs)
                DrawNunIdle(p, t);  // the Nunchaku at rest, swung or spinning as wheels (NunchakuLook.cs)
                DrawNodIdle(p, t);  // the Nodachi at the ready or mid-step (NodachiLook.cs)
                DrawVgIdle(p, t);  // the Vowguard's sword and shield at the ready or mid-step (VowguardLook.cs)
            }
            PvCardAgain(p.Disp, p.Def.BodyR);
            DrawKnuckleLock(p, t);  // the Arc Knuckles' target reticle (ArcKnucklesLook.cs)
            PvReliefWeapon(p);
            if (held) DrawLightIdle(p, t);  // the Lightbringer held at the ready (LightbringerLook.cs)
            if (held) DrawLanceIdle(p, t);  // the Lance and shield held at the ready (LanceLook.cs)
            if (held) DrawFrostLanceHeld(p, t);  // the Frost Lance held and swung, its chain pips (FrostLanceLook.cs)
            if (held) DrawStormHammerIdle(p);  // the Storm Hammer held and thrown (Views/Models/StormMoves.cs)
            DrawBulwarkHeld(p, t);  // the Bulwark Barrier, and its Ram pips (BulwarkBarrierLook.cs)
            PvCardAgain(p.Disp, p.Def.BodyR);
            DrawMercyWard(p, t);  // a Lightbringer's ward on anyone (LightbringerLook.cs)
            PvReliefWeapon(p);
            if (held) DrawCenser(p, t);  // the Censer held and swung (CenserLook.cs)
            if (held) DrawBoneGuard(p, t);  // the Bone Guard's femur club held and swung (BoneGuardLook.cs)
            if (held) DrawHammerIdle(p, t);  // the Warhammer (MeleeLooks.cs)
            PvCardAgain(p.Disp, p.Def.BodyR);
            DrawStunned(p, t);  // WardenLook.cs
            DrawRodSparks(p, t);  // Lightning Rod's arcs on the body (LightningRodLook.cs)
            PvReliefWeapon(p);
            if (!form) DrawRockGlovesOver(p, t);  // Rock Gloves' gathering shards and floating fists (RockGlovesLook.cs)
            DrawExcaliburOver(p, t);  // Excalibur's swing and the giant sword (ExcaliburLook.cs)
            DrawRavagerOver(p, t);  // Blood Ravager's front legs and lash pips (BloodRavagerLook.cs)
            if (!form) DrawHeldStunGun(p, t);
        }

        /// A player, plus, near an edge, the part of them already coming in on the far side.
        void DrawPlayerWrapped(Player p, float t)
        {
            if (LaunchHides(p))
                return;  // still on its way down in a pillar of light (LaunchIntro.cs)
            DrawMoveGhosts(p, t);  // a dash's fading copies (MoveFeel.cs)
            CfDoubles(p, t);  // Salute's five more of them (Views/Models/CardBossMoves.cs)
            float aim = p.Aim;
            p.Aim += BallTurn(p) + ExkTurn(p) + CfSpun(p);  // (swinging into a ball weapon's throw: BallOrbitLook.cs; facing Excalibur while it's in the floor: ExcaliburMoves.cs; Starburst's spin: CardPlainMoves.cs)
            CfWear(p);  // (Overdrive: its weapon red hot; Views/Models/CardPlainMoves.cs)
            DrawPlayer(p, t);
            CfWear(null);
            p.Aim = aim;
            DrawSoldierMount(p, t);  // a Soldier Calling's shoulder mount (SoldierCallingsLook.cs)
            if (!p.Downed)
                DrawStonespears(p, t);  // the hovering spears (StonespearLook.cs)
            DrawHoneySpray(p, t);  // the Honeybee Staff's spray (HoneybeeLook.cs)
            if (game.IsHunted(p) && !p.Downed)
                DrawHuntedMark(p.Disp, p.Def.BodyR, t);  // ModifiersUi.cs
            if (game.Walled)
                return;  // nothing comes in on the far side when the edges are walls
            V2 real = p.Disp;
            float edge = p.Def.BodyR + 12f;
            float dx = real.X < edge ? AW : real.X > AW - edge ? -AW : 0f;
            float dy = real.Y < edge ? AH : real.Y > AH - edge ? -AH : 0f;
            // The copies on the far sides (no list: this runs per player per frame).
            if (dx != 0f) { p.Disp = real + new V2(dx, 0f); DrawPlayer(p, t); }
            if (dy != 0f) { p.Disp = real + new V2(0f, dy); DrawPlayer(p, t); }
            if (dx != 0f && dy != 0f) { p.Disp = real + new V2(dx, dy); DrawPlayer(p, t); }  // corners
            p.Disp = real;
        }

        /// A four-pointed throwing star.
        void DrawStar(V2 c, float r, float rot, Rgba col)
        {
            SetColor(col);
            for (int k = 0; k < 4; k++)
            {
                V2.Axes(rot + MathX.Pi / 2f * k, out V2 d, out V2 s);
                Tri(c + d * r, c + s * (r * 0.3f), c - s * (r * 0.3f));
            }
            Circle(c, r * 0.25f, NinjaCloth.WithAlpha(col.A), 6);
        }

        // --- GL primitives (arena coordinates; everything is triangles) -------

        Vector3 Px(V2 p)
        {
            if (levelOn)
                p = levelAt + UnrotateView(p - levelAt);  // a bar over a head stays level (CameraRotate.cs)
            if (pvProject)
                return PvPx(p);  // first person: through your eyes (Views/Projection)
            if (bodyXfOn)
                p = BodyFeelPoint(p);  // a moving body's stretch and lean (MoveFeel.cs)
            if (camZoomOn)
                p = ZoomPoint(p);  // the scroll-wheel zoom (CameraZoom.cs)
            var v = CanvasPx(glShift + p * glZoom);
            v.x += shakeX - leanPxX;  // screen shake (Juice.cs) and camera lean (CameraLean.cs) while the world is drawn; 0 otherwise
            v.y += shakeY + leanPxY;  // (GL's y runs up the screen, the arena's runs down)
            if (punchK != 0f)
            {
                float cx = punchX - leanPxX, cy = punchY + leanPxY;  // the Twin Rifle's punch, a charge weapon's draw and release: a hair bigger or smaller round you (TwinRifleFx.cs, ChargeCameraFx.cs)
                v.x = cx + (v.x - cx) * (1f + punchK);
                v.y = cy + (v.y - cy) * (1f + punchK);
            }
            return v;
        }

        /// A point on the UI canvas (or, while the world is drawn, in the arena) in screen pixels.
        Vector3 CanvasPx(V2 u)
        {
            float x = u.X + uiShift.X, y = u.Y + uiShift.Y;  // (uiShift: a menu panel sliding, WindowAnim.cs)
            if (crtSquashOn)  // the lobby's power-cycle leave squashing the screen about its middle (LobbyCrtLeave.cs)
            {
                x = W / 2f + (x - W / 2f) * crtSqX;
                y = H / 2f + (y - H / 2f) * crtSqY;
            }
            return new Vector3(offX + x * drawScale, UnityEngine.Screen.height - (offY + y * drawScale), 0f);
        }

        /// Start drawing game models (GL) on top of the menus, in UI canvas coordinates. IMGUI draws in order
        /// on Repaint, so models land above the panels drawn before and below those drawn after. Returns
        /// false (draw nothing) on other events. Always pair with EndUiGl.
        bool BeginUiGl()
        {
            if (Event.current.type != EventType.Repaint || glMaterial == null || (uiGlBlocked && !pieceGlOn))
                return false;  // (uiGlBlocked: the lobby sliding away, whose live models wait; LaunchIntro.cs)
            Gl.InGui = true;  // (GL immediate mode in OnGUI: GlBatch.cs)
            Gl.Use(glMaterial);
            uiGlOpen++;
            GL.PushMatrix();
            GL.LoadPixelMatrix();
            Gl.Begin();
            drawScale = scale;
            glAlpha = Ui.Alpha;  // models in a fading panel fade with it (the pause menu's run card, a window opening)
            if (pieceGlOn)  // a lobby piece arriving (LobbyEnter.cs): only its own models show, cut to its rect
            {
                glClip = pieceGlClip;
                glClipOn = true;
            }
            else if (menuGlClipX >= 0f)  // the main menu's scan line sweeping: models show only on the menu buttons' side of it (Menus.cs)
            {
                glClip = new Rect(menuGlClipX, 0f, Mathf.Max(0f, W - menuGlClipX), H);
                glClipOn = true;
            }
            return true;
        }

        /// While the main menu's box sweeps between the buttons and the picker: the scan line's x, so the buttons' GL models
        /// (your name card's figure) are cut there like the rest of the buttons. -1 = no cut.
        float menuGlClipX = -1f;

        void EndUiGl()
        {
            Gl.End();
            Gl.InGui = false;
            if (uiGlOpen > 0)
                uiGlOpen--;
            GL.PopMatrix();
            ResetUiGl();
        }

        /// BeginUiGls not yet closed by EndUiGl.
        int uiGlOpen;

        /// At the start of OnGUI: close a model draw an error left open (thrown between BeginUiGl and EndUiGl). Its
        /// GL.PushMatrix would otherwise stay, one more each frame, until Unity's "Matrix stack full depth reached".
        void RecoverUiGl()
        {
            if (uiGlOpen == 0)
                return;
            Diag.Warn("a model draw was left open by an error (screen " + session.Screen + "): closed");
            Gl.End();
            Gl.InGui = false;
            for (; uiGlOpen > 0; uiGlOpen--)
                GL.PopMatrix();
            ResetUiGl();
        }

        void ResetUiGl()
        {
            glZoom = 1f;
            glAlpha = 1f;
            glShift = V2.Zero;
            glClipOn = false;
        }

        // Clipping for menu previews (the loadout's mini-arena): triangles are cut to this UI canvas rect.
        bool glClipOn;
        Rect glClip;
        readonly V2[] clipIn = new V2[9], clipOut = new V2[9];

        /// Until EndUiGl (or UiNoClip), cut everything drawn to this rect of the UI canvas.
        void UiClip(Rect r)
        {
            if (pieceGlOn)  // a lobby piece being revealed (LobbyEnter.cs, LobbyCrt.cs): cut to both, so the models don't show past the reveal
            {
                float x0 = Mathf.Max(r.x, pieceGlClip.x), y0 = Mathf.Max(r.y, pieceGlClip.y);
                r = new Rect(x0, y0, Mathf.Max(0f, Mathf.Min(r.xMax, pieceGlClip.xMax) - x0), Mathf.Max(0f, Mathf.Min(r.yMax, pieceGlClip.yMax) - y0));
            }
            glClip = r;
            glClipOn = true;
        }

        void UiNoClip()
        {
            glClip = pieceGlClip;  // (back to the revealed piece's cut while one is drawing)
            glClipOn = pieceGlOn;
        }

        /// Models drawn next sit around (0, 0), scaled by zoom and centred on `at` (UI canvas).
        void UiModelAt(V2 at, float zoom)
        {
            glShift = at;
            glZoom = zoom;
        }

        static void SetColor(Rgba c)
        {
            if (rlOn)
                rlApp.RlFlush();  // (a camera view: the shape before this one is finished, Views/Models/Relief.cs)
            glCur = new Color(c.R, c.G, c.B, c.A);  // remembered for a held frame's replay (Juice.cs)
            if (glShadow)  // a Mirror Match's shadow: its player's look in dark violet (ChallengeLook.cs)
                glCur = ShadowTint(glCur);
            if (glStone > 0f)  // Possess's statue: grey stone (PossessLook.cs)
                glCur = StoneTint(glCur, glStone);
            if (glDesat > 0f)  // a run ending in a game over: the colour drains out (RunEnding.cs)
            {
                float l = 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;
                glCur = new Color(c.R + (l - c.R) * glDesat, c.G + (l - c.G) * glDesat, c.B + (l - c.B) * glDesat, c.A);
            }
            if (glAlpha < 1f)
                glCur.a *= glAlpha;
            if (glGlowK < 1f)  // the glow pass, at the Glow setting's strength (GlowPass, Juice.cs)
                glCur.a *= glGlowK;
            Gl.Color(glCur);
        }

        /// The glow pass's strength while it draws (1 outside it).
        static float glGlowK = 1f;

        /// UI GL's opacity (BeginUiGl takes Ui.Alpha, EndUiGl puts it back to 1); the arena's own drawing is always 1.
        static float glAlpha = 1f;

        void Tri(V2 a, V2 b, V2 c)
        {
            if (rlOn)
            {
                RlAdd(a, b, c);  // (a camera view: raised into a solid, Views/Models/Relief.cs)
                return;
            }
            if (!glClipOn)
            {
                if (pvMode == PvAir && !efFace)
                    EfSliceAt(EfFoot((a + b + c) / 3f));  // (3D: an effect in the air, Views/Models/EffectsAir.cs, as in the shapes below)
                Vector3 pa = Px(a), pb = Px(b), pc = Px(c);
                if (OffScreen(pa, pb, pc))
                    return;
                Vtx(pa);
                Vtx(pb);
                Vtx(pc);
                return;
            }
            V2 ua = glShift + a * glZoom, ub = glShift + b * glZoom, uc = glShift + c * glZoom;
            float x0 = glClip.x, x1 = glClip.xMax, y0 = glClip.y, y1 = glClip.yMax;
            if ((ua.X < x0 && ub.X < x0 && uc.X < x0) || (ua.X > x1 && ub.X > x1 && uc.X > x1) ||
                (ua.Y < y0 && ub.Y < y0 && uc.Y < y0) || (ua.Y > y1 && ub.Y > y1 && uc.Y > y1))
                return;  // all outside
            if (InClip(ua) && InClip(ub) && InClip(uc))
            {
                Vtx(CanvasPx(ua));
                Vtx(CanvasPx(ub));
                Vtx(CanvasPx(uc));
                return;
            }
            // Cut the triangle against each edge in turn (Sutherland-Hodgman), then fan it back into triangles.
            clipIn[0] = ua; clipIn[1] = ub; clipIn[2] = uc;
            int n = 3;
            n = ClipEdge(clipIn, n, clipOut, 0, x0, false);
            n = ClipEdge(clipOut, n, clipIn, 0, x1, true);
            n = ClipEdge(clipIn, n, clipOut, 1, y0, false);
            n = ClipEdge(clipOut, n, clipIn, 1, y1, true);
            for (int i = 1; i + 1 < n; i++)
            {
                Vtx(CanvasPx(clipIn[0]));
                Vtx(CanvasPx(clipIn[i]));
                Vtx(CanvasPx(clipIn[i + 1]));
            }
        }

        // A colour per vertex, clipped like Tri: the colours are blended along each cut edge.
        readonly V2[] cvIn = new V2[9], cvOut = new V2[9];
        readonly Rgba[] ccIn = new Rgba[9], ccOut = new Rgba[9];

        void ClippedVTri(V2 a, Rgba ca, V2 b, Rgba cb, V2 c, Rgba cc)
        {
            V2 ua = glShift + a * glZoom, ub = glShift + b * glZoom, uc = glShift + c * glZoom;
            float x0 = glClip.x, x1 = glClip.xMax, y0 = glClip.y, y1 = glClip.yMax;
            if ((ua.X < x0 && ub.X < x0 && uc.X < x0) || (ua.X > x1 && ub.X > x1 && uc.X > x1) ||
                (ua.Y < y0 && ub.Y < y0 && uc.Y < y0) || (ua.Y > y1 && ub.Y > y1 && uc.Y > y1))
                return;  // all outside
            cvIn[0] = ua; cvIn[1] = ub; cvIn[2] = uc;
            ccIn[0] = ca; ccIn[1] = cb; ccIn[2] = cc;
            int n = 3;
            n = ClipEdgeC(cvIn, ccIn, n, cvOut, ccOut, 0, x0, false);
            n = ClipEdgeC(cvOut, ccOut, n, cvIn, ccIn, 0, x1, true);
            n = ClipEdgeC(cvIn, ccIn, n, cvOut, ccOut, 1, y0, false);
            n = ClipEdgeC(cvOut, ccOut, n, cvIn, ccIn, 1, y1, true);
            for (int i = 1; i + 1 < n; i++)
            {
                SetColor(ccIn[0]); Vtx(CanvasPx(cvIn[0]));
                SetColor(ccIn[i]); Vtx(CanvasPx(cvIn[i]));
                SetColor(ccIn[i + 1]); Vtx(CanvasPx(cvIn[i + 1]));
            }
        }

        static int ClipEdgeC(V2[] src, Rgba[] srcC, int n, V2[] dst, Rgba[] dstC, int axis, float at, bool max)
        {
            int m = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                V2 p = src[i], q = src[j];
                float pv = axis == 0 ? p.X : p.Y, qv = axis == 0 ? q.X : q.Y;
                bool pin = max ? pv <= at : pv >= at, qin = max ? qv <= at : qv >= at;
                if (pin)
                {
                    dst[m] = p; dstC[m] = srcC[i]; m++;
                }
                if (pin != qin)
                {
                    float k = (at - pv) / (qv - pv);
                    Rgba x = srcC[i], y = srcC[j];
                    dst[m] = V2.Lerp(p, q, k);
                    dstC[m] = new Rgba(x.R + (y.R - x.R) * k, x.G + (y.G - x.G) * k, x.B + (y.B - x.B) * k, x.A + (y.A - x.A) * k);
                    m++;
                }
            }
            return m;
        }

        bool InClip(V2 u) => u.X >= glClip.x && u.X <= glClip.xMax && u.Y >= glClip.y && u.Y <= glClip.yMax;

        /// Keeps the part of polygon src on one side of the line axis = at (max: keep below it), into dst.
        static int ClipEdge(V2[] src, int n, V2[] dst, int axis, float at, bool max)
        {
            int m = 0;
            for (int i = 0; i < n; i++)
            {
                V2 p = src[i], q = src[(i + 1) % n];
                float pv = axis == 0 ? p.X : p.Y, qv = axis == 0 ? q.X : q.Y;
                bool pin = max ? pv <= at : pv >= at, qin = max ? qv <= at : qv >= at;
                if (pin)
                    dst[m++] = p;
                if (pin != qin)
                    dst[m++] = V2.Lerp(p, q, (at - pv) / (qv - pv));
            }
            return m;
        }

        void Quad(V2 a, V2 b, V2 c, V2 d)
        {
            if (glClipOn || rlOn)
            {
                Tri(a, b, c);
                Tri(a, c, d);
                return;
            }
            // The same two triangles as Tri(a, b, c), Tri(a, c, d), with each corner put on screen once (4 Px, not 6):
            // every Line and FillRect comes through here.
            if (pvMode == PvAir && !efFace)
                EfSliceAt(EfFoot((a + c) / 2f));
            Vector3 pa = Px(a), pb = Px(b), pc = Px(c), pd = Px(d);
            if (!OffScreen(pa, pb, pc))
            {
                Vtx(pa);
                Vtx(pb);
                Vtx(pc);
            }
            if (!OffScreen(pa, pc, pd))
            {
                Vtx(pa);
                Vtx(pc);
                Vtx(pd);
            }
        }

        void FillRect(float x, float y, float w, float h, Rgba c)
        {
            SetColor(c);
            Quad(new V2(x, y), new V2(x + w, y), new V2(x + w, y + h), new V2(x, y + h));
        }

        void Line(V2 a, V2 b, float width, Rgba c)
        {
            if (pvMode == PvAir && EfLine(a, b, width, c))
                return;
            V2 n = (b - a).Normalized().Orthogonal() * (width / 2f);
            SetColor(c);
            Quad(a + n, b + n, b - n, a - n);
        }

        // --- Vertex budget: Unity's GL immediate mode costs per vertex, so a crowd (a breach wave's flood) is drawn
        // with no more of them than the screen shows. Neither changes the picture by more than a fraction of a pixel.

        float cullW, cullH;  // the screen in pixels (UpdateLayout and each DrawWorld); 0: no culling yet

        void RefreshCull()
        {
            cullW = UnityEngine.Screen.width;
            cullH = UnityEngine.Screen.height;
        }

        /// A triangle wholly off one side of the screen (screen pixels): GL would clip it to nothing anyway.
        bool OffScreen(Vector3 a, Vector3 b, Vector3 c) =>
            cullW > 0f && !pvProject && ((a.x < 0f && b.x < 0f && c.x < 0f) || (a.y < 0f && b.y < 0f && c.y < 0f) ||
                           (a.x > cullW && b.x > cullW && c.x > cullW) || (a.y > cullH && b.y > cullH && c.y > cullH));

        const float SegTol = 0.35f;  // px: how far a segment's middle may sit inside the true curve
        const float CrowdTolMax = 0.8f;  // px: the same while a big crowd is drawn (CrowdTol)
        const int CrowdFrom = 30, CrowdFull = 90;  // enemies on screen: the tolerance starts to grow, and is at its widest
        const int CrowdFlat = 55;  // this many on screen: the rings round enemies lie flat (ArcStands, Views/Models/Indicators.cs)
        float segTol = SegTol;  // the tolerance in use (CrowdTol raises it while the enemies are drawn)

        /// The curve tolerance for drawing the enemies this frame: SegTol with up to CrowdFrom on screen, growing to
        /// CrowdTolMax at CrowdFull. A breach flood of a hundred bodies is a third fewer vertices, each curve still within a
        /// pixel of true; a normal wave looks exactly as it did.
        float CrowdTol()
        {
            int n = 0;
            foreach (var e in game.Enemies.Values)
            {
                if (Game.IsHidden(e))
                    continue;
                Vector3 p = Px(e.Disp);
                if (pvProject)  // (a camera view's Px is in front of the camera, not on the screen)
                    n += p.z > PvNear && Mathf.Abs(p.x) * pvFocal < (pvCx + 40f) * p.z && Mathf.Abs(p.y) * pvFocal < (pvCy + 40f) * p.z ? 1 : 0;
                else if (cullW <= 0f || p.x > -40f && p.y > -40f && p.x < cullW + 40f && p.y < cullH + 40f)
                    n++;
            }
            arcLow = 1f - Mathf.Clamp01((n - CrowdFrom) / (float)(CrowdFlat - CrowdFrom));
            float k = Mathf.Clamp01((n - CrowdFrom) / (float)(CrowdFull - CrowdFrom));
            return SegTol + (CrowdTolMax - SegTol) * k;
        }

        /// How many of `segs` segments a curve of radius r (arena units) over `sweep` radians needs on screen. Only ever
        /// fewer: counts of 8 or less are left alone (a hexagon drawn as a 6-segment circle stays a hexagon).
        int SegsFor(V2 center, float r, float sweep, int segs)
        {
            if (segs <= 8 || r <= 0f)
                return segs;
            Vector3 p0 = Px(center), p1 = Px(center + new V2(r, 0f));
            float px = Mathf.Sqrt((p1.x - p0.x) * (p1.x - p0.x) + (p1.y - p0.y) * (p1.y - p0.y));
            int least = Mathf.Max(3, Mathf.CeilToInt(8f * Mathf.Abs(sweep) / MathX.Tau - 0.01f));  // (8 a full turn: a half turn 4)
            if (px <= segTol * 2f)
                return least;
            float step = 2f * Mathf.Acos(1f - segTol / px);  // the widest angle a segment may span
            int need = Mathf.CeilToInt(Mathf.Abs(sweep) / Mathf.Max(step, 1e-3f));
            return Mathf.Clamp(need, least, segs);
        }

        /// Each corner can be put on the screen once and shared by the triangles round it: nothing raises, clips or slices what's drawn now by the triangle, or drops one (a card's far corners).
        bool PlainShapes => !rlOn && !glClipOn && (!pvProject || pvMode == 0 || pvMode == 3 || pvMode == PvAir && efFace);

        void Circle(V2 center, float r, Rgba c, int segs)
        {
            if (pvMode == PvAir && EfCircle(center, r, c, segs))
                return;
            if (PvRounds)  // (the graphics card rounds it: Views/Projection/CardDiscs.cs)
            {
                if (rlOn)
                {
                    if (rlShot && RlShotDisc(center, r, c))
                        return;
                }
                else
                {
                    SetColor(c);
                    if (PvDisc(center, r))
                        return;
                }
            }
            segs = SegsFor(center, r, MathX.Tau, segs);
            SetColor(c);
            if (pvMode == 1 && PvCardDisc(center, r))
                return;
            V2 prev = center + new V2(r, 0);
            var unit = UnitCircle(segs);
            if (PlainShapes)
            {
                Vector3 mid = Px(center), was = Px(prev);
                for (int i = 1; i <= segs; i++)
                {
                    Vector3 now = Px(center + (unit != null ? unit[i] : V2.FromAngle(MathX.Tau * i / segs)) * r);
                    if (!OffScreen(mid, was, now))
                    {
                        Vtx(mid); Vtx(was); Vtx(now);
                    }
                    was = now;
                }
                return;
            }
            for (int i = 1; i <= segs; i++)
            {
                V2 next = center + (unit != null ? unit[i] : V2.FromAngle(MathX.Tau * i / segs)) * r;
                Tri(center, prev, next);
                prev = next;
            }
        }

        /// The unit circle cut into `segs` points (0 to segs, the same angles Circle used to work out each time), kept per count.
        static readonly V2[][] unitCircles = new V2[257][];
        static V2[] UnitCircle(int segs)
        {
            if (segs <= 0 || segs >= unitCircles.Length)
                return null;
            var u = unitCircles[segs];
            if (u == null)
            {
                u = unitCircles[segs] = new V2[segs + 1];
                for (int i = 0; i <= segs; i++)
                    u[i] = V2.FromAngle(MathX.Tau * i / segs);
            }
            return u;
        }

        void Arc(V2 center, float r, float width, Rgba c, int segs, float start = 0f, float sweep = MathX.Tau)
        {
            if (pvMode == PvAir && EfArc(center, r, width, c, segs, start, sweep) || Ef3D && ArcStands(center, r, width, c, start, sweep))
                return;  // (3D: an effect's ring in the air; a thin one on the floor stands as a low rim: Views/Models/Indicators.cs)
            float r0 = Mathf.Max(0f, r - width / 2f), r1 = r + width / 2f;
            if (segs > 8 && Mathf.Abs(sweep) >= MathX.Tau - 0.001f && PvBand(center, r0, r1, c, c))
                return;  // (a whole ring: one square, Views/Projection/CardDiscs.cs; 8 sides or fewer are meant to show)
            SetColor(c);
            segs = SegsFor(center, r1, sweep, segs);
            if (PlainShapes)
            {
                V2 d = V2.FromAngle(start);
                Vector3 in0 = Px(center + d * r0), out0 = Px(center + d * r1);
                for (int i = 1; i <= segs; i++)
                {
                    d = V2.FromAngle(start + sweep * i / segs);
                    Vector3 in1 = Px(center + d * r0), out1 = Px(center + d * r1);
                    if (!OffScreen(in0, out0, out1))
                    {
                        Vtx(in0); Vtx(out0); Vtx(out1);
                    }
                    if (!OffScreen(in0, out1, in1))
                    {
                        Vtx(in0); Vtx(out1); Vtx(in1);
                    }
                    in0 = in1; out0 = out1;
                }
                return;
            }
            for (int i = 0; i < segs; i++)
            {
                V2 d0 = V2.FromAngle(start + sweep * i / segs), d1 = V2.FromAngle(start + sweep * (i + 1) / segs);
                Quad(center + d0 * r0, center + d0 * r1, center + d1 * r1, center + d1 * r0);
            }
        }

        V2[] polyPts = new V2[32];  // Polygon's corners, reused (no array a call)

        void Polygon(V2 center, float r, int sides, float rot, Rgba c)
        {
            if (polyPts.Length < sides)
                polyPts = new V2[sides];
            var pts = polyPts;
            for (int i = 0; i < sides; i++)
                pts[i] = center + V2.FromAngle(rot + MathX.Tau * i / sides) * r;
            SetColor(c.Darkened(rlOn ? 0.18f : 0.45f));  // (a raised body: lit, not a dark hole: Views/Models/Relief.cs)
            for (int i = 0; i < sides; i++)
                Tri(center, pts[i], pts[(i + 1) % sides]);
            for (int i = 0; i < sides; i++)
                Line(pts[i], pts[(i + 1) % sides], 2.5f, c);
        }

        void Bar(V2 pos, float w, float h, float frac, Rgba c)
        {
            FillRect(pos.X, pos.Y, w, h, new Rgba(0f, 0f, 0f, 0.6f));
            FillRect(pos.X, pos.Y, w * MathX.Clamp01(frac), h, c);
        }

        void DrawAimLine(Player me, V2 cursor, float t)
        {
            V2 dir = V2.FromAngle(me.Aim);
            V2 from = me.Disp + dir * (me.Def.BodyR + 8f);
            if (Game.IsFlameStream(me.Weapon.Id))
                from = FtNozzleAt(me, me.Aim);  // from the drawn nozzle, under the stream (FlameStreamLook.cs)
            // Out to the crosshair, but never past where your shots (or swings) stop.
            float range = Mathf.Max(game.WeaponRange(me) - me.Def.BodyR - 8f, 20f);
            float toCursor = cursor.DistanceTo(me.Disp) - me.Def.BodyR - 8f;
            float reach = Mathf.Min(range, toCursor);
            if (reach < 4f)
                return;  // crosshair on top of you
            bool capped = toCursor >= range;  // the crosshair is beyond the weapon's reach: the look ends in a cap
            int look = AimLook();
            if (!IndAim(me, look, cursor, from, dir, reach, toCursor, capped, t))  // (the 3D view: from the gun's end, Views/Models/Indicators.cs)
                DrawAimLook(look, from, dir, reach, t, me.Def.Color, capped);  // AimLineLooks.cs
        }
    }
}
