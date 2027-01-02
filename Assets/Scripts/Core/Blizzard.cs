using System;

namespace Arena
{
    /// The DPS Elementalist's Blizzard (1st ability; Docs/BlizzardRework.md, "Northwind"). A wall of snow thrown out of your hands down your aim, and
    /// the wind that keeps blowing after it. A lane (ZoneKind.Blizzard: Pos where it's thrown from, Aim the way it blows, Radius how long it is):
    ///   the breath  BlizzardGust s: nothing blows yet; the lane still goes with you and your aim
    ///   the wall    its front runs the whole lane in BlizzardRun s (BlizzardFrontAt)
    ///   the wind    BlizzardBlow s from the gust on, from where you stood: what's in it is hurt and chilled (Chill.cs), and light enemies are carried
    ///               down the lane (BlizzardPush px/s, a frozen one BlizzardPushIced); heavies and bosses only rock
    ///   the melt    BlizzardMelt s: it does nothing more, the snow goes (Game/Views/Models/BlizzardLook.cs)
    /// It casts on the key, as everything aimed along your facing does (no ghost: AimPick.cs). Whiteout makes all of the lane bigger.
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BlizzardDef() => new AbilityDef
        {
            Id = AbilityId.Blizzard, Kit = Kit.Elementalist, Role = Role.Dps, Choice = 1,
            Name = "Blizzard", Cooldown = 14f, Desc = "A wall of snow down your aim. Its wind hurts, slows and freezes enemies and blows them back.",
            Capstone = "Blows 2 s longer.",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef BlizzardCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Blizzard, MaxStacks = 2, Name = "Whiteout", Desc = "Blizzard is 40% bigger and lasts 2 s longer",
            Apply = s => { s.BlizzardRadiusMult += 0.4f; s.BlizzardBonusTime += 2f; } };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef BlizzardZone() => new ZoneDef { Name = "Blizzard", Color = new Rgba(0.6f, 0.85f, 1f), Dps = 25f, Slow = 0.6f };

        public const float BlizzardGust = 0.42f, BlizzardRun = 0.62f, BlizzardBlow = 4f, BlizzardBlowMore = 2f, BlizzardMelt = 0.9f;  // s (More: mastered)
        public const float BlizzardReach = 500f, BlizzardHalf = 95f;       // px: how long it is, and half as wide
        public const float BlizzardMouth = 24f, BlizzardFlare = 170f;      // px: half as wide at your hands, and how far off it's as wide as it gets
        public const float BlizzardPush = 45f, BlizzardPushIced = 16f;     // px/s

        /// s since it was cast.
        public static float BlizzardAge(Zone z) => z.Duration - z.T;

        /// Whether the wind blows `age` s after the cast.
        public static bool BlizzardBlows(Zone z, float age) => age >= BlizzardGust && age < z.Duration - BlizzardMelt;

        /// How far down the lane its front has come by then, 0 to 1.
        public static float BlizzardFrontAt(float age)
        {
            float u = Math.Max(0f, Math.Min(1f, (age - BlizzardGust) / BlizzardRun));
            return 1f - (float)Math.Pow(1f - u, 1.7);
        }

        /// Half its width `u` px down a lane of the plain size.
        public static float BlizzardHalfAt(float u)
        {
            float k = Math.Max(0f, Math.Min(1f, u / BlizzardFlare));
            return BlizzardMouth + (BlizzardHalf - BlizzardMouth) * (k * k * (3f - 2f * k));
        }

        /// Whether the wind has hold of a body of radius `r` at `pos` now.
        public static bool InBlizzard(Zone z, V2 pos, float r)
        {
            float age = BlizzardAge(z);
            if (!BlizzardBlows(z, age))
                return false;
            V2 ex = V2.FromAngle(z.Aim), d = pos - z.Pos;
            float size = z.Radius / BlizzardReach, along = d.Dot(ex);
            return along > -r && along < z.Radius * BlizzardFrontAt(age) + r && Math.Abs(d.Dot(ex.Orthogonal())) < BlizzardHalfAt(along / size) * size + r;
        }

        /// Whether there's floor at `at`, and no wall or pillar: where its snow can lie (BlizzardLook.cs).
        public bool BlizzardOpen(V2 at) => !EsBlocked(at) && (!RoomsOn || OnFloor(at));

        // --- Host -------------------------------------------------------------------------------------------------------------

        void CastBlizzard(Player p, bool cap)
        {
            float blow = BlizzardBlow + (cap ? BlizzardBlowMore : 0f) + p.Stats.BlizzardBonusTime;  // Whiteout: bigger and longer
            AddZone(ZoneKind.Blizzard, p, p.Pos, BlizzardReach * p.Stats.BlizzardRadiusMult, BlizzardGust + blow + BlizzardMelt).Aim = p.Aim;
            Sounds.Add(Sfx.BlizzardCast);  // (the breath, the gust and the howl after it, all in one)
        }

        /// Every tick (TickZones).
        void TickBlizzard(Zone z, float dt)
        {
            Player p;
            if (BlizzardAge(z) < BlizzardGust && Players.TryGetValue(z.Owner, out p) && !p.Downed)
            {
                z.Pos = p.Pos;
                z.Aim = p.Aim;
            }
            V2 blow = V2.FromAngle(z.Aim) * dt;
            foreach (var e in Enemies.Values)
            {
                if (e.SpawnT > 0f || !InBlizzard(z, e.Pos, e.Radius))
                    continue;
                HurtEnemy(e, z.Def.Dps * z.DmgMult * dt, z.Owner);
                Chill(e, 1, 0.3f, 1f - z.Def.Slow, gated: true);  // ice: a stack a second (Chill.cs)
                if (Heavy(e))
                    RockBack(e, blow * BlizzardPush);
                else if (Targetable(e) && !StaysDown(e) && !Airborne(e))
                    KnuckleCarry(e, e.Pos + blow * (IceFrozen(e) ? BlizzardPushIced : BlizzardPush));  // (never through a wall)
            }
        }
    }
}
