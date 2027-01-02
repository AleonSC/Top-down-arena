using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Arena
{
    /// Developer tools (the F1 menu): jump to a wave, edit players' stats by hand, god mode.
    /// Everything that changes the run runs on the host; stat edits are sent to everyone so each
    /// peer's stats (recomputed from upgrades plus these overrides) still agree.
    public partial class Game
    {
        /// Every editable stat, in declaration order (the index is what goes over the network).
        public static readonly FieldInfo[] StatFields = SortedStatFields();

        static FieldInfo[] SortedStatFields()
        {
            var f = typeof(Stats).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(f, (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
            return f;
        }

        public static float StatValue(Stats s, int field)
        {
            object v = StatFields[field].GetValue(s);
            if (v is bool) return (bool)v ? 1f : 0f;
            if (v is int) return (int)v;
            return (float)v;
        }

        static void SetStat(Stats s, int field, float value)
        {
            var f = StatFields[field];
            if (f.FieldType == typeof(bool)) f.SetValue(s, value != 0f);
            else if (f.FieldType == typeof(int)) f.SetValue(s, (int)Math.Round(value));
            else f.SetValue(s, value);
        }

        void ApplyStatOverrides(Player p)
        {
            foreach (var kv in p.StatOverrides)
                SetStat(p.Stats, kv.Key, kv.Value);
        }

        // --- Host commands --------------------------------------------------------

        public void DevSetStat(int id, int field, float value)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p) || field < 0 || field >= StatFields.Length)
                return;
            p.StatOverrides[field] = value;
            DevUsed(p.Name + ": " + StatFields[field].Name + " set to " + value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            Recalc(p);
            BroadcastDevStats(p);
        }

        /// Back to what their upgrades give.
        public void DevResetStats(int id)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p))
                return;
            p.StatOverrides.Clear();
            DevUsed(p.Name + ": stats reset");
            Recalc(p);
            BroadcastDevStats(p);
        }

        public void DevSetGod(int id, bool on)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p))
                return;
            if (p.DevGod != on)
                DevUsed(p.Name + ": god mode " + (on ? "on" : "off"));
            p.DevGod = on;
            BroadcastDevStats(p);
        }

        /// Dev: put `count` of an enemy in a row in front of this player (a boss comes in the middle of the arena, as on its wave; the Twin
        /// Reapers both). Host only, while a wave is on; returns how many were spawned. They count toward the wave like any enemy.
        public int DevSpawnEnemy(int id, EnemyType type, int count, bool elite)
        {
            Player p;
            if (!IsHost || State != MatchState.Fighting || !Players.TryGetValue(id, out p))
                return 0;
            var d = Defs.Get(type);
            count = Math.Max(1, Math.Min(count, 20));
            if (d.IsBoss)
            {
                for (int i = 0; i < (type == EnemyType.ReaperOfDusk ? 1 : count); i++)
                {
                    SpawnEnemy(type);
                    if (type == EnemyType.ReaperOfDusk)
                        SpawnEnemy(EnemyType.ReaperOfDawn);
                }
                DevUsed(p.Name + ": spawned " + d.Name);
                return type == EnemyType.ReaperOfDusk ? 2 : count;
            }
            V2 fwd = V2.FromAngle(p.Aim);
            V2 side = new V2(-fwd.Y, fwd.X);
            float gap = d.Radius * 2f + 16f;
            for (int i = 0; i < count; i++)
            {
                int row = i / 6, inRow = Math.Min(6, count - row * 6);
                V2 at = p.Pos + fwd * (300f + row * gap) + side * ((i % 6 - (inRow - 1) / 2f) * gap);
                SpawnEnemyAt(type, ClampToArena(at, d.Radius + 20f), 0.9f, 0, elite);
            }
            DevUsed(p.Name + ": spawned " + count + " " + d.Name);
            return count;
        }

        /// Dev: drop an upgrade a few steps in front of this player, exactly as a treasure chest drops theirs (a Loot only they see:
        /// walk onto it, then take it (G) or discard it (X)). Host only, and only an upgrade that could be offered to their build
        /// (their class, abilities and weapon); true when it was dropped. Marks the run as a dev run.
        public bool DevSpawnLoot(int id, int upgrade)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || upgrade < 0 || upgrade >= Upgrades.All.Length || !Players.TryGetValue(id, out p))
                return false;
            if (!Upgrades.Available(upgrade, OfferFor(p)))
                return false;
            int n = 0;
            foreach (var l in Loots.Values)
                if (l.Owner == id)
                    n++;
            V2 fwd = V2.FromAngle(p.Aim);
            V2 side = new V2(-fwd.Y, fwd.X);
            float shift = ((n + 1) / 2) * 44f * (n % 2 == 1 ? 1f : -1f);
            var loot = new Loot { Id = nextLootId++, Owner = id, Upgrade = upgrade, Pos = ClampToArena(p.Pos + fwd * 90f + side * shift, 20f) };
            Loots[loot.Id] = loot;
            BroadcastFx(FxKind.Ring, loot.Pos, Upgrades.ColorOf(Upgrades.All[upgrade]), 40f, 0.4f, Sfx.None);
            DevUsed(p.Name + ": spawned " + Upgrades.All[upgrade].Name);
            SendSnapshot();
            return true;
        }

        /// Dev: put a gadget on the floor a few steps in front of this player, full, as their own copy (only they see it and can pick it up;
        /// walk onto it). Host only, in a match; true when it was dropped. Marks the run as a dev run.
        public bool DevSpawnGadget(int id, GadgetId kind)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || kind >= GadgetId.None || !Players.TryGetValue(id, out p))
                return false;
            int n = 0;
            foreach (var g in Gadgets.Values)
                if (g.Owner == id)
                    n++;
            V2 fwd = V2.FromAngle(p.Aim);
            V2 side = new V2(-fwd.Y, fwd.X);
            float shift = ((n + 1) / 2) * 40f * (n % 2 == 1 ? 1f : -1f);
            var gad = SpawnGadget(kind, ClampToArena(p.Pos + fwd * 80f + side * shift, 14f), GadgetTime(kind));
            gad.Owner = id;
            BroadcastFx(FxKind.Ring, gad.Pos, Rgba.Gold, 36f, 0.4f, Sfx.None);
            DevUsed(p.Name + ": spawned a " + GadgetName(kind));
            SendSnapshot();
            return true;
        }

        /// Dev: a treasure chest of this kind a few steps in front of this player, opened like any chest (walk up to it; everyone gets their
        /// own item). It doesn't hold the wave. Host only, in a match; true when it was placed. Marks the run as a dev run.
        public bool DevSpawnChest(int id, ChestKind kind)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || kind > ChestKind.Generic || !Players.TryGetValue(id, out p))
                return false;
            V2 fwd = V2.FromAngle(p.Aim);
            V2 at = ClampToArena(p.Pos + fwd * 110f, ChestW);
            for (int i = 0; i < 8 && ChestNear(at); i++)  // (several in a row: side by side, not stacked)
                at = ClampToArena(at + new V2(-fwd.Y, fwd.X) * (ChestW + 16f), ChestW);
            var c = SpawnChest(at, kind, null, false);
            BroadcastFx(FxKind.Ring, c.Pos, Rgba.Gold, 50f, 0.4f, Sfx.None);
            DevUsed(p.Name + ": spawned a " + kind + " chest");
            SendSnapshot();
            return true;
        }

        /// Dev: scatter `amount` vectors as pickups in front of this player, their own copies, picked up by walking over
        /// them like a kill's drop (at most 40 pickups, the bigger ones worth more). Host only, in a match; true when dropped. Marks a dev run.
        public bool DevSpawnCoins(int id, int amount)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || amount <= 0 || !Players.TryGetValue(id, out p))
                return false;
            amount = Math.Min(amount, 100000);
            int each = Math.Max(1, (amount + 39) / 40);
            V2 at = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * 110f, 40f);
            for (int left = amount; left > 0; )
            {
                int v = Math.Min(each, left);
                left -= v;
                AddCoin(id, v, at, 0f, 38f);
            }
            BroadcastFx(FxKind.Ring, at, new Rgba(0.3f, 0.88f, 1f), 46f, 0.4f, Sfx.None);
            DevUsed(p.Name + ": spawned " + amount + " vectors");
            SendSnapshot();
            return true;
        }

        bool ChestNear(V2 at)
        {
            foreach (var q in Props.Values)
                if (q.Kind == PropKind.Chest && q.Pos.CloserThan(at, ChestW + 8f))
                    return true;
            return false;
        }

        /// Dev: set this player's relic slot straight away (RelicId.None empties it); the old relic is gone. Host only, in a match; true when
        /// it changed. Marks the run as a dev run.
        public bool DevSetRelic(int id, RelicId relic)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || relic > RelicId.None || !Players.TryGetValue(id, out p) || p.Relic == relic)
                return false;
            p.Relic = relic;
            Recalc(p);  // (a faction relic changes stats)
            if (relic != RelicId.None)
                BroadcastFx(FxKind.Ring, p.Pos, Rgba.Gold, 90f, 0.5f, Sfx.Pick);
            DevUsed(p.Name + ": relic " + (relic == RelicId.None ? "removed" : "set to " + Relics.Name(relic)));
            SendSnapshot();
            return true;
        }

        public void DevHeal(int id)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p))
                return;
            DevUsed(p.Name + ": healed");
            if (p.Downed)
                RevivePlayer(p, 1f);
            p.Hp = p.MaxHp;
            p.ParryHp = ParryMax(p);
            p.ParryBroken = 0f;
        }

        public void DevLevelUp(int id)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p))
                return;
            DevUsed(p.Name + ": level up");
            LevelUpPlayer(p);  // same path as XP: milestone levels queue their pick too
            if (State == MatchState.Intermission && p.Offer == null)
                NextOffer(p);
        }

        /// Kill every enemy on the field as this player's kills: XP, score, drops, gold and kill credit as usual (the
        /// next collision pass handles each death). Shields, bubbles and a boss's immunity don't save them.
        /// Returns how many died.
        public int DevKillAll(int id)
        {
            if (!IsHost || State == MatchState.Idle)
                return 0;
            Player p;
            Players.TryGetValue(id, out p);
            int n = 0;
            foreach (var e in Enemies.Values)
            {
                if (e.Hp <= 0f)
                    continue;
                if (p != null)
                {
                    CreditDealt(p, e.Hp);
                    if (e.Def.IsBoss)
                        p.Run.BossDamage += e.Hp;
                }
                e.LastHitBy = id;
                e.BubbleHp = 0f;
                e.ShieldHp = 0f;
                e.Hp = 0f;
                n++;
            }
            if (n > 0)
                DevUsed((p != null ? p.Name : "Host") + ": killed all " + n + " enemies");
            return n;
        }

        /// F1 "Freeze enemies": enemies stop moving and shooting and no new ones spawn (host only; they can still be
        /// killed). Checked in TickEnemies (EnemyAI.cs) and the Fighting spawner (Waves.cs).
        public bool DevFreeze;

        public void DevSetFreeze(bool on)
        {
            if (!IsHost)
                return;
            if (DevFreeze != on)
                DevUsed("enemies " + (on ? "frozen" : "unfrozen"));
            DevFreeze = on;
        }

        /// Clear the arena and start the given wave after a short countdown.
        public void DevJumpToWave(int wave, bool boss = false)
        {
            if (!IsHost || State == MatchState.Idle)
                return;
            wave = Math.Max(1, Math.Min(Endless ? 999 : MaxWave, wave));
            DevUsed((boss ? "jumped to the boss after wave " : "jumped to wave ") + wave);
            spawnQueue.Clear();
            squadQueue.Clear();
            Enemies.Clear();
            ResetBossState();
            Zones.Clear();
            Hazards.Clear();
            Cages.Clear();
            RemoveTemporaryMinions();
            HostClearEnemyBullets();
            CloseUnusedPortal();  // (a wave cut short never opens its locked Data Gate)
            foreach (var p in Players.Values)
                if (p.Downed)
                    RevivePlayer(p, 1f);
            Wave = boss ? wave : wave - 1;
            Leg = Wave > 0 ? 1 : 0;  // (a Campaign: the jump lands on the first leg of wave n)
            BossSlot = !boss && Bosses.Slotted && IsBossWave(Wave);  // (jumping to wave n lands on regular wave n, not the boss before it; boss: the boss after wave n)
            State = MatchState.Intermission;
            StateTimer = 2f;
            foreach (var p in Players.Values)
                if (p.Offer == null && !InChallenge(p))
                    NextOffer(p);  // (levels won in the fight that was cut short: the break waits on their picks, so they are offered now)
            DoLog("dev: jumping to " + (boss ? "the boss after " : "") + "wave " + wave);
        }

        /// The boss wave SKIP TO BOSS goes to, in a Campaign: the next boss, or the one after it while that one is up already (its break
        /// or its fight). 0: none.
        public int DevNextBoss
        {
            get
            {
                if (Mode != GameMode.Campaign || State != MatchState.Intermission && State != MatchState.Fighting)
                    return 0;
                bool there = BossSlot || BossNext && State == MatchState.Intermission;
                int wave = Bosses.NextBossWaveFrom(there ? Wave + 1 : Math.Max(1, Wave));
                return Endless || wave <= MaxWave ? wave : 0;
            }
        }

        /// The level a player typically has as each Campaign boss arrives, measured (Tools/SimTest/run.sh 1 1 levels: solo and duo alike, a trio
        /// about 2 ahead); past the last (endless), 3 more a boss.
        static readonly int[] BossLevels = { 8, 14, 18, 24, 29, 33, 36, 39, 43, 46 };

        /// The level SKIP TO BOSS brings everyone to for the boss after track wave `wave`.
        public static int TypicalBossLevel(int wave)
        {
            int boss = Math.Max(0, wave / CampaignBosses.Every - 1), last = BossLevels.Length - 1;
            return BossLevels[Math.Min(boss, last)] + 3 * Math.Max(0, boss - last);
        }

        /// SKIP TO BOSS: straight to the break before the next boss (DevNextBoss), with everyone levelled up to what they'd typically have by
        /// then. It is the usual break: the picks first, then the wave box and the boss gate, so the fight waits until the team goes.
        public void DevSkipToBoss()
        {
            int wave = DevNextBoss;
            if (!IsHost || wave == 0 || beamClock >= 0f)  // (not halfway through a beam)
                return;
            DevJumpToWave(wave, true);
            int level = TypicalBossLevel(wave);
            foreach (var p in Players.Values)
                while (p.Level < level)
                    LevelUpPlayer(p);
            SummariseWave();  // (the wave box and the boss gate come with a wave's report: WaveReady.cs, BossGate.cs)
            SendWaveSummary();
            ClearReady();
            SendSnapshot();
        }

        void BroadcastDevStats(Player p)
        {
            var w = Proto.Begin(Msg.DevStats);
            w.Write(p.Id);
            w.Write(p.DevGod);
            w.Write((byte)p.StatOverrides.Count);
            foreach (var kv in p.StatOverrides)
            {
                w.Write((byte)kv.Key);
                w.Write(kv.Value);
            }
            session.Broadcast(Proto.End(w));
        }

        void ReadDevStats(BinaryReader r)
        {
            int id = r.ReadInt32();
            bool god = r.ReadBoolean();
            int n = r.ReadByte();
            var overrides = new Dictionary<int, float>();
            for (int i = 0; i < n; i++)
            {
                int field = r.ReadByte();
                overrides[field] = r.ReadSingle();
            }
            Player p;
            if (!Players.TryGetValue(id, out p))
                return;
            p.DevGod = god;
            p.StatOverrides = overrides;
            Recalc(p);
        }
    }
}
