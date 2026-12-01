namespace Arena
{
    /// The Dodge's sound (raised in Core/Dodge.cs, your own screen): Cloth Swish, a soft fabric rush with no tonal part, quiet enough to
    /// hear a hundred times a minute (option B of Docs/Mockups/dodge-sounds.html). On the Effects volume.
    public partial class SoundBank
    {
        void BuildDodge()
        {
            const Osc S = Osc.Sine;
            Set(Sfx.DodgeSwish, Finish(Mix(
                Tone(0.22f, S, 2000f, 900f, 0.2f, noise: 1f, lowpass: 0.5f, attack: 0.04f, decay: 1.8f),
                Tone(0.2f, S, 1200f, 300f, 0.2f, noise: 1f, lowpass: 0.14f, attack: 0.02f, decay: 1.8f)), 0.45f), 0.1f);
            // Grapple (Grapple.cs): a short rising zip as the hook leaves, a dry metal clank as it bites.
            Set(Sfx.GrappleFire, Finish(Mix(
                Tone(0.16f, S, 500f, 1800f, 0.18f, noise: 0.6f, lowpass: 0.4f, attack: 0.005f, decay: 1.4f),
                Tone(0.12f, Osc.Square, 220f, 660f, 0.06f, attack: 0.005f, decay: 2f)), 0.45f), 0.1f);
            Set(Sfx.GrappleLatch, Finish(Mix(
                Tone(0.18f, S, 1250f, 1180f, 0.2f, attack: 0.002f, decay: 5f),
                Tone(0.18f, S, 1870f, 1800f, 0.12f, attack: 0.002f, decay: 6f),
                Tone(0.08f, S, 300f, 120f, 0.25f, noise: 1f, lowpass: 0.3f, attack: 0.001f, decay: 3f)), 0.5f), 0.1f);
            // Magnet (Maelstrom.cs): a soft falling blip as a shot is caught; a bright rising snap as they're flung.
            Set(Sfx.MaelstromCatch, Finish(Tone(0.1f, S, 1500f, 700f, 0.16f, attack: 0.003f, decay: 3f), 0.4f), 0.05f);
            Set(Sfx.MaelstromFling, Finish(Mix(
                Tone(0.22f, S, 400f, 1600f, 0.2f, attack: 0.005f, decay: 1.6f),
                Tone(0.2f, S, 1000f, 2400f, 0.1f, noise: 0.5f, lowpass: 0.5f, attack: 0.005f, decay: 1.8f)), 0.45f), 0.1f);
            // Phase Shift (MoveSwaps.cs): a hollow glassy whoosh, a falling fifth over a breath of air.
            Set(Sfx.PhaseShift, Finish(Mix(
                Tone(0.32f, S, 880f, 440f, 0.22f, attack: 0.01f, decay: 2.2f),
                Tone(0.32f, S, 1320f, 660f, 0.12f, attack: 0.01f, decay: 2.6f),
                Tone(0.26f, S, 1600f, 500f, 0.18f, noise: 1f, lowpass: 0.3f, attack: 0.03f, decay: 1.6f)), 0.45f), 0.1f);
        }
    }
}
