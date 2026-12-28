using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;

namespace Arena
{
    public enum Msg : byte
    {
        // client -> host
        Hello = 1, Input, Ability, RoleRequest,
        // host -> clients
        Welcome, Lobby, Start, Spawn, Remove, ClearEnemyBullets, Fx, Snapshot, ToLobby,
        Pick, Upgrades, Reroll, WeaponRequest, AbilityRequest, KitRequest, Pause, BulletSync, RunStats, Steer, ReadyRequest, Ping, Pong,
        DevStats, SetKey, Sound,
        PathOffer, PathChosen, PathPatch,  // divergent paths: the two on offer; the one the host took (Paths.cs)
        Teleport,  // host -> all: a player is moved (the Ninja's Substitution); only that player's own game applies it
        Shop, ShopGift,  // the Bazaar: a player's shop action (client -> host); gold given to a teammate (host -> all) (Shop.cs)
        WeaponDash,  // client -> host: a weapon moved its player (the Bo Staff's vault, the Kusarigama's whirl; Ninja.cs)
        ReverseEnemyBullets,  // host -> all: the Singularity's white hole turns every enemy bullet round (Singularity.cs)
        Record,      // host -> all: a boss beaten, the run ended, or a resumed run's state, for each player's profile (RunSaves.cs)
        SeatRequest, // client -> host: the saved seat this player wants when continuing a run (Session.cs)
        CooldownCut, // host -> all: take a share off one player's ability cooldown (a caught Scythe Throw; a share of 1 fills it: Chakra Reserves); only that player's own game applies it (ReaperLoot.cs)
        RunStatsLive, // host -> all: the run's tallies so far, about once a second (RunStats.cs; the Run stats screen)
        Knock,       // host -> all: a player is knocked back (a Riot Shield's bash); only that player's own game moves them (WardenFaction.cs)
        Loot,         // client -> host: take or discard the chest item you're standing on (Props.cs)
        Recall,       // host -> all: everyone's beamed out (the Game screen's Recall.cs), then ToLobby follows
        Cosmetics,    // client -> host: this player's rank and equipped frame, for the lobby (Rank.cs; the host answers with a Lobby)
        LobbyMove,    // client -> host: where this player's character stands in the lobby's Hangout room (LobbyAvatars.cs)
        LobbyPos,     // host -> all: where everyone's character stands in the Hangout room
        Emote,        // client -> host: the emote number to play; host -> all: (player id, emote number) to show over that player (Session.cs, Game/EmoteLooks.cs)
        Chat,         // client -> host: a line of text; host -> all: (player id, name, text) to add to everyone's chat box (Session.cs, Game/ChatBox.cs)
        PingMark,     // client -> host: ping kind and arena position; host -> all: (owner id, kind, position, target enemy id or -1) to show (Pings.cs, Game/PingLooks.cs)
        WaveReady,    // client -> host: (kind 0 Ready / 1 Auto-ready, on or off); host -> all: everyone's ready and auto-ready flags (WaveReady.cs)
        WaveSummary,  // host -> all: how the wave just cleared went: clear time, score, each player's kills, damage, damage taken and awards (WaveReady.cs)
        LobbyFire,    // client -> host: this player fired in the Hangout, aimed at this angle (LobbyCombat.cs)
        LobbyShot,    // host -> all: (owner id, position, angle) of a shot fired in the Hangout, for everyone to draw (LobbyCombat.cs)
        LobbyAbility, // client -> host: cast your Hangout ability (a dash, barrier or burst heal by role) toward this angle; host -> all: (owner id, kind, position, angle) to show and apply (LobbyCombat.cs)
        Dodge,        // client -> host: this player dodged from this spot; the host gives them a moment of invulnerability (Dodge.cs)
        WildcardRequest, // client -> host: a Wildcard's whole loadout at once: weapon, 1st ability, Wildcard ability and its key (Session.SetWildcard)
        Carry,        // host -> all: (player id, where to, seconds, kind) a Knight ability carries a player (the Gauntlet's charge, Bladed Dive's rush); only that player's own game moves them
        UltRequest,   // client -> host: the key picked on the lobby's Ultimate row (Session.SetUlt; LobbyEntry.Ult)
        NetPings,     // host -> all: every player's round trip to the host, once a second, for the lag chart (LagNet.cs, Game/LagChartUi.cs)
        ExpandState,  // host -> all: the Expanding arena's rooms bought, the offer on the table and the votes so far (ExpansionGame.cs)
        ExpandApply,  // client -> host: spend this room kit (index) on this bought room (index) (Docs/RoomModifiers.md, ExpansionGame.cs)
        ExpandLink,   // client -> host: a portal pair this player proposes (ax, ay, bx, by) (Docs/RoomBuilding2.md step 2, ExpansionGame.cs)
        ExpandGate,   // client -> host: a shutter gate this player proposes on the door at (x, y) (Docs/RoomBuilding2.md step 3, Gates.cs)
        GateUse,      // client -> host: shut this gate (index) (Gates.cs)
        GateState,    // host -> all: a gate's clocks: index, seconds shut, seconds of cooldown (Gates.cs)
        PlaceBuild,   // client -> host: put a trap from this player's stash on the map (kind, x, y) (Market.cs)
        Gadget,       // client -> host: (0 switch your gadget on or off / 1 throw it, where to / 2 take the gadget in bag slot at.X into your hand) (Gadgets.cs)
        HuntMapState, // host -> all: the hunt map: its seed, the nodes cleared, the one being fought, and the vote on the next so far (HuntMapGame.cs)
        HuntMapVote,  // client -> host: this player's vote on the next node (its index in the row, -1 for none) and whether they have locked it in (HuntMapGame.cs)
        StarThrow,    // client -> host: the Shuriken's Great Star thrown along a drawn route (a byte count, then the points); host -> all: (bullet id, owner, count, points) to fly it along (GreatStar.cs)
        MysteryDoor,  // client -> host: open or save the sealed door at (x, y) (x, y, save) (Docs/MysteryDoors.md, MysteryDoors.cs)
        KeepsakeVote, // client -> host: the room this player wants kept through the map reset (short: its first box) (Docs/MapReset.md, MapReset.cs)
        BuilderBuy,   // client -> host: buy the shop room's piece card at this offer index (byte) (Docs/RoomCards.md, BuilderShop.cs)
        PieceShape,    // client -> host: place a piece (piece, orientation, x, y of its cell box's corner) (Docs/GridPieces.md, PieceShapes.cs)
        MysteryBuy,   // client -> host: open or save the sealed door at (x, y) from the build map, wherever you stand, in a build round (x, y, save) (MysteryDoors.cs)
        FogCells,     // host -> all: the explored cells of every unseen room, a few times a second while someone explores (RoomFog.cs)
        ExpandUnlink, // client -> host: dismantle the portal pair with an end at this wall spot (x, y shorts) in a build round; its teleporter goes back to their stash (ExpansionGame.cs)
        TrapHit,      // host -> all: a room turret was hit: its x, y (shorts) and its health left (byte, 0-255 of full); drawn as a bar over it (RoomTraps.cs)
        PitFall,      // client -> host: you fell into a pit at (x, y) and climbed out at (x, y) (floats); the host takes the health (Pits.cs)
        DevTraps,     // host -> all: the Dev Kit's hand-placed traps, the whole list (count byte; each: kind byte, x, y, half width, half height floats) (DevTraps.cs)
        Graze,        // host -> all: (player id, where the shot passed) an enemy shot skimmed past a player: everyone draws the streak, that player's own game takes the ultimate's share off (Graze.cs)
        HangoutOpen,  // client -> host: open the Hangout (the hidden mode that sits in the between-waves state; HangoutGame.cs). The host answers with a Start whose Hangout flag is set
        HangoutSpawner,   // client -> host: a press on a Hangout spawner (byte index, sbyte 0 on/off, +1/-1 its enemy; HangoutSpawners.cs)
        HangoutSpawners,  // host -> all: every Hangout spawner (count byte; each: enemy index byte, on bool)
        PracticePlayer,   // host -> all: one player's loadout changed in the lobby while Practice is up: their Start record (Game.WriteStartPlayer); their character is swapped in place (HangoutGame.cs)
        DrillKick,    // client -> host: your own game saw you wall-kick (Dodge.cs WallKick), for the Wall Kick drill (DrillGame.cs)
        HorseBoard,   // client -> host: Interact by or in a Trojan Horse (bool: true climb in, false drop out; TrojanHorse.cs)
        BallistaMount, // client -> host: Interact by a Ballista: get on it, or off the one you ride (Ballista.cs)
        CallingSwap,  // client -> host: Swap weapon with a second-slot Soldier Calling (no body; SoldierCallings.cs)
        VeinRush,     // client -> host: Vein Rush's pool (byte op: 0 opened, 1 closed for free, 2 pour: slot byte, count byte, the points; 3 the vein so far: count byte, the points); host -> all: (owner int, count byte, the points) the vein a player is drawing (VeinRush.cs)
        SlotSet,      // host -> all: one player's ability slot as the host has it (player int, slot byte, charges byte, timer float), for a cooldown changed on the host only (a Force Pact refund, a banner's cooldown from its lift, an underpaid blood cost); only that player's own game applies it (ReaperLoot.cs)
        Goodbye,      // host -> all: the host is closing the game on purpose (string reason), so a client says so instead of "lost the connection"
        Rejoin,       // host -> one client: you're back in the run you dropped out of: the whole match (int length, then RunSnapshot.Capture's bytes; Rejoin.cs)
        DownedBy,     // host -> all: what downed a player (player int, string cause: the damage source, e.g. "Storm Herald (aimed)"), for the DOWNED band (Combat.cs DownIfDead, Game/DownedLooks.cs)
        TrapAmmo,     // host -> all: a room turret fired: its x, y (shorts) and the shots it has fired (byte; RoomTraps.TurretAmmo is all it has) (RoomTraps.cs)
        FloorCrumble, // host -> all: a crumbling floor was stepped on: its index in World.Floors (ushort) and the traps' clock it began at (float) (MovingFloors.cs)
        WireState,    // host -> all: the powered wires (ushort count, then each an int, Wiring.WorldChannel), then the levers (ushort count, eight a byte), on a change and once a second while any is (Wiring.cs)
        LeverPull,    // client -> host: Interact by a lever: its index in World.Levers (ushort) (Wiring.cs)
        BuildEdit,    // both ways, the Cell Editor mode: an edited thing (int player, byte BuildDomain, string name, string line; empty: taken away; int the guest's edit number); the host applies a guest's and sends it on, back to the sender too (BuildSync.cs)
        BuildUndo,    // client -> host, the Cell Editor mode: TEAM UNDO (false) or TEAM REDO (true): the last edit by anyone taken back or made again (BuildSync.cs)
        BuildCursor,  // client -> host: where your pointer is and what you edit (short x, y, byte state, string what); host -> all: everyone's (byte count, then int player and the same) (BuildCursors.cs)
        BuildAsk,     // client -> host, the Cell Editor mode: send me every thing as you have it (no payload) (BuildSync.cs)
        BuildAll,     // host -> one client: every thing (byte kinds, then per kind ushort count and each string name, string line) (BuildSync.cs)
        RelicTake,    // client -> host: Interact at a relic pedestal takes its relic (ushort node index) (Relics.cs)
        ScrapCard,    // client -> host: scrap the card in this hand slot for vectors, in a build round (byte slot, ushort the card's code) (RoomCards.cs)
        RoomGuards,   // host -> all: how many guards a buff or loot room has left (ushort room, byte count) (BuffRooms.cs)

