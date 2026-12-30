namespace Arena
{
    /// The Radiant Orb's sounds (cues raised in Core/RadiantOrb.cs and Core/Supernova.cs): a bright struck note at every touch, higher at each step of the
    /// chain, the Spike's smash and landing, a two-note chime through an ally, and the Supernova drawn in and going off. All on the Weapons volume
    /// (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        void BuildOrb()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // The serve: an open hand on it, a clear note, light rushing off.
            Set(Sfx.OrbServe, Finish(Room(Mix(
                Tone(0.05f, S, 420f, 210f, 0.35f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                Ping(0.35f, 784f, 0.2f),
                Hiss(0.22f, 1400f, 6000f, 0.12f, 0.01f, 2f)), 0.14f), 0.42f), 0.07f);
            // The backhand: the same, a fifth up and struck harder.
            Set(Sfx.OrbBackhand, Finish(Room(Mix(
                Tone(0.06f, S, 360f, 150f, 0.45f, noise: 0.6f, lowpass: 0.45f, attack: 0.001f, decay: 3f),
                Ping(0.4f, 1175f, 0.2f),
                Hiss(0.26f, 1200f, 6500f, 0.16f, 0.01f, 2f)), 0.14f), 0.48f), 0.07f);
            // Off an enemy: a short bright knock, three takes.
            var knocks = new float[3][];
            float[] notes = { 988f, 1175f, 1319f };
            for (int k = 0; k < 3; k++)
                knocks[k] = Finish(Mix(
                    Tone(0.045f, S, 300f, 140f, 0.4f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                    Ping(0.2f, notes[k], 0.18f)), 0.38f);
            Set(Sfx.OrbBounce, knocks, 0.06f);
            // Through an ally: two soft notes, rising.
            Set(Sfx.OrbHeal, Finish(Reverb(Mix(
                Tone(0.22f, S, 1047f, 1047f, 0.14f, attack: 0.005f, decay: 2.2f),
                Delay(Tone(0.3f, S, 1568f, 1568f, 0.13f, attack: 0.005f, decay: 2.2f), 0.07f))), 0.26f), 0.08f);
            // The smash: a hard slap, and the ball whipped down.
            Set(Sfx.OrbSmash, Finish(Mix(
                Tone(0.05f, S, 700f, 180f, 0.45f, noise: 0.8f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Tone(0.12f, T, 1900f, 500f, 0.16f, attack: 0.002f, decay: 2f)), 0.5f), 0.07f);
            // It landing: a deep thump, the burst, a bell left ringing.
            Set(Sfx.OrbSpike, Finish(Room(Mix(
                Tone(0.32f, S, 130f, 42f, 0.5f, noise: 0.25f, lowpass: 0.25f, attack: 0.001f, decay: 2f),
                Hiss(0.4f, 500f, 4500f, 0.3f, 0.004f, 2f),
                Ping(0.7f, 587f, 0.14f), Delay(Ping(0.6f, 880f, 0.1f), 0.02f)), 0.2f), 0.66f), 0.05f);
            // The Supernova drawn in: everything rising to a point over 0.9 s, a held breath at its end.
            Set(Sfx.Supernova, Finish(Mix(
                Tone(0.12f, S, 300f, 700f, 0.25f, noise: 0.4f, lowpass: 0.5f, attack: 0.002f, decay: 2f),
                Reverse(Concat(new float[(int)(0.04f * Rate)], Mix(
                    Tone(0.86f, S, 1500f, 140f, 0.24f, attack: 0.002f, decay: 1.4f),
                    Tone(0.86f, T, 2250f, 210f, 0.08f, attack: 0.002f, decay: 1.6f),
                    Hiss(0.86f, 300f, 5000f, 0.22f, 0.004f, 1.6f))))), 0.42f), 0.05f);
            // And going off: a crack, a great low boom, a chord hanging over it.
            Set(Sfx.SupernovaBlast, Finish(Room(Mix(
                Tone(0.05f, S, 3000f, 900f, 0.3f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Tone(0.6f, S, 110f, 30f, 0.6f, noise: 0.3f, lowpass: 0.2f, attack: 0.001f, decay: 1.8f),
                Hiss(0.7f, 250f, 3800f, 0.32f, 0.006f, 1.8f),
                Ping(1f, 392f, 0.12f), Ping(1f, 587f, 0.1f), Delay(Ping(0.9f, 784f, 0.08f), 0.02f)), 0.24f), 0.8f), 0.05f);
        }
    }
}
