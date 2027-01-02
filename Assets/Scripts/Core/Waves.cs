using System;
using System.Collections.Generic;

namespace Arena
{
    /// Wave flow: the run states between waves, clearing a wave and game over.
    public partial class Game
    {
        /// Live enemies that count for the wave (a Turnkey's traps and doors don't hold a wave open: Turnkey.cs).
        public int Foes()
        {
            int n = 0;
            foreach (var e in Enemies.Values)
                if (!IsPlanted(e.Type) && !e.Dormant)  // (a dormant group waits for its room: DormantGroups.cs)
                    n++;
            return n;
        }

        void CheckGameOver()
        {
            if (State == MatchState.GameOver || State == MatchState.Idle || State == MatchState.Victory || Players.Count == 0)
                return;
            if (InRoom)
            {
                if (RoomWiped())
                    RoomCatchesWipe();  // everyone in a challenge down just loses the challenge (Challenges.cs)
                return;
            }
            foreach (var p in Players.Values)
                if (!p.Downed || p.ReviveToken || p.SecondWind)
                    return;  // someone's standing, or will get up on their own
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.Phoenix)
                    return;  // a phoenix brings someone back on its next beat (Minions.cs)
            State = MatchState.GameOver;
            spawnQueue.Clear();
            squadQueue.Clear();
            foreach (var p in Players.Values)
            {
                p.Offer = null;
                p.LegendaryQueue.Clear();
                p.PendingLegendary = 0;
                p.PendingMods = 0;
                p.PendingCards = 0;
                p.WavePicks = 0;
                p.StartPick = false;
                p.PendingMilestones = 0;
                p.Offering = OfferKind.LevelUp;
            }
            BroadcastRunStats();
            RunOver(false);  // its save goes; profiles hear about it (RunSaves.cs)
            DoLog("game over at wave " + Wave + ", score " + Score);
        }

        bool openingBreak, openingHeld;  // host: the break before the run's first wave; a pick has held its countdown (TickWaves)