        // Hello and Reject keep fixed values so every version can understand them, whatever else changes.
        Reject = 200,
    }

    public static class Proto
    {
        /// A message's writer, its type written (from a pool: NetWriter.cs). End it with End, and don't write to it after.
        public static BinaryWriter Begin(Msg m)
        {
            var w = NetWriter.Rent();
            w.Write((byte)m);
            return w;
        }

        /// The message's bytes; the writer goes back to the pool.
        public static byte[] End(BinaryWriter w) => NetWriter.Finish(w);

        public static void Write(this BinaryWriter w, V2 v) { w.Write(v.X); w.Write(v.Y); }
        public static V2 ReadV2(this BinaryReader r) => new V2(r.ReadSingle(), r.ReadSingle());

        public static void Write(this BinaryWriter w, Rgba c) { w.Write(c.R); w.Write(c.G); w.Write(c.B); w.Write(c.A); }
        public static Rgba ReadRgba(this BinaryReader r) => new Rgba(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }

    public class LobbyEntry
    {
        public int Id;
        public string Name;
        public Role Role;
        public Kit Kit;       // Soldier, Elementalist or Summoner
        public byte Weapon;   // index into Defs.Weapon(Role, Kit, i)
        public byte Ability;  // index into Upgrades.FirstAbility(Role, Kit, i)
        public byte Wild;     // Wildcard only: its Wildcard ability, on the 2nd ability key (Defs.MakeWild)
        public byte Ult;      // the key picked on the Ultimate row: 0 the role and class's default ultimate, 1-3 another (Upgrades.Ultimate(role, kit, Ult)); a Wildcard's is always 0
        public Kit UltKit => Upgrades.UltKitOf(Role, Kit, Ult);  // whose ultimate you get (a Wildcard: the class in its Ult pick)
        public AbilityId UltId => Upgrades.Ultimate(Role, UltKit, Ult);  // the ultimate they will have on F
        public bool Ready;    // clicked Ready in the lobby; the run only starts once everyone has
        public int Seat = -1; // continuing a saved run: which of its seats this player takes (Session.Resume)
        public int Rank = 1;  // the player's account rank (Rank.cs), cosmetic and client-reported (the host clamps it)
        public byte Frame;    // their equipped frame: 0 none, else Rank.FrameIndex
        public byte Trail;    // their equipped trail: 0 none, else Rank.TrailIndex (drawn behind them in the run)
        public byte XpPct;    // their XP towards the next rank, 0-100 (the inspect card, Game/PlayerInspect.cs)
        public short BestWave;
        public int Kills, BossKills;  // public records shown on the inspect card (client-reported, cosmetic)
        public byte NameFx;   // their equipped name effect: 0 none, else Rank.NameFxIndex (how their name is drawn, Game/NameEffects.cs)
        public byte[] Skins = Expertise.NoSkins;  // their weapon skins: pairs of (weapon, skin index), Expertise.Pack (everyone draws and hears them)
        public byte[] Chain = VowguardMotion.DefaultPack;  // their Vowguard chains (VowguardMotion.Pack; the lobby's chain editor, Game/VowguardUi.cs)
        public byte CardBg;   // their equipped card background: 0 none, else Rank.CardBgIndex (the fill of their party card)
        public PerkId[] PerkIds = Perks.Empty;      // the perks they will bring (Perks.cs): what they picked, or on a continued run what their seat was saved with
        public PerkId[] ChosenPerks = Perks.Empty;  // host: what they picked (sanitised); PerkIds follows it unless a saved run overrides
    }

    public enum AppScreen { Menu, Lobby, Game }

    /// Connection and lobby handling. The match itself lives in Game.
    public partial class Session
    {
        public const int DefaultPort = 7777;

        /// Bump this whenever the layout of the messages the two games send each other changes (a field read or written).
        /// Players on different versions can't play together; the host turns them away with a message. New ids and cards
        /// need no bump: `IdsHash` tells two builds with different ones apart by itself.
        public const int ProtocolVersion = 640;  // history: Docs/ProtocolHistory.md

        static int idsHash;

        /// A fingerprint of every id list (each enum's names and numbers) and of the upgrade cards in order, worked out at
        /// start-up and sent with Hello beside ProtocolVersion. Ids are kept in name order (Tools/Ids/ids.py), so adding one
        /// renumbers the others: this catches two builds whose ids or cards differ without anyone bumping a number.
        public static int IdsHash
        {
            get
            {
                if (idsHash != 0)
                    return idsHash;
                uint h = 2166136261;
                Action<string> mix = text =>
                {
                    foreach (char c in text)
                        h = (h ^ c) * 16777619;
                    h = (h ^ '|') * 16777619;
                };
                var enums = new List<Type>();
                foreach (var t in typeof(Session).Assembly.GetTypes())
                    if (t.IsEnum && t.Namespace == "Arena")
                        enums.Add(t);
                enums.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
                foreach (var t in enums)
                {
                    mix(t.FullName);
                    foreach (var v in Enum.GetValues(t))
                        mix(Enum.GetName(t, v) + "=" + Convert.ToInt64(v));
                }
                foreach (var u in Upgrades.All)
                    mix(u.Name);
                for (int i = 0; i < BossArenas.All.Length; i++)
                    mix(BossArenaEdits.CodeLine(i));  // (the boss arenas as the code has them: two builds with different ones tell apart)
                idsHash = (int)(h | 1);  // (never 0: 0 means not worked out yet)
                return idsHash;
            }
        }

        public static string VersionText => "Version " + ProtocolVersion + "." + (IdsHash & 0xffff).ToString("x4");

        const double WelcomeTimeout = 6.0;  // seconds to wait for the host to answer our hello
        public const int MaxPlayers = 3;

        public NetPeer Net { get; private set; }
        public bool IsHost => Net != null && Net.IsHost;
        public bool Connecting { get; private set; }
        public int MyId = 1;
        public AppScreen Screen = AppScreen.Menu;
        public string Status = "";
        public int Port = DefaultPort;
        public readonly SortedDictionary<int, LobbyEntry> Lobby = new SortedDictionary<int, LobbyEntry>();
        public readonly Game Game;

        // Lobby mode (host decides; everyone sees it).
        public GameMode Mode = GameMode.Campaign;   // the mode picked (GameMode.cs); a resumed run plays the Campaign whatever it says (PlayMode)
        public bool HuntLong = true;                       // the Boss Hunt is the long one (Hunts.LongLength steps, Docs/LongHunt.md), not the ten
        public bool HuntMapMode = true;                    // the Boss Hunt is played as a hunt map (Docs/HuntMap.md): a route of nodes you vote on instead of ten fixed waves
        /// The mode the next run plays: the one picked, except that continuing a saved run is the Campaign.
        public GameMode PlayMode => Resume == null ? Mode : Resume.IsHunt ? GameMode.Hunt : GameMode.Campaign;
        public bool HuntMode => PlayMode == GameMode.Hunt;            // a Boss Hunt (Hunts.cs): HuntBoss's
        public bool QuickMode => PlayMode == GameMode.Quick;          // Quick Play (QuickPlay.cs): the lobby's first mode, a new player's default
        public bool SurvivalMode => PlayMode == GameMode.Survival;    // Survival (Survival.cs, Docs/Survival.md): one clock, no waves
        public bool TrainingMode => PlayMode == GameMode.Training;    // Training (Training.cs, Docs/Training.md): drills, started from the page, not START
        public static bool QuickDefault = true;     // a new host starts on Quick Play unless its profile last picked another mode (the sim tests turn it off)
        public const EnemyType DefaultHuntBoss = EnemyType.Warden;
        public EnemyType HuntBoss = DefaultHuntBoss;
        public RunMod Modifiers;        // run modifiers (the lobby's Modifiers tab; the host picks)
        public Difficulty Diff = new Difficulty();  // the run's difficulty (the lobby's Difficulty tab; the host picks)
        public RunSave Resume;          // continuing a saved run: the host's save (clients get its seats in the lobby message)

        // Testing helpers (see the README's command-line flags).
        public int AutoStart;
        public int Version = ProtocolVersion;  // tests can pretend to be another version
        public int StartWave = 1;

        string joinName = "Player";
        string joinAddress = "";
        string joinFriend;  // the Steam friend being joined (JoinFriend), null when joining by address
        bool portMapped;  // this session asked the router for the port (PortMap.cs)
        int joinRole = 255;
        int joinWeapon, joinAbility, joinKit, joinWild, joinUlt;
        DateTime helloSentAt;
        bool awaitingWelcome;

        public Session()
        {
            Game = new Game(this);
        }

        public static string CleanName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length > 16)
                name = name.Substring(0, 16);
            return name.Length > 0 ? name : "Player";
        }

        /// A private match with no network: this game hosts and nobody can join (the loadout preview, Showcase).
        /// allies: stand-in teammates (ids 2 and 3, at most 2) for abilities that act on teammates; they only exist in
        /// this private game, never in the real lobby.
        public void HostOffline(Role role, Kit kit, int weapon, int ability, int allies = 0, int wild = 0, int ult = 0)
        {
            Leave("");
            Net = NetPeer.Offline();
            MyId = 1;
            Lobby[1] = new LobbyEntry { Id = 1, Name = "Preview", Role = role, Kit = kit, Weapon = (byte)ClampWeapon(weapon), Ability = (byte)ClampAbility(ability), Wild = (byte)wild, Ult = (byte)ClampUltByte(ult),
                Chain = VowguardMotion.Clean(Game?.Profile?.VgChain) };  // (the lobby's preview plays your own Vowguard chains)
            ClampLoadout(Lobby[1]);
            for (int k = 0; k < Math.Min(2, allies); k++)
                Lobby[2 + k] = new LobbyEntry { Id = 2 + k, Name = "Ally " + (k + 1), Role = k == 0 ? Role.Dps : Role.Tank, Kit = Kit.Soldier, Weapon = 0, Ability = 0 };
        }

