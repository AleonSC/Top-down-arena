using System;
using System.Collections.Generic;

namespace Arena
{
    /// The tank Hemomancer's Blood Wall (Docs/BloodWallRework.md, "Bloodfall"). One press: you claw the floor open ahead of you and heave, and the blood
    /// rushes up out of the wound as a tall wall, curved round you. One zone (ZoneKind.BloodWall: Pos where you cast it from, Aim the way you faced):
    ///   the tear  WallTear s: nothing stands yet; where it will goes with you and your aim
    ///   the rise  from WallUp s its middle is up, its ends WallSweep s later (WallStands)
    ///   it stands WallStand s (Blood Oath: longer): every enemy shot stops in it, red aimed ones too, enemies can't come through, and a hand of blood
    ///             goes for whoever gets close (WallReach px): WallGrab s later it throws them off. Your team walks and shoots through it
    ///   the fall  WallFall s: it crashes down and does nothing more; what's left of it dries up (Game/BloodWallLook.cs)
    /// A hand does WallHit and throws WallThrow px, at most once every WallEvery s to one enemy; heavies and bosses are kept off and hurt, not thrown.
    /// Mastered: double to whoever it throws, and slowed. None of it stands in a wall, over a pit or past the arena's edge (WallOpenAt).
    /// Along the wall is `u`, 0 (its left end) to 1. The rules, the look and the tests read its shape and times from here.
    ///   FxKind.WallSplash: an enemy shot stopping in it (Pos = where, Pos2 = back along the shot).
    ///   FxKind.WallGrab: a hand going for someone (Pos = where it has them, Pos2 = the zone's id and theirs, Radius = u).
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BloodWallDef() => new AbilityDef
        {
            Id = AbilityId.BloodWall, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = 1,
            Name = "Blood Wall", Cooldown = 8f, HealthCost = WallCost, Desc = "Raise a wall of blood in front of you that stops bullets and throws back enemies that get close.",
            Capstone = "Enemies it throws back take double and are slowed 40%.",
            Bot = b => b.HaveTarget && b.TargetD < 320f && b.Me.Hp > b.Me.MaxHp * 0.5f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef BloodWallCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BloodWall, MaxStacks = 2, Name = "Blood Oath", Desc = "Blood Wall stands 2 s longer",
            Apply = s => s.WallLifeBonus += WallLifeUp };

        public const float WallCost = 0.1f;                                                      // of max health
        public const float WallTear = 0.24f, WallUp = 0.5f, WallSweep = 0.2f, WallStand = 6f, WallLifeUp = 2f, WallFall = 1.3f;  // s
        public const float WallOff = 104f, WallBow = 42f, WallSide = 156f, WallHalf = 9f;      // px: how far ahead its middle is, how much nearer its ends, half as long, half as thick
        public const float WallHit = 20f, WallThrow = 50f, WallReach = 9f, WallGrab = 0.14f, WallEvery = 1f;
        public const float WallMasteredSlow = 0.4f, WallSlowTime = 1.5f;
        const int WallParts = 30;  // WallOpenAt's pieces

        readonly List<Zone> bloodWalls = new List<Zone>();

        // --- Its shape ----------------------------------------------------------------------------------------------------------

        /// s since it was cast, and when it comes down.
        public static float WallAge(Zone z) => z.Duration - z.T;
        public static float WallEnd(Zone z) => z.Duration - WallFall;

        /// Where it stands `u` along it, in px ahead of where it was cast from (X) and to the right (Y).
        public static V2 WallLocal(float u)
        {
            float q = 2f * u - 1f;
            return new V2(WallOff - WallBow * q * q, WallSide * q);
        }

        public static V2 WallAt(Zone z, float u) => z.Pos + WallLocal(u).Rotated(z.Aim);

        /// Out of it there, away from whoever cast it.
        public static V2 WallOut(Zone z, float u)
        {
            float q = 2f * u - 1f;
            return new V2(1f, 2f * WallBow * q / WallSide).Normalized().Rotated(z.Aim);
        }

