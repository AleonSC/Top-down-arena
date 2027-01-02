namespace Arena
{
    /// The Transfusion Darts' sounds (cues raised in Core/TransfusionDarts.cs and Core/FullDraw.cs; a pair thrown, DartThrow, is in ThrowWeaponSoundBank.cs): five
    /// glass darts at once, all of them torn out wet, the ring coming down, blood running into somebody; the great syringe drawn together, driven in, hauled
    /// full, kicked off and rammed empty. All on the Weapons volume (ThrowWeaponsVolume).
    public partial class SoundBank
    {
        void BuildDarts()
        {
            const Osc S = Osc.Sine, T = Osc.Triangle;
            // The run-up: a rush of cloth, and five thwips with a clink of glass in each.
            var five = new float[10][];
            for (int i = 0; i < 5; i++)
            {
                five[i] = Delay(Tone(0.05f, S, 1800f - i * 130f, 520f, 0.2f, noise: 0.6f, lowpass: 0.6f, attack: 0.002f, decay: 2.6f), 0.02f + i * 0.013f);
                five[5 + i] = Delay(Bell(0.12f, 3100f + i * 240f, 0.035f), 0.022f + i * 0.013f);
            }
            Set(Sfx.DartVolley, Finish(Mix(Hiss(0.2f, 500f, 2600f, 0.16f, 0.02f, 1.8f), Mix(five)), 0.38f), 0.07f);
            // Torn out: a wet rip, and glass ringing as they go up.
            Set(Sfx.DartTear, Finish(Room(Mix(
                Tremolo(Tone(0.16f, S, 900f, 260f, 0.4f, noise: 0.9f, lowpass: 0.45f, attack: 0.002f, decay: 2f), 55f, 0.6f),
                Tone(0.1f, S, 210f, 90f, 0.35f, lowpass: 0.3f, attack: 0.001f, decay: 2.4f),
                Delay(Hiss(0.3f, 900f, 3800f, 0.16f, 0.08f, 1.4f), 0.05f),
                Delay(Bell(0.4f, 2640f, 0.045f), 0.06f), Delay(Bell(0.4f, 3300f, 0.035f), 0.1f)), 0.14f), 0.5f), 0.06f);
            // Down they come: a dull wet slam, a splash after it.
            Set(Sfx.DartDive, Finish(Room(Mix(
                Tone(0.28f, S, 150f, 42f, 0.55f, noise: 0.25f, lowpass: 0.25f, attack: 0.001f, decay: 2f),
                Tone(0.07f, S, 1300f, 380f, 0.3f, noise: 0.9f, lowpass: 0.55f, attack: 0.001f, decay: 2.8f),
                Delay(Tremolo(Hiss(0.3f, 400f, 1900f, 0.26f, 0.01f, 1.8f), 34f, 0.5f), 0.02f)), 0.16f), 0.62f), 0.06f);
            // Healed: two heartbeats, and a warm note over them.
            Set(Sfx.DartMend, Finish(Room(Mix(
                Tone(0.1f, S, 92f, 58f, 0.35f, lowpass: 0.3f, attack: 0.004f, decay: 2f), Delay(Tone(0.12f, S, 84f, 52f, 0.28f, lowpass: 0.3f, attack: 0.004f, decay: 2f), 0.13f),
                Bell(0.6f, 660f, 0.07f), Delay(Bell(0.6f, 990f, 0.055f), 0.07f)), 0.18f), 0.32f), 0.08f);
            // The syringe drawn together: blood swelling in, and a brass click.
            Set(Sfx.DrawGather, Finish(Mix(
                Tremolo(Tone(0.24f, S, 130f, 420f, 0.3f, noise: 0.5f, lowpass: 0.3f, attack: 0.16f, decay: 1f), 24f, 0.4f),
                Delay(Tone(0.03f, T, 1900f, 1300f, 0.25f, noise: 0.3f, attack: 0.001f, decay: 3f), 0.2f),
                Delay(Hiss(0.16f, 600f, 2800f, 0.2f, 0.03f, 1.8f), 0.22f)), 0.42f), 0.06f);
            // Driven in: steel, and a heavy wet thud under it.
            Set(Sfx.DrawStab, Finish(Room(Mix(
                Tone(0.05f, S, 2300f, 600f, 0.3f, noise: 1f, lowpass: 0.8f, attack: 0.001f, decay: 3f),
                Tone(0.2f, S, 170f, 52f, 0.55f, noise: 0.3f, lowpass: 0.28f, attack: 0.001f, decay: 2.2f),
                Bell(0.35f, 1480f, 0.06f)), 0.12f), 0.6f), 0.06f);
            // Hauled back: suction rising, gulp on gulp.
            Set(Sfx.DrawDrink, Finish(Mix(
                Tremolo(Tone(0.42f, S, 150f, 460f, 0.35f, noise: 0.45f, lowpass: 0.28f, attack: 0.05f, decay: 0.8f), 10f, 0.75f),
                Tremolo(Hiss(0.42f, 300f, 1300f, 0.16f, 0.1f, 1f), 10f, 0.6f)), 0.46f), 0.06f);
            // Kicked off: a pop as the needle comes free, and a whoosh of the spin.
            Set(Sfx.DrawKick, Finish(Mix(
                Tone(0.07f, S, 380f, 900f, 0.35f, lowpass: 0.5f, attack: 0.001f, decay: 2.6f),
                Tone(0.1f, S, 160f, 70f, 0.35f, lowpass: 0.3f, attack: 0.001f, decay: 2.4f),
                Delay(Hiss(0.28f, 400f, 1900f, 0.24f, 0.1f, 1.4f), 0.04f)), 0.44f), 0.07f);
            // Rammed home: a boom, and the whole barrel roaring out after it.
            Set(Sfx.DrawRam, Finish(Room(Mix(
                Tone(0.4f, S, 130f, 36f, 0.6f, noise: 0.3f, lowpass: 0.24f, attack: 0.001f, decay: 1.9f),
                Hiss(0.55f, 260f, 2400f, 0.42f, 0.01f, 1.7f),
                Tremolo(Tone(0.4f, S, 420f, 120f, 0.26f, noise: 0.9f, lowpass: 0.3f, attack: 0.004f, decay: 1.6f), 38f, 0.5f),
                Tone(0.05f, T, 1500f, 700f, 0.2f, attack: 0.001f, decay: 3f)), 0.2f), 0.74f), 0.05f);
        }
    }
}
