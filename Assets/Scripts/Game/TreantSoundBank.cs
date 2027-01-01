namespace Arena
{
    /// The Treant Rod's sounds (Docs/Mockups/treant-rod-sounds-seeds.html): the root lash's Leaf Rustle (SwingRoot, raised when the weapon
    /// fires), the Treant's seed shot as Pod Pop (ShotSeed, raised when a seed spawns) and a seed landing as Tick (ShotSeedHit, raised when
    /// it is removed). All use the Weapons volume (their names start with Swing/Shot) and are kept quiet: seeds fire every 0.4 s all wave.
    /// The chain's and Uproot's (Core/TreantRod.cs): SwingBramble, TreantPunch, TreantSmash, TreantTear.
    public partial class SoundBank
    {
        void BuildTreant()
        {
            const Osc S = Osc.Sine;

            // Leaf Rustle: bright noise fluttering like leaves, with a soft low swish under it.
            var rustle = new float[4][];
            for (int k = 0; k < 4; k++)
                rustle[k] = Finish(Mix(
                    Tremolo(Tone(0.4f, S, 3600f + 250f * k, 5600f, 0.16f, noise: 1f, lowpass: 0.65f, attack: 0.04f, decay: 1.8f), 22f + 3f * k, 0.55f),
                    Tone(0.3f, S, 500f, 1400f, 0.1f, noise: 1f, lowpass: 0.12f, attack: 0.05f, decay: 1.6f)), 0.42f);
            Set(Sfx.SwingRoot, rustle, 0.1f);

            // Pod Pop: a small bubbly pop that falls in pitch, with a click of noise on the front.
            var pop = new float[4][];
            for (int k = 0; k < 4; k++)
                pop[k] = Finish(Mix(
                    Tone(0.12f, S, 620f + 25f * k, 210f, 0.24f, attack: 0.002f, decay: 3f),
                    Tone(0.02f, S, 2200f, 2200f, 0.12f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f)), 0.24f);
            Set(Sfx.ShotSeed, pop, 0.05f);

            // Tick: a dry tap, like a seed hitting a wooden board. Very short, so a volley never smears.
            var tick = new float[3][];
            for (int k = 0; k < 3; k++)
                tick[k] = Finish(Mix(
                    Tone(0.07f, S, 420f - 20f * k, 260f, 0.2f, attack: 0.001f, decay: 3f),
                    Tone(0.015f, S, 3000f, 3000f, 0.14f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f)), 0.22f);
            Set(Sfx.ShotSeedHit, tick, 0.03f);

            // The sweep: a longer, lower rustle dragged over the floor.
            var drag = new float[3][];
            for (int k = 0; k < 3; k++)
                drag[k] = Finish(Mix(
                    Tremolo(Tone(0.5f, S, 2400f + 200f * k, 4200f, 0.15f, noise: 1f, lowpass: 0.5f, attack: 0.1f, decay: 1.6f), 30f + 4f * k, 0.6f),
                    Tone(0.45f, S, 240f, 620f, 0.16f, noise: 1f, lowpass: 0.1f, attack: 0.1f, decay: 1.5f)), 0.46f);
            Set(Sfx.SwingBramble, drag, 0.08f);

            // A wooden knock with weight behind it.
            var punch = new float[3][];
            for (int k = 0; k < 3; k++)
                punch[k] = Finish(Mix(
                    Tone(0.16f, S, 190f - 12f * k, 70f, 0.42f, attack: 0.002f, decay: 2.6f),
                    Tone(0.06f, S, 620f + 40f * k, 300f, 0.2f, attack: 0.001f, decay: 3f),
                    Tone(0.05f, S, 1800f, 1200f, 0.16f, noise: 1f, lowpass: 0.5f, attack: 0.001f, decay: 3f)), 0.5f);
            Set(Sfx.TreantPunch, punch, 0.06f);

            // The ground breaking: a deep thump, clods, and wood groaning after it.
            var smash = new float[2][];
            for (int k = 0; k < 2; k++)
                smash[k] = Finish(Mix(
                    Tone(0.5f, S, 110f - 8f * k, 34f, 0.55f, attack: 0.003f, decay: 2f),
                    Tone(0.35f, S, 900f, 300f, 0.26f, noise: 1f, lowpass: 0.25f, attack: 0.002f, decay: 2.2f),
                    Tremolo(Tone(0.5f, S, 150f + 14f * k, 90f, 0.16f, attack: 0.05f, decay: 1.4f), 26f, 0.7f)), 0.62f);
            Set(Sfx.TreantSmash, smash, 0.05f);

            // Roots torn out: cracks in a row, a creak rising under them.
            var tear = new float[2][];
            for (int k = 0; k < 2; k++)
                tear[k] = Finish(Mix(
                    Tremolo(Tone(0.55f, S, 1500f, 700f, 0.24f, noise: 1f, lowpass: 0.35f, attack: 0.02f, decay: 1.2f), 17f + 3f * k, 0.9f),
                    Tremolo(Tone(0.5f, S, 120f, 230f + 20f * k, 0.2f, attack: 0.05f, decay: 1f), 31f, 0.6f),
                    Tone(0.3f, S, 90f, 45f, 0.3f, attack: 0.2f, decay: 1.6f)), 0.56f);
            Set(Sfx.TreantTear, tear, 0.05f);
        }
    }
}
