using System;
using System.Collections.Generic;

namespace Arena
{
    /// One seat in a Boss Lab fight.
    public class LabSeat
    {
        public Role Role = Role.Dps;
        public Kit Kit = Kit.Soldier;
        public int Weapon, Ability;
        public bool Human;  // you play this seat yourself (BossLab.SetHuman hands it over mid-fight)
    }

    public enum LabOutcome { Running, Won, Lost, TimedOut }

    /// What happened to one player in a lab fight.
    public class LabPlayerStats
    {
        public string Name;
        public float BossDamage, DamageTaken, Healing;
        public int Downs, Abilities;
        public readonly Dictionary<string, float> TakenFrom = new Dictionary<string, float>();
    }

    /// Boss Lab: sets up a boss fight with 1-3 bots (any role, class and weapon) on the real game, gives them
    /// the upgrades a team would have by that wave, and keeps score. The host session is passed in (the
    /// game's own, so it's drawn as usual); the other seats are extra sessions that join it over the local
    /// network, exactly like a friend would, and the lab steps them.
    public class BossLab
    {
        public static readonly int[] BossWaves = { 5, 10, 15, 20, 25, 30, 35, 40, 45, 50 };
        public const float TimeLimit = 300f;

        // Setup
        public int Wave = 5;
        public readonly List<LabSeat> Seats = new List<LabSeat> { new LabSeat { Role = Role.Tank }, new LabSeat { Role = Role.Dps }, new LabSeat { Role = Role.Healer } };
        public int PlayerCount = 2;
        public BotSkill Skill = BotSkill.Good;
        public int Picks = -1;          // upgrade picks each player gets; -1 = typical for the wave
        public bool Legendaries = true; // a legendary and a weapon mod for every boss already beaten
        public int Seed;
        public bool Quick;              // a Quick Play fight (QuickPlay.cs): QuickBoss after wave Wave, with Quick Play's boss health
        public EnemyType QuickBoss = EnemyType.Warden;

        // Live
        public Session Host;
        public readonly List<Session> Clients = new List<Session>();
        public LabOutcome Outcome = LabOutcome.Running;
        public float FightTime;          // seconds since the boss appeared
        public float BossHpFrac = 1f;    // all bosses' health left (0-1)
        public float BossMaxHp;          // the most boss health seen at once (all bosses)
        public string BossName = "";
        public readonly Dictionary<int, LabPlayerStats> Stats = new Dictionary<int, LabPlayerStats>();
        public int PeakBullets;
        public readonly LabRecord Record = new LabRecord();  // samples, spots, hits and downs for the graphs and heatmaps (BossLabRecord.cs)
        public bool BotDebug;  // fill each bot's BotDbg every step (the Unity lab's overlay, BotDebug.cs)
        bool prepared, bossSeen;
        float sampleT;
        readonly Dictionary<int, bool> wasDown = new Dictionary<int, bool>();
        Random rng;

        public EnemyType Boss => Quick ? QuickBoss : BossSchedule.Campaign.BossAt(Wave);

        /// Level-up picks a player typically has when this boss arrives (measured from full runs played by Good bots).
        public static int TypicalPicks(int wave) => Math.Max(0, (int)Math.Round(wave * 1.15f - 1.5f));  // level picks only; legendaries and mods are extra

        public int PicksFor => Picks >= 0 ? Picks : TypicalPicks(Wave);

