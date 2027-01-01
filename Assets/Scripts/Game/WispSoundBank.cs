namespace Arena
{
    /// The Wisp Lantern's sounds (cues raised in Core/WispLantern.cs and Core/LockUp.cs; a wisp leaving is SpellWeaponSoundBank.cs's WispSend): a wisp
    /// striking, one going into an enemy, the line drawing them out and the rip, and Lock-Up thrown, landing and blowing open. All on the Weapons volume
    /// (the Categories() table in SoundBank.cs).
    public partial class SoundBank
    {
        void BuildWisps()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // One through an enemy: a cold little slap with a glassy note, three takes.
            var hits = new float[3][];
            float[] notes = { 1245f, 1397f, 1109f };
            for (int k = 0; k < 3; k++)
                hits[k] = Finish(Mix(
                    Tone(0.05f, S, 380f, 150f, 0.4f, noise: 0.7f, lowpass: 0.45f, attack: 0.001f, decay: 3f),
                    Tone(0.16f, S, notes[k], notes[k] * 0.8f, 0.14f, attack: 0.002f, decay: 2.4f)), 0.36f);
            Set(Sfx.WispHit, hits, 0.06f);
            // Into an enemy: sucked in, and a flame catching.
            Set(Sfx.WispEnter, Finish(Mix(
                Tone(0.16f, S, 900f, 240f, 0.28f, noise: 0.5f, lowpass: 0.3f, attack: 0.02f, decay: 1.6f),
                Delay(Hiss(0.3f, 500f, 2600f, 0.2f, 0.03f, 1.8f), 0.09f),
                Delay(Tone(0.24f, S, 196f, 165f, 0.25f, attack: 0.02f, decay: 1.6f), 0.08f)), 0.38f), 0.07f);
            // The line taut: a moan rising for half a second.
            Set(Sfx.WispDraw, Finish(Mix(
                Tremolo(Tone(0.5f, S, 220f, 622f, 0.35f, noise: 0.3f, lowpass: 0.12f, attack: 0.16f, decay: 0.7f), 13f, 0.5f),
                Tremolo(Tone(0.5f, T, 330f, 932f, 0.1f, attack: 0.2f, decay: 0.7f), 17f, 0.6f),
                Hiss(0.48f, 400f, 3200f, 0.12f, 0.3f, 0.8f)), 0.4f), 0.15f);
            // Torn out: a rip, a thump, and a wail let go.
            Set(Sfx.WispTear, Finish(Room(Mix(
                Tone(0.07f, S, 2400f, 500f, 0.35f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 2.6f),
                Tone(0.3f, S, 140f, 44f, 0.5f, noise: 0.25f, lowpass: 0.25f, attack: 0.001f, decay: 2f),
                Delay(Tremolo(Tone(0.45f, S, 988f, 370f, 0.2f, noise: 0.25f, lowpass: 0.3f, attack: 0.02f, decay: 1.5f), 11f, 0.5f), 0.03f),
                Hiss(0.4f, 600f, 4200f, 0.24f, 0.004f, 2f)), 0.18f), 0.64f), 0.06f);
            // The lantern thrown: a heavy swish, its chain rattling after it.
            Set(Sfx.LockUpThrow, Finish(Mix(
                Delay(Hiss(0.34f, 300f, 2200f, 0.3f, 0.06f, 1.6f), 0.14f),
                Delay(Plips(0.3f, 7, 0.1f, 1500f, 3200f), 0.18f),
                Delay(Tone(0.3f, S, 170f, 320f, 0.2f, attack: 0.05f, decay: 1.4f), 0.14f)), 0.4f), 0.1f);
            // And down over them: iron on the floor, bars ringing.
            Set(Sfx.LockUpShut, Finish(Room(Mix(
                Tone(0.3f, S, 110f, 38f, 0.55f, noise: 0.35f, lowpass: 0.2f, attack: 0.001f, decay: 2f),
                Tone(0.05f, T, 1700f, 700f, 0.3f, noise: 0.8f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Ping(0.8f, 311f, 0.2f), Ping(0.6f, 466f, 0.14f), Delay(Ping(0.5f, 830f, 0.08f), 0.02f)), 0.18f), 0.68f), 0.06f);
            // Blown open: a crack, a boom, the fire let out of it.
            Set(Sfx.LockUpBlast, Finish(Room(Mix(
                Tone(0.05f, S, 2800f, 800f, 0.3f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                Tone(0.5f, S, 120f, 32f, 0.6f, noise: 0.3f, lowpass: 0.2f, attack: 0.001f, decay: 1.9f),
                Hiss(0.6f, 300f, 3600f, 0.34f, 0.006f, 1.8f),
                Delay(Tremolo(Tone(0.6f, S, 740f, 277f, 0.14f, attack: 0.03f, decay: 1.5f), 9f, 0.5f), 0.05f),
                Ping(0.9f, 311f, 0.1f)), 0.22f), 0.78f), 0.05f);
        }
    }
}
