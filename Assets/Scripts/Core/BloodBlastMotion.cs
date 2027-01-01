using System;

namespace Arena
{
    /// The Blood Blast's moves in time (Docs/BloodBlastRework.md): the chain's five steps and the Crimson Tide, ridden. The host times the hits from
    /// them (BloodBlast.cs), your own game the ride, and the figure and the blood follow the same numbers (Game/Views/Models/HemoClips.cs,
    /// Game/BloodBlastMoves.cs). Times are s into the move (a faster fire rate runs them faster), lengths px at the weapon's base reach, damage
    /// x the weapon's.
    public static class BlastMotion
    {
        public const int Hook = 1, Talons = 2, Saws = 3, Briar = 4, Moon = 5, Steps = 5;

        public sealed class Step
        {
            public string Name;
            public float Dur, Cost, Reach;  // how long it takes, its price (of max health), how far ahead it reaches
            public float Lands;             // the parry before this takes the step back, and the next press plays it again
        }

        static readonly Step[] All =
        {
            null,
            new Step { Name = "Reaper's Hook", Dur = 0.8f, Cost = 0.015f, Reach = 152f, Lands = HookFrom },
            new Step { Name = "Red Talons", Dur = 0.8f, Cost = 0.015f, Reach = 158f, Lands = RakeOne },
            new Step { Name = "Bonesaws", Dur = 1f, Cost = 0.02f, Reach = 268f, Lands = SawGo },
            new Step { Name = "Briar Patch", Dur = 1.06f, Cost = 0.022f, Reach = 212f, Lands = BriarAt },
            new Step { Name = "Blood Moon", Dur = 1.56f, Cost = 0.033f, Reach = 232f, Lands = MoonAt },
        };
        public static Step Of(int step) => step >= 1 && step <= Steps ? All[step] : null;

        // Reaper's Hook: the scythe goes round from his right to his left, a slice at a time, and hauls in what it catches.
        public const float HookFrom = 0.265f, HookTo = 0.365f, HookHalf = 125f, HookMult = 1f, HookPull = 34f;
        public const int HookSlices = 5;

        // Red Talons: a rake with each hand; the wounds they leave in the air burst at RakePop, PopX ahead.
        public const float RakeOne = 0.19f, RakeTwo = 0.36f, RakePop = 0.56f, RakeHalf = 75f, RakeMult = 16f / 36f, PopMult = 24f / 36f, PopX = 96f, PopR = 96f, PopKnock = 26f;

        // Bonesaws: two wheels let go at SawGo weave out from SawX0 to SawX1, biting a body SawBites times at most, and burst there.
        public const float SawGo = 0.32f, SawEnd = 0.86f, SawX0 = 44f, SawX1 = 212f, SawWeave = 40f, SawR = 31f, SawGap = 0.075f, SawMult = 14f / 36f, SawBurstMult = 24f / 36f, SawBurstX = 206f, SawBurstR = 62f;
        public const int SawBites = 3;

        /// Where the wheel on `side` (1 his right, -1 his left) is `t` s into the move: ahead, and to his right.
        public static void SawAt(float t, int side, out float x, out float y)
        {
            float u = MathX.Clamp01((t - SawGo) / (SawEnd - SawGo)), e = u < 0.18f ? u * 1.5f : 0.27f + (u - 0.18f) * 0.73f / 0.82f;
            x = SawX0 + (SawX1 - SawX0) * e;
            y = u > 0.02f ? -side * SawWeave * (float)Math.Cos(Math.PI * (1.5 * e + 0.5)) : 0f;
        }

        // Briar Patch: the fists go in at BriarAt and ranks of thorns run out from there, wider and wider.
        public const float BriarAt = 0.34f, BriarGap = 0.034f, BriarX = 52f, BriarStep = 24f, BriarMult = 50f / 36f, BriarLaunch = 0.62f;
        public const int BriarRanks = 7;
        public static float BriarWhen(int i) => BriarAt + 0.02f + BriarGap * i;
        public static float BriarWide(int i) => 16f + 9.5f * i;

        // Blood Moon: down out of the air at MoonAt, along a line as far as it reaches.
        public const float MoonAt = 0.86f, MoonHalf = 58f, MoonMult = 84f / 36f, MoonLaunch = 0.56f, MoonStun = 0.6f;

        // --- Crimson Tide, ridden: it rises under him, carries him and everyone it meets, and comes down

        public const float TideDur = 1.95f, TideFrom = 0.36f, TideCrash = 1.16f, TideFree = 1.42f;  // ...; from when he can walk again
        public const float TideFar = 196f, TideHalf = 112f, TideFront = 44f, TideCrashX = 58f, TideCrashR = 105f;

        /// How far the wave has carried him, px, `t` s in.
        public static float TideGone(float t) => TideFar * (float)Math.Pow(MathX.Clamp01((t - TideFrom) / (TideCrash - TideFrom)), 1.35);
    }
}
