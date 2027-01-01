namespace Arena
{
    /// The Ofuda's sounds (cues raised in Core/Ofuda.cs and Core/ToriiGate.cs): paper pouring out of a sleeve, its rustle while it flies, the charms falling
    /// apart; a gate called up (a slap, then a thud and a temple bell), a shot burning up on it, and the chime of someone walking through. All on the Weapons volume
    /// (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        /// Paper charms slapping past: `n` of them over `len` s.
        float[] PaperRustle(float len, int n, float amp)
        {
            var layers = new float[n][];
            for (int i = 0; i < n; i++)
                layers[i] = Delay(Tone(0.045f, Osc.Sine, SwRand(1500f, 3200f), SwRand(700f, 1200f), amp * SwRand(0.5f, 1f), noise: 1f, lowpass: 0.45f, attack: 0.004f, decay: 2f), len * i / n);
            return Mix(layers);
        }

        void BuildOfuda()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // Poured out: a whip of air, a run of paper after it, a small bell on the cord.
            Set(Sfx.SerpentPour, Takes(3, () => Finish(Mix(
                Hiss(0.34f, 500f, 2800f, 0.22f, 0.05f, 1.6f),
                PaperRustle(0.3f, 14, 0.2f),
                Delay(Bell(0.5f, 1568f, 0.05f), 0.04f)), 0.42f)), 0.1f);
            // Flying: paper fluttering (raised again while it's out).
            Set(Sfx.SerpentRustle, Takes(3, () => Finish(Mix(
                Tremolo(Hiss(0.5f, 900f, 1500f, 0.12f, 0.1f, 0.9f), 23f, 0.7f),
                PaperRustle(0.42f, 11, 0.13f)), 0.2f)), 0.3f);
            // Let go: the cord slackens, the charms drift down.
            Set(Sfx.SerpentScatter, Takes(3, () => Finish(Mix(
                Tone(0.1f, T, 900f, 420f, 0.1f, attack: 0.002f, decay: 2f),
                PaperRustle(0.4f, 16, 0.18f),
                Hiss(0.4f, 1800f, 500f, 0.1f, 0.02f, 1.6f)), 0.3f)), 0.1f);
            // An enemy shot burning up on a gate: a short fizz.
            Set(Sfx.ToriiBurn, Takes(3, () => Finish(Mix(
                Hiss(0.14f, 2200f, 700f, 0.3f, 0.002f, 2f),
                Delay(SwGain(Crackle(0.14f, 7), 0.25f), 0.01f),
                Tone(0.07f, T, 620f, 260f, 0.14f, attack: 0.001f, decay: 2.4f)), 0.28f)), 0.08f);
            // A gate called up: the charm slapped down and sent off, then (Game.ToriiRise later) timber on stone, a temple bell, scraps of paper.
            Set(Sfx.ToriiDrop, Finish(Room(Mix(
                Tone(0.03f, S, 3000f, 900f, 0.35f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Delay(Tone(0.14f, S, 200f, 90f, 0.25f, noise: 0.2f, lowpass: 0.3f, decay: 2f), 0.01f),
                Delay(Hiss(0.42f, 600f, 4200f, 0.14f, 0.1f, 1f), 0.06f),
                Delay(Mix(
                    Tone(0.4f, S, 120f, 40f, 0.6f, noise: 0.25f, lowpass: 0.24f, attack: 0.001f, decay: 2f),
                    Tone(0.09f, T, 420f, 190f, 0.3f, noise: 0.5f, lowpass: 0.4f, attack: 0.001f, decay: 2.6f),
                    Bell(1.1f, 392f, 0.15f), Delay(Bell(0.9f, 784f, 0.07f), 0.015f),
                    Delay(PaperRustle(0.4f, 10, 0.08f), 0.1f)), Game.ToriiRise)), 0.24f), 0.66f), 0.1f);
            // Walked through: two soft rising chimes and a breath of wind.
            Set(Sfx.ToriiPass, Finish(Room(Mix(
                Hiss(0.3f, 600f, 2400f, 0.12f, 0.08f, 1.6f),
                Bell(0.6f, 1047f, 0.1f), Delay(Bell(0.7f, 1568f, 0.09f), 0.08f)), 0.18f), 0.38f), 0.1f);
            Jitter(0.05f, Sfx.SerpentPour, Sfx.SerpentScatter, Sfx.ToriiPass);
            Jitter(0.04f, Sfx.SerpentRustle);
        }
    }
}
