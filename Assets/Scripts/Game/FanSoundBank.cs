namespace Arena
{
    /// The Spirit Fan's sounds (Core/SpiritFan.cs, Core/GreatFan.cs), all sent: paper snapping open and the air it moves. FanDraw a breath drawn in to a snap,
    /// FanLift the scoop and a whirl climbing, FanLeap a whip up and the silk of the leap, FanDownburst the slam; GreatFanGrow the fan unfolding pleat by
    /// pleat to a shimmer, GreatFanSweep a gale going over with the chime of the shots it turned.
    public partial class SoundBank
    {
        void BuildFan()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // The draw: wind coming home, louder as it comes, shut with a clap of paper.
            Set(Sfx.FanDraw, Finish(Mix(
                Tone(0.05f, S, 260f, 130f, 0.3f, noise: 0.7f, lowpass: 0.45f, attack: 0.001f, decay: 3f),
                Delay(Reverse(Hiss(0.28f, 500f, 3600f, 0.34f, 0.004f, 1.6f)), 0.03f),
                Delay(Tone(0.04f, T, 1500f, 600f, 0.26f, noise: 0.9f, lowpass: 0.75f, attack: 0.001f, decay: 3f), 0.3f)), 0.46f), 0.08f);
            // The lift: a low scoop, and a whirl going up round it.
            Set(Sfx.FanLift, Finish(Room(Mix(
                Tone(0.18f, S, 150f, 320f, 0.35f, noise: 0.5f, lowpass: 0.3f, attack: 0.02f, decay: 1.6f),
                Delay(Hiss(0.26f, 400f, 4200f, 0.3f, 0.03f, 1.4f), 0.05f),
                Delay(Hiss(0.24f, 900f, 5200f, 0.2f, 0.05f, 1.6f), 0.2f),
                Delay(Ping(0.35f, 880f, 0.07f), 0.14f)), 0.14f), 0.5f), 0.07f);
            // The leap: cloth and a rising whip.
            Set(Sfx.FanLeap, Finish(Mix(
                Tone(0.05f, S, 220f, 120f, 0.28f, noise: 0.6f, lowpass: 0.3f, attack: 0.001f, decay: 3f),
                Hiss(0.26f, 600f, 5200f, 0.26f, 0.05f, 1.5f)), 0.38f), 0.08f);
            // The downburst: the whole fan flat on the floor, the air let go under it, a wooden knock and a chime left over.
            Set(Sfx.FanDownburst, Finish(Room(Mix(
                Tone(0.05f, T, 1300f, 300f, 0.35f, noise: 0.9f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Tone(0.42f, S, 120f, 36f, 0.58f, noise: 0.3f, lowpass: 0.22f, attack: 0.001f, decay: 1.9f),
                Hiss(0.55f, 260f, 3000f, 0.36f, 0.004f, 1.7f),
                Delay(Bell(0.6f, 1175f, 0.06f), 0.03f), Delay(Bell(0.6f, 1760f, 0.04f), 0.07f)), 0.2f), 0.72f), 0.05f);
            // The Great Fan growing: pleat after pleat snapping open, a shimmer as it's whole (0.44 s in), a held breath.
            var folds = new float[9][];
            for (int k = 0; k < 7; k++)
                folds[k] = Delay(Tone(0.035f, T, 700f + 120f * k, 420f + 80f * k, 0.13f + 0.02f * k, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f), 0.14f + 0.042f * k);
            folds[7] = Hiss(0.45f, 300f, 2600f, 0.24f, 0.3f, 1.4f);
            folds[8] = Delay(Mix(Bell(0.5f, 1568f, 0.09f), Bell(0.5f, 2349f, 0.05f)), 0.44f);
            Set(Sfx.GreatFanGrow, Finish(Room(Mix(folds), 0.16f), 0.5f), 0.05f);
            // ... and swept: a gale from one side to the other, a boom under it, chimes as the shots turn.
            Set(Sfx.GreatFanSweep, Finish(Room(Mix(
                Tone(0.5f, S, 105f, 38f, 0.5f, noise: 0.35f, lowpass: 0.2f, attack: 0.006f, decay: 1.7f),
                Hiss(0.75f, 320f, 4600f, 0.44f, 0.04f, 1.5f),
                Tone(0.06f, T, 1500f, 420f, 0.25f, noise: 0.9f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Delay(Bell(0.5f, 1318f, 0.06f), 0.05f), Delay(Bell(0.5f, 1760f, 0.05f), 0.09f), Delay(Bell(0.5f, 2349f, 0.04f), 0.13f)), 0.24f), 0.78f), 0.05f);
        }
    }
}
