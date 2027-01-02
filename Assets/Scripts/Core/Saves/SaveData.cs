using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Arena
{
    /// One player's seat in a saved run: their loadout and everything they've earned so far.
    public class SeatSave
    {
        public string Name = "Player";
        public Role Role;
        public Kit Kit;
        public int Weapon, Ability, Wild;
        public int Ult;  // the Ultimate row's key (LobbyEntry.Ult; 0 the default ultimate)
        public readonly List<string> Taken = new List<string>();   // upgrade names, in the order picked
        public readonly string[] CardAbilities = { "", "", "" };        // the 2nd, 3rd and 4th abilities (by name)
        public readonly List<string> Perks = new List<string>();  // the perks they brought (by name; a continued run can't change them)
        public readonly List<string> PerksSpent = new List<string>();  // the once-a-run perks already used (Death's Door, First Light: BossPerks.cs)
        public int Level = 1, Rerolls;
        public int LegacyGold;  // a save from before one currency (Docs/OneCurrency.md): its gold, loaded as vectors (Game.GoldToVectors); never written
        public RelicId Relic = RelicId.None;  // the relic slot (Relics.cs)
        public ulong ShrinesUsed;  // the health shrines they've used (Shrines.cs)
        public float OverHp;       // and the health past max one gave them
        public float Wound;        // their wound (Combat.cs: carried across waves)
        public float Xp, HpFrac = 1f;
        public bool ReviveToken;
        public readonly Dictionary<string, float> Mastery = new Dictionary<string, float>();  // ability name -> XP
        public RunStats Run = new RunStats();
        public float Flow;  // their Flow meter (Flow.cs)
        // The seat's vectors (the one currency) and its shop room shelf (kept until the next boss cycle).
        public int Vectors = -1, MapSpent;  // MapSpent: vectors spent on this map (MapReset.cs); Vectors -1: not saved (an old save from another arena)
        public readonly List<string> Shelf = new List<string>();   // upgrade names by slot, "" for an empty slot
        public int ShelfSold, Restocks;
        public readonly int[] Stash = new int[Market.Count];       // Black Market buys not yet placed, by BuildKind
        public readonly List<int> Hand = new List<int>();          // room cards held (Piece values, Pieces.cs)

        /// "Tank Knight, level 12" for lists.
        public string Summary => Role + " " + Defs.KitName(Kit) + ", level " + Level;
    }

    /// A run saved between waves (the host's copy): resuming starts the next wave with everyone's upgrades, levels,
    /// mastery and gold back. Written as plain "key value" lines, with upgrades and abilities by name, so a save
    /// keeps working when the game's lists grow or get reordered (anything no longer in the game is skipped).
    public class RunSave
    {
        /// A room kind retired since the save was made, as it is now (Dec 2: the Black Market's room is the Arms Dealer's, the
        /// Builder Shop's the shop room's), so an old map still has its vendors.
        static RoomKind CurrentRoomKind(RoomKind k) => k == RoomKind.BlackMarket ? RoomKind.Arms : k == RoomKind.Builder ? RoomKind.Shop : k;

        public const int FormatVersion = 2;  // 2: an "end" line closes the file (a save without it, cut short, isn't loaded)

        public string Id = "";        // its file name (without .run); a run keeps it from start to finish
        public DateTime SavedAt = DateTime.UtcNow;
        public int Wave;              // waves cleared: resuming starts wave Wave + 1 (or the boss after it, unless BossSlot)
        public bool BossSlot;
        public bool LongRun;          // a 100-wave Campaign (Hunts.cs); saves from before it are the old 50 waves
        public int LivesUsed;         // lives used so far (Checkpoints.cs)
        public int Cores, Carriers;   // Cores found so far and Core carriers spawned (CoreDrops.cs)
        public int Leg = 1;           // a Campaign: the leg of Wave that was cleared (0 first, 1 second)         // the boss after wave Wave was beaten (Hunts.cs); saves from before the boss slot: a multiple of 5 means yes
        // A Boss Hunt saved at its step-10 checkpoint (HuntMapGame.cs, Docs/LongHunt.md): the boss, length, map seed, clues and the cleared path.
        public bool IsHunt;
        public EnemyType HuntBoss;
        public int HuntLength, HuntSeed, HuntClues;
        public readonly List<int> HuntPath = new List<int>();
        public int Score;
        public RunMod Mods;
        public Difficulty Diff = new Difficulty();  // saves from before difficulties load as Normal
        public bool Endless, DevUsed;
        public float RunTime;
        public PathId CurrentPath, LastPath;
        public int PathFrom, PathTo;
        public readonly List<PathId> Route = new List<PathId>();
        public readonly List<SeatSave> Seats = new List<SeatSave>();

        // The Expanding arena (ExpansionGame.cs): the map the team built. A room's Owner is its drawer's seat + 1 here (0: none),
        // so it can go back to whoever takes that seat.
        public bool HasExpansion;
        public CoreLayoutId CoreLayout = CoreLayoutId.None;  // the core's floor plan (CoreLayouts.cs); None in older saves
        public int CoreLayoutsUsed;
        public bool KeepsakePending;  // left during the keepsake vote (MapReset.cs): it opens again on Continue
        public int ExpandSeed, FloatCycle = -1, MiniCycle = -2, MapNumber = 1;  // MapNumber: which map of the run (MapReset.cs); MiniCycle: the boss cycle whose mini-boss room is placed (-2: an older save)
        public readonly List<ExpansionRoom> Rooms = new List<ExpansionRoom>();
        public readonly Dictionary<int, string> Fog = new Dictionary<int, string>();  // room fog: a box's explored cells as hex (RoomFog.cs)
        public readonly List<WallCut> Cuts = new List<WallCut>();
        public readonly List<MapNode> Nodes = new List<MapNode>();
        public readonly List<PortalLink> Portals = new List<PortalLink>();
        public readonly List<PlacedBuild> Builds = new List<PlacedBuild>();  // the Black Market traps on the map
        public readonly List<RoomToken> Kits = new List<RoomToken>();

        /// "Wave 14 · 2 players · 23 min" for lists.
        public string Summary => IsHunt ? (Hunts.Get(HuntBoss) != null ? Hunts.Get(HuntBoss).Name : "Boss Hunt") + " · step " + Wave + " of " + HuntLength + " cleared · " + Seats.Count + (Seats.Count == 1 ? " player" : " players") + " · " + (int)(RunTime / 60f) + " min"
                                 : (Wave > 0 && Wave % 5 == 0 && !BossSlot && Leg == 1 ? "Boss " + ShownWave : "Wave " + (ShownWave + 1)) + (Endless ? " (endless)" : "") + " · " + Seats.Count + (Seats.Count == 1 ? " player" : " players")
                                 + " · " + (int)(RunTime / 60f) + " min" + LivesText;

        /// " · 2 lives" (the lives left, by the run's difficulty), or nothing for a run with none.
        string LivesText
        {
            get
            {
                int left = Math.Max(0, (int)Math.Round(Diff[DiffKnob.Lives]) - LivesUsed);
                return (int)Math.Round(Diff[DiffKnob.Lives]) <= 0 ? "" : " · " + left + (left == 1 ? " life" : " lives");
            }
        }

        /// The last wave cleared as the player saw it (1-100 in a Campaign).
        public int ShownWave => LongRun && Wave > 0 ? Wave * 2 - 1 + Leg : Wave;

        public static string NewId() => DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 4);

        public string ToText()
        {
            var sb = new StringBuilder();
            Line(sb, "arena-run", FormatVersion);
            Line(sb, "saved", SavedAt.ToString("o", CultureInfo.InvariantCulture));
            Line(sb, "wave", Wave);
            Line(sb, "slot", BossSlot ? 1 : 0);
            if (LongRun) Line(sb, "campaign", Leg);
            if (LivesUsed > 0) Line(sb, "lives", LivesUsed);
            if (Cores > 0) Line(sb, "cores", Cores);
            if (Carriers > 0) Line(sb, "carriers", Carriers);
            if (IsHunt)
            {
                Line(sb, "hunt", HuntBoss + " " + HuntLength + " " + HuntSeed + " " + HuntClues);
                Line(sb, "huntpath", string.Join(",", HuntPath));
            }
            Line(sb, "score", Score);
            Line(sb, "mods", (int)Mods);
            Line(sb, "difficulty", Diff.ToText());
            Line(sb, "endless", Endless ? 1 : 0);
            Line(sb, "dev", DevUsed ? 1 : 0);
            Line(sb, "time", RunTime);
            Line(sb, "path", CurrentPath + " " + PathFrom + " " + PathTo);
            Line(sb, "lastpath", LastPath);
            Line(sb, "route", string.Join(",", Route));
            if (HasExpansion)
            {
                Line(sb, "expand", ExpandSeed + " " + FloatCycle + " " + MapNumber + " " + (KeepsakePending ? 1 : 0) + " " + (int)CoreLayout + " " + CoreLayoutsUsed + " " + MiniCycle);
                foreach (var r in Rooms)
                    Line(sb, "room", string.Join(" ", new object[] { r.Parent, r.X, r.Y, r.W, r.H, r.Kind, r.Floor, r.Price, r.Owner, r.Floating ? 1 : 0, r.Piece, r.Surprise, r.Claimed ? 1 : 0, r.Mini, r.Unseen ? 1 : 0, r.OneWay ? 1 : 0, r.Tier, r.Sets, r.On ? 1 : 0, r.Roll }));
                foreach (var kv in Fog)
                    Line(sb, "fog", kv.Key + " " + kv.Value);
                foreach (var c in Cuts)
                    Line(sb, "cut", (c.Vertical ? 1 : 0) + " " + c.At + " " + c.From + " " + c.Till);
                foreach (var l in Portals)
                    Line(sb, "portal", l.AX + " " + l.AY + " " + l.BX + " " + l.BY);
                foreach (var b in Builds)
                    Line(sb, "build", b.Kind + " " + b.X + " " + b.Y + " " + b.Owner + " " + b.Waves);
                foreach (var k in Kits)
                    Line(sb, "kit", k.Kind + " " + k.Floor);
                foreach (var nd in Nodes)
                    Line(sb, "node", nd.Kind + " " + nd.X + " " + nd.Y + " " + (nd.Spent ? 1 : 0) + " " + nd.Rule + " 0 " + (nd.Hidden ? 1 : 0) + " " + nd.Drop);  // (field 5 was a rule node's Cleared; kept as 0 so older saves still line up)
            }
            foreach (var s in Seats)
            {
                sb.Append("seat\n");
                Line(sb, "name", s.Name);
                Line(sb, "class", s.Role + " " + s.Kit + " " + s.Weapon + " " + s.Ability + " " + s.Wild + " " + s.Ult + " " + WeaponName(s.Role, s.Kit, s.Weapon) + " " + AbilityName(s.Role, s.Kit, s.Ability));  // (the names: a slot number points at another weapon if a class's list changes)
                Line(sb, "level", s.Level);
                Line(sb, "xp", s.Xp);
                Line(sb, "rerolls", s.Rerolls);
                if (s.Relic != RelicId.None) Line(sb, "relic", s.Relic);
                if (s.Wound > 0f) Line(sb, "wound", F(s.Wound));
                if (s.ShrinesUsed != 0 || s.OverHp > 0f) Line(sb, "shrine", s.ShrinesUsed.ToString(CultureInfo.InvariantCulture) + " " + F(s.OverHp));
                Line(sb, "token", s.ReviveToken ? 1 : 0);
                Line(sb, "hp", s.HpFrac);
                Line(sb, "keys", string.Join(",", s.CardAbilities));
                if (s.Perks.Count > 0) Line(sb, "perks", string.Join(",", s.Perks));
                if (s.PerksSpent.Count > 0) Line(sb, "perksspent", string.Join(",", s.PerksSpent));
                if (s.Vectors >= 0) Line(sb, "vectors", s.Vectors + " 0 " + s.MapSpent);  // (the 0: where the retired vector cap stood)
                if (Array.Exists(s.Stash, n => n > 0)) Line(sb, "stash", string.Join(" ", s.Stash));
                if (s.Hand.Count > 0) Line(sb, "hand", string.Join(" ", s.Hand));
                if (s.Shelf.Count > 0)
                {
                    Line(sb, "shop", s.Restocks + " " + s.ShelfSold);
                    Line(sb, "shelf", string.Join(",", s.Shelf));
                }
                foreach (var t in s.Taken)
                    Line(sb, "upgrade", t);
                foreach (var kv in s.Mastery)
                    Line(sb, "mastery", kv.Key + " " + F(kv.Value));
                var r = s.Run;
                Line(sb, "stats", string.Join(" ", new[] { F(r.DamageDealt), F(r.DamageTaken), F(r.HealingDone), F(r.BiggestHit),
                    r.Kills.ToString(CultureInfo.InvariantCulture), r.EliteKills.ToString(CultureInfo.InvariantCulture), r.BossKills.ToString(CultureInfo.InvariantCulture),
                    r.Downs.ToString(CultureInfo.InvariantCulture), r.Revives.ToString(CultureInfo.InvariantCulture), r.ShotsFired.ToString(CultureInfo.InvariantCulture),
                    r.ShotsHit.ToString(CultureInfo.InvariantCulture), r.AbilitiesUsed.ToString(CultureInfo.InvariantCulture) }));
                Line(sb, "flow", string.Join(" ", new[] { F(s.Flow), F(r.FlowSum), F(r.FlowTime), r.PerfectDodges.ToString(CultureInfo.InvariantCulture),
                    r.PerfectParries.ToString(CultureInfo.InvariantCulture), r.Counters.ToString(CultureInfo.InvariantCulture) }));  // Flow.cs
                if (r.Grades.Count > 0) Line(sb, "grades", string.Join(",", r.Grades));  // BossGrades.cs
            }
            Line(sb, "end", 1);  // the last line: a save cut short (not all written when the power went) has none and isn't loaded
            return sb.ToString();
        }

        /// Reads a save; null if it isn't one. Unknown keys and values are skipped, so newer saves still mostly load.
        public static RunSave Parse(string text, string id = "")
        {
            var save = new RunSave { Id = id };
            SeatSave seat = null;
            bool header = false, sawSlot = false, sawEnd = false;
            int version = 0;
            foreach (var raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    continue;
                int sp = line.IndexOf(' ');
                string key = sp < 0 ? line : line.Substring(0, sp), val = sp < 0 ? "" : line.Substring(sp + 1).Trim();
                try
                {
                    switch (key)
                    {
                        case "arena-run": header = true; version = I(val); break;
                        case "end": sawEnd = true; break;
                        case "saved": save.SavedAt = DateTime.Parse(val, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind); break;
                        case "wave": save.Wave = I(val); if (!sawSlot) save.BossSlot = save.Wave > 0 && save.Wave % 5 == 0; break;
                        case "slot": save.BossSlot = I(val) != 0; sawSlot = true; break;
                        case "lives": save.LivesUsed = Math.Max(0, I(val)); break;
                        case "cores": save.Cores = Math.Max(0, I(val)); break;
                        case "carriers": save.Carriers = Math.Max(0, I(val)); break;
                        case "campaign": save.LongRun = true; save.Leg = I(val) != 0 ? 1 : 0; break;
                        case "hunt":
                        {
                            var p = val.Split(' ');
                            save.IsHunt = true;
                            save.HuntBoss = HuntBossFrom(p[0]);
                            save.HuntLength = I(p[1]);
                            save.HuntSeed = I(p[2]);
                            save.HuntClues = I(p[3]);
                            break;
                        }
                        case "huntpath":
                            foreach (var p in val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                                save.HuntPath.Add(I(p));
                            break;
                        case "score": save.Score = I(val); break;
                        case "mods": save.Mods = (RunMod)I(val); break;
                        case "difficulty": save.Diff = Difficulty.Parse(val); break;
                        case "endless": save.Endless = I(val) != 0; break;
                        case "dev": save.DevUsed = I(val) != 0; break;
                        case "time": save.RunTime = Fl(val); break;
                        case "path":
                        {
                            var p = val.Split(' ');
                            save.CurrentPath = Enum<PathId>(p[0]);
                            save.PathFrom = I(p[1]);
                            save.PathTo = I(p[2]);
                            break;
                        }
                        case "lastpath": save.LastPath = Enum<PathId>(val); break;
                        case "route":
                            foreach (var p in val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                                save.Route.Add(Enum<PathId>(p));
                            break;
                        case "expand":
                        {
                            var p = val.Split(' ');
                            save.HasExpansion = true;
                            save.ExpandSeed = I(p[0]);
                            save.FloatCycle = I(p[1]);
                            save.MapNumber = p.Length > 2 ? Math.Max(1, I(p[2])) : 1;  // (older saves: the first map)
                            save.KeepsakePending = p.Length > 3 && I(p[3]) == 1;
                            save.CoreLayout = p.Length > 4 && I(p[4]) >= 0 && I(p[4]) < (int)CoreLayoutId.None ? (CoreLayoutId)I(p[4]) : CoreLayoutId.None;
                            save.CoreLayoutsUsed = p.Length > 5 ? I(p[5]) : 0;
                            save.MiniCycle = p.Length > 6 ? I(p[6]) : -2;
                            break;
                        }
                        case "room":
                        {
                            var p = val.Split(' ');
                            save.Rooms.Add(new ExpansionRoom { Parent = I(p[0]), X = I(p[1]), Y = I(p[2]), W = I(p[3]), H = I(p[4]), Kind = CurrentRoomKind(Enum<RoomKind>(p[5])), Floor = Enum<PathId>(p[6]),
                                Price = I(p[7]), Owner = I(p[8]), Floating = I(p[9]) != 0, Piece = (byte)I(p[10]), Surprise = p.Length > 11 ? (byte)I(p[11]) : (byte)0, Claimed = p.Length > 12 && I(p[12]) != 0, Mini = p.Length > 13 ? (byte)I(p[13]) : (byte)0, Unseen = p.Length > 14 && I(p[14]) != 0, OneWay = p.Length > 15 && I(p[15]) != 0, Tier = p.Length > 16 ? (byte)I(p[16]) : (byte)0, Sets = p.Length > 17 ? (byte)I(p[17]) : (byte)0, On = p.Length > 18 && I(p[18]) != 0, Roll = p.Length > 19 ? (byte)I(p[19]) : (byte)0 });
                            break;
                        }
                        case "fog":
                        {
                            var p = val.Split(' ');
                            if (p.Length > 1)
                                save.Fog[I(p[0])] = p[1];
                            break;
                        }
                        case "node":
                        {
                            var p = val.Split(' ');
                            NodeKind nk;  // (an older save's vector chest, scout tower and gold vein nodes are chest nodes now; its shop, Black Market and rule nodes are gone, and so are skipped)
                            if (System.Enum.TryParse(p[0] == "VectorChest" || p[0] == "Tower" || p[0] == "Vein" ? "Chest" : p[0], out nk))
                                save.Nodes.Add(new MapNode { Kind = nk, X = (short)I(p[1]), Y = (short)I(p[2]), Spent = p.Length > 3 && I(p[3]) != 0, Rule = (byte)(p.Length > 4 ? I(p[4]) : 0), Hidden = p.Length > 6 && I(p[6]) != 0, Drop = (byte)(p.Length > 7 ? I(p[7]) : 0) });
                            break;
                        }
                        case "cut":
                        {
                            var p = val.Split(' ');
                            save.Cuts.Add(new WallCut { Vertical = I(p[0]) != 0, At = (short)I(p[1]), From = (short)I(p[2]), Till = (short)I(p[3]) });
                            break;
                        }
                        case "portal":
                        {
                            var p = val.Split(' ');
                            save.Portals.Add(new PortalLink { AX = (short)I(p[0]), AY = (short)I(p[1]), BX = (short)I(p[2]), BY = (short)I(p[3]) });
                            break;
                        }
                        case "build":
                        {
                            var p = val.Split(' ');
                            if (p[0].Trim() == "SpikeTrap")
                                break;  // (the retired Spike trap: its slot is the Turret's now)
                            save.Builds.Add(new PlacedBuild { Kind = Enum<BuildKind>(p[0]), X = (short)I(p[1]), Y = (short)I(p[2]),
                                Owner = p.Length > 3 ? (byte)I(p[3]) : (byte)0, Waves = p.Length > 4 ? (byte)I(p[4]) : (byte)Market.TurretWaves });
                            break;
                        }
                        case "kit":
                        {
                            var p = val.Split(' ');
                            save.Kits.Add(new RoomToken { Kind = Enum<RoomKind>(p[0]), Floor = Enum<PathId>(p[1]) });
                            break;
                        }
                        case "seat": seat = new SeatSave(); save.Seats.Add(seat); break;
                        default:
                            if (seat != null)
                                ReadSeat(seat, key, val);
                            break;
                    }
                }
                catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is OverflowException || e is ArgumentException)
                {
                    // a damaged line: skip it
                }
            }
            if (version >= 2 && !sawEnd)
                return null;  // cut short (saves from format 1 have no end line)
            return header && save.Seats.Count > 0 ? save : null;
        }

        static void ReadSeat(SeatSave s, string key, string val)
        {
            switch (key)
            {
                case "name": s.Name = Session.CleanName(val); break;
                case "class":
                {
                    var p = val.Split(' ');
                    s.Role = Enum<Role>(p[0]);
                    s.Kit = KitFromSave(p[1]);
                    int top = s.Role == Role.Wildcard ? Defs.WildcardChoices : Defs.WeaponsPerRole;  // (a Wildcard picks from every class's three)
                    s.Weapon = Math.Max(0, Math.Min(Defs.WeaponLimit(s.Role, s.Kit) - 1, I(p[2])));
                    s.Ability = Math.Max(0, Math.Min(top - 1, I(p[3])));
                    s.Wild = p.Length > 4 ? Math.Max(0, Math.Min(3 * Defs.WildcardChoices - 1, I(p[4]))) : 0;  // (saves from before Wildcard have no fifth number)
                    s.Ult = p.Length > 5 ? Upgrades.ClampUlt(s.Role, s.Kit, I(p[5])) : 0;  // (saves from before the Ultimate row's picks have no sixth)
                    if (p.Length > 7)  // the weapon's and ability's names (saves from before Dec 2026 have only the slot numbers)
                    {
                        s.Weapon = WeaponSlotOf(s.Role, s.Kit, p[6], s.Weapon);
                        s.Ability = AbilitySlotOf(s.Role, s.Kit, p[7], s.Ability);
                    }
                    break;
                }
                case "level": s.Level = Math.Max(1, I(val)); break;
                case "xp": s.Xp = Fl(val); break;
                case "rerolls": s.Rerolls = Math.Max(0, I(val)); break;
                case "gold": s.LegacyGold = Math.Max(0, I(val)); break;  // (an old save: Game.GoldToVectors)
                case "relic": s.Relic = Enum<RelicId>(val); break;
                case "wound": s.Wound = Math.Max(0f, Fl(val)); break;
                case "shrine":
                {
                    var f = val.Split(' ');
                    ulong used;
                    if (ulong.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out used)) s.ShrinesUsed = used;
                    if (f.Length > 1) s.OverHp = Math.Max(0f, Fl(f[1]));
                    break;
                }
                case "token": s.ReviveToken = I(val) != 0; break;
                case "perks": foreach (var n in val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) s.Perks.Add(n.Trim()); break;
                case "perksspent": foreach (var n in val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) s.PerksSpent.Add(n.Trim()); break;
                case "hp": s.HpFrac = Math.Max(0.05f, Math.Min(1f, Fl(val))); break;
                case "keys":
                {
                    var p = val.Split(',');
                    for (int i = 0; i < s.CardAbilities.Length && i < p.Length; i++)
                        s.CardAbilities[i] = p[i];
                    break;
                }
                case "upgrade": s.Taken.Add(val); break;
                case "stash":
                {
                    var p = val.Split(' ');
                    for (int i = 0; i < p.Length && i < Market.Count; i++)
                        s.Stash[i] = Math.Max(0, I(p[i]));
                    break;
                }
                case "hand":
                    foreach (var c in val.Split(' '))
                    {
                        if (c.Length == 0 || s.Hand.Count >= Expansion.HandMax)
                            continue;
                        int code = Math.Max(0, I(c));
                        if (code == (int)PieceCard.BuilderShop)
                            continue;  // (retired Dec 2: its piece cards are the shop room's now, and the card could never be played)
                        if (code == (int)PieceCard.Market)
                            code = (int)PieceCard.Arms;  // (retired Dec 2: the Arms Dealer took the Black Market's buildables)
                        s.Hand.Add(code);
                    }
                    break;
                case "vectors":
                {
                    var p = val.Split(' ');
                    s.Vectors = Math.Max(0, I(p[0]));
                    s.MapSpent = p.Length > 2 ? Math.Max(0, I(p[2])) : 0;
                    break;
                }
                case "shop":
                {
                    var p = val.Split(' ');
                    s.Restocks = Math.Max(0, I(p[0]));
                    s.ShelfSold = I(p[1]);
                    break;
                }
                case "shelf": s.Shelf.Clear(); s.Shelf.AddRange(val.Split(',')); break;
                case "mastery":
                {
                    int sp = val.LastIndexOf(' ');
                    s.Mastery[val.Substring(0, sp)] = Fl(val.Substring(sp + 1));
                    break;
                }
                case "stats":
                {
                    var p = val.Split(' ');
                    var r = s.Run;
                    r.DamageDealt = Fl(p[0]); r.DamageTaken = Fl(p[1]); r.HealingDone = Fl(p[2]); r.BiggestHit = Fl(p[3]);
                    r.Kills = I(p[4]); r.EliteKills = I(p[5]); r.BossKills = I(p[6]); r.Downs = I(p[7]); r.Revives = I(p[8]);
                    r.ShotsFired = I(p[9]); r.ShotsHit = I(p[10]); r.AbilitiesUsed = I(p[11]);
                    break;
                }
                case "flow":
                {
                    var p = val.Split(' ');
                    s.Flow = Fl(p[0]); s.Run.FlowSum = Fl(p[1]); s.Run.FlowTime = Fl(p[2]);
                    s.Run.PerfectDodges = I(p[3]); s.Run.PerfectParries = I(p[4]); s.Run.Counters = I(p[5]);
                    break;
                }
                case "grades":
                    s.Run.Grades.Clear();
                    foreach (var g in val.Split(','))
                    {
                        BossGrade grade;
                        if (System.Enum.TryParse(g, out grade))
                            s.Run.Grades.Add(grade);
                    }
                    break;
            }
        }

        // --- Text helpers (shared with Profile) ---------------------------------------------------

        internal static void Line(StringBuilder sb, string key, object val)
        {
            sb.Append(key).Append(' ');
            sb.Append(val is float f ? F(f) : Convert.ToString(val, CultureInfo.InvariantCulture));
            sb.Append('\n');
        }

        internal static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        /// A loadout's weapon and 1st ability saved by name beside their slot numbers: a slot number points at another
        /// weapon if a class's list is reordered or loses one, a name finds the same weapon (or keeps the number when it's gone).
        internal static string WeaponName(Role role, Kit kit, int slot)
        {
            try { return Defs.Weapon(role, kit, slot).Id.ToString(); }
            catch (Exception) { return "-"; }
        }

        internal static string AbilityName(Role role, Kit kit, int choice)
        {
            try { return Upgrades.FirstAbility(role, kit, choice).ToString(); }
            catch (Exception) { return "-"; }
        }

        /// The slot of the weapon saved by this name for this class, or `fallback` (the saved slot) when it has none by that name.
        internal static int WeaponSlotOf(Role role, Kit kit, string name, int fallback)
        {
            name = OldNames.Weapon(name);
            for (int i = 0; i < Defs.WeaponLimit(role, kit); i++)
                if (WeaponName(role, kit, i) == name)
                    return i;
            return fallback;
        }

        internal static int AbilitySlotOf(Role role, Kit kit, string name, int fallback)
        {
            name = OldNames.Ability(name);
            int top = role == Role.Wildcard ? Defs.WildcardChoices : Upgrades.FirstAbilityChoices;
            for (int i = 0; i < top; i++)
                if (AbilityName(role, kit, i) == name)
                    return i;
            return fallback;
        }

        internal static int I(string s) => int.Parse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture);

        /// The `hunt` line's boss: saved by name (EnemyType is kept in name order, so its numbers shift as enemies are
        /// added). Saves from before Nov 30 2026 hold a number; the Warden's was the only hunt then, so a number is the Warden.
        internal static EnemyType HuntBossFrom(string s)
        {
            s = s.Trim();
            int n;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                return EnemyType.Warden;
            EnemyType t;
            return System.Enum.TryParse(OldNames.Enemy(s), out t) && System.Enum.IsDefined(typeof(EnemyType), t) ? t : EnemyType.Warden;
        }
        internal static float Fl(string s) => float.Parse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
        internal static T Enum<T>(string s) where T : struct => (T)System.Enum.Parse(typeof(T), s.Trim());

        /// A class by its name in a save: older saves call the Elementalist "Mage" and the Hemomancer "BloodMage".
        internal static Kit KitFromSave(string s) => s.Trim() == "Mage" ? Kit.Elementalist : s.Trim() == "BloodMage" ? Kit.Hemomancer : Enum<Kit>(s);
    }

    /// The saved runs on this computer: one file per run in Folder (the front end points it at the game's data
    /// folder; tests use a temp folder). Only the host of a run saves it.
    public static class SaveStore
    {
        public static string Folder;  // null: saving is off

        static string PathOf(string id) => Path.Combine(Folder, id + ".run");
        static string CheckpointOf(string id) => Path.Combine(Folder, id + ".checkpoint");

        /// The run's checkpoint (Checkpoints.cs): the save as it was after the last boss. Only the newest is kept.
        public static bool WriteCheckpoint(RunSave save)
        {
            if (Folder == null || string.IsNullOrEmpty(save.Id))
                return false;
            try
            {
                Directory.CreateDirectory(Folder);
                SafeWrite(CheckpointOf(save.Id), save.ToText());
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// The run's checkpoint, or null if it has none.
        public static RunSave ReadCheckpoint(string id)
        {
            if (Folder == null || string.IsNullOrEmpty(id) || !File.Exists(CheckpointOf(id)))
                return null;
            try { return RunSave.Parse(File.ReadAllText(CheckpointOf(id)), id); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// The run's save (written as each wave starts), or null if it has none.
        public static RunSave Read(string id)
        {
            if (Folder == null || string.IsNullOrEmpty(id) || !File.Exists(PathOf(id)))
                return null;
            try { return RunSave.Parse(File.ReadAllText(PathOf(id)), id); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// Every saved run, newest first (files that don't read as saves are left alone and not listed).
        public static List<RunSave> List()
        {
            var all = new List<RunSave>();
            if (Folder == null || !Directory.Exists(Folder))
                return all;
            foreach (var path in Directory.GetFiles(Folder, "*.run"))
            {
                try
                {
                    var s = RunSave.Parse(File.ReadAllText(path), Path.GetFileNameWithoutExtension(path));
                    if (s != null)
                        all.Add(s);
                }
                catch (IOException ex) { Diag.Warn("saves: couldn't read " + path, ex); }
                catch (UnauthorizedAccessException ex) { Diag.Warn("saves: couldn't read " + path, ex); }
            }
            all.Sort((a, b) => b.SavedAt.CompareTo(a.SavedAt));
            return all;
        }

        /// Writes it (to a temp file first, so a crash mid-write can't leave half a save). False if it couldn't.
        public static bool Write(RunSave save)
        {
            if (Folder == null || string.IsNullOrEmpty(save.Id))
                return false;
            try
            {
                Directory.CreateDirectory(Folder);
                SafeWrite(PathOf(save.Id), save.ToText());
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// Writes a file through a temp file that is then swapped in (File.Replace when one is already there), so
        /// there's never a moment with only the half-written temp: a crash leaves the old file or the new one.
        public static void SafeWrite(string path, string text, string backupPath = null)
        {
            string tmp = path + ".tmp";
            var bytes = new System.Text.UTF8Encoding(false).GetBytes(text);
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);  // on the disk before the swap: a power cut then can't leave a renamed but empty file
            }
            if (File.Exists(path))
                File.Replace(tmp, path, backupPath);
            else
                File.Move(tmp, path);
        }

        /// The DEL key in the Continue list: the save moves to Folder/deleted/ instead of being erased, so a mis-click can be
        /// undone by moving the file back. (A run that ends deletes its own save for good with Delete.) Returns false if it
        /// couldn't move it.
        public static bool Trash(string id)
        {
            if (Folder == null || string.IsNullOrEmpty(id) || !File.Exists(PathOf(id)))
                return false;
            try
            {
                string dir = Path.Combine(Folder, "deleted");
                Directory.CreateDirectory(dir);
                string to = Path.Combine(dir, id + ".run");
                if (File.Exists(to))
                    File.Delete(to);
                File.Move(PathOf(id), to);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public static void Delete(string id)
        {
            if (Folder == null || string.IsNullOrEmpty(id))
                return;
            try
            {
                if (File.Exists(PathOf(id)))
                    File.Delete(PathOf(id));
                if (File.Exists(CheckpointOf(id)))
                    File.Delete(CheckpointOf(id));  // (its checkpoint goes with it)
            }
            catch (IOException ex) { Diag.Warn("saves: couldn't delete run " + id, ex); }
            catch (UnauthorizedAccessException ex) { Diag.Warn("saves: couldn't delete run " + id, ex); }
        }
    }
}