        /// Starts the fight. host is the session to host it on; it gets the first seat.
        public bool Start(Session host, int port)
        {
            Stop();
            rng = new Random(Seed != 0 ? Seed : Environment.TickCount);
            Host = host;
            Outcome = LabOutcome.Running;
            FightTime = 0f;
            BossHpFrac = 1f;
            BossMaxHp = 0f;
            PeakBullets = 0;
            prepared = bossSeen = false;
            Stats.Clear();
            Record.Clear();
            wasDown.Clear();
            sampleT = 0f;
            host.AutoStart = PlayerCount;
            host.StartWave = -Wave;  // (negative: the boss after that wave, Game.ReadStart)
            var s0 = Seats[0];
            if (Quick)
            {
                var order = new EnemyType[QuickPlay.OrderLength];
                for (int i = 0; i < order.Length; i++)
                    order[i] = QuickBoss;
                QuickPlay.OrderOverride = order;  // (the host's start message plays this boss after every tenth wave)
            }
            if (!host.Host(port, s0.Human ? "You" : "Bot 1", s0.Role, s0.Weapon, s0.Ability, s0.Kit))
                return false;
            host.Mode = Quick ? GameMode.Quick : GameMode.Campaign;
            host.Game.Unrecorded = true;  // lab fights aren't saved or counted in records
            host.Game.ScaleBosses = false;  // the lab compares bosses as they are, not as a strong build would meet them
            host.Game.Bot = !s0.Human;
            host.Game.BotLevel = s0.Human ? BotSkill.Off : Skill;
            host.Game.BotRerolls = false;
            host.Game.DamageEvent = OnDamage;
            host.Game.BotDebugOn = BotDebug;
            for (int i = 1; i < PlayerCount; i++)
            {
                var c = new Session();
                c.Game.Unrecorded = true;
                c.Game.Bot = true;
                c.Game.BotLevel = Skill;
                c.Game.BotRerolls = false;
                c.Game.BotDebugOn = BotDebug;
                var s = Seats[i];
                if (s.Human)
                {
                    c.Game.Bot = false;
                    c.Game.BotLevel = BotSkill.Off;
                }
                c.Join("127.0.0.1", port, "Bot " + (i + 1), s.Role, s.Weapon, s.Ability, s.Kit);
                Clients.Add(c);
            }
            if (PlayerCount == 1)
                host.StartMatch();  // nobody joins a solo fight, so start it straight away
            return true;
        }

        public void Stop()
        {
            foreach (var c in Clients)
                c.Leave("");
            Clients.Clear();
            if (Quick)
                QuickPlay.OrderOverride = null;
            if (Host != null)
            {
                Host.Game.DamageEvent = null;
                Host.Game.BotDebugOn = false;
                Host.Game.Unrecorded = false;
                Host.Game.Bot = false;
                Host.Game.BotLevel = BotSkill.Off;
                Host.AutoStart = 0;
                Host.StartWave = 1;
                Host.Leave("");
            }
            Host = null;
        }

        public bool Active => Host != null;

        /// Every seat's session in seat order: the host first, then the clients as they were made.
        public Session SessionOf(int seat) => seat == 0 ? Host : seat - 1 < Clients.Count ? Clients[seat - 1] : null;
        public int SeatCount => Host == null ? 0 : 1 + Clients.Count;

        /// The seat a player id sits in (-1 when it's nobody's).
        public int SeatOf(int playerId)
        {
            for (int i = 0; i < SeatCount; i++)
                if (SessionOf(i).MyId == playerId)
                    return i;
            return -1;
        }

        /// Is a person playing this seat (its bot off)?
        public bool IsHuman(int seat)
        {
            var s = SessionOf(seat);
            return s != null && !s.Game.Bot;
        }

        /// Hand a seat to you (human) or back to its bot, at any moment of the fight.
        public void SetHuman(int seat, bool human)
        {
            var s = SessionOf(seat);
            if (s == null)
                return;
            s.Game.Bot = !human;
            s.Game.BotLevel = human ? BotSkill.Off : Skill;
            if (seat < Seats.Count)
                Seats[seat].Human = human;
        }

        /// Turn the bots' debug record on or off for every seat (BotDebug.cs).
        public void SetBotDebug(bool on)
        {
            BotDebug = on;
            for (int i = 0; i < SeatCount; i++)
                SessionOf(i).Game.BotDebugOn = on;
        }