        void TickWaves(float dt)
        {
            if (ShowcaseMode)
            {
                TickShowcase(dt);  // the loadout preview's target dummies instead of waves (Showcase.cs)
                return;
            }
            if (DrillOn)
            {
                TickDrill(dt);  // a Training drill: no waves, each player's beacons (DrillGame.cs)
                return;
            }
            if (CellEdOn)
            {
                TickCellEd(dt);  // the between-waves state, held for good, on the map of every room (CellEditorMode.cs)
                return;
            }
            if (HangoutOn)
            {
                TickHangout(dt);  // the between-waves state, held for good (HangoutGame.cs)
                return;
            }
            if (State != MatchState.Intermission)
                openingBreak = openingHeld = false;  // (whatever started the first fight: the opening is over)
            TickBossBeams(dt);  // a beam into a boss's arena or the hub under way, the beam back after the boss (BossBeam.cs)
            switch (State)
            {
                case MatchState.Intermission:
                    if (Surv != null && SurvStarted)
                    {
                        TickSurvivalPicks();  // Survival: the clock is frozen while someone picks a level-up card (SurvivalGame.cs)
                        break;
                    }
                    BreakProps();  // the coming wave's crates and barrels stand through the break (Props.cs)
                    TickChallengeBreak(dt);  // a Data Gate open, counting down, or its challenge on in the pocket arena (Challenges.cs)
                    // The countdown waits while anyone is still choosing upgrades, for the host to pick a path, and for the shop.
                    if (PathOffer != null && Bot)
                        ChoosePath(rng.Next(2));  // a bot host picks for itself
                    TickShop(dt);  // the Bazaar's shop closes when everyone is done (Shop.cs)
                    TickBreakStatus();  // each player's status chip: picking, building, shopping, out looting, ready (WaveReady.cs)
                    TickHuntCheckpoint();  // the step-10 save, before the vote can pick a node (HuntMapGame.cs)
                    TickHuntMap(dt);  // the hunt map's vote on the next node (HuntMapGame.cs)
                    TickDuelRooms(dt);  // a mini-boss room can be taken on between waves too (GatekeeperRoom.cs)
                    TickKeepsake(dt);  // the vote on the room to keep through the map reset (MapReset.cs)
                    TickMysteryDoors();  // a door whose room no longer fits is re-planned or goes (MysteryDoors.cs)
                    if (RoomsOn)
                        TickStashClaims();  // a breach Stash's cache can be walked into between waves too (BreachEvent.cs)
                    if (openingBreak)  // the opening GET READY: a pick holds it, then OpeningCountdown runs (LaunchIntro.cs pauses to match)
                    {
                        if (AnyonePicking())
                            openingHeld = true;
                        else if (openingHeld)
                        {
                            openingHeld = false;
                            StateTimer = Math.Min(StateTimer, OpeningCountdown);
                        }
                    }
                    if (!AnyonePicking() && PathOffer == null && !ShopBlocksWave && !HuntMapBlocksWave && !KeepsakeOpen && !ChallengeHoldsBreak)  // (and while a Data Gate counts down or its challenge is on)
                    {
                        if (!TickBossGate(ref StateTimer, dt))  // before a boss: everyone in the boss gate instead (BossGate.cs)
                            TickReadyTimer(ref StateTimer, dt);  // ...and until everyone is ready (WaveReady.cs)
                    }
                    if (StateTimer <= 0f && ChallengeHoldsBreak)
                        break;  // (a challenge is on: the wave waits for it, Challenges.cs)
                    if (StateTimer <= 0f && BossBeamHold(dt))
                        break;  // the team is beamed into the boss's arena (or the hub) before the boss wave (BossBeam.cs)
                    if (StateTimer <= 0f)
                    {
                        if (ShopOpen && ServiceRooms)
                            CloseShop();  // the room shops close as the wave starts (gold and shelf are kept)
                        CloseBossGate();  // BossGate.cs
                        CloseUnusedPortal();  // a Data Gate nobody went through goes (Challenges.cs)
                        ResolveBuildRound();  // the building round closes as the wave starts: the winning room is built (ExpansionGame.cs)
                        OpenArrivingRooms(BossStartsNext);  // the rooms placed this break burst open, their sleepers pour out (ArrivingRooms.cs)
                        SweepFloorLoot();  // each player's own coins, vector pickups and chest cards left lying about go to them (Coins.cs)
                        SaveRun();  // everyone has picked: the save slot holds the run from here (RunSaves.cs)
                        // The wave start's grants come after the save: a continued or retried run replays this wave start, so a
                        // save that already held them would hand them out twice.
                        FieldTrainingRerolls();  // a Soldier's free reroll each wave (Soldier.cs)
                        if (ShownWave % 10 == 5)
                            foreach (var p in Players.Values)
                                p.Rerolls += MidRerolls;  // halfway to the boss: a reroll for everyone
                        State = MatchState.Fighting;
                        openingBreak = openingHeld = false;
                        spawnTimer = WaveNumbers.OpeningDelay;
                        if (SurvivalOn)
                        {
                            BeginSurvival();  // no wave to build: the clock starts (SurvivalGame.cs)
                        }
                        else
                        {
                            if (BossStartsNext)
                                BossSlot = true;  // the boss after every fifth regular wave: the wave number stays (Hunts.cs)
                            else if (LongLegs && Wave > 0 && !BossSlot && Leg == 0)
                                Leg = 1;  // a Campaign: the same track wave again, its second leg (Hunts.cs)
                            else
                            {
                                Leg = 0;
                                BossSlot = false;
                                Wave++;
                            }
                            PlaceFloatingRooms();  // a new boss cycle: its floating shop, Black Market and Gatekeeper rooms (ExpansionGame.cs)
                            PickRooms();   // the Expanding arena's walled world, on a regular wave (Rooms.cs)
                            PickLayout();  // this cycle's floor plan, or the open arena for a boss (LayoutRules.cs)
                            BuildWave(Wave);
                            if (BreachesOn)
                            {
                                FloodBreachWave();  // a breach wave: three times the enemies (Breaches.cs)
                                spawnTimer = Math.Max(spawnTimer, ModeRules.Extras ? Breaches.WarnTime(ActiveBreaches.Length) : Breaches.Telegraph);  // the cameras tour the breaches first (Game/BreachTour.cs)
                            }
                            CapSentries();  // at most 3 Beam Sentries and 3 Pulsars (Variety.cs)
                            WaveProps();  // crates and barrels (Props.cs)
                            BeginTimedWave();  // the wave's enemies arrive over a window (TimedWaves.cs)
                            MaybeLockPortal();  // once every five waves: a locked Data Gate on the ground (Challenges.cs)
                            HuntNodeWaveStart();  // an Ambush node: fewer, all at once (HuntMapGame.cs)
                        }
                        RaiseGuards();  // the placed rooms' guards come at you (BuffRooms.cs)
                        StartPendingAmbushes();  // ambush rooms opened between waves; a breach wave's wait for its warning (MysteryDoors.cs)
                        ModsWaveStart();  // Hunted's quarry, Second Wind back each boss cycle (Modifiers.cs)
                        MarkWaveStart();  // the wave's numbers start from here (WaveReady.cs)
                        DoLog("wave " + Wave + ": " + string.Join(",", spawnQueue));
                    }
                    break;
                case MatchState.Fighting:
                    if (Surv != null)
                    {
                        TickSurvival(dt);  // Survival: top the field up to the budget; no wave ever clears (SurvivalGame.cs)
                        break;
                    }
                    if (DevFreeze)
                        break;  // F1 dev tool: nothing new spawns and the wave doesn't clear (DevTools.cs)
                    TickPendingAmbushes(dt);  // ambushes held through a breach warning (MysteryDoors.cs)
                    TickRisers(dt);  // Zombie Infection's dead getting back up (Zombies.cs)
                    TickRoomsWave(dt);  // the Expanding arena's rooms (Rooms.cs)
                    if (TickSpawning(dt))
                    {
                        // (the wave's queue is still coming in: Spawner.cs)
                    }
                    else if (Foes() == 0 && PropsHoldWave())
                        HoldForTreasure();  // an unopened chest or an item left: the wave waits for it (Props.cs)
                    else if (Foes() == 0 && !ZombiesRising)
                    {
                        if (Hunt != null && Wave >= HuntLength)
                            Win();  // a Boss Hunt ends with its boss (Hunts.cs)
                        else if (Wave >= LastWave && BossSlot && !Endless)
                            Win();  // the last boss is beaten (Quick Play: the first, after wave 10) (the last regular wave only leads up to it)
                        else
                            WaveCleared();
                    }
                    break;
            }
            Remaining = PendingEnemies();
        }

