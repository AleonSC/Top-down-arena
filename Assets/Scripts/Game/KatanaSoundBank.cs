namespace Arena
{
    /// The Katana's sounds (cues raised in Core/Katana.cs, Core/Ninja.cs and Core/Knight.cs), the Steel set of
    /// Docs/Mockups/katana-sounds.html: airy whooshes with a metallic ring on top, hard cracks, bell tails.
    /// The quick slashes (KatanaSwipe1, 2), the dash (KatanaLunge) and a cut landing use the Weapons volume (the Categories() table in SoundBank.cs); the rest
    /// are Effects: Engetsu's tearing cut (KatanaStrikeCut), the Momentum Burst (its wind-up, the blade going in, its caltrops) and a chime per landed step
    /// (its place in the combo, KatanaHitCue).
    public partial class SoundBank
    {
        const float KatanaRing = 2600f, KatanaRingVol = 0.07f, KatanaRoom = 0.25f, KatanaChime = 0.2f;
        const float KatanaAfterBlow = 0.07f;  // the chain cues are raised with the cut landing and start this much later, so the cut is heard first
        static readonly float[] KatanaChainPitch = { 523.25f, 587.33f, 659.25f, 783.99f, 880f };


        void BuildKatana()
        {
            const Osc S = Osc.Sine;

            // --- The chain ---
            // Swipe 1: a quick slash, left to right; swipe 2 comes back up and rings a little higher.
            Set(Sfx.KatanaSwipe1, Finish(Mix(
                Tone(0.18f, S, 700f, 260f, 0.16f, noise: 0.85f, lowpass: 0.55f, attack: 0.02f, decay: 1.6f),
                Tone(0.22f, S, KatanaRing, KatanaRing * 0.92f, KatanaRingVol, lowpass: 0.6f, decay: 4f)), 0.45f), 0.05f);
            Set(Sfx.KatanaSwipe2, Finish(Mix(
                Tone(0.18f, S, 300f, 820f, 0.16f, noise: 0.85f, lowpass: 0.55f, attack: 0.02f, decay: 1.6f),
                Tone(0.22f, S, KatanaRing * 1.12f, KatanaRing * 1.03f, KatanaRingVol, lowpass: 0.6f, decay: 4f)), 0.45f), 0.05f);
            // The Burst's wind-up: the blade drawn up, a click as it turns over.
            Set(Sfx.KatanaWindup, Finish(Mix(
                Tone(0.15f, Osc.Triangle, 180f, 120f, 0.1f, noise: 0.3f, lowpass: 0.25f, attack: 0.06f),
                Delay(Tone(0.025f, Osc.Square, 1800f, 1500f, 0.07f, lowpass: 0.5f, decay: 3f), 0.12f)), 0.35f), 0.1f);
            // The dash: a sharp rising rush, a crack at the front, a low thump as you push off.
            Set(Sfx.KatanaLunge, Finish(Room(Mix(
                Tone(0.24f, S, 500f, 2300f, 0.2f, noise: 0.85f * 0.85f, lowpass: 0.65f, attack: 0.004f, decay: 1.2f),
                Tone(0.05f, S, 3000f, 1500f, 0.2f, noise: 1f, lowpass: 0.9f, decay: 3f),
                Tone(0.14f, S, 150f, 55f, 0.3f, lowpass: 0.3f, decay: 2.5f),
                Delay(Bell(0.35f, KatanaRing * 0.9f, 0.05f), 0.04f)), KatanaRoom * 0.5f), 0.6f), 0.1f);
            // A cut lands: a slice, a thud and a thin ring.
            Set(Sfx.KatanaHit, Finish(Mix(
                Tone(0.07f, S, 1900f, 650f, 0.2f, noise: 0.9f, lowpass: 0.8f, decay: 3f),
                Tone(0.13f, S, 230f, 90f, 0.26f, noise: 0.3f, lowpass: 0.3f, decay: 3f),
                Bell(0.28f, KatanaRing * 0.75f, 0.045f)), 0.4f), 0.04f);

            // The Momentum Burst: the blade driven into the ground (a crack), a deep thump and a rolling shockwave with a ring on top.
            Set(Sfx.KatanaBurstSfx, Finish(Room(Mix(
                Tone(0.04f, S, 3000f, 1200f, 0.22f, noise: 1f, lowpass: 0.9f, decay: 3f),
                Tone(0.45f, S, 70f, 30f, 0.5f, lowpass: 0.3f, decay: 1.6f),
                Tone(0.45f, S, 2500f, 120f, 0.3f, noise: 1f, lowpass: 0.5f, attack: 0.01f, decay: 1.4f),
                Delay(Bell(0.5f, 990f, 0.06f), 0.02f)), KatanaRoom), 0.65f), 0.1f);
            // Caltrops thrown: a handful of iron spilling out, little ticks scattering over a short whoosh.
            var tl = new float[6][];
            tl[0] = Tone(0.18f, S, 700f, 2400f, 0.16f, noise: 0.85f, lowpass: 0.6f, attack: 0.01f, decay: 1.6f);
            for (int k = 1; k < tl.Length; k++)
                tl[k] = Delay(Tone(0.03f, Osc.Square, 3200f + 260f * k, 2600f, 0.05f, lowpass: 0.6f, decay: 3f), 0.06f + 0.045f * k);
            Set(Sfx.KatanaCaltrops, Finish(Mix(tl), 0.45f), 0.1f);

            // --- Engetsu ---
            // A tearing rush, a boom underneath, a ring that outlasts it.
            Set(Sfx.KatanaStrikeCut, Finish(Room(Mix(
                Tone(0.32f, S, 3300f, 320f, 0.35f, noise: 0.85f, lowpass: 0.9f, attack: 0.001f, decay: 2f),
                Tone(0.55f, S, 95f, 30f, 0.5f, noise: 0.2f, lowpass: 0.15f, decay: 1.5f),
                Tone(0.06f, S, 3500f, 1800f, 0.3f, noise: 1f, lowpass: 0.95f, decay: 3f),
                Delay(Bell(0.9f, KatanaRing * 1.5f, 0.1f), 0.05f)), KatanaRoom), 0.75f), 0.3f);

            // --- The streak (each starts KatanaAfterBlow in, so the blow is heard first) ---
            Sfx[] chains = { Sfx.KatanaChain1, Sfx.KatanaChain2, Sfx.KatanaChain3, Sfx.KatanaChain4, Sfx.KatanaChain5 };
            for (int i = 0; i < chains.Length; i++)
            {
                float q = KatanaChainPitch[i];  // up a pentatonic line
                Set(chains[i], Finish(Delay(Room(Mix(
                    Notes(new[] { q, q * 2f }, 0.07f, S, KatanaChime, 1f),
                    Bell(0.5f, q * 2f, 0.08f),
                    Tone(0.12f, S, q / 4f, q / 5f, 0.2f, lowpass: 0.3f, decay: 3f)), KatanaRoom * 0.8f), KatanaAfterBlow), 0.4f), 0.1f);
            }
        }
    }
}
