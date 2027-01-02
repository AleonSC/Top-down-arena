using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    // A match's start (host and guests) and its end, and a player leaving.
    public partial class Game
    {
        // --- Lifecycle ---------------------------------------------------------

        public void HostStart()
        {
            var w = Proto.Begin(Msg.Start);
            w.Write(session.StartWave);
            // Quick Play (QuickPlay.cs): its boss order, drawn here so every machine plays the same bosses.
            bool quick = session.QuickMode && session.LobbyHunt == null && ResumeFrom == null && !HangoutStart && DrillStart < 0;
            w.Write(quick);
            if (quick)
            {
                var order = QuickPlay.OrderOverride ?? QuickPlay.MakeOrder(sideRng, Profile == null || Profile.QuickPlays == 0);
                w.Write((byte)order.Length);
                foreach (var b in order)
                    w.Write((byte)b);
            }
            if (ResumeFrom == null)
                RetryAway.Clear();
            w.Write((byte)(session.Lobby.Count + RetryAway.Count));
            foreach (var e in session.Lobby.Values)
                WriteStartPlayer(w, e);
            foreach (var e in RetryAway)
                WriteStartPlayer(w, e);  // (they start away: below)
            w.Write(ResumeFrom != null);  // continuing a saved run (RunSaves.cs)
            w.Write(ResumeFrom != null ? ResumeFrom.LongRun : LongRunDefault && !quick && !HangoutStart && DrillStart < 0 && !CellEdStart);  // a 100-wave Campaign (Hunts.cs); a saved run keeps its length
            WriteSurvivalStart(w, quick || HangoutStart || DrillStart >= 0);  // Survival mode: the flag and its seed (SurvivalGame.cs)
            w.Write(HangoutStart);  // the Hangout (HangoutGame.cs)
            w.Write((sbyte)DrillStart);  // a Training drill (DrillGame.cs)
            w.Write(CellEdStart);  // the Cell Editor mode (CellEditorMode.cs)
            var msg = Proto.End(w);
            session.Broadcast(msg);
            var r = new BinaryReader(new MemoryStream(msg));
            r.ReadByte();
            ReadStart(r);
            if (ResumeFrom != null)
                ApplyResume(ResumeFrom);
            foreach (var e in RetryAway)
            {
                Player p;
                if (Players.TryGetValue(e.Id, out p))
                {
                    Away[e.Id] = p;  // their seat waits for them, as before the wipe (Rejoin.cs)
                    Players.Remove(e.Id);
                }
            }
            RetryAway.Clear();
            PickOpeningLayout();  // the first wave's floor plan now, so it's up through the launch (LayoutRules.cs)
            DealStartPicks();  // the starting piece pick, before the opening GET READY (Hand.cs)
            ResumeFrom = null;
            ResumeSeats.Clear();
        }

        /// One player's loadout in `Msg.Start` (and `Msg.PracticePlayer`, HangoutGame.cs): id, name, class, weapon, abilities, ultimate,
        /// perks and Vowguard chains.
        void WriteStartPlayer(BinaryWriter w, LobbyEntry e)
        {
            w.Write(e.Id);
            w.Write(e.Name);
            w.Write((byte)e.Role);
            w.Write((byte)e.Kit);
            w.Write(e.Weapon);
            w.Write(e.Ability);
            w.Write(e.Wild);
            w.Write(e.Ult);
            var perks = PerksFor(e);
            w.Write((byte)perks.Length);
            foreach (var id in perks)
                w.Write((byte)id);
            Session.WriteVgChain(w, e.Chain);  // their Vowguard chains (Vowguard.cs)
        }

        /// Reads WriteStartPlayer's record into a fresh player at full health, its stats and perks worked out (not yet placed).
        Player ReadStartPlayer(BinaryReader r)
        {
            int id = r.ReadInt32();
            string name = r.ReadString();
            var role = (Role)r.ReadByte();
            var kit = (Kit)r.ReadByte();
            int weapon = r.ReadByte();
            int ability = r.ReadByte();
            int wild = r.ReadByte();  // a Wildcard ability (Defs.WildSecond)
            int ult = r.ReadByte();   // the Ultimate row's key (LobbyEntry.Ult)
            var perkBytes = new List<byte>();
            for (int pn = r.ReadByte(); pn > 0; pn--)
                perkBytes.Add(r.ReadByte());
            var chain = Session.ReadVgChain(r);
            var def = Defs.Get(role);
            var p = new Player { Id = id, Role = role, Def = def, Name = name, Hp = def.Hp, MaxHp = def.Hp, Aim = -MathX.Pi / 2f, ScatShells = ScatShellMax };
            p.Kit = kit;
            p.VgChain = chain;
            p.Weapon = Defs.Weapon(role, kit, weapon < Defs.WeaponLimit(role, kit) ? weapon : 0);
            p.FirstAbility = Upgrades.FirstAbility(role, kit, ability);
            p.UltPick = (byte)Upgrades.ClampUlt(role, kit, ult);
            if (role == Role.Wildcard)
            {
                p.WildKit = Upgrades.UltKitOf(role, kit, p.UltPick);  // the class its Ultimate pick is from
                p.WildcardAbility = Upgrades.FirstAbility(role, kit, Defs.WildSecond(wild));
                p.CardAbilities[0] = p.WildcardAbility;  // on the 2nd ability key
            }
            p.BaseHp = def.Hp * Defs.KitHpMult(kit);
            p.MaxHp = p.Hp = p.BaseHp;
            Recalc(p);
            GivePerks(p, Perks.Sanitize(perkBytes));
            return p;
        }

        /// Runs started in this game, on this screen: PLAY AGAIN and a retry use the same Game, its ids from 1 again, so what the views remember by id must go (Juice.cs).
        public int RunsStarted;

        void ReadStart(BinaryReader r)
        {
            ClearForStart();
            RunsStarted++;
            int startWave = r.ReadInt32();
            Quick = r.ReadBoolean();
            QuickOrder = null;
            QuickBossesBeaten = 0;
            if (Quick)
            {
                var order = new EnemyType[r.ReadByte()];
                for (int i = 0; i < order.Length; i++)
                    order[i] = (EnemyType)r.ReadByte();
                QuickOrder = order.Length > 0 ? order : new[] { EnemyType.Warden };
            }
            int n = r.ReadByte();
            var entries = new List<Player>();
            for (int i = 0; i < n; i++)
            {
                var p = ReadStartPlayer(r);
                p.Pos = new V2(Width / 2f + (i - (n - 1) / 2f) * 90f, Height / 2f + 140f);
                p.Disp = p.Pos;
                if (Has(RunMod.Lucky))
                    p.Rerolls += Modifiers.LuckyRerolls;
                entries.Add(p);
                Players[p.Id] = p;
                lastDowned[p.Id] = false;
                lastLevel[p.Id] = p.Level;
            }
            bool resumed = r.ReadBoolean();
            LongRun = r.ReadBoolean();  // a 100-wave Campaign (Hunts.cs)
            ReadSurvivalStart(r);  // SurvivalGame.cs
            HangoutRead(r.ReadBoolean());  // HangoutGame.cs
            DrillRead(r.ReadSByte());  // DrillGame.cs
            CellEdRead(r.ReadBoolean());  // CellEditorMode.cs: its map, built here on every machine
            // Head Start, once the mode is known (after the Hangout, drill and Survival flags: no Head Start in Practice or a drill)
            if (Has(RunMod.HeadStart) && ModeRules.Extras && !CellEdOn && !(IsHost && ResumeFrom != null))
                foreach (var p in entries)
                {
                    // the picks of the first levels, and a legendary from the first boss's pool
                    p.Level = Modifiers.HeadStartLevel;
                    lastLevel[p.Id] = p.Level;
                    if (IsHost)
                    {
                        p.PendingPicks += Modifiers.HeadStartLevel - 1;
                        var first = BossAt(Bosses.FirstBossWave);
                        p.LegendaryQueue.Add(IsReaper(first) ? EnemyType.ReaperOfDusk : first);
                        NextOffer(p);
                    }
                }
            foreach (var p in entries)
                p.Vectors = ExpandingOn ? VectorStart : 0;  // the one currency (Docs/OneCurrency.md): the Expanding arena starts you with some to build with, elsewhere kills earn it (a continued run's own: RunSaves.cs)
            if (resumed && !IsHost)
                foreach (var p in entries)
                    p.Level = 1;  // a continued run: the host sends everyone's levels and picks next (Head Start doesn't apply again)
            if (startWave < 0)
            {
                Wave = -startWave;  // a negative start is the boss after that wave (the Boss Lab, Hunts.cs)
                BossSlot = false;
                startWave = Wave;
            }
            else
            {
                Wave = Math.Max(0, startWave - 1);
                BossSlot = IsBossWave(Wave);  // starting after a boss: its wave is done (a saved run says so itself: ApplyResume)
            }
            if (HangoutOn || DrillOn || CellEdOn)
            {
                Wave = 1;  // (no wave counts in the Hangout or a drill)
                BossSlot = false;
            }
            retrying = false;  // (Stop above has let the retried run go without recording it: Checkpoints.cs)
            LivesUsed = 0;  // (a continued run gets its own back: ApplyResume)
            CoresFound = coreCarriersSpawned = 0;  // (CoreDrops.cs; a continued run gets its own back: ApplyResume)
            RetryReady = false;
            Leg = Wave > 0 ? 1 : 0;  // starting after a wave: it's done, both legs (a saved run says where it was: ApplyResume)
            State = MatchState.Intermission;
            lastState = State;
            StateTimer = StartDelay;
            openingBreak = true;  // (Waves.cs)
            openingHeld = false;
            Running = true;
            lastMyHp = Me != null ? Me.Hp : 0f;
            if (!HangoutOn)
                session.Screen = AppScreen.Game;  // (Practice plays inside the lobby's window: the screen stays the lobby, HangoutGame.cs)
            BeginRunRecord(resumed);  // RunSaves.cs
            Tutorial.Begin(this);  // a profile's first Quick Play: the guided prompts (Tutorial.cs)
            DoLog("game started with " + Players.Count + " player(s)");
        }

        /// A new run starts on a clean slate: the last one ended, its map, paths and rooms gone (suite `restart` checks it).
        void ClearForStart()
        {
            Stop();
            ResetPaths();
            ResetHuntMap();  // HuntMapGame.cs
            ResetExpansion();  // ExpansionGame.cs
            ResetRoom();  // Challenges.cs
        }

        /// Ends the run; `how` is what its recording says happened ("left", or "quit" when the game is closed).
        public void Stop(string how = "left")
        {
            if (Running)
                LogQuitRun();  // RunSaves.cs: the run you walk away from still shows in Recent runs (not while a retry is on offer or starting: the run isn't over)
            SettleRetry(how);  // a retry left untaken ends the run for good (Checkpoints.cs)
            if (Running)
                SaveRun();  // between waves: keep the run to continue later (RunSaves.cs)
            Running = false;
            HangoutOn = false;  // HangoutGame.cs
            CellEdOn = false;  // CellEditorMode.cs
            Drill = -1;  // DrillGame.cs
            DrillRunners.Clear();
            State = MatchState.Idle;
            botRerolledAt = -1;
            HuntedId = 0;
            Wave = 0;
            Leg = 0;
            Score = 0;
            WaveReport = null;  // (WaveReady.cs)
            Remaining = 0;
            Players.Clear();
            Away.Clear();  // (Rejoin.cs)
            ForgetSnapAcks(-1);
            Enemies.Clear();
            Bullets.Clear();
            ClearRedVolleys();  // (RedVolley.cs)
            Minions.Clear();
            Orbs.Clear();
            Coins.Clear();
            ForgetSentCoins();  // (Coins.cs: the next snapshot sends the full list)
            Gadgets.Clear();
            DevSpawners.Clear();
            Zones.Clear();
            Effects.Clear();
            FsgRuns.Clear();  // FiveShadowGong.cs
            PppRuns.Clear();  // PressurePointPress.cs
            Sounds.Clear();
            ResetMeleeSounds();  // MeleeSounds.cs
            spawnQueue.Clear();
            squadQueue.Clear();
            DevFreeze = false;  // (DevTools.cs)
            ClearRisers();
            pendingSpawns.Clear();
            pendingRemoved.Clear();
            lastDowned.Clear();
            lastLevel.Clear();
            nextBulletId = 1;
            nextEnemyId = 1;
            nextMinionId = 1;
            nextOrbId = 1;
            nextCoinId = 1;
            nextGadgetId = 1;
            nextZoneId = 1;
            ResetBossState();
            ResetVariety(true);
            DashT = 0f;
            SprintT = 0f;
            Paused = false;
            PausedBy = 0;
            Endless = false;
            RunTime = 0f;
            RunStatsReady = false;
            Hazards.Clear();
            Cages.Clear();
            ResetProps();  // Props.cs
            ResetLayout();  // LayoutRules.cs
            ResetRunLists();  // RunReset.cs
            awaitingPick = false;
            rerollsAtRequest = -1;
            tick = 0;
        }

        public void OnPeerLeft(int id)
        {
            HoldSeat(id);  // mid-run: their character waits for them to join again (Rejoin.cs)
            ForgetSnapAcks(id);
            if (Paused && PausedBy == id)
                SetPaused(id, false);  // (whoever paused is gone: nobody else could see why it's stopped)
            Players.Remove(id);
            if (MapVotes.Remove(id) | MapLocked.Remove(id))
                BroadcastHuntMap();  // a hunt-map vote from someone who left no longer counts (HuntMapGame.cs)
        }
    }
}
