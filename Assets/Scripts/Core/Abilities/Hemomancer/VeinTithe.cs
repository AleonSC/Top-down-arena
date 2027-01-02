using System;

namespace Arena
{
    /// Vein Tithe, the "Open Heart" (Tank Hemomancer ultimate; Docs/VeinTitheRework.md).
    ///   cast    you tear your chest open and your heart rises over you (TitheOut s). A barbed artery then runs to every enemy within TitheRadius (not those
    ///           still spawning, nor training dummies), and to any that comes inside while it lasts.
    ///   held    from the moment its artery strikes (`TitheStrikeAt`: the nearest first) an enemy can't move or shoot (`Enemy.GraspT`, topped up every tick), also
    ///           once it's out of range, for TitheLen s in all (mastered TitheLenMastered).
    ///   cost    from TitheReach s on, TitheCost of your max health a second for each one (a boss TitheBossMult times that; mastered TitheMasteredCost times). It's
    ///           not a hit: no hit grace, nothing cuts it. Meanwhile you deal TitheOutputMult of your damage and move at TitheSlow speed (`Player.Speed`).
    ///   ending  for the last TitheCrush s (`TitheEnding`) you pull the heart down and pay nothing, then crush it (`BurstTithe`): everyone held takes TitheBurstDmg and is
    ///           stunned TitheStun s, and all but Heavies and bosses are thrown up and out. It comes when the time runs out, at the blood floor, or
    ///           when you press the key again (`TithePress`, once the heart has hold of them: TitheReach s; no cooldown spent).
    ///   let go  going down, or another ultimate in the slot: they are only let go (`EndTithe`, `FxKind.TitheSnap` for each).
    /// `Player.TitheClock` (seconds since the cast, 0 = off), `Player.Tithed` (who's held, in the order they were taken) and `Player.UltT` (the time left, so the
    /// ending too) are replicated: every screen draws the same from them (Game/Views/Models/OpenHeartMoves.cs; from above: Game/VeinTitheLook.cs).
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef VeinTitheDef() => new AbilityDef
        {
            Id = AbilityId.VeinTithe, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = AbilityDef.Ult,
            Name = "Vein Tithe", Cooldown = 75f, Desc = "Your heart binds every enemy on screen at the cost of your health. Press again to crush it: they all burst.",
            Capstone = "Lasts 20 s and costs 25% less.",
            Bot = b => b.Danger && b.HaveTarget && b.Me.Hp > b.Me.MaxHp * 0.6f,
        };

        public const float TitheLen = 15f, TitheLenMastered = 20f, TitheReach = 1.2f, TitheReachStep = 0.05f, TitheReachTime = 0.55f;
        public const float TitheCost = 0.004f, TitheBossMult = 4f, TitheMasteredCost = 0.75f, TitheOutputMult = 0.6f, TitheSlow = 0.65f;
        public const float TitheRadius = 380f;  // max reach around the player: only enemies inside it are tethered
        const float TitheHold = 0.25f;  // how long each tick tops up an enemy's hold
        public const float TitheOut = 0.72f, TitheStrikePerPx = 0.0009f;  // the heart is out, and how long its arteries take a px
        public const float TitheBeat = 0.7f, TitheBeatFrom = 1.35f;  // it beats (what's seen and heard of it; nothing else happens on a beat)
        public const float TitheCrush = 0.55f, TitheBurstDmg = 120f, TitheStun = 0.6f, TitheThrow = 0.5f, TitheShove = 52f, TitheShoveHeavy = 14f;
        public const float TitheBurstFx = 1.3f;
        static readonly Rgba TitheBlood = new Rgba(0.85f, 0.12f, 0.2f);

        /// A Vein Tithe is holding enemies for this player.
        public static bool TitheActive(Player p) => p.TitheClock > 0f;

        /// The heart is being pulled down and squeezed: TitheCrush s, then it bursts.
        public static bool TitheEnding(Player p) => TitheActive(p) && p.UltT <= TitheCrush;

        /// Pressing this slot ends the Vein Tithe it's holding instead of casting again.
        public bool TithePress(Player p, int slot) => p.Slots[slot].Id == AbilityId.VeinTithe && TitheActive(p);

        /// Host: the key again. Nothing until the arteries have hold of them, or once it's ending anyway.
        void PressTithe(Player p)
        {
            if (p.TitheClock < TitheReach || TitheEnding(p))
                return;
            p.UltT = TitheCrush;
        }

