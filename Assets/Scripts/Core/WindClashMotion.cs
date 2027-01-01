using System;

namespace Arena
{
    /// Wind Clash's moves (WindClash.cs); the numbers go in the step's effect and Player.WcMove.
    public enum WcMove : byte { None, TwinPalms, ScytheKick, Updraft, PointBlank, DragWind, WindWheel, Twister, Downburst, Tailwind, Thunderclap }

    /// What one blow of a move covers (WindClash.cs WcReaches).
    public enum WcShape : byte
    {
        Ball,     // a ball of air flying out along the aim (Turn degrees off it), Half wide
        Blade,    // a wave running out from From to Reach, Half radians either side of the aim
        Spout,    // everyone From to Reach ahead at once, Half either side
        Ram,      // a head of wind Half wide, carrying who it meets out to its end
        Pull,     // everyone within Reach, drawn in Push px
        Spin,     // round you (it goes with you), struck as the turn gets to them
        Twister,  // stands From px ahead: who is within Reach of it goes round in it
        Burst,    // everyone within Reach at once
        Dash,     // everyone you pass on the way, set down round where you stop
        Clap,     // everyone within Reach as the wave gets to them, clapped into a knot before you
        Catch,    // no blow: enemy shots within Reach burst
    }

    /// Wind Clash's moves in numbers (Docs/WindClashRework.md): what the host times the hits from and every screen draws the wind from, so what you see is what hits.
    /// Times are s of the move at the base fire rate, lengths px. The figure's poses: Game/Views/Models/WindClashMoves.cs.
    public static class WindClashMotion
    {
        const float D2R = MathX.Pi / 180f;

        /// A blow: when, how long it travels or lasts, what it covers. Push px, Up how high it throws them (px), Stun s, Dmg against the weapon's 18.
        public class Blow
        {
            public WcShape Shape;
            public float At, Dur, From, Reach, Half, Turn, Side, Push, Up, Stun, Dmg;
        }

        /// A step of your own: when, how long, how far along the aim (back: less than 0).
        public struct Step { public float At, Time, X; }

        public struct Cue { public float At; public Sfx Sound; }

        public class Move
        {
            public WcMove Id;
            public string Name;
            public int Stance, To;  // the stance it belongs to (0 Gust, 1 Whirl), and the one it ends in
            public float Len;       // s until the next may take over
            public Blow[] Blows;
            public Step[] Steps = new Step[0];
            public Cue[] Cues;
        }

        // The Twister: when it hits who is in it, after it has caught them; Tailwind: how far you go, and how wide it catches.
        public static readonly float[] TwisterHits = { 0.11f, 0.26f, 0.41f, 0.56f };
        public const float DashFar = 96f, DashTime = 0.26f, ClapFront = 0.5f;

        static Step S(float at, float time, float x) => new Step { At = at, Time = time, X = x };
        static Cue C(float at, Sfx sound) => new Cue { At = at, Sound = sound };