        public bool Host(int port, string name, Role role, int weapon = 0, int ability = 0, Kit kit = Kit.Soldier, int wild = 0, int ult = 0)
        {
            Leave("");
            try
            {
                Net = NetPeer.Host(port);
                Net.MaxClients = MaxPlayers - 1;
                Net.StateBehind = peer => Game.SnapshotBehind(peer);  // a guest behind on their link skips snapshots (GameNet.cs)
            }
            catch (SocketException e)
            {
                Status = "Could not host on port " + port + " (" + e.Message + "). Is another copy already hosting?";
                Net = null;
                return false;
            }
            Port = port;
            PortMap.Open(port);  // ask the router to forward the port, and for the public address (PortMap.cs)
            portMapped = true;
            MyId = 1;
            Lobby[1] = new LobbyEntry { Id = 1, Name = CleanName(name), Role = role, Kit = kit, Weapon = (byte)ClampWeapon(weapon), Ability = (byte)ClampAbility(ability), Wild = (byte)wild, Ult = (byte)ClampUltByte(ult) };
            ClampLoadout(Lobby[1]);
            SyncOwnCosmetics();  // your rank, frame and trail show from the start (not only after the first lobby broadcast, e.g. pressing ready)
            SyncAvatars();       // (and your Hangout character stands in the room from the start too)
            Screen = AppScreen.Lobby;
            LastModeFromProfile();
            return true;
        }

        /// A new host's lobby opens on the mode its profile last picked (Quick Play for a new profile; Profile.LastMode).
        void LastModeFromProfile()
        {
            if (!QuickDefault)
                return;
            string m = Game.Profile != null ? Game.Profile.LastMode : "";
            Mode = ModeDef.FromKey(m);
        }

        /// role: preferred role, or null to take the first one nobody has.
        public void Join(string address, int port, string name, Role? role, int weapon = 0, int ability = 0, Kit kit = Kit.Soldier, int wild = 0, int ult = 0)
        {
            Leave("");
            NetPeer.ParseAddress(address, port, out address, out port);  // ("1.2.3.4:7777" and "[::1]:7777" carry their own port)
            joinAddress = address.Contains(":") ? "[" + address + "]" : address;
            try
            {
                Net = NetPeer.Join(address, port);
            }
            catch (Exception e)
            {
                Status = "Could not start connecting: " + e.Message;
                Net = null;
                return;
            }
            Port = port;
            Status = "Connecting to " + joinAddress + ":" + port + "...";
            StartJoin(name, role, weapon, ability, kit, wild, ult);
        }

        /// Join a friend over a wire (Steam: Game/SteamLine.cs) instead of an address. friend: who, for the messages.
        public void JoinFriend(NetWire wire, string friend, string name, Role? role, int weapon = 0, int ability = 0, Kit kit = Kit.Soldier, int wild = 0, int ult = 0)
        {
            Leave("");
            Net = NetPeer.Join(wire);
            joinFriend = friend;
            Status = "Connecting to " + friend + " over Steam...";
            StartJoin(name, role, weapon, ability, kit, wild, ult);
        }

        /// Host: a friend came in over a wire (Steam). From here on they're a guest like any other, starting with their Hello.
        public void AcceptWire(NetWire wire)
        {
            if (Net != null && IsHost)
                Net.Accept(wire);
            else
                wire.Close();
        }

        /// Host: there's a seat to come in to: an open one in the lobby, or that of someone who dropped out of the run (Rejoin.cs).
        public bool HasRoom => IsHost && (Screen == AppScreen.Lobby && Lobby.Count < MaxPlayers || Screen == AppScreen.Game && AwayEntries.Count > 0);

        void StartJoin(string name, Role? role, int weapon, int ability, Kit kit, int wild, int ult)
        {
            joinName = CleanName(name);
            joinRole = role.HasValue ? (int)role.Value : 255;
            joinWeapon = ClampWeapon(weapon);
            joinAbility = ClampAbility(ability);
            joinKit = (int)kit;
            joinWild = wild;
            joinUlt = ClampUltByte(ult);
            Connecting = true;
        }

        public void Leave(string status)
        {
            Game.Stop();
            Game.Hunt = null;
            Game.Quick = false;
            Mode = GameMode.Campaign;
            HuntBoss = DefaultHuntBoss;
            HuntMapMode = true;
            HuntLong = true;
            Modifiers = RunMod.None;
            Diff = new Difficulty();
            Resume = null;
            Game.PingMs = 0f;  // (the lag chart's own round trip: LagNet.cs)
            if (Net != null && IsHost && Net.PeerCount > 0)
            {
                var bye = Proto.Begin(Msg.Goodbye);  // (said on purpose: the guests don't read it as a lost connection)
                bye.Write("The host closed the game.");
                Net.Broadcast(Proto.End(bye));
            }
            AwayEntries.Clear();
            if (portMapped)
                PortMap.Close();  // (only the session that opened it: the lobby's preview has a session of its own)
            portMapped = false;
            if (Net != null)
                Net.Close();
            Net = null;
            Connecting = false;
            joinFriend = null;
            awaitingWelcome = false;
            Lobby.Clear();
            Avatars.Clear();
            Emotes.Clear();
            emoteLast.Clear();
            emoteReadyAt = 0;
            Shots.Clear();  // the Hangout's shots, hits and ability effects (LobbyCombat.cs)
            Hits.Clear();
            Fx.Clear();
            Pings.Clear();
            pingLast.Clear();
            Chat.Clear();
            chatLast.Clear();
            peerPing.Clear();
            Screen = AppScreen.Menu;
            Status = status;
        }

        readonly List<NetEvent> pollBatch = new List<NetEvent>();
        /// One reader for every received message: MessageReader refills it (the handlers read it there and then, none keeps it).
        readonly MemoryStream msgStream = new MemoryStream();
        BinaryReader msgReader;

        BinaryReader MessageReader(NetEvent ev)
        {
            msgStream.Position = 0;
            msgStream.SetLength(0);
            msgStream.Write(ev.Data, 0, ev.Length);
            msgStream.Position = 0;
            return msgReader ?? (msgReader = new BinaryReader(msgStream));
        }

        public void Poll()
        {
            if (Net == null)
                return;
            if (awaitingWelcome && (DateTime.UtcNow - helloSentAt).TotalSeconds > WelcomeTimeout)
            {
                Leave("Connected, but the host didn't answer. Make sure you're both on the same version of the game " +
                      "(it's shown at the bottom of the main menu; you're on " + VersionText + ").");
                return;
            }
            var batch = pollBatch;  // a copy: handling can change the transport's own list
            batch.Clear();
            batch.AddRange(Net.Poll());
            foreach (var ev in batch)
            {
                if (Net == null)
                    break;
                try
                {
                    if (IsHost)
                        HandleHostEvent(ev);
                    else
                        HandleClientEvent(ev);
                }
                catch (Exception e)
                {
                    // A bug in one message's handling (not a garbled message: those are caught inside) must not drop the
                    // rest of the batch: a Disconnected later in it is never sent again, and would leave a ghost player.
                    Game.Log?.Invoke("Session: error handling a " + ev.Type + " event from peer " + ev.Peer + ": " + e);
                }
            }
            StepLobbyCombat();  // (the Hangout's shots, health and respawns: LobbyCombat.cs)
            SendAvatars();
            Game.SyncPractice();  // host: Practice follows the lobby's loadouts and newcomers (HangoutGame.cs)
        }

        // --- Emotes ------------------------------------------------------------
        // A short bubble over a player (Rank.cs lists them; Game/EmoteLooks.cs draws them). Anyone can play one their rank has,
        // in the lobby's Hangout and in a run, with a short pause between (the host keeps the pause for everyone).

        public const float EmoteCooldown = 2f, EmoteHangoutCooldown = 0.75f, EmoteLife = 2.4f;
        public struct EmoteShow { public byte Index; public double At; }
        /// What's showing now, by player id (it lapses after EmoteLife; Clock is when it started).
        public readonly Dictionary<int, EmoteShow> Emotes = new Dictionary<int, EmoteShow>();
        readonly Dictionary<int, double> emoteLast = new Dictionary<int, double>();
        double emoteReadyAt;
        static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public static double Clock => TestClock != null ? TestClock() : clock.Elapsed.TotalSeconds;  // (tests: their own clock, LobbyAvatars.cs TestClock)

        public bool AnyEmote;  // a lobby bot (PartyBots.cs): every emote is its own, whatever its rank
        public readonly HashSet<int> BotSeats = new HashSet<int>();  // host: the lobby seats that belong to lobby bots (they may play any emote)

        public float EmotePause => Screen == AppScreen.Game ? EmoteCooldown : EmoteHangoutCooldown;
        /// Seconds until you can play another (0 = ready).
        public float EmoteWait => (float)Math.Max(0.0, emoteReadyAt - Clock);

        /// Seconds into player `id`'s emote, and which, or false when none is showing.
        public bool EmoteOf(int id, out int index, out float age)
        {
            EmoteShow s;
            index = 0;
            age = 0f;
            if (!Emotes.TryGetValue(id, out s))
                return false;
            age = (float)(Clock - s.At);
            if (age < 0f || age >= EmoteLife)
                return false;
            index = s.Index;
            return true;
        }

        /// Play emote number `index` (Rank.EmoteIndex) as this player. False: not yours yet, or still pausing.
        public bool SendEmote(int index)
        {
            if (Net == null || index < 1 || index > Arena.Rank.EmoteCount || EmoteWait > 0f || !AnyEmote && !Arena.Rank.Owns(Game.Profile.RankNow, Arena.Rank.EmoteId(index)))
                return false;
            emoteReadyAt = Clock + EmotePause;
            if (IsHost)
                HostEmote(MyId, index);
            else
            {
                var w = Proto.Begin(Msg.Emote);
                w.Write((byte)index);
                SendToHost(Proto.End(w));
            }
            return true;
        }

        void HostEmote(int id, int index)
        {
            LobbyEntry e;
            if (!Lobby.TryGetValue(id, out e) || index < 1 || index > Arena.Rank.EmoteCount || !BotSeats.Contains(id) && !Arena.Rank.Owns(e.Rank, Arena.Rank.EmoteId(index)))
                return;
            double last;
            if (emoteLast.TryGetValue(id, out last) && Clock - last < EmotePause * 0.8)  // (a little slack for the trip)
                return;
            emoteLast[id] = Clock;
            Emotes[id] = new EmoteShow { Index = (byte)index, At = Clock };
            var w = Proto.Begin(Msg.Emote);
            w.Write(id);
            w.Write((byte)index);
            Broadcast(Proto.End(w));
        }

