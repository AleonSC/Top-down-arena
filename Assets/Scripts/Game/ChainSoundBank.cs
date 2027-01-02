namespace Arena
{
    /// Chain Light's sounds (cues raised in Core/ChainLight.cs and Core/ChainWheel.cs): bright links rattling out, a ping as each one locks on, a humming
    /// crackle while it burns, a rising zip as the light runs down it and a crack at every link; the Chain Wheel's three whooshes and its crack. All on the
    /// Weapons volume (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        /// Small bright links knocking together: `n` of them over `len` s.
        float[] ChainRattle(float len, int n, float amp)
        {
            var layers = new float[n][];
            for (int i = 0; i < n; i++)
                layers[i] = Delay(Ping(0.07f, SwRand(2300f, 4300f), amp * SwRand(0.6f, 1f)), len * i / n);
            return Mix(layers);
        }

        void BuildChainLight()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle, W = Osc.Saw;
            // Thrown out: a whip of air, links rattling after it.
            Set(Sfx.LiveChainThrow, Takes(3, () => Finish(Mix(
                Hiss(0.16f, 900f, 5200f, 0.2f, 0.01f, 2f),
                Tone(0.1f, T, 320f, 760f, 0.18f, attack: 0.004f, decay: 2f),
                ChainRattle(0.16f, 6, 0.1f)), 0.42f)), 0.08f);
            // Locking on: a clear ping and a click, three takes.
            var locks = new float[3][];
            float[] notes = { 1175f, 1319f, 1568f };
            for (int k = 0; k < 3; k++)
                locks[k] = Finish(Mix(
                    Tone(0.03f, S, 900f, 300f, 0.35f, noise: 0.5f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                    Ping(0.26f, notes[k], 0.2f),
                    SwGain(Crackle(0.1f, 8), 0.3f)), 0.4f);
            Set(Sfx.LiveChainLink, locks, 0.06f);
            // Burning: a warm hum with light fizzing over it (raised again every half second).
            Set(Sfx.LiveChainBurn, Takes(3, () => Finish(Mix(
                Tremolo(Tone(0.5f, W, 196f, 196f, 0.1f, lowpass: 0.14f, attack: 0.06f, decay: 0.7f), 31f, 0.5f),
                Tone(0.5f, S, 784f, 784f, 0.06f, attack: 0.08f, decay: 0.8f),
                SwGain(Crackle(0.45f, 16), 0.22f)), 0.2f)), 0.3f);
            // Let go: the arm whipped down, the light rising down the chain.
            Set(Sfx.LiveChainRun, Finish(Mix(
                Tone(0.18f, S, 300f, 120f, 0.25f, noise: 0.7f, lowpass: 0.3f, attack: 0.03f, decay: 2f),
                Delay(Mix(Tone(0.34f, T, 500f, 2600f, 0.2f, attack: 0.01f, decay: 1f), Hiss(0.34f, 1200f, 7000f, 0.16f, 0.02f, 1.4f)), 0.18f)), 0.46f), 0.1f);
            // A link going off: a glassy crack.
            Set(Sfx.LiveChainBlast, Takes(3, () => Finish(Mix(
                Tone(0.05f, S, 2600f, 700f, 0.35f, noise: 0.9f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                Tone(0.16f, S, 190f, 70f, 0.4f, noise: 0.2f, lowpass: 0.3f, attack: 0.001f, decay: 2.2f),
                Ping(0.24f, SwRand(1100f, 1400f), 0.13f)), 0.44f)), 0.03f);
            // ... and the last: a thump, a burst, a chord left ringing, links raining down.
            Set(Sfx.LiveChainEnd, Finish(Room(Mix(
                Tone(0.05f, S, 3000f, 800f, 0.3f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Tone(0.36f, S, 125f, 40f, 0.55f, noise: 0.25f, lowpass: 0.25f, attack: 0.001f, decay: 2f),
                Hiss(0.45f, 450f, 4800f, 0.3f, 0.004f, 2f),
                Ping(0.7f, 587f, 0.13f), Delay(Ping(0.6f, 880f, 0.1f), 0.02f),
                Delay(ChainRattle(0.35f, 8, 0.07f), 0.12f)), 0.2f), 0.68f), 0.06f);
            // The wheel: a rattle out, then a whoosh a turn.
            var turns = new float[Game.ChainWheelTurns + 1][];
            turns[0] = ChainRattle(0.9f, 20, 0.05f);
            for (int i = 0; i < Game.ChainWheelTurns; i++)
                turns[i + 1] = Delay(Mix(
                    Hiss(0.3f, 500f, 2600f, 0.28f, 0.1f, 1.8f),
                    Tone(0.3f, S, 150f, 240f, 0.18f, attack: 0.1f, decay: 1.8f)), 0.16f + 0.3f * i);
            Set(Sfx.ChainWheelSpin, Finish(Mix(turns), 0.46f), 0.2f);
            // Cracked down: the whip's crack, the floor taking it, a low chord.
            Set(Sfx.ChainWheelCrack, Finish(Room(Mix(
                Tone(0.035f, S, 5200f, 1400f, 0.5f, noise: 1f, lowpass: 0.95f, attack: 0.0005f, decay: 3f),
                Tone(0.42f, S, 115f, 36f, 0.6f, noise: 0.3f, lowpass: 0.22f, attack: 0.001f, decay: 1.9f),
                Hiss(0.5f, 350f, 4200f, 0.3f, 0.005f, 1.9f),
                Ping(0.8f, 392f, 0.13f), Delay(Ping(0.7f, 587f, 0.1f), 0.015f),
                Delay(ChainRattle(0.4f, 10, 0.08f), 0.1f)), 0.22f), 0.74f), 0.06f);
            Jitter(0.05f, Sfx.LiveChainThrow, Sfx.LiveChainLink, Sfx.LiveChainBlast);
            Jitter(0.03f, Sfx.LiveChainBurn);
        }
    }
}