        /// One fixed step for every seat but `skip` (the one the caller steps itself, with your input): network, then simulation.
        public void StepOthers(Session skip, float dt)
        {
            for (int i = 0; i < SeatCount; i++)
            {
                var s = SessionOf(i);
                if (s == skip)
                    continue;
                s.Poll();
                s.Game.FixedStep(dt, new PlayerInput());
            }
        }

        /// The per-frame update for every seat but `skip`; only the seat on screen makes sounds.
        public void UpdateOthers(Session skip, float dt)
        {
            for (int i = 0; i < SeatCount; i++)
            {
                var s = SessionOf(i);
                if (s == skip)
                    continue;
                s.Game.Update(dt);
                s.Game.Sounds.Clear();
                s.Game.MasteryToasts.Clear();
            }
        }

        /// Network and simulation for the bot seats (the host is stepped by whoever owns it).
        public void StepClients(float dt)
        {
            foreach (var c in Clients)
            {
                c.Poll();
                c.Game.FixedStep(dt, new PlayerInput());
            }
        }

        public void UpdateClients(float dt)
        {
            foreach (var c in Clients)
                c.Game.Update(dt);
        }

        /// Call once per fixed step after the host has stepped: hands out upgrades and keeps score.
        public void Watch(float dt)
        {
            if (Host == null)
                return;
            var g = Host.Game;
            if (!g.Running)
                return;
            if (!prepared && g.Players.Count >= PlayerCount)
            {
                prepared = true;
                foreach (var p in g.Players.Values)
                {
                    Equip(g, p);
                    Stats[p.Id] = new LabPlayerStats { Name = p.Name + " (" + Defs.KitName(p.Kit) + " " + p.Def.Name + ", " + p.Weapon.Name + ")" };
                }
            }
            if (Outcome != LabOutcome.Running)
                return;

            float hp = 0f, max = 0f;
            foreach (var e in g.Enemies.Values)
                if (e.Def.IsBoss)
                {
                    hp += Math.Max(0f, e.Hp);
                    max += e.MaxHp;
                    if (!bossSeen)
                        BossName = e.Def.Name.StartsWith("Reaper") ? "Twin Reapers" : e.Def.Name;
                    bossSeen = true;
                }
            if (bossSeen)
            {
                FightTime += dt;
                if (max > 0f)
                    BossHpFrac = hp / max;
                BossMaxHp = Math.Max(BossMaxHp, max);
                int shots = 0;
                foreach (var b in g.Bullets.Values)
                    if (Defs.IsEnemyShot(b.Kind))
                        shots++;
                PeakBullets = Math.Max(PeakBullets, shots);
            }
            foreach (var p in g.Players.Values)
            {
                LabPlayerStats st;
                if (!Stats.TryGetValue(p.Id, out st))
                    continue;
                st.BossDamage = p.Run.BossDamage;
                st.DamageTaken = p.Run.DamageTaken;
                st.Healing = p.Run.HealingDone;
                st.Downs = p.Run.Downs;
                st.Abilities = p.Run.AbilitiesUsed;
            }
            if (bossSeen)
                RecordStep(g, dt);

            if (g.State == MatchState.GameOver)
                Outcome = LabOutcome.Lost;
            else if (bossSeen && (max == 0f || g.State == MatchState.Intermission || g.State == MatchState.Victory))
            {
                Outcome = LabOutcome.Won;
                BossHpFrac = 0f;
            }
            else if (FightTime > TimeLimit)
                Outcome = LabOutcome.TimedOut;
        }

        void OnDamage(Player p, float amount, string source)
        {
            LabPlayerStats st;
            if (!Stats.TryGetValue(p.Id, out st) || Outcome != LabOutcome.Running)
                return;
            float had;
            st.TakenFrom.TryGetValue(source, out had);
            st.TakenFrom[source] = had + amount;
            if (bossSeen && amount > 0f)
                Record.Hits.Add(new LabMark { Seat = SeatOf(p.Id), Pos = p.Pos, T = FightTime, Amount = amount, Source = source });
        }