        /// When (by TitheClock) the artery strikes an enemy `dist` px away that it went for at `since`.
        public static float TitheStrikeAt(float since, float dist) => Math.Max(since, TitheOut) + 0.02f + dist * TitheStrikePerPx;

        /// How many times the heart has beaten.
        public static int TitheBeats(float clock) => clock < TitheBeatFrom ? 0 : 1 + (int)((clock - TitheBeatFrom) / TitheBeat);

        /// Damage multiplier on everything you deal while it lasts (HurtEnemy).
        public static float TitheOutput(Player p) => TitheActive(p) ? TitheOutputMult : 1f;

        /// How far the tendril to the `k`th held enemy has grown, 0 to 1, `el` seconds after the cast: each starts a little after the one before.
        public static float TitheGrown(float el, int k)
        {
            float x = Math.Max(0f, Math.Min(1f, (el - k * TitheReachStep) / TitheReachTime));
            return x < 0.5f ? 2f * x * x : 1f - (float)Math.Pow(-2f * x + 2f, 2f) / 2f;
        }

        /// What the held enemies cost you per second right now, as a fraction of your max health.
        public float TitheRate(Player p)
        {
            float rate = 0f;
            foreach (int id in p.Tithed)
            {
                Enemy e;
                if (TryFoe(id, out e) && e.Hp > 0f)
                    rate += TitheCost * (e.Def.IsBoss ? TitheBossMult : 1f);
            }
            return rate * (Mastered(p, AbilityId.VeinTithe) ? TitheMasteredCost : 1f);
        }

