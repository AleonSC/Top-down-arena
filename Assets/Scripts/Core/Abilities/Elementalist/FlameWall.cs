using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Elementalist's Flame Wall (Docs/FlameWallRework.md, "Firebreak"). One press: your palm drags low across your front, the floor tears open along
    /// it, and you heave a tall curtain of fire up out of the tear, curved round you. One zone (ZoneKind.FlameWall: Pos where you cast it from, Aim the way
    /// you faced):
    ///   the tear  from FlameTear s, over FlameTearFor s from its left end to its right; till it starts, where it will be goes with you and your aim
    ///   the rise  from FlameUp s at its left end, FlameSweep s later at its right (FlameStands)
    ///   it stands to FlameStand s after the press (Inferno: longer), its middle FlameLast s more: it goes out from its ends in
    /// Every enemy shot that comes into it burns up, red aimed ones too; one fired from inside it gets out, so standing it on a boss doesn't silence it.
    /// Enemies can walk through: whoever touches it takes FlameHit and burns, again after FlameEvery s if they're still in it. Your team passes unharmed.
    /// Mastered: they're slowed too, for as long as they burn. None of it stands in a wall, over a pit or past the arena's edge (FlameOpenAt).
    /// Along the wall is `u`, 0 (its left end) to 1. The rules, the look and the tests read its shape and times from here.
    ///   FxKind.FlameWallHit: a shot burnt up in it, or an enemy come through (Pos = where, Pos2 = (the zone's id, the enemy's or 0), Radius = u).
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef FlameWallDef() => new AbilityDef
        {
            Id = AbilityId.FlameWall, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 2,
            Name = "Flame Wall", Cooldown = 14f, Desc = "Raise a tall wall of fire in front of you that burns up bullets and sets enemies who cross it on fire.",
            Capstone = "Enemies it sets on fire are slowed 40%.",
            Bot = b => b.HaveTarget && b.TargetD < 380f,
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef FlameWallCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.FlameWall, MaxStacks = 2, Name = "Inferno", Desc = "Flame Wall stands 2 s longer and burns 50% hotter",
            Apply = s => { s.FlameWallBonusTime += 2f; s.FlameWallBurnMult += 0.5f; } };

        public const float FlameTear = 0.15f, FlameTearFor = 0.2f, FlameUp = 0.46f, FlameSweep = 0.1f, FlameStand = 5f, FlameLast = 0.5f, FlameOut = 1.1f;  // s (FlameOut: from its end till nothing is left of it)
        public const float FlameOff = 150f, FlameBow = 300f, FlameSpan = 1.03f, FlameHalf = 10f;  // px ahead its middle is, the radius it's bent to, how much of that circle it is (rad), half as thick (px)
        public const float FlameLong = FlameBow * FlameSpan;
        public const float FlameHit = 45f, FlameWallBurn = 15f, FlameWallBurnTime = 3f, FlameEvery = 1.5f;  // on touching it; then a second, for this many s; the hit again after this long in it
        const float FlameWallSlowMastered = 0.4f;
        const int FlameParts = 30;  // FlameOpenAt's pieces

        readonly List<Zone> flameWalls = new List<Zone>();

        // --- Its shape ----------------------------------------------------------------------------------------------------------

        /// s since it was cast, and when its ends go out.
        public static float FlameAge(Zone z) => z.Duration - z.T;
        public static float FlameEnd(Zone z) => z.Duration - FlameOut;

        /// The middle of the circle it's bent to, behind whoever cast it.
        public static V2 FlameMid(Zone z) => z.Pos + V2.FromAngle(z.Aim) * (FlameOff - FlameBow);

        /// Out of it there, away from whoever cast it.
        public static V2 FlameAway(Zone z, float u) => V2.FromAngle(z.Aim + (u - 0.5f) * FlameSpan);

        public static V2 FlameAt(Zone z, float u) => FlameMid(z) + FlameAway(z, u) * FlameBow;

        /// How far `at` is from the line it stands on (below 0: on the caster's side), and where along it: outside 0-1 is past an end.
        public static float FlameGap(Zone z, V2 at, out float u)
        {
            V2 d = (at - FlameMid(z)).Rotated(-z.Aim);
            u = d.Angle / FlameSpan + 0.5f;
            return d.Length - FlameBow;
        }

        /// When the floor is torn open that far along.
        public static float FlameTornAt(float u) => FlameTear + FlameTearFor * u;

        /// Whether it stands at `u`, `age` s after the cast.
        public static bool FlameStands(Zone z, float u, float age) => age > FlameUp + FlameSweep * u && age < FlameEnd(z) + 2f * FlameLast * Math.Min(u, 1f - u);

        /// Whether fire can stand there `u` along it: floor under it, and no wall or pillar. Worked out once it starts to tear, by every game for itself.
        public bool FlameOpenAt(Zone z, float u)
        {
            if (FlameAge(z) < FlameTear)
                return true;
            if (z.WallOpen == 0)
                for (int i = 0; i < FlameParts; i++)
                    if (BlizzardOpen(FlameAt(z, (i + 0.5f) / FlameParts)))  // (Blizzard.cs)
                        z.WallOpen |= 1 << i;
            z.WallOpen |= 1 << 30;  // (worked out, even where none of it is open)
            return (z.WallOpen & 1 << Math.Max(0, Math.Min(FlameParts - 1, (int)(u * FlameParts)))) != 0;
        }

        /// Whether a round body of radius `r` at `at` is in a wall that stands. Past an end it isn't, but for the half of it that reaches back in.
        bool FlameMeets(Zone z, V2 at, float r, out float u)
        {
            u = 0f;
            float age = FlameAge(z), far = FlameOff + FlameLong + r;
            if (age < FlameUp || age > FlameEnd(z) + FlameLast || at.DistanceSq(z.Pos) > far * far || Math.Abs(FlameGap(z, at, out u)) > FlameHalf + r)
                return false;
            float over = Math.Max(-u, u - 1f) * FlameLong;  // (px past its nearer end)
            if (over > r)
                return false;
            u = MathX.Clamp01(u);
            return FlameStands(z, u, age) && FlameOpenAt(z, u);
        }

        // --- Host -----------------------------------------------------------------------------------------------------------------

        void CastFlameWall(Player p, bool mastered)
        {
            var z = AddZone(ZoneKind.FlameWall, p, p.Pos, FlameLong * 0.5f, FlameStand + p.Stats.FlameWallBonusTime + FlameOut);  // Inferno: longer, hotter
            z.Aim = p.Aim;
            z.ExtraSlow = mastered ? FlameWallSlowMastered : 0f;
            z.DmgMult *= p.Stats.FlameWallBurnMult;
            Sounds.Add(Sfx.FlameWallCast);  // (the tear, the heave and the roar after it, all in one)
        }

        /// Every tick, after the enemies move: one not torn open yet goes with its caster; whoever touches one that stands is burnt.
        void TickFlameWalls()
        {
            flameWalls.Clear();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.FlameWall)
                    flameWalls.Add(z);
            foreach (var z in flameWalls)
            {
                Player p;
                if (FlameAge(z) < FlameTear && Players.TryGetValue(z.Owner, out p) && !p.Downed)
                {
                    z.Pos = p.Pos;
                    z.Aim = p.Aim;
                }
                foreach (var e in AllFoes(by: z.Owner))  // (with PvP on, the other players too: Pvp.cs)
                {
                    float u;
                    if (Targetable(e) && hostClock >= e.FlameFreeAt && FlameMeets(z, e.Pos, e.Radius, out u))
                        FlameBurns(z, e, u);
                }
            }
        }

        void FlameBurns(Zone z, Enemy e, float u)
        {
            e.FlameFreeAt = hostClock + FlameEvery;
            e.BurnT = Math.Max(e.BurnT, FlameWallBurnTime);
            e.BurnDps = Math.Max(e.BurnDps, FlameWallBurn * z.DmgMult);
            e.BurnBy = z.Owner;
            if (z.ExtraSlow > 0f)
                Slow(e, FlameWallBurnTime, 1f - z.ExtraSlow);
            BroadcastFx(FxKind.FlameWallHit, e.Pos, new V2(z.Id, e.Id), z.Def.Color, u, 0.7f, Sfx.FlameWallScorch);
            HurtEnemy(e, FlameHit * z.DmgMult, z.Owner);
        }

        /// From the enemy-bullet loop (Combat.cs): an enemy shot coming into a wall of fire burns up, red aimed shots too. One fired from inside it isn't
        /// coming in: it gets out.
        bool FlameStops(Bullet b)
        {
            foreach (var z in flameWalls)
            {
                float u, was;
                if (!Zones.ContainsKey(z.Id) || !FlameMeets(z, b.Pos, b.Radius, out u))
                    continue;
                V2 before = b.HasPrev ? b.Prev : b.Pos - b.Vel * tickDt;
                if (Math.Abs(FlameGap(z, before, out was)) < FlameHalf + b.Radius && was > 0f && was < 1f && FlameStands(z, was, FlameAge(z) - tickDt))
                    continue;
                BroadcastFx(FxKind.FlameWallHit, b.Pos, new V2(z.Id, 0f), z.Def.Color, u, 0.7f, Sfx.FlameWallFlare);
                return true;
            }
            return false;
        }
    }
}