        /// Whether it stands at `u`, `age` s after the cast.
        public static bool WallStands(Zone z, float u, float age) => age > WallUp + WallSweep * Math.Abs(2f * u - 1f) && age < WallEnd(z);

        /// Whether blood can stand there `u` along it: floor under it, and no wall or pillar. Worked out once it's torn open, by every game for itself.
        public bool WallOpenAt(Zone z, float u)
        {
            if (WallAge(z) < WallTear)
                return true;
            if (z.WallOpen == 0)
                for (int i = 0; i < WallParts; i++)
                    if (BlizzardOpen(WallAt(z, (i + 0.5f) / WallParts)))  // (Blizzard.cs)
                        z.WallOpen |= 1 << i;
            z.WallOpen |= 1 << 30;  // (worked out, even where none of it is open)
            return (z.WallOpen & 1 << Math.Max(0, Math.Min(WallParts - 1, (int)(u * WallParts)))) != 0;
        }

        /// How far `at` is from the wall: below 0 on the caster's side. `u`: the nearest of it.
        public static float WallGap(Zone z, V2 at, out float u)
        {
            V2 d = (at - z.Pos).Rotated(-z.Aim);
            float q = Math.Max(-1f, Math.Min(1f, d.Y / WallSide));
            for (int i = 0; i < 2; i++)  // (a step or two along it, to where it's square on: it bends little)
            {
                V2 on = new V2(WallOff - WallBow * q * q, WallSide * q), way = new V2(-2f * WallBow * q, WallSide);
                q = Math.Max(-1f, Math.Min(1f, q + (d - on).Dot(way) / way.LengthSq));
            }
            u = 0.5f + 0.5f * q;
            V2 off = d - new V2(WallOff - WallBow * q * q, WallSide * q);
            return off.Length * (d.X < WallOff - WallBow * q * q ? -1f : 1f);
        }

        /// Whether a round body of radius `r` at `at` is against a wall that stands.
        bool WallMeets(Zone z, V2 at, float r, out float u, out float gap)
        {
            u = 0f;
            gap = 1e9f;
            float age = WallAge(z), far = WallOff + WallSide + r;
            if (age < WallUp || age > WallEnd(z) || at.DistanceSq(z.Pos) > far * far)
                return false;
            gap = WallGap(z, at, out u);
            return Math.Abs(gap) < WallHalf + r && WallStands(z, u, age) && WallOpenAt(z, u);
        }

        // --- Host -----------------------------------------------------------------------------------------------------------------

        /// Blood Wall was cast (its health is paid by the ability's HealthCost).
        void CastBloodWall(Player p, bool mastered)
        {
            var z = AddZone(ZoneKind.BloodWall, p, p.Pos, WallSide, WallUp + WallStand + p.Stats.WallLifeBonus + WallFall);
            z.Aim = p.Aim;
            z.ExtraSlow = mastered ? WallMasteredSlow : 0f;
            Sounds.Add(Sfx.BloodWallRise);  // (the tear and the heave, all in one)
        }