        void CastTithe(Player p, bool cap)
        {
            p.UltT = cap ? TitheLenMastered : TitheLen;
            p.TitheClock = 0.0001f;
            p.TithePower = castPower;
            p.TitheSqueezed = false;
            p.Tithed.Clear();
            p.TitheStrikes.Clear();
            var near = new System.Collections.Generic.List<Enemy>();
            foreach (var e in Enemies.Values)
                if (Targetable(e) && e.Pos.DistanceTo(p.Pos) <= TitheRadius)
                    near.Add(e);
            near.Sort((a, b) =>
            {
                int c = a.Pos.DistanceTo(p.Pos).CompareTo(b.Pos.DistanceTo(p.Pos));
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            foreach (var e in near)
                TakeTithe(p, e);
            BroadcastFx(FxKind.Ring, p.Pos, TitheBlood, 1f, 0.1f, Sfx.VeinTitheSpread);  // (for its sound: the heart itself is the show)
        }

        /// An artery goes for `e`.
        static void TakeTithe(Player p, Enemy e)
        {
            if (p.Tithed.Count >= 255)
                return;
            p.Tithed.Add(e.Id);
            p.TitheStrikes[e.Id] = TitheStrikeAt(p.TitheClock, e.Pos.DistanceTo(p.Pos));
        }

        /// Its artery has struck it.
        static bool TitheStruck(Player p, int id)
        {
            float at;
            return p.TitheStrikes.TryGetValue(id, out at) && p.TitheClock >= at;
        }

        static void StopTithe(Player p)
        {
            p.TitheClock = 0f;
            p.Tithed.Clear();
            p.TitheStrikes.Clear();
            p.UltT = 0f;
        }

        /// Every artery lets go and that's all. `snap` sends the let-go effect (not when the player's slot changed under them).
        void EndTithe(Player p, bool snap)
        {
            if (p.TitheClock <= 0f)
                return;
            if (snap && p.Tithed.Count > 0)
                BroadcastSound(Sfx.VeinTitheSnap);
            if (snap)
                foreach (int id in p.Tithed)
                {
                    Enemy e;
                    if (TryFoe(id, out e) && e.Hp > 0f)
                        BroadcastFx(FxKind.TitheSnap, p.Pos, e.Pos, TitheBlood.WithAlpha(e.Def.IsBoss ? 1f : 0.5f), e.Radius, TitheReachTime + 0.2f, Sfx.None);
                }
            StopTithe(p);
        }

        /// The heart is crushed: the burst runs out along the arteries to everyone it holds (TickTitheBursts). It's over by then, so TitheOutput doesn't cut the damage.
        void BurstTithe(Player p)
        {
            foreach (int id in p.Tithed)
            {
                Enemy e;
                if (TitheStruck(p, id) && TryFoe(id, out e))
                    titheBursts.Add(new TitheBurstRun { Owner = p.Id, Foe = id, Wait = TitheBurstAfter(e.Pos.DistanceTo(p.Pos)), Dmg = TitheBurstDmg * p.TithePower });
            }
            StopTithe(p);
            BroadcastFx(FxKind.TitheCrush, p.Pos, new V2(p.Id, 0f), TitheBlood, 210f, TitheBurstFx, Sfx.VeinTitheBurst);
        }

        struct TitheBurstRun { public int Owner, Foe; public float Wait, Dmg; }
        readonly System.Collections.Generic.List<TitheBurstRun> titheBursts = new System.Collections.Generic.List<TitheBurstRun>();

        /// How long after the heart is crushed an enemy `dist` px away bursts (still held till then: TitheHold).
        public static float TitheBurstAfter(float dist) => Math.Min(TitheHold, 0.03f + dist * 0.0006f);

        void TickTitheBursts(float dt)
        {
            for (int i = 0; i < titheBursts.Count; i++)
            {
                var run = titheBursts[i];
                run.Wait -= dt;
                titheBursts[i] = run;
                if (run.Wait > 0f)
                    continue;
                titheBursts.RemoveAt(i--);
                Enemy e;
                Player p;
                if (!TryFoe(run.Foe, out e) || e.Hp <= 0f || !Players.TryGetValue(run.Owner, out p))
                    continue;
                BroadcastFx(FxKind.TitheBurst, e.Pos, new V2(p.Id, e.Id), TitheBlood.WithAlpha(Heavy(e) ? 1f : 0.5f), e.Radius, TitheBurstFx, Sfx.None);
                HurtEnemy(e, run.Dmg, p.Id);
                if (e.Hp <= 0f)
                    continue;
                Stun(e, TitheStun);
                if (e.Def.IsBoss)
                    continue;
                ShoveFrom(e, p.Pos, Heavy(e) ? TitheShoveHeavy : TitheShove);
                Launch(e, TitheThrow);  // (not a Heavy)
            }
        }

        /// Host, every tick: keep the held enemies held, drop the dead, charge for the rest, and end it.
        void TickTithe(float dt)
        {
            TickTitheBursts(dt);
            foreach (var p in Players.Values)
            {
                if (p.TitheClock <= 0f)
                    continue;
                bool own = p.Slots[Upgrades.UltSlot].Id == AbilityId.VeinTithe;
                if (p.Downed || !own)
                {
                    EndTithe(p, own);
                    continue;
                }
                if (p.UltT <= 0f)
                {
                    BurstTithe(p);
                    continue;
                }
                int beats = TitheBeats(p.TitheClock);
                p.TitheClock += dt;
                p.Tithed.RemoveAll(id => { Enemy d; return !TryFoe(id, out d) || d.Hp <= 0f; });
                bool ending = TitheEnding(p);
                if (!ending)
                    foreach (var e in Enemies.Values)
                        if (Targetable(e) && e.Pos.DistanceTo(p.Pos) <= TitheRadius && !p.Tithed.Contains(e.Id))
                            TakeTithe(p, e);
                foreach (int id in p.Tithed)
                    if (TitheStruck(p, id))
                        Enemies[id].GraspT = Math.Max(Enemies[id].GraspT, TitheHold);
                if (ending)
                {
                    if (!p.TitheSqueezed)
                        BroadcastSound(Sfx.VeinTitheCrush);
                    p.TitheSqueezed = true;
                    continue;
                }
                if (p.Tithed.Count > 0 && TitheBeats(p.TitheClock) > beats)
                    BroadcastSound(Sfx.VeinTitheThrob);
                if (p.TitheClock < TitheReach || p.DevGod)
                    continue;
                float cost = p.MaxHp * TitheRate(p) * dt;
                if (cost <= 0f)
                    continue;
                PayHealth(p, cost / p.Stats.HealthCostMult, "Vein Tithe");  // (Bloodthirst doesn't cut it, as before)
                if (AtHealthFloor(p))  // the blood floor: the heart is crushed there instead of downing you
                    p.UltT = Math.Min(p.UltT, TitheCrush);
            }
        }

        // --- Network: the player's Vein Tithe fields (SyncPlayer) ---

        void SyncVeinTithe(NetSync s, Player p)
        {
            s.Float(ref p.TitheClock);  // Vein Tithe
            int tithed = Math.Min(255, p.Tithed.Count);
            s.Byte(ref tithed);
            if (s.Reading)
                p.Tithed.Clear();
            for (int k = 0; k < tithed; k++)
            {
                int held = s.Reading ? 0 : p.Tithed[k];
                s.Int(ref held);
                if (s.Reading)
                    p.Tithed.Add(held);
            }
        }
    }
}
