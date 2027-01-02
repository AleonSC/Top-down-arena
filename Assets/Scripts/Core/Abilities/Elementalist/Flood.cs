using System;
using System.Collections.Generic;

namespace Arena
{
    /// Flood, the Tank Elementalist's 4th choice (`AbilityId.Flood`, `AbilityDef.Fourth`: the lobby's 4th choice),
    /// the Wellspring (Docs/FloodRework.md). You drive both fists into the floor, it cracks, and water bursts up through it:
    ///   the blow: FloodLead s after the press; till then nothing is there, and the zone stays at your feet;
    ///   the water: a `ZoneKind.Flood` zone that stays where your fists came down, running out to FloodRadius over FloodGrow s (FloodReach).
    ///     As its front comes to each enemy, once: FloodSurgeDamage, thrown up FloodSurgeAir s and FloodSurgePush px back (heavies and bosses only
    ///     rock). Whoever walks in later than that is only waded down;
    ///   the pool: lasts FloodTime s, then drains over FloodDrain s (inert meanwhile);
    ///   wading: every enemy in it is slowed FloodSlow (Heavy enemies and bosses FloodSlowHeavy, through `Enemy.WadeMult`, as the usual
    ///     slow skips them) and kept **wet** (Tsunami.cs: slowed 30%, lightning arcs to it) for as long as it's in and FloodWetAfter s after.
    /// Mastered (Deluge): FloodRadiusMastered wide and FloodTimeMastered s. Its Rare card High Tide adds Stats.FloodRadiusMult and FloodBonusTime.
    /// Replicated as an ordinary zone (Pos, Radius, T, Duration), so every screen spreads, churns and drains it the same (Game/FloodLook.cs).
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef FloodDef() => new AbilityDef
        {
            Id = AbilityId.Flood, Kit = Kit.Elementalist, Role = Role.Tank, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (Flood.cs)
            Name = "Flood", Cooldown = FloodCooldown, Desc = "Flood the ground around you: it throws enemies up and back, slows them and soaks them.",
            Capstone = "Deluge: the flood is 30% wider and lasts 9 s.",
            Bot = b => b.NearEnemies >= 3 || b.Danger && b.HaveTarget && b.TargetD < 260f,
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef FloodCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Flood, MaxStacks = 2, Name = "High Tide", Desc = "Flood spreads 25% wider and lasts 2 s longer",
            Apply = s => { s.FloodRadiusMult += 0.25f; s.FloodBonusTime += 2f; } };

        public const float FloodCooldown = 16f;
        public const float FloodRadius = 190f, FloodRadiusMastered = 247f, FloodGrow = 0.5f, FloodTime = 6f, FloodTimeMastered = 9f, FloodDrain = 1.2f;
        public const float FloodSlow = 0.4f, FloodSlowHeavy = 0.2f, FloodWetAfter = 3f;
        public const float FloodLead = 0.3f, FloodFrom = 0.16f;  // s from the press till the fists land; how far out the water is that moment, of its radius
        public const float FloodSurgePush = 60f, FloodSurgeDamage = 10f, FloodSurgeAir = 0.6f;

        /// Seconds since this flood was cast (its fists land at FloodLead).
        public static float FloodAge(Zone z) => z.Duration - z.T;

        /// When it starts draining, s since it was cast (its Duration less the drain).
        public static float FloodLife(Zone z) => Math.Max(0f, z.Duration - FloodDrain);

        /// Is the water up and working (not still to come, not draining)?
        public static bool FloodOn(Zone z) => z.Kind == ZoneKind.Flood && z.T > 0f && FloodAge(z) >= FloodLead && FloodAge(z) < FloodLife(z);

        /// How far the water reaches: out over FloodGrow s from the blow (easing out), all of it while it lasts, then back in as it drains.
        public static float FloodReach(Zone z) => z.Radius * FloodOut(FloodAge(z), FloodLife(z));

        /// The same, 0 to 1, `age` s since it was cast.
        public static float FloodOut(float age, float life)
        {
            if (age < FloodLead)
                return 0f;
            if (age >= life)
            {
                float k = Math.Min(1f, (age - life) / FloodDrain);
                return 1f - k * k;
            }
            float x = 1f - Math.Min(1f, (age - FloodLead) / FloodGrow);
            return 1f - (1f - FloodFrom) * x * x;
        }

        /// Is something of this radius at pos wading in the pool? (Only while it floods: a draining pool does nothing.)
        public static bool InFlood(Zone z, V2 pos, float radius) => FloodOn(z) && pos.WithinReach(z.Pos, FloodReach(z) + radius);

        /// How much an enemy in the pool is slowed: Heavy enemies and bosses less.
        public static float FloodSlowFor(Enemy e) => e.Def.IsBoss || e.Def.Heavy ? FloodSlowHeavy : FloodSlow;

        void CastFlood(Player p, bool cap, float pw)
        {
            var s = p.Stats;
            float radius = (cap ? FloodRadiusMastered : FloodRadius) * s.FloodRadiusMult;
            float time = (cap ? FloodTimeMastered : FloodTime) * pw + s.FloodBonusTime;
            AddZone(ZoneKind.Flood, p, p.Pos, radius, FloodLead + time + FloodDrain).Trampled = new HashSet<int>();  // (its sounds play from the pool: FloodLook.cs UpdateFloodSound)
        }

        /// Host, every tick, for each Flood (TickZones): the blow, then slow and soak everything wading in it.
        void TickFlood(Zone z)
        {
            float age = FloodAge(z);
            if (age < FloodLead)  // still in the air: it comes down where you do
            {
                if (Players.TryGetValue(z.Owner, out var owner) && !owner.Downed)
                    z.Pos = owner.Pos;
                return;
            }
            if (!FloodOn(z))
                return;  // draining: only the look is left
            if (age < FloodLead + FloodGrow + 0.05f)
                FloodSurge(z);
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || !InFlood(z, e.Pos, e.Radius))
                    continue;
                e.WetT = Math.Max(e.WetT, FloodWetAfter);  // wet while in, and FloodWetAfter s after (TickWet wears it off)
                if (Heavy(e))  // (LateGame.cs: Heavy enemies and bosses) the usual slow skips them, so they wade instead
                {
                    e.WadeT = Math.Max(e.WadeT, 0.2f);
                    e.WadeMult = Math.Min(e.WadeMult, 1f - FloodSlowFor(e));
                }
                else
                {
                    Slow(e, 0.2f, 1f - FloodSlowFor(e));
                }
            }
        }

        /// The jets under everyone its front has come to, each once.
        void FloodSurge(Zone z)
        {
            foreach (var e in FoesInCircle(z.Pos, FloodReach(z), by: z.Owner))
            {
                if (!z.Trampled.Add(e.Id))
                    continue;
                HurtEnemy(e, FloodSurgeDamage * z.DmgMult, z.Owner);
                if (e.Hp <= 0f)
                    continue;
                PushFoeFrom(e, z.Pos, FloodSurgePush);  // slides (Knock.cs)
                Launch(e, FloodSurgeAir);               // (not a Heavy)
            }
        }
    }
}
