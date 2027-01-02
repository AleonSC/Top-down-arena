using System;
using System.Collections.Generic;

namespace Arena
{
    /// Blood Freeze (Healer Hemomancer ability, replaces Siphon Field), from Docs/Mockups/blood-freeze.html.
    /// You pay 25% of your max health, a rune circle spins up at your feet for FreezeCharge s, then a shockwave bursts out to
    /// FreezeMaxR around you (FreezeSweep s, slowing as it goes, `FreezeWaveR`): a close-range panic button, not a map-wide pause. Every enemy it reaches is frozen (`Enemy.FrozenT`: no moving, no shooting)
    /// for FreezeTime s, a boss for FreezeBossTime s. Enemies still spawning and anything that turns up after the wave
    /// has passed are skipped, and allies are untouched. It does no damage; mastered, frozen enemies take FreezeVuln times the damage
    /// (`Enemy.IceT` and `IceMult`, applied in `HurtEnemy`). Hungry Earth adds `Stats.FreezeBonusTime` seconds.
    /// The cast sends one `FxKind.BloodFreeze`; every screen draws the whole show from its age (Game/BloodFreezeLook.cs).
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BloodFreezeDef() => new AbilityDef
        {
            Id = AbilityId.BloodFreeze, Kit = Kit.Hemomancer, Role = Role.Healer, Choice = 1,
            Name = "Blood Freeze", Cooldown = 14f, HealthCost = 0.25f, Desc = "Freeze every enemy near you at a cost of health; enemies that die frozen heal you.",
            Capstone = "Frozen enemies take 25% more damage.",
            Bot = b => b.Danger && b.Me.Hp > b.Me.MaxHp * 0.5f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef BloodFreezeCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BloodFreeze, MaxStacks = 2, Name = "Hungry Earth", Desc = "Blood Freeze holds everything 1.5 s longer",
            Apply = s => { s.FreezeBonusTime += 1.5f; } };

        public const float FreezeCharge = 0.55f, FreezeSweep = 0.4f, FreezeMaxR = 260f;
        public const float FreezeTime = 5f, FreezeBossTime = 3f, FreezeThaw = 0.6f, FreezeVuln = 1.25f;

        class FreezeWave
        {
            public V2 Pos;
            public int Owner;
            public float Age, Bonus;
            public bool Cap;
            public HashSet<int> Hit = new HashSet<int>();
        }
        readonly List<FreezeWave> freezeWaves = new List<FreezeWave>();

        /// How far the wave has gone `age` seconds after the cast: nothing while charging, then fast and slowing (ease out).
        public static float FreezeWaveR(float age)
        {
            if (age < FreezeCharge)
                return 0f;
            float u = Math.Min(1f, (age - FreezeCharge) / FreezeSweep);
            return FreezeMaxR * (1f - (float)Math.Pow(1f - u, 3f));
        }

        /// The age at which the wave reaches distance `d` (the inverse of `FreezeWaveR`).
        public static float FreezeWaveAt(float d)
        {
            float f = Math.Max(0f, Math.Min(1f, d / FreezeMaxR));
            return FreezeCharge + FreezeSweep * (1f - (float)Math.Pow(1f - f, 1f / 3f));
        }

        /// Seconds a regular enemy stays frozen for a cast with `bonus` extra seconds (a boss: FreezeTime - FreezeBossTime less).
        public static float FreezeHold(bool boss, float bonus) => (boss ? FreezeBossTime : FreezeTime) + bonus;

        /// How long the whole effect lasts: charge, wave, the longest freeze, the thaw.
        public static float FreezeFxTime(float bonus) => FreezeCharge + FreezeSweep + FreezeTime + bonus + FreezeThaw;

        void CastBloodFreeze(Player p, bool cap, float bonus)
        {
            freezeWaves.Add(new FreezeWave { Pos = p.Pos, Owner = p.Id, Bonus = bonus, Cap = cap });
            BroadcastFx(FxKind.BloodFreeze, p.Pos, new V2(p.Id, FreezeTime + bonus), new Rgba(0.88f, 0.16f, 0.29f, cap ? 1f : 0.5f), FreezeMaxR, FreezeFxTime(bonus), Sfx.BloodFreezeWave);
        }

        /// Host, every tick: the waves move out and freeze what they reach; the ice timers run down.
        void TickBloodFreeze(float dt)
        {
            for (int i = freezeWaves.Count - 1; i >= 0; i--)
            {
                var w = freezeWaves[i];
                w.Age += dt;
                if (w.Age >= FreezeCharge)
                {
                    float r = FreezeWaveR(w.Age);
                    foreach (var e in Enemies.Values)
                    {
                        if (!Targetable(e) || w.Hit.Contains(e.Id) || e.Pos.FartherThan(w.Pos, r + e.Radius))
                            continue;
                        w.Hit.Add(e.Id);
                        float hold = FreezeHold(e.Def.IsBoss, w.Bonus);
                        Hold(e, hold);
                        e.IceT = hold;
                        e.IceBy = w.Owner;
                        e.IceMult = w.Cap ? FreezeVuln : 1f;
                    }
                }
                if (w.Age >= FreezeCharge + FreezeSweep + 0.1f)
                    freezeWaves.RemoveAt(i);
            }
            foreach (var e in Enemies.Values)
                if (e.IceT > 0f)
                {
                    e.IceT -= dt;
                    if (e.IceT <= 0f)
                    {
                        e.IceT = 0f;
                        e.IceMult = 1f;
                    }
                }
        }

        public const float FreezeKillHeal = 0.03f;  // an enemy that dies frozen gives whoever froze it this share of their max health

        /// Host (HemomancerKit.OnKill): an enemy that dies while still frozen heals the Hemomancer who froze it, whoever kills it.
        public void FreezeKill(Enemy e)
        {
            Player p;
            if (e.IceT <= 0f || !Players.TryGetValue(e.IceBy, out p) || p.Downed)
                return;
            Heal(p, p.MaxHp * FreezeKillHeal, p);
        }
    }
}