        static readonly Move[] Moves =
        {
            null,
            // ---- Stance 1, Gust: quick blows at whoever is within arm's reach ----
            new Move { Id = WcMove.TwinPalms, Name = "Twin Palms", Len = 0.46f, Steps = new[] { S(0.05f, 0.07f, 7f), S(0.2f, 0.07f, 7f) }, Cues = new[] { C(0.07f, Sfx.WindPalm), C(0.225f, Sfx.WindPalm) },
                Blows = new[] { new Blow { Shape = WcShape.Ball, At = 0.08f, Dur = 0.17f, From = 26f, Reach = 105f, Half = 13f, Turn = -5f * D2R, Side = 7f, Push = 6f, Dmg = 10f },
                    new Blow { Shape = WcShape.Ball, At = 0.235f, Dur = 0.17f, From = 26f, Reach = 105f, Half = 13f, Turn = 5f * D2R, Side = -5f, Push = 10f, Dmg = 10f } } },
            new Move { Id = WcMove.ScytheKick, Name = "Scythe Kick", Len = 0.54f, Steps = new[] { S(0.06f, 0.14f, 8f) }, Cues = new[] { C(0.13f, Sfx.WindCrescent) },
                Blows = new[] { new Blow { Shape = WcShape.Blade, At = 0.17f, Dur = 0.28f, From = 30f, Reach = 112f, Half = 62f * D2R, Push = 12f, Dmg = 18f } } },
            new Move { Id = WcMove.Updraft, Name = "Updraft", Len = 0.64f, Steps = new[] { S(0.06f, 0.12f, 6f) }, Cues = new[] { C(0.17f, Sfx.WindRing) },
                Blows = new[] { new Blow { Shape = WcShape.Spout, At = 0.19f, Dur = 0.02f, From = 10f, Reach = 122f, Half = 56f, Push = 6f, Up = 44f, Dmg = 20f } } },
            new Move { Id = WcMove.PointBlank, Name = "Point Blank", Len = 1f, Steps = new[] { S(0.35f, 0.08f, 14f), S(0.47f, 0.2f, -14f) }, Cues = new[] { C(0.06f, Sfx.WindPull), C(0.37f, Sfx.WindLance) },
                Blows = new[] { new Blow { Shape = WcShape.Ram, At = 0.38f, Dur = 0.34f, From = 30f, Reach = 150f, Half = 42f, Push = 142f, Up = 22f, Stun = 0.7f, Dmg = 40f } } },

            // ---- Stance 2, Whirl: medium areas, mostly all the way round you ----
            new Move { Id = WcMove.DragWind, Name = "Drag Wind", Stance = 1, To = 1, Len = 0.56f, Cues = new[] { C(0.08f, Sfx.WindPull) },
                Blows = new[] { new Blow { Shape = WcShape.Pull, At = 0.17f, Dur = 0.02f, Reach = 170f, Push = 34f, Up = 10f, Dmg = 14f } } },
            new Move { Id = WcMove.WindWheel, Name = "Wind Wheel", Stance = 1, To = 1, Len = 0.76f, Cues = new[] { C(0.1f, Sfx.WindCrescent), C(0.37f, Sfx.WindCrescent) },
                Blows = new[] { new Blow { Shape = WcShape.Spin, At = 0.15f, Dur = 0.2f, Reach = 135f, Push = 9f, Dmg = 9f }, new Blow { Shape = WcShape.Spin, At = 0.41f, Dur = 0.2f, Reach = 135f, Push = 22f, Up = 12f, Dmg = 9f } } },
            new Move { Id = WcMove.Twister, Name = "Twister", Stance = 1, To = 1, Len = 1f, Cues = new[] { C(0.02f, Sfx.WindTempest) },
                Blows = new[] { new Blow { Shape = WcShape.Twister, At = 0.2f, Dur = 0.7f, From = 80f, Reach = 112f, Stun = 0.25f, Dmg = 5f } } },
            new Move { Id = WcMove.Downburst, Name = "Downburst", Stance = 1, To = 1, Len = 1.12f, Cues = new[] { C(0.14f, Sfx.WindCrescent), C(0.56f, Sfx.WindClap) },
                Blows = new[] { new Blow { Shape = WcShape.Burst, At = 0.57f, Dur = 0.02f, Reach = 158f, Push = 30f, Stun = 0.8f, Dmg = 32f } } },

            // ---- The switches: each leaves everyone where the next stance wants them ----
            new Move { Id = WcMove.Tailwind, Name = "Tailwind", To = 1, Len = 0.84f, Steps = new[] { S(0.16f, DashTime, DashFar) }, Cues = new[] { C(0.13f, Sfx.WindLance), C(0.38f, Sfx.WindCrescent) },
                Blows = new[] { new Blow { Shape = WcShape.Dash, At = 0.16f, Dur = 0.24f, Reach = DashFar, Half = 62f, Up = 22f, Stun = 0.6f, Dmg = 14f } } },
            new Move { Id = WcMove.Thunderclap, Name = "Thunderclap", Stance = 1, Len = 0.86f, Steps = new[] { S(0.27f, 0.06f, 8f), S(0.5f, 0.2f, -8f) }, Cues = new[] { C(0.06f, Sfx.WindPull), C(0.3f, Sfx.WindClap) },
                Blows = new[] { new Blow { Shape = WcShape.Catch, At = 0.06f, Dur = 0.3f, Reach = 145f }, new Blow { Shape = WcShape.Clap, At = 0.31f, Dur = 0.4f, From = 26f, Reach = 145f, Up = 30f, Stun = 1f, Dmg = 26f } } },
        };

        public const int Count = (int)WcMove.Thunderclap;

        public static Move Of(WcMove id) => Of((int)id);
        public static Move Of(int id) => id > 0 && id < Moves.Length ? Moves[id] : null;

        /// Out fast, then slowing: how the wind travels (0-1).
        public static float Out(float u)
        {
            u = 1f - MathX.Clamp01(u);
            return 1f - u * u * u;
        }

        /// How far a travelling blow's front has got `age` s into it (px, at the base size).
        public static float Front(Blow b, float age) => b.From + (b.Reach - b.From) * Out(age / (b.Shape == WcShape.Clap ? ClapFront : b.Dur));

        // Where Thunderclap claps everyone to (px ahead, to the right), and where Tailwind sets them down round you: the crowd each stance wants.
        public static readonly V2[][] Spots =
        {
            new[] { new V2(56f, -38f), new V2(92f, 8f), new V2(58f, 36f), new V2(104f, -32f), new V2(108f, 42f), new V2(56f, -2f) },
            new[] { new V2(66f, -42f), new V2(88f, 4f), new V2(20f, 72f), new V2(114f, -30f), new V2(104f, 38f), new V2(8f, -72f) },
        };
    }
}
