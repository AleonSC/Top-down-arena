namespace Arena
{
    /// Clears the per-run lists the classes, weapons and enemies keep on the host (swings in flight, caltrops,
    /// shocks, ink, ...). Called by Stop: enemy, bullet and minion ids start again at 1 in the next run, so anything
    /// left over would land on an unrelated enemy (a stale seed, a coating, a steering waypoint).
    public partial class Game
    {
        void ResetRunLists()
        {
            // Knight and Soldier weapons
            pendingSwings.Clear(); skewerRuns.Clear(); slams.Clear();
            lanceRuns.Clear(); searRuns.Clear(); gauntlets.Clear(); cavalry.Clear(); volleys.Clear(); cannonBalls.Clear(); cannonCalls.Clear(); oaths.Clear();
            holyCrosses.Clear(); bladedRuns.Clear(); lifelines.Clear(); cnEvents.Clear(); chainRuns.Clear(); airRuns.Clear();
            hammerThrows.Clear(); esRuns.Clear(); esGreatCd.Clear(); hammerSlams.Clear(); hammerSlamCd.Clear(); shieldThrows.Clear();
            ammoKicks.Clear(); roarRuns.Clear(); ionTrails.Clear(); shocks.Clear(); rodCap.Clear(); splashSeen.Clear();
            // Ninja
            dolls.Clear();
            draws.Clear();
            dartFlocks.Clear();
            fangRuns.Clear(); katanaLater.Clear(); caltrops.Clear(); groves.Clear(); groveBleeds.Clear(); bells.Clear(); titheBursts.Clear();
            // Hemomancer and Elementalist
            freezeWaves.Clear(); shockRuns.Clear(); novaRuns.Clear(); tasers.Clear(); harvestTargets.Clear(); harvests.Clear(); waves.Clear();
            ResetHive();  // HiveCenser.cs
            heartDrops.Clear(); hfHost.Clear();  // HeartFlail.cs
            // enemies and bosses
            dives.Clear(); scytheCuts.Clear(); throwHits.Clear(); skipStops.Clear();
            steerMem.Clear();  // LayoutRules.cs: keyed by enemy id
            propRoutes.Clear();  // PropRoute.cs: keyed by enemy id
            ForgetRoutes();  // LayoutRules.cs: no steering on the last run's map while this one's graph builds
            pulseRuns.Clear(); medRuns.Clear(); decoySwings.Clear();  // MendPulse.cs, PillMortar.cs, DecoyDummy.cs
            hostDodgeAt.Clear();  // Dodge.cs (keyed by player id)
            ResetAttacks();
            ResetLocalCooldowns();
        }

        /// Everything still in flight, waiting or counted per id when the run ended. Suite `restart` fails on a list that keeps
        /// something from the last run: clear a new one here (or name it in the suite's KeptBetweenRuns, with the reason).
        void ResetAttacks()
        {
            // enemies on their way in: a gate left opening would let its enemy out in the next run's countdown
            ResetPortals();  // SpawnPortals.cs, SpawnGates.cs
            // Knight and Soldier
            bullRuns.Clear(); excLakes.Clear(); excTables.Clear(); tideRuns.Clear(); blastRuns.Clear(); windBlows.Clear(); windCues.Clear(); vgWalls.Clear(); vgTosses.Clear(); vgEvents.Clear(); hbEvents.Clear(); rpEvents.Clear(); chalices.Clear(); lanceRains.Clear(); lanceSpears.Clear();
            glassMotes.Clear(); grapples.Clear(); slugs.Clear(); caughtFor.Clear(); podFlights.Clear(); circus.Clear(); orbStrikes.Clear(); tankCrushed.Clear(); safeKits.Clear(); heldCueAt.Clear(); rodCalls.Clear();
            // Ninja
            fangs.Clear(); starFlights.Clear(); starSkips.Clear(); starRide = null; tessenPetals.Clear(); tessenRuns.Clear(); greatFans.Clear(); neRushes.Clear(); neTaunts.Clear(); scmSoaked.Clear(); toriiWas.Clear();
            // Hemomancer
            blastReturns.Clear(); bsHits.Clear(); deadWeights.Clear(); fallings.Clear(); hookings.Clear(); golClots.Clear(); golRips.Clear(); lashRips.Clear(); tbHits.Clear(); ravRam.Clear(); crimsonMaws.Clear(); gulps.Clear(); lampreys.Clear(); goreWinds.Clear(); goreShells.Clear(); redLeaps.Clear();
            pendingBeams.Clear(); VeinFades.Clear(); VeinLines.Clear();
            // Elementalist
            arcBalls.Clear(); boltShocks.Clear(); boltSmalls.Clear(); boltHitAt.Clear(); boulders.Clear(); crushFlings.Clear(); crushHolds.Clear(); flashFires.Clear();
            frostFuses.Clear(); frostStrikes.Clear(); supernovas.Clear(); liveRuns.Clear(); lancesHome.Clear(); phaseRunes.Clear(); spinCd.Clear(); staticSeen.Clear(); staticShockT.Clear();
            cwFirst.Clear(); cwSeenAt.Clear(); cwWiredT.Clear();
            // Arcanist
            arcHits.Clear(); arrayRuns.Clear(); graspRuns.Clear(); grEchoes.Clear(); guardSince.Clear(); prisms.Clear(); prismReady.Clear(); shardHome.Clear(); tethers.Clear();
            // Summoner
            broodPending.Clear(); dogmaBit.Clear(); octoArms.Clear(); rallyLeaps.Clear(); treantActs.Clear(); lockUps.Clear(); chalkBeasts.Clear();
            // boss loot
            coronaCd.Clear(); eyes.Clear(); lateDodges.Clear(); orbSplit.Clear(); pendingJaws.Clear(); salutes.Clear(); swallows.Clear(); totality.Clear(); wailCd.Clear();
            // enemies
            AccretionBands.Clear(); captainLast.Clear(); guardBounces.Clear(); parrierBounces.Clear(); magmaBolts.Clear(); magmaParried.Clear(); marshalHurt.Clear(); pendingClaps.Clear(); pylonArcs.Clear();
            quarryLast.Clear(); quarryVel.Clear(); rubbleLanded.Clear();
            // rooms and players
            cellHolds.Clear(); HoldingCells.Clear(); duelOrbT.Clear(); hostKickUsed.Clear(); shiftPinCd.Clear(); stands.Clear(); wallPushAt.Clear();
            MasteryToasts.Clear(); ShopNotices.Clear();
            if (devTraps.Count > 0)
            {
                devTraps.Clear();  // DevTraps.cs: they were placed on the last run's map
                devTrapVer++;
            }
            // the wave's tallies and the bots' memory
            waveDealt.Clear(); waveKills.Clear(); waveLevel.Clear(); waveTaken.Clear();
            botEnemyVel.Clear(); botLastPos.Clear(); botSeen.Clear();
        }

        /// Your own game's cooldowns and steps that hadn't run out: a new run starts with everything ready.
        void ResetLocalCooldowns()
        {
            strawDollLocalCd = weightLocalCd = esGreatLocalCd = 0f;
            leapT = -1f;
            drawT = -1f;
            System.Array.Clear(hemoAltCd, 0, hemoAltCd.Length);
            ResetBullLocal();  // Bulldoze.cs
            ResetCoverLocal();  // DeployableCover.cs
            decoyHopT = -1f;  // DecoyDummy.cs
            callLocalCd = 0f; callMoveT = -1f;  // CallingAlts.cs
            arcLocalCd = ballLobCd = bearRushLocalCd = bloomLocalCd = boltLocalCd = boneFuseLocalCd = 0f;
            bagLocalCd = bagSeen = bowCd = bumbleLocalCd = censerLocalCd = danceLocalCd = chainWheelLocalCd = liveBotT = dumpLocalCd = fangLocalCd = supernovaLocalCd = 0f;
            boGateLocalCd = boKickLocalCd = boSwitchLocalCd = forkLocalCd = ftLocalTapCd = fumaFlingLocalCd = fumaReelLocalCd = fumaSwitchLocalCd = glLocalCd = golLocalCd = hammerSlamLocalCd = hbHookLocalCd = hbSwitchLocalCd = hbWhirlLocalCd = passataLocalCd = riposteLocalCd = rapierSwitchLocalCd = 0f;
            hamBatLocalCd = hiveLocalCd = hookLocalCd = vaultLocalCd = lanceSwitchT = whaleLocalCd = katanaDashLocalCd = knuckleChainLocalCd = searLocalCd = 0f;
            ffeLocalCd = neLocalCd = nodEbbLocalCd = nodSurgeLocalCd = nodSwitchLocalCd = nunFallLocalCd = nunRotorLocalCd = nunSwitchLocalCd = toriiLocalCd = pourLocalCd = 0f;
            rallyLocalCd = ravLocalCd = rivetLocalCd = ringDanceCdLocal = scatLocalCd = 0f;
            ringDanceLocal = -1f;
            scatterLocalCd = staffAltLocalCd = starSwitchLocalCd = starThrowLocalCd = stormLocalCd = 0f;
            tideLocalCd = twinLocalCd = uprootLocalCd = vgSlamLocalCd = vgSnapLocalCd = vgSwitchLocalCd = wcClapLocalCd = wcDashLocalCd = wcSwitchLocalCd = wfLocalCd = whipLocalCd = lockUpLocalCd = howlLocalCd = wyvLocalCd = 0f;
            twinStepWait = lanceStepWait = stepInWait = dbU = dbBothT = magLocalT = pourT = -1f;  // no step still winding up (TwinBlades.cs, Lance.cs)
        }
    }
}