        /// Every tick, after the enemies move: one still being torn open goes with its caster; nobody comes through one that stands, and its hands throw
        /// off whoever gets close.
        void TickBloodWalls(float dt)
        {
            bloodWalls.Clear();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.BloodWall)
                    bloodWalls.Add(z);
            if (bloodWalls.Count == 0)
                return;
            foreach (var z in bloodWalls)
            {
                float age = WallAge(z), end = WallEnd(z);
                Player p;
                if (age < WallTear && Players.TryGetValue(z.Owner, out p) && !p.Downed)
                {
                    z.Pos = p.Pos;
                    z.Aim = p.Aim;
                }
                if (age >= end && age - dt < end)
                    BroadcastSound(Sfx.BloodWallCrash);
            }
            foreach (var e in AllFoes())
            {
                if (!Targetable(e))
                    continue;
                V2 push = WallKeepsOff(e, 0);
                if (push.IsZero)
                    continue;
                e.Pos = ClampToArena(e.Pos + push, e.Radius);
                V2 n = push.Normalized();
                if (e.KnockLeft.Dot(n) < 0f)
                    e.KnockLeft = V2.Zero;
            }
            if (!PvpOn)
                return;
            foreach (var q in Players.Values)  // PvP: another player's wall keeps you off it and throws you too (Pvp.cs)
                if (!q.Downed && q.WarpT <= 0f)
                    PvpWallPush(q, WallKeepsOff(StandOf(q), q.Id, q));
        }

        /// A wall's hand on `e`, and how far it's pushed out of the walls it's in. `self`: that player's own walls are nothing to them.
        V2 WallKeepsOff(Enemy e, int self, Player stand = null)
        {
            if (e.WallGrabAt > 0f && hostClock >= e.WallGrabAt)
                WallThrows(e, stand);
            V2 push = V2.Zero;
            foreach (var z in bloodWalls)
            {
                float u, gap;
                if (self != 0 && z.Owner == self || !WallMeets(z, e.Pos, e.Radius + WallReach, out u, out gap))
                    continue;
                float age = WallAge(z), reach = WallHalf + e.Radius, side = gap < 0f ? -1f : 1f;
                bool rising = age < WallUp + WallSweep + 0.2f && Math.Abs(gap) < 0.6f * e.Radius;
                if (rising)
                    side = 1f;  // (it comes up under them: off on the far side)
                V2 foot = WallAt(z, u), off = e.Pos - foot, way = rising || off.LengthSq < 0.01f ? WallOut(z, u) * side : off.Normalized();
                if (Math.Abs(gap) < reach || rising)
                    push += foot + way * (reach + 0.5f) - e.Pos;
                if (e.WallGrabAt > 0f || hostClock < e.WallFreeAt)
                    continue;
                e.WallGrabAt = hostClock + WallGrab;
                e.WallFreeAt = hostClock + WallGrab + WallEvery;
                e.WallBy = z.Id;
                e.WallWay = way;
                BroadcastFx(FxKind.WallGrab, foot + way * Math.Max(off.Length, reach), new V2(z.Id, e.Id), new Rgba(0.85f, 0.12f, 0.2f), u, 0.7f, Sfx.BloodWallGrab);
            }
            return push;
        }

        /// The hand has them: hurt and thrown off.
        void WallThrows(Enemy e, Player stand)
        {
            e.WallGrabAt = 0f;
            Zone z;
            if (!Zones.TryGetValue(e.WallBy, out z) || z.Kind != ZoneKind.BloodWall)
                return;
            bool mastered = z.ExtraSlow > 0f;
            HurtEnemy(e, WallHit * z.DmgMult * (mastered ? 2f : 1f), z.Owner);
            if (stand != null)
                KnockPlayer(stand, e.WallWay, WallThrow);
            else if (e.Hp > 0f && !StaysDown(e))
                KnockEnemy(e, e.WallWay * WallThrow);
            if (mastered)
                Slow(e, WallSlowTime, 1f - z.ExtraSlow);
        }

        /// From the enemy-bullet loop (Combat.cs): an enemy shot reaching a blood wall stops in it, red aimed shots too.
        bool WallStops(Bullet b)
        {
            foreach (var z in bloodWalls)
            {
                float u, gap;
                if (!WallMeets(z, b.Pos, b.Radius, out u, out gap) || !Zones.ContainsKey(z.Id))
                    continue;
                V2 back = b.Vel.IsZero ? new V2(0f, -1f) : -b.Vel.Normalized();
                BroadcastFx(FxKind.WallSplash, b.Pos, b.Pos + back * 20f, new Rgba(0.85f, 0.12f, 0.2f), b.Radius, 0.45f, Sfx.BloodWallSplat);
                return true;
            }
            return false;
        }
    }
}