        /// As a wave is cleared: the zones go, but for the players' own (ults, rains, smokes), which run out their clocks (AbilitiesRun).
        void ClearWaveZones()
        {
            var gone = new List<int>();
            foreach (var z in Zones.Values)
                if (!Players.ContainsKey(z.Owner))
                    gone.Add(z.Id);
            foreach (int id in gone)
                Zones.Remove(id);
        }

        void WaveCleared()
        {
            EndRoomsWave();  // an unbeaten Gatekeeper duel ends with the wave (Rooms.cs)
            SummariseWave();  // clear time, each player's numbers and awards (WaveReady.cs)
            ResetBossState();
            ResetVariety(false);  // pending Volatile bursts and Mirrored shots die with the wave (Variety.cs)
            ClearPods();  // a Turnkey's traps and doors left over go (NonShooters.cs)
            ClearRisers();
            FoldAllCovers();  // Deployable Covers fold away with a look rather than vanishing (DeployableCover.cs)
            FoldAllDecoys();  // and Decoy Dummies deflate (DecoyDummy.cs)
            FoldAllClaymores();  // and Claymores fold away (Claymore.cs)
            LiftAllBanners();  // the Knight banners come down: their cooldowns start (KnightBanners.cs)
            ClearWaveZones();
            Hazards.Clear();
            Cages.Clear();
            State = MatchState.Intermission;
            StateTimer = IntermissionTime;
            coopClock = false;  // (WaveReady.cs)
            buildHeld = 0f;
            clockKind = 0;
            HuntMapNodeCleared();  // the hunt map moves on (HuntMapGame.cs)
            if (CurrentPath != PathId.None && Wave >= PathTo && LegDone)
                FinishPath();  // its prize, then the plain arena for the boss (Paths.cs)
            foreach (var p in Players.Values)
            {
                if (BossSlot)
                    p.Wound = 0f;  // wounds carry across waves (owner Nov 20) and clear when a boss falls (Combat.cs)
                InfirmaryHeals(p);  // (BuffRooms.cs)
                if (p.Downed)
                    RevivePlayer(p, 0.4f);
                else
                    p.Hp = Math.Max(p.Hp, Math.Min(p.HealCap, p.Hp + p.MaxHp * 0.3f));
                if (p.Offer == null)
                    NextOffer(p);
            }
            if (BossSlot && Hunt == null)
            {
                if (!ExpandingOn)
                {
                    if (ModeRules.Paths)
                        OfferPaths();  // after a boss: two paths for the next stretch (not in Quick Play; the Expanding arena has none)
                }
                else if (!MapResetOn)
                    GiveSurpriseRoom();  // ...but a free, well-shaped room that closes a loop (ExpansionGame.cs, Docs/SurpriseRooms.md; the Campaign resets the map instead)
            }
            else if (ServiceRooms && RoomsOn && !ShopOpen && ModeRules.RunEvents)
                OpenShopRoom(Wave % Expansion.Milestone == 1 && FirstLeg);  // a connected shop or Black Market room: open each intermission (walk in); the shelf is new once a boss cycle
            RevealBreachRooms();  // every breach that is left opens onto a small room (BreachEvent.cs, Docs/BreachRooms.md)
            RevealBreachEvent();  // a breach event the wave ended before it opened: the room opens now (BreachEvent.cs)
            GrantVectorsForWave();  // vectors for everyone (ExpansionGame.cs)
            PayTreasuries();  // each Treasury's chest (BuffRooms.cs)
            SendWaveSummary();  // the wave's report goes out with the clear's vectors in it (WaveReady.cs)
            if (IsHost)
                AgeMapTurrets();  // a wave fewer for every turret (MapTurret.cs)
            if (!(BossSlot && Hunt == null && MapResetOn && OpenKeepsake()))  // the Campaign: a vote on the room to keep, then a fresh map with half the spent vectors back (MapReset.cs)
            {
                OpenBuildRound();  // a cleared wave opens a round of room proposals and a vote (ExpansionGame.cs)
                RollMysteryDoors();  // last round's unsaved doors expire, 1-2 new sealed doors appear (MysteryDoors.cs)
            }
            RemoveTemporaryMinions();
            UnlockPortal();  // this wave's locked Data Gate opens (Challenges.cs)
            HostClearEnemyBullets();
            ClearReady();  // nobody is ready yet (WaveReady.cs)
            DoLog("wave " + Wave + " cleared");
        }
    }
}
