using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Arena
{
    /// Something a profile earns for good once its condition is met (Unlocks.All). Earned is checked against the
    /// profile after every run and boss; what an unlock actually opens up is up to the code that asks IsUnlocked.
    public class UnlockDef
    {
        public string Id;          // stored in the profile; never change it once players have it
        public string Name, Desc;  // shown in the Records screen and the "Unlocked" toast
        public Func<Profile, bool> Earned;
    }

    /// One finished run's XP, kept for the Records screen (Profile.Recent, newest first).
    public class RankLog
    {
        public int Wave, Result, Xp, MultPct;   // Result: 0 lost, 1 won, 2 hunt lost, 3 hunt won, 4 left (quit) before it ended
        public string Mods = "";               // modifier names, '|' between
        // Recent runs (RecentRuns.md): what the strip shows. Older log lines have none of these.
        public string Class = "", Mode = "", File = "";  // File: the run's curve in Folder/runs (RunTimeline.cs), "" if none was kept
        public float Seconds, Dealt, Taken, Heal;
        public int Players;
    }

    public static class Unlocks
    {
        /// Every unlock in the game. Add entries here, e.g.
        ///   new UnlockDef { Id = "first-win", Name = "Champion", Desc = "Win a run", Earned = p => p.RunsWon > 0 },
        /// then check Profile.IsUnlocked("first-win") wherever it should matter (a lobby choice, a modifier...).
        public static readonly List<UnlockDef> All = new List<UnlockDef>
        {
            new UnlockDef { Id = "class-engineer", Name = "Engineer", Desc = "Win a run: the Engineer class (open to everyone for now)", Earned = p => p.RunsWon > 0 },
        }.Where(u => u.Id != "class-engineer" || !Classes.IsHidden(Kit.Engineer)).Concat(HuntUnlocks()).ToList();  // (no unlock for a hidden class)

        /// One per Boss Hunt (Hunts.cs): beat its boss in a run to open it.
        static IEnumerable<UnlockDef> HuntUnlocks()
        {
            foreach (var h in Hunts.All)
            {
                var boss = h.Boss;
                string name = Defs.Get(boss).Name, who = boss == EnemyType.ReaperOfDusk ? "the Twin Reapers" : name.StartsWith("The ") ? "the " + name.Substring(4) : "the " + name;
                yield return new UnlockDef { Id = h.UnlockId, Name = h.Name, Desc = "Beat " + who + " in a run: hunt " + (boss == EnemyType.ReaperOfDusk ? "them" : "it") + " any time from the lobby's Boss Hunt", Earned = p => p.Beaten(boss) > 0 };
            }
        }

        public static UnlockDef Get(string id) => All.Find(u => u.Id == id);
    }

    /// This computer's player's records across every run (the local player only: in co-op each player's own game
    /// keeps their own). A run where dev tools or the bot does a run where dev tools or the bot
    /// were used. Saved as "key value" lines in Folder/profile.txt.
    public class Profile
    {
        /// 2: adds the closing "end" line, so a cut-off file is told apart from a whole one. Version 1 files (no "end") still load.
        /// 3: adds the "name" line (the profile's name, ProfileStore.cs). Older files load with no name.
        /// 4: adds the "perks" line (the perks equipped, Perks.cs). Older files load with none.
        /// 5: adds the "hint" line (how many launches the menu has pointed at the player card, and whether the profile was ever opened). Older files load with none.
        /// 6: adds the "tag" lines (how many times each enemy type has been tagged with its name on sight, EnemyTagLook.cs). Older files load with none.
        /// 7: waves on the Campaign's 100-wave scale (Docs/RunLength.md): an older file's best waves and run log are doubled
        /// (a 50-wave run's wave n is about the Campaign's wave 2n), Boss Hunt lines left as they are.
        /// 8: adds the "fav" lines (saved favourite loadouts, Favorites.cs). Older files load with none.
        /// 9: adds the "favdefault" line (the saved loadout every new lobby starts with, Favorites.Default). Older files load with none.
        public const int FormatVersion = 9;

        /// The profile's name (also the lobby name). "" until ProfileStore gives it one.
        public string Name = "";
        public string DiskLook = "";  // the easter-egg floppy look ("sa", "doom", "mi"; "" the usual): set when a name earns one, kept if the profile is renamed (ProfileStore.DiskLookFor)

        /// Set by Parse/Load: the file's version, whether it read as a whole profile, and how many lines were skipped.
        public int LoadedVersion;
        public bool Valid;
        public int SkippedLines;
        /// What Load did about a bad file, for the log ("" none): it fell back to the backup, or set the file aside.
        public static string LoadNote = "";
        /// True when the last Save could not write (the front end warns the player).
        public static bool LastSaveFailed;

        public int RunsStarted, RunsWon, RunsLost;
        public int BestWave, BestScore, BestEndlessWave;
        public int SurvivalPlays, SurvivalBestPhase;  // Survival's own records (Docs/Survival.md): plays, the furthest faction phase reached
        public float SurvivalBestTime;                // the longest run, in seconds
        public readonly Dictionary<string, float> SurvivalBests = new Dictionary<string, float>();  // longest run per class ("Knight Tank", ClassKey)
        public float SurvivalBest(string classKey) { float v; return SurvivalBests.TryGetValue(classKey, out v) ? v : 0f; }
        public readonly Dictionary<string, float> DrillBest = new Dictionary<string, float>();  // Training: each drill's best time, by its key (Training.cs)
        public int QuickPlays, QuickWins, QuickBestWave, QuickBosses;  // Quick Play's own records (QuickPlay.cs): plays, first bosses beaten, best wave, bosses beaten in all
        public bool TutorialDone;  // the first-run tutorial is over (done, skipped, or a Quick Play recorded; Tutorial.cs)
        public string LastMode = "";  // the lobby mode the host last picked ("quick", "campaign", "hunt", "survival"; "" or an unknown one: Quick Play: Quick Play)
        public float PlayTime;  // seconds, across runs
        public int Kills, BossKills, Downs, Revives;
        public float DamageDealt, HealingDone;
        public readonly Dictionary<string, int> BossesBeaten = new Dictionary<string, int>();  // EnemyType name -> times beaten
        public readonly Dictionary<string, int> BossGrades = new Dictionary<string, int>();  // EnemyType name -> the best BossGrade, as a number
        public readonly Dictionary<string, int> WinsAs = new Dictionary<string, int>();        // "Tank Knight" -> wins
        public readonly Dictionary<string, int> RunsAs = new Dictionary<string, int>();        // "Tank Knight" -> runs finished
        public readonly Dictionary<string, int> ModWins = new Dictionary<string, int>();       // RunMod name -> wins with it on
        public readonly Dictionary<string, int> RoomsPlayed = new Dictionary<string, int>();   // ChallengeKind name -> rooms played
        public readonly Dictionary<string, int> RoomsWon = new Dictionary<string, int>();      // ChallengeKind name -> rooms won
        public readonly Dictionary<string, int> HuntsPlayed = new Dictionary<string, int>();   // EnemyType name -> hunts finished
        public readonly Dictionary<string, int> HuntsWon = new Dictionary<string, int>();      // EnemyType name -> hunts won
        public readonly Dictionary<string, int> HuntsWonHard = new Dictionary<string, int>();  // EnemyType name -> hunts won on the Hard or Nightmare preset (a perk's second unlock, Perks.cs)
        public readonly Dictionary<string, float> HuntBest = new Dictionary<string, float>();  // EnemyType name -> fastest win (seconds)
        public readonly HashSet<string> Unlocked = new HashSet<string>();
        /// The perks equipped, by PerkId name, in slot order (Perks.cs). Perks.Clean keeps it to what is unlocked.
        public readonly List<string> PerkNames = new List<string>();
        public readonly List<FavLoadout> Favorites = new List<FavLoadout>();  // saved favourite loadouts (Favorites.cs), oldest first
        public int DefaultFav = -1;  // the favourite every new lobby starts with (Favorites.Default; -1 none)

        // Rank (Rank.cs, Docs/Rank.md): total XP, the cosmetics equipped (ids from Rank.Cosmetics; "" none) and the last few runs' XP.
        public long Xp;
        public string Frame = "", Trail = "", Background = "", CardBg = "", NameFx = "", AimLine = "", Cursor = "";
        public readonly List<RankLog> Recent = new List<RankLog>();
        public const int RecentKept = 20;

        // Class expertise (Expertise.cs): XP per class ("Soldier" -> XP), and the weapon skin equipped per weapon ("TwinRifle" -> skin id).
        public readonly Dictionary<string, long> ClassXp = new Dictionary<string, long>();
        public readonly Dictionary<string, string> WeaponSkins = new Dictionary<string, string>();
        // The music player (Settings > Audio), per profile: a new profile starts on Automatic, no shuffle or repeat, boss themes on.
        public string JukeTrack = "";  // a MusicLibrary id, "" for Automatic
        public bool JukeShuffle, JukeRepeatOne, JukeBossThemes = true;
        public byte[] VgChain = VowguardMotion.DefaultPack;  // the Vowguard's chains, Valor then Sanctuary (VowguardMotion.Pack; the lobby's chain editor)
        public long ExpertiseXp(Kit kit) { long v; return ClassXp.TryGetValue(Expertise.Key(kit), out v) ? v : 0; }
        public int ExpertiseLevel(Kit kit) => Expertise.Of(ExpertiseXp(kit)).Level;

        /// The skin equipped on a weapon ("" the standard look, also when the skin is no longer yours).
        public string SkinOf(WeaponId weapon)
        {
            string id;
            if (!WeaponSkins.TryGetValue(weapon.ToString(), out id))
                return "";
            var s = Expertise.Skin(id);
            return s != null && s.Weapon == weapon && OwnsSkin(s) ? id : "";
        }

        public bool OwnsSkin(WeaponSkinDef s) => s != null && (DevAllUnlocked || ExpertiseLevel(Expertise.ClassOf(s.Weapon)) >= s.Level);

        /// Equips a skin on its weapon (id "" goes back to the standard look). False: not that weapon's, or not yours yet.
        public bool EquipSkin(WeaponId weapon, string id)
        {
            if (id == "")
            {
                WeaponSkins.Remove(weapon.ToString());
                return true;
            }
            var s = Expertise.Skin(id);
            if (s == null || s.Weapon != weapon || !OwnsSkin(s))
                return false;
            WeaponSkins[weapon.ToString()] = id;
            return true;
        }

        // Weapon variants (Docs/Variants.md): Cores earned from runs, hunts and drops, spent on a weapon's variant tiers (weapon name -> tiers bought).
        public int Cores;
        public readonly Dictionary<string, int> VariantTiers = new Dictionary<string, int>();
        public int VariantTier(string weapon) => weapon != null && VariantTiers.TryGetValue(weapon, out int t) ? t : 0;
        /// Buys the weapon's next variant tier if there is one and the Cores cover it. True when bought.
        public void AddCores(int n) { if (n > 0) Cores = (int)Math.Min(int.MaxValue, (long)Cores + n); }
        public bool BuyVariant(string weapon)
        {
            int t = VariantTier(weapon), cost = Variants.Cost(t);
            if (weapon == null || cost < 0 || Cores < cost) return false;
            Cores -= cost;
            VariantTiers[weapon] = t + 1;
            return true;
        }

        // The main menu's "your profile" nudge beside the player card: shown until the profile has been opened once, for at most HintMaxLaunches launches.
        public int HintLaunches;

        /// EnemyType name -> how many times it has been shown with a name tag (the first TagShows sightings get one).
        public readonly Dictionary<string, int> TagSeen = new Dictionary<string, int>();
        public const int TagShows = 3;
        public bool ProfileOpened;
        public const int HintMaxLaunches = 5;
        public bool ShowProfileHint => !ProfileOpened && HintLaunches <= HintMaxLaunches;
        /// The menu came up for this launch (counted once per launch by the front end).
        public void NoteMenuLaunch() { if (HintLaunches < 1000) HintLaunches++; }

        public static string Folder;  // null: profiles aren't kept (tests set a temp folder)
        static Profile current;

        /// The profile on this computer, loaded on first use.
        public static Profile Current => current ?? (current = Load());

        /// Tests: forget the loaded profile so the next Current reads Folder again.
        public static void Reload() => current = null;

        /// Dev tool (F1 dock > MAX RANK): every unlock, hunt, perk, perk slot and the Wildcard open, whatever the records say. Saved.
        public bool DevAllUnlocked;

        public bool IsUnlocked(string id) => DevAllUnlocked || Unlocked.Contains(id);

        public int RankNow => Rank.Of(Xp).Rank;

        /// Adds a finished run's or hunt's XP, logs it, and says what it unlocked. result: 0 lost, 1 won, 2 hunt lost, 3 hunt won.
        /// kit: the class played, whose expertise gets the same XP (null: none, e.g. a test).
        public RankGain AwardXp(XpAward a, int wave, int result, Kit? kit = null)
        {
            var gain = new RankGain { Award = a, Before = Xp, RankBefore = Rank.Of(Xp).Rank };
            Xp += a.Total;
            if (kit.HasValue)
            {
                long was = ExpertiseXp(kit.Value);
                ClassXp[Expertise.Key(kit.Value)] = was + Math.Max(0, a.Total);
                gain.ExpertiseKit = kit;
                gain.ExpertiseBefore = Expertise.Of(was).Level;
                gain.ExpertiseAfter = ExpertiseLevel(kit.Value);
            }
            gain.After = Xp;
            gain.RankAfter = Rank.Of(Xp).Rank;
            for (int r = gain.RankBefore + 1; r <= gain.RankAfter; r++)
                gain.Unlocked.AddRange(Rank.RewardsAt(r));
            Recent.Insert(0, new RankLog { Wave = wave, Result = result, Xp = a.Total, MultPct = (int)Math.Round(a.ModMult * a.DiffMult * 100f), Mods = a.Mods });
            if (Recent.Count > RecentKept)
                Recent.RemoveRange(RecentKept, Recent.Count - RecentKept);
            return gain;
        }

        /// A run you left before it ended (no XP): it still shows in Recent runs, result 4. Returns the log line to fill in.
        public RankLog AddQuitLog(int wave, string mods)
        {
            var log = new RankLog { Wave = wave, Result = 4, MultPct = 100, Mods = mods ?? "" };
            Recent.Insert(0, log);
            if (Recent.Count > RecentKept)
                Recent.RemoveRange(RecentKept, Recent.Count - RecentKept);
            return log;
        }

        /// Equips a cosmetic you've reached the rank for (id "" takes the slot off). False: not yours yet, or not that kind.
        public bool Equip(CosmeticKind kind, string id)
        {
            if (kind == CosmeticKind.Emote)
                return false;  // emotes aren't equipped: all the ones your rank has are on the emote bar
            if (id != "")
            {
                var c = Rank.Cosmetic(id);
                if (c == null || c.Kind != kind || !Rank.Owns(RankNow, id))
                    return false;
            }
            if (kind == CosmeticKind.Frame) Frame = id;
            else if (kind == CosmeticKind.Trail) Trail = id;
            else if (kind == CosmeticKind.CardBackground) CardBg = id;
            else if (kind == CosmeticKind.NameEffect) NameFx = id;
            else if (kind == CosmeticKind.AimLine) AimLine = id;
            else if (kind == CosmeticKind.Cursor) Cursor = id;
            else Background = id;
            return true;
        }

        public string Equipped(CosmeticKind kind) => kind == CosmeticKind.Emote ? "" : kind == CosmeticKind.Frame ? Frame : kind == CosmeticKind.Trail ? Trail : kind == CosmeticKind.CardBackground ? CardBg : kind == CosmeticKind.NameEffect ? NameFx : kind == CosmeticKind.AimLine ? AimLine : kind == CosmeticKind.Cursor ? Cursor : Background;

        public static string ClassKey(Role role, Kit kit) => Defs.KitName(kit) + " " + Defs.Get(role).Name;  // "Knight Tank", as the lobby says it

        static int Get(Dictionary<string, int> d, string k) { int v; return d.TryGetValue(k, out v) ? v : 0; }
        static void Bump(Dictionary<string, int> d, string k) => d[k] = Get(d, k) + 1;

        /// The long (20-step) hunt keeps its own records beside the ten-step one's: its keys carry this suffix (Docs/LongHunt.md).
        const string LongSuffix = ":20";
        static string HuntKey(EnemyType boss, bool longHunt) => boss + (longHunt ? LongSuffix : "");

        /// Hunts won, of either length (a perk's unlock counts them both).
        public int HuntWins(EnemyType boss) => Get(HuntsWon, boss.ToString()) + Get(HuntsWon, HuntKey(boss, true));
        public int HuntWinsHard(EnemyType boss) => Get(HuntsWonHard, boss.ToString()) + Get(HuntsWonHard, HuntKey(boss, true));

        /// How many different bosses' hunts have been won (either length).
        public int HuntsWonCount
        {
            get
            {
                var bosses = new HashSet<string>();
                foreach (var kv in HuntsWon)
                    if (kv.Value > 0)
                        bosses.Add(kv.Key.EndsWith(LongSuffix, StringComparison.Ordinal) ? kv.Key.Substring(0, kv.Key.Length - LongSuffix.Length) : kv.Key);
                return bosses.Count;
            }
        }

        public int Beaten(EnemyType boss) => Get(BossesBeaten, boss.ToString());
        public int RoomPlayed(ChallengeKind k) => Get(RoomsPlayed, k.ToString());
        public int RoomWon(ChallengeKind k) => Get(RoomsWon, k.ToString());
        public int HuntPlayed(EnemyType boss, bool longHunt = false) => Get(HuntsPlayed, HuntKey(boss, longHunt));
        public int HuntWon(EnemyType boss, bool longHunt = false) => Get(HuntsWon, HuntKey(boss, longHunt));
        public float HuntBestTime(EnemyType boss, bool longHunt = false) { float v; return HuntBest.TryGetValue(HuntKey(boss, longHunt), out v) ? v : 0f; }

        /// A Boss Hunt finished (won: the boss beaten). Hunts aren't runs: they don't count towards the run records.
        public List<UnlockDef> HuntEnded(EnemyType boss, bool won, float time, bool hard = false, bool longHunt = false)
        {
            string k = HuntKey(boss, longHunt);
            Bump(HuntsPlayed, k);
            if (won)
            {
                Bump(HuntsWon, k);
                if (hard)
                    Bump(HuntsWonHard, k);  // won on Hard or Nightmare
                float best = HuntBestTime(boss, longHunt);
                if (best <= 0f || time < best)
                    HuntBest[k] = time;
            }
            PlayTime += time;
            return CheckUnlocks();
        }

        /// A Quick Play ended, or its endless stretch did (first: the run's first record; later ones only add the endless
        /// part). Not a run: it doesn't count toward the run records.
        public List<UnlockDef> QuickEnded(bool first, bool won, int wave, int newBosses, float time)
        {
            if (first)
                QuickPlays++;
            if (first && won)
                QuickWins++;
            QuickBestWave = Math.Max(QuickBestWave, wave);
            QuickBosses += Math.Max(0, newBosses);
            PlayTime += time;
            return CheckUnlocks();
        }

        /// A Training drill finished in `time` seconds: keeps the best (Training.Medal turns it into a medal).
        public void DrillDone(string key, float time)
        {
            if (time > 0f && (!DrillBest.TryGetValue(key, out var b) || time < b))
                DrillBest[key] = time;
        }

        /// A drill's best time (0: never finished).
        public float DrillBestTime(string key) => DrillBest.TryGetValue(key, out var b) ? b : 0f;

        /// A Survival run ended: the time lasted (seconds), the faction phase reached and the class played. Not a run: it doesn't count toward the run records.
        public List<UnlockDef> SurvivalEnded(string classKey, float time, int phase)
        {
            SurvivalPlays++;
            SurvivalBestTime = Math.Max(SurvivalBestTime, time);
            SurvivalBestPhase = Math.Max(SurvivalBestPhase, phase);
            if (time > SurvivalBest(classKey))
                SurvivalBests[classKey] = time;
            PlayTime += time;
            return CheckUnlocks();
        }

        /// A challenge room ended (Challenges.cs).
        public void RoomEnded(ChallengeKind k, bool won)
        {
            Bump(RoomsPlayed, k.ToString());
            if (won)
                Bump(RoomsWon, k.ToString());
        }

        // --- What happened -------------------------------------------------------------------------

        public void RunStarted() => RunsStarted++;

        /// Wins (the last boss beaten) with a role, over every class.
        public int WinsWithRole(Role role)
        {
            int n = 0;
            foreach (var kv in WinsAs)
                if (kv.Key.EndsWith(" " + Defs.Get(role).Name, StringComparison.Ordinal))  // (keys read "Knight Tank", ClassKey)
                    n += kv.Value;
            return n;
        }

        /// Wildcard unlocks once you have won a run as a Tank, a Healer and a DPS (a co-op win counts). It stays out of the lobby, the
        /// the loadout pickers until then (Docs/Wildcard.md).
        /// The Engineer (Docs/Engineer.md) is a locked class: it opens once you have won a run (Unlocks "class-engineer").
        /// For now the lobby opens it for everyone (ArenaApp.EngineerUnlockedForTesting).
        public bool EngineerUnlocked => IsUnlocked("class-engineer") || RunsWon > 0;

        public bool WildcardUnlocked => DevAllUnlocked || WinsWithRole(Role.Tank) > 0 && WinsWithRole(Role.Healer) > 0 && WinsWithRole(Role.Dps) > 0;

        /// The best grade against this boss (BossGrades.cs); None: never graded.
        public BossGrade BestGrade(EnemyType boss) => (BossGrade)Get(BossGrades, boss.ToString());

        public void BossGraded(EnemyType boss, BossGrade grade)
        {
            if (grade > BestGrade(boss))
                BossGrades[boss.ToString()] = (int)grade;
        }

        public void BossBeaten(EnemyType boss, int wave)
        {
            Bump(BossesBeaten, boss.ToString());
            BestWave = Math.Max(BestWave, wave);
        }

        /// A run finished: won (beat the last boss: track wave 50, shown wave 100) or lost (everyone down). Returns unlocks newly earned.
        public List<UnlockDef> RunEnded(bool won, int wave, int score, bool endless, RunMod mods, Role role, Kit kit, RunStats stats, float time)
        {
            if (won) RunsWon++;
            else RunsLost++;
            if (endless)
                BestEndlessWave = Math.Max(BestEndlessWave, wave);
            BestWave = Math.Max(BestWave, wave);
            BestScore = Math.Max(BestScore, score);
            PlayTime += time;
            string cls = ClassKey(role, kit);
            Bump(RunsAs, cls);
            if (won)
            {
                Bump(WinsAs, cls);
                foreach (RunMod m in Enum.GetValues(typeof(RunMod)))
                    if (m != RunMod.None && (mods & m) == m && CountBits((int)m) == 1)
                        Bump(ModWins, m.ToString());
            }
            if (stats != null)
            {
                Kills += stats.Kills;
                BossKills += stats.BossKills;
                Downs += stats.Downs;
                Revives += stats.Revives;
                DamageDealt += stats.DamageDealt;
                HealingDone += stats.HealingDone;
            }
            return CheckUnlocks();
        }

        static int CountBits(int v) { int n = 0; while (v != 0) { v &= v - 1; n++; } return n; }

        /// Marks every unlock whose condition is now met; returns the ones just earned.
        public List<UnlockDef> CheckUnlocks()
        {
            var fresh = new List<UnlockDef>();
            foreach (var u in Unlocks.All)
                if (!Unlocked.Contains(u.Id) && u.Earned != null && u.Earned(this))
                {
                    Unlocked.Add(u.Id);
                    fresh.Add(u);
                }
            return fresh;
        }

        // --- Saving ----------------------------------------------------------------------------------

        public string ToText()
        {
            var sb = new StringBuilder();
            RunSave.Line(sb, "arena-profile", FormatVersion);
            if (Name.Length > 0) RunSave.Line(sb, "name", Name);
            if (DiskLook.Length > 0) RunSave.Line(sb, "disk", DiskLook);
            RunSave.Line(sb, "runs", RunsStarted + " " + RunsWon + " " + RunsLost);
            RunSave.Line(sb, "best", BestWave + " " + BestScore + " " + BestEndlessWave);
            RunSave.Line(sb, "time", PlayTime);
            RunSave.Line(sb, "totals", Kills + " " + BossKills + " " + Downs + " " + Revives + " " + RunSave.F(DamageDealt) + " " + RunSave.F(HealingDone));
            foreach (var kv in BossesBeaten) RunSave.Line(sb, "boss", kv.Key + " " + kv.Value);
            foreach (var kv in BossGrades) RunSave.Line(sb, "grade", kv.Key + " " + kv.Value);
            foreach (var kv in RunsAs) RunSave.Line(sb, "played", kv.Value + " " + kv.Key);
            foreach (var kv in WinsAs) RunSave.Line(sb, "won", kv.Value + " " + kv.Key);
            foreach (var kv in ModWins) RunSave.Line(sb, "modwin", kv.Key + " " + kv.Value);
            foreach (var kv in RoomsPlayed) RunSave.Line(sb, "room", kv.Key + " " + kv.Value + " " + Get(RoomsWon, kv.Key));
            foreach (var kv in HuntsPlayed) RunSave.Line(sb, "hunt", kv.Key + " " + kv.Value + " " + Get(HuntsWon, kv.Key) + " " + RunSave.F(HuntBest.ContainsKey(kv.Key) ? HuntBest[kv.Key] : 0f) + " " + Get(HuntsWonHard, kv.Key));
            if (QuickPlays > 0) RunSave.Line(sb, "quick", QuickPlays + " " + QuickWins + " " + QuickBestWave + " " + QuickBosses);
            foreach (var kv in DrillBest) RunSave.Line(sb, "drill", kv.Key + " " + RunSave.F(kv.Value));
            if (SurvivalPlays > 0) RunSave.Line(sb, "survival", SurvivalPlays + " " + RunSave.F(SurvivalBestTime) + " " + SurvivalBestPhase);
            foreach (var kv in SurvivalBests) RunSave.Line(sb, "survbest", RunSave.F(kv.Value) + " " + kv.Key);
            if (LastMode.Length > 0) RunSave.Line(sb, "mode", LastMode);
            if (TutorialDone) RunSave.Line(sb, "tutorial", 1);
            foreach (var u in Unlocked) RunSave.Line(sb, "unlocked", u);
            if (PerkNames.Count > 0) RunSave.Line(sb, "perks", string.Join(",", PerkNames));
            foreach (var fav in Favorites) RunSave.Line(sb, "fav", Arena.Favorites.ToLine(fav));
            if (DefaultFav >= 0 && DefaultFav < Favorites.Count) RunSave.Line(sb, "favdefault", DefaultFav);
            if (HintLaunches > 0 || ProfileOpened) RunSave.Line(sb, "hint", HintLaunches + " " + (ProfileOpened ? 1 : 0));
            foreach (var kv in TagSeen) RunSave.Line(sb, "tag", kv.Key + " " + kv.Value);
            RunSave.Line(sb, "xp", Xp);
            if (DevAllUnlocked) RunSave.Line(sb, "devall", 1);
            if (Cores > 0) RunSave.Line(sb, "cores", Cores);
            foreach (var kv in VariantTiers) RunSave.Line(sb, "variant", Dash(kv.Key.Replace(' ', '_')) + " " + kv.Value);
            foreach (var kv in ClassXp) RunSave.Line(sb, "expertise", kv.Key + " " + kv.Value);
            foreach (var kv in WeaponSkins) RunSave.Line(sb, "skin", kv.Key + " " + kv.Value);
            if (!VowguardMotion.SamePack(VgChain, VowguardMotion.DefaultPack)) RunSave.Line(sb, "vgchain", VowguardMotion.ToLine(VgChain));
            if (JukeTrack.Length > 0 || JukeShuffle || JukeRepeatOne || !JukeBossThemes)
                RunSave.Line(sb, "juke", (JukeShuffle ? 1 : 0) + " " + (JukeRepeatOne ? 1 : 0) + " " + (JukeBossThemes ? 1 : 0) + " " + JukeTrack);  // (the track last: a file name can hold spaces)
            RunSave.Line(sb, "equip", Dash(Frame) + " " + Dash(Trail) + " " + Dash(Background) + " " + Dash(CardBg) + " " + Dash(NameFx) + " " + Dash(AimLine) + " " + Dash(Cursor));
            foreach (var l in Recent) RunSave.Line(sb, "rlog", l.Wave + " " + l.Result + " " + l.Xp + " " + l.MultPct + " " + Dash(l.Mods.Replace(' ', '_')) + " " + Dash(l.Class.Replace(' ', '_')) + " " + Dash(l.Mode) + " " + RunSave.F(l.Seconds) + " " + RunSave.F(l.Dealt) + " " + RunSave.F(l.Taken) + " " + RunSave.F(l.Heal) + " " + l.Players + " " + Dash(l.File));
            RunSave.Line(sb, "end", 1);
            return sb.ToString();
        }

        static string Dash(string s) => string.IsNullOrEmpty(s) ? "-" : s;
        static string UnDash(string s) => s == "-" ? "" : s;

        public static Profile Parse(string text)
        {
            var p = new Profile();
            bool sawHeader = false, sawEnd = false;
            foreach (var raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                int sp = line.IndexOf(' ');
                if (sp < 0)
                    continue;
                string key = line.Substring(0, sp), val = line.Substring(sp + 1).Trim();
                try
                {
                    var f = val.Split(' ');
                    switch (key)
                    {
                        case "arena-profile": p.LoadedVersion = RunSave.I(f[0]); sawHeader = true; break;
                        case "end": sawEnd = true; break;
                        case "name": p.Name = val.Trim(); break;
                        case "disk": p.DiskLook = val.Trim(); break;
                        case "runs": p.RunsStarted = RunSave.I(f[0]); p.RunsWon = RunSave.I(f[1]); p.RunsLost = RunSave.I(f[2]); break;
                        case "best": p.BestWave = RunSave.I(f[0]); p.BestScore = RunSave.I(f[1]); p.BestEndlessWave = RunSave.I(f[2]); break;
                        case "time": p.PlayTime = RunSave.Fl(val); break;
                        case "totals":
                            p.Kills = RunSave.I(f[0]); p.BossKills = RunSave.I(f[1]); p.Downs = RunSave.I(f[2]); p.Revives = RunSave.I(f[3]);
                            p.DamageDealt = RunSave.Fl(f[4]); p.HealingDone = RunSave.Fl(f[5]);
                            break;
                        case "boss": p.BossesBeaten[OldNames.Enemy(f[0])] = RunSave.I(f[1]); break;
                        case "grade": p.BossGrades[OldNames.Enemy(f[0])] = RunSave.I(f[1]); break;
                        case "played": p.RunsAs[val.Substring(val.IndexOf(' ') + 1)] = RunSave.I(f[0]); break;
                        case "won": p.WinsAs[val.Substring(val.IndexOf(' ') + 1)] = RunSave.I(f[0]); break;
                        case "modwin": p.ModWins[f[0]] = RunSave.I(f[1]); break;
                        case "room": p.RoomsPlayed[f[0]] = RunSave.I(f[1]); p.RoomsWon[f[0]] = RunSave.I(f[2]); break;
                        case "hunt":
                            f[0] = OldNames.Enemy(f[0]);
                            p.HuntsPlayed[f[0]] = RunSave.I(f[1]); p.HuntsWon[f[0]] = RunSave.I(f[2]);
                            if (RunSave.Fl(f[3]) > 0f) p.HuntBest[f[0]] = RunSave.Fl(f[3]);
                            if (f.Length > 4) p.HuntsWonHard[f[0]] = RunSave.I(f[4]);  // (older files have four fields)
                            break;
                        case "quick": p.QuickPlays = RunSave.I(f[0]); p.QuickWins = RunSave.I(f[1]); p.QuickBestWave = RunSave.I(f[2]); p.QuickBosses = RunSave.I(f[3]); break;
                        case "drill": p.DrillBest[f[0]] = RunSave.Fl(f[1]); break;
                        case "survival": p.SurvivalPlays = RunSave.I(f[0]); p.SurvivalBestTime = RunSave.Fl(f[1]); p.SurvivalBestPhase = RunSave.I(f[2]); break;
                        case "survbest": p.SurvivalBests[val.Substring(val.IndexOf(' ') + 1)] = RunSave.Fl(f[0]); break;
                        case "mode": p.LastMode = val.Trim(); break;
                        case "tutorial": p.TutorialDone = RunSave.I(f[0]) != 0; break;
                        case "unlocked": p.Unlocked.Add(val); break;
                        case "fav": if (p.Favorites.Count < Arena.Favorites.Slots) p.Favorites.Add(Arena.Favorites.FromLine(val)); break;
                        case "favdefault": p.DefaultFav = RunSave.I(f[0]); break;  // (checked against the fav lines once all are read)
                        case "perks": foreach (var n in val.Split(',')) if (n.Length > 0) p.PerkNames.Add(n.Trim()); break;
                        case "hint": p.HintLaunches = Math.Max(0, RunSave.I(f[0])); p.ProfileOpened = f.Length > 1 && RunSave.I(f[1]) != 0; break;
                        case "tag": p.TagSeen[OldNames.Enemy(f[0])] = Math.Max(0, RunSave.I(f[1])); break;
                        case "xp": p.Xp = Math.Max(0, long.Parse(f[0], System.Globalization.CultureInfo.InvariantCulture)); break;
                        case "devall": p.DevAllUnlocked = RunSave.I(f[0]) != 0; break;
                        case "cores": p.Cores = Math.Max(0, RunSave.I(f[0])); break;
                        case "variant": p.VariantTiers[OldNames.Weapon(UnDash(f[0]).Replace('_', ' '))] = Math.Max(0, Math.Min(Variants.Tiers, RunSave.I(f[1]))); break;
                        case "expertise": p.ClassXp[f[0]] = Math.Max(0, long.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture)); break;
                        case "juke":
                            p.JukeShuffle = RunSave.I(f[0]) != 0; p.JukeRepeatOne = f.Length > 1 && RunSave.I(f[1]) != 0; p.JukeBossThemes = f.Length < 3 || RunSave.I(f[2]) != 0;
                            p.JukeTrack = f.Length > 3 ? string.Join(" ", f, 3, f.Length - 3).Trim() : "";
                            break;
                        case "vgchain": p.VgChain = VowguardMotion.FromLine(f[0]); break;
                        case "skin": if (Expertise.Skin(f[1]) != null) p.WeaponSkins[OldNames.Weapon(f[0])] = f[1]; break;  // (a skin that no longer exists is dropped)
                        case "equip": p.Frame = UnDash(f[0]); p.Trail = UnDash(f[1]); p.Background = UnDash(f[2]); if (f.Length > 3) p.CardBg = UnDash(f[3]); if (f.Length > 4) p.NameFx = UnDash(f[4]); if (f.Length > 5) p.AimLine = UnDash(f[5]); if (f.Length > 6) p.Cursor = UnDash(f[6]); break;
                        case "rlog":
                            if (p.Recent.Count < RecentKept)
                            {
                                var log = new RankLog { Wave = RunSave.I(f[0]), Result = RunSave.I(f[1]), Xp = RunSave.I(f[2]), MultPct = RunSave.I(f[3]), Mods = f.Length > 4 ? UnDash(f[4]).Replace('_', ' ') : "" };
                                if (f.Length > 11)  // (the Recent runs fields; older lines stop after the modifiers)
                                {
                                    log.Class = UnDash(f[5]).Replace('_', ' '); log.Mode = UnDash(f[6]); log.Seconds = RunSave.Fl(f[7]);
                                    log.Dealt = RunSave.Fl(f[8]); log.Taken = RunSave.Fl(f[9]); log.Heal = RunSave.Fl(f[10]); log.Players = RunSave.I(f[11]);
                                    log.File = f.Length > 12 ? UnDash(f[12]) : "";
                                }
                                p.Recent.Add(log);
                            }
                            break;
                    }
                }
                catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is OverflowException)
                {
                    p.SkippedLines++;  // a damaged line: skip it (Load keeps a copy of the file before it is overwritten)
                }
            }
            if (p.DefaultFav >= p.Favorites.Count) p.DefaultFav = -1;  // (its fav line was damaged or missing)
            p.Valid = sawHeader && (p.LoadedVersion < 2 || sawEnd);
            if (p.Valid)
                Migrate(p);
            return p;
        }

        /// Brings an older file's data up to FormatVersion. Add a step per version when the format changes.
        static void Migrate(Profile p)
        {
            // 1 -> 2 only added the "end" line, 2 -> 3 the name, 3 -> 4 the perks, 4 -> 5 the hint line, 5 -> 6 the tag lines, 7 -> 8 the fav lines, 8 -> 9 the favdefault line: nothing to convert.
            if (p.LoadedVersion < 7)  // 6 -> 7: the 100-wave Campaign counts waves twice as far
            {
                p.BestWave *= 2;
                p.BestEndlessWave *= 2;
                foreach (var log in p.Recent)
                    if (log.Result != 2 && log.Result != 3)  // (a Boss Hunt keeps its ten waves)
                        log.Wave *= 2;
            }
            Perks.Clean(p);  // drop a perk that isn't unlocked (a hand-edited file) or no longer fits the slots
            p.LoadedVersion = FormatVersion;
        }

        static string FilePath => Path.Combine(Folder, "profile.txt");
        static string BackupPath => FilePath + ".bak";

        /// Reads one file: null if it is missing, unreadable, or doesn't read as a whole profile.
        static Profile TryRead(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return null;
                var p = Parse(File.ReadAllText(path));
                return p.Valid ? p : null;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// Moves a bad file out of the way (never overwritten or deleted), so the next Save can't destroy it.
        static void SetAside(string path, string label)
        {
            try
            {
                if (File.Exists(path))
                    File.Copy(path, Path.Combine(Folder, "profile." + label + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".txt"), true);
            }
            catch (IOException ex) { Diag.Warn("profile: couldn't keep a copy of the " + label + " profile.txt", ex); }
            catch (UnauthorizedAccessException ex) { Diag.Warn("profile: couldn't keep a copy of the " + label + " profile.txt", ex); }
        }

        static Profile Load()
        {
            LoadNote = "";
            if (Folder == null)
                return new Profile();
            bool mainExists = false;
            try { mainExists = File.Exists(FilePath); } catch (IOException) { } catch (UnauthorizedAccessException) { }  // (treated as missing: the backup is tried next)
            var p = TryRead(FilePath);
            if (p != null)
            {
                if (p.SkippedLines > 0)
                {
                    SetAside(FilePath, "damaged");  // keep the lines that were dropped
                    LoadNote = "profile.txt had " + p.SkippedLines + " damaged line(s); a copy was kept";
                }
                return p;
            }
            // Missing, cut off or unreadable: try the backup from the save before last.
            var b = TryRead(BackupPath);
            if (mainExists)
                SetAside(FilePath, "corrupt");
            if (b != null)
            {
                LoadNote = mainExists ? "profile.txt was damaged; restored from profile.txt.bak" : "profile.txt was missing; restored from profile.txt.bak";
                return b;
            }
            if (mainExists)
                LoadNote = "profile.txt was damaged and there is no backup; a copy was kept and a new profile started";
            return new Profile();
        }

        /// Writes it (temp file first, then swapped in with the old file kept as profile.txt.bak, so a crash can't
        /// leave half a profile or none). False if it couldn't write; LastSaveFailed says so for the front end.
        public bool Save()
        {
            if (Folder == null)
                return true;
            bool ok = SaveTo(Folder);
            LastSaveFailed = !ok;
            return ok;
        }

        /// Writes it into any profile folder (ProfileStore uses this for profiles that aren't the active one).
        public bool SaveTo(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                SaveStore.SafeWrite(Path.Combine(folder, "profile.txt"), ToText(), Path.Combine(folder, "profile.txt.bak"));
                return true;
            }
            catch (IOException ex) { Diag.Warn("profile: couldn't save to " + folder, ex); }
            catch (UnauthorizedAccessException ex) { Diag.Warn("profile: couldn't save to " + folder, ex); }
            return false;
        }
    }
}
