using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// A buff room's id, kept in its `ExpansionRoom.Mini` (new values at the end: saves and the wire hold the number).
    public enum BuffRoomId : byte { None, Foundry, ServerRoom, Bunker, Infirmary, Mint, Academy, Treasury, LootRoom }

    /// What the buff rooms do (Docs/BuffRooms.md, owner Dec 26 2026): each one that's on gives the whole team its buff and its downside, everywhere,
    /// until the map resets. Copies add up in full (three Foundries: +60%) and never multiply each other; whatever is reduced is divided, so no
    /// stack reaches zero. Every number is here.
    public static class BuffRooms
    {
        public const float FoundryDamage = 0.20f, FoundryHurt = 0.08f;       // damage dealt; damage taken
        public const float ServerRecharge = 0.20f, ServerFire = 0.05f;       // abilities recharge faster; weapons fire slower
        public const float BunkerTough = 0.20f, BunkerSlow = 0.02f;          // toughness; speed lost (3% ate the toughness: bots with six Bunkers lost as much health as with none)
        public const float InfirmaryHeal = 0.20f, InfirmaryOrbs = 0.25f;     // share of max health a cleared wave heals; health orbs heal less
        public const float MintVectors = 0.25f;                              // vectors from waves and pickups (downside: MintElites)
        public const int MintElites = 1;                                     // extra elites a wave
        public const float AcademyXp = 0.25f, AcademyHp = 0.06f;             // XP; regular enemies' health
        public const int TreasuryEvery = 2;                                  // a chest each time this many waves are cleared
        public const float TreasuryCrowd = 0.10f;                            // waves this much bigger
        public const int LootChests = 3;                                     // a Loot Room's chests (one always an Upgrade chest)
        public const int GuardCount = 15;                                    // a guarded room's guards (a tier I mystery room's pack)

        public static readonly int Count = Enum.GetValues(typeof(BuffRoomId)).Length;

        /// n copies' share: +share each.
        public static float Up(float share, int n) => 1f + share * n;
        /// n copies of a "less" or "slower": divided, so it never reaches zero.
        public static float Down(float share, int n) => 1f / (1f + share * n);

        /// The rooms that change a player's stats (Game.Recalc, on every peer). `on`: how many of each room are on, by BuffRoomId.
        public static void Apply(int[] on, Stats s)
        {
            int foundry = on[(int)BuffRoomId.Foundry], server = on[(int)BuffRoomId.ServerRoom], bunker = on[(int)BuffRoomId.Bunker];
            s.DmgMult *= Up(FoundryDamage, foundry);
            s.DamageTaken *= Up(FoundryHurt, foundry) * Down(BunkerTough, bunker);
            s.CdMult *= Down(ServerRecharge, server);
            s.FireRateMult *= Down(ServerFire, server);
            s.SpeedMult *= Down(BunkerSlow, bunker);
            s.OrbHealMult *= Down(InfirmaryOrbs, on[(int)BuffRoomId.Infirmary]);
            s.XpMult *= Up(AcademyXp, on[(int)BuffRoomId.Academy]);
        }

        /// How much of a build's power (BuildPower.cs) comes from these rooms: taken out again before a boss's health is set, so a boss doesn't
        /// grow with your Foundries.
        public static float Power(int[] on) => Up(FoundryDamage, on[(int)BuffRoomId.Foundry]) * Down(ServerFire, on[(int)BuffRoomId.ServerRoom]);
    }

    public static partial class Expansion
    {
        public const float MachineClear = 85f;  // the clear floor a buff room's machine wants round its middle

        /// A room whose guards must fall: a buff room, or a relic room a player placed. It's on (`ExpansionRoom.On`) once they have.
        public static bool Guarded(ExpansionRoom r)
            => r.Kind == RoomKind.Buff || r.Kind == RoomKind.Node && !r.Floating && r.Owner != 0 && r.Mini == (byte)NodeKind.Relic + 1;
    }

    public partial class Game
    {
        /// How many of each buff room are on, by BuffRoomId (every game: read off the synced rooms each tick, NoteBuffRooms).
        public readonly int[] BuffRoomsOn = new int[BuffRooms.Count];
        readonly int[] buffRoomsNow = new int[BuffRooms.Count];

        public int BuffCount(BuffRoomId id) => BuffRoomsOn[(int)id];

        /// Every game, for the look: when each room turned on (AnimT, by its corner), and which turned on last.
        public readonly Dictionary<long, float> BuffOnAt = new Dictionary<long, float>();
        public BuffRoomId BuffOnLast;
        public float BuffOnLastAt = -99f;
        public static long RoomKey(ExpansionRoom r) => ((long)r.X << 32) ^ (uint)r.Y;

        /// Every game, each tick: counts the rooms that are on; when that changes, everyone's stats are worked out again.
        void NoteBuffRooms()
        {
            Array.Clear(buffRoomsNow, 0, buffRoomsNow.Length);
            foreach (var r in Expanded)
                if (r.Kind == Arena.RoomKind.Buff && r.On && r.Mini < buffRoomsNow.Length)
                    buffRoomsNow[r.Mini]++;
            bool changed = false;
            for (int i = 0; i < buffRoomsNow.Length; i++)
            {
                changed |= BuffRoomsOn[i] != buffRoomsNow[i];
                BuffRoomsOn[i] = buffRoomsNow[i];
            }
            if (changed)
                foreach (var p in Players.Values)
                    Recalc(p);
        }

        /// Every game: a room turned on (the look's clock: BuffRoomLook.cs).
        void NoteRoomOn(ExpansionRoom r)
        {
            BuffOnAt[RoomKey(r)] = AnimT;
            if (r.Kind != Arena.RoomKind.Buff)
                return;
            BuffOnLast = (BuffRoomId)r.Mini;
            BuffOnLastAt = AnimT;
        }

        // --- The guards (host) ----------------------------------------------------------------------------------------

        /// How many guards of room i (its index in Expanded) are still to beat, on every machine; 0 once it's on.
        public int GuardsLeft(int i) => i >= 0 && i < Expanded.Count ? Expanded[i].Guards : 0;

        /// Host: this many of room i's guards are still to beat; every game is told (the look's count: BuffRoomLook.cs).
        void SetGuards(int i, int n)
        {
            var r = Expanded[i];
            if (r.Guards == n)
                return;
            r.Guards = (byte)Math.Min(255, n);
            Expanded[i] = r;
            var w = Proto.Begin(Msg.RoomGuards);
            w.Write((ushort)i);
            w.Write(r.Guards);
            session.Broadcast(Proto.End(w));
        }

        internal void OnRoomGuards(BinaryReader r)
        {
            int i = r.ReadUInt16();
            byte n = r.ReadByte();
            if (i >= Expanded.Count)
                return;
            var room = Expanded[i];
            room.Guards = n;
            Expanded[i] = room;
        }

        /// Host: room i's guards stand in it: the enemies its cell's design places, else a pack of the faction's basic enemy round the machine
        /// (`n` of them: BuffRooms.GuardCount, or those still left when some went without a fight). Asleep until the room opens or is seen.
        void PlantGuards(int i, int n, bool asleep)
        {
            var r = Expanded[i];
            var one = new List<ExpansionRoom> { r };
            bool fresh = n < 0;
            var made = fresh ? PlantedIn(one, () => PlantSetSpawns(one)) : new List<Enemy>();
            if (made.Count == 0)
            {
                var plans = CellLayouts.Plans(Expanded);
                var mid = new V2((r.X + r.X1) / 2f, (r.Y + r.Y1) / 2f);
                var type = MysteryPackType();
                int count = fresh ? BuffRooms.GuardCount : n, inner = Math.Min(count, 6);
                for (int k = 0; k < count; k++)
                {
                    bool near = k < inner;
                    float a = MathX.Tau * (near ? k / (float)inner : (k - inner) / (float)(count - inner)) + 0.3f;
                    var e = SpawnEnemyAt(type, CellLayouts.Clear(mid + V2.FromAngle(a) * (near ? 170f : 250f), mid, plans), asleep ? 0f : 0.7f, 0);
                    e.Facing = a;
                    e.Dormant = true;
                    made.Add(e);
                }
            }
            var def = RoomCards.OfRoom(r);
            if (fresh && def != null && def.Elites > 0)
                MakeElites(made, def.Elites);
            foreach (var e in made)
            {
                e.GuardOf = i + 1;
                if (!asleep)
                    e.Dormant = false;
            }
            SetGuards(i, made.Count);
            DoLog(made.Count + " guards " + (asleep ? "wait" : "stand") + " in the " + (def != null ? def.Name : "room"));
        }

        /// Host, as a regular wave starts (after the arriving rooms open): every guarded room that isn't on yet has its guards up and awake. Ones
        /// that went without a fight (a continued run, a boss wave, a room kept through the reset) are put back.
        void RaiseGuards()
        {
            if (!IsHost || !ExpandingOn || BossSlot)
                return;
            for (int i = 0; i < Expanded.Count; i++)
            {
                var r = Expanded[i];
                if (!Expansion.Guarded(r) || r.On || r.Arriving || r.Floating)
                    continue;
                int up = 0;
                foreach (var e in Enemies.Values)
                    if (e.GuardOf == i + 1 && e.Hp > 0f)
                    {
                        e.Dormant = false;
                        up++;
                    }
                int left = r.Guards;
                if (left == 0 && up == 0)
                    PlantGuards(i, -1, false);
                else if (left > up)
                {
                    PlantGuards(i, left - up, false);
                    SetGuards(i, left);
                }
            }
        }

        /// Host, from EnemyDied: one of a room's guards is down; the last one turns the room on.
        void GuardDown(Enemy e)
        {
            int i = e.GuardOf - 1;
            int left = GuardsLeft(i);
            if (left == 0)
                return;
            if (left > 1)
                SetGuards(i, left - 1);
            else if (Expansion.Guarded(Expanded[i]) && !Expanded[i].On)
                TurnRoomOn(i);
        }

        /// Host: room i is on: its buff and its downside start together (a Loot Room: its chests come up; a relic room: its relic is safe to take).
        internal void TurnRoomOn(int i)
        {
            var r = Expanded[i];
            r.On = true;
            r.Guards = 0;
            Expanded[i] = r;
            NoteRoomOn(r);
            NoteBuffRooms();
            var def = RoomCards.OfRoom(r);
            DoLog("the " + (def != null ? def.Name : "room") + " is on");
            if (def != null)
                BroadcastFx(FxKind.Ring, r.Kind == Arena.RoomKind.Buff ? CurrentWorld.Areas[i + 1].Spot : new V2((r.X + r.X1) / 2f, (r.Y + r.Y1) / 2f), def.Ink, 420f, 0.9f, Sfx.LevelUp);
            if (r.Kind == Arena.RoomKind.Buff && r.Mini == (byte)BuffRoomId.LootRoom)
                PlaceLootRoomChests(r);
            BroadcastExpansion();
        }

        // --- What the rooms pay (host) --------------------------------------------------------------------------------

        /// A Loot Room's chests: at the chest spots its design places, else in a row across the middle; the first is always an Upgrade chest, the
        /// others rolled by rarity.
        void PlaceLootRoomChests(ExpansionRoom r)
        {
            var roll = new DetRandom(expandSeed * 59 + r.X * 11 + r.Y * 17 + Wave);
            var set = SetChestsIn(new List<ExpansionRoom> { r }, Expanded);
            var mid = new V2((r.X + r.X1) / 2f, (r.Y + r.Y1) / 2f);
            var taken = new List<V2>();
            for (int k = 0; k < BuffRooms.LootChests; k++)
            {
                var kind = k == 0 ? ChestKind.Upgrade : Expansion.RollChestKind(roll);
                V2 at = k < set.Count ? set[k].At : ClearSpot(mid + new V2((k - 1) * 170f, 0f), r, taken);
                taken.Add(at);
                AddClearChest(at, "Loot Room", kind);
            }
        }

        /// Host, as a wave is cleared (every BuffRooms.TreasuryEvery-th): each Treasury that's on puts up a free chest. An opened one's place is
        /// used again; one with nowhere left to stand waits for you to open some.
        void PayTreasuries()
        {
            if (!IsHost || !ExpandingOn || BuffCount(BuffRoomId.Treasury) == 0 || ShownWave % BuffRooms.TreasuryEvery != 0 || BossSlot && MapResetOn)
                return;
            foreach (var r in Expanded.ToArray())
            {
                if (r.Kind != Arena.RoomKind.Buff || !r.On || r.Mini != (byte)BuffRoomId.Treasury)
                    continue;
                var roll = new DetRandom(expandSeed * 61 + r.X * 11 + r.Y * 17 + Wave * 2 + Leg);
                var kind = Expansion.RollChestKind(roll);
                var taken = new List<V2>();
                int again = -1;
                for (int i = 0; i < Nodes.Count; i++)
                    if (Nodes[i].Kind == NodeKind.Chest && Expansion.NodeEncloses(r, Nodes[i]))
                    {
                        taken.Add(Nodes[i].Pos);
                        if (Nodes[i].Spent && again < 0)
                            again = i;
                    }
                if (again >= 0)
                {
                    var nd = Nodes[again];
                    nd.Spent = false;
                    nd.Rule = (byte)((int)kind + 1);
                    Nodes[again] = nd;
                    DoLog("the Treasury puts up a " + kind + " chest");
                    TickNodes();
                    continue;
                }
                if (taken.Count >= 4)
                    continue;
                var mid = new V2((r.X + r.X1) / 2f, (r.Y + r.Y1) / 2f);
                int c = taken.Count;
                AddClearChest(ClearSpot(mid + new V2(c == 0 || c == 3 ? -230f : 230f, c < 2 ? -230f : 230f), r, taken), "Treasury", kind);
            }
        }

        /// Host, as a wave is cleared: each Infirmary heals everyone, their wound first.
        void InfirmaryHeals(Player p)
        {
            float heal = p.MaxHp * BuffRooms.InfirmaryHeal * BuffCount(BuffRoomId.Infirmary);
            if (heal <= 0f || p.Downed)
                return;
            float wound = Math.Min(p.Wound, heal);
            p.Wound -= wound;
            p.Hp = Math.Max(p.Hp, Math.Min(p.HealCap, p.Hp + heal - wound));
        }

        /// The Mints' share on top of vectors gained (part-vectors carried to the next gain, as Draftsman's are).
        int MintShare(Player p, int n)
        {
            int mints = BuffCount(BuffRoomId.Mint);
            if (n <= 0 || mints == 0)
                return n;
            float more = n * BuffRooms.MintVectors * mints + p.MintCarry;
            int whole = (int)Math.Floor(more);
            p.MintCarry = more - whole;
            return n + whole;
        }

        int mintElites, mintSkips;  // host: the extra elites the Mints still owe this wave, and the enemies let by since the last

        /// Host, as a regular wave is built: the Mints' extra elites.
        void OweMintElites()
        {
            mintElites = BuffCount(BuffRoomId.Mint) * BuffRooms.MintElites;
            mintSkips = 0;
        }

        /// This enemy is one of the Mints' extra elites: every third one to come in, till they're all here.
        bool MintElite(EnemyDef d)
        {
            if (mintElites <= 0 || BossSlot || d.IsBoss || d.Mini || ++mintSkips < 3)
                return false;
            mintSkips = 0;
            mintElites--;
            return true;
        }

        // --- A clear spot (owner Dec 26: a sure chest always has somewhere to stand) -------------------------------------

        /// The spot nearest `want` in this room that's off its walls, pits and doorways and apart from the spots taken (`want` itself if none is).
        internal V2 ClearSpot(V2 want, ExpansionRoom r, IList<V2> taken) => CellLayouts.ClearSpot(want, r, CellLayouts.Plans(Expanded), taken);

        /// Host: a chest of this kind stands right here (not moved to the middle of its cell).
        void AddClearChest(V2 at, string what, ChestKind kind) => AddRoomChestNode(at, what, kind, true);
    }
}