        /// Samples for the graphs every LabRecord.Every seconds, and the spots and downs for the heatmaps.
        void RecordStep(Game g, float dt)
        {
            foreach (var p in g.Players.Values)
            {
                bool was;
                wasDown.TryGetValue(p.Id, out was);
                if (p.Downed && !was)
                    Record.Downs.Add(new LabMark { Seat = SeatOf(p.Id), Pos = p.Pos, T = FightTime, Amount = 1f, Source = "down" });
                wasDown[p.Id] = p.Downed;
            }
            sampleT -= dt;
            if (sampleT > 0f)
                return;
            sampleT += LabRecord.Every;
            int n = SeatCount;
            var smp = new LabSample { T = FightTime, BossHp = BossHpFrac, Hp = new float[n], Dmg = new float[n], Danger = new float[n] };
            for (int i = 0; i < n; i++)
            {
                var s = SessionOf(i);
                Player p;
                if (!g.Players.TryGetValue(s.MyId, out p))
                    continue;
                smp.Hp[i] = p.Downed ? 0f : Math.Max(0f, p.Hp) / Math.Max(1f, p.MaxHp);
                smp.Dmg[i] = p.Run.BossDamage;
                smp.Danger[i] = s.Game.Bot ? s.Game.BotDanger : 0f;
                if (!p.Downed)
                    Record.Spots.Add(new LabMark { Seat = i, Pos = p.Pos, T = FightTime, Amount = 1f });
            }
            Record.Samples.Add(smp);
        }

        /// The upgrades, legendaries, weapon mods and ability mastery a player would have by this wave.
        void Equip(Game g, Player p)
        {
            for (int i = 0; i < PicksFor; i++)
            {
                var offer = KeepsWeapon(Upgrades.RollOffer(rng, g.OfferFor(p), 1 + i));
                if (offer.Length > 0)
                    g.GrantUpgrade(p.Id, offer[rng.Next(offer.Length)]);
            }
            if (Legendaries)
                for (int w = Quick ? QuickPlay.Length : 5; w < Wave; w += Quick ? QuickPlay.Length : 5)  // (Quick Play: a boss every tenth wave)
                {
                    g.GrantUpgrade(p.Id, Upgrades.LegendaryOffer(rng, BossSchedule.Campaign.BossAt(w), g.OfferFor(p))[rng.Next(3)]);
                    var mods = Upgrades.ModOffer(g.OfferFor(p), Offers.ArmsDealer);  // (as if bought at the Arms Dealer)
                    if (mods != null)
                        g.GrantUpgrade(p.Id, mods[rng.Next(mods.Length)]);
                }
            float xp = Math.Min(Game.MasteryXpFor[Game.MasteryMax - 1], Wave * 33f);
            foreach (var s in p.Slots)
                if (s.Id != AbilityId.None)
                    g.GainMastery(p, s.Id, xp);
            g.DevHeal(p.Id);
        }

        /// The offer's cards that leave the seat's weapon in hand: no Calling that replaces it (the Railspike) or adds a
        /// second one the bot swaps to (the Rocket Pod), so a fight is played with the weapon picked in the setup.
        static int[] KeepsWeapon(int[] offer)
        {
            var keep = new List<int>();
            if (offer != null)
                foreach (int id in offer)
                {
                    var way = Game.WayOf(Upgrades.All[id].Calling);
                    if (way != Game.CallingWay.Replace && way != Game.CallingWay.SecondSlot)
                        keep.Add(id);
                }
            return keep.ToArray();
        }

        public float TeamBossDps => FightTime > 0f ? SumBossDamage() / FightTime : 0f;

        float SumBossDamage()
        {
            float d = 0f;
            foreach (var s in Stats.Values)
                d += s.BossDamage;
            return d;
        }
    }
}