        // --- Chat --------------------------------------------------------------
        // A text chat in a run (Game/ChatBox.cs). A line goes to the host, which trims it, keeps about one a second per player
        // and passes it to everyone (itself included); the last few lines are kept in Chat.

        public const int ChatMaxLength = 120, ChatKeep = 24;
        public const double ChatGap = 0.8;
        public struct ChatLine { public int Id; public string Name, Text; public double At; }
        public readonly List<ChatLine> Chat = new List<ChatLine>();
        readonly Dictionary<int, double> chatLast = new Dictionary<int, double>();

        /// Drop control characters, collapse spaces and cut to ChatMaxLength; "" when nothing is left.
        public static string CleanChat(string text)
        {
            if (text == null)
                return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in text)
            {
                if (char.IsControl(c))
                    continue;
                if (c == ' ' && (sb.Length == 0 || sb[sb.Length - 1] == ' '))
                    continue;
                sb.Append(c);
                if (sb.Length >= ChatMaxLength)
                    break;
            }
            return sb.ToString().TrimEnd();
        }

        /// Say something as this player. False: nothing to say.
        public bool SendChat(string text)
        {
            text = CleanChat(text);
            if (text.Length == 0)
                return false;
            if (IsHost || Net == null)
                HostChat(MyId, text);
            else
            {
                var w = Proto.Begin(Msg.Chat);
                w.Write(text);
                SendToHost(Proto.End(w));
            }
            return true;
        }

        void AddChat(int id, string name, string text)
        {
            Chat.Add(new ChatLine { Id = id, Name = name, Text = text, At = Clock });
            if (Chat.Count > ChatKeep)
                Chat.RemoveAt(0);
        }

        void HostChat(int id, string text)
        {
            text = CleanChat(text);
            if (text.Length == 0)
                return;
            double last;
            if (chatLast.TryGetValue(id, out last) && Clock - last < ChatGap)
                return;
            chatLast[id] = Clock;
            string name = "?";
            Player p;
            LobbyEntry e;
            if (Game.Players.TryGetValue(id, out p))
                name = p.Name;
            else if (Lobby.TryGetValue(id, out e))
                name = e.Name;
            AddChat(id, name, text);
            var w = Proto.Begin(Msg.Chat);
            w.Write(id);
            w.Write(name);
            w.Write(text);
            Broadcast(Proto.End(w));
        }

        // --- Sending -----------------------------------------------------------

        public void SendToHost(byte[] msg)
        {
            if (Net != null && !IsHost)
                Net.Send(1, msg);
        }

        /// msg[0..length): a reused buffer (the input message's), copied before this returns.
        public void SendToHost(byte[] msg, int length)
        {
            if (Net != null && !IsHost)
                Net.Send(1, msg, length);
        }

        /// The host with at least one guest in the lobby or run (playing alone, broadcasts reach nobody: skip building them).
        /// A connection still in its handshake doesn't count: broadcasts skip it too (NetPeer.Broadcast).
        public bool HasPeers => Net != null && IsHost && Net.PeerCount > 0;

        public void Broadcast(byte[] msg)
        {
            if (Net != null && IsHost)
                Net.Broadcast(msg);
        }

        /// msg[0..length): a reused buffer (the snapshot's), copied before this returns.
        public void Broadcast(byte[] msg, int length)
        {
            if (Net != null && IsHost)
                Net.Broadcast(msg, length);
        }

        /// Host: a message for one guest (their player id is their peer id).
        public void SendTo(int peer, byte[] msg)
        {
            if (Net != null && IsHost && peer != MyId)
                Net.Send(peer, msg);
        }

        /// The full-state snapshot: a guest whose link is behind skips this one (the next replaces it; NetPeer.BroadcastState).
        public bool BroadcastState(byte[] msg, int length) => Net != null && IsHost && Net.BroadcastState(msg, length);

        // --- Host side ---------------------------------------------------------

        /// What reading a garbled or other-version message throws (a string length past the end, an id outside its table, ...),
        /// as opposed to a bug in handling a good one (Poll logs those and goes on).
        static bool Garbled(Exception e) => e is EndOfStreamException || e is IOException || e is ArgumentException || e is FormatException
            || e is IndexOutOfRangeException || e is KeyNotFoundException || e is InvalidDataException || e is OverflowException;

        void HandleHostEvent(NetEvent ev)
        {
            switch (ev.Type)
            {
                case NetEventType.Data:
                    try
                    {
                        HandleHostMessage(ev.Peer, MessageReader(ev));
                    }
                    catch (Exception e) when (Garbled(e))
                    {
                        // Garbled or old-format message: most likely a different version of the game.
                        Reject(ev.Peer, "Couldn't understand your game. Make sure you're both on the same version (the host is on " + VersionText + ").");
                        Status = "Someone tried to join with a different version of the game. You're on " + VersionText + ".";
                    }
                    break;
                case NetEventType.Disconnected:
                    PeerGone(ev.Peer);
                    break;
            }
        }

        void HandleHostMessage(int peer, BinaryReader r)
        {
            var type = (Msg)r.ReadByte();
            if (type != Msg.Hello && type != Msg.Ping && !Lobby.ContainsKey(peer) && !Game.Players.ContainsKey(peer))
                return;  // not one of ours: no Hello yet, or just turned away (its other messages in this batch still arrive)
            switch (type)
            {
                case Msg.Hello:
                {
                    if (Lobby.ContainsKey(peer))
                        return;  // already in: a second Hello mustn't reset, reseat or kick them
                    int version = r.ReadInt32();
                    int ids = version == Version ? r.ReadInt32() : 0;
                    if (version != Version)
                    {
                        // Builds from before version checks don't send a number, so this reads as garbage.
                        string theirs = version > 0 && version < 10000 ? "version " + version : "an older version";
                        Reject(peer, "Version mismatch: the host is on " + VersionText + " and you're on " + theirs +
                                     ". Both players need the same build of the game.");
                        Status = "A friend tried to join on " + theirs + ", but you're on " + VersionText + ". You both need the same build.";
                        return;
                    }
                    if (ids != IdsHash)  // the same protocol, but different ids or cards: another build
                    {
                        string theirs = "Version " + version + "." + (ids & 0xffff).ToString("x4");
                        Reject(peer, "Version mismatch: the host is on " + VersionText + " and you're on " + theirs +
                                     ". Both players need the same build of the game.");
                        Status = "A friend tried to join on " + theirs + ", but you're on " + VersionText + ". You both need the same build.";
                        return;
                    }
                    string name = r.ReadString();
                    int wanted = r.ReadByte();
                    int weapon = ClampWeapon(r.ReadByte());
                    int ability = ClampAbility(r.ReadByte());
                    var kit = ClampKit(r.ReadByte());
                    int wild = r.ReadByte();
                    int ult = r.ReadByte();
                    if (Game.InRun && TryRejoin(peer, CleanName(name)))
                        return;  // back in the run they dropped out of (Rejoin.cs)
                    if (Game.InRun || Lobby.Count >= MaxPlayers)  // (Practice is no run: a newcomer joins it, HangoutGame.cs)
                    {
                        Reject(peer, Game.InRun ? "That game has already started. Only a player who dropped out can join again (with the same name); ask the host to go back to the lobby to let you in."
                            : "That game is full (" + MaxPlayers + " players max).");
                        return;
                    }
                    var joined = new LobbyEntry { Id = peer, Name = CleanName(name), Role = PickRole(wanted), Kit = kit, Weapon = (byte)weapon, Ability = (byte)ability, Wild = (byte)wild, Ult = (byte)ClampUltByte(ult) };
                    ClampLoadout(joined);
                    if (Resume != null)
                    {
                        // Continuing a saved run: you take back the seat with your name (whoever sat in it moves to
                        // another free seat, or out if there's none), or else the first one free.
                        int seat = Game.SeatFor(Resume, joined.Name);
                        LobbyEntry sitter = null;
                        foreach (var e in Lobby.Values)
                            if (seat >= 0 && e.Seat == seat)
                                sitter = e;
                        if (sitter != null && string.Equals(sitter.Name, joined.Name, StringComparison.OrdinalIgnoreCase))
                            seat = -1;  // someone of the same name already has it
                        if (seat < 0)
                            seat = FirstFreeSeat();
                        else if (sitter != null)
                        {
                            int other = FirstFreeSeat();
                            if (other >= 0)
                                TakeSeat(sitter, other);
                            else if (sitter.Id == MyId)
                                seat = -1;  // never put the host out of their own lobby: the newcomer is turned away instead
                            else
                            {
                                Lobby.Remove(sitter.Id);
                                Reject(sitter.Id, "That seat in the saved run belongs to " + joined.Name + ", who just joined, and there's no other seat free.");
                            }
                        }
                        if (seat < 0)
                        {
                            Reject(peer, "The host is continuing a saved run, and all of its seats are taken.");
                            return;
                        }
                        TakeSeat(joined, seat);
                    }
                    Lobby[peer] = joined;
                    Net.Greet(peer);  // (NetPeer: no more join timeout)
                    var w = Proto.Begin(Msg.Welcome);
                    w.Write(peer);
                    Net.Send(peer, Proto.End(w));
                    BroadcastLobby();
                    if (AutoStart > 0 && Lobby.Count >= AutoStart)
                        StartMatch();
                    break;
                }
                case Msg.Input:
                    Game.OnInput(peer, r);
                    break;
                case Msg.Ability:
                    Game.OnAbility(peer, r);
                    break;
                case Msg.Pick:
                    Game.OnPick(peer, r);
                    break;
                case Msg.Shop:
                    Game.OnShop(peer, r);
                    break;
                case Msg.Loot:
                    Game.OnLoot(peer, r);
                    break;
                case Msg.Gadget:
                    Game.OnGadget(peer, r);
                    break;
                case Msg.WaveReady:
                    Game.OnWaveReady(peer, r);
                    break;
                case Msg.HuntMapVote:
                    Game.OnHuntMapVote(peer, r);
                    break;
                case Msg.KeepsakeVote:
                    Game.OnKeepsakeVote(peer, r);
                    break;
                case Msg.SetKey:
                    Game.OnSetKey(peer, r);
                    break;
                case Msg.Dodge:
                    Game.OnDodge(peer, r);
                    break;
                case Msg.CallingSwap:
                    Game.OnCallingSwap(peer);  // SoldierCallings.cs
                    break;
                case Msg.DrillKick:
                    Game.DrillKicked(peer);  // DrillGame.cs
                    break;
                case Msg.ExpandApply:
                    Game.OnExpandApply(peer, r);
                    break;
                case Msg.ExpandLink:
                    Game.OnExpandLink(peer, r);
                    break;
                case Msg.ExpandUnlink:
                    Game.OnExpandUnlink(peer, r);
                    break;
                case Msg.ExpandGate:
                    Game.OnExpandGate(peer, r);
                    break;
                case Msg.GateUse:
                    Game.OnGateUse(peer, r);
                    break;
                case Msg.LeverPull:
                    Game.OnLeverPull(peer, r);  // Wiring.cs
                    break;
                case Msg.BuildEdit:
                    Game.OnBuildEdit(peer, r);  // BuildSync.cs
                    break;
                case Msg.BuildCursor:
                    Game.OnBuildCursor(peer, r);  // BuildCursors.cs
                    break;
                case Msg.BuildAsk:
                    Game.OnBuildAsk(peer, r);  // BuildSync.cs
                    break;
                case Msg.BuildUndo:
                    Game.OnBuildUndo(peer, r);  // BuildSync.cs
                    break;
                case Msg.BallistaMount:
                    Game.OnBallistaMount(peer, r);  // Ballista.cs
                    break;
                case Msg.PitFall:
                    Game.OnPitFall(peer, r);  // Pits.cs
                    break;
                case Msg.MysteryDoor:
                    Game.OnMysteryDoor(peer, r);
                    break;
                case Msg.RelicTake:
                    Game.OnRelicTake(peer, r);  // Relics.cs
                    break;
                case Msg.PieceShape:
                    Game.OnPieceShape(peer, r);  // PieceShapes.cs
                    break;
                case Msg.ScrapCard:
                    Game.OnScrapCard(peer, r);  // RoomCards.cs
                    break;
                case Msg.MysteryBuy:
                    Game.OnMysteryBuy(peer, r);  // MysteryDoors.cs
                    break;
                case Msg.BuilderBuy:
                    Game.OnBuilderBuy(peer, r);  // BuilderShop.cs
                    break;
                case Msg.PlaceBuild:
                    Game.OnPlaceBuild(peer, r);
                    break;
                case Msg.WeaponDash:
                    Game.OnWeaponDash(peer, r);
                    break;
                case Msg.StarThrow:
                    Game.OnStarThrow(peer, r);  // GreatStar.cs
                    break;
                case Msg.VeinRush:
                    Game.OnVeinRush(peer, r);  // VeinRush.cs
                    break;
                case Msg.Pause:
                    Game.OnPause(peer, r);
                    break;
                case Msg.HorseBoard:
                    Game.OnHorseBoard(peer, r);  // TrojanHorse.cs
                    break;
                case Msg.HangoutSpawner:
                    Game.OnHangoutSpawner(peer, r);  // HangoutSpawners.cs
                    break;
                case Msg.HangoutOpen:
                    if (!Game.Running && Screen == AppScreen.Lobby)
                        StartHangout();  // any player can open it; the host does (HangoutGame.cs)
                    break;
                case Msg.WildcardRequest:
                {
                    int ww = r.ReadByte(), wa = r.ReadByte(), ws = r.ReadByte();
                    if (!Game.InRun)
                        SetWildcard(peer, ww, wa, ws);
                    break;
                }
                case Msg.ReadyRequest:
                    SetReady(peer, r.ReadBoolean());
                    break;
                case Msg.SeatRequest:
                    SetSeat(peer, r.ReadByte());
                    break;
                case Msg.LobbyMove:
                    HostAvatarMove(peer, r);
                    break;
                case Msg.LobbyFire:
                {
                    float fireAim = r.ReadSingle();
                    V2 fireFrom = r.ReadV2();
                    HostFire(peer, fireAim, true, fireFrom.IsFinite ? fireFrom : (V2?)null);
                    break;
                }
                case Msg.LobbyAbility:
                {
                    float castAim = r.ReadSingle();
                    V2 castFrom = r.ReadV2();
                    HostAbility(peer, castAim, true, castFrom.IsFinite ? castFrom : (V2?)null);
                    break;
                }
                case Msg.Emote:
                    HostEmote(peer, r.ReadByte());
                    break;
                case Msg.PingMark:
                {
                    byte kind = r.ReadByte();
                    float px = r.ReadSingle(), py = r.ReadSingle();
                    HostPing(peer, (PingKind)kind, new V2(px, py));
                    break;
                }
                case Msg.Chat:
                    HostChat(peer, r.ReadString());
                    break;
                case Msg.Cosmetics:
                {
                    var got = new LobbyEntry();
                    SyncCosmetics(null, r, got, ref got.ChosenPerks, true);
                    LobbyEntry who;
                    if (Lobby.TryGetValue(peer, out who))
                    {
                        int rank = got.Rank;
                        who.Rank = rank;
                        who.XpPct = got.XpPct; who.BestWave = got.BestWave; who.Kills = got.Kills; who.BossKills = got.BossKills;
                        who.Frame = Arena.Rank.Owns(rank, Arena.Rank.FrameId(got.Frame)) ? got.Frame : (byte)0;  // only a frame or trail their rank has
                        who.Trail = Arena.Rank.Owns(rank, Arena.Rank.TrailId(got.Trail)) ? got.Trail : (byte)0;
                        who.CardBg = Arena.Rank.Owns(rank, Arena.Rank.CardBgId(got.CardBg)) ? got.CardBg : (byte)0;
                        who.NameFx = Arena.Rank.Owns(rank, Arena.Rank.NameFxId(got.NameFx)) ? got.NameFx : (byte)0;
                        if (!Game.InRun && !System.Linq.Enumerable.SequenceEqual(who.ChosenPerks ?? Perks.Empty, got.ChosenPerks ?? Perks.Empty))
                            who.Ready = false;  // a perk change takes back your Ready, like any loadout change
                        who.ChosenPerks = got.ChosenPerks;
                        who.Skins = got.Skins;
                        who.Chain = got.Chain;
                        BroadcastLobby();
                    }
                    break;
                }
                case Msg.Reroll:
                    Game.HostReroll(peer);
                    break;
                case Msg.Ping:  // echo it straight back so the client can time the round trip
                {
                    var w = Proto.Begin(Msg.Pong);
                    w.Write(r.ReadInt64());
                    Net.Send(peer, Proto.End(w));
                    peerPing[peer] = r.ReadUInt16();  // the client's last round trip, shared with everyone by Msg.NetPings (LagNet.cs)
                    break;
                }
                default:
                {
                    Action<Session, int, int> set;
                    if (LobbyRequests.TryGetValue(type, out set))  // a one-byte lobby pick (Msg.RoleRequest, ...)
                    {
                        int v = r.ReadByte();
                        if (!Game.InRun)  // (a late lobby request mid-run is ignored; Practice is no run)
                            set(this, peer, v);
                    }
                    break;
                }
            }
        }

        /// The one-byte lobby picks a client asks the host for (Msg.RoleRequest, ...): what each sets, for (peer, value).
        static readonly Dictionary<Msg, Action<Session, int, int>> LobbyRequests = new Dictionary<Msg, Action<Session, int, int>>
        {
            [Msg.RoleRequest] = (s, peer, v) => s.SetRole(peer, v),
            [Msg.WeaponRequest] = (s, peer, v) => s.SetWeapon(peer, v),
            [Msg.AbilityRequest] = (s, peer, v) => s.SetAbility(peer, v),
            [Msg.UltRequest] = (s, peer, v) => s.SetUlt(peer, v),
            [Msg.KitRequest] = (s, peer, v) => s.SetKit(peer, v),
        };

        readonly Dictionary<int, float> peerPing = new Dictionary<int, float>();

        /// Host: a client's last round trip in ms, as its own pings report it (0 until one has).
        public float PeerPingMs(int peer)
        {
            float ms;
            return peerPing.TryGetValue(peer, out ms) ? ms : 0f;
        }

        /// Host: drops what was kept per connection when it goes.
        void ForgetPeer(int peer)
        {
            peerPing.Remove(peer);
            emoteLast.Remove(peer);
            chatLast.Remove(peer);
            pingLast.Remove(peer);
        }

        void Reject(int peer, string reason)
        {
            var w = Proto.Begin(Msg.Reject);
            w.Write(reason);
            Net.Send(peer, Proto.End(w));
            Net.Kick(peer);
        }

        Role PickRole(int wanted)
        {
            if (wanted >= 0 && wanted < Defs.Roles.Length)
                return (Role)wanted;
            for (int i = 0; i < 3; i++)
            {
                bool taken = false;
                foreach (var e in Lobby.Values)
                    taken |= (int)e.Role == i;
                if (!taken)
                    return (Role)i;
            }
            return Role.Dps;
        }

        // --- Continuing a saved run -------------------------------------------------------------

        /// Host: open the lobby to continue a saved run. Your seat is the one with your name (or the first);
        /// friends who join take theirs. The run's modifiers come with it; loadouts are the seats'.
        public bool HostResume(RunSave save, int port, string name)
        {
            var first = save.Seats[0];
            if (!Host(port, name, first.Role, first.Weapon, first.Ability, first.Kit, first.Wild, first.Ult))
                return false;
            Resume = save;
            Modifiers = save.Mods;
            Diff = save.Diff.Copy();
            Mode = save.IsHunt ? GameMode.Hunt : GameMode.Campaign;
            if (save.IsHunt)
            {
                HuntBoss = save.HuntBoss;
                HuntLong = save.HuntLength > Hunts.Length;
            }
            int seat = Game.SeatFor(save, Lobby[1].Name);
            TakeSeat(Lobby[1], seat < 0 ? 0 : seat);
            BroadcastLobby();
            return true;
        }

        /// Host, on the game over screen: retry the run from its checkpoint (Checkpoints.cs), each player back in their seat
        /// (by name, else the first free one), straight into the run like Play again.
        public void RetryRun()
        {
            if (!IsHost)
                return;
            var save = Game.TakeRetry();
            if (save == null)
                return;
            Resume = save;
            Modifiers = save.Mods;
            Diff = save.Diff.Copy();
            Mode = GameMode.Campaign;
            foreach (var e in Lobby.Values)
                e.Seat = -1;
            foreach (var e in Lobby.Values)
            {
                int seat = Game.SeatFor(save, e.Name);
                if (seat < 0 || SeatTaken(seat))
                    seat = FirstFreeSeat();
                if (seat >= 0)
                    TakeSeat(e, seat);
            }
            // Someone away at the wipe keeps their seat: they start the retry away and can rejoin it (Rejoin.cs).
            Game.RetryAway.Clear();
            foreach (var kv in AwayEntries)
            {
                var e = kv.Value;
                int seat = Game.SeatFor(save, e.Name);
                if (Lobby.ContainsKey(kv.Key) || seat < 0 || SeatTaken(seat) || Game.RetryAway.Exists(a => a.Seat == seat))
                    continue;
                e.Id = kv.Key;
                e.Seat = seat;
                Game.RetryAway.Add(e);
            }
            AwayEntries.Clear();
            foreach (var e in Game.RetryAway)
                AwayEntries[e.Id] = e;
            BroadcastLobby();
            StartMatch();
        }

        bool SeatTaken(int seat)
        {
            foreach (var e in Lobby.Values)
                if (e.Seat == seat)
                    return true;
            return false;
        }

        int FirstFreeSeat()
        {
            for (int i = 0; Resume != null && i < Resume.Seats.Count; i++)
                if (!SeatTaken(i))
                    return i;
            return -1;
        }

        void TakeSeat(LobbyEntry e, int seat)
        {
            var s = Resume.Seats[seat];
            e.Seat = seat;
            e.Role = s.Role;
            e.Kit = s.Kit;
            e.Weapon = (byte)s.Weapon;
            e.Ability = (byte)s.Ability;
            e.Wild = (byte)s.Wild;
            e.Ult = (byte)Upgrades.ClampUlt(s.Role, s.Kit, s.Ult);
            e.Ready = false;
        }

        /// Host: a player moves to another free seat of the saved run.
        void SetSeat(int id, int seat)
        {
            LobbyEntry e;
            if (Resume == null || Game.InRun || !Lobby.TryGetValue(id, out e) || seat < 0 || seat >= Resume.Seats.Count || SeatTaken(seat))
                return;
            TakeSeat(e, seat);
            BroadcastLobby();
        }

        /// Pick a seat of the run being continued (the lobby's seat buttons).
        public void RequestSeat(int seat)
        {
            if (IsHost)
            {
                SetSeat(1, seat);
                return;
            }
            var w = Proto.Begin(Msg.SeatRequest);
            w.Write((byte)seat);
            SendToHost(Proto.End(w));
        }

        void SetRole(int id, int role)
        {
            LobbyEntry e;
            if (role < 0 || role >= Defs.Roles.Length || !Lobby.TryGetValue(id, out e) || Resume != null)
                return;
            if (e.Role != (Role)role)
            {
                e.Weapon = 0;  // weapons, abilities and ultimates differ per role
                e.Ability = 0;
                e.Wild = 0;
                e.Ult = 0;
            }
            e.Role = (Role)role;
            if (e.Role == Role.Wildcard)
                e.Wild = Defs.MakeWild(1);  // the 1st and Wildcard abilities differ; the Wildcard ability starts on the 2nd slot
            ClampLoadout(e);
            e.Ready = false;  // changing your loadout takes back your Ready
            BroadcastLobby();
        }

        // (A Wildcard's weapon and ability picks run 0-17: its kit * 3 + choice. Those are checked against the role, ClampLoadout.)
        static int ClampWeapon(int weapon) => weapon >= 0 && weapon < Defs.WildcardWeaponChoices ? weapon : 0;  // (a Wildcard's weapons run past 17: the DPS fourth weapons)
        static int ClampAbility(int ability) => ability >= 0 && ability < Defs.WildcardChoices ? ability : 0;
        static int ClampUltByte(int ult) => ult >= 0 && ult < Defs.KitCount * Upgrades.UltKeys ? ult : 0;  // (a Wildcard's runs to 23; checked against the role and class by ClampLoadout)

        /// Puts an entry's picks in range for its role: three weapons (four where the class has a fourth) and abilities for a normal role, eighteen for a Wildcard
        /// (plus a second ability that differs from the first, always on the 2nd ability key).
        static bool WildAbilityGap(int pick) => Upgrades.AbilityGap(Role.Dps, (Kit)(pick / Upgrades.FirstAbilityChoices), pick % Upgrades.FirstAbilityChoices);

        static void ClampLoadout(LobbyEntry e)
        {
            if (e.Role == Role.Wildcard)
            {
                e.Kit = Kit.Soldier;  // a Wildcard has no class of its own: no class health, speed or passives
                if (e.Weapon < Defs.WildcardChoices && Defs.WeaponGap(Role.Dps, (Kit)(e.Weapon / Defs.WeaponsPerRole), e.Weapon % Defs.WeaponsPerRole))
                    e.Weapon = (byte)(e.Weapon / Defs.WeaponsPerRole * Defs.WeaponsPerRole);  // a locked place (a class still being built): its first weapon
                if (Upgrades.AbilityGap(Role.Dps, (Kit)(Defs.WildSecond(e.Ability) / Upgrades.FirstAbilityChoices), Defs.WildSecond(e.Ability) % Upgrades.FirstAbilityChoices))
                    e.Ability = (byte)(Defs.WildSecond(e.Ability) / Upgrades.FirstAbilityChoices * Upgrades.FirstAbilityChoices);
                int first = Defs.WildSecond(e.Ability), second = Defs.WildSecond(e.Wild);
                for (int n = 0; n < Defs.WildcardChoices && (second == first || WildAbilityGap(second)); n++)
                    second = (second + 1) % Defs.WildcardChoices;  // differs from the first, and never a locked place
                e.Wild = Defs.MakeWild(second);
                e.Ult = (byte)Upgrades.ClampUlt(Role.Wildcard, e.Kit, e.Ult);  // any class's DPS ultimate: class * UltKeys + key (Upgrades.WildUlt)
            }
            else
            {
                if (Defs.KitLocked(e.Role, e.Kit))
                    e.Kit = Kit.Soldier;  // a class with nothing for this role yet (the Engineer outside DPS)
                if (e.Weapon >= Defs.WeaponLimit(e.Role, e.Kit) || Defs.WeaponGap(e.Role, e.Kit, e.Weapon))
                    e.Weapon = 0;  // (three weapons, or four where the class has a fourth)
                if (e.Ability >= Upgrades.AbilityLimit(e.Role, e.Kit) || Upgrades.AbilityGap(e.Role, e.Kit, e.Ability))
                    e.Ability = 0;
                e.Wild = 0;
                e.Ult = (byte)Upgrades.ClampUlt(e.Role, e.Kit, e.Ult);  // only keys this role and class has an ultimate on
            }
        }
        static Kit ClampKit(int kit) => kit >= 0 && kit < Defs.KitCount ? (Kit)kit : Kit.Soldier;

        void SetKit(int id, int kit)
        {
            LobbyEntry e;
            if (!Lobby.TryGetValue(id, out e) || Resume != null || e.Role == Role.Wildcard)
                return;
            if (e.Kit != ClampKit(kit))
            {
                e.Weapon = 0;  // each kit has its own weapons, abilities and ultimates
                e.Ability = 0;
                e.Ult = 0;
            }
            e.Kit = ClampKit(kit);
            ClampLoadout(e);  // (a class this role can't play yet goes back to the Soldier)
            e.Ready = false;
            BroadcastLobby();
        }

        void SetAbility(int id, int ability)
        {
            LobbyEntry e;
            if (!Lobby.TryGetValue(id, out e) || Resume != null)
                return;
            e.Ability = (byte)ClampAbility(ability);
            ClampLoadout(e);
            e.Ready = false;
            BroadcastLobby();
        }

        /// The Ultimate row's pick (0 = the default ultimate); the host keeps it to what the role and class has.
        void SetUlt(int id, int ult)
        {
            LobbyEntry e;
            if (!Lobby.TryGetValue(id, out e) || Resume != null)
                return;
            e.Ult = (byte)ClampUltByte(ult);
            ClampLoadout(e);
            e.Ready = false;
            BroadcastLobby();
        }

        /// A Wildcard's whole loadout in one go (the lobby sends this instead of the separate requests).
        void SetWildcard(int id, int weapon, int ability, int second)
        {
            LobbyEntry e;
            if (!Lobby.TryGetValue(id, out e) || Resume != null || e.Role != Role.Wildcard)
                return;
            e.Weapon = (byte)ClampWeapon(weapon);
            e.Ability = (byte)ClampAbility(ability);
            e.Wild = Defs.MakeWild(second);
            ClampLoadout(e);
            e.Ready = false;
            BroadcastLobby();
        }

        void SetWeapon(int id, int weapon)
        {
            LobbyEntry e;
            if (!Lobby.TryGetValue(id, out e) || Resume != null)
                return;
            e.Weapon = (byte)ClampWeapon(weapon);
            ClampLoadout(e);
            e.Ready = false;
            BroadcastLobby();
        }

        void SetReady(int id, bool ready)
        {
            LobbyEntry e;
            if (!Lobby.TryGetValue(id, out e) || Game.InRun)
                return;
            e.Ready = ready;
            BroadcastLobby();
        }

        /// Everyone in the lobby has clicked Ready.
        public bool AllReady
        {
            get
            {
                if (Lobby.Count == 0)
                    return false;
                foreach (var e in Lobby.Values)
                    if (!e.Ready)
                        return false;
                return true;
            }
        }

        public void RequestReady(bool ready)
        {
            if (IsHost)
            {
                SetReady(1, ready);
            }
            else
            {
                var w = Proto.Begin(Msg.ReadyRequest);
                w.Write(ready);
                SendToHost(Proto.End(w));
            }
        }

        /// Host: put this player's own rank and frame (from the profile) into their lobby entry.
        void SyncOwnCosmetics()
        {
            LobbyEntry me;
            if (!IsHost || !Lobby.TryGetValue(MyId, out me))
                return;
            CosmeticsFromProfile(me);
        }

        /// This player's rank, equipped cosmetics, perks and public records, from the profile, into a lobby entry.
        void CosmeticsFromProfile(LobbyEntry me)
        {
            var p = Game.Profile;
            me.Rank = p.RankNow;
            me.Frame = Arena.Rank.Owns(me.Rank, p.Frame) ? Arena.Rank.FrameIndex(p.Frame) : (byte)0;
            me.Trail = Arena.Rank.Owns(me.Rank, p.Trail) ? Arena.Rank.TrailIndex(p.Trail) : (byte)0;
            me.CardBg = Arena.Rank.Owns(me.Rank, p.CardBg) ? Arena.Rank.CardBgIndex(p.CardBg) : (byte)0;
            me.NameFx = Arena.Rank.Owns(me.Rank, p.NameFx) ? Arena.Rank.NameFxIndex(p.NameFx) : (byte)0;
            me.ChosenPerks = Perks.Brought(p);
            me.Skins = Expertise.Pack(p);
            me.Chain = VowguardMotion.Clean(p.VgChain);
            me.XpPct = (byte)Math.Round(Arena.Rank.Of(p.Xp).Fraction * 100f);
            me.BestWave = (short)Math.Min(9999, p.BestWave);
            me.Kills = p.Kills;
            me.BossKills = p.BossKills;
        }

        /// Tells the lobby this player's rank and equipped frame: the host refreshes its own entry, a client tells the
        /// host. Call it when the profile changes (a run ended, a frame was equipped).
        public void ShareCosmetics()
        {
            if (Net == null)
                return;
            if (IsHost)
            {
                BroadcastLobby();
                return;
            }
            var mine = new LobbyEntry();
            CosmeticsFromProfile(mine);
            var w = Proto.Begin(Msg.Cosmetics);
            SyncCosmetics(w, null, mine, ref mine.ChosenPerks, true);
            SendToHost(Proto.End(w));
        }

        /// Host: the perks a seat will bring. A continued run gives each seat the perks it was saved with, whatever was picked.
        PerkId[] ShownPerks(LobbyEntry e)
        {
            if (Resume == null)
                return e.ChosenPerks;
            return e.Seat >= 0 && e.Seat < Resume.Seats.Count ? Perks.FromNames(Resume.Seats[e.Seat].Perks) : Perks.Empty;
        }

        /// Host: change the name on a seat (the lobby's bots).
        public void RenameSeat(int id, string name)
        {
            LobbyEntry e;
            if (!IsHost || !Lobby.TryGetValue(id, out e))
                return;
            e.Name = CleanName(name);
            BroadcastLobby();
        }

        /// Weapon skins on the wire: a count of pairs, then (weapon, skin index) each (Expertise.Pack).
        static void WriteSkins(BinaryWriter w, byte[] pairs)
        {
            int n = Math.Min(Expertise.MaxSent, (pairs?.Length ?? 0) / 2);
            w.Write((byte)n);
            for (int i = 0; i < n * 2; i++)
                w.Write(pairs[i]);
        }

        /// Vowguard chains on the wire: the pack's length, then the pack (VowguardMotion.Pack); a broken one reads as the default.
        public static void WriteVgChain(BinaryWriter w, byte[] pack)
        {
            pack = VowguardMotion.Clean(pack);
            w.Write((byte)pack.Length);
            w.Write(pack);
        }

        public static byte[] ReadVgChain(BinaryReader r)
        {
            int n = r.ReadByte();
            return VowguardMotion.Clean(r.ReadBytes(n));
        }

        static byte[] ReadSkins(BinaryReader r)
        {
            int n = r.ReadByte();
            var raw = new List<byte>();
            for (int i = 0; i < n * 2; i++)
                raw.Add(r.ReadByte());
            return Expertise.Clean(raw);
        }

        /// One seat of Msg.Lobby, both ways (one list, so the host's writer and a client's reader can't drift apart): pass
        /// the writer or the reader, the other null.
        static void SyncLobbyEntry(BinaryWriter w, BinaryReader r, LobbyEntry e)
        {
            var s = r != null ? new NetSync(r) : new NetSync(w);
            s.Int(ref e.Id);
            if (r != null)
                e.Name = r.ReadString();
            else
                w.Write(e.Name);
            int role = (int)e.Role, kit = (int)e.Kit, seat = e.Seat;
            s.Byte(ref role);
            s.Byte(ref kit);
            s.Byte(ref e.Weapon);
            s.Byte(ref e.Ability);
            s.Byte(ref e.Wild);
            s.Byte(ref e.Ult);
            s.Bool(ref e.Ready);
            s.SByte(ref seat);
            e.Role = (Role)role;
            e.Kit = (Kit)kit;
            e.Seat = seat;
            SyncCosmetics(w, r, e, ref e.PerkIds, false);
        }

        /// A seat's rank, cosmetics, perks and public records, both ways: every seat's in Msg.Lobby (host -> all, the rank
        /// as a short, the perks it will bring) and your own in Msg.Cosmetics (client -> host, the rank as an int, the perks
        /// you picked). Pass the writer or the reader, the other null. Reading clamps what a peer could send out of range
        /// (the host also checks they own what they equip, Msg.Cosmetics).
        static void SyncCosmetics(BinaryWriter w, BinaryReader r, LobbyEntry e, ref PerkId[] perks, bool wideRank)
        {
            var s = r != null ? new NetSync(r) : new NetSync(w);
            if (wideRank)
                s.Int(ref e.Rank);
            else
                s.Short(ref e.Rank);
            s.Byte(ref e.Frame);
            s.Byte(ref e.Trail);
            s.Byte(ref e.CardBg);
            s.Byte(ref e.NameFx);
            s.Byte(ref e.XpPct);
            int best = e.BestWave;
            s.Short(ref best);
            s.Int(ref e.Kills);
            s.Int(ref e.BossKills);
            if (r == null)
            {
                w.Write((byte)perks.Length);
                foreach (var id in perks)
                    w.Write((byte)id);
                WriteSkins(w, e.Skins);
                WriteVgChain(w, e.Chain);
                return;
            }
            e.Rank = Math.Max(1, Math.Min(Arena.Rank.MaxRank, e.Rank));
            e.XpPct = (byte)Math.Min(100, (int)e.XpPct);
            e.BestWave = (short)Math.Max(0, Math.Min(9999, best));
            e.Kills = Math.Max(0, e.Kills);
            e.BossKills = Math.Max(0, e.BossKills);
            var perkBytes = new List<byte>();
            for (int pn = r.ReadByte(); pn > 0; pn--)
                perkBytes.Add(r.ReadByte());
            perks = Perks.Sanitize(perkBytes);
            e.Skins = ReadSkins(r);
            e.Chain = ReadVgChain(r);
        }

        /// Counts the host's lobby broadcasts: anything that reads the lobby every tick can skip the work while it's unchanged (SyncPractice).
        public int LobbyRev { get; private set; }

        void BroadcastLobby()
        {
            LobbyRev++;
            SyncOwnCosmetics();
            foreach (var le in Lobby.Values)
                le.PerkIds = ShownPerks(le);
            SyncAvatars();  // (a new arrival gets a spot, and the next position broadcast tells everyone)
            var w = Proto.Begin(Msg.Lobby);
            w.Write((byte)Lobby.Count);
            foreach (var e in Lobby.Values)
                SyncLobbyEntry(w, null, e);
            w.Write((int)Modifiers);
            Diff.Write(w);
            w.Write((byte)Mode);
            w.Write((byte)HuntBoss);
            w.Write(HuntMapMode);
            w.Write(HuntLong);
            // Continuing a saved run: its seats, so everyone's lobby can show them.
            w.Write(Resume != null);
            if (Resume != null)
            {
                w.Write(Resume.Wave);
                w.Write(Resume.Endless);
                w.Write(Resume.IsHunt);  // a hunt's checkpoint: the lobby plays the Boss Hunt, not the Campaign
                w.Write((byte)Resume.Seats.Count);
                foreach (var s in Resume.Seats)
                {
                    w.Write(s.Name);
                    w.Write((byte)s.Role);
                    w.Write((byte)s.Kit);
                    w.Write((byte)s.Weapon);
                    w.Write((byte)s.Ability);
                    w.Write((byte)s.Wild);
                    w.Write((byte)s.Ult);
                    w.Write(s.Level);
                }
            }
            Broadcast(Proto.End(w));
        }

        // --- Lobby mode ------------------------------------------------------------

        /// Host: the lobby's mode (GameMode.cs).
        public void SetMode(GameMode mode)
        {
            if (!IsHost || Game.InRun || mode == GameMode.None || mode == GameMode.Hangout)  // (the Hangout is hidden: HangoutGame.cs opens it, the carousel never picks it)
                return;
            Mode = mode;
            if (Game.Profile != null && Resume == null && QuickDefault && mode != GameMode.CellEditor)  // (a dev mode is never the next lobby's)
            {
                Game.Profile.LastMode = ModeDef.For(mode).Key;
                Game.Profile.Save();
            }
            foreach (var e in Lobby.Values)
                e.Ready = false;  // what you're readying up for changed
            BroadcastLobby();
        }

        /// Host: which boss the Boss Hunt is for (only one the host has unlocked).
        public void SetHuntBoss(EnemyType boss)
        {
            var h = Hunts.Get(boss);
            if (!IsHost || Game.InRun || h == null || !Hunts.Available(h, Game.Profile) || HuntBoss == boss)
                return;
            HuntBoss = boss;
            foreach (var e in Lobby.Values)
                e.Ready = false;
            BroadcastLobby();
        }

        /// Host: play the Boss Hunt as a hunt map (a route you vote on) or as the ten fixed waves.
        public void SetHuntMapMode(bool on)
        {
            if (!IsHost || Game.InRun || HuntMapMode == on)
                return;
            HuntMapMode = on;
            foreach (var e in Lobby.Values)
                e.Ready = false;
            BroadcastLobby();
        }

        /// Host: the long Boss Hunt (20 steps) or the short one (10).
        public void SetHuntLong(bool on)
        {
            if (!IsHost || Game.InRun || HuntLong == on)
                return;
            HuntLong = on;
            foreach (var e in Lobby.Values)
                e.Ready = false;
            BroadcastLobby();
        }

        /// The lobby's settings into the match about to start, the same on the host (StartMatch) and on a client (Msg.Start).
        void ApplyMatchSetup()
        {
            Game.Hunt = LobbyHunt;  // Hunts.cs
            Game.HuntMapOn = Game.Hunt != null && HuntMapMode;  // HuntMapGame.cs
            Game.HuntLength = HuntLong ? Hunts.LongLength : Hunts.Length;
            Game.Mods = Modifiers;
            Game.Diff = Diff.Copy();
        }

        /// The hunt the lobby is set up for, if the host can play it (null: not a hunt, or not unlocked).
        public HuntDef LobbyHunt
        {
            get
            {
                var h = HuntMode ? Hunts.Get(HuntBoss) : null;
                return h != null && (!IsHost || Hunts.Available(h, Game.Profile)) ? h : null;
            }
        }

        /// Host: turn a run modifier on or off. Everyone's Ready is taken back, since the run changed.
        public void SetModifier(RunMod mod, bool on)
        {
            if (!IsHost || Game.InRun || Resume != null)
                return;  // (a continued run keeps the modifiers it was saved with)
            Modifiers = on ? Modifiers | mod : Modifiers & ~mod;
            foreach (var e in Lobby.Values)
                e.Ready = false;
            BroadcastLobby();
        }

        /// Host: pick a difficulty preset, or Custom (which starts from the numbers you have). Ready is taken back.
        public void SetDifficulty(DifficultyLevel level)
        {
            if (!IsHost || Game.InRun || Resume != null || Diff.Level == level)
                return;  // (a continued run keeps the difficulty it was saved with)
            Diff.SetLevel(level);
            DifficultyChanged();
        }

        /// Host: set one difficulty number (the run becomes Custom).
        public void SetDifficultyKnob(DiffKnob k, float v)
        {
            if (!IsHost || Game.InRun || Resume != null)
                return;
            var before = Diff.Copy();
            Diff.Set(k, v);
            if (!Diff.SameAs(before))
                DifficultyChanged();
        }

        void DifficultyChanged()
        {
            foreach (var e in Lobby.Values)
                e.Ready = false;
            BroadcastLobby();
        }

        /// From the lobby the run only starts once everyone is ready ("Play again" after
        /// a run starts straight away; AutoStart is for tests).
        public void StartMatch()
        {
            if (!IsHost)
                return;
            if (Screen == AppScreen.Lobby && AutoStart == 0 && !AllReady)
                return;
            if (TrainingMode)
            {
                Status = "Training starts from a drill on its page";
                return;
            }
            if (HuntMode && LobbyHunt == null)
            {
                Status = "That Boss Hunt is locked: beat the boss in a run first";
                return;
            }
            Game.SettleRetry();  // a retry left untaken ends the old run now, before the new one's start goes out (Checkpoints.cs)
            foreach (var e in Lobby.Values)
                e.Ready = false;  // ready up again next time you're back in the lobby
            ApplyMatchSetup();
            int startWave = StartWave;
            if (Game.Hunt != null)
                StartWave = 1;  // a hunt's own ten waves (put back below)
            if (Resume != null)
            {
                // Continuing a saved run: from the next wave, each player in their seat (unclaimed seats stay out).
                Game.ResumeFrom = Resume;
                Game.ResumeSeats.Clear();
                foreach (var e in Lobby.Values)
                    if (e.Seat >= 0)
                        Game.ResumeSeats[e.Id] = e.Seat;
                foreach (var e in Game.RetryAway)
                    Game.ResumeSeats[e.Id] = e.Seat;  // (a retry: away at the wipe, still seated: Session.RetryRun)
                StartWave = Resume.Wave + 1;
                Resume = null;  // back in the lobby afterwards, it's a fresh run
            }
            Game.HostStart();
            StartWave = startWave;
            foreach (var e in Lobby.Values)
                e.Seat = -1;
        }

        /// Counts the host's "back to the lobby" calls this game has heard (its own or over the network). The screen notices
        /// it going up and plays the beam-out (Recall.cs), and the host calls ReturnToLobby once that's done.
        public int Recalls;

        /// The host taking everyone back to the lobby, the long way: the beam-out first on every screen.
        public void StartRecall()
        {
            if (!IsHost)
                return;
            Broadcast(Proto.End(Proto.Begin(Msg.Recall)));
            Recalls++;
        }

        public void ReturnToLobby()
        {
            if (!IsHost)
                return;
            Broadcast(Proto.End(Proto.Begin(Msg.ToLobby)));
            EndRunToLobby();
            foreach (var e in Lobby.Values)
                e.Ready = false;
            BroadcastLobby();
        }

        /// The run is over: back to the lobby screen (the host's ReturnToLobby, a client's Msg.ToLobby).
        void EndRunToLobby()
        {
            Game.Stop();
            Game.Hunt = null;
            Game.Quick = false;
            Screen = AppScreen.Lobby;
        }

        public void RequestWeapon(int weapon)
        {
            if (IsHost)
            {
                SetWeapon(1, weapon);
            }
            else
            {
                var w = Proto.Begin(Msg.WeaponRequest);
                w.Write((byte)weapon);
                SendToHost(Proto.End(w));
            }
        }

        public void RequestKit(Kit kit)
        {
            if (IsHost)
            {
                SetKit(1, (int)kit);
            }
            else
            {
                var w = Proto.Begin(Msg.KitRequest);
                w.Write((byte)kit);
                SendToHost(Proto.End(w));
            }
        }

        /// Pick a key on the lobby's Ultimate row (0 = the default ultimate).
        public void RequestUlt(int ult)
        {
            if (IsHost)
            {
                SetUlt(1, ult);
            }
            else
            {
                var w = Proto.Begin(Msg.UltRequest);
                w.Write((byte)ult);
                SendToHost(Proto.End(w));
            }
        }

        public void RequestAbility(int ability)
        {
            if (IsHost)
            {
                SetAbility(1, ability);
            }
            else
            {
                var w = Proto.Begin(Msg.AbilityRequest);
                w.Write((byte)ability);
                SendToHost(Proto.End(w));
            }
        }

        /// A Wildcard's whole loadout: weapon and 1st ability (0-17: kit * 3 + choice), and Wildcard ability (same; it starts on the 2nd ability key).
        public void RequestWildcard(int weapon, int ability, int second)
        {
            if (IsHost)
            {
                SetWildcard(1, weapon, ability, second);
            }
            else
            {
                var w = Proto.Begin(Msg.WildcardRequest);
                w.Write((byte)weapon);
                w.Write((byte)ability);
                w.Write((byte)second);
                SendToHost(Proto.End(w));
            }
        }

        public void RequestRole(Role role)
        {
            if (IsHost)
            {
                SetRole(1, (int)role);
            }
            else
            {
                var w = Proto.Begin(Msg.RoleRequest);
                w.Write((byte)role);
                SendToHost(Proto.End(w));
            }
        }

        // --- Client side -------------------------------------------------------

        void HandleClientEvent(NetEvent ev)
        {
            switch (ev.Type)
            {
                case NetEventType.Connected:
                {
                    Connecting = false;
                    Status = "";
                    var w = Proto.Begin(Msg.Hello);
                    w.Write(Version);
                    w.Write(IdsHash);
                    w.Write(joinName);
                    w.Write((byte)joinRole);
                    w.Write((byte)joinWeapon);
                    w.Write((byte)joinAbility);
                    w.Write((byte)joinKit);
                    w.Write((byte)joinWild);
                    w.Write((byte)joinUlt);
                    SendToHost(Proto.End(w));
                    awaitingWelcome = true;
                    helloSentAt = DateTime.UtcNow;
                    break;
                }
                case NetEventType.ConnectFailed:
                    Leave(joinFriend != null ? "Couldn't reach " + joinFriend + " over Steam. They need the game open with their lobby up, and you have to be Steam friends."
                        : "Could not connect to " + joinAddress + ":" + Port + ". Check the address and port, and that the host is in the lobby. " +
                          "Over the internet the host's router must forward port " + Port + " (TCP) to their computer, and their firewall must let the game in.");
                    break;
                case NetEventType.Disconnected:
                    Leave(Game.InRun ? "Lost the connection to the host. Join again with the same name to take your place back in the run."
                        : "Lost the connection to the host.");
                    break;
                case NetEventType.Data:
                    try
                    {
                        HandleClientMessage(MessageReader(ev));
                    }
                    catch (Exception e) when (Garbled(e))
                    {
                        Leave("Couldn't understand the host's game. Make sure you're both on the same version (you're on " + VersionText + ").");
                    }
                    break;
            }
        }

        void HandleClientMessage(BinaryReader r)
        {
            var type = (Msg)r.ReadByte();
            switch (type)
            {
                case Msg.Welcome:
                    MyId = r.ReadInt32();
                    awaitingWelcome = false;
                    ShareCosmetics();
                    break;
                case Msg.Reject:
                    Leave(r.ReadString());
                    break;
                case Msg.Goodbye:
                    Leave(r.ReadString());
                    break;
                case Msg.Rejoin:  // back in the run we dropped out of (Rejoin.cs)
                    ClientRejoin(r);
                    break;
                case Msg.LobbyPos:
                    ClientAvatarPositions(r);
                    break;
                case Msg.LobbyShot:
                    ClientLobbyShot(r);
                    break;
                case Msg.LobbyAbility:
                    ClientLobbyAbility(r);
                    break;
                case Msg.Lobby:
                {
                    Lobby.Clear();
                    int n = r.ReadByte();
                    for (int i = 0; i < n; i++)
                    {
                        var e = new LobbyEntry();
                        SyncLobbyEntry(null, r, e);
                        Lobby[e.Id] = e;
                    }
                    SyncAvatars();
                    Modifiers = (RunMod)r.ReadInt32();
                    Diff = Difficulty.Read(r);
                    Mode = (GameMode)r.ReadByte();
                    HuntBoss = (EnemyType)r.ReadByte();
                    HuntMapMode = r.ReadBoolean();
                    HuntLong = r.ReadBoolean();
                    Resume = null;
                    if (r.ReadBoolean())
                    {
                        Resume = new RunSave { Wave = r.ReadInt32(), Endless = r.ReadBoolean(), IsHunt = r.ReadBoolean(), Mods = Modifiers, Diff = Diff.Copy() };
                        int seats = r.ReadByte();
                        for (int i = 0; i < seats; i++)
                        {
                            var s = new SeatSave { Name = r.ReadString(), Role = (Role)r.ReadByte(), Kit = (Kit)r.ReadByte(), Weapon = r.ReadByte(), Ability = r.ReadByte() };
                            s.Wild = r.ReadByte();
                            s.Ult = r.ReadByte();
                            s.Level = r.ReadInt32();
                            Resume.Seats.Add(s);
                        }
                    }
                    if (!Game.InRun)
                        Screen = AppScreen.Lobby;
                    break;
                }
                case Msg.Emote:
                {
                    int who = r.ReadInt32();
                    Emotes[who] = new EmoteShow { Index = r.ReadByte(), At = Clock };
                    break;
                }
                case Msg.PingMark:
                {
                    int owner = r.ReadInt32();
                    byte kind = r.ReadByte();
                    float px = r.ReadSingle(), py = r.ReadSingle();
                    int target = r.ReadInt32();
                    if (kind <= (byte)PingKind.Go && Finite(new V2(px, py)))
                        AddPing(owner, (PingKind)kind, new V2(px, py), target);
                    break;
                }
                case Msg.Chat:
                {
                    int who = r.ReadInt32();
                    string name = r.ReadString();
                    AddChat(who, name.Length > 24 ? name.Substring(0, 24) : name, CleanChat(r.ReadString()));
                    break;
                }
                case Msg.Recall:
                    Recalls++;
                    break;
                case Msg.RoomGuards:
                    Game.OnRoomGuards(r);  // BuffRooms.cs
                    break;
                case Msg.ToLobby:
                    EndRunToLobby();
                    ShareCosmetics();  // the run may have raised the rank
                    break;
                case Msg.Start:
                    ApplyMatchSetup();
                    Game.OnHostMessage(type, r);
                    if (!Game.HangoutOn)
                        Resume = null;  // (Practice keeps the lobby as it is, a saved run's seats too: HangoutGame.cs)
                    break;
                default:
                    Game.OnHostMessage(type, r);
                    break;
            }
        }
    }
}
